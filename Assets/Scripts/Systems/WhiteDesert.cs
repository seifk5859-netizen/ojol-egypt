using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player;
using OjolEgypt.City; using OjolEgypt.UI;
namespace OjolEgypt.Systems {
 // p280 HUGE LEAP 86: WHITE DESERT «الصحراء البيضاء».
 // A whole desert district north of the city (centre -110,510):
 // wind-carved chalk formations (mushroom rock, chicken, camel,
 // sphinx, arches, fins) on a white chalk plain, Crystal Mountain
 // glittering with quartz clusters, a Bedouin camp under the stars
 // (tents, fire, telescope, Milky Way, shooting stars), a 4x4
 // safari loop through it all, the Black Desert hills to the west,
 // Bahariya oasis town shops/palms, tourist jobs (JobType.WhiteDesert),
 // marked asphalt parking bays (never sidewalk parking).
 // People/cars are ready models; formations/camp are primitive
 // shells (no licensed models in Assets). Roots sleep when far;
 // static decor combined into merged meshes (LOD).
 [DefaultExecutionOrder(956)]
 public class WhiteDesert : MonoBehaviour {
  public static WhiteDesert I;
  public PlayerController player;
  public static readonly Vector3 Centre=new Vector3(-110f,0f,510f);
  public static readonly Vector3 Gate=new Vector3(-110f,0f,452f);
  public static readonly Vector3 MushroomPos=new Vector3(-195f,0f,548f);
  public static readonly Vector3 CrystalPos=new Vector3(0f,0f,548f);
  public static readonly Vector3 CampPos=new Vector3(-105f,0f,565f);
  public static readonly Vector3 SafariPos=new Vector3(-150f,0f,484f);
  public static readonly Vector3 TeaPos=new Vector3(-172f,0f,448f);
  public static readonly Vector3 PhotoPoint=new Vector3(-182f,0f,534f);
  public const int SafariFare=90, CampFare=60,
    CrystalPrice=30, CrystalSell=80, TeaPrice=20, PhotoPay=90;
  public bool PanelOpen=>panel&&panel.activeSelf;
  public string SafariState{get;private set;}="idle";
  public bool Safariing=>SafariState!="idle";
  public float SafariProgress{get;private set;}
  public string CampState{get;private set;}="idle";
  public bool Camping=>CampState!="idle";
  public float CampProgress{get;private set;}
  public string CrystalState{get;private set;}="idle";
  public bool Crystalling=>CrystalState!="idle";
  public float CrystalProgress{get;private set;}
  public bool Busy=>Safariing||Camping||Crystalling;
  public int Pieces{get;private set;}
  public int ParkedCars{get;private set;}
  public int FormationCount{get;private set;}
  public int CrystalCount{get;private set;}
  public int TentCount{get;private set;}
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
  readonly List<Transform> stars=new List<Transform>();
  readonly List<Transform> sparkles=new List<Transform>();
  GameObject root,staticRoot,peopleRoot,carsRoot;
  GameObject panel,pill,flashGo,safari,flame,shootStar,handCrystal;
  Text statsText,titleText,pillTitle,pillBody,safariBtnText,campBtnText,crystalBtnText;
  float visT,panelT,pillT,photoCooldown,teaCooldown,flashT,timeAcc;
  float rideT,camT,prevDayTime=-1f; int camView; bool visible;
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
   Chalk=new Color(.96f,.93f,.86f), ChalkD=new Color(.88f,.82f,.70f),
   ChalkS=new Color(.80f,.73f,.60f), BlackD=new Color(.20f,.17f,.15f),
   Quartz=new Color(.75f,.92f,1f), Amber=new Color(1f,.72f,.30f),
   Violet=new Color(.72f,.55f,1f), TentC=new Color(.62f,.48f,.34f),
   TentD=new Color(.48f,.36f,.24f), Blue=new Color(.10f,.34f,.72f),
   Green=new Color(.14f,.55f,.34f), Water=new Color(.10f,.55f,.65f);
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
   var g=Box("WdBeam",mid,new Vector3(thick,thick,len),c,parent,glow);
   if(len>0.01f)g.transform.localRotation=
     Quaternion.LookRotation(dir.normalized); }
  void Sign(Transform parent,string text,Vector3 p,float rotY,
      float h,float w)=>CityGenerator.SignText(parent,text,p,rotY,h,w);
  void Point(Vector3 at,string prompt,System.Action use){
   var go=new GameObject("WdInteract");
   go.transform.SetParent(transform,false); go.transform.position=at;
   var ip=go.AddComponent<InteractPoint>();
   ip.prompt=prompt; ip.onUse=use; ip.player=player;
   ip.needsOnFoot=true; }
  void Awake(){ I=this; }
  void Start(){ var rngState=Random.state;
   SaveSystem.EnsureLoaded();
   root=new GameObject("WhiteDesertRoot");
   root.transform.SetParent(transform,false);
   staticRoot=new GameObject("WdStatic");
   staticRoot.transform.SetParent(root.transform,false);
   carsRoot=new GameObject("WdParkedCars");
   carsRoot.transform.SetParent(root.transform,false);
   BuildHighway(); BuildGrounds(); BuildStreet(); BuildFormations();
   BuildCrystalMountain(); BuildCamp(); BuildBlackDesert();
   BuildTown(); BuildParking(); BuildPeople(); BuildTraffic();
   BuildSafari(); BuildStars(); BuildUI();
   StaticCombiner.Combine(staticRoot.transform,"P280WdStatic",
     tr=>tr.name=="SignText"||tr.name=="WdLamp");
   StaticCombiner.Combine(carsRoot.transform,"P280WdCars",tr=>false);
   Point(Gate+new Vector3(0f,0f,6f),"الصحراء البيضاء 🏜️",Open);
   Point(SafariPos,$"سفاري ٤×٤ بين التكوينات ({SafariFare} ج.م) 🚙",
     ()=>StartSafari());
   Point(CampPos+new Vector3(0f,0f,-8f),
     $"ليلة في كامب النجوم ({CampFare} ج.م) ✨",()=>StartCamp());
   Point(CrystalPos+new Vector3(-16f,0f,-14f),
     $"اجمع كريستال من الجبل وبيعه ({CrystalPrice} ج.م) 💎",
     ()=>StartCrystal());
   Point(TeaPos+new Vector3(0f,0f,6f),
     $"اشرب شاي بدوي ({TeaPrice} ج.م) 🍵",()=>BuyTea());
   Point(PhotoPoint,$"صوّر السياح عند صخرة المشروم (+{PhotoPay} ج.م) 📸",
     ()=>TakePhoto());
   SetVisible(false);
   Random.state=rngState; }
  public void SetVisible(bool on){ visible=on;
   if(root)root.SetActive(on);
   if(peopleRoot)peopleRoot.SetActive(on); }
  void BuildHighway(){ var t=staticRoot.transform;
   Box("WdDesertSouth",new Vector3(-110f,-0.3f,398f),
     new Vector3(56f,0.55f,110f),Sand,t);
   Box("WdHighway",new Vector3(-110f,0.06f,398f),
     new Vector3(14f,0.05f,106f),Asphalt,t);
   for(float z=350f;z<448f;z+=8f)
     Box("WdRoadDash",new Vector3(-110f,0.11f,z),
       new Vector3(0.3f,0.02f,3.4f),Cream,t);
   foreach(float dx in new[]{-6.5f,6.5f})
     Box("WdRoadEdge",new Vector3(-110f+dx,0.1f,398f),
       new Vector3(0.3f,0.02f,106f),Gold,t);
   foreach(var (sx,sz,ry) in new[]{(-97f,362f,90f),(-123f,428f,-90f)}){
     Box("WdDirBoard",new Vector3(sx,3.4f,sz),
       new Vector3(0.3f,1.9f,15f),Navy,t,true);
     Sign(t,"الصحراء البيضاء 🏜️",
       new Vector3(sx+(ry>0f?0.22f:-0.22f),3.4f,sz),ry,0.68f,14f);
     Cyl("WdDirPost",new Vector3(sx,1.5f,sz),0.2f,3f,Steel,t); }
   for(int i=0;i<4;i++){ float z=360f+i*26f;
     Cyl("WdRoadLamp",new Vector3(-101.5f,3.6f,z),0.2f,7.2f,Steel,t,true);
     Sph("WdLampGlobe",new Vector3(-101.5f,7.4f,z),
       Vector3.one*0.55f,Glow,t,true); }
   for(int i=0;i<8;i++){
     float z=356f+i*12f, x=i%2==0?-132f:-88f;
     Sph("WdChalkBoulder",new Vector3(x,0.7f,z),
       new Vector3(4f+(i%3)*1.6f,2.2f,3f),i%2==0?Chalk:ChalkD,t); } }
  void BuildGrounds(){ var t=staticRoot.transform;
   // white chalk plain (the whole district floor) with sand drifts
   Box("WdGround",new Vector3(-110f,-0.3f,520f),
     new Vector3(390f,0.55f,250f),new Color(.85f,.77f,.62f),t);
   var rng=new System.Random(280);
   for(int i=0;i<26;i++){
     float x=-290f+(float)rng.NextDouble()*360f;
     float z=470f+(float)rng.NextDouble()*150f;
     var d=Sph("WdSandDrift",new Vector3(x,0.05f,z),
       new Vector3(14f+(float)rng.NextDouble()*22f,1.1f,
         8f+(float)rng.NextDouble()*12f),i%3==0?SandL:Chalk,t);
     d.transform.localRotation=Quaternion.Euler(0f,i*37f,0f); }
   Box("WdPlaza",new Vector3(-110f,0.04f,452f),
     new Vector3(40f,0.08f,22f),Cream,t);
   Color[] bands={Chalk,Gold,Quartz,Terra,Navy};
   for(int i=0;i<5;i++)
     Box("WdPlazaBand",new Vector3(-110f,0.09f,444f+i*4.4f),
       new Vector3(40f,0.02f,0.9f),bands[i],t);
   foreach(float dx in new[]{-10f,10f}){
     Box("WdGatePost",new Vector3(-110f+dx,4.5f,456f),
       new Vector3(2.6f,9f,2.6f),Chalk,t,false,true);
     Box("WdGateCap",new Vector3(-110f+dx,9.3f,456f),
       new Vector3(3.2f,0.6f,3.2f),Navy,t);
     Sph("WdGateLamp",new Vector3(-110f+dx,10f,456f),
       Vector3.one*0.8f,Glow,t,true); }
   Box("WdGateBoard",new Vector3(-110f,10.8f,456f),
     new Vector3(23f,2.8f,0.7f),Navy,t);
   Box("WdGateTrim",new Vector3(-110f,12.35f,456f),
     new Vector3(23.6f,0.3f,0.9f),Gold,t,true);
   Sign(t,"الصحراء البيضاء 🏜️",new Vector3(-110f,10.8f,455.58f),
     180f,1.35f,21f);
   Sign(t,"الصحراء البيضاء 🏜️",new Vector3(-110f,10.8f,456.42f),
     0f,1.35f,21f); }
  void BuildStreet(){ var t=staticRoot.transform;
   Box("WdMainRoad",new Vector3(-110f,0.06f,462f),
     new Vector3(300f,0.05f,12f),Asphalt,t);
   for(float x=-252f;x<36f;x+=8f)
     Box("WdRoadDash",new Vector3(x,0.11f,462f),
       new Vector3(3.4f,0.02f,0.3f),Cream,t);
   foreach(float dz in new[]{-5.5f,5.5f})
     Box("WdRoadEdge",new Vector3(-110f,0.1f,462f+dz),
       new Vector3(300f,0.02f,0.3f),Gold,t);
   // stone sidewalks (people only — cars never park here)
   foreach(float dz in new[]{-8.5f,8.5f})
     Box("WdSidewalk",new Vector3(-110f,0.12f,462f+dz),
       new Vector3(300f,0.16f,4.6f),Stone,t);
   for(int i=0;i<11;i++){ float x=-240f+i*26f;
     Cyl("WdStreetLamp",new Vector3(x,3.4f,470.5f),0.18f,6.8f,Steel,t,true);
     Sph("WdLampGlobe",new Vector3(x,7f,470.5f),
       Vector3.one*0.5f,Glow,t,true); }
   // safari track: packed-sand loop north into the formations
   foreach(var (a,b) in SafariTrack()){
     var mid=(a+b)*0.5f; var dir=b-a;
     var seg=Box("WdSafariTrack",mid+Vector3.up*0.07f,
       new Vector3(5.5f,0.1f,dir.magnitude),SandD,t);
     seg.transform.localRotation=Quaternion.Euler(0f,
       Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg,0f); } }
  static (Vector3,Vector3)[] SafariTrack()=>new[]{
   (new Vector3(-150f,0f,484f),new Vector3(-172f,0f,522f)),
   (new Vector3(-172f,0f,522f),new Vector3(-210f,0f,558f)),
   (new Vector3(-210f,0f,558f),new Vector3(-160f,0f,588f)),
   (new Vector3(-160f,0f,588f),new Vector3(-105f,0f,582f)),
   (new Vector3(-105f,0f,582f),new Vector3(-30f,0f,566f)),
   (new Vector3(-30f,0f,566f),new Vector3(-52f,0f,516f)),
   (new Vector3(-52f,0f,516f),new Vector3(-110f,0f,492f)),
   (new Vector3(-110f,0f,492f),new Vector3(-150f,0f,484f))};
  void Palm(Vector3 p,float h,int seed){
   var t=staticRoot.transform;
   float lean=Mathf.Sin(seed*2.3f)*0.10f;
   Beam(t,p,p+new Vector3(lean*h,h,Mathf.Cos(seed)*0.4f),0.42f,WoodD);
   var top=p+new Vector3(lean*h,h,Mathf.Cos(seed)*0.4f);
   for(int i=0;i<7;i++){
     float a=i/7f*Mathf.PI*2f+seed;
     var end=top+new Vector3(Mathf.Cos(a)*3.6f,-1.1f,Mathf.Sin(a)*3.6f);
     Beam(t,top,end,0.30f,i%2==0?PalmG:PalmD);
     Sph("WdPalmFrond",end,new Vector3(1.7f,0.45f,1.7f),
       i%2==0?PalmG:PalmD,t); }
   Sph("WdDates",top+Vector3.down*0.7f,Vector3.one*0.85f,Orange,t); }
  // ---- wind-carved chalk formations ----
  void ChalkStack(Vector3 p,float h,float r,int seed,Color c){
   var t=staticRoot.transform; FormationCount++;
   int layers=4+(seed%3);
   for(int i=0;i<layers;i++){
     float u=i/(float)layers;
     float rr=r*(1f-u*0.45f)*(1f+Mathf.Sin(seed+i*2.1f)*0.16f);
     float y=h*(u+0.5f/layers);
     var s=Sph("WdFormation",p+new Vector3(
       Mathf.Sin(seed*3f+i)*r*0.14f,y,Mathf.Cos(seed+i*1.7f)*r*0.14f),
       new Vector3(rr*2f,h/layers*1.18f,rr*1.7f),
       i%2==0?c:ChalkD,t);
     s.transform.localRotation=Quaternion.Euler(0f,seed*29f+i*17f,0f); }
   Sph("WdFormationBase",p+Vector3.up*0.5f,
     new Vector3(r*2.7f,1.6f,r*2.3f),ChalkS,t); }
  void BuildFormations(){ var t=staticRoot.transform;
   // the famous mushroom rock: narrow stem, huge flat cap
   var m=MushroomPos; FormationCount++;
   Cyl("WdMushroomStem",m+new Vector3(0f,3.2f,0f),3.4f,6.4f,ChalkD,t);
   Cyl("WdMushroomStem2",m+new Vector3(0.4f,7.6f,0f),2.6f,3.2f,Chalk,t);
   var cap=Sph("WdMushroomCap",m+new Vector3(0f,10.2f,0f),
     new Vector3(17f,5.2f,15f),Chalk,t);
   cap.transform.localRotation=Quaternion.Euler(2f,18f,-3f);
   Sph("WdMushroomCapTop",m+new Vector3(-1f,12.2f,0f),
     new Vector3(10f,3.4f,9f),White,t);
   Sph("WdMushroomBase",m+Vector3.up*0.5f,
     new Vector3(11f,1.8f,10f),ChalkS,t);
   Box("WdMushroomSign",m+new Vector3(9f,2.6f,-9f),
     new Vector3(11f,1.7f,0.35f),Navy,t);
   Sign(t,"صخرة المشروم 🍄",m+new Vector3(9f,2.6f,-9.25f),0f,0.8f,10.4f);
   Sign(t,"صخرة المشروم 🍄",m+new Vector3(9f,2.6f,-8.75f),180f,0.8f,10.4f);
   Cyl("WdMushroomSignPost",m+new Vector3(9f,1f,-9f),0.18f,2f,Steel,t);
   // chicken rock, camel, sphinx-ish, rabbit: stacked chalk blobs
   ChalkStack(new Vector3(-232f,0f,578f),11f,4.6f,3,Chalk);   // chicken body
   Sph("WdChickenHead",new Vector3(-228f,12.6f,576f),
     new Vector3(4.4f,4.8f,4.2f),Chalk,t);
   Box("WdChickenBeak",new Vector3(-224.6f,12.2f,576f),
     new Vector3(2.6f,1.1f,1.4f),ChalkD,t);
   ChalkStack(new Vector3(-160f,0f,596f),9f,5.6f,7,Chalk);    // camel body
   Beam(t,new Vector3(-155f,8f,596f),new Vector3(-150f,13.5f,596f),1.9f,Chalk);
   Sph("WdCamelHead",new Vector3(-149f,14.2f,596f),
     new Vector3(3.6f,2.6f,2.4f),Chalk,t);
   Sph("WdCamelHump",new Vector3(-162f,10.4f,596f),
     new Vector3(5f,3.6f,4.4f),ChalkD,t);
   ChalkStack(new Vector3(-248f,0f,522f),8f,6.4f,11,ChalkD);  // sphinx
   Sph("WdSphinxHead",new Vector3(-242f,10.6f,522f),
     new Vector3(4.6f,5.4f,4.4f),Chalk,t);
   ChalkStack(new Vector3(-128f,0f,606f),7f,3.4f,13,Chalk);   // rabbit
   foreach(float dx in new[]{-1.1f,1.1f}){
     var ear=Sph("WdRabbitEar",new Vector3(-128f+dx,10.6f,606f),
       new Vector3(1.1f,5.6f,1.6f),Chalk,t);
     ear.transform.localRotation=Quaternion.Euler(0f,0f,dx*7f); }
   // arches + fins + towers scattered over the plain
   foreach(var (p,ry) in new[]{(new Vector3(-214f,0f,508f),24f),
       (new Vector3(-70f,0f,598f),-32f),(new Vector3(-262f,0f,556f),58f)}){
     FormationCount++;
     var g=new GameObject("WdArch"); g.transform.SetParent(t,false);
     g.transform.localPosition=p;
     g.transform.localRotation=Quaternion.Euler(0f,ry,0f);
     foreach(float dx in new[]{-5.2f,5.2f})
       Sph("WdArchLeg",new Vector3(dx,4.6f,0f),
         new Vector3(4.6f,10.4f,4.2f),Chalk,g.transform);
     var top=Sph("WdArchTop",new Vector3(0f,10.6f,0f),
       new Vector3(16.5f,4.4f,4.8f),Chalk,g.transform);
     top.transform.localRotation=Quaternion.Euler(0f,0f,2f); }
   var rng=new System.Random(281);
   for(int i=0;i<16;i++){
     float x=-272f+(float)rng.NextDouble()*300f;
     float z=492f+(float)rng.NextDouble()*122f;
     if(Vector3.Distance(new Vector3(x,0f,z),CampPos)<34f)continue;
     if(Vector3.Distance(new Vector3(x,0f,z),MushroomPos)<24f)continue;
     if(Vector3.Distance(new Vector3(x,0f,z),CrystalPos)<40f)continue;
     if(i%3==0){ // thin wind fin
       FormationCount++;
       var fin=Box("WdChalkFin",new Vector3(x,4.6f,z),
         new Vector3(11f+(float)rng.NextDouble()*8f,
           8f+(float)rng.NextDouble()*6f,1.7f),
         i%2==0?Chalk:ChalkD,t);
       fin.transform.localRotation=Quaternion.Euler(
         (float)rng.NextDouble()*6f-3f,(float)rng.NextDouble()*180f,
         (float)rng.NextDouble()*8f-4f); }
     else ChalkStack(new Vector3(x,0f,z),
       6f+(float)rng.NextDouble()*10f,
       3f+(float)rng.NextDouble()*3.6f,i+20,
       i%2==0?Chalk:White); }
   // chalk pebble field
   for(int i=0;i<40;i++){
     float x=-280f+(float)rng.NextDouble()*330f;
     float z=478f+(float)rng.NextDouble()*140f;
     Sph("WdChalkPebble",new Vector3(x,0.35f,z),
       new Vector3(1.2f+(float)rng.NextDouble()*2.2f,0.9f,
         1.1f+(float)rng.NextDouble()*1.8f),
       i%2==0?Chalk:ChalkS,t); } }
  // ---- Crystal Mountain: quartz clusters that glitter ----
  void CrystalCluster(Vector3 p,float s,int seed,Transform parent){
   Color[] cols={Quartz,Amber,Violet,White};
   for(int i=0;i<5;i++){
     float a=i/5f*Mathf.PI*2f+seed;
     var c=Box("WdCrystal",p+new Vector3(Mathf.Cos(a)*s*0.5f,
       s*(0.7f+(i%3)*0.35f),Mathf.Sin(a)*s*0.5f),
       new Vector3(s*0.42f,s*(1.5f+(i%3)*0.7f),s*0.42f),
       cols[(i+seed)%4],parent,true);
     c.transform.localRotation=Quaternion.Euler(
       Mathf.Sin(a)*22f,seed*31f+i*24f,Mathf.Cos(a)*22f);
     CrystalCount++; } }
  void BuildCrystalMountain(){ var t=staticRoot.transform; var c=CrystalPos;
   // brown rocky hill, crystal veins all over it
   Sph("WdCrystalHill",c+new Vector3(0f,1f,0f),
     new Vector3(62f,15f,50f),RockD,t);
   Sph("WdCrystalHill2",c+new Vector3(-8f,6f,2f),
     new Vector3(40f,15f,34f),Rock,t);
   Sph("WdCrystalPeak",c+new Vector3(2f,12f,0f),
     new Vector3(23f,12f,20f),RockD,t);
   for(int i=0;i<12;i++){ // angular rock slabs break the smooth bun
     float a=i/12f*Mathf.PI*2f+0.4f;
     var slab=Box("WdCrystalSlab",c+new Vector3(Mathf.Cos(a)*20f,
       4.5f+(i%3)*2.6f,Mathf.Sin(a)*16f),
       new Vector3(11f,6.5f,7f),i%2==0?Rock:RockD,t);
     slab.transform.localRotation=Quaternion.Euler(
       (i%3-1)*14f,a*Mathf.Rad2Deg,(i%4-1.5f)*10f); }
   Box("WdCrystalSign",c+new Vector3(-20f,3f,-20f),
     new Vector3(13f,1.9f,0.35f),Navy,t);
   Sign(t,"جبل الكريستال 💎",c+new Vector3(-20f,3f,-20.25f),0f,0.85f,12.4f);
   Sign(t,"جبل الكريستال 💎",c+new Vector3(-20f,3f,-19.75f),180f,0.85f,12.4f);
   Cyl("WdCrystalSignPost",c+new Vector3(-20f,1.2f,-20f),0.18f,2.4f,Steel,t);
   var rng=new System.Random(282);
   for(int i=0;i<17;i++){
     // bias clusters to the south/west face players approach from
     float a=Mathf.PI*(0.85f+(float)rng.NextDouble()*1.15f);
     float rr=8f+(float)rng.NextDouble()*19f;
     float y=Mathf.Max(0.4f,16.5f-rr*0.55f);
     CrystalCluster(c+new Vector3(Mathf.Cos(a)*rr,y,Mathf.Sin(a)*rr*0.8f),
       1.6f+(float)rng.NextDouble()*1.4f,i,t); }
   CrystalCluster(c+new Vector3(2f,18.6f,0f),2.6f,31,t); // summit crown
   CrystalCluster(c+new Vector3(-17f,0.2f,-16f),1.8f,32,t);
   CrystalCluster(c+new Vector3(19f,0.2f,-13f),1.5f,33,t);
   // animated sparkles above the veins
   for(int i=0;i<10;i++){
     float a=i/10f*Mathf.PI*2f;
     var s=Sph("WdSparkle",c+new Vector3(Mathf.Cos(a)*17f,
       9f+(i%4)*3.4f,Mathf.Sin(a)*14f),Vector3.one*0.55f,
       i%2==0?Quartz:Amber,root.transform,true);
     sparkles.Add(s.transform); }
   AddLamp(c+new Vector3(-14f,7f,-16f),new Color(.7f,.9f,1f),13f,40f); }
  // ---- Bedouin camp under the stars ----
  void Tent(Vector3 p,float ry,Color c){
   var t=staticRoot.transform; TentCount++;
   var g=new GameObject("WdTent"); g.transform.SetParent(t,false);
   g.transform.localPosition=p;
   g.transform.localRotation=Quaternion.Euler(0f,ry,0f);
   foreach(float s in new[]{-1f,1f}){
     var roof=Box("WdTentRoof",new Vector3(s*1.95f,3.1f,0f),
       new Vector3(5.2f,0.28f,8.6f),c,g.transform);
     roof.transform.localRotation=Quaternion.Euler(0f,0f,s*44f);
     Box("WdTentWall",new Vector3(s*3.7f,1.15f,0f),
       new Vector3(0.28f,2.3f,8.6f),TentD,g.transform); }
   Box("WdTentBack",new Vector3(0f,2f,-4.2f),
     new Vector3(7.6f,4f,0.3f),TentD,g.transform);
   Box("WdTentDoor",new Vector3(0f,1.7f,4.25f),
     new Vector3(2.4f,3.4f,0.25f),Dark,g.transform);
   Beam(g.transform,new Vector3(0f,4.9f,-4.6f),
     new Vector3(0f,4.9f,4.6f),0.22f,WoodD);
   foreach(float dx in new[]{-3.6f,3.6f}) foreach(float dz in new[]{-4f,4f})
     Cyl("WdTentPole",new Vector3(dx,1.5f,dz),0.16f,3f,WoodD,g.transform);
   Box("WdTentRug",new Vector3(0f,0.12f,6.2f),
     new Vector3(4.6f,0.14f,3.2f),Red,g.transform);
   Sph("WdTentLantern",new Vector3(2.8f,1.1f,5.6f),
     Vector3.one*0.5f,Glow,g.transform,true); }
  void BuildCamp(){ var t=staticRoot.transform; var c=CampPos;
   var rug=Cyl("WdCampGround",c+new Vector3(0f,0.06f,0f),1f,0.12f,SandL,t);
   rug.transform.localScale=new Vector3(56f,0.06f,44f);
   Box("WdCampSign",c+new Vector3(-21f,2.7f,-14f),
     new Vector3(12f,1.7f,0.35f),Navy,t);
   Sign(t,"كامب النجوم ✨",c+new Vector3(-21f,2.7f,-14.25f),0f,0.78f,11.4f);
   Sign(t,"كامب النجوم ✨",c+new Vector3(-21f,2.7f,-13.75f),180f,0.78f,11.4f);
   Cyl("WdCampSignPost",c+new Vector3(-21f,1.1f,-14f),0.18f,2.2f,Steel,t);
   Tent(c+new Vector3(-17f,0f,-6f),24f,TentC);
   Tent(c+new Vector3(17f,0f,-6f),-24f,Terra);
   Tent(c+new Vector3(-19f,0f,11f),58f,Teal);
   Tent(c+new Vector3(19f,0f,11f),-58f,TentD);
   Tent(c+new Vector3(0f,0f,17f),180f,TentC);
   // campfire ring with animated flame
   for(int i=0;i<9;i++){
     float a=i/9f*Mathf.PI*2f;
     Sph("WdFireStone",c+new Vector3(Mathf.Cos(a)*2.3f,0.45f,
       Mathf.Sin(a)*2.3f),Vector3.one*0.95f,ChalkS,t); }
   foreach(float ry in new[]{18f,78f,138f}){
     var log=Cyl("WdFireLog",c+new Vector3(0f,0.45f,0f),0.5f,3.4f,WoodD,t);
     log.transform.localRotation=Quaternion.Euler(90f,ry,0f); }
   flame=Sph("WdFlame",c+new Vector3(0f,1.7f,0f),
     new Vector3(1.7f,3.2f,1.7f),Orange,root.transform,true);
   Sph("WdFlameCore",c+new Vector3(0f,1.3f,0f),
     new Vector3(0.95f,2f,0.95f),Glow,root.transform,true);
   // seating rugs + cushions + tea kettle around the fire
   Color[] rugCols={Red,Blue,Terra,Teal};
   for(int i=0;i<4;i++){
     float a=i/4f*Mathf.PI*2f+0.4f;
     var p=c+new Vector3(Mathf.Cos(a)*6.4f,0.14f,Mathf.Sin(a)*6.4f);
     var r=Box("WdCampRug",p,new Vector3(5.6f,0.16f,3.6f),rugCols[i],t);
     r.transform.localRotation=Quaternion.Euler(0f,-a*Mathf.Rad2Deg,0f);
     Box("WdCampCushion",p+Vector3.up*0.45f,
       new Vector3(1.5f,0.7f,1.5f),Cream,t); }
   Cyl("WdKettle",c+new Vector3(3.4f,0.7f,1.6f),1.1f,1.4f,Steel,t,true);
   // telescope on a tripod, aimed at the sky
   var tp=c+new Vector3(9f,0f,-11f);
   Beam(t,tp+Vector3.up*2.4f,tp+new Vector3(2.6f,5.4f,-1.6f),0.85f,Navy);
   Beam(t,tp+new Vector3(2.6f,5.4f,-1.6f),
     tp+new Vector3(3.4f,6.3f,-2.1f),0.62f,Gold,true);
   foreach(float a in new[]{0f,2.1f,4.2f})
     Beam(t,tp+Vector3.up*2.3f,
       tp+new Vector3(Mathf.Cos(a)*1.9f,0f,Mathf.Sin(a)*1.9f),0.18f,Steel);
   // lantern string over the camp
   for(int i=0;i<9;i++){
     float u=i/8f;
     var p=Vector3.Lerp(c+new Vector3(-20f,6.4f,-13f),
       c+new Vector3(20f,6.4f,-13f),u);
     p.y-=Mathf.Sin(u*Mathf.PI)*1.5f;
     Sph("WdCampLantern",p,Vector3.one*0.55f,
       i%2==0?Glow:Amber,t,true); }
   AddLamp(c+new Vector3(0f,4.5f,0f),new Color(1f,.72f,.4f),16f,42f); }
  void BuildBlackDesert(){ var t=staticRoot.transform;
   // dark volcanic hills west — the famous contrast before the white
   var rng=new System.Random(283);
   for(int i=0;i<9;i++){
     float x=-286f+(float)rng.NextDouble()*36f;
     float z=486f+i*15f+(float)rng.NextDouble()*8f;
     float h=9f+(float)rng.NextDouble()*13f;
     Sph("WdBlackHill",new Vector3(x,h*0.32f,z),
       new Vector3(20f+(float)rng.NextDouble()*14f,h,
         17f+(float)rng.NextDouble()*10f),i%2==0?BlackD:RockD,t);
     Sph("WdBlackCap",new Vector3(x,h*0.72f,z),
       new Vector3(9f,h*0.55f,8f),BlackD,t); }
   Box("WdBlackSign",new Vector3(-252f,2.8f,486f),
     new Vector3(13f,1.8f,0.35f),Dark,t);
   Sign(t,"الصحراء السوداء 🌋",new Vector3(-252f,2.8f,485.75f),0f,0.8f,12.4f);
   Sign(t,"الصحراء السوداء 🌋",new Vector3(-252f,2.8f,486.25f),180f,0.8f,12.4f);
   Cyl("WdBlackSignPost",new Vector3(-252f,1.1f,486f),0.18f,2.2f,Steel,t); }
  // ---- Bahariya oasis town (south side of main street) ----
  void Shop(Vector3 c,string name,Color wall,Color trim){
   var t=staticRoot.transform; ShopCount++;
   Box("WdShop",c+new Vector3(0f,3.4f,0f),
     new Vector3(15f,6.8f,11f),wall,t,false,true);
   Box("WdShopRoof",c+new Vector3(0f,7.1f,0f),
     new Vector3(16f,0.6f,12f),trim,t);
   Box("WdShopGlass",c+new Vector3(0f,2.2f,5.6f),
     new Vector3(11f,3.4f,0.25f),Glass,t);
   Box("WdShopAwning",c+new Vector3(0f,4.6f,6.8f),
     new Vector3(13f,0.3f,3f),trim,t);
   Box("WdShopSignBoard",c+new Vector3(0f,6f,5.7f),
     new Vector3(13.4f,1.5f,0.3f),Navy,t);
   Sign(t,name,c+new Vector3(0f,6f,5.92f),180f,0.85f,12.6f);
   for(int i=0;i<3;i++)
     Box("WdShopWindow",c+new Vector3(-4.6f+i*4.6f,5f,5.6f),
       new Vector3(2f,1.8f,0.2f),Glow,t,true); }
  void BuildTown(){
   Shop(new Vector3(-222f,0f,448f),"بيت ضيافة الواحة",Cream,Teal);
   Shop(new Vector3(-202f,0f,448f),"هدايا الصحراء",White,Terra);
   Shop(new Vector3(-182f,0f,448f),"قهوة البدوي",SandL,Red);
   Shop(new Vector3(-172f,0f,448f),"شاي الصحراء",Cream,Gold);
   Shop(new Vector3(-72f,0f,448f),"معدات السفاري",White,PalmD);
   Shop(new Vector3(-52f,0f,448f),"كريستال وهدايا",SandL,Blue);
   Shop(new Vector3(-32f,0f,448f),"فندق البحرية",Cream,Orange);
   // oasis palm grove + hot spring behind the shops
   for(int i=0;i<10;i++)
     Palm(new Vector3(-238f+i*23f+(i%3)*4f,0f,432f-(i%2)*7f),
       7f+(i%3),40+i);
   var pool=Cyl("WdHotSpring",new Vector3(-140f,0.22f,428f),1f,0.44f,Water,
     staticRoot.transform,true);
   pool.transform.localScale=new Vector3(24f,0.22f,15f);
   Box("WdSpringSign",new Vector3(-140f,2.6f,438f),
     new Vector3(11f,1.6f,0.35f),Teal,staticRoot.transform);
   Sign(staticRoot.transform,"عين البحرية السخنة 💧",
     new Vector3(-140f,2.6f,438.25f),180f,0.72f,10.4f); }
  void BuildParking(){ var t=staticRoot.transform;
   // marked asphalt bays north of the sidewalk, split by the highway
   foreach(var (cx,w) in new[]{(-196f,110f),(-38f,96f)}){
     Box("WdParkingApron",new Vector3(cx,0.055f,478f),
       new Vector3(w,0.05f,8f),Asphalt,t);
     for(float x=cx-w/2f+2f;x<cx+w/2f;x+=7.3f)
       Box("WdBayLine",new Vector3(x,0.1f,478f),
         new Vector3(0.25f,0.02f,7.6f),Cream,t); }
   Box("WdParkingSignBoard",new Vector3(-148f,3.2f,482f),
     new Vector3(14f,1.7f,0.3f),Gold,t,true);
   Sign(t,"موقف الصحراء البيضاء",new Vector3(-148f,3.2f,481.65f),
     0f,0.65f,13f);
   Cyl("WdParkingSignPost",new Vector3(-148f,1.5f,482f),0.18f,3f,Steel,t);
   string[] models={"CarSUV","Taxi","CarSedan","Microbus",
     "CarHatch","CarSUV","Taxi","CarSedan"};
   float[] xs={-238f,-222f,-206f,-190f,-66f,-50f,-34f,-18f};
   for(int i=0;i<models.Length;i++){
     var prefab=Resources.Load<GameObject>("Models/"+models[i]);
     if(!prefab) continue;
     var go=Object.Instantiate(prefab,carsRoot.transform);
     go.name="WdParkedCar_"+models[i];
     var pos=new Vector3(xs[i],0f,478f);
     go.transform.localPosition=pos;
     go.transform.rotation=Quaternion.Euler(-90f,0f,0f);
     go.transform.localScale=Vector3.one*100f;
     foreach(var col in go.GetComponentsInChildren<Collider>()) Destroy(col);
     ParkedCarPositions.Add(pos); ParkedCars++; } }
  Person MakePerson(string model,Vector3 pos,float yaw,bool female,int kind){
   var go=new GameObject("WdPerson_"+model);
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
   peopleRoot=new GameObject("WdPeople");
   peopleRoot.transform.SetParent(transform,false);
   string[] models={"PedCasual","PedWoman","PedHijab","PedHoodie",
     "PedBusiness","PedHijabGirl","PedGalabeya","PedAbaya"};
   for(int i=0;i<5;i++) // main-street strollers (walk the x axis)
     MakePerson(models[i%8],new Vector3(-220f+i*46f,0.2f,470.5f),
       i%2==0?90f:-90f,i%3==0,1);
   MakePerson("PedWoman",new Vector3(-186f,0.2f,536f),0f,true,0);
   MakePerson("PedCasual",new Vector3(-178f,0.2f,536f),0f,false,0);
   MakePerson("PedGalabeya",new Vector3(-105f,0.2f,558f),180f,false,2);
   MakePerson("PedHijab",new Vector3(-172f,0.2f,455f),0f,true,0);
   MakePerson("PedCasual",new Vector3(-150f,0.2f,480f),0f,false,0);
   MakePerson("PedWoman",new Vector3(-18f,0.2f,532f),0f,true,0);
   MakePerson("PedHijabGirl",new Vector3(-96f,0.2f,574f),180f,true,0); }
  void BuildTraffic(){
   string[] models={"Taxi","CarSUV","CarSedan","Microbus"};
   for(int i=0;i<4;i++){
     var prefab=Resources.Load<GameObject>("Models/"+models[i]);
     if(!prefab)continue;
     var holder=new GameObject("WdTrafficCar_"+models[i]);
     holder.transform.SetParent(root.transform,false);
     float lane=i%2==0?465f:459f;
     float x=-240f+i*66f;
     holder.transform.localPosition=new Vector3(x,0f,lane);
     holder.transform.localRotation=
       Quaternion.Euler(0f,i%2==0?90f:-90f,0f);
     var go=Object.Instantiate(prefab,holder.transform);
     go.transform.localPosition=Vector3.zero;
     go.transform.localRotation=Quaternion.Euler(-90f,0f,0f);
     go.transform.localScale=Vector3.one*100f;
     foreach(var col in go.GetComponentsInChildren<Collider>()) Destroy(col);
     traffic.Add((holder.transform,(i%2==0?1f:-1f)*(8f+i*1.5f),lane)); } }
  // ---- safari 4x4: ready SUV model + roof rack/tent shell ----
  void BuildSafari(){
   safari=new GameObject("WdSafari");
   safari.transform.SetParent(root.transform,false);
   safari.transform.localPosition=SafariPos;
   safari.transform.localRotation=Quaternion.Euler(0f,-32f,0f);
   var prefab=Resources.Load<GameObject>("Models/CarSUV");
   if(prefab){
     var go=Object.Instantiate(prefab,safari.transform);
     go.name="WdSafariSUV";
     go.transform.localPosition=Vector3.zero;
     go.transform.localRotation=Quaternion.Euler(-90f,0f,0f);
     go.transform.localScale=Vector3.one*100f;
     foreach(var col in go.GetComponentsInChildren<Collider>()) Destroy(col); }
   var tr=safari.transform;
   Box("WdSafariRack",new Vector3(0f,2.35f,0f),
     new Vector3(1.9f,0.22f,3.4f),Dark,tr);
   Box("WdSafariTent",new Vector3(0f,2.85f,-0.4f),
     new Vector3(1.7f,0.8f,2.6f),TentC,tr);
   Box("WdSafariBox",new Vector3(0f,2.75f,1.35f),
     new Vector3(1.5f,0.6f,0.9f),Orange,tr,true);
   foreach(float dx in new[]{-0.85f,0.85f})
     Sph("WdSafariLamp",new Vector3(dx,1.5f,2.35f),
       Vector3.one*0.42f,Glow,tr,true);
   Box("WdSafariSign",new Vector3(0f,1.15f,-2.42f),
     new Vector3(1.7f,0.62f,0.1f),Navy,tr);
   Sign(tr,"سفاري 🏜️",new Vector3(0f,1.15f,-2.5f),0f,0.42f,1.6f); }
  void BuildStars(){
   // star dome + Milky Way band over the camp (twinkle in Tick)
   var rng=new System.Random(284);
   for(int i=0;i<70;i++){
     float a=(float)rng.NextDouble()*Mathf.PI*2f;
     float r=55f+(float)rng.NextDouble()*115f;
     float y=40f+(float)rng.NextDouble()*58f;
     var s=Sph("WdStar",CampPos+new Vector3(Mathf.Cos(a)*r,y,
       Mathf.Sin(a)*r),Vector3.one*(1.1f+(float)rng.NextDouble()*1.3f),
       i%5==0?Amber:White,root.transform,true);
     stars.Add(s.transform); }
   for(int i=0;i<34;i++){ // milky way diagonal band
     float u=i/33f;
     var p=CampPos+new Vector3(-150f+u*300f,86f+u*46f
       +Mathf.Sin(u*9f)*7f,-40f+u*70f);
     var s=Sph("WdMilkyWay",p,Vector3.one*1.25f,Quartz,
       root.transform,true);
     stars.Add(s.transform); }
   shootStar=Sph("WdShootingStar",CampPos+new Vector3(-90f,96f,0f),
     new Vector3(4.6f,0.5f,0.5f),White,root.transform,true);
   shootStar.SetActive(false); }
  void AddLamp(Vector3 at,Color col,float intensity,float range){
   var go=new GameObject("WdLamp");
   go.transform.SetParent(root.transform,false);
   go.transform.position=at;
   var li=go.AddComponent<Light>(); li.type=LightType.Point;
   li.color=col; li.intensity=intensity; li.range=range;
   lamps.Add(li); }
  // ---- activities ----
  bool ReadyOnFoot(){
   if(Busy){ Toast("استنى النشاط اللي شغال يخلص الأول 🏜️"); return false; }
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
  // safari loop: track waypoints, smoothed with corner cutting
  static readonly Vector3[] SafariRoute={
   new Vector3(-150f,0f,484f),new Vector3(-172f,0f,522f),
   new Vector3(-210f,0f,558f),new Vector3(-160f,0f,588f),
   new Vector3(-105f,0f,582f),new Vector3(-30f,0f,566f),
   new Vector3(-52f,0f,516f),new Vector3(-110f,0f,492f),
   new Vector3(-150f,0f,484f)};
  Vector3 SafariAt(float u,out float yaw){
   float total=0f; var lens=new float[SafariRoute.Length-1];
   for(int i=0;i<lens.Length;i++){
     lens[i]=Vector3.Distance(SafariRoute[i],SafariRoute[i+1]);
     total+=lens[i]; }
   float d=u*total;
   for(int i=0;i<lens.Length;i++){
     if(d<=lens[i]||i==lens.Length-1){
       float v=lens[i]>0f?d/lens[i]:0f;
       var p=Vector3.Lerp(SafariRoute[i],SafariRoute[i+1],v);
       var dir=SafariRoute[i+1]-SafariRoute[i];
       yaw=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
       return p; }
     d-=lens[i]; }
   yaw=0f; return SafariRoute[0]; }
  public bool StartSafari(){
   if(!ReadyOnFoot())return false;
   if(!EconomySystem.Spend(SafariFare)){
     Toast($"معكش {SafariFare} ج.م للسفاري 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   SafariState="formations"; rideT=0f; SafariProgress=0f;
   camT=0f; camView=0; LockPlayer(true);
   pillT=0f; UpdatePill(0f);
   Toast($"سفاري الصحراء البيضاء 🚙 -{SafariFare} ج.م — هنلف المشروم والكامب وجبل الكريستال");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  void StepSafari(float dt){
   if(!Safariing)return;
   rideT+=dt; camT+=dt;
   if(camT>7f){ camT=0f; camView=(camView+1)%3; }
   float total=38f; float u=Mathf.Clamp01(rideT/total);
   SafariProgress=u;
   SafariState=u<0.38f?"formations":u<0.62f?"camp"
     :u<0.85f?"crystal":"returning";
   Vector3 pos=SafariAt(u,out float yaw);
   float bump=Mathf.Abs(Mathf.Sin(timeAcc*9f))*0.14f;
   if(safari){ safari.transform.position=pos+Vector3.up*bump;
     safari.transform.rotation=Quaternion.Euler(
       Mathf.Sin(timeAcc*7f)*1.8f,yaw,Mathf.Sin(timeAcc*8.3f)*2.2f); }
   if(player){ player.transform.position=pos+new Vector3(0f,2.5f+bump,0f);
     player.transform.rotation=Quaternion.Euler(0f,yaw,0f); }
   if(u>=1f){
     SafariState="idle"; SafariProgress=0f;
     var d=SaveSystem.Data;
     d.wdSafari++; d.stamina=Mathf.Min(100f,d.stamina+15f);
     EconomySystem.AddXp(36); SaveSystem.Save();
     if(safari){ safari.transform.position=SafariPos;
       safari.transform.rotation=Quaternion.Euler(0f,-32f,0f); }
     if(player){ player.transform.position=SafariPos+new Vector3(4f,0.4f,0f);
       player.transform.rotation=Quaternion.Euler(0f,180f,0f); }
     LockPlayer(false);
     if(pill)pill.SetActive(false);
     Toast("جولة السفاري خلصت 🚙 لفيت التكوينات والكامب وجبل الكريستال يا كابتن");
     if(AudioManager.I)AudioManager.I.Pickup();
     RefreshPanel(); } }
  public bool StartCamp(){
   if(!ReadyOnFoot())return false;
   if(!EconomySystem.Spend(CampFare)){
     Toast($"معكش {CampFare} ج.م لليلة الكامب 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   CampState="fire"; rideT=0f; CampProgress=0f;
   camT=0f; camView=0; LockPlayer(true);
   prevDayTime=SaveSystem.Data.dayTime;
   SaveSystem.Data.dayTime=21.8f; // night falls over the camp
   if(player){ player.transform.position=CampPos+new Vector3(0f,0.4f,-6.4f);
     player.transform.rotation=Quaternion.Euler(0f,0f,0f); }
   pillT=0f; UpdatePill(0f);
   Toast($"ليلة في كامب النجوم ✨ -{CampFare} ج.م — نار وشاي وسماء مليانة نجوم");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  void StepCamp(float dt){
   if(!Camping)return;
   rideT+=dt; camT+=dt;
   if(camT>6f){ camT=0f; camView=(camView+1)%3; }
   float total=24f; float u=Mathf.Clamp01(rideT/total);
   CampProgress=u;
   CampState=u<0.4f?"fire":u<0.75f?"telescope":"milkyway";
   if(player){
     var spot=CampState=="fire"?CampPos+new Vector3(0f,0.4f,-6.4f)
       :CampState=="telescope"?CampPos+new Vector3(7.6f,0.4f,-9.6f)
       :CampPos+new Vector3(-6f,0.4f,7f);
     player.transform.position=Vector3.Lerp(
       player.transform.position,spot,Mathf.Min(1f,dt*1.6f));
     player.transform.rotation=Quaternion.Euler(0f,
       CampState=="fire"?0f:CampState=="telescope"?128f:210f,0f); }
   if(u>=1f){
     CampState="idle"; CampProgress=0f;
     var d=SaveSystem.Data;
     d.wdCamp++; d.stamina=100f;
     EconomySystem.AddXp(34); SaveSystem.Save();
     if(prevDayTime>=0f){ d.dayTime=prevDayTime; prevDayTime=-1f; }
     if(shootStar)shootStar.SetActive(false);
     if(player){ player.transform.position=CampPos+new Vector3(0f,0.4f,-12f);
       player.transform.rotation=Quaternion.Euler(0f,180f,0f); }
     LockPlayer(false);
     if(pill)pill.SetActive(false);
     Toast("ليلة الكامب خلصت ✨ شفت درب التبانة ونجم بيقع يا كابتن");
     if(AudioManager.I)AudioManager.I.Pickup();
     RefreshPanel(); } }
  public bool StartCrystal(){
   if(!ReadyOnFoot())return false;
   if(!EconomySystem.Spend(CrystalPrice)){
     Toast($"معكش {CrystalPrice} ج.م لتصريح جمع الكريستال 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   CrystalState="climbing"; rideT=0f; CrystalProgress=0f;
   camT=0f; camView=0; LockPlayer(true);
   if(!handCrystal){
     handCrystal=Box("WdHandCrystal",CrystalPos+new Vector3(-16f,1.6f,-14f),
       new Vector3(0.55f,1.15f,0.55f),Quartz,root.transform,true);
     handCrystal.transform.rotation=Quaternion.Euler(18f,30f,12f); }
   handCrystal.SetActive(false);
   pillT=0f; UpdatePill(0f);
   Toast($"جمع الكريستال 💎 -{CrystalPrice} ج.م — اطلع الجبل وهات كوارتز يلمع");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  void StepCrystal(float dt){
   if(!Crystalling)return;
   rideT+=dt; camT+=dt;
   if(camT>6f){ camT=0f; camView=(camView+1)%3; }
   float total=20f; float u=Mathf.Clamp01(rideT/total);
   CrystalProgress=u;
   CrystalState=u<0.45f?"climbing":u<0.75f?"collecting":"selling";
   if(player){
     Vector3 from=CrystalPos+new Vector3(-16f,0.4f,-14f);
     Vector3 top=CrystalPos+new Vector3(-3f,15.5f,-4f);
     Vector3 shop=new Vector3(-52f,0.4f,455f);
     Vector3 pos=u<0.45f?Vector3.Lerp(from,top,Smooth(u/0.45f))
       :u<0.75f?top+new Vector3(Mathf.Sin(u*22f)*2.4f,0f,
           Mathf.Cos(u*22f)*2.4f)
       :Vector3.Lerp(top,shop,Smooth((u-0.75f)/0.25f));
     player.transform.position=pos;
     player.transform.rotation=Quaternion.Euler(0f,
       u<0.75f?45f:200f,0f); }
   if(handCrystal){
     handCrystal.SetActive(u>=0.55f);
     if(player)handCrystal.transform.position=
       player.transform.position+new Vector3(0.7f,1.5f,0.4f);
     handCrystal.transform.rotation=
       Quaternion.Euler(18f,timeAcc*160f,12f); }
   if(u>=1f){
     CrystalState="idle"; CrystalProgress=0f;
     var d=SaveSystem.Data;
     d.wdCrystal++; EconomySystem.Earn(CrystalSell,"white desert crystal sale");
     d.wdEarned+=CrystalSell;
     EconomySystem.AddXp(28); SaveSystem.Save();
     if(handCrystal)handCrystal.SetActive(false);
     if(player){ player.transform.position=new Vector3(-52f,0.4f,457f);
       player.transform.rotation=Quaternion.Euler(0f,0f,0f); }
     LockPlayer(false);
     if(pill)pill.SetActive(false);
     Toast($"بعت الكريستال للسياح 💎 +{CrystalSell} ج.م — بيلمع زي النجوم يا كابتن");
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
   d.wdTea++; EconomySystem.AddXp(12); SaveSystem.Save();
   Toast($"شربت شاي بدوي 🍵 -{TeaPrice} ج.م • مراتك {d.wdTea}");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  public bool TakePhoto(){
   Vector3 pp=player?player.transform.position:Vector3.zero;
   if(Vector3.Distance(pp,Centre)>230f){
     Toast("روح الصحراء البيضاء الأول عشان تصوّر عند المشروم 📸"); return false; }
   if(photoCooldown>0f){
     Toast("السياح بيظبطوا نفسهم للصورة اللي جاية 📸"); return false; }
   photoCooldown=20f; flashT=0.35f;
   if(flashGo)flashGo.SetActive(true);
   var d=SaveSystem.Data;
   EconomySystem.Earn(PhotoPay,"white desert mushroom photo");
   EconomySystem.AddXp(16);
   d.wdPhotos++; d.wdEarned+=PhotoPay; SaveSystem.Save();
   Toast($"صوّرت السياح عند صخرة المشروم 📸 +{PhotoPay} ج.م • صورك {d.wdPhotos}");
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
     bool on=nearDist<430f||Busy;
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
   StepSafari(dt); StepCamp(dt); StepCrystal(dt);
   UpdatePill(dt);
   if(!visible)return;
   // campfire breathes, crystals glitter, stars twinkle at night
   if(flame){ float s=1f+Mathf.Sin(timeAcc*11f)*0.16f
       +Mathf.Sin(timeAcc*23f)*0.07f;
     flame.transform.localScale=new Vector3(1.7f*s,3.2f*(2f-s)*0.72f,1.7f*s); }
   for(int i=0;i<sparkles.Count;i++){
     var s=sparkles[i]; if(!s)continue;
     float sc=0.35f+Mathf.Abs(Mathf.Sin(timeAcc*2.6f+i*1.7f))*0.75f;
     s.localScale=Vector3.one*sc; }
   for(int i=0;i<stars.Count;i++){
     var s=stars[i]; if(!s)continue;
     float baseSc=i>=70?1.25f:1.7f;
     float tw=nightF*(0.65f+Mathf.Abs(Mathf.Sin(timeAcc*1.9f+i*2.3f))*0.7f);
     s.localScale=Vector3.one*baseSc*Mathf.Max(0.12f,tw); }
   if(shootStar){
     float cyc=timeAcc%9f;
     bool show=Camping&&cyc<1.4f;
     if(shootStar.activeSelf!=show)shootStar.SetActive(show);
     if(show){ float u=cyc/1.4f;
       shootStar.transform.position=CampPos+new Vector3(
         -110f+u*190f,104f-u*34f,-10f+u*40f);
       shootStar.transform.rotation=Quaternion.Euler(0f,-18f,-14f); } }
   foreach(var (t,speed,lane) in traffic){
     if(!t)continue;
     float x=t.localPosition.x+speed*dt;
     if(x>36f)x=-252f; if(x<-252f)x=36f;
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
   if(Safariing){
     switch(camView%3){
      case 1: eye=bp+new Vector3(-30f,10f,-24f);
        look=MushroomPos+new Vector3(0f,6f,0f); break;
      case 2: { float a=timeAcc*0.14f;
        eye=bp+new Vector3(Mathf.Sin(a)*36f,15f,Mathf.Cos(a)*36f);
        look=bp; break; }
      default: eye=bp+new Vector3(24f,9f,-20f); look=bp; break; } }
   else if(Camping){
     switch(camView%3){
      case 1: eye=CampPos+new Vector3(-26f,7f,-26f);
        look=CampPos+new Vector3(0f,3f,0f); break;
      case 2: eye=CampPos+new Vector3(20f,16f,24f);
        look=CampPos+new Vector3(0f,26f,0f); break;
      default: eye=CampPos+new Vector3(0f,6f,-30f);
        look=CampPos+new Vector3(0f,4f,0f); break; } }
   else if(Crystalling){
     switch(camView%3){
      case 1: eye=CrystalPos+new Vector3(-44f,16f,-40f);
        look=CrystalPos+new Vector3(0f,9f,0f); break;
      case 2: eye=bp+new Vector3(18f,7f,-18f); look=bp; break;
      default: eye=CrystalPos+new Vector3(38f,20f,-44f);
        look=bp; break; } }
   else{
     switch(camView%3){
      case 1: eye=bp+new Vector3(21f,6f,15f); look=bp; break;
      case 2: { float a=timeAcc*0.16f;
        eye=bp+new Vector3(Mathf.Sin(a)*30f,13f,Mathf.Cos(a)*30f);
        look=bp; break; }
      default: eye=bp+new Vector3(20f,7f,-14f);
        look=bp+new Vector3(-2f,1f,0f); break; } }
   cam.transform.position=Vector3.Distance(cam.transform.position,eye)>95f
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
   if(Safariing){
     pillTitle.text=ArabicShaper.Shape("🚙 سفاري الصحراء البيضاء");
     pillBody.text=ArabicShaper.Shape(
       (SafariState=="camp"?"بنعدي على كامب النجوم"
         :SafariState=="crystal"?"جبل الكريستال بيلمع قدامنا"
         :SafariState=="returning"?"راجعين على نقطة السفاري"
         :"ماشيين بين تكوينات الطباشير")
       +$"\nخلصت {(int)(SafariProgress*100f)}٪ من الجولة"); }
   else if(Camping){
     pillTitle.text=ArabicShaper.Shape("✨ كامب النجوم");
     pillBody.text=ArabicShaper.Shape(
       (CampState=="telescope"?"بنبص على النجوم بالتلسكوب"
         :CampState=="milkyway"?"درب التبانة فوقنا على طول"
         :"قاعدين حوالين النار بنشرب شاي")
       +$"\nخلصت {(int)(CampProgress*100f)}٪ من الليلة"); }
   else{
     pillTitle.text=ArabicShaper.Shape("💎 جبل الكريستال");
     pillBody.text=ArabicShaper.Shape(
       (CrystalState=="collecting"?"بنجمع كوارتز بيلمع من الجبل"
         :CrystalState=="selling"?"رايحين نبيع الكريستال للسياح"
         :"طالعين جبل الكريستال على مهلنا")
       +$"\nخلصت {(int)(CrystalProgress*100f)}٪ من الطلعة"); } }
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
   img.color=new Color(.10f,.14f,.34f,.97f);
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
   pill=new GameObject("HudPill_Wd280");
   pill.transform.SetParent(rootC,false);
   var prt=pill.AddComponent<RectTransform>();
   prt.anchorMin=prt.anchorMax=new Vector2(0f,0.5f);
   prt.pivot=new Vector2(0f,0.5f);
   prt.anchoredPosition=new Vector2(14f,40f);
   prt.sizeDelta=new Vector2(252f,118f);
   var pimg=pill.AddComponent<Image>();
   pimg.sprite=Bootstrap.RoundedSprite; pimg.type=Image.Type.Sliced;
   pimg.color=new Color(.10f,.14f,.34f,.90f); pimg.raycastTarget=false;
   Bootstrap.PanelOutline(pill);
   pillTitle=Bootstrap.Txt(pill.transform,"",20,new Vector2(.5f,1f),
     new Vector2(0f,-24f),new Color(.85f,.92f,1f));
   pillTitle.name="WdPillTitle280";
   pillTitle.rectTransform.sizeDelta=new Vector2(240f,32f);
   pillTitle.raycastTarget=false;
   pillBody=Bootstrap.Txt(pill.transform,"",18,new Vector2(.5f,1f),
     new Vector2(0f,-72f),Color.white);
   pillBody.name="WdPillBody280";
   pillBody.rectTransform.sizeDelta=new Vector2(240f,58f);
   pillBody.lineSpacing=1.15f; pillBody.raycastTarget=false;
   pill.SetActive(false);
   flashGo=new GameObject("WdFlash280");
   flashGo.transform.SetParent(rootC,false);
   var frt=flashGo.AddComponent<RectTransform>();
   frt.anchorMin=Vector2.zero; frt.anchorMax=Vector2.one;
   frt.offsetMin=Vector2.zero; frt.offsetMax=Vector2.zero;
   var fimg=flashGo.AddComponent<Image>();
   fimg.color=new Color(1f,1f,1f,0.85f); fimg.raycastTarget=false;
   flashGo.SetActive(false);
   panel=MakePanel(rootC,"WdPanel280");
   Bootstrap.ArtBanner(panel.transform,"achievements-banner",
     new Vector2(.5f,.5f),new Vector2(0f,282f),new Vector2(744f,88f),
     .95f,.45f);
   var logo=new GameObject("WdLogo280");
   logo.transform.SetParent(panel.transform,false);
   var lrt=logo.AddComponent<RectTransform>();
   lrt.anchorMin=lrt.anchorMax=new Vector2(.5f,.5f);
   lrt.anchoredPosition=new Vector2(332f,282f);
   lrt.sizeDelta=new Vector2(64f,64f);
   var limg=logo.AddComponent<Image>();
   limg.sprite=Bootstrap.Art("wasselha-logo"); limg.raycastTarget=false;
   titleText=Bootstrap.Txt(panel.transform,"الصحراء البيضاء 🏜️",34,
     new Vector2(.5f,.5f),new Vector2(-34f,282f),Bootstrap.BrandCream);
   titleText.name="WdTitle280";
   titleText.font=Bootstrap.DisplayFont;
   titleText.rectTransform.sizeDelta=new Vector2(600f,52f);
   titleText.raycastTarget=false;
   statsText=Bootstrap.Txt(panel.transform,"",20,new Vector2(.5f,.5f),
     new Vector2(0f,178f),Bootstrap.BrandCream);
   statsText.name="WdStats280";
   statsText.rectTransform.sizeDelta=new Vector2(736f,108f);
   statsText.lineSpacing=1.15f; statsText.raycastTarget=false;
   var safariBtn=MkBtn(panel.transform,$"سفاري ٤×٤ 🚙 {SafariFare} ج.م",
     new Vector2(188f,84f),new Vector2(356f,58f),Terra,
     ()=>{ Close(); StartSafari(); },"WdSafariBtn280");
   safariBtnText=safariBtn.GetComponentInChildren<Text>();
   var campBtn=MkBtn(panel.transform,$"ليلة كامب النجوم ✨ {CampFare} ج.م",
     new Vector2(-188f,84f),new Vector2(356f,58f),Navy,
     ()=>{ Close(); StartCamp(); },"WdCampBtn280");
   campBtnText=campBtn.GetComponentInChildren<Text>();
   var crystalBtn=MkBtn(panel.transform,$"اجمع كريستال وبيعه 💎 {CrystalPrice} ج.م",
     new Vector2(188f,14f),new Vector2(356f,58f),new Color(.25f,.45f,.75f),
     ()=>{ Close(); StartCrystal(); },"WdCrystalBtn280");
   crystalBtnText=crystalBtn.GetComponentInChildren<Text>();
   MkBtn(panel.transform,$"شاي بدوي 🍵 {TeaPrice} ج.م",
     new Vector2(-188f,14f),new Vector2(356f,58f),PalmD,
     ()=>BuyTea(),"WdTeaBtn280");
   MkBtn(panel.transform,$"صوّر عند المشروم 📸 +{PhotoPay} ج.م",
     new Vector2(188f,-56f),new Vector2(356f,58f),new Color(.48f,.25f,.72f),
     ()=>{ Close(); TakePhoto(); },"WdPhotoBtn280");
   MkBtn(panel.transform,"طلبات السياح 🏜️ من الموبايل",
     new Vector2(-188f,-56f),new Vector2(356f,58f),Sky,
     ()=>{ Close();
       Toast("طلبات سياح الصحراء البيضاء في لوحة الطلبات 🏜️ استلم من الكامب والمشروم ووصّل بيوت الضيافة"); },
     "WdJobsBtn280");
   MkBtn(panel.transform,"روح للصحراء البيضاء 🗺️",
     new Vector2(188f,-126f),new Vector2(356f,58f),
     Bootstrap.BrandNavySoft,()=>{ Close();
       Toast("الصحراء البيضاء آخر الطريق الشمالي 🏜️ تكوينات وكريستال وكامب نجوم"); },
     "WdGoBtn280");
   MkBtn(panel.transform,"اقفل ✕",new Vector2(-188f,-126f),
     new Vector2(356f,58f),new Color(.62f,.16f,.16f),Close,
     "WdClose280");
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
   if(titleText)titleText.text=ArabicShaper.Shape("الصحراء البيضاء 🏜️");
   if(statsText)statsText.text=ArabicShaper.Shape(
     $"تكوينات طباشير وجبل كريستال وكامب تحت النجوم 🏜️\n"
     +$"جولات سفاري {d.wdSafari} • ليالي كامب {d.wdCamp} • كريستال بعته {d.wdCrystal}\n"
     +$"شاي بدوي {d.wdTea} • صور المشروم {d.wdPhotos} • طلبات سياح {d.wdJobs} • كسبت {d.wdEarned} ج.م\n"
     +(Safariing?"راكب السفاري دلوقتي"
       :Camping?"في كامب النجوم دلوقتي"
       :Crystalling?"بتجمع كريستال من الجبل دلوقتي"
       :"اختار: سفاري، ليلة كامب، جمع كريستال أو تصوير عند المشروم"));
   if(safariBtnText)safariBtnText.text=ArabicShaper.Shape(Safariing
     ?$"السفاري ماشي 🚙 {(int)(SafariProgress*100f)}٪"
     :$"سفاري ٤×٤ 🚙 {SafariFare} ج.م");
   if(campBtnText)campBtnText.text=ArabicShaper.Shape(Camping
     ?$"ليلة الكامب شغالة ✨ {(int)(CampProgress*100f)}٪"
     :$"ليلة كامب النجوم ✨ {CampFare} ج.م");
   if(crystalBtnText)crystalBtnText.text=ArabicShaper.Shape(Crystalling
     ?$"الكريستال بيتجمع 💎 {(int)(CrystalProgress*100f)}٪"
     :$"اجمع كريستال وبيعه 💎 {CrystalPrice} ج.م");
   foreach(var b in panel.GetComponentsInChildren<Button>(true)){
     var lbl=b.GetComponentInChildren<Text>(); if(!lbl)continue;
     if(b.name=="WdTeaBtn280")lbl.text=
       ArabicShaper.Shape($"شاي بدوي 🍵 {TeaPrice} ج.م");
     else if(b.name=="WdPhotoBtn280")lbl.text=
       ArabicShaper.Shape($"صوّر عند المشروم 📸 +{PhotoPay} ج.م");
     else if(b.name=="WdJobsBtn280")lbl.text=
       ArabicShaper.Shape("طلبات السياح 🏜️ من الموبايل");
     else if(b.name=="WdGoBtn280")lbl.text=
       ArabicShaper.Shape("روح للصحراء البيضاء 🗺️");
     else if(b.name=="WdClose280")lbl.text=
       ArabicShaper.Shape("اقفل ✕"); } }
  void Toast(string m){ if(UI.Toast.I)UI.Toast.I.Show(m); }
 }
}
