using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Player; using OjolEgypt.City; using OjolEgypt.AI;
namespace OjolEgypt.Systems {
 // Phase 257 HUGE LEAP 63: industrial port district «ميناء الشحن» east of
 // the city (centre 402,-117), reached by extending the z=-78 / z=-156
 // avenues past the old east edge. Three warehouses, a container yard,
 // a working gantry crane cycling containers yard->ship, a moored cargo
 // ship on the canal quay, parked + circulating trucks (all on asphalt
 // aprons/bays, never sidewalks), hi-vis workers, forklifts, and cargo
 // contracts from the port office (also a phone job type: PortCargo).
 // LOD: the whole district root sleeps until the player is within 300m,
 // so spawn renderer budget is untouched; static geometry is combined.
 [DefaultExecutionOrder(930)]
 public class PortDistrict : MonoBehaviour {
  public static PortDistrict I;
  public PlayerController player;
  public static readonly Vector3 Centre=new Vector3(402f,0f,-117f);
  public static readonly Vector3 Gate=new Vector3(332f,0f,-78f);
  public static readonly Vector3 Office=new Vector3(342f,0f,-66f);
  public static readonly Vector3 WarehouseA=new Vector3(356f,0f,-86f);
  public static readonly Vector3 YardPoint=new Vector3(420f,0f,-86f);
  public static readonly Vector3 DepotPoint=new Vector3(426f,0f,-162f);
  public static readonly Vector3 QuayPoint=new Vector3(458f,0f,-117f);
  public int Pieces{get;private set;} public int Containers{get;private set;}
  public int Workers{get;private set;} public int Trucks{get;private set;}
  public int ContainersMoved{get;private set;}
  public bool Visible{get;private set;}
  public float TrolleyX=>trolley?trolley.localPosition.x:0f;
  public float SpreaderY=>spreader?spreader.localPosition.y:0f;
  public bool Carrying=>hanging&&hanging.gameObject.activeSelf;
  public string ContractStage{get;private set;}="idle"; // idle/pickup/deliver
  public int ContractPay{get;private set;} public Vector3 ContractTarget{get;private set;}
  public string ContractName{get;private set;}="";
  GameObject root, staticRoot, hudStrip; Text hudText;
  Transform crane, trolley, spreader, hanging, ship;
  readonly List<Transform> cables=new List<Transform>();
  float craneT, visT, contractLeft; int contractKind;
  class Walker{ public Transform t; public Vector3 a,b; public float ph,sp; }
  readonly List<Walker> walkers=new List<Walker>();
  class Mover{ public Transform t; public Vector3[] pts; public float dist,sp,pause; }
  readonly List<Mover> movers=new List<Mover>();
  static readonly Color Navy=new Color(.07f,.13f,.28f),
   Orange=new Color(.96f,.45f,.08f), Cream=new Color(.96f,.92f,.82f),
   White=new Color(.97f,.95f,.90f), Steel=new Color(.42f,.46f,.50f),
   SteelD=new Color(.28f,.31f,.35f), Concrete=new Color(.58f,.56f,.52f),
   Asphalt=new Color(.23f,.24f,.27f), Sand=new Color(.72f,.62f,.45f),
   Teal=new Color(.05f,.42f,.44f), Water=new Color(.03f,.30f,.38f),
   Yellow=new Color(.95f,.72f,.10f), HiVis=new Color(.85f,.90f,.15f),
   Red=new Color(.72f,.18f,.14f), Glow=new Color(1f,.82f,.45f),
   Wood=new Color(.45f,.32f,.20f), Glass=new Color(.16f,.28f,.40f);
  static readonly Color[] BoxCols={ new Color(.72f,.25f,.18f),new Color(.15f,.40f,.65f),
   new Color(.16f,.52f,.34f),new Color(.85f,.55f,.12f),new Color(.45f,.30f,.60f),
   new Color(.10f,.55f,.58f),new Color(.65f,.20f,.30f),new Color(.30f,.35f,.42f) };
  readonly Dictionary<Color,Material> mats=new Dictionary<Color,Material>();
  Material Mat(Color c){ if(!mats.TryGetValue(c,out var m)){
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    m.color=c; if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",0.18f);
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
   go.transform.rotation=Quaternion.FromToRotation(Vector3.up,(b-a).normalized);
   return go; }
  void Sign(Transform parent,string text,Vector3 p,float rotY,float h,float w)=>
   CityGenerator.SignText(parent,text,p,rotY,h,w);
  void Point(Vector3 at,string prompt,System.Action use){
   var go=new GameObject("PortInteract"); go.transform.SetParent(root.transform,false);
   go.transform.position=at;
   var ip=go.AddComponent<InteractPoint>(); ip.prompt=prompt; ip.onUse=use; ip.player=player;
   ip.needsOnFoot=false; }
  void Awake(){ I=this; }
  void Start(){ var rngState=Random.state;
   root=new GameObject("PortDistrictRoot"); root.transform.SetParent(transform,false);
   staticRoot=new GameObject("PortStatic"); staticRoot.transform.SetParent(root.transform,false);
   BuildGroundRoads(); BuildGateOffice(); BuildWarehouses(); BuildYard();
   BuildShipQuay(); BuildCrane(); BuildTrucks(); BuildWorkers(); BuildProps();
   StaticCombiner.Combine(staticRoot.transform,"P257PortStatic",
     t=>t.name=="SignText");
   BuildHud();
   Point(Office+new Vector3(0,0,3.2f),"خد عقد شحن من مكتب الميناء ⚓",()=>StartContract());
   SetVisible(false); Random.state=rngState; }
  public void SetVisible(bool on){ Visible=on; if(root)root.SetActive(on); }
  // ---------- ground / roads ----------
  void BuildGroundRoads(){ var t=staticRoot.transform;
   Box("PortGround",new Vector3(402f,-0.26f,-117f),new Vector3(168f,0.5f,178f),Sand,t,true);
   Box("PortApron",new Vector3(402f,0.02f,-117f),new Vector3(150f,0.08f,164f),Concrete,t,true);
   // avenue extensions from the city grid (z=-78 / -156) + internal roads
   void Road(Vector3 p,Vector3 s){ Box("PortRoad",p,s,Asphalt,t);
     bool horiz=s.x>s.z; float len=horiz?s.x:s.z;
     for(float d=-len/2f+4f;d<len/2f-2f;d+=7f)
       Box("PortDash",p+(horiz?new Vector3(d,0.045f,0):new Vector3(0,0.045f,d)),
         horiz?new Vector3(3.2f,0.02f,0.28f):new Vector3(0.28f,0.02f,3.2f),Cream,t); }
   Road(new Vector3(387f,0.06f,-78f),new Vector3(150f,0.05f,14f));
   Road(new Vector3(387f,0.06f,-156f),new Vector3(150f,0.05f,14f));
   Road(new Vector3(390f,0.065f,-117f),new Vector3(14f,0.05f,92f));
   Road(new Vector3(462f,0.065f,-117f),new Vector3(14f,0.05f,164f)); // quay road
   // truck parking apron (north strip): marked bays on asphalt
   Box("TruckApron",new Vector3(402f,0.055f,-56f),new Vector3(140f,0.05f,24f),Asphalt,t);
   for(int i=0;i<9;i++){ float x=348f+i*13.5f;
     Box("BayLine",new Vector3(x,0.1f,-56f),new Vector3(0.25f,0.02f,20f),Yellow,t); }
   // yard slab + painted walkways (workers), zebra at gate
   Box("YardSlab",new Vector3(426f,0.07f,-117f),new Vector3(56f,0.05f,58f),
     new Color(.50f,.50f,.48f),t);
   for(int i=0;i<6;i++) Box("GateZebra",new Vector3(336f,0.1f,-83.5f+i*2.2f),
     new Vector3(3.4f,0.02f,1.1f),White,t);
   // perimeter fence (west side open at the gate road)
   void Fence(Vector3 p,Vector3 s){ Box("PortFence",p,s,new Color(.55f,.60f,.62f,.9f),t,true);
     int n=Mathf.Max(2,(int)(Mathf.Max(s.x,s.z)/8f));
     for(int i=0;i<=n;i++){ float f=i/(float)n-0.5f;
       Cyl("FencePost",p+(s.x>s.z?new Vector3(f*s.x,0.4f,0):new Vector3(0,0.4f,f*s.z)),
         0.16f,3.4f,SteelD,t); } }
   Fence(new Vector3(402f,1.5f,-33f),new Vector3(150f,3f,0.15f));
   Fence(new Vector3(402f,1.5f,-201f),new Vector3(150f,3f,0.15f));
   Fence(new Vector3(327f,1.5f,-47f),new Vector3(0.15f,3f,28f));
   Fence(new Vector3(327f,1.5f,-187f),new Vector3(0.15f,3f,28f));
   Fence(new Vector3(327f,1.5f,-117f),new Vector3(0.15f,3f,64f));
  }
  void BuildGateOffice(){ var t=staticRoot.transform;
   foreach(float dz in new[]{-8.5f,8.5f}){
     Box("GatePost",new Vector3(332f,3.4f,-78f+dz),new Vector3(1.2f,6.8f,1.2f),Navy,t,true);
     Sph("GateLamp",new Vector3(332f,7.1f,-78f+dz),Vector3.one*0.55f,Glow,t); }
   Box("GateBoard",new Vector3(332f,7.6f,-78f),new Vector3(0.5f,2.4f,19f),Navy,t);
   Box("GateTrim",new Vector3(332f,8.95f,-78f),new Vector3(0.6f,0.3f,19.4f),Orange,t);
   Sign(t,"ميناء الشحن",new Vector3(331.7f,7.6f,-78f),90f,1.9f,14f);
   Sign(t,"ميناء الشحن",new Vector3(332.3f,7.6f,-78f),-90f,1.9f,14f);
   // customs / port office by the gate, sidewalk strip in front (no parking)
   Box("Office",Office+new Vector3(0,2.2f,0),new Vector3(12f,4.4f,7f),Cream,t,true);
   Box("OfficeRoof",Office+new Vector3(0,4.65f,0),new Vector3(13f,0.5f,8f),Teal,t);
   Box("OfficeGlass",Office+new Vector3(0,2.5f,3.55f),new Vector3(9f,1.7f,0.15f),Glass,t);
   Box("OfficeDoor",Office+new Vector3(-3.6f,1.4f,3.55f),new Vector3(1.4f,2.8f,0.15f),Navy,t);
   Box("OfficeSign",Office+new Vector3(0,4.0f,3.6f),new Vector3(10f,0.9f,0.15f),Navy,t);
   Sign(t,"مكتب الميناء والجمارك",Office+new Vector3(0,4.0f,3.72f),180f,0.55f,9f);
   Box("OfficeWalk",Office+new Vector3(0,0.09f,5.2f),new Vector3(13f,0.1f,3f),
     new Color(.66f,.62f,.55f),t);
   // weighbridge plate on the gate road
   Box("Weighbridge",new Vector3(342f,0.1f,-78f),new Vector3(9f,0.04f,3.4f),SteelD,t);
  }
  void Warehouse(Vector3 c,float w,float d,float h,Color wall,string name,float doorSide){
   var t=staticRoot.transform;
   Box("Warehouse",c+new Vector3(0,h/2f,0),new Vector3(w,h,d),wall,t,true);
   // sawtooth-ish roof: two slabs + ridge vents
   var r1=Box("WhRoof",c+new Vector3(-w/4f,h+0.9f,0),new Vector3(w/2f+1f,0.35f,d+1f),new Color(.30f,.34f,.40f),t);
   r1.transform.rotation=Quaternion.Euler(0,0,9f);
   var r2=Box("WhRoof",c+new Vector3(w/4f,h+0.9f,0),new Vector3(w/2f+1f,0.35f,d+1f),new Color(.30f,.34f,.40f),t);
   r2.transform.rotation=Quaternion.Euler(0,0,-9f);
   for(int i=0;i<4;i++) Cyl("RoofVent",c+new Vector3(0,h+2.0f,-d/2f+6f+i*(d-12f)/3f),
     1.1f,1.6f,Steel,t);
   float fz=c.z+doorSide*(d/2f);
   for(int i=0;i<4;i++){ float x=c.x-w/2f+6f+i*(w-12f)/3f;
     Box("RollerDoor",new Vector3(x,2.6f,fz+doorSide*0.1f),new Vector3(5.2f,5.2f,0.2f),
       new Color(.62f,.66f,.70f),t);
     for(int s=0;s<5;s++) Box("RollerSlat",new Vector3(x,0.7f+s*1.0f,fz+doorSide*0.22f),
       new Vector3(5.2f,0.14f,0.06f),SteelD,t);
     Box("DockBumper",new Vector3(x,0.45f,fz+doorSide*0.7f),new Vector3(4.6f,0.9f,0.8f),
       Concrete,t,true); }
   for(int i=0;i<6;i++){ float x=c.x-w/2f+4f+i*(w-8f)/5f;
     Box("WhWindow",new Vector3(x,h-2.2f,fz+doorSide*0.08f),new Vector3(3.4f,1.8f,0.14f),Glass,t);
     Box("WhWindow",new Vector3(x,h-2.2f,c.z-doorSide*(d/2f+0.08f)),new Vector3(3.4f,1.8f,0.14f),Glass,t); }
   Box("WhSign",new Vector3(c.x,h-0.6f,fz+doorSide*0.15f),new Vector3(Mathf.Min(w-4f,26f),1.7f,0.2f),Navy,t);
   Sign(t,name,new Vector3(c.x,h-0.6f,fz+doorSide*0.3f),doorSide>0?180f:0f,1.3f,Mathf.Min(w-6f,24f));
   // side stripe + corner guards
   Box("WhStripe",c+new Vector3(0,1.1f,0),new Vector3(w+0.15f,0.7f,d+0.15f),Orange,t);
  }
  void BuildWarehouses(){
   Warehouse(new Vector3(356f,0,-117f),46f,56f,13f,new Color(.78f,.70f,.58f),"مخزن الميناء الرئيسي",1f);
   Warehouse(new Vector3(356f,0,-180f),46f,26f,11f,new Color(.62f,.68f,.72f),"مخزن البضايع",1f);
   Warehouse(new Vector3(426f,0,-180f),50f,26f,11f,new Color(.72f,.62f,.50f),"مستودع الشاحنات",1f);
   // fuel / water tanks south-west
   var t=staticRoot.transform;
   foreach(var p in new[]{new Vector3(338f,0,-196f),new Vector3(348f,0,-196f)}){
     Cyl("Tank",p+new Vector3(0,3.4f,0),7f,6.8f,new Color(.85f,.86f,.84f),t,true);
     Cyl("TankBand",p+new Vector3(0,5.2f,0),7.15f,0.7f,Red,t);
     Sph("TankTop",p+new Vector3(0,6.9f,0),new Vector3(6.6f,1.4f,6.6f),Steel,t); }
  }
  void Container(Vector3 p,Color c,float rotY,Transform parent,bool col=true){
   var g=new GameObject("PortContainer"); g.transform.SetParent(parent,false);
   g.transform.localPosition=p; g.transform.rotation=Quaternion.Euler(0,rotY,0);
   Box("ContBody",Vector3.zero,new Vector3(6.1f,2.6f,2.45f),c,g.transform,col);
   for(int i=0;i<7;i++) Box("ContRib",new Vector3(-2.7f+i*0.9f,0,1.26f),
     new Vector3(0.16f,2.4f,0.06f),new Color(c.r*0.75f,c.g*0.75f,c.b*0.75f),g.transform);
   for(int i=0;i<7;i++) Box("ContRib",new Vector3(-2.7f+i*0.9f,0,-1.26f),
     new Vector3(0.16f,2.4f,0.06f),new Color(c.r*0.75f,c.g*0.75f,c.b*0.75f),g.transform);
   Box("ContDoor",new Vector3(3.08f,0,0),new Vector3(0.08f,2.4f,2.3f),
     new Color(c.r*0.65f,c.g*0.65f,c.b*0.65f),g.transform);
   Containers++; }
  void BuildYard(){ var t=staticRoot.transform; var rng=new System.Random(257);
   // stacked container rows in the NE yard (aisles between rows)
   for(int row=0;row<4;row++) for(int colI=0;colI<5;colI++){
     float x=406f+colI*8.6f, z=-140f+row*13f;
     int stack=1+rng.Next(3);
     for(int s=0;s<stack;s++)
       Container(new Vector3(x,1.35f+s*2.62f,z),BoxCols[rng.Next(BoxCols.Length)],0f,t);
   }
   // a few singles by warehouse doors / depot
   Container(new Vector3(372f,1.35f,-84f),BoxCols[0],0f,t);
   Container(new Vector3(406f,1.35f,-162f),BoxCols[3],0f,t);
   Container(new Vector3(406f,3.97f,-162f),BoxCols[1],0f,t);
   Sign(t,"ساحة الحاويات",new Vector3(420f,5.4f,-84.5f),180f,0.8f,9f);
   Box("YardSign",new Vector3(420f,5.4f,-84.7f),new Vector3(10f,1.3f,0.25f),Teal,t);
   foreach(float x in new[]{416f,424f}) Cyl("YardSignPost",new Vector3(x,2.4f,-84.7f),0.22f,4.8f,SteelD,t);
  }
  void BuildShipQuay(){ var t=staticRoot.transform;
   Box("CanalWater",new Vector3(512f,-0.35f,-117f),new Vector3(72f,0.5f,190f),Water,t);
   Box("QuayEdge",new Vector3(475f,0.35f,-117f),new Vector3(3f,0.9f,176f),Concrete,t,true);
   for(int i=0;i<10;i++){ float z=-190f+i*16f;
     Cyl("Bollard",new Vector3(474f,0.9f,z),0.55f,1.1f,SteelD,t,true);
     Box("QuayStripe",new Vector3(472.5f,0.1f,z+8f),new Vector3(0.4f,0.03f,7f),Yellow,t); }
   // moored cargo ship: hull, deck containers, bridge tower, funnel
   ship=new GameObject("CargoShip").transform; ship.SetParent(t,false);
   ship.localPosition=new Vector3(494f,0,-117f);
   Box("Hull",new Vector3(0,2.2f,0),new Vector3(17f,5.4f,96f),new Color(.16f,.22f,.34f),ship,true);
   Box("HullStripe",new Vector3(-8.6f,4.4f,0),new Vector3(0.2f,0.8f,96f),Red,ship);
   var bow=Box("Bow",new Vector3(0,2.2f,54f),new Vector3(12f,5.4f,14f),new Color(.16f,.22f,.34f),ship);
   bow.transform.rotation=Quaternion.Euler(0,32f,0);
   Box("Deck",new Vector3(0,5.1f,0),new Vector3(16f,0.5f,94f),SteelD,ship);
   var rng=new System.Random(99);
   for(int row=0;row<6;row++) for(int colI=0;colI<2;colI++){
     int stack=1+rng.Next(3);
     for(int s=0;s<stack;s++)
       Container(new Vector3(-3.6f+colI*7.2f,6.7f+s*2.62f,-34f+row*12.5f),
         BoxCols[rng.Next(BoxCols.Length)],90f,ship,false); }
   Box("Bridge",new Vector3(0,11f,-42f),new Vector3(13f,12f,9f),White,ship,true);
   Box("BridgeGlass",new Vector3(0,15.4f,-37.4f),new Vector3(11.5f,2.0f,0.2f),Glass,ship);
   for(int i=0;i<3;i++) Box("BridgeWin",new Vector3(0,8.5f+i*2.6f,-37.4f),
     new Vector3(10f,1.2f,0.2f),Glass,ship);
   Cyl("Funnel",new Vector3(0,18.5f,-45f),3.4f,5f,Orange,ship);
   Cyl("Mast",new Vector3(0,16f,44f),0.35f,13f,Steel,ship);
   Sign(ship,"سفينة النيل للشحن",new Vector3(-8.75f,2.6f,0),90f,1.6f,30f);
   // mooring lines to bollards
   Beam("Mooring",new Vector3(486f,4.6f,-160f),new Vector3(474f,1.2f,-174f),0.09f,SteelD,t);
   Beam("Mooring",new Vector3(486f,4.6f,-74f),new Vector3(474f,1.2f,-62f),0.09f,SteelD,t);
  }
  void BuildCrane(){
   crane=new GameObject("GantryCrane").transform; crane.SetParent(root.transform,false);
   crane.localPosition=new Vector3(0,0,-112f);
   // legs on rails (yard side x=438, quay side x=472), bridge over ship
   foreach(float x in new[]{438f,472f}) foreach(float dz in new[]{-7f,7f}){
     Box("CraneLeg",new Vector3(x,13f,dz),new Vector3(1.6f,26f,1.6f),Yellow,crane,true);
     Box("CraneFoot",new Vector3(x,0.8f,dz),new Vector3(3.2f,1.6f,3.2f),SteelD,crane);
     for(int wI=0;wI<3;wI++){ var wh=Cyl("CraneWheel",new Vector3(x,0.45f,dz-1.1f+wI*1.1f),
       0.9f,0.35f,SteelD,crane); wh.transform.rotation=Quaternion.Euler(0,0,90f); } }
   foreach(float dz in new[]{-7f,7f}){
     Beam("CraneBrace",new Vector3(438f,2f,dz),new Vector3(472f,24f,dz),0.35f,Yellow,crane);
     Beam("CraneBrace",new Vector3(438f,24f,dz),new Vector3(472f,2f,dz),0.35f,Yellow,crane); }
   Box("CraneBridge",new Vector3(462f,27f,0),new Vector3(66f,2.2f,3.2f),Yellow,crane);
   Box("CraneBridge2",new Vector3(462f,24.6f,0),new Vector3(66f,0.8f,1.2f),SteelD,crane);
   for(int i=0;i<12;i++) Beam("BridgeTruss",new Vector3(432f+i*5.4f,25f,0),
     new Vector3(434.7f+i*5.4f,27.8f,0),0.16f,SteelD,crane);
   Box("CraneCab",new Vector3(455f,23.4f,2.6f),new Vector3(3.4f,3f,3f),White,crane);
   Box("CraneCabGlass",new Vector3(455f,23.9f,4.15f),new Vector3(3f,1.4f,0.12f),Glass,crane);
   Sign(crane,"رافعة الميناء",new Vector3(455f,27f,-1.75f),0f,1.2f,16f);
   // rails along z
   var t=staticRoot.transform;
   foreach(float x in new[]{438f,472f}){
     Box("CraneRail",new Vector3(x,0.14f,-117f),new Vector3(0.5f,0.12f,120f),SteelD,t);
     for(int i=0;i<16;i++) Box("RailTie",new Vector3(x,0.08f,-172f+i*7.4f),
       new Vector3(1.6f,0.06f,0.5f),Wood,t); }
   trolley=new GameObject("CraneTrolley").transform; trolley.SetParent(crane,false);
   Box("TrolleyBody",Vector3.zero,new Vector3(4.4f,1.8f,4.2f),SteelD,trolley);
   spreader=new GameObject("CraneSpreader").transform; spreader.SetParent(crane,false);
   Box("SpreaderBar",Vector3.zero,new Vector3(6.3f,0.5f,2.7f),Orange,spreader);
   hanging=new GameObject("HangingContainer").transform; hanging.SetParent(spreader,false);
   hanging.localPosition=new Vector3(0,-1.6f,0);
   Container(Vector3.zero,BoxCols[2],0f,hanging,false);
   foreach(float dx in new[]{-2.8f,2.8f}) foreach(float dz in new[]{-1.1f,1.1f}){
     var cbl=Cyl("HoistCable",Vector3.zero,0.07f,1f,SteelD,crane);
     cbl.name="HoistCable_"+dx+"_"+dz; cables.Add(cbl.transform); }
   UpdateCrane(0f);
  }
  // 24s cycle: trolley yard->ship, lower/lift spreader, container rides
  void UpdateCrane(float dt){
   if(!crane) return;
   float prev=craneT; craneT+=dt;
   if(craneT>=24f){ craneT-=24f; ContainersMoved++; }
   float u=craneT;
   float Lerp(float a,float b,float f)=>Mathf.Lerp(a,b,Mathf.SmoothStep(0f,1f,Mathf.Clamp01(f)));
   float tx, sy; bool carry;
   if(u<4f){ tx=Lerp(486f,440f,u/4f); sy=Lerp(20f,20f,0f); carry=false; }
   else if(u<6f){ tx=440f; sy=Lerp(20f,8.6f,(u-4f)/2f); carry=false; }
   else if(u<9f){ tx=440f; sy=Lerp(8.6f,21f,(u-6f)/3f); carry=true; }
   else if(u<15f){ tx=Lerp(440f,490f,(u-9f)/6f); sy=21f; carry=true; }
   else if(u<18f){ tx=490f; sy=Lerp(21f,12.6f,(u-15f)/3f); carry=true; }
   else if(u<20f){ tx=490f; sy=Lerp(12.6f,20f,(u-18f)/2f); carry=false; }
   else { tx=Lerp(490f,486f,(u-20f)/4f); sy=20f; carry=false; }
   crane.localPosition=new Vector3(0,0,-117f+Mathf.Sin(Time.time*0.05f)*16f);
   trolley.localPosition=new Vector3(tx,25.6f,0);
   spreader.localPosition=new Vector3(tx,sy,0);
   if(hanging) hanging.gameObject.SetActive(carry);
   // hoist cables trolley->spreader corners (pre-built, rescaled)
   int ci=0;
   foreach(float dx in new[]{-2.8f,2.8f}) foreach(float dz in new[]{-1.1f,1.1f}){
     if(ci<cables.Count&&cables[ci]){ float len=Mathf.Max(0.2f,24.8f-(sy+0.3f));
       cables[ci].localPosition=new Vector3(tx+dx,sy+0.3f+len/2f,dz);
       cables[ci].localScale=new Vector3(0.07f,len*0.5f,0.07f); }
     ci++; }
  }
  GameObject LoadVehicle(string model,Vector3 p,float rotY,Transform parent){
   var prefab=Resources.Load<GameObject>("Models/"+model); if(!prefab) return null;
   var go=Object.Instantiate(prefab,parent); go.name="PortTruck_"+model;
   go.transform.localPosition=p; go.transform.rotation=Quaternion.Euler(-90f,rotY,0);
   go.transform.localScale=Vector3.one*100f;
   foreach(var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
   Trucks++; return go; }
  void BuildTrucks(){
   // parked in marked bays on the north asphalt apron, facing the road
   string[] models={"TruckBox","TrailerTruck","TruckBox","PanelVan","TrailerTruck","TruckBox"};
   for(int i=0;i<models.Length;i++){
     float x=354.8f+i*13.5f;
     LoadVehicle(models[i],new Vector3(x,0,-54f),90f,root.transform); // length along bay (z)
     Box("WheelStop",new Vector3(x,0.25f,-46.5f),new Vector3(3.4f,0.5f,0.5f),
       Concrete,staticRoot.transform,true); }
   // two circulating trucks on the internal road loop (asphalt lanes)
   var loop=new[]{ new Vector3(393.2f,0,-88f),new Vector3(393.2f,0,-146f),
     new Vector3(404f,0,-152.8f),new Vector3(452f,0,-152.8f),
     new Vector3(458.8f,0,-146f),new Vector3(458.8f,0,-88f),
     new Vector3(452f,0,-81.2f),new Vector3(404f,0,-81.2f) };
   for(int i=0;i<2;i++){
     var holder=new GameObject("PortTruckMover"+i); holder.transform.SetParent(root.transform,false);
     LoadVehicle(i==0?"TruckBox":"TrailerTruck",Vector3.zero,0f,holder.transform);
     movers.Add(new Mover{t=holder.transform,pts=loop,dist=i*150f,sp=5.5f+i}); }
   // forklifts shuttling in the yard
   for(int i=0;i<2;i++){
     var fk=new GameObject("Forklift"+i); fk.transform.SetParent(root.transform,false);
     Box("ForkBody",new Vector3(0,0.75f,0),new Vector3(2.6f,1.1f,1.5f),Yellow,fk.transform);
     Box("ForkCab",new Vector3(-0.3f,1.9f,0),new Vector3(1.5f,1.3f,1.4f),SteelD,fk.transform);
     Box("ForkMast",new Vector3(1.45f,1.7f,0),new Vector3(0.18f,3.4f,1.3f),SteelD,fk.transform);
     foreach(float dz in new[]{-0.45f,0.45f})
       Box("ForkBlade",new Vector3(2.1f,0.18f,dz),new Vector3(1.4f,0.09f,0.22f),Steel,fk.transform);
     Box("ForkCrate",new Vector3(2.15f,0.85f,0),new Vector3(1.2f,1.2f,1.2f),Wood,fk.transform);
     foreach(float dx in new[]{-0.9f,0.9f}) foreach(float dz in new[]{-0.75f,0.75f}){
       var wh=Cyl("ForkWheel",new Vector3(dx,0.38f,dz),0.76f,0.3f,SteelD,fk.transform);
       wh.transform.rotation=Quaternion.Euler(90f,0,0); }
     float z=-96f-i*26f;
     movers.Add(new Mover{t=fk.transform,sp=3.2f,
       pts=new[]{new Vector3(404f,0,z),new Vector3(448f,0,z),
                 new Vector3(448f,0,z-6f),new Vector3(404f,0,z-6f)},dist=i*60f}); }
  }
  void BuildWorkers(){
   (Vector3 a,Vector3 b)[] routes={
     (new Vector3(340f,0,-84f),new Vector3(376f,0,-84f)),
     (new Vector3(404f,0,-90f),new Vector3(448f,0,-90f)),
     (new Vector3(404f,0,-144f),new Vector3(448f,0,-144f)),
     (new Vector3(386f,0,-96f),new Vector3(386f,0,-140f)),
     (new Vector3(340f,0,-164f),new Vector3(376f,0,-164f)),
     (new Vector3(466f,0,-90f),new Vector3(466f,0,-150f)),
     (new Vector3(404f,0,-164f),new Vector3(448f,0,-164f)),
     (new Vector3(336f,0,-70f),new Vector3(360f,0,-70f)),
     (new Vector3(420f,0,-104f),new Vector3(420f,0,-132f)),
     (new Vector3(352f,0,-150f),new Vector3(380f,0,-150f)) };
   var rngState=Random.state; Random.InitState(257);
   for(int i=0;i<routes.Length;i++){
     var go=new GameObject("PortWorker"+i); go.transform.SetParent(root.transform,false);
     go.transform.position=routes[i].a+Vector3.up*0.9f;
     PedestrianVariants.Build(go);
     // hi-vis vest + hard hat over the ready model
     Box("HiVisVest",new Vector3(0,0.35f,0),new Vector3(0.52f,0.62f,0.34f),HiVis,go.transform);
     var hat=Sph("HardHat",new Vector3(0,0.98f,0),new Vector3(0.34f,0.22f,0.34f),
       i%3==0?White:Yellow,go.transform);
     Cyl("HatBrim",new Vector3(0,0.9f,0),0.42f,0.05f,i%3==0?White:Yellow,go.transform);
     walkers.Add(new Walker{t=go.transform,a=routes[i].a,b=routes[i].b,
       ph=i*0.37f,sp=0.028f+(i%4)*0.004f});
     Workers++; }
   Random.state=rngState;
  }
  void BuildProps(){ var t=staticRoot.transform; var rng=new System.Random(63);
   // pallets, crates, barrels near warehouse doors (off the roads)
   for(int i=0;i<26;i++){
     float x=336f+(float)rng.NextDouble()*44f;
     float z=i%2==0?-84.5f:-162.5f;
     if(i%3==0) Cyl("Barrel",new Vector3(x,0.55f,z),0.62f,1.1f,
       BoxCols[rng.Next(BoxCols.Length)],t,true);
     else { Box("Pallet",new Vector3(x,0.12f,z),new Vector3(1.5f,0.18f,1.5f),Wood,t);
       Box("Crate",new Vector3(x,0.75f,z),new Vector3(1.15f,1.1f,1.15f),
         new Color(.66f,.54f,.38f),t,true); } }
   // lamp posts around yard/roads
   foreach(var p in new[]{new Vector3(398f,0,-86f),new Vector3(452f,0,-86f),
       new Vector3(398f,0,-148f),new Vector3(452f,0,-148f),
       new Vector3(336f,0,-148f),new Vector3(336f,0,-164f),
       new Vector3(466f,0,-70f),new Vector3(466f,0,-164f)}){
     Cyl("PortLampPost",p+new Vector3(0,4.2f,0),0.22f,8.4f,SteelD,t,true);
     Sph("PortLamp",p+new Vector3(0,8.6f,0),Vector3.one*0.6f,Glow,t); }
   // district totem at the gate road
   Box("PortTotem",new Vector3(330f,2.2f,-68f),new Vector3(0.5f,4.4f,3.4f),Teal,t,true);
   Sign(t,"الميناء",new Vector3(329.7f,3.2f,-68f),90f,0.8f,3f);
   Sign(t,"الميناء",new Vector3(330.3f,3.2f,-68f),-90f,0.8f,3f);
  }
  // ---------- cargo contracts ----------
  static readonly (Vector3 from,string fromName,Vector3 to,string toName,int pay)[] Contracts={
   (WarehouseA,"مخزن الميناء الرئيسي",QuayPoint,"رصيف السفينة",170),
   (YardPoint,"ساحة الحاويات",DepotPoint,"مستودع الشاحنات",140),
   (Office,"مكتب الميناء والجمارك",WarehouseA,"مخزن الميناء الرئيسي",120),
   (DepotPoint,"مستودع الشاحنات",YardPoint,"ساحة الحاويات",150),
   (QuayPoint,"رصيف السفينة",new Vector3(356f,0,-164f),"مخزن البضايع",190) };
  public bool StartContract(){
   if(ContractStage!="idle"){ Toast("خلّص عقد الشحن الحالي الأول ⚓"); return false; }
   contractKind=(SaveSystem.Data.portJobs)%Contracts.Length;
   var c=Contracts[contractKind];
   ContractStage="pickup"; ContractTarget=c.from; ContractName=c.fromName;
   ContractPay=c.pay; contractLeft=240f;
   Toast($"عقد شحن: استلم من {c.fromName} ⚓");
   if(hudStrip)hudStrip.SetActive(true);
   return true; }
  void Toast(string s){ if(UI.Toast.I)UI.Toast.I.Show(s); }
  void StepContract(float dt){
   if(ContractStage=="idle") return;
   contractLeft-=dt;
   if(contractLeft<=0f){ ContractStage="idle"; if(hudStrip)hudStrip.SetActive(false);
     Toast("عقد الشحن انتهى وقته، خد عقد جديد من المكتب ⚓"); return; }
   if(!player) return;
   Vector3 pp=player.transform.position;
   float d=Mathf.Sqrt((pp.x-ContractTarget.x)*(pp.x-ContractTarget.x)
                     +(pp.z-ContractTarget.z)*(pp.z-ContractTarget.z));
   if(d<5f){
     var c=Contracts[contractKind];
     if(ContractStage=="pickup"){ ContractStage="deliver";
       ContractTarget=c.to; ContractName=c.toName;
       Toast($"استلمت الشحنة 📦 وصّلها {c.toName}"); }
     else { ContractStage="idle"; if(hudStrip)hudStrip.SetActive(false);
       var data=SaveSystem.Data; data.money+=ContractPay;
       data.portJobs++; data.portEarned+=ContractPay; data.xp+=12;
       Toast($"وصلت الشحنة! +{ContractPay} ج.م ⚓");
       if(AudioManager.I)AudioManager.I.Cash(); }
     return; }
   if(hudText) hudText.text=UI.ArabicShaper.Shape(
     $"⚓ عقد شحن: {(ContractStage=="pickup"?"استلم من":"وصّل لـ")} {ContractName} • {d:0} م • {ContractPay} ج.م • {Mathf.Max(0,(int)contractLeft)} ث");
  }
  void BuildHud(){
   Canvas rootCanvas=null;
   foreach(var cv in FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))
     if(cv.name=="Canvas"){ rootCanvas=cv; break; }
   if(!rootCanvas) return;
   hudStrip=new GameObject("PortHudStrip");
   hudStrip.transform.SetParent(rootCanvas.transform,false);
   var rt=hudStrip.AddComponent<RectTransform>();
   rt.anchorMin=rt.anchorMax=new Vector2(.5f,1f); rt.pivot=new Vector2(.5f,1f);
   rt.anchoredPosition=new Vector2(0,-148); rt.sizeDelta=new Vector2(760,52);
   var img=hudStrip.AddComponent<Image>(); img.sprite=Bootstrap.RoundedSprite;
   img.type=Image.Type.Sliced; img.color=new Color(.05f,.09f,.19f,.93f);
   img.raycastTarget=false;
   hudText=Bootstrap.Txt(hudStrip.transform,"",24,new Vector2(.5f,.5f),Vector2.zero,Cream);
   hudText.rectTransform.sizeDelta=new Vector2(740,48); hudText.raycastTarget=false;
   hudText.horizontalOverflow=HorizontalWrapMode.Wrap;
   hudText.resizeTextForBestFit=true; hudText.resizeTextMinSize=13; hudText.resizeTextMaxSize=24;
   hudStrip.SetActive(false);
  }
  public void DebugStep(float dt){ StepAll(dt); }
  void StepAll(float dt){
   UpdateCrane(dt); StepContract(dt);
   foreach(var w in walkers){ if(!w.t)continue;
     float u=Mathf.PingPong(Time.time*w.sp+w.ph,1f);
     Vector3 p=Vector3.Lerp(w.a,w.b,u);
     float dir=Mathf.Cos((Time.time*w.sp+w.ph)*Mathf.PI)>=0?1f:-1f;
     w.t.position=p+Vector3.up*(0.9f+Mathf.Abs(Mathf.Sin(Time.time*6f+w.ph*9f))*0.05f);
     Vector3 look=(w.b-w.a)*dir; if(look.sqrMagnitude>0.01f)
       w.t.rotation=Quaternion.Slerp(w.t.rotation,
         Quaternion.LookRotation(look),dt*4f); }
   foreach(var m in movers){ if(!m.t)continue;
     float total=0f; for(int i=0;i<m.pts.Length;i++)
       total+=Vector3.Distance(m.pts[i],m.pts[(i+1)%m.pts.Length]);
     m.dist=(m.dist+m.sp*dt)%total; float d=m.dist;
     for(int i=0;i<m.pts.Length;i++){
       Vector3 a=m.pts[i],b=m.pts[(i+1)%m.pts.Length];
       float seg=Vector3.Distance(a,b);
       if(d<=seg){ Vector3 p=Vector3.Lerp(a,b,seg>0?d/seg:0f);
         m.t.position=p;
         Vector3 look=b-a; if(look.sqrMagnitude>0.01f)
           m.t.rotation=Quaternion.Slerp(m.t.rotation,
             Quaternion.LookRotation(look),Mathf.Min(1f,dt*2.2f));
         break; }
       d-=seg; } }
  }
  void Update(){
   visT-=Time.deltaTime;
   if(visT<=0f){ visT=0.5f;
     if(player){ float d=Vector3.Distance(player.transform.position,Centre);
       bool on=d<300f; if(on!=Visible) SetVisible(on); } }
   if(Visible) StepAll(Time.deltaTime);
   else if(ContractStage!="idle") StepContract(Time.deltaTime);
  }
 }
}
