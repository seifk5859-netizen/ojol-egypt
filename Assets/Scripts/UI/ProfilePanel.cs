using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Systems;
namespace OjolEgypt.UI {
 // Phase 8A: profile screen — player stats, achievements list (Achievements.All,
 // unlocked state from the save) and a local leaderboard of fake Egyptian rival
 // riders the player overtakes as jobsDone grows (rivals also creep up slowly
 // with in-game days so the table stays alive). Built once via Bootstrap.Txt;
 // strings refresh on Open only, no per-frame work. Pauses via GameManager
 // when present (same pattern as SettingsMenu). Parent wires the open button/key.
 public class ProfilePanel : MonoBehaviour {
  public static ProfilePanel I { get; private set; }

  // name, baseJobs, level, achievements, extra jobs per in-game day (capped)
  static readonly (string name,int jobs,int level,int ach,float perDay)[] Rivals={
   ("حمادة الطيّار",140,9,16,1.2f),
   ("بيبو الأسطورة",95,7,13,1.0f),
   ("سوسو السريعة",70,6,11,0.9f),
   ("عم رضا الخبرة",48,5,9,0.8f),
   ("كريم الشقي",30,4,7,0.7f),
   ("نورهان النشيطة",18,3,5,0.6f),
   ("زياد الجديد",8,2,3,0.5f),
  };
  // one points formula for player and rivals alike
  static int Points(int jobs,int level,int ach)=>jobs*10+level*50+ach*25;

  GameObject panel;
  Text nameText, statsText, achHeader;
  Text[] achRows, boardRows; Image[] boardBg;
  public bool PanelActive=>panel!=null&&panel.activeSelf;
  public int LeaderboardRows=>Rivals.Length+1; // rivals + player

  void Awake(){ I=this; }
  void OnDestroy(){ if(I==this) I=null; }

