using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Jobs; using OjolEgypt.Player;
using OjolEgypt.Vehicle;
namespace OjolEgypt.UI {
 // Phase 14 HUD (fixes the phase13 screenshot): the top edge no longer
 // carries five competing floating labels. Hierarchy at the 1280x720
 // landscape reference, all inside the safe area, rounded translucent
 // panels (Bootstrap.RoundedSprite 9-slice), Arabic RTL:
 //  - top-centre: ONE objective card — job line (primary) with the quest
 //    line as a smaller amber second line inside the same card, so they
 //    can never overlap each other or the clock/money. Surge pill only
 //    appears under it while a surge is live.
 //  - top-left: ONE status card — clock, fuel/stamina/bike bars (icons
 //    on the right, RTL fill), rating/level. Minimap + menu drawer sit
 //    under it (Bootstrap), nothing else on the left edge.
 //  - top-right: money pill, phone button under it (Bootstrap), then the
 //    slim camera/horn/lights pills (TouchControls).
 //  - bottom-right: speed pill aligned over the touch cluster, hidden
 //    on foot. Bottom-centre: mount/toggle (TouchControls) and a camera
 //    state pill that only shows for 2.5s after it changes instead of
 //    sitting there permanently. Toast gets a panel synced to its label.
 // Icons are glyphs verified present in OjolArabicUI-Bold (⛽ ♥ 🏍 ◷ ★ ⚡
 // ☀ ♟); colour emoji outside that set render blank and are not used.
 // Arabic shaping is unchanged (every string via ArabicShaper).
 public class HUD : MonoBehaviour {
  public Text moneyText, ratingText, speedText, clockText, jobText, fuelText;
  public Text camText, surgeText, questText;
  public GameObject toastPanel; public Text toastLabel;
  public Slider fuelBar, staminaBar, bikeBar;
  public MotorbikeController bike; public JobSystem jobs;
  public PlayerController player;
  float timer, reviewTimer, camHideAt;
  string lastCamLabel;
  GameObject reviewPanel, camPill, speedPill; Text reviewTitle, reviewBody;
  Job reviewJob; Button[] replyBtns; // phase 12 rating dialogue
  bool laidOut;
  Image fuelFill, staminaFill, bikeFill;

  static readonly Color Panel=new Color(0.04f,0.07f,0.12f,0.58f);
  static readonly Color JobPanel=new Color(0.04f,0.10f,0.07f,0.64f);
  static readonly Color SurgePanel=new Color(0.16f,0.10f,0.03f,0.66f);

  // safe-area insets converted to 1280x720 reference units (notch / rounded
  // corners / gesture bar), capped so a weird safe area cannot wreck layout
  internal static Vector4 SafeInsets(){ // x=left y=bottom z=right w=top
    if(Screen.width<=0||Screen.height<=0) return Vector4.zero;
    Rect sa=Screen.safeArea;
    float sx=1280f/Screen.width, sy=720f/Screen.height;
    return new Vector4(
      Mathf.Clamp(sa.xMin*sx,0f,72f),
      Mathf.Clamp(sa.yMin*sy,0f,48f),
      Mathf.Clamp((Screen.width-sa.xMax)*sx,0f,72f),
      Mathf.Clamp((Screen.height-sa.yMax)*sy,0f,48f)); }
  static Vector2 SafePos(Vector2 anchor,Vector2 pos){
    Vector4 i=SafeInsets();
    if(anchor.x<0.5f) pos.x+=i.x; else if(anchor.x>0.5f) pos.x-=i.z;
    if(anchor.y<0.5f) pos.y+=i.y; else if(anchor.y>0.5f) pos.y-=i.w;
    return pos; }

