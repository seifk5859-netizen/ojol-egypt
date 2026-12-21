using System; using System.Collections.Generic; using UnityEngine;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Vehicle; using OjolEgypt.World;
namespace OjolEgypt.Systems {
 // Poll-based achievements over PlayerData stats; unlocked ids persist in the save.
 // Also accumulates distance / top speed / rain km from the bike while riding.
 public class Achievements : MonoBehaviour {
 public static Achievements I;
 public MotorbikeController bike;
 public event Action<string> OnUnlocked;
 public class Def { public string id,title,icon; public int reward; public Func<PlayerData,bool> done;
  public Func<PlayerData,float> prog; public float target; // p213 gallery progress
  public Def(string i,string t,int r,Func<PlayerData,bool> f,string ic,Func<PlayerData,float> pr,float tg)
  {id=i;title=t;reward=r;done=f;icon=ic;prog=pr;target=tg;} }
 public static readonly List<Def> All=new List<Def>{
  new Def("first_job","أول طلب ",50,d=>d.jobsDone>=1,"★",d=>d.jobsDone,1),
  new Def("jobs_10","معروف في الحتة (١٠ طلبات)",100,d=>d.jobsDone>=10,"▣",d=>d.jobsDone,10),
  new Def("jobs_50","أسطورة الدليفري (٥٠ طلب)",400,d=>d.jobsDone>=50,"⚑",d=>d.jobsDone,50),
  new Def("money_1000","أول ألف جنيه ",50,d=>d.money>=1000,"●",d=>d.money,1000),
  new Def("money_5000","خمسة آلاف في الجيب ",250,d=>d.money>=5000,"●",d=>d.money,5000),
  new Def("level_5","وصلت مستوى ٥ ★",150,d=>d.level>=5,"★",d=>d.level,5),
  new Def("day_3","٣ أيام شغل ورا بعض",75,d=>d.day>=3,"☾",d=>d.day,3),
  new Def("day_7","أسبوع كامل في الشارع",200,d=>d.day>=7,"☾",d=>d.day,7),
  new Def("dist_10","لفّيت ١٠ كم بالموتوسيكل",75,d=>d.distanceKm>=10f,"▲",d=>d.distanceKm,10),
  new Def("dist_50","٥٠ كم على الطريق ",300,d=>d.distanceKm>=50f,"▲",d=>d.distanceKm,50),
  new Def("speed_80","عدّيت ٨٠ كم/س ",100,d=>d.topSpeedKmh>=80f,"◉",d=>d.topSpeedKmh,80),
  new Def("speed_100","١٠٠ كم/س! يا وحش ",250,d=>d.topSpeedKmh>=100f,"◉",d=>d.topSpeedKmh,100),
  new Def("rain_2","سوّقت ٢ كم في المطر ",150,d=>d.rainKm>=2f,"☂",d=>d.rainKm,2),
  new Def("eat_5","زبون دائم عند الكشري ",75,d=>d.mealsEaten>=5,"☺",d=>d.mealsEaten,5),
  new Def("sleep_3","نمت وصحيت فايق ٣ مرات ",75,d=>d.sleeps>=3,"☾",d=>d.sleeps,3),
  new Def("house_1","بيتك كبر ",200,d=>d.houseTier>=1,"⌂",d=>d.houseTier,1),
  new Def("bike_2","موتوسيكل أحسن بكتير ",200,d=>d.bikeTier>=2,"⚙",d=>d.bikeTier,2),
  new Def("rating_5","تقييم ٥ نجوم بعد ١٠ طلبات ",200,d=>d.jobsDone>=10&&d.rating>=4.99f,"★",d=>Mathf.Min(d.jobsDone,10),10),
  new Def("first_fine","أول مخالفة… معلش يا كابتن ",25,d=>d.fines>=1,"⚑",d=>d.fines,1),
 };
 float pollTimer, saveTimer; bool dirty;
 void Awake(){ I=this; }
 public bool IsUnlocked(string id)=>SaveSystem.Data.achievements.Contains(id);
 public int UnlockedCount=>SaveSystem.Data.achievements.Count;
 void Update(){
  var d=SaveSystem.Data;
  if(bike&&bike.SpeedKmh>2f){ float km=bike.SpeedKmh/3600f*Time.deltaTime;
  d.distanceKm+=km; if(WeatherSystem.I&&WeatherSystem.I.IsRain) d.rainKm+=km;
  if(bike.SpeedKmh>d.topSpeedKmh) d.topSpeedKmh=bike.SpeedKmh; dirty=true; }
  pollTimer-=Time.deltaTime; saveTimer-=Time.deltaTime;
  if(pollTimer<=0f){ pollTimer=1f; Check(); }
  if(dirty&&saveTimer<=0f){ saveTimer=10f; dirty=false; SaveSystem.Save(); }
 }
 public void Check(){
  var d=SaveSystem.Data;
  foreach(var def in All){
  if(d.achievements.Contains(def.id)||!def.done(d)) continue;
  d.achievements.Add(def.id); SaveSystem.Save();
  EconomySystem.Earn(def.reward,"achievement "+def.id);
  if(UI.Toast.I) UI.Toast.I.Show($" إنجاز: {def.title} +{def.reward} ج.م");
  if(AudioManager.I) AudioManager.I.Cash();
  OnUnlocked?.Invoke(def.id);
  }
 }
 }
}
