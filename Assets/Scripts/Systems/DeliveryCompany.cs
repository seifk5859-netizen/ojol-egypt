using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player;
using OjolEgypt.City; using OjolEgypt.UI;
namespace OjolEgypt.Systems {
 // p266 HUGE LEAP 72: OWN DELIVERY COMPANY. Buy the HQ office across
 // the spawn intersection from the koshary shop, hire 3 named riders,
 // assign orders (manual rush button or auto-dispatch), watch the
 // fleet bikes leave the marked asphalt bays, ride real lane-offset
 // routes across the city, deliver, and come back. Revenue banks on
 // delivery; salaries + rent settle daily; 3 upgrade tracks (fleet /
 // office / ads); «شركتي» phone tab + HQ interact point. Ready-made
 // models only (DeliveryMotorbike + HeroRiderSeated, company colours).
 // Fleet bays are painted on the asphalt parking lane (z=-5.4) --
 // never on the sidewalk (p249 rule).
 [DefaultExecutionOrder(940)]
 public class DeliveryCompany : MonoBehaviour {
  public static DeliveryCompany I;
  public static bool AutoDispatch=true; // test harness disables until its block
  public PlayerController player;
  public static readonly Vector3 Door=new Vector3(-14f,0f,-12.5f);
  public const int BuyPrice=18000;
  public const int RiderCount=3;
  public static readonly string[] Names={"كابتن سامي","كابتن هاني","كابتن وليد"};
  public static readonly string[] Nicknames={"الأمين","السريع","الخبير"};
  public static readonly int[] HireCost={1500,2500,4000};
  public static readonly int[] Salary={180,240,320};
  static readonly float[] Skill={8.6f,9.8f,11.0f};      // cruise m/s
  static readonly float[] PayMul={1.0f,1.15f,1.35f};    // order value
  public static readonly Color[] RiderColors={
    new Color(.96f,.45f,.08f),new Color(.05f,.65f,.62f),
    new Color(.55f,.32f,.90f)};
  public static readonly string[] UpgradeNames=
    {"أسطول أسرع","مكتب أكبر","إعلانات أكتر"};
  public static int UpgradeCost(int lvl)=>lvl>=3?-1:2000+lvl*2500;
  public bool Owned=>SaveSystem.Data.coOwned;
  public bool PanelOpen=>panel&&panel.activeSelf;
  public int Pieces{get;private set;}
  public int HiredCount{ get{ int n=0;
    for(int i=0;i<RiderCount;i++) if(Hired(i)) n++; return n; } }
  public bool Hired(int i)=>(SaveSystem.Data.coRiders&(1<<i))!=0;
  public int UpgradeLevel(int i){ var d=SaveSystem.Data;
   int[] u={d.coUpFleet,d.coUpOffice,d.coUpAds};
   return u[Mathf.Clamp(i,0,2)]; }
  public int DailyCosts{ get{ int s=400; // HQ rent
    for(int i=0;i<RiderCount;i++) if(Hired(i)) s+=Salary[i];
    return s; } }
  // expected revenue/day at current staff+upgrades (panel forecast)
  public int ForecastRevenue{ get{ var d=SaveSystem.Data;
    float ordersPerRider=5f+d.coUpAds*1.5f;
    float avg=150f*(1f+d.coUpOffice*0.12f);
    float total=0f;
    for(int i=0;i<RiderCount;i++) if(Hired(i))
      total+=ordersPerRider*avg*PayMul[i];
    return Mathf.RoundToInt(total); } }

  class Fleet{
   public GameObject go; public Transform visual,wheelF,wheelR,plate;
   public List<Vector3> route=new List<Vector3>();
   public float total=1f,travelled,speed,destAt,waitLeft;
   public int stage; // 0 parked,1 outbound,2 waiting,3 returning
   public int orderPay; public string destName="";
   public float Progress=>stage==0?0f
     :Mathf.Clamp01(travelled/Mathf.Max(1f,total));
  }
  readonly Fleet[] fleet=new Fleet[RiderCount];
  static readonly Vector3[] Bays={
    new Vector3(-21f,0f,-5.4f),new Vector3(-14f,0f,-5.4f),
    new Vector3(-7f,0f,-5.4f)};
  static readonly Vector3[] Dests={
    new Vector3(72.6f,0f,30f),new Vector3(-72.6f,0f,-30f),
    new Vector3(30f,0f,72.6f),new Vector3(-30f,0f,-72.6f),
    new Vector3(150.6f,0f,-30f),new Vector3(-150.6f,0f,30f),
    new Vector3(72.6f,0f,-108f),new Vector3(-108f,0f,72.6f)};
  static readonly string[] DestNames={
    "شارع السوق","عند الجامع الكبير","كورنيش النيل","ميدان المحطة",
    "الحي الجديد","حارة النجارين","عند الورشة","جنب المدرسة"};
  public int RiderStage(int i)=>fleet[i]!=null?fleet[i].stage:-1;
  public float RiderProgress(int i)=>fleet[i]!=null?fleet[i].Progress:0f;
  public Vector3 RiderPos(int i)=>fleet[i]!=null&&fleet[i].go
    ?fleet[i].go.transform.position:Vector3.zero;
  public bool RiderVisible(int i)=>fleet[i]!=null&&fleet[i].go
    &&fleet[i].go.activeInHierarchy;
  public string RiderStatus(int i){
   if(!Hired(i)) return "لسه ما اتوظفش";
   var f=fleet[i];
   if(f==null||f.stage==0) return "واقف في المقر جاهز";
   if(f.stage==1) return "طالع يوصل "+f.destName;
   if(f.stage==2) return "بيسلّم عند "+f.destName;
   return "راجع المقر"; }

