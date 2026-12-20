using UnityEngine; using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Jobs;
namespace OjolEgypt.Systems {
 // Story chapters + rotating daily quest + weekly target (phase 6B).
 // Fixes vs the old version: story rewards are actually PAID (they were only
 // displayed), the daily quest rotates through 8 kinds instead of always
 // "5 jobs", progress survives restarts, and the text refreshes when the
 // in-game day rolls over (sleep/midnight), not only on job completion.
 // Persistence: PlayerData has no quest fields and SaveSystem is outside this
 // pass, so quest state lives in PlayerPrefs; a jobsDone regression (save
 // reset) clears it. Long-term these belong in PlayerData.
 public class QuestSystem : MonoBehaviour {
  public static QuestSystem I;
  public string CurrentText="", StoryText="", DailyText="", WeeklyText="";
  static readonly (int jobs,string text,int reward)[] Story={
   (1,"أول طلب: وصّل أول أوردر واثبت نفسك",100),
   (5,"خمس طلبات: بقيت معروف في الحتة",250),
   (15,"١٥ طلب: اشتري موتوسيكل أحسن من الورشة",600),
   (30,"٣٠ طلب: افتح بيت أكبر",1200),
   (60,"٦٠ طلب: أسطورة الدليفري في الحي",3000),
   (100,"١٠٠ طلب: اسمك بقى علامة في المدينة",5000),
   (150,"١٥٠ طلب: ملك الدليفري بلا منازع",8000)};
  enum DailyKind { Jobs, Earnings, Passengers, Food, Night, Rush, Careful, BigJob }
  // kind, target, reward, label — ~one focused session each, reward ~= 3 jobs
  static readonly (DailyKind kind,int target,int reward,string label)[] DailyPool={
   (DailyKind.Jobs,5,200,"وصّل ٥ طلبات"),
   (DailyKind.Earnings,400,200,"اكسب ٤٠٠ ج.م من الطلبات"),
   (DailyKind.Passengers,3,180,"وصّل ٣ ركاب"),
   (DailyKind.Food,4,180,"وصّل ٤ طلبات أكل"),
   (DailyKind.Night,3,250,"اشتغل وردية ليل: ٣ طلبات بالليل"),
   (DailyKind.Rush,3,220,"٣ طلبات في وقت الذروة"),
   (DailyKind.Careful,3,200,"٣ طلبات من غير ما تبهدل الحاجة/الراكب"),
   (DailyKind.BigJob,1,250,"خلّص طلب كبير (VIP أو عزومة)")};
  const int WeeklyTarget=25, WeeklyReward=750;
  const string P="ojol.quest.";
  bool subscribed; float pollTimer;
  void Awake(){ I=this; Load(); Refresh(); }
  void OnDestroy(){ if(subscribed&&JobSystem.I) JobSystem.I.OnCompleted-=OnJob; }
  void Update(){
   if(!subscribed&&JobSystem.I){ JobSystem.I.OnCompleted+=OnJob; subscribed=true; }
   pollTimer-=Time.deltaTime;
   if(pollTimer<=0f){ pollTimer=1f;
     if(SaveSystem.Data.day!=PlayerPrefs.GetInt(P+"dailyDay",-1)) Refresh(); }
  }
  void Load(){
   var d=SaveSystem.Data;
   // save was reset (jobsDone went backwards): quest state must follow
   if(d.jobsDone<PlayerPrefs.GetInt(P+"lastJobs",0)){
     foreach(var k in new[]{"storyClaimed","dailyDay","dailyKind","dailyProgress",
       "dailyClaimed","weeklyStart","weeklyBase","weeklyClaimed"}) PlayerPrefs.DeleteKey(P+k); }
   PlayerPrefs.SetInt(P+"lastJobs",d.jobsDone);
   if(!PlayerPrefs.HasKey(P+"storyClaimed")){ // migrate old saves: chapters
     int passed=0; foreach(var s in Story) if(d.jobsDone>=s.jobs) passed++;
     PlayerPrefs.SetInt(P+"storyClaimed",passed); } // already passed = claimed, no windfall
   PlayerPrefs.Save();
  }
  void OnJob(Job j){
   var d=SaveSystem.Data; EnsureDaily(d);
   var def=DailyPool[PlayerPrefs.GetInt(P+"dailyKind",0)];
   int add=def.kind switch{
     DailyKind.Jobs=>1,
     DailyKind.Earnings=>j.pay,
     DailyKind.Passengers=>(j.type==JobType.Passenger||j.type==JobType.VipPassenger)?1:0,
     DailyKind.Food=>j.type==JobType.Food||j.type==JobType.Catering?1:0,
     DailyKind.Night=>j.night?1:0,
     DailyKind.Rush=>j.rush?1:0,
     DailyKind.Careful=>(j.fragile||j.type==JobType.Passenger||j.type==JobType.VipPassenger)
                        &&j.careScore>=0.9f&&!j.late?1:0,
     DailyKind.BigJob=>(j.type==JobType.VipPassenger||j.type==JobType.Catering)?1:0,
     _=>0 };
   if(add>0) PlayerPrefs.SetInt(P+"dailyProgress",
     PlayerPrefs.GetInt(P+"dailyProgress",0)+add);
   PlayerPrefs.SetInt(P+"lastJobs",d.jobsDone); PlayerPrefs.Save();
   Refresh();
  }
  void EnsureDaily(PlayerData d){
   if(PlayerPrefs.GetInt(P+"dailyDay",-1)==d.day) return;
   int kind=Mathf.Abs(d.day)%DailyPool.Length;
   if(DailyPool[kind].kind==DailyKind.BigJob&&d.level<2) kind=0; // not unlockable yet
   PlayerPrefs.SetInt(P+"dailyDay",d.day);
   PlayerPrefs.SetInt(P+"dailyKind",kind);
   PlayerPrefs.SetInt(P+"dailyProgress",0);
   PlayerPrefs.SetInt(P+"dailyClaimed",0);
   PlayerPrefs.Save();
  }
  void Reward(int amount,string msg){
   EconomySystem.Earn(amount,"quest");
   if(UI.Toast.I) UI.Toast.I.Show(msg);
   if(AudioManager.I) AudioManager.I.Cash();
  }
  void Refresh(){
   var d=SaveSystem.Data; EnsureDaily(d);
   // story chapters: pay each crossed chapter exactly once
   int claimed=PlayerPrefs.GetInt(P+"storyClaimed",0);
   while(claimed<Story.Length&&d.jobsDone>=Story[claimed].jobs){
     Reward(Story[claimed].reward,$"📖 فصل جديد خلص! +{Story[claimed].reward} ج.م — {Story[claimed].text}");
     claimed++; PlayerPrefs.SetInt(P+"storyClaimed",claimed); }
   StoryText=claimed<Story.Length
     ? $"قصة: {Story[claimed].text} ({d.jobsDone}/{Story[claimed].jobs})"
     : "قصة: خلصت كل الفصول، إنت الأسطورة 👑";
   // daily quest
   var def=DailyPool[PlayerPrefs.GetInt(P+"dailyKind",0)];
   int progress=PlayerPrefs.GetInt(P+"dailyProgress",0);
   bool dailyDone=progress>=def.target;
   if(dailyDone&&PlayerPrefs.GetInt(P+"dailyClaimed",0)==0){
     PlayerPrefs.SetInt(P+"dailyClaimed",1);
     Reward(def.reward,$"✅ مهمة اليوم خلصت! +{def.reward} ج.م"); }
   DailyText=dailyDone?"مهمة اليوم خلصت ✓"
     :$"مهمة اليوم: {def.label} ({Mathf.Min(progress,def.target)}/{def.target}) — {def.reward} ج.م";
   // weekly target: 25 jobs inside a rolling 7-day window
   int wStart=PlayerPrefs.GetInt(P+"weeklyStart",-1);
   if(wStart<0||d.day>=wStart+7){
     wStart=d.day; PlayerPrefs.SetInt(P+"weeklyStart",wStart);
     PlayerPrefs.SetInt(P+"weeklyBase",d.jobsDone);
     PlayerPrefs.SetInt(P+"weeklyClaimed",0); }
   int wProgress=d.jobsDone-PlayerPrefs.GetInt(P+"weeklyBase",d.jobsDone);
   if(wProgress>=WeeklyTarget&&PlayerPrefs.GetInt(P+"weeklyClaimed",0)==0){
     PlayerPrefs.SetInt(P+"weeklyClaimed",1);
     Reward(WeeklyReward,$"🏆 هدف الأسبوع خلص! +{WeeklyReward} ج.م"); }
   WeeklyText=wProgress>=WeeklyTarget?"هدف الأسبوع خلص ✓"
     :$"هدف الأسبوع: {WeeklyTarget} طلب ({wProgress}/{WeeklyTarget}) — {WeeklyReward} ج.م";
   PlayerPrefs.Save();
   CurrentText=claimed<Story.Length?StoryText+"  |  "+DailyText
                                   :DailyText+"  |  "+WeeklyText;
  }
 }
}
