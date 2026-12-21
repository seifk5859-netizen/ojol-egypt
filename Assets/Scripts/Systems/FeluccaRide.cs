using System.Collections.Generic; using UnityEngine;
using UnityEngine.InputSystem;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player; using OjolEgypt.City;
namespace OjolEgypt.Systems {
 // Phase 252 HUGE LEAP 58: the Nile felucca is RIDEABLE.
 // مرسى الفلوكة on the corniche (x=60): ticket kiosk (15 EGP round
 // trip), pier over the railing, gangplank, board «السلام», sail a
 // curved wind route with bob/roll/heel, breathing lateen sail, wake
 // foam and gust speed to جزيرة الكافيه — a garden island cafe with
 // palms, tables, string lights and a delivery point wired into jobs.
 // Return sailing is included in the ticket. The bike is parked for
 // you in the marked bay ON THE ASPHALT of the corniche road (never
 // the promenade/sidewalk). Camera auto-cycles side/bow/orbit/stern
 // while sailing; C cycles manually.
 [DefaultExecutionOrder(900)]
 public class FeluccaRide : MonoBehaviour {
  public static FeluccaRide I;
  public PlayerController player;
  public const int Fare=15, TeaPrice=10;
  public static readonly Vector3 DockTicket=new Vector3(54.5f,0.4f,329f);
  public static readonly Vector3 DockBoard=new Vector3(60f,1.1f,347f);
  public static readonly Vector3 IslandCafe=new Vector3(44f,1.2f,405f);
  public static readonly Vector3 IslandBoard=new Vector3(44f,1.1f,383f);
  public static readonly Vector3 BikeBay=new Vector3(68f,0.6f,317.2f); // asphalt, corniche road
  static readonly Vector3 MoorDock=new Vector3(60f,0.05f,355f);
  static readonly Vector3 MoorIsland=new Vector3(44f,0.05f,376.5f);
  public bool HasTicket{get;private set;}
  public int RidesDone{get;private set;}
  public int Pieces{get;private set;}
  public string State{get;private set;}="atDock"; // atDock/boarding/sailing/arriving/atIsland
  public bool Sailing=>State=="sailing"||State=="boarding"||State=="arriving";
  public int CamView{get;private set;}
  bool toIsland=true; float phaseT, camT, wakeT, timeAcc, visT;
  GameObject dockRoot, islandRoot;
  Vector3 boardFrom, exitTo; Transform boat, sail, flag, captain;
  readonly List<(Transform t,float life)> wake=new List<(Transform,float)>();
  readonly Dictionary<Color,Material> mats=new Dictionary<Color,Material>();
  Material Mat(Color c){ if(!mats.TryGetValue(c,out var m)){
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    m.color=c; if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",0.18f);
    if(c.a<0.99f){ m.SetFloat("_Surface",1f); m.SetFloat("_Blend",0f);
      m.SetFloat("_ZWrite",0f); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
      m.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent; }
    mats[c]=m; } return m; }
  static readonly Color Wood=new Color(.45f,.32f,.20f), WoodD=new Color(.30f,.20f,.13f),
   Teal=new Color(.05f,.42f,.44f), Cream=new Color(.96f,.92f,.82f),
   Navy=new Color(.07f,.13f,.28f), Orange=new Color(.96f,.45f,.08f),
   Stone=new Color(.72f,.68f,.60f), StoneD=new Color(.52f,.49f,.44f),
   Sand=new Color(.70f,.56f,.37f), Grass=new Color(.17f,.37f,.17f),
   GrassD=new Color(.22f,.42f,.20f), PalmG=new Color(.25f,.50f,.24f),
   Glow=new Color(1f,.82f,.45f), White=new Color(.97f,.95f,.90f),
   Red=new Color(.75f,.22f,.16f), Skin=new Color(.62f,.44f,.30f);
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
   var go=Prim(n,PrimitiveType.Cylinder,(a+b)*0.5f,new Vector3(d,Vector3.Distance(a,b)*0.5f,d),c,parent);
   go.transform.localRotation=Quaternion.FromToRotation(Vector3.up,(b-a).normalized); return go; }
  void Sign(Transform parent,string text,Vector3 p,float rotY,float h,float w)=>
   CityGenerator.SignText(parent,text,p,rotY,h,w);
  void Point(Vector3 at,string prompt,System.Action use){
   var go=new GameObject("FeluccaInteract"); go.transform.SetParent(transform,false);
   go.transform.position=at;
   var ip=go.AddComponent<InteractPoint>(); ip.prompt=prompt; ip.onUse=use; ip.player=player; }
  void Awake(){ I=this; }
  void Start(){ BuildDock(); BuildIsland(); BuildBoat();
   Point(DockTicket,$"اشتري تذكرة فلوكة رايح جاي ({Fare} ج.م) ⛵",()=>BuyTicket());
   Point(DockBoard,"اركب الفلوكة لجزيرة الكافيه ⛵",()=>Board(true));
   Point(IslandBoard,"ارجع بالفلوكة للكورنيش ⛵",()=>Board(false));
   Point(IslandCafe+new Vector3(0f,0f,-2.5f),
     $"اشرب شاي في كافيه الجزيرة ({TeaPrice} ج.م) 🍵",()=>BuyTea());
   PlaceBoat(MoorDock,0f,0f); }
  // ---------- dock ----------
  void BuildDock(){
   dockRoot=new GameObject("FeluccaDock"); var root=dockRoot; root.transform.SetParent(transform,false);
   var t=root.transform;
   // pier deck over the railing (promenade z<=336, water from z338)
   Box("PierDeck",new Vector3(60f,0.95f,343f),new Vector3(4.6f,0.35f,17f),Wood,t,true);
   for(int i=0;i<7;i++) Box("PierPlank",new Vector3(60f,1.15f,336.5f+i*2.2f),
     new Vector3(4.7f,0.06f,0.5f),i%2==0?WoodD:Wood,t);
   foreach(float px in new[]{57.9f,62.1f}) for(int i=0;i<4;i++)
     Cyl("PierPost",new Vector3(px,0.2f,337f+i*4.6f),0.42f,2.2f,WoodD,t,true);
   foreach(float px in new[]{57.85f,62.15f}){
     Beam("PierRail",new Vector3(px,2.05f,335f),new Vector3(px,2.05f,351f),0.09f,Teal,t);
     for(int i=0;i<5;i++) Cyl("PierRailPost",new Vector3(px,1.6f,335.5f+i*3.8f),0.09f,1f,Teal,t); }
   // steps up from promenade over the railing curb
   for(int i=0;i<3;i++) Box("PierStep",new Vector3(60f,0.35f+i*0.3f,332.6f+i*0.9f),
     new Vector3(4.2f,0.3f,1f),Stone,t,true);
   // gangplank down to the boat
   var plank=Box("Gangplank",new Vector3(60f,0.85f,352.6f),new Vector3(1.5f,0.12f,3.4f),WoodD,t,true);
   plank.transform.localRotation=Quaternion.Euler(14f,0f,0f);
   // entrance arch + sign (readable from the promenade, south side)
   foreach(float px in new[]{57.4f,62.6f}) Cyl("ArchPost",new Vector3(px,2.6f,333.5f),0.34f,5.2f,Teal,t,true);
   Box("ArchBoard",new Vector3(60f,5.35f,333.5f),new Vector3(7.6f,1.5f,0.35f),Navy,t);
   Box("ArchTrim",new Vector3(60f,6.2f,333.5f),new Vector3(7.9f,0.22f,0.45f),Orange,t);
   Sign(t,"مرسى الفلوكة",new Vector3(60f,5.35f,333.28f),0f,1.0f,6.8f);
   Sign(t,"مرسى الفلوكة",new Vector3(60f,5.35f,333.72f),180f,1.0f,6.8f);
   Sph("ArchLamp",new Vector3(57.4f,5.35f,333.5f),Vector3.one*0.5f,Glow,t);
   Sph("ArchLamp",new Vector3(62.6f,5.35f,333.5f),Vector3.one*0.5f,Glow,t);
   // ticket kiosk on the promenade
   Box("Kiosk",new Vector3(53.5f,1.5f,329f),new Vector3(3.4f,3f,2.6f),Cream,t,true);
   Box("KioskRoof",new Vector3(53.5f,3.25f,329f),new Vector3(4f,0.3f,3.2f),Teal,t);
   Box("KioskWindow",new Vector3(53.5f,1.9f,327.65f),new Vector3(2.2f,1.2f,0.12f),Navy,t);
   Box("KioskCounter",new Vector3(53.5f,1.15f,327.4f),new Vector3(2.6f,0.14f,0.6f),Wood,t);
   Box("KioskBand",new Vector3(53.5f,2.85f,327.66f),new Vector3(3.45f,0.62f,0.1f),Orange,t);
   Sign(t,"تذاكر الفلوكة",new Vector3(53.5f,2.85f,327.58f),0f,0.42f,3.2f);
   Sign(t,$"رايح جاي {Fare} جنيه",new Vector3(53.5f,0.75f,327.66f),0f,0.34f,3f);
   // string lights arch -> kiosk + pier lanterns (sunset beauty)
   for(int i=0;i<=10;i++){ float u=i/10f;
     Vector3 p=Vector3.Lerp(new Vector3(57.4f,5.1f,333.5f),new Vector3(53.5f,3.6f,329f),u);
     p.y-=Mathf.Sin(u*Mathf.PI)*0.7f;
     Sph("StringLight",p,Vector3.one*0.22f,i%2==0?Glow:Orange,t); }
   foreach(float pz in new[]{338f,344f,350f}) foreach(float px in new[]{57.85f,62.15f}){
     Cyl("PierLampPost",new Vector3(px,2.2f,pz),0.09f,1.6f,Navy,t);
     Sph("PierLamp",new Vector3(px,3.15f,pz),Vector3.one*0.42f,Glow,t); }
   // mooring bollards + rope coils + crates + life ring
   foreach(float px in new[]{58.2f,61.8f}){
     Cyl("Bollard",new Vector3(px,1.35f,350.5f),0.36f,0.6f,Navy,t);
     Cyl("RopeCoil",new Vector3(px,1.2f,348.6f),0.85f,0.18f,Sand,t); }
   Box("DockCrate",new Vector3(56.8f,0.65f,331f),Vector3.one*0.95f,Wood,t,true);
   Box("DockCrate",new Vector3(56.8f,1.55f,331.2f),Vector3.one*0.8f,WoodD,t);
   var ring=Cyl("LifeRing",new Vector3(62.6f,3.4f,333.1f),1.05f,0.22f,Orange,t);
   ring.transform.localRotation=Quaternion.Euler(90f,0f,0f);
   Cyl("LifeRingHole",new Vector3(62.6f,3.4f,333.05f),0.55f,0.24f,White,t)
     .transform.localRotation=Quaternion.Euler(90f,0f,0f);
   // bike parking bay ON THE ASPHALT of the corniche road (z 315.6..318.8)
   for(int i=0;i<4;i++) Box("BikeBayLine",new Vector3(64.6f+i*2.3f,0.06f,317.2f),
     new Vector3(0.18f,0.03f,3.1f),White,t);
   Box("BikeBayLine",new Vector3(68f,0.06f,318.7f),new Vector3(7.2f,0.03f,0.18f),White,t);
   Box("BikeBayLine",new Vector3(68f,0.06f,315.7f),new Vector3(7.2f,0.03f,0.18f),White,t);
   Cyl("BaySignPost",new Vector3(71.8f,1.4f,318.6f),0.12f,2.8f,Navy,t,true);
   Box("BaySign",new Vector3(71.8f,3f,318.6f),new Vector3(2.6f,0.95f,0.14f),Teal,t);
   Sign(t,"ركنة الموتوسيكلات",new Vector3(71.8f,3f,318.5f),0f,0.4f,2.4f);
   Sign(t,"ركنة الموتوسيكلات",new Vector3(71.8f,3f,318.7f),180f,0.4f,2.4f);
  }
  // ---------- island cafe ----------
  void Palm(Transform t,Vector3 p,float h,float lean){
   var trunk=Cyl("IslandPalmTrunk",p+new Vector3(lean*h*0.4f,h*0.5f,0f),0.42f,h,WoodD,t,true);
   trunk.transform.localRotation=Quaternion.Euler(0f,0f,-lean*22f);
   Vector3 crown=p+new Vector3(lean*h*0.8f,h,0f);
   Sph("IslandPalmCrown",crown,Vector3.one*0.8f,PalmG,t);
   for(int i=0;i<8;i++){ float a=i/8f*Mathf.PI*2f;
     var fr=Box("IslandFrond",crown+new Vector3(Mathf.Cos(a)*1.9f,0.35f,Mathf.Sin(a)*1.9f),
       new Vector3(3.6f,0.1f,0.65f),i%2==0?PalmG:GrassD,t);
     fr.transform.localRotation=Quaternion.Euler(0f,-a*Mathf.Rad2Deg,14f); }
   for(int i=0;i<3;i++) Sph("Dates",crown+new Vector3(Mathf.Cos(i*2.1f)*0.55f,-0.65f,Mathf.Sin(i*2.1f)*0.55f),
     Vector3.one*0.42f,Orange,t); }
  void BuildIsland(){
   islandRoot=new GameObject("FeluccaIsland"); var root=islandRoot; root.transform.SetParent(transform,false);
   var t=root.transform; Vector3 c=new Vector3(44f,0f,402f);
   Cyl("IslandSand",c+new Vector3(0f,0.1f,0f),36f,0.9f,Sand,t,true);
   Cyl("IslandGrass",c+new Vector3(0f,0.62f,0f),30f,0.5f,Grass,t,true);
   Cyl("IslandPath",new Vector3(44f,0.92f,393f),3.2f,0.12f,Stone,t);
   for(int i=0;i<6;i++) Box("IslandStepStone",new Vector3(44f+(i%2==0?-0.5f:0.5f),0.95f,386f+i*2.6f),
     new Vector3(1.7f,0.14f,1.9f),i%2==0?Stone:StoneD,t);
   // island pier (south)
   Box("IslandPier",new Vector3(44f,0.95f,381f),new Vector3(4.4f,0.35f,9f),Wood,t,true);
   foreach(float px in new[]{42.1f,45.9f}) for(int i=0;i<3;i++)
     Cyl("IslandPierPost",new Vector3(px,0.2f,378f+i*3.4f),0.42f,2.2f,WoodD,t,true);
   var plank=Box("IslandGangplank",new Vector3(44f,0.85f,376.2f),new Vector3(1.5f,0.12f,3.2f),WoodD,t,true);
   plank.transform.localRotation=Quaternion.Euler(-14f,0f,0f);
   foreach(float px in new[]{42.1f,45.9f}){
     Cyl("IslandLampPost",new Vector3(px,2.2f,379f),0.09f,1.6f,Navy,t);
     Sph("IslandLamp",new Vector3(px,3.15f,379f),Vector3.one*0.42f,Glow,t); }
   // cafe hut facing south
   Box("CafeHut",new Vector3(44f,2.5f,408.5f),new Vector3(9f,3.4f,5f),Cream,t,true);
   Box("CafeRoof",new Vector3(44f,4.55f,408.5f),new Vector3(10.4f,0.35f,6.4f),Teal,t);
   Box("CafeBand",new Vector3(44f,3.85f,405.92f),new Vector3(9.1f,0.95f,0.14f),Orange,t);
   Sign(t,"كافيه الجزيرة",new Vector3(44f,3.85f,405.82f),0f,0.68f,7.5f);
   Box("CafeCounter",new Vector3(44f,1.55f,405.6f),new Vector3(6.4f,0.18f,0.9f),Wood,t,true);
   Box("CafeOpening",new Vector3(44f,2.5f,405.95f),new Vector3(6.6f,1.7f,0.12f),Navy,t);
   for(int i=0;i<5;i++){ Cyl("TeaGlass",new Vector3(41.6f+i*1.2f,1.78f,405.6f),0.17f,0.26f,
       i%2==0?Orange:Glow,t);
     Cyl("Shisha",new Vector3(40.2f+i*1.9f,1.15f,404.6f),0.3f,0.75f,i%2==0?Teal:Red,t); }
   // tables + umbrellas + stools on the grass
   var rng=new System.Random(252);
   foreach(var tp in new[]{new Vector3(37.5f,0f,400f),new Vector3(50.5f,0f,400f),
       new Vector3(38.5f,0f,406f),new Vector3(49.5f,0f,406.5f),new Vector3(44f,0f,397f)}){
     Cyl("CafeTable",tp+new Vector3(0f,1.55f,0f),1.5f,0.1f,White,t,true);
     Cyl("CafeTableLeg",tp+new Vector3(0f,1.15f,0f),0.14f,0.8f,Navy,t);
     Cyl("UmbrellaPole",tp+new Vector3(0f,2.3f,0f),0.09f,2.6f,WoodD,t);
     Sph("Umbrella",tp+new Vector3(0f,3.45f,0f),new Vector3(3.1f,0.75f,3.1f),
       rng.NextDouble()<0.5?Orange:Teal,t);
     for(int s2=0;s2<3;s2++){ float a=s2/3f*Mathf.PI*2f+0.5f;
       Cyl("CafeStool",tp+new Vector3(Mathf.Cos(a)*1.25f,1.15f,Mathf.Sin(a)*1.25f),
         0.55f,0.55f,Wood,t,true); } }
   Palm(t,new Vector3(34f,0.8f,396f),6.5f,0.5f);
   Palm(t,new Vector3(54f,0.8f,397f),7.2f,-0.4f);
   Palm(t,new Vector3(36f,0.8f,410f),5.8f,0.3f);
   Palm(t,new Vector3(52.5f,0.8f,411f),6.8f,-0.55f);
   Palm(t,new Vector3(44f,0.8f,414.5f),7.5f,0.2f);
   // garden: flower beds + shrubs + string lights cafe->palms
   for(int i=0;i<26;i++){ float a=(float)rng.NextDouble()*Mathf.PI*2f;
     float r=9f+(float)rng.NextDouble()*5f;
     Vector3 p=c+new Vector3(Mathf.Cos(a)*r,1.05f,Mathf.Sin(a)*r);
     if(Mathf.Abs(p.x-44f)<2.6f&&p.z<406f) continue;
     Sph("IslandShrub",p,new Vector3(1.1f,0.7f,1.1f),i%2==0?GrassD:PalmG,t);
     Sph("IslandFlower",p+new Vector3(0.3f,0.42f,0.2f),Vector3.one*0.3f,
       i%3==0?Red:i%3==1?Orange:Glow,t); }
   for(int i=0;i<=12;i++){ float u=i/12f;
     Vector3 p=Vector3.Lerp(new Vector3(39.5f,4.4f,406f),new Vector3(34f,6.2f,396f),u);
     p.y-=Mathf.Sin(u*Mathf.PI)*0.8f;
     Sph("IslandStringLight",p,Vector3.one*0.22f,i%2==0?Glow:Teal,t);
     Vector3 q=Vector3.Lerp(new Vector3(48.5f,4.4f,406f),new Vector3(54f,6.8f,397f),u);
     q.y-=Mathf.Sin(u*Mathf.PI)*0.8f;
     Sph("IslandStringLight",q,Vector3.one*0.22f,i%2==0?Orange:Glow,t); }
   // delivery point ring in front of the cafe
   var ring=Cyl("IslandDeliveryRing",new Vector3(44f,1.02f,402.5f),3.4f,0.1f,
     new Color(.25f,.85f,.40f,0.55f),t);
   Cyl("IslandDeliveryCore",new Vector3(44f,1.04f,402.5f),2.2f,0.1f,
     new Color(.96f,.45f,.08f,0.45f),t);
   Box("IslandSignPost",new Vector3(47.5f,2f,403.5f),new Vector3(0.16f,2.6f,0.16f),WoodD,t,true);
   Box("IslandSign",new Vector3(47.5f,3.3f,403.5f),new Vector3(3.4f,0.9f,0.14f),Teal,t);
   Sign(t,"نقطة التسليم",new Vector3(47.5f,3.3f,403.4f),0f,0.5f,3.1f);
   Sign(t,"نقطة التسليم",new Vector3(47.5f,3.3f,403.6f),180f,0.5f,3.1f);
  }
  // ---------- the boat ----------
  void BuildBoat(){
   var root=new GameObject("RideFelucca"); root.transform.SetParent(transform,false);
   boat=root.transform; var t=boat;
   Box("Hull",new Vector3(0f,0.55f,0f),new Vector3(2.7f,1f,8.6f),WoodD,t);
   Box("HullStripe",new Vector3(0f,0.95f,0f),new Vector3(2.85f,0.28f,8.7f),Teal,t);
   var bow=Box("Bow",new Vector3(0f,0.95f,4.9f),new Vector3(1.7f,0.85f,2.4f),WoodD,t);
   bow.transform.localRotation=Quaternion.Euler(-24f,0f,0f);
   var stern=Box("Stern",new Vector3(0f,0.9f,-4.8f),new Vector3(2f,0.8f,2f),WoodD,t);
   stern.transform.localRotation=Quaternion.Euler(20f,0f,0f);
   Box("Deck",new Vector3(0f,1.12f,0f),new Vector3(2.45f,0.16f,8.2f),Wood,t);
   foreach(float gx in new[]{-1.28f,1.28f})
     Box("Gunwale",new Vector3(gx,1.32f,0f),new Vector3(0.16f,0.3f,8.4f),Teal,t);
   Sign(t,"السلام",new Vector3(1.48f,0.72f,0.5f),-90f,0.5f,3.4f);
   Sign(t,"السلام",new Vector3(-1.48f,0.72f,0.5f),90f,0.5f,3.4f);
   // benches with colourful cushions
   for(int i=0;i<3;i++){ float bz=-1.6f+i*1.9f;
     Box("BoatBench",new Vector3(0f,1.42f,bz),new Vector3(2.2f,0.16f,0.85f),Wood,t);
     Box("Cushion",new Vector3(-0.55f,1.58f,bz),new Vector3(1f,0.16f,0.75f),
       i%2==0?Orange:Teal,t);
     Box("Cushion",new Vector3(0.55f,1.58f,bz),new Vector3(1f,0.16f,0.75f),
       i%2==0?Teal:Red,t); }
   Box("BoatCrate",new Vector3(0.7f,1.6f,3.4f),Vector3.one*0.85f,Wood,t);
   Sph("BoatSack",new Vector3(-0.7f,1.55f,3.3f),new Vector3(0.85f,0.75f,0.85f),Sand,t);
   // mast + lateen yard + breathing sail
   Beam("Mast",new Vector3(0f,1.1f,0.6f),new Vector3(0f,8.6f,-0.4f),0.2f,WoodD,t);
   Beam("Yard",new Vector3(0f,10.6f,-4.4f),new Vector3(0f,2.6f,4.6f),0.15f,WoodD,t);
   var sailGo=new GameObject("RideSail"); sailGo.transform.SetParent(t,false);
   sail=sailGo.transform;
   var mesh=new Mesh();
   mesh.vertices=new[]{new Vector3(0f,10.4f,-4.25f),new Vector3(0f,2.75f,4.45f),
     new Vector3(0f,2f,-3.9f),new Vector3(0f,10.4f,-4.25f),
     new Vector3(0f,2f,-3.9f),new Vector3(0f,2.75f,4.45f)};
   mesh.triangles=new[]{0,1,2,3,4,5}; mesh.RecalculateNormals();
   var mf=sailGo.AddComponent<MeshFilter>(); mf.sharedMesh=mesh;
   var mr=sailGo.AddComponent<MeshRenderer>();
   var sailMat=Mat(new Color(1.08f,1.0f,0.88f));
   sailMat.SetFloat("_Cull",0f); mr.sharedMaterial=sailMat; Pieces++;
   foreach(float sd in new[]{0.05f,-0.05f}){
     Beam("SailSeam",new Vector3(sd,8.2f,-3.6f),new Vector3(sd,4.6f,2.2f),0.06f,
       new Color(.62f,.56f,.45f),sail);
     Beam("SailSeam",new Vector3(sd,6f,-3.95f),new Vector3(sd,3.6f,3.4f),0.06f,
       new Color(.62f,.56f,.45f),sail);
     Beam("SailFoot",new Vector3(sd,2.15f,-3.7f),new Vector3(sd,2.9f,4.2f),0.22f,Teal,sail); }
   var patch=Box("SailPatch",new Vector3(0.06f,5.6f,-1.2f),new Vector3(0.04f,1.1f,1.4f),Orange,sail);
   patch.transform.localRotation=Quaternion.Euler(0f,0f,0f);
   Beam("Rope",new Vector3(0f,8.6f,-0.4f),new Vector3(0f,1.5f,5.2f),0.05f,WoodD,t);
   Beam("Rope",new Vector3(0f,8.6f,-0.4f),new Vector3(0f,1.5f,-5.1f),0.05f,WoodD,t);
   Beam("Sheet",new Vector3(0f,2.75f,4.45f),new Vector3(0.6f,1.6f,-3.6f),0.05f,WoodD,t);
   flag=Box("BoatFlag",new Vector3(0.55f,8.35f,-0.4f),new Vector3(1.1f,0.55f,0.05f),Orange,t).transform;
   Sph("BoatLantern",new Vector3(0f,2.1f,-4.9f),Vector3.one*0.45f,Glow,t);
   Sph("BoatLantern",new Vector3(0f,2f,5.1f),Vector3.one*0.4f,Glow,t);
   // captain (galabeya + turban) at the stern tiller
   var cap=new GameObject("Captain"); cap.transform.SetParent(t,false);
   cap.transform.localPosition=new Vector3(0.55f,1.2f,-3.7f); captain=cap.transform;
   Cyl("CaptainGalabeya",new Vector3(0f,0.75f,0f),0.72f,1.5f,Teal,captain);
   Sph("CaptainHead",new Vector3(0f,1.78f,0f),Vector3.one*0.42f,Skin,captain);
   Cyl("CaptainTurban",new Vector3(0f,2.02f,0f),0.52f,0.34f,White,captain);
   Beam("CaptainArm",new Vector3(-0.3f,1.35f,0f),new Vector3(-0.75f,0.95f,-0.5f),0.16f,Teal,captain);
   Beam("CaptainArm",new Vector3(0.3f,1.35f,0f),new Vector3(0.7f,1f,0.45f),0.16f,Teal,captain);
   Beam("Tiller",new Vector3(0f,1.35f,-5.2f),new Vector3(0f,1.7f,-3.9f),0.09f,WoodD,t);
  }
  // ---------- flow ----------
  public bool BuyTicket(){
   if(State!="atDock"){ Toast("الفلوكة مش هنا يا كابتن ⛵"); return false; }
   if(HasTicket){ Toast("معاك تذكرة أصلاً 🎟️ اركب من آخر الرصيف"); return false; }
   if(!EconomySystem.Spend(Fare)){
     Toast($"معكش {Fare} ج.م للتذكرة 😅"); if(AudioManager.I)AudioManager.I.Decline(); return false; }
   HasTicket=true;
   Toast($"تذكرة فلوكة رايح جاي 🎟️ -{Fare} ج.م — اركب من آخر الرصيف");
   if(AudioManager.I)AudioManager.I.Cash(); return true; }
  public bool BuyTea(){
   if(!EconomySystem.Spend(TeaPrice)){
     Toast($"معكش {TeaPrice} ج.م للشاي 😅"); if(AudioManager.I)AudioManager.I.Decline(); return false; }
   SaveSystem.Data.stamina=Mathf.Min(100f,SaveSystem.Data.stamina+45f); SaveSystem.Save();
   Toast("شاي الجزيرة 🍵 نشاطك رجع يا كابتن");
   if(AudioManager.I)AudioManager.I.Cash(); return true; }
  void ParkBike(){
   if(!player||!player.bike) return;
   if(Vector3.Distance(player.bike.transform.position,BikeBay)>90f) return;
   var bike=player.bike; var rb=bike.GetComponent<Rigidbody>();
   bike.transform.position=BikeBay;
   bike.transform.rotation=Quaternion.Euler(0f,90f,0f);
   if(rb){ rb.position=BikeBay; rb.linearVelocity=Vector3.zero; rb.angularVelocity=Vector3.zero; } }
  public bool Board(bool island){
   if(State!="atDock"&&State!="atIsland") return false;
   if(island!=(State=="atDock")) return false;
   if(player&&player.Riding){ Toast("انزل من الموتوسيكل الأول (F) 🏍️"); return false; }
   if(island&&!HasTicket){ Toast("اشتري تذكرة من كشك التذاكر الأول 🎟️"); return false; }
   toIsland=island; phaseT=0f; camT=0f; CamView=0;
   boardFrom=player?player.transform.position:(island?DockBoard:IslandBoard);
   if(player){ player.enabled=false; if(player.cc)player.cc.enabled=false; }
   if(island) ParkBike();
   State="boarding";
   Toast(island?"اركب يا كابتن ⛵ الفلوكة طالعة جزيرة الكافيه — C لتغيير الكاميرا"
               :"راجعين الكورنيش ⛵ — C لتغيير الكاميرا");
   if(AudioManager.I)AudioManager.I.Click(); return true; }
  static float Smooth(float u){ u=Mathf.Clamp01(u); return u*u*(3f-2f*u); }
  Vector3 Route(float u){
   Vector3 a=toIsland?MoorDock:MoorIsland, d=toIsland?MoorIsland:MoorDock;
   Vector3 b=a+new Vector3(toIsland?10f:-8f,0f,toIsland?16f:-14f);
   Vector3 c=d+new Vector3(toIsland?-14f:12f,0f,toIsland?-12f:14f);
   float v=1f-u;
   return v*v*v*a+3f*v*v*u*b+3f*v*u*u*c+u*u*u*d; }
  void PlaceBoat(Vector3 p,float headingDeg,float heel){
   if(!boat) return;
   float bob=Mathf.Sin(timeAcc*1.15f)*0.09f;
   boat.position=p+Vector3.up*bob;
   boat.rotation=Quaternion.Euler(Mathf.Sin(timeAcc*0.8f)*1.4f,headingDeg,
     heel+Mathf.Sin(timeAcc*0.62f)*2.2f);
   if(sail){ float belly=0.35f+0.30f*Mathf.Sin(timeAcc*1.7f)*(State=="sailing"?1f:0.4f);
     sail.localPosition=new Vector3(belly*0.35f,0f,0f);
     sail.localRotation=Quaternion.Euler(0f,Mathf.Sin(timeAcc*0.9f)*2.5f,0f); }
   if(flag){ flag.localRotation=Quaternion.Euler(0f,Mathf.Sin(timeAcc*6f)*22f,0f);
     flag.localScale=new Vector3(1.1f+Mathf.Sin(timeAcc*7.3f)*0.16f,0.55f,0.05f); }
   if(captain) captain.localRotation=Quaternion.Euler(0f,Mathf.Sin(timeAcc*0.5f)*9f,0f); }
  void Update(){ Tick(Time.deltaTime); }
  public void DebugTick(float sec){ Tick(sec); LateUpdate(); }
  void Tick(float dt){
   timeAcc+=dt;
   visT-=dt;
   if(visT<=0f){ visT=0.5f; // renderer budget: dock/island only near camera
     var cam252=Camera.main;
     Vector3 cp=cam252?cam252.transform.position:(player?player.transform.position:Vector3.zero);
     if(dockRoot) dockRoot.SetActive(Vector3.Distance(cp,new Vector3(60f,0f,335f))<250f);
     if(islandRoot) islandRoot.SetActive(Vector3.Distance(cp,new Vector3(44f,0f,402f))<280f);
     if(boat) boat.gameObject.SetActive(Sailing||Vector3.Distance(cp,boat.position)<260f); }
   // wake foam pool
   for(int i=wake.Count-1;i>=0;i--){ var w=wake[i]; w.life-=dt;
     if(w.life<=0f||!w.t){ if(w.t)Destroy(w.t.gameObject); wake.RemoveAt(i); continue; }
     float s=1f+(2.6f-w.life)*1.5f;
     w.t.localScale=new Vector3(1.6f*s,0.05f,2.6f*s);
     w.t.position+=Vector3.down*dt*0.02f; wake[i]=w; }
   if(State=="atDock"){ PlaceBoat(MoorDock,0f,0f); return; }
   if(State=="atIsland"){ PlaceBoat(MoorIsland,180f,0f); return; }
   phaseT+=dt; camT+=dt;
   if(camT>6.5f){ camT=0f; CamView=(CamView+1)%4; }
   var kb=Keyboard.current;
   if(kb!=null&&kb.cKey.wasPressedThisFrame){ CamView=(CamView+1)%4; camT=0f; }
   switch(State){
    case "boarding": {
     Vector3 seat=(toIsland?MoorDock:MoorIsland)+new Vector3(-0.55f,1.75f,0.3f);
     PlaceBoat(toIsland?MoorDock:MoorIsland,toIsland?0f:180f,0f);
     if(player) player.transform.position=Vector3.Lerp(boardFrom,seat,Smooth(phaseT/1.7f));
     if(phaseT>=2.4f){ State="sailing"; phaseT=0f;
       Toast(toIsland?"الهوا حلو ⛵ جزيرة الكافيه قدامنا":"الهوا حلو ⛵ راجعين الكورنيش"); }
     break; }
    case "sailing": {
     float gust=1f+0.22f*Mathf.Sin(timeAcc*0.55f)+0.10f*Mathf.Sin(timeAcc*1.9f);
     float u=Mathf.Clamp01(phaseT/19f);
     Vector3 p=Route(Smooth(u)*0.12f+u*0.88f);
     Vector3 ahead=Route(Mathf.Clamp01(Smooth(u)*0.12f+u*0.88f+0.012f));
     Vector3 dir=(ahead-p); dir.y=0f;
     float heading=dir.sqrMagnitude>0.0001f
       ?Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg:(toIsland?0f:180f);
     float heel=Mathf.Clamp(Mathf.Sin(u*Mathf.PI)*(toIsland?-5.5f:5.5f)*gust,-8f,8f);
     PlaceBoat(p,heading,heel);
     if(player){ player.transform.position=p+Quaternion.Euler(0f,heading,0f)
         *new Vector3(-0.55f,1.75f+Mathf.Sin(timeAcc*1.15f)*0.09f,0.3f);
       player.transform.rotation=Quaternion.Euler(0f,heading,0f); }
     wakeT-=dt;
     if(wakeT<=0f&&u>0.03f&&u<0.97f){ wakeT=0.22f;
       var foam=Cyl("WakeFoam",p-Quaternion.Euler(0f,heading,0f)*new Vector3(0f,0f,4.6f)
         +Vector3.up*0.06f,1.6f,0.05f,new Color(.80f,.88f,.86f,0.16f),transform);
       foam.transform.localScale=new Vector3(1.6f,0.05f,2.6f);
       wake.Add((foam.transform,2.6f)); }
     if(u>=1f){ State="arriving"; phaseT=0f;
       exitTo=toIsland?new Vector3(44f,1.35f,382f):new Vector3(60f,1.35f,348f);
       Toast(toIsland?"وصلنا جزيرة الكافيه 🌴 انزل واشرب شاي":"وصلنا الكورنيش ⛵"); }
     break; }
    case "arriving": {
     PlaceBoat(toIsland?MoorIsland:MoorDock,toIsland?180f:0f,0f);
     Vector3 seat=(toIsland?MoorIsland:MoorDock)+new Vector3(-0.55f,1.75f,0.3f);
     if(player) player.transform.position=Vector3.Lerp(seat,exitTo,Smooth(phaseT/1.7f));
     if(phaseT>=2.4f){ RidesDone++;
       if(toIsland){ State="atIsland"; }
       else { State="atDock"; HasTicket=false; }
       if(player){ player.enabled=true; if(player.cc)player.cc.enabled=true;
         if(player.Rig)player.Rig.Snap(); } }
     break; }
   }
  }
  // sailing cameras: 0 side chase, 1 bow looking back, 2 high orbit, 3 stern
  void LateUpdate(){
   if(!Sailing||!boat) return;
   var cam=Camera.main; if(!cam) return;
   Vector3 bp=boat.position; Vector3 fwd=boat.forward, right=boat.right;
   Vector3 eye,look;
   switch(CamView){
    case 1: eye=bp+fwd*13f+Vector3.up*3.4f+right*2.5f; look=bp+Vector3.up*3.2f; break;
    case 2: { float a=timeAcc*0.16f;
      eye=bp+new Vector3(Mathf.Sin(a)*26f,13f,Mathf.Cos(a)*26f);
      look=bp+Vector3.up*2.5f; break; }
    case 3: eye=bp-fwd*15f+Vector3.up*5.5f; look=bp+fwd*14f+Vector3.up*2f; break;
    default: eye=bp+right*17f+Vector3.up*4.6f-fwd*3f; look=bp+Vector3.up*3f; break; }
   cam.transform.position=Vector3.Distance(cam.transform.position,eye)>45f?eye
     :Vector3.Lerp(cam.transform.position,eye,State=="boarding"?0.08f:0.045f);
   cam.transform.rotation=Quaternion.LookRotation(look-cam.transform.position);
   cam.fieldOfView=58f; }
  static void Toast(string m){ if(UI.Toast.I) UI.Toast.I.Show(m); }
 }
}