  GameObject root,fleetRoot,panel,buyBtnGo,assignBtnGo,settleBtnGo;
  Text statsText,forecastText,titleText;
  readonly Text[] riderTexts=new Text[RiderCount];
  readonly Text[] riderBtnTexts=new Text[RiderCount];
  readonly Text[] upTexts=new Text[3];
  TextMesh signOut,signSub;
  float visT,autoT=6f,panelT; int lastDay=-1,orderSeq;
  static readonly Color Navy=new Color(.07f,.13f,.28f),
   Orange=new Color(.96f,.45f,.08f), Cream=new Color(.96f,.92f,.82f),
   Teal=new Color(.05f,.42f,.44f), Green=new Color(.14f,.55f,.28f),
   Glass=new Color(.55f,.78f,.85f), Steel=new Color(.55f,.58f,.62f),
   Glow=new Color(1f,.82f,.45f), White=new Color(.95f,.95f,.93f);
  readonly Dictionary<Color,Material> mats=new Dictionary<Color,Material>();
  Material Mat(Color c){ if(!mats.TryGetValue(c,out var m)){
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")
      ??Shader.Find("Standard"));
    m.color=c; if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",0.25f);
    mats[c]=m; } return m; }
  GameObject Prim(string n,PrimitiveType t,Vector3 p,Vector3 s,Color c,
      Transform parent){
   var go=GameObject.CreatePrimitive(t); go.name=n;
   go.transform.SetParent(parent,false);
   go.transform.localPosition=p; go.transform.localScale=s;
   go.GetComponent<Renderer>().sharedMaterial=Mat(c);
   var cc=go.GetComponent<Collider>(); if(cc)Destroy(cc);
   Pieces++; return go; }
  GameObject Box(string n,Vector3 p,Vector3 s,Color c,Transform parent)=>
   Prim(n,PrimitiveType.Cube,p,s,c,parent);
  GameObject Cyl(string n,Vector3 p,float d,float h,Color c,Transform parent)=>
   Prim(n,PrimitiveType.Cylinder,p,new Vector3(d,h*0.5f,d),c,parent);
  string CompanyName{ get{ var n=SaveSystem.Data.riderName;
    return "شركة "+(string.IsNullOrWhiteSpace(n)?"الكابتن":n)
      +" للتوصيل"; } }
  void Awake(){ I=this; }
  void Start(){ var rngState=Random.state;
   SaveSystem.EnsureLoaded(); lastDay=SaveSystem.Data.day;
   BuildHQ(); BuildFleet(); BuildPanel();
   Point(Door+new Vector3(0f,0f,3.9f),
     Owned?"إدارة شركتك 🏢":"اشتري مقر الشركة 🏢",Open);
   RefreshWorld();
   if(root)root.SetActive(false);
   Random.state=rngState; }
  void Point(Vector3 at,string prompt,System.Action use){
   var go=new GameObject("CompanyInteract");
   go.transform.SetParent(transform,false); go.transform.position=at;
   var ip=go.AddComponent<InteractPoint>();
   ip.prompt=prompt; ip.onUse=use; ip.player=player; }

