using System.Collections.Generic; using UnityEngine; using OjolEgypt.Jobs;
namespace OjolEgypt.AI {
 // Traffic vehicles: hero Blender models for every kind (ArtSource/
 // build_traffic_vehicles.py) with per-instance paint tinting; the primitive
 // builders below remain as fallback if a model is missing from Resources.
 // Materials cached by colour.
 public static class VehicleVariants {
  static readonly Color[] CarColors={ Color.white,new Color(.78f,.78f,.80f),new Color(.55f,.57f,.60f),
   Color.black,new Color(.65f,.12f,.12f),new Color(.15f,.28f,.60f),new Color(.10f,.20f,.35f),
   new Color(.85f,.72f,.52f),new Color(.30f,.45f,.35f),new Color(.45f,.20f,.15f),new Color(.80f,.45f,.15f) };
  static readonly Color Glass=new Color(.14f,.19f,.27f), Tyre=new Color(.08f,.08f,.09f),
    Chrome=new Color(.75f,.76f,.78f), Tail=new Color(.75f,.12f,.12f), Head=new Color(1f,.95f,.75f);
  public static Vector3 ColliderSize(VehicleKind k)=>k switch{
   VehicleKind.Trailer=>new Vector3(2.5f,3.7f,11.5f),
   VehicleKind.Truck=>new Vector3(2.3f,3.1f,7.0f), VehicleKind.TukTuk=>new Vector3(1.5f,1.7f,2.6f),
   VehicleKind.Microbus=>new Vector3(2f,2.2f,4.8f), VehicleKind.Pickup=>new Vector3(1.9f,1.9f,5.1f),
   VehicleKind.Van=>new Vector3(1.9f,2.0f,4.4f),
   _=>new Vector3(1.9f,1.7f,4.7f)};
  // Blender model per kind; cars/pickups/trucks roll a body variant so the
  // street doesn't read as one cloned sedan.
  public static string ModelName(VehicleKind k)=>k switch{
   VehicleKind.Car=>new[]{"CarSedan","CarSedan","CarHatch","CarSUV"}[Random.Range(0,4)],
   VehicleKind.Taxi=>"Taxi", VehicleKind.Police=>"Police",
   VehicleKind.Pickup=>Random.value<0.5f?"Pickup":"PickupLoad",
   VehicleKind.Truck=>Random.value<0.55f?"TruckBox":"TruckTarp",
   VehicleKind.Trailer=>"TrailerTruck", VehicleKind.Van=>"PanelVan",
   VehicleKind.Microbus=>"Microbus", VehicleKind.TukTuk=>"TukTuk", _=>null};
  static readonly string[] PaintMats={"CarPaint","PickupPaint","TruckPaint","VanPaint"};
  // phase 19: paint clones pooled by source+colour+finish bucket, so a
  // street of same-colour cars shares one material instead of minting a
  // fresh clone per renderer per vehicle (48 vehicles x several panels).
  static readonly Dictionary<string,Material> PaintPool=new Dictionary<string,Material>();
  // Recolour the paint material from an Egyptian street palette: mostly
  // white/silver/black, some colour. Taxi/police/microbus/tuk-tuk keep
  // their fixed liveries (no paint material by these names).
  public static void TintPaint(GameObject v){
   Color c=Random.value<0.42f?new[]{Color.white,new Color(.82f,.83f,.85f),
     new Color(.16f,.16f,.18f)}[Random.Range(0,3)]
     :CarColors[Random.Range(0,CarColors.Length)];
   float gloss=Random.value; // one finish per vehicle, not per panel
   int glossBucket=gloss<0.3f?0:gloss<0.75f?1:2;
   Color paint=glossBucket==0?Color.Lerp(c,Color.white,0.18f):c; // sun-faded
   foreach(var r in v.GetComponentsInChildren<Renderer>(true)){
    var ms=r.sharedMaterials; bool changed=false;
    for(int i=0;i<ms.Length;i++){
     if(ms[i]==null) continue;
     foreach(var pn in PaintMats) if(ms[i].name.StartsWith(pn)){
      string key=ms[i].GetInstanceID()+"|"+paint.r.ToString("F2")+","+
        paint.g.ToString("F2")+","+paint.b.ToString("F2")+"|"+glossBucket;
      if(!PaintPool.TryGetValue(key,out var pooled)){
       pooled=new Material(ms[i]); pooled.color=paint;
       if(pooled.HasProperty("_Smoothness"))
         pooled.SetFloat("_Smoothness",glossBucket==0?0.25f:glossBucket==1?0.55f:0.85f);
       PaintPool[key]=pooled; }
      ms[i]=pooled; changed=true; break; } }
    if(changed) r.sharedMaterials=ms; } }

