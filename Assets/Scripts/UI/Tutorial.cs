using UnityEngine; using UnityEngine.UI; using OjolEgypt.Core; using OjolEgypt.Systems;
namespace OjolEgypt.UI {
 // First-run step-by-step Arabic hints. Shows once (SaveSystem.Data.tutorialDone),
 // dismissible any time via «تخطي», replayable from Settings («إعادة شرح البداية»).
 // Non-blocking card: the game keeps running behind it, player taps «التالي».
 public class Tutorial : MonoBehaviour {
  public static Tutorial I { get; private set; }
  GameObject panel; Text titleText, bodyText, progressText; Button nextBtn;
  int step;
  public bool PanelActive=>panel!=null&&panel.activeSelf;
  public int StepIndex=>step;
  public int StepCount=>Steps.Length;
  static readonly (string title,string body)[] Steps={
   ("أهلاً بيك يا كابتن! 🛵","إنت سواق توصيل في مدينة مصرية. وصّل الطلبات، اكسب فلوس، وطوّر الموتوسيكل بتاعك لحد ما تبقى أحسن كابتن في المنطقة."),
   ("افتح الموبايل 📱","دوس زرار «طلبات» فوق على اليمين، هتلاقي طلبات قريبة. شوف الأجر والصافي التقريبي قبل ما تقبل، واختار اللي يناسبك."),
   ("استلم الطلب 📦","امشِ ورا العلامة الصفرا على الخريطة المصغرة لحد ما توصل لمحل الاستلام، واستنى ثواني لحد ما الطلب يجهز معاك."),
   ("وصّل للزبون 🏠","بعد الاستلام العلامة هتوديك لبيت الزبون. وصّل قبل ما الوقت يخلص عشان تقييمك يفضل عالي وتاخد الأجر كامل."),
   ("السواقة والتحكم 🎮","بنزين وفرامل ورجوع وفرامل يد وحصان على الشاشة، أو WASD والمسافة للفرامل وShift لفرامل اليد وR للحصان. زرار 🕹️ بيبدّل بين العصاية وأزرار التوجيه، و🎥 بيغيّر الكاميرا (قريبة/بعيدة/منظور السواق/سينمائية/من فوق). دوس «انزل/اركب» أو F عشان تنزل تمشي وتدخل المحلات، ومسافة للنط وE للتفاعل."),
   ("خلي بالك ⚠️","راقب البنزين وحالة الموتوسيكل فوق على الشمال، ومتخبطش في العربيات والناس. الشرطة بتراقب السرعة والإشارات!"),
   ("كبّر شغلك ⭐","كل طلب بيكسبك فلوس وخبرة. طوّر الموتوسيكل والبيت واللبس، وخلّص مهام وإنجازات عشان توصل لمستويات أعلى. يلا بينا!"),
  };
  void Awake(){ I=this; }
  void OnDestroy(){ if(I==this) I=null; }
  // p209: no auto-show at boot -- MainMenu.Play() calls
  // BeginIfFirstRun() so the card never hides behind loading/menu.
  void Start(){ SaveSystem.EnsureLoaded(); }
  public void Build(Transform root){
   panel=new GameObject("TutorialPanel"); panel.transform.SetParent(root,false);
   var rt=panel.AddComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
   rt.sizeDelta=new Vector2(680,380); rt.anchoredPosition=new Vector2(0,30);
   var pimg=panel.AddComponent<Image>(); pimg.sprite=Bootstrap.RoundedSprite; // p209 brand card
   pimg.type=Image.Type.Sliced; pimg.color=Bootstrap.BrandNavy;
   Bootstrap.PanelOutline(panel); Bootstrap.AccentStrip(panel.transform,8f);
   Bootstrap.ArtBanner(panel.transform,"menu-hero-banner",new Vector2(.5f,1),new Vector2(0,-52),new Vector2(680,104),.9f); // p218
   titleText=Bootstrap.Txt(panel.transform,"",36,new Vector2(.5f,1),new Vector2(0,-55),Bootstrap.BrandCream); Bootstrap.Heading(titleText);
   bodyText=Bootstrap.Txt(panel.transform,"",27,new Vector2(.5f,.5f),new Vector2(0,25),Color.white);
   bodyText.horizontalOverflow=HorizontalWrapMode.Wrap; bodyText.verticalOverflow=VerticalWrapMode.Truncate /*p235 best-fit shrinks, never spills*/;
   bodyText.rectTransform.sizeDelta=new Vector2(600,190);
   progressText=Bootstrap.Txt(panel.transform,"",22,new Vector2(.5f,0),new Vector2(0,95),new Color(.75f,.8f,.9f));
   nextBtn=Bootstrap.Btn(panel.transform,"التالي ▶",new Vector2(.5f,0),new Vector2(-140,42),new Vector2(240,64),Bootstrap.BrandOrange);
   nextBtn.onClick.AddListener(()=>{ if(AudioManager.I) AudioManager.I.Click(); Next(); });
   var skipBtn=Bootstrap.Btn(panel.transform,"تخطي ✕",new Vector2(.5f,0),new Vector2(140,42),new Vector2(240,64),Bootstrap.BrandNavySoft);
   skipBtn.onClick.AddListener(()=>{ if(AudioManager.I) AudioManager.I.Click(); Skip(); });
   panel.SetActive(false);
  }
  public void BeginIfFirstRun(){ if(!SaveSystem.Data.tutorialDone) Show(0); }
  public void ShowAgain()=>Show(0); // from Settings; finishing again just re-saves the flag
  void Show(int s){ if(panel==null) return; step=Mathf.Clamp(s,0,Steps.Length-1); HUD.FitPanel(panel); panel.SetActive(true); Refresh(); }
  void Refresh(){
   titleText.text=ArabicShaper.Shape(Steps[step].title);
   bodyText.text=ArabicShaper.Shape(Steps[step].body);
   progressText.text=ArabicShaper.Shape($"خطوة {step+1} من {Steps.Length}");
   var lbl=nextBtn.GetComponentInChildren<Text>();
   if(lbl) lbl.text=ArabicShaper.Shape(step>=Steps.Length-1?"يلا نبدأ! ✓":"التالي ▶");
  }
  public void Next(){ if(step>=Steps.Length-1) Finish(); else { step++; Refresh(); } }
  public void Skip()=>Finish();
  void Finish(){
   SaveSystem.Data.tutorialDone=true; SaveSystem.Save();
   if(panel) panel.SetActive(false);
   if(FirstJobGuide.I) FirstJobGuide.I.RefreshNow(); // p244 guide returns same frame
  }
 }
}
