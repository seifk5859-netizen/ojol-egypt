using UnityEngine; using OjolEgypt.City;
namespace OjolEgypt.AI {
 public enum VehicleKind { Car, Microbus, TukTuk, Truck, Taxi, Police, Pickup, Trailer, Van }
 // Lane-following traffic on the city grid with obstacle braking + horn-ready events.
 public class TrafficAI : MonoBehaviour {
  public VehicleKind kind; public float cruiseSpeed=9f, accel=4f, brake=10f;
  public float laneOffset=3.2f; public float blockPitch=78f; // blockSize+roadWidth
  float speed; int dirX=1, dirZ=0; System.Random rng;
  float blockedFor, hornCooldown; string lastTurnCell="";
  void Start(){ rng=new System.Random(GetInstanceID()); cruiseSpeed=kind switch{VehicleKind.TukTuk=>7f,VehicleKind.Microbus=>8f,VehicleKind.Truck=>6.5f,VehicleKind.Taxi=>10f,VehicleKind.Police=>10.5f,VehicleKind.Pickup=>9f,VehicleKind.Trailer=>6f,VehicleKind.Van=>8.5f,_=>9.5f}; }
  void Update(){
    Vector3 fwd=new Vector3(dirX,0,dirZ);
    // cast from the nose so long vehicles (trailer/truck) brake in time
    float halfLen=kind switch{VehicleKind.Trailer=>5.6f,VehicleKind.Truck=>3.4f,
      VehicleKind.Pickup=>2.5f,VehicleKind.Microbus=>2.4f,VehicleKind.Van=>2.1f,_=>2.2f};
    bool blocked=Physics.SphereCast(transform.position+fwd*(halfLen-1.2f)+Vector3.up*0.8f,1.1f,fwd,out var hit,7f)
                 && hit.transform!=transform && !hit.collider.isTrigger;
    float target=blocked?0f:cruiseSpeed;
    // obey the traffic light at the next intersection ahead: ease to a stop
    // with the nose at the stop line (13m from centre, before the crosswalk).
    // Yellow only stops us if we still have room; once past the line we clear
    // the junction. Queueing behind a stopped car is the spherecast above.
    bool lightStop=false;
    if(kind!=VehicleKind.Police){
     bool ns=dirZ!=0; int sign=ns?dirZ:dirX;
     float along=ns?transform.position.z:transform.position.x;
     float cross=ns?transform.position.x:transform.position.z;
     float centre=(sign>0?Mathf.Ceil((along+13.1f)/blockPitch):Mathf.Floor((along-13.1f)/blockPitch))*blockPitch;
     float dist=(centre-sign*13f-along)*sign; // metres to the stop line
     if(dist<20f){
      var centrePos=ns?new Vector3(Mathf.Round(cross/blockPitch)*blockPitch,0,centre)
                      :new Vector3(centre,0,Mathf.Round(cross/blockPitch)*blockPitch);
      var state=TrafficLights.StateAt(centrePos,ns);
      if(state==TrafficLights.State.Red||(state==TrafficLights.State.Yellow&&dist>7f)){
       lightStop=true;
       target=Mathf.Min(target,cruiseSpeed*Mathf.Clamp01(dist/11f));
       if(dist<0.6f) target=0f;
      }
     }
    }
    // impatient Cairo horn: stuck behind an obstacle (not a red light) for a
    // while -> spatial horn, pitch/clip by vehicle kind, long random cooldown
    hornCooldown-=Time.deltaTime;
    if(blocked&&!lightStop&&speed<1.5f){ blockedFor+=Time.deltaTime;
      if(blockedFor>2.5f&&hornCooldown<=0f){ blockedFor=0f;
        hornCooldown=Random.Range(7f,16f);
        if(OjolEgypt.Systems.AudioManager.I)
          OjolEgypt.Systems.AudioManager.I.TrafficHorn(transform.position,kind); }
    } else blockedFor=0f;
    speed=Mathf.MoveTowards(speed,target,((blocked||lightStop)?brake:accel)*Time.deltaTime);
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
    string cell=Mathf.Round(p.x/blockPitch)+","+Mathf.Round(p.z/blockPitch);
    if(gx<0.03f&&gz<0.03f&&cell!=lastTurnCell){ lastTurnCell=cell; // once per intersection, not per frame
      if(rng.NextDouble()<(kind==VehicleKind.Trailer?0.12:kind==VehicleKind.Truck?0.22:0.35)){ int t=dirX; dirX=dirZ*(rng.NextDouble()<.5?1:-1); dirZ=t*(rng.NextDouble()<.5?1:-1); if(dirX==0&&dirZ==0) dirX=1; } }
    // wrap at city edge
    if(Mathf.Abs(p.x)>340f||Mathf.Abs(p.z)>340f){ dirX=-dirX; dirZ=-dirZ; }
  }
 }
}
