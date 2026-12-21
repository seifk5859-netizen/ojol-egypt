using System.Collections.Generic; using UnityEngine;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Jobs;
namespace OjolEgypt.Systems {
 // Phase213 BIG LEAP 19 (progression): quest BOARD data — 3 daily quests
 // (rotating kinds), 3 weekly targets (jobs/earnings/distance), story
 // chapter, daily-claim streak + 7-day calendar, tomorrow preview.
 // Was: one daily + one weekly as a single HUD text line. Rewards are
 // paid exactly once per quest (claimed flags), progress persists in
 // PlayerPrefs, a save reset (jobsDone regression) clears quest state.
 public class QuestSystem : MonoBehaviour {
  public static QuestSystem I;
  public string CurrentText="", StoryText="", DailyText="", WeeklyText="";
  public struct QuestInfo{ public string label,icon; public int progress,target,reward; public bool done; }
  public readonly List<QuestInfo> DailyQuests=new List<QuestInfo>();
  public readonly List<QuestInfo> WeeklyQuests=new List<QuestInfo>();
  public QuestInfo StoryQuest; public bool StoryAllDone;
  public int Streak, BestStreak; public readonly bool[] Calendar=new bool[7];
  public string TomorrowLabel="";
  static readonly (int jobs,string text,int reward)[] Story={
   // p221: guide rewards only -- StoryDialogue chapters already pay the
   // milestone cash; paying both bought every upgrade in ~28 jobs.
   (1,"أول طلب: وصّل أول أوردر واثبت نفسك",25),
   (5,"خمس طلبات: بقيت معروف في الحتة",50),
   (15,"١٥ طلب: اشتري موتوسيكل أحسن من الورشة",75),
   (30,"٣٠ طلب: افتح بيت أكبر",100),
   (60,"٦٠ طلب: أسطورة الدليفري في الحي",150),
   (100,"١٠٠ طلب: اسمك بقى علامة في المدينة",250),
   (150,"١٥٠ طلب: ملك الدليفري بلا منازع",400)};
  enum DailyKind { Jobs, Earnings, Passengers, Food, Night, Rush, Careful, BigJob }
  static readonly (DailyKind kind,int target,int reward,string label,string icon)[] DailyPool={
   // p221: a game day is 12 real minutes, so these repeat ~5x/hour;
   // rewards 50-90 (was 180-250) keep them a bonus, not the salary.
   (DailyKind.Jobs,5,70,"وصّل ٥ طلبات","▣"),
   (DailyKind.Earnings,600,70,"اكسب ٦٠٠ ج.م من الطلبات","●"),
   (DailyKind.Passengers,3,60,"وصّل ٣ ركاب","☺"),
   (DailyKind.Food,4,60,"وصّل ٤ طلبات أكل","◉"),
   (DailyKind.Night,3,90,"وردية ليل: ٣ طلبات بالليل","☾"),
   (DailyKind.Rush,3,80,"٣ طلبات في وقت الذروة","▲"),
   (DailyKind.Careful,3,70,"٣ طلبات بحرص ومن غير تأخير","★"),
   (DailyKind.BigJob,1,90,"خلّص طلب كبير (VIP أو عزومة)","⚑")};
  static readonly (int target,int reward,string label,string icon)[] WeeklyDefs={
   (40,250,"٤٠ طلب في الأسبوع","▣"),
   (4500,300,"اكسب ٤٥٠٠ ج.م في الأسبوع","●"),
   (35,250,"امشِ ٣٥ كم بالموتوسيكل","▲")};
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
   if(d.jobsDone<PlayerPrefs.GetInt(P+"lastJobs",0)){
     foreach(var k in new[]{"storyClaimed","dailyDay","dailyKind","dailyProgress",
       "dailyClaimed","weeklyStart","weeklyBase","weeklyClaimed","dkind0","dkind1","dkind2",
       "dprog0","dprog1","dprog2","dclaim0","dclaim1","dclaim2","wEarn","wDistBase",
       "wclaim0","wclaim1","wclaim2","claimDays","bestStreak"}) PlayerPrefs.DeleteKey(P+k); }
   PlayerPrefs.SetInt(P+"lastJobs",d.jobsDone);
   if(!PlayerPrefs.HasKey(P+"storyClaimed")){
     int passed=0; foreach(var s in Story) if(d.jobsDone>=s.jobs) passed++;
     PlayerPrefs.SetInt(P+"storyClaimed",passed); }
   PlayerPrefs.Save();
  }
  static int AddFor(DailyKind kind,Job j)=>kind switch{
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
  void OnJob(Job j){
   var d=SaveSystem.Data; EnsureDaily(d); EnsureWeekly(d);
   for(int i=0;i<3;i++){
     var def=DailyPool[PlayerPrefs.GetInt(P+"dkind"+i,0)];
     int add=AddFor(def.kind,j);
     if(add>0) PlayerPrefs.SetInt(P+"dprog"+i,PlayerPrefs.GetInt(P+"dprog"+i,0)+add); }
   PlayerPrefs.SetInt(P+"wEarn",PlayerPrefs.GetInt(P+"wEarn",0)+j.pay);
   PlayerPrefs.SetInt(P+"lastJobs",d.jobsDone); PlayerPrefs.Save();
   Refresh();
  }
  static int[] KindsForDay(int day,int level){
   int n=DailyPool.Length; var ks=new[]{((day%n)+n)%n,((day+3)%n+n)%n,((day+5)%n+n)%n};
   for(int i=0;i<3;i++){
     if(DailyPool[ks[i]].kind==DailyKind.BigJob&&level<2) ks[i]=0;
     for(int k=0;k<i;k++) if(ks[i]==ks[k]) ks[i]=(ks[i]+1)%n; }
   return ks;
  }
  void EnsureDaily(PlayerData d){
   if(PlayerPrefs.GetInt(P+"dailyDay",-1)==d.day) return;
   var ks=KindsForDay(d.day,d.level);
   for(int i=0;i<3;i++){
     PlayerPrefs.SetInt(P+"dkind"+i,ks[i]);
     PlayerPrefs.SetInt(P+"dprog"+i,0);
     PlayerPrefs.SetInt(P+"dclaim"+i,0); }
   if(PlayerPrefs.HasKey(P+"dailyKind")){ // migrate old single daily
     int old=PlayerPrefs.GetInt(P+"dailyKind",0);
     for(int i=0;i<3;i++) if(ks[i]==old){
       PlayerPrefs.SetInt(P+"dprog"+i,PlayerPrefs.GetInt(P+"dailyProgress",0));
       PlayerPrefs.SetInt(P+"dclaim"+i,PlayerPrefs.GetInt(P+"dailyClaimed",0)); } }
   PlayerPrefs.SetInt(P+"dailyDay",d.day);
   PlayerPrefs.Save();
  }
  void EnsureWeekly(PlayerData d){
   int wStart=PlayerPrefs.GetInt(P+"weeklyStart",-1);
   if(wStart>=0&&d.day<wStart+7) return;
   PlayerPrefs.SetInt(P+"weeklyStart",d.day);
   PlayerPrefs.SetInt(P+"weeklyBase",d.jobsDone);
   PlayerPrefs.SetInt(P+"wEarn",0);
   PlayerPrefs.SetFloat(P+"wDistBase",d.distanceKm);
   for(int i=0;i<3;i++) PlayerPrefs.SetInt(P+"wclaim"+i,0);
   PlayerPrefs.Save();
  }
  void Reward(int amount,string msg){
   EconomySystem.Earn(amount,"quest");
   if(UI.Toast.I) UI.Toast.I.Show(msg);
   if(AudioManager.I) AudioManager.I.Cash();
  }
  void RecordClaimDay(int day){
   var days=new HashSet<int>();
   foreach(var s in PlayerPrefs.GetString(P+"claimDays","").Split(','))
     if(int.TryParse(s,out int v)) days.Add(v);
   days.Add(day);
   var list=new List<int>(days); list.Sort();
   if(list.Count>60) list.RemoveRange(0,list.Count-60);
   PlayerPrefs.SetString(P+"claimDays",string.Join(",",list));
  }
  void RefreshStreak(PlayerData d){
   var days=new HashSet<int>();
   foreach(var s in PlayerPrefs.GetString(P+"claimDays","").Split(','))
     if(int.TryParse(s,out int v)) days.Add(v);
   for(int i=0;i<7;i++) Calendar[i]=days.Contains(d.day-6+i);
   int cur=days.Contains(d.day)?d.day:d.day-1; Streak=0;
   while(days.Contains(cur)){ Streak++; cur--; }
   BestStreak=Mathf.Max(PlayerPrefs.GetInt(P+"bestStreak",0),Streak);
   PlayerPrefs.SetInt(P+"bestStreak",BestStreak);
  }
  public void Refresh(){
   var d=SaveSystem.Data; EnsureDaily(d); EnsureWeekly(d);
   int claimed=PlayerPrefs.GetInt(P+"storyClaimed",0);
   while(claimed<Story.Length&&d.jobsDone>=Story[claimed].jobs){
     Reward(Story[claimed].reward,$"فصل جديد خلص! +{Story[claimed].reward} ج.م — {Story[claimed].text}");
     claimed++; PlayerPrefs.SetInt(P+"storyClaimed",claimed); }
   StoryAllDone=claimed>=Story.Length;
   StoryQuest=StoryAllDone
     ? new QuestInfo{label="خلصت كل الفصول، إنت الأسطورة",icon="★",
        progress=d.jobsDone,target=Mathf.Max(1,d.jobsDone),reward=0,done=true}
     : new QuestInfo{label=Story[claimed].text,icon="▣",progress=d.jobsDone,
        target=Story[claimed].jobs,reward=Story[claimed].reward,done=false};
   StoryText=StoryAllDone?"قصة: خلصت كل الفصول، إنت الأسطورة"
     :$"قصة: {Story[claimed].text} ({d.jobsDone}/{Story[claimed].jobs})";
   DailyQuests.Clear(); int dailyDoneCount=0; string firstOpen=null;
   for(int i=0;i<3;i++){
     var def=DailyPool[PlayerPrefs.GetInt(P+"dkind"+i,0)];
     int progress=PlayerPrefs.GetInt(P+"dprog"+i,0);
     bool done=progress>=def.target;
     if(done&&PlayerPrefs.GetInt(P+"dclaim"+i,0)==0){
       PlayerPrefs.SetInt(P+"dclaim"+i,1); RecordClaimDay(d.day);
       Reward(def.reward,$"مهمة يوم خلصت! +{def.reward} ج.م — {def.label}"); }
     if(done) dailyDoneCount++;
     else if(firstOpen==null) firstOpen=$"مهمة اليوم: {def.label} ({progress}/{def.target}) — {def.reward} ج.م";
     DailyQuests.Add(new QuestInfo{label=def.label,icon=def.icon,
       progress=Mathf.Min(progress,def.target),target=def.target,reward=def.reward,done=done}); }
   DailyText=dailyDoneCount>=3?"مهام اليوم كلها خلصت ✓":firstOpen;
   TomorrowLabel=DailyPool[KindsForDay(d.day+1,d.level)[0]].label;
   WeeklyQuests.Clear(); int weeklyDoneCount=0; string firstWeekly=null;
   int[] wProg={ d.jobsDone-PlayerPrefs.GetInt(P+"weeklyBase",d.jobsDone),
                 PlayerPrefs.GetInt(P+"wEarn",0),
                 Mathf.FloorToInt(d.distanceKm-PlayerPrefs.GetFloat(P+"wDistBase",d.distanceKm)) };
   for(int i=0;i<3;i++){
     var def=WeeklyDefs[i]; bool done=wProg[i]>=def.target;
     if(done&&PlayerPrefs.GetInt(P+"wclaim"+i,0)==0){
       PlayerPrefs.SetInt(P+"wclaim"+i,1);
       Reward(def.reward,$"هدف أسبوع خلص! +{def.reward} ج.م — {def.label}"); }
     if(done) weeklyDoneCount++;
     else if(firstWeekly==null) firstWeekly=$"هدف الأسبوع: {def.label} ({wProg[i]}/{def.target}) — {def.reward} ج.م";
     WeeklyQuests.Add(new QuestInfo{label=def.label,icon=def.icon,
       progress=Mathf.Clamp(wProg[i],0,def.target),target=def.target,reward=def.reward,done=done}); }
   WeeklyText=weeklyDoneCount>=3?"أهداف الأسبوع كلها خلصت ✓":firstWeekly;
   RefreshStreak(d);
   PlayerPrefs.Save();
   CurrentText=StoryAllDone?DailyText+"  |  "+WeeklyText
                           :StoryText+"  |  "+DailyText;
  }
 }
}
