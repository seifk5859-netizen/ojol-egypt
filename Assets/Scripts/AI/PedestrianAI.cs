using System.Collections.Generic; using UnityEngine;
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
 public class PedestrianAI : MonoBehaviour {
  public float walkSpeed=1.4f; public Transform playerBike;
  public const float Pitch=78f, Sidewalk=8.5f, CityHalf=312f;
  bool vertical;          // lane runs along z (constant x) vs along x
  float lane;             // constant coordinate of the sidewalk lane
  int dir=1;              // travel sign along the lane axis
  float idleTimer, phase, decideCooldown, speedSm, neighbourK=1f, checkTimer;
  int idleStyle;          // 0 chat, 1 phone, 2 weight-shift / window-shop
  float gestureSeed, headYawSm, headPitchSm;
  float recycleTimer, gaitK=1f; // phase 16 density + personal stride
  const int NearCap=56;         // max peds kept within 95m
  Animator anim; Transform visual, head, armL, armR, legL, legR;
  Transform elbowL, elbowR, shinL, shinR;
  Quaternion visualBase=Quaternion.identity; // elderly hunch baked at build
  static readonly List<PedestrianAI> All=new List<PedestrianAI>();
  void OnEnable(){ if(!All.Contains(this)) All.Add(this); }
  void OnDisable(){ All.Remove(this); }
  void Start(){ anim=GetComponentInChildren<Animator>(); visual=transform.Find("Visual");
   if(visual){ armL=visual.Find("ArmL"); armR=visual.Find("ArmR");
               legL=visual.Find("LegL"); legR=visual.Find("LegR");
               head=visual.Find("Head");
               if(armL) elbowL=armL.Find("Elbow");
               if(armR) elbowR=armR.Find("Elbow");
               if(legL) shinL=legL.Find("Shin");
               if(legR) shinR=legR.Find("Shin"); }
   if(visual) visualBase=visual.localRotation;
   phase=Random.Range(0f,6f); gestureSeed=Random.Range(0f,20f);
   idleStyle=Random.Range(0,3); checkTimer=Random.Range(0f,0.6f);
   // Snap to the nearest sidewalk lane: whichever road line is closer.
   Vector3 p=transform.position;
   float nearX=Mathf.Round(p.x/Pitch)*Pitch, nearZ=Mathf.Round(p.z/Pitch)*Pitch;
   vertical=Mathf.Abs(p.x-nearX)<Mathf.Abs(p.z-nearZ);
   lane=(vertical?nearX:nearZ)+(Random.value<0.5f?-Sidewalk:Sidewalk);
   dir=Random.value<0.5f?-1:1;
   if(vertical) p.x=lane; else p.z=lane;
   p.y=0.9f; transform.position=p;
   gaitK=Random.Range(0.85f,1.15f); // no two strides alike
   recycleTimer=Random.Range(1f,4f);
   MaybeRecycle(force:true); // start near the player (see TrafficAI)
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
     float ahead=26f+Random.value*59f;
     float side=(Random.value*2f-1f)*48f;
     Vector3 aim=cp+fwd*ahead+new Vector3(fwd.z,0f,-fwd.x)*side;
     bool vert=Random.value<0.5f;
     float road=Mathf.Round((vert?aim.x:aim.z)/Pitch)*Pitch;
     float ln=road+(Random.value<0.5f?-Sidewalk:Sidewalk);
     Vector3 pos=vert?new Vector3(ln,0.9f,aim.z)
                     :new Vector3(aim.x,0.9f,ln);
     if(Mathf.Abs(pos.x)>CityHalf-8f||Mathf.Abs(pos.z)>CityHalf-8f)
       continue;
     Vector3 rel=pos-cp; rel.y=0f;
     if(rel.sqrMagnitude<22f*22f||rel.sqrMagnitude>95f*95f) continue;
     bool clash=false;
     foreach(var o in All){ if(o==this||!o.isActiveAndEnabled) continue;
       Vector3 r=o.transform.position-pos; r.y=0f;
       if(r.sqrMagnitude<2.5f*2.5f){ clash=true; break; } }
     if(clash) continue;
     vertical=vert; lane=ln; dir=Random.value<0.5f?-1:1;
     idleTimer=0f; speedSm=walkSpeed; decideCooldown=2f;
     transform.position=pos;
     transform.rotation=Quaternion.LookRotation(
       vertical?new Vector3(0,0,dir):new Vector3(dir,0,0));
     return true;
   }
   return false; }
  void Update(){
   float dt=Time.deltaTime;
   recycleTimer-=dt; // staggered: left-behind peds re-ring (fog-hidden)
   if(recycleTimer<=0f){ recycleTimer=Random.Range(2f,5f);
     if(MaybeRecycle(force:false)) return; }
   if(playerBike){
     Vector3 toPed=transform.position-playerBike.position; toPed.y=0f;
     float d=toPed.magnitude;
     var rb=playerBike.GetComponent<Rigidbody>();
     if(d<5f&&rb&&rb.linearVelocity.magnitude>8f){ // jump aside, arms up
       Vector3 away=d>0.05f?toPed/d:transform.right;
       transform.position+=away*3.2f*dt; Face(away);
       speedSm=Mathf.Lerp(speedSm,3.2f,dt*8f); Animate(speedSm,true); return;
     }
   }
   if(idleTimer>0f){ idleTimer-=dt; speedSm=Mathf.Lerp(speedSm,0f,dt*6f);
     SetAnim(0f); Animate(0f,false); return; }
   // slow down instead of walking through the person ahead (staggered check)
   checkTimer-=dt;
   if(checkTimer<=0f){ checkTimer=0.55f; neighbourK=1f;
     Vector3 fwd=vertical?new Vector3(0,0,dir):new Vector3(dir,0,0);
     foreach(var other in All){ if(other==this||!other.isActiveAndEnabled) continue;
       Vector3 rel=other.transform.position-transform.position; rel.y=0f;
       float ahead=Vector3.Dot(rel,fwd);
       if(ahead>0.4f&&ahead<1.5f&&rel.sqrMagnitude-ahead*ahead<0.20f){
         neighbourK=0.45f; break; } }
   }
   float target=walkSpeed*neighbourK;
   speedSm=Mathf.Lerp(speedSm,target,dt*3.5f); // ease in/out, no speed pops
   // drift back to the lane (after fleeing / corner turns), walk along it
   Vector3 p=transform.position;
   if(vertical) p.x=Mathf.Lerp(p.x,lane,dt*2.5f);
   else p.z=Mathf.Lerp(p.z,lane,dt*2.5f);
   float along=(vertical?p.z:p.x)+dir*speedSm*dt;
   if(Mathf.Abs(along)>CityHalf-6f){ dir=-dir; along=Mathf.Clamp(along,-CityHalf+6f,CityHalf-6f); }
   if(vertical) p.z=along; else p.x=along;
   p.y=0.9f; transform.position=p;
   Face(vertical?new Vector3(0,0,dir):new Vector3(dir,0,0));
   SetAnim(speedSm); Animate(speedSm,false);
   decideCooldown-=dt;
   // decisions happen at intersections (cross-road lines) or randomly idle
   float cross=Mathf.Abs(along/Pitch-Mathf.Round(along/Pitch))*Pitch;
   if(decideCooldown<=0f&&cross<speedSm*dt*0.6f&&Random.value<0.45f){ decideCooldown=2.5f;
     if(Random.value<0.25f){ idleTimer=Random.Range(1.5f,6f); idleStyle=Random.Range(0,3); }
     else if(Random.value<0.55f){ // turn the corner onto the cross sidewalk
       float crossRoad=Mathf.Round(along/Pitch)*Pitch;
       vertical=!vertical;
       lane=crossRoad+(Random.value<0.5f?-Sidewalk:Sidewalk);
       dir=Random.value<0.5f?-1:1;
     } else dir=-dir;                                              // head back
   } else if(Random.value<dt*0.01f){ idleTimer=Random.Range(1f,4f); idleStyle=Random.Range(0,3); }
  }
  void Face(Vector3 dir){ if(dir.sqrMagnitude>0.01f)
    transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(dir),Time.deltaTime*6f); }
  void SetAnim(float s){ if(anim) anim.SetFloat("Speed",s); }
  void Animate(float speed,bool fleeing){
   float dt=Time.deltaTime, t=Time.time+gestureSeed;
   bool walking=speed>0.08f;
   // stride length grows with speed; phase advances by distance, not time
   float stride=Mathf.Lerp(0.55f,0.95f,Mathf.Clamp01(speed/2.2f));
   if(walking) phase+=speed*dt/stride*Mathf.PI;
   else phase+=dt*1.6f;
   float amp=(walking?Mathf.Lerp(16f,34f,Mathf.Clamp01(speed/2.4f)):0f)*gaitK;
   if(fleeing) amp=42f;
   float s=Mathf.Sin(phase), c=Mathf.Cos(phase);
   if(visual){
     float bob=walking?Mathf.Abs(c)*0.055f*gaitK*Mathf.Clamp01(speed/1.4f)
                      :Mathf.Sin(t*1.7f)*0.012f;             // breathing
     float sway=walking?s*2.6f:Mathf.Sin(t*0.45f)*1.8f;     // hip sway / weight shift
     float counter=walking?s*5f:0f;                          // shoulders vs hips
     float lean=fleeing?13f:walking?speed*2.2f:0f;
     visual.localPosition=new Vector3(0,bob,0);
     visual.localRotation=Quaternion.Euler(lean,counter,sway)*visualBase;
   }
   float idleSwing=Mathf.Sin(t*1.7f)*3f;
   float armAmp=walking?amp*0.8f:idleSwing;
   float chat=(!walking&&idleStyle==0)?Mathf.Sin(t*3.1f)*16f+Mathf.Sin(t*5.3f)*7f:0f;
   float phone=(!walking&&idleStyle==1)?1f:0f;
   if(armL) armL.localRotation=Quaternion.Euler(
     fleeing?-140f+s*26f:phone*-38f+s*armAmp+chat,0,8f+(fleeing?24f:0f));
   if(armR) armR.localRotation=Quaternion.Euler(
     fleeing?-140f-s*26f:-s*armAmp-chat*0.6f,0,-8f-(fleeing?24f:0f));
   if(elbowL) elbowL.localRotation=Quaternion.Euler(
     fleeing?-30f:phone*-72f-Mathf.Max(0f,c)*14f*Mathf.Clamp01(speed)-8f,0,0);
   if(elbowR) elbowR.localRotation=Quaternion.Euler(
     fleeing?-30f:-Mathf.Max(0f,-c)*14f*Mathf.Clamp01(speed)-8f,0,0);
   if(legL) legL.localRotation=Quaternion.Euler(-s*amp,0,1.5f);
   if(legR) legR.localRotation=Quaternion.Euler(s*amp,0,-1.5f);
   // knee bends most while that leg swings forward (recovery), straightens
   // at foot-strike; robe/dress kinds simply have no shin pivots
   if(shinL) shinL.localRotation=Quaternion.Euler(
     Mathf.Max(0f,-c)*(18f+26f*Mathf.Clamp01(speed/2f))*(walking?1f:0f),0,0);
   if(shinR) shinR.localRotation=Quaternion.Euler(
     Mathf.Max(0f,c)*(18f+26f*Mathf.Clamp01(speed/2f))*(walking?1f:0f),0,0);
   // head: idle look-around / phone-down / glance at a close bike
   float targetYaw=walking?Mathf.Sin(t*0.23f)*10f
                          :Mathf.Sin(t*0.4f)*30f+Mathf.Sin(t*0.17f)*12f;
   float targetPitch=phone*26f+(walking?2f:Mathf.Sin(t*0.31f)*5f);
   if(playerBike&&!fleeing){
     Vector3 rel=playerBike.position-transform.position; rel.y=0f;
     if(rel.sqrMagnitude<64f){ // within 8m: turn the head toward the bike
       float localYaw=Vector3.SignedAngle(transform.forward,rel,Vector3.up);
       if(Mathf.Abs(localYaw)<75f) targetYaw=Mathf.Clamp(localYaw,-55f,55f);
     }
   }
   headYawSm=Mathf.Lerp(headYawSm,targetYaw,dt*4f);
   headPitchSm=Mathf.Lerp(headPitchSm,targetPitch,dt*4f);
   if(head) head.localRotation=Quaternion.Euler(headPitchSm,headYawSm,
     walking?-s*2f:Mathf.Sin(t*0.5f)*2f);
  } }
}
