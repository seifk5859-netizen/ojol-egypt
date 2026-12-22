using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Jobs; using OjolEgypt.Systems;
namespace OjolEgypt.UI {
 // Phase 209 BIG LEAP 15 (first-run): the game used to boot straight
 // into gameplay with only a tutorial card. Now: branded loading
 // screen (progress + step + tip) -> main menu (وصّلها title, play/
 // continue, settings, tutorial replay, 3 save slots with summaries
 // and the active one highlighted) -> Play starts the game, shows
 // the first-run tutorial and arms the first-job objective guide.
 // World stays alive behind the menu (GameState.Menu, timeScale 1).
 public class MainMenu : MonoBehaviour {
  public static MainMenu I { get; private set; }
  public FirstJobGuide Guide { get; private set; }
  GameObject loading, menu;
  RectTransform loadFill; Text loadStep, loadPct, summary, playLabel;
  Button[] slotBtns=new Button[3]; Text[] slotLabels=new Text[3];
  SettingsMenu settings; Tutorial tutorial;
  float loadT; bool loadManual, played;
  public bool IsLoading=>loading!=null&&loading.activeSelf;
  public bool IsMenuOpen=>menu!=null&&menu.activeSelf;
  public float LoadProgress{ get; private set; }
  static readonly string[] LoadSteps={
   "بنبني المدينة والحارات…","بنجهز المحلات والطلبات…",
   "بنظبط الموتوسيكل والمرور…","جاهز يا كابتن!"};
  void Awake(){ I=this; }
  void OnDestroy(){ if(I==this) I=null; }
  static GameObject Full(Transform root,string name,Color col){
   var go=new GameObject(name); go.transform.SetParent(root,false);
   var rt=go.AddComponent<RectTransform>();
   rt.anchorMin=Vector2.zero; rt.anchorMax=Vector2.one;
   rt.offsetMin=rt.offsetMax=Vector2.zero;
   go.AddComponent<Image>().color=col; return go; }
  static Text T(Transform p,string s,int size,Vector2 anchor,Vector2 pos,
                Color col,float w=900f,float h=70f){
   var t=Bootstrap.Txt(p,s,size,anchor,pos,col);
   t.rectTransform.sizeDelta=new Vector2(w,h); t.raycastTarget=false;
   return t; }
  static void LogoArt(Transform p,Vector2 anchor,Vector2 pos,float size){ // p213 AI logo
   if(Loc.English) pos.x=-pos.x; // p232 EN: logo opposite title text, no overlap
   var go=new GameObject("WasselhaLogo"); go.transform.SetParent(p,false);
   var rt=go.AddComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=anchor;
   rt.anchoredPosition=pos; rt.sizeDelta=new Vector2(size,size);
   var img=go.AddComponent<Image>();
   img.sprite=ProgressPanel.Art("wasselha-logo"); img.raycastTarget=false; }
  public void Build(Transform root,SettingsMenu settingsMenu,Tutorial tut){
   settings=settingsMenu; tutorial=tut;
   Guide=new GameObject("FirstJobGuide").AddComponent<FirstJobGuide>();
   Guide.Build(root);
   BuildLoading(root); BuildMenu(root);
   loading.SetActive(true); menu.SetActive(false);
   if(GameManager.I) GameManager.I.SetState(GameState.Menu);
  }
  void BuildLoading(Transform root){
   loading=Full(root,"LoadingScreen",new Color(.04f,.07f,.15f,1f));
   Bootstrap.ArtFull(loading.transform,"menu-hero-banner",.55f); // p218 AI hero art
   Full(loading.transform,"LoadingDim",new Color(.03f,.05f,.12f,.55f));
   Bootstrap.AccentStrip(loading.transform,10f);
   LogoArt(loading.transform,new Vector2(.5f,.5f),new Vector2(0,250),170f);
   T(loading.transform,"وصّلها",96,new Vector2(.5f,.5f),new Vector2(0,120),
     Bootstrap.BrandCream,700f,120f).font=Bootstrap.DisplayFont;
   T(loading.transform,"دليفري الحتة • مدينة مصرية",30,new Vector2(.5f,.5f),
     new Vector2(0,48),Bootstrap.BrandOrangeSoft,700f,44f);
   var barBg=new GameObject("LoadBarBg"); barBg.transform.SetParent(loading.transform,false);
   var brt=barBg.AddComponent<RectTransform>();
   brt.anchorMin=brt.anchorMax=new Vector2(.5f,.5f);
   brt.anchoredPosition=new Vector2(0,-30); brt.sizeDelta=new Vector2(560,26);
   var bimg=barBg.AddComponent<Image>(); bimg.sprite=Bootstrap.RoundedSprite;
   bimg.type=Image.Type.Sliced; bimg.color=new Color(1f,.96f,.88f,.16f);
   bimg.raycastTarget=false;
   var fill=new GameObject("LoadBarFill"); fill.transform.SetParent(barBg.transform,false);
   loadFill=fill.AddComponent<RectTransform>();
   loadFill.anchorMin=new Vector2(0,0); loadFill.anchorMax=new Vector2(0,1);
   loadFill.pivot=new Vector2(0,.5f); loadFill.anchoredPosition=Vector2.zero;
   loadFill.sizeDelta=new Vector2(0,26);
   var fimg=fill.AddComponent<Image>(); fimg.sprite=Bootstrap.RoundedSprite;
   fimg.type=Image.Type.Sliced; fimg.color=Bootstrap.BrandOrange;
   fimg.raycastTarget=false;
   loadStep=T(loading.transform,LoadSteps[0],27,new Vector2(.5f,.5f),
     new Vector2(0,-85),Bootstrap.BrandCream,700f,40f);
   loadPct=T(loading.transform,"0%",24,new Vector2(.5f,.5f),
     new Vector2(0,-125),Bootstrap.BrandMuted,300f,36f);
   T(loading.transform,"نصيحة: الصافي التقريبي باين قبل ما تقبل أي طلب، ارفض براحتك من غير عقاب",
     22,new Vector2(.5f,0),new Vector2(0,56),Bootstrap.BrandMuted,1000f,36f);
   SetLoadProgress(0f);
  }
  void BuildMenu(Transform root){
   menu=Full(root,"MainMenu",new Color(.03f,.05f,.11f,.985f)); // p237 HUD fully isolated behind menu
   var panel=new GameObject("MainMenuPanel"); panel.transform.SetParent(menu.transform,false);
   var rt=panel.AddComponent<RectTransform>();
   rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
   rt.sizeDelta=new Vector2(800,664); rt.anchoredPosition=Vector2.zero;
   var pimg=panel.AddComponent<Image>(); pimg.sprite=Bootstrap.RoundedSprite;
   pimg.type=Image.Type.Sliced; pimg.color=Bootstrap.BrandNavy;
   Bootstrap.PanelOutline(panel); Bootstrap.AccentStrip(panel.transform,9f);
   Bootstrap.ArtBanner(panel.transform,"menu-hero-banner",new Vector2(.5f,1),new Vector2(0,-86),new Vector2(800,172),.92f); // p218
   LogoArt(panel.transform,new Vector2(.5f,1),new Vector2(352,-80),104f); // p231 clear of title
   T(panel.transform,"وصّلها",92,new Vector2(.5f,1),new Vector2(-60,-88),
     Bootstrap.BrandCream,640f,112f).font=Bootstrap.DisplayFont;
   T(panel.transform,"دليفري الحتة • وصّل، اكسب، وكبّر شغلك",28,
     new Vector2(.5f,1),new Vector2(0,-162),Bootstrap.BrandOrangeSoft,700f,40f);
   summary=T(panel.transform,"",25,new Vector2(.5f,1),new Vector2(0,-208),
     Bootstrap.BrandMuted,720f,38f);
   var play=Bootstrap.Btn(panel.transform,"ابدأ اللعب ▶",new Vector2(.5f,1),
     new Vector2(0,-282),new Vector2(440,86),Bootstrap.BrandOrange);
   play.gameObject.name="MainMenuPlayBtn";
   playLabel=play.GetComponentInChildren<Text>(); Bootstrap.SetLabelSize(playLabel,40);
   play.onClick.AddListener(()=>{ Click(); Play(); });
   var setBtn=Bootstrap.Btn(panel.transform,"⚙ الإعدادات",new Vector2(.5f,1),
     new Vector2(168,-378),new Vector2(312,64),Bootstrap.BrandNavySoft);
   setBtn.onClick.AddListener(()=>{ Click(); if(settings) settings.Open(); });
   var tutBtn=Bootstrap.Btn(panel.transform,"شرح البداية",new Vector2(.5f,1),
     new Vector2(-168,-378),new Vector2(312,64),Bootstrap.BrandNavySoft);
   tutBtn.onClick.AddListener(()=>{ Click(); Play();
     if(tutorial) tutorial.ShowAgain(); });
   T(panel.transform,"خانة الحفظ — دوس على خانة عشان تلعب فيها",24,
     new Vector2(.5f,1),new Vector2(0,-448),Bootstrap.BrandCream,700f,36f);
   for(int i=0;i<3;i++){ int slot=i+1;
    slotBtns[i]=Bootstrap.Btn(panel.transform,"",new Vector2(.5f,1),
      new Vector2((1-i)*262f,-530),new Vector2(248,106),Bootstrap.BrandNavySoft);
    slotBtns[i].gameObject.name="MainMenuSlot"+slot;
    slotLabels[i]=slotBtns[i].GetComponentInChildren<Text>();
    Bootstrap.SetLabelSize(slotLabels[i],19); // p234 cap follows: was spilling over Settings/lang
    slotLabels[i].verticalOverflow=VerticalWrapMode.Truncate;
    slotLabels[i].lineSpacing=0.95f;
    slotBtns[i].onClick.AddListener(()=>{ Click(); SelectSlot(slot); }); }
   var langBtn=Bootstrap.Btn(panel.transform,Loc.English?"🌐 العربية":"🌐 English",
     new Vector2(.5f,1),new Vector2(300,-612),new Vector2(190,52),Bootstrap.BrandOrange);
   langBtn.gameObject.name="LanguageBtn";
   langBtn.onClick.AddListener(()=>{ Click(); Loc.SetEnglish(!Loc.English); });
   var trailerBtn=Bootstrap.Btn(panel.transform,"🎬 الترايلر",
     new Vector2(.5f,1),new Vector2(-300,-612),new Vector2(190,52),Bootstrap.BrandNavySoft); // p282
   trailerBtn.gameObject.name="MainMenuTrailerBtn282";
   Bootstrap.SetLabelSize(trailerBtn.GetComponentInChildren<Text>(),22);
   trailerBtn.onClick.AddListener(()=>{ Click();
     if(TrailerMode.I)TrailerMode.I.StartTrailer(); });
   var creditsBtn=Bootstrap.Btn(panel.transform,"صنّاع اللعبة",
     new Vector2(.5f,1),new Vector2(-95,-612),new Vector2(190,52),Bootstrap.BrandNavySoft); // p282
   creditsBtn.gameObject.name="MainMenuCreditsBtn282";
   Bootstrap.SetLabelSize(creditsBtn.GetComponentInChildren<Text>(),22);
   creditsBtn.onClick.AddListener(()=>{ Click();
     if(CreditsPanel.I)CreditsPanel.I.Open(); });
   T(panel.transform,"الحفظ تلقائي في الخانة المختارة",18,
     new Vector2(.5f,1),new Vector2(95,-612),Bootstrap.BrandMuted,190f,40f);
   HUD.FitPanel(panel); RefreshMenu();
  }
  static void Click(){ if(AudioManager.I) AudioManager.I.Click(); }
  public void RefreshMenu(){
   SaveSystem.EnsureLoaded(); var d=SaveSystem.Data;
   if(summary) summary.text=ArabicShaper.Shape(
     $"أهلاً يا {d.riderName} • يوم {d.day} • مستوى {d.level} • {d.money} ج.م • {d.jobsDone} طلب خلص");
   if(playLabel) playLabel.text=ArabicShaper.Shape(
     d.jobsDone>0||d.day>1?"كمّل اللعب ▶":"ابدأ اللعب ▶");
   for(int i=0;i<3;i++){ int slot=i+1; bool active=SaveSystem.ActiveSlot==slot;
    if(slotBtns[i]) slotBtns[i].GetComponent<Image>().color=
      active?Bootstrap.BrandOrange:Bootstrap.BrandNavySoft;
    if(slotLabels[i]){ string sum=SaveSystem.SlotSummary(slot);
      int cut=sum.IndexOf(" • ",sum.IndexOf(" • ")+1); // p235 break after 2nd field: no orphan wrap
      if(cut>0) sum=sum.Substring(0,cut)+"\n"+sum.Substring(cut+3);
      slotLabels[i].text=ArabicShaper.Shape(
        $"خانة {slot}{(active?" ★ الحالية":"")}\n{sum}"); } }
  }
  public void SelectSlot(int slot){
   if(slot==SaveSystem.ActiveSlot){ RefreshMenu(); return; }
   SaveSystem.SwitchSlot(slot); if(Jobs.JobSystem.I) Jobs.JobSystem.I.ClearForSlotSwitch(); RefreshMenu();
   if(Toast.I) Toast.I.Show($"بتلعب دلوقتي في خانة {slot} — {SaveSystem.SlotSummary(slot)}");
  }
  public void ShowLoading(float progress){
   loadManual=true; if(loading){ loading.SetActive(true);
     loading.transform.SetAsLastSibling(); }
   if(menu) menu.SetActive(false); SetLoadProgress(progress); }
  public void HideLoading(){ loadManual=false;
   if(loading) loading.SetActive(false); ShowMenu(); }
  public void HideMenuOnly(){ if(menu) menu.SetActive(false); } // p282 trailer tour
  public void ShowMenu(){ if(loading) loading.SetActive(false);
   if(menu){ menu.SetActive(true); menu.transform.SetAsLastSibling(); }
   RefreshMenu();
   if(GameManager.I&&!played) GameManager.I.SetState(GameState.Menu); }
  void SetLoadProgress(float p){
   LoadProgress=Mathf.Clamp01(p);
   if(loadFill) loadFill.sizeDelta=new Vector2(560f*LoadProgress,26f);
   int s=Mathf.Min(LoadSteps.Length-1,(int)(LoadProgress*LoadSteps.Length));
   if(loadStep) loadStep.text=ArabicShaper.Shape(LoadSteps[s]);
   if(loadPct) loadPct.text=$"{Mathf.RoundToInt(LoadProgress*100f)}%"; }
  public void Play(){
   played=true;
   if(loading) loading.SetActive(false);
   if(menu) menu.SetActive(false);
   if(GameManager.I) GameManager.I.StartGame();
   SaveSystem.EnsureLoaded();
   if(tutorial&&!SaveSystem.Data.tutorialDone) tutorial.BeginIfFirstRun();
   if(Guide) Guide.Begin();
  }
  void Update(){
   // Minimap frame re-raises itself every frame (p45); loading/menu
   // must stay above it or the map floats over the title screen.
   // p232: never bury settings/progress/etc opened above the menu
   bool otherPanel=(settings&&settings.PanelActive)
     ||(ProgressPanel.I&&ProgressPanel.I.PanelActive)
     ||(ChallengePanel.I&&ChallengePanel.I.PanelActive)
     ||(TrailerMode.I&&TrailerMode.I.Active) // p282
     ||(CreditsPanel.I&&CreditsPanel.I.PanelOpen);
   if(IsLoading) loading.transform.SetAsLastSibling();
   else if(IsMenuOpen&&!otherPanel) menu.transform.SetAsLastSibling();
   if(IsLoading&&!loadManual){
    loadT+=Time.unscaledDeltaTime/1.8f;
    SetLoadProgress(Mathf.SmoothStep(0f,1f,Mathf.Clamp01(loadT)));
    if(loadT>=1f) ShowMenu();
   }
   // Settings opened from the menu closes into Playing; while the
   // menu is still up (and Play was never pressed) stay in Menu.
   if(IsMenuOpen&&!played&&settings&&!settings.PanelActive&&
      GameManager.I&&GameManager.I.State==GameState.Playing)
     GameManager.I.SetState(GameState.Menu);
  }
 }
 // First-job objective banner: one clear next step at a time, driven
 // by the real JobSystem stage, until the first delivery completes.
 public class FirstJobGuide : MonoBehaviour {
  public static FirstJobGuide I { get; private set; }
  GameObject banner; Text label; float poll, doneT;
  public bool Active { get; private set; }
  public int Step { get; private set; } = -1;
  public bool BannerVisible=>banner!=null&&banner.activeSelf;
  static readonly string[] Texts={
   "افتح «طلبات» فوق على اليمين واقبل أول طلب",
   "امشِ ورا العلامة الصفرا لحد محل الاستلام",
   "استنى ثواني… الطلب بيجهز معاك",
   "وصّل للزبون قبل ما الوقت يخلص",
   "أحسنت يا كابتن! خلصت أول طلب ★"};
  void Awake(){ I=this; }
  void OnDestroy(){ if(I==this) I=null; }
  public void Build(Transform root){
   banner=new GameObject("FirstJobGuideBanner");
   banner.transform.SetParent(root,false);
   var rt=banner.AddComponent<RectTransform>();
   rt.anchorMin=rt.anchorMax=new Vector2(.5f,0); // bottom: top already
   // carries quest pill + event banner (p209 review overlap)
   rt.anchoredPosition=new Vector2(0,202); rt.sizeDelta=new Vector2(680,56); // p231 bottom stack: toast136 guide202 subtitle268
   var img=banner.AddComponent<Image>(); img.sprite=Bootstrap.RoundedSprite;
   img.type=Image.Type.Sliced; img.color=Bootstrap.BrandNavy;
   img.raycastTarget=false; Bootstrap.PanelOutline(banner);
   label=Bootstrap.Txt(banner.transform,"",23,new Vector2(.5f,.5f),
     Vector2.zero,Bootstrap.BrandCream);
   label.rectTransform.sizeDelta=new Vector2(655,50);
   label.horizontalOverflow=HorizontalWrapMode.Wrap;
   label.resizeTextForBestFit=true; label.resizeTextMinSize=14; label.resizeTextMaxSize=23;
   label.raycastTarget=false;
   banner.SetActive(false);
  }
  public void Begin(){
   SaveSystem.EnsureLoaded();
   if(SaveSystem.Data.jobsDone>0) return; // veterans need no guide
   Active=true; doneT=0f; RefreshNow();
  }
  public void RefreshNow(){
   if(!Active) return;
   var jobs=JobSystem.I; var a=jobs?jobs.Active:null;
   int step=a==null?(SaveSystem.Data.jobsDone>0?4:0)
     :a.stage==JobStage.ToPickup?1
     :a.stage==JobStage.WaitingPickup?2
     :a.stage==JobStage.ToDropoff?3:0;
   Step=step; // p249 step always tracked, banner alone yields
   if((Tutorial.I&&Tutorial.I.PanelActive)||(OjolEgypt.Systems.StoryDialogue.I&&OjolEgypt.Systems.StoryDialogue.I.PanelActive)||(OjolEgypt.Systems.PhotoMode.I&&OjolEgypt.Systems.PhotoMode.I.PanelActive)||(OjolEgypt.Systems.ChallengeSystem.I&&OjolEgypt.Systems.ChallengeSystem.I.Active!=null)){ if(banner)banner.SetActive(false); return; }
   if(banner) banner.SetActive(true);
   if(label) label.text=ArabicShaper.Shape(step>=4?Texts[4]
     :$"★ خطوة {step+1} من 4: {Texts[step]}");
  }
  void Update(){
   if(!Active) return;
   // p244: guide banner yields while tutorial card is up (was
   // overlapping its Skip/Next buttons); RefreshNow re-showed it.
   if((Tutorial.I&&Tutorial.I.PanelActive)||(OjolEgypt.Systems.StoryDialogue.I&&OjolEgypt.Systems.StoryDialogue.I.PanelActive)||(OjolEgypt.Systems.PhotoMode.I&&OjolEgypt.Systems.PhotoMode.I.PanelActive)||(OjolEgypt.Systems.ChallengeSystem.I&&OjolEgypt.Systems.ChallengeSystem.I.Active!=null)){ if(banner)banner.SetActive(false); return; } // p249
   if(banner&&!banner.activeSelf) RefreshNow(); // p244 re-show same frame tutorial closes
   poll+=Time.unscaledDeltaTime;
   if(poll>=0.25f){ poll=0f; RefreshNow(); }
   if(Step>=4){ doneT+=Time.unscaledDeltaTime;
     if(doneT>=4f){ Active=false; if(banner) banner.SetActive(false); } }
  }
 }
}
