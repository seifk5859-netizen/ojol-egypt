using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Jobs; using OjolEgypt.Player;
using OjolEgypt.Vehicle;
namespace OjolEgypt.UI {
 // p238: attached to modal panels; OnEnable fires same-frame on open,
 // hiding the centre banner stack before any screenshot/next frame.
 public class ModalIsolation238 : MonoBehaviour {
  void OnEnable(){ foreach(var n in new[]{"HudJobCard","HudGuide","HudEventBanner",
      "HudStatusCard","Minimap","MenuToggleBtn","PhoneBtn","WantedPill","ToastPanel","CameraBtn","HornBtn","LookBackBtn","MountBtn"}) // p240 same-frame full isolation
    { var g=HUD.FindDeep(transform.root,n); if(g) g.SetActive(false); }
   OjolEgypt.Systems.TouchControls.SetModalSuppressed240(true);
   foreach(var t in transform.root.GetComponentsInChildren<Transform>(true))
     if(t.name.StartsWith("HudPill_")) t.gameObject.SetActive(false); }
  void OnDisable(){ // p240 restore always-on clusters same-frame on close
   OjolEgypt.Systems.TouchControls.SetModalSuppressed240(false);
   foreach(var n in new[]{"HudStatusCard","Minimap","MenuToggleBtn","PhoneBtn","CameraBtn","HornBtn","LookBackBtn","MountBtn"})
    { var g=HUD.FindDeep(transform.root,n); if(g) g.SetActive(true); }
   foreach(var t in transform.root.GetComponentsInChildren<Transform>(true))
     if(t.name.StartsWith("HudPill_")&&t.name.Contains("Money")) t.gameObject.SetActive(true); }
 }
 // Phase 16C HUD cleanup (phase15-hud.png was still cluttered):
 // Root cause of the huge menu button in that shot: RelayoutExternal
 // used GameObject.Find("MenuDrawer") while the drawer is INACTIVE, so
 // Find never returned it and the relayout never ran — the toggle kept
 // Bootstrap's 72x138 size. All external widgets are now found by
 // searching the canvas hierarchy including inactive objects.
 // Layout is now responsive: ApplyLayout() runs whenever the effective
 // canvas size changes. Landscape (1280x720 ref): status card top-left,
 // minimap + compact menu pill under it, objective card top-centre,
 // money/phone top-right, camera/horn/lights as ONE row under the
 // phone (TouchControls), guidance pill under the objective, toast /
 // camera pill stacked clear of the mount row, speed over the touch
 // cluster. Portrait-ish (effective width < 920, e.g. ~532 on a tall
 // phone): status+money share the top row, objective goes full-width
 // under them, minimap/menu down the left, utility row on the right,
 // mount row above the joystick — nothing overlaps in either mode.
 // Guidance pill: rotating arrow + stage word + distance + ETA, amber
 // for pickup / green for dropoff (pill tint, arrow, job line, minimap
 // marker and 3D beam all agree). Arabic shaping unchanged.
 // Phase 19C declutter (phase18-avenue-hud.png: pedals/joystick huge,
 // quest line spilled past the objective card, utility labels clipped,
 // camera pill sat on the bike): status/objective/money/phone cards all
 // shrunk, quest line truncated to fit, bottom stack lowered (mount
 // 10..50, camera 56..88, toast 94..142), speed pill follows the smaller
 // touch cluster, job line now states pay AND estimated net.
 // Phase 20 declutter (phase19 shot: top still crowded, quest line
 // competing with the job line, bottom a row of small pills): status
 // card 170x100 -> 148x92, objective 520 -> <=460 wide with the job
 // line at 17px and the quest line ONE short source (story OR daily,
 // <=28 chars, 12px) instead of story+daily joined; money/phone
 // narrowed to 148; drawer grown to 220x448 to take the lights +
 // joystick-toggle buttons TouchControls now parks in it (camera/horn
 // stay out, they are used while riding); speed pill raised clear of
 // the bigger pedals/secondary row. Minimap keeps its own layout
 // (Minimap.cs, 84px under the status card, menu pill beside it).
 // Phase 17 declutter (phase16-hud.png: camera pill sat ON the bottom
 // mount row, menu pill touched the status card/minimap, quest line +
 // 0 km/h pill were permanent noise): bottom stack re-spaced with real
 // gaps (mount 12..56, camera 88..120, toast 132..180 landscape),
 // menu/minimap dropped 8px clear of the status card, quest line hides
 // while a job is active and the objective card + guidance/surge stack
 // shrink up with it, speed pill hides at a standstill, panels a touch
 // more translucent. Guidance banner is now the full next step from
 // JobSystem.GuidanceText (icon+verb+place+distance+ETA, waiting
 // countdown, arrival wording) on a wider pill; ETA speed is smoothed
 // so the estimate does not jump with every throttle blip.
 // Phase 27 declutter (phase26-hud): objective card 460 -> 400 wide
 // with darker panel + wider text insets so the quest line no longer
 // crowds the status/money cards; guide/surge pills narrowed to match;
 // all top corners share a 14px margin; menu pill moved right/down
 // clear of the minimap (landscape x130..202 vs map x14..110, portrait
 // below the map) and the drawer opens below the minimap.
 public class HUD : MonoBehaviour {
  public Text moneyText, ratingText, speedText, clockText, jobText, fuelText;
  public Text camText, surgeText, questText;
  public GameObject toastPanel; public Text toastLabel;
  public Slider fuelBar, staminaBar, bikeBar;
  public MotorbikeController bike; public JobSystem jobs;
  public PlayerController player;
  float timer, reviewTimer, camHideAt;
  string lastCamLabel;
  GameObject reviewPanel, camPill, speedPill, surgePill, guidePill;
  GameObject eventPill; Text eventText; // p204 daily-event banner
  // p212 camera leap overlays: cinematic letterbox, cockpit dash (hood/FP),
  // look-back pill, top-down compass. Built once, toggled by camera mode.
  GameObject letterTop, letterBottom, cockpitDash, lookBackPill, topCompass;
  Text cockpitText, compassText;
  GameObject statusCard, jobCard, moneyPill;
  Text reviewTitle, reviewBody, guideArrow, guideDist;
  Text[] barIcons=new Text[3];
  Transform root;
  bool laidOut, portrait, questShown=true, externPlaced;
  public bool ModalOpen238{get;private set;} // p238 centre stack yields to panels
  float modalScanT; GameObject[] modalPanels238;
  int externTries; // cap the late-widget relayout attempts
  float etaSpeedSm; // smoothed speed feeding the ETA (no jumping estimate)
  Vector2 lastCanvas=Vector2.zero;
  float surgeYJob=-152f, surgeYFree=-106f;
  string questRaw, questShaped;
  Job reviewJob; Button[] replyBtns; // phase 12 rating dialogue
  Image fuelFill, staminaFill, bikeFill, guideBg;

  static readonly Color Panel=new Color(0.05f,0.09f,0.19f,0.90f); // p199 brand navy
  static readonly Color JobPanel=new Color(0.05f,0.09f,0.19f,0.92f); // p199 brand navy objective
  static readonly Color SurgePanel=new Color(0.96f,0.45f,0.08f,0.94f); // p199 brand orange surge
  static readonly Color PickupCol=new Color(1f,.75f,.2f);
  static readonly Color DropCol=new Color(.45f,1f,.55f);