  // root = canvas transform. Build once; Open() refreshes every string.
  public void Build(Transform root){
   if(panel!=null) return; // build once
   panel=new GameObject("ProfilePanel"); panel.transform.SetParent(root,false);
   var rt=panel.AddComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
   rt.sizeDelta=new Vector2(1120,700); rt.anchoredPosition=Vector2.zero;
   panel.AddComponent<Image>().color=new Color(.06f,.09f,.15f,.97f);
   Bootstrap.Txt(panel.transform,"👤 البروفايل",38,new Vector2(.5f,1),new Vector2(0,-46),
    new Color(1f,.85f,.25f));
   nameText=Bootstrap.Txt(panel.transform,"",30,new Vector2(.5f,1),new Vector2(0,-92),
    Color.white);
   // stats (right column in RTL reading order) + leaderboard (left column)
   Bootstrap.Txt(panel.transform,"📊 إحصائياتك",27,new Vector2(.5f,1),new Vector2(330,-140),
    new Color(.6f,1f,.7f));
   statsText=Bootstrap.Txt(panel.transform,"",25,new Vector2(.5f,1),new Vector2(330,-300),
    Color.white);
   statsText.rectTransform.sizeDelta=new Vector2(400,300);
   statsText.verticalOverflow=VerticalWrapMode.Truncate /*p235 best-fit shrinks, never spills*/;
   Bootstrap.Txt(panel.transform,"🏆 لوحة الشرف — كباتن الحتة",27,new Vector2(.5f,1),
    new Vector2(-300,-140),new Color(1f,.85f,.25f));
   boardRows=new Text[LeaderboardRows]; boardBg=new Image[LeaderboardRows];
   for(int i=0;i<LeaderboardRows;i++){
    var row=new GameObject("BoardRow"+i); row.transform.SetParent(panel.transform,false);
    var rrt=row.AddComponent<RectTransform>(); rrt.anchorMin=rrt.anchorMax=new Vector2(.5f,1);
    rrt.anchoredPosition=new Vector2(-300,-178-i*36); rrt.sizeDelta=new Vector2(520,33);
    boardBg[i]=row.AddComponent<Image>(); boardBg[i].color=new Color(1f,1f,1f,.06f);
    boardRows[i]=Bootstrap.Txt(row.transform,"",23,new Vector2(.5f,.5f),Vector2.zero,
     Color.white);
    boardRows[i].rectTransform.sizeDelta=new Vector2(510,36);
   }
   // achievements: 3 columns under both, rows pre-built for every definition
   achHeader=Bootstrap.Txt(panel.transform,"",27,new Vector2(.5f,1),new Vector2(0,-470),
    new Color(.6f,.85f,1f));
   achRows=new Text[Achievements.All.Count];
   for(int i=0;i<achRows.Length;i++){
    int col=i%3, row=i/3; // RTL: first column on the right
    achRows[i]=Bootstrap.Txt(panel.transform,"",19,new Vector2(.5f,1),
     new Vector2((1-col)*372f,-502-row*27),Color.white);
    achRows[i].rectTransform.sizeDelta=new Vector2(364,27);
   }
   var close=Bootstrap.Btn(panel.transform,"اقفل ✕",new Vector2(0,1),new Vector2(125,-46),
    new Vector2(220,56),new Color(.15f,.65f,.3f)); // top corner: achievements own the bottom
   close.onClick.AddListener(()=>{ if(AudioManager.I) AudioManager.I.Click(); Close(); });
   panel.SetActive(false);
  }
  public void Toggle(){ if(PanelActive) Close(); else Open(); }
  public void Open(){
   if(panel==null) return;
   SaveSystem.EnsureLoaded(); Refresh();
   HUD.FitPanel(panel); // 1120px panel must fit portrait too
   panel.SetActive(true);
   if(GameManager.I) GameManager.I.PushPause(this); else Time.timeScale=0f;
  }
  public void Close(){
   bool was=PanelActive;
   if(panel) panel.SetActive(false);
   if(!was) return; // defensive Close() must not unpause someone else's panel
   if(GameManager.I) GameManager.I.PopPause(this); else Time.timeScale=1f;
  }
  void Refresh(){
   var d=SaveSystem.Data;
   int unlocked=d.achievements.Count;
   nameText.text=ArabicShaper.Shape(
    $"{d.riderName} — مستوى {d.level} ⭐   ({d.xp}/{EconomySystem.XpForLevel(d.level)} XP)");
   statsText.text=ArabicShaper.Shape(
    $"💰 الفلوس: {d.money} ج.م\n💎 الجواهر: {d.gems}\n★ التقييم: {d.rating:0.0}\n"
    +$"📦 طلبات خلصت: {d.jobsDone}\n📅 اليوم: {d.day}\n🛣️ مسافة: {d.distanceKm:0.0} كم\n"
    +$"🏍️ أعلى سرعة: {d.topSpeedKmh:0} كم/س\n🚓 مخالفات: {d.fines}");
   achHeader.text=ArabicShaper.Shape(
    $"🏅 الإنجازات ({unlocked}/{Achievements.All.Count})");
   for(int i=0;i<Achievements.All.Count;i++){
    var def=Achievements.All[i];
    bool done=d.achievements.Contains(def.id);
    achRows[i].text=ArabicShaper.Shape(done
     ?$"✓ {def.title} (+{def.reward})":$"🔒 {def.title} (+{def.reward})");
    achRows[i].color=done?new Color(.65f,1f,.7f):new Color(.62f,.66f,.75f);
   }
   RefreshBoard(d,unlocked);
  }
  void RefreshBoard(PlayerData d,int playerAch){
   // rivals creep with days (cap +60 jobs) so early ranks stay contestable
   int n=LeaderboardRows;
   var names=new string[n]; var jobs=new int[n]; var pts=new int[n];
   var isPlayer=new bool[n];
   for(int i=0;i<Rivals.Length;i++){
    var r=Rivals[i];
    jobs[i]=r.jobs+Mathf.Min(60,Mathf.FloorToInt((d.day-1)*r.perDay));
    names[i]=r.name; pts[i]=Points(jobs[i],r.level,r.ach);
   }
   names[n-1]=d.riderName+" (إنت)"; jobs[n-1]=d.jobsDone;
   pts[n-1]=Points(d.jobsDone,d.level,playerAch); isPlayer[n-1]=true;
   // insertion sort by points desc (n=8, runs on Open only)
   for(int i=1;i<n;i++) for(int j=i;j>0&&pts[j]>pts[j-1];j--){
    (names[j],names[j-1])=(names[j-1],names[j]);
    (jobs[j],jobs[j-1])=(jobs[j-1],jobs[j]);
    (pts[j],pts[j-1])=(pts[j-1],pts[j]);
    (isPlayer[j],isPlayer[j-1])=(isPlayer[j-1],isPlayer[j]);
   }
   string[] medal={"🥇","🥈","🥉"};
   for(int i=0;i<n;i++){
    string rank=i<3?medal[i]:$"{i+1}.";
    boardRows[i].text=ArabicShaper.Shape(
     $"{rank} {names[i]} — {jobs[i]} طلب — {pts[i]} نقطة");
    boardRows[i].color=isPlayer[i]?new Color(1f,.9f,.4f):Color.white;
    boardBg[i].color=isPlayer[i]
     ?new Color(.85f,.65f,.1f,.35f):new Color(1f,1f,1f,.06f);
   }
  }
 }
}
