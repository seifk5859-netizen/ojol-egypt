using UnityEngine; using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Jobs;
namespace OjolEgypt.Systems {
 // Story chapters + daily quests, persisted in PlayerData fields via jobsDone/day.
 public class QuestSystem : MonoBehaviour {
  public static QuestSystem I; public string CurrentText=""; int dailyBase=-1, dailyDay=-1;
  static readonly (int jobs,string text,int reward)[] Story={
   (1,"أول طلب: وصّل أول أوردر واثبت نفسك",100),(5,"خمس طلبات: بقيت معروف في الحتة",250),
   (15,"١٥ طلب: اشتري موتوسيكل أحسن من الورشة",600),(30,"٣٠ طلب: افتح بيت أكبر",1200),
   (60,"٦٠ طلب: أسطورة الدليفري في الحي",3000)};
  void Awake(){ I=this; if(JobSystem.I) JobSystem.I.OnCompleted+=OnJob; Refresh(); }
  void OnJob(Job j){ Refresh(); }
  void Refresh(){ var d=SaveSystem.Data;
   foreach(var s in Story) if(d.jobsDone<s.jobs){ CurrentText=$"قصة: {s.text} ({d.jobsDone}/{s.jobs})"; return; }
   if(dailyDay!=d.day){ dailyDay=d.day; dailyBase=d.jobsDone; }
   int done=d.jobsDone-dailyBase;
   CurrentText=done>=5?"مهمة اليوم خلصت ✓":$"مهمة اليوم: وصّل ٥ طلبات ({done}/5) — مكافأة ٢٠٠ ج.م";
   if(done==5) EconomySystem.Earn(200,"daily quest"); }
 }
}
