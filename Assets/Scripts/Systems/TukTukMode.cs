using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using UnityEngine.InputSystem;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player;
using OjolEgypt.City; using OjolEgypt.AI;
namespace OjolEgypt.Systems {
 // Phase 253 HUGE LEAP 59: DRIVABLE TUK-TUK mode.
 // The ready-made TukTuk model (same licensed fleet model, never
 // code-built) waits in a marked bay ON THE ASPHALT parking lane by
 // ورشة عم حسن. Rent it for the day (120 EGP) or buy it outright
 // (8,000 EGP) from the garage card; enter on foot, drive with its
 // own arcade physics (3 wheels, tight turning, body roll, putt-putt
 // shake, reed horn), chase/driver/top cameras, fuel that drains and
 // refuels at the workshop, and a passenger trade: waiting passengers
 // at stands across the city hail you, board into the back seat,
 // ride to a marked destination and pay fare + tip. F steps out and
 // you walk back to your bike. HUD strip + minimap markers included.
 [DefaultExecutionOrder(910)]
 public class TukTukMode : MonoBehaviour {
  public static TukTukMode I;
  public PlayerController player;
  public const int RentPrice=120, BuyPrice=8000;
  public static readonly Vector3 Bay=new Vector3(-6.9f,0.7f,8f); // asphalt parking lane
  public bool Driving{get;private set;}
  public bool PassengerAboard{get;private set;}
  public int Fare{get;private set;}
  public int CamView{get;private set;}
  public float SpeedKmh=>rb?rb.linearVelocity.magnitude*3.6f:0f;
  public Vector3 TukPos=>tuk?tuk.position:Bay;
  public Vector3 TargetPos=>PassengerAboard?destPos:waitPos;
  public bool HasTarget=>Driving;
  public string DestName{get;private set;}="";
  public int Pieces{get;private set;}
  Transform tuk, visual, driverSeat, passSeat, marker;
  Rigidbody rb; float steerSm, throttleSm, tripT, promptT, visT;
  readonly List<Transform> wheels=new List<Transform>();
  Vector3 waitPos, destPos; int waitIdx, destIdx;
  GameObject waitFigure, hudStrip; Text hudText;
  // stands: name + road-side pickup point (asphalt edge, never sidewalk centre)
  static readonly (string n,Vector3 p)[] Stands={
   ("موقف الورشة",new Vector3(-6.9f,0.7f,20f)),
   ("سوق البركة",new Vector3(74.9f,0.7f,18f)),
   ("محطة المترو",new Vector3(81.1f,0.7f,-30f)),
   ("كورنيش النيل",new Vector3(68f,0.7f,317.2f)),
   ("مسجد النور",new Vector3(-6.9f,0.7f,-64f)),
   ("الحي الجديد",new Vector3(159.1f,0.7f,60f)),
   ("ميدان الحارة",new Vector3(6.9f,0.7f,-120f)),
   ("قهوة الحارة",new Vector3(-81.1f,0.7f,44f))};
  static readonly Color Navy=new Color(.07f,.13f,.28f),
   Orange=new Color(.96f,.45f,.08f), Teal=new Color(.05f,.42f,.44f),
   Cream=new Color(.96f,.92f,.82f), Glow=new Color(1f,.82f,.45f),
   White=new Color(.97f,.95f,.90f);
  readonly Dictionary<Color,Material> mats=new Dictionary<Color,Material>();
  Material Mat(Color c){ if(!mats.TryGetValue(c,out var m)){
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    m.color=c; if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",0.2f);
    if(c.a<0.99f){ m.SetFloat("_Surface",1f); m.SetFloat("_ZWrite",0f);
      m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
      m.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent; }
    mats[c]=m; } return m; }
  GameObject Prim(string n,PrimitiveType t,Vector3 p,Vector3 s,Color c,Transform parent,bool col=false){
   var go=GameObject.CreatePrimitive(t); go.name=n; go.transform.SetParent(parent,false);
   go.transform.localPosition=p; go.transform.localScale=s;
   go.GetComponent<Renderer>().sharedMaterial=Mat(c);
   if(!col){ var cc=go.GetComponent<Collider>(); if(cc)Destroy(cc); }
   Pieces++; return go; }
  void Awake(){ I=this; }
  void Start(){ BuildStand(); BuildTuk(); BuildMarker(); BuildHud();
   waitIdx=0; PlaceWaiting(0);
   var go=new GameObject("TukInteract"); go.transform.SetParent(transform,false);
   go.transform.position=Bay+new Vector3(-1.6f,0f,0f);
   var ip=go.AddComponent<InteractPoint>(); ip.player=player;
   ip.prompt="اركب التوكتوك 🛺 (الإيجار والشراء من الجراج)";
   ip.onUse=()=>TryEnter(); }
  public bool Owned=>SaveSystem.Data.tukOwned;
  public bool RentedToday=>SaveSystem.Data.tukRentedDay==SaveSystem.Data.day;
  public bool CanDrive=>Owned||RentedToday;
  public bool Rent(){
   if(Owned){ Toast("التوكتوك بتاعك أصلاً 🛺"); return false; }
   if(RentedToday){ Toast("مأجره النهاردة أصلاً 🛺"); return false; }
   if(!EconomySystem.Spend(RentPrice)){
     Toast($"معكش {RentPrice} ج.م إيجار التوكتوك 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   SaveSystem.Data.tukRentedDay=SaveSystem.Data.day; SaveSystem.Save();
   Toast($"أجرت التوكتوك لليوم 🛺 -{RentPrice} ج.م — واقف قدام الورشة");
   if(AudioManager.I)AudioManager.I.Cash(); return true; }
  public bool Buy(){
   if(Owned){ Toast("التوكتوك بتاعك أصلاً 🛺"); return false; }
   if(!EconomySystem.Spend(BuyPrice)){
     Toast($"معكش {BuyPrice} ج.م لشراء التوكتوك 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   SaveSystem.Data.tukOwned=true; SaveSystem.Save();
   Toast("مبروك! التوكتوك بقى بتاعك 🛺🎉");
   if(AudioManager.I)AudioManager.I.Cash(); return true; }
  public bool Refuel(){
   var d=SaveSystem.Data; if(d.tukFuel>92f){ Toast("تانك التوكتوك مليان ⛽"); return false; }
   int cost=Mathf.Max(5,Mathf.RoundToInt((100f-d.tukFuel)*0.45f));
   if(!EconomySystem.Spend(cost)){ Toast($"معكش {cost} ج.م بنزين 😅"); return false; }
   d.tukFuel=100f; SaveSystem.Save();
   Toast($"فوّلت التوكتوك ⛽ -{cost} ج.م");
   if(AudioManager.I)AudioManager.I.Cash(); return true; }
  // ---------- build ----------
  void BuildStand(){
   var root=new GameObject("TukStand"); root.transform.SetParent(transform,false);
   var t=root.transform;
   // bay lines ON THE ASPHALT parking lane (x -8.3..-5.5), tuk inside
   foreach(float lx in new[]{-8.3f,-5.5f})
     Prim("TukBayLine",PrimitiveType.Cube,new Vector3(lx,0.06f,8f),
       new Vector3(0.18f,0.03f,7.4f),White,t);
   foreach(float lz in new[]{4.4f,11.6f})
     Prim("TukBayLine",PrimitiveType.Cube,new Vector3(-6.9f,0.06f,lz),
       new Vector3(3f,0.03f,0.18f),White,t);
   Prim("TukSignPost",PrimitiveType.Cylinder,new Vector3(-8.7f,1.5f,12.4f),
     new Vector3(0.13f,1.5f,0.13f),Navy,t,true);
   Prim("TukSign",PrimitiveType.Cube,new Vector3(-8.7f,3.25f,12.4f),
     new Vector3(0.16f,1.15f,3.6f),Teal,t);
   CityGenerator.SignText(t,"موقف التوكتوك",new Vector3(-8.6f,3.25f,12.4f),90f,0.52f,3.3f);
   CityGenerator.SignText(t,"موقف التوكتوك",new Vector3(-8.8f,3.25f,12.4f),-90f,0.52f,3.3f);
   Prim("TukSignTrim",PrimitiveType.Cube,new Vector3(-8.7f,3.9f,12.4f),
     new Vector3(0.2f,0.16f,3.8f),Orange,t);
   Prim("TukLamp",PrimitiveType.Sphere,new Vector3(-8.7f,4.25f,12.4f),
     Vector3.one*0.42f,Glow,t);
   // fare board on the sidewalk edge
   Prim("FareBoard",PrimitiveType.Cube,new Vector3(-8.7f,1.15f,3.6f),
     new Vector3(0.14f,1.7f,2.2f),Cream,t,true);
   CityGenerator.SignText(t,"الأجرة من ١٥ جنيه",new Vector3(-8.61f,1.45f,3.6f),90f,0.34f,2f);
   CityGenerator.SignText(t,"حسب المشوار",new Vector3(-8.61f,0.85f,3.6f),90f,0.34f,2f);
   StaticCombiner.Combine(t,"TukStandMerged"); // renderer budget
  }
  void BuildTuk(){
   var root=new GameObject("PlayerTukTuk"); root.transform.SetParent(transform,false);
   root.transform.position=Bay; tuk=root.transform;
   var col=root.AddComponent<BoxCollider>();
   col.size=new Vector3(1.34f,1.7f,2.6f); col.center=new Vector3(0,0.15f,0);
   rb=root.AddComponent<Rigidbody>(); rb.mass=420f;
   rb.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;
   rb.interpolation=RigidbodyInterpolation.Interpolate;
   rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
   var vis=new GameObject("TukVisual"); vis.transform.SetParent(tuk,false);
   vis.transform.localPosition=new Vector3(0,-0.7f,0); visual=vis.transform;
   var prefab=Resources.Load<GameObject>("Models/TukTuk"); // ready model only
   if(prefab){ var go=Object.Instantiate(prefab,visual); go.name="TukTuk";
     go.transform.localPosition=Vector3.zero;
     go.transform.localRotation=Quaternion.Euler(-90f,0,0);
     go.transform.localScale=Vector3.one*100f;
     foreach(var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
     VehicleVariants.TintPaint(go);
     // no close-up overlay: renderer budget (ready model carries detail)
     foreach(var tr in root.GetComponentsInChildren<Transform>(true))
       if(tr.name.Contains("Wheel")) wheels.Add(tr);
   } else Debug.LogWarning("TukTuk ready model missing");
   // driver + passenger seated ready models (hidden until used)
   driverSeat=SeatedFigure("TukDriver",new Vector3(0,-0.05f,0.28f),true);
   passSeat=SeatedFigure("TukPassenger",new Vector3(0.18f,0.02f,-0.78f),false);
   driverSeat.gameObject.SetActive(false);
   passSeat.gameObject.SetActive(false);
   StaticCombiner.Combine(visual,"TukMerged",t=>t.name.Contains("Wheel"));
   // roof sign «توكتوك» so players spot THEIR tuk
   Prim("TukRoofSign",PrimitiveType.Cube,new Vector3(0,1.28f,-0.1f),
     new Vector3(1.15f,0.34f,0.1f),Orange,visual);
   CityGenerator.SignText(visual,"توكتوك",new Vector3(0,1.28f,-0.04f),180f,0.26f,1f);
   CityGenerator.SignText(visual,"توكتوك",new Vector3(0,1.28f,-0.16f),0f,0.26f,1f);
  }
  Transform SeatedFigure(string name,Vector3 pos,bool helmet){
   var holder=new GameObject(name); holder.transform.SetParent(tuk,false);
   holder.transform.localPosition=pos; holder.transform.localScale=Vector3.one*0.92f;
   var prefab=Resources.Load<GameObject>("Models/HeroRiderSeated");
   if(prefab){ var go=Object.Instantiate(prefab,holder.transform);
     go.name=name+"Model"; go.transform.localPosition=new Vector3(0,-0.55f,0.1f);
     foreach(var tr in go.GetComponentsInChildren<Transform>(true))
       if(tr.name=="Helmet"&&!helmet) tr.gameObject.SetActive(false);
     foreach(var c in go.GetComponentsInChildren<Collider>()) Destroy(c); }
   return holder.transform; }
  void BuildMarker(){
   var root=new GameObject("TukMarker"); root.transform.SetParent(transform,false);
   marker=root.transform;
   Prim("TukRing",PrimitiveType.Cylinder,new Vector3(0,0.08f,0),
     new Vector3(3.6f,0.05f,3.6f),new Color(.25f,.85f,.4f,.5f),marker);
   Prim("TukBeam",PrimitiveType.Cylinder,new Vector3(0,4.5f,0),
     new Vector3(0.55f,4.5f,0.55f),new Color(1f,.8f,.25f,.28f),marker);
   Prim("TukPin",PrimitiveType.Sphere,new Vector3(0,9.3f,0),
     Vector3.one*0.9f,Glow,marker);
   marker.gameObject.SetActive(false); }
  void BuildHud(){
   Canvas rootCanvas=null;
   foreach(var c in FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))
     if(c.name=="Canvas"){ rootCanvas=c; break; }
   if(!rootCanvas) return;
   hudStrip=new GameObject("TukHudStrip"); hudStrip.transform.SetParent(rootCanvas.transform,false);
   var rt=hudStrip.AddComponent<RectTransform>();
   rt.anchorMin=rt.anchorMax=new Vector2(.5f,0f); rt.pivot=new Vector2(.5f,0f);
   rt.anchoredPosition=new Vector2(0,112); rt.sizeDelta=new Vector2(680,54);
   var img=hudStrip.AddComponent<Image>(); img.color=new Color(.05f,.09f,.19f,.92f);
   img.raycastTarget=false;
   hudText=Bootstrap.Txt(hudStrip.transform,"",24,new Vector2(.5f,.5f),
     Vector2.zero,Cream);
   hudText.rectTransform.sizeDelta=new Vector2(660,48);
   hudText.raycastTarget=false;
   hudStrip.SetActive(false); }
  // ---------- passengers ----------
  void PlaceWaiting(int idx){
   waitIdx=((idx%Stands.Length)+Stands.Length)%Stands.Length;
   waitPos=Stands[waitIdx].p;
   if(waitFigure) Destroy(waitFigure);
   waitFigure=new GameObject("TukWaitingPassenger");
   waitFigure.transform.SetParent(transform,false);
   // stand on the sidewalk edge beside the road point
   Vector3 side=waitPos+new Vector3(waitPos.x<0?-2.2f:2.2f,-0.7f,0f);
   if(Mathf.Abs(waitPos.z)>300f) side=waitPos+new Vector3(0f,-0.7f,2.4f);
   waitFigure.transform.position=side;
   waitFigure.transform.rotation=Quaternion.Euler(0,waitPos.x<0?90f:-90f,0);
   PedestrianVariants.Build(waitFigure); // ready-model archetypes
   var ring=Prim("WaitRing",PrimitiveType.Cylinder,new Vector3(0,0.06f,0),
     new Vector3(1.7f,0.04f,1.7f),new Color(1f,.8f,.25f,.55f),waitFigure.transform);
   ring.transform.localPosition=new Vector3(0,0.06f,0);
   StaticCombiner.Combine(waitFigure.transform,"WaitMerged");
  }
  int FareFor(Vector3 a,Vector3 b)=>
    Mathf.RoundToInt((15f+Vector3.Distance(a,b)*0.32f)/5f)*5;
  public bool TryEnter(){
   if(Driving) return false;
   if(player&&player.Riding){ Toast("انزل من الموتوسيكل الأول (F) 🏍️"); return false; }
   if(!CanDrive){ Toast("أجّر التوكتوك أو اشتريه من جراج عم حسن الأول 🛺");
     return false; }
   if(SaveSystem.Data.tukFuel<=1f){ Toast("التوكتوك فاضي بنزين ⛽ فوّله من الجراج");
     return false; }
   Driving=true; CamView=0; tripT=0f;
   if(player){ player.enabled=false; if(player.cc)player.cc.enabled=false;
     player.transform.position=tuk.position; }
   if(driverSeat)driverSeat.gameObject.SetActive(true);
   if(hudStrip)hudStrip.SetActive(true); RefreshHud();
   Toast(PassengerAboard?$"كمّل مشوارك لـ{DestName} 🛺"
     :$"سوق التوكتوك 🛺 زبون مستني عند {Stands[waitIdx].n} — H كلاكس، F نزول، C كاميرا");
   if(AudioManager.I)AudioManager.I.Click(); return true; }
  public bool Exit(){
   if(!Driving) return false;
   if(SpeedKmh>14f){ Toast("هدّي الأول قبل ما تنزل 🛑"); return false; }
   Driving=false;
   if(rb){ rb.linearVelocity=Vector3.zero; rb.angularVelocity=Vector3.zero; }
   if(driverSeat)driverSeat.gameObject.SetActive(false);
   if(hudStrip)hudStrip.SetActive(false);
   if(marker)marker.gameObject.SetActive(false);
   if(player){ player.enabled=true; if(player.cc)player.cc.enabled=true;
     player.transform.position=tuk.position-tuk.right*1.7f+Vector3.up*0.3f;
     player.transform.rotation=tuk.rotation;
     if(player.Rig)player.Rig.Snap(); }
   Toast("نزلت من التوكتوك 🛺 موتوسيكلك مستنيك ترجعله");
   SaveSystem.Save(); return true; }
  public bool BoardPassenger(){
   if(!Driving||PassengerAboard) return false;
   if(Vector3.Distance(tuk.position,waitPos)>7f||SpeedKmh>12f){
     Toast($"قرّب وهدّي عند الزبون في {Stands[waitIdx].n} 🛺"); return false; }
   var rng=new System.Random(System.Environment.TickCount);
   do{ destIdx=rng.Next(Stands.Length); }while(destIdx==waitIdx);
   destPos=Stands[destIdx].p; DestName=Stands[destIdx].n;
   Fare=FareFor(waitPos,destPos); tripT=0f; PassengerAboard=true;
   if(waitFigure)waitFigure.SetActive(false);
   if(passSeat)passSeat.gameObject.SetActive(true);
   Toast($"الزبون ركب 🛺 عايز {DestName} — الأجرة {Fare} ج.م");
   if(AudioManager.I)AudioManager.I.Pickup(); return true; }
  public bool DropPassenger(){
   if(!Driving||!PassengerAboard) return false;
   if(Vector3.Distance(tuk.position,destPos)>8f||SpeedKmh>12f){
     Toast($"لسه ما وصلناش {DestName} 🛺"); return false; }
   float dist=Vector3.Distance(waitPos,destPos);
   int tip=tripT<dist*0.16f+25f?Mathf.Max(5,Fare/4):0;
   int total=Fare+tip;
   EconomySystem.Earn(total,"tuk");
   var d=SaveSystem.Data; d.tukTrips++; d.tukEarned+=total; SaveSystem.Save();
   PassengerAboard=false;
   if(passSeat)passSeat.gameObject.SetActive(false);
   Toast(tip>0?$"وصلنا {DestName} 🛺 +{total} ج.م (أجرة {Fare} + بقشيش {tip})"
              :$"وصلنا {DestName} 🛺 +{total} ج.م");
   if(AudioManager.I)AudioManager.I.Cash();
   PlaceWaiting(destIdx+1); return true; }
  public void Honk(){ if(AudioManager.I)
    AudioManager.I.TrafficHorn(tuk.position,VehicleKind.TukTuk); }
  // test hooks: deterministic drive input without a keyboard
  public float DebugThrottle, DebugSteer; public bool DebugBrake;
  void FixedUpdate(){ StepPhysics(Time.fixedDeltaTime); }
 public void DebugStep(float dt){ StepPhysics(dt); }
 void StepPhysics(float dtIn){
   if(!tuk||!rb) return;
   if(!Driving){ rb.linearVelocity*=0.8f; return; }
   var kb=Keyboard.current;
   float thr=DebugThrottle, steer=DebugSteer; bool brake=DebugBrake;
   if(kb!=null){
     if(kb.wKey.isPressed||kb.upArrowKey.isPressed)thr+=1f;
     if(kb.sKey.isPressed||kb.downArrowKey.isPressed)thr-=1f;
     if(kb.dKey.isPressed||kb.rightArrowKey.isPressed)steer+=1f;
     if(kb.aKey.isPressed||kb.leftArrowKey.isPressed)steer-=1f;
     brake|=kb.spaceKey.isPressed; }
   if(Mathf.Abs(TouchControls.Throttle)>Mathf.Abs(thr))thr=TouchControls.Throttle;
   if(Mathf.Abs(TouchControls.Steer)>Mathf.Abs(steer))steer=TouchControls.Steer;
   brake|=TouchControls.Brake;
   float dt=dtIn;
   throttleSm=Mathf.Lerp(throttleSm,Mathf.Clamp(thr,-1f,1f),1f-Mathf.Exp(-6f*dt));
   steerSm=Mathf.Lerp(steerSm,Mathf.Clamp(steer,-1f,1f),1f-Mathf.Exp(-8f*dt));
   Vector3 fwd=tuk.forward; fwd.y=0f; fwd.Normalize();
   Vector3 right=tuk.right; right.y=0f; right.Normalize();
   Vector3 vel=rb.linearVelocity;
   float fSpeed=Vector3.Dot(vel,fwd), rSpeed=Vector3.Dot(vel,right);
   float fuel=SaveSystem.Data.tukFuel;
   float top=13.9f; // 50 km/h tuk top speed
   float accel=0f;
   if(fuel>0f&&throttleSm>0.02f)
     accel=throttleSm*7.5f*Mathf.Clamp01(1f-fSpeed/top);
   else if(throttleSm<-0.02f)
     accel=fSpeed>0.6f?throttleSm*11f // S = brake while moving
       :throttleSm*4.2f*Mathf.Clamp01(1f+fSpeed/4.5f); // then reverse
   if(brake) accel-=Mathf.Sign(fSpeed)*Mathf.Min(Mathf.Abs(fSpeed)/dt,12f);
   vel+=fwd*accel*dt;
   vel-=right*rSpeed*Mathf.Min(1f,9f*dt); // 3-wheel lateral grip
   vel-=fwd*fSpeed*0.22f*dt; // rolling drag / putt-putt coast
   vel.y=rb.linearVelocity.y;
   rb.linearVelocity=vel;
   float yawRate=steerSm*Mathf.Clamp(fSpeed*0.34f,-1.55f,1.55f)
     *(fSpeed<0f?-1f:1f)*Mathf.Sign(fSpeed==0f?1f:fSpeed);
   if(Mathf.Abs(fSpeed)>0.25f)
     rb.MoveRotation(rb.rotation*Quaternion.Euler(0f,
       steerSm*Mathf.Clamp(Mathf.Abs(fSpeed)*0.30f,0f,1.5f)
       *Mathf.Sign(fSpeed)*Mathf.Rad2Deg*dt,0f));
   // body roll + engine shake on the visual only
   float shake=Mathf.Abs(fSpeed)>0.3f?Mathf.Sin(Time.time*31f)*0.008f:0f;
   if(visual){ visual.localRotation=Quaternion.Euler(
       Mathf.Clamp(-accel*0.35f,-3f,3f),0f,
       Mathf.Clamp(-steerSm*fSpeed*0.55f,-7f,7f));
     visual.localPosition=new Vector3(0,-0.7f+shake,0); }
   foreach(var w in wheels) if(w)
     w.Rotate(Vector3.right,fSpeed*dt/0.28f*Mathf.Rad2Deg,Space.Self);
   if(Mathf.Abs(fSpeed)>0.5f)
     SaveSystem.Data.tukFuel=Mathf.Max(0f,fuel-dt*0.16f);
   if(player) player.transform.position=tuk.position;
  }
  void Update(){
   visT-=Time.deltaTime;
   if(visT<=0f){ visT=0.5f;
     var cam=Camera.main;
     Vector3 cp=cam?cam.transform.position:TukPos;
     if(tuk)tuk.gameObject.SetActive(Driving||Vector3.Distance(cp,tuk.position)<130f);
     if(waitFigure)waitFigure.SetActive(!PassengerAboard&&
       Vector3.Distance(cp,waitPos)<95f); }
   if(!Driving) return;
   tripT+=Time.deltaTime;
   var kb=Keyboard.current;
   if(kb!=null){
     if(kb.fKey.wasPressedThisFrame)Exit();
     if(kb.hKey.wasPressedThisFrame)Honk();
     if(kb.cKey.wasPressedThisFrame)CamView=(CamView+1)%3;
     if(kb.eKey.wasPressedThisFrame){
       if(PassengerAboard)DropPassenger(); else BoardPassenger(); } }
   if(TouchControls.ConsumeInteract()){
     if(PassengerAboard)DropPassenger(); else BoardPassenger(); }
   // marker over target + prompt when close
   if(marker){ marker.gameObject.SetActive(true);
     marker.position=new Vector3(TargetPos.x,0.1f,TargetPos.z);
     float s=1f+Mathf.Sin(Time.time*4f)*0.08f;
     marker.localScale=new Vector3(s,1f,s); }
   promptT-=Time.deltaTime;
   float dist=Vector3.Distance(tuk.position,TargetPos);
   if(promptT<=0f&&dist<8f&&SpeedKmh<14f){ promptT=6f;
     Toast(PassengerAboard?"وصلنا تقريبًا 🛺 هدّي ودوس E لتنزيل الزبون"
       :"الزبون هنا 🛺 هدّي ودوس E لركوبه"); }
   RefreshHud(); }
  void RefreshHud(){
   if(hudText&&tuk){ var d=SaveSystem.Data;
     float dist=Vector3.Distance(tuk.position,TargetPos);
     string job=PassengerAboard
       ?$"🛺 {DestName} • {Mathf.RoundToInt(dist)} م • أجرة {Fare} ج.م"
       :$"🛺 زبون عند {Stands[waitIdx].n} • {Mathf.RoundToInt(dist)} م";
     hudText.text=UI.ArabicShaper.Shape(
       $"{job}  |  {Mathf.RoundToInt(SpeedKmh)} كم/س  |  ⛽ {Mathf.RoundToInt(d.tukFuel)}%"); }
  }
  void LateUpdate(){
   if(!Driving||!tuk) return;
   var cam=Camera.main; if(!cam) return;
   Vector3 bp=tuk.position, fwd=tuk.forward, right=tuk.right;
   Vector3 eye,look;
   switch(CamView){
    case 1: eye=bp+fwd*0.55f+Vector3.up*1.55f; // driver view over the cowl
      look=bp+fwd*16f+Vector3.up*1.1f; break;
    case 2: eye=bp+Vector3.up*34f-fwd*6f; look=bp+fwd*4f; break; // top
    default: eye=bp-fwd*7.6f+Vector3.up*3.6f+right*0.8f; // chase
      look=bp+fwd*7f+Vector3.up*1.2f; break; }
   cam.transform.position=Vector3.Distance(cam.transform.position,eye)>40f||CamView==1
     ?eye:Vector3.Lerp(cam.transform.position,eye,0.14f);
   cam.transform.rotation=Quaternion.LookRotation(look-cam.transform.position);
   cam.fieldOfView=CamView==1?66f:58f; }
  static void Toast(string m){ if(UI.Toast.I) UI.Toast.I.Show(m); }
 }
}
