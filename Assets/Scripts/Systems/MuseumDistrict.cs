using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Player; using OjolEgypt.City; using OjolEgypt.AI;
using OjolEgypt.Economy;
namespace OjolEgypt.Systems {
 // Phase 260 HUGE LEAP 66: enterable Egyptian museum «المتحف المصري»
 // south of the new district, reached by extending the x=195 avenue.
 // Grand sandstone facade with pylons, obelisks, guardian statues and
 // a palm garden; inside a skylit grand hall (colonnades, colossal
 // stylized statues, a sarcophagus on a dais), west/east galleries
 // with glass cases (golden-mask replica, scarabs, papyrus, jewellery,
 // a model boat), a gift shop, ticket booth, a guided tour with a
 // walking guide + group through 5 stops, and an artifact-escort job
 // (trolley crate + guard from the loading dock to the vault).
 // Phone job type (Museum) picks up at the museum. All exhibits are
 // original stylized replicas. LOD: root sleeps beyond 320m.
 [DefaultExecutionOrder(936)]
 public class MuseumDistrict : MonoBehaviour {
  public static MuseumDistrict I;
  public PlayerController player;
  public const int TicketPrice=40, EscortPay=130, GiftPrice=35;
  public static readonly Vector3 Centre=new Vector3(195f,0f,-430f);
  public static readonly Vector3 Entrance=new Vector3(195f,0f,-392f);
  public static readonly Vector3 TicketBooth=new Vector3(178f,0f,-384f);
  public static readonly Vector3 LoadingDock=new Vector3(250f,0f,-430f);
  public static readonly Vector3 Vault=new Vector3(228f,0f,-452f);
  public static readonly Vector3 MaskCase=new Vector3(228f,0f,-430f);
  public static readonly Vector3 SarcophagusAt=new Vector3(195f,0f,-446f);
  public int Pieces{get;private set;} public int Statues{get;private set;}
  public int Cases{get;private set;} public int Visitors{get;private set;}
  public int Buses{get;private set;}
  public bool Visible{get;private set;}
  public bool HasTicket{get;private set;}
  public string TourState{get;private set;}="idle"; // idle/walking/talking/done
  public int TourStop{get;private set;}
  public Vector3 GuidePos=>guide?guide.position:Entrance;
  public string EscortState{get;private set;}="idle"; // idle/escorting/done
  GameObject root, staticRoot, hudStrip; Text hudText;
  Transform guide, guard, trolley;
  readonly List<Transform> group=new List<Transform>();
  class Walker{ public Transform t; public Vector3 a,b; public float ph,sp; }
  readonly List<Walker> walkers=new List<Walker>();
  float timeAcc, visT, talkT; bool waitSaid;
  static readonly Vector3[] TourRoute={
   new Vector3(195f,0f,-404f), new Vector3(195f,0f,-420f),
   new Vector3(195f,0f,-438f), new Vector3(222f,0f,-430f),
   new Vector3(205f,0f,-406f) };
  static readonly string[] TourText={
   "🏛️ أهلاً بيكم في المتحف المصري — القاعة العظيمة قدامكم",
   "🗿 التماثيل دي نسخ أصلية التصميم بروح الفراعنة",
   "⚰️ التابوت الملكي على المنصة — دهب وفيروز وحجر كريم",
   "👑 القناع الدهبي في الفاترينة — أشهر قطعة عندنا",
   "🎁 خلصت الجولة عند محل الهدايا — نورتونا يا كابتن" };
  static readonly Color Navy=new Color(.07f,.13f,.28f),
   Orange=new Color(.96f,.45f,.08f), Cream=new Color(.96f,.92f,.82f),
   White=new Color(.97f,.95f,.90f), Sand=new Color(.78f,.64f,.42f),
   SandD=new Color(.64f,.50f,.31f), Stone=new Color(.74f,.62f,.44f),
   StoneD=new Color(.56f,.45f,.30f), Granite=new Color(.38f,.34f,.36f),
   Basalt=new Color(.20f,.20f,.24f), Gold=new Color(.88f,.64f,.16f),
   GoldL=new Color(.96f,.78f,.32f), Teal=new Color(.05f,.45f,.46f),
   Turq=new Color(.12f,.62f,.60f), Lapis=new Color(.10f,.20f,.55f),
   Red=new Color(.68f,.20f,.15f), Wood=new Color(.45f,.32f,.20f),
   WoodD=new Color(.30f,.20f,.13f), Glow=new Color(1f,.84f,.48f),
   Glass=new Color(.55f,.75f,.85f,.26f), Asphalt=new Color(.23f,.24f,.27f),
   PalmG=new Color(.25f,.50f,.24f), Marble=new Color(.88f,.84f,.76f),
   MarbleD=new Color(.62f,.58f,.52f), Water=new Color(.10f,.42f,.50f);
  readonly Dictionary<Color,Material> mats=new Dictionary<Color,Material>();
  Material Mat(Color c){ if(!mats.TryGetValue(c,out var m)){
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    m.color=c; if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",0.22f);
    if(c.a<0.99f){ m.SetFloat("_Surface",1f); m.SetFloat("_Blend",0f);
      m.SetFloat("_ZWrite",0f); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
      m.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent; }
    mats[c]=m; } return m; }
  GameObject Prim(string n,PrimitiveType t,Vector3 p,Vector3 s,Color c,Transform parent,bool col=false){
   var go=GameObject.CreatePrimitive(t); go.name=n; go.transform.SetParent(parent,false);
   go.transform.localPosition=p; go.transform.localScale=s;
   go.GetComponent<Renderer>().sharedMaterial=Mat(c);
   if(!col){ var cc=go.GetComponent<Collider>(); if(cc)Destroy(cc); }
   Pieces++; return go; }
  GameObject Box(string n,Vector3 p,Vector3 s,Color c,Transform parent,bool col=false)=>
   Prim(n,PrimitiveType.Cube,p,s,c,parent,col);
  GameObject Cyl(string n,Vector3 p,float d,float h,Color c,Transform parent,bool col=false)=>
   Prim(n,PrimitiveType.Cylinder,p,new Vector3(d,h*0.5f,d),c,parent,col);
  GameObject Sph(string n,Vector3 p,Vector3 s,Color c,Transform parent)=>
   Prim(n,PrimitiveType.Sphere,p,s,c,parent);
  GameObject Beam(string n,Vector3 a,Vector3 b,float d,Color c,Transform parent){
   var go=Prim(n,PrimitiveType.Cylinder,(a+b)*0.5f,
     new Vector3(d,Vector3.Distance(a,b)*0.5f,d),c,parent);
   go.transform.localRotation=Quaternion.FromToRotation(Vector3.up,(b-a).normalized);
   return go; }
  void Sign(Transform parent,string text,Vector3 p,float rotY,float h,float w)=>
   CityGenerator.SignText(parent,text,p,rotY,h,w);
  void Point(Vector3 at,string prompt,System.Action use){
   var go=new GameObject("MuseumInteract"); go.transform.SetParent(root.transform,false);
   go.transform.position=at;
   var ip=go.AddComponent<InteractPoint>(); ip.prompt=prompt; ip.onUse=use; ip.player=player; }
  void Awake(){ I=this; }
  void Start(){ var rngState=Random.state;
   root=new GameObject("MuseumDistrictRoot"); root.transform.SetParent(transform,false);
   staticRoot=new GameObject("MuseumStatic"); staticRoot.transform.SetParent(root.transform,false);
   BuildRoadPlaza(); BuildExterior(); BuildInterior(); BuildGalleries();
   StaticCombiner.Combine(staticRoot.transform,"P260MuseumStatic",
     t=>t.name=="SignText");
   BuildPeople(); BuildHud();
   Point(TicketBooth+new Vector3(0,0,3f),
     $"اشتري تذكرة المتحف ({TicketPrice} ج.م) 🎟️",()=>BuyTicket());
   Point(Entrance+new Vector3(6f,0,2f),
     "ابدأ الجولة المرشدة في المتحف 🏛️",()=>StartTour());
   Point(LoadingDock+new Vector3(3f,0,0),
     $"رافق صندوق الآثار للخزنة (+{EscortPay} ج.م) 📦",()=>StartEscort());
   Point(new Vector3(205f,0f,-404f),
     $"اشتري قناع صغير من محل الهدايا ({GiftPrice} ج.م) 👑",()=>BuyGift());
   SetVisible(false); Random.state=rngState; }
  public void SetVisible(bool on){ Visible=on; if(root)root.SetActive(on); }
  // ---------- road, plaza, parking ----------
  void BuildRoadPlaza(){ var t=staticRoot.transform;
   Box("MuseumGround",new Vector3(195f,-0.32f,-415f),new Vector3(230f,0.55f,190f),Sand,t,true);
   // avenue extension city -> museum (asphalt, dashes, gold edges)
   Box("MuseumRoad",new Vector3(195f,0.06f,-345f),new Vector3(14f,0.05f,82f),Asphalt,t);
   for(float z=-382f;z<-310f;z+=7f)
     Box("RoadDash",new Vector3(195f,0.11f,z),new Vector3(0.28f,0.02f,3.2f),Cream,t);
   foreach(float dx in new[]{-6.5f,6.5f})
     Box("RoadEdge",new Vector3(195f+dx,0.1f,-345f),new Vector3(0.3f,0.02f,82f),Gold,t);
   // ceremonial plaza + steps + reflecting pool + palm garden
   Box("MuseumPlaza",new Vector3(195f,0.07f,-378f),new Vector3(96f,0.1f,34f),new Color(.66f,.60f,.50f),t,true);
   for(int i=0;i<6;i++) Box("PlazaBand",new Vector3(158f+i*15f,0.13f,-378f),
     new Vector3(0.8f,0.02f,32f),Turq,t);
   for(int i=0;i<4;i++) Box("MuseumStep",new Vector3(195f,0.18f+i*0.22f,-393.5f+i*0.9f),
     new Vector3(34f,0.24f,1.1f),Stone,t,true);
   Box("PoolBasin",new Vector3(195f,0.35f,-372f),new Vector3(30f,0.7f,7f),StoneD,t,true);
   Box("PoolWater",new Vector3(195f,0.72f,-372f),new Vector3(28.6f,0.1f,5.8f),Water,t);
   for(int i=0;i<5;i++){ float x=183f+i*6f;
     Cyl("FountainJet",new Vector3(x,1.5f,-372f),0.16f,1.6f,Glass,t);
     Sph("FountainFoam",new Vector3(x,0.85f,-372f),Vector3.one*0.7f,White,t); }
   foreach(float dx in new[]{-38f,-26f,26f,38f}) Palm(new Vector3(195f+dx,0f,-382f),8f,dx<0?0.6f:-0.6f);
   foreach(float dx in new[]{-44f,44f}) Palm(new Vector3(195f+dx,0f,-368f),7.4f,dx<0?-0.5f:0.5f);
   // marked asphalt parking east+west of the avenue (bays, no sidewalks)
   foreach(float cx in new[]{138f,252f}){
     Box("ParkingApron",new Vector3(cx,0.055f,-366f),new Vector3(44f,0.05f,30f),Asphalt,t);
     for(int i=0;i<6;i++) Box("BayLine",new Vector3(cx-18f+i*7.2f,0.1f,-366f),
       new Vector3(0.25f,0.02f,27f),Cream,t); }
   Box("ParkingSign",new Vector3(162f,2.6f,-352f),new Vector3(4.6f,3.4f,0.3f),Navy,t,true);
   Sign(t,"موقف المتحف",new Vector3(162f,3.4f,-351.6f),180f,0.42f,4.2f);
   Sign(t,"موقف المتحف",new Vector3(162f,3.4f,-352.4f),0f,0.42f,4.2f);
   for(int i=0;i<4;i++){ // tour buses inside bays on asphalt (ready models)
     var prefab=Resources.Load<GameObject>("Models/Microbus"); if(!prefab) break;
     var go=Object.Instantiate(prefab,t); go.name="MuseumBus";
     go.transform.localPosition=new Vector3(i<2?131f+i*14.4f:245f+(i-2)*14.4f,0f,-366f);
     go.transform.rotation=Quaternion.Euler(-90f,0f,0f);
     go.transform.localScale=Vector3.one*100f;
     foreach(var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
     Buses++; }
   // direction sign on the avenue + lamps
   Box("DirSign",new Vector3(205f,3.1f,-322f),new Vector3(7.5f,1.6f,0.25f),Teal,t,true);
   Sign(t,"المتحف المصري ↓",new Vector3(205f,3.1f,-321.6f),180f,0.55f,7f);
   Sign(t,"المتحف المصري",new Vector3(205f,3.1f,-322.4f),0f,0.55f,7f);
   Cyl("DirSignPost",new Vector3(205f,1.4f,-322f),0.18f,2.8f,StoneD,t);
   for(int i=0;i<4;i++){ float z=-318f-i*20f;
     Cyl("RoadLamp",new Vector3(186.5f,3.6f,z),0.2f,7.2f,StoneD,t,true);
     Sph("RoadLampGlobe",new Vector3(186.5f,7.4f,z),Vector3.one*0.55f,Glow,t); }
   // loading dock apron east (asphalt) + crates + dock door
   Box("DockApron",new Vector3(256f,0.055f,-430f),new Vector3(30f,0.05f,34f),Asphalt,t);
   Box("DockDoor",new Vector3(240.6f,2.6f,-430f),new Vector3(0.3f,5.2f,9f),Teal,t);
   Box("DockWallFill",new Vector3(240f,5f,-437.2f),new Vector3(1.6f,10f,5.6f),Sand,t,true);
   Box("DockWallFill",new Vector3(240f,5f,-422.8f),new Vector3(1.6f,10f,5.6f),Sand,t,true);
   Box("DockSign",new Vector3(240.8f,6.2f,-430f),new Vector3(0.3f,1.3f,10f),Navy,t);
   Sign(t,"رصيف تحميل الآثار",new Vector3(241.2f,6.2f,-430f),-90f,0.5f,9.4f);
   for(int i=0;i<6;i++)
     Box("DockCrate",new Vector3(246f+(i%3)*3.2f,0.8f,-442f+(i/3)*4f),
       new Vector3(2.4f,1.6f,2.4f),i%2==0?Wood:WoodD,t,true);
  }
  void Palm(Vector3 p,float h,float lean){ var t=staticRoot.transform;
   Beam("PalmTrunk",p,p+new Vector3(lean,h,0f),0.42f,WoodD,t);
   Vector3 top=p+new Vector3(lean,h,0f);
   for(int i=0;i<7;i++){ float a=i/7f*Mathf.PI*2f;
     Beam("PalmFrond",top+Vector3.up*0.25f,
       top+new Vector3(Mathf.Cos(a)*3.2f,-0.8f,Mathf.Sin(a)*3.2f),0.24f,PalmG,t); }
   Sph("PalmDates",top+new Vector3(0.4f,-0.55f,0.3f),Vector3.one*0.65f,Orange,t); }
  // stylized guardian/pharaoh statue (original design), faces +z local
  void Statue(Vector3 p,float s,Color body,Color accent,float rotY=0f,bool seated=false){
   var g=new GameObject("MuseumStatue"); g.transform.SetParent(staticRoot.transform,false);
   g.transform.localPosition=p; g.transform.localRotation=Quaternion.Euler(0f,rotY,0f);
   g.transform.localScale=Vector3.one*s; var t=g.transform; Statues++;
   Box("StatuePlinth",new Vector3(0,0.5f,0),new Vector3(2.6f,1f,2.6f),Granite,t,true);
   if(seated){
     Box("StatueSeat",new Vector3(0,1.7f,-0.35f),new Vector3(1.9f,1.5f,1.9f),StoneD,t,true);
     foreach(float dx in new[]{-0.45f,0.45f}){
       Box("StatueThigh",new Vector3(dx,2.1f,0.55f),new Vector3(0.62f,0.6f,1.5f),body,t);
       Box("StatueShin",new Vector3(dx,1.45f,1.15f),new Vector3(0.55f,1.3f,0.55f),body,t);
       Box("StatueFoot",new Vector3(dx,0.95f,1.45f),new Vector3(0.6f,0.3f,1f),body,t); }
   } else {
     foreach(float dx in new[]{-0.42f,0.42f}){
       Box("StatueLeg",new Vector3(dx,1.9f,dx<0?0.18f:-0.18f),
         new Vector3(0.62f,1.9f,0.7f),body,t,true);
       Box("StatueFoot",new Vector3(dx,1.05f,0.45f),new Vector3(0.62f,0.28f,1.1f),body,t); }
     Box("StatueKilt",new Vector3(0,3f,0),new Vector3(1.7f,0.9f,1.1f),accent,t); }
   float ty=seated?3.3f:4.1f;
   Box("StatueTorso",new Vector3(0,ty,0),new Vector3(1.65f,1.7f,0.95f),body,t,true);
   Box("StatueCollar",new Vector3(0,ty+0.75f,0.42f),new Vector3(1.5f,0.5f,0.25f),Gold,t);
   foreach(float dx in new[]{-1.05f,1.05f}){
     Beam("StatueArm",new Vector3(dx,ty+0.6f,0),new Vector3(dx,ty-0.9f,0.25f),0.42f,body,t);
     Sph("StatueFist",new Vector3(dx,ty-1.05f,0.3f),Vector3.one*0.45f,body,t); }
   float hy=ty+1.55f;
   Sph("StatueHead",new Vector3(0,hy,0),new Vector3(0.95f,1.15f,0.95f),body,t);
   foreach(float dx in new[]{-0.72f,0.72f}){ // nemes flaps, striped
     var flap=Box("NemesFlap",new Vector3(dx,hy-0.55f,-0.05f),
       new Vector3(0.42f,1.9f,1.05f),accent,t);
     flap.transform.localRotation=Quaternion.Euler(0f,0f,dx<0?6f:-6f);
     for(int i=0;i<3;i++) Box("NemesStripe",new Vector3(dx,hy+0.1f-i*0.55f,0.5f),
       new Vector3(0.44f,0.16f,0.06f),Gold,t); }
   Sph("NemesCrown",new Vector3(0,hy+0.55f,-0.05f),new Vector3(1.25f,0.65f,1.15f),accent,t);
   Cyl("Uraeus",new Vector3(0,hy+0.62f,0.52f),0.2f,0.55f,Gold,t);
   Box("StatueBeard",new Vector3(0,hy-0.72f,0.42f),new Vector3(0.26f,0.7f,0.2f),accent,t);
   foreach(float dx in new[]{-0.24f,0.24f})
     Box("StatueEye",new Vector3(dx,hy+0.12f,0.46f),new Vector3(0.3f,0.12f,0.06f),Basalt,t);
  }
  void Obelisk(Vector3 p){ var t=staticRoot.transform;
   Box("ObeliskBase",p+new Vector3(0,0.8f,0),new Vector3(3f,1.6f,3f),Granite,t,true);
   var shaft=Box("ObeliskShaft",p+new Vector3(0,7.6f,0),new Vector3(1.7f,12f,1.7f),Stone,t,true);
   shaft.name="ObeliskShaft";
   var tip=Box("ObeliskTip",p+new Vector3(0,14.3f,0),new Vector3(1.5f,1.5f,1.5f),Gold,t);
   tip.transform.localRotation=Quaternion.Euler(0f,45f,0f);
   for(int i=0;i<6;i++) Box("ObeliskGlyph",p+new Vector3(0,3.4f+i*1.7f,0.88f),
     new Vector3(0.7f,0.8f,0.06f),i%2==0?Turq:Gold,t); }
  // ---------- exterior ----------
  void BuildExterior(){ var t=staticRoot.transform;
   // main block walls (entrance gap x188..202 north, dock gap east)
   void Wall(Vector3 p,Vector3 s){ Box("MuseumWall",p,s,Sand,t,true); }
   Wall(new Vector3(169f,8f,-395f),new Vector3(38f,16f,1.6f));   // north-west
   Wall(new Vector3(221f,8f,-395f),new Vector3(38f,16f,1.6f));   // north-east
   Wall(new Vector3(195f,13.5f,-395f),new Vector3(14f,5f,1.6f)); // lintel over doors
   Wall(new Vector3(195f,8f,-465f),new Vector3(92f,16f,1.6f));   // south
   Wall(new Vector3(150f,8f,-430f),new Vector3(1.6f,16f,72f));   // west
   Wall(new Vector3(240f,8f,-452.5f),new Vector3(1.6f,16f,25f));// east south of dock
   Wall(new Vector3(240f,8f,-407.5f),new Vector3(1.6f,16f,25f));// east north of dock
   Wall(new Vector3(240f,13f,-430f),new Vector3(1.6f,6f,20f));   // over dock door
   // cornice + turquoise/gold frieze + pictogram strip all round the front
   Box("MuseumCornice",new Vector3(195f,16.4f,-430f),new Vector3(94f,0.9f,74f),StoneD,t);
   Box("MuseumFrieze",new Vector3(195f,15.2f,-394f),new Vector3(92f,1.4f,0.5f),Turq,t);
   for(int i=0;i<28;i++) Box("FriezeGlyph",new Vector3(152f+i*3.2f,15.2f,-393.7f),
     new Vector3(1.1f,0.9f,0.12f),i%3==0?Gold:i%3==1?Cream:Lapis,t);
   // roof with central skylight glass (lights the grand hall)
   Box("RoofWest",new Vector3(165f,17f,-430f),new Vector3(32f,0.7f,72f),StoneD,t);
   Box("RoofEast",new Vector3(225f,17f,-430f),new Vector3(32f,0.7f,72f),StoneD,t);
   Box("Skylight",new Vector3(195f,17.2f,-430f),new Vector3(28f,0.25f,64f),Glass,t);
   for(int i=0;i<9;i++) Box("SkylightBar",new Vector3(195f,17.45f,-460f+i*7.5f),
     new Vector3(28.5f,0.3f,0.7f),Gold,t);
   // grand portico: 8 columns + pediment + sign
   for(int i=0;i<8;i++){ float x=164.5f+i*8.7f;
     Cyl("PorticoColumn",new Vector3(x,6f,-389f),1.5f,12f,Marble,t,true);
     Box("ColumnCapital",new Vector3(x,12.4f,-389f),new Vector3(2.2f,0.9f,2.2f),Gold,t);
     Box("ColumnBase",new Vector3(x,0.5f,-389f),new Vector3(2.2f,1f,2.2f),Granite,t,true); }
   Box("Pediment",new Vector3(195f,13.6f,-389f),new Vector3(70f,2.2f,3.4f),Stone,t);
   Box("PedimentTrim",new Vector3(195f,14.9f,-389f),new Vector3(71f,0.45f,3.8f),Gold,t);
   Box("PedimentSignBoard",new Vector3(195f,13.6f,-387.2f),new Vector3(30f,2f,0.25f),Navy,t);
   Sign(t,"المتحف المصري",new Vector3(195f,13.6f,-386.9f),180f,0.95f,26f);
   // pylons flanking the entrance + banners + doors (open)
   foreach(float dx in new[]{-11f,11f}){
     Box("EntrancePylon",new Vector3(195f+dx,7f,-393f),new Vector3(5f,14f,4f),Stone,t,true);
     Box("PylonCap",new Vector3(195f+dx,14.4f,-393f),new Vector3(5.8f,0.8f,4.8f),Gold,t);
     Box("PylonBanner",new Vector3(195f+dx,9f,-390.8f),new Vector3(3.2f,8f,0.18f),
       dx<0?Teal:Red,t);
     for(int i=0;i<5;i++) Box("BannerGlyph",new Vector3(195f+dx,12f-i*1.5f,-390.65f),
       new Vector3(1.4f,0.9f,0.08f),GoldL,t); }
   foreach(float dx in new[]{-5.6f,5.6f}){ // bronze doors swung open
     var door=Box("MuseumDoor",new Vector3(195f+dx,4.5f,-396.5f),
       new Vector3(5.4f,9f,0.35f),new Color(.42f,.30f,.14f),t,true);
     door.transform.localRotation=Quaternion.Euler(0f,dx<0?-38f:38f,0f); }
   Box("DoorGlow",new Vector3(195f,5.5f,-397.5f),new Vector3(13f,11f,0.2f),
     new Color(1f,.85f,.55f,.30f),t);
   // obelisks + guardian statues + ticket booth
   Obelisk(new Vector3(168f,0f,-384f)); Obelisk(new Vector3(222f,0f,-384f));
   Statue(new Vector3(180f,0f,-386f),1.5f,Stone,Gold);
   Statue(new Vector3(210f,0f,-386f),1.5f,Stone,Gold);
   var b=TicketBooth;
   Box("TicketBooth",b+new Vector3(0,1.7f,0),new Vector3(5f,3.4f,4f),Cream,t,true);
   Box("TicketRoof",b+new Vector3(0,3.65f,0),new Vector3(6f,0.5f,5f),Teal,t);
   Box("TicketGlass",b+new Vector3(0,2f,2.05f),new Vector3(3.4f,1.4f,0.12f),Glass,t);
   Box("TicketBand",b+new Vector3(0,3.05f,2.05f),new Vector3(5f,0.75f,0.12f),Orange,t);
   Sign(t,"تذاكر المتحف",b+new Vector3(0,3.05f,2.35f),180f,0.4f,4.6f);
   // district totem by the avenue
   Box("MuseumTotem",new Vector3(204f,2.2f,-386f),new Vector3(3.4f,4.4f,0.5f),Gold,t,true);
   Sign(t,"المتحف",new Vector3(204f,3.2f,-385.6f),180f,0.5f,3f);
   Sign(t,"المتحف",new Vector3(204f,3.2f,-386.4f),0f,0.5f,3f);
   // side windows (glowing) east/west
   for(int i=0;i<6;i++){ float z=-458f+i*11f;
     Box("SideWindow",new Vector3(149f,10f,z),new Vector3(0.25f,5f,4.5f),Glow,t);
     Box("SideWindow",new Vector3(241f,10f,z),new Vector3(0.25f,5f,4.5f),Glow,t); }
  }
  // ---------- interior: grand hall ----------
  void BuildInterior(){ var t=staticRoot.transform;
   // polished checker floor + red carpet to the sarcophagus
   Box("HallFloor",new Vector3(195f,0.16f,-430f),new Vector3(88f,0.3f,68f),new Color(.68f,.62f,.52f),t,true);
   for(int i=0;i<11;i++) Box("FloorBand",new Vector3(154f+i*8.2f,0.33f,-430f),
     new Vector3(0.7f,0.03f,66f),MarbleD,t);
   for(int i=0;i<8;i++) Box("FloorBandZ",new Vector3(195f,0.33f,-460f+i*8.6f),
     new Vector3(86f,0.03f,0.7f),MarbleD,t);
   Box("RedCarpet",new Vector3(195f,0.36f,-422f),new Vector3(7f,0.06f,46f),Red,t);
   foreach(float dx in new[]{-3.8f,3.8f})
     Box("CarpetTrim",new Vector3(195f+dx,0.37f,-422f),new Vector3(0.4f,0.06f,46f),Gold,t);
   // colonnades either side of the hall
   foreach(float cx in new[]{176f,214f}) for(int i=0;i<6;i++){
     float z=-406f-i*9.6f;
     Cyl("HallColumn",new Vector3(cx,6.5f,z),1.7f,13f,Marble,t,true);
     Box("HallCapital",new Vector3(cx,13.4f,z),new Vector3(2.5f,1f,2.5f),Gold,t);
     Box("HallColBase",new Vector3(cx,0.6f,z),new Vector3(2.5f,1.2f,2.5f),Granite,t,true);
     Cyl("ColumnBand",new Vector3(cx,10.5f,z),1.85f,0.7f,Turq,t); }
   // ceiling beams + hanging lanterns over the hall
   for(int i=0;i<7;i++) Box("CeilingBeam",new Vector3(195f,15.6f,-402f-i*9.4f),
     new Vector3(40f,0.8f,1.2f),WoodD,t);
   for(int i=0;i<6;i++){ float z=-408f-i*9.4f;
     Beam("LanternChain",new Vector3(195f,15.4f,z),new Vector3(195f,12.6f,z),0.06f,Basalt,t);
     Sph("HallLantern",new Vector3(195f,12.1f,z),Vector3.one*0.85f,Glow,t);
     Cyl("LanternCap",new Vector3(195f,12.75f,z),0.7f,0.35f,Gold,t); }
   // colossal statues lining the hall (seated + standing, alternating)
   Statue(new Vector3(183f,0.3f,-412f),1.9f,Granite,Lapis,90f,true);
   Statue(new Vector3(207f,0.3f,-412f),1.9f,Basalt,Turq,-90f,true);
   Statue(new Vector3(183f,0.3f,-430f),1.8f,Stone,Red,90f);
   Statue(new Vector3(207f,0.3f,-430f),1.8f,Stone,Lapis,-90f);
   Statue(new Vector3(183f,0.3f,-448f),1.9f,Basalt,Gold,90f,true);
   Statue(new Vector3(207f,0.3f,-448f),1.9f,Granite,Turq,-90f,true);
   // sarcophagus on a stepped dais, gold + turquoise, face mask lid
   var c=SarcophagusAt;
   Box("Dais1",c+new Vector3(0,0.45f,0),new Vector3(16f,0.6f,20f),Granite,t,true);
   Box("Dais2",c+new Vector3(0,1f,0),new Vector3(12f,0.6f,16f),StoneD,t,true);
   Box("Dais3",c+new Vector3(0,1.55f,0),new Vector3(8.5f,0.6f,12.5f),Granite,t,true);
   Box("SarcophagusBase",c+new Vector3(0,2.5f,0),new Vector3(3.6f,1.3f,8.6f),Basalt,t,true);
   Box("SarcophagusGold",c+new Vector3(0,3.35f,0),new Vector3(3.2f,0.5f,8.2f),Gold,t);
   var lid=Cyl("SarcophagusLid",c+new Vector3(0,3.6f,-0.4f),3.1f,7.4f,Turq,t);
   lid.transform.localRotation=Quaternion.Euler(90f,0f,0f);
   lid.transform.localScale=new Vector3(3.1f,3.7f,1.15f);
   for(int i=0;i<6;i++) Box("LidStripe",c+new Vector3(0,4.35f,2.6f-i*1.15f),
     new Vector3(2.5f,0.16f,0.55f),i%2==0?Gold:Lapis,t);
   Sph("SarcophagusFace",c+new Vector3(0,4.15f,3.9f),new Vector3(1.7f,1.9f,1.1f),GoldL,t);
   foreach(float dx in new[]{-0.95f,0.95f})
     Box("FaceNemes",c+new Vector3(dx,3.7f,3.7f),new Vector3(0.55f,2f,1.3f),Lapis,t);
   foreach(float dx in new[]{-0.38f,0.38f})
     Box("FaceEye",c+new Vector3(dx,4.45f,4.42f),new Vector3(0.45f,0.14f,0.08f),Basalt,t);
   Box("FaceBeard",c+new Vector3(0,3.35f,4.35f),new Vector3(0.35f,0.8f,0.25f),Lapis,t);
   // rope barrier + info plaque + spotlights around the dais
   foreach(var p in new[]{new Vector3(186f,0,-436f),new Vector3(204f,0,-436f),
       new Vector3(186f,0,-456f),new Vector3(204f,0,-456f)})
     Cyl("RopePost",p+new Vector3(0,0.85f,0),0.16f,1.4f,Gold,t,true);
   Beam("RopeBarrier",new Vector3(186f,1.45f,-436f),new Vector3(204f,1.45f,-436f),0.07f,Red,t);
   Beam("RopeBarrier",new Vector3(186f,1.45f,-456f),new Vector3(204f,1.45f,-456f),0.07f,Red,t);
   Box("InfoPlaque",new Vector3(195f,1.15f,-434.5f),new Vector3(4.6f,1.5f,0.25f),Navy,t,true);
   Sign(t,"التابوت الملكي",new Vector3(195f,1.3f,-434.2f),180f,0.45f,4.2f);
   // hall banners + wall signs
   foreach(float cx in new[]{171f,219f}) for(int i=0;i<3;i++){
     float z=-410f-i*18f;
     Box("HallBanner",new Vector3(cx,10.5f,z),new Vector3(0.18f,7f,3.4f),
       i%2==0?Teal:Red,t);
     for(int k=0;k<4;k++) Box("BannerGlyph",new Vector3(cx+(cx<195f?0.14f:-0.14f),
       13f-k*1.6f,z),new Vector3(0.08f,0.95f,1.5f),GoldL,t); }
   for(int i=0;i<10;i++) Box("SouthWallPanel",new Vector3(158f+i*8.2f,7f,-463.9f),
     new Vector3(5.5f,9f,0.25f),i%2==0?Turq:Gold,t);
   for(int i=0;i<6;i++){ float z=-406f-i*9.6f;
     Box("GalleryPanel",new Vector3(151f,7f,z),new Vector3(0.25f,9f,5.5f),i%2==0?Gold:Turq,t);
     Box("GalleryPanel",new Vector3(239f,7f,z),new Vector3(0.25f,9f,5.5f),i%2==0?Turq:Gold,t); }
   Box("HallSign",new Vector3(195f,12.5f,-463.8f),new Vector3(24f,2.2f,0.3f),Navy,t);
   Sign(t,"القاعة العظيمة",new Vector3(195f,12.5f,-463.4f),180f,0.75f,20f);
   // gift shop corner (NE inside) + cafe tables (NW inside)
   Box("GiftCounter",new Vector3(208f,1.15f,-402f),new Vector3(9f,1.7f,2f),Wood,t,true);
   Box("GiftSign",new Vector3(208f,4.4f,-398.5f),new Vector3(10f,1.3f,0.25f),Orange,t);
   Sign(t,"محل هدايا المتحف",new Vector3(208f,4.4f,-398.9f),0f,0.5f,9.4f);
   for(int i=0;i<6;i++){ float x=204.6f+i*1.4f;
     Sph("GiftMask",new Vector3(x,2.35f,-402f),new Vector3(0.55f,0.7f,0.4f),GoldL,t);
     Box("GiftBox",new Vector3(x,2.05f,-401.2f),new Vector3(0.7f,0.35f,0.7f),
       i%2==0?Teal:Red,t); }
   for(int i=0;i<3;i++){ float x=160f+i*5f;
     Cyl("CafeTable",new Vector3(x,1.05f,-403f),1.5f,0.14f,White,t);
     Cyl("CafeTableLeg",new Vector3(x,0.55f,-403f),0.16f,1f,Granite,t);
     Box("CafeChair",new Vector3(x,0.75f,-401.6f),new Vector3(0.8f,1.1f,0.8f),Wood,t,true); }
   Box("CafeSign",new Vector3(165f,4.4f,-398.5f),new Vector3(10f,1.3f,0.25f),Teal,t);
   Sign(t,"كافيه المتحف",new Vector3(165f,4.4f,-398.9f),0f,0.5f,9.4f);
  }
  // glass display case with a small artifact on a plinth
  void Case(Vector3 p,string name,int kind){
   var t=staticRoot.transform; Cases++;
   Box("CasePlinth",p+new Vector3(0,0.75f,0),new Vector3(2.6f,1.5f,1.8f),Granite,t,true);
   Box("CaseGlassBack",p+new Vector3(0,2.15f,-0.82f),new Vector3(2.5f,1.3f,0.08f),Glass,t);
   foreach(float dx in new[]{-1.22f,1.22f})
     Box("CaseGlassSide",p+new Vector3(dx,2.15f,0),new Vector3(0.08f,1.3f,1.7f),Glass,t);
   Box("CaseGlassTop",p+new Vector3(0,2.78f,0),new Vector3(2.5f,0.08f,1.7f),Glass,t);
   Box("CaseTop",p+new Vector3(0,2.86f,0),new Vector3(2.65f,0.14f,1.85f),Gold,t);
   Box("CaseLabel",p+new Vector3(0,1.15f,0.95f),new Vector3(2f,0.55f,0.08f),Navy,t);
   Sign(t,name,p+new Vector3(0,1.15f,1.05f),180f,0.27f,1.9f);
   Vector3 a=p+new Vector3(0,1.85f,0);
   if(kind==0){ Sph("Scarab",a,new Vector3(0.9f,0.55f,1.2f),Turq,t);
     foreach(float dx in new[]{-0.75f,0.75f})
       Box("ScarabWing",a+new Vector3(dx,0.05f,-0.2f),new Vector3(0.8f,0.12f,1f),Gold,t); }
   else if(kind==1){ Cyl("Vase",a+new Vector3(0,0.1f,0),0.75f,1f,Red,t);
     Cyl("VaseNeck",a+new Vector3(0,0.72f,0),0.42f,0.4f,Gold,t); }
   else if(kind==2){ var roll=Cyl("Papyrus",a,0.4f,1.5f,Cream,t);
     roll.transform.localRotation=Quaternion.Euler(0f,0f,90f);
     Box("PapyrusSheet",a+new Vector3(0,-0.18f,0.45f),new Vector3(1.5f,0.05f,0.8f),Cream,t); }
   else if(kind==3){ var ring=Cyl("GoldRing",a,0.95f,0.22f,GoldL,t);
     ring.transform.localRotation=Quaternion.Euler(70f,0f,0f);
     Sph("RingGem",a+new Vector3(0,0.5f,0.18f),Vector3.one*0.34f,Turq,t); }
   else if(kind==4){ Box("BoatHull",a,new Vector3(1.9f,0.4f,0.6f),Wood,t);
     Beam("BoatMast",a+new Vector3(0,0.2f,0),a+new Vector3(0,1.15f,0),0.09f,WoodD,t);
     Box("BoatSail",a+new Vector3(0.3f,0.72f,0),new Vector3(0.85f,0.8f,0.05f),Cream,t); }
   else { Cyl("CanopicJar",a,0.7f,0.95f,Marble,t);
     Sph("JarHead",a+new Vector3(0,0.68f,0),Vector3.one*0.52f,GoldL,t); }
  }
  void BuildGalleries(){ var t=staticRoot.transform;
   // partition walls with arch gaps (west/east galleries off the hall)
   foreach(float px in new[]{170f,220f}){
     Box("GalleryWall",new Vector3(px,6f,-410f),new Vector3(1.2f,12f,24f),Sand,t,true);
     Box("GalleryWall",new Vector3(px,6f,-450f),new Vector3(1.2f,12f,24f),Sand,t,true);
     Box("GalleryLintel",new Vector3(px,10.5f,-430f),new Vector3(1.2f,3f,16f),Stone,t);
     Box("GalleryArchTrim",new Vector3(px,8.8f,-430f),new Vector3(1.5f,0.6f,16.4f),Gold,t); }
   Box("WestGallerySign",new Vector3(170f,7.6f,-430f),new Vector3(0.3f,1.4f,11f),Navy,t);
   Sign(t,"قاعة الكنوز",new Vector3(170.5f,7.6f,-430f),-90f,0.55f,10f);
   Box("EastGallerySign",new Vector3(220f,7.6f,-430f),new Vector3(0.3f,1.4f,11f),Navy,t);
   Sign(t,"قاعة القناع الدهبي",new Vector3(219.5f,7.6f,-430f),90f,0.55f,10f);
   // west gallery: treasure cases + small statues
   string[] west={"جعران مقدس","جرة ملكية","بردية الحكمة","خاتم دهب","مركب النيل","جرة أحشاء"};
   for(int i=0;i<6;i++)
     Case(new Vector3(158f,0.3f,-406f-i*9.5f),west[i],i);
   Statue(new Vector3(164f,0.3f,-458f),1.3f,Basalt,Gold,0f,true);
   Statue(new Vector3(156f,0.3f,-458f),1.3f,Granite,Turq,0f);
   // east gallery: the golden mask replica in a grand case + cases
   var m=MaskCase;
   Box("MaskPlinth",m+new Vector3(0,0.9f,0),new Vector3(5.5f,1.8f,3.6f),Granite,t,true);
   Box("MaskGlassBack",m+new Vector3(0,3.4f,-1.62f),new Vector3(5.2f,3.2f,0.1f),Glass,t);
   foreach(float dx in new[]{-2.57f,2.57f})
     Box("MaskGlassSide",m+new Vector3(dx,3.4f,0),new Vector3(0.1f,3.2f,3.3f),Glass,t);
   Box("MaskCaseTop",m+new Vector3(0,5.1f,0),new Vector3(5.6f,0.25f,3.7f),Gold,t);
   foreach(var p in new[]{m+new Vector3(-2.6f,0,-1.7f),m+new Vector3(2.6f,0,-1.7f),
       m+new Vector3(-2.6f,0,1.7f),m+new Vector3(2.6f,0,1.7f)})
     Cyl("MaskCasePost",p+new Vector3(0,2.6f,0),0.22f,5.2f,Gold,t,true);
   // the mask itself: gold face, lapis/gold nemes, beard (original replica)
   Sph("GoldenMask",m+new Vector3(0,3.35f,0),new Vector3(2.1f,2.7f,1.7f),GoldL,t);
   foreach(float dx in new[]{-1.45f,1.45f}){
     var flap=Box("MaskNemes",m+new Vector3(dx,2.9f,-0.15f),
       new Vector3(0.95f,3.4f,2.1f),Lapis,t);
     flap.transform.localRotation=Quaternion.Euler(0f,0f,dx<0?7f:-7f);
     for(int i=0;i<4;i++) Box("MaskStripe",m+new Vector3(dx,4.1f-i*0.8f,0.95f),
       new Vector3(0.98f,0.3f,0.1f),Gold,t); }
   Sph("MaskCrown",m+new Vector3(0,4.85f,-0.15f),new Vector3(2.7f,1.1f,2.3f),Lapis,t);
   for(int i=0;i<3;i++) Box("CrownStripe",m+new Vector3(0,4.6f+i*0.32f,0.95f),
     new Vector3(2.2f,0.16f,0.1f),Gold,t);
   Cyl("MaskUraeus",m+new Vector3(0,5.35f,0.75f),0.34f,0.8f,GoldL,t);
   foreach(float dx in new[]{-0.52f,0.52f}){
     Box("MaskEye",m+new Vector3(dx,3.85f,0.82f),new Vector3(0.62f,0.16f,0.1f),Basalt,t);
     Box("MaskBrow",m+new Vector3(dx,4.18f,0.82f),new Vector3(0.72f,0.14f,0.1f),Lapis,t); }
   Box("MaskNose",m+new Vector3(0,3.3f,0.92f),new Vector3(0.42f,0.85f,0.35f),Gold,t);
   Box("MaskMouth",m+new Vector3(0,2.72f,0.85f),new Vector3(0.85f,0.14f,0.1f),
     new Color(.55f,.36f,.10f),t);
   Box("MaskBeard",m+new Vector3(0,2.05f,0.72f),new Vector3(0.5f,1.1f,0.4f),Lapis,t);
   Box("MaskCollar",m+new Vector3(0,1.95f,0.35f),new Vector3(2.9f,0.55f,1.5f),Turq,t);
   Box("MaskPlaque",m+new Vector3(0,1.25f,2.05f),new Vector3(4.6f,1f,0.22f),Navy,t,true);
   Sign(t,"القناع الدهبي — نسخة طبق الأصل",m+new Vector3(0,1.25f,2.3f),180f,0.36f,4.4f);
   Cases++;
   string[] east={"تاج الأميرة","صولجان الملك","عقد الفيروز","تميمة عين حورس"};
   for(int i=0;i<4;i++)
     Case(new Vector3(232f,0.3f,-406f-i*11f),east[i],(i+3)%6);
   Statue(new Vector3(232f,0.3f,-456f),1.3f,Granite,Lapis,180f,true);
   Statue(new Vector3(224f,0.3f,-456f),1.3f,Basalt,Turq,180f);
   // vault corner (escort destination) behind a gold grille
   Box("VaultSign",new Vector3(228f,5.6f,-460f),new Vector3(11f,1.4f,0.3f),Navy,t);
   Sign(t,"خزنة الآثار",new Vector3(228f,5.6f,-459.6f),180f,0.55f,10f);
   for(int i=0;i<7;i++) Cyl("VaultBar",new Vector3(223.5f+i*1.5f,2.4f,-458f),
     0.14f,4.8f,Gold,t,true);
   Beam("VaultRail",new Vector3(222.8f,4.7f,-458f),new Vector3(233.2f,4.7f,-458f),0.12f,Gold,t);
   Box("VaultCrate",new Vector3(226f,0.95f,-461f),new Vector3(2.6f,1.9f,2.6f),Wood,t,true);
   Box("VaultCrate2",new Vector3(230.5f,0.75f,-461.5f),new Vector3(2.2f,1.5f,2.2f),WoodD,t,true);
   Cyl("VaultRing",Vault+new Vector3(0,0.42f,0),4.6f,0.1f,
     new Color(.25f,.85f,.40f,0.5f),t);
  }
  // ---------- people ----------
  Transform Person(string name,Vector3 pos,float rotY){
   var go=new GameObject(name); go.transform.SetParent(root.transform,false);
   go.transform.position=pos+Vector3.up*0.9f;
   go.transform.rotation=Quaternion.Euler(0f,rotY,0f);
   PedestrianVariants.Build(go); return go.transform; }
  void BuildPeople(){
   var rngState=Random.state; Random.InitState(260);
   guide=Person("MuseumGuide",TourRoute[0]+new Vector3(2f,0.3f,0),180f);
   Cyl("GuideHat",new Vector3(0,1.02f,0),0.6f,0.1f,Gold,guide);
   Box("GuideFlag",new Vector3(0.45f,0.75f,0),new Vector3(0.06f,1.1f,0.06f),WoodD,guide);
   Box("GuideFlagCloth",new Vector3(0.72f,1.12f,0),new Vector3(0.55f,0.36f,0.05f),Orange,guide);
   for(int i=0;i<4;i++){
     var g=Person("TourGroup"+i,TourRoute[0]+new Vector3(-1.5f+i*1.1f,0.3f,2.2f),180f);
     Cyl("TouristHat",new Vector3(0,0.98f,0),0.62f,0.09f,i%2==0?Cream:Turq,g);
     group.Add(g); }
   guard=Person("MuseumGuard",LoadingDock+new Vector3(4f,0,2.5f),-90f);
   Cyl("GuardCap",new Vector3(0,1f,0),0.52f,0.22f,Navy,guard);
   // artifact trolley (crate on wheels) waiting at the dock
   var tr=new GameObject("ArtifactTrolley"); tr.transform.SetParent(root.transform,false);
   tr.transform.position=LoadingDock+new Vector3(2f,0,0);
   trolley=tr.transform;
   Box("TrolleyDeck",new Vector3(0,0.45f,0),new Vector3(1.7f,0.16f,2.3f),Granite,trolley,true);
   Box("ArtifactCrate",new Vector3(0,1.25f,0),new Vector3(1.45f,1.45f,1.9f),Wood,trolley,true);
   Box("CrateBand",new Vector3(0,1.55f,0),new Vector3(1.52f,0.3f,1.97f),Teal,trolley);
   Box("CrateStencil",new Vector3(0,1.15f,0.98f),new Vector3(0.8f,0.7f,0.06f),GoldL,trolley);
   foreach(var p in new[]{new Vector3(-0.7f,0.25f,-0.9f),new Vector3(0.7f,0.25f,-0.9f),
       new Vector3(-0.7f,0.25f,0.9f),new Vector3(0.7f,0.25f,0.9f)}){
     var w=Cyl("TrolleyWheel",p,0.5f,0.18f,Basalt,trolley);
     w.transform.localRotation=Quaternion.Euler(0f,0f,90f); }
   Beam("TrolleyHandle",new Vector3(-0.6f,0.5f,1.15f),new Vector3(-0.6f,1.15f,1.55f),0.07f,Granite,trolley);
   Beam("TrolleyHandle",new Vector3(0.6f,0.5f,1.15f),new Vector3(0.6f,1.15f,1.55f),0.07f,Granite,trolley);
   // visitors strolling plaza + hall + galleries
   (Vector3 a,Vector3 b)[] routes={
     (new Vector3(168f,0,-378f),new Vector3(222f,0,-378f)),
     (new Vector3(188f,0.3f,-404f),new Vector3(188f,0.3f,-436f)),
     (new Vector3(202f,0.3f,-436f),new Vector3(202f,0.3f,-404f)),
     (new Vector3(160f,0.3f,-408f),new Vector3(160f,0.3f,-452f)),
     (new Vector3(230f,0.3f,-452f),new Vector3(230f,0.3f,-412f)),
     (new Vector3(176f,0,-384f),new Vector3(214f,0,-384f)),
     (new Vector3(165f,0.3f,-404f),new Vector3(205f,0.3f,-404f)),
     (new Vector3(195f,0,-362f),new Vector3(195f,0,-386f)) };
   for(int i=0;i<routes.Length;i++){
     var p=Person("MuseumVisitor"+i,routes[i].a,0f);
     if(i%2==0) Cyl("VisitorHat",new Vector3(0,0.98f,0),0.6f,0.09f,Cream,p);
     walkers.Add(new Walker{t=p,a=routes[i].a,b=routes[i].b,
       ph=i*0.37f,sp=0.02f+(i%4)*0.004f});
     Visitors++; }
   Random.state=rngState;
  }
  // ---------- interactions ----------
  void Toast(string s){ if(UI.Toast.I)UI.Toast.I.Show(s); }
  public bool BuyTicket(){
   if(HasTicket){ Toast("معاك تذكرة أصلاً 🎟️ ادخل براحتك"); return false; }
   if(!EconomySystem.Spend(TicketPrice)){
     Toast($"معكش {TicketPrice} ج.م للتذكرة 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   HasTicket=true; var d=SaveSystem.Data; d.museumVisits++; SaveSystem.Save();
   Toast($"تذكرة المتحف جاهزة 🎟️ -{TicketPrice} ج.م — الجولة عند المدخل");
   if(AudioManager.I)AudioManager.I.Cash(); return true; }
  public bool StartTour(){
   if(TourState=="walking"||TourState=="talking"){
     Toast("الجولة شغالة أصلاً 🏛️ امش ورا المرشد"); return false; }
   if(!HasTicket){ Toast("لازم تذكرة الأول من الكشك 🎟️"); return false; }
   if(player&&player.Riding){ Toast("انزل من الموتوسيكل الأول (F) 🏍️"); return false; }
   TourState="talking"; TourStop=0; talkT=3.2f; waitSaid=false;
   if(guide) guide.position=TourRoute[0]+new Vector3(2f,1.2f,0);
   if(hudStrip)hudStrip.SetActive(true);
   ShowHud(TourText[0]);
   Toast("الجولة بدأت 🏛️ امش ورا المرشد والراية البرتقالي");
   if(AudioManager.I)AudioManager.I.Cash(); return true; }
  public bool StartEscort(){
   if(EscortState=="escorting"){ Toast("إنت بترافق الصندوق أصلاً 📦"); return false; }
   if(player&&player.Riding){ Toast("انزل من الموتوسيكل الأول (F) 🏍️"); return false; }
   EscortState="escorting";
   if(trolley) trolley.position=LoadingDock+new Vector3(2f,0,0);
   if(hudStrip)hudStrip.SetActive(true);
   ShowHud("📦 رافق صندوق الآثار لخزنة المتحف — امش على مهلك");
   Toast("الحارس معاك 📦 ودّي الصندوق للخزنة جوه المتحف");
   if(AudioManager.I)AudioManager.I.Pickup(); return true; }
  public bool BuyGift(){
   if(!EconomySystem.Spend(GiftPrice)){
     Toast($"معكش {GiftPrice} ج.م للقناع الصغير 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   var d=SaveSystem.Data; d.souvenirs++; SaveSystem.Save();
   Toast($"اشتريت قناع دهبي صغير 👑 عندك {d.souvenirs} تذكار");
   if(AudioManager.I)AudioManager.I.Cash(); return true; }
  void ShowHud(string s){ if(hudText) hudText.text=UI.ArabicShaper.Shape(s); }
  void BuildHud(){
   Canvas rootCanvas=null;
   foreach(var cv in FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))
     if(cv.name=="Canvas"){ rootCanvas=cv; break; }
   if(!rootCanvas) return;
   hudStrip=new GameObject("MuseumHudStrip");
   hudStrip.transform.SetParent(rootCanvas.transform,false);
   var rt=hudStrip.AddComponent<RectTransform>();
   rt.anchorMin=rt.anchorMax=new Vector2(.5f,1f); rt.pivot=new Vector2(.5f,1f);
   rt.anchoredPosition=new Vector2(0,-148); rt.sizeDelta=new Vector2(700,52);
   var img=hudStrip.AddComponent<Image>(); img.sprite=Bootstrap.RoundedSprite;
   img.type=Image.Type.Sliced; img.color=new Color(.05f,.09f,.19f,.93f);
   img.raycastTarget=false;
   hudText=Bootstrap.Txt(hudStrip.transform,"",24,new Vector2(.5f,.5f),Vector2.zero,Cream);
   hudText.rectTransform.sizeDelta=new Vector2(680,48); hudText.raycastTarget=false;
   hudText.horizontalOverflow=HorizontalWrapMode.Wrap;
   hudText.resizeTextForBestFit=true; hudText.resizeTextMinSize=13; hudText.resizeTextMaxSize=24;
   hudStrip.SetActive(false);
  }
  // ---------- motion ----------
  public void DebugTick(float dt){ Tick(dt); }
  void MovePerson(Transform p,Vector3 target,float speed,float dt,float bobPh){
   if(!p) return;
   Vector3 cur=p.position; Vector3 flat=new Vector3(target.x,cur.y,target.z);
   Vector3 to=flat-cur; float dist=to.magnitude;
   if(dist>0.05f){
     p.position=cur+to.normalized*Mathf.Min(dist,speed*dt)
       +Vector3.up*(Mathf.Abs(Mathf.Sin(timeAcc*6f+bobPh))*0.04f
                   -Mathf.Abs(Mathf.Sin((timeAcc-dt)*6f+bobPh))*0.04f);
     p.rotation=Quaternion.Slerp(p.rotation,
       Quaternion.LookRotation(to.normalized),dt*5f); } }
  void Tick(float dt){
   timeAcc+=dt; visT-=dt;
   if(visT<=0f){ visT=0.25f;
     if(player&&TourState=="idle"&&EscortState!="escorting"){
       bool on=Vector3.Distance(player.transform.position,Centre)<200f;
       if(on!=Visible) SetVisible(on); } }
   if(!Visible) return;
   foreach(var w in walkers){ if(!w.t)continue;
     float u=Mathf.PingPong(timeAcc*w.sp+w.ph,1f);
     Vector3 p=Vector3.Lerp(w.a,w.b,u);
     float dir=Mathf.Cos((timeAcc*w.sp+w.ph)*Mathf.PI)>=0?1f:-1f;
     w.t.position=p+Vector3.up*(0.9f+Mathf.Abs(Mathf.Sin(timeAcc*6f+w.ph*9f))*0.05f);
     Vector3 look=(w.b-w.a)*dir; if(look.sqrMagnitude>0.01f)
       w.t.rotation=Quaternion.Slerp(w.t.rotation,
         Quaternion.LookRotation(look),dt*4f); }
   // guided tour: guide walks stop to stop, group trails, player follows
   if(TourState=="talking"||TourState=="walking"){
     Vector3 stopPos=TourRoute[TourStop]+new Vector3(2f,0.3f,0);
     bool playerNear=!player||Vector3.Distance(player.transform.position,GuidePos)<22f;
     if(TourState=="walking"){
       if(playerNear){
         MovePerson(guide,stopPos+Vector3.up*0.9f,2.3f,dt,0f);
         if(Vector3.Distance(GuidePos,stopPos+Vector3.up*0.9f)<0.6f){
           TourState="talking"; talkT=3.2f; ShowHud(TourText[TourStop]); }
       } else if(!waitSaid){ waitSaid=true;
         Toast("المرشد مستنيك 🏛️ قرّب من الراية البرتقالي"); }
     } else {
       talkT-=dt;
       if(guide) guide.rotation=Quaternion.Slerp(guide.rotation,
         Quaternion.Euler(0f,180f+Mathf.Sin(timeAcc*0.8f)*18f,0f),dt*3f);
       if(talkT<=0f){
         if(TourStop>=TourRoute.Length-1){
           TourState="done"; var d=SaveSystem.Data;
           d.museumTours++; d.xp+=15;
           d.stamina=Mathf.Min(100f,d.stamina+15f); SaveSystem.Save();
           if(hudStrip)hudStrip.SetActive(false);
           Toast("خلصت جولة المتحف 🏛️ +15 XP — نورت يا كابتن");
           if(AudioManager.I)AudioManager.I.Cash();
           TourState="idle";
         } else { TourStop++; TourState="walking"; waitSaid=false;
           ShowHud($"🏛️ المحطة الجاية {TourStop+1}/{TourRoute.Length} — امش ورا المرشد"); } } }
     for(int i=0;i<group.Count;i++){
       Vector3 gp=GuidePos+new Vector3(-2.5f+i*1.4f,0,2.4f);
       gp.y=1.2f;
       if(Vector3.Distance(group[i].position,gp)>1.2f)
         MovePerson(group[i],gp,2.5f,dt,i*1.7f); }
   }
   // artifact escort: trolley + guard follow the player to the vault
   if(EscortState=="escorting"&&player){
     Vector3 pp=player.transform.position;
     Vector3 behind=pp-player.transform.forward*1.9f; behind.y=0.3f;
     if(trolley){ trolley.position=Vector3.Lerp(trolley.position,behind,
         Mathf.Clamp01(dt*2.2f));
       Vector3 look=pp-trolley.position; look.y=0f;
       if(look.sqrMagnitude>0.1f) trolley.rotation=Quaternion.Slerp(
         trolley.rotation,Quaternion.LookRotation(look),dt*4f); }
     if(guard) MovePerson(guard,pp+player.transform.right*1.8f
       +Vector3.up*0.6f,3.2f,dt,2f);
     float left=Vector3.Distance(new Vector3(pp.x,0,pp.z),
       new Vector3(Vault.x,0,Vault.z));
     ShowHud($"📦 صندوق الآثار في الطريق للخزنة • باقي {(int)left} م");
     if(left<4.5f){
       EscortState="done"; var d=SaveSystem.Data;
       d.money+=EscortPay; d.museumEscorts++; d.museumEarned+=EscortPay;
       d.xp+=12; SaveSystem.Save();
       if(hudStrip)hudStrip.SetActive(false);
       Toast($"الصندوق وصل الخزنة بأمان 📦 +{EscortPay} ج.م");
       if(AudioManager.I)AudioManager.I.Cash();
       EscortState="idle";
       if(trolley) trolley.position=Vault+new Vector3(-3f,0.3f,-2f);
       if(guard) guard.position=LoadingDock+new Vector3(4f,0.9f,2.5f);
     } }
  }
  void Update(){ Tick(Time.deltaTime); }
 }
}