  // ---- phase 19 close-up overlay -------------------------------------------
  // The Blender hero models already carry arches/mirrors/lights/plates/
  // bumpers; what a close camera still missed was per-vehicle life and
  // the bits behind the spokes: brake discs + calipers, bumper corner
  // reflectors, mudflap reflectors, side markers, and kind character
  // (taxi roof luggage, microbus curtains + rear spare, tuk-tuk canopy
  // fringe, car roof box / sunshade). Everything static is merged into
  // one mesh per shared material (3-6 draw calls/vehicle, shadows off);
  // brake discs ride their wheel node so they spin/steer with it.
  // Placement is bounds-driven in vehicle-local axes (root y=0.7, model
  // ground at local y~-0.7), so hero and primitive fallback both work.
  static readonly Dictionary<string,Material> DetailMats=new Dictionary<string,Material>();
  static Material DetailMat(Color c,float smooth=0.4f){
   string key=c.r.ToString("F2")+","+c.g.ToString("F2")+","+c.b.ToString("F2")+"|"+smooth.ToString("F2");
   if(!DetailMats.TryGetValue(key,out var m)){
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    m.color=c;
    if(m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness",smooth);
    if(m.HasProperty("_Metallic")) m.SetFloat("_Metallic",smooth*0.5f);
    DetailMats[key]=m; } return m; }
  static readonly Dictionary<PrimitiveType,Mesh> PrimMeshes=new Dictionary<PrimitiveType,Mesh>();
  static Mesh PrimMesh(PrimitiveType type){
   if(!PrimMeshes.TryGetValue(type,out var mesh)){
    var tmp=GameObject.CreatePrimitive(type);
    mesh=tmp.GetComponent<MeshFilter>().sharedMesh;
    Object.Destroy(tmp); PrimMeshes[type]=mesh; } return mesh; }
  class DetailBatch{
   readonly Dictionary<Material,List<CombineInstance>> byMat=
     new Dictionary<Material,List<CombineInstance>>();
   public void Add(Material mat,PrimitiveType type,Vector3 pos,Vector3 scale,
                   Vector3 euler=default){
    if(!byMat.TryGetValue(mat,out var list)) byMat[mat]=list=new List<CombineInstance>();
    list.Add(new CombineInstance{mesh=PrimMesh(type),
      transform=Matrix4x4.TRS(pos,Quaternion.Euler(euler),scale)}); }
   public void Flush(Transform root){
    foreach(var kv in byMat){
     var go=new GameObject("P19Trim"); go.transform.SetParent(root,false);
     var mesh=new Mesh{name="P19TrimMesh"};
     mesh.CombineMeshes(kv.Value.ToArray(),true,true);
     go.AddComponent<MeshFilter>().sharedMesh=mesh;
     var r=go.AddComponent<MeshRenderer>(); r.sharedMaterial=kv.Key;
     r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; } } }
  static void LocalBounds(Transform root,Renderer rend,out Vector3 min,out Vector3 max){
   Bounds b=rend.bounds; min=new Vector3(1e9f,1e9f,1e9f); max=-min;
   for(int i=0;i<8;i++){
    Vector3 corner=new Vector3((i&1)==0?b.min.x:b.max.x,(i&2)==0?b.min.y:b.max.y,
                               (i&4)==0?b.min.z:b.max.z);
    Vector3 local=root.InverseTransformPoint(corner);
    min=Vector3.Min(min,local); max=Vector3.Max(max,local); } }
  public static void AddCloseUpDetail(GameObject v,VehicleKind kind){
   if(v.transform.Find("P19Trim")) return; // once per vehicle
   var rng=new System.Random(v.GetInstanceID()*31+(int)kind);
   Transform root=v.transform;
   Vector3 min=new Vector3(1e9f,1e9f,1e9f),max=-min;
   var wheels=new List<Transform>();
   foreach(var t in v.GetComponentsInChildren<Transform>(true)){
    if(t==root) continue;
    string n=t.name.ToLowerInvariant();
    if(!n.Contains("wheel")||n.Contains("steering")||n.Contains("arch")||
       n.Contains("spare")) continue;
    bool nested=false;
    for(var a=t.parent;a!=null&&a!=root;a=a.parent)
     if(a.name.ToLowerInvariant().Contains("wheel")){ nested=true; break; }
    if(!nested) wheels.Add(t); }
   foreach(var r in v.GetComponentsInChildren<Renderer>(true)){
    LocalBounds(root,r,out var rMin,out var rMax);
    min=Vector3.Min(min,rMin); max=Vector3.Max(max,rMax); }
   if(min.x>1e8f) return;
   float ground=min.y, top=max.y;
   float halfW=ColliderSize(kind).x*0.5f, halfL=ColliderSize(kind).z*0.5f;
   // actual flank width (collider is wider than the body; mirrors wider
   // still) so markers/roundels sit on the panel, not floating off it
   float bodyHalf=kind switch{VehicleKind.Microbus=>0.93f,VehicleKind.TukTuk=>0.65f,
     VehicleKind.Truck=>1.08f,VehicleKind.Trailer=>1.18f,
     VehicleKind.Pickup=>0.92f,VehicleKind.Van=>0.92f,_=>0.905f};
   var batch=new DetailBatch();
   var dark=DetailMat(new Color(.13f,.13f,.15f));
   var chrome=DetailMat(new Color(.62f,.64f,.68f),0.75f);
   var redLens=DetailMat(new Color(.72f,.10f,.10f),0.65f);
   var amber=DetailMat(new Color(.92f,.52f,.10f),0.65f);
   var white=DetailMat(new Color(.93f,.94f,.95f),0.5f);
   // wheels: spinning brake disc behind the spokes + static caliper,
   // mudflap reflector behind each rear wheel
   foreach(var wheel in wheels){
    Vector3 c=root.InverseTransformPoint(wheel.position);
    float radius=0.34f,width=0.22f;
    foreach(var r in wheel.GetComponentsInChildren<Renderer>(true)){
     LocalBounds(root,r,out var wMin,out var wMax);
     radius=Mathf.Max(radius,(wMax.y-wMin.y)*0.5f);
     width=Mathf.Max(width,wMax.x-wMin.x); }
    radius=Mathf.Clamp(radius,0.22f,0.62f);
    float side=c.x>=0f?1f:-1f;
    if(Mathf.Abs(c.x)>0.15f){ // side wheels get discs; tuk-tuk front is centred
     var disc=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
     disc.name="P19BrakeDisc"; Object.Destroy(disc.GetComponent<Collider>());
     Vector3 discLocal=new Vector3(c.x+side*width*0.18f,c.y,c.z);
     disc.transform.SetParent(wheel,false);
     disc.transform.localPosition=wheel.InverseTransformPoint(root.TransformPoint(discLocal));
     disc.transform.localRotation=Quaternion.Inverse(wheel.rotation)*root.rotation*
       Quaternion.Euler(0f,0f,90f);
     Vector3 ls=wheel.lossyScale;
     disc.transform.localScale=new Vector3(
       radius*1.04f/Mathf.Max(0.001f,Mathf.Abs(ls.x)),
       0.016f/Mathf.Max(0.001f,Mathf.Abs(ls.y)),
       radius*1.04f/Mathf.Max(0.001f,Mathf.Abs(ls.z)));
     var dr=disc.GetComponent<Renderer>(); dr.sharedMaterial=chrome;
     dr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
     // caliper sits at the disc's rear-upper edge and does not spin
     batch.Add(rng.NextDouble()<0.4?redLens:dark,PrimitiveType.Cube,
       new Vector3(c.x+side*width*0.30f,c.y+radius*0.30f,c.z-radius*0.42f),
       new Vector3(0.05f,radius*0.42f,radius*0.30f));
    }
    if(c.z<0f) // rear mudflap reflector, the face following traffic sees
     batch.Add(redLens,PrimitiveType.Cube,
       new Vector3(c.x,ground+0.24f,c.z-radius-0.10f),
       new Vector3(Mathf.Min(width,0.30f)*0.7f,0.055f,0.02f));
   }
   // bumper corner reflectors + centre tow eye, front amber / rear red
   foreach(float sz in new[]{-1f,1f}) foreach(float sx in new[]{-1f,1f})
    batch.Add(sz>0f?amber:redLens,PrimitiveType.Cube,
      new Vector3(sx*(bodyHalf-0.18f),ground+0.40f,
                  sz>0f?max.z-0.015f:min.z+0.015f), // on the bumper face
      new Vector3(0.16f,0.055f,0.025f));
   batch.Add(dark,PrimitiveType.Cylinder,
     new Vector3(bodyHalf*0.45f,ground+0.30f,min.z+0.03f),
     new Vector3(0.07f,0.03f,0.07f),new Vector3(90f,0f,0f));
   // side marker lights along the flank (long vehicles get two a side)
   int markers=kind==VehicleKind.Trailer||kind==VehicleKind.Truck||
               kind==VehicleKind.Microbus?2:1;
   for(int i=0;i<markers;i++) foreach(float sx in new[]{-1f,1f})
    batch.Add(amber,PrimitiveType.Cube,
      new Vector3(sx*(bodyHalf+0.004f),ground+0.52f,
                  markers==1?halfL*0.55f:(i==0?halfL*0.62f:-halfL*0.62f)),
      new Vector3(0.018f,0.05f,0.13f));
   Color accent=new[]{new Color(.75f,.25f,.22f),new Color(.20f,.40f,.70f),
     new Color(.25f,.55f,.35f),new Color(.85f,.60f,.20f),
     new Color(.80f,.45f,.55f)}[rng.Next(5)];
   var accentMat=DetailMat(accent,0.55f);
   switch(kind){
    case VehicleKind.Taxi:
     // roof luggage bundle beside the sign on some cabs + door roundels
     if(rng.NextDouble()<0.35){
      batch.Add(accentMat,PrimitiveType.Sphere,new Vector3(0f,top-0.16f,-halfL*0.42f),
        new Vector3(0.95f,0.34f,0.85f));
      foreach(float dx in new[]{-0.28f,0.28f})
       batch.Add(dark,PrimitiveType.Cube,new Vector3(dx,top-0.16f,-halfL*0.42f),
         new Vector3(0.05f,0.37f,0.88f)); }
     foreach(float sx in new[]{-1f,1f})
      batch.Add(white,PrimitiveType.Cylinder,
        new Vector3(sx*(bodyHalf+0.006f),ground+0.78f,0.15f),
        new Vector3(0.30f,0.008f,0.30f),new Vector3(0f,0f,90f));
     break;
    case VehicleKind.Car: case VehicleKind.Police:
     if(kind==VehicleKind.Car&&rng.NextDouble()<0.22){ // roof box, strapped
      batch.Add(dark,PrimitiveType.Sphere,new Vector3(0f,top+0.10f,-0.1f),
        new Vector3(0.78f,0.34f,1.55f));
      batch.Add(chrome,PrimitiveType.Cube,new Vector3(0f,top+0.10f,-0.1f),
        new Vector3(0.80f,0.05f,0.06f)); }
     if(kind==VehicleKind.Car&&rng.NextDouble()<0.4) // rear-window sunshade
      batch.Add(dark,PrimitiveType.Cube,new Vector3(0f,top-0.30f,-halfL*0.50f),
        new Vector3(bodyHalf*1.45f,0.26f,0.02f),new Vector3(24f,0f,0f));
     if(kind==VehicleKind.Car) // shark-fin antenna (police top = light bar)
      batch.Add(dark,PrimitiveType.Cube,new Vector3(0f,top+0.045f,-halfL*0.58f),
        new Vector3(0.035f,0.10f,0.20f),new Vector3(-14f,0f,0f));
     break;
    case VehicleKind.Microbus: {
     // window curtains: valance + tie-back panels in a per-bus colour,
     // sitting just proud of the glass so they read from the street
     var curtain=DetailMat(new[]{new Color(.72f,.30f,.28f),new Color(.30f,.45f,.68f),
       new Color(.82f,.68f,.42f),new Color(.38f,.55f,.42f)}[rng.Next(4)],0.25f);
     foreach(float sx in new[]{-1f,1f}){
      batch.Add(curtain,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf+0.008f),ground+1.78f,-0.15f),
        new Vector3(0.02f,0.17f,3.1f));
      foreach(float cz in new[]{-1.55f,-0.5f,0.55f,1.45f})
       batch.Add(curtain,PrimitiveType.Cube,
         new Vector3(sx*(bodyHalf+0.008f),ground+1.50f,cz),
         new Vector3(0.02f,0.44f,0.30f)); }
     if(rng.NextDouble()<0.45){ // spare wheel on the rear door
      batch.Add(dark,PrimitiveType.Cylinder,
        new Vector3(-0.42f,ground+1.02f,-halfL-0.05f),
        new Vector3(0.62f,0.07f,0.62f),new Vector3(90f,0f,0f));
      batch.Add(chrome,PrimitiveType.Cylinder,
        new Vector3(-0.42f,ground+1.02f,-halfL-0.10f),
        new Vector3(0.30f,0.03f,0.30f),new Vector3(90f,0f,0f)); }
     if(rng.NextDouble()<0.35) // roof luggage beside the AC pod
      batch.Add(accentMat,PrimitiveType.Sphere,new Vector3(0f,ground+2.16f,halfL*0.62f),
        new Vector3(1.05f,0.36f,0.95f));
     break; }
    case VehicleKind.TukTuk: {
     // canopy fringe: alternating tassels along rear + side edges, the
     // decorated look Egyptian tuk-tuks actually run
     var fringeA=accentMat; var fringeB=white;
     for(int i=0;i<9;i++)
      batch.Add(i%2==0?fringeA:fringeB,PrimitiveType.Cube,
        new Vector3(-halfW*0.82f+i*halfW*0.205f,top-0.16f,-halfL*0.78f),
        new Vector3(0.075f,0.17f,0.025f));
     foreach(float sx in new[]{-1f,1f}) for(int i=0;i<6;i++)
      batch.Add(i%2==0?fringeB:fringeA,PrimitiveType.Cube,
        new Vector3(sx*(halfW-0.04f),top-0.16f,-halfL*0.72f+i*halfL*0.24f),
        new Vector3(0.025f,0.17f,0.075f));
     // rolled rear curtain + side step plates + front mudflap
     batch.Add(accentMat,PrimitiveType.Cylinder,
       new Vector3(0f,top-0.30f,-halfL*0.80f),
       new Vector3(halfW*1.55f,0.055f,0.055f),new Vector3(0f,0f,90f));
     foreach(float sx in new[]{-1f,1f})
      batch.Add(dark,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf+0.03f),ground+0.30f,-halfL*0.25f),
        new Vector3(0.20f,0.035f,0.55f));
     batch.Add(dark,PrimitiveType.Cube,new Vector3(0f,ground+0.20f,halfL*0.48f),
       new Vector3(0.24f,0.34f,0.03f));
     break; }
    default: // pickup/van/truck/trailer: rear underrun reflectors + load strap
     foreach(float sx in new[]{-1f,1f})
      batch.Add(white,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf-0.35f),ground+0.34f,min.z+0.015f),
        new Vector3(0.34f,0.07f,0.025f));
     if(kind==VehicleKind.Pickup&&rng.NextDouble()<0.5)
      batch.Add(accentMat,PrimitiveType.Cube,new Vector3(0f,top-0.28f,-halfL*0.55f),
        new Vector3(halfW*1.9f,0.045f,0.07f)); // strap over the bed load
     break;
   }
   batch.Flush(root);
  }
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
    case VehicleKind.Trailer: { // tractor + container (fallback primitives)
     Part(v,"Cab",PrimitiveType.Cube,new Vector3(0,0.75f,4.85f),new Vector3(2.2f,2.5f,1.8f),Color.white);
     Part(v,"Windshield",PrimitiveType.Cube,new Vector3(0,1.35f,5.72f),new Vector3(1.9f,0.9f,0.12f),Glass);
     Part(v,"Container",PrimitiveType.Cube,new Vector3(0,1.7f,-1.2f),new Vector3(2.44f,2.44f,8.8f),
       new Color(.05f,.43f,.47f));
     Wheels(v,0.95f,4.85f,-4.5f,0.52f,-0.18f); Lights(v,5.78f,-5.62f); Mirrors(v,1.5f,5.5f); break; }
    case VehicleKind.Van: { // panel van fallback
     Body(v,Color.white,2); Stripe(v,new Color(.15f,.55f,.27f)); break; }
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
   Part(v,"PlateF",PrimitiveType.Cube,new Vector3(0,-0.05f,len/2f+0.04f),new Vector3(0.62f,0.20f,0.04f),Color.white);
   foreach(float sx in new[]{-0.91f,0.91f}){ // door handles + side skirt
    foreach(float hz in new[]{0.55f,-0.55f})
     Part(v,"DoorHandle",PrimitiveType.Cube,new Vector3(sx,0.18f,hz),
          new Vector3(0.03f,0.05f,0.22f),Chrome);
    Part(v,"SideSkirt",PrimitiveType.Cube,new Vector3(sx,-0.42f,0),
         new Vector3(0.03f,0.16f,len*0.62f),new Color(.22f,.22f,.25f)); }
   Part(v,"Exhaust",PrimitiveType.Cube,new Vector3(0.55f,-0.42f,-len/2f-0.08f),
        new Vector3(0.09f,0.09f,0.22f),Chrome);
   var wiper=Part(v,"Wiper",PrimitiveType.Cube,
     new Vector3(-0.30f,0.62f,cabinZ+cabinLen/2f+0.03f),
     new Vector3(0.55f,0.025f,0.02f),Tyre);
   wiper.transform.rotation=Quaternion.Euler(0,0,18f);
   if(Random.value<0.5f) // roof antenna
    Part(v,"Antenna",PrimitiveType.Cube,
      new Vector3(0.62f,0.68f+cabinH,cabinZ-cabinLen/2f+0.15f),
      new Vector3(0.02f,0.42f,0.02f),Tyre);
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
    hub.transform.rotation=Quaternion.Euler(0,0,90f);
    // spoke cross on the outer face (2 cubes/wheel, reads at close range)
    Vector3 face=p+new Vector3(Mathf.Sign(p.x)*0.105f,0,0);
    var spokeC=new Color(.35f,.36f,.38f);
    Part(v,"SpokeV",PrimitiveType.Cube,face,new Vector3(0.02f,r*1.55f,0.07f),spokeC);
    Part(v,"SpokeH",PrimitiveType.Cube,face,new Vector3(0.02f,0.07f,r*1.55f),spokeC); }
   foreach(float sx in new[]{-x,x}) // mudflaps behind the rear wheels
    Part(v,"Mudflap",PrimitiveType.Cube,new Vector3(sx,y-0.05f,zr-r-0.06f),
         new Vector3(0.30f,0.42f,0.03f),Tyre); }
  static void Lights(GameObject v,float zf,float zr){
   foreach(float x in new[]{-0.6f,0.6f}){
    Part(v,"Headlight",PrimitiveType.Cube,new Vector3(x,0.05f,zf),new Vector3(0.38f,0.22f,0.08f),Head);
    Part(v,"Taillight",PrimitiveType.Cube,new Vector3(x,0.08f,zr),new Vector3(0.36f,0.20f,0.08f),Tail); } }
  static void Mirrors(GameObject v,float y,float z){
   foreach(float x in new[]{-0.98f,0.98f}){
    Part(v,"MirrorStalk",PrimitiveType.Cube,
         new Vector3(Mathf.Sign(x)*0.90f,y-0.06f,z),
         new Vector3(0.16f,0.04f,0.04f),Tyre);
    Part(v,"Mirror",PrimitiveType.Cube,new Vector3(x,y,z),new Vector3(0.10f,0.22f,0.16f),Tyre);
    Part(v,"MirrorGlass",PrimitiveType.Cube,new Vector3(x,y,z-0.085f),
         new Vector3(0.09f,0.18f,0.015f),new Color(.65f,.78f,.88f)); } }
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
  Vector3 prevPos; float swaySm, leanSm; bool posValid; // phase 19 ride sway
  static readonly Color[] Shirts={ new Color(.75f,.25f,.22f),new Color(.20f,.40f,.70f),
    new Color(.25f,.55f,.35f),new Color(.85f,.60f,.20f),new Color(.80f,.45f,.55f),new Color(.45f,.30f,.60f) };
  static readonly Color[] Skins={ new Color(.85f,.65f,.48f),new Color(.76f,.55f,.40f),new Color(.66f,.45f,.32f) };
  void Awake(){
   body=new GameObject("Passenger"); body.transform.SetParent(transform,false);
   body.transform.localPosition=new Vector3(0,0.55f,-0.78f);
   shirt=Part(body,"Torso",PrimitiveType.Capsule,new Vector3(0,0.55f,0),new Vector3(0.48f,0.58f,0.46f),Shirts[0]).GetComponent<Renderer>();
   Part(body,"Neck",PrimitiveType.Cylinder,new Vector3(0,1.08f,0.02f),new Vector3(0.16f,0.14f,0.16f),Skins[0]);
   head=Part(body,"Head",PrimitiveType.Sphere,new Vector3(0,1.28f,0.03f),
     new Vector3(0.32f,0.36f,0.34f),Skins[0]).GetComponent<Renderer>(); // phase19: was bobble 0.38 ball
   // face reads over the rider's shoulder: eyes/nose/mouth/ears
   var dark=new Color(.10f,.09f,.10f);
   foreach(float x in new[]{-0.065f,0.065f}){
    Part(body,"Eye",PrimitiveType.Sphere,new Vector3(x,1.32f,0.185f),Vector3.one*0.04f,dark);
    Part(body,"Ear",PrimitiveType.Sphere,new Vector3(x*2.45f,1.28f,0.03f),
         new Vector3(0.06f,0.10f,0.08f),Skins[0]); }
   Part(body,"Nose",PrimitiveType.Sphere,new Vector3(0,1.25f,0.20f),
        new Vector3(0.06f,0.09f,0.07f),Skins[0]);
   Part(body,"Mouth",PrimitiveType.Cube,new Vector3(0,1.16f,0.185f),
        new Vector3(0.08f,0.02f,0.025f),new Color(.45f,.28f,.24f));
   Part(body,"HairBack",PrimitiveType.Sphere,new Vector3(0,1.36f,-0.05f),
        new Vector3(0.35f,0.30f,0.33f),new Color(.12f,.09f,.07f));
   hijab=Part(body,"Hijab",PrimitiveType.Sphere,new Vector3(0,1.33f,-0.02f),new Vector3(0.44f,0.52f,0.44f),Shirts[4]);
   foreach(float x in new[]{-0.22f,0.22f}){ // bent legs + arms holding on
    var leg=Part(body,"Leg",PrimitiveType.Capsule,new Vector3(x,0.05f,0.22f),new Vector3(0.2f,0.42f,0.2f),new Color(.2f,.22f,.35f));
    leg.transform.rotation=Quaternion.Euler(55f,0,0);
    Part(body,"Knee",PrimitiveType.Sphere,new Vector3(x,0.02f,0.44f),
         Vector3.one*0.19f,new Color(.2f,.22f,.35f));
    var arm=Part(body,"Arm",PrimitiveType.Capsule,new Vector3(x*1.5f,0.5f,0.25f),new Vector3(0.16f,0.4f,0.16f),Skins[0]);
    arm.transform.rotation=Quaternion.Euler(50f,0,x>0?-12f:12f);
    // hands gripping the rider's waist / grab rail, fingers curled
    Part(body,"Hand",PrimitiveType.Sphere,new Vector3(x*1.35f,0.30f,0.52f),
         new Vector3(0.13f,0.10f,0.16f),Skins[0]);
    Part(body,"Fingers",PrimitiveType.Capsule,new Vector3(x*1.35f,0.26f,0.58f),
         new Vector3(0.045f,0.045f,0.045f),Skins[0]).transform.rotation=
         Quaternion.Euler(0f,0f,90f); }
   Part(body,"Zipper",PrimitiveType.Cube,new Vector3(0,0.55f,0.24f),
        new Vector3(0.035f,0.52f,0.02f),dark);
   foreach(float x in new[]{-0.22f,0.22f}) // shoes on the pegs
    Part(body,"Shoe",PrimitiveType.Cube,new Vector3(x,-0.22f,0.42f),
         new Vector3(0.15f,0.08f,0.28f),new Color(.15f,.15f,.17f));
   var strap=Part(body,"BagStrap",PrimitiveType.Cube,new Vector3(0,0.55f,0.26f),
     new Vector3(0.07f,0.55f,0.02f),new Color(.15f,.15f,.17f));
   strap.transform.rotation=Quaternion.Euler(0,0,35f);
   Part(body,"BackStripe",PrimitiveType.Cube,new Vector3(0,0.62f,-0.26f),
        new Vector3(0.40f,0.07f,0.025f),new Color(.88f,.90f,.92f));
   Part(body,"ScarfTrim",PrimitiveType.Cube,new Vector3(0,0.98f,0.02f),
        new Vector3(0.34f,0.09f,0.34f),new Color(.95f,.52f,.10f));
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
   // phase 19: passenger rides the bike instead of sitting rigid --
   // lean lags the turn (from lateral velocity change), small bob with
   // speed, breathing at a standstill; all exp-damped, no steps.
   float dt=Mathf.Min(Time.deltaTime,0.05f);
   if(show&&dt>0f){
    Vector3 pos=transform.position;
    if(posValid){
     Vector3 vel=(pos-prevPos)/dt;
     float lat=Vector3.Dot(vel,transform.right);
     float fwd=Vector3.Dot(vel,transform.forward);
     swaySm=Mathf.Lerp(swaySm,Mathf.Clamp(lat*1.6f,-7f,7f),1f-Mathf.Exp(-3.5f*dt));
     leanSm=Mathf.Lerp(leanSm,Mathf.Clamp(fwd*0.35f,0f,5f),1f-Mathf.Exp(-2.5f*dt));
     float bob=Mathf.Sin(Time.time*(4f+Mathf.Abs(fwd)*0.55f))*
       0.008f*Mathf.Clamp01(Mathf.Abs(fwd)/6f)
       +Mathf.Sin(Time.time*1.7f)*0.006f; // breathing
     body.transform.localPosition=new Vector3(0f,0.55f+bob,-0.78f);
     body.transform.localRotation=Quaternion.Euler(leanSm,swaySm*0.4f,-swaySm);
    }
    prevPos=pos; posValid=true;
   } else posValid=false;
  }
  static GameObject Part(GameObject parent,string name,PrimitiveType type,Vector3 pos,Vector3 scale,Color color){
   var go=GameObject.CreatePrimitive(type); go.name=name; go.transform.SetParent(parent.transform,false);
   go.transform.localPosition=pos; go.transform.localScale=scale;
   Object.Destroy(go.GetComponent<Collider>());
   go.GetComponent<Renderer>().sharedMaterial=PedestrianVariants.Mat(color); return go; }
 }
}
