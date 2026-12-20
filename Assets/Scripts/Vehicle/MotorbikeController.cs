using System; using UnityEngine; using OjolEgypt.Core; using OjolEgypt.World;
namespace OjolEgypt.Vehicle {
 // Phase 11 vehicle model: fully analog throttle/steer (smoothed here so
 // keyboard, touch buttons, joystick and gamepad all feel the same),
 // throttle-vs-brake-vs-reverse resolved by direction of travel, separate
 // handbrake (rear lock: strong decel + grip cut = controllable drift),
 // body lean (Q/E / bumpers) that adds roll and a little yaw, light
 // wheelie/stoppie (visual pitch + real handling trade-offs, never a flip),
 // horn and a real headlight (auto at night, L / touch button overrides).
 [RequireComponent(typeof(Rigidbody))]
 public class MotorbikeController : MonoBehaviour {
  [Header("Tuning per tier (0=old bike .. 4=best)")]
  public float[] topSpeeds={16f,20f,24f,28f,33f};       // m/s ~58..119 km/h
  public float[] accelerations={9f,11f,13f,15f,18f};
  public float brakeForce=22f, handbrakeForce=30f, steerRate=95f,
               leanMax=32f, grip=8f, reverseTopSpeed=6f; // ~22 km/h reverse

  public Transform visual; public Transform frontWheel, rearWheel, handlebar;
  public float SteerInput=>steer; public float ThrottleInput=>throttle;
  public bool BrakeInput=>braking; public bool HandbrakeOn=>handbrake;
  public float LeanInput=>lean;
  public float WheelieAmount{get;private set;}
  public float StoppieAmount{get;private set;}
  public float LeanDegrees{get;private set;}   // visual roll, for camera/rider
  public bool Grounded{get;private set;}
  public bool LightsOn{get;private set;}
  public Vector3 Velocity=>rb?rb.linearVelocity:Vector3.zero;
  public float SpeedKmh=>rb?new Vector3(rb.linearVelocity.x,0f,rb.linearVelocity.z).magnitude*3.6f:0f; // horizontal: falls don't count
  public float ForwardSpeedKmh=>rb?Vector3.Dot(rb.linearVelocity,transform.forward)*3.6f:0f;
  public bool IsReversing=>ForwardSpeedKmh<-1f;
  public event Action OnHorn;
  public event Action<float> OnImpact;         // impact m/s, for camera shake

  Rigidbody rb;
  float throttleT, steerT, leanT, throttle, steer, lean;
  bool braking, handbrake, wheelieIn, stoppieIn, lightsManual;
  float impactCooldown, damageCooldown;
  readonly RaycastHit[] groundHits=new RaycastHit[8];
  Light headlight; Material lensMat;

  void Awake(){
    rb=GetComponent<Rigidbody>();
    rb.centerOfMass=new Vector3(0,-0.35f,0);
    rb.linearDamping=0.04f; rb.angularDamping=2.5f;
    BuildHeadlight();
  }
  // Spot + emissive lens built here so Bootstrap/models need no wiring.
  void BuildHeadlight(){
    var go=new GameObject("Headlight");
    go.transform.SetParent(visual?visual:transform,false);
    go.transform.localPosition=new Vector3(0f,0.72f,0.92f);
    go.transform.localRotation=Quaternion.Euler(7f,0f,0f); // slight dip
    headlight=go.AddComponent<Light>();
    headlight.type=LightType.Spot; headlight.range=46f;
    headlight.spotAngle=44f; headlight.intensity=0f;
    headlight.color=new Color(1f,0.92f,0.75f);
    headlight.shadows=LightShadows.None; // perf: sun owns shadows
    var lensGo=GameObject.CreatePrimitive(PrimitiveType.Sphere);
    lensGo.name="HeadlightLens";
    Destroy(lensGo.GetComponent<Collider>());
    lensGo.transform.SetParent(go.transform,false);
    lensGo.transform.localScale=new Vector3(0.20f,0.20f,0.10f);
    lensMat=new Material(Shader.Find("Universal Render Pipeline/Lit")
                         ??Shader.Find("Standard"));
    lensMat.color=new Color(0.85f,0.85f,0.75f);
    lensGo.GetComponent<Renderer>().sharedMaterial=lensMat;
  }
  public void SetLights(bool on){
    LightsOn=on;
    if(headlight) headlight.intensity=on?160f:0f;
    if(lensMat){ lensMat.color=on?new Color(1f,0.95f,0.7f)
                                 :new Color(0.85f,0.85f,0.75f);
      if(lensMat.HasProperty("_EmissionColor")){
        lensMat.EnableKeyword("_EMISSION");
        lensMat.SetColor("_EmissionColor",
          on?new Color(2.2f,1.9f,1.1f):Color.black); } }
  }
  public void ToggleLights(){ lightsManual=true; SetLights(!LightsOn); }
  public void Honk(){ OnHorn?.Invoke();
    if(Systems.AudioManager.I) Systems.AudioManager.I.Horn(); }

