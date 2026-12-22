using UnityEngine; using UnityEngine.UI; using UnityEngine.InputSystem;
using OjolEgypt.Core; using OjolEgypt.City; using OjolEgypt.Jobs;
using OjolEgypt.Player; using OjolEgypt.Systems;
namespace OjolEgypt.UI {
 // p263 HUGE LEAP 69: full city map. All 8 districts as tappable
 // coloured regions (geography never mirrors in English), landmark
 // pins, live player + active-job markers, Manhattan route preview
 // to the selected district, and a paid fast-travel taxi to districts
 // the player has actually discovered by visiting. Opened from the
 // phone (خريطة tab), the menu drawer, tapping the minimap, or M.
 public class CityMap : MonoBehaviour {
  public static CityMap I;
  public PlayerController player;
  GameObject panel, mapBox, infoBox;
  Text titleText, moneyText, infoName, infoBody, legendText;
  Button taxiBtn, closeBtn;
  readonly Image[] districtImg=new Image[Districts.Count];
  readonly Text[] districtLbl=new Text[Districts.Count];
  readonly RectTransform[] landmarkPin=new RectTransform[Landmarks.Length];
  RectTransform playerPin, jobPin, logoRect;
  readonly RectTransform[] routeSeg=new RectTransform[3];
  int selected=-1; bool confirmTaxi;
  Vector2 lastCanvas;
  public bool IsOpen=>panel&&panel.activeSelf;
  public int Selected=>selected;
  // world bounds covering pyramids (west) to port (east),
  // museum (south) to airport runway (north)
  const float MinX=-650f, MaxX=660f, MinZ=-660f, MaxZ=660f; // p273/p274 Luxor+Aswan south
  // district regions as world rects (x0,z0,x1,z1); market gets a
  // second rect for its south-east quadrant, drawn under the label
  static readonly float[][] Regions={
   new[]{-330f,-330f,0f,0f},        // shaabi SW
   new[]{0f,-330f,90f,360f},        // market column
   new[]{-330f,0f,0f,370f},         // corniche NW
   new[]{90f,0f,330f,370f},         // new NE
   new[]{322f,-215f,535f,-25f},     // port
   new[]{-640f,-310f,-330f,-10f},   // pyramids
   new[]{80f,-535f,330f,-330f},     // museum
   new[]{110f,370f,440f,650f},      // airport
   new[]{-640f,330f,-330f,560f},    // p272 Alexandria NW coast
   new[]{-640f,-560f,-330f,-330f},  // p273 Luxor SW Nile
   new[]{330f,-560f,640f,-330f},    // p274 Aswan SE Nile
   new[]{440f,330f,640f,620f},    // p275 Siwa NE oasis
   new[]{330f,20f,660f,320f},     // p276 Dahab east coast
   new[]{-660f,-20f,-330f,320f},  // p278 Saint Catherine west mountains
   new[]{-330f,-580f,80f,-330f},  // p279 Fayoum south oasis
   new[]{-330f,370f,110f,660f}}; // p280 White Desert north chalk
  static readonly float[] MarketSE={90f,-330f,330f,0f};
  // taxi arrival points: on asphalt/plaza at each district gate,
  // never inside a building or on a sidewalk
  public static readonly Vector3[] Arrival={
   new Vector3(-74f,0f,-74f), new Vector3(39f,0f,-117f),
   new Vector3(-74f,0f,230f), new Vector3(152f,0f,152f),
   new Vector3(332f,0f,-78f), new Vector3(-408f,0f,-156f),
   new Vector3(195f,0f,-392f), new Vector3(234f,0f,434f),
   new Vector3(-468f,0f,442f),   // p272 corniche road arrival
   new Vector3(-468f,0f,-442f),  // p273 Luxor corniche arrival
   new Vector3(468f,0f,-442f),  // p274 Aswan corniche arrival
   new Vector3(468f,0f,442f),   // p275 Siwa main-street arrival
   new Vector3(468f,0f,160f),    // p276 Dahab main-street arrival
   new Vector3(-468f,0f,160f),   // p278 Saint Catherine main-street arrival
   new Vector3(-125f,0f,-410f),   // p279 Fayoum main-street arrival
   new Vector3(-110f,0f,440f)}; // p280 White Desert highway arrival
  static readonly string[] Icons={"⌂","▣","≈","▦","⚓","▲","♜","✈","🚋","🎈","⛵","🌴","🤿","⛰️","🌊","🏜️"}; // p272-280
  struct Landmark{ public string name,icon; public Vector3 pos; public int district;
   public Landmark(string n,string i,float x,float z,int d){
     name=n;icon=i;pos=new Vector3(x,0f,z);district=d; } }
  static readonly Landmark[] Landmarks={
   new Landmark("مسجد النور","☪",-117f,-39f,0),
   new Landmark("ملعب الحارة","⚽",-117f,-330f,0),
   new Landmark("محل الكشري","🍲",14f,12f,1),
   new Landmark("سوق الحارة","▣",39f,-234f,1),
   new Landmark("محطة المترو","M",86.5f,-39f,3),
   new Landmark("محطة مترو الكورنيش","M",86.5f,273f,3),
   new Landmark("مرسى الفلوكة","⛵",60f,330f,2),
   new Landmark("جزيرة الكافيه","☕",44f,402f,2),
   new Landmark("بوابة الميناء","⚓",332f,-78f,4),
   new Landmark("بوابة الأهرامات","▲",-408f,-156f,5),
   new Landmark("أبو الهول","♞",-470f,-196f,5),
   new Landmark("مدخل المتحف المصري","♜",195f,-392f,6),
   new Landmark("صالة المطار","✈",234f,434f,7),
   new Landmark("مدرج المطار","✈",234f,592f,7),
   new Landmark("مكتبة الإسكندرية","📚",-548f,424f,8),
   new Landmark("قلعة قايتباي","🏰",-384f,488f,8),
   new Landmark("محطة الرمل","🚋",-468f,460f,8),
   new Landmark("سوق السمك","🦐",-428f,420f,8),
   new Landmark("معبد الكرنك","🏛️",-548f,-424f,9),
   new Landmark("منطاد الأقصر","🎈",-384f,-402f,9),
   new Landmark("محطة الحنطور","🐴",-500f,-455f,9),
   new Landmark("بازار الأقصر","🏺",-436f,-416f,9),
   new Landmark("القرية النوبية","💙",398f,-404f,10),
   new Landmark("سوق البهارات","🌶️",516f,-408f,10),
   new Landmark("بيت التماسيح","🐊",568f,-406f,10),
   new Landmark("مرسى الفلوكة","⛵",468f,-468f,10),
   new Landmark("قلعة شالي","🏰",398f,486f,11),
   new Landmark("غابات النخل","🌴",388f,506f,11),
   new Landmark("عين كليوباترا","💧",568f,478f,11),
   new Landmark("بحيرة الملح","🏊",468f,566f,11),
   new Landmark("سفاري سيوة","🏜️",560f,452f,11),
   new Landmark("البلو هول","🤿",585f,258f,12),
   new Landmark("ممشى دهب","🌊",528f,160f,12),
   new Landmark("كافيهات الممشى","☕",505f,160f,12),
   new Landmark("مركز الغوص","🐠",470f,182f,12),
   new Landmark("شعاب السنوركل","🪸",545f,110f,12),
   new Landmark("دير سانت كاترين","⛪",-522f,96f,13),
   new Landmark("قمة جبل موسى","🌄",-592f,252f,13),
   new Landmark("طريق الجبل","🐪",-512f,178f,13),
   new Landmark("كامب النجوم","✨",-430f,228f,13),
   new Landmark("قهوة البدوي","🍵",-452f,182f,13),
   new Landmark("شلالات وادي الريان","🌊",-150f,-478f,14),
   new Landmark("مركب البحيرة","⛵",-108f,-474f,14),
   new Landmark("كثيب التزحلق","🏂",-18f,-438f,14),
   new Landmark("قرية تونس للفخار","🏺",-238f,-438f,14),
   new Landmark("قهوة الشلالات","🍵",-172f,-424f,14),
   new Landmark("صخرة المشروم","🍄",-195f,548f,15),
   new Landmark("جبل الكريستال","💎",0f,548f,15),
   new Landmark("كامب النجوم","✨",-105f,565f,15),
   new Landmark("نقطة السفاري","🚙",-150f,484f,15),
   new Landmark("الصحراء السوداء","🌋",-262f,520f,15)};
  public static bool Discovered(int d)=>
    d>=0&&d<Districts.Count&&(SaveSystem.Data.discoveredDistricts&(1<<d))!=0;
  public int DiscoveredCount{ get{ int n=0;
    for(int i=0;i<Districts.Count;i++) if(Discovered(i)) n++; return n; } }
  Vector3 PlayerPos=>player?player.transform.position:Vector3.zero;
  public float DistanceTo(int d)=>Vector3.Distance(
    new Vector3(PlayerPos.x,0f,PlayerPos.z),
    new Vector3(Arrival[d].x,0f,Arrival[d].z));
  public int FareFor(int d)=>Mathf.Max(15,
    Mathf.RoundToInt((15f+DistanceTo(d)*0.09f)/5f)*5);
  public bool CanTravel(int d,out string why){
    why="";
    if(d<0||d>=Districts.Count){ why="اختار حي من الخريطة"; return false; }
    if(!Discovered(d)){ why="لسه ما اكتشفتش الحي ده — روحه بنفسك الأول"; return false; }
    if(JobSystem.I&&JobSystem.I.Active!=null){
      why="عندك طلب شغال — خلّصه الأول"; return false; }
    if(DistanceTo(d)<45f){ why="إنت أصلًا قريب من هنا"; return false; }
    if(SaveSystem.Data.money<FareFor(d)){
      why="فلوسك مش مكفية أجرة التاكسي"; return false; }
    return true; }

