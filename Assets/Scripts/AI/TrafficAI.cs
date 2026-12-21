using System.Collections.Generic; using UnityEngine; using OjolEgypt.City; using OjolEgypt.Core; using OjolEgypt.Systems;
namespace OjolEgypt.AI {
 public enum VehicleKind { Car, Microbus, TukTuk, Truck, Taxi, Police, Pickup, Trailer, Van }
 // Lane-following traffic on the city grid with obstacle braking + horn-ready events.
 // Motion polish: wheels spin about their axle at road speed (named wheel
 // meshes in the FBX models, "Wheel"/"Hubcap" in the primitive fallback),
 // front wheels visibly steer into turns, the body pitches under
 // accel/braking, rolls outward in turns, and rides a small road-surface
 // bob; pull-away is eased and each driver cruises at a slightly different
 // speed so platoons don't move as one block.
 // Phase 14 detail: working lights (headlights at dusk/night + daytime
 // runners on some drivers, brake glow, turn indicators that start blinking
 // before the junction because the turn is pre-decided on approach, hazards
 // when stuck in a long queue), per-vehicle variety (scale, lane jitter,
 // following gap, plate/hubcap/glass tints from pooled shared materials).
 // Phase 17 street life: drivers yield at zebras to crossing peds (the
 // patient third also yield to peds waiting at the kerb), honk when a ped
 // forces a hard brake or a queue sleeps through a green, wander/bias
 // within their lane instead of tracking one rail line, and tuk-tuks /
 // microbuses pull to the kerb for passenger stops (hazards/indicators,
 // boarding rock, indicator + pull-out). Accel is jerk-limited so speed
 // changes ease instead of stepping; front-wheel steer is exp-damped.
 // Perf: far vehicles (>115m, still inside ChunkCuller's 180m actor range)
 // update every 3rd frame with accumulated dt, the obstacle spherecast is
 // staggered, the turn-cell key is an int (no per-frame string), and light
 // materials are only written when their quantized state actually changes.
 public class TrafficAI : MonoBehaviour {
  public VehicleKind kind; public float cruiseSpeed=9f, accel=4f, brake=10f;
  // Phase 16 density: Bootstrap spreads 48 vehicles over the whole
  // 624m city and ChunkCuller deactivates actors past 180m, so most
  // of the fleet sat frozen/invisible and streets near the player
  // felt empty. Far vehicles now recycle into a ring around the
  // player (biased ahead of the camera, fog-hidden pop-in, safe
  // gaps from the player and each other), capped so the active
  // near fleet -- and its draw/physics cost -- stays bounded.
  static readonly List<TrafficAI> All=new List<TrafficAI>();
  const int NearCap=37; // p215 denser            // p57 max vehicles kept within 135m (was 32)
  float recycleTimer; bool started;
  void OnEnable(){ if(!All.Contains(this)) All.Add(this);
    // culler reactivating a far vehicle: pull it into the ring
    // instead of letting it cruise empty streets at 160-180m
    if(started&&rng!=null) MaybeRecycle(force:false); }
  void OnDisable(){ All.Remove(this); }
  public float laneOffset=3.2f; public float blockPitch=78f; // blockSize+roadWidth
  // Bootstrap seeds the spawn avenues so the first view already has
  // traffic in both directions (phase 18); Start keeps the heading.
  public void SeedHeading(int dx,int dz){ dirX=dx; dirZ=dz; headingValid=false;
    transform.rotation=Quaternion.LookRotation(new Vector3(dx,0,dz)); }
  public float Speed=>speed;
  public static float EventSpeedMul=1f; // p204 events: iftar/wedding/market traffic pace
  public float AccelSm=>accelSm; public bool BrakeLit=>brakeLit; // p202 metrics
 public bool Turning=>turnActive; public float SteerVis=>steerVis; public int DirX=>dirX; public int DirZ=>dirZ; // p215 metrics
  bool brakeLit; // m/s, for audio/camera consumers
  public bool JunctionHeld{get;private set;} // p64 anti-gridlock hold (test/diagnostic)
  public float LeaderGap{get;private set;}=999f; // p64 analytic queue gap
  float HalfLen=>kind switch{VehicleKind.Trailer=>5.6f,VehicleKind.Truck=>3.4f,
    VehicleKind.Pickup=>2.5f,VehicleKind.Microbus=>2.4f,VehicleKind.Van=>2.1f,_=>2.2f};
  float speed; int dirX=1, dirZ=0; System.Random rng;
  float blockedFor, hornCooldown; long lastTurnCell=long.MinValue;
  readonly List<Transform> wheels=new List<Transform>();
  readonly List<Transform> frontWheels=new List<Transform>();
  float wheelRadius=0.42f, baseY, prevSpeed, accelSm, pitchSm, rollSm;
  float bobPhase, prevYaw, yawRateSm, steerVis, wobblePhase; bool yawValid;
 Vector3 headingSm; bool headingValid; // phase 19 turn smoothing
  float followGap=7f; bool blockedCache; int framePhase;
  // phase 17: lane life, service stops, yielding, honk manners
  float laneBias, laneBiasSm, laneBiasTimer, wanderPhase, accelState;
  float yieldDist=-1f, yieldHornCd, greenHornTimer=-1f; bool yieldToWaiter, wasLightStop;
  int svcState; float svcTimer, svcDwell, svcStopAlong, svcK, svcElapsed;
  static Camera camCache; static float lastHornAt=-99f;
  static Camera Cam(){ if(!camCache) camCache=Camera.main; return camCache; }
  static float DampF(float cur,float target,float rate,float dt)=>
    Mathf.Lerp(cur,target,1f-Mathf.Exp(-rate*dt));
  // Any vehicle bearing down on a point (a zebra line) inside its lane
  // corridor within `seconds` of travel? PedestrianAI's gap check.
  // Stopped/queueing vehicles don't count: peds weave through queues.
  public static bool VehicleApproaching(Vector3 point,float seconds){
   for(int i=0;i<All.Count;i++){ var v=All[i];
     if(!v||!v.isActiveAndEnabled||v.speed<1.2f) continue;
     Vector3 fwd=new Vector3(v.dirX,0,v.dirZ);
     Vector3 rel=point-v.transform.position; rel.y=0f;
     float ahead=Vector3.Dot(rel,fwd);
     if(ahead<0f||ahead>5f+v.speed*seconds) continue;
     if(rel.sqrMagnitude-ahead*ahead<3.6f*3.6f) return true; }
   return false; }
  void Honk(){ // fleet-wide throttle: a street of horns is just noise
   if(Time.time-lastHornAt<1.4f) return; lastHornAt=Time.time;
   if(OjolEgypt.Systems.AudioManager.I)
     OjolEgypt.Systems.AudioManager.I.TrafficHorn(transform.position,kind); }
  // p215 turning arc: quadratic bezier entry->corner->exit lane
 bool turnActive; float turnT,turnLen=10f,turnCap=4f; Vector3 turnFrom,turnCtrl,turnTo; int turnDirX,turnDirZ;
 float pendingDt; float lightCheckTimer; bool lightsOn, daytimeRunner;
  // pre-decided turn: rolled on approach so indicators can blink in time
  long plannedCell=long.MinValue; int plannedDirX, plannedDirZ, plannedSide; // side: -1 left, +1 right, 0 straight
  // light materials cloned per vehicle (state differs); tint-only materials
  // (plate/hubcap/glass) come from a static pool keyed by source+tint bucket
  class Lamp { public Material mat; public Color baseCol; public int kind; } // 0 head 1 tail 2 indicator L 3 indicator R
  readonly List<Lamp> lamps=new List<Lamp>();
  int lampState=-1;
  static readonly Dictionary<string,Material> tintPool=new Dictionary<string,Material>();

