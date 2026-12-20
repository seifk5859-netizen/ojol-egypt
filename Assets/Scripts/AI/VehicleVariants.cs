using UnityEngine; using OjolEgypt.Jobs;
namespace OjolEgypt.AI {
 // Primitive vehicle variants (phase 7C): taxi / police / truck / pickup /
 // sedan / hatchback / SUV with wheels+hubcaps, bumpers, mirrors, grille,
 // plates, tail lights and roof racks, so traffic reads varied before more
 // Blender models land. Microbus/tuk-tuk use Blender models; the primitive
 // versions here are their fallback. Materials cached by colour.
 public static class VehicleVariants {
  static readonly Color[] CarColors={ Color.white,new Color(.78f,.78f,.80f),new Color(.55f,.57f,.60f),
   Color.black,new Color(.65f,.12f,.12f),new Color(.15f,.28f,.60f),new Color(.10f,.20f,.35f),
   new Color(.85f,.72f,.52f),new Color(.30f,.45f,.35f),new Color(.45f,.20f,.15f),new Color(.80f,.45f,.15f) };
  static readonly Color Glass=new Color(.14f,.19f,.27f), Tyre=new Color(.08f,.08f,.09f),
    Chrome=new Color(.75f,.76f,.78f), Tail=new Color(.75f,.12f,.12f), Head=new Color(1f,.95f,.75f);
  public static Vector3 ColliderSize(VehicleKind k)=>k switch{
   VehicleKind.Truck=>new Vector3(2.2f,2.6f,6.8f), VehicleKind.TukTuk=>new Vector3(1.5f,1.7f,2.6f),
   VehicleKind.Microbus=>new Vector3(2f,2.2f,4.8f), VehicleKind.Pickup=>new Vector3(1.9f,1.8f,4.9f),
   _=>new Vector3(1.9f,1.7f,4.4f)};
  public static void Build(GameObject v,VehicleKind kind){
   switch(kind){
    case VehicleKind.Taxi: // Cairo taxi: white, orange band, roof sign
     Body(v,Color.white,0); Stripe(v,new Color(.95f,.5f,.08f));
     Part(v,"TaxiSign",PrimitiveType.Cube,new Vector3(0,1.32f,-0.2f),new Vector3(0.7f,0.28f,0.35f),new Color(1f,.85f,.15f));
     break;
    case VehicleKind.Police: // white/blue, flashing light bar (PoliceSystem toggles SirenR/B)
     Body(v,Color.white,0); Stripe(v,new Color(.1f,.25f,.75f));
     Part(v,"LightBar",PrimitiveType.Cube,new Vector3(0,1.28f,-0.2f),new Vector3(1.3f,0.14f,0.4f),Color.black);
     Part(v,"SirenR",PrimitiveType.Cube,new Vector3(-0.34f,1.42f,-0.2f),new Vector3(0.55f,0.2f,0.36f),new Color(1f,.1f,.1f));
     Part(v,"SirenB",PrimitiveType.Cube,new Vector3(0.34f,1.42f,-0.2f),new Vector3(0.55f,0.2f,0.36f),new Color(.15f,.3f,1f));
     break;
    case VehicleKind.Truck: { // cab + cargo: box / tarp / open crates
     Color cab=CarColors[Random.Range(0,CarColors.Length)];
     Part(v,"Cab",PrimitiveType.Cube,new Vector3(0,0.25f,2.35f),new Vector3(2f,1.7f,1.7f),cab);
     Part(v,"Windshield",PrimitiveType.Cube,new Vector3(0,0.62f,3.05f),new Vector3(1.8f,0.8f,0.15f),Glass);
     Part(v,"Grille",PrimitiveType.Cube,new Vector3(0,-0.25f,3.22f),new Vector3(1.5f,0.45f,0.08f),Chrome);
     float load=Random.value;
     if(load<0.55f) Part(v,"Cargo",PrimitiveType.Cube,new Vector3(0,0.75f,-0.9f),new Vector3(2.25f,2.5f,4.6f),
       new[]{new Color(.85f,.85f,.85f),new Color(.2f,.5f,.75f),new Color(.8f,.45f,.15f)}[Random.Range(0,3)]);
     else if(load<0.8f){ // canvas tarp over the bed
       Part(v,"Bed",PrimitiveType.Cube,new Vector3(0,0.05f,-0.9f),new Vector3(2.25f,1.1f,4.6f),cab);
       Part(v,"Tarp",PrimitiveType.Cylinder,new Vector3(0,0.75f,-0.9f),new Vector3(2.2f,2.3f,1.3f),
         new Color(.45f,.50f,.38f)).transform.rotation=Quaternion.Euler(90f,0,0);
     } else { // open bed stacked with crates / gas cylinders
       Part(v,"Bed",PrimitiveType.Cube,new Vector3(0,0.05f,-0.9f),new Vector3(2.25f,1.1f,4.6f),cab);
       for(int i=0;i<6;i++) Part(v,"Crate",PrimitiveType.Cube,
         new Vector3(i%2==0?-0.55f:0.55f,0.95f,-2.4f+(i/2)*1.5f),Vector3.one*0.95f,
         new[]{new Color(.65f,.5f,.3f),new Color(.4f,.6f,.3f),new Color(.8f,.6f,.25f)}[i%3]);
     }
     Wheels(v,0.95f,2.35f,-2.2f,0.55f,-0.15f); Lights(v,3.22f,-3.22f); Mirrors(v,0.75f,2.9f); break; }
    case VehicleKind.Pickup: { // Egyptian single/double-cab pickup, loaded bed
     Color c=CarColors[Random.Range(0,CarColors.Length)];
     bool dbl=Random.value<0.5f;
     Part(v,"Body",PrimitiveType.Cube,new Vector3(0,-0.05f,0),new Vector3(1.85f,0.85f,4.9f),c);
     Part(v,"Cabin",PrimitiveType.Cube,new Vector3(0,0.62f,dbl?0.75f:1.15f),
       new Vector3(1.65f,0.72f,dbl?1.9f:1.15f),Glass);
     Part(v,"Roof",PrimitiveType.Cube,new Vector3(0,1.02f,dbl?0.75f:1.15f),
       new Vector3(1.7f,0.10f,dbl?1.95f:1.2f),c);
     float bedZ=dbl?-1.45f:-1.05f;
     foreach(float sx in new[]{-0.88f,0.88f}) // bed walls
      Part(v,"BedWall",PrimitiveType.Cube,new Vector3(sx,0.42f,bedZ),new Vector3(0.10f,0.55f,dbl?1.9f:2.7f),c);
     Part(v,"Tailgate",PrimitiveType.Cube,new Vector3(0,0.42f,-2.42f),new Vector3(1.85f,0.55f,0.10f),c);
     float load=Random.value;
     if(load<0.4f) for(int i=0;i<4;i++) // gas cylinders standing in the bed
       Part(v,"GasCyl",PrimitiveType.Cylinder,new Vector3(i%2==0?-0.45f:0.45f,0.75f,bedZ-0.5f+(i/2)*0.9f),
         new Vector3(0.55f,0.55f,0.55f),new Color(.25f,.45f,.70f));
     else if(load<0.75f) for(int i=0;i<4;i++) // crates / produce boxes
       Part(v,"Crate",PrimitiveType.Cube,new Vector3(i%2==0?-0.45f:0.45f,0.72f,bedZ-0.5f+(i/2)*0.95f),
         new Vector3(0.85f,0.6f,0.85f),new[]{new Color(.65f,.5f,.3f),new Color(.75f,.35f,.2f)}[i%2]);
     Wheels(v,0.85f,1.65f,-1.65f,0.45f,-0.25f); Lights(v,2.47f,-2.47f); Mirrors(v,0.62f,1.55f); break; }
    default: // plain car in 3 body styles; microbus/tuk-tuk fallback bodies
     if(kind==VehicleKind.Microbus){ Body(v,Color.white,2); Stripe(v,Pick2()); }
     else if(kind==VehicleKind.TukTuk) Body(v,new Color(.12f,.12f,.14f),1);
     else Body(v,CarColors[Random.Range(0,CarColors.Length)],Random.Range(0,3));
     break;
   }
  }
  static Color Pick2()=>new[]{new Color(.85f,.3f,.2f),new Color(.2f,.45f,.8f),new Color(.25f,.6f,.35f)}[Random.Range(0,3)];
  // style 0 sedan, 1 hatchback (short, tall cabin), 2 SUV/van (tall, long cabin)
  static void Body(GameObject v,Color c,int style){
   float len=style==1?3.7f:4.2f, cabinH=style==0?0.72f:0.92f;
   float cabinZ=style==0?-0.25f:style==1?-0.45f:-0.15f, cabinLen=style==0?2.1f:style==1?1.9f:2.7f;
   Part(v,"Body",PrimitiveType.Cube,Vector3.zero,new Vector3(1.8f,0.95f,len),c);
   Part(v,"Cabin",PrimitiveType.Cube,new Vector3(0,0.45f+cabinH/2f,cabinZ),new Vector3(1.6f,cabinH,cabinLen),Glass);
   Part(v,"Roof",PrimitiveType.Cube,new Vector3(0,0.48f+cabinH,cabinZ),new Vector3(1.64f,0.09f,cabinLen+0.06f),c);
   if(style==2&&Random.value<0.5f) // roof rack with luggage
    Part(v,"RoofLoad",PrimitiveType.Cube,new Vector3(0,0.48f+cabinH+0.22f,cabinZ),new Vector3(1.2f,0.35f,1.6f),
      Pick2());
   Part(v,"Grille",PrimitiveType.Cube,new Vector3(0,-0.12f,len/2f+0.02f),new Vector3(1.1f,0.32f,0.07f),Chrome);
   foreach(float z in new[]{len/2f+0.03f,-len/2f-0.03f}) // bumpers + plates
    Part(v,"Bumper",PrimitiveType.Cube,new Vector3(0,-0.38f,z),new Vector3(1.84f,0.28f,0.10f),
      new Color(.22f,.22f,.25f));
   Part(v,"Plate",PrimitiveType.Cube,new Vector3(0,-0.05f,-len/2f-0.04f),new Vector3(0.62f,0.20f,0.04f),Color.white);
   Wheels(v,0.82f,len/2f-0.75f,-len/2f+0.75f,0.42f,-0.28f);
   Lights(v,len/2f+0.02f,-len/2f-0.02f); Mirrors(v,0.62f,cabinZ+cabinLen/2f-0.15f);
  }
  static void Stripe(GameObject v,Color c){
   Part(v,"Stripe",PrimitiveType.Cube,new Vector3(0,-0.05f,0),new Vector3(1.84f,0.3f,4.24f),c); }
  static void Wheels(GameObject v,float x,float zf,float zr,float r,float y){ // vehicle root sits at y=0.7
   foreach(var p in new[]{new Vector3(-x,y,zf),new Vector3(x,y,zf),new Vector3(-x,y,zr),new Vector3(x,y,zr)}){
    var w=Part(v,"Wheel",PrimitiveType.Cylinder,p,new Vector3(r*2f,0.16f,r*2f),Tyre);
    w.transform.rotation=Quaternion.Euler(0,0,90f);
    var hub=Part(v,"Hubcap",PrimitiveType.Cylinder,p+new Vector3(Mathf.Sign(p.x)*0.09f,0,0),
      new Vector3(r*0.9f,0.04f,r*0.9f),Chrome);
    hub.transform.rotation=Quaternion.Euler(0,0,90f); } }
  static void Lights(GameObject v,float zf,float zr){
   foreach(float x in new[]{-0.6f,0.6f}){
    Part(v,"Headlight",PrimitiveType.Cube,new Vector3(x,0.05f,zf),new Vector3(0.38f,0.22f,0.08f),Head);
    Part(v,"Taillight",PrimitiveType.Cube,new Vector3(x,0.08f,zr),new Vector3(0.36f,0.20f,0.08f),Tail); } }
  static void Mirrors(GameObject v,float y,float z){
   foreach(float x in new[]{-0.98f,0.98f})
    Part(v,"Mirror",PrimitiveType.Cube,new Vector3(x,y,z),new Vector3(0.10f,0.22f,0.16f),Tyre); }
  static GameObject Part(GameObject parent,string name,PrimitiveType type,Vector3 pos,Vector3 scale,Color color){
   var go=GameObject.CreatePrimitive(type); go.name=name; go.transform.SetParent(parent.transform,false);
   go.transform.localPosition=pos; go.transform.localScale=scale;
   Object.Destroy(go.GetComponent<Collider>());
   go.GetComponent<Renderer>().sharedMaterial=PedestrianVariants.Mat(color); return go; }
 }
 // Seated passenger shown on the bike during a Passenger job's dropoff leg;
 // the delivery box hides meanwhile. Clothing/skin/hijab re-roll per pickup
 // from the same curated palettes as pedestrians (no neon random RGB).
 public class PassengerView : MonoBehaviour {
  GameObject body, box, hijab; bool boxWasActive; Renderer shirt, head; JobStage lastStage=JobStage.Offered;
  static readonly Color[] Shirts={ new Color(.75f,.25f,.22f),new Color(.20f,.40f,.70f),
    new Color(.25f,.55f,.35f),new Color(.85f,.60f,.20f),new Color(.80f,.45f,.55f),new Color(.45f,.30f,.60f) };
  static readonly Color[] Skins={ new Color(.85f,.65f,.48f),new Color(.76f,.55f,.40f),new Color(.66f,.45f,.32f) };
  void Awake(){
   body=new GameObject("Passenger"); body.transform.SetParent(transform,false);
   body.transform.localPosition=new Vector3(0,0.55f,-0.78f);
   shirt=Part(body,"Torso",PrimitiveType.Capsule,new Vector3(0,0.55f,0),new Vector3(0.5f,0.6f,0.5f),Shirts[0]).GetComponent<Renderer>();
   head=Part(body,"Head",PrimitiveType.Sphere,new Vector3(0,1.28f,0.03f),Vector3.one*0.38f,Skins[0]).GetComponent<Renderer>();
   hijab=Part(body,"Hijab",PrimitiveType.Sphere,new Vector3(0,1.33f,-0.02f),new Vector3(0.47f,0.54f,0.47f),Shirts[4]);
   foreach(float x in new[]{-0.22f,0.22f}){ // bent legs + arms holding on
    var leg=Part(body,"Leg",PrimitiveType.Capsule,new Vector3(x,0.05f,0.22f),new Vector3(0.2f,0.42f,0.2f),new Color(.2f,.22f,.35f));
    leg.transform.rotation=Quaternion.Euler(55f,0,0);
    var arm=Part(body,"Arm",PrimitiveType.Capsule,new Vector3(x*1.5f,0.5f,0.25f),new Vector3(0.16f,0.4f,0.16f),Skins[0]);
    arm.transform.rotation=Quaternion.Euler(50f,0,x>0?-12f:12f); }
   body.SetActive(false);
   var b=transform.Find("DeliveryBox"); if(b){ box=b.gameObject; boxWasActive=box.activeSelf; }
  }
  void Update(){
   var j=JobSystem.I?.Active;
   bool show=j!=null&&(j.type==JobType.Passenger||j.type==JobType.VipPassenger)&&j.stage==JobStage.ToDropoff;
   if(show&&lastStage!=JobStage.ToDropoff){
    if(shirt) shirt.sharedMaterial=PedestrianVariants.Mat(Shirts[Random.Range(0,Shirts.Length)]);
    if(head) head.sharedMaterial=PedestrianVariants.Mat(Skins[Random.Range(0,Skins.Length)]);
    if(hijab){ hijab.SetActive(Random.value<0.4f);
      hijab.GetComponent<Renderer>().sharedMaterial=PedestrianVariants.Mat(Shirts[Random.Range(0,Shirts.Length)]); }
   }
   lastStage=j?.stage??JobStage.Offered;
   if(body.activeSelf!=show){ body.SetActive(show); if(box&&boxWasActive) box.SetActive(!show); }
  }
  static GameObject Part(GameObject parent,string name,PrimitiveType type,Vector3 pos,Vector3 scale,Color color){
   var go=GameObject.CreatePrimitive(type); go.name=name; go.transform.SetParent(parent.transform,false);
   go.transform.localPosition=pos; go.transform.localScale=scale;
   Object.Destroy(go.GetComponent<Collider>());
   go.GetComponent<Renderer>().sharedMaterial=PedestrianVariants.Mat(color); return go; }
 }
}
