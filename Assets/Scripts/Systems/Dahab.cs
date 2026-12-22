using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player;
using OjolEgypt.City; using OjolEgypt.UI;
namespace OjolEgypt.Systems {
 // p276 HUGE LEAP 82: DAHAB «دهب» expansion.
 // A whole new Red Sea diving town east of the city (centre
 // 468,156), reached by a coastal highway east along z=84 then
 // north through the gate. The Blue Hole: a deep circular sink
 // in the reef you actually dive into (underwater coral garden,
 // animated fish schools, turtles, bubbles, the Arch), surface
 // snorkeling over the reef, a wooden boardwalk with Bedouin
 // cafes/terraces/string lights, dive centres, souvenir stalls,
 // Sinai mountains behind, tourist jobs (JobType.Dahab), marked
 // asphalt parking bays (never sidewalk parking). Every car and
 // person is a ready model; coral/fish are primitive shells (no
 // licensed models exist in Assets). Roots sleep when far;
 // static decor is combined into a few merged meshes (LOD).
 [DefaultExecutionOrder(953)]
 public class Dahab : MonoBehaviour {
  public static Dahab I;
  public PlayerController player;
  public static readonly Vector3 Centre=new Vector3(468f,0f,156f);
  public static readonly Vector3 Gate=new Vector3(468f,0f,132f);
  public static readonly Vector3 BlueHolePos=new Vector3(592f,0f,258f);
  public static readonly Vector3 DivePoint=new Vector3(544f,0f,244f);
  public static readonly Vector3 SnorkelPoint=new Vector3(540f,0f,110f);
  public static readonly Vector3 CafePos=new Vector3(505f,0f,160f);
  public static readonly Vector3 PhotoPoint=new Vector3(528f,0f,196f);
  public static readonly Vector3 DiveShopPos=new Vector3(470f,0f,182f);
  public const int DiveFare=120, SnorkelTicket=45,
    JuicePrice=30, PhotoPay=70;
  public bool PanelOpen=>panel&&panel.activeSelf;
  public string DiveState{get;private set;}="idle";
  public bool Diving=>DiveState!="idle";
  public float DiveProgress{get;private set;}
  public string SnorkelState{get;private set;}="idle";
  public bool Snorkeling=>SnorkelState!="idle";
  public float SnorkelProgress{get;private set;}
  public bool Busy=>Diving||Snorkeling;
  public int Pieces{get;private set;}
  public int ParkedCars{get;private set;}
  public int CoralCount{get;private set;}
  public int FishCount{get;private set;}
  public int CafeCount{get;private set;}
  public int StallCount{get;private set;}
  public readonly List<Vector3> ParkedCarPositions=new List<Vector3>();
  public int PeopleVisible{ get{ int n=0;
    foreach(var p in people) if(p.go&&p.go.activeInHierarchy)n++;
    return n; } }
  class Person{ public GameObject go; public float ph; public Vector3 home;
   public float yaw; public int kind; }
  readonly List<Person> people=new List<Person>();
  readonly List<Transform> waves=new List<Transform>();
  readonly List<Light> lamps=new List<Light>();
  readonly List<(Transform t,float speed,float lane)> traffic=
    new List<(Transform,float,float)>();
  class Fish{ public Transform t; public Vector3 c; public float r,sp,ph,dep; }
  readonly List<Fish> fish=new List<Fish>();
  readonly List<Transform> bubbles=new List<Transform>();
  readonly List<Transform> turtles=new List<Transform>();
  GameObject root,staticRoot,peopleRoot,seaRoot,coralRoot,carsRoot,fishRoot;
  GameObject panel,pill,flashGo;
  Text statsText,titleText,pillTitle,pillBody,diveBtnText,snorkelBtnText;
  float visT,panelT,pillT,photoCooldown,juiceCooldown,flashT,timeAcc;
  float rideT,camT; int camView;
  bool visible;
  static readonly Color Navy=new Color(.07f,.13f,.28f),
   Orange=new Color(.96f,.45f,.08f), Cream=new Color(.96f,.92f,.82f),
   White=new Color(.97f,.95f,.90f), Gold=new Color(.88f,.66f,.20f),
   Glow=new Color(1f,.78f,.38f), Wood=new Color(.45f,.32f,.20f),
   WoodD=new Color(.33f,.22f,.14f), WoodL=new Color(.62f,.46f,.30f),
   Steel=new Color(.55f,.58f,.62f), Dark=new Color(.13f,.13f,.16f),
   Sky=new Color(.35f,.65f,.95f), Turq=new Color(.10f,.72f,.74f),
   Sea=new Color(.06f,.55f,.72f), SeaDeep=new Color(.02f,.30f,.58f),
   HoleDeep=new Color(.01f,.16f,.42f), Foam=new Color(.85f,.96f,.95f),
   Sand=new Color(.84f,.70f,.48f), SandL=new Color(.90f,.78f,.56f),
   Rock=new Color(.55f,.42f,.34f), RockD=new Color(.42f,.32f,.27f),
   Asphalt=new Color(.23f,.23f,.25f), PalmG=new Color(.18f,.50f,.22f),
   PalmD=new Color(.12f,.38f,.17f), Glass=new Color(.35f,.62f,.78f),
   Terra=new Color(.72f,.34f,.20f), Teal=new Color(.05f,.45f,.46f),
   Pink=new Color(.94f,.55f,.66f), Purple=new Color(.48f,.25f,.72f),
   CoralR=new Color(.92f,.35f,.25f), CoralO=new Color(.95f,.55f,.20f),
   CoralP=new Color(.85f,.40f,.75f), CoralY=new Color(.95f,.80f,.25f),
   CoralG=new Color(.30f,.75f,.45f), Reef=new Color(.62f,.55f,.42f),
   Yellow=new Color(.95f,.82f,.20f), Blue=new Color(.15f,.45f,.95f),
   Red=new Color(.85f,.20f,.20f), Green=new Color(.16f,.55f,.30f);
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
   var g=Box("DahabBeam",mid,new Vector3(thick,thick,len),c,parent,glow);
   if(len>0.01f)g.transform.localRotation=
     Quaternion.LookRotation(dir.normalized); }
  void Sign(Transform parent,string text,Vector3 p,float rotY,
      float h,float w)=>CityGenerator.SignText(parent,text,p,rotY,h,w);
  void Point(Vector3 at,string prompt,System.Action use){
   var go=new GameObject("DahabInteract");
   go.transform.SetParent(transform,false); go.transform.position=at;
   var ip=go.AddComponent<InteractPoint>();
   ip.prompt=prompt; ip.onUse=use; ip.player=player;
   ip.needsOnFoot=true; }
  void Awake(){ I=this; }
  void Start(){ var rngState=Random.state;
   SaveSystem.EnsureLoaded();
   root=new GameObject("DahabRoot");
   root.transform.SetParent(transform,false);
   staticRoot=new GameObject("DahabStatic");
   staticRoot.transform.SetParent(root.transform,false);
   seaRoot=new GameObject("DahabSea");
   seaRoot.transform.SetParent(root.transform,false);
   coralRoot=new GameObject("DahabCoral");
   coralRoot.transform.SetParent(root.transform,false);
   fishRoot=new GameObject("DahabFish");
   fishRoot.transform.SetParent(root.transform,false);
   carsRoot=new GameObject("DahabParkedCars");
   carsRoot.transform.SetParent(root.transform,false);
   BuildHighway(); BuildGrounds(); BuildStreet(); BuildMountains();
   BuildBoardwalk(); BuildCafes(); BuildDiveShops(); BuildSea();
   BuildBlueHole(); BuildCoralGarden(); BuildFish(); BuildParking();
   BuildPeople(); BuildTraffic(); BuildUI();
   StaticCombiner.Combine(staticRoot.transform,"P276DahabStatic",
     tr=>tr.name=="SignText"||tr.name=="DahabLamp");
   StaticCombiner.Combine(carsRoot.transform,"P276DahabCars",tr=>false);
   StaticCombiner.Combine(seaRoot.transform,"P276DahabSea",
     tr=>tr.name.Contains("Wave"));
   StaticCombiner.Combine(coralRoot.transform,"P276DahabCoral",
     tr=>false);
   Point(Gate+new Vector3(0f,0f,6f),"دهب 🤿",Open);
   Point(DivePoint,
     $"اغطس في البلو هول ({DiveFare} ج.م) 🤿",
     ()=>StartDive());
   Point(SnorkelPoint,
     $"سنوركل فوق الشعاب ({SnorkelTicket} ج.م) 🐠",
     ()=>StartSnorkel());
   Point(CafePos+new Vector3(10f,0f,0f),
     $"اشرب عصير في كافيه الممشى ({JuicePrice} ج.م) 🥤",
     ()=>BuyJuice());
   Point(PhotoPoint,
     $"صوّر السياح على الممشى (+{PhotoPay} ج.م) 📸",
     ()=>TakePhoto());
   SetVisible(false);
   Random.state=rngState; }
  public void SetVisible(bool on){ visible=on;
   if(root)root.SetActive(on);
   if(peopleRoot)peopleRoot.SetActive(on); }
  // ---- coastal highway: east along z=84, then north to gate ----
  void BuildHighway(){ var t=staticRoot.transform;
   Box("DahabDesertEast",new Vector3(384f,-0.3f,84f),
     new Vector3(196f,0.55f,46f),Sand,t);
   Box("DahabDesertNorth",new Vector3(468f,-0.3f,122f),
     new Vector3(46f,0.55f,86f),Sand,t);
   Box("DahabHighwayEast",new Vector3(384f,0.06f,84f),
     new Vector3(190f,0.05f,14f),Asphalt,t);
   for(float x=300f;x<468f;x+=8f)
     Box("DahabRoadDash",new Vector3(x,0.11f,84f),
       new Vector3(3.4f,0.02f,0.3f),Cream,t);
   foreach(float dz in new[]{-6.5f,6.5f})
     Box("DahabRoadEdge",new Vector3(384f,0.1f,84f+dz),
       new Vector3(190f,0.02f,0.3f),Sky,t);
   Box("DahabHighwayNorth",new Vector3(468f,0.06f,122f),
     new Vector3(14f,0.05f,86f),Asphalt,t);
   for(float z=92f;z<160f;z+=8f)
     Box("DahabRoadDash",new Vector3(468f,0.11f,z),
       new Vector3(0.3f,0.02f,3.4f),Cream,t);
   foreach(float dx in new[]{-6.5f,6.5f})
     Box("DahabRoadEdge",new Vector3(468f+dx,0.1f,122f),
       new Vector3(0.3f,0.02f,86f),Sky,t);
   foreach(var (sx,sz,ry) in new[]{(318f,93f,180f),(436f,75f,0f)}){
     Box("DahabDirBoard",new Vector3(sx,3.4f,sz),
       new Vector3(11f,1.9f,0.3f),SeaDeep,t,true);
     Sign(t,"دهب 🤿",new Vector3(sx,3.4f,sz+(ry==0f?0.22f:-0.22f)),
       ry,0.72f,10.2f);
     Cyl("DahabDirPost",new Vector3(sx,1.5f,sz),0.2f,3f,Steel,t); }
   Box("DahabDirBoardN",new Vector3(459f,3.4f,108f),
     new Vector3(0.3f,1.9f,11f),SeaDeep,t,true);
   Sign(t,"دهب 🤿",new Vector3(458.78f,3.4f,108f),90f,0.72f,10.2f);
   Sign(t,"دهب 🤿",new Vector3(459.22f,3.4f,108f),-90f,0.72f,10.2f);
   Cyl("DahabDirPost",new Vector3(459f,1.5f,108f),0.2f,3f,Steel,t);
   for(int i=0;i<7;i++){ float x=308f+i*26f;
     Cyl("DahabRoadLamp",new Vector3(x,3.6f,92.5f),0.2f,7.2f,Steel,t,true);
     Sph("DahabLampGlobe",new Vector3(x,7.4f,92.5f),
       Vector3.one*0.55f,Glow,t,true); }
   foreach(var p in new[]{new Vector3(330f,0f,70f),
       new Vector3(398f,0f,98f),new Vector3(452f,0f,69f),
       new Vector3(482f,0f,104f),new Vector3(454f,0f,146f)})
     Palm(p,7.5f,0.7f);
   for(int i=0;i<9;i++){
     float x=306f+i*20f, z=i%2==0?68f:100f;
     Sph("DahabDesertRock",new Vector3(x,0.5f,z),
       new Vector3(3.2f+(i%3)*1.2f,1.5f,2.4f),Rock,t); } }
  void Palm(Vector3 p,float h,float lean){ var t=staticRoot.transform;
   Beam(t,p,p+new Vector3(lean,h,0f),0.44f,WoodD);
   Vector3 top=p+new Vector3(lean,h,0f);
   for(int i=0;i<8;i++){ float a=i/8f*Mathf.PI*2f;
     Beam(t,top+Vector3.up*0.25f,
       top+new Vector3(Mathf.Cos(a)*3.6f,-1f,Mathf.Sin(a)*3.6f),
       0.24f,i%2==0?PalmG:PalmD); }
   Sph("DahabPalmDates",top+new Vector3(0.5f,-0.65f,0.3f),
     Vector3.one*0.65f,Gold,t); }
  void BuildGrounds(){ var t=staticRoot.transform;
   // land stops at the shoreline x=548 so the sea/underwater
   // volume east of it stays open for diving
   Box("DahabGround",new Vector3(444f,-0.3f,156f),
     new Vector3(208f,0.55f,270f),SandL,t);
   Box("DahabPlaza",new Vector3(468f,0.04f,124f),
     new Vector3(34f,0.08f,26f),Cream,t);
   Color[] bands={Sea,Turq,Gold,Terra,Pink};
   for(int i=0;i<5;i++)
     Box("DahabPlazaBand",new Vector3(468f,0.09f,114f+i*5f),
       new Vector3(34f,0.02f,0.9f),bands[i],t);
   foreach(float dx in new[]{-8.5f,8.5f}){
     Box("DahabGatePost",new Vector3(468f+dx,4.5f,132f),
       new Vector3(2.4f,9f,2.4f),White,t,false,true);
     Box("DahabGatePostTrim",new Vector3(468f+dx,9.25f,132f),
       new Vector3(3f,0.5f,3f),Sea,t);
     var dia=Box("DahabGateDiamond",new Vector3(468f+dx,6.2f,130.65f),
       new Vector3(1.5f,1.5f,0.18f),Gold,t,true);
     dia.transform.localRotation=Quaternion.Euler(0f,0f,45f);
     Sph("DahabGateLamp",new Vector3(468f+dx,9.9f,132f),
       Vector3.one*0.8f,Glow,t,true); }
   Box("DahabGateBoard",new Vector3(468f,10.6f,132f),
     new Vector3(20f,2.8f,0.7f),SeaDeep,t);
   Box("DahabGateTrim",new Vector3(468f,12.15f,132f),
     new Vector3(20.6f,0.3f,0.9f),Turq,t,true);
   Sign(t,"دهب 🤿",new Vector3(468f,10.6f,131.58f),0f,1.6f,18f);
   Sign(t,"دهب 🤿",new Vector3(468f,10.6f,132.42f),180f,1.6f,18f);
   foreach(float dx in new[]{-13f,13f})
     Palm(new Vector3(468f+dx,0f,132f),8.5f,0.8f); }
  void BuildStreet(){ var t=staticRoot.transform;
   Box("DahabMainRoad",new Vector3(438f,0.06f,160f),
     new Vector3(196f,0.05f,12f),Asphalt,t);
   for(float x=348f;x<532f;x+=8f)
     Box("DahabRoadDash",new Vector3(x,0.11f,160f),
       new Vector3(3.4f,0.02f,0.3f),Cream,t);
   foreach(float dz in new[]{-5.5f,5.5f})
     Box("DahabRoadEdge",new Vector3(438f,0.1f,160f+dz),
       new Vector3(196f,0.02f,0.3f),Sky,t);
   Box("DahabSouthSidewalk",new Vector3(438f,0.09f,151f),
     new Vector3(196f,0.12f,5f),Cream,t);
   Box("DahabNorthSidewalk",new Vector3(438f,0.09f,169f),
     new Vector3(196f,0.12f,5f),Cream,t);
   for(int i=0;i<8;i++){ float x=360f+i*24f;
     if(Mathf.Abs(x-468f)>16f)Palm(new Vector3(x,0f,172f),8.2f,0.8f);
     Box("DahabBench",new Vector3(x+6f,0.55f,167f),
       new Vector3(3.6f,0.24f,1f),Wood,t);
     Cyl("DahabStreetLampPost",new Vector3(x+11f,2.6f,167f),
       0.14f,5.2f,Steel,t);
     Sph("DahabStreetLamp",new Vector3(x+11f,5.45f,167f),
       Vector3.one*0.55f,Glow,t,true); }
   AddLamp(new Vector3(468f,7f,156f),new Color(1f,.85f,.6f),18f,36f);
   AddLamp(new Vector3(520f,7f,180f),new Color(1f,.85f,.6f),16f,34f);
   AddLamp(new Vector3(520f,7f,120f),new Color(1f,.8f,.55f),16f,34f); }
  void AddLamp(Vector3 p,Color c,float intensity,float range){
   var go=new GameObject("DahabLamp");
   go.transform.SetParent(staticRoot.transform,false);
   go.transform.localPosition=p;
   var li=go.AddComponent<Light>();
   li.type=LightType.Point; li.color=c;
   li.intensity=intensity; li.range=range; li.shadows=LightShadows.None;
   lamps.Add(li); }
  // ---- Sinai mountains behind the town ----
  void BuildMountains(){ var t=staticRoot.transform;
   for(int i=0;i<6;i++){
     float z=52f+i*44f, s=52f+(i%3)*16f;
     Sph("DahabMountain",new Vector3(338f,-s*0.22f,z),
       new Vector3(s,s*0.62f,s*0.9f),i%2==0?Rock:RockD,t);
     Sph("DahabMountainTop",new Vector3(342f,s*0.18f,z+4f),
       new Vector3(s*0.5f,s*0.34f,s*0.45f),Sand,t); }
   Box("DahabHillSignBoard",new Vector3(372f,14f,156f),
     new Vector3(0.6f,4.4f,34f),SeaDeep,t,true);
   Sign(t,"دهب 🤿",new Vector3(372.42f,14f,156f),-90f,2.6f,32f);
   foreach(float dz in new[]{-14f,14f})
     Cyl("DahabHillSignPost",new Vector3(372f,6f,156f+dz),
       0.24f,12f,Steel,t); }
  // ---- wooden boardwalk along the shore ----
  void BuildBoardwalk(){ var t=staticRoot.transform;
   Box("DahabBoardwalk",new Vector3(528f,0.22f,160f),
     new Vector3(16f,0.4f,216f),WoodL,t,false,true);
   for(int i=0;i<36;i++)
     Box("DahabPlankLine",new Vector3(528f,0.44f,56f+i*6f),
       new Vector3(16f,0.03f,0.35f),WoodD,t);
   foreach(float dx in new[]{-7.6f,7.6f})
     Box("DahabBoardwalkEdge",new Vector3(528f+dx,0.46f,160f),
       new Vector3(0.5f,0.06f,216f),Turq,t,true);
   // sea railing: posts + two rails on the east edge
   for(int i=0;i<22;i++){
     float z=58f+i*10f;
     Cyl("DahabRailPost",new Vector3(535.4f,1.1f,z),0.14f,1.5f,WoodD,t);
     Sph("DahabRailLamp",new Vector3(535.4f,2.05f,z),
       Vector3.one*0.42f,Glow,t,true); }
   foreach(float y in new[]{1.05f,1.7f})
     Box("DahabRail",new Vector3(535.4f,y,160f),
       new Vector3(0.12f,0.12f,214f),Wood,t);
   for(int i=0;i<8;i++){ float z=72f+i*26f;
     Box("DahabBoardBench",new Vector3(533f,0.75f,z),
       new Vector3(1f,0.24f,3.6f),Wood,t);
     Palm(new Vector3(521f,0f,z+10f),8f,-0.6f); }
   // Bedouin seating: low cushions + tea tables on the walk
   Color[] cush={Red,Purple,Teal,Orange,Pink,Gold};
   for(int i=0;i<6;i++){ float z=92f+i*28f;
     for(int k=0;k<3;k++)
       Box("DahabCushion",new Vector3(524f+k*2.2f,0.62f,z),
         new Vector3(1.9f,0.45f,1.9f),cush[(i+k)%6],t);
     Cyl("DahabTeaTable",new Vector3(526.2f,0.75f,z+2.6f),
       1.5f,0.6f,WoodD,t);
     Cyl("DahabTeapot",new Vector3(526.2f,1.25f,z+2.6f),
       0.45f,0.55f,Gold,t,true); }
   // string lights over the boardwalk
   for(int s=0;s<7;s++){ float z0=66f+s*30f;
     Beam(t,new Vector3(521f,6.4f,z0),new Vector3(535f,6.4f,z0+15f),
       0.05f,Dark);
     for(int k=1;k<6;k++){
       Vector3 p=Vector3.Lerp(new Vector3(521f,6.4f,z0),
         new Vector3(535f,6.4f,z0+15f),k/6f);
       p.y-=Mathf.Sin(k/6f*Mathf.PI)*0.9f;
       Sph("DahabStringBulb",p,Vector3.one*0.34f,Glow,t,true); } }
   Box("DahabBoardwalkSignBoard",new Vector3(528f,8.4f,160f),
     new Vector3(0.6f,2f,22f),SeaDeep,t);
   Sign(t,"ممشى دهب 🌊",new Vector3(527.58f,8.4f,160f),90f,1.05f,20f);
   Sign(t,"ممشى دهب 🌊",new Vector3(528.42f,8.4f,160f),-90f,1.05f,20f);
   foreach(float dz in new[]{-13f,13f})
     Cyl("DahabBoardwalkSignPost",new Vector3(528f,4f,160f+dz),
       0.2f,6.8f,WoodD,t);
   // souvenir stalls on the west edge of the walk
   string[] stallSigns={"هدايا دهب 🐚","فضة وخرز ✨","تيشيرتات الغوص 🤿"};
   for(int i=0;i<3;i++){ float z=104f+i*52f;
     Box("DahabStall",new Vector3(519f,1f,z),
       new Vector3(4.4f,2f,9f),Wood,t,false,true);
     var awn=Box("DahabStallAwning",new Vector3(519f,4.4f,z),
       new Vector3(6f,0.22f,10.4f),cush[i*2],t);
     awn.transform.localRotation=Quaternion.Euler(0f,0f,-10f);
     for(int k=0;k<4;k++)
       Sph("DahabStallGoods",new Vector3(521.4f,2.35f,z-3.2f+k*2.1f),
         Vector3.one*0.95f,cush[(i+k)%6],t);
     Box("DahabStallSignBoard",new Vector3(521.4f,3.6f,z),
       new Vector3(0.3f,1.2f,9f),Navy,t);
     Sign(t,stallSigns[i],new Vector3(521.62f,3.6f,z),-90f,0.62f,8.4f);
     StallCount++; } }
  // ---- boardwalk cafes facing the sea ----
  void Cafe(float z,Color accent,string sign,int seed){
   var t=staticRoot.transform; float x=502f;
   Box("DahabCafe",new Vector3(x,3f,z),
     new Vector3(18f,6f,20f),White,t,false,true);
   Box("DahabCafeBase",new Vector3(x,0.5f,z),
     new Vector3(18.8f,1f,20.8f),accent,t);
   Box("DahabCafeRoof",new Vector3(x,6.3f,z),
     new Vector3(19f,0.6f,21f),WoodD,t);
   // open sea-facing front: glass + pillars + awning
   Box("DahabCafeGlass",new Vector3(x+9.1f,2.8f,z),
     new Vector3(0.3f,4.4f,17f),Glass,t,true);
   foreach(float dz in new[]{-8f,-2.7f,2.7f,8f})
     Box("DahabCafePillar",new Vector3(x+9.3f,3f,z+dz),
       new Vector3(0.55f,6f,0.55f),accent,t);
   var awn=Box("DahabCafeAwning",new Vector3(x+12.4f,5.6f,z),
     new Vector3(7f,0.22f,20f),accent,t);
   awn.transform.localRotation=Quaternion.Euler(0f,0f,12f);
   Box("DahabCafeSignBoard",new Vector3(x+9.4f,7.4f,z),
     new Vector3(0.4f,1.8f,16f),Navy,t);
   Sign(t,sign,new Vector3(x+9.68f,7.4f,z),-90f,0.95f,15f);
   // terrace: tables, umbrellas, juice glasses
   for(int k=0;k<3;k++){ float tz=z-6.4f+k*6.4f;
     Cyl("DahabCafeTable",new Vector3(x+13.4f,0.85f,tz),
       1.7f,0.7f,WoodL,t);
     Cyl("DahabUmbrellaPole",new Vector3(x+13.4f,2.4f,tz),
       0.1f,3.6f,WoodD,t);
     var umb=Cyl("DahabUmbrella",new Vector3(x+13.4f,4.3f,tz),
       4.6f,0.7f,accent,t);
     umb.transform.localScale=new Vector3(4.6f,0.35f,4.6f);
     Cyl("DahabJuiceGlass",new Vector3(x+13.1f,1.45f,tz+0.3f),
       0.28f,0.5f,Orange,t,true);
     foreach(float dz in new[]{-1.7f,1.7f})
       Box("DahabCafeChair",new Vector3(x+13.4f,0.62f,tz+dz),
         new Vector3(0.95f,0.85f,0.95f),Wood,t); }
   Sph("DahabCafeLantern",new Vector3(x+9.8f,4.9f,z-8.6f),
     Vector3.one*0.55f,Glow,t,true);
   Sph("DahabCafeLantern2",new Vector3(x+9.8f,4.9f,z+8.6f),
     Vector3.one*0.55f,Glow,t,true);
   CafeCount++; }
  void BuildCafes(){
   string[] signs={"كافيه البلو هول ☕","كافيه الممشى 🌊",
     "كافيه الشعاب 🪸","كافيه الغروب 🌅","كافيه البدوي 🏜️"};
   Color[] accents={Sea,Terra,Pink,Orange,Purple};
   for(int i=0;i<5;i++)Cafe(88f+i*36f,accents[i],signs[i],i);
   AddLamp(CafePos+new Vector3(14f,6f,0f),
     new Color(1f,.8f,.55f),15f,32f); }
  // ---- dive centres on the north side of main street ----
  void DiveShop(float x,Color accent,string sign){
   var t=staticRoot.transform; float z=184f;
   Box("DahabDiveShop",new Vector3(x,3.2f,z),
     new Vector3(20f,6.4f,16f),Cream,t,false,true);
   Box("DahabDiveShopRoof",new Vector3(x,6.7f,z),
     new Vector3(21f,0.6f,17f),accent,t);
   Box("DahabDiveShopGlass",new Vector3(x,2.6f,z-8.1f),
     new Vector3(15f,4f,0.3f),Glass,t,true);
   Box("DahabDiveShopSignBoard",new Vector3(x,7.9f,z-8.3f),
     new Vector3(17f,1.9f,0.4f),SeaDeep,t);
   Sign(t,sign,new Vector3(x,7.9f,z-8.58f),0f,1f,16f);
   // tank rack + wetsuits outside the door
   for(int k=0;k<5;k++){
     Cyl("DahabTank",new Vector3(x-6f+k*1.4f,0.95f,z-10.4f),
       0.62f,1.9f,k%2==0?Yellow:Steel,t);
     Cyl("DahabTankValve",new Vector3(x-6f+k*1.4f,2.05f,z-10.4f),
       0.2f,0.35f,Dark,t); }
   for(int k=0;k<3;k++)
     Box("DahabWetsuit",new Vector3(x+3.4f+k*1.9f,1.7f,z-10.2f),
       new Vector3(1.1f,3.1f,0.4f),k==1?Red:Dark,t);
   Box("DahabFinBox",new Vector3(x+7.6f,0.7f,z-10.2f),
     new Vector3(2.6f,1.4f,1.6f),accent,t);
   Sph("DahabShopLantern",new Vector3(x-8.6f,4.9f,z-8.6f),
     Vector3.one*0.55f,Glow,t,true); }
  void BuildDiveShops(){
   DiveShop(428f,Sea,"مركز غوص دهب 🤿");
   DiveShop(470f,Terra,"مدرسة الغوص 🐠");
   DiveShop(512f,Teal,"معدات سنوركل 🪸");
   // whitewashed guest houses south side
   string[] signs={"بيت ضيافة دهب","فندق الممشى 🌊",null,"كامب البدوي 🏜️"};
   Color[] accents={Turq,Gold,Pink,Terra};
   for(int i=0;i<4;i++){ float x=392f+i*30f;
     if(Mathf.Abs(x-468f)<18f)continue;
     var t=staticRoot.transform;
     Box("DahabGuestHouse",new Vector3(x,3.4f,136f),
       new Vector3(18f,6.8f,14f),White,t,false,true);
     Box("DahabGuestRoof",new Vector3(x,7.1f,136f),
       new Vector3(19f,0.6f,15f),accents[i],t);
     Box("DahabGuestDoor",new Vector3(x,1.9f,143.1f),
       new Vector3(2.6f,3.8f,0.3f),WoodD,t);
     foreach(float dx in new[]{-5.4f,5.4f})
       Box("DahabGuestWindow",new Vector3(x+dx,3.8f,143.1f),
         new Vector3(2.2f,2.4f,0.3f),Glass,t,true);
     if(signs[i]!=null){
       Box("DahabGuestSignBoard",new Vector3(x,8.2f,142.6f),
         new Vector3(14f,1.6f,0.35f),Navy,t);
       Sign(t,signs[i],new Vector3(x,8.2f,142.85f),180f,0.85f,13f); } } }
  // ---- the sea: surface, reef flat, seabed ----
  void BuildSea(){ var t=seaRoot.transform;
   Box("DahabSea",new Vector3(624f,-0.12f,160f),
     new Vector3(152f,0.24f,300f),Sea,t);
   Box("DahabSeaShallow",new Vector3(556f,0.02f,160f),
     new Vector3(18f,0.1f,300f),Turq,t);
   Box("DahabSeaDeepBand",new Vector3(682f,-0.05f,160f),
     new Vector3(36f,0.16f,300f),SeaDeep,t);
   // seabed far below, sandy with reef patches
   Box("DahabSeabed",new Vector3(624f,-16.4f,160f),
     new Vector3(170f,0.8f,320f),new Color(.22f,.36f,.34f),t);
   for(int i=0;i<10;i++){
     float x=566f+(i%5)*26f, z=66f+(i/5)*150f+(i%3)*18f;
     Sph("DahabReefPatch",new Vector3(x,-16.1f,z),
       new Vector3(13f+(i%3)*5f,2f,10f),Reef,t); }
   // deep-water backdrop + god rays so underwater reads blue
   Box("DahabDeepBackdrop",new Vector3(688f,-8f,160f),
     new Vector3(4f,17f,320f),SeaDeep,t,true);
   Box("DahabDeepBackdropN",new Vector3(624f,-8f,318f),
     new Vector3(170f,17f,4f),SeaDeep,t,true);
   Box("DahabDeepBackdropS",new Vector3(624f,-8f,2f),
     new Vector3(170f,17f,4f),SeaDeep,t,true);
   for(int i=0;i<8;i++){
     var ray=Box("DahabGodRay",new Vector3(576f+i*13f,-7f,96f+i*24f),
       new Vector3(1.4f,15f,1.4f),new Color(.25f,.60f,.72f),t,true);
     ray.transform.localRotation=Quaternion.Euler(14f,0f,10f); }
   // reef wall dropping off the shore (the dive wall)
   Box("DahabReefWall",new Vector3(552f,-8f,160f),
     new Vector3(7f,16f,290f),Reef,t);
   for(int row=0;row<2;row++)
     for(int i=0;i<4;i++){
       var w=Box("DahabWaveFoam",
         new Vector3(550f+row*7f,0.14f,70f+i*62f+(row%2)*24f),
         new Vector3(0.9f,0.07f,42f),Foam,t);
       waves.Add(w.transform); }
   // moored dive boats bobbing off the boardwalk
   foreach(var (bx,bz,bc) in new[]{(572f,196f,White),(580f,128f,Terra)}){
     Box("DahabBoatHull",new Vector3(bx,0.7f,bz),
       new Vector3(5f,1.6f,15f),bc,t);
     Box("DahabBoatCabin",new Vector3(bx,2.3f,bz-2f),
       new Vector3(3.8f,2f,6f),White,t);
     Box("DahabBoatRoof",new Vector3(bx,3.6f,bz-2f),
       new Vector3(4.6f,0.35f,7.4f),Sea,t);
     Cyl("DahabBoatMast",new Vector3(bx,5.4f,bz+3.4f),
       0.14f,5.6f,WoodD,t);
     Box("DahabBoatFlag",new Vector3(bx,7.8f,bz+4.1f),
       new Vector3(0.06f,0.7f,1.5f),Red,t,true);
     for(int k=0;k<3;k++)
       Cyl("DahabBoatTank",new Vector3(bx-1.2f+k*1.2f,1.95f,bz+4.6f),
         0.5f,1.5f,Yellow,t); }
   flashGo=Sph("DahabPhotoFlash",Vector3.zero,Vector3.one*0.9f,White,
     transform,true);
   flashGo.transform.position=PhotoPoint+Vector3.up*3.2f;
   flashGo.SetActive(false); }
  // ---- Blue Hole: deep sink, reef ring, pier, the Arch ----
  void BuildBlueHole(){ var t=seaRoot.transform; var c=BlueHolePos;
   Cyl("BlueHole",c+new Vector3(0f,0.06f,0f),68f,0.3f,HoleDeep,t,true);
   Cyl("BlueHoleMid",c+new Vector3(0f,0.1f,0f),48f,0.24f,SeaDeep,t,true);
   Cyl("BlueHoleCore",c+new Vector3(0f,0.14f,0f),26f,0.2f,
     new Color(.01f,.10f,.34f),t,true);
   // reef ring around the hole, breaking the surface
   for(int i=0;i<26;i++){
     float a=i/26f*Mathf.PI*2f;
     float x=c.x+Mathf.Cos(a)*37f, z=c.z+Mathf.Sin(a)*37f;
     if(x<556f)continue; // saddle opening toward the pier
     Sph("BlueHoleReef",new Vector3(x,-1.5f,z),
       new Vector3(7f,2.2f,6f),i%3==0?Reef:Turq,t);
     Sph("BlueHoleReefTop",new Vector3(x,0.15f,z),
       new Vector3(4.2f,1.1f,3.6f),i%2==0?CoralO:CoralP,t); }
   // the Arch: rock tunnel mouth on the east wall underwater
   var ct=coralRoot.transform;
   Box("BlueHoleArchTop",new Vector3(630f,-7.5f,258f),
     new Vector3(10f,4.5f,26f),Reef,ct);
   foreach(float dz in new[]{-13f,13f})
     Box("BlueHoleArchLeg",new Vector3(630f,-12.5f,258f+dz),
       new Vector3(10f,8f,6f),Reef,ct);
   Sph("BlueHoleArchGlow",new Vector3(636f,-11f,258f),
     new Vector3(3f,7f,16f),Turq,ct,true);
   // wooden pier from boardwalk to the saddle
   var st=staticRoot.transform;
   Box("DahabPier",new Vector3(548f,0.85f,244f),
     new Vector3(30f,0.4f,6f),WoodL,st,false,true);
   for(int i=0;i<6;i++)
     Cyl("DahabPierPost",new Vector3(536f+i*5.4f,-1.4f,241.4f),
       0.32f,4.4f,WoodD,st);
   for(int i=0;i<6;i++)
     Cyl("DahabPierPost2",new Vector3(536f+i*5.4f,-1.4f,246.6f),
       0.32f,4.4f,WoodD,st);
   Box("DahabPierSignBoard",new Vector3(540f,5.6f,244f),
     new Vector3(0.5f,2.2f,20f),SeaDeep,st);
   Sign(st,"البلو هول 🤿",new Vector3(539.68f,5.6f,244f),90f,1.15f,18f);
   Sign(st,"البلو هول 🤿",new Vector3(540.32f,5.6f,244f),-90f,1.15f,18f);
   foreach(float dz in new[]{-8.6f,8.6f})
     Cyl("DahabPierSignPost",new Vector3(540f,2.8f,244f+dz),
       0.18f,5.6f,WoodD,st);
   // dive entry platform + ladder + tanks at the saddle
   Box("DahabDivePlatform",new Vector3(560f,0.5f,244f),
     new Vector3(9f,0.5f,9f),Wood,st,false,true);
   for(int k=0;k<4;k++)
     Cyl("DahabPlatformTank",new Vector3(557.6f+k*1.5f,1.7f,240.8f),
       0.6f,1.9f,k%2==0?Yellow:Steel,st);
   foreach(float dx in new[]{-0.8f,0.8f})
     Cyl("DahabLadderRail",new Vector3(564.6f,-1.6f,244f+dx),
       0.09f,5.2f,Steel,st);
   for(int k=0;k<4;k++)
     Box("DahabLadderRung",new Vector3(564.6f,-0.4f-k*1.1f,244f),
       new Vector3(0.12f,0.12f,1.7f),Steel,st);
   AddLamp(new Vector3(544f,6f,244f),new Color(.8f,.95f,1f),14f,30f); }
  // ---- coral garden underwater ----
  void CoralCluster(Vector3 p,int seed,float s){
   var t=coralRoot.transform;
   Color[] cols={CoralR,CoralO,CoralP,CoralY,CoralG,Turq};
   Sph("DahabCoralBase",p+new Vector3(0f,0.5f*s,0f),
     new Vector3(3.2f*s,1.6f*s,3.2f*s),Reef,t);
   // staghorn branches
   for(int i=0;i<6;i++){
     float a=(seed*1.7f+i)*1.05f;
     Vector3 top=p+new Vector3(Mathf.Cos(a)*1.5f*s,
       (2.6f+(i%3)*0.8f)*s,Mathf.Sin(a)*1.5f*s);
     Beam(t,p+Vector3.up*0.8f*s,top,0.34f*s,cols[(seed+i)%6]);
     Sph("DahabCoralTip",top,Vector3.one*0.55f*s,
       cols[(seed+i+2)%6],t); }
   // table coral + brain coral + anemone
   var tab=Cyl("DahabTableCoral",p+new Vector3(2.2f*s,1.9f*s,0.8f*s),
     3.6f*s,0.35f*s,cols[(seed+1)%6],t);
   Cyl("DahabTableStem",p+new Vector3(2.2f*s,0.9f*s,0.8f*s),
     0.5f*s,1.8f*s,Reef,t);
   Sph("DahabBrainCoral",p+new Vector3(-2.1f*s,0.8f*s,-0.6f*s),
     new Vector3(2.3f*s,1.7f*s,2.3f*s),cols[(seed+3)%6],t);
   for(int k=0;k<5;k++){
     float a=k/5f*Mathf.PI*2f;
     Beam(t,p+new Vector3(-0.6f*s,1.1f*s,1.8f*s),
       p+new Vector3(-0.6f*s+Mathf.Cos(a)*0.7f*s,2.1f*s,
         1.8f*s+Mathf.Sin(a)*0.7f*s),0.16f*s,Pink); }
   CoralCount++; }
  void BuildCoralGarden(){
   // along the reef wall (the dive wall) + around Blue Hole
   for(int i=0;i<14;i++){
     float z=62f+i*15f;
     CoralCluster(new Vector3(558f,-15.8f,z),i,1.55f);
     if(i%2==0)CoralCluster(new Vector3(568f,-14.2f,z+7f),i+3,1.15f); }
   for(int i=0;i<12;i++){
     float a=i/12f*Mathf.PI*2f;
     float x=BlueHolePos.x+Mathf.Cos(a)*42f;
     float z=BlueHolePos.z+Mathf.Sin(a)*42f;
     if(x<560f)continue;
     CoralCluster(new Vector3(x,-15.8f,z),i+5,1.7f); }
   CoralCluster(new Vector3(592f,-15.8f,258f),7,2.1f);
   CoralCluster(new Vector3(618f,-15.8f,244f),9,1.2f);
   CoralCluster(new Vector3(618f,-15.8f,272f),11,1.2f);
   // sea fans on the wall
   var t=coralRoot.transform;
   for(int i=0;i<10;i++){
     float z=76f+i*19f;
     var fan=Box("DahabSeaFan",new Vector3(556.5f,-9.5f,z),
       new Vector3(0.18f,4.6f,3.6f),i%2==0?CoralP:Purple,t,true);
     fan.transform.localRotation=Quaternion.Euler(0f,18f,0f); }
   // giant clams + starfish on the sand
   for(int i=0;i<8;i++){
     float x=574f+(i%4)*22f, z=92f+(i/4)*120f+(i%3)*14f;
     Sph("DahabClam",new Vector3(x,-15.5f,z),
       new Vector3(2.2f,1.1f,1.7f),Purple,t,true);
     Sph("DahabClamLip",new Vector3(x,-15.05f,z),
       new Vector3(1.9f,0.5f,1.3f),Turq,t,true);
     var star=Box("DahabStarfish",new Vector3(x+4f,-15.85f,z+3f),
       new Vector3(1.5f,0.28f,1.5f),CoralO,t,true);
     star.transform.localRotation=Quaternion.Euler(0f,i*27f,0f); } }
  // ---- animated fish schools + turtles + bubbles ----
  void MakeFish(Vector3 centre,float r,float dep,Color c,float sp){
   var go=new GameObject("DahabFish");
   go.transform.SetParent(fishRoot.transform,false);
   Sph("DahabFishBody",Vector3.zero,new Vector3(0.34f,0.42f,1.15f),
     c,go.transform,true);
   var tail=Box("DahabFishTail",new Vector3(0f,0f,-0.78f),
     new Vector3(0.08f,0.62f,0.5f),c,go.transform,true);
   tail.transform.localRotation=Quaternion.Euler(0f,0f,0f);
   Sph("DahabFishEye",new Vector3(0.16f,0.1f,0.42f),
     Vector3.one*0.12f,Dark,go.transform);
   fish.Add(new Fish{t=go.transform,c=centre,r=r,dep=dep,sp=sp,
     ph=fish.Count*0.83f});
   FishCount++; }
  void BuildFish(){
   Color[] cols={Yellow,Blue,CoralO,Pink,Turq,Red};
   // Blue Hole school circling the hole
   for(int i=0;i<26;i++)
     MakeFish(BlueHolePos,16f+(i%5)*4.5f,-5f-(i%4)*2.2f,
       cols[i%6],0.16f+(i%3)*0.03f);
   // reef-wall school
   for(int i=0;i<20;i++)
     MakeFish(new Vector3(578f,0f,150f),34f+(i%4)*7f,
       -6f-(i%3)*2.6f,cols[(i+2)%6],0.11f+(i%3)*0.02f);
   // snorkel reef school, shallow
   for(int i=0;i<16;i++)
     MakeFish(new Vector3(572f,0f,110f),13f+(i%4)*3.6f,
       -2.6f-(i%3)*1.1f,cols[(i+4)%6],0.2f+(i%3)*0.03f);
   // turtles cruising the wall
   foreach(var (tx,tz) in new[]{(580f,210f),(586f,96f)}){
     var go=new GameObject("DahabTurtle");
     go.transform.SetParent(fishRoot.transform,false);
     go.transform.localPosition=new Vector3(tx,-7f,tz);
     Sph("DahabTurtleShell",Vector3.zero,new Vector3(1.7f,0.75f,2.2f),
       Green,go.transform,true);
     Sph("DahabTurtleHead",new Vector3(0f,0.1f,1.45f),
       Vector3.one*0.55f,CoralG,go.transform,true);
     foreach(float dx in new[]{-1.15f,1.15f})
       foreach(float dz in new[]{-0.8f,0.8f}){
         var flip=Box("DahabTurtleFlipper",new Vector3(dx,-0.1f,dz),
           new Vector3(0.95f,0.14f,0.55f),CoralG,go.transform,true);
         flip.transform.localRotation=
           Quaternion.Euler(0f,dx<0f?-32f:32f,0f); }
     turtles.Add(go.transform); }
   // diver bubbles (shown while diving)
   for(int i=0;i<14;i++){
     var b=Sph("DahabBubble",Vector3.zero,
       Vector3.one*(0.16f+(i%4)*0.07f),Foam,fishRoot.transform,true);
     b.SetActive(false); bubbles.Add(b.transform); } }
  void BuildParking(){ var t=staticRoot.transform;
   Box("DahabParkingApronW",new Vector3(392f,0.055f,138f),
     new Vector3(64f,0.05f,8f),Asphalt,t);
   Box("DahabParkingApronE",new Vector3(500f,0.055f,138f),
     new Vector3(40f,0.05f,8f),Asphalt,t);
   for(int i=0;i<9;i++)
     Box("DahabBayLineW",new Vector3(362.6f+i*7.3f,0.1f,138f),
       new Vector3(0.25f,0.02f,7.6f),Cream,t);
   for(int i=0;i<6;i++)
     Box("DahabBayLineE",new Vector3(482.6f+i*7.3f,0.1f,138f),
       new Vector3(0.25f,0.02f,7.6f),Cream,t);
   Box("DahabParkingSignBoard",new Vector3(500f,3.2f,133f),
     new Vector3(12f,1.7f,0.3f),Gold,t,true);
   Sign(t,"موقف دهب",new Vector3(500f,3.2f,132.65f),0f,0.65f,11f);
   Cyl("DahabParkingSignPost",new Vector3(500f,1.5f,133f),0.18f,3f,Steel,t);
   string[] models={"CarSUV","Taxi","CarSedan","Microbus",
     "CarHatch","CarSUV","Taxi","CarSedan"};
   float[] xs={366.3f,380.9f,395.5f,410.1f,
     486.3f,500.9f,515.5f,424.7f};
   for(int i=0;i<models.Length;i++){
     var prefab=Resources.Load<GameObject>("Models/"+models[i]);
     if(!prefab) continue;
     var go=Object.Instantiate(prefab,carsRoot.transform);
     go.name="DahabParkedCar_"+models[i];
     var pos=new Vector3(xs[i],0f,138f);
     go.transform.localPosition=pos;
     go.transform.rotation=Quaternion.Euler(-90f,0f,0f);
     go.transform.localScale=Vector3.one*100f;
     foreach(var col in go.GetComponentsInChildren<Collider>()) Destroy(col);
     ParkedCarPositions.Add(pos); ParkedCars++; } }
  // ---- people: ready models only ----
  Person MakePerson(string model,Vector3 pos,float yaw,bool female,int kind){
   var go=new GameObject("DahabPerson_"+model);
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
   peopleRoot=new GameObject("DahabPeople");
   peopleRoot.transform.SetParent(transform,false);
   string[] models={"PedCasual","PedWoman","PedHijab","PedHoodie",
     "PedBusiness","PedHijabGirl","PedGalabeya","PedAbaya"};
   for(int i=0;i<5;i++) // boardwalk strollers (walk the z axis)
     MakePerson(models[i%8],new Vector3(527f+(i%2)*3f,0.45f,84f+i*38f),
       i%2==0?0f:180f,i%3==0,1);
   MakePerson("PedWoman",new Vector3(524f,0.45f,192f),90f,true,0);
   MakePerson("PedCasual",new Vector3(532f,0.45f,200f),-90f,false,0);
   MakePerson("PedHijab",new Vector3(515f,0.15f,154f),90f,true,0);
   MakePerson("PedWorker",new Vector3(515f,0.15f,168f),90f,false,0);
   MakePerson("PedCasual",new Vector3(546f,1.1f,242f),90f,false,0);
   MakePerson("PedWoman",new Vector3(546f,1.1f,247f),90f,true,0);
   MakePerson("PedGalabeya",new Vector3(468f,0.15f,174f),180f,false,2);
   MakePerson("PedCasual",new Vector3(500f,0.15f,174f),180f,false,0);
   MakePerson("PedHijabGirl",new Vector3(528f,0.45f,116f),90f,true,0); }
  void BuildTraffic(){
   string[] models={"Taxi","CarSUV","CarSedan","Microbus"};
   for(int i=0;i<4;i++){
     var prefab=Resources.Load<GameObject>("Models/"+models[i]);
     if(!prefab)continue;
     var holder=new GameObject("DahabTrafficCar_"+models[i]);
     holder.transform.SetParent(root.transform,false);
     float lane=i%2==0?163f:157f;
     float x=362f+i*46f;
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
   if(Busy){ Toast("استنى النشاط اللي شغال يخلص الأول 🤿"); return false; }
   if(player&&player.Riding){
     Toast("انزل من الموتوسيكل الأول (F) 🏍️"); return false; }
   return true; }
  void LockPlayer(bool on){
   if(!player)return;
   player.enabled=!on;
   if(player.cc)player.cc.enabled=!on;
   if(!on&&player.Rig)player.Rig.Snap(); }
  void Bell(){
   if(AudioManager.I)AudioManager.I.PlayAt(DivePoint,"offer_ping",0.85f,1.5f); }
  static float Smooth(float u){ u=Mathf.Clamp01(u);
   return u*u*(3f-2f*u); }
  // dive loop: pier -> descend saddle -> circle the hole ->
  // through the Arch mouth -> back -> ascend at the ladder
  static readonly Vector3[] DiveLoop={
   new Vector3(560f,0.9f,244f),new Vector3(572f,-4f,248f),
   new Vector3(592f,-8f,230f),new Vector3(614f,-10f,244f),
   new Vector3(622f,-11f,258f),new Vector3(614f,-9f,274f),
   new Vector3(592f,-7f,284f),new Vector3(570f,-4f,264f),
   new Vector3(562f,-1f,248f),new Vector3(560f,0.9f,244f)};
  public bool StartDive(){
   if(!ReadyOnFoot())return false;
   if(!EconomySystem.Spend(DiveFare)){
     Toast($"معكش {DiveFare} ج.م لغطسة البلو هول 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   DiveState="descending"; rideT=0f; DiveProgress=0f;
   camT=0f; camView=0;
   LockPlayer(true);
   if(player)player.transform.position=DivePoint+Vector3.up*1.1f;
   pillT=0f; UpdatePill(0f);
   Toast($"غطسة بلو هول 🤿 -{DiveFare} ج.م — البس المعدات وانزل يا كابتن");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  void StepDive(float dt){
   if(!Diving)return;
   rideT+=dt; camT+=dt;
   if(camT>7f){ camT=0f; camView=(camView+1)%3; }
   float total=30f; float u=Mathf.Clamp01(rideT/total);
   DiveProgress=u;
   DiveState=u<0.12f?"descending":u>0.9f?"ascending":"diving";
   float seg=u*(DiveLoop.Length-1);
   int si=Mathf.Min(DiveLoop.Length-2,(int)seg);
   float su=seg-si;
   Vector3 pos=Vector3.Lerp(DiveLoop[si],DiveLoop[si+1],
     Smooth(su)*0.4f+su*0.6f);
   pos.y+=Mathf.Sin(timeAcc*1.4f)*0.35f; // gentle buoyancy
   Vector3 dir=DiveLoop[si+1]-DiveLoop[si];
   if(player){ player.transform.position=pos;
     if(dir.sqrMagnitude>1f){
       float yaw=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
       float pitch=Mathf.Clamp(-Mathf.Atan2(dir.y,
         new Vector2(dir.x,dir.z).magnitude)*Mathf.Rad2Deg,-38f,38f);
       float swim=u<0.06f||u>0.95f?0f:72f; // horizontal underwater
       player.transform.rotation=Quaternion.Euler(
         swim+pitch*0.5f,yaw,Mathf.Sin(timeAcc*1.1f)*7f); } }
   // bubbles stream up from the diver
   for(int i=0;i<bubbles.Count;i++){
     var b=bubbles[i]; if(!b)continue;
     bool show=u>0.05f&&u<0.96f;
     if(b.gameObject.activeSelf!=show)b.gameObject.SetActive(show);
     if(show){
       float ph=(timeAcc*0.55f+i*0.37f)%1f;
       b.position=pos+new Vector3(Mathf.Sin(i*2.4f)*0.5f,
         ph*7f,Mathf.Cos(i*1.9f)*0.5f); } }
   if(u>=1f){
     DiveState="idle"; DiveProgress=0f;
     foreach(var b in bubbles) if(b)b.gameObject.SetActive(false);
     var d=SaveSystem.Data;
     d.dahabDive++; d.stamina=Mathf.Min(100f,d.stamina+20f);
     EconomySystem.AddXp(30); SaveSystem.Save();
     if(player){ player.transform.position=DivePoint+Vector3.up*1.1f;
       player.transform.rotation=Quaternion.Euler(0f,-90f,0f); }
     LockPlayer(false);
     if(pill)pill.SetActive(false);
     Toast("غطسة البلو هول خلصت 🤿 الشعاب والسمك تحفة يا كابتن");
     if(AudioManager.I)AudioManager.I.Pickup();
     RefreshPanel(); } }
  public bool StartSnorkel(){
   if(!ReadyOnFoot())return false;
   if(!EconomySystem.Spend(SnorkelTicket)){
     Toast($"معكش {SnorkelTicket} ج.م لتذكرة السنوركل 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   SnorkelState="entering"; rideT=0f; SnorkelProgress=0f;
   camT=0f; camView=0;
   LockPlayer(true);
   if(player)player.transform.position=SnorkelPoint+Vector3.up*0.9f;
   pillT=0f; UpdatePill(0f);
   Toast($"تذكرة سنوركل 🐠 -{SnorkelTicket} ج.م — انزل فوق الشعاب");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  Vector3 SnorkelPos(float t){
   float a=t*0.32f;
   return new Vector3(568f+Mathf.Sin(a)*15f,
     -0.25f+Mathf.Sin(timeAcc*1.7f)*0.16f,
     110f+Mathf.Cos(a*0.8f)*17f); }
  void StepSnorkel(float dt){
   if(!Snorkeling)return;
   rideT+=dt; camT+=dt;
   if(camT>6f){ camT=0f; camView=(camView+1)%3; }
   switch(SnorkelState){
    case "entering": {
     float u=Smooth(rideT/1.8f);
     if(player)player.transform.position=Vector3.Lerp(
       SnorkelPoint+Vector3.up*0.9f,SnorkelPos(0f),u);
     if(rideT>=2.4f){ SnorkelState="floating"; rideT=0f;
       Toast("بتعوم فوق الشعاب 🐠 السمك الملون تحتك على طول"); }
     break; }
    case "floating": {
     float total=15f; float u=Mathf.Clamp01(rideT/total);
     SnorkelProgress=u;
     if(player){ player.transform.position=SnorkelPos(rideT);
       player.transform.rotation=Quaternion.Euler(78f,
         Mathf.Sin(timeAcc*0.35f)*40f,0f); }
     if(u>=1f){ SnorkelState="leaving"; rideT=0f;
       Toast("خلصنا السنوركل 🐠 ارجع على الممشى"); }
     break; }
    case "leaving": {
     float u=Smooth(rideT/1.8f);
     if(player){ player.transform.position=Vector3.Lerp(
         SnorkelPos(15f),SnorkelPoint+Vector3.up*0.9f,u);
       player.transform.rotation=Quaternion.Euler(
         Mathf.Lerp(78f,0f,u),-90f,0f); }
     if(rideT>=2.4f){
       SnorkelState="idle"; SnorkelProgress=0f;
       var d=SaveSystem.Data;
       d.dahabSnorkel++; d.stamina=100f;
       EconomySystem.AddXp(20); SaveSystem.Save();
       if(player)player.transform.rotation=Quaternion.Euler(0f,-90f,0f);
       LockPlayer(false);
       if(pill)pill.SetActive(false);
       Toast("السنوركل خلص 🐠 جسمك بقى خفيف ونشيط");
       if(AudioManager.I)AudioManager.I.Pickup();
       RefreshPanel(); }
     break; }
   } }
  public bool BuyJuice(){
   if(Busy)return false;
   if(juiceCooldown>0f){
     Toast("لسه شارب عصير، استنى شوية 🥤"); return false; }
   if(!EconomySystem.Spend(JuicePrice)){
     Toast($"عصير الممشى بـ{JuicePrice} ج.م، فلوسك مش مكفية 🥤");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   juiceCooldown=25f;
   var d=SaveSystem.Data;
   d.stamina=Mathf.Min(100f,d.stamina+25f);
   d.dahabCafe++; EconomySystem.AddXp(12); SaveSystem.Save();
   Toast($"شربت عصير في كافيه الممشى 🥤 -{JuicePrice} ج.م • مراتك {d.dahabCafe}");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); return true; }
  public bool TakePhoto(){
   Vector3 pp=player?player.transform.position:Vector3.zero;
   if(Vector3.Distance(pp,Centre)>190f){
     Toast("روح دهب الأول عشان تصوّر على الممشى 📸"); return false; }
   if(photoCooldown>0f){
     Toast("السياح بيظبطوا نفسهم للصورة اللي جاية 📸"); return false; }
   photoCooldown=20f; flashT=0.35f;
   if(flashGo)flashGo.SetActive(true);
   var d=SaveSystem.Data;
   EconomySystem.Earn(PhotoPay,"dahab boardwalk photo");
   EconomySystem.AddXp(16);
   d.dahabPhotos++; d.dahabEarned+=PhotoPay; SaveSystem.Save();
   Toast($"صوّرت السياح على ممشى دهب 📸 +{PhotoPay} ج.م • صورك {d.dahabPhotos}");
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
     bool on=nearDist<380f||Busy;
     if(on!=visible)SetVisible(on); }
   if(panel&&panel.activeSelf){
     panelT-=dt;
     if(panelT<=0f){ panelT=0.6f; RefreshPanel(); }
     FitPanel(panel,780f,680f); }
   if(photoCooldown>0f)photoCooldown-=dt;
   if(juiceCooldown>0f)juiceCooldown-=dt;
   if(flashT>0f){ flashT-=dt;
     if(flashT<=0f&&flashGo)flashGo.SetActive(false); }
   float hour=SaveSystem.Data!=null?SaveSystem.Data.dayTime:12f;
   float night=(hour>17.8f||hour<5.6f)?1f:0.3f;
   foreach(var li in lamps) if(li)li.intensity=18f*night;
   StepDive(dt); StepSnorkel(dt);
   UpdatePill(dt);
   if(!visible)return;
   for(int i=0;i<waves.Count;i++){
     var w=waves[i]; if(!w)continue;
     float ph=timeAcc*0.85f+i*0.9f;
     w.localPosition=new Vector3(550f+(i/4)*7f
       +Mathf.Sin(ph)*1.8f,0.14f,w.localPosition.z); }
   foreach(var f in fish){
     if(!f.t)continue;
     float a=timeAcc*f.sp+f.ph;
     Vector3 pos=new Vector3(f.c.x+Mathf.Cos(a)*f.r,
       f.dep+Mathf.Sin(timeAcc*0.9f+f.ph)*0.7f,
       f.c.z+Mathf.Sin(a)*f.r);
     Vector3 ahead=new Vector3(f.c.x+Mathf.Cos(a+0.08f)*f.r,
       pos.y,f.c.z+Mathf.Sin(a+0.08f)*f.r);
     f.t.localPosition=pos;
     if((ahead-pos).sqrMagnitude>0.001f)
       f.t.localRotation=Quaternion.LookRotation(ahead-pos)
         *Quaternion.Euler(0f,0f,Mathf.Sin(timeAcc*6f+f.ph)*14f); }
   for(int i=0;i<turtles.Count;i++){
     var tt=turtles[i]; if(!tt)continue;
     float a=timeAcc*0.05f+i*2.6f;
     Vector3 pos=new Vector3(582f+Mathf.Cos(a)*16f,
       -7f+Mathf.Sin(timeAcc*0.5f+i)*1.6f,
       (i==0?210f:96f)+Mathf.Sin(a)*22f);
     Vector3 ahead=new Vector3(582f+Mathf.Cos(a+0.05f)*16f,pos.y,
       (i==0?210f:96f)+Mathf.Sin(a+0.05f)*22f);
     tt.localPosition=pos;
     if((ahead-pos).sqrMagnitude>0.001f)
       tt.localRotation=Quaternion.LookRotation(ahead-pos); }
   foreach(var (t,speed,lane) in traffic){
     if(!t)continue;
     float x=t.localPosition.x+speed*dt;
     if(x>524f)x=356f; if(x<356f)x=524f;
     t.localPosition=new Vector3(x,0f,lane); }
   foreach(var p in people){
     if(!p.go||!p.go.activeInHierarchy)continue;
     if(p.kind==1){
       float off=Mathf.Sin(timeAcc*0.13f+p.ph)*16f;
       float dir=Mathf.Cos(timeAcc*0.13f+p.ph)>=0f?0f:180f;
       p.go.transform.localPosition=p.home+new Vector3(0f,0f,off);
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
   if(Diving){
     // underwater cameras: side tracking, front, wide hole view
     switch(camView%3){
      case 1: eye=bp+new Vector3(14f,2.5f,-12f);
        look=bp; break;
      case 2: eye=new Vector3(560f,-3f,222f);
        look=new Vector3(600f,-9f,258f); break;
      default: eye=bp+new Vector3(-15f,3f,10f);
        look=bp+new Vector3(6f,-1f,0f); break; } }
   else{
     switch(camView%3){
      case 1: eye=bp+new Vector3(16f,4f,-9f);
        look=bp; break;
      case 2: { float a=timeAcc*0.18f;
        eye=bp+new Vector3(Mathf.Sin(a)*26f,11f,Mathf.Cos(a)*26f);
        look=bp; break; }
      default: eye=bp+new Vector3(-17f,5.5f,7f);
        look=bp+new Vector3(5f,-1f,0f); break; } }
   cam.transform.position=Vector3.Distance(cam.transform.position,eye)>70f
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
   if(Diving){
     pillTitle.text=ArabicShaper.Shape("🤿 غطسة البلو هول");
     pillBody.text=ArabicShaper.Shape(
       (DiveState=="descending"?"بننزل على جدار الشعاب"
         :DiveState=="ascending"?"طالعين على السلم، على مهلك"
         :"بين الشعاب والسمك الملون")
       +$"\nخلصت {(int)(DiveProgress*100f)}٪ من الغطسة"); }
   else{
     pillTitle.text=ArabicShaper.Shape("🐠 سنوركل دهب");
     pillBody.text=ArabicShaper.Shape(
       (SnorkelState=="entering"?"انزل فوق الشعاب"
         :SnorkelState=="leaving"?"ارجع على الممشى"
         :"السمك الملون تحتك على طول")
       +$"\nخلصت {(int)(SnorkelProgress*100f)}٪ من السنوركل"); } }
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
   img.color=new Color(.02f,.22f,.42f,.97f);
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
   pill=new GameObject("HudPill_Dahab276");
   pill.transform.SetParent(rootC,false);
   var prt=pill.AddComponent<RectTransform>();
   prt.anchorMin=prt.anchorMax=new Vector2(0f,0.5f);
   prt.pivot=new Vector2(0f,0.5f);
   prt.anchoredPosition=new Vector2(14f,40f);
   prt.sizeDelta=new Vector2(252f,118f);
   var pimg=pill.AddComponent<Image>();
   pimg.sprite=Bootstrap.RoundedSprite; pimg.type=Image.Type.Sliced;
   pimg.color=new Color(.02f,.26f,.48f,.90f); pimg.raycastTarget=false;
   Bootstrap.PanelOutline(pill);
   pillTitle=Bootstrap.Txt(pill.transform,"",20,new Vector2(.5f,1f),
     new Vector2(0f,-24f),new Color(.75f,.92f,1f));
   pillTitle.name="DahabPillTitle276";
   pillTitle.rectTransform.sizeDelta=new Vector2(240f,32f);
   pillTitle.raycastTarget=false;
   pillBody=Bootstrap.Txt(pill.transform,"",18,new Vector2(.5f,1f),
     new Vector2(0f,-72f),Color.white);
   pillBody.name="DahabPillBody276";
   pillBody.rectTransform.sizeDelta=new Vector2(240f,58f);
   pillBody.lineSpacing=1.15f; pillBody.raycastTarget=false;
   pill.SetActive(false);
   panel=MakePanel(rootC,"DahabPanel276");
   Bootstrap.ArtBanner(panel.transform,"achievements-banner",
     new Vector2(.5f,.5f),new Vector2(0f,282f),new Vector2(744f,88f),
     .95f,.45f);
   var logo=new GameObject("DahabLogo276");
   logo.transform.SetParent(panel.transform,false);
   var lrt=logo.AddComponent<RectTransform>();
   lrt.anchorMin=lrt.anchorMax=new Vector2(.5f,.5f);
   lrt.anchoredPosition=new Vector2(332f,282f);
   lrt.sizeDelta=new Vector2(64f,64f);
   var limg=logo.AddComponent<Image>();
   limg.sprite=Bootstrap.Art("wasselha-logo"); limg.raycastTarget=false;
   titleText=Bootstrap.Txt(panel.transform,"دهب 🤿",34,
     new Vector2(.5f,.5f),new Vector2(-34f,282f),Bootstrap.BrandCream);
   titleText.name="DahabTitle276";
   titleText.font=Bootstrap.DisplayFont;
   titleText.rectTransform.sizeDelta=new Vector2(600f,52f);
   titleText.raycastTarget=false;
   statsText=Bootstrap.Txt(panel.transform,"",20,new Vector2(.5f,.5f),
     new Vector2(0f,168f),Bootstrap.BrandCream);
   statsText.name="DahabStats276";
   statsText.rectTransform.sizeDelta=new Vector2(736f,128f);
   statsText.lineSpacing=1.15f; statsText.raycastTarget=false;
   var diveBtn=MkBtn(panel.transform,$"غطسة بلو هول 🤿 {DiveFare} ج.م",
     new Vector2(188f,58f),new Vector2(356f,62f),SeaDeep,
     ()=>{ Close(); StartDive(); },"DahabDiveBtn276");
   diveBtnText=diveBtn.GetComponentInChildren<Text>();
   var snorkelBtn=MkBtn(panel.transform,$"سنوركل الشعاب 🐠 {SnorkelTicket} ج.م",
     new Vector2(-188f,58f),new Vector2(356f,62f),Turq,
     ()=>{ Close(); StartSnorkel(); },"DahabSnorkelBtn276");
   snorkelBtnText=snorkelBtn.GetComponentInChildren<Text>();
   MkBtn(panel.transform,$"عصير كافيه الممشى 🥤 {JuicePrice} ج.م",
     new Vector2(188f,-22f),new Vector2(356f,62f),Terra,
     ()=>BuyJuice(),"DahabJuiceBtn276");
   MkBtn(panel.transform,$"صوّر على الممشى 📸 +{PhotoPay} ج.م",
     new Vector2(-188f,-22f),new Vector2(356f,62f),Purple,
     ()=>{ Close(); TakePhoto(); },"DahabPhotoBtn276");
   MkBtn(panel.transform,"طلبات السياح 🤿 من الموبايل",
     new Vector2(188f,-102f),new Vector2(356f,62f),Sky,
     ()=>{ Close();
       Toast("طلبات سياح دهب في لوحة الطلبات 🤿 استلم من البلو هول والممشى ووصّل الكافيهات"); },
     "DahabJobsBtn276");
   MkBtn(panel.transform,"روح لدهب 🗺️",
     new Vector2(-188f,-102f),new Vector2(356f,62f),
     Bootstrap.BrandNavySoft,()=>{ Close();
       Toast("دهب آخر الطريق الساحلي شرق 🤿 بلو هول وشعاب وكافيهات ممشى"); },
     "DahabGoBtn276");
   MkBtn(panel.transform,"اقفل ✕",new Vector2(0f,-182f),
     new Vector2(356f,62f),new Color(.62f,.16f,.16f),Close,
     "DahabClose276");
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
   if(titleText)titleText.text=ArabicShaper.Shape("دهب 🤿");
   if(statsText)statsText.text=ArabicShaper.Shape(
     $"بلو هول وشعاب مرجانية وكافيهات على الممشى 🤿\n"
     +$"غطسات {d.dahabDive} • سنوركل {d.dahabSnorkel} • عصير كافيه {d.dahabCafe}\n"
     +$"صور ممشى {d.dahabPhotos} • طلبات سياح {d.dahabJobs} • كسبت {d.dahabEarned} ج.م\n"
     +(Diving?"تحت المية في البلو هول دلوقتي"
       :Snorkeling?"بتعوم فوق الشعاب دلوقتي"
       :"اختار: غطسة بلو هول، سنوركل، عصير كافيه أو تصوير على الممشى"));
   if(diveBtnText)diveBtnText.text=ArabicShaper.Shape(Diving
     ?$"الغطسة شغالة 🤿 {(int)(DiveProgress*100f)}٪"
     :$"غطسة بلو هول 🤿 {DiveFare} ج.م");
   if(snorkelBtnText)snorkelBtnText.text=ArabicShaper.Shape(Snorkeling
     ?$"بتعوم 🐠 {(int)(SnorkelProgress*100f)}٪"
     :$"سنوركل الشعاب 🐠 {SnorkelTicket} ج.م");
   foreach(var b in panel.GetComponentsInChildren<Button>(true)){
     var lbl=b.GetComponentInChildren<Text>(); if(!lbl)continue;
     if(b.name=="DahabJuiceBtn276")lbl.text=
       ArabicShaper.Shape($"عصير كافيه الممشى 🥤 {JuicePrice} ج.م");
     else if(b.name=="DahabPhotoBtn276")lbl.text=
       ArabicShaper.Shape($"صوّر على الممشى 📸 +{PhotoPay} ج.م");
     else if(b.name=="DahabJobsBtn276")lbl.text=
       ArabicShaper.Shape("طلبات السياح 🤿 من الموبايل");
     else if(b.name=="DahabGoBtn276")lbl.text=
       ArabicShaper.Shape("روح لدهب 🗺️");
     else if(b.name=="DahabClose276")lbl.text=
       ArabicShaper.Shape("اقفل ✕"); } }
  void Toast(string m){ if(UI.Toast.I)UI.Toast.I.Show(m); }
 }
}
