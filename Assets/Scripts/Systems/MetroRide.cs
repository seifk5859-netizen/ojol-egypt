using System.Collections.Generic; using UnityEngine;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player; using OjolEgypt.City;
namespace OjolEgypt.Systems {
 // Phase 251 HUGE LEAP 57: the metro is ENTERABLE and RIDEABLE.
 // Walk into محطة الحارة / محطة الكورنيش hall, buy a ticket at the
 // machines (10 EGP, bike stays parked where you left it — or 30 EGP
 // and the bike is transported to the other station's parking bay),
 // pass the fare gates, climb the stairs + footbridge to the platform,
 // wait for the train, board through sliding doors, ride inside the
 // cabin watching the city pass, and step out at the other station.
 [DefaultExecutionOrder(900)]
 public class MetroRide : MonoBehaviour {
  public static MetroRide I;
  public PlayerController player;
  public const int Fare=10, BikeFare=30;
  public static readonly float[] StationZ={-39f,273f};
  public static readonly string[] StationName={"الحارة","الكورنيش"};
  public bool HasTicket{get;private set;}
  public bool TicketWithBike{get;private set;}
  public int RidesDone{get;private set;}
  public string State{get;private set;}="idle"; // idle/wait/boarding/riding/arriving/departing
  public bool Riding=>State=="riding"||State=="boarding"||State=="arriving";
  int origin, dest; float phaseT, fromZ, toZ; bool announced;
  Vector3 boardFrom, exitTo;
  readonly List<(Transform t,Vector3 basePos)> barriers=new List<(Transform,Vector3)>();
  readonly List<(Transform t,Vector3 basePos,float dir)> doors=new List<(Transform,Vector3,float)>();
  float gateOpen01, doorOpen01; bool scanned; Transform trainT;
  void Awake(){ I=this; }
  void Start(){
   foreach(int st in new[]{0,1}){
    float z=StationZ[st];
    Point(new Vector3(100.5f,0f,z-10.6f),
      $"اشتري تذكرة مترو ({Fare} ج.م) — الموتوسيكل يفضل مكانه 🎟️",
      ()=>BuyTicket(false));
    Point(new Vector3(110.5f,0f,z+8.6f),
      $"تذكرة + نقل الموتوسيكل للمحطة التانية ({BikeFare} ج.م) 🏍️",
      ()=>BuyTicket(true));
    Point(new Vector3(81.1f,8.7f,z),
      $"اركب المترو ل{StationName[1-st]} 🚇",()=>Board(st));
    Point(new Vector3(81.1f,8.7f,z+14f),
      $"اركب المترو ل{StationName[1-st]} 🚇",()=>Board(st));
   }
  }
  void Point(Vector3 at,string prompt,System.Action use){
   var go=new GameObject("MetroInteract"); go.transform.SetParent(transform,false);
   go.transform.position=at;
   var ip=go.AddComponent<InteractPoint>(); ip.prompt=prompt; ip.onUse=use; ip.player=player;
  }
  void Scan(){
   if(scanned) return; scanned=true;
   foreach(var t in FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
    if(t.name=="MetroTrain") trainT=t;
    if(t.name=="MetroGateBarrier") barriers.Add((t,t.localPosition));
    if(t.name=="MetroDoorPanel"){
     float centre=Mathf.Abs(t.localPosition.z+4.6f)<Mathf.Abs(t.localPosition.z-4.6f)?-4.6f:4.6f;
     doors.Add((t,t.localPosition,Mathf.Sign(t.localPosition.z-centre))); }
   }
  }
  public bool BuyTicket(bool withBike){
   if(State!="idle"){ Toast("استنى القطر يا كابتن 🚇"); return false; }
   if(HasTicket){ Toast("معاك تذكرة أصلاً 🎟️ عدّي من البوابات واطلع الرصيف"); return false; }
   int cost=withBike?BikeFare:Fare;
   if(!EconomySystem.Spend(cost)){
    Toast($"معكش {cost} ج.م للتذكرة 😅"); if(AudioManager.I)AudioManager.I.Decline(); return false; }
   HasTicket=true; TicketWithBike=withBike;
   Toast(withBike
     ? $"تذكرة + نقل موتوسيكل 🎟️ -{cost} ج.م — عدّي البوابات واطلع الرصيف"
     : $"تذكرة مترو 🎟️ -{cost} ج.م — الموتوسيكل هيفضل مكانه، عدّي البوابات");
   if(AudioManager.I)AudioManager.I.Cash();
   return true;
  }
  public bool Board(int from){
   if(State!="idle") return false;
   if(player&&player.Riding){ Toast("انزل من الموتوسيكل الأول (F) 🏍️"); return false; }
   if(!HasTicket){ Toast("اشتري تذكرة من الماكينات في الصالة الأول 🎟️"); return false; }
   origin=from; dest=1-from; announced=false;
   float dir=Mathf.Sign(StationZ[dest]-StationZ[origin]);
   MetroRig.Controlled=true; MetroRig.DoorsOpen=false;
   fromZ=StationZ[origin]-dir*190f; toZ=StationZ[origin];
   MetroRig.ControlledZ=fromZ;
   State="wait"; phaseT=0f;
   Toast($"القطر جاي على رصيف {StationName[origin]}… استنى ورا الخط الأصفر 🚇");
   if(AudioManager.I)AudioManager.I.Click();
   return true;
  }
  static float Smooth(float u){ u=Mathf.Clamp01(u); return u*u*(3f-2f*u); }
  void Update(){ Tick(Time.deltaTime); }
 public void DebugTick(float sec){ Tick(sec); LateUpdate(); } // test hook
 void Tick(float dt){
   Scan();
   // fare gates: open for a ticket holder standing at the gate row
   bool gateWant=false;
   if(HasTicket&&player&&State=="idle")
    foreach(float z in StationZ)
     if(Mathf.Abs(player.transform.position.z-z)<14f&&
        Mathf.Abs(player.transform.position.x-106.5f)<5f&&
        player.transform.position.y<3f) gateWant=true;
   gateOpen01=Mathf.MoveTowards(gateOpen01,gateWant?1f:0f,dt*2.2f);
   foreach(var b in barriers) if(b.t)
    b.t.localPosition=b.basePos+Vector3.down*(gateOpen01*1.18f);
   bool doorWant=State=="boarding"||State=="arriving";
   doorOpen01=Mathf.MoveTowards(doorOpen01,doorWant?1f:0f,dt*1.8f);
   foreach(var d in doors) if(d.t)
    d.t.localPosition=d.basePos+new Vector3(0f,0f,d.dir*doorOpen01*0.82f);
   if(State=="idle") return;
   phaseT+=dt;
   if(trainT) trainT.position=new Vector3(78f,8.35f,MetroRig.ControlledZ);
   float dir=Mathf.Sign(StationZ[dest]-StationZ[origin]);
   switch(State){
    case "wait": {
     MetroRig.ControlledZ=Mathf.Lerp(fromZ,toZ,Smooth(phaseT/6f));
     if(phaseT>=6f){ State="boarding"; phaseT=0f; MetroRig.DoorsOpen=true;
       boardFrom=player?player.transform.position:new Vector3(81.1f,8.7f,StationZ[origin]);
       if(player){ player.enabled=false; if(player.cc)player.cc.enabled=false; }
       Toast($"وصل قطر {StationName[dest]} — اركب يا كابتن 🚇"); }
     break; }
    case "boarding": {
     Vector3 seat=new Vector3(77.3f,9.0f,MetroRig.ControlledZ-7.6f);
     if(player) player.transform.position=
       Vector3.Lerp(boardFrom,seat,Smooth(phaseT/1.6f));
     if(phaseT>=2.8f){ State="riding"; phaseT=0f; MetroRig.DoorsOpen=false;
       fromZ=StationZ[origin]; toZ=StationZ[dest];
       HasTicket=false;
       Toast($"المترو اتحرك — المحطة الجاية {StationName[dest]} 🚇"); }
     break; }
    case "riding": {
     float u=phaseT/16f;
     MetroRig.ControlledZ=Mathf.Lerp(fromZ,toZ,Smooth(u));
     if(player){ player.transform.position=
        new Vector3(77.3f,9.0f,MetroRig.ControlledZ-7.6f);
       player.transform.rotation=Quaternion.Euler(0f,90f,0f); }
     if(!announced&&u>0.55f){ announced=true;
       Toast($"المحطة الجاية {StationName[dest]} — جهّز نفسك للنزول 🚇"); }
     if(u>=1f){ State="arriving"; phaseT=0f; MetroRig.DoorsOpen=true;
       exitTo=new Vector3(81.1f,8.7f,StationZ[dest]);
       if(TicketWithBike) TransportBike();
       Toast($"وصلنا {StationName[dest]} — انزل يا كابتن 🚇"); }
     break; }
    case "arriving": {
     Vector3 seat=new Vector3(77.3f,9.0f,MetroRig.ControlledZ-7.6f);
     if(player) player.transform.position=
       Vector3.Lerp(seat,exitTo,Smooth(phaseT/1.6f));
     if(phaseT>=2.6f){ State="departing"; phaseT=0f; MetroRig.DoorsOpen=false;
       RidesDone++; TicketWithBike=false;
       if(player){ player.enabled=true; if(player.cc)player.cc.enabled=true;
         if(player.Rig)player.Rig.Snap(); }
       fromZ=StationZ[dest]; toZ=StationZ[dest]+dir*230f; }
     break; }
    case "departing": {
     MetroRig.ControlledZ=Mathf.Lerp(fromZ,toZ,Smooth(phaseT/6f));
     if(phaseT>=6f){ State="idle"; MetroRig.Controlled=false; }
     break; }
   }
  }
  void TransportBike(){
   if(!player||!player.bike) return;
   var bike=player.bike; var rb=bike.GetComponent<Rigidbody>();
   // parking bay on the asphalt at the destination station (never sidewalk)
   Vector3 bay=new Vector3(83.6f,0.6f,StationZ[dest]-19f);
   bike.transform.position=bay;
   bike.transform.rotation=Quaternion.Euler(0f,0f,0f);
   if(rb){ rb.position=bay; rb.linearVelocity=Vector3.zero; rb.angularVelocity=Vector3.zero; }
   Toast("الموتوسيكل اتنقل وراكن جنب المحطة 🏍️");
  }
  // cabin camera: inside the ride car, hero + seats + city through glass
  void LateUpdate(){
   if(!Riding) return;
   var cam=Camera.main; if(!cam) return;
   float tz=MetroRig.ControlledZ;
   if(trainT) trainT.position=new Vector3(78f,8.35f,tz);
   Vector3 eye=new Vector3(76.6f,10.7f,tz-13.8f);
   Vector3 look=new Vector3(82.5f,10.1f,tz-5.5f);
   cam.transform.position=eye;
   cam.transform.rotation=Quaternion.LookRotation(look-eye);
   cam.fieldOfView=62f;
  }
  static void Toast(string m){ if(UI.Toast.I) UI.Toast.I.Show(m); }
 }
}
