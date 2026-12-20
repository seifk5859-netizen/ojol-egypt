
using System.Collections.Generic; using UnityEngine; using OjolEgypt.Systems; using OjolEgypt.UI;
namespace OjolEgypt.City {
 // Expanded procedural Egyptian city: 4 districts (shaabi / market / riverside / new),
 // market street with stalls, alleys, props, enterable place markers, chunked for culling.
 // Phase 6A art polish: two decorated faces per building (windows/shutters/balconies/
 // laundry/AC), parapet roofs with tanks/dishes/pigeon coops/solar panels, striped
 // awnings, fictional Arabic shop signage (TextMesh, 2 per block), street props
 // (utility poles+wires, gas cylinders, dumpsters, bus stops, palms), crosswalks,
 // and a full traffic-light grid traffic actually obeys (see TrafficLights below).
 // Performance: every colour comes from a small shared palette (no per-box random
 // colours -> no material explosion), static meshes are combined per chunk by
 // material and the source objects destroyed, roads combine into one root, and
 // traffic-light groups join the chunk list so ChunkCuller distance-culls them.
 public class CityGenerator : MonoBehaviour {
  public int blocksX=8, blocksZ=8; public float blockSize=64f, roadWidth=14f; public int seed=1407;
  public List<Transform> chunks=new List<Transform>();
  static readonly Dictionary<Color,Material> Mats=new Dictionary<Color,Material>();
  static Material Mat(Color c){ if(!Mats.TryGetValue(c,out var m)){
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard")); m.color=c; Mats[c]=m; } return m; }
  static readonly Color[][] DistrictFacade={
   new[]{new Color(.85f,.72f,.55f),new Color(.78f,.62f,.45f),new Color(.72f,.55f,.42f),new Color(.80f,.66f,.50f)}, // shaabi brick/sand
   new[]{new Color(.90f,.76f,.60f),new Color(.88f,.80f,.66f),new Color(.95f,.85f,.70f),new Color(.86f,.72f,.58f)}, // market warm
   new[]{new Color(.80f,.85f,.82f),new Color(.72f,.80f,.78f),new Color(.85f,.88f,.80f),new Color(.76f,.82f,.84f)}, // riverside pale
   new[]{new Color(.82f,.82f,.85f),new Color(.75f,.78f,.85f),new Color(.88f,.85f,.80f),new Color(.79f,.83f,.80f)}}; // new blocks
  static readonly Color[] ShopSign={ Color.red,new Color(0,.55f,.25f),new Color(.1f,.3f,.8f),
   new Color(.95f,.6f,0),new Color(.55f,0,.7f),new Color(0,.65f,.7f),new Color(.9f,.2f,.5f),new Color(.75f,.15f,.1f) };
  // Quantized palettes: shared materials keep CombineChunk groups (draw calls) low.
  static readonly Color[] Cloth={ new Color(.9f,.3f,.3f),new Color(.3f,.5f,.9f),new Color(.95f,.85f,.3f),
   new Color(.4f,.8f,.4f),Color.white,new Color(.9f,.55f,.8f),new Color(.5f,.35f,.8f),new Color(.95f,.6f,.25f) };
  static readonly Color[] Goods={ new Color(.9f,.25f,.15f),new Color(.95f,.6f,.1f),new Color(.35f,.7f,.25f),
   new Color(.95f,.85f,.3f),new Color(.6f,.3f,.15f),new Color(.85f,.75f,.55f) };
  static readonly Color[] Glass={ new Color(.12f,.16f,.22f),new Color(.16f,.22f,.28f),
   new Color(.98f,.78f,.42f),new Color(.20f,.30f,.34f) }; // 3rd = lit window
  static readonly Color[] Shutter={ new Color(.25f,.45f,.35f),new Color(.45f,.32f,.20f),new Color(.35f,.45f,.55f) };
  static readonly string[] ShopNames={ "كشري الحارة","قهوة النيل","صيدلية الشفا","فرن بلدي","بقالة الأمين",
   "حلاق الشباب","مكتبة النور","ورشة الأمل","عصير قصب","محل موبايلات","خضار وفاكهة","جزارة البلد",
   "مطعم البرنس","كبابجي الحاتي","حلواني السعادة","محل هدوم","أدوات منزلية","سمكري السيارات" };
  static Font signFont; static bool signFontTried;
  static Font SignFont{ get{ if(!signFontTried){ signFontTried=true;
    signFont=Resources.Load<Font>("Fonts/OjolArabicUI-Bold")??Resources.Load<Font>("Fonts/NotoSansArabic-Bold"); }
   return signFont; } }
  public Transform player;
  Transform roadsRoot;
  void Start(){ Debug.Log("CITY start"); Generate(); Debug.Log("CITY done chunks="+chunks.Count); }
  public void Generate(){
   var rng=new System.Random(seed);
   float pitch=blockSize+roadWidth, totalX=blocksX*pitch, totalZ=blocksZ*pitch;
   roadsRoot=new GameObject("Roads").transform; roadsRoot.SetParent(transform,false);
   Box("Ground",new Vector3(0,-0.55f,0),new Vector3(totalX+120,1,totalZ+120),new Color(.45f,.42f,.38f),roadsRoot,true);
   for(int x=0;x<=blocksX;x++) Road(new Vector3(-totalX/2+x*pitch,0.01f,0),new Vector3(roadWidth,0.04f,totalZ));
   for(int z=0;z<=blocksZ;z++) Road(new Vector3(0,0.02f,-totalZ/2+z*pitch),new Vector3(totalX,0.04f,roadWidth));
   Crosswalks(pitch,totalX,totalZ);
   for(int bx=0;bx<blocksX;bx++) for(int bz=0;bz<blocksZ;bz++){
    float cx=-totalX/2+bx*pitch+blockSize/2+roadWidth/2;
    float cz=-totalZ/2+bz*pitch+blockSize/2+roadWidth/2;
    int district=(bx>=blocksX/2?1:0)+(bz>=blocksZ/2?2:0); if(bx==blocksX/2) district=1; // market column
    var chunk=new GameObject($"Chunk_{bx}_{bz}"); chunk.transform.SetParent(transform,false);
    chunk.transform.position=new Vector3(cx,0,cz); chunks.Add(chunk.transform);
    if(bx==blocksX/2) MarketStreet(chunk.transform,rng);
    else Block(chunk.transform,district,rng);
   }
   Places(rng);
   TrafficLightGrid(pitch,totalX,totalZ);
   CombineChunk(roadsRoot,false); // flat ground/roads cast no shadows
   foreach(var chunk in chunks) CombineChunk(chunk);
  }

  // ---- buildings -----------------------------------------------------------
  void Block(Transform parent,int district,System.Random rng){
   int signBudget=2; // real Arabic text signs per block; the rest get striped boards
   for(int i=0;i<2;i++) for(int j=0;j<2;j++){
    float w=20f+(float)rng.NextDouble()*8f, d=20f+(float)rng.NextDouble()*8f;
    int floors=district==3?5+rng.Next(0,7):3+rng.Next(0,6);
    float x=(i-0.5f)*30f, z=(j-0.5f)*30f;
    bool sign=signBudget>0&&rng.NextDouble()<0.75; if(sign) signBudget--;
    Building(parent,district,rng,x,z,w,d,floors,i==0?-1:1,j==0?-1:1,sign);
   }
   StreetProps(parent,district,rng);
  }
  // One building: shop ground floor + decorated front (nz) and side (nx) faces,
  // parapet roof with district-flavoured clutter. All boxes, palette colours.
  void Building(Transform parent,int district,System.Random rng,float x,float z,
                float w,float d,int floors,int nx,int nz,bool textSign){
   var facades=DistrictFacade[district];
   float h=floors*3.1f; Color body=facades[rng.Next(facades.Length)];
   Color signC=ShopSign[rng.Next(ShopSign.Length)];
   Box("Building",new Vector3(x,h/2,z),new Vector3(w,h,d),body,parent,true);
   Box("Plinth",new Vector3(x,0.35f,z),new Vector3(w+0.3f,0.7f,d+0.3f),new Color(.42f,.38f,.34f),parent,false);
   Box("GroundBand",new Vector3(x,1.95f,z),new Vector3(w+0.24f,3.2f,d+0.24f),
       district==3?new Color(.55f,.58f,.62f):facades[rng.Next(facades.Length)],parent,false);
   Box("Cornice",new Vector3(x,h+0.12f,z),new Vector3(w+0.7f,0.28f,d+0.7f),new Color(.88f,.82f,.72f),parent,false);
   Roof(parent,district,rng,x,z,w,d,h);
   float fz=z+nz*(d/2f), fx=x+nx*(w/2f);
   // ground-floor shop on the front face (some shuttered/closed)
   bool closed=rng.NextDouble()<0.18;
   Box("ShopFront",new Vector3(x,1.5f,fz+nz*0.16f),new Vector3(w*0.82f,3f,0.24f),
       closed?new Color(.55f,.57f,.60f):new Color(.18f,.24f,.28f),parent,false);
   if(closed) for(int s=0;s<4;s++)
     Box("ShutterLine",new Vector3(x,0.7f+s*0.65f,fz+nz*0.30f),new Vector3(w*0.82f,0.08f,0.05f),new Color(.42f,.44f,.47f),parent,false);
   else for(int m=0;m<5;m++)
     Box("Mullion",new Vector3(x-w*0.36f+m*w*0.18f,1.5f,fz+nz*0.30f),new Vector3(0.14f,3f,0.06f),new Color(.75f,.75f,.72f),parent,false);
   Box("ShopSign",new Vector3(x,3.75f,fz+nz*0.28f),new Vector3(w*0.92f,1.15f,0.42f),signC,parent,false);
   if(textSign) SignText(parent,ShopNames[rng.Next(ShopNames.Length)],
       new Vector3(x,3.75f,fz+nz*0.55f),nz<0?0f:180f,1.0f);
   else for(int s=0;s<3;s++) // fake lettering bars on non-text boards
     Box("SignBar",new Vector3(x-w*0.28f+s*w*0.28f,3.75f,fz+nz*0.52f),new Vector3(w*0.18f,0.42f,0.05f),Color.white,parent,false);
   // striped awning
   for(int s=0;s<6;s++) Box("Awning",new Vector3(x-w*0.42f+s*w*0.168f,2.95f,fz+nz*1.15f),
       new Vector3(w*0.168f,0.14f,2.1f),s%2==0?signC:Color.white,parent,false);
   Box("Step",new Vector3(x,0.09f,fz+nz*0.8f),new Vector3(w*0.5f,0.18f,1.2f),new Color(.6f,.57f,.52f),parent,false);
   if(rng.NextDouble()<0.5) // perpendicular blade sign
     Box("BladeSign",new Vector3(x+nx*w*0.44f,3.4f,fz+nz*1.1f),new Vector3(0.18f,1.7f,1.5f),
         ShopSign[rng.Next(ShopSign.Length)],parent,false);
   // residential entrance on the side face
   Box("Door",new Vector3(fx+nx*0.16f,1.25f,z),new Vector3(0.24f,2.5f,1.6f),new Color(.30f,.20f,.14f),parent,false);
   Box("DoorCanopy",new Vector3(fx+nx*0.8f,2.75f,z),new Vector3(1.6f,0.14f,2.4f),signC,parent,false);
   // upper floors: front balconies/windows, side windows
   for(int f=1;f<floors;f++){
    float y=f*3.1f;
    Box("Balcony",new Vector3(x,y+0.05f,fz+nz*0.75f),new Vector3(w*0.58f,0.24f,1.5f),new Color(.62f,.57f,.52f),parent,false);
    Box("Rail",new Vector3(x,y+0.62f,fz+nz*1.45f),new Vector3(w*0.58f,0.9f,0.1f),
        district==3?new Color(.35f,.55f,.58f):new Color(.48f,.44f,.40f),parent,false);
    for(int wn=0;wn<3;wn++){
     float wx=x-w/3f+wn*w/3f;
     Window(parent,rng,wx,y+1.65f,fz+nz*0.07f,true,nz,district);
     if(rng.NextDouble()<0.45) // shutters (شيش)
       Box("Shutter",new Vector3(wx+0.95f,y+1.65f,fz+nz*0.10f),new Vector3(0.55f,1.7f,0.08f),
           Shutter[rng.Next(Shutter.Length)],parent,false);
    }
    if(rng.NextDouble()<0.75) Box("AC",new Vector3(x+(float)(rng.NextDouble()-.5)*w*0.7f,y+0.75f,fz+nz*0.38f),
        new Vector3(1.1f,0.8f,0.55f),new Color(.85f,.85f,.85f),parent,false);
    if(district!=3&&rng.NextDouble()<0.55){ // laundry line over the balcony rail
     Box("Line",new Vector3(x,y+1.55f,fz+nz*1.5f),new Vector3(w*0.5f,0.05f,0.05f),new Color(.3f,.3f,.3f),parent,false);
     for(int c=0;c<2;c++) Box("Laundry",new Vector3(x-w*0.16f+c*w*0.3f,y+1.05f,fz+nz*1.52f),
        new Vector3(1.5f,1.0f,0.07f),Cloth[rng.Next(Cloth.Length)],parent,false);
    }
    if(rng.NextDouble()<0.3) Sph("Plant",new Vector3(x+w*0.24f,y+0.45f,fz+nz*1.1f),
        new Vector3(0.8f,0.65f,0.8f),new Color(.25f,.52f,.28f),parent);
    for(int wn=0;wn<2;wn++) // side-face windows (glass + sill only, cheap)
     Window(parent,rng,fx+nx*0.07f,y+1.65f,z-d/4f+wn*d/2f,false,nx,district);
    if(rng.NextDouble()<0.4) Box("AC",new Vector3(fx+nx*0.38f,y+0.75f,z+(float)(rng.NextDouble()-.5)*d*0.6f),
        new Vector3(0.55f,0.8f,1.1f),new Color(.85f,.85f,.85f),parent,false);
   }
  }
  void Window(Transform parent,System.Random rng,float x,float y,float z,bool front,int n,int district){
   Color glass=Glass[rng.NextDouble()<0.22?2:rng.Next(Glass.Length)];
   if(front){
    Box("WinFrame",new Vector3(x,y,z),new Vector3(1.65f,1.9f,0.1f),new Color(.82f,.78f,.70f),parent,false);
    Box("Window",new Vector3(x,y,z+n*0.06f),new Vector3(1.4f,1.65f,0.1f),glass,parent,false);
   } else {
    Box("Window",new Vector3(x,y,z),new Vector3(0.1f,1.65f,1.4f),glass,parent,false);
    Box("Sill",new Vector3(x+n*0.08f,y-0.92f,z),new Vector3(0.28f,0.12f,1.6f),new Color(.82f,.78f,.70f),parent,false);
   }
  }
  void Roof(Transform parent,int district,System.Random rng,float x,float z,float w,float d,float h){
   Box("RoofSlab",new Vector3(x,h+0.30f,z),new Vector3(w-0.4f,0.16f,d-0.4f),new Color(.48f,.44f,.40f),parent,false);
   // parapet
   Box("Parapet",new Vector3(x,h+0.62f,z-d/2f+0.15f),new Vector3(w,0.75f,0.3f),new Color(.78f,.70f,.60f),parent,false);
   Box("Parapet",new Vector3(x,h+0.62f,z+d/2f-0.15f),new Vector3(w,0.75f,0.3f),new Color(.78f,.70f,.60f),parent,false);
   Box("Parapet",new Vector3(x-w/2f+0.15f,h+0.62f,z),new Vector3(0.3f,0.75f,d),new Color(.78f,.70f,.60f),parent,false);
   Box("Parapet",new Vector3(x+w/2f-0.15f,h+0.62f,z),new Vector3(0.3f,0.75f,d),new Color(.78f,.70f,.60f),parent,false);
   // stairwell bulkhead + door
   Box("Bulkhead",new Vector3(x-w*0.28f,h+1.35f,z+d*0.22f),new Vector3(3.4f,2.2f,3.4f),new Color(.84f,.76f,.64f),parent,false);
   Box("BulkDoor",new Vector3(x-w*0.28f,h+1.1f,z+d*0.22f-1.76f),new Vector3(1.1f,1.9f,0.12f),new Color(.35f,.25f,.18f),parent,false);
   Cyl("Tank",new Vector3(x+w*0.27f,h+1.25f,z-d*0.2f),2.3f,1.9f,
       rng.NextDouble()<0.5?new Color(.16f,.16f,.19f):new Color(.20f,.35f,.65f),parent);
   if(rng.NextDouble()<0.6) Cyl("Tank",new Vector3(x+w*0.27f,h+1.0f,z+d*0.25f),1.7f,1.4f,new Color(.16f,.16f,.19f),parent);
   // satellite dish on a pole, tilted
   Box("DishPole",new Vector3(x-w*0.05f,h+0.9f,z-d*0.32f),new Vector3(0.12f,1.2f,0.12f),new Color(.4f,.4f,.42f),parent,false);
   var dish=Cyl("Dish",new Vector3(x-w*0.05f,h+1.65f,z-d*0.32f),1.5f,0.18f,new Color(.85f,.85f,.87f),parent);
   dish.transform.localRotation=Quaternion.Euler(48f,rng.Next(0,360),0f);
   if(district==0&&rng.NextDouble()<0.45){ // pigeon coop (برج حمام) in shaabi roofs
    Box("Coop",new Vector3(x+w*0.05f,h+1.5f,z+d*0.28f),new Vector3(2.6f,2.4f,2.6f),new Color(.58f,.44f,.30f),parent,false);
    Box("CoopRoof",new Vector3(x+w*0.05f,h+2.85f,z+d*0.28f),new Vector3(3.1f,0.18f,3.1f),new Color(.45f,.34f,.22f),parent,false);
    for(int s=0;s<3;s++) Box("CoopSlat",new Vector3(x+w*0.05f-0.8f+s*0.8f,h+1.6f,z+d*0.28f-1.36f),
        new Vector3(0.45f,1.1f,0.08f),new Color(.25f,.18f,.12f),parent,false);
   }
   if(district==3&&rng.NextDouble()<0.6){ // solar water heater panel, new blocks
    var panel=Box("Solar",new Vector3(x+w*0.02f,h+1.05f,z+d*0.3f),new Vector3(3.2f,0.14f,2.2f),
        new Color(.10f,.18f,.32f),parent,false);
    panel.transform.localRotation=Quaternion.Euler(-24f,0f,0f);
   }
   if(rng.NextDouble()<0.5) Box("RoofAC",new Vector3(x-w*0.32f,h+0.75f,z-d*0.3f),
       new Vector3(1.2f,0.85f,0.9f),new Color(.85f,.85f,.85f),parent,false);
   Box("Pipe",new Vector3(x+w/2f-0.35f,h/2f,z-d/2f-0.18f),new Vector3(0.18f,h,0.18f),new Color(.55f,.52f,.48f),parent,false);
  }
  // Fictional Arabic signage: shaped text on the sign board. One draw call each,
  // parented to the chunk so distance culling applies.
  static void SignText(Transform parent,string text,Vector3 pos,float rotY,float height){
   if(!SignFont) return;
   var go=new GameObject("SignText"); go.transform.SetParent(parent,false);
   go.transform.localPosition=pos; go.transform.localRotation=Quaternion.Euler(0f,rotY,0f);
   var tm=go.AddComponent<TextMesh>(); tm.font=SignFont; tm.text=ArabicShaper.Shape(text);
   tm.fontSize=64; tm.characterSize=height*10f/64f; tm.anchor=TextAnchor.MiddleCenter;
   tm.alignment=TextAlignment.Center; tm.color=new Color(1f,.96f,.85f);
   var r=go.GetComponent<Renderer>(); r.sharedMaterial=SignFont.material;
   r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  }

  // ---- street props ----------------------------------------------------------
  void StreetProps(Transform parent,int district,System.Random rng){
   float e=blockSize/2f;
   for(int p=0;p<4;p++){ // lamp posts on the block edges
    float x=(p%2==0?-1:1)*(e-1.5f), z=(p<2?-1:1)*(e-1.5f);
    Box("LampPost",new Vector3(x,3f,z),new Vector3(0.25f,6f,0.25f),new Color(.3f,.3f,.32f),parent,false);
    Box("LampArm",new Vector3(x-Mathf.Sign(x)*0.8f,6.05f,z),new Vector3(1.8f,0.16f,0.16f),new Color(.3f,.3f,.32f),parent,false);
    Box("LampHead",new Vector3(x-Mathf.Sign(x)*1.6f,5.95f,z),new Vector3(0.95f,0.22f,0.42f),new Color(1f,.9f,.6f),parent,false);
   }
   // utility poles + wires along one edge (iconic shaabi skyline)
   if(district!=3){
    float wz=(rng.NextDouble()<0.5?-1:1)*(e-0.8f);
    foreach(float px in new[]{-e+2f,0f,e-2f}){
     Box("Pole",new Vector3(px,3.8f,wz),new Vector3(0.3f,7.6f,0.3f),new Color(.38f,.30f,.22f),parent,false);
     Box("Crossarm",new Vector3(px,7.2f,wz),new Vector3(0.16f,0.16f,2.2f),new Color(.38f,.30f,.22f),parent,false);
    }
    foreach(float off in new[]{-0.9f,0f,0.9f})
     Box("Wire",new Vector3(0,7.25f,wz+off),new Vector3(blockSize-2f,0.05f,0.05f),new Color(.12f,.12f,.12f),parent,false);
   }
   // crates / barrels / gas cylinders / dumpster near the shops
   for(int c=0;c<3;c++) Box("Crate",new Vector3((float)(rng.NextDouble()-.5)*10f,0.5f+c*0.02f,
       (rng.NextDouble()<0.5?-1:1)*(e-3.5f)),Vector3.one*(0.9f+(float)rng.NextDouble()*0.5f),
       new Color(.55f,.4f,.25f),parent,false);
   for(int b=0;b<2;b++) Cyl("Barrel",new Vector3((float)(rng.NextDouble()-.5)*blockSize*0.8f,0.55f,
       (rng.NextDouble()<0.5?-1:1)*(e-2.6f)),0.75f,1.1f,
       b==0?new Color(.25f,.4f,.65f):new Color(.6f,.25f,.18f),parent);
   for(int g=0;g<3;g++) Cyl("GasBottle",new Vector3(-e+3f+g*0.85f,0.62f,e-3f),0.62f,1.25f,
       new Color(.85f,.45f,.12f),parent); // أنابيب بوتاجاز
   Box("Dumpster",new Vector3(e-3.2f,0.75f,-e+2.8f),new Vector3(2.6f,1.5f,1.4f),new Color(.22f,.42f,.28f),parent,true);
   Box("DumpsterLid",new Vector3(e-3.2f,1.56f,-e+2.8f),new Vector3(2.7f,0.14f,1.5f),new Color(.18f,.34f,.23f),parent,false);
   Box("Bench",new Vector3(0,0.5f,-e+1.6f),new Vector3(2.6f,0.16f,0.7f),new Color(.5f,.36f,.22f),parent,false);
   Box("BenchLeg",new Vector3(-1.1f,0.25f,-e+1.6f),new Vector3(0.16f,0.5f,0.6f),new Color(.35f,.35f,.37f),parent,false);
   Box("BenchLeg",new Vector3(1.1f,0.25f,-e+1.6f),new Vector3(0.16f,0.5f,0.6f),new Color(.35f,.35f,.37f),parent,false);
   if(rng.NextDouble()<0.35){ // bus stop shelter + sign
    float bx=(float)(rng.NextDouble()-.5)*30f;
    foreach(float s in new[]{-2.2f,2.2f})
     Box("BusPost",new Vector3(bx+s,1.4f,e-1.8f),new Vector3(0.16f,2.8f,0.16f),new Color(.3f,.3f,.32f),parent,false);
    Box("BusRoof",new Vector3(bx,2.9f,e-1.8f),new Vector3(5.4f,0.14f,1.9f),new Color(.15f,.4f,.7f),parent,false);
    Box("BusBench",new Vector3(bx,0.55f,e-2.2f),new Vector3(4.4f,0.14f,0.55f),new Color(.5f,.36f,.22f),parent,false);
    Box("BusSign",new Vector3(bx+3.2f,2.5f,e-1.2f),new Vector3(0.9f,1.1f,0.1f),new Color(.15f,.4f,.7f),parent,false);
   }
   // trees: palms on the riverside, leafy elsewhere; planters with shrubs
   for(int t=0;t<2;t++){ float x=(t==0?-1:1)*(e-2f), z=(t==0?1:-1)*(e-2f);
    if(district==2) Palm(parent,rng,x,z);
    else { Box("Trunk",new Vector3(x,1.5f,z),new Vector3(0.4f,3f,0.4f),new Color(.4f,.28f,.18f),parent,false);
     Sph("Tree",new Vector3(x,4.2f,z),new Vector3(3.4f,2.8f,3.4f),new Color(.22f,.5f,.25f),parent);
     Sph("Tree",new Vector3(x+0.9f,3.5f,z+0.5f),new Vector3(2.2f,1.9f,2.2f),new Color(.28f,.55f,.28f),parent); }
   }
   for(int p=0;p<2;p++){ float x=(p==0?-1:1)*10f;
    Box("Planter",new Vector3(x,0.35f,e-1.7f),new Vector3(1.8f,0.7f,0.9f),new Color(.62f,.45f,.35f),parent,false);
    Sph("Shrub",new Vector3(x,0.95f,e-1.7f),new Vector3(1.6f,0.8f,0.8f),new Color(.28f,.55f,.28f),parent); }
  }
  void Palm(Transform parent,System.Random rng,float x,float z){
   float lean=(float)(rng.NextDouble()-.5)*0.35f;
   for(int s=0;s<4;s++) Box("PalmTrunk",new Vector3(x+lean*s*s*0.4f,0.9f+s*1.7f,z),
       new Vector3(0.42f,1.8f,0.42f),new Color(.52f,.40f,.28f),parent,false);
   float tx=x+lean*3.6f;
   for(int f=0;f<7;f++){ float a=f/7f*Mathf.PI*2f;
    var frond=Box("Frond",new Vector3(tx+Mathf.Cos(a)*1.7f,7.3f,z+Mathf.Sin(a)*1.7f),
        new Vector3(3.6f,0.1f,0.55f),new Color(.25f,.55f,.30f),parent,false);
    frond.transform.localRotation=Quaternion.Euler(0f,-a*Mathf.Rad2Deg,18f); }
   Sph("Dates",new Vector3(tx,6.7f,z),new Vector3(0.7f,0.9f,0.7f),new Color(.85f,.55f,.15f),parent);
  }

  void MarketStreet(Transform parent,System.Random rng){
   // rows of stalls with coloured canopies/umbrellas + goods along a pedestrian lane
   for(int s=0;s<10;s++){ float z=-blockSize/2+4f+s*6.2f;
    foreach(float side in new[]{-9f,9f}){
     Box("Stall",new Vector3(side,1.1f,z),new Vector3(4.5f,2.2f,3.5f),new Color(.6f,.45f,.3f),parent,true);
     if(rng.NextDouble()<0.4){ // market umbrella
      Box("UmbPole",new Vector3(side,2.2f,z),new Vector3(0.14f,2.6f,0.14f),new Color(.4f,.3f,.2f),parent,false);
      Cyl("Umbrella",new Vector3(side,3.55f,z),5.6f,0.35f,ShopSign[rng.Next(ShopSign.Length)],parent);
     } else Box("Canopy",new Vector3(side,2.9f,z),new Vector3(5.2f,0.18f,4.2f),
         ShopSign[rng.Next(ShopSign.Length)],parent,false);
     for(int c=0;c<3;c++) Box("Goods",new Vector3(side+(c-1)*1.4f,2.35f,z),new Vector3(1.1f,0.35f,2.6f),
       Goods[rng.Next(Goods.Length)],parent,false);
     Box("Crate",new Vector3(side-Mathf.Sign(side)*3.1f,0.45f,z+1.2f),Vector3.one*0.9f,
         new Color(.55f,.4f,.25f),parent,false);
    } }
   // string lights + banner flags across the lane
   for(int s=0;s<4;s++){ float z=-blockSize/2+8f+s*16f;
    Box("StringWire",new Vector3(0,5.4f,z),new Vector3(19f,0.05f,0.05f),new Color(.12f,.12f,.12f),parent,false);
    for(int b=0;b<7;b++) Sph("Bulb",new Vector3(-8.4f+b*2.8f,5.15f,z),Vector3.one*0.34f,
        Cloth[b%Cloth.Length],parent);
    for(int f=0;f<5;f++){ var flag=Box("Flag",new Vector3(-6f+f*3f,4.75f,z+4f),
        new Vector3(0.9f,1.1f,0.06f),Cloth[(f+s)%Cloth.Length],parent,false);
     flag.transform.localRotation=Quaternion.Euler(0f,0f,12f); }
   }
   for(int i=0;i<2;i++) for(int j=0;j<2;j++){
    float x=(i-0.5f)*44f,z=(j-0.5f)*44f;
    Building(parent,1,rng,x,z,16f,16f,4+rng.Next(0,4),i==0?-1:1,j==0?-1:1,i==j);
   }
   StreetProps(parent,1,rng);
  }

  // ---- traffic lights ---------------------------------------------------------
  // One group per intersection, added to `chunks` so ChunkCuller culls it by
  // distance. Poles/heads/dim lamps combine into a few meshes; the single lit
  // lamp per head stays dynamic with a shared emissive material swapped by one
  // TrafficLightRig updater (no per-lamp Update, 2 dynamic draws per visible
  // intersection). Corners avoid (+8.5,+8.5), where PoliceSystem puts its lamps.
  void TrafficLightGrid(float pitch,float totalX,float totalZ){
   var rig=new GameObject("TrafficLights").AddComponent<TrafficLightRig>();
   for(int ix=0;ix<=blocksX;ix++) for(int iz=0;iz<=blocksZ;iz++){
    var center=new Vector3(-totalX/2+ix*pitch,0,-totalZ/2+iz*pitch);
    var group=new GameObject($"Lights_{ix}_{iz}"); group.transform.SetParent(transform,false);
    group.transform.position=center; chunks.Add(group.transform);
    LightPole(group.transform,center,new Vector3(8.6f,0,-8.6f),true,rig);   // NS axis
    LightPole(group.transform,center,new Vector3(-8.6f,0,8.6f),false,rig);  // EW axis
   }
  }
  void LightPole(Transform group,Vector3 center,Vector3 corner,bool ns,TrafficLightRig rig){
   var statik=new GameObject("Static"); statik.transform.SetParent(group,false);
   Box("LightPole",corner+new Vector3(0,2.7f,0),new Vector3(0.26f,5.4f,0.26f),new Color(.25f,.25f,.28f),statik.transform,false);
   Vector3 toCenter=-corner.normalized; toCenter.y=0;
   var arm=Box("LightArm",corner+toCenter*1.9f+new Vector3(0,5.35f,0),new Vector3(4.2f,0.18f,0.18f),
       new Color(.25f,.25f,.28f),statik.transform,false);
   arm.transform.localRotation=Quaternion.Euler(0f,Mathf.Atan2(-toCenter.z,toCenter.x)*Mathf.Rad2Deg,0f);
   Vector3 head=corner+toCenter*3.6f+new Vector3(0,4.75f,0);
   Box("LightHead",head,new Vector3(0.62f,1.5f,0.62f),Color.black,statik.transform,false);
   Box("LightVisor",head+new Vector3(0,0.82f,0),new Vector3(0.8f,0.14f,0.8f),Color.black,statik.transform,false);
   foreach(float dy in new[]{0.48f,0f,-0.48f}) // dim lamp sockets (combined)
    Sph("LampSocket",head+new Vector3(0,dy,0),Vector3.one*0.4f,new Color(.16f,.16f,.16f),statik.transform);
   Box("PedSignal",corner+new Vector3(0,2.6f,0),new Vector3(0.5f,0.7f,0.3f),Color.black,statik.transform,false);
   var lamp=Sph("Lamp",head+new Vector3(0,0.48f,0),Vector3.one*0.44f,new Color(1f,.15f,.1f),group);
   rig.Register(lamp.GetComponent<Renderer>(),center,ns,head);
  }

  // Merge a root's static meshes by shared material: thousands of boxes ->
  // a few dozen draw calls. Source objects without colliders are destroyed;
  // collider carriers keep their collider with the renderer disabled.
  static void CombineChunk(Transform chunk,bool castShadow=true){
   var groups=new Dictionary<Material,List<CombineInstance>>();
   var sources=new List<MeshFilter>();
   foreach(var mf in chunk.GetComponentsInChildren<MeshFilter>()){
    var r=mf.GetComponent<Renderer>(); if(!r||!mf.sharedMesh||!r.enabled) continue;
    if(mf.name=="Lamp") continue; // dynamic traffic lamp, material swapped at runtime
    if(!groups.TryGetValue(r.sharedMaterial,out var list)) groups[r.sharedMaterial]=list=new List<CombineInstance>();
    list.Add(new CombineInstance{mesh=mf.sharedMesh,transform=chunk.worldToLocalMatrix*mf.transform.localToWorldMatrix});
    sources.Add(mf);
   }
   foreach(var kv in groups){
    var go=new GameObject("Combined"); go.transform.SetParent(chunk,false);
    var mesh=new Mesh(); mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
    mesh.CombineMeshes(kv.Value.ToArray(),true,true);
    go.AddComponent<MeshFilter>().sharedMesh=mesh;
    var r=go.AddComponent<MeshRenderer>(); r.sharedMaterial=kv.Key;
    r.shadowCastingMode=castShadow?UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.Off;
   }
   foreach(var mf in sources){
    if(mf.GetComponent<Collider>()) mf.GetComponent<Renderer>().enabled=false;
    else Object.Destroy(mf.gameObject);
   }
  }
  void Places(System.Random rng){
   (string name,string svc,Vector3 pos,Color c)[] defs={
    ("بنزينة الحارة","fuel",new Vector3(24,0,-30),new Color(.9f,.5f,.1f)),
    ("ورشة عم حسن","repair",new Vector3(-30,0,24),new Color(.3f,.3f,.35f)),
    ("مطعم البرنس","food",new Vector3(30,0,30),new Color(.8f,.2f,.15f)),
    ("بيتك","rest",new Vector3(-24,0,-24),new Color(.2f,.6f,.3f)),
    ("محل هدوم","customize",new Vector3(46,0,-8),new Color(.6f,.2f,.7f)),
    ("سمسار البيوت","house",new Vector3(-46,0,-8),new Color(.15f,.4f,.8f))};
   foreach(var d in defs){
    var go=new GameObject("Place_"+d.svc); go.transform.SetParent(transform,false); go.transform.position=d.pos;
    Box("Kiosk",new Vector3(0,1.6f,0),new Vector3(5f,3.2f,4f),d.c,go.transform,true);
    Box("KioskRoof",new Vector3(0,3.35f,0),new Vector3(5.7f,0.28f,4.7f),new Color(.4f,.34f,.28f),go.transform,false);
    Box("KioskOpening",new Vector3(0,1.45f,-2.06f),new Vector3(3.6f,2.3f,0.18f),new Color(.15f,.18f,.20f),go.transform,false);
    Box("Sign",new Vector3(0,3.95f,-2.1f),new Vector3(5.4f,0.95f,0.3f),Color.white,go.transform,false);
    SignText(go.transform,d.name,new Vector3(0,3.95f,-2.32f),0f,0.62f);
    for(int s=0;s<5;s++) Box("Awning",new Vector3(-2f+s*1f,2.85f,-2.7f),new Vector3(1f,0.12f,1.3f),
        s%2==0?d.c:Color.white,go.transform,false);
    Box("Crate",new Vector3(3.1f,0.45f,-1.4f),Vector3.one*0.9f,new Color(.55f,.4f,.25f),go.transform,false);
    Cyl("Barrel",new Vector3(-3.1f,0.55f,-1.2f),0.75f,1.1f,new Color(.25f,.4f,.65f),go.transform);
    var ring=GameObject.CreatePrimitive(PrimitiveType.Cylinder); ring.name="Marker";
    ring.transform.SetParent(go.transform,false); ring.transform.localPosition=new Vector3(0,0.06f,-4.5f);
    ring.transform.localScale=new Vector3(4f,0.1f,4f); Object.Destroy(ring.GetComponent<Collider>());
    ring.GetComponent<Renderer>().sharedMaterial=Mat(new Color(1f,.8f,.15f));
    ring.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    var place=go.AddComponent<Place>(); place.placeName=d.name; place.service=d.svc; place.player=player;
    place.transform.position=d.pos+new Vector3(0,0,-4.5f); // trigger at marker... keep kiosk offset below
    go.transform.position=d.pos; // trigger checks Place transform = go; marker approx ok
   }
  }
  void Road(Vector3 pos,Vector3 size){
   Box("Road",pos,size,new Color(.16f,.16f,.17f),roadsRoot,false);
   bool vertical=size.z>size.x; int n=Mathf.FloorToInt((vertical?size.z:size.x)/8f);
   for(int i=0;i<n;i++){ Vector3 p=pos; if(vertical) p.z=-size.z/2+i*8f+4f; else p.x=-size.x/2+i*8f+4f;
    // skip dashes inside intersections (crosswalks live there)
    float along=vertical?p.z:p.x;
    if(Mathf.Abs(along/78f-Mathf.Round(along/78f))*78f<10f) continue;
    Box("Dash",p+Vector3.up*0.03f,vertical?new Vector3(0.35f,0.02f,3f):new Vector3(3f,0.02f,0.35f),new Color(.9f,.85f,.6f),roadsRoot,false); }
   // sidewalks both orientations, with a painted curb edge
   float hw=roadWidth/2f+1.5f;
   if(vertical){ Box("Walk",pos+new Vector3(-hw,0.06f,0),new Vector3(3f,0.12f,size.z),new Color(.55f,.52f,.48f),roadsRoot,false);
                 Box("Walk",pos+new Vector3(hw,0.06f,0),new Vector3(3f,0.12f,size.z),new Color(.55f,.52f,.48f),roadsRoot,false); }
   else { Box("Walk",pos+new Vector3(0,0.06f,-hw),new Vector3(size.x,0.12f,3f),new Color(.55f,.52f,.48f),roadsRoot,false);
          Box("Walk",pos+new Vector3(0,0.06f,hw),new Vector3(size.x,0.12f,3f),new Color(.55f,.52f,.48f),roadsRoot,false); }
  }
  // Zebra crossings + stop lines on all four arms of every intersection.
  // Combined into the roads root: ~20 boxes each, a handful of draw calls total.
  void Crosswalks(float pitch,float totalX,float totalZ){
   var white=new Color(.92f,.92f,.88f);
   for(int ix=0;ix<=blocksX;ix++) for(int iz=0;iz<=blocksZ;iz++){
    float cx=-totalX/2+ix*pitch, cz=-totalZ/2+iz*pitch;
    foreach(int s in new[]{-1,1}){
     for(int i=0;i<5;i++){ // stripes across the NS road (north/south arms)
      Box("Zebra",new Vector3(cx-5.2f+i*2.6f,0.045f,cz+s*9.6f),new Vector3(1.5f,0.03f,3.2f),white,roadsRoot,false);
      Box("Zebra",new Vector3(cx+s*9.6f,0.045f,cz-5.2f+i*2.6f),new Vector3(3.2f,0.03f,1.5f),white,roadsRoot,false);
     }
     // stop lines on the approach lane only (right-hand traffic, lane offset 3.2)
     Box("StopLine",new Vector3(cx-s*3.2f,0.045f,cz+s*11.6f),new Vector3(5.6f,0.03f,0.55f),white,roadsRoot,false);
     Box("StopLine",new Vector3(cx+s*11.6f,0.045f,cz+s*3.2f),new Vector3(0.55f,0.03f,5.6f),white,roadsRoot,false);
    }
    Cyl("Manhole",new Vector3(cx+2.5f,0.04f,cz-2.5f),1.1f,0.05f,new Color(.28f,.28f,.30f),roadsRoot);
   }
  }
  static GameObject Box(string name,Vector3 pos,Vector3 size,Color color,Transform parent,bool collide){
   var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name; go.transform.SetParent(parent,false);
   go.transform.localPosition=pos; go.transform.localScale=size;
   var r=go.GetComponent<Renderer>(); r.sharedMaterial=Mat(color);
   if(!collide){ r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; Object.Destroy(go.GetComponent<Collider>()); }
   return go;
  }
  static GameObject Cyl(string name,Vector3 pos,float diameter,float height,Color color,Transform parent){
   var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder); go.name=name;
   go.transform.SetParent(parent,false); go.transform.localPosition=pos;
   go.transform.localScale=new Vector3(diameter,height,diameter);
   var r=go.GetComponent<Renderer>(); r.sharedMaterial=Mat(color);
   r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   Object.Destroy(go.GetComponent<Collider>()); return go;
  }
  static GameObject Sph(string name,Vector3 pos,Vector3 scale,Color color,Transform parent){
   var go=GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name=name;
   go.transform.SetParent(parent,false); go.transform.localPosition=pos; go.transform.localScale=scale;
   var r=go.GetComponent<Renderer>(); r.sharedMaterial=Mat(color);
   r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   Object.Destroy(go.GetComponent<Collider>()); return go;
  }
 }

