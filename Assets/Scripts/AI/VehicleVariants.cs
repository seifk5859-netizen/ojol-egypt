using System.Collections.Generic; using UnityEngine; using OjolEgypt.Jobs; using OjolEgypt.UI;
namespace OjolEgypt.AI {
 // Traffic vehicles: hero Blender models for every kind (ArtSource/
 // build_traffic_vehicles.py) with per-instance paint tinting; the primitive
 // builders below remain as fallback if a model is missing from Resources.
 // Materials cached by colour.
 public static class VehicleVariants {
  public static int Phase106Trim; // p106 cargo rear-gate/side-strap detail counter
  // p60: no Color.black in the fleet palette -- p59 hud/night shots had
  // several pure-black flatbeds reading as cages. Charcoal replaces it
  // and the navy is lifted so dark paint still shows panel structure.
  // p61: charcoal/dark navy removed -- dark paint + dark trim read as
  // see-through cages against asphalt (p60 hud). Bright Egyptian street
  // palette: white/silver base, saturated red/blue/teal/orange/yellow.
 // p69 licensed-model harmonisation: Quaternius paint reads toy-like at
  // full saturation under the p61 colour grade (phase68 purple/yellow
  // cars). Sun-faded Egyptian fleet palette, no purple/neon.
 // p197 BIG LEAP 3: deeper saturated Egyptian fleet (p196 cars washed pale)
 static readonly Color[] CarColors={ new Color(.78f,.80f,.82f),new Color(.42f,.50f,.60f),
   new Color(.55f,.16f,.14f),new Color(.68f,.28f,.24f),new Color(.14f,.26f,.48f),
   new Color(.16f,.42f,.44f),new Color(.22f,.42f,.30f),new Color(.74f,.50f,.30f), // p214 de-neon green
   new Color(.82f,.64f,.30f),new Color(.30f,.12f,.18f),new Color(.20f,.24f,.34f),
   new Color(.62f,.52f,.38f) };
  static readonly Color Glass=new Color(.18f,.24f,.33f), Tyre=new Color(.14f,.14f,.15f), // p60 fallback glass/tyre lifted
    Chrome=new Color(.75f,.76f,.78f), Tail=new Color(.75f,.12f,.12f), Head=new Color(1f,.95f,.75f);
  public static Vector3 ColliderSize(VehicleKind k)=>k switch{
   VehicleKind.Trailer=>new Vector3(2.36f,3.7f,11.5f),
   VehicleKind.Truck=>new Vector3(2.16f,3.1f,7.0f), VehicleKind.TukTuk=>new Vector3(1.34f,1.7f,2.6f),
   VehicleKind.Microbus=>new Vector3(1.88f,2.2f,4.8f), VehicleKind.Pickup=>new Vector3(1.84f,1.9f,5.1f),
   VehicleKind.Van=>new Vector3(1.84f,2.0f,4.4f),
   _=>new Vector3(1.82f,1.7f,4.7f)}; // p215 collider=body, filtering gap real
  // Blender model per kind; cars/pickups/trucks roll a body variant so the
  // street doesn't read as one cloned sedan.
  public static string ModelName(VehicleKind k)=>k switch{
   VehicleKind.Car=>new[]{"CarSedan","CarSedan","CarHatch","CarSUV"}[Random.Range(0,4)],
   VehicleKind.Taxi=>"Taxi", VehicleKind.Police=>"Police",
   VehicleKind.Pickup=>Random.value<0.5f?"Pickup":"PickupLoad",
   VehicleKind.Truck=>"TruckBox",
   VehicleKind.Trailer=>"TrailerTruck", VehicleKind.Van=>Random.value<0.6f?"PanelVan":"CompactVan",
   VehicleKind.Microbus=>"Microbus", VehicleKind.TukTuk=>"TukTuk", _=>null};
  static readonly string[] PaintMats={"CarPaint","PickupPaint","TruckPaint","VanPaint"};
  // phase 19: paint clones pooled by source+colour+finish bucket, so a
  // street of same-colour cars shares one material instead of minting a
  // fresh clone per renderer per vehicle (48 vehicles x several panels).
  static readonly Dictionary<string,Material> PaintPool=new Dictionary<string,Material>();
  // ---- phase 32 hero finishes ---------------------------------------------
  // Built-in RP: _Glossiness is the live property (_Smoothness alone was a
  // no-op, so gloss buckets never landed). Every finish sets both.
  // Clearcoat feel without a clearcoat shader: high gloss + moderate
  // metallic gives a tinted env reflection over the paint colour, plus a
  // shared flake/dust multiplier texture (only where the FBX material has
  // no texture of its own, so liveries are never overwritten). Non-paint
  // FBX materials (glass/chrome/tyre/lens/plastic/fabric/reflective) are
  // upgraded by name through the same pool: one clone per source+finish,
  // shared by the whole fleet, no per-vehicle materials.
  static void SetFinish(Material m,float smooth,float metallic){
   if(m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness",smooth);
   if(m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness",smooth);
   if(m.HasProperty("_Metallic")) m.SetFloat("_Metallic",metallic); }
  static float Hash01(int x,int y,int seed){ unchecked{
   int h=x*374761393+y*668265263+seed*974634711; h=(h^(h>>13))*1274126177;
   return ((h^(h>>16))&0xffff)/65535f; } }
  static Texture2D flakeTex,treadTex,treadNorm,glassTex,fabricTex,fabricNorm;
  static Texture2D MakeTex(int s,bool linear,System.Func<int,int,Color> f){
   var t=new Texture2D(s,s,TextureFormat.RGB24,true,linear);
   t.wrapMode=TextureWrapMode.Repeat; t.filterMode=FilterMode.Bilinear;
   t.anisoLevel=4; var px=new Color[s*s];
   for(int y=0;y<s;y++) for(int x=0;x<s;x++) px[y*s+x]=f(x,y);
   t.SetPixels(px); t.Apply(true,true); return t; }
  static Texture2D HeightToNormal(int s,System.Func<int,int,float> h,float str){
   return MakeTex(s,true,(x,y)=>{
    float H(int xx,int yy)=>h(((xx%s)+s)%s,((yy%s)+s)%s);
    float dx=(H(x+1,y-1)+2f*H(x+1,y)+H(x+1,y+1))-(H(x-1,y-1)+2f*H(x-1,y)+H(x-1,y+1));
    float dy=(H(x-1,y+1)+2f*H(x,y+1)+H(x+1,y+1))-(H(x-1,y-1)+2f*H(x,y-1)+H(x+1,y-1));
    var n=new Vector3(-dx*str,-dy*str,4f).normalized;
    return new Color(n.x*.5f+.5f,n.y*.5f+.5f,n.z*.5f+.5f); }); }
  static void EnsureFinishTex(){
   if(flakeTex) return;
   var rng=new System.Random(3207);
   // paint flake + settled dust: near-white multiplier, mean ~0.97
   flakeTex=MakeTex(256,false,(x,y)=>{
    float dust=Hash01(x/32,y/32,7)*0.5f+Hash01(x/8,y/8,9)*0.5f;
    float n=0.99f-dust*0.055f+((float)rng.NextDouble()-0.5f)*0.02f;
    float sp=(float)rng.NextDouble();
    if(sp<0.05f) n+=0.07f; else if(sp<0.08f) n-=0.05f; // metallic flake
    return new Color(Mathf.Clamp01(n*1.01f),Mathf.Clamp01(n),Mathf.Clamp01(n*0.97f)); });
   // tyre tread: chevron blocks with recessed grooves (height -> normal)
   System.Func<int,int,float> treadH=(x,y)=>{
    float chev=Mathf.Abs(((x+y)%32)/32f-0.5f)+Mathf.Abs(((x-y)%32+32)%32/32f-0.5f);
    float groove=(x%32<4||chev>0.82f)?0f:1f;
    return groove*(0.75f+Hash01(x/4,y/4,13)*0.25f); };
   treadTex=MakeTex(128,false,(x,y)=>{
    float n=0.42f+treadH(x,y)*0.58f+((float)rng.NextDouble()-0.5f)*0.05f;
    return new Color(n,n,n*1.02f); });
   treadNorm=HeightToNormal(128,treadH,2.4f);
   // glass sky gradient + diagonal sheen (same read as city glass)
   glassTex=MakeTex(128,false,(x,y)=>{
    float v=y/128f;
    float sheen=Mathf.Clamp01(1f-Mathf.Abs((x*0.55f+y*0.85f)%128f-60f)/26f);
    float n=Mathf.Clamp01(0.20f+v*0.58f+sheen*sheen*0.55f);
    return new Color(n*0.94f,n,n*1.10f); });
   // fabric weave for seats/tarp/sackcloth
   System.Func<int,int,float> weaveH=(x,y)=>((x/2+y/2)%2)*0.7f+Hash01(x/16,y/16,17)*0.3f;
   fabricTex=MakeTex(128,false,(x,y)=>{
    float n=0.90f+weaveH(x,y)*0.10f+((float)rng.NextDouble()-0.5f)*0.03f;
    return new Color(n,n,n); });
   fabricNorm=HeightToNormal(128,weaveH,1.1f); }
  static void ApplyTex(Material m,Texture2D t,Texture2D norm,float rx,float ry,
                       float bump){
   if(m.mainTexture==null){ // never overwrite an authored livery texture
    if(m.HasProperty("_BaseMap")){ m.SetTexture("_BaseMap",t);
     m.SetTextureScale("_BaseMap",new Vector2(rx,ry)); }
    if(m.HasProperty("_MainTex")){ m.SetTexture("_MainTex",t);
     m.SetTextureScale("_MainTex",new Vector2(rx,ry)); }
    if(norm&&m.HasProperty("_BumpMap")){ m.SetTexture("_BumpMap",norm);
     m.SetTextureScale("_BumpMap",new Vector2(rx,ry));
     if(m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale",bump);
     m.EnableKeyword("_NORMALMAP"); } } }
  // Finish tag by FBX material name; null = leave the material alone.
  static string FinishTag(string n){
   if(n.StartsWith("Glass")&&n!="GlassTraffic"||n.StartsWith("DoorGlass")||
      n.StartsWith("MirrorGlass")||n.StartsWith("ShishaGlass")) return "glass";
   if(n.StartsWith("Chrome")||n.StartsWith("Aluminium")||n.StartsWith("Steel")||
      n.StartsWith("EngineAlloy")||n.Contains("BumperChrome")) return "chrome";
   if(n.StartsWith("Tyre")||n.Contains("KickRubber")) return "tyre";
   if(n.StartsWith("HeadlampLens")||n.StartsWith("DRL")||n.StartsWith("Bulb")||
      n.StartsWith("WarmLight")) return "headlens";
   if(n.StartsWith("TailLight")||n.StartsWith("TailRed")||n.StartsWith("Reflector")||
      n.StartsWith("Indicator")||n.StartsWith("Siren")) return "taillens";
   if(n.StartsWith("Reflective")||n.StartsWith("ReflectWhite")) return "reflect";
   if(n.StartsWith("SeatFabric")||n.StartsWith("SackCloth")||
      n.StartsWith("TarpCanvas")) return "fabric";
   if(n.Contains("Vinyl")||n.Contains("Leather")) return "vinyl";
   if(n.StartsWith("BlackPlastic")||n.StartsWith("Cladding")||
      n.StartsWith("BumperGrey")||n.StartsWith("CanopyBlack")||
      n.StartsWith("DashGrey")||n.StartsWith("DarkGrey")||
      n.StartsWith("NearBlack")||n.StartsWith("PanelGap")) return "plastic";
   if(n.StartsWith("TaxiPaint")||n.StartsWith("PolicePaint")||
      n.StartsWith("MicrobusBlue")||n.StartsWith("MicrobusWhite")||
      n.StartsWith("VanGreen")||n.StartsWith("ContainerTeal")||
      n.StartsWith("BusWhite")||n.StartsWith("CargoWhite")||
      n.StartsWith("TukTeal")||n.StartsWith("TukYellow")||
      n.StartsWith("KosharyRed")||n.StartsWith("HeroOrange")||
      n.StartsWith("HeroNavy")) return "fixedpaint";
   return null; }
  static Material FinishMat(Material src,string tag){
   string key=src.GetInstanceID()+"|"+tag;
   if(PaintPool.TryGetValue(key,out var pooled)) return pooled;
   EnsureFinishTex();
   pooled=new Material(src);
   switch(tag){
    case "glass": { Color gc=new Color(.16f,.28f,.45f); pooled.color=gc; // p197 deep sky glass
     if(pooled.HasProperty("_Color")) pooled.SetColor("_Color",gc);
     SetFinish(pooled,0.95f,0.55f); ApplyTex(pooled,glassTex,null,1f,1f,0f); break; }
    case "chrome": { Color cc=Color.Lerp(pooled.color,Color.white,0.45f); pooled.color=cc; if(pooled.HasProperty("_Color")) pooled.SetColor("_Color",cc); SetFinish(pooled,0.95f,1f); break; }
    case "tyre": SetFinish(pooled,0.18f,0f);
     // p60: authored tyre colour near 0.05 x tread multiplier read as
     // solid black blobs; floor it at dark grey so tread/shoulder show
     if(pooled.color.maxColorComponent<0.24f){ var tc=new Color(.17f,.17f,.18f); // p214 tyre shoulder reads
      pooled.color=tc; if(pooled.HasProperty("_Color")) pooled.SetColor("_Color",tc); }
     ApplyTex(pooled,treadTex,treadNorm,10f,2f,0.8f); break;
    case "headlens": SetFinish(pooled,0.90f,0.20f);
     pooled.EnableKeyword("_EMISSION");
     pooled.SetColor("_EmissionColor",pooled.color*0.48f); break;
    case "taillens": SetFinish(pooled,0.82f,0.10f);
     pooled.EnableKeyword("_EMISSION");
     pooled.SetColor("_EmissionColor",pooled.color*0.58f); break;
    case "reflect": SetFinish(pooled,0.60f,0.30f);
     pooled.EnableKeyword("_EMISSION");
     pooled.SetColor("_EmissionColor",pooled.color*0.48f); break;
    case "fabric": SetFinish(pooled,0.05f,0f);
     ApplyTex(pooled,fabricTex,fabricNorm,4f,4f,0.45f); break;
    case "vinyl": SetFinish(pooled,0.48f,0.05f);
     ApplyTex(pooled,fabricTex,fabricNorm,6f,6f,0.25f); break;
    case "plastic": SetFinish(pooled,0.34f,0.05f);
     // p60: BlackPlastic/NearBlack/CanopyBlack cage rails, bed frames
     // and cladding authored near-black turned pickups into black
     // skeletons (p59 hud right, night left). Lift dark plastic toward
     // warm grey; PanelGap stays dark so shut lines still read.
     if(!src.name.StartsWith("PanelGap")){
      float lum=pooled.color.maxColorComponent;
      float lift=lum<0.15f?0.48f:lum<0.30f?0.28f:0.10f;
      var pc=Color.Lerp(pooled.color,new Color(.34f,.34f,.36f),lift);
      pooled.color=pc; if(pooled.HasProperty("_Color")) pooled.SetColor("_Color",pc); }
     ApplyTex(pooled,flakeTex,null,6f,6f,0f); break;
    case "fixedpaint": SetFinish(pooled,0.92f,0.30f);
     ApplyTex(pooled,flakeTex,null,3f,3f,0f); break;
   }
   PaintPool[key]=pooled; return pooled; }
  // Recolour the paint material from an Egyptian street palette: mostly
  // white/silver/black, some colour. Taxi/police/microbus/tuk-tuk keep
  // their fixed liveries (no paint material by these names).
  public static void TintPaint(GameObject v){
   // p60 weighting: common branch was 1/3 near-black (fleet ~19% black);
   // now white 45% / silver 41% / charcoal 14% of that branch, so
   // charcoal is ~11% of the fleet and pure black is gone entirely.
   float pick=Random.value;
   Color c=Random.value<0.20f?(pick<0.32f?new Color(.88f,.89f,.90f) // p214 less washed white fleet
     :pick<0.78f?new Color(.66f,.70f,.75f):new Color(.34f,.46f,.62f))
     :CarColors[Random.Range(0,CarColors.Length)]; // p197 colour majority
   float gloss=Random.value; // one finish per vehicle, not per panel
   int glossBucket=gloss<0.18f?0:gloss<0.65f?1:2;
   Color paint=glossBucket==0?Color.Lerp(c,Color.white,0.10f):c; // sun-faded
   foreach(var r in v.GetComponentsInChildren<Renderer>(true)){
    var ms=r.sharedMaterials; bool changed=false;
    for(int i=0;i<ms.Length;i++){
     if(ms[i]==null) continue;
     bool slotDone=false;
     foreach(var pn in PaintMats) if(ms[i].name.StartsWith(pn)){
      string key=ms[i].GetInstanceID()+"|"+paint.r.ToString("F2")+","+
        paint.g.ToString("F2")+","+paint.b.ToString("F2")+"|"+glossBucket;
      if(!PaintPool.TryGetValue(key,out var pooled)){
       pooled=new Material(ms[i]); pooled.color=paint;
       if(pooled.HasProperty("_Color")) pooled.SetColor("_Color",paint);
       // phase32 clearcoat: sun-faded bucket stays satin, fresh paint
       // gets a hard env reflection over the colour + flake/dust tex
       EnsureFinishTex();
       SetFinish(pooled,glossBucket==0?0.55f:glossBucket==1?0.78f:0.92f,
                        glossBucket==0?0.10f:glossBucket==1?0.18f:0.26f); // p197 clearcoat depth
       ApplyTex(pooled,flakeTex,null,3f,3f,0f);
       PaintPool[key]=pooled; }
      ms[i]=pooled; changed=true; slotDone=true; break; }
     if(!slotDone){ // phase32: glass/chrome/tyre/lens/etc by material name
      string tag=FinishTag(ms[i].name);
      if(tag!=null){ ms[i]=FinishMat(ms[i],tag); changed=true; } } }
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
   string key=c.r.ToString("F2")+","+c.g.ToString("F2")+","+c.b.ToString("F2")+","+c.a.ToString("F2")+"|"+smooth.ToString("F2"); // p219 alpha in key
   if(!DetailMats.TryGetValue(key,out var m)){
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    m.color=c;
    if(c.a<0.999f){ // p219 transparent detail (contact shadows)
      if(m.HasProperty("_Surface")) m.SetFloat("_Surface",1f);
      if(m.HasProperty("_Mode")) m.SetFloat("_Mode",3f);
      m.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
      m.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
      m.SetInt("_ZWrite",0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
      m.EnableKeyword("_ALPHABLEND_ON");
      m.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent; }
    // phase32: _Glossiness is live in built-in RP; chrome-like smoothness
    // means real metal, mid gloss is paint, low gloss stays dielectric
    SetFinish(m,smooth,smooth>=0.7f?0.9f:smooth>=0.55f?0.35f:smooth*0.3f);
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
   public void Flush(Transform root,string name="P19Trim"){
    foreach(var kv in byMat){
     var go=new GameObject(name); go.transform.SetParent(root,false);
     var mesh=new Mesh{name=name+"Mesh"};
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

  // ---- phase 20 proportion pass -------------------------------------------
  // User judged the hero fleet boxy vs Ojol Life: sedan hood/trunk read
  // as one slab, wheels small/thin, microbus a flat slab, headlights
  // floating squares at night. The Blender sources are out of scope
  // here, so proportions are corrected at spawn: the model child is
  // scaled per kind (wider stance, slightly shorter/lower body so the
  // cabin sits in the mass instead of on a plank), wheels are fattened
  // (radial + width, tucked in, lifted so the contact patch stays on
  // the ground), and a merged trim batch (arch lips, flush light
  // bands, valances, shut lines, pillars, microbus window band +
  // route sign) integrates the faces. Scaling is axis-mapped: each
  // local axis takes the factor of the vehicle axis it points along,
  // so FBX import orientation does not matter. Wheel radial factors
  // are equal on both radial axes, so spin stays shear-free.
  static void ScaleAlongAxes(Transform t,Transform refT,float fx,float fy,float fz){
   Vector3 ls=t.localScale; float[] f={fx,fy,fz};
   Vector3[] axes={refT.right,refT.up,refT.forward};
   for(int i=0;i<3;i++){
    Vector3 unit=i==0?Vector3.right:i==1?Vector3.up:Vector3.forward;
    Vector3 dir=t.TransformDirection(unit).normalized;
    int best=0; float bestDot=-1f;
    for(int a=0;a<3;a++){ float d=Mathf.Abs(Vector3.Dot(dir,axes[a]));
     if(d>bestDot){ bestDot=d; best=a; } }
    ls[i]*=f[best]; }
   t.localScale=ls; }
  static string ApplyProportions(Transform root,VehicleKind kind,
                                 List<Transform> wheels){
   string model=null;
   foreach(Transform child in root){
    if(child.localScale.magnitude<10f) continue; // hero FBX child (x100)
    model=child.name;
    // (width, height, length): wider + a touch shorter/lower
    Vector3 f=model switch{
     "CarSedan" or "Taxi" or "Police"=>new Vector3(1.035f,0.99f,0.965f),
     "CarHatch"=>new Vector3(1.03f,0.97f,0.99f),
     "CarSUV"=>new Vector3(1.02f,0.97f,0.98f),
     "Pickup" or "PickupLoad"=>new Vector3(1.02f,0.98f,0.97f),
     "Microbus"=>new Vector3(1.03f,0.985f,0.98f),
     "TukTuk"=>new Vector3(1.04f,0.98f,0.97f),
     "PanelVan"=>new Vector3(1.025f,0.98f,0.98f),
     "TruckBox" or "TruckTarp"=>new Vector3(1.02f,0.99f,0.98f),
     "TrailerTruck"=>new Vector3(1.01f,0.99f,0.99f),
     _=>Vector3.one};
    ScaleAlongAxes(child,root,f.x,f.y,f.z);
    break; }
   if(model==null) return null; // primitive fallback: built to size below
   // police light bar / taxi sign read oversized on the roof: slim them
   foreach(var t in root.GetComponentsInChildren<Transform>(true)){
    if(t.name=="SirenR"||t.name=="SirenB")
     ScaleAlongAxes(t,root,0.94f,0.82f,0.92f);
    else if(t.name=="TaxiSign")
     ScaleAlongAxes(t,root,0.95f,0.90f,0.95f); }
   float radial=kind switch{VehicleKind.Car=>1.055f,VehicleKind.Taxi=>1.055f,
     VehicleKind.Police=>1.055f,VehicleKind.Microbus=>1.05f,
     VehicleKind.Pickup=>1.045f,VehicleKind.Van=>1.045f,
     VehicleKind.TukTuk=>1.04f,_=>1.03f};
   float widthF=kind switch{VehicleKind.Car=>1.18f,VehicleKind.Taxi=>1.18f,
     VehicleKind.Police=>1.18f,VehicleKind.Microbus=>1.15f,
     VehicleKind.Pickup=>1.12f,VehicleKind.Van=>1.14f,
     VehicleKind.TukTuk=>1.12f,_=>1.06f};
   float tuck=kind switch{VehicleKind.Pickup=>0.04f,VehicleKind.Truck=>0.04f,
     VehicleKind.Trailer=>0.04f,VehicleKind.TukTuk=>0.01f,_=>0.03f};
   foreach(var wheel in wheels){
    float radius=0.34f;
    foreach(var r in wheel.GetComponentsInChildren<Renderer>(true))
     radius=Mathf.Max(radius,r.bounds.size.y*0.5f);
    ScaleAlongAxes(wheel,root,widthF,radial,radial);
    Vector3 c=root.InverseTransformPoint(wheel.position);
    float side=Mathf.Abs(c.x)>0.15f?Mathf.Sign(c.x):0f;
    wheel.position+=root.up*(radius*(radial-1f))
                    -root.right*(side*tuck); }
   return model; }
  // Merged phase-20 trim: everything is a cube in the shared-material
  // batch (arch lips 7/wheel, the rest ~30 boxes = well under 1k tris
  // and no new draw calls beyond the batch's per-material meshes).
  static void AddPhase20Trim(DetailBatch batch,VehicleKind kind,string model,
    float ground,float top,Vector3 min,Vector3 max,float bodyHalf,float halfL,
    List<(Vector3 c,float r)> wheelInfo,Color accent){
   var dark=DetailMat(new Color(.40f,.41f,.45f)); // p60 trim lifted
   var cladding=DetailMat(new Color(.48f,.49f,.52f)); // p60
   var chrome=DetailMat(new Color(.62f,.64f,.68f),0.75f);
   var white=DetailMat(new Color(.93f,.94f,.95f),0.5f);
   var accentMat=DetailMat(accent,0.55f);
   bool car=kind==VehicleKind.Car||kind==VehicleKind.Taxi||
            kind==VehicleKind.Police;
   // wheel-arch lips: thick dark arc hugging each tyre so the fatter
   // wheel fills the arch instead of floating in a thin tube outline
   foreach(var (c,r) in wheelInfo){
    if(Mathf.Abs(c.x)<0.15f) continue; // tuk-tuk front wheel
    float side=Mathf.Sign(c.x), R=r+0.05f;
    for(int i=0;i<7;i++){ float a=Mathf.Lerp(-72f,72f,i/6f)*Mathf.Deg2Rad;
     batch.Add(cladding,PrimitiveType.Cube,
       new Vector3(side*(bodyHalf-0.012f),c.y+Mathf.Cos(a)*R,
                   c.z+Mathf.Sin(a)*R),
       new Vector3(0.040f,0.038f,R*0.46f), // p60 thinner arch lip
       new Vector3(a*Mathf.Rad2Deg,0f,0f)); } }
   if(kind==VehicleKind.TukTuk){
    // front apron panel + canopy side rails + rear stripe: breaks the
    // plain cowl/canopy slabs without touching the fringe detail
    batch.Add(accentMat,PrimitiveType.Cube,
      new Vector3(0f,ground+0.72f,max.z-0.10f),
      new Vector3(bodyHalf*1.15f,0.34f,0.04f),new Vector3(10f,0f,0f));
    foreach(float sx in new[]{-1f,1f})
     batch.Add(dark,PrimitiveType.Cube,
       new Vector3(sx*(bodyHalf+0.01f),top-0.10f,-halfL*0.18f),
       new Vector3(0.03f,0.045f,halfL*1.25f));
    batch.Add(white,PrimitiveType.Cube,
      new Vector3(0f,ground+0.62f,min.z+0.03f),
      new Vector3(bodyHalf*1.5f,0.09f,0.03f));
    return; }
   // flush front/rear light bands: a dark panel set just behind the
   // lens faces, so at night the lit lenses sit IN a housing band
   // instead of reading as floating squares; chrome strip + lower
   // valance tie the bumper into the body, plate gets a frame lip.
   float bandY=kind switch{VehicleKind.Microbus=>0.97f,
     VehicleKind.Pickup=>0.90f,VehicleKind.Van=>1.00f,
     VehicleKind.Truck=>1.02f,VehicleKind.Trailer=>1.02f,_=>0.72f};
   float insetF=kind switch{VehicleKind.Microbus=>0.17f,
     VehicleKind.Pickup=>0.12f,VehicleKind.Van=>0.13f,_=>0.105f};
   if(kind!=VehicleKind.Trailer){
    batch.Add(dark,PrimitiveType.Cube,
      new Vector3(0f,ground+bandY,max.z-insetF),
      new Vector3(bodyHalf*1.74f,0.26f,0.035f));
    batch.Add(chrome,PrimitiveType.Cube,
      new Vector3(0f,ground+bandY-0.16f,max.z-insetF+0.012f),
      new Vector3(bodyHalf*1.60f,0.035f,0.03f)); }
   if(car||kind==VehicleKind.Pickup||kind==VehicleKind.Van){
    float tailY=car?0.76f:kind==VehicleKind.Pickup?0.88f:0.98f;
    batch.Add(dark,PrimitiveType.Cube,
      new Vector3(0f,ground+tailY,min.z+0.10f),
      new Vector3(bodyHalf*1.70f,0.24f,0.035f)); }
   foreach(float sz in new[]{-1f,1f}){ // valances front + rear
    if(kind==VehicleKind.Trailer&&sz>0f) continue;
    batch.Add(cladding,PrimitiveType.Cube,
      new Vector3(0f,ground+0.27f,sz>0f?max.z-0.13f:min.z+0.13f),
      new Vector3(bodyHalf*1.72f,0.20f,0.05f)); }
   // plate frame lips (hero plates are decals; the lip gives depth)
   float plateYF=car?0.52f:0.46f, plateYR=car?0.68f:0.72f;
   if(kind!=VehicleKind.Trailer&&kind!=VehicleKind.Truck){
    foreach(var (py,pz) in new[]{(plateYF,max.z-0.012f),
                                 (plateYR,min.z+0.012f)}){
     batch.Add(dark,PrimitiveType.Cube,new Vector3(0f,ground+py-0.135f,pz),
       new Vector3(0.52f,0.035f,0.025f));
     batch.Add(dark,PrimitiveType.Cube,new Vector3(0f,ground+py+0.135f,pz),
       new Vector3(0.52f,0.035f,0.025f)); } }
   if(car||kind==VehicleKind.Pickup){
    // rocker shadow strip + door shut lines + chrome handles +
    // glasshouse pillars: the slab flank gains panel structure
    foreach(float sx in new[]{-1f,1f}){
     batch.Add(cladding,PrimitiveType.Cube,
       new Vector3(sx*(bodyHalf-0.015f),ground+0.30f,0f),
       new Vector3(0.04f,0.13f,halfL*1.02f));
     float[] shut=car?new[]{0.39f,-0.02f,-0.43f}:new[]{0.42f,0.02f};
     foreach(float fz in shut)
      batch.Add(dark,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf+0.004f),ground+0.63f,fz*halfL),
        new Vector3(0.014f,0.54f,0.02f));
     float[] handles=car?new[]{0.06f,-0.38f}:new[]{0.08f};
     foreach(float fz in handles)
      batch.Add(chrome,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf+0.008f),ground+0.86f,fz*halfL),
        new Vector3(0.02f,0.035f,0.17f));
     bool suv=model=="CarSUV";
     float pillarY=ground+(suv?1.36f:kind==VehicleKind.Pickup?1.42f:1.17f);
     float[] pillars=suv?new[]{0.38f,0.05f,-0.55f}
       :kind==VehicleKind.Pickup?new[]{0.40f,-0.02f}
       :new[]{0.36f,-0.03f,-0.40f};
     foreach(float fz in pillars)
      batch.Add(dark,PrimitiveType.Cube,
        new Vector3(sx*bodyHalf*0.885f,pillarY,fz*halfL),
        new Vector3(0.028f,suv?0.56f:0.46f,0.075f)); }
    // hood shut lines + trunk lip: hood and deck read as panels with
    // a ratio, not one continuous slab top
    foreach(float sx in new[]{-1f,1f})
     batch.Add(dark,PrimitiveType.Cube,
       new Vector3(sx*bodyHalf*0.64f,ground+(car?0.93f:1.085f),halfL*0.70f),
       new Vector3(0.018f,0.014f,halfL*0.44f),new Vector3(3f,0f,0f));
    if(model=="CarSedan"||model=="Taxi"||model=="Police")
     batch.Add(cladding,PrimitiveType.Cube,
       new Vector3(0f,ground+0.90f,-halfL*0.88f),
       new Vector3(bodyHalf*1.38f,0.035f,0.15f),new Vector3(-6f,0f,0f));
    if(kind==VehicleKind.Pickup) // bed rail caps + side steps
     foreach(float sx in new[]{-1f,1f}){
      batch.Add(dark,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf-0.035f),ground+1.13f,-halfL*0.62f),
        new Vector3(0.055f,0.032f,halfL*0.64f)); // p60 thinner bed rail cap
      batch.Add(cladding,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf+0.02f),ground+0.33f,halfL*0.28f),
        new Vector3(0.17f,0.04f,0.95f)); }
   }
   if(kind==VehicleKind.Microbus){
    // window band: rubber seals top/bottom + pillars over the glass,
    // side route sign below the windows, door outlines -- the flat
    // slab side becomes a glazed band over a panelled lower body
    foreach(float sx in new[]{-1f,1f}){
     foreach(float sy in new[]{1.885f,1.225f})
      batch.Add(dark,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf+0.005f),ground+sy,-0.10f),
        new Vector3(0.02f,0.05f,3.55f));
     foreach(float pz in new[]{-1.55f,-0.50f,0.55f,1.45f})
      batch.Add(dark,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf+0.005f),ground+1.555f,pz),
        new Vector3(0.022f,0.62f,0.075f));
     batch.Add(white,PrimitiveType.Cube, // route sign board
       new Vector3(sx*(bodyHalf+0.010f),ground+1.06f,halfL*0.16f),
       new Vector3(0.02f,0.27f,1.18f));
     batch.Add(accentMat,PrimitiveType.Cube,
       new Vector3(sx*(bodyHalf+0.022f),ground+1.155f,halfL*0.16f),
       new Vector3(0.012f,0.07f,1.18f));
     for(int i=0;i<4;i++) // route digit bars
      batch.Add(dark,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf+0.022f),ground+1.00f,
                    halfL*0.16f-0.36f+i*0.24f),
        new Vector3(0.012f,0.11f,0.13f));
     foreach(float fz in new[]{0.83f,0.59f,0.14f,-0.39f}) // door edges
      batch.Add(dark,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf+0.004f),ground+0.72f,fz*halfL),
        new Vector3(0.014f,1.02f,0.02f));
     batch.Add(chrome,PrimitiveType.Cube,
       new Vector3(sx*(bodyHalf+0.008f),ground+1.12f,halfL*0.64f),
       new Vector3(0.02f,0.04f,0.18f)); }
   }
   if(kind==VehicleKind.Truck||kind==VehicleKind.Trailer){
    // side guard rails + rear underrun chevron bar + cab step
    foreach(float sx in new[]{-1f,1f}){
     foreach(float sy in new[]{0.52f,0.74f})
      batch.Add(chrome,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf-0.02f),ground+sy,-halfL*0.28f),
        new Vector3(0.035f,0.045f,halfL*0.95f));
     batch.Add(cladding,PrimitiveType.Cube,
       new Vector3(sx*(bodyHalf+0.03f),ground+0.34f,halfL*0.72f),
       new Vector3(0.20f,0.045f,0.55f));
     // p82 cargo flank was one beige slab (p81 hud): vertical stakes,
     // two rub rails and a darker lower skirt break the panel up
     foreach(float rz in new[]{-0.78f,-0.52f,-0.26f,0f,0.10f})
      batch.Add(dark,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf+0.035f),ground+1.78f,rz*halfL),
        new Vector3(0.04f,1.55f,0.09f));
     foreach(float ry in new[]{1.18f,2.38f})
      batch.Add(dark,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf+0.035f),ground+ry,-halfL*0.34f),
        new Vector3(0.04f,0.06f,halfL*0.92f));
     batch.Add(cladding,PrimitiveType.Cube,
       new Vector3(sx*(bodyHalf+0.004f),ground+0.92f,-halfL*0.34f),
       new Vector3(0.016f,0.34f,halfL*0.92f));
     batch.Add(accentMat,PrimitiveType.Cube,
       new Vector3(sx*(bodyHalf+0.038f),ground+2.02f,-halfL*0.34f),
       new Vector3(0.045f,0.16f,halfL*0.55f)); } // painted fleet band
    for(int i=0;i<6;i++)
     batch.Add(i%2==0?accentMat:white,PrimitiveType.Cube,
       new Vector3(-bodyHalf*0.75f+i*bodyHalf*0.30f,ground+0.44f,
                   min.z+0.035f),
       new Vector3(bodyHalf*0.28f,0.13f,0.03f),new Vector3(0f,0f,24f));
   }
   if(kind==VehicleKind.Van) // sliding-door rail + shut line + handle
    foreach(float sx in new[]{-1f,1f}){
     batch.Add(dark,PrimitiveType.Cube,
       new Vector3(sx*(bodyHalf+0.004f),ground+1.22f,-halfL*0.30f),
       new Vector3(0.014f,0.03f,halfL*0.85f));
     batch.Add(dark,PrimitiveType.Cube,
       new Vector3(sx*(bodyHalf+0.004f),ground+0.85f,halfL*0.18f),
       new Vector3(0.014f,1.15f,0.02f));
     batch.Add(chrome,PrimitiveType.Cube,
       new Vector3(sx*(bodyHalf+0.008f),ground+1.08f,halfL*0.10f),
       new Vector3(0.02f,0.04f,0.18f)); }
  }
  public static void AddCloseUpDetail(GameObject v,VehicleKind kind){
   if(v.transform.Find("P47Trim")||v.transform.Find("P58Body")) return; // once per vehicle (p58: trim merged into P58Body)
   if(v.transform.Find("P19Trim")||v.transform.Find("P27Trim")){
    // p40 upgrade path: pooled/scene vehicles already carry P19-P39;
    // add only the new trim instead of duplicating every batch
    Transform r40=v.transform;
    Vector3 mn=new Vector3(1e9f,1e9f,1e9f),mx=-mn;
    foreach(var rd in v.GetComponentsInChildren<Renderer>(true)){
     LocalBounds(r40,rd,out var lo,out var hi);
     mn=Vector3.Min(mn,lo); mx=Vector3.Max(mx,hi); }
    if(mn.x>1e8f) return;
    float bh=kind switch{VehicleKind.Microbus=>0.96f,VehicleKind.TukTuk=>0.68f,
      VehicleKind.Truck=>1.10f,VehicleKind.Trailer=>1.20f,
      VehicleKind.Pickup=>0.95f,VehicleKind.Van=>0.94f,_=>0.94f};
    float hl=ColliderSize(kind).z*0.5f*0.97f;
    bool big=kind==VehicleKind.Microbus||kind==VehicleKind.Van||kind==VehicleKind.Truck;
    var up=new DetailBatch();
    var chr=DetailMat(new Color(.62f,.64f,.68f),0.75f);
    var drk=DetailMat(new Color(.42f,.43f,.47f),0.35f); // p60
    if(!v.transform.Find("P40Trim")){ // p41: don't duplicate p40 on pooled vehicles
    up.Add(chr,PrimitiveType.Cube,new Vector3(0f,mn.y+0.48f,mx.z+0.012f),
      new Vector3(0.58f,0.16f,0.02f));
    if(kind!=VehicleKind.TukTuk) foreach(float sx in new[]{ -1f,1f }){
     up.Add(drk,PrimitiveType.Cube,new Vector3(sx*bh*0.34f,mn.y+(big?1.58f:1.06f),mx.z-0.55f),
       new Vector3(0.42f,0.025f,0.03f),new Vector3(0f,0f,sx*18f));
     up.Add(drk,PrimitiveType.Cube,new Vector3(sx*(bh+0.008f),mn.y+(big?1.18f:0.88f),hl*0.18f),
       new Vector3(0.018f,0.045f,0.30f));
     up.Add(drk,PrimitiveType.Cube,new Vector3(sx*(bh+0.008f),mn.y+(big?1.18f:0.88f),-hl*0.38f),
       new Vector3(0.018f,0.045f,0.30f)); } }
    if(!v.transform.Find("P41Trim")){
    up.Add(drk,PrimitiveType.Cube,new Vector3(0f,mn.y+0.30f,mx.z+0.01f),new Vector3(bh*1.15f,0.07f,0.02f)); // p41 lower grille shadow
    up.Add(chr,PrimitiveType.Cube,new Vector3(0f,mn.y+0.48f,mn.z-0.012f),new Vector3(0.58f,0.16f,0.02f)); // p41 rear plate
    foreach(float sx in new[]{ -1f,1f })
     up.Add(drk,PrimitiveType.Cube,new Vector3(sx*(bh+0.006f),mn.y+0.28f,0f),
       new Vector3(0.016f,0.06f,hl*1.25f)); } // p41 skirt shadow
    if(!v.transform.Find("P41Trim")) up.Flush(r40,"P41Trim"); // p43 no duplicate trim on upgrade
    // p42: mudflaps, rear reflector strip, amber side repeaters
    var up42=new DetailBatch();
    var red=DetailMat(new Color(.62f,.10f,.10f),0.5f);
    var amb=DetailMat(new Color(.85f,.48f,.10f),0.5f);
    foreach(float sx in new[]{ -1f,1f }){
     up42.Add(drk,PrimitiveType.Cube,new Vector3(sx*bh*0.80f,mn.y+0.20f,-hl*0.78f),
       new Vector3(0.34f,0.40f,0.03f)); // rear mudflap
     up42.Add(amb,PrimitiveType.Cube,new Vector3(sx*(bh+0.008f),mn.y+(big?1.05f:0.82f),hl*0.62f),
       new Vector3(0.018f,0.07f,0.16f)); } // side repeater
    up42.Add(red,PrimitiveType.Cube,new Vector3(0f,mn.y+0.62f,mn.z-0.012f),
      new Vector3(bh*1.05f,0.06f,0.02f)); // rear reflector strip
    if(!v.transform.Find("P42Trim")) up42.Flush(r40,"P42Trim");
    // p43: fog lamps, chrome window sill, roof antenna fin
    var up43=new DetailBatch();
    var fog=DetailMat(new Color(.95f,.88f,.62f),0.6f);
    foreach(float sx in new[]{ -1f,1f }){
     up43.Add(fog,PrimitiveType.Cube,new Vector3(sx*bh*0.62f,mn.y+0.38f,mx.z+0.012f),
       new Vector3(0.22f,0.10f,0.02f)); // fog lamp
     up43.Add(chr,PrimitiveType.Cube,new Vector3(sx*(bh+0.008f),mn.y+(big?1.42f:1.02f),0f),
       new Vector3(0.018f,0.035f,hl*1.15f)); } // window sill chrome
    up43.Add(drk,PrimitiveType.Cube,new Vector3(0f,mx.y+0.05f,-hl*0.55f),
      new Vector3(0.05f,0.12f,0.28f)); // antenna fin
    if(!v.transform.Find("P43Trim")) up43.Flush(r40,"P43Trim");
    // p44: chrome exhaust tip, rear wiper, side rub strip
    var up44=new DetailBatch();
    up44.Add(chr,PrimitiveType.Cylinder,new Vector3(bh*0.55f,mn.y+0.22f,mn.z-0.05f),
      new Vector3(0.11f,0.07f,0.11f),new Vector3(90f,0f,0f)); // exhaust tip
    up44.Add(drk,PrimitiveType.Cube,new Vector3(bh*0.22f,mn.y+(big?1.62f:1.18f),mn.z+0.28f),
      new Vector3(0.46f,0.025f,0.03f),new Vector3(0f,0f,-16f)); // rear wiper
    foreach(float sx in new[]{ -1f,1f })
     up44.Add(drk,PrimitiveType.Cube,new Vector3(sx*(bh+0.008f),mn.y+(big?0.92f:0.72f),0f),
       new Vector3(0.018f,0.055f,hl*1.30f)); // side rub strip
    if(!v.transform.Find("P44Trim")) up44.Flush(r40,"P44Trim");
    // p45: door handles, fuel flap, front plate screws, mirror caps --
    // close-up shot vehicles read as smooth slabs at door height
    var up45=new DetailBatch();
    foreach(float sx in new[]{ -1f,1f }){
     up45.Add(chr,PrimitiveType.Cube,new Vector3(sx*(bh+0.010f),mn.y+(big?1.28f:0.98f),hl*0.22f),
       new Vector3(0.02f,0.035f,0.20f)); // front door handle
     up45.Add(chr,PrimitiveType.Cube,new Vector3(sx*(bh+0.010f),mn.y+(big?1.28f:0.98f),-hl*0.28f),
       new Vector3(0.02f,0.035f,0.20f)); // rear door handle
     up45.Add(drk,PrimitiveType.Cube,new Vector3(sx*(bh+0.012f),mn.y+(big?1.52f:1.22f),hl*0.72f),
       new Vector3(0.05f,0.16f,0.26f)); } // mirror cap
    up45.Add(drk,PrimitiveType.Cylinder,new Vector3(-(bh+0.008f),mn.y+(big?1.05f:0.88f),-hl*0.62f),
      new Vector3(0.16f,0.015f,0.16f),new Vector3(0f,0f,90f)); // fuel flap
    if(!v.transform.Find("P45Trim")) up45.Flush(r40,"P45Trim");
    // p46: mirror arms connect caps to body (caps floated in p45 closeup),
    // full-length side skirt grounds the slab, bumper rub strips
    var up46=new DetailBatch();
    foreach(float sx in new[]{ -1f,1f }){
     up46.Add(drk,PrimitiveType.Cube,new Vector3(sx*(bh-0.03f),mn.y+(big?1.50f:1.20f),hl*0.72f),
       new Vector3(0.14f,0.035f,0.05f)); // mirror arm
     up46.Add(drk,PrimitiveType.Cube,new Vector3(sx*(bh+0.004f),mn.y+0.20f,0f),
       new Vector3(0.02f,0.14f,hl*1.45f)); } // side skirt
    up46.Add(drk,PrimitiveType.Cube,new Vector3(0f,mn.y+0.42f,mx.z+0.008f),new Vector3(bh*1.55f,0.07f,0.02f));
    up46.Add(drk,PrimitiveType.Cube,new Vector3(0f,mn.y+0.42f,mn.z-0.008f),new Vector3(bh*1.55f,0.07f,0.02f));
    if(!v.transform.Find("P46Trim")) up46.Flush(r40,"P46Trim");
    // p47: wheel-arch lips + front mudflaps + plate lamp break the
    // slab side / plain rear seen in p46 closeup and night shots
    var up47=new DetailBatch();
    foreach(float sx in new[]{ -1f,1f }) foreach(float wz in new[]{ hl*0.62f,-hl*0.62f }){
     up47.Add(drk,PrimitiveType.Cube,new Vector3(sx*(bh+0.006f),mn.y+0.72f,wz),
       new Vector3(0.018f,0.07f,0.92f)); // arch lip
     up47.Add(drk,PrimitiveType.Cube,new Vector3(sx*bh*0.80f,mn.y+0.20f,wz-0.52f),
       new Vector3(0.32f,0.38f,0.03f)); } // mudflap behind wheel
    up47.Add(chr,PrimitiveType.Cube,new Vector3(0f,mn.y+0.60f,mn.z-0.012f),
      new Vector3(0.34f,0.045f,0.02f)); // rear plate lamp
    up47.Flush(r40,"P47Trim"); return; }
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
   string model=ApplyProportions(root,kind,wheels); // phase 20
   // Phase 68: Quaternius CC0 cars are complete rounded bodies; the
   // p19-p67 trim overlay was built to clad the boxy procedural bodies
   // and reads as a floating cage around these. Proportions above
   // still apply; trim/discs do not.
   if(model=="CarSedan"||model=="CarHatch"||model=="CarSUV"||
      model=="Taxi"||model=="Police") return;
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
   if(model!=null){ // phase 20: flank/length after proportion scaling
    bodyHalf*=kind switch{VehicleKind.Microbus=>1.03f,VehicleKind.TukTuk=>1.04f,
      VehicleKind.Truck=>1.02f,VehicleKind.Trailer=>1.01f,
      VehicleKind.Pickup=>1.02f,VehicleKind.Van=>1.025f,_=>1.035f};
    halfL*=kind switch{VehicleKind.Microbus=>0.98f,VehicleKind.TukTuk=>0.97f,
      VehicleKind.Truck=>0.98f,VehicleKind.Trailer=>0.99f,
      VehicleKind.Pickup=>0.97f,VehicleKind.Van=>0.98f,_=>0.965f}; }
   var batch=new DetailBatch();
   var dark=DetailMat(new Color(.40f,.41f,.45f)); // p60 trim lifted
   var chrome=DetailMat(new Color(.62f,.64f,.68f),0.75f);
   var redLens=DetailMat(new Color(.72f,.10f,.10f),0.65f);
   var amber=DetailMat(new Color(.92f,.52f,.10f),0.65f);
   var white=DetailMat(new Color(.93f,.94f,.95f),0.5f);
   var wheelInfo=new List<(Vector3,float)>();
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
    wheelInfo.Add((c,radius));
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
     new Color(.52f,.34f,.38f)}[rng.Next(5)]; // p48 muted plum, was candy pink
   var accentMat=DetailMat(accent,0.55f);
   switch(kind){
    case VehicleKind.Taxi:
     // roof luggage bundle beside the sign on some cabs + door roundels
     if(rng.NextDouble()<0.45){ // p48 real luggage: rack + 2 strapped suitcases (was pink sphere blob)
      float lz=-halfL*0.42f, ry=top-0.34f;
      foreach(float dx in new[]{-0.42f,0.42f})
       batch.Add(dark,PrimitiveType.Cube,new Vector3(dx,ry,lz),new Vector3(0.035f,0.035f,0.92f)); // p60 thinner rack rails
      foreach(float dz in new[]{-0.38f,0.38f})
       batch.Add(dark,PrimitiveType.Cube,new Vector3(0f,ry,lz+dz),new Vector3(0.92f,0.035f,0.035f)); // p60 thinner crossbars
      var caseB=DetailMat(new Color(.24f,.30f,.42f),0.4f);
      foreach(var (cx,cm) in new[]{(-0.25f,accentMat),(0.25f,caseB)}){
       batch.Add(cm,PrimitiveType.Cube,new Vector3(cx,ry+0.17f,lz),new Vector3(0.46f,0.28f,0.74f)); // suitcase
       batch.Add(dark,PrimitiveType.Cube,new Vector3(cx,ry+0.17f,lz),new Vector3(0.48f,0.05f,0.76f)); // lid seam
       foreach(float dz in new[]{-0.20f,0.20f})
        batch.Add(dark,PrimitiveType.Cube,new Vector3(cx,ry+0.18f,lz+dz),new Vector3(0.48f,0.30f,0.05f)); // straps
       batch.Add(chrome,PrimitiveType.Cube,new Vector3(cx,ry+0.34f,lz),new Vector3(0.20f,0.035f,0.05f)); } // handle
     }
     foreach(float sx in new[]{-1f,1f})
      batch.Add(white,PrimitiveType.Cylinder,
        new Vector3(sx*(bodyHalf+0.006f),ground+0.78f,0.15f),
        new Vector3(0.30f,0.008f,0.30f),new Vector3(0f,0f,90f));
     break;
    case VehicleKind.Car: case VehicleKind.Police:
     if(kind==VehicleKind.Car&&rng.NextDouble()<0.22){ // roof box, strapped
      batch.Add(dark,PrimitiveType.Cube,new Vector3(0f,top+0.08f,-0.1f),
        new Vector3(0.76f,0.30f,1.50f)); // p48 roof box slab, was sphere
      batch.Add(chrome,PrimitiveType.Cube,new Vector3(0f,top+0.08f,-0.1f),
        new Vector3(0.78f,0.04f,1.52f)); // lid seam
      foreach(float dz in new[]{-0.45f,0.25f})
       batch.Add(chrome,PrimitiveType.Cube,new Vector3(0f,top+0.09f,-0.1f+dz),
         new Vector3(0.78f,0.32f,0.05f)); } // straps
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
     if(rng.NextDouble()<0.45){ // p48 roof suitcases beside AC pod (was sphere blob)
      float lz2=halfL*0.62f, ry2=ground+2.02f;
      foreach(float dx in new[]{-0.48f,0.48f})
       batch.Add(dark,PrimitiveType.Cube,new Vector3(dx,ry2,lz2),new Vector3(0.05f,0.05f,1.0f));
      var caseC=DetailMat(new Color(.45f,.30f,.20f),0.4f);
      foreach(var (cx,cm) in new[]{(-0.28f,accentMat),(0.28f,caseC)}){
       batch.Add(cm,PrimitiveType.Cube,new Vector3(cx,ry2+0.17f,lz2),new Vector3(0.52f,0.28f,0.82f));
       batch.Add(dark,PrimitiveType.Cube,new Vector3(cx,ry2+0.17f,lz2),new Vector3(0.54f,0.05f,0.84f));
       foreach(float dz in new[]{-0.22f,0.22f})
        batch.Add(dark,PrimitiveType.Cube,new Vector3(cx,ry2+0.18f,lz2+dz),new Vector3(0.54f,0.30f,0.05f));
       batch.Add(chrome,PrimitiveType.Cube,new Vector3(cx,ry2+0.34f,lz2),new Vector3(0.22f,0.035f,0.05f)); } }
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
   // Phase 22 load/identity trim (phase21-closeup: pickup cargo was
   // three bare toy boxes; taxi flank plain white/orange).
   if(kind==VehicleKind.Pickup){
    // two cross straps + side net rails + corner posts over the bed
    foreach(float fz in new[]{-0.42f,-0.72f})
     batch.Add(dark,PrimitiveType.Cube,
       new Vector3(0f,top-0.18f,fz*halfL),
       new Vector3(halfW*1.68f,0.035f,0.07f)); // dark strap, inside bed width
    foreach(float sx in new[]{-1f,1f}){
     batch.Add(dark,PrimitiveType.Cube,
       new Vector3(sx*(bodyHalf-0.02f),ground+1.28f,-halfL*0.58f),
       new Vector3(0.026f,0.030f,halfL*0.58f)); // p60 thinner net rail
     foreach(float fz in new[]{-0.32f,-0.84f})
      batch.Add(dark,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf-0.02f),ground+1.18f,fz*halfL),
        new Vector3(0.034f,0.42f,0.034f)); } // p60 thinner corner posts
    foreach(float sx in new[]{-1f,1f}){ // p82 bed flank ribs+rail, was beige slab
     foreach(float rz in new[]{-0.80f,-0.60f,-0.40f})
      batch.Add(dark,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf+0.04f),ground+1.02f,rz*halfL),
        new Vector3(0.045f,0.52f,0.09f));
     batch.Add(accentMat,PrimitiveType.Cube,
       new Vector3(sx*(bodyHalf+0.045f),ground+1.16f,-halfL*0.60f),
       new Vector3(0.05f,0.10f,halfL*0.52f)); }
    foreach(float sx in new[]{-1f,1f}) // flush tailgate reflectors
     batch.Add(redLens,PrimitiveType.Cube,
       new Vector3(sx*bodyHalf*0.62f,ground+0.78f,min.z+0.015f),
       new Vector3(0.22f,0.06f,0.02f));
   }
   if(kind==VehicleKind.Taxi)
    foreach(float sx in new[]{-1f,1f}) for(int i=0;i<8;i++)
     batch.Add(i%2==0?dark:white,PrimitiveType.Cube,
       new Vector3(sx*(bodyHalf+0.006f),ground+0.58f,-halfL*0.62f+i*halfL*0.175f),
       new Vector3(0.016f,0.13f,halfL*0.16f)); // checker band
   if(kind==VehicleKind.Microbus){
    // rear door seam + handle + high brake strip (rear was a slab)
    batch.Add(dark,PrimitiveType.Cube,new Vector3(0f,ground+1.25f,min.z+0.02f),
      new Vector3(0.025f,1.55f,0.03f));
    batch.Add(chrome,PrimitiveType.Cube,new Vector3(0.16f,ground+1.15f,min.z+0.03f),
      new Vector3(0.20f,0.04f,0.03f));
    batch.Add(redLens,PrimitiveType.Cube,new Vector3(0f,top-0.18f,min.z+0.02f),
      new Vector3(bodyHalf*1.1f,0.07f,0.03f));
   }
   AddPhase20Trim(batch,kind,model,ground,top,min,max,bodyHalf,halfL,
                  wheelInfo,accent); // phase 20
   batch.Flush(root);
   // ---- phase 23 grounding + panel depth ------------------------------
   // phase22-closeup: pickup/taxi floated on flat grey (soft dir shadow
   // only), flanks were one slab, pickup bed a bare tray with toy cargo.
   // A merged contact-shadow disc grounds every vehicle; a flank
   // character crease + lower door inset give the side a panel read;
   // pickup gets a ribbed bed floor/inner walls/tailgate panel, cars a
   // recessed grille + lens blocks, everyone an exhaust + fuel flap.
   var b23=new DetailBatch();
   var shadowMat=DetailMat(new Color(.05f,.05f,.06f,.45f),0.05f); // p219 alpha core, not a plate
   var shadowHalo=DetailMat(new Color(.08f,.08f,.09f,.28f),0.05f); // p219 alpha halo
   var clad23=DetailMat(new Color(.46f,.47f,.50f),0.35f); // p60
   b23.Add(shadowHalo,PrimitiveType.Cylinder,
     new Vector3(0f,ground+0.012f,0f),
     new Vector3(bodyHalf*2.18f,0.008f,halfL*2.02f));
   b23.Add(shadowMat,PrimitiveType.Cylinder,
     new Vector3(0f,ground+0.020f,0f),
     new Vector3(bodyHalf*1.96f,0.010f,halfL*1.86f));
   if(kind!=VehicleKind.TukTuk) foreach(float sx in new[]{-1f,1f}){
    float creaseY=kind==VehicleKind.Microbus?ground+1.14f
      :kind==VehicleKind.Pickup?ground+0.82f:ground+0.74f;
    b23.Add(chrome,PrimitiveType.Cube,
      new Vector3(sx*(bodyHalf+0.006f),creaseY,-halfL*0.04f),
      new Vector3(0.016f,0.028f,halfL*1.42f)); // character crease
    b23.Add(clad23,PrimitiveType.Cube,
      new Vector3(sx*(bodyHalf-0.010f),ground+0.42f,-halfL*0.04f),
      new Vector3(0.035f,0.20f,halfL*1.30f)); // lower door cladding
    b23.Add(dark,PrimitiveType.Cylinder, // fuel flap, rear flank
      new Vector3(sx*(bodyHalf+0.004f),ground+0.88f,-halfL*0.72f),
      new Vector3(0.15f,0.008f,0.15f),new Vector3(0f,0f,90f)); }
   bool car23=kind==VehicleKind.Car||kind==VehicleKind.Taxi||kind==VehicleKind.Police;
   if(car23){ // recessed grille + lens blocks
    b23.Add(dark,PrimitiveType.Cube,
      new Vector3(0f,ground+0.66f,max.z-0.035f),
      new Vector3(bodyHalf*1.02f,0.20f,0.05f));
    foreach(float sx in new[]{-1f,1f}){
     b23.Add(white,PrimitiveType.Cube,
       new Vector3(sx*bodyHalf*0.68f,ground+0.72f,max.z-0.025f),
       new Vector3(bodyHalf*0.42f,0.13f,0.045f));
     b23.Add(amber,PrimitiveType.Cube,
       new Vector3(sx*bodyHalf*0.88f,ground+0.72f,max.z-0.025f),
       new Vector3(bodyHalf*0.14f,0.13f,0.045f)); } }
   if(kind==VehicleKind.Pickup){ // ribbed bed floor + inner walls
    b23.Add(clad23,PrimitiveType.Cube,
      new Vector3(0f,ground+0.99f,-halfL*0.58f),
      new Vector3(bodyHalf*1.72f,0.045f,halfL*0.60f));
    for(int i=0;i<6;i++) b23.Add(dark,PrimitiveType.Cube,
      new Vector3(0f,ground+1.025f,-halfL*0.84f+i*halfL*0.105f),
      new Vector3(bodyHalf*1.66f,0.02f,0.045f)); // bed ribs
    foreach(float sx in new[]{-1f,1f}) b23.Add(clad23,PrimitiveType.Cube,
      new Vector3(sx*(bodyHalf-0.055f),ground+1.06f,-halfL*0.58f),
      new Vector3(0.04f,0.20f,halfL*0.60f)); // inner bed wall
    b23.Add(clad23,PrimitiveType.Cube, // tailgate inset + handle
      new Vector3(0f,ground+0.94f,min.z+0.018f),
      new Vector3(bodyHalf*1.45f,0.30f,0.035f));
    b23.Add(chrome,PrimitiveType.Cube,
      new Vector3(0f,ground+1.06f,min.z+0.04f),
      new Vector3(0.34f,0.045f,0.03f)); }
   if(kind!=VehicleKind.TukTuk) // exhaust tip under the rear valance
    b23.Add(chrome,PrimitiveType.Cylinder,
      new Vector3(bodyHalf*0.55f,ground+0.20f,min.z+0.02f),
      new Vector3(0.09f,0.10f,0.09f),new Vector3(90f,0f,0f));
   b23.Flush(root,"P23Trim");
   // ---- phase 24 hand-finished vehicle trim --------------------------
   // phase23-closeup: taxi/pickup flanks still slab-sided, wheels plain
   // discs, glasshouse unframed. Door shut-lines + handles, window
   // chrome, mirror stalks, wheel-arch lips, tyre sidewall rings +
   // hub spokes, rear wiper, roof rails (van/microbus), mudflaps.
   var b24=new DetailBatch();
   bool car24=car23||kind==VehicleKind.Pickup;
   if(kind!=VehicleKind.TukTuk) foreach(float sx in new[]{-1f,1f}){
    float fx=sx*(bodyHalf+0.008f);
    // door shut-lines (front + rear door) and handles
    foreach(float dz in new[]{halfL*0.30f,-halfL*0.08f,-halfL*0.46f})
     if(car24||kind==VehicleKind.Microbus||kind==VehicleKind.Van)
      b24.Add(dark,PrimitiveType.Cube,new Vector3(fx,ground+0.82f,dz),
        new Vector3(0.014f,0.78f,0.022f));
    foreach(float dz in new[]{halfL*0.16f,-halfL*0.24f})
     if(car24) b24.Add(chrome,PrimitiveType.Cube,
       new Vector3(fx,ground+1.02f,dz),new Vector3(0.02f,0.045f,0.24f));
    // window chrome beltline + B-pillar
    float beltY=kind==VehicleKind.Microbus?ground+1.34f:ground+1.16f;
    b24.Add(chrome,PrimitiveType.Cube,new Vector3(fx,beltY,-halfL*0.05f),
      new Vector3(0.016f,0.035f,halfL*1.15f));
    if(car24) b24.Add(dark,PrimitiveType.Cube,
      new Vector3(fx,ground+1.34f,-halfL*0.08f),
      new Vector3(0.016f,0.42f,0.07f));
    // mirror stalk + housing at the A-pillar
    b24.Add(dark,PrimitiveType.Cube,
      new Vector3(sx*(bodyHalf+0.07f),ground+1.22f,halfL*0.34f),
      new Vector3(0.16f,0.035f,0.035f));
    b24.Add(dark,PrimitiveType.Cube,
      new Vector3(sx*(bodyHalf+0.17f),ground+1.26f,halfL*0.34f),
      new Vector3(0.07f,0.20f,0.30f));
    b24.Add(chrome,PrimitiveType.Cube,
      new Vector3(sx*(bodyHalf+0.17f),ground+1.26f,halfL*0.34f-0.16f),
      new Vector3(0.06f,0.16f,0.02f));
   }
   foreach(var (wc,wr) in wheelInfo){ // arch lip + sidewall ring + spokes
    float side=wc.x>=0f?1f:-1f;
    if(Mathf.Abs(wc.x)<0.15f) continue;
    for(int i=0;i<5;i++){ float a=Mathf.PI*(0.08f+i*0.21f);
     b24.Add(clad23,PrimitiveType.Cube,
       new Vector3(side*(bodyHalf+0.01f),wc.y+Mathf.Sin(a)*(wr+0.07f),
                   wc.z+Mathf.Cos(a)*(wr+0.07f)),
       new Vector3(0.05f,0.09f,0.20f),new Vector3(-a*Mathf.Rad2Deg+90f,0f,0f)); }
    b24.Add(clad23,PrimitiveType.Cylinder,
      new Vector3(wc.x+side*0.115f,wc.y,wc.z),
      new Vector3(wr*1.55f,0.012f,wr*1.55f),new Vector3(0f,0f,90f));
    for(int i=0;i<5;i++){ float a=i/5f*Mathf.PI*2f;
     b24.Add(chrome,PrimitiveType.Cube,
       new Vector3(wc.x+side*0.125f,wc.y+Mathf.Sin(a)*wr*0.34f,
                   wc.z+Mathf.Cos(a)*wr*0.34f),
       new Vector3(0.02f,wr*0.52f,0.055f),new Vector3(-a*Mathf.Rad2Deg,0f,0f)); }
    if(wc.z<0f) b24.Add(dark,PrimitiveType.Cube, // mudflap behind rear wheel
      new Vector3(wc.x,ground+0.22f,wc.z-wr-0.16f),
      new Vector3(0.30f,0.42f,0.035f));
   }
   if(car23){ // rear wiper + high brake light + boot shut-line
    b24.Add(dark,PrimitiveType.Cube,
      new Vector3(bodyHalf*0.30f,top-0.42f,min.z+0.10f),
      new Vector3(0.035f,0.55f,0.03f),new Vector3(0f,0f,38f));
    b24.Add(redLens,PrimitiveType.Cube,
      new Vector3(0f,top-0.24f,min.z+0.06f),
      new Vector3(bodyHalf*0.8f,0.055f,0.03f));
    b24.Add(dark,PrimitiveType.Cube,
      new Vector3(0f,ground+0.98f,min.z+0.015f),
      new Vector3(bodyHalf*1.55f,0.025f,0.025f)); }
   if(kind==VehicleKind.Microbus||kind==VehicleKind.Van)
    foreach(float sx in new[]{-1f,1f}){ // roof rails + posts
     b24.Add(chrome,PrimitiveType.Cube,
       new Vector3(sx*bodyHalf*0.72f,top+0.09f,-halfL*0.05f),
       new Vector3(0.05f,0.05f,halfL*1.25f));
     foreach(float pz in new[]{-0.55f,0f,0.55f})
      b24.Add(dark,PrimitiveType.Cube,
        new Vector3(sx*bodyHalf*0.72f,top+0.03f,pz*halfL),
        new Vector3(0.05f,0.09f,0.05f)); }
   if(kind==VehicleKind.TukTuk){ // chrome front guard + decorated mudguard
    b24.Add(chrome,PrimitiveType.Cube,new Vector3(0f,ground+0.55f,halfL*0.86f),
      new Vector3(bodyHalf*1.15f,0.05f,0.05f));
    foreach(float sx in new[]{-1f,1f})
     b24.Add(chrome,PrimitiveType.Cube,
       new Vector3(sx*bodyHalf*0.55f,ground+0.42f,halfL*0.86f),
       new Vector3(0.05f,0.30f,0.05f)); }
   b24.Flush(root,"P24Trim");
   // ---- phase 25 vehicle life -------------------------------------------
   // side repeaters, sill steps, pickup cargo straps over the load,
   // microbus destination board, tuk-tuk rear mudguard stripe.
   var b25=new DetailBatch();
   if(kind!=VehicleKind.TukTuk) foreach(float sx in new[]{-1f,1f}){
    float fx=sx*(bodyHalf+0.01f);
    b25.Add(amber,PrimitiveType.Cube,new Vector3(fx,ground+0.92f,halfL*0.42f),
      new Vector3(0.02f,0.07f,0.16f)); // side repeater
    b25.Add(clad23,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.05f),ground+0.30f,-halfL*0.02f),
      new Vector3(0.14f,0.06f,halfL*1.05f)); // sill step / running board
   }
   if(kind==VehicleKind.Pickup) foreach(float sz in new[]{-0.78f,-0.38f})
    b25.Add(dark,PrimitiveType.Cube,new Vector3(0f,ground+1.42f,sz*halfL),
      new Vector3(bodyHalf*1.78f,0.05f,0.09f)); // cargo straps over load
   if(kind==VehicleKind.Microbus){
    b25.Add(white,PrimitiveType.Cube,new Vector3(0f,top-0.28f,max.z-0.02f),
      new Vector3(bodyHalf*1.25f,0.30f,0.04f)); // destination board
    b25.Add(dark,PrimitiveType.Cube,new Vector3(0f,top-0.28f,max.z+0.005f),
      new Vector3(bodyHalf*1.05f,0.10f,0.02f)); }
   if(kind==VehicleKind.TukTuk)
    b25.Add(amber,PrimitiveType.Cube,new Vector3(0f,ground+0.52f,min.z+0.03f),
      new Vector3(bodyHalf*1.5f,0.09f,0.03f)); // rear reflector stripe
   b25.Flush(root,"P25Trim");
   // ---- phase 27 vehicle quality -----------------------------------------
   // Second depth layer over the P20/P23/P24/P25 trim, stepped proud of
   // it so nothing z-fights: dark wheel-arch trims, side skirts, mirror
   // stalks+caps, exhaust rim+inner, front/rear plate recesses, door
   // handle recesses + panel seams, head/tail lens housings+insets.
   // Part budget: arch <=12 (2 segments/wheel past 4 wheels, tuk-tuk
   // front wheel skipped) + 12 flank + 2 exhaust + 4 plate + 8 lens
   // = <=38/vehicle, merged per material like the earlier batches.
   if(!root.Find("P27Trim")){ // once per vehicle (under the P19 guard)
   var b27=new DetailBatch();
   var trim27=DetailMat(new Color(.38f,.39f,.43f),0.30f); // p60 master trim: was near-black on every vehicle
   var lens27=DetailMat(new Color(1f,.96f,.82f),0.80f);
   var plate27=DetailMat(new Color(.90f,.92f,.94f),0.45f);
   bool car27=car23||kind==VehicleKind.Pickup;
   bool big27=kind==VehicleKind.Truck||kind==VehicleKind.Trailer;
   int archSeg=wheelInfo.Count>4?2:3;
   foreach(var (wc,wr) in wheelInfo){ // dark arch trim over the P24 lip
    if(Mathf.Abs(wc.x)<0.15f) continue; // tuk-tuk front wheel
    float side=Mathf.Sign(wc.x), R=wr+0.10f;
    for(int i=0;i<archSeg;i++){
     float a=(archSeg==2?55f+i*70f:35f+i*55f)*Mathf.Deg2Rad;
     b27.Add(trim27,PrimitiveType.Cube,
       new Vector3(side*(bodyHalf+0.028f),wc.y+Mathf.Sin(a)*R,
                   wc.z+Mathf.Cos(a)*R),
       new Vector3(0.06f,0.075f,R*0.88f),
       new Vector3(-a*Mathf.Rad2Deg+90f,0f,0f)); } }
   float mirrorY=ground+(kind==VehicleKind.TukTuk?1.30f
     :kind==VehicleKind.Truck?1.85f:kind==VehicleKind.Trailer?2.05f:1.26f);
   float mirrorZ=kind==VehicleKind.TukTuk?halfL*0.48f
     :kind==VehicleKind.Truck?halfL*0.80f
     :kind==VehicleKind.Trailer?halfL*0.84f:halfL*0.34f;
   // tuk-tuk/truck/trailer have no usable P24 housing at mirror height,
   // so their cap is the full housing; the rest get a chrome top cap
   bool fullCap=kind==VehicleKind.TukTuk||big27;
   float handleY=ground+(kind==VehicleKind.TukTuk?0.88f
     :kind==VehicleKind.Microbus?1.16f:kind==VehicleKind.Van?1.10f
     :kind==VehicleKind.Truck?1.42f:kind==VehicleKind.Trailer?1.62f:1.02f);
   float[] handleZ=car27?new[]{halfL*0.16f,-halfL*0.24f}
     :new[]{kind switch{VehicleKind.TukTuk=>-halfL*0.05f,
       VehicleKind.Microbus=>halfL*0.64f,VehicleKind.Van=>halfL*0.52f,
       VehicleKind.Truck=>halfL*0.74f,VehicleKind.Trailer=>halfL*0.82f,
       _=>halfL*0.16f}};
   float seamY=ground+(kind==VehicleKind.Microbus?1.00f
     :kind==VehicleKind.Truck?0.92f:kind==VehicleKind.Trailer?1.05f:0.56f);
   float seamZ=big27?handleZ[0]:-halfL*0.04f;
   float seamLen=halfL*(car27?0.95f:kind==VehicleKind.Microbus?1.25f
     :big27?0.35f:0.70f);
   float skirtY=ground+(big27?0.30f:0.22f);
   float skirtZ=big27?-halfL*0.08f:0f;
   float skirtLen=halfL*(kind==VehicleKind.TukTuk?0.85f:big27?0.95f:1.02f);
   foreach(float sx in new[]{-1f,1f}){
    float fx=sx*(bodyHalf+0.006f);
    b27.Add(trim27,PrimitiveType.Cube, // side skirt under the P25 sill
      new Vector3(sx*(bodyHalf+0.012f),skirtY,skirtZ),
      new Vector3(0.055f,0.13f,skirtLen));
    b27.Add(dark,PrimitiveType.Cube, // angled lower mirror stalk
      new Vector3(sx*(bodyHalf+0.07f),mirrorY-0.13f,mirrorZ),
      new Vector3(0.17f,0.035f,0.04f),new Vector3(0f,0f,sx*16f));
    b27.Add(fullCap?trim27:chrome,PrimitiveType.Cube, // mirror cap
      new Vector3(sx*(bodyHalf+0.17f),
                  fullCap?mirrorY:mirrorY+0.125f,mirrorZ),
      new Vector3(0.095f,fullCap?0.24f:0.055f,0.34f));
    foreach(float hz in handleZ) // handle recess behind the P24 handle
     b27.Add(trim27,PrimitiveType.Cube,new Vector3(fx,handleY,hz),
       new Vector3(0.018f,0.09f,0.30f));
    b27.Add(dark,PrimitiveType.Cube, // lower door / panel seam hint
      new Vector3(fx,seamY,seamZ),new Vector3(0.014f,0.02f,seamLen));
   }
   // exhaust tip: chrome rim ring with a dark inner bore stepped out
   float exS=big27?1.35f:kind==VehicleKind.TukTuk?0.8f:1f;
   float exX=bodyHalf*(big27?0.60f:0.55f);
   float exY=ground+(kind==VehicleKind.TukTuk?0.18f:big27?0.26f:0.20f);
   b27.Add(chrome,PrimitiveType.Cylinder,
     new Vector3(exX,exY,min.z-0.005f),
     new Vector3(0.11f*exS,0.03f,0.11f*exS),new Vector3(90f,0f,0f));
   b27.Add(trim27,PrimitiveType.Cylinder,
     new Vector3(exX,exY,min.z-0.04f),
     new Vector3(0.065f*exS,0.06f,0.065f*exS),new Vector3(90f,0f,0f));
   // plate recesses: dark well + stepped plate face, front and rear
   float plateYF27=ground+(car23?0.52f:kind==VehicleKind.TukTuk?0.55f:0.46f);
   float plateYR27=ground+(car23?0.68f:big27?0.55f:0.72f);
   foreach(var (py,front) in new[]{(plateYF27,true),(plateYR27,false)}){
    float pz=front?max.z:min.z, dir=front?1f:-1f;
    b27.Add(trim27,PrimitiveType.Cube,new Vector3(0f,py,pz-dir*0.004f),
      new Vector3(0.58f,0.27f,0.035f));
    b27.Add(plate27,PrimitiveType.Cube,new Vector3(0f,py,pz+dir*0.014f),
      new Vector3(0.47f,0.18f,0.028f)); }
   // lens depth: dark housing stepped behind a proud lens inset
   float headY=ground+(kind==VehicleKind.Microbus?0.97f
     :kind==VehicleKind.Pickup?0.90f:kind==VehicleKind.Van?1.00f
     :big27?1.02f:kind==VehicleKind.TukTuk?0.78f:0.72f);
   float tailY=ground+(car23?0.76f:kind==VehicleKind.Pickup?0.88f
     :kind==VehicleKind.Van?0.98f:kind==VehicleKind.Microbus?1.02f
     :big27?0.72f:0.70f);
   float headZ=max.z-(car23?0.045f:0.075f), tailZ=min.z+0.045f;
   if(kind==VehicleKind.TukTuk){ // single centre headlight
    b27.Add(trim27,PrimitiveType.Cube,new Vector3(0f,headY,headZ),
      new Vector3(0.34f,0.21f,0.05f));
    b27.Add(lens27,PrimitiveType.Cube,new Vector3(0f,headY,headZ+0.035f),
      new Vector3(0.26f,0.14f,0.04f)); }
   foreach(float sx in new[]{-1f,1f}){
    if(kind!=VehicleKind.TukTuk){
     b27.Add(trim27,PrimitiveType.Cube,
       new Vector3(sx*bodyHalf*0.68f,headY,headZ),
       new Vector3(bodyHalf*0.48f,0.21f,0.05f));
     b27.Add(lens27,PrimitiveType.Cube,
       new Vector3(sx*bodyHalf*0.68f,headY,headZ+0.035f),
       new Vector3(bodyHalf*0.38f,0.14f,0.04f)); }
    b27.Add(trim27,PrimitiveType.Cube,
      new Vector3(sx*bodyHalf*0.70f,tailY,tailZ),
      new Vector3(bodyHalf*0.36f,0.24f,0.05f));
    b27.Add(redLens,PrimitiveType.Cube,
      new Vector3(sx*bodyHalf*0.70f,tailY,tailZ-0.035f),
      new Vector3(bodyHalf*0.27f,0.16f,0.04f)); }
   b27.Flush(root,"P27Trim");
   // p29: chrome window strip, mudflaps, antenna, bumper scuff strip
   if(!root.Find("P29Trim")){
    var b29=new DetailBatch();
    float winY=ground+(kind==VehicleKind.TukTuk?1.18f:big27?1.72f:1.14f);
    foreach(float sx in new[]{-1f,1f}){
     b29.Add(chrome,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.008f),winY,0f),
       new Vector3(0.02f,0.035f,halfL*1.05f));
     foreach(var (wc,wr) in wheelInfo) if(Mathf.Abs(wc.x)>0.15f&&Mathf.Sign(wc.x)==sx)
      b29.Add(trim27,PrimitiveType.Cube,new Vector3(sx*(bodyHalf-0.02f),ground+0.16f,wc.z-wr-0.06f),
        new Vector3(0.28f,0.32f,0.03f)); }
    b29.Add(trim27,PrimitiveType.Cylinder,new Vector3(bodyHalf*0.72f,ground+1.62f,halfL*0.55f),
      new Vector3(0.025f,0.34f,0.025f),new Vector3(8f,0f,-6f));
    b29.Add(trim27,PrimitiveType.Cube,new Vector3(0f,ground+0.34f,max.z+0.01f),
      new Vector3(bodyHalf*1.55f,0.07f,0.03f));
    b29.Flush(root,"P29Trim"); }
   // p30: side rubbing strip, arch splash guards, rear reflectors, fuel flap
   if(!root.Find("P30Trim")){
    var b30=new DetailBatch();
    float rubY=ground+(kind==VehicleKind.TukTuk?0.72f:big27?0.86f:0.68f);
    foreach(float sx in new[]{-1f,1f}){
     b30.Add(trim27,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.014f),rubY,0f),
       new Vector3(0.025f,0.07f,halfL*1.25f));
     b30.Add(redLens,PrimitiveType.Cube,new Vector3(sx*bodyHalf*0.82f,ground+0.42f,min.z-0.012f),
       new Vector3(0.20f,0.07f,0.025f));
     foreach(var (wc,wr) in wheelInfo) if(Mathf.Abs(wc.x)>0.15f&&Mathf.Sign(wc.x)==sx)
      b30.Add(trim27,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.018f),wc.y+wr*0.72f,wc.z),
        new Vector3(0.035f,0.06f,wr*1.55f)); }
    b30.Add(chrome,PrimitiveType.Cylinder,new Vector3(-(bodyHalf+0.012f),ground+0.82f,-halfL*0.55f),
      new Vector3(0.16f,0.018f,0.16f),new Vector3(0f,0f,90f));
    b30.Flush(root,"P30Trim"); }
   if(!root.Find("P31Trim")){
    var b31=new DetailBatch();
    foreach(float sx in new[]{-1f,1f}){
     // door handles + amber side repeaters: close-up life, palette only
     foreach(float hz in new[]{0.55f,-0.45f})
      b31.Add(chrome,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.016f),ground+0.92f,hz*halfL),
        new Vector3(0.03f,0.035f,0.22f));
     b31.Add(redLens,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.016f),ground+0.78f,halfL*0.82f),
       new Vector3(0.03f,0.06f,0.14f)); }
    b31.Flush(root,"P31Trim"); }
   if(!root.Find("P35Trim")){
    // p35 close-up panel read: vertical door seams + black B-pillar
    // band on cars, chrome grille slats, trunk/tailgate seam, hub lug
    // nuts + dark arch liner discs behind side wheels.
    var b35=new DetailBatch();
    if(car23||kind==VehicleKind.Microbus||kind==VehicleKind.Van){
     float seamTop=ground+(kind==VehicleKind.Microbus?1.86f:kind==VehicleKind.Van?1.62f:1.28f);
     float seamBot=ground+0.34f;
     float[] seamZ35=car23?new[]{halfL*0.34f,-halfL*0.06f,-halfL*0.52f}
       :new[]{halfL*0.42f,-halfL*0.30f};
     foreach(float sx in new[]{-1f,1f}){
      foreach(float sz in seamZ35)
       b35.Add(trim27,PrimitiveType.Cube,
         new Vector3(sx*(bodyHalf+0.010f),(seamTop+seamBot)/2f,sz),
         new Vector3(0.018f,seamTop-seamBot,0.022f));
      if(car23) // B-pillar: black band between front/rear glass
       b35.Add(trim27,PrimitiveType.Cube,
         new Vector3(sx*(bodyHalf+0.012f),ground+1.22f,-halfL*0.06f),
         new Vector3(0.02f,0.44f,0.11f)); } }
    if(kind!=VehicleKind.TukTuk){ // grille slats over the dark recess
     float gy=ground+(kind==VehicleKind.Microbus?0.97f:kind==VehicleKind.Pickup?0.90f
       :kind==VehicleKind.Van?1.00f:big27?1.02f:0.66f);
     for(int i=0;i<3;i++)
      b35.Add(chrome,PrimitiveType.Cube,
        new Vector3(0f,gy-0.07f+i*0.07f,max.z-0.002f),
        new Vector3(bodyHalf*0.86f,0.022f,0.02f)); }
    // trunk / tailgate horizontal seam + centre badge
    float trunkY=ground+(car23?0.98f:kind==VehicleKind.Pickup?1.06f:1.30f);
    b35.Add(trim27,PrimitiveType.Cube,new Vector3(0f,trunkY,min.z+0.012f),
      new Vector3(bodyHalf*1.55f,0.022f,0.02f));
    b35.Add(chrome,PrimitiveType.Cylinder,new Vector3(0f,trunkY+0.12f,min.z+0.01f),
      new Vector3(0.13f,0.02f,0.13f),new Vector3(90f,0f,0f));
    foreach(var (wc,wr) in wheelInfo){
     if(Mathf.Abs(wc.x)<0.15f) continue;
     float side=Mathf.Sign(wc.x);
     // dark arch liner just inboard of the tyre: kills see-through gap
     b35.Add(trim27,PrimitiveType.Cylinder,
       new Vector3(wc.x-side*0.10f,wc.y,wc.z),
       new Vector3(wr*1.92f,0.03f,wr*1.92f),new Vector3(0f,0f,90f));
     for(int i=0;i<5;i++){ float a=i/5f*Mathf.PI*2f+0.5f; // lug nuts
      b35.Add(chrome,PrimitiveType.Cube,
        new Vector3(wc.x+side*0.13f,wc.y+Mathf.Sin(a)*wr*0.34f,
                    wc.z+Mathf.Cos(a)*wr*0.34f),
        new Vector3(0.035f,0.045f,0.045f)); } }
    b35.Flush(root,"P35Trim"); }
   if(!root.Find("P37Trim")){
    // p37: window frame top rail, sill shadow, headlamp brow, plate
    // recess, exhaust tip, mirror stalk caps -- close-up grounding
    var b37=new DetailBatch();
    float sillY=ground+(kind==VehicleKind.TukTuk?0.42f:big27?0.52f:0.40f);
    foreach(float sx in new[]{ -1f,1f }){
     b37.Add(trim27,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.006f),sillY,0f),
       new Vector3(0.016f,0.10f,halfL*1.30f)); // sill shadow band
     if(kind!=VehicleKind.TukTuk)
      b37.Add(chrome,PrimitiveType.Cube,new Vector3(sx*bodyHalf*0.62f,ground+(big27?1.22f:0.86f),max.z+0.008f),
        new Vector3(bodyHalf*0.55f,0.035f,0.02f)); } // headlamp brow
    b37.Add(trim27,PrimitiveType.Cube,new Vector3(0f,ground+0.52f,min.z-0.006f),
      new Vector3(0.62f,0.20f,0.018f)); // rear plate recess
    b37.Add(chrome,PrimitiveType.Cylinder,new Vector3(bodyHalf*0.55f,ground+0.20f,min.z-0.06f),
      new Vector3(0.09f,0.14f,0.09f),new Vector3(90f,0f,0f)); // exhaust tip
    b37.Flush(root,"P37Trim"); }
   if(!root.Find("P38Trim")){
    // p38: amber front indicators, chrome window base rail, rear bumper
    // step pad, mirror glass inset -- close-up read at rider height
    var b38=new DetailBatch();
    foreach(float sx in new[]{-1f,1f}){
     if(kind!=VehicleKind.TukTuk)
      b38.Add(amber,PrimitiveType.Cube,new Vector3(sx*bodyHalf*0.88f,ground+(big27?0.98f:0.72f),max.z+0.006f),
        new Vector3(bodyHalf*0.20f,0.09f,0.025f)); // front indicator
     b38.Add(chrome,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.010f),ground+(kind==VehicleKind.TukTuk?1.02f:big27?1.52f:1.02f),0f),
       new Vector3(0.02f,0.03f,halfL*1.02f)); // window base rail
     b38.Add(trim27,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.175f),mirrorY, mirrorZ),
       new Vector3(0.02f,0.16f,0.26f)); } // mirror glass inset
    b38.Add(trim27,PrimitiveType.Cube,new Vector3(0f,ground+0.36f,min.z-0.02f),
      new Vector3(bodyHalf*1.30f,0.05f,0.10f)); // rear bumper step pad
    b38.Flush(root,"P38Trim"); }
   if(!root.Find("P39Trim")){
    // p39: fuel flap, side repeater, roof drip rail, rear reflector
    // strip -- small real-car cues at rider eye height
    var b39=new DetailBatch();
    foreach(float sx in new[]{-1f,1f}){
     if(kind!=VehicleKind.TukTuk){
      b39.Add(trim27,PrimitiveType.Cylinder,new Vector3(sx*(bodyHalf+0.008f),ground+(big27?1.05f:0.82f),-halfL*0.62f),
        new Vector3(0.16f,0.018f,0.16f),new Vector3(0f,0f,90f)); // fuel flap
      b39.Add(amber,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.010f),ground+(big27?1.02f:0.80f),halfL*0.58f),
        new Vector3(0.02f,0.06f,0.14f)); } // side repeater
     b39.Add(chrome,PrimitiveType.Cube,new Vector3(sx*bodyHalf*0.88f,top-0.06f,0f),
       new Vector3(0.025f,0.03f,halfL*0.92f)); } // roof drip rail
    b39.Add(amber,PrimitiveType.Cube,new Vector3(0f,ground+0.44f,min.z-0.012f),
      new Vector3(bodyHalf*1.15f,0.045f,0.02f)); // rear reflector strip
    b39.Flush(root,"P39Trim"); }
   if(!root.Find("P40Trim")){
    // p40: front plate, wiper hint, door handle shadow, wheel-arch
    // shadow lip -- close-up grounding at rider height
    var b40=new DetailBatch();
    b40.Add(chrome,PrimitiveType.Cube,new Vector3(0f,ground+0.48f,max.z+0.012f),
      new Vector3(0.58f,0.16f,0.02f)); // front plate
    if(kind!=VehicleKind.TukTuk) foreach(float sx in new[]{ -1f,1f }){
     b40.Add(trim27,PrimitiveType.Cube,new Vector3(sx*bodyHalf*0.34f,ground+(big27?1.58f:1.06f),max.z-0.55f),
       new Vector3(0.42f,0.025f,0.03f),new Vector3(0f,0f,sx*18f)); // wiper
     b40.Add(trim27,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.008f),ground+(big27?1.18f:0.88f),halfL*0.18f),
       new Vector3(0.018f,0.045f,0.30f)); // door handle shadow
     b40.Add(trim27,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.008f),ground+(big27?1.18f:0.88f),-halfL*0.38f),
       new Vector3(0.018f,0.045f,0.30f)); }
    b40.Flush(root,"P40Trim"); }
   if(!root.Find("P41Trim")){
    // p41: lower grille shadow, rear plate, side skirt shadow line
    var b41=new DetailBatch();
    b41.Add(trim27,PrimitiveType.Cube,new Vector3(0f,ground+0.30f,max.z+0.01f),
      new Vector3(bodyHalf*1.15f,0.07f,0.02f));
    b41.Add(chrome,PrimitiveType.Cube,new Vector3(0f,ground+0.48f,min.z-0.012f),
      new Vector3(0.58f,0.16f,0.02f));
    foreach(float sx in new[]{ -1f,1f })
     b41.Add(trim27,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.006f),ground+0.28f,0f),
       new Vector3(0.016f,0.06f,halfL*1.25f)); // skirt shadow
    b41.Flush(root,"P41Trim"); }
   if(!root.Find("P42Trim")){
    // p42: mudflaps, rear reflector strip, amber side repeaters
    var b42=new DetailBatch();
    var red42=DetailMat(new Color(.62f,.10f,.10f),0.5f);
    var amb42=DetailMat(new Color(.85f,.48f,.10f),0.5f);
    foreach(float sx in new[]{ -1f,1f }){
     b42.Add(trim27,PrimitiveType.Cube,new Vector3(sx*bodyHalf*0.80f,ground+0.20f,-halfL*0.78f),
       new Vector3(0.34f,0.40f,0.03f));
     b42.Add(amb42,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.008f),ground+(big27?1.05f:0.82f),halfL*0.62f),
       new Vector3(0.018f,0.07f,0.16f)); }
    b42.Add(red42,PrimitiveType.Cube,new Vector3(0f,ground+0.62f,min.z-0.012f),
      new Vector3(bodyHalf*1.05f,0.06f,0.02f));
    b42.Flush(root,"P42Trim"); }
   if(!root.Find("P43Trim")){
    // p43: fog lamps, chrome window sill, roof antenna fin
    var b43=new DetailBatch();
    var fog43=DetailMat(new Color(.95f,.88f,.62f),0.6f);
    foreach(float sx in new[]{ -1f,1f }){
     b43.Add(fog43,PrimitiveType.Cube,new Vector3(sx*bodyHalf*0.62f,ground+0.38f,max.z+0.012f),
       new Vector3(0.22f,0.10f,0.02f));
     b43.Add(chrome,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.008f),ground+(big27?1.42f:1.02f),0f),
       new Vector3(0.018f,0.035f,halfL*1.15f)); }
    b43.Add(trim27,PrimitiveType.Cube,new Vector3(0f,top+0.05f,-halfL*0.55f),
      new Vector3(0.05f,0.12f,0.28f));
    b43.Flush(root,"P43Trim"); }
   if(!root.Find("P44Trim")){
    // p44: chrome exhaust tip, rear wiper, side rub strip
    var b44=new DetailBatch();
    b44.Add(chrome,PrimitiveType.Cylinder,new Vector3(bodyHalf*0.55f,ground+0.22f,min.z-0.05f),
      new Vector3(0.11f,0.07f,0.11f),new Vector3(90f,0f,0f));
    b44.Add(trim27,PrimitiveType.Cube,new Vector3(bodyHalf*0.22f,ground+(big27?1.62f:1.18f),min.z+0.28f),
      new Vector3(0.46f,0.025f,0.03f),new Vector3(0f,0f,-16f));
    foreach(float sx in new[]{ -1f,1f })
     b44.Add(trim27,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.008f),ground+(big27?0.92f:0.72f),0f),
       new Vector3(0.018f,0.055f,halfL*1.30f));
    b44.Flush(root,"P44Trim"); }
   if(!root.Find("P45Trim")){
    var b45=new DetailBatch();
    foreach(float sx in new[]{ -1f,1f }){
     b45.Add(chrome,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.010f),ground+(big27?1.28f:0.98f),halfL*0.22f),
       new Vector3(0.02f,0.035f,0.20f));
     b45.Add(chrome,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.010f),ground+(big27?1.28f:0.98f),-halfL*0.28f),
       new Vector3(0.02f,0.035f,0.20f));
     b45.Add(trim27,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.012f),ground+(big27?1.52f:1.22f),halfL*0.72f),
       new Vector3(0.05f,0.16f,0.26f)); }
    b45.Add(trim27,PrimitiveType.Cylinder,new Vector3(-(bodyHalf+0.008f),ground+(big27?1.05f:0.88f),-halfL*0.62f),
      new Vector3(0.16f,0.015f,0.16f),new Vector3(0f,0f,90f));
    b45.Flush(root,"P45Trim"); }
   if(!root.Find("P46Trim")){
    var b46=new DetailBatch();
    foreach(float sx in new[]{ -1f,1f }){
     b46.Add(trim27,PrimitiveType.Cube,new Vector3(sx*(bodyHalf-0.03f),ground+(big27?1.50f:1.20f),halfL*0.72f),
       new Vector3(0.14f,0.035f,0.05f));
     b46.Add(trim27,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.004f),ground+0.20f,0f),
       new Vector3(0.02f,0.14f,halfL*1.45f)); }
    b46.Add(trim27,PrimitiveType.Cube,new Vector3(0f,ground+0.42f,max.z+0.008f),new Vector3(bodyHalf*1.55f,0.07f,0.02f));
    b46.Add(trim27,PrimitiveType.Cube,new Vector3(0f,ground+0.42f,min.z-0.008f),new Vector3(bodyHalf*1.55f,0.07f,0.02f));
    b46.Flush(root,"P46Trim"); }
   if(!root.Find("P47Trim")){
    var b47=new DetailBatch();
    foreach(float sx in new[]{ -1f,1f }) foreach(float wz in new[]{ halfL*0.62f,-halfL*0.62f }){
     b47.Add(trim27,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.006f),ground+0.72f,wz),
       new Vector3(0.018f,0.07f,0.92f));
     b47.Add(trim27,PrimitiveType.Cube,new Vector3(sx*bodyHalf*0.80f,ground+0.20f,wz-0.52f),
       new Vector3(0.32f,0.38f,0.03f)); }
    b47.Add(chrome,PrimitiveType.Cube,new Vector3(0f,ground+0.60f,min.z-0.012f),
      new Vector3(0.34f,0.045f,0.02f));
    b47.Flush(root,"P47Trim"); }
   if(!root.Find("P48Trim")){
    // p48: chrome window top rail, door edge guards, rear fog lamp,
    // front tow eye -- close-up read beside the new roof luggage
    var b48=new DetailBatch();
    var fog48=DetailMat(new Color(.70f,.12f,.12f),0.55f);
    foreach(float sx in new[]{ -1f,1f }){
     b48.Add(chrome,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.008f),ground+(big27?1.86f:1.42f),-halfL*0.05f),
       new Vector3(0.018f,0.03f,halfL*1.02f)); // window top rail
     foreach(float dz in new[]{halfL*0.10f,-halfL*0.34f})
      if(kind!=VehicleKind.TukTuk)
       b48.Add(chrome,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.010f),ground+(big27?1.05f:0.82f),dz),
         new Vector3(0.02f,big27?0.85f:0.62f,0.025f)); } // door edge guards
    b48.Add(fog48,PrimitiveType.Cube,new Vector3(-bodyHalf*0.62f,ground+0.34f,min.z-0.012f),
      new Vector3(0.20f,0.09f,0.02f)); // rear fog lamp
    b48.Add(trim27,PrimitiveType.Cylinder,new Vector3(bodyHalf*0.45f,ground+0.24f,max.z+0.03f),
      new Vector3(0.09f,0.05f,0.09f),new Vector3(90f,0f,0f)); // tow eye
    b48.Flush(root,"P48Trim"); }
   if(!root.Find("P49Trim")){
    // p49: amber side repeaters, A-pillar blackout, rear wiper,
    // exhaust tip ring -- fender/close-up read on the darker road
    var b49=new DetailBatch();
    var amb49=DetailMat(new Color(.85f,.48f,.10f),0.55f);
    foreach(float sx in new[]{ -1f,1f }){
     b49.Add(amb49,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.010f),ground+(big27?1.02f:0.80f),halfL*0.52f),
       new Vector3(0.02f,0.055f,0.16f)); // side repeater
     if(kind!=VehicleKind.TukTuk)
      b49.Add(trim27,PrimitiveType.Cube,new Vector3(sx*(bodyHalf*0.94f),ground+(big27?1.62f:1.18f),halfL*0.34f),
        new Vector3(0.03f,big27?0.62f:0.50f,0.05f),new Vector3(big27?6f:24f,0f,0f)); } // A-pillar blackout
    if(kind!=VehicleKind.TukTuk)
     b49.Add(trim27,PrimitiveType.Cube,new Vector3(bodyHalf*0.28f,ground+(big27?1.52f:1.16f),min.z+halfL*0.30f),
       new Vector3(0.035f,0.42f,0.02f),new Vector3(big27?4f:28f,0f,-18f)); // rear wiper
    b49.Add(chrome,PrimitiveType.Cylinder,new Vector3(bodyHalf*0.62f,ground+0.20f,min.z-0.035f),
      new Vector3(0.11f,0.07f,0.11f),new Vector3(90f,0f,0f)); // exhaust tip
    b49.Flush(root,"P49Trim"); }
   if(!root.Find("P50Trim")){
    // p50: B/C-pillar blackout, front indicator strip, rear bumper
    // step pad, roof-rail feet -- glasshouse reads as one band
    var b50=new DetailBatch();
    var amb50=DetailMat(new Color(.88f,.50f,.10f),0.55f);
    if(kind!=VehicleKind.TukTuk) foreach(float sx in new[]{ -1f,1f }){
     b50.Add(trim27,PrimitiveType.Cube,new Vector3(sx*(bodyHalf*0.96f),ground+(big27?1.66f:1.22f),-halfL*0.02f),
       new Vector3(0.03f,big27?0.66f:0.52f,0.055f)); // B-pillar
     b50.Add(trim27,PrimitiveType.Cube,new Vector3(sx*(bodyHalf*0.94f),ground+(big27?1.64f:1.20f),-halfL*0.42f),
       new Vector3(0.03f,big27?0.62f:0.50f,0.07f),new Vector3(big27?-4f:-20f,0f,0f)); // C-pillar
     b50.Add(amb50,PrimitiveType.Cube,new Vector3(sx*bodyHalf*0.72f,ground+(big27?0.78f:0.66f),max.z+0.012f),
       new Vector3(0.30f,0.07f,0.02f)); // front indicator
     foreach(float rz in new[]{halfL*0.38f,-halfL*0.38f})
      b50.Add(trim27,PrimitiveType.Cube,new Vector3(sx*bodyHalf*0.78f,top+0.015f,rz),
        new Vector3(0.07f,0.05f,0.16f)); } // roof-rail feet
    b50.Add(trim27,PrimitiveType.Cube,new Vector3(0f,ground+0.50f,min.z-0.014f),
      new Vector3(bodyHalf*1.05f,0.05f,0.025f)); // rear bumper step pad
    b50.Flush(root,"P50Trim"); }
   if(!root.Find("P51Trim")){
    // p51: lower door scuff strips, front plate recess frame, rear
    // reflector pair, mirror indicator dots -- close-up grounding
    var b51=new DetailBatch();
    var red51=DetailMat(new Color(.72f,.10f,.10f),0.5f);
    var amb51=DetailMat(new Color(.90f,.52f,.10f),0.5f);
    foreach(float sx in new[]{ -1f,1f }){
     b51.Add(trim27,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.008f),ground+0.38f,0f),
       new Vector3(0.02f,0.07f,halfL*1.25f)); // door scuff strip
     b51.Add(red51,PrimitiveType.Cube,new Vector3(sx*bodyHalf*0.78f,ground+0.48f,min.z-0.016f),
       new Vector3(0.18f,0.06f,0.02f)); // rear reflector
     if(kind!=VehicleKind.TukTuk)
      b51.Add(amb51,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.10f),ground+(big27?1.48f:1.08f),halfL*0.42f),
        new Vector3(0.03f,0.045f,0.10f)); } // mirror indicator
    b51.Add(trim27,PrimitiveType.Cube,new Vector3(0f,ground+0.42f,max.z+0.010f),
      new Vector3(bodyHalf*0.72f,0.20f,0.018f)); // front plate recess
    b51.Flush(root,"P51Trim"); }
   if(!root.Find("P52Trim")){
    // p52: chrome window sills, door edge guards, exhaust tip, tow eye
    var b52=new DetailBatch();
    var chrome52=DetailMat(new Color(.78f,.80f,.82f),0.35f);
    var steel52=DetailMat(new Color(.42f,.44f,.46f),0.45f);
    foreach(float sx in new[]{ -1f,1f }){
     if(kind!=VehicleKind.TukTuk)
      b52.Add(chrome52,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.006f),ground+(big27?1.34f:0.98f),-halfL*0.05f),
        new Vector3(0.018f,0.035f,halfL*1.05f)); // window sill chrome
     b52.Add(trim27,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.010f),ground+0.72f,-halfL*0.28f),
       new Vector3(0.02f,0.52f,0.035f)); } // door edge guard
    b52.Add(steel52,PrimitiveType.Cylinder,new Vector3(bodyHalf*0.62f,ground+0.22f,min.z-0.05f),
      new Vector3(0.09f,0.10f,0.09f),new Vector3(90f,0f,0f)); // exhaust tip
    b52.Add(steel52,PrimitiveType.Cube,new Vector3(-bodyHalf*0.55f,ground+0.30f,max.z+0.03f),
      new Vector3(0.05f,0.05f,0.08f)); // tow eye
    b52.Flush(root,"P52Trim"); }
   if(!root.Find("P53Trim")){
    // p53: sill step pads, mirror indicator repeaters, rear reflector strip
    var b53=new DetailBatch();
    var amber53=DetailMat(new Color(.95f,.55f,.12f),0.3f);
    var red53=DetailMat(new Color(.72f,.12f,.12f),0.3f);
    foreach(float sx in new[]{ -1f,1f }){
     b53.Add(trim27,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.008f),ground+0.34f,-halfL*0.05f),
       new Vector3(0.016f,0.05f,halfL*0.85f)); // sill step pad
     if(kind!=VehicleKind.TukTuk)
      b53.Add(amber53,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.10f),ground+(big27?1.52f:1.16f),halfL*0.30f),
        new Vector3(0.03f,0.045f,0.16f)); } // mirror repeater
    b53.Add(red53,PrimitiveType.Cube,new Vector3(0f,ground+0.52f,min.z-0.015f),
      new Vector3(bodyHalf*1.15f,0.05f,0.02f)); // rear reflector
    b53.Flush(root,"P53Trim"); }
   if(!root.Find("P54Trim")){
    // p54: fog lamps in front valance, roof drip rails, rear badge strip
    var b54=new DetailBatch();
    var fog54=DetailMat(new Color(.96f,.90f,.70f),0.25f);
    foreach(float sx in new[]{ -1f,1f }){
     b54.Add(fog54,PrimitiveType.Cube,new Vector3(sx*bodyHalf*0.72f,ground+0.38f,max.z+0.012f),
       new Vector3(0.20f,0.09f,0.02f)); // fog lamp
     if(kind!=VehicleKind.TukTuk)
      b54.Add(trim27,PrimitiveType.Cube,new Vector3(sx*(bodyHalf*0.92f),ground+(big27?1.86f:1.42f),-halfL*0.05f),
        new Vector3(0.03f,0.035f,halfL*1.05f)); } // drip rail
    b54.Add(trim27,PrimitiveType.Cube,new Vector3(0f,ground+(big27?1.05f:0.86f),min.z-0.014f),
      new Vector3(bodyHalf*0.85f,0.045f,0.02f)); // rear badge strip
    b54.Flush(root,"P54Trim"); }
   if(!root.Find("P55Trim")){
    // p55: white number plates front/rear, chrome grille slats,
    // black B-pillar strips (phase54-closeup: blank nose/tail and
    // one unbroken glass band read toy-like)
    var b55=new DetailBatch();
    var plate55=DetailMat(new Color(.94f,.94f,.90f),0.3f);
    var chrome55=DetailMat(new Color(.80f,.82f,.84f),0.3f);
    b55.Add(plate55,PrimitiveType.Cube,new Vector3(0f,ground+0.44f,max.z+0.02f),
      new Vector3(0.46f,0.12f,0.02f)); // front plate
    b55.Add(plate55,PrimitiveType.Cube,new Vector3(0f,ground+0.68f,min.z-0.02f),
      new Vector3(0.46f,0.12f,0.02f)); // rear plate
    if(kind!=VehicleKind.TukTuk){
     for(int g=0;g<3;g++)
      b55.Add(chrome55,PrimitiveType.Cube,new Vector3(0f,ground+0.60f+g*0.09f,max.z+0.014f),
        new Vector3(bodyHalf*0.95f,0.035f,0.02f)); // grille slats
     foreach(float sx in new[]{ -1f,1f })
      b55.Add(trim27,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.006f),ground+(big27?1.56f:1.19f),-halfL*0.02f),
        new Vector3(0.018f,big27?0.52f:0.42f,0.07f)); } // B-pillar
    b55.Flush(root,"P55Trim"); }
   if(!root.Find("P56Trim")){
    // p56: door shut-lines, fuel flap, roof antenna fin, rear wiper
    var b56=new DetailBatch();
    foreach(float sx in new[]{ -1f,1f }){
     if(kind!=VehicleKind.TukTuk){
      foreach(float dz in new[]{halfL*0.28f,-halfL*0.30f})
       b56.Add(trim27,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.006f),ground+(big27?0.95f:0.78f),dz),
         new Vector3(0.016f,big27?0.85f:0.62f,0.035f)); // door shut-line
      b56.Add(trim27,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.006f),ground+(big27?1.18f:0.94f),-halfL*0.62f),
        new Vector3(0.016f,0.20f,0.20f)); } } // fuel flap
    if(kind!=VehicleKind.TukTuk&&!big27)
     b56.Add(trim27,PrimitiveType.Cube,new Vector3(0f,ground+1.52f,-halfL*0.42f),
       new Vector3(0.05f,0.12f,0.30f)); // shark-fin antenna
    b56.Add(trim27,PrimitiveType.Cube,new Vector3(bodyHalf*0.3f,ground+(big27?1.30f:1.02f),min.z-0.016f),
      new Vector3(0.035f,0.42f,0.02f)); // rear wiper
    b56.Flush(root,"P56Trim"); }
   if(!root.Find("P57Trim")){
    // p57: roof rails (feet alone since p50), chrome bumper strip,
    // high brake light, side crease line -- close-up grounding
    var b57=new DetailBatch();
    var chrome57=DetailMat(new Color(.78f,.80f,.82f),0.35f);
    var red57=DetailMat(new Color(.78f,.12f,.12f),0.3f);
    if(kind!=VehicleKind.TukTuk) foreach(float sx in new[]{ -1f,1f }){
     b57.Add(trim27,PrimitiveType.Cube,new Vector3(sx*bodyHalf*0.78f,top+0.045f,0f),
       new Vector3(0.040f,0.028f,halfL*0.82f)); // p60 thinner roof rail
     b57.Add(trim27,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.007f),ground+(big27?1.02f:0.84f),-halfL*0.02f),
       new Vector3(0.015f,0.028f,halfL*1.18f)); } // side crease chrome
    b57.Add(chrome57,PrimitiveType.Cube,new Vector3(0f,ground+0.55f,max.z+0.014f),
      new Vector3(bodyHalf*1.30f,0.035f,0.02f)); // front bumper chrome
    if(kind!=VehicleKind.TukTuk)
     b57.Add(red57,PrimitiveType.Cube,new Vector3(0f,ground+(big27?1.82f:1.38f),min.z-0.014f),
       new Vector3(bodyHalf*0.55f,0.045f,0.02f)); // high brake light
    b57.Flush(root,"P57Trim"); }
   if(!root.Find("P62Trim")&&kind==VehicleKind.Pickup){
    // p62 pickup rear: phase61 hud/closeup pickups read as open grey
    // cages -- no solid tailgate/bed sides, see-through to the road.
    // Solid white tailgate + bed walls (Egyptian work pickup), ribbed
    // panel, accent stripe, corner light clusters, step bumper.
    var b62=new DetailBatch();
    var gate62=DetailMat(new Color(.92f,.90f,.84f),0.45f);
    var stripe62=DetailMat(accent,0.5f);
    var red62=DetailMat(new Color(.78f,.12f,.12f),0.35f);
    var amb62=DetailMat(new Color(.95f,.55f,.12f),0.35f);
    var rev62=DetailMat(new Color(.95f,.93f,.85f),0.35f);
    // solid bed side walls closing the cage lower half
    foreach(float sx in new[]{-1f,1f}){
     b62.Add(gate62,PrimitiveType.Cube,
       new Vector3(sx*(bodyHalf-0.01f),ground+0.80f,-halfL*0.58f),
       new Vector3(0.05f,0.62f,halfL*0.74f));
     b62.Add(stripe62,PrimitiveType.Cube,
       new Vector3(sx*(bodyHalf+0.02f),ground+0.92f,-halfL*0.58f),
       new Vector3(0.02f,0.10f,halfL*0.74f));
     b62.Add(trim27,PrimitiveType.Cube, // bed top rail cap
       new Vector3(sx*(bodyHalf-0.01f),ground+1.13f,-halfL*0.58f),
       new Vector3(0.07f,0.045f,halfL*0.76f)); }
    // solid tailgate panel proud of the rear face + ribs + handle
    b62.Add(gate62,PrimitiveType.Cube,
      new Vector3(0f,ground+0.80f,min.z-0.015f),
      new Vector3(bodyHalf*1.88f,0.64f,0.05f));
    foreach(float ry in new[]{0.62f,0.80f,0.98f})
     b62.Add(trim27,PrimitiveType.Cube,
       new Vector3(0f,ground+ry,min.z-0.045f),
       new Vector3(bodyHalf*1.70f,0.035f,0.02f)); // pressed ribs
    b62.Add(stripe62,PrimitiveType.Cube,
      new Vector3(0f,ground+1.06f,min.z-0.045f),
      new Vector3(bodyHalf*1.88f,0.09f,0.02f)); // accent band
    b62.Add(trim27,PrimitiveType.Cube, // tailgate handle
      new Vector3(0f,ground+1.06f,min.z-0.07f),
      new Vector3(0.36f,0.05f,0.04f));
    // corner tail-light clusters: red/amber/reverse stacked
    foreach(float sx in new[]{-1f,1f}){
     b62.Add(trim27,PrimitiveType.Cube,
       new Vector3(sx*bodyHalf*0.86f,ground+0.78f,min.z-0.04f),
       new Vector3(0.20f,0.52f,0.04f)); // housing
     b62.Add(red62,PrimitiveType.Cube,
       new Vector3(sx*bodyHalf*0.86f,ground+0.92f,min.z-0.065f),
       new Vector3(0.15f,0.20f,0.02f));
     b62.Add(amb62,PrimitiveType.Cube,
       new Vector3(sx*bodyHalf*0.86f,ground+0.76f,min.z-0.065f),
       new Vector3(0.15f,0.11f,0.02f));
     b62.Add(rev62,PrimitiveType.Cube,
       new Vector3(sx*bodyHalf*0.86f,ground+0.64f,min.z-0.065f),
       new Vector3(0.15f,0.10f,0.02f));
     b62.Add(trim27,PrimitiveType.Cube, // mudflap + reflector
       new Vector3(sx*bodyHalf*0.78f,ground+0.24f,-halfL*0.80f),
       new Vector3(0.36f,0.46f,0.035f));
     b62.Add(red62,PrimitiveType.Cube,
       new Vector3(sx*bodyHalf*0.78f,ground+0.30f,-halfL*0.80f-0.025f),
       new Vector3(0.22f,0.06f,0.02f)); }
    // rear step bumper + plate on the tailgate
    b62.Add(trim27,PrimitiveType.Cube,
      new Vector3(0f,ground+0.42f,min.z-0.06f),
      new Vector3(bodyHalf*1.80f,0.14f,0.14f));
    b62.Add(rev62,PrimitiveType.Cube,
      new Vector3(0f,ground+0.80f,min.z-0.055f),
      new Vector3(0.48f,0.15f,0.02f)); // rear plate
    b62.Flush(root,"P62Trim"); }
   if(!root.Find("P63Trim")&&(kind==VehicleKind.Van||kind==VehicleKind.Microbus)){
    // p63 van/microbus rear: p62 shots green van read as plain box
    // from behind -- rear door split, window band, vertical tail
    // clusters, plate, step bumper, side accent stripe.
    var b63=new DetailBatch();
    var glass63=DetailMat(new Color(.16f,.22f,.28f),0.55f);
    var red63=DetailMat(new Color(.78f,.12f,.12f),0.35f);
    var amb63=DetailMat(new Color(.95f,.55f,.12f),0.35f);
    var rev63=DetailMat(new Color(.95f,.93f,.85f),0.35f);
    var stripe63=DetailMat(accent,0.5f);
    float rearY=ground+(kind==VehicleKind.Microbus?1.55f:1.45f);
    foreach(float sx in new[]{-1f,1f}){
     b63.Add(glass63,PrimitiveType.Cube, // rear door window
       new Vector3(sx*bodyHalf*0.46f,rearY,min.z-0.015f),
       new Vector3(bodyHalf*0.78f,0.52f,0.03f));
     b63.Add(trim27,PrimitiveType.Cube, // door handle
       new Vector3(sx*0.10f,ground+1.02f,min.z-0.03f),
       new Vector3(0.16f,0.045f,0.03f));
     // vertical tail cluster at rear corners
     b63.Add(trim27,PrimitiveType.Cube,
       new Vector3(sx*bodyHalf*0.90f,ground+0.92f,min.z-0.02f),
       new Vector3(0.16f,0.72f,0.04f));
     b63.Add(red63,PrimitiveType.Cube,
       new Vector3(sx*bodyHalf*0.90f,ground+1.10f,min.z-0.045f),
       new Vector3(0.12f,0.30f,0.02f));
     b63.Add(amb63,PrimitiveType.Cube,
       new Vector3(sx*bodyHalf*0.90f,ground+0.88f,min.z-0.045f),
       new Vector3(0.12f,0.13f,0.02f));
     b63.Add(rev63,PrimitiveType.Cube,
       new Vector3(sx*bodyHalf*0.90f,ground+0.72f,min.z-0.045f),
       new Vector3(0.12f,0.12f,0.02f));
     b63.Add(stripe63,PrimitiveType.Cube, // side accent stripe
       new Vector3(sx*(bodyHalf+0.012f),ground+0.86f,-halfL*0.05f),
       new Vector3(0.02f,0.11f,halfL*1.55f));
     b63.Add(trim27,PrimitiveType.Cube, // mudflap
       new Vector3(sx*bodyHalf*0.80f,ground+0.24f,-halfL*0.82f),
       new Vector3(0.34f,0.44f,0.035f)); }
    b63.Add(trim27,PrimitiveType.Cube, // centre door split
      new Vector3(0f,ground+1.15f,min.z-0.02f),
      new Vector3(0.035f,1.55f,0.03f));
    b63.Add(rev63,PrimitiveType.Cube, // rear plate
      new Vector3(0f,ground+0.62f,min.z-0.035f),
      new Vector3(0.52f,0.16f,0.02f));
    b63.Add(trim27,PrimitiveType.Cube, // step bumper
      new Vector3(0f,ground+0.38f,min.z-0.07f),
      new Vector3(bodyHalf*1.84f,0.15f,0.16f));
    b63.Flush(root,"P63Trim"); }
   if(!root.Find("P64Trim")&&(kind==VehicleKind.Pickup||kind==VehicleKind.Trailer)){
    // p64 pickup side: p63 hud/closeup the upper bed cage read as a
    // thin grey wireframe you could see the road through. Solid
    // canvas side covers (Egyptian work pickup) over the cage with
    // stitched ribs, thick painted posts, top rail, plus a solid
    // cab-door lower panel + side step so the flank reads as body.
    var b64=new DetailBatch();
    var canvas64=DetailMat(new Color(.55f,.52f,.38f),0.25f); // faded olive canvas
    var canvasD64=DetailMat(new Color(.42f,.40f,.29f),0.25f);
    var paint64=DetailMat(new Color(.92f,.90f,.84f),0.45f);
    var stripe64=DetailMat(accent,0.5f);
    if(kind==VehicleKind.Trailer){
     // trailer cage side (p64 closeup foreground): solid canvas
     // curtain sides with ribs + top/bottom rails over the lattice
     foreach(float sx in new[]{-1f,1f}){
      b64.Add(canvas64,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf-0.02f),ground+1.85f,-halfL*0.28f),
        new Vector3(0.05f,1.55f,halfL*1.18f));
      for(int i=0;i<9;i++)
       b64.Add(canvasD64,PrimitiveType.Cube,
         new Vector3(sx*(bodyHalf+0.015f),ground+1.85f,
           -halfL*0.82f+i*halfL*0.135f),
         new Vector3(0.02f,1.50f,0.055f));
      b64.Add(paint64,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf-0.01f),ground+2.66f,-halfL*0.28f),
        new Vector3(0.08f,0.07f,halfL*1.22f));
      b64.Add(stripe64,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf+0.015f),ground+1.12f,-halfL*0.28f),
        new Vector3(0.02f,0.10f,halfL*1.18f)); }
     b64.Flush(root,"P64Trim"); }
    else {
    foreach(float sx in new[]{-1f,1f}){
     // solid canvas cover over upper bed cage
     b64.Add(canvas64,PrimitiveType.Cube,
       new Vector3(sx*(bodyHalf-0.015f),ground+1.56f,-halfL*0.58f),
       new Vector3(0.045f,0.88f,halfL*0.72f));
     // stitched vertical ribs + horizontal seam on the canvas
     for(int i=0;i<5;i++)
      b64.Add(canvasD64,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf+0.012f),ground+1.56f,
          -halfL*0.58f-halfL*0.30f+i*halfL*0.15f),
        new Vector3(0.02f,0.86f,0.045f));
     b64.Add(canvasD64,PrimitiveType.Cube,
       new Vector3(sx*(bodyHalf+0.012f),ground+1.56f,-halfL*0.58f),
       new Vector3(0.02f,0.045f,halfL*0.72f));
     // thick painted corner posts + top rail over the cover
     foreach(float pz in new[]{-halfL*0.93f,-halfL*0.23f})
      b64.Add(paint64,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf-0.01f),ground+1.54f,pz),
        new Vector3(0.075f,0.96f,0.075f));
     b64.Add(paint64,PrimitiveType.Cube,
       new Vector3(sx*(bodyHalf-0.01f),ground+2.03f,-halfL*0.58f),
       new Vector3(0.08f,0.055f,halfL*0.76f));
     // accent stripe along canvas bottom edge tying to bed stripe
     b64.Add(stripe64,PrimitiveType.Cube,
       new Vector3(sx*(bodyHalf+0.015f),ground+1.14f,-halfL*0.58f),
       new Vector3(0.02f,0.07f,halfL*0.72f));
     // solid cab door lower panel + handle + side step
     b64.Add(paint64,PrimitiveType.Cube,
       new Vector3(sx*(bodyHalf+0.004f),ground+0.72f,halfL*0.34f),
       new Vector3(0.025f,0.66f,halfL*0.52f));
     b64.Add(trim27,PrimitiveType.Cube,
       new Vector3(sx*(bodyHalf+0.025f),ground+0.98f,halfL*0.18f),
       new Vector3(0.03f,0.045f,0.24f)); // door handle
     b64.Add(trim27,PrimitiveType.Cube,
       new Vector3(sx*(bodyHalf+0.05f),ground+0.30f,halfL*0.30f),
       new Vector3(0.16f,0.05f,halfL*0.55f)); } // side step
    // canvas rear flap over tailgate top (closes cage from behind)
    b64.Add(canvas64,PrimitiveType.Cube,
      new Vector3(0f,ground+1.56f,min.z+0.01f),
      new Vector3(bodyHalf*1.82f,0.88f,0.045f));
    b64.Add(canvasD64,PrimitiveType.Cube,
      new Vector3(0f,ground+1.56f,min.z-0.02f),
      new Vector3(0.05f,0.86f,0.02f)); // rear flap centre seam
    b64.Flush(root,"P64Trim"); } }
   if(!root.Find("P65Trim")&&(kind==VehicleKind.Pickup||kind==VehicleKind.Trailer||kind==VehicleKind.Truck)){
    // p65: p64 closeup/night pickups still read as skeletal flatbeds:
    // only rails/trim showed on the flank. Add inset solid lower body
    // panels (behind wheel outer faces) + cab flank so no road shows
    // through the vehicle side at chase distance.
    var b65=new DetailBatch();
    var paint65=DetailMat(new Color(.90f,.88f,.82f),0.45f);
    var canvas65=DetailMat(new Color(.52f,.50f,.37f),0.25f);
    var dark65=DetailMat(new Color(.30f,.31f,.34f),0.35f);
    var glass65=DetailMat(new Color(.16f,.28f,.38f),0.8f);
    var stripe65=DetailMat(accent,0.5f);
    foreach(float sx in new[]{-1f,1f}){
     if(kind==VehicleKind.Pickup){
      // full lower flank: nose-to-tailgate solid bed/cab side
      b65.Add(paint65,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf-0.055f),ground+0.72f,-halfL*0.08f),
        new Vector3(0.05f,0.78f,halfL*1.72f));
      // cab upper flank: glass band + painted pillars/roof rail
      b65.Add(glass65,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf-0.07f),ground+1.42f,halfL*0.36f),
        new Vector3(0.04f,0.52f,halfL*0.50f));
      b65.Add(paint65,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf-0.055f),ground+1.72f,halfL*0.36f),
        new Vector3(0.05f,0.09f,halfL*0.56f));
      foreach(float pz in new[]{halfL*0.10f,halfL*0.62f})
       b65.Add(paint65,PrimitiveType.Cube,
         new Vector3(sx*(bodyHalf-0.055f),ground+1.42f,pz),
         new Vector3(0.05f,0.58f,0.09f));
      // bed inner wall visible over canvas bottom + accent waist stripe
      b65.Add(canvas65,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf-0.045f),ground+1.22f,-halfL*0.58f),
        new Vector3(0.04f,0.28f,halfL*0.72f));
      b65.Add(stripe65,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf-0.02f),ground+0.88f,-halfL*0.08f),
        new Vector3(0.02f,0.09f,halfL*1.68f));
      b65.Add(dark65,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf-0.03f),ground+0.34f,-halfL*0.08f),
        new Vector3(0.04f,0.10f,halfL*1.70f)); }
     else {
      // trailer: extend curtain down to chassis + solid tractor flank
      b65.Add(canvas65,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf-0.045f),ground+0.78f,-halfL*0.28f),
        new Vector3(0.05f,0.72f,halfL*1.18f));
      b65.Add(dark65,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf-0.03f),ground+0.40f,-halfL*0.28f),
        new Vector3(0.04f,0.12f,halfL*1.20f));
      b65.Add(paint65,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf-0.055f),ground+1.05f,halfL*0.72f),
        new Vector3(0.05f,1.35f,halfL*0.42f));
      b65.Add(glass65,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf-0.04f),ground+1.62f,halfL*0.74f),
        new Vector3(0.03f,0.48f,halfL*0.34f));
      b65.Add(stripe65,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf-0.02f),ground+0.72f,halfL*0.72f),
        new Vector3(0.02f,0.10f,halfL*0.40f)); } }
    b65.Flush(root,"P65Trim"); }
   if(!root.Find("P66Trim")){
    // p66 vehicle sides at night: p65 hud trailer flank was a bare
    // beige slab with rails, and side marker lights were missing so
    // flanks vanished after dark. Reflective waist strip, amber/red
    // side markers, lower skirt + wheel-arch lips on every kind.
    var b66=new DetailBatch();
    var refl66=DetailMat(new Color(.92f,.88f,.72f),0.55f);
    var amb66=DetailMat(new Color(1f,.55f,.10f),0.6f);
    var red66=DetailMat(new Color(.85f,.12f,.12f),0.6f);
    var skirt66=DetailMat(new Color(.32f,.33f,.36f),0.35f);
    float waist66=ground+(big27?0.95f:kind==VehicleKind.TukTuk?0.62f:0.72f);
    foreach(float sx in new[]{-1f,1f}){
     b66.Add(refl66,PrimitiveType.Cube,
       new Vector3(sx*(bodyHalf+0.014f),waist66,0f),
       new Vector3(0.018f,0.055f,halfL*1.55f)); // reflective waist strip
     b66.Add(skirt66,PrimitiveType.Cube,
       new Vector3(sx*(bodyHalf-0.015f),ground+0.30f,0f),
       new Vector3(0.04f,0.20f,halfL*1.45f)); // solid lower skirt
     b66.Add(amb66,PrimitiveType.Cube,
       new Vector3(sx*(bodyHalf+0.018f),waist66+0.16f,halfL*0.80f),
       new Vector3(0.025f,0.09f,0.20f)); // front side marker
     b66.Add(red66,PrimitiveType.Cube,
       new Vector3(sx*(bodyHalf+0.018f),waist66+0.16f,-halfL*0.82f),
       new Vector3(0.025f,0.09f,0.20f)); // rear side marker
     if(big27) for(int i=0;i<5;i++) // curtain/panel vertical seams
      b66.Add(skirt66,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf+0.012f),ground+1.65f,-halfL*0.70f+i*halfL*0.35f),
        new Vector3(0.018f,1.35f,0.045f)); }
    foreach(var (wc,wr) in wheelInfo){
     if(Mathf.Abs(wc.x)<0.15f) continue;
     float side66=Mathf.Sign(wc.x);
     b66.Add(skirt66,PrimitiveType.Cylinder, // arch lip ring proud of flank
       new Vector3(wc.x+side66*0.10f,wc.y+wr*0.55f,wc.z),
       new Vector3(wr*2.05f,0.035f,wr*0.55f),new Vector3(0f,0f,90f)); }
    b66.Flush(root,"P66Trim"); }
   if(!root.Find("P67Trim")&&kind==VehicleKind.Trailer){
    // p67 trailer side art: p66 flank was a bare beige curtain slab.
    // Egyptian lorry mural on both curtain sides: cream panel, sun,
    // pyramids, palm, Nile waves and Arabic fleet lettering, all
    // proud of the curtain ribs so it reads at chase distance.
    var b67=new DetailBatch();
    var cream67=DetailMat(new Color(.94f,.88f,.72f),0.28f);
    var teal67=DetailMat(new Color(.05f,.48f,.52f),0.35f);
    var red67=DetailMat(new Color(.78f,.18f,.14f),0.35f);
    var gold67=DetailMat(new Color(.96f,.68f,.16f),0.35f);
    var sand67=DetailMat(new Color(.82f,.62f,.34f),0.25f);
    var palm67=DetailMat(new Color(.16f,.48f,.24f),0.25f);
    var trunk67=DetailMat(new Color(.42f,.30f,.18f),0.25f);
    float cz=-halfL*0.28f, cy=ground+1.88f, plen=halfL*1.08f;
    foreach(float sx in new[]{-1f,1f}){
     float x=sx*(bodyHalf+0.105f), ax=sx*(bodyHalf+0.128f); // p67 proud of container wall (first shot buried)
     b67.Add(cream67,PrimitiveType.Cube,new Vector3(x,cy,cz),
       new Vector3(0.025f,1.30f,plen)); // mural panel
     foreach(float ey in new[]{-0.68f,0.68f}) // teal top/bottom rails
      b67.Add(teal67,PrimitiveType.Cube,new Vector3(ax,cy+ey,cz),
        new Vector3(0.02f,0.07f,plen));
     foreach(float ez in new[]{-plen/2f,plen/2f}) // red end posts
      b67.Add(red67,PrimitiveType.Cube,new Vector3(ax,cy,cz+ez),
        new Vector3(0.02f,1.36f,0.07f));
     // sun disc over the pyramids (rear end of the mural)
     b67.Add(gold67,PrimitiveType.Cylinder,
       new Vector3(ax,cy+0.34f,cz-plen*0.36f),
       new Vector3(0.58f,0.025f,0.58f),new Vector3(0f,0f,90f));
     b67.Add(red67,PrimitiveType.Cylinder,
       new Vector3(ax+sx*0.006f,cy+0.34f,cz-plen*0.36f),
       new Vector3(0.40f,0.025f,0.40f),new Vector3(0f,0f,90f));
     // pyramids: diamonds whose lower halves hide behind the wave band
     b67.Add(sand67,PrimitiveType.Cube,
       new Vector3(ax,cy-0.28f,cz-plen*0.40f),
       new Vector3(0.025f,0.78f,0.78f),new Vector3(45f,0f,0f));
     b67.Add(sand67,PrimitiveType.Cube,
       new Vector3(ax,cy-0.36f,cz-plen*0.27f),
       new Vector3(0.025f,0.56f,0.56f),new Vector3(45f,0f,0f));
     // palm at the front end: leaning trunk + five fronds + dates
     float pz=cz+plen*0.38f;
     b67.Add(trunk67,PrimitiveType.Cube,
       new Vector3(ax,cy-0.08f,pz),new Vector3(0.025f,1.05f,0.09f),
       new Vector3(10f,0f,0f));
     foreach(float fa in new[]{-58f,-30f,0f,30f,58f})
      b67.Add(palm67,PrimitiveType.Cube,
        new Vector3(ax,cy+0.48f,pz+0.10f),
        new Vector3(0.02f,0.07f,0.72f),new Vector3(fa,0f,0f));
     b67.Add(gold67,PrimitiveType.Sphere,
       new Vector3(ax,cy+0.34f,pz+0.10f),new Vector3(0.03f,0.16f,0.16f));
     // Nile wave band along the mural foot
     b67.Add(teal67,PrimitiveType.Cube,new Vector3(ax,cy-0.56f,cz),
       new Vector3(0.02f,0.16f,plen*0.96f));
     for(int i=0;i<12;i++)
      b67.Add(cream67,PrimitiveType.Cube,
        new Vector3(ax+sx*0.006f,cy-0.56f,cz-plen*0.44f+i*plen*0.08f),
        new Vector3(0.02f,0.045f,0.30f),
        new Vector3(i%2==0?18f:-18f,0f,0f)); }
    b67.Flush(root,"P67Trim");
    // fleet lettering (TextMesh survives the body merge; orientation
    // follows the city sign convention: local +Z into the panel)
    var font67=Resources.Load<Font>("Fonts/OjolArabicUI-Bold")
      ??Resources.Load<Font>("Fonts/NotoSansArabic-Bold");
    if(font67) foreach(float sx in new[]{-1f,1f}){
     var go=new GameObject("P67TrailerArt");
     go.transform.SetParent(root,false);
     go.transform.localPosition=new Vector3(sx*(bodyHalf+0.155f),cy+0.18f,cz+plen*0.02f);
     go.transform.localRotation=Quaternion.Euler(0f,sx>0f?-90f:90f,0f);
     var tm=go.AddComponent<TextMesh>(); tm.font=font67;
     tm.text=ArabicShaper.ShapeWorld("نقل الحارة");
     tm.richText=false; tm.fontSize=64; tm.characterSize=0.48f*8.2f/64f; // fits panel, far side does not stick out
     tm.anchor=TextAnchor.MiddleCenter; tm.alignment=TextAlignment.Center;
     tm.color=new Color(.08f,.22f,.42f);
     var rr=go.GetComponent<Renderer>();
     var tm67=new Material(font67.material); // depth-tested: far-side text must not show through
     if(tm67.HasProperty("_ZTest")) tm67.SetInt("_ZTest",
       (int)UnityEngine.Rendering.CompareFunction.LessEqual);
     rr.sharedMaterial=tm67;
     rr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; } }
   if(!root.Find("P106Trim")&&(kind==VehicleKind.Pickup||kind==VehicleKind.Truck||kind==VehicleKind.Trailer)){
    // p106: p105 hud foreground pickup/truck rear + flank was one blank
    // beige slab (only a faint seam). Real Egyptian work-truck rear gate:
    // recessed twin doors, vertical latch rods, hinges, centre handle,
    // reflective chevron band, plate surround; canvas side straps +
    // horizontal seam + rub rail so the flank reads as lashed canvas.
    Phase106Trim++;
    var b106=new DetailBatch();
    var gate106=DetailMat(new Color(.72f,.68f,.56f),0.30f); // sun-faded gate paint
    var canvas106=DetailMat(new Color(.48f,.46f,.34f),0.22f);
    var strap106=DetailMat(new Color(.30f,.27f,.20f),0.25f);
    var steel106=DetailMat(new Color(.38f,.39f,.42f),0.65f);
    var chev106=DetailMat(new Color(.82f,.24f,.14f),0.55f);
    var refl106=DetailMat(new Color(.94f,.90f,.74f),0.55f);
    bool tall106=kind!=VehicleKind.Pickup;
    float gateY=ground+(tall106?1.72f:1.18f), gateH=tall106?1.95f:1.05f;
    float rearZ=min.z-0.035f;
    foreach(float sx in new[]{-1f,1f}){
     // twin rear doors, slightly proud of the blank tailgate
     b106.Add(gate106,PrimitiveType.Cube,new Vector3(sx*bodyHalf*0.47f,gateY,rearZ),
       new Vector3(bodyHalf*0.90f,gateH,0.035f));
     // door frame + horizontal pressed ribs
     foreach(float fy in new[]{-0.48f,0.48f})
      b106.Add(strap106,PrimitiveType.Cube,new Vector3(sx*bodyHalf*0.47f,gateY+fy*gateH,rearZ-0.022f),
        new Vector3(bodyHalf*0.90f,0.055f,0.02f));
     foreach(float fy in new[]{-0.24f,0.02f,0.28f})
      b106.Add(canvas106,PrimitiveType.Cube,new Vector3(sx*bodyHalf*0.47f,gateY+fy*gateH,rearZ-0.020f),
        new Vector3(bodyHalf*0.82f,0.045f,0.018f));
     // vertical latch rod near centre + hinges at outer edge
     b106.Add(steel106,PrimitiveType.Cylinder,new Vector3(sx*bodyHalf*0.13f,gateY,rearZ-0.045f),
       new Vector3(0.055f,gateH*0.92f,0.055f));
     foreach(float fy in new[]{-0.36f,0f,0.36f})
      b106.Add(steel106,PrimitiveType.Cube,new Vector3(sx*bodyHalf*0.92f,gateY+fy*gateH,rearZ-0.035f),
        new Vector3(0.09f,0.16f,0.045f));
     // canvas side: vertical lashing straps + seams + rub rail
     float cz106=tall106?-halfL*0.28f:-halfL*0.58f;
     float len106=tall106?halfL*1.14f:halfL*0.70f;
     float cy106=ground+(tall106?1.78f:1.52f);
     float ch106=tall106?1.55f:0.92f;
     for(int i=0;i<6;i++)
      b106.Add(strap106,PrimitiveType.Cube,
        new Vector3(sx*(bodyHalf+0.045f),cy106,cz106-len106*0.46f+i*len106*0.184f),
        new Vector3(0.028f,ch106,0.075f));
     foreach(float fy in new[]{-0.30f,0.30f})
      b106.Add(canvas106,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.042f),cy106+fy*ch106,cz106),
        new Vector3(0.024f,0.05f,len106));
     b106.Add(steel106,PrimitiveType.Cube,new Vector3(sx*(bodyHalf+0.05f),cy106-ch106*0.52f,cz106),
       new Vector3(0.035f,0.07f,len106)); }
    // centre seam, handle, reflective chevrons, plate surround
    b106.Add(strap106,PrimitiveType.Cube,new Vector3(0f,gateY,rearZ-0.028f),
      new Vector3(0.045f,gateH,0.02f));
    b106.Add(steel106,PrimitiveType.Cube,new Vector3(0f,gateY+0.05f,rearZ-0.075f),
      new Vector3(0.34f,0.055f,0.045f));
    for(int i=0;i<6;i++)
     b106.Add(i%2==0?chev106:refl106,PrimitiveType.Cube,
       new Vector3(-bodyHalf*0.78f+i*bodyHalf*0.31f,ground+0.52f,rearZ-0.03f),
       new Vector3(bodyHalf*0.26f,0.14f,0.025f),new Vector3(0f,0f,28f));
    b106.Add(steel106,PrimitiveType.Cube,new Vector3(0f,ground+0.78f,rearZ-0.035f),
      new Vector3(0.62f,0.24f,0.03f));
    b106.Add(refl106,PrimitiveType.Cube,new Vector3(0f,ground+0.78f,rearZ-0.055f),
      new Vector3(0.54f,0.17f,0.02f));
    b106.Flush(root,"P106Trim"); }
   }
  }
  // ---- primitive fallback (phase 20) --------------------------------------
  // Only used if a hero model is missing from Resources, but rebuilt to
  // real proportions anyway: root y=0.7, ground at local y=-0.7. Sedan
  // 4.55 long, belt 0.96 / roof 1.47 world, hood 1.37 / cabin 2.05 /
  // trunk 1.13, wheels r0.34 w0.24 filling arch liners; microbus/van/
  // tuk-tuk get their own bodies instead of a tall sedan slab. Lights
  // sit flush in dark housings with a DRL strip, bumpers are integrated
  // valances, plates carry the blue band + digit bars.
  public static void Build(GameObject v,VehicleKind kind){
   switch(kind){
    case VehicleKind.Taxi: // Cairo taxi: white, orange band, roof sign
     Body(v,Color.white,0); Stripe(v,new Color(.95f,.5f,.08f),4.55f,1.82f,0.02f);
     Part(v,"TaxiSignBase",PrimitiveType.Cube,new Vector3(0,0.83f,-0.1f),new Vector3(0.56f,0.05f,0.28f),Tyre);
     Part(v,"TaxiSign",PrimitiveType.Cube,new Vector3(0,0.98f,-0.1f),new Vector3(0.60f,0.24f,0.28f),new Color(1f,.85f,.15f));
     break;
    case VehicleKind.Police: // white/blue, slim light bar (SirenR/B toggled)
     Body(v,Color.white,0); Stripe(v,new Color(.1f,.25f,.75f),4.55f,1.82f,0.04f);
     Part(v,"LightBar",PrimitiveType.Cube,new Vector3(0,0.84f,-0.1f),new Vector3(1.16f,0.07f,0.32f),Tyre);
     Part(v,"SirenR",PrimitiveType.Cube,new Vector3(-0.30f,0.96f,-0.1f),new Vector3(0.52f,0.16f,0.28f),new Color(1f,.1f,.1f));
     Part(v,"SirenB",PrimitiveType.Cube,new Vector3(0.30f,0.96f,-0.1f),new Vector3(0.52f,0.16f,0.28f),new Color(.15f,.3f,1f));
     break;
    case VehicleKind.Microbus: Body(v,Color.white,3);
     Stripe(v,Pick2(),4.8f,1.86f,-0.02f); break;
    case VehicleKind.Van: Body(v,Color.white,4);
     Stripe(v,new Color(.15f,.55f,.27f),4.35f,1.84f,-0.05f); break;
    case VehicleKind.TukTuk: TukTukBody(v); break;
    case VehicleKind.Truck: { // cab + cargo: box / tarp / open crates
     Color cab=CarColors[Random.Range(0,CarColors.Length)];
     Part(v,"Cab",PrimitiveType.Cube,new Vector3(0,0.72f,2.58f),new Vector3(2.08f,2.62f,1.72f),cab);
     Part(v,"Windshield",PrimitiveType.Cube,new Vector3(0,1.42f,3.42f),new Vector3(1.84f,0.86f,0.08f),Glass);
     Part(v,"Grille",PrimitiveType.Cube,new Vector3(0,0.12f,3.45f),new Vector3(1.30f,0.42f,0.06f),Tyre);
     foreach(float gy in new[]{0.02f,0.14f,0.26f})
      Part(v,"GrilleSlat",PrimitiveType.Cube,new Vector3(0,gy,3.49f),new Vector3(1.20f,0.035f,0.02f),Chrome);
     Part(v,"Bumper",PrimitiveType.Cube,new Vector3(0,-0.42f,3.44f),new Vector3(2.14f,0.34f,0.16f),new Color(.22f,.22f,.25f));
     Plate(v,3.53f,-0.42f); Plate(v,-3.28f,0.05f);
     float load=Random.value;
     if(load<0.55f){ Part(v,"Cargo",PrimitiveType.Cube,new Vector3(0,1.02f,-0.95f),new Vector3(2.26f,2.52f,4.55f),
       new[]{new Color(.85f,.85f,.85f),new Color(.2f,.5f,.75f),new Color(.8f,.45f,.15f)}[Random.Range(0,3)]);
       foreach(float sx in new[]{-1.14f,1.14f}) // cargo side ribs
        for(int i=0;i<4;i++) Part(v,"CargoRib",PrimitiveType.Cube,
          new Vector3(sx,1.02f,-2.7f+i*1.15f),new Vector3(0.03f,2.3f,0.07f),new Color(.3f,.3f,.33f)); }
     else if(load<0.8f){ // canvas tarp over the bed
       Part(v,"Bed",PrimitiveType.Cube,new Vector3(0,0.05f,-0.95f),new Vector3(2.26f,1.15f,4.55f),cab);
       Part(v,"Tarp",PrimitiveType.Cylinder,new Vector3(0,0.72f,-0.95f),new Vector3(2.2f,2.28f,1.35f),
         new Color(.45f,.50f,.38f)).transform.rotation=Quaternion.Euler(90f,0,0);
     } else { // open bed stacked with crates / gas cylinders
       Part(v,"Bed",PrimitiveType.Cube,new Vector3(0,0.05f,-0.95f),new Vector3(2.26f,1.15f,4.55f),cab);
       for(int i=0;i<6;i++) Part(v,"Crate",PrimitiveType.Cube,
         new Vector3(i%2==0?-0.56f:0.56f,0.98f,-2.5f+(i/2)*1.5f),Vector3.one*0.98f,
         new[]{new Color(.65f,.5f,.3f),new Color(.4f,.6f,.3f),new Color(.8f,.6f,.25f)}[i%3]);
     }
     Wheels(v,0.92f,2.55f,-2.05f,0.48f,-0.22f,0.34f);
     Lights(v,3.46f,-3.24f,0.78f,0.55f,0.42f); Mirrors(v,1.35f,3.25f,1.16f,true); break; }
    case VehicleKind.Pickup: { // Egyptian double/single-cab pickup, loaded bed
     Color c=CarColors[Random.Range(0,CarColors.Length)];
     bool dbl=Random.value<0.5f;
     Part(v,"Body",PrimitiveType.Cube,new Vector3(0,-0.02f,0),new Vector3(1.88f,0.88f,5.04f),c);
     var hood=Part(v,"Hood",PrimitiveType.Cube,new Vector3(0,0.43f,1.95f),new Vector3(1.72f,0.05f,1.15f),c);
     hood.transform.rotation=Quaternion.Euler(4f,0,0);
     float cabZ=dbl?0.55f:0.95f, cabLen=dbl?1.95f:1.25f;
     Part(v,"Cabin",PrimitiveType.Cube,new Vector3(0,0.72f,cabZ),
       new Vector3(1.68f,0.62f,cabLen),Glass);
     Part(v,"Roof",PrimitiveType.Cube,new Vector3(0,1.06f,cabZ),
       new Vector3(1.72f,0.09f,cabLen+0.08f),c);
     var shield=Part(v,"Windshield",PrimitiveType.Cube,
       new Vector3(0,0.72f,cabZ+cabLen/2f+0.10f),new Vector3(1.52f,0.66f,0.03f),Glass);
     shield.transform.rotation=Quaternion.Euler(-34f,0,0);
     float bedZ=dbl?-1.55f:-1.15f, bedLen=dbl?1.85f:2.65f;
     foreach(float sx in new[]{-0.90f,0.90f}){ // bed walls + rail caps
      Part(v,"BedWall",PrimitiveType.Cube,new Vector3(sx,0.55f,bedZ),new Vector3(0.09f,0.52f,bedLen),c);
      Part(v,"BedRail",PrimitiveType.Cube,new Vector3(sx,0.83f,bedZ),new Vector3(0.09f,0.035f,bedLen),Tyre); } // p60 thinner fallback rail
     Part(v,"Tailgate",PrimitiveType.Cube,new Vector3(0,0.55f,-2.48f),new Vector3(1.88f,0.52f,0.09f),c);
     Part(v,"TailgateHandle",PrimitiveType.Cube,new Vector3(0,0.72f,-2.54f),new Vector3(0.32f,0.05f,0.03f),Tyre);
     Part(v,"BumperF",PrimitiveType.Cube,new Vector3(0,-0.34f,2.52f),new Vector3(1.92f,0.32f,0.16f),new Color(.22f,.22f,.25f));
     Part(v,"BumperR",PrimitiveType.Cube,new Vector3(0,-0.34f,-2.52f),new Vector3(1.92f,0.32f,0.16f),new Color(.22f,.22f,.25f));
     Part(v,"Grille",PrimitiveType.Cube,new Vector3(0,0.16f,2.53f),new Vector3(1.05f,0.30f,0.05f),Tyre);
     Plate(v,2.61f,-0.34f); Plate(v,-2.61f,-0.10f);
     float load=Random.value;
     if(load<0.4f) for(int i=0;i<4;i++) // gas cylinders standing in the bed
       Part(v,"GasCyl",PrimitiveType.Cylinder,new Vector3(i%2==0?-0.45f:0.45f,0.78f,bedZ-0.45f+(i/2)*0.9f),
         new Vector3(0.55f,0.58f,0.55f),new Color(.25f,.45f,.70f));
     else if(load<0.75f) for(int i=0;i<4;i++) // crates / produce boxes
       Part(v,"Crate",PrimitiveType.Cube,new Vector3(i%2==0?-0.45f:0.45f,0.72f,bedZ-0.45f+(i/2)*0.95f),
         new Vector3(0.85f,0.6f,0.85f),new[]{new Color(.65f,.5f,.3f),new Color(.75f,.35f,.2f)}[i%2]);
     Wheels(v,0.84f,1.62f,-1.62f,0.39f,-0.31f,0.27f);
     Lights(v,2.53f,-2.53f,0.68f,0.22f,0.30f); Mirrors(v,0.88f,cabZ+cabLen/2f-0.1f,1.02f,false);
     DoorLines(v,0.945f,dbl?new[]{1.45f,0.55f,-0.35f}:new[]{1.55f,0.35f},0.05f,0.62f);
     break; }
    case VehicleKind.Trailer: { // tractor + container (fallback primitives)
     Part(v,"Cab",PrimitiveType.Cube,new Vector3(0,1.05f,4.85f),new Vector3(2.3f,3.3f,1.85f),Color.white);
     Part(v,"Windshield",PrimitiveType.Cube,new Vector3(0,1.95f,5.76f),new Vector3(1.95f,0.95f,0.08f),Glass);
     Part(v,"Grille",PrimitiveType.Cube,new Vector3(0,0.45f,5.79f),new Vector3(1.4f,0.55f,0.06f),Tyre);
     Part(v,"Bumper",PrimitiveType.Cube,new Vector3(0,-0.35f,5.80f),new Vector3(2.34f,0.36f,0.16f),new Color(.22f,.22f,.25f));
     Part(v,"Container",PrimitiveType.Cube,new Vector3(0,1.38f,-1.25f),new Vector3(2.44f,2.56f,8.7f),
       new Color(.05f,.43f,.47f));
     foreach(float sx in new[]{-1.23f,1.23f})
      for(int i=0;i<6;i++) Part(v,"ContainerRib",PrimitiveType.Cube,
        new Vector3(sx,1.38f,-5.0f+i*1.5f),new Vector3(0.03f,2.35f,0.08f),new Color(.04f,.32f,.36f));
     Plate(v,5.89f,-0.35f); Plate(v,-5.66f,0.1f);
     Wheels(v,0.98f,4.85f,-4.35f,0.50f,-0.20f,0.34f);
     Lights(v,5.80f,-5.62f,0.85f,0.85f,0.35f); Mirrors(v,1.95f,5.55f,1.30f,true); break; }
    default: Body(v,CarColors[Random.Range(0,CarColors.Length)],Random.Range(0,3)); break;
   }
  }
  static Color Pick2()=>new[]{new Color(.85f,.3f,.2f),new Color(.2f,.45f,.8f),new Color(.25f,.6f,.35f)}[Random.Range(0,3)];
  // style 0 sedan, 1 hatchback, 2 SUV, 3 microbus, 4 panel van
  static void Body(GameObject v,Color c,int style){
   if(style>=3){ BusBody(v,c,style==3); return; }
   float len=style==0?4.55f:style==1?4.20f:4.65f;
   float wid=style==2?1.88f:1.82f, belt=style==2?0.44f:0.26f;
   float bodyH=style==2?0.92f:0.76f, bodyY=belt-bodyH/2f;
   float cabLen=style==0?2.05f:style==1?2.30f:2.85f;
   float cabZ=style==0?-0.12f:style==1?-0.28f:-0.30f;
   float cabH=style==2?0.56f:0.48f, cabY=belt+cabH/2f-0.02f;
   float wheelR=style==2?0.385f:0.34f, wheelZ=style==2?1.48f:1.42f;
   Part(v,"Body",PrimitiveType.Cube,new Vector3(0,bodyY,0),new Vector3(wid,bodyH,len),c);
   // hood + trunk decks as sloped panels, not a flat slab top
   float hoodZ=cabZ+cabLen/2f, hoodLen=len/2f-hoodZ;
   var hood=Part(v,"Hood",PrimitiveType.Cube,
     new Vector3(0,belt+0.015f,hoodZ+hoodLen/2f),
     new Vector3(wid-0.16f,0.05f,hoodLen),c);
   hood.transform.rotation=Quaternion.Euler(4.5f,0,0);
   float trunkZ=cabZ-cabLen/2f, trunkLen=trunkZ+len/2f;
   if(trunkLen>0.25f){ var deck=Part(v,"TrunkDeck",PrimitiveType.Cube,
     new Vector3(0,belt+0.02f,trunkZ-trunkLen/2f),
     new Vector3(wid-0.16f,0.05f,trunkLen),c);
    deck.transform.rotation=Quaternion.Euler(-3f,0,0);
    if(style==0) Part(v,"TrunkLip",PrimitiveType.Cube,
      new Vector3(0,belt+0.055f,-len/2f+0.10f),
      new Vector3(wid*0.72f,0.035f,0.14f),new Color(.22f,.22f,.25f)); }
   Part(v,"Cabin",PrimitiveType.Cube,new Vector3(0,cabY,cabZ),
        new Vector3(wid-0.20f,cabH,cabLen),Glass);
   Part(v,"Roof",PrimitiveType.Cube,new Vector3(0,cabY+cabH/2f+0.03f,cabZ),
        new Vector3(wid-0.16f,0.08f,cabLen+0.06f),c);
   var shield=Part(v,"Windshield",PrimitiveType.Cube,
     new Vector3(0,cabY,hoodZ+0.12f),new Vector3(wid-0.34f,cabH+0.16f,0.03f),Glass);
   shield.transform.rotation=Quaternion.Euler(-36f,0,0);
   var rearGlass=Part(v,"RearGlass",PrimitiveType.Cube,
     new Vector3(0,cabY,trunkZ-0.10f),new Vector3(wid-0.38f,cabH+0.12f,0.03f),Glass);
   rearGlass.transform.rotation=Quaternion.Euler(style==1?46f:38f,0,0);
   foreach(float sx in new[]{-1f,1f}){ // A/B/C pillars over the glass
    foreach(float pz in new[]{hoodZ-0.06f,cabZ+0.05f,trunkZ+0.08f})
     Part(v,"Pillar",PrimitiveType.Cube,
       new Vector3(sx*(wid/2f-0.085f),cabY,pz),
       new Vector3(0.035f,cabH,0.09f),Tyre);
    Part(v,"SideSkirt",PrimitiveType.Cube,
      new Vector3(sx*(wid/2f-0.01f),bodyY-bodyH/2f+0.10f,0),
      new Vector3(0.04f,0.16f,len*0.58f),
      style==2?new Color(.20f,.20f,.23f):c);
    if(style==2) Part(v,"RoofRail",PrimitiveType.Cube,
      new Vector3(sx*0.62f,cabY+cabH/2f+0.10f,cabZ),
      new Vector3(0.05f,0.05f,cabLen*0.85f),Chrome); }
   DoorLines(v,wid/2f+0.004f,
     style==2?new[]{1.05f,0.05f,-1.05f}:new[]{0.88f,-0.05f,-0.95f},
     bodyY+0.02f,bodyH*0.72f);
   // integrated bumpers + flush grille between the headlights
   foreach(float sz in new[]{-1f,1f})
    Part(v,"Bumper",PrimitiveType.Cube,
      new Vector3(0,bodyY-bodyH/2f+0.20f,sz*(len/2f-0.02f)),
      new Vector3(wid+0.02f,0.34f,0.17f),new Color(.22f,.22f,.25f));
   Part(v,"Grille",PrimitiveType.Cube,new Vector3(0,belt-0.22f,len/2f+0.015f),
        new Vector3(0.95f,0.24f,0.05f),Tyre);
   foreach(float gy in new[]{-0.06f,0.03f})
    Part(v,"GrilleSlat",PrimitiveType.Cube,
      new Vector3(0,belt-0.22f+gy,len/2f+0.045f),
      new Vector3(0.88f,0.03f,0.02f),Chrome);
   var emblem=Part(v,"Emblem",PrimitiveType.Cylinder,
     new Vector3(0,belt-0.22f,len/2f+0.05f),new Vector3(0.11f,0.02f,0.11f),Chrome);
   emblem.transform.rotation=Quaternion.Euler(90f,0,0);
   Plate(v,len/2f+0.075f,bodyY-bodyH/2f+0.20f);
   Plate(v,-len/2f-0.045f,belt-0.30f);
   Part(v,"Exhaust",PrimitiveType.Cube,new Vector3(0.55f,-0.50f,-len/2f-0.06f),
        new Vector3(0.09f,0.09f,0.20f),Chrome);
   var wiper=Part(v,"Wiper",PrimitiveType.Cube,
     new Vector3(-0.30f,belt+0.06f,hoodZ+0.30f),
     new Vector3(0.55f,0.025f,0.02f),Tyre);
   wiper.transform.rotation=Quaternion.Euler(-30f,0,18f);
   if(Random.value<0.5f)
    Part(v,"Antenna",PrimitiveType.Cube,
      new Vector3(0.60f,cabY+cabH/2f+0.24f,trunkZ+0.18f),
      new Vector3(0.02f,0.40f,0.02f),Tyre);
   Wheels(v,wid/2f-0.11f,wheelZ,-wheelZ,wheelR,wheelR-0.70f,
          style==2?0.26f:0.24f);
   Lights(v,len/2f+0.02f,-len/2f-0.02f,wid/2f-0.28f,belt-0.20f,belt-0.16f);
   Mirrors(v,belt+0.20f,hoodZ-0.12f,wid/2f+0.10f,false);
  }
  // Microbus (glazed band, route sign, sliding door) / panel van.
  static void BusBody(GameObject v,Color c,bool microbus){
   float len=microbus?4.80f:4.35f, wid=microbus?1.86f:1.84f;
   float top=microbus?1.35f:1.22f; // local; world 2.05 / 1.92
   Part(v,"Body",PrimitiveType.Cube,new Vector3(0,-0.05f,0),
        new Vector3(wid,1.30f,len),c); // lower body to belt 0.60
   if(microbus){
    Part(v,"WindowBand",PrimitiveType.Cube,new Vector3(0,0.92f,-0.08f),
         new Vector3(wid-0.06f,0.62f,len-0.28f),Glass);
    foreach(float sx in new[]{-1f,1f}){
     foreach(float sy in new[]{1.245f,0.595f}) // rubber seals
      Part(v,"WindowSeal",PrimitiveType.Cube,
        new Vector3(sx*(wid/2f-0.02f),sy,-0.08f),
        new Vector3(0.04f,0.05f,len-0.24f),Tyre);
     foreach(float pz in new[]{1.55f,0.55f,-0.45f,-1.45f,-2.05f})
      Part(v,"WindowPillar",PrimitiveType.Cube,
        new Vector3(sx*(wid/2f-0.02f),0.92f,pz),
        new Vector3(0.045f,0.62f,0.09f),c);
     // side route sign below the windows
     Part(v,"RouteSign",PrimitiveType.Cube,
       new Vector3(sx*(wid/2f+0.012f),0.36f,0.35f),
       new Vector3(0.02f,0.28f,1.20f),Color.white);
     Part(v,"RouteStripe",PrimitiveType.Cube,
       new Vector3(sx*(wid/2f+0.024f),0.455f,0.35f),
       new Vector3(0.012f,0.07f,1.20f),new Color(.95f,.5f,.08f));
     for(int i=0;i<4;i++) Part(v,"RouteDigit",PrimitiveType.Cube,
       new Vector3(sx*(wid/2f+0.024f),0.30f,-0.02f+i*0.25f),
       new Vector3(0.012f,0.12f,0.14f),Tyre); }
    DoorLines(v,wid/2f+0.004f,new[]{2.02f,1.42f,0.35f,-0.95f},0.02f,1.05f);
    // front route board above the windshield
    Part(v,"RouteBoard",PrimitiveType.Cube,new Vector3(0,1.16f,len/2f+0.02f),
         new Vector3(1.05f,0.24f,0.04f),Color.white);
    Part(v,"RouteBoardStripe",PrimitiveType.Cube,
         new Vector3(0,1.235f,len/2f+0.045f),
         new Vector3(1.05f,0.06f,0.015f),new Color(.95f,.5f,.08f));
    Part(v,"RoofAC",PrimitiveType.Cube,new Vector3(0,top+0.09f,0.3f),
         new Vector3(0.95f,0.13f,1.7f),Color.white);
   } else {
    Part(v,"CargoBox",PrimitiveType.Cube,new Vector3(0,0.92f,-0.55f),
         new Vector3(wid-0.04f,0.62f,len-1.55f),c);
    foreach(float sx in new[]{-1f,1f}){
     Part(v,"DriverWindow",PrimitiveType.Cube,
       new Vector3(sx*(wid/2f-0.02f),0.92f,1.55f),
       new Vector3(0.04f,0.55f,0.75f),Glass);
     Part(v,"SlidingRail",PrimitiveType.Cube,
       new Vector3(sx*(wid/2f+0.004f),0.55f,-0.55f),
       new Vector3(0.015f,0.03f,1.9f),Tyre); }
    DoorLines(v,wid/2f+0.004f,new[]{1.95f,1.15f,0.35f},0.05f,1.1f);
   }
   Part(v,"Roof",PrimitiveType.Cube,new Vector3(0,top-0.04f,0),
        new Vector3(wid-0.08f,0.12f,len-0.10f),c);
   var shield=Part(v,"Windshield",PrimitiveType.Cube,
     new Vector3(0,0.92f,len/2f-0.06f),new Vector3(wid-0.30f,0.66f,0.04f),Glass);
   shield.transform.rotation=Quaternion.Euler(-12f,0,0);
   Part(v,"RearWindow",PrimitiveType.Cube,new Vector3(0,0.92f,-len/2f-0.01f),
        new Vector3(wid-0.42f,0.58f,0.04f),Glass);
   Part(v,"Grille",PrimitiveType.Cube,new Vector3(0,0.05f,len/2f+0.015f),
        new Vector3(1.02f,0.30f,0.05f),Tyre);
   foreach(float sz in new[]{-1f,1f})
    Part(v,"Bumper",PrimitiveType.Cube,
      new Vector3(0,-0.42f,sz*(len/2f-0.01f)),
      new Vector3(wid+0.02f,0.30f,0.17f),new Color(.22f,.22f,.25f));
   Plate(v,len/2f+0.085f,-0.42f); Plate(v,-len/2f-0.05f,-0.05f);
   Wheels(v,wid/2f-0.11f,microbus?1.52f:1.42f,microbus?-1.52f:-1.42f,
          microbus?0.36f:0.35f,microbus?-0.34f:-0.35f,0.24f);
   Lights(v,len/2f+0.02f,-len/2f-0.02f,wid/2f-0.28f,0.32f,0.30f);
   Mirrors(v,0.85f,len/2f-0.28f,wid/2f+0.14f,true);
  }
  static void TukTukBody(GameObject v){
   Color c=new[]{new Color(.12f,.12f,.14f),new Color(.95f,.75f,.10f),
     new Color(.15f,.45f,.25f)}[Random.Range(0,3)];
   Part(v,"Floor",PrimitiveType.Cube,new Vector3(0,-0.34f,-0.05f),
        new Vector3(1.30f,0.10f,2.45f),Tyre);
   var cowl=Part(v,"Cowl",PrimitiveType.Sphere,new Vector3(0,-0.02f,0.92f),
        new Vector3(0.78f,0.95f,0.72f),c); // rounded front apron
   Part(v,"CowlStripe",PrimitiveType.Cube,new Vector3(0,-0.10f,1.26f),
        new Vector3(0.40f,0.09f,0.04f),Chrome);
   var shield=Part(v,"Windshield",PrimitiveType.Cube,
     new Vector3(0,0.52f,0.78f),new Vector3(0.92f,0.62f,0.03f),Glass);
   shield.transform.rotation=Quaternion.Euler(-16f,0,0);
   var canopy=Part(v,"Canopy",PrimitiveType.Sphere,new Vector3(0,0.92f,-0.28f),
        new Vector3(1.42f,0.42f,2.05f),new Color(.16f,.16f,.18f));
   foreach(float sx in new[]{-0.62f,0.62f}) // canopy posts
    Part(v,"CanopyPost",PrimitiveType.Cylinder,new Vector3(sx,0.45f,-1.15f),
         new Vector3(0.05f,0.48f,0.05f),Tyre);
   Part(v,"Bench",PrimitiveType.Cube,new Vector3(0,0.02f,-0.72f),
        new Vector3(1.15f,0.16f,0.55f),new Color(.65f,.16f,.16f));
   Part(v,"BenchBack",PrimitiveType.Cube,new Vector3(0,0.34f,-1.02f),
        new Vector3(1.15f,0.50f,0.12f),new Color(.65f,.16f,.16f));
   Part(v,"Saddle",PrimitiveType.Cube,new Vector3(0,0.02f,0.28f),
        new Vector3(0.52f,0.16f,0.55f),Tyre);
   Part(v,"RearPanel",PrimitiveType.Cube,new Vector3(0,-0.18f,-1.22f),
        new Vector3(1.28f,0.62f,0.08f),c);
   Part(v,"RearStripe",PrimitiveType.Cube,new Vector3(0,-0.02f,-1.27f),
        new Vector3(1.10f,0.09f,0.03f),Color.white);
   foreach(float sx in new[]{-0.64f,0.64f})
    Part(v,"SidePanel",PrimitiveType.Cube,new Vector3(sx,-0.18f,-0.55f),
         new Vector3(0.06f,0.55f,1.35f),c);
   // single centre headlight in a chrome ring + rear lights + plate
   var ring=Part(v,"HeadlightRing",PrimitiveType.Cylinder,
     new Vector3(0,0.30f,1.24f),new Vector3(0.34f,0.05f,0.34f),Chrome);
   ring.transform.rotation=Quaternion.Euler(90f,0,0);
   Part(v,"Headlight",PrimitiveType.Sphere,new Vector3(0,0.30f,1.27f),
        new Vector3(0.27f,0.27f,0.10f),Head);
   foreach(float sx in new[]{-0.50f,0.50f})
    Part(v,"Taillight",PrimitiveType.Cube,new Vector3(sx,0.02f,-1.27f),
         new Vector3(0.16f,0.12f,0.04f),Tail);
   Plate(v,-1.28f,-0.34f);
   WheelOne(v,new Vector3(0,-0.43f,0.95f),0.27f,0.14f);
   WheelOne(v,new Vector3(-0.56f,-0.41f,-0.78f),0.29f,0.16f);
   WheelOne(v,new Vector3(0.56f,-0.41f,-0.78f),0.29f,0.16f);
   Mirrors(v,0.62f,0.72f,0.62f,false);
  }
  static void DoorLines(GameObject v,float x,float[] zs,float y,float h){
   foreach(float sx in new[]{-x,x}){
    foreach(float z in zs)
     Part(v,"DoorLine",PrimitiveType.Cube,new Vector3(sx,y,z),
          new Vector3(0.014f,h,0.02f),Tyre);
    for(int i=0;i+1<zs.Length;i++) // handle near each door's rear edge
     Part(v,"DoorHandle",PrimitiveType.Cube,
       new Vector3(sx,y+h*0.34f,zs[i+1]+0.14f),
       new Vector3(0.02f,0.035f,0.17f),Chrome); } }
  static void Plate(GameObject v,float z,float y){
   float dir=Mathf.Sign(z);
   Part(v,"Plate",PrimitiveType.Cube,new Vector3(0,y,z),
        new Vector3(0.46f,0.23f,0.02f),Color.white);
   Part(v,"PlateStrip",PrimitiveType.Cube,
        new Vector3(0,y+0.082f,z+dir*0.012f),
        new Vector3(0.46f,0.065f,0.008f),new Color(.15f,.35f,.75f));
   for(int i=0;i<4;i++) Part(v,"PlateDigit",PrimitiveType.Cube,
     new Vector3(-0.135f+i*0.09f,y-0.04f,z+dir*0.012f),
     new Vector3(0.05f,0.09f,0.008f),Tyre); }
  static void Stripe(GameObject v,Color c,float len,float wid,float y){
   foreach(float sx in new[]{-1f,1f})
    Part(v,"Stripe",PrimitiveType.Cube,new Vector3(sx*(wid/2f+0.006f),y,0),
         new Vector3(0.015f,0.20f,len*0.92f),c);
   Part(v,"StripeF",PrimitiveType.Cube,new Vector3(0,y,len/2f+0.006f),
        new Vector3(wid*0.92f,0.20f,0.015f),c); }
  static void WheelOne(GameObject v,Vector3 p,float r,float width){
   float side=Mathf.Abs(p.x)>0.05f?Mathf.Sign(p.x):1f;
   // arch liner disc behind the tyre + lip arc segments over it
   var liner=Part(v,"ArchLiner",PrimitiveType.Cylinder,
     p-new Vector3(side*(width/2f+0.02f),0,0),
     new Vector3(r*2.30f,0.04f,r*2.30f),Tyre);
   liner.transform.rotation=Quaternion.Euler(0,0,90f);
   var w=Part(v,"Wheel",PrimitiveType.Cylinder,p,
     new Vector3(r*2f,width/2f,r*2f),Tyre);
   w.transform.rotation=Quaternion.Euler(0,0,90f);
   var rim=Part(v,"Rim",PrimitiveType.Cylinder,
     p+new Vector3(side*(width/2f-0.015f),0,0),
     new Vector3(r*1.18f,0.025f,r*1.18f),new Color(.55f,.57f,.60f));
   rim.transform.rotation=Quaternion.Euler(0,0,90f);
   var hub=Part(v,"Hubcap",PrimitiveType.Cylinder,
     p+new Vector3(side*(width/2f+0.005f),0,0),
     new Vector3(r*0.42f,0.03f,r*0.42f),Chrome);
   hub.transform.rotation=Quaternion.Euler(0,0,90f);
   Vector3 face=p+new Vector3(side*(width/2f+0.012f),0,0);
   var spokeC=new Color(.35f,.36f,.38f);
   foreach(float a in new[]{0f,60f,120f}){
    var spoke=Part(v,"Spoke",PrimitiveType.Cube,face,
      new Vector3(0.02f,r*1.55f,0.07f),spokeC);
    spoke.transform.rotation=Quaternion.Euler(a,0,0); }
   if(Mathf.Abs(p.x)>0.05f) for(int i=0;i<5;i++){
    float a=Mathf.Lerp(-64f,64f,i/4f)*Mathf.Deg2Rad;
    var lip=Part(v,"ArchLip",PrimitiveType.Cube,
      new Vector3(side*(Mathf.Abs(p.x)+width/2f-0.01f),
                  p.y+Mathf.Cos(a)*(r+0.045f),p.z+Mathf.Sin(a)*(r+0.045f)),
      new Vector3(0.05f,0.045f,(r+0.045f)*0.55f),
      new Color(.20f,.20f,.23f));
    lip.transform.rotation=Quaternion.Euler(a*Mathf.Rad2Deg,0,0); } }
  static void Wheels(GameObject v,float x,float zf,float zr,float r,float y,
                     float width){
   foreach(var p in new[]{new Vector3(-x,y,zf),new Vector3(x,y,zf),
                          new Vector3(-x,y,zr),new Vector3(x,y,zr)})
    WheelOne(v,p,r,width);
   foreach(float sx in new[]{-x,x}) // mudflaps behind the rear wheels
    Part(v,"Mudflap",PrimitiveType.Cube,new Vector3(sx,y-0.08f,zr-r-0.07f),
         new Vector3(width+0.04f,0.40f,0.03f),Tyre); }
  // Flush lights: dark housing proud of the panel, lens inset in it,
  // DRL strip across the top -- no floating emissive squares at night.
  static void Lights(GameObject v,float zf,float zr,float x,float yf,float yr){
   foreach(float sx in new[]{-x,x}){
    Part(v,"HeadlightHouse",PrimitiveType.Cube,new Vector3(sx,yf,zf),
         new Vector3(0.50f,0.22f,0.07f),Tyre);
    Part(v,"Headlight",PrimitiveType.Cube,
         new Vector3(sx,yf-0.01f,zf+Mathf.Sign(zf)*0.035f),
         new Vector3(0.43f,0.15f,0.03f),Head);
    Part(v,"DRL",PrimitiveType.Cube,
         new Vector3(sx,yf+0.075f,zf+Mathf.Sign(zf)*0.04f),
         new Vector3(0.40f,0.028f,0.02f),new Color(.90f,.96f,1f));
    Part(v,"Indicator",PrimitiveType.Cube,
         new Vector3(sx+Mathf.Sign(sx)*0.29f,yf,zf),
         new Vector3(0.07f,0.18f,0.06f),new Color(.92f,.52f,.10f));
    Part(v,"TaillightHouse",PrimitiveType.Cube,new Vector3(sx,yr,zr),
         new Vector3(0.48f,0.20f,0.07f),Tyre);
    Part(v,"Taillight",PrimitiveType.Cube,
         new Vector3(sx,yr,zr+Mathf.Sign(zr)*0.035f),
         new Vector3(0.42f,0.13f,0.03f),Tail); } }
  static void Mirrors(GameObject v,float y,float z,float x,bool big){
   foreach(float sx in new[]{-x,x}){
    Part(v,"MirrorStalk",PrimitiveType.Cube,
         new Vector3(Mathf.Sign(sx)*(x-0.09f),y-0.05f,z),
         new Vector3(0.18f,0.04f,0.04f),Tyre);
    Part(v,"Mirror",PrimitiveType.Cube,new Vector3(sx,y,z),
         new Vector3(0.09f,big?0.32f:0.21f,0.15f),Tyre);
    Part(v,"MirrorGlass",PrimitiveType.Cube,new Vector3(sx,y,z-0.082f),
         new Vector3(0.075f,big?0.27f:0.17f,0.015f),new Color(.65f,.78f,.88f)); } }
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
  GameObject body, hijab; Renderer shirt, head; JobStage lastStage=JobStage.Offered;
  // phase 21: the old transform.Find("DeliveryBox") found the
  // INACTIVE greybox cube, so the real FBX box never hid and the
  // passenger sat inside it. Collect the active FBX box + lid +
  // handle/latch trim deep in the visual (art quads are children
  // of the box node, so they hide with it).
  readonly System.Collections.Generic.List<GameObject> boxParts=
    new System.Collections.Generic.List<GameObject>();
  Vector3 prevPos; float swaySm, leanSm; bool posValid; // phase 19 ride sway
  static readonly Color[] Shirts={ new Color(.75f,.25f,.22f),new Color(.20f,.40f,.70f),
    new Color(.25f,.55f,.35f),new Color(.85f,.60f,.20f),new Color(.80f,.45f,.55f),new Color(.45f,.30f,.60f) };
  static readonly Color[] Skins={ new Color(.85f,.65f,.48f),new Color(.76f,.55f,.40f),new Color(.66f,.45f,.32f) };
  void Awake(){
   // Phase 70: ready-made seated passenger (Quaternius CC0 HeroRiderSeated
   // pose, helmet hidden), re-tinted per pickup. No procedural person.
   body=new GameObject("Passenger"); body.transform.SetParent(transform,false);
   body.transform.localPosition=new Vector3(0,0.55f,-0.80f);
   body.transform.localScale=Vector3.one*0.94f;
   var prefab=Resources.Load<GameObject>("Models/HeroRiderSeated");
   if(prefab){
    var go=Object.Instantiate(prefab,body.transform); go.name="PassengerModel";
    go.transform.localPosition=new Vector3(0,-0.55f,0.10f);
    go.transform.localRotation=Quaternion.identity;
    foreach(var t in go.GetComponentsInChildren<Transform>(true))
     if(t.name=="Helmet") t.gameObject.SetActive(false);
    foreach(var r in go.GetComponentsInChildren<Renderer>(true)){
     r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
     if(r.name.Contains("Body")) shirt=r;
     if(r.name.Contains("Head")) head=r; }
   }
   body.SetActive(false);
   foreach(var t in transform.GetComponentsInChildren<Transform>(true))
    if(t.gameObject.activeInHierarchy&&
       (t.name.StartsWith("DeliveryBox")||t.name.StartsWith("DtlBox")))
     boxParts.Add(t.gameObject);
  }
  void Update(){
   var j=JobSystem.I?.Active;
   bool show=j!=null&&(j.type==JobType.Passenger||j.type==JobType.VipPassenger)&&j.stage==JobStage.ToDropoff;
   if(show&&lastStage!=JobStage.ToDropoff){
    // Egyptian outfit re-roll: jacket colour on the ready-made model
    if(shirt){ var m=new Material(shirt.sharedMaterial);
      m.color=Shirts[Random.Range(0,Shirts.Length)];
      if(m.HasProperty("_Color"))m.SetColor("_Color",m.color);
      shirt.sharedMaterial=m; }
   }
   lastStage=j?.stage??JobStage.Offered;
   if(body.activeSelf!=show){ body.SetActive(show);
    foreach(var bp in boxParts) if(bp) bp.SetActive(!show); }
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
       0.008f*Mathf.Clamp01(Mathf.Abs(fwd)/6f)+Mathf.Sin(Time.time*1.7f)*0.006f;
     body.transform.localPosition=new Vector3(0f,0.55f+bob,-0.80f);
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
