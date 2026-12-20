using UnityEngine;
namespace OjolEgypt.City {
 // Procedural Egyptian shaabi district: grid streets + alleys, varied buildings with
 // balconies/AC units/water tanks, ground-floor shops with Arabic signage colours,
 // street props. Deterministic seed so the city is stable between sessions.
 public class CityGenerator : MonoBehaviour {
  public int blocksX=8, blocksZ=8; public float blockSize=64f, roadWidth=14f; public int seed=1407;
  public Material[] buildingMats; public Material roadMat, sidewalkMat, shopMats;
  static readonly Color[] Facade={ new Color(.85f,.72f,.55f),new Color(.78f,.62f,.45f),new Color(.88f,.80f,.66f),
    new Color(.72f,.55f,.42f),new Color(.80f,.68f,.58f),new Color(.65f,.58f,.50f),new Color(.90f,.76f,.60f) };
  static readonly Color[] ShopSign={ Color.red,new Color(0,.55f,.25f),new Color(.1f,.3f,.8f),new Color(.95f,.6f,0),new Color(.55f,0,.7f),new Color(0,.65f,.7f) };
  void Start(){ Generate(); }
  public void Generate(){
    var rng=new System.Random(seed);
    float totalX=blocksX*(blockSize+roadWidth), totalZ=blocksZ*(blockSize+roadWidth);
    Box("Ground",new Vector3(0,-0.55f,0),new Vector3(totalX+80,1,totalZ+80),new Color(.45f,.42f,.38f),transform);
    for(int x=0;x<=blocksX;x++) Road(new Vector3(-totalX/2+x*(blockSize+roadWidth),0.01f,0),new Vector3(roadWidth,0.04f,totalZ));
    for(int z=0;z<=blocksZ;z++) Road(new Vector3(0,0.02f,-totalZ/2+z*(blockSize+roadWidth)),new Vector3(totalX,0.04f,roadWidth));
    for(int bx=0;bx<blocksX;bx++) for(int bz=0;bz<blocksZ;bz++){
      float cx=-totalX/2+bx*(blockSize+roadWidth)+blockSize/2+roadWidth/2;
      float cz=-totalZ/2+bz*(blockSize+roadWidth)+blockSize/2+roadWidth/2;
      Block(cx,cz,rng);
    }
  }
  void Block(float cx,float cz,System.Random rng){
    // 2x2 buildings per block with alley gap
    for(int i=0;i<2;i++) for(int j=0;j<2;j++){
      float w=22f+(float)rng.NextDouble()*6f, d=22f+(float)rng.NextDouble()*6f;
      float floors=3+rng.Next(0,7); float h=floors*3.1f;
      float x=cx+(i-0.5f)*30f, z=cz+(j-0.5f)*30f;
      var b=Box("Building",new Vector3(x,h/2,z),new Vector3(w,h,d),Facade[rng.Next(Facade.Length)],transform);
      // roof water tank + parapet
      Box("Tank",new Vector3(x+w*0.25f,h+0.9f,z),new Vector3(2.2f,1.8f,2.2f),new Color(.15f,.15f,.18f),b.transform);
      // balconies + AC units on street face
      for(int f=1;f<floors;f++){
        Box("Balcony",new Vector3(x,f*3.1f,z-d/2-0.7f),new Vector3(w*0.55f,0.25f,1.4f),new Color(.6f,.55f,.5f),b.transform);
        if(rng.NextDouble()<0.7) Box("AC",new Vector3(x+(float)(rng.NextDouble()-.5)*w*0.7f,f*3.1f+1.2f,z-d/2-0.35f),new Vector3(1.1f,0.8f,0.5f),new Color(.85f,.85f,.85f),b.transform);
        // windows (dark insets)
        for(int wn=0;wn<3;wn++) Box("Window",new Vector3(x-w/3+wn*w/3,f*3.1f+1.5f,z-d/2-0.06f),new Vector3(1.4f,1.7f,0.12f),new Color(.12f,.16f,.22f),b.transform);
      }
      // ground-floor shop: sign band + awning + shutter
      Box("ShopSign",new Vector3(x,3.6f,z-d/2-0.25f),new Vector3(w*0.9f,1.1f,0.4f),ShopSign[rng.Next(ShopSign.Length)],b.transform);
      Box("Awning",new Vector3(x,2.9f,z-d/2-1.1f),new Vector3(w*0.85f,0.15f,2.0f),new Color(.75f,.25f,.2f),b.transform);
      Box("ShopFront",new Vector3(x,1.4f,z-d/2-0.1f),new Vector3(w*0.8f,2.8f,0.2f),new Color(.2f,.22f,.25f),b.transform);
    }
    // street props: lamp posts, bins, parked crates
    for(int p=0;p<4;p++){
      float x=cx+(float)(rng.NextDouble()-.5)*blockSize, z=cz+(p%2==0?-blockSize/2-3f:blockSize/2+3f);
      Box("LampPost",new Vector3(x,3f,z),new Vector3(0.25f,6f,0.25f),new Color(.3f,.3f,.32f),transform);
      Box("LampHead",new Vector3(x,6.1f,z),new Vector3(0.9f,0.25f,0.4f),new Color(1f,.9f,.6f),transform);
    }
  }
  void Road(Vector3 pos,Vector3 size){
    Box("Road",pos,size,new Color(.16f,.16f,.17f),transform);
    // centre dashes
    bool vertical=size.z>size.x; int n=Mathf.FloorToInt((vertical?size.z:size.x)/8f);
    for(int i=0;i<n;i++){ Vector3 p=pos; if(vertical) p.z=-size.z/2+i*8f+4f; else p.x=-size.x/2+i*8f+4f;
      Box("Dash",p+Vector3.up*0.03f,vertical?new Vector3(0.35f,0.02f,3f):new Vector3(3f,0.02f,0.35f),new Color(.9f,.85f,.6f),transform); }
  }
  static GameObject Box(string name,Vector3 pos,Vector3 size,Color color,Transform parent){
    var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name; go.transform.SetParent(parent,false);
    go.transform.position=pos; go.transform.localScale=size;
    var r=go.GetComponent<Renderer>(); var m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    m.color=color; r.sharedMaterial=m; return go;
  }
 }
}
