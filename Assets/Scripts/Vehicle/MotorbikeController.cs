using UnityEngine; using OjolEgypt.Core; using OjolEgypt.World;
namespace OjolEgypt.Vehicle {
 [RequireComponent(typeof(Rigidbody))]
 public class MotorbikeController : MonoBehaviour {
  [Header("Tuning per tier (0=old bike .. 4=best)")]
  public float[] topSpeeds={16f,20f,24f,28f,33f};       // m/s ~58..119 km/h
  public float[] accelerations={9f,11f,13f,15f,18f};
  public float brakeForce=22f, steerRate=95f, leanMax=32f, grip=8f;
  public Transform visual; public Transform frontWheel, rearWheel, handlebar;
  public float SteerInput=>steer; public float ThrottleInput=>throttle;
  public float SpeedKmh => rb? rb.linearVelocity.magnitude*3.6f:0f;
  Rigidbody rb; float throttle, steer; bool braking;
  void Awake(){ rb=GetComponent<Rigidbody>(); rb.centerOfMass=new Vector3(0,-0.35f,0); rb.linearDamping=0.25f; rb.angularDamping=2.5f; }
  public void SetInput(float t,float s,bool b){ throttle=Mathf.Clamp(t,-1f,1f); steer=Mathf.Clamp(s,-1f,1f); braking=b; }
  void FixedUpdate(){
    int tier=Mathf.Clamp(SaveSystem.Data.bikeTier,0,4);
    var d=SaveSystem.Data;
    Vector3 fwd=transform.forward; Vector3 vel=rb.linearVelocity;
    float forwardSpeed=Vector3.Dot(vel,fwd);
    bool grounded=Physics.Raycast(transform.position+Vector3.up*0.3f,Vector3.down,0.8f);
    if(grounded && d.fuel>0f){
      if(throttle>0 && forwardSpeed<topSpeeds[tier]) rb.AddForce(fwd*throttle*accelerations[tier]*rb.mass*0.55f);
      if(throttle<0&&forwardSpeed>-6f) rb.AddForce(fwd*throttle*accelerations[tier]*0.45f*rb.mass*0.55f); // reverse, capped ~22 km/h
      if(braking&&vel.magnitude>0.3f) rb.AddForce(-vel.normalized*brakeForce*rb.mass*0.4f);
      // steering scales down at speed, bike yaws + leans
      float steerAuthority=steerRate/(1f+Mathf.Abs(forwardSpeed)*0.06f);
      if(Mathf.Abs(forwardSpeed)>0.5f) rb.MoveRotation(rb.rotation*Quaternion.Euler(0f,steer*steerAuthority*Mathf.Sign(forwardSpeed)*Time.fixedDeltaTime,0f));
      // lateral grip: kill sideways slide progressively
      Vector3 lateral=transform.right*Vector3.Dot(vel,transform.right);
      rb.AddForce(-lateral*grip*(WeatherSystem.I?WeatherSystem.I.GripMultiplier:1f)*rb.mass*0.35f); // weather grip hook
      d.fuel=Mathf.Max(0f,d.fuel-Mathf.Abs(throttle)*Time.fixedDeltaTime*OjolEgypt.Economy.EconomySystem.FuelDrainPerSecond); // slow drain, anti-grind
    }
    if(visual){ float lean=-steer*leanMax*Mathf.Clamp01(Mathf.Abs(forwardSpeed)/12f);
      visual.localRotation=Quaternion.Slerp(visual.localRotation,Quaternion.Euler(0f,0f,lean),Time.fixedDeltaTime*6f); }
    float spin=forwardSpeed*Time.fixedDeltaTime*180f/Mathf.PI/0.32f;
    if(frontWheel) frontWheel.Rotate(spin,0f,0f,Space.Self);
    if(rearWheel) rearWheel.Rotate(spin,0f,0f,Space.Self);
    if(handlebar) handlebar.localRotation=Quaternion.Euler(0f,steer*28f,0f);
  }
  void OnCollisionEnter(Collision c){
    float impact=c.relativeVelocity.magnitude;
    if(impact>6f){ SaveSystem.Data.bikeHealth=Mathf.Max(10f,SaveSystem.Data.bikeHealth-(impact-6f)*2.2f); SaveSystem.Save(); }
  }
 }
}
