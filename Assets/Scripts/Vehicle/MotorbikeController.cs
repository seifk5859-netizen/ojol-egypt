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
  Light headlight; Material lensMat, tailMat, indMatL, indMatR;
  Quaternion handlebarBase; bool handlebarWired;
  // pooled exhaust puffs (phase 14): fixed ring of billboard quads, no
  // per-puff allocation; shared soft-disc sprite material + MPB alpha
  class Puff{ public Transform t; public Renderer r; public Vector3 vel;
    public float age, life; }
  readonly Puff[] puffs=new Puff[22]; int puffNext; float puffTimer;
  static Material puffMat; static MaterialPropertyBlock puffMpb; // lazy: no Unity objects in static init

  void Awake(){
    rb=GetComponent<Rigidbody>();
    rb.centerOfMass=new Vector3(0,-0.35f,0);
    rb.linearDamping=0.04f; rb.angularDamping=2.5f;
    BuildHeadlight(); BuildTailAndPlate(); BuildPuffPool();
  }
  void Start(){ WireModelParts(); }
  // Bootstrap wires the primitive greybox wheels/handlebar, then hides them
  // when the hero FBX loads -- so the model's wheels never spun and its
  // bars never turned. Rewire to the FBX parts by name when present.
  void WireModelParts(){
    if(!visual) return;
    foreach(var t in visual.GetComponentsInChildren<Transform>(true)){
      string n=t.name.ToLowerInvariant();
      if(!t.gameObject.activeInHierarchy) continue;
      if(n.Contains("frontwheel")) frontWheel=t;
      else if(n.Contains("rearwheel")) rearWheel=t;
      else if(n.Contains("handlebar")||n=="bars") handlebar=t; }
    if(handlebar){ handlebarBase=handlebar.rotation; handlebarWired=true; }
    AddWheelReflectors(frontWheel); AddWheelReflectors(rearWheel);
  }
  // Amber spoke reflectors that ride the wheel spin (children of the wheel
  // node, offset in its local YZ plane since spin is about local X/world right)
  void AddWheelReflectors(Transform wheel){
    if(!wheel) return;
    foreach(float a in new[]{0f,Mathf.PI}){
      var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
      go.name="SpokeReflector"; Destroy(go.GetComponent<Collider>());
      go.transform.SetParent(wheel,false);
      // FBX wheel nodes carry ~100x import scale: compensate or the
      // reflector becomes a 5x3x9m orange slab in the road (phase14 shot).
      Vector3 ls=wheel.lossyScale;
      go.transform.localPosition=new Vector3(0f,Mathf.Cos(a)*0.17f/Mathf.Max(0.001f,Mathf.Abs(ls.y)),
                                             Mathf.Sin(a)*0.17f/Mathf.Max(0.001f,Mathf.Abs(ls.z)));
      go.transform.localScale=new Vector3(0.05f/Mathf.Max(0.001f,Mathf.Abs(ls.x)),
                                          0.09f/Mathf.Max(0.001f,Mathf.Abs(ls.y)),
                                          0.03f/Mathf.Max(0.001f,Mathf.Abs(ls.z)));
      var m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
      m.color=new Color(1f,0.55f,0.1f);
      if(m.HasProperty("_EmissionColor")){ m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor",new Color(0.8f,0.35f,0.05f)); }
      go.GetComponent<Renderer>().sharedMaterial=m; } }
  // Spot + emissive lens built here so Bootstrap/models need no wiring.
  void BuildHeadlight(){
    var go=new GameObject("Headlight");
    go.transform.SetParent(visual?visual:transform,false);
    go.transform.localPosition=new Vector3(0f,0.50f,0.90f); // on the FBX lamp, not above it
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
    if(headlight) headlight.intensity=on?18f:0f; headlight.range=30f; headlight.spotAngle=38f; headlight.innerSpotAngle=18f;
    if(lensMat){ lensMat.color=on?new Color(1f,0.95f,0.7f)
                                 :new Color(0.85f,0.85f,0.75f);
      if(lensMat.HasProperty("_EmissionColor")){
        lensMat.EnableKeyword("_EMISSION");
        lensMat.SetColor("_EmissionColor",
          on?new Color(2.2f,1.9f,1.1f):Color.black); } }
  }
  public void ToggleLights(){ lightsManual=true; SetLights(!LightsOn); }
  // Tail/brake lens, turn indicators and an Egyptian rear plate (white,
  // blue strip, digit bars) built here like the headlight: no model wiring.
  Material LampMat(Color c){ var m=new Material(
    Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    m.color=c; if(m.HasProperty("_EmissionColor")) m.EnableKeyword("_EMISSION");
    return m; }
  Transform Lens(string name,Vector3 pos,Vector3 scale,Material mat){
    var go=GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name=name;
    Destroy(go.GetComponent<Collider>());
    go.transform.SetParent(visual?visual:transform,false);
    go.transform.localPosition=pos; go.transform.localScale=scale;
    go.GetComponent<Renderer>().sharedMaterial=mat; return go.transform; }
  void BuildTailAndPlate(){
    tailMat=LampMat(new Color(0.65f,0.08f,0.08f));
    indMatL=LampMat(new Color(0.9f,0.5f,0.08f)); indMatR=LampMat(new Color(0.9f,0.5f,0.08f));
    Lens("TailLens",new Vector3(0f,0.38f,-1.0f),new Vector3(0.20f,0.11f,0.07f),tailMat);
    Lens("IndicatorFL",new Vector3(-0.27f,0.47f,0.86f),Vector3.one*0.075f,indMatL);
    Lens("IndicatorRL",new Vector3(-0.23f,0.37f,-0.99f),Vector3.one*0.07f,indMatL);
    Lens("IndicatorFR",new Vector3(0.27f,0.47f,0.86f),Vector3.one*0.075f,indMatR);
    Lens("IndicatorRR",new Vector3(0.23f,0.37f,-0.99f),Vector3.one*0.07f,indMatR);
    var plate=new GameObject("RearPlate");
    plate.transform.SetParent(visual?visual:transform,false);
    plate.transform.localPosition=new Vector3(0f,0.20f,-1.0f);
    plate.transform.localRotation=Quaternion.Euler(-14f,180f,0f);
    void PlatePart(string n,Vector3 pos,Vector3 scale,Color c){
      var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=n;
      Destroy(go.GetComponent<Collider>());
      go.transform.SetParent(plate.transform,false);
      go.transform.localPosition=pos; go.transform.localScale=scale;
      var m=LampMat(c); m.DisableKeyword("_EMISSION");
      go.GetComponent<Renderer>().sharedMaterial=m; }
    PlatePart("PlateBase",Vector3.zero,new Vector3(0.34f,0.17f,0.015f),Color.white);
    PlatePart("PlateStrip",new Vector3(0f,0.058f,-0.009f),new Vector3(0.34f,0.05f,0.004f),
              new Color(0.15f,0.35f,0.75f)); // Egyptian private-plate blue band
    for(int i=0;i<4;i++) PlatePart("PlateDigit",
      new Vector3(-0.11f+i*0.073f,-0.032f,-0.009f),new Vector3(0.042f,0.07f,0.004f),
      new Color(0.1f,0.1f,0.12f));
  }
  static Texture2D PuffTexture(){ // soft radial disc, generated once
    var tex=new Texture2D(64,64,TextureFormat.RGBA32,false);
    for(int y=0;y<64;y++) for(int x=0;x<64;x++){
      float d=Vector2.Distance(new Vector2(x,y),new Vector2(31.5f,31.5f))/31.5f;
      float a=Mathf.Clamp01(1f-d); tex.SetPixel(x,y,new Color(1f,1f,1f,a*a)); }
    tex.Apply(); return tex; }
  void BuildPuffPool(){
    if(puffMpb==null) puffMpb=new MaterialPropertyBlock();
    if(!puffMat){ puffMat=new Material(Shader.Find("Sprites/Default"));
      puffMat.mainTexture=PuffTexture(); }
    for(int i=0;i<puffs.Length;i++){
      var go=new GameObject("ExhaustPuff"); // unparented: puffs stay in world space
      var mf=go.AddComponent<MeshFilter>();
      mf.sharedMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
      var mr=go.AddComponent<MeshRenderer>(); mr.sharedMaterial=puffMat;
      mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
      mr.receiveShadows=false;
      go.SetActive(false);
      puffs[i]=new Puff{t=go.transform,r=mr,age=99f,life=1f}; } }
  void UpdatePuffs(float dt){
    puffTimer-=dt;
    bool riding=SaveSystem.Data.fuel>0f;
    float rate=throttle>0.55f?0.05f:throttle>0.12f?0.10f:0.22f; // idle putter
    if(riding&&puffTimer<=0f&&Grounded){ puffTimer=rate;
      var p=puffs[puffNext]; puffNext=(puffNext+1)%puffs.Length;
      Vector3 tip=visual?visual.TransformPoint(new Vector3(0.20f,0.02f,-0.82f))
                        :transform.position;
      p.t.position=tip; p.t.localScale=Vector3.one*0.13f;
      p.vel=-transform.forward*(1.2f+Mathf.Max(0f,throttle)*2.2f)
            +Vector3.up*0.55f+transform.right*0.15f;
      p.age=0f; p.life=0.55f+Mathf.Max(0f,throttle)*0.35f;
      p.t.gameObject.SetActive(true); }
    var cam=Camera.main;
    foreach(var p in puffs){ if(p.age>=p.life) continue;
      p.age+=dt;
      if(p.age>=p.life){ p.t.gameObject.SetActive(false); continue; }
      float f=p.age/p.life;
      p.t.position+=p.vel*dt; p.vel*=Mathf.Exp(-2.2f*dt); p.vel.y+=0.35f*dt;
      p.t.localScale=Vector3.one*Mathf.Lerp(0.13f,0.5f,f);
      if(cam) p.t.rotation=cam.transform.rotation; // billboard
      puffMpb.SetColor("_Color",new Color(0.72f,0.75f,0.8f,0.32f*(1f-f)*(1f-f)));
      p.r.SetPropertyBlock(puffMpb); } }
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
    float dt=Time.deltaTime;
    if(!lightsManual){
      float h=SaveSystem.Data.dayTime;
      bool night=h>=18.5f||h<6f;
      if(night!=LightsOn) SetLights(night); }
    // daytime running light: lens glows dimly even with the spot off
    if(!LightsOn&&lensMat&&lensMat.HasProperty("_EmissionColor"))
      lensMat.SetColor("_EmissionColor",new Color(0.55f,0.5f,0.35f));
    // brake light: bright under brake/handbrake/engine-braking, dim running
    // light at night; indicators blink on the side the rider is steering
    // into at town speed (auto-cancel as speed/steer drops)
    if(tailMat&&tailMat.HasProperty("_EmissionColor")){
      bool brakingNow=braking||handbrake||throttle<-0.25f;
      tailMat.SetColor("_EmissionColor",brakingNow
        ?new Color(2.6f,0.25f,0.2f)
        :LightsOn?new Color(0.85f,0.12f,0.1f):new Color(0.18f,0.03f,0.03f)); }
    bool blink=(Time.time*1.7f)%1f<0.55f;
    bool indActive=Mathf.Abs(steerT)>0.55f&&SpeedKmh<32f;
    if(indMatL) indMatL.SetColor("_EmissionColor",
      blink&&indActive&&steerT<0f?new Color(2.2f,1.1f,0.15f):Color.black);
    if(indMatR) indMatR.SetColor("_EmissionColor",
      blink&&indActive&&steerT>0f?new Color(2.2f,1.1f,0.15f):Color.black);
    UpdatePuffs(dt);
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
    // spin about the bike's world right axis: correct for both the FBX
    // wheels (unknown local axes) and the primitive fallback
    Vector3 axle=visual?visual.right:transform.right;
    if(frontWheel) frontWheel.Rotate(axle,spin*(1f-WheelieAmount*0.9f),Space.World);
    if(rearWheel) rearWheel.Rotate(axle,spin,Space.World);
    if(handlebar){ // bar angle tapers with speed (counter-steer range);
      // applied as a yaw delta in visual axes over the model's base pose
      float barAngle=(steer*30f+lean*6f)/(1f+Mathf.Abs(fs)*0.055f);
      if(handlebarWired&&visual)
        handlebar.rotation=visual.rotation*Quaternion.Euler(0f,barAngle,0f)
          *Quaternion.Inverse(visual.rotation)*handlebarBase;
      else handlebar.localRotation=Quaternion.Euler(0f,barAngle,0f); }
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
