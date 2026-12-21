using System.Collections.Generic; using UnityEngine;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.UI; using OjolEgypt.Jobs;
namespace OjolEgypt.Systems {
 // Phase 204 BIG LEAP 10: events you can see, hear and earn from.
 //  Ramadan  - fanous strings + crescent over the spawn avenue and the
 //             market lane, ma'idat rahman tables + iftar stall + queue,
 //             iftar-rush pay before maghrib, traffic slows, peds hurry.
 //  Wedding  - five decorated READY-MODEL cars loop the real road grid
 //             (ribbons, flower garlands, roof bows), banner + pennants +
 //             falling confetti + sidewalk crowd, horns, catering/flower
 //             offers pay more.
 //  MarketRush - banner, pennants, crate/produce stacks, shopper crowd in
 //             the market lane (x=39; the old crates sat at x=+-11 inside
 //             buildings), slow traffic, grocery/errand pay up.
 // Plus: HUD event banner (HUD.cs), job type weighting + pay multiplier +
 // Arabic tag (JobSystem.cs), traffic/ped speed multipliers (TrafficAI /
 // PedestrianAI statics). Decor is emissive primitives merged by
 // StaticCombiner (no extra lights), crowd = ready ped models, and the
 // checkpoint mini-game from phase 9 is kept (generous, never punishes).
 public enum EventKind { Ramadan, Wedding, MarketRush }
 public class EventsSystem : MonoBehaviour {
  public static EventsSystem I; public Transform player;
  public EventKind Kind { get; private set; }
  public bool MiniActive { get; private set; }
  public int Got { get; private set; } public int Need { get; private set; }
  public float TimeLeft { get; private set; }
  public int DecorPieces { get; private set; }
  public int CrowdFigures { get; private set; }
  public int ConvoyCars => convoy.Count;
  public Vector3 ConvoyHead => convoy.Count>0?convoy[0].position:Vector3.zero;
  public Vector3 EventCenter => Kind==EventKind.MarketRush
    ? new Vector3(39f,0f,4f) : new Vector3(0f,0f,20f);
  float Hour => SaveSystem.Data!=null?SaveSystem.Data.dayTime:12f;
  public bool IftarRush => Kind==EventKind.Ramadan&&Hour>=15.5f&&Hour<=20f;
  public float PayMultiplier => Kind==EventKind.Ramadan?(IftarRush?1.35f:1.15f)
    : Kind==EventKind.Wedding?1.25f:1.30f;
  // p221: premium only where the event creates the demand
  public bool AppliesTo(JobType t)=>Kind==EventKind.Ramadan
      ? t==JobType.Iftar||t==JobType.Food||t==JobType.Catering
    : Kind==EventKind.Wedding
      ? t==JobType.Catering||t==JobType.Flower||t==JobType.Passenger
      : t==JobType.Grocery||t==JobType.Errand||t==JobType.Food;
  public string JobTag => Kind==EventKind.Ramadan
      ?(IftarRush?"🌙 زحمة الفطار +٣٥٪ — ":"🌙 رمضان +١٥٪ — ")
    : Kind==EventKind.Wedding?"💒 زفة فرح +٢٥٪ — ":"🛒 زحمة السوق +٣٠٪ — ";
  public float TrafficMul => Kind==EventKind.Ramadan?(IftarRush?0.82f:0.95f)
    : Kind==EventKind.Wedding?0.90f:0.78f;
  public float PedMul => Kind==EventKind.Ramadan?(IftarRush?1.14f:0.96f)
    : Kind==EventKind.Wedding?0.92f:1.10f;
  public string BannerText => Kind==EventKind.Ramadan
      ?(IftarRush?"🌙 رمضان كريم — زحمة الفطار! طلبات الإفطار +٣٥٪"
                  :"🌙 رمضان كريم — نوّر الفوانيس، طلبات +١٥٪")
    : Kind==EventKind.Wedding?"💒 زفة فرح في الشارع — طلبات الكيترنج والورد +٢٥٪"
    : "🛒 زحمة السوق — طلبات البقالة والمشاوير +٣٠٪";
  public Color BannerColor => Kind==EventKind.Ramadan
      ? new Color(0.05f,0.42f,0.30f,0.96f)
    : Kind==EventKind.Wedding?new Color(0.78f,0.22f,0.42f,0.96f)
    : new Color(0.85f,0.45f,0.05f,0.96f);
  readonly List<GameObject> decor=new List<GameObject>();
  readonly List<Transform> convoy=new List<Transform>();
  readonly List<Material> glowMats=new List<Material>();
  GameObject ring, confetti; int lastDay=-1; float convoyDist, hornT;
  static readonly Dictionary<Color,Material> Mats=new Dictionary<Color,Material>();
  static Material Mat(Color c,bool glow=false){ var key=glow?new Color(c.r,c.g,c.b,0.5f):c;
   if(!Mats.TryGetValue(key,out var m)){ m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    m.color=c; if(m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness",0.18f);
    if(glow){ m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",c*1.7f); } Mats[key]=m; } return m; }
  void Awake(){ I=this; }
  void OnDestroy(){ if(I==this) I=null; }
  void Start(){ SaveSystem.EnsureLoaded(); Setup(SaveSystem.Data.day); }
  public static EventKind KindForDay(int day){ // p229 calendar owns Ramadan
   SeasonSystem.DateForDay(day,out int m,out int dm,out _,out _);
   if(SeasonSystem.PeriodFor(m,dm)==PeriodKind.Ramadan) return EventKind.Ramadan;
   return day%2==0?EventKind.Wedding:EventKind.MarketRush; } // p229 no Ramadan decor out of season
  public string Title=>Kind==EventKind.Ramadan?"🌙 رمضان كريم — نوّر الفوانيس"
    :Kind==EventKind.Wedding?"💒 زفة فرح — عدّي من بوابات الاحتفال":"🛒 زحمة السوق — اجمع الصناديق";
  public void Setup(int day){ Kind=KindForDay(day); lastDay=day; Build(); }
  // test/debug: force today's event without changing the save day
  public void ForceKind(EventKind k){ Kind=k;
   lastDay=SaveSystem.Data!=null?SaveSystem.Data.day:0; Build(); }
  void Build(){
   foreach(var g in decor) if(g) Destroy(g);
   decor.Clear(); convoy.Clear(); glowMats.Clear(); confetti=null;
   DecorPieces=0; CrowdFigures=0;
   if(Kind==EventKind.Ramadan) BuildRamadan();
   else if(Kind==EventKind.Wedding) BuildWedding();
   else BuildMarketRush();
   foreach(var g in decor) if(g) StaticCombiner.Combine(g.transform,"P204Decor");
   ApplyBehaviour(); StartMini(); }
  void ApplyBehaviour(){
   OjolEgypt.AI.TrafficAI.EventSpeedMul=TrafficMul;
   OjolEgypt.AI.PedestrianAI.EventSpeedMul=PedMul; }
  void Update(){ var d=SaveSystem.Data; if(d==null) return;
   if(d.day!=lastDay&&lastDay>0){ Setup(d.day); Say(Title+" — حدث النهاردة بدأ!"); }
   ApplyBehaviour(); // iftar window opens/closes with the clock
   float night=(Hour<5.5f||Hour>18.2f)?1f:0.55f;
   float pulse=d.reduceFlashing?1f:0.78f+0.42f*Mathf.Sin(Time.time*3f);
   foreach(var m in glowMats) if(m) m.SetColor("_EmissionColor",m.color*1.7f*pulse*night);
   if(convoy.Count>0){ convoyDist+=Time.deltaTime*6.5f; hornT-=Time.deltaTime;
    for(int i=0;i<convoy.Count;i++){
     SampleLoop(convoyDist-i*9.5f,out Vector3 p,out Vector3 f);
     convoy[i].position=p+Vector3.up*0.7f;
     if(f.sqrMagnitude>0.01f) convoy[i].rotation=Quaternion.LookRotation(f); }
    if(hornT<=0f&&player&&Vector3.Distance(player.position,convoy[0].position)<75f){
     hornT=Random.Range(2.5f,5.5f); if(AudioManager.I) AudioManager.I.WeddingHorn(convoy[0].position); } } // p207 spatial
   if(confetti){ float y=6.5f-Mathf.Repeat(Time.time*0.55f,4.2f);
    confetti.transform.position=new Vector3(0f,y,30f);
    confetti.transform.rotation=Quaternion.Euler(0f,Time.time*14f,0f); }
   if(!MiniActive||!player||!ring) return;
   TimeLeft-=Time.deltaTime;
   ring.transform.Rotate(0f,90f*Time.deltaTime,0f);
   if(TimeLeft<=0f){ MiniActive=false; ring.SetActive(false);
     Say("الحدث خلص المرة دي، مفيش مشكلة — ارجع بكرة 🎉"); return; }
   if(Vector3.Distance(player.position,ring.transform.position)<5f) Collect(); }
  // rounded-rectangle loop on real lanes round the spawn block:
  // north x=+3.2, east z=74.8, south x=74.8, west z=-74.8, north x=-74.8
  static readonly Vector2[] LoopPts={
   new Vector2(3.2f,-74.8f),new Vector2(3.2f,74.8f),new Vector2(74.8f,74.8f),
   new Vector2(74.8f,-74.8f),new Vector2(-74.8f,-74.8f),new Vector2(-74.8f,74.8f),
   new Vector2(3.2f,74.8f)};
  static void SampleLoop(float dist,out Vector3 pos,out Vector3 fwd){
   float total=0f; var lens=new float[LoopPts.Length-1];
   for(int i=0;i<lens.Length;i++){ lens[i]=Vector2.Distance(LoopPts[i],LoopPts[i+1]); total+=lens[i]; }
   float d=Mathf.Repeat(dist,total);
   for(int i=0;i<lens.Length;i++){ if(d>lens[i]){ d-=lens[i]; continue; }
    Vector2 a=LoopPts[i],b=LoopPts[i+1]; Vector2 p=Vector2.Lerp(a,b,lens[i]>0?d/lens[i]:0f);
    Vector2 f=(b-a).normalized; pos=new Vector3(p.x,0f,p.y); fwd=new Vector3(f.x,0f,f.y); return; }
   pos=new Vector3(3.2f,0f,0f); fwd=Vector3.forward; }
  void StartMini(){ Got=0; Need=Kind==EventKind.Ramadan?8:Kind==EventKind.Wedding?6:10;
   TimeLeft=Need*45f; MiniActive=true; PlaceRing(); }
  public static bool RingIsAnnulus{get;private set;} // p246 test hook
  void PlaceRing(){ if(!ring){ // p246 flat annulus, was a solid 7m gold pancake
     ring=new GameObject("EventRing");
     ring.transform.localScale=new Vector3(3.5f,1f,3.5f);
     ring.AddComponent<MeshFilter>().sharedMesh=OjolEgypt.Jobs.JobMarker.AnnulusMesh();
     var rr=ring.AddComponent<MeshRenderer>();
     var m=Mat(new Color(1f,.75f,.15f),true); rr.sharedMaterial=m; glowMats.Add(m);
     rr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
     rr.receiveShadows=false; RingIsAnnulus=true; }
   ring.SetActive(true);
   Vector3 c=player?player.position:Vector3.zero;
   float a=Random.Range(0f,Mathf.PI*2f), r=Random.Range(60f,180f);
   Vector3 p=Kind==EventKind.MarketRush
     ? new Vector3(39f+Random.Range(-5f,5f),0.4f,Random.Range(-120f,120f))
     : c+new Vector3(Mathf.Cos(a)*r,0f,Mathf.Sin(a)*r);
   ring.transform.position=new Vector3(Mathf.Clamp(p.x,-400f,400f),0.07f,Mathf.Clamp(p.z,-400f,400f)); }
  public void Collect(){ if(!MiniActive) return; Got++;
   if(Kind==EventKind.Ramadan){ SaveSystem.Data.lanternsLit++; }
   if(AudioManager.I) AudioManager.I.Pickup();
   if(Got>=Need){ MiniActive=false; if(ring) ring.SetActive(false);
     int reward=Kind==EventKind.Wedding?60:50; // p221 daily-repeatable, was 180/220
     EconomySystem.Earn(reward,"event "+Kind); EconomySystem.AddXp(25);
     SaveSystem.Data.eventWins++; SaveSystem.Save();
     Say($"🎉 خلصت حدث النهاردة! +{reward} ج.م"); if(AudioManager.I) AudioManager.I.Cash(); }
   else { Say($"{Title.Split('—')[0]} {Got}/{Need} ⭐"); PlaceRing(); } }
  void Say(string m){ if(Toast.I) Toast.I.Show(m); }
  // ---- decor helpers -------------------------------------------------
  GameObject Prim(Transform parent,PrimitiveType type,Vector3 pos,Vector3 scale,Color c,bool glow=false){
   var g=GameObject.CreatePrimitive(type); g.transform.SetParent(parent,false);
   g.transform.localPosition=pos; g.transform.localScale=scale; Destroy(g.GetComponent<Collider>());
   var m=Mat(c,glow); g.GetComponent<Renderer>().sharedMaterial=m;
   if(glow&&!glowMats.Contains(m)) glowMats.Add(m);
   DecorPieces++; return g; }
  GameObject Box(Transform p,Vector3 pos,Vector3 s,Color c,bool glow=false)=>
   Prim(p,PrimitiveType.Cube,pos,s,c,glow);
  GameObject Cyl(Transform p,Vector3 pos,float dia,float h,Color c,bool glow=false)=>
   Prim(p,PrimitiveType.Cylinder,pos,new Vector3(dia,h,dia),c,glow);
  GameObject Sph(Transform p,Vector3 pos,float dia,Color c,bool glow=false)=>
   Prim(p,PrimitiveType.Sphere,pos,Vector3.one*dia,c,glow);
  void Beam(Transform p,Vector3 a,Vector3 b,float thick,Color c,bool glow=false){
   Vector3 mid=(a+b)*0.5f, dir=b-a; float len=dir.magnitude;
   var g=Box(p,mid,new Vector3(thick,thick,len),c,glow);
   if(len>0.01f) g.transform.localRotation=Quaternion.LookRotation(dir.normalized); }
  static Font signFont; static bool signTried; static Material signMat219;
  // p219: legacy font material is Cull Off + ZTest Always, so the mirrored
  // back face drew through the board over the correct face (رمضان كريم
  // read mirrored). Same depth-tested back-culled unlit atlas as city signs.
  static Material SignMat219{ get{ if(!signMat219&&signFont){
    var charset=new System.Text.StringBuilder();
    for(int ch=0x20;ch<=0x7E;ch++) charset.Append((char)ch);
    for(int ch=0xFB50;ch<=0xFBFF;ch++) charset.Append((char)ch);
    for(int ch=0xFE70;ch<=0xFEFF;ch++) charset.Append((char)ch);
    signFont.RequestCharactersInTexture(charset.ToString(),64);
    var sh=Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Unlit/Transparent");
    signMat219=new Material(sh);
    var src=signFont.material.mainTexture; Texture atlas=src;
    if(src){ var rt=RenderTexture.GetTemporary(src.width,src.height,0,RenderTextureFormat.ARGB32);
     Graphics.Blit(src,rt); var prev=RenderTexture.active; RenderTexture.active=rt;
     var copy=new Texture2D(src.width,src.height,TextureFormat.RGBA32,true);
     copy.ReadPixels(new Rect(0,0,src.width,src.height),0,0);
     RenderTexture.active=prev; RenderTexture.ReleaseTemporary(rt);
     var px=copy.GetPixels32();
     for(int i=0;i<px.Length;i++){ px[i].r=255; px[i].g=255; px[i].b=255; }
     copy.SetPixels32(px); copy.Apply(true,false); atlas=copy; }
    if(signMat219.HasProperty("_BaseMap")) signMat219.SetTexture("_BaseMap",atlas);
    if(signMat219.HasProperty("_MainTex")) signMat219.SetTexture("_MainTex",atlas);
    if(signMat219.HasProperty("_BaseColor")) signMat219.SetColor("_BaseColor",new Color(1f,.96f,.85f,1f));
    if(signMat219.HasProperty("_Color")) signMat219.SetColor("_Color",new Color(1f,.96f,.85f,1f));
    if(signMat219.HasProperty("_Surface")) signMat219.SetFloat("_Surface",1f);
    if(signMat219.HasProperty("_SrcBlend")) signMat219.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
    if(signMat219.HasProperty("_DstBlend")) signMat219.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
    if(signMat219.HasProperty("_ZWrite")) signMat219.SetFloat("_ZWrite",0f);
    if(signMat219.HasProperty("_ZTest")) signMat219.SetFloat("_ZTest",(float)UnityEngine.Rendering.CompareFunction.LessEqual);
    if(signMat219.HasProperty("_Cull")) signMat219.SetFloat("_Cull",(float)UnityEngine.Rendering.CullMode.Back);
    signMat219.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
    signMat219.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent; }
   return signMat219; } }
  void Sign(Transform p,string text,Vector3 pos,float rotY,float height,Color col){
   if(!signTried){ signTried=true;
    signFont=Resources.Load<Font>("Fonts/OjolArabicUI-Bold")
      ??Resources.Load<Font>("Fonts/NotoSansArabic-Bold"); }
   if(!signFont) return;
   var go=new GameObject("EventSign"); go.transform.SetParent(p,false);
   go.transform.localPosition=pos; go.transform.localRotation=Quaternion.Euler(0f,rotY,0f);
   var tm=go.AddComponent<TextMesh>(); tm.font=signFont;
   tm.text=ArabicShaper.ShapeWorld(text); tm.richText=false;
   tm.fontSize=64; tm.characterSize=height*8.2f/64f;
   tm.anchor=TextAnchor.MiddleCenter; tm.alignment=TextAlignment.Center; tm.color=col;
   var r=go.GetComponent<Renderer>(); r.sharedMaterial=SignMat219??signFont.material;
   r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   DecorPieces++; }
  void Banner(Transform p,Vector3 centre,float width,string text,Color board,Color trim){
   Box(p,centre,new Vector3(width,1.5f,0.18f),board);
   Box(p,centre+Vector3.up*0.82f,new Vector3(width+0.2f,0.16f,0.22f),trim,true);
   Box(p,centre-Vector3.up*0.82f,new Vector3(width+0.2f,0.16f,0.22f),trim,true);
   // p246: city convention (CityGenerator) — TextMesh reads from local
   // -Z, so the south face (-Z side, reader looking +Z) is rot0 and the
   // north face rot180. These were swapped: both faces were back-culled
   // and every event banner read as a blank board (phase245-market-rush).
   Sign(p,text,centre+new Vector3(0f,0f,-0.16f),0f,0.62f,new Color(1f,.96f,.85f));
   Sign(p,text,centre+new Vector3(0f,0f,0.16f),180f,0.62f,new Color(1f,.96f,.85f)); }
  void Crowd(Vector3 pos,float yaw,string model){
   var prefab=Resources.Load<GameObject>("Models/"+model); if(!prefab) return;
   var go=Object.Instantiate(prefab); go.name="EventCrowd_"+model;
   go.transform.position=pos; go.transform.rotation=Quaternion.Euler(0f,yaw,0f);
   foreach(var c in go.GetComponentsInChildren<Collider>()) Object.Destroy(c);
   decor.Add(go); CrowdFigures++; DecorPieces++; }
  static readonly string[] CrowdModels={"PedGalabeya","PedHijab","PedCasual",
   "PedWoman","PedWorker","PedFarmer","PedAbaya","PedHoodie","PedBusiness","PedHijabGirl"};
  // ---- Ramadan -------------------------------------------------------
  void Fanous(Transform p,Vector3 pos,Color c){
   Cyl(p,pos+Vector3.up*0.27f,0.34f,0.10f,new Color(.85f,.65f,.2f));       // cap
   Cyl(p,pos,0.30f,0.42f,c,true); // p239 fanous true scale, was candy cylinder                                          // glowing body
   Cyl(p,pos-Vector3.up*0.25f,0.26f,0.09f,new Color(.85f,.65f,.2f));      // base
   Sph(p,pos-Vector3.up*0.37f,0.10f,new Color(.85f,.65f,.2f),true); }     // finial
  void LanternString(Transform p,Vector3 a,Vector3 b,int n,int seed){
   Color[] cols={new Color(.95f,.58f,.16f),new Color(.82f,.36f,.34f),
                 new Color(.30f,.62f,.52f),new Color(.92f,.72f,.30f)}; // p239 warm fanous palette, no neon
   Vector3 prev=a;
   for(int i=1;i<=8;i++){ float t=i/8f;
    Vector3 pt=Vector3.Lerp(a,b,t); pt.y-=Mathf.Sin(t*Mathf.PI)*0.9f;
    Beam(p,prev,pt,0.045f,new Color(.12f,.12f,.14f)); prev=pt; }
   for(int i=0;i<n;i++){ float t=(i+0.5f)/n;
    Vector3 pt=Vector3.Lerp(a,b,t); pt.y-=Mathf.Sin(t*Mathf.PI)*0.9f;
    Beam(p,pt,pt-Vector3.up*0.55f,0.04f,new Color(.12f,.12f,.14f));
    Fanous(p,pt-Vector3.up*1.05f,cols[(i+seed)%4]); } }
  void BuildRamadan(){ var root=new GameObject("RamadanDecor"); decor.Add(root);
   var T=root.transform;
   // strings over the spawn avenue + market lane, in the player's view
   for(int s=0;s<4;s++){ float z=2f+s*12f;
    LanternString(T,new Vector3(-13f,7.6f,z),new Vector3(13f,7.6f,z),7,s); }
   for(int s=0;s<3;s++){ float z=-14f+s*16f;
    LanternString(T,new Vector3(28f,7.6f,z),new Vector3(50f,7.6f,z),6,s+1); }
   Banner(T,new Vector3(0f,6.7f,14f),9.5f,"رمضان كريم",
     new Color(.06f,.40f,.28f),new Color(1f,.80f,.25f));
   // crescent + star over the avenue
   Vector3 cc=new Vector3(0f,9.2f,26f);
   for(int i=0;i<14;i++){ float a=Mathf.Lerp(-2.25f,2.25f,i/13f);
    Sph(T,cc+new Vector3(Mathf.Sin(a)*1.7f,Mathf.Cos(a)*1.7f,0f),0.42f,
        new Color(1f,.80f,.25f),true); }
   Box(T,cc+new Vector3(0.85f,0.35f,0f),new Vector3(0.95f,0.22f,0.22f),new Color(1f,.80f,.25f),true);
   Box(T,cc+new Vector3(0.85f,0.35f,0f),new Vector3(0.22f,0.95f,0.22f),new Color(1f,.80f,.25f),true);
   // ma'idat rahman: long tables on the east sidewalk
   for(int tb=0;tb<3;tb++){ float z=8f+tb*9f;
    Box(T,new Vector3(10.2f,0.78f,z),new Vector3(1.3f,0.10f,7.2f),new Color(.96f,.94f,.88f));
    Box(T,new Vector3(10.2f,0.72f,z),new Vector3(1.36f,0.10f,7.2f),new Color(.75f,.18f,.22f));
    for(int l=0;l<4;l++) Box(T,new Vector3(10.8f+(l%2==0?-0.5f:0.5f),0.36f,z-3f+(l/2)*6f),
      new Vector3(0.09f,0.72f,0.09f),new Color(.35f,.28f,.22f));
    Box(T,new Vector3(9.7f,0.45f,z),new Vector3(0.35f,0.08f,7.2f),new Color(.55f,.40f,.26f));
    Box(T,new Vector3(11.9f,0.45f,z),new Vector3(0.35f,0.08f,7.2f),new Color(.55f,.40f,.26f));
    for(int pl=0;pl<6;pl++){ float pz=z-3f+pl*1.2f;
     Cyl(T,new Vector3(10.8f,0.86f,pz),0.42f,0.05f,Color.white);
     Sph(T,new Vector3(10.8f,0.92f,pz),0.30f,pl%2==0?new Color(.85f,.55f,.20f):new Color(.45f,.25f,.12f));
     Cyl(T,new Vector3(11.25f,0.98f,pz+0.35f),0.13f,0.32f,new Color(.25f,.55f,.85f)); } }
   // iftar stall west side: pots, dates, karkadeh, sign, queue
   Box(T,new Vector3(-10.6f,0.55f,22f),new Vector3(1.6f,1.1f,4.6f),new Color(.45f,.32f,.20f));
   Box(T,new Vector3(-10.6f,2.55f,22f),new Vector3(2.0f,0.10f,5.2f),new Color(.10f,.45f,.32f));
   for(int pp=0;pp<4;pp++) Cyl(T,new Vector3(-10.6f,1.35f,20.4f+pp*1.05f),0.72f,0.55f,
     new Color(.72f,.74f,.78f));
   for(int cr=0;cr<3;cr++){ Box(T,new Vector3(-9.2f,0.30f,20.2f+cr*1.5f),
       new Vector3(0.9f,0.6f,1.1f),new Color(.62f,.44f,.24f));
     Sph(T,new Vector3(-9.2f,0.72f,20.2f+cr*1.5f),0.62f,new Color(.38f,.20f,.10f)); }
   Cyl(T,new Vector3(-9.3f,0.85f,24.6f),0.55f,1.1f,new Color(.62f,.10f,.22f),true);
   Banner(T,new Vector3(-10.6f,3.35f,22f),4.6f,"مائدة الرحمن",
     new Color(.06f,.40f,.28f),new Color(1f,.80f,.25f));
   for(int q=0;q<3;q++) Crowd(new Vector3(-8.6f,0f,20f+q*1.8f),-90f,CrowdModels[q]);
   for(int q=0;q<2;q++) Crowd(new Vector3(9.55f,0f,9f+q*10f),90f,CrowdModels[5+q]); }
  // ---- Wedding -------------------------------------------------------
  void Pennants(Transform p,Vector3 a,Vector3 b,int n,int seed){
   Color[] cols={new Color(1f,.45f,.65f),Color.white,new Color(1f,.80f,.25f),
                 new Color(.45f,.75f,1f),new Color(.55f,.90f,.60f)};
   Vector3 prev=a;
   for(int i=1;i<=8;i++){ float t=i/8f;
    Vector3 pt=Vector3.Lerp(a,b,t); pt.y-=Mathf.Sin(t*Mathf.PI)*0.8f;
    Beam(p,prev,pt,0.04f,new Color(.15f,.15f,.17f)); prev=pt; }
   for(int i=0;i<n;i++){ float t=(i+0.5f)/n;
    Vector3 pt=Vector3.Lerp(a,b,t); pt.y-=Mathf.Sin(t*Mathf.PI)*0.8f;
    var f=Box(p,pt-Vector3.up*0.27f,new Vector3(0.42f,0.52f,0.05f),cols[(i+seed)%5]);
    f.transform.localRotation=Quaternion.Euler(0f,0f,(i%2==0?1f:-1f)*7f); } }
  void BuildWedding(){ var root=new GameObject("WeddingDecor"); decor.Add(root);
   var T=root.transform;
   Banner(T,new Vector3(0f,6.2f,34f),12f,"ألف مبروك",
     new Color(.80f,.24f,.44f),new Color(1f,.85f,.35f));
   for(int s=0;s<3;s++){ float z=14f+s*10f;
    Pennants(T,new Vector3(-13f,6.8f,z),new Vector3(13f,6.8f,z),11,s); }
   // sidewalk crowd watching the convoy
   for(int q=0;q<4;q++) Crowd(new Vector3(9.6f,0f,8f+q*7f),-90f,CrowdModels[q%10]);
   for(int q=0;q<1;q++) Crowd(new Vector3(-9.6f,0f,20f),90f,CrowdModels[4]);
   // confetti sheet over the road (one merged mesh, falls + spins)
   confetti=new GameObject("WeddingConfetti"); decor.Add(confetti);
   Color[] cc={new Color(1f,.45f,.65f),new Color(1f,.85f,.30f),
               new Color(.40f,.75f,1f),new Color(.55f,.95f,.60f),Color.white};
   var rng=new System.Random(204);
   for(int i=0;i<90;i++){
    var g=Box(confetti.transform,
      new Vector3((float)(rng.NextDouble()*16-8),(float)(rng.NextDouble()*4.2-2.1),
                  (float)(rng.NextDouble()*14-7)),
      new Vector3(0.22f,0.03f,0.34f),cc[i%5]);
    g.transform.localRotation=Quaternion.Euler((float)rng.NextDouble()*180f,
      (float)rng.NextDouble()*180f,0f); }
   confetti.transform.position=new Vector3(0f,6.5f,30f);
   // convoy: ready-model cars, decorated, head starts by the spawn
   string[] models={"CarSedan","CarSUV","CarHatch","CarSedan","CarSUV"};
   convoyDist=74.8f+16f; // head at (3.2,16) heading north
   for(int i=0;i<5;i++){ var car=new GameObject("WeddingCar"+i);
    decor.Add(car); convoy.Add(car.transform);
    var prefab=Resources.Load<GameObject>("Models/"+models[i]);
    if(prefab){ var go=Object.Instantiate(prefab,car.transform); go.name=models[i];
     go.transform.localPosition=new Vector3(0,-0.7f,0);
     go.transform.localRotation=Quaternion.Euler(-90f,0,0);
     go.transform.localScale=Vector3.one*100f;
     foreach(var c in go.GetComponentsInChildren<Collider>()) Object.Destroy(c);
     OjolEgypt.AI.VehicleVariants.TintPaint(go); }
    var ct=car.transform;
    // flower garland across the hood + roof bow + ribbons (car forward +Z)
    Color[] fl={new Color(1f,.45f,.65f),Color.white,new Color(.92f,.25f,.35f)};
    for(int f=0;f<7;f++) Sph(ct,new Vector3(-0.72f+f*0.24f,0.60f,1.72f),0.23f,fl[f%3]);
    for(int f=0;f<5;f++) Sph(ct,new Vector3(-0.48f+f*0.24f,1.04f,0.55f),0.20f,fl[(f+1)%3]);
    var bowL=Box(ct,new Vector3(-0.34f,1.22f,-0.15f),new Vector3(0.46f,0.10f,0.26f),
      new Color(1f,.45f,.65f),true); bowL.transform.localRotation=Quaternion.Euler(0f,28f,0f);
    var bowR=Box(ct,new Vector3(0.34f,1.22f,-0.15f),new Vector3(0.46f,0.10f,0.26f),
      new Color(1f,.45f,.65f),true); bowR.transform.localRotation=Quaternion.Euler(0f,-28f,0f);
    Beam(ct,new Vector3(0f,0.78f,2.05f),new Vector3(-0.75f,0.55f,1.15f),0.09f,Color.white,true);
    Beam(ct,new Vector3(0f,0.78f,2.05f),new Vector3(0.75f,0.55f,1.15f),0.09f,Color.white,true);
    SampleLoop(convoyDist-i*9.5f,out Vector3 p,out Vector3 fw);
    car.transform.position=p+Vector3.up*0.7f;
    car.transform.rotation=Quaternion.LookRotation(fw); } }
  // ---- Market rush ---------------------------------------------------
  void BuildMarketRush(){ var root=new GameObject("MarketRushDecor"); decor.Add(root);
   var T=root.transform; float mx=39f;
   Banner(T,new Vector3(mx,6.7f,-21f),9.5f,"زحمة السوق",
     new Color(.88f,.46f,.06f),new Color(1f,.85f,.35f));
   for(int s=0;s<3;s++){ float z=-12f+s*16f;
    Pennants(T,new Vector3(mx-11f,6.8f,z),new Vector3(mx+11f,6.8f,z),11,s+2); }
   // crate + produce stacks spilling to the lane edges (centre stays clear)
   Color[] prod={new Color(.92f,.48f,.14f),new Color(.38f,.78f,.30f),
                 new Color(.90f,.26f,.26f),new Color(.96f,.80f,.25f)};
   for(int i=0;i<10;i++){ float side=i%2==0?-1f:1f, z=-18f+i*6.4f, x=mx+side*7.4f;
    Box(T,new Vector3(x,0.42f,z),new Vector3(1.5f,0.84f,1.5f),new Color(.62f,.44f,.24f));
    Box(T,new Vector3(x-side*0.4f,1.22f,z+0.3f),new Vector3(1.2f,0.72f,1.2f),new Color(.55f,.38f,.20f));
    for(int pr=0;pr<5;pr++) Sph(T,new Vector3(x-side*0.4f+(pr%3-1)*0.34f,1.68f,
      z+0.3f+(pr/3-0.5f)*0.4f),0.34f,prod[(i+pr)%4]);
    Cyl(T,new Vector3(x+side*1.5f,0.55f,z-1.2f),0.85f,1.1f,new Color(.78f,.66f,.46f)); }
   // hand cart + scale + price boards in the lane edge
   Box(T,new Vector3(mx-6.2f,0.85f,8f),new Vector3(1.7f,0.12f,2.6f),new Color(.55f,.38f,.20f));
   Cyl(T,new Vector3(mx-6.2f,0.45f,8.9f),0.9f,0.14f,new Color(.20f,.20f,.22f));
   Beam(T,new Vector3(mx-6.2f,0.85f,6.8f),new Vector3(mx-6.2f,0.25f,5.4f),0.09f,new Color(.40f,.30f,.18f));
   for(int pr=0;pr<6;pr++) Sph(T,new Vector3(mx-6.2f+(pr%2-0.5f)*0.7f,1.12f,
     7.2f+(pr/2)*0.8f),0.52f,prod[pr%4]);
   for(int pb=0;pb<4;pb++){ float side=pb%2==0?-1f:1f, z=-8f+pb*13f;
    Box(T,new Vector3(mx+side*6.4f,1.55f,z),new Vector3(0.10f,1.5f,1.1f),new Color(.10f,.32f,.36f)); // p241 no blank cream board
    Box(T,new Vector3(mx+side*6.4f,2.42f,z),new Vector3(0.12f,0.24f,1.1f),new Color(.85f,.30f,.20f),true);
    Sign(T,pb%2==0?"عرض اليوم":"طازة",new Vector3(mx+side*6.32f,1.70f,z),side>0?-90f:90f,0.34f,new Color(1f,.96f,.85f)); }
   // shopper crowd along both stall rows
   for(int q=0;q<2;q++) Crowd(new Vector3(mx-4.6f,0f,-8f+q*18f),-90f,CrowdModels[q%10]);
   for(int q=0;q<2;q++) Crowd(new Vector3(mx+4.6f,0f,0f+q*18f),90f,CrowdModels[(q+5)%10]); }
 }
}
