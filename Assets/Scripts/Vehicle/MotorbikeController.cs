using System; using System.Collections.Generic; using UnityEngine; using OjolEgypt.Core; using OjolEgypt.World;
namespace OjolEgypt.Vehicle {
 // Phase 11 vehicle model: fully analog throttle/steer (smoothed here so
 // keyboard, touch buttons, joystick and gamepad all feel the same),
 // throttle-vs-brake-vs-reverse resolved by direction of travel, separate
 // handbrake (rear lock: strong decel + grip cut = controllable drift),
 // body lean (Q/E / bumpers) that adds roll and a little yaw, light
 // wheelie/stoppie (visual pitch + real handling trade-offs, never a flip),
 // horn and a real headlight (auto at night, L / touch button overrides).
 // Phase 17 close-up smoothness: the visual pose (lean/pitch/bars/wheels)
 // is posed in Update at render rate from exp-damped copies of the
 // fixed-step inputs, so 50Hz physics no longer steps the silhouette at
 // 60fps; wheels spin by their measured radii with real spin states
 // (front free-spins down in a wheelie, rear locks under the handbrake),
 // and a suspension spring + distance-tied road bob sit under the visual.
 [RequireComponent(typeof(Rigidbody))]
 public class MotorbikeController : MonoBehaviour {
  [Header("Tuning per tier (0=old bike .. 4=best)")]
  public float[] topSpeeds={16f,20f,24f,28f,33f};       // m/s ~58..119 km/h
  public float[] accelerations={9f,11f,13f,15f,18f};
  public float brakeForce=22f, handbrakeForce=30f, steerRate=95f,
               leanMax=38f, grip=8f, reverseTopSpeed=6f; // ~22 km/h reverse

  public Transform visual; public Transform frontWheel, rearWheel, handlebar;
  public float SteerInput=>steer; public float ThrottleInput=>throttle;
  public bool BrakeInput=>braking; public bool HandbrakeOn=>handbrake;
  public float LeanInput=>lean;
  public float WheelieAmount{get;private set;}
  public float StoppieAmount{get;private set;}
  public float LeanDegrees{get;private set;}   // visual roll, for camera/rider
 public float DriftAmount{get;private set;}   // p202 lateral slip 0..1
 public string SurfaceName{get;private set;}="asphalt"; // p216 physics leap
 public float SurfaceGrip{get;private set;}=1f;
 public float LoadFactor{get;private set;}=1f;
 public int BikeClass=>BikeClasses.Effective; // p230 garage class
 public int ClassTopKmh=>BikeClasses.TopKmh(BikeClass,SaveSystem.Data.bikeTier);
 public void SetWheels(Transform f,Transform r){ if(f)frontWheel=f; if(r)rearWheel=r;
  wheelRadiusF=MeasureWheel(frontWheel); wheelRadiusR=MeasureWheel(rearWheel); }      // >1 passenger/heavy cargo
 public float SlopeDegrees{get;private set;}
 public float AirTime{get;private set;}
 public float LastLandingImpact{get;private set;}
 public int LandingCount{get;private set;}
 public bool AbsActive{get;private set;}
 public float LongitudinalAccel{get;private set;} // p202 m/s^2 smoothed
 public float SuspensionTravel=>suspY;        // p202 visual spring metres
 public float VisualPitch=>pitchSm;           // p202 dive/squat/wheelie deg
  public bool Grounded{get;private set;}
  public bool LightsOn{get;private set;}
  public Vector3 Velocity=>rb?rb.linearVelocity:Vector3.zero;
  public float SpeedKmh=>rb?new Vector3(rb.linearVelocity.x,0f,rb.linearVelocity.z).magnitude*3.6f:0f; // horizontal: falls don't count
  public float ForwardSpeedKmh=>rb?Vector3.Dot(rb.linearVelocity,transform.forward)*3.6f:0f;
  public bool IsReversing=>ForwardSpeedKmh<-1f;
  public event Action OnHorn;
  public event Action<float> OnImpact;
  public int NearMissCount{get;private set;} public int UnstuckCount{get;private set;} // p215
  public int CollisionCount{get;private set;}
  float stuckTimer,nearMissTimer,airTimer,prevVy216,scrapeCooldown; bool wasGrounded216=true;
  Vector3 groundNormal216=Vector3.up; float rolling216=0.008f; readonly HashSet<int> nearMissCd=new HashSet<int>();         // impact m/s, for camera shake

