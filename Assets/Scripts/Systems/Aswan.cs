using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player;
using OjolEgypt.City; using OjolEgypt.UI;
namespace OjolEgypt.Systems {
 // p274 HUGE LEAP 80: ASWAN «أسوان» Nubian village expansion.
 // A whole new Upper-Egypt district south-east of the city
 // (centre 468,-438), reached by a desert highway east along
 // z=-312 then south to the gate. Colourful Nubian houses with
 // domes/vaults and painted geometric patterns, a spice market
 // with mounds of paprika/turmeric/hibiscus, a crocodile house
 // visit (pool + crocs), a rideable felucca loop on the Nile
 // past granite boulders and the far-bank hills, tourist jobs
 // (JobType.Aswan), marked asphalt parking bays (never sidewalk
 // parking). No crocodile/felucca mesh exists in Assets, so those
 // shells are built from primitives like the tram/balloon/horse
 // -- documented honestly; every car/person is a ready model.
 // Roots sleep when far; static decor is combined into a few
 // merged meshes (LOD/renderer budget).
 [DefaultExecutionOrder(951)]
 public class Aswan : MonoBehaviour {
  public static Aswan I;
  public PlayerController player;
  public static readonly Vector3 Centre=new Vector3(468f,0f,-438f);
  public static readonly Vector3 Gate=new Vector3(468f,0f,-424f);
  public static readonly Vector3 VillagePos=new Vector3(398f,0f,-404f);
  public static readonly Vector3 PhotoPoint=new Vector3(398f,0f,-430f);
  public static readonly Vector3 SpicePos=new Vector3(516f,0f,-408f);
  public static readonly Vector3 CrocPos=new Vector3(568f,0f,-406f);
  public static readonly Vector3 DockPos=new Vector3(468f,0f,-468f);
  public static readonly Vector3 FeluccaStart=new Vector3(468f,0f,-496f);
  public const int FeluccaFare=60, CrocTicket=30,
    SpicePrice=25, PhotoPay=60;
  public bool PanelOpen=>panel&&panel.activeSelf;
  public string FeluccaState{get;private set;}="idle";
  // idle/boarding/sailing/alighting
  public bool FeluccaRiding=>FeluccaState!="idle";
  public float FeluccaProgress{get;private set;}
  public Vector3 FeluccaPos=>felucca?felucca.position:FeluccaStart;
  public bool Busy=>FeluccaRiding;
  public int Pieces{get;private set;}
  public int ParkedCars{get;private set;}
  public int HouseCount{get;private set;}
  public int SpiceStallCount{get;private set;}
  public int CrocCount{get;private set;}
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
  GameObject root,staticRoot,peopleRoot,nileRoot,carsRoot;
  GameObject panel,pill,flashGo;
  Transform felucca,sail;
  Text statsText,titleText,pillTitle,pillBody,feluccaBtnText,crocBtnText;
  float visT,panelT,pillT,photoCooldown,crocCooldown,flashT,timeAcc;
  float rideT,camT; int camView;
  bool visible;
  static readonly Color Navy=new Color(.07f,.13f,.28f),
   Orange=new Color(.96f,.45f,.08f), Cream=new Color(.96f,.92f,.82f),
   White=new Color(.97f,.95f,.90f), Gold=new Color(.88f,.66f,.20f),
   Glow=new Color(1f,.78f,.38f), Red=new Color(.72f,.16f,.20f),
   Wood=new Color(.45f,.32f,.20f), WoodD=new Color(.33f,.22f,.14f),
   Steel=new Color(.55f,.58f,.62f), Dark=new Color(.13f,.13f,.16f),
   Pink=new Color(.92f,.35f,.58f), Sky=new Color(.35f,.65f,.95f),
   Teal=new Color(.05f,.45f,.46f), Turq=new Color(.10f,.72f,.74f),
   Nile=new Color(.06f,.40f,.52f), NileDeep=new Color(.04f,.28f,.44f),
   Sand=new Color(.84f,.70f,.46f), SandL=new Color(.91f,.79f,.55f),
   SandD=new Color(.72f,.57f,.37f), Asphalt=new Color(.23f,.23f,.25f),
   PalmG=new Color(.20f,.48f,.22f), PalmD=new Color(.14f,.36f,.17f),
   Glass=new Color(.35f,.62f,.78f), StoneD=new Color(.64f,.52f,.38f),
   Yellow=new Color(.96f,.78f,.18f), Purple=new Color(.48f,.25f,.72f),
   Green=new Color(.16f,.55f,.30f), Lapis=new Color(.10f,.22f,.62f),
   Terra=new Color(.72f,.34f,.20f), Grass=new Color(.24f,.44f,.22f),
   Hill=new Color(.76f,.60f,.42f), Granite=new Color(.42f,.40f,.44f),
   GraniteD=new Color(.30f,.29f,.33f), CrocG=new Color(.22f,.42f,.24f),
   CrocD=new Color(.15f,.30f,.17f), NubBlue=new Color(.08f,.42f,.78f),
   NubPink=new Color(.94f,.48f,.62f), NubYellow=new Color(.97f,.72f,.14f),
   NubTurq=new Color(.08f,.68f,.66f), NubOrange=new Color(.94f,.46f,.12f),
   Paprika=new Color(.78f,.16f,.10f), Turmeric=new Color(.94f,.62f,.08f),
   Hibiscus=new Color(.62f,.10f,.30f), Herb=new Color(.24f,.52f,.20f),
   Cumin=new Color(.55f,.38f,.22f);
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
   var g=Box("AswBeam",mid,new Vector3(thick,thick,len),c,parent,glow);
   if(len>0.01f)g.transform.localRotation=
     Quaternion.LookRotation(dir.normalized); }
  void Sign(Transform parent,string text,Vector3 p,float rotY,
      float h,float w)=>CityGenerator.SignText(parent,text,p,rotY,h,w);
  void Point(Vector3 at,string prompt,System.Action use){
   var go=new GameObject("AswInteract");
   go.transform.SetParent(transform,false); go.transform.position=at;
   var ip=go.AddComponent<InteractPoint>();
   ip.prompt=prompt; ip.onUse=use; ip.player=player;
   ip.needsOnFoot=true; }
  void Awake(){ I=this; }
  void Start(){ var rngState=Random.state;
   SaveSystem.EnsureLoaded();
   root=new GameObject("AswanRoot");
   root.transform.SetParent(transform,false);
   staticRoot=new GameObject("AswStatic");
   staticRoot.transform.SetParent(root.transform,false);
   nileRoot=new GameObject("AswNile");
   nileRoot.transform.SetParent(root.transform,false);
   carsRoot=new GameObject("AswParkedCars");
   carsRoot.transform.SetParent(root.transform,false);
   BuildHighway(); BuildGrounds(); BuildCorniche(); BuildVillage();
   BuildSpiceMarket(); BuildCrocHouse(); BuildParking();
   BuildFelucca(); BuildNile(); BuildPeople();
   BuildTraffic(); BuildUI();
   StaticCombiner.Combine(staticRoot.transform,"P274AswStatic",
     tr=>tr.name=="SignText"||tr.name=="AswLamp");
   StaticCombiner.Combine(carsRoot.transform,"P274AswCars",tr=>false);
   StaticCombiner.Combine(nileRoot.transform,"P274AswNile",
     tr=>tr.name.Contains("Wave"));
   Point(Gate+new Vector3(0f,0f,-4f),"أسوان ⛵",Open);
   Point(DockPos,
     $"اركب الفلوكة في النيل ({FeluccaFare} ج.م) ⛵",
     ()=>StartFelucca());
   Point(CrocPos+new Vector3(0f,0f,-16f),
     $"زور بيت التماسيح ({CrocTicket} ج.م) 🐊",
     ()=>VisitCrocodiles());
   Point(PhotoPoint,
     $"صوّر السياح في القرية النوبية (+{PhotoPay} ج.م) 📸",
     ()=>TakeVillagePhoto());
   Point(SpicePos+new Vector3(0f,0f,-14f),
     $"اشتري بهارات من السوق ({SpicePrice} ج.م) 🌶️",
     ()=>BuySpices());
   SetVisible(false);
   Random.state=rngState; }
  public void SetVisible(bool on){ visible=on;
   if(root)root.SetActive(on);
   if(peopleRoot)peopleRoot.SetActive(on); }
  // ---- desert highway: market south-east -> east -> south -> gate ----
  void BuildHighway(){ var t=staticRoot.transform;
   Box("AswDesertEast",new Vector3(384f,-0.3f,-312f),
     new Vector3(196f,0.55f,46f),Sand,t);
   Box("AswDesertSouth",new Vector3(468f,-0.3f,-377f),
     new Vector3(46f,0.55f,140f),Sand,t);
   Box("AswHighwayEast",new Vector3(384f,0.06f,-312f),
     new Vector3(190f,0.05f,14f),Asphalt,t);
   for(float x=300f;x<468f;x+=8f)
     Box("AswRoadDash",new Vector3(x,0.11f,-312f),
       new Vector3(3.4f,0.02f,0.3f),Cream,t);
   foreach(float dz in new[]{-6.5f,6.5f})
     Box("AswRoadEdge",new Vector3(384f,0.1f,-312f+dz),
       new Vector3(190f,0.02f,0.3f),NubTurq,t);
   Box("AswHighwaySouth",new Vector3(468f,0.06f,-377f),
     new Vector3(14f,0.05f,142f),Asphalt,t);
   for(float z=-442f;z<-320f;z+=8f)
     Box("AswRoadDash",new Vector3(468f,0.11f,z),
       new Vector3(0.3f,0.02f,3.4f),Cream,t);
   foreach(float dx in new[]{-6.5f,6.5f})
     Box("AswRoadEdge",new Vector3(468f+dx,0.1f,-377f),
       new Vector3(0.3f,0.02f,142f),NubTurq,t);
   foreach(var (sx,sz,ry) in new[]{(318f,-303f,0f),(436f,-321f,180f)}){
     Box("AswDirBoard",new Vector3(sx,3.4f,sz),
       new Vector3(11f,1.9f,0.3f),NubBlue,t,true);
     Sign(t,"أسوان ⛵",new Vector3(sx,3.4f,sz+(ry==0f?-0.22f:0.22f)),
       ry,0.72f,10.2f);
     Cyl("AswDirPost",new Vector3(sx,1.5f,sz),0.2f,3f,Steel,t); }
   Box("AswDirBoardS",new Vector3(459f,3.4f,-356f),
     new Vector3(0.3f,1.9f,11f),NubBlue,t,true);
   Sign(t,"أسوان ⛵",new Vector3(458.78f,3.4f,-356f),90f,0.72f,10.2f);
   Sign(t,"أسوان ⛵",new Vector3(459.22f,3.4f,-356f),-90f,0.72f,10.2f);
   Cyl("AswDirPost",new Vector3(459f,1.5f,-356f),0.2f,3f,Steel,t);
   for(int i=0;i<7;i++){ float x=308f+i*26f;
     Cyl("AswRoadLamp",new Vector3(x,3.6f,-320.5f),0.2f,7.2f,Steel,t,true);
     Sph("AswLampGlobe",new Vector3(x,7.4f,-320.5f),
       Vector3.one*0.55f,Glow,t,true); }
   for(int i=0;i<5;i++){ float z=-332f-i*24f;
     Cyl("AswRoadLamp",new Vector3(476.5f,3.6f,z),0.2f,7.2f,Steel,t,true);
     Sph("AswLampGlobe",new Vector3(476.5f,7.4f,z),
       Vector3.one*0.55f,Glow,t,true); }
   foreach(var p in new[]{new Vector3(330f,0f,-298f),
       new Vector3(398f,0f,-326f),new Vector3(452f,0f,-297f),
       new Vector3(482f,0f,-344f),new Vector3(454f,0f,-396f)})
     Palm(p,7.5f,0.7f);
   for(int i=0;i<9;i++){
     float x=306f+i*20f, z=i%2==0?-296f:-328f;
     Sph("AswGraniteRock",new Vector3(x,0.5f,z),
       new Vector3(2.2f+(i%3)*0.9f,1.4f,1.8f),Granite,t); } }
  void Palm(Vector3 p,float h,float lean){ var t=staticRoot.transform;
   Beam(t,p,p+new Vector3(lean,h,0f),0.42f,WoodD);
   Vector3 top=p+new Vector3(lean,h,0f);
   for(int i=0;i<7;i++){ float a=i/7f*Mathf.PI*2f;
     Beam(t,top+Vector3.up*0.25f,
       top+new Vector3(Mathf.Cos(a)*3.4f,-0.9f,Mathf.Sin(a)*3.4f),
       0.24f,i%2==0?PalmG:PalmD); }
   Sph("AswPalmDates",top+new Vector3(0.45f,-0.6f,0.3f),
     Vector3.one*0.7f,Orange,t); }
  void BuildGrounds(){ var t=staticRoot.transform;
   Box("AswGround",new Vector3(468f,-0.3f,-428f),
     new Vector3(300f,0.55f,150f),SandL,t);
   Box("AswPlaza",new Vector3(468f,0.04f,-418f),
     new Vector3(34f,0.08f,44f),Cream,t);
   Color[] bands={NubBlue,NubPink,NubYellow,NubTurq,NubOrange};
   for(int i=0;i<5;i++)
     Box("AswPlazaBand",new Vector3(468f,0.09f,-402f-i*8f),
       new Vector3(34f,0.02f,0.9f),bands[i],t);
   foreach(float dx in new[]{-8.5f,8.5f}){
     Box("AswGatePost",new Vector3(468f+dx,4.5f,-428f),
       new Vector3(2.4f,9f,2.4f),White,t,false,true);
     Box("AswGatePostTrim",new Vector3(468f+dx,9.25f,-428f),
       new Vector3(3f,0.5f,3f),NubBlue,t);
     var dia=Box("AswGateDiamond",new Vector3(468f+dx,6.2f,-429.35f),
       new Vector3(1.5f,1.5f,0.18f),NubPink,t,true);
     dia.transform.localRotation=Quaternion.Euler(0f,0f,45f);
     Sph("AswGateLamp",new Vector3(468f+dx,9.9f,-428f),
       Vector3.one*0.8f,Glow,t,true); }
   Box("AswGateBoard",new Vector3(468f,10.6f,-428f),
     new Vector3(20f,2.8f,0.7f),NubBlue,t);
   Box("AswGateTrim",new Vector3(468f,12.15f,-428f),
     new Vector3(20.6f,0.3f,0.9f),NubYellow,t,true);
   Sign(t,"أسوان ⛵",new Vector3(468f,10.6f,-427.58f),180f,1.6f,18f);
   Sign(t,"أسوان ⛵",new Vector3(468f,10.6f,-428.42f),0f,1.6f,18f);
   foreach(float dx in new[]{-13f,13f})
     Palm(new Vector3(468f+dx,0f,-428f),8.5f,0.8f); }
  void BuildCorniche(){ var t=staticRoot.transform;
   Box("AswCornicheRoad",new Vector3(468f,0.06f,-442f),
     new Vector3(264f,0.05f,12f),Asphalt,t);
   for(float x=340f;x<598f;x+=8f)
     Box("AswCornicheDash",new Vector3(x,0.11f,-442f),
       new Vector3(3.4f,0.02f,0.3f),Cream,t);
   foreach(float dz in new[]{-5.5f,5.5f})
     Box("AswCornicheEdge",new Vector3(468f,0.1f,-442f+dz),
       new Vector3(264f,0.02f,0.3f),NubTurq,t);
   Box("AswNorthSidewalk",new Vector3(468f,0.09f,-433f),
     new Vector3(264f,0.12f,5f),Cream,t);
   // felucca dock: wooden jetty into the Nile + ticket shelter
   Box("AswPromenade",new Vector3(468f,0.07f,-476f),
     new Vector3(264f,0.1f,22f),new Color(.88f,.80f,.64f),t);
   Color[] bands={NubBlue,NubPink,NubYellow,NubTurq,NubOrange};
   for(int i=0;i<13;i++)
     Box("AswPromenadeBand",new Vector3(348f+i*20f,0.13f,-476f),
       new Vector3(1f,0.02f,22f),bands[i%5],t);
   Box("AswNileWall",new Vector3(468f,0.5f,-487.5f),
     new Vector3(264f,1f,1.2f),Granite,t,false,true);
   Beam(t,new Vector3(338f,1.65f,-487f),new Vector3(598f,1.65f,-487f),
     0.1f,NubBlue);
   Beam(t,new Vector3(338f,1.15f,-487f),new Vector3(598f,1.15f,-487f),
     0.08f,NubBlue);
   for(float x=340f;x<598f;x+=8f)
     Cyl("AswRailPost",new Vector3(x,1.15f,-487f),0.09f,1.3f,NubBlue,t);
   Box("AswDockJetty",new Vector3(468f,0.55f,-494f),
     new Vector3(7f,0.4f,16f),Wood,t,false,true);
   for(int i=0;i<5;i++)
     Box("AswDockPlank",new Vector3(468f,0.78f,-488f-i*3.2f),
       new Vector3(7.2f,0.08f,0.5f),WoodD,t);
   foreach(float dx in new[]{-3.2f,3.2f})
     for(int i=0;i<3;i++)
       Cyl("AswDockPost",new Vector3(468f+dx,0.4f,-490f-i*6f),
         0.28f,1.8f,WoodD,t);
   Box("AswDockSignBoard",new Vector3(468f,5.6f,-466f),
     new Vector3(19f,1.8f,0.3f),Navy,t);
   Sign(t,"مرسى الفلوكة ⛵",new Vector3(468f,5.6f,-466.22f),0f,0.9f,18f);
   Sign(t,"مرسى الفلوكة ⛵",new Vector3(468f,5.6f,-465.78f),180f,0.9f,18f);
   foreach(float dx in new[]{-8f,8f})
     Cyl("AswDockSignPost",new Vector3(468f+dx,2.4f,-466f),0.16f,4.8f,Steel,t);
   for(int i=0;i<11;i++){ float x=352f+i*23f;
     if(Mathf.Abs(x-468f)>16f)Palm(new Vector3(x,0f,-470f),8.2f,0.8f);
     Box("AswBench",new Vector3(x+6f,0.55f,-482f),
       new Vector3(3.6f,0.24f,1f),Wood,t);
     Box("AswBenchBack",new Vector3(x+6f,1.05f,-481.4f),
       new Vector3(3.6f,0.8f,0.18f),bands[i%5],t);
     Cyl("AswPromLampPost",new Vector3(x+11f,2.6f,-484f),
       0.14f,5.2f,Steel,t);
     Sph("AswPromLamp",new Vector3(x+11f,5.45f,-484f),
       Vector3.one*0.55f,Glow,t,true); }
   AddLamp(new Vector3(468f,7f,-462f),new Color(1f,.85f,.6f),18f,36f);
   AddLamp(new Vector3(398f,7f,-420f),new Color(1f,.85f,.6f),16f,32f);
   AddLamp(new Vector3(530f,7f,-420f),new Color(1f,.8f,.55f),16f,32f); }
  void AddLamp(Vector3 p,Color c,float intensity,float range){
   var go=new GameObject("AswLamp");
   go.transform.SetParent(staticRoot.transform,false);
   go.transform.localPosition=p;
   var li=go.AddComponent<Light>();
   li.type=LightType.Point; li.color=c;
   li.intensity=intensity; li.range=range; li.shadows=LightShadows.None;
   lamps.Add(li); }
  // ---- Nubian village: colourful domed houses, painted patterns ----
  void NubianHouse(float x,float z,Color body,Color accent,bool dome,
      string sign){
   var t=staticRoot.transform;
   Box("AswanHouse",new Vector3(x,2.6f,z),
     new Vector3(16f,5.2f,14f),body,t,false,true);
   Box("AswHouseBase",new Vector3(x,0.5f,z),
     new Vector3(16.8f,1f,14.8f),White,t);
   Box("AswHouseBand",new Vector3(x,5.35f,z-7.1f),
     new Vector3(16.4f,0.55f,0.3f),accent,t,true);
   if(dome){
     var d=Sph("AswanDome",new Vector3(x,5.2f,z),
       new Vector3(11f,6.4f,11f),accent,t);
     Cyl("AswDomeFinial",new Vector3(x,8.9f,z),0.35f,1.4f,Gold,t,true);
     Sph("AswDomeBall",new Vector3(x,9.8f,z),Vector3.one*0.65f,Gold,t,true);
   } else {
     var v=Cyl("AswanVault",new Vector3(x,5.4f,z),9f,13f,accent,t);
     v.transform.localRotation=Quaternion.Euler(0f,0f,90f);
     v.transform.localScale=new Vector3(9f,6.5f,9f);
     Box("AswVaultCap",new Vector3(x,5.1f,z),
       new Vector3(14f,0.6f,14.6f),White,t); }
   // arched door + windows on the south face
   Box("AswHouseDoor",new Vector3(x,1.9f,z-7.12f),
     new Vector3(2.6f,3.8f,0.3f),WoodD,t);
   var arch=Cyl("AswDoorArch",new Vector3(x,3.85f,z-7.12f),
     2.9f,0.32f,accent,t,true);
   arch.transform.localRotation=Quaternion.Euler(90f,0f,0f);
   arch.transform.localScale=new Vector3(2.9f,0.16f,2.9f);
   foreach(float dx in new[]{-5f,5f}){
     Box("AswHouseWindow",new Vector3(x+dx,3.1f,z-7.12f),
       new Vector3(2.2f,2.4f,0.3f),Glass,t);
     Box("AswWindowFrame",new Vector3(x+dx,4.45f,z-7.14f),
       new Vector3(2.7f,0.35f,0.32f),accent,t);
     Box("AswWindowSill",new Vector3(x+dx,1.8f,z-7.3f),
       new Vector3(2.7f,0.3f,0.7f),White,t); }
   // painted geometric pattern: diamonds + triangles row
   Color[] pat={White,NubYellow,NubPink,NubTurq};
   for(int i=0;i<5;i++){
     float px=x-6f+i*3f;
     var dia=Box("AswPaintDiamond",new Vector3(px,4.55f,z-7.16f),
       new Vector3(1.15f,1.15f,0.16f),pat[(i+HouseCount)%4],t,true);
     dia.transform.localRotation=Quaternion.Euler(0f,0f,45f);
     var tri=Box("AswPaintTriangle",new Vector3(px+1.5f,1.15f,z-7.16f),
       new Vector3(1.2f,1.2f,0.16f),pat[(i+HouseCount+2)%4],t,true);
     tri.transform.localRotation=Quaternion.Euler(0f,0f,45f); }
   // courtyard wall + pots + hanging lantern
   foreach(float dx in new[]{-8.6f,8.6f})
     Box("AswCourtyardWall",new Vector3(x+dx,1.1f,z-9f),
       new Vector3(0.5f,2.2f,4.4f),body,t,false,true);
   for(int i=0;i<3;i++)
     Cyl("AswClayPot",new Vector3(x-3.4f+i*3.4f,0.55f,z-8.6f),
       1.05f,1.1f,i%2==0?Terra:NubTurq,t);
   Sph("AswHouseLantern",new Vector3(x+2.2f,4.1f,z-7.7f),
     Vector3.one*0.55f,Glow,t,true);
   if(sign!=null){
     Box("AswHouseSignBoard",new Vector3(x,6.3f,z-7.3f),
       new Vector3(11f,1.5f,0.3f),Navy,t);
     Sign(t,sign,new Vector3(x,6.3f,z-7.52f),0f,0.75f,10.4f); }
   HouseCount++; }
  void BuildVillage(){ var t=staticRoot.transform;
   Box("AswVillageLane",new Vector3(398f,0.05f,-400f),
     new Vector3(112f,0.06f,10f),SandD,t);
   Box("AswVillagePlaza",new Vector3(398f,0.05f,-424f),
     new Vector3(112f,0.06f,9f),Cream,t);
   Color[] bodies={NubBlue,NubPink,NubYellow,NubTurq,NubOrange,White};
   Color[] accents={White,NubBlue,Terra,NubPink,Lapis,NubTurq};
   string[] signs={"بيت النوبة 💙","كافيه النيل ☕",null,
     "بيت الضيافة النوبي",null,"ورشة الخوص 🧺"};
   for(int i=0;i<5;i++)
     NubianHouse(358f+i*20f,-412f,bodies[i%6],accents[i%6],
       i%2==0,signs[i]);
   for(int i=0;i<5;i++)
     NubianHouse(368f+i*20f,-388f,bodies[(i+3)%6],accents[(i+2)%6],
       i%2==1,i==2?signs[5]:null);
   // village gate arch + welcome sign
   foreach(float dx in new[]{-7f,7f}){
     Box("AswVillageGatePost",new Vector3(398f+dx,3.6f,-428f),
       new Vector3(1.8f,7.2f,1.8f),NubBlue,t,false,true);
     Sph("AswVillageGateDome",new Vector3(398f+dx,7.6f,-428f),
       new Vector3(2.6f,2.2f,2.6f),NubPink,t); }
   Box("AswVillageGateBoard",new Vector3(398f,8.6f,-428f),
     new Vector3(17f,2.2f,0.6f),NubTurq,t);
   Sign(t,"القرية النوبية 💙",new Vector3(398f,8.6f,-428.42f),0f,1.1f,16f);
   Sign(t,"القرية النوبية 💙",new Vector3(398f,8.6f,-427.58f),180f,1.1f,16f);
   foreach(var p in new[]{new Vector3(348f,0f,-400f),
       new Vector3(448f,0f,-400f),new Vector3(398f,0f,-376f)})
     Palm(p,8f,0.7f); }
  // ---- spice market ----
  void SpiceStall(float x,float z,Color awning,int seed){
   var t=staticRoot.transform;
   Box("SpiceStall",new Vector3(x,0.8f,z),
     new Vector3(9f,1.6f,4.2f),Wood,t,false,true);
   Box("AswSpiceCloth",new Vector3(x,1.68f,z),
     new Vector3(8.6f,0.2f,3.8f),awning,t,true);
   Color[] spices={Paprika,Turmeric,Hibiscus,Herb,Cumin,NubOrange};
   for(int k=0;k<4;k++){
     float px=x-3.2f+k*2.15f;
     Cyl("AswSpiceBasket",new Vector3(px,1.95f,z-0.7f),
       1.7f,0.55f,WoodD,t);
     Sph("SpiceCone",new Vector3(px,2.45f,z-0.7f),
       new Vector3(1.55f,1.25f,1.55f),spices[(seed+k)%6],t);
     Sph("AswSpiceTip",new Vector3(px,3.05f,z-0.7f),
       Vector3.one*0.5f,spices[(seed+k)%6],t);
     Sph("AswSpiceSack",new Vector3(px,0.65f,z+2.6f),
       new Vector3(1.5f,1.3f,1.5f),k%2==0?SandD:Cream,t);
     Sph("AswSackSpice",new Vector3(px,1.35f,z+2.6f),
       new Vector3(1.15f,0.55f,1.15f),spices[(seed+k+3)%6],t); }
   foreach(float dx in new[]{-4.2f,4.2f})
     Cyl("AswSpicePost",new Vector3(x+dx,2.6f,z+1.7f),0.12f,5.2f,WoodD,t);
   var awn=Box("AswSpiceAwning",new Vector3(x,5.1f,z),
     new Vector3(10f,0.22f,5.6f),awning,t);
   awn.transform.localRotation=Quaternion.Euler(-10f,0f,0f);
   for(int i=0;i<4;i++)
     Box("AswAwningStripe",new Vector3(x-3.6f+i*2.4f,5.32f,z),
       new Vector3(1.1f,0.1f,5.4f),White,t)
       .transform.localRotation=Quaternion.Euler(-10f,0f,0f);
   SpiceStallCount++; }
  void BuildSpiceMarket(){ var t=staticRoot.transform;
   Box("AswSpiceGround",new Vector3(516f,0.05f,-408f),
     new Vector3(72f,0.06f,34f),SandD,t);
   Color[] awn={Paprika,NubTurq,NubYellow,NubPink,NubBlue,NubOrange};
   for(int i=0;i<4;i++)SpiceStall(492f+i*16f,-416f,awn[i],i);
   for(int i=0;i<4;i++)SpiceStall(492f+i*16f,-398f,awn[i+2],i+3);
   Box("AswSpiceSignBoard",new Vector3(516f,8.2f,-424f),
     new Vector3(30f,2.4f,0.6f),Paprika,t);
   Sign(t,"سوق البهارات 🌶️",new Vector3(516f,8.2f,-424.42f),0f,1.25f,28f);
   Sign(t,"سوق البهارات 🌶️",new Vector3(516f,8.2f,-423.58f),180f,1.25f,28f);
   foreach(float dx in new[]{-13f,13f})
     Cyl("AswSpiceSignPost",new Vector3(516f+dx,3.6f,-424f),
       0.2f,7.2f,WoodD,t);
   Box("AswSpiceMenuBoard",new Vector3(486f,1.7f,-424f),
     new Vector3(0.25f,2.6f,4.4f),Navy,t);
   Sign(t,"كركديه وكمون 🌶️",new Vector3(485.8f,1.9f,-424f),90f,0.55f,4f);
   AddLamp(SpicePos+new Vector3(0f,6f,-10f),
     new Color(1f,.8f,.55f),15f,30f); }
  // ---- crocodile house ----
  void Crocodile(float x,float z,float rotY,float s){
   var t=staticRoot.transform;
   var go=new GameObject("Crocodile");
   go.transform.SetParent(t,false);
   go.transform.localPosition=new Vector3(x,0.55f,z);
   go.transform.localRotation=Quaternion.Euler(0f,rotY,0f);
   go.transform.localScale=Vector3.one*s;
   var c=go.transform;
   Sph("AswCrocBody",new Vector3(0f,0.35f,0f),
     new Vector3(1.5f,0.85f,4.6f),CrocG,c);
   for(int i=0;i<5;i++)
     Box("AswCrocScute",new Vector3(0f,0.82f,-1.6f+i*0.8f),
       new Vector3(0.7f,0.3f,0.55f),CrocD,c);
   var tail=Box("AswCrocTail",new Vector3(0f,0.3f,-3.4f),
     new Vector3(0.85f,0.5f,2.6f),CrocG,c);
   tail.transform.localRotation=Quaternion.Euler(0f,14f,0f);
   Box("AswCrocHead",new Vector3(0f,0.42f,2.9f),
     new Vector3(1.15f,0.55f,1.9f),CrocG,c);
   var jaw=Box("AswCrocJaw",new Vector3(0f,0.12f,3.15f),
     new Vector3(0.95f,0.28f,1.7f),CrocD,c);
   jaw.transform.localRotation=Quaternion.Euler(7f,0f,0f);
   for(int i=0;i<6;i++)
     foreach(float dx in new[]{-0.42f,0.42f})
       Box("AswCrocTooth",new Vector3(dx,0.28f,2.35f+i*0.3f),
         new Vector3(0.13f,0.3f,0.13f),White,c,true);
   foreach(float dx in new[]{-0.38f,0.38f}){
     Sph("AswCrocEyeBump",new Vector3(dx,0.78f,2.45f),
       Vector3.one*0.42f,CrocD,c);
     Sph("AswCrocEye",new Vector3(dx,0.95f,2.5f),
       Vector3.one*0.2f,Dark,c,true); }
   foreach(var (lx,lz) in new[]{(-0.85f,1.5f),(0.85f,1.5f),
       (-0.85f,-1.5f),(0.85f,-1.5f)})
     Sph("AswCrocLeg",new Vector3(lx,0.15f,lz),
       new Vector3(0.85f,0.45f,0.6f),CrocD,c);
   CrocCount++; }
  void BuildCrocHouse(){ var t=staticRoot.transform; var c=CrocPos;
   Box("CrocHouse",c+new Vector3(0f,3f,6f),
     new Vector3(30f,6f,16f),NubYellow,t,false,true);
   var dome=Sph("AswCrocDome",c+new Vector3(0f,6f,6f),
     new Vector3(17f,8f,17f),NubTurq,t);
   Box("AswCrocBand",c+new Vector3(0f,6.1f,-2.1f),
     new Vector3(30.4f,0.6f,0.3f),NubPink,t,true);
   for(int i=0;i<7;i++){
     var dia=Box("AswCrocDiamond",c+new Vector3(-12f+i*4f,4.9f,-2.16f),
       new Vector3(1.3f,1.3f,0.16f),i%2==0?NubBlue:White,t,true);
     dia.transform.localRotation=Quaternion.Euler(0f,0f,45f); }
   Box("AswCrocDoor",c+new Vector3(0f,2.1f,-2.12f),
     new Vector3(3.4f,4.2f,0.3f),WoodD,t);
   foreach(float dx in new[]{-9f,9f})
     Box("AswCrocWindow",c+new Vector3(dx,3.4f,-2.12f),
       new Vector3(3.4f,2.8f,0.3f),Glass,t);
   Box("AswCrocSignBoard",c+new Vector3(0f,8.6f,-4f),
     new Vector3(24f,2.2f,0.5f),CrocD,t);
   Sign(t,"بيت التماسيح 🐊",c+new Vector3(0f,8.6f,-4.38f),0f,1.15f,22f);
   Sign(t,"بيت التماسيح 🐊",c+new Vector3(0f,8.6f,-3.62f),180f,1.15f,22f);
   // pool with three crocs + fence + ticket booth
   Box("AswCrocPoolRim",c+new Vector3(0f,0.45f,-11f),
     new Vector3(30f,0.9f,11f),Granite,t,false,true);
   Box("AswCrocPool",c+new Vector3(0f,0.92f,-11f),
     new Vector3(28f,0.18f,9f),Turq,t,true);
   Crocodile(c.x-8f,c.z-11f,80f,1.15f);
   Crocodile(c.x+2f,c.z-13f,-70f,0.95f);
   Crocodile(c.x+9.5f,c.z-9.5f,160f,0.8f);
   for(float x=-14f;x<=14f;x+=3.5f)
     Cyl("AswCrocFencePost",c+new Vector3(x,1.1f,-17.2f),
       0.1f,2.2f,WoodD,t);
   Beam(t,c+new Vector3(-14f,2.05f,-17.2f),
     c+new Vector3(14f,2.05f,-17.2f),0.1f,Wood);
   Beam(t,c+new Vector3(-14f,1.3f,-17.2f),
     c+new Vector3(14f,1.3f,-17.2f),0.08f,Wood);
   Box("AswTicketBooth",c+new Vector3(-18f,1.9f,-14f),
     new Vector3(5f,3.8f,5f),NubPink,t,false,true);
   Box("AswTicketRoof",c+new Vector3(-18f,4.1f,-14f),
     new Vector3(6f,0.4f,6f),NubBlue,t);
   Box("AswTicketGlass",c+new Vector3(-18f,2.4f,-16.6f),
     new Vector3(3.6f,1.8f,0.25f),Glass,t);
   Palm(c+new Vector3(17f,0f,-8f),7.8f,0.7f);
   Palm(c+new Vector3(-17f,0f,2f),7.4f,-0.6f); }
  void BuildParking(){ var t=staticRoot.transform;
   // marked asphalt bays on the plaza aprons (ready cars inside
   // the lines on asphalt, never on the corniche sidewalk z=-433)
   Box("AswParkingApronW",new Vector3(398f,0.055f,-424f),
     new Vector3(56f,0.05f,8f),Asphalt,t);
   Box("AswParkingApronE",new Vector3(538f,0.055f,-424f),
     new Vector3(56f,0.05f,8f),Asphalt,t);
   for(int i=0;i<8;i++)
     Box("AswBayLineW",new Vector3(372.6f+i*7.3f,0.1f,-424f),
       new Vector3(0.25f,0.02f,7.6f),Cream,t);
   for(int i=0;i<8;i++)
     Box("AswBayLineE",new Vector3(512.6f+i*7.3f,0.1f,-424f),
       new Vector3(0.25f,0.02f,7.6f),Cream,t);
   Box("AswParkingSignBoard",new Vector3(538f,3.2f,-429f),
     new Vector3(12f,1.7f,0.3f),Gold,t,true);
   Sign(t,"موقف أسوان",new Vector3(538f,3.2f,-429.35f),0f,0.65f,11f);
   Cyl("AswParkingSignPost",new Vector3(538f,1.5f,-429f),0.18f,3f,Steel,t);
   string[] models={"CarSedan","Taxi","CarHatch","Microbus",
     "CarSUV","Taxi","CarSedan","CarHatch"};
   float[] xs={376.3f,390.9f,405.5f,420.1f,
     516.3f,530.9f,545.5f,560.1f};
   for(int i=0;i<models.Length;i++){
     var prefab=Resources.Load<GameObject>("Models/"+models[i]);
     if(!prefab) continue;
     var go=Object.Instantiate(prefab,carsRoot.transform);
     go.name="AswParkedCar_"+models[i];
     var pos=new Vector3(xs[i],0f,-424f);
     go.transform.localPosition=pos;
     go.transform.rotation=Quaternion.Euler(-90f,0f,0f);
     go.transform.localScale=Vector3.one*100f;
     foreach(var col in go.GetComponentsInChildren<Collider>()) Destroy(col);
     ParkedCarPositions.Add(pos); ParkedCars++; } }
  // ---- rideable felucca (primitive shell, see header) ----
  Transform FeluccaShell(Transform parent,string name,Color stripe){
   var go=new GameObject(name);
   go.transform.SetParent(parent,false);
   var s=go.transform;
   Sph("AswBoatHull",new Vector3(0f,0.55f,0f),
     new Vector3(2.4f,1.2f,8.2f),White,s);
   Box("AswBoatStripe",new Vector3(0f,0.85f,0f),
     new Vector3(2.45f,0.4f,7f),stripe,s,true);
   Box("AswBoatDeck",new Vector3(0f,1.05f,0f),
     new Vector3(2f,0.22f,6.8f),Wood,s);
   foreach(float dz in new[]{-2.2f,-0.6f,1f})
     Box("AswBoatBench",new Vector3(0f,1.35f,dz),
       new Vector3(1.9f,0.28f,0.8f),NubPink,s);
   Cyl("AswBoatMast",new Vector3(0f,5.6f,0.6f),0.18f,10.4f,WoodD,s);
   var yard=BeamRet(s,new Vector3(0f,10.4f,2.6f),
     new Vector3(0f,3.2f,-3.4f),0.14f,WoodD);
   var sailGo=new GameObject("AswSail");
   sailGo.transform.SetParent(s,false);
   sailGo.transform.localPosition=new Vector3(0f,6.4f,-0.6f);
   var sl=Box("AswBoatSail",Vector3.zero,
     new Vector3(0.1f,6.8f,4.2f),Cream,sailGo.transform);
   sl.transform.localRotation=Quaternion.Euler(-38f,0f,0f);
   var jib=Box("AswBoatJib",new Vector3(0f,4.6f,2.8f),
     new Vector3(0.1f,5.4f,2.4f),White,s);
   jib.transform.localRotation=Quaternion.Euler(24f,0f,0f);
   Box("AswBoatFlag",new Vector3(0f,10.9f,0.6f),
     new Vector3(0.08f,0.7f,1.5f),NubTurq,s,true);
   Sign(s,"فلوكة أسوان ⛵",new Vector3(1.28f,0.85f,0f),-90f,0.42f,3.4f);
   return s; }
  Transform BeamRet(Transform parent,Vector3 a,Vector3 b,float thick,Color c){
   Beam(parent,a,b,thick,c); return parent; }
  void BuildFelucca(){
   var go=new GameObject("AswanFelucca");
   go.transform.SetParent(root.transform,false);
   go.transform.localPosition=FeluccaStart;
   felucca=FeluccaShell(go.transform,"AswRideFelucca",NubBlue);
   felucca.localPosition=Vector3.zero;
   felucca=go.transform;
   sail=felucca.Find("AswRideFelucca/AswSail");
   // captain: ready model at the stern
   var cap=new GameObject("AswFeluccaCaptain");
   cap.transform.SetParent(felucca,false);
   cap.transform.localPosition=new Vector3(0f,0.55f,-2.9f);
   cap.transform.localRotation=Quaternion.Euler(0f,0f,0f);
   var cvis=new GameObject("Visual");
   cvis.transform.SetParent(cap.transform,false);
   cvis.transform.localPosition=new Vector3(0f,0.74f/0.81f,0f);
   OjolEgypt.AI.PedestrianVariants.TryModelPed(cvis,"PedGalabeya",0.81f,
     false,1.78f);
   StaticCombiner.Combine(felucca,"P274Felucca",
     tr=>tr.name=="SignText"||tr.name=="AswSail"
       ||tr.name=="AswFeluccaCaptain"); }
  // ---- Nile + granite boulders + far bank ----
  void BuildNile(){ var t=nileRoot.transform;
   Box("AswNile",new Vector3(468f,-0.06f,-566f),
     new Vector3(360f,0.12f,160f),Nile,t);
   Box("AswNileShallow",new Vector3(468f,0f,-500f),
     new Vector3(330f,0.1f,26f),Turq,t);
   Box("AswNileDeepBand",new Vector3(468f,0.01f,-612f),
     new Vector3(360f,0.1f,70f),NileDeep,t);
   for(int row=0;row<2;row++)
     for(int i=0;i<3;i++){
       var w=Box("AswWaveFoam",
         new Vector3(366f+i*95f+(row%2)*30f,0.09f,-492f-row*5f),
         new Vector3(38f,0.07f,0.8f),new Color(.78f,.93f,.92f),t);
       waves.Add(w.transform); }
   // Aswan granite boulders in the river + two ambient feluccas
   foreach(var (bx,bz,bs) in new[]{(386f,-528f,7f),(420f,-556f,9f),
       (512f,-540f,8f),(560f,-566f,10f),(468f,-584f,8f)}){
     Sph("AswGraniteBoulder",new Vector3(bx,0.4f,bz),
       new Vector3(bs,bs*0.55f,bs*0.8f),Granite,t);
     Sph("AswGraniteBoulderTop",new Vector3(bx+bs*0.3f,bs*0.42f,bz),
       new Vector3(bs*0.55f,bs*0.4f,bs*0.5f),GraniteD,t); }
   foreach(var (bx,bz,ry) in new[]{(392f,-562f,24f),(548f,-524f,-28f)}){
     var boat=FeluccaShell(t,"AswAmbientFelucca",NubPink);
     boat.localPosition=new Vector3(bx,0f,bz);
     boat.localRotation=Quaternion.Euler(0f,ry,0f);
     StaticCombiner.Combine(boat,"P274AmbientFelucca",
       tr=>tr.name=="SignText"); }
   Box("AswFarBank",new Vector3(468f,0.15f,-638f),
     new Vector3(360f,0.6f,26f),Grass,t);
   for(int i=0;i<9;i++){
     float x=340f+i*32f;
     Beam(t,new Vector3(x,0f,-632f),new Vector3(x+0.7f,7.5f,-632f),
       0.4f,WoodD);
     Sph("AswFarPalmTop",new Vector3(x+0.7f,8f,-632f),
       new Vector3(5.5f,1.6f,5.5f),PalmG,t); }
   // colourful far-bank Nubian houses on the west bank hill
   Color[] fb={NubBlue,NubPink,NubYellow,NubTurq,White};
   for(int i=0;i<7;i++){
     float x=376f+i*30f;
     Box("AswFarHouse",new Vector3(x,3.4f,-646f),
       new Vector3(15f,6.8f,11f),fb[i%5],t);
     Sph("AswFarDome",new Vector3(x,6.8f,-646f),
       new Vector3(9f,5f,9f),fb[(i+2)%5],t); }
   for(int i=0;i<5;i++){
     float x=326f+i*72f;
     Sph("AswDesertHill",new Vector3(x,2f,-672f),
       new Vector3(86f,34f+(i%3)*9f,44f),i%2==0?Hill:SandD,t); }
   flashGo=Sph("AswPhotoFlash",Vector3.zero,Vector3.one*0.9f,White,
     transform,true);
   flashGo.transform.position=PhotoPoint+Vector3.up*3.2f;
   flashGo.SetActive(false); }
  // ---- people: ready models only ----
  Person MakePerson(string model,Vector3 pos,float yaw,bool female,int kind){
   var go=new GameObject("AswPerson_"+model);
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
   peopleRoot=new GameObject("AswPeople");
   peopleRoot.transform.SetParent(transform,false);
   string[] models={"PedCasual","PedWoman","PedHijab","PedHoodie",
     "PedBusiness","PedHijabGirl","PedGalabeya","PedAbaya"};
   for(int i=0;i<4;i++)
     MakePerson(models[i%8],new Vector3(396f+i*44f,0.15f,-478f),
       i%2==0?90f:-90f,i%3==0,1);
   MakePerson("PedWoman",new Vector3(392f,0.15f,-426f),180f,true,2);
   MakePerson("PedGalabeya",new Vector3(404f,0.15f,-404f),180f,false,0);
   MakePerson("PedHijab",new Vector3(508f,0.15f,-422f),180f,true,1);
   MakePerson("PedWorker",new Vector3(524f,0.15f,-422f),180f,false,0);
   MakePerson("PedCasual",new Vector3(560f,0.15f,-424f),180f,false,0);
   MakePerson("PedWoman",new Vector3(574f,0.15f,-424f),200f,true,0);
   MakePerson("PedBusiness",new Vector3(462f,0.15f,-470f),0f,false,0);
   MakePerson("PedHijabGirl",new Vector3(474f,0.15f,-470f),0f,true,0);
   MakePerson("PedCasual",new Vector3(468f,0.15f,-482f),0f,false,0);
   MakePerson("PedGalabeya",new Vector3(378f,0.15f,-404f),90f,false,1); }
  void BuildTraffic(){
   string[] models={"Taxi","CarSedan","CarHatch","Microbus"};
   for(int i=0;i<4;i++){
     var prefab=Resources.Load<GameObject>("Models/"+models[i]);
     if(!prefab)continue;
     var holder=new GameObject("AswTrafficCar_"+models[i]);
     holder.transform.SetParent(root.transform,false);
     float lane=i%2==0?-445f:-439f;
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
   if(Busy){ Toast("استنى الفلوكة ترجع الأول ⛵"); return false; }
   if(player&&player.Riding){
     Toast("انزل من الموتوسيكل الأول (F) 🏍️"); return false; }
   return true; }
  void LockPlayer(bool on){
   if(!player)return;
   player.enabled=!on;
   if(player.cc)player.cc.enabled=!on;
   if(!on&&player.Rig)player.Rig.Snap(); }
  void Bell(){
   if(AudioManager.I)AudioManager.I.PlayAt(FeluccaPos,"offer_ping",0.85f,1.5f); }
  static float Smooth(float u){ u=Mathf.Clamp01(u);
   return u*u*(3f-2f*u); }
  public bool StartFelucca(){
   if(!ReadyOnFoot())return false;
   if(!EconomySystem.Spend(FeluccaFare)){
     Toast($"معكش {FeluccaFare} ج.م لأجرة الفلوكة 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   FeluccaState="boarding"; rideT=0f; FeluccaProgress=0f;
   camT=0f; camView=0;
   LockPlayer(true);
   if(player)player.transform.position=
     DockPos+new Vector3(0f,0.9f,-6f);
   pillT=0f; UpdatePill(0f);
   Toast($"أجرة فلوكة ⛵ -{FeluccaFare} ج.م — اركب يا كابتن");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  Vector3 SeatPos()=>felucca
    ?felucca.TransformPoint(new Vector3(0f,1.75f,-0.6f))
    :FeluccaStart+Vector3.up*1.75f;
  void StepFelucca(float dt){
   if(!FeluccaRiding)return;
   rideT+=dt; camT+=dt;
   if(camT>6f){ camT=0f; camView=(camView+1)%3; }
   switch(FeluccaState){
    case "boarding": {
     float u=Smooth(rideT/1.6f);
     if(player)player.transform.position=Vector3.Lerp(
       DockPos+new Vector3(0f,0.9f,-6f),SeatPos(),u);
     if(rideT>=2.2f){ FeluccaState="sailing"; rideT=0f; Bell();
       Toast("الفلوكة اتحركت في النيل ⛵ هوا أسوان يرد الروح"); }
     break; }
    case "sailing": {
     float total=30f; float u=Mathf.Clamp01(rideT/total);
     FeluccaProgress=u;
     Vector3[] pts={FeluccaStart,
       new Vector3(548f,0f,-540f),
       new Vector3(468f,0f,-578f),
       new Vector3(388f,0f,-540f),FeluccaStart};
     float seg=u*4f; int si=Mathf.Min(3,(int)seg);
     float su=Smooth(seg-si)*0.25f+(seg-si)*0.75f;
     Vector3 pos=Vector3.Lerp(pts[si],pts[si+1],su);
     pos.y=Mathf.Sin(timeAcc*1.4f)*0.16f;
     Vector3 dir=pts[si+1]-pts[si]; dir.y=0f;
     if(felucca){ felucca.position=pos;
       if(dir.sqrMagnitude>1f){
         float targetYaw=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
         float yaw=Mathf.LerpAngle(felucca.eulerAngles.y,targetYaw,
           Mathf.Min(1f,dt*1.6f));
         felucca.rotation=Quaternion.Euler(
           Mathf.Sin(timeAcc*1.1f)*2.4f,yaw,
           Mathf.Cos(timeAcc*0.9f)*3.2f); } }
     if(sail)sail.localRotation=Quaternion.Euler(0f,
       Mathf.Sin(timeAcc*0.7f)*7f,0f);
     if(player){ player.transform.position=SeatPos();
       player.transform.rotation=Quaternion.Euler(0f,
         felucca?felucca.eulerAngles.y:0f,0f); }
     if(u>=1f){ FeluccaState="alighting"; rideT=0f;
       if(felucca){ felucca.position=FeluccaStart;
         felucca.rotation=Quaternion.identity; }
       Toast("رجعنا المرسى ⛵ انزل على مهلك يا كابتن"); }
     break; }
    case "alighting": {
     float u=Smooth(rideT/1.6f);
     if(player)player.transform.position=Vector3.Lerp(SeatPos(),
       DockPos+new Vector3(0f,0.9f,-6f),u);
     if(rideT>=2.2f){
       FeluccaState="idle"; FeluccaProgress=0f;
       var d=SaveSystem.Data;
       d.aswFelucca++; EconomySystem.AddXp(24); SaveSystem.Save();
       if(player)player.transform.rotation=
         Quaternion.Euler(0f,0f,0f);
       LockPlayer(false);
       if(pill)pill.SetActive(false);
       Toast("رحلة الفلوكة خلصت ⛵ النيل في أسوان تحفة");
       if(AudioManager.I)AudioManager.I.Pickup();
       RefreshPanel(); }
     break; }
   } }
  public bool VisitCrocodiles(){
   if(Busy)return false;
   if(crocCooldown>0f){
     Toast("التماسيح بتاكل دلوقتي، استنى شوية 🐊"); return false; }
   if(!EconomySystem.Spend(CrocTicket)){
     Toast($"تذكرة بيت التماسيح بـ{CrocTicket} ج.م، فلوسك مش مكفية 🐊");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   crocCooldown=25f;
   var d=SaveSystem.Data;
   d.stamina=Mathf.Min(100f,d.stamina+20f);
   d.aswCroc++; EconomySystem.AddXp(14); SaveSystem.Save();
   Toast($"زورت بيت التماسيح 🐊 -{CrocTicket} ج.م • زياراتك {d.aswCroc}");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  public bool BuySpices(){
   if(Busy)return false;
   if(!EconomySystem.Spend(SpicePrice)){
     Toast($"البهارات بـ{SpicePrice} ج.م، فلوسك مش مكفية 🌶️");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   var d=SaveSystem.Data;
   d.stamina=Mathf.Min(100f,d.stamina+25f);
   d.aswSpice++; EconomySystem.AddXp(10); SaveSystem.Save();
   Toast($"اشتريت كركديه وكمون من سوق البهارات 🌶️ -{SpicePrice} ج.م • مراتك {d.aswSpice}");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  public bool TakeVillagePhoto(){
   Vector3 pp=player?player.transform.position:Vector3.zero;
   if(Vector3.Distance(pp,Centre)>170f){
     Toast("روح أسوان الأول عشان تصوّر في القرية النوبية 📸"); return false; }
   if(photoCooldown>0f){
     Toast("السياح بيظبطوا نفسهم للصورة اللي جاية 📸"); return false; }
   photoCooldown=20f; flashT=0.35f;
   if(flashGo)flashGo.SetActive(true);
   var d=SaveSystem.Data;
   EconomySystem.Earn(PhotoPay,"aswan nubian photo");
   EconomySystem.AddXp(15);
   d.aswPhotos++; d.aswEarned+=PhotoPay; SaveSystem.Save();
   Toast($"صوّرت السياح في القرية النوبية 📸 +{PhotoPay} ج.م • صورك {d.aswPhotos}");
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
   if(crocCooldown>0f)crocCooldown-=dt;
   if(flashT>0f){ flashT-=dt;
     if(flashT<=0f&&flashGo)flashGo.SetActive(false); }
   float hour=SaveSystem.Data!=null?SaveSystem.Data.dayTime:12f;
   float night=(hour>17.8f||hour<5.6f)?1f:0.3f;
   foreach(var li in lamps) if(li)li.intensity=18f*night;
   StepFelucca(dt);
   UpdatePill(dt);
   if(!visible)return;
   for(int i=0;i<waves.Count;i++){
     var w=waves[i]; if(!w)continue;
     float ph=timeAcc*0.85f+i*0.9f;
     w.localPosition=new Vector3(w.localPosition.x,0.09f,
       -(i/3)*5f-492f+Mathf.Sin(ph)*1.6f); }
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
   Vector3 bp=FeluccaPos;
   Vector3 eye,look;
   float heading=felucca?felucca.eulerAngles.y:0f;
   Vector3 fwd=Quaternion.Euler(0f,heading,0f)*Vector3.forward;
   Vector3 right=Quaternion.Euler(0f,heading,0f)*Vector3.right;
   switch(camView%3){
    case 1: eye=bp+fwd*20f+Vector3.up*5f+right*7f;
      look=bp+Vector3.up*3f; break;
    case 2: { float a=timeAcc*0.18f;
      eye=bp+new Vector3(Mathf.Sin(a)*30f,12f,Mathf.Cos(a)*30f);
      look=bp+Vector3.up*3f; break; }
    default: eye=bp+right*19f+Vector3.up*6f-fwd*6f;
      look=bp+Vector3.up*3f; break; }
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
   pillTitle.text=ArabicShaper.Shape("⛵ فلوكة أسوان");
   pillBody.text=ArabicShaper.Shape(
     (FeluccaState=="boarding"?"اركب الفلوكة، المرسى مفتوح"
       :FeluccaState=="alighting"?"رجعنا المرسى، انزل على مهلك"
       :"في النيل بين صخور الجرانيت")
     +$"\nخلصت {(int)(FeluccaProgress*100f)}٪ من الرحلة"); }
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
   img.color=new Color(.03f,.22f,.38f,.97f);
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
   pill=new GameObject("HudPill_Asw274");
   pill.transform.SetParent(rootC,false);
   var prt=pill.AddComponent<RectTransform>();
   prt.anchorMin=prt.anchorMax=new Vector2(0f,0.5f);
   prt.pivot=new Vector2(0f,0.5f);
   prt.anchoredPosition=new Vector2(14f,40f);
   prt.sizeDelta=new Vector2(252f,118f);
   var pimg=pill.AddComponent<Image>();
   pimg.sprite=Bootstrap.RoundedSprite; pimg.type=Image.Type.Sliced;
   pimg.color=new Color(.04f,.30f,.48f,.90f); pimg.raycastTarget=false;
   Bootstrap.PanelOutline(pill);
   pillTitle=Bootstrap.Txt(pill.transform,"",20,new Vector2(.5f,1f),
     new Vector2(0f,-24f),new Color(.75f,.92f,1f));
   pillTitle.name="AswPillTitle274";
   pillTitle.rectTransform.sizeDelta=new Vector2(240f,32f);
   pillTitle.raycastTarget=false;
   pillBody=Bootstrap.Txt(pill.transform,"",18,new Vector2(.5f,1f),
     new Vector2(0f,-72f),Color.white);
   pillBody.name="AswPillBody274";
   pillBody.rectTransform.sizeDelta=new Vector2(240f,58f);
   pillBody.lineSpacing=1.15f; pillBody.raycastTarget=false;
   pill.SetActive(false);
   panel=MakePanel(rootC,"AswPanel274");
   Bootstrap.ArtBanner(panel.transform,"achievements-banner",
     new Vector2(.5f,.5f),new Vector2(0f,282f),new Vector2(744f,88f),
     .95f,.45f);
   var logo=new GameObject("AswLogo274");
   logo.transform.SetParent(panel.transform,false);
   var lrt=logo.AddComponent<RectTransform>();
   lrt.anchorMin=lrt.anchorMax=new Vector2(.5f,.5f);
   lrt.anchoredPosition=new Vector2(332f,282f);
   lrt.sizeDelta=new Vector2(64f,64f);
   var limg=logo.AddComponent<Image>();
   limg.sprite=Bootstrap.Art("wasselha-logo"); limg.raycastTarget=false;
   titleText=Bootstrap.Txt(panel.transform,"أسوان ⛵",34,
     new Vector2(.5f,.5f),new Vector2(-34f,282f),Bootstrap.BrandCream);
   titleText.name="AswTitle274";
   titleText.font=Bootstrap.DisplayFont;
   titleText.rectTransform.sizeDelta=new Vector2(600f,52f);
   titleText.raycastTarget=false;
   statsText=Bootstrap.Txt(panel.transform,"",20,new Vector2(.5f,.5f),
     new Vector2(0f,168f),Bootstrap.BrandCream);
   statsText.name="AswStats274";
   statsText.rectTransform.sizeDelta=new Vector2(736f,128f);
   statsText.lineSpacing=1.15f; statsText.raycastTarget=false;
   var feluccaBtn=MkBtn(panel.transform,$"اركب الفلوكة ⛵ {FeluccaFare} ج.م",
     new Vector2(188f,58f),new Vector2(356f,62f),NubBlue,
     ()=>{ Close(); StartFelucca(); },"AswFeluccaBtn274");
   feluccaBtnText=feluccaBtn.GetComponentInChildren<Text>();
   var crocBtn=MkBtn(panel.transform,$"بيت التماسيح 🐊 {CrocTicket} ج.م",
     new Vector2(-188f,58f),new Vector2(356f,62f),Green,
     ()=>VisitCrocodiles(),"AswCrocBtn274");
   crocBtnText=crocBtn.GetComponentInChildren<Text>();
   MkBtn(panel.transform,$"بهارات من السوق 🌶️ {SpicePrice} ج.م",
     new Vector2(188f,-22f),new Vector2(356f,62f),Paprika,
     ()=>BuySpices(),"AswSpiceBtn274");
   MkBtn(panel.transform,$"صوّر في القرية 📸 +{PhotoPay} ج.م",
     new Vector2(-188f,-22f),new Vector2(356f,62f),Purple,
     ()=>{ Close(); TakeVillagePhoto(); },"AswPhotoBtn274");
   MkBtn(panel.transform,"طلبات السياح ⛵ من الموبايل",
     new Vector2(188f,-102f),new Vector2(356f,62f),Sky,
     ()=>{ Close();
       Toast("طلبات سياح أسوان في لوحة الطلبات ⛵ استلم من القرية والسوق ووصّل الفنادق"); },
     "AswJobsBtn274");
   MkBtn(panel.transform,"روح لأسوان 🗺️",
     new Vector2(-188f,-102f),new Vector2(356f,62f),
     Bootstrap.BrandNavySoft,()=>{ Close();
       Toast("أسوان آخر الطريق الصحراوي جنوب شرق ⛵ قرية نوبية وبهارات وفلوكة"); },
     "AswGoBtn274");
   MkBtn(panel.transform,"اقفل ✕",new Vector2(0f,-196f),
     new Vector2(230f,54f),new Color(.62f,.16f,.16f),Close,
     "AswClose274");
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
   if(titleText)titleText.text=ArabicShaper.Shape("أسوان ⛵");
   if(statsText)statsText.text=ArabicShaper.Shape(
     $"قرية نوبية ملونة وسوق بهارات وبيت تماسيح على النيل ⛵\n"
     +$"رحلات فلوكة {d.aswFelucca} • زيارات تماسيح {d.aswCroc} • بهارات {d.aswSpice}\n"
     +$"صور قرية {d.aswPhotos} • طلبات سياح {d.aswJobs} • كسبت {d.aswEarned} ج.م\n"
     +(FeluccaRiding?"الفلوكة في النيل دلوقتي"
       :"اختار: فلوكة، تماسيح، بهارات أو تصوير في القرية"));
   if(feluccaBtnText)feluccaBtnText.text=ArabicShaper.Shape(FeluccaRiding
     ?$"الفلوكة ماشية ⛵ {(int)(FeluccaProgress*100f)}٪"
     :$"اركب الفلوكة ⛵ {FeluccaFare} ج.م");
   if(crocBtnText)crocBtnText.text=ArabicShaper.Shape(
     $"بيت التماسيح 🐊 {CrocTicket} ج.م");
   foreach(var b in panel.GetComponentsInChildren<Button>(true)){
     var lbl=b.GetComponentInChildren<Text>(); if(!lbl)continue;
     if(b.name=="AswSpiceBtn274")lbl.text=
       ArabicShaper.Shape($"بهارات من السوق 🌶️ {SpicePrice} ج.م");
     else if(b.name=="AswPhotoBtn274")lbl.text=
       ArabicShaper.Shape($"صوّر في القرية 📸 +{PhotoPay} ج.م");
     else if(b.name=="AswJobsBtn274")lbl.text=
       ArabicShaper.Shape("طلبات السياح ⛵ من الموبايل");
     else if(b.name=="AswGoBtn274")lbl.text=
       ArabicShaper.Shape("روح لأسوان 🗺️");
     else if(b.name=="AswClose274")lbl.text=
       ArabicShaper.Shape("اقفل ✕"); } }
  void Toast(string m){ if(UI.Toast.I)UI.Toast.I.Show(m); }
 }
}
