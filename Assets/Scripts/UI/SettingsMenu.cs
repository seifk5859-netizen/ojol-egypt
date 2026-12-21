using UnityEngine; using UnityEngine.UI; using UnityEngine.InputSystem;
using OjolEgypt.Core; using OjolEgypt.Systems;
namespace OjolEgypt.UI {
 // Pause + settings: music/SFX volume, camera sensitivity, graphics quality
 // (Low/Medium/High via PerformanceManager), replay tutorial. Values persist in
 // SaveSystem.Data; audio/sensitivity apply live, quality applies immediately.
 // Open with the ⚙ HUD button or Esc/P; opening pauses the game.
 public class SettingsMenu : MonoBehaviour {
  public static SettingsMenu I { get; private set; }
  public Tutorial tutorial;
  GameObject panel; Slider musicSlider, sfxSlider, sensSlider, steerSlider, sizeSlider, opacitySlider;
  Text steerLabel,sizeLabel,opacityLabel; Button[] schemeBtns=new Button[4]; Button mirrorBtn,calibBtn;
  Text musicLabel, sfxLabel, sensLabel; Button[] qualityBtns=new Button[3];
  GameObject accessPanel, backdrop; // p235 dim behind modal
  readonly System.Collections.Generic.List<(Button,System.Func<bool>)> accessToggles=new();
  Slider textSlider, assistSlider; Text textLabel, assistLabel; public bool AccessActive=>accessPanel&&accessPanel.activeSelf;
  public bool PanelActive=>panel!=null&&panel.activeSelf;
  void Awake(){ I=this; }
  void OnDestroy(){ if(I==this) I=null; }
  void Start(){ SaveSystem.EnsureLoaded(); }
  void Update(){
   // p235: dim the live HUD behind the modal (was EGP/Jobs/menu
   // clipped half-visible at the panel edges, phase234-menu).
   bool modal=PanelActive||AccessActive;
   if(backdrop&&backdrop.activeSelf!=modal){
     backdrop.SetActive(modal);
     if(modal){ // above live HUD, below the modal panel itself
       var top=AccessActive?accessPanel:panel;
       if(top) top.transform.SetAsLastSibling();
       backdrop.transform.SetSiblingIndex(
         Mathf.Max(0,backdrop.transform.parent.childCount-2)); } }
   var kb=Keyboard.current;
   if(kb!=null&&(kb.escapeKey.wasPressedThisFrame||kb.pKey.wasPressedThisFrame)) Toggle();
  }
  public void Build(Transform root){
   backdrop=new GameObject("SettingsBackdrop"); backdrop.transform.SetParent(root,false);
   var brt=backdrop.AddComponent<RectTransform>();
   brt.anchorMin=Vector2.zero; brt.anchorMax=Vector2.one;
   brt.offsetMin=brt.offsetMax=Vector2.zero;
   var bimg=backdrop.AddComponent<Image>();
   bimg.color=new Color(.02f,.04f,.10f,.62f); // p235 modal dim
   backdrop.SetActive(false);
   panel=new GameObject("SettingsPanel"); panel.transform.SetParent(root,false);
   var rt=panel.AddComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
   rt.sizeDelta=new Vector2(1020,700); rt.anchoredPosition=Vector2.zero;
   var pimg=panel.AddComponent<Image>(); pimg.sprite=Bootstrap.RoundedSprite; pimg.type=Image.Type.Sliced; pimg.color=Bootstrap.BrandNavy; Bootstrap.PanelOutline(panel); Bootstrap.AccentStrip(panel.transform,8f); // p199
   Bootstrap.ArtBanner(panel.transform,"menu-hero-banner",new Vector2(.5f,1),new Vector2(0,-44),new Vector2(1020,88),.85f); // p218
   Bootstrap.ArtBanner(panel.transform,"wasselha-logo",new Vector2(.5f,1),new Vector2(452,-44),new Vector2(80,80),1f,0f);
   var setTitle=Bootstrap.Txt(panel.transform,"⚙ الإعدادات",42,new Vector2(.5f,1),new Vector2(0,-46),Bootstrap.BrandCream); Bootstrap.Heading(setTitle);
   musicLabel=RowLabel(-118); musicSlider=MakeSlider(-158,0f,1f,v=>{ SaveSystem.Data.musicVolume=v; RefreshLabels();
     if(AudioManager.I) AudioManager.I.ApplyVolumes(); });
   sfxLabel=RowLabel(-222); sfxSlider=MakeSlider(-262,0f,1f,v=>{ SaveSystem.Data.sfxVolume=v; RefreshLabels();
     if(AudioManager.I) AudioManager.I.ApplyVolumes(); });
   sensLabel=RowLabel(-326); sensSlider=MakeSlider(-366,0.3f,2.5f,v=>{ SaveSystem.Data.sensitivity=v; RefreshLabels(); });
   var muteBtn=Bootstrap.Btn(panel.transform,SaveSystem.Data.muted?"🔇 الصوت مكتوم":"🔊 الصوت شغال",
     new Vector2(.5f,1),new Vector2(-255,-414),new Vector2(320,54),Bootstrap.BrandNavySoft);
   muteBtn.onClick.AddListener(()=>{ if(AudioManager.I) AudioManager.I.ToggleMute();
     var t=muteBtn.GetComponentInChildren<Text>();
     if(t) t.text=ArabicShaper.Shape(SaveSystem.Data.muted?"🔇 الصوت مكتوم":"🔊 الصوت شغال"); });
   var langBtn=Bootstrap.Btn(panel.transform,Loc.English?"🌐 العربية":"🌐 English",
     new Vector2(.5f,1),new Vector2(370,-660),new Vector2(210,56),Bootstrap.BrandOrange);
   langBtn.gameObject.name="LanguageBtn";
   langBtn.onClick.AddListener(()=>{ if(AudioManager.I)AudioManager.I.Click();
     Loc.SetEnglish(!Loc.English); });
   Bootstrap.Txt(panel.transform,"جودة الرسوميات",28,new Vector2(.5f,1),new Vector2(-255,-472),Color.white);
   string[] names={"منخفضة","متوسطة","عالية"};
   for(int i=0;i<3;i++){ int q=i; // RTL: عالية on the right
     qualityBtns[i]=Bootstrap.Btn(panel.transform,names[i],new Vector2(.5f,1),
       new Vector2(-255+(1-i)*150f,-524),new Vector2(140,62),Bootstrap.BrandNavySoft);
     qualityBtns[i].onClick.AddListener(()=>{ if(AudioManager.I) AudioManager.I.Click(); SetQuality(q); });
   }
   var resume=Bootstrap.Btn(panel.transform,"استئناف ▶",new Vector2(.5f,1),new Vector2(-380,-602),new Vector2(240,66),Bootstrap.BrandOrange);
   resume.onClick.AddListener(()=>{ if(AudioManager.I) AudioManager.I.Click(); Close(); });
   var replay=Bootstrap.Btn(panel.transform,"إعادة شرح البداية",new Vector2(.5f,1),new Vector2(-125,-602),new Vector2(260,66),Bootstrap.BrandNavySoft);
   replay.onClick.AddListener(()=>{ if(AudioManager.I) AudioManager.I.Click(); Close();
     if(tutorial) tutorial.ShowAgain(); else if(Tutorial.I) Tutorial.I.ShowAgain(); });
   // p217 controls column: scheme selector + sensitivity/size/opacity/mirror/calibrate
   Bootstrap.Txt(panel.transform,"🎮 التحكم",32,new Vector2(.5f,1),new Vector2(255,-118),Bootstrap.BrandCream);
   string[] schemeNames={"أزرار","دريكسيون","عصاية","ميل"};
   for(int i=0;i<4;i++){ int sc=i;
     schemeBtns[i]=Bootstrap.Btn(panel.transform,schemeNames[i],new Vector2(.5f,1),
       new Vector2(255+(i%2==0?115f:-115f),-172-(i/2)*72f),new Vector2(210,60),Bootstrap.BrandNavySoft);
     schemeBtns[i].gameObject.name="SchemeBtn"+i;
     schemeBtns[i].onClick.AddListener(()=>{ TouchControls.Scheme=sc; RefreshControls();
       if(AudioManager.I)AudioManager.I.Click(); }); }
   steerLabel=RowLabel(-330,255);
   steerSlider=MakeSlider(-368,.4f,2f,v=>{TouchControls.SteerSensitivity=v;RefreshControls();},255);
   steerSlider.gameObject.name="SteerSensSlider";
   sizeLabel=RowLabel(-414,255);
   sizeSlider=MakeSlider(-452,.8f,1.3f,v=>{TouchControls.ButtonSize=v;RefreshControls();},255);
   sizeSlider.gameObject.name="ButtonSizeSlider";
   opacityLabel=RowLabel(-498,255);
   opacitySlider=MakeSlider(-536,.35f,1f,v=>{TouchControls.ButtonOpacity=v;RefreshControls();},255);
   opacitySlider.gameObject.name="ButtonOpacitySlider";
   mirrorBtn=Bootstrap.Btn(panel.transform,"",new Vector2(.5f,1),new Vector2(370,-602),new Vector2(210,60),Bootstrap.BrandNavySoft);
   mirrorBtn.gameObject.name="MirrorBtn";
   mirrorBtn.onClick.AddListener(()=>{TouchControls.MirrorLayout=!TouchControls.MirrorLayout;RefreshControls();
     if(AudioManager.I)AudioManager.I.Click();});
   calibBtn=Bootstrap.Btn(panel.transform,"معايرة الميل",new Vector2(.5f,1),new Vector2(140,-602),new Vector2(210,60),Bootstrap.BrandNavySoft);
   calibBtn.gameObject.name="CalibrateTiltBtn";
   calibBtn.onClick.AddListener(()=>{ if(TouchControls.I)TouchControls.I.CalibrateTilt(TouchControls.I.ReadAccelX());
     if(AudioManager.I)AudioManager.I.Click(); });
   var accessBtn=Bootstrap.Btn(panel.transform,"♿ إمكانية الوصول",new Vector2(.5f,1),new Vector2(0,-660),new Vector2(360,56),Bootstrap.BrandOrange);
   accessBtn.gameObject.name="AccessBtn";
   accessBtn.onClick.AddListener(()=>{ if(AudioManager.I)AudioManager.I.Click(); OpenAccess(); });
   BuildAccess(root);
   panel.SetActive(false);
  }
  // p225 accessibility page: every toggle/slider applies live + persists.
  void BuildAccess(Transform root){
   accessPanel=new GameObject("AccessPanel"); accessPanel.transform.SetParent(root,false);
   var rt=accessPanel.AddComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
   rt.sizeDelta=new Vector2(1020,700); rt.anchoredPosition=Vector2.zero;
   var img=accessPanel.AddComponent<Image>(); img.sprite=Bootstrap.RoundedSprite; img.type=Image.Type.Sliced;
   img.color=Bootstrap.BrandNavy; Bootstrap.PanelOutline(accessPanel); Bootstrap.AccentStrip(accessPanel.transform,8f);
   Bootstrap.ArtBanner(accessPanel.transform,"menu-hero-banner",new Vector2(.5f,1),new Vector2(0,-44),new Vector2(1020,88),.85f);
   var title=Bootstrap.Txt(accessPanel.transform,"♿ إمكانية الوصول",42,new Vector2(.5f,1),new Vector2(0,-46),Bootstrap.BrandCream);
   Bootstrap.Heading(title);
   (string,System.Func<bool>,System.Action<bool>)[] toggles={
    ("🎨 ألوان عمى الألوان",()=>SaveSystem.Data.colorblindSafe,v=>SaveSystem.Data.colorblindSafe=v),
    ("📳 تقليل الاهتزاز",()=>SaveSystem.Data.reduceShake,v=>SaveSystem.Data.reduceShake=v),
    ("✨ تقليل الوميض",()=>SaveSystem.Data.reduceFlashing,v=>SaveSystem.Data.reduceFlashing=v),
    ("💬 ترجمة الأصوات",()=>SaveSystem.Data.soundSubtitles,v=>{SaveSystem.Data.soundSubtitles=v;
       if(v) Accessibility.Subtitle("💬 ترجمة الأصوات شغالة");}),
    ("✋ وضع اليد الشمال",()=>SaveSystem.Data.leftHand,v=>{SaveSystem.Data.leftHand=v; TouchControls.MirrorLayout=v;}),
    ("🚀 تسارع تلقائي",()=>SaveSystem.Data.autoAccelerate,v=>SaveSystem.Data.autoAccelerate=v),
    ("🔤 نص كبير زيادة",()=>SaveSystem.Data.bigText,v=>{float o=Accessibility.TextScale; SaveSystem.Data.bigText=v;
       Accessibility.RescaleTexts(root,o,Accessibility.TextScale);}),
   };
   for(int i=0;i<toggles.Length;i++){ var (label,get,set)=toggles[i];
     float x=i%2==0?255f:-255f, y=-150f-(i/2)*84f;
     var b=Bootstrap.Btn(accessPanel.transform,label,new Vector2(.5f,1),new Vector2(x,y),new Vector2(450,68),Bootstrap.BrandNavySoft);
     b.gameObject.name="AccessToggle"+i;
     accessToggles.Add((b,get));
     b.onClick.AddListener(()=>{ set(!get()); SaveSystem.Save(); RefreshAccess();
       if(AudioManager.I)AudioManager.I.Click(); }); }
   textLabel=Bootstrap.Txt(accessPanel.transform,"",27,new Vector2(.5f,1),new Vector2(255,-500),Color.white);
   assistLabel=Bootstrap.Txt(accessPanel.transform,"",27,new Vector2(.5f,1),new Vector2(-255,-500),Color.white);
   // sliders reuse panel-parented builder by temporarily swapping panel ref
   var mainPanel=panel; panel=accessPanel;
   textSlider=MakeSlider(-540,0.85f,1.4f,v=>{ float o=Accessibility.TextScale;
     SaveSystem.Data.uiScale=v; Accessibility.RescaleTexts(root,o,Accessibility.TextScale);
     RefreshAccess(); },255);
   textSlider.gameObject.name="TextSizeSlider";
   assistSlider=MakeSlider(-540,0f,1f,v=>{ SaveSystem.Data.steeringAssist=v; RefreshAccess(); },-255);
   assistSlider.gameObject.name="SteeringAssistSlider";
   panel=mainPanel;
   var back=Bootstrap.Btn(accessPanel.transform,"رجوع ▶",new Vector2(.5f,1),new Vector2(0,-640),new Vector2(300,62),Bootstrap.BrandOrange);
   back.gameObject.name="AccessBackBtn";
   back.onClick.AddListener(()=>{ if(AudioManager.I)AudioManager.I.Click(); CloseAccess(); if(panel)panel.SetActive(true); });
   accessPanel.SetActive(false);
  }
  void RefreshAccess(){
   foreach(var (b,get) in accessToggles) if(b)
     b.GetComponent<Image>().color=get()?Bootstrap.BrandOrange:Bootstrap.BrandNavySoft;
   if(textLabel) textLabel.text=ArabicShaper.Shape($"حجم النص {Mathf.RoundToInt(Accessibility.TextScale*100)}%");
   if(assistLabel) assistLabel.text=ArabicShaper.Shape($"مساعدة التوجيه {Mathf.RoundToInt(SaveSystem.Data.steeringAssist*100)}%");
  }
  public void OpenAccess(){ if(!accessPanel) return;
   if(textSlider) textSlider.SetValueWithoutNotify(SaveSystem.Data.uiScale);
   if(assistSlider) assistSlider.SetValueWithoutNotify(SaveSystem.Data.steeringAssist);
   RefreshAccess(); HUD.FitPanel(accessPanel); if(panel)panel.SetActive(false); accessPanel.SetActive(true); }
  public void CloseAccess(){ if(accessPanel) accessPanel.SetActive(false); SaveSystem.Save(); } // p225 back btn reopens main below
  Text RowLabel(float y,float x=-255)=>Bootstrap.Txt(panel.transform,"",27,new Vector2(.5f,1),new Vector2(x,y),Color.white);
  // RTL slider (fills right-to-left) mirroring the default Unity slider hierarchy.
  Slider MakeSlider(float y,float min,float max,System.Action<float> onChange,float x=-255){
   var go=new GameObject("Slider"); go.transform.SetParent(panel.transform,false);
   var rt=go.AddComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=new Vector2(.5f,1);
   rt.anchoredPosition=new Vector2(Loc.English?-x:x,y); rt.sizeDelta=new Vector2(420,38); // p226 LTR flip
   var bg=new GameObject("Background"); bg.transform.SetParent(go.transform,false);
   var brt=bg.AddComponent<RectTransform>(); brt.anchorMin=Vector2.zero; brt.anchorMax=Vector2.one;
   brt.offsetMin=brt.offsetMax=Vector2.zero;
   var bgimg=bg.AddComponent<Image>(); bgimg.sprite=Bootstrap.RoundedSprite; bgimg.type=Image.Type.Sliced; bgimg.color=new Color(1f,.96f,.88f,.18f); // p199
   var fillArea=new GameObject("Fill Area"); fillArea.transform.SetParent(go.transform,false);
   var fart=fillArea.AddComponent<RectTransform>(); fart.anchorMin=new Vector2(0,.25f); fart.anchorMax=new Vector2(1,.75f);
   fart.offsetMin=new Vector2(5,0); fart.offsetMax=new Vector2(-15,0);
   var fill=new GameObject("Fill"); fill.transform.SetParent(fillArea.transform,false);
   var frt=fill.AddComponent<RectTransform>(); frt.anchorMin=Vector2.zero; frt.anchorMax=new Vector2(0,1);
   frt.offsetMin=Vector2.zero; frt.offsetMax=new Vector2(10,0);
   var fimg=fill.AddComponent<Image>(); fimg.sprite=Bootstrap.RoundedSprite; fimg.type=Image.Type.Sliced; fimg.color=Bootstrap.BrandOrange; // p199
   var handleArea=new GameObject("Handle Slide Area"); handleArea.transform.SetParent(go.transform,false);
   var hart=handleArea.AddComponent<RectTransform>(); hart.anchorMin=Vector2.zero; hart.anchorMax=Vector2.one;
   hart.offsetMin=new Vector2(10,0); hart.offsetMax=new Vector2(-10,0);
   var handle=new GameObject("Handle"); handle.transform.SetParent(handleArea.transform,false);
   var hrt=handle.AddComponent<RectTransform>(); hrt.anchorMin=Vector2.zero; hrt.anchorMax=new Vector2(0,1);
   hrt.sizeDelta=new Vector2(26,0); hrt.anchoredPosition=Vector2.zero;
   var himg=handle.AddComponent<Image>(); himg.sprite=Bootstrap.CircleSprite; himg.color=Bootstrap.BrandCream; // p199
   var s=go.AddComponent<Slider>(); s.direction=Loc.English?Slider.Direction.LeftToRight:Slider.Direction.RightToLeft; // p226
   s.minValue=min; s.maxValue=max; s.fillRect=frt; s.handleRect=hrt; s.targetGraphic=himg;
   s.onValueChanged.AddListener(v=>onChange(v));
   return s;
  }
  void RefreshLabels(){ if(panel)HUD.FitPanel(panel); var d=SaveSystem.Data;
   if(musicLabel) musicLabel.text=ArabicShaper.Shape($"الموسيقى {Mathf.RoundToInt(d.musicVolume*100)}%");
   if(sfxLabel) sfxLabel.text=ArabicShaper.Shape($"المؤثرات الصوتية {Mathf.RoundToInt(d.sfxVolume*100)}%");
   if(sensLabel) sensLabel.text=ArabicShaper.Shape($"حساسية الكاميرا {Mathf.RoundToInt(d.sensitivity*100)}%");
  }
  void RefreshControls(){
   for(int i=0;i<4;i++) if(schemeBtns[i]) schemeBtns[i].GetComponent<Image>().color=
     i==TouchControls.Scheme?Bootstrap.BrandOrange:Bootstrap.BrandNavySoft;
   if(steerLabel)steerLabel.text=ArabicShaper.Shape($"حساسية التوجيه {Mathf.RoundToInt(TouchControls.SteerSensitivity*100)}%");
   if(sizeLabel)sizeLabel.text=ArabicShaper.Shape($"حجم الأزرار {Mathf.RoundToInt(TouchControls.ButtonSize*100)}%");
   if(opacityLabel)opacityLabel.text=ArabicShaper.Shape($"شفافية الأزرار {Mathf.RoundToInt(TouchControls.ButtonOpacity*100)}%");
   if(mirrorBtn){var t=mirrorBtn.GetComponentInChildren<Text>();
     if(t)t.text=ArabicShaper.Shape(TouchControls.MirrorLayout?"التخطيط: معكوس":"التخطيط: عادي");} }
  void RefreshQuality(){ int q=Mathf.Clamp(SaveSystem.Data.graphicsQuality,0,2);
   for(int i=0;i<3;i++) if(qualityBtns[i]) qualityBtns[i].GetComponent<Image>().color=
     i==q?Bootstrap.BrandOrange:Bootstrap.BrandNavySoft; // p199 selected = orange
  }
  public void SetQuality(int q){
   q=Mathf.Clamp(q,0,2);
   if(PerformanceManager.I) PerformanceManager.I.ApplyQuality((GraphicsQuality)q);
   else SaveSystem.Data.graphicsQuality=q;
   RefreshQuality(); SaveSystem.Save();
  }
  public void Toggle(){ if(PanelActive) Close(); else Open(); }
  public void Open(){ if(panel==null) return; SaveSystem.EnsureLoaded(); var d=SaveSystem.Data;
   musicSlider.SetValueWithoutNotify(d.musicVolume);
   sfxSlider.SetValueWithoutNotify(d.sfxVolume);
   sensSlider.SetValueWithoutNotify(d.sensitivity);
   RefreshLabels(); RefreshQuality();
   if(steerSlider)steerSlider.SetValueWithoutNotify(TouchControls.SteerSensitivity);
   if(sizeSlider)sizeSlider.SetValueWithoutNotify(TouchControls.ButtonSize);
   if(opacitySlider)opacitySlider.SetValueWithoutNotify(TouchControls.ButtonOpacity);
   RefreshControls();
   HUD.FitPanel(panel); // portrait phones: shrink to fit
   panel.SetActive(true);
   if(backdrop){ backdrop.SetActive(true); panel.transform.SetAsLastSibling(); // p235 dim from frame one
     backdrop.transform.SetSiblingIndex(Mathf.Max(0,backdrop.transform.parent.childCount-2)); }
   if(GameManager.I) GameManager.I.PushPause(this); else Time.timeScale=0f;
  }
  public void Close(){ if(panel) panel.SetActive(false); if(backdrop) backdrop.SetActive(false); CloseAccess(); SaveSystem.Save(); // p235
   if(GameManager.I) GameManager.I.PopPause(this); else Time.timeScale=1f;
  }
 }
}