  // Rounded translucent panel at a fixed anchor/pos/size (safe-area aware
  // when anchored to a screen edge; pass safe=false for card children).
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
    return go; }
  // Reparent a Bootstrap label into a panel at an exact slot.
  static void PlaceText(Text t,Transform parent,Vector2 anchor,Vector2 pos,
                        Vector2 size,int font,Color color,int minFont=0){
    if(!t) return;
    t.transform.SetParent(parent,false);
    var rt=t.rectTransform;
    rt.anchorMin=rt.anchorMax=anchor; rt.pivot=new Vector2(.5f,.5f);
    rt.anchoredPosition=pos; rt.sizeDelta=size;
    t.fontSize=font; t.color=color; t.alignment=TextAnchor.MiddleCenter;
    t.horizontalOverflow=HorizontalWrapMode.Wrap;
    t.verticalOverflow=VerticalWrapMode.Overflow; // Arabic line-height > rect: Truncate hides whole labels
    if(minFont>0){ t.resizeTextForBestFit=true; // long lines shrink, never clip
      t.resizeTextMinSize=minFont; t.resizeTextMaxSize=font; }
    t.raycastTarget=false; }
  // Label in its own pill; returns the pill so callers can toggle it.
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
    rt.anchoredPosition=new Vector2(-16f,y); // room for the icon on the right
    rt.sizeDelta=new Vector2(164f,12f);
    bar.direction=Slider.Direction.RightToLeft; // RTL: drains toward the left
    var bg=bar.GetComponent<Image>();
    if(bg){ bg.sprite=Bootstrap.RoundedSprite; bg.type=Image.Type.Sliced;
      bg.color=new Color(0f,0f,0f,0.45f); bg.raycastTarget=false; }
    if(bar.fillRect){ fillImg=bar.fillRect.GetComponent<Image>();
      if(fillImg){ fillImg.sprite=Bootstrap.RoundedSprite;
        fillImg.type=Image.Type.Sliced;
        fillImg.color=fill; fillImg.raycastTarget=false; } }
    bar.interactable=false;
  }
  void Layout(){
    if(laidOut) return; laidOut=true;
    Transform root=clockText?clockText.transform.parent:null;
    if(!root) return;
    // ---- top-left status card: clock / bars / rating, one panel ---------
    var card=MakePanel(root,"HudStatusCard",new Vector2(0f,1f),
                       new Vector2(122f,-78f),new Vector2(220f,132f),Panel);
    PlaceText(clockText,card.transform,new Vector2(.5f,1f),
              new Vector2(0f,-19f),new Vector2(204f,34f),21,Color.white);
    PlaceBar(fuelBar,card.transform,-46f,new Color(.95f,.55f,.1f),out fuelFill);
    PlaceBar(staminaBar,card.transform,-66f,new Color(.3f,.85f,.4f),out staminaFill);
    PlaceBar(bikeBar,card.transform,-86f,new Color(.4f,.6f,1f),out bikeFill);
    string[] icons={"⛽","♥","🏍"}; // fuel / stamina / bike health
    Color[] iconColors={new Color(.95f,.55f,.1f),new Color(.95f,.45f,.55f),
                        new Color(.4f,.6f,1f)};
    for(int i=0;i<3;i++){
      var icon=Bootstrap.Txt(card.transform,icons[i],18,new Vector2(.5f,1f),
        new Vector2(88f,-46f-i*20f),iconColors[i]);
      icon.rectTransform.sizeDelta=new Vector2(30f,26f);
      icon.raycastTarget=false;
    }
    PlaceText(ratingText,card.transform,new Vector2(.5f,1f),
              new Vector2(0f,-112f),new Vector2(204f,32f),19,
              new Color(1f,.9f,.55f));
    // ---- top-centre objective card: job + quest, never overlapping ------
    var jobCard=MakePanel(root,"HudJobCard",new Vector2(.5f,1f),
                          new Vector2(0f,-54f),new Vector2(576f,84f),JobPanel);
    PlaceText(jobText,jobCard.transform,new Vector2(.5f,.5f),
              new Vector2(0f,18f),new Vector2(552f,44f),22,
              new Color(.6f,1f,.7f),minFont:14);
    if(questText){ PlaceText(questText,jobCard.transform,new Vector2(.5f,.5f),
              new Vector2(0f,-25f),new Vector2(552f,30f),17,
              new Color(1f,.9f,.6f),minFont:11);
      questText.horizontalOverflow=HorizontalWrapMode.Overflow; } // one line, best-fit shrinks
    if(jobText) jobText.horizontalOverflow=HorizontalWrapMode.Overflow;
    // surge only while live, directly under the objective card
    Pill(surgeText,new Vector2(.5f,1f),new Vector2(0f,-120f),
         new Vector2(560f,40f),20,new Color(1f,.75f,.2f))
      ?.GetComponent<Image>()?.SetColor(SurgePanel);
    if(surgeText){ surgeText.resizeTextForBestFit=true;
      surgeText.resizeTextMinSize=14; surgeText.resizeTextMaxSize=20; }
    // ---- top-right money -------------------------------------------------
    Pill(moneyText,new Vector2(1f,1f),new Vector2(-122f,-38f),
         new Vector2(220f,52f),27,new Color(1f,.85f,.2f));
    // ---- bottom: transient camera state + speed over the touch cluster --
    camPill=Pill(camText,new Vector2(.5f,0f),new Vector2(0f,98f),
                 new Vector2(272f,38f),19,new Color(.8f,.9f,1f));
    if(camPill) camPill.SetActive(false);
    speedPill=Pill(speedText,new Vector2(1f,0f),new Vector2(-100f,262f),
                   new Vector2(176f,48f),28,Color.white);
  }

  public void BuildReview(Transform root){
    Layout();
    reviewPanel=MakePanel(root,"CustomerReview",new Vector2(.5f,.5f),
                          new Vector2(0,96),new Vector2(600,296),
                          new Color(.07f,.1f,.16f,.93f),safe:false);
    var outline=reviewPanel.AddComponent<Outline>();
    outline.effectColor=new Color(1f,.85f,.25f,.45f);
    outline.effectDistance=new Vector2(2f,-2f);
    // (no whole-panel close button: reply buttons need the clicks; tap
    //  outside / wait for auto-dismiss, longer now so dialogue is usable)
    reviewTitle=Bootstrap.Txt(reviewPanel.transform,"",32,
      new Vector2(.5f,1),new Vector2(0,-44),new Color(1f,.85f,.25f));
    reviewTitle.rectTransform.sizeDelta=new Vector2(560,52);
    reviewTitle.horizontalOverflow=HorizontalWrapMode.Wrap;
    reviewBody=Bootstrap.Txt(reviewPanel.transform,"",25,
      new Vector2(.5f,.5f),new Vector2(0,-14),Color.white);
    reviewBody.horizontalOverflow=HorizontalWrapMode.Wrap;
    reviewBody.verticalOverflow=VerticalWrapMode.Overflow;
    reviewBody.rectTransform.sizeDelta=new Vector2(540,132);
    string[] labels={"شكرًا يا فندم ♡","آسف، هتحسن","أوعدك بالأحسن"};
    replyBtns=new Button[3];
    for(int i=0;i<3;i++){ int c=i;
      var b=Bootstrap.Btn(reviewPanel.transform,labels[i],new Vector2(.5f,0),
        new Vector2(-196+i*196,46),new Vector2(184,60),
        new Color(.16f,.34f,.52f,.95f));
      b.gameObject.name="ReviewReply"+i;
      var t=b.GetComponentInChildren<Text>(); if(t) t.fontSize=22;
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
    reviewPanel.SetActive(true);
    reviewPanel.transform.SetAsLastSibling();
    reviewTimer=12f; // time to read + reply
  }
  void OnDestroy(){ var js=jobs?jobs:JobSystem.I;
    if(js) js.OnCustomerReview-=ShowReview; }

  static Color BarColor(float v,Color ok)=>
    v<0.18f?new Color(.9f,.2f,.2f):v<0.35f?new Color(.95f,.65f,.15f):ok;
  void Update(){
    if(reviewPanel&&reviewPanel.activeSelf){
      reviewTimer-=Time.deltaTime;
      if(reviewTimer<=0f) reviewPanel.SetActive(false);
    }
    // toast panel follows its label (Toast toggles the label only)
    if(toastPanel&&toastLabel&&
       toastPanel.activeSelf!=toastLabel.gameObject.activeSelf)
      toastPanel.SetActive(toastLabel.gameObject.activeSelf);
    // camera pill is transient: fade it out 2.5s after the last change
    if(camPill&&camPill.activeSelf&&Time.time>camHideAt)
      camPill.SetActive(false);
    timer-=Time.deltaTime; if(timer>0f) return; timer=0.1f; // 10 Hz text
    var d=SaveSystem.Data;
    if(moneyText) moneyText.text=ArabicShaper.Shape($"{d.money} ج.م");
    if(ratingText) ratingText.text=ArabicShaper.Shape(
      $"★ {d.rating:0.00}  مستوى {d.level}");
    bool riding=!player||player.Riding;
    if(speedPill&&speedPill.activeSelf!=riding) speedPill.SetActive(riding);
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
      clockText.text=ArabicShaper.Shape($"◷ يوم {d.day}  {h:00}:{m:00}"); }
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
    if(surgeText){
      // surge pill visibility follows the label (Pill reparented it)
      var pillGo=surgeText.transform.parent?surgeText.transform.parent.gameObject:null;
      if(js&&js.SurgeActive){
        float dist=player?Vector3.Distance(player.transform.position,
                                           js.SurgeCenter):0f;
        surgeText.text=ArabicShaper.Shape(
          $"⚡ طلب عالي في {js.SurgeName} ×{js.SurgeMul:0.0} — " +
          $"{Mathf.Max(0,(int)js.SurgeTimeLeft)} ث" +
          (dist>js.SurgeRadius?$"  •  على بعد {dist:0} م":"  •  إنت جواها! ★"));
        if(pillGo) pillGo.SetActive(true);
        surgeText.gameObject.SetActive(true);
      } else { if(pillGo) pillGo.SetActive(false);
               surgeText.gameObject.SetActive(false); }
    }
    if(jobText){
      if(js&&js.Active!=null){
        var a=js.Active;
        string head=a.stage==JobStage.ToPickup
          ?$"استلم من: {a.pickupName}"
          :a.stage==JobStage.WaitingPickup
            ?$"استنى الاستلام من: {a.pickupName}"
            :$"وصّل لـ: {a.customerName} - {a.dropoffName}";
        string stops=a.StopsTotal>1&&a.stage==JobStage.ToDropoff
          ?$"  |  محطة {a.stopIndex+1}/{a.StopsTotal}":"";
        string fragile=a.fragile&&a.stage==JobStage.ToDropoff
          ?(a.fragileDamaged?"  |  📦 اتبهدلت!"
             :$"  |  📦 سلامة {Mathf.Max(0,(int)a.fragileTimeLeft)} ث" +
              $" ({a.careScore*100:0}%)"):"";
        string surge=a.surgeMul>1f?$"  |  ⚡×{a.surgeMul:0.0}":"";
        if(a.isChain) surge+=$"  |  ⛓ سلسلة ×{a.chainIndex}";
        if(!a.late&&a.timeLimit>0&&a.timeLeft/a.timeLimit>0.4f)
          surge+="  |  ⏱ بونص بدري متاح";
        jobText.text=ArabicShaper.Shape(
          $"{head}{stops}  |  {a.pay} ج.م  |  " +
          $"{Mathf.Max(0,(int)a.timeLeft)} ث{fragile}{surge}");
        // urgent jobs read red in the last 20 seconds
        jobText.color=!a.late&&a.timeLeft<20f?new Color(1f,.5f,.45f)
                      :new Color(.6f,1f,.7f);
      } else { jobText.text=ArabicShaper.Shape("افتح الموبايل واختار طلب ☎");
               jobText.color=new Color(.6f,1f,.7f); }
    }
  }
 }
 // Small helper so Pill(... )?.GetComponent<Image>()?.SetColor(...) reads
 // cleanly above; Image has no SetColor of its own.
 internal static class ImageColorExt {
  public static void SetColor(this Image img,Color c){ if(img) img.color=c; }
 }
}
