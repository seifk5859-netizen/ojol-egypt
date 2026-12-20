using UnityEngine; using UnityEngine.InputSystem; using OjolEgypt.Core; using OjolEgypt.Systems; using OjolEgypt.Vehicle;
namespace OjolEgypt.Player {
 // On-foot + mount/dismount bike, third-person camera rig, keyboard + touch-ready input abstraction.
 public class PlayerController : MonoBehaviour {
  public MotorbikeController bike; public Transform cameraRig; public CharacterController cc;
  public float walkSpeed=4.2f, runSpeed=6.5f, turnSpeed=540f;
  public bool Riding { get; private set; } = true;
  public Vector3 Velocity => Riding&&bike? bike.GetComponent<Rigidbody>().linearVelocity : cc?cc.velocity:Vector3.zero;
  float camYaw, camPitch=18f;
  void Update(){
    var kb=Keyboard.current; var mouse=Mouse.current;
    float h=0f, v=0f; bool brake=false, run=false;
    if(kb!=null){
      if(kb.dKey.isPressed||kb.rightArrowKey.isPressed) h+=1f;
      if(kb.aKey.isPressed||kb.leftArrowKey.isPressed) h-=1f;
      if(kb.wKey.isPressed||kb.upArrowKey.isPressed) v+=1f;
      if(kb.sKey.isPressed||kb.downArrowKey.isPressed) v-=1f;
      brake=kb.spaceKey.isPressed;
      run=kb.leftShiftKey.isPressed||kb.rightShiftKey.isPressed;
      if(kb.fKey.wasPressedThisFrame) ToggleRide();
    }
    h+=TouchControls.Steer; v+=TouchControls.Throttle; brake|=TouchControls.Brake;
    if(Riding&&bike){ bike.SetInput(v,h,brake); transform.position=bike.transform.position; transform.rotation=bike.transform.rotation; }
    else if(cc){
      Vector3 move=(Quaternion.Euler(0,camYaw,0)*new Vector3(h,0,v));
      if(move.sqrMagnitude>0.01f){ transform.rotation=Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(move),turnSpeed*Time.deltaTime);
        cc.Move(move.normalized*(run?runSpeed:walkSpeed)*Time.deltaTime); }
      cc.Move(Vector3.down*9.8f*Time.deltaTime);
    }
    if(mouse!=null&&mouse.rightButton.isPressed){ Vector2 d=mouse.delta.ReadValue(); camYaw+=d.x*0.25f; camPitch=Mathf.Clamp(camPitch-d.y*0.25f,-10f,55f); }
    else if(Riding&&bike) camYaw=Mathf.LerpAngle(camYaw,bike.transform.eulerAngles.y,Time.deltaTime*2.2f);
    // gentle stamina drain (floor 10, never harsh): eat/sleep indoors to refill
    var pd=SaveSystem.Data;
    float drain=Riding&&bike?bike.SpeedKmh/400f:(run&&(h!=0f||v!=0f)?0.45f:0f);
    if(drain>0f) pd.stamina=Mathf.Max(10f,pd.stamina-drain*Time.deltaTime);
    if(cameraRig){ cameraRig.position=transform.position+Vector3.up*1.6f; cameraRig.rotation=Quaternion.Euler(camPitch,camYaw,0f); }
  }
  public void ToggleRide(){
    if(Riding){ Riding=false; if(bike) bike.SetInput(0,0,true); transform.position+=transform.right*1.1f; if(cc) cc.enabled=true; }
    else if(bike && Vector3.Distance(transform.position,bike.transform.position)<2.5f){ Riding=true; if(cc) cc.enabled=false; }
  }
 }
}
