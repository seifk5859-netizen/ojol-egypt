using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player;
using OjolEgypt.City; using OjolEgypt.UI;
namespace OjolEgypt.Systems {
 // p281 HUGE LEAP 87: EGYPT PASSPORT «جواز مصر» grand tour.
 // A stamp book for the whole game world: 32 stamps (every one of
 // the 16 districts + its hero landmark). Ride near a place and the
 // stamp slams into the book with a flash + photo-stamp card; pairs
 // and milestones pay out; a guided grand-tour route always points
 // at the nearest missing stamp with a world beacon + HUD pill.
 // Phone tab «جوازي» opens the book. No new district geometry, so
 // the renderer budget is untouched apart from the tour beacon.
 [DefaultExecutionOrder(957)]
 public class EgyptPassport : MonoBehaviour {
  public static EgyptPassport I;
  public PlayerController player;
  public const int StampCount=32;
  public const int StampPay=40, PairPay=150, PhotoPay=60;
  static readonly int[] MileAt={8,16,24,32};
  static readonly int[] MilePay={250,500,1000,2500};
  public struct Stamp{ public string name,icon; public Vector3 pos;
   public int district; public bool landmark;
   public Stamp(string n,string i,float x,float z,int d,bool lm){
    name=n;icon=i;pos=new Vector3(x,0f,z);district=d;landmark=lm; } }
  // district stamp at the CityMap arrival point, landmark stamp at
  // the hero sight (same coordinates CityMap publishes).
  public static readonly Stamp[] Stamps={
   new Stamp("حارة النور","⌂",-74f,-74f,0,false),
   new Stamp("مسجد النور","☪",-117f,-39f,0,true),
   new Stamp("سوق البركة","▣",39f,-117f,1,false),
   new Stamp("محل الكشري","ك",14f,12f,1,true),
   new Stamp("كورنيش النيل","≈",-74f,230f,2,false),
   new Stamp("مرسى الفلوكة","⛵",60f,330f,2,true),
   new Stamp("الحي الجديد","▦",152f,152f,3,false),
   new Stamp("محطة المترو","M",86.5f,-39f,3,true),
   new Stamp("ميناء الشحن","⚓",332f,-78f,4,false),
   new Stamp("رصيف السفينة","س",458f,-117f,4,true),
   new Stamp("هضبة الأهرامات","▲",-408f,-156f,5,false),
   new Stamp("أبو الهول","♞",-470f,-196f,5,true),
   new Stamp("المتحف المصري","♜",195f,-392f,6,false),
   new Stamp("القناع الدهبي","ت",228f,-430f,6,true),
   new Stamp("مطار المدينة الدولي","✈",234f,434f,7,false),
   new Stamp("برج المراقبة","ب",326f,512f,7,true),
   new Stamp("إسكندرية","إ",-468f,442f,8,false),
   new Stamp("قلعة قايتباي","ق",-384f,488f,8,true),
   new Stamp("الأقصر","أ",-468f,-442f,9,false),
   new Stamp("معبد الكرنك","🏛️",-548f,-424f,9,true),
   new Stamp("أسوان","⛵",468f,-442f,10,false),
   new Stamp("القرية النوبية","ن",398f,-404f,10,true),
   new Stamp("سيوة","و",468f,442f,11,false),
   new Stamp("قلعة شالي","ش",398f,486f,11,true),
   new Stamp("دهب البحر","د",468f,160f,12,false),
   new Stamp("البلو هول","ه",585f,258f,12,true),
   new Stamp("سانت كاترين","ك",-468f,160f,13,false),
   new Stamp("دير سانت كاترين","⛪",-522f,96f,13,true),
   new Stamp("الفيوم ووادي الريان","ف",-125f,-410f,14,false),
   new Stamp("شلالات وادي الريان","ش",-150f,-478f,14,true),
   new Stamp("الصحراء البيضاء","ب",-110f,440f,15,false),
   new Stamp("صخرة المشروم","م",-195f,548f,15,true)};
  public bool PanelOpen=>panel&&panel.activeSelf;
  public bool TourOn{get;private set;}
  public int TourTarget{get;private set;}=-1;
  public int Selected{get;private set;}
  public int Collected{ get{ int n=0;
   for(int i=0;i<StampCount;i++) if(Has(i)) n++; return n; } }
  public bool Has(int i){ var s=SaveSystem.Data.passStamps;
   return s!=null&&i>=0&&i<s.Length&&s[i]=='1'; }
  public string Rank=>Collected>=32?"سفير مصر 👑"
   :Collected>=24?"رحّالة مصر 🧭":Collected>=16?"ابن البلد 🇪🇬"
   :Collected>=8?"مسافر الحتة 🛵":"لسه بيبدأ 🌱";
  GameObject panel,pill,flashGo,beacon,beaconBeam,detailCard;
  Text titleText,statsText,detailText,pillTitle,pillBody,tourBtnText,photoBtnText,closeBtnText;
  readonly List<Image> cellRing=new List<Image>();
  readonly List<Text> cellIcon=new List<Text>();
  readonly List<Text> cellName=new List<Text>();
  float checkT,pillT,flashT,photoCd,beaconT;
  static readonly Color Navy=new Color(.07f,.13f,.28f),
   Orange=new Color(.96f,.45f,.08f), Cream=new Color(.97f,.93f,.83f),
   Paper=new Color(.99f,.96f,.88f), Ink=new Color(.16f,.14f,.22f),
   Gold=new Color(.88f,.66f,.20f), Grey=new Color(.62f,.60f,.58f),
   Red=new Color(.72f,.22f,.18f), Green=new Color(.14f,.55f,.34f);
  readonly Dictionary<Color,Material> mats=new Dictionary<Color,Material>();
  Material Mat(Color c){ if(!mats.TryGetValue(c,out var m)){
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")
      ??Shader.Find("Standard")); m.color=c;
    m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",c*0.85f);
    mats[c]=m; } return m; }
  void Awake(){ I=this; }
  void Start(){ SaveSystem.EnsureLoaded(); BuildUI(); BuildBeacon(); }
  void BuildBeacon(){
   beacon=new GameObject("PassportBeacon281");
   var ring=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
   ring.name="PassportRing281"; ring.transform.SetParent(beacon.transform,false);
   ring.transform.localPosition=new Vector3(0f,0.12f,0f);
   ring.transform.localScale=new Vector3(5f,0.1f,5f);
   ring.GetComponent<Renderer>().sharedMaterial=Mat(Gold);
   Destroy(ring.GetComponent<Collider>());
   beaconBeam=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
   beaconBeam.name="PassportBeam281";
   beaconBeam.transform.SetParent(beacon.transform,false);
   beaconBeam.transform.localPosition=new Vector3(0f,14f,0f);
   beaconBeam.transform.localScale=new Vector3(0.45f,14f,0.45f);
   beaconBeam.GetComponent<Renderer>().sharedMaterial=Mat(Orange);
   Destroy(beaconBeam.GetComponent<Collider>());
   beacon.SetActive(false); }
  Vector3 PlayerPos=>player?player.transform.position:Vector3.zero;
  public float DistTo(int i)=>Vector2.Distance(
   new Vector2(PlayerPos.x,PlayerPos.z),
   new Vector2(Stamps[i].pos.x,Stamps[i].pos.z));
  public int NearestMissing(){ int best=-1; float bd=1e9f;
   for(int i=0;i<StampCount;i++) if(!Has(i)){
    float d=DistTo(i); if(d<bd){bd=d;best=i;} } return best; }
  // Collect one stamp (proximity or test). Pays, checks pair +
  // milestones, advances the tour. Returns false if already owned.
  public bool Collect(int i,bool quiet=false){
   if(i<0||i>=StampCount||Has(i)) return false;
   var d=SaveSystem.Data;
   var chars=(d.passStamps??"").PadRight(StampCount,'0').ToCharArray();
   chars[i]='1'; d.passStamps=new string(chars);
   int pay=StampPay; string why="جواز مصر: ختم "+Stamps[i].name;
   if(Has(i^1)){ pay+=PairPay; why+=" + زوج المنطقة"; }
   EconomySystem.Earn(pay,why); EconomySystem.AddXp(12);
   d.passEarned+=pay;
   for(int m=0;m<MileAt.Length;m++)
    if(Collected>=MileAt[m]&&(d.passMilestones&(1<<m))==0){
     d.passMilestones|=1<<m;
     EconomySystem.Earn(MilePay[m],"جواز مصر: إنجاز "+MileAt[m]+" ختم");
     EconomySystem.AddXp(40); d.passEarned+=MilePay[m];
     if(!quiet) Toast($"🏆 إنجاز جواز مصر: {MileAt[m]} ختم! +{MilePay[m]} ج.م — {Rank}"); }
   Selected=i; SaveSystem.Save();
   if(!quiet){ flashT=0.35f; if(flashGo)flashGo.SetActive(true);
    Toast($"🛂 ختم جديد في جوازك: {Stamps[i].icon} {Stamps[i].name} (+{pay} ج.م) — {Collected}/{StampCount}");
    if(AudioManager.I)AudioManager.I.Cash(); }
   if(TourOn) AdvanceTour();
   RefreshPanel(); return true; }
  public bool TakePhotoStamp(){
   if(photoCd>0f) return false;
   int i=NearestMissing();
   // photo-stamp: snap the nearest stamp spot you are standing at
   int near=-1; float bd=34f;
   for(int k=0;k<StampCount;k++){ float dd=DistTo(k);
    if(dd<bd){bd=dd;near=k;} }
   if(near<0){ Toast("📸 قرّب من معلم أو منطقة عشان تصوّر ختم الصورة"); return false; }
   photoCd=20f; flashT=0.4f; if(flashGo)flashGo.SetActive(true);
   var d=SaveSystem.Data; d.passPhotos++;
   EconomySystem.Earn(PhotoPay,"جواز مصر: صورة "+Stamps[near].name);
   EconomySystem.AddXp(14); d.passEarned+=PhotoPay; Selected=near;
   if(!Has(near)) Collect(near,true);
   SaveSystem.Save(); RefreshPanel();
   Toast($"📸 صورة ختم: {Stamps[near].icon} {Stamps[near].name} (+{PhotoPay} ج.م)");
   return true; }
  public void StartTour(){ TourOn=true; AdvanceTour();
   if(TourTarget<0){ TourOn=false;
    Toast("👑 جوازك كامل! ٣٢ ختم — إنت سفير مصر"); }
   else Toast($"🧭 الجولة الكبيرة بدأت: روح لختم {Stamps[TourTarget].icon} {Stamps[TourTarget].name}");
   RefreshPanel(); }
  public void StopTour(){ TourOn=false; TourTarget=-1;
   if(beacon)beacon.SetActive(false); RefreshPanel(); }
  void AdvanceTour(){ TourTarget=NearestMissing();
   if(TourTarget<0){ TourOn=false;
    var d=SaveSystem.Data; d.passTourDone++;
    SaveSystem.Save();
    if(beacon)beacon.SetActive(false);
    Toast("👑 الجولة الكبيرة خلصت — جواز مصر كامل ٣٢/٣٢!"); return; }
   if(beacon){ beacon.SetActive(true);
    beacon.transform.position=Stamps[TourTarget].pos; } }
  public void DebugTick(float dt){ Tick(dt); }
  void Update(){ Tick(Time.deltaTime); }
  void Tick(float dt){
   if(photoCd>0f)photoCd-=dt;
   if(flashT>0f){ flashT-=dt;
    if(flashT<=0f&&flashGo)flashGo.SetActive(false); }
   checkT-=dt;
   if(TrailerMode.I&&TrailerMode.I.Active)checkT=0.4f; // p282 tour teleports: no stamp flash mid-trailer
   if(checkT<=0f){ checkT=0.4f;
    for(int i=0;i<StampCount;i++)
     if(!Has(i)&&DistTo(i)<(Stamps[i].landmark?24f:30f)) Collect(i); }
   if(beacon&&beacon.activeSelf){ beaconT+=dt;
    float s=1f+Mathf.Sin(beaconT*3f)*0.12f;
    beacon.transform.localScale=new Vector3(s,1f,s); }
   UpdatePill(dt); }
  void UpdatePill(float dt){
   if(!pill)return;
   bool show=TourOn&&TourTarget>=0;
   if(pill.activeSelf!=show)pill.SetActive(show);
   if(!show)return;
   pillT-=dt; if(pillT>0f)return; pillT=0.25f;
   var st=Stamps[TourTarget];
   Vector3 to=st.pos-PlayerPos;
   float ang=Mathf.Atan2(to.x,to.z)*Mathf.Rad2Deg;
   float yaw=player?player.transform.eulerAngles.y:0f;
   float rel=Mathf.DeltaAngle(yaw,ang);
   string arrow=Mathf.Abs(rel)<25f?"⬆️":rel>0?"➡️":"⬅️";
   pillTitle.text=ArabicShaper.Shape("🧭 الجولة الكبيرة");
   pillBody.text=ArabicShaper.Shape(
    $"{arrow} {st.icon} {st.name}\n{Mathf.RoundToInt(DistTo(TourTarget))} م • أختامك {Collected}/{StampCount}"); }
  Transform CanvasRoot(){
   foreach(var cv in FindObjectsByType<Canvas>(
       FindObjectsInactive.Include,FindObjectsSortMode.None))
     if(cv.name=="Canvas")return cv.transform;
   return null; }
  Button MkBtn(Transform parent,string label,Vector2 pos,Vector2 size,
      Color col,System.Action act,string name=null){
   var b=Bootstrap.Btn(parent,label,new Vector2(.5f,.5f),pos,size,col);
   if(name!=null)b.name=name;
   var lbl=b.GetComponentInChildren<Text>();
   if(lbl){ Bootstrap.SetLabelSize(lbl,21);
     lbl.rectTransform.sizeDelta=new Vector2(size.x-12f,size.y); }
   b.onClick.AddListener(()=>act()); return b; }
  void BuildUI(){
   var rootC=CanvasRoot(); if(!rootC||panel)return;
   pill=new GameObject("HudPill_Pass281");
   pill.transform.SetParent(rootC,false);
   var prt=pill.AddComponent<RectTransform>();
   prt.anchorMin=prt.anchorMax=new Vector2(0f,0.5f);
   prt.pivot=new Vector2(0f,0.5f);
   prt.anchoredPosition=new Vector2(14f,40f);
   prt.sizeDelta=new Vector2(252f,118f);
   var pimg=pill.AddComponent<Image>();
   pimg.sprite=Bootstrap.RoundedSprite; pimg.type=Image.Type.Sliced;
   pimg.color=new Color(.10f,.14f,.34f,.90f); pimg.raycastTarget=false;
   Bootstrap.PanelOutline(pill);
   pillTitle=Bootstrap.Txt(pill.transform,"",20,new Vector2(.5f,1f),
     new Vector2(0f,-24f),new Color(.85f,.92f,1f));
   pillTitle.name="PassPillTitle281";
   pillTitle.rectTransform.sizeDelta=new Vector2(240f,32f);
   pillTitle.raycastTarget=false;
   pillBody=Bootstrap.Txt(pill.transform,"",18,new Vector2(.5f,1f),
     new Vector2(0f,-72f),Color.white);
   pillBody.name="PassPillBody281";
   pillBody.rectTransform.sizeDelta=new Vector2(240f,58f);
   pillBody.lineSpacing=1.15f; pillBody.raycastTarget=false;
   pill.SetActive(false);
   flashGo=new GameObject("PassFlash281");
   flashGo.transform.SetParent(rootC,false);
   var frt=flashGo.AddComponent<RectTransform>();
   frt.anchorMin=Vector2.zero; frt.anchorMax=Vector2.one;
   frt.offsetMin=Vector2.zero; frt.offsetMax=Vector2.zero;
   var fimg=flashGo.AddComponent<Image>();
   fimg.color=new Color(1f,1f,1f,0.85f); fimg.raycastTarget=false;
   flashGo.SetActive(false);
   // ---- the stamp book: navy cover, two cream pages, 8x4 stamps
   panel=new GameObject("PassPanel281");
   panel.transform.SetParent(rootC,false);
   var rt=panel.AddComponent<RectTransform>();
   rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
   rt.sizeDelta=new Vector2(880f,680f);
   var img=panel.AddComponent<Image>();
   img.sprite=Bootstrap.RoundedSprite; img.type=Image.Type.Sliced;
   img.color=new Color(.08f,.16f,.36f,.98f);
   Bootstrap.PanelOutline(panel); Bootstrap.AccentStrip(panel.transform,7f);
   Bootstrap.PanelCanvas(panel,55);
   if(!panel.GetComponent<ModalIsolation238>())
     panel.AddComponent<ModalIsolation238>();
   for(int pg=0;pg<2;pg++){ // cream pages with a centre spine
    var page=new GameObject("PassPage281_"+pg);
    page.transform.SetParent(panel.transform,false);
    var pr=page.AddComponent<RectTransform>();
    pr.anchorMin=pr.anchorMax=new Vector2(.5f,.5f);
    pr.anchoredPosition=new Vector2(pg==0?214f:-214f,-28f);
    pr.sizeDelta=new Vector2(420f,440f);
    var pi=page.AddComponent<Image>();
    pi.sprite=Bootstrap.RoundedSprite; pi.type=Image.Type.Sliced;
    pi.color=Paper; pi.raycastTarget=false; }
   var logo=new GameObject("PassLogo281");
   logo.transform.SetParent(panel.transform,false);
   var lrt=logo.AddComponent<RectTransform>();
   lrt.anchorMin=lrt.anchorMax=new Vector2(.5f,.5f);
   lrt.anchoredPosition=new Vector2(384f,296f);
   lrt.sizeDelta=new Vector2(64f,64f);
   var limg=logo.AddComponent<Image>();
   limg.sprite=Bootstrap.Art("wasselha-logo"); limg.raycastTarget=false;
   titleText=Bootstrap.Txt(panel.transform,"🛂 جواز مصر — الجولة الكبيرة",34,
     new Vector2(.5f,.5f),new Vector2(-40f,296f),Bootstrap.BrandCream);
   titleText.name="PassTitle281"; titleText.font=Bootstrap.DisplayFont;
   titleText.rectTransform.sizeDelta=new Vector2(700f,52f);
   titleText.raycastTarget=false;
   statsText=Bootstrap.Txt(panel.transform,"",20,new Vector2(.5f,.5f),
     new Vector2(0f,244f),Bootstrap.BrandCream);
   statsText.name="PassStats281";
   statsText.rectTransform.sizeDelta=new Vector2(840f,44f);
   statsText.raycastTarget=false;
   // stamp grid 8 cols x 4 rows over the two pages
   for(int i=0;i<StampCount;i++){ int idx=i;
    int col=i%8,row=i/8;
    float x=367.5f-col*105f, y=150f-row*112f;
    var cell=new GameObject("PassStamp281_"+i);
    cell.transform.SetParent(panel.transform,false);
    var crt=cell.AddComponent<RectTransform>();
    crt.anchorMin=crt.anchorMax=new Vector2(.5f,.5f);
    crt.anchoredPosition=new Vector2(x,y);
    crt.sizeDelta=new Vector2(100f,108f);
    crt.localRotation=Quaternion.Euler(0f,0f,(i%5-2)*2.2f);
    var ring=cell.AddComponent<Image>();
    ring.sprite=Bootstrap.CircleSprite; ring.color=Grey;
    var btn=cell.AddComponent<Button>(); btn.targetGraphic=ring;
    btn.onClick.AddListener(()=>{ Selected=idx; RefreshPanel(); });
    cellRing.Add(ring);
    var inner=new GameObject("PassStampInner281_"+i);
    inner.transform.SetParent(cell.transform,false);
    var irt=inner.AddComponent<RectTransform>();
    irt.anchorMin=irt.anchorMax=new Vector2(.5f,.5f);
    irt.anchoredPosition=new Vector2(0f,14f);
    irt.sizeDelta=new Vector2(66f,66f);
    var iimg=inner.AddComponent<Image>();
    iimg.sprite=Bootstrap.CircleSprite; iimg.color=Paper;
    iimg.raycastTarget=false;
    var icon=Bootstrap.Txt(cell.transform,Stamps[i].icon,30,
      new Vector2(.5f,.5f),new Vector2(0f,14f),Ink);
    icon.name="PassStampIcon281_"+i;
    icon.rectTransform.sizeDelta=new Vector2(64f,44f);
    icon.raycastTarget=false; cellIcon.Add(icon);
    var nm=Bootstrap.Txt(cell.transform,Stamps[i].name,14,
      new Vector2(.5f,.5f),new Vector2(0f,-36f),Ink);
    nm.name="PassStampName281_"+i;
    nm.rectTransform.sizeDelta=new Vector2(100f,34f);
    nm.raycastTarget=false; cellName.Add(nm); }
   detailText=Bootstrap.Txt(panel.transform,"",19,new Vector2(.5f,.5f),
     new Vector2(0f,-268f),Bootstrap.BrandCream);
   detailText.name="PassDetail281";
   detailText.rectTransform.sizeDelta=new Vector2(840f,36f);
   detailText.raycastTarget=false;
   var tourBtn=MkBtn(panel.transform,"🧭 ابدأ الجولة الكبيرة",
     new Vector2(288f,-312f),new Vector2(272f,52f),Orange,
     ()=>{ if(TourOn){StopTour();}else{Close();StartTour();} },
     "PassTourBtn281");
   tourBtnText=tourBtn.GetComponentInChildren<Text>();
   photoBtnText=MkBtn(panel.transform,"📸 صوّر ختم (+60)",
     new Vector2(0f,-312f),new Vector2(272f,52f),Green,
     ()=>TakePhotoStamp(),"PassPhotoBtn281").GetComponentInChildren<Text>();
   closeBtnText=MkBtn(panel.transform,"اقفل ✕",new Vector2(-288f,-312f),
     new Vector2(272f,52f),Red,Close,"PassClose281").GetComponentInChildren<Text>();
   panel.SetActive(false); }
  void FitPanel(){ if(!panel)return;
   Vector2 s=HUD.CanvasSize(panel.transform);
   float sc=Mathf.Min(1f,Mathf.Min((s.x-16f)/880f,(s.y-16f)/680f));
   panel.transform.localScale=Vector3.one*Mathf.Max(0.4f,sc); }
  public void Open(){ if(!panel)BuildUI(); if(!panel)return;
   Bootstrap.PanelCanvas(panel,55);
   panel.SetActive(true); panel.transform.SetAsLastSibling();
   FitPanel(); HUD.FitPanel(panel); RefreshPanel(); }
  public void Close(){ if(panel)panel.SetActive(false); }
  public void RefreshPanel(){
   if(!panel)return; var d=SaveSystem.Data;
   if(titleText)titleText.text=ArabicShaper.Shape("🛂 جواز مصر — الجولة الكبيرة");
   if(statsText)statsText.text=ArabicShaper.Shape(
    $"أختامك {Collected}/{StampCount} • {Rank} • صور {d.passPhotos} • كسبت من الجواز {d.passEarned} ج.م");
   for(int i=0;i<StampCount&&i<cellRing.Count;i++){
    bool has=Has(i);
    var accent=Districts.Accent[Stamps[i].district];
    cellRing[i].color=has?accent:new Color(.78f,.76f,.72f,0.55f);
    cellIcon[i].text=ArabicShaper.Shape(has?Stamps[i].icon:"؟");
    cellIcon[i].color=has?Ink:Grey;
    cellName[i].text=ArabicShaper.Shape(Stamps[i].name);
    cellName[i].color=has?Ink:new Color(.55f,.53f,.50f); }
   if(detailText){ int i=Mathf.Clamp(Selected,0,StampCount-1);
    var st=Stamps[i];
    detailText.text=ArabicShaper.Shape(Has(i)
     ?$"📸 {st.icon} {st.name} — الختم في جوازك ✓ ({Districts.Names[st.district]})"
     :$"🔒 {st.icon} {st.name} — لسه ما وصلتش، على بعد {Mathf.RoundToInt(DistTo(i))} م ({Districts.Names[st.district]})"); }
   if(tourBtnText)tourBtnText.text=ArabicShaper.Shape(TourOn
    ?"⏹ وقّف الجولة":"🧭 ابدأ الجولة الكبيرة");
   if(photoBtnText)photoBtnText.text=ArabicShaper.Shape("📸 صوّر ختم (+60)");
   if(closeBtnText)closeBtnText.text=ArabicShaper.Shape("اقفل ✕"); }
  void Toast(string m){ if(UI.Toast.I)UI.Toast.I.Show(m); }
 }
}
