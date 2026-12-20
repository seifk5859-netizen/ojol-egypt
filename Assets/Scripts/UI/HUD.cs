using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Jobs; using OjolEgypt.Player;
using OjolEgypt.Vehicle;
namespace OjolEgypt.UI {
 // Phase 11 HUD: camera-mode + lights indicator, surge banner (area,
 // multiplier, countdown, distance), richer job line (stop x/y, fragile
 // integrity timer, care %, surge tag, reverse/handbrake/wheelie state),
 // and the customer review card that pops after each delivery (stars,
 // the customer's own words, pay) and auto-dismisses / tap to close.
 public class HUD : MonoBehaviour {
  public Text moneyText, ratingText, speedText, clockText, jobText, fuelText;
  public Text camText, surgeText;
  public Slider fuelBar, staminaBar, bikeBar;
  public MotorbikeController bike; public JobSystem jobs;
  public PlayerController player;
  float timer, reviewTimer;
  GameObject reviewPanel; Text reviewTitle, reviewBody;
  Job reviewJob; Button[] replyBtns; // phase 12 rating dialogue

  public void BuildReview(Transform root){
    reviewPanel=new GameObject("CustomerReview");
    reviewPanel.transform.SetParent(root,false);
    var rt=reviewPanel.AddComponent<RectTransform>();
    rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
    rt.anchoredPosition=new Vector2(0,120); rt.sizeDelta=new Vector2(660,330);
    reviewPanel.AddComponent<Image>().color=new Color(.07f,.1f,.16f,.95f);
    // (no whole-panel close button: reply buttons need the clicks; tap
    //  outside / wait for auto-dismiss, longer now so dialogue is usable)
    reviewTitle=Bootstrap.Txt(reviewPanel.transform,"",38,
      new Vector2(.5f,1),new Vector2(0,-52),new Color(1f,.85f,.25f));
    reviewBody=Bootstrap.Txt(reviewPanel.transform,"",28,
      new Vector2(.5f,.5f),new Vector2(0,-18),Color.white);
    reviewBody.horizontalOverflow=HorizontalWrapMode.Wrap;
    reviewBody.verticalOverflow=VerticalWrapMode.Overflow;
    reviewBody.rectTransform.sizeDelta=new Vector2(600,150);
    string[] labels={"شكرًا يا فندم 🙏","آسف، هتحسن","أوعدك بالأحسن"};
    replyBtns=new Button[3];
    for(int i=0;i<3;i++){ int c=i;
      var b=Bootstrap.Btn(reviewPanel.transform,labels[i],new Vector2(.5f,0),
        new Vector2(-215+i*215,52),new Vector2(200,72),
        new Color(.16f,.34f,.52f,.95f));
      b.gameObject.name="ReviewReply"+i;
      var t=b.GetComponentInChildren<Text>(); if(t) t.fontSize=24;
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
      $"💬 {reviewJob.customerName}: «{line}»\nتقييمك العام {SaveSystem.Data.rating:0.00} ★");
    foreach(var b in replyBtns) if(b) b.gameObject.SetActive(false);
    reviewTimer=4f; }
  void ShowReview(Job j,int stars,string text){
    if(!reviewPanel) return;
    string starLine="";
    for(int i=0;i<5;i++) starLine+=i<stars?"★":"☆";
    reviewJob=j;
    reviewTitle.text=ArabicShaper.Shape($"{starLine}  تقييم {j.customerName}");
    string extra=(j.earlyBonus>0?$"  •  ⏱️ بونص بدري +{j.earlyBonus}":"")
      +(j.tipPaid>0?$"  •  بقشيش +{j.tipPaid}":"")
      +(j.chainBonusPaid>0?$"  •  🔗 سلسلة +{j.chainBonusPaid}":"");
    reviewBody.text=ArabicShaper.Shape(
      $"«{text}»\n+{j.pay} ج.م{extra}\nتقييمك العام {SaveSystem.Data.rating:0.00} ★ — رد عليه:");
    foreach(var b in replyBtns) if(b) b.gameObject.SetActive(true);
    reviewPanel.SetActive(true);
    reviewPanel.transform.SetAsLastSibling();
    reviewTimer=12f; // time to read + reply
  }
  void OnDestroy(){ var js=jobs?jobs:JobSystem.I;
    if(js) js.OnCustomerReview-=ShowReview; }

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
        :bike.HandbrakeOn?"  🅿️"
        :bike.WheelieAmount>0.4f?"  🐴"
        :bike.StoppieAmount>0.4f?"  🔥":"";
      speedText.text=ArabicShaper.Shape(
        $"{bike.SpeedKmh:0} كم/س{state}");
    }
    if(clockText){ int h=(int)d.dayTime, m=(int)((d.dayTime-h)*60);
      clockText.text=ArabicShaper.Shape($"يوم {d.day}  {h:00}:{m:00}"); }
    if(fuelBar) fuelBar.value=d.fuel/100f;
    if(staminaBar) staminaBar.value=d.stamina/100f;
    if(bikeBar) bikeBar.value=d.bikeHealth/100f;
    if(camText){
      string mode=player&&player.Rig?player.Rig.ModeLabel:"";
      string lights=bike&&bike.LightsOn?"  💡":"";
      string foot=player&&!player.Riding?"  🚶":"";
      camText.text=ArabicShaper.Shape(mode+lights+foot);
    }
    var js=jobs?jobs:JobSystem.I;
    if(surgeText){
      if(js&&js.SurgeActive){
        float dist=player?Vector3.Distance(player.transform.position,
                                           js.SurgeCenter):0f;
        surgeText.text=ArabicShaper.Shape(
          $"⚡ طلب عالي في {js.SurgeName} ×{js.SurgeMul:0.0} — " +
          $"{Mathf.Max(0,(int)js.SurgeTimeLeft)} ث" +
          (dist>js.SurgeRadius?$"  •  على بعد {dist:0} م":"  •  إنت جواها! 🔥"));
        surgeText.gameObject.SetActive(true);
      } else surgeText.gameObject.SetActive(false);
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
        if(a.isChain) surge+=$"  |  🔗 سلسلة ×{a.chainIndex}";
        if(!a.late&&a.timeLimit>0&&a.timeLeft/a.timeLimit>0.4f)
          surge+="  |  ⏱️ بونص بدري متاح";
        jobText.text=ArabicShaper.Shape(
          $"{head}{stops}  |  {a.pay} ج.م  |  " +
          $"{Mathf.Max(0,(int)a.timeLeft)} ث{fragile}{surge}");
      } else jobText.text=ArabicShaper.Shape("افتح الموبايل واختار طلب 📱");
    }
  }
 }
}
