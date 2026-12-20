using UnityEngine; using UnityEngine.UI; using OjolEgypt.Jobs;
namespace OjolEgypt.UI {
 // In-game phone: job offers with NET profit shown before accepting (anti-grind transparency).
 public class PhoneUI : MonoBehaviour {
  public GameObject panel; public Transform listRoot; public GameObject offerPrefab;
  void OnEnable(){ Refresh(); }
  public void Toggle(){ if(!panel) return; panel.SetActive(!panel.activeSelf); if(panel.activeSelf) Refresh(); }
  public void Refresh(){
    if(!listRoot||!offerPrefab) return;
    foreach(Transform c in listRoot) Destroy(c.gameObject);
    if(JobSystem.I==null) return;
    foreach(var j in JobSystem.I.Offers){
      var go=Instantiate(offerPrefab,listRoot);
      var txt=go.GetComponentInChildren<Text>();
      int fuelCost=Mathf.RoundToInt(j.distanceKm*4f);
      if(txt) txt.text=ArabicShaper.Shape($"{Icon(j.type)} {j.pickupName} ← {j.customerName}\n{j.distanceKm:0.0} كم | الأجر {j.pay} ج.م | صافي تقريبي {j.pay-fuelCost} ج.م\n\"{j.note}\"");
      var btns=go.GetComponentsInChildren<Button>();
      if(btns.Length>0) btns[0].onClick.AddListener(()=>{ JobSystem.I.Accept(j); Toggle(); });
      if(btns.Length>1) btns[1].onClick.AddListener(()=>{ JobSystem.I.Decline(j); Refresh(); });
    }
  }
  static string Icon(JobType t)=>t switch{JobType.Food=>"🍔",JobType.Passenger=>"🧍",JobType.Parcel=>"📦",
    JobType.Grocery=>"🛒",JobType.Pharmacy=>"💊",JobType.Document=>"✉️",JobType.Flower=>"🌹",_=>"🛋️"};
 }
}
