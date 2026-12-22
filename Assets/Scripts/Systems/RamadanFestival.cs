using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player;
using OjolEgypt.City; using OjolEgypt.UI;
namespace OjolEgypt.Systems {
 // p269 HUGE LEAP 75: RAMADAN NIGHT FESTIVAL at Masjid El-Nour
 // (mosque block centre -39,117; courtyard z 85..114 south of hall).
 // Fanous market stalls both sides of the courtyard, long iftar
 // tables (ma'idat rahman) with dates/juice/plates, taraweeh rows on
 // prayer mats facing the hall with a synchronised bow, a walking
 // mesaharati with drum+lantern you escort round the block, the
 // iftar cannon on its platform (flash, smoke, recoil, sunset
 // bonus), special Ramadan jobs (kunafa / iftar trays / fanous),
 // buyable fanous for the bike, crescent + fanous strings + warm
 // point lights so the district glows at night. Ready-model people
 // only; nothing parks on sidewalks (mesaharati walks the asphalt
 // lanes, stalls/tables stand inside the courtyard). Roots sleep
 // when far, static decor merged.
 [DefaultExecutionOrder(947)]
 public class RamadanFestival : MonoBehaviour {
  public static RamadanFestival I;
  public PlayerController player;
  public static readonly Vector3 Centre=new Vector3(-39f,0f,99f);
  public static readonly Vector3 Gate=new Vector3(-39f,0f,86f);
  public static readonly Vector3 CannonPos=new Vector3(-14f,0f,88f);
  public const int StallCount=12, TableCount=6, TaraweehCount=24;
  public const int GateCount=6, CannonReward=120, MesaharatiReward=300;
  public bool PanelOpen=>panel&&panel.activeSelf;
  public bool MesaharatiActive{get;private set;}
  public int GatesGot{get;private set;}
  public float MesaharatiTimeLeft{get;private set;}
  public Vector3 NextGate=>GatesGot<GateCount?GatePts[GatesGot]:Gate;
  public Vector3 MesaharatiPos=>mesaT?mesaT.position:Vector3.zero;
  public bool JobActive=>jobStage>0;
  public int JobStage=>jobStage;
  public string JobName=>JobNames[jobIdx];
  public int JobPay=>JobPays[jobIdx];
  public Vector3 JobTarget=>jobStage==1?JobPickups[jobIdx]:Gate;
  public bool TaraweehActive{get;private set;}
  public float TaraweehLeft{get;private set;}
  public int CannonShots{get;private set;}
  public bool CannonFlashOn=>flashGo&&flashGo.activeSelf;
  public int Pieces{get;private set;}
  public int PeopleVisible{ get{ int n=0;
    foreach(var p in people) if(p.go&&p.go.activeInHierarchy)n++;
    return n; } }
  static readonly string[] JobNames=
    {"صينية كنافة","صواني إفطار","فوانيس السوق"};
  static readonly string[] JobShops=
    {"حلواني السعادة","مطبخ الحارة","سوق الفوانيس"};
  static readonly int[] JobPays={210,240,180};
  static readonly Vector3[] JobPickups={
    new Vector3(162f,0f,152.8f),new Vector3(3.2f,0f,-39f),
    new Vector3(39f,0f,39f)};
  // mesaharati route: asphalt lanes round the mosque block
  static readonly Vector3[] Route={
    new Vector3(-74.8f,0f,81.2f),new Vector3(-3.2f,0f,81.2f),
    new Vector3(-3.2f,0f,152.8f),new Vector3(-74.8f,0f,152.8f),
    new Vector3(-74.8f,0f,81.2f)};
  static readonly Vector3[] GatePts={
    new Vector3(-39f,0f,81.2f),new Vector3(-3.2f,0f,117f),
    new Vector3(-39f,0f,152.8f),new Vector3(-74.8f,0f,117f),
    new Vector3(-39f,0f,81.2f),new Vector3(-3.2f,0f,81.2f)};
  static float RouteLength{ get{ float s=0f;
    for(int i=1;i<Route.Length;i++)s+=Vector3.Distance(Route[i-1],Route[i]);
    return s; } }
  static void SampleRoute(float dist,out Vector3 pos,out Vector3 fwd){
   float d=Mathf.Repeat(dist,RouteLength);
   for(int i=1;i<Route.Length;i++){
     float len=Vector3.Distance(Route[i-1],Route[i]);
     if(d>len){ d-=len; continue; }
     pos=Vector3.Lerp(Route[i-1],Route[i],len>0f?d/len:0f);
     fwd=(Route[i]-Route[i-1]).normalized; return; }
   pos=Route[0]; fwd=Vector3.right; }
  class Person{ public GameObject go; public float ph; public Vector3 home;
   public float yaw; public bool praying; }
  readonly List<Person> people=new List<Person>();
  readonly List<Light> lamps=new List<Light>();
  GameObject root,peopleRoot,gateRing,cargoRoot,panel,pill,flashGo,smokeGo;
  Transform mesaT,cannonBarrel,bikeFanous;
  ParticleSystem smoke;
  Text statsText,titleText,pillTitle,pillBody,jobBtnText,mesaBtnText;
  float visT,panelT,pillT,mesaDist,drumT,jobTimeLeft,cannonCooldown;
  float flashT,recoilT,taraweehT;
  int jobStage,jobIdx;
  bool visible;
  static readonly Color Navy=new Color(.07f,.13f,.28f),
   Orange=new Color(.96f,.45f,.08f), Cream=new Color(.96f,.92f,.82f),
   White=new Color(.97f,.95f,.90f), Green=new Color(.06f,.40f,.28f),
   GreenD=new Color(.04f,.28f,.20f), Teal=new Color(.05f,.45f,.46f),
   Gold=new Color(.88f,.66f,.20f), Glow=new Color(1f,.78f,.38f),
   Red=new Color(.72f,.16f,.20f), Wood=new Color(.45f,.32f,.20f),
   WoodD=new Color(.33f,.22f,.14f), Steel=new Color(.55f,.58f,.62f),
   Dark=new Color(.13f,.13f,.16f), Purple=new Color(.48f,.25f,.72f),
   Pink=new Color(.92f,.35f,.58f), Sky=new Color(.35f,.65f,.95f),
   Dates=new Color(.38f,.20f,.10f), Juice=new Color(.62f,.10f,.22f);
  readonly Dictionary<Color,Material> mats=new Dictionary<Color,Material>();
  Material Mat(Color c,bool glow=false){
   var key=glow?new Color(c.r,c.g,c.b,0.5f):c;
   if(!mats.TryGetValue(key,out var m)){
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")
      ??Shader.Find("Standard"));
    m.color=c; if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",0.25f);
    if(glow){ m.EnableKeyword("_EMISSION");
      m.SetColor("_EmissionColor",c*1.7f); }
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
  void Beam(Transform parent,Vector3 a,Vector3 b,float thick,Color c){
   Vector3 mid=(a+b)*0.5f,dir=b-a; float len=dir.magnitude;
   var g=Box("RamadanBeam",mid,new Vector3(thick,thick,len),c,parent);
   if(len>0.01f)g.transform.localRotation=
     Quaternion.LookRotation(dir.normalized); }
  void Sign(Transform parent,string text,Vector3 p,float rotY,
      float h,float w)=>CityGenerator.SignText(parent,text,p,rotY,h,w);
  void Point(Vector3 at,string prompt,System.Action use){
   var go=new GameObject("RamadanInteract");
   go.transform.SetParent(transform,false); go.transform.position=at;
   var ip=go.AddComponent<InteractPoint>();
   ip.prompt=prompt; ip.onUse=use; ip.player=player;
   ip.needsOnFoot=true; }
  void Awake(){ I=this; }
  void Start(){ var rngState=Random.state;
   SaveSystem.EnsureLoaded();
   jobIdx=SaveSystem.Data.ramJobs%JobNames.Length;
   BuildFestival(); BuildPeople(); BuildCannonFx(); BuildGateRing();
   BuildUI(); PlaceMesaharati();
   Point(Gate+new Vector3(0f,0f,-2f),"مهرجان رمضان 🌙",Open);
   Point(CannonPos+new Vector3(-2.5f,0f,-1f),"مدفع الإفطار 💥",
     ()=>FireCannon());
   Point(new Vector3(-39f,0f,104f),"صلاة التراويح 🕌",
     ()=>JoinTaraweeh());
   Point(new Vector3(-63f,0f,99f),"سوق الفوانيس 🏮",()=>BuyFanous());
   if(root)root.SetActive(false);
   if(peopleRoot)peopleRoot.SetActive(false);
   Random.state=rngState; }
  // ---- festival decor inside the mosque courtyard ----
  void Fanous(Transform t,Vector3 p,float s,Color c){
   Cyl("RamadanFanousCap",p+Vector3.up*0.34f*s,0.42f*s,0.12f*s,Gold,t);
   Cyl("RamadanFanousBody",p,0.38f*s,0.55f*s,c,t,true);
   Cyl("RamadanFanousBase",p-Vector3.up*0.32f*s,0.32f*s,0.1f*s,Gold,t);
   Sph("RamadanFanousFinial",p-Vector3.up*0.48f*s,
     Vector3.one*0.14f*s,Glow,t,true); }
  void Stall(Transform t,Vector3 p,float face,string sign,Color cloth,int seed){
   // wooden stall: counter, posts, striped canopy, hanging fanous
   Box("RamadanStallCounter",p+Vector3.up*0.55f,
     new Vector3(3.6f,1.1f,1.4f),Wood,t);
   Box("RamadanStallTop",p+Vector3.up*1.14f,
     new Vector3(3.8f,0.1f,1.6f),cloth,t);
   foreach(float px in new[]{-1.7f,1.7f}) foreach(float pz in new[]{-0.65f,0.65f})
     Cyl("RamadanStallPost",p+new Vector3(px,1.7f,pz),0.12f,3.4f,WoodD,t);
   for(int i=0;i<5;i++)
     Box("RamadanStallCanopy",p+new Vector3(-1.6f+i*0.8f,3.45f,0f),
       new Vector3(0.82f,0.09f,2.3f),i%2==0?cloth:Cream,t);
   Color[] fc={Glow,Red,Teal,Purple,Pink,Orange};
   for(int i=0;i<5;i++){
     Vector3 hp=p+new Vector3(-1.5f+i*0.75f,2.55f,face*0.95f);
     Beam(t,hp+Vector3.up*0.75f,hp+Vector3.up*0.3f,0.035f,Dark);
     Fanous(t,hp,0.85f,fc[(i+seed)%6]); }
   for(int i=0;i<4;i++)
     Fanous(t,p+new Vector3(-1.3f+i*0.85f,1.55f,face*0.45f),0.62f,
       fc[(i+seed+2)%6]);
   Box("RamadanStallBoard",p+new Vector3(0f,3.0f,face*1.02f),
     new Vector3(3.4f,0.62f,0.14f),Green,t);
   Sign(t,sign,p+new Vector3(0f,3.0f,face*1.12f),face>0?180f:0f,0.4f,3.1f);
   // crates of dates / juice bottles beside the counter
   Box("RamadanStallCrate",p+new Vector3(-2.2f,0.3f,0.4f),
     new Vector3(0.9f,0.6f,0.9f),Wood,t);
   Sph("RamadanStallDates",p+new Vector3(-2.2f,0.72f,0.4f),
     new Vector3(0.75f,0.4f,0.75f),Dates,t);
   for(int i=0;i<3;i++)
     Cyl("RamadanStallJuice",p+new Vector3(2.15f,0.45f,-0.5f+i*0.5f),
       0.34f,0.9f,i%2==0?Juice:Orange,t); }
  void IftarTable(Transform t,Vector3 p){
   Box("RamadanIftarTop",p+Vector3.up*0.78f,
     new Vector3(1.5f,0.1f,7.4f),White,t);
   Box("RamadanIftarRunner",p+Vector3.up*0.72f,
     new Vector3(1.56f,0.08f,7.4f),Red,t);
   for(int l=0;l<4;l++)
     Box("RamadanIftarLeg",p+new Vector3(l%2==0?-0.6f:0.6f,0.36f,
       -3.2f+(l/2)*6.4f),new Vector3(0.1f,0.72f,0.1f),WoodD,t);
   foreach(float bx in new[]{-1.25f,1.25f}){
     Box("RamadanIftarBench",p+new Vector3(bx,0.45f,0f),
       new Vector3(0.4f,0.09f,7.4f),Wood,t);
     foreach(float bz in new[]{-3f,3f})
       Box("RamadanIftarBenchLeg",p+new Vector3(bx,0.22f,bz),
         new Vector3(0.34f,0.44f,0.12f),WoodD,t); }
   for(int i=0;i<6;i++){ float pz=-3f+i*1.2f;
     Cyl("RamadanIftarPlate",p+new Vector3(-0.4f,0.86f,pz),
       0.44f,0.05f,White,t);
     Sph("RamadanIftarFood",p+new Vector3(-0.4f,0.93f,pz),
       new Vector3(0.34f,0.2f,0.34f),i%2==0?Orange:Dates,t);
     Cyl("RamadanIftarPlate2",p+new Vector3(0.4f,0.86f,pz),
       0.44f,0.05f,White,t);
     Cyl("RamadanIftarJuice",p+new Vector3(0f,0.98f,pz+0.32f),
       0.15f,0.34f,i%2==0?Juice:Orange,t); }
   // big serving pots at both ends
   foreach(float pz in new[]{-3.9f,3.9f}){
     Cyl("RamadanIftarPot",p+new Vector3(0f,0.45f,pz),0.95f,0.9f,Steel,t);
     Cyl("RamadanIftarPotLid",p+new Vector3(0f,0.95f,pz),1.0f,0.12f,Gold,t); } }
  void BuildFestival(){
   root=new GameObject("RamadanFestivalRoot");
   root.transform.SetParent(transform,false);
   root.transform.position=Centre;
   var t=root.transform;
   // entrance arch over the courtyard path, signed both faces
   foreach(float ax in new[]{-4.4f,4.4f}){
     Cyl("RamadanArchPillar",new Vector3(ax,3f,-8.5f),0.8f,6f,Cream,t);
     Cyl("RamadanArchBand",new Vector3(ax,4.9f,-8.5f),0.95f,0.45f,Green,t);
     Fanous(t,new Vector3(ax*0.82f,4.1f,-9.3f),1.15f,Glow); }
   Box("RamadanArchTop",new Vector3(0f,6.35f,-8.5f),
     new Vector3(10.4f,1.15f,0.7f),GreenD,t);
   Box("RamadanArchTrim",new Vector3(0f,7.02f,-8.5f),
     new Vector3(10.7f,0.2f,0.8f),Gold,t,true);
   Sign(t,"رمضان كريم",new Vector3(0f,6.35f,-8.98f),0f,0.8f,8.5f);
   Sign(t,"ليالي رمضان",new Vector3(0f,6.35f,-8.02f),180f,0f+0.8f,8.5f);
   // crescent + star over the arch
   Vector3 cc=new Vector3(0f,9.3f,-8.5f);
   for(int i=0;i<14;i++){ float a=Mathf.Lerp(-2.25f,2.25f,i/13f);
     Sph("RamadanCrescent",cc+new Vector3(Mathf.Sin(a)*1.8f,
       Mathf.Cos(a)*1.8f,0f),Vector3.one*0.42f,Gold,t,true); }
   Box("RamadanStarH",cc+new Vector3(0.95f,0.4f,0f),
     new Vector3(1.05f,0.24f,0.24f),Glow,t,true);
   Box("RamadanStarV",cc+new Vector3(0.95f,0.4f,0f),
     new Vector3(0.24f,1.05f,0.24f),Glow,t,true);
   // fanous market: 6 stalls each side facing the centre path
   string[] signs={"فوانيس","تمر وعصير","كنافة","ياميش","قطايف","حلويات"};
   Color[] cloths={Red,Green,Purple,Orange,Teal,Pink};
   for(int i=0;i<6;i++){ float z=-10.5f+i*4.6f;
     Stall(t,new Vector3(-24f,0f,z),1f,signs[i],cloths[i],i);
     Stall(t,new Vector3(24f,0f,z),-1f,signs[(i+3)%6],cloths[(i+2)%6],i+3); }
   // iftar tables inside the stalls, both sides
   for(int i=0;i<3;i++){ float z=-8f+i*8.4f;
     IftarTable(t,new Vector3(-14.5f,0f,z));
     IftarTable(t,new Vector3(14.5f,0f,z)); }
   Sign(t,"مائدة الرحمن",new Vector3(-14.5f,3.2f,-11.4f),0f,0.5f,5.2f);
   Box("RamadanMaidaBoard",new Vector3(-14.5f,3.2f,-11.22f),
     new Vector3(5.6f,0.85f,0.16f),Green,t);
   Sign(t,"مائدة الرحمن",new Vector3(14.5f,3.2f,-11.4f),0f,0.5f,5.2f);
   Box("RamadanMaidaBoard2",new Vector3(14.5f,3.2f,-11.22f),
     new Vector3(5.6f,0.85f,0.16f),Green,t);
   // taraweeh prayer mats: 3 rows facing the hall (north)
   Color[] matCols={Red,Green,Purple,Teal};
   for(int row=0;row<3;row++) for(int i=0;i<8;i++){
     float x=-7.7f+i*2.2f, z=6f+row*3.1f;
     Box("RamadanPrayerMat",new Vector3(x,0.09f,z),
       new Vector3(1.5f,0.06f,2.5f),matCols[(i+row)%4],t);
     Box("RamadanPrayerMatArch",new Vector3(x,0.13f,z+0.85f),
       new Vector3(0.9f,0.05f,0.55f),Gold,t); }
   Sign(t,"صلاة التراويح",new Vector3(0f,3.1f,14.6f),0f,0.55f,6.5f);
   Box("RamadanTaraweehBoard",new Vector3(0f,3.1f,14.78f),
     new Vector3(6.9f,0.95f,0.16f),GreenD,t);
   foreach(float px in new[]{-3.6f,3.6f})
     Cyl("RamadanTaraweehPost",new Vector3(px,1.55f,14.7f),0.14f,3.1f,WoodD,t);
   // fanous strings across the courtyard (night glow)
   Color[] fc={Glow,Red,Teal,Orange,Purple};
   for(int row=0;row<5;row++){ float z=-11f+row*6.2f;
     Vector3 a=new Vector3(-27f,7.4f,z),b=new Vector3(27f,7.4f,z);
     Vector3 prev=a;
     for(int i=1;i<=10;i++){ float tt=i/10f;
       Vector3 p=Vector3.Lerp(a,b,tt);
       p.y-=Mathf.Sin(tt*Mathf.PI)*1.0f;
       Beam(t,prev,p,0.04f,Dark); prev=p; }
     for(int i=0;i<13;i++){ float tt=(i+0.5f)/13f;
       Vector3 p=Vector3.Lerp(a,b,tt);
       p.y-=Mathf.Sin(tt*Mathf.PI)*1.0f+0.55f;
       Fanous(t,p,0.72f,fc[(i+row)%5]); } }
   // warm light pools + 4 real point lights (sleep with the root)
   foreach(var lp in new[]{new Vector3(-18f,0f,-4f),
       new Vector3(18f,0f,-4f),new Vector3(0f,0f,8f),
       new Vector3(0f,0f,-12f)}){
     var disc=Cyl("RamadanGlowPool",lp+Vector3.up*0.06f,6.5f,0.05f,Orange,t);
     disc.GetComponent<Renderer>().sharedMaterial=Mat(Orange);
     var lgo=new GameObject("RamadanLamp");
     lgo.transform.SetParent(t,false);
     lgo.transform.localPosition=lp+Vector3.up*5.2f;
     var li=lgo.AddComponent<Light>();
     li.type=LightType.Point; li.color=new Color(1f,.72f,.42f);
     li.intensity=16f; li.range=20f; li.shadows=LightShadows.None;
     lamps.Add(li); }
   // cannon platform SE corner: stone base, big barrel, wheels, balls
   Vector3 cp=CannonPos-Centre; // local (25,-11)
   Box("RamadanCannonPlatform",cp+Vector3.up*0.35f,
     new Vector3(6.4f,0.7f,6.4f),new Color(.62f,.56f,.48f),t);
   Box("RamadanCannonTrim",cp+Vector3.up*0.76f,
     new Vector3(6.7f,0.14f,6.7f),Gold,t,true);
   foreach(float wx in new[]{-1.15f,1.15f}){
     var wheel=Cyl("RamadanCannonWheel",cp+new Vector3(wx,1.15f,0.3f),
       2.1f,0.32f,WoodD,t);
     wheel.transform.localRotation=Quaternion.Euler(0f,0f,90f);
     var hub=Cyl("RamadanCannonHub",cp+new Vector3(wx,1.15f,0.3f),
       0.55f,0.42f,Gold,t);
     hub.transform.localRotation=Quaternion.Euler(0f,0f,90f); }
   Box("RamadanCannonCarriage",cp+new Vector3(0f,1.5f,0.2f),
     new Vector3(1.7f,0.9f,3.4f),Wood,t);
   var barrelGo=new GameObject("RamadanCannonBarrel");
   barrelGo.transform.SetParent(t,false);
   barrelGo.transform.localPosition=cp+new Vector3(0f,2.15f,0.2f);
   barrelGo.transform.localRotation=Quaternion.Euler(-38f,28f,0f);
   cannonBarrel=barrelGo.transform;
   var tube=Cyl("RamadanCannonTube",new Vector3(0f,0f,1.5f),1.05f,4.6f,
     Dark,cannonBarrel);
   tube.transform.localRotation=Quaternion.Euler(90f,0f,0f);
   var muzzle=Cyl("RamadanCannonMuzzle",new Vector3(0f,0f,3.7f),1.3f,0.7f,
     Gold,cannonBarrel);
   muzzle.transform.localRotation=Quaternion.Euler(90f,0f,0f);
   var breech=Sph("RamadanCannonBreech",new Vector3(0f,0f,-0.9f),
     Vector3.one*1.25f,Dark,cannonBarrel);
   for(int i=0;i<4;i++)
     Sph("RamadanCannonBall",cp+new Vector3(-2.3f+(i%2)*0.85f,
       1.15f+(i/2)*0.75f,2.2f),Vector3.one*0.82f,Dark,t);
   Sign(t,"مدفع الإفطار",cp+new Vector3(0f,3.6f,-3.1f),0f,0.55f,5.5f);
   Box("RamadanCannonBoard",cp+new Vector3(0f,3.6f,-2.92f),
     new Vector3(5.9f,0.95f,0.16f),GreenD,t);
   foreach(float px in new[]{-2.9f,2.9f})
     Cyl("RamadanCannonPost",cp+new Vector3(px,1.8f,-3f),0.14f,3.6f,WoodD,t);
   StaticCombiner.Combine(t,"RamadanMerged",
     tr=>tr.name=="SignText"||tr.name=="RamadanCannonBarrel"
       ||tr.name=="RamadanLamp"); }
  // ---- people: ready models only ----
  Person MakePerson(string model,Vector3 localPos,float yaw,bool female,
      bool praying=false){
   var go=new GameObject("RamadanPerson_"+model);
   go.transform.SetParent(peopleRoot.transform,false);
   go.transform.localPosition=localPos;
   go.transform.localRotation=Quaternion.Euler(0f,yaw,0f);
   var visual=new GameObject("Visual");
   visual.transform.SetParent(go.transform,false);
   visual.transform.localPosition=new Vector3(0f,0.74f/0.81f,0f);
   OjolEgypt.AI.PedestrianVariants.TryModelPed(visual,model,0.81f,
     female,female?1.68f:1.78f);
   var p=new Person{go=go,home=localPos,yaw=yaw,praying=praying,
     ph=people.Count*1.37f};
   people.Add(p); return p; }
  void BuildPeople(){
   peopleRoot=new GameObject("RamadanPeople");
   peopleRoot.transform.SetParent(transform,false);
   peopleRoot.transform.position=Centre;
   string[] models={"PedGalabeya","PedHijab","PedCasual","PedAbaya",
     "PedWoman","PedBusiness","PedHoodie","PedHijabGirl"};
   // stall vendors behind counters, shoppers in front
   for(int i=0;i<6;i++){ float z=-10.5f+i*4.6f;
     MakePerson(models[i%8],new Vector3(-25.6f,0f,z),90f,i%2==0);
     MakePerson(models[(i+3)%8],new Vector3(25.6f,0f,z),-90f,i%2==1);
     if(i%2==0)MakePerson(models[(i+5)%8],new Vector3(-21.2f,0f,z+0.6f),-90f,i%3==0);
     if(i%2==1)MakePerson(models[(i+1)%8],new Vector3(21.2f,0f,z-0.6f),90f,i%3==1); }
   // iftar guests seated at the long tables (standing models lowered)
   for(int tb=0;tb<3;tb++){ float z=-8f+tb*8.4f;
     foreach(float tx in new[]{-14.5f,14.5f})
       for(int i=0;i<2;i++){
         float side=i%2==0?-1f:1f;
         var g=MakePerson(models[(tb+i+(tx<0?0:4))%8],
           new Vector3(tx+side*1.25f,-0.52f,z-1.8f+i*3.6f),
           side<0?90f:-90f,i==1);
         g.home=g.go.transform.localPosition; } }
   // taraweeh rows on the mats + imam in front
   for(int row=0;row<3;row++) for(int i=0;i<8;i++)
     MakePerson(i%3==0?"PedGalabeya":models[(i+row)%8],
       new Vector3(-7.7f+i*2.2f,0.12f,6f+row*3.1f),0f,false,true);
   var imam=MakePerson("PedGalabeya",new Vector3(0f,0.12f,15.8f),0f,false,true);
   Cyl("RamadanImamCap",new Vector3(0f,1.72f,0f),0.42f,0.24f,White,
     imam.go.transform);
   // cannon crew + kids with fanous by the arch
   Vector3 cp=CannonPos-Centre;
   MakePerson("PedGalabeya",cp+new Vector3(-2f,0.7f,-1.2f),40f,false);
   MakePerson("PedCasual",cp+new Vector3(2.1f,0.7f,1.4f),-120f,false);
   for(int i=0;i<4;i++){
     var kid=MakePerson("PedHijabGirl",
       new Vector3(-3.6f+i*2.4f,0f,-10.6f),180f,true);
     kid.go.transform.localScale=Vector3.one*0.72f;
     Fanous(kid.go.transform,new Vector3(0.55f,0.95f,0.25f),0.8f,
       new[]{Glow,Red,Teal,Purple}[i]); }
   // mesaharati: galabeya, drum, lantern, walks the block lanes
   var mesa=new GameObject("RamadanMesaharati");
   mesa.transform.SetParent(transform,false);
   mesaT=mesa.transform;
   var visual=new GameObject("Visual");
   visual.transform.SetParent(mesaT,false);
   visual.transform.localPosition=new Vector3(0f,0.74f/0.81f,0f);
   OjolEgypt.AI.PedestrianVariants.TryModelPed(visual,"PedGalabeya",
     0.81f,false,1.78f);
   var drum=Cyl("RamadanMesaDrum",new Vector3(0f,1.02f,0.42f),0.72f,0.34f,
     Red,mesaT);
   drum.transform.localRotation=Quaternion.Euler(90f,0f,0f);
   Cyl("RamadanMesaDrumSkin",new Vector3(0f,1.02f,0.62f),0.62f,0.06f,
     Cream,mesaT).transform.localRotation=Quaternion.Euler(90f,0f,0f);
   Beam(mesaT,new Vector3(-0.45f,1.45f,0.3f),new Vector3(-0.1f,1.1f,0.6f),
     0.06f,WoodD);
   Fanous(mesaT,new Vector3(0.62f,1.25f,0.15f),0.9f,Glow);
   Cyl("RamadanMesaCap",new Vector3(0f,1.74f,0f),0.44f,0.26f,Red,mesaT); }
  void PlaceMesaharati(){
   SampleRoute(mesaDist,out Vector3 p,out Vector3 fwd);
   if(mesaT){ mesaT.position=p;
     if(fwd.sqrMagnitude>0.01f)
       mesaT.rotation=Quaternion.LookRotation(fwd); } }
  void BuildGateRing(){
   gateRing=new GameObject("RamadanGateRing");
   gateRing.transform.localScale=new Vector3(3.6f,1f,3.6f);
   gateRing.AddComponent<MeshFilter>().sharedMesh=
     OjolEgypt.Jobs.JobMarker.AnnulusMesh();
   var rr=gateRing.AddComponent<MeshRenderer>();
   rr.sharedMaterial=Mat(Gold,true);
   rr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   rr.receiveShadows=false;
   var beam=Cyl("RamadanGateBeam",new Vector3(0f,4.5f,0f),0.5f,9f,
     Gold,gateRing.transform,true);
   beam.transform.localScale=new Vector3(0.05f,4.5f,0.05f);
   gateRing.SetActive(false); }
  void BuildCannonFx(){
   flashGo=Sph("RamadanCannonFlash",Vector3.zero,Vector3.one*0.95f,Orange,
     transform,true);
   flashGo.transform.position=CannonPos+new Vector3(1.8f,4.6f,-2.6f);
   flashGo.SetActive(false);
   smokeGo=new GameObject("RamadanCannonSmoke");
   smokeGo.transform.SetParent(transform,false);
   smokeGo.transform.position=CannonPos+new Vector3(1.8f,4.6f,-2.6f);
   smoke=smokeGo.AddComponent<ParticleSystem>();
   var main=smoke.main;
   main.duration=0.25f; main.loop=false; main.playOnAwake=false;
   main.startLifetime=new ParticleSystem.MinMaxCurve(1.6f,2.8f);
   main.startSpeed=new ParticleSystem.MinMaxCurve(7f,13f);
   main.startSize=new ParticleSystem.MinMaxCurve(1.6f,3.0f);
   main.startColor=new Color(.45f,.44f,.43f,.85f);
   main.gravityModifier=-0.06f;
   main.simulationSpace=ParticleSystemSimulationSpace.World;
   main.maxParticles=220;
   var em=smoke.emission; em.enabled=false;
   var shape=smoke.shape; shape.shapeType=ParticleSystemShapeType.Cone;
   shape.angle=16f; shape.radius=0.5f;
   smokeGo.transform.rotation=Quaternion.Euler(52f,28f,0f);
   var rend=smokeGo.GetComponent<ParticleSystemRenderer>();
   var sh=Shader.Find("Universal Render Pipeline/Particles/Unlit")
     ??Shader.Find("Particles/Standard Unlit")
     ??Shader.Find("Universal Render Pipeline/Unlit")
     ??Shader.Find("Standard");
   var m=new Material(sh); m.color=new Color(.45f,.44f,.43f,.8f);
   m.mainTexture=SoftDotTex();
   if(m.HasProperty("_BaseMap"))m.SetTexture("_BaseMap",SoftDotTex());
   if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",
     new Color(.45f,.44f,.43f,.8f));
   if(m.HasProperty("_Surface"))m.SetFloat("_Surface",1f);
   m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
   m.EnableKeyword("_ALPHABLEND_ON");
   if(m.HasProperty("_ZWrite")){ m.SetFloat("_ZWrite",0f);
     m.SetInt("_ZWrite",0); }
   m.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent;
   rend.sharedMaterial=m;
   rend.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; }
  static Texture2D softDotTex;
  static Texture2D SoftDotTex(){ if(softDotTex)return softDotTex;
   softDotTex=new Texture2D(64,64,TextureFormat.RGBA32,false);
   for(int y=0;y<64;y++)for(int x=0;x<64;x++){
     float dx=(x-31.5f)/31.5f,dy=(y-31.5f)/31.5f;
     float a=Mathf.Clamp01(1f-Mathf.Sqrt(dx*dx+dy*dy));
     softDotTex.SetPixel(x,y,new Color(1f,1f,1f,a*a)); }
   softDotTex.Apply(); return softDotTex; }
  // ---- activities ----
  public bool FireCannon(){
   if(cannonCooldown>0f){ Toast("المدفع بيتحضّر، استنى ثواني 💥");
     return false; }
   cannonCooldown=8f; flashT=0.4f; recoilT=1f; CannonShots++;
   if(flashGo)flashGo.SetActive(true);
   if(smoke)smoke.Emit(130);
   float hour=SaveSystem.Data.dayTime;
   bool sunset=hour>=17.6f&&hour<=19.4f;
   var d=SaveSystem.Data;
   int pay=sunset?CannonReward:40;
   EconomySystem.Earn(pay,"ramadan cannon");
   EconomySystem.AddXp(sunset?45:15);
   d.ramCannon++; d.ramEarned+=pay; SaveSystem.Save();
   Toast(sunset
     ?$"مدفع الإفطار ضرب 💥 رمضان كريم! +{pay} ج.م"
     :$"المدفع ضرب 💥 جرّبه وقت المغرب لمكافأة أكبر • +{pay} ج.م");
   if(AudioManager.I){
     AudioManager.I.PlayAt(CannonPos,"thud",1f,0.55f);
     AudioManager.I.PlayAt(CannonPos,"claps",0.8f,0.9f); }
   RefreshPanel(); return true; }
  public void DebugSimulateSmoke(float seconds){
   if(smoke){ smoke.Emit(90);
     smoke.Simulate(Mathf.Max(0.05f,seconds),true,false,true); }
   if(flashGo)flashGo.SetActive(true); flashT=2f; }
  public bool StartMesaharati(){
   if(MesaharatiActive)return false;
   MesaharatiActive=true; GatesGot=0; MesaharatiTimeLeft=360f;
   mesaDist=36f; drumT=0f; PlaceMesaharati();
   if(mesaT)mesaT.gameObject.SetActive(true);
   if(gateRing){ gateRing.SetActive(true);
     gateRing.transform.position=GatePts[0]+Vector3.up*0.09f; }
   pillT=0f; UpdatePill(0f);
   Toast("المسحراتي بدأ لفته 🥁 رافقه وعدّي من البوابات الدهبي بالترتيب");
   if(AudioManager.I)AudioManager.I.PlayAt(MesaharatiPos,"fanous_chime",0.8f);
   RefreshPanel(); return true; }
  void FinishMesaharati(bool complete){
   MesaharatiActive=false;
   if(pill&&!JobActive)pill.SetActive(false);
   if(gateRing&&!JobActive)gateRing.SetActive(false);
   if(complete){
     int bonus=Mathf.Clamp((int)(MesaharatiTimeLeft/8f),0,45);
     int pay=MesaharatiReward+bonus;
     var d=SaveSystem.Data;
     EconomySystem.Earn(pay,"ramadan mesaharati");
     EconomySystem.AddXp(60);
     d.ramMesaharati++; d.ramEarned+=pay; SaveSystem.Save();
     Toast($"المسحراتي صحّى الحارة كلها 🥁 +{pay} ج.م");
     if(AudioManager.I)AudioManager.I.Cash(); }
   else Toast("لفة المسحراتي خلصت المرة دي، جرّب تاني من المهرجان 🌙");
   RefreshPanel(); }
  public void DebugStepMesaharati(float dt)=>StepMesaharati(dt);
  void StepMesaharati(float dt){
   if(!MesaharatiActive)return;
   MesaharatiTimeLeft-=dt;
   mesaDist+=3.4f*dt; PlaceMesaharati();
   drumT-=dt;
   if(drumT<=0f){ drumT=1.4f;
     if(AudioManager.I)AudioManager.I.PlayAt(MesaharatiPos,"thud",0.65f,1.5f); }
   if(gateRing)gateRing.transform.Rotate(0f,70f*dt,0f);
   Vector3 pp=player?player.transform.position:Vector3.zero;
   if(GatesGot<GateCount
       &&Vector3.Distance(pp,GatePts[GatesGot])<7f){
     GatesGot++;
     if(AudioManager.I)AudioManager.I.Pickup();
     if(GatesGot>=GateCount){ FinishMesaharati(true); return; }
     Toast($"بوابة المسحراتي {GatesGot}/{GateCount} 🥁 كمّل معاه");
     if(gateRing)gateRing.transform.position=
       GatePts[GatesGot]+Vector3.up*0.09f; }
   if(MesaharatiTimeLeft<=0f)FinishMesaharati(false); }
  public bool StartJob(){
   if(JobActive)return false;
   jobIdx=SaveSystem.Data.ramJobs%JobNames.Length;
   jobStage=1; jobTimeLeft=330f;
   if(gateRing){ gateRing.SetActive(true);
     gateRing.transform.position=JobTarget+Vector3.up*0.09f; }
   pillT=0f; UpdatePill(0f);
   Toast($"طلب رمضان 🌙 هات {JobName} من {JobShops[jobIdx]} ووصّله لبوابة المسجد • الأجر {JobPay} ج.م");
   RefreshPanel(); return true; }
  void BuildCargo(){
   if(cargoRoot)Destroy(cargoRoot);
   cargoRoot=new GameObject("RamadanCargo");
   var t=cargoRoot.transform;
   if(jobIdx==0){ // kunafa tray with pistachio
     Cyl("RamadanCargoTray",new Vector3(0f,0.1f,0f),0.9f,0.1f,Steel,t);
     Cyl("RamadanCargoKunafa",new Vector3(0f,0.28f,0f),0.8f,0.26f,Orange,t);
     Sph("RamadanCargoPistachio",new Vector3(0f,0.46f,0f),
       new Vector3(0.55f,0.18f,0.55f),new Color(.35f,.62f,.28f),t); }
   else if(jobIdx==1){ // stacked iftar trays
     for(int i=0;i<3;i++){
       Cyl("RamadanCargoTray",new Vector3(0f,0.1f+i*0.24f,0f),
         0.88f-i*0.08f,0.09f,Steel,t);
       Sph("RamadanCargoFood",new Vector3(0f,0.25f+i*0.24f,0f),
         new Vector3(0.66f,0.28f,0.66f),new[]{Orange,Red,Gold}[i],t); } }
   else{ // bundle of fanous
     Fanous(t,new Vector3(-0.32f,0.45f,0f),0.95f,Glow);
     Fanous(t,new Vector3(0.34f,0.45f,0.1f),0.95f,Red);
     Fanous(t,new Vector3(0f,0.45f,-0.38f),0.95f,Teal); } }
  public void DebugStepJob(float dt)=>StepJob(dt);
  void StepJob(float dt){
   if(!JobActive)return;
   jobTimeLeft-=dt;
   if(jobTimeLeft<=0f){
     jobStage=0;
     if(cargoRoot)cargoRoot.SetActive(false);
     if(gateRing&&!MesaharatiActive)gateRing.SetActive(false);
     Toast("طلب رمضان فات وقته، خد طلب جديد من المهرجان 🌙");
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
     Toast($"استلمت {JobName} 🌙 وصّله لبوابة مسجد النور");
     if(AudioManager.I)AudioManager.I.Pickup(); }
   else{
     jobStage=0;
     if(cargoRoot)cargoRoot.SetActive(false);
     if(gateRing&&!MesaharatiActive)gateRing.SetActive(false);
     if(pill&&!MesaharatiActive)pill.SetActive(false);
     var d=SaveSystem.Data;
     EconomySystem.Earn(JobPay,"ramadan job");
     EconomySystem.AddXp(45);
     d.ramJobs++; d.ramEarned+=JobPay; SaveSystem.Save();
     jobIdx=d.ramJobs%JobNames.Length;
     Toast($"طلب رمضان وصل المهرجان 🌙 +{JobPay} ج.م");
     if(AudioManager.I)AudioManager.I.Cash();
     RefreshPanel(); } }
  public bool JoinTaraweeh(){
   if(TaraweehActive)return false;
   TaraweehActive=true; TaraweehLeft=18f; taraweehT=0f;
   Toast("صلاة التراويح بدأت 🕌 خليك في الصف لحد ما تخلص");
   if(AudioManager.I)AudioManager.I.PlayAt(Centre,"fanous_chime",0.6f,0.8f);
   RefreshPanel(); return true; }
  public void DebugStepTaraweeh(float dt)=>StepTaraweeh(dt);
  void StepTaraweeh(float dt){
   if(!TaraweehActive)return;
   TaraweehLeft-=dt; taraweehT+=dt;
   if(TaraweehLeft>0f)return;
   TaraweehActive=false;
   var d=SaveSystem.Data;
   int pay=60;
   EconomySystem.Earn(pay,"ramadan taraweeh");
   EconomySystem.AddXp(50);
   d.ramTaraweeh++; d.ramEarned+=pay; SaveSystem.Save();
   Toast($"تقبل الله 🕌 خلصت التراويح • +{pay} ج.م");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); }
  public bool BuyFanous(){
   var d=SaveSystem.Data;
   if(d.money<80){ Toast("الفانوس بـ80 ج.م، فلوسك مش مكفية 🏮");
     return false; }
   EconomySystem.Spend(80);
   d.ramFanous++; SaveSystem.Save();
   AttachBikeFanous();
   Toast($"اشتريت فانوس رمضان 🏮 اتعلّق على الموتوسيكل • فوانيسك {d.ramFanous}");
   if(AudioManager.I)AudioManager.I.Pickup();
   RefreshPanel(); return true; }
  void AttachBikeFanous(){
   if(!player||!player.bike)return;
   if(bikeFanous)Destroy(bikeFanous.gameObject);
   var go=new GameObject("RamadanBikeFanous");
   go.transform.SetParent(player.bike.transform,false);
   go.transform.localPosition=new Vector3(0.55f,1.35f,0.75f);
   bikeFanous=go.transform;
   Fanous(bikeFanous,Vector3.zero,0.8f,Glow); }
  // ---- live loop ----
  void Update(){
   float dt=Time.deltaTime;
   visT-=dt;
   if(visT<=0f){ visT=0.4f;
     Vector3 pp=player?player.transform.position:Vector3.zero;
     Vector3 cp=Camera.main?Camera.main.transform.position:pp;
     // p269 LOD: merged decor from afar, ready-model crowd only
     // near the courtyard (spawn is 106m away: crowd asleep there,
     // which keeps the spawn renderer budget intact)
     float nearDist=Mathf.Min(Vector3.Distance(pp,Centre),
       Vector3.Distance(cp,Centre));
     visible=nearDist<220f||MesaharatiActive||JobActive;
     bool crowdVisible=nearDist<85f||TaraweehActive;
     if(root&&root.activeSelf!=visible)root.SetActive(visible);
     if(peopleRoot&&peopleRoot.activeSelf!=crowdVisible)
       peopleRoot.SetActive(crowdVisible);
     if(mesaT&&mesaT.gameObject.activeSelf!=visible)
       mesaT.gameObject.SetActive(visible); }
   if(panel&&panel.activeSelf){
     panelT-=dt;
     if(panelT<=0f){ panelT=0.6f; RefreshPanel(); }
     FitPanel(panel,780f,680f); }
   if(cannonCooldown>0f)cannonCooldown-=dt;
   if(flashT>0f){ flashT-=dt;
     if(flashT<=0f&&flashGo)flashGo.SetActive(false); }
   if(recoilT>0f){ recoilT=Mathf.Max(0f,recoilT-dt*1.6f);
     if(cannonBarrel)cannonBarrel.localPosition=
       (CannonPos-Centre)+new Vector3(0f,2.15f,0.2f)
       -cannonBarrel.forward*0.55f*recoilT; }
   // lamps glow stronger at night
   float hour=SaveSystem.Data!=null?SaveSystem.Data.dayTime:12f;
   float night=(hour>17.8f||hour<5.6f)?1f:0.35f;
   foreach(var li in lamps) if(li)li.intensity=16f*night;
   StepMesaharati(dt); StepJob(dt); StepTaraweeh(dt);
   if(!MesaharatiActive&&visible){ // mesaharati ambles even off-duty
     mesaDist+=1.1f*dt; PlaceMesaharati(); }
   UpdatePill(dt);
   if(!visible)return;
   foreach(var p in people){
     if(!p.go||!p.go.activeInHierarchy)continue;
     if(p.praying){
       float bow=TaraweehActive
         ?Mathf.Max(0f,Mathf.Sin(taraweehT*0.9f))*38f
         :Mathf.Max(0f,Mathf.Sin(Time.time*0.55f+p.ph*0.1f))*30f;
       p.go.transform.localRotation=Quaternion.Euler(bow,p.yaw,0f);
       p.go.transform.localPosition=p.home; }
     else{
       p.go.transform.localPosition=p.home+Vector3.up*
         Mathf.Abs(Mathf.Sin(Time.time*2.2f+p.ph))*0.045f;
       p.go.transform.localRotation=Quaternion.Euler(0f,
         p.yaw+Mathf.Sin(Time.time*1.1f+p.ph)*16f,0f); } } }
  void FitPanel(GameObject p,float w,float h){
   Vector2 s=HUD.CanvasSize(p.transform);
   float sc=Mathf.Min(1f,Mathf.Min((s.x-16f)/w,(s.y-16f)/h));
   p.transform.localScale=Vector3.one*Mathf.Max(0.4f,sc); }
  void UpdatePill(float dt){
   if(!pill)return;
   bool show=MesaharatiActive||JobActive;
   if(pill.activeSelf!=show)pill.SetActive(show);
   if(!show)return;
   pillT-=dt; if(pillT>0f)return; pillT=0.25f;
   Vector3 pp=player?player.transform.position:Vector3.zero;
   if(MesaharatiActive){
     pillTitle.text=ArabicShaper.Shape("🥁 المسحراتي");
     pillBody.text=ArabicShaper.Shape(
       $"بوابات {GatesGot}/{GateCount} • باقي {(int)MesaharatiTimeLeft} ث\n"
       +$"البوابة الجاية على بعد {(int)Vector3.Distance(pp,NextGate)} م"); }
   else{
     pillTitle.text=ArabicShaper.Shape("🌙 طلب رمضان");
     pillBody.text=ArabicShaper.Shape(
       (jobStage==1
         ?$"هات {JobName} من {JobShops[jobIdx]}"
         :$"وصّل {JobName} لبوابة المسجد")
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
   img.color=new Color(.03f,.14f,.11f,.97f);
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
   pill=new GameObject("HudPill_Ramadan269");
   pill.transform.SetParent(rootC,false);
   var prt=pill.AddComponent<RectTransform>();
   prt.anchorMin=prt.anchorMax=new Vector2(0f,0.5f);
   prt.pivot=new Vector2(0f,0.5f);
   prt.anchoredPosition=new Vector2(14f,40f);
   prt.sizeDelta=new Vector2(252f,118f);
   var pimg=pill.AddComponent<Image>();
   pimg.sprite=Bootstrap.RoundedSprite; pimg.type=Image.Type.Sliced;
   pimg.color=new Color(.03f,.16f,.12f,.90f); pimg.raycastTarget=false;
   Bootstrap.PanelOutline(pill);
   pillTitle=Bootstrap.Txt(pill.transform,"",20,new Vector2(.5f,1f),
     new Vector2(0f,-24f),new Color(1f,.85f,.5f));
   pillTitle.name="RamadanPillTitle269";
   pillTitle.rectTransform.sizeDelta=new Vector2(240f,32f);
   pillTitle.raycastTarget=false;
   pillBody=Bootstrap.Txt(pill.transform,"",18,new Vector2(.5f,1f),
     new Vector2(0f,-72f),Color.white);
   pillBody.name="RamadanPillBody269";
   pillBody.rectTransform.sizeDelta=new Vector2(240f,58f);
   pillBody.lineSpacing=1.15f; pillBody.raycastTarget=false;
   pill.SetActive(false);
   panel=MakePanel(rootC,"RamadanPanel269");
   Bootstrap.ArtBanner(panel.transform,"achievements-banner",
     new Vector2(.5f,.5f),new Vector2(0f,282f),new Vector2(744f,88f),
     .95f,.45f);
   var logo=new GameObject("RamadanLogo269");
   logo.transform.SetParent(panel.transform,false);
   var lrt=logo.AddComponent<RectTransform>();
   lrt.anchorMin=lrt.anchorMax=new Vector2(.5f,.5f);
   lrt.anchoredPosition=new Vector2(332f,282f);
   lrt.sizeDelta=new Vector2(64f,64f);
   var limg=logo.AddComponent<Image>();
   limg.sprite=Bootstrap.Art("wasselha-logo"); limg.raycastTarget=false;
   titleText=Bootstrap.Txt(panel.transform,"ليالي رمضان 🌙",34,
     new Vector2(.5f,.5f),new Vector2(-34f,282f),Bootstrap.BrandCream);
   titleText.name="RamadanTitle269";
   titleText.font=Bootstrap.DisplayFont;
   titleText.rectTransform.sizeDelta=new Vector2(600f,52f);
   titleText.raycastTarget=false;
   statsText=Bootstrap.Txt(panel.transform,"",20,new Vector2(.5f,.5f),
     new Vector2(0f,168f),Bootstrap.BrandCream);
   statsText.name="RamadanStats269";
   statsText.rectTransform.sizeDelta=new Vector2(736f,128f);
   statsText.lineSpacing=1.15f; statsText.raycastTarget=false;
   var mesa=MkBtn(panel.transform,"رافق المسحراتي 🥁",
     new Vector2(188f,58f),new Vector2(356f,62f),Green,
     ()=>{ Close(); StartMesaharati(); },"RamadanMesaBtn269");
   mesaBtnText=mesa.GetComponentInChildren<Text>();
   MkBtn(panel.transform,"اضرب مدفع الإفطار 💥",
     new Vector2(-188f,58f),new Vector2(356f,62f),Red,
     ()=>{ Close(); FireCannon(); },"RamadanCannonBtn269");
   var job=MkBtn(panel.transform,"طلب رمضان 🌙",
     new Vector2(188f,-22f),new Vector2(356f,62f),Orange,
     ()=>{ Close(); StartJob(); },"RamadanJobBtn269");
   jobBtnText=job.GetComponentInChildren<Text>();
   MkBtn(panel.transform,"صلّي التراويح 🕌",
     new Vector2(-188f,-22f),new Vector2(356f,62f),Teal,
     ()=>{ Close(); JoinTaraweeh(); },"RamadanTaraweehBtn269");
   MkBtn(panel.transform,"اشتري فانوس 🏮 80 ج.م",
     new Vector2(188f,-102f),new Vector2(356f,62f),Purple,
     ()=>BuyFanous(),"RamadanFanousBtn269");
   MkBtn(panel.transform,"روح للمهرجان 🗺️",
     new Vector2(-188f,-102f),new Vector2(356f,62f),
     Bootstrap.BrandNavySoft,()=>{ Close();
       Toast("المهرجان في ساحة مسجد النور، سوق فوانيس وموائد إفطار 🌙"); },
     "RamadanGoBtn269");
   MkBtn(panel.transform,"اقفل ✕",new Vector2(0f,-196f),
     new Vector2(230f,54f),new Color(.62f,.16f,.16f),Close,
     "RamadanClose269");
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
   if(!JobActive)jobIdx=d.ramJobs%JobNames.Length;
   if(titleText)titleText.text=ArabicShaper.Shape("ليالي رمضان 🌙");
   if(statsText)statsText.text=ArabicShaper.Shape(
     $"المهرجان في ساحة مسجد النور: سوق فوانيس وموائد إفطار وتراويح 🌙\n"
     +$"مدفع ضربته {d.ramCannon} • لفات مسحراتي {d.ramMesaharati} • تراويح {d.ramTaraweeh}\n"
     +$"طلبات رمضان {d.ramJobs} • فوانيسك {d.ramFanous} • كسبت {d.ramEarned} ج.م\n"
     +(MesaharatiActive?$"المسحراتي شغال: بوابات {GatesGot}/{GateCount}"
       :JobActive?$"طلب رمضان شغال: {JobName} • {JobPay} ج.م"
       :TaraweehActive?"التراويح شغالة، الصفوف بتركع مع بعض"
       :"اختار: مسحراتي، مدفع، طلب رمضان، تراويح أو فانوس"));
   if(mesaBtnText)mesaBtnText.text=ArabicShaper.Shape(MesaharatiActive
     ?$"المسحراتي شغال {GatesGot}/{GateCount} 🥁":"رافق المسحراتي 🥁");
   if(jobBtnText)jobBtnText.text=ArabicShaper.Shape(JobActive
     ?$"طلب شغال 🌙 {JobPay} ج.م"
     :$"طلب رمضان 🌙 {JobName} • {JobPay} ج.م");
   foreach(var b in panel.GetComponentsInChildren<Button>(true)){
     var lbl=b.GetComponentInChildren<Text>(); if(!lbl)continue;
     if(b.name=="RamadanCannonBtn269")lbl.text=
       ArabicShaper.Shape("اضرب مدفع الإفطار 💥");
     else if(b.name=="RamadanTaraweehBtn269")lbl.text=
       ArabicShaper.Shape("صلّي التراويح 🕌");
     else if(b.name=="RamadanFanousBtn269")lbl.text=
       ArabicShaper.Shape("اشتري فانوس 🏮 80 ج.م");
     else if(b.name=="RamadanGoBtn269")lbl.text=
       ArabicShaper.Shape("روح للمهرجان 🗺️");
     else if(b.name=="RamadanClose269")lbl.text=
       ArabicShaper.Shape("اقفل ✕"); } }
  void Toast(string m){ if(UI.Toast.I)UI.Toast.I.Show(m); }
 }
}