  // ---- HQ building (storefront overlay, fleet bays on asphalt) ----
  void BuildHQ(){
   root=new GameObject("CompanyHQRoot");
   root.transform.SetParent(transform,false);
   var t=root.transform;
   // main sign board facing the spawn road (reader to the north)
   Box("CoSignBoard",new Vector3(-14f,6.1f,-10.6f),
     new Vector3(13f,1.7f,0.35f),Navy,t);
   Box("CoSignTrim",new Vector3(-14f,7.02f,-10.6f),
     new Vector3(13.3f,0.2f,0.45f),Orange,t);
   Box("CoSignTrim2",new Vector3(-14f,5.18f,-10.6f),
     new Vector3(13.3f,0.16f,0.45f),Orange,t);
   signOut=Sign(t,"مقر شركة توصيل للبيع",
     new Vector3(-14f,6.25f,-10.38f),180f,0.85f,12f);
   signSub=Sign(t,"وصّلها • طلبات • أسطول",
     new Vector3(-14f,5.55f,-10.38f),180f,0.42f,9f);
   // upper office floor so the HQ reads as a real building, not a kiosk
   Box("CoUpper",new Vector3(-14f,8.6f,-12.6f),
     new Vector3(14.5f,3.4f,3.6f),new Color(.88f,.76f,.58f),t);
   Box("CoRoof",new Vector3(-14f,10.45f,-12.6f),
     new Vector3(15.1f,0.35f,4.1f),Navy,t);
   for(int i=0;i<6;i++){
     Box("CoUpperWin",new Vector3(-19.6f+i*2.25f,8.7f,-10.75f),
       new Vector3(1.5f,1.7f,0.12f),Glass,t);
     Box("CoUpperSill",new Vector3(-19.6f+i*2.25f,7.78f,-10.72f),
       new Vector3(1.7f,0.14f,0.16f),Cream,t); }
   Cyl("CoRoofTank",new Vector3(-19f,11.15f,-13.2f),1.3f,1.1f,Steel,t);
   Box("CoRoofAC",new Vector3(-9.5f,10.95f,-13f),
     new Vector3(1.4f,0.7f,0.9f),Steel,t);
   // glass office front + door + awning
   Box("CoGlass",new Vector3(-17.5f,1.9f,-10.75f),
     new Vector3(5.6f,3.2f,0.18f),Glass,t);
   Box("CoGlass2",new Vector3(-10.5f,1.9f,-10.75f),
     new Vector3(5.6f,3.2f,0.18f),Glass,t);
   for(int i=0;i<5;i++)
     Box("CoMullion",new Vector3(-20.1f+i*3.05f,1.9f,-10.62f),
       new Vector3(0.16f,3.3f,0.1f),Navy,t);
   Box("CoDoor",new Vector3(-14f,1.55f,-10.68f),
     new Vector3(1.7f,3.1f,0.16f),Teal,t);
   Box("CoDoorGlass",new Vector3(-14f,2.15f,-10.58f),
     new Vector3(1.15f,1.5f,0.08f),Glass,t);
   Cyl("CoDoorKnob",new Vector3(-13.35f,1.5f,-10.5f),0.12f,0.12f,Glow,t);
   for(int i=0;i<9;i++) Box("CoAwning",
     new Vector3(-19.9f+i*1.48f,3.85f,-9.9f),
     new Vector3(1.48f,0.09f,1.9f),i%2==0?Orange:Cream,t)
     .transform.localRotation=Quaternion.Euler(14f,0,0);
   // office life behind glass: desks, chairs, wall map board
   for(int i=0;i<3;i++){
     float dx=-18.5f+i*4.5f;
     Box("CoDesk",new Vector3(dx,0.78f,-11.6f),
       new Vector3(2.2f,0.12f,1f),new Color(.45f,.32f,.20f),t);
     Box("CoMonitor",new Vector3(dx,1.35f,-11.85f),
       new Vector3(0.95f,0.62f,0.08f),Navy,t);
     Box("CoScreen",new Vector3(dx,1.35f,-11.8f),
       new Vector3(0.82f,0.5f,0.04f),new Color(.55f,.85f,.9f),t);
     Cyl("CoChair",new Vector3(dx,0.5f,-10.95f),0.55f,0.1f,Orange,t); }
   Box("CoMapBoard",new Vector3(-14f,3.1f,-12.4f),
     new Vector3(6f,1.5f,0.12f),Cream,t);
   Sign(t,"خريطة الطلبات",new Vector3(-14f,3.35f,-12.3f),180f,0.45f,5f);
   for(int i=0;i<6;i++)
     Prim("CoMapPin",PrimitiveType.Sphere,
       new Vector3(-16.4f+i*0.95f,2.75f+(i%2)*0.35f,-12.28f),
       Vector3.one*0.16f,i%2==0?Orange:Teal,t);
   // planters + sign bulbs + flags
   foreach(float px in new[]{-21.2f,-6.8f}){
     Cyl("CoPlanter",new Vector3(px,0.35f,-9.6f),0.85f,0.7f,Teal,t);
     Prim("CoPlant",PrimitiveType.Sphere,new Vector3(px,1.05f,-9.6f),
       new Vector3(0.95f,0.75f,0.95f),Green,t); }
   for(int i=0;i<11;i++) Prim("CoSignBulb",PrimitiveType.Sphere,
     new Vector3(-19.5f+i*1.1f,7.28f,-10.45f),Vector3.one*0.2f,Glow,t);
   foreach(float fx in new[]{-20.6f,-7.4f}){
     Cyl("CoFlagPole",new Vector3(fx,4.4f,-10.4f),0.09f,8.8f,Steel,t);
     Box("CoFlag",new Vector3(fx+0.65f,8.35f,-10.4f),
       new Vector3(1.3f,0.8f,0.05f),Orange,t); }
   // fleet bays: painted lines ON THE ASPHALT parking lane (z=-5.4),
   // clear of the sidewalk (which starts around z=-8)
   for(int i=0;i<RiderCount;i++){
     Vector3 b=Bays[i];
     Box("CoBayLine",new Vector3(b.x-2.6f,0.03f,-5.4f),
       new Vector3(0.14f,0.03f,2.6f),White,t);
     Box("CoBayLine",new Vector3(b.x+2.6f,0.03f,-5.4f),
       new Vector3(0.14f,0.03f,2.6f),White,t);
     Box("CoBayBack",new Vector3(b.x,0.03f,-6.65f),
       new Vector3(5.3f,0.03f,0.14f),RiderColors[i],t);
     Sign(t,"أسطول "+(i+1),new Vector3(b.x,0.55f,-6.9f),180f,0.34f,2.4f);
     Cyl("CoCone",new Vector3(b.x+2.45f,0.28f,-4.35f),0.34f,0.56f,Orange,t);
     Cyl("CoConeBand",new Vector3(b.x+2.45f,0.34f,-4.35f),0.37f,0.12f,White,t); }
   StaticCombiner.Combine(t,"CompanyHQMerged",
     tr=>tr.name=="SignText"); }
  TextMesh Sign(Transform parent,string text,Vector3 p,float rotY,
      float h,float w){
   CityGenerator.SignText(parent,text,p,rotY,h,w);
   for(int i=parent.childCount-1;i>=0;i--){
     var c=parent.GetChild(i);
     if(c.name=="SignText") return c.GetComponent<TextMesh>(); }
   return null; }
  public void RefreshWorld(){
   var d=SaveSystem.Data;
   if(signOut)signOut.text=ArabicShaper.ShapeWorld(
     d.coOwned?CompanyName:"مقر شركة توصيل للبيع");
   if(signSub)signSub.text=ArabicShaper.ShapeWorld(d.coOwned
     ?"وصّلها • أسطولك شغال":"اشتريه ووظّف أسطولك");
   for(int i=0;i<RiderCount;i++)
     if(fleet[i]!=null&&fleet[i].go)
       fleet[i].go.SetActive(d.coOwned&&Hired(i)); }

