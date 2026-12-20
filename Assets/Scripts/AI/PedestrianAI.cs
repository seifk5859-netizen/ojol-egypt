using UnityEngine;
namespace OjolEgypt.AI {
 // Sidewalk walkers (phase 7C): each ped owns a sidewalk lane (road grid pitch
 // 78, sidewalk centre 8.5m from the road centre) and walks it axis-aligned,
 // idling sometimes, turning at corners or reversing, fleeing fast bikes and
 // then drifting back to their lane. Previously they wandered to random points
 // straight through buildings. Speed/height/clothing come from
 // PedestrianVariants (kids quicker, elderly slower with a cane).
 public class PedestrianAI : MonoBehaviour {
  public float walkSpeed=1.4f; public Transform playerBike;
  public const float Pitch=78f, Sidewalk=8.5f, CityHalf=312f;
  bool vertical;          // lane runs along z (constant x) vs along x
  float lane;             // constant coordinate of the sidewalk lane
  int dir=1;              // travel sign along the lane axis
  float idleTimer, phase, decideCooldown;
  Animator anim; Transform visual, armL, armR, legL, legR;
  void Start(){ anim=GetComponentInChildren<Animator>(); visual=transform.Find("Visual");
   if(visual){ armL=visual.Find("ArmL"); armR=visual.Find("ArmR");
               legL=visual.Find("LegL"); legR=visual.Find("LegR"); }
   phase=Random.Range(0f,6f);
   // Snap to the nearest sidewalk lane: whichever road line is closer.
   Vector3 p=transform.position;
   float nearX=Mathf.Round(p.x/Pitch)*Pitch, nearZ=Mathf.Round(p.z/Pitch)*Pitch;
   vertical=Mathf.Abs(p.x-nearX)<Mathf.Abs(p.z-nearZ);
   lane=(vertical?nearX:nearZ)+(Random.value<0.5f?-Sidewalk:Sidewalk);
   dir=Random.value<0.5f?-1:1;
   if(vertical) p.x=lane; else p.z=lane;
   p.y=0.9f; transform.position=p;
  }
  void Update(){
   if(playerBike){
     Vector3 toPed=transform.position-playerBike.position; toPed.y=0f;
     float d=toPed.magnitude;
     var rb=playerBike.GetComponent<Rigidbody>();
     if(d<5f&&rb&&rb.linearVelocity.magnitude>8f){ // jump aside
       Vector3 away=d>0.05f?toPed/d:transform.right;
       transform.position+=away*3.2f*Time.deltaTime; Face(away); Animate(true); return;
     }
   }
   if(idleTimer>0f){ idleTimer-=Time.deltaTime; SetAnim(0f); Animate(false); return; }
   // drift back to the lane (after fleeing / corner turns), walk along it
   Vector3 p=transform.position;
   if(vertical) p.x=Mathf.Lerp(p.x,lane,Time.deltaTime*2.5f);
   else p.z=Mathf.Lerp(p.z,lane,Time.deltaTime*2.5f);
   float along=(vertical?p.z:p.x)+dir*walkSpeed*Time.deltaTime;
   if(Mathf.Abs(along)>CityHalf-6f){ dir=-dir; along=Mathf.Clamp(along,-CityHalf+6f,CityHalf-6f); }
   if(vertical) p.z=along; else p.x=along;
   p.y=0.9f; transform.position=p;
   Face(vertical?new Vector3(0,0,dir):new Vector3(dir,0,0));
   SetAnim(walkSpeed); Animate(true);
   decideCooldown-=Time.deltaTime;
   // decisions happen at intersections (cross-road lines) or randomly idle
   float cross=Mathf.Abs(along/Pitch-Mathf.Round(along/Pitch))*Pitch;
   if(decideCooldown<=0f&&cross<walkSpeed*Time.deltaTime*0.6f&&Random.value<0.45f){ decideCooldown=2.5f;
     if(Random.value<0.25f) idleTimer=Random.Range(1.5f,6f);       // chat / window-shop
     else if(Random.value<0.55f){ // turn the corner onto the cross sidewalk
       float crossRoad=Mathf.Round(along/Pitch)*Pitch;
       vertical=!vertical;
       lane=crossRoad+(Random.value<0.5f?-Sidewalk:Sidewalk);
       dir=Random.value<0.5f?-1:1;
     } else dir=-dir;                                              // head back
   } else if(Random.value<Time.deltaTime*0.01f) idleTimer=Random.Range(1f,4f);
  }
  void Face(Vector3 dir){ if(dir.sqrMagnitude>0.01f)
    transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(dir),Time.deltaTime*6f); }
  void SetAnim(float s){ if(anim) anim.SetFloat("Speed",s); }
  void Animate(bool walking){ // procedural bob + arm/leg swing (no rig on these peds)
   phase+=Time.deltaTime*(walking?walkSpeed*5.2f:1.6f);
   float swing=walking?Mathf.Sin(phase)*26f:Mathf.Sin(phase)*3f;
   if(visual) visual.localPosition=new Vector3(0,walking?Mathf.Abs(Mathf.Sin(phase))*0.06f
                                                     :Mathf.Sin(phase)*0.015f,0);
   if(armL) armL.localRotation=Quaternion.Euler(swing,0,8f);
   if(armR) armR.localRotation=Quaternion.Euler(-swing,0,-8f);
   if(legL) legL.localRotation=Quaternion.Euler(-swing*0.85f,0,0);
   if(legR) legR.localRotation=Quaternion.Euler(swing*0.85f,0,0);
  }
 }
}
