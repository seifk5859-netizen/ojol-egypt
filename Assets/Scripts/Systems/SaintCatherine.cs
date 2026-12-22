using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player;
using OjolEgypt.City; using OjolEgypt.UI;
namespace OjolEgypt.Systems {
 // p278 HUGE LEAP 84: SAINT CATHERINE «سانت كاترين» expansion.
 // A respectful mountain town west of the city (centre -468,156):
 // the historic monastery fortress (church bell tower + mosque
 // minaret inside its walls, burning-bush garden, library sign —
 // visited from outside, no sacred-interior gameplay), Mount
 // Sinai with the camel path switchbacks + Steps of Repentance
 // to a summit chapel/mosque and sunrise viewpoint, camel ride
 // up the mountain path, Bedouin night camp under real stars,
 // guesthouses/cafes/souvenirs, tourist jobs (JobType.
 // SaintCatherine), marked asphalt parking bays (never sidewalk
 // parking). People/cars are ready models; camel/mountain are
 // primitive shells (no licensed models in Assets). Roots sleep
 // when far; static decor combined into merged meshes (LOD).
 [DefaultExecutionOrder(954)]
 public class SaintCatherine : MonoBehaviour {
  public static SaintCatherine I;
  public PlayerController player;
  public static readonly Vector3 Centre=new Vector3(-468f,0f,156f);
  public static readonly Vector3 Gate=new Vector3(-468f,0f,132f);
  public static readonly Vector3 MonasteryPos=new Vector3(-522f,0f,96f);
  public static readonly Vector3 TrailStart=new Vector3(-512f,0f,178f);
  public static readonly Vector3 SummitPos=new Vector3(-592f,88f,252f);
  public static readonly Vector3 CampPos=new Vector3(-430f,0f,228f);
  public static readonly Vector3 TeaPos=new Vector3(-452f,0f,176f);
  public static readonly Vector3 PhotoPoint=new Vector3(-498f,0f,150f);
  public const int ClimbFare=60, CamelFare=90,
    CampTicket=50, TeaPrice=20, PhotoPay=80;
  public bool PanelOpen=>panel&&panel.activeSelf;
  public string ClimbState{get;private set;}="idle";
  public bool Climbing=>ClimbState!="idle";
  public float ClimbProgress{get;private set;}
  public string CamelState{get;private set;}="idle";
  public bool CamelRiding=>CamelState!="idle";
  public float CamelProgress{get;private set;}
  public string CampState{get;private set;}="idle";
  public bool Camping=>CampState!="idle";
  public float CampProgress{get;private set;}
  public bool Busy=>Climbing||CamelRiding||Camping;
  public int Pieces{get;private set;}
  public int ParkedCars{get;private set;}
  public int TentCount{get;private set;}
  public int StarCount{get;private set;}
  public int CamelCount{get;private set;}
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
  readonly List<Transform> camelLegs=new List<Transform>();
  GameObject root,staticRoot,peopleRoot,carsRoot,starsRoot;
  GameObject panel,pill,flashGo,rideCamel,sunDisc,fireFlame;
  Light summitLight,campLight;
  Text statsText,titleText,pillTitle,pillBody,climbBtnText,camelBtnText,campBtnText;
  float visT,panelT,pillT,photoCooldown,teaCooldown,flashT,timeAcc;
  float rideT,camT; int camView; bool visible;
  static readonly Color Navy=new Color(.07f,.13f,.28f),
   Orange=new Color(.96f,.45f,.08f), Cream=new Color(.96f,.92f,.82f),
   White=new Color(.97f,.95f,.90f), Gold=new Color(.88f,.66f,.20f),
   Glow=new Color(1f,.78f,.38f), Wood=new Color(.45f,.32f,.20f),
   WoodD=new Color(.33f,.22f,.14f), WoodL=new Color(.62f,.46f,.30f),
   Steel=new Color(.55f,.58f,.62f), Dark=new Color(.13f,.13f,.16f),
   Sky=new Color(.35f,.65f,.95f), Teal=new Color(.05f,.45f,.46f),
   Sand=new Color(.84f,.70f,.48f), SandL=new Color(.90f,.78f,.56f),
   Rock=new Color(.47f,.32f,.24f), RockD=new Color(.36f,.24f,.19f),
   RockL=new Color(.60f,.42f,.30f), Granite=new Color(.52f,.40f,.34f),
   Stone=new Color(.66f,.54f,.41f), StoneD=new Color(.52f,.41f,.30f),
   Asphalt=new Color(.23f,.23f,.25f), PalmG=new Color(.18f,.50f,.22f),
   PalmD=new Color(.12f,.38f,.17f), Glass=new Color(.35f,.62f,.78f),
   Terra=new Color(.72f,.34f,.20f), Red=new Color(.72f,.22f,.18f),
   CamelC=new Color(.76f,.58f,.36f), CamelD=new Color(.62f,.45f,.28f),
   Blanket=new Color(.78f,.24f,.28f), TentC=new Color(.16f,.14f,.18f),
   StarC=new Color(.95f,.97f,1f), Sunrise=new Color(1f,.42f,.10f);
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
   var g=Box("CathBeam",mid,new Vector3(thick,thick,len),c,parent,glow);
   if(len>0.01f)g.transform.localRotation=
     Quaternion.LookRotation(dir.normalized); }
  void Sign(Transform parent,string text,Vector3 p,float rotY,
      float h,float w)=>CityGenerator.SignText(parent,text,p,rotY,h,w);
  void Point(Vector3 at,string prompt,System.Action use){
   var go=new GameObject("CathInteract");
   go.transform.SetParent(transform,false); go.transform.position=at;
   var ip=go.AddComponent<InteractPoint>();
   ip.prompt=prompt; ip.onUse=use; ip.player=player;
   ip.needsOnFoot=true; }
  void Awake(){ I=this; }
  // camel path switchbacks: town -> Elijah basin rest -> summit
  static readonly Vector3[] Trail={
   new Vector3(-512f,1f,178f),new Vector3(-536f,9f,194f),
   new Vector3(-516f,19f,212f),new Vector3(-542f,31f,226f),
   new Vector3(-524f,44f,240f),new Vector3(-552f,57f,248f),
   new Vector3(-568f,70f,258f),new Vector3(-580f,80f,248f),
   new Vector3(-592f,88f,252f)};
  void Start(){ var rngState=Random.state;
   SaveSystem.EnsureLoaded();
   root=new GameObject("SaintCatherineRoot");
   root.transform.SetParent(transform,false);
   staticRoot=new GameObject("CathStatic");
   staticRoot.transform.SetParent(root.transform,false);
   starsRoot=new GameObject("CathStars");
   starsRoot.transform.SetParent(root.transform,false);
   carsRoot=new GameObject("CathParkedCars");
   carsRoot.transform.SetParent(root.transform,false);
   BuildHighway(); BuildGrounds(); BuildStreet(); BuildMonastery();
   BuildMountain(); BuildTrail(); BuildTown(); BuildCamp();
   BuildStars(); BuildParking(); BuildPeople(); BuildTraffic();
   BuildCamels(); BuildUI();
   StaticCombiner.Combine(staticRoot.transform,"P278CathStatic",
     tr=>tr.name=="SignText"||tr.name=="CathLamp");
   StaticCombiner.Combine(carsRoot.transform,"P278CathCars",tr=>false);
   Point(Gate+new Vector3(0f,0f,6f),"سانت كاترين ⛰️",Open);
   Point(TrailStart,$"اطلع جبل موسى للشروق ({ClimbFare} ج.م) 🌄",
     ()=>StartClimb());
   Point(TrailStart+new Vector3(6f,0f,4f),
     $"اركب الجمل طالع الجبل ({CamelFare} ج.م) 🐪",()=>StartCamel());
   Point(CampPos,$"ليلة نجوم في الكامب البدوي ({CampTicket} ج.م) ✨",
     ()=>StartCamp());
   Point(TeaPos+new Vector3(0f,0f,5f),
     $"اشرب شاي بدوي ({TeaPrice} ج.م) 🍵",()=>BuyTea());
   Point(PhotoPoint,$"صوّر السياح عند الدير (+{PhotoPay} ج.م) 📸",
     ()=>TakePhoto());
   SetVisible(false);
   Random.state=rngState; }
  public void SetVisible(bool on){ visible=on;
   if(root)root.SetActive(on);
   if(peopleRoot)peopleRoot.SetActive(on); }
  void BuildHighway(){ var t=staticRoot.transform;
   Box("CathDesertWest",new Vector3(-384f,-0.3f,84f),
     new Vector3(196f,0.55f,46f),Sand,t);
   Box("CathDesertNorth",new Vector3(-468f,-0.3f,122f),
     new Vector3(46f,0.55f,86f),Sand,t);
   Box("CathHighwayWest",new Vector3(-384f,0.06f,84f),
     new Vector3(190f,0.05f,14f),Asphalt,t);
   for(float x=-468f;x<-300f;x+=8f)
     Box("CathRoadDash",new Vector3(x,0.11f,84f),
       new Vector3(3.4f,0.02f,0.3f),Cream,t);
   foreach(float dz in new[]{-6.5f,6.5f})
     Box("CathRoadEdge",new Vector3(-384f,0.1f,84f+dz),
       new Vector3(190f,0.02f,0.3f),Gold,t);
   Box("CathHighwayNorth",new Vector3(-468f,0.06f,122f),
     new Vector3(14f,0.05f,86f),Asphalt,t);
   for(float z=92f;z<160f;z+=8f)
     Box("CathRoadDash",new Vector3(-468f,0.11f,z),
       new Vector3(0.3f,0.02f,3.4f),Cream,t);
   foreach(float dx in new[]{-6.5f,6.5f})
     Box("CathRoadEdge",new Vector3(-468f+dx,0.1f,122f),
       new Vector3(0.3f,0.02f,86f),Gold,t);
   foreach(var (sx,sz,ry) in new[]{(-318f,93f,0f),(-436f,75f,180f)}){
     Box("CathDirBoard",new Vector3(sx,3.4f,sz),
       new Vector3(13f,1.9f,0.3f),RockD,t,true);
     Sign(t,"سانت كاترين ⛰️",new Vector3(sx,3.4f,sz+(ry==0f?-0.22f:0.22f)),
       ry,0.72f,12.2f);
     Cyl("CathDirPost",new Vector3(sx,1.5f,sz),0.2f,3f,Steel,t); }
   for(int i=0;i<7;i++){ float x=-308f-i*26f;
     Cyl("CathRoadLamp",new Vector3(x,3.6f,92.5f),0.2f,7.2f,Steel,t,true);
     Sph("CathLampGlobe",new Vector3(x,7.4f,92.5f),
       Vector3.one*0.55f,Glow,t,true); }
   for(int i=0;i<10;i++){
     float x=-306f-i*18f, z=i%2==0?66f:102f;
     Sph("CathDesertRock",new Vector3(x,0.7f,z),
       new Vector3(4f+(i%3)*1.6f,2.2f,3f),i%2==0?Rock:Granite,t); } }
  void BuildGrounds(){ var t=staticRoot.transform;
   Box("CathGround",new Vector3(-478f,-0.3f,156f),
     new Vector3(264f,0.55f,300f),SandL,t);
   Box("CathPlaza",new Vector3(-468f,0.04f,124f),
     new Vector3(36f,0.08f,26f),Cream,t);
   Color[] bands={Rock,Gold,Teal,Terra,Stone};
   for(int i=0;i<5;i++)
     Box("CathPlazaBand",new Vector3(-468f,0.09f,114f+i*5f),
       new Vector3(36f,0.02f,0.9f),bands[i],t);
   foreach(float dx in new[]{-9f,9f}){
     Box("CathGatePost",new Vector3(-468f+dx,4.5f,132f),
       new Vector3(2.6f,9f,2.6f),Stone,t,false,true);
     Box("CathGateCap",new Vector3(-468f+dx,9.3f,132f),
       new Vector3(3.2f,0.6f,3.2f),RockD,t);
     Sph("CathGateLamp",new Vector3(-468f+dx,10f,132f),
       Vector3.one*0.8f,Glow,t,true); }
   Box("CathGateBoard",new Vector3(-468f,10.8f,132f),
     new Vector3(21f,2.8f,0.7f),RockD,t);
   Box("CathGateTrim",new Vector3(-468f,12.35f,132f),
     new Vector3(21.6f,0.3f,0.9f),Gold,t,true);
   Sign(t,"سانت كاترين ⛰️",new Vector3(-468f,10.8f,131.58f),0f,1.55f,19f);
   Sign(t,"سانت كاترين ⛰️",new Vector3(-468f,10.8f,132.42f),180f,1.55f,19f); }
  void BuildStreet(){ var t=staticRoot.transform;
   Box("CathMainRoad",new Vector3(-468f,0.06f,160f),
     new Vector3(190f,0.05f,12f),Asphalt,t);
   for(float x=-556f;x<-380f;x+=8f)
     Box("CathRoadDash",new Vector3(x,0.11f,160f),
       new Vector3(3.4f,0.02f,0.3f),Cream,t);
   foreach(float dz in new[]{-5.5f,5.5f})
     Box("CathRoadEdge",new Vector3(-468f,0.1f,160f+dz),
       new Vector3(190f,0.02f,0.3f),Gold,t);
   // stone sidewalks (people only — cars never park here)
   foreach(float dz in new[]{-8.5f,8.5f})
     Box("CathSidewalk",new Vector3(-468f,0.12f,160f+dz),
       new Vector3(190f,0.16f,4.6f),Stone,t);
   for(int i=0;i<8;i++){ float x=-540f+i*22f;
     Cyl("CathStreetLamp",new Vector3(x,3.4f,151f),0.18f,6.8f,Steel,t,true);
     Sph("CathLampGlobe",new Vector3(x,7f,151f),
       Vector3.one*0.5f,Glow,t,true); } }
  // ---- monastery fortress: visited respectfully from outside ----
  void BuildMonastery(){ var t=staticRoot.transform;
   var c=MonasteryPos; // walls 56 x 48, height 14
   Box("CathMonastery",c+new Vector3(0f,-0.2f,0f),
     new Vector3(60f,0.4f,52f),StoneD,t);
   foreach(var (p,s) in new[]{
       (new Vector3(0f,7f,-24f),new Vector3(56f,14f,2.6f)),
       (new Vector3(0f,7f,24f),new Vector3(56f,14f,2.6f)),
       (new Vector3(-28f,7f,0f),new Vector3(2.6f,14f,48f)),
       (new Vector3(28f,7f,0f),new Vector3(2.6f,14f,48f))})
     Box("CathMonasteryWall",c+p,s,Stone,t,false,true);
   // crenellations + corner towers
   for(float x=-26f;x<=26f;x+=4f) foreach(float dz in new[]{-24f,24f})
     Box("CathCrenel",c+new Vector3(x,14.6f,dz),
       new Vector3(2f,1.2f,2.8f),StoneD,t);
   foreach(float dx in new[]{-28f,28f}) foreach(float dz in new[]{-24f,24f}){
     Cyl("CathMonasteryTower",c+new Vector3(dx,8.5f,dz),6.4f,17f,StoneD,t);
     Cyl("CathTowerCap",c+new Vector3(dx,17.6f,dz),7.2f,1.2f,RockD,t); }
   // entrance gate (east wall) + respectful sign
   Box("CathMonasteryGate",c+new Vector3(29.4f,3.4f,0f),
     new Vector3(1.2f,6.8f,6f),WoodD,t);
   Box("CathMonasterySignBoard",c+new Vector3(29.6f,8.6f,0f),
     new Vector3(0.4f,2.2f,17f),RockD,t,true);
   Sign(t,"دير سانت كاترين",c+new Vector3(29.9f,8.6f,0f),-90f,1.45f,16f);
   Sign(t,"دير سانت كاترين",c+new Vector3(29.3f,8.6f,0f),90f,1.45f,16f);
   // church with bell tower inside the walls
   var ch=c+new Vector3(-8f,0f,-6f);
   Box("CathChurch",ch+new Vector3(0f,5f,0f),
     new Vector3(24f,10f,14f),Cream,t,false,true);
   var roof=Box("CathChurchRoof",ch+new Vector3(0f,11.2f,0f),
     new Vector3(25f,2.6f,9f),Terra,t);
   roof.transform.localRotation=Quaternion.Euler(0f,0f,0f);
   Cyl("CathChurchDome",ch+new Vector3(-4f,13.4f,0f),7f,3.4f,Teal,t);
   Sph("CathChurchDomeTop",ch+new Vector3(-4f,15.4f,0f),
     new Vector3(6.4f,3.6f,6.4f),Teal,t);
   Box("CathBellTower",ch+new Vector3(13f,12f,0f),
     new Vector3(5f,24f,5f),Stone,t,false,true);
   Box("CathBellArch",ch+new Vector3(13f,21f,2.6f),
     new Vector3(2.6f,4f,0.3f),Dark,t);
   Sph("CathBell",ch+new Vector3(13f,20.6f,2.4f),
     Vector3.one*1.5f,Gold,t,true);
   Cyl("CathBellSpire",ch+new Vector3(13f,26.4f,0f),3.4f,4.6f,Teal,t);
   for(int i=0;i<4;i++)
     Box("CathChurchWindow",ch+new Vector3(-8f+i*5.4f,6f,7.1f),
       new Vector3(2.2f,4.6f,0.25f),Glow,t,true);
   // mosque + minaret inside the walls (historic, side by side)
   var mq=c+new Vector3(12f,0f,12f);
   Box("CathMosque",mq+new Vector3(0f,4f,0f),
     new Vector3(14f,8f,11f),White,t,false,true);
   Sph("CathMosqueDome",mq+new Vector3(0f,9.4f,0f),
     new Vector3(8.6f,5f,8.6f),Teal,t);
   Cyl("CathMinaret",mq+new Vector3(8.6f,11f,-4f),2.6f,22f,Stone,t);
   Cyl("CathMinaretBalcony",mq+new Vector3(8.6f,18.6f,-4f),4f,0.8f,StoneD,t);
   Cyl("CathMinaretSpire",mq+new Vector3(8.6f,24f,-4f),2.2f,4.4f,Teal,t);
   Sph("CathMinaretCrescent",mq+new Vector3(8.6f,26.8f,-4f),
     Vector3.one*0.9f,Gold,t,true);
   // burning-bush garden + library/museum signs (outside visit)
   var gd=c+new Vector3(-16f,0f,14f);
   Box("CathGarden",gd+new Vector3(0f,0.25f,0f),
     new Vector3(16f,0.5f,12f),PalmD,t);
   Cyl("CathBushTrunk",gd+new Vector3(0f,1.6f,0f),0.7f,3.2f,WoodD,t);
   Sph("CathBurningBush",gd+new Vector3(0f,4.4f,0f),
     new Vector3(5.4f,4f,5.4f),PalmG,t);
   Sph("CathBushGlow",gd+new Vector3(1.4f,5f,1f),
     Vector3.one*1.6f,Glow,t,true);
   Sign(t,"شجرة العليقة",gd+new Vector3(0f,2.2f,6.4f),180f,0.8f,9f);
   Box("CathLibrary",c+new Vector3(14f,3.6f,-14f),
     new Vector3(16f,7.2f,9f),Stone,t,false,true);
   Sign(t,"مكتبة ومتحف الدير",c+new Vector3(14f,5.6f,-9.3f),180f,0.85f,14f);
   // garden cypress trees around the walls
   for(int i=0;i<8;i++){
     float x=-556f+i*10f;
     Cyl("CathCypressTrunk",new Vector3(x,1f,64f),0.35f,2f,WoodD,t);
     Sph("CathCypress",new Vector3(x,5.6f,64f),
       new Vector3(2f,8.4f,2f),PalmD,t); }
   AddLamp(c+new Vector3(34f,7f,0f),new Color(1f,.85f,.6f),16f,36f); }
  // ---- Mount Sinai + neighbouring granite peaks ----
  void Peak(Vector3 c,float w,float h,Color col,int seed){
   var t=staticRoot.transform;
   // angular granite: stacked rotated rock slabs, not smooth blobs
   for(int i=0;i<7;i++){
     float u=i/6f;
     var slab=Box("CathPeak",c+new Vector3(
       Mathf.Sin(seed+i*2.1f)*w*0.10f,h*(0.10f+u*0.78f),
       Mathf.Cos(seed+i*1.7f)*w*0.09f),
       new Vector3(w*(1f-u*0.74f),h*0.24f,w*0.84f*(1f-u*0.72f)),
       i%3==0?Granite:i%3==1?col:RockL,t);
     slab.transform.localRotation=Quaternion.Euler(
       Mathf.Sin(seed+i)*4f,seed*13f+i*17f,Mathf.Cos(seed+i)*4f); }
   var top=Box("CathPeakTop",c+new Vector3(0f,h,0f),
     new Vector3(w*0.26f,h*0.26f,w*0.22f),RockL,t);
   top.transform.localRotation=Quaternion.Euler(9f,seed*21f,7f);
   // ridge spurs running down the flanks
   for(int i=0;i<4;i++){
     float a=seed+i*1.65f;
     Beam(t,c+new Vector3(Mathf.Cos(a)*w*0.08f,h*0.82f,
       Mathf.Sin(a)*w*0.08f),
       c+new Vector3(Mathf.Cos(a)*w*0.52f,h*0.06f,
       Mathf.Sin(a)*w*0.52f),w*0.075f,i%2==0?RockD:Granite); } }
  void BuildMountain(){ var t=staticRoot.transform;
   Box("CathMountain",new Vector3(-592f,-1f,252f),
     new Vector3(10f,2f,10f),RockD,t); // named anchor under summit
   Peak(new Vector3(-592f,0f,252f),118f,86f,Rock,3);
   Peak(new Vector3(-652f,0f,138f),132f,72f,RockD,7);   // Mt Catherine side
   Peak(new Vector3(-618f,0f,342f),140f,64f,Granite,11);
   Peak(new Vector3(-408f,0f,322f),104f,46f,Rock,5);
   Peak(new Vector3(-356f,0f,268f),88f,38f,Granite,9);
   Peak(new Vector3(-648f,0f,28f),126f,58f,RockD,13);
   // boulders scattered on the wadi floor
   var rng=new System.Random(278);
   for(int i=0;i<36;i++){
     float x=-620f+(float)rng.NextDouble()*260f;
     float z=20f+(float)rng.NextDouble()*280f;
     if(Mathf.Abs(z-160f)<16f||Mathf.Abs(z-84f)<14f)continue;
     if(x>-560f&&x<-484f&&z>64f&&z<128f)continue; // monastery clear
     float w=2.4f+(float)rng.NextDouble()*5f;
     Sph("CathBoulder",new Vector3(x,w*0.22f,z),
       new Vector3(w,w*0.62f,w*0.8f),i%3==0?Granite:Rock,t); }
   // summit: small chapel + mosque + sunrise deck (respectful)
   var s=SummitPos;
   Cyl("CathSummit",s+new Vector3(0f,-1.2f,0f),30f,2.4f,StoneD,t);
   Box("CathSummitChapel",s+new Vector3(-6f,2.6f,-4f),
     new Vector3(9f,5.2f,7f),Cream,t,false,true);
   Sph("CathSummitDome",s+new Vector3(-6f,6.2f,-4f),
     new Vector3(5.4f,3.4f,5.4f),Teal,t);
   Box("CathSummitMosque",s+new Vector3(6.5f,2.2f,3f),
     new Vector3(7.6f,4.4f,6f),White,t,false,true);
   Sph("CathSummitMosqueDome",s+new Vector3(6.5f,5.2f,3f),
     new Vector3(4.6f,3f,4.6f),Teal,t);
   Box("CathSunriseDeck",s+new Vector3(2f,0.35f,10f),
     new Vector3(16f,0.7f,7f),WoodL,t);
   for(int i=0;i<6;i++)
     Cyl("CathDeckPost",s+new Vector3(-5f+i*3f,1.6f,13.4f),
       0.16f,2.4f,WoodD,t);
   Beam(t,s+new Vector3(-5.4f,2.7f,13.4f),s+new Vector3(9.4f,2.7f,13.4f),
     0.14f,WoodD);
   Sign(t,"قمة جبل موسى 🌄",s+new Vector3(2f,3.6f,13.6f),180f,1f,13f);
   // sunrise disc + light (glow grows during the climb finale)
   sunDisc=Sph("CathSunriseDisc",s+new Vector3(95f,14f,44f),
     Vector3.one*20f,Sunrise,root.transform,true);
   sunDisc.SetActive(false);
   var lgo=new GameObject("CathSummitLight");
   lgo.transform.SetParent(root.transform,false);
   lgo.transform.position=s+new Vector3(26f,20f,16f);
   summitLight=lgo.AddComponent<Light>();
   summitLight.type=LightType.Point; summitLight.range=150f;
   summitLight.color=new Color(1f,.72f,.42f); summitLight.intensity=0f; }
  void BuildTrail(){ var t=staticRoot.transform;
   // camel path: packed-sand switchback ribbon up the mountain
   for(int i=0;i<Trail.Length-1;i++){
     Beam(t,Trail[i]+Vector3.down*1.1f,Trail[i+1]+Vector3.down*1.1f,
       2.7f,Sand);
     // edge stones
     Vector3 dir=(Trail[i+1]-Trail[i]).normalized;
     Vector3 side=new Vector3(-dir.z,0f,dir.x);
     for(float u=0.12f;u<1f;u+=0.22f){
       Vector3 p=Vector3.Lerp(Trail[i],Trail[i+1],u);
       Sph("CathTrailStone",p+side*2.1f+Vector3.down*0.4f,
         Vector3.one*0.85f,RockD,t);
       Sph("CathTrailStone",p-side*2.1f+Vector3.down*0.4f,
         Vector3.one*0.85f,RockD,t); } }
   Box("CathTrail",TrailStart+new Vector3(0f,0.2f,0f),
     new Vector3(14f,0.4f,10f),Sand,t);
   Box("CathTrailSignBoard",TrailStart+new Vector3(0f,3.6f,-6f),
     new Vector3(15f,2f,0.35f),RockD,t,true);
   Sign(t,"طريق جبل موسى ⛰️",TrailStart+new Vector3(0f,3.6f,-6.25f),
     0f,0.9f,14f);
   Sign(t,"طريق جبل موسى ⛰️",TrailStart+new Vector3(0f,3.6f,-5.75f),
     180f,0.9f,14f);
   // Steps of Repentance on the final stretch
   for(int i=0;i<26;i++){
     float u=i/25f;
     Vector3 p=Vector3.Lerp(Trail[6],Trail[8],u);
     var st=Box("CathStep",p+Vector3.down*0.55f,
       new Vector3(4.6f,0.5f,1.7f),i%2==0?Stone:StoneD,t);
     Vector3 d=Trail[8]-Trail[6];
     st.transform.localRotation=Quaternion.Euler(0f,
       Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg,0f); }
   // rest shelters along the path (Bedouin tea stops)
   foreach(int idx in new[]{2,4,5}){
     var p=Trail[idx]+new Vector3(5f,0f,3f);
     Box("CathRestShelter",p+new Vector3(0f,1.5f,0f),
       new Vector3(6f,3f,5f),Stone,t,false,true);
     Box("CathRestRoof",p+new Vector3(0f,3.3f,0f),
       new Vector3(7f,0.5f,6f),WoodD,t);
     Sph("CathRestLamp",p+new Vector3(0f,2.6f,2.8f),
       Vector3.one*0.55f,Glow,t,true); }
   Sign(t,"استراحة الجمال 🐪",Trail[5]+new Vector3(5f,4.6f,6.2f),
     180f,0.8f,10f); }
  // ---- town: guesthouses, cafes, souvenirs (north side) ----
  void Shop(Vector3 c,string name,Color wall,Color trim){
   var t=staticRoot.transform; ShopCount++;
   Box("CathShop",c+new Vector3(0f,3.4f,0f),
     new Vector3(15f,6.8f,11f),wall,t,false,true);
   Box("CathShopRoof",c+new Vector3(0f,7.1f,0f),
     new Vector3(16f,0.6f,12f),trim,t);
   Box("CathShopGlass",c+new Vector3(0f,2.2f,-5.6f),
     new Vector3(11f,3.4f,0.25f),Glass,t);
   Box("CathShopAwning",c+new Vector3(0f,4.6f,-6.8f),
     new Vector3(13f,0.3f,3f),trim,t);
   Box("CathShopSignBoard",c+new Vector3(0f,6f,-5.7f),
     new Vector3(13.4f,1.5f,0.3f),RockD,t,true);
   Sign(t,name,c+new Vector3(0f,6f,-5.92f),0f,0.85f,12.6f);
   for(int i=0;i<3;i++)
     Box("CathShopWindow",c+new Vector3(-4.6f+i*4.6f,5f,-5.6f),
       new Vector3(2f,1.8f,0.2f),Glow,t,true); }
  void BuildTown(){
   Shop(new Vector3(-528f,0f,180f),"بيت ضيافة الجبل",Cream,Terra);
   Shop(new Vector3(-508f,0f,180f),"هدايا سانت كاترين",White,Teal);
   Shop(new Vector3(-452f,0f,182f),"قهوة البدوي",SandL,Red);
   Shop(new Vector3(-432f,0f,180f),"فندق الوادي",Cream,Teal);
   Shop(new Vector3(-412f,0f,180f),"أعشاب سيناء",White,PalmD);
   Shop(new Vector3(-392f,0f,180f),"مطعم الواحة",SandL,Orange);
   // olive + almond trees in the wadi gardens
   var t=staticRoot.transform;
   foreach(var p in new[]{new Vector3(-486f,0f,196f),
       new Vector3(-466f,0f,202f),new Vector3(-446f,0f,198f),
       new Vector3(-500f,0f,140f),new Vector3(-436f,0f,140f)}){
     Cyl("CathOliveTrunk",p+new Vector3(0f,1.4f,0f),0.55f,2.8f,WoodD,t);
     Sph("CathOlive",p+new Vector3(0f,4.2f,0f),
       new Vector3(4.6f,3.4f,4.6f),PalmD,t);
     Sph("CathOliveTop",p+new Vector3(0.8f,5.4f,0.4f),
       new Vector3(3.2f,2.4f,3.2f),PalmG,t); } }
  // ---- Bedouin night camp under the stars ----
  void BuildCamp(){ var t=staticRoot.transform; var c=CampPos;
   Box("CathCamp",c+new Vector3(0f,0.06f,0f),
     new Vector3(46f,0.12f,34f),Sand,t);
   Box("CathCampSignBoard",c+new Vector3(0f,3.8f,-18f),
     new Vector3(16f,2f,0.35f),RockD,t,true);
   Sign(t,"كامب النجوم ✨",c+new Vector3(0f,3.8f,-18.25f),0f,0.95f,15f);
   Sign(t,"كامب النجوم ✨",c+new Vector3(0f,3.8f,-17.75f),180f,0.95f,15f);
   // black Bedouin tents (ridge prisms) in a ring
   for(int i=0;i<7;i++){
     float a=i/7f*Mathf.PI*2f;
     var p=c+new Vector3(Mathf.Cos(a)*18f,0f,Mathf.Sin(a)*13f);
     var tent=Box("CathTent",p+new Vector3(0f,1.35f,0f),
       new Vector3(6.2f,2.7f,4.6f),TentC,t,false,true);
     tent.transform.localRotation=Quaternion.Euler(0f,-a*Mathf.Rad2Deg,0f);
     var ridge=Box("CathTentRidge",p+new Vector3(0f,3.05f,0f),
       new Vector3(6.6f,0.8f,1.8f),WoodD,t);
     ridge.transform.localRotation=Quaternion.Euler(0f,-a*Mathf.Rad2Deg,0f);
     Box("CathTentStripe",p+new Vector3(0f,2.3f,0f),
       new Vector3(6.4f,0.45f,4.8f),Blanket,t);
     TentCount++; }
   // central fire pit + seating cushions + tea kettle
   Cyl("CathFirePit",c+new Vector3(0f,0.35f,0f),3.4f,0.7f,StoneD,t);
   for(int i=0;i<8;i++){
     float a=i/8f*Mathf.PI*2f;
     Sph("CathFireStone",c+new Vector3(Mathf.Cos(a)*1.9f,0.45f,
       Mathf.Sin(a)*1.9f),Vector3.one*0.8f,RockD,t);
     var cu=Box("CathCushion",c+new Vector3(Mathf.Cos(a)*4.6f,0.4f,
       Mathf.Sin(a)*4.6f),new Vector3(1.7f,0.7f,1.7f),
       i%2==0?Blanket:Teal,t);
     cu.transform.localRotation=Quaternion.Euler(0f,-a*Mathf.Rad2Deg,0f); }
   fireFlame=Sph("CathFireFlame",c+new Vector3(0f,1.3f,0f),
     new Vector3(1.5f,2.4f,1.5f),Orange,root.transform,true);
   Cyl("CathKettle",c+new Vector3(2.6f,0.7f,1.4f),0.9f,1.1f,Steel,t);
   var lgo=new GameObject("CathCampLight");
   lgo.transform.SetParent(root.transform,false);
   lgo.transform.position=c+new Vector3(0f,4f,0f);
   campLight=lgo.AddComponent<Light>();
   campLight.type=LightType.Point; campLight.range=42f;
   campLight.color=new Color(1f,.66f,.34f); campLight.intensity=10f;
   // string lights between poles
   for(int i=0;i<6;i++){
     float a=i/6f*Mathf.PI*2f;
     var p=c+new Vector3(Mathf.Cos(a)*21f,0f,Mathf.Sin(a)*15f);
     Cyl("CathCampPole",p+new Vector3(0f,2.6f,0f),0.16f,5.2f,WoodD,t);
     Sph("CathCampBulb",p+new Vector3(0f,5.4f,0f),
       Vector3.one*0.5f,Glow,t,true); } }
  void BuildStars(){
   // star dome over the camp + summit (shown at night / camp)
   var rng=new System.Random(278);
   for(int i=0;i<190;i++){
     float a=(float)rng.NextDouble()*Mathf.PI*2f;
     float el=0.25f+(float)rng.NextDouble()*1.15f;
     float r=210f;
     var p=CampPos+new Vector3(Mathf.Cos(a)*Mathf.Cos(el)*r,
       Mathf.Sin(el)*r*0.62f,Mathf.Sin(a)*Mathf.Cos(el)*r);
     float s=0.55f+(float)rng.NextDouble()*0.9f;
     Sph("CathStar",p,Vector3.one*s,StarC,starsRoot.transform,true);
     StarCount++; }
   // milky-way band: denser faint stars along a diagonal
   for(int i=0;i<70;i++){
     float u=i/69f;
     var p=CampPos+new Vector3(-150f+u*300f,95f+Mathf.Sin(u*3.1f)*26f,
       -60f+u*90f+(float)(rng.NextDouble()-0.5)*22f);
     Sph("CathMilkyWay",p,Vector3.one*0.5f,
       new Color(.82f,.88f,1f),starsRoot.transform,true);
     StarCount++; }
   Sph("CathMoon",CampPos+new Vector3(-120f,105f,-80f),
     Vector3.one*9f,new Color(.94f,.95f,.90f),starsRoot.transform,true);
   starsRoot.SetActive(false); }
  void BuildParking(){ var t=staticRoot.transform;
   Box("CathParkingApron",new Vector3(-468f,0.055f,138f),
     new Vector3(86f,0.05f,8f),Asphalt,t);
   for(int i=0;i<12;i++)
     Box("CathBayLine",new Vector3(-508f+i*7.3f,0.1f,138f),
       new Vector3(0.25f,0.02f,7.6f),Cream,t);
   Box("CathParkingSignBoard",new Vector3(-428f,3.2f,133f),
     new Vector3(13f,1.7f,0.3f),Gold,t,true);
   Sign(t,"موقف سانت كاترين",new Vector3(-428f,3.2f,132.65f),0f,0.65f,12f);
   Cyl("CathParkingSignPost",new Vector3(-428f,1.5f,133f),0.18f,3f,Steel,t);
   string[] models={"CarSUV","Taxi","CarSedan","Microbus",
     "CarHatch","CarSUV","Taxi","CarSedan"};
   for(int i=0;i<models.Length;i++){
     var prefab=Resources.Load<GameObject>("Models/"+models[i]);
     if(!prefab) continue;
     var go=Object.Instantiate(prefab,carsRoot.transform);
     go.name="CathParkedCar_"+models[i];
     var pos=new Vector3(-504.4f+i*10.4f,0f,138f);
     go.transform.localPosition=pos;
     go.transform.rotation=Quaternion.Euler(-90f,0f,0f);
     go.transform.localScale=Vector3.one*100f;
     foreach(var col in go.GetComponentsInChildren<Collider>()) Destroy(col);
     ParkedCarPositions.Add(pos); ParkedCars++; } }
  Person MakePerson(string model,Vector3 pos,float yaw,bool female,int kind){
   var go=new GameObject("CathPerson_"+model);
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
   peopleRoot=new GameObject("CathPeople");
   peopleRoot.transform.SetParent(transform,false);
   string[] models={"PedCasual","PedWoman","PedHijab","PedHoodie",
     "PedBusiness","PedHijabGirl","PedGalabeya","PedAbaya"};
   for(int i=0;i<5;i++) // main-street strollers (walk the x axis)
     MakePerson(models[i%8],new Vector3(-520f+i*26f,0.2f,168.5f),
       i%2==0?90f:-90f,i%3==0,1);
   MakePerson("PedWoman",new Vector3(-492f,0.2f,96f),-90f,true,0);
   MakePerson("PedCasual",new Vector3(-492f,0.2f,104f),-90f,false,0);
   MakePerson("PedGalabeya",new Vector3(-506f,0.2f,172f),180f,false,2);
   MakePerson("PedHijab",new Vector3(-452f,0.2f,172f),180f,true,0);
   MakePerson("PedCasual",new Vector3(-430f,0.2f,220f),0f,false,0);
   MakePerson("PedWoman",new Vector3(-436f,0.2f,234f),180f,true,0);
   MakePerson("PedHijabGirl",new Vector3(-512f,0.2f,186f),0f,true,0); }
  void BuildTraffic(){
   string[] models={"Taxi","CarSUV","CarSedan","Microbus"};
   for(int i=0;i<4;i++){
     var prefab=Resources.Load<GameObject>("Models/"+models[i]);
     if(!prefab)continue;
     var holder=new GameObject("CathTrafficCar_"+models[i]);
     holder.transform.SetParent(root.transform,false);
     float lane=i%2==0?163f:157f;
     float x=-540f+i*46f;
     holder.transform.localPosition=new Vector3(x,0f,lane);
     holder.transform.localRotation=
       Quaternion.Euler(0f,i%2==0?90f:-90f,0f);
     var go=Object.Instantiate(prefab,holder.transform);
     go.transform.localPosition=Vector3.zero;
     go.transform.localRotation=Quaternion.Euler(-90f,0f,0f);
     go.transform.localScale=Vector3.one*100f;
     foreach(var col in go.GetComponentsInChildren<Collider>()) Destroy(col);
     traffic.Add((holder.transform,(i%2==0?1f:-1f)*(8f+i*1.5f),lane)); } }
  // ---- camels (primitive shells; no licensed camel in Assets) ----
  GameObject MakeCamel(Vector3 pos,float yaw,bool ride){
   var go=new GameObject(ride?"CathRideCamel":"CathCamel");
   go.transform.SetParent(root.transform,false);
   go.transform.localPosition=pos;
   go.transform.localRotation=Quaternion.Euler(0f,yaw,0f);
   var tr=go.transform;
   Sph("CathCamelBody",new Vector3(0f,2.05f,0f),
     new Vector3(1.05f,1.15f,2.5f),CamelC,tr);
   Sph("CathCamelHump",new Vector3(0f,2.85f,-0.1f),
     new Vector3(0.85f,0.85f,1.1f),CamelD,tr);
   Box("CathCamelBlanket",new Vector3(0f,3.05f,-0.1f),
     new Vector3(1.25f,0.28f,1.5f),Blanket,tr);
   Box("CathCamelSaddle",new Vector3(0f,3.32f,-0.1f),
     new Vector3(0.95f,0.3f,1.05f),WoodD,tr);
   Beam(tr,new Vector3(0f,2.4f,1.1f),new Vector3(0f,3.6f,1.85f),
     0.42f,CamelC);
   Sph("CathCamelHead",new Vector3(0f,3.85f,2.15f),
     new Vector3(0.5f,0.55f,0.95f),CamelC,tr);
   Sph("CathCamelEar",new Vector3(0.22f,4.18f,1.9f),
     Vector3.one*0.22f,CamelD,tr);
   Sph("CathCamelEar",new Vector3(-0.22f,4.18f,1.9f),
     Vector3.one*0.22f,CamelD,tr);
   Beam(tr,new Vector3(0f,2.3f,-1.25f),new Vector3(0f,1.2f,-1.6f),
     0.16f,CamelD);
   foreach(var (lx,lz) in new[]{(-0.42f,0.85f),(0.42f,0.85f),
       (-0.42f,-0.9f),(0.42f,-0.9f)}){
     var leg=new GameObject("CathCamelLeg");
     leg.transform.SetParent(tr,false);
     leg.transform.localPosition=new Vector3(lx,1.75f,lz);
     Cyl("CathCamelLegUpper",new Vector3(0f,-0.55f,0f),0.34f,1.1f,
       CamelC,leg.transform);
     Cyl("CathCamelLegLower",new Vector3(0f,-1.35f,0.06f),0.26f,0.85f,
       CamelD,leg.transform);
     Box("CathCamelFoot",new Vector3(0f,-1.72f,0.14f),
       new Vector3(0.42f,0.16f,0.6f),CamelD,leg.transform);
     if(ride)camelLegs.Add(leg.transform); }
   CamelCount++; return go; }
  void BuildCamels(){
   rideCamel=MakeCamel(TrailStart+new Vector3(6f,0f,4f),-35f,true);
   MakeCamel(TrailStart+new Vector3(11f,0f,-2f),20f,false);
   MakeCamel(TrailStart+new Vector3(-7f,0f,7f),160f,false);
   MakeCamel(CampPos+new Vector3(14f,0f,-12f),-70f,false); }
  void AddLamp(Vector3 at,Color col,float intensity,float range){
   var go=new GameObject("CathLamp");
   go.transform.SetParent(root.transform,false);
   go.transform.position=at;
   var li=go.AddComponent<Light>(); li.type=LightType.Point;
   li.color=col; li.intensity=intensity; li.range=range;
   lamps.Add(li); }
  // ---- activities ----
  bool ReadyOnFoot(){
   if(Busy){ Toast("استنى النشاط اللي شغال يخلص الأول ⛰️"); return false; }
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
  Vector3 TrailAt(float u,out float yaw){
   float seg=Mathf.Clamp01(u)*(Trail.Length-1);
   int si=Mathf.Min(Trail.Length-2,(int)seg);
   float su=seg-si;
   Vector3 dir=Trail[si+1]-Trail[si];
   yaw=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
   return Vector3.Lerp(Trail[si],Trail[si+1],su); }
  public bool StartClimb(){
   if(!ReadyOnFoot())return false;
   if(!EconomySystem.Spend(ClimbFare)){
     Toast($"معكش {ClimbFare} ج.م لطلعة جبل موسى 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   ClimbState="climbing"; rideT=0f; ClimbProgress=0f;
   camT=0f; camView=0; LockPlayer(true);
   if(sunDisc)sunDisc.SetActive(true);
   if(player)player.transform.position=Trail[0]+Vector3.up*0.4f;
   pillT=0f; UpdatePill(0f);
   Toast($"طلعة جبل موسى 🌄 -{ClimbFare} ج.م — هنطلع على مهلنا لحد الشروق");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  void StepClimb(float dt){
   if(!Climbing)return;
   rideT+=dt; camT+=dt;
   if(camT>7f){ camT=0f; camView=(camView+1)%3; }
   float total=30f; float u=Mathf.Clamp01(rideT/total);
   ClimbProgress=u;
   ClimbState=u<0.82f?"climbing":u<0.96f?"summit":"sunrise";
   Vector3 pos=TrailAt(Smooth(u)*0.25f+u*0.75f,out float yaw);
   pos.y+=0.4f+Mathf.Abs(Mathf.Sin(timeAcc*2.6f))*0.08f;
   if(player){ player.transform.position=pos;
     player.transform.rotation=Quaternion.Euler(0f,yaw,0f); }
   // sunrise grows over the last stretch
   float dawn=Smooth((u-0.72f)/0.28f);
   if(sunDisc){ sunDisc.transform.position=SummitPos
       +new Vector3(95f,2f+dawn*20f,44f);
     float sc=12f+dawn*13f; sunDisc.transform.localScale=Vector3.one*sc; }
   if(summitLight)summitLight.intensity=dawn*260f;
   if(u>=1f){
     ClimbState="idle"; ClimbProgress=0f;
     var d=SaveSystem.Data;
     d.cathClimb++; d.stamina=100f;
     EconomySystem.AddXp(40); SaveSystem.Save();
     if(player){ player.transform.position=SummitPos+new Vector3(2f,1.2f,9f);
       player.transform.rotation=Quaternion.Euler(0f,125f,0f); }
     LockPlayer(false);
     if(pill)pill.SetActive(false);
     Toast("شروق جبل موسى 🌄 من فوق القمة، الدنيا كلها دهب يا كابتن");
     if(AudioManager.I)AudioManager.I.Pickup();
     RefreshPanel(); } }
  public bool StartCamel(){
   if(!ReadyOnFoot())return false;
   if(!EconomySystem.Spend(CamelFare)){
     Toast($"معكش {CamelFare} ج.م لركوب الجمل 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   CamelState="up"; rideT=0f; CamelProgress=0f;
   camT=0f; camView=0; LockPlayer(true);
   pillT=0f; UpdatePill(0f);
   Toast($"ركوب الجمل 🐪 -{CamelFare} ج.م — الجمل هيوصلك لاستراحة القمة");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  void StepCamel(float dt){
   if(!CamelRiding)return;
   rideT+=dt; camT+=dt;
   if(camT>7f){ camT=0f; camView=(camView+1)%3; }
   float total=32f; float u=Mathf.Clamp01(rideT/total);
   CamelProgress=u;
   // up to the rest shelter (trail u=0.68), pause, then down
   float tu=u<0.46f?Smooth(u/0.46f)*0.68f
     :u<0.56f?0.68f:0.68f*(1f-Smooth((u-0.56f)/0.44f));
   CamelState=u<0.46f?"up":u<0.56f?"rest":"down";
   Vector3 pos=TrailAt(tu,out float yaw);
   if(CamelState=="down")yaw+=180f;
   float gait=timeAcc*3.4f;
   float bob=CamelState=="rest"?0f:Mathf.Abs(Mathf.Sin(gait))*0.09f;
   if(rideCamel){ rideCamel.transform.position=pos+Vector3.up*bob;
     rideCamel.transform.rotation=Quaternion.Euler(0f,yaw,
       CamelState=="rest"?0f:Mathf.Sin(gait)*2.2f); }
   for(int i=0;i<camelLegs.Count;i++){
     float ph=gait+(i%2==0?0f:Mathf.PI); // pacing gait
     camelLegs[i].localRotation=Quaternion.Euler(
       CamelState=="rest"?0f:Mathf.Sin(ph)*24f,0f,0f); }
   if(player){ player.transform.position=pos+new Vector3(0f,3.55f+bob,0f);
     player.transform.rotation=Quaternion.Euler(0f,yaw,0f); }
   if(u>=1f){
     CamelState="idle"; CamelProgress=0f;
     var d=SaveSystem.Data;
     d.cathCamel++; d.stamina=Mathf.Min(100f,d.stamina+15f);
     EconomySystem.AddXp(30); SaveSystem.Save();
     if(rideCamel){ rideCamel.transform.position=
         TrailStart+new Vector3(6f,0f,4f);
       rideCamel.transform.rotation=Quaternion.Euler(0f,-35f,0f); }
     if(player){ player.transform.position=TrailStart+new Vector3(3f,0.4f,6f);
       player.transform.rotation=Quaternion.Euler(0f,180f,0f); }
     LockPlayer(false);
     if(pill)pill.SetActive(false);
     Toast("جولة الجمل خلصت 🐪 طلعت ونزلت الجبل على مهلك يا كابتن");
     if(AudioManager.I)AudioManager.I.Pickup();
     RefreshPanel(); } }
  public bool StartCamp(){
   if(!ReadyOnFoot())return false;
   if(!EconomySystem.Spend(CampTicket)){
     Toast($"معكش {CampTicket} ج.م لليلة الكامب 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   CampState="stars"; rideT=0f; CampProgress=0f;
   camT=0f; camView=0; LockPlayer(true);
   if(starsRoot)starsRoot.SetActive(true);
   if(player){ player.transform.position=CampPos+new Vector3(0f,0.9f,4.6f);
     player.transform.rotation=Quaternion.Euler(0f,180f,0f); }
   pillT=0f; UpdatePill(0f);
   Toast($"ليلة نجوم ✨ -{CampTicket} ج.م — شاي بدوي وسما مليانة نجوم");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  void StepCamp(float dt){
   if(!Camping)return;
   rideT+=dt; camT+=dt;
   if(camT>6f){ camT=0f; camView=(camView+1)%3; }
   float total=18f; float u=Mathf.Clamp01(rideT/total);
   CampProgress=u;
   if(player)player.transform.position=CampPos
     +new Vector3(Mathf.Sin(timeAcc*0.4f)*0.6f,0.9f,4.6f);
   if(u>=1f){
     CampState="idle"; CampProgress=0f;
     var d=SaveSystem.Data;
     d.cathCamp++; d.stamina=100f;
     EconomySystem.AddXp(25); SaveSystem.Save();
     if(player){ player.transform.position=CampPos+new Vector3(0f,0.4f,-8f);
       player.transform.rotation=Quaternion.Euler(0f,180f,0f); }
     LockPlayer(false);
     if(pill)pill.SetActive(false);
     Toast("ليلة النجوم خلصت ✨ نمت وصحيت على هوا الجبل النضيف");
     if(AudioManager.I)AudioManager.I.Pickup();
     RefreshPanel(); } }
  public bool BuyTea(){
   if(Busy)return false;
   if(teaCooldown>0f){
     Toast("لسه شارب شاي، استنى شوية 🍵"); return false; }
   if(!EconomySystem.Spend(TeaPrice)){
     Toast($"الشاي البدوي بـ{TeaPrice} ج.م، فلوسك مش مكفية 🍵");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   teaCooldown=25f;
   var d=SaveSystem.Data;
   d.stamina=Mathf.Min(100f,d.stamina+25f);
   d.cathTea++; EconomySystem.AddXp(12); SaveSystem.Save();
   Toast($"شربت شاي بدوي 🍵 -{TeaPrice} ج.م • مراتك {d.cathTea}");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  public bool TakePhoto(){
   Vector3 pp=player?player.transform.position:Vector3.zero;
   if(Vector3.Distance(pp,Centre)>200f){
     Toast("روح سانت كاترين الأول عشان تصوّر عند الدير 📸"); return false; }
   if(photoCooldown>0f){
     Toast("السياح بيظبطوا نفسهم للصورة اللي جاية 📸"); return false; }
   photoCooldown=20f; flashT=0.35f;
   if(flashGo)flashGo.SetActive(true);
   var d=SaveSystem.Data;
   EconomySystem.Earn(PhotoPay,"saint catherine monastery photo");
   EconomySystem.AddXp(16);
   d.cathPhotos++; d.cathEarned+=PhotoPay; SaveSystem.Save();
   Toast($"صوّرت السياح عند دير سانت كاترين 📸 +{PhotoPay} ج.م • صورك {d.cathPhotos}");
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
     bool on=nearDist<400f||Busy;
     if(on!=visible)SetVisible(on);
     // stars only at night or during the camp night
     float hour=SaveSystem.Data!=null?SaveSystem.Data.dayTime:12f;
     bool night=hour>18.4f||hour<5.2f;
     if(starsRoot)starsRoot.SetActive(on&&(night||Camping));
     if(sunDisc&&!Climbing&&ClimbState=="idle")
       sunDisc.SetActive(on&&hour>5f&&hour<7.5f); }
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
   foreach(var li in lamps) if(li)li.intensity=16f*nightF;
   if(campLight)campLight.intensity=6f+nightF*14f
     +Mathf.Sin(timeAcc*9f)*1.6f;
   if(fireFlame){ float f=1f+Mathf.Sin(timeAcc*11f)*0.16f
       +Mathf.Sin(timeAcc*23f)*0.08f;
     fireFlame.transform.localScale=new Vector3(1.5f*f,2.4f*f,1.5f*f); }
   StepClimb(dt); StepCamel(dt); StepCamp(dt);
   UpdatePill(dt);
   if(!visible)return;
   foreach(var (t,speed,lane) in traffic){
     if(!t)continue;
     float x=t.localPosition.x+speed*dt;
     if(x>-384f)x=-552f; if(x<-552f)x=-384f;
     t.localPosition=new Vector3(x,0f,lane); }
   foreach(var p in people){
     if(!p.go||!p.go.activeInHierarchy)continue;
     if(p.kind==1){
       float off=Mathf.Sin(timeAcc*0.13f+p.ph)*14f;
       float dir=Mathf.Cos(timeAcc*0.13f+p.ph)>=0f?90f:-90f;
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
   if(Climbing&&ClimbProgress>0.8f){
     // summit sunrise cameras
     switch(camView%3){
      case 1: eye=SummitPos+new Vector3(-34f,13f,-30f);
        look=SummitPos+new Vector3(46f,4f,22f); break;
      case 2: eye=SummitPos+new Vector3(-38f,20f,30f);
        look=SummitPos+new Vector3(20f,2f,10f); break;
      default: eye=SummitPos+new Vector3(-44f,17f,40f);
        look=SummitPos+new Vector3(34f,2f,16f); break; } }
   else if(Camping){
     switch(camView%3){
      case 1: eye=CampPos+new Vector3(26f,10f,-24f);
        look=CampPos+Vector3.up*2f; break;
      case 2: eye=CampPos+new Vector3(-14f,4f,20f);
        look=CampPos+new Vector3(-30f,46f,-20f); break; // up at stars
      default: eye=CampPos+new Vector3(-25f,9f,-21f);
        look=CampPos+Vector3.up*1.5f; break; } }
   else{
     switch(camView%3){
      case 1: eye=bp+new Vector3(21f,6f,15f); look=bp; break;
      case 2: { float a=timeAcc*0.16f;
        eye=bp+new Vector3(Mathf.Sin(a)*30f,13f,Mathf.Cos(a)*30f);
        look=bp; break; }
      default: eye=bp+new Vector3(20f,7f,-14f);
        look=bp+new Vector3(-2f,1f,0f); break; } }
   cam.transform.position=Vector3.Distance(cam.transform.position,eye)>80f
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
   if(Climbing){
     pillTitle.text=ArabicShaper.Shape("🌄 طلعة جبل موسى");
     pillBody.text=ArabicShaper.Shape(
       (ClimbState=="summit"?"وصلنا القمة، استنى الشروق"
         :ClimbState=="sunrise"?"الشمس بتطلع فوق سيناء"
         :"طالعين سلالم التوبة على مهلنا")
       +$"\nخلصت {(int)(ClimbProgress*100f)}٪ من الطلعة"); }
   else if(CamelRiding){
     pillTitle.text=ArabicShaper.Shape("🐪 جمل الجبل");
     pillBody.text=ArabicShaper.Shape(
       (CamelState=="rest"?"استراحة عند القمة، شاي بدوي"
         :CamelState=="down"?"نازلين على مهلنا"
         :"الجمل طالع بيك طريق الجبل")
       +$"\nخلصت {(int)(CamelProgress*100f)}٪ من الجولة"); }
   else{
     pillTitle.text=ArabicShaper.Shape("✨ كامب النجوم");
     pillBody.text=ArabicShaper.Shape(
       "سما سيناء مليانة نجوم ودرب التبانة باين"
       +$"\nخلصت {(int)(CampProgress*100f)}٪ من الليلة"); } }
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
   img.color=new Color(.24f,.14f,.10f,.97f);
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
   pill=new GameObject("HudPill_Cath278");
   pill.transform.SetParent(rootC,false);
   var prt=pill.AddComponent<RectTransform>();
   prt.anchorMin=prt.anchorMax=new Vector2(0f,0.5f);
   prt.pivot=new Vector2(0f,0.5f);
   prt.anchoredPosition=new Vector2(14f,40f);
   prt.sizeDelta=new Vector2(252f,118f);
   var pimg=pill.AddComponent<Image>();
   pimg.sprite=Bootstrap.RoundedSprite; pimg.type=Image.Type.Sliced;
   pimg.color=new Color(.24f,.14f,.10f,.90f); pimg.raycastTarget=false;
   Bootstrap.PanelOutline(pill);
   pillTitle=Bootstrap.Txt(pill.transform,"",20,new Vector2(.5f,1f),
     new Vector2(0f,-24f),new Color(1f,.85f,.60f));
   pillTitle.name="CathPillTitle278";
   pillTitle.rectTransform.sizeDelta=new Vector2(240f,32f);
   pillTitle.raycastTarget=false;
   pillBody=Bootstrap.Txt(pill.transform,"",18,new Vector2(.5f,1f),
     new Vector2(0f,-72f),Color.white);
   pillBody.name="CathPillBody278";
   pillBody.rectTransform.sizeDelta=new Vector2(240f,58f);
   pillBody.lineSpacing=1.15f; pillBody.raycastTarget=false;
   pill.SetActive(false);
   flashGo=new GameObject("CathFlash278");
   flashGo.transform.SetParent(rootC,false);
   var frt=flashGo.AddComponent<RectTransform>();
   frt.anchorMin=Vector2.zero; frt.anchorMax=Vector2.one;
   frt.offsetMin=Vector2.zero; frt.offsetMax=Vector2.zero;
   var fimg=flashGo.AddComponent<Image>();
   fimg.color=new Color(1f,1f,1f,0.85f); fimg.raycastTarget=false;
   flashGo.SetActive(false);
   panel=MakePanel(rootC,"CathPanel278");
   Bootstrap.ArtBanner(panel.transform,"achievements-banner",
     new Vector2(.5f,.5f),new Vector2(0f,282f),new Vector2(744f,88f),
     .95f,.45f);
   var logo=new GameObject("CathLogo278");
   logo.transform.SetParent(panel.transform,false);
   var lrt=logo.AddComponent<RectTransform>();
   lrt.anchorMin=lrt.anchorMax=new Vector2(.5f,.5f);
   lrt.anchoredPosition=new Vector2(332f,282f);
   lrt.sizeDelta=new Vector2(64f,64f);
   var limg=logo.AddComponent<Image>();
   limg.sprite=Bootstrap.Art("wasselha-logo"); limg.raycastTarget=false;
   titleText=Bootstrap.Txt(panel.transform,"سانت كاترين ⛰️",34,
     new Vector2(.5f,.5f),new Vector2(-34f,282f),Bootstrap.BrandCream);
   titleText.name="CathTitle278";
   titleText.font=Bootstrap.DisplayFont;
   titleText.rectTransform.sizeDelta=new Vector2(600f,52f);
   titleText.raycastTarget=false;
   statsText=Bootstrap.Txt(panel.transform,"",20,new Vector2(.5f,.5f),
     new Vector2(0f,178f),Bootstrap.BrandCream);
   statsText.name="CathStats278";
   statsText.rectTransform.sizeDelta=new Vector2(736f,108f);
   statsText.lineSpacing=1.15f; statsText.raycastTarget=false;
   var climbBtn=MkBtn(panel.transform,$"طلعة شروق جبل موسى 🌄 {ClimbFare} ج.م",
     new Vector2(188f,84f),new Vector2(356f,58f),Terra,
     ()=>{ Close(); StartClimb(); },"CathClimbBtn278");
   climbBtnText=climbBtn.GetComponentInChildren<Text>();
   var camelBtn=MkBtn(panel.transform,$"جمل طالع الجبل 🐪 {CamelFare} ج.م",
     new Vector2(-188f,84f),new Vector2(356f,58f),CamelD,
     ()=>{ Close(); StartCamel(); },"CathCamelBtn278");
   camelBtnText=camelBtn.GetComponentInChildren<Text>();
   var campBtn=MkBtn(panel.transform,$"ليلة نجوم الكامب ✨ {CampTicket} ج.م",
     new Vector2(188f,14f),new Vector2(356f,58f),Navy,
     ()=>{ Close(); StartCamp(); },"CathCampBtn278");
   campBtnText=campBtn.GetComponentInChildren<Text>();
   MkBtn(panel.transform,$"شاي بدوي 🍵 {TeaPrice} ج.م",
     new Vector2(-188f,14f),new Vector2(356f,58f),Teal,
     ()=>BuyTea(),"CathTeaBtn278");
   MkBtn(panel.transform,$"صوّر عند الدير 📸 +{PhotoPay} ج.م",
     new Vector2(188f,-56f),new Vector2(356f,58f),new Color(.48f,.25f,.72f),
     ()=>{ Close(); TakePhoto(); },"CathPhotoBtn278");
   MkBtn(panel.transform,"طلبات السياح ⛰️ من الموبايل",
     new Vector2(-188f,-56f),new Vector2(356f,58f),Sky,
     ()=>{ Close();
       Toast("طلبات سياح سانت كاترين في لوحة الطلبات ⛰️ استلم من الدير والكامب ووصّل بيوت الضيافة"); },
     "CathJobsBtn278");
   MkBtn(panel.transform,"روح لسانت كاترين 🗺️",
     new Vector2(188f,-126f),new Vector2(356f,58f),
     Bootstrap.BrandNavySoft,()=>{ Close();
       Toast("سانت كاترين آخر الطريق الجبلي غرب ⛰️ دير وجبل موسى وكامب نجوم"); },
     "CathGoBtn278");
   MkBtn(panel.transform,"اقفل ✕",new Vector2(-188f,-126f),
     new Vector2(356f,58f),new Color(.62f,.16f,.16f),Close,
     "CathClose278");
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
   if(titleText)titleText.text=ArabicShaper.Shape("سانت كاترين ⛰️");
   if(statsText)statsText.text=ArabicShaper.Shape(
     $"دير تاريخي وجبل موسى وشروق وكامب نجوم ⛰️\n"
     +$"طلعات شروق {d.cathClimb} • جمل الجبل {d.cathCamel} • ليالي نجوم {d.cathCamp}\n"
     +$"شاي بدوي {d.cathTea} • صور الدير {d.cathPhotos} • طلبات سياح {d.cathJobs} • كسبت {d.cathEarned} ج.م\n"
     +(Climbing?"طالع جبل موسى دلوقتي"
       :CamelRiding?"راكب الجمل على طريق الجبل دلوقتي"
       :Camping?"في كامب النجوم دلوقتي"
       :"اختار: طلعة شروق، جمل الجبل، ليلة نجوم أو تصوير عند الدير"));
   if(climbBtnText)climbBtnText.text=ArabicShaper.Shape(Climbing
     ?$"الطلعة شغالة 🌄 {(int)(ClimbProgress*100f)}٪"
     :$"طلعة شروق جبل موسى 🌄 {ClimbFare} ج.م");
   if(camelBtnText)camelBtnText.text=ArabicShaper.Shape(CamelRiding
     ?$"الجمل ماشي 🐪 {(int)(CamelProgress*100f)}٪"
     :$"جمل طالع الجبل 🐪 {CamelFare} ج.م");
   if(campBtnText)campBtnText.text=ArabicShaper.Shape(Camping
     ?$"الليلة شغالة ✨ {(int)(CampProgress*100f)}٪"
     :$"ليلة نجوم الكامب ✨ {CampTicket} ج.م");
   foreach(var b in panel.GetComponentsInChildren<Button>(true)){
     var lbl=b.GetComponentInChildren<Text>(); if(!lbl)continue;
     if(b.name=="CathTeaBtn278")lbl.text=
       ArabicShaper.Shape($"شاي بدوي 🍵 {TeaPrice} ج.م");
     else if(b.name=="CathPhotoBtn278")lbl.text=
       ArabicShaper.Shape($"صوّر عند الدير 📸 +{PhotoPay} ج.م");
     else if(b.name=="CathJobsBtn278")lbl.text=
       ArabicShaper.Shape("طلبات السياح ⛰️ من الموبايل");
     else if(b.name=="CathGoBtn278")lbl.text=
       ArabicShaper.Shape("روح لسانت كاترين 🗺️");
     else if(b.name=="CathClose278")lbl.text=
       ArabicShaper.Shape("اقفل ✕"); } }
  void Toast(string m){ if(UI.Toast.I)UI.Toast.I.Show(m); }
 }
}
