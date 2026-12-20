using UnityEngine; using OjolEgypt.Vehicle;
namespace OjolEgypt.Player {
 // Phase 70: ready-made licensed hero (Quaternius CC0). Seated model rides
 // the bike with its Ride clip; on-foot model uses PedAnim Idle/Walk/Run
 // BlendTree driven by real player speed. Root lean/bounce layered on the
 // whole model only -- no procedural body parts.
 public class RiderAnimator : MonoBehaviour {
  public MotorbikeController bike; public PlayerController player; public GameObject footBody;
  public float MountPhase { get; private set; } = 1f;
  public bool IsTransitioning => MountPhase>0.001f&&MountPhase<0.999f;
  Transform riderRoot; Vector3 riderBasePos; Quaternion riderBaseRot;
  Animator footAnim; float steerSm,kmhSm,prevKmh,accelSm,bounce,bounceVel,prevBikeY,prevBikeVy;
  bool prevBikeYValid; float mountSide=1f;
  static float Smooth(float c,float t,float r,float dt)=>
    Mathf.Lerp(c,t,1f-Mathf.Exp(-r*dt));
  public void Init(params Transform[] riderRoots){
   foreach(var r in riderRoots) if(r){ riderRoot=r; break; }
   if(riderRoot){ riderBasePos=riderRoot.localPosition;
     riderBaseRot=riderRoot.localRotation; }
   if(footBody){
    footAnim=footBody.GetComponentInChildren<Animator>(true);
    var ctrl=Resources.Load<RuntimeAnimatorController>("Models/PedAnim");
    if(footAnim&&ctrl){ footAnim.runtimeAnimatorController=ctrl;
      footAnim.applyRootMotion=false;
      footAnim.cullingMode=AnimatorCullingMode.CullUpdateTransforms; }
   }
  }
  void Start(){ if(!footAnim) Init(riderRoot); }
  void Update(){
   float dt=Mathf.Min(Time.deltaTime,0.05f); if(dt<=0f) return;
   bool riding=!player||player.Riding;
   if(!riding&&player&&bike){
     float relX=bike.transform.InverseTransformPoint(player.transform.position).x;
     if(Mathf.Abs(relX)>0.3f) mountSide=Mathf.Sign(relX); }
   MountPhase=Mathf.MoveTowards(MountPhase,riding?1f:0f,dt/0.5f);
   float e=MountPhase*MountPhase*(3f-2f*MountPhase);
   float swing=Mathf.Sin(e*Mathf.PI);
   float kmh=bike?bike.SpeedKmh:0f;
   kmhSm=Smooth(kmhSm,kmh,6f,dt);
   float accel=(kmhSm-prevKmh)/Mathf.Max(dt,0.001f)/3.6f; prevKmh=kmhSm;
   accelSm=Smooth(accelSm,Mathf.Clamp(accel,-7f,7f),4.5f,dt);
   steerSm=Smooth(steerSm,bike?bike.SteerInput:0f,10f,dt);
   float k=Mathf.Clamp01(kmhSm/70f);
   if(bike&&riding){
     float y=bike.transform.position.y;
     if(prevBikeYValid){ float vy=(y-prevBikeY)/dt;
       bounceVel+=Mathf.Clamp(prevBikeVy-vy,-3f,3f)*0.18f; prevBikeVy=vy; }
     prevBikeY=y; prevBikeYValid=true;
   } else prevBikeYValid=false;
   bounceVel+=(-90f*bounce-11f*bounceVel)*dt;
   bounce=Mathf.Clamp(bounce+bounceVel*dt,-0.06f,0.06f);
   if(riderRoot){
     bool show=MountPhase>0.35f;
     if(riderRoot.gameObject.activeSelf!=show) riderRoot.gameObject.SetActive(show);
     float pitch=2f+10f*k+Mathf.Clamp(-accelSm*3f,-12f,12f)
       +(bike?bike.WheelieAmount*13f:0f);
     float roll=-steerSm*(16f*k-3f*(1f-k))
       +(bike?bike.LeanDegrees*0.22f:0f)
       +(IsTransitioning?mountSide*(1f-e)*14f:0f);
     float yaw=steerSm*12f*k; // head/shoulders look into the corner p202
     Vector3 off=new Vector3(steerSm*0.09f*k,bounce,
       Mathf.Clamp(-accelSm*0.012f,-0.05f,0.05f));
     if(IsTransitioning)
       off+=new Vector3(mountSide*(1f-e)*0.55f,swing*0.18f-(1f-e)*0.25f,-(1f-e)*0.1f);
     riderRoot.localPosition=riderBasePos+off;
     riderRoot.localRotation=riderBaseRot*Quaternion.Euler(pitch,yaw,roll);
   }
   if(footBody){
     bool show=MountPhase<0.65f;
     if(footBody.activeSelf!=show) footBody.SetActive(show);
     if(show){
       Vector3 vel=player?player.Velocity:Vector3.zero; vel.y=0f;
       if(footAnim) footAnim.SetFloat("Speed",vel.magnitude);
       footBody.transform.localPosition=new Vector3(0f,Mathf.Sin(Time.time*1.6f)*0.008f,0f);
       footBody.transform.localRotation=Quaternion.identity;
     }
   }
  }
 }
}
