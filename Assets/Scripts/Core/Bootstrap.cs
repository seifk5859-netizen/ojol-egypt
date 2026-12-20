using UnityEngine; using OjolEgypt.City; using OjolEgypt.Jobs; using OjolEgypt.Player; using OjolEgypt.Vehicle; using OjolEgypt.AI; using OjolEgypt.World;
namespace OjolEgypt.Core {
 // Builds a playable greybox scene at runtime: city, player+bike (primitives until
 // Blender models land), traffic, pedestrians, sun. Lets us test systems before art.
 public class Bootstrap : MonoBehaviour {
  void Awake(){
    var city=new GameObject("City"); city.AddComponent<CityGenerator>();
    var sunGo=new GameObject("Sun"); var sun=sunGo.AddComponent<Light>(); sun.type=LightType.Directional; sun.shadows=LightShadows.Soft;
    var dc=new GameObject("DayCycle").AddComponent<DayCycle>(); dc.sun=sun;
    // bike greybox
    var bikeGo=new GameObject("Bike"); bikeGo.transform.position=new Vector3(0,0.6f,0);
    var rb=bikeGo.AddComponent<Rigidbody>(); rb.mass=180f; rb.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;
    var col=bikeGo.AddComponent<CapsuleCollider>(); col.radius=0.35f; col.height=1.9f; col.direction=2; col.center=new Vector3(0,0.1f,0);
    var visual=new GameObject("Visual"); visual.transform.SetParent(bikeGo.transform,false);
    var bikeModel=LoadModel("DeliveryMotorbike",visual.transform,new Vector3(0,-0.3f,0),Quaternion.Euler(-90f,0,0));
    var riderModel=LoadModel("Rider",visual.transform,new Vector3(0,-0.3f,0),Quaternion.Euler(-90f,0,0));
    Part(visual,"Body",PrimitiveType.Cube,new Vector3(0,0.15f,0),new Vector3(0.42f,0.5f,1.7f),new Color(.85f,.15f,.15f));
    Part(visual,"Seat",PrimitiveType.Cube,new Vector3(0,0.48f,-0.35f),new Vector3(0.4f,0.16f,0.8f),Color.black);
    Part(visual,"DeliveryBox",PrimitiveType.Cube,new Vector3(0,0.75f,-0.95f),new Vector3(0.55f,0.55f,0.55f),new Color(.1f,.6f,.25f));
    var fw=Part(visual,"FrontWheel",PrimitiveType.Cylinder,new Vector3(0,-0.25f,0.85f),new Vector3(0.64f,0.09f,0.64f),Color.black);
    var rw=Part(visual,"RearWheel",PrimitiveType.Cylinder,new Vector3(0,-0.25f,-0.85f),new Vector3(0.64f,0.09f,0.64f),Color.black);
    fw.transform.rotation=rw.transform.rotation=Quaternion.Euler(0,0,90f);
    Part(visual,"Rider",PrimitiveType.Capsule,new Vector3(0,0.95f,-0.15f),new Vector3(0.55f,0.75f,0.55f),new Color(.15f,.35f,.8f));
    Part(visual,"Helmet",PrimitiveType.Sphere,new Vector3(0,1.62f,-0.05f),Vector3.one*0.42f,new Color(.95f,.8f,.1f));
    if(bikeModel!=null) foreach(Transform t in visual.transform) if(t.gameObject!=bikeModel&&t.gameObject!=riderModel) t.gameObject.SetActive(false);
    var bike=bikeGo.AddComponent<MotorbikeController>(); bike.visual=visual.transform; bike.frontWheel=fw.transform; bike.rearWheel=rw.transform;
    // player + camera
    var playerGo=new GameObject("Player"); var cc=playerGo.AddComponent<CharacterController>(); cc.enabled=false;
    var pc=playerGo.AddComponent<PlayerController>(); pc.bike=bike; pc.cc=cc;
    var rig=new GameObject("CameraRig"); pc.cameraRig=rig.transform;
    var camGo=new GameObject("Main Camera"); camGo.tag="MainCamera"; camGo.transform.SetParent(rig.transform,false);
    camGo.transform.localPosition=new Vector3(0,1.2f,-7.5f); camGo.transform.localRotation=Quaternion.Euler(12f,0,0);
    var cam=camGo.AddComponent<Camera>(); cam.farClipPlane=600f; camGo.AddComponent<AudioListener>();
    new GameObject("PerformanceManager").AddComponent<PerformanceManager>(); // after camera: its Awake reads Camera.main
    // jobs
    var jobs=new GameObject("JobSystem").AddComponent<JobSystem>(); jobs.player=bikeGo.transform;
    // traffic + pedestrians greybox
    for(int i=0;i<26;i++){
      var v=new GameObject("Traffic"+i); float lane=(i%8-4)*78f;
      v.transform.position=i%2==0?new Vector3(lane+3.2f,0.7f,Random.Range(-300f,300f)):new Vector3(Random.Range(-300f,300f),0.7f,lane-3.2f);
      bool micro=i%5==0, tuk=i%7==0;
      var tm=LoadModel(micro?"Microbus":tuk?"TukTuk":null,v.transform,new Vector3(0,-0.7f,0),Quaternion.Euler(-90f,0,0));
      if(tm==null) Part(v,"Body",PrimitiveType.Cube,Vector3.zero,micro?new Vector3(2f,2.1f,4.6f):tuk?new Vector3(1.4f,1.6f,2.4f):new Vector3(1.8f,1.1f,4.2f),
        micro?Color.white:tuk?new Color(.1f,.1f,.1f):new Color(Random.value,Random.value,Random.value));
      if(tm==null) Part(v,"Cabin",PrimitiveType.Cube,new Vector3(0,0.75f,-0.2f),new Vector3(1.6f,0.8f,2f),new Color(.15f,.2f,.28f));
      v.AddComponent<BoxCollider>().size=new Vector3(1.9f,1.8f,4.4f);
      var ai=v.AddComponent<TrafficAI>(); ai.kind=micro?VehicleKind.Microbus:tuk?VehicleKind.TukTuk:VehicleKind.Car;
    }
    for(int i=0;i<40;i++){
      var p=new GameObject("Ped"+i); p.transform.position=new Vector3(Random.Range(-300f,300f),0.9f,Random.Range(-300f,300f));
      Part(p,"Body",PrimitiveType.Capsule,Vector3.zero,new Vector3(0.5f,0.85f,0.5f),new Color(Random.value,Random.value,Random.value));
      Part(p,"Head",PrimitiveType.Sphere,new Vector3(0,1.05f,0),Vector3.one*0.38f,new Color(.85f,.65f,.5f));
      p.AddComponent<CapsuleCollider>().height=1.7f;
      p.AddComponent<PedestrianAI>().playerBike=bikeGo.transform;
    }
    string[] shops={"Shop_Koshary","Shop_Ahwa","Shop_Pharmacy"};
    for(int i=0;i<shops.Length;i++){ var sh=new GameObject(shops[i]); sh.transform.position=new Vector3(14f+i*16f,0,18f); sh.transform.rotation=Quaternion.identity; LoadModel(shops[i],sh.transform,Vector3.zero,Quaternion.Euler(-90f,0,0)); }
    new GameObject("GameManager").AddComponent<GameManager>();
  }
  static GameObject LoadModel(string name,Transform parent,Vector3 pos,Quaternion rot){
    if(string.IsNullOrEmpty(name)) return null;
    var prefab=Resources.Load<GameObject>("Models/"+name); if(prefab==null){ Debug.LogWarning("Model missing: "+name); return null; }
    var go=Object.Instantiate(prefab,parent); go.name=name; go.transform.localPosition=pos; go.transform.localRotation=rot; go.transform.localScale=Vector3.one*100f;
    foreach(var c in go.GetComponentsInChildren<Collider>()) Object.Destroy(c);
    return go;
  }
  static GameObject Part(GameObject parent,string name,PrimitiveType type,Vector3 pos,Vector3 scale,Color color){
    var go=GameObject.CreatePrimitive(type); go.name=name; go.transform.SetParent(parent.transform,false);
    go.transform.localPosition=pos; go.transform.localScale=scale;
    Destroy(go.GetComponent<Collider>());
    var m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard")); m.color=color;
    go.GetComponent<Renderer>().sharedMaterial=m; return go;
  }
 }
}