  Rigidbody rb;
  float throttleT, steerT, leanT, throttle, steer, lean;
  bool braking, handbrake, wheelieIn, stoppieIn, lightsManual;
  float impactCooldown, damageCooldown;
  readonly RaycastHit[] groundHits=new RaycastHit[8];
  Light headlight, headFill; Material lensMat, tailMat, indMatL, indMatR;
  float leanDegSm, pitchSm, barSm, prevFs, accelSm;      // smoothed visual pose (phase 15B)
  // phase 17 render-rate visual state
  float steerVis, leanVis, throttleVis, wheelieVis, stoppieVis, fsVis;
  bool groundedVis=true;
  float frontSpinVel, rearSpinVel;      // wheel surface speed, m/s
  float wheelRadiusF=0.32f, wheelRadiusR=0.32f;
  Vector3 visualBasePos; float suspY, suspVel, prevVy, roadPhase;
  int lampState=-1;
  readonly List<Transform> builtRoots=new List<Transform>();
  static Camera camCache;
  Transform spokeF, spokeR;             // procedural spoke crosses, spin-synced
  static readonly Dictionary<string,Material> DetailMats=
    new Dictionary<string,Material>(); // phase19: key includes smoothness
  readonly List<Transform> mirrorParts=new List<Transform>();
  readonly List<Vector3> mirrorBasePos=new List<Vector3>();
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
    rb.linearDamping=0.04f; rb.angularDamping=2.5f; rb.sleepThreshold=0f; // p216 never sleep mid-ride/floating
    BuildHeadlight(); BuildTailAndPlate(); BuildPuffPool();
  }
  void Start(){ WireModelParts(); BuildCloseUpDetail(); BuildDeliveryBoxDetail();
   // Awake ran before Bootstrap wired `visual`, so the lamp/plate roots
   // were parented to the bike root and would not lean with the body;
   // adopt them into the visual (identity offset, local pose preserved).
   if(visual) foreach(var r in builtRoots)
     if(r&&r.parent==transform) r.SetParent(visual,false);
   if(visual) visualBasePos=visual.localPosition;
   wheelRadiusF=MeasureWheel(frontWheel); wheelRadiusR=MeasureWheel(rearWheel);
   MergeBikeVisual(); BuildContactShadow(); }
  // p197 grounding: two-tone contact disc under hero (batch screenshots
  // have no sun shadows; on phone it deepens the real one)
  void BuildContactShadow(){
   foreach(var (dia,len,col,y) in new[]{(0.74f,1.80f,new Color(.10f,.10f,.11f,.30f),0.012f),
                                        (0.56f,1.62f,new Color(.05f,.05f,.06f,.42f),0.020f)}){
    var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
    go.name="HeroContactShadow"; Destroy(go.GetComponent<Collider>());
    go.transform.SetParent(transform,false);
    go.transform.localPosition=new Vector3(0f,y,0f);
    go.transform.localScale=new Vector3(dia,0.003f,len);
    var m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    m.color=col; if(m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness",0.05f);
    // p219: alpha-blend the disc (opaque read as a grey dinner plate)
    if(m.HasProperty("_Surface")) m.SetFloat("_Surface",1f);
    if(m.HasProperty("_Mode")) m.SetFloat("_Mode",3f);
    m.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
    m.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
    m.SetInt("_ZWrite",0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
    m.EnableKeyword("_ALPHABLEND_ON");
    m.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent;
    var r=go.GetComponent<Renderer>(); r.sharedMaterial=m;
    r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows=false; } }
  // Phase 59 bike merging: hero FBX + close-up detail was 385 enabled
  // renderers. Static matte parts bake into vertex colours / merge per
  // material; everything that moves, glows, gets repainted or is
  // toggled stays live: wheels, bars, spokes, mirrors (vibration),
  // lamp/plate roots, passenger, tier parts, the whole animated rider,
  // paintable bodywork + delivery box (Customization/PassengerView
  // address them by name), box art, scarf/bag, inactive greybox.
  void MergeBikeVisual(){
   if(!visual) return;
   var keep=new HashSet<Transform>();
   foreach(var t in new[]{frontWheel,rearWheel,handlebar,spokeF,spokeR})
    if(t) keep.Add(t);
   foreach(var t in mirrorParts) if(t) keep.Add(t);
   foreach(var t in builtRoots) if(t) keep.Add(t);
   string[] keepNames={"passenger","biketierparts","rider","scarf","bag",
    "jacketbackstripe","fueltank","tank","fender","deliverybox","boxlid",
    "sidepanel","panel","fairing","mudguard","chaincover","headlightbucket",
    "logo","latch","boxart","wheel","tyre","tire","handlebar","mirror",
    "headlamp","taillight","indicator","plate","puff"};
   OjolEgypt.Systems.StaticCombiner.Combine(visual,"P59Bike",t=>{
    if(keep.Contains(t)||!t.gameObject.activeSelf) return true;
    for(var p230=t;p230;p230=p230.parent) // p230 garage variants merge never
     if(p230.name=="OldScooterBike"||p230.name=="SportBike") return true;
    string n=t.name.ToLowerInvariant();
    foreach(var k in keepNames) if(n.Contains(k)) return true;
    return n=="body"; });
  }
  static float MeasureWheel(Transform wheel){
   var rend=wheel?wheel.GetComponentInChildren<Renderer>():null;
   return rend?Mathf.Clamp(rend.bounds.size.y*0.5f,0.24f,0.38f):0.32f; }
  // Bootstrap wires the primitive greybox wheels/handlebar, then hides them
  // when the hero FBX loads -- so the model's wheels never spun and its
  // bars never turned. Rewire to the FBX parts by name when present.
  // Phase 20: axis-mapped scaling (same trick as VehicleVariants):
  // each local axis takes the factor of the visual axis it points
  // along, so FBX import orientation/scale does not matter. Equal
  // radial factors keep wheel spin shear-free.
  void ScaleAlongAxes(Transform t,float fx,float fy,float fz){
    Transform refT=visual?visual:transform;
    Vector3 ls=t.localScale; float[] f={fx,fy,fz};
    Vector3[] axes={refT.right,refT.up,refT.forward};
    for(int i=0;i<3;i++){
      Vector3 unit=i==0?Vector3.right:i==1?Vector3.up:Vector3.forward;
      Vector3 dir=t.TransformDirection(unit).normalized;
      int best=0; float bestDot=-1f;
      for(int a=0;a<3;a++){ float d=Mathf.Abs(Vector3.Dot(dir,axes[a]));
        if(d>bestDot){ bestDot=d; best=a; } }
      ls[i]*=f[best]; }
    t.localScale=ls; }
  // ---- phase 32 hero bike finishes ---------------------------------------
  // Built-in RP reads _Glossiness, not _Smoothness: set both everywhere.
  // FBX materials upgraded by name through a shared pool (one clone per
  // source+finish): clearcoat paint, glossy helmet/box, chrome, treaded
  // tyres, glass, fabric, reflective. Textures only where the FBX
  // material has none of its own, so authored art is never overwritten.
  static void SetFinish(Material m,float smooth,float metallic){
   if(m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness",smooth);
   if(m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness",smooth);
   if(m.HasProperty("_Metallic")) m.SetFloat("_Metallic",metallic); }
  static float Hash01(int x,int y,int seed){ unchecked{
   int h=x*374761393+y*668265263+seed*974634711; h=(h^(h>>13))*1274126177;
   return ((h^(h>>16))&0xffff)/65535f; } }
  static Texture2D flakeTex,treadTex,treadNorm,glassTex,fabricTex,fabricNorm;
  static Texture2D MakeTex(int s,bool linear,Func<int,int,Color> f){
   var t=new Texture2D(s,s,TextureFormat.RGB24,true,linear);
   t.wrapMode=TextureWrapMode.Repeat; t.filterMode=FilterMode.Bilinear;
   t.anisoLevel=4; var px=new Color[s*s];
   for(int y=0;y<s;y++) for(int x=0;x<s;x++) px[y*s+x]=f(x,y);
   t.SetPixels(px); t.Apply(true,true); return t; }
  static Texture2D HeightToNormal(int s,Func<int,int,float> h,float str){
   return MakeTex(s,true,(x,y)=>{
    float H(int xx,int yy)=>h(((xx%s)+s)%s,((yy%s)+s)%s);
    float dx=(H(x+1,y-1)+2f*H(x+1,y)+H(x+1,y+1))-(H(x-1,y-1)+2f*H(x-1,y)+H(x-1,y+1));
    float dy=(H(x-1,y+1)+2f*H(x,y+1)+H(x+1,y+1))-(H(x-1,y-1)+2f*H(x,y-1)+H(x+1,y-1));
    var n=new Vector3(-dx*str,-dy*str,4f).normalized;
    return new Color(n.x*.5f+.5f,n.y*.5f+.5f,n.z*.5f+.5f); }); }
  static void EnsureFinishTex(){
   if(flakeTex) return;
   var rng=new System.Random(3211);
   flakeTex=MakeTex(256,false,(x,y)=>{ // paint flake + settled dust
    float dust=Hash01(x/32,y/32,7)*0.5f+Hash01(x/8,y/8,9)*0.5f;
    float n=0.99f-dust*0.055f+((float)rng.NextDouble()-0.5f)*0.02f;
    float sp=(float)rng.NextDouble();
    if(sp<0.05f) n+=0.07f; else if(sp<0.08f) n-=0.05f;
    return new Color(Mathf.Clamp01(n*1.01f),Mathf.Clamp01(n),Mathf.Clamp01(n*0.97f)); });
   Func<int,int,float> treadH=(x,y)=>{ // chevron tread blocks
    float chev=Mathf.Abs(((x+y)%32)/32f-0.5f)+Mathf.Abs(((x-y)%32+32)%32/32f-0.5f);
    return (x%32<4||chev>0.82f)?0f:0.75f+Hash01(x/4,y/4,13)*0.25f; };
   treadTex=MakeTex(128,false,(x,y)=>{
    float n=0.42f+treadH(x,y)*0.58f+((float)rng.NextDouble()-0.5f)*0.05f;
    return new Color(n,n,n*1.02f); });
   treadNorm=HeightToNormal(128,treadH,2.4f);
   glassTex=MakeTex(128,false,(x,y)=>{ // sky gradient + sheen
    float v=y/128f;
    float sheen=Mathf.Clamp01(1f-Mathf.Abs((x*0.55f+y*0.85f)%128f-60f)/26f);
    float n=Mathf.Clamp01(0.20f+v*0.58f+sheen*sheen*0.55f);
    return new Color(n*0.94f,n,n*1.10f); });
   Func<int,int,float> weaveH=(x,y)=>((x/2+y/2)%2)*0.7f+Hash01(x/16,y/16,17)*0.3f;
   fabricTex=MakeTex(128,false,(x,y)=>{
    float n=0.90f+weaveH(x,y)*0.10f+((float)rng.NextDouble()-0.5f)*0.03f;
    return new Color(n,n,n); });
   fabricNorm=HeightToNormal(128,weaveH,1.1f); }
  static void ApplyTex(Material m,Texture2D t,Texture2D norm,float rx,float ry,
                       float bump){
   if(m.mainTexture!=null) return;
   if(m.HasProperty("_BaseMap")){ m.SetTexture("_BaseMap",t);
    m.SetTextureScale("_BaseMap",new Vector2(rx,ry)); }
   if(m.HasProperty("_MainTex")){ m.SetTexture("_MainTex",t);
    m.SetTextureScale("_MainTex",new Vector2(rx,ry)); }
   if(norm&&m.HasProperty("_BumpMap")){ m.SetTexture("_BumpMap",norm);
    m.SetTextureScale("_BumpMap",new Vector2(rx,ry));
    if(m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale",bump);
    m.EnableKeyword("_NORMALMAP"); } }
  static readonly Dictionary<string,Material> FinishPool=
    new Dictionary<string,Material>();
  static string FinishTag(string n){
   if(n.StartsWith("BikePaint")||n.StartsWith("BoxOrange")||
      n.StartsWith("BoxLid")||n.StartsWith("HeroOrange")||
      n.StartsWith("HeroNavy")||n.StartsWith("GasOrange")) return "paint";
   if(n.StartsWith("HelmetYellow")||n.StartsWith("HelmetStripe")) return "helmet";
   if(n.StartsWith("MirrorGlass")||n.StartsWith("Glass")) return "glass";
   if(n.StartsWith("Chrome")||n.StartsWith("Aluminium")||n.StartsWith("Steel")||
      n.StartsWith("EngineAlloy")) return "chrome";
   if(n.StartsWith("Tyre")||n.Contains("KickRubber")) return "tyre";
   if(n.StartsWith("Reflective")||n.StartsWith("ReflectWhite")) return "reflect";
   if(n.StartsWith("Jacket")||n.StartsWith("Jeans")||n.StartsWith("GloveM")||
      n.StartsWith("SackCloth")) return "fabric";
   if(n.Contains("Vinyl")||n.Contains("Leather")) return "vinyl";
   if(n.StartsWith("BlackPlastic")||n.StartsWith("DarkGrey")||
      n.StartsWith("NearBlack")) return "plastic";
   if(n.StartsWith("Skin")) return "skin";
   if(n.StartsWith("HeadlampLens")||n.StartsWith("TailLight")||
      n.StartsWith("TailRed")||n.StartsWith("Indicator")) return "lens";
   return null; }
  static Material FinishMat(Material src,string tag){
   string key=src.GetInstanceID()+"|"+tag;
   if(FinishPool.TryGetValue(key,out var pooled)) return pooled;
   EnsureFinishTex();
   pooled=new Material(src);
   switch(tag){
    case "paint": SetFinish(pooled,0.94f,0.30f);
     ApplyTex(pooled,flakeTex,null,3f,3f,0f); break;
    case "helmet": SetFinish(pooled,0.96f,0.12f);
     ApplyTex(pooled,flakeTex,null,2f,2f,0f); break;
    case "glass": { Color gc=new Color(.16f,.28f,.45f); pooled.color=gc;
     if(pooled.HasProperty("_Color")) pooled.SetColor("_Color",gc);
     SetFinish(pooled,0.94f,0.78f); ApplyTex(pooled,glassTex,null,1f,1f,0f); break; }
    case "chrome": SetFinish(pooled,0.88f,0.95f); break;
    case "tyre": SetFinish(pooled,0.18f,0f);
     ApplyTex(pooled,treadTex,treadNorm,12f,2f,0.8f); break;
    case "reflect": SetFinish(pooled,0.60f,0.30f);
     pooled.EnableKeyword("_EMISSION");
     pooled.SetColor("_EmissionColor",pooled.color*0.50f); break;
    case "fabric": SetFinish(pooled,0.06f,0f);
     ApplyTex(pooled,fabricTex,fabricNorm,5f,5f,0.5f); break;
    case "vinyl": SetFinish(pooled,0.50f,0.05f);
     ApplyTex(pooled,fabricTex,fabricNorm,6f,6f,0.25f); break;
    case "plastic": SetFinish(pooled,0.36f,0.05f);
     ApplyTex(pooled,flakeTex,null,6f,6f,0f); break;
    case "skin": SetFinish(pooled,0.38f,0f); break;
    case "lens": SetFinish(pooled,0.88f,0.15f);
     pooled.EnableKeyword("_EMISSION");
     pooled.SetColor("_EmissionColor",pooled.color*0.50f); break;
   }
   FinishPool[key]=pooled; return pooled; }
  static void UpgradeHeroMaterials(Transform root){
   if(!root) return;
   foreach(var r in root.GetComponentsInChildren<Renderer>(true)){
    var ms=r.sharedMaterials; bool changed=false;
    for(int i=0;i<ms.Length;i++){ if(ms[i]==null) continue;
     string tag=FinishTag(ms[i].name);
     if(tag!=null){ ms[i]=FinishMat(ms[i],tag); changed=true; } }
    if(changed) r.sharedMaterials=ms; } }
  void WireModelParts(){
    if(!visual) return;
    UpgradeHeroMaterials(visual); // phase32 clearcoat/glass/tread/fabric
    foreach(var t in visual.GetComponentsInChildren<Transform>(true)){
      string n=t.name.ToLowerInvariant();
      if(!t.gameObject.activeInHierarchy) continue;
      if(n.Contains("frontwheel")) frontWheel=t;
      else if(n.Contains("rearwheel")) rearWheel=t;
      else if(n.Contains("handlebar")||n=="bars") handlebar=t; }
    if(handlebar){ handlebarBase=handlebar.rotation; handlebarWired=true; }
    // phase 20: tyres read thin vs the rider/box -- fatten width and
    // radius a touch, lifted so the contact patch stays put. Only the
    // hero FBX wheels (greybox fallback is already chunky); measured
    // radius in Start picks the new size up for spin speed.
    foreach(var wheel in new[]{frontWheel,rearWheel}){
      if(!wheel||wheel.parent==visual) continue; // greybox wheel: skip
      var rend=wheel.GetComponentInChildren<Renderer>();
      float radius=rend?rend.bounds.size.y*0.5f:0.32f;
      ScaleAlongAxes(wheel,1.14f,1.03f,1.03f);
      wheel.position+=(visual?visual.up:Vector3.up)*(radius*0.03f); }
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
    go.transform.localRotation=Quaternion.Euler(7.5f,0f,0f); // p96 shallower dip: p95 pool invisible in night shot // p83
    headlight=go.AddComponent<Light>();
    headlight.type=LightType.Spot; headlight.range=46f; // p96 reach the zebra ahead, still falls off before facades // p83
    headlight.spotAngle=84f; headlight.innerSpotAngle=34f; // p247 softer edge, less white blowout // p82 wide soft pool, p81 hard triangle
    // p67 wide faint fill so kerbs/peds at the pool edge stay readable
    var fillGo=new GameObject("HeadlightFill");
    fillGo.transform.SetParent(go.transform,false);
    fillGo.transform.localRotation=Quaternion.Euler(6f,0f,0f); // p96 dip with main beam
    headFill=fillGo.AddComponent<Light>();
    headFill.type=LightType.Spot; headFill.range=32f; // p96 kerb/ped fill readable at pool edge // p83
    headFill.spotAngle=94f; headFill.innerSpotAngle=36f; // p247 // p83 was 125: washed building faces
    headFill.intensity=0f; headFill.color=new Color(1f,0.90f,0.72f);
    headFill.shadows=LightShadows.None;
    builtRoots.Add(fillGo.transform);
    headlight.intensity=0f; // p53 was swallowed by p52 comment: yellow disc in daylight shots
    headlight.color=new Color(0.98f,0.84f,0.60f); // p77 warm halogen
    headlight.shadows=LightShadows.None; // perf: sun owns shadows
    builtRoots.Add(go.transform);
    var lensGo=GameObject.CreatePrimitive(PrimitiveType.Sphere);
    lensGo.name="HeadlightLens";
    Destroy(lensGo.GetComponent<Collider>());
    lensGo.transform.SetParent(go.transform,false);
    lensGo.transform.localScale=new Vector3(0.20f,0.20f,0.10f);
    // phase 20: dark housing + chrome rim behind the lens so the lamp
    // sits in the cowl instead of floating as a glowing ball at night
    foreach(var (n,sc,col,sm) in new[]{
        ("HeadlightHouse",new Vector3(0.26f,0.14f,0.26f),
         new Color(.13f,.13f,.15f),0.4f),
        ("HeadlightRim",new Vector3(0.235f,0.05f,0.235f),
         new Color(.62f,.64f,.68f),0.75f)}){
      var part=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
      part.name=n; Destroy(part.GetComponent<Collider>());
      part.transform.SetParent(go.transform,false);
      part.transform.localPosition=new Vector3(0f,0f,
        n=="HeadlightHouse"?-0.045f:0.005f);
      part.transform.localRotation=Quaternion.Euler(90f,0f,0f);
      part.transform.localScale=sc;
      part.GetComponent<Renderer>().sharedMaterial=DetailMat(col,sm); }
    lensMat=new Material(Shader.Find("Universal Render Pipeline/Lit")
                         ??Shader.Find("Standard"));
    lensMat.color=new Color(0.85f,0.85f,0.75f);
    SetFinish(lensMat,0.90f,0.20f); // phase32 glassy lens
    lensGo.GetComponent<Renderer>().sharedMaterial=lensMat;
  }
  public void SetLights(bool on){
    LightsOn=on;
    // p83 stack was 3.7+2.9: on a white rear ~14m ahead that summed
    // with ambient+moon past 2x and clipped flat (phase82-night);
    // 1.7+1.05 keeps the road pool (close, grazing) while rears and
    // zebra stripes stay below clip. DayCycle clamp mirrors 1.7.
    if(headlight) headlight.intensity=on?2.45f:0f; if(headFill) headFill.intensity=on?1.20f:0f; // p247 // p198 visible night pool // p96 p95 night road near-black, pool invisible; wide cone + dip keep rears below clip // p82 fill carries edges // p80 night readability // p77 // p67 two-layer beam // p66 p65 pool barely read // p53 keep p52 feathered cone, was reset wide here // p47 wider feathered pool, p46 night triangle edge still hard // p43 soft wide pool, p42 oval still blew out
    if(lensMat){ lensMat.color=on?new Color(1f,0.95f,0.7f)
                                 :new Color(0.85f,0.85f,0.75f);
      if(lensMat.HasProperty("_EmissionColor")){
        lensMat.EnableKeyword("_EMISSION");
        lensMat.SetColor("_EmissionColor",
          on?new Color(1.5f,1.3f,0.8f):Color.black); } }
  }
  public void ToggleLights(){ lightsManual=true; SetLights(!LightsOn); }
  // Tail/brake lens, turn indicators and an Egyptian rear plate (white,
  // blue strip, digit bars) built here like the headlight: no model wiring.
  Material LampMat(Color c){ var m=new Material(
    Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    m.color=c; if(m.HasProperty("_EmissionColor")) m.EnableKeyword("_EMISSION");
    SetFinish(m,0.82f,0.10f); // phase32 lens gloss
    return m; }
  Transform Lens(string name,Vector3 pos,Vector3 scale,Material mat,
                 bool cube=false){
    var go=GameObject.CreatePrimitive(cube?PrimitiveType.Cube
                                           :PrimitiveType.Sphere);
    go.name=name;
    Destroy(go.GetComponent<Collider>());
    go.transform.SetParent(visual?visual:transform,false);
    go.transform.localPosition=pos; go.transform.localScale=scale;
    go.GetComponent<Renderer>().sharedMaterial=mat;
    builtRoots.Add(go.transform); return go.transform; }
  void BuildTailAndPlate(){
    tailMat=LampMat(new Color(0.65f,0.08f,0.08f));
    indMatL=LampMat(new Color(0.9f,0.5f,0.08f)); indMatR=LampMat(new Color(0.9f,0.5f,0.08f));
    // phase 20: housings behind tail/indicator lenses, indicators are
    // flattened spheres (were floating emissive cubes at night)
    var houseMat=LampMat(new Color(0.13f,0.13f,0.15f));
    houseMat.DisableKeyword("_EMISSION");
    Lens("TailHouse",new Vector3(0f,0.38f,-0.975f),new Vector3(0.24f,0.15f,0.08f),houseMat);
    Lens("TailLens",new Vector3(0f,0.38f,-1.0f),new Vector3(0.20f,0.11f,0.07f),tailMat);
    foreach(var (n,pos,mat) in new[]{
        ("IndicatorFL",new Vector3(-0.27f,0.47f,0.86f),indMatL),
        ("IndicatorRL",new Vector3(-0.23f,0.37f,-0.99f),indMatL),
        ("IndicatorFR",new Vector3(0.27f,0.47f,0.86f),indMatR),
        ("IndicatorRR",new Vector3(0.23f,0.37f,-0.99f),indMatR)}){
      Lens(n+"House",pos+new Vector3(0f,0f,pos.z>0f?-0.025f:0.025f),
           new Vector3(0.095f,0.095f,0.07f),houseMat);
      Lens(n,pos,new Vector3(0.08f,0.08f,0.06f),mat); }
    var plate=new GameObject("RearPlate");
    plate.transform.SetParent(visual?visual:transform,false);
    plate.transform.localPosition=new Vector3(0f,0.20f,-1.0f);
    plate.transform.localRotation=Quaternion.Euler(-14f,180f,0f);
    builtRoots.Add(plate.transform);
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
    if(!camCache) camCache=Camera.main; var cam=camCache;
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
    string key=c.r.ToString("F2")+","+c.g.ToString("F2")+","+c.b.ToString("F2")
      +"|"+smooth.ToString("F2");
    if(!DetailMats.TryGetValue(key,out var m)){
      m=new Material(Shader.Find("Universal Render Pipeline/Lit")
                     ??Shader.Find("Standard"));
      m.color=c;
      // phase32: _Glossiness live in built-in RP; mirror/chrome smoothness
      // = real metal, mid gloss = paint, low gloss = dielectric
      SetFinish(m,smooth,smooth>=0.7f?0.9f:smooth>=0.55f?0.35f:smooth*0.3f);
      DetailMats[key]=m; } return m; }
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
      // phase 16: rounded forms where the part is round in life
      // (stalks/forks/shocks = cylinders, grips/pegs = capsules,
      // mirror shell = flattened sphere) so close-ups lose the
      // sharp-cube read; flat panels/stripes stay cubes.
      Detail(v,"MirrorStalk",PrimitiveType.Cylinder,new Vector3(sx*.36f,.82f,.52f),
             new Vector3(.035f,.15f,.035f),dark,new Vector3(0,0,-sx*18f));
      mirrorParts.Add(Detail(v,"MirrorHousing",PrimitiveType.Sphere,new Vector3(sx*.45f,.98f,.50f),
             new Vector3(.17f,.11f,.045f),dark));
      mirrorParts.Add(Detail(v,"MirrorGlass",PrimitiveType.Sphere,new Vector3(sx*.45f,.98f,.472f),
             new Vector3(.14f,.08f,.018f),new Color(.65f,.78f,.88f),default,0.9f));
      Detail(v,"Grip",PrimitiveType.Capsule,new Vector3(sx*.37f,.70f,.48f),
             new Vector3(.075f,.055f,.075f),dark,new Vector3(0,0,90f));
      Detail(v,"BarEnd",PrimitiveType.Sphere,new Vector3(sx*.465f,.70f,.48f),
             Vector3.one*.055f,chrome,default,0.7f);
      Detail(v,"ForkTube",PrimitiveType.Cylinder,new Vector3(sx*.10f,.12f,.80f),
             new Vector3(.055f,.39f,.055f),chrome,new Vector3(16f,0,0),0.7f);
      Detail(v,"RearShock",PrimitiveType.Cylinder,new Vector3(sx*.17f,.08f,-.66f),
             new Vector3(.065f,.26f,.065f),new Color(.65f,.16f,.16f),
             new Vector3(-24f,0,0));
      Detail(v,"FootPeg",PrimitiveType.Capsule,new Vector3(sx*.30f,-.34f,-.02f),
             new Vector3(.05f,.075f,.05f),dark,new Vector3(0,0,90f));
      Detail(v,"SideStripe",PrimitiveType.Cube,new Vector3(sx*.215f,.18f,-.30f),
             new Vector3(.02f,.09f,.55f),orange);
      Detail(v,"RearReflector",PrimitiveType.Cube,new Vector3(sx*.18f,.28f,-1.03f),
             new Vector3(.10f,.05f,.02f),new Color(.85f,.12f,.10f),default,0.6f);
    }
    Detail(v,"Flyscreen",PrimitiveType.Cube,new Vector3(0,.70f,.84f),
           new Vector3(.28f,.24f,.018f),new Color(.12f,.14f,.18f),
           new Vector3(-22f,0,0),0.85f);
    Detail(v,"FrontFenderStripe",PrimitiveType.Cube,new Vector3(0,.10f,.85f),
           new Vector3(.16f,.03f,.42f),orange,new Vector3(-8f,0,0));
    for(int i=0;i<3;i++) // engine cooling fins
      Detail(v,"EngineFin",PrimitiveType.Cube,new Vector3(0,-.34f+i*.10f,.02f),
             new Vector3(.36f,.035f,.42f),new Color(.25f,.25f,.28f));
    // exhaust: header, muffler, dark tip, heat shield (2 cylinders only)
    // p73: primitive cylinder is 2 units tall, so the old .17/.40 scale
    // was a 17cm x 80cm chrome cannon (Mint FBX has no muffler of its
    // own, this procedural one is the whole exhaust). Real delivery-bike
    // silencer ~11.5cm dia x 48cm, tucked at the rear wheel.
    Detail(v,"ExhaustHeader",PrimitiveType.Cube,new Vector3(.18f,-.38f,-.18f),
           new Vector3(.055f,.055f,.55f),new Color(.45f,.42f,.40f),default,0.6f);
    Detail(v,"Muffler",PrimitiveType.Cylinder,new Vector3(.235f,-.31f,-.72f),
           new Vector3(.115f,.24f,.115f),chrome,new Vector3(90f,0,0),0.75f);
    Detail(v,"MufflerTip",PrimitiveType.Cylinder,new Vector3(.235f,-.31f,-.985f),
           new Vector3(.075f,.035f,.075f),dark,new Vector3(90f,0,0));
    Detail(v,"HeatShield",PrimitiveType.Cube,new Vector3(.298f,-.28f,-.72f),
           new Vector3(.015f,.07f,.34f),new Color(.45f,.47f,.50f),default,0.6f);
    Detail(v,"Chain",PrimitiveType.Cube,new Vector3(-.13f,-.32f,-.48f),
           new Vector3(.025f,.07f,.78f),new Color(.15f,.15f,.16f));
    Detail(v,"Kickstand",PrimitiveType.Cylinder,new Vector3(-.24f,-.38f,-.18f),
           new Vector3(.035f,.275f,.035f),dark,new Vector3(0,0,28f));
    spokeF=BuildSpokes(v,frontWheel,new Vector3(0,-.25f,.85f));
    spokeR=BuildSpokes(v,rearWheel,new Vector3(0,-.25f,-.85f));
    foreach(var mp in mirrorParts) mirrorBasePos.Add(mp.localPosition);
    BuildPhase19Detail(v,chrome,dark,orange);
  }
  // Phase 19 bike close-up: drilled brake rotors (spin with the spoke
  // pivots) + calipers, levers/switch pods/crossbar pad, instrument
  // cluster, tank cap + knee grips and seat seams placed from the real
  // part bounds, rear hugger arc, chain guard, passenger pegs, centre
  // stand, grip rings and a plate light. Shared DetailMats throughout.
  bool PartBounds(Transform v,string keyword,out Vector3 centre,out Vector3 size){
    centre=Vector3.zero; size=Vector3.zero; bool found=false;
    foreach(var t in v.GetComponentsInChildren<Transform>(true)){
      if(!t.name.ToLowerInvariant().Contains(keyword)) continue;
      var r=t.GetComponentInChildren<Renderer>(); if(!r) continue;
      Vector3 c=v.InverseTransformPoint(r.bounds.center);
      if(!found||r.bounds.size.y>size.y){ centre=c; size=r.bounds.size; found=true; } }
    return found; }
  void BuildPhase19Detail(Transform v,Color chrome,Color dark,Color orange){
    var red=new Color(.72f,.12f,.12f);
    foreach(var pivot in new[]{spokeF,spokeR}){
      if(!pivot) continue;
      foreach(float fx in new[]{-0.045f,0.045f}){
        Detail(pivot,"BrakeRotor",PrimitiveType.Cylinder,new Vector3(fx,0,0),
               new Vector3(.30f,.012f,.30f),chrome,new Vector3(0,0,90f),0.7f);
        for(int i=0;i<6;i++){ float a=i*Mathf.PI/3f;
          Detail(pivot,"RotorHole",PrimitiveType.Cube,
                 new Vector3(fx*1.25f,Mathf.Cos(a)*.105f,Mathf.Sin(a)*.105f),
                 new Vector3(.014f,.035f,.035f),dark); } } }
    // calipers: static, at each rotor's rear-upper edge
    Detail(v,"CaliperF",PrimitiveType.Cube,new Vector3(.07f,-.13f,.72f),
           new Vector3(.06f,.13f,.09f),red);
    Detail(v,"CaliperR",PrimitiveType.Cube,new Vector3(.07f,-.13f,-.98f),
           new Vector3(.06f,.13f,.09f),red);
    foreach(float sx in new[]{-1f,1f}){
      // lever blade + perch + switch pod + grip rings
      Detail(v,"Lever",PrimitiveType.Cube,new Vector3(sx*.40f,.665f,.60f),
             new Vector3(.20f,.016f,.035f),chrome,new Vector3(0f,sx*-14f,0f),0.7f);
      Detail(v,"SwitchPod",PrimitiveType.Cube,new Vector3(sx*.27f,.715f,.50f),
             new Vector3(.09f,.07f,.09f),dark);
      Detail(v,"SwitchDot",PrimitiveType.Cube,new Vector3(sx*.27f,.755f,.50f),
             new Vector3(.035f,.012f,.035f),red);
      for(int i=0;i<3;i++)
        Detail(v,"GripRing",PrimitiveType.Cylinder,
               new Vector3(sx*(.335f+i*.045f),.70f,.48f),
               new Vector3(.082f,.010f,.082f),new Color(.22f,.22f,.25f),
               new Vector3(0,0,90f));
      // passenger peg + centre-stand leg
      Detail(v,"PassengerPeg",PrimitiveType.Capsule,new Vector3(sx*.30f,-.18f,-.55f),
             new Vector3(.045f,.07f,.045f),dark,new Vector3(0,0,90f));
      Detail(v,"CentreStand",PrimitiveType.Cylinder,new Vector3(sx*.16f,-.50f,-.30f),
             new Vector3(.03f,.16f,.03f),dark,new Vector3(18f,0f,sx*10f));
      // knee grip pads on the tank flanks
      Detail(v,"KneeGrip",PrimitiveType.Sphere,new Vector3(sx*.20f,.22f,.05f),
             new Vector3(.04f,.17f,.30f),dark);
    }
    // crossbar pad + instrument cluster with lit screen
    Detail(v,"BarPad",PrimitiveType.Capsule,new Vector3(0,.72f,.50f),
           new Vector3(.09f,.11f,.09f),orange,new Vector3(0,0,90f));
    Detail(v,"ClusterPod",PrimitiveType.Cube,new Vector3(0,.80f,.62f),
           new Vector3(.24f,.13f,.05f),dark,new Vector3(-24f,0f,0f));
    Detail(v,"ClusterScreen",PrimitiveType.Cube,new Vector3(0,.815f,.595f),
           new Vector3(.19f,.085f,.012f),new Color(.45f,.75f,.90f),
           new Vector3(-24f,0f,0f),0.85f);
    // tank cap + seat seams from real bounds (no guessed heights)
    if(PartBounds(v,"tank",out var tc,out var ts))
      Detail(v,"TankCap",PrimitiveType.Cylinder,
             new Vector3(tc.x,tc.y+ts.y*0.5f,tc.z+ts.z*0.12f),
             new Vector3(.11f,.018f,.11f),chrome,default,0.75f);
    if(PartBounds(v,"seat",out var sc,out var ss))
      for(int i=0;i<3;i++)
        Detail(v,"SeatSeam",PrimitiveType.Cube,
               new Vector3(sc.x,sc.y+ss.y*0.5f,sc.z-ss.z*0.28f+i*ss.z*0.28f),
               new Vector3(ss.x*0.92f,.012f,.022f),new Color(.30f,.30f,.33f));
    // rear hugger: arc of slim segments over the rear tyre
    for(int i=0;i<5;i++){ float a=Mathf.Lerp(-55f,55f,i/4f)*Mathf.Deg2Rad;
      Detail(v,"RearHugger",PrimitiveType.Cube,
             new Vector3(0,-.25f+Mathf.Cos(a)*.375f,-.85f-Mathf.Sin(a)*.375f),
             new Vector3(.17f,.025f,.20f),dark,new Vector3(Mathf.Rad2Deg*a,0f,0f)); }
    Detail(v,"ChainGuard",PrimitiveType.Cube,new Vector3(-.15f,-.24f,-.52f),
           new Vector3(.025f,.09f,.62f),dark);
    Detail(v,"PlateLight",PrimitiveType.Cube,new Vector3(0,.30f,-1.02f),
           new Vector3(.12f,.035f,.03f),new Color(.95f,.93f,.80f),default,0.7f);
    // exhaust header spring coils
    for(int i=0;i<3;i++)
      Detail(v,"ExhaustSpring",PrimitiveType.Cylinder,
             new Vector3(.18f,-.38f,-.02f-i*.07f),
             new Vector3(.068f,.012f,.068f),chrome,new Vector3(90f,0f,0f),0.7f); // p73 fits slimmer header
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
    Detail(pivot.transform,"Hub",PrimitiveType.Cylinder,Vector3.zero,
           new Vector3(.11f,.08f,.11f),new Color(.30f,.30f,.33f),
           new Vector3(0,0,90f),0.6f);
    return pivot.transform; }
  // Phase 16 delivery-box branding: the plain slab dominated the
  // chase view. Parts are placed from the box renderer's real
  // bounds (FBX or greybox, no guessed size) and parented TO the
  // box node with import-scale compensation, so PassengerView
  // hiding the box hides the branding too and lean follows free.
  // Lid rim + top handle + rear latch/reflectors + dark corner
  // bumpers (rounded corners) break the faces up without shrinking
  // the box itself.
  // Phase 21 side art: the FBX BoxLogoR/L/Back decal planes import
  // with a blank cream material (texture link lost) and, being
  // siblings of the box node, no longer match it after the phase-20
  // shrink -- the chase view showed a blank slab. They are hidden
  // and replaced by three textured quads (وصّلها art, 512px in
  // Resources) parented TO the box, sized from its real bounds,
  // square so the Arabic never stretches, proud of the face by
  // 25mm so no z-fight with the bevelled face, one shared material. The rider's blank
  // BackLogo plane gets the same material. Disc/stripes/chevrons
  // that used to fake branding are gone (fewer renderers).
  void BuildDeliveryBoxDetail(){
    Transform v=visual?visual:transform; Transform box=null;
    foreach(var t in v.GetComponentsInChildren<Transform>(true))
      if(t.name=="DeliveryBox"&&t.gameObject.activeInHierarchy){ box=t; break; }
    if(!box) return;
    Material artMat=null;
    var artTex=Resources.Load<Texture2D>("Textures/delivery_box");
    if(artTex){
      artMat=new Material(Shader.Find("Universal Render Pipeline/Lit")
                          ??Shader.Find("Standard"));
      artMat.color=Color.white; artMat.mainTexture=artTex;
      if(artMat.HasProperty("_BaseMap")) artMat.SetTexture("_BaseMap",artTex);
      SetFinish(artMat,0.55f,0.10f); // phase32 satin box wrap, not matte card
      if(artMat.HasProperty("_Cull")) artMat.SetInt("_Cull",0); }
    foreach(var t in v.GetComponentsInChildren<Transform>(true)){
      if(t.name.StartsWith("BoxLogo")) t.gameObject.SetActive(false);
      else if(t.name=="BackLogo"&&artMat){
        var br=t.GetComponentInChildren<Renderer>();
        if(br) br.sharedMaterial=artMat; } }
    // phase 20: the box dominated the chase view vs the rider. Shrink
    // it ~12% (0.50x0.54x0.46 -> ~0.44x0.48x0.41 + lid), drop it back
    // onto the rack and nudge it forward so the overhang shrinks;
    // trim below is measured from the shrunk bounds. Chevrons kept.
    if(box.localScale.magnitude>2f||box.GetComponentInChildren<Renderer>()){
      var pre=box.GetComponentInChildren<Renderer>();
      float preHy=pre?pre.bounds.size.y*0.5f:0.23f;
      ScaleAlongAxes(box,0.80f,0.84f,0.82f); // p214 slimmer box, rider visible
      box.position+=v.up*(-preHy*0.16f)+v.forward*0.04f; }
    var rend=box.GetComponentInChildren<Renderer>(); if(!rend) return;
    Bounds b=rend.bounds;
    Vector3 c=v.InverseTransformPoint(b.center);
    // size in visual axes (visual is unscaled; bounds are world AABB,
    // exact enough at rest pose before any lean is applied)
    Vector3 sz=new Vector3(b.size.x,b.size.y,b.size.z);
    if(sz.x<0.25f||sz.x>1.1f||sz.y<0.25f||sz.y>1.1f||sz.z<0.25f||sz.z>1.2f)
      return; // unexpected node: leave the model alone
    var white=new Color(.93f,.94f,.95f);
    var dark=new Color(.13f,.13f,.15f); var red=new Color(.85f,.12f,.10f);
    void BoxPart(string n,PrimitiveType type,Vector3 off,Vector3 scale,
                 Color col,Vector3 euler=default,float smooth=0.4f){
      var go=GameObject.CreatePrimitive(type); go.name=n;
      Destroy(go.GetComponent<Collider>());
      go.transform.SetParent(box,false);
      go.transform.localPosition=box.InverseTransformPoint(
        v.TransformPoint(c+off));
      go.transform.localRotation=Quaternion.Inverse(box.rotation)*
        v.rotation*Quaternion.Euler(euler);
      Vector3 ls=box.lossyScale;
      go.transform.localScale=new Vector3(
        scale.x/Mathf.Max(0.001f,Mathf.Abs(ls.x)),
        scale.y/Mathf.Max(0.001f,Mathf.Abs(ls.y)),
        scale.z/Mathf.Max(0.001f,Mathf.Abs(ls.z)));
      go.GetComponent<Renderer>().sharedMaterial=DetailMat(col,smooth); }
    float hx=sz.x/2f, hy=sz.y/2f, hz=sz.z/2f;
    // phase 21 art quad: parented to the box like BoxPart, but the
    // local scale is solved per axis from the parent lossy scale
    // rotated into quad space (|S * R_local e_i|), so the quad
    // lands at exactly w x h metres whatever the FBX import axes.
    void BoxArt(string n,Vector3 off,float w,float h,Vector3 euler){
      if(!artMat) return;
      var go=GameObject.CreatePrimitive(PrimitiveType.Quad); go.name=n;
      var qc=go.GetComponent<Collider>(); if(qc){ qc.enabled=false; Destroy(qc); }
      go.transform.SetParent(box,false);
      go.transform.localPosition=box.InverseTransformPoint(
        v.TransformPoint(c+off));
      Quaternion local=Quaternion.Inverse(box.rotation)*
        v.rotation*Quaternion.Euler(euler);
      go.transform.localRotation=local;
      Vector3 ls=box.lossyScale; float[] want={w,h,1f}; var scale=new Vector3();
      for(int i=0;i<3;i++){
        Vector3 axis=local*(i==0?Vector3.right:i==1?Vector3.up:Vector3.forward);
        float f=Mathf.Sqrt(Mathf.Pow(ls.x*axis.x,2f)+Mathf.Pow(ls.y*axis.y,2f)
                           +Mathf.Pow(ls.z*axis.z,2f));
        scale[i]=want[i]/Mathf.Max(0.001f,f); }
      go.transform.localScale=scale;
      var r=go.GetComponent<Renderer>(); r.sharedMaterial=artMat;
      r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; }
    float artSide=Mathf.Min(sz.z,sz.y)*0.94f;
    float artRear=Mathf.Min(sz.x,sz.y)*0.94f;
    // Unity quads face -Z (transform.forward points INTO the box
    // here), so these rotY values put the textured front face
    // outward with the Arabic reading correctly, never mirrored;
    // verified in phase21 screenshots. (Standard shader has no
    // _Cull property, so orientation must be right, not fudged.)
    BoxArt("BoxArtR",new Vector3(hx+.025f,-.01f,0),artSide,artSide,
           new Vector3(0,-90f,0));
    BoxArt("BoxArtL",new Vector3(-hx-.025f,-.01f,0),artSide,artSide,
           new Vector3(0,90f,0));
    BoxArt("BoxArtBack",new Vector3(0,-.01f,-hz-.025f),artRear,artRear,
           Vector3.zero);
    // lid rim: four slim bars framing the top face
    foreach(float sx in new[]{-1f,1f}){
      BoxPart("BoxLidRim",PrimitiveType.Cube,new Vector3(sx*(hx-.015f),hy-.02f,0),
              new Vector3(.035f,.045f,sz.z*.98f),dark);
      BoxPart("BoxLidRim",PrimitiveType.Cube,new Vector3(0,hy-.02f,sx*(hz-.015f)),
              new Vector3(sz.x*.98f,.045f,.035f),dark);
      // phase 21: side/rear faces carry the real وصّلها art quad
      // (above); only small reflectors stay, at the rear top corners
      // clear of the art's text block
      BoxPart("BoxRearReflector",PrimitiveType.Cube,
              new Vector3(sx*(hx-.07f),hy-.10f,-hz-.004f),
              new Vector3(.09f,.05f,.012f),red,default,0.7f);
    }
    // top carry handle: two posts + rounded grip bar
    foreach(float sx in new[]{-1f,1f})
      BoxPart("BoxHandlePost",PrimitiveType.Cylinder,
              new Vector3(sx*.11f,hy+.025f,0),new Vector3(.035f,.03f,.035f),dark);
    BoxPart("BoxHandle",PrimitiveType.Capsule,new Vector3(0,hy+.065f,0),
            new Vector3(.045f,.09f,.045f),dark,new Vector3(0,0,90f));
    // rear latch + hinge knuckles + bottom skid rails
    // latch sits on the lid seam, clear of the rear art's wordmark
    BoxPart("BoxLatch",PrimitiveType.Cube,new Vector3(0,hy-.045f,-hz-.010f),
            new Vector3(.08f,.07f,.02f),dark,default,0.6f);
    BoxPart("BoxLatchPlate",PrimitiveType.Cube,new Vector3(0,hy-.045f,-hz-.018f),
            new Vector3(.045f,.04f,.012f),new Color(.62f,.64f,.68f),default,0.7f);
    foreach(float sx in new[]{-1f,1f}){
      BoxPart("BoxHinge",PrimitiveType.Cylinder,
              new Vector3(sx*hx*.55f,hy-.03f,hz+.002f),
              new Vector3(.05f,.05f,.05f),dark,new Vector3(0,0,90f));
      BoxPart("BoxSkidRail",PrimitiveType.Cube,
              new Vector3(sx*hx*.55f,-hy-.008f,0),
              new Vector3(.06f,.025f,sz.z*.85f),dark);
      // corner bumpers: dark spheres round off all 8 vertical corners
      foreach(float sy in new[]{-1f,1f}) foreach(float szz in new[]{-1f,1f})
        BoxPart("BoxCorner",PrimitiveType.Sphere,
                new Vector3(sx*hx,sy*(hy-.03f),szz*hz),
                Vector3.one*.065f,dark);
    }
    // phase 20 bevel-ish trim: 45-degree edge bars on the four
    // vertical corners, lid seam band around the upper third, and a
    // recessed rear panel frame -- the slab edges catch light like a
    // moulded top-box instead of a sharp cube. ~20 cubes, shared mats.
    foreach(float sx in new[]{-1f,1f}) foreach(float szz in new[]{-1f,1f})
      BoxPart("BoxEdgeBar",PrimitiveType.Cube,
              new Vector3(sx*(hx-.008f),0f,szz*(hz-.008f)),
              new Vector3(.045f,sz.y*.92f,.045f),dark,
              new Vector3(0f,45f,0f));
    foreach(float sx in new[]{-1f,1f}){
      BoxPart("BoxLidSeam",PrimitiveType.Cube,
              new Vector3(sx*(hx+.003f),hy-.085f,0),
              new Vector3(.012f,.028f,sz.z*.96f),dark);
      BoxPart("BoxLidSeam",PrimitiveType.Cube,
              new Vector3(0,hy-.085f,sx*(hz+.003f)),
              new Vector3(sz.x*.96f,.028f,.012f),dark);
      // rear panel frame uprights (chevrons stay inside the frame)
      BoxPart("BoxRearFrame",PrimitiveType.Cube,
              new Vector3(sx*(hx-.035f),-.02f,-hz-.003f),
              new Vector3(.03f,sz.y*.78f,.012f),dark); }
    BoxPart("BoxRearFrame",PrimitiveType.Cube,
            new Vector3(0,-hy+.045f,-hz-.003f),
            new Vector3(sz.x*.86f,.03f,.012f),dark);
    // reflective band across the lid top edge, visible from behind/above
    BoxPart("BoxTopReflector",PrimitiveType.Cube,
            new Vector3(0,hy+.002f,-hz+.05f),
            new Vector3(sz.x*.70f,.012f,.045f),white,default,0.7f);
  }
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
    // lamp emission, quantized: materials are written only when the
    // state actually changes (blink edge / brake / night), not per frame.
    // Brake light bright under brake/handbrake/engine-braking, dim
    // running light at night; indicators blink into the steered side at
    // town speed (auto-cancel as speed/steer drops); lens glows dimly
    // as a daytime runner with the spot off.
    bool brakingNow=braking||handbrake||throttle<-0.25f;
    bool blink=(Time.time*1.7f)%1f<0.55f;
    bool indActive=Mathf.Abs(steerT)>0.55f&&SpeedKmh<32f;
    bool indL=blink&&indActive&&steerT<0f, indR=blink&&indActive&&steerT>0f;
    int state=(LightsOn?1:0)|(brakingNow?2:0)|(indL?4:0)|(indR?8:0);
    if(state!=lampState){ lampState=state;
      if(lensMat&&lensMat.HasProperty("_EmissionColor"))
        lensMat.SetColor("_EmissionColor",LightsOn
          ?new Color(2.2f,1.9f,1.1f):new Color(0.55f,0.5f,0.35f));
      if(tailMat&&tailMat.HasProperty("_EmissionColor"))
        tailMat.SetColor("_EmissionColor",brakingNow
          ?new Color(2.6f,0.25f,0.2f)
          :LightsOn?new Color(0.85f,0.12f,0.1f):new Color(0.18f,0.03f,0.03f));
      if(indMatL) indMatL.SetColor("_EmissionColor",
        indL?new Color(2.2f,1.1f,0.15f):Color.black);
      if(indMatR) indMatR.SetColor("_EmissionColor",
        indR?new Color(2.2f,1.1f,0.15f):Color.black); }
    UpdatePuffs(dt);
    UpdateVisual(Mathf.Min(dt,0.05f));
  }
  // Render-rate visual pose. Inputs arrive at fixed-step rate; exp-damped
  // copies interpolate them across render frames without adding lag the
  // rider can feel (rates are high; this removes steps, not response).
  void UpdateVisual(float dt){
    if(dt<=0f) return;
    steerVis=DampF(steerVis,steer,18f,dt);
    leanVis=DampF(leanVis,lean,14f,dt);
    throttleVis=DampF(throttleVis,throttle,14f,dt);
    wheelieVis=DampF(wheelieVis,WheelieAmount,14f,dt);
    stoppieVis=DampF(stoppieVis,StoppieAmount,14f,dt);
    float speedK=Mathf.Clamp01(Mathf.Abs(fsVis)/12f);
    // roll builds a touch faster than it recovers: the settle back
    // to upright is where steppiness showed in close chase
    float leanCap=BikeClasses.LeanMax[BikeClass];
    float leanTarget=Mathf.Clamp(-steerVis*leanCap*speedK-leanVis*18f,-leanCap-4f,leanCap+4f); // p230
    leanDegSm=DampF(leanDegSm,leanTarget,
      Mathf.Abs(leanTarget)>Mathf.Abs(leanDegSm)?9f:6f,dt);
    LeanDegrees=leanDegSm;
    pitchSm=DampF(pitchSm,-SlopeDegrees*0.55f-wheelieVis*30f+stoppieVis*17f
      +(braking||handbrake?4.2f*speedK:0f)      // fork dive p202
      -Mathf.Max(0f,throttleVis)*2.8f*speedK   // squat on power
      -Mathf.Clamp(accelSm,-6f,6f)*0.35f,8f,dt);
    // suspension: spring kicked by vertical-velocity breaks (landing,
    // kerb), plus a small distance-tied road bob and idle engine shake
    float vy=rb?rb.linearVelocity.y:0f;
    float dVy=vy-prevVy; prevVy=vy;
    if(Mathf.Abs(dVy)>0.9f) suspVel-=Mathf.Clamp(dVy,-4f,4f)*0.22f;
    int steps=dt>0.02f?2:1; float h=dt/steps;
    for(int i=0;i<steps;i++){
      suspVel+=(-95f*suspY-11f*suspVel)*h;
      suspY=Mathf.Clamp(suspY+suspVel*h,-0.08f,0.08f); }
    roadPhase+=fsVis*dt;
    float bobRoad=groundedVis
      ?(Mathf.Sin(roadPhase*2.6f)*0.009f
        +Mathf.Sin(roadPhase*6.1f+1.3f)*0.0045f)*speedK:0f;
    float idleShake=groundedVis&&Mathf.Abs(fsVis)<1f
      ?Mathf.Sin(Time.time*43f)*0.0022f*(0.4f+Mathf.Max(0f,throttleVis)):0f;
    if(visual){ visual.localRotation=Quaternion.Euler(pitchSm,0f,LeanDegrees);
      visual.localPosition=visualBasePos
        +Vector3.up*(suspY+bobRoad+idleShake-Mathf.Clamp(accelSm,-6f,6f)*0.004f); }
    // wheel spin states: surface speed eases to road speed on the ground;
    // airborne front free-spins down, rear spins up under throttle, and
    // the handbrake visibly locks the rear while the bike still slides
    if(!groundedVis||wheelieVis>0.4f)
      frontSpinVel*=Mathf.Exp(-0.35f*dt);
    else frontSpinVel=DampF(frontSpinVel,
      fsVis*(stoppieVis>0.4f?0.25f:1f),28f,dt);
    if(!groundedVis)
      rearSpinVel=DampF(rearSpinVel,fsVis+Mathf.Max(0f,throttleVis)*7f,3f,dt);
    else if(handbrake&&Mathf.Abs(fsVis)>2f)
      rearSpinVel=DampF(rearSpinVel,fsVis*0.1f,16f,dt);
    else rearSpinVel=DampF(rearSpinVel,fsVis*(braking?0.82f:1f),28f,dt);
    float spinF=frontSpinVel*dt/wheelRadiusF*Mathf.Rad2Deg;
    float spinR=rearSpinVel*dt/wheelRadiusR*Mathf.Rad2Deg;
    // spin about the bike's world right axis: correct for both the FBX
    // wheels (unknown local axes) and the primitive fallback
    Vector3 axle=visual?visual.right:transform.right;
    if(frontWheel) frontWheel.Rotate(axle,spinF,Space.World);
    if(rearWheel) rearWheel.Rotate(axle,spinR,Space.World);
    if(spokeF) spokeF.Rotate(spinF,0f,0f,Space.Self);
    if(spokeR) spokeR.Rotate(spinR,0f,0f,Space.Self);
    // phase 19: mirrors buzz with engine/speed (tiny, exp-following the
    // same idle shake so they never detach from their stalks visually)
    float mirrorBuzz=groundedVis?(Mathf.Sin(Time.time*47f)*0.0035f
      *(0.35f+Mathf.Max(0f,throttleVis))+Mathf.Sin(Time.time*31f)*0.002f*speedK):0f;
    for(int i=0;i<mirrorParts.Count&&i<mirrorBasePos.Count;i++)
      if(mirrorParts[i]) mirrorParts[i].localPosition=
        mirrorBasePos[i]+Vector3.up*mirrorBuzz;
    if(handlebar){ // bar angle tapers with speed (counter-steer range);
      // applied as a yaw delta in visual axes over the model's base pose
      barSm=DampF(barSm,(steerVis*34f+leanVis*8f-Mathf.Sign(steerVis)*DriftAmount*10f)
        /(1f+Mathf.Abs(fsVis)*0.055f),13f,dt);
      if(handlebarWired&&visual)
        handlebar.rotation=visual.rotation*Quaternion.Euler(0f,barSm,0f)
          *Quaternion.Inverse(visual.rotation)*handlebarBase;
      else handlebar.localRotation=Quaternion.Euler(0f,barSm,0f); }
  }

  void FixedUpdate(){
    float dt=Time.fixedDeltaTime;
    // p219 ugly-audit: external teleports (interiors/respawn/tests) moved
    // only the Transform; physics snapped the bike back and the camera
    // ended up inside walls (phase218 night/golden/ramadan all the same
    // green wall). A >2.5m transform/rigidbody split can only be a
    // teleport, so the body follows it.
    if(rb&&(transform.position-rb.position).sqrMagnitude>6.25f){
      rb.position=transform.position; rb.rotation=transform.rotation;
      rb.linearVelocity=Vector3.zero; rb.angularVelocity=Vector3.zero; }
    if(Mathf.Abs(throttleT)>0.05f||braking||handbrake) rb.WakeUp(); // p216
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
    // p216 two-wheel ground sample: normal/slope + surface identity.
    // Roads are visual skins over one ground collider, so surface is
    // read from city layout (road grid pitch 78, market x=39, corniche
    // north) plus named bridge/landing colliders when present.
    Grounded=false; groundNormal216=Vector3.up; int groundSamples=0;
    foreach(float zo in new[]{0.68f,-0.68f}){
      Vector3 origin=transform.position+fwd*zo+Vector3.up*0.35f;
      int gn=Physics.RaycastNonAlloc(origin,Vector3.down,groundHits,1.2f);
      float best=999f; RaycastHit bestHit=default; bool found=false;
      for(int i=0;i<gn;i++){ var t=groundHits[i].transform;
        if(t==transform||t.IsChildOf(transform)) continue;
        if(groundHits[i].normal.y<0.35f) continue;
        if(groundHits[i].distance<best){best=groundHits[i].distance;bestHit=groundHits[i];found=true;} }
      if(found&&best<1.08f){ Grounded=true; groundSamples++;
        groundNormal216+=bestHit.normal;
        string hn=bestHit.transform.name.ToLowerInvariant();
        if(hn.Contains("bridge")||hn.Contains("landing")) SurfaceName="bridge";
      } }
    if(groundSamples>0) groundNormal216=(groundNormal216-Vector3.up).normalized;
    if(groundNormal216.sqrMagnitude<0.01f) groundNormal216=Vector3.up;
    SlopeDegrees=Grounded?Vector3.Angle(Vector3.up,groundNormal216)
      *Mathf.Sign(Vector3.Dot(fwd,groundNormal216)+0.0001f)*-1f:0f;
    if(SurfaceName!="bridge"||!Grounded){
      Vector3 pp=transform.position;
      float dxRoad=Mathf.Abs(pp.x-Mathf.Round(pp.x/78f)*78f);
      float dzRoad=Mathf.Abs(pp.z-Mathf.Round(pp.z/78f)*78f);
      float roadDist=Mathf.Min(dxRoad,dzRoad);
      if(Mathf.Abs(pp.x-39f)<9f) SurfaceName="market-stone";
      else if(pp.z>316f) SurfaceName="corniche-tile";
      else if(roadDist<7f) SurfaceName="asphalt";
      else if(roadDist<10.2f) SurfaceName="sidewalk";
      else SurfaceName="alley-paving";
    }
    SurfaceGrip=SurfaceName switch{"asphalt"=>1f,"bridge"=>0.96f,
      "sidewalk"=>0.93f,"corniche-tile"=>0.90f,"market-stone"=>0.87f,_=>0.84f};
    rolling216=SurfaceName switch{"asphalt"=>0.008f,"bridge"=>0.009f,
      "sidewalk"=>0.013f,"corniche-tile"=>0.015f,"market-stone"=>0.018f,_=>0.022f};
    // p216 load: passenger/heavy cargo only counts on the dropoff leg
    LoadFactor=1f;
    var job216=OjolEgypt.Jobs.JobSystem.I?.Active;
    if(job216!=null&&job216.stage==OjolEgypt.Jobs.JobStage.ToDropoff){
      LoadFactor=job216.heavy?1.28f
        :(job216.type==OjolEgypt.Jobs.JobType.Passenger
          ||job216.type==OjolEgypt.Jobs.JobType.VipPassenger
          ||job216.type==OjolEgypt.Jobs.JobType.SchoolRun)?1.22f
        :job216.type==OjolEgypt.Jobs.JobType.Catering?1.18f
        :job216.fragile?1.06f:1.04f;
      LoadFactor=1f+(LoadFactor-1f)*BikeClasses.LoadMul[BikeClass]; } // p230 sport hates cargo
    // p216 landing: air time + impact scrub/damage/suspension kick
    if(!Grounded){ airTimer+=dt; AirTime=airTimer; }
    else if(!wasGrounded216){
      LastLandingImpact=Mathf.Max(0f,-prevVy216); LandingCount++;
      if(airTimer>0.18f){
        suspVel-=Mathf.Clamp(LastLandingImpact*0.035f,0f,0.35f);
        float scrub=Mathf.Clamp01((LastLandingImpact-3.5f)/14f)*0.35f;
        Vector3 lv=rb.linearVelocity;
        rb.linearVelocity=new Vector3(lv.x*(1f-scrub),lv.y,lv.z*(1f-scrub));
        if(LastLandingImpact>7.5f)
          d.bikeHealth=Mathf.Max(10f,d.bikeHealth-(LastLandingImpact-7.5f)*1.6f);
        if(LastLandingImpact>4.5f) OnImpact?.Invoke(LastLandingImpact*0.7f);
      }
      airTimer=0f; AirTime=0f;
    }
    wasGrounded216=Grounded; prevVy216=vel.y;
    bool hardBrake=(braking||handbrake)&&fs>7f;

    // wheelie/stoppie amounts (light: capped pitch, need speed + intent)
    float wheelieTarget=wheelieIn&&throttle>0.25f&&fs>3f
      ?Mathf.Clamp01(throttle):0f;
    float stoppieTarget=(stoppieIn||hardBrake)&&fs>6f&&throttle<=0.1f?1f:0f;
    // exp-damped (phase 16): pitch eases into/out of wheelie and
    // stoppie instead of the linear ramp's hard stop at the cap
    WheelieAmount=DampF(WheelieAmount,wheelieTarget,
      wheelieTarget>WheelieAmount?2.4f:3.8f,dt);
    StoppieAmount=DampF(StoppieAmount,stoppieTarget,
      stoppieTarget>StoppieAmount?3.2f:4.2f,dt);

    if(Grounded){
      float mass=rb.mass;
      Vector3 driveDir=Vector3.ProjectOnPlane(fwd,groundNormal216);
      driveDir=driveDir.sqrMagnitude>0.01f?driveDir.normalized:fwd;
      float healthF=d.bikeHealth<40f?0.82f:d.bikeHealth<70f?0.93f:1f;
      float loadAccel=healthF/Mathf.Sqrt(LoadFactor);
      float wet216=WeatherSystem.I?WeatherSystem.I.Wetness:0f;
      bool propelling=false;
      if(d.fuel>0f){
        float topNow=topSpeeds[tier]*BikeClasses.TopMul[BikeClass]*(1f-(LoadFactor-1f)*0.10f)*healthF; // p230
        if(throttle>0f&&fs<topNow){ propelling=true;
          // torque curve: strong launch, tapers near top speed; p216
          // wheelspin cap on wet/low-grip surfaces, load/health aware
          float curve=1f-Mathf.Clamp01(fs/topNow)*0.55f;
          float boost=1f+WheelieAmount*0.15f;
          float spinCap=Mathf.Clamp01(SurfaceGrip*(1f-0.35f*wet216)+0.25f);
          rb.AddForce(driveDir*throttle*accelerations[tier]*BikeClasses.AccelMul[BikeClass]*curve*boost
            *loadAccel*spinCap*mass*0.55f);
        } else if(throttle<0f){
          if(fs>1.2f) // rolling forward: S is the brake first
            rb.AddForce(-driveDir*Mathf.Abs(throttle)*brakeForce*mass*0.4f
              *(SurfaceGrip*(1f-0.25f*wet216))/Mathf.Sqrt(LoadFactor));
          else if(fs>-reverseTopSpeed){ // then reverse, capped
            propelling=true;
            rb.AddForce(driveDir*throttle*accelerations[tier]*BikeClasses.AccelMul[BikeClass]*0.45f*loadAccel*mass*0.55f); }
        }
        if(propelling)
          d.fuel=Mathf.Max(0f,d.fuel-Mathf.Abs(throttle)*dt
            *OjolEgypt.Economy.EconomySystem.FuelDrainPerSecond
            *BikeClasses.FuelMul[BikeClass] // p230 old sips, sport drinks
            *(throttle<0f?0.5f:1f)); // slow drain, anti-grind
      }
      // p216 ABS: on wet/low-grip, brake force pulses instead of
      // locking; stoppie (front load) brakes harder, load brakes longer
      float brakeGrip=SurfaceGrip*(1f-0.30f*wet216)
        *(WeatherSystem.I?WeatherSystem.I.GripMultiplier:1f);
      AbsActive=braking&&Mathf.Abs(fs)>6f&&brakeGrip<0.82f;
      float absPulse=AbsActive?0.72f+0.28f*Mathf.Sin(Time.time*28f):1f;
      if(braking&&vel.magnitude>0.3f)
        rb.AddForce(-vel.normalized*brakeForce*BikeClasses.BrakeMul[BikeClass]*mass*0.4f*brakeGrip
          *absPulse*(1f+StoppieAmount*0.18f)/Mathf.Sqrt(LoadFactor));
      if(handbrake&&vel.magnitude>0.3f)
        rb.AddForce(-vel.normalized*handbrakeForce*BikeClasses.BrakeMul[BikeClass]*mass*0.4f
          *Mathf.Clamp01(brakeGrip+0.25f)/Mathf.Sqrt(LoadFactor));
      if((braking||handbrake)&&Mathf.Abs(throttle)<0.05f){
        // smooth hold under ~7 km/h so stops/parked bike don't creep
        Vector3 hv=new Vector3(vel.x,0f,vel.z);
        if(hv.magnitude<2f) rb.linearVelocity=new Vector3(
          hv.x*Mathf.Exp(-6f*dt),vel.y,hv.z*Mathf.Exp(-6f*dt));
      }
      if(Mathf.Abs(fs)>0.3f){
        // p216 rolling resistance by surface/load + quadratic aero;
        // engine braking only when throttle closed (coast still rolls)
        float roll=9.81f*rolling216*LoadFactor;
        float aero=0.0035f*fs*Mathf.Abs(fs);
        float engine=(Mathf.Abs(throttle)<0.05f&&!braking&&!handbrake)
          ?0.45f+Mathf.Abs(fs)*0.014f:0f;
        rb.AddForce(-driveDir*Mathf.Sign(fs)*(roll+aero+engine)*mass); }

      // steering: authority falls with speed, handbrake/wheelie trade-offs,
      // body lean adds yaw so Q/E actually helps tighten a corner.
      float authority=(steerRate+10f)/(1f+Mathf.Abs(fs)*0.04f);
      if(handbrake) authority*=1.6f;
      authority*=1f-WheelieAmount*0.65f;
      authority*=Mathf.Clamp01(SurfaceGrip+0.15f)/Mathf.Sqrt(LoadFactor);
      if(d.bikeHealth<40f) authority*=1f+Mathf.Sin(Time.time*9f)*0.05f; // worn wobble
      float crawl=Mathf.Clamp01(Mathf.Abs(fs)/2.5f);
      float yawRate=(steer*authority+lean*16f*crawl
                    +steer*38f*(1f-crawl)*Mathf.Clamp01(Mathf.Abs(throttle)*2f)) // p215 low-speed weave
                    *Mathf.Sign(Mathf.Abs(fs)>0.05f?fs:1f)
                    *Mathf.Max(crawl,Mathf.Abs(throttle)>0.1f?0.35f:0f);
      if(Mathf.Abs(fs)>0.4f||Mathf.Abs(throttle)>0.1f)
        rb.MoveRotation(rb.rotation
          *Quaternion.Euler(0f,yawRate*dt,0f));

      // lateral grip: kill sideways slide; handbrake cuts it (drift),
      // rain/dust scale it via WeatherSystem.
      float gripNow=grip*BikeClasses.GripMul[BikeClass]*SurfaceGrip*(1f-0.28f*wet216) // p230
                    *(WeatherSystem.I?WeatherSystem.I.GripMultiplier:1f)
                    *(handbrake?0.16f:1f)*(1f-WheelieAmount*0.3f)
                    *(1f+StoppieAmount*0.10f)/Mathf.Sqrt(LoadFactor);
      Vector3 lateral=transform.right*Vector3.Dot(vel,transform.right);
      rb.AddForce(-lateral*gripNow*mass*0.35f);
    }

    // p216 kerb/ramp assist: low obstacle ahead + clear above = climb
    // it (sidewalk/kerb), tall obstacle stays a wall. Speed-gated.
    if(Grounded&&Mathf.Abs(fs)>1.2f&&Mathf.Abs(fs)<11f){
      Vector3 lowO=transform.position+Vector3.up*0.16f;
      bool lowHit=Physics.Raycast(lowO,fwd*Mathf.Sign(fs),0.85f);
      bool highHit=Physics.Raycast(transform.position+Vector3.up*0.62f,
                                   fwd*Mathf.Sign(fs),0.85f);
      if(lowHit&&!highHit)
        rb.linearVelocity+=Vector3.up*Mathf.Clamp(Mathf.Abs(fs)*0.16f,0.5f,1.5f)*dt*8f;
    }
    // p216 air control: gentle yaw/pitch authority, no throttle drive
    if(!Grounded&&airTimer>0.12f){
      rb.MoveRotation(rb.rotation*Quaternion.Euler(0f,steer*16f*dt,0f));
      rb.AddForce(-vel*0.012f*rb.mass); // aero only
    }
    float lat=Vector3.Dot(vel,transform.right);
    DriftAmount=DampF(DriftAmount,Mathf.Clamp01(Mathf.Abs(lat)/6f)
      *(Mathf.Abs(fs)>3f?1f:0f),8f,dt);
    accelSm=DampF(accelSm,Mathf.Clamp((fs-prevFs)/dt,-9f,9f),5f,dt);
    LongitudinalAccel=accelSm; prevFs=fs;
    // visual pose is posed at render rate in UpdateVisual; publish the
    // fixed-step state it interpolates from
    fsVis=fs; groundedVis=Grounded;
    // p215 unstuck: throttle held but not moving -> gentle hop back out
    if(Grounded&&Mathf.Abs(throttle)>0.5f&&vel.magnitude<0.7f){
      stuckTimer+=dt;
      if(stuckTimer>2.2f){ stuckTimer=0f; UnstuckCount++;
        rb.linearVelocity=new Vector3(-fwd.x*2.2f,1.4f,-fwd.z*2.2f);
        rb.position+=Vector3.up*0.18f;
        if(OjolEgypt.UI.Toast.I) OjolEgypt.UI.Toast.I.Show("طلعناك من الزنقة يا كابتن"); }
    } else stuckTimer=0f;
    // p215 near-miss غرزة: pass a car close at speed -> small bonus
    nearMissTimer-=dt;
    if(nearMissTimer<=0f){ nearMissTimer=0.12f;
      if(Mathf.Abs(fs)>4f){
        foreach(var col in Physics.OverlapSphere(transform.position,3.1f)){
          var ai=col.GetComponentInParent<OjolEgypt.AI.TrafficAI>();
          if(!ai||nearMissCd.Contains(ai.GetInstanceID())) continue;
          Vector3 rel=ai.transform.position-transform.position; rel.y=0f;
          float ahead=Vector3.Dot(rel,fwd);
          float lat215=Mathf.Abs(Vector3.Dot(rel,transform.right));
          if(Mathf.Abs(ahead)<2.6f&&lat215>0.85f&&lat215<2.1f
             &&Mathf.Abs(fs-ai.Speed)>2.5f){
            nearMissCd.Add(ai.GetInstanceID()); NearMissCount++;
            SaveSystem.Data.money+=2;
            if(OjolEgypt.UI.Toast.I)
              OjolEgypt.UI.Toast.I.ShowCash("غرزة! +2 ج.م");
            if(Systems.AudioManager.I) Systems.AudioManager.I.Cash();
          } }
        if(nearMissCd.Count>60) nearMissCd.Clear();
      } }
  }
  void OnCollisionEnter(Collision c){
    CollisionCount++;
    float impact=c.relativeVelocity.magnitude;
    // p215 forgiving bounce: reflect only part of the normal velocity,
    // keep tangential slide so walls/cars deflect instead of trapping
    if(c.contactCount>0&&impact>1.6f){
      Vector3 n=c.GetContact(0).normal; n.y=0f;
      if(n.sqrMagnitude>0.01f){ n.Normalize();
        Vector3 v=rb.linearVelocity;
        float vn=Vector3.Dot(v,n);
        if(vn<0f) rb.linearVelocity=v-n*vn*1.28f; } }
    if(impact>3f&&Time.time>=impactCooldown){
      impactCooldown=Time.time+0.3f; OnImpact?.Invoke(impact); }
    if(impact>6f&&Time.time>=damageCooldown){
      damageCooldown=Time.time+1f;
      SaveSystem.Data.bikeHealth=Mathf.Max(10f,
        SaveSystem.Data.bikeHealth-(impact-6f)*2.2f*LoadFactor); SaveSystem.Save(); }
  }
  void OnCollisionStay(Collision c){ // p216 scrape: grinding a wall
    scrapeCooldown-=Time.fixedDeltaTime;
    float rel=c.relativeVelocity.magnitude;
    if(rel>4f&&scrapeCooldown<=0f){ scrapeCooldown=0.5f;
      SaveSystem.Data.bikeHealth=Mathf.Max(10f,SaveSystem.Data.bikeHealth-0.7f);
      OnImpact?.Invoke(rel*0.45f); } }
 }
}