  // Effective canvas size in UI units, mirroring Bootstrap's scaler
  // (ScaleWithScreenSize, ref 1280x720, matchWidthOrHeight 0.65; read
  // from the live scaler so the big-text option stays consistent).
  internal static Vector2 CanvasSize(Transform any){
    // p222: the live canvas rect IS the effective size in UI units
    // (overlay or world-space); Screen math disagreed in portrait /
    // split-screen and FitPanel let panels spill off both sides.
    // p236: panels carry a nested override-sorting canvas whose rect
    // is the panel itself; the effective screen size is the ROOT canvas.
    Canvas cv=null;
    if(any) foreach(var c in any.GetComponentsInParent<Canvas>()) cv=c;
    if(cv){ var crt=cv.GetComponent<RectTransform>();
      if(crt&&crt.rect.width>10f&&crt.rect.height>10f)
        return new Vector2(crt.rect.width,crt.rect.height); }
    Vector2 refRes=new Vector2(1280f,720f); float match=0.65f;
    var scaler=any?any.GetComponentInParent<CanvasScaler>():null;
    if(scaler){ refRes=scaler.referenceResolution;
                match=scaler.matchWidthOrHeight; }
    if(Screen.width<=0||Screen.height<=0) return refRes;
    float scale=Mathf.Pow(Screen.width/refRes.x,1f-match)*
                Mathf.Pow(Screen.height/refRes.y,match);
    return new Vector2(Screen.width/scale,Screen.height/scale); }
  internal static bool IsPortrait(Transform any)=>CanvasSize(any).x<920f;
  // Shrink a fixed-size centred panel to fit the current canvas
  // (portrait phones): settings/profile/saves/tutorial/review.
  // p232: panels refit themselves on rotation/resize/text-scale instead
  // of only when their Open() remembered to call FitPanel.
  public class ResponsivePanel : MonoBehaviour {
    Vector2 last;
    void OnEnable(){ FitPanel(gameObject); }
    void Update(){ Vector2 s=CanvasSize(transform);
      if((s-last).sqrMagnitude>4f){ last=s; FitPanel(gameObject); } }
  }
  public static void FitPanel(GameObject panel){
    if(!panel) return;
    if(!panel.GetComponent<ResponsivePanel>()) panel.AddComponent<ResponsivePanel>();
    var rt=panel.GetComponent<RectTransform>(); if(!rt) return;
    Vector2 s=CanvasSize(panel.transform);
    float k=Mathf.Min(1f,Mathf.Min((s.x-16f)/Mathf.Max(1f,rt.sizeDelta.x),
                                   (s.y-16f)/Mathf.Max(1f,rt.sizeDelta.y)));
    rt.localScale=Vector3.one*Mathf.Clamp(k,0.3f,1f); }
  // safe-area insets in canvas units (notch / rounded corners /
  // gesture bar), capped so a weird safe area cannot wreck layout
  internal static Vector4 SafeInsets(){ // x=left y=bottom z=right w=top
    if(Screen.width<=0||Screen.height<=0) return Vector4.zero;
    Rect sa=Screen.safeArea;
    float scale=Mathf.Pow(Screen.width/1280f,0.35f)*
                Mathf.Pow(Screen.height/720f,0.65f);
    if(scale<=0f) scale=1f;
    return new Vector4(
      Mathf.Clamp(sa.xMin/scale,0f,72f),
      Mathf.Clamp(sa.yMin/scale,0f,48f),
      Mathf.Clamp((Screen.width-sa.xMax)/scale,0f,72f),
      Mathf.Clamp((Screen.height-sa.yMax)/scale,0f,48f)); }
  static Vector2 SafePos(Vector2 anchor,Vector2 pos){
    Vector4 i=SafeInsets();
    if(anchor.x<0.5f) pos.x+=i.x; else if(anchor.x>0.5f) pos.x-=i.z;
    if(anchor.y<0.5f) pos.y+=i.y; else if(anchor.y>0.5f) pos.y-=i.w;
    return pos; }
  // Find a canvas widget by name INCLUDING inactive ones (the drawer
  // starts inactive; GameObject.Find cannot see it — phase15 bug).
  internal static GameObject FindDeep(Transform root,string name){
    if(!root) return null;
    foreach(var t in root.GetComponentsInChildren<Transform>(true))
      if(t.name==name) return t.gameObject;
    return null; }
  bool ScanModal238(){ // p238: any modal panel open -> hide centre banner stack
    // p244: dialogue/photo/tutorial report themselves directly --
    // name search missed them (panels built outside HUD subtree).
    if(OjolEgypt.Systems.StoryDialogue.I&&OjolEgypt.Systems.StoryDialogue.I.PanelActive||OjolEgypt.Systems.StoryDialogue.I.IntroActive) return true;
    if(OjolEgypt.Systems.PhotoMode.I&&OjolEgypt.Systems.PhotoMode.I.PanelActive) return true;
    if(Tutorial.I&&Tutorial.I.PanelActive) return true;
    if(OjolEgypt.Systems.FootballPitch.I&&OjolEgypt.Systems.FootballPitch.I.Mode!="idle") return true; // p254 match banners yield
    if(OjolEgypt.Systems.MicrobusMode.I&&OjolEgypt.Systems.MicrobusMode.I.Driving) return true; // p256 bus banners yield
    if(modalPanels238==null){ var l=new System.Collections.Generic.List<GameObject>();
      var names244=new System.Collections.Generic.HashSet<string>{"ProgressPanel","ChallengePanel","GaragePanel",
          "ProfilePanel","PhonePanel","SettingsPanel","AccessPanel",
          "CustomizationPanel","HomeEditPanel","SaveSlotsPanel","StoryPanel",
          "TutorialPanel","ChapterCard","MicrobusPanel","PhotoBar","CustomerReview"};
      // p244: collect EVERY match -- a duplicate inactive StoryPanel/
      // PhotoBar shadowed the live one in FindDeep, so dialogue/photo
      // never isolated. Panels are canvas siblings of HUD root.
      foreach(var t in transform.root.GetComponentsInChildren<Transform>(true))
        if(names244.Contains(t.name)) l.Add(t.gameObject);
      if(l.Count>=15) modalPanels238=l.ToArray(); else { foreach(var g in l) if(g&&g.activeInHierarchy) return true; return false; } }
    foreach(var g in modalPanels238) if(g&&g.activeInHierarchy) return true;
    return false; }
  static void Place(RectTransform rt,Vector2 anchor,Vector2 pos,Vector2 size){
    if(!rt) return;
    rt.anchorMin=rt.anchorMax=anchor; rt.pivot=new Vector2(.5f,.5f);
    rt.anchoredPosition=SafePos(anchor,pos); rt.sizeDelta=size; }

