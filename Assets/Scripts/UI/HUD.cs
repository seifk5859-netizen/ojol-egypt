using UnityEngine; using UnityEngine.UI; using OjolEgypt.Core; using OjolEgypt.Jobs; using OjolEgypt.Vehicle;
namespace OjolEgypt.UI {
 public class HUD : MonoBehaviour {
  public Text moneyText, ratingText, speedText, clockText, jobText, fuelText;
  public Slider fuelBar, staminaBar, bikeBar;
  public MotorbikeController bike; public JobSystem jobs;
  void Update(){
    var d=SaveSystem.Data;
    if(moneyText) moneyText.text=$"{d.money} ج.م";
    if(ratingText) ratingText.text=$"★ {d.rating:0.00}  مستوى {d.level}";
    if(speedText&&bike) speedText.text=$"{bike.SpeedKmh:0} كم/س";
    if(clockText){ int h=(int)d.dayTime, m=(int)((d.dayTime-h)*60); clockText.text=$"يوم {d.day}  {h:00}:{m:00}"; }
    if(fuelBar) fuelBar.value=d.fuel/100f;
    if(staminaBar) staminaBar.value=d.stamina/100f;
    if(bikeBar) bikeBar.value=d.bikeHealth/100f;
    if(jobText) jobText.text = jobs&&jobs.Active!=null
      ? (jobs.Active.stage==JobStage.ToPickup? $"استلم من: {jobs.Active.pickupName}" : $"وصّل لـ: {jobs.Active.customerName} - {jobs.Active.dropoffName}")
        + $"  |  {jobs.Active.pay} ج.م  |  {Mathf.Max(0,(int)jobs.Active.timeLeft)} ث"
      : "افتح الموبايل واختار طلب 📱";
  }
 }
}
