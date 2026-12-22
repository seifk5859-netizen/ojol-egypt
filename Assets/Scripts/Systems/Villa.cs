using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player;
using OjolEgypt.City; using OjolEgypt.UI;
namespace OjolEgypt.Systems {
 // p267 HUGE LEAP 73: BUYABLE VILLA in the new district. The whole
 // block at (273,195) is the compound: fence + sliding gate on the west
 // avenue, asphalt driveway to a 2-car garage, garden with pergola /
 // fountain / BBQ, a real pool (deck chairs, umbrellas, slide upgrade),
 // and a 2-floor house whose ground floor you walk into (living room,
 // kitchen, dining, bedroom you can sleep in). Buy it, move in from the
 // apartment (moving truck + workers carrying boxes), throw garden
 // parties with ready-model guests (two in the pool), upgrade garden /
 // pool / interior in 3 tracks, and ~1 in 8 job offers delivers to the
 // villa gate. Cars live in the garage / on the driveway asphalt --
 // never on the sidewalk (p249 rule). Root sleeps when far (LOD).
 [DefaultExecutionOrder(945)]
 public class Villa : MonoBehaviour {
  public static Villa I;
  public PlayerController player;
  public static readonly Vector3 Centre=new Vector3(273f,0f,195f);
  public static readonly Vector3 Gate=new Vector3(244f,0f,175f);
  public const int BuyPrice=60000;
  public const int MoveCost=1000;
  public const int PartyCost=300;
  public const int GuestCount=10;
  public static readonly string[] UpgradeNames=
    {"حديقة وبرجولات","حمّام سباحة","تشطيب داخلي"};
  public static int UpgradeCost(int lvl)=>lvl>=3?-1:4000+lvl*3500;
  public bool Owned=>SaveSystem.Data.villaOwned;
  public bool Moved=>SaveSystem.Data.villaMoved;
  public bool PanelOpen=>panel&&panel.activeSelf;
  public bool PartyOn=>partyLeft>0f;
  public bool Moving=>moveLeft>0f;
  public int Pieces{get;private set;}
  public int GuestsVisible{ get{ int n=0;
    foreach(var g in guests) if(g.go&&g.go.activeInHierarchy)n++;
    return n; } }
  public int UpgradeLevel(int i){ var d=SaveSystem.Data;
   int[] u={d.villaUpGarden,d.villaUpPool,d.villaUpInterior};
   return u[Mathf.Clamp(i,0,2)]; }
  public int PartyGift{ get{ var d=SaveSystem.Data;
   return 500+d.villaUpGarden*150+d.villaUpPool*150
     +d.villaUpInterior*100; } }

  class Guest{ public GameObject go; public Transform visual;
   public Vector3 home; public float ph; public bool inPool; }
  readonly List<Guest> guests=new List<Guest>();
  GameObject root,guestRoot,moveRoot,panel,buyBtnGo,moveBtnGo,partyBtnGo;
  GameObject gateDoor,garageCars,upGarden1,upGarden2,upGarden3;
  GameObject upPool1,upPool2,upPool3,upInt1,upInt2,upInt3;
  Renderer waterRend; Material waterMat;
  readonly List<Renderer> danceTiles=new List<Renderer>();
  readonly List<Transform> fountainJets=new List<Transform>();
  Text statsText,titleText;
  readonly Text[] upTexts=new Text[3];
  TextMesh signOut,signSub;
  float visT,partyLeft,moveLeft,panelT,gateOpen01;
  bool visible;
  static readonly Color Navy=new Color(.07f,.13f,.28f),
   Orange=new Color(.96f,.45f,.08f), Cream=new Color(.96f,.92f,.82f),
   White=new Color(.97f,.95f,.90f), Wall=new Color(.93f,.86f,.72f),
   Wall2=new Color(.88f,.76f,.58f), Roof=new Color(.62f,.30f,.20f),
   Teal=new Color(.05f,.42f,.44f), Glass=new Color(.45f,.72f,.82f),
   Lawn=new Color(.24f,.55f,.26f), LawnD=new Color(.18f,.44f,.21f),
   Hedge=new Color(.14f,.40f,.20f), Palm=new Color(.20f,.52f,.30f),
   Trunk=new Color(.45f,.33f,.22f), Stone=new Color(.78f,.72f,.62f),
   Asphalt=new Color(.23f,.24f,.27f), Wood=new Color(.45f,.32f,.20f),
   WoodD=new Color(.34f,.23f,.15f), Steel=new Color(.55f,.58f,.62f),
   Glow=new Color(1f,.82f,.45f), Red=new Color(.72f,.22f,.18f),
   PoolBlue=new Color(.10f,.62f,.78f), Tile=new Color(.85f,.80f,.70f),
   Sofa=new Color(.16f,.38f,.52f), Rug=new Color(.62f,.20f,.24f),
   Gold=new Color(.85f,.65f,.20f), Pink=new Color(.92f,.45f,.62f);
  readonly Dictionary<Color,Material> mats=new Dictionary<Color,Material>();
  Material Mat(Color c){ if(!mats.TryGetValue(c,out var m)){
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")
      ??Shader.Find("Standard"));
    m.color=c; if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",0.22f);
    mats[c]=m; } return m; }
  GameObject Prim(string n,PrimitiveType t,Vector3 p,Vector3 s,Color c,
      Transform parent){
   var go=GameObject.CreatePrimitive(t); go.name=n;
   go.transform.SetParent(parent,false);
   go.transform.localPosition=p; go.transform.localScale=s;
   go.GetComponent<Renderer>().sharedMaterial=Mat(c);
   var cc=go.GetComponent<Collider>(); if(cc)Destroy(cc);
   Pieces++; return go; }
  GameObject Box(string n,Vector3 p,Vector3 s,Color c,Transform parent)=>
   Prim(n,PrimitiveType.Cube,p,s,c,parent);
  GameObject Cyl(string n,Vector3 p,float d,float h,Color c,Transform parent)=>
   Prim(n,PrimitiveType.Cylinder,p,new Vector3(d,h*0.5f,d),c,parent);
  GameObject Sph(string n,Vector3 p,Vector3 s,Color c,Transform parent)=>
   Prim(n,PrimitiveType.Sphere,p,s,c,parent);
  GameObject Hit(Vector3 p,Vector3 s,Transform parent){
   var go=new GameObject("VillaHit");
   go.transform.SetParent(parent,false);
   go.transform.localPosition=p;
   var bc=go.AddComponent<BoxCollider>(); bc.size=s; return go; }
  TextMesh Sign(Transform parent,string text,Vector3 p,float rotY,
      float h,float w){
   CityGenerator.SignText(parent,text,p,rotY,h,w);
   for(int i=parent.childCount-1;i>=0;i--){
     var c=parent.GetChild(i);
     if(c.name=="SignText") return c.GetComponent<TextMesh>(); }
   return null; }
  void Point(Vector3 at,string prompt,System.Action use,
      bool needsFoot=true){
   var go=new GameObject("VillaInteract");
   go.transform.SetParent(transform,false); go.transform.position=at;
   var ip=go.AddComponent<InteractPoint>();
   ip.prompt=prompt; ip.onUse=use; ip.player=player;
   ip.needsOnFoot=needsFoot; }
  void Awake(){ I=this; }
  void Start(){ var rngState=Random.state;
   SaveSystem.EnsureLoaded();
   BuildCompound(); BuildGuests(); BuildMoving(); BuildPanel();
   Point(Gate+new Vector3(-3f,0f,0f),
     Owned?"إدارة فيلتك 🏡":"اشتري فيلا الحي الجديد 🏡",Open,false);
   Point(Centre+new Vector3(-14f,0f,14f),"اعوم في البسين 🏊",Swim);
   Point(Centre+new Vector3(20f,0f,-2f),"نام في الفيلا 🛏️",SleepAtVilla);
   Point(Centre+new Vector3(-14f,0f,-6f),"حفلة في الجنينة 🎉",
     ()=>StartParty());
   RefreshWorld();
   if(root)root.SetActive(false);
   if(guestRoot)guestRoot.SetActive(false);
   if(moveRoot)moveRoot.SetActive(false);
   Random.state=rngState; }