  // ---- fleet riders (ready models, company tint, name plates) ----
  void BuildFleet(){
   fleetRoot=new GameObject("CompanyFleet");
   fleetRoot.transform.SetParent(transform,false);
   for(int i=0;i<RiderCount;i++){
     var f=new Fleet(); fleet[i]=f;
     f.go=new GameObject("CompanyRider_"+i);
     f.go.transform.SetParent(fleetRoot.transform,false);
     f.visual=new GameObject("Visual").transform;
     f.visual.SetParent(f.go.transform,false);
     LoadReady("DeliveryMotorbike",f.visual,
       new Vector3(0f,-0.3f,0f),Quaternion.Euler(-90f,0f,0f),true);
     var rider=LoadReady("HeroRiderSeated",f.visual,
       new Vector3(0f,-0.3f,-0.05f),Quaternion.identity,false);
     if(rider)rider.transform.localScale=Vector3.one*1.07f;
     Tint(f.visual,RiderColors[i]);
     foreach(var tr in f.visual.GetComponentsInChildren<Transform>(true)){
       if(tr.name=="FrontWheel")f.wheelF=tr;
       if(tr.name=="RearWheel")f.wheelR=tr; }
     var ring=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
     ring.name="CompanyRing"; ring.transform.SetParent(f.go.transform,false);
     ring.transform.localPosition=new Vector3(0f,-0.30f,0f);
     ring.transform.localScale=new Vector3(1.5f,0.03f,1.5f);
     DestroyImmediate(ring.GetComponent<Collider>());
     var rm=new Material(Shader.Find("Universal Render Pipeline/Lit")
       ??Shader.Find("Standard"));
     rm.color=new Color(RiderColors[i].r,RiderColors[i].g,
       RiderColors[i].b,0.5f);
     MakeTransparent(rm);
     ring.GetComponent<Renderer>().sharedMaterial=rm;
     ring.GetComponent<Renderer>().shadowCastingMode=
       UnityEngine.Rendering.ShadowCastingMode.Off;
     var plateGo=new GameObject("CompanyPlate");
     plateGo.transform.SetParent(f.go.transform,false);
     plateGo.transform.localPosition=new Vector3(0f,2.05f,0f);
     var tm=plateGo.AddComponent<TextMesh>();
     var font=Resources.Load<Font>("Fonts/OjolArabicUI-Bold")
       ??Resources.Load<Font>("Fonts/NotoSansArabic-Bold");
     if(font)tm.font=font;
     tm.text=ArabicShaper.ShapeWorld(Names[i]+" «"+Nicknames[i]+"»");
     tm.fontSize=64; tm.characterSize=0.042f;
     tm.anchor=TextAnchor.MiddleCenter;
     tm.alignment=TextAlignment.Center; tm.color=RiderColors[i];
     var pr=plateGo.GetComponent<Renderer>();
     if(font)pr.sharedMaterial=font.material;
     pr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
     f.plate=plateGo.transform;
     Park(i); f.go.SetActive(false); } }
  void Park(int i){
   var f=fleet[i]; f.stage=0; f.speed=0f; f.travelled=0f;
   f.go.transform.position=Bays[i]+Vector3.up*0.35f;
   f.go.transform.rotation=Quaternion.Euler(0f,90f,0f); } // facing +X
  static GameObject LoadReady(string name,Transform parent,Vector3 pos,
      Quaternion rot,bool vehicleScale){
   var prefab=Resources.Load<GameObject>("Models/"+name);
   if(!prefab){ Debug.LogWarning("Company model missing: "+name);
     return null; }
   var go=Object.Instantiate(prefab,parent); go.name=name;
   go.transform.localPosition=pos; go.transform.localRotation=rot;
   go.transform.localScale=vehicleScale?Vector3.one*100f:Vector3.one;
   foreach(var c in go.GetComponentsInChildren<Collider>())
     DestroyImmediate(c);
   foreach(var rd in go.GetComponentsInChildren<Renderer>(true)){
     rd.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
     if(rd is SkinnedMeshRenderer smr)smr.updateWhenOffscreen=true; }
   return go; }
  static void MakeTransparent(Material m){
   if(m.HasProperty("_Surface"))m.SetFloat("_Surface",1f);
   m.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
   m.SetInt("_DstBlend",
     (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
   m.SetInt("_ZWrite",0);
   m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
   m.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent; }
  static readonly Dictionary<string,Material> tintCache=
    new Dictionary<string,Material>();
  static void Tint(Transform root,Color tint){
   foreach(var rd in root.GetComponentsInChildren<Renderer>(true)){
     var mats=rd.sharedMaterials;
     for(int k=0;k<mats.Length;k++){
       if(!mats[k])continue;
       string key=mats[k].GetInstanceID()+"|co|"+tint;
       Material m;
       if(tintCache.TryGetValue(key,out m)){ mats[k]=m; continue; }
       m=new Material(mats[k]); tintCache[key]=m;
       Color c=m.HasProperty("_BaseColor")
         ?m.GetColor("_BaseColor"):m.color;
       Color mixed=Color.Lerp(c,tint,0.38f);
       if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",mixed);
       m.color=mixed; mats[k]=m; }
     rd.sharedMaterials=mats; } }

  // ---- routes: Manhattan on lane offsets, out and back ----
  List<Vector3> BuildRoute(Vector3 from,Vector3 dest,out float destAt){
   var pts=new List<Vector3>{from};
   AppendLeg(pts,from,dest);
   destAt=RouteLength(pts);
   AppendLeg(pts,dest,from);
   return pts; }
  void AppendLeg(List<Vector3> pts,Vector3 from,Vector3 to){
   Vector3 a=new Vector3(Mathf.Round(from.x/78f)*78f,0f,
                         Mathf.Round(from.z/78f)*78f);
   Vector3 b=new Vector3(Mathf.Round(to.x/78f)*78f,0f,
                         Mathf.Round(to.z/78f)*78f);
   var corners=new List<Vector3>{from};
   if(Mathf.Abs(a.x-b.x)>1f&&Mathf.Abs(a.z-b.z)>1f)
     corners.Add(new Vector3(b.x,0f,a.z));
   corners.Add(b); corners.Add(to);
   for(int i=1;i<corners.Count;i++){
     Vector3 p0=corners[i-1],p1=corners[i];
     if(Vector3.Distance(p0,p1)<2f)continue;
     Vector3 d=(p1-p0).normalized;
     Vector3 right=new Vector3(d.z,0f,-d.x);
     bool aligned=Mathf.Abs(d.x)<0.05f||Mathf.Abs(d.z)<0.05f;
     Vector3 q0=p0,q1=p1;
     if(aligned&&i>1&&i<corners.Count-1){
       q0=p0+right*3.2f; q1=p1+right*3.2f; }
     else if(aligned&&i==corners.Count-1&&corners.Count>2)
       q0=p0+right*3.2f;
     if(pts.Count==0||Vector3.Distance(pts[pts.Count-1],q0)>1.5f)
       pts.Add(q0);
     pts.Add(q1); }
   for(int i=pts.Count-1;i>0;i--)
     if(Vector3.Distance(pts[i],pts[i-1])<1.2f)pts.RemoveAt(i); }
  static float RouteLength(List<Vector3> pts){
   float s=0f;
   for(int i=1;i<pts.Count;i++)s+=Vector3.Distance(pts[i],pts[i-1]);
   return Mathf.Max(1f,s); }
  Vector3 PointAt(Fleet f,float dist,out Vector3 dir){
   float acc=0f; dir=Vector3.forward;
   for(int i=1;i<f.route.Count;i++){
     float seg=Vector3.Distance(f.route[i],f.route[i-1]);
     if(dist<=acc+seg||i==f.route.Count-1){
       float t=seg>0.01f?Mathf.Clamp01((dist-acc)/seg):0f;
       dir=(f.route[i]-f.route[i-1]).normalized;
       return Vector3.Lerp(f.route[i-1],f.route[i],t); }
     acc+=seg; }
   return f.route[f.route.Count-1]; }
  void FaceAlong(Fleet f){
   Vector3 dir; Vector3 p=PointAt(f,f.travelled,out dir);
   f.go.transform.position=p+Vector3.up*0.35f;
   if(dir.sqrMagnitude>0.01f){
     Quaternion want=Quaternion.LookRotation(dir,Vector3.up);
     f.go.transform.rotation=Quaternion.Slerp(
       f.go.transform.rotation,want,0.4f); }
   if(f.visual){
     f.visual.localRotation=Quaternion.Euler(0f,0f,
       Mathf.Sin(Time.time*2.3f+f.travelled*0.05f)
       *Mathf.Clamp(f.speed*0.5f,0f,5f)*0.3f);
     f.visual.localPosition=new Vector3(0f,
       Mathf.Sin(Time.time*9f+f.travelled*0.6f)*0.012f
       *Mathf.Clamp01(f.speed/6f),0f); }
   float spin=f.speed*Time.deltaTime*160f;
   if(f.wheelF)f.wheelF.Rotate(spin,0f,0f,Space.Self);
   if(f.wheelR)f.wheelR.Rotate(spin,0f,0f,Space.Self);
   if(f.plate&&Camera.main)
     f.plate.rotation=Quaternion.LookRotation(
       f.plate.position-Camera.main.transform.position,Vector3.up); }

  // ---- economy / management ----
  public bool BuyCompany(){
   var d=SaveSystem.Data; if(d.coOwned)return false;
   if(!EconomySystem.Spend(BuyPrice)){
     Toast($"مقر الشركة بـ{BuyPrice} ج.م، كمّل طلبات وارجع 💪");
     Decline(); return false; }
   d.coOwned=true; d.coSettledDay=d.day;
   d.coRep=Mathf.Max(d.coRep,3f);
   EconomySystem.AddXp(80); SaveSystem.Save();
   RefreshWorld(); RefreshPanel();
   Toast($"مبروك! {CompanyName} بقت شركتك 🏢👑 وظّف الكباتن من تاب «شركتي»");
   if(AudioManager.I)AudioManager.I.Cash(); return true; }
  public bool HireRider(int i){
   var d=SaveSystem.Data;
   if(!d.coOwned||Hired(i))return false;
   if(!EconomySystem.Spend(HireCost[i])){
     Toast($"توظيف {Names[i]} محتاج {HireCost[i]} ج.م مقدم 💪");
     Decline(); return false; }
   d.coRiders|=1<<i; SaveSystem.Save();
   RefreshWorld(); RefreshPanel();
   Toast($"{Names[i]} «{Nicknames[i]}» انضم لشركتك 🏍️ مرتبه {Salary[i]} ج.م/يوم");
   if(AudioManager.I)AudioManager.I.Cash(); return true; }
  public bool AssignOrder(int i,bool rush=false){
   var d=SaveSystem.Data;
   if(!d.coOwned||!Hired(i))return false;
   var f=fleet[i];
   if(f==null||f.stage!=0)return false;
   int k=(orderSeq+i*2)%Dests.Length; orderSeq++;
   f.destName=DestNames[k];
   f.route=BuildRoute(Bays[i],Dests[k],out f.destAt);
   f.total=RouteLength(f.route); f.travelled=0f; f.speed=0f;
   float km=f.destAt/1000f;
   f.orderPay=EconomySystem.RoundCash(
     (110f+km*160f)*PayMul[i]*(1f+d.coUpOffice*0.12f)
     *(rush?1.25f:1f));
   f.stage=1; f.go.SetActive(true);
   if(rush)Toast($"{Names[i]} طالع طلب مستعجل لـ{f.destName} 🏍️💨");
   RefreshPanel(); return true; }
  public int AssignAll(bool rush=true){
   int n=0;
   for(int i=0;i<RiderCount;i++) if(AssignOrder(i,rush))n++;
   if(n==0&&Owned)Toast(HiredCount==0
     ?"وظّف كابتن الأول 🏍️":"كل الكباتن بره بيوصّلوا دلوقتي 🏍️");
   return n; }
  void Deliver(int i){
   var d=SaveSystem.Data; var f=fleet[i];
   d.coOrders++; d.coEarned+=f.orderPay; d.coDayRevenue+=f.orderPay;
   d.coRep=Mathf.Clamp(d.coRep+0.02f,1f,5f);
   EconomySystem.Earn(f.orderPay,"company order");
   SaveSystem.Save();
   Vector3 pp=player?player.transform.position:Vector3.zero;
   if(Vector3.Distance(pp,Door)<45f||PanelOpen)
     Toast($"{Names[i]} وصّل طلب {f.destName} ✅ +{f.orderPay} ج.م لشركتك");
   if(AudioManager.I)AudioManager.I.Cash();
   RefreshPanel(); }
  public bool SettleDay(bool announce=true){
   var d=SaveSystem.Data;
   if(!d.coOwned||d.coSettledDay>=d.day)return false;
   int revenue=d.coDayRevenue, costs=DailyCosts;
   int profit=revenue-costs;
   d.coSettledDay=d.day; d.coLastRevenue=revenue;
   d.coLastProfit=profit; d.coProfitTotal+=profit;
   d.coDayRevenue=0;
   if(profit<0){ int pay=Mathf.Min(d.money,-profit);
     if(pay>0)EconomySystem.Spend(pay); }
   SaveSystem.Save(); RefreshPanel();
   if(announce)Toast(profit>=0
     ?$"حساب {CompanyName} 🏢 إيراد {revenue} • مرتبات وإيجار {costs} • صافي +{profit} ج.م"
     :$"حساب {CompanyName} 😅 إيراد {revenue} • مرتبات وإيجار {costs} • خسارة {profit} ج.م — شغّل الأسطول أكتر");
   if(AudioManager.I){
     if(profit>=0)AudioManager.I.Cash(); else AudioManager.I.Decline(); }
   return true; }
  public bool BuyUpgrade(int i){
   var d=SaveSystem.Data; if(!d.coOwned)return false;
   int lvl=UpgradeLevel(i),cost=UpgradeCost(lvl);
   if(cost<0){ Toast($"{UpgradeNames[i]} في أعلى مستوى 👑"); return false; }
   if(!EconomySystem.Spend(cost)){
     Toast($"ترقية {UpgradeNames[i]} بـ{cost} ج.م، كمّل شوية 💪");
     Decline(); return false; }
   if(i==0)d.coUpFleet++; else if(i==1)d.coUpOffice++; else d.coUpAds++;
   SaveSystem.Save(); RefreshPanel();
   Toast($"طوّرت {UpgradeNames[i]} لمستوى {lvl+1} 🏢 -{cost} ج.م");
   if(AudioManager.I)AudioManager.I.Cash(); return true; }

  // ---- live loop ----
  void Update(){
   var d=SaveSystem.Data; float dt=Time.deltaTime;
   if(d.day!=lastDay){
     if(d.coOwned&&d.coSettledDay<lastDay){ int keep=d.day;
       d.day=lastDay; SettleDay(); d.day=keep; SaveSystem.Save(); }
     lastDay=d.day; }
   visT-=dt;
   if(visT<=0f){ visT=0.4f;
     Vector3 pp=player?player.transform.position:Vector3.zero;
     Vector3 cp=Camera.main?Camera.main.transform.position:pp;
     bool near=Vector3.Distance(pp,Door)<75f
       ||Vector3.Distance(cp,Door)<75f;
     if(root&&root.activeSelf!=near)root.SetActive(near); }
   if(panel&&panel.activeSelf){
     panelT-=dt;
     if(panelT<=0f){ panelT=0.6f; RefreshPanel(); }
     Vector2 s=HUD.CanvasSize(panel.transform);
     float sc=Mathf.Min(1f,Mathf.Min((s.x-16f)/780f,(s.y-16f)/680f));
     panel.transform.localScale=Vector3.one*Mathf.Max(0.4f,sc); }
   if(!d.coOwned)return;
   // auto-dispatch: idle hired riders pick up company orders
   autoT-=dt;
   if(AutoDispatch&&autoT<=0f){
     autoT=Mathf.Max(7f,20f-d.coUpAds*4f);
     for(int i=0;i<RiderCount;i++)
       if(Hired(i)&&fleet[i]!=null&&fleet[i].stage==0)
         AssignOrder(i); }
   for(int i=0;i<RiderCount;i++){
     var f=fleet[i];
     if(f==null||!f.go||f.stage==0)continue;
     StepRider(i,dt); } }
  void StepRider(int i,float dt){
   var f=fleet[i]; var d=SaveSystem.Data;
   if(f.stage==2){
     f.waitLeft-=dt; f.speed=0f;
     if(f.waitLeft<=0f){ Deliver(i); f.stage=3; }
     FaceAlong(f); return; }
   float cruise=Skill[i]*(1f+d.coUpFleet*0.14f)
     *(0.94f+0.10f*Mathf.Sin(Time.time*0.35f+i*2.1f));
   Vector3 dirNow; PointAt(f,f.travelled+9f,out dirNow);
   Vector3 dirHere; PointAt(f,f.travelled,out dirHere);
   if(Vector3.Dot(dirNow,dirHere)<0.72f)cruise=Mathf.Min(cruise,5.2f);
   f.speed=Mathf.MoveTowards(f.speed,cruise,
     (f.speed<cruise?3.4f:7f)*dt);
   f.travelled+=f.speed*dt;
   if(f.stage==1&&f.travelled>=f.destAt){
     f.travelled=f.destAt; f.stage=2; f.waitLeft=4f; }
   else if(f.travelled>=f.total){ Park(i); RefreshPanel(); return; }
   FaceAlong(f); }
  public void DebugStep(float dt){
   for(int i=0;i<RiderCount;i++)
     if(fleet[i]!=null&&fleet[i].stage!=0)StepRider(i,dt); }
  public void DebugAutoTick(){ autoT=0f; Update(); }
  public void DebugResetFleet(){
   for(int i=0;i<RiderCount;i++) if(fleet[i]!=null&&fleet[i].go)Park(i); }
  void Toast(string m){ if(UI.Toast.I)UI.Toast.I.Show(m); }
  void Decline(){ if(AudioManager.I)AudioManager.I.Decline(); }

  // ---- management panel ----
  void BuildPanel(){
   Canvas rootCanvas=null;
   foreach(var cv in FindObjectsByType<Canvas>(
       FindObjectsInactive.Include,FindObjectsSortMode.None))
     if(cv.name=="Canvas"){ rootCanvas=cv; break; }
   if(!rootCanvas)return;
   panel=new GameObject("CompanyPanel266");
   panel.transform.SetParent(rootCanvas.transform,false);
   var rt=panel.AddComponent<RectTransform>();
   rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
   rt.sizeDelta=new Vector2(780,680);
   var img=panel.AddComponent<Image>();
   img.sprite=Bootstrap.RoundedSprite; img.type=Image.Type.Sliced;
   img.color=new Color(.04f,.07f,.15f,.97f);
   Bootstrap.PanelOutline(panel); Bootstrap.AccentStrip(panel.transform,7f);
   Bootstrap.PanelCanvas(panel,55);
   if(!panel.GetComponent<ModalIsolation238>())
     panel.AddComponent<ModalIsolation238>();
   Bootstrap.ArtBanner(panel.transform,"phone-orders-banner",
     new Vector2(.5f,1f),new Vector2(0,-58),new Vector2(744,88),.95f,.42f);
   var logo=new GameObject("CompanyLogo266");
   logo.transform.SetParent(panel.transform,false);
   var lrt=logo.AddComponent<RectTransform>();
   lrt.anchorMin=lrt.anchorMax=new Vector2(.5f,1f);
   lrt.anchoredPosition=new Vector2(322f,-58f);
   lrt.sizeDelta=new Vector2(64f,64f);
   var limg=logo.AddComponent<Image>();
   limg.sprite=Bootstrap.Art("wasselha-logo"); limg.raycastTarget=false;
   titleText=Bootstrap.Txt(panel.transform,"شركتي 🏢",34,
     new Vector2(.5f,1f),new Vector2(-30f,-58f),Bootstrap.BrandCream);
   titleText.name="CompanyTitle266";
   titleText.font=Bootstrap.DisplayFont;
   titleText.rectTransform.sizeDelta=new Vector2(600,52);
   statsText=Bootstrap.Txt(panel.transform,"",20,
     new Vector2(.5f,1f),new Vector2(0,-128),Bootstrap.BrandCream);
   statsText.name="CompanyStats266";
   statsText.rectTransform.sizeDelta=new Vector2(744,62);
   statsText.lineSpacing=1.1f;
   for(int i=0;i<RiderCount;i++){ int idx=i; float y=-192f-i*58f;
     riderTexts[i]=Bootstrap.Txt(panel.transform,"",21,
       new Vector2(.5f,1f),new Vector2(105f,y),Bootstrap.BrandCream);
     riderTexts[i].name="CompanyRiderText"+i;
     riderTexts[i].rectTransform.sizeDelta=new Vector2(520,50);
     riderTexts[i].alignment=Loc.English
       ?TextAnchor.MiddleLeft:TextAnchor.MiddleRight;
     var b=MkBtn(panel.transform,"وظّف",
       new Vector2(.5f,1f),new Vector2(-285f,y),
       new Vector2(170,50),Orange,()=>{
         if(!Hired(idx))HireRider(idx);
         else AssignOrder(idx,true); });
     b.name="CompanyRiderBtn"+i;
     riderBtnTexts[i]=b.GetComponentInChildren<Text>(); }
   for(int i=0;i<3;i++){ int idx=i;
     float x=(i-1)*252f;
     var b=MkBtn(panel.transform,UpgradeNames[i],
       new Vector2(.5f,1f),new Vector2(x,-392f),
       new Vector2(240,54),Bootstrap.BrandNavySoft,
       ()=>BuyUpgrade(idx));
     b.name="CompanyUpgradeBtn"+i;
     upTexts[i]=b.GetComponentInChildren<Text>(); }
   forecastText=Bootstrap.Txt(panel.transform,"",19,
     new Vector2(.5f,0f),new Vector2(0,150),new Color(.75f,.95f,.8f));
   forecastText.name="CompanyForecast266";
   forecastText.rectTransform.sizeDelta=new Vector2(744,40);
   buyBtnGo=MkBtn(panel.transform,$"اشتري المقر بـ{BuyPrice} ج.م 🏢",
     new Vector2(.5f,0f),new Vector2(0,88),new Vector2(460,58),Orange,
     ()=>BuyCompany()).gameObject;
   assignBtnGo=MkBtn(panel.transform,"شغّل الأسطول كله 🏍️💨",
     new Vector2(.5f,0f),new Vector2(195f,88),new Vector2(350,58),Orange,
     ()=>AssignAll(true)).gameObject;
   settleBtnGo=MkBtn(panel.transform,"اقفل حساب اليوم 💰",
     new Vector2(.5f,0f),new Vector2(-195f,88),new Vector2(350,58),Green,
     ()=>{ if(!SettleDay())
       Toast("حساب النهاردة اتقفل خلاص 🏢"); }).gameObject;
   var close=MkBtn(panel.transform,"اقفل ✕",
     new Vector2(.5f,0f),new Vector2(0,32),new Vector2(220,48),
     new Color(.62f,.16f,.16f,1f),Close);
   close.name="CompanyClose266";
   panel.SetActive(false); }
  Button MkBtn(Transform parent,string label,Vector2 anchor,Vector2 pos,
      Vector2 size,Color col,System.Action act){
   var b=Bootstrap.Btn(parent,label,anchor,pos,size,col);
   var lbl=b.GetComponentInChildren<Text>();
   if(lbl){ Bootstrap.SetLabelSize(lbl,20);
     lbl.rectTransform.sizeDelta=new Vector2(size.x-12f,size.y); }
   b.onClick.AddListener(()=>act()); return b; }
  static void SetBtnLabel(GameObject go,string label){
   if(!go)return; var lbl=go.GetComponentInChildren<Text>();
   if(lbl)lbl.text=ArabicShaper.Shape(label); }
  public void Open(){ if(!panel)BuildPanel(); if(!panel)return;
   Bootstrap.PanelCanvas(panel,55);
   panel.SetActive(true); panel.transform.SetAsLastSibling();
   Vector2 s=HUD.CanvasSize(panel.transform);
   float sc=Mathf.Min(1f,Mathf.Min((s.x-16f)/780f,(s.y-16f)/680f));
   panel.transform.localScale=Vector3.one*Mathf.Max(0.4f,sc);
   panelT=0f; RefreshPanel(); }
  public void Close(){ if(panel)panel.SetActive(false); }
  public void RefreshPanel(){
   if(!panel)return; var d=SaveSystem.Data;
   if(titleText)titleText.text=ArabicShaper.Shape(
     d.coOwned?CompanyName+" 🏢":"مقر شركة توصيل للبيع 🏢");
   if(statsText)statsText.text=ArabicShaper.Shape(d.coOwned
     ?$"معاك {d.money} ج.م • سمعة الشركة ★{d.coRep:0.0} • طلبات الأسطول {d.coOrders}\n"
      +$"إيراد النهاردة {d.coDayRevenue} • آخر صافي {d.coLastProfit} ج.م • إجمالي أرباح الشركة {d.coProfitTotal} ج.م"
     :$"معاك {d.money} ج.م • المقر بـ{BuyPrice} ج.م\n"
      +"اشتريه ووظّف 3 كباتن، الأسطول هيطلع يوصّل ويرجع قدام عينك وكل يوم حسابه بيوصلك");
   for(int i=0;i<RiderCount;i++){
     if(riderTexts[i])riderTexts[i].text=ArabicShaper.Shape(
       $"{Names[i]} «{Nicknames[i]}» • مرتب {Salary[i]} ج/يوم\n{RiderStatus(i)}");
     if(riderBtnTexts[i])riderBtnTexts[i].text=ArabicShaper.Shape(
       !Hired(i)?$"وظّف بـ{HireCost[i]}"
       :fleet[i]!=null&&fleet[i].stage==0?"طلب مستعجل ⚡":"بره بيوصّل 🏍️"); }
   for(int i=0;i<3;i++) if(upTexts[i]){
     int lvl=UpgradeLevel(i),cost=UpgradeCost(lvl);
     upTexts[i].text=ArabicShaper.Shape(cost<0
       ?$"{UpgradeNames[i]} ★{lvl} أعلى مستوى"
       :$"{UpgradeNames[i]} ★{lvl} • {cost} ج.م"); }
   if(forecastText)forecastText.text=ArabicShaper.Shape(
     $"توقع اليوم: إيراد حوالي {ForecastRevenue} • مرتبات وإيجار {DailyCosts} • صافي حوالي {ForecastRevenue-DailyCosts} ج.م");
   SetBtnLabel(buyBtnGo,$"اشتري المقر بـ{BuyPrice} ج.م 🏢");
   SetBtnLabel(assignBtnGo,"شغّل الأسطول كله 🏍️💨");
   SetBtnLabel(settleBtnGo,"اقفل حساب اليوم 💰");
   foreach(var b in panel.GetComponentsInChildren<Button>(true))
     if(b.name=="CompanyClose266")
       SetBtnLabel(b.gameObject,"اقفل ✕");
   for(int i=0;i<RiderCount;i++) if(riderTexts[i])
     riderTexts[i].alignment=Loc.English
       ?TextAnchor.MiddleLeft:TextAnchor.MiddleRight;
   if(buyBtnGo)buyBtnGo.SetActive(!d.coOwned);
   if(assignBtnGo)assignBtnGo.SetActive(d.coOwned);
   if(settleBtnGo)settleBtnGo.SetActive(d.coOwned); }
  // phone company tab body (PhoneUI opens the panel; this is the text)
  public string PhoneCompanyText(){
   var d=SaveSystem.Data;
   if(!d.coOwned)
     return $"🏢 مقر شركة توصيل للبيع بـ{BuyPrice} ج.م\n"
       +"اشتريه ووظّف 3 كباتن بأسطولهم";
   var lines=new List<string>{
     $"🏢 {CompanyName}",
     $"كباتن {HiredCount} من 3 • طلبات {d.coOrders} • إيراد النهاردة {d.coDayRevenue} ج.م"};
   for(int i=0;i<RiderCount;i++)
     lines.Add($"{Names[i]}: {RiderStatus(i)}");
   lines.Add($"صافي متوقع حوالي {ForecastRevenue-DailyCosts} ج.م/يوم");
   return string.Join("\n",lines); }
 }
}
