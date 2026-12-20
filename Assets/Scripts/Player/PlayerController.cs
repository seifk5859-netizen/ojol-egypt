using UnityEngine; using OjolEgypt.Vehicle;
namespace OjolEgypt.Player {
 // On-foot + mount/dismount bike, third-person camera rig, keyboard + touch-ready input abstraction.
 public class PlayerController : MonoBehaviour {
  public MotorbikeController bike; public Transform cameraRig; public CharacterController cc;
  public float walkSpeed=4.2f, runSpeed=6.5f, turnSpeed=540f;
  public bool Riding { get; private set; } = true;
  public Vector3 Velocity => Riding&&bike? bike.GetComponent<Rigidbody>().linearVelocity : cc?cc.velocity:Vector3.zero;
  float camYaw, camPitch=18f;
  void Update(){
    float h=Input.GetAxisRaw("Horizontal"), v=Input.GetAxisRaw("Vertical");
    if(Input.GetKeyDown(KeyCode.F)) ToggleRide();
    if(Riding&&bike){ bike.SetInput(v,h,Input.GetKey(KeyCode.Space)); transform.position=bike.transform.position; transform.rotation=bike.transform.rotation; }
    else if(cc){
      Vector3 move=(Quaternion.Euler(0,camYaw,0)*new Vector3(h,0,v));
      if(move.sqrMagnitude>0.01f){ transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(move),turnSpeed*Time.deltaTime);
        cc.Move(move.normalized*(Input.GetKey(KeyCode.LeftShift)?runSpeed:walkSpeed)*Time.deltaTime); }
      cc.Move(Vector3.down*9.8f*Time.deltaTime);
    }
    if(Input.GetMouseButton(1)){ camYaw+=Input.GetAxis("Mouse X")*3f; camPitch=Mathf.Clamp(camPitch-Input.GetAxis("Mouse Y")*3f,-10f,55f); }
    else if(Riding&&bike) camYaw=Mathf.LerpAngle(camYaw,bike.transform.eulerAngles.y,Time.deltaTime*2.2f);
    if(cameraRig){ cameraRig.position=transform.position+Vector3.up*1.6f; cameraRig.rotation=Quaternion.Euler(camPitch,camYaw,0f); }
  }
  public void ToggleRide(){
    if(Riding){ Riding=false; if(bike) bike.SetInput(0,0,true); transform.position+=transform.right*1.1f; if(cc) cc.enabled=true; }
    else if(bike && Vector3.Distance(transform.position,bike.transform.position)<2.5f){ Riding=true; if(cc) cc.enabled=false; }
  }
 }
}
