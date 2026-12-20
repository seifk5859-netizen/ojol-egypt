using UnityEngine;
namespace OjolEgypt.AI {
 public enum VehicleKind { Car, Microbus, TukTuk, Truck, Taxi, Police }
 // Lane-following traffic on the city grid with obstacle braking + horn-ready events.
 public class TrafficAI : MonoBehaviour {
  public VehicleKind kind; public float cruiseSpeed=9f, accel=4f, brake=10f;
  public float laneOffset=3.2f; public float blockPitch=78f; // blockSize+roadWidth
  float speed; int dirX=1, dirZ=0; System.Random rng;
  void Start(){ rng=new System.Random(GetInstanceID()); cruiseSpeed=kind switch{VehicleKind.TukTuk=>7f,VehicleKind.Microbus=>8f,VehicleKind.Truck=>6.5f,VehicleKind.Taxi=>10f,VehicleKind.Police=>10.5f,_=>9.5f}; }
  void Update(){
    Vector3 fwd=new Vector3(dirX,0,dirZ);
    bool blocked=Physics.SphereCast(transform.position+Vector3.up*0.8f,1.1f,fwd,out var hit,7f)
                 && hit.transform!=transform && !hit.collider.isTrigger;
    float target=blocked?0f:cruiseSpeed;
    speed=Mathf.MoveTowards(speed,target,(blocked?brake:accel)*Time.deltaTime);
    transform.position+=fwd*speed*Time.deltaTime;
    // keep to right lane
    Vector3 right=new Vector3(dirZ,0,-dirX);
    Vector3 p=transform.position;
    if(dirX!=0){ float laneZ=Mathf.Round(p.z/blockPitch)*blockPitch+laneOffset*Mathf.Sign(dirX)*-1f; p.z=Mathf.Lerp(p.z,laneZ,Time.deltaTime*2f); }
    else { float laneX=Mathf.Round(p.x/blockPitch)*blockPitch+laneOffset*Mathf.Sign(dirZ); p.x=Mathf.Lerp(p.x,laneX,Time.deltaTime*2f); }
    transform.position=p;
    transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(fwd),Time.deltaTime*4f);
    // at intersections, sometimes turn
    float gx=Mathf.Abs(p.x/blockPitch-Mathf.Round(p.x/blockPitch)), gz=Mathf.Abs(p.z/blockPitch-Mathf.Round(p.z/blockPitch));
    if(gx<0.02f&&gz<0.02f&&rng.NextDouble()<0.012){ int t=dirX; dirX=dirZ*(rng.NextDouble()<.5?1:-1); dirZ=t*(rng.NextDouble()<.5?1:-1); if(dirX==0&&dirZ==0) dirX=1; }
    // wrap at city edge
    if(Mathf.Abs(p.x)>340f||Mathf.Abs(p.z)>340f){ dirX=-dirX; dirZ=-dirZ; }
  }
 }
}
