using System.Collections.Generic; using UnityEngine; using OjolEgypt.Vehicle;
namespace OjolEgypt.Player {
 // Procedural rider motion for the unrigged model: whole-body bob/lean/pitch from
 // speed + steering, idle breathing, head-look into turns. If the model ever gains
 // named arm/head parts they sway too. Also swaps rider <-> on-foot body visibility.
 public class RiderAnimator : MonoBehaviour {
  public MotorbikeController bike; public PlayerController player; public GameObject footBody;
  readonly List<Transform> parts=new List<Transform>();       // rider root(s) in bike-visual space
  readonly List<Vector3> basePos=new List<Vector3>();
  readonly List<Quaternion> baseRot=new List<Quaternion>();
  readonly List<Transform> arms=new List<Transform>(); readonly List<Quaternion> armRot=new List<Quaternion>();
  Transform head; Quaternion headRot; float prevSpeed, phase;
  public void Init(params Transform[] riderRoots){
   foreach(var r in riderRoots){ if(!r) continue;
    parts.Add(r); basePos.Add(r.localPosition); baseRot.Add(r.localRotation);
    foreach(var c in r.GetComponentsInChildren<Transform>(true)){
     string n=c.name.ToLowerInvariant();
     if(c!=r&&(n.Contains("arm")||n.Contains("hand"))){ arms.Add(c); armRot.Add(c.localRotation); }
     if(c!=r&&head==null&&(n.Contains("head")||n.Contains("helmet"))){ head=c; headRot=c.localRotation; }
    } }
  }
  void Update(){
   bool riding=!player||player.Riding;
   foreach(var p in parts) if(p.gameObject.activeSelf!=riding) p.gameObject.SetActive(riding);
   if(footBody&&footBody.activeSelf==riding) footBody.SetActive(!riding);
   float t=Time.time, kmh=bike?bike.SpeedKmh:0f, k=Mathf.Clamp01(kmh/70f);
   float accel=bike?(kmh-prevSpeed)/Mathf.Max(Time.deltaTime,0.001f):0f; prevSpeed=kmh;
   phase+=Time.deltaTime*(2f+k*16f); // engine/road buzz rises with speed
   float bob=Mathf.Sin(phase)*(0.006f+k*0.02f)+Mathf.Sin(t*1.7f)*0.008f*(1f-k); // + idle breathing
   float steer=bike?bike.SteerInput:0f;
   float roll=steer*10f*k;                                   // rider leans with the turn
   float pitch=Mathf.Clamp(-accel*0.12f,-7f,7f)+k*6f;        // crouch at speed, rock on accel/brake
   for(int i=0;i<parts.Count;i++){
    parts[i].localPosition=basePos[i]+new Vector3(0,bob,0);
    parts[i].localRotation=Quaternion.Euler(pitch,steer*8f*k,roll)*baseRot[i];
   }
   for(int i=0;i<arms.Count;i++) // grip sway / vibration if named arms exist
    arms[i].localRotation=Quaternion.Euler(Mathf.Sin(phase*1.3f+i*2f)*(1.5f+k*3f),0,steer*4f)*armRot[i];
   if(head) head.localRotation=Quaternion.Euler(0,steer*22f*k,0)*headRot; // look into the turn
   if(footBody&&!riding){ // simple walk bob for the on-foot body
    float sp=player?player.Velocity.magnitude:0f;
    footBody.transform.localPosition=new Vector3(0,Mathf.Abs(Mathf.Sin(t*7f))*0.06f*Mathf.Clamp01(sp/4f),0);
    footBody.transform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(t*7f)*3f*Mathf.Clamp01(sp/4f));
   }
  }
 }
}
