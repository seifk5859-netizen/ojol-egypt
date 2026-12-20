using System; using System.Collections.Generic; using UnityEngine; using OjolEgypt.Core; using OjolEgypt.World;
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
  float leanDegSm, pitchSm, barSm;      // smoothed visual pose (phase 15B)
  Transform spokeF, spokeR;             // procedural spoke crosses, spin-synced
  static readonly Dictionary<Color,Material> DetailMats=
    new Dictionary<Color,Material>();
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
  void Start(){ WireModelParts(); BuildCloseUpDetail(); }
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
  Transform Lens(string name,Vector3 pos,Vector3 scale,Material mat,
                 bool cube=false){
    var go=GameObject.CreatePrimitive(cube?PrimitiveType.Cube
                                           :PrimitiveType.Sphere);
    go.name=name;
    Destroy(go.GetComponent<Collider>());
    go.transform.SetParent(visual?visual:transform,false);
    go.transform.localPosition=pos; go.transform.localScale=scale;
    go.GetComponent<Renderer>().sharedMaterial=mat; return go.transform; }
  void BuildTailAndPlate(){
    tailMat=LampMat(new Color(0.65f,0.08f,0.08f));
    indMatL=LampMat(new Color(0.9f,0.5f,0.08f)); indMatR=LampMat(new Color(0.9f,0.5f,0.08f));
    Lens("TailLens",new Vector3(0f,0.38f,-1.0f),new Vector3(0.20f,0.11f,0.07f),tailMat);
    Lens("IndicatorFL",new Vector3(-0.27f,0.47f,0.86f),Vector3.one*0.075f,indMatL,cube:true);
    Lens("IndicatorRL",new Vector3(-0.23f,0.37f,-0.99f),Vector3.one*0.07f,indMatL,cube:true);
    Lens("IndicatorFR",new Vector3(0.27f,0.47f,0.86f),Vector3.one*0.075f,indMatR,cube:true);
    Lens("IndicatorRR",new Vector3(0.23f,0.37f,-0.99f),Vector3.one*0.07f,indMatR,cube:true);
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
      Vector3 tip=visual?visual.TransformPoint(new Vector3(0.24f,-0.30f,-1.06f))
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

  // Phase 15B close-up detail, built in Start (visual is wired by then,
  // so parts lean with the bike). Almost all cubes (24 verts) with
  // colour-cached shared materials: mirrors+glass, flyscreen, grips,
  // fork tubes, engine fins, exhaust muffler/tip/heat-shield, chain,
  // rear shocks, foot pegs, kickstand, side stripes, rear reflectors
  // and spoke crosses that spin with each wheel. Coordinates are visual
  // space (ground y=-0.6, headlight y=0.5/z=0.9, tail z=-1.0).
  static Material DetailMat(Color c,float smooth=0.35f){
    if(!DetailMats.TryGetValue(c,out var m)){
      m=new Material(Shader.Find("Universal Render Pipeline/Lit")
                     ??Shader.Find("Standard"));
      m.color=c;
      if(m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness",smooth);
      if(m.HasProperty("_Metallic")) m.SetFloat("_Metallic",smooth*0.6f);
      DetailMats[c]=m; } return m; }
  Transform Detail(Transform parent,string name,PrimitiveType type,
                   Vector3 pos,Vector3 scale,Color color,
                   Vector3 euler=default,float smooth=0.35f){
    var go=GameObject.CreatePrimitive(type); go.name=name;
    Destroy(go.GetComponent<Collider>());
    go.transform.SetParent(parent,false);
    go.transform.localPosition=pos; go.transform.localScale=scale;
    go.transform.localRotation=Quaternion.Euler(euler);
    go.GetComponent<Renderer>().sharedMaterial=DetailMat(color,smooth);
    return go.transform; }
  void BuildCloseUpDetail(){
    Transform v=visual?visual:transform;
    var chrome=new Color(.62f,.64f,.68f); var dark=new Color(.13f,.13f,.15f);
    var orange=new Color(.95f,.52f,.10f);
    foreach(float sx in new[]{-1f,1f}){
      Detail(v,"MirrorStalk",PrimitiveType.Cube,new Vector3(sx*.36f,.82f,.52f),
             new Vector3(.035f,.30f,.035f),dark,new Vector3(0,0,-sx*18f));
      Detail(v,"MirrorHousing",PrimitiveType.Cube,new Vector3(sx*.45f,.98f,.50f),
             new Vector3(.20f,.13f,.045f),dark);
      Detail(v,"MirrorGlass",PrimitiveType.Cube,new Vector3(sx*.45f,.98f,.472f),
             new Vector3(.17f,.10f,.012f),new Color(.65f,.78f,.88f),default,0.9f);
      Detail(v,"Grip",PrimitiveType.Cube,new Vector3(sx*.37f,.70f,.48f),
             new Vector3(.16f,.07f,.07f),dark);
      Detail(v,"ForkTube",PrimitiveType.Cube,new Vector3(sx*.10f,.12f,.80f),
             new Vector3(.055f,.78f,.055f),chrome,new Vector3(16f,0,0),0.7f);
      Detail(v,"RearShock",PrimitiveType.Cube,new Vector3(sx*.17f,.08f,-.66f),
             new Vector3(.06f,.52f,.06f),new Color(.65f,.16f,.16f),
             new Vector3(-24f,0,0));
      Detail(v,"FootPeg",PrimitiveType.Cube,new Vector3(sx*.30f,-.34f,-.02f),
             new Vector3(.20f,.04f,.09f),dark);
      Detail(v,"SideStripe",PrimitiveType.Cube,new Vector3(sx*.215f,.18f,-.30f),
             new Vector3(.02f,.09f,.55f),orange);
      Detail(v,"RearReflector",PrimitiveType.Cube,new Vector3(sx*.18f,.28f,-1.03f),
             new Vector3(.10f,.05f,.02f),new Color(.85f,.12f,.10f),default,0.6f);
    }
    Detail(v,"Flyscreen",PrimitiveType.Cube,new Vector3(0,.70f,.84f),
           new Vector3(.34f,.30f,.02f),new Color(.12f,.14f,.18f),
           new Vector3(-22f,0,0),0.85f);
    Detail(v,"FrontFenderStripe",PrimitiveType.Cube,new Vector3(0,.10f,.85f),
           new Vector3(.16f,.03f,.42f),orange,new Vector3(-8f,0,0));
    for(int i=0;i<3;i++) // engine cooling fins
      Detail(v,"EngineFin",PrimitiveType.Cube,new Vector3(0,-.34f+i*.10f,.02f),
             new Vector3(.36f,.035f,.42f),new Color(.25f,.25f,.28f));
    // exhaust: header, muffler, dark tip, heat shield (2 cylinders only)
    Detail(v,"ExhaustHeader",PrimitiveType.Cube,new Vector3(.18f,-.38f,-.18f),
           new Vector3(.06f,.06f,.55f),new Color(.45f,.42f,.40f),default,0.6f);
    Detail(v,"Muffler",PrimitiveType.Cylinder,new Vector3(.24f,-.30f,-.62f),
           new Vector3(.17f,.40f,.17f),chrome,new Vector3(90f,0,0),0.75f);
    Detail(v,"MufflerTip",PrimitiveType.Cylinder,new Vector3(.24f,-.30f,-1.04f),
           new Vector3(.11f,.06f,.11f),dark,new Vector3(90f,0,0));
    Detail(v,"HeatShield",PrimitiveType.Cube,new Vector3(.335f,-.26f,-.62f),
           new Vector3(.02f,.10f,.44f),new Color(.45f,.47f,.50f),default,0.6f);
    Detail(v,"Chain",PrimitiveType.Cube,new Vector3(-.13f,-.32f,-.48f),
           new Vector3(.025f,.07f,.78f),new Color(.15f,.15f,.16f));
    Detail(v,"Kickstand",PrimitiveType.Cube,new Vector3(-.24f,-.38f,-.18f),
           new Vector3(.035f,.55f,.035f),dark,new Vector3(0,0,28f));
    spokeF=BuildSpokes(v,frontWheel,new Vector3(0,-.25f,.85f));
    spokeR=BuildSpokes(v,rearWheel,new Vector3(0,-.25f,-.85f));
  }
  // Three crossed slim bars per wheel face = six spokes, parented to a
  // pivot at the axle (read from the wired wheel, so FBX and greybox
  // both land right) and rotated in FixedUpdate with the wheel spin.
  Transform BuildSpokes(Transform v,Transform wheel,Vector3 fallback){
    Vector3 centre=wheel?v.InverseTransformPoint(wheel.position):fallback;
    float radius=0.30f;
    var rend=wheel?wheel.GetComponentInChildren<Renderer>():null;
    if(rend) radius=Mathf.Clamp(rend.bounds.size.y*0.5f,0.24f,0.36f);
    var pivot=new GameObject("Spokes"); pivot.transform.SetParent(v,false);
    pivot.transform.localPosition=centre;
    var spoke=new Color(.55f,.57f,.60f);
    foreach(float fx in new[]{-0.065f,0.065f})
      foreach(float a in new[]{0f,60f,120f})
        Detail(pivot.transform,"Spoke",PrimitiveType.Cube,new Vector3(fx,0,0),
               new Vector3(.018f,radius*1.82f,.032f),spoke,
               new Vector3(a,0,0),0.6f);
    Detail(pivot.transform,"Hub",PrimitiveType.Cube,Vector3.zero,
           new Vector3(.16f,.11f,.11f),new Color(.30f,.30f,.33f),default,0.6f);
    return pivot.transform; }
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
  // exp-damped axis (phase 15B): soft ends, no linear-ramp step at full
  // lock; snapped within a hair of the target so extremes are reached
  static float DampF(float cur,float target,float rate,float dt){
    float next=Mathf.Lerp(cur,target,1f-Mathf.Exp(-rate*dt));
    return Mathf.Abs(next-target)<0.003f?target:next; }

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
    int tier=Mathf.Clamp(SaveSystem.Data.bikeTier,0,4);
    var d=SaveSystem.Data;
    Vector3 fwd=transform.forward, vel=rb.linearVelocity;
    float fs=Vector3.Dot(vel,fwd);                       // signed m/s
    // Analog smoothing (phase 15B, exp-damped): steering turns in a
    // touch slower at speed (no twitch) but self-centres fast; throttle
    // rolls on gently, cuts fast, and reverses (gas->brake) fastest;
    // body lean eases instead of snapping.
    float steerRate=Mathf.Abs(steerT)<Mathf.Abs(steer)?13f
      :Mathf.Lerp(11f,7f,Mathf.Clamp01(Mathf.Abs(fs)/18f));
    steer=DampF(steer,steerT,steerRate,dt);
    float thrRate=throttleT!=0f&&throttle!=0f&&
        Mathf.Sign(throttleT)!=Mathf.Sign(throttle)?13f
      :Mathf.Abs(throttleT)<Mathf.Abs(throttle)?11f:6f;
    throttle=DampF(throttle,throttleT,thrRate,dt);
    lean=DampF(lean,leanT,8f,dt);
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
    // lean/pitch exp-damped in degrees (the old dt*6 slerp was frame-rate
    // dependent and still let steer steps through): roll builds and
    // recovers progressively, fork dive/squat ease instead of stepping
    leanDegSm=DampF(leanDegSm,-steer*leanMax*speedK-lean*15f,7f,dt);
    LeanDegrees=leanDegSm;
    pitchSm=DampF(pitchSm,-WheelieAmount*26f+StoppieAmount*15f
      +(braking||handbrake?2.5f*speedK:0f)      // fork dive
      -Mathf.Max(0f,throttle)*1.6f*speedK,6f,dt); // squat on power
    if(visual) visual.localRotation=
      Quaternion.Euler(pitchSm,0f,LeanDegrees);
    float spin=fs*dt*180f/Mathf.PI/0.32f;
    // spin about the bike's world right axis: correct for both the FBX
    // wheels (unknown local axes) and the primitive fallback
    Vector3 axle=visual?visual.right:transform.right;
    if(frontWheel) frontWheel.Rotate(axle,spin*(1f-WheelieAmount*0.9f),Space.World);
    if(rearWheel) rearWheel.Rotate(axle,spin,Space.World);
    if(spokeF) spokeF.Rotate(spin*(1f-WheelieAmount*0.9f),0f,0f,Space.Self);
    if(spokeR) spokeR.Rotate(spin,0f,0f,Space.Self);
    if(handlebar){ // bar angle tapers with speed (counter-steer range);
      // applied as a yaw delta in visual axes over the model's base pose
      barSm=DampF(barSm,(steer*30f+lean*6f)/(1f+Mathf.Abs(fs)*0.055f),14f,dt);
      float barAngle=barSm;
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
