
using System.Collections.Generic; using UnityEngine; using OjolEgypt.Systems;
namespace OjolEgypt.City {
 // Expanded procedural Egyptian city: 4 districts (shaabi / market / riverside / new),
 // market street with stalls, alleys, props, enterable place markers, chunked for culling.
 // Shared materials + shadowless small props keep draw calls / GPU cost low on phones.
 public class CityGenerator : MonoBehaviour {
  public int blocksX=8, blocksZ=8; public float blockSize=64f, roadWidth=14f; public int seed=1407;
  public List<Transform> chunks=new List<Transform>();
  static readonly Dictionary<Color,Material> Mats=new Dictionary<Color,Material>();
  static Material Mat(Color c){ if(!Mats.TryGetValue(c,out var m)){
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard")); m.color=c; Mats[c]=m; } return m; }
  static readonly Color[][] DistrictFacade={
   new[]{new Color(.85f,.72f,.55f),new Color(.78f,.62f,.45f),new Color(.72f,.55f,.42f)},          // shaabi brick/sand
   new[]{new Color(.90f,.76f,.60f),new Color(.88f,.80f,.66f),new Color(.95f,.85f,.70f)},          // market warm
   new[]{new Color(.80f,.85f,.82f),new Color(.72f,.80f,.78f),new Color(.85f,.88f,.80f)},          // riverside pale
   new[]{new Color(.82f,.82f,.85f),new Color(.75f,.78f,.85f),new Color(.88f,.85f,.80f)}};         // new blocks
  static readonly Color[] ShopSign={ Color.red,new Color(0,.55f,.25f),new Color(.1f,.3f,.8f),
   new Color(.95f,.6f,0),new Color(.55f,0,.7f),new Color(0,.65f,.7f),new Color(.9f,.2f,.5f) };
  public Transform player;
  void Start(){ Debug.Log("CITY start"); Generate(); Debug.Log("CITY done chunks="+chunks.Count); }
  public void Generate(){
   var rng=new System.Random(seed);
   float pitch=blockSize+roadWidth, totalX=blocksX*pitch, totalZ=blocksZ*pitch;
   Box("Ground",new Vector3(0,-0.55f,0),new Vector3(totalX+120,1,totalZ+120),new Color(.45f,.42f,.38f),transform,true);
   for(int x=0;x<=blocksX;x++) Road(new Vector3(-totalX/2+x*pitch,0.01f,0),new Vector3(roadWidth,0.04f,totalZ));
   for(int z=0;z<=blocksZ;z++) Road(new Vector3(0,0.02f,-totalZ/2+z*pitch),new Vector3(totalX,0.04f,roadWidth));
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
   foreach(var chunk in chunks) CombineChunk(chunk);
  }
  void Block(Transform parent,int district,System.Random rng){
   var facades=DistrictFacade[district];
   for(int i=0;i<2;i++) for(int j=0;j<2;j++){
    float w=20f+(float)rng.NextDouble()*8f, d=20f+(float)rng.NextDouble()*8f;
    float floors=district==3?5+rng.Next(0,7):3+rng.Next(0,6); float h=floors*3.1f;
    float x=(i-0.5f)*30f, z=(j-0.5f)*30f;
    Box("Building",new Vector3(x,h/2,z),new Vector3(w,h,d),facades[rng.Next(facades.Length)],parent,true);
    Box("Tank",new Vector3(x+w*0.25f,h+0.9f,z),new Vector3(2.2f,1.8f,2.2f),new Color(.15f,.15f,.18f),parent,false);
    Box("Dish",new Vector3(x-w*0.3f,h+0.7f,z+d*0.3f),new Vector3(1.2f,0.15f,1.2f),new Color(.8f,.8f,.82f),parent,false);
    for(int f=1;f<floors;f++){
     Box("Balcony",new Vector3(x,f*3.1f,z-d/2-0.7f),new Vector3(w*0.55f,0.25f,1.4f),new Color(.6f,.55f,.5f),parent,false);
     if(rng.NextDouble()<0.7) Box("AC",new Vector3(x+(float)(rng.NextDouble()-.5)*w*0.7f,f*3.1f+1.2f,z-d/2-0.35f),new Vector3(1.1f,0.8f,0.5f),new Color(.85f,.85f,.85f),parent,false);
     for(int wn=0;wn<3;wn++) Box("Window",new Vector3(x-w/3+wn*w/3,f*3.1f+1.5f,z-d/2-0.06f),new Vector3(1.4f,1.7f,0.12f),new Color(.12f,.16f,.22f),parent,false);
     if(rng.NextDouble()<0.5) Box("Laundry",new Vector3(x+(float)(rng.NextDouble()-.5)*w*0.5f,f*3.1f+0.6f,z-d/2-1.45f),new Vector3(2.4f,1.1f,0.08f),
       new Color((float)rng.NextDouble(),(float)rng.NextDouble(),(float)rng.NextDouble()),parent,false);
    }
    Box("ShopSign",new Vector3(x,3.6f,z-d/2-0.25f),new Vector3(w*0.9f,1.1f,0.4f),ShopSign[rng.Next(ShopSign.Length)],parent,false);
    Box("Awning",new Vector3(x,2.9f,z-d/2-1.1f),new Vector3(w*0.85f,0.15f,2.0f),ShopSign[rng.Next(ShopSign.Length)],parent,false);
    Box("ShopFront",new Vector3(x,1.4f,z-d/2-0.1f),new Vector3(w*0.8f,2.8f,0.2f),new Color(.2f,.22f,.25f),parent,false);
   }
   // alley props between buildings
   for(int p=0;p<6;p++){
    float x=(float)(rng.NextDouble()-.5)*blockSize, z=(p%2==0?-blockSize/2-3f:blockSize/2+3f);
    Box("LampPost",new Vector3(x,3f,z),new Vector3(0.25f,6f,0.25f),new Color(.3f,.3f,.32f),parent,false);
    Box("LampHead",new Vector3(x,6.1f,z),new Vector3(0.9f,0.25f,0.4f),new Color(1f,.9f,.6f),parent,false);
    if(p<3) Box("Crate",new Vector3((float)(rng.NextDouble()-.5)*8f,0.5f,(float)(rng.NextDouble()-.5)*8f),
      Vector3.one*(0.8f+(float)rng.NextDouble()*0.6f),new Color(.55f,.4f,.25f),parent,false);
    if(p<2) Box("Bin",new Vector3(x+2f,0.6f,z),new Vector3(0.9f,1.2f,0.9f),new Color(.2f,.45f,.25f),parent,false);
   }
   // trees on corners
   for(int t=0;t<2;t++){ float x=(t==0?-1:1)*(blockSize/2-2f), z=(t==0?-1:1)*(blockSize/2-2f);
    Box("Trunk",new Vector3(x,1.5f,z),new Vector3(0.4f,3f,0.4f),new Color(.4f,.28f,.18f),parent,false);
    var crown=GameObject.CreatePrimitive(PrimitiveType.Sphere); crown.name="Tree";
    crown.transform.SetParent(parent,false); crown.transform.localPosition=new Vector3(x,4.2f,z);
    crown.transform.localScale=new Vector3(3.4f,2.8f,3.4f);
    crown.GetComponent<Renderer>().sharedMaterial=Mat(new Color(.22f,.5f,.25f));
    crown.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    Object.Destroy(crown.GetComponent<Collider>()); }
  }
  void MarketStreet(Transform parent,System.Random rng){
   // rows of stalls with coloured canopies + crates along a pedestrian market lane
   for(int s=0;s<10;s++){ float z=-blockSize/2+4f+s*6.2f;
    foreach(float side in new[]{-9f,9f}){
     Box("Stall",new Vector3(side,1.1f,z),new Vector3(4.5f,2.2f,3.5f),new Color(.6f,.45f,.3f),parent,true);
     Box("Canopy",new Vector3(side,2.9f,z),new Vector3(5.2f,0.18f,4.2f),ShopSign[rng.Next(ShopSign.Length)],parent,false);
     for(int c=0;c<3;c++) Box("Goods",new Vector3(side+(c-1)*1.4f,2.35f,z),new Vector3(1.1f,0.35f,2.6f),
       new Color((float)rng.NextDouble(),(float)rng.NextDouble()*0.8f,(float)rng.NextDouble()*0.5f),parent,false);
    } }
   for(int i=0;i<2;i++) for(int j=0;j<2;j++){ float x=(i-0.5f)*44f,z=(j-0.5f)*44f,h=(4+rng.Next(0,4))*3.1f;
    Box("MarketBuilding",new Vector3(x,h/2,z),new Vector3(16f,h,16f),DistrictFacade[1][rng.Next(3)],parent,true); }
  }

  // Merge each chunk's static meshes by shared material: thousands of boxes ->
  // a few dozen draw calls per chunk. Original renderers off, colliders kept.
  static void CombineChunk(Transform chunk){
   var groups=new Dictionary<Material,List<CombineInstance>>();
   foreach(var mf in chunk.GetComponentsInChildren<MeshFilter>()){
    var r=mf.GetComponent<Renderer>(); if(!r||!mf.sharedMesh) continue;
    if(!groups.TryGetValue(r.sharedMaterial,out var list)) groups[r.sharedMaterial]=list=new List<CombineInstance>();
    list.Add(new CombineInstance{mesh=mf.sharedMesh,transform=chunk.worldToLocalMatrix*mf.transform.localToWorldMatrix});
    r.enabled=false;
   }
   foreach(var kv in groups){
    var go=new GameObject("Combined"); go.transform.SetParent(chunk,false);
    var mesh=new Mesh(); mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
    mesh.CombineMeshes(kv.Value.ToArray(),true,true);
    go.AddComponent<MeshFilter>().sharedMesh=mesh;
    var r=go.AddComponent<MeshRenderer>(); r.sharedMaterial=kv.Key;
    r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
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
    Box("Sign",new Vector3(0,3.7f,-2.1f),new Vector3(5.2f,0.9f,0.3f),Color.white,go.transform,false);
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
   Box("Road",pos,size,new Color(.16f,.16f,.17f),transform,false);
   bool vertical=size.z>size.x; int n=Mathf.FloorToInt((vertical?size.z:size.x)/8f);
   for(int i=0;i<n;i++){ Vector3 p=pos; if(vertical) p.z=-size.z/2+i*8f+4f; else p.x=-size.x/2+i*8f+4f;
    Box("Dash",p+Vector3.up*0.03f,vertical?new Vector3(0.35f,0.02f,3f):new Vector3(3f,0.02f,0.35f),new Color(.9f,.85f,.6f),transform,false); }
   // sidewalks
   if(vertical){ Box("Walk",pos+new Vector3(-roadWidth/2-1.5f,0.06f,0),new Vector3(3f,0.12f,size.z),new Color(.55f,.52f,.48f),transform,false);
                 Box("Walk",pos+new Vector3(roadWidth/2+1.5f,0.06f,0),new Vector3(3f,0.12f,size.z),new Color(.55f,.52f,.48f),transform,false); }
  }
  static GameObject Box(string name,Vector3 pos,Vector3 size,Color color,Transform parent,bool collide){
   var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name; go.transform.SetParent(parent,false);
   go.transform.localPosition=pos; go.transform.localScale=size;
   var r=go.GetComponent<Renderer>(); r.sharedMaterial=Mat(color);
   if(!collide){ r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; Object.Destroy(go.GetComponent<Collider>()); }
   return go;
  }
 }
}