 // Shared traffic-light phase clock: 20s cycle, NS and EW axes alternate with
 // yellow + all-red clearance, desynced per intersection. TrafficAI reads the
 // same function, so the visible lamps and the stopping behaviour always agree.
 // (PoliceSystem keeps its own simpler red-phase for offences; untouched.)
 public static class TrafficLights {
  public enum State { Green, Yellow, Red }
  public const float Cycle=20f;
  public static State StateAt(Vector3 center,bool northSouth){
   int gx=Mathf.RoundToInt(center.x/78f), gz=Mathf.RoundToInt(center.z/78f);
   float offset=(((gx*3+gz*7)%4)+4)%4*5f;
   float t=Mathf.Repeat(Time.time+offset,Cycle);
   if(northSouth) return t<8f?State.Green:t<9.5f?State.Yellow:State.Red;
   return t>=10f&&t<18f?State.Green:t>=18f&&t<19.5f?State.Yellow:State.Red;
  }
 }
 // Swaps the shared emissive lamp materials + lamp height (red top, green
 // bottom) for every registered head, 5x/s. Culled groups skip rendering;
 // material state is still correct when they come back into range.
 public class TrafficLightRig : MonoBehaviour {
  struct Lamp { public Renderer rend; public Vector3 center, head; public bool ns; public TrafficLights.State last; }
  readonly List<Lamp> lamps=new List<Lamp>();
  Material redMat, yellowMat, greenMat; float timer;
  static Material LampMat(Color c){
   var m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
   m.color=c; m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",c*1.6f); return m; }
  void Awake(){ redMat=LampMat(new Color(1f,.15f,.1f)); yellowMat=LampMat(new Color(1f,.75f,.1f));
   greenMat=LampMat(new Color(.15f,.95f,.3f)); }
  public void Register(Renderer rend,Vector3 center,bool ns,Vector3 head)=>
   lamps.Add(new Lamp{rend=rend,center=center,ns=ns,head=head,last=(TrafficLights.State)(-1)});
  void Update(){
   timer-=Time.deltaTime; if(timer>0f) return; timer=0.2f;
   for(int i=0;i<lamps.Count;i++){ var l=lamps[i]; if(!l.rend) continue;
    var s=TrafficLights.StateAt(l.center,l.ns); if(s==l.last) continue;
    l.last=s; lamps[i]=l;
    l.rend.sharedMaterial=s==TrafficLights.State.Red?redMat:s==TrafficLights.State.Yellow?yellowMat:greenMat;
    float dy=s==TrafficLights.State.Red?0.48f:s==TrafficLights.State.Yellow?0f:-0.48f;
    l.rend.transform.localPosition=l.head+new Vector3(0,dy,0);
   }
  }
 }
}
