using System.Collections.Generic; using UnityEngine; using OjolEgypt.City;
namespace OjolEgypt.AI {
 // Sidewalk walkers: each ped owns a sidewalk lane (road grid pitch 78,
 // sidewalk centre 8.5m from the road centre) and walks it axis-aligned,
 // idling sometimes, turning at corners or reversing, fleeing fast bikes and
 // then drifting back to their lane. Phase 13 animation: stride phase is
 // driven by distance travelled (feet stop skating when speed changes),
 // knees bend on the recovery swing, elbows counter-swing, shoulders and
 // hips counter-rotate, the head looks around when idle / glances at a
 // passing bike / drops to a phone, idle peds chat with hand gestures or
 // shift their weight, fleeing peds flail and lean away, and a cheap
 // staggered neighbour check slows peds walking into someone ahead.
 // Phase 17 street life: peds wait at the kerb before a zebra, scan for
 // traffic, then cross (hurried, sometimes waving drivers down; the
 // impatient jaywalk after a long wait), chat in facing pairs with
 // turn-taking gestures, and some stop at the kerb as vendors beckoning
 // at passing traffic. Crossing/waiting peds register in a small static
 // list so TrafficAI can yield without scanning the whole crowd; mode
 // gestures blend in/out (no pose pops) and all smoothing is exp-damped
 // (frame-rate independent).
 public class PedestrianAI : MonoBehaviour {
  public float walkSpeed=1.4f; public Transform playerBike;
  public const float Pitch=78f, Sidewalk=8.5f, CityHalf=312f;
  enum Mode { Walk, Wait, Cross, Chat, Vendor }
  Mode mode;
  bool vertical;          // lane runs along z (constant x) vs along x
  float lane;             // constant coordinate of the sidewalk lane
  int dir=1;              // travel sign along the lane axis
  float idleTimer, phase, decideCooldown, speedSm, neighbourK=1f, checkTimer;
  int idleStyle;          // 0 chat, 1 phone, 2 weight-shift / window-shop
  float gestureSeed, headYawSm, headPitchSm;
  float recycleTimer, gaitK=1f, armK=1f, bobK=1f, leanK=1f, animK=1f;
  public float GaitVariety=>gaitK*armK*bobK; // p202 test metric
 public float SpeedSm=>speedSm; public string ModeName=>mode.ToString(); // p215
 public float AnimSpeed=>anim?anim.speed:0f; public bool HasAnim=>anim!=null;
 public float FootSlide=>anim?Mathf.Abs(anim.speed/Mathf.Max(animK,0.01f)
   -(speedSm<0.12f?1f:speedSm/1.4f)):0f;
  public static float EventSpeedMul=1f; // p204 events: iftar hurry / wedding watch / market bustle // phase 16 density + personal stride
  const int NearCap=56;         // max peds kept within 95m
  // phase 17 state
  float modeTimer, crossCentre, crossSpeedK=1f, waitCheck, sideOffset, sideTarget;
  bool crossWave, inCrossingList, chatInitiator, chatArrived, vendorArrived, talking;
  PedestrianAI partner; Vector3 chatSpot, vendorSpot; float talkSeed;
  int vendorGesture; float gestureTimer;
  float idleK, chatK, vendorK, waveK;   // gesture blends, exp-damped
  Rigidbody playerRb;
  Animator anim; Transform visual, head, armL, armR, legL, legR;
  Transform elbowL, elbowR, shinL, shinR;
  Quaternion visualBase=Quaternion.identity; // elderly hunch baked at build
  static readonly List<PedestrianAI> All=new List<PedestrianAI>();
  // peds in a carriageway (or waiting at its kerb): the yield query set.
  // Kept tiny by construction -- membership follows position/mode.
  static readonly List<PedestrianAI> Crossing=new List<PedestrianAI>();
  void OnEnable(){ if(!All.Contains(this)) All.Add(this); }
  void OnDisable(){ All.Remove(this); SetCrossingListed(false); EndSocial(); }
  // Nearest crossing/waiting ped ahead of a vehicle, as metres along its
  // heading from pos (its centre), or -1. Corridor is lane-width: a ped
  // on the far sidewalk never brakes traffic. Waiting peds only count
  // for drivers patient enough to yield at the kerb.
  public static float CrossingAhead(Vector3 pos,Vector3 fwd,float maxDist,
                                    bool includeWaiting){
   float best=-1f;
   for(int i=0;i<Crossing.Count;i++){ var p=Crossing[i];
     if(!p||!p.isActiveAndEnabled) continue;
     if(p.mode==Mode.Wait&&!includeWaiting) continue;
     Vector3 rel=p.transform.position-pos; rel.y=0f;
     float ahead=Vector3.Dot(rel,fwd);
     if(ahead<0f||ahead>maxDist) continue;
     float latSq=rel.sqrMagnitude-ahead*ahead;
     if(latSq<2.6f*2.6f&&(best<0f||ahead<best)) best=ahead; }
   return best; }
  void SetCrossingListed(bool on){
   if(on==inCrossingList) return; inCrossingList=on;
   if(on) Crossing.Add(this); else Crossing.Remove(this); }
  static float Damp(float cur,float target,float rate,float dt)=>
    Mathf.Lerp(cur,target,1f-Mathf.Exp(-rate*dt));
  void Start(){ anim=GetComponentInChildren<Animator>(); visual=transform.Find("Visual");
   if(visual){ armL=visual.Find("ArmL"); armR=visual.Find("ArmR");
               legL=visual.Find("LegL"); legR=visual.Find("LegR");
               head=visual.Find("Head");
               if(armL) elbowL=armL.Find("Elbow");
               if(armR) elbowR=armR.Find("Elbow");
               if(legL) shinL=legL.Find("Shin");
               if(legR) shinR=legR.Find("Shin"); }
   // Phase 59 ped merging: ~30 matte parts/ped -> one vertex-coloured
   // mesh per animated pivot (torso/head/upper-arm/forearm/thigh/shin),
   // so the walk cycle is untouched but 27-96 peds stop costing
   // thousands of draw calls. Child pivots are excluded subtrees.
   // Phase 68: skinned Quaternius model peds must NOT be merged (that
   // would bake the bind pose and kill the Animator); they are already
   // only ~4 skinned renderers each.
   if(visual&&!anim){
    bool IsPivot(Transform t)=>t==head||t==armL||t==armR||t==legL||t==legR;
    OjolEgypt.Systems.StaticCombiner.Combine(visual,"P59Ped",IsPivot);
    foreach(var piv in new[]{head,armL,armR,legL,legR})
     if(piv) OjolEgypt.Systems.StaticCombiner.Combine(piv,"P59Ped",
       t=>t.name=="Elbow"||t.name=="Shin");
    foreach(var piv in new[]{elbowL,elbowR,shinL,shinR})
     if(piv) OjolEgypt.Systems.StaticCombiner.Combine(piv,"P59Ped");
   }
   if(visual) visualBase=visual.localRotation;
   if(playerBike) playerRb=playerBike.GetComponent<Rigidbody>();
   phase=Random.Range(0f,6f); gestureSeed=Random.Range(0f,20f);
   idleStyle=Random.Range(0,3); checkTimer=Random.Range(0f,0.6f);
   talkSeed=Random.Range(0f,4f);
   // Snap to the nearest sidewalk lane: whichever road line is closer.
   Vector3 p=transform.position;
   float nearX=Mathf.Round(p.x/Pitch)*Pitch, nearZ=Mathf.Round(p.z/Pitch)*Pitch;
   vertical=Mathf.Abs(p.x-nearX)<Mathf.Abs(p.z-nearZ);
   lane=(vertical?nearX:nearZ)+(Random.value<0.5f?-Sidewalk:Sidewalk);
   dir=Random.value<0.5f?-1:1;
   if(vertical) p.x=lane; else p.z=lane;
   p.y=0.9f; transform.position=p;
   gaitK=Random.Range(0.82f,1.2f); // no two strides alike p202
   armK=Random.Range(0.55f,1.35f); bobK=Random.Range(0.6f,1.4f);
   leanK=Random.Range(0.6f,1.5f); animK=Random.Range(0.88f,1.14f);
   if(anim) anim.speed=animK;
   walkSpeed*=Random.Range(0.88f,1.18f); // p215 personal pace
   recycleTimer=Random.Range(1f,4f);
   MaybeRecycle(force:true); // start near the player (see TrafficAI)
   if(mode==Mode.Walk&&Random.value<0.08f) BecomeVendor();
  }
  // Phase 16 density: 80 peds spread over the whole city left the
  // player's street empty. Far peds recycle onto a sidewalk lane
  // in the 26-85m ring around the bike, ahead-biased, never within
  // 22m of the player or 2.5m of another ped, capped near count.
  bool MaybeRecycle(bool force){
   if(!playerBike) return false;
   Vector3 cp=playerBike.position;
   float d2=(transform.position-cp).sqrMagnitude;
   if(force?d2<95f*95f:d2<110f*110f) return false;
   int near=0;
   foreach(var o in All) if(o!=this&&o.isActiveAndEnabled&&
     (o.transform.position-cp).sqrMagnitude<95f*95f) near++;
   if(near>=NearCap) return false;
   Vector3 fwd=playerBike.forward; fwd.y=0f;
   if(fwd.sqrMagnitude<0.01f) fwd=Vector3.forward; fwd.Normalize();
   for(int tries=0;tries<8;tries++){
     float ahead=18f+Random.value*52f; // phase18: nearer ring
     float side=(Random.value*2f-1f)*36f;
     Vector3 aim=cp+fwd*ahead+new Vector3(fwd.z,0f,-fwd.x)*side;
     bool vert=Random.value<0.5f;
     float road=Mathf.Round((vert?aim.x:aim.z)/Pitch)*Pitch;
     float ln=road+(Random.value<0.5f?-Sidewalk:Sidewalk);
     Vector3 pos=vert?new Vector3(ln,0.9f,aim.z)
                     :new Vector3(aim.x,0.9f,ln);
     if(Mathf.Abs(pos.x)>CityHalf-8f||Mathf.Abs(pos.z)>CityHalf-8f)
       continue;
     Vector3 rel=pos-cp; rel.y=0f;
     if(rel.sqrMagnitude<16f*16f||rel.sqrMagnitude>82f*82f) continue;
     if(rel.sqrMagnitude<48f*48f&&Vector3.Dot(rel.normalized,fwd)>0.5f) continue; // p215 no pop-in in view
     bool clash=false;
     foreach(var o in All){ if(o==this||!o.isActiveAndEnabled) continue;
       Vector3 r=o.transform.position-pos; r.y=0f;
       if(r.sqrMagnitude<2.5f*2.5f){ clash=true; break; } }
     if(clash) continue;
     EndSocial(); SetCrossingListed(false); mode=Mode.Walk;
     sideOffset=sideTarget=0f; idleTimer=0f;
     vertical=vert; lane=ln; dir=Random.value<0.5f?-1:1;
     speedSm=walkSpeed; decideCooldown=2f;
     transform.position=pos;
     transform.rotation=Quaternion.LookRotation(
       vertical?new Vector3(0,0,dir):new Vector3(dir,0,0));
     // a few arrivals set up at the kerb as vendors instead of walking
     if(Random.value<0.11f) BecomeVendor();
     return true;
   }
   return false; }
  // ---- phase 17 social / crossing helpers --------------------------------
  void EndSocial(){ // break a chat pair cleanly, whichever side ends it
   if(partner){ if(partner.partner==this){ partner.partner=null;
       if(partner.mode==Mode.Chat){ partner.mode=Mode.Walk;
         partner.decideCooldown=2.5f; } }
     partner=null; }
   if(mode==Mode.Chat) mode=Mode.Walk; }
  void BecomeVendor(){
   mode=Mode.Vendor; modeTimer=Random.Range(16f,38f);
   vendorGesture=Random.Range(0,4); gestureTimer=Random.Range(2f,4f);
   vendorArrived=false;
   float road=Mathf.Round(lane/Pitch)*Pitch;
   float kerb=lane-Mathf.Sign(lane-road)*1.15f; // sidewalk edge, off carriageway
   Vector3 p=transform.position;
   vendorSpot=vertical?new Vector3(kerb,0.9f,p.z):new Vector3(p.x,0.9f,kerb); }
  Vector3 RoadDir(){ // from the lane toward its road centre
   float road=Mathf.Round(lane/Pitch)*Pitch;
   float s=-Mathf.Sign(lane-road);
   return vertical?new Vector3(s,0,0):new Vector3(0,0,s); }
  bool TryStartChat(){
   PedestrianAI best=null; float bestD=7f*7f;
   foreach(var o in All){ if(o==this||!o.isActiveAndEnabled) continue;
     if(o.mode!=Mode.Walk||o.idleTimer>0f) continue;
     float d=(o.transform.position-transform.position).sqrMagnitude;
     if(d>1.6f*1.6f&&d<bestD){ bestD=d; best=o; } }
   if(!best||Random.value<0.35f) return false; // not everyone stops to talk
   float dur=Random.Range(7f,15f);
   mode=Mode.Chat; partner=best; chatInitiator=true; chatArrived=true;
   idleTimer=0f;
   modeTimer=dur; talkSeed=Random.Range(0f,4f);
   best.mode=Mode.Chat; best.partner=this; best.chatInitiator=false;
   best.chatArrived=false; best.modeTimer=dur; best.talkSeed=talkSeed;
   best.idleTimer=0f;
   Vector3 f=transform.forward; f.y=0f;
   if(f.sqrMagnitude<0.01f) f=vertical?new Vector3(0,0,dir):new Vector3(dir,0,0);
   f.Normalize();
   best.chatSpot=transform.position+f*0.95f; best.chatSpot.y=0.9f;
   return true; }
  // Is it safe to step off the kerb? Cross traffic held by its red, or a
  // real gap in both lanes, and the player's bike not bearing down.
  bool CrossingClear(){
   float road=Mathf.Round(lane/Pitch)*Pitch;
   Vector3 centre=vertical?new Vector3(road,0,crossCentre)
                          :new Vector3(crossCentre,0,road);
   // favourable = the road being crossed has the red
   bool fav=TrafficLights.StateAt(centre,!vertical)==TrafficLights.State.Red;
   Vector3 point=vertical?new Vector3(lane,0,crossCentre)
                         :new Vector3(crossCentre,0,lane);
   if(TrafficAI.VehicleApproaching(point,fav?0.85f:2.1f)) return false;
   if(playerBike&&playerRb){
     Vector3 rel=point-playerBike.position; rel.y=0f;
     Vector3 v=playerRb.linearVelocity; v.y=0f;
     float sp=v.magnitude;
     if(sp>3.5f){ float ahead=Vector3.Dot(rel,v/sp);
       float latSq=rel.sqrMagnitude-ahead*ahead;
       if(ahead>0f&&ahead<5f+sp*1.6f&&latSq<3.2f*3.2f) return false; } }
   return true; }
  void BeginCross(bool hurried){
   mode=Mode.Cross; crossSpeedK=hurried?Random.Range(1.35f,1.55f)
                                       :Random.Range(1.08f,1.22f);
   crossWave=hurried&&Random.value<0.55f; SetCrossingListed(true); }
  void Update(){
   float dt=Time.deltaTime; if(dt<=0f) return;
   recycleTimer-=dt; // staggered: left-behind peds re-ring (fog-hidden)
   if(recycleTimer<=0f){ recycleTimer=Random.Range(2f,5f);
     if(MaybeRecycle(force:false)) return; }
   if(playerBike){
     Vector3 toPed=transform.position-playerBike.position; toPed.y=0f;
     float d=toPed.magnitude;
     if(d<5f&&playerRb&&playerRb.linearVelocity.magnitude>8f){ // jump aside
       EndSocial(); if(mode!=Mode.Cross) mode=Mode.Walk;
       chatK=vendorK=Damp(vendorK,0f,8f,dt); RefreshCrossingListed();
       Vector3 away=d>0.05f?toPed/d:transform.right;
       transform.position+=away*3.2f*dt; Face(away,dt);
       speedSm=Damp(speedSm,3.2f,8f,dt); SetAnim(speedSm); Animate(speedSm,true,dt); return;
     }
   }
   // gesture blends ease toward the current mode: no arm/head pops
   idleK=Damp(idleK,speedSm<0.12f?1f:0f,5f,dt);
   chatK=Damp(chatK,mode==Mode.Chat&&chatArrived?1f:0f,4.5f,dt);
   vendorK=Damp(vendorK,mode==Mode.Vendor&&vendorArrived?1f:0f,4.5f,dt);
   waveK=Damp(waveK,mode==Mode.Cross&&crossWave?1f:0f,5f,dt);
   switch(mode){
    case Mode.Wait: UpdateWait(dt); return;
    case Mode.Cross: UpdateCross(dt); return;
    case Mode.Chat: UpdateChat(dt); return;
    case Mode.Vendor: UpdateVendor(dt); return;
   }
   if(idleTimer>0f){ idleTimer-=dt; speedSm=Damp(speedSm,0f,6f,dt);
     SetAnim(speedSm); Animate(speedSm,false,dt); return; } // p215 ease-out keeps feet synced
   // slow down / sidestep instead of walking through the person ahead
   // (staggered check; standing pairs and vendors get a wider berth)
   checkTimer-=dt;
   if(checkTimer<=0f){ checkTimer=0.55f; neighbourK=1f; sideTarget=0f;
     Vector3 fwd=vertical?new Vector3(0,0,dir):new Vector3(dir,0,0);
     float myLat=vertical?transform.position.x:transform.position.z;
     foreach(var other in All){ if(other==this||!other.isActiveAndEnabled) continue;
       Vector3 rel=other.transform.position-transform.position; rel.y=0f;
       float ahead=Vector3.Dot(rel,fwd);
       if(ahead<0.35f||ahead>2.5f) continue; // p215 earlier
       float latSq=rel.sqrMagnitude-ahead*ahead;
       if(latSq>0.72f*0.72f) continue;
       bool standing=other.mode!=Mode.Walk||other.idleTimer>0f;
       neighbourK=standing?Mathf.Clamp01(ahead/2.2f)*0.55f
         :Mathf.Lerp(0.55f,0.92f,Mathf.Clamp01((ahead-0.5f)/1.8f)); // p215 gap-scaled
       float oLat=vertical?other.transform.position.x:other.transform.position.z;
       bool headOn=!standing&&other.vertical==vertical&&other.dir!=dir;
       // p215 right-hand rule head-on (both step to own right, no dance)
       sideTarget=headOn?(vertical?dir:-dir)*0.62f
         :(oLat>myLat?-0.58f:0.58f);
       break; }
   }
   sideOffset=Damp(sideOffset,sideTarget,3f,dt);
   float target=walkSpeed*neighbourK*EventSpeedMul; // p204
   speedSm=Damp(speedSm,target,3.5f,dt); // ease in/out, no speed pops
   // drift back to the lane (after fleeing / corner turns), walk along it
   Vector3 p=transform.position;
   if(vertical) p.x=Damp(p.x,lane+sideOffset,2.5f,dt);
   else p.z=Damp(p.z,lane+sideOffset,2.5f,dt);
   float along=(vertical?p.z:p.x)+dir*speedSm*dt;
   if(Mathf.Abs(along)>CityHalf-6f){ dir=-dir; along=Mathf.Clamp(along,-CityHalf+6f,CityHalf-6f); }
   if(vertical) p.z=along; else p.x=along;
   p.y=0.9f; transform.position=p;
   Face(vertical?new Vector3(0,0,dir):new Vector3(dir,0,0),dt);
   SetAnim(speedSm); Animate(speedSm,false,dt);
   // in a carriageway (straight across, or mid corner-turn) = yield target
   float nearCentre=Mathf.Round(along/Pitch)*Pitch;
   SetCrossingListed(Mathf.Abs(along-nearCentre)<7f);
   decideCooldown-=dt;
   // kerb decision, just before the zebra: cross properly (wait for a
   // gap / the red), stop to chat, set up as a vendor, or walk on and
   // take the old corner decision at the centre.
   float centreAhead=(dir>0?Mathf.Ceil((along+0.1f)/Pitch)
                           :Mathf.Floor((along-0.1f)/Pitch))*Pitch;
   float distKerb=(centreAhead-dir*7.6f-along)*dir;
   if(decideCooldown<=0f&&distKerb<2.6f&&distKerb>-0.5f
      &&Mathf.Abs(centreAhead)<CityHalf){
     float roll=Random.value;
     if(roll<0.52f){ crossCentre=centreAhead; mode=Mode.Wait;
       modeTimer=Random.Range(6f,11f); waitCheck=0f; // patience, then jaywalk
       SetCrossingListed(true); return; }
     if(roll<0.62f&&TryStartChat()) return;
     if(roll<0.66f){ BecomeVendor(); return; }
     decideCooldown=2.5f; // walk on; corner decision below still applies
   }
   // decisions happen at intersections (cross-road lines) or randomly idle
   float cross=Mathf.Abs(along/Pitch-Mathf.Round(along/Pitch))*Pitch;
   if(decideCooldown<=0f&&cross<speedSm*dt*0.6f&&Random.value<0.45f){ decideCooldown=2.5f;
     if(Random.value<0.25f){ idleTimer=Random.Range(1.5f,6f); idleStyle=Random.Range(0,3);
       if(idleStyle==0) TryStartChat(); }
     else if(Random.value<0.55f){ // turn the corner onto the cross sidewalk
       float crossRoad=Mathf.Round(along/Pitch)*Pitch;
       vertical=!vertical;
       lane=crossRoad+(Random.value<0.5f?-Sidewalk:Sidewalk);
       dir=Random.value<0.5f?-1:1;
     } else dir=-dir;                                              // head back
   } else if(Random.value<dt*0.01f){ idleTimer=Random.Range(1f,4f); idleStyle=Random.Range(0,3);
     if(idleStyle==0) TryStartChat(); }
  }
  void UpdateWait(float dt){
   SetCrossingListed(true);
   // ease up to the kerb line and stop there, scanning the traffic
   Vector3 p=transform.position;
   float along=vertical?p.z:p.x;
   float kerb=crossCentre-dir*7.6f;
   float dist=(kerb-along)*dir;
   float target=dist>0.15f?walkSpeed*Mathf.Clamp01(dist/1.6f):0f;
   speedSm=Damp(speedSm,target,5f,dt);
   along+=dir*speedSm*dt;
   if(vertical){ p.z=along; p.x=Damp(p.x,lane,2.5f,dt); }
   else { p.x=along; p.z=Damp(p.z,lane,2.5f,dt); }
   p.y=0.9f; transform.position=p;
   Face(vertical?new Vector3(0,0,dir):new Vector3(dir,0,0),dt);
   SetAnim(speedSm); Animate(speedSm,false,dt);
   modeTimer-=dt; waitCheck-=dt;
   if(waitCheck<=0f){ waitCheck=0.28f; // staggered gap/light check
     if(dist<0.6f&&CrossingClear()){ BeginCross(hurried:false); return; } }
   if(modeTimer<=0f) BeginCross(hurried:true); // waited long enough: go
  }
  void UpdateCross(float dt){
   SetCrossingListed(true); // fleeing may have unlisted us mid-road
   speedSm=Damp(speedSm,walkSpeed*crossSpeedK,4f,dt);
   Vector3 p=transform.position;
   float along=(vertical?p.z:p.x)+dir*speedSm*dt;
   if(vertical){ p.z=along; p.x=Damp(p.x,lane,2.5f,dt); }
   else { p.x=along; p.z=Damp(p.z,lane,2.5f,dt); }
   p.y=0.9f; transform.position=p;
   Face(vertical?new Vector3(0,0,dir):new Vector3(dir,0,0),dt);
   SetAnim(speedSm); Animate(speedSm,false,dt);
   if((along-crossCentre)*dir>7.8f){ // far kerb reached
     mode=Mode.Walk; SetCrossingListed(false);
     decideCooldown=3.5f; crossWave=false; }
  }
  void UpdateChat(float dt){
   modeTimer-=dt;
   if(!partner||!partner.isActiveAndEnabled||partner.mode!=Mode.Chat
      ||modeTimer<=0f
      ||(partner.transform.position-transform.position).sqrMagnitude>9f*9f){
     EndSocial(); decideCooldown=2.5f;
     speedSm=Damp(speedSm,0f,6f,dt); Animate(0f,false,dt); return; }
   // turn-taking: one talks (gestures), the other listens (nods)
   talking=((Time.time*0.32f+talkSeed)%2f<1f)==chatInitiator;
   RefreshCrossingListed();
   if(!chatArrived){ // partner walks over to face the initiator
     Vector3 rel=chatSpot-transform.position; rel.y=0f;
     float d=rel.magnitude;
     if(d<0.28f){ chatArrived=true; speedSm=Damp(speedSm,0f,6f,dt); }
     else { speedSm=Damp(speedSm,walkSpeed*0.85f,4f,dt);
       transform.position+=rel/d*speedSm*dt;
       Vector3 pp=transform.position; pp.y=0.9f; transform.position=pp;
       Face(rel/d,dt); }
     SetAnim(speedSm); Animate(speedSm,false,dt); return; }
   speedSm=Damp(speedSm,0f,6f,dt);
   Vector3 to=partner.transform.position-transform.position; to.y=0f;
   if(to.sqrMagnitude>0.01f) Face(to.normalized,dt);
   SetAnim(0f); Animate(0f,false,dt);
  }
  void UpdateVendor(float dt){
   modeTimer-=dt;
   if(modeTimer<=0f){ mode=Mode.Walk; decideCooldown=3f;
     Animate(0f,false,dt); return; }
   gestureTimer-=dt;
   if(gestureTimer<=0f){ gestureTimer=Random.Range(2.4f,4.6f);
     vendorGesture=Random.Range(0,4); }
   if(!vendorArrived){
     Vector3 rel=vendorSpot-transform.position; rel.y=0f;
     float d=rel.magnitude;
     if(d<0.22f){ vendorArrived=true; speedSm=Damp(speedSm,0f,6f,dt); }
     else { speedSm=Damp(speedSm,walkSpeed*0.7f,4f,dt);
       transform.position+=rel/d*speedSm*dt;
       Vector3 pp=transform.position; pp.y=0.9f; transform.position=pp;
       Face(rel/d,dt); }
     SetAnim(speedSm); Animate(speedSm,false,dt); return; }
   speedSm=Damp(speedSm,0f,6f,dt);
   // beckon at the road; a slow bike close by gets the full pitch
   Vector3 face=RoadDir();
   if(playerBike){ Vector3 rel=playerBike.position-transform.position;
     rel.y=0f;
     if(rel.sqrMagnitude<8f*8f&&playerRb
        &&playerRb.linearVelocity.magnitude<4f&&rel.sqrMagnitude>0.04f)
       face=rel.normalized; }
   Face(face,dt);
   SetAnim(0f); Animate(0f,false,dt);
  }
  // arbitrary-path modes (chat approach, fleeing): listed while actually
  // inside a carriageway band, so drivers yield to them too
  void RefreshCrossingListed(){
   Vector3 p=transform.position;
   float dx=Mathf.Abs(p.x-Mathf.Round(p.x/Pitch)*Pitch);
   float dz=Mathf.Abs(p.z-Mathf.Round(p.z/Pitch)*Pitch);
   SetCrossingListed(dx<6.8f||dz<6.8f); }
  void Face(Vector3 dir,float dt){ if(dir.sqrMagnitude>0.01f)
    transform.rotation=Quaternion.Slerp(transform.rotation,
      Quaternion.LookRotation(dir),1f-Mathf.Exp(-6f*dt)); }
  void SetAnim(float s){ if(!anim) return; anim.SetFloat("Speed",s);
   // p215 foot-slide fix: clip rate follows actual ground speed
   anim.speed=animK*(s<0.12f?1f:Mathf.Clamp(s/1.4f,0.18f,2.45f)); } // p215 wide clamp
  void Animate(float speed,bool fleeing,float dt){
   float t=Time.time+gestureSeed;
   bool walking=speed>0.08f;
   // stride length grows with speed; phase advances by distance, not time
   float stride=Mathf.Lerp(0.55f,0.95f,Mathf.Clamp01(speed/2.2f));
   if(walking) phase+=speed*dt/stride*Mathf.PI;
   else phase+=dt*1.6f;
   float amp=(walking?Mathf.Lerp(16f,34f,Mathf.Clamp01(speed/2.4f)):0f)*gaitK;
   if(fleeing) amp=42f;
   float s=Mathf.Sin(phase), c=Mathf.Cos(phase);
   if(visual&&anim){
     // Phase 68 model ped: the Walk/Idle clip carries bob/sway/lean, and
     // Visual's offset must stay put or the feet leave the pavement.
     visual.localPosition=Vector3.zero; // feet stay planted
     float mSway=walking?s*1.6f*bobK:Mathf.Sin(t*0.45f)*0.8f;
     float mCounter=walking?s*3.2f*armK:0f;
     visual.localRotation=Quaternion.Euler(walking?speed*1.4f*leanK:0f,mCounter,mSway)*visualBase;
   } else if(visual){
     // sin^2 bob: same shape as |cos| without the velocity cusp at strike
     float bobShape=c*c;
     float bob=walking?bobShape*0.055f*gaitK*bobK*Mathf.Clamp01(speed/1.4f)
                      :Mathf.Sin(t*1.7f)*0.012f;             // breathing
     float sway=walking?s*2.6f*bobK:Mathf.Sin(t*0.45f)*1.8f;     // hip sway / weight shift
     float counter=walking?s*5f*armK:0f;                          // shoulders vs hips
     float lean=fleeing?13f:walking?speed*2.2f*leanK:0f;
     if(mode==Mode.Wait) lean+=2.5f;                         // poised at the kerb
     visual.localPosition=new Vector3(0,bob,0);
     visual.localRotation=Quaternion.Euler(lean,counter,sway)*visualBase;
   }
   float idleSwing=Mathf.Sin(t*1.7f)*3f*idleK;
   float armAmp=walking?amp*0.8f*armK:idleSwing;
   float chat=(mode==Mode.Walk&&idleStyle==0)
     ?idleK*(Mathf.Sin(t*3.1f)*16f+Mathf.Sin(t*5.3f)*7f):0f;
   float phone=(mode==Mode.Walk&&idleStyle==1)?idleK:0f;
   Quaternion rotL=Quaternion.Euler(
     fleeing?-140f+s*26f:-phone*38f+s*armAmp+chat,0,8f+(fleeing?24f:0f));
   Quaternion rotR=Quaternion.Euler(
     fleeing?-140f-s*26f:-s*armAmp-chat*0.6f,0,-8f-(fleeing?24f:0f));
   if(chatK>0.001f){ // pair chat: talker gestures, listener folds arms
     float g1=Mathf.Sin(t*3.4f)*20f+Mathf.Sin(t*5.7f)*8f;
     float g2=Mathf.Sin(t*2.9f+1.3f)*16f;
     Quaternion cl=talking?Quaternion.Euler(-42f+g1,0,14f)
                          :Quaternion.Euler(-30f,0,34f);
     Quaternion cr=talking?Quaternion.Euler(-38f+g2,0,-14f)
                          :Quaternion.Euler(-34f,0,-30f);
     rotL=Quaternion.Slerp(rotL,cl,chatK);
     rotR=Quaternion.Slerp(rotR,cr,chatK); }
   if(vendorK>0.001f){ // beckon / hold goods up / rub hands / point+call
     Quaternion vl,vr;
     switch(vendorGesture){
      case 0: vl=Quaternion.Euler(-18f,0,10f);
              vr=Quaternion.Euler(-128f+Mathf.Sin(t*6.2f)*22f,0,-16f); break;
      case 1: vl=Quaternion.Euler(-118f+Mathf.Sin(t*2.2f)*7f,0,20f);
              vr=Quaternion.Euler(-118f+Mathf.Cos(t*2.2f)*7f,0,-20f); break;
      case 2: vl=Quaternion.Euler(-52f+Mathf.Sin(t*9f)*9f,0,16f);
              vr=Quaternion.Euler(-52f-Mathf.Sin(t*9f)*9f,0,-16f); break;
      default: vl=Quaternion.Euler(-14f,0,12f);
               vr=Quaternion.Euler(-84f+Mathf.Sin(t*1.8f)*5f,0,-6f); break; }
     rotL=Quaternion.Slerp(rotL,vl,vendorK);
     rotR=Quaternion.Slerp(rotR,vr,vendorK); }
   if(waveK>0.001f) // palm up to drivers while hurrying across
     rotR=Quaternion.Slerp(rotR,
       Quaternion.Euler(-96f+Mathf.Sin(t*7f)*13f,0,-18f),waveK);
   if(armL) armL.localRotation=rotL;
   if(armR) armR.localRotation=rotR;
   float elbowChat=chatK*(talking?-38f:-58f);
   float elbowVend=vendorK*(vendorGesture==2?-46f:-16f);
   if(elbowL) elbowL.localRotation=Quaternion.Euler(
     fleeing?-30f:-phone*72f-Mathf.Max(0f,c)*14f*Mathf.Clamp01(speed)-8f
       +elbowChat+elbowVend,0,0);
   if(elbowR) elbowR.localRotation=Quaternion.Euler(
     fleeing?-30f:-Mathf.Max(0f,-c)*14f*Mathf.Clamp01(speed)-8f
       +elbowChat+elbowVend,0,0);
   if(legL) legL.localRotation=Quaternion.Euler(-s*amp,0,1.5f);
   if(legR) legR.localRotation=Quaternion.Euler(s*amp,0,-1.5f);
   // knee bends most while that leg swings forward (recovery), straightens
   // at foot-strike; robe/dress kinds simply have no shin pivots
   if(shinL) shinL.localRotation=Quaternion.Euler(
     Mathf.Max(0f,-c)*(18f+26f*Mathf.Clamp01(speed/2f))*(walking?1f:0f),0,0);
   if(shinR) shinR.localRotation=Quaternion.Euler(
     Mathf.Max(0f,c)*(18f+26f*Mathf.Clamp01(speed/2f))*(walking?1f:0f),0,0);
   // head: idle look-around / phone-down / glance at a close bike;
   // waiting scans both ways, crossing watches the traffic side,
   // chat partners look at each other, vendors watch the road
   float targetYaw=walking?Mathf.Sin(t*0.23f)*10f
                          :Mathf.Sin(t*0.4f)*30f+Mathf.Sin(t*0.17f)*12f;
   float targetPitch=phone*26f+(walking?2f:Mathf.Sin(t*0.31f)*5f);
   if(mode==Mode.Wait){ targetYaw=Mathf.Sin(t*1.35f)*48f; targetPitch=2f; }
   else if(mode==Mode.Cross){ targetYaw=Mathf.Sin(t*0.9f)*26f; targetPitch=0f; }
   else if(mode==Mode.Chat&&partner){
     Vector3 rel=partner.transform.position-transform.position; rel.y=0f;
     if(rel.sqrMagnitude>0.01f)
       targetYaw=Mathf.Clamp(Vector3.SignedAngle(transform.forward,rel,Vector3.up),-40f,40f);
     targetPitch=talking?Mathf.Sin(t*3.1f)*3.5f
                        :Mathf.Abs(Mathf.Sin(t*2.6f))*6f; // listener nods
   } else if(mode==Mode.Vendor){
     targetYaw=Mathf.Sin(t*0.55f)*26f;
     targetPitch=vendorGesture==3?-7f:Mathf.Sin(t*0.8f)*4f; }
   if(playerBike&&!fleeing&&mode==Mode.Walk){
     Vector3 rel=playerBike.position-transform.position; rel.y=0f;
     if(rel.sqrMagnitude<64f){ // within 8m: turn the head toward the bike
       float localYaw=Vector3.SignedAngle(transform.forward,rel,Vector3.up);
       if(Mathf.Abs(localYaw)<75f) targetYaw=Mathf.Clamp(localYaw,-55f,55f);
     }
   }
   headYawSm=Damp(headYawSm,targetYaw,4f,dt);
   headPitchSm=Damp(headPitchSm,targetPitch,4f,dt);
   if(head) head.localRotation=Quaternion.Euler(headPitchSm,headYawSm,
     walking?-s*2f:Mathf.Sin(t*0.5f)*2f);
  } }
}
