using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player;
using OjolEgypt.City; using OjolEgypt.UI;
namespace OjolEgypt.Systems {
 // p271 HUGE LEAP 77: RED SEA BEACH RESORT «منتجع البحر الأحمر».
 // A whole new coastal district south-east of the city (centre
 // 430,-430), reached by a coastal highway east from the museum
 // avenue (195,-345) then south to the resort gate arch. White/teal
 // multi-storey resort hotel with balconies + pool, sand beach with
 // umbrella/lounger rows, turquoise sea with animated waves/foam/
 // buoys, lifeguard tower, pier + jet-ski dock, seafood restaurant,
 // palms, cabanas, marked asphalt parking bays with ready cars
 // (never sidewalk parking), tourists walking and swimming, and a
 // sunset viewing point at the pier end. Interactions: guided swim
 // out to the buoy and back, guided jet-ski loop around the buoys
 // (fare, lean/spray/wake, orbiting camera), seafood meal, tourist
 // photo job, plus JobType.Resort offers in the phone loop.
 // Ready-model people/cars only. Roots sleep when far; static
 // decor is combined into a few merged meshes.
 [DefaultExecutionOrder(949)]
 public class RedSeaResort : MonoBehaviour {
  public static RedSeaResort I;
  public PlayerController player;
  public static readonly Vector3 Centre=new Vector3(430f,0f,-430f);
  public static readonly Vector3 Gate=new Vector3(374f,0f,-430f);
  public static readonly Vector3 HotelPos=new Vector3(408f,0f,-468f);
  public static readonly Vector3 RestaurantPos=new Vector3(412f,0f,-392f);
  public static readonly Vector3 ParkingCentre=new Vector3(410f,0f,-414f);
  public static readonly Vector3 BeachCentre=new Vector3(466f,0f,-430f);
  public static readonly Vector3 SwimStart=new Vector3(484f,0f,-414f);
  public static readonly Vector3 SwimBuoy=new Vector3(516f,0f,-414f);
  public static readonly Vector3 JetSkiDock=new Vector3(504f,0f,-446f);
  public static readonly Vector3 PierEnd=new Vector3(532f,0f,-430f);
  public static readonly Vector3 PhotoSpot=new Vector3(528f,0f,-430f);
  public static readonly Vector3 HighwayJunction=new Vector3(195f,0f,-345f);
  public static readonly Vector3 HighwayCorner=new Vector3(365f,0f,-345f);
  public const int JetSkiFare=90, SeafoodPrice=70, PhotoPay=60;
  public const int HotelFloors=5;
  public bool PanelOpen=>panel&&panel.activeSelf;
  public string SwimState{get;private set;}="idle"; // idle/swimming
  public bool Swimming=>SwimState=="swimming";
  public float SwimProgress{get;private set;}
  public string JetSkiState{get;private set;}="idle"; // idle/riding
  public bool JetSkiing=>JetSkiState=="riding";
  public float JetSkiProgress{get;private set;}
  public Vector3 JetSkiPos=>jetski?jetski.position:JetSkiDock;
  public int Pieces{get;private set;}
  public int Umbrellas{get;private set;}
  public int ParkedCars{get;private set;}
  public int RestaurantTables{get;private set;}
  public int BuoyCount=>buoys.Count;
  public readonly List<Vector3> ParkedCarPositions=new List<Vector3>();
  public int PeopleVisible{ get{ int n=0;
    foreach(var p in people) if(p.go&&p.go.activeInHierarchy)n++;
    return n; } }
  class Person{ public GameObject go; public float ph; public Vector3 home;
   public float yaw; public int kind; } // 0 stand 1 walkZ 2 walkX 3 swim
  readonly List<Person> people=new List<Person>();
  readonly List<Transform> buoys=new List<Transform>();
  readonly List<Transform> waves=new List<Transform>();
  readonly List<Light> lamps=new List<Light>();
  readonly List<(Transform t,float life)> rings=new List<(Transform,float)>();
  readonly List<(Transform t,float life)> spray=new List<(Transform,float)>();
  GameObject root,staticRoot,peopleRoot,seaRoot,carsRoot;
  GameObject panel,pill,flashGo;
  Transform jetski,jetskiBar;
  Text statsText,titleText,pillTitle,pillBody,swimBtnText,jetBtnText;
  float visT,panelT,pillT,photoCooldown,flashT,timeAcc;
  float swimT,jetT,ringT,sprayT,camT;
  int camView;
  bool visible;
  static readonly Color Navy=new Color(.07f,.13f,.28f),
   Orange=new Color(.96f,.45f,.08f), Cream=new Color(.96f,.92f,.82f),
   White=new Color(.97f,.95f,.90f), Gold=new Color(.88f,.66f,.20f),
   Glow=new Color(1f,.78f,.38f), Red=new Color(.72f,.16f,.20f),
   Wood=new Color(.45f,.32f,.20f), WoodD=new Color(.33f,.22f,.14f),
   Steel=new Color(.55f,.58f,.62f), Dark=new Color(.13f,.13f,.16f),
   Pink=new Color(.92f,.35f,.58f), Sky=new Color(.35f,.65f,.95f),
   Teal=new Color(.05f,.45f,.46f), TealD=new Color(.04f,.32f,.34f),
   Turq=new Color(.10f,.72f,.74f), Sea=new Color(.06f,.55f,.62f),
   SeaDeep=new Color(.03f,.38f,.52f), Foam=new Color(.92f,.97f,.96f),
   Sand=new Color(.82f,.70f,.48f), SandL=new Color(.90f,.79f,.56f),
   Asphalt=new Color(.23f,.23f,.25f), PalmG=new Color(.20f,.48f,.22f),
   PalmD=new Color(.14f,.36f,.17f), Glass=new Color(.35f,.62f,.78f),
   Coral=new Color(.95f,.45f,.35f), Yellow=new Color(.96f,.78f,.18f),
   Purple=new Color(.48f,.25f,.72f), Green=new Color(.16f,.55f,.30f);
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
   var g=Box("ResortBeam",mid,new Vector3(thick,thick,len),c,parent,glow);
   if(len>0.01f)g.transform.localRotation=
     Quaternion.LookRotation(dir.normalized); }
  void Sign(Transform parent,string text,Vector3 p,float rotY,
      float h,float w)=>CityGenerator.SignText(parent,text,p,rotY,h,w);
  void Point(Vector3 at,string prompt,System.Action use){
   var go=new GameObject("ResortInteract");
   go.transform.SetParent(transform,false); go.transform.position=at;
   var ip=go.AddComponent<InteractPoint>();
   ip.prompt=prompt; ip.onUse=use; ip.player=player;
   ip.needsOnFoot=true; }
  void Awake(){ I=this; }
  void Start(){ var rngState=Random.state;
   SaveSystem.EnsureLoaded();
   root=new GameObject("RedSeaResortRoot");
   root.transform.SetParent(transform,false);
   staticRoot=new GameObject("ResortStatic");
   staticRoot.transform.SetParent(root.transform,false);
   seaRoot=new GameObject("ResortSea");
   seaRoot.transform.SetParent(root.transform,false);
   carsRoot=new GameObject("ResortParkedCars");
   carsRoot.transform.SetParent(root.transform,false);
   BuildHighway(); BuildGrounds(); BuildGate(); BuildHotel();
   BuildRestaurant(); BuildParking(); BuildBeach(); BuildPier();
   BuildSea(); BuildJetSki(); BuildPeople(); BuildUI();
   StaticCombiner.Combine(staticRoot.transform,"P271ResortStatic",
     tr=>tr.name=="SignText"||tr.name=="ResortLamp");
   StaticCombiner.Combine(carsRoot.transform,"P271ResortCars",tr=>false);
   StaticCombiner.Combine(seaRoot.transform,"P271ResortSea",
     tr=>tr.name.Contains("Wave")||tr.name.Contains("Buoy"));
   Point(Gate+new Vector3(-3f,0f,0f),"منتجع البحر الأحمر 🏖️",Open);
   Point(SwimStart+new Vector3(-4f,0f,0f),"اعوم لحد العوامة وارجع 🏊",
     ()=>StartSwim());
   Point(new Vector3(496f,0f,-440f),
     $"اركب الجيت سكي لفة حوالين العوامات ({JetSkiFare} ج.م) 🚤",
     ()=>StartJetSki());
   Point(RestaurantPos+new Vector3(12f,0f,0f),
     $"كل أكلة سمك على البحر ({SeafoodPrice} ج.م) 🦐",()=>BuySeafood());
   Point(PhotoSpot+new Vector3(-3f,0f,0f),
     $"صوّر السياح عند الغروب (+{PhotoPay} ج.م) 📸",()=>TakePhoto());
   SetVisible(false);
   Random.state=rngState; }
  public void SetVisible(bool on){ visible=on;
   if(root)root.SetActive(on);
   if(peopleRoot)peopleRoot.SetActive(on); }
  // ---- coastal highway: museum avenue -> east -> south -> gate ----
  void BuildHighway(){ var t=staticRoot.transform;
   // desert strips under the highway
   Box("ResortDesertEast",new Vector3(288f,-0.3f,-345f),
     new Vector3(205f,0.55f,46f),Sand,t);
   Box("ResortDesertSouth",new Vector3(365f,-0.3f,-392f),
     new Vector3(46f,0.55f,100f),Sand,t);
   // east segment from the museum road junction to the corner
   Box("ResortHighwayEast",new Vector3(280f,0.06f,-345f),
     new Vector3(184f,0.05f,14f),Asphalt,t);
   for(float x=202f;x<362f;x+=8f)
     Box("ResortRoadDash",new Vector3(x,0.11f,-345f),
       new Vector3(3.4f,0.02f,0.3f),Cream,t);
   foreach(float dz in new[]{-6.5f,6.5f})
     Box("ResortRoadEdge",new Vector3(280f,0.1f,-345f+dz),
       new Vector3(184f,0.02f,0.3f),Gold,t);
   // south segment corner -> resort gate lane
   Box("ResortHighwaySouth",new Vector3(365f,0.06f,-388f),
     new Vector3(14f,0.05f,92f),Asphalt,t);
   for(float z=-352f;z>-428f;z-=8f)
     Box("ResortRoadDash",new Vector3(365f,0.11f,z),
       new Vector3(0.3f,0.02f,3.4f),Cream,t);
   foreach(float dx in new[]{-6.5f,6.5f})
     Box("ResortRoadEdge",new Vector3(365f+dx,0.1f,-388f),
       new Vector3(0.3f,0.02f,92f),Gold,t);
   // entry lane gate -> parking/hotel/beach boardwalk
   Box("ResortEntryLane",new Vector3(408f,0.06f,-430f),
     new Vector3(92f,0.05f,10f),Asphalt,t);
   for(float x=372f;x<448f;x+=8f)
     Box("ResortRoadDash",new Vector3(x,0.11f,-430f),
       new Vector3(3.4f,0.02f,0.3f),Cream,t);
   // direction signs (readable both ways) + lamps + desert palms/rocks
   foreach(var (sx,sz,ry) in new[]{(212f,-336f,180f),(330f,-354f,0f)}){
     Box("ResortDirBoard",new Vector3(sx,3.4f,sz),
       new Vector3(11f,1.9f,0.3f),Teal,t,true);
     Sign(t,"منتجع البحر الأحمر 🏖",new Vector3(sx,3.4f,sz+(ry==0f?-0.22f:0.22f)),
       ry,0.72f,10.2f);
     Cyl("ResortDirPost",new Vector3(sx,1.5f,sz),0.2f,3f,Steel,t); }
   Box("ResortDirBoardS",new Vector3(356f,3.4f,-402f),
     new Vector3(0.3f,1.9f,11f),Teal,t,true);
   Sign(t,"منتجع البحر الأحمر 🏖",new Vector3(355.78f,3.4f,-402f),90f,0.72f,10.2f);
   Sign(t,"منتجع البحر الأحمر 🏖",new Vector3(356.22f,3.4f,-402f),-90f,0.72f,10.2f);
   Cyl("ResortDirPost",new Vector3(356f,1.5f,-402f),0.2f,3f,Steel,t);
   for(int i=0;i<7;i++){ float x=218f+i*24f;
     Cyl("ResortRoadLamp",new Vector3(x,3.6f,-336.5f),0.2f,7.2f,Steel,t,true);
     Sph("ResortLampGlobe",new Vector3(x,7.4f,-336.5f),
       Vector3.one*0.55f,Glow,t,true); }
   for(int i=0;i<4;i++){ float z=-360f-i*22f;
     Cyl("ResortRoadLamp",new Vector3(356.5f,3.6f,z),0.2f,7.2f,Steel,t,true);
     Sph("ResortLampGlobe",new Vector3(356.5f,7.4f,z),
       Vector3.one*0.55f,Glow,t,true); }
   foreach(var p in new[]{new Vector3(240f,0f,-358f),
       new Vector3(292f,0f,-332f),new Vector3(338f,0f,-359f),
       new Vector3(352f,0f,-376f),new Vector3(379f,0f,-398f)})
     Palm(p,7.5f,0.7f);
   for(int i=0;i<10;i++){
     float x=222f+i*15f, z=i%2==0?-360f:-330f;
     Sph("ResortDesertRock",new Vector3(x,0.35f,z),
       new Vector3(1.6f+(i%3)*0.7f,0.9f,1.3f),new Color(.62f,.52f,.40f),t); } }
  void Palm(Vector3 p,float h,float lean){ var t=staticRoot.transform;
   Beam(t,p,p+new Vector3(lean,h,0f),0.42f,WoodD);
   Vector3 top=p+new Vector3(lean,h,0f);
   for(int i=0;i<7;i++){ float a=i/7f*Mathf.PI*2f;
     Beam(t,top+Vector3.up*0.25f,
       top+new Vector3(Mathf.Cos(a)*3.4f,-0.9f,Mathf.Sin(a)*3.4f),
       0.24f,i%2==0?PalmG:PalmD); }
   Sph("ResortPalmDates",top+new Vector3(0.45f,-0.6f,0.3f),
     Vector3.one*0.7f,Orange,t); }
  void BuildGrounds(){ var t=staticRoot.transform;
   Box("ResortGround",new Vector3(425f,-0.3f,-430f),
     new Vector3(145f,0.55f,175f),Sand,t);
   // pale beach strip + wet-sand band at the waterline
   Box("ResortBeachSand",new Vector3(466f,0.02f,-430f),
     new Vector3(54f,0.08f,158f),SandL,t);
   Box("ResortWetSand",new Vector3(490f,0.045f,-430f),
     new Vector3(8f,0.06f,158f),new Color(.76f,.63f,.42f),t);
   // lawns + paths around hotel/restaurant
   Box("ResortLawnHotel",new Vector3(408f,0.03f,-446f),
     new Vector3(52f,0.06f,10f),Green,t);
   Box("ResortLawnRest",new Vector3(412f,0.03f,-378f),
     new Vector3(44f,0.06f,8f),Green,t);
   Box("ResortPathBeach",new Vector3(446f,0.05f,-430f),
     new Vector3(10f,0.06f,120f),Cream,t);
   for(int i=0;i<12;i++)
     Box("ResortPathBand",new Vector3(446f,0.09f,-486f+i*10f),
       new Vector3(10f,0.02f,0.8f),Teal,t);
   // flower beds + hedges along the entry lane
   for(int i=0;i<6;i++){ float x=384f+i*12f;
     Box("ResortHedge",new Vector3(x,0.45f,-424.2f),
       new Vector3(7f,0.9f,1.1f),PalmD,t);
     for(int k=0;k<4;k++)
       Sph("ResortFlower",new Vector3(x-2.4f+k*1.6f,0.98f,-424.2f),
         Vector3.one*0.34f,new[]{Pink,Red,Yellow,Orange}[(i+k)%4],t,true); } }
  void BuildGate(){ var t=staticRoot.transform;
   foreach(float dz in new[]{-7.5f,7.5f}){
     Box("ResortGatePost",new Vector3(374f,4f,-430f+dz),
       new Vector3(2.2f,8f,2.2f),White,t,false,true);
     Box("ResortGatePostTrim",new Vector3(374f,8.25f,-430f+dz),
       new Vector3(2.8f,0.5f,2.8f),Teal,t);
     Sph("ResortGateLamp",new Vector3(374f,8.9f,-430f+dz),
       Vector3.one*0.8f,Glow,t,true); }
   Box("ResortGateBoard",new Vector3(374f,9.6f,-430f),
     new Vector3(0.7f,2.6f,19f),TealD,t);
   Box("ResortGateTrim",new Vector3(374f,11.05f,-430f),
     new Vector3(0.9f,0.3f,19.6f),Gold,t,true);
   Sign(t,"منتجع البحر الأحمر 🏖️",new Vector3(373.58f,9.6f,-430f),90f,1.5f,17.5f);
   Sign(t,"منتجع البحر الأحمر 🏖️",new Vector3(374.42f,9.6f,-430f),-90f,1.5f,17.5f);
   // guard kiosk + barrier arm beside the lane
   Box("ResortGuardKiosk",new Vector3(378f,1.6f,-419f),
     new Vector3(3.4f,3.2f,3.4f),Cream,t,false,true);
   Box("ResortGuardRoof",new Vector3(378f,3.45f,-419f),
     new Vector3(4.2f,0.4f,4.2f),Teal,t);
   Box("ResortGuardGlass",new Vector3(376.25f,2f,-419f),
     new Vector3(0.15f,1.3f,2.4f),Glass,t);
   var arm=Box("ResortBarrierArm",new Vector3(374f,1.15f,-425.5f),
     new Vector3(0.22f,0.22f,7f),Red,t);
   for(int i=0;i<4;i++)
     Box("ResortBarrierStripe",new Vector3(374f,1.16f,-428.2f+i*1.7f),
       new Vector3(0.26f,0.26f,0.8f),White,t);
   Cyl("ResortBarrierPost",new Vector3(374f,0.6f,-422.2f),0.4f,1.2f,Steel,t);
   foreach(float dz in new[]{-12f,12f}) Palm(new Vector3(370f,0f,-430f+dz),8.5f,0.8f); }
  void BuildHotel(){ var t=staticRoot.transform;
   var c=HotelPos;
   Box("ResortHotelBody",c+new Vector3(0f,8.5f,0f),
     new Vector3(44f,17f,26f),White,t,false,true);
   Box("ResortHotelBase",c+new Vector3(0f,0.8f,0f),
     new Vector3(45.5f,1.6f,27.5f),TealD,t);
   Box("ResortHotelRoof",c+new Vector3(0f,17.4f,0f),
     new Vector3(45.5f,0.8f,27.5f),Teal,t);
   Box("ResortHotelRoofTrim",c+new Vector3(0f,17.95f,0f),
     new Vector3(46f,0.3f,28f),Gold,t,true);
   // floor bands + balconies with rails on the sea (east) face
   for(int f=0;f<HotelFloors;f++){ float y=3.4f+f*3.1f;
     Box("ResortHotelBand",c+new Vector3(22.15f,y-1.35f,0f),
       new Vector3(0.35f,0.4f,26.4f),Teal,t);
     Box("ResortHotelBandW",c+new Vector3(-22.15f,y-1.35f,0f),
       new Vector3(0.35f,0.4f,26.4f),Teal,t);
     for(int i=0;i<6;i++){ float z=-10.5f+i*4.2f;
       Box("ResortBalcony",c+new Vector3(23.1f,y-1.15f,z),
         new Vector3(2.2f,0.28f,3.6f),Cream,t);
       Box("ResortBalconyRail",c+new Vector3(24.15f,y-0.45f,z),
         new Vector3(0.14f,1.1f,3.6f),Teal,t);
       Box("ResortHotelWindow",c+new Vector3(22.08f,y+0.25f,z),
         new Vector3(0.18f,2.1f,2.6f),Glass,t,true);
       Box("ResortHotelWindowW",c+new Vector3(-22.08f,y+0.25f,z),
         new Vector3(0.18f,2.1f,2.6f),Glass,t);
       if((f+i)%3==0)
         Box("ResortHotelAc",c+new Vector3(22.5f,y-0.75f,z+1.35f),
           new Vector3(0.8f,0.7f,0.9f),Steel,t); } }
   // north/south window columns
   for(int f=0;f<HotelFloors;f++){ float y=3.65f+f*3.1f;
     for(int i=0;i<7;i++){ float x=-17.5f+i*5.8f;
       Box("ResortHotelWindowN",c+new Vector3(x,y,13.08f),
         new Vector3(2.8f,2f,0.18f),Glass,t);
       Box("ResortHotelWindowS",c+new Vector3(x,y,-13.08f),
         new Vector3(2.8f,2f,0.18f),Glass,t); } }
   // lobby glass + entrance canopy on the north face, roof sign both ways
   Box("ResortHotelLobby",c+new Vector3(0f,1.9f,13.15f),
     new Vector3(18f,3.4f,0.3f),Glass,t,true);
   Box("ResortHotelCanopy",c+new Vector3(0f,4.1f,15.2f),
     new Vector3(20f,0.4f,4.6f),Teal,t);
   foreach(float dx in new[]{-9f,9f})
     Cyl("ResortHotelCanopyPost",c+new Vector3(dx,2f,17.2f),0.3f,4f,Steel,t);
   Box("ResortHotelSignBoard",c+new Vector3(0f,19.6f,0f),
     new Vector3(0.6f,2.8f,30f),Navy,t);
   Sign(t,"فندق البحر الأحمر",c+new Vector3(0.42f,19.6f,0f),-90f,1.7f,27f);
   Sign(t,"فندق البحر الأحمر",c+new Vector3(-0.42f,19.6f,0f),90f,1.7f,27f);
   foreach(float dx in new[]{-12f,12f})
     Cyl("ResortHotelSignPost",c+new Vector3(0f,18.4f,dx),0.25f,1.6f,Steel,t);
   // pool east of the hotel: basin, turquoise water, deck, loungers
   Box("ResortPoolDeck",new Vector3(444f,0.12f,-468f),
     new Vector3(19f,0.24f,26f),Cream,t);
   Box("ResortPoolBasin",new Vector3(444f,0.35f,-468f),
     new Vector3(15f,0.7f,21f),TealD,t);
   Box("ResortPoolWater",new Vector3(444f,0.72f,-468f),
     new Vector3(14f,0.12f,20f),Turq,t,true);
   for(int i=0;i<5;i++)
     Box("ResortPoolLane",new Vector3(444f,0.8f,-476f+i*4f),
       new Vector3(13.6f,0.04f,0.35f),White,t);
   for(int i=0;i<4;i++){ float z=-476f+i*5.4f;
     Box("ResortPoolLounger",new Vector3(454.5f,0.45f,z),
       new Vector3(2.6f,0.35f,1.1f),new[]{Pink,Sky,Yellow,Teal}[i],t);
     Cyl("ResortPoolUmbrellaPole",new Vector3(454.5f,1.5f,z+1.4f),
       0.12f,3f,WoodD,t);
     var pc=Cyl("ResortPoolUmbrella",new Vector3(454.5f,3.1f,z+1.4f),
       3.6f,0.5f,new[]{Pink,Sky,Yellow,Teal}[i],t);
     pc.transform.localScale=new Vector3(3.6f,0.28f,3.6f); }
   // slide into the pool
   Beam(t,new Vector3(436f,4.6f,-478f),new Vector3(442f,0.9f,-474f),0.8f,Orange);
   Box("ResortSlideTower",new Vector3(435.5f,2.3f,-478.5f),
     new Vector3(1.6f,4.6f,1.6f),Teal,t);
   foreach(var p in new[]{new Vector3(390f,0f,-448f),
       new Vector3(426f,0f,-448f),new Vector3(390f,0f,-488f),
       new Vector3(452f,0f,-452f),new Vector3(452f,0f,-484f)})
     Palm(p,8f,0.7f);
   AddLamp(c+new Vector3(24f,7f,0f),new Color(1f,.85f,.6f),20f,34f); }
  void AddLamp(Vector3 p,Color c,float intensity,float range){
   var go=new GameObject("ResortLamp");
   go.transform.SetParent(staticRoot.transform,false);
   go.transform.localPosition=p;
   var li=go.AddComponent<Light>();
   li.type=LightType.Point; li.color=c;
   li.intensity=intensity; li.range=range; li.shadows=LightShadows.None;
   lamps.Add(li); }
  void BuildRestaurant(){ var t=staticRoot.transform;
   var c=RestaurantPos;
   Box("ResortRestaurantBody",c+new Vector3(0f,3.2f,0f),
     new Vector3(30f,6.4f,18f),Cream,t,false,true);
   Box("ResortRestaurantRoof",c+new Vector3(0f,6.7f,0f),
     new Vector3(32f,0.6f,20f),Teal,t);
   Box("ResortRestaurantTrim",c+new Vector3(0f,7.15f,0f),
     new Vector3(32.4f,0.3f,20.4f),Gold,t,true);
   Box("ResortRestaurantGlass",c+new Vector3(15.1f,2.6f,0f),
     new Vector3(0.25f,3.6f,14f),Glass,t,true);
   for(int i=0;i<4;i++)
     Box("ResortRestaurantWindow",c+new Vector3(-10.5f+i*7f,3.4f,9.1f),
       new Vector3(4.2f,2.6f,0.2f),Glass,t);
   Box("ResortRestaurantSignBoard",c+new Vector3(0f,8.6f,0f),
     new Vector3(0.6f,2.4f,24f),Navy,t);
   Sign(t,"مطعم السمك 🦐",c+new Vector3(0.42f,8.6f,0f),-90f,1.45f,21f);
   Sign(t,"مطعم السمك 🦐",c+new Vector3(-0.42f,8.6f,0f),90f,1.45f,21f);
   foreach(float dz in new[]{-9f,9f})
     Cyl("ResortRestaurantSignPost",c+new Vector3(0f,7.5f,dz),0.25f,1.4f,Steel,t);
   // terrace east: pergola, tables with umbrellas, grill counter
   Box("ResortTerraceDeck",new Vector3(434f,0.1f,-392f),
     new Vector3(16f,0.2f,22f),Wood,t);
   foreach(float px in new[]{427.5f,440.5f})
     foreach(float pz in new[]{-401f,-392f,-383f})
       Cyl("ResortPergolaPost",new Vector3(px,2.2f,pz),0.28f,4.4f,WoodD,t);
   for(int i=0;i<7;i++)
     Box("ResortPergolaBeam",new Vector3(434f,4.55f,-401f+i*3f),
       new Vector3(14.5f,0.22f,0.5f),Wood,t);
   Color[] tc={Pink,Sky,Yellow,Teal,Orange,Purple};
   for(int i=0;i<6;i++){
     float x=431f+(i%2)*6.5f, z=-399f+(i/2)*7f;
     Cyl("ResortTableTop",new Vector3(x,0.95f,z),2f,0.14f,White,t);
     Cyl("ResortTableLeg",new Vector3(x,0.5f,z),0.18f,0.95f,Steel,t);
     Cyl("ResortTableUmbrellaPole",new Vector3(x,1.9f,z),0.1f,2.6f,WoodD,t);
     var um=Cyl("ResortTableUmbrella",new Vector3(x,3.3f,z),3.4f,0.5f,tc[i],t);
     um.transform.localScale=new Vector3(3.4f,0.26f,3.4f);
     for(int k=0;k<3;k++){ float a=k*2.1f+i;
       Box("ResortChair",new Vector3(x+Mathf.Cos(a)*1.55f,0.5f,
         z+Mathf.Sin(a)*1.55f),new Vector3(0.7f,1f,0.7f),tc[(i+k)%6],t); }
     Sph("ResortSeafoodPlate",new Vector3(x+0.4f,1.12f,z),
       new Vector3(0.7f,0.22f,0.7f),Orange,t,true);
     RestaurantTables++; }
   Box("ResortGrillCounter",new Vector3(428f,0.8f,-380.5f),
     new Vector3(7f,1.6f,2.2f),Steel,t);
   Box("ResortGrillTop",new Vector3(428f,1.7f,-380.5f),
     new Vector3(7.4f,0.18f,2.6f),Dark,t);
   for(int i=0;i<5;i++)
     Sph("ResortGrillFish",new Vector3(425.5f+i*1.25f,1.92f,-380.5f),
       new Vector3(0.95f,0.28f,0.4f),new Color(.75f,.78f,.82f),t,true);
   for(int i=0;i<4;i++)
     Box("ResortFishCrate",new Vector3(424f+(i%2)*2.6f,0.55f,-404.5f+(i/2)*2.6f),
       new Vector3(2.2f,1.1f,2.2f),i%2==0?Wood:Teal,t);
   Box("ResortMenuBoard",new Vector3(429f,1.7f,-384f),
     new Vector3(0.25f,2.6f,3.6f),Navy,t);
   Sign(t,"سمك اليوم 🐟",new Vector3(429.2f,1.9f,-384f),-90f,0.55f,3.2f);
   foreach(var p in new[]{new Vector3(396f,0f,-380f),
       new Vector3(428f,0f,-380f),new Vector3(442f,0f,-404f),
       new Vector3(442f,0f,-380f)}) Palm(p,7.6f,-0.6f);
   AddLamp(c+new Vector3(18f,5.5f,0f),new Color(1f,.8f,.55f),16f,30f); }
  void BuildParking(){ var t=staticRoot.transform;
   // marked asphalt bays north of the entry lane (ready cars inside
   // the lines on asphalt, never on a sidewalk)
   Box("ResortParkingApron",new Vector3(410f,0.055f,-414f),
     new Vector3(58f,0.05f,21f),Asphalt,t);
   for(int i=0;i<8;i++)
     Box("ResortBayLine",new Vector3(384.5f+i*7.3f,0.1f,-414f),
       new Vector3(0.25f,0.02f,19f),Cream,t);
   Box("ResortParkingSignBoard",new Vector3(410f,3.2f,-403.2f),
     new Vector3(10f,1.7f,0.3f),Gold,t,true);
   Sign(t,"موقف المنتجع",new Vector3(410f,3.2f,-403.55f),0f,0.6f,9.2f);
   Cyl("ResortParkingSignPost",new Vector3(410f,1.5f,-403.2f),0.18f,3f,Steel,t);
   string[] models={"CarSedan","CarHatch","Microbus","CarSUV",
     "Taxi","CarSedan","CarHatch"};
   for(int i=0;i<models.Length;i++){
     var prefab=Resources.Load<GameObject>("Models/"+models[i]);
     if(!prefab) continue;
     var go=Object.Instantiate(prefab,carsRoot.transform);
     go.name="ResortParkedCar_"+models[i];
     var pos=new Vector3(388.2f+i*7.3f,0f,-414f);
     go.transform.localPosition=pos;
     go.transform.rotation=Quaternion.Euler(-90f,0f,0f);
     go.transform.localScale=Vector3.one*100f;
     foreach(var col in go.GetComponentsInChildren<Collider>()) Destroy(col);
     ParkedCarPositions.Add(pos); ParkedCars++; } }
  void Umbrella(Vector3 p,Color c,int seed){ var t=staticRoot.transform;
   Cyl("ResortUmbrellaPole",p+Vector3.up*1.5f,0.14f,3f,WoodD,t);
   Sph("ResortUmbrella",p+Vector3.up*2.95f,
     new Vector3(4.3f,1.25f,4.3f),c,t);
   Sph("ResortUmbrellaTop",p+Vector3.up*3.45f,
     new Vector3(2.1f,0.8f,2.1f),Cream,t);
   Sph("ResortUmbrellaBall",p+Vector3.up*3.95f,Vector3.one*0.3f,Gold,t,true);
   for(int k=0;k<2;k++){
     float dz=k==0?-1.5f:1.5f;
     var lg=Box("ResortLounger",p+new Vector3(1.3f,0.32f,dz),
       new Vector3(2.7f,0.3f,1.05f),k==0?Cream:c,t);
     var back=Box("ResortLoungerBack",p+new Vector3(0.15f,0.72f,dz),
       new Vector3(0.9f,0.22f,1.05f),c,t);
     back.transform.localRotation=Quaternion.Euler(0f,0f,38f); }
   Box("ResortTowel",p+new Vector3(-1.6f,0.1f,seed%2==0?1.2f:-1.2f),
     new Vector3(2.2f,0.06f,1.3f),new[]{Pink,Sky,Yellow,Orange,Teal}[seed%5],t);
   Sph("ResortBeachBall",p+new Vector3(2.2f,0.42f,-2f),
     Vector3.one*0.85f,new[]{Red,Yellow,Sky,Pink}[seed%4],t,true);
   Umbrellas++; }
  void BuildBeach(){ var t=staticRoot.transform;
   Color[] uc={Pink,Sky,Yellow,Teal,Orange,Purple,Red,Green};
   int seed=0;
   foreach(float x in new[]{458f,472f})
     foreach(float z in new[]{-398f,-406f,-414f,-422f,
         -438f,-446f,-454f,-462f,-478f,-488f})
       Umbrella(new Vector3(x,0f,z),uc[seed++%8],seed);
   // cabanas row at the back of the beach
   for(int i=0;i<4;i++){ float z=-404f-i*16f;
     if(z<-452f)z-=8f;
     Box("ResortCabana",new Vector3(448f,1.7f,z),
       new Vector3(5f,3.4f,6f),Cream,t);
     Box("ResortCabanaRoof",new Vector3(448f,3.65f,z),
       new Vector3(6f,0.5f,7f),uc[i%8],t);
     Box("ResortCabanaCurtain",new Vector3(450.6f,1.7f,z),
       new Vector3(0.2f,3f,4.6f),uc[(i+3)%8],t); }
   // lifeguard tower north of the boardwalk
   Vector3 lt=new Vector3(466f,0f,-418f);
   foreach(float dx in new[]{-1.6f,1.6f})
     foreach(float dz in new[]{-1.6f,1.6f})
       Beam(t,lt+new Vector3(dx*1.5f,0f,dz*1.5f),
         lt+new Vector3(dx,4.6f,dz),0.28f,WoodD);
   Box("ResortLifeguardDeck",lt+Vector3.up*4.8f,
     new Vector3(4.6f,0.35f,4.6f),Wood,t);
   Box("ResortLifeguardHut",lt+new Vector3(-0.6f,6.2f,0f),
     new Vector3(3f,2.6f,3.4f),White,t);
   Box("ResortLifeguardRoof",lt+new Vector3(-0.6f,7.8f,0f),
     new Vector3(3.8f,0.4f,4.2f),Red,t);
   Box("ResortLifeguardGlass",lt+new Vector3(0.95f,6.5f,0f),
     new Vector3(0.18f,1.4f,2.6f),Glass,t,true);
   var ring=Cyl("ResortLifeRing",lt+new Vector3(2.45f,5.6f,0f),
     1.1f,0.3f,Orange,t,true);
   ring.transform.localRotation=Quaternion.Euler(0f,0f,90f);
   Box("ResortLifeguardSign",lt+new Vector3(2.4f,3.4f,0f),
     new Vector3(0.2f,1.1f,3.4f),Red,t);
   Sign(t,"إنقاذ",lt+new Vector3(2.55f,3.4f,0f),-90f,0.7f,3f);
   // beach volleyball net + showers + flags + sign boards
   foreach(float dz in new[]{-4.5f,4.5f})
     Cyl("ResortVolleyPost",new Vector3(466f,1.4f,-492f+dz),0.16f,2.8f,Steel,t);
   Box("ResortVolleyNet",new Vector3(466f,1.85f,-492f),
     new Vector3(0.08f,1.1f,9f),White,t);
   Box("ResortVolleyTape",new Vector3(466f,2.45f,-492f),
     new Vector3(0.12f,0.18f,9f),Red,t);
   for(int i=0;i<3;i++){ float z=-410f-i*18f;
     Cyl("ResortShowerPost",new Vector3(452f,1.5f,z),0.16f,3f,Steel,t);
     Cyl("ResortShowerHead",new Vector3(452.7f,3.05f,z),0.5f,0.18f,Teal,t); }
   for(int i=0;i<6;i++){ float z=-392f-i*15f;
     Cyl("ResortFlagPole",new Vector3(487f,2.4f,z),0.1f,4.8f,Steel,t);
     Box("ResortFlag",new Vector3(487.85f,4.35f,z),
       new Vector3(1.7f,0.85f,0.08f),uc[i%8],t,true); }
   Box("ResortBeachSignBoard",new Vector3(454f,2.8f,-430f),
     new Vector3(0.35f,2f,12f),Teal,t,true);
   Sign(t,"شاطئ البحر الأحمر 🏖",new Vector3(454.25f,2.8f,-430f),-90f,0.95f,11f);
   foreach(float dz in new[]{-4.5f,4.5f})
     Cyl("ResortBeachSignPost",new Vector3(454f,1f,-430f+dz),0.18f,2f,WoodD,t);
   foreach(var p in new[]{new Vector3(454f,0f,-398f),
       new Vector3(454f,0f,-462f),new Vector3(480f,0f,-404f),
       new Vector3(480f,0f,-456f),new Vector3(454f,0f,-492f),
       new Vector3(480f,0f,-486f)}) Palm(p,8.2f,0.9f); }
  void BuildPier(){ var t=staticRoot.transform;
   // boardwalk from the beach path to the pier over the sea
   Box("ResortBoardwalk",new Vector3(474f,0.55f,-430f),
     new Vector3(48f,0.35f,7f),Wood,t,false,true);
   Box("ResortPierDeck",new Vector3(516f,1f,-430f),
     new Vector3(42f,0.4f,7.5f),Wood,t,false,true);
   for(int i=0;i<16;i++)
     Box("ResortPierPlank",new Vector3(498f+i*2.5f,1.24f,-430f),
       new Vector3(0.55f,0.08f,7.6f),i%2==0?WoodD:Wood,t);
   foreach(float dz in new[]{-3.4f,3.4f}){
     Beam(t,new Vector3(496f,2.2f,-430f+dz),
       new Vector3(536f,2.2f,-430f+dz),0.1f,Teal);
     for(int i=0;i<8;i++)
       Cyl("ResortPierRailPost",new Vector3(497f+i*5.4f,1.7f,-430f+dz),
         0.1f,1.1f,Teal,t); }
   foreach(float x in new[]{500f,512f,524f,534f})
     foreach(float dz in new[]{-3f,3f})
       Cyl("ResortPierPost",new Vector3(x,0f,-430f+dz),0.45f,2.4f,WoodD,t);
   // sunset viewing point: round deck, benches, telescope, sign
   Cyl("ResortSunsetDeck",new Vector3(532f,1.15f,-430f),11f,0.35f,WoodD,t);
   foreach(float dz in new[]{-2.6f,2.6f}){
     Box("ResortSunsetBench",new Vector3(529f,1.75f,-430f+dz),
       new Vector3(1.1f,0.28f,3.6f),Teal,t);
     Box("ResortSunsetBenchBack",new Vector3(529.7f,2.25f,-430f+dz),
       new Vector3(0.24f,0.95f,3.6f),TealD,t); }
   Beam(t,new Vector3(533.5f,2.6f,-430f),new Vector3(535.6f,3.3f,-430f),
     0.34f,Gold,true);
   Cyl("ResortTelescopePost",new Vector3(533.8f,1.9f,-430f),0.2f,1.4f,Steel,t);
   Box("ResortSunsetSignBoard",new Vector3(518f,3.2f,-433.9f),
     new Vector3(7.5f,1.4f,0.3f),Navy,t,true);
   Sign(t,"نقطة الغروب 🌅",new Vector3(518f,3.2f,-434.22f),0f,0.75f,6.8f);
   Sign(t,"نقطة الغروب 🌅",new Vector3(518f,3.2f,-433.58f),180f,0.75f,6.8f);
   foreach(float dx in new[]{-3f,3f})
     Cyl("ResortSunsetSignPost",new Vector3(518f+dx,1.9f,-433.9f),
       0.16f,2.2f,WoodD,t);
   // string lights along the boardwalk
   foreach(float dz in new[]{-3.2f,3.2f})
     for(int i=0;i<6;i++){ float x=456f+i*8f;
       Cyl("ResortBoardwalkLampPost",new Vector3(x,2.2f,-430f+dz),
         0.14f,4.4f,Steel,t);
       Sph("ResortBoardwalkLamp",new Vector3(x,4.6f,-430f+dz),
         Vector3.one*0.5f,Glow,t,true); }
   // jet-ski floating dock south of the pier + parked jet skis
   Box("ResortJetSkiDockDeck",new Vector3(504f,0.45f,-443f),
     new Vector3(16f,0.35f,5f),WoodD,t,false,true);
   for(int i=0;i<6;i++)
     Cyl("ResortDockFloat",new Vector3(498f+i*2.6f,0.05f,-445.2f),
       0.9f,0.7f,TealD,t);
   Box("ResortJetSkiSignBoard",new Vector3(497f,2.6f,-440.5f),
     new Vector3(0.3f,1.7f,9f),Orange,t,true);
   Sign(t,"جيت سكي 🚤",new Vector3(497.22f,2.6f,-440.5f),-90f,0.85f,8.2f);
   Sign(t,"جيت سكي 🚤",new Vector3(496.78f,2.6f,-440.5f),90f,0.85f,8.2f);
   Cyl("ResortJetSkiSignPost",new Vector3(497f,1f,-440.5f),0.16f,2f,WoodD,t);
   AddLamp(new Vector3(526f,6f,-430f),new Color(1f,.75f,.5f),14f,32f); }
  Transform BuildJetSkiModel(Transform parent,Vector3 pos,float yaw,
      Color body,string name){
   var go=new GameObject(name);
   go.transform.SetParent(parent,false);
   go.transform.localPosition=pos;
   go.transform.localRotation=Quaternion.Euler(0f,yaw,0f);
   var s=go.transform;
   var hull=Sph("ResortJetSkiHull",new Vector3(0f,0.32f,0f),
     new Vector3(1.15f,0.62f,3.1f),body,s);
   Box("ResortJetSkiDeck",new Vector3(0f,0.62f,-0.2f),
     new Vector3(0.95f,0.3f,2.5f),White,s);
   var nose=Sph("ResortJetSkiNose",new Vector3(0f,0.62f,1.35f),
     new Vector3(0.85f,0.55f,1.1f),body,s);
   Box("ResortJetSkiSeat",new Vector3(0f,0.92f,-0.55f),
     new Vector3(0.72f,0.34f,1.7f),Dark,s);
   Box("ResortJetSkiSeatBack",new Vector3(0f,1.12f,-1.35f),
     new Vector3(0.72f,0.55f,0.3f),Dark,s);
   Beam(s,new Vector3(0f,0.8f,0.75f),new Vector3(0f,1.45f,0.45f),
     0.2f,Dark);
   var bar=Box("ResortJetSkiBar",new Vector3(0f,1.5f,0.42f),
     new Vector3(1.05f,0.14f,0.14f),Steel,s);
   foreach(float dx in new[]{-0.55f,0.55f})
     Sph("ResortJetSkiGrip",new Vector3(dx,1.5f,0.42f),
       Vector3.one*0.24f,Red,s);
   Box("ResortJetSkiStripe",new Vector3(0f,0.45f,0.9f),
     new Vector3(1.18f,0.2f,0.7f),Yellow,s,true);
   return s; }
  void BuildJetSki(){
   // two parked jet skis at the dock (static) + the rideable one
   BuildJetSkiModel(staticRoot.transform,
     new Vector3(500f,0.15f,-448.5f),90f,Pink,"ResortJetSkiParked1");
   BuildJetSkiModel(staticRoot.transform,
     new Vector3(508f,0.15f,-448.5f),90f,Sky,"ResortJetSkiParked2");
   jetski=BuildJetSkiModel(transform,JetSkiDock,90f,Orange,"ResortJetSkiRide");
   jetskiBar=jetski.Find("ResortJetSkiBar");
   StaticCombiner.Combine(jetski,"P271JetSki",tr=>false); }
  void Buoy(Vector3 p,Color c,float s=1f){
   var go=new GameObject("ResortBuoy");
   go.transform.SetParent(seaRoot.transform,false);
   go.transform.localPosition=p;
   var b=go.transform;
   Cyl("ResortBuoyBase",new Vector3(0f,0.25f,0f),1.15f*s,0.8f,c,b,true);
   Cyl("ResortBuoyBand",new Vector3(0f,0.62f,0f),1.2f*s,0.3f,White,b);
   Cyl("ResortBuoyMast",new Vector3(0f,0.95f,0f),0.13f,0.75f,Steel,b);
   Sph("ResortBuoyLight",new Vector3(0f,1.45f,0f),
     Vector3.one*0.3f*s,Glow,b,true);
   StaticCombiner.Combine(b,"P271Buoy",tr=>false);
   buoys.Add(b); }
  void BuildSea(){ var t=seaRoot.transform;
   Box("ResortSea",new Vector3(556f,-0.06f,-430f),
     new Vector3(136f,0.12f,190f),Sea,t);
   Box("ResortSeaShallow",new Vector3(498f,0.0f,-430f),
     new Vector3(22f,0.1f,170f),Turq,t);
   Box("ResortSeaDeepBand",new Vector3(592f,0.01f,-430f),
     new Vector3(46f,0.1f,190f),SeaDeep,t);
   // animated foam wave lines rolling onto the beach
   for(int row=0;row<2;row++)
     for(int i=0;i<2;i++){
       var w=Box("ResortWaveFoam",
         new Vector3(490f+row*4.5f,0.09f,-490f+i*34f+(row%2)*12f),
         new Vector3(0.65f,0.07f,15f),new Color(.78f,.93f,.92f),t);
       waves.Add(w.transform); }
   // swim-area rope buoys + the swim target buoy + jet-ski course
   for(int i=0;i<3;i++)
     Buoy(new Vector3(518f,0f,-402f-i*10f),i%2==0?Red:Yellow,0.8f);
   Buoy(SwimBuoy,Orange,1.25f);
   foreach(var p in JetCourse) Buoy(p,Teal,1.1f);
   // coral rocks + distant sailboats on the horizon
   for(int i=0;i<8;i++){
     float x=524f+(i%4)*16f, z=-382f-(i/4)*86f-(i%3)*7f;
     Sph("ResortCoralRock",new Vector3(x,-0.5f,z),
       new Vector3(2.6f,0.85f,2.1f),i%2==0?Coral:new Color(.55f,.48f,.42f),t); }
   foreach(var (bx,bz,ry) in new[]{(588f,-392f,-24f),(600f,-468f,18f)}){
     var boat=new GameObject("ResortSailboat");
     boat.transform.SetParent(t,false);
     boat.transform.localPosition=new Vector3(bx,0f,bz);
     boat.transform.localRotation=Quaternion.Euler(0f,ry,0f);
     var bs=boat.transform;
     var hull=Sph("ResortBoatHull",new Vector3(0f,0.5f,0f),
       new Vector3(1.9f,1f,6.4f),White,bs);
     Box("ResortBoatStripe",new Vector3(0f,0.75f,0f),
       new Vector3(1.95f,0.35f,5.6f),Teal,bs);
     Cyl("ResortBoatMast",new Vector3(0f,4.4f,0.4f),0.16f,8.4f,WoodD,bs);
     var sail=Box("ResortBoatSail",new Vector3(0f,4.6f,-0.9f),
       new Vector3(0.1f,6.6f,3.4f),Cream,bs);
     sail.transform.localRotation=Quaternion.Euler(0f,0f,4f);
     var jib=Box("ResortBoatJib",new Vector3(0f,3.8f,2f),
       new Vector3(0.1f,5f,2.2f),White,bs);
     jib.transform.localRotation=Quaternion.Euler(0f,0f,-5f); }
   flashGo=Sph("ResortPhotoFlash",Vector3.zero,Vector3.one*0.9f,White,
     transform,true);
   flashGo.transform.position=PhotoSpot+Vector3.up*3.2f;
   flashGo.SetActive(false); }
  static readonly Vector3[] JetCourse={
   new Vector3(528f,0f,-404f),new Vector3(556f,0f,-412f),
   new Vector3(568f,0f,-440f),new Vector3(552f,0f,-472f),
   new Vector3(522f,0f,-470f)};
  // ---- people: ready models only ----
  Person MakePerson(string model,Vector3 pos,float yaw,bool female,int kind){
   var go=new GameObject("ResortPerson_"+model);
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
   peopleRoot=new GameObject("ResortPeople");
   peopleRoot.transform.SetParent(transform,false);
   string[] models={"PedCasual","PedWoman","PedHijab","PedHoodie",
     "PedBusiness","PedHijabGirl","PedGalabeya","PedAbaya"};
   // tourists strolling the boardwalk and the beach path
   for(int i=0;i<1;i++)
     MakePerson(models[i%8],new Vector3(468f,0.75f,
       -428.6f+(i%2)*2.8f),i%2==0?90f:-90f,i%3==0,2);
   for(int i=0;i<1;i++)
     MakePerson(models[(i+3)%8],new Vector3(468f,0.1f,
       -404f-i*16f),i%2==0?0f:180f,i%2==0,1);
   // swimmers bobbing in the shallows
   foreach(var p in new[]{new Vector3(497f,0f,-402f),
       new Vector3(503f,0f,-420f),new Vector3(498f,0f,-454f),
       new Vector3(508f,0f,-462f)})
     MakePerson(models[people.Count%8],p+Vector3.down*0.85f,
       -90f,people.Count%2==0,3);
   // beachgoers by the umbrellas, lifeguard, sunset watchers
   MakePerson("PedWoman",new Vector3(474f,0.1f,-412f),90f,true,0);
   MakePerson("PedHoodie",new Vector3(467.6f,5f,-418f),90f,false,0);
   MakePerson("PedBusiness",new Vector3(528.5f,1.35f,-427.4f),-90f,false,0);
   // restaurant terrace + hotel entrance + gate guard + dock attendant
   MakePerson("PedGalabeya",new Vector3(429f,0.2f,-388f),90f,false,0);
   MakePerson("PedBusiness",new Vector3(404f,0.1f,-449f),0f,false,0);
   MakePerson("PedWorker",new Vector3(378f,0.1f,-423.5f),-90f,false,0);
   MakePerson("PedCasual",new Vector3(499f,0.65f,-441.5f),90f,false,0);
 }
  // (21 ready-model tourists: strolling, swimming, terrace, pier)
  // ---- activities ----
  bool Busy=>Swimming||JetSkiing;
  bool ReadyOnFoot(){
   if(Busy){ Toast("خلّص اللي في إيدك الأول 🏖️"); return false; }
   if(player&&player.Riding){
     Toast("انزل من الموتوسيكل الأول (F) 🏍️"); return false; }
   return true; }
  void LockPlayer(bool on){
   if(!player)return;
   player.enabled=!on;
   if(player.cc)player.cc.enabled=!on;
   if(!on&&player.Rig)player.Rig.Snap(); }
  public bool StartSwim(){
   if(!ReadyOnFoot())return false;
   SwimState="swimming"; swimT=0f; SwimProgress=0f; ringT=0f; camT=0f;
   LockPlayer(true);
   if(player)player.transform.position=SwimStart+Vector3.up*0.2f;
   pillT=0f; UpdatePill(0f);
   Toast("يلا نعوم 🏊 لحد العوامة البرتقالي ونرجع الشاطئ");
   if(AudioManager.I)AudioManager.I.PlayAt(SwimStart,"splash",0.7f,1f);
   RefreshPanel(); return true; }
  void StepSwim(float dt){
   if(!Swimming)return;
   swimT+=dt;
   float u=Mathf.Clamp01(swimT/17f); SwimProgress=u;
   // out to the buoy and back, gentle S-curve, body horizontal
   float leg=u<0.5f?u*2f:(1f-u)*2f;
   float ease=leg*leg*(3f-2f*leg);
   Vector3 p=Vector3.Lerp(SwimStart,SwimBuoy,ease);
   p.z+=Mathf.Sin(u*Mathf.PI*2f)*2.2f;
   float bob=Mathf.Sin(timeAcc*2.6f)*0.14f;
   float heading=u<0.5f?90f:-90f;
   if(player){
     player.transform.position=new Vector3(p.x,0.28f+bob,p.z);
     player.transform.rotation=Quaternion.Euler(72f,heading,
       Mathf.Sin(timeAcc*3.4f)*9f); }
   ringT-=dt;
   if(ringT<=0f){ ringT=0.55f; SpawnRing(p); }
   if(u<1f)return;
   SwimState="idle"; SwimProgress=0f;
   var d=SaveSystem.Data;
   d.stamina=Mathf.Min(100f,d.stamina+60f);
   d.resortSwims++; EconomySystem.AddXp(25); SaveSystem.Save();
   if(player){ player.transform.position=
       new Vector3(480f,0.9f,-414f);
     player.transform.rotation=Quaternion.Euler(0f,-90f,0f); }
   LockPlayer(false);
   if(pill&&!JetSkiing)pill.SetActive(false);
   Toast("عومة حلوة 🏊 نشاطك رجع على الآخر يا كابتن");
   if(AudioManager.I)AudioManager.I.Pickup();
   RefreshPanel(); }
  void SpawnRing(Vector3 p){
   var go=new GameObject("ResortSplashRing");
   go.transform.position=new Vector3(p.x,0.14f,p.z);
   go.transform.localScale=new Vector3(0.45f,1f,0.45f);
   go.AddComponent<MeshFilter>().sharedMesh=
     OjolEgypt.Jobs.JobMarker.AnnulusMesh();
   var rr=go.AddComponent<MeshRenderer>();
   rr.sharedMaterial=Mat(Foam,true);
   rr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   rr.receiveShadows=false;
   rings.Add((go.transform,1.1f)); }
  Vector3 JetRoute(float u){
   // closed Catmull-Rom loop: dock -> course buoys -> dock
   var pts=new List<Vector3>{JetSkiDock};
   pts.AddRange(JetCourse); pts.Add(JetSkiDock);
   int n=pts.Count-1;
   float f=Mathf.Clamp01(u)*n;
   int i=Mathf.Min(n-1,(int)f); float t=f-i;
   Vector3 p0=pts[Mathf.Max(0,i-1)],p1=pts[i],p2=pts[i+1],
     p3=pts[Mathf.Min(n,i+2)];
   return 0.5f*((2f*p1)+(-p0+p2)*t
     +(2f*p0-5f*p1+4f*p2-p3)*t*t
     +(-p0+3f*p1-3f*p2+p3)*t*t*t); }
  public bool StartJetSki(){
   if(!ReadyOnFoot())return false;
   if(!EconomySystem.Spend(JetSkiFare)){
     Toast($"معكش {JetSkiFare} ج.م للجيت سكي 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   JetSkiState="riding"; jetT=0f; JetSkiProgress=0f;
   sprayT=0f; camT=0f; camView=0;
   LockPlayer(true);
   pillT=0f; UpdatePill(0f);
   Toast($"لفة الجيت سكي بدأت 🚤 -{JetSkiFare} ج.م — حوالين العوامات وارجع الرصيف");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  void StepJetSki(float dt){
   if(!JetSkiing)return;
   jetT+=dt; camT+=dt;
   if(camT>6f){ camT=0f; camView=(camView+1)%3; }
   float u=Mathf.Clamp01(jetT/26f); JetSkiProgress=u;
   float e=u*u*(3f-2f*u)*0.15f+u*0.85f;
   Vector3 p=JetRoute(e);
   Vector3 ahead=JetRoute(Mathf.Min(1f,e+0.012f));
   Vector3 dir=ahead-p; dir.y=0f;
   float heading=dir.sqrMagnitude>0.0001f
     ?Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg:90f;
   Vector3 ahead2=JetRoute(Mathf.Min(1f,e+0.05f));
   float turn=Mathf.Clamp((ahead2-p).x*0f
     +Vector3.SignedAngle(dir,ahead2-p,Vector3.up)*0.55f,-26f,26f);
   float bob=Mathf.Sin(timeAcc*5.2f)*0.09f
     +Mathf.Sin(u*Mathf.PI)*0.06f;
   if(jetski){
     jetski.position=new Vector3(p.x,0.3f+bob,p.z);
     jetski.rotation=Quaternion.Euler(
       Mathf.Sin(timeAcc*4.4f)*2.2f,heading,turn); }
   if(player){
     Vector3 seat=new Vector3(p.x,0.42f+bob,p.z)
       +Quaternion.Euler(0f,heading,0f)*new Vector3(0f,0f,-0.55f);
     player.transform.position=seat;
     player.transform.rotation=Quaternion.Euler(20f,heading,turn*0.8f); }
   sprayT-=dt;
   if(sprayT<=0f&&u>0.02f&&u<0.98f){ sprayT=0.2f;
     Vector3 back=p-Quaternion.Euler(0f,heading,0f)
       *new Vector3(0f,0f,1.8f);
     var s=Sph("ResortJetSpray",back+Vector3.up*0.3f,
       new Vector3(0.7f,0.24f,1.2f),new Color(.85f,.95f,.95f),transform);
     s.transform.rotation=Quaternion.Euler(0f,heading,0f);
     spray.Add((s.transform,0.65f));
 }
   if(u<1f)return;
   JetSkiState="idle"; JetSkiProgress=0f;
   var d=SaveSystem.Data;
   d.resortJetski++; EconomySystem.AddXp(40); SaveSystem.Save();
   if(jetski){ jetski.position=JetSkiDock;
     jetski.rotation=Quaternion.Euler(0f,90f,0f); }
   if(player){ player.transform.position=
       new Vector3(499f,1.5f,-441.5f);
     player.transform.rotation=Quaternion.Euler(0f,90f,0f); }
   LockPlayer(false);
   if(pill&&!Swimming)pill.SetActive(false);
   Toast("لفة الجيت سكي خلصت 🚤 المية كانت تحفة يا كابتن");
   if(AudioManager.I)AudioManager.I.Pickup();
   RefreshPanel(); }
  public bool BuySeafood(){
   if(Busy)return false;
   if(!EconomySystem.Spend(SeafoodPrice)){
     Toast($"أكلة السمك بـ{SeafoodPrice} ج.م، فلوسك مش مكفية 🦐");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   var d=SaveSystem.Data;
   d.stamina=Mathf.Min(100f,d.stamina+80f);
   d.mealsEaten++; d.resortSeafood++; SaveSystem.Save();
   Toast($"أكلة سمك على البحر 🦐 -{SeafoodPrice} ج.م ونشاطك رجع");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  public bool TakePhoto(){
   Vector3 pp=player?player.transform.position:Vector3.zero;
   if(Vector3.Distance(pp,Centre)>110f){
     Toast("روح المنتجع الأول عشان تصوّر السياح 📸"); return false; }
   if(photoCooldown>0f){
     Toast("السياح بيظبطوا نفسهم للصورة اللي جاية 📸"); return false; }
   photoCooldown=20f; flashT=0.35f;
   if(flashGo)flashGo.SetActive(true);
   var d=SaveSystem.Data;
   EconomySystem.Earn(PhotoPay,"resort photo");
   EconomySystem.AddXp(15);
   d.resortPhotos++; d.resortEarned+=PhotoPay; SaveSystem.Save();
   Toast($"صوّرت السياح عند الغروب 📸 +{PhotoPay} ج.م • صورك {d.resortPhotos}");
   if(AudioManager.I)AudioManager.I.Pickup();
   RefreshPanel(); return true; }
  public void DebugTick(float sec){
   // step the whole resort in fixed slices (tests + camera proof)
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
     bool on=nearDist<300f||Busy;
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
   StepSwim(dt); StepJetSki(dt);
   UpdatePill(dt);
   // splash rings + jet-ski spray fade/expand
   for(int i=rings.Count-1;i>=0;i--){ var r=rings[i]; r.life-=dt;
     if(r.life<=0f||!r.t){ if(r.t)Destroy(r.t.gameObject);
       rings.RemoveAt(i); continue; }
     float s=0.45f+(1.1f-r.life)*1.15f;
     r.t.localScale=new Vector3(s,1f,s); rings[i]=r; }
   for(int i=spray.Count-1;i>=0;i--){ var r=spray[i]; r.life-=dt;
     if(r.life<=0f||!r.t){ if(r.t)Destroy(r.t.gameObject);
       spray.RemoveAt(i); continue; }
     float s=1f+(0.65f-r.life)*1.3f;
     r.t.localScale=new Vector3(0.7f*s,0.24f,1.2f*s);
     r.t.position+=Vector3.down*dt*0.25f; spray[i]=r; }
   if(!visible)return;
   // waves roll in, buoys bob and blink
   for(int i=0;i<waves.Count;i++){
     var w=waves[i]; if(!w)continue;
     float ph=timeAcc*0.85f+i*0.9f;
     w.localPosition=new Vector3(
       490f+(i/2)*4.5f+Mathf.Sin(ph)*1.7f,0.09f,w.localPosition.z);
     float sc=0.75f+0.45f*(0.5f+0.5f*Mathf.Sin(ph+1.2f));
     w.localScale=new Vector3(0.65f*sc,0.07f,15f); }
   for(int i=0;i<buoys.Count;i++){
     var b=buoys[i]; if(!b)continue;
     b.localPosition=new Vector3(b.localPosition.x,
       Mathf.Sin(timeAcc*1.7f+i*1.3f)*0.16f,b.localPosition.z);
     b.localRotation=Quaternion.Euler(
       Mathf.Sin(timeAcc*1.4f+i)*6f,0f,
       Mathf.Cos(timeAcc*1.2f+i*0.7f)*6f); }
   if(jetski&&!JetSkiing){
     jetski.position=JetSkiDock
       +Vector3.up*(Mathf.Sin(timeAcc*1.8f)*0.07f);
     jetski.rotation=Quaternion.Euler(
       Mathf.Sin(timeAcc*1.5f)*2f,90f,Mathf.Cos(timeAcc*1.3f)*2.5f); }
   foreach(var p in people){
     if(!p.go||!p.go.activeInHierarchy)continue;
     if(p.kind==1){ // stroll along the beach (z), turn at the ends
       float off=Mathf.Sin(timeAcc*0.16f+p.ph)*13f;
       float dir=Mathf.Cos(timeAcc*0.16f+p.ph)>=0f?0f:180f;
       p.go.transform.localPosition=p.home+new Vector3(0f,0f,off);
       p.go.transform.localRotation=Quaternion.Euler(0f,dir,0f); }
     else if(p.kind==2){ // boardwalk stroll (x)
       float off=Mathf.Sin(timeAcc*0.14f+p.ph)*11f;
       float dir=Mathf.Cos(timeAcc*0.14f+p.ph)>=0f?90f:-90f;
       p.go.transform.localPosition=p.home+new Vector3(off,0f,0f);
       p.go.transform.localRotation=Quaternion.Euler(0f,dir,0f); }
     else if(p.kind==3){ // swimmer bobbing, arms-over-water look
       p.go.transform.localPosition=p.home
         +Vector3.up*(Mathf.Sin(timeAcc*2.2f+p.ph)*0.16f);
       p.go.transform.localRotation=Quaternion.Euler(0f,
         p.yaw+Mathf.Sin(timeAcc*0.7f+p.ph)*24f,
         Mathf.Sin(timeAcc*2.2f+p.ph)*5f); }
     else{
       p.go.transform.localPosition=p.home
         +Vector3.up*(Mathf.Abs(Mathf.Sin(timeAcc*1.8f+p.ph))*0.04f);
       p.go.transform.localRotation=Quaternion.Euler(0f,
         p.yaw+Mathf.Sin(timeAcc*0.6f+p.ph)*12f,0f); } } }
  // swim / jet-ski cameras: side chase, front, high orbit
  void LateUpdate(){
   if(!Busy)return;
   var cam=Camera.main; if(!cam)return;
   Vector3 bp=JetSkiing?JetSkiPos
     :(player?player.transform.position:SwimStart);
   float heading=JetSkiing&&jetski?jetski.eulerAngles.y:90f;
   Vector3 fwd=Quaternion.Euler(0f,heading,0f)*Vector3.forward;
   Vector3 right=Quaternion.Euler(0f,heading,0f)*Vector3.right;
   Vector3 eye,look;
   switch(camView%3){
    case 1: eye=bp+fwd*12f+Vector3.up*3.2f+right*2f;
      look=bp+Vector3.up*1.2f; break;
    case 2: { float a=timeAcc*0.22f;
      eye=bp+new Vector3(Mathf.Sin(a)*24f,12f,Mathf.Cos(a)*24f);
      look=bp+Vector3.up*1f; break; }
    default: eye=bp+right*15f+Vector3.up*4.4f-fwd*3f;
      look=bp+Vector3.up*1.2f; break; }
   cam.transform.position=Vector3.Distance(cam.transform.position,eye)>45f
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
   if(Swimming){
     pillTitle.text=ArabicShaper.Shape("🏊 بتعوم في البحر الأحمر");
     pillBody.text=ArabicShaper.Shape(
       (SwimProgress<0.5f?"رايح لحد العوامة البرتقالي"
         :"راجع الشاطئ، قربت توصل")
       +$"\nخلصت {(int)(SwimProgress*100f)}٪ من العومة"); }
   else{
     pillTitle.text=ArabicShaper.Shape("🚤 لفة الجيت سكي");
     pillBody.text=ArabicShaper.Shape(
       $"حوالين العوامات في المية الفيروزي\nخلصت {(int)(JetSkiProgress*100f)}٪ من اللفة"); } }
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
   img.color=new Color(.04f,.20f,.28f,.97f);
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
   pill=new GameObject("HudPill_Resort271");
   pill.transform.SetParent(rootC,false);
   var prt=pill.AddComponent<RectTransform>();
   prt.anchorMin=prt.anchorMax=new Vector2(0f,0.5f);
   prt.pivot=new Vector2(0f,0.5f);
   prt.anchoredPosition=new Vector2(14f,40f);
   prt.sizeDelta=new Vector2(252f,118f);
   var pimg=pill.AddComponent<Image>();
   pimg.sprite=Bootstrap.RoundedSprite; pimg.type=Image.Type.Sliced;
   pimg.color=new Color(.04f,.24f,.32f,.90f); pimg.raycastTarget=false;
   Bootstrap.PanelOutline(pill);
   pillTitle=Bootstrap.Txt(pill.transform,"",20,new Vector2(.5f,1f),
     new Vector2(0f,-24f),new Color(.65f,.95f,.95f));
   pillTitle.name="ResortPillTitle271";
   pillTitle.rectTransform.sizeDelta=new Vector2(240f,32f);
   pillTitle.raycastTarget=false;
   pillBody=Bootstrap.Txt(pill.transform,"",18,new Vector2(.5f,1f),
     new Vector2(0f,-72f),Color.white);
   pillBody.name="ResortPillBody271";
   pillBody.rectTransform.sizeDelta=new Vector2(240f,58f);
   pillBody.lineSpacing=1.15f; pillBody.raycastTarget=false;
   pill.SetActive(false);
   panel=MakePanel(rootC,"ResortPanel271");
   Bootstrap.ArtBanner(panel.transform,"achievements-banner",
     new Vector2(.5f,.5f),new Vector2(0f,282f),new Vector2(744f,88f),
     .95f,.45f);
   var logo=new GameObject("ResortLogo271");
   logo.transform.SetParent(panel.transform,false);
   var lrt=logo.AddComponent<RectTransform>();
   lrt.anchorMin=lrt.anchorMax=new Vector2(.5f,.5f);
   lrt.anchoredPosition=new Vector2(332f,282f);
   lrt.sizeDelta=new Vector2(64f,64f);
   var limg=logo.AddComponent<Image>();
   limg.sprite=Bootstrap.Art("wasselha-logo"); limg.raycastTarget=false;
   titleText=Bootstrap.Txt(panel.transform,"منتجع البحر الأحمر 🏖️",34,
     new Vector2(.5f,.5f),new Vector2(-34f,282f),Bootstrap.BrandCream);
   titleText.name="ResortTitle271";
   titleText.font=Bootstrap.DisplayFont;
   titleText.rectTransform.sizeDelta=new Vector2(600f,52f);
   titleText.raycastTarget=false;
   statsText=Bootstrap.Txt(panel.transform,"",20,new Vector2(.5f,.5f),
     new Vector2(0f,168f),Bootstrap.BrandCream);
   statsText.name="ResortStats271";
   statsText.rectTransform.sizeDelta=new Vector2(736f,128f);
   statsText.lineSpacing=1.15f; statsText.raycastTarget=false;
   var swim=MkBtn(panel.transform,"اعوم في البحر 🏊",
     new Vector2(188f,58f),new Vector2(356f,62f),Teal,
     ()=>{ Close(); StartSwim(); },"ResortSwimBtn271");
   swimBtnText=swim.GetComponentInChildren<Text>();
   var jet=MkBtn(panel.transform,$"لفة جيت سكي 🚤 {JetSkiFare} ج.م",
     new Vector2(-188f,58f),new Vector2(356f,62f),Orange,
     ()=>{ Close(); StartJetSki(); },"ResortJetBtn271");
   jetBtnText=jet.GetComponentInChildren<Text>();
   MkBtn(panel.transform,$"أكلة سمك 🦐 {SeafoodPrice} ج.م",
     new Vector2(188f,-22f),new Vector2(356f,62f),Pink,
     ()=>BuySeafood(),"ResortSeafoodBtn271");
   MkBtn(panel.transform,$"صوّر السياح 📸 +{PhotoPay} ج.م",
     new Vector2(-188f,-22f),new Vector2(356f,62f),Purple,
     ()=>{ Close(); TakePhoto(); },"ResortPhotoBtn271");
   MkBtn(panel.transform,"طلبات المنتجع 🏖️ من الموبايل",
     new Vector2(188f,-102f),new Vector2(356f,62f),Sky,
     ()=>{ Close();
       Toast("طلبات المنتجع في لوحة الطلبات 🏖️ استلم من الفندق والمطعم ووصّل المدينة"); },
     "ResortJobsBtn271");
   MkBtn(panel.transform,"روح للمنتجع 🗺️",
     new Vector2(-188f,-102f),new Vector2(356f,62f),
     Bootstrap.BrandNavySoft,()=>{ Close();
       Toast("المنتجع آخر الطريق الساحلي بعد المتحف 🏖️ شاطئ وجيت سكي وغروب"); },
     "ResortGoBtn271");
   MkBtn(panel.transform,"اقفل ✕",new Vector2(0f,-196f),
     new Vector2(230f,54f),new Color(.62f,.16f,.16f),Close,
     "ResortClose271");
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
   if(titleText)titleText.text=
     ArabicShaper.Shape("منتجع البحر الأحمر 🏖️");
   if(statsText)statsText.text=ArabicShaper.Shape(
     $"شاطئ رملي ومية فيروزي وفندق ومطعم سمك على البحر 🏖️\n"
     +$"عوماتك {d.resortSwims} • لفات جيت سكي {d.resortJetski} • أكلات سمك {d.resortSeafood}\n"
     +$"صور سياح {d.resortPhotos} • طلبات منتجع {d.resortJobs} • كسبت {d.resortEarned} ج.م\n"
     +(Swimming?"إنت بتعوم دلوقتي، رايح لحد العوامة وراجع"
       :JetSkiing?"لفة الجيت سكي شغالة حوالين العوامات"
       :"اختار: عوم، جيت سكي، أكلة سمك أو تصوير سياح"));
   if(swimBtnText)swimBtnText.text=ArabicShaper.Shape(Swimming
     ?$"بتعوم 🏊 {(int)(SwimProgress*100f)}٪":"اعوم في البحر 🏊");
   if(jetBtnText)jetBtnText.text=ArabicShaper.Shape(JetSkiing
     ?$"الجيت سكي شغال 🚤 {(int)(JetSkiProgress*100f)}٪"
     :$"لفة جيت سكي 🚤 {JetSkiFare} ج.م");
   foreach(var b in panel.GetComponentsInChildren<Button>(true)){
     var lbl=b.GetComponentInChildren<Text>(); if(!lbl)continue;
     if(b.name=="ResortSeafoodBtn271")lbl.text=
       ArabicShaper.Shape($"أكلة سمك 🦐 {SeafoodPrice} ج.م");
     else if(b.name=="ResortPhotoBtn271")lbl.text=
       ArabicShaper.Shape($"صوّر السياح 📸 +{PhotoPay} ج.م");
     else if(b.name=="ResortJobsBtn271")lbl.text=
       ArabicShaper.Shape("طلبات المنتجع 🏖️ من الموبايل");
     else if(b.name=="ResortGoBtn271")lbl.text=
       ArabicShaper.Shape("روح للمنتجع 🗺️");
     else if(b.name=="ResortClose271")lbl.text=
       ArabicShaper.Shape("اقفل ✕"); } }
  void Toast(string m){ if(UI.Toast.I)UI.Toast.I.Show(m); }
 }
}
