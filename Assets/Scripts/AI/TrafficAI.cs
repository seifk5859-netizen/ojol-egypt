using System.Collections.Generic; using UnityEngine; using OjolEgypt.City; using OjolEgypt.Core;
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
  const int NearCap=32;            // max vehicles kept within 135m
  float recycleTimer; bool started;
  void OnEnable(){ if(!All.Contains(this)) All.Add(this);
    // culler reactivating a far vehicle: pull it into the ring
    // instead of letting it cruise empty streets at 160-180m
    if(started&&rng!=null) MaybeRecycle(force:false); }
  void OnDisable(){ All.Remove(this); }
  public float laneOffset=3.2f; public float blockPitch=78f; // blockSize+roadWidth
  public float Speed=>speed; // m/s, for audio/camera consumers
  float speed; int dirX=1, dirZ=0; System.Random rng;
  float blockedFor, hornCooldown; long lastTurnCell=long.MinValue;
  readonly List<Transform> wheels=new List<Transform>();
  readonly List<Transform> frontWheels=new List<Transform>();
  float wheelRadius=0.42f, baseY, prevSpeed, accelSm, pitchSm, rollSm;
  float bobPhase, prevYaw, yawRateSm, steerVis, wobblePhase; bool yawValid;
  float followGap=7f; bool blockedCache; int framePhase;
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
   framePhase=Mathf.Abs(GetInstanceID())%3;
   // slight size variety so identical models don't read as clones
   if(kind!=VehicleKind.Trailer){
     float s=0.98f+(float)rng.NextDouble()*0.05f;
     transform.localScale*=s; }
   baseY=transform.position.y;
   CollectWheels(); CollectLampsAndTints();
   started=true; recycleTimer=1f+(float)rng.NextDouble()*3f;
   MaybeRecycle(force:true); } // start near the player, not across the city
  // Move this vehicle to a lane point in the 55-125m ring around
  // the camera (ahead-biased) when it is far away and the near
  // fleet is below cap. Returns false (retry later) if no safe
  // spot was found. Never places within 48m of the player (65m
  // for police, outside their 48m sight range) or 16m of traffic.
  bool MaybeRecycle(bool force){
   var cam=Camera.main; if(!cam||kind==VehicleKind.Trailer&&!force&&
      (transform.position-cam.transform.position).sqrMagnitude<150f*150f)
     return false;
   Vector3 cp=cam.transform.position;
   float d2=(transform.position-cp).sqrMagnitude;
   if(!force&&d2<150f*150f) return false;
   if(force&&d2<135f*135f) return false; // already near: stay put
   int near=0;
   foreach(var o in All) if(o!=this&&o.isActiveAndEnabled&&
     (o.transform.position-cp).sqrMagnitude<135f*135f) near++;
   if(near>=NearCap) return false;
   Vector3 fwd=cam.transform.forward; fwd.y=0f;
   if(fwd.sqrMagnitude<0.01f) fwd=Vector3.forward; fwd.Normalize();
   float minPlayer=kind==VehicleKind.Police?65f:48f;
   for(int tries=0;tries<8;tries++){
     // aim point ahead of the player, then snap onto a real lane
     float ahead=55f+(float)rng.NextDouble()*65f;
     float side=((float)rng.NextDouble()*2f-1f)*55f;
     Vector3 aim=cp+fwd*ahead+new Vector3(fwd.z,0f,-fwd.x)*side;
     bool ns=rng.NextDouble()<0.5;
     int sign=rng.NextDouble()<0.5?-1:1;
     Vector3 pos;
     if(ns){ float road=Mathf.Round(aim.x/blockPitch)*blockPitch;
       pos=new Vector3(road+laneOffset*sign,baseY,aim.z); }
     else { float road=Mathf.Round(aim.z/blockPitch)*blockPitch;
       pos=new Vector3(aim.x,baseY,road-laneOffset*sign); }
     if(Mathf.Abs(pos.x)>330f||Mathf.Abs(pos.z)>330f) continue;
     Vector3 rel=pos-cp; rel.y=0f;
     if(rel.sqrMagnitude<minPlayer*minPlayer||
        rel.sqrMagnitude>140f*140f) continue;
     bool clash=false;
     foreach(var o in All){ if(o==this||!o.isActiveAndEnabled) continue;
       Vector3 r=o.transform.position-pos; r.y=0f;
       float gap=(kind==VehicleKind.Trailer||o.kind==VehicleKind.Trailer)
         ?26f:16f;
       if(r.sqrMagnitude<gap*gap){ clash=true; break; } }
     if(clash) continue;
     dirX=ns?0:sign; dirZ=ns?sign:0;
     transform.position=pos;
     transform.rotation=Quaternion.LookRotation(new Vector3(dirX,0,dirZ));
     speed=cruiseSpeed*0.85f; prevSpeed=speed; blockedFor=0f;
     blockedCache=false; plannedCell=long.MinValue; plannedSide=0;
     lastTurnCell=long.MinValue; yawValid=false; pendingDt=0f;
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
   Color plateTint=kind==VehicleKind.Taxi?new Color(1f,0.72f,0.45f)      // orange taxi plate
     :kind==VehicleKind.Police?new Color(0.75f,0.82f,1f)
     :rng.NextDouble()<0.55?Color.white:new Color(0.82f,0.88f,1f);        // blue-strip private plate
   Color hubTint=rng.NextDouble()<0.4?new Color(0.35f,0.35f,0.38f)        // steelies
     :rng.NextDouble()<0.5?Color.white:new Color(0.75f,0.72f,0.68f);
   Color glassTint=new Color(0.85f+(float)rng.NextDouble()*0.3f,
                             0.9f+(float)rng.NextDouble()*0.2f,1.05f);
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
  void UpdateLamps(float dt,bool braking,bool hazard){
   lightCheckTimer-=dt;
   if(lightCheckTimer<=0f){ lightCheckTimer=1f;
     float h=SaveSystem.Data.dayTime;
     lightsOn=h>=17.5f||h<6.5f||daytimeRunner; }
   bool blinkOn=(Time.time*1.6f)%1f<0.55f;
   int indSide=hazard?3:plannedSide; // 3 = both (hazard), else -1/0/+1
   bool indL=blinkOn&&(indSide==3||indSide<0), indR=blinkOn&&(indSide==3||indSide>0);
   int state=(lightsOn?1:0)|(braking?2:0)|(indL?4:0)|(indR?8:0);
   if(state==lampState) return; lampState=state;
   foreach(var l in lamps){
     float glow=l.kind switch{
       0=>lightsOn?2.4f:0f,
       1=>braking?2.6f:lightsOn?0.9f:0.12f,
       2=>indL?2.2f:0f,
       _=>indR?2.2f:0f };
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
    var cam=Camera.main;
    if(cam&&(transform.position-cam.transform.position).sqrMagnitude>115f*115f
       &&(Time.frameCount+framePhase)%3!=0){ pendingDt+=dt; return; }
    dt+=pendingDt; pendingDt=0f;
    Vector3 fwd=new Vector3(dirX,0,dirZ);
    // cast from the nose so long vehicles (trailer/truck) brake in time;
    // staggered to every other frame per vehicle, result cached between
    float halfLen=kind switch{VehicleKind.Trailer=>5.6f,VehicleKind.Truck=>3.4f,
      VehicleKind.Pickup=>2.5f,VehicleKind.Microbus=>2.4f,VehicleKind.Van=>2.1f,_=>2.2f};
    if((Time.frameCount+framePhase)%2==0||speed<0.5f)
      blockedCache=Physics.SphereCast(transform.position+fwd*(halfLen-1.2f)+Vector3.up*0.8f,1.1f,fwd,out var hit,followGap)
                 && hit.transform!=transform && !hit.collider.isTrigger;
    bool blocked=blockedCache;
    // gentle cruise wobble: no driver holds an exact speed
    float target=blocked?0f:cruiseSpeed*(1f+0.03f*Mathf.Sin(Time.time*0.23f+wobblePhase));
    // obey the traffic light at the next intersection ahead: ease to a stop
    // with the nose at the stop line (13m from centre, before the crosswalk).
    // Yellow only stops us if we still have room; once past the line we clear
    // the junction. Queueing behind a stopped car is the spherecast above.
    bool lightStop=false;
    if(kind!=VehicleKind.Police){
     bool ns=dirZ!=0; int sign=ns?dirZ:dirX;
     float along=ns?transform.position.z:transform.position.x;
     float cross=ns?transform.position.x:transform.position.z;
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
    // impatient Cairo horn: stuck behind an obstacle (not a red light) for a
    // while -> spatial horn, pitch/clip by vehicle kind, long random cooldown
    hornCooldown-=dt;
    if(blocked&&!lightStop&&speed<1.5f){ blockedFor+=dt;
      if(blockedFor>2.5f&&hornCooldown<=0f){ blockedFor=0f;
        hornCooldown=Random.Range(7f,16f);
        if(OjolEgypt.Systems.AudioManager.I)
          OjolEgypt.Systems.AudioManager.I.TrafficHorn(transform.position,kind); }
    } else blockedFor=0f;
    // braking stays firm (queueing safety); pull-away eases in like a real
    // driver feathering the clutch instead of a step to full accel
    float rate=target<speed?brake
      :accel*(0.45f+0.55f*Mathf.Clamp01(speed/Mathf.Max(cruiseSpeed,0.1f)));
    speed=Mathf.MoveTowards(speed,target,rate*dt);
    transform.position+=fwd*speed*dt;
    // keep to right lane (frame-rate independent approach)
    Vector3 p=transform.position;
    float laneK=1f-Mathf.Exp(-2f*dt);
    if(dirX!=0){ float laneZ=Mathf.Round(p.z/blockPitch)*blockPitch+laneOffset*Mathf.Sign(dirX)*-1f; p.z=Mathf.Lerp(p.z,laneZ,laneK); }
    else { float laneX=Mathf.Round(p.x/blockPitch)*blockPitch+laneOffset*Mathf.Sign(dirZ); p.x=Mathf.Lerp(p.x,laneX,laneK); }
    // ---- body motion: pitch from accel, roll from yaw rate, road bob ----
    float accelNow=(speed-prevSpeed)/dt; prevSpeed=speed;
    accelSm=Mathf.Lerp(accelSm,accelNow,1f-Mathf.Exp(-5f*dt));
    float soft=kind switch{VehicleKind.TukTuk=>1.45f,VehicleKind.Microbus=>1.3f,
      VehicleKind.Truck=>1.25f,VehicleKind.Trailer=>1.15f,_=>1f}; // tall/soft bodies move more
    float pitchTarget=Mathf.Clamp(-accelSm*0.55f*soft,-2.4f,3.2f); // brake = nose dive
    Vector3 face=transform.forward;
    float yaw=Mathf.Atan2(face.x,face.z)*Mathf.Rad2Deg;
    if(yawValid){ float yawRate=Mathf.Clamp(Mathf.DeltaAngle(prevYaw,yaw)/dt,-90f,90f);
      yawRateSm=Mathf.Lerp(yawRateSm,yawRate,1f-Mathf.Exp(-4f*dt)); }
    prevYaw=yaw; yawValid=true;
    float rollTarget=Mathf.Clamp(yawRateSm*speed*0.045f*soft,-2.6f,2.6f); // lean out of the turn
    float bodyK=1f-Mathf.Exp(-4.5f*dt);
    pitchSm=Mathf.Lerp(pitchSm,pitchTarget,bodyK);
    rollSm=Mathf.Lerp(rollSm,rollTarget,bodyK);
    bobPhase+=speed*dt*2.2f; // ~2.9m road wavelength, tied to distance
    float bobAmp=(kind==VehicleKind.TukTuk?0.018f
      :kind==VehicleKind.Truck||kind==VehicleKind.Trailer?0.008f:0.012f)
      *Mathf.Clamp01(speed/6f);
    float idleShake=kind==VehicleKind.TukTuk&&speed<0.5f
      ?Mathf.Sin(Time.time*31f)*0.004f:0f; // two-stroke idle buzz
    p.y=baseY+Mathf.Sin(bobPhase)*bobAmp
        +Mathf.Sin(bobPhase*2.7f+1.3f)*bobAmp*0.4f+idleShake;
    transform.position=p;
    transform.rotation=Quaternion.Slerp(transform.rotation,
      Quaternion.LookRotation(fwd)*Quaternion.Euler(pitchSm,0f,rollSm),
      1f-Mathf.Exp(-3.2f*dt));
    // wheels roll at road speed about the axle (vehicle right); front
    // wheels also carry a steer yaw proportional to turn rate, applied as
    // the per-frame delta so it composes with the accumulated spin
    if(speed>0.01f&&wheels.Count>0){
     float spin=speed*dt/wheelRadius*Mathf.Rad2Deg;
     Vector3 axle=transform.right;
     foreach(var w in wheels) if(w) w.Rotate(axle,spin,Space.World); }
    float steerTarget=Mathf.Clamp(yawRateSm*0.5f,-26f,26f);
    float steerDelta=steerTarget-steerVis; steerVis=steerTarget;
    if(Mathf.Abs(steerDelta)>0.01f)
      foreach(var w in frontWheels) if(w) w.Rotate(Vector3.up,steerDelta,Space.World);
    // lamps: brake glow while shedding speed or held in a queue, hazards
    // after a long stuck spell, indicators from the pre-decided turn
    bool braking=accelSm<-0.8f||(speed<0.4f&&(blocked||lightStop));
    UpdateLamps(dt,braking,blockedFor>6f);
    // pre-decide the turn at the next intersection while still approaching,
    // so the indicator blinks before the junction, not inside it
    {
     bool ns=dirZ!=0; int sign=ns?dirZ:dirX;
     float along=ns?p.z:p.x, cross=ns?p.x:p.z;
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
    if(gx<0.03f&&gz<0.03f&&cell!=lastTurnCell){ lastTurnCell=cell; // once per intersection, not per frame
      if(plannedCell==cell){ dirX=plannedDirX; dirZ=plannedDirZ;
        plannedCell=long.MinValue; plannedSide=0; }
      else if(rng.NextDouble()<(kind==VehicleKind.Trailer?0.12:kind==VehicleKind.Truck?0.22:0.35)){ int t=dirX; dirX=dirZ*(rng.NextDouble()<.5?1:-1); dirZ=t*(rng.NextDouble()<.5?1:-1); if(dirX==0&&dirZ==0) dirX=1; } }
    // wrap at city edge
    if(Mathf.Abs(p.x)>340f||Mathf.Abs(p.z)>340f){ dirX=-dirX; dirZ=-dirZ;
      plannedCell=long.MinValue; plannedSide=0; }
  }
  long CellKey(float x,float z)=>
    (long)Mathf.Round(x/blockPitch)*100000L+(long)Mathf.Round(z/blockPitch);
 }
}
