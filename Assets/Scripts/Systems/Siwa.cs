using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player;
using OjolEgypt.City; using OjolEgypt.UI;
namespace OjolEgypt.Systems {
 // p275 HUGE LEAP 81: SIWA OASIS «واحة سيوة» expansion.
 // A whole new oasis district north-east of the city (centre
 // 468,438), reached by a desert highway east along z=312 then
 // north to the gate. Palm groves with date clusters and an
 // irrigation channel, the tiered mud-brick Shali fortress on
 // its hill, Cleopatra spring pool, a turquoise salt lake you
 // can swim in (float/bob loop), a rideable 4x4 safari over
 // the dunes, a date market, tourist jobs (JobType.Siwa),
 // marked asphalt parking bays (never sidewalk parking).
 // No 4x4 mesh exists in Assets, so the safari shell is the
 // ready CarSUV model dressed with a roof rack/spare/jerry
 // cans; every car/person is a ready model. Roots sleep when
 // far; static decor is combined into a few merged meshes
 // (LOD/renderer budget).
 [DefaultExecutionOrder(952)]
 public class Siwa : MonoBehaviour {
  public static Siwa I;
  public PlayerController player;
  public static readonly Vector3 Centre=new Vector3(468f,0f,438f);
  public static readonly Vector3 Gate=new Vector3(468f,0f,424f);
  public static readonly Vector3 ShaliPos=new Vector3(398f,0f,486f);
  public static readonly Vector3 PhotoPoint=new Vector3(398f,0f,458f);
  public static readonly Vector3 MarketPos=new Vector3(516f,0f,466f);
  public static readonly Vector3 SpringPos=new Vector3(568f,0f,478f);
  public static readonly Vector3 LakePos=new Vector3(468f,0f,566f);
  public static readonly Vector3 SwimPoint=new Vector3(468f,0f,516f);
  public static readonly Vector3 SafariCamp=new Vector3(560f,0f,452f);
  public static readonly Vector3 SafariStart=new Vector3(574f,0f,462f);
  public const int SafariFare=80, SwimTicket=20,
    SpringTicket=25, DatesPrice=25, PhotoPay=60;
  public bool PanelOpen=>panel&&panel.activeSelf;
  public string SafariState{get;private set;}="idle";
  public bool SafariRiding=>SafariState!="idle";
  public float SafariProgress{get;private set;}
  public Vector3 SafariPos=>safari?safari.position:SafariStart;
  public string SwimState{get;private set;}="idle";
  public bool Swimming=>SwimState!="idle";
  public float SwimProgress{get;private set;}
  public bool Busy=>SafariRiding||Swimming;
  public int Pieces{get;private set;}
  public int ParkedCars{get;private set;}
  public int PalmCount{get;private set;}
  public int StallCount{get;private set;}
  public int ShaliTowerCount{get;private set;}
  public readonly List<Vector3> ParkedCarPositions=new List<Vector3>();
  public int PeopleVisible{ get{ int n=0;
    foreach(var p in people) if(p.go&&p.go.activeInHierarchy)n++;
    return n; } }
  class Person{ public GameObject go; public float ph; public Vector3 home;
   public float yaw; public int kind; }
  readonly List<Person> people=new List<Person>();
  readonly List<Transform> waves=new List<Transform>();
  readonly List<Light> lamps=new List<Light>();
  readonly List<(Transform t,float speed,float lane)> traffic=
    new List<(Transform,float,float)>();
  GameObject root,staticRoot,peopleRoot,lakeRoot,carsRoot;
  GameObject panel,pill,flashGo;
  Transform safari;
  Text statsText,titleText,pillTitle,pillBody,safariBtnText,swimBtnText;
  float visT,panelT,pillT,photoCooldown,springCooldown,flashT,timeAcc;
  float rideT,camT; int camView;
  bool visible;
  static readonly Color Navy=new Color(.07f,.13f,.28f),
   Orange=new Color(.96f,.45f,.08f), Cream=new Color(.96f,.92f,.82f),
   White=new Color(.97f,.95f,.90f), Gold=new Color(.88f,.66f,.20f),
   Glow=new Color(1f,.78f,.38f), Wood=new Color(.45f,.32f,.20f),
   WoodD=new Color(.33f,.22f,.14f), Steel=new Color(.55f,.58f,.62f),
   Dark=new Color(.13f,.13f,.16f), Sky=new Color(.35f,.65f,.95f),
   Turq=new Color(.10f,.72f,.74f), Lake=new Color(.08f,.62f,.72f),
   LakeDeep=new Color(.05f,.42f,.62f), Salt=new Color(.95f,.94f,.88f),
   Sand=new Color(.82f,.66f,.41f), SandL=new Color(.88f,.74f,.50f),
   SandD=new Color(.74f,.58f,.37f), Dune=new Color(.84f,.66f,.39f),
   Asphalt=new Color(.23f,.23f,.25f), PalmG=new Color(.18f,.50f,.22f),
   PalmD=new Color(.12f,.38f,.17f), Glass=new Color(.35f,.62f,.78f),
   Mud=new Color(.66f,.50f,.32f), MudD=new Color(.52f,.38f,.25f),
   MudL=new Color(.75f,.59f,.40f), Karshif=new Color(.58f,.45f,.31f),
   DateBrown=new Color(.45f,.24f,.12f), DateGold=new Color(.82f,.52f,.16f),
   Olive=new Color(.35f,.48f,.22f), Grass=new Color(.26f,.48f,.24f),
   Pink=new Color(.94f,.55f,.66f), Purple=new Color(.48f,.25f,.72f),
   Green=new Color(.16f,.55f,.30f), Teal=new Color(.05f,.45f,.46f),
   Terra=new Color(.72f,.34f,.20f), Channel=new Color(.16f,.55f,.62f);
  readonly Dictionary<Color,Material> mats=new Dictionary<Color,Material>();
  Material Mat(Color c,bool glow=false){
   var key=glow?new Color(c.r,c.g,c.b,0.5f):c;
   if(!mats.TryGetValue(key,out var m)){
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")
      ??Shader.Find("Standard"));
    m.color=c; if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",0.25f);
    if(glow){ m.EnableKeyword("_EMISSION");
      m.SetColor("_EmissionColor",c*1.8f); }
    mats[key]=m; } return m; }
  GameObject Prim(string n,PrimitiveType t,Vector3 p,Vector3 s,Color c,
      Transform parent,bool glow=false,bool col=false){
   var go=GameObject.CreatePrimitive(t); go.name=n;
   go.transform.SetParent(parent,false);
   go.transform.localPosition=p; go.transform.localScale=s;
   go.GetComponent<Renderer>().sharedMaterial=Mat(c,glow);
   if(!col){ var cc=go.GetComponent<Collider>(); if(cc)Destroy(cc); }
   Pieces++; return go; }
  GameObject Box(string n,Vector3 p,Vector3 s,Color c,Transform parent,
      bool glow=false,bool col=false)=>Prim(n,PrimitiveType.Cube,p,s,c,parent,glow,col);
  GameObject Cyl(string n,Vector3 p,float d,float h,Color c,
      Transform parent,bool glow=false)=>
   Prim(n,PrimitiveType.Cylinder,p,new Vector3(d,h*0.5f,d),c,parent,glow);
  GameObject Sph(string n,Vector3 p,Vector3 s,Color c,Transform parent,
      bool glow=false)=>Prim(n,PrimitiveType.Sphere,p,s,c,parent,glow);
  void Beam(Transform parent,Vector3 a,Vector3 b,float thick,Color c,
      bool glow=false){
   Vector3 mid=(a+b)*0.5f,dir=b-a; float len=dir.magnitude;
   var g=Box("SiwaBeam",mid,new Vector3(thick,thick,len),c,parent,glow);
   if(len>0.01f)g.transform.localRotation=
     Quaternion.LookRotation(dir.normalized); }
  void Sign(Transform parent,string text,Vector3 p,float rotY,
      float h,float w)=>CityGenerator.SignText(parent,text,p,rotY,h,w);
  void Point(Vector3 at,string prompt,System.Action use){
   var go=new GameObject("SiwaInteract");
   go.transform.SetParent(transform,false); go.transform.position=at;
   var ip=go.AddComponent<InteractPoint>();
   ip.prompt=prompt; ip.onUse=use; ip.player=player;
   ip.needsOnFoot=true; }
  void Awake(){ I=this; }
  void Start(){ var rngState=Random.state;
   SaveSystem.EnsureLoaded();
   root=new GameObject("SiwaRoot");
   root.transform.SetParent(transform,false);
   staticRoot=new GameObject("SiwaStatic");
   staticRoot.transform.SetParent(root.transform,false);
   lakeRoot=new GameObject("SiwaLake");
   lakeRoot.transform.SetParent(root.transform,false);
   carsRoot=new GameObject("SiwaParkedCars");
   carsRoot.transform.SetParent(root.transform,false);
   BuildHighway(); BuildGrounds(); BuildStreet(); BuildTown();
   BuildShali(); BuildPalmGroves(); BuildDateMarket();
   BuildSpring(); BuildSaltLake(); BuildDunes(); BuildParking();
   BuildSafari(); BuildPeople(); BuildTraffic(); BuildUI();
   StaticCombiner.Combine(staticRoot.transform,"P275SiwaStatic",
     tr=>tr.name=="SignText"||tr.name=="SiwaLamp");
   StaticCombiner.Combine(carsRoot.transform,"P275SiwaCars",tr=>false);
   StaticCombiner.Combine(lakeRoot.transform,"P275SiwaLake",
     tr=>tr.name.Contains("Wave"));
   Point(Gate+new Vector3(0f,0f,4f),"واحة سيوة 🌴",Open);
   Point(SafariCamp,
     $"اركب سفاري 4x4 على الكثبان ({SafariFare} ج.م) 🏜️",
     ()=>StartSafari());
   Point(SwimPoint,
     $"عوم في بحيرة الملح ({SwimTicket} ج.م) 🏊",
     ()=>SwimSaltLake());
   Point(SpringPos+new Vector3(0f,0f,-16f),
     $"زور عين كليوباترا ({SpringTicket} ج.م) 💧",
     ()=>VisitSpring());
   Point(PhotoPoint,
     $"صوّر السياح عند قلعة شالي (+{PhotoPay} ج.م) 📸",
     ()=>TakeShaliPhoto());
   Point(MarketPos+new Vector3(0f,0f,-14f),
     $"اشتري بلح سيوي من السوق ({DatesPrice} ج.م) 🌴",
     ()=>BuyDates());
   SetVisible(false);
   Random.state=rngState; }
  public void SetVisible(bool on){ visible=on;
   if(root)root.SetActive(on);
   if(peopleRoot)peopleRoot.SetActive(on); }
  // ---- desert highway: east along z=312, then north to gate ----
  void BuildHighway(){ var t=staticRoot.transform;
   Box("SiwaDesertEast",new Vector3(384f,-0.3f,312f),
     new Vector3(196f,0.55f,46f),Sand,t);
   Box("SiwaDesertNorth",new Vector3(468f,-0.3f,377f),
     new Vector3(46f,0.55f,140f),Sand,t);
   Box("SiwaHighwayEast",new Vector3(384f,0.06f,312f),
     new Vector3(190f,0.05f,14f),Asphalt,t);
   for(float x=300f;x<468f;x+=8f)
     Box("SiwaRoadDash",new Vector3(x,0.11f,312f),
       new Vector3(3.4f,0.02f,0.3f),Cream,t);
   foreach(float dz in new[]{-6.5f,6.5f})
     Box("SiwaRoadEdge",new Vector3(384f,0.1f,312f+dz),
       new Vector3(190f,0.02f,0.3f),Teal,t);
   Box("SiwaHighwayNorth",new Vector3(468f,0.06f,377f),
     new Vector3(14f,0.05f,142f),Asphalt,t);
   for(float z=320f;z<442f;z+=8f)
     Box("SiwaRoadDash",new Vector3(468f,0.11f,z),
       new Vector3(0.3f,0.02f,3.4f),Cream,t);
   foreach(float dx in new[]{-6.5f,6.5f})
     Box("SiwaRoadEdge",new Vector3(468f+dx,0.1f,377f),
       new Vector3(0.3f,0.02f,142f),Teal,t);
   foreach(var (sx,sz,ry) in new[]{(318f,321f,180f),(436f,303f,0f)}){
     Box("SiwaDirBoard",new Vector3(sx,3.4f,sz),
       new Vector3(11f,1.9f,0.3f),Teal,t,true);
     Sign(t,"سيوة 🌴",new Vector3(sx,3.4f,sz+(ry==0f?0.22f:-0.22f)),
       ry,0.72f,10.2f);
     Cyl("SiwaDirPost",new Vector3(sx,1.5f,sz),0.2f,3f,Steel,t); }
   Box("SiwaDirBoardN",new Vector3(459f,3.4f,356f),
     new Vector3(0.3f,1.9f,11f),Teal,t,true);
   Sign(t,"سيوة 🌴",new Vector3(458.78f,3.4f,356f),90f,0.72f,10.2f);
   Sign(t,"سيوة 🌴",new Vector3(459.22f,3.4f,356f),-90f,0.72f,10.2f);
   Cyl("SiwaDirPost",new Vector3(459f,1.5f,356f),0.2f,3f,Steel,t);
   for(int i=0;i<7;i++){ float x=308f+i*26f;
     Cyl("SiwaRoadLamp",new Vector3(x,3.6f,320.5f),0.2f,7.2f,Steel,t,true);
     Sph("SiwaLampGlobe",new Vector3(x,7.4f,320.5f),
       Vector3.one*0.55f,Glow,t,true); }
   for(int i=0;i<5;i++){ float z=332f+i*24f;
     Cyl("SiwaRoadLamp",new Vector3(476.5f,3.6f,z),0.2f,7.2f,Steel,t,true);
     Sph("SiwaLampGlobe",new Vector3(476.5f,7.4f,z),
       Vector3.one*0.55f,Glow,t,true); }
   foreach(var p in new[]{new Vector3(330f,0f,298f),
       new Vector3(398f,0f,326f),new Vector3(452f,0f,297f),
       new Vector3(482f,0f,344f),new Vector3(454f,0f,396f)})
     Palm(p,7.5f,0.7f);
   for(int i=0;i<9;i++){
     float x=306f+i*20f, z=i%2==0?296f:328f;
     Sph("SiwaDuneRock",new Vector3(x,0.5f,z),
       new Vector3(3.2f+(i%3)*1.2f,1.5f,2.4f),SandD,t); } }
  void Palm(Vector3 p,float h,float lean){ var t=staticRoot.transform;
   Beam(t,p,p+new Vector3(lean,h,0f),0.44f,WoodD);
   Vector3 top=p+new Vector3(lean,h,0f);
   for(int i=0;i<8;i++){ float a=i/8f*Mathf.PI*2f;
     Beam(t,top+Vector3.up*0.25f,
       top+new Vector3(Mathf.Cos(a)*3.6f,-1f,Mathf.Sin(a)*3.6f),
       0.24f,i%2==0?PalmG:PalmD); }
   Sph("SiwaPalmDates",top+new Vector3(0.5f,-0.65f,0.3f),
     Vector3.one*0.75f,DateGold,t);
   Sph("SiwaPalmDates2",top+new Vector3(-0.45f,-0.7f,-0.25f),
     Vector3.one*0.65f,DateBrown,t);
   PalmCount++; }
  void BuildGrounds(){ var t=staticRoot.transform;
   Box("SiwaGround",new Vector3(468f,-0.3f,452f),
     new Vector3(300f,0.55f,170f),SandL,t);
   Box("SiwaPlaza",new Vector3(468f,0.04f,418f),
     new Vector3(34f,0.08f,44f),Cream,t);
   Color[] bands={Teal,DateGold,PalmG,Terra,Turq};
   for(int i=0;i<5;i++)
     Box("SiwaPlazaBand",new Vector3(468f,0.09f,402f+i*8f),
       new Vector3(34f,0.02f,0.9f),bands[i],t);
   foreach(float dx in new[]{-8.5f,8.5f}){
     Box("SiwaGatePost",new Vector3(468f+dx,4.5f,428f),
       new Vector3(2.4f,9f,2.4f),Mud,t,false,true);
     Box("SiwaGatePostTrim",new Vector3(468f+dx,9.25f,428f),
       new Vector3(3f,0.5f,3f),Teal,t);
     var dia=Box("SiwaGateDiamond",new Vector3(468f+dx,6.2f,426.65f),
       new Vector3(1.5f,1.5f,0.18f),DateGold,t,true);
     dia.transform.localRotation=Quaternion.Euler(0f,0f,45f);
     Sph("SiwaGateLamp",new Vector3(468f+dx,9.9f,428f),
       Vector3.one*0.8f,Glow,t,true); }
   Box("SiwaGateBoard",new Vector3(468f,10.6f,428f),
     new Vector3(20f,2.8f,0.7f),Teal,t);
   Box("SiwaGateTrim",new Vector3(468f,12.15f,428f),
     new Vector3(20.6f,0.3f,0.9f),DateGold,t,true);
   Sign(t,"واحة سيوة 🌴",new Vector3(468f,10.6f,427.58f),0f,1.6f,18f);
   Sign(t,"واحة سيوة 🌴",new Vector3(468f,10.6f,428.42f),180f,1.6f,18f);
   foreach(float dx in new[]{-13f,13f})
     Palm(new Vector3(468f+dx,0f,428f),8.5f,0.8f); }
  void BuildStreet(){ var t=staticRoot.transform;
   Box("SiwaMainRoad",new Vector3(468f,0.06f,442f),
     new Vector3(264f,0.05f,12f),Asphalt,t);
   for(float x=340f;x<598f;x+=8f)
     Box("SiwaRoadDash",new Vector3(x,0.11f,442f),
       new Vector3(3.4f,0.02f,0.3f),Cream,t);
   foreach(float dz in new[]{-5.5f,5.5f})
     Box("SiwaRoadEdge",new Vector3(468f,0.1f,442f+dz),
       new Vector3(264f,0.02f,0.3f),Teal,t);
   Box("SiwaSouthSidewalk",new Vector3(468f,0.09f,433f),
     new Vector3(264f,0.12f,5f),Cream,t);
   Box("SiwaNorthSidewalk",new Vector3(468f,0.09f,451f),
     new Vector3(264f,0.12f,5f),Cream,t);
   for(int i=0;i<11;i++){ float x=352f+i*23f;
     if(Mathf.Abs(x-468f)>16f)Palm(new Vector3(x,0f,454f),8.2f,0.8f);
     Box("SiwaBench",new Vector3(x+6f,0.55f,449f),
       new Vector3(3.6f,0.24f,1f),Wood,t);
     Cyl("SiwaStreetLampPost",new Vector3(x+11f,2.6f,449f),
       0.14f,5.2f,Steel,t);
     Sph("SiwaStreetLamp",new Vector3(x+11f,5.45f,449f),
       Vector3.one*0.55f,Glow,t,true); }
   AddLamp(new Vector3(468f,7f,438f),new Color(1f,.85f,.6f),18f,36f);
   AddLamp(new Vector3(398f,7f,462f),new Color(1f,.85f,.6f),16f,32f);
   AddLamp(new Vector3(530f,7f,462f),new Color(1f,.8f,.55f),16f,32f); }
  void AddLamp(Vector3 p,Color c,float intensity,float range){
   var go=new GameObject("SiwaLamp");
   go.transform.SetParent(staticRoot.transform,false);
   go.transform.localPosition=p;
   var li=go.AddComponent<Light>();
   li.type=LightType.Point; li.color=c;
   li.intensity=intensity; li.range=range; li.shadows=LightShadows.None;
   lamps.Add(li); }
  // ---- mud-brick town houses (karshif salt-mud) ----
  void MudHouse(float x,float z,Color body,Color accent,string sign){
   var t=staticRoot.transform;
   Box("SiwaHouse",new Vector3(x,2.6f,z),
     new Vector3(16f,5.2f,14f),body,t,false,true);
   Box("SiwaHouseBase",new Vector3(x,0.5f,z),
     new Vector3(16.8f,1f,14.8f),Salt,t);
   Box("SiwaHouseBand",new Vector3(x,5.35f,z-7.1f),
     new Vector3(16.4f,0.55f,0.3f),accent,t,true);
   // palm-trunk roof beams sticking out of the facade (Siwa style)
   for(int i=0;i<5;i++)
     Cyl("SiwaRoofBeam",new Vector3(x-6f+i*3f,4.9f,z-7.6f),
       0.22f,1.6f,WoodD,t)
       .transform.localRotation=Quaternion.Euler(90f,0f,0f);
   Box("SiwaHouseRoof",new Vector3(x,5.5f,z),
     new Vector3(16.6f,0.5f,14.6f),MudD,t);
   Box("SiwaHouseDoor",new Vector3(x,1.9f,z-7.12f),
     new Vector3(2.6f,3.8f,0.3f),WoodD,t);
   foreach(float dx in new[]{-5f,5f}){
     Box("SiwaHouseWindow",new Vector3(x+dx,3.1f,z-7.12f),
       new Vector3(1.6f,2f,0.3f),Glass,t);
     Box("SiwaWindowFrame",new Vector3(x+dx,4.25f,z-7.14f),
       new Vector3(2.1f,0.35f,0.32f),accent,t); }
   // white salt geometric pattern row
   for(int i=0;i<5;i++){
     var dia=Box("SiwaSaltDiamond",
       new Vector3(x-6f+i*3f,1.15f,z-7.16f),
       new Vector3(1.05f,1.05f,0.16f),Salt,t,true);
     dia.transform.localRotation=Quaternion.Euler(0f,0f,45f); }
   for(int i=0;i<3;i++)
     Cyl("SiwaClayPot",new Vector3(x-3.4f+i*3.4f,0.55f,z-8.6f),
       1.05f,1.1f,i%2==0?Terra:Teal,t);
   Sph("SiwaHouseLantern",new Vector3(x+2.2f,4.1f,z-7.7f),
     Vector3.one*0.55f,Glow,t,true);
   if(sign!=null){
     Box("SiwaHouseSignBoard",new Vector3(x,6.5f,z-7.3f),
       new Vector3(11f,1.5f,0.3f),Navy,t);
     Sign(t,sign,new Vector3(x,6.5f,z-7.52f),0f,0.75f,10.4f); } }
  void BuildTown(){ var t=staticRoot.transform;
   string[] signs={"بيت سيوي 🌴","كافيه الواحة ☕",null,
     "بيت الضيافة السيوي",null,"معصرة الزيتون 🫒","محل ملح سيوة 🧂"};
   Color[] accents={Teal,Terra,DateGold,PalmG,Purple,Teal,DateGold};
   for(int i=0;i<7;i++)
     MudHouse(368f+i*20f,470f,i%2==0?Mud:MudL,accents[i],signs[i]);
   // safari camp: tents + sign at the east end of the street
   Box("SiwaSafariSignBoard",new Vector3(560f,6.4f,446f),
     new Vector3(22f,2.2f,0.5f),Terra,t);
   Sign(t,"سفاري سيوة 🏜️",new Vector3(560f,6.4f,445.68f),0f,1.1f,20f);
   Sign(t,"سفاري سيوة 🏜️",new Vector3(560f,6.4f,446.32f),180f,1.1f,20f);
   foreach(float dx in new[]{-9f,9f})
     Cyl("SiwaSafariSignPost",new Vector3(560f+dx,2.7f,446f),
       0.18f,5.4f,WoodD,t);
   foreach(var (tx,tz,tc) in new[]{(540f,462f,Terra),(552f,466f,Teal),
       (586f,456f,DateGold)}){
     var tent=Cyl("SiwaTent",new Vector3(tx,2.2f,tz),7f,4.4f,tc,t);
     tent.transform.localScale=new Vector3(7f,2.2f,7f);
     Cyl("SiwaTentPole",new Vector3(tx,5.2f,tz),0.14f,2.2f,WoodD,t);
     Box("SiwaTentFlag",new Vector3(tx,6.1f,tz),
       new Vector3(0.08f,0.7f,1.6f),Orange,t,true); }
   Box("SiwaCampFire",new Vector3(560f,0.35f,458f),
     new Vector3(2.2f,0.7f,2.2f),Dark,t);
   Sph("SiwaCampFlame",new Vector3(560f,1.15f,458f),
     new Vector3(1.1f,1.5f,1.1f),Orange,t,true);
   AddLamp(new Vector3(560f,4f,458f),new Color(1f,.7f,.4f),14f,26f); }
  // ---- Shali fortress: tiered mud towers on the hill ----
  void BuildShali(){ var t=staticRoot.transform; var c=ShaliPos;
   Sph("ShaliHill",c+new Vector3(0f,-3f,4f),
     new Vector3(96f,26f,64f),Karshif,t);
   Sph("ShaliHillTop",c+new Vector3(0f,4f,6f),
     new Vector3(64f,18f,44f),MudD,t);
   // tiered towers climbing the hill, denser/taller at the top
   int seed=0;
   for(int ring=0;ring<3;ring++){
     int n=9-ring*2; float rad=30f-ring*8f, baseY=6f+ring*5.5f;
     for(int i=0;i<n;i++){
       float a=(i/(float)n)*Mathf.PI*1.5f+Mathf.PI*0.75f+ring*0.35f;
       float x=c.x+Mathf.Cos(a)*rad, z=c.z+6f+Mathf.Sin(a)*rad*0.62f;
       float h=7f+((seed*37)%5)+ring*2.5f;
       Color body=seed%3==0?Mud:seed%3==1?MudL:Karshif;
       Box("ShaliTower",new Vector3(x,baseY+h*0.5f,z),
         new Vector3(9f,h,9f),body,t,false,true);
       Box("ShaliTowerCap",new Vector3(x,baseY+h+0.3f,z),
         new Vector3(9.8f,0.6f,9.8f),MudD,t);
       for(int wnd=0;wnd<3;wnd++)
         Box("ShaliWindow",new Vector3(x-2.6f+wnd*2.6f,
           baseY+h*0.62f,z-4.62f),
           new Vector3(1f,1.5f,0.2f),Glow,t,true);
       for(int bm=0;bm<3;bm++)
         Cyl("ShaliBeam",new Vector3(x-3f+bm*3f,baseY+h-0.8f,z-5.1f),
           0.2f,1.5f,WoodD,t)
           .transform.localRotation=Quaternion.Euler(90f,0f,0f);
       ShaliTowerCount++; seed++; } }
   // old mosque minaret at the summit
   Cyl("ShaliMinaret",c+new Vector3(0f,24f,6f),4.6f,20f,MudL,t);
   Cyl("ShaliMinaretTop",c+new Vector3(0f,35.5f,6f),3.2f,3.4f,MudD,t);
   Sph("ShaliMinaretDome",c+new Vector3(0f,38f,6f),
     new Vector3(3.6f,3f,3.6f),Teal,t);
   Box("ShaliSignBoard",new Vector3(398f,7.4f,452f),
     new Vector3(26f,2.4f,0.6f),MudD,t);
   Sign(t,"قلعة شالي 🏰",new Vector3(398f,7.4f,451.62f),0f,1.25f,24f);
   Sign(t,"قلعة شالي 🏰",new Vector3(398f,7.4f,452.38f),180f,1.25f,24f);
   foreach(float dx in new[]{-11f,11f})
     Cyl("ShaliSignPost",new Vector3(398f+dx,3.2f,452f),
       0.2f,6.4f,WoodD,t);
   Palm(new Vector3(360f,0f,458f),8f,0.7f);
   Palm(new Vector3(436f,0f,458f),8.4f,-0.6f); }
  // ---- palm groves + irrigation channel + olive trees ----
  void BuildPalmGroves(){ var t=staticRoot.transform;
   Box("SiwaGroveGround",new Vector3(388f,0.04f,506f),
     new Vector3(120f,0.07f,56f),Grass,t);
   Box("SiwaChannel",new Vector3(388f,0.12f,506f),
     new Vector3(116f,0.1f,3.2f),Channel,t,true);
   for(int row=0;row<3;row++)
     for(int i=0;i<7;i++){
       float x=338f+i*17f+(row%2)*7f, z=490f+row*16f;
       if(Mathf.Abs(z-506f)<5f)z+=9f;
       Palm(new Vector3(x,0f,z),8f+((i+row)%3)*0.9f,
         (i%2==0?0.7f:-0.6f)); }
   for(int i=0;i<6;i++){
     float x=520f+i*15f;
     Palm(new Vector3(x,0f,500f+(i%2)*14f),8.2f,0.7f); }
   // olive trees: gnarled trunk + silver-green crown
   foreach(var p in new[]{new Vector3(452f,0f,492f),
       new Vector3(470f,0f,502f),new Vector3(488f,0f,492f),
       new Vector3(452f,0f,516f),new Vector3(488f,0f,516f)}){
     Beam(t,p,p+new Vector3(0.5f,2.8f,0f),0.55f,WoodD);
     Sph("SiwaOliveCrown",p+new Vector3(0.5f,4f,0f),
       new Vector3(5.4f,3.2f,5.4f),Olive,t);
     Sph("SiwaOliveCrown2",p+new Vector3(2.2f,3.4f,1.2f),
       new Vector3(3.6f,2.4f,3.6f),PalmD,t); }
   Box("SiwaGroveSignBoard",new Vector3(388f,5.6f,476f),
     new Vector3(24f,2f,0.5f),PalmD,t);
   Sign(t,"غابات النخل 🌴",new Vector3(388f,5.6f,475.68f),0f,1f,22f);
   Sign(t,"غابات النخل 🌴",new Vector3(388f,5.6f,476.32f),180f,1f,22f);
   foreach(float dx in new[]{-10f,10f})
     Cyl("SiwaGroveSignPost",new Vector3(388f+dx,2.4f,476f),
       0.18f,4.8f,WoodD,t); }
  // ---- date market ----
  void DateStall(float x,float z,Color awning,int seed){
   var t=staticRoot.transform;
   Box("DateStall",new Vector3(x,0.8f,z),
     new Vector3(9f,1.6f,4.2f),Wood,t,false,true);
   Box("SiwaStallCloth",new Vector3(x,1.68f,z),
     new Vector3(8.6f,0.2f,3.8f),awning,t,true);
   Color[] goods={DateBrown,DateGold,Orange,Olive,Salt,Terra};
   for(int k=0;k<4;k++){
     float px=x-3.2f+k*2.15f;
     Cyl("SiwaDateBasket",new Vector3(px,1.95f,z-0.7f),
       1.7f,0.55f,WoodD,t);
     Sph("DateMound",new Vector3(px,2.4f,z-0.7f),
       new Vector3(1.55f,1.1f,1.55f),goods[(seed+k)%6],t);
     Sph("SiwaGoodsSack",new Vector3(px,0.65f,z+2.6f),
       new Vector3(1.5f,1.3f,1.5f),k%2==0?SandD:Cream,t);
     Sph("SiwaSackGoods",new Vector3(px,1.35f,z+2.6f),
       new Vector3(1.15f,0.55f,1.15f),goods[(seed+k+3)%6],t); }
   foreach(float dx in new[]{-4.2f,4.2f})
     Cyl("SiwaStallPost",new Vector3(x+dx,2.6f,z+1.7f),0.12f,5.2f,WoodD,t);
   var awn=Box("SiwaStallAwning",new Vector3(x,5.1f,z),
     new Vector3(10f,0.22f,5.6f),awning,t);
   awn.transform.localRotation=Quaternion.Euler(-10f,0f,0f);
   StallCount++; }
  void BuildDateMarket(){ var t=staticRoot.transform;
   Box("SiwaMarketGround",new Vector3(516f,0.05f,466f),
     new Vector3(72f,0.06f,30f),SandD,t);
   Color[] awn={Terra,Teal,DateGold,PalmG,Purple,Orange};
   for(int i=0;i<4;i++)DateStall(492f+i*16f,474f,awn[i],i);
   for(int i=0;i<4;i++)DateStall(492f+i*16f,458f,awn[i+2],i+3);
   Box("SiwaMarketSignBoard",new Vector3(516f,8.2f,450f),
     new Vector3(30f,2.4f,0.6f),DateBrown,t);
   Sign(t,"سوق البلح 🌴",new Vector3(516f,8.2f,449.62f),0f,1.25f,28f);
   Sign(t,"سوق البلح 🌴",new Vector3(516f,8.2f,450.38f),180f,1.25f,28f);
   foreach(float dx in new[]{-13f,13f})
     Cyl("SiwaMarketSignPost",new Vector3(516f+dx,3.6f,450f),
       0.2f,7.2f,WoodD,t);
   AddLamp(MarketPos+new Vector3(0f,6f,-8f),
     new Color(1f,.8f,.55f),15f,30f); }
  // ---- Cleopatra spring ----
  void BuildSpring(){ var t=staticRoot.transform; var c=SpringPos;
   Cyl("CleopatraSpring",c+new Vector3(0f,0.55f,0f),30f,1.1f,
     Karshif,t);
   Cyl("SiwaSpringWater",c+new Vector3(0f,1.05f,0f),26f,0.35f,
     Turq,t,true);
   Cyl("SiwaSpringDeep",c+new Vector3(0f,1.18f,0f),15f,0.22f,
     LakeDeep,t,true);
   for(int i=0;i<14;i++){
     float a=i/14f*Mathf.PI*2f;
     Sph("SiwaSpringStone",
       c+new Vector3(Mathf.Cos(a)*15.5f,0.8f,Mathf.Sin(a)*15.5f),
       new Vector3(3f,1.8f,2.6f),i%2==0?Karshif:MudD,t); }
   // stone steps down into the spring on the south side
   for(int i=0;i<3;i++)
     Box("SiwaSpringStep",c+new Vector3(0f,0.85f-i*0.3f,-13.5f-i*1.6f),
       new Vector3(6f,0.35f,1.8f),Salt,t);
   foreach(var p in new[]{new Vector3(-19f,0f,-8f),
       new Vector3(19f,0f,-8f),new Vector3(-17f,0f,12f),
       new Vector3(17f,0f,12f)})
     Palm(c+p,8.6f,p.x<0f?0.7f:-0.7f);
   Box("SiwaSpringSignBoard",c+new Vector3(0f,7.6f,-19f),
     new Vector3(28f,2.4f,0.6f),Teal,t);
   Sign(t,"عين كليوباترا 💧",c+new Vector3(0f,7.6f,-19.42f),0f,1.25f,26f);
   Sign(t,"عين كليوباترا 💧",c+new Vector3(0f,7.6f,-18.58f),180f,1.25f,26f);
   foreach(float dx in new[]{-12f,12f})
     Cyl("SiwaSpringSignPost",c+new Vector3(dx,3.4f,-19f),
       0.2f,6.8f,WoodD,t);
   Box("SiwaSpringBooth",c+new Vector3(-21f,1.9f,-14f),
     new Vector3(5f,3.8f,5f),MudL,t,false,true);
   Box("SiwaSpringBoothRoof",c+new Vector3(-21f,4.1f,-14f),
     new Vector3(6f,0.4f,6f),Teal,t);
   AddLamp(c+new Vector3(0f,6f,-14f),new Color(.8f,.95f,1f),14f,30f); }
  // ---- salt lake (swimmable) ----
  void BuildSaltLake(){ var t=lakeRoot.transform;
   Box("SiwaSaltCrust",new Vector3(468f,-0.02f,566f),
     new Vector3(330f,0.14f,118f),Salt,t);
   Box("SaltLake",new Vector3(468f,0.06f,570f),
     new Vector3(300f,0.12f,96f),Lake,t);
   Box("SiwaLakeShallow",new Vector3(468f,0.1f,532f),
     new Vector3(280f,0.1f,24f),Turq,t);
   Box("SiwaLakeDeepBand",new Vector3(468f,0.09f,606f),
     new Vector3(300f,0.1f,34f),LakeDeep,t);
   for(int row=0;row<2;row++)
     for(int i=0;i<3;i++){
       var w=Box("SiwaWaveFoam",
         new Vector3(366f+i*95f+(row%2)*30f,0.2f,528f+row*6f),
         new Vector3(38f,0.07f,0.8f),new Color(.85f,.96f,.95f),t);
       waves.Add(w.transform); }
   // salt mounds + crystals on the shore
   for(int i=0;i<10;i++){
     float x=340f+i*28f;
     Sph("SiwaSaltMound",new Vector3(x,0.7f,514f+(i%2)*4f),
       new Vector3(6f+(i%3)*2f,2.6f,5f),Salt,t);
     var cry=Box("SiwaSaltCrystal",new Vector3(x+7f,1.1f,518f),
       new Vector3(1.1f,2.4f,1.1f),White,t,true);
     cry.transform.localRotation=Quaternion.Euler(18f,i*24f,12f); }
   // flamingos standing in the shallows (primitive shells)
   foreach(var (fx,fz) in new[]{(410f,540f),(424f,548f),
       (516f,542f),(530f,550f)}){
     Cyl("SiwaFlamingoLeg",new Vector3(fx,0.9f,fz),0.09f,1.8f,Pink,t);
     Sph("SiwaFlamingoBody",new Vector3(fx,2f,fz),
       new Vector3(0.9f,0.8f,1.5f),Pink,t);
     Beam(t,new Vector3(fx,2.2f,fz+0.6f),
       new Vector3(fx,3.1f,fz+1.1f),0.16f,Pink);
     Sph("SiwaFlamingoHead",new Vector3(fx,3.2f,fz+1.2f),
       Vector3.one*0.42f,Pink,t); }
   Box("SiwaLakeSignBoard",new Vector3(468f,6.8f,510f),
     new Vector3(30f,2.4f,0.6f),LakeDeep,t);
   Sign(t,"بحيرة الملح 🏊",new Vector3(468f,6.8f,509.62f),0f,1.25f,28f);
   Sign(t,"بحيرة الملح 🏊",new Vector3(468f,6.8f,510.38f),180f,1.25f,28f);
   foreach(float dx in new[]{-13f,13f})
     Cyl("SiwaLakeSignPost",new Vector3(468f+dx,3f,510f),
       0.2f,6f,WoodD,t);
   // far shore dunes behind the lake
   for(int i=0;i<5;i++){
     float x=330f+i*70f;
     Sph("SiwaFarDune",new Vector3(x,2f,640f),
       new Vector3(92f,30f+(i%3)*8f,42f),i%2==0?Dune:SandD,t); }
   flashGo=Sph("SiwaPhotoFlash",Vector3.zero,Vector3.one*0.9f,White,
     transform,true);
   flashGo.transform.position=PhotoPoint+Vector3.up*3.2f;
   flashGo.SetActive(false); }
  // ---- dunes + safari track ----
  // p275 review: loop stays south of the salt lake (z<520),
  // never driving over the turquoise water
  static readonly Vector3[] SafariLoop={
   SafariStart,new Vector3(618f,0f,478f),new Vector3(606f,0f,512f),
   new Vector3(562f,0f,502f),new Vector3(566f,0f,480f),SafariStart};
  static float DuneHeight(Vector3 p){
   return 2.2f+Mathf.Sin(p.x*0.045f)*1.6f+Mathf.Cos(p.z*0.05f)*1.4f; }
  void BuildDunes(){ var t=staticRoot.transform;
   Box("SiwaDuneField",new Vector3(592f,-0.25f,478f),
     new Vector3(116f,0.5f,84f),Dune,t);
   foreach(var (dx,dz,ds) in new[]{(618f,478f,34f),(606f,512f,36f),
       (562f,502f,28f),(566f,480f,24f),(636f,496f,38f),
       (586f,462f,26f),(640f,462f,28f)}){
     Sph("SiwaDune",new Vector3(dx,-ds*0.16f,dz),
       new Vector3(ds,ds*0.42f,ds*0.8f),Dune,t);
     Sph("SiwaDuneCrest",new Vector3(dx+ds*0.18f,ds*0.1f,dz),
       new Vector3(ds*0.55f,ds*0.3f,ds*0.5f),SandL,t); }
   // packed-sand safari track following the ride loop
   for(int s=0;s<SafariLoop.Length-1;s++){
     Vector3 a=SafariLoop[s],b=SafariLoop[s+1];
     int steps=8;
     for(int i=0;i<steps;i++){
       Vector3 p=Vector3.Lerp(a,b,(i+0.5f)/steps);
       p.y=0.14f; // p275 review: packed-sand track lies on the field
       var seg=Box("SiwaSafariTrack",p,
         new Vector3(4.6f,0.18f,Vector3.Distance(a,b)/steps+1.2f),
         MudD,t);
       seg.transform.localRotation=Quaternion.LookRotation(
         (b-a).normalized); } }
   for(int i=0;i<5;i++)
     Palm(new Vector3(536f+i*5f,0f,516f-(i%2)*6f),7.6f,0.6f); }
  void BuildParking(){ var t=staticRoot.transform;
   Box("SiwaParkingApronW",new Vector3(398f,0.055f,424f),
     new Vector3(56f,0.05f,8f),Asphalt,t);
   Box("SiwaParkingApronE",new Vector3(538f,0.055f,424f),
     new Vector3(56f,0.05f,8f),Asphalt,t);
   for(int i=0;i<8;i++)
     Box("SiwaBayLineW",new Vector3(372.6f+i*7.3f,0.1f,424f),
       new Vector3(0.25f,0.02f,7.6f),Cream,t);
   for(int i=0;i<8;i++)
     Box("SiwaBayLineE",new Vector3(512.6f+i*7.3f,0.1f,424f),
       new Vector3(0.25f,0.02f,7.6f),Cream,t);
   Box("SiwaParkingSignBoard",new Vector3(538f,3.2f,419f),
     new Vector3(12f,1.7f,0.3f),Gold,t,true);
   Sign(t,"موقف سيوة",new Vector3(538f,3.2f,418.65f),0f,0.65f,11f);
   Cyl("SiwaParkingSignPost",new Vector3(538f,1.5f,419f),0.18f,3f,Steel,t);
   string[] models={"CarSUV","Taxi","CarSedan","Microbus",
     "CarHatch","CarSUV","Taxi","CarSedan"};
   float[] xs={376.3f,390.9f,405.5f,420.1f,
     516.3f,530.9f,545.5f,560.1f};
   for(int i=0;i<models.Length;i++){
     var prefab=Resources.Load<GameObject>("Models/"+models[i]);
     if(!prefab) continue;
     var go=Object.Instantiate(prefab,carsRoot.transform);
     go.name="SiwaParkedCar_"+models[i];
     var pos=new Vector3(xs[i],0f,424f);
     go.transform.localPosition=pos;
     go.transform.rotation=Quaternion.Euler(-90f,0f,0f);
     go.transform.localScale=Vector3.one*100f;
     foreach(var col in go.GetComponentsInChildren<Collider>()) Destroy(col);
     ParkedCarPositions.Add(pos); ParkedCars++; } }
  // ---- rideable 4x4 safari (ready CarSUV + dressing) ----
  void BuildSafari(){
   var go=new GameObject("SiwaSafari4x4");
   go.transform.SetParent(root.transform,false);
   go.transform.localPosition=SafariStart;
   safari=go.transform;
   var prefab=Resources.Load<GameObject>("Models/CarSUV");
   if(prefab){
     var car=Object.Instantiate(prefab,safari);
     car.name="SiwaSafariBody";
     car.transform.localPosition=Vector3.zero;
     car.transform.localRotation=Quaternion.Euler(-90f,0f,0f);
     car.transform.localScale=Vector3.one*100f;
     foreach(var col in car.GetComponentsInChildren<Collider>()) Destroy(col); }
   // roof rack + spare wheel + jerry cans + flag (safari dressing)
   Box("SiwaRoofRack",new Vector3(0f,2.05f,-0.2f),
     new Vector3(1.7f,0.16f,2.6f),Dark,safari);
   foreach(float dx in new[]{-0.7f,0.7f})
     Box("SiwaRackRail",new Vector3(dx,2.28f,-0.2f),
       new Vector3(0.1f,0.34f,2.6f),Steel,safari);
   Box("SiwaRackBag",new Vector3(0f,2.42f,-0.5f),
     new Vector3(1.4f,0.55f,1.6f),Terra,safari);
   var spare=Cyl("SiwaSpareWheel",new Vector3(0f,1.15f,-2.45f),
     0.95f,0.34f,Dark,safari);
   spare.transform.localRotation=Quaternion.Euler(90f,0f,0f);
   foreach(float dx in new[]{-0.85f,0.85f})
     Box("SiwaJerryCan",new Vector3(dx,1.5f,-2.3f),
       new Vector3(0.34f,0.7f,0.5f),Orange,safari,true);
   Cyl("SiwaFlagPole",new Vector3(0.8f,2.9f,-1.4f),0.05f,1.9f,Steel,safari);
   Box("SiwaSafariFlag",new Vector3(0.8f,3.65f,-1.95f),
     new Vector3(0.06f,0.55f,1.1f),Teal,safari,true);
   Sign(safari,"سفاري سيوة 🏜️",new Vector3(1.02f,1.05f,0f),-90f,0.4f,3.2f);
   Sign(safari,"سفاري سيوة 🏜️",new Vector3(-1.02f,1.05f,0f),90f,0.4f,3.2f);
   // driver: ready model in the front seat
   var drv=new GameObject("SiwaSafariDriver");
   drv.transform.SetParent(safari,false);
   drv.transform.localPosition=new Vector3(-0.42f,0.55f,0.55f);
   var dvis=new GameObject("Visual");
   dvis.transform.SetParent(drv.transform,false);
   dvis.transform.localPosition=new Vector3(0f,0.74f/0.81f,0f);
   OjolEgypt.AI.PedestrianVariants.TryModelPed(dvis,"PedGalabeya",0.81f,
     false,1.78f); }
  // ---- people: ready models only ----
  Person MakePerson(string model,Vector3 pos,float yaw,bool female,int kind){
   var go=new GameObject("SiwaPerson_"+model);
   go.transform.SetParent(peopleRoot.transform,false);
   go.transform.localPosition=pos;
   go.transform.localRotation=Quaternion.Euler(0f,yaw,0f);
   var visual=new GameObject("Visual");
   visual.transform.SetParent(go.transform,false);
   visual.transform.localPosition=new Vector3(0f,0.74f/0.81f,0f);
   OjolEgypt.AI.PedestrianVariants.TryModelPed(visual,model,0.81f,
     female,female?1.68f:1.78f);
   var p=new Person{go=go,home=pos,yaw=yaw,kind=kind,
     ph=people.Count*1.37f};
   people.Add(p); return p; }
  void BuildPeople(){
   peopleRoot=new GameObject("SiwaPeople");
   peopleRoot.transform.SetParent(transform,false);
   string[] models={"PedCasual","PedWoman","PedHijab","PedHoodie",
     "PedBusiness","PedHijabGirl","PedGalabeya","PedAbaya"};
   for(int i=0;i<4;i++)
     MakePerson(models[i%8],new Vector3(396f+i*44f,0.15f,455f),
       i%2==0?90f:-90f,i%3==0,1);
   MakePerson("PedWoman",new Vector3(392f,0.15f,458f),180f,true,0);
   MakePerson("PedGalabeya",new Vector3(404f,0.15f,458f),180f,false,0);
   MakePerson("PedHijab",new Vector3(508f,0.15f,452f),180f,true,1);
   MakePerson("PedWorker",new Vector3(524f,0.15f,452f),180f,false,0);
   MakePerson("PedCasual",new Vector3(560f,0.15f,462f),180f,false,0);
   MakePerson("PedWoman",new Vector3(568f,0.15f,462f),180f,true,0);
   MakePerson("PedCasual",new Vector3(462f,0.15f,512f),0f,false,0);
   MakePerson("PedHijabGirl",new Vector3(474f,0.15f,512f),0f,true,0);
   MakePerson("PedGalabeya",new Vector3(468f,0.15f,462f),180f,false,2);
   MakePerson("PedWoman",new Vector3(556f,0.15f,462f),200f,true,0); }
  void BuildTraffic(){
   string[] models={"Taxi","CarSUV","CarSedan","Microbus"};
   for(int i=0;i<4;i++){
     var prefab=Resources.Load<GameObject>("Models/"+models[i]);
     if(!prefab)continue;
     var holder=new GameObject("SiwaTrafficCar_"+models[i]);
     holder.transform.SetParent(root.transform,false);
     float lane=i%2==0?445f:439f;
     float x=356f+i*62f;
     holder.transform.localPosition=new Vector3(x,0f,lane);
     holder.transform.localRotation=
       Quaternion.Euler(0f,i%2==0?90f:-90f,0f);
     var go=Object.Instantiate(prefab,holder.transform);
     go.transform.localPosition=Vector3.zero;
     go.transform.localRotation=Quaternion.Euler(-90f,0f,0f);
     go.transform.localScale=Vector3.one*100f;
     foreach(var col in go.GetComponentsInChildren<Collider>()) Destroy(col);
     traffic.Add((holder.transform,(i%2==0?1f:-1f)*(8f+i*1.5f),lane)); } }
  // ---- activities ----
  bool ReadyOnFoot(){
   if(Busy){ Toast("استنى النشاط اللي شغال يخلص الأول 🌴"); return false; }
   if(player&&player.Riding){
     Toast("انزل من الموتوسيكل الأول (F) 🏍️"); return false; }
   return true; }
  void LockPlayer(bool on){
   if(!player)return;
   player.enabled=!on;
   if(player.cc)player.cc.enabled=!on;
   if(!on&&player.Rig)player.Rig.Snap(); }
  void Bell(){
   if(AudioManager.I)AudioManager.I.PlayAt(SafariPos,"offer_ping",0.85f,1.5f); }
  static float Smooth(float u){ u=Mathf.Clamp01(u);
   return u*u*(3f-2f*u); }
  public bool StartSafari(){
   if(!ReadyOnFoot())return false;
   if(!EconomySystem.Spend(SafariFare)){
     Toast($"معكش {SafariFare} ج.م لأجرة السفاري 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   SafariState="boarding"; rideT=0f; SafariProgress=0f;
   camT=0f; camView=0;
   LockPlayer(true);
   if(player)player.transform.position=SafariCamp+Vector3.up*0.9f;
   pillT=0f; UpdatePill(0f);
   Toast($"أجرة سفاري 🏜️ -{SafariFare} ج.م — اركب الـ4x4 يا كابتن");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  Vector3 SeatPos()=>safari
    ?safari.TransformPoint(new Vector3(0.42f,1.35f,0.55f))
    :SafariStart+Vector3.up*1.35f;
  void StepSafari(float dt){
   if(!SafariRiding)return;
   rideT+=dt; camT+=dt;
   if(camT>6f){ camT=0f; camView=(camView+1)%3; }
   switch(SafariState){
    case "boarding": {
     float u=Smooth(rideT/1.6f);
     if(player)player.transform.position=Vector3.Lerp(
       SafariCamp+Vector3.up*0.9f,SeatPos(),u);
     if(rideT>=2.2f){ SafariState="driving"; rideT=0f; Bell();
       Toast("السفاري اتحرك على الكثبان 🏜️ امسك نفسك يا كابتن"); }
     break; }
    case "driving": {
     float total=32f; float u=Mathf.Clamp01(rideT/total);
     SafariProgress=u;
     float seg=u*(SafariLoop.Length-1);
     int si=Mathf.Min(SafariLoop.Length-2,(int)seg);
     float su=seg-si;
     Vector3 pos=Vector3.Lerp(SafariLoop[si],SafariLoop[si+1],
       Smooth(su)*0.3f+su*0.7f);
     pos.y=0.3f+Mathf.Abs(Mathf.Sin(timeAcc*5f))*0.22f; // dune bounce, wheels on sand
     Vector3 dir=SafariLoop[si+1]-SafariLoop[si]; dir.y=0f;
     if(safari){ safari.position=pos;
       if(dir.sqrMagnitude>1f){
         float targetYaw=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
         float yaw=Mathf.LerpAngle(safari.eulerAngles.y,targetYaw,
           Mathf.Min(1f,dt*1.8f));
         safari.rotation=Quaternion.Euler(
           Mathf.Sin(timeAcc*2.2f)*5f,yaw,
           Mathf.Cos(timeAcc*1.9f)*6f); } }
     if(player){ player.transform.position=SeatPos();
       player.transform.rotation=Quaternion.Euler(0f,
         safari?safari.eulerAngles.y:0f,0f); }
     if(u>=1f){ SafariState="alighting"; rideT=0f;
       if(safari){ safari.position=SafariStart;
         safari.rotation=Quaternion.identity; }
       Toast("رجعنا مخيم السفاري 🏜️ انزل على مهلك يا كابتن"); }
     break; }
    case "alighting": {
     float u=Smooth(rideT/1.6f);
     if(player)player.transform.position=Vector3.Lerp(SeatPos(),
       SafariCamp+Vector3.up*0.9f,u);
     if(rideT>=2.2f){
       SafariState="idle"; SafariProgress=0f;
       var d=SaveSystem.Data;
       d.siwaSafari++; d.stamina=Mathf.Min(100f,d.stamina+15f);
       EconomySystem.AddXp(26); SaveSystem.Save();
       if(player)player.transform.rotation=Quaternion.Euler(0f,180f,0f);
       LockPlayer(false);
       if(pill)pill.SetActive(false);
       Toast("رحلة السفاري خلصت 🏜️ كثبان سيوة تحفة");
       if(AudioManager.I)AudioManager.I.Pickup();
       RefreshPanel(); }
     break; }
   } }
  public bool SwimSaltLake(){
   if(!ReadyOnFoot())return false;
   if(!EconomySystem.Spend(SwimTicket)){
     Toast($"معكش {SwimTicket} ج.م لتذكرة بحيرة الملح 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   SwimState="entering"; rideT=0f; SwimProgress=0f;
   camT=0f; camView=0;
   LockPlayer(true);
   if(player)player.transform.position=SwimPoint+Vector3.up*0.9f;
   pillT=0f; UpdatePill(0f);
   Toast($"تذكرة بحيرة الملح 🏊 -{SwimTicket} ج.م — المية هتشيلك لوحدها");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  Vector3 FloatPos(float t){
   float a=t*0.35f;
   return new Vector3(468f+Mathf.Sin(a)*16f,
     0.32f+Mathf.Sin(timeAcc*1.6f)*0.14f,
     544f+Mathf.Cos(a*0.7f)*9f); }
  void StepSwim(float dt){
   if(!Swimming)return;
   rideT+=dt; camT+=dt;
   if(camT>6f){ camT=0f; camView=(camView+1)%3; }
   switch(SwimState){
    case "entering": {
     float u=Smooth(rideT/1.8f);
     if(player)player.transform.position=Vector3.Lerp(
       SwimPoint+Vector3.up*0.9f,FloatPos(0f),u);
     if(rideT>=2.4f){ SwimState="floating"; rideT=0f;
       Toast("بتعوم على ضهرك في بحيرة الملح 🏊 مفيش مجهود خالص"); }
     break; }
    case "floating": {
     float total=14f; float u=Mathf.Clamp01(rideT/total);
     SwimProgress=u;
     if(player){ player.transform.position=FloatPos(rideT);
       player.transform.rotation=Quaternion.Euler(-82f,
         Mathf.Sin(timeAcc*0.4f)*24f,0f); }
     if(u>=1f){ SwimState="leaving"; rideT=0f;
       Toast("خلصنا العوم 🏊 اطلع على الشط الملحي"); }
     break; }
    case "leaving": {
     float u=Smooth(rideT/1.8f);
     if(player){ player.transform.position=Vector3.Lerp(
         FloatPos(14f),SwimPoint+Vector3.up*0.9f,u);
       player.transform.rotation=Quaternion.Euler(
         Mathf.Lerp(-82f,0f,u),180f,0f); }
     if(rideT>=2.4f){
       SwimState="idle"; SwimProgress=0f;
       var d=SaveSystem.Data;
       d.siwaSwim++; d.stamina=100f;
       EconomySystem.AddXp(18); SaveSystem.Save();
       if(player)player.transform.rotation=Quaternion.Euler(0f,180f,0f);
       LockPlayer(false);
       if(pill)pill.SetActive(false);
       Toast("عومة بحيرة الملح خلصت 🏊 جسمك بقى خفيف ونشيط");
       if(AudioManager.I)AudioManager.I.Pickup();
       RefreshPanel(); }
     break; }
   } }
  public bool VisitSpring(){
   if(Busy)return false;
   if(springCooldown>0f){
     Toast("العين زحمة دلوقتي، استنى شوية 💧"); return false; }
   if(!EconomySystem.Spend(SpringTicket)){
     Toast($"تذكرة عين كليوباترا بـ{SpringTicket} ج.م، فلوسك مش مكفية 💧");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   springCooldown=25f;
   var d=SaveSystem.Data;
   d.stamina=Mathf.Min(100f,d.stamina+25f);
   d.siwaSpring++; EconomySystem.AddXp(14); SaveSystem.Save();
   Toast($"زورت عين كليوباترا 💧 -{SpringTicket} ج.م • زياراتك {d.siwaSpring}");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  public bool BuyDates(){
   if(Busy)return false;
   if(!EconomySystem.Spend(DatesPrice)){
     Toast($"البلح السيوي بـ{DatesPrice} ج.م، فلوسك مش مكفية 🌴");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   var d=SaveSystem.Data;
   d.stamina=Mathf.Min(100f,d.stamina+25f);
   d.siwaDates++; EconomySystem.AddXp(10); SaveSystem.Save();
   Toast($"اشتريت بلح سيوي من السوق 🌴 -{DatesPrice} ج.م • مراتك {d.siwaDates}");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  public bool TakeShaliPhoto(){
   Vector3 pp=player?player.transform.position:Vector3.zero;
   if(Vector3.Distance(pp,Centre)>190f){
     Toast("روح سيوة الأول عشان تصوّر عند قلعة شالي 📸"); return false; }
   if(photoCooldown>0f){
     Toast("السياح بيظبطوا نفسهم للصورة اللي جاية 📸"); return false; }
   photoCooldown=20f; flashT=0.35f;
   if(flashGo)flashGo.SetActive(true);
   var d=SaveSystem.Data;
   EconomySystem.Earn(PhotoPay,"siwa shali photo");
   EconomySystem.AddXp(15);
   d.siwaPhotos++; d.siwaEarned+=PhotoPay; SaveSystem.Save();
   Toast($"صوّرت السياح عند قلعة شالي 📸 +{PhotoPay} ج.م • صورك {d.siwaPhotos}");
   if(AudioManager.I)AudioManager.I.Pickup();
   RefreshPanel(); return true; }
  public void DebugTick(float sec){
   float left=sec;
   while(left>0f){ float dt=Mathf.Min(0.1f,left); left-=dt;
     Tick(dt); }
   LateUpdate(); }
  // ---- live loop ----
  void Update(){ Tick(Time.deltaTime); }
  void Tick(float dt){
   timeAcc+=dt;
   visT-=dt;
   if(visT<=0f){ visT=0.4f;
     Vector3 pp=player?player.transform.position:Vector3.zero;
     Vector3 cp=Camera.main?Camera.main.transform.position:pp;
     float nearDist=Mathf.Min(Vector3.Distance(pp,Centre),
       Vector3.Distance(cp,Centre));
     bool on=nearDist<360f||Busy;
     if(on!=visible)SetVisible(on); }
   if(panel&&panel.activeSelf){
     panelT-=dt;
     if(panelT<=0f){ panelT=0.6f; RefreshPanel(); }
     FitPanel(panel,780f,680f); }
   if(photoCooldown>0f)photoCooldown-=dt;
   if(springCooldown>0f)springCooldown-=dt;
   if(flashT>0f){ flashT-=dt;
     if(flashT<=0f&&flashGo)flashGo.SetActive(false); }
   float hour=SaveSystem.Data!=null?SaveSystem.Data.dayTime:12f;
   float night=(hour>17.8f||hour<5.6f)?1f:0.3f;
   foreach(var li in lamps) if(li)li.intensity=18f*night;
   StepSafari(dt); StepSwim(dt);
   UpdatePill(dt);
   if(!visible)return;
   for(int i=0;i<waves.Count;i++){
     var w=waves[i]; if(!w)continue;
     float ph=timeAcc*0.85f+i*0.9f;
     w.localPosition=new Vector3(w.localPosition.x,0.2f,
       528f+(i/3)*6f+Mathf.Sin(ph)*1.6f); }
   foreach(var (t,speed,lane) in traffic){
     if(!t)continue;
     float x=t.localPosition.x+speed*dt;
     if(x>588f)x=348f; if(x<348f)x=588f;
     t.localPosition=new Vector3(x,0f,lane); }
   foreach(var p in people){
     if(!p.go||!p.go.activeInHierarchy)continue;
     if(p.kind==1){
       float off=Mathf.Sin(timeAcc*0.14f+p.ph)*12f;
       float dir=Mathf.Cos(timeAcc*0.14f+p.ph)>=0f?90f:-90f;
       p.go.transform.localPosition=p.home+new Vector3(off,0f,0f);
       p.go.transform.localRotation=Quaternion.Euler(0f,dir,0f); }
     else if(p.kind==2){
       float off=Mathf.Sin(timeAcc*0.15f+p.ph)*7f;
       float dir=Mathf.Cos(timeAcc*0.15f+p.ph)>=0f?0f:180f;
       p.go.transform.localPosition=p.home+new Vector3(0f,0f,off);
       p.go.transform.localRotation=Quaternion.Euler(0f,dir,0f); }
     else{
       p.go.transform.localPosition=p.home
         +Vector3.up*(Mathf.Abs(Mathf.Sin(timeAcc*1.8f+p.ph))*0.04f);
       p.go.transform.localRotation=Quaternion.Euler(0f,
         p.yaw+Mathf.Sin(timeAcc*0.6f+p.ph)*12f,0f); } } }
  void LateUpdate(){
   if(!Busy)return;
   var cam=Camera.main; if(!cam)return;
   Vector3 bp=SafariRiding?SafariPos
     :(player?player.transform.position:LakePos);
   Vector3 eye,look;
   float heading=safari?safari.eulerAngles.y:0f;
   Vector3 fwd=Quaternion.Euler(0f,heading,0f)*Vector3.forward;
   Vector3 right=Quaternion.Euler(0f,heading,0f)*Vector3.right;
   switch(camView%3){
    case 1: eye=bp+fwd*20f+Vector3.up*5f+right*7f;
      look=bp+Vector3.up*2f; break;
    case 2: { float a=timeAcc*0.18f;
      eye=bp+new Vector3(Mathf.Sin(a)*30f,12f,Mathf.Cos(a)*30f);
      look=bp+Vector3.up*2f; break; }
    default: eye=bp+right*19f+Vector3.up*6f-fwd*6f;
      look=bp+Vector3.up*2f; break; }
   cam.transform.position=Vector3.Distance(cam.transform.position,eye)>60f
     ?eye:Vector3.Lerp(cam.transform.position,eye,0.06f);
   cam.transform.rotation=
     Quaternion.LookRotation(look-cam.transform.position);
   cam.fieldOfView=58f; }
  void FitPanel(GameObject p,float w,float h){
   Vector2 s=HUD.CanvasSize(p.transform);
   float sc=Mathf.Min(1f,Mathf.Min((s.x-16f)/w,(s.y-16f)/h));
   p.transform.localScale=Vector3.one*Mathf.Max(0.4f,sc); }
  void UpdatePill(float dt){
   if(!pill)return;
   bool show=Busy;
   if(pill.activeSelf!=show)pill.SetActive(show);
   if(!show)return;
   pillT-=dt; if(pillT>0f)return; pillT=0.2f;
   if(SafariRiding){
     pillTitle.text=ArabicShaper.Shape("🏜️ سفاري سيوة");
     pillBody.text=ArabicShaper.Shape(
       (SafariState=="boarding"?"اركب الـ4x4، المخيم جاهز"
         :SafariState=="alighting"?"رجعنا المخيم، انزل على مهلك"
         :"على الكثبان بين الرمل والنخل")
       +$"\nخلصت {(int)(SafariProgress*100f)}٪ من الرحلة"); }
   else{
     pillTitle.text=ArabicShaper.Shape("🏊 بحيرة الملح");
     pillBody.text=ArabicShaper.Shape(
       (SwimState=="entering"?"انزل المية، الملح هيشيلك"
         :SwimState=="leaving"?"اطلع على الشط الملحي"
         :"عايم على ضهرك من غير مجهود")
       +$"\nخلصت {(int)(SwimProgress*100f)}٪ من العومة"); } }
  // ---- UI ----
  Transform CanvasRoot(){
   foreach(var cv in FindObjectsByType<Canvas>(
       FindObjectsInactive.Include,FindObjectsSortMode.None))
     if(cv.name=="Canvas")return cv.transform;
   return null; }
  GameObject MakePanel(Transform rootC,string name){
   var p=new GameObject(name);
   p.transform.SetParent(rootC,false);
   var rt=p.AddComponent<RectTransform>();
   rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
   rt.sizeDelta=new Vector2(780f,680f);
   var img=p.AddComponent<Image>();
   img.sprite=Bootstrap.RoundedSprite; img.type=Image.Type.Sliced;
   img.color=new Color(.04f,.30f,.30f,.97f);
   Bootstrap.PanelOutline(p); Bootstrap.AccentStrip(p.transform,7f);
   Bootstrap.PanelCanvas(p,55);
   if(!p.GetComponent<ModalIsolation238>())
     p.AddComponent<ModalIsolation238>();
   return p; }
  Button MkBtn(Transform parent,string label,Vector2 pos,Vector2 size,
      Color col,System.Action act,string name=null){
   var b=Bootstrap.Btn(parent,label,new Vector2(.5f,.5f),pos,size,col);
   if(name!=null)b.name=name;
   var lbl=b.GetComponentInChildren<Text>();
   if(lbl){ Bootstrap.SetLabelSize(lbl,21);
     lbl.rectTransform.sizeDelta=new Vector2(size.x-12f,size.y); }
   b.onClick.AddListener(()=>act()); return b; }
  void BuildUI(){
   var rootC=CanvasRoot(); if(!rootC)return;
   pill=new GameObject("HudPill_Siwa275");
   pill.transform.SetParent(rootC,false);
   var prt=pill.AddComponent<RectTransform>();
   prt.anchorMin=prt.anchorMax=new Vector2(0f,0.5f);
   prt.pivot=new Vector2(0f,0.5f);
   prt.anchoredPosition=new Vector2(14f,40f);
   prt.sizeDelta=new Vector2(252f,118f);
   var pimg=pill.AddComponent<Image>();
   pimg.sprite=Bootstrap.RoundedSprite; pimg.type=Image.Type.Sliced;
   pimg.color=new Color(.04f,.34f,.34f,.90f); pimg.raycastTarget=false;
   Bootstrap.PanelOutline(pill);
   pillTitle=Bootstrap.Txt(pill.transform,"",20,new Vector2(.5f,1f),
     new Vector2(0f,-24f),new Color(.78f,.95f,.90f));
   pillTitle.name="SiwaPillTitle275";
   pillTitle.rectTransform.sizeDelta=new Vector2(240f,32f);
   pillTitle.raycastTarget=false;
   pillBody=Bootstrap.Txt(pill.transform,"",18,new Vector2(.5f,1f),
     new Vector2(0f,-72f),Color.white);
   pillBody.name="SiwaPillBody275";
   pillBody.rectTransform.sizeDelta=new Vector2(240f,58f);
   pillBody.lineSpacing=1.15f; pillBody.raycastTarget=false;
   pill.SetActive(false);
   panel=MakePanel(rootC,"SiwaPanel275");
   Bootstrap.ArtBanner(panel.transform,"achievements-banner",
     new Vector2(.5f,.5f),new Vector2(0f,282f),new Vector2(744f,88f),
     .95f,.45f);
   var logo=new GameObject("SiwaLogo275");
   logo.transform.SetParent(panel.transform,false);
   var lrt=logo.AddComponent<RectTransform>();
   lrt.anchorMin=lrt.anchorMax=new Vector2(.5f,.5f);
   lrt.anchoredPosition=new Vector2(332f,282f);
   lrt.sizeDelta=new Vector2(64f,64f);
   var limg=logo.AddComponent<Image>();
   limg.sprite=Bootstrap.Art("wasselha-logo"); limg.raycastTarget=false;
   titleText=Bootstrap.Txt(panel.transform,"واحة سيوة 🌴",34,
     new Vector2(.5f,.5f),new Vector2(-34f,282f),Bootstrap.BrandCream);
   titleText.name="SiwaTitle275";
   titleText.font=Bootstrap.DisplayFont;
   titleText.rectTransform.sizeDelta=new Vector2(600f,52f);
   titleText.raycastTarget=false;
   statsText=Bootstrap.Txt(panel.transform,"",20,new Vector2(.5f,.5f),
     new Vector2(0f,168f),Bootstrap.BrandCream);
   statsText.name="SiwaStats275";
   statsText.rectTransform.sizeDelta=new Vector2(736f,128f);
   statsText.lineSpacing=1.15f; statsText.raycastTarget=false;
   var safariBtn=MkBtn(panel.transform,$"سفاري 4x4 🏜️ {SafariFare} ج.م",
     new Vector2(188f,58f),new Vector2(356f,62f),Terra,
     ()=>{ Close(); StartSafari(); },"SiwaSafariBtn275");
   safariBtnText=safariBtn.GetComponentInChildren<Text>();
   var swimBtn=MkBtn(panel.transform,$"عوم بحيرة الملح 🏊 {SwimTicket} ج.م",
     new Vector2(-188f,58f),new Vector2(356f,62f),LakeDeep,
     ()=>{ Close(); SwimSaltLake(); },"SiwaSwimBtn275");
   swimBtnText=swimBtn.GetComponentInChildren<Text>();
   MkBtn(panel.transform,$"عين كليوباترا 💧 {SpringTicket} ج.م",
     new Vector2(188f,-22f),new Vector2(356f,62f),Teal,
     ()=>VisitSpring(),"SiwaSpringBtn275");
   MkBtn(panel.transform,$"بلح من السوق 🌴 {DatesPrice} ج.م",
     new Vector2(-188f,-22f),new Vector2(356f,62f),DateBrown,
     ()=>BuyDates(),"SiwaDatesBtn275");
   MkBtn(panel.transform,$"صوّر عند شالي 📸 +{PhotoPay} ج.م",
     new Vector2(188f,-102f),new Vector2(356f,62f),Purple,
     ()=>{ Close(); TakeShaliPhoto(); },"SiwaPhotoBtn275");
   MkBtn(panel.transform,"طلبات السياح 🌴 من الموبايل",
     new Vector2(-188f,-102f),new Vector2(356f,62f),Sky,
     ()=>{ Close();
       Toast("طلبات سياح سيوة في لوحة الطلبات 🌴 استلم من شالي والسوق ووصّل المخيمات"); },
     "SiwaJobsBtn275");
   MkBtn(panel.transform,"روح لسيوة 🗺️",
     new Vector2(188f,-182f),new Vector2(356f,62f),
     Bootstrap.BrandNavySoft,()=>{ Close();
       Toast("سيوة آخر الطريق الصحراوي شمال شرق 🌴 نخل وشالي وبحيرة ملح"); },
     "SiwaGoBtn275");
   MkBtn(panel.transform,"اقفل ✕",new Vector2(-188f,-182f),
     new Vector2(356f,62f),new Color(.62f,.16f,.16f),Close,
     "SiwaClose275");
   panel.SetActive(false); }
  public void Open(){
   if(!panel)BuildUI(); if(!panel)return;
   Bootstrap.PanelCanvas(panel,55);
   panel.SetActive(true); panel.transform.SetAsLastSibling();
   FitPanel(panel,780f,680f);
   panelT=0f; RefreshPanel(); }
  public void Close(){ if(panel)panel.SetActive(false); }
  public void RefreshPanel(){
   if(!panel)return; var d=SaveSystem.Data;
   if(titleText)titleText.text=ArabicShaper.Shape("واحة سيوة 🌴");
   if(statsText)statsText.text=ArabicShaper.Shape(
     $"غابات نخل وقلعة شالي وعين كليوباترا وبحيرة ملح 🌴\n"
     +$"رحلات سفاري {d.siwaSafari} • عومات ملح {d.siwaSwim} • زيارات عين {d.siwaSpring}\n"
     +$"صور شالي {d.siwaPhotos} • طلبات سياح {d.siwaJobs} • كسبت {d.siwaEarned} ج.م\n"
     +(SafariRiding?"السفاري على الكثبان دلوقتي"
       :Swimming?"بتعوم في بحيرة الملح دلوقتي"
       :"اختار: سفاري، عوم ملح، عين كليوباترا أو تصوير عند شالي"));
   if(safariBtnText)safariBtnText.text=ArabicShaper.Shape(SafariRiding
     ?$"السفاري ماشي 🏜️ {(int)(SafariProgress*100f)}٪"
     :$"سفاري 4x4 🏜️ {SafariFare} ج.م");
   if(swimBtnText)swimBtnText.text=ArabicShaper.Shape(Swimming
     ?$"بتعوم 🏊 {(int)(SwimProgress*100f)}٪"
     :$"عوم بحيرة الملح 🏊 {SwimTicket} ج.م");
   foreach(var b in panel.GetComponentsInChildren<Button>(true)){
     var lbl=b.GetComponentInChildren<Text>(); if(!lbl)continue;
     if(b.name=="SiwaSpringBtn275")lbl.text=
       ArabicShaper.Shape($"عين كليوباترا 💧 {SpringTicket} ج.م");
     else if(b.name=="SiwaDatesBtn275")lbl.text=
       ArabicShaper.Shape($"بلح من السوق 🌴 {DatesPrice} ج.م");
     else if(b.name=="SiwaPhotoBtn275")lbl.text=
       ArabicShaper.Shape($"صوّر عند شالي 📸 +{PhotoPay} ج.م");
     else if(b.name=="SiwaJobsBtn275")lbl.text=
       ArabicShaper.Shape("طلبات السياح 🌴 من الموبايل");
     else if(b.name=="SiwaGoBtn275")lbl.text=
       ArabicShaper.Shape("روح لسيوة 🗺️");
     else if(b.name=="SiwaClose275")lbl.text=
       ArabicShaper.Shape("اقفل ✕"); } }
  void Toast(string m){ if(UI.Toast.I)UI.Toast.I.Show(m); }
 }
}