  static GameObject MakePanel(Transform parent,string name,Vector2 anchor,
                              Vector2 pos,Vector2 size,Color color,
                              bool safe=true){
    var go=new GameObject(name);
    go.transform.SetParent(parent,false);
    var rt=go.AddComponent<RectTransform>();
    rt.anchorMin=rt.anchorMax=anchor;
    rt.anchoredPosition=safe?SafePos(anchor,pos):pos; rt.sizeDelta=size;
    var img=go.AddComponent<Image>();
    img.sprite=Bootstrap.RoundedSprite; img.type=Image.Type.Sliced;
    img.color=color; img.raycastTarget=false;
    Bootstrap.PanelOutline(go);
    if(size.y>=34f&&size.x>=110f) Bootstrap.AccentStrip(go.transform,4f);
    return go; }
  static void PlaceText(Text t,Transform parent,Vector2 anchor,Vector2 pos,
                        Vector2 size,int font,Color color,int minFont=0){
    if(!t) return;
    t.transform.SetParent(parent,false);
    var rt=t.rectTransform;
    rt.anchorMin=rt.anchorMax=anchor; rt.pivot=new Vector2(.5f,.5f);
    rt.anchoredPosition=pos;
    // p235: UI font line-height is 2.218x font size; a rect shorter
    // than that + Truncate hides the whole label when best-fit min
    // cannot shrink enough (empty objective bar, missing rating/clock
    // in phase235-hud). Rect taller than the pill is fine: no mask,
    // glyphs stay centred in the pill.
    rt.sizeDelta=new Vector2(size.x,Mathf.Max(size.y,font*2.3f));
    t.fontSize=font; t.color=color; t.alignment=TextAnchor.MiddleCenter;
    t.horizontalOverflow=HorizontalWrapMode.Wrap;
    // p235: Overflow wrapped money/speed to 2 lines spilling over the
    // Jobs/Handbrake buttons (phase234-phone/filter). Every PlaceText
    // label is single-line: Truncate+best-fit always, shrink to fit.
    t.verticalOverflow=VerticalWrapMode.Truncate;
    t.resizeTextForBestFit=true;
    t.resizeTextMinSize=minFont>0?Mathf.Min(minFont,Mathf.Max(8,font/2)):Mathf.Max(8,font*55/100); // p235 min must fit rect height
    t.resizeTextMaxSize=font;
    t.raycastTarget=false; }
  static GameObject Pill(Text t,Vector2 anchor,Vector2 pos,Vector2 size,
                         int font,Color color){
    if(!t) return null;
    var pill=MakePanel(t.transform.parent,"HudPill_"+t.name,anchor,pos,size,Panel);
    PlaceText(t,pill.transform,new Vector2(.5f,.5f),Vector2.zero,
              new Vector2(size.x-16f,size.y-4f),font,color);
    pill.transform.SetAsLastSibling();
    pill.SetActive(t.gameObject.activeSelf);
    return pill; }
  static void PlaceBar(Slider bar,Transform card,float y,Color fill,
                       out Image fillImg){
    fillImg=null; if(!bar) return;
    bar.transform.SetParent(card,false);
    var rt=bar.GetComponent<RectTransform>();
    rt.anchorMin=rt.anchorMax=new Vector2(.5f,1f);
    rt.anchoredPosition=new Vector2(-15f,y); // room for the icon on the right
    rt.sizeDelta=new Vector2(104f,9f);
    bar.direction=Slider.Direction.RightToLeft; // RTL: drains toward the left
    var bg=bar.GetComponent<Image>();
    if(bg){ bg.sprite=Bootstrap.RoundedSprite; bg.type=Image.Type.Sliced;
      bg.color=new Color(1f,.96f,.88f,0.20f); bg.raycastTarget=false; } // p199 cream track
    if(bar.fillRect){ fillImg=bar.fillRect.GetComponent<Image>();
      if(fillImg){ fillImg.sprite=Bootstrap.RoundedSprite;
        fillImg.type=Image.Type.Sliced;
        fillImg.color=fill; fillImg.raycastTarget=false; } }
    bar.interactable=false;
  }
  void Layout(){
    if(laidOut) return; laidOut=true;
    root=clockText?clockText.transform.parent:null;
    if(!root) return;
    // ---- top-left status card: clock / bars / rating, one panel ---------
    // Rows are spaced so the Arabic line-height of the rating label
    // clears the bike bar (phase15: they overlapped).
    // phase26: alpha .30 card washed out over bright sky (phase25-hud,
    // clock/bars/rating unreadable, icons clipped at the card edge).
    // Darker + wider card, rows re-spaced, icons fully inside.
    statusCard=MakePanel(root,"HudStatusCard",new Vector2(0f,1f),
                       new Vector2(94f,-83f),new Vector2(168f,112f),
                       new Color(0.05f,0.09f,0.19f,0.92f)); // p199 brand navy status
    PlaceText(clockText,statusCard.transform,new Vector2(.5f,1f),
              new Vector2(0f,-17f),new Vector2(152f,24f),15,Color.white,11);
    PlaceBar(fuelBar,statusCard.transform,-40f,new Color(.95f,.55f,.1f),out fuelFill);
    PlaceBar(staminaBar,statusCard.transform,-56f,new Color(.3f,.85f,.4f),out staminaFill);
    PlaceBar(bikeBar,statusCard.transform,-72f,new Color(.4f,.6f,1f),out bikeFill);
    string[] icons={"⛽","♥","🏍"}; // fuel / stamina / bike health
    Color[] iconColors={new Color(.95f,.55f,.1f),new Color(.95f,.45f,.55f),
                        new Color(.4f,.6f,1f)};
    for(int i=0;i<3;i++){
      barIcons[i]=Bootstrap.Txt(statusCard.transform,icons[i],13,
        new Vector2(.5f,1f),new Vector2(58f,-40f-i*16f),iconColors[i]);
      barIcons[i].rectTransform.sizeDelta=new Vector2(24f,22f);
      barIcons[i].raycastTarget=false;
    }
    PlaceText(ratingText,statusCard.transform,new Vector2(.5f,1f),
              new Vector2(0f,-94f),new Vector2(152f,22f),13,
              new Color(1f,.9f,.55f),11);
    // ---- objective card: job + quest, never overlapping -----------------
    jobCard=MakePanel(root,"HudJobCard",new Vector2(.5f,1f),
                          new Vector2(0f,-38f),new Vector2(460f,56f),JobPanel);
    // Wrap (not Overflow) so best-fit shrinks long lines to the card
    PlaceText(jobText,jobCard.transform,new Vector2(.5f,.5f),
              new Vector2(0f,10f),new Vector2(360f,26f),16,
              new Color(1f,.96f,.88f),minFont:12); // p199 cream job line
    if(questText) PlaceText(questText,jobCard.transform,new Vector2(.5f,.5f),
              new Vector2(0f,-15f),new Vector2(420f,18f),12,
              new Color(1f,.72f,.38f),minFont:9); // p199 orange quest
    // guidance pill under the card: arrow (right, RTL start) rotates
    // toward the target; stage + distance + ETA beside it
    guidePill=MakePanel(root,"HudGuide",new Vector2(.5f,1f),
                        new Vector2(0f,-112f),new Vector2(360f,44f),Panel);
    guideBg=guidePill.GetComponent<Image>();
    guideArrow=Bootstrap.Txt(guidePill.transform,"▲",22,new Vector2(.5f,.5f),
                             new Vector2(134f,0f),PickupCol);
    guideArrow.rectTransform.sizeDelta=new Vector2(36f,36f);
    guideArrow.raycastTarget=false;
    guideDist=Bootstrap.Txt(guidePill.transform,"",16,new Vector2(.5f,.5f),
                            new Vector2(-24f,0f),Color.white);
    guideDist.rectTransform.sizeDelta=new Vector2(300f,40f);
    guideDist.horizontalOverflow=HorizontalWrapMode.Wrap;
    guideDist.resizeTextForBestFit=true;
    guideDist.resizeTextMinSize=10; guideDist.resizeTextMaxSize=16;
    guideDist.raycastTarget=false;
    guidePill.SetActive(false);
    // surge only while live; Update stacks it under the guidance pill
    surgePill=Pill(surgeText,new Vector2(.5f,1f),new Vector2(0f,-98f),
         new Vector2(460f,34f),16,new Color(.05f,.09f,.19f)); // p199 navy on orange
    if(surgePill) surgePill.GetComponent<Image>()?.SetColor(SurgePanel);
    if(surgeText){ surgeText.horizontalOverflow=HorizontalWrapMode.Wrap;
      surgeText.resizeTextForBestFit=true;
      surgeText.resizeTextMinSize=11; surgeText.resizeTextMaxSize=16; }
    // p204 event banner: always-on pill under the surge slot, coloured
    // per event (green Ramadan / pink wedding / orange market)
    eventText=Bootstrap.Txt(root,"",15,new Vector2(.5f,1f),
      new Vector2(0f,-141f),Color.white);
    eventText.name="EventBannerText";
    eventPill=Pill(eventText,new Vector2(.5f,1f),new Vector2(0f,-141f),
      new Vector2(460f,34f),15,Color.white);
    if(eventPill) eventPill.name="HudEventBanner";
    if(eventText){ eventText.horizontalOverflow=HorizontalWrapMode.Wrap;
      eventText.resizeTextForBestFit=true;
      eventText.resizeTextMinSize=11; eventText.resizeTextMaxSize=15; }
    // ---- money + phone, matched width, top-right -------------------------
    moneyPill=Pill(moneyText,new Vector2(1f,1f),new Vector2(-84f,-28f),
         new Vector2(148f,38f),21,new Color(.05f,.09f,.19f));
    if(moneyPill) moneyPill.GetComponent<Image>().color=
      new Color(.96f,.45f,.08f,.97f); // p199 money = brand orange capsule
    // ---- toast + transient camera pill + speed ---------------------------
    if(toastPanel){ var timg=toastPanel.GetComponent<Image>();
      if(timg){ Color c=timg.color; c.a=0.66f; timg.color=c; } }
    if(toastLabel){ toastLabel.fontSize=21; toastLabel.resizeTextForBestFit=true;
      toastLabel.resizeTextMinSize=13; toastLabel.resizeTextMaxSize=21;
      toastLabel.horizontalOverflow=HorizontalWrapMode.Wrap; }
    camPill=Pill(camText,new Vector2(.5f,0f),new Vector2(0f,76f),
                 new Vector2(200f,32f),15,new Color(.8f,.9f,1f));
    if(camPill) camPill.SetActive(false);
    speedPill=Pill(speedText,new Vector2(1f,0f),new Vector2(-76f,191f),
                   new Vector2(136f,34f),20,Color.white);
    BuildCameraOverlays212();
    ApplyLayout(true);
  }
  // Positions every HUD-owned widget for the current canvas size.
  // Landscape and portrait stacks are both overlap-free by construction
  // (see header); called on size change, so rotation just works.
  void ApplyLayout(bool force=false){
    if(!root) return;
    Vector2 s=CanvasSize(root);
    if(!force&&(s-lastCanvas).sqrMagnitude<4f) return;
    lastCanvas=s; portrait=s.x<920f;
    float W=s.x;
    // status card (inner rows keep their offsets; widths follow card)
    float sw=portrait?152f:168f; // p26 wider status card
    Place(statusCard.GetComponent<RectTransform>(),new Vector2(0f,1f),
          new Vector2(22f+sw/2f,-83f),new Vector2(sw,112f)); // p44 22px side/27px top margin, p43 still kissed edges in shot
    if(clockText) clockText.rectTransform.sizeDelta=new Vector2(sw-12f,36f); // p235 line-height
    if(ratingText) ratingText.rectTransform.sizeDelta=new Vector2(sw-12f,32f); // p235 line-height
    Slider[] bars={fuelBar,staminaBar,bikeBar};
    for(int i=0;i<3;i++){
      if(bars[i]){ var brt=bars[i].GetComponent<RectTransform>();
        brt.anchoredPosition=new Vector2(-15f,-40f-i*16f);
        brt.sizeDelta=new Vector2(sw-58f,10f); } // p26 thicker bars, icon room
      if(barIcons[i]) barIcons[i].rectTransform.anchoredPosition=
        new Vector2(sw/2f-19f,-40f-i*16f); } // p26 icon inside card edge
    // objective + guidance + surge. Quest line hides during a job
    // (phase17): card shrinks to one line, stack below rises with it.
    float jw=portrait?Mathf.Clamp(W-384f,300f,420f):Mathf.Clamp(W-700f,340f,460f); // p237 portrait centre column between status/money, no overlap
    float jh=questShown?(portrait?60f:54f):38f;
    float jobTop=30f; // p237 centre column clear of side cards
    Place(jobCard.GetComponent<RectTransform>(),new Vector2(.5f,1f),
          new Vector2(0f,-(jobTop+jh/2f)),new Vector2(jw,jh));
    if(jobText){ jobText.rectTransform.sizeDelta=new Vector2(jw-40f,38f); // p235 line-height
      jobText.rectTransform.anchoredPosition=
        new Vector2(0f,questShown?10f:0f); }
    if(questText){ questText.rectTransform.sizeDelta=new Vector2(jw-40f,30f); // p235 line-height
      questText.rectTransform.anchoredPosition=new Vector2(0f,-15f); }
    float guideY=-(jobTop+jh+28f); // p231 priority stack: 6px gap + half 44px pill
    float gw=portrait?Mathf.Clamp(W-384f,300f,380f):Mathf.Min(360f,W-28f); // p237 centre column
    Place(guidePill.GetComponent<RectTransform>(),new Vector2(.5f,1f),
          new Vector2(0f,guideY),new Vector2(gw,44f));
    if(guideArrow) guideArrow.rectTransform.anchoredPosition=
      new Vector2(gw/2f-26f,0f); // RTL start: arrow first, on the right
    if(guideDist){ guideDist.rectTransform.anchoredPosition=
        new Vector2(-24f,0f);
      guideDist.rectTransform.sizeDelta=new Vector2(gw-76f,40f); }
    surgeYFree=guideY;
    surgeYJob=guideY-48f; // p237 surge stacks under guide in centre column
    if(surgePill){ float uw=portrait?Mathf.Clamp(W-384f,300f,380f):Mathf.Min(360f,W-28f); // p223 Ojol-clean: narrower surge
      Place(surgePill.GetComponent<RectTransform>(),new Vector2(.5f,1f),
            new Vector2(0f,surgeYFree),new Vector2(uw,40f));
      if(surgeText) surgeText.rectTransform.sizeDelta=new Vector2(uw-16f,40f); } // p235 line-height
    if(eventPill){ float ew=portrait?Mathf.Clamp(W-384f,300f,360f):Mathf.Min(340f,W-28f); // p223 event = compact chip, was 460 wall
      Place(eventPill.GetComponent<RectTransform>(),new Vector2(.5f,1f),
            new Vector2(0f,surgeYFree-42f),new Vector2(ew,32f));
      if(eventText) eventText.rectTransform.sizeDelta=new Vector2(ew-16f,36f); } // p235 line-height
    // money + phone (phone button is Bootstrap's; find it incl. inactive)
    float mw=portrait?140f:148f;
    Place(moneyPill.GetComponent<RectTransform>(),new Vector2(1f,1f),
          new Vector2(-(22f+mw/2f),-44f),new Vector2(mw,36f)); // p44 money inset from corner
    if(moneyText) moneyText.rectTransform.sizeDelta=new Vector2(mw-16f,50f); // p235 line-height
    var phoneBtn=FindDeep(root,"PhoneBtn");
    if(phoneBtn){ Place(phoneBtn.GetComponent<RectTransform>(),
        new Vector2(1f,1f),new Vector2(-(22f+mw/2f),-92f), // p44 follows money, gap below
        new Vector2(mw,40f));
      var pimg=phoneBtn.GetComponent<Image>();
      if(pimg){ pimg.color=new Color(.96f,.45f,.08f,.97f); } // p199
      var plbl=phoneBtn.GetComponentInChildren<Text>();
      if(plbl){ Bootstrap.SetLabelSize(plbl,19);
        plbl.rectTransform.sizeDelta=new Vector2(mw,40f); } }
    // menu toggle: compact pill (was the huge 72x138 wall in phase15).
    // Landscape beside the minimap, portrait under it; drawer below.
    var toggle=FindDeep(root,"MenuToggleBtn");
    var drawer=FindDeep(root,"MenuDrawer");
    if(toggle){ Place(toggle.GetComponent<RectTransform>(),new Vector2(0f,1f),
        portrait?new Vector2(70f,-372f):new Vector2(196f,-168f), // p44 clear of minimap + edge
        portrait?new Vector2(88f,44f):new Vector2(72f,40f));
      var timg=toggle.GetComponent<Image>();
      if(timg){ timg.color=new Color(.05f,.09f,.19f,.92f); } // p199 brand navy menu
      var tlbl=toggle.GetComponentInChildren<Text>();
      if(tlbl){ tlbl.text=ArabicShaper.Shape("☰ القائمة");
        tlbl.fontSize=16; tlbl.horizontalOverflow=HorizontalWrapMode.Wrap;
        tlbl.resizeTextForBestFit=true; tlbl.resizeTextMinSize=12;
        tlbl.resizeTextMaxSize=16;
        tlbl.rectTransform.sizeDelta=portrait?new Vector2(88f,44f)
                                             :new Vector2(72f,40f); } }
    // 448 tall: Bootstrap's five 48px rows (-68..-292) plus the
    // lights + control-scheme rows TouchControls parks at -348/-404.
    // Bootstrap builds toggle+drawer AFTER BuildReview/Layout, so the
    // first ApplyLayout finds neither; externPlaced forces one more
    // pass from Update once they exist (else the drawer kept its
    // Bootstrap 336 height and the parked rows hung below it).
    externPlaced=toggle&&drawer;
    if(drawer) Place(drawer.GetComponent<RectTransform>(),new Vector2(0f,1f),
        portrait?new Vector2(132f,-622f):new Vector2(132f,-472f), // p44 below minimap, inset
        new Vector2(220f,448f));
    // toast / camera pill / speed: stacked clear of the mount row and
    // the bigger touch cluster (phase20)
    // (landscape mount 10..54, camera 60..92, toast 98..146, speed
    //  174..208 over the secondary row ending 168;
    //  portrait mount 182..230, camera 284..316, toast 344..392 --
    //  clear of minimap/menu on the left, which the old left-anchored
    //  camera pill overlapped)
    if(toastPanel){ float tw=Mathf.Min(540f,W-24f);
      Place(toastPanel.GetComponent<RectTransform>(),new Vector2(.5f,0f),
            new Vector2(0f,portrait?380f:136f),new Vector2(tw,48f)); // p44 above mount row
      if(toastLabel) toastLabel.rectTransform.sizeDelta=new Vector2(tw-24f,42f); }
    if(camPill) Place(camPill.GetComponent<RectTransform>(),
        new Vector2(.5f,0f),
        new Vector2(0f,portrait?312f:90f), // p44 clear of mount pill
        new Vector2(200f,32f));
    if(speedPill) Place(speedPill.GetComponent<RectTransform>(),
        new Vector2(1f,0f),
        portrait?new Vector2(-186f,198f):new Vector2(-232f,198f), // p44 over secondary row
        portrait?new Vector2(112f,34f):new Vector2(136f,34f));
    if(speedText) speedText.rectTransform.sizeDelta=
      new Vector2((portrait?112f:136f)-16f,30f);
    FitPanel(reviewPanel);
  }

