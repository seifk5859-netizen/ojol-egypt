using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using UnityEngine.InputSystem;
using OjolEgypt.Core; using OjolEgypt.Player; using OjolEgypt.City; using OjolEgypt.AI;
using OjolEgypt.Economy;
namespace OjolEgypt.Systems {
 // Phase 259 HUGE LEAP 65: desert pyramids excursion «هضبة الأهرامات»
 // west of the city, reached by extending the z=-156 avenue into the
 // desert. Three stylized low-poly pyramids (stepped stone courses,
 // limestone cap on the middle one), a respectful sphinx facing the
 // city, causeways + mortuary temples, gate + visitor centre, marked
 // asphalt parking (tour buses in bays, never on sidewalks), souvenir
 // stalls, a cafe, a sunset viewing deck, tourists with cameras, and
 // a camel station: pay the handler, ride a guided loop past the
 // sphinx viewpoint (legs/neck animated, handler leads with a rope).
 // Tourist photo jobs at the viewpoint + a phone job type (Tourist)
 // picking up at the plateau and delivering into the city.
 // LOD: whole root sleeps beyond 340m of the centre (spawn budget
 // untouched); static geometry is combined by colour.
 [DefaultExecutionOrder(935)]
 public class PyramidsDistrict : MonoBehaviour {
  public static PyramidsDistrict I;
  public PlayerController player;
  public const int CamelFare=30, PhotoPay=45, SouvenirPrice=25;
  public static readonly Vector3 Centre=new Vector3(-492f,0f,-156f);
  public static readonly Vector3 Gate=new Vector3(-408f,0f,-156f);
  public static readonly Vector3 VisitorCentre=new Vector3(-420f,0f,-136f);
  public static readonly Vector3 CamelStation=new Vector3(-446f,0f,-178f);
  public static readonly Vector3 PhotoPoint=new Vector3(-436f,0f,-196f);
  public static readonly Vector3 SouvenirRow=new Vector3(-438f,0f,-126f);
  public static readonly Vector3 SunsetDeck=new Vector3(-432f,0f,-234f);
  public static readonly Vector3 SphinxAt=new Vector3(-470f,0f,-196f);
  public static readonly Vector3 GreatAt=new Vector3(-528f,0f,-212f);
  public int Pieces{get;private set;} public int Camels{get;private set;}
  public int Tourists{get;private set;} public int Stalls{get;private set;}
  public int Buses{get;private set;}
  public bool Visible{get;private set;}
  public string RideState{get;private set;}="idle"; // idle/boarding/riding/arriving
  public bool RidingCamel=>RideState!="idle";
  public float RideProgress{get;private set;}
  public Vector3 CamelPos=>camel?camel.position:CamelStation;
  public float PhotoCooldown{get;private set;}
  GameObject root, staticRoot, hudStrip; Text hudText;
  Transform camel, camelNeck, camelHead, handler;
  readonly List<Transform> camelLegs=new List<Transform>();
  readonly List<Transform> camelKnees=new List<Transform>();
  float phaseT, routeDist, timeAcc, visT, flashT;
  Transform flash;
  class Walker{ public Transform t; public Vector3 a,b; public float ph,sp; }
  readonly List<Walker> walkers=new List<Walker>();
  // guided loop: station -> south track -> sphinx photo point -> plaza -> back
  static readonly Vector3[] Route={
   new Vector3(-446f,0f,-178f), new Vector3(-444f,0f,-206f),
   new Vector3(-436f,0f,-196f), new Vector3(-434f,0f,-172f),
   new Vector3(-440f,0f,-162f), new Vector3(-446f,0f,-178f) };
  static readonly Color Navy=new Color(.07f,.13f,.28f),
   Orange=new Color(.96f,.45f,.08f), Cream=new Color(.96f,.92f,.82f),
   White=new Color(.97f,.95f,.90f), Sand=new Color(.76f,.62f,.40f),
   SandD=new Color(.64f,.50f,.31f), SandL=new Color(.85f,.72f,.50f),
   Stone=new Color(.72f,.60f,.42f), StoneD=new Color(.58f,.47f,.32f),
   Lime=new Color(.88f,.80f,.62f), Asphalt=new Color(.23f,.24f,.27f),
   Teal=new Color(.05f,.42f,.44f), Gold=new Color(.85f,.62f,.18f),
   Red=new Color(.72f,.22f,.16f), Wood=new Color(.45f,.32f,.20f),
   WoodD=new Color(.30f,.20f,.13f), Glow=new Color(1f,.82f,.45f),
   Glass=new Color(.16f,.28f,.40f), PalmG=new Color(.25f,.50f,.24f),
   CamelC=new Color(.66f,.48f,.30f), CamelD=new Color(.52f,.36f,.22f),
   Skin=new Color(.62f,.44f,.30f);
  static readonly Color[] AwningCols={ new Color(.72f,.22f,.16f),
   new Color(.05f,.42f,.44f), new Color(.85f,.58f,.12f),
   new Color(.30f,.45f,.70f), new Color(.55f,.25f,.45f),
   new Color(.16f,.52f,.34f) };
  readonly Dictionary<Color,Material> mats=new Dictionary<Color,Material>();
  Material Mat(Color c){ if(!mats.TryGetValue(c,out var m)){
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    m.color=c; if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",0.16f);
    if(c.a<0.99f){ m.SetFloat("_Surface",1f); m.SetFloat("_Blend",0f);
      m.SetFloat("_ZWrite",0f); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
      m.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent; }
    mats[c]=m; } return m; }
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
   var go=Prim(n,PrimitiveType.Cylinder,(a+b)*0.5f,
     new Vector3(d,Vector3.Distance(a,b)*0.5f,d),c,parent);
   go.transform.localRotation=Quaternion.FromToRotation(Vector3.up,(b-a).normalized);
   return go; }
  void Sign(Transform parent,string text,Vector3 p,float rotY,float h,float w)=>
   CityGenerator.SignText(parent,text,p,rotY,h,w);
  void Point(Vector3 at,string prompt,System.Action use){
   var go=new GameObject("PyramidInteract"); go.transform.SetParent(root.transform,false);
   go.transform.position=at;
   var ip=go.AddComponent<InteractPoint>(); ip.prompt=prompt; ip.onUse=use; ip.player=player; }
  void Awake(){ I=this; }
  void Start(){ var rngState=Random.state;
   root=new GameObject("PyramidsDistrictRoot"); root.transform.SetParent(transform,false);
   staticRoot=new GameObject("PyramidsStatic"); staticRoot.transform.SetParent(root.transform,false);
   BuildDesertRoad(); BuildGateVisitor(); BuildPyramids(); BuildSphinx();
   BuildStallsCafe(); BuildSunsetDeck(); BuildPalmsRocks();
   StaticCombiner.Combine(staticRoot.transform,"P259PyramidsStatic",
     t=>t.name=="SignText");
   BuildCamels(); BuildTourists(); BuildHud();
   Point(CamelStation+new Vector3(2.5f,0f,0f),
     $"اركب الجمل جولة عند أبو الهول ({CamelFare} ج.م) 🐪",()=>StartCamelRide());
   Point(PhotoPoint,$"صوّر السياح عند أبو الهول (+{PhotoPay} ج.م) 📸",
     ()=>TakeTouristPhoto());
   Point(SouvenirRow+new Vector3(0f,0f,-3f),
     $"اشتري هرم صغير تذكار ({SouvenirPrice} ج.م) 🔺",()=>BuySouvenir());
   SetVisible(false); Random.state=rngState; }
  public void SetVisible(bool on){ Visible=on; if(root)root.SetActive(on); }
  // ---------- desert + road ----------
  void BuildDesertRoad(){ var t=staticRoot.transform;
   // plateau sand sheet + gentle dune field (flattened domes)
   Box("PlateauSand",new Vector3(-505f,-0.30f,-156f),new Vector3(250f,0.55f,280f),Sand,t,true);
   Box("DesertApron",new Vector3(-372f,-0.34f,-156f),new Vector3(130f,0.5f,190f),SandD,t,true);
   var rng=new System.Random(259);
   for(int i=0;i<46;i++){
     float x=-610f+(float)rng.NextDouble()*280f;
     float z=-292f+(float)rng.NextDouble()*272f;
     if(Mathf.Abs(z+156f)<16f&&x>-455f) continue;          // keep road clear
     if(x>-455f&&x<-415f&&z>-250f&&z<-110f) continue;      // plaza clear
     float w=16f+(float)rng.NextDouble()*30f;
     Sph("Dune",new Vector3(x,-w*0.16f,z),
       new Vector3(w,w*0.34f,w*0.7f),i%3==0?SandL:Sand,t); }
   // avenue extension city -> gate -> plaza (asphalt, dashes, kerbs)
   void Road(Vector3 p,Vector3 s){ Box("DesertRoad",p,s,Asphalt,t);
     bool horiz=s.x>s.z; float len=horiz?s.x:s.z;
     for(float d=-len/2f+4f;d<len/2f-2f;d+=7f)
       Box("RoadDash",p+(horiz?new Vector3(d,0.045f,0):new Vector3(0,0.045f,d)),
         horiz?new Vector3(3.2f,0.02f,0.28f):new Vector3(0.28f,0.02f,3.2f),Cream,t);
     foreach(float side in new[]{-1f,1f})
       Box("RoadEdge",p+(horiz?new Vector3(0,0.04f,side*(s.z/2f-0.5f))
                              :new Vector3(side*(s.x/2f-0.5f),0.04f,0)),
         horiz?new Vector3(s.x,0.02f,0.3f):new Vector3(0.3f,0.02f,s.z),Gold,t); }
   Road(new Vector3(-382f,0.06f,-156f),new Vector3(146f,0.05f,14f)); // -455..-309
   // visitor plaza paving east of the monuments
   Box("Plaza",new Vector3(-438f,0.05f,-166f),new Vector3(38f,0.08f,104f),
     new Color(.68f,.58f,.44f),t,true);
   for(int i=0;i<8;i++) Box("PlazaBand",new Vector3(-438f,0.1f,-212f+i*13f),
     new Vector3(36f,0.02f,0.7f),StoneD,t);
   // camel track: packed sand loop south of the plaza
   Box("CamelTrack",new Vector3(-442f,0.04f,-192f),new Vector3(20f,0.05f,52f),
     new Color(.70f,.55f,.36f),t);
   // marked parking apron (asphalt bays) north-east of the gate
   Box("ParkingApron",new Vector3(-392f,0.055f,-128f),new Vector3(52f,0.05f,34f),Asphalt,t);
   for(int i=0;i<7;i++) Box("BayLine",new Vector3(-414f+i*7.4f,0.1f,-128f),
     new Vector3(0.25f,0.02f,30f),Cream,t);
   Box("ParkingSign",new Vector3(-368f,2.6f,-142f),new Vector3(0.3f,3.4f,4.6f),Navy,t,true);
   Sign(t,"موقف الزوار",new Vector3(-367.6f,3.4f,-142f),-90f,0.6f,4.2f);
   Sign(t,"موقف الزوار",new Vector3(-368.4f,3.4f,-142f),90f,0.6f,4.2f);
   // tour buses parked inside bays on the asphalt (ready models)
   for(int i=0;i<3;i++){
     var prefab=Resources.Load<GameObject>("Models/Microbus"); if(!prefab) break;
     var go=Object.Instantiate(prefab,t); go.name="TourBus";
     go.transform.localPosition=new Vector3(-406f+i*14.8f,0f,-128f);
     go.transform.rotation=Quaternion.Euler(-90f,90f,0f);
     go.transform.localScale=Vector3.one*100f;
     foreach(var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
     Buses++; }
   // desert road lamps + direction signs
   for(int i=0;i<5;i++){ float x=-330f-i*24f;
     Cyl("RoadLamp",new Vector3(x,3.6f,-147.5f),0.2f,7.2f,StoneD,t,true);
     Sph("RoadLampGlobe",new Vector3(x,7.4f,-147.5f),Vector3.one*0.55f,Glow,t); }
   Box("DirSign",new Vector3(-336f,3.1f,-145.5f),new Vector3(0.25f,1.6f,7.5f),Teal,t,true);
   Sign(t,"الأهرامات ←",new Vector3(-335.6f,3.1f,-145.5f),-90f,0.85f,7f);
   Sign(t,"الأهرامات",new Vector3(-336.4f,3.1f,-145.5f),90f,0.85f,7f);
   Cyl("DirSignPost",new Vector3(-336f,1.4f,-145.5f),0.18f,2.8f,StoneD,t);
  }
  void BuildGateVisitor(){ var t=staticRoot.transform;
   // monumental gate arch over the road (pylons + lintel, gold trim)
   foreach(float dz in new[]{-9f,9f}){
     Box("GatePylon",Gate+new Vector3(0,4.5f,dz),new Vector3(2.6f,9f,2.6f),Stone,t,true);
     Box("GatePylonCap",Gate+new Vector3(0,9.3f,dz),new Vector3(3.2f,0.7f,3.2f),Gold,t);
     Sph("GateLamp",Gate+new Vector3(0,10f,dz),Vector3.one*0.6f,Glow,t); }
   Box("GateLintel",Gate+new Vector3(0,8.6f,0),new Vector3(2.2f,2.6f,21f),Navy,t);
   Box("GateTrim",Gate+new Vector3(0,10.05f,0),new Vector3(2.4f,0.35f,21.4f),Gold,t);
   Sign(t,"هضبة الأهرامات",Gate+new Vector3(1.5f,8.6f,0),-90f,1.7f,17f);
   Sign(t,"هضبة الأهرامات",Gate+new Vector3(-1.5f,8.6f,0),90f,1.7f,17f);
   // ticket kiosks flanking the road (sidewalk strips, no parking)
   foreach(float dz in new[]{-11.5f,11.5f}){
     var c=Gate+new Vector3(-3f,0f,dz);
     Box("TicketKiosk",c+new Vector3(0,1.6f,0),new Vector3(4.4f,3.2f,3.4f),Cream,t,true);
     Box("TicketRoof",c+new Vector3(0,3.45f,0),new Vector3(5.2f,0.45f,4.2f),Teal,t);
     Box("TicketGlass",c+new Vector3(2.25f,1.9f,0),new Vector3(0.12f,1.3f,2.4f),Glass,t);
     Box("TicketBand",c+new Vector3(2.25f,2.95f,0),new Vector3(0.12f,0.7f,3.4f),Orange,t);
     Sign(t,"تذاكر",c+new Vector3(2.55f,2.95f,0),-90f,0.5f,3f);
     Box("KioskWalk",c+new Vector3(3.4f,0.09f,0),new Vector3(2.4f,0.1f,4.4f),
       new Color(.66f,.62f,.55f),t); }
   // visitor centre with shaded terrace
   var v=VisitorCentre;
   Box("VisitorCentre",v+new Vector3(0,2.6f,0),new Vector3(16f,5.2f,10f),Cream,t,true);
   Box("VisitorRoof",v+new Vector3(0,5.5f,0),new Vector3(17.5f,0.6f,11.5f),StoneD,t);
   Box("VisitorGlass",v+new Vector3(0,2.7f,-5.1f),new Vector3(12f,2.4f,0.15f),Glass,t);
   Box("VisitorDoor",v+new Vector3(0,1.5f,-5.1f),new Vector3(2.2f,3f,0.15f),Navy,t);
   Box("VisitorSign",v+new Vector3(0,4.6f,-5.15f),new Vector3(13f,1f,0.18f),Navy,t);
   Sign(t,"مركز زوار الأهرامات",v+new Vector3(0,4.6f,-5.5f),0f,0.7f,12f);
   foreach(float dx in new[]{-6f,-2f,2f,6f})
     Cyl("TerracePost",v+new Vector3(dx,1.7f,-8.6f),0.16f,3.4f,WoodD,t,true);
   var shade=Box("TerraceShade",v+new Vector3(0,3.6f,-7.2f),new Vector3(15f,0.16f,4.6f),SandD,t);
   shade.transform.localRotation=Quaternion.Euler(9f,0f,0f);
   for(int i=0;i<4;i++){ float x=v.x-5.4f+i*3.6f;
     Cyl("TerraceTable",new Vector3(x,0.75f,v.z-7.4f),1.1f,0.12f,White,t);
     Cyl("TerraceTableLeg",new Vector3(x,0.38f,v.z-7.4f),0.14f,0.76f,StoneD,t);
     Box("TerraceBench",new Vector3(x,0.5f,v.z-8.6f),new Vector3(1.8f,0.14f,0.5f),Wood,t,true); }
   // district totem by the gate road
   Box("PyramidTotem",new Vector3(-402f,2.2f,-144f),new Vector3(0.5f,4.4f,3.4f),Gold,t,true);
   Sign(t,"الأهرامات",new Vector3(-401.5f,3.2f,-144f),-90f,0.8f,3f);
   Sign(t,"الأهرامات",new Vector3(-402.5f,3.2f,-144f),90f,0.8f,3f);
  }
  // ---------- pyramids + sphinx ----------
  // stepped stone courses: stacked frustum layers, alternating tones
  void Pyramid(Vector3 c,float baseW,float height,bool limestoneCap,string name){
   var t=staticRoot.transform; int layers=14;
   for(int i=0;i<layers;i++){
     float f0=i/(float)layers, f1=(i+1)/(float)layers;
     float w0=baseW*(1f-f0), w1=baseW*(1f-f1);
     float y0=height*f0, y1=height*f1;
     Color col=limestoneCap&&f0>0.78f?Lime:(i%2==0?Stone:SandL);
     var go=new GameObject("PyramidCourse"); go.transform.SetParent(t,false);
     go.transform.localPosition=c;
     var mesh=new Mesh();
     Vector3[] b={ new Vector3(-w0/2,y0,-w0/2),new Vector3(w0/2,y0,-w0/2),
                   new Vector3(w0/2,y0,w0/2),new Vector3(-w0/2,y0,w0/2) };
     Vector3[] tp={ new Vector3(-w1/2,y1,-w1/2),new Vector3(w1/2,y1,-w1/2),
                    new Vector3(w1/2,y1,w1/2),new Vector3(-w1/2,y1,w1/2) };
     var verts=new List<Vector3>(); var tris=new List<int>();
     for(int s=0;s<4;s++){ int n=(s+1)%4; int baseI=verts.Count;
       verts.Add(b[s]); verts.Add(b[n]); verts.Add(tp[n]); verts.Add(tp[s]);
       tris.AddRange(new[]{baseI,baseI+2,baseI+1, baseI,baseI+3,baseI+2}); }
     mesh.vertices=verts.ToArray(); mesh.triangles=tris.ToArray();
     mesh.RecalculateNormals();
     go.AddComponent<MeshFilter>().sharedMesh=mesh;
     go.AddComponent<MeshRenderer>().sharedMaterial=Mat(col);
     Pieces++; }
   // capstone + base apron + east mortuary temple blocks + causeway
   Box("Capstone",c+new Vector3(0,height+0.8f,0),new Vector3(2.6f,1.8f,2.6f),
     limestoneCap?Lime:Gold,t);
   Box("PyramidApron",c+new Vector3(0,0.12f,0),new Vector3(baseW+10f,0.22f,baseW+10f),
     new Color(.66f,.56f,.40f),t,true);
   float ex=c.x+baseW/2f+7f;
   Box("MortuaryTemple",new Vector3(ex,2.2f,c.z),new Vector3(10f,4.4f,16f),StoneD,t,true);
   Box("TempleRoof",new Vector3(ex,4.7f,c.z),new Vector3(11f,0.6f,17f),SandD,t);
   foreach(float dz in new[]{-6f,-2f,2f,6f})
     Cyl("TempleColumn",new Vector3(ex+5.6f,2.2f,c.z+dz),0.8f,4.4f,Stone,t,true);
   Box("Causeway",new Vector3(ex+22f,0.5f,c.z),new Vector3(34f,0.9f,5f),
     new Color(.64f,.53f,.37f),t,true);
   // dark entrance notch on the north face + info plaque
   Box("PyramidEntrance",new Vector3(c.x,height*0.24f,c.z-baseW*0.38f),
     new Vector3(3.2f,4.6f,1.2f),new Color(.16f,.12f,.08f),t);
   Box("InfoPlaque",new Vector3(c.x+baseW/2f+3f,1.1f,c.z-9f),
     new Vector3(0.25f,1.5f,3.4f),Navy,t,true);
   Sign(t,name,new Vector3(c.x+baseW/2f+3.45f,1.25f,c.z-9f),-90f,0.55f,3.1f);
   // collider so the bike cannot drive through the monument
   var colGo=new GameObject("PyramidHit"); colGo.transform.SetParent(t,false);
   colGo.transform.localPosition=c+new Vector3(0,height*0.32f,0);
   var bc=colGo.AddComponent<BoxCollider>();
   bc.size=new Vector3(baseW*0.82f,height*0.64f,baseW*0.82f);
  }
  void BuildPyramids(){
   Pyramid(GreatAt,88f,58f,false,"الهرم الأكبر");
   Pyramid(new Vector3(-556f,0f,-118f),74f,50f,true,"هرم خفرع");
   Pyramid(new Vector3(-502f,0f,-62f),50f,33f,false,"هرم منقرع");
   // queens' small pyramids + mastaba tombs field (respectful, fenced)
   Pyramid(new Vector3(-486f,0f,-248f),20f,13f,false,"هرم الملكات");
   Pyramid(new Vector3(-462f,0f,-256f),16f,10f,false,"هرم الملكات");
   var rng=new System.Random(65);
   for(int i=0;i<14;i++){
     float x=-500f+(float)rng.NextDouble()*46f;
     float z=-96f+(float)rng.NextDouble()*30f;
     Box("Mastaba",new Vector3(x,1.1f,z),new Vector3(6f,2.2f,3.4f),
       i%2==0?StoneD:Stone,staticRoot.transform,true); }
   // low rope fence around the monument field (posts + rope, gaps at plaza)
   var t=staticRoot.transform;
   for(int i=0;i<=16;i++){ float z=-252f+i*9.5f;
     if(z>-186f&&z<-158f) continue; // plaza entrance gap
     Cyl("FencePost",new Vector3(-452f,0.55f,z),0.14f,1.1f,WoodD,t,true); }
   Beam("FenceRope",new Vector3(-452f,1.05f,-252f),new Vector3(-452f,1.05f,-188f),0.05f,Wood,t);
   Beam("FenceRope",new Vector3(-452f,1.05f,-156f),new Vector3(-452f,1.05f,-100f),0.05f,Wood,t);
  }
  void BuildSphinx(){ var t=staticRoot.transform; var c=SphinxAt;
   // lion body facing east (+x, toward the city), paws forward
   Box("SphinxBase",c+new Vector3(0,0.5f,0),new Vector3(40f,1f,15f),StoneD,t,true);
   var body=Sph("SphinxBody",c+new Vector3(-4f,4.6f,0),new Vector3(30f,7.6f,10.5f),Stone,t);
   body.name="SphinxBody";
   Sph("SphinxChest",c+new Vector3(8.5f,5.6f,0),new Vector3(11f,9.5f,10f),Stone,t);
   foreach(float dz in new[]{-3.4f,3.4f}){
     Box("SphinxPaw",c+new Vector3(15.5f,1.7f,dz),new Vector3(15f,3.2f,3.6f),SandL,t,true);
     for(int toe=0;toe<3;toe++)
       Box("SphinxToe",c+new Vector3(23.2f,1.1f,dz-1.1f+toe*1.1f),
         new Vector3(1.4f,2f,0.85f),StoneD,t); }
   Beam("SphinxTail",c+new Vector3(-18f,3.4f,3f),c+new Vector3(-22f,1.2f,6.5f),0.9f,StoneD,t);
   // head with nemes headdress (striped), calm face, uraeus
   Sph("SphinxHead",c+new Vector3(10.5f,13.6f,0),new Vector3(6.4f,7.6f,6f),SandL,t);
   Box("SphinxNose",c+new Vector3(13.9f,13.2f,0),new Vector3(1.1f,2.2f,1.3f),Stone,t);
   foreach(float dz in new[]{-1.7f,1.7f}){
     Box("SphinxEye",c+new Vector3(13.55f,14.6f,dz),new Vector3(0.5f,0.55f,1.15f),
       new Color(.20f,.16f,.12f),t);
     Box("SphinxBrow",c+new Vector3(13.6f,15.25f,dz),new Vector3(0.45f,0.35f,1.5f),StoneD,t);
     var flap=Box("NemesFlap",c+new Vector3(8.6f,11.2f,dz*2.1f),
       new Vector3(5.6f,8.6f,1.5f),dz<0?Stone:Gold,t);
     flap.transform.localRotation=Quaternion.Euler(0f,0f,7f); }
   Box("SphinxMouth",c+new Vector3(13.7f,11.7f,0),new Vector3(0.5f,0.4f,2f),StoneD,t);
   var crown=Sph("NemesCrown",c+new Vector3(9.8f,16.9f,0),new Vector3(7.6f,3.6f,7.2f),Gold,t);
   crown.name="NemesCrown";
   for(int i=0;i<3;i++) foreach(float dz in new[]{-3.55f,3.55f})
     Box("NemesStripe",c+new Vector3(8.6f,13.6f-i*1.7f,dz),
       new Vector3(5.2f,0.55f,0.18f),Navy,t);
   Cyl("Uraeus",c+new Vector3(13.2f,16.4f,0),0.65f,1.7f,Gold,t);
   Sph("UraeusHead",c+new Vector3(13.5f,17.5f,0),Vector3.one*0.75f,Gold,t);
   // temple blocks between the paws + info plaque + photo viewpoint
   Box("SphinxTemple",c+new Vector3(19f,1.6f,0),new Vector3(7f,3.2f,6f),StoneD,t,true);
   Box("InfoPlaque",new Vector3(-438f,1.1f,-206f),new Vector3(0.25f,1.5f,3.6f),Navy,t,true);
   Sign(t,"أبو الهول",new Vector3(-437.6f,1.25f,-206f),-90f,0.6f,3.3f);
   var colGo=new GameObject("SphinxHit"); colGo.transform.SetParent(t,false);
   colGo.transform.localPosition=c+new Vector3(2f,5f,0);
   colGo.AddComponent<BoxCollider>().size=new Vector3(38f,10f,12f);
   // photo viewpoint ring + tripod cameras
   Cyl("PhotoRing",PhotoPoint+new Vector3(0,0.12f,0),4.6f,0.1f,
     new Color(.25f,.85f,.40f,0.5f),t);
   Cyl("PhotoCore",PhotoPoint+new Vector3(0,0.14f,0),3f,0.1f,
     new Color(.96f,.45f,.08f,0.45f),t);
   Box("PhotoSign",PhotoPoint+new Vector3(2.6f,1.5f,-2.6f),new Vector3(0.25f,2.2f,3.6f),Teal,t,true);
   Sign(t,"نقطة التصوير",PhotoPoint+new Vector3(3.05f,1.9f,-2.6f),-90f,0.55f,3.3f);
  }
  // ---------- stalls / cafe / deck ----------
  void Stall(Vector3 c,Color awn,string name,int kind){
   var t=staticRoot.transform; Stalls++;
   Box("StallCounter",c+new Vector3(0,0.95f,0),new Vector3(4.6f,1.1f,1.6f),Wood,t,true);
   Box("StallBack",c+new Vector3(0,1.7f,1.5f),new Vector3(4.6f,3.4f,0.25f),Cream,t,true);
   foreach(float dx in new[]{-2.1f,2.1f})
     Cyl("StallPost",c+new Vector3(dx,1.7f,-0.9f),0.14f,3.4f,WoodD,t,true);
   for(int i=0;i<5;i++){ // striped awning
     var strip=Box("StallAwning",c+new Vector3(-1.84f+i*0.92f,3.55f,-0.15f),
       new Vector3(0.92f,0.12f,3.6f),i%2==0?awn:Cream,t);
     strip.transform.localRotation=Quaternion.Euler(14f,0f,0f); }
   Box("StallSign",c+new Vector3(0,2.95f,-1.05f),new Vector3(4.4f,0.75f,0.14f),Navy,t);
   Sign(t,name,c+new Vector3(0,2.95f,-1.34f),0f,0.62f,4.1f);
   // goods by kind: mini pyramids / scarabs / papyrus / statues / postcards / scarves
   var rng=new System.Random(300+kind*17+(int)c.x);
   for(int i=0;i<7;i++){ float x=c.x-1.8f+i*0.6f; float z=c.z-0.25f+(i%2)*0.55f;
     if(kind==0){ var mini=Box("MiniPyramid",new Vector3(x,1.75f,z),
         new Vector3(0.5f,0.55f,0.5f),i%2==0?Gold:Stone,t);
       mini.transform.localRotation=Quaternion.Euler(0f,45f,0f); }
     else if(kind==1) Sph("Scarab",new Vector3(x,1.62f,z),
       new Vector3(0.42f,0.3f,0.55f),AwningCols[i%AwningCols.Length],t);
     else if(kind==2){ var roll=Cyl("Papyrus",new Vector3(x,1.85f,z),0.22f,0.85f,Cream,t);
       roll.transform.localRotation=Quaternion.Euler(0f,0f,12f); }
     else if(kind==3){ Cyl("StatueBody",new Vector3(x,1.85f,z),0.3f,0.75f,StoneD,t);
       Sph("StatueHead",new Vector3(x,2.35f,z),Vector3.one*0.3f,Gold,t); }
     else if(kind==4) Box("Postcard",new Vector3(x,1.8f,z),
       new Vector3(0.45f,0.6f,0.05f),AwningCols[(i+2)%AwningCols.Length],t);
     else Box("Scarf",new Vector3(x,1.7f,z),new Vector3(0.5f,0.45f,0.4f),
       AwningCols[(i+4)%AwningCols.Length],t); }
   // seller behind the counter
   var seller=new GameObject("StallSeller"); seller.transform.SetParent(root.transform,false);
   seller.transform.position=c+new Vector3(0.6f,0.9f,0.95f);
   seller.transform.rotation=Quaternion.Euler(0f,180f,0f);
   PedestrianVariants.Build(seller);
  }
  void BuildStallsCafe(){ var t=staticRoot.transform;
   string[] names={"أهرامات صغيرة","جعران وخواتم","بردي أصلي","تماثيل فرعوني","كروت وبوسترات","شيلان وكوفيات"};
   for(int i=0;i<6;i++)
     Stall(new Vector3(-452f+i*5.6f,0f,-126f),AwningCols[i],names[i],i);
   Box("SouvenirSign",new Vector3(-438f,4.6f,-122.5f),new Vector3(16f,1.3f,0.3f),Navy,t);
   Sign(t,"سوق الهدايا التذكارية",new Vector3(-438f,4.6f,-122.9f),180f,0.85f,15f);
   Sign(t,"سوق الهدايا التذكارية",new Vector3(-438f,4.6f,-122.1f),0f,0.85f,15f);
   foreach(float dx in new[]{-7.5f,7.5f})
     Cyl("SouvenirSignPost",new Vector3(-438f+dx,2.1f,-122.5f),0.2f,4.2f,WoodD,t,true);
   // desert cafe with umbrellas south of the stalls
   var c=new Vector3(-424f,0f,-168f);
   Box("DesertCafe",c+new Vector3(0,2f,0),new Vector3(9f,4f,7f),Cream,t,true);
   Box("CafeRoof",c+new Vector3(0,4.3f,0),new Vector3(10f,0.5f,8f),Teal,t);
   Box("CafeGlass",c+new Vector3(-4.55f,2.2f,0),new Vector3(0.15f,1.9f,5.4f),Glass,t);
   Box("CafeSign",c+new Vector3(-4.6f,3.6f,0),new Vector3(0.16f,0.95f,7.6f),Orange,t);
   Sign(t,"كافيه الهضبة",c+new Vector3(-4.95f,3.6f,0),90f,0.62f,7f);
   for(int i=0;i<4;i++){ float z=c.z-4.5f+i*3f;
     Cyl("CafeUmbrellaPole",new Vector3(c.x-7.5f,1.5f,z),0.12f,3f,WoodD,t,true);
     Cyl("CafeUmbrella",new Vector3(c.x-7.5f,3.15f,z),3.4f,0.35f,
       i%2==0?Orange:Teal,t);
     Cyl("CafeTable",new Vector3(c.x-7.5f,0.75f,z),1.15f,0.12f,White,t);
     Box("CafeChair",new Vector3(c.x-8.6f,0.5f,z),new Vector3(0.55f,0.9f,0.55f),Wood,t,true); }
  }
  void BuildSunsetDeck(){ var t=staticRoot.transform; var c=SunsetDeck;
   Box("DeckPlatform",c+new Vector3(0,0.55f,0),new Vector3(20f,1.1f,12f),Wood,t,true);
   for(int i=0;i<5;i++) Box("DeckPlank",c+new Vector3(-8f+i*4f,1.14f,0),
     new Vector3(0.5f,0.06f,11.6f),WoodD,t);
   foreach(float dz in new[]{-5.7f,5.7f})
     Beam("DeckRail",c+new Vector3(-9.7f,2.2f,dz),c+new Vector3(9.7f,2.2f,dz),0.12f,WoodD,t);
   Beam("DeckRailW",c+new Vector3(-9.7f,2.2f,-5.7f),c+new Vector3(-9.7f,2.2f,5.7f),0.12f,WoodD,t);
   for(int i=0;i<4;i++){ float x=c.x-6.5f+i*4.3f;
     Box("DeckBench",new Vector3(x,1.55f,c.z-2.5f),new Vector3(3.2f,0.18f,0.8f),WoodD,t,true);
     Box("DeckBenchBack",new Vector3(x,2.15f,c.z-2.95f),new Vector3(3.2f,0.9f,0.16f),WoodD,t); }
   Box("DeckSign",c+new Vector3(8.5f,2.6f,4.5f),new Vector3(0.25f,2.6f,4.4f),Navy,t,true);
   Sign(t,"منصة الغروب",c+new Vector3(8.9f,3.1f,4.5f),-90f,0.65f,4f);
   Sign(t,"منصة الغروب",c+new Vector3(8.1f,3.1f,4.5f),90f,0.65f,4f);
   // string lights over the deck (sunset glow)
   for(int i=0;i<=14;i++){ float u=i/14f;
     Vector3 p=Vector3.Lerp(c+new Vector3(-9.5f,4.6f,-5.5f),
                            c+new Vector3(9.5f,4.6f,5.5f),u);
     p.y-=Mathf.Sin(u*Mathf.PI)*0.8f;
     Sph("DeckLight",p,Vector3.one*0.24f,i%2==0?Glow:Orange,t); }
   foreach(var p in new[]{c+new Vector3(-9.5f,0,-5.5f),c+new Vector3(9.5f,0,5.5f)})
     Cyl("DeckLightPost",p+new Vector3(0,2.3f,0),0.16f,4.6f,WoodD,t,true);
   // steps up from the plaza
   for(int i=0;i<3;i++) Box("DeckStep",c+new Vector3(11.2f+i*0.9f,0.25f+i*0.3f,0),
     new Vector3(0.95f,0.3f,4.5f),Stone,t,true);
  }
  void BuildPalmsRocks(){ var t=staticRoot.transform; var rng=new System.Random(77);
   void Palm(Vector3 p,float h,float lean){
     var trunk=Beam("PalmTrunk",p,p+new Vector3(lean,h,0f),0.42f,WoodD,t);
     trunk.name="PalmTrunk";
     Vector3 top=p+new Vector3(lean,h,0f);
     for(int i=0;i<7;i++){ float a=i/7f*Mathf.PI*2f;
       Vector3 tip=top+new Vector3(Mathf.Cos(a)*3.2f,-0.8f,Mathf.Sin(a)*3.2f);
       Beam("PalmFrond",top+Vector3.up*0.25f,tip,0.24f,PalmG,t); }
     Sph("PalmDates",top+new Vector3(0.4f,-0.55f,0.3f),Vector3.one*0.65f,Orange,t); }
   Palm(new Vector3(-414f,0f,-146f),7.5f,0.7f); Palm(new Vector3(-414f,0f,-166f),8.2f,-0.5f);
   Palm(new Vector3(-428f,0f,-118f),7f,0.4f); Palm(new Vector3(-452f,0f,-118f),7.8f,-0.7f);
   Palm(new Vector3(-424f,0f,-186f),7.4f,0.6f); Palm(new Vector3(-424f,0f,-222f),8f,-0.4f);
   Palm(new Vector3(-360f,0f,-144f),7.2f,0.5f); Palm(new Vector3(-336f,0f,-168f),7.6f,-0.6f);
   for(int i=0;i<30;i++){
     float x=-600f+(float)rng.NextDouble()*250f;
     float z=-285f+(float)rng.NextDouble()*258f;
     if(Mathf.Abs(z+156f)<13f&&x>-460f) continue;
     if(x>-460f&&x<-410f&&z>-255f&&z<-105f) continue;
     float s=0.7f+(float)rng.NextDouble()*1.8f;
     var rock=Sph("DesertRock",new Vector3(x,s*0.32f,z),
       new Vector3(s*1.4f,s*0.75f,s),i%2==0?StoneD:SandD,t);
     rock.transform.localRotation=Quaternion.Euler(0f,(float)rng.NextDouble()*180f,0f); }
   // camel station: shade canopy, fence, hay, water trough, sign
   var c=CamelStation;
   foreach(var p in new[]{c+new Vector3(-5f,0,-4f),c+new Vector3(5f,0,-4f),
       c+new Vector3(-5f,0,4f),c+new Vector3(5f,0,4f)})
     Cyl("CamelShadePost",p+new Vector3(0,1.9f,0),0.16f,3.8f,WoodD,t,true);
   for(int i=0;i<6;i++){ var strip=Box("CamelShade",
       c+new Vector3(-4.6f+i*1.85f,3.95f,0),new Vector3(1.85f,0.12f,9.4f),
       i%2==0?Red:Cream,t);
     strip.transform.localRotation=Quaternion.Euler(0f,0f,5f); }
   Box("CamelSign",c+new Vector3(5.6f,2.1f,0),new Vector3(0.25f,1.9f,3.6f),Teal,t,true);
   Sign(t,"محطة الجمال",c+new Vector3(5.95f,2.45f,0),-90f,0.55f,3.3f);
   Sign(t,"ركوب الجمل",c+new Vector3(5.25f,2.45f,0),90f,0.55f,3.3f);
   for(int i=0;i<3;i++) Cyl("HayBale",c+new Vector3(-4.4f,0.55f,-2.6f+i*2.4f),
     1.15f,1.1f,new Color(.82f,.68f,.34f),t,true);
   Box("WaterTrough",c+new Vector3(4.2f,0.45f,3.2f),new Vector3(2.6f,0.7f,1f),StoneD,t,true);
   Box("TroughWater",c+new Vector3(4.2f,0.82f,3.2f),new Vector3(2.4f,0.08f,0.8f),
     new Color(.10f,.35f,.45f),t);
  }
  // ---------- camels ----------
  Transform BuildCamel(Vector3 pos,float rotY,bool hero){
   var go=new GameObject(hero?"RideCamel":"StationCamel");
   go.transform.SetParent(root.transform,false);
   go.transform.position=pos; go.transform.rotation=Quaternion.Euler(0f,rotY,0f);
   go.transform.localScale=Vector3.one*1.18f;
   var t=go.transform;
   Sph("CamelBody",new Vector3(0,1.72f,0),new Vector3(1.05f,1.05f,2.5f),CamelC,t);
   Sph("CamelHump",new Vector3(0,2.28f,-0.12f),new Vector3(0.85f,0.85f,1.15f),CamelD,t);
   // colourful saddle blanket + seat
   Box("SaddleBlanket",new Vector3(0,2.42f,-0.12f),new Vector3(1.25f,0.22f,1.5f),Red,t);
   Box("SaddleStripe",new Vector3(0,2.55f,-0.12f),new Vector3(1.28f,0.1f,0.4f),Gold,t);
   Box("SaddleSeat",new Vector3(0,2.62f,-0.12f),new Vector3(0.8f,0.18f,0.95f),WoodD,t);
   Cyl("SaddlePommel",new Vector3(0,2.85f,0.42f),0.14f,0.35f,Gold,t);
   // neck (curved, two segments) + head
   var neck=new GameObject("CamelNeck"); neck.transform.SetParent(t,false);
   neck.transform.localPosition=new Vector3(0,2.05f,1.05f);
   Beam("NeckLow",Vector3.zero,new Vector3(0,0.85f,0.42f),0.46f,CamelC,neck.transform);
   Beam("NeckHigh",new Vector3(0,0.85f,0.42f),new Vector3(0,1.28f,0.78f),0.38f,CamelC,neck.transform);
   var head=new GameObject("CamelHead"); head.transform.SetParent(neck.transform,false);
   head.transform.localPosition=new Vector3(0,1.34f,0.86f);
   Sph("CamelSkull",Vector3.zero,new Vector3(0.52f,0.58f,0.85f),CamelC,head.transform);
   Box("CamelMuzzle",new Vector3(0,-0.14f,0.52f),new Vector3(0.4f,0.36f,0.55f),CamelD,head.transform);
   foreach(float dx in new[]{-0.2f,0.2f}){
     Sph("CamelEye",new Vector3(dx,0.14f,0.3f),Vector3.one*0.13f,
       new Color(.12f,.09f,.07f),head.transform);
     var ear=Sph("CamelEar",new Vector3(dx*1.25f,0.36f,-0.18f),
       new Vector3(0.16f,0.3f,0.1f),CamelD,head.transform);
     ear.transform.localRotation=Quaternion.Euler(0f,0f,dx<0?24f:-24f); }
   Cyl("CamelHalter",new Vector3(0,-0.05f,0.42f),0.52f,0.14f,Red,head.transform);
   Sph("CamelBell",new Vector3(0,-0.5f,0.35f),Vector3.one*0.2f,Gold,head.transform);
   // legs: hip pivot -> upper, knee pivot -> lower + foot (animated on hero)
   foreach(var (lx,lz) in new[]{(-0.38f,0.82f),(0.38f,0.82f),(-0.38f,-0.85f),(0.38f,-0.85f)}){
     var hip=new GameObject("CamelLeg"); hip.transform.SetParent(t,false);
     hip.transform.localPosition=new Vector3(lx,1.55f,lz);
     Beam("LegUpper",Vector3.zero,new Vector3(0,-0.78f,0.06f),0.44f,CamelC,hip.transform);
     var knee=new GameObject("CamelKnee"); knee.transform.SetParent(hip.transform,false);
     knee.transform.localPosition=new Vector3(0,-0.78f,0.06f);
     Beam("LegLower",Vector3.zero,new Vector3(0,-0.72f,-0.03f),0.32f,CamelD,knee.transform);
     Box("CamelFoot",new Vector3(0,-0.76f,0.08f),new Vector3(0.34f,0.14f,0.5f),CamelD,knee.transform);
     if(hero){ camelLegs.Add(hip.transform); camelKnees.Add(knee.transform); } }
   Beam("CamelTail",new Vector3(0,2f,-1.28f),new Vector3(0,1.05f,-1.55f),0.13f,CamelD,t);
   Sph("TailTuft",new Vector3(0,0.95f,-1.58f),Vector3.one*0.28f,WoodD,t);
   Camels++;
   if(hero){ camel=t; camelNeck=neck.transform; camelHead=head.transform; }
   return t; }
  void BuildCamels(){
   BuildCamel(CamelStation,25f,true);
   BuildCamel(CamelStation+new Vector3(-3.4f,0f,2.8f),-35f,false);
   BuildCamel(CamelStation+new Vector3(3.2f,0f,-3f),70f,false);
   BuildCamel(new Vector3(-440f,0f,-216f),110f,false);
   // handler in galabeya + turban, leads the ride camel
   var h=new GameObject("CamelHandler"); h.transform.SetParent(root.transform,false);
   h.transform.position=CamelStation+new Vector3(1.8f,0.9f,1.6f);
   PedestrianVariants.Build(h);
   Cyl("HandlerTurban",new Vector3(0,1.02f,0),0.5f,0.34f,White,h.transform);
   handler=h.transform;
   // photo flash quad (hidden until a photo job)
   flash=Sph("PhotoFlash",PhotoPoint+new Vector3(0,2f,0),Vector3.one*0.1f,
     new Color(1f,0.98f,0.9f,0.85f),root.transform).transform;
   flash.gameObject.SetActive(false);
  }
  void BuildTourists(){
   (Vector3 a,Vector3 b)[] routes={
     (new Vector3(-434f,0,-140f),new Vector3(-434f,0,-188f)),
     (new Vector3(-430f,0,-150f),new Vector3(-430f,0,-205f)),
     (new Vector3(-448f,0,-120f),new Vector3(-428f,0,-120f)),
     (new Vector3(-426f,0,-132f),new Vector3(-426f,0,-176f)),
     (new Vector3(-438f,0,-228f),new Vector3(-438f,0,-196f)),
     (new Vector3(-416f,0,-142f),new Vector3(-416f,0,-170f)),
     (new Vector3(-444f,0,-158f),new Vector3(-444f,0,-120f)),
     (new Vector3(-432f,0,-118f),new Vector3(-452f,0,-118f)) };
   var rngState=Random.state; Random.InitState(259);
   for(int i=0;i<routes.Length;i++){
     var go=new GameObject("Tourist"+i); go.transform.SetParent(root.transform,false);
     go.transform.position=routes[i].a+Vector3.up*0.9f;
     PedestrianVariants.Build(go);
     // sun hat + camera on a strap
     Cyl("TouristHat",new Vector3(0,0.98f,0),0.62f,0.09f,
       i%2==0?Cream:Gold,go.transform);
     Cyl("TouristHatTop",new Vector3(0,1.1f,0),0.4f,0.22f,
       i%2==0?Cream:Gold,go.transform);
     Box("TouristCamera",new Vector3(0,0.32f,0.3f),new Vector3(0.3f,0.2f,0.14f),
       Navy,go.transform);
     walkers.Add(new Walker{t=go.transform,a=routes[i].a,b=routes[i].b,
       ph=i*0.41f,sp=0.022f+(i%4)*0.004f});
     Tourists++; }
   // posing group at the photo point (arms up, facing the sphinx)
   for(int i=0;i<3;i++){
     var go=new GameObject("PhotoTourist"+i); go.transform.SetParent(root.transform,false);
     go.transform.position=PhotoPoint+new Vector3(1.6f,0.9f,-1.6f+i*1.6f);
     go.transform.rotation=Quaternion.Euler(0f,-90f,0f);
     PedestrianVariants.Build(go);
     Cyl("TouristHat",new Vector3(0,0.98f,0),0.62f,0.09f,AwningCols[i],go.transform);
     Tourists++; }
   Random.state=rngState;
  }
  // ---------- interactions / jobs ----------
  void Toast(string s){ if(UI.Toast.I)UI.Toast.I.Show(s); }
  public bool StartCamelRide(){
   if(RidingCamel){ Toast("إنت راكب الجمل أصلاً 🐪"); return false; }
   if(player&&player.Riding){ Toast("انزل من الموتوسيكل الأول (F) 🏍️"); return false; }
   if(!EconomySystem.Spend(CamelFare)){
     Toast($"معكش {CamelFare} ج.م لركوب الجمل 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   RideState="boarding"; phaseT=0f; routeDist=0f; RideProgress=0f;
   if(player){ player.enabled=false; if(player.cc)player.cc.enabled=false; }
   if(hudStrip)hudStrip.SetActive(true);
   Toast($"جولة الجمل بدأت 🐪 -{CamelFare} ج.م — هنلف عند أبو الهول ونرجع");
   if(AudioManager.I)AudioManager.I.Cash(); return true; }
  public bool TakeTouristPhoto(){
   if(PhotoCooldown>0f){
     Toast($"السياح بيجهزوا للصورة الجاية 📸 استنى {(int)PhotoCooldown} ث");
     return false; }
   PhotoCooldown=75f; flashT=0.35f;
   if(flash){ flash.gameObject.SetActive(true);
     flash.position=PhotoPoint+new Vector3(0,2.1f,0);
     flash.localScale=Vector3.one*2.6f; }
   var d=SaveSystem.Data; d.money+=PhotoPay; d.photoJobs++;
   d.pyramidEarned+=PhotoPay; d.xp+=8; SaveSystem.Save();
   Toast($"صورة حلوة عند أبو الهول! 📸 +{PhotoPay} ج.م");
   if(AudioManager.I)AudioManager.I.Cash(); return true; }
  public bool BuySouvenir(){
   if(!EconomySystem.Spend(SouvenirPrice)){
     Toast($"معكش {SouvenirPrice} ج.م للتذكار 😅");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
   var d=SaveSystem.Data; d.souvenirs++; SaveSystem.Save();
   Toast($"اشتريت هرم صغير 🔺 عندك {d.souvenirs} تذكار من الهضبة");
   if(AudioManager.I)AudioManager.I.Cash(); return true; }
  void BuildHud(){
   Canvas rootCanvas=null;
   foreach(var cv in FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))
     if(cv.name=="Canvas"){ rootCanvas=cv; break; }
   if(!rootCanvas) return;
   hudStrip=new GameObject("PyramidHudStrip");
   hudStrip.transform.SetParent(rootCanvas.transform,false);
   var rt=hudStrip.AddComponent<RectTransform>();
   rt.anchorMin=rt.anchorMax=new Vector2(.5f,1f); rt.pivot=new Vector2(.5f,1f);
   rt.anchoredPosition=new Vector2(0,-148); rt.sizeDelta=new Vector2(700,52);
   var img=hudStrip.AddComponent<Image>(); img.sprite=Bootstrap.RoundedSprite;
   img.type=Image.Type.Sliced; img.color=new Color(.05f,.09f,.19f,.93f);
   img.raycastTarget=false;
   hudText=Bootstrap.Txt(hudStrip.transform,"",24,new Vector2(.5f,.5f),Vector2.zero,Cream);
   hudText.rectTransform.sizeDelta=new Vector2(680,48); hudText.raycastTarget=false;
   hudText.horizontalOverflow=HorizontalWrapMode.Wrap;
   hudText.resizeTextForBestFit=true; hudText.resizeTextMinSize=13; hudText.resizeTextMaxSize=24;
   hudStrip.SetActive(false);
  }
  // ---------- motion ----------
  static float Smooth(float u){ u=Mathf.Clamp01(u); return u*u*(3f-2f*u); }
  float RouteLength(){ float L=0f;
   for(int i=0;i<Route.Length-1;i++) L+=Vector3.Distance(Route[i],Route[i+1]);
   return L; }
  Vector3 RouteAt(float dist,out float headingDeg){
   float d=dist; headingDeg=0f;
   for(int i=0;i<Route.Length-1;i++){
     float seg=Vector3.Distance(Route[i],Route[i+1]);
     if(d<=seg){ Vector3 dir=(Route[i+1]-Route[i]).normalized;
       headingDeg=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;
       return Vector3.Lerp(Route[i],Route[i+1],seg>0?d/seg:0f); }
     d-=seg; }
   Vector3 last=(Route[Route.Length-1]-Route[Route.Length-2]).normalized;
   headingDeg=Mathf.Atan2(last.x,last.z)*Mathf.Rad2Deg;
   return Route[Route.Length-1]; }
  void PoseCamel(Vector3 p,float headingDeg,float gait){
   if(!camel) return;
   float bob=Mathf.Abs(Mathf.Sin(gait))*0.07f;
   camel.position=p+Vector3.up*bob;
   camel.rotation=Quaternion.Euler(0f,headingDeg,Mathf.Sin(gait)*1.6f);
   // pacing gait: same-side legs together (real camel walk)
   for(int i=0;i<camelLegs.Count;i++){
     float ph=gait+(i%2==0?0f:Mathf.PI);
     camelLegs[i].localRotation=Quaternion.Euler(Mathf.Sin(ph)*26f,0f,0f);
     if(i<camelKnees.Count)
       camelKnees[i].localRotation=Quaternion.Euler(
         Mathf.Max(0f,-Mathf.Sin(ph-0.7f))*34f,0f,0f); }
   if(camelNeck) camelNeck.localRotation=Quaternion.Euler(
     Mathf.Sin(gait*2f)*2.4f,Mathf.Sin(timeAcc*0.4f)*5f,0f);
   if(camelHead) camelHead.localRotation=Quaternion.Euler(
     Mathf.Sin(gait*2f+1f)*3f,Mathf.Sin(timeAcc*0.3f)*8f,0f);
   if(handler){ Vector3 fwd=Quaternion.Euler(0f,headingDeg,0f)*Vector3.forward;
     handler.position=p+fwd*3.1f+Vector3.up*(0.9f+Mathf.Abs(Mathf.Sin(gait*1.4f))*0.05f);
     handler.rotation=Quaternion.Euler(0f,headingDeg,0f); }
  }
  public void DebugTick(float dt){ Tick(dt); }
  void Tick(float dt){
   timeAcc+=dt;
   if(PhotoCooldown>0f) PhotoCooldown-=dt;
   if(flashT>0f){ flashT-=dt;
     if(flash){ float s=Mathf.Max(0.1f,flashT/0.35f)*2.6f;
       flash.localScale=Vector3.one*s;
       if(flashT<=0f) flash.gameObject.SetActive(false); } }
   visT-=dt;
   if(visT<=0f){ visT=0.25f;
     if(player&&!RidingCamel){
       bool on=Vector3.Distance(player.transform.position,Centre)<270f;
       if(on!=Visible) SetVisible(on); } }
   if(!Visible&&!RidingCamel) return;
   foreach(var w in walkers){ if(!w.t)continue;
     float u=Mathf.PingPong(timeAcc*w.sp+w.ph,1f);
     Vector3 p=Vector3.Lerp(w.a,w.b,u);
     float dir=Mathf.Cos((timeAcc*w.sp+w.ph)*Mathf.PI)>=0?1f:-1f;
     w.t.position=p+Vector3.up*(0.9f+Mathf.Abs(Mathf.Sin(timeAcc*6f+w.ph*9f))*0.05f);
     Vector3 look=(w.b-w.a)*dir; if(look.sqrMagnitude>0.01f)
       w.t.rotation=Quaternion.Slerp(w.t.rotation,
         Quaternion.LookRotation(look),dt*4f); }
   if(RideState=="idle"){
     // idle camel: gentle head sway at the station
     if(camelNeck) camelNeck.localRotation=Quaternion.Euler(0f,
       Mathf.Sin(timeAcc*0.35f)*7f,0f);
     if(camelHead) camelHead.localRotation=Quaternion.Euler(
       Mathf.Sin(timeAcc*0.5f)*4f,Mathf.Sin(timeAcc*0.27f)*10f,0f);
     return; }
   phaseT+=dt;
   float total=RouteLength();
   if(RideState=="boarding"){
     Vector3 seat=CamelStation+Vector3.up*2.5f;
     if(player) player.transform.position=Vector3.Lerp(
       CamelStation+new Vector3(2.5f,0.9f,0f),seat,Smooth(phaseT/1.4f));
     PoseCamel(CamelStation,25f,0f);
     if(phaseT>=1.8f){ RideState="riding"; phaseT=0f;
       Toast("يلا بينا 🐪 أبو الهول على شمالك، صوّر براحتك 📸"); }
   } else if(RideState=="riding"){
     routeDist+=2.25f*dt; RideProgress=Mathf.Clamp01(routeDist/total);
     Vector3 p=RouteAt(routeDist,out float heading);
     float gait=routeDist*2.6f;
     PoseCamel(p,heading,gait);
     if(player){ player.transform.position=p+Vector3.up*(2.5f
         +Mathf.Abs(Mathf.Sin(gait))*0.07f);
       player.transform.rotation=Quaternion.Euler(0f,heading,0f); }
     if(hudText) hudText.text=UI.ArabicShaper.Shape(
       $"🐪 جولة الجمل عند الأهرامات • {(int)(RideProgress*100f)}٪");
     if(routeDist>=total){ RideState="arriving"; phaseT=0f;
       Toast("رجعنا المحطة 🐪 نورت الهضبة يا كابتن"); }
   } else if(RideState=="arriving"){
     PoseCamel(CamelStation,25f,0f);
     if(player) player.transform.position=Vector3.Lerp(
       CamelStation+Vector3.up*2.5f,
       CamelStation+new Vector3(2.5f,0.9f,0f),Smooth(phaseT/1.4f));
     if(phaseT>=1.8f){ RideState="idle"; RideProgress=0f;
       var d=SaveSystem.Data; d.camelRides++; d.xp+=10;
       d.stamina=Mathf.Min(100f,d.stamina+20f); SaveSystem.Save();
       if(hudStrip)hudStrip.SetActive(false);
       if(player){ player.enabled=true; if(player.cc)player.cc.enabled=true;
         if(player.Rig)player.Rig.Snap(); } }
   }
  }
  void Update(){ Tick(Time.deltaTime); }
  // side/orbit camera while riding (same idea as the felucca)
  void LateUpdate(){
   if(!RidingCamel||!camel) return;
   var cam=Camera.main; if(!cam) return;
   Vector3 bp=camel.position;
   float a=timeAcc*0.14f;
   Vector3 eye=bp+new Vector3(Mathf.Sin(a)*15f,5.5f,Mathf.Cos(a)*15f);
   cam.transform.position=Vector3.Distance(cam.transform.position,eye)>45f?eye
     :Vector3.Lerp(cam.transform.position,eye,0.05f);
   cam.transform.rotation=Quaternion.LookRotation(
     bp+Vector3.up*2.4f-cam.transform.position);
   cam.fieldOfView=55f; }
 }
}
