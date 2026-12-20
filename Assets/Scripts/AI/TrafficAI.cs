using System.Collections.Generic; using UnityEngine; using OjolEgypt.City;
namespace OjolEgypt.AI {
 public enum VehicleKind { Car, Microbus, TukTuk, Truck, Taxi, Police, Pickup, Trailer, Van }
 // Lane-following traffic on the city grid with obstacle braking + horn-ready events.
 // Motion polish: wheels spin about their axle at road speed (named wheel
 // meshes in the FBX models, "Wheel"/"Hubcap" in the primitive fallback),
 // the body pitches under accel/braking, rolls outward in turns, and rides
 // a small road-surface bob; pull-away is eased and each driver cruises at
 // a slightly different speed so platoons don't move as one block.
 public class TrafficAI : MonoBehaviour {
  public VehicleKind kind; public float cruiseSpeed=9f, accel=4f, brake=10f;
  public float laneOffset=3.2f; public float blockPitch=78f; // blockSize+roadWidth
  public float Speed=>speed; // m/s, for audio/camera consumers
  float speed; int dirX=1, dirZ=0; System.Random rng;
  float blockedFor, hornCooldown; string lastTurnCell="";
  readonly List<Transform> wheels=new List<Transform>();
  float wheelRadius=0.42f, baseY, prevSpeed, accelSm, pitchSm, rollSm;
  float bobPhase, prevYaw, yawRateSm; bool yawValid;
  void Start(){ rng=new System.Random(GetInstanceID()); cruiseSpeed=kind switch{VehicleKind.TukTuk=>7f,VehicleKind.Microbus=>8f,VehicleKind.Truck=>6.5f,VehicleKind.Taxi=>10f,VehicleKind.Police=>10.5f,VehicleKind.Pickup=>9f,VehicleKind.Trailer=>6f,VehicleKind.Van=>8.5f,_=>9.5f};
   // per-driver variety: +-10% cruise, +-15% pull-away eagerness
   cruiseSpeed*=0.90f+(float)rng.NextDouble()*0.20f;
   accel*=0.85f+(float)rng.NextDouble()*0.30f;
   baseY=transform.position.y;
   CollectWheels(); }
  // Topmost wheel-ish nodes only: FBX wheels carry disc/hub/tyre children
  // that follow the parent, while the primitive fallback has flat Wheel +
  // Hubcap siblings (each spins about its own centre, on the axle line).
  // Rotating about the vehicle's world right axis works whatever local
  // orientation the importer gave the mesh.
  void CollectWheels(){
   float radiusSum=0f; int radiusCount=0;
   foreach(var t in GetComponentsInChildren<Transform>(true)){
    if(t==transform||!IsWheel(t.name)) continue;
    bool nested=false;
    for(var a=t.parent;a!=null&&a!=transform;a=a.parent)
     if(IsWheel(a.name)){ nested=true; break; }
    if(nested) continue;
    wheels.Add(t);
    var r=t.GetComponent<Renderer>();
    if(r){ radiusSum+=r.bounds.size.y*0.5f; radiusCount++; } }
   if(radiusCount>0) wheelRadius=Mathf.Clamp(radiusSum/radiusCount,0.20f,0.62f);
   else wheelRadius=kind switch{VehicleKind.TukTuk=>0.28f,
     VehicleKind.Truck=>0.55f,VehicleKind.Trailer=>0.52f,_=>0.42f}; }
  static bool IsWheel(string name){ string n=name.ToLowerInvariant();
   return (n.Contains("wheel")||n.Contains("hubcap"))
     &&!n.Contains("steering")&&!n.Contains("arch")
     &&!n.Contains("mudflap")&&!n.Contains("trim"); }
  void Update(){
    float dt=Time.deltaTime; if(dt<=0f) return;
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
    hornCooldown-=dt;
    if(blocked&&!lightStop&&speed<1.5f){ blockedFor+=dt;
      if(blockedFor>2.5f&&hornCooldown<=0f){ blockedFor=0f;
        hornCooldown=Random.Range(7f,16f);
        if(OjolEgypt.Systems.AudioManager.I)
          OjolEgypt.Systems.AudioManager.I.TrafficHorn(transform.position,kind); }
    } else blockedFor=0f;
    // braking stays firm (queueing safety); pull-away eases in like a real
    // driver feathering the clutch instead of a step to full accel
    float rate=target<speed?brake
      :accel*(0.45f+0.55f*Mathf.Clamp01(speed/Mathf.Max(cruiseSpeed,0.1f)));
    speed=Mathf.MoveTowards(speed,target,rate*dt);
    transform.position+=fwd*speed*dt;
    // keep to right lane (frame-rate independent approach)
    Vector3 p=transform.position;
    float laneK=1f-Mathf.Exp(-2f*dt);
    if(dirX!=0){ float laneZ=Mathf.Round(p.z/blockPitch)*blockPitch+laneOffset*Mathf.Sign(dirX)*-1f; p.z=Mathf.Lerp(p.z,laneZ,laneK); }
    else { float laneX=Mathf.Round(p.x/blockPitch)*blockPitch+laneOffset*Mathf.Sign(dirZ); p.x=Mathf.Lerp(p.x,laneX,laneK); }
    // ---- body motion: pitch from accel, roll from yaw rate, road bob ----
    float accelNow=(speed-prevSpeed)/dt; prevSpeed=speed;
    accelSm=Mathf.Lerp(accelSm,accelNow,1f-Mathf.Exp(-5f*dt));
    float soft=kind switch{VehicleKind.TukTuk=>1.45f,VehicleKind.Microbus=>1.3f,
      VehicleKind.Truck=>1.25f,VehicleKind.Trailer=>1.15f,_=>1f}; // tall/soft bodies move more
    float pitchTarget=Mathf.Clamp(-accelSm*0.55f*soft,-2.4f,3.2f); // brake = nose dive
    Vector3 face=transform.forward;
    float yaw=Mathf.Atan2(face.x,face.z)*Mathf.Rad2Deg;
    if(yawValid){ float yawRate=Mathf.Clamp(Mathf.DeltaAngle(prevYaw,yaw)/dt,-90f,90f);
      yawRateSm=Mathf.Lerp(yawRateSm,yawRate,1f-Mathf.Exp(-4f*dt)); }
    prevYaw=yaw; yawValid=true;
    float rollTarget=Mathf.Clamp(yawRateSm*speed*0.045f*soft,-2.6f,2.6f); // lean out of the turn
    float bodyK=1f-Mathf.Exp(-4.5f*dt);
    pitchSm=Mathf.Lerp(pitchSm,pitchTarget,bodyK);
    rollSm=Mathf.Lerp(rollSm,rollTarget,bodyK);
    bobPhase+=speed*dt*2.2f; // ~2.9m road wavelength, tied to distance
    float bobAmp=(kind==VehicleKind.TukTuk?0.018f
      :kind==VehicleKind.Truck||kind==VehicleKind.Trailer?0.008f:0.012f)
      *Mathf.Clamp01(speed/6f);
    float idleShake=kind==VehicleKind.TukTuk&&speed<0.5f
      ?Mathf.Sin(Time.time*31f)*0.004f:0f; // two-stroke idle buzz
    p.y=baseY+Mathf.Sin(bobPhase)*bobAmp
        +Mathf.Sin(bobPhase*2.7f+1.3f)*bobAmp*0.4f+idleShake;
    transform.position=p;
    transform.rotation=Quaternion.Slerp(transform.rotation,
      Quaternion.LookRotation(fwd)*Quaternion.Euler(pitchSm,0f,rollSm),
      1f-Mathf.Exp(-3.2f*dt));
    // wheels roll at road speed about the axle (vehicle right)
    if(speed>0.01f&&wheels.Count>0){
     float spin=speed*dt/wheelRadius*Mathf.Rad2Deg;
     Vector3 axle=transform.right;
     foreach(var w in wheels) if(w) w.Rotate(axle,spin,Space.World); }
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
