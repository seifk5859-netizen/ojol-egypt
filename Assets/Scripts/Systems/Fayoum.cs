using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player;
using OjolEgypt.City; using OjolEgypt.UI;
namespace OjolEgypt.Systems {
 // p279 HUGE LEAP 85: FAYOUM / WADI EL RAYAN «الفيوم ووادي الريان».
 // A whole oasis district south of the city (centre -125,-445):
 // the two Wadi El Rayan lakes linked by Egypt's famous waterfalls
 // (upper lake on a rock shelf, three white falls, foam pool,
 // mist, reeds, palms, birds), a lake boat ride around the lower
 // lake past the falls, a giant sand dune with a sandboarding run
 // (board, spray, speed), Tunis pottery village (domed mud houses,
 // kilns, pottery wheels, painted pots) where you throw and sell
 // your own pot, lakeside cafes/shops, tourist jobs
 // (JobType.Fayoum), marked asphalt parking bays (never sidewalk
 // parking). People/cars are ready models; boat/dunes/falls are
 // primitive shells (no licensed models in Assets). Roots sleep
 // when far; static decor combined into merged meshes (LOD).
 [DefaultExecutionOrder(955)]
 public class Fayoum : MonoBehaviour {
  public static Fayoum I;
  public PlayerController player;
  public static readonly Vector3 Centre=new Vector3(-125f,0f,-445f);
  public static readonly Vector3 Gate=new Vector3(-125f,0f,-398f);
  public static readonly Vector3 FallsPos=new Vector3(-150f,0f,-478f);
  public static readonly Vector3 UpperLake=new Vector3(-208f,7f,-488f);
  public static readonly Vector3 LowerLake=new Vector3(-72f,0f,-508f);
  public static readonly Vector3 DockPos=new Vector3(-108f,0f,-474f);
  public static readonly Vector3 DuneTop=new Vector3(-2f,27f,-450f);
  public static readonly Vector3 DuneBottom=new Vector3(-56f,1f,-494f);
  public static readonly Vector3 PotteryPos=new Vector3(-238f,0f,-438f);
  public static readonly Vector3 TeaPos=new Vector3(-172f,0f,-424f);
  public static readonly Vector3 PhotoPoint=new Vector3(-136f,0f,-460f);
  public const int BoatFare=70, BoardFare=55,
    PotPrice=25, PotSell=65, TeaPrice=20, PhotoPay=85;
  public bool PanelOpen=>panel&&panel.activeSelf;
  public string BoatState{get;private set;}="idle";
  public bool Boating=>BoatState!="idle";
  public float BoatProgress{get;private set;}
  public string BoardState{get;private set;}="idle";
  public bool Boarding=>BoardState!="idle";
  public float BoardProgress{get;private set;}
  public string PotState{get;private set;}="idle";
  public bool Potting=>PotState!="idle";
  public float PotProgress{get;private set;}
  public bool Busy=>Boating||Boarding||Potting;
  public int Pieces{get;private set;}
  public int ParkedCars{get;private set;}
  public int PotCount{get;private set;}
  public int PalmCount{get;private set;}
  public int HouseCount{get;private set;}
  public int ShopCount{get;private set;}
  public readonly List<Vector3> ParkedCarPositions=new List<Vector3>();
  public int PeopleVisible{ get{ int n=0;
    foreach(var p in people) if(p.go&&p.go.activeInHierarchy)n++;
    return n; } }
  class Person{ public GameObject go; public float ph; public Vector3 home;
   public float yaw; public int kind; }
  readonly List<Person> people=new List<Person>();
  readonly List<Light> lamps=new List<Light>();
  readonly List<(Transform t,float speed,float lane)> traffic=
    new List<(Transform,float,float)>();
  readonly List<Transform> falls=new List<Transform>();
  readonly List<Transform> foam=new List<Transform>();
  readonly List<Transform> birds=new List<Transform>();
  readonly List<Transform> fish=new List<Transform>();
  GameObject root,staticRoot,peopleRoot,carsRoot;
  GameObject panel,pill,flashGo,boat,board,spray,wheelPot;
  Text statsText,titleText,pillTitle,pillBody,boatBtnText,boardBtnText,potBtnText;
  float visT,panelT,pillT,photoCooldown,teaCooldown,flashT,timeAcc;
  float rideT,camT; int camView; bool visible;
  static readonly Color Navy=new Color(.07f,.13f,.28f),
   Orange=new Color(.96f,.45f,.08f), Cream=new Color(.96f,.92f,.82f),
   White=new Color(.97f,.95f,.90f), Gold=new Color(.88f,.66f,.20f),
   Glow=new Color(1f,.78f,.38f), Wood=new Color(.45f,.32f,.20f),
   WoodD=new Color(.33f,.22f,.14f), WoodL=new Color(.62f,.46f,.30f),
   Steel=new Color(.55f,.58f,.62f), Dark=new Color(.13f,.13f,.16f),
   Sky=new Color(.35f,.65f,.95f), Teal=new Color(.05f,.50f,.50f),
   Sand=new Color(.86f,.71f,.47f), SandL=new Color(.92f,.80f,.57f),
   SandD=new Color(.76f,.59f,.37f), Rock=new Color(.56f,.43f,.30f),
   RockD=new Color(.42f,.31f,.22f), Stone=new Color(.70f,.58f,.43f),
   Asphalt=new Color(.23f,.23f,.25f), PalmG=new Color(.16f,.52f,.22f),
   PalmD=new Color(.10f,.38f,.17f), Glass=new Color(.35f,.62f,.78f),
   Terra=new Color(.72f,.34f,.20f), Red=new Color(.72f,.22f,.18f),
   Water=new Color(.06f,.48f,.62f), WaterL=new Color(.16f,.66f,.76f),
   WaterD=new Color(.03f,.34f,.50f), Foam=new Color(.94f,.98f,1f),
   Mud=new Color(.78f,.62f,.42f), MudD=new Color(.64f,.48f,.32f),
   Clay=new Color(.66f,.36f,.22f), ClayL=new Color(.80f,.50f,.30f),
   Blue=new Color(.10f,.34f,.72f), Green=new Color(.14f,.55f,.34f);
  readonly Dictionary<Color,Material> mats=new Dictionary<Color,Material>();
  Material Mat(Color c,bool glow=false){
   var key=glow?new Color(c.r,c.g,c.b,0.5f):c;
   if(!mats.TryGetValue(key,out var m)){
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")
      ??Shader.Find("Standard"));
    m.color=c; if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",0.3f);
    if(glow){ m.EnableKeyword("_EMISSION");
      m.SetColor("_EmissionColor",c*1.7f); }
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
   var g=Box("FayBeam",mid,new Vector3(thick,thick,len),c,parent,glow);
   if(len>0.01f)g.transform.localRotation=
     Quaternion.LookRotation(dir.normalized); }
  void Sign(Transform parent,string text,Vector3 p,float rotY,
      float h,float w)=>CityGenerator.SignText(parent,text,p,rotY,h,w);
  void Point(Vector3 at,string prompt,System.Action use){
   var go=new GameObject("FayInteract");
   go.transform.SetParent(transform,false); go.transform.position=at;
   var ip=go.AddComponent<InteractPoint>();
   ip.prompt=prompt; ip.onUse=use; ip.player=player;
   ip.needsOnFoot=true; }
  void Awake(){ I=this; }
  void Start(){ var rngState=Random.state;
   SaveSystem.EnsureLoaded();
   root=new GameObject("FayoumRoot");
   root.transform.SetParent(transform,false);
   staticRoot=new GameObject("FayStatic");
   staticRoot.transform.SetParent(root.transform,false);
   carsRoot=new GameObject("FayParkedCars");
   carsRoot.transform.SetParent(root.transform,false);
   BuildHighway(); BuildGrounds(); BuildStreet(); BuildLakes();
   BuildWaterfalls(); BuildDunes(); BuildPotteryVillage();
   BuildTown(); BuildParking(); BuildPeople(); BuildTraffic();
   BuildBoat(); BuildBoard(); BuildBirdsFish(); BuildUI();
   StaticCombiner.Combine(staticRoot.transform,"P279FayStatic",
     tr=>tr.name=="SignText"||tr.name=="FayLamp");
   StaticCombiner.Combine(carsRoot.transform,"P279FayCars",tr=>false);
   Point(Gate+new Vector3(0f,0f,-6f),"الفيوم ووادي الريان 🌊",Open);
   Point(DockPos,$"اركب مركب البحيرة ({BoatFare} ج.م) ⛵",
     ()=>StartBoat());
   Point(new Vector3(-18f,0f,-438f),
     $"اتزحلق على الرمل من الكثيب ({BoardFare} ج.م) 🏂",()=>StartBoard());
   Point(PotteryPos+new Vector3(0f,0f,8f),
     $"اعمل فخارة وبيعها ({PotPrice} ج.م) 🏺",()=>StartPot());
   Point(TeaPos+new Vector3(0f,0f,6f),
     $"اشرب شاي فيومي ({TeaPrice} ج.م) 🍵",()=>BuyTea());
   Point(PhotoPoint,$"صوّر السياح عند الشلالات (+{PhotoPay} ج.م) 📸",
     ()=>TakePhoto());
   SetVisible(false);
   Random.state=rngState; }
  public void SetVisible(bool on){ visible=on;
   if(root)root.SetActive(on);
   if(peopleRoot)peopleRoot.SetActive(on); }
  void BuildHighway(){ var t=staticRoot.transform;
   Box("FayDesertNorth",new Vector3(-125f,-0.3f,-368f),
     new Vector3(52f,0.55f,92f),Sand,t);
   Box("FayHighway",new Vector3(-125f,0.06f,-368f),
     new Vector3(14f,0.05f,88f),Asphalt,t);
   for(float z=-408f;z<-330f;z+=8f)
     Box("FayRoadDash",new Vector3(-125f,0.11f,z),
       new Vector3(0.3f,0.02f,3.4f),Cream,t);
   foreach(float dx in new[]{-6.5f,6.5f})
     Box("FayRoadEdge",new Vector3(-125f+dx,0.1f,-368f),
       new Vector3(0.3f,0.02f,88f),Gold,t);
   foreach(var (sx,sz,ry) in new[]{(-112f,-344f,90f),(-138f,-392f,-90f)}){
     Box("FayDirBoard",new Vector3(sx,3.4f,sz),
       new Vector3(0.3f,1.9f,15f),Teal,t,true);
     Sign(t,"الفيوم ووادي الريان 🌊",
       new Vector3(sx+(ry>0f?0.22f:-0.22f),3.4f,sz),ry,0.68f,14f);
     Cyl("FayDirPost",new Vector3(sx,1.5f,sz),0.2f,3f,Steel,t); }
   for(int i=0;i<4;i++){ float z=-340f-i*22f;
     Cyl("FayRoadLamp",new Vector3(-116.5f,3.6f,z),0.2f,7.2f,Steel,t,true);
     Sph("FayLampGlobe",new Vector3(-116.5f,7.4f,z),
       Vector3.one*0.55f,Glow,t,true); }
   for(int i=0;i<8;i++){
     float z=-338f-i*10f, x=i%2==0?-146f:-104f;
     Sph("FayDesertRock",new Vector3(x,0.7f,z),
       new Vector3(4f+(i%3)*1.6f,2.2f,3f),i%2==0?Rock:SandD,t); } }
  void BuildGrounds(){ var t=staticRoot.transform;
   Box("FayGround",new Vector3(-125f,-0.3f,-468f),
     new Vector3(370f,0.55f,235f),SandL,t);
   Box("FayPlaza",new Vector3(-125f,0.04f,-398f),
     new Vector3(40f,0.08f,22f),Cream,t);
   Color[] bands={Teal,Gold,WaterL,Terra,PalmG};
   for(int i=0;i<5;i++)
     Box("FayPlazaBand",new Vector3(-125f,0.09f,-406f+i*4.4f),
       new Vector3(40f,0.02f,0.9f),bands[i],t);
   foreach(float dx in new[]{-10f,10f}){
     Box("FayGatePost",new Vector3(-125f+dx,4.5f,-402f),
       new Vector3(2.6f,9f,2.6f),Stone,t,false,true);
     Box("FayGateCap",new Vector3(-125f+dx,9.3f,-402f),
       new Vector3(3.2f,0.6f,3.2f),Teal,t);
     Sph("FayGateLamp",new Vector3(-125f+dx,10f,-402f),
       Vector3.one*0.8f,Glow,t,true); }
   Box("FayGateBoard",new Vector3(-125f,10.8f,-402f),
     new Vector3(23f,2.8f,0.7f),Teal,t);
   Box("FayGateTrim",new Vector3(-125f,12.35f,-402f),
     new Vector3(23.6f,0.3f,0.9f),Gold,t,true);
   Sign(t,"الفيوم ووادي الريان 🌊",new Vector3(-125f,10.8f,-401.58f),
     180f,1.35f,21f);
   Sign(t,"الفيوم ووادي الريان 🌊",new Vector3(-125f,10.8f,-402.42f),
     0f,1.35f,21f); }
  void BuildStreet(){ var t=staticRoot.transform;
   Box("FayMainRoad",new Vector3(-135f,0.06f,-410f),
     new Vector3(290f,0.05f,12f),Asphalt,t);
   for(float x=-272f;x<2f;x+=8f)
     Box("FayRoadDash",new Vector3(x,0.11f,-410f),
       new Vector3(3.4f,0.02f,0.3f),Cream,t);
   foreach(float dz in new[]{-5.5f,5.5f})
     Box("FayRoadEdge",new Vector3(-135f,0.1f,-410f+dz),
       new Vector3(290f,0.02f,0.3f),Gold,t);
   // stone sidewalks (people only — cars never park here)
   foreach(float dz in new[]{-8.5f,8.5f})
     Box("FaySidewalk",new Vector3(-135f,0.12f,-410f+dz),
       new Vector3(290f,0.16f,4.6f),Stone,t);
   for(int i=0;i<11;i++){ float x=-262f+i*26f;
     Cyl("FayStreetLamp",new Vector3(x,3.4f,-401.5f),0.18f,6.8f,Steel,t,true);
     Sph("FayLampGlobe",new Vector3(x,7f,-401.5f),
       Vector3.one*0.5f,Glow,t,true); } }
  void Palm(Vector3 p,float h,int seed){
   var t=staticRoot.transform; PalmCount++;
   float lean=Mathf.Sin(seed*2.3f)*0.10f;
   Beam(t,p,p+new Vector3(lean*h,h,Mathf.Cos(seed)*0.4f),0.42f,WoodD);
   var top=p+new Vector3(lean*h,h,Mathf.Cos(seed)*0.4f);
   for(int i=0;i<7;i++){
     float a=i/7f*Mathf.PI*2f+seed;
     var end=top+new Vector3(Mathf.Cos(a)*3.6f,-1.1f,Mathf.Sin(a)*3.6f);
     Beam(t,top,end,0.30f,i%2==0?PalmG:PalmD);
     Sph("FayPalmFrond",end,new Vector3(1.7f,0.45f,1.7f),
       i%2==0?PalmG:PalmD,t); }
   Sph("FayDates",top+Vector3.down*0.7f,Vector3.one*0.85f,Orange,t); }
  void Reeds(Vector3 c,float rx,float rz,int n,int seed){
   var t=staticRoot.transform; var rng=new System.Random(seed);
   for(int i=0;i<n;i++){
     float a=(float)rng.NextDouble()*Mathf.PI*2f;
     var p=c+new Vector3(Mathf.Cos(a)*rx,0f,Mathf.Sin(a)*rz);
     float h=1.6f+(float)rng.NextDouble()*1.6f;
     Cyl("FayReed",p+new Vector3(0f,h*0.5f,0f),0.14f,h,
       i%2==0?PalmG:PalmD,t);
     Sph("FayReedHead",p+new Vector3(0f,h+0.25f,0f),
       new Vector3(0.34f,0.7f,0.34f),Wood,t); } }
  // ---- the two lakes of Wadi El Rayan ----
  void BuildLakes(){ var t=staticRoot.transform;
   // upper lake on its rock shelf (the falls drop from here)
   Box("FayUpperShelf",new Vector3(-208f,3.2f,-488f),
     new Vector3(118f,6.8f,92f),Rock,t,false,true);
   Box("FayUpperShelfTop",new Vector3(-208f,6.7f,-488f),
     new Vector3(122f,0.5f,96f),SandD,t);
   var up=Cyl("FayUpperLake",UpperLake+new Vector3(0f,0.15f,0f),
     1f,0.5f,Water,t);
   up.transform.localScale=new Vector3(96f,0.25f,66f);
   var up2=Cyl("FayUpperLakeShine",UpperLake+new Vector3(-8f,0.45f,4f),
     1f,0.2f,Water,t);
   up2.transform.localScale=new Vector3(62f,0.12f,38f);
   Reeds(new Vector3(-208f,7f,-488f),47f,32f,42,279);
   // rock strata bands on the shelf face (not a plain slab)
   for(int i=0;i<4;i++)
     Box("FayShelfStrata",new Vector3(-208f,1.2f+i*1.7f,-441.6f),
       new Vector3(118f,0.55f,0.5f),i%2==0?RockD:SandD,t);
   // lower lake (boat lake)
   var lo=Cyl("FayLowerLake",LowerLake+new Vector3(0f,0.18f,0f),
     1f,0.5f,WaterD,t);
   lo.transform.localScale=new Vector3(150f,0.25f,86f);
   var lo2=Cyl("FayLowerLakeShine",LowerLake+new Vector3(-10f,0.48f,6f),
     1f,0.2f,Water,t);
   lo2.transform.localScale=new Vector3(108f,0.12f,56f);
   var lo3=Cyl("FayLowerLakeGlint",LowerLake+new Vector3(18f,0.62f,-8f),
     1f,0.15f,WaterL,t);
   lo3.transform.localScale=new Vector3(58f,0.09f,28f);
   Reeds(new Vector3(-72f,0.2f,-508f),73f,41f,56,280);
   // sandy shores + palm groves around both lakes
   foreach(var p in new[]{
       new Vector3(-262f,7f,-462f),new Vector3(-248f,7f,-516f),
       new Vector3(-168f,7f,-452f),new Vector3(-158f,7f,-524f),
       new Vector3(-138f,0f,-466f),new Vector3(-128f,0f,-540f),
       new Vector3(-18f,0f,-540f),new Vector3(2f,0f,-486f),
       new Vector3(-96f,0f,-456f),new Vector3(-44f,0f,-462f)})
     Palm(p,6.5f+(Mathf.Abs(p.x)%3f), (int)Mathf.Abs(p.x+p.z));
   // channel from upper lake to the falls lip
   Box("FayChannel",new Vector3(-168f,6.9f,-478f),
     new Vector3(34f,0.4f,10f),WaterL,t);
   // dock: wooden jetty into the lower lake
   Box("FayDock",DockPos+new Vector3(-4f,0.55f,-6f),
     new Vector3(5f,0.5f,20f),WoodL,t,false,true);
   for(int i=0;i<5;i++) foreach(float dx in new[]{-2f,2f})
     Cyl("FayDockPost",DockPos+new Vector3(-4f+dx,0.2f,-14f+i*4.4f),
       0.32f,1.8f,WoodD,t);
   Box("FayDockSignBoard",DockPos+new Vector3(2f,3.4f,2f),
     new Vector3(13f,1.8f,0.35f),Teal,t);
   Sign(t,"مركب البحيرة ⛵",DockPos+new Vector3(2f,3.4f,2.25f),
     180f,0.85f,12f);
   Sign(t,"مركب البحيرة ⛵",DockPos+new Vector3(2f,3.4f,1.75f),
     0f,0.85f,12f);
   AddLamp(DockPos+new Vector3(4f,5f,0f),new Color(1f,.85f,.6f),14f,34f); }
  // ---- Wadi El Rayan waterfalls: three white falls ----
  void BuildWaterfalls(){ var t=staticRoot.transform;
   var c=FallsPos;
   Box("FayWaterfalls",c+new Vector3(0f,-0.2f,0f),
     new Vector3(10f,0.4f,10f),RockD,t); // named anchor
   // rock cliff face the water pours over
   for(int i=0;i<7;i++){
     var slab=Box("FayCliff",c+new Vector3(-8f+i*2.8f,5f,-3f-(i%2)*1.6f),
       new Vector3(5.2f,11f-(i%3)*1.4f,5.5f),i%2==0?Rock:RockD,t,false,true);
     slab.transform.localRotation=Quaternion.Euler(0f,i*9f-20f,0f); }
   Box("FayCliffTop",c+new Vector3(0f,10.6f,-4f),
     new Vector3(23f,1.2f,9f),SandD,t);
   // three falls: white ribbons + blue core, animated in Tick
   foreach(var (dx,w) in new[]{(-6.5f,4.4f),(0f,6f),(6.5f,4.2f)}){
     var fall=Box("FayFall",c+new Vector3(dx,5.4f,1.2f),
       new Vector3(w,11f,0.55f),Foam,root.transform,true);
     fall.transform.localRotation=Quaternion.Euler(7f,0f,0f);
     falls.Add(fall.transform);
     var core=Box("FayFallCore",c+new Vector3(dx,5.4f,1.55f),
       new Vector3(w*0.45f,11f,0.3f),WaterL,root.transform,true);
     core.transform.localRotation=Quaternion.Euler(7f,0f,0f);
     falls.Add(core.transform); }
   // foam pool + mist at the foot of the falls
   var pool=Cyl("FayFoamPool",c+new Vector3(0f,0.35f,7f),
     1f,0.4f,Foam,t,true);
   pool.transform.localScale=new Vector3(30f,0.2f,17f);
   var rng=new System.Random(281);
   for(int i=0;i<16;i++){
     var p=c+new Vector3(-9f+(float)rng.NextDouble()*18f,
       0.8f+(float)rng.NextDouble()*1.8f,4f+(float)rng.NextDouble()*7f);
     float s=1.4f+(float)rng.NextDouble()*2.2f;
     var m=Sph("FayMist",p,new Vector3(s,s*0.62f,s),Foam,root.transform,true);
     foam.Add(m.transform); }
   // viewing deck + rail + sign
   Box("FayFallsDeck",c+new Vector3(10f,0.5f,14f),
     new Vector3(18f,0.6f,8f),WoodL,t,false,true);
   for(int i=0;i<6;i++)
     Cyl("FayDeckPost",c+new Vector3(2f+i*3.4f,1.6f,10.4f),
       0.16f,2.2f,WoodD,t);
   Beam(t,c+new Vector3(1.6f,2.6f,10.4f),c+new Vector3(18.6f,2.6f,10.4f),
     0.14f,WoodD);
   Box("FayFallsSignBoard",c+new Vector3(10f,4.6f,16f),
     new Vector3(16f,1.9f,0.35f),Teal,t);
   Sign(t,"شلالات وادي الريان 🌊",c+new Vector3(10f,4.6f,16.25f),
     180f,0.95f,18f);
   Sign(t,"شلالات وادي الريان 🌊",c+new Vector3(10f,4.6f,15.75f),
     0f,0.95f,18f);
   AddLamp(c+new Vector3(12f,6f,12f),new Color(.75f,.9f,1f),16f,40f); }
  // ---- giant sand dune + sandboarding slope ----
  void BuildDunes(){ var t=staticRoot.transform;
   Box("FayDune",new Vector3(-2f,-0.2f,-450f),
     new Vector3(10f,0.4f,10f),SandD,t); // named anchor at dune foot
   // main dune: stacked rotated sand slabs rising to DuneTop
   for(int i=0;i<9;i++){
     float u=i/8f;
     var p=Vector3.Lerp(new Vector3(-52f,0f,-490f),
       new Vector3(-2f,0f,-450f),u);
     var slab=Box("FayDuneSlab",p+new Vector3(0f,1.2f+u*13f,0f),
       new Vector3(64f-u*38f,3.2f+u*3f,52f-u*30f),
       i%2==0?SandD:Sand,t,false,true);
     slab.transform.localRotation=Quaternion.Euler(13f,-38f+u*10f,3f); }
   // smooth slip-face over the slab steps (the boarding slope)
   var face=Box("FayDuneFace",new Vector3(-28f,14.6f,-471f),
     new Vector3(38f,0.7f,74f),Sand,t);
   face.transform.localRotation=Quaternion.Euler(-20f,51f,0f);
   var face2=Box("FayDuneFaceShade",new Vector3(-38f,10.2f,-478f),
     new Vector3(16f,0.6f,58f),SandD,t);
   face2.transform.localRotation=Quaternion.Euler(-18f,51f,0f);
   var crest=Box("FayDuneCrest",DuneTop+new Vector3(4f,-1.6f,2f),
     new Vector3(30f,3.4f,14f),Sand,t);
   crest.transform.localRotation=Quaternion.Euler(0f,-32f,4f);
   // neighbouring dunes (backdrop, east + south)
   foreach(var (p,w,h,ry) in new[]{
       (new Vector3(38f,0f,-512f),90f,20f,20f),
       (new Vector3(-30f,0f,-566f),120f,16f,-12f),
       (new Vector3(30f,0f,-428f),70f,13f,44f)}){
     for(int i=0;i<5;i++){
       float u=i/4f;
       var slab=Box("FayFarDune",p+new Vector3(0f,1f+u*h*0.5f,0f),
         new Vector3(w*(1f-u*0.55f),h*0.34f,w*0.62f*(1f-u*0.5f)),
         i%2==0?SandD:Sand,t);
       slab.transform.localRotation=Quaternion.Euler(9f,ry+u*14f,2f); } }
   // sandboard start platform + sign at the street side
   Box("FayBoardBase",new Vector3(-18f,0.4f,-438f),
     new Vector3(16f,0.6f,10f),WoodL,t,false,true);
   Box("FayBoardSignBoard",new Vector3(-18f,4.2f,-433f),
     new Vector3(15f,1.9f,0.35f),Orange,t);
   Sign(t,"تزحلق على الرمل 🏂",new Vector3(-18f,4.2f,-432.75f),
     180f,0.9f,16f);
   Sign(t,"تزحلق على الرمل 🏂",new Vector3(-18f,4.2f,-433.25f),
     0f,0.9f,16f);
   for(int i=0;i<4;i++){ // spare boards leaning at the base
     var b=Box("FaySpareBoard",new Vector3(-23f+i*3.2f,1.1f,-434.5f),
       new Vector3(0.7f,2.2f,0.14f),
       i%3==0?Red:i%3==1?Teal:Gold,t);
     b.transform.localRotation=Quaternion.Euler(-14f,0f,0f); } }
  // ---- Tunis pottery village ----
  void DomeHouse(Vector3 c,float w,Color wall,Color dome){
   var t=staticRoot.transform; HouseCount++;
   Box("FayPotteryHouse",c+new Vector3(0f,w*0.26f,0f),
     new Vector3(w,w*0.52f,w*0.85f),wall,t,false,true);
   Sph("FayHouseDome",c+new Vector3(0f,w*0.56f,0f),
     new Vector3(w*0.82f,w*0.55f,w*0.72f),dome,t);
   Box("FayHouseDoor",c+new Vector3(0f,1.6f,w*0.44f),
     new Vector3(1.7f,3.2f,0.25f),WoodD,t);
   foreach(float dx in new[]{-w*0.3f,w*0.3f})
     Box("FayHouseWindow",c+new Vector3(dx,w*0.34f,w*0.44f),
       new Vector3(1.5f,1.7f,0.22f),Glow,t,true); }
  void Pot(Vector3 p,float s,Color col){
   var t=staticRoot.transform; PotCount++;
   Sph("FayPot",p+new Vector3(0f,s*0.5f,0f),
     new Vector3(s,s*1.05f,s),col,t);
   Cyl("FayPotNeck",p+new Vector3(0f,s*1.12f,0f),s*0.52f,s*0.5f,col,t);
   Cyl("FayPotRim",p+new Vector3(0f,s*1.4f,0f),s*0.66f,s*0.18f,
     col==Clay?ClayL:Gold,t); }
  void BuildPotteryVillage(){ var t=staticRoot.transform; var c=PotteryPos;
   Box("FayPotteryVillage",c+new Vector3(0f,0.05f,0f),
     new Vector3(64f,0.1f,52f),Mud,t);
   Box("FayVillageSignBoard",c+new Vector3(0f,4.6f,24f),
     new Vector3(18f,2f,0.35f),Clay,t);
   Sign(t,"قرية تونس للفخار 🏺",c+new Vector3(0f,4.6f,24.25f),
     180f,1f,20f);
   Sign(t,"قرية تونس للفخار 🏺",c+new Vector3(0f,4.6f,23.75f),
     0f,1f,20f);
   DomeHouse(c+new Vector3(-20f,0f,-14f),13f,Mud,Terra);
   DomeHouse(c+new Vector3(-4f,0f,-18f),11f,Cream,Teal);
   DomeHouse(c+new Vector3(13f,0f,-14f),12f,MudD,Blue);
   DomeHouse(c+new Vector3(-22f,0f,6f),10f,Cream,Clay);
   DomeHouse(c+new Vector3(20f,0f,4f),11f,Mud,Green);
   DomeHouse(c+new Vector3(6f,0f,14f),9f,Cream,Gold);
   // kilns with glowing mouths
   foreach(var p in new[]{c+new Vector3(-13f,0f,-2f),
       c+new Vector3(15f,0f,-4f)}){
     Cyl("FayKiln",p+new Vector3(0f,2.6f,0f),6.4f,5.2f,MudD,t);
     Sph("FayKilnDome",p+new Vector3(0f,5.6f,0f),
       new Vector3(5.6f,3.2f,5.6f),Clay,t);
     Box("FayKilnMouth",p+new Vector3(0f,1.5f,3.1f),
       new Vector3(2.2f,2.6f,0.4f),Orange,t,true);
     Cyl("FayKilnChimney",p+new Vector3(0f,8.2f,0f),1.1f,3f,RockD,t); }
   // pottery wheels + stools (the activity wheel is animated)
   foreach(var p in new[]{c+new Vector3(-7f,0f,8f),
       c+new Vector3(1f,0f,10f),c+new Vector3(11f,0f,10f)}){
     Cyl("FayWheelBase",p+new Vector3(0f,0.55f,0f),1.5f,1.1f,WoodD,t);
     Cyl("FayWheelDisc",p+new Vector3(0f,1.2f,0f),1.7f,0.22f,Steel,t);
     Box("FayStool",p+new Vector3(0f,0.45f,1.7f),
       new Vector3(1.1f,0.9f,1.1f),Wood,t); }
   // painted pots for sale in rows
   Color[] potCols={Clay,Blue,Teal,Terra,Green,Gold,ClayL,Red};
   var rng=new System.Random(279);
   for(int i=0;i<26;i++){
     float x=-26f+(i%9)*6.2f, z=18f-(i/9)*5.4f;
     Pot(c+new Vector3(x,0.1f,z),0.85f+(float)rng.NextDouble()*0.8f,
       potCols[i%8]); }
   for(int i=0;i<10;i++)
     Pot(c+new Vector3(-27f+i*2.6f,0.1f,-20f),0.7f,potCols[(i+3)%8]);
   Palm(c+new Vector3(-28f,0f,16f),7f,31);
   Palm(c+new Vector3(27f,0f,-18f),6.4f,37);
   AddLamp(c+new Vector3(0f,6f,10f),new Color(1f,.8f,.55f),13f,36f); }
  // ---- lakeside town shops (south side of main street) ----
  void Shop(Vector3 c,string name,Color wall,Color trim){
   var t=staticRoot.transform; ShopCount++;
   Box("FayShop",c+new Vector3(0f,3.4f,0f),
     new Vector3(15f,6.8f,11f),wall,t,false,true);
   Box("FayShopRoof",c+new Vector3(0f,7.1f,0f),
     new Vector3(16f,0.6f,12f),trim,t);
   Box("FayShopGlass",c+new Vector3(0f,2.2f,5.6f),
     new Vector3(11f,3.4f,0.25f),Glass,t);
   Box("FayShopAwning",c+new Vector3(0f,4.6f,6.8f),
     new Vector3(13f,0.3f,3f),trim,t);
   Box("FayShopSignBoard",c+new Vector3(0f,6f,5.7f),
     new Vector3(13.4f,1.5f,0.3f),Teal,t);
   Sign(t,name,c+new Vector3(0f,6f,5.92f),180f,0.85f,12.6f);
   for(int i=0;i<3;i++)
     Box("FayShopWindow",c+new Vector3(-4.6f+i*4.6f,5f,5.6f),
       new Vector3(2f,1.8f,0.2f),Glow,t,true); }
  void BuildTown(){
   Shop(new Vector3(-202f,0f,-424f),"بيت ضيافة البحيرة",Cream,Teal);
   Shop(new Vector3(-182f,0f,-424f),"هدايا الفيوم",White,Terra);
   Shop(new Vector3(-172f,0f,-424f),"قهوة الشلالات",SandL,Red);
   Shop(new Vector3(-152f,0f,-424f),"فندق وادي الريان",Cream,Blue);
   Shop(new Vector3(-92f,0f,-424f),"مطعم السمك الفيومي",White,PalmD);
   Shop(new Vector3(-72f,0f,-424f),"سوق الفخار",SandL,Orange);
   Shop(new Vector3(-52f,0f,-424f),"معدات التزحلق",Cream,Gold); }
  void BuildParking(){ var t=staticRoot.transform;
   // marked asphalt bays north of the sidewalk, split by the highway
   foreach(var (cx,w) in new[]{(-196f,96f),(-56f,92f)}){
     Box("FayParkingApron",new Vector3(cx,0.055f,-394f),
       new Vector3(w,0.05f,8f),Asphalt,t);
     for(float x=cx-w/2f+2f;x<cx+w/2f;x+=7.3f)
       Box("FayBayLine",new Vector3(x,0.1f,-394f),
         new Vector3(0.25f,0.02f,7.6f),Cream,t); }
   Box("FayParkingSignBoard",new Vector3(-148f,3.2f,-390f),
     new Vector3(14f,1.7f,0.3f),Gold,t,true);
   Sign(t,"موقف وادي الريان",new Vector3(-148f,3.2f,-389.65f),
     180f,0.65f,13f);
   Cyl("FayParkingSignPost",new Vector3(-148f,1.5f,-390f),0.18f,3f,Steel,t);
   string[] models={"CarSUV","Taxi","CarSedan","Microbus",
     "CarHatch","CarSUV","Taxi","CarSedan"};
   float[] xs={-232f,-216f,-200f,-184f,-168f,-88f,-72f,-56f};
   for(int i=0;i<models.Length;i++){
     var prefab=Resources.Load<GameObject>("Models/"+models[i]);
     if(!prefab) continue;
     var go=Object.Instantiate(prefab,carsRoot.transform);
     go.name="FayParkedCar_"+models[i];
     var pos=new Vector3(xs[i],0f,-394f);
     go.transform.localPosition=pos;
     go.transform.rotation=Quaternion.Euler(-90f,0f,0f);
     go.transform.localScale=Vector3.one*100f;
     foreach(var col in go.GetComponentsInChildren<Collider>()) Destroy(col);
     ParkedCarPositions.Add(pos); ParkedCars++; } }
  Person MakePerson(string model,Vector3 pos,float yaw,bool female,int kind){
   var go=new GameObject("FayPerson_"+model);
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
   peopleRoot=new GameObject("FayPeople");
   peopleRoot.transform.SetParent(transform,false);
   string[] models={"PedCasual","PedWoman","PedHijab","PedHoodie",
     "PedBusiness","PedHijabGirl","PedGalabeya","PedAbaya"};
   for(int i=0;i<5;i++) // main-street strollers (walk the x axis)
     MakePerson(models[i%8],new Vector3(-220f+i*42f,0.2f,-401.5f),
       i%2==0?90f:-90f,i%3==0,1);
   MakePerson("PedWoman",new Vector3(-140f,0.9f,-462f),180f,true,0);
   MakePerson("PedCasual",new Vector3(-132f,0.9f,-462f),180f,false,0);
   MakePerson("PedGalabeya",new Vector3(-238f,0.2f,-428f),180f,false,2);
   MakePerson("PedHijab",new Vector3(-172f,0.2f,-417f),180f,true,0);
   MakePerson("PedCasual",new Vector3(-108f,0.2f,-470f),180f,false,0);
   MakePerson("PedWoman",new Vector3(-18f,0.8f,-438f),180f,true,0);
   MakePerson("PedHijabGirl",new Vector3(-230f,0.2f,-446f),0f,true,0); }
  void BuildTraffic(){
   string[] models={"Taxi","CarSUV","CarSedan","Microbus"};
   for(int i=0;i<4;i++){
     var prefab=Resources.Load<GameObject>("Models/"+models[i]);
     if(!prefab)continue;
     var holder=new GameObject("FayTrafficCar_"+models[i]);
     holder.transform.SetParent(root.transform,false);
     float lane=i%2==0?-407f:-413f;
     float x=-250f+i*62f;
     holder.transform.localPosition=new Vector3(x,0f,lane);
     holder.transform.localRotation=
       Quaternion.Euler(0f,i%2==0?90f:-90f,0f);
     var go=Object.Instantiate(prefab,holder.transform);
     go.transform.localPosition=Vector3.zero;
     go.transform.localRotation=Quaternion.Euler(-90f,0f,0f);
     go.transform.localScale=Vector3.one*100f;
     foreach(var col in go.GetComponentsInChildren<Collider>()) Destroy(col);
     traffic.Add((holder.transform,(i%2==0?1f:-1f)*(8f+i*1.5f),lane)); } }
  // ---- lake boat (primitive shell; no licensed boat in Assets) ----
  void BuildBoat(){
   boat=new GameObject("FayBoat");
   boat.transform.SetParent(root.transform,false);
   boat.transform.localPosition=DockPos+new Vector3(-4f,0.4f,-12f);
   var tr=boat.transform;
   Box("FayBoatHull",new Vector3(0f,0.7f,0f),
     new Vector3(3.4f,1.3f,10.5f),Teal,tr);
   var bow=Box("FayBoatBow",new Vector3(0f,0.85f,5.9f),
     new Vector3(2.2f,1.1f,2.6f),Teal,tr);
   bow.transform.localRotation=Quaternion.Euler(-8f,0f,0f);
   Box("FayBoatDeck",new Vector3(0f,1.42f,0f),
     new Vector3(3f,0.22f,9.6f),WoodL,tr);
   Box("FayBoatTrim",new Vector3(0f,1.25f,0f),
     new Vector3(3.55f,0.3f,10.6f),Gold,tr,true);
   foreach(float dz in new[]{-3.6f,-1.2f,1.2f,3.6f})
     Box("FayBoatSeat",new Vector3(0f,1.85f,dz),
       new Vector3(2.6f,0.5f,0.9f),iSeat(dz),tr);
   foreach(float dx in new[]{-1.4f,1.4f}) foreach(float dz in new[]{-3.4f,3.4f})
     Cyl("FayBoatPole",new Vector3(dx,3.1f,dz),0.14f,3.2f,WoodD,tr);
   var canopy=Box("FayBoatCanopy",new Vector3(0f,4.85f,0f),
     new Vector3(3.6f,0.28f,8.2f),Terra,tr);
   canopy.transform.localRotation=Quaternion.Euler(0f,0f,2f);
   Box("FayBoatCanopyStripe",new Vector3(0f,5.02f,0f),
     new Vector3(3.7f,0.14f,1.6f),Cream,tr);
   Cyl("FayBoatMotor",new Vector3(0f,1.1f,-5.6f),0.8f,1.6f,Dark,tr);
   Sph("FayBoatLamp",new Vector3(0f,3.4f,5.2f),Vector3.one*0.5f,Glow,tr,true);
   // wake foam behind the stern (scaled by speed in Tick)
   spray=Sph("FayBoatWake",new Vector3(0f,0.25f,-7.6f),
     new Vector3(2.6f,0.5f,4.4f),Foam,tr,true);
   spray.SetActive(false); }
  Color iSeat(float dz)=>dz<0f?Red:Blue;
  void BuildBoard(){
   board=new GameObject("FaySandboard");
   board.transform.SetParent(root.transform,false);
   board.transform.localPosition=new Vector3(-20f,0.9f,-438f);
   board.transform.localRotation=Quaternion.Euler(-70f,0f,0f);
   Box("FayBoardDeck",Vector3.zero,new Vector3(0.72f,0.12f,2.3f),
     Orange,board.transform);
   Box("FayBoardStripe",new Vector3(0f,0.08f,0f),
     new Vector3(0.3f,0.05f,2.1f),Navy,board.transform);
   foreach(float dz in new[]{-0.55f,0.55f})
     Box("FayBoardStrap",new Vector3(0f,0.16f,dz),
       new Vector3(0.6f,0.12f,0.3f),Dark,board.transform); }
  void BuildBirdsFish(){
   for(int i=0;i<7;i++){
     var b=new GameObject("FayBird");
     b.transform.SetParent(root.transform,false);
     Box("FayBirdBody",Vector3.zero,new Vector3(0.5f,0.35f,1.3f),
       White,b.transform);
     foreach(float s in new[]{-1f,1f}){
       var w=Box("FayBirdWing",new Vector3(s*1.1f,0.18f,0f),
         new Vector3(2f,0.12f,0.7f),White,b.transform);
       w.transform.localRotation=Quaternion.Euler(0f,0f,s*18f); }
     Box("FayBirdBeak",new Vector3(0f,0f,0.85f),
       new Vector3(0.22f,0.18f,0.5f),Orange,b.transform);
     birds.Add(b.transform); }
   for(int i=0;i<5;i++){
     var f=Sph("FayFish",LowerLake,new Vector3(0.5f,0.7f,1.6f),
       i%2==0?Gold:WaterL,root.transform,true);
     fish.Add(f.transform); } }
  void AddLamp(Vector3 at,Color col,float intensity,float range){
   var go=new GameObject("FayLamp");
   go.transform.SetParent(root.transform,false);
   go.transform.position=at;
   var li=go.AddComponent<Light>(); li.type=LightType.Point;
   li.color=col; li.intensity=intensity; li.range=range;
   lamps.Add(li); }
  // ---- activities ----
  bool ReadyOnFoot(){
   if(Busy){ Toast("استنى النشاط اللي شغال يخلص الأول 🌊"); return false; }
   if(player&&player.Riding){
     Toast("انزل من الموتوسيكل الأول (F) 🏍️"); return false; }
   return true; }
  void LockPlayer(bool on){
   if(!player)return;
   player.enabled=!on;
   if(player.cc)player.cc.enabled=!on;
   if(!on&&player.Rig)player.Rig.Snap(); }
  static float Smooth(float u){ u=Mathf.Clamp01(u);
   return u*u*(3f-2f*u); }
  // boat loop: ellipse on the lower lake, past the falls deck
  Vector3 BoatAt(float u,out float yaw){
   float a=u*Mathf.PI*2f;
   var c=new Vector3(-72f,0.35f,-508f);
   var p=c+new Vector3(Mathf.Cos(a)*52f,0f,Mathf.Sin(a)*27f);
   var d=new Vector3(-Mathf.Sin(a)*52f,0f,Mathf.Cos(a)*27f);
   yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
   return p; }
  public bool StartBoat(){
   if(!ReadyOnFoot())return false;
   if(!EconomySystem.Spend(BoatFare)){
     Toast($"معكش {BoatFare} ج.م لمركب البحيرة 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   BoatState="sailing"; rideT=0f; BoatProgress=0f;
   camT=0f; camView=0; LockPlayer(true);
   if(spray)spray.SetActive(true);
   pillT=0f; UpdatePill(0f);
   Toast($"مركب البحيرة ⛵ -{BoatFare} ج.م — هنلف البحيرة ونعدي على الشلالات");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  void StepBoat(float dt){
   if(!Boating)return;
   rideT+=dt; camT+=dt;
   if(camT>7f){ camT=0f; camView=(camView+1)%3; }
   float total=34f; float u=Mathf.Clamp01(rideT/total);
   BoatProgress=u;
   BoatState=u<0.45f?"sailing":u<0.62f?"falls":"returning";
   // start at the dock side of the ellipse (a=pi*1.18)
   Vector3 pos=BoatAt(0.59f+u,out float yaw);
   float bob=Mathf.Sin(timeAcc*2.2f)*0.12f;
   if(boat){ boat.transform.position=pos+Vector3.up*bob;
     boat.transform.rotation=Quaternion.Euler(
       Mathf.Sin(timeAcc*1.7f)*1.6f,yaw,Mathf.Sin(timeAcc*2.2f)*2.4f); }
   if(player){ player.transform.position=pos+new Vector3(0f,2.2f+bob,0f);
     player.transform.rotation=Quaternion.Euler(0f,yaw,0f); }
   if(u>=1f){
     BoatState="idle"; BoatProgress=0f;
     var d=SaveSystem.Data;
     d.fayBoat++; d.stamina=Mathf.Min(100f,d.stamina+20f);
     EconomySystem.AddXp(32); SaveSystem.Save();
     if(boat){ boat.transform.position=DockPos+new Vector3(-4f,0.4f,-12f);
       boat.transform.rotation=Quaternion.identity; }
     if(spray)spray.SetActive(false);
     if(player){ player.transform.position=DockPos+Vector3.up*0.4f;
       player.transform.rotation=Quaternion.Euler(0f,180f,0f); }
     LockPlayer(false);
     if(pill)pill.SetActive(false);
     Toast("جولة المركب خلصت ⛵ لفيت البحيرة وعديت على الشلالات يا كابتن");
     if(AudioManager.I)AudioManager.I.Pickup();
     RefreshPanel(); } }
  // sandboard run: walk up the crest, then carve down the face
  Vector3 BoardAt(float u,out float yaw,out float pitch){
   if(u<0.34f){ // climb to the crest
     float v=Smooth(u/0.34f);
     var p=Vector3.Lerp(new Vector3(-18f,0.8f,-438f),
       DuneTop+new Vector3(2f,0.4f,2f),v);
     p.y+=Mathf.Sin(v*Mathf.PI)*1.5f;
     yaw=125f; pitch=-12f; return p; }
   float w=(u-0.34f)/0.66f;
   float e=w*w*(0.55f+0.45f*w); // accelerating descent
   var q=Vector3.Lerp(DuneTop+new Vector3(2f,0.4f,2f),
     DuneBottom+new Vector3(0f,0.5f,0f),e);
   q.x+=Mathf.Sin(w*Mathf.PI*3.2f)*7f*(1f-w*0.5f); // S-carves
   yaw=218f+Mathf.Sin(w*Mathf.PI*3.2f)*26f;
   pitch=26f*(1f-w*0.75f);
   return q; }
  public bool StartBoard(){
   if(!ReadyOnFoot())return false;
   if(!EconomySystem.Spend(BoardFare)){
     Toast($"معكش {BoardFare} ج.م للتزحلق على الرمل 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   BoardState="climbing"; rideT=0f; BoardProgress=0f;
   camT=0f; camView=0; LockPlayer(true);
   pillT=0f; UpdatePill(0f);
   Toast($"تزحلق على الرمل 🏂 -{BoardFare} ج.م — اطلع الكثيب وانزل بسرعة");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  void StepBoard(float dt){
   if(!Boarding)return;
   rideT+=dt; camT+=dt;
   if(camT>6f){ camT=0f; camView=(camView+1)%3; }
   float total=26f; float u=Mathf.Clamp01(rideT/total);
   BoardProgress=u;
   BoardState=u<0.34f?"climbing":u<0.92f?"carving":"runout";
   Vector3 pos=BoardAt(u,out float yaw,out float pitch);
   if(board){ board.transform.position=pos+Vector3.down*0.55f;
     board.transform.rotation=Quaternion.Euler(pitch,yaw,
       BoardState=="carving"?Mathf.Sin(timeAcc*3.1f)*14f:0f); }
   if(player){ player.transform.position=pos+Vector3.up*0.35f;
     player.transform.rotation=Quaternion.Euler(
       BoardState=="carving"?10f:0f,yaw+90f,0f); }
   if(u>=1f){
     BoardState="idle"; BoardProgress=0f;
     var d=SaveSystem.Data;
     d.fayBoard++; d.stamina=Mathf.Min(100f,d.stamina+10f);
     EconomySystem.AddXp(34); SaveSystem.Save();
     if(board){ board.transform.position=new Vector3(-20f,0.9f,-438f);
       board.transform.rotation=Quaternion.Euler(-70f,0f,0f); }
     if(player){ player.transform.position=
         new Vector3(-18f,0.8f,-436f);
       player.transform.rotation=Quaternion.Euler(0f,180f,0f); }
     LockPlayer(false);
     if(pill)pill.SetActive(false);
     Toast("نزلت الكثيب كله 🏂 رمل في كل حتة بس النزلة تستاهل يا كابتن");
     if(AudioManager.I)AudioManager.I.Pickup();
     RefreshPanel(); } }
  public bool StartPot(){
   if(!ReadyOnFoot())return false;
   if(!EconomySystem.Spend(PotPrice)){
     Toast($"معكش {PotPrice} ج.م لعمل فخارة 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   PotState="throwing"; rideT=0f; PotProgress=0f;
   camT=0f; camView=0; LockPlayer(true);
   if(!wheelPot){
     wheelPot=Sph("FayWheelPot",PotteryPos+new Vector3(-7f,1.9f,8f),
       new Vector3(0.7f,0.8f,0.7f),ClayL,root.transform); }
   wheelPot.SetActive(true);
   if(player){ player.transform.position=
       PotteryPos+new Vector3(-7f,0.4f,10.2f);
     player.transform.rotation=Quaternion.Euler(0f,180f,0f); }
   pillT=0f; UpdatePill(0f);
   Toast($"عمل فخارة 🏺 -{PotPrice} ج.م — شكّلها على العجلة وبيعها للسياح");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  void StepPot(float dt){
   if(!Potting)return;
   rideT+=dt; camT+=dt;
   if(camT>6f){ camT=0f; camView=(camView+1)%3; }
   float total=16f; float u=Mathf.Clamp01(rideT/total);
   PotProgress=u;
   PotState=u<0.55f?"throwing":u<0.82f?"painting":"selling";
   if(wheelPot){
     float grow=0.55f+Smooth(u/0.55f)*0.75f;
     wheelPot.transform.localScale=new Vector3(
       0.7f*grow,0.8f*(0.6f+Smooth(u/0.55f)*0.7f),0.7f*grow);
     wheelPot.transform.rotation=Quaternion.Euler(0f,timeAcc*260f,0f);
     var r=wheelPot.GetComponent<Renderer>();
     if(r)r.sharedMaterial=Mat(u<0.55f?ClayL:u<0.82f?Blue:Gold); }
   if(u>=1f){
     PotState="idle"; PotProgress=0f;
     var d=SaveSystem.Data;
     d.fayPot++; EconomySystem.Earn(PotSell,"fayoum pottery sale");
     d.fayEarned+=PotSell;
     EconomySystem.AddXp(26); SaveSystem.Save();
     if(wheelPot)wheelPot.SetActive(false);
     if(player){ player.transform.position=
         PotteryPos+new Vector3(-7f,0.4f,13f);
       player.transform.rotation=Quaternion.Euler(0f,180f,0f); }
     LockPlayer(false);
     if(pill)pill.SetActive(false);
     Toast($"بعت فخارتك للسياح 🏺 +{PotSell} ج.م — إيدك حلوة يا كابتن");
     if(AudioManager.I)AudioManager.I.Pickup();
     RefreshPanel(); } }
  public bool BuyTea(){
   if(Busy)return false;
   if(teaCooldown>0f){
     Toast("لسه شارب شاي، استنى شوية 🍵"); return false; }
   if(!EconomySystem.Spend(TeaPrice)){
     Toast($"الشاي الفيومي بـ{TeaPrice} ج.م، فلوسك مش مكفية 🍵");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   teaCooldown=25f;
   var d=SaveSystem.Data;
   d.stamina=Mathf.Min(100f,d.stamina+25f);
   d.fayTea++; EconomySystem.AddXp(12); SaveSystem.Save();
   Toast($"شربت شاي فيومي 🍵 -{TeaPrice} ج.م • مراتك {d.fayTea}");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  public bool TakePhoto(){
   Vector3 pp=player?player.transform.position:Vector3.zero;
   if(Vector3.Distance(pp,Centre)>220f){
     Toast("روح الفيوم الأول عشان تصوّر عند الشلالات 📸"); return false; }
   if(photoCooldown>0f){
     Toast("السياح بيظبطوا نفسهم للصورة اللي جاية 📸"); return false; }
   photoCooldown=20f; flashT=0.35f;
   if(flashGo)flashGo.SetActive(true);
   var d=SaveSystem.Data;
   EconomySystem.Earn(PhotoPay,"wadi el rayan waterfalls photo");
   EconomySystem.AddXp(16);
   d.fayPhotos++; d.fayEarned+=PhotoPay; SaveSystem.Save();
   Toast($"صوّرت السياح عند شلالات وادي الريان 📸 +{PhotoPay} ج.م • صورك {d.fayPhotos}");
   if(AudioManager.I)AudioManager.I.Pickup();
   RefreshPanel(); return true; }
  public void DebugTick(float sec){
   float left=sec;
   while(left>0f){ float dt=Mathf.Min(0.1f,left); left-=dt;
     Tick(dt); }
   LateUpdate(); }
  void Update(){ Tick(Time.deltaTime); }
  void Tick(float dt){
   timeAcc+=dt;
   visT-=dt;
   if(visT<=0f){ visT=0.4f;
     Vector3 pp=player?player.transform.position:Vector3.zero;
     Vector3 cp=Camera.main?Camera.main.transform.position:pp;
     float nearDist=Mathf.Min(Vector3.Distance(pp,Centre),
       Vector3.Distance(cp,Centre));
     bool on=nearDist<420f||Busy;
     if(on!=visible)SetVisible(on); }
   if(panel&&panel.activeSelf){
     panelT-=dt;
     if(panelT<=0f){ panelT=0.6f; RefreshPanel(); }
     FitPanel(panel,780f,680f); }
   if(photoCooldown>0f)photoCooldown-=dt;
   if(teaCooldown>0f)teaCooldown-=dt;
   if(flashT>0f){ flashT-=dt;
     if(flashT<=0f&&flashGo)flashGo.SetActive(false); }
   float hr=SaveSystem.Data!=null?SaveSystem.Data.dayTime:12f;
   float nightF=(hr>17.8f||hr<5.6f)?1f:0.3f;
   foreach(var li in lamps) if(li)li.intensity=15f*nightF;
   StepBoat(dt); StepBoard(dt); StepPot(dt);
   UpdatePill(dt);
   if(!visible)return;
   // living waterfalls: ribbons shimmer, mist breathes
   for(int i=0;i<falls.Count;i++){
     var f=falls[i]; if(!f)continue;
     float s=1f+Mathf.Sin(timeAcc*7f+i*1.9f)*0.07f;
     f.localScale=new Vector3(f.localScale.x,11f*s,f.localScale.z); }
   for(int i=0;i<foam.Count;i++){
     var m=foam[i]; if(!m)continue;
     float s=1f+Mathf.Sin(timeAcc*2.6f+i*2.2f)*0.22f;
     m.localScale=new Vector3(2.2f*s,1.3f*s,2.2f*s); }
   for(int i=0;i<birds.Count;i++){
     var b=birds[i]; if(!b)continue;
     float a=timeAcc*0.14f+i*0.9f;
     var c=new Vector3(-96f,26f+Mathf.Sin(timeAcc*0.7f+i)*3f,-492f);
     b.position=c+new Vector3(Mathf.Cos(a)*46f,0f,Mathf.Sin(a)*30f);
     b.rotation=Quaternion.Euler(0f,
       Mathf.Atan2(-Mathf.Sin(a),Mathf.Cos(a))*Mathf.Rad2Deg+90f,
       Mathf.Sin(timeAcc*6f+i)*10f); }
   for(int i=0;i<fish.Count;i++){
     var f=fish[i]; if(!f)continue;
     float u=(timeAcc*0.22f+i*0.37f)%1f;
     float a=i*1.35f+0.6f;
     var baseP=LowerLake+new Vector3(Mathf.Cos(a)*38f,0.4f,
       Mathf.Sin(a)*20f);
     f.position=baseP+new Vector3(u*7f-3.5f,
       Mathf.Sin(u*Mathf.PI)*2.6f-0.4f,0f);
     f.rotation=Quaternion.Euler(Mathf.Cos(u*Mathf.PI)*-55f,90f,0f); }
   foreach(var (t,speed,lane) in traffic){
     if(!t)continue;
     float x=t.localPosition.x+speed*dt;
     if(x>4f)x=-272f; if(x<-272f)x=4f;
     t.localPosition=new Vector3(x,0f,lane); }
   foreach(var p in people){
     if(!p.go||!p.go.activeInHierarchy)continue;
     if(p.kind==1){
       float off=Mathf.Sin(timeAcc*0.12f+p.ph)*16f;
       float dir=Mathf.Cos(timeAcc*0.12f+p.ph)>=0f?90f:-90f;
       p.go.transform.localPosition=p.home+new Vector3(off,0f,0f);
       p.go.transform.localRotation=Quaternion.Euler(0f,dir,0f); }
     else if(p.kind==2){
       float off=Mathf.Sin(timeAcc*0.15f+p.ph)*7f;
       float dir=Mathf.Cos(timeAcc*0.15f+p.ph)>=0f?90f:-90f;
       p.go.transform.localPosition=p.home+new Vector3(off,0f,0f);
       p.go.transform.localRotation=Quaternion.Euler(0f,dir,0f); }
     else{
       p.go.transform.localPosition=p.home
         +Vector3.up*(Mathf.Abs(Mathf.Sin(timeAcc*1.8f+p.ph))*0.04f);
       p.go.transform.localRotation=Quaternion.Euler(0f,
         p.yaw+Mathf.Sin(timeAcc*0.6f+p.ph)*12f,0f); } } }
  void LateUpdate(){
   if(!Busy)return;
   var cam=Camera.main; if(!cam)return;
   Vector3 bp=player?player.transform.position:Centre;
   Vector3 eye,look;
   if(Boating){
     switch(camView%3){
      case 1: eye=bp+new Vector3(-26f,9f,20f);
        look=FallsPos+new Vector3(0f,4f,6f); break;
      case 2: { float a=timeAcc*0.15f;
        eye=bp+new Vector3(Mathf.Sin(a)*34f,14f,Mathf.Cos(a)*34f);
        look=bp; break; }
      default: eye=bp+new Vector3(24f,8f,-18f); look=bp; break; } }
   else if(Boarding&&BoardProgress>0.3f){
     switch(camView%3){
      case 1: eye=new Vector3(-88f,16f,-452f); look=bp; break;
      case 2: eye=bp+new Vector3(18f,7f,16f); look=bp; break;
      default: eye=new Vector3(-70f,24f,-500f); look=bp; break; } }
   else if(Potting){
     switch(camView%3){
      case 1: eye=PotteryPos+new Vector3(-18f,7f,20f);
        look=PotteryPos+new Vector3(-4f,2f,6f); break;
      case 2: eye=PotteryPos+new Vector3(14f,5f,18f);
        look=PotteryPos+new Vector3(-7f,2f,9f); break;
      default: eye=PotteryPos+new Vector3(-7f,6f,24f);
        look=PotteryPos+new Vector3(-7f,2f,9f); break; } }
   else{
     switch(camView%3){
      case 1: eye=bp+new Vector3(21f,6f,15f); look=bp; break;
      case 2: { float a=timeAcc*0.16f;
        eye=bp+new Vector3(Mathf.Sin(a)*30f,13f,Mathf.Cos(a)*30f);
        look=bp; break; }
      default: eye=bp+new Vector3(20f,7f,-14f);
        look=bp+new Vector3(-2f,1f,0f); break; } }
   cam.transform.position=Vector3.Distance(cam.transform.position,eye)>90f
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
   if(Boating){
     pillTitle.text=ArabicShaper.Shape("⛵ مركب البحيرة");
     pillBody.text=ArabicShaper.Shape(
       (BoatState=="falls"?"بنعدي على شلالات وادي الريان"
         :BoatState=="returning"?"راجعين على المرسى على مهلنا"
         :"ماشيين في البحيرة السفلى")
       +$"\nخلصت {(int)(BoatProgress*100f)}٪ من الجولة"); }
   else if(Boarding){
     pillTitle.text=ArabicShaper.Shape("🏂 تزحلق على الرمل");
     pillBody.text=ArabicShaper.Shape(
       (BoardState=="climbing"?"طالعين قمة الكثيب"
         :BoardState=="runout"?"النزلة خلصت، وقف على مهلك"
         :"نازلين وش الرمل بسرعة")
       +$"\nخلصت {(int)(BoardProgress*100f)}٪ من النزلة"); }
   else{
     pillTitle.text=ArabicShaper.Shape("🏺 قرية تونس للفخار");
     pillBody.text=ArabicShaper.Shape(
       (PotState=="painting"?"بنلون الفخارة بألوان فيومية"
         :PotState=="selling"?"السياح بيشتروا فخارتك"
         :"العجلة بتلف وإيدك بتشكّل الطين")
       +$"\nخلصت {(int)(PotProgress*100f)}٪ من الفخارة"); } }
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
   img.color=new Color(.05f,.30f,.34f,.97f);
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
   pill=new GameObject("HudPill_Fay279");
   pill.transform.SetParent(rootC,false);
   var prt=pill.AddComponent<RectTransform>();
   prt.anchorMin=prt.anchorMax=new Vector2(0f,0.5f);
   prt.pivot=new Vector2(0f,0.5f);
   prt.anchoredPosition=new Vector2(14f,40f);
   prt.sizeDelta=new Vector2(252f,118f);
   var pimg=pill.AddComponent<Image>();
   pimg.sprite=Bootstrap.RoundedSprite; pimg.type=Image.Type.Sliced;
   pimg.color=new Color(.05f,.30f,.34f,.90f); pimg.raycastTarget=false;
   Bootstrap.PanelOutline(pill);
   pillTitle=Bootstrap.Txt(pill.transform,"",20,new Vector2(.5f,1f),
     new Vector2(0f,-24f),new Color(.75f,.95f,1f));
   pillTitle.name="FayPillTitle279";
   pillTitle.rectTransform.sizeDelta=new Vector2(240f,32f);
   pillTitle.raycastTarget=false;
   pillBody=Bootstrap.Txt(pill.transform,"",18,new Vector2(.5f,1f),
     new Vector2(0f,-72f),Color.white);
   pillBody.name="FayPillBody279";
   pillBody.rectTransform.sizeDelta=new Vector2(240f,58f);
   pillBody.lineSpacing=1.15f; pillBody.raycastTarget=false;
   pill.SetActive(false);
   flashGo=new GameObject("FayFlash279");
   flashGo.transform.SetParent(rootC,false);
   var frt=flashGo.AddComponent<RectTransform>();
   frt.anchorMin=Vector2.zero; frt.anchorMax=Vector2.one;
   frt.offsetMin=Vector2.zero; frt.offsetMax=Vector2.zero;
   var fimg=flashGo.AddComponent<Image>();
   fimg.color=new Color(1f,1f,1f,0.85f); fimg.raycastTarget=false;
   flashGo.SetActive(false);
   panel=MakePanel(rootC,"FayPanel279");
   Bootstrap.ArtBanner(panel.transform,"achievements-banner",
     new Vector2(.5f,.5f),new Vector2(0f,282f),new Vector2(744f,88f),
     .95f,.45f);
   var logo=new GameObject("FayLogo279");
   logo.transform.SetParent(panel.transform,false);
   var lrt=logo.AddComponent<RectTransform>();
   lrt.anchorMin=lrt.anchorMax=new Vector2(.5f,.5f);
   lrt.anchoredPosition=new Vector2(332f,282f);
   lrt.sizeDelta=new Vector2(64f,64f);
   var limg=logo.AddComponent<Image>();
   limg.sprite=Bootstrap.Art("wasselha-logo"); limg.raycastTarget=false;
   titleText=Bootstrap.Txt(panel.transform,"الفيوم ووادي الريان 🌊",34,
     new Vector2(.5f,.5f),new Vector2(-34f,282f),Bootstrap.BrandCream);
   titleText.name="FayTitle279";
   titleText.font=Bootstrap.DisplayFont;
   titleText.rectTransform.sizeDelta=new Vector2(600f,52f);
   titleText.raycastTarget=false;
   statsText=Bootstrap.Txt(panel.transform,"",20,new Vector2(.5f,.5f),
     new Vector2(0f,178f),Bootstrap.BrandCream);
   statsText.name="FayStats279";
   statsText.rectTransform.sizeDelta=new Vector2(736f,108f);
   statsText.lineSpacing=1.15f; statsText.raycastTarget=false;
   var boatBtn=MkBtn(panel.transform,$"مركب البحيرة ⛵ {BoatFare} ج.م",
     new Vector2(188f,84f),new Vector2(356f,58f),Teal,
     ()=>{ Close(); StartBoat(); },"FayBoatBtn279");
   boatBtnText=boatBtn.GetComponentInChildren<Text>();
   var boardBtn=MkBtn(panel.transform,$"تزحلق على الرمل 🏂 {BoardFare} ج.م",
     new Vector2(-188f,84f),new Vector2(356f,58f),Orange,
     ()=>{ Close(); StartBoard(); },"FayBoardBtn279");
   boardBtnText=boardBtn.GetComponentInChildren<Text>();
   var potBtn=MkBtn(panel.transform,$"اعمل فخارة وبيعها 🏺 {PotPrice} ج.م",
     new Vector2(188f,14f),new Vector2(356f,58f),Clay,
     ()=>{ Close(); StartPot(); },"FayPotBtn279");
   potBtnText=potBtn.GetComponentInChildren<Text>();
   MkBtn(panel.transform,$"شاي فيومي 🍵 {TeaPrice} ج.م",
     new Vector2(-188f,14f),new Vector2(356f,58f),PalmD,
     ()=>BuyTea(),"FayTeaBtn279");
   MkBtn(panel.transform,$"صوّر عند الشلالات 📸 +{PhotoPay} ج.م",
     new Vector2(188f,-56f),new Vector2(356f,58f),new Color(.48f,.25f,.72f),
     ()=>{ Close(); TakePhoto(); },"FayPhotoBtn279");
   MkBtn(panel.transform,"طلبات السياح 🌊 من الموبايل",
     new Vector2(-188f,-56f),new Vector2(356f,58f),Sky,
     ()=>{ Close();
       Toast("طلبات سياح الفيوم في لوحة الطلبات 🌊 استلم من المرسى والفخار ووصّل بيوت الضيافة"); },
     "FayJobsBtn279");
   MkBtn(panel.transform,"روح للفيوم 🗺️",
     new Vector2(188f,-126f),new Vector2(356f,58f),
     Bootstrap.BrandNavySoft,()=>{ Close();
       Toast("الفيوم آخر الطريق الجنوبي 🌊 شلالات وبحيرة وكثبان وفخار"); },
     "FayGoBtn279");
   MkBtn(panel.transform,"اقفل ✕",new Vector2(-188f,-126f),
     new Vector2(356f,58f),new Color(.62f,.16f,.16f),Close,
     "FayClose279");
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
   if(titleText)titleText.text=ArabicShaper.Shape("الفيوم ووادي الريان 🌊");
   if(statsText)statsText.text=ArabicShaper.Shape(
     $"شلالات وبحيرتين وكثبان رمل وقرية فخار 🌊\n"
     +$"جولات مركب {d.fayBoat} • نزلات رمل {d.fayBoard} • فخار بعته {d.fayPot}\n"
     +$"شاي فيومي {d.fayTea} • صور الشلالات {d.fayPhotos} • طلبات سياح {d.fayJobs} • كسبت {d.fayEarned} ج.م\n"
     +(Boating?"راكب مركب البحيرة دلوقتي"
       :Boarding?"بتتزحلق على الكثيب دلوقتي"
       :Potting?"بتعمل فخارة في قرية تونس دلوقتي"
       :"اختار: مركب البحيرة، تزحلق الرمل، فخارة أو تصوير عند الشلالات"));
   if(boatBtnText)boatBtnText.text=ArabicShaper.Shape(Boating
     ?$"المركب ماشية ⛵ {(int)(BoatProgress*100f)}٪"
     :$"مركب البحيرة ⛵ {BoatFare} ج.م");
   if(boardBtnText)boardBtnText.text=ArabicShaper.Shape(Boarding
     ?$"النزلة شغالة 🏂 {(int)(BoardProgress*100f)}٪"
     :$"تزحلق على الرمل 🏂 {BoardFare} ج.م");
   if(potBtnText)potBtnText.text=ArabicShaper.Shape(Potting
     ?$"الفخارة بتتعمل 🏺 {(int)(PotProgress*100f)}٪"
     :$"اعمل فخارة وبيعها 🏺 {PotPrice} ج.م");
   foreach(var b in panel.GetComponentsInChildren<Button>(true)){
     var lbl=b.GetComponentInChildren<Text>(); if(!lbl)continue;
     if(b.name=="FayTeaBtn279")lbl.text=
       ArabicShaper.Shape($"شاي فيومي 🍵 {TeaPrice} ج.م");
     else if(b.name=="FayPhotoBtn279")lbl.text=
       ArabicShaper.Shape($"صوّر عند الشلالات 📸 +{PhotoPay} ج.م");
     else if(b.name=="FayJobsBtn279")lbl.text=
       ArabicShaper.Shape("طلبات السياح 🌊 من الموبايل");
     else if(b.name=="FayGoBtn279")lbl.text=
       ArabicShaper.Shape("روح للفيوم 🗺️");
     else if(b.name=="FayClose279")lbl.text=
       ArabicShaper.Shape("اقفل ✕"); } }
  void Toast(string m){ if(UI.Toast.I)UI.Toast.I.Show(m); }
 }
}
