using System; using System.Collections.Generic; using UnityEngine; using OjolEgypt.Core; using OjolEgypt.Economy;
namespace OjolEgypt.Jobs {
 public enum JobType { Food, Passenger, Parcel, Grocery, Pharmacy, Document, Flower, FurnitureHelp }
 public enum JobStage { Offered, ToPickup, WaitingPickup, ToDropoff, Done, Failed }
 [Serializable] public class Job {
  public int id; public JobType type; public JobStage stage=JobStage.Offered;
  public Vector3 pickup, dropoff; public string pickupName, dropoffName, customerName, note;
  public int pay; public float timeLimit, timeLeft; public float distanceKm;
 }
 public class JobSystem : MonoBehaviour {
  public static JobSystem I; public List<Job> Offers=new List<Job>(); public Job Active;
  public Transform player; public float arriveRadius=4f;
  public event Action<Job> OnOffer, OnStageChanged, OnCompleted;
  static readonly string[] Shops={"كشري أبو طارق","مطعم البرنس","قهوة الفيشاوي","صيدلية العزبي","سوبر ماركت أولاد رجب","محل عصير قصب","فرن بلدي","محل موبايلات","مكتبة الشروق","حلواني العبد"};
  static readonly string[] People={"أستاذ محمود","الحاجة فاطمة","كريم","نورهان","عم سيد","أم أحمد","يوسف","مريم","الحاج حسن","سارة"};
  int nextId=1; float offerTimer;
  void Awake(){ I=this; }
  void Update(){
    offerTimer-=Time.deltaTime;
    if(Active==null && Offers.Count<4 && offerTimer<=0f){ GenerateOffer(); offerTimer=UnityEngine.Random.Range(4f,9f); }
    if(Active!=null){
      Active.timeLeft-=Time.deltaTime;
      if(Active.timeLeft<=0f && Active.stage!=JobStage.Done){ /* soft fail: pay halved, no harsh punishment */ Active.pay/=2; Active.timeLeft=9999f; }
      Vector3 target=Active.stage==JobStage.ToPickup?Active.pickup:Active.dropoff;
      if(player && Vector3.Distance(player.position,target)<arriveRadius) Advance();
    }
  }
  public Job GenerateOffer(){
    var j=new Job{ id=nextId++, type=(JobType)UnityEngine.Random.Range(0,8),
      pickup=RandomPoint(), dropoff=RandomPoint(),
      pickupName=Shops[UnityEngine.Random.Range(0,Shops.Length)],
      dropoffName="شارع "+UnityEngine.Random.Range(1,90), customerName=People[UnityEngine.Random.Range(0,People.Length)] };
    j.distanceKm=Vector3.Distance(j.pickup,j.dropoff)/1000f;
    float urgency=UnityEngine.Random.value;
    j.pay=EconomySystem.JobPay(j.distanceKm,urgency,UnityEngine.Random.Range(0,25));
    j.timeLimit=j.timeLeft=180f+j.distanceKm*240f; // generous timer
    j.note=j.type switch{ JobType.Food=>"الأكل سخن، متتأخرش", JobType.Passenger=>"سواقة هادية لو سمحت", JobType.Parcel=>"خلي بالك، قابل للكسر", _=>"شكرًا يا كابتن" };
    Offers.Add(j); OnOffer?.Invoke(j); return j;
  }
  Vector3 RandomPoint(){ float a=UnityEngine.Random.Range(0f,Mathf.PI*2f), r=UnityEngine.Random.Range(60f,420f);
    Vector3 c=player?player.position:Vector3.zero; return new Vector3(c.x+Mathf.Cos(a)*r,0f,c.z+Mathf.Sin(a)*r); }
  public void Accept(Job j){ if(Active!=null) return; Offers.Remove(j); Active=j; j.stage=JobStage.ToPickup; OnStageChanged?.Invoke(j); }
  public void Decline(Job j)=>Offers.Remove(j); // no penalty for declining
  void Advance(){
    if(Active.stage==JobStage.ToPickup){ Active.stage=JobStage.ToDropoff; OnStageChanged?.Invoke(Active); }
    else if(Active.stage==JobStage.ToDropoff) Complete();
  }
  void Complete(){
    var j=Active; j.stage=JobStage.Done;
    int tip = j.timeLeft>j.timeLimit*0.4f ? UnityEngine.Random.Range(5,30) : 0;
    EconomySystem.Earn(j.pay+tip,"job "+j.type);
    EconomySystem.AddXp(20+Mathf.RoundToInt(j.distanceKm*15f));
    var d=SaveSystem.Data; d.jobsDone++; d.rating=Mathf.Clamp(d.rating+(tip>0?0.02f:-0.01f),3.5f,5f); SaveSystem.Save();
    OnCompleted?.Invoke(j); Active=null;
  }
 }
}
