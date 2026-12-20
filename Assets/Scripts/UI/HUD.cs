using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Jobs; using OjolEgypt.Player;
using OjolEgypt.Vehicle;
namespace OjolEgypt.UI {
 // Phase 13 HUD layout (fixes the phase12-review clutter): Bootstrap still
 // creates the labels, but HUD re-lays them out once in BuildReview into
 // non-overlapping translucent pills inside the safe area at the 1280x720
 // reference: clock top-left, job pill top-centre (quest line below it,
 // surge below that), money top-right, rating under the status bars on the
 // left (above Bootstrap's compact 128x44 menu stack, clear of the
 // minimap and the phone button), camera/lights/foot pill bottom-centre
 // above mount, speed pill above the touch cluster. Bars get icon labels
 // and turn red when low. Icons are text glyphs present in the merged
 // OjolArabicUI-Bold font (colour emoji like 💪💡🚶📱🔗🔥 are absent from
 // it and rendered blank). Review card is smaller with the same reply
 // dialogue. Arabic shaping is unchanged (every string via ArabicShaper).
 public class HUD : MonoBehaviour {
  public Text moneyText, ratingText, speedText, clockText, jobText, fuelText;
  public Text camText, surgeText;
  public Slider fuelBar, staminaBar, bikeBar;
  public MotorbikeController bike; public JobSystem jobs;
  public PlayerController player;
  float timer, reviewTimer;
  GameObject reviewPanel; Text reviewTitle, reviewBody;
  Job reviewJob; Button[] replyBtns; // phase 12 rating dialogue
  bool laidOut;
  Image fuelFill, staminaFill, bikeFill;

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

  // Wrap a label in a translucent pill at a fixed anchor/pos/size.
  static void Pill(Text t,Vector2 anchor,Vector2 pos,Vector2 size,
                   int font,Color pillColor){
    if(!t) return;
    Transform parent=t.transform.parent;
    var pill=new GameObject("HudPill_"+t.name);
    pill.transform.SetParent(parent,false);
    var rt=pill.AddComponent<RectTransform>();
    rt.anchorMin=rt.anchorMax=anchor;
    rt.anchoredPosition=SafePos(anchor,pos); rt.sizeDelta=size;
    var img=pill.AddComponent<Image>(); img.color=pillColor;
    img.raycastTarget=false;
    var outline=pill.AddComponent<Outline>();
    outline.effectColor=new Color(1f,1f,1f,0.16f);
    outline.effectDistance=new Vector2(1.5f,-1.5f);
    t.transform.SetParent(pill.transform,false);
    var trt=t.rectTransform;
    trt.anchorMin=Vector2.zero; trt.anchorMax=Vector2.one;
    trt.offsetMin=new Vector2(8f,2f); trt.offsetMax=new Vector2(-8f,-2f);
    t.fontSize=font; t.alignment=TextAnchor.MiddleCenter;
    t.horizontalOverflow=HorizontalWrapMode.Wrap;
    t.verticalOverflow=VerticalWrapMode.Truncate;
    t.raycastTarget=false;
    pill.transform.SetAsLastSibling();
    pill.SetActive(t.gameObject.activeSelf);
  }
  static void PlaceBar(Slider bar,Vector2 pos,Color fill,out Image fillImg){
    fillImg=null; if(!bar) return;
    var rt=bar.GetComponent<RectTransform>();
    rt.anchorMin=rt.anchorMax=new Vector2(0f,1f);
    rt.anchoredPosition=SafePos(new Vector2(0f,1f),pos);
    rt.sizeDelta=new Vector2(168f,14f);
    var bg=bar.GetComponent<Image>();
    if(bg){ bg.color=new Color(0f,0f,0f,0.45f); bg.raycastTarget=false; }
    if(bar.fillRect){ fillImg=bar.fillRect.GetComponent<Image>();
      if(fillImg){ fillImg.color=fill; fillImg.raycastTarget=false; } }
    bar.interactable=false;
  }
  void Layout(){
    if(laidOut) return; laidOut=true;
    Transform root=clockText?clockText.transform.parent:null; // before reparenting
    Color pill=new Color(0.05f,0.08f,0.13f,0.62f);
    // top row: clock | job | money — widths chosen so pills never touch
    Pill(clockText,new Vector2(0f,1f),new Vector2(118f,-34f),
         new Vector2(204f,44f),22,pill);
    Pill(jobText,new Vector2(0.5f,1f),new Vector2(0f,-34f),
         new Vector2(596f,50f),22,new Color(0.05f,0.12f,0.08f,0.66f));
    Pill(moneyText,new Vector2(1f,1f),new Vector2(-118f,-34f),
         new Vector2(204f,44f),26,pill);
    // surge sits below the quest line (quest text is Bootstrap's, at -95)
    Pill(surgeText,new Vector2(0.5f,1f),new Vector2(0f,-150f),
         new Vector2(640f,40f),22,new Color(0.16f,0.10f,0.03f,0.68f));
    // left column: status bars with icons, rating under them (above the
    // settings menu stack, clear of the phone button on the right)
    PlaceBar(fuelBar,new Vector2(140f,-76f),new Color(.95f,.55f,.1f),out fuelFill);
    PlaceBar(staminaBar,new Vector2(140f,-100f),new Color(.3f,.85f,.4f),out staminaFill);
    PlaceBar(bikeBar,new Vector2(140f,-124f),new Color(.4f,.6f,1f),out bikeFill);
    if(root){
      string[] icons={"⛽","♥","🏍"}; // fuel / stamina / bike health
      Color[] iconColors={new Color(.95f,.55f,.1f),new Color(.95f,.45f,.55f),
                          new Color(.4f,.6f,1f)};
      for(int i=0;i<3;i++){
        var icon=Bootstrap.Txt(root,icons[i],20,new Vector2(0f,1f),
          SafePos(new Vector2(0f,1f),new Vector2(34f,-76f-i*24f)),iconColors[i]);
        icon.rectTransform.sizeDelta=new Vector2(40f,30f);
        icon.raycastTarget=false;
      }
    }
    Pill(ratingText,new Vector2(0f,1f),new Vector2(118f,-156f),
         new Vector2(204f,38f),20,pill);
    // bottom centre: camera/lights/on-foot state above the mount button
    Pill(camText,new Vector2(0.5f,0f),new Vector2(0f,108f),
         new Vector2(280f,36f),19,pill);
    // speed above the (shrunk) right touch cluster, clear of its top row
    Pill(speedText,new Vector2(1f,0f),new Vector2(-196f,312f),
         new Vector2(248f,46f),30,pill);
  }

  public void BuildReview(Transform root){
    Layout();
    reviewPanel=new GameObject("CustomerReview");
    reviewPanel.transform.SetParent(root,false);
    var rt=reviewPanel.AddComponent<RectTransform>();
    rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
    rt.anchoredPosition=new Vector2(0,96); rt.sizeDelta=new Vector2(600,296);
    reviewPanel.AddComponent<Image>().color=new Color(.07f,.1f,.16f,.93f);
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
    timer-=Time.deltaTime; if(timer>0f) return; timer=0.1f; // 10 Hz text
    var d=SaveSystem.Data;
    if(moneyText) moneyText.text=ArabicShaper.Shape($"{d.money} ج.م");
    if(ratingText) ratingText.text=ArabicShaper.Shape(
      $"★ {d.rating:0.00}  مستوى {d.level}");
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
      camText.text=ArabicShaper.Shape(mode+lights+foot);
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
}
