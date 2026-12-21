using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Systems;
namespace OjolEgypt.UI {
 // Phase213 BIG LEAP 19: progression board — quests (3 daily + 3 weekly
 // + story, progress bars, streak calendar), achievements gallery
 // (icon cards + per-achievement progress), profile/stats (XP bar,
 // stat tiles, streak, next unlock). Replaces reading one HUD text
 // line and a plain achievements text list. Icons are glyphs present
 // in the UI font (colour emoji render blank).
 public class ProgressPanel : MonoBehaviour {
  public static ProgressPanel I { get; private set; }
  GameObject panel, content, logoGo; Button[] tabBtns; int tab;
  Text titleText, closeText; Button closeBtn; // p236 chrome re-localised on Open
  public bool PanelActive=>panel!=null&&panel.activeSelf;
  public int CurrentTab=>tab;
  static readonly Color[] Palette={
   new Color(.96f,.45f,.08f),new Color(.15f,.65f,.55f),new Color(.85f,.65f,.1f),
   new Color(.35f,.55f,.95f),new Color(.75f,.3f,.55f),new Color(.3f,.7f,.3f)};
  void Awake(){ I=this; }
  void OnDestroy(){ if(I==this) I=null; }

  static GameObject Box(Transform parent,Vector2 pos,Vector2 size,Color col,bool circle=false){
   var go=new GameObject("Box"); go.transform.SetParent(parent,false);
   var rt=go.AddComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=new Vector2(.5f,1f);
   rt.anchoredPosition=pos; rt.sizeDelta=size;
   var img=go.AddComponent<Image>(); img.sprite=circle?Bootstrap.CircleSprite:Bootstrap.RoundedSprite;
   img.type=Image.Type.Sliced; img.color=col; img.raycastTarget=false; return go; }
  static Text Txt(Transform parent,string s,int size,Vector2 pos,Color col,Vector2? sz=null,bool display=false){
   var t=Bootstrap.Txt(parent,s,size,new Vector2(.5f,1f),pos,col);
   if(display) t.font=Bootstrap.DisplayFont; // p213 Kufi headings
   t.rectTransform.sizeDelta=sz??new Vector2(520,44); t.raycastTarget=false; return t; }
  static readonly System.Collections.Generic.Dictionary<string,Sprite> ArtCache=
    new System.Collections.Generic.Dictionary<string,Sprite>();
  public static Sprite Art(string name){ // p213 AI-generated UI art
   if(!ArtCache.TryGetValue(name,out var sp))
     ArtCache[name]=sp=Resources.Load<Sprite>("UIArt/"+name);
   return sp; }
  static GameObject ArtBox(Transform parent,string name,Vector2 pos,Vector2 size,Color? tint=null){
   var go=new GameObject("Art_"+name); go.transform.SetParent(parent,false);
   var rt=go.AddComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=new Vector2(.5f,1f);
   rt.anchoredPosition=pos; rt.sizeDelta=size;
   var img=go.AddComponent<Image>(); img.sprite=Art(name);
   img.color=tint??Color.white; img.raycastTarget=false; return go; }
  static GameObject Bar(Transform parent,Vector2 pos,float w,float frac,Color fill){
   var bg=Box(parent,pos,new Vector2(w,16),new Color(1f,1f,1f,.16f)); // p236 track reads on navy (XP fill looked like a floating pill)
   float fw=Mathf.Max(14f,w*Mathf.Clamp01(frac));
   // p236 fill from the reading-start side (right AR / left EN)
   float fx=Loc.English?pos.x-(w-fw)/2f:pos.x+(w-fw)/2f;
   Box(parent,new Vector2(fx,pos.y),new Vector2(fw,16),fill);
   return bg; }

