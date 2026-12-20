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

  public void BuildReview(Transform root){
    reviewPanel=new GameObject("CustomerReview");
    reviewPanel.transform.SetParent(root,false);
    var rt=reviewPanel.AddComponent<RectTransform>();
    rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
    rt.anchoredPosition=new Vector2(0,120); rt.sizeDelta=new Vector2(640,240);
    reviewPanel.AddComponent<Image>().color=new Color(.07f,.1f,.16f,.95f);
    var btn=reviewPanel.AddComponent<Button>();
    btn.onClick.AddListener(()=>reviewPanel.SetActive(false));
    reviewTitle=Bootstrap.Txt(reviewPanel.transform,"",38,
      new Vector2(.5f,1),new Vector2(0,-52),new Color(1f,.85f,.25f));
    reviewBody=Bootstrap.Txt(reviewPanel.transform,"",28,
      new Vector2(.5f,.5f),new Vector2(0,-18),Color.white);
    reviewBody.horizontalOverflow=HorizontalWrapMode.Wrap;
    reviewBody.verticalOverflow=VerticalWrapMode.Overflow;
    reviewBody.rectTransform.sizeDelta=new Vector2(580,130);
    reviewPanel.SetActive(false);
    var js=jobs?jobs:JobSystem.I;
    if(js) js.OnCustomerReview+=ShowReview;
  }
  void ShowReview(Job j,int stars,string text){
    if(!reviewPanel) return;
    string starLine="";
    for(int i=0;i<5;i++) starLine+=i<stars?"★":"☆";
    reviewTitle.text=ArabicShaper.Shape($"{starLine}  تقييم {j.customerName}");
    reviewBody.text=ArabicShaper.Shape(
      $"«{text}»\n+{j.pay} ج.م  •  تقييمك العام {SaveSystem.Data.rating:0.00} ★");
    reviewPanel.SetActive(true);
    reviewPanel.transform.SetAsLastSibling();
    reviewTimer=5f;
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
        jobText.text=ArabicShaper.Shape(
          $"{head}{stops}  |  {a.pay} ج.م  |  " +
          $"{Mathf.Max(0,(int)a.timeLeft)} ث{fragile}{surge}");
      } else jobText.text=ArabicShaper.Shape("افتح الموبايل واختار طلب 📱");
    }
  }
 }
}