  // Legacy 3-arg form kept for editor tests / simple callers.
  public void SetInput(float t,float s,bool b)=>SetInput(t,s,b,false,0f,false,false);
  public void SetInput(float t,float s,bool b,bool handbrake,float lean,
                       bool wheelie,bool stoppie){
    throttleT=Mathf.Clamp(t,-1f,1f); steerT=Mathf.Clamp(s,-1f,1f);
    braking=b; this.handbrake=handbrake;
    leanT=Mathf.Clamp(lean,-1f,1f); wheelieIn=wheelie; stoppieIn=stoppie;
  }
  static float Approach(float cur,float target,float rate,float dt)=>
    Mathf.MoveTowards(cur,target,rate*dt);

  void Update(){ // headlight auto at night until the player overrides it
    if(lightsManual) return;
    float h=SaveSystem.Data.dayTime;
    bool night=h>=18.5f||h<6f;
    if(night!=LightsOn) SetLights(night);
  }

  void FixedUpdate(){
    float dt=Time.fixedDeltaTime;
    // analog smoothing: steer centres faster than it turns in (self-centring
    // feel), throttle rolls on gently but cuts quickly.
    steer=Approach(steer,steerT,
      Mathf.Abs(steerT)<Mathf.Abs(steer)?9f:6.5f,dt);
    throttle=Approach(throttle,throttleT,
      Mathf.Abs(throttleT)<Mathf.Abs(throttle)?9f:4.5f,dt);
    lean=Approach(lean,leanT,5f,dt);

    int tier=Mathf.Clamp(SaveSystem.Data.bikeTier,0,4);
    var d=SaveSystem.Data;
    Vector3 fwd=transform.forward, vel=rb.linearVelocity;
    float fs=Vector3.Dot(vel,fwd);                       // signed m/s
    Grounded=false; // non-alloc + skip own colliders (ray starts inside them)
    int gn=Physics.RaycastNonAlloc(transform.position+Vector3.up*0.3f,
                                   Vector3.down,groundHits,0.8f);
    for(int i=0;i<gn;i++){ var t=groundHits[i].transform;
      if(t!=transform&&!t.IsChildOf(transform)){ Grounded=true; break; } }
    bool hardBrake=(braking||handbrake)&&fs>7f;

    // wheelie/stoppie amounts (light: capped pitch, need speed + intent)
    float wheelieTarget=wheelieIn&&throttle>0.25f&&fs>3f
      ?Mathf.Clamp01(throttle):0f;
    float stoppieTarget=(stoppieIn||hardBrake)&&fs>6f&&throttle<=0.1f?1f:0f;
    WheelieAmount=Approach(WheelieAmount,wheelieTarget,
      wheelieTarget>WheelieAmount?1.8f:3.2f,dt);
    StoppieAmount=Approach(StoppieAmount,stoppieTarget,
      stoppieTarget>StoppieAmount?2.6f:3.5f,dt);

    if(Grounded){
      float mass=rb.mass;
      bool propelling=false;
      if(d.fuel>0f){
        if(throttle>0f&&fs<topSpeeds[tier]){ propelling=true;
          // torque curve: strong launch, tapers near top speed
          float curve=1f-Mathf.Clamp01(fs/topSpeeds[tier])*0.55f;
          float boost=1f+WheelieAmount*0.15f;
          rb.AddForce(fwd*throttle*accelerations[tier]*curve*boost*mass*0.55f);
        } else if(throttle<0f){
          if(fs>1.2f) // rolling forward: S is the brake first
            rb.AddForce(-fwd*Mathf.Abs(throttle)*brakeForce*mass*0.4f);
          else if(fs>-reverseTopSpeed){ // then reverse, capped
            propelling=true;
            rb.AddForce(fwd*throttle*accelerations[tier]*0.45f*mass*0.55f); }
        }
        if(propelling)
          d.fuel=Mathf.Max(0f,d.fuel-Mathf.Abs(throttle)*dt
            *OjolEgypt.Economy.EconomySystem.FuelDrainPerSecond
            *(throttle<0f?0.5f:1f)); // slow drain, anti-grind
      }
      if(braking&&vel.magnitude>0.3f)
        rb.AddForce(-vel.normalized*brakeForce*mass*0.4f);
      if(handbrake&&vel.magnitude>0.3f)
        rb.AddForce(-vel.normalized*handbrakeForce*mass*0.4f);
      if((braking||handbrake)&&Mathf.Abs(throttle)<0.05f){
        // smooth hold under ~7 km/h so stops/parked bike don't creep
        Vector3 hv=new Vector3(vel.x,0f,vel.z);
        if(hv.magnitude<2f) rb.linearVelocity=new Vector3(
          hv.x*Mathf.Exp(-6f*dt),vel.y,hv.z*Mathf.Exp(-6f*dt));
      }
      if(Mathf.Abs(throttle)<0.05f&&!braking&&!handbrake&&Mathf.Abs(fs)>0.5f)
        // coasting: engine braking + aero drag, gentle enough to roll out
        rb.AddForce(-fwd*Mathf.Sign(fs)*(0.45f+Mathf.Abs(fs)*0.014f)*mass);

      // steering: authority falls with speed, handbrake/wheelie trade-offs,
      // body lean adds yaw so Q/E actually helps tighten a corner.
      float authority=(steerRate+10f)/(1f+Mathf.Abs(fs)*0.04f);
      if(handbrake) authority*=1.45f;
      authority*=1f-WheelieAmount*0.65f;
      float crawl=Mathf.Clamp01(Mathf.Abs(fs)/2.5f);
      float yawRate=(steer*authority+lean*16f*crawl)
                    *Mathf.Sign(Mathf.Abs(fs)>0.05f?fs:1f)
                    *Mathf.Max(crawl,Mathf.Abs(throttle)>0.1f?0.35f:0f);
      if(Mathf.Abs(fs)>0.4f||Mathf.Abs(throttle)>0.1f)
        rb.MoveRotation(rb.rotation
          *Quaternion.Euler(0f,yawRate*dt,0f));

      // lateral grip: kill sideways slide; handbrake cuts it (drift),
      // rain/dust scale it via WeatherSystem.
      float gripNow=grip*(WeatherSystem.I?WeatherSystem.I.GripMultiplier:1f)
                    *(handbrake?0.22f:1f)*(1f-WheelieAmount*0.3f);
      Vector3 lateral=transform.right*Vector3.Dot(vel,transform.right);
      rb.AddForce(-lateral*gripNow*mass*0.35f);
    }

    // ---- visual pose -------------------------------------------------------
    float speedK=Mathf.Clamp01(Mathf.Abs(fs)/12f);
    LeanDegrees=-steer*leanMax*speedK-lean*15f;
    float pitch=-WheelieAmount*26f+StoppieAmount*15f
      +(braking||handbrake?2.5f*speedK:0f)      // fork dive
      -Mathf.Max(0f,throttle)*1.6f*speedK;      // squat on power
    if(visual) visual.localRotation=Quaternion.Slerp(visual.localRotation,
      Quaternion.Euler(pitch,0f,LeanDegrees),dt*6f);
    float spin=fs*dt*180f/Mathf.PI/0.32f;
    if(frontWheel) frontWheel.Rotate(spin*(1f-WheelieAmount*0.9f),0f,0f,Space.Self);
    if(rearWheel) rearWheel.Rotate(spin,0f,0f,Space.Self);
    if(handlebar) handlebar.localRotation=
      Quaternion.Euler(0f,steer*30f+lean*6f,0f);
  }
  void OnCollisionEnter(Collision c){
    float impact=c.relativeVelocity.magnitude;
    if(impact>3f&&Time.time>=impactCooldown){
      impactCooldown=Time.time+0.3f; OnImpact?.Invoke(impact); }
    if(impact>6f&&Time.time>=damageCooldown){
      damageCooldown=Time.time+1f;
      SaveSystem.Data.bikeHealth=Mathf.Max(10f,
        SaveSystem.Data.bikeHealth-(impact-6f)*2.2f); SaveSystem.Save(); }
  }
 }
}
