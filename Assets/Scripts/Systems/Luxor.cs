using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player;
using OjolEgypt.City; using OjolEgypt.UI;
namespace OjolEgypt.Systems {
 // p273 HUGE LEAP 79: LUXOR «الأقصر» expansion district.
 // A whole new Upper-Egypt district south-west of the city
 // (centre -468,-438), reached by a desert highway west along
 // z=-312 (south of the pyramids plateau) then south to the gate.
 // Karnak temple precinct (avenue of sphinxes, twin pylons,
 // hypostyle hall of giant columns, obelisks, sacred lake),
 // a hot-air balloon field with a rideable balloon drifting over
 // the Nile and the temple, a horse carriage (hantour) loop on
 // its own corniche track, Nile promenade with feluccas and the
 // far-bank hills, tourist bazaar/hotels feeding the new
 // JobType.Luxor offers, marked asphalt parking bays (never
 // sidewalk parking). No balloon/horse mesh exists in Assets, so
 // those shells are built from primitives like the tram/metro/
 // camel -- documented honestly; every car/person is a ready
 // model. Roots sleep when far; static decor is combined into a
 // few merged meshes (LOD/renderer budget).
 [DefaultExecutionOrder(950)]
 public class Luxor : MonoBehaviour {
  public static Luxor I;
  public PlayerController player;
  public static readonly Vector3 Centre=new Vector3(-468f,0f,-438f);
  public static readonly Vector3 Gate=new Vector3(-468f,0f,-424f);
  public static readonly Vector3 TemplePos=new Vector3(-548f,0f,-402f);
  public static readonly Vector3 TempleGate=new Vector3(-548f,0f,-424f);
  public static readonly Vector3 PhotoPoint=new Vector3(-548f,0f,-430f);
  public static readonly Vector3 BalloonField=new Vector3(-384f,0f,-402f);
  public static readonly Vector3 CarriageStation=new Vector3(-500f,0f,-455f);
  public static readonly Vector3 BazaarPos=new Vector3(-436f,0f,-404f);
  public const float CarriageTrackZ=-455f;
  public const int BalloonFare=100, CarriageFare=40,
    SouvenirPrice=35, PhotoPay=60;
  public bool PanelOpen=>panel&&panel.activeSelf;
  public string BalloonState{get;private set;}="idle";
  // idle/boarding/ascending/drifting/descending/alighting
  public bool BalloonRiding=>BalloonState!="idle";
  public float BalloonProgress{get;private set;}
  public float BalloonAltitude=>balloon?balloon.position.y:0f;
  public Vector3 BalloonPos=>balloon?balloon.position:BalloonField;
  public string CarriageState{get;private set;}="idle";
  // idle/boarding/riding/alighting
  public bool CarriageRiding=>CarriageState!="idle";
  public float CarriageProgress{get;private set;}
  public Vector3 CarriagePos=>carriage?carriage.position:CarriageStation;
  public bool Busy=>BalloonRiding||CarriageRiding;
  public int Pieces{get;private set;}
  public int ParkedCars{get;private set;}
  public int ColumnCount{get;private set;}
  public int SphinxCount{get;private set;}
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
  readonly List<Transform> horseLegs=new List<Transform>();
  readonly List<Transform> carriageWheels=new List<Transform>();
  readonly List<Transform> ambientBalloons=new List<Transform>();
  GameObject root,staticRoot,peopleRoot,nileRoot,carsRoot;
  GameObject panel,pill,flashGo;
  Transform balloon,carriage,horseHead;
  Text statsText,titleText,pillTitle,pillBody,balloonBtnText,carriageBtnText;
  float visT,panelT,pillT,photoCooldown,flashT,timeAcc;
  float rideT,camT; int camView;
  bool visible;
  static readonly Color Navy=new Color(.07f,.13f,.28f),
   Orange=new Color(.96f,.45f,.08f), Cream=new Color(.96f,.92f,.82f),
   White=new Color(.97f,.95f,.90f), Gold=new Color(.88f,.66f,.20f),
   Glow=new Color(1f,.78f,.38f), Red=new Color(.72f,.16f,.20f),
   Wood=new Color(.45f,.32f,.20f), WoodD=new Color(.33f,.22f,.14f),
   Steel=new Color(.55f,.58f,.62f), Dark=new Color(.13f,.13f,.16f),
   Pink=new Color(.92f,.35f,.58f), Sky=new Color(.35f,.65f,.95f),
   Teal=new Color(.05f,.45f,.46f), TealD=new Color(.04f,.32f,.34f),
   Turq=new Color(.10f,.72f,.74f), Nile=new Color(.06f,.40f,.52f),
   NileDeep=new Color(.04f,.28f,.44f), Foam=new Color(.92f,.97f,.96f),
   Sand=new Color(.84f,.70f,.46f), SandL=new Color(.91f,.79f,.55f),
   SandD=new Color(.72f,.57f,.37f), Asphalt=new Color(.23f,.23f,.25f),
   PalmG=new Color(.20f,.48f,.22f), PalmD=new Color(.14f,.36f,.17f),
   Glass=new Color(.35f,.62f,.78f),
   Stone=new Color(.80f,.68f,.50f), StoneD=new Color(.64f,.52f,.38f),
   StoneL=new Color(.88f,.77f,.58f), Yellow=new Color(.96f,.78f,.18f),
   Purple=new Color(.48f,.25f,.72f), Green=new Color(.16f,.55f,.30f),
   Lapis=new Color(.10f,.22f,.62f), Terra=new Color(.72f,.34f,.20f),
   HorseC=new Color(.42f,.28f,.18f), HorseD=new Color(.28f,.18f,.11f),
   Grass=new Color(.24f,.44f,.22f), Hill=new Color(.76f,.60f,.42f);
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
   var g=Box("LuxBeam",mid,new Vector3(thick,thick,len),c,parent,glow);
   if(len>0.01f)g.transform.localRotation=
     Quaternion.LookRotation(dir.normalized); }
  void Sign(Transform parent,string text,Vector3 p,float rotY,
      float h,float w)=>CityGenerator.SignText(parent,text,p,rotY,h,w);
  void Point(Vector3 at,string prompt,System.Action use){
   var go=new GameObject("LuxInteract");
   go.transform.SetParent(transform,false); go.transform.position=at;
   var ip=go.AddComponent<InteractPoint>();
   ip.prompt=prompt; ip.onUse=use; ip.player=player;
   ip.needsOnFoot=true; }
  void Awake(){ I=this; }
  void Start(){ var rngState=Random.state;
   SaveSystem.EnsureLoaded();
   root=new GameObject("LuxorRoot");
   root.transform.SetParent(transform,false);
   staticRoot=new GameObject("LuxStatic");
   staticRoot.transform.SetParent(root.transform,false);
   nileRoot=new GameObject("LuxNile");
   nileRoot.transform.SetParent(root.transform,false);
   carsRoot=new GameObject("LuxParkedCars");
   carsRoot.transform.SetParent(root.transform,false);
   BuildHighway(); BuildGrounds(); BuildCorniche(); BuildTemple();
   BuildBalloonField(); BuildBazaarBlocks(); BuildParking();
   BuildBalloon(); BuildCarriage(); BuildNile(); BuildPeople();
   BuildTraffic(); BuildUI();
   StaticCombiner.Combine(staticRoot.transform,"P273LuxStatic",
     tr=>tr.name=="SignText"||tr.name=="LuxLamp");
   StaticCombiner.Combine(carsRoot.transform,"P273LuxCars",tr=>false);
   StaticCombiner.Combine(nileRoot.transform,"P273LuxNile",
     tr=>tr.name.Contains("Wave"));
   Point(Gate+new Vector3(0f,0f,-4f),"الأقصر 🎈",Open);
   Point(BalloonField+new Vector3(0f,0f,-8f),
     $"اركب المنطاد فوق النيل والمعبد ({BalloonFare} ج.م) 🎈",
     ()=>StartBalloon());
   Point(CarriageStation+new Vector3(0f,0f,4.5f),
     $"اركب الحنطور على الكورنيش ({CarriageFare} ج.م) 🐴",
     ()=>StartCarriage());
   Point(PhotoPoint,
     $"صوّر السياح عند معبد الكرنك (+{PhotoPay} ج.م) 📸",
     ()=>TakeTemplePhoto());
   Point(BazaarPos+new Vector3(0f,0f,-12f),
     $"اشتري هدية تذكارية من البازار ({SouvenirPrice} ج.م) 🏺",
     ()=>BuySouvenir());
   SetVisible(false);
   Random.state=rngState; }
  public void SetVisible(bool on){ visible=on;
   if(root)root.SetActive(on);
   if(peopleRoot)peopleRoot.SetActive(on); }
  // ---- desert highway: shaabi south-west -> west -> south -> gate ----
  void BuildHighway(){ var t=staticRoot.transform;
   Box("LuxDesertWest",new Vector3(-351f,-0.3f,-312f),
     new Vector3(260f,0.55f,46f),Sand,t);
   Box("LuxDesertSouth",new Vector3(-468f,-0.3f,-377f),
     new Vector3(46f,0.55f,140f),Sand,t);
   Box("LuxHighwayWest",new Vector3(-351f,0.06f,-312f),
     new Vector3(246f,0.05f,14f),Asphalt,t);
   for(float x=-462f;x<-240f;x+=8f)
     Box("LuxRoadDash",new Vector3(x,0.11f,-312f),
       new Vector3(3.4f,0.02f,0.3f),Cream,t);
   foreach(float dz in new[]{-6.5f,6.5f})
     Box("LuxRoadEdge",new Vector3(-351f,0.1f,-312f+dz),
       new Vector3(246f,0.02f,0.3f),Gold,t);
   Box("LuxHighwaySouth",new Vector3(-468f,0.06f,-377f),
     new Vector3(14f,0.05f,142f),Asphalt,t);
   for(float z=-442f;z<-320f;z+=8f)
     Box("LuxRoadDash",new Vector3(-468f,0.11f,z),
       new Vector3(0.3f,0.02f,3.4f),Cream,t);
   foreach(float dx in new[]{-6.5f,6.5f})
     Box("LuxRoadEdge",new Vector3(-468f+dx,0.1f,-377f),
       new Vector3(0.3f,0.02f,142f),Gold,t);
   foreach(var (sx,sz,ry) in new[]{(-262f,-303f,0f),(-430f,-321f,180f)}){
     Box("LuxDirBoard",new Vector3(sx,3.4f,sz),
       new Vector3(11f,1.9f,0.3f),Terra,t,true);
     Sign(t,"الأقصر 🎈",new Vector3(sx,3.4f,sz+(ry==0f?-0.22f:0.22f)),
       ry,0.72f,10.2f);
     Cyl("LuxDirPost",new Vector3(sx,1.5f,sz),0.2f,3f,Steel,t); }
   Box("LuxDirBoardS",new Vector3(-477f,3.4f,-356f),
     new Vector3(0.3f,1.9f,11f),Terra,t,true);
   Sign(t,"الأقصر 🎈",new Vector3(-477.22f,3.4f,-356f),90f,0.72f,10.2f);
   Sign(t,"الأقصر 🎈",new Vector3(-476.78f,3.4f,-356f),-90f,0.72f,10.2f);
   Cyl("LuxDirPost",new Vector3(-477f,1.5f,-356f),0.2f,3f,Steel,t);
   for(int i=0;i<8;i++){ float x=-252f-i*28f;
     Cyl("LuxRoadLamp",new Vector3(x,3.6f,-320.5f),0.2f,7.2f,Steel,t,true);
     Sph("LuxLampGlobe",new Vector3(x,7.4f,-320.5f),
       Vector3.one*0.55f,Glow,t,true); }
   for(int i=0;i<5;i++){ float z=-332f-i*24f;
     Cyl("LuxRoadLamp",new Vector3(-459.5f,3.6f,z),0.2f,7.2f,Steel,t,true);
     Sph("LuxLampGlobe",new Vector3(-459.5f,7.4f,z),
       Vector3.one*0.55f,Glow,t,true); }
   foreach(var p in new[]{new Vector3(-292f,0f,-298f),
       new Vector3(-368f,0f,-326f),new Vector3(-436f,0f,-297f),
       new Vector3(-482f,0f,-344f),new Vector3(-454f,0f,-396f)})
     Palm(p,7.5f,0.7f);
   for(int i=0;i<10;i++){
     float x=-258f-i*20f, z=i%2==0?-296f:-328f;
     Sph("LuxDesertRock",new Vector3(x,0.35f,z),
       new Vector3(1.6f+(i%3)*0.7f,0.9f,1.3f),StoneD,t); } }
  void Palm(Vector3 p,float h,float lean){ var t=staticRoot.transform;
   Beam(t,p,p+new Vector3(lean,h,0f),0.42f,WoodD);
   Vector3 top=p+new Vector3(lean,h,0f);
   for(int i=0;i<7;i++){ float a=i/7f*Mathf.PI*2f;
     Beam(t,top+Vector3.up*0.25f,
       top+new Vector3(Mathf.Cos(a)*3.4f,-0.9f,Mathf.Sin(a)*3.4f),
       0.24f,i%2==0?PalmG:PalmD); }
   Sph("LuxPalmDates",top+new Vector3(0.45f,-0.6f,0.3f),
     Vector3.one*0.7f,Orange,t); }
  void BuildGrounds(){ var t=staticRoot.transform;
   Box("LuxGround",new Vector3(-468f,-0.3f,-428f),
     new Vector3(300f,0.55f,150f),SandL,t);
   Box("LuxPlaza",new Vector3(-468f,0.04f,-418f),
     new Vector3(34f,0.08f,44f),Cream,t);
   for(int i=0;i<5;i++)
     Box("LuxPlazaBand",new Vector3(-468f,0.09f,-402f-i*8f),
       new Vector3(34f,0.02f,0.9f),Terra,t);
   // gate arch over the highway where it meets the corniche
   foreach(float dx in new[]{-8.5f,8.5f}){
     Box("LuxGatePost",new Vector3(-468f+dx,4.5f,-428f),
       new Vector3(2.4f,9f,2.4f),StoneL,t,false,true);
     Box("LuxGatePostTrim",new Vector3(-468f+dx,9.25f,-428f),
       new Vector3(3f,0.5f,3f),Terra,t);
     Sph("LuxGateLamp",new Vector3(-468f+dx,9.9f,-428f),
       Vector3.one*0.8f,Glow,t,true); }
   Box("LuxGateBoard",new Vector3(-468f,10.6f,-428f),
     new Vector3(20f,2.8f,0.7f),Terra,t);
   Box("LuxGateTrim",new Vector3(-468f,12.15f,-428f),
     new Vector3(20.6f,0.3f,0.9f),Gold,t,true);
   Sign(t,"الأقصر 🎈",new Vector3(-468f,10.6f,-427.58f),180f,1.6f,18f);
   Sign(t,"الأقصر 🎈",new Vector3(-468f,10.6f,-428.42f),0f,1.6f,18f);
   foreach(float dx in new[]{-13f,13f})
     Palm(new Vector3(-468f+dx,0f,-428f),8.5f,0.8f); }
  void BuildCorniche(){ var t=staticRoot.transform;
   // corniche road (traffic) + north sidewalk
   Box("LuxCornicheRoad",new Vector3(-468f,0.06f,-442f),
     new Vector3(264f,0.05f,12f),Asphalt,t);
   for(float x=-596f;x<-342f;x+=8f)
     Box("LuxCornicheDash",new Vector3(x,0.11f,-442f),
       new Vector3(3.4f,0.02f,0.3f),Cream,t);
   foreach(float dz in new[]{-5.5f,5.5f})
     Box("LuxCornicheEdge",new Vector3(-468f,0.1f,-442f+dz),
       new Vector3(264f,0.02f,0.3f),Gold,t);
   Box("LuxNorthSidewalk",new Vector3(-468f,0.09f,-433f),
     new Vector3(264f,0.12f,5f),Cream,t);
   // hantour track bed + twin rails + sleepers + station platform
   Box("LuxCarriageBed",new Vector3(-468f,0.08f,CarriageTrackZ),
     new Vector3(248f,0.1f,5.4f),StoneD,t);
   foreach(float dz in new[]{-0.8f,0.8f})
     Box("LuxCarriageRail",new Vector3(-468f,0.2f,CarriageTrackZ+dz),
       new Vector3(248f,0.14f,0.16f),Steel,t,true);
   for(float x=-590f;x<-346f;x+=4f)
     Box("LuxCarriageSleeper",new Vector3(x,0.14f,CarriageTrackZ),
       new Vector3(0.7f,0.06f,3.2f),WoodD,t);
   Box("LuxCarriagePlatform",new Vector3(-500f,0.28f,-450.4f),
     new Vector3(30f,0.5f,3.6f),Stone,t,false,true);
   Box("LuxCarriagePlatformEdge",new Vector3(-500f,0.55f,-452f),
     new Vector3(30f,0.06f,0.5f),Yellow,t);
   foreach(float dx in new[]{-9f,0f,9f})
     Cyl("LuxShelterPost",new Vector3(-500f+dx,2.1f,-449.1f),
       0.16f,4.2f,Terra,t);
   Box("LuxShelterRoof",new Vector3(-500f,4.35f,-449.8f),
     new Vector3(24f,0.3f,3.4f),Terra,t);
   Box("LuxCarriageBench",new Vector3(-500f,0.95f,-449.4f),
     new Vector3(7f,0.22f,0.9f),Wood,t);
   Box("LuxCarriageSignBoard",new Vector3(-500f,5.5f,-449.8f),
     new Vector3(17f,1.7f,0.3f),Navy,t);
   Sign(t,"محطة الحنطور 🐴",new Vector3(-500f,5.5f,-450.02f),0f,0.85f,16f);
   Sign(t,"محطة الحنطور 🐴",new Vector3(-500f,5.5f,-449.58f),180f,0.85f,16f);
   // promenade: paving, Nile railing, palms, benches, lamps
   Box("LuxPromenade",new Vector3(-468f,0.07f,-476f),
     new Vector3(264f,0.1f,22f),new Color(.88f,.80f,.64f),t);
   for(int i=0;i<13;i++)
     Box("LuxPromenadeBand",new Vector3(-588f+i*20f,0.13f,-476f),
       new Vector3(1f,0.02f,22f),Teal,t);
   Box("LuxNileWall",new Vector3(-468f,0.5f,-487.5f),
     new Vector3(264f,1f,1.2f),StoneD,t,false,true);
   Beam(t,new Vector3(-598f,1.65f,-487f),new Vector3(-338f,1.65f,-487f),
     0.1f,Teal);
   Beam(t,new Vector3(-598f,1.15f,-487f),new Vector3(-338f,1.15f,-487f),
     0.08f,Teal);
   for(float x=-596f;x<-340f;x+=8f)
     Cyl("LuxRailPost",new Vector3(x,1.15f,-487f),0.09f,1.3f,Teal,t);
   for(int i=0;i<11;i++){ float x=-584f+i*23f;
     if(Mathf.Abs(x+468f)>16f)Palm(new Vector3(x,0f,-470f),8.2f,0.8f);
     Box("LuxBench",new Vector3(x+6f,0.55f,-482f),
       new Vector3(3.6f,0.24f,1f),Wood,t);
     Box("LuxBenchBack",new Vector3(x+6f,1.05f,-481.4f),
       new Vector3(3.6f,0.8f,0.18f),WoodD,t);
     Cyl("LuxPromLampPost",new Vector3(x+11f,2.6f,-484f),
       0.14f,5.2f,Steel,t);
     Sph("LuxPromLamp",new Vector3(x+11f,5.45f,-484f),
       Vector3.one*0.55f,Glow,t,true); }
   AddLamp(new Vector3(-468f,7f,-462f),new Color(1f,.85f,.6f),18f,36f);
   AddLamp(new Vector3(-548f,7f,-430f),new Color(1f,.85f,.6f),16f,32f);
   AddLamp(new Vector3(-384f,7f,-420f),new Color(1f,.8f,.55f),16f,32f); }
  void AddLamp(Vector3 p,Color c,float intensity,float range){
   var go=new GameObject("LuxLamp");
   go.transform.SetParent(staticRoot.transform,false);
   go.transform.localPosition=p;
   var li=go.AddComponent<Light>();
   li.type=LightType.Point; li.color=c;
   li.intensity=intensity; li.range=range; li.shadows=LightShadows.None;
   lamps.Add(li); }
  // ---- Karnak temple precinct ----
  void Sphinx(Vector3 p,float rotY){
   var t=staticRoot.transform;
   var go=new GameObject("LuxSphinx");
   go.transform.SetParent(t,false);
   go.transform.localPosition=p;
   go.transform.localRotation=Quaternion.Euler(0f,rotY,0f);
   go.transform.localScale=Vector3.one*1.35f;
   var s=go.transform;
   Box("LuxSphinxPlinth",new Vector3(0f,0.4f,0f),
     new Vector3(1.8f,0.8f,4.6f),StoneD,s,false,true);
   Sph("LuxSphinxBody",new Vector3(0f,1.35f,-0.3f),
     new Vector3(1.5f,1.3f,3.6f),Stone,s);
   foreach(float dx in new[]{-0.5f,0.5f})
     Box("LuxSphinxPaw",new Vector3(dx,0.95f,1.9f),
       new Vector3(0.55f,0.5f,1.6f),Stone,s);
   Sph("LuxSphinxHead",new Vector3(0f,2.45f,1.55f),
     Vector3.one*1.05f,StoneL,s);
   Box("LuxSphinxNemes",new Vector3(0f,2.5f,1.25f),
     new Vector3(1.25f,1.25f,0.45f),Lapis,s);
   Box("LuxSphinxNemesBand",new Vector3(0f,3.05f,1.55f),
     new Vector3(1.2f,0.35f,0.9f),Gold,s,true);
   SphinxCount++; }
  void Column(Vector3 p,float h,float d,bool capital){
   var t=staticRoot.transform;
   Cyl("LuxColumnBase",p+new Vector3(0f,0.5f,0f),d*1.35f,1f,StoneD,t);
   Cyl("LuxColumn",p+new Vector3(0f,h*0.5f+0.8f,0f),d,h,Stone,t);
   // painted hieroglyph bands up the shaft
   Color[] bc={Terra,Lapis,Gold,Teal};
   for(int i=0;i<3;i++)
     Cyl("LuxColumnBand",p+new Vector3(0f,2.2f+i*(h-3f)/2f,0f),
       d*1.06f,0.7f,bc[(ColumnCount+i)%4],t);
   if(capital){
     var cap=Cyl("LuxColumnCapital",p+new Vector3(0f,h+1.6f,0f),
       d*1.9f,1.8f,StoneL,t);
     cap.transform.localScale=new Vector3(d*1.9f,0.9f,d*1.9f);
     Box("LuxColumnAbacus",p+new Vector3(0f,h+2.8f,0f),
       new Vector3(d*1.7f,0.7f,d*1.7f),StoneD,t); }
   ColumnCount++; }
  void Obelisk(Vector3 p,float h){
   var t=staticRoot.transform;
   Box("LuxObeliskBase",p+new Vector3(0f,1f,0f),
     new Vector3(3.4f,2f,3.4f),StoneD,t,false,true);
   var shaft=Box("LuxObelisk",p+new Vector3(0f,h*0.5f+2f,0f),
     new Vector3(1.9f,h,1.9f),StoneL,t);
   shaft.transform.localScale=new Vector3(1.9f,h,1.9f);
   var tip=Sph("LuxObeliskTip",p+new Vector3(0f,h+2.9f,0f),
     new Vector3(1.7f,1.9f,1.7f),Gold,t,true);
   tip.transform.localRotation=Quaternion.Euler(0f,45f,0f);
   for(int i=0;i<4;i++)
     Box("LuxObeliskGlyph",p+new Vector3(0f,4f+i*(h-4f)/3f,-1.02f),
       new Vector3(0.9f,1.3f,0.16f),i%2==0?Terra:Lapis,t,true); }
  void BuildTemple(){ var t=staticRoot.transform; var c=TemplePos;
   // precinct floor + avenue of sphinxes from the corniche
   Box("LuxTempleFloor",c+new Vector3(0f,0.12f,0f),
     new Vector3(72f,0.24f,46f),SandL,t,false,true);
   Box("LuxSphinxAvenue",new Vector3(-548f,0.1f,-427f),
     new Vector3(10f,0.14f,14f),StoneL,t);
   for(int i=0;i<4;i++){
     Sphinx(new Vector3(-554f,0f,-421f-i*3.6f),90f);
     Sphinx(new Vector3(-542f,0f,-421f-i*3.6f),-90f); }
   // first pylon: twin trapezoidal towers + gate + flag poles
   foreach(float dx in new[]{-11f,11f}){
     var tower=Box("LuxPylon",c+new Vector3(dx,8f,-20f),
       new Vector3(17f,16f,5f),Stone,t,false,true);
     tower.transform.localRotation=Quaternion.Euler(0f,0f,dx<0?2.5f:-2.5f);
     Box("LuxPylonTrim",c+new Vector3(dx,16.4f,-20f),
       new Vector3(18f,0.8f,5.8f),StoneD,t);
     for(int r=0;r<3;r++)
       Box("LuxPylonBand",c+new Vector3(dx,4f+r*4.6f,-22.7f),
         new Vector3(14f,1.5f,0.3f),r%2==0?Terra:Lapis,t);
     for(int g=0;g<4;g++)
       Box("LuxPylonGlyph",c+new Vector3(dx-5.4f+g*3.6f,8.6f,-22.85f),
         new Vector3(2f,2.4f,0.2f),Gold,t);
     Cyl("LuxFlagPole",c+new Vector3(dx*0.55f,11f,-23.4f),
       0.22f,22f,WoodD,t);
     Box("LuxFlag",c+new Vector3(dx*0.55f+1.1f,20.8f,-23.4f),
       new Vector3(2.4f,1.3f,0.1f),dx<0?Terra:Teal,t); }
   Box("LuxPylonGate",c+new Vector3(0f,11.5f,-20f),
     new Vector3(7f,7f,5f),StoneD,t,false,true);
   Box("LuxTempleSignBoard",c+new Vector3(0f,19.6f,-20f),
     new Vector3(30f,2.6f,0.6f),Navy,t);
   Sign(t,"معبد الكرنك 🏛️",c+new Vector3(0f,19.6f,-20.42f),0f,1.4f,28f);
   Sign(t,"معبد الكرنك 🏛️",c+new Vector3(0f,19.6f,-19.58f),180f,1.4f,28f);
   // hypostyle hall: 12 giant central columns + side rows,
   // architrave beams spanning the central nave
   for(int i=0;i<6;i++){
     float z=-12f+i*4.6f;
     Column(c+new Vector3(-4.5f,0f,z),14f,2.6f,true);
     Column(c+new Vector3(4.5f,0f,z),14f,2.6f,true); }
   foreach(float bx in new[]{-4.5f,4.5f})
     Box("LuxArchitrave",c+new Vector3(bx,17.6f,-0.5f),
       new Vector3(3.6f,1.4f,30f),StoneD,t);
   for(int row=0;row<3;row++)
     for(int i=0;i<6;i++){
       float z=-12f+i*4.6f;
       Column(c+new Vector3(-12f-row*7f,0f,z),10f,1.9f,true);
       Column(c+new Vector3(12f+row*7f,0f,z),10f,1.9f,true); }
   // side walls with carved bands (colliders), broken in places
   foreach(float dx in new[]{-31f,31f}){
     Box("LuxTempleWall",c+new Vector3(dx,4.5f,-2f),
       new Vector3(2f,9f,38f),Stone,t,false,true);
     for(int r=0;r<2;r++)
       Box("LuxTempleWallBand",c+new Vector3(dx+(dx<0?1.15f:-1.15f),
         3f+r*3.4f,-2f),new Vector3(0.3f,1.6f,34f),
         r%2==0?Lapis:Terra,t); }
   // obelisks + sanctuary + sacred lake at the back
   Obelisk(c+new Vector3(-16f,0f,14f),17f);
   Obelisk(c+new Vector3(16f,0f,14f),15f);
   Box("LuxSanctuary",c+new Vector3(0f,4f,17f),
     new Vector3(16f,8f,10f),StoneL,t,false,true);
   Box("LuxSanctuaryRoof",c+new Vector3(0f,8.5f,17f),
     new Vector3(17.6f,1f,11.6f),StoneD,t);
   Box("LuxSanctuaryDoor",c+new Vector3(0f,3f,11.9f),
     new Vector3(3.4f,6f,0.4f),Dark,t,true);
   Box("LuxSanctuarySign",c+new Vector3(0f,9.8f,13f),
     new Vector3(14f,1.7f,0.35f),Navy,t);
   Sign(t,"قدس الأقداس",c+new Vector3(0f,9.8f,12.78f),0f,0.9f,12.5f);
   Box("LuxSacredLake",c+new Vector3(-24f,0.3f,16f),
     new Vector3(13f,0.5f,9f),Turq,t,true);
   Box("LuxSacredLakeRim",c+new Vector3(-24f,0.55f,16f),
     new Vector3(14f,0.35f,10f),StoneD,t);
   Box("LuxSacredLakeWater",c+new Vector3(-24f,0.62f,16f),
     new Vector3(12.4f,0.3f,8.4f),Turq,t,true);
   // colossal statues flanking the gate axis
   foreach(float dx in new[]{-7.5f,7.5f}){
     Box("LuxStatuePlinth",c+new Vector3(dx,0.8f,-14.5f),
       new Vector3(3f,1.6f,3.4f),StoneD,t,false,true);
     Sph("LuxStatueBody",c+new Vector3(dx,3.6f,-14.5f),
       new Vector3(2.2f,4.2f,1.8f),StoneL,t);
     Sph("LuxStatueHead",c+new Vector3(dx,6.4f,-14.5f),
       Vector3.one*1.5f,StoneL,t);
     Box("LuxStatueNemes",c+new Vector3(dx,6.5f,-14.1f),
       new Vector3(2.1f,2f,0.6f),Lapis,t);
     Box("LuxStatueKilt",c+new Vector3(dx,2.4f,-15.5f),
       new Vector3(2f,1.6f,0.5f),Gold,t,true); }
   // fallen column drums + ticket kiosk by the avenue
   for(int i=0;i<3;i++){
     var drum=Cyl("LuxFallenDrum",
       c+new Vector3(24f+i*3.4f,1.1f,-14f+(i%2)*2.5f),2.2f,2.6f,Stone,t);
     drum.transform.localRotation=Quaternion.Euler(90f,0f,i*30f); }
   Box("LuxTicketKiosk",new Vector3(-534f,1.7f,-428f),
     new Vector3(5f,3.4f,4f),Cream,t,false,true);
   Box("LuxTicketRoof",new Vector3(-534f,3.65f,-428f),
     new Vector3(6f,0.5f,5f),Terra,t);
   Box("LuxTicketSign",new Vector3(-534f,4.7f,-428f),
     new Vector3(7f,1.3f,0.3f),Navy,t);
   Sign(t,"تذاكر الكرنك",new Vector3(-534f,4.7f,-428.22f),0f,0.7f,6.2f);
   Sign(t,"تذاكر الكرنك",new Vector3(-534f,4.7f,-427.78f),180f,0.7f,6.2f);
   // photo viewpoint deck on the avenue
   Cyl("LuxPhotoDeck",PhotoPoint+Vector3.up*0.3f,8.5f,0.45f,StoneL,t);
   Box("LuxPhotoSign",PhotoPoint+new Vector3(-6f,2.4f,0f),
     new Vector3(0.3f,1.5f,8f),Terra,t,true);
   Sign(t,"نقطة تصوير الكرنك 📸",
     PhotoPoint+new Vector3(-6.22f,2.4f,0f),90f,0.65f,7.4f);
   Sign(t,"نقطة تصوير الكرنك 📸",
     PhotoPoint+new Vector3(-5.78f,2.4f,0f),-90f,0.65f,7.4f);
   AddLamp(c+new Vector3(0f,12f,-6f),new Color(1f,.8f,.5f),20f,42f); }
  // ---- balloon field (east) ----
  Transform BalloonShell(Transform parent,Color a,Color b,float scale,
      string name){
   var go=new GameObject(name);
   go.transform.SetParent(parent,false);
   var s=go.transform;
   // striped envelope: main sphere + gore stripes + equator band
   Sph("LuxBalloonEnvelope",new Vector3(0f,7.6f,0f),
     new Vector3(8.6f,10.2f,8.6f)*scale,a,s);
   for(int i=0;i<6;i++){ float ang=i/6f*Mathf.PI*2f;
     var gore=Sph("LuxBalloonGore",
       new Vector3(Mathf.Cos(ang)*3.15f*scale,7.6f,
         Mathf.Sin(ang)*3.15f*scale),
       new Vector3(2.15f,9.2f,2.15f)*scale,b,s);
     gore.transform.localRotation=Quaternion.Euler(0f,-ang*57.3f,0f); }
   var band=Cyl("LuxBalloonBand",new Vector3(0f,7.6f,0f),
     8.9f*scale,1.1f*scale,Gold,s,true);
   band.transform.localScale=new Vector3(8.9f*scale,0.55f*scale,8.9f*scale);
   Sph("LuxBalloonCrown",new Vector3(0f,12.9f*scale,0f),
     Vector3.one*1.6f*scale,Gold,s,true);
   // basket + burner + ropes
   Box("LuxBalloonBasket",new Vector3(0f,1.15f,0f),
     new Vector3(2.6f,2.1f,2.6f)*scale,Wood,s,false,true);
   Box("LuxBalloonBasketRim",new Vector3(0f,2.3f,0f),
     new Vector3(2.85f,0.35f,2.85f)*scale,WoodD,s);
   for(int i=0;i<3;i++)
     Box("LuxBalloonBasketBand",new Vector3(0f,0.6f+i*0.7f,0f),
       new Vector3(2.68f,0.22f,2.68f)*scale,Terra,s);
   Cyl("LuxBalloonBurner",new Vector3(0f,3.1f,0f),
     0.8f*scale,1.1f*scale,Steel,s,true);
   Sph("LuxBalloonFlame",new Vector3(0f,3.95f,0f),
     new Vector3(0.7f,1.3f,0.7f)*scale,Glow,s,true);
   foreach(float dx in new[]{-1.15f,1.15f})
     foreach(float dz in new[]{-1.15f,1.15f})
       Beam(s,new Vector3(dx*scale,2.2f,dz*scale),
         new Vector3(dx*2.6f*scale,5.6f,dz*2.6f*scale),0.09f,Dark);
   return s; }
  void BuildBalloonField(){ var t=staticRoot.transform; var c=BalloonField;
   Box("LuxBalloonFieldGround",c+new Vector3(0f,0.1f,0f),
     new Vector3(64f,0.2f,46f),Grass,t,false,true);
   Cyl("LuxBalloonPad",c+Vector3.up*0.28f,17f,0.4f,StoneL,t);
   var ring=Cyl("LuxBalloonPadRing",c+Vector3.up*0.5f,14f,0.16f,Terra,t,true);
   ring.transform.localScale=new Vector3(14f,0.08f,14f);
   for(int i=0;i<8;i++){ float a=i/8f*Mathf.PI*2f;
     Box("LuxPadMarker",c+new Vector3(Mathf.Cos(a)*7.6f,0.55f,
       Mathf.Sin(a)*7.6f),new Vector3(1.4f,0.18f,1.4f),Gold,t,true); }
   // two tethered ambient balloons bobbing over the field
   var amb1=BalloonShell(root.transform,Teal,Yellow,0.82f,"LuxAmbientBalloon1");
   amb1.position=c+new Vector3(-20f,9f,10f);
   ambientBalloons.Add(amb1);
   var amb2=BalloonShell(root.transform,Purple,Pink,0.7f,"LuxAmbientBalloon2");
   amb2.position=c+new Vector3(21f,13f,-9f);
   ambientBalloons.Add(amb2);
   foreach(var amb in ambientBalloons)
     StaticCombiner.Combine(amb,"P273AmbientBalloon",tr=>false);
   // field office, windsock, fuel drums, sign
   Box("LuxBalloonOffice",c+new Vector3(24f,2.2f,14f),
     new Vector3(13f,4.4f,9f),Cream,t,false,true);
   Box("LuxBalloonOfficeRoof",c+new Vector3(24f,4.7f,14f),
     new Vector3(14.4f,0.6f,10.4f),Terra,t);
   Box("LuxBalloonOfficeGlass",c+new Vector3(24f,2.4f,9.4f),
     new Vector3(10f,2.6f,0.3f),Glass,t,true);
   Box("LuxBalloonSignBoard",c+new Vector3(0f,7.6f,-19f),
     new Vector3(30f,2.6f,0.6f),Navy,t);
   Sign(t,"منطاد الأقصر 🎈",c+new Vector3(0f,7.6f,-19.42f),0f,1.4f,28f);
   Sign(t,"منطاد الأقصر 🎈",c+new Vector3(0f,7.6f,-18.58f),180f,1.4f,28f);
   foreach(float dx in new[]{-12f,12f})
     Cyl("LuxBalloonSignPost",c+new Vector3(dx,3.4f,-19f),0.22f,6.8f,Steel,t);
   Cyl("LuxWindsockPole",c+new Vector3(-13f,4f,-13f),0.16f,8f,Steel,t);
   var sock=Sph("LuxWindsock",c+new Vector3(-11.4f,7.7f,-13f),
     new Vector3(3.2f,0.85f,0.85f),Orange,t,true);
   sock.transform.localRotation=Quaternion.Euler(0f,0f,-8f);
   for(int i=0;i<4;i++)
     Cyl("LuxFuelDrum",c+new Vector3(15f+i*2.2f,0.85f,16f),
       1.3f,1.7f,i%2==0?Terra:Teal,t);
   foreach(var p in new[]{c+new Vector3(-27f,0f,-16f),
       c+new Vector3(28f,0f,-16f),c+new Vector3(-27f,0f,17f)})
     Palm(p,7.8f,0.7f);
   AddLamp(c+new Vector3(0f,8f,-6f),new Color(1f,.85f,.6f),16f,34f); }
  void BuildBalloon(){
   var go=new GameObject("LuxBalloon");
   go.transform.SetParent(root.transform,false);
   go.transform.localPosition=BalloonField+Vector3.up*0.5f;
   balloon=BalloonShell(go.transform,Orange,Red,1f,"LuxRideBalloon");
   balloon.localPosition=Vector3.zero;
   balloon.SetParent(go.transform,false);
   go.transform.localPosition=BalloonField+Vector3.up*0.5f;
   balloon=go.transform;
   StaticCombiner.Combine(balloon,"P273Balloon",tr=>false); }
  // ---- bazaar + hotel blocks (north side, facing the corniche) ----
  void LuxBlock(float x,float w,int floors,Color body,
      string sign,Color awning){
   var t=staticRoot.transform; float z=-404f;
   Box("LuxBlockBody",new Vector3(x,floors*1.6f,z),
     new Vector3(w,floors*3.2f,20f),body,t,false,true);
   Box("LuxBlockRoof",new Vector3(x,floors*3.2f+0.35f,z),
     new Vector3(w+1.4f,0.7f,21.4f),Terra,t);
   Box("LuxBlockBase",new Vector3(x,0.8f,z),
     new Vector3(w+1f,1.6f,21f),StoneD,t);
   int cols=Mathf.Max(3,(int)(w/6f));
   for(int f=0;f<floors;f++){ float y=3.6f+f*3.2f;
     Box("LuxBlockBand",new Vector3(x,y-1.5f,z-10.15f),
       new Vector3(w+0.3f,0.35f,0.3f),Cream,t);
     for(int i=0;i<cols;i++){
       float wx=x-w/2f+(i+0.5f)*(w/cols);
       Box("LuxBlockWindow",new Vector3(wx,y,z-10.1f),
         new Vector3(2.6f,2f,0.2f),Glass,t,f==0);
       Box("LuxBlockBalcony",new Vector3(wx,y-1.25f,z-10.9f),
         new Vector3(3.4f,0.24f,1.7f),Cream,t);
       Box("LuxBlockRail",new Vector3(wx,y-0.65f,z-11.7f),
         new Vector3(3.4f,1f,0.14f),Teal,t);
       if((f+i)%3==0)
         Box("LuxBlockAc",new Vector3(wx+1.7f,y-0.9f,z-10.5f),
           new Vector3(0.8f,0.7f,0.7f),Steel,t); } }
   Box("LuxCafeGlass",new Vector3(x,1.9f,z-10.15f),
     new Vector3(w-6f,3.4f,0.3f),Glass,t,true);
   var awn=Box("LuxCafeAwning",new Vector3(x,3.9f,z-12.4f),
     new Vector3(w-4f,0.24f,4.6f),awning,t);
   awn.transform.localRotation=Quaternion.Euler(-14f,0f,0f);
   Box("LuxCafeSignBoard",new Vector3(x,5.1f,z-10.4f),
     new Vector3(Mathf.Min(w-2f,26f),1.7f,0.35f),Navy,t,true);
   Sign(t,sign,new Vector3(x,5.1f,z-10.65f),0f,0.85f,
     Mathf.Min(w-4f,24f));
   for(int i=0;i<3;i++){
     float tx=x-w/2f+5f+i*(w-10f)/2f;
     Cyl("LuxCafeTable",new Vector3(tx,0.95f,z-15.5f),1.9f,0.14f,White,t);
     Cyl("LuxCafeTableLeg",new Vector3(tx,0.5f,z-15.5f),0.16f,0.95f,Steel,t);
     Cyl("LuxCafeUmbrellaPole",new Vector3(tx,1.9f,z-15.5f),0.1f,2.6f,WoodD,t);
     var um=Cyl("LuxCafeUmbrella",new Vector3(tx,3.3f,z-15.5f),
       3.4f,0.5f,awning,t);
     um.transform.localScale=new Vector3(3.4f,0.26f,3.4f); } }
  void BuildBazaarBlocks(){ var t=staticRoot.transform;
   LuxBlock(-500f,24f,5,White,"فندق النيل الأقصر",Teal);
   LuxBlock(-436f,28f,4,new Color(.92f,.86f,.74f),
     "بازار الأقصر السياحي 🏺",Pink);
   LuxBlock(-344f,22f,5,White,"كافيه الكرنك ☕",Orange);
   LuxBlock(-592f,24f,4,new Color(.88f,.90f,.92f),
     "فندق وادي الملوك",Sky);
   // bazaar stalls in front of the bazaar block: scarabs, statues,
   // carpets, alabaster vases under coloured awnings
   Color[] sc={Pink,Sky,Yellow,Teal,Orange,Purple};
   for(int i=0;i<6;i++){
     float x=-446.5f+(i%3)*10.5f, z=-419.5f;
     Box("LuxBazaarStall",new Vector3(x,0.8f,z),
       new Vector3(7.5f,1.6f,3.4f),Wood,t,false,true);
     Box("LuxBazaarCloth",new Vector3(x,1.68f,z),
       new Vector3(7.1f,0.2f,3f),sc[i],t,true);
     for(int k=0;k<4;k++){
       Sph("LuxScarab",new Vector3(x-2.6f+k*1.7f,1.95f,z-0.6f),
         Vector3.one*0.42f,k%2==0?Turq:Lapis,t,true);
       Cyl("LuxAlabasterVase",new Vector3(x-2.6f+k*1.7f,2.15f,z+0.75f),
         0.55f,0.85f,Cream,t); }
     var carpet=Box("LuxCarpet",new Vector3(x+3.2f,1.9f,z+1.2f),
       new Vector3(0.18f,3.4f,2.2f),sc[(i+2)%6],t);
     carpet.transform.localRotation=Quaternion.Euler(0f,0f,6f);
     foreach(float dx in new[]{-3.4f,3.4f})
       Cyl("LuxBazaarPost",new Vector3(x+dx,2.4f,z+1.4f),0.12f,4.8f,WoodD,t);
     var awn=Box("LuxBazaarAwning",new Vector3(x,4.7f,z),
       new Vector3(8.4f,0.22f,4.6f),sc[i],t);
     awn.transform.localRotation=Quaternion.Euler(-10f,0f,0f);
     Box("LuxBazaarCrate",new Vector3(x-4.6f,0.55f,z-1.6f),
       new Vector3(2.2f,1.1f,2.2f),i%2==0?Wood:Teal,t); }
   Box("LuxBazaarMenuBoard",BazaarPos+new Vector3(14f,1.7f,-12f),
     new Vector3(0.25f,2.6f,4f),Navy,t);
   Sign(t,"جعارين وتماثيل 🏺",BazaarPos+new Vector3(14.2f,1.9f,-12f),
     -90f,0.55f,3.7f);
   AddLamp(BazaarPos+new Vector3(0f,6f,-14f),
     new Color(1f,.8f,.55f),15f,30f); }
  void BuildParking(){ var t=staticRoot.transform;
   // marked asphalt bays north of the corniche sidewalk (ready
   // cars inside the lines on asphalt, never on a sidewalk)
   Box("LuxParkingApron",new Vector3(-500f,0.055f,-424f),
     new Vector3(56f,0.05f,11f),Asphalt,t);
   Box("LuxParkingApronE",new Vector3(-420f,0.055f,-424f),
     new Vector3(56f,0.05f,11f),Asphalt,t);
   for(int i=0;i<8;i++)
     Box("LuxBayLine",new Vector3(-525.6f+i*7.3f,0.1f,-424f),
       new Vector3(0.25f,0.02f,10.4f),Cream,t);
   for(int i=0;i<8;i++)
     Box("LuxBayLineE",new Vector3(-445.6f+i*7.3f,0.1f,-424f),
       new Vector3(0.25f,0.02f,10.4f),Cream,t);
   Box("LuxParkingSignBoard",new Vector3(-500f,3.2f,-430.2f),
     new Vector3(12f,1.7f,0.3f),Gold,t,true);
   Sign(t,"موقف الكرنك",new Vector3(-500f,3.2f,-430.55f),0f,0.65f,11f);
   Cyl("LuxParkingSignPost",new Vector3(-500f,1.5f,-430.2f),0.18f,3f,Steel,t);
   string[] models={"CarSedan","Taxi","CarHatch","Microbus",
     "CarSUV","Taxi","CarSedan","CarHatch"};
   float[] xs={-521.9f,-507.3f,-492.7f,-478.1f,
     -441.9f,-427.3f,-412.7f,-398.1f};
   for(int i=0;i<models.Length;i++){
     var prefab=Resources.Load<GameObject>("Models/"+models[i]);
     if(!prefab) continue;
     var go=Object.Instantiate(prefab,carsRoot.transform);
     go.name="LuxParkedCar_"+models[i];
     var pos=new Vector3(xs[i],0f,-424f);
     go.transform.localPosition=pos;
     go.transform.rotation=Quaternion.Euler(-90f,0f,0f);
     go.transform.localScale=Vector3.one*100f;
     foreach(var col in go.GetComponentsInChildren<Collider>()) Destroy(col);
     ParkedCarPositions.Add(pos); ParkedCars++; } }
  // ---- horse carriage (hantour) ----
  void BuildCarriage(){
   var go=new GameObject("LuxCarriage");
   go.transform.SetParent(root.transform,false);
   go.transform.localPosition=CarriageStation;
   carriage=go.transform;
   var s=carriage;
   // horse (primitive shell: no horse mesh in Assets, see header)
   var horse=new GameObject("LuxHorse");
   horse.transform.SetParent(s,false);
   horse.transform.localPosition=new Vector3(3.6f,0f,0f);
   var hs=horse.transform;
   Sph("LuxHorseBody",new Vector3(0f,1.55f,0f),
     new Vector3(2.5f,1.15f,1.05f),HorseC,hs);
   Sph("LuxHorseChest",new Vector3(1.15f,1.6f,0f),
     Vector3.one*1.05f,HorseC,hs);
   var headGo=new GameObject("LuxHorseHead");
   headGo.transform.SetParent(hs,false);
   headGo.transform.localPosition=new Vector3(1.55f,2.05f,0f);
   horseHead=headGo.transform;
   Beam(horseHead,Vector3.zero,new Vector3(0.75f,0.75f,0f),0.52f,HorseC);
   var muzzle=Sph("LuxHorseMuzzle",new Vector3(1.15f,0.72f,0f),
     new Vector3(1.05f,0.55f,0.55f),HorseC,horseHead);
   muzzle.transform.localRotation=Quaternion.Euler(0f,0f,-18f);
   foreach(float dz in new[]{-0.22f,0.22f}){
     var ear=Sph("LuxHorseEar",new Vector3(0.62f,1.32f,dz),
       new Vector3(0.18f,0.5f,0.18f),HorseD,horseHead);
     ear.transform.localRotation=Quaternion.Euler(0f,0f,-12f);
     Sph("LuxHorseEye",new Vector3(0.95f,0.95f,dz*1.9f),
       Vector3.one*0.16f,Dark,horseHead,true); }
   Box("LuxHorseMane",new Vector3(0.28f,0.62f,0f),
     new Vector3(1.15f,0.95f,0.2f),HorseD,horseHead);
   Box("LuxHorseBlinkerBand",new Vector3(0.92f,0.92f,0f),
     new Vector3(0.3f,0.5f,0.95f),Red,horseHead,true);
   Sph("LuxHorsePlume",new Vector3(0.7f,1.55f,0f),
     Vector3.one*0.42f,Pink,horseHead,true);
   foreach(var (lx,lz) in new[]{(0.95f,-0.36f),(0.95f,0.36f),
       (-0.95f,-0.36f),(-0.95f,0.36f)}){
     var leg=new GameObject("LuxHorseLeg");
     leg.transform.SetParent(hs,false);
     leg.transform.localPosition=new Vector3(lx,1.35f,lz);
     Cyl("LuxHorseLegUpper",new Vector3(0f,-0.42f,0f),0.34f,0.85f,
       HorseC,leg.transform);
     Cyl("LuxHorseLegLower",new Vector3(0.05f,-1.02f,0f),0.24f,0.7f,
       HorseD,leg.transform);
     Box("LuxHorseHoof",new Vector3(0.1f,-1.38f,0f),
       new Vector3(0.42f,0.16f,0.3f),Dark,leg.transform);
     horseLegs.Add(leg.transform); }
   var tail=BeamRet(hs,new Vector3(-1.3f,1.85f,0f),
     new Vector3(-1.85f,0.75f,0f),0.3f,HorseD);
   Box("LuxHorseSaddle",new Vector3(-0.1f,2.12f,0f),
     new Vector3(1.15f,0.3f,1.2f),Red,hs,true);
   Box("LuxHorseBlanket",new Vector3(-0.1f,1.92f,0f),
     new Vector3(1.35f,0.55f,1.28f),Purple,hs);
   foreach(float dz in new[]{-0.58f,0.58f})
     Beam(s,new Vector3(2.6f,1.35f,dz),new Vector3(0.4f,1.15f,dz*1.7f),
       0.1f,WoodD);
   // carriage cabin: bench, canopy, lanterns, big spoked wheels
   Box("LuxCarriageFloor",new Vector3(-1.1f,1.05f,0f),
     new Vector3(3.2f,0.28f,2.3f),WoodD,s,false,true);
   Box("LuxCarriageBench",new Vector3(-1.7f,1.65f,0f),
     new Vector3(1.15f,0.35f,2.05f),Red,s,true);
   Box("LuxCarriageBackrest",new Vector3(-2.35f,2.25f,0f),
     new Vector3(0.32f,1.25f,2.05f),Red,s);
   Box("LuxCarriageDriverBench",new Vector3(0.15f,1.95f,0f),
     new Vector3(0.85f,0.3f,1.9f),Teal,s);
   Box("LuxCarriageDash",new Vector3(0.75f,1.75f,0f),
     new Vector3(0.24f,1.15f,2.15f),Wood,s);
   foreach(float dz in new[]{-1.08f,1.08f}){
     Box("LuxCarriageSide",new Vector3(-1.1f,1.5f,dz),
       new Vector3(3.1f,0.75f,0.16f),Terra,s,true);
     Cyl("LuxCarriageCanopyPost",new Vector3(-2.45f,2.9f,dz),
       0.1f,2.4f,WoodD,s);
     Cyl("LuxCarriageCanopyPost",new Vector3(0.35f,2.9f,dz),
       0.1f,2.4f,WoodD,s);
     Sph("LuxCarriageLantern",new Vector3(0.85f,2.55f,dz*1.05f),
       Vector3.one*0.4f,Glow,s,true);
     Cyl("LuxCarriageLanternCap",new Vector3(0.85f,2.85f,dz*1.05f),
       0.42f,0.3f,Gold,s,true); }
   var canopy=Box("LuxCarriageCanopy",new Vector3(-1.05f,4.2f,0f),
     new Vector3(3.7f,0.24f,2.7f),Purple,s);
   canopy.transform.localRotation=Quaternion.Euler(0f,0f,3f);
   for(int i=0;i<5;i++)
     Box("LuxCarriageValance",new Vector3(-2.7f+i*0.85f,3.95f,1.36f),
       new Vector3(0.6f,0.45f,0.1f),i%2==0?Gold:Pink,s,true);
   Box("LuxCarriageSign",new Vector3(-2.78f,2.5f,0f),
     new Vector3(0.18f,1.1f,2f),Navy,s,true);
   Sign(s,"حنطور الأقصر 🐴",new Vector3(-2.92f,2.5f,0f),90f,0.5f,1.85f);
   foreach(float dz in new[]{-1.22f,1.22f}){
     var wheel=new GameObject("LuxCarriageWheel");
     wheel.transform.SetParent(s,false);
     wheel.transform.localPosition=new Vector3(-1.55f,1.05f,dz);
     var ws=wheel.transform;
     var rim=Cyl("LuxWheelRim",Vector3.zero,2.1f,0.16f,WoodD,ws);
     rim.transform.localRotation=Quaternion.Euler(90f,0f,0f);
     rim.transform.localScale=new Vector3(2.1f,0.08f,2.1f);
     for(int i=0;i<6;i++){ float a=i/6f*Mathf.PI;
       var spoke=Box("LuxWheelSpoke",Vector3.zero,
         new Vector3(1.95f,0.13f,0.13f),Gold,ws,true);
       spoke.transform.localRotation=Quaternion.Euler(0f,0f,a*57.3f); }
     Sph("LuxWheelHub",Vector3.zero,Vector3.one*0.42f,Terra,ws,true);
     carriageWheels.Add(ws); }
   Cyl("LuxCarriageAxle",new Vector3(-1.55f,1.05f,0f),0.18f,2.5f,Steel,s)
     .transform.localRotation=Quaternion.Euler(90f,0f,0f);
   // driver: ready model seated on the front bench
   var driver=new GameObject("LuxCarriageDriver");
   driver.transform.SetParent(s,false);
   driver.transform.localPosition=new Vector3(0.15f,1.35f,0.45f);
   driver.transform.localRotation=Quaternion.Euler(0f,90f,0f);
   var dvis=new GameObject("Visual");
   dvis.transform.SetParent(driver.transform,false);
   dvis.transform.localPosition=new Vector3(0f,0.74f/0.81f,0f);
   OjolEgypt.AI.PedestrianVariants.TryModelPed(dvis,"PedGalabeya",0.81f,
     false,1.78f);
   StaticCombiner.Combine(s,"P273Carriage",
     tr=>tr.name=="SignText"||tr.name=="LuxHorseLeg"
       ||tr.name=="LuxCarriageWheel"||tr.name=="LuxHorseHead"
       ||tr.name=="LuxCarriageDriver"); }
  Transform BeamRet(Transform parent,Vector3 a,Vector3 b,float thick,Color c){
   Beam(parent,a,b,thick,c); return parent; }
  // ---- Nile + far bank ----
  void BuildNile(){ var t=nileRoot.transform;
   Box("LuxNile",new Vector3(-468f,-0.06f,-566f),
     new Vector3(360f,0.12f,160f),Nile,t);
   Box("LuxNileShallow",new Vector3(-468f,0f,-500f),
     new Vector3(330f,0.1f,26f),Turq,t);
   Box("LuxNileDeepBand",new Vector3(-468f,0.01f,-612f),
     new Vector3(360f,0.1f,70f),NileDeep,t);
   for(int row=0;row<2;row++)
     for(int i=0;i<3;i++){
       var w=Box("LuxWaveFoam",
         new Vector3(-570f+i*95f+(row%2)*30f,0.09f,-492f-row*5f),
         new Vector3(38f,0.07f,0.8f),new Color(.78f,.93f,.92f),t);
       waves.Add(w.transform); }
   // feluccas with cream sails drifting on the river
   foreach(var (bx,bz,ry) in new[]{(-556f,-548f,20f),
       (-430f,-572f,-16f),(-352f,-540f,-30f)}){
     var boat=new GameObject("LuxFelucca");
     boat.transform.SetParent(t,false);
     boat.transform.localPosition=new Vector3(bx,0f,bz);
     boat.transform.localRotation=Quaternion.Euler(0f,ry,0f);
     var bs=boat.transform;
     Sph("LuxBoatHull",new Vector3(0f,0.5f,0f),
       new Vector3(1.9f,1f,6.4f),White,bs);
     Box("LuxBoatStripe",new Vector3(0f,0.75f,0f),
       new Vector3(1.95f,0.35f,5.6f),Terra,bs);
     Cyl("LuxBoatMast",new Vector3(0f,4.4f,0.4f),0.16f,8.4f,WoodD,bs);
     var sail=Box("LuxBoatSail",new Vector3(0f,4.6f,-0.9f),
       new Vector3(0.1f,6.6f,3.4f),Cream,bs);
     sail.transform.localRotation=Quaternion.Euler(0f,0f,4f);
     var jib=Box("LuxBoatJib",new Vector3(0f,3.8f,2f),
       new Vector3(0.1f,5f,2.2f),White,bs);
     jib.transform.localRotation=Quaternion.Euler(0f,0f,-5f); }
   // far bank: green strip, palms, Theban hills, Hatshepsut terraces
   Box("LuxFarBank",new Vector3(-468f,0.15f,-638f),
     new Vector3(360f,0.6f,26f),Grass,t);
   for(int i=0;i<9;i++){
     float x=-596f+i*32f;
     Beam(t,new Vector3(x,0f,-632f),new Vector3(x+0.7f,7.5f,-632f),
       0.4f,WoodD);
     Sph("LuxFarPalmTop",new Vector3(x+0.7f,8f,-632f),
       new Vector3(5.5f,1.6f,5.5f),PalmG,t); }
   for(int i=0;i<5;i++){
     float x=-610f+i*72f;
     Sph("LuxThebanHill",new Vector3(x,2f,-668f),
       new Vector3(86f,34f+(i%3)*9f,44f),i%2==0?Hill:SandD,t); }
   for(int i=0;i<3;i++)
     Box("LuxHatshepsutTerrace",new Vector3(-548f,3f+i*4.4f,-652f+i*3f),
       new Vector3(56f-i*12f,3.2f,9f),StoneL,t);
   for(int i=0;i<9;i++)
     Box("LuxHatshepsutColonnade",new Vector3(-572f+i*6f,4.6f,-646f),
       new Vector3(1.6f,5.5f,1.6f),Stone,t);
   flashGo=Sph("LuxPhotoFlash",Vector3.zero,Vector3.one*0.9f,White,
     transform,true);
   flashGo.transform.position=PhotoPoint+Vector3.up*3.2f;
   flashGo.SetActive(false); }
  // ---- people: ready models only ----
  Person MakePerson(string model,Vector3 pos,float yaw,bool female,int kind){
   var go=new GameObject("LuxPerson_"+model);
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
   peopleRoot=new GameObject("LuxPeople");
   peopleRoot.transform.SetParent(transform,false);
   string[] models={"PedCasual","PedWoman","PedHijab","PedHoodie",
     "PedBusiness","PedHijabGirl","PedGalabeya","PedAbaya"};
   for(int i=0;i<4;i++)
     MakePerson(models[i%8],new Vector3(-540f+i*44f,0.15f,-478f),
       i%2==0?90f:-90f,i%3==0,1);
   MakePerson("PedWoman",new Vector3(-546f,0.15f,-426f),180f,true,2);
   MakePerson("PedBusiness",new Vector3(-552f,0.15f,-414f),180f,false,0);
   MakePerson("PedHijab",new Vector3(-386f,0.3f,-410f),0f,true,2);
   MakePerson("PedHoodie",new Vector3(-376f,0.3f,-396f),90f,false,0);
   MakePerson("PedGalabeya",new Vector3(-434f,0.1f,-418f),180f,false,0);
   MakePerson("PedWorker",new Vector3(-446f,0.1f,-418f),180f,false,0);
   MakePerson("PedCasual",new Vector3(-498f,0.6f,-450f),0f,false,0);
   MakePerson("PedWoman",new Vector3(-504f,0.6f,-450f),20f,true,0);
   MakePerson("PedBusiness",new Vector3(-502f,0.1f,-421f),180f,false,0);
   MakePerson("PedHijabGirl",new Vector3(-420f,0.1f,-421f),180f,true,0);
   MakePerson("PedCasual",new Vector3(-468f,0.15f,-482f),0f,false,0); }
  void BuildTraffic(){
   // ready-model cars cruising the corniche road both ways,
   // wrapping at the district ends (never on the sidewalk)
   string[] models={"Taxi","CarSedan","CarHatch","Microbus"};
   for(int i=0;i<4;i++){
     var prefab=Resources.Load<GameObject>("Models/"+models[i]);
     if(!prefab)continue;
     var holder=new GameObject("LuxTrafficCar_"+models[i]);
     holder.transform.SetParent(root.transform,false);
     float lane=i%2==0?-445f:-439f;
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
  bool ReadyOnFoot(){
   if(Busy){ Toast("استنى المشوار يخلص الأول 🎈"); return false; }
   if(player&&player.Riding){
     Toast("انزل من الموتوسيكل الأول (F) 🏍️"); return false; }
   return true; }
  void LockPlayer(bool on){
   if(!player)return;
   player.enabled=!on;
   if(player.cc)player.cc.enabled=!on;
   if(!on&&player.Rig)player.Rig.Snap(); }
  void Bell(){
   if(AudioManager.I)AudioManager.I.PlayAt(BalloonPos,"offer_ping",0.85f,1.5f); }
  static float Smooth(float u){ u=Mathf.Clamp01(u);
   return u*u*(3f-2f*u); }
  public bool StartBalloon(){
   if(!ReadyOnFoot())return false;
   if(!EconomySystem.Spend(BalloonFare)){
     Toast($"معكش {BalloonFare} ج.م لتذكرة المنطاد 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   BalloonState="boarding"; rideT=0f; BalloonProgress=0f;
   camT=0f; camView=0;
   LockPlayer(true);
   if(player)player.transform.position=
     BalloonField+new Vector3(0f,0.9f,-8f);
   pillT=0f; UpdatePill(0f);
   Toast($"تذكرة منطاد 🎈 -{BalloonFare} ج.م — اركب السلة يا كابتن");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  void StepBalloon(float dt){
   if(!BalloonRiding)return;
   rideT+=dt; camT+=dt;
   if(camT>6f){ camT=0f; camView=(camView+1)%3; }
   Vector3 fieldTop=BalloonField+Vector3.up*48f;
   switch(BalloonState){
    case "boarding": {
     float u=Smooth(rideT/1.6f);
     if(player)player.transform.position=Vector3.Lerp(
       BalloonField+new Vector3(0f,0.9f,-8f),
       BalloonPos+new Vector3(0f,1.6f,0f),u);
     if(rideT>=2.2f){ BalloonState="ascending"; rideT=0f; Bell();
       Toast("المنطاد بيطلع 🎈 الأقصر من فوق حاجة تانية"); }
     break; }
    case "ascending": {
     float u=Mathf.Clamp01(rideT/6f); BalloonProgress=u*0.2f;
     if(balloon)balloon.position=Vector3.Lerp(
       BalloonField+Vector3.up*0.5f,fieldTop,Smooth(u))
       +new Vector3(Mathf.Sin(timeAcc*0.7f)*1.2f,0f,
         Mathf.Cos(timeAcc*0.6f)*1.2f)*(1f-u);
     SeatInBalloon();
     if(u>=1f){ BalloonState="drifting"; rideT=0f;
       Toast("فوق النيل دلوقتي 🎈 بص على الفلوكات والمعبد"); }
     break; }
    case "drifting": {
     float u=Mathf.Clamp01(rideT/18f);
     BalloonProgress=0.2f+u*0.6f;
     Vector3[] pts={fieldTop,
       new Vector3(-468f,54f,-525f),
       new Vector3(-548f,50f,-410f),fieldTop};
     float seg=u*3f; int si=Mathf.Min(2,(int)seg);
     float su=Smooth(seg-si);
     Vector3 pos=Vector3.Lerp(pts[si],pts[si+1],su);
     pos.y+=Mathf.Sin(timeAcc*0.9f)*1.1f;
     if(balloon){ balloon.position=pos;
       balloon.rotation=Quaternion.Euler(
         Mathf.Sin(timeAcc*0.5f)*2.2f,timeAcc*4f,
         Mathf.Cos(timeAcc*0.45f)*2.2f); }
     SeatInBalloon();
     if(u>=1f){ BalloonState="descending"; rideT=0f; Bell();
       Toast("بننزل على ميدان المنطاد 🎈 امسك نفسك"); }
     break; }
    case "descending": {
     float u=Mathf.Clamp01(rideT/6f);
     BalloonProgress=0.8f+u*0.2f;
     if(balloon){ balloon.position=Vector3.Lerp(fieldTop,
       BalloonField+Vector3.up*0.5f,Smooth(u));
       balloon.rotation=Quaternion.Lerp(balloon.rotation,
         Quaternion.identity,dt*1.5f); }
     SeatInBalloon();
     if(u>=1f){ BalloonState="alighting"; rideT=0f;
       Toast("وصلنا الأرض 🎈 انزل على مهلك يا كابتن"); }
     break; }
    case "alighting": {
     float u=Smooth(rideT/1.6f);
     if(player)player.transform.position=Vector3.Lerp(
       BalloonPos+new Vector3(0f,1.6f,0f),
       BalloonField+new Vector3(0f,0.9f,-8f),u);
     if(rideT>=2.2f){
       BalloonState="idle"; BalloonProgress=0f;
       var d=SaveSystem.Data;
       d.luxBalloon++; EconomySystem.AddXp(30); SaveSystem.Save();
       if(player)player.transform.rotation=
         Quaternion.Euler(0f,180f,0f);
       LockPlayer(false);
       if(pill)pill.SetActive(false);
       Toast("رحلة المنطاد خلصت 🎈 الأقصر من السما تحفة");
       if(AudioManager.I)AudioManager.I.Pickup();
       RefreshPanel(); }
     break; }
   } }
  void SeatInBalloon(){
   if(!player)return;
   player.transform.position=BalloonPos+new Vector3(0f,1.6f,0f);
   player.transform.rotation=Quaternion.Euler(0f,
     Mathf.Sin(timeAcc*0.25f)*120f,0f); }
  public bool StartCarriage(){
   if(!ReadyOnFoot())return false;
   if(!EconomySystem.Spend(CarriageFare)){
     Toast($"معكش {CarriageFare} ج.م لأجرة الحنطور 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   CarriageState="boarding"; rideT=0f; CarriageProgress=0f;
   camT=0f; camView=0;
   LockPlayer(true);
   if(player)player.transform.position=
     new Vector3(-500f,1.2f,-450.4f);
   pillT=0f; UpdatePill(0f);
   Toast($"أجرة حنطور 🐴 -{CarriageFare} ج.م — اركب جنب الأسطى");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  void StepCarriage(float dt){
   if(!CarriageRiding)return;
   rideT+=dt; camT+=dt;
   if(camT>6f){ camT=0f; camView=(camView+1)%3; }
   switch(CarriageState){
    case "boarding": {
     float u=Smooth(rideT/1.6f);
     if(player)player.transform.position=Vector3.Lerp(
       new Vector3(-500f,1.2f,-450.4f),SeatPos(),u);
     if(rideT>=2.2f){ CarriageState="riding"; rideT=0f;
       Toast("الحنطور اتحرك على الكورنيش 🐴 هوا النيل يرد الروح"); }
     break; }
    case "riding": {
     // east along the track, U-turn, west back, U-turn to station
     float total=34f; float u=Mathf.Clamp01(rideT/total);
     CarriageProgress=u;
     Vector3 pos; float heading;
     if(rideT<14f){ float k=rideT/14f;
       pos=new Vector3(Mathf.Lerp(-500f,-402f,
         Smooth(k)*0.2f+k*0.8f),0f,CarriageTrackZ);
       heading=90f; }
     else if(rideT<17f){ float k=(rideT-14f)/3f;
       float a=Mathf.Lerp(0f,Mathf.PI,Smooth(k));
       pos=new Vector3(-402f+Mathf.Sin(a)*2f,0f,
         CarriageTrackZ-2f+Mathf.Cos(a)*2f);
       heading=Mathf.Lerp(90f,270f,Smooth(k)); }
     else if(rideT<31f){ float k=(rideT-17f)/14f;
       pos=new Vector3(Mathf.Lerp(-402f,-500f,
         Smooth(k)*0.2f+k*0.8f),0f,CarriageTrackZ-4f);
       heading=270f; }
     else { float k=Mathf.Clamp01((rideT-31f)/3f);
       float a=Mathf.Lerp(0f,Mathf.PI,Smooth(k));
       pos=new Vector3(-500f-Mathf.Sin(a)*2f,0f,
         CarriageTrackZ-2f-Mathf.Cos(a)*2f);
       heading=Mathf.Lerp(270f,450f,Smooth(k)); }
     if(carriage){ carriage.position=pos
         +Vector3.up*(Mathf.Abs(Mathf.Sin(timeAcc*7f))*0.05f);
       carriage.rotation=Quaternion.Euler(0f,heading-90f,0f); }
     // trot: diagonal leg pairs + bobbing head + rolling wheels
     for(int i=0;i<horseLegs.Count;i++){
       float ph=(i==0||i==3)?0f:Mathf.PI;
       horseLegs[i].localRotation=Quaternion.Euler(0f,0f,
         Mathf.Sin(timeAcc*7f+ph)*0.5f); }
     if(horseHead)horseHead.localRotation=Quaternion.Euler(0f,0f,
       Mathf.Sin(timeAcc*7f)*0.09f);
     foreach(var w in carriageWheels)
       if(w)w.Rotate(0f,0f,-dt*380f);
     if(player){ player.transform.position=SeatPos();
       player.transform.rotation=Quaternion.Euler(0f,heading,0f); }
     if(u>=1f){ CarriageState="alighting"; rideT=0f;
       if(carriage){ carriage.position=CarriageStation;
         carriage.rotation=Quaternion.identity; }
       Toast("وصلنا محطة الحنطور 🐴 انزل يا كابتن"); }
     break; }
    case "alighting": {
     float u=Smooth(rideT/1.6f);
     if(player)player.transform.position=Vector3.Lerp(SeatPos(),
       new Vector3(-500f,1.2f,-450.4f),u);
     if(rideT>=2.2f){
       CarriageState="idle"; CarriageProgress=0f;
       var d=SaveSystem.Data;
       d.luxCarriage++; EconomySystem.AddXp(18); SaveSystem.Save();
       if(player)player.transform.rotation=
         Quaternion.Euler(0f,0f,0f);
       LockPlayer(false);
       if(pill)pill.SetActive(false);
       Toast("لفة الحنطور خلصت 🐴 الكورنيش بالليل أحلى");
       if(AudioManager.I)AudioManager.I.Pickup();
       RefreshPanel(); }
     break; }
   } }
  Vector3 SeatPos()=>carriage
    ?carriage.TransformPoint(new Vector3(-1.7f,2.05f,-0.5f))
    :CarriageStation+Vector3.up*2f;
  public bool BuySouvenir(){
   if(Busy)return false;
   if(!EconomySystem.Spend(SouvenirPrice)){
     Toast($"الهدية التذكارية بـ{SouvenirPrice} ج.م، فلوسك مش مكفية 🏺");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   var d=SaveSystem.Data;
   d.stamina=Mathf.Min(100f,d.stamina+25f);
   d.luxSouvenir++; EconomySystem.AddXp(10); SaveSystem.Save();
   Toast($"اشتريت جعران فرعوني من البازار 🏺 -{SouvenirPrice} ج.م • هداياك {d.luxSouvenir}");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  public bool TakeTemplePhoto(){
   Vector3 pp=player?player.transform.position:Vector3.zero;
   if(Vector3.Distance(pp,Centre)>170f){
     Toast("روح الأقصر الأول عشان تصوّر عند الكرنك 📸"); return false; }
   if(photoCooldown>0f){
     Toast("السياح بيظبطوا نفسهم للصورة اللي جاية 📸"); return false; }
   photoCooldown=20f; flashT=0.35f;
   if(flashGo)flashGo.SetActive(true);
   var d=SaveSystem.Data;
   EconomySystem.Earn(PhotoPay,"luxor karnak photo");
   EconomySystem.AddXp(15);
   d.luxPhotos++; d.luxEarned+=PhotoPay; SaveSystem.Save();
   Toast($"صوّرت السياح عند معبد الكرنك 📸 +{PhotoPay} ج.م • صورك {d.luxPhotos}");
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
     bool on=nearDist<340f||Busy;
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
   StepBalloon(dt);
   StepCarriage(dt);
   UpdatePill(dt);
   if(!visible)return;
   for(int i=0;i<ambientBalloons.Count;i++){
     var amb=ambientBalloons[i]; if(!amb)continue;
     float baseY=i==0?9f:13f;
     amb.localPosition=new Vector3(amb.localPosition.x,
       baseY+Mathf.Sin(timeAcc*0.55f+i*2.1f)*1.6f,
       amb.localPosition.z);
     amb.localRotation=Quaternion.Euler(
       Mathf.Sin(timeAcc*0.4f+i)*2f,timeAcc*3f+i*40f,0f); }
   for(int i=0;i<waves.Count;i++){
     var w=waves[i]; if(!w)continue;
     float ph=timeAcc*0.85f+i*0.9f;
     w.localPosition=new Vector3(w.localPosition.x,0.09f,
       -(i/3)*5f-492f+Mathf.Sin(ph)*1.6f); }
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
   Vector3 bp=BalloonRiding?BalloonPos:CarriagePos;
   Vector3 eye,look;
   if(BalloonRiding){
     switch(camView%3){
      case 1: eye=bp+new Vector3(26f,10f,-26f);
        look=bp+Vector3.up*6f; break;
      case 2: { float a=timeAcc*0.16f;
        eye=bp+new Vector3(Mathf.Sin(a)*38f,14f,Mathf.Cos(a)*38f);
        look=bp+Vector3.up*5f; break; }
      default: eye=bp+new Vector3(-30f,8f,24f);
        look=bp+Vector3.up*6f; break; } }
   else{
     float heading=carriage?carriage.eulerAngles.y+90f:90f;
     Vector3 fwd=Quaternion.Euler(0f,heading,0f)*Vector3.forward;
     Vector3 right=Quaternion.Euler(0f,heading,0f)*Vector3.right;
     switch(camView%3){
      case 1: eye=bp+fwd*16f+Vector3.up*4f+right*5f;
        look=bp+Vector3.up*2f; break;
      case 2: { float a=timeAcc*0.2f;
        eye=bp+new Vector3(Mathf.Sin(a)*24f,10f,Mathf.Cos(a)*24f);
        look=bp+Vector3.up*1.8f; break; }
      default: eye=bp+right*15f+Vector3.up*5f-fwd*4f;
        look=bp+Vector3.up*2f; break; } }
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
   if(BalloonRiding){
     pillTitle.text=ArabicShaper.Shape("🎈 منطاد الأقصر");
     pillBody.text=ArabicShaper.Shape(
       (BalloonState=="boarding"?"اركب السلة، الباب مفتوح"
         :BalloonState=="ascending"?"بنطلع فوق الأقصر"
         :BalloonState=="descending"?"بننزل على الميدان"
         :BalloonState=="alighting"?"وصلنا، انزل على مهلك"
         :"فوق النيل والمعبد")
       +$"\nارتفاع {(int)BalloonAltitude} متر • خلصت {(int)(BalloonProgress*100f)}٪"); }
   else{
     pillTitle.text=ArabicShaper.Shape("🐴 حنطور الأقصر");
     pillBody.text=ArabicShaper.Shape(
       (CarriageState=="boarding"?"اركب جنب الأسطى"
         :CarriageState=="alighting"?"وصلنا، انزل على مهلك"
         :"على كورنيش النيل")
       +$"\nخلصت {(int)(CarriageProgress*100f)}٪ من اللفة"); } }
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
   img.color=new Color(.30f,.14f,.05f,.97f);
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
   pill=new GameObject("HudPill_Lux273");
   pill.transform.SetParent(rootC,false);
   var prt=pill.AddComponent<RectTransform>();
   prt.anchorMin=prt.anchorMax=new Vector2(0f,0.5f);
   prt.pivot=new Vector2(0f,0.5f);
   prt.anchoredPosition=new Vector2(14f,40f);
   prt.sizeDelta=new Vector2(252f,118f);
   var pimg=pill.AddComponent<Image>();
   pimg.sprite=Bootstrap.RoundedSprite; pimg.type=Image.Type.Sliced;
   pimg.color=new Color(.38f,.18f,.06f,.90f); pimg.raycastTarget=false;
   Bootstrap.PanelOutline(pill);
   pillTitle=Bootstrap.Txt(pill.transform,"",20,new Vector2(.5f,1f),
     new Vector2(0f,-24f),new Color(.98f,.85f,.55f));
   pillTitle.name="LuxPillTitle273";
   pillTitle.rectTransform.sizeDelta=new Vector2(240f,32f);
   pillTitle.raycastTarget=false;
   pillBody=Bootstrap.Txt(pill.transform,"",18,new Vector2(.5f,1f),
     new Vector2(0f,-72f),Color.white);
   pillBody.name="LuxPillBody273";
   pillBody.rectTransform.sizeDelta=new Vector2(240f,58f);
   pillBody.lineSpacing=1.15f; pillBody.raycastTarget=false;
   pill.SetActive(false);
   panel=MakePanel(rootC,"LuxPanel273");
   Bootstrap.ArtBanner(panel.transform,"achievements-banner",
     new Vector2(.5f,.5f),new Vector2(0f,282f),new Vector2(744f,88f),
     .95f,.45f);
   var logo=new GameObject("LuxLogo273");
   logo.transform.SetParent(panel.transform,false);
   var lrt=logo.AddComponent<RectTransform>();
   lrt.anchorMin=lrt.anchorMax=new Vector2(.5f,.5f);
   lrt.anchoredPosition=new Vector2(332f,282f);
   lrt.sizeDelta=new Vector2(64f,64f);
   var limg=logo.AddComponent<Image>();
   limg.sprite=Bootstrap.Art("wasselha-logo"); limg.raycastTarget=false;
   titleText=Bootstrap.Txt(panel.transform,"الأقصر 🎈",34,
     new Vector2(.5f,.5f),new Vector2(-34f,282f),Bootstrap.BrandCream);
   titleText.name="LuxTitle273";
   titleText.font=Bootstrap.DisplayFont;
   titleText.rectTransform.sizeDelta=new Vector2(600f,52f);
   titleText.raycastTarget=false;
   statsText=Bootstrap.Txt(panel.transform,"",20,new Vector2(.5f,.5f),
     new Vector2(0f,168f),Bootstrap.BrandCream);
   statsText.name="LuxStats273";
   statsText.rectTransform.sizeDelta=new Vector2(736f,128f);
   statsText.lineSpacing=1.15f; statsText.raycastTarget=false;
   var balloonBtn=MkBtn(panel.transform,$"اركب المنطاد 🎈 {BalloonFare} ج.م",
     new Vector2(188f,58f),new Vector2(356f,62f),Orange,
     ()=>{ Close(); StartBalloon(); },"LuxBalloonBtn273");
   balloonBtnText=balloonBtn.GetComponentInChildren<Text>();
   var carriageBtn=MkBtn(panel.transform,$"اركب الحنطور 🐴 {CarriageFare} ج.م",
     new Vector2(-188f,58f),new Vector2(356f,62f),Terra,
     ()=>{ Close(); StartCarriage(); },"LuxCarriageBtn273");
   carriageBtnText=carriageBtn.GetComponentInChildren<Text>();
   MkBtn(panel.transform,$"هدية من البازار 🏺 {SouvenirPrice} ج.م",
     new Vector2(188f,-22f),new Vector2(356f,62f),Pink,
     ()=>BuySouvenir(),"LuxSouvenirBtn273");
   MkBtn(panel.transform,$"صوّر عند الكرنك 📸 +{PhotoPay} ج.م",
     new Vector2(-188f,-22f),new Vector2(356f,62f),Purple,
     ()=>{ Close(); TakeTemplePhoto(); },"LuxPhotoBtn273");
   MkBtn(panel.transform,"طلبات السياح 🎈 من الموبايل",
     new Vector2(188f,-102f),new Vector2(356f,62f),Sky,
     ()=>{ Close();
       Toast("طلبات سياح الأقصر في لوحة الطلبات 🎈 استلم من الكرنك والبازار ووصّل الفنادق"); },
     "LuxJobsBtn273");
   MkBtn(panel.transform,"روح للأقصر 🗺️",
     new Vector2(-188f,-102f),new Vector2(356f,62f),
     Bootstrap.BrandNavySoft,()=>{ Close();
       Toast("الأقصر آخر الطريق الصحراوي جنوب غرب 🎈 منطاد وحنطور ومعبد الكرنك"); },
     "LuxGoBtn273");
   MkBtn(panel.transform,"اقفل ✕",new Vector2(0f,-196f),
     new Vector2(230f,54f),new Color(.62f,.16f,.16f),Close,
     "LuxClose273");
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
   if(titleText)titleText.text=ArabicShaper.Shape("الأقصر 🎈");
   if(statsText)statsText.text=ArabicShaper.Shape(
     $"معبد الكرنك ومنطاد وحنطور على كورنيش النيل 🎈\n"
     +$"رحلات منطاد {d.luxBalloon} • لفات حنطور {d.luxCarriage} • هدايا بازار {d.luxSouvenir}\n"
     +$"صور كرنك {d.luxPhotos} • طلبات سياح {d.luxJobs} • كسبت {d.luxEarned} ج.م\n"
     +(BalloonRiding?"المنطاد طاير فوق النيل دلوقتي"
       :CarriageRiding?"الحنطور ماشي على الكورنيش دلوقتي"
       :"اختار: منطاد، حنطور، هدية بازار أو تصوير عند الكرنك"));
   if(balloonBtnText)balloonBtnText.text=ArabicShaper.Shape(BalloonRiding
     ?$"المنطاد طاير 🎈 {(int)(BalloonProgress*100f)}٪"
     :$"اركب المنطاد 🎈 {BalloonFare} ج.م");
   if(carriageBtnText)carriageBtnText.text=ArabicShaper.Shape(CarriageRiding
     ?$"الحنطور ماشي 🐴 {(int)(CarriageProgress*100f)}٪"
     :$"اركب الحنطور 🐴 {CarriageFare} ج.م");
   foreach(var b in panel.GetComponentsInChildren<Button>(true)){
     var lbl=b.GetComponentInChildren<Text>(); if(!lbl)continue;
     if(b.name=="LuxSouvenirBtn273")lbl.text=
       ArabicShaper.Shape($"هدية من البازار 🏺 {SouvenirPrice} ج.م");
     else if(b.name=="LuxPhotoBtn273")lbl.text=
       ArabicShaper.Shape($"صوّر عند الكرنك 📸 +{PhotoPay} ج.م");
     else if(b.name=="LuxJobsBtn273")lbl.text=
       ArabicShaper.Shape("طلبات السياح 🎈 من الموبايل");
     else if(b.name=="LuxGoBtn273")lbl.text=
       ArabicShaper.Shape("روح للأقصر 🗺️");
     else if(b.name=="LuxClose273")lbl.text=
       ArabicShaper.Shape("اقفل ✕"); } }
  void Toast(string m){ if(UI.Toast.I)UI.Toast.I.Show(m); }
 }
}
