using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Player; using OjolEgypt.City; using OjolEgypt.AI;
using OjolEgypt.Economy;
namespace OjolEgypt.Systems {
 // Phase 261 HUGE LEAP 67: airport outside the city «مطار المدينة الدولي»
 // north-east, reached by extending the x=234 avenue past the city edge.
 // Enterable terminal (check-in hall, departure board, security arch,
 // waiting seats, cafe, duty-free, rotating baggage carousel), apron
 // with jet bridges and a parked airliner, a second airliner flying a
 // full cycle (approach -> touchdown -> taxi-in -> gate -> pushback ->
 // taxi-out -> takeoff -> climb away), 390m runway with threshold /
 // centreline / edge lights, taxiways, control tower with rotating
 // radar, hangar, cargo shed, taxi rank + marked parking bays (ready
 // models on asphalt, never on sidewalks), luggage + passenger escort
 // jobs, and phone job type (Airport). LOD: root sleeps beyond 280m.
 [DefaultExecutionOrder(937)]
 public class AirportDistrict : MonoBehaviour {
  public static AirportDistrict I;
  public PlayerController player;
  public const int LuggagePay=120, PassengerPay=95, CoffeePrice=30;
  public static readonly Vector3 Centre=new Vector3(234f,0f,468f);
  public static readonly Vector3 Entrance=new Vector3(234f,0f,434f);
  public static readonly Vector3 CheckIn=new Vector3(234f,0f,452f);
  public static readonly Vector3 Carousel=new Vector3(202f,0f,482f);
  public static readonly Vector3 Arrivals=new Vector3(196f,0f,448f);
  public static readonly Vector3 TaxiRank=new Vector3(196f,0f,420f);
  public static readonly Vector3 Tower=new Vector3(326f,0f,512f);
  public static readonly Vector3 Gate=new Vector3(234f,0f,522f);
  public static readonly Vector3 RunwayMid=new Vector3(234f,0f,592f);
  public int Pieces{get;private set;} public int Taxis{get;private set;}
  public int Visitors{get;private set;} public int Flights{get;private set;}
  public int Landings{get;private set;} public int Takeoffs{get;private set;}
  public bool Visible{get;private set;}
  public string PlaneState{get;private set;}="approach";
  public Vector3 PlanePos=>plane?plane.position:Gate;
  public float PlaneAltitude=>plane?plane.position.y:0f;
  public string JobState{get;private set;}="idle"; // idle/luggage/passenger
  GameObject root, staticRoot, hudStrip; Text hudText;
  Transform plane, parkedPlane, radar, trolley, passenger, beacon, windsock;
  readonly List<Transform> bags=new List<Transform>();
  class Walker{ public Transform t; public Vector3 a,b; public float ph,sp; }
  readonly List<Walker> walkers=new List<Walker>();
  float timeAcc, visT, cycleT;
  // flight cycle segments: from,to,duration,state,pitchDeg
  struct Seg{ public Vector3 a,b; public float dur,pitch; public string st;
   public Seg(Vector3 a,Vector3 b,float d,string s,float p=0f){this.a=a;this.b=b;dur=d;st=s;pitch=p;} }
  static readonly Seg[] Cycle={
   new Seg(new Vector3(560f,58f,592f),new Vector3(372f,3.4f,592f),11f,"approach",4f),
   new Seg(new Vector3(372f,3.4f,592f),new Vector3(196f,3.4f,592f),8f,"landing",1f),
   new Seg(new Vector3(196f,3.4f,592f),new Vector3(196f,3.4f,556f),5f,"taxi-in"),
   new Seg(new Vector3(196f,3.4f,556f),new Vector3(234f,3.4f,556f),5f,"taxi-in"),
   new Seg(new Vector3(234f,3.4f,556f),new Vector3(234f,3.4f,524f),5f,"taxi-in"),
   new Seg(new Vector3(234f,3.4f,524f),new Vector3(234f,3.4f,524f),15f,"parked"),
   new Seg(new Vector3(234f,3.4f,524f),new Vector3(234f,3.4f,544f),5f,"pushback"),
   new Seg(new Vector3(234f,3.4f,544f),new Vector3(316f,3.4f,556f),8f,"taxi-out"),
   new Seg(new Vector3(316f,3.4f,556f),new Vector3(398f,3.4f,592f),7f,"taxi-out"),
   new Seg(new Vector3(398f,3.4f,592f),new Vector3(120f,4.5f,592f),8f,"takeoff",7f),
   new Seg(new Vector3(120f,4.5f,592f),new Vector3(-190f,86f,592f),9f,"climb",11f),
   new Seg(new Vector3(-190f,86f,592f),new Vector3(560f,58f,592f),7f,"away",2f) };
  static readonly Color Navy=new Color(.07f,.13f,.28f),
   Orange=new Color(.96f,.45f,.08f), Cream=new Color(.96f,.92f,.82f),
   White=new Color(.97f,.96f,.93f), Sand=new Color(.80f,.68f,.46f),
   Concrete=new Color(.72f,.71f,.68f), ConcreteD=new Color(.55f,.55f,.53f),
   Asphalt=new Color(.22f,.23f,.26f), Teal=new Color(.04f,.48f,.52f),
   Sky=new Color(.30f,.62f,.88f), Glass=new Color(.45f,.72f,.88f,.30f),
   GlassD=new Color(.16f,.30f,.44f,.55f), Gold=new Color(.88f,.64f,.16f),
   Red=new Color(.78f,.16f,.14f), Green=new Color(.20f,.62f,.28f),
   Grass=new Color(.38f,.58f,.30f), Wood=new Color(.45f,.32f,.20f),
   Dark=new Color(.16f,.17f,.20f), Glow=new Color(1f,.85f,.50f),
   Marble=new Color(.88f,.86f,.80f), PalmG=new Color(.25f,.50f,.24f);
  readonly Dictionary<Color,Material> mats=new Dictionary<Color,Material>();
  Material Mat(Color c){ if(!mats.TryGetValue(c,out var m)){
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    m.color=c; if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",0.28f);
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
   var go=new GameObject("AirportInteract"); go.transform.SetParent(root.transform,false);
   go.transform.position=at;
   var ip=go.AddComponent<InteractPoint>(); ip.prompt=prompt; ip.onUse=use; ip.player=player; }
  void Awake(){ I=this; }
  void Start(){ var rngState=Random.state;
   root=new GameObject("AirportDistrictRoot"); root.transform.SetParent(transform,false);
   staticRoot=new GameObject("AirportStatic"); staticRoot.transform.SetParent(root.transform,false);
   BuildGroundRoad(); BuildTerminal(); BuildInterior(); BuildAirfield();
   StaticCombiner.Combine(staticRoot.transform,"P261AirportStatic",
     t=>t.name=="SignText");
   BuildPlanes(); BuildPeople(); BuildHud();
   Point(Carousel+new Vector3(4f,0,0),
     $"وصّل شنط المسافر لموقف التاكسي (+{LuggagePay} ج.م) 🧳",()=>StartLuggage());
   Point(Arrivals+new Vector3(2f,0,2f),
     $"رافق المسافر لموقف التاكسي (+{PassengerPay} ج.م) ✈️",()=>StartPassenger());
   Point(new Vector3(196f,0f,462f),
     $"قهوة المطار ({CoffeePrice} ج.م) ☕",()=>BuyCoffee());
   SetVisible(false); Random.state=rngState; }
  public void SetVisible(bool on){ Visible=on; if(root)root.SetActive(on); }
  // ---------- ground, road, forecourt, taxi rank, parking ----------
  void BuildGroundRoad(){ var t=staticRoot.transform;
   Box("AirportGround",new Vector3(234f,-0.34f,478f),new Vector3(560f,0.6f,330f),Sand,t,true);
   Box("GrassStripW",new Vector3(96f,-0.02f,478f),new Vector3(70f,0.08f,300f),Grass,t);
   Box("GrassStripE",new Vector3(392f,-0.02f,478f),new Vector3(56f,0.08f,300f),Grass,t);
   // avenue extension city -> terminal (x=234 road line continues north)
   Box("AirportRoad",new Vector3(234f,0.06f,372f),new Vector3(14f,0.05f,140f),Asphalt,t);
   for(float z=312f;z<436f;z+=7f)
     Box("RoadDash",new Vector3(234f,0.11f,z),new Vector3(0.28f,0.02f,3.2f),Cream,t);
   foreach(float dx in new[]{-6.5f,6.5f})
     Box("RoadEdge",new Vector3(234f+dx,0.1f,372f),new Vector3(0.3f,0.02f,140f),Sky,t);
   for(int i=0;i<6;i++){ float z=322f+i*20f;
     Cyl("RoadLamp",new Vector3(225.5f,3.6f,z),0.2f,7.2f,ConcreteD,t,true);
     Sph("RoadLampGlobe",new Vector3(225.5f,7.4f,z),Vector3.one*0.55f,Glow,t);
     Palm(new Vector3(246f,0f,z+8f),7.6f,-0.5f); }
   Box("DirSign",new Vector3(244f,3.4f,332f),new Vector3(8.5f,1.8f,0.25f),Teal,t,true);
   Sign(t,"المطار الدولي ↑",new Vector3(244f,3.4f,331.6f),0f,0.6f,8f);
   Sign(t,"المطار الدولي",new Vector3(244f,3.4f,332.4f),180f,0.6f,8f);
   Cyl("DirSignPost",new Vector3(244f,1.5f,332f),0.18f,3f,ConcreteD,t);
   // forecourt plaza + canopy drop-off lane in front of terminal
   Box("Forecourt",new Vector3(234f,0.07f,424f),new Vector3(128f,0.1f,26f),Concrete,t,true);
   for(int i=0;i<8;i++) Box("ForecourtBand",new Vector3(178f+i*16f,0.13f,424f),
     new Vector3(0.8f,0.02f,24f),Teal,t);
   Box("DropLane",new Vector3(234f,0.09f,430f),new Vector3(110f,0.05f,7f),Asphalt,t);
   for(float x=186f;x<286f;x+=8f)
     Box("DropDash",new Vector3(x,0.13f,430f),new Vector3(3.4f,0.02f,0.28f),Cream,t);
   // taxi rank west: marked asphalt bays, ready taxis inside them
   Box("TaxiApron",new Vector3(192f,0.055f,414f),new Vector3(52f,0.05f,22f),Asphalt,t);
   for(int i=0;i<6;i++) Box("TaxiBayLine",new Vector3(170f+i*8.6f,0.1f,414f),
     new Vector3(0.25f,0.02f,19f),Gold,t);
   Box("TaxiSignBoard",new Vector3(192f,3.2f,404.5f),new Vector3(9f,1.7f,0.3f),Gold,t,true);
   Sign(t,"موقف التاكسي",new Vector3(192f,3.2f,404.1f),0f,0.55f,8.4f);
   Sign(t,"موقف التاكسي",new Vector3(192f,3.2f,404.9f),180f,0.55f,8.4f);
   Cyl("TaxiSignPost",new Vector3(192f,1.5f,404.5f),0.18f,3f,ConcreteD,t);
   for(int i=0;i<5;i++){
     var prefab=Resources.Load<GameObject>("Models/Taxi"); if(!prefab) break;
     var go=Object.Instantiate(prefab,t); go.name="AirportTaxi";
     go.transform.localPosition=new Vector3(174.3f+i*8.6f,0f,414f);
     go.transform.rotation=Quaternion.Euler(-90f,0f,0f);
     go.transform.localScale=Vector3.one*100f;
     foreach(var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
     Taxis++; }
   // parking east: marked bays + ready cars/bus on asphalt
   Box("ParkingApron",new Vector3(282f,0.055f,414f),new Vector3(56f,0.05f,22f),Asphalt,t);
   for(int i=0;i<7;i++) Box("ParkBayLine",new Vector3(257f+i*8.4f,0.1f,414f),
     new Vector3(0.25f,0.02f,19f),Cream,t);
   Box("ParkSignBoard",new Vector3(282f,3.2f,404.5f),new Vector3(9f,1.7f,0.3f),Navy,t,true);
   Sign(t,"موقف المطار",new Vector3(282f,3.2f,404.1f),0f,0.55f,8.4f);
   Sign(t,"موقف المطار",new Vector3(282f,3.2f,404.9f),180f,0.55f,8.4f);
   string[] parkModels={"CarSedan","CarHatch","CarSUV","Microbus","CarSedan","CarHatch"};
   for(int i=0;i<parkModels.Length;i++){
     var prefab=Resources.Load<GameObject>("Models/"+parkModels[i]); if(!prefab) continue;
     var go=Object.Instantiate(prefab,t); go.name="AirportParkedCar";
     go.transform.localPosition=new Vector3(261.2f+i*8.4f,0f,414f);
     go.transform.rotation=Quaternion.Euler(-90f,0f,0f);
     go.transform.localScale=Vector3.one*100f;
     foreach(var c in go.GetComponentsInChildren<Collider>()) Destroy(c); }
   // flags row + totem
   for(int i=0;i<5;i++){ float x=202f+i*16f;
     Cyl("FlagPole",new Vector3(x,5f,410f),0.14f,10f,ConcreteD,t,true);
     Box("FlagCloth",new Vector3(x+1.35f,9.1f,410f),new Vector3(2.7f,1.5f,0.08f),
       i%3==0?Red:i%3==1?White:Dark,t); }
   Box("AirportTotem",new Vector3(244f,2.6f,418f),new Vector3(3.6f,5.2f,0.5f),Teal,t,true);
   Sign(t,"المطار",new Vector3(244f,3.8f,417.6f),0f,0.6f,3.2f);
   Sign(t,"المطار",new Vector3(244f,3.8f,418.4f),180f,0.6f,3.2f);
  }
  void Palm(Vector3 p,float h,float lean){ var t=staticRoot.transform;
   Beam("PalmTrunk",p,p+new Vector3(lean,h,0f),0.42f,Wood,t);
   Vector3 top=p+new Vector3(lean,h,0f);
   for(int i=0;i<7;i++){ float a=i/7f*Mathf.PI*2f;
     Beam("PalmFrond",top+Vector3.up*0.25f,
       top+new Vector3(Mathf.Cos(a)*3.2f,-0.8f,Mathf.Sin(a)*3.2f),0.24f,PalmG,t); }
   Sph("PalmDates",top+new Vector3(0.4f,-0.55f,0.3f),Vector3.one*0.65f,Orange,t); }
  // ---------- terminal exterior ----------
  void BuildTerminal(){ var t=staticRoot.transform;
   // main block: glass south facade with entrance gap, solid sides/north
   Box("TermWallW",new Vector3(182f,7f,468f),new Vector3(1.6f,14f,56f),Cream,t,true);
   Box("TermWallE",new Vector3(286f,7f,468f),new Vector3(1.6f,14f,56f),Cream,t,true);
   Box("TermWallN1",new Vector3(200f,7f,496f),new Vector3(38f,14f,1.6f),Cream,t,true);
   Box("TermWallN2",new Vector3(268f,7f,496f),new Vector3(38f,14f,1.6f),Cream,t,true);
   Box("TermWallNTop",new Vector3(234f,11.5f,496f),new Vector3(30f,5f,1.6f),Cream,t,true);
   // south glass curtain (two wings + lintel over the doors)
   foreach(float cx in new[]{202f,266f}){
     Box("TermGlass",new Vector3(cx,5.5f,440f),new Vector3(40f,11f,0.35f),GlassD,t,true);
     for(int i=0;i<6;i++) Box("GlassMullion",new Vector3(cx-17.5f+i*7f,5.5f,439.8f),
       new Vector3(0.45f,11f,0.2f),Teal,t);
     Box("GlassBand",new Vector3(cx,8.6f,439.8f),new Vector3(40f,0.5f,0.2f),Orange,t); }
   Box("TermLintel",new Vector3(234f,12.5f,440f),new Vector3(104f,3f,1.6f),Cream,t,true);
   foreach(float dx in new[]{-7f,7f}){ // sliding doors swung open
     var door=Box("TermDoor",new Vector3(234f+dx,3.6f,441.5f),
       new Vector3(6.5f,7.2f,0.3f),GlassD,t,true);
     door.transform.localRotation=Quaternion.Euler(0f,dx<0?-30f:30f,0f); }
   Box("DoorGlow",new Vector3(234f,4.5f,442.5f),new Vector3(16f,9f,0.2f),
     new Color(1f,.88f,.60f,.28f),t);
   // sweeping roof: three slabs + teal trim + skylight
   Box("TermRoof",new Vector3(234f,14.6f,468f),new Vector3(112f,1.1f,64f),Concrete,t);
   Box("TermRoofTrim",new Vector3(234f,14f,437f),new Vector3(112f,0.7f,1.2f),Teal,t);
   Box("TermSkylight",new Vector3(234f,15.3f,468f),new Vector3(60f,0.3f,34f),Glass,t);
   for(int i=0;i<7;i++) Box("SkylightBar",new Vector3(208f+i*8.6f,15.55f,468f),
     new Vector3(0.7f,0.3f,34f),Teal,t);
   // big sign + departures/arrivals boards
   Box("TermSignBoard",new Vector3(234f,12.5f,438.9f),new Vector3(52f,2.7f,0.3f),Navy,t);
   Sign(t,"مطار المدينة الدولي",new Vector3(234f,12.5f,438.5f),0f,1.7f,48f);
   Box("DepBoard",new Vector3(202f,10.2f,439.6f),new Vector3(24f,1.7f,0.25f),Teal,t);
   Sign(t,"المغادرة ✈",new Vector3(202f,10.2f,439.3f),0f,0.7f,22f);
   Box("ArrBoard",new Vector3(266f,10.2f,439.6f),new Vector3(24f,1.7f,0.25f),Orange,t);
   Sign(t,"الوصول ✈",new Vector3(266f,10.2f,439.3f),0f,0.7f,22f);
   // canopy on columns over the drop-off lane
   Box("Canopy",new Vector3(234f,8.6f,432f),new Vector3(84f,0.5f,13f),Teal,t);
   Box("CanopyTrim",new Vector3(234f,8.25f,425.8f),new Vector3(84f,0.45f,0.5f),Orange,t);
   for(int i=0;i<7;i++){ float x=198f+i*12f;
     Cyl("CanopyColumn",new Vector3(x,4.2f,427f),0.55f,8.4f,Concrete,t,true); }
   // side windows glowing + roof units
   for(int i=0;i<5;i++){ float z=448f+i*10f;
     Box("TermWindowW",new Vector3(181f,9.5f,z),new Vector3(0.25f,4.5f,6f),Glow,t);
     Box("TermWindowE",new Vector3(287f,9.5f,z),new Vector3(0.25f,4.5f,6f),Glow,t); }
   for(int i=0;i<4;i++)
     Box("RoofUnit",new Vector3(200f+i*22f,15.9f,486f),new Vector3(7f,1.8f,5f),ConcreteD,t);
   Box("TermGlassN",new Vector3(234f,9.8f,497f),new Vector3(96f,4.2f,0.35f),GlassD,t);
   Box("TermSignBoardN",new Vector3(234f,12.5f,497.1f),new Vector3(44f,2.5f,0.3f),Navy,t);
   Sign(t,"مطار المدينة الدولي",new Vector3(234f,12.5f,497.5f),180f,1.5f,42f);
   // jet bridges to the two gate stands (animated plane + parked plane)
   foreach(float gx in new[]{234f,272f}){
     Box("JetBridge",new Vector3(gx+7f,5.6f,507f),new Vector3(3.2f,2.6f,22f),Cream,t,true);
     Box("JetBridgeBand",new Vector3(gx+7f,6.6f,507f),new Vector3(3.35f,0.7f,22f),Teal,t);
     Cyl("JetBridgeLeg",new Vector3(gx+7f,2.2f,514f),0.8f,4.4f,ConcreteD,t,true);
     Box("JetBridgeCab",new Vector3(gx+4.5f,5.4f,517f),new Vector3(5f,2.8f,4f),Cream,t,true); }
  }
  // ---------- terminal interior ----------
  void BuildInterior(){ var t=staticRoot.transform;
   Box("TermFloor",new Vector3(234f,0.16f,468f),new Vector3(102f,0.3f,54f),Marble,t,true);
   for(int i=0;i<12;i++) Box("FloorBand",new Vector3(188f+i*8.4f,0.33f,468f),
     new Vector3(0.7f,0.03f,52f),ConcreteD,t);
   Box("TermCarpet",new Vector3(234f,0.36f,462f),new Vector3(10f,0.06f,34f),Teal,t);
   foreach(float dx in new[]{-5.4f,5.4f})
     Box("CarpetTrim",new Vector3(234f+dx,0.37f,462f),new Vector3(0.4f,0.06f,34f),Orange,t);
   for(int i=0;i<6;i++) Box("CeilingLight",new Vector3(196f+i*15.2f,13.9f,468f),
     new Vector3(9f,0.18f,13f),Cream,t);
   // columns + hanging departure board with flight rows
   foreach(float cx in new[]{206f,262f}) for(int i=0;i<4;i++){
     float z=448f+i*13f;
     Cyl("TermColumn",new Vector3(cx,6.5f,z),1.5f,13f,Marble,t,true);
     Box("ColumnBand",new Vector3(cx,10f,z),new Vector3(1.8f,0.8f,1.8f),Teal,t); }
   Box("FlightBoard",new Vector3(234f,11.2f,452f),new Vector3(34f,4.6f,0.4f),Dark,t,true);
   Sign(t,"رحلات اليوم ✈",new Vector3(234f,12.8f,451.6f),0f,0.8f,30f);
   string[] flights={"القاهرة ٠٩:٣٠  صعود","دبي ١٠:١٥  في المعاد",
     "الرياض ١١:٤٥  في المعاد","إسطنبول ١٣:٢٠  تأخير بسيط"};
   for(int i=0;i<flights.Length;i++)
     Sign(t,flights[i],new Vector3(234f,11.7f-i*0.85f,451.6f),0f,0.52f,32f);
   Beam("BoardRodL",new Vector3(222f,14f,452f),new Vector3(222f,13.5f,452f),0.09f,Dark,t);
   Beam("BoardRodR",new Vector3(246f,14f,452f),new Vector3(246f,13.5f,452f),0.09f,Dark,t);
   // check-in counters row with belts, screens, queue posts
   for(int i=0;i<6;i++){ float x=204f+i*12f;
     Box("CheckInDesk",new Vector3(x,1.25f,470f),new Vector3(8f,2.2f,2.4f),Navy,t,true);
     Box("CheckInTop",new Vector3(x,2.45f,470f),new Vector3(8.4f,0.25f,2.8f),Orange,t);
     Box("CheckInScreen",new Vector3(x,3.7f,471f),new Vector3(4.6f,1.9f,0.25f),Dark,t);
     Sign(t,"كاونتر "+(i+1),new Vector3(x,3.7f,470.7f),0f,0.85f,4.2f);
     Box("Belt",new Vector3(x+3.4f,0.75f,468.6f),new Vector3(2.2f,0.5f,4.4f),Dark,t,true);
     Box("BeltBag",new Vector3(x+3.4f,1.35f,467.6f),new Vector3(1.3f,0.8f,1.7f),
       i%3==0?Red:i%3==1?Teal:Gold,t); }
   for(int i=0;i<7;i++){ float x=198f+i*12f;
     Cyl("QueuePost",new Vector3(x,0.75f,464f),0.16f,1.5f,ConcreteD,t,true);
     if(i<6) Beam("QueueRope",new Vector3(x,1.42f,464f),
       new Vector3(x+12f,1.42f,464f),0.06f,Red,t); }
   Box("CheckInSign",new Vector3(234f,6.6f,472.5f),new Vector3(30f,1.6f,0.3f),Teal,t);
   Sign(t,"إنهاء إجراءات السفر",new Vector3(234f,6.6f,472.1f),0f,1.05f,28f);
   // security arch + scanner west of check-in
   foreach(float dx in new[]{-2.2f,2.2f})
     Box("SecurityPost",new Vector3(190f+dx,2.4f,470f),new Vector3(0.9f,4.8f,1.4f),ConcreteD,t,true);
   Box("SecurityTop",new Vector3(190f,5f,470f),new Vector3(5.6f,0.9f,1.4f),Teal,t);
   Sign(t,"التفتيش",new Vector3(190f,5f,469.2f),0f,0.5f,5f);
   Box("Scanner",new Vector3(190f,1.1f,474f),new Vector3(3.4f,1.8f,5f),Dark,t,true);
   // waiting seats (east) + cafe (west) + duty-free (east wall)
   for(int r=0;r<3;r++) for(int i=0;i<5;i++){
     float x=252f+i*3.4f, z=480f+r*4.6f;
     Box("SeatBase",new Vector3(x,0.95f,z),new Vector3(2.6f,0.35f,1.6f),
       r%2==0?Teal:Orange,t,true);
     Box("SeatBack",new Vector3(x,1.65f,z+0.85f),new Vector3(2.6f,1.5f,0.3f),
       r%2==0?Teal:Orange,t); }
   Box("GateSign",new Vector3(260f,6.4f,494.5f),new Vector3(22f,1.8f,0.3f),Navy,t);
   Sign(t,"بوابات الصعود ١-٤",new Vector3(260f,6.4f,494.1f),0f,0.7f,20f);
   Box("CafeCounter",new Vector3(192f,1.2f,456f),new Vector3(12f,2f,2.4f),Wood,t,true);
   Box("CafeSign",new Vector3(192f,4.6f,453.5f),new Vector3(13f,1.4f,0.25f),Orange,t);
   Sign(t,"قهوة المطار",new Vector3(192f,4.6f,453.1f),0f,0.6f,12f);
   for(int i=0;i<3;i++){ float x=188f+i*4.4f;
     Cyl("CafeTable",new Vector3(x,1.05f,450f),1.5f,0.14f,White,t);
     Cyl("CafeTableLeg",new Vector3(x,0.55f,450f),0.16f,1f,ConcreteD,t);
     Box("CafeChair",new Vector3(x,0.75f,448.6f),new Vector3(0.8f,1.1f,0.8f),Wood,t,true); }
   Box("DutyFree",new Vector3(278f,2.6f,458f),new Vector3(10f,5.2f,14f),GlassD,t,true);
   Box("DutySign",new Vector3(278f,6.2f,450.6f),new Vector3(11f,1.5f,0.25f),Gold,t);
   Sign(t,"السوق الحرة",new Vector3(278f,6.2f,450.2f),0f,0.65f,10f);
   for(int i=0;i<6;i++)
     Box("DutyShelf",new Vector3(274.5f+(i%3)*3.4f,1.4f+(i/3)*1.7f,454f),
       new Vector3(2.2f,1.1f,1.2f),i%2==0?Red:Teal,t);
   // baggage carousel (west arrivals): oval belt + centre island; the
   // suitcases themselves are dynamic and ride around it in Tick
   var c=Carousel;
   Cyl("CarouselBase",c+new Vector3(0,0.55f,0),13f,1.1f,ConcreteD,t,true);
   Cyl("CarouselBelt",c+new Vector3(0,1.15f,0),12.2f,0.25f,Dark,t);
   Cyl("CarouselIsland",c+new Vector3(0,1.5f,0),6.5f,1.9f,Teal,t,true);
   Cyl("CarouselPole",c+new Vector3(0,4.4f,0),0.35f,4f,ConcreteD,t);
   Box("CarouselSign",c+new Vector3(0,6.8f,0),new Vector3(11f,1.7f,0.3f),Navy,t);
   Sign(t,"استلام الشنط 🧳",c+new Vector3(0,6.8f,-0.45f),0f,0.65f,10f);
   Sign(t,"استلام الشنط",c+new Vector3(0,6.8f,0.45f),180f,0.65f,10f);
   Box("ArrivalsSign",new Vector3(196f,6.4f,443f),new Vector3(20f,1.8f,0.3f),Orange,t);
   Sign(t,"صالة الوصول",new Vector3(196f,6.4f,442.6f),0f,0.7f,18f);
   // info desk + big clock + plants
   Box("InfoDesk",new Vector3(234f,1.2f,446f),new Vector3(10f,2f,2.4f),Teal,t,true);
   Sign(t,"استعلامات",new Vector3(234f,2.9f,444.6f),0f,0.6f,9f);
   Cyl("ClockFace",new Vector3(234f,9.6f,443f),3.4f,0.3f,White,t);
   Beam("ClockHandH",new Vector3(234f,9.6f,442.7f),new Vector3(234f,10.6f,442.7f),0.12f,Dark,t);
   Beam("ClockHandM",new Vector3(234f,9.6f,442.7f),new Vector3(235.2f,9.6f,442.7f),0.09f,Dark,t);
   foreach(float px in new[]{188f,222f,246f,280f}){
     Cyl("PlantPot",new Vector3(px,0.7f,444f),1.4f,1.4f,Orange,t,true);
     Sph("PlantBall",new Vector3(px,2.2f,444f),new Vector3(1.9f,2.2f,1.9f),PalmG,t); }
  }
  // ---------- airfield: apron, taxiways, runway, tower, hangar ----------
  void BuildAirfield(){ var t=staticRoot.transform;
   Box("Apron",new Vector3(234f,0.06f,524f),new Vector3(190f,0.08f,54f),Concrete,t,true);
   for(int i=0;i<12;i++) Box("ApronJoint",new Vector3(148f+i*16f,0.12f,524f),
     new Vector3(0.35f,0.02f,52f),ConcreteD,t);
   foreach(float gx in new[]{196f,234f,272f}){ // gate lead-in lines + stand signs
     Box("GateLine",new Vector3(gx,0.12f,528f),new Vector3(0.4f,0.02f,44f),Gold,t);
     Box("StandSign",new Vector3(gx,4.6f,498.5f),new Vector3(7f,1.6f,0.25f),Dark,t);
     Sign(t,"بوابة "+(gx<220f?"١":gx<254f?"٢":"٣"),
       new Vector3(gx,4.6f,498.1f),180f,0.6f,6.4f); }
   // ground kit on the apron: baggage carts, fuel truck, cones, stairs
   for(int i=0;i<4;i++){ float x=214f+i*7f;
     Box("BagCart",new Vector3(x,0.95f,538f),new Vector3(4.6f,1.5f,2.4f),Teal,t,true);
     Box("BagCartLoad",new Vector3(x,1.95f,538f),new Vector3(3.8f,0.6f,1.9f),
       i%2==0?Red:Gold,t);
     foreach(float dx in new[]{-1.7f,1.7f})
       Cyl("BagCartWheel",new Vector3(x+dx,0.4f,539.3f),0.8f,0.3f,Dark,t); }
   var fuel=Resources.Load<GameObject>("Models/TruckBox");
   if(fuel){ var go=Object.Instantiate(fuel,t); go.name="FuelTruck";
     go.transform.localPosition=new Vector3(252f,0f,540f);
     go.transform.rotation=Quaternion.Euler(-90f,0f,0f);
     go.transform.localScale=Vector3.one*100f;
     foreach(var cc in go.GetComponentsInChildren<Collider>()) Destroy(cc); }
   for(int i=0;i<8;i++){ float x=200f+i*10f;
     Cyl("ApronCone",new Vector3(x,0.5f,506f),0.7f,1f,Orange,t); }
   Box("StairsTruck",new Vector3(222f,1.6f,516f),new Vector3(3f,2.6f,7f),White,t,true);
   for(int i=0;i<5;i++) Box("StairStep",new Vector3(222f,0.6f+i*0.62f,520.5f-i*1.1f),
     new Vector3(2.6f,0.25f,1.1f),ConcreteD,t);
   // taxiways (parallel + two connectors) with yellow centrelines
   Box("Taxiway",new Vector3(234f,0.055f,556f),new Vector3(330f,0.05f,13f),Asphalt,t);
   Box("TaxiwayLine",new Vector3(234f,0.1f,556f),new Vector3(328f,0.02f,0.35f),Gold,t);
   foreach(float cx in new[]{196f,316f}){
     Box("TaxiConnector",new Vector3(cx,0.055f,574f),new Vector3(13f,0.05f,24f),Asphalt,t);
     Box("TaxiConnectorLine",new Vector3(cx,0.1f,574f),new Vector3(0.35f,0.02f,23f),Gold,t); }
   // runway 09/27: 400m, thresholds, centreline, edge lights, numbers
   Box("Runway",new Vector3(234f,0.07f,592f),new Vector3(400f,0.08f,28f),Asphalt,t,true);
   foreach(float ex in new[]{44f,424f})
     for(int i=0;i<6;i++) Box("ThresholdBar",new Vector3(ex,0.13f,582.5f+i*3.8f),
       new Vector3(14f,0.02f,1.9f),White,t);
   for(float x=64f;x<410f;x+=16f)
     Box("RunwayDash",new Vector3(x,0.13f,592f),new Vector3(9f,0.02f,0.55f),White,t);
   foreach(float dz in new[]{-13.4f,13.4f}){
     Box("RunwayEdge",new Vector3(234f,0.12f,592f+dz),new Vector3(398f,0.02f,0.4f),White,t);
     for(float x=44f;x<430f;x+=24f)
       Sph("RunwayLight",new Vector3(x,0.45f,592f+dz),Vector3.one*0.42f,Glow,t); }
   Box("RunwaySignW",new Vector3(58f,1.5f,574f),new Vector3(7f,1.8f,0.3f),Red,t,true);
   Sign(t,"مدرج ٠٩",new Vector3(58f,1.5f,573.6f),0f,0.65f,6.4f);
   Box("RunwaySignE",new Vector3(410f,1.5f,574f),new Vector3(7f,1.8f,0.3f),Red,t,true);
   Sign(t,"مدرج ٢٧",new Vector3(410f,1.5f,573.6f),0f,0.65f,6.4f);
   // control tower: tapered shaft, glass cab, radar (dynamic), beacon
   var tw=Tower;
   Cyl("TowerBase",tw+new Vector3(0,1f,0),13f,2f,ConcreteD,t,true);
   Cyl("TowerShaft",tw+new Vector3(0,15f,0),6.4f,28f,Cream,t,true);
   Cyl("TowerBand",tw+new Vector3(0,22f,0),6.9f,1.6f,Teal,t);
   Cyl("TowerCab",tw+new Vector3(0,30.5f,0),11f,4.6f,GlassD,t,true);
   for(int i=0;i<8;i++){ float a=i/8f*Mathf.PI*2f;
     Box("TowerMullion",tw+new Vector3(Mathf.Cos(a)*5.5f,30.5f,Mathf.Sin(a)*5.5f),
       new Vector3(0.4f,4.6f,0.4f),Teal,t); }
   Cyl("TowerRoof",tw+new Vector3(0,33.2f,0),12.4f,0.9f,Teal,t);
   Box("TowerSign",tw+new Vector3(0,18f,-3.4f),new Vector3(9f,1.7f,0.25f),Navy,t);
   Sign(t,"برج المراقبة",tw+new Vector3(0,18f,-3.75f),0f,0.6f,8.4f);
   // hangar west + cargo shed east + windsock pole
   Box("Hangar",new Vector3(128f,6f,524f),new Vector3(44f,12f,34f),ConcreteD,t,true);
   var hRoof=Cyl("HangarRoof",new Vector3(128f,12f,524f),34f,44f,Teal,t);
   hRoof.transform.localRotation=Quaternion.Euler(0f,0f,90f);
   hRoof.transform.localScale=new Vector3(16f,22f,34f);
   Box("HangarDoor",new Vector3(128f,5f,506.8f),new Vector3(30f,10f,0.4f),Dark,t);
   for(int i=0;i<6;i++) Box("HangarDoorSlat",new Vector3(115.5f+i*5f,5f,506.5f),
     new Vector3(0.4f,10f,0.2f),ConcreteD,t);
   Sign(t,"هنغار الصيانة",new Vector3(128f,11.4f,506.4f),0f,0.7f,20f);
   Box("CargoShed",new Vector3(352f,4.5f,520f),new Vector3(36f,9f,26f),Cream,t,true);
   Box("CargoRoof",new Vector3(352f,9.4f,520f),new Vector3(38f,0.8f,28f),Orange,t);
   Box("CargoDoor",new Vector3(352f,3.4f,506.8f),new Vector3(16f,6.8f,0.4f),Teal,t);
   Sign(t,"شحن المطار",new Vector3(352f,8f,506.4f),0f,0.7f,16f);
   for(int i=0;i<5;i++)
     Box("CargoCrate",new Vector3(338f+i*7f,1f,502f),new Vector3(4.4f,2f,3.4f),
       i%2==0?Wood:Teal,t,true);
   Cyl("WindsockPole",new Vector3(160f,4f,566f),0.22f,8f,ConcreteD,t,true);
   // perimeter fence (posts + rails) with the road gap on the south
   for(float x=70f;x<=400f;x+=22f){
     Cyl("FencePost",new Vector3(x,1.4f,612f),0.16f,2.8f,ConcreteD,t);
     if(x<214f||x>254f) Cyl("FencePost",new Vector3(x,1.4f,398f),0.16f,2.8f,ConcreteD,t); }
   Beam("FenceRailN",new Vector3(70f,2.7f,612f),new Vector3(400f,2.7f,612f),0.07f,ConcreteD,t);
   Beam("FenceRailS1",new Vector3(70f,2.7f,398f),new Vector3(220f,2.7f,398f),0.07f,ConcreteD,t);
   Beam("FenceRailS2",new Vector3(248f,2.7f,398f),new Vector3(400f,2.7f,398f),0.07f,ConcreteD,t);
   foreach(float fx in new[]{70f,400f}){
     Beam("FenceRailSide",new Vector3(fx,2.7f,398f),new Vector3(fx,2.7f,612f),0.07f,ConcreteD,t);
     for(float z=420f;z<612f;z+=24f)
       Cyl("FencePost",new Vector3(fx,1.4f,z),0.16f,2.8f,ConcreteD,t); }
  }
  // ---------- airliners (original stylized design, nose = +z local) ----------
  Transform BuildPlane(string name,Color accent){
   var g=new GameObject(name); g.transform.SetParent(root.transform,false);
   var t=g.transform;
   var fus=Cyl("Fuselage",Vector3.zero,4.6f,34f,White,t,true);
   fus.transform.localRotation=Quaternion.Euler(90f,0f,0f);
   fus.transform.localScale=new Vector3(4.6f,17f,4.6f);
   Sph("Nose",new Vector3(0,-0.2f,17.2f),new Vector3(4.3f,4.1f,5.5f),White,t);
   var tailCone=Cyl("TailCone",new Vector3(0,0.7f,-18.5f),3.4f,6f,White,t);
   tailCone.transform.localRotation=Quaternion.Euler(78f,0f,0f);
   tailCone.transform.localScale=new Vector3(3.4f,3f,3.4f);
   // cheatline + window rows + cockpit
   foreach(float dx in new[]{-2.32f,2.32f}){
     Box("Cheatline",new Vector3(dx,-0.55f,0),new Vector3(0.08f,0.85f,31f),accent,t);
     for(int i=0;i<12;i++) Box("PlaneWindow",new Vector3(dx,0.75f,-13.5f+i*2.45f),
       new Vector3(0.08f,0.62f,0.95f),GlassD,t);
     Box("PlaneDoor",new Vector3(dx,0.1f,14.6f),new Vector3(0.08f,2.5f,1.2f),ConcreteD,t); }
   Box("Cockpit",new Vector3(0,1.05f,18.2f),new Vector3(2.7f,0.95f,1.3f),GlassD,t);
   // wings (swept), engines, winglets
   foreach(float s in new[]{-1f,1f}){
     var wing=Box("Wing",new Vector3(s*10.2f,-1.05f,-1.2f),
       new Vector3(17.5f,0.42f,4.9f),White,t,true);
     wing.transform.localRotation=Quaternion.Euler(0f,s*-7f,s*3f);
     Box("Winglet",new Vector3(s*18.7f,0.15f,-2.6f),new Vector3(0.35f,2.4f,2f),accent,t);
     var eng=Cyl("Engine",new Vector3(s*7.6f,-1.95f,1.9f),2.5f,4.6f,accent,t,true);
     eng.transform.localRotation=Quaternion.Euler(90f,0f,0f);
     eng.transform.localScale=new Vector3(2.5f,2.3f,2.5f);
     Cyl("EngineIntake",new Vector3(s*7.6f,-1.95f,4.25f),2.05f,0.25f,Dark,t)
       .transform.localRotation=Quaternion.Euler(90f,0f,0f);
     Beam("EnginePylon",new Vector3(s*7.6f,-0.95f,0.9f),
       new Vector3(s*7.6f,-1.55f,1.9f),0.45f,ConcreteD,t); }
   // tail fin + stabilizers + logo disc
   var fin=Box("TailFin",new Vector3(0,4.6f,-18.2f),new Vector3(0.5f,7.6f,5.6f),accent,t,true);
   fin.transform.localRotation=Quaternion.Euler(-16f,0f,0f);
   foreach(float dx in new[]{-0.32f,0.32f})
     Cyl("TailLogo",new Vector3(dx,5.6f,-18.6f),2.6f,0.12f,Gold,t)
       .transform.localRotation=Quaternion.Euler(0f,0f,90f);
   foreach(float s in new[]{-1f,1f}){
     var stab=Box("Stabilizer",new Vector3(s*4.6f,1.5f,-19.4f),
       new Vector3(8.4f,0.35f,2.8f),White,t);
     stab.transform.localRotation=Quaternion.Euler(0f,s*-12f,0f); }
   // landing gear
   Beam("NoseGear",new Vector3(0,-1.9f,14.5f),new Vector3(0,-3.3f,14.5f),0.28f,ConcreteD,t);
   Cyl("NoseWheel",new Vector3(0,-3.45f,14.5f),0.95f,0.4f,Dark,t)
     .transform.localRotation=Quaternion.Euler(0f,0f,90f);
   foreach(float s in new[]{-1f,1f}){
     Beam("MainGear",new Vector3(s*2.6f,-1.8f,-1f),new Vector3(s*3f,-3.3f,-1f),0.36f,ConcreteD,t);
     foreach(float dz in new[]{-0.85f,0.85f})
       Cyl("MainWheel",new Vector3(s*3f,-3.5f,-1f+dz),1.25f,0.5f,Dark,t)
         .transform.localRotation=Quaternion.Euler(0f,0f,90f); }
   return t;
  }
  void BuildPlanes(){
   plane=BuildPlane("AirportPlane",Teal);
   plane.position=Cycle[0].a;
   beacon=Sph("PlaneBeacon",new Vector3(0,2.55f,0),Vector3.one*0.5f,Red,plane).transform;
   parkedPlane=BuildPlane("ParkedPlane",Orange);
   parkedPlane.position=new Vector3(272f,3.4f,524f);
   parkedPlane.rotation=Quaternion.Euler(0f,180f,0f); // nose to terminal
   // rotating radar bar on the tower + windsock (dynamic)
   var rg=new GameObject("TowerRadar"); rg.transform.SetParent(root.transform,false);
   rg.transform.position=Tower+new Vector3(0,34.6f,0); radar=rg.transform;
   Cyl("RadarMast",new Vector3(0,-0.7f,0),0.3f,1.4f,ConcreteD,radar);
   Box("RadarBar",Vector3.zero,new Vector3(6.4f,0.5f,1.1f),White,radar);
   Box("RadarTip",new Vector3(3f,0f,0),new Vector3(0.8f,0.7f,1.2f),Red,radar);
   var wg=new GameObject("Windsock"); wg.transform.SetParent(root.transform,false);
   wg.transform.position=new Vector3(160f,8f,566f); windsock=wg.transform;
   var sock=Cyl("Sock",new Vector3(1.7f,-0.25f,0),0.85f,3.4f,Orange,windsock);
   sock.transform.localRotation=Quaternion.Euler(0f,0f,96f);
   sock.transform.localScale=new Vector3(0.85f,1.7f,0.85f);
   Cyl("SockBand",new Vector3(1.1f,-0.16f,0),0.92f,0.7f,White,windsock)
     .transform.localRotation=Quaternion.Euler(0f,0f,96f);
   // carousel suitcases (dynamic, ride the belt)
   Color[] bagCols={Red,Teal,Gold,Navy,Orange,Green,Red,Teal};
   for(int i=0;i<8;i++){
     var bg=new GameObject("CarouselBag"+i); bg.transform.SetParent(root.transform,false);
     Box("BagBody",Vector3.zero,new Vector3(1.25f,0.85f,1.75f),bagCols[i],bg.transform,true);
     Box("BagStrap",new Vector3(0,0.1f,0),new Vector3(1.32f,0.28f,0.35f),Dark,bg.transform);
     Box("BagHandle",new Vector3(0,0.58f,0),new Vector3(0.7f,0.16f,0.25f),Dark,bg.transform);
     bags.Add(bg.transform); }
  }
  // ---------- people ----------
  Transform Person(string name,Vector3 pos,float rotY){
   var go=new GameObject(name); go.transform.SetParent(root.transform,false);
   go.transform.position=pos+Vector3.up*0.9f;
   go.transform.rotation=Quaternion.Euler(0f,rotY,0f);
   PedestrianVariants.Build(go); return go.transform; }
  void BuildPeople(){
   var rngState=Random.state; Random.InitState(261);
   passenger=Person("AirportPassenger",Arrivals+new Vector3(3f,0,3f),180f);
   Cyl("PassengerHat",new Vector3(0,1f,0),0.62f,0.1f,Gold,passenger);
   Box("PassengerBag",new Vector3(0.55f,-0.35f,0.2f),new Vector3(0.55f,0.8f,0.4f),Red,passenger);
   // luggage trolley waiting by the carousel
   var tr=new GameObject("LuggageTrolley"); tr.transform.SetParent(root.transform,false);
   tr.transform.position=Carousel+new Vector3(5.5f,0,0); trolley=tr.transform;
   Box("TrolleyDeck",new Vector3(0,0.4f,0),new Vector3(1.5f,0.14f,2.2f),ConcreteD,trolley,true);
   Box("SuitcaseA",new Vector3(0,1.05f,-0.45f),new Vector3(1.25f,1.15f,0.85f),Teal,trolley,true);
   Box("SuitcaseB",new Vector3(0,1f,0.62f),new Vector3(1.15f,1.05f,0.8f),Red,trolley,true);
   Box("SuitcaseC",new Vector3(0,1.95f,-0.2f),new Vector3(1f,0.65f,1.3f),Gold,trolley);
   foreach(var p in new[]{new Vector3(-0.62f,0.24f,-0.9f),new Vector3(0.62f,0.24f,-0.9f),
       new Vector3(-0.62f,0.24f,0.9f),new Vector3(0.62f,0.24f,0.9f)}){
     var w=Cyl("TrolleyWheel",p,0.48f,0.16f,Dark,trolley);
     w.transform.localRotation=Quaternion.Euler(0f,0f,90f); }
   Beam("TrolleyHandle",new Vector3(-0.55f,0.45f,1.1f),new Vector3(-0.55f,1.25f,1.45f),0.06f,ConcreteD,trolley);
   Beam("TrolleyHandle",new Vector3(0.55f,0.45f,1.1f),new Vector3(0.55f,1.25f,1.45f),0.06f,ConcreteD,trolley);
   // check-in queue + taxi queue figures
   for(int i=0;i<4;i++)
     Person("CheckInQueue"+i,new Vector3(216f+i*12f,0.3f,465.5f),0f);
   for(int i=0;i<3;i++){
     var q=Person("TaxiQueue"+i,new Vector3(186f+i*2.2f,0f,406.5f),180f);
     Box("QueueBag",new Vector3(0.5f,-0.4f,0.15f),new Vector3(0.5f,0.75f,0.38f),
       i%2==0?Teal:Gold,q); }
   (Vector3 a,Vector3 b)[] routes={
     (new Vector3(196f,0,424f),new Vector3(272f,0,424f)),
     (new Vector3(224f,0.3f,446f),new Vector3(224f,0.3f,462f)),
     (new Vector3(244f,0.3f,462f),new Vector3(244f,0.3f,446f)),
     (new Vector3(190f,0.3f,486f),new Vector3(214f,0.3f,486f)),
     (new Vector3(252f,0.3f,476f),new Vector3(274f,0.3f,476f)),
     (new Vector3(210f,0,414f),new Vector3(234f,0,414f)),
     (new Vector3(234f,0,404f),new Vector3(234f,0,428f)),
     (new Vector3(196f,0.3f,452f),new Vector3(220f,0.3f,452f)) };
   for(int i=0;i<routes.Length;i++){
     var p=Person("AirportVisitor"+i,routes[i].a,0f);
     if(i%2==0) Cyl("VisitorHat",new Vector3(0,0.98f,0),0.6f,0.09f,Cream,p);
     if(i%3==0) Box("VisitorBag",new Vector3(0.52f,-0.38f,0.15f),
       new Vector3(0.5f,0.78f,0.38f),i%2==0?Red:Teal,p);
     walkers.Add(new Walker{t=p,a=routes[i].a,b=routes[i].b,
       ph=i*0.41f,sp=0.02f+(i%4)*0.004f});
     Visitors++; }
   Random.state=rngState;
  }
  // ---------- interactions ----------
  void Toast(string s){ if(UI.Toast.I)UI.Toast.I.Show(s); }
  public bool StartLuggage(){
   if(JobState!="idle"){ Toast("عندك شغلانة مطار شغالة أصلاً 🧳"); return false; }
   if(player&&player.Riding){ Toast("انزل من الموتوسيكل الأول (F) 🏍️"); return false; }
   JobState="luggage";
   if(trolley) trolley.position=Carousel+new Vector3(5.5f,0.3f,0);
   if(hudStrip)hudStrip.SetActive(true);
   ShowHud("🧳 وصّل شنط المسافر لموقف التاكسي بره الصالة");
   Toast("الشنط على الترولي 🧳 امش بيها لموقف التاكسي");
   if(AudioManager.I)AudioManager.I.Pickup(); return true; }
  public bool StartPassenger(){
   if(JobState!="idle"){ Toast("عندك شغلانة مطار شغالة أصلاً ✈️"); return false; }
   if(player&&player.Riding){ Toast("انزل من الموتوسيكل الأول (F) 🏍️"); return false; }
   JobState="passenger";
   if(passenger) passenger.position=Arrivals+new Vector3(3f,1.2f,3f);
   if(hudStrip)hudStrip.SetActive(true);
   ShowHud("✈️ رافق المسافر لموقف التاكسي — هو ماشي وراك");
   Toast("المسافر معاك ✈️ ودّيه لموقف التاكسي");
   if(AudioManager.I)AudioManager.I.Pickup(); return true; }
  public bool BuyCoffee(){
   if(!EconomySystem.Spend(CoffeePrice)){
     Toast($"معكش {CoffeePrice} ج.م للقهوة 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   var d=SaveSystem.Data;
   d.stamina=Mathf.Min(100f,d.stamina+20f); SaveSystem.Save();
   Toast($"قهوة المطار ☕ -{CoffeePrice} ج.م — نشاطك زاد");
   if(AudioManager.I)AudioManager.I.Cash(); return true; }
  void ShowHud(string s){ if(hudText) hudText.text=UI.ArabicShaper.Shape(s); }
  void BuildHud(){
   Canvas rootCanvas=null;
   foreach(var cv in FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))
     if(cv.name=="Canvas"){ rootCanvas=cv; break; }
   if(!rootCanvas) return;
   hudStrip=new GameObject("AirportHudStrip");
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
  void TickPlane(float dt){
   cycleT+=dt;
   float total=0f; foreach(var s in Cycle) total+=s.dur;
   float tt=Mathf.Repeat(cycleT,total);
   string prev=PlaneState;
   foreach(var s in Cycle){
     if(tt<s.dur){
       float u=s.dur>0f?tt/s.dur:1f;
       float e=s.st=="approach"||s.st=="landing"||s.st=="takeoff"||s.st=="climb"
         ? u*u*(3f-2f*u)*0.35f+u*0.65f : u;
       Vector3 pos=Vector3.Lerp(s.a,s.b,e);
       if(s.st=="approach") pos.y=Mathf.Lerp(s.a.y,s.b.y,u*u);
       if(s.st=="climb") pos.y=Mathf.Lerp(s.a.y,s.b.y,u*u);
       if(plane){
         Vector3 dir=s.b-s.a; dir.y=0f;
         if(dir.sqrMagnitude>0.5f){
           var want=Quaternion.LookRotation(dir.normalized)
             *Quaternion.Euler(-s.pitch,0f,0f);
           plane.rotation=Quaternion.Slerp(plane.rotation,want,
             Mathf.Clamp01(dt*1.6f)); }
         plane.position=pos; }
       PlaneState=s.st;
       break; }
     tt-=s.dur; }
   if(PlaneState!=prev){
     if(PlaneState=="landing"){ Landings++; Flights++; }
     if(PlaneState=="takeoff"){ Takeoffs++; Flights++; }
     if(Visible&&(PlaneState=="landing"||PlaneState=="takeoff"))
       Toast(PlaneState=="landing"?"✈️ طيارة بتهبط على المدرج دلوقتي"
                                  :"✈️ طيارة بتقلع من المدرج دلوقتي"); }
   if(beacon){ float p=0.35f+0.3f*Mathf.Abs(Mathf.Sin(timeAcc*4f));
     beacon.localScale=Vector3.one*p; }
  }
  void Tick(float dt){
   timeAcc+=dt; visT-=dt;
   TickPlane(dt); // the flight cycle runs even when the district sleeps
   if(visT<=0f){ visT=0.25f;
     if(player&&JobState=="idle"){
       bool on=Vector3.Distance(player.transform.position,Centre)<280f;
       if(on!=Visible) SetVisible(on); } }
   if(!Visible) return;
   if(radar) radar.Rotate(0f,dt*55f,0f);
   if(windsock) windsock.rotation=Quaternion.Euler(0f,
     35f+Mathf.Sin(timeAcc*0.7f)*22f,Mathf.Sin(timeAcc*2.3f)*4f);
   for(int i=0;i<bags.Count;i++){ if(!bags[i])continue;
     float a=timeAcc*0.32f+i/bags.Count*Mathf.PI*2f;
     bags[i].position=Carousel+new Vector3(Mathf.Cos(a)*4.7f,1.72f,Mathf.Sin(a)*4.7f);
     bags[i].rotation=Quaternion.Euler(0f,-a*Mathf.Rad2Deg,0f); }
   foreach(var w in walkers){ if(!w.t)continue;
     float u=Mathf.PingPong(timeAcc*w.sp+w.ph,1f);
     Vector3 p=Vector3.Lerp(w.a,w.b,u);
     float dir=Mathf.Cos((timeAcc*w.sp+w.ph)*Mathf.PI)>=0?1f:-1f;
     w.t.position=p+Vector3.up*(0.9f+Mathf.Abs(Mathf.Sin(timeAcc*6f+w.ph*9f))*0.05f);
     Vector3 look=(w.b-w.a)*dir; if(look.sqrMagnitude>0.01f)
       w.t.rotation=Quaternion.Slerp(w.t.rotation,
         Quaternion.LookRotation(look),dt*4f); }
   // escort jobs: trolley / passenger follow the player to the taxi rank
   if(JobState!="idle"&&player){
     Vector3 pp=player.transform.position;
     if(JobState=="luggage"&&trolley){
       Vector3 behind=pp-player.transform.forward*1.9f;
       behind.y=pp.y>1.5f?0.3f:0f;
       trolley.position=Vector3.Lerp(trolley.position,behind,Mathf.Clamp01(dt*2.4f));
       Vector3 look=pp-trolley.position; look.y=0f;
       if(look.sqrMagnitude>0.1f) trolley.rotation=Quaternion.Slerp(
         trolley.rotation,Quaternion.LookRotation(look),dt*4f); }
     if(JobState=="passenger"&&passenger)
       MovePerson(passenger,pp-player.transform.forward*1.7f
         +Vector3.up*0.9f,3.4f,dt,1f);
     float left=Vector3.Distance(new Vector3(pp.x,0,pp.z),
       new Vector3(TaxiRank.x,0,TaxiRank.z));
     ShowHud(JobState=="luggage"
       ?$"🧳 الشنط في الطريق لموقف التاكسي • باقي {(int)left} م"
       :$"✈️ المسافر في الطريق لموقف التاكسي • باقي {(int)left} م");
     if(left<5f){
       bool lug=JobState=="luggage"; JobState="idle";
       var d=SaveSystem.Data; int pay=lug?LuggagePay:PassengerPay;
       d.money+=pay; d.xp+=lug?12:10; d.airportJobs++; d.airportEarned+=pay;
       if(lug)d.luggageJobs++; else d.passengerEscorts++;
       SaveSystem.Save();
       if(hudStrip)hudStrip.SetActive(false);
       Toast(lug?$"الشنط وصلت التاكسي 🧳 +{pay} ج.م"
                :$"المسافر ركب التاكسي ✈️ +{pay} ج.م");
       if(AudioManager.I)AudioManager.I.Cash();
       if(trolley) trolley.position=Carousel+new Vector3(5.5f,0.3f,0);
       if(passenger) passenger.position=Arrivals+new Vector3(3f,1.2f,3f);
     } }
  }
  void Update(){ Tick(Time.deltaTime); }
 }
}
