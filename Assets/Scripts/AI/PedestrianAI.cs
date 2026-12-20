using UnityEngine;
namespace OjolEgypt.AI {
 // Sidewalk walkers: wander between points, flee fast bikes, idle chat groups.
 public class PedestrianAI : MonoBehaviour {
  public float walkSpeed=1.4f; public Transform playerBike;
  Vector3 target; float idleTimer; Animator anim; Transform visual, armL, armR; float phase;
  void Start(){ anim=GetComponentInChildren<Animator>(); visual=transform.Find("Visual");
   if(visual){ armL=visual.Find("ArmL"); armR=visual.Find("ArmR"); } phase=Random.Range(0f,6f); PickTarget(); }
  void PickTarget(){ float a=Random.Range(0f,Mathf.PI*2f), r=Random.Range(15f,70f);
    target=transform.position+new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r); target.y=0f; }
  void Update(){
    if(playerBike){
      float d=Vector3.Distance(transform.position,playerBike.position);
      var rb=playerBike.GetComponent<Rigidbody>();
      if(d<5f && rb && rb.linearVelocity.magnitude>8f){ // jump aside
        Vector3 away=(transform.position-playerBike.position).normalized; away.y=0;
        transform.position+=away*3.2f*Time.deltaTime; Face(away); return;
      }
    }
    if(idleTimer>0f){ idleTimer-=Time.deltaTime; SetAnim(0f); Animate(false); return; }
    Vector3 to=target-transform.position; to.y=0;
    if(to.magnitude<1.2f){ idleTimer=Random.Range(1f,6f); PickTarget(); return; }
    transform.position+=to.normalized*walkSpeed*Time.deltaTime; Face(to.normalized); SetAnim(walkSpeed); Animate(true);
  }
  void Face(Vector3 dir){ if(dir.sqrMagnitude>0.01f) transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(dir),Time.deltaTime*6f); }
  void SetAnim(float s){ if(anim) anim.SetFloat("Speed",s); }
  void Animate(bool walking){ // procedural bob + arm swing (no rig on these peds)
   phase+=Time.deltaTime*(walking?7f:1.6f);
   float swing=walking?Mathf.Sin(phase)*28f:Mathf.Sin(phase)*3f;
   if(visual) visual.localPosition=new Vector3(0,walking?Mathf.Abs(Mathf.Sin(phase))*0.07f:Mathf.Sin(phase)*0.015f,0);
   if(armL) armL.localRotation=Quaternion.Euler(swing,0,8f);
   if(armR) armR.localRotation=Quaternion.Euler(-swing,0,-8f);
  }
 }
}