  public void Build(Transform root){
   if(panel!=null) return;
   panel=new GameObject("ProgressPanel"); panel.transform.SetParent(root,false);
   var rt=panel.AddComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
   rt.sizeDelta=new Vector2(1180,700); rt.anchoredPosition=Vector2.zero;
   var img=panel.AddComponent<Image>(); img.sprite=Bootstrap.RoundedSprite;
   img.type=Image.Type.Sliced; img.color=Bootstrap.BrandNavy;
   Bootstrap.PanelOutline(panel); Bootstrap.AccentStrip(panel.transform,7f);
   logoGo=ArtBox(panel.transform,"wasselha-logo",new Vector2(Loc.English?-505:505,-52),new Vector2(92,92)); // p232 clear of close btn in EN
   titleText=Txt(panel.transform,"وصّلها — تقدمك يا كابتن",40,new Vector2(0,-44),new Color(1f,.85f,.25f),null,true);
   string[] tabs={"المهام","الإنجازات","البروفايل","التقويم"}; // p229 calendar tab
   tabBtns=new Button[4];
   for(int i=0;i<4;i++){ int t=i;
     tabBtns[i]=Bootstrap.Btn(panel.transform,tabs[i],new Vector2(.5f,1f),
       new Vector2((1.5f-i)*245f,-104),new Vector2(230,52),Bootstrap.BrandNavySoft);
     tabBtns[i].gameObject.name="ProgressTab"+i;
     var tl=tabBtns[i].GetComponentInChildren<Text>(); if(tl)tl.font=Bootstrap.DisplayFont;
     tabBtns[i].onClick.AddListener(()=>{ if(AudioManager.I)AudioManager.I.Click(); ShowTab(t); }); }
   closeBtn=Bootstrap.Btn(panel.transform,"اقفل ✕",new Vector2(0,1),new Vector2(125,-44),
     new Vector2(220,56),new Color(.15f,.65f,.3f));
   closeBtn.gameObject.name="ProgressClose";
   closeText=closeBtn.GetComponentInChildren<Text>();
   closeBtn.onClick.AddListener(()=>{ if(AudioManager.I)AudioManager.I.Click(); Close(); });
   content=new GameObject("ProgressContent"); content.transform.SetParent(panel.transform,false);
   var crt=content.AddComponent<RectTransform>(); crt.anchorMin=crt.anchorMax=new Vector2(.5f,1f);
   crt.pivot=new Vector2(.5f,1f); // children hang from panel top, not centre
   crt.anchoredPosition=Vector2.zero; crt.sizeDelta=new Vector2(1180,700);
   panel.SetActive(false);
  }
  public void Toggle(int t=0){ if(PanelActive&&tab==t) Close(); else Open(t); }
  // p236: static chrome (title/tabs/close/logo side) follows the
  // CURRENT language on every Open -- built once, it used to leak the
  // build-time language after a no-reload switch (EN Close in AR).
  void RefreshChrome(){
   bool en=Loc.English;
   if(titleText) titleText.text=ArabicShaper.Shape("وصّلها — تقدمك يا كابتن");
   string[] tabs={"المهام","الإنجازات","البروفايل","التقويم"};
   for(int i=0;i<4&&i<tabBtns.Length;i++){
     var tl=tabBtns[i].GetComponentInChildren<Text>();
     if(tl) tl.text=ArabicShaper.Shape(tabs[i]);
     var trt=tabBtns[i].GetComponent<RectTransform>();
     trt.anchorMin=trt.anchorMax=new Vector2(.5f,1f);
     trt.anchoredPosition=new Vector2((en?-1f:1f)*(1.5f-i)*245f,-104); }
   if(closeText) closeText.text=ArabicShaper.Shape("اقفل ✕");
   if(closeBtn){ var crt=closeBtn.GetComponent<RectTransform>();
     crt.anchorMin=crt.anchorMax=new Vector2(en?1f:0f,1f);
     crt.anchoredPosition=new Vector2(en?-125f:125f,-44); }
   if(logoGo) logoGo.GetComponent<RectTransform>().anchoredPosition=
     new Vector2(en?-505f:505f,-52); }
  public void Open(int t=0){
   if(panel==null) return;
   SaveSystem.EnsureLoaded(); if(QuestSystem.I) QuestSystem.I.Refresh();
   RefreshChrome(); HUD.FitPanel(panel); panel.SetActive(true);
   Bootstrap.PanelCanvas(panel); panel.transform.SetAsLastSibling(); ShowTab(t);
   if(GameManager.I) GameManager.I.PushPause(this); else Time.timeScale=0f; }
  public void Close(){
   bool was=PanelActive; if(panel) panel.SetActive(false); if(!was) return;
   if(GameManager.I) GameManager.I.PopPause(this); else Time.timeScale=1f; }
  public void ShowTab(int t){
   tab=Mathf.Clamp(t,0,3);
   var bg=panel.GetComponent<Image>();
   bg.sprite=Art(tab==1?"achievements-banner":tab==2?"menu-hero-banner":"quests-banner"); // p218 profile hero art
   bg.type=Image.Type.Simple;
   bg.color=new Color(.22f,.26f,.44f,.98f);
   bg.preserveAspect=false; // darkened AI art behind opaque cards
   for(int i=0;i<4;i++) tabBtns[i].GetComponent<Image>().color=
     i==tab?Bootstrap.BrandOrange:Bootstrap.BrandNavySoft;
   for(int i=content.transform.childCount-1;i>=0;i--)
     DestroyImmediate(content.transform.GetChild(i).gameObject); // p236 deferred Destroy left ghost glyphs over the new tab
   if(tab==0) BuildQuests(); else if(tab==1) BuildAchievements();
   else if(tab==2) BuildProfile(); else BuildCalendar(); // p229
  }
  void QuestCard(QuestSystem.QuestInfo q,Vector2 pos,int idx){
   var card=Box(content.transform,pos,new Vector2(520,104),
     q.done?new Color(.12f,.35f,.2f,.95f):Bootstrap.BrandNavySoft);
   Bootstrap.PanelOutline(card,q.done?new Color(.4f,1f,.5f,.6f):new Color(1f,.62f,.22f,.35f));
   var disc=Box(card.transform,new Vector2(Loc.English?-215:215,-52),new Vector2(64,64),
     q.done?new Color(.2f,.75f,.35f):Palette[idx%Palette.Length],true);
   // card children anchor from card top-centre via Box/Txt helpers
   Txt(disc.transform,q.done?"✓":q.icon,32,new Vector2(0,-32),Color.white,new Vector2(64,44));
   var label=Txt(card.transform,q.label,24,new Vector2(-30,-34),Color.white,new Vector2(420,40));
   label.alignment=Loc.English?TextAnchor.MiddleLeft:TextAnchor.MiddleRight;
   Bar(card.transform,new Vector2(-30,-74),400,q.target>0?(float)q.progress/q.target:1f,
     q.done?new Color(.4f,1f,.5f):Bootstrap.BrandOrange);
   Txt(card.transform,$"{q.progress}/{q.target}",20,new Vector2(215,-74),
     Bootstrap.BrandCream,new Vector2(90,32));
   if(q.reward>0) Txt(card.transform,$"+{q.reward} ج.م",20,new Vector2(-198,-74),
     new Color(1f,.85f,.25f),new Vector2(110,32));
  }
  void CalendarRow(Vector2 pos,string title){
   // p236 explicit geometry both languages (Bootstrap.Txt flips x in
   // EN, Box does not -- circles and day labels used to drift apart
   // and "Wednesday" clipped to "Wednesda" in a 56px rect).
   var q=QuestSystem.I; bool en=Loc.English;
   var ttl=Txt(content.transform,title,24,new Vector2(en?-pos.x:pos.x,pos.y),
     Bootstrap.BrandCream,new Vector2(420,36));
   ttl.gameObject.name="StreakTitle";
   string[] daysAr={"السبت","الأحد","الاتنين","التلات","الأربع","الخميس","الجمعة"};
   string[] daysEn={"Sat","Sun","Mon","Tue","Wed","Thu","Fri"};
   int today=SaveSystem.Data.day;
   for(int i=0;i<7;i++){
     bool done=q!=null&&q.Calendar[i]; bool isToday=i==6;
     float cx=pos.x+(en?-174f+i*58f:174f-i*58f); // oldest at reading start
     var cell=Box(content.transform,new Vector2(cx,pos.y-52),new Vector2(50,50),
       done?new Color(.2f,.75f,.35f):new Color(1f,1f,1f,.10f),true);
     cell.name="StreakCell"+i;
     Txt(cell.transform,done?"✓":(today-6+i).ToString(),20,new Vector2(0,-25),
       isToday?new Color(1f,.85f,.25f):Color.white,new Vector2(50,34));
     var dl=Txt(content.transform,
       en?daysEn[((today-6+i)%7+7)%7]:daysAr[((today-6+i)%7+7)%7],13,
       new Vector2(en?-cx:cx,pos.y-88),Bootstrap.BrandMuted,new Vector2(58,24));
     dl.gameObject.name="StreakDay"+i; }
  }
  void BuildQuests(){
   var q=QuestSystem.I; if(!q){ Txt(content.transform,"المهام بتتحمل…",26,new Vector2(0,-300),Color.white); return; }
   // p236 daily column at reading start (right AR / left EN); heading
   // Txt x is pre-flipped so it sits over its own cards in both.
   bool en=Loc.English; float dailyX=en?-290f:290f, weeklyX=-dailyX;
   Txt(content.transform,$"مهام اليوم — سلسلة {q.Streak} يوم ★ (أحسن {q.BestStreak})",27,
     new Vector2(en?-dailyX:dailyX,-160),new Color(.6f,1f,.7f),new Vector2(540,40),true);
   for(int i=0;i<q.DailyQuests.Count;i++)
     QuestCard(q.DailyQuests[i],new Vector2(dailyX,-232-i*118),i);
   CalendarRow(new Vector2(dailyX,-552),"آخر ٧ أيام:");
   Txt(content.transform,"أهداف الأسبوع",27,new Vector2(en?-weeklyX:weeklyX,-160),
     new Color(1f,.85f,.25f),new Vector2(540,40),true);
   for(int i=0;i<q.WeeklyQuests.Count;i++)
     QuestCard(q.WeeklyQuests[i],new Vector2(weeklyX,-232-i*118),i+3);
   Txt(content.transform,"فصل القصة",24,new Vector2(en?-weeklyX:weeklyX,-546),
     new Color(.6f,.85f,1f),new Vector2(540,36));
   QuestCard(q.StoryQuest,new Vector2(weeklyX,-618),5);
   Txt(content.transform,$"بكرة أول مهمة: {q.TomorrowLabel}",19,
     new Vector2(en?-dailyX:dailyX,-672),Bootstrap.BrandMuted,new Vector2(520,30));
  }
  void BuildAchievements(){
   var d=SaveSystem.Data; int unlocked=d.achievements.Count;
   var achTitle=Txt(content.transform,$"الإنجازات ({unlocked}/{Achievements.All.Count}) — افتحهم كلهم يا بطل",27,
     new Vector2(0,-154),new Color(.6f,.85f,1f),new Vector2(800,40),true);
   achTitle.gameObject.name="AchTitle";
   // p236 bar clear below the title glyphs (was touching/overlapping)
   var achBar=Bar(content.transform,new Vector2(0,-198),700,(float)unlocked/Achievements.All.Count,
     new Color(.4f,.8f,1f));
   achBar.name="AchProgressBar";
   for(int i=0;i<Achievements.All.Count;i++){
     var def=Achievements.All[i]; bool done=d.achievements.Contains(def.id);
     int col=i%5,row=i/5;
     var pos=new Vector2((Loc.English?col-2:2-col)*228f,-276-row*110); // p236 LTR order + bar clearance
     var card=Box(content.transform,pos,new Vector2(212,100),
       done?new Color(.12f,.35f,.2f,.95f):new Color(.10f,.14f,.26f,.95f));
     Bootstrap.PanelOutline(card,done?new Color(.4f,1f,.5f,.6f):new Color(1f,1f,1f,.18f));
     var disc=Box(card.transform,new Vector2(Loc.English?-72:72,-34),new Vector2(48,48),
       done?Palette[i%Palette.Length]:new Color(.35f,.38f,.48f),true);
     Txt(disc.transform,done?"✓":def.icon,26,new Vector2(0,-24),Color.white,new Vector2(48,36));
     var title=Txt(card.transform,def.title,16,new Vector2(-34,-30),
       done?Color.white:Bootstrap.BrandMuted,new Vector2(132,52));
     title.alignment=Loc.English?TextAnchor.MiddleLeft:TextAnchor.MiddleRight;
     title.horizontalOverflow=HorizontalWrapMode.Wrap;
     float cur=def.prog!=null?def.prog(d):0f;
     Bar(card.transform,new Vector2(0,-74),180,def.target>0?cur/def.target:1f,
       done?new Color(.4f,1f,.5f):Bootstrap.BrandOrange);
     Txt(card.transform,done?$"+{def.reward} ج.م ✓":$"{Mathf.Min(cur,def.target):0}/{def.target:0}  •  +{def.reward}",
       16,new Vector2(0,-92),done?new Color(.65f,1f,.7f):Bootstrap.BrandMuted,new Vector2(200,26));
   }
  }
  // p229: year calendar -- today, season, temperature, 12-month strip
  // with occasion markers, upcoming occasions with countdown + bonus.
  void BuildCalendar(){
   var s=SeasonSystem.I;
   if(!s){ Txt(content.transform,"التقويم بيتحمل…",26,new Vector2(0,-300),Color.white); return; }
   bool en=Loc.English;
   var calTitle=Txt(content.transform,$"📅 {s.DateText} — سنة {s.Year}",34,
     new Vector2(0,-164),new Color(1f,.85f,.25f),new Vector2(900,48),true);
   calTitle.gameObject.name="CalendarTitle";
   Txt(content.transform,$"الحرارة دلوقتي {s.TemperatureC:0}° • الموسم {s.SeasonName}"+
     (s.PayMultiplier>1f?$" • مكافأة موسمية +{(s.PayMultiplier-1f)*100:0}٪ على طلبات الموسم":""),
     23,new Vector2(0,-206),Bootstrap.BrandCream,new Vector2(1000,40));
   // 12 month cells from reading start (Sep first: right AR / left EN)
   int[] order={9,10,11,12,1,2,3,4,5,6,7,8};
   for(int i=0;i<12;i++){ int m=order[i]; int col=i%6,row=i/6;
     var pos=new Vector2((en?col-2.5f:2.5f-col)*182f,-272-row*110);
     bool cur=m==s.Month;
     var card=Box(content.transform,pos,new Vector2(168,104),
       cur?Bootstrap.BrandOrange:Bootstrap.BrandNavySoft);
     card.name="MonthCard"+m;
     Bootstrap.PanelOutline(card,cur?new Color(1f,.9f,.5f,.9f):new Color(1f,1f,1f,.18f));
     Txt(card.transform,SeasonSystem.MonthNames[m-1],24,new Vector2(0,-34),
       Color.white,new Vector2(160,40),true);
     string mark=m switch{9=>"رجوع المدارس",12=>"برد الشتا",2=>"رمضان",3=>"عيد الفطر",
       4=>"شم النسيم",5=>"عيد الأضحى",7=>"موجة حر",_=>""};
     Txt(card.transform,cur?$"إحنا هنا — يوم {s.Dom}":mark,17,new Vector2(0,-76),
       cur?Color.white:Bootstrap.BrandMuted,new Vector2(160,34)); }
   // p236 upcoming occasions: two tidy aligned columns (name at
   // reading start, countdown at the far edge), explicit x both langs
   var occHead=Txt(content.transform,"المناسبات الجاية:",26,
     new Vector2(330f,-478),new Color(.6f,1f,.7f),new Vector2(420,40),true);
   occHead.alignment=en?TextAnchor.MiddleLeft:TextAnchor.MiddleRight;
   occHead.gameObject.name="OccasionsHead";
   var occ=new System.Collections.Generic.List<(string,int)>();
   foreach(var o in SeasonSystem.Occasions) occ.Add((o.Item1,s.DaysUntil(o.Item2,o.Item3)));
   occ.Sort((a,b)=>a.Item2.CompareTo(b.Item2));
   for(int i=0;i<occ.Count;i++){ int col=i/4,row=i%4;
     float cx=(en?-1f:1f)*(col==0?290f:-290f), y=-520-row*42;
     float nameX=cx+(en?-105f:105f), countX=cx+(en?185f:-185f);
     var nm=Txt(content.transform,occ[i].Item1,21,
       new Vector2(en?-nameX:nameX,y),Color.white,new Vector2(330,34));
     nm.alignment=en?TextAnchor.MiddleLeft:TextAnchor.MiddleRight;
     nm.gameObject.name="OccasionName"+i;
     var ct=Txt(content.transform,occ[i].Item2==0?"شغالة دلوقتي 🎉":$"بعد {occ[i].Item2} يوم",
       21,new Vector2(en?-countX:countX,y),new Color(1f,.85f,.25f),new Vector2(170,34));
     ct.alignment=en?TextAnchor.MiddleRight:TextAnchor.MiddleLeft;
     ct.gameObject.name="OccasionCount"+i; }
   Txt(content.transform,"مواعيد رمضان والعيد ثابتة في تقويم اللعبة — في الحقيقة بتتحرك كل سنة 🌙",
     18,new Vector2(0,-684),Bootstrap.BrandMuted,new Vector2(1000,32)); }
  void StatTile(string icon,string label,string value,Vector2 pos,int idx){
   var card=Box(content.transform,pos,new Vector2(258,96),Bootstrap.BrandNavySoft);
   Bootstrap.PanelOutline(card,new Color(1f,.62f,.22f,.30f));
   var disc=Box(card.transform,new Vector2(Loc.English?-88:88,-48),new Vector2(56,56),Palette[idx%Palette.Length],true);
   Txt(disc.transform,icon,28,new Vector2(0,-28),Color.white,new Vector2(56,40));
   Txt(card.transform,value,30,new Vector2(-34,-36),Color.white,new Vector2(170,42))
     .alignment=TextAnchor.MiddleRight;
   Txt(card.transform,label,19,new Vector2(-34,-72),Bootstrap.BrandMuted,new Vector2(170,32))
     .alignment=TextAnchor.MiddleRight;
  }
  public static string NextUnlock(int level)=>level switch{
   1=>"مستوى ٢: طلبات العزومات تتفتح",
   2=>"مستوى ٣: ركاب VIP والطلبات الطويلة",
   3=>"مستوى ٤: اسمك يكبر في الحتة",
   4=>"مستوى ٥: إنجاز «وصلت مستوى ٥»",
   _=>$"مستوى {level+1}: مكافأة {EconomySystem.LevelUpReward(level+1)} ج.م وسمعة أكبر"};
  void BuildProfile(){
   var d=SaveSystem.Data; var q=QuestSystem.I; bool en=Loc.English;
   // p236 header re-layout: logo clear at the reading-start side,
   // centred name / streak line / XP bar+label stacked with real
   // gaps (cyan bar + logo used to sit ON the streak text in EN,
   // where Txt flips x but Box/ArtBox do not).
   var logo=ArtBox(content.transform,"wasselha-logo",
     new Vector2(en?-478f:478f,-226),new Vector2(128,128));
   logo.name="ProfileLogo";
   var nameT=Txt(content.transform,$"{d.riderName} — مستوى {d.level} ★",36,
     new Vector2(0,-172),Color.white,new Vector2(660,48),true);
   nameT.gameObject.name="ProfileName";
   if(q){ var streakT=Txt(content.transform,
     $"سلسلة مهام: {q.Streak} يوم ★  •  إنجازات {d.achievements.Count}/{Achievements.All.Count}",
     23,new Vector2(0,-214),new Color(1f,.85f,.25f),new Vector2(660,36));
     streakT.gameObject.name="ProfileStreak"; }
   int need=EconomySystem.XpForLevel(d.level);
   var xpBar=Bar(content.transform,new Vector2(0,-248),560,(float)d.xp/need,new Color(.4f,.8f,1f));
   xpBar.name="ProfileXpBar";
   var xpT=Txt(content.transform,$"{d.xp}/{need} XP — {NextUnlock(d.level)}",21,
     new Vector2(0,-278),Bootstrap.BrandCream,new Vector2(660,36));
   xpT.gameObject.name="ProfileXpLabel";
   StatTile("●","الفلوس",$"{d.money} ج.م",new Vector2(435,-372),0);
   StatTile("★","التقييم",$"{d.rating:0.0}",new Vector2(145,-372),1);
   StatTile("▣","طلبات خلصت",d.jobsDone.ToString(),new Vector2(-145,-372),2);
   StatTile("☾","اليوم",d.day.ToString(),new Vector2(-435,-372),3);
   StatTile("▲","مسافة",$"{d.distanceKm:0.0} كم",new Vector2(435,-482),4);
   StatTile("◉","أعلى سرعة",$"{d.topSpeedKmh:0} كم/س",new Vector2(145,-482),5);
   StatTile("⚑","مخالفات",d.fines.ToString(),new Vector2(-145,-482),0);
   StatTile("⚙","موتوسيكل / بيت",$"{d.bikeTier} / {d.houseTier}",new Vector2(-435,-482),1);
   if(q) CalendarRow(new Vector2(0,-572),"سلسلة آخر ٧ أيام:");
  }
 }

