using UnityEngine; using UnityEngine.InputSystem; using OjolEgypt.Core; using OjolEgypt.Systems; using OjolEgypt.Vehicle; using OjolEgypt.AI;
namespace OjolEgypt.Player {
 // On-foot + mount/dismount bike, third-person camera rig, keyboard + touch-ready input abstraction.
 public class PlayerController : MonoBehaviour {
  public MotorbikeController bike; public Transform cameraRig; public CharacterController cc;
  public float walkSpeed=4.2f, runSpeed=6.5f, turnSpeed=540f;
  public bool Riding { get; private set; } = true;
  public Vector3 Velocity => Riding&&bike? bike.GetComponent<Rigidbody>().linearVelocity : cc?cc.velocity:Vector3.zero;
  float camYaw, camPitch=18f;
  // camera collision state (see UpdateCamera): desired offset is captured from
  // the rig child Bootstrap builds; camT is the unobstructed fraction of it.
  Transform camT; Vector3 camOffset=new Vector3(0f,1.2f,-7.5f); float camFrac=1f;
  readonly RaycastHit[] camHits=new RaycastHit[16];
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
    if(mouse!=null&&mouse.rightButton.isPressed){ Vector2 d=mouse.delta.ReadValue(); float sens=0.25f*SaveSystem.Data.sensitivity; // settings slider, live
      camYaw+=d.x*sens; camPitch=Mathf.Clamp(camPitch-d.y*sens,-10f,55f); }
    else if(Riding&&bike) camYaw=Mathf.LerpAngle(camYaw,bike.transform.eulerAngles.y,Time.deltaTime*2.2f);
    // gentle stamina drain (floor 10, never harsh): eat/sleep indoors to refill
    var pd=SaveSystem.Data;
    float drain=Riding&&bike?OjolEgypt.Economy.EconomySystem.RideStaminaDrain(bike.SpeedKmh):(run&&(h!=0f||v!=0f)?OjolEgypt.Economy.EconomySystem.RunStaminaDrain:0f);
    if(drain>0f) pd.stamina=Mathf.Max(10f,pd.stamina-drain*Time.deltaTime);
    if(cameraRig) UpdateCamera();
  }
  // Third-person camera with collision: sphere-cast from the head pivot to the
  // desired camera spot and pull in before walls/ceilings/ground (so interiors
  // and alleys no longer clip). Pull-in is near-instant, push-out is eased to
  // avoid popping. The player, bike, traffic and pedestrians never block it.
  void UpdateCamera(){
    cameraRig.position=transform.position+Vector3.up*1.6f;
    cameraRig.rotation=Quaternion.Euler(camPitch,camYaw,0f);
    if(!camT){ var cam=cameraRig.GetComponentInChildren<Camera>(); if(!cam) return;
      camT=cam.transform; camOffset=camT.localPosition; cam.nearClipPlane=0.08f; }
    Vector3 pivot=cameraRig.position;
    Vector3 desired=cameraRig.TransformPoint(camOffset);
    Vector3 delta=desired-pivot; float dist=delta.magnitude;
    float targetFrac=1f;
    if(dist>0.01f){
      int n=Physics.SphereCastNonAlloc(pivot,0.35f,delta/dist,camHits,dist,~0,QueryTriggerInteraction.Ignore);
      for(int i=0;i<n;i++){
        var hit=camHits[i]; var t=hit.transform;
        if(t==transform||t.IsChildOf(transform)) continue;
        if(bike&&(t==bike.transform||t.IsChildOf(bike.transform))) continue;
        if(t.GetComponentInParent<TrafficAI>()||t.GetComponentInParent<PedestrianAI>()) continue;
        targetFrac=Mathf.Min(targetFrac,Mathf.Clamp01(hit.distance/dist));
      }
    }
    targetFrac=Mathf.Max(targetFrac,0.10f); // never collapse into the head
    float rate=targetFrac<camFrac?22f:3.5f; // fast in, gentle out
    camFrac=Mathf.MoveTowards(camFrac,targetFrac,rate*Time.deltaTime);
    Vector3 pos=pivot+delta*camFrac;
    pos.y=Mathf.Max(pos.y,0.35f);
    camT.position=pos;
    camT.LookAt(pivot+Vector3.up*0.25f);
  }
  public void ToggleRide(){
    if(Riding){ Riding=false; if(bike) bike.SetInput(0,0,true); transform.position+=transform.right*1.1f; if(cc) cc.enabled=true; }
    else if(bike && Vector3.Distance(transform.position,bike.transform.position)<2.5f){ Riding=true; if(cc) cc.enabled=false; }
  }
 }
}
