using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using UnityEngine.EventSystems; using UnityEngine.InputSystem;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player;
using OjolEgypt.City; using OjolEgypt.UI;
namespace OjolEgypt.Systems {
 // Phase 262 HUGE LEAP 68: PILOT A SMALL PLANE YOURSELF.
 // A little high-wing tour plane («وصّلها إير») waits on the airport
 // apron. Buy the aerial-tour ticket at its stand, line up on runway
 // 09, throttle up, rotate, and fly the ring tour yourself: climb out
 // over the airport, south along the Nile/corniche, across the city,
 // out over the desert to the pyramids, then come back and land on
 // the runway. Every ring pays, a full tour + a stopped landing pays
 // the big bonus. Arcade flight model (throttle / pitch / bank with
 // stall sink and a soft ceiling), chase + cockpit cameras, touch
 // buttons + keyboard, altitude/speed/heading HUD, and forgiving
 // crashes: a hard arrival bounces you back into the air with a small
 // repair fee instead of ending the game.
 [DefaultExecutionOrder(938)]
 public class PilotMode : MonoBehaviour {
  public static PilotMode I;
  public PlayerController player;
  public const int TicketPrice=120, RingPay=50, LandingBonus=300, RepairFee=25;
  public static readonly Vector3 Stand=new Vector3(168f,1.55f,524f);
  public static readonly Vector3 LineUp=new Vector3(72f,1.55f,592f);
  public const float GroundY=1.55f, RingRadius=14f;
  // tour rings: airport climb -> Nile -> city -> desert -> pyramids
  public static readonly Vector3[] Rings={
   new Vector3(430f,72f,470f),   // climb-out turn south
   new Vector3(252f,86f,302f),   // Nile / corniche east
   new Vector3(36f,96f,186f),    // over the city + river bend
   new Vector3(-186f,102f,36f),  // west city
   new Vector3(-384f,112f,-92f), // desert approach
   new Vector3(-492f,124f,-156f) // pyramids plateau
  };
  public static readonly string[] RingNames={
   "الإقلاع","النيل والكورنيش","فوق المدينة","غرب المدينة","طريق الصحراء","الأهرامات"};
  public bool Flying{get;private set;}
  public bool Airborne{get;private set;}
  public int RingsDone{get;private set;}
  public int Pieces{get;private set;}
  public int CamView{get;private set;}
  public float SpeedKmh=>speed*3.6f;
  public float Altitude=>plane?Mathf.Max(0f,plane.position.y-GroundY):0f;
  public float Throttle01=>throttle;
  public float HeadingDeg=>heading;
  public float PitchDeg=>pitch;
  public float BankDeg=>bank;
  public Vector3 PlanePos=>plane?plane.position:Stand;
  public Vector3 NextRingPos=>RingsDone<Rings.Length?Rings[RingsDone]
    :new Vector3(234f,26f,592f); // back to the runway
  public string State{get;private set;}="parked";
  Transform plane, visual, prop, pilotSeat;
  readonly List<Transform> ringRoots=new List<Transform>();
  float speed, throttle, heading=180f, pitch, bank, tourT, promptT;
  bool tourPaid, wasAirborne, feeCharged, airLatch;
  GameObject hudStrip, touchRoot, standRoot, mountBtn; Text hudText; float visT;
  bool btnPitchUp,btnPitchDn,btnBankL,btnBankR,btnThrUp,btnThrDn;
  ChunkCuller culler; Transform cullerPrev;
  static readonly Color Navy=new Color(.07f,.13f,.28f),
   Orange=new Color(.96f,.45f,.08f), Cream=new Color(.96f,.92f,.82f),
   White=new Color(.97f,.96f,.93f), Teal=new Color(.04f,.48f,.52f),
   Gold=new Color(.92f,.68f,.16f), Dark=new Color(.16f,.17f,.20f),
   GlassD=new Color(.14f,.28f,.42f,.72f), Red=new Color(.78f,.16f,.14f),
   Green=new Color(.22f,.72f,.34f), ConcreteD=new Color(.55f,.55f,.53f),
   Glow=new Color(1f,.85f,.50f);
  readonly Dictionary<Color,Material> mats=new Dictionary<Color,Material>();
  Material Mat(Color c){ if(!mats.TryGetValue(c,out var m)){
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    m.color=c; if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",0.32f);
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
  GameObject Box(string n,Vector3 p,Vector3 s,Color c,Transform parent)=>
   Prim(n,PrimitiveType.Cube,p,s,c,parent);
  GameObject Cyl(string n,Vector3 p,float d,float h,Color c,Transform parent)=>
   Prim(n,PrimitiveType.Cylinder,p,new Vector3(d,h*0.5f,d),c,parent);
  GameObject Sph(string n,Vector3 p,Vector3 s,Color c,Transform parent)=>
   Prim(n,PrimitiveType.Sphere,p,s,c,parent);
  GameObject Beam(string n,Vector3 a,Vector3 b,float d,Color c,Transform parent){
   var go=Prim(n,PrimitiveType.Cylinder,(a+b)*0.5f,
     new Vector3(d,Vector3.Distance(a,b)*0.5f,d),c,parent);
   go.transform.localRotation=Quaternion.FromToRotation(Vector3.up,(b-a).normalized);
   return go; }
  void Awake(){ I=this; }
  void Start(){ BuildStand(); BuildPlane(); BuildRings(); BuildHud();
   var go=new GameObject("PilotInteract"); go.transform.SetParent(transform,false);
   go.transform.position=Stand+new Vector3(-4.6f,-1.55f,0f);
   var ip=go.AddComponent<InteractPoint>(); ip.player=player;
   ip.prompt=$"طيّر الطيارة الصغيرة بنفسك ✈️ جولة جوية ({TicketPrice} ج.م)";
   ip.onUse=()=>TryEnter();
   SetVisible(player&&Vector3.Distance(player.transform.position,Stand)<180f); }
  // ---------- stand on the apron (asphalt, never sidewalk) ----------
  void BuildStand(){
   var root=new GameObject("PilotStand"); root.transform.SetParent(transform,false);
   standRoot=root;
   var t=root.transform;
   foreach(float lx in new[]{160.5f,175.5f})
     Box("PilotBayLine",new Vector3(lx,0.12f,524f),new Vector3(0.28f,0.03f,17f),Gold,t);
   foreach(float lz in new[]{515.5f,532.5f})
     Box("PilotBayLine",new Vector3(168f,0.12f,lz),new Vector3(15f,0.03f,0.28f),Gold,t);
   Cyl("PilotSignPost",new Vector3(168f,1.6f,513.5f),0.18f,3.2f,ConcreteD,t);
   Box("PilotSign",new Vector3(168f,3.6f,513.5f),new Vector3(8.6f,1.7f,0.3f),Orange,t);
   CityGenerator.SignText(t,"جولة جوية",new Vector3(168f,3.6f,513.1f),0f,0.62f,8.2f);
   CityGenerator.SignText(t,"جولة جوية",new Vector3(168f,3.6f,513.9f),180f,0.62f,8.2f);
   Box("PilotSignTrim",new Vector3(168f,4.55f,513.5f),new Vector3(8.8f,0.3f,0.36f),Navy,t);
   Sph("PilotLamp",new Vector3(168f,5.05f,513.5f),Vector3.one*0.5f,Glow,t);
   // chocks + fuel drum + ladder by the plane
   foreach(float dx in new[]{-1.1f,1.1f})
     Box("WheelChock",new Vector3(168f+dx,0.32f,520.6f),new Vector3(0.7f,0.55f,0.9f),Gold,t);
   Cyl("FuelDrum",new Vector3(176.5f,0.75f,518f),0.95f,1.5f,Teal,t);
   Cyl("FuelDrumBand",new Vector3(176.5f,1.15f,518f),1f,0.22f,Orange,t);
   StaticCombiner.Combine(t,"PilotStandMerged",x=>x.name=="SignText");
  }
  // ---------- the little tour plane (nose = +z local) ----------
  void BuildPlane(){
   var root=new GameObject("PilotPlane"); root.transform.SetParent(transform,false);
   root.transform.position=Stand; root.transform.rotation=Quaternion.Euler(0,180f,0);
   plane=root.transform;
   var vis=new GameObject("PilotVisual"); vis.transform.SetParent(plane,false);
   visual=vis.transform; var t=visual;
   // fuselage: tapered body, engine cowl, spinner
   var fus=Cyl("Fuselage",new Vector3(0,0.15f,-0.6f),1.55f,7.6f,White,t);
   fus.transform.localRotation=Quaternion.Euler(90f,0,0);
   fus.transform.localScale=new Vector3(1.55f,3.8f,1.55f);
   Sph("Cowl",new Vector3(0,0.12f,3.15f),new Vector3(1.5f,1.42f,1.7f),Orange,t);
   Sph("TailTaper",new Vector3(0,0.32f,-4.35f),new Vector3(0.95f,0.95f,1.9f),White,t);
   foreach(float dx in new[]{-0.79f,0.79f}){ // cheatline + door outline
     Box("Cheatline",new Vector3(dx,-0.18f,-0.5f),new Vector3(0.05f,0.34f,6.6f),Teal,t);
     Box("CabinDoor",new Vector3(dx,0.28f,0.75f),new Vector3(0.05f,1.25f,1.05f),GlassD,t); }
   // glass cabin under the high wing
   Box("CabinGlass",new Vector3(0,0.78f,0.85f),new Vector3(1.42f,0.95f,2.5f),GlassD,t);
   Box("CabinRoof",new Vector3(0,1.32f,0.8f),new Vector3(1.5f,0.18f,2.6f),White,t);
   var shield=Box("Windshield",new Vector3(0,0.72f,2.12f),new Vector3(1.34f,0.95f,0.12f),GlassD,t);
   shield.transform.localRotation=Quaternion.Euler(-24f,0,0);
   // high wing + struts + tips
   var wing=Box("Wing",new Vector3(0,1.48f,0.85f),new Vector3(11.4f,0.2f,1.85f),White,t);
   foreach(float s in new[]{-1f,1f}){
     Box("WingTip",new Vector3(s*5.55f,1.48f,0.85f),new Vector3(0.55f,0.24f,1.8f),Orange,t);
     Beam("WingStrut",new Vector3(s*0.72f,-0.45f,1.15f),
       new Vector3(s*2.9f,1.38f,0.95f),0.09f,ConcreteD,t);
     Sph("NavLight",new Vector3(s*5.85f,1.48f,0.85f),Vector3.one*0.3f,
       s<0?Red:Green,t); }
   // tail: fin with logo disc + stabilizers
   var fin=Box("TailFin",new Vector3(0,1.25f,-4.75f),new Vector3(0.16f,2.1f,1.7f),Teal,t);
   fin.transform.localRotation=Quaternion.Euler(-14f,0,0);
   foreach(float dx in new[]{-0.13f,0.13f}){
     var disc=Cyl("TailLogo",new Vector3(dx,1.55f,-4.85f),0.95f,0.08f,Gold,t);
     disc.transform.localRotation=Quaternion.Euler(0,0,90f); }
   Box("Stabilizer",new Vector3(0,0.55f,-4.85f),new Vector3(3.9f,0.15f,1.25f),White,t);
   foreach(float s in new[]{-1f,1f})
     Box("StabTip",new Vector3(s*1.85f,0.55f,-4.85f),new Vector3(0.4f,0.18f,1.2f),Orange,t);
   // fixed tricycle gear with spats
   foreach(float s in new[]{-1f,1f}){
     Beam("MainLeg",new Vector3(s*0.62f,-0.55f,0.55f),
       new Vector3(s*1.05f,-1.28f,0.55f),0.13f,ConcreteD,t);
     var w=Cyl("MainWheel",new Vector3(s*1.08f,-1.38f,0.55f),0.72f,0.34f,Dark,t);
     w.transform.localRotation=Quaternion.Euler(0,0,90f);
     Sph("WheelSpat",new Vector3(s*1.08f,-1.18f,0.55f),new Vector3(0.42f,0.62f,1.15f),Orange,t); }
   Beam("NoseLeg",new Vector3(0,-0.55f,2.75f),new Vector3(0,-1.3f,2.85f),0.11f,ConcreteD,t);
   var nw=Cyl("NoseWheel",new Vector3(0,-1.42f,2.88f),0.56f,0.28f,Dark,t);
   nw.transform.localRotation=Quaternion.Euler(0,0,90f);
   // propeller (spins with throttle) + spinner
   var pg=new GameObject("Propeller"); pg.transform.SetParent(t,false);
   pg.transform.localPosition=new Vector3(0,0.12f,4.02f); prop=pg.transform;
   foreach(float a in new[]{0f,90f}){
     var blade=Box("PropBlade",Vector3.zero,new Vector3(0.24f,2.9f,0.07f),Dark,prop);
     blade.transform.localRotation=Quaternion.Euler(0,0,a);
     foreach(float s in new[]{-1f,1f}){
       var tip=Box("PropTip",new Vector3(0,s*1.32f,0),new Vector3(0.26f,0.34f,0.08f),Gold,prop);
       tip.transform.localRotation=Quaternion.Euler(0,0,a);
       tip.transform.localPosition=Quaternion.Euler(0,0,a)*new Vector3(0,s*1.32f,0); } }
   Sph("Spinner",new Vector3(0,0.12f,4.12f),new Vector3(0.52f,0.52f,0.72f),Orange,t);
   Sph("Beacon",new Vector3(0,2.05f,-4.6f),Vector3.one*0.3f,Red,t);
   // pilot: seated ready-model hero in the cabin (hidden until flying)
   var seat=new GameObject("PilotSeat"); seat.transform.SetParent(plane,false);
   seat.transform.localPosition=new Vector3(-0.34f,-0.28f,0.95f);
   seat.transform.localScale=Vector3.one*0.86f; pilotSeat=seat.transform;
   var prefab=Resources.Load<GameObject>("Models/HeroRiderSeated");
   if(prefab){ var go=Object.Instantiate(prefab,seat.transform);
     go.name="PilotModel"; go.transform.localPosition=new Vector3(0,-0.55f,0.1f);
     foreach(var c in go.GetComponentsInChildren<Collider>()) Destroy(c); }
   pilotSeat.gameObject.SetActive(false);
   StaticCombiner.Combine(visual,"PilotMerged",
     x=>x.name.Contains("Prop")||x.name=="Spinner"||x.name=="Beacon");
  }
  // ---------- tour rings ----------
  void BuildRings(){
   for(int i=0;i<Rings.Length;i++){
     var root=new GameObject("TourRing"+i); root.transform.SetParent(transform,false);
     root.transform.position=Rings[i];
     // face the incoming leg so you fly through the hoop
     Vector3 from=i==0?LineUp:Rings[i-1];
     Vector3 dir=(Rings[i]-from); dir.y=0f;
     if(dir.sqrMagnitude>1f) root.transform.rotation=
       Quaternion.LookRotation(dir.normalized);
     var t=root.transform;
     int seg=20;
     for(int s=0;s<seg;s++){
       float a0=s/(float)seg*Mathf.PI*2f, a1=(s+1)/(float)seg*Mathf.PI*2f;
       Beam("RingSeg",new Vector3(Mathf.Cos(a0)*RingRadius,Mathf.Sin(a0)*RingRadius,0),
         new Vector3(Mathf.Cos(a1)*RingRadius,Mathf.Sin(a1)*RingRadius,0),
         0.85f,s%2==0?Gold:Orange,t); }
     Sph("RingTopLight",new Vector3(0,RingRadius+0.8f,0),Vector3.one*1.1f,Glow,t);
     // guide beam down to the ground so the ring reads from far away
     var beam=Cyl("RingBeam",new Vector3(0,-Rings[i].y*0.5f,0),1.1f,Rings[i].y,
       new Color(1f,.8f,.25f,.20f),t);
     ringRoots.Add(t); root.SetActive(false); }
  }
  void RefreshRings(){
   for(int i=0;i<ringRoots.Count;i++){
     bool show=Flying&&i>=RingsDone;
     ringRoots[i].gameObject.SetActive(show);
     if(show){ float s=i==RingsDone?1f+Mathf.Sin(Time.time*3.2f)*0.045f:0.82f;
       ringRoots[i].localScale=Vector3.one*s; } } }
  // ---------- HUD + touch buttons (own clusters, no overlap) ----------
  void BuildHud(){
   Canvas rootCanvas=null;
   foreach(var c in FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))
     if(c.name=="Canvas"){ rootCanvas=c; break; }
   if(!rootCanvas) return;
   hudStrip=new GameObject("PilotHudStrip"); hudStrip.transform.SetParent(rootCanvas.transform,false);
   var rt=hudStrip.AddComponent<RectTransform>();
   rt.anchorMin=rt.anchorMax=new Vector2(.5f,1f); rt.pivot=new Vector2(.5f,1f);
   rt.anchoredPosition=new Vector2(0,-158); rt.sizeDelta=new Vector2(720,58);
   var img=hudStrip.AddComponent<Image>(); img.sprite=Bootstrap.RoundedSprite;
   img.type=Image.Type.Sliced; img.color=new Color(.05f,.09f,.19f,.93f);
   img.raycastTarget=false;
   hudText=Bootstrap.Txt(hudStrip.transform,"",23,new Vector2(.5f,.5f),Vector2.zero,Cream);
   hudText.rectTransform.sizeDelta=new Vector2(700,52); hudText.raycastTarget=false;
   hudText.horizontalOverflow=HorizontalWrapMode.Wrap;
   hudText.resizeTextForBestFit=true; hudText.resizeTextMinSize=13; hudText.resizeTextMaxSize=23;
   hudStrip.SetActive(false);
   // touch clusters: bank bottom-left, pitch+throttle bottom-right,
   // exit centred above the strip. Existing touch UI is suppressed
   // while flying so nothing stacks underneath.
   touchRoot=new GameObject("PilotTouch"); touchRoot.transform.SetParent(rootCanvas.transform,false);
   var trt=touchRoot.AddComponent<RectTransform>();
   trt.anchorMin=Vector2.zero; trt.anchorMax=Vector2.one;
   trt.offsetMin=trt.offsetMax=Vector2.zero;
   TouchBtn("◀",new Vector2(0,0),new Vector2(66,66),v=>btnBankL=v);
   TouchBtn("▶",new Vector2(0,0),new Vector2(166,66),v=>btnBankR=v);
   TouchBtn("▲",new Vector2(1,0),new Vector2(-166,166),v=>btnPitchUp=v);
   TouchBtn("▼",new Vector2(1,0),new Vector2(-166,66),v=>btnPitchDn=v);
   TouchBtn("＋",new Vector2(1,0),new Vector2(-66,166),v=>btnThrUp=v);
   TouchBtn("－",new Vector2(1,0),new Vector2(-66,66),v=>btnThrDn=v);
   var exitBtn=TouchBtn(Loc.English?"Exit":"خروج",new Vector2(.5f,0),
     new Vector2(0,66),null);
   exitBtn.onClick.AddListener(()=>Exit());
   touchRoot.SetActive(false);
   foreach(var tr in rootCanvas.GetComponentsInChildren<Transform>(true))
     if(tr.name=="MountBtn")mountBtn=tr.gameObject;
  }
  Button TouchBtn(string label,Vector2 anchor,Vector2 pos,System.Action<bool> held){
   var go=new GameObject("PilotBtn"+label); go.transform.SetParent(touchRoot.transform,false);
   var rt=go.AddComponent<RectTransform>();
   rt.anchorMin=rt.anchorMax=anchor; rt.pivot=new Vector2(.5f,.5f);
   rt.anchoredPosition=pos; rt.sizeDelta=label.Length>1?new Vector2(118,46):new Vector2(88,88);
   var img=go.AddComponent<Image>(); img.sprite=Bootstrap.RoundedSprite;
   img.type=Image.Type.Sliced; img.color=new Color(.07f,.13f,.28f,.88f);
   var btn=go.AddComponent<Button>();
   var txt=Bootstrap.Txt(go.transform,Loc.English?label:ArabicShaper.Shape(label),
     label.Length>1?22:34,new Vector2(.5f,.5f),Vector2.zero,Cream);
   txt.raycastTarget=false;
   if(held!=null){ var trig=go.AddComponent<EventTrigger>();
     var dn=new EventTrigger.Entry{eventID=EventTriggerType.PointerDown};
     dn.callback.AddListener(_=>held(true)); trig.triggers.Add(dn);
     var up=new EventTrigger.Entry{eventID=EventTriggerType.PointerUp};
     up.callback.AddListener(_=>held(false)); trig.triggers.Add(up);
     var ex=new EventTrigger.Entry{eventID=EventTriggerType.PointerExit};
     ex.callback.AddListener(_=>held(false)); trig.triggers.Add(ex); }
   return btn; }
  static void Toast(string m){ if(UI.Toast.I) UI.Toast.I.Show(m); }
  public void SetVisible(bool on){
   if(plane)plane.gameObject.SetActive(on||Flying);
   if(standRoot)standRoot.SetActive(on); }
  // ---------- enter / exit ----------
  public bool TryEnter(){
   if(Flying) return false;
   if(player&&player.Riding){ Toast("انزل من الموتوسيكل الأول (F) 🏍️"); return false; }
   if(!EconomySystem.Spend(TicketPrice)){
     Toast($"معكش {TicketPrice} ج.م تذكرة الجولة الجوية 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   Flying=true; Airborne=false; wasAirborne=false; airLatch=false; tourPaid=false; feeCharged=false;
   RingsDone=0; speed=0f; throttle=0f; pitch=0f; bank=0f; heading=90f; tourT=0f;
   CamView=0; State="lined-up";
   plane.position=LineUp; plane.rotation=Quaternion.Euler(0,heading,0);
   if(player){ player.enabled=false; if(player.cc)player.cc.enabled=false;
     player.transform.position=plane.position; }
   if(pilotSeat)pilotSeat.gameObject.SetActive(true);
   // aerial view needs the city streamed around the PLANE, not the bike
   culler=FindFirstObjectByType<ChunkCuller>();
   if(culler){ cullerPrev=culler.player; culler.player=plane; }
   TouchControls.SetModalSuppressed240(true);
   SetVisible(true);
   if(mountBtn)mountBtn.SetActive(false); // no bike mount button in the cockpit
   if(hudStrip)hudStrip.SetActive(true);
   if(touchRoot)touchRoot.SetActive(true);
   RefreshRings(); RefreshHud();
   Toast("على المدرج ✈️ Shift أو ＋ للسرعة، W للطلوع بعد ٩٠ كم/س، A/D للميل");
   if(AudioManager.I)AudioManager.I.Click(); return true; }
  public bool Exit(){
   if(!Flying) return false;
   if(Airborne||speed>8f){ Toast("اهبط وهدّي الأول قبل ما تنزل 🛬"); return false; }
   Flying=false; State="parked"; throttle=0f;
   if(pilotSeat)pilotSeat.gameObject.SetActive(false);
   if(hudStrip)hudStrip.SetActive(false);
   if(touchRoot)touchRoot.SetActive(false);
   TouchControls.SetModalSuppressed240(false);
   if(mountBtn)mountBtn.SetActive(true);
   if(culler&&cullerPrev)culler.player=cullerPrev;
   RefreshRings();
   if(player){ player.enabled=true; if(player.cc)player.cc.enabled=true;
     player.transform.position=new Vector3(163.5f,0.9f,524f);
     player.transform.rotation=Quaternion.Euler(0,90f,0);
     if(player.Rig)player.Rig.Snap(); }
   // ground crew tows the plane back to its apron stand
   plane.position=Stand; plane.rotation=Quaternion.Euler(0,180f,0);
   heading=180f; pitch=0f; bank=0f; speed=0f;
   Toast("نزلت من الطيارة ✈️ الموتوسيكل مستنيك بره المطار");
   SaveSystem.Save(); return true; }
  // ---------- flight model ----------
  public float DebugPitch, DebugBank, DebugThrottleIn; public bool DebugActive;
  public void DebugStep(float dt){ Step(dt); }
  public void DebugTeleport(Vector3 pos,float headingDeg,float speedMs,float throttle01){
   if(!plane)return; plane.position=pos; heading=headingDeg; speed=speedMs;
   throttle=Mathf.Clamp01(throttle01); pitch=0f; bank=0f;
   Airborne=pos.y>GroundY+2f; wasAirborne=Airborne; airLatch=Airborne;
   plane.rotation=Quaternion.Euler(0,heading,0);
   if(player)player.transform.position=pos; }
  bool OnRunway(Vector3 p)=>p.x>34f&&p.x<434f&&p.z>576f&&p.z<608f;
  void Step(float dt){
   if(!Flying||!plane) return;
   tourT+=dt;
   float pitchIn=0f,bankIn=0f,thrIn=0f; bool brake=false;
   var kb=Keyboard.current;
   if(kb!=null){
     if(kb.wKey.isPressed||kb.upArrowKey.isPressed)pitchIn+=1f;
     if(kb.sKey.isPressed||kb.downArrowKey.isPressed)pitchIn-=1f;
     if(kb.dKey.isPressed||kb.rightArrowKey.isPressed)bankIn+=1f;
     if(kb.aKey.isPressed||kb.leftArrowKey.isPressed)bankIn-=1f;
     if(kb.leftShiftKey.isPressed||kb.rightShiftKey.isPressed)thrIn+=1f;
     if(kb.leftCtrlKey.isPressed||kb.rightCtrlKey.isPressed)thrIn-=1f;
     brake=kb.spaceKey.isPressed; }
   if(btnPitchUp)pitchIn+=1f; if(btnPitchDn)pitchIn-=1f;
   if(btnBankR)bankIn+=1f; if(btnBankL)bankIn-=1f;
   if(btnThrUp)thrIn+=1f; if(btnThrDn)thrIn-=1f;
   if(DebugActive){ pitchIn=DebugPitch; bankIn=DebugBank; thrIn=DebugThrottleIn; }
   pitchIn=Mathf.Clamp(pitchIn,-1f,1f); bankIn=Mathf.Clamp(bankIn,-1f,1f);
   throttle=Mathf.Clamp01(throttle+thrIn*0.55f*dt);
   // speed: engine pulls toward throttle speed, pitch trades speed
   float target=throttle*44f;
   speed+=(target-speed)*0.22f*dt*3f;
   speed-=Mathf.Sin(pitch*Mathf.Deg2Rad)*10f*dt;
   if(brake&&!Airborne) speed=Mathf.Max(0f,speed-16f*dt);
   if(!Airborne&&throttle<0.05f) speed=Mathf.Max(0f,speed-6f*dt);
   speed=Mathf.Clamp(speed,0f,52f);
   // pitch: rotate only with flying speed on the ground
   float pitchTarget=pitchIn*17f;
   if(!Airborne&&speed<24f) pitchTarget=Mathf.Min(pitchTarget,0f);
   if(Airborne&&speed<19f) pitchTarget=Mathf.Min(pitchTarget,-7f); // stall nose-drop
   pitch=Mathf.Lerp(pitch,pitchTarget,1f-Mathf.Exp(-2.2f*dt));
   // bank + coordinated turn (faster = wider turn)
   float bankTarget=Airborne?bankIn*38f:bankIn*4f;
   bank=Mathf.Lerp(bank,bankTarget,1f-Mathf.Exp(-2.6f*dt));
   if(Airborne&&speed>8f){
     float turn=Mathf.Tan(bank*Mathf.Deg2Rad)*9.8f/Mathf.Max(speed,14f);
     heading+=turn*Mathf.Rad2Deg*dt; }
   else if(!Airborne&&speed>1f) heading+=bankIn*14f*dt; // ground steering
   heading=Mathf.Repeat(heading,360f);
   float rad=heading*Mathf.Deg2Rad;
   Vector3 fwd=new Vector3(Mathf.Sin(rad),0,Mathf.Cos(rad));
   float vs=Mathf.Sin(pitch*Mathf.Deg2Rad)*speed;
   if(Airborne&&speed<19f) vs-=(19f-speed)*0.55f; // stall sink
   Vector3 pos=plane.position;
   pos+=fwd*Mathf.Cos(pitch*Mathf.Deg2Rad)*speed*dt;
   pos.y+=vs*dt;
   // soft ceiling + soft world bounds (turn back, never a wall)
   if(pos.y>185f){ pos.y=185f; if(pitch>0f)pitch*=0.6f; }
   pos.x=Mathf.Clamp(pos.x,-720f,680f); pos.z=Mathf.Clamp(pos.z,-480f,780f);
   bool nowAir=pos.y>GroundY+1.2f;
   if(nowAir)airLatch=true;
   if(nowAir&&!wasAirborne&&speed>22f){
     State="airborne"; Toast("إقلاع ناجح ✈️ عدّي من الحلقة الدهبية الجاية");
     if(AudioManager.I)AudioManager.I.Pickup(); }
   if(pos.y<=GroundY){
     pos.y=GroundY;
     if(airLatch&&Touchdown(pos,vs)){ pos=plane.position; nowAir=true; }
     else { airLatch=false; pitch=Mathf.Max(pitch,0f)*0.4f; bank*=0.5f; nowAir=false; } }
   Airborne=nowAir; wasAirborne=nowAir;
   if(!Airborne) State=speed>3f?(OnRunway(pos)?"rollout":"ground"):"stopped";
   else State="airborne";
   plane.position=pos;
   plane.rotation=Quaternion.Euler(-pitch,heading,-bank);
   if(prop)prop.Rotate(0,0,(120f+throttle*2400f)*dt,Space.Self);
   if(player)player.transform.position=pos;
   // rings
   if(RingsDone<Rings.Length&&Airborne&&
      Vector3.Distance(pos,Rings[RingsDone])<RingRadius+3f){
     RingsDone++; EconomySystem.Earn(RingPay,"flight-ring");
     var d=SaveSystem.Data; d.flightRings++; d.flightEarned+=RingPay; SaveSystem.Save();
     Toast(RingsDone<Rings.Length
       ?$"حلقة {RingNames[RingsDone-1]} ✈️ +{RingPay} ج.م — الجاية: {RingNames[RingsDone]}"
       :$"آخر حلقة: الأهرامات ✈️ +{RingPay} ج.م — ارجع اهبط على المدرج");
     if(AudioManager.I)AudioManager.I.Cash(); }
   // full tour + stopped on the runway = landing bonus
   if(!tourPaid&&RingsDone>=Rings.Length&&!Airborne&&speed<6f&&OnRunway(pos)){
     tourPaid=true; EconomySystem.Earn(LandingBonus,"flight-tour");
     var d=SaveSystem.Data; d.flights++; d.flightEarned+=LandingBonus;
     if(d.bestTourSec<=0||tourT<d.bestTourSec)d.bestTourSec=Mathf.RoundToInt(tourT);
     SaveSystem.Save();
     Toast($"هبوط وهبوطك وقف على المدرج 🛬 جولة كاملة +{LandingBonus} ج.م — دوس F للنزول");
     if(AudioManager.I)AudioManager.I.Cash(); }
   RefreshRings(); RefreshHud();
  }
  bool Touchdown(Vector3 pos,float vs){ // true = bounced back up
   bool runway=OnRunway(pos);
   bool hard=vs<-10f||speed>52f||Mathf.Abs(bank)>26f;
   if(hard||!runway&&vs<-7f){
     // forgiving crash: bounce back into the air, small repair fee
     plane.position=new Vector3(pos.x,26f,pos.z);
     speed=Mathf.Max(speed*0.72f,26f); pitch=6f; bank*=0.3f;
     wasAirborne=true; Airborne=true;
     if(!feeCharged){ feeCharged=true;
       EconomySystem.Spend(RepairFee);
       Toast($"هبوط عنيف 😅 البرج رجّعك للجو — تصليح {RepairFee} ج.م، اهدى وجرّب تاني"); }
     else Toast("هبوط عنيف تاني 😅 اهدى، انزل بسرعة أقل وجناحات مستوية");
     if(AudioManager.I)AudioManager.I.Decline();
     return true; }
   Toast(runway?"لمست المدرج 🛬 هدّي بالمسافة أو － لحد ما تقف"
               :"نزلت بره المدرج 🌾 اقلع تاني وارجع للمدرج");
   if(AudioManager.I)AudioManager.I.Pickup();
   return false;
  }
  void RefreshHud(){
   if(!hudText||!plane) return;
   float dist=Vector3.Distance(plane.position,NextRingPos);
   string goal=RingsDone<Rings.Length
     ?$"حلقة {RingsDone+1}/{Rings.Length} {RingNames[RingsDone]} • {Mathf.RoundToInt(dist)} م"
     :$"ارجع للمدرج • {Mathf.RoundToInt(dist)} م";
   string txt=Loc.English
     ?$"✈ {goal} | Alt {Mathf.RoundToInt(Altitude)} m | {Mathf.RoundToInt(SpeedKmh)} km/h | Thr {Mathf.RoundToInt(throttle*100f)}% | Hdg {Mathf.RoundToInt(heading)}°"
     :$"✈ {goal} | ارتفاع {Mathf.RoundToInt(Altitude)} م | {Mathf.RoundToInt(SpeedKmh)} كم/س | سرعة المحرك {Mathf.RoundToInt(throttle*100f)}%";
   hudText.text=Loc.English?txt:ArabicShaper.Shape(txt);
  }
  void Update(){
   if(plane&&!Flying&&prop)prop.Rotate(0,0,14f*Time.deltaTime,Space.Self);
   if(!Flying){ visT-=Time.deltaTime; // LOD: plane+stand sleep far away
     if(visT<=0f){ visT=0.4f;
       SetVisible(player&&Vector3.Distance(player.transform.position,Stand)<180f); }
     return; }
   Step(Time.deltaTime);
   var kb=Keyboard.current;
   if(kb!=null){
     if(kb.fKey.wasPressedThisFrame)Exit();
     if(kb.cKey.wasPressedThisFrame)CamView=(CamView+1)%2; }
   promptT-=Time.deltaTime;
   if(promptT<=0f){ promptT=7f;
     if(!Airborne&&speed<3f&&throttle<0.1f&&RingsDone==0)
       Toast("زوّد السرعة بـShift أو ＋ لحد ٩٠ كم/س وبعدين W للطلوع ✈️");
     else if(Airborne&&speed<72f/3.6f)
       Toast("السرعة قليلة ⚠️ نزّل المناخير سنة وزوّد المحرك"); }
  }
  void LateUpdate(){
   if(!Flying||!plane) return;
   var cam=Camera.main; if(!cam) return;
   float rad=heading*Mathf.Deg2Rad;
   Vector3 fwd=new Vector3(Mathf.Sin(rad),0,Mathf.Cos(rad));
   Vector3 bp=plane.position; Vector3 eye,look;
   if(CamView==1){ // cockpit over the cowl
     eye=bp+fwd*1.15f+Vector3.up*1.05f;
     look=bp+fwd*40f+Vector3.up*(1f+Mathf.Tan(pitch*Mathf.Deg2Rad)*40f);
     cam.transform.position=eye;
   } else { // chase, higher + further as speed builds
     float back=13f+speed*0.12f, up=4.6f+Altitude*0.012f;
     eye=bp-fwd*back+Vector3.up*up;
     if(eye.y<2.2f)eye.y=2.2f;
     look=bp+fwd*16f+Vector3.up*1.2f;
     cam.transform.position=Vector3.Distance(cam.transform.position,eye)>60f
       ?eye:Vector3.Lerp(cam.transform.position,eye,0.16f); }
   cam.transform.rotation=Quaternion.LookRotation(look-cam.transform.position);
   cam.fieldOfView=CamView==1?66f:58f+Mathf.Clamp01(speed/44f)*7f;
  }
 }
}
