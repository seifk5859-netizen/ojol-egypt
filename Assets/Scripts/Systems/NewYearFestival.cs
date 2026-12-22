using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player;
using OjolEgypt.City; using OjolEgypt.UI;
namespace OjolEgypt.Systems {
 // p270 HUGE LEAP 76: CORNICHE NEW YEAR CONCERT FESTIVAL.
 // Stage on the promenade (centre -39,328; promenade z 321..336,
 // Nile north behind the stage), singer + live band (ready models),
 // dancing crowd with phone lights, LED backdrop, truss + sweeping
 // lasers, fireworks over the Nile, food stalls both sides, big
 // decorated tree, balloon entrance arch, photo arch, countdown
 // show with grand fireworks, concert dance activity, special
 // New Year jobs (cake / celebration drinks / party gifts), buyable
 // party hat for the bike. Ready-model people only; stalls/crowd/
 // stage stand on the promenade, nothing parks on sidewalks.
 // Roots sleep when far, static decor merged.
 [DefaultExecutionOrder(948)]
 public class NewYearFestival : MonoBehaviour {
  public static NewYearFestival I;
  public PlayerController player;
  public static readonly Vector3 Centre=new Vector3(-39f,0f,328f);
  public static readonly Vector3 Gate=new Vector3(-39f,0f,322.5f);
  public static readonly Vector3 StagePos=new Vector3(-39f,0f,332f);
  public static readonly Vector3 PhotoSpot=new Vector3(-20f,0f,330f);
  public const int StallCount=8, CrowdCount=30, BandCount=5;
  public const int CountdownReward=150, ConcertReward=90;
  public bool PanelOpen=>panel&&panel.activeSelf;
  public bool CountdownActive{get;private set;}
  public float CountdownLeft{get;private set;}
  public bool ConcertActive{get;private set;}
  public float ConcertLeft{get;private set;}
  public bool FireworksActive=>fwBurstsLeft>0;
  public int FireworksBursts{get;private set;}
  public bool JobActive=>jobStage>0;
  public int JobStage=>jobStage;
  public string JobName=>JobNames[jobIdx];
  public int JobPay=>JobPays[jobIdx];
  public Vector3 JobTarget=>jobStage==1?JobPickups[jobIdx]:Gate;
  public int Pieces{get;private set;}
  public int PeopleVisible{ get{ int n=0;
    foreach(var p in people) if(p.go&&p.go.activeInHierarchy)n++;
    return n; } }
  static readonly string[] JobNames=
    {"تورتة رأس السنة","مشروبات الاحتفال","هدايا الحفلة"};
  static readonly string[] JobShops=
    {"حلواني السعادة","عصير الحارة","محل الهدايا"};
  static readonly int[] JobPays={230,200,190};
  static readonly Vector3[] JobPickups={
    new Vector3(162f,0f,152.8f),new Vector3(3.2f,0f,-39f),
    new Vector3(39f,0f,39f)};
  class Person{ public GameObject go; public float ph; public Vector3 home;
   public float yaw; public bool band; }
  readonly List<Person> people=new List<Person>();
  readonly List<Light> lamps=new List<Light>();
  readonly List<ParticleSystem> fireworks=new List<ParticleSystem>();
  readonly List<Transform> lasers=new List<Transform>();
  readonly List<Material> ledMats=new List<Material>();
  GameObject root,peopleRoot,fxRoot,laserRoot,gateRing,cargoRoot;
  GameObject panel,pill,flashGo;
  Transform singerT,drummerT,bikeHat;
  Text statsText,titleText,pillTitle,pillBody,jobBtnText,countBtnText;
  float visT,panelT,pillT,jobTimeLeft,photoCooldown,flashT;
  float fwTimer,ledT;
  int jobStage,jobIdx,fwBurstsLeft,fwIdx;
  bool visible;
  static readonly Color Navy=new Color(.07f,.13f,.28f),
   Orange=new Color(.96f,.45f,.08f), Cream=new Color(.96f,.92f,.82f),
   White=new Color(.97f,.95f,.90f), Gold=new Color(.88f,.66f,.20f),
   Glow=new Color(1f,.78f,.38f), Red=new Color(.72f,.16f,.20f),
   Wood=new Color(.45f,.32f,.20f), WoodD=new Color(.33f,.22f,.14f),
   Steel=new Color(.55f,.58f,.62f), Dark=new Color(.13f,.13f,.16f),
   Purple=new Color(.48f,.25f,.72f), Pink=new Color(.92f,.35f,.58f),
   Sky=new Color(.35f,.65f,.95f), Teal=new Color(.05f,.45f,.46f),
   Green=new Color(.10f,.42f,.24f), GreenD=new Color(.06f,.30f,.17f),
   Magenta=new Color(.95f,.25f,.85f), Cyan=new Color(.20f,.90f,.95f),
   Lime=new Color(.55f,.95f,.35f);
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
      Transform parent,bool glow=false){
   var go=GameObject.CreatePrimitive(t); go.name=n;
   go.transform.SetParent(parent,false);
   go.transform.localPosition=p; go.transform.localScale=s;
   go.GetComponent<Renderer>().sharedMaterial=Mat(c,glow);
   var cc=go.GetComponent<Collider>(); if(cc)Destroy(cc);
   Pieces++; return go; }
  GameObject Box(string n,Vector3 p,Vector3 s,Color c,Transform parent,
      bool glow=false)=>Prim(n,PrimitiveType.Cube,p,s,c,parent,glow);
  GameObject Cyl(string n,Vector3 p,float d,float h,Color c,
      Transform parent,bool glow=false)=>
   Prim(n,PrimitiveType.Cylinder,p,new Vector3(d,h*0.5f,d),c,parent,glow);
  GameObject Sph(string n,Vector3 p,Vector3 s,Color c,Transform parent,
      bool glow=false)=>Prim(n,PrimitiveType.Sphere,p,s,c,parent,glow);
  void Beam(Transform parent,Vector3 a,Vector3 b,float thick,Color c,
      bool glow=false){
   Vector3 mid=(a+b)*0.5f,dir=b-a; float len=dir.magnitude;
   var g=Box("NewYearBeam",mid,new Vector3(thick,thick,len),c,parent,glow);
   if(len>0.01f)g.transform.localRotation=
     Quaternion.LookRotation(dir.normalized); }
  void Sign(Transform parent,string text,Vector3 p,float rotY,
      float h,float w)=>CityGenerator.SignText(parent,text,p,rotY,h,w);
  void Point(Vector3 at,string prompt,System.Action use){
   var go=new GameObject("NewYearInteract");
   go.transform.SetParent(transform,false); go.transform.position=at;
   var ip=go.AddComponent<InteractPoint>();
   ip.prompt=prompt; ip.onUse=use; ip.player=player;
   ip.needsOnFoot=true; }
  void Awake(){ I=this; }
  void Start(){ var rngState=Random.state;
   SaveSystem.EnsureLoaded();
   jobIdx=SaveSystem.Data.nyJobs%JobNames.Length;
   BuildFestival(); BuildPeople(); BuildFireworks(); BuildLasers();
   BuildGateRing(); BuildUI();
   Point(Gate+new Vector3(0f,0f,-1.5f),"حفلة رأس السنة 🎆",Open);
   Point(new Vector3(-39f,0f,324f),"احضر الحفلة 🎤",
     ()=>JoinConcert());
   Point(new Vector3(-46f,0f,324f),"العد التنازلي 🎆",
     ()=>StartCountdown());
   Point(PhotoSpot+new Vector3(0f,0f,-2f),"اتصور عند قوس السنة 📸",
     ()=>TakePhoto());
   if(root)root.SetActive(false);
   if(peopleRoot)peopleRoot.SetActive(false);
   if(laserRoot)laserRoot.SetActive(false);
   Random.state=rngState; }
  // ---- stage, stalls, tree, arches on the promenade ----
  void Stall(Transform t,Vector3 p,float yaw,string sign,Color cloth,
      int seed){
   var g=new GameObject("NewYearStall");
   g.transform.SetParent(t,false);
   g.transform.localPosition=p;
   g.transform.localRotation=Quaternion.Euler(0f,yaw,0f);
   var s=g.transform;
   Box("NewYearStallCounter",new Vector3(0f,0.55f,0f),
     new Vector3(3.6f,1.1f,1.4f),Wood,s);
   Box("NewYearStallTop",new Vector3(0f,1.14f,0f),
     new Vector3(3.8f,0.1f,1.6f),cloth,s);
   foreach(float px in new[]{-1.7f,1.7f})
     foreach(float pz in new[]{-0.65f,0.65f})
       Cyl("NewYearStallPost",new Vector3(px,1.7f,pz),0.12f,3.4f,WoodD,s);
   for(int i=0;i<5;i++)
     Box("NewYearStallCanopy",new Vector3(-1.6f+i*0.8f,3.45f,0f),
       new Vector3(0.82f,0.09f,2.3f),i%2==0?cloth:Cream,s);
   Color[] fc={Glow,Red,Teal,Purple,Pink,Orange};
   for(int i=0;i<6;i++)
     Sph("NewYearStallBulb",new Vector3(-1.5f+i*0.6f,2.85f,-1.0f),
       Vector3.one*0.22f,fc[(i+seed)%6],s,true);
   Box("NewYearStallBoard",new Vector3(0f,2.55f,-0.82f),
     new Vector3(3.4f,0.62f,0.14f),Navy,s);
   Sign(s,sign,new Vector3(0f,2.55f,-0.94f),0f,0.4f,3.1f);
   // food on the counter: pots, trays, cups, bottles
   Cyl("NewYearStallPot",new Vector3(-1.1f,1.45f,0f),0.8f,0.55f,Steel,s);
   Cyl("NewYearStallPotLid",new Vector3(-1.1f,1.76f,0f),0.85f,0.1f,Gold,s);
   for(int i=0;i<4;i++)
     Cyl("NewYearStallCup",new Vector3(-0.2f+i*0.45f,1.32f,-0.35f),
       0.22f,0.3f,fc[(i+seed+2)%6],s);
   for(int i=0;i<3;i++)
     Cyl("NewYearStallBottle",new Vector3(1.15f,1.5f,-0.4f+i*0.4f),
       0.26f,0.65f,i%2==0?Orange:Red,s);
   Box("NewYearStallCrate",new Vector3(-2.2f,0.3f,0.3f),
     new Vector3(0.9f,0.6f,0.9f),Wood,s);
   Sph("NewYearStallFood",new Vector3(-2.2f,0.72f,0.3f),
     new Vector3(0.75f,0.4f,0.75f),Orange,s); }
  void BuildFestival(){
   root=new GameObject("NewYearFestivalRoot");
   root.transform.SetParent(transform,false);
   root.transform.position=Centre;
   var t=root.transform;
   // entrance balloon arch at the south edge of the promenade
   Color[] bc={Red,Gold,Pink,Sky,Purple,Orange,Teal};
   foreach(float ax in new[]{-5.6f,5.6f})
     for(int i=0;i<7;i++)
       Sph("NewYearBalloon",new Vector3(ax+(i%2==0?-0.28f:0.28f),
         0.45f+i*0.72f,-6.5f),Vector3.one*0.78f,bc[i%7],t,true);
   for(int i=0;i<11;i++){ float a=Mathf.Lerp(0f,Mathf.PI,i/10f);
     Sph("NewYearBalloonArch",new Vector3(Mathf.Cos(a)*5.6f,
       5.2f+Mathf.Sin(a)*1.7f,-6.5f),Vector3.one*0.78f,bc[(i+2)%7],t,true); }
   // stage platform + skirt + steps, backdrop LED wall, truss roof
   Box("NewYearStage",new Vector3(0f,0.6f,4f),
     new Vector3(24f,1.2f,7f),Dark,t);
   Box("NewYearStageTop",new Vector3(0f,1.24f,4f),
     new Vector3(24.4f,0.1f,7.4f),Purple,t);
   Box("NewYearStageSkirt",new Vector3(0f,0.55f,0.42f),
     new Vector3(24f,1.1f,0.18f),Navy,t);
   for(int i=0;i<12;i++)
     Sph("NewYearStageBulb",new Vector3(-11f+i*2f,1.05f,0.3f),
       Vector3.one*0.3f,bc[i%7],t,true);
   foreach(float sx in new[]{-13.2f,13.2f})
     for(int i=0;i<3;i++)
       Box("NewYearStageStep",new Vector3(sx,0.2f+i*0.4f,1.2f),
         new Vector3(2.2f,0.4f,1.6f-i*0.4f),Steel,t);
   Box("NewYearBackdrop",new Vector3(0f,5.6f,7.3f),
     new Vector3(23f,8.8f,0.5f),Navy,t);
   // LED panels (separate materials, colour-cycled, not merged)
   Color[] ledCols={Magenta,Cyan,Gold,Purple,Sky,Pink};
   for(int r=0;r<2;r++) for(int i=0;i<6;i++){
     var led=Box("NewYearLedPanel",new Vector3(-9.4f+i*3.76f,
       3.6f+r*3.4f,7.0f),new Vector3(3.45f,3.1f,0.16f),
       ledCols[(i+r*3)%6],t,true);
     var m=new Material(Mat(ledCols[(i+r*3)%6],true));
     led.GetComponent<Renderer>().sharedMaterial=m;
     ledMats.Add(m); }
   Box("NewYearStageBoard",new Vector3(0f,10.6f,7.1f),
     new Vector3(17f,1.7f,0.4f),Red,t);
   Box("NewYearStageTrim",new Vector3(0f,11.55f,7.1f),
     new Vector3(17.4f,0.2f,0.45f),Gold,t,true);
   Sign(t,"حفلة رأس السنة",new Vector3(0f,10.6f,6.86f),0f,1.15f,15.5f);
   // countdown board over the backdrop centre
   Box("NewYearCountBoard",new Vector3(0f,8.9f,6.95f),
     new Vector3(6.4f,1.15f,0.3f),Dark,t);
   Sign(t,"العد التنازلي",new Vector3(0f,8.9f,6.76f),0f,0.75f,5.6f);
   // truss towers + roof beams + moving-head fixtures
   foreach(float tx in new[]{-12.6f,12.6f}){
     foreach(float oz in new[]{-0.45f,0.45f})
       Cyl("NewYearTrussPost",new Vector3(tx,5.5f,4f+oz),0.22f,11f,Steel,t);
     for(int i=0;i<6;i++)
       Beam(t,new Vector3(tx,0.8f+i*1.8f,3.55f),
         new Vector3(tx,2.6f+i*1.8f,4.45f),0.09f,Steel);
     for(int i=0;i<3;i++){
       Cyl("NewYearSpotHead",new Vector3(tx,9.6f-i*1.6f,3.2f),
         0.55f,0.8f,Dark,t);
       Sph("NewYearSpotLens",new Vector3(tx,9.6f-i*1.6f,2.75f),
         Vector3.one*0.42f,bc[(i+(tx<0?0:3))%7],t,true); } }
   foreach(float rz in new[]{1.2f,4f,6.8f})
     Beam(t,new Vector3(-12.6f,11f,rz),new Vector3(12.6f,11f,rz),0.22f,Steel);
   for(int i=0;i<9;i++)
     Sph("NewYearRoofBulb",new Vector3(-11f+i*2.75f,10.7f,1.2f),
       Vector3.one*0.34f,bc[(i+1)%7],t,true);
   // speaker stacks both sides of the stage
   foreach(float sx in new[]{-14.6f,14.6f}){
     for(int i=0;i<3;i++){
       Box("NewYearSpeaker",new Vector3(sx,0.9f+i*1.7f,2.2f),
         new Vector3(2.0f,1.6f,1.6f),Dark,t);
       Cyl("NewYearSpeakerCone",new Vector3(sx,0.9f+i*1.7f,1.35f),
         1.1f,0.18f,Steel,t).transform.localRotation=
         Quaternion.Euler(90f,0f,0f); } }
   // crowd barriers front + sides (promenade only)
   for(int i=0;i<9;i++){
     float bx=-16f+i*4f;
     Box("NewYearBarrier",new Vector3(bx,0.55f,-0.6f),
       new Vector3(3.8f,0.12f,0.12f),Steel,t);
     Box("NewYearBarrierLow",new Vector3(bx,0.25f,-0.6f),
       new Vector3(3.8f,0.1f,0.1f),Steel,t);
     foreach(float ox in new[]{-1.8f,1.8f})
       Cyl("NewYearBarrierPost",new Vector3(bx+ox,0.45f,-0.6f),
         0.1f,0.9f,Steel,t); }
   // food stalls both sides facing the crowd
   string[] signs={"كشري","حمص الشام","ذرة مشوية","بطاطا",
     "سحلب","كبدة وسجق","عصير قصب","حلويات"};
   Color[] cloths={Red,Teal,Gold,Purple,Pink,Orange,Sky,Green};
   for(int i=0;i<4;i++){ float z=-5.2f+i*3.6f;
     Stall(t,new Vector3(-23f,0f,z),90f,signs[i],cloths[i],i);
     Stall(t,new Vector3(23f,0f,z),-90f,signs[i+4],cloths[i+4],i+4); }
   // big decorated tree west of the stage
   Vector3 tp=new Vector3(-19.5f,0f,3.5f);
   Cyl("NewYearTreeTrunk",tp+Vector3.up*1.1f,0.9f,2.2f,WoodD,t);
   Cyl("NewYearTreePot",tp+Vector3.up*0.45f,2.2f,0.9f,Red,t);
   for(int i=0;i<4;i++){
     float r=4.6f-i*0.95f, y=3.0f+i*1.9f;
     var cone=Cyl("NewYearTreeTier",tp+Vector3.up*y,r,2.3f,
       i%2==0?Green:GreenD,t);
     cone.transform.localScale=new Vector3(r,1.15f,r); }
   for(int i=0;i<36;i++){ float a=i*2.4f, y=2.4f+(i%12)*0.62f;
     float r=Mathf.Lerp(2.25f,0.45f,(y-2.4f)/7.4f);
     Sph("NewYearTreeLight",tp+new Vector3(Mathf.Cos(a)*r,y,
       Mathf.Sin(a)*r),Vector3.one*0.3f,bc[i%7],t,true); }
   Box("NewYearTreeStarH",tp+Vector3.up*10.4f,
     new Vector3(1.5f,0.34f,0.34f),Gold,t,true);
   Box("NewYearTreeStarV",tp+Vector3.up*10.4f,
     new Vector3(0.34f,1.5f,0.34f),Gold,t,true);
   for(int i=0;i<6;i++){ float a=i*1.05f;
     Box("NewYearGift",tp+new Vector3(Mathf.Cos(a)*2.6f,0.4f,
       Mathf.Sin(a)*2.6f),Vector3.one*0.8f,bc[(i+2)%7],t);
     Box("NewYearGiftRibbon",tp+new Vector3(Mathf.Cos(a)*2.6f,0.82f,
       Mathf.Sin(a)*2.6f),new Vector3(0.86f,0.1f,0.24f),Gold,t,true); }
   // photo arch east of the stage
   Vector3 pp2=new Vector3(19f,0f,2f);
   foreach(float ax in new[]{-2.6f,2.6f})
     for(int i=0;i<6;i++)
       Sph("NewYearPhotoBalloon",pp2+new Vector3(ax,0.5f+i*0.78f,0f),
         Vector3.one*0.8f,bc[(i+3)%7],t,true);
   Box("NewYearPhotoBoard",pp2+new Vector3(0f,5.2f,0f),
     new Vector3(6.6f,1.0f,0.35f),Purple,t);
   Sign(t,"سنة سعيدة",pp2+new Vector3(0f,5.2f,-0.22f),0f,0.68f,5.8f);
   for(int i=0;i<7;i++)
     Sph("NewYearPhotoBulb",pp2+new Vector3(-2.7f+i*0.9f,4.55f,-0.1f),
       Vector3.one*0.28f,bc[i%7],t,true);
   // string lights over the crowd + warm point lights
   for(int row=0;row<3;row++){ float z=-5.8f+row*2.9f;
     Vector3 a=new Vector3(-20f,7.6f,z),b=new Vector3(20f,7.6f,z);
     Vector3 prev=a;
     for(int i=1;i<=10;i++){ float tt=i/10f;
       Vector3 p=Vector3.Lerp(a,b,tt);
       p.y-=Mathf.Sin(tt*Mathf.PI)*1.1f;
       Beam(t,prev,p,0.04f,Dark); prev=p; }
     for(int i=0;i<15;i++){ float tt=(i+0.5f)/15f;
       Vector3 p=Vector3.Lerp(a,b,tt);
       p.y-=Mathf.Sin(tt*Mathf.PI)*1.1f+0.35f;
       Sph("NewYearStringBulb",p,Vector3.one*0.3f,bc[(i+row)%7],t,true); } }
   foreach(var lp in new[]{new Vector3(-14f,0f,-3f),
       new Vector3(14f,0f,-3f),new Vector3(0f,0f,3f),
       new Vector3(0f,0f,-6f)}){
     var lgo=new GameObject("NewYearLamp");
     lgo.transform.SetParent(t,false);
     lgo.transform.localPosition=lp+Vector3.up*6f;
     var li=lgo.AddComponent<Light>();
     li.type=LightType.Point; li.color=new Color(1f,.72f,.85f);
     li.intensity=18f; li.range=24f; li.shadows=LightShadows.None;
     lamps.Add(li); }
   StaticCombiner.Combine(t,"NewYearMerged",
     tr=>tr.name=="SignText"||tr.name=="NewYearLedPanel"
       ||tr.name=="NewYearLamp"); }
  // ---- people: ready models only ----
  Person MakePerson(string model,Vector3 localPos,float yaw,bool female,
      bool band=false){
   var go=new GameObject("NewYearPerson_"+model);
   go.transform.SetParent(peopleRoot.transform,false);
   go.transform.localPosition=localPos;
   go.transform.localRotation=Quaternion.Euler(0f,yaw,0f);
   var visual=new GameObject("Visual");
   visual.transform.SetParent(go.transform,false);
   visual.transform.localPosition=new Vector3(0f,0.74f/0.81f,0f);
   OjolEgypt.AI.PedestrianVariants.TryModelPed(visual,model,0.81f,
     female,female?1.68f:1.78f);
   var p=new Person{go=go,home=localPos,yaw=yaw,band=band,
     ph=people.Count*1.37f};
   people.Add(p); return p; }
  void BuildPeople(){
   peopleRoot=new GameObject("NewYearPeople");
   peopleRoot.transform.SetParent(transform,false);
   peopleRoot.transform.position=Centre;
   string[] models={"PedGalabeya","PedHijab","PedCasual","PedAbaya",
     "PedWoman","PedBusiness","PedHoodie","PedHijabGirl"};
   // dancing crowd facing the stage (north), phone lights up
   int ci=0;
   for(int row=0;row<3;row++) for(int i=0;i<10;i++){
     float x=-12.2f+i*2.7f+(row%2)*0.7f, z=-1.8f-row*2.1f;
     var fan=MakePerson(models[(i+row*3)%8],new Vector3(x,0.18f,z),
       0f,(i+row)%3==0);
     if(ci%3==0) // raised phone with glowing screen
       Box("NewYearPhoneLight",new Vector3(0.42f,1.95f,0.18f),
         new Vector3(0.2f,0.34f,0.05f),Cyan,fan.go.transform,true);
     if(ci%4==1) // party hat cone
       Cyl("NewYearPartyHat",new Vector3(0f,1.86f,0f),0.34f,0.5f,
         new[]{Red,Gold,Purple,Pink}[ci%4],fan.go.transform,true);
     ci++; }
   // stall vendors + customers
   for(int i=0;i<4;i++){ float z=-5.2f+i*3.6f;
     MakePerson(models[i%8],new Vector3(-24.6f,0.18f,z),90f,i%2==0);
     MakePerson(models[(i+3)%8],new Vector3(24.6f,0.18f,z),-90f,i%2==1); }
   // singer + band on stage facing the crowd (south)
   var singer=MakePerson("PedBusiness",new Vector3(0f,1.3f,2.6f),
     180f,false,true);
   singerT=singer.go.transform;
   Cyl("NewYearSingerHat",new Vector3(0f,1.84f,0f),0.4f,0.55f,Gold,
     singerT,true);
   Cyl("NewYearMicStand",new Vector3(0f,1.3f,1.9f),0.07f,2.6f,Steel,
     peopleRoot.transform);
   Sph("NewYearMic",new Vector3(0f,2.72f,1.9f),Vector3.one*0.3f,Dark,
     peopleRoot.transform);
   var guitarist=MakePerson("PedCasual",new Vector3(-5.5f,1.3f,3.4f),
     180f,false,true);
   var gtr=Box("NewYearGuitar",new Vector3(0.25f,1.0f,0.42f),
     new Vector3(0.95f,0.72f,0.16f),Orange,guitarist.go.transform);
   gtr.transform.localRotation=Quaternion.Euler(0f,0f,-24f);
   Beam(guitarist.go.transform,new Vector3(0.55f,1.25f,0.42f),
     new Vector3(1.35f,1.65f,0.42f),0.09f,WoodD);
   var oud=MakePerson("PedGalabeya",new Vector3(5.5f,1.3f,3.4f),
     180f,false,true);
   Sph("NewYearOud",new Vector3(0.2f,0.95f,0.42f),
     new Vector3(0.85f,1.0f,0.3f),Wood,oud.go.transform);
   Beam(oud.go.transform,new Vector3(0.45f,1.3f,0.42f),
     new Vector3(1.15f,1.95f,0.42f),0.08f,WoodD);
   var keys=MakePerson("PedWoman",new Vector3(-9.5f,1.3f,4.2f),
     180f,true,true);
   Box("NewYearKeyboard",new Vector3(-9.5f,2.15f,3.55f),
     new Vector3(2.2f,0.16f,0.7f),Dark,peopleRoot.transform);
   for(int i=0;i<8;i++)
     Box("NewYearKey",new Vector3(-10.35f+i*0.24f,2.26f,3.4f),
       new Vector3(0.18f,0.05f,0.4f),White,peopleRoot.transform);
   var drummer=MakePerson("PedHoodie",new Vector3(9.5f,1.3f,4.6f),
     180f,false,true);
   drummerT=drummer.go.transform;
   var kick=Cyl("NewYearKickDrum",new Vector3(9.5f,1.95f,3.9f),
     1.25f,0.7f,Red,peopleRoot.transform);
   kick.transform.localRotation=Quaternion.Euler(90f,0f,0f);
   foreach(float dx in new[]{8.6f,10.4f}){
     Cyl("NewYearTom",new Vector3(dx,2.55f,4.1f),0.62f,0.5f,Purple,
       peopleRoot.transform);
     Cyl("NewYearCymbal",new Vector3(dx+(dx<9.5f?-0.7f:0.7f),3.15f,4.2f),
       0.95f,0.07f,Gold,peopleRoot.transform,true); }
   // kids with balloons by the entrance arch
   for(int i=0;i<1;i++){
     var kid=MakePerson("PedHijabGirl",
       new Vector3(-3.6f+i*2.4f,0.18f,-7.6f),0f,true);
     kid.go.transform.localScale=Vector3.one*0.72f;
     Sph("NewYearKidBalloon",new Vector3(0.55f,2.15f,0.1f),
       Vector3.one*0.55f,new[]{Red,Gold,Pink,Sky}[i],
       kid.go.transform,true);
     Beam(kid.go.transform,new Vector3(0.5f,1.15f,0.1f),
       new Vector3(0.55f,1.85f,0.1f),0.025f,Dark); } }
  // ---- lasers sweeping from the truss ----
  void BuildLasers(){
   laserRoot=new GameObject("NewYearLasers");
   laserRoot.transform.SetParent(transform,false);
   laserRoot.transform.position=Centre;
   Color[] lc={Magenta,Cyan,Lime,Gold,Sky,Pink};
   for(int i=0;i<6;i++){
     float x=-12.6f+(i%2)*25.2f;
     var pivot=new GameObject("NewYearLaserPivot"+i);
     pivot.transform.SetParent(laserRoot.transform,false);
     pivot.transform.localPosition=new Vector3(x,9.8f,2.6f);
     var beam=Cyl("NewYearLaserBeam",new Vector3(0f,0f,-11f),
       0.07f,22f,lc[i],pivot.transform,true);
     beam.transform.localRotation=Quaternion.Euler(90f,0f,0f);
     lasers.Add(pivot.transform); } }
  // ---- fireworks over the Nile ----
  void BuildFireworks(){
   fxRoot=new GameObject("NewYearFireworks");
   fxRoot.transform.SetParent(transform,false);
   fxRoot.transform.position=Centre;
   Color[] cols={Pink,Gold,Sky,Lime,Purple,Orange,Magenta,Cyan};
   var sh=Shader.Find("Universal Render Pipeline/Particles/Unlit")
     ??Shader.Find("Particles/Standard Unlit")
     ??Shader.Find("Universal Render Pipeline/Unlit")
     ??Shader.Find("Standard");
   for(int i=0;i<8;i++){
     var go=new GameObject("NewYearFirework"+i);
     go.transform.SetParent(fxRoot.transform,false);
     go.transform.localPosition=new Vector3(-34f+i*9.5f,
       30f+(i%3)*6f,52f+(i%2)*10f);
     var ps=go.AddComponent<ParticleSystem>();
     var main=ps.main;
     main.duration=0.2f; main.loop=false; main.playOnAwake=false;
     main.startLifetime=new ParticleSystem.MinMaxCurve(1.5f,2.4f);
     main.startSpeed=new ParticleSystem.MinMaxCurve(13f,22f);
     main.startSize=new ParticleSystem.MinMaxCurve(0.45f,0.85f);
     main.startColor=cols[i]*1.8f;
     main.gravityModifier=0.32f;
     main.simulationSpace=ParticleSystemSimulationSpace.World;
     main.maxParticles=380;
     var em=ps.emission; em.enabled=false;
     var shape=ps.shape; shape.shapeType=ParticleSystemShapeType.Sphere;
     shape.radius=0.4f;
     var col=ps.colorOverLifetime; col.enabled=true;
     var grad=new Gradient();
     grad.SetKeys(
       new[]{new GradientColorKey(Color.white,0f),
             new GradientColorKey(cols[i],0.35f),
             new GradientColorKey(cols[i],1f)},
       new[]{new GradientAlphaKey(1f,0f),new GradientAlphaKey(1f,0.6f),
             new GradientAlphaKey(0f,1f)});
     col.color=new ParticleSystem.MinMaxGradient(grad);
     var rend=go.GetComponent<ParticleSystemRenderer>();
     var m=new Material(sh); m.color=cols[i]*1.4f;
     if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",cols[i]*1.4f);
     m.mainTexture=SoftDotTex();
     if(m.HasProperty("_BaseMap"))m.SetTexture("_BaseMap",SoftDotTex());
     if(m.HasProperty("_Surface"))m.SetFloat("_Surface",1f);
     if(m.HasProperty("_Blend"))m.SetFloat("_Blend",1f);
     m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
     m.EnableKeyword("_ALPHABLEND_ON");
     if(m.HasProperty("_SrcBlend")){ m.SetFloat("_SrcBlend",
       (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
       m.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha); }
     if(m.HasProperty("_DstBlend")){ m.SetFloat("_DstBlend",
       (float)UnityEngine.Rendering.BlendMode.One);
       m.SetInt("_DstBlend",
         (int)UnityEngine.Rendering.BlendMode.One); }
     if(m.HasProperty("_ZWrite")){ m.SetFloat("_ZWrite",0f);
       m.SetInt("_ZWrite",0); }
     m.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent;
     rend.sharedMaterial=m;
     rend.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
     fireworks.Add(ps); }
   flashGo=Sph("NewYearPhotoFlash",Vector3.zero,Vector3.one*0.8f,White,
     transform,true);
   flashGo.transform.position=PhotoSpot+Vector3.up*3.4f;
   flashGo.SetActive(false); }
  static Texture2D softDotTex;
  static Texture2D SoftDotTex(){ if(softDotTex)return softDotTex;
   softDotTex=new Texture2D(64,64,TextureFormat.RGBA32,false);
   for(int y=0;y<64;y++)for(int x=0;x<64;x++){
     float dx=(x-31.5f)/31.5f,dy=(y-31.5f)/31.5f;
     float a=Mathf.Clamp01(1f-Mathf.Sqrt(dx*dx+dy*dy));
     softDotTex.SetPixel(x,y,new Color(1f,1f,1f,a*a)); }
   softDotTex.Apply(); return softDotTex; }
  void BuildGateRing(){
   gateRing=new GameObject("NewYearGateRing");
   gateRing.transform.localScale=new Vector3(3.6f,1f,3.6f);
   gateRing.AddComponent<MeshFilter>().sharedMesh=
     OjolEgypt.Jobs.JobMarker.AnnulusMesh();
   var rr=gateRing.AddComponent<MeshRenderer>();
   rr.sharedMaterial=Mat(Gold,true);
   rr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   rr.receiveShadows=false;
   var beam=Cyl("NewYearGateBeam",new Vector3(0f,4.5f,0f),0.5f,9f,
     Gold,gateRing.transform,true);
   beam.transform.localScale=new Vector3(0.05f,4.5f,0.05f);
   gateRing.SetActive(false); }
  // ---- activities ----
  public bool StartFireworks(int bursts=9){
   if(fwBurstsLeft>0)return false;
   fwBurstsLeft=bursts; fwTimer=0f;
   return true; }
  void StepFireworks(float dt){
   if(fwBurstsLeft<=0)return;
   fwTimer-=dt;
   if(fwTimer>0f)return;
   fwTimer=0.45f; fwBurstsLeft--;
   var ps=fireworks[fwIdx%fireworks.Count]; fwIdx++;
   ps.Emit(190); FireworksBursts++;
   if(AudioManager.I){
     AudioManager.I.PlayAt(ps.transform.position,"claps",0.7f,0.9f);
     AudioManager.I.PlayAt(Centre,"thud",0.5f,0.7f); } }
  public void DebugFireworksSimulate(float seconds){
   if(fwBurstsLeft<=0)StartFireworks(14);
   for(int i=0;i<8;i++){ fwTimer=0f; StepFireworks(0.01f);
     foreach(var ps in fireworks)
       ps.Simulate(Mathf.Max(0.05f,seconds/8f),true,false,true); } }
  public bool StartCountdown(){
   if(CountdownActive)return false;
   CountdownActive=true; CountdownLeft=10f;
   pillT=0f; UpdatePill(0f);
   Toast("العد التنازلي بدأ 🎆 عشر ثواني على السنة الجديدة");
   if(AudioManager.I)AudioManager.I.PlayAt(StagePos,"claps",0.8f,1.1f);
   RefreshPanel(); return true; }
  public void DebugStepCountdown(float dt)=>StepCountdown(dt);
  void StepCountdown(float dt){
   if(!CountdownActive)return;
   CountdownLeft-=dt;
   if(CountdownLeft>0f)return;
   CountdownActive=false;
   var d=SaveSystem.Data;
   EconomySystem.Earn(CountdownReward,"newyear countdown");
   EconomySystem.AddXp(60);
   d.nyCountdown++; d.nyEarned+=CountdownReward; SaveSystem.Save();
   StartFireworks(16);
   Toast($"سنة سعيدة 🎆 أهلاً بالسنة الجديدة! +{CountdownReward} ج.م");
   if(AudioManager.I){ AudioManager.I.Cash();
     AudioManager.I.PlayAt(Centre,"claps",1f,1f); }
   if(pill&&!JobActive&&!ConcertActive)pill.SetActive(false);
   RefreshPanel(); }
  public bool JoinConcert(){
   if(ConcertActive)return false;
   ConcertActive=true; ConcertLeft=18f;
   pillT=0f; UpdatePill(0f);
   Toast("الحفلة شغالة 🎤 ارقص مع الجمهور لحد آخر الأغنية");
   if(AudioManager.I)AudioManager.I.PlayAt(StagePos,"claps",0.9f,1f);
   RefreshPanel(); return true; }
  public void DebugStepConcert(float dt)=>StepConcert(dt);
  void StepConcert(float dt){
   if(!ConcertActive)return;
   ConcertLeft-=dt;
   if(ConcertLeft>0f)return;
   ConcertActive=false;
   var d=SaveSystem.Data;
   EconomySystem.Earn(ConcertReward,"newyear concert");
   EconomySystem.AddXp(50);
   d.nyConcerts++; d.nyEarned+=ConcertReward; SaveSystem.Save();
   StartFireworks(6);
   Toast($"الأغنية خلصت والجمهور مولع 🎤 +{ConcertReward} ج.م");
   if(AudioManager.I)AudioManager.I.Cash();
   if(pill&&!JobActive&&!CountdownActive)pill.SetActive(false);
   RefreshPanel(); }
  public bool StartJob(){
   if(JobActive)return false;
   jobIdx=SaveSystem.Data.nyJobs%JobNames.Length;
   jobStage=1; jobTimeLeft=330f;
   if(gateRing){ gateRing.SetActive(true);
     gateRing.transform.position=JobTarget+Vector3.up*0.09f; }
   pillT=0f; UpdatePill(0f);
   Toast($"طلب رأس السنة 🎆 هات {JobName} من {JobShops[jobIdx]} ووصّله لبوابة الحفلة على الكورنيش • الأجر {JobPay} ج.م");
   RefreshPanel(); return true; }
  void BuildCargo(){
   if(cargoRoot)Destroy(cargoRoot);
   cargoRoot=new GameObject("NewYearCargo");
   var t=cargoRoot.transform;
   if(jobIdx==0){ // celebration cake with candles
     Cyl("NewYearCargoCakeBase",new Vector3(0f,0.12f,0f),0.95f,0.24f,
       White,t);
     Cyl("NewYearCargoCakeMid",new Vector3(0f,0.38f,0f),0.72f,0.28f,
       Pink,t);
     Cyl("NewYearCargoCakeTop",new Vector3(0f,0.64f,0f),0.48f,0.24f,
       Cream,t);
     for(int i=0;i<5;i++){ float a=i*1.26f;
       Cyl("NewYearCargoCandle",new Vector3(Mathf.Cos(a)*0.16f,0.88f,
         Mathf.Sin(a)*0.16f),0.06f,0.26f,Gold,t,true); } }
   else if(jobIdx==1){ // crate of celebration drinks
     Box("NewYearCargoCrate",new Vector3(0f,0.28f,0f),
       new Vector3(0.95f,0.55f,0.95f),Wood,t);
     for(int i=0;i<6;i++)
       Cyl("NewYearCargoBottle",new Vector3(-0.3f+(i%3)*0.3f,0.82f,
         -0.22f+(i/3)*0.44f),0.2f,0.55f,
         new[]{Orange,Red,Teal}[i%3],t); }
   else{ // stacked gift boxes with ribbons
     for(int i=0;i<3;i++){
       float s=0.9f-i*0.2f;
       Box("NewYearCargoGift",new Vector3(0f,0.28f+i*0.52f,0f),
         new Vector3(s,0.5f,s),new[]{Purple,Red,Teal}[i],t);
       Box("NewYearCargoRibbon",new Vector3(0f,0.55f+i*0.52f,0f),
         new Vector3(s+0.04f,0.08f,0.2f),Gold,t,true); } } }
  public void DebugStepJob(float dt)=>StepJob(dt);
  void StepJob(float dt){
   if(!JobActive)return;
   jobTimeLeft-=dt;
   if(jobTimeLeft<=0f){
     jobStage=0;
     if(cargoRoot)cargoRoot.SetActive(false);
     if(gateRing)gateRing.SetActive(false);
     Toast("طلب رأس السنة فات وقته، خد طلب جديد من الحفلة 🎆");
     RefreshPanel(); return; }
   Vector3 pp=player?player.transform.position:Vector3.zero;
   if(jobStage==2&&cargoRoot&&player){
     Vector3 back=player.Riding&&player.bike
       ?-player.bike.transform.forward:-player.transform.forward;
     back.y=0f;
     cargoRoot.transform.position=pp+back.normalized*0.95f
       +Vector3.up*1.45f;
     cargoRoot.transform.rotation=Quaternion.Euler(0f,
       player.transform.eulerAngles.y,0f); }
   if(Vector3.Distance(pp,JobTarget)>7.5f)return;
   if(jobStage==1){
     jobStage=2; BuildCargo();
     if(gateRing)gateRing.transform.position=Gate+Vector3.up*0.09f;
     Toast($"استلمت {JobName} 🎆 وصّله لبوابة الحفلة على الكورنيش");
     if(AudioManager.I)AudioManager.I.Pickup(); }
   else{
     jobStage=0;
     if(cargoRoot)cargoRoot.SetActive(false);
     if(gateRing)gateRing.SetActive(false);
     if(pill&&!CountdownActive&&!ConcertActive)pill.SetActive(false);
     var d=SaveSystem.Data;
     EconomySystem.Earn(JobPay,"newyear job");
     EconomySystem.AddXp(45);
     d.nyJobs++; d.nyEarned+=JobPay; SaveSystem.Save();
     jobIdx=d.nyJobs%JobNames.Length;
     Toast($"طلب رأس السنة وصل الحفلة 🎆 +{JobPay} ج.م");
     if(AudioManager.I)AudioManager.I.Cash();
     RefreshPanel(); } }
  public bool TakePhoto(){
   Vector3 pp=player?player.transform.position:Vector3.zero;
   if(Vector3.Distance(pp,PhotoSpot)>18f){
     Toast("روح ركن الصور عند قوس السنة الأول 📸"); return false; }
   if(photoCooldown>0f)return false;
   photoCooldown=3f; flashT=0.35f;
   if(flashGo)flashGo.SetActive(true);
   var d=SaveSystem.Data; d.nyPhotos++;
   int pay=30; EconomySystem.Earn(pay,"newyear photo");
   EconomySystem.AddXp(10); d.nyEarned+=pay; SaveSystem.Save();
   try{
     var cam=Camera.main;
     if(cam&&Screen.width>0&&Screen.height>0){
       string dir=System.IO.Path.Combine(
         Application.persistentDataPath,"Screenshots");
       System.IO.Directory.CreateDirectory(dir);
       var rt=new RenderTexture(Screen.width,Screen.height,24);
       var prev=cam.targetTexture; cam.targetTexture=rt; cam.Render();
       RenderTexture.active=rt;
       var shot=new Texture2D(Screen.width,Screen.height,
         TextureFormat.RGB24,false);
       shot.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
       shot.Apply();
       cam.targetTexture=prev; RenderTexture.active=null;
       Destroy(rt);
       System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir,
         "newyear-photo-"+d.nyPhotos+".png"),shot.EncodeToPNG());
       Destroy(shot); } }catch{}
   Toast($"صورة رأس السنة اتاخدت 📸 +{pay} ج.م • صورك {d.nyPhotos}");
   if(AudioManager.I)AudioManager.I.Pickup();
   RefreshPanel(); return true; }
  public bool BuyHat(){
   var d=SaveSystem.Data;
   if(d.money<60){ Toast("طقية الحفلة بـ60 ج.م، فلوسك مش مكفية 🎉");
     return false; }
   EconomySystem.Spend(60);
   d.nyHats++; SaveSystem.Save();
   AttachBikeHat();
   Toast($"اشتريت طقية الحفلة 🎉 اتعلّقت على الموتوسيكل • طقياتك {d.nyHats}");
   if(AudioManager.I)AudioManager.I.Pickup();
   RefreshPanel(); return true; }
  void AttachBikeHat(){
   if(!player||!player.bike)return;
   if(bikeHat)Destroy(bikeHat.gameObject);
   var go=new GameObject("NewYearBikeHat");
   go.transform.SetParent(player.bike.transform,false);
   go.transform.localPosition=new Vector3(-0.55f,1.5f,0.7f);
   bikeHat=go.transform;
   Cyl("NewYearHatCone",Vector3.zero,0.42f,0.65f,Purple,bikeHat,true);
   Sph("NewYearHatBall",new Vector3(0f,0.42f,0f),Vector3.one*0.24f,
     Gold,bikeHat,true); }
  // ---- live loop ----
  void Update(){
   float dt=Time.deltaTime;
   visT-=dt;
   if(visT<=0f){ visT=0.4f;
     Vector3 pp=player?player.transform.position:Vector3.zero;
     Vector3 cp=Camera.main?Camera.main.transform.position:pp;
     float nearDist=Mathf.Min(Vector3.Distance(pp,Centre),
       Vector3.Distance(cp,Centre));
     visible=nearDist<240f||JobActive||CountdownActive;
     bool crowdVisible=nearDist<95f||ConcertActive||CountdownActive;
     if(root&&root.activeSelf!=visible)root.SetActive(visible);
     if(peopleRoot&&peopleRoot.activeSelf!=crowdVisible)
       peopleRoot.SetActive(crowdVisible);
     if(laserRoot&&laserRoot.activeSelf!=crowdVisible)
       laserRoot.SetActive(crowdVisible); }
   if(panel&&panel.activeSelf){
     panelT-=dt;
     if(panelT<=0f){ panelT=0.6f; RefreshPanel(); }
     FitPanel(panel,780f,680f); }
   if(photoCooldown>0f)photoCooldown-=dt;
   if(flashT>0f){ flashT-=dt;
     if(flashT<=0f&&flashGo)flashGo.SetActive(false); }
   float hour=SaveSystem.Data!=null?SaveSystem.Data.dayTime:12f;
   float night=(hour>17.8f||hour<5.6f)?1f:0.35f;
   foreach(var li in lamps) if(li)li.intensity=18f*night;
   StepCountdown(dt); StepConcert(dt); StepJob(dt); StepFireworks(dt);
   UpdatePill(dt);
   if(!visible)return;
   // lasers sweep over crowd and Nile
   for(int i=0;i<lasers.Count;i++){
     float sway=Mathf.Sin(Time.time*0.9f+i*1.7f)*38f;
     float lift=14f+Mathf.Sin(Time.time*0.7f+i*2.3f)*10f;
     lasers[i].localRotation=Quaternion.Euler(-lift,
       (i%2==0?24f:-24f)+sway,0f); }
   // LED backdrop colour cycle
   ledT+=dt;
   Color[] ledCols={Magenta,Cyan,Gold,Purple,Sky,Pink};
   for(int i=0;i<ledMats.Count;i++){
     Color c=ledCols[(i+(int)(ledT*2f))%6];
     ledMats[i].color=c;
     ledMats[i].SetColor("_EmissionColor",c*0.85f); }
   float hype=(ConcertActive||CountdownActive)?2.2f:1f;
   foreach(var p in people){
     if(!p.go||!p.go.activeInHierarchy)continue;
     float bounce=Mathf.Abs(Mathf.Sin(Time.time*3.1f*hype+p.ph))
       *(p.band?0.05f:0.11f*hype);
     p.go.transform.localPosition=p.home+Vector3.up*bounce;
     p.go.transform.localRotation=Quaternion.Euler(0f,
       p.yaw+Mathf.Sin(Time.time*1.6f*hype+p.ph)*(p.band?10f:18f),0f); } }
  void FitPanel(GameObject p,float w,float h){
   Vector2 s=HUD.CanvasSize(p.transform);
   float sc=Mathf.Min(1f,Mathf.Min((s.x-16f)/w,(s.y-16f)/h));
   p.transform.localScale=Vector3.one*Mathf.Max(0.4f,sc); }
  void UpdatePill(float dt){
   if(!pill)return;
   bool show=CountdownActive||ConcertActive||JobActive;
   if(pill.activeSelf!=show)pill.SetActive(show);
   if(!show)return;
   pillT-=dt; if(pillT>0f)return; pillT=0.2f;
   Vector3 pp=player?player.transform.position:Vector3.zero;
   if(CountdownActive){
     pillTitle.text=ArabicShaper.Shape("🎆 العد التنازلي");
     pillBody.text=ArabicShaper.Shape(
       $"{Mathf.CeilToInt(CountdownLeft)}\nالسنة الجديدة جاية!"); }
   else if(ConcertActive){
     pillTitle.text=ArabicShaper.Shape("🎤 الحفلة شغالة");
     pillBody.text=ArabicShaper.Shape(
       $"ارقص مع الجمهور\nباقي {(int)ConcertLeft} ث على آخر الأغنية"); }
   else{
     pillTitle.text=ArabicShaper.Shape("🎆 طلب رأس السنة");
     pillBody.text=ArabicShaper.Shape(
       (jobStage==1
         ?$"هات {JobName} من {JobShops[jobIdx]}"
         :$"وصّل {JobName} لبوابة الحفلة")
       +$"\nالأجر {JobPay} ج.م • على بعد "
       +$"{(int)Vector3.Distance(pp,JobTarget)} م"); } }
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
   img.color=new Color(.10f,.06f,.22f,.97f);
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
   pill=new GameObject("HudPill_NewYear270");
   pill.transform.SetParent(rootC,false);
   var prt=pill.AddComponent<RectTransform>();
   prt.anchorMin=prt.anchorMax=new Vector2(0f,0.5f);
   prt.pivot=new Vector2(0f,0.5f);
   prt.anchoredPosition=new Vector2(14f,40f);
   prt.sizeDelta=new Vector2(252f,118f);
   var pimg=pill.AddComponent<Image>();
   pimg.sprite=Bootstrap.RoundedSprite; pimg.type=Image.Type.Sliced;
   pimg.color=new Color(.12f,.07f,.26f,.90f); pimg.raycastTarget=false;
   Bootstrap.PanelOutline(pill);
   pillTitle=Bootstrap.Txt(pill.transform,"",20,new Vector2(.5f,1f),
     new Vector2(0f,-24f),new Color(1f,.85f,.5f));
   pillTitle.name="NewYearPillTitle270";
   pillTitle.rectTransform.sizeDelta=new Vector2(240f,32f);
   pillTitle.raycastTarget=false;
   pillBody=Bootstrap.Txt(pill.transform,"",18,new Vector2(.5f,1f),
     new Vector2(0f,-72f),Color.white);
   pillBody.name="NewYearPillBody270";
   pillBody.rectTransform.sizeDelta=new Vector2(240f,58f);
   pillBody.lineSpacing=1.15f; pillBody.raycastTarget=false;
   pill.SetActive(false);
   panel=MakePanel(rootC,"NewYearPanel270");
   Bootstrap.ArtBanner(panel.transform,"achievements-banner",
     new Vector2(.5f,.5f),new Vector2(0f,282f),new Vector2(744f,88f),
     .95f,.45f);
   var logo=new GameObject("NewYearLogo270");
   logo.transform.SetParent(panel.transform,false);
   var lrt=logo.AddComponent<RectTransform>();
   lrt.anchorMin=lrt.anchorMax=new Vector2(.5f,.5f);
   lrt.anchoredPosition=new Vector2(332f,282f);
   lrt.sizeDelta=new Vector2(64f,64f);
   var limg=logo.AddComponent<Image>();
   limg.sprite=Bootstrap.Art("wasselha-logo"); limg.raycastTarget=false;
   titleText=Bootstrap.Txt(panel.transform,"حفلة رأس السنة 🎆",34,
     new Vector2(.5f,.5f),new Vector2(-34f,282f),Bootstrap.BrandCream);
   titleText.name="NewYearTitle270";
   titleText.font=Bootstrap.DisplayFont;
   titleText.rectTransform.sizeDelta=new Vector2(600f,52f);
   titleText.raycastTarget=false;
   statsText=Bootstrap.Txt(panel.transform,"",20,new Vector2(.5f,.5f),
     new Vector2(0f,168f),Bootstrap.BrandCream);
   statsText.name="NewYearStats270";
   statsText.rectTransform.sizeDelta=new Vector2(736f,128f);
   statsText.lineSpacing=1.15f; statsText.raycastTarget=false;
   var count=MkBtn(panel.transform,"العد التنازلي 🎆",
     new Vector2(188f,58f),new Vector2(356f,62f),Purple,
     ()=>{ Close(); StartCountdown(); },"NewYearCountBtn270");
   countBtnText=count.GetComponentInChildren<Text>();
   MkBtn(panel.transform,"احضر الحفلة 🎤",
     new Vector2(-188f,58f),new Vector2(356f,62f),Pink,
     ()=>{ Close(); JoinConcert(); },"NewYearConcertBtn270");
   var job=MkBtn(panel.transform,"طلب رأس السنة 🎆",
     new Vector2(188f,-22f),new Vector2(356f,62f),Orange,
     ()=>{ Close(); StartJob(); },"NewYearJobBtn270");
   jobBtnText=job.GetComponentInChildren<Text>();
   MkBtn(panel.transform,"اتصور عند القوس 📸",
     new Vector2(-188f,-22f),new Vector2(356f,62f),Teal,
     ()=>{ Close(); TakePhoto(); },"NewYearPhotoBtn270");
   MkBtn(panel.transform,"اشتري طقية الحفلة 🎉 60 ج.م",
     new Vector2(188f,-102f),new Vector2(356f,62f),Red,
     ()=>BuyHat(),"NewYearHatBtn270");
   MkBtn(panel.transform,"روح للحفلة 🗺️",
     new Vector2(-188f,-102f),new Vector2(356f,62f),
     Bootstrap.BrandNavySoft,()=>{ Close();
       Toast("الحفلة على كورنيش النيل، مسرح وليزر وألعاب نارية فوق المية 🎆"); },
     "NewYearGoBtn270");
   MkBtn(panel.transform,"اقفل ✕",new Vector2(0f,-196f),
     new Vector2(230f,54f),new Color(.62f,.16f,.16f),Close,
     "NewYearClose270");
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
   if(!JobActive)jobIdx=d.nyJobs%JobNames.Length;
   if(titleText)titleText.text=ArabicShaper.Shape("حفلة رأس السنة 🎆");
   if(statsText)statsText.text=ArabicShaper.Shape(
     $"المسرح على كورنيش النيل: مغني وفرقة وليزر وألعاب نارية 🎆\n"
     +$"عد تنازلي خلصته {d.nyCountdown} • حفلات {d.nyConcerts} • صور {d.nyPhotos}\n"
     +$"طلبات رأس السنة {d.nyJobs} • طقياتك {d.nyHats} • كسبت {d.nyEarned} ج.م\n"
     +(CountdownActive?$"العد التنازلي شغال: {Mathf.CeilToInt(CountdownLeft)}"
       :ConcertActive?"الحفلة شغالة، الجمهور بيرقص مع الفرقة"
       :JobActive?$"طلب رأس السنة شغال: {JobName} • {JobPay} ج.م"
       :"اختار: عد تنازلي، حفلة، طلب، صورة أو طقية"));
   if(countBtnText)countBtnText.text=ArabicShaper.Shape(CountdownActive
     ?$"العد شغال {Mathf.CeilToInt(CountdownLeft)} 🎆":"العد التنازلي 🎆");
   if(jobBtnText)jobBtnText.text=ArabicShaper.Shape(JobActive
     ?$"طلب شغال 🎆 {JobPay} ج.م"
     :$"طلب رأس السنة 🎆 {JobName} • {JobPay} ج.م");
   foreach(var b in panel.GetComponentsInChildren<Button>(true)){
     var lbl=b.GetComponentInChildren<Text>(); if(!lbl)continue;
     if(b.name=="NewYearConcertBtn270")lbl.text=
       ArabicShaper.Shape("احضر الحفلة 🎤");
     else if(b.name=="NewYearPhotoBtn270")lbl.text=
       ArabicShaper.Shape("اتصور عند القوس 📸");
     else if(b.name=="NewYearHatBtn270")lbl.text=
       ArabicShaper.Shape("اشتري طقية الحفلة 🎉 60 ج.م");
     else if(b.name=="NewYearGoBtn270")lbl.text=
       ArabicShaper.Shape("روح للحفلة 🗺️");
     else if(b.name=="NewYearClose270")lbl.text=
       ArabicShaper.Shape("اقفل ✕"); } }
  void Toast(string m){ if(UI.Toast.I)UI.Toast.I.Show(m); }
 }
}