  // ---- compound: fence/gate/driveway/garage/garden/pool/house ----
  void BuildCompound(){
   root=new GameObject("VillaRoot");
   root.transform.SetParent(transform,false);
   root.transform.position=Centre;
   var t=root.transform;
   // plot ground: lawn base + stone paths + perimeter pavement
   Box("VillaGround",new Vector3(0,-0.06f,0),new Vector3(64,0.12f,64),
     LawnD,t);
   Box("VillaLawn",new Vector3(-13,0.02f,-4),new Vector3(30,0.06f,34),
     Lawn,t);
   Box("VillaPath",new Vector3(-2,0.05f,8),new Vector3(4,0.06f,40),
     Stone,t);
   Box("VillaPath2",new Vector3(-14,0.05f,-6),new Vector3(26,0.06f,3.4f),
     Stone,t);
   // driveway: asphalt from the west avenue (across the pavement
   // crossing) to the garage -- cars park here / in the garage only
   Box("VillaDriveway",new Vector3(-9,0.04f,-20),new Vector3(74,0.08f,8),
     Asphalt,t);
   for(int i=0;i<8;i++) Box("VillaDriveDash",
     new Vector3(-38+i*8f,0.1f,-20),new Vector3(3.4f,0.03f,0.28f),White,t);
   // fence with pillars + hedge, gate gap on west at z=-20
   FenceRun(t,new Vector3(-29,0,-29),new Vector3(-29,0,-24.5f));
   FenceRun(t,new Vector3(-29,0,-15.5f),new Vector3(-29,0,29));
   FenceRun(t,new Vector3(-29,0,29),new Vector3(29,0,29));
   FenceRun(t,new Vector3(29,0,29),new Vector3(29,0,-29));
   FenceRun(t,new Vector3(29,0,-29),new Vector3(-29,0,-29));
   // gate pillars + sign board + sliding door (animated, not combined)
   foreach(float gz in new[]{-24.8f,-15.2f}){
     Box("VillaGatePillar",new Vector3(-29,1.7f,gz),
       new Vector3(1.1f,3.4f,1.1f),Wall2,t);
     Sph("VillaGateLamp",new Vector3(-29,3.65f,gz),
       Vector3.one*0.55f,Glow,t);
     Hit(new Vector3(-29,1.7f,gz),new Vector3(1.1f,3.4f,1.1f),t); }
   Box("VillaSignBoard",new Vector3(-29.4f,4.6f,-20),
     new Vector3(0.35f,1.7f,11f),Navy,t);
   Box("VillaSignTrim",new Vector3(-29.4f,5.55f,-20),
     new Vector3(0.45f,0.2f,11.3f),Orange,t);
   signOut=Sign(t,"فيلا الحي الجديد للبيع",
     new Vector3(-29.65f,4.85f,-20),90f,0.8f,10f);
   signSub=Sign(t,"جنينة • بسين • جراج",
     new Vector3(-29.65f,4.15f,-20),90f,0.42f,8f);
   gateDoor=new GameObject("VillaGateDoor");
   gateDoor.transform.SetParent(t,false);
   gateDoor.transform.localPosition=new Vector3(-29f,0f,-20f);
   for(int i=0;i<9;i++) Box("VillaGateBar",
     new Vector3(0,1.35f,-4f+i*1f),new Vector3(0.12f,2.7f,0.12f),
     Steel,gateDoor.transform);
   Box("VillaGateRail",new Vector3(0,2.55f,0),new Vector3(0.14f,0.18f,8.6f),
     Navy,gateDoor.transform);
   Box("VillaGateRail2",new Vector3(0,0.35f,0),new Vector3(0.14f,0.18f,8.6f),
     Navy,gateDoor.transform);
   Hit(Vector3.zero,new Vector3(0.4f,2.8f,8.6f),gateDoor.transform)
     .transform.localPosition=new Vector3(0,1.4f,0);
   BuildGarage(t); BuildGarden(t); BuildPool(t); BuildHouse(t);
   StaticCombiner.Combine(t,"VillaMerged",
     tr=>tr.name=="SignText"||tr.name=="VillaWater"
       ||tr.name=="VillaDanceTile"||tr.name=="VillaGateDoor"
       ||tr.IsChildOf(gateDoor.transform)
       ||tr.name.StartsWith("VillaUp")
       ||tr.name.StartsWith("VillaJet")); }
  void FenceRun(Transform t,Vector3 a,Vector3 b){
   Vector3 mid=(a+b)*0.5f; float len=Vector3.Distance(a,b);
   bool alongZ=Mathf.Abs(b.z-a.z)>Mathf.Abs(b.x-a.x);
   Vector3 size=alongZ?new Vector3(0.35f,1.5f,len)
                      :new Vector3(len,1.5f,0.35f);
   Box("VillaFence",mid+Vector3.up*0.75f,size,Wall,t);
   Box("VillaFenceCap",mid+Vector3.up*1.58f,
     alongZ?new Vector3(0.55f,0.16f,len):new Vector3(len,0.16f,0.55f),
     Roof,t);
   int n=Mathf.Max(1,Mathf.RoundToInt(len/7.25f));
   for(int i=0;i<=n;i++){
     Vector3 p=Vector3.Lerp(a,b,(float)i/n);
     Box("VillaFencePillar",p+Vector3.up*1.0f,
       new Vector3(0.7f,2.0f,0.7f),Wall2,t);
     Sph("VillaFenceBall",p+Vector3.up*2.2f,Vector3.one*0.42f,Stone,t); }
   // hedge inside the fence
   Vector3 inward=new Vector3(-Mathf.Sign(mid.x),0,-Mathf.Sign(mid.z));
   if(alongZ)inward.z=0; else inward.x=0;
   Box("VillaHedge",mid+inward*0.85f+Vector3.up*0.55f,
     alongZ?new Vector3(0.9f,1.1f,len-1f):new Vector3(len-1f,1.1f,0.9f),
     Hedge,t);
   Hit(mid+Vector3.up*1f,
     alongZ?new Vector3(0.6f,2f,len):new Vector3(len,2f,0.6f),t); }
  void PalmTree(Transform t,Vector3 p,float s=1f){
   var trunk=Cyl("VillaPalmTrunk",p+Vector3.up*2.2f*s,0.42f*s,4.4f*s,
     Trunk,t);
   trunk.transform.localRotation=Quaternion.Euler(4f,0,3f);
   for(int i=0;i<7;i++){
     float a=i*Mathf.PI*2f/7f;
     var frond=Box("VillaPalmFrond",
       p+new Vector3(Mathf.Cos(a)*1.7f*s,4.7f*s,Mathf.Sin(a)*1.7f*s),
       new Vector3(3.4f*s,0.09f,0.65f*s),Palm,t);
     frond.transform.localRotation=Quaternion.Euler(
       Mathf.Sin(a)*18f,-a*Mathf.Rad2Deg,Mathf.Cos(a)*18f); }
   Sph("VillaPalmDates",p+Vector3.up*4.25f*s,
     new Vector3(0.7f,0.9f,0.7f)*s,Orange,t); }
  void BuildGarage(Transform t){
   // open-front 2-car garage at the east end of the driveway
   Box("VillaGarageFloor",new Vector3(20,0.07f,-21),
     new Vector3(15,0.1f,12),Stone,t);
   Box("VillaGarageBack",new Vector3(27.2f,2.1f,-21),
     new Vector3(0.4f,4.2f,12),Wall,t);
   foreach(float gz in new[]{-26.8f,-15.2f})
     Box("VillaGarageSide",new Vector3(20,2.1f,gz),
       new Vector3(15,4.2f,0.4f),Wall,t);
   Box("VillaGarageRoof",new Vector3(20,4.45f,-21),
     new Vector3(16,0.35f,13),Roof,t);
   Box("VillaGarageBeam",new Vector3(12.8f,3.9f,-21),
     new Vector3(0.5f,0.8f,12),Wall2,t);
   foreach(float gz in new[]{-26.5f,-21f,-15.5f})
     Box("VillaGaragePost",new Vector3(12.8f,1.8f,gz),
       new Vector3(0.45f,3.6f,0.45f),Wall2,t);
   Sign(t,"الجراج",new Vector3(12.45f,4.0f,-21),90f,0.55f,4f);
   // workbench + shelves + tyres inside
   Box("VillaBench",new Vector3(26.2f,0.95f,-18),new Vector3(1.2f,0.15f,5f),
     Wood,t);
   for(int i=0;i<4;i++) Box("VillaShelfBox",
     new Vector3(26.4f,1.6f+i*0.75f,-24.5f),new Vector3(0.9f,0.6f,2.2f),
     i%2==0?Orange:Teal,t);
   for(int i=0;i<3;i++){
     var tyre=Cyl("VillaTyre",new Vector3(25.8f,0.35f+i*0.62f,-15.9f),
       0.95f,0.55f,new Color(.12f,.12f,.13f),t); }
   Hit(new Vector3(27.2f,2f,-21),new Vector3(0.6f,4f,12),t);
   foreach(float gz in new[]{-26.8f,-15.2f})
     Hit(new Vector3(20,2f,gz),new Vector3(15,4f,0.6f),t);
   // the villa cars (ready models) appear once you own it
   garageCars=new GameObject("VillaGarageCars");
   garageCars.transform.SetParent(t,false);
   LoadVehicle("CarSUV",new Vector3(20.5f,0.12f,-23.8f),90f,
     garageCars.transform);
   LoadVehicle("CarSedan",new Vector3(20.5f,0.12f,-18.2f),90f,
     garageCars.transform);
   garageCars.SetActive(false); }
  GameObject LoadVehicle(string model,Vector3 p,float rotY,Transform parent){
   var prefab=Resources.Load<GameObject>("Models/"+model);
   if(!prefab){ Debug.LogWarning("Villa model missing: "+model);
     return null; }
   var go=Object.Instantiate(prefab,parent); go.name="Villa_"+model;
   go.transform.localPosition=p;
   go.transform.localRotation=Quaternion.Euler(-90f,rotY,0f);
   go.transform.localScale=Vector3.one*100f;
   foreach(var c in go.GetComponentsInChildren<Collider>())
     DestroyImmediate(c);
   foreach(var rd in go.GetComponentsInChildren<Renderer>(true))
     rd.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   Pieces++; return go; }
  void BuildGarden(Transform t){
   PalmTree(t,new Vector3(-25,0,26)); PalmTree(t,new Vector3(-25,0,-12),0.9f);
   PalmTree(t,new Vector3(0,0,26),1.1f); PalmTree(t,new Vector3(-6,0,-14));
   PalmTree(t,new Vector3(26,0,26),0.95f);
   foreach(var p in new[]{new Vector3(-20,0,0),new Vector3(-8,0,2),
       new Vector3(-22,0,-13),new Vector3(1,0,-12)}){
     Cyl("VillaTreeTrunk",p+Vector3.up*1.1f,0.35f,2.2f,Trunk,t);
     Sph("VillaTreeTop",p+Vector3.up*3.1f,new Vector3(2.6f,2.2f,2.6f),
       Hedge,t);
     Sph("VillaTreeTop2",p+new Vector3(0.9f,3.9f,0.4f),
       new Vector3(1.7f,1.5f,1.7f),Palm,t); }
   // fountain centre of the garden (jets animated, excluded from merge)
   Cyl("VillaFountainBasin",new Vector3(-14,0.45f,-6),4.6f,0.9f,Stone,t);
   Cyl("VillaFountainWater",new Vector3(-14,0.82f,-6),4.1f,0.15f,
     PoolBlue,t);
   Cyl("VillaFountainStem",new Vector3(-14,1.3f,-6),0.5f,1.7f,Stone,t);
   Cyl("VillaFountainTop",new Vector3(-14,2.2f,-6),1.9f,0.25f,Stone,t);
   for(int i=0;i<6;i++){
     float a=i*Mathf.PI/3f;
     var jet=Cyl("VillaJet"+i,
       new Vector3(-14+Mathf.Cos(a)*1.1f,1.75f,-6+Mathf.Sin(a)*1.1f),
       0.14f,1.1f,new Color(.65f,.88f,.95f),t);
     jet.transform.localRotation=Quaternion.Euler(
       Mathf.Sin(a)*32f,0,-Mathf.Cos(a)*32f);
     fountainJets.Add(jet.transform); }
   Hit(new Vector3(-14,0.6f,-6),new Vector3(4.6f,1.2f,4.6f),t);
   // pergola + party table + BBQ + dance floor
   foreach(float px in new[]{-24f,-16f}) foreach(float pz in new[]{-14f,-8f})
     Box("VillaPergolaPost",new Vector3(px,1.5f,pz),
       new Vector3(0.3f,3f,0.3f),WoodD,t);
   for(int i=0;i<6;i++) Box("VillaPergolaBeam",
     new Vector3(-20,3.15f,-14.4f+i*1.35f),new Vector3(9.4f,0.16f,0.5f),
     Wood,t);
   Box("VillaPartyTable",new Vector3(-20,0.8f,-11),
     new Vector3(4.6f,0.14f,1.6f),White,t);
   foreach(float px in new[]{-21.8f,-18.2f})
     Box("VillaTableLeg",new Vector3(px,0.4f,-11),
       new Vector3(0.18f,0.8f,1.3f),Steel,t);
   for(int i=0;i<6;i++) Cyl("VillaPlate",
     new Vector3(-21.9f+i*0.78f,0.92f,-11),0.42f,0.06f,
     i%2==0?Orange:Teal,t);
   Box("VillaBBQ",new Vector3(-15.2f,0.75f,-13.5f),
     new Vector3(1.5f,1.1f,0.9f),new Color(.2f,.2f,.22f),t);
   Box("VillaBBQCoals",new Vector3(-15.2f,1.36f,-13.5f),
     new Vector3(1.3f,0.1f,0.7f),new Color(.95f,.42f,.10f),t);
   for(int ix=0;ix<4;ix++) for(int iz=0;iz<3;iz++){
     var tile=Box("VillaDanceTile",
       new Vector3(-11.5f+ix*1.9f,0.09f,-1.5f+iz*1.9f),
       new Vector3(1.8f,0.05f,1.8f),Navy,t);
     var m=new Material(Shader.Find("Universal Render Pipeline/Lit")
       ??Shader.Find("Standard"));
     m.color=Navy; tile.GetComponent<Renderer>().sharedMaterial=m;
     danceTiles.Add(tile.GetComponent<Renderer>()); }
   // DJ corner: table + speakers
   Box("VillaDjTable",new Vector3(-4.5f,0.85f,-3),
     new Vector3(2.4f,0.16f,1f),Navy,t);
   foreach(float pz in new[]{-4.6f,-1.4f}){
     Box("VillaSpeaker",new Vector3(-4.5f,1.0f,pz),
       new Vector3(0.9f,1.8f,0.9f),new Color(.14f,.14f,.16f),t);
     var cone=Cyl("VillaSpeakerCone",new Vector3(-5.0f,1.25f,pz),
       0.62f,0.12f,Orange,t);
     cone.transform.localRotation=Quaternion.Euler(0,0,90f); }
   // string party lights over the garden (glow bulbs)
   for(int row=0;row<3;row++){
     Vector3 a=new Vector3(-26,3.6f,-13+row*7f);
     Vector3 b=new Vector3(-3,3.6f,-13+row*7f);
     for(int i=0;i<=10;i++){
       Vector3 p=Vector3.Lerp(a,b,i/10f);
       p.y-=Mathf.Sin(i/10f*Mathf.PI)*0.55f;
       Sph("VillaPartyBulb",p,Vector3.one*0.24f,
         new[]{Glow,Pink,Teal,Orange}[ (i+row)%4 ],t); } }
   // garden upgrades (toggled by level)
   upGarden1=UpGroup(t,"VillaUpGarden1");
   for(int i=0;i<14;i++){
     float fx=-26+i*1.9f;
     Sph("VillaUpFlower",new Vector3(fx,0.42f,2.8f),
       Vector3.one*0.5f,new[]{Pink,Red,Gold,White}[i%4],
       upGarden1.transform);
     Cyl("VillaUpStem",new Vector3(fx,0.2f,2.8f),0.09f,0.4f,Hedge,
       upGarden1.transform); }
   upGarden2=UpGroup(t,"VillaUpGarden2");
   PalmTree(upGarden2.transform,new Vector3(-26,0,14),1.15f);
   PalmTree(upGarden2.transform,new Vector3(2,0,-15),1.05f);
   Box("VillaUpGazeboRoof",new Vector3(-20,3.75f,-11),
     new Vector3(9.8f,0.22f,7.4f),Roof,upGarden2.transform);
   upGarden3=UpGroup(t,"VillaUpGarden3");
   for(int i=0;i<8;i++){
     float a=i*Mathf.PI/4f;
     Cyl("VillaUpLampPost",
       new Vector3(-14+Mathf.Cos(a)*16f,1.1f,-2+Mathf.Sin(a)*16f),
       0.14f,2.2f,Navy,upGarden3.transform);
     Sph("VillaUpLamp",
       new Vector3(-14+Mathf.Cos(a)*16f,2.35f,-2+Mathf.Sin(a)*16f),
       Vector3.one*0.42f,Glow,upGarden3.transform); } }
  GameObject UpGroup(Transform t,string name){
   var go=new GameObject(name);
   go.transform.SetParent(t,false); go.SetActive(false); return go; }
  void BuildPool(Transform t){
   // deck + basin + animated water + lane lines + ladder
   Box("VillaPoolDeck",new Vector3(-14,0.10f,15),
     new Vector3(26,0.16f,22),Tile,t);
   Box("VillaPoolBasin",new Vector3(-14,0.32f,15),
     new Vector3(20,0.5f,14),new Color(.75f,.88f,.92f),t);
   var water=Box("VillaWater",new Vector3(-14,0.52f,15),
     new Vector3(19.2f,0.14f,13.2f),PoolBlue,t);
   waterMat=new Material(Shader.Find("Universal Render Pipeline/Lit")
     ??Shader.Find("Standard"));
   waterMat.color=new Color(.10f,.62f,.78f,0.88f);
   if(waterMat.HasProperty("_Smoothness"))
     waterMat.SetFloat("_Smoothness",0.85f);
   waterRend=water.GetComponent<Renderer>();
   waterRend.sharedMaterial=waterMat;
   for(int i=0;i<4;i++) Box("VillaPoolLane",
     new Vector3(-14,0.60f,10.2f+i*3.2f),new Vector3(18f,0.03f,0.32f),
     Navy,t);
   foreach(float px in new[]{-23.2f,-4.8f})
     Box("VillaPoolRim",new Vector3(px,0.62f,15),
       new Vector3(0.7f,0.28f,14.6f),White,t);
   foreach(float pz in new[]{7.7f,22.3f})
     Box("VillaPoolRim",new Vector3(-14,0.62f,pz),
       new Vector3(20.6f,0.28f,0.7f),White,t);
   Hit(new Vector3(-14,0.35f,7.7f),new Vector3(20.6f,0.7f,0.7f),t);
   Hit(new Vector3(-14,0.35f,22.3f),new Vector3(20.6f,0.7f,0.7f),t);
   // deck chairs + umbrellas
   for(int i=0;i<4;i++){
     float cx=-21+i*4.6f;
     Box("VillaDeckChair",new Vector3(cx,0.42f,24.6f),
       new Vector3(1.1f,0.16f,2.6f),i%2==0?Orange:Teal,t);
     var back=Box("VillaDeckBack",new Vector3(cx,0.85f,25.9f),
       new Vector3(1.1f,1.15f,0.14f),i%2==0?Orange:Teal,t);
     back.transform.localRotation=Quaternion.Euler(-32f,0,0);
     Cyl("VillaUmbrellaPole",new Vector3(cx+1.1f,1.5f,25.2f),
       0.1f,3f,Steel,t);
     var umb=Cyl("VillaUmbrella",new Vector3(cx+1.1f,3.05f,25.2f),
       3.4f,0.5f,i%2==0?White:Pink,t); }
   Sign(t,"حمّام سباحة",new Vector3(-14,2.6f,6.15f),0f,0.55f,6f);
   Box("VillaPoolSignBoard",new Vector3(-14,2.6f,6.45f),
     new Vector3(6.4f,1.1f,0.25f),Teal,t);
   // pool upgrades
   upPool1=UpGroup(t,"VillaUpPool1");
   var slide=Box("VillaUpSlide",new Vector3(-24.5f,1.7f,15),
     new Vector3(4.6f,0.22f,1.3f),Red,upPool1.transform);
   slide.transform.localRotation=Quaternion.Euler(0,0,-26f);
   Box("VillaUpSlideTop",new Vector3(-26.4f,2.9f,15),
     new Vector3(1.4f,0.25f,1.6f),Gold,upPool1.transform);
   foreach(float pz in new[]{14.3f,15.7f})
     Cyl("VillaUpSlideLeg",new Vector3(-26.4f,1.45f,pz),0.14f,2.9f,
       Steel,upPool1.transform);
   upPool2=UpGroup(t,"VillaUpPool2");
   Box("VillaUpWaterfallWall",new Vector3(-3.6f,2.2f,15),
     new Vector3(0.7f,4.4f,7f),Stone,upPool2.transform);
   Box("VillaUpWaterfall",new Vector3(-4.15f,2.0f,15),
     new Vector3(0.25f,3.6f,5.6f),new Color(.55f,.85f,.95f),
     upPool2.transform);
   upPool3=UpGroup(t,"VillaUpPool3");
   for(int i=0;i<10;i++) Sph("VillaUpPoolLight",
     new Vector3(-22.5f+i*1.9f,0.72f,8.6f),Vector3.one*0.3f,Glow,
     upPool3.transform);
   Box("VillaUpJacuzzi",new Vector3(-24.5f,0.55f,23.5f),
     new Vector3(4.2f,0.9f,4.2f),White,upPool3.transform);
   Cyl("VillaUpJacuzziWater",new Vector3(-24.5f,1.02f,23.5f),
     3.4f,0.18f,PoolBlue,upPool3.transform); }
  void BuildHouse(Transform t){
   // 2-floor house, ground floor walk-in open plan (door on west wall)
   Box("VillaHouseFloor",new Vector3(15.5f,0.09f,8),
     new Vector3(23.6f,0.18f,32.6f),new Color(.74f,.57f,.40f),t);
   // east + north + south walls (ground), west wall with door + glass
   WallRun(t,new Vector3(27,0,-8),new Vector3(27,0,24),3.4f,Wall);
   WallRun(t,new Vector3(4,0,24),new Vector3(27,0,24),3.4f,Wall);
   WallRun(t,new Vector3(4,0,-8),new Vector3(27,0,-8),3.4f,Wall);
   WallRun(t,new Vector3(4,0,-8),new Vector3(4,0,5.6f),3.4f,Wall);
   WallRun(t,new Vector3(4,0,9.4f),new Vector3(4,0,24),3.4f,Wall);
   Box("VillaDoorLintel",new Vector3(4,3.05f,7.5f),
     new Vector3(0.4f,0.7f,3.8f),Wall2,t);
   Box("VillaDoorStep",new Vector3(3.2f,0.14f,7.5f),
     new Vector3(2.2f,0.22f,4.4f),Stone,t);
   foreach(float gz in new[]{-3f,1.5f,14f,19f,22.5f}){
     Box("VillaGlass",new Vector3(3.95f,1.8f,gz),
       new Vector3(0.14f,2.5f,2.6f),Glass,t);
     Box("VillaGlassFrame",new Vector3(3.9f,3.12f,gz),
       new Vector3(0.2f,0.16f,2.8f),Navy,t); }
   for(int i=0;i<5;i++){
     Box("VillaWinN",new Vector3(7.5f+i*4.4f,1.9f,24.05f),
       new Vector3(2.4f,1.9f,0.14f),Glass,t);
     Box("VillaWinS",new Vector3(7.5f+i*4.4f,1.9f,-8.05f),
       new Vector3(2.4f,1.9f,0.14f),Glass,t); }
   // slab + upper floor + balcony + roof
   Box("VillaSlab",new Vector3(15.5f,3.55f,8),
     new Vector3(24.2f,0.3f,33.2f),Wall2,t);
   WallRun(t,new Vector3(6,3.7f,-6),new Vector3(27,3.7f,-6),3f,Wall);
   WallRun(t,new Vector3(27,3.7f,-6),new Vector3(27,3.7f,24),3f,Wall);
   WallRun(t,new Vector3(6,3.7f,24),new Vector3(27,3.7f,24),3f,Wall);
   WallRun(t,new Vector3(6,3.7f,-6),new Vector3(6,3.7f,24),3f,Wall);
   for(int i=0;i<5;i++){
     Box("VillaUpWin",new Vector3(5.95f,5.3f,-2+i*5.6f),
       new Vector3(0.14f,1.8f,2.4f),Glass,t);
     Box("VillaUpWinN",new Vector3(9f+i*4.2f,5.3f,24.05f),
       new Vector3(2.2f,1.8f,0.14f),Glass,t); }
   Box("VillaBalcony",new Vector3(4.6f,3.62f,8),
     new Vector3(3.4f,0.22f,20f),Stone,t);
   for(int i=0;i<11;i++) Box("VillaBalconyRail",
     new Vector3(3.05f,4.25f,-1+i*1.85f),new Vector3(0.1f,1.05f,0.1f),
     Steel,t);
   Box("VillaBalconyTop",new Vector3(3.05f,4.82f,8),
     new Vector3(0.14f,0.12f,19f),WoodD,t);
   var roofL=Box("VillaRoofL",new Vector3(11.5f,7.6f,9),
     new Vector3(13.5f,0.3f,34f),Roof,t);
   roofL.transform.localRotation=Quaternion.Euler(0,0,17f);
   var roofR=Box("VillaRoofR",new Vector3(21.5f,7.6f,9),
     new Vector3(13.5f,0.3f,34f),Roof,t);
   roofR.transform.localRotation=Quaternion.Euler(0,0,-17f);
   Box("VillaRidge",new Vector3(16.5f,9.35f,9),
     new Vector3(0.7f,0.4f,34f),WoodD,t);
   Cyl("VillaChimney",new Vector3(23,8.6f,20),0.9f,2.2f,Wall2,t);
   Box("VillaCeiling",new Vector3(15.5f,3.38f,8),
     new Vector3(23f,0.1f,32f),Cream,t);
   foreach(var lp in new[]{new Vector3(10,3.3f,7.5f),
       new Vector3(10,3.3f,16.5f),new Vector3(21,3.3f,20f),
       new Vector3(21,3.3f,-2f)})
     Cyl("VillaCeilingLight",lp,1.15f,0.12f,Glow,t);
   Box("VillaTrimBand",new Vector3(3.85f,3.42f,8),
     new Vector3(0.3f,0.28f,32.4f),Orange,t);
   Box("VillaTrimBandUp",new Vector3(5.85f,6.55f,9),
     new Vector3(0.3f,0.28f,30.4f),Orange,t);
   // ---- furnished interior ----
   Box("VillaRug",new Vector3(10,0.22f,7.5f),new Vector3(7.5f,0.06f,6f),
     Rug,t);
   // living: L sofa + TV + coffee table
   Box("VillaSofaBase",new Vector3(8.5f,0.62f,4.6f),
     new Vector3(4.6f,0.75f,1.5f),Sofa,t);
   Box("VillaSofaBack",new Vector3(8.5f,1.25f,3.95f),
     new Vector3(4.6f,1.1f,0.4f),Sofa,t);
   Box("VillaSofaSide",new Vector3(6.6f,0.62f,7.2f),
     new Vector3(1.5f,0.75f,4.2f),Sofa,t);
   foreach(float px in new[]{7.3f,8.5f,9.7f})
     Box("VillaCushion",new Vector3(px,1.08f,4.35f),
       new Vector3(1.0f,0.55f,0.3f),px==8.5f?Orange:Cream,t);
   Box("VillaCoffeeTable",new Vector3(9.6f,0.48f,7.4f),
     new Vector3(2.6f,0.14f,1.4f),Wood,t);
   Box("VillaTvStand",new Vector3(13.2f,0.55f,7.5f),
     new Vector3(0.7f,0.9f,4.6f),WoodD,t);
   Box("VillaTv",new Vector3(13.15f,1.95f,7.5f),
     new Vector3(0.16f,1.9f,3.6f),new Color(.08f,.10f,.16f),t);
   Box("VillaTvScreen",new Vector3(13.05f,1.95f,7.5f),
     new Vector3(0.06f,1.7f,3.35f),new Color(.25f,.65f,.80f),t);
   // dining: table + 6 chairs
   Box("VillaDiningTable",new Vector3(10,0.82f,16.5f),
     new Vector3(4.2f,0.16f,2.0f),Wood,t);
   foreach(float px in new[]{8.4f,11.6f})
     Box("VillaDiningLeg",new Vector3(px,0.4f,16.5f),
       new Vector3(0.22f,0.8f,1.7f),WoodD,t);
   for(int i=0;i<3;i++) foreach(float pz in new[]{15.1f,17.9f}){
     Box("VillaChair",new Vector3(8.7f+i*1.3f,0.55f,pz),
       new Vector3(0.85f,0.12f,0.85f),Teal,t);
     Box("VillaChairBack",new Vector3(8.7f+i*1.3f,1.05f,
       pz+(pz<16.5f?-0.42f:0.42f)),new Vector3(0.85f,1.0f,0.12f),Teal,t); }
   Cyl("VillaVase",new Vector3(10,1.15f,16.5f),0.4f,0.55f,Pink,t);
   Sph("VillaVaseFlowers",new Vector3(10,1.65f,16.5f),
     Vector3.one*0.62f,Red,t);
   // kitchen north-east: counters, fridge, stove, island
   Box("VillaKitchenCounter",new Vector3(21,0.62f,22.6f),
     new Vector3(11f,1.05f,1.5f),Cream,t);
   Box("VillaKitchenTop",new Vector3(21,1.2f,22.6f),
     new Vector3(11.2f,0.12f,1.7f),WoodD,t);
   for(int i=0;i<5;i++) Box("VillaCabinet",
     new Vector3(17+i*2.1f,2.75f,23.3f),new Vector3(1.9f,1.1f,0.8f),
     Teal,t);
   Box("VillaFridge",new Vector3(25.6f,1.25f,20.6f),
     new Vector3(1.7f,2.5f,1.6f),Steel,t);
   Box("VillaStove",new Vector3(18.5f,1.28f,22.6f),
     new Vector3(1.7f,0.08f,1.2f),new Color(.15f,.15f,.17f),t);
   for(int i=0;i<4;i++) Cyl("VillaBurner",
     new Vector3(18.1f+(i%2)*0.8f,1.36f,22.3f+(i/2)*0.6f),0.42f,0.05f,
     Red,t);
   Box("VillaIsland",new Vector3(20.5f,0.62f,18.6f),
     new Vector3(4.6f,1.05f,1.6f),Wall2,t);
   for(int i=0;i<3;i++) Cyl("VillaStool",
     new Vector3(19.2f+i*1.3f,0.55f,17.3f),0.62f,0.14f,Orange,t);
   // bedroom south-east: bed you sleep in + wardrobe + lamp
   Box("VillaBedBase",new Vector3(21,0.5f,-2f),
     new Vector3(3.4f,0.65f,5.2f),WoodD,t);
   Box("VillaBedMattress",new Vector3(21,0.95f,-2f),
     new Vector3(3.1f,0.35f,4.9f),White,t);
   Box("VillaBedBlanket",new Vector3(21,1.08f,-3.1f),
     new Vector3(3.2f,0.18f,2.9f),Teal,t);
   foreach(float px in new[]{20.2f,21.8f})
     Box("VillaPillow",new Vector3(px,1.18f,0.1f),
       new Vector3(1.25f,0.28f,0.95f),Cream,t);
   Box("VillaHeadboard",new Vector3(21,1.5f,0.85f),
     new Vector3(3.5f,2.2f,0.3f),Wood,t);
   Box("VillaWardrobe",new Vector3(25.9f,1.6f,-5.5f),
     new Vector3(1.6f,3.2f,4.6f),Wood,t);
   Cyl("VillaBedLamp",new Vector3(18.6f,1.15f,0.2f),0.55f,0.7f,Glow,t);
   Box("VillaNightstand",new Vector3(18.6f,0.45f,0.2f),
     new Vector3(1.0f,0.9f,1.0f),WoodD,t);
   // stairs visual along east wall + paintings + plants
   for(int i=0;i<9;i++) Box("VillaStair",
     new Vector3(25.6f,0.35f+i*0.38f,4.5f+i*0.85f),
     new Vector3(2.2f,0.22f,0.95f),Stone,t);
   foreach(var pp in new[]{new Vector3(26.75f,2.1f,12f),
       new Vector3(26.75f,2.1f,17f),new Vector3(15f,2.1f,-7.75f)}){
     bool east=pp.x>26f;
     Box("VillaPainting",pp,east?new Vector3(0.12f,1.6f,2.3f)
       :new Vector3(2.3f,1.6f,0.12f),Gold,t);
     Box("VillaPaintingArt",pp+(east?new Vector3(-0.08f,0,0)
       :new Vector3(0,0,0.08f)),
       east?new Vector3(0.06f,1.35f,2.0f):new Vector3(2.0f,1.35f,0.06f),
       Teal,t); }
   foreach(var pp in new[]{new Vector3(5.2f,0,-6.8f),
       new Vector3(5.2f,0,22.8f),new Vector3(14.6f,0,11f)}){
     Cyl("VillaPot",pp+Vector3.up*0.4f,0.85f,0.8f,Roof,t);
     Sph("VillaPlant",pp+Vector3.up*1.35f,new Vector3(1.15f,1.3f,1.15f),
       Palm,t); }
   // interior upgrades
   upInt1=UpGroup(t,"VillaUpInterior1");
   Cyl("VillaUpChandelierStem",new Vector3(10,3.1f,12),0.1f,0.9f,Gold,
     upInt1.transform);
   for(int i=0;i<8;i++){
     float a=i*Mathf.PI/4f;
     Sph("VillaUpChandelierBulb",
       new Vector3(10+Mathf.Cos(a)*1.15f,2.65f,12+Mathf.Sin(a)*1.15f),
       Vector3.one*0.34f,Glow,upInt1.transform); }
   Box("VillaUpRug2",new Vector3(10,0.24f,16.5f),
     new Vector3(6.5f,0.05f,4.6f),Navy,upInt1.transform);
   upInt2=UpGroup(t,"VillaUpInterior2");
   Box("VillaUpPiano",new Vector3(8,0.85f,21.5f),
     new Vector3(3.4f,0.5f,2.2f),new Color(.10f,.10f,.12f),
     upInt2.transform);
   Box("VillaUpPianoKeys",new Vector3(8,0.95f,20.3f),
     new Vector3(2.8f,0.1f,0.5f),White,upInt2.transform);
   foreach(float px in new[]{6.6f,9.4f})
     Box("VillaUpPianoLeg",new Vector3(px,0.35f,21.5f),
       new Vector3(0.22f,0.7f,1.8f),new Color(.10f,.10f,.12f),
       upInt2.transform);
   upInt3=UpGroup(t,"VillaUpInterior3");
   Box("VillaUpAquarium",new Vector3(14.8f,1.35f,2f),
     new Vector3(0.9f,1.7f,4.4f),Glass,upInt3.transform);
   Box("VillaUpAquariumWater",new Vector3(14.8f,1.3f,2f),
     new Vector3(0.7f,1.45f,4.1f),PoolBlue,upInt3.transform);
   for(int i=0;i<5;i++) Sph("VillaUpFish",
     new Vector3(14.8f,1.1f+(i%3)*0.35f,0.6f+i*0.7f),
     new Vector3(0.3f,0.22f,0.5f),Orange,upInt3.transform); }
  void WallRun(Transform t,Vector3 a,Vector3 b,float h,Color c){
   Vector3 mid=(a+b)*0.5f; float len=Vector3.Distance(
     new Vector3(a.x,0,a.z),new Vector3(b.x,0,b.z));
   bool alongZ=Mathf.Abs(b.z-a.z)>Mathf.Abs(b.x-a.x);
   Box("VillaWall",mid+Vector3.up*(h*0.5f),
     alongZ?new Vector3(0.4f,h,len):new Vector3(len,h,0.4f),c,t);
   Hit(mid+Vector3.up*(h*0.5f),
     alongZ?new Vector3(0.6f,h,len):new Vector3(len,h,0.6f),t); }
  // ---- party guests (ready models) + moving crew ----
  void BuildGuests(){
   guestRoot=new GameObject("VillaGuests");
   guestRoot.transform.SetParent(transform,false);
   guestRoot.transform.position=Centre;
   string[] models={"PedCasual","PedWoman","PedHijab","PedGalabeya",
     "PedBusiness","PedHoodie","PedAbaya","PedCasual","PedWoman","PedHijab"};
   Vector3[] spots={
     new Vector3(-9.5f,0.12f,-0.5f),new Vector3(-7.5f,0.12f,1.5f),
     new Vector3(-18f,0.12f,-9f),new Vector3(-21.5f,0.12f,-12.5f),
     new Vector3(-12f,0.12f,-8.5f),new Vector3(-5.5f,0.12f,-5f),
     new Vector3(-16f,0.12f,3.5f),new Vector3(-19f,0.12f,24.8f),
     new Vector3(-12f,-0.15f,13f),new Vector3(-17f,-0.15f,18f)};
   for(int i=0;i<GuestCount;i++){
     var go=new GameObject("VillaGuest_"+i);
     go.transform.SetParent(guestRoot.transform,false);
     go.transform.localPosition=spots[i];
     go.transform.localRotation=Quaternion.Euler(0,i*47f%360f,0);
     var visual=new GameObject("Visual");
     visual.transform.SetParent(go.transform,false);
     visual.transform.localPosition=new Vector3(0f,0.74f/0.81f,0f);
     bool female=i==1||i==2||i==6||i==8||i==9;
     OjolEgypt.AI.PedestrianVariants.TryModelPed(visual,models[i],0.81f,
       female,female?1.68f:1.78f);
     if(i>=8){ // two guests in the pool with swim rings
       var ring=Cyl("VillaSwimRing",new Vector3(0,0.55f,0),1.15f,0.28f,
         i==8?Pink:Orange,go.transform); }
     guests.Add(new Guest{go=go,visual=visual.transform,
       home=spots[i],ph=i*1.37f,inPool=i>=8});
     go.SetActive(false); } }
  Transform workerA,workerB,truckHolder;
  void BuildMoving(){
   moveRoot=new GameObject("VillaMoving");
   moveRoot.transform.SetParent(transform,false);
   moveRoot.transform.position=Centre;
   truckHolder=new GameObject("VillaMovingTruck").transform;
   truckHolder.SetParent(moveRoot.transform,false);
   truckHolder.localPosition=new Vector3(-18f,0.1f,-20f);
   LoadVehicle("TruckBox",Vector3.zero,90f,truckHolder);
   for(int i=0;i<5;i++) Box("VillaMoveBox",
     new Vector3(-22.5f+(i%3)*1.5f,0.55f+(i/3)*1.1f,-16.2f),
     new Vector3(1.3f,1.05f,1.3f),new Color(.72f,.58f,.40f),
     moveRoot.transform);
   workerA=MakeWorker("VillaMoverA",0f);
   workerB=MakeWorker("VillaMoverB",0.5f); }
  Transform MakeWorker(string name,float ph){
   var go=new GameObject(name);
   go.transform.SetParent(moveRoot.transform,false);
   var visual=new GameObject("Visual");
   visual.transform.SetParent(go.transform,false);
   visual.transform.localPosition=new Vector3(0f,0.74f/0.81f,0f);
   OjolEgypt.AI.PedestrianVariants.TryModelPed(visual,"PedWorker",0.81f,
     false,1.78f);
   Box("VillaCarryBox",new Vector3(0,1.05f,0.55f),
     new Vector3(0.85f,0.7f,0.7f),new Color(.72f,.58f,.40f),go.transform);
   go.SetActive(false);
   return go.transform; }
  // ---- economy / actions ----
  public bool BuyVilla(){
   var d=SaveSystem.Data; if(d.villaOwned)return false;
   if(!EconomySystem.Spend(BuyPrice)){
     Toast($"الفيلا بـ{BuyPrice} ج.م، كمّل طلبات وارجع 💪");
     Decline(); return false; }
   d.villaOwned=true; EconomySystem.AddXp(150); SaveSystem.Save();
   RefreshWorld(); RefreshPanel();
   Toast("مبروك الفيلا 🏡👑 بقت فيلتك، افتح البوابة وادخل وانقل عفشك");
   if(AudioManager.I)AudioManager.I.Cash(); return true; }
  public bool StartMove(){
   var d=SaveSystem.Data;
   if(!d.villaOwned||d.villaMoved||Moving)return false;
   if(!EconomySystem.Spend(MoveCost)){
     Toast($"النقل محتاج {MoveCost} ج.م للعمال 💪"); Decline();
     return false; }
   moveLeft=25f; SaveSystem.Save(); RefreshPanel();
   Toast("عربية النقل جت 🚚 العمال بينقلوا العفش من الشقة للفيلا");
   if(AudioManager.I)AudioManager.I.Cash(); return true; }
  public void DebugFinishMove(){ if(Moving){ moveLeft=0.01f; StepMove(0.02f); } }
  void FinishMove(){
   var d=SaveSystem.Data; d.villaMoved=true;
   d.houseTier=Mathf.Max(d.houseTier,3);
   d.stamina=100f; EconomySystem.AddXp(60); SaveSystem.Save();
   RefreshWorld(); RefreshPanel();
   Toast("نقلت للفيلا خلاص 🏡 سيبت الشقة وبقيت ساكن في الحي الجديد");
   if(AudioManager.I)AudioManager.I.Cash(); }
  public bool StartParty(){
   var d=SaveSystem.Data;
   if(!d.villaOwned||PartyOn)return false;
   if(!EconomySystem.Spend(PartyCost)){
     Toast($"الحفلة محتاجة {PartyCost} ج.م أكل ومزيكا 🎉"); Decline();
     return false; }
   partyLeft=90f; d.villaParties++; d.villaGuests+=GuestCount;
   SaveSystem.Save(); RefreshWorld(); RefreshPanel();
   Toast("الحفلة بدأت 🎉 ضيوفك وصلوا الجنينة والبسين");
   if(AudioManager.I)AudioManager.I.Cash(); return true; }
  public void DebugFinishParty(){
   if(PartyOn){ partyLeft=0.01f; StepParty(0.02f); } }
  void FinishParty(){
   var d=SaveSystem.Data; int gift=PartyGift;
   EconomySystem.Earn(gift,"villa party");
   d.stamina=100f; EconomySystem.AddXp(40); SaveSystem.Save();
   RefreshWorld(); RefreshPanel();
   Toast($"الحفلة خلصت 🎉 ضيوفك سابولك هدية +{gift} ج.م");
   if(AudioManager.I)AudioManager.I.Cash(); }
  public bool BuyUpgrade(int i){
   var d=SaveSystem.Data; if(!d.villaOwned)return false;
   int lvl=UpgradeLevel(i),cost=UpgradeCost(lvl);
   if(cost<0){ Toast($"{UpgradeNames[i]} في أعلى مستوى 👑"); return false; }
   if(!EconomySystem.Spend(cost)){
     Toast($"ترقية {UpgradeNames[i]} بـ{cost} ج.م، كمّل شوية 💪");
     Decline(); return false; }
   if(i==0)d.villaUpGarden++; else if(i==1)d.villaUpPool++;
   else d.villaUpInterior++;
   SaveSystem.Save(); RefreshWorld(); RefreshPanel();
   Toast($"طوّرت {UpgradeNames[i]} لمستوى {lvl+1} 🏡 -{cost} ج.م");
   if(AudioManager.I)AudioManager.I.Cash(); return true; }
  public void SleepAtVilla(){
   var d=SaveSystem.Data; if(!d.villaOwned){ Open(); return; }
   d.stamina=100f; d.dayTime=7f; d.day++; d.sleeps++; d.villaSleeps++;
   SaveSystem.Save();
   Toast("نمت في فيلتك وصحيت فايق ☀️🏡");
   if(AudioManager.I)AudioManager.I.Click(); }
  public void Swim(){
   var d=SaveSystem.Data; if(!d.villaOwned){ Open(); return; }
   d.stamina=Mathf.Min(100f,d.stamina+45f); SaveSystem.Save();
   Toast("عومت في حمّام السباحة وانتعشت 🏊 طاقتك زادت");
   if(AudioManager.I)AudioManager.I.Click(); }
  public void RefreshWorld(){
   var d=SaveSystem.Data;
   if(signOut)signOut.text=ArabicShaper.ShapeWorld(
     d.villaOwned?"فيلا الكابتن 🏡":"فيلا الحي الجديد للبيع");
   if(signSub)signSub.text=ArabicShaper.ShapeWorld(d.villaMoved
     ?"ساكن فيها خلاص":d.villaOwned?"اشتريتها، انقل عفشك"
     :"جنينة • بسين • جراج");
   if(garageCars)garageCars.SetActive(d.villaOwned);
   if(upGarden1)upGarden1.SetActive(d.villaUpGarden>=1);
   if(upGarden2)upGarden2.SetActive(d.villaUpGarden>=2);
   if(upGarden3)upGarden3.SetActive(d.villaUpGarden>=3);
   if(upPool1)upPool1.SetActive(d.villaUpPool>=1);
   if(upPool2)upPool2.SetActive(d.villaUpPool>=2);
   if(upPool3)upPool3.SetActive(d.villaUpPool>=3);
   if(upInt1)upInt1.SetActive(d.villaUpInterior>=1);
   if(upInt2)upInt2.SetActive(d.villaUpInterior>=2);
   if(upInt3)upInt3.SetActive(d.villaUpInterior>=3);
   // guests: full party, or 3 family in the garden once you live here
   for(int i=0;i<guests.Count;i++)
     if(guests[i].go)guests[i].go.SetActive(
       PartyOn||(d.villaMoved&&i<3)); }
  void Toast(string m){ if(UI.Toast.I)UI.Toast.I.Show(m); }
  void Decline(){ if(AudioManager.I)AudioManager.I.Decline(); }
  // ---- live loop ----
  void Update(){
   float dt=Time.deltaTime;
   visT-=dt;
   if(visT<=0f){ visT=0.4f;
     Vector3 pp=player?player.transform.position:Vector3.zero;
     Vector3 cp=Camera.main?Camera.main.transform.position:pp;
     visible=Vector3.Distance(pp,Centre)<270f
       ||Vector3.Distance(cp,Centre)<270f;
     if(root&&root.activeSelf!=visible)root.SetActive(visible);
     if(guestRoot&&guestRoot.activeSelf!=visible)
       guestRoot.SetActive(visible);
     if(moveRoot&&moveRoot.activeSelf!=(visible&&Moving))
       moveRoot.SetActive(visible&&Moving); }
   if(panel&&panel.activeSelf){
     panelT-=dt;
     if(panelT<=0f){ panelT=0.6f; RefreshPanel(); }
     Vector2 s=HUD.CanvasSize(panel.transform);
     float sc=Mathf.Min(1f,Mathf.Min((s.x-16f)/780f,(s.y-16f)/680f));
     panel.transform.localScale=Vector3.one*Mathf.Max(0.4f,sc); }
   if(!visible&&!PartyOn&&!Moving)return;
   // sliding gate opens for the owner standing at it
   if(gateDoor&&player){
     float dGate=Vector3.Distance(player.transform.position,Gate);
     float want=Owned&&dGate<16f?1f:0f;
     gateOpen01=Mathf.MoveTowards(gateOpen01,want,dt*0.7f);
     gateDoor.transform.localPosition=
       new Vector3(-29f,0f,-20f+gateOpen01*7.6f); }
   // pool water shimmer + fountain jets pulse
   if(waterMat){
     float w=0.5f+0.5f*Mathf.Sin(Time.time*1.7f);
     waterMat.color=Color.Lerp(new Color(.08f,.55f,.72f,.88f),
       new Color(.16f,.72f,.88f,.88f),w); }
   for(int i=0;i<fountainJets.Count;i++)
     if(fountainJets[i])fountainJets[i].localScale=
       new Vector3(0.14f,0.5f+0.14f*Mathf.Sin(Time.time*3f+i),0.14f);
   // dance floor lights while the party is on
   if(PartyOn) for(int i=0;i<danceTiles.Count;i++)
     danceTiles[i].sharedMaterial.color=
       Color.HSVToRGB(Mathf.Repeat(Time.time*0.25f+i*0.09f,1f),0.75f,0.9f);
   // guests bob / sway (pool guests float)
   foreach(var g in guests){
     if(!g.go||!g.go.activeInHierarchy)continue;
     float amp=PartyOn?0.16f:0.05f;
     g.go.transform.localPosition=g.home+Vector3.up*
       Mathf.Abs(Mathf.Sin(Time.time*2.6f+g.ph))*amp;
     g.go.transform.localRotation=Quaternion.Euler(0,
       g.ph*57f+Mathf.Sin(Time.time*1.3f+g.ph)*(PartyOn?38f:12f),0); }
   if(PartyOn)StepParty(dt);
   if(Moving)StepMove(dt); }
  void StepParty(float dt){
   partyLeft-=dt;
   if(partyLeft<=0f){ partyLeft=0f; FinishParty(); } }
  void StepMove(float dt){
   moveLeft-=dt;
   // workers carry boxes driveway -> house door and back
   float cycle=Mathf.Repeat(Time.time*0.07f,1f);
   PlaceWorker(workerA,cycle); PlaceWorker(workerB,
     Mathf.Repeat(cycle+0.5f,1f));
   if(moveLeft<=0f){ moveLeft=0f; FinishMove(); } }
  void PlaceWorker(Transform w,float cyc){
   if(!w)return; w.gameObject.SetActive(true);
   Vector3 a=new Vector3(-20f,0.1f,-17f);   // at the truck (driveway)
   Vector3 b=new Vector3(1.5f,0.1f,7.5f);   // house door
   float t=cyc<0.5f?cyc*2f:(1f-cyc)*2f;
   Vector3 p=Vector3.Lerp(a,b,t);
   p.y+=Mathf.Abs(Mathf.Sin(Time.time*7f+cyc*20f))*0.06f;
   w.localPosition=p;
   Vector3 dir=cyc<0.5f?(b-a):(a-b); dir.y=0;
   if(dir.sqrMagnitude>0.01f)w.localRotation=
     Quaternion.LookRotation(dir.normalized,Vector3.up); }
  // ---- management panel ----
  void BuildPanel(){
   Canvas rootCanvas=null;
   foreach(var cv in FindObjectsByType<Canvas>(
       FindObjectsInactive.Include,FindObjectsSortMode.None))
     if(cv.name=="Canvas"){ rootCanvas=cv; break; }
   if(!rootCanvas)return;
   panel=new GameObject("VillaPanel267");
   panel.transform.SetParent(rootCanvas.transform,false);
   var rt=panel.AddComponent<RectTransform>();
   rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
   rt.sizeDelta=new Vector2(780,680);
   var img=panel.AddComponent<Image>();
   img.sprite=Bootstrap.RoundedSprite; img.type=Image.Type.Sliced;
   img.color=new Color(.04f,.07f,.15f,.97f);
   Bootstrap.PanelOutline(panel); Bootstrap.AccentStrip(panel.transform,7f);
   Bootstrap.PanelCanvas(panel,55);
   if(!panel.GetComponent<ModalIsolation238>())
     panel.AddComponent<ModalIsolation238>();
   Bootstrap.ArtBanner(panel.transform,"home-edit-banner",
     new Vector2(.5f,1f),new Vector2(0,-58),new Vector2(744,88),.95f,.42f);
   var logo=new GameObject("VillaLogo267");
   logo.transform.SetParent(panel.transform,false);
   var lrt=logo.AddComponent<RectTransform>();
   lrt.anchorMin=lrt.anchorMax=new Vector2(.5f,1f);
   lrt.anchoredPosition=new Vector2(322f,-58f);
   lrt.sizeDelta=new Vector2(64f,64f);
   var limg=logo.AddComponent<Image>();
   limg.sprite=Bootstrap.Art("wasselha-logo"); limg.raycastTarget=false;
   titleText=Bootstrap.Txt(panel.transform,"فيلتي 🏡",34,
     new Vector2(.5f,1f),new Vector2(-30f,-58f),Bootstrap.BrandCream);
   titleText.name="VillaTitle267";
   titleText.font=Bootstrap.DisplayFont;
   titleText.rectTransform.sizeDelta=new Vector2(600,52);
   statsText=Bootstrap.Txt(panel.transform,"",20,
     new Vector2(.5f,1f),new Vector2(0,-150),Bootstrap.BrandCream);
   statsText.name="VillaStats267";
   statsText.rectTransform.sizeDelta=new Vector2(744,110);
   statsText.lineSpacing=1.12f;
   for(int i=0;i<3;i++){ int idx=i;
     float x=(i-1)*252f;
     var b=MkBtn(panel.transform,UpgradeNames[i],
       new Vector2(.5f,1f),new Vector2(x,-270f),
       new Vector2(240,58),Bootstrap.BrandNavySoft,
       ()=>BuyUpgrade(idx));
     b.name="VillaUpgradeBtn"+i;
     upTexts[i]=b.GetComponentInChildren<Text>(); }
   buyBtnGo=MkBtn(panel.transform,$"اشتري الفيلا بـ{BuyPrice} ج.م 🏡",
     new Vector2(.5f,0f),new Vector2(0,205),new Vector2(480,60),Orange,
     ()=>BuyVilla()).gameObject;
   moveBtnGo=MkBtn(panel.transform,$"انقل من الشقة 🚚 {MoveCost} ج.م",
     new Vector2(.5f,0f),new Vector2(195f,205),new Vector2(350,60),Orange,
     ()=>StartMove()).gameObject;
   partyBtnGo=MkBtn(panel.transform,$"اعمل حفلة في الجنينة 🎉 {PartyCost} ج.م",
     new Vector2(.5f,0f),new Vector2(-195f,205),new Vector2(350,60),
     new Color(.55f,.25f,.75f),()=>StartParty()).gameObject;
   var sleep=MkBtn(panel.transform,"نام في الفيلا 🛏️",
     new Vector2(.5f,0f),new Vector2(195f,132),new Vector2(350,54),Teal,
     SleepAtVilla);
   sleep.name="VillaSleepBtn267";
   var swim=MkBtn(panel.transform,"اعوم في البسين 🏊",
     new Vector2(.5f,0f),new Vector2(-195f,132),new Vector2(350,54),
     new Color(.10f,.55f,.75f),Swim);
   swim.name="VillaSwimBtn267";
   var close=MkBtn(panel.transform,"اقفل ✕",
     new Vector2(.5f,0f),new Vector2(0,58),new Vector2(220,48),
     new Color(.62f,.16f,.16f,1f),Close);
   close.name="VillaClose267";
   panel.SetActive(false); }
  Button MkBtn(Transform parent,string label,Vector2 anchor,Vector2 pos,
      Vector2 size,Color col,System.Action act){
   var b=Bootstrap.Btn(parent,label,anchor,pos,size,col);
   var lbl=b.GetComponentInChildren<Text>();
   if(lbl){ Bootstrap.SetLabelSize(lbl,20);
     lbl.rectTransform.sizeDelta=new Vector2(size.x-12f,size.y); }
   b.onClick.AddListener(()=>act()); return b; }
  static void SetBtnLabel(GameObject go,string label){
   if(!go)return; var lbl=go.GetComponentInChildren<Text>();
   if(lbl)lbl.text=ArabicShaper.Shape(label); }
  public void Open(){ if(!panel)BuildPanel(); if(!panel)return;
   Bootstrap.PanelCanvas(panel,55);
   panel.SetActive(true); panel.transform.SetAsLastSibling();
   Vector2 s=HUD.CanvasSize(panel.transform);
   float sc=Mathf.Min(1f,Mathf.Min((s.x-16f)/780f,(s.y-16f)/680f));
   panel.transform.localScale=Vector3.one*Mathf.Max(0.4f,sc);
   panelT=0f; RefreshPanel(); }
  public void Close(){ if(panel)panel.SetActive(false); }
  public void RefreshPanel(){
   if(!panel)return; var d=SaveSystem.Data;
   if(titleText)titleText.text=ArabicShaper.Shape(
     d.villaOwned?"فيلا الكابتن 🏡":"فيلا الحي الجديد للبيع 🏡");
   if(statsText)statsText.text=ArabicShaper.Shape(d.villaOwned
     ?$"معاك {d.money} ج.م • {(d.villaMoved?"ساكن فيها خلاص":"اشتريتها، انقل عفشك")}\n"
      +$"حفلات عملتها {d.villaParties} • ضيوف الحفلات {d.villaGuests} • توصيلات للفيلا {d.villaDeliveries}\n"
      +$"نمت في الفيلا {d.villaSleeps} مرة • هدية الحفلة الجاية حوالي {PartyGift} ج.م"
     :$"معاك {d.money} ج.م • الفيلا بـ{BuyPrice} ج.م\n"
      +"فيلا في الحي الجديد: جنينة وحمّام سباحة وجراج وداخلية مفروشة. اشتريها وانقل من الشقة واعمل حفلاتك فيها");
   for(int i=0;i<3;i++) if(upTexts[i]){
     int lvl=UpgradeLevel(i),cost=UpgradeCost(lvl);
     upTexts[i].text=ArabicShaper.Shape(cost<0
       ?$"{UpgradeNames[i]} ★{lvl} أعلى مستوى"
       :$"{UpgradeNames[i]} ★{lvl} • {cost} ج.م"); }
   SetBtnLabel(buyBtnGo,$"اشتري الفيلا بـ{BuyPrice} ج.م 🏡");
   SetBtnLabel(moveBtnGo,Moving?"العمال بينقلوا العفش 🚚"
     :$"انقل من الشقة 🚚 {MoveCost} ج.م");
   SetBtnLabel(partyBtnGo,PartyOn?"الحفلة شغالة 🎉"
     :$"اعمل حفلة في الجنينة 🎉 {PartyCost} ج.م");
   foreach(var b in panel.GetComponentsInChildren<Button>(true)){
     if(b.name=="VillaSleepBtn267")SetBtnLabel(b.gameObject,"نام في الفيلا 🛏️");
     if(b.name=="VillaSwimBtn267")SetBtnLabel(b.gameObject,"اعوم في البسين 🏊");
     if(b.name=="VillaClose267")SetBtnLabel(b.gameObject,"اقفل ✕"); }
   if(buyBtnGo)buyBtnGo.SetActive(!d.villaOwned);
   if(moveBtnGo)moveBtnGo.SetActive(d.villaOwned&&!d.villaMoved);
   if(partyBtnGo)partyBtnGo.SetActive(d.villaOwned&&d.villaMoved); }
  // phone villa tab body (PhoneUI opens the panel; this is the text)
  public string PhoneVillaText(){
   var d=SaveSystem.Data;
   if(!d.villaOwned)
     return $"🏡 فيلا الحي الجديد للبيع بـ{BuyPrice} ج.م\n"
       +"جنينة وحمّام سباحة وجراج";
   return $"🏡 فيلا الكابتن\n"
     +$"حفلات {d.villaParties} • توصيلات للفيلا {d.villaDeliveries}"; }
 }
}