  void Start(){ rng=new System.Random(GetInstanceID()); cruiseSpeed=kind switch{VehicleKind.TukTuk=>7f,VehicleKind.Microbus=>8f,VehicleKind.Truck=>6.5f,VehicleKind.Taxi=>10f,VehicleKind.Police=>10.5f,VehicleKind.Pickup=>9f,VehicleKind.Trailer=>6f,VehicleKind.Van=>8.5f,_=>9.5f};
   // per-driver variety: +-10% cruise, +-15% pull-away eagerness, own lane
   // jitter and following gap (patient vs bumper-hugging Cairo drivers)
   cruiseSpeed*=0.90f+(float)rng.NextDouble()*0.20f;
   accel*=0.85f+(float)rng.NextDouble()*0.30f;
   bool big=kind==VehicleKind.Trailer||kind==VehicleKind.Truck;
   laneOffset+=(float)(rng.NextDouble()*2-1)*(big?0.15f:0.32f);
   followGap=5.8f+(float)rng.NextDouble()*2.8f;
   wobblePhase=(float)rng.NextDouble()*20f;
   daytimeRunner=rng.NextDouble()<0.35;
   yieldToWaiter=rng.NextDouble()<0.35; // patient third yield at the kerb
   wanderPhase=(float)rng.NextDouble()*20f;
   laneBiasTimer=2f+(float)rng.NextDouble()*10f;
   svcTimer=kind==VehicleKind.TukTuk?14f+(float)rng.NextDouble()*26f
     :kind==VehicleKind.Microbus?18f+(float)rng.NextDouble()*34f:1e9f;
   framePhase=Mathf.Abs(GetInstanceID())%3;
   // slight size variety so identical models don't read as clones
   if(kind!=VehicleKind.Trailer){
     float s=0.98f+(float)rng.NextDouble()*0.05f;
     transform.localScale*=s; }
   baseY=transform.position.y;
   VehicleVariants.AddCloseUpDetail(gameObject,kind); // phase 19 merged overlay
   CollectWheels(); CollectLampsAndTints();
   // Phase 58 renderer budget: collapse the static body + every trim
   // batch into one mesh per material. Wheels (spin/steer), lamps
   // (per-vehicle cloned emission materials) and sirens (toggled)
   // stay live; everything else is rigid with the body.
   StaticCombiner.Combine(transform,"P58Body",t=>{
    string n=t.name.ToLowerInvariant();
    return IsWheel(t.name)||n.Contains("headlight")||n.Contains("headlamp")
     ||n.Contains("taillight")||n.Contains("taillens")||n.Contains("tail_lens")
     ||n.Contains("indicator")||n.Contains("blinker")
     ||t.name=="SirenR"||t.name=="SirenB"; });
   // Phase 59: each wheel subtree (tyre/disc/hub/rim/holes) merges
   // under its own spinning pivot -- spin/steer untouched.
   foreach(var w in wheels) if(w)
    StaticCombiner.Combine(w,"P59Wheel");
   started=true; recycleTimer=1f+(float)rng.NextDouble()*3f;
   MaybeRecycle(force:true); } // start near the player, not across the city
  // Move this vehicle to a lane point in the 55-125m ring around
  // the camera (ahead-biased) when it is far away and the near
  // fleet is below cap. Returns false (retry later) if no safe
  // spot was found. Never places within 48m of the player (65m
  // for police, outside their 48m sight range) or 16m of traffic.
  bool MaybeRecycle(bool force){
   var cam=Cam(); if(!cam||kind==VehicleKind.Trailer&&!force&&
      (transform.position-cam.transform.position).sqrMagnitude<150f*150f)
     return false;
   Vector3 cp=cam.transform.position;
   float d2=(transform.position-cp).sqrMagnitude;
   if(!force&&d2<132f*132f) return false; // p57 recycle sooner: streets stay populated
   if(force&&d2<135f*135f) return false; // already near: stay put
   int near=0;
   foreach(var o in All) if(o!=this&&o.isActiveAndEnabled&&
     (o.transform.position-cp).sqrMagnitude<135f*135f) near++;
   if(near>=NearCap) return false;
   Vector3 fwd=cam.transform.forward; fwd.y=0f;
   if(fwd.sqrMagnitude<0.01f) fwd=Vector3.forward; fwd.Normalize();
   float minPlayer=kind==VehicleKind.Police?60f:34f; // p57 nearer ring (was 42), avenue stays alive
   for(int tries=0;tries<8;tries++){
     // aim point ahead of the player, then snap onto a real lane
     float ahead=38f+(float)rng.NextDouble()*55f; // p57 tighter ahead ring
     float side=((float)rng.NextDouble()*2f-1f)*38f;
     Vector3 aim=cp+fwd*ahead+new Vector3(fwd.z,0f,-fwd.x)*side;
     bool ns=rng.NextDouble()<0.5;
     int sign=rng.NextDouble()<0.5?-1:1;
     Vector3 pos;
     if(ns){ float road=Mathf.Round(aim.x/blockPitch)*blockPitch;
       pos=new Vector3(road+laneOffset*sign,baseY,aim.z); }
     else { float road=Mathf.Round(aim.z/blockPitch)*blockPitch;
       pos=new Vector3(aim.x,baseY,road-laneOffset*sign); }
     if(Mathf.Abs(pos.x)>330f||Mathf.Abs(pos.z)>330f) continue;
     // p64: never recycle into/just before a junction -- that was a
     // stacking source (vehicle materialises in crossing traffic)
     float jx=Mathf.Abs(pos.x-Mathf.Round(pos.x/blockPitch)*blockPitch);
     float jz=Mathf.Abs(pos.z-Mathf.Round(pos.z/blockPitch)*blockPitch);
     if(jx<20f&&jz<20f) continue;
     Vector3 rel=pos-cp; rel.y=0f;
     if(rel.sqrMagnitude<minPlayer*minPlayer||
        rel.sqrMagnitude>120f*120f) continue;
     // p215 never pop in inside the view cone at readable distance
     if(rel.sqrMagnitude<88f*88f&&Vector3.Dot(rel.normalized,fwd)>0.45f) continue;
     bool clash=false;
     foreach(var o in All){ if(o==this||!o.isActiveAndEnabled) continue;
       Vector3 r=o.transform.position-pos; r.y=0f;
       float gap=(kind==VehicleKind.Trailer||o.kind==VehicleKind.Trailer)
         ?22f:13f; // p57 denser platoons, still queue-safe gaps
       if(r.sqrMagnitude<gap*gap){ clash=true; break; } }
     if(clash) continue;
     dirX=ns?0:sign; dirZ=ns?sign:0;
     transform.position=pos;
     transform.rotation=Quaternion.LookRotation(new Vector3(dirX,0,dirZ));
     speed=cruiseSpeed*0.85f; prevSpeed=speed; blockedFor=0f;
     accelState=0f; svcState=0; svcK=0f; yieldDist=-1f; greenHornTimer=-1f;
     blockedCache=false; plannedCell=long.MinValue; plannedSide=0; turnActive=false;
     lastTurnCell=long.MinValue; yawValid=false; pendingDt=0f; headingValid=false;
     return true;
   }
   return false; }
  // Topmost wheel-ish nodes only: FBX wheels carry disc/hub/tyre children
  // that follow the parent, while the primitive fallback has flat Wheel +
  // Hubcap siblings (each spins about its own centre, on the axle line).
  // Rotating about the vehicle's world right axis works whatever local
  // orientation the importer gave the mesh. Spare wheels must not spin.
  void CollectWheels(){
   float radiusSum=0f; int radiusCount=0;
   foreach(var t in GetComponentsInChildren<Transform>(true)){
    if(t==transform||!IsWheel(t.name)) continue;
    bool nested=false;
    for(var a=t.parent;a!=null&&a!=transform;a=a.parent)
     if(IsWheel(a.name)){ nested=true; break; }
    if(nested) continue;
    wheels.Add(t);
    if(transform.InverseTransformPoint(t.position).z>0.4f) frontWheels.Add(t);
    var r=t.GetComponent<Renderer>();
    if(r){ radiusSum+=r.bounds.size.y*0.5f; radiusCount++; } }
   if(radiusCount>0) wheelRadius=Mathf.Clamp(radiusSum/radiusCount,0.20f,0.62f);
   else wheelRadius=kind switch{VehicleKind.TukTuk=>0.28f,
     VehicleKind.Truck=>0.55f,VehicleKind.Trailer=>0.52f,_=>0.42f}; }
  static bool IsWheel(string name){ string n=name.ToLowerInvariant();
   return (n.Contains("wheel")||n.Contains("hubcap"))
     &&!n.Contains("steering")&&!n.Contains("arch")&&!n.Contains("spare")
     &&!n.Contains("mudflap")&&!n.Contains("trim"); }
  // Find lamp/plate/hubcap/glass renderers by the model naming convention
  // (HeadlightLens/DtlTailLens/Indicator/FrontPlate/... and the primitive
  // fallback's Headlight/Taillight/Plate/Hubcap). Lamp materials are cloned
  // once per vehicle (deduped by source) so brake/indicator state is ours;
  // tint-only parts share pooled clones so 48 vehicles don't mint materials.
  void CollectLampsAndTints(){
   var lampClones=new Dictionary<int,Material>();
   // phase 19: tints multiply the textured plate/hub/glass, so keep them
   // near-white -- the old orange taxi tint washed the plate digits out
   // to a blank slab at close range.
   Color plateTint=kind==VehicleKind.Taxi?new Color(1f,0.94f,0.88f)
     :kind==VehicleKind.Police?new Color(0.92f,0.96f,1f)
     :rng.NextDouble()<0.55?Color.white:new Color(0.96f,0.98f,1f);
   Color hubTint=rng.NextDouble()<0.4?new Color(0.55f,0.55f,0.58f)        // steelies
     :rng.NextDouble()<0.5?Color.white:new Color(0.88f,0.85f,0.80f);
   Color glassTint=new Color(0.92f+(float)rng.NextDouble()*0.08f,
                             0.95f+(float)rng.NextDouble()*0.05f,1f);
   foreach(var r in GetComponentsInChildren<Renderer>(true)){
    string n=r.name.ToLowerInvariant();
    int lampKind=n.Contains("headlight")||n.Contains("headlamp")?0
      :n.Contains("taillight")||n.Contains("taillens")||n.Contains("tail_lens")?1
      :n.Contains("indicator")||n.Contains("blinker")?2:-1;
    if(lampKind==2) lampKind=transform.InverseTransformPoint(r.transform.position).x<0f?2:3;
    if(lampKind>=0){
      var ms=r.sharedMaterials; bool changed=false;
      for(int i=0;i<ms.Length;i++){ if(!ms[i]) continue;
        int id=ms[i].GetInstanceID();
        if(!lampClones.TryGetValue(id,out var clone)){
          clone=new Material(ms[i]); lampClones[id]=clone;
          lamps.Add(new Lamp{mat=clone,baseCol=ms[i].color,kind=lampKind}); }
        ms[i]=clone; changed=true; }
      if(changed) r.sharedMaterials=ms;
      continue; }
    Color? tint=n.Contains("plate")&&!n.Contains("skid")?plateTint
      :n.Contains("hubcap")?hubTint
      :n.Contains("glass")?glassTint:(Color?)null;
    if(tint==null) continue;
    var mats=r.sharedMaterials; bool any=false;
    for(int i=0;i<mats.Length;i++){ if(!mats[i]) continue;
      string key=mats[i].GetInstanceID()+"|"+tint.Value.r.ToString("F2")
                +","+tint.Value.g.ToString("F2")+","+tint.Value.b.ToString("F2");
      if(!tintPool.TryGetValue(key,out var pooled)){
        pooled=new Material(mats[i]);
        pooled.color=new Color(Mathf.Min(1f,mats[i].color.r*tint.Value.r),
          Mathf.Min(1f,mats[i].color.g*tint.Value.g),
          Mathf.Min(1f,mats[i].color.b*tint.Value.b),mats[i].color.a);
        tintPool[key]=pooled; }
      mats[i]=pooled; any=true; }
    if(any) r.sharedMaterials=mats; }
  }
  // Drive lamp emission from state; quantized so materials are only touched
  // on an actual change (blink edge, brake step, dusk) not every frame.
  void UpdateLamps(float dt,bool braking,bool hazard,int indOverride=99){
   lightCheckTimer-=dt;
   if(lightCheckTimer<=0f){ lightCheckTimer=1f;
     float h=SaveSystem.Data.dayTime;
     lightsOn=h>=17.5f||h<6.5f||daytimeRunner; }
   bool blinkOn=(Time.time*1.6f)%1f<0.55f;
   int indSide=hazard?3:indOverride!=99?indOverride:plannedSide;
   bool indL=blinkOn&&(indSide==3||indSide<0), indR=blinkOn&&(indSide==3||indSide>0);
   int state=(lightsOn?1:0)|(braking?2:0)|(indL?4:0)|(indR?8:0);
   if(state==lampState) return; lampState=state;
   foreach(var l in lamps){
     float glow=l.kind switch{
       0=>lightsOn?2.4f:0f,
       1=>braking?3.6f:lightsOn?0.9f:0.12f,
       2=>indL?3f:0f,
       _=>indR?3f:0f };
     if(l.mat.HasProperty("_EmissionColor")){
       if(glow>0f) l.mat.EnableKeyword("_EMISSION");
       l.mat.SetColor("_EmissionColor",l.baseCol*glow); }
     else l.mat.color=l.baseCol*(1f+glow*0.35f); } }