  public void BuildReview(Transform root){
    Layout();
    reviewPanel=MakePanel(root,"CustomerReview",new Vector2(.5f,.5f),
                          new Vector2(0,96),new Vector2(600,296),
                          new Color(.05f,.09f,.19f,.96f),safe:false);
    var outline=reviewPanel.AddComponent<Outline>();
    outline.effectColor=new Color(.96f,.45f,.08f,.75f); Bootstrap.AccentStrip(reviewPanel.transform,7f);
    outline.effectDistance=new Vector2(2f,-2f);
    // (no whole-panel close button: reply buttons need the clicks; tap
    //  outside / wait for auto-dismiss, longer now so dialogue is usable)
    reviewTitle=Bootstrap.Txt(reviewPanel.transform,"",32,
      new Vector2(.5f,1),new Vector2(0,-44),new Color(1f,.85f,.25f));
    reviewTitle.rectTransform.sizeDelta=new Vector2(560,52);
    reviewTitle.horizontalOverflow=HorizontalWrapMode.Wrap;
    reviewBody=Bootstrap.Txt(reviewPanel.transform,"",25,
      new Vector2(.5f,.5f),new Vector2(0,8),Color.white); // p210 body clear of reply buttons
    reviewBody.horizontalOverflow=HorizontalWrapMode.Wrap;
    reviewBody.verticalOverflow=VerticalWrapMode.Truncate /*p235 best-fit shrinks, never spills*/;
    reviewBody.rectTransform.sizeDelta=new Vector2(540,132);
    string[] labels={"شكرًا يا فندم ♡","آسف، هتحسن","أوعدك بالأحسن"};
    replyBtns=new Button[3];
    for(int i=0;i<3;i++){ int c=i;
      var b=Bootstrap.Btn(reviewPanel.transform,labels[i],new Vector2(.5f,0),
        new Vector2(-196+i*196,46),new Vector2(184,60),
        new Color(.10f,.16f,.30f,.97f));
      b.gameObject.name="ReviewReply"+i;
      var t=b.GetComponentInChildren<Text>(); Bootstrap.SetLabelSize(t,22);
      b.onClick.AddListener(()=>Reply(c)); replyBtns[i]=b; }
    reviewPanel.SetActive(false);
    var js=jobs?jobs:JobSystem.I;
    if(js) js.OnCustomerReview+=ShowReview;
  }
  public void Reply(int choice){
    var js=jobs?jobs:JobSystem.I;
    if(!js||reviewJob==null||reviewJob.reviewReplied) return;
    string line=js.ReplyToReview(reviewJob,choice);
    reviewBody.text=ArabicShaper.Shape(
      $"✉ {reviewJob.customerName}: «{line}»\nتقييمك العام {SaveSystem.Data.rating:0.00} ★");
    foreach(var b in replyBtns) if(b) b.gameObject.SetActive(false);
    reviewTimer=4f; }
  void ShowReview(Job j,int stars,string text){
    if(!reviewPanel) return;
    string starLine="";
    for(int i=0;i<5;i++) starLine+=i<stars?"★":"☆";
    reviewJob=j;
    reviewTitle.text=ArabicShaper.Shape($"{starLine}  تقييم {j.customerName}");
    string extra=(j.earlyBonus>0?$"  •  ⏱ بونص بدري +{j.earlyBonus}":"")
      +(j.tipPaid>0?$"  •  بقشيش +{j.tipPaid}":"")
      +(j.chainBonusPaid>0?$"  •  ⛓ سلسلة +{j.chainBonusPaid}":"");
    reviewBody.text=ArabicShaper.Shape(
      $"«{text}»\n+{j.pay} ج.م{extra}\nتقييمك العام {SaveSystem.Data.rating:0.00} ★ — رد عليه:");
    foreach(var b in replyBtns) if(b) b.gameObject.SetActive(true);
    FitPanel(reviewPanel);
    reviewPanel.SetActive(true);
    reviewPanel.transform.SetAsLastSibling();
    reviewTimer=12f; // time to read + reply
  }
  void OnDestroy(){ var js=jobs?jobs:JobSystem.I;
    if(js) js.OnCustomerReview-=ShowReview; }