 // Level-up celebration: banner pop + confetti + reward/unlock text.
 // Queues multiple level-ups; auto-hides, tap anywhere to dismiss.
 public class LevelUpOverlay : MonoBehaviour {
  public static LevelUpOverlay I { get; private set; }
  GameObject root,banner; Text titleText,subText;
  readonly List<RectTransform> confetti=new List<RectTransform>();
  readonly List<float> confettiSpeed=new List<float>();
  readonly Queue<(int level,int reward)> queue=new Queue<(int,int)>();
  float shownAt=-99f; bool showing;
  public bool IsShowing=>showing;
  static readonly Color[] ConfettiCols={
   new Color(.96f,.45f,.08f),new Color(1f,.85f,.25f),new Color(.3f,.8f,.4f),
   new Color(.35f,.6f,1f),new Color(.9f,.4f,.7f),Bootstrap.BrandCream};
  void Awake(){ I=this; EconomySystem.OnLevelUp+=Enqueue; }
  void OnDestroy(){ if(I==this)I=null; EconomySystem.OnLevelUp-=Enqueue; }
  public void Build(Transform parent){
   if(root!=null) return;
   root=new GameObject("LevelUpOverlay"); root.transform.SetParent(parent,false);
   var rt=root.AddComponent<RectTransform>(); rt.anchorMin=Vector2.zero; rt.anchorMax=Vector2.one;
   rt.offsetMin=rt.offsetMax=Vector2.zero;
   var dim=root.AddComponent<Image>(); dim.color=new Color(.02f,.04f,.10f,.45f);
   root.AddComponent<Button>().onClick.AddListener(Dismiss);
   banner=new GameObject("LevelUpBanner"); banner.transform.SetParent(root.transform,false);
   var brt=banner.AddComponent<RectTransform>(); brt.anchorMin=brt.anchorMax=new Vector2(.5f,.5f);
   brt.sizeDelta=new Vector2(720,300); brt.anchoredPosition=new Vector2(0,60);
   var bimg=banner.AddComponent<Image>(); bimg.sprite=Bootstrap.RoundedSprite;
   bimg.type=Image.Type.Sliced; bimg.color=Bootstrap.BrandNavy; bimg.raycastTarget=false;
   Bootstrap.PanelOutline(banner,new Color(1f,.85f,.25f,.8f));
   Bootstrap.AccentStrip(banner.transform,8f,new Color(1f,.85f,.25f));
   var disc=new GameObject("StarDisc"); disc.transform.SetParent(banner.transform,false);
   var drt=disc.AddComponent<RectTransform>(); drt.anchorMin=drt.anchorMax=new Vector2(.5f,1f);
   drt.anchoredPosition=new Vector2(0,-78); drt.sizeDelta=new Vector2(104,104);
   var dimg=disc.AddComponent<Image>(); dimg.sprite=ProgressPanel.Art("wasselha-logo");
   dimg.raycastTarget=false;
   titleText=Bootstrap.Txt(banner.transform,"",46,new Vector2(.5f,1f),new Vector2(0,-168),
     new Color(1f,.85f,.25f)); titleText.font=Bootstrap.DisplayFont; titleText.rectTransform.sizeDelta=new Vector2(680,60);
   titleText.raycastTarget=false;
   subText=Bootstrap.Txt(banner.transform,"",26,new Vector2(.5f,1f),new Vector2(0,-232),
     Bootstrap.BrandCream); subText.rectTransform.sizeDelta=new Vector2(680,90);
   subText.raycastTarget=false;
   var rng=new System.Random(213);
   for(int i=0;i<44;i++){
     var c=new GameObject("Confetti"+i); c.transform.SetParent(root.transform,false);
     var crt=c.AddComponent<RectTransform>(); crt.anchorMin=crt.anchorMax=new Vector2(.5f,.5f);
     crt.sizeDelta=new Vector2(10+rng.Next(10),16+rng.Next(14));
     crt.anchoredPosition=new Vector2(rng.Next(-620,620),rng.Next(120,420));
     crt.localRotation=Quaternion.Euler(0,0,rng.Next(360));
     var ci=c.AddComponent<Image>(); ci.color=ConfettiCols[i%ConfettiCols.Length];
     ci.raycastTarget=false;
     confetti.Add(crt); confettiSpeed.Add(120f+rng.Next(160)); }
   root.SetActive(false);
  }
  void Enqueue(int level,int reward){ queue.Enqueue((level,reward)); if(!showing) ShowNext(); }
  public void ShowForTest(int level,int reward)=>Enqueue(level,reward);
  void ShowNext(){
   if(root==null||queue.Count==0){ showing=false; if(root)root.SetActive(false); return; }
   var (level,reward)=queue.Dequeue(); showing=true; shownAt=Time.unscaledTime;
   titleText.text=ArabicShaper.Shape($"مستوى جديد! {level} ★");
   subText.text=ArabicShaper.Shape(
     $"مكافأة +{reward} ج.م\n{ProgressPanel.NextUnlock(level)}");
   root.SetActive(true); root.transform.SetAsLastSibling();
   if(AudioManager.I) AudioManager.I.Cash();
  }
  public void Dismiss(){ if(showing) ShowNext(); }
  void Update(){
   if(!showing) return;
   float t=Time.unscaledTime-shownAt;
   float pop=t<0.35f?Mathf.Lerp(0.6f,1.06f,t/0.35f):Mathf.Lerp(1.06f,1f,Mathf.Clamp01((t-0.35f)/0.2f));
   banner.transform.localScale=Vector3.one*pop;
   for(int i=0;i<confetti.Count;i++){
     var c=confetti[i]; var p=c.anchoredPosition;
     p.y-=confettiSpeed[i]*Time.unscaledDeltaTime;
     p.x+=Mathf.Sin(Time.unscaledTime*3f+i)*40f*Time.unscaledDeltaTime;
     if(p.y<-420f) p.y=420f;
     c.anchoredPosition=p;
     c.localRotation*=Quaternion.Euler(0,0,140f*Time.unscaledDeltaTime); }
   if(t>3.2f) ShowNext();
  }
 }
}
