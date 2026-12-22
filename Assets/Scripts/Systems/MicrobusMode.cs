using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using UnityEngine.InputSystem;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player;
using OjolEgypt.City; using OjolEgypt.AI;
namespace OjolEgypt.Systems {
 // Phase 256 HUGE LEAP 62: DRIVABLE MICROBUS ROUTE JOB.
 // The ready-made Microbus model (same licensed fleet model, never
 // code-built) waits in a marked bay ON THE ASPHALT parking lane.
 // Rent it for the day (300 EGP) or buy it (25,000 EGP) from the
 // garage strip or the phone «خطي» tab. Drive a fixed 8-stop loop
 // (ورشة ← مسجد ← ميدان ← قهوة ← سوق ← مترو ← حي جديد ← كورنيش):
 // passengers queue at every stop, board and pay the 8 EGP fare to
 // the conductor (who calls the stops), ride seated inside and
 // alight at their stop. Each leg has a schedule; arriving on time
 // pays a bonus and finishing the full loop pays a route bonus.
 // Heavy arcade physics (slow steering, body roll, brake dive),
 // chase/driver/top cameras, fuel, HUD strip, minimap markers.
 [DefaultExecutionOrder(911)]
 public class MicrobusMode : MonoBehaviour {
  public static MicrobusMode I;
  public PlayerController player;
  public const int RentPrice=300, BuyPrice=25000, Fare=8, Capacity=12;
  public static readonly Vector3 Bay=new Vector3(4.55f,0.7f,-64f); // asphalt parking lane by the mosque stop
  public bool Driving{get;private set;}
  public bool PanelOpen=>panel!=null&&panel.activeSelf;
  public int Aboard{get;private set;}
  public int NextStop{get;private set;}=1;
  public int CamView{get;private set;}
  public int Pieces{get;private set;}
  public int LoopFares{get;private set;}
  public float LegLeft{get;private set;}
  public float SpeedKmh=>rb?rb.linearVelocity.magnitude*3.6f:0f;
  public Vector3 BusPos=>bus?bus.position:Bay;
  public Vector3 TargetPos=>Stops[NextStop].p;
  public string NextStopName=>Stops[NextStop].n;
  public static readonly (string n,Vector3 p)[] Stops={
   ("مسجد النور",new Vector3(4.55f,0.7f,-64f)),
   ("ميدان الحارة",new Vector3(4.55f,0.7f,-120f)),
   ("قهوة الحارة",new Vector3(-81.1f,0.7f,44f)),
   ("سوق البركة",new Vector3(74.9f,0.7f,18f)),
   ("محطة المترو",new Vector3(81.1f,0.7f,-30f)),
   ("الحي الجديد",new Vector3(159.1f,0.7f,60f)),
   ("كورنيش النيل",new Vector3(68f,0.7f,317.2f)),
   ("موقف الورشة",new Vector3(4.55f,0.7f,-24f))};
  Transform bus, visual, marker;
  Rigidbody rb; float steerSm, throttleSm, legT, legBudget, promptT, visT;
  readonly List<Transform> wheels=new List<Transform>();
  readonly List<int> dests=new List<int>(); // destination stop per passenger
  readonly List<GameObject> queues=new List<GameObject>();
  readonly List<GameObject> stopRoots=new List<GameObject>();
  readonly List<GameObject> seated=new List<GameObject>();
  GameObject hudStrip, panel, panelContent; Text hudText;
  static readonly Color Navy=new Color(.07f,.13f,.28f),
   Orange=new Color(.96f,.45f,.08f), Teal=new Color(.05f,.42f,.44f),
   Cream=new Color(.96f,.92f,.82f), Glow=new Color(1f,.82f,.45f),
   White=new Color(.97f,.95f,.90f), Gold=new Color(1f,.8f,.2f);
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
  void Start(){ BuildStops(); BuildBus(); BuildMarker(); BuildHud(); BuildPanel();
   legBudget=LegBudgetFor(0,1); legT=0f;
   var go=new GameObject("BusInteract"); go.transform.SetParent(transform,false);
   go.transform.position=Bay+new Vector3(1.9f,0f,0f);
   var ip=go.AddComponent<InteractPoint>(); ip.player=player;
   ip.prompt="سوق الميكروباص 🚐 (الإيجار والشراء من الجراج أو الموبايل)";
   ip.onUse=()=>TryEnter(); }
  public bool Owned=>SaveSystem.Data.busOwned;
  public bool RentedToday=>SaveSystem.Data.busRentedDay==SaveSystem.Data.day;
  public bool CanDrive=>Owned||RentedToday;
  public bool Rent(){
   if(Owned){ Toast("الميكروباص بتاعك أصلاً 🚐"); return false; }
   if(RentedToday){ Toast("مأجره النهاردة أصلاً 🚐"); return false; }
   if(!EconomySystem.Spend(RentPrice)){
     Toast($"معكش {RentPrice} ج.م إيجار الميكروباص 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   SaveSystem.Data.busRentedDay=SaveSystem.Data.day; SaveSystem.Save();
   Toast($"أجرت الميكروباص لليوم 🚐 -{RentPrice} ج.م — واقف في الموقف");
   if(AudioManager.I)AudioManager.I.Cash(); return true; }
  public bool Buy(){
   if(Owned){ Toast("الميكروباص بتاعك أصلاً 🚐"); return false; }
   if(!EconomySystem.Spend(BuyPrice)){
     Toast($"معكش {BuyPrice} ج.م لشراء الميكروباص 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   SaveSystem.Data.busOwned=true; SaveSystem.Save();
   Toast("مبروك! الميكروباص بقى بتاعك 🚐🎉");
   if(AudioManager.I)AudioManager.I.Cash(); return true; }
  public bool Refuel(){
   var d=SaveSystem.Data; if(d.busFuel>92f){ Toast("تانك الميكروباص مليان ⛽"); return false; }
   int cost=Mathf.Max(10,Mathf.RoundToInt((100f-d.busFuel)*0.9f));
   if(!EconomySystem.Spend(cost)){ Toast($"معكش {cost} ج.م سولار 😅"); return false; }
   d.busFuel=100f; SaveSystem.Save();
   Toast($"فوّلت الميكروباص ⛽ -{cost} ج.م");
   if(AudioManager.I)AudioManager.I.Cash(); return true; }
  static float LegBudgetFor(int from,int to)=>
    Vector3.Distance(Stops[from].p,Stops[to].p)/8.5f+30f; // schedule seconds
  // ---------- build ----------
  void BuildStops(){
   var root=new GameObject("BusStops"); root.transform.SetParent(transform,false);
   for(int i=0;i<Stops.Length;i++){
    var (n,p)=Stops[i];
    var stop=new GameObject("BusStop"+i); stop.transform.SetParent(root.transform,false);
    var t=stop.transform;
    // bay lines ON THE ASPHALT around the stop point
    bool ew=Mathf.Abs(p.z)>300f; // corniche stop runs east-west
    foreach(float o in new[]{-2.1f,2.1f})
      Prim("BusBayLine",PrimitiveType.Cube,
        ew?new Vector3(p.x,0.06f,p.z+o):new Vector3(p.x+o,0.06f,p.z),
        ew?new Vector3(11f,0.03f,0.18f):new Vector3(0.18f,0.03f,11f),White,t);
    // sign pole on the sidewalk edge beside the bay
    Vector3 side=p+(ew?new Vector3(0f,0f,2.9f)
      :new Vector3(p.x<0?-2.9f:2.9f,0f,0f));
    Prim("BusSignPost",PrimitiveType.Cylinder,side+new Vector3(0,1.6f,0),
      new Vector3(0.13f,1.6f,0.13f),Navy,t,true);
    Prim("BusSign",PrimitiveType.Cube,side+new Vector3(0,3.35f,0),
      ew?new Vector3(3.8f,1.15f,0.16f):new Vector3(0.16f,1.15f,3.8f),Teal,t);
    float yaw=ew?0f:90f;
    CityGenerator.SignText(t,"موقف "+n,side+new Vector3(ew?0:0.1f,3.35f,ew?0.1f:0),
      yaw,0.5f,3.5f);
    CityGenerator.SignText(t,"موقف "+n,side+new Vector3(ew?0:-0.1f,3.35f,ew?-0.1f:0),
      yaw+180f,0.5f,3.5f);
    Prim("BusSignTrim",PrimitiveType.Cube,side+new Vector3(0,4.0f,0),
      ew?new Vector3(4f,0.16f,0.2f):new Vector3(0.2f,0.16f,4f),Orange,t);
    Prim("BusLamp",PrimitiveType.Sphere,side+new Vector3(0,4.35f,0),
      Vector3.one*0.42f,Glow,t);
    // shelter bench on the sidewalk edge
    Prim("BusBench",PrimitiveType.Cube,side+new Vector3(ew?2.6f:0,0.5f,ew?0:2.6f),
      ew?new Vector3(2.6f,0.14f,0.55f):new Vector3(0.55f,0.14f,2.6f),Orange,t,true);
    StaticCombiner.Combine(t,"BusStopMerged"+i); stopRoots.Add(stop);
    // waiting queue: ready-model people on the sidewalk edge
    var q=new GameObject("BusQueue"+i); q.transform.SetParent(transform,false);
    Vector3 qbase=side+new Vector3(ew?-1.5f:0,-0.7f,ew?0:-1.5f);
    q.transform.position=qbase;
    for(int k=0;k<3;k++){
     var fig=new GameObject("BusWaiting"+i+"_"+k);
     fig.transform.SetParent(q.transform,false);
     fig.transform.localPosition=ew?new Vector3(k*1.1f,0,0):new Vector3(0,0,k*1.1f);
     fig.transform.rotation=Quaternion.Euler(0,ew?180f:(p.x<0?90f:-90f),0);
     PedestrianVariants.Build(fig); }
    StaticCombiner.Combine(q.transform,"BusQueueMerged"+i);
    queues.Add(q);
   }
  }
  void BuildBus(){
   var root=new GameObject("PlayerMicrobus"); root.transform.SetParent(transform,false);
   root.transform.position=Bay; bus=root.transform;
   var col=root.AddComponent<BoxCollider>();
   col.size=new Vector3(1.9f,2.2f,4.9f); col.center=new Vector3(0,0.4f,0);
   rb=root.AddComponent<Rigidbody>(); rb.mass=2100f;
   rb.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;
   rb.interpolation=RigidbodyInterpolation.Interpolate;
   rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
   var vis=new GameObject("BusVisual"); vis.transform.SetParent(bus,false);
   vis.transform.localPosition=new Vector3(0,-0.7f,0); visual=vis.transform;
   var prefab=Resources.Load<GameObject>("Models/Microbus"); // ready model only
   if(prefab){ var go=Object.Instantiate(prefab,visual); go.name="Microbus";
     go.transform.localPosition=Vector3.zero;
     go.transform.localRotation=Quaternion.Euler(-90f,0,0);
     go.transform.localScale=Vector3.one*100f;
     foreach(var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
     VehicleVariants.TintPaint(go);
     foreach(var tr in root.GetComponentsInChildren<Transform>(true))
       if(tr.name.Contains("Wheel")) wheels.Add(tr);
   } else Debug.LogWarning("Microbus ready model missing");
   // driver + conductor + seated passengers (ready seated models)
   var driver=SeatedFigure("BusDriver",new Vector3(-0.45f,0.15f,1.55f),true);
   driver.gameObject.SetActive(false); seated.Add(driver.gameObject); // index0 driver
   var cond=SeatedFigure("BusConductor",new Vector3(0.62f,0.15f,1.5f),false);
   cond.gameObject.SetActive(false); seated.Add(cond.gameObject); // index1 conductor
   for(int i=0;i<8;i++){
    float x=i%2==0?-0.45f:0.45f, z=0.75f-(i/2)*0.85f;
    var s=SeatedFigure("BusPassenger"+i,new Vector3(x,0.15f,z),false);
    s.gameObject.SetActive(false); seated.Add(s.gameObject); }

   // roof route sign «ورشة ← كورنيش» so players spot THEIR bus
   Prim("BusRoofSign",PrimitiveType.Cube,new Vector3(0,2.05f,0.4f),
     new Vector3(1.7f,0.42f,0.1f),Orange,visual);
   CityGenerator.SignText(visual,"الورشة - الكورنيش",new Vector3(0,2.05f,0.47f),180f,0.3f,1.6f);
   CityGenerator.SignText(visual,"الورشة - الكورنيش",new Vector3(0,2.05f,0.33f),0f,0.3f,1.6f);
   // side route boards
   foreach(float sx in new[]{-0.99f,0.99f}){
    Prim("BusSideBoard",PrimitiveType.Cube,new Vector3(sx,1.02f,0.2f),
      new Vector3(0.05f,0.4f,2.6f),Cream,visual);
    CityGenerator.SignText(visual,"سوق - مترو - كورنيش",
      new Vector3(sx+(sx<0?-0.04f:0.04f),1.02f,0.2f),sx<0?-90f:90f,0.28f,2.5f); }
   StaticCombiner.Combine(visual,"BusMerged",t=>t.name.Contains("Wheel")); // renderer budget
  }
  Transform SeatedFigure(string name,Vector3 pos,bool helmet){
   var holder=new GameObject(name); holder.transform.SetParent(bus,false);
   holder.transform.localPosition=pos; holder.transform.localScale=Vector3.one*0.92f;
   var prefab=Resources.Load<GameObject>("Models/HeroRiderSeated");
   if(prefab){ var go=Object.Instantiate(prefab,holder.transform);
     go.name=name+"Model"; go.transform.localPosition=new Vector3(0,-0.55f,0.1f);
     foreach(var tr in go.GetComponentsInChildren<Transform>(true))
       if(tr.name=="Helmet"&&!helmet) tr.gameObject.SetActive(false);
     foreach(var c in go.GetComponentsInChildren<Collider>()) Destroy(c); }
   StaticCombiner.Combine(holder.transform,name+"Merged");
   return holder.transform; }
  void RefreshSeated(){
   if(seated.Count<2) return;
   seated[0].SetActive(Driving); seated[1].SetActive(Driving);
   for(int i=2;i<seated.Count;i++) seated[i].SetActive(Driving&&Aboard>i-2); }
  void BuildMarker(){
   var root=new GameObject("BusMarker"); root.transform.SetParent(transform,false);
   marker=root.transform;
   Prim("BusRing",PrimitiveType.Cylinder,new Vector3(0,0.08f,0),
     new Vector3(5.2f,0.05f,5.2f),new Color(.25f,.85f,.4f,.5f),marker);
   Prim("BusBeam",PrimitiveType.Cylinder,new Vector3(0,5f,0),
     new Vector3(0.7f,5f,0.7f),new Color(1f,.8f,.25f,.28f),marker);
   Prim("BusPin",PrimitiveType.Sphere,new Vector3(0,10.4f,0),
     Vector3.one*1.05f,Glow,marker);
   marker.gameObject.SetActive(false); }
  void BuildHud(){
   Canvas rootCanvas=null;
   foreach(var c in FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))
     if(c.name=="Canvas"){ rootCanvas=c; break; }
   if(!rootCanvas) return;
   hudStrip=new GameObject("BusHudStrip"); hudStrip.transform.SetParent(rootCanvas.transform,false);
   var rt=hudStrip.AddComponent<RectTransform>();
   rt.anchorMin=rt.anchorMax=new Vector2(.5f,0f); rt.pivot=new Vector2(.5f,0f);
   rt.anchoredPosition=new Vector2(0,184); rt.sizeDelta=new Vector2(700,54); // above touch buttons, no overlap
   var img=hudStrip.AddComponent<Image>(); img.color=new Color(.05f,.09f,.19f,.92f);
   img.raycastTarget=false;
   hudText=Bootstrap.Txt(hudStrip.transform,"",23,new Vector2(.5f,.5f),
     Vector2.zero,Cream);
   hudText.rectTransform.sizeDelta=new Vector2(680,48);
   hudText.raycastTarget=false;
   hudStrip.SetActive(false); }
  // ---------- phone / garage panel ----------
  void BuildPanel(){
   Canvas rootCanvas=null;
   foreach(var c in FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))
     if(c.name=="Canvas"){ rootCanvas=c; break; }
   if(!rootCanvas) return;
   panel=new GameObject("MicrobusPanel"); panel.transform.SetParent(rootCanvas.transform,false);
   var rt=panel.AddComponent<RectTransform>();
   rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f); rt.sizeDelta=new Vector2(860,640);
   var img=panel.AddComponent<Image>(); img.sprite=Bootstrap.Art("garage-banner");
   img.type=Image.Type.Simple; img.color=new Color(.30f,.34f,.48f,.98f);
   img.preserveAspect=false;
   Bootstrap.PanelOutline(panel); Bootstrap.AccentStrip(panel.transform,7f);
   Bootstrap.ArtBanner(panel.transform,"wasselha-logo",new Vector2(.5f,1f),
     new Vector2(388,-46),new Vector2(68,68),1f,0f); // logo intact, no white edges
   panelContent=new GameObject("BusPanelContent");
   panelContent.transform.SetParent(panel.transform,false);
   var crt=panelContent.AddComponent<RectTransform>();
   crt.anchorMin=crt.anchorMax=new Vector2(.5f,1f); crt.pivot=new Vector2(.5f,1f);
   crt.sizeDelta=new Vector2(860,640);
   var close=Bootstrap.Btn(panel.transform,"اقفل ✕",new Vector2(0,1),
     new Vector2(105,-44),new Vector2(180,52),new Color(.15f,.65f,.3f));
   close.gameObject.name="BusPanelClose";
   close.onClick.AddListener(()=>Close());
   panel.SetActive(false); }
  Text PTxt(string s,int size,Vector2 pos,Color col,Vector2 sz,bool display=false){
   var t=Bootstrap.Txt(panelContent.transform,s,size,new Vector2(.5f,1f),pos,col);
   if(display)t.font=Bootstrap.DisplayFont;
   t.rectTransform.sizeDelta=sz; t.raycastTarget=false; return t; }
  public void Open(){ if(!panel) return;
   UI.HUD.FitPanel(panel); panel.SetActive(true);
   Bootstrap.PanelCanvas(panel); panel.transform.SetAsLastSibling();
   RefreshPanel();
   if(GameManager.I)GameManager.I.PushPause(this); else Time.timeScale=0f; }
  public void Close(){ bool was=PanelOpen; if(panel)panel.SetActive(false);
   if(!was)return;
   if(GameManager.I)GameManager.I.PopPause(this); else Time.timeScale=1f; }
  void RefreshPanel(){
   if(!panelContent)return;
   for(int i=panelContent.transform.childCount-1;i>=0;i--)
    DestroyImmediate(panelContent.transform.GetChild(i).gameObject);
   var d=SaveSystem.Data;
   PTxt("خط الميكروباص 🚐",38,new Vector2(0,-46),Gold,new Vector2(520,54),true);
   PTxt($"الأجرة {Fare} ج.م • سعة {Capacity} راكب • مكافأة مواعيد + مكافأة لفة كاملة",
     21,new Vector2(0,-100),Cream,new Vector2(800,36));
   string route="";
   for(int i=0;i<Stops.Length;i++) route+=(i>0?" ← ":"")+(i+1)+"-"+Stops[i].n;
   var rt2=PTxt(route,20,new Vector2(0,-150),White,new Vector2(800,64));
   rt2.horizontalOverflow=HorizontalWrapMode.Wrap;
   PTxt($"معاك {d.money} ج.م • سولار {Mathf.RoundToInt(d.busFuel)}% • لفات {d.busLoops} • ركاب {d.busPassengers} • كسبت {d.busEarned} ج.م",
     21,new Vector2(0,-216),Cream,new Vector2(800,36));
   PTxt(Owned?"الميكروباص بتاعك ✓":RentedToday?"مأجره النهاردة ✓"
     :$"إيجار اليوم {RentPrice} / شراء {BuyPrice} ج.م",
     24,new Vector2(0,-262),Gold,new Vector2(700,40),true);
   float y=-350f;
   if(CanDrive){
    var drive=Bootstrap.Btn(panelContent.transform,"سوق الخط 🚐",new Vector2(.5f,1f),
      new Vector2(150f,y),new Vector2(270,60),Bootstrap.BrandOrange);
    drive.gameObject.name="BusPanelDrive";
    drive.onClick.AddListener(()=>{ Close();
      if(player&&player.Riding)player.ToggleRide();
      if(player)player.transform.position=Bay+new Vector3(1.9f,0.3f,0);
      TryEnter(); });
    var fuel=Bootstrap.Btn(panelContent.transform,"فوّل سولار ⛽",new Vector2(.5f,1f),
      new Vector2(-150f,y),new Vector2(270,60),Bootstrap.BrandNavySoft);
    fuel.gameObject.name="BusPanelFuel";
    fuel.onClick.AddListener(()=>{ if(Refuel())RefreshPanel(); });
   } else {
    var rent=Bootstrap.Btn(panelContent.transform,$"أجّر اليوم {RentPrice}",new Vector2(.5f,1f),
      new Vector2(150f,y),new Vector2(270,60),Bootstrap.BrandOrange);
    rent.gameObject.name="BusPanelRent";
    rent.onClick.AddListener(()=>{ if(Rent())RefreshPanel(); });
    var buy=Bootstrap.Btn(panelContent.transform,$"اشتريه {BuyPrice}",new Vector2(.5f,1f),
      new Vector2(-150f,y),new Vector2(270,60),Bootstrap.BrandNavySoft);
    buy.gameObject.name="BusPanelBuy";
    buy.onClick.AddListener(()=>{ if(Buy())RefreshPanel(); });
   }
   PTxt("المحطة الجاية: "+NextStopName+" • ركاب على العربية: "+Aboard,
     20,new Vector2(0,-430),Cream,new Vector2(760,34));
  }
  // ---------- driving / route ----------
  public bool TryEnter(){
   if(Driving) return false;
   if(player&&player.Riding){ Toast("انزل من الموتوسيكل الأول (F) 🏍️"); return false; }
   if(TukTukMode.I&&TukTukMode.I.Driving){ Toast("انزل من التوكتوك الأول 🛺"); return false; }
   if(!CanDrive){ Toast("أجّر الميكروباص أو اشتريه من الجراج أو تبويب «خطي» 🚐");
     return false; }
   if(SaveSystem.Data.busFuel<=1f){ Toast("الميكروباص فاضي سولار ⛽ فوّله من الجراج");
     return false; }
   Driving=true; CamView=0; if(bus)bus.gameObject.SetActive(true);
   if(player){ player.enabled=false; if(player.cc)player.cc.enabled=false;
     player.transform.position=bus.position; }
   RefreshSeated();
   if(hudStrip)hudStrip.SetActive(true); RefreshHud();
   Toast($"سوق الميكروباص 🚐 المحطة الجاية {NextStopName} — هدّي عندها ودوس E، H كلاكس، F نزول، C كاميرا");
   if(AudioManager.I)AudioManager.I.Click(); return true; }
  public bool Exit(){
   if(!Driving) return false;
   if(SpeedKmh>14f){ Toast("هدّي الأول قبل ما تنزل 🛑"); return false; }
   Driving=false;
   if(rb){ rb.linearVelocity=Vector3.zero; rb.angularVelocity=Vector3.zero; }
   RefreshSeated();
   if(hudStrip)hudStrip.SetActive(false);
   if(marker)marker.gameObject.SetActive(false);
   if(player){ player.enabled=true; if(player.cc)player.cc.enabled=true;
     player.transform.position=bus.position+bus.right*2.2f+Vector3.up*0.3f;
     player.transform.rotation=bus.rotation;
     if(player.Rig)player.Rig.Snap(); }
   Toast("نزلت من الميكروباص 🚐 الخط مستنيك تكمله");
   SaveSystem.Save(); return true; }
  int QueueAt(int stop,int loopSeed)=>
    2+((stop*7+loopSeed*3+SaveSystem.Data.day)%4); // 2..5 waiting
  public bool ServeStop(){
   if(!Driving) return false;
   int stop=NextStop;
   if(Vector3.Distance(bus.position,Stops[stop].p)>9f||SpeedKmh>12f){
     Toast($"قرّب وهدّي عند محطة {Stops[stop].n} 🚐"); return false; }
   var d=SaveSystem.Data;
   int alighted=dests.RemoveAll(x=>x==stop);
   Aboard=dests.Count;
   int waiting=QueueAt(stop,d.busLoops);
   int boarded=Mathf.Min(waiting,Capacity-Aboard);
   var rng=new System.Random(stop*131+d.busLoops*17+d.day*7+Aboard);
   for(int i=0;i<boarded;i++){
     int ahead=1+rng.Next(Stops.Length-1);
     dests.Add((stop+ahead)%Stops.Length); }
   Aboard=dests.Count;
   int fares=boarded*Fare; LoopFares+=fares;
   if(fares>0)EconomySystem.Earn(fares,"microbus");
   d.busPassengers+=boarded; d.busEarned+=fares;
   bool onTime=legT<=legBudget;
   int bonus=0;
   if(onTime){ bonus=15; EconomySystem.Earn(bonus,"microbus");
     d.busEarned+=bonus; }
   // conductor call
   string call=boarded>0
     ?$"الكمسرى: {boarded} راكب! الأجرة {Fare} يا حضرات 🚐"
     :"الكمسرى: فاضي يا أسطى، كمّل 🚐";
   if(alighted>0)call=$"الكمسرى: {alighted} نازل هنا! • "+call;
   Toast(call+(fares>0?$" +{fares} ج.م":"")+(bonus>0?$" • مكافأة مواعيد +{bonus}":""));
   if(AudioManager.I){ AudioManager.I.Pickup(); if(fares>0)AudioManager.I.Cash(); }
   int prev=stop; NextStop=(stop+1)%Stops.Length;
   if(NextStop==1||(prev==Stops.Length-1&&NextStop==0)){
     // completed the loop back to the workshop stop next
   }
   if(prev==Stops.Length-1){ // full loop done
     d.busLoops++; int loopBonus=100;
     EconomySystem.Earn(loopBonus,"microbus"); d.busEarned+=loopBonus;
     Toast($"لفة كاملة خلصت 🚐🎉 مكافأة خط +{loopBonus} ج.م • أجرة اللفة {LoopFares} ج.م");
     LoopFares=0; }
   legBudget=LegBudgetFor(prev,NextStop); legT=0f;
   RefreshSeated(); SaveSystem.Save(); RefreshHud();
   return true; }
  public void Honk(){ if(AudioManager.I)
    AudioManager.I.TrafficHorn(bus.position,VehicleKind.Microbus); }
  public float DebugThrottle, DebugSteer; public bool DebugBrake;
  void FixedUpdate(){ StepPhysics(Time.fixedDeltaTime); }
  public void DebugStep(float dt){ StepPhysics(dt); }
  void StepPhysics(float dtIn){
   if(!bus||!rb) return;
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
   throttleSm=Mathf.Lerp(throttleSm,Mathf.Clamp(thr,-1f,1f),1f-Mathf.Exp(-4f*dt));
   steerSm=Mathf.Lerp(steerSm,Mathf.Clamp(steer,-1f,1f),1f-Mathf.Exp(-5f*dt));
   Vector3 fwd=bus.forward; fwd.y=0f; fwd.Normalize();
   Vector3 right=bus.right; right.y=0f; right.Normalize();
   Vector3 vel=rb.linearVelocity;
   float fSpeed=Vector3.Dot(vel,fwd), rSpeed=Vector3.Dot(vel,right);
   float fuel=SaveSystem.Data.busFuel;
   float load=1f+Aboard*0.012f; // passengers make it heavier
   float top=19.4f; // 70 km/h microbus top speed
   float accel=0f;
   if(fuel>0f&&throttleSm>0.02f)
     accel=throttleSm*5.2f/load*Mathf.Clamp01(1f-fSpeed/top);
   else if(throttleSm<-0.02f)
     accel=fSpeed>0.6f?throttleSm*8.5f
       :throttleSm*3.2f*Mathf.Clamp01(1f+fSpeed/4f);
   if(brake) accel-=Mathf.Sign(fSpeed)*Mathf.Min(Mathf.Abs(fSpeed)/dt,9f);
   vel+=fwd*accel*dt;
   vel-=right*rSpeed*Mathf.Min(1f,7f*dt); // heavy lateral grip
   vel-=fwd*fSpeed*0.18f*dt;
   vel.y=rb.linearVelocity.y;
   rb.linearVelocity=vel;
   if(Mathf.Abs(fSpeed)>0.25f)
     rb.MoveRotation(rb.rotation*Quaternion.Euler(0f,
       steerSm*Mathf.Clamp(Mathf.Abs(fSpeed)*0.20f,0f,0.95f)
       *Mathf.Sign(fSpeed)*Mathf.Rad2Deg*dt,0f));
   if(visual){ visual.localRotation=Quaternion.Euler(
       Mathf.Clamp(-accel*0.45f,-3.5f,3.5f),0f,
       Mathf.Clamp(-steerSm*fSpeed*0.38f,-5f,5f)); }
   foreach(var w in wheels) if(w)
     w.Rotate(Vector3.right,fSpeed*dt/0.36f*Mathf.Rad2Deg,Space.Self);
   if(Mathf.Abs(fSpeed)>0.5f)
     SaveSystem.Data.busFuel=Mathf.Max(0f,fuel-dt*0.22f*load);
   if(player) player.transform.position=bus.position;
  }
  void Update(){
   visT-=Time.deltaTime;
   if(visT<=0f){ visT=0.5f;
     var cam=Camera.main;
     Vector3 cp=cam?cam.transform.position:BusPos;
     if(bus)bus.gameObject.SetActive(Driving||Vector3.Distance(cp,bus.position)<55f);
     for(int i=0;i<queues.Count;i++)
       if(queues[i])queues[i].SetActive(Driving&&i==NextStop&&
         Vector3.Distance(cp,Stops[i].p)<80f); // renderer budget: one queue
     for(int i=0;i<stopRoots.Count;i++)
       if(stopRoots[i])stopRoots[i].SetActive(
         Vector3.Distance(cp,Stops[i].p)<38f); }
   if(!Driving) return;
   legT+=Time.deltaTime; LegLeft=Mathf.Max(0f,legBudget-legT);
   var kb=Keyboard.current;
   if(kb!=null){
     if(kb.fKey.wasPressedThisFrame)Exit();
     if(kb.hKey.wasPressedThisFrame)Honk();
     if(kb.cKey.wasPressedThisFrame)CamView=(CamView+1)%3;
     if(kb.eKey.wasPressedThisFrame)ServeStop(); }
   if(TouchControls.ConsumeInteract())ServeStop();
   if(marker){ marker.gameObject.SetActive(true);
     marker.position=new Vector3(TargetPos.x,0.1f,TargetPos.z);
     float s=1f+Mathf.Sin(Time.time*4f)*0.08f;
     marker.localScale=new Vector3(s,1f,s); }
   promptT-=Time.deltaTime;
   float dist=Vector3.Distance(bus.position,TargetPos);
   if(promptT<=0f&&dist<10f&&SpeedKmh<14f){ promptT=6f;
     Toast($"محطة {NextStopName} 🚐 هدّي ودوس E لركوب ونزول الركاب"); }
   RefreshHud(); }
  void RefreshHud(){
   if(hudText&&bus){ var d=SaveSystem.Data;
     float dist=Vector3.Distance(bus.position,TargetPos);
     hudText.text=UI.ArabicShaper.Shape(
       $"🚐 {NextStopName} • {Mathf.RoundToInt(dist)} م • ركاب {Aboard}/{Capacity} • مواعيد {Mathf.RoundToInt(LegLeft)}ث  |  {Mathf.RoundToInt(SpeedKmh)} كم/س  |  ⛽ {Mathf.RoundToInt(d.busFuel)}%"); }
  }
  void LateUpdate(){
   if(!Driving||!bus) return;
   var cam=Camera.main; if(!cam) return;
   Vector3 bp=bus.position, fwd=bus.forward, right=bus.right;
   Vector3 eye,look;
   switch(CamView){
    case 1: eye=bp+fwd*1.7f+Vector3.up*1.9f; // driver view
      look=bp+fwd*18f+Vector3.up*1.2f; break;
    case 2: eye=bp+Vector3.up*42f-fwd*7f; look=bp+fwd*5f; break; // top
    default: eye=bp-fwd*10.5f+Vector3.up*4.6f+right*1f; // chase
      look=bp+fwd*8f+Vector3.up*1.3f; break; }
   cam.transform.position=Vector3.Distance(cam.transform.position,eye)>45f||CamView==1
     ?eye:Vector3.Lerp(cam.transform.position,eye,0.13f);
   cam.transform.rotation=Quaternion.LookRotation(look-cam.transform.position);
   cam.fieldOfView=CamView==1?66f:58f; }
  static void Toast(string m){ if(UI.Toast.I) UI.Toast.I.Show(m); }
 }
}
