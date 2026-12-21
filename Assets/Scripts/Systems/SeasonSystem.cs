using System.Collections.Generic; using UnityEngine;
using OjolEgypt.Core; using OjolEgypt.Jobs; using OjolEgypt.UI;
namespace OjolEgypt.Systems {
 // Phase 229 HUGE LEAP 35: seasons + Egyptian calendar. The save's day
 // counter now maps to a real date (day 1 = 1 September, school-season
 // start, 365-day year) so the world has a year: summer heat, winter
 // cold, spring/Sham el-nessim, back-to-school, Ramadan and both Eids
 // (Ramadan/Eid dates are the fixed game-calendar windows, announced as
 // such in the calendar UI -- the real Hijri dates move every year).
 // Each period: street decor at the spawn avenue, seasonal job demand
 // weights + pay premium with an Arabic tag (JobSystem), sun/ambient
 // tint + sun elevation (DayCycle), weather odds (WeatherSystem: dust
 // in summer, rain in winter), HUD clock shows the date, and a calendar
 // tab in ProgressPanel lists the year + upcoming occasions.
 // Ramadan decor/pay stay owned by EventsSystem; the calendar forces
 // its Ramadan event during the Ramadan window so they agree.
 public enum SeasonKind { Winter, Spring, Summer, Autumn }
 public enum PeriodKind { None, Ramadan, EidFitr, EidAdha, ShamElNessim,
                          BackToSchool, SummerHeat, WinterCold }
 public class SeasonSystem : MonoBehaviour {
  public static SeasonSystem I;
  static readonly int[] MonthLen={31,28,31,30,31,30,31,31,30,31,30,31};
  public static readonly string[] MonthNames={"يناير","فبراير","مارس","أبريل",
   "مايو","يونيو","يوليو","أغسطس","سبتمبر","أكتوبر","نوفمبر","ديسمبر"};
  static readonly float[] MonthTemp={14,16,20,25,30,34,36,36,32,27,21,16}; // Cairo-ish
  const int EpochDoy=243; // 1 Sep = day-of-year 244 (0-based 243)
  public int Month{get;private set;} public int Dom{get;private set;}
  public int Year{get;private set;} public int Doy{get;private set;}
  public SeasonKind Season{get;private set;} public PeriodKind Period{get;private set;}
  public int DecorPieces{get;private set;}
  int lastDay=-1; int forcedDoy=-1;
  readonly List<GameObject> decor=new List<GameObject>();
  static readonly Dictionary<Color,Material> Mats=new Dictionary<Color,Material>();
  static Material Mat(Color c,bool glow=false){ var key=glow?new Color(c.r,c.g,c.b,0.5f):c;
   if(!Mats.TryGetValue(key,out var m)){ m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    m.color=c; if(m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness",0.18f);
    if(glow){ m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",c*1.6f); } Mats[key]=m; } return m; }

  // ---- calendar math (pure, testable) --------------------------------
  public static int DoyOf(int month,int dom){ int s=0;
   for(int i=0;i<month-1;i++) s+=MonthLen[i]; return s+dom-1; }
  public static void DateForDay(int day,out int month,out int dom,out int year,out int doy){
   int idx=Mathf.Max(0,day-1); year=idx/365+1; doy=(EpochDoy+idx)%365;
   month=1; int rest=doy;
   while(rest>=MonthLen[month-1]){ rest-=MonthLen[month-1]; month++; }
   dom=rest+1; }
  public static int DayNumberFor(int month,int dom){ // first occurrence >= day 1
   int diff=(DoyOf(month,dom)-EpochDoy+365)%365; return diff+1; }
  public static SeasonKind SeasonFor(int month)=>
   month==12||month<=2?SeasonKind.Winter:month<=5?SeasonKind.Spring
   :month<=8?SeasonKind.Summer:SeasonKind.Autumn;
  static bool In(int doy,int m1,int d1,int m2,int d2){
   int a=DoyOf(m1,d1),b=DoyOf(m2,d2);
   return a<=b?doy>=a&&doy<=b:doy>=a||doy<=b; }
  public static PeriodKind PeriodFor(int month,int dom){ int doy=DoyOf(month,dom);
   if(In(doy,3,20,3,22)) return PeriodKind.EidFitr;
   if(In(doy,5,27,5,30)) return PeriodKind.EidAdha;
   if(In(doy,2,18,3,19)) return PeriodKind.Ramadan;
   if(In(doy,4,17,4,20)) return PeriodKind.ShamElNessim;
   if(In(doy,9,15,10,10)) return PeriodKind.BackToSchool;
   if(In(doy,7,1,8,31)) return PeriodKind.SummerHeat;
   if(In(doy,12,15,2,15)) return PeriodKind.WinterCold;
   return PeriodKind.None; }
  public string SeasonName=>Season switch{ SeasonKind.Winter=>"الشتا ❄️",
   SeasonKind.Spring=>"الربيع 🌸", SeasonKind.Summer=>"الصيف ☀️", _=>"الخريف 🍂" };
  public string PeriodName=>Period switch{
   PeriodKind.Ramadan=>"رمضان 🌙", PeriodKind.EidFitr=>"عيد الفطر 🎉",
   PeriodKind.EidAdha=>"عيد الأضحى 🐑", PeriodKind.ShamElNessim=>"شم النسيم 🌷",
   PeriodKind.BackToSchool=>"رجوع المدارس 🎒", PeriodKind.SummerHeat=>"موجة حر 🔥",
   PeriodKind.WinterCold=>"برد الشتا 🧣", _=>SeasonName };
  public string DateText=>$"{Dom} {MonthNames[Month-1]} — {PeriodName}";
  public string ShortDateText=>$"{Dom}/{Month}"; // p231 HUD status card fits
  public float TemperatureC{ get{ float h=SaveSystem.Data!=null?SaveSystem.Data.dayTime:12f;
   return MonthTemp[Month-1]+5f*Mathf.Sin((h-9f)/24f*Mathf.PI*2f); } }
  // occasions for the calendar UI: name, month, day
  public static readonly (string,int,int)[] Occasions={
   ("رجوع المدارس 🎒",9,15),("برد الشتا 🧣",12,15),("رمضان 🌙",2,18),
   ("عيد الفطر 🎉",3,20),("شم النسيم 🌷",4,17),("عيد الأضحى 🐑",5,27),
   ("موجة حر الصيف 🔥",7,1) };
  public int DaysUntil(int month,int dom)=>(DoyOf(month,dom)-Doy+365)%365;

  // ---- gameplay effects ----------------------------------------------
  // Ramadan premium is EventsSystem's; never double-pay it here.
  public float PayMultiplier=>Period switch{
   PeriodKind.EidFitr=>1.30f, PeriodKind.EidAdha=>1.30f,
   PeriodKind.ShamElNessim=>1.25f, PeriodKind.BackToSchool=>1.30f,
   PeriodKind.SummerHeat=>1.20f, PeriodKind.WinterCold=>1.20f, _=>1f };
  public bool AppliesTo(JobType t)=>Period switch{
   PeriodKind.EidFitr or PeriodKind.EidAdha =>
     t==JobType.Catering||t==JobType.Food||t==JobType.Flower||t==JobType.Passenger,
   PeriodKind.ShamElNessim =>
     t==JobType.Flower||t==JobType.Catering||t==JobType.Passenger||t==JobType.Grocery,
   PeriodKind.BackToSchool =>
     t==JobType.SchoolRun||t==JobType.Document||t==JobType.Grocery||t==JobType.Passenger,
   PeriodKind.SummerHeat =>
     t==JobType.Water||t==JobType.Grocery||t==JobType.Food,
   PeriodKind.WinterCold =>
     t==JobType.GasCylinder||t==JobType.Food||t==JobType.Pharmacy,
   _=>false };
  public string JobTag=>Period switch{
   PeriodKind.EidFitr=>"🎉 عيد الفطر +٣٠٪ — ", PeriodKind.EidAdha=>"🐑 عيد الأضحى +٣٠٪ — ",
   PeriodKind.ShamElNessim=>"🌷 شم النسيم +٢٥٪ — ",
   PeriodKind.BackToSchool=>"🎒 رجوع المدارس +٣٠٪ — ",
   PeriodKind.SummerHeat=>"🔥 موجة حر +٢٠٪ — ",
   PeriodKind.WinterCold=>"🧣 برد الشتا +٢٠٪ — ", _=>"" };
  public float WeightMul(JobType t){
   if(Period==PeriodKind.BackToSchool&&t==JobType.SchoolRun) return 3.5f;
   if(Period==PeriodKind.SummerHeat&&t==JobType.Water) return 3f;
   if(Period==PeriodKind.SummerHeat&&t==JobType.SchoolRun) return 0.15f; // إجازة
   if(Period==PeriodKind.WinterCold&&t==JobType.GasCylinder) return 3f;
   if((Period==PeriodKind.EidFitr||Period==PeriodKind.EidAdha)&&t==JobType.Catering) return 3f;
   if(Period==PeriodKind.ShamElNessim&&t==JobType.Flower) return 3.5f;
   return 1f; }
  // DayCycle hooks: winter sun rides lower/cooler, summer higher/whiter
  public float SunElevOffset=>Season switch{ SeasonKind.Winter=>-13f,
   SeasonKind.Summer=>9f, SeasonKind.Spring=>2f, _=>-4f };
  public Color SunTint=>Season switch{
   SeasonKind.Winter=>new Color(.88f,.92f,1.05f),
   SeasonKind.Summer=>new Color(1.06f,1.0f,.88f),
   SeasonKind.Spring=>new Color(1.0f,1.03f,.94f), _=>new Color(1.05f,.95f,.85f) };
  public float AmbientMul=>Season==SeasonKind.Winter?0.92f
   :Season==SeasonKind.Summer?1.06f:1f;
  // WeatherSystem odds: dust storms in summer, rain mostly in winter
  public float RainOdds=>Season==SeasonKind.Winter?0.22f
   :Season==SeasonKind.Summer?0.01f:0.10f;
  public float DustOdds=>Season==SeasonKind.Summer?0.24f
   :Season==SeasonKind.Spring?0.20f:0.10f; // خماسين الربيع

  void Awake(){ I=this; }
  void OnDestroy(){ if(I==this) I=null; }
  void Start(){ SaveSystem.EnsureLoaded(); Refresh(SaveSystem.Data.day,true); }
  void Update(){ var d=SaveSystem.Data; if(d==null||forcedDoy>=0) return;
   if(d.day!=lastDay) Refresh(d.day,false); }
  public void Refresh(int day,bool silent){
   lastDay=day; DateForDay(day,out int m,out int dm,out int y,out int doy);
   ApplyDate(m,dm,y,doy,silent); }
  // test/debug: jump the calendar without touching the save day
  public void ForceDate(int month,int dom){ forcedDoy=DoyOf(month,dom);
   ApplyDate(month,dom,Year,forcedDoy,true); }
  public void ClearForce(){ forcedDoy=-1;
   if(SaveSystem.Data!=null) Refresh(SaveSystem.Data.day,true); }
  void ApplyDate(int m,int dm,int y,int doy,bool silent){
   var prev=Period; Month=m; Dom=dm; Year=y; Doy=doy;
   Season=SeasonFor(m); Period=PeriodFor(m,dm);
   BuildDecor();
   if(!silent&&Period!=prev&&Period!=PeriodKind.None&&Toast.I)
     Toast.I.Show($"📅 {DateText} — موسم جديد يا كابتن!");
   // calendar owns Ramadan: force the events system to agree
   if(Period==PeriodKind.Ramadan&&EventsSystem.I&&
      EventsSystem.I.Kind!=EventKind.Ramadan)
     EventsSystem.I.ForceKind(EventKind.Ramadan); }

  // ---- street decor (spawn avenue, merged, no colliders) ------------
  GameObject Prim(Transform p,PrimitiveType t,Vector3 pos,Vector3 s,Color c,bool glow=false){
   var g=GameObject.CreatePrimitive(t); g.transform.SetParent(p,false);
   g.transform.localPosition=pos; g.transform.localScale=s;
   Destroy(g.GetComponent<Collider>());
   g.GetComponent<Renderer>().sharedMaterial=Mat(c,glow); DecorPieces++; return g; }
  GameObject Box(Transform p,Vector3 pos,Vector3 s,Color c,bool glow=false)=>
   Prim(p,PrimitiveType.Cube,pos,s,c,glow);
  GameObject Cyl(Transform p,Vector3 pos,float dia,float h,Color c,bool glow=false)=>
   Prim(p,PrimitiveType.Cylinder,pos,new Vector3(dia,h,dia),c,glow);
  GameObject Sph(Transform p,Vector3 pos,float dia,Color c,bool glow=false)=>
   Prim(p,PrimitiveType.Sphere,pos,Vector3.one*dia,c,glow);
  void Beam(Transform p,Vector3 a,Vector3 b,float thick,Color c){
   var g=Box(p,(a+b)*0.5f,new Vector3(thick,thick,(b-a).magnitude),c);
   if((b-a).magnitude>0.01f) g.transform.localRotation=Quaternion.LookRotation((b-a).normalized); }
  static Font signFont; static bool signTried;
  void Sign(Transform p,string text,Vector3 pos,float height,float rotY=0f){
   if(!signTried){ signTried=true;
    signFont=Resources.Load<Font>("Fonts/OjolArabicUI-Bold")
      ??Resources.Load<Font>("Fonts/NotoSansArabic-Bold"); }
   if(!signFont) return;
   var go=new GameObject("SeasonSign"); go.transform.SetParent(p,false);
   go.transform.localPosition=pos; go.transform.localRotation=Quaternion.Euler(0f,rotY,0f);
   go.transform.localScale=Vector3.one; // p231 never negative: mirrored Arabic (city convention)
   var tm=go.AddComponent<TextMesh>(); tm.font=signFont;
   tm.text=ArabicShaper.ShapeWorld(text); tm.richText=false;
   tm.fontSize=64; tm.characterSize=height*8.2f/64f;
   tm.anchor=TextAnchor.MiddleCenter; tm.alignment=TextAlignment.Center;
   tm.color=new Color(1f,.97f,.88f);
   // p219 lesson: legacy font material is Cull Off + ZTest Always, so the
   // mirrored back face draws over the correct face. Depth-tested,
   // back-culled unlit atlas copy, same as city/event signs.
   var r=go.GetComponent<Renderer>(); r.sharedMaterial=SignMat??signFont.material;
   r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; DecorPieces++; }
  static Material signMat;
  static Material SignMat{ get{ if(!signMat&&signFont){
    var charset=new System.Text.StringBuilder();
    for(int ch=0x20;ch<=0x7E;ch++) charset.Append((char)ch);
    for(int ch=0xFB50;ch<=0xFBFF;ch++) charset.Append((char)ch);
    for(int ch=0xFE70;ch<=0xFEFF;ch++) charset.Append((char)ch);
    signFont.RequestCharactersInTexture(charset.ToString(),64);
    var sh=Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Unlit/Transparent");
    signMat=new Material(sh);
    var src=signFont.material.mainTexture; Texture atlas=src;
    if(src){ var rt=RenderTexture.GetTemporary(src.width,src.height,0,RenderTextureFormat.ARGB32);
     Graphics.Blit(src,rt); var prev=RenderTexture.active; RenderTexture.active=rt;
     var copy=new Texture2D(src.width,src.height,TextureFormat.RGBA32,true);
     copy.ReadPixels(new Rect(0,0,src.width,src.height),0,0);
     RenderTexture.active=prev; RenderTexture.ReleaseTemporary(rt);
     var px=copy.GetPixels32();
     for(int i=0;i<px.Length;i++){ px[i].r=255; px[i].g=255; px[i].b=255; }
     copy.SetPixels32(px); copy.Apply(true,false); atlas=copy; }
    if(signMat.HasProperty("_BaseMap")) signMat.SetTexture("_BaseMap",atlas);
    if(signMat.HasProperty("_MainTex")) signMat.SetTexture("_MainTex",atlas);
    if(signMat.HasProperty("_BaseColor")) signMat.SetColor("_BaseColor",new Color(1f,.97f,.88f,1f));
    if(signMat.HasProperty("_Color")) signMat.SetColor("_Color",new Color(1f,.97f,.88f,1f));
    if(signMat.HasProperty("_Surface")) signMat.SetFloat("_Surface",1f);
    if(signMat.HasProperty("_SrcBlend")) signMat.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
    if(signMat.HasProperty("_DstBlend")) signMat.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
    if(signMat.HasProperty("_ZWrite")) signMat.SetFloat("_ZWrite",0f);
    if(signMat.HasProperty("_ZTest")) signMat.SetFloat("_ZTest",(float)UnityEngine.Rendering.CompareFunction.LessEqual);
    if(signMat.HasProperty("_Cull")) signMat.SetFloat("_Cull",(float)UnityEngine.Rendering.CullMode.Back);
    signMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
    signMat.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent; }
   return signMat; } }
  void Banner(Transform p,string text,Color board,Color trim){
   var c=new Vector3(0f,6.1f,36f); // over the stall, clear of gateway board z=44
   Box(p,c,new Vector3(11f,1.75f,0.18f),board);
   Box(p,c+Vector3.up*0.95f,new Vector3(11.2f,0.16f,0.22f),trim,true);
   Box(p,c-Vector3.up*0.95f,new Vector3(11.2f,0.16f,0.22f),trim,true);
   Sign(p,text,c+new Vector3(0f,0f,-0.18f),0.62f,0f);
   Sign(p,text,c+new Vector3(0f,0f,0.18f),0.62f,180f); } // p232 empirical: south reader needs rot180 or Arabic mirrors (phase231 shot)
  void Garland(Transform p,float z,Color[] cols,float sag=0.8f){
   Vector3 a=new Vector3(-13f,6.9f,z),b=new Vector3(13f,6.9f,z),prev=a;
   for(int i=1;i<=8;i++){ float t=i/8f;
    Vector3 pt=Vector3.Lerp(a,b,t); pt.y-=Mathf.Sin(t*Mathf.PI)*sag;
    Beam(p,prev,pt,0.04f,new Color(.15f,.15f,.17f)); prev=pt; }
   for(int i=0;i<13;i++){ float t=(i+0.5f)/13f;
    Vector3 pt=Vector3.Lerp(a,b,t); pt.y-=Mathf.Sin(t*Mathf.PI)*sag;
    Sph(p,pt-Vector3.up*0.22f,0.34f,cols[i%cols.Length],true); } }
  void Stall(Transform p,float x,float z,Color body,Color roof,string sign){
   Box(p,new Vector3(x,0.55f,z),new Vector3(1.7f,1.1f,4.4f),body);
   Box(p,new Vector3(x,2.5f,z),new Vector3(2.2f,0.10f,5.0f),roof);
   for(int i=0;i<4;i++) Cyl(p,new Vector3(x+(i%2==0?-0.95f:0.95f),1.25f,z+(i<2?-2.3f:2.3f)),
     0.09f,2.5f,new Color(.35f,.28f,.22f));
   if(sign!=null) Sign(p,sign,new Vector3(x+(x<0?0.95f:-0.95f),1.95f,z),0.55f,x<0?-90f:90f); }
  void BuildDecor(){
   foreach(var g in decor) if(g) Destroy(g);
   decor.Clear(); DecorPieces=0;
   if(Period==PeriodKind.Ramadan) return; // EventsSystem owns Ramadan decor
   var root=new GameObject("SeasonDecor"); decor.Add(root); var T=root.transform;
   switch(Period){
    case PeriodKind.SummerHeat: {
     Banner(T,"عصير قصب ساقع",new Color(.05f,.45f,.55f),new Color(1f,.75f,.2f));
     Stall(T,-10.6f,38f,new Color(.10f,.55f,.45f),new Color(1f,.62f,.12f),"عصير قصب");
     for(int i=0;i<6;i++) Cyl(T,new Vector3(-10.6f,1.35f,36.4f+i*0.62f),0.30f,0.5f,
       new Color(.95f,.80f,.35f),true); // juice glasses
     for(int i=0;i<5;i++) Cyl(T,new Vector3(-9.2f,0.5f,35.5f+i*0.55f),0.34f,1.0f,
       new Color(.30f,.65f,.95f)); // water bottles crate row
     for(int u=0;u<3;u++){ float z=30f+u*9f; // beach umbrellas on sidewalk
      Cyl(T,new Vector3(10.4f,1.5f,z),0.09f,3f,new Color(.4f,.32f,.24f));
      var um=Cyl(T,new Vector3(10.4f,3.05f,z),3.4f,0.16f,
        u%2==0?new Color(.92f,.35f,.30f):new Color(.15f,.60f,.75f));
      um.transform.localScale=new Vector3(3.4f,0.16f,3.4f); }
     Garland(T,50f,new[]{new Color(1f,.75f,.2f),new Color(1f,.5f,.15f),Color.white});
     break; }
    case PeriodKind.WinterCold: {
     Banner(T,"بطاطا سخنة",new Color(.45f,.22f,.10f),new Color(1f,.65f,.25f));
     Stall(T,-10.6f,38f,new Color(.55f,.30f,.16f),new Color(.35f,.20f,.12f),"بطاطا");
     Cyl(T,new Vector3(-10.6f,1.35f,38f),1.15f,0.55f,new Color(.30f,.30f,.34f)); // oven
     for(int i=0;i<7;i++) Sph(T,new Vector3(-10.6f+(i%3-1)*0.32f,1.72f,37.2f+(i/3)*0.7f),
       0.34f,new Color(.85f,.55f,.25f)); // sweet potatoes
     for(int i=0;i<4;i++) Sph(T,new Vector3(-10.6f+(i%2-0.5f)*0.5f,2.15f+i*0.42f,38f),
       0.42f+i*0.14f,new Color(.92f,.94f,.97f)); // steam puffs
     Garland(T,50f,new[]{new Color(1f,.72f,.30f),new Color(1f,.85f,.5f)});
     Garland(T,32f,new[]{new Color(1f,.72f,.30f),new Color(1f,.85f,.5f)});
     break; }
    case PeriodKind.ShamElNessim: {
     Banner(T,"شم النسيم",new Color(.16f,.55f,.30f),new Color(1f,.80f,.30f));
     Color[] fl={new Color(1f,.50f,.70f),new Color(1f,.85f,.30f),
                 new Color(.65f,.50f,.95f),Color.white,new Color(1f,.45f,.40f)};
     Garland(T,34f,fl); Garland(T,44f,fl); Garland(T,54f,fl);
     Stall(T,-10.6f,38f,new Color(.20f,.60f,.35f),new Color(1f,.75f,.30f),"بيض ملون");
     Color[] egg={new Color(.95f,.40f,.45f),new Color(.40f,.70f,.95f),
                  new Color(.55f,.90f,.45f),new Color(.98f,.85f,.30f)};
     for(int i=0;i<12;i++) Sph(T,new Vector3(-10.6f+(i%4-1.5f)*0.34f,1.28f,
       36.8f+(i/4)*0.9f),0.30f,egg[i%4]);
     for(int i=0;i<3;i++) Box(T,new Vector3(10.3f,0.06f,32f+i*8f),
       new Vector3(2.6f,0.08f,3.4f),i%2==0?new Color(.85f,.30f,.35f)
       :new Color(.20f,.55f,.70f)); // picnic mats
     break; }
    case PeriodKind.BackToSchool: {
     Banner(T,"رجوع المدارس",new Color(.10f,.30f,.62f),new Color(1f,.75f,.2f));
     Stall(T,-10.6f,38f,new Color(.15f,.40f,.75f),new Color(1f,.62f,.12f),"شنط مدرسة");
     Color[] bag={new Color(.90f,.30f,.35f),new Color(.20f,.65f,.85f),
                  new Color(.35f,.80f,.40f),new Color(.95f,.70f,.20f),
                  new Color(.70f,.40f,.90f),new Color(.95f,.50f,.20f)};
     for(int i=0;i<6;i++){ float z=36.2f+i*0.72f;
      Box(T,new Vector3(-9.55f,1.45f,z),new Vector3(0.42f,0.72f,0.58f),bag[i]);
      Box(T,new Vector3(-9.32f,1.32f,z),new Vector3(0.10f,0.42f,0.40f),Color.white); }
     Garland(T,50f,bag);
     break; }
    case PeriodKind.EidFitr: case PeriodKind.EidAdha: {
     Banner(T,"عيد سعيد",new Color(.55f,.18f,.62f),new Color(1f,.82f,.30f));
     Stall(T,-10.6f,38f,new Color(.70f,.35f,.15f),new Color(.55f,.18f,.62f),"كحك العيد");
     for(int i=0;i<9;i++) Cyl(T,new Vector3(-10.6f+(i%3-1)*0.42f,1.22f,
       36.9f+(i/3)*0.85f),0.36f,0.16f,new Color(.92f,.78f,.52f)); // kahk
     Color[] bal={new Color(.95f,.35f,.45f),new Color(.35f,.70f,.95f),
                  new Color(.50f,.90f,.45f),new Color(.98f,.82f,.28f),
                  new Color(.78f,.45f,.95f)};
     for(int c=0;c<3;c++){ float bx=10.2f,bz=32f+c*9f;
      Cyl(T,new Vector3(bx,0.9f,bz),0.07f,1.8f,new Color(.4f,.32f,.24f));
      for(int i=0;i<5;i++) Sph(T,new Vector3(bx+(i%3-1)*0.42f,2.25f+(i/3)*0.55f,
        bz+(i%2-0.5f)*0.4f),0.52f,bal[(c+i)%5],true); }
     Garland(T,50f,bal);
     break; }
    default: { // plain season: light garland in season colours
     Color[] cols=Season switch{
      SeasonKind.Spring=>new[]{new Color(.55f,.90f,.45f),new Color(1f,.75f,.85f),Color.white},
      SeasonKind.Summer=>new[]{new Color(1f,.80f,.30f),new Color(1f,.55f,.20f)},
      SeasonKind.Autumn=>new[]{new Color(.90f,.55f,.25f),new Color(.75f,.40f,.20f)},
      _=>new[]{new Color(.75f,.85f,.95f),Color.white} };
     Garland(T,44f,cols); break; }
   }
   StaticCombiner.Combine(root.transform,"P229Season");
  }
 }
}
