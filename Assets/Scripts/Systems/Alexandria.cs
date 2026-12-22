using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player;
using OjolEgypt.City; using OjolEgypt.UI;
namespace OjolEgypt.Systems {
 // p272 HUGE LEAP 78: ALEXANDRIA «إسكندرية» expansion district.
 // A whole new Mediterranean district north-west of the city
 // (centre -468,438), reached by a coastal highway west along
 // z=312 from the corniche district then north to the gate plaza.
 // Corniche road with moving ready-model traffic, tram rails and
 // a rideable two-car tram (no tram mesh exists in Assets, so the
 // tram shell is built from primitives like the metro train --
 // documented honestly; every car/person is a ready model),
 // promenade with palms/cafes/benches over the sea, the Library
 // of Alexandria with a walk-in reading hall (shelves, desks,
 // book interaction), Qaitbey Citadel on its peninsula (viewpoint
 // photo job), fish market + seafood restaurants feeding the new
 // JobType.Seafood offers, marked asphalt parking bays (never
 // sidewalk parking). Roots sleep when far; static decor is
 // combined into a few merged meshes (LOD/renderer budget).
 [DefaultExecutionOrder(950)]
 public class Alexandria : MonoBehaviour {
  public static Alexandria I;
  public PlayerController player;
  public static readonly Vector3 Centre=new Vector3(-468f,0f,438f);
  public static readonly Vector3 Gate=new Vector3(-468f,0f,424f);
  public static readonly Vector3 LibraryPos=new Vector3(-548f,0f,402f);
  public static readonly Vector3 LibraryDoor=new Vector3(-548f,0f,424f);
  public static readonly Vector3 LibraryDesk=new Vector3(-548f,0f,400f);
  public static readonly Vector3 CitadelPos=new Vector3(-378f,0f,502f);
  public static readonly Vector3 CitadelView=new Vector3(-378f,0f,488f);
  public static readonly Vector3 FishMarketPos=new Vector3(-428f,0f,406f);
  public static readonly Vector3 ParkingCentre=new Vector3(-500f,0f,424f);
  public static readonly float[] StationX={-556f,-468f,-384f};
  public static readonly string[] StationName={
   "المكتبة","محطة الرمل","القلعة"};
  public const float TramZ=460f;
  public const int TramFare=8, SeafoodPrice=65, PhotoPay=55;
  public bool PanelOpen=>panel&&panel.activeSelf;
  public string TramState{get;private set;}="idle";
  // idle/arriving/boarding/riding/alighting
  public bool TramRiding=>TramState!="idle";
  public float TramProgress{get;private set;}
  public Vector3 TramPos=>tram?tram.position:
    new Vector3(StationX[1],0f,TramZ);
  public int TramStation{get;private set;}=1;
  public bool InLibrary{get;private set;}
  public int Pieces{get;private set;}
  public int ParkedCars{get;private set;}
  public int ShelfCount{get;private set;}
  public int DeskCount{get;private set;}
  public readonly List<Vector3> ParkedCarPositions=new List<Vector3>();
  public int PeopleVisible{ get{ int n=0;
    foreach(var p in people) if(p.go&&p.go.activeInHierarchy)n++;
    return n; } }
  class Person{ public GameObject go; public float ph; public Vector3 home;
   public float yaw; public int kind; } // 0 stand 1 walkX 2 walkZ
  readonly List<Person> people=new List<Person>();
  readonly List<Transform> waves=new List<Transform>();
  readonly List<Light> lamps=new List<Light>();
  readonly List<(Transform t,float speed,float lane)> traffic=
    new List<(Transform,float,float)>();
  GameObject root,staticRoot,peopleRoot,seaRoot,carsRoot;
  GameObject panel,pill,flashGo;
  Transform tram;
  Text statsText,titleText,pillTitle,pillBody,tramBtnText,libBtnText;
  float visT,panelT,pillT,photoCooldown,flashT,timeAcc;
  float tramT,tramFromX,tramToX,boardFromX,camT;
  int tramFrom,tramDest,camView;
  bool visible,bellRung;
  static readonly Color Navy=new Color(.07f,.13f,.28f),
   Orange=new Color(.96f,.45f,.08f), Cream=new Color(.96f,.92f,.82f),
   White=new Color(.97f,.95f,.90f), Gold=new Color(.88f,.66f,.20f),
   Glow=new Color(1f,.78f,.38f), Red=new Color(.72f,.16f,.20f),
   Wood=new Color(.45f,.32f,.20f), WoodD=new Color(.33f,.22f,.14f),
   Steel=new Color(.55f,.58f,.62f), Dark=new Color(.13f,.13f,.16f),
   Pink=new Color(.92f,.35f,.58f), Sky=new Color(.35f,.65f,.95f),
   Teal=new Color(.05f,.45f,.46f), TealD=new Color(.04f,.32f,.34f),
   Turq=new Color(.10f,.72f,.74f), Sea=new Color(.05f,.42f,.62f),
   SeaDeep=new Color(.03f,.28f,.50f), Foam=new Color(.92f,.97f,.96f),
   Sand=new Color(.82f,.70f,.48f), SandL=new Color(.90f,.79f,.56f),
   Asphalt=new Color(.23f,.23f,.25f), PalmG=new Color(.20f,.48f,.22f),
   PalmD=new Color(.14f,.36f,.17f), Glass=new Color(.35f,.62f,.78f),
   Stone=new Color(.76f,.68f,.54f), StoneD=new Color(.62f,.54f,.42f),
   TramBlue=new Color(.08f,.32f,.62f), Yellow=new Color(.96f,.78f,.18f),
   Purple=new Color(.48f,.25f,.72f), Green=new Color(.16f,.55f,.30f),
   BookR=new Color(.62f,.18f,.16f), BookB=new Color(.16f,.30f,.62f),
   BookG=new Color(.18f,.48f,.28f), BookY=new Color(.85f,.62f,.16f);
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
   var g=Box("AlexBeam",mid,new Vector3(thick,thick,len),c,parent,glow);
   if(len>0.01f)g.transform.localRotation=
     Quaternion.LookRotation(dir.normalized); }
  void Sign(Transform parent,string text,Vector3 p,float rotY,
      float h,float w)=>CityGenerator.SignText(parent,text,p,rotY,h,w);
  void Point(Vector3 at,string prompt,System.Action use){
   var go=new GameObject("AlexInteract");
   go.transform.SetParent(transform,false); go.transform.position=at;
   var ip=go.AddComponent<InteractPoint>();
   ip.prompt=prompt; ip.onUse=use; ip.player=player;
   ip.needsOnFoot=true; }
  void Awake(){ I=this; }
  void Start(){ var rngState=Random.state;
   SaveSystem.EnsureLoaded();
   root=new GameObject("AlexandriaRoot");
   root.transform.SetParent(transform,false);
   staticRoot=new GameObject("AlexStatic");
   staticRoot.transform.SetParent(root.transform,false);
   seaRoot=new GameObject("AlexSea");
   seaRoot.transform.SetParent(root.transform,false);
   carsRoot=new GameObject("AlexParkedCars");
   carsRoot.transform.SetParent(root.transform,false);
   BuildHighway(); BuildGrounds(); BuildCorniche(); BuildLibrary();
   BuildCitadel(); BuildFishMarket(); BuildBlocks(); BuildParking();
   BuildTram(); BuildSea(); BuildPeople(); BuildTraffic(); BuildUI();
   StaticCombiner.Combine(staticRoot.transform,"P272AlexStatic",
     tr=>tr.name=="SignText"||tr.name=="AlexLamp");
   StaticCombiner.Combine(carsRoot.transform,"P272AlexCars",tr=>false);
   StaticCombiner.Combine(seaRoot.transform,"P272AlexSea",
     tr=>tr.name.Contains("Wave"));
   Point(Gate+new Vector3(0f,0f,4f),"إسكندرية 🚋",Open);
   for(int i=0;i<3;i++){ int st=i;
     Point(new Vector3(StationX[i],0f,TramZ-4.5f),
       $"اركب الترام من {StationName[i]} ({TramFare} ج.م) 🚋",
       ()=>StartTram(st)); }
   Point(LibraryDoor,"ادخل مكتبة الإسكندرية 📚",()=>EnterLibrary());
   Point(LibraryDesk+new Vector3(0f,0f,3f),
     "اقرأ كتاب في قاعة المطالعة 📖",()=>ReadBook());
   Point(LibraryPos+new Vector3(0f,0f,-14f),
     "اخرج من المكتبة للكورنيش 📚",()=>ExitLibrary());
   Point(CitadelView,
     $"صوّر عند قلعة قايتباي (+{PhotoPay} ج.م) 📸",()=>TakeCitadelPhoto());
   Point(FishMarketPos+new Vector3(0f,0f,10f),
     $"كل أكلة سمك إسكندراني ({SeafoodPrice} ج.م) 🦐",()=>BuySeafood());
   SetVisible(false);
   Random.state=rngState; }
  public void SetVisible(bool on){ visible=on;
   if(root)root.SetActive(on);
   if(peopleRoot)peopleRoot.SetActive(on); }
  // ---- coastal highway: corniche district -> west -> north -> gate ----
  void BuildHighway(){ var t=staticRoot.transform;
   Box("AlexDesertWest",new Vector3(-351f,-0.3f,312f),
     new Vector3(260f,0.55f,46f),Sand,t);
   Box("AlexDesertNorth",new Vector3(-468f,-0.3f,377f),
     new Vector3(46f,0.55f,140f),Sand,t);
   Box("AlexHighwayWest",new Vector3(-351f,0.06f,312f),
     new Vector3(246f,0.05f,14f),Asphalt,t);
   for(float x=-462f;x<-240f;x+=8f)
     Box("AlexRoadDash",new Vector3(x,0.11f,312f),
       new Vector3(3.4f,0.02f,0.3f),Cream,t);
   foreach(float dz in new[]{-6.5f,6.5f})
     Box("AlexRoadEdge",new Vector3(-351f,0.1f,312f+dz),
       new Vector3(246f,0.02f,0.3f),Gold,t);
   Box("AlexHighwayNorth",new Vector3(-468f,0.06f,377f),
     new Vector3(14f,0.05f,142f),Asphalt,t);
   for(float z=320f;z<442f;z+=8f)
     Box("AlexRoadDash",new Vector3(-468f,0.11f,z),
       new Vector3(0.3f,0.02f,3.4f),Cream,t);
   foreach(float dx in new[]{-6.5f,6.5f})
     Box("AlexRoadEdge",new Vector3(-468f+dx,0.1f,377f),
       new Vector3(0.3f,0.02f,142f),Gold,t);
   foreach(var (sx,sz,ry) in new[]{(-262f,321f,180f),(-430f,303f,0f)}){
     Box("AlexDirBoard",new Vector3(sx,3.4f,sz),
       new Vector3(11f,1.9f,0.3f),TramBlue,t,true);
     Sign(t,"إسكندرية 🚋",new Vector3(sx,3.4f,sz+(ry==0f?-0.22f:0.22f)),
       ry,0.72f,10.2f);
     Cyl("AlexDirPost",new Vector3(sx,1.5f,sz),0.2f,3f,Steel,t); }
   Box("AlexDirBoardN",new Vector3(-477f,3.4f,356f),
     new Vector3(0.3f,1.9f,11f),TramBlue,t,true);
   Sign(t,"إسكندرية 🚋",new Vector3(-477.22f,3.4f,356f),90f,0.72f,10.2f);
   Sign(t,"إسكندرية 🚋",new Vector3(-476.78f,3.4f,356f),-90f,0.72f,10.2f);
   Cyl("AlexDirPost",new Vector3(-477f,1.5f,356f),0.2f,3f,Steel,t);
   for(int i=0;i<8;i++){ float x=-252f-i*28f;
     Cyl("AlexRoadLamp",new Vector3(x,3.6f,320.5f),0.2f,7.2f,Steel,t,true);
     Sph("AlexLampGlobe",new Vector3(x,7.4f,320.5f),
       Vector3.one*0.55f,Glow,t,true); }
   for(int i=0;i<5;i++){ float z=332f+i*24f;
     Cyl("AlexRoadLamp",new Vector3(-459.5f,3.6f,z),0.2f,7.2f,Steel,t,true);
     Sph("AlexLampGlobe",new Vector3(-459.5f,7.4f,z),
       Vector3.one*0.55f,Glow,t,true); }
   foreach(var p in new[]{new Vector3(-292f,0f,298f),
       new Vector3(-368f,0f,326f),new Vector3(-436f,0f,297f),
       new Vector3(-482f,0f,344f),new Vector3(-454f,0f,396f)})
     Palm(p,7.5f,0.7f);
   for(int i=0;i<10;i++){
     float x=-258f-i*20f, z=i%2==0?296f:328f;
     Sph("AlexDesertRock",new Vector3(x,0.35f,z),
       new Vector3(1.6f+(i%3)*0.7f,0.9f,1.3f),StoneD,t); } }
  void Palm(Vector3 p,float h,float lean){ var t=staticRoot.transform;
   Beam(t,p,p+new Vector3(lean,h,0f),0.42f,WoodD);
   Vector3 top=p+new Vector3(lean,h,0f);
   for(int i=0;i<7;i++){ float a=i/7f*Mathf.PI*2f;
     Beam(t,top+Vector3.up*0.25f,
       top+new Vector3(Mathf.Cos(a)*3.4f,-0.9f,Mathf.Sin(a)*3.4f),
       0.24f,i%2==0?PalmG:PalmD); }
   Sph("AlexPalmDates",top+new Vector3(0.45f,-0.6f,0.3f),
     Vector3.one*0.7f,Orange,t); }
  void BuildGrounds(){ var t=staticRoot.transform;
   Box("AlexGround",new Vector3(-468f,-0.3f,428f),
     new Vector3(300f,0.55f,150f),SandL,t);
   Box("AlexPlaza",new Vector3(-468f,0.04f,418f),
     new Vector3(34f,0.08f,44f),Cream,t);
   for(int i=0;i<5;i++)
     Box("AlexPlazaBand",new Vector3(-468f,0.09f,402f+i*8f),
       new Vector3(34f,0.02f,0.9f),TramBlue,t);
   // gate arch over the highway where it meets the corniche
   foreach(float dx in new[]{-8.5f,8.5f}){
     Box("AlexGatePost",new Vector3(-468f+dx,4.5f,428f),
       new Vector3(2.4f,9f,2.4f),White,t,false,true);
     Box("AlexGatePostTrim",new Vector3(-468f+dx,9.25f,428f),
       new Vector3(3f,0.5f,3f),TramBlue,t);
     Sph("AlexGateLamp",new Vector3(-468f+dx,9.9f,428f),
       Vector3.one*0.8f,Glow,t,true); }
   Box("AlexGateBoard",new Vector3(-468f,10.6f,428f),
     new Vector3(20f,2.8f,0.7f),TramBlue,t);
   Box("AlexGateTrim",new Vector3(-468f,12.15f,428f),
     new Vector3(20.6f,0.3f,0.9f),Gold,t,true);
   Sign(t,"إسكندرية 🚋",new Vector3(-468f,10.6f,427.58f),0f,1.6f,18f);
   Sign(t,"إسكندرية 🚋",new Vector3(-468f,10.6f,428.42f),180f,1.6f,18f);
   foreach(float dx in new[]{-13f,13f})
     Palm(new Vector3(-468f+dx,0f,428f),8.5f,0.8f); }
  void BuildCorniche(){ var t=staticRoot.transform;
   // corniche road (traffic) + south sidewalk
   Box("AlexCornicheRoad",new Vector3(-468f,0.06f,442f),
     new Vector3(264f,0.05f,12f),Asphalt,t);
   for(float x=-596f;x<-342f;x+=8f)
     Box("AlexCornicheDash",new Vector3(x,0.11f,442f),
       new Vector3(3.4f,0.02f,0.3f),Cream,t);
   foreach(float dz in new[]{-5.5f,5.5f})
     Box("AlexCornicheEdge",new Vector3(-468f,0.1f,442f+dz),
       new Vector3(264f,0.02f,0.3f),Gold,t);
   Box("AlexSouthSidewalk",new Vector3(-468f,0.09f,433f),
     new Vector3(264f,0.12f,5f),Cream,t);
   // tram track bed + twin rails + sleepers + catenary poles/wire
   Box("AlexTramBed",new Vector3(-468f,0.08f,TramZ),
     new Vector3(248f,0.1f,5.4f),StoneD,t);
   foreach(float dz in new[]{-0.8f,0.8f})
     Box("AlexTramRail",new Vector3(-468f,0.2f,TramZ+dz),
       new Vector3(248f,0.14f,0.16f),Steel,t,true);
   for(float x=-590f;x<-346f;x+=4f)
     Box("AlexTramSleeper",new Vector3(x,0.14f,TramZ),
       new Vector3(0.7f,0.06f,3.2f),WoodD,t);
   for(int i=0;i<9;i++){ float x=-588f+i*30f;
     Cyl("AlexCatenaryPole",new Vector3(x,3.4f,TramZ-3.4f),
       0.18f,6.8f,Steel,t);
     Beam(t,new Vector3(x,6.7f,TramZ-3.4f),
       new Vector3(x,6.7f,TramZ+0.6f),0.12f,Steel); }
   Beam(t,new Vector3(-592f,6.55f,TramZ),new Vector3(-344f,6.55f,TramZ),
     0.07f,Dark);
   // stations: platform, shelter, sign, bench
   for(int i=0;i<3;i++){ float x=StationX[i];
     Box("AlexStationPlatform",new Vector3(x,0.28f,TramZ-4.6f),
       new Vector3(30f,0.5f,3.6f),Stone,t,false,true);
     Box("AlexStationEdge",new Vector3(x,0.55f,TramZ-3f),
       new Vector3(30f,0.06f,0.5f),Yellow,t);
     foreach(float dx in new[]{-9f,0f,9f})
       Cyl("AlexShelterPost",new Vector3(x+dx,2.1f,TramZ-5.9f),
         0.16f,4.2f,TramBlue,t);
     Box("AlexShelterRoof",new Vector3(x,4.35f,TramZ-5.2f),
       new Vector3(24f,0.3f,3.4f),TramBlue,t);
     Box("AlexShelterGlass",new Vector3(x,2.1f,TramZ-6.1f),
       new Vector3(22f,3.2f,0.14f),Teal,t);
     Box("AlexStationBench",new Vector3(x,0.95f,TramZ-5.6f),
       new Vector3(7f,0.22f,0.9f),Wood,t);
     Box("AlexStationSignBoard",new Vector3(x,5.5f,TramZ-5.2f),
       new Vector3(17f,1.7f,0.3f),Navy,t,true);
     Sign(t,"ترام "+StationName[i]+" 🚋",
       new Vector3(x,5.5f,TramZ-5.42f),0f,0.85f,16f);
     Sign(t,"ترام "+StationName[i]+" 🚋",
       new Vector3(x,5.5f,TramZ-4.98f),180f,0.85f,16f); }
   // promenade: paving, sea railing, palms, benches, lamps
   Box("AlexPromenade",new Vector3(-468f,0.07f,476f),
     new Vector3(264f,0.1f,22f),new Color(.88f,.80f,.64f),t);
   for(int i=0;i<13;i++)
     Box("AlexPromenadeBand",new Vector3(-588f+i*20f,0.13f,476f),
       new Vector3(1f,0.02f,22f),Teal,t);
   Box("AlexSeaWall",new Vector3(-468f,0.5f,487.5f),
     new Vector3(264f,1f,1.2f),StoneD,t,false,true);
   Beam(t,new Vector3(-598f,1.65f,487f),new Vector3(-338f,1.65f,487f),
     0.1f,Teal);
   Beam(t,new Vector3(-598f,1.15f,487f),new Vector3(-338f,1.15f,487f),
     0.08f,Teal);
   for(float x=-596f;x<-340f;x+=8f)
     Cyl("AlexRailPost",new Vector3(x,1.15f,487f),0.09f,1.3f,Teal,t);
   for(int i=0;i<11;i++){ float x=-584f+i*23f;
     if(Mathf.Abs(x+468f)>16f)Palm(new Vector3(x,0f,470f),8.2f,0.8f);
     Box("AlexBench",new Vector3(x+6f,0.55f,482f),
       new Vector3(3.6f,0.24f,1f),Wood,t);
     Box("AlexBenchBack",new Vector3(x+6f,1.05f,481.4f),
       new Vector3(3.6f,0.8f,0.18f),WoodD,t);
     Cyl("AlexPromLampPost",new Vector3(x+11f,2.6f,484f),
       0.14f,5.2f,Steel,t);
     Sph("AlexPromLamp",new Vector3(x+11f,5.45f,484f),
       Vector3.one*0.55f,Glow,t,true); }
   AddLamp(new Vector3(-468f,7f,462f),new Color(1f,.85f,.6f),18f,36f);
   AddLamp(new Vector3(-548f,7f,430f),new Color(1f,.85f,.6f),16f,32f);
   AddLamp(new Vector3(-384f,7f,470f),new Color(1f,.8f,.55f),16f,32f); }
  void AddLamp(Vector3 p,Color c,float intensity,float range){
   var go=new GameObject("AlexLamp");
   go.transform.SetParent(staticRoot.transform,false);
   go.transform.localPosition=p;
   var li=go.AddComponent<Light>();
   li.type=LightType.Point; li.color=c;
   li.intensity=intensity; li.range=range; li.shadows=LightShadows.None;
   lamps.Add(li); }
  void BuildLibrary(){ var t=staticRoot.transform; var c=LibraryPos;
   // Bibliotheca Alexandrina: slanted disc roof over a glass hall,
   // granite wall with carved bands, walk-in reading hall inside.
   Box("AlexLibraryFloor",c+new Vector3(0f,0.15f,0f),
     new Vector3(66f,0.3f,40f),Cream,t,false,true);
   // south granite wall + side walls (colliders), north glass front
   // with a real door gap at the centre
   Box("AlexLibraryWallS",c+new Vector3(0f,5f,-19f),
     new Vector3(66f,10f,1.2f),Stone,t,false,true);
   foreach(float dx in new[]{-32.4f,32.4f})
     Box("AlexLibraryWallSide",c+new Vector3(dx,5f,0f),
       new Vector3(1.2f,10f,40f),Stone,t,false,true);
   foreach(float dx in new[]{-18f,18f}){
     Box("AlexLibraryGlass",c+new Vector3(dx,4.6f,19f),
       new Vector3(28f,9.2f,0.5f),Glass,t,false,true);
     for(int i=0;i<6;i++)
       Box("AlexLibraryMullion",c+new Vector3(dx-12.5f+i*5f,4.6f,19.3f),
         new Vector3(0.35f,9.2f,0.3f),Steel,t); }
   Box("AlexLibraryDoorLintel",c+new Vector3(0f,8.2f,19f),
     new Vector3(9f,3.6f,0.6f),Stone,t,false,true);
   foreach(float dx in new[]{-4.2f,4.2f})
     Box("AlexLibraryDoorPost",c+new Vector3(dx,3.2f,19f),
       new Vector3(0.8f,6.4f,0.8f),Gold,t,true,true);
   // carved granite bands on the south wall (letters band)
   for(int r=0;r<3;r++)
     Box("AlexLibraryCarveBand",c+new Vector3(0f,2.6f+r*2.8f,-19.7f),
       new Vector3(60f,1.5f,0.25f),r%2==0?StoneD:Teal,t);
   for(int i=0;i<12;i++)
     Box("AlexLibraryGlyph",c+new Vector3(-27.5f+i*5f,5.4f,-19.9f),
       new Vector3(2.2f,1.1f,0.2f),Gold,t,true);
   // slanted disc roof + rim + skylight strips
   var disc=Cyl("AlexLibraryDisc",c+new Vector3(0f,12.6f,-2f),
     72f,2.2f,new Color(.62f,.70f,.78f),t);
   disc.transform.localRotation=Quaternion.Euler(7f,0f,0f);
   disc.transform.localScale=new Vector3(72f,1.1f,52f);
   var rim=Cyl("AlexLibraryRim",c+new Vector3(0f,11.4f,-2f),
     74f,0.7f,TramBlue,t,true);
   rim.transform.localRotation=Quaternion.Euler(7f,0f,0f);
   rim.transform.localScale=new Vector3(74f,0.35f,54f);
   for(int i=0;i<7;i++){
     var sky=Box("AlexLibrarySkylight",
       c+new Vector3(-27f+i*9f,13.6f,-4f),
       new Vector3(4.5f,0.3f,30f),Glass,t,true);
     sky.transform.localRotation=Quaternion.Euler(7f,0f,0f); }
   Box("AlexLibrarySignBoard",c+new Vector3(0f,10.6f,20.5f),
     new Vector3(34f,2.4f,0.5f),Navy,t,true);
   Sign(t,"مكتبة الإسكندرية 📚",c+new Vector3(0f,10.6f,20.82f),
     180f,1.25f,32f);
   Sign(t,"مكتبة الإسكندرية 📚",c+new Vector3(0f,10.6f,20.18f),
     0f,1.25f,32f);
   foreach(float dx in new[]{-14f,14f})
     Cyl("AlexLibrarySignPost",c+new Vector3(dx,5f,20.5f),
       0.22f,10f,Steel,t);
   // reading hall interior: shelf rows with coloured books, desks
   // with lamps, central info desk, tiered steps at the back
   Color[] bookCols={BookR,BookB,BookG,BookY,Purple,Teal};
   for(int row=0;row<3;row++){
     float z=-12f+row*8f;
     for(int s=0;s<4;s++){ float x=-24f+s*16f;
       if(row==2&&s==1)continue; // keep the door axis clear
       Box("AlexShelf",c+new Vector3(x,2.2f,z),
         new Vector3(11f,4.4f,1.1f),WoodD,t,false,true);
       for(int lvl=0;lvl<3;lvl++)
         for(int b=0;b<7;b++)
           Box("AlexBook",c+new Vector3(x-4.5f+b*1.5f,
             1.1f+lvl*1.45f,z+0.62f),
             new Vector3(1.05f,1.25f,0.22f),
             bookCols[(row+s+lvl+b)%6],t);
       ShelfCount++; } }
   for(int i=0;i<6;i++){
     float x=-25f+(i%3)*25f, z=8f+(i/3)*7f;
     Box("AlexDesk",c+new Vector3(x,0.95f,z),
       new Vector3(9f,0.3f,2.6f),Wood,t,false,true);
     foreach(float dx in new[]{-4f,4f})
       Box("AlexDeskLeg",c+new Vector3(x+dx,0.45f,z),
         new Vector3(0.4f,0.9f,2.2f),WoodD,t);
     for(int k=0;k<3;k++){
       Cyl("AlexDeskLampPost",c+new Vector3(x-3f+k*3f,1.5f,z),
         0.08f,0.9f,Steel,t);
       Sph("AlexDeskLamp",c+new Vector3(x-3f+k*3f,2f,z),
         Vector3.one*0.34f,Glow,t,true);
       Box("AlexOpenBook",c+new Vector3(x-3f+k*3f,1.16f,z+0.8f),
         new Vector3(1.1f,0.1f,0.8f),White,t);
       Box("AlexChair",c+new Vector3(x-3f+k*3f,0.55f,z+2f),
         new Vector3(0.9f,1.1f,0.9f),Teal,t); }
     DeskCount++; }
   Box("AlexInfoDesk",c+new Vector3(0f,1f,2f),
     new Vector3(10f,2f,3f),TramBlue,t,false,true);
   Box("AlexInfoDeskTop",c+new Vector3(0f,2.1f,2f),
     new Vector3(10.6f,0.25f,3.6f),Gold,t,true);
   Box("AlexInfoSignBoard",c+new Vector3(0f,3.4f,2f),
     new Vector3(10f,1.5f,0.3f),Navy,t,true);
   Sign(t,"قاعة المطالعة 📖",c+new Vector3(0f,3.4f,2.22f),180f,0.8f,9f);
   Sign(t,"قاعة المطالعة 📖",c+new Vector3(0f,3.4f,1.78f),0f,0.8f,9f);
   for(int i=0;i<3;i++)
     Box("AlexLibraryStep",c+new Vector3(0f,0.4f+i*0.8f,-16.5f+i*1.6f),
       new Vector3(40f-i*8f,0.8f,3.2f),Stone,t,false,true);
   foreach(float dx in new[]{-26f,26f})
     Palm(c+new Vector3(dx,0f,26f),8f,0.7f);
   AddLamp(c+new Vector3(0f,8.5f,0f),new Color(1f,.9f,.7f),22f,44f); }
  void BuildCitadel(){ var t=staticRoot.transform; var c=CitadelPos;
   // causeway from the promenade out to the fortress peninsula
   Box("AlexCitadelCauseway",new Vector3(-378f,0.35f,492f),
     new Vector3(14f,0.7f,16f),Stone,t,false,true);
   Cyl("AlexCitadelRock",c+new Vector3(0f,-0.4f,2f),52f,1.6f,StoneD,t);
   // curtain walls with crenellations + corner towers
   foreach(var (wx,wz,sx,sz) in new[]{
       (0f,-13f,40f,2.4f),(0f,15f,40f,2.4f),
       (-19f,1f,2.4f,30f),(19f,1f,2.4f,30f)}){
     Box("AlexCitadelWall",c+new Vector3(wx,4f,wz),
       new Vector3(sx,8f,sz),Stone,t,false,true);
     int n=(int)(Mathf.Max(sx,sz)/3.4f);
     for(int i=0;i<n;i++){
       float f=-0.5f+(i+0.5f)/n;
       Box("AlexCitadelMerlon",
         c+new Vector3(wx+(sx>sz?f*sx:0f),8.55f,
           wz+(sz>sx?f*sz:0f)),
         new Vector3(sx>sz?1.8f:2.6f,1.1f,sz>sx?1.8f:2.6f),StoneD,t); } }
   foreach(float dx in new[]{-19f,19f})
     foreach(float dz in new[]{-13f,15f}){
       Cyl("AlexCitadelTower",c+new Vector3(dx,6f,dz),7f,12f,Stone,t);
       Cyl("AlexCitadelTowerTop",c+new Vector3(dx,12.4f,dz),
         8.2f,0.9f,StoneD,t);
       Box("AlexCitadelTowerWindow",c+new Vector3(dx,9f,dz-3.55f),
         new Vector3(1.1f,1.8f,0.25f),Dark,t,true); }
   // central keep with dome + flag, gate arch on the causeway side
   Box("AlexCitadelKeep",c+new Vector3(0f,8f,2f),
     new Vector3(18f,16f,16f),new Color(.80f,.72f,.58f),t,false,true);
   for(int f=0;f<3;f++)
     for(int i=0;i<4;i++)
       Box("AlexCitadelKeepWindow",
         c+new Vector3(-6.6f+i*4.4f,4.5f+f*4.4f,-6.15f),
         new Vector3(1.7f,2.6f,0.25f),Glass,t,true);
   Box("AlexCitadelKeepTrim",c+new Vector3(0f,16.4f,2f),
     new Vector3(19.4f,0.8f,17.4f),StoneD,t);
   Sph("AlexCitadelDome",c+new Vector3(0f,17.6f,2f),
     new Vector3(9f,5.4f,9f),Teal,t);
   Cyl("AlexCitadelFlagPole",c+new Vector3(0f,22f,2f),0.14f,5f,Steel,t);
   Box("AlexCitadelFlag",c+new Vector3(1.5f,23.6f,2f),
     new Vector3(3f,1.5f,0.1f),Red,t);
   Box("AlexCitadelFlagBand",c+new Vector3(1.5f,23.6f,2.08f),
     new Vector3(3f,0.5f,0.06f),White,t);
   foreach(float dx in new[]{-3.6f,3.6f})
     Box("AlexCitadelGatePost",c+new Vector3(dx,3.4f,-13f),
       new Vector3(1.8f,6.8f,2.8f),StoneD,t,false,true);
   Box("AlexCitadelGateArch",c+new Vector3(0f,7.4f,-13f),
     new Vector3(10f,1.8f,2.8f),StoneD,t);
   Box("AlexCitadelSignBoard",c+new Vector3(0f,9.8f,-14.6f),
     new Vector3(20f,2.2f,0.5f),Navy,t,true);
   Sign(t,"قلعة قايتباي 🏰",c+new Vector3(0f,9.8f,-14.92f),0f,1.15f,18.5f);
   Sign(t,"قلعة قايتباي 🏰",c+new Vector3(0f,9.8f,-14.28f),180f,1.15f,18.5f);
   // viewpoint deck on the causeway + telescope + benches
   Cyl("AlexCitadelViewDeck",CitadelView+Vector3.up*0.55f,
     13f,0.5f,WoodD,t);
   foreach(float dx in new[]{-3f,3f}){
     Box("AlexCitadelBench",CitadelView+new Vector3(dx,1.15f,2.6f),
       new Vector3(3.4f,0.24f,1f),Teal,t); }
   Beam(t,CitadelView+new Vector3(0f,1.9f,0f),
     CitadelView+new Vector3(0f,2.7f,2.2f),0.32f,Gold,true);
   Cyl("AlexCitadelScopePost",CitadelView+Vector3.up*1.3f,
     0.2f,1.6f,Steel,t);
   Box("AlexCitadelViewSign",CitadelView+new Vector3(-6.5f,2.6f,0f),
     new Vector3(0.3f,1.5f,8f),TramBlue,t,true);
   Sign(t,"نقطة تصوير القلعة 📸",
     CitadelView+new Vector3(-6.72f,2.6f,0f),90f,0.65f,7.4f);
   Sign(t,"نقطة تصوير القلعة 📸",
     CitadelView+new Vector3(-6.28f,2.6f,0f),-90f,0.65f,7.4f);
   AddLamp(c+new Vector3(0f,14f,-8f),new Color(1f,.8f,.5f),18f,38f); }
  void BuildFishMarket(){ var t=staticRoot.transform; var c=FishMarketPos;
   Box("AlexFishMarketBody",c+new Vector3(0f,3.4f,0f),
     new Vector3(34f,6.8f,20f),Cream,t,false,true);
   Box("AlexFishMarketRoof",c+new Vector3(0f,7.1f,0f),
     new Vector3(36f,0.6f,22f),Teal,t);
   Box("AlexFishMarketTrim",c+new Vector3(0f,7.55f,0f),
     new Vector3(36.4f,0.3f,22.4f),Gold,t,true);
   Box("AlexFishMarketGlass",c+new Vector3(0f,2.8f,10.1f),
     new Vector3(28f,4.2f,0.3f),Glass,t);
   Box("AlexFishMarketSignBoard",c+new Vector3(0f,9.2f,0f),
     new Vector3(0.6f,2.4f,26f),Navy,t,true);
   Sign(t,"سوق السمك 🦐",c+new Vector3(0.42f,9.2f,0f),-90f,1.45f,23f);
   Sign(t,"سوق السمك 🦐",c+new Vector3(-0.42f,9.2f,0f),90f,1.45f,23f);
   Sign(t,"سوق السمك 🦐",c+new Vector3(0f,5.9f,10.35f),180f,1.1f,20f);
   // stalls with ice beds, fish, shrimp crates in front
   Color[] sc={Pink,Sky,Yellow,Teal,Orange,Purple};
   for(int i=0;i<6;i++){
     float x=-417.5f+(i%3)*10.5f, z=416.5f;
     Box("AlexFishStall",new Vector3(x,0.8f,z),
       new Vector3(7.5f,1.6f,3.4f),Wood,t,false,true);
     Box("AlexFishIce",new Vector3(x,1.72f,z),
       new Vector3(7.1f,0.25f,3f),Foam,t,true);
     for(int k=0;k<4;k++)
       Sph("AlexFish",new Vector3(x-2.6f+k*1.7f,1.98f,z-0.6f+(k%2)*1.2f),
         new Vector3(1.25f,0.3f,0.45f),
         new Color(.72f,.78f,.84f),t,true);
     for(int k=0;k<3;k++)
       Sph("AlexShrimp",new Vector3(x-1.8f+k*1.8f,1.95f,z+1.05f),
         Vector3.one*0.42f,Orange,t,true);
     foreach(float dx in new[]{-3.4f,3.4f})
       Cyl("AlexFishStallPost",new Vector3(x+dx,2.4f,z-1.4f),
         0.12f,4.8f,WoodD,t);
     var awn=Box("AlexFishAwning",new Vector3(x,4.7f,z),
       new Vector3(8.4f,0.22f,4.6f),sc[i],t);
     awn.transform.localRotation=Quaternion.Euler(10f,0f,0f);
     Box("AlexFishCrate",new Vector3(x+4.6f,0.55f,z+1.6f),
       new Vector3(2.2f,1.1f,2.2f),i%2==0?Wood:Teal,t); }
   Box("AlexFishMenuBoard",c+new Vector3(14f,1.7f,12f),
     new Vector3(0.25f,2.6f,4f),Navy,t);
   Sign(t,"جمبري وسمك اليوم 🐟",c+new Vector3(14.2f,1.9f,12f),
     -90f,0.55f,3.7f);
   foreach(var p in new[]{new Vector3(-448f,0f,418f),
       new Vector3(-408f,0f,418f)}) Palm(p,7.6f,-0.6f);
   AddLamp(c+new Vector3(0f,6f,14f),new Color(1f,.8f,.55f),15f,30f); }
  void CornicheBlock(float x,float w,int floors,Color body,
      string sign,Color awning){
   var t=staticRoot.transform; float z=404f;
   Box("AlexBlockBody",new Vector3(x,floors*1.6f,z),
     new Vector3(w,floors*3.2f,20f),body,t,false,true);
   Box("AlexBlockRoof",new Vector3(x,floors*3.2f+0.35f,z),
     new Vector3(w+1.4f,0.7f,21.4f),TealD,t);
   Box("AlexBlockBase",new Vector3(x,0.8f,z),
     new Vector3(w+1f,1.6f,21f),StoneD,t);
   int cols=Mathf.Max(3,(int)(w/6f));
   for(int f=0;f<floors;f++){ float y=3.6f+f*3.2f;
     Box("AlexBlockBand",new Vector3(x,y-1.5f,z+10.15f),
       new Vector3(w+0.3f,0.35f,0.3f),Cream,t);
     for(int i=0;i<cols;i++){
       float wx=x-w/2f+(i+0.5f)*(w/cols);
       Box("AlexBlockWindow",new Vector3(wx,y,z+10.1f),
         new Vector3(2.6f,2f,0.2f),Glass,t,f==0);
       Box("AlexBlockBalcony",new Vector3(wx,y-1.25f,z+10.9f),
         new Vector3(3.4f,0.24f,1.7f),Cream,t);
       Box("AlexBlockRail",new Vector3(wx,y-0.65f,z+11.7f),
         new Vector3(3.4f,1f,0.14f),Teal,t);
       if((f+i)%3==0)
         Box("AlexBlockAc",new Vector3(wx+1.7f,y-0.9f,z+10.5f),
           new Vector3(0.8f,0.7f,0.7f),Steel,t); } }
   // cafe/restaurant ground floor: glass, awning, sign, tables
   Box("AlexCafeGlass",new Vector3(x,1.9f,z+10.15f),
     new Vector3(w-6f,3.4f,0.3f),Glass,t,true);
   var awn=Box("AlexCafeAwning",new Vector3(x,3.9f,z+12.4f),
     new Vector3(w-4f,0.24f,4.6f),awning,t);
   awn.transform.localRotation=Quaternion.Euler(14f,0f,0f);
   Box("AlexCafeSignBoard",new Vector3(x,5.1f,z+10.4f),
     new Vector3(Mathf.Min(w-2f,26f),1.7f,0.35f),Navy,t,true);
   Sign(t,sign,new Vector3(x,5.1f,z+10.65f),180f,0.85f,
     Mathf.Min(w-4f,24f));
   for(int i=0;i<3;i++){
     float tx=x-w/2f+5f+i*(w-10f)/2f;
     Cyl("AlexCafeTable",new Vector3(tx,0.95f,z+15.5f),
       1.9f,0.14f,White,t);
     Cyl("AlexCafeTableLeg",new Vector3(tx,0.5f,z+15.5f),
       0.16f,0.95f,Steel,t);
     Cyl("AlexCafeUmbrellaPole",new Vector3(tx,1.9f,z+15.5f),
       0.1f,2.6f,WoodD,t);
     var um=Cyl("AlexCafeUmbrella",new Vector3(tx,3.3f,z+15.5f),
       3.4f,0.5f,awning,t);
     um.transform.localScale=new Vector3(3.4f,0.26f,3.4f); } }
  void BuildBlocks(){
   CornicheBlock(-500f,30f,5,White,"مطعم جمبري الكورنيش 🦐",Pink);
   CornicheBlock(-382f,28f,6,new Color(.92f,.86f,.74f),
     "كافيه قايتباي ☕",Teal);
   CornicheBlock(-592f,24f,4,new Color(.88f,.90f,.92f),
     "فندق البحر المتوسط",Sky);
   CornicheBlock(-344f,22f,5,White,"كافيه ستانلي ☕",Orange); }
  void BuildParking(){ var t=staticRoot.transform;
   // marked asphalt bays south of the corniche sidewalk (ready
   // cars inside the lines on asphalt, never on a sidewalk)
   Box("AlexParkingApron",new Vector3(-500f,0.055f,424f),
     new Vector3(150f,0.05f,11f),Asphalt,t);
   Box("AlexParkingApronE",new Vector3(-392f,0.055f,424f),
     new Vector3(56f,0.05f,11f),Asphalt,t);
   for(int i=0;i<21;i++)
     Box("AlexBayLine",new Vector3(-573f+i*7.3f,0.1f,424f),
       new Vector3(0.25f,0.02f,10.4f),Cream,t);
   for(int i=0;i<8;i++)
     Box("AlexBayLineE",new Vector3(-418f+i*7.3f,0.1f,424f),
       new Vector3(0.25f,0.02f,10.4f),Cream,t);
   Box("AlexParkingSignBoard",new Vector3(-500f,3.2f,430.2f),
     new Vector3(12f,1.7f,0.3f),Gold,t,true);
   Sign(t,"موقف الكورنيش",new Vector3(-500f,3.2f,430.55f),
     180f,0.65f,11f);
   Cyl("AlexParkingSignPost",new Vector3(-500f,1.5f,430.2f),
     0.18f,3f,Steel,t);
   string[] models={"CarSedan","Taxi","CarHatch","Microbus",
     "CarSUV","Taxi","CarSedan","CarHatch"};
   float[] xs={-569.4f,-554.8f,-525.6f,-511f,-496.4f,-481.8f,
     -404.4f,-389.8f};
   for(int i=0;i<models.Length;i++){
     var prefab=Resources.Load<GameObject>("Models/"+models[i]);
     if(!prefab) continue;
     var go=Object.Instantiate(prefab,carsRoot.transform);
     go.name="AlexParkedCar_"+models[i];
     var pos=new Vector3(xs[i],0f,424f);
     go.transform.localPosition=pos;
     go.transform.rotation=Quaternion.Euler(-90f,0f,0f);
     go.transform.localScale=Vector3.one*100f;
     foreach(var col in go.GetComponentsInChildren<Collider>()) Destroy(col);
     ParkedCarPositions.Add(pos); ParkedCars++; } }
  Transform TramCar(Transform parent,float offsetX,string name){
   var go=new GameObject(name);
   go.transform.SetParent(parent,false);
   go.transform.localPosition=new Vector3(offsetX,0f,0f);
   var s=go.transform;
   // Alexandria blue/white tram shell (primitive body: no tram
   // mesh exists in Assets; see header note)
   Box("AlexTramBody",new Vector3(0f,2.15f,0f),
     new Vector3(13f,2.9f,2.9f),White,s);
   Box("AlexTramSkirt",new Vector3(0f,0.75f,0f),
     new Vector3(13.2f,0.9f,3f),TramBlue,s);
   Box("AlexTramStripe",new Vector3(0f,1.55f,0f),
     new Vector3(13.15f,0.55f,3.02f),TramBlue,s,true);
   Box("AlexTramRoof",new Vector3(0f,3.85f,0f),
     new Vector3(12.6f,0.5f,2.7f),Steel,s);
   foreach(float dz in new[]{-1.48f,1.48f}){
     for(int i=0;i<5;i++)
       Box("AlexTramWindow",new Vector3(-5f+i*2.5f,2.75f,dz),
         new Vector3(1.9f,1.25f,0.1f),Glass,s,true);
     foreach(float dx in new[]{-6.1f,6.1f})
       Box("AlexTramDoor",new Vector3(dx,2f,dz),
         new Vector3(1.1f,2.7f,0.12f),Yellow,s); }
   foreach(float dx in new[]{-6.55f,6.55f}){
     Box("AlexTramCabGlass",new Vector3(dx,2.8f,0f),
       new Vector3(0.12f,1.4f,2.3f),Glass,s,true);
     Sph("AlexTramHeadlight",new Vector3(dx*1.01f,1.5f,0.85f),
       Vector3.one*0.34f,Glow,s,true);
     Sph("AlexTramHeadlight",new Vector3(dx*1.01f,1.5f,-0.85f),
       Vector3.one*0.34f,Glow,s,true); }
   Box("AlexTramDestBoard",new Vector3(0f,3.55f,1.52f),
     new Vector3(6.5f,0.75f,0.12f),Navy,s,true);
   Sign(s,"محطة الرمل 🚋",new Vector3(0f,3.55f,1.62f),180f,0.45f,6f);
   Box("AlexTramDestBoard",new Vector3(0f,3.55f,-1.52f),
     new Vector3(6.5f,0.75f,0.12f),Navy,s,true);
   Sign(s,"محطة الرمل 🚋",new Vector3(0f,3.55f,-1.62f),0f,0.45f,6f);
   // bogies + wheels on the rails, pantograph to the wire
   foreach(float dx in new[]{-4.4f,4.4f}){
     Box("AlexTramBogie",new Vector3(dx,0.42f,0f),
       new Vector3(2.6f,0.5f,2.2f),Dark,s);
     foreach(float wx in new[]{-0.85f,0.85f})
       foreach(float wz in new[]{-0.8f,0.8f}){
         var wh=Cyl("AlexTramWheel",new Vector3(dx+wx,0.42f,wz),
           0.84f,0.24f,Dark,s);
         wh.transform.localRotation=Quaternion.Euler(90f,0f,0f); } }
   Beam(s,new Vector3(-1.6f,4.1f,0f),new Vector3(0f,6.35f,0f),
     0.12f,Dark);
   Beam(s,new Vector3(1.6f,4.1f,0f),new Vector3(0f,6.35f,0f),
     0.12f,Dark);
   Box("AlexTramPantographBar",new Vector3(0f,6.45f,0f),
     new Vector3(0.3f,0.14f,2.2f),Steel,s);
   // interior seats visible at the doors
   for(int i=0;i<4;i++)
     Box("AlexTramSeat",new Vector3(-4.5f+i*3f,1.35f,-0.9f),
       new Vector3(1.7f,0.9f,0.7f),Teal,s);
   return s; }
  void BuildTram(){
   var go=new GameObject("AlexTram");
   go.transform.SetParent(root.transform,false);
   go.transform.localPosition=new Vector3(StationX[1],0f,TramZ);
   tram=go.transform;
   TramCar(tram,-7f,"AlexTramCar1");
   TramCar(tram,7f,"AlexTramCar2");
   Box("AlexTramCoupler",new Vector3(0f,1.1f,0f),
     new Vector3(1.4f,0.4f,1.2f),Dark,tram);
   StaticCombiner.Combine(tram,"P272Tram",
     tr=>tr.name=="SignText"); }
  void BuildSea(){ var t=seaRoot.transform;
   Box("AlexSea",new Vector3(-468f,-0.06f,566f),
     new Vector3(360f,0.12f,160f),Sea,t);
   Box("AlexSeaShallow",new Vector3(-468f,0f,500f),
     new Vector3(330f,0.1f,26f),Turq,t);
   Box("AlexSeaDeepBand",new Vector3(-468f,0.01f,612f),
     new Vector3(360f,0.1f,70f),SeaDeep,t);
   for(int row=0;row<2;row++)
     for(int i=0;i<3;i++){
       var w=Box("AlexWaveFoam",
         new Vector3(-570f+i*95f+(row%2)*30f,0.09f,492f+row*5f),
         new Vector3(38f,0.07f,0.8f),new Color(.78f,.93f,.92f),t);
       waves.Add(w.transform); }
   for(int i=0;i<9;i++){
     float x=-592f+i*31f;
     Sph("AlexSeaRock",new Vector3(x,-0.35f,493f+(i%3)*2.5f),
       new Vector3(3.2f,1.1f,2.4f),StoneD,t); }
   foreach(var (bx,bz,ry) in new[]{(-556f,548f,-20f),
       (-430f,572f,16f),(-352f,540f,30f)}){
     var boat=new GameObject("AlexSailboat");
     boat.transform.SetParent(t,false);
     boat.transform.localPosition=new Vector3(bx,0f,bz);
     boat.transform.localRotation=Quaternion.Euler(0f,ry,0f);
     var bs=boat.transform;
     Sph("AlexBoatHull",new Vector3(0f,0.5f,0f),
       new Vector3(1.9f,1f,6.4f),White,bs);
     Box("AlexBoatStripe",new Vector3(0f,0.75f,0f),
       new Vector3(1.95f,0.35f,5.6f),TramBlue,bs);
     Cyl("AlexBoatMast",new Vector3(0f,4.4f,0.4f),0.16f,8.4f,WoodD,bs);
     var sail=Box("AlexBoatSail",new Vector3(0f,4.6f,-0.9f),
       new Vector3(0.1f,6.6f,3.4f),Cream,bs);
     sail.transform.localRotation=Quaternion.Euler(0f,0f,4f);
     var jib=Box("AlexBoatJib",new Vector3(0f,3.8f,2f),
       new Vector3(0.1f,5f,2.2f),White,bs);
     jib.transform.localRotation=Quaternion.Euler(0f,0f,-5f); }
   flashGo=Sph("AlexPhotoFlash",Vector3.zero,Vector3.one*0.9f,White,
     transform,true);
   flashGo.transform.position=CitadelView+Vector3.up*3.2f;
   flashGo.SetActive(false); }
  // ---- people: ready models only ----
  Person MakePerson(string model,Vector3 pos,float yaw,bool female,int kind){
   var go=new GameObject("AlexPerson_"+model);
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
   peopleRoot=new GameObject("AlexPeople");
   peopleRoot.transform.SetParent(transform,false);
   string[] models={"PedCasual","PedWoman","PedHijab","PedHoodie",
     "PedBusiness","PedHijabGirl","PedGalabeya","PedAbaya"};
   for(int i=0;i<4;i++)
     MakePerson(models[i%8],new Vector3(-540f+i*44f,0.15f,478f),
       i%2==0?90f:-90f,i%3==0,1);
   MakePerson("PedWoman",new Vector3(-466f,0.6f,455.4f),180f,true,0);
   MakePerson("PedBusiness",new Vector3(-552f,0.6f,455.4f),180f,false,0);
   MakePerson("PedHijab",new Vector3(-546f,0.35f,410f),0f,true,2);
   MakePerson("PedHoodie",new Vector3(-556f,0.35f,396f),90f,false,0);
   MakePerson("PedGalabeya",new Vector3(-424f,0.1f,418f),180f,false,0);
   MakePerson("PedWorker",new Vector3(-436f,0.1f,418f),180f,false,0);
   MakePerson("PedCasual",new Vector3(-376f,0.85f,489f),0f,false,0);
   MakePerson("PedWoman",new Vector3(-382f,0.85f,487f),20f,true,0);
   MakePerson("PedBusiness",new Vector3(-502f,0.1f,421f),180f,false,0);
   MakePerson("PedHijabGirl",new Vector3(-384f,0.1f,421f),180f,true,0);
   MakePerson("PedCasual",new Vector3(-468f,0.15f,482f),0f,false,0); }
  void BuildTraffic(){
   // ready-model cars cruising the corniche road both ways,
   // wrapping at the district ends (never on the sidewalk)
   string[] models={"Taxi","CarSedan","CarHatch","Microbus"};
   for(int i=0;i<4;i++){
     var prefab=Resources.Load<GameObject>("Models/"+models[i]);
     if(!prefab)continue;
     var holder=new GameObject("AlexTrafficCar_"+models[i]);
     holder.transform.SetParent(root.transform,false);
     float lane=i%2==0?439f:445f;
     float x=-580f+i*62f;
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
  bool Busy=>TramRiding;
  bool ReadyOnFoot(){
   if(Busy){ Toast("استنى الترام يوصل الأول 🚋"); return false; }
   if(player&&player.Riding){
     Toast("انزل من الموتوسيكل الأول (F) 🏍️"); return false; }
   return true; }
  void LockPlayer(bool on){
   if(!player)return;
   player.enabled=!on;
   if(player.cc)player.cc.enabled=!on;
   if(!on&&player.Rig)player.Rig.Snap(); }
  void Bell(){
   if(AudioManager.I)AudioManager.I.PlayAt(TramPos,"offer_ping",0.85f,1.5f); }
  public bool StartTram(int from){
   if(!ReadyOnFoot())return false;
   if(from<0||from>2)from=1;
   if(!EconomySystem.Spend(TramFare)){
     Toast($"معكش {TramFare} ج.م لتذكرة الترام 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   tramFrom=from; tramDest=from<2?from+1:from-1;
   tramFromX=TramPos.x; tramToX=StationX[from];
   TramState="arriving"; tramT=0f; TramProgress=0f; camT=0f; camView=0;
   bellRung=false;
   LockPlayer(true);
   if(player)player.transform.position=
     new Vector3(StationX[from],0.9f,TramZ-4.6f);
   pillT=0f; UpdatePill(0f);
   Toast($"تذكرة ترام 🚋 -{TramFare} ج.م — الترام جاي على محطة {StationName[from]}");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  static float Smooth(float u){ u=Mathf.Clamp01(u);
   return u*u*(3f-2f*u); }
  void StepTram(float dt){
   if(!TramRiding)return;
   tramT+=dt; camT+=dt;
   if(camT>6f){ camT=0f; camView=(camView+1)%3; }
   switch(TramState){
    case "arriving": {
     float dur=Mathf.Max(1.2f,Mathf.Abs(tramToX-tramFromX)/22f);
     float u=Mathf.Clamp01(tramT/dur);
     if(tram)tram.position=new Vector3(
       Mathf.Lerp(tramFromX,tramToX,Smooth(u)),0f,TramZ);
     if(u>=1f){ TramState="boarding"; tramT=0f; Bell();
       boardFromX=StationX[tramFrom];
       Toast($"وصل ترام {StationName[tramDest]} — اركب يا كابتن 🚋"); }
     break; }
    case "boarding": {
     float u=Smooth(tramT/1.6f);
     if(player)player.transform.position=Vector3.Lerp(
       new Vector3(boardFromX,0.9f,TramZ-4.6f),
       new Vector3(TramPos.x-7f,1.5f,TramZ-0.9f),u);
     if(tramT>=2.2f){ TramState="riding"; tramT=0f;
       tramFromX=StationX[tramFrom]; tramToX=StationX[tramDest];
       Bell();
       Toast($"الترام اتحرك على الكورنيش 🚋 المحطة الجاية {StationName[tramDest]}"); }
     break; }
    case "riding": {
     float dur=Mathf.Abs(tramToX-tramFromX)/15f;
     float u=Mathf.Clamp01(tramT/dur); TramProgress=u;
     float x=Mathf.Lerp(tramFromX,tramToX,
       Smooth(u)*0.25f+u*0.75f);
     if(tram)tram.position=new Vector3(x,0f,TramZ);
     float heading=tramToX>tramFromX?90f:-90f;
     if(player){
       player.transform.position=new Vector3(x-7f,1.5f,TramZ-0.9f);
       player.transform.rotation=Quaternion.Euler(0f,heading,0f); }
     if(!bellRung&&u>0.8f){ bellRung=true; Bell(); }
     if(u>=1f){ TramState="alighting"; tramT=0f;
       TramStation=tramDest; Bell();
       Toast($"وصلنا {StationName[tramDest]} — انزل يا كابتن 🚋"); }
     break; }
    case "alighting": {
     float u=Smooth(tramT/1.6f);
     if(player)player.transform.position=Vector3.Lerp(
       new Vector3(TramPos.x-7f,1.5f,TramZ-0.9f),
       new Vector3(StationX[tramDest],0.9f,TramZ-4.6f),u);
     if(tramT>=2.2f){
       TramState="idle"; TramProgress=0f;
       var d=SaveSystem.Data;
       d.alexTram++; EconomySystem.AddXp(20); SaveSystem.Save();
       if(player)player.transform.rotation=
         Quaternion.Euler(0f,180f,0f);
       LockPlayer(false);
       if(pill)pill.SetActive(false);
       Toast($"مشوار الترام خلص 🚋 إسكندرية حلوة يا كابتن");
       if(AudioManager.I)AudioManager.I.Pickup();
       RefreshPanel(); }
     break; }
   } }
  public bool EnterLibrary(){
   if(Busy)return false;
   if(player&&player.Riding){
     Toast("انزل من الموتوسيكل الأول (F) 🏍️"); return false; }
   InLibrary=true; SetVisible(true);
   if(player){ player.transform.position=
       LibraryPos+new Vector3(0f,0.9f,13f);
     player.transform.rotation=Quaternion.Euler(0f,180f,0f);
     if(player.Rig)player.Rig.Snap(); }
   Toast("أهلًا بيك في مكتبة الإسكندرية 📚 قاعة المطالعة قدامك");
   if(AudioManager.I)AudioManager.I.Click();
   RefreshPanel(); return true; }
  public bool ExitLibrary(){
   if(Busy)return false;
   InLibrary=false;
   if(player){ player.transform.position=
       LibraryDoor+new Vector3(0f,0.9f,6f);
     player.transform.rotation=Quaternion.Euler(0f,0f,0f);
     if(player.Rig)player.Rig.Snap(); }
   Toast("طلعت على الكورنيش 📚 هوا البحر يرد الروح");
   RefreshPanel(); return true; }
  public bool ReadBook(){
   if(Busy)return false;
   Vector3 pp=player?player.transform.position:Vector3.zero;
   if(!InLibrary&&Vector3.Distance(pp,LibraryPos)>34f){
     Toast("ادخل المكتبة الأول عشان تقرأ 📚"); return false; }
   var d=SaveSystem.Data;
   d.stamina=Mathf.Min(100f,d.stamina+35f);
   d.alexLibrary++; EconomySystem.AddXp(18); SaveSystem.Save();
   Toast($"قريت كتاب في قاعة المطالعة 📖 نشاطك رجع • كتبك {d.alexLibrary}");
   if(AudioManager.I)AudioManager.I.Pickup();
   RefreshPanel(); return true; }
  public bool BuySeafood(){
   if(Busy)return false;
   if(!EconomySystem.Spend(SeafoodPrice)){
     Toast($"أكلة السمك بـ{SeafoodPrice} ج.م، فلوسك مش مكفية 🦐");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   var d=SaveSystem.Data;
   d.stamina=Mathf.Min(100f,d.stamina+80f);
   d.mealsEaten++; d.alexSeafood++; SaveSystem.Save();
   Toast($"أكلة سمك إسكندراني 🦐 -{SeafoodPrice} ج.م ونشاطك رجع");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  public bool TakeCitadelPhoto(){
   Vector3 pp=player?player.transform.position:Vector3.zero;
   if(Vector3.Distance(pp,Centre)>150f){
     Toast("روح إسكندرية الأول عشان تصوّر عند القلعة 📸"); return false; }
   if(photoCooldown>0f){
     Toast("السياح بيظبطوا نفسهم للصورة اللي جاية 📸"); return false; }
   photoCooldown=20f; flashT=0.35f;
   if(flashGo)flashGo.SetActive(true);
   var d=SaveSystem.Data;
   EconomySystem.Earn(PhotoPay,"alex citadel photo");
   EconomySystem.AddXp(15);
   d.alexPhotos++; d.alexEarned+=PhotoPay; SaveSystem.Save();
   Toast($"صوّرت السياح عند قلعة قايتباي 📸 +{PhotoPay} ج.م • صورك {d.alexPhotos}");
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
     bool on=nearDist<320f||Busy||InLibrary;
     if(on!=visible)SetVisible(on); }
   if(panel&&panel.activeSelf){
     panelT-=dt;
     if(panelT<=0f){ panelT=0.6f; RefreshPanel(); }
     FitPanel(panel,780f,680f); }
   if(photoCooldown>0f)photoCooldown-=dt;
   if(flashT>0f){ flashT-=dt;
     if(flashT<=0f&&flashGo)flashGo.SetActive(false); }
   float hour=SaveSystem.Data!=null?SaveSystem.Data.dayTime:12f;
   float night=(hour>17.8f||hour<5.6f)?1f:0.3f;
   foreach(var li in lamps) if(li)li.intensity=18f*night;
   StepTram(dt);
   UpdatePill(dt);
   if(!visible)return;
   for(int i=0;i<waves.Count;i++){
     var w=waves[i]; if(!w)continue;
     float ph=timeAcc*0.85f+i*0.9f;
     w.localPosition=new Vector3(w.localPosition.x,0.09f,
       (i/3)*5f+492f+Mathf.Sin(ph)*1.6f); }
   foreach(var (t,speed,lane) in traffic){
     if(!t)continue;
     float x=t.localPosition.x+speed*dt;
     if(x>-348f)x=-588f; if(x<-588f)x=-348f;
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
   Vector3 bp=TramPos;
   float heading=tramDest>=tramFrom?90f:-90f;
   if(TramState=="arriving")
     heading=tramToX>=tramFromX?90f:-90f;
   Vector3 fwd=Quaternion.Euler(0f,heading,0f)*Vector3.forward;
   Vector3 right=Quaternion.Euler(0f,heading,0f)*Vector3.right;
   Vector3 eye,look;
   switch(camView%3){
    case 1: eye=bp+fwd*20f+Vector3.up*4.5f+right*4f;
      look=bp+Vector3.up*2.2f; break;
    case 2: { float a=timeAcc*0.2f;
      eye=bp+new Vector3(Mathf.Sin(a)*30f,13f,Mathf.Cos(a)*30f);
      look=bp+Vector3.up*2f; break; }
    default: eye=bp+right*19f+Vector3.up*5.5f-fwd*5f;
      look=bp+Vector3.up*2.2f; break; }
   cam.transform.position=Vector3.Distance(cam.transform.position,eye)>50f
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
   pillTitle.text=ArabicShaper.Shape("🚋 ترام إسكندرية");
   pillBody.text=ArabicShaper.Shape(
     (TramState=="arriving"?"الترام جاي على المحطة"
       :TramState=="boarding"?"اركب، الباب مفتوح"
       :TramState=="alighting"?"وصلنا، انزل على مهلك"
       :$"على الكورنيش رايح {StationName[tramDest]}")
     +$"\nخلصت {(int)(TramProgress*100f)}٪ من المشوار"); }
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
   img.color=new Color(.03f,.16f,.30f,.97f);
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
   pill=new GameObject("HudPill_Alex272");
   pill.transform.SetParent(rootC,false);
   var prt=pill.AddComponent<RectTransform>();
   prt.anchorMin=prt.anchorMax=new Vector2(0f,0.5f);
   prt.pivot=new Vector2(0f,0.5f);
   prt.anchoredPosition=new Vector2(14f,40f);
   prt.sizeDelta=new Vector2(252f,118f);
   var pimg=pill.AddComponent<Image>();
   pimg.sprite=Bootstrap.RoundedSprite; pimg.type=Image.Type.Sliced;
   pimg.color=new Color(.03f,.20f,.38f,.90f); pimg.raycastTarget=false;
   Bootstrap.PanelOutline(pill);
   pillTitle=Bootstrap.Txt(pill.transform,"",20,new Vector2(.5f,1f),
     new Vector2(0f,-24f),new Color(.65f,.90f,.98f));
   pillTitle.name="AlexPillTitle272";
   pillTitle.rectTransform.sizeDelta=new Vector2(240f,32f);
   pillTitle.raycastTarget=false;
   pillBody=Bootstrap.Txt(pill.transform,"",18,new Vector2(.5f,1f),
     new Vector2(0f,-72f),Color.white);
   pillBody.name="AlexPillBody272";
   pillBody.rectTransform.sizeDelta=new Vector2(240f,58f);
   pillBody.lineSpacing=1.15f; pillBody.raycastTarget=false;
   pill.SetActive(false);
   panel=MakePanel(rootC,"AlexPanel272");
   Bootstrap.ArtBanner(panel.transform,"achievements-banner",
     new Vector2(.5f,.5f),new Vector2(0f,282f),new Vector2(744f,88f),
     .95f,.45f);
   var logo=new GameObject("AlexLogo272");
   logo.transform.SetParent(panel.transform,false);
   var lrt=logo.AddComponent<RectTransform>();
   lrt.anchorMin=lrt.anchorMax=new Vector2(.5f,.5f);
   lrt.anchoredPosition=new Vector2(332f,282f);
   lrt.sizeDelta=new Vector2(64f,64f);
   var limg=logo.AddComponent<Image>();
   limg.sprite=Bootstrap.Art("wasselha-logo"); limg.raycastTarget=false;
   titleText=Bootstrap.Txt(panel.transform,"إسكندرية 🚋",34,
     new Vector2(.5f,.5f),new Vector2(-34f,282f),Bootstrap.BrandCream);
   titleText.name="AlexTitle272";
   titleText.font=Bootstrap.DisplayFont;
   titleText.rectTransform.sizeDelta=new Vector2(600f,52f);
   titleText.raycastTarget=false;
   statsText=Bootstrap.Txt(panel.transform,"",20,new Vector2(.5f,.5f),
     new Vector2(0f,168f),Bootstrap.BrandCream);
   statsText.name="AlexStats272";
   statsText.rectTransform.sizeDelta=new Vector2(736f,128f);
   statsText.lineSpacing=1.15f; statsText.raycastTarget=false;
   var tramBtn=MkBtn(panel.transform,$"اركب الترام 🚋 {TramFare} ج.م",
     new Vector2(188f,58f),new Vector2(356f,62f),TramBlue,
     ()=>{ Close(); StartTram(TramStation); },"AlexTramBtn272");
   tramBtnText=tramBtn.GetComponentInChildren<Text>();
   var libBtn=MkBtn(panel.transform,"ادخل المكتبة 📚",
     new Vector2(-188f,58f),new Vector2(356f,62f),Teal,
     ()=>{ Close(); if(InLibrary)ReadBook(); else EnterLibrary(); },
     "AlexLibraryBtn272");
   libBtnText=libBtn.GetComponentInChildren<Text>();
   MkBtn(panel.transform,$"أكلة سمك 🦐 {SeafoodPrice} ج.م",
     new Vector2(188f,-22f),new Vector2(356f,62f),Pink,
     ()=>BuySeafood(),"AlexSeafoodBtn272");
   MkBtn(panel.transform,$"صوّر عند القلعة 📸 +{PhotoPay} ج.م",
     new Vector2(-188f,-22f),new Vector2(356f,62f),Purple,
     ()=>{ Close(); TakeCitadelPhoto(); },"AlexPhotoBtn272");
   MkBtn(panel.transform,"طلبات السمك 🦐 من الموبايل",
     new Vector2(188f,-102f),new Vector2(356f,62f),Sky,
     ()=>{ Close();
       Toast("طلبات السمك في لوحة الطلبات 🦐 استلم من سوق السمك ووصّل المطاعم"); },
     "AlexJobsBtn272");
   MkBtn(panel.transform,"روح لإسكندرية 🗺️",
     new Vector2(-188f,-102f),new Vector2(356f,62f),
     Bootstrap.BrandNavySoft,()=>{ Close();
       Toast("إسكندرية آخر الطريق الساحلي شمال غرب 🚋 ترام ومكتبة وقلعة"); },
     "AlexGoBtn272");
   MkBtn(panel.transform,"اقفل ✕",new Vector2(0f,-196f),
     new Vector2(230f,54f),new Color(.62f,.16f,.16f),Close,
     "AlexClose272");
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
   if(titleText)titleText.text=ArabicShaper.Shape("إسكندرية 🚋");
   if(statsText)statsText.text=ArabicShaper.Shape(
     $"كورنيش وترام ومكتبة وقلعة قايتباي على البحر 🚋\n"
     +$"مشاوير ترام {d.alexTram} • كتب قريتها {d.alexLibrary} • أكلات سمك {d.alexSeafood}\n"
     +$"صور قلعة {d.alexPhotos} • طلبات سمك {d.alexJobs} • كسبت {d.alexEarned} ج.م\n"
     +(TramRiding?"الترام شغال على الكورنيش دلوقتي"
       :InLibrary?"إنت جوه قاعة المطالعة في المكتبة"
       :"اختار: ترام، مكتبة، أكلة سمك أو تصوير عند القلعة"));
   if(tramBtnText)tramBtnText.text=ArabicShaper.Shape(TramRiding
     ?$"الترام شغال 🚋 {(int)(TramProgress*100f)}٪"
     :$"اركب الترام 🚋 {TramFare} ج.م");
   if(libBtnText)libBtnText.text=ArabicShaper.Shape(InLibrary
     ?"اقرأ كتاب 📖":"ادخل المكتبة 📚");
   foreach(var b in panel.GetComponentsInChildren<Button>(true)){
     var lbl=b.GetComponentInChildren<Text>(); if(!lbl)continue;
     if(b.name=="AlexSeafoodBtn272")lbl.text=
       ArabicShaper.Shape($"أكلة سمك 🦐 {SeafoodPrice} ج.م");
     else if(b.name=="AlexPhotoBtn272")lbl.text=
       ArabicShaper.Shape($"صوّر عند القلعة 📸 +{PhotoPay} ج.م");
     else if(b.name=="AlexJobsBtn272")lbl.text=
       ArabicShaper.Shape("طلبات السمك 🦐 من الموبايل");
     else if(b.name=="AlexGoBtn272")lbl.text=
       ArabicShaper.Shape("روح لإسكندرية 🗺️");
     else if(b.name=="AlexClose272")lbl.text=
       ArabicShaper.Shape("اقفل ✕"); } }
  void Toast(string m){ if(UI.Toast.I)UI.Toast.I.Show(m); }
 }
}
