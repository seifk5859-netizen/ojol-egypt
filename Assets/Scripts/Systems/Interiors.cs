using UnityEngine; using OjolEgypt.Core; using OjolEgypt.Economy;
namespace OjolEgypt.Systems {
 // Enterable places: walk/ride into marker -> interior room teleports, services inside.
 public class Place : MonoBehaviour {
  public string placeName; public Vector3 interiorPos; public string service; // fuel/repair/food/rest/customize/house
  public Transform player; float cooldown;
  void Update(){ cooldown-=Time.deltaTime;
   if(player&&cooldown<=0&&Vector3.Distance(player.position,transform.position)<3.2f){ cooldown=3f; Enter(); } }
  void Enter(){ var d=SaveSystem.Data; string msg="";
   switch(service){
    case "fuel": int cost=Mathf.RoundToInt((100f-d.fuel)*1f); if(EconomySystem.Spend(cost)){d.fuel=100f;msg="فوّلت بنزين ⛽";} break;
    case "repair": int rc=EconomySystem.RepairCost(100f-d.bikeHealth); if(EconomySystem.Spend(rc)){d.bikeHealth=100f;msg="الموتوسيكل اتصلح 🔧";} break;
    case "food": if(EconomySystem.Spend(40)){d.stamina=100f;msg="أكلت وشربت، طاقتك كاملة 🍲";} break;
    case "rest": d.stamina=100f; d.dayTime=7f; d.day++; msg="نمت وصحيت فايق ☀️"; break;
    case "customize": d.outfit=(d.outfit+1)%6; msg="غيّرت اللبس 👕"; break;
    case "house": int hc=800*(d.houseTier+1); if(d.houseTier<3&&EconomySystem.Spend(hc)){d.houseTier++;msg="بيتك كبر 🏠";} else msg="البيت في أعلى مستوى"; break;
   }
   SaveSystem.Save(); Debug.Log(placeName+": "+msg);
   if(AudioManager.I) AudioManager.I.Click();
   if(UI.Toast.I) UI.Toast.I.Show(placeName+" — "+msg);
  }
 }
}