  void Update(){
    float dt=Time.deltaTime; if(dt<=0f) return;
    // staggered density check (before the 180m culler kills us):
    // a vehicle left >150m behind re-rings around the player
    recycleTimer-=dt;
    if(recycleTimer<=0f){ recycleTimer=2f+(float)rng.NextDouble()*3f;
      if(MaybeRecycle(force:false)) return; }
    // far LOD: beyond 115m the motion detail is invisible; run at 1/3 rate
    // with accumulated dt (ChunkCuller deactivates actors past ~180m).
    var cam=Cam();
    if(cam&&(transform.position-cam.transform.position).sqrMagnitude>115f*115f
       &&(Time.frameCount+framePhase)%3!=0){ pendingDt+=dt; return; }
    dt+=pendingDt; pendingDt=0f;
    Vector3 fwd=new Vector3(dirX,0,dirZ);
    // cast from the nose so long vehicles (trailer/truck) brake in time;
    // staggered to every other frame per vehicle, result cached between
    float halfLen=HalfLen;
    if((Time.frameCount+framePhase)%2==0||speed<0.5f){
      blockedCache=Physics.SphereCast(transform.position+fwd*(halfLen-1.2f)+Vector3.up*0.8f,1.1f,fwd,out var hit,followGap)
                 && hit.transform!=transform && !hit.collider.isTrigger;
      // zebra yield: nearest crossing (or, for patient drivers, waiting)
      // ped in our corridor; list is tiny, this rides the cast cadence
      yieldDist=PedestrianAI.CrossingAhead(transform.position,fwd,32f,yieldToWaiter);
    }
    bool blocked=blockedCache;
    // gentle cruise wobble: no driver holds an exact speed
    float target=blocked?0f:cruiseSpeed*EventSpeedMul*(1f+0.03f*Mathf.Sin(Time.time*0.23f+wobblePhase)); // p204
    // obey the traffic light at the next intersection ahead: ease to a stop
    // with the nose at the stop line (13m from centre, before the crosswalk).
    // Yellow only stops us if we still have room; once past the line we clear
    // the junction. Queueing behind a stopped car is the spherecast above.
    bool lightStop=false;
    bool ns=dirZ!=0; int sign=ns?dirZ:dirX;
    float along=ns?transform.position.z:transform.position.x;
    float cross=ns?transform.position.x:transform.position.z;
    float centreAhead=(sign>0?Mathf.Ceil((along+1f)/blockPitch)
                             :Mathf.Floor((along-1f)/blockPitch))*blockPitch;
    float distCentre=(centreAhead-along)*sign;
    if(kind!=VehicleKind.Police){
     float centre=(sign>0?Mathf.Ceil((along+13.1f)/blockPitch):Mathf.Floor((along-13.1f)/blockPitch))*blockPitch;
     float dist=(centre-sign*13f-along)*sign; // metres to the stop line
     if(dist<20f){
      var centrePos=ns?new Vector3(Mathf.Round(cross/blockPitch)*blockPitch,0,centre)
                      :new Vector3(centre,0,Mathf.Round(cross/blockPitch)*blockPitch);
      var state=TrafficLights.StateAt(centrePos,ns);
      if(state==TrafficLights.State.Red||(state==TrafficLights.State.Yellow&&dist>7f)){
       lightStop=true;
       target=Mathf.Min(target,cruiseSpeed*Mathf.Clamp01(dist/11f));
       if(dist<0.6f) target=0f;
      }
     }
    }
    // yield at the zebra: ease to a stop with the nose short of the ped,
    // earlier at speed; a ped who forces a hard brake may earn a honk
    yieldHornCd-=dt;
    if(yieldDist>0f&&svcState!=2){
     float stopDist=yieldDist-halfLen-2.3f;
     if(stopDist<Mathf.Max(11f,speed*1.9f)){
       target=Mathf.Min(target,cruiseSpeed*Mathf.Clamp01(stopDist/9.5f));
       if(stopDist<0.8f) target=0f;
       if(speed>3.5f&&stopDist<7f&&yieldHornCd<=0f){
         yieldHornCd=8f+(float)rng.NextDouble()*7f;
         if(rng.NextDouble()<0.4) Honk(); } } }
    // p64 intersection anti-stacking: (a) analytic leader matching so
    // queues keep a real gap instead of spherecast bumper-touching,
    // (b) junction reservation -- do not enter the box when a vehicle
    // is already crossing it or the exit lane beyond is queued solid
    // (gridlock: entering only stacks us across cross traffic).
    JunctionHeld=false; LeaderGap=999f;
    {
     TrafficAI leader=null; float bestAhead=1e9f;
     foreach(var o in All){ if(o==this||!o.isActiveAndEnabled) continue;
       if(o.dirX!=dirX||o.dirZ!=dirZ) continue;
       Vector3 rel=o.transform.position-transform.position; rel.y=0f;
       float ahead=Vector3.Dot(rel,fwd);
       float lat=Mathf.Abs(rel.sqrMagnitude-ahead*ahead);
       if(ahead>0f&&ahead<bestAhead&&lat<2.6f*2.6f){ bestAhead=ahead; leader=o; } } // p74 corridor covers kerb stops
     // p69 emergency corridor: crossing traffic inside a junction was
     // invisible to the same-direction leader match and could overlap.
     foreach(var o in All){ if(o==this||!o.isActiveAndEnabled) continue;
       Vector3 rel=o.transform.position-transform.position; rel.y=0f;
       float ahead=Vector3.Dot(rel,fwd);
       float lat2=Mathf.Abs(rel.sqrMagnitude-ahead*ahead);
       if(ahead>halfLen&&ahead<halfLen+o.HalfLen+5.5f&&lat2<2.45f*2.45f){ // p74
         float gap=ahead-halfLen-o.HalfLen;
         target=Mathf.Min(target,gap<1.2f?0f:cruiseSpeed*Mathf.Clamp01((gap-1.2f)/5f)); } }
     if(leader){ LeaderGap=bestAhead-halfLen-leader.HalfLen;
       float want=leader.speed*Mathf.Clamp01((LeaderGap-2.0f)/6f)
                  +Mathf.Clamp((LeaderGap-4.5f)*0.55f,0f,3f);
       // p74 stability: closing speed proportional to spare gap, so a
       // fast follower cannot arrive at the queue still carrying speed
       want=Mathf.Min(want,leader.speed+Mathf.Max(0f,(LeaderGap-3.0f)*0.45f));
       if(LeaderGap<followGap+6f) target=Mathf.Min(target,want);
       if(LeaderGap<2.1f) target=0f; }
     // junction reservation on approach (not once inside: then clear it)
     if(distCentre>13.2f&&distCentre<34f&&svcState!=2){
       float cx=ns?Mathf.Round(cross/blockPitch)*blockPitch:centreAhead;
       float cz=ns?centreAhead:Mathf.Round(cross/blockPitch)*blockPitch;
       int ex=dirX,ez=dirZ;
       if(plannedCell==CellKey(cx,cz)&&(plannedDirX!=0||plannedDirZ!=0)){
         ex=plannedDirX; ez=plannedDirZ; }
       Vector3 exitDir=new Vector3(ex,0,ez);
       Vector3 exitRight=new Vector3(ez,0,-ex);
       bool occupied=false;
       foreach(var o in All){ if(o==this||!o.isActiveAndEnabled) continue;
         Vector3 rel=o.transform.position-new Vector3(cx,0,cz); rel.y=0f;
         bool sameLane=o.dirX==dirX&&o.dirZ==dirZ;
         // crossing vehicle inside the box (not our own queue leader)
         if(!sameLane&&Mathf.Abs(rel.x)<11.5f&&Mathf.Abs(rel.z)<11.5f){
           occupied=true; break; }
         // exit lane queued beyond the junction: entering = gridlock
         float alongExit=Vector3.Dot(rel,exitDir);
         float latExit=Vector3.Dot(rel,exitRight);
         // p74: a slow-moving exit queue also blocks entry (was only
         // near-stopped <2.2m/s, so we entered and stacked across the
         // box); anything close beyond the box blocks at any speed --
         // there is no room to land behind it.
         if(Mathf.Abs(latExit-laneOffset)<2.2f&&
            ((alongExit>4f&&alongExit<26f&&o.speed<3.5f)
             ||(alongExit>2f&&alongExit<10f))){ occupied=true; break; } }
       if(occupied){ JunctionHeld=true;
         float toLine=distCentre-13.4f;
         target=Mathf.Min(target,cruiseSpeed*Mathf.Clamp01(toLine/10f));
         if(toLine<0.7f) target=0f; } }
    }
    // p74 overlap watchdog: if another vehicle is already inside our
    // footprint ahead (turn-in, recycle, queue compression), stop dead
    // instead of pushing through it -- stacking must never compound.
    foreach(var o in All){ if(o==this||!o.isActiveAndEnabled) continue;
      Vector3 rel=o.transform.position-transform.position; rel.y=0f;
      float ahead=Vector3.Dot(rel,fwd);
      float latSq=rel.sqrMagnitude-ahead*ahead;
      if(ahead>0f&&ahead<halfLen+o.HalfLen+0.6f&&latSq<1.9f*1.9f){
        target=0f; if(speed>o.speed+0.5f) speed=o.speed+0.5f; break; } }
    // p215: slow for a planned turn and start the arc at the corner
    if(plannedSide!=0&&!turnActive&&svcState==0){
      float cap=Mathf.Lerp(turnCapFor(),cruiseSpeed,Mathf.Clamp01((distCentre-9f)/16f));
      if(distCentre<25f) target=Mathf.Min(target,cap);
      if(distCentre<=14f&&speed>0.4f) BeginTurnArc(centreAhead,cross);
    }
    if(turnActive) target=Mathf.Min(target,turnCap);
    // tuk/microbus passenger stop: pull to the kerb mid-block, dwell with
    // hazards/indicator and a boarding rock, then indicate and pull out.
    // Only near the player (far stops are invisible queue chaos), never
    // in a junction, never while already queueing behind someone.
    int svcInd=99; bool svcHazard=false;
    if(svcState==0){ svcTimer-=dt;
      bool followerClose=false; // p74: kerb stop with a tailgater = rear stack
      foreach(var o in All){ if(o==this||!o.isActiveAndEnabled) continue;
        if(o.dirX!=dirX||o.dirZ!=dirZ) continue;
        Vector3 rel=o.transform.position-transform.position; rel.y=0f;
        float behind=-Vector3.Dot(rel,fwd);
        float latSq=rel.sqrMagnitude-behind*behind;
        if(behind>0f&&behind<13f&&latSq<2.6f*2.6f){ followerClose=true; break; } }
      if(svcTimer<=0f&&speed>3f&&!blocked&&!lightStop&&!followerClose
         &&distCentre>32f&&distCentre<64f
         &&(yieldDist<0f||yieldDist>26f)
         &&cam&&(transform.position-cam.transform.position).sqrMagnitude<130f*130f){
        svcState=1; svcElapsed=0f; svcStopAlong=along+sign*16f; }
      else if(svcTimer<-6f) svcTimer=6f+(float)rng.NextDouble()*10f; }
    if(svcState==1){ svcElapsed+=dt;
      float distStop=(svcStopAlong-along)*sign;
      target=Mathf.Min(target,cruiseSpeed*Mathf.Clamp01(distStop/13f));
      svcInd=1; // right indicator: pulling in
      if(distStop<0.7f||(speed<0.25f&&distStop<2.5f)){
        svcState=2; svcElapsed=0f;
        svcDwell=kind==VehicleKind.Microbus?5f+(float)rng.NextDouble()*4f
                                            :3.5f+(float)rng.NextDouble()*3.5f; }
      else if(distStop<-4f||svcElapsed>14f){ svcState=3; svcElapsed=0f; } }
    else if(svcState==2){ svcElapsed+=dt; svcDwell-=dt; target=0f;
      svcHazard=kind==VehicleKind.Microbus;
      svcInd=svcDwell<1.2f?-1:1; // last moment: left, about to pull out
      if(svcDwell<=0f){ svcState=3; svcElapsed=0f;
        if(rng.NextDouble()<0.35) Honk(); } }
    else if(svcState==3){ svcElapsed+=dt; svcInd=-1;
      target=Mathf.Min(target,cruiseSpeed*0.65f);
      if(svcK<0.08f||svcElapsed>8f){ svcState=0;
        svcTimer=kind==VehicleKind.TukTuk?22f+(float)rng.NextDouble()*28f
                                         :28f+(float)rng.NextDouble()*36f; } }
    svcK=DampF(svcK,svcState==1||svcState==2?1f:0f,0.55f,dt);
    // slept through the green? a short honk once the queue should move
    if(wasLightStop&&!lightStop&&blocked&&speed<1.2f&&greenHornTimer<0f
       &&rng.NextDouble()<0.55)
      greenHornTimer=0.7f+(float)rng.NextDouble()*1.6f;
    wasLightStop=lightStop;
    if(greenHornTimer>=0f){ greenHornTimer-=dt;
      if(greenHornTimer<0f&&blocked&&speed<1.5f) Honk(); }
    // impatient Cairo horn: stuck behind an obstacle (not a red light) for a
    // while -> spatial horn, pitch/clip by vehicle kind, long random cooldown
    hornCooldown-=dt;
    if(blocked&&!lightStop&&speed<1.5f&&svcState!=2){ blockedFor+=dt;
      if(blockedFor>2.5f&&hornCooldown<=0f){ blockedFor=0f;
        hornCooldown=Random.Range(7f,16f); Honk(); }
    } else blockedFor=0f;
    // braking stays firm (queueing safety); pull-away eases in like a real
    // driver feathering the clutch instead of a step to full accel
    float rate=target<speed?brake
      :accel*(0.45f+0.55f*Mathf.Clamp01(speed/Mathf.Max(cruiseSpeed,0.1f)));
    // jerk-limited: accel itself eases toward the demand (fast for
    // braking, gentle for pull-away) instead of stepping on/off, which
    // is what made queues surge and stops nod. Never overshoot target.
    float demand=Mathf.Clamp((target-speed)*(target<speed?3.2f:1.6f),-rate,rate);
    accelState=DampF(accelState,demand,demand<accelState?9f:3.2f,dt);
    float prevSp=speed; speed+=accelState*dt;
    if((prevSp-target)*(speed-target)<0f||speed<0f) speed=Mathf.Max(0f,target);
    if(Mathf.Abs(speed-target)<0.03f&&Mathf.Abs(accelState)<0.08f) speed=target;
    if(turnActive){
      turnT+=speed*dt/Mathf.Max(turnLen,1f);
      float u=Mathf.Clamp01(turnT), iu=1f-u;
      Vector3 arcPos=iu*iu*turnFrom+2f*iu*u*turnCtrl+u*u*turnTo;
      arcPos.y=transform.position.y; transform.position=arcPos;
      Vector3 tan=(2f*iu*(turnCtrl-turnFrom)+2f*u*(turnTo-turnCtrl));
      if(tan.sqrMagnitude>0.01f){ headingSm=tan.normalized; headingValid=true; }
      if(u>=1f){ turnActive=false; dirX=turnDirX; dirZ=turnDirZ;
        plannedCell=long.MinValue; plannedSide=0; }
    } else transform.position+=fwd*speed*dt;
    // lane life: a slow wander plus a per-driver bias that re-rolls every
    // so often (tuk-tuks weave most, trucks least), fading out through
    // junctions and in queues; a service stop overrides toward the kerb.
    laneBiasTimer-=dt;
    if(laneBiasTimer<=0f){ laneBiasTimer=10f+(float)rng.NextDouble()*16f;
      float range=kind==VehicleKind.TukTuk?0.85f
        :kind==VehicleKind.Truck||kind==VehicleKind.Trailer?0.18f:0.55f;
      laneBias=((float)rng.NextDouble()*2f-1f)*range; }
    laneBiasSm=DampF(laneBiasSm,laneBias,0.35f,dt);
    float lifeFade=Mathf.Clamp01((distCentre-13f)/10f)
                   *Mathf.Clamp01(speed/2.5f)*(1f-svcK);
    float wander=Mathf.Sin(Time.time*0.16f+wanderPhase)
      *(kind==VehicleKind.TukTuk?0.34f:0.20f)*lifeFade;
    float effOffset=Mathf.Clamp(laneOffset+laneBiasSm*lifeFade+wander
                                +svcK*0.35f,3.05f,3.85f); // p249 min keeps filtering gap genuinely clear // p249 kerb stop stays on asphalt clear of parked bay (was 5.05 = onto pavement/parked cars)
    Vector3 p=transform.position;
    float laneK=turnActive?0f:1f-Mathf.Exp(-2f*dt);
    if(dirX!=0){ float laneZ=Mathf.Round(p.z/blockPitch)*blockPitch+effOffset*Mathf.Sign(dirX)*-1f; p.z=Mathf.Lerp(p.z,laneZ,laneK); }
    else { float laneX=Mathf.Round(p.x/blockPitch)*blockPitch+effOffset*Mathf.Sign(dirZ); p.x=Mathf.Lerp(p.x,laneX,laneK); }
    // ---- body motion: pitch from accel, roll from yaw rate, road bob ----
    prevSpeed=speed;
    // p215: smoothed accel follows the jerk-limited accelState, not raw
    // speed deltas (recycle/watchdog snaps made pitch+jerk spike)
    accelSm=Mathf.Lerp(accelSm,accelState,1f-Mathf.Exp(-5f*dt));
    float soft=kind switch{VehicleKind.TukTuk=>1.45f,VehicleKind.Microbus=>1.3f,
      VehicleKind.Truck=>1.25f,VehicleKind.Trailer=>1.15f,_=>1f}; // tall/soft bodies move more
    float pitchTarget=Mathf.Clamp(-accelSm*0.8f*soft,-3.4f,4.4f); // p202 dive/squat // brake = nose dive
    Vector3 face=transform.forward;
    float yaw=Mathf.Atan2(face.x,face.z)*Mathf.Rad2Deg;
    if(yawValid){ float yawRate=Mathf.Clamp(Mathf.DeltaAngle(prevYaw,yaw)/dt,-90f,90f);
      yawRateSm=Mathf.Lerp(yawRateSm,yawRate,1f-Mathf.Exp(-4f*dt)); }
    prevYaw=yaw; yawValid=true;
    float rollTarget=Mathf.Clamp(yawRateSm*speed*0.065f*soft,-3.6f,3.6f); // lean out of the turn
    if(svcState==2) // passengers boarding/alighting rock the body
      rollTarget+=Mathf.Exp(-svcElapsed*1.1f)*Mathf.Sin(svcElapsed*8.5f)*0.9f
        +(svcDwell<1.2f?Mathf.Sin(svcElapsed*10f)*0.35f:0f);
    float bodyK=1f-Mathf.Exp(-4.5f*dt);
    pitchSm=Mathf.Lerp(pitchSm,pitchTarget,bodyK);
    rollSm=Mathf.Lerp(rollSm,rollTarget,bodyK);
    bobPhase+=speed*dt*2.2f; // ~2.9m road wavelength, tied to distance
    float bobAmp=(kind==VehicleKind.TukTuk?0.018f
      :kind==VehicleKind.Truck||kind==VehicleKind.Trailer?0.008f:0.012f)
      *Mathf.Clamp01(speed/6f);
    float idleShake=speed<0.5f?(kind==VehicleKind.TukTuk
        ?Mathf.Sin(Time.time*31f)*0.004f      // two-stroke idle buzz
        :kind==VehicleKind.Microbus||kind==VehicleKind.Van
        ?Mathf.Sin(Time.time*23f+wobblePhase)*0.0022f:0f):0f; // diesel tremor
    p.y=baseY+Mathf.Sin(bobPhase)*bobAmp
        +Mathf.Sin(bobPhase*2.7f+1.3f)*bobAmp*0.4f+idleShake;
    transform.position=p;
    // phase 19: nose swings through the turn on a damped heading vector
    // instead of snapping to the new lane direction at the cell boundary
    if(!headingValid){ headingSm=fwd; headingValid=true; }
    if(!turnActive) headingSm=Vector3.Slerp(headingSm,fwd,1f-Mathf.Exp(-2.6f*dt)).normalized;
    if(headingSm.sqrMagnitude<0.5f) headingSm=fwd;
    transform.rotation=Quaternion.Slerp(transform.rotation,
      Quaternion.LookRotation(headingSm)*Quaternion.Euler(pitchSm,0f,rollSm),
      1f-Mathf.Exp(-4.5f*dt));
    // wheels roll at road speed about the axle (vehicle right); front
    // wheels also carry a steer yaw proportional to turn rate, applied as
    // the per-frame delta so it composes with the accumulated spin
    if(speed>0.01f&&wheels.Count>0){
     float spin=speed*dt/wheelRadius*Mathf.Rad2Deg;
     Vector3 axle=transform.right;
     foreach(var w in wheels) if(w) w.Rotate(axle,spin,Space.World); }
    float steerTarget=Mathf.Clamp(yawRateSm*(turnActive?0.85f:0.5f),-30f,30f); // p215
    float steerDelta=DampF(steerVis,steerTarget,6f,dt)-steerVis;
    steerVis+=steerDelta; // damped: no wheel snap when the turn starts
    if(Mathf.Abs(steerDelta)>0.01f)
      foreach(var w in frontWheels) if(w) w.Rotate(Vector3.up,steerDelta,Space.World);
    // lamps: brake glow while shedding speed or held in a queue, hazards
    // after a long stuck spell, indicators from the pre-decided turn
    bool braking=accelSm<-0.35f||(speed<0.4f&&(blocked||lightStop))
      ||(svcState==2&&svcElapsed<1.5f); // brake held as the stop begins
    brakeLit=braking; UpdateLamps(dt,braking,blockedFor>6f||svcHazard,svcInd);
    // pre-decide the turn at the next intersection while still approaching,
    // so the indicator blinks before the junction, not inside it
    {
     along=ns?p.z:p.x; cross=ns?p.x:p.z; // refresh post-move geometry
     float centre=(sign>0?Mathf.Ceil((along+1f)/blockPitch)
                         :Mathf.Floor((along-1f)/blockPitch))*blockPitch;
     float distToCentre=(centre-along)*sign;
     long cellKey=CellKey(ns?Mathf.Round(cross/blockPitch)*blockPitch:centre,
                          ns?centre:Mathf.Round(cross/blockPitch)*blockPitch);
     if(distToCentre>6f&&distToCentre<34f&&plannedCell!=cellKey){
       plannedCell=cellKey; plannedDirX=dirX; plannedDirZ=dirZ; plannedSide=0;
       if(rng.NextDouble()<(kind==VehicleKind.Trailer?0.12:kind==VehicleKind.Truck?0.22:0.35)){
         int t=dirX;
         plannedDirX=dirZ*(rng.NextDouble()<.5?1:-1);
         plannedDirZ=t*(rng.NextDouble()<.5?1:-1);
         if(plannedDirX==0&&plannedDirZ==0){ plannedDirX=dirX; plannedDirZ=dirZ; }
         // side vs current heading: right vector of (dx,dz) is (dz,-dx)
         plannedSide=plannedDirX*dirZ-plannedDirZ*dirX;
         plannedSide=plannedSide>0?1:plannedSide<0?-1:0;
         if(plannedSide==0){ plannedDirX=dirX; plannedDirZ=dirZ; } // U-turn roll: go straight
       } }
    }
    // at intersections, execute the pre-decided turn (fallback: old roll)
    float gx=Mathf.Abs(p.x/blockPitch-Mathf.Round(p.x/blockPitch)), gz=Mathf.Abs(p.z/blockPitch-Mathf.Round(p.z/blockPitch));
    long cell=CellKey(Mathf.Round(p.x/blockPitch)*blockPitch,Mathf.Round(p.z/blockPitch)*blockPitch);
    if(!turnActive&&gx<0.03f&&gz<0.03f&&cell!=lastTurnCell){ // p215 arc owns the turn lastTurnCell=cell; // once per intersection, not per frame
      if(plannedCell==cell){
        // p74 turn guard: exit lane landed on since reservation check
        // (vehicle turned/recycled in) -- go straight instead of
        // turning into its flank and stacking across the junction.
        bool exitBlocked=false;
        if(plannedSide!=0){
          Vector3 exitDir=new Vector3(plannedDirX,0,plannedDirZ);
          Vector3 exitRight=new Vector3(plannedDirZ,0,-plannedDirX);
          Vector3 land=new Vector3(Mathf.Round(p.x/blockPitch)*blockPitch,0,
                                   Mathf.Round(p.z/blockPitch)*blockPitch)
                       +exitDir*11f+exitRight*laneOffset;
          foreach(var o in All){ if(o==this||!o.isActiveAndEnabled) continue;
            Vector3 rel=o.transform.position-land; rel.y=0f;
            if(rel.sqrMagnitude<6.5f*6.5f){ exitBlocked=true; break; } } }
        if(!exitBlocked){ dirX=plannedDirX; dirZ=plannedDirZ; }
        plannedCell=long.MinValue; plannedSide=0; }
      else if(rng.NextDouble()<(kind==VehicleKind.Trailer?0.12:kind==VehicleKind.Truck?0.22:0.35)){ int t=dirX; dirX=dirZ*(rng.NextDouble()<.5?1:-1); dirZ=t*(rng.NextDouble()<.5?1:-1); if(dirX==0&&dirZ==0) dirX=1; } }
    // wrap at city edge
    if(Mathf.Abs(p.x)>340f||Mathf.Abs(p.z)>340f){ dirX=-dirX; dirZ=-dirZ;
      plannedCell=long.MinValue; plannedSide=0; }
  }
  float turnCapFor()=>kind switch{VehicleKind.TukTuk=>4.6f,VehicleKind.Taxi=>4.4f,
    VehicleKind.Truck=>3.1f,VehicleKind.Trailer=>2.8f,VehicleKind.Microbus=>3.6f,_=>4.1f};
  // p215: build arc from current lane point through the lane-corner
  // (intersection of entry/exit lane lines) onto the exit lane.
  void BeginTurnArc(float centreAhead,float cross){
    float cx=dirZ!=0?Mathf.Round(cross/blockPitch)*blockPitch:centreAhead;
    float cz=dirZ!=0?centreAhead:Mathf.Round(cross/blockPitch)*blockPitch;
    Vector3 centre=new Vector3(cx,transform.position.y,cz);
    Vector3 f=new Vector3(dirX,0,dirZ), e=new Vector3(plannedDirX,0,plannedDirZ);
    // lane lines: entry offset right of f, exit offset right of e
    Vector3 rF=new Vector3(f.z,0,-f.x), rE=new Vector3(e.z,0,-e.x);
    // corner K = centre + rF*laneOffset + f*laneOffset? solve: K on entry
    // line (centre + rF*off + f*t) and exit line (centre + rE*off + e*s)
    // For axis turns K = centre + rF*off - e*off (checked both handedness)
    Vector3 K=centre+(rF+rE)*laneOffset; // intersection of lane lines
    float R=plannedSide>0?6.2f:9.0f; // right turns tighter than left
    if(kind==VehicleKind.Truck||kind==VehicleKind.Trailer) R+=2.2f;
    turnFrom=K-f*R; turnFrom.y=transform.position.y;
    if(Vector3.Dot(turnFrom-transform.position,f)>0.6f) return; // entry still ahead: wait, no jump
    // start from actual position if already past ideal entry (no jump back)
    if(Vector3.Dot(transform.position-turnFrom,f)>0f) turnFrom=transform.position;
    turnCtrl=K; turnTo=K+e*R; turnTo.y=transform.position.y;
    // p215 exit guard: never arc into a queued vehicle on the exit lane
    foreach(var o in All){ if(o==this||!o.isActiveAndEnabled) continue;
      Vector3 rel=o.transform.position-turnTo; rel.y=0f;
      if(rel.sqrMagnitude<7f*7f){ plannedDirX=dirX; plannedDirZ=dirZ; plannedSide=0; return; } }
    turnLen=R*1.65f; turnCap=turnCapFor(); turnT=0f;
    turnDirX=plannedDirX; turnDirZ=plannedDirZ; turnActive=true;
  }
  long CellKey(float x,float z)=>
    (long)Mathf.Round(x/blockPitch)*100000L+(long)Mathf.Round(z/blockPitch);
 }
}
