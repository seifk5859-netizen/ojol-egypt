using UnityEngine; using UnityEngine.UI; using OjolEgypt.Core; using OjolEgypt.Jobs; using OjolEgypt.Vehicle;
namespace OjolEgypt.UI {
 public class HUD : MonoBehaviour {
  public Text moneyText, ratingText, speedText, clockText, jobText, fuelText;
  public Slider fuelBar, staminaBar, bikeBar;
  public MotorbikeController bike; public JobSystem jobs;
  float timer;
  void Update(){ timer-=Time.deltaTime; if(timer>0f) return; timer=0.1f; // 10 Hz is plenty for text/bars
    var d=SaveSystem.Data;
    if(moneyText) moneyText.text=ArabicShaper.Shape($"{d.money} ج.م");
    if(ratingText) ratingText.text=ArabicShaper.Shape($"★ {d.rating:0.00}  مستوى {d.level}");
    if(speedText&&bike) speedText.text=ArabicShaper.Shape($"{bike.SpeedKmh:0} كم/س");
    if(clockText){ int h=(int)d.dayTime, m=(int)((d.dayTime-h)*60); clockText.text=ArabicShaper.Shape($"يوم {d.day}  {h:00}:{m:00}"); }
    if(fuelBar) fuelBar.value=d.fuel/100f;
    if(staminaBar) staminaBar.value=d.stamina/100f;
    if(bikeBar) bikeBar.value=d.bikeHealth/100f;
    var js=jobs?jobs:JobSystem.I;
    if(jobText) jobText.text = ArabicShaper.Shape(js&&js.Active!=null
      ? (js.Active.stage==JobStage.ToPickup? $"استلم من: {js.Active.pickupName}" : js.Active.stage==JobStage.WaitingPickup? $"استنى الاستلام من: {js.Active.pickupName}" : $"وصّل لـ: {js.Active.customerName} - {js.Active.dropoffName}")
        + $"  |  {js.Active.pay} ج.م  |  {Mathf.Max(0,(int)js.Active.timeLeft)} ث"
      : "افتح الموبايل واختار طلب 📱");
  }
 }
}
