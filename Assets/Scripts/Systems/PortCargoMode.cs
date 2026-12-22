using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using UnityEngine.InputSystem;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player;
using OjolEgypt.City; using OjolEgypt.AI;
namespace OjolEgypt.Systems {
 // Phase 258 HUGE LEAP 64: DRIVABLE FORKLIFT + CARGO TRUCK AT THE PORT.
 // A ready-made CC0 forklift (3DAssets.dev, see docs/LICENSES.md) and
 // the ready-made TrailerTruck wait on the yard apron (asphalt, marked
 // loading bay, never a sidewalk). Take the contract: drive the
 // forklift (rear-steer feel, Q/E or touch buttons raise/lower the
 // fork carriage), pick 4 pallets (crates + a mini container), load
 // them onto the truck bed one by one, then drive the loaded truck
 // across the city to the «مخزن المدينة» dock, park in the bay and
 // unload. Pay = base + integrity bonus + time bonus; hard collisions
 // damage the cargo and cut the pay. Chase/driver/top cameras, HUD.
 [DefaultExecutionOrder(931)]
 public class PortCargoMode : MonoBehaviour {
  public static PortCargoMode I;
  public PlayerController player;
  public const int PalletsTotal=4, BasePay=650;
  public static readonly Vector3 ForkHome=new Vector3(424f,0.55f,-64f);
  public static readonly Vector3 TruckHome=new Vector3(440f,0.9f,-56f);
  public static readonly Vector3 DockPos=new Vector3(4.55f,0.9f,-24f); // asphalt bay by workshop
  static readonly Vector3[] PalletHome={
   new Vector3(412f,0f,-66f),new Vector3(416.5f,0f,-66f),
   new Vector3(421f,0f,-66f),new Vector3(425.5f,0f,-66f)};
  public string Stage{get;private set;}="idle"; // idle/load/drive/unload/done
  public int Loaded{get;private set;} public int Unloaded{get;private set;}
  public float Integrity{get;private set;}=100f;
  public float ForkHeight{get;private set;} // 0..1 carriage
  public bool DrivingFork{get;private set;} public bool DrivingTruck{get;private set;}
  public bool Carrying{get;private set;} public int CamView{get;private set;}
  public int Pieces{get;private set;} public int LastPay{get;private set;}
  public float ContractTime{get;private set;}
  public float SpeedKmh{get{ var r=DrivingFork?forkRb:truckRb;
    return r?r.linearVelocity.magnitude*3.6f:0f; } }
  public Vector3 ForkPos=>fork?fork.position:ForkHome;
  public Vector3 TruckPos=>truck?truck.position:TruckHome;
  public Vector3 TargetPos=>Stage=="drive"||Stage=="unload"?DockPos
    :Carrying?TruckPos+new Vector3(0,0,4.5f)
    :Loaded<PalletsTotal?PalletHome[Mathf.Min(Loaded,PalletsTotal-1)]:TruckPos;
  Transform fork,forkVisual,truck,truckVisual,carriage,marker,driverFork,driverTruck;
  Vector3 carriageBase; bool carriageBaseSet;
  Rigidbody forkRb,truckRb;
  readonly List<Transform> pallets=new List<Transform>();
  readonly List<Transform> forkWheels=new List<Transform>();
  readonly List<Transform> truckWheels=new List<Transform>();
  int carryingIdx=-1; float steerSm,thrSm,unloadT,promptT,visT,dmgCool;
  bool forkUpTouch,forkDownTouch;
  GameObject hudStrip,forkBtns,bayRoot,dockRoot; Text hudText;
  static readonly Color Navy=new Color(.07f,.13f,.28f),
   Orange=new Color(.96f,.45f,.08f), Cream=new Color(.96f,.92f,.82f),
   White=new Color(.97f,.95f,.90f), Steel=new Color(.42f,.46f,.50f),
   SteelD=new Color(.28f,.31f,.35f), Wood=new Color(.45f,.32f,.20f),
   Yellow=new Color(.95f,.72f,.10f), Teal=new Color(.05f,.42f,.44f),
   Glow=new Color(1f,.82f,.45f), Red=new Color(.72f,.18f,.14f);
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
  void Start(){ BuildForklift(); BuildTruck(); BuildPallets(); BuildDock();
   BuildMarker(); BuildHud(); BuildForkButtons();
   if(fork)fork.gameObject.SetActive(false);
   if(truck)truck.gameObject.SetActive(false);
   foreach(var pl in pallets) if(pl)pl.gameObject.SetActive(false);
   if(bayRoot)bayRoot.SetActive(false);
   if(dockRoot)dockRoot.SetActive(false);
   Point(ForkHome+new Vector3(0,0,2.2f),"سوق الرافعة الشوكية 🏗️ حمّل الشاحنة",()=>EnterFork());
   Point(TruckHome+new Vector3(0,0,3.4f),"سوق شاحنة البضايع 🚛",()=>EnterTruck());
   Point(DockPos+new Vector3(2.6f,0,0),"فرّغ الشحنة في مخزن المدينة 📦",()=>TryUnload()); }
  void Point(Vector3 at,string prompt,System.Action use){
   var go=new GameObject("CargoInteract"); go.transform.SetParent(transform,false);
   go.transform.position=at;
   var ip=go.AddComponent<InteractPoint>(); ip.prompt=prompt; ip.onUse=use;
   ip.player=player; ip.needsOnFoot=false; }
  // ---------- build ----------
  Transform Seated(string name,Transform parent,Vector3 pos){
   var holder=new GameObject(name); holder.transform.SetParent(parent,false);
   holder.transform.localPosition=pos; holder.transform.localScale=Vector3.one*0.92f;
   var prefab=Resources.Load<GameObject>("Models/HeroRiderSeated");
   if(prefab){ var go=Object.Instantiate(prefab,holder.transform);
     go.name=name+"Model"; go.transform.localPosition=new Vector3(0,-0.55f,0.1f);
     foreach(var c in go.GetComponentsInChildren<Collider>()) Destroy(c); }
   StaticCombiner.Combine(holder.transform,name+"Merged");
   holder.SetActive(false); return holder.transform; }
  void BuildForklift(){
   var root=new GameObject("PlayerForklift"); root.transform.SetParent(transform,false);
   root.transform.position=ForkHome; root.transform.rotation=Quaternion.Euler(0,90f,0);
   fork=root.transform;
   var col=root.AddComponent<BoxCollider>();
   col.size=new Vector3(1.35f,1.7f,3.1f); col.center=new Vector3(0,0.45f,0.1f);
   forkRb=root.AddComponent<Rigidbody>(); forkRb.mass=2600f;
   forkRb.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;
   forkRb.interpolation=RigidbodyInterpolation.Interpolate;
   forkRb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
   root.AddComponent<CargoHitRelay>().owner=this;
   var vis=new GameObject("ForkVisual"); vis.transform.SetParent(fork,false);
   vis.transform.localPosition=new Vector3(0,1.22f,0); forkVisual=vis.transform; // FBX origin above ground
   var prefab=Resources.Load<GameObject>("Models/Forklift"); // ready CC0 model
   if(prefab){ var go=Object.Instantiate(prefab,vis.transform); go.name="ForkliftModel";
     go.transform.localPosition=Vector3.zero;
     go.transform.localRotation=Quaternion.Euler(0,180f,0);
     go.transform.localScale=Vector3.one*90f; // FBX imports at cm scale
     foreach(var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
     foreach(var tr in go.GetComponentsInChildren<Transform>(true)){
       if(tr.name.Contains("wheel")) forkWheels.Add(tr);
       if(tr.name=="fork-carriage") carriage=tr; }
   } else Debug.LogWarning("Forklift ready model missing");
   // hi-vis beacon + work light so it reads as YOUR forklift
   Prim("ForkBeacon",PrimitiveType.Sphere,new Vector3(0,2.15f,-0.5f),
     Vector3.one*0.26f,Orange,vis.transform);
   Prim("ForkStripe",PrimitiveType.Cube,new Vector3(0,0.62f,-1.62f),
     new Vector3(1.15f,0.3f,0.06f),Orange,vis.transform);
   CityGenerator.SignText(vis.transform,"رافعة الميناء",
     new Vector3(0.68f,0.95f,-0.4f),90f,0.34f,1.7f);
   CityGenerator.SignText(vis.transform,"رافعة الميناء",
     new Vector3(-0.68f,0.95f,-0.4f),-90f,0.34f,1.7f);
   driverFork=Seated("ForkDriver",fork,new Vector3(0,1.05f,-0.75f));
   // marked loading bay lines on the yard asphalt around fork+truck+pallets
   var bay=new GameObject("LoadingBay"); bay.transform.SetParent(transform,false); bayRoot=bay;
   foreach(float dz in new[]{-47.6f,-70.4f})
     Prim("BayLine",PrimitiveType.Cube,new Vector3(428f,0.09f,dz),
       new Vector3(44f,0.03f,0.3f),Yellow,bay.transform);
   foreach(float dx in new[]{406f,450f})
     Prim("BayLine",PrimitiveType.Cube,new Vector3(dx,0.09f,-59f),
       new Vector3(0.3f,0.03f,23f),Yellow,bay.transform);
   CityGenerator.SignText(bay.transform,"منطقة التحميل",
     new Vector3(428f,0.12f,-68.6f),180f,0.9f,10f);
   StaticCombiner.Combine(bay.transform,"LoadingBayMerged");
  }
  void BuildTruck(){
   var root=new GameObject("PlayerCargoTruck"); root.transform.SetParent(transform,false);
   root.transform.position=TruckHome; root.transform.rotation=Quaternion.Euler(0,90f,0);
   truck=root.transform;
   var col=root.AddComponent<BoxCollider>();
   col.size=new Vector3(2.2f,2.2f,5.8f); col.center=new Vector3(0,0.4f,0);
   truckRb=root.AddComponent<Rigidbody>(); truckRb.mass=6500f;
   truckRb.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;
   truckRb.interpolation=RigidbodyInterpolation.Interpolate;
   truckRb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
   root.AddComponent<CargoHitRelay>().owner=this;
   var vis=new GameObject("TruckVisual"); vis.transform.SetParent(truck,false);
   vis.transform.localPosition=new Vector3(0,-0.9f,0); truckVisual=vis.transform;
   var prefab=Resources.Load<GameObject>("Models/PickupLoad"); // ready model
   if(prefab){ var go=Object.Instantiate(prefab,vis.transform); go.name="CargoTruckModel";
     go.transform.localPosition=Vector3.zero;
     go.transform.localRotation=Quaternion.Euler(-90f,0,0);
     go.transform.localScale=Vector3.one*100f;
     foreach(var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
     VehicleVariants.TintPaint(go);
     foreach(var tr in root.GetComponentsInChildren<Transform>(true))
       if(tr.name.Contains("Wheel")) truckWheels.Add(tr);
   } else Debug.LogWarning("TrailerTruck ready model missing");
   // flat loading deck + side rails behind the cab so pallets ride visible
   Prim("TruckDeck",PrimitiveType.Cube,new Vector3(0,1.05f,-1.3f),
     new Vector3(2.1f,0.12f,3.6f),SteelD,vis.transform);
   foreach(float sx in new[]{-1.16f,1.16f})
     Prim("TruckRail",PrimitiveType.Cube,new Vector3(sx*0.92f,1.45f,-1.3f),
       new Vector3(0.08f,0.7f,3.6f),Orange,vis.transform);
   Prim("TruckTailGate",PrimitiveType.Cube,new Vector3(0,1.45f,-3.12f),
     new Vector3(2.1f,0.75f,0.08f),Orange,vis.transform);
   CityGenerator.SignText(vis.transform,"شحن الميناء - المدينة",
     new Vector3(1.1f,1.5f,-1.3f),90f,0.4f,3.2f);
   CityGenerator.SignText(vis.transform,"شحن الميناء - المدينة",
     new Vector3(-1.1f,1.5f,-1.3f),-90f,0.4f,3.2f);
   driverTruck=Seated("TruckDriver",truck,new Vector3(-0.5f,0.55f,1.55f));
  }
  Transform BuildPallet(int i,Vector3 at){
   var root=new GameObject("CargoPallet"+i); root.transform.SetParent(transform,false);
   root.transform.position=at;
   var t=root.transform;
   // wooden pallet slats
   for(int s=0;s<5;s++) Prim("PalletSlat",PrimitiveType.Cube,
     new Vector3(-0.64f+s*0.32f,0.09f,0),new Vector3(0.24f,0.07f,1.5f),Wood,t);
   foreach(float dz in new[]{-0.62f,0f,0.62f})
     Prim("PalletBearer",PrimitiveType.Cube,new Vector3(0,0.2f,dz),
       new Vector3(1.5f,0.14f,0.18f),Wood,t);
   if(i==3){ // mini container load
     var c=new Color(.10f,.55f,.58f);
     Prim("MiniContainer",PrimitiveType.Cube,new Vector3(0,0.95f,0),
       new Vector3(1.45f,1.35f,1.45f),c,t);
     for(int r=0;r<4;r++) Prim("MiniRib",PrimitiveType.Cube,
       new Vector3(-0.55f+r*0.37f,0.95f,0.74f),new Vector3(0.1f,1.25f,0.04f),
       new Color(.07f,.4f,.42f),t);
     CityGenerator.SignText(t,"حاوية",new Vector3(0,0.95f,0.78f),180f,0.5f,1.2f);
   } else { // stacked crates with straps + label
     Color[] cols={new Color(.66f,.54f,.38f),new Color(.72f,.60f,.42f),
       new Color(.58f,.48f,.34f)};
     Prim("CrateA",PrimitiveType.Cube,new Vector3(0,0.62f,0),
       new Vector3(1.4f,0.7f,1.4f),cols[i%3],t);
     Prim("CrateB",PrimitiveType.Cube,new Vector3(0.08f,1.28f,-0.05f),
       new Vector3(1.15f,0.62f,1.15f),cols[(i+1)%3],t);
     foreach(float sx in new[]{-0.45f,0.45f})
       Prim("Strap",PrimitiveType.Cube,new Vector3(sx,0.95f,0),
         new Vector3(0.09f,1.45f,1.46f),SteelD,t);
     CityGenerator.SignText(t,i==0?"بضايع":i==1?"قطع غيار":"مواد غذائية",
       new Vector3(0,0.62f,0.72f),180f,0.42f,1.3f);
   }
   StaticCombiner.Combine(t,"CargoPalletMerged"+i);
   return t; }
  void BuildPallets(){ for(int i=0;i<PalletsTotal;i++)
    pallets.Add(BuildPallet(i,PalletHome[i])); }
  void BuildDock(){
   var root=new GameObject("CityWarehouseDock"); root.transform.SetParent(transform,false); dockRoot=root;
   var t=root.transform;
   // bay lines on the asphalt parking lane (never the sidewalk)
   foreach(float dx in new[]{-1.9f,1.9f})
     Prim("DockLine",PrimitiveType.Cube,DockPos+new Vector3(dx,-0.82f,0),
       new Vector3(0.22f,0.03f,11f),Yellow,t);
   // sign pole + board at the kerb edge, crates waiting on the dock strip
   Prim("DockPost",PrimitiveType.Cylinder,new Vector3(7.6f,2.2f,-24f),
     new Vector3(0.16f,2.2f,0.16f),Navy,t,true);
   Prim("DockBoard",PrimitiveType.Cube,new Vector3(7.6f,4.6f,-24f),
     new Vector3(0.18f,1.5f,5.2f),Teal,t);
   CityGenerator.SignText(t,"مخزن المدينة - استلام بضايع",
     new Vector3(7.45f,4.6f,-24f),-90f,0.62f,4.8f);
   CityGenerator.SignText(t,"مخزن المدينة - استلام بضايع",
     new Vector3(7.75f,4.6f,-24f),90f,0.62f,4.8f);
   Prim("DockTrim",PrimitiveType.Cube,new Vector3(7.6f,5.45f,-24f),
     new Vector3(0.22f,0.18f,5.4f),Orange,t);
   Prim("DockLamp",PrimitiveType.Sphere,new Vector3(7.6f,5.85f,-24f),
     Vector3.one*0.45f,Glow,t);
   for(int i=0;i<3;i++){
     Prim("DockPallet",PrimitiveType.Cube,new Vector3(7.4f,0.12f,-29.5f+i*1.9f),
       new Vector3(1.5f,0.16f,1.5f),Wood,t);
     Prim("DockCrate",PrimitiveType.Cube,new Vector3(7.4f,0.65f,-29.5f+i*1.9f),
       new Vector3(1.2f,0.9f,1.2f),new Color(.66f,.54f,.38f),t,true); }
   StaticCombiner.Combine(t,"CityDockMerged");
  }
  void BuildMarker(){
   var root=new GameObject("CargoMarker"); root.transform.SetParent(transform,false);
   marker=root.transform;
   Prim("CargoRing",PrimitiveType.Cylinder,new Vector3(0,0.08f,0),
     new Vector3(4.6f,0.05f,4.6f),new Color(.25f,.85f,.4f,.5f),marker);
   Prim("CargoBeam",PrimitiveType.Cylinder,new Vector3(0,5f,0),
     new Vector3(0.7f,5f,0.7f),new Color(1f,.8f,.25f,.28f),marker);
   Prim("CargoPin",PrimitiveType.Sphere,new Vector3(0,10.4f,0),
     Vector3.one*1.05f,Glow,marker);
   marker.gameObject.SetActive(false); }
  void BuildHud(){
   Canvas rootCanvas=null;
   foreach(var c in FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))
     if(c.name=="Canvas"){ rootCanvas=c; break; }
   if(!rootCanvas) return;
   hudStrip=new GameObject("CargoHudStrip"); hudStrip.transform.SetParent(rootCanvas.transform,false);
   var rt=hudStrip.AddComponent<RectTransform>();
   rt.anchorMin=rt.anchorMax=new Vector2(.5f,1f); rt.pivot=new Vector2(.5f,1f);
   rt.anchoredPosition=new Vector2(0,-148); rt.sizeDelta=new Vector2(640,54);
   var img=hudStrip.AddComponent<Image>(); img.color=new Color(.05f,.09f,.19f,.92f);
   img.raycastTarget=false;
   hudText=Bootstrap.Txt(hudStrip.transform,"",23,new Vector2(.5f,.5f),Vector2.zero,Cream);
   hudText.rectTransform.sizeDelta=new Vector2(620,48); hudText.raycastTarget=false;
   hudText.horizontalOverflow=HorizontalWrapMode.Wrap;
   hudText.resizeTextForBestFit=true; hudText.resizeTextMinSize=13; hudText.resizeTextMaxSize=23;
   hudStrip.SetActive(false); }
  void BuildForkButtons(){
   Canvas rootCanvas=null;
   foreach(var c in FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))
     if(c.name=="Canvas"){ rootCanvas=c; break; }
   if(!rootCanvas) return;
   forkBtns=new GameObject("ForkButtons"); forkBtns.transform.SetParent(rootCanvas.transform,false);
   var rt=forkBtns.AddComponent<RectTransform>();
   rt.anchorMin=rt.anchorMax=new Vector2(1f,.5f); rt.pivot=new Vector2(1f,.5f);
   rt.anchoredPosition=new Vector2(-24,-70); rt.sizeDelta=new Vector2(104,230);
   var up=Bootstrap.Btn(forkBtns.transform,"▲",new Vector2(.5f,1f),
     new Vector2(0,-54),new Vector2(100,100),Bootstrap.BrandOrange);
   up.gameObject.name="ForkUpBtn";
   TouchControls.Bind(up,()=>forkUpTouch=true,()=>forkUpTouch=false);
   var dn=Bootstrap.Btn(forkBtns.transform,"▼",new Vector2(.5f,1f),
     new Vector2(0,-164),new Vector2(100,100),Bootstrap.BrandNavySoft);
   dn.gameObject.name="ForkDownBtn";
   TouchControls.Bind(dn,()=>forkDownTouch=true,()=>forkDownTouch=false);
   forkBtns.SetActive(false); }
  // ---------- contract flow ----------
  public bool StartContract(){
   if(Stage=="load"||Stage=="drive"||Stage=="unload") return false;
   ResetVehicles(); Stage="load"; Loaded=0; Unloaded=0; Integrity=100f;
   ContractTime=0f; Carrying=false; carryingIdx=-1; LastPay=0;
   Toast("عقد شحن جديد 🏗️ حمّل 4 طبالٍ على الشاحنة بالرافعة");
   return true; }
  void ResetVehicles(){
   if(fork){ fork.position=ForkHome; fork.rotation=Quaternion.Euler(0,90f,0); }
   if(truck){ truck.position=TruckHome; truck.rotation=Quaternion.Euler(0,90f,0); }
   if(forkRb){ forkRb.linearVelocity=Vector3.zero; forkRb.angularVelocity=Vector3.zero; }
   if(truckRb){ truckRb.linearVelocity=Vector3.zero; truckRb.angularVelocity=Vector3.zero; }
   ForkHeight=0f; ApplyForkHeight();
   for(int i=0;i<pallets.Count;i++) if(pallets[i]){
     pallets[i].SetParent(transform,false);
     pallets[i].position=PalletHome[i]; pallets[i].rotation=Quaternion.identity;
     pallets[i].gameObject.SetActive(true); } }
  bool BusyOther(){
   if(player&&player.Riding){ Toast("انزل من الموتوسيكل الأول (F) 🏍️"); return true; }
   if(TukTukMode.I&&TukTukMode.I.Driving){ Toast("انزل من التوكتوك الأول 🛺"); return true; }
   if(MicrobusMode.I&&MicrobusMode.I.Driving){ Toast("انزل من الميكروباص الأول 🚐"); return true; }
   return false; }
  public bool EnterFork(){
   if(DrivingFork||DrivingTruck||BusyOther()) return false;
   if(Stage=="idle"||Stage=="done") StartContract();
   DrivingFork=true; CamView=0; if(fork)fork.gameObject.SetActive(true);
   if(player){ player.enabled=false; if(player.cc)player.cc.enabled=false;
     player.transform.position=fork.position; }
   if(driverFork)driverFork.gameObject.SetActive(true);
   if(hudStrip)hudStrip.SetActive(true);
   if(forkBtns)forkBtns.SetActive(true);
   Toast("سوق الرافعة 🏗️ قرّب من الطبلية وهدّي ودوس R تشيلها، Q/E ارفع ونزّل الشوك، F نزول");
   if(AudioManager.I)AudioManager.I.Click(); RefreshHud(); return true; }
  public bool EnterTruck(){
   if(DrivingFork||DrivingTruck||BusyOther()) return false;
   if(Stage=="idle"||Stage=="done") StartContract();
   if(Stage=="load"&&Loaded<PalletsTotal){
     Toast($"حمّل الشاحنة الأول بالرافعة 🏗️ ({Loaded}/{PalletsTotal})"); return false; }
   DrivingTruck=true; CamView=0; if(truck)truck.gameObject.SetActive(true);
   if(player){ player.enabled=false; if(player.cc)player.cc.enabled=false;
     player.transform.position=truck.position; }
   if(driverTruck)driverTruck.gameObject.SetActive(true);
   if(hudStrip)hudStrip.SetActive(true);
   Toast("سوق الشاحنة 🚛 وصّل البضايع لمخزن المدينة، وحافظ عليها من الخبطات");
   if(AudioManager.I)AudioManager.I.Click(); RefreshHud(); return true; }
  public bool ExitVehicle(){
   if(!DrivingFork&&!DrivingTruck) return false;
   if(SpeedKmh>12f){ Toast("هدّي الأول قبل ما تنزل 🛑"); return false; }
   Transform v=DrivingFork?fork:truck;
   DrivingFork=false; DrivingTruck=false;
   if(forkRb)forkRb.linearVelocity=Vector3.zero;
   if(truckRb)truckRb.linearVelocity=Vector3.zero;
   if(driverFork)driverFork.gameObject.SetActive(false);
   if(driverTruck)driverTruck.gameObject.SetActive(false);
   if(hudStrip)hudStrip.SetActive(false);
   if(forkBtns)forkBtns.SetActive(false);
   if(marker)marker.gameObject.SetActive(false);
   if(player){ player.enabled=true; if(player.cc)player.cc.enabled=true;
     player.transform.position=v.position+v.right*2.4f+Vector3.up*0.3f;
     player.transform.rotation=v.rotation;
     if(player.Rig)player.Rig.Snap(); }
   Toast(Stage=="drive"?"نزلت من الشاحنة 🚛":"نزلت من الرافعة 🏗️");
   SaveSystem.Save(); return true; }
  // E while forklift: pick pallet / place on truck. E while truck at dock: unload.
  public bool Interact(){
   if(DrivingFork){
     if(SpeedKmh>8f){ Toast("هدّي الرافعة الأول 🏗️"); return false; }
     if(!Carrying){
       int idx=Loaded; if(idx>=PalletsTotal) return false;
       float d=Vector3.Distance(ForkPos,PalletHome[idx]);
       if(d>4.2f){ Toast($"قرّب من الطبلية رقم {idx+1} 🏗️ ({Mathf.RoundToInt(d)} م)"); return false; }
       if(ForkHeight>0.25f){ Toast("نزّل الشوك لتحت الأول (E) 🏗️"); return false; }
       Carrying=true; carryingIdx=idx;
       pallets[idx].SetParent(fork,false);
       pallets[idx].localPosition=new Vector3(0,0.15f,2.35f);
       pallets[idx].localRotation=Quaternion.identity;
       Toast("شلت الطبلية 🏗️ ارفع الشوك (Q) وروح للشاحنة");
       if(AudioManager.I)AudioManager.I.Pickup(); RefreshHud(); return true;
     } else {
       float d=Vector3.Distance(ForkPos,TruckPos);
       if(d>8.5f){ Toast($"قرّب من الشاحنة 🏗️ ({Mathf.RoundToInt(d)} م)"); return false; }
       if(ForkHeight<0.45f){ Toast("ارفع الشوك لمستوى سطح الشاحنة (Q) 🏗️"); return false; }
       int slot=Loaded;
       pallets[carryingIdx].SetParent(truck,false);
       pallets[carryingIdx].localPosition=new Vector3(slot%2==0?-0.55f:0.55f,
         1.18f,-2.15f+(slot/2)*1.75f);
       pallets[carryingIdx].localRotation=Quaternion.identity;
       Carrying=false; carryingIdx=-1; Loaded++;
       if(AudioManager.I)AudioManager.I.Cash();
       if(Loaded>=PalletsTotal){ Stage="drive";
         Toast("الشاحنة اتحمّلت كلها 🚛 انزل (F) وسوقها لمخزن المدينة"); }
       else Toast($"اتحمّلت طبلية ✓ ({Loaded}/{PalletsTotal}) هات اللي بعدها");
       RefreshHud(); return true;
     }
   }
   if(DrivingTruck) return TryUnload();
   return false; }
  public bool TryUnload(){
   if(Stage!="drive"&&Stage!="unload"){
     Toast("مفيش شحنة جاهزة للتفريغ 📦"); return false; }
   float d=Vector3.Distance(TruckPos,DockPos);
   if(d>7f){ Toast($"قرّب من مخزن المدينة 📦 ({Mathf.RoundToInt(d)} م)"); return false; }
   if(DrivingTruck&&SpeedKmh>8f){ Toast("هدّي واركن في مكان الاستلام 🛑"); return false; }
   if(Stage=="drive"){ Stage="unload"; unloadT=0f;
     Toast("بنفرّغ الشحنة في المخزن 📦"); }
   return true; }
  void StepUnload(float dt){
   if(Stage!="unload") return;
   unloadT+=dt;
   if(unloadT<0.9f) return; unloadT=0f;
   if(Unloaded<PalletsTotal){
     int i=Unloaded;
     pallets[i].SetParent(transform,false);
     pallets[i].position=new Vector3(7.4f,0f,-20.5f+i*1.9f);
     pallets[i].rotation=Quaternion.identity;
     Unloaded++;
     if(AudioManager.I)AudioManager.I.Pickup();
     RefreshHud(); return; }
   // contract complete: pay = base + integrity + time bonus
   int integrityBonus=Mathf.RoundToInt(250f*Integrity/100f);
   int timeBonus=ContractTime<420f?150:ContractTime<600f?75:0;
   LastPay=BasePay+integrityBonus+timeBonus;
   var d=SaveSystem.Data;
   EconomySystem.Earn(LastPay,"port-cargo-truck");
   d.cargoContracts++; d.cargoEarned+=LastPay; d.xp+=25; SaveSystem.Save();
   Stage="done";
   Toast($"وصلت الشحنة مخزن المدينة 🚛🎉 +{LastPay} ج.م (سلامة {Mathf.RoundToInt(Integrity)}%)");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshHud();
  }
  public void OnCargoHit(float impulse){
   if(Stage!="load"&&Stage!="drive"&&Stage!="unload") return;
   if(dmgCool>0f||impulse<2600f) return;
   dmgCool=1.2f;
   float dmg=Mathf.Clamp(impulse/900f,2f,14f);
   Integrity=Mathf.Max(25f,Integrity-dmg);
   Toast($"خبطة! سلامة البضايع {Mathf.RoundToInt(Integrity)}% ⚠️");
   RefreshHud(); }
  void ApplyForkHeight(){
   if(carriage){ if(!carriageBaseSet){ carriageBase=carriage.localPosition; carriageBaseSet=true; }
     Vector3 upLocal=carriage.parent?carriage.parent.InverseTransformDirection(Vector3.up):Vector3.up;
     carriage.localPosition=carriageBase+upLocal*(ForkHeight*1.9f/90f); }
   if(Carrying&&carryingIdx>=0&&pallets[carryingIdx])
     pallets[carryingIdx].localPosition=new Vector3(0,0.15f+ForkHeight*1.9f,2.35f); }
  public void SetForkHeight(float v){ ForkHeight=Mathf.Clamp01(v); ApplyForkHeight(); }
  // ---------- physics ----------
  public float DebugThrottle,DebugSteer; public bool DebugBrake;
  void FixedUpdate(){ StepPhysics(Time.fixedDeltaTime); }
  public void DebugStep(float dt){ StepPhysics(dt); StepAll(dt); }
  void StepPhysics(float dt){
   dmgCool=Mathf.Max(0f,dmgCool-dt);
   if(!DrivingFork&&!DrivingTruck){
     if(forkRb)forkRb.linearVelocity*=0.8f;
     if(truckRb)truckRb.linearVelocity*=0.8f; return; }
   bool isFork=DrivingFork;
   Transform v=isFork?fork:truck; Rigidbody rb=isFork?forkRb:truckRb;
   if(!v||!rb) return;
   var kb=Keyboard.current;
   float thr=DebugThrottle,steer=DebugSteer; bool brake=DebugBrake;
   if(kb!=null){
     if(kb.wKey.isPressed||kb.upArrowKey.isPressed)thr+=1f;
     if(kb.sKey.isPressed||kb.downArrowKey.isPressed)thr-=1f;
     if(kb.dKey.isPressed||kb.rightArrowKey.isPressed)steer+=1f;
     if(kb.aKey.isPressed||kb.leftArrowKey.isPressed)steer-=1f;
     brake|=kb.spaceKey.isPressed; }
   if(Mathf.Abs(TouchControls.Throttle)>Mathf.Abs(thr))thr=TouchControls.Throttle;
   if(Mathf.Abs(TouchControls.Steer)>Mathf.Abs(steer))steer=TouchControls.Steer;
   brake|=TouchControls.Brake;
   thrSm=Mathf.Lerp(thrSm,Mathf.Clamp(thr,-1f,1f),1f-Mathf.Exp(-4f*dt));
   steerSm=Mathf.Lerp(steerSm,Mathf.Clamp(steer,-1f,1f),1f-Mathf.Exp(-5f*dt));
   Vector3 fwd=v.forward; fwd.y=0f; fwd.Normalize();
   Vector3 right=v.right; right.y=0f; right.Normalize();
   Vector3 vel=rb.linearVelocity;
   float fSpeed=Vector3.Dot(vel,fwd),rSpeed=Vector3.Dot(vel,right);
   float top=isFork?6.1f:19.4f; // forklift 22 km/h, truck 70 km/h
   float power=isFork?3.4f:3.9f/(1f+Loaded*0.05f); // loaded truck heavier
   float accel=0f;
   if(thrSm>0.02f) accel=thrSm*power*Mathf.Clamp01(1f-fSpeed/top);
   else if(thrSm<-0.02f) accel=fSpeed>0.6f?thrSm*7f
     :thrSm*2.6f*Mathf.Clamp01(1f+fSpeed/3.5f);
   if(brake) accel-=Mathf.Sign(fSpeed)*Mathf.Min(Mathf.Abs(fSpeed)/dt,8f);
   vel+=fwd*accel*dt;
   vel-=right*rSpeed*Mathf.Min(1f,(isFork?9f:6.5f)*dt);
   vel-=fwd*fSpeed*0.16f*dt;
   vel.y=rb.linearVelocity.y;
   rb.linearVelocity=vel;
   if(Mathf.Abs(fSpeed)>0.2f){
     // forklift rear-steer: tight turn even slow; truck wide + slow
     float rate=isFork?steerSm*Mathf.Clamp(Mathf.Abs(fSpeed)*0.34f,0.12f,0.85f)
       :steerSm*Mathf.Clamp(Mathf.Abs(fSpeed)*0.13f,0f,0.55f);
     rb.MoveRotation(rb.rotation*Quaternion.Euler(0f,
       rate*Mathf.Sign(fSpeed)*Mathf.Rad2Deg*dt,0f)); }
   Transform vis=isFork?forkVisual:truckVisual;
   if(vis) vis.localRotation=Quaternion.Euler(
     Mathf.Clamp(-accel*0.35f,-2.5f,2.5f),0f,
     Mathf.Clamp(-steerSm*fSpeed*0.22f,-3.5f,3.5f));
   var wheels=isFork?forkWheels:truckWheels;
   foreach(var w in wheels) if(w)
     w.Rotate(Vector3.right,fSpeed*dt/0.36f*Mathf.Rad2Deg,Space.Self);
   if(player) player.transform.position=v.position;
  }
  void StepAll(float dt){
   if(Stage=="load"||Stage=="drive"||Stage=="unload") ContractTime+=dt;
   StepUnload(dt);
   if(DrivingFork){
     var kb=Keyboard.current; float dir=0f;
     if(kb!=null){ if(kb.qKey.isPressed)dir+=1f; if(kb.eKey.isPressed)dir-=1f; }
     if(forkUpTouch)dir+=1f; if(forkDownTouch)dir-=1f;
     if(dir!=0f) SetForkHeight(ForkHeight+dir*dt*0.55f);
   }
  }
  void Update(){
   visT-=Time.deltaTime;
   if(visT<=0f){ visT=0.5f;
     var cam=Camera.main;
     Vector3 cp=cam?cam.transform.position:ForkHome;
     bool nearPort=Vector3.Distance(cp,ForkHome)<90f;
     bool busy=DrivingFork||DrivingTruck||Stage=="drive"||Stage=="unload";
     if(fork)fork.gameObject.SetActive(nearPort||DrivingFork);
     if(truck)truck.gameObject.SetActive(nearPort||busy);
     for(int i=0;i<pallets.Count;i++) if(pallets[i])
       pallets[i].gameObject.SetActive(nearPort||busy||Stage=="done");
     if(bayRoot)bayRoot.SetActive(nearPort||busy);
     if(dockRoot)dockRoot.SetActive(Stage=="drive"||Stage=="unload"||Stage=="done"
       ||Vector3.Distance(cp,DockPos)<70f); }
   StepAll(Time.deltaTime);
   if(!DrivingFork&&!DrivingTruck) return;
   var kb=Keyboard.current;
   if(kb!=null){
     if(kb.fKey.wasPressedThisFrame)ExitVehicle();
     if(kb.cKey.wasPressedThisFrame)CamView=(CamView+1)%3;
     if(kb.hKey.wasPressedThisFrame&&AudioManager.I)
       AudioManager.I.TrafficHorn((DrivingFork?fork:truck).position,VehicleKind.Truck);
     // E is fork-down on the forklift, so interact is R there; truck uses E
     if(DrivingFork&&kb.rKey.wasPressedThisFrame)Interact();
     if(DrivingTruck&&kb.eKey.wasPressedThisFrame)Interact(); }
   if(TouchControls.ConsumeInteract())Interact();
   if(marker){ marker.gameObject.SetActive(Stage!="done"&&Stage!="idle");
     Vector3 tp=TargetPos;
     marker.position=new Vector3(tp.x,0.1f,tp.z);
     float s=1f+Mathf.Sin(Time.time*4f)*0.08f;
     marker.localScale=new Vector3(s,1f,s); }
   promptT-=Time.deltaTime;
   if(promptT<=0f){ promptT=7f;
     if(DrivingFork&&!Carrying&&Loaded<PalletsTotal)
       Toast($"حمّل الطبلية {Loaded+1}/{PalletsTotal} 🏗️ هدّي جنبها ودوس R تشيلها");
     else if(DrivingFork&&Carrying)
       Toast("ارفع الشوك (Q) وقرّب من الشاحنة ودوس R تحط الطبلية 🏗️");
     else if(DrivingTruck&&Stage=="drive")
       Toast($"مخزن المدينة على بعد {Mathf.RoundToInt(Vector3.Distance(TruckPos,DockPos))} م 🚛"); }
   RefreshHud(); }
  void RefreshHud(){
   if(!hudText) return;
   string stage=Stage=="load"?(Carrying?"حط الطبلية على الشاحنة"
       :$"حمّل طبلية {Loaded+1}/{PalletsTotal}")
     :Stage=="drive"?"وصّل لمخزن المدينة"
     :Stage=="unload"?$"بنفرّغ {Unloaded}/{PalletsTotal}"
     :Stage=="done"?$"خلص العقد +{LastPay} ج.م":"عقد شحن الميناء";
   float dist=Vector3.Distance(DrivingTruck?TruckPos:ForkPos,TargetPos);
   hudText.text=UI.ArabicShaper.Shape(
     $"🏗️ {stage} • {Mathf.RoundToInt(dist)} م • سلامة {Mathf.RoundToInt(Integrity)}%  |  {Mathf.RoundToInt(SpeedKmh)} كم/س  |  شوك {Mathf.RoundToInt(ForkHeight*100)}%"); }
  void LateUpdate(){
   if(!DrivingFork&&!DrivingTruck) return;
   var cam=Camera.main; if(!cam) return;
   Transform v=DrivingFork?fork:truck;
   Vector3 bp=v.position,fwd=v.forward,right=v.right;
   float back=DrivingFork?8.5f:13f, up=DrivingFork?4.2f:5.6f;
   Vector3 eye,look;
   switch(CamView){
    case 1: eye=bp+fwd*(DrivingFork?0.4f:2.6f)+Vector3.up*(DrivingFork?2.1f:2.6f);
      look=bp+fwd*16f+Vector3.up*1.1f; break;
    case 2: eye=bp+Vector3.up*(DrivingFork?30f:44f)-fwd*6f;
      look=bp+fwd*4f; break;
    default: eye=bp-fwd*back+Vector3.up*up+right*1f;
      look=bp+fwd*7f+Vector3.up*1.2f; break; }
   cam.transform.position=Vector3.Distance(cam.transform.position,eye)>45f||CamView==1
     ?eye:Vector3.Lerp(cam.transform.position,eye,0.13f);
   cam.transform.rotation=Quaternion.LookRotation(look-cam.transform.position);
   cam.fieldOfView=CamView==1?66f:58f; }
  static void Toast(string m){ if(UI.Toast.I) UI.Toast.I.Show(m); }
 }
 public class CargoHitRelay : MonoBehaviour {
  public PortCargoMode owner;
  void OnCollisionEnter(Collision c){
   if(owner) owner.OnCargoHit(c.impulse.magnitude); } }
}