  // Compact quest line: QuestTextRefresher rewrites the label every
  // Update with the full story+daily string, which is what spilled over
  // the top bar. LateUpdate runs after it, so re-apply a shortened
  // version (prefixes and reward tails stripped) each frame.
  static string CleanQuest(string s){
    if(string.IsNullOrEmpty(s)) return "";
    foreach(var pre in new[]{"قصة: ","مهمة اليوم: ","هدف الأسبوع: "})
      if(s.StartsWith(pre)){ s=s.Substring(pre.Length); break; }
    int cut=s.IndexOf(" — ");
    if(cut>0) s=s.Substring(0,cut);
    s=s.Trim();
    // phase20: hard cap 28 -- one short line under the job line,
    // never a second competing sentence across the top centre
    if(s.Length>42) s=s.Substring(0,41).TrimEnd()+"…"; // p30 readable quest
    return s; }
  void LateUpdate(){
    if(!questText) return;
    var q=OjolEgypt.Systems.QuestSystem.I;
    if(!q){ return; }
    if(q.CurrentText!=questRaw){
      questRaw=q.CurrentText;
      bool storyDone=q.StoryText.Contains("خلصت كل");
      // phase20: ONE quest at a time (story until done, then daily);
      // story+daily+weekly joined was the top-centre clutter
      string line=storyDone
        ? (q.DailyText.Contains("خلصت")?"اليوم خلص ✓":CleanQuest(q.DailyText))
        : CleanQuest(q.StoryText);
      questShaped=line.Trim(' ','•').Length>0
        ?ArabicShaper.Shape("★ "+line):""; }
    if(questShaped!=null&&questText.text!=questShaped)
      questText.text=questShaped; }
  static Color BarColor(float v,Color ok)=>
    v<0.18f?new Color(.9f,.2f,.2f):v<0.35f?new Color(.95f,.65f,.15f):ok;
  // p212: letterbox / cockpit dash / look-back / compass overlays.
  GameObject Bar212(string name,Vector2 anchor,Vector2 pos,Vector2 size,Color col){
    var go=new GameObject(name); go.transform.SetParent(root,false);
    var rt=go.AddComponent<RectTransform>();
    rt.anchorMin=rt.anchorMax=anchor; rt.anchoredPosition=pos; rt.sizeDelta=size;
    var img=go.AddComponent<Image>(); img.color=col; img.raycastTarget=false;
    go.SetActive(false); return go; }
  void BuildCameraOverlays212(){
    letterTop=Bar212("LetterboxTop",new Vector2(.5f,1f),new Vector2(0,-34),
      new Vector2(4000,68),new Color(0,0,0,.94f));
    letterBottom=Bar212("LetterboxBottom",new Vector2(.5f,0f),new Vector2(0,34),
      new Vector2(4000,68),new Color(0,0,0,.94f));
    cockpitDash=Bar212("CockpitDash",new Vector2(.5f,0f),new Vector2(0,118),
      new Vector2(340,76),new Color(.04f,.06f,.11f,.88f)); // p212 clear of mount btn
    cockpitText=Bootstrap.Txt(cockpitDash.transform,"",30,new Vector2(.5f,.5f),
      Vector2.zero,Color.white);
    cockpitText.raycastTarget=false;
    var lbText=Bootstrap.Txt(root,"باصص ورا",17,new Vector2(.5f,0f),
      new Vector2(0,202),Color.white);
    lookBackPill=Pill(lbText,new Vector2(.5f,0f),new Vector2(0,202),
      new Vector2(170,36),17,Color.white);
    if(lookBackPill){ lookBackPill.name="LookBackPill"; lookBackPill.SetActive(false); }
    compassText=Bootstrap.Txt(root,"",18,new Vector2(.5f,0f),
      new Vector2(0,150),Color.white);
    topCompass=Pill(compassText,new Vector2(.5f,0f),new Vector2(0,150),
      new Vector2(230,38),18,Color.white);
    if(topCompass){ topCompass.name="TopCompass"; topCompass.SetActive(false); }
    // letterbox behind HUD/touch so cinematic bars frame, not bury, controls
    if(letterTop) letterTop.transform.SetAsFirstSibling();
    if(letterBottom) letterBottom.transform.SetAsFirstSibling();
  }
  void UpdateCameraOverlays212(){
    var rig=player?player.Rig:null;
    var mode=rig?rig.Mode:OjolEgypt.Player.CameraMode.ChaseNear;
    bool cine=mode==OjolEgypt.Player.CameraMode.Cinematic;
    if(letterTop&&letterTop.activeSelf!=cine) letterTop.SetActive(cine);
    if(letterBottom&&letterBottom.activeSelf!=cine) letterBottom.SetActive(cine);
    bool cockpit=(mode==OjolEgypt.Player.CameraMode.Hood||
      mode==OjolEgypt.Player.CameraMode.FirstPerson)&&(!player||player.Riding);
    if(cockpitDash&&cockpitDash.activeSelf!=cockpit) cockpitDash.SetActive(cockpit);
    if(cockpit&&camPill&&camPill.activeSelf) camPill.SetActive(false); // dash owns bottom
    if(cockpit&&cockpitText&&bike)
      cockpitText.text=ArabicShaper.Shape(
        $"{bike.SpeedKmh:0} كم/س   بنزين {SaveSystem.Data.fuel:0}%");
    bool lb=rig&&rig.LookBackAmount>0.35f;
    if(lookBackPill&&lookBackPill.activeSelf!=lb) lookBackPill.SetActive(lb);
    bool top=mode==OjolEgypt.Player.CameraMode.Top;
    if(topCompass&&topCompass.activeSelf!=top) topCompass.SetActive(top);
    if(top&&compassText&&player){
      float hdg=player.transform.eulerAngles.y;
      string dir=hdg<22.5f||hdg>=337.5f?"شمال":hdg<67.5f?"شمال شرق":
        hdg<112.5f?"شرق":hdg<157.5f?"جنوب شرق":hdg<202.5f?"جنوب":
        hdg<247.5f?"جنوب غرب":hdg<292.5f?"غرب":"شمال غرب";
      compassText.text=ArabicShaper.Shape($"{dir} {hdg:0}°"); }
  }
  void Update(){
    ModalOpen238=ScanModal238(); // p238 cached refs: same-frame, no banner leak
    bool challenge249=OjolEgypt.Systems.ChallengeSystem.I&&OjolEgypt.Systems.ChallengeSystem.I.Active!=null; // p249 challenge pill is sole top banner
    if(jobCard) jobCard.SetActive(!ModalOpen238&&!challenge249);
    // p240 full isolation: phase239-phone still showed status/minimap/
    // money/menu/fines/toast/pedals around the panel. Hide every HUD
    // cluster while a modal is open; restore the always-on ones after.
    OjolEgypt.Systems.TouchControls.SetModalSuppressed240(ModalOpen238);
    if(statusCard&&statusCard.activeSelf==ModalOpen238) statusCard.SetActive(!ModalOpen238);
    if(moneyPill&&moneyPill.activeSelf==ModalOpen238) moneyPill.SetActive(!ModalOpen238);
    foreach(var nm240 in new[]{"Minimap","MenuToggleBtn","PhoneBtn","FirstJobGuideBanner"}) // p244 guide yields to tutorial
      { var g240=FindDeep(root,nm240); if(g240&&g240.activeSelf==ModalOpen238) g240.SetActive(!ModalOpen238); }
    if(ModalOpen238){ if(guidePill&&guidePill.activeSelf)guidePill.SetActive(false);
      if(eventPill&&eventPill.activeSelf)eventPill.SetActive(false);
      if(surgePill&&surgePill.activeSelf)surgePill.SetActive(false);
      if(toastPanel&&toastPanel.activeSelf)toastPanel.SetActive(false);
      if(speedPill&&speedPill.activeSelf)speedPill.SetActive(false);
      if(camPill&&camPill.activeSelf)camPill.SetActive(false); }
    ApplyLayout(!externPlaced&&externTries++<180); // rotation/resize + late widgets
    UpdateCameraOverlays212(); // p212
    if(reviewPanel&&reviewPanel.activeSelf){
      reviewTimer-=Time.deltaTime;
      if(reviewTimer<=0f) reviewPanel.SetActive(false);
    }
    // toast panel follows its label (Toast toggles the label only)
    if(toastPanel&&toastLabel&&!ModalOpen238&&
       toastPanel.activeSelf!=toastLabel.gameObject.activeSelf)
      toastPanel.SetActive(toastLabel.gameObject.activeSelf); // p240 toast yields to panels
    // camera pill is transient: fade it out 2.5s after the last change
    if(camPill&&camPill.activeSelf&&Time.time>camHideAt)
      camPill.SetActive(false);
    // guidance arrow tracks heading every frame (text stays 10 Hz)
    var js0=jobs?jobs:JobSystem.I;
    if(guidePill){
      bool onJob=js0&&js0.Active!=null&&player;
      // p206: no job -> guide pill points at next story NPC instead
      var sd206=OjolEgypt.Systems.StoryDialogue.I;
      bool storyGuide=!onJob&&player&&sd206&&sd206.NextChapterIndex>=0&&!sd206.PanelActive;
      bool challenge249b=OjolEgypt.Systems.ChallengeSystem.I&&OjolEgypt.Systems.ChallengeSystem.I.Active!=null;
      if(guidePill.activeSelf!=((onJob||storyGuide)&&!ModalOpen238&&!challenge249b)) guidePill.SetActive((onJob||storyGuide)&&!ModalOpen238&&!challenge249b); // p249
      if(storyGuide&&guideArrow){
        Vector3 rel=sd206.NextTarget-player.transform.position; rel.y=0f;
        float bearing=Mathf.Atan2(rel.x,rel.z)*Mathf.Rad2Deg;
        float relAngle=Mathf.DeltaAngle(player.transform.eulerAngles.y,bearing);
        guideArrow.rectTransform.localRotation=Quaternion.Euler(0f,0f,-relAngle);
        guideArrow.color=new Color(1f,.80f,.20f);
        if(guideBg) guideBg.color=new Color(0.16f,0.10f,0.28f,0.94f); // story purple-navy
        float sc=rel.magnitude<60f?1f+0.18f*Mathf.Sin(Time.time*6f):1f;
        guideArrow.rectTransform.localScale=new Vector3(sc,sc,1f); }
      if(onJob&&guideArrow){
        Vector3 rel=JobSystem.TargetOf(js0.Active)-player.transform.position;
        rel.y=0f;
        float bearing=Mathf.Atan2(rel.x,rel.z)*Mathf.Rad2Deg;
        float relAngle=Mathf.DeltaAngle(player.transform.eulerAngles.y,bearing);
        guideArrow.rectTransform.localRotation=
          Quaternion.Euler(0f,0f,-relAngle); // ▲ = straight ahead
        bool pickup=JobSystem.IsPickupStage(js0.Active);
        guideArrow.color=pickup?PickupCol:DropCol;
        if(guideBg) guideBg.color=pickup
          ?new Color(0.30f,0.16f,0.04f,0.92f)   // p199 warm navy = pickup
          :new Color(0.04f,0.20f,0.12f,0.92f);  // p199 deep green-navy = dropoff
        // pulse when close so "you are here" reads without the number
        float sc=rel.magnitude<60f?1f+0.18f*Mathf.Sin(Time.time*6f):1f;
        guideArrow.rectTransform.localScale=new Vector3(sc,sc,1f); } }
    timer-=Time.deltaTime; if(timer>0f) return; timer=0.1f; // 10 Hz text
    var d=SaveSystem.Data;
    if(moneyText) moneyText.text=ArabicShaper.Shape($"{d.money} ج.م");
    if(ratingText) ratingText.text=ArabicShaper.Shape(
      $"★ {d.rating:0.00}  مستوى {d.level}");
    bool riding=!player||player.Riding;
    // speed pill only while it says something (phase17 declutter)
    bool showSpeed=!ModalOpen238&&riding&&bike&&(bike.SpeedKmh>0.8f||bike.IsReversing
                                  ||bike.HandbrakeOn);
    if(speedPill&&speedPill.activeSelf!=showSpeed)
      speedPill.SetActive(showSpeed);
    // quest line yields to the job (card shrinks, stack rises)
    var sdQ=OjolEgypt.Systems.StoryDialogue.I;
    bool showQuest=!(js0&&js0.Active!=null)&&!(sdQ&&sdQ.NextChapterIndex>=0&&!sdQ.PanelActive); // p223 one objective voice
    if(showQuest!=questShown){ questShown=showQuest;
      if(questText) questText.gameObject.SetActive(showQuest);
      ApplyLayout(true); }
    if(speedText&&bike){
      string state=bike.IsReversing?"  R ⬅"
        :bike.HandbrakeOn?"  🅿"
        :bike.WheelieAmount>0.4f?"  ▲" // front wheel up
        :bike.StoppieAmount>0.4f?"  ▼":""; // rear wheel up
      speedText.text=ArabicShaper.Shape(
        $"{bike.SpeedKmh:0} كم/س{state}");
      speedText.color=bike.SpeedKmh>95f?new Color(1f,.45f,.35f):Color.white;
    }
    if(clockText){ int h=(int)d.dayTime, m=(int)((d.dayTime-h)*60);
      clockText.text=ArabicShaper.Shape(OjolEgypt.Systems.SeasonSystem.I
        ?$"◷ {OjolEgypt.Systems.SeasonSystem.I.ShortDateText}  {h:00}:{m:00}  {OjolEgypt.Systems.SeasonSystem.I.TemperatureC:0}°"
        :$"◷ اليوم {d.day}  {h:00}:{m:00}"); } // p229 date+temp
    if(fuelBar){ fuelBar.value=d.fuel/100f;
      if(fuelFill) fuelFill.color=BarColor(d.fuel/100f,new Color(.95f,.55f,.1f)); }
    if(staminaBar){ staminaBar.value=d.stamina/100f;
      if(staminaFill) staminaFill.color=BarColor(d.stamina/100f,new Color(.3f,.85f,.4f)); }
    if(bikeBar){ bikeBar.value=d.bikeHealth/100f;
      if(bikeFill) bikeFill.color=BarColor(d.bikeHealth/100f,new Color(.4f,.6f,1f)); }
    if(camText){
      string mode=player&&player.Rig?player.Rig.ModeLabel:"";
      string lights=bike&&bike.LightsOn?"  ☀":"";
      string foot=player&&!player.Riding?"  ♟":"";
      string label=mode+lights+foot;
      if(label!=lastCamLabel){ // show briefly on change, then get out of the way
        bool first=lastCamLabel==null;
        lastCamLabel=label;
        camText.text=ArabicShaper.Shape(label);
        if(camPill&&!first){ camPill.SetActive(true);
          camHideAt=Time.time+2.5f; }
      }
    }
    var js=jobs?jobs:JobSystem.I;
    // stack surge under guidance (or in its slot when no job is active)
    if(surgePill){ var srt=surgePill.GetComponent<RectTransform>();
      var sd206s=OjolEgypt.Systems.StoryDialogue.I;
      float sy=(js&&js.Active!=null)||(sd206s&&sd206s.NextChapterIndex>=0&&!sd206s.PanelActive)
        ?surgeYJob:surgeYFree;
      srt.anchoredPosition=SafePos(new Vector2(.5f,1f),new Vector2(0f,sy)); }
    if(eventPill){ var ert=eventPill.GetComponent<RectTransform>();
      float ey=(js&&js.Active!=null?surgeYJob:surgeYFree)
        -(js&&js.SurgeActive?52f:0f)-44f; // p231 stack gaps
      ert.anchoredPosition=SafePos(new Vector2(.5f,1f),new Vector2(0f,ey));
      var ev204=OjolEgypt.Systems.EventsSystem.I;
      if(ev204&&eventText){ eventText.text=ArabicShaper.Shape(ev204.BannerText);
        var eimg=eventPill.GetComponent<Image>();
        if(eimg) eimg.color=ev204.BannerColor;
        bool evShow=!ModalOpen238&&!(js&&js.SurgeActive)&&!(OjolEgypt.Systems.ChallengeSystem.I&&OjolEgypt.Systems.ChallengeSystem.I.Active!=null); // p223 surge wins; p234 challenge pill owns the slot
        eventPill.SetActive(evShow); eventText.gameObject.SetActive(evShow); } }
    var sd206t=OjolEgypt.Systems.StoryDialogue.I;
    if(guideDist&&!(js&&js.Active!=null)&&player&&sd206t&&sd206t.NextChapterIndex>=0){
      float sdist=Vector3.Distance(player.transform.position,sd206t.NextTarget);
      guideDist.text=ArabicShaper.Shape(sd206t.NextUnlocked
        ?$"★ كلّم {sd206t.NextLabel} • {sdist:0} م"
        :$"★ {sd206t.NextLabel} بعد {sd206t.NextJobsLeft} طلب • {sdist:0} م");
      guideDist.color=new Color(1f,.88f,.55f); }
    if(guideDist&&js&&js.Active!=null&&player){
      var a0=js.Active;
      float dist=JobSystem.RoadDistance(player.transform.position,
        JobSystem.TargetOf(a0)); // phase22: streets, not crow-flight
      // ETA on smoothed speed: throttle blips must not jump the estimate
      float kmh=bike?bike.SpeedKmh:0f;
      etaSpeedSm+=(kmh-etaSpeedSm)*0.25f; // ~0.4s at the 10Hz text tick
      guideDist.text=ArabicShaper.Shape(JobSystem.GuidanceText(
        a0,dist,etaSpeedSm,js.WaitRemaining));
      guideDist.color=!a0.late&&a0.timeLeft<20f
        ?new Color(1f,.5f,.45f):Color.white; }
    if(surgeText){
      // surge pill visibility follows the label (Pill reparented it)
      var pillGo=surgeText.transform.parent?surgeText.transform.parent.gameObject:null;
      if(!ModalOpen238&&js&&js.SurgeActive&&!(OjolEgypt.Systems.ChallengeSystem.I&&OjolEgypt.Systems.ChallengeSystem.I.Active!=null)){
        float dist=player?Vector3.Distance(player.transform.position,
                                           js.SurgeCenter):0f;
        surgeText.text=ArabicShaper.Shape(
          $"⚡ {js.SurgeName} ×{js.SurgeMul:0.0} • {Mathf.Max(0,(int)js.SurgeTimeLeft)} ث" +
          (dist>js.SurgeRadius?$" • {dist:0} م":" • إنت جواها ★")); // p219 one line, was wrapping/clipping
        if(pillGo) pillGo.SetActive(true);
        surgeText.gameObject.SetActive(true);
      } else { if(pillGo) pillGo.SetActive(false);
               surgeText.gameObject.SetActive(false); }
    }
    if(jobText){
      if(js&&js.Active!=null){
        var a=js.Active;
        string head=a.stage==JobStage.ToPickup
          ?$"استلم: {a.pickupName}"
          :a.stage==JobStage.WaitingPickup
            ?$"بيجهز في: {a.pickupName}"
            :$"وصّل: {a.customerName} - {a.dropoffName}";
        string stops="";
        if(a.StopsTotal>1&&a.stage==JobStage.ToDropoff){
          string pills=""; // p210 route pills: done ● current ◉ next ○
          for(int si=0;si<a.StopsTotal;si++)
            pills+=si<a.stopIndex?"●":si==a.stopIndex?"◉":"○";
          stops=$"  |  محطة {a.stopIndex+1}/{a.StopsTotal} {pills}"; }
        if(a.stage==JobStage.ToDropoff&&a.fragile) stops+="  |  📦 حمولة قابلة للكسر";
        else if(a.stage==JobStage.ToDropoff&&a.heavy) stops+="  |  🏋 حمولة تقيلة";
        string fragile=a.fragile&&a.stage==JobStage.ToDropoff
          ?(a.fragileDamaged?"  |  📦 اتبهدلت!"
             :$"  |  📦 سلامة {JobSystem.FormatClock(a.fragileTimeLeft)}" +
              $" ({a.careScore*100:0}%)"):"";
        string surge=a.surgeMul>1f?$"  |  ⚡×{a.surgeMul:0.0}":"";
        if(a.isChain) surge+=$"  |  ⛓ سلسلة ×{a.chainIndex}";
        if(!a.late&&a.timeLimit>0&&a.timeLeft/a.timeLimit>0.4f)
          surge+="  |  ⏱★"; // early bonus still available
        int net=JobSystem.EstimatedNet(a);
        jobText.text=ArabicShaper.Shape(
          $"{head}{stops}  |  {a.pay} ج.م (صافي ~{net})  |  ⏱ " +
          $"{JobSystem.FormatClock(a.timeLeft)}{fragile}{surge}");
        // stage colour matches arrow/beam; urgent jobs read red <20s
        jobText.color=!a.late&&a.timeLeft<20f?new Color(1f,.5f,.45f)
          :JobSystem.IsPickupStage(a)?PickupCol:DropCol;
      } else { jobText.text=ArabicShaper.Shape("افتح الموبايل واختار طلب ☎");
               jobText.color=new Color(1f,.96f,.88f); } // p199 cream
    }
  }
 }
 // Small helper so Pill(... )?.GetComponent<Image>()?.SetColor(...) reads
 // cleanly above; Image has no SetColor of its own.
 internal static class ImageColorExt {
  public static void SetColor(this Image img,Color c){ if(img) img.color=c; }
 }
}