  void Awake(){ I=this; }
  public void Build(Transform root){
    panel=new GameObject("CityMapPanel"); panel.transform.SetParent(root,false);
    var prt=panel.AddComponent<RectTransform>();
    prt.anchorMin=prt.anchorMax=new Vector2(.5f,.5f); prt.pivot=new Vector2(.5f,.5f);
    var pimg=panel.AddComponent<Image>(); pimg.sprite=Bootstrap.RoundedSprite;
    pimg.type=Image.Type.Sliced; pimg.color=new Color(.04f,.07f,.15f,.97f);
    Bootstrap.PanelOutline(panel); Bootstrap.AccentStrip(panel.transform,7f);
    Bootstrap.PanelCanvas(panel,55);
    if(!panel.GetComponent<ModalIsolation238>())
      panel.AddComponent<ModalIsolation238>();
    // header: logo (clean crop, no white edges) + title + money
    var logo=new GameObject("CityMapLogo"); logo.transform.SetParent(panel.transform,false);
    var lrt2=logo.AddComponent<RectTransform>();
    lrt2.anchorMin=lrt2.anchorMax=new Vector2(.5f,.5f); lrt2.pivot=new Vector2(.5f,.5f);
    lrt2.sizeDelta=new Vector2(62f,62f);
    var limg=logo.AddComponent<Image>(); limg.sprite=Bootstrap.Art("wasselha-logo");
    limg.raycastTarget=false; logoRect=lrt2; // p263 no Flip: logo never under close
    titleText=Txt(panel.transform,"خريطة المدينة",34,Bootstrap.BrandCream);
    titleText.font=Bootstrap.DisplayFont; titleText.name="CityMapTitle";
    moneyText=Txt(panel.transform,"",19,Bootstrap.BrandOrangeSoft);
    closeBtn=Btn(panel.transform,"اقفل ✕",new Vector2(150f,48f),
      Bootstrap.BrandNavySoft);
    closeBtn.onClick.AddListener(()=>{ Close();
      if(AudioManager.I) AudioManager.I.Click(); });
    mapBox=new GameObject("CityMapBox"); mapBox.transform.SetParent(panel.transform,false);
    var mrt=mapBox.AddComponent<RectTransform>();
    mrt.anchorMin=mrt.anchorMax=new Vector2(.5f,.5f); mrt.pivot=new Vector2(.5f,.5f);
    var mimg=mapBox.AddComponent<Image>(); mimg.sprite=Bootstrap.RoundedSprite;
    mimg.type=Image.Type.Sliced; mimg.color=new Color(.90f,.84f,.68f,1f); // sand ground
    mimg.raycastTarget=false;
    if(!mapBox.GetComponent<RectMask2D>()) mapBox.AddComponent<RectMask2D>();
    BuildMapContents();
    infoBox=new GameObject("CityMapInfo"); infoBox.transform.SetParent(panel.transform,false);
    var irt=infoBox.AddComponent<RectTransform>();
    irt.anchorMin=irt.anchorMax=new Vector2(.5f,.5f); irt.pivot=new Vector2(.5f,.5f);
    var iimg=infoBox.AddComponent<Image>(); iimg.sprite=Bootstrap.RoundedSprite;
    iimg.type=Image.Type.Sliced; iimg.color=Bootstrap.BrandCream;
    iimg.raycastTarget=false;
    infoName=Txt(infoBox.transform,"",27,new Color(.07f,.11f,.22f));
    infoName.font=Bootstrap.DisplayFont;
    infoBody=Txt(infoBox.transform,"",18,new Color(.07f,.11f,.22f));
    infoBody.alignment=Loc.English?TextAnchor.UpperLeft:TextAnchor.UpperRight;
    infoBody.lineSpacing=1.12f;
    taxiBtn=Btn(infoBox.transform,"🚕 تاكسي سريع",new Vector2(280f,56f),
      Bootstrap.BrandOrange);
    taxiBtn.onClick.AddListener(OnTaxiTap);
    legendText=Txt(panel.transform,
      "▲ إنت  •  ★ الطلب  •  دوس على حي عشان تعرف تفاصيله",16,
      Bootstrap.BrandMuted);
    panel.SetActive(false);
    // tapping the minimap opens the full map
    var mini=GameObject.Find("Minimap");
    if(mini&&!mini.GetComponent<Button>()){
      var b=mini.AddComponent<Button>();
      b.targetGraphic=mini.GetComponent<Image>();
      b.onClick.AddListener(()=>{ Open();
        if(AudioManager.I) AudioManager.I.Click(); }); }
  }
  void BuildMapContents(){
    // Nile band + desert wash under the district regions
    Rect(new float[]{18f,330f,92f,470f},new Color(.20f,.62f,.68f,.85f),"NileBand");
    Rect(new float[]{-650f,-540f,-330f,370f},new Color(.93f,.82f,.58f,.9f),"DesertWash");
    for(int i=0;i<Districts.Count;i++){
      int idx=i;
      var go=Rect(Regions[i],Districts.MapTint[i],"District"+i);
      var btn=go.AddComponent<Button>(); btn.targetGraphic=go.GetComponent<Image>();
      btn.onClick.AddListener(()=>SelectDistrict(idx));
      districtImg[i]=go.GetComponent<Image>();
      var ol=go.AddComponent<Outline>();
      ol.effectColor=new Color(1f,1f,1f,.75f); ol.effectDistance=new Vector2(2f,-2f);
      districtLbl[i]=Txt(go.transform,"",19,Color.white);
      districtLbl[i].font=Bootstrap.DisplayFont;
      districtLbl[i].rectTransform.anchorMin=districtLbl[i].rectTransform.anchorMax
        =new Vector2(.5f,.5f);
      var sh=districtLbl[i].gameObject.AddComponent<Shadow>();
      sh.effectColor=new Color(.02f,.04f,.09f,.8f); sh.effectDistance=new Vector2(1.6f,-1.6f);
    }
    Rect(MarketSE,Districts.MapTint[1],"District1SE").transform.SetSiblingIndex(3);
    // connector roads so outlying districts read as one city
    Rect(new[]{330f,-84f,420f,-72f},new Color(.16f,.20f,.32f,.55f),"RoadPort");
    Rect(new[]{-455f,-162f,-330f,-150f},new Color(.16f,.20f,.32f,.55f),"RoadPyramids");
    Rect(new[]{189f,-400f,201f,-330f},new Color(.16f,.20f,.32f,.55f),"RoadMuseum");
    Rect(new[]{228f,360f,240f,450f},new Color(.16f,.20f,.32f,.55f),"RoadAirport");
    // street grid over the core city (78m blocks, like the minimap)
    for(float gx=-312f;gx<=312f;gx+=78f)
      Rect(new[]{gx-3f,-330f,gx+3f,370f},new Color(.16f,.20f,.32f,.55f),"MapRoadV");
    for(float gz=-312f;gz<=312f;gz+=78f)
      Rect(new[]{-330f,gz-3f,330f,gz+3f},new Color(.16f,.20f,.32f,.55f),"MapRoadH");
    // route preview segments (under pins, over districts)
    for(int i=0;i<3;i++){
      var seg=new GameObject("RouteSeg"+i); seg.transform.SetParent(mapBox.transform,false);
      var srt=seg.AddComponent<RectTransform>();
      srt.anchorMin=srt.anchorMax=new Vector2(.5f,.5f); srt.pivot=new Vector2(.5f,.5f);
      var simg=seg.AddComponent<Image>(); simg.sprite=Bootstrap.RoundedSprite;
      simg.type=Image.Type.Sliced; simg.color=new Color(.96f,.45f,.08f,.95f);
      simg.raycastTarget=false; routeSeg[i]=srt; seg.SetActive(false); }
    // landmark pins (tap = select its district)
    for(int i=0;i<Landmarks.Length;i++){
      var lm=Landmarks[i]; int d=lm.district;
      var pin=new GameObject("Landmark_"+lm.name);
      pin.transform.SetParent(mapBox.transform,false);
      var prt2=pin.AddComponent<RectTransform>();
      prt2.anchorMin=prt2.anchorMax=new Vector2(.5f,.5f); prt2.pivot=new Vector2(.5f,.5f);
      prt2.sizeDelta=new Vector2(30f,30f);
      var pimg2=pin.AddComponent<Image>(); pimg2.sprite=Bootstrap.CircleSprite;
      var ac=Districts.Accent[d]; pimg2.color=new Color(ac.r,ac.g,ac.b,.97f);
      var btn=pin.AddComponent<Button>(); btn.targetGraphic=pimg2;
      btn.onClick.AddListener(()=>SelectDistrict(d));
      var t=Txt(pin.transform,lm.icon,16,Color.white);
      t.rectTransform.anchorMin=t.rectTransform.anchorMax=new Vector2(.5f,.5f);
      t.rectTransform.anchoredPosition=Vector2.zero;
      t.rectTransform.sizeDelta=new Vector2(30f,30f); t.raycastTarget=false;
      landmarkPin[i]=prt2; }
    jobPin=Pin("CityMapJobPin","★",new Color(.15f,.75f,.30f,.98f),34f);
    playerPin=Pin("CityMapPlayerPin","▲",Bootstrap.BrandOrange,36f);
  }
  RectTransform Pin(string name,string icon,Color col,float size){
    var pin=new GameObject(name); pin.transform.SetParent(mapBox.transform,false);
    var rt=pin.AddComponent<RectTransform>();
    rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f); rt.pivot=new Vector2(.5f,.5f);
    rt.sizeDelta=new Vector2(size,size);
    var img=pin.AddComponent<Image>(); img.sprite=Bootstrap.CircleSprite;
    img.color=col; img.raycastTarget=false;
    var ol=pin.AddComponent<Outline>(); ol.effectColor=Color.white;
    ol.effectDistance=new Vector2(2f,-2f);
    var t=Txt(pin.transform,icon,19,Color.white);
    t.rectTransform.anchorMin=t.rectTransform.anchorMax=new Vector2(.5f,.5f);
    t.rectTransform.anchoredPosition=Vector2.zero;
    t.rectTransform.sizeDelta=new Vector2(size,size); t.raycastTarget=false;
    return rt; }
  GameObject Rect(float[] r,Color col,string name){
    var go=new GameObject(name); go.transform.SetParent(mapBox.transform,false);
    var rt=go.AddComponent<RectTransform>();
    rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f); rt.pivot=new Vector2(.5f,.5f);
    var img=go.AddComponent<Image>(); img.color=col;
    go.name=name+"|"+r[0]+","+r[1]+","+r[2]+","+r[3]; // world rect rides the name for Layout
    return go; }
  // own text/button helpers: Bootstrap.Txt/Btn mirror x in English,
  // which would flip the map geography; these never mirror.
  Text Txt(Transform parent,string text,int size,Color col){
    var go=new GameObject("Text"); go.transform.SetParent(parent,false);
    var t=go.AddComponent<Text>(); t.text=ArabicShaper.Shape(text);
    t.font=Bootstrap.UiFont; t.color=col; t.alignment=TextAnchor.MiddleCenter;
    t.fontSize=Mathf.Max(10,Mathf.RoundToInt(size*Accessibility.TextScale));
    t.horizontalOverflow=HorizontalWrapMode.Wrap;
    t.verticalOverflow=VerticalWrapMode.Truncate;
    t.resizeTextForBestFit=true; t.resizeTextMinSize=10;
    t.resizeTextMaxSize=t.fontSize; t.raycastTarget=false;
    var rt=go.GetComponent<RectTransform>();
    rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f); rt.pivot=new Vector2(.5f,.5f);
    rt.sizeDelta=new Vector2(400f,40f);
    return t; }
  Button Btn(Transform parent,string label,Vector2 size,Color col){
    var go=new GameObject("Btn_"+label); go.transform.SetParent(parent,false);
    var img=go.AddComponent<Image>(); img.sprite=Bootstrap.RoundedSprite;
    img.type=Image.Type.Sliced; img.color=col;
    var rt=go.GetComponent<RectTransform>();
    rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f); rt.pivot=new Vector2(.5f,.5f);
    rt.sizeDelta=size;
    var b=go.AddComponent<Button>(); b.targetGraphic=img;
    Bootstrap.PanelOutline(go,new Color(1f,.96f,.88f,.28f));
    var t=Txt(go.transform,label,21,Color.white);
    t.rectTransform.anchoredPosition=Vector2.zero;
    t.rectTransform.sizeDelta=new Vector2(size.x-12f,size.y);
    return b; }
  void SetBtnLabel(Button b,string label,int size=21){
    var t=b.GetComponentInChildren<Text>(); if(!t) return;
    t.text=ArabicShaper.Shape(label);
    Bootstrap.SetLabelSize(t,size); }

  public void Open(){
    if(!panel) return;
    if(selected<0) selected=Districts.At(PlayerPos);
    confirmTaxi=false;
    panel.SetActive(true); panel.transform.SetAsLastSibling();
    Layout(true); Refresh(); }
  public void Close(){ if(panel) panel.SetActive(false); confirmTaxi=false; }
  public void Toggle(){ if(IsOpen) Close(); else Open(); }
  public void SelectDistrict(int d){
    selected=Mathf.Clamp(d,0,Districts.Count-1); confirmTaxi=false;
    if(AudioManager.I) AudioManager.I.Click();
    Refresh(); }
  void OnTaxiTap(){
    if(!CanTravel(selected,out string why)){
      if(Toast.I) Toast.I.Show(why);
      if(AudioManager.I) AudioManager.I.Decline(); return; }
    if(!confirmTaxi){ confirmTaxi=true; Refresh();
      if(AudioManager.I) AudioManager.I.Click(); return; }
    ExecuteTravel(); }
  public bool ExecuteTravel(){
    if(!CanTravel(selected,out string why)){
      if(Toast.I) Toast.I.Show(why); return false; }
    int fare=FareFor(selected); float dist=DistanceTo(selected);
    var d=SaveSystem.Data;
    d.money-=fare; d.taxiTrips++; d.taxiSpent+=fare;
    d.dayTime=Mathf.Repeat(d.dayTime+dist/1000f/38f,24f); // taxi ride time passes
    Vector3 dest=Arrival[selected];
    if(player){
      var bike=player.bike;
      if(bike){
        bike.transform.position=dest+new Vector3(3.2f,0.65f,0f);
        bike.transform.rotation=Quaternion.Euler(0f,0f,0f);
        var rb=bike.GetComponent<Rigidbody>();
        if(rb){ rb.position=bike.transform.position; rb.rotation=bike.transform.rotation;
          rb.linearVelocity=Vector3.zero; rb.angularVelocity=Vector3.zero; } }
      bool ccWas=player.cc&&player.cc.enabled;
      if(player.cc) player.cc.enabled=false;
      player.transform.position=player.Riding&&bike
        ?bike.transform.position:dest+new Vector3(0f,0.25f,0f);
      player.transform.rotation=Quaternion.Euler(0f,0f,0f);
      if(player.cc) player.cc.enabled=ccWas;
      if(player.Rig) player.Rig.Snap(); }
    SaveSystem.Save(); confirmTaxi=false; Close();
    if(AudioManager.I) AudioManager.I.Cash();
    if(Toast.I) Toast.I.Show(
      $"🚕 وصلت {Districts.Names[selected]} — الأجرة {fare} ج.م");
    return true; }

  void Update(){
    // discovery: visiting a district unlocks its taxi forever
    if(player){
      int here=Districts.At(PlayerPos);
      if(!Discovered(here)){
        SaveSystem.Data.discoveredDistricts|=(1<<here);
        SaveSystem.Save();
        if(Toast.I) Toast.I.Show(
          $"🗺 اكتشفت {Districts.Names[here]} — التاكسي السريع بقى متاح ليها");
        if(IsOpen) Refresh(); } }
    var kb=Keyboard.current;
    if(kb!=null&&kb.mKey.wasPressedThisFrame) Toggle();
    if(!IsOpen) return;
    Vector2 s=HUD.CanvasSize(panel.transform);
    if((s-lastCanvas).sqrMagnitude>4f) Layout(true);
    PlacePins(); }
  public void Layout(bool force=false){
    if(!panel) return;
    Vector2 s=HUD.CanvasSize(panel.transform); lastCanvas=s;
    float pw=Mathf.Min(s.x-20f,1180f);
    float ph=s.x<s.y?s.y-20f:Mathf.Min(s.y-20f,690f); // p263 portrait uses full height
    var prt=panel.GetComponent<RectTransform>();
    prt.sizeDelta=new Vector2(pw,ph); prt.anchoredPosition=Vector2.zero;
    bool portrait=pw<ph*1.15f;
    // header row
    if(logoRect) logoRect.anchoredPosition=new Vector2(-pw/2f+48f,ph/2f-40f);
    titleText.rectTransform.anchoredPosition=new Vector2(-120f,ph/2f-40f);
    titleText.rectTransform.sizeDelta=new Vector2(pw-560f,48f);
    moneyText.rectTransform.anchoredPosition=new Vector2(pw/2f-270f,ph/2f-40f);
    moneyText.rectTransform.sizeDelta=new Vector2(220f,40f);
    closeBtn.GetComponent<RectTransform>().anchoredPosition=
      new Vector2(pw/2f-92f,ph/2f-40f);
    legendText.rectTransform.anchoredPosition=new Vector2(0f,-ph/2f+24f);
    legendText.rectTransform.sizeDelta=new Vector2(pw-40f,34f);
    float mapW,mapH,infoW,infoH; Vector2 mapPos,infoPos;
    if(portrait){
      moneyText.rectTransform.anchoredPosition=new Vector2(-pw/2f+170f,ph/2f-82f);
      titleText.rectTransform.anchoredPosition=new Vector2(-60f,ph/2f-40f);
      titleText.rectTransform.sizeDelta=new Vector2(pw-340f,48f);
      mapW=pw-28f; mapH=ph-470f; mapPos=new Vector2(0f,ph/2f-110f-mapH/2f);
      infoW=pw-28f; infoH=268f; infoPos=new Vector2(0f,-ph/2f+48f+infoH/2f);
    } else {
      infoW=330f; mapW=pw-infoW-42f; mapH=ph-140f;
      mapPos=new Vector2(-(infoW+14f)/2f,-8f);
      infoH=mapH; infoPos=new Vector2(pw/2f-14f-infoW/2f,-8f); }
    var mrt=mapBox.GetComponent<RectTransform>();
    mrt.sizeDelta=new Vector2(mapW,mapH); mrt.anchoredPosition=mapPos;
    var irt=infoBox.GetComponent<RectTransform>();
    irt.sizeDelta=new Vector2(infoW,infoH); irt.anchoredPosition=infoPos;
    infoName.rectTransform.anchoredPosition=new Vector2(0f,infoH/2f-34f);
    infoName.rectTransform.sizeDelta=new Vector2(infoW-24f,44f);
    infoBody.rectTransform.anchoredPosition=new Vector2(0f,infoH/2f-72f-(infoH-150f)/2f);
    infoBody.rectTransform.sizeDelta=new Vector2(infoW-32f,infoH-150f);
    taxiBtn.GetComponent<RectTransform>().anchoredPosition=
      new Vector2(0f,-infoH/2f+42f);
    taxiBtn.GetComponent<RectTransform>().sizeDelta=
      new Vector2(Mathf.Min(300f,infoW-28f),56f);
    // world rects -> map pixels
    foreach(Transform child in mapBox.transform){
      string[] parts=child.name.Split('|');
      if(parts.Length!=2) continue;
      string[] v=parts[1].Split(',');
      float x0=float.Parse(v[0]),z0=float.Parse(v[1]),
            x1=float.Parse(v[2]),z1=float.Parse(v[3]);
      Vector2 a=WorldToMap(new Vector3(x0,0f,z0),mapW,mapH);
      Vector2 b=WorldToMap(new Vector3(x1,0f,z1),mapW,mapH);
      var rt=child as RectTransform;
      rt.anchoredPosition=(a+b)/2f;
      rt.sizeDelta=new Vector2(Mathf.Abs(b.x-a.x),Mathf.Abs(b.y-a.y)); }
    for(int i=0;i<Districts.Count;i++){
      var rt=districtLbl[i].rectTransform;
      rt.anchoredPosition=i==1?new Vector2(58f,-52f) // market label over its SE quadrant, not the narrow column
        :i==5?new Vector2(-18f,30f):i==7?new Vector2(34f,-34f)
        :i==8?new Vector2(6f,-54f):Vector2.zero; // p272 label clear of landmark pins
      var parentRt=districtImg[i].rectTransform;
      rt.sizeDelta=new Vector2(Mathf.Max(60f,parentRt.sizeDelta.x-8f),
                               Mathf.Min(64f,Mathf.Max(30f,parentRt.sizeDelta.y-8f))); }
    PlacePins(); }
  Vector2 WorldToMap(Vector3 w,float mapW,float mapH)=>new Vector2(
    ((w.x-MinX)/(MaxX-MinX)-.5f)*mapW,
    ((w.z-MinZ)/(MaxZ-MinZ)-.5f)*mapH);
  Vector2 MapSize(){ var rt=mapBox.GetComponent<RectTransform>();
    return rt?rt.sizeDelta:new Vector2(600f,500f); }
  void PlacePins(){
    if(!mapBox) return;
    Vector2 ms=MapSize();
    for(int i=0;i<Landmarks.Length;i++)
      if(landmarkPin[i]) landmarkPin[i].anchoredPosition=
        WorldToMap(Landmarks[i].pos,ms.x,ms.y);
    if(playerPin){
      playerPin.anchoredPosition=WorldToMap(PlayerPos,ms.x,ms.y);
      playerPin.localRotation=Quaternion.Euler(0f,0f,
        player?-player.transform.eulerAngles.y:0f); }
    var job=JobSystem.I?JobSystem.I.Active:null;
    if(jobPin){
      jobPin.gameObject.SetActive(job!=null);
      if(job!=null) jobPin.anchoredPosition=
        WorldToMap(JobSystem.TargetOf(job),ms.x,ms.y); }
    // Manhattan route preview: player -> corner -> arrival
    bool showRoute=selected>=0&&Discovered(selected);
    Vector2 a=WorldToMap(PlayerPos,ms.x,ms.y);
    Vector2 c=selected>=0?WorldToMap(Arrival[selected],ms.x,ms.y):a;
    Vector2 corner=new Vector2(c.x,a.y);
    PlaceSeg(0,a,corner,showRoute); PlaceSeg(1,corner,c,showRoute);
    PlaceSeg(2,c,c,false); }
  void PlaceSeg(int i,Vector2 a,Vector2 b,bool show){
    var seg=routeSeg[i]; if(!seg) return;
    float len=Vector2.Distance(a,b);
    seg.gameObject.SetActive(show&&len>6f);
    if(!seg.gameObject.activeSelf) return;
    seg.anchoredPosition=(a+b)/2f;
    seg.sizeDelta=new Vector2(len,7f);
    seg.localRotation=Quaternion.Euler(0f,0f,
      Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg); }
  void Refresh(){
    if(!panel) return;
    var d=SaveSystem.Data;
    titleText.text=ArabicShaper.Shape("خريطة المدينة");
    legendText.text=ArabicShaper.Shape(
      "▲ إنت  •  ★ الطلب  •  دوس على حي عشان تعرف تفاصيله");
    SetBtnLabel(closeBtn,"اقفل ✕",20);
    moneyText.text=ArabicShaper.Shape(
      $"{d.money} ج.م • اكتشفت {DiscoveredCount}/{Districts.Count}"); // p272
    for(int i=0;i<Districts.Count;i++){
      bool disc=Discovered(i);
      var tint=Districts.MapTint[i];
      districtImg[i].color=!disc?new Color(.55f,.55f,.55f,.85f)
        :i==selected?Color.Lerp(tint,Districts.Accent[i],.45f)
        :new Color(tint.r,tint.g,tint.b,.92f);
      districtLbl[i].text=ArabicShaper.Shape(disc
        ?Icons[i]+" "+Districts.Short[i]:"؟ ؟ ؟");
      var ol=districtImg[i].GetComponent<Outline>();
      if(ol){ ol.effectColor=i==selected?Bootstrap.BrandOrange
              :new Color(1f,1f,1f,.75f);
        ol.effectDistance=i==selected?new Vector2(4f,-4f):new Vector2(2f,-2f); } }
    if(selected<0){ infoName.text=ArabicShaper.Shape("اختار حي");
      infoBody.text=""; SetBtnLabel(taxiBtn,"🚕 تاكسي سريع"); return; }
    bool disc2=Discovered(selected);
    infoName.text=ArabicShaper.Shape(disc2
      ?Icons[selected]+" "+Districts.Names[selected]:"حي لسه ما اكتشفتوش");
    string landmarks="";
    foreach(var lm in Landmarks) if(lm.district==selected)
      landmarks+=(landmarks.Length>0?" • ":"")+lm.icon+" "+lm.name;
    float dist=DistanceTo(selected); int fare=FareFor(selected);
    bool can=CanTravel(selected,out string why);
    infoBody.text=ArabicShaper.Shape(disc2
      ?Districts.Taglines[selected]+"\n"
       +"معالم: "+landmarks+"\n"
       +$"المسافة {dist:0} م • التاكسي {fare} ج.م • حوالي {Mathf.Max(1,Mathf.RoundToInt(dist/1000f/38f*60f))} دقيقة\n"
       +(can?"التاكسي هيوصلك لبوابة الحي إنت والموتوسيكل":why)
      :"روح الحي ده بنفسك مرة واحدة\nوبعدها التاكسي السريع هيبقى متاح ليه على طول.");
    var timg=taxiBtn.GetComponent<Image>();
    if(timg) timg.color=!can?new Color(.45f,.48f,.52f,1f)
      :confirmTaxi?new Color(.10f,.62f,.30f,1f):Bootstrap.BrandOrange;
    SetBtnLabel(taxiBtn,!disc2?"🚕 مقفول — اكتشفه الأول"
      :confirmTaxi?$"أكد التاكسي بـ{fare} ج.م؟"
      :$"🚕 تاكسي سريع بـ{fare} ج.م");
    PlacePins(); }
 }
}
