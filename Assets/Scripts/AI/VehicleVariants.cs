using UnityEngine; using OjolEgypt.Jobs;
namespace OjolEgypt.AI {
 // Primitive vehicle variants (taxi / truck / police / plain car) with wheels,
 // stripes and roof signs, so traffic reads varied before more Blender models land.
 public static class VehicleVariants {
  static readonly Color[] CarColors={Color.white,new Color(.75f,.75f,.78f),Color.black,
   new Color(.7f,.12f,.12f),new Color(.15f,.3f,.65f),new Color(.85f,.7f,.5f),new Color(.3f,.45f,.35f)};
  public static Vector3 ColliderSize(VehicleKind k)=>k switch{
   VehicleKind.Truck=>new Vector3(2.2f,2.6f,6.8f), VehicleKind.TukTuk=>new Vector3(1.5f,1.7f,2.6f),
   VehicleKind.Microbus=>new Vector3(2f,2.2f,4.8f), _=>new Vector3(1.9f,1.7f,4.4f)};
  public static void Build(GameObject v,VehicleKind kind){
   switch(kind){
    case VehicleKind.Taxi: // Cairo taxi: white, orange band, roof sign
     Body(v,Color.white); Stripe(v,new Color(.95f,.5f,.08f));
     Part(v,"TaxiSign",PrimitiveType.Cube,new Vector3(0,1.32f,-0.2f),new Vector3(0.7f,0.28f,0.35f),new Color(1f,.85f,.15f));
     break;
    case VehicleKind.Police: // white/blue, flashing light bar (PoliceSystem toggles SirenR/B)
     Body(v,Color.white); Stripe(v,new Color(.1f,.25f,.75f));
     Part(v,"LightBar",PrimitiveType.Cube,new Vector3(0,1.28f,-0.2f),new Vector3(1.3f,0.14f,0.4f),Color.black);
     Part(v,"SirenR",PrimitiveType.Cube,new Vector3(-0.34f,1.42f,-0.2f),new Vector3(0.55f,0.2f,0.36f),new Color(1f,.1f,.1f));
     Part(v,"SirenB",PrimitiveType.Cube,new Vector3(0.34f,1.42f,-0.2f),new Vector3(0.55f,0.2f,0.36f),new Color(.15f,.3f,1f));
     break;
    case VehicleKind.Truck: // cab + coloured cargo box, bigger wheels
     Part(v,"Cab",PrimitiveType.Cube,new Vector3(0,0.25f,2.35f),new Vector3(2f,1.7f,1.7f),CarColors[Random.Range(0,CarColors.Length)]);
     Part(v,"Windshield",PrimitiveType.Cube,new Vector3(0,0.62f,3.05f),new Vector3(1.8f,0.8f,0.15f),new Color(.15f,.2f,.28f));
     Part(v,"Cargo",PrimitiveType.Cube,new Vector3(0,0.75f,-0.9f),new Vector3(2.25f,2.5f,4.6f),
       new[]{new Color(.85f,.85f,.85f),new Color(.2f,.5f,.75f),new Color(.8f,.45f,.15f)}[Random.Range(0,3)]);
     Wheels(v,0.95f,2.35f,-2.2f,0.55f,-0.15f); Lights(v,3.22f); break;
    default: // plain car (microbus/tuktuk use Blender models; this is their fallback too)
     Body(v,kind==VehicleKind.Microbus?Color.white:kind==VehicleKind.TukTuk?new Color(.1f,.1f,.1f)
       :CarColors[Random.Range(0,CarColors.Length)]); break;
   }
  }
  static void Body(GameObject v,Color c){
   Part(v,"Body",PrimitiveType.Cube,Vector3.zero,new Vector3(1.8f,0.95f,4.2f),c);
   Part(v,"Cabin",PrimitiveType.Cube,new Vector3(0,0.72f,-0.25f),new Vector3(1.6f,0.75f,2.1f),new Color(.15f,.2f,.28f));
   Wheels(v,0.82f,1.35f,-1.35f,0.42f,-0.28f); Lights(v,2.12f);
  }
  static void Stripe(GameObject v,Color c){
   Part(v,"Stripe",PrimitiveType.Cube,new Vector3(0,-0.05f,0),new Vector3(1.84f,0.3f,4.24f),c); }
  static void Wheels(GameObject v,float x,float zf,float zr,float r,float y){ // vehicle root sits at y=0.7
   foreach(var p in new[]{new Vector3(-x,y,zf),new Vector3(x,y,zf),new Vector3(-x,y,zr),new Vector3(x,y,zr)}){
    var w=Part(v,"Wheel",PrimitiveType.Cylinder,p,new Vector3(r*2f,0.16f,r*2f),new Color(.08f,.08f,.09f));
    w.transform.rotation=Quaternion.Euler(0,0,90f); } }
  static void Lights(GameObject v,float z){
   foreach(float x in new[]{-0.6f,0.6f})
    Part(v,"Headlight",PrimitiveType.Cube,new Vector3(x,0.05f,z),new Vector3(0.38f,0.22f,0.08f),new Color(1f,.95f,.75f)); }
  static GameObject Part(GameObject parent,string name,PrimitiveType type,Vector3 pos,Vector3 scale,Color color){
   var go=GameObject.CreatePrimitive(type); go.name=name; go.transform.SetParent(parent.transform,false);
   go.transform.localPosition=pos; go.transform.localScale=scale;
   Object.Destroy(go.GetComponent<Collider>());
   var m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard")); m.color=color;
   go.GetComponent<Renderer>().sharedMaterial=m; return go; }
 }
 // Seated passenger shown on the bike during a Passenger job's dropoff leg;
 // the delivery box hides meanwhile. Shirt colour re-rolls per pickup.
 public class PassengerView : MonoBehaviour {
  GameObject body, box; bool boxWasActive; Renderer shirt; JobStage lastStage=JobStage.Offered;
  void Awake(){
   body=new GameObject("Passenger"); body.transform.SetParent(transform,false);
   body.transform.localPosition=new Vector3(0,0.55f,-0.78f);
   shirt=Part(body,"Torso",PrimitiveType.Capsule,new Vector3(0,0.55f,0),new Vector3(0.5f,0.6f,0.5f),new Color(.8f,.3f,.5f)).GetComponent<Renderer>();
   Part(body,"Head",PrimitiveType.Sphere,new Vector3(0,1.28f,0.03f),Vector3.one*0.38f,new Color(.8f,.6f,.45f));
   foreach(float x in new[]{-0.22f,0.22f}){ // bent legs + arms holding on
    var leg=Part(body,"Leg",PrimitiveType.Capsule,new Vector3(x,0.05f,0.22f),new Vector3(0.2f,0.42f,0.2f),new Color(.2f,.22f,.35f));
    leg.transform.rotation=Quaternion.Euler(55f,0,0);
    var arm=Part(body,"Arm",PrimitiveType.Capsule,new Vector3(x*1.5f,0.5f,0.25f),new Vector3(0.16f,0.4f,0.16f),new Color(.8f,.6f,.45f));
    arm.transform.rotation=Quaternion.Euler(50f,0,x>0?-12f:12f); }
   body.SetActive(false);
   var b=transform.Find("DeliveryBox"); if(b){ box=b.gameObject; boxWasActive=box.activeSelf; }
  }
  void Update(){
   var j=JobSystem.I?.Active;
   bool show=j!=null&&j.type==JobType.Passenger&&j.stage==JobStage.ToDropoff;
   if(show&&lastStage!=JobStage.ToDropoff&&shirt)
    shirt.sharedMaterial.color=new Color(Random.value,Random.value,Random.value);
   lastStage=j?.stage??JobStage.Offered;
   if(body.activeSelf!=show){ body.SetActive(show); if(box&&boxWasActive) box.SetActive(!show); }
  }
  static GameObject Part(GameObject parent,string name,PrimitiveType type,Vector3 pos,Vector3 scale,Color color){
   var go=GameObject.CreatePrimitive(type); go.name=name; go.transform.SetParent(parent.transform,false);
   go.transform.localPosition=pos; go.transform.localScale=scale;
   Object.Destroy(go.GetComponent<Collider>());
   var m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard")); m.color=color;
   go.GetComponent<Renderer>().sharedMaterial=m; return go; }
 }
}
