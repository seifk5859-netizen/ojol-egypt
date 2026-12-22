using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using UnityEngine.InputSystem; using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.UI;
namespace OjolEgypt.Systems {
 // Phase 8A: expanded story — 10 chapters told by Egyptian NPCs standing at real
 // city spots (ahwa/koshary/pharmacy shops row, market street x=39, mosque gate
 // (-39,117), corniche promenade z~328, workshop). A chapter unlocks by
 // jobsDone; finishing its dialogue pays money+XP once (PlayerPrefs, mirroring
 // QuestSystem persistence incl. the save-reset regression guard). Replays are
 // free. Interact: E near an NPC, or dwell 1.5s standing still (touch-friendly,
 // same pattern as InteractPoint). Panel pauses via GameManager when present.
 // Build once; Update does no allocations (cached arrays, strings only on
 // prompt/line change).
 public class StoryDialogue : MonoBehaviour {
  public static StoryDialogue I { get; private set; }
  public event System.Action<int> OnChapterCompleted; // chapter index, first finish only

  class Line { public bool player; public string text;
   public Line(bool p,string t){ player=p; text=t; } }
  class Chapter {
   public string title, npc, role; public int jobs, reward;
   public Vector3 at; public Color coat; public Line[] lines;
   // p264 Season 2: place/objective/choice texts + choice bonus (EGP)
   public string objective, choiceA, choiceB; public int bonusA, bonusB;
   public Chapter(string ti,string n,string r,int j,int rew,Vector3 a,Color c,params Line[] l){
    title=ti; npc=n; role=r; jobs=j; reward=rew; at=a; coat=c; lines=l;
    objective="كلّم "+n; choiceA="أنا قدّها ★"; choiceB="علّمني أكتر"; }
   public Chapter(string ti,string n,string r,int j,int rew,Vector3 a,Color c,
     string obj,string ca,int ba,string cb,int bb,params Line[] l){
    title=ti; npc=n; role=r; jobs=j; reward=rew; at=a; coat=c; lines=l;
    objective=obj; choiceA=ca; bonusA=ba; choiceB=cb; bonusB=bb; } }
  static Line N(string t)=>new Line(false,t);
  static Line P(string t)=>new Line(true,t);

  // jobs thresholds spread over the whole arc (story ends ~150, see EconomySystem)
  static readonly Chapter[] Chapters={
   new Chapter("أول يوم شغل","الحاج محمود","صاحب القهوة",0,25,new Vector3(30f,0,11.5f),
    new Color(.45f,.30f,.18f),
    N("أهلاً يا كابتن! شكلك جديد في الحتة…\nأنا الحاج محمود، والقهوة دي مكتبك من النهاردة."),
    P("أهلاً يا حاج. أنا لسه بادئ توصيل،\nوالموتوسيكل ده كل اللي حيلتي."),
    N("كل الكبار بدأوا كده يا ابني.\nالمهم الزبون يوصله الأوردر سخن وانت مبتسم."),
    P("حاضر يا حاج، هثبت نفسي طلب ورا طلب."),
    N("خد دي عربون محبة، وعدّي عليّا\nكل ما تخلّص شوية طلبات، عندي كلام ليك."),
    P("ربنا يخليك يا حاج محمود!")),
   new Chapter("أول طلب","عم حسن","البقّال في السوق",1,50,new Vector3(34.5f,0,-20f),
    new Color(.25f,.45f,.30f),
    N("إنت اللي وصّلت أول أوردر من شوية؟\nالزبون كلمني قال عليك كلام حلو أوي."),
    P("بجد يا عم حسن؟ كنت متوتر وأنا بسوق،\nبس وصل في معاده الحمد لله."),
    N("السوق ده قلب الحتة يا كابتن،\nواللي يكسب ثقة التجار يكسب الشغل كله."),
    P("أنا جاهز لأي طلب، خضار ولا بقالة ولا غيره."),
    N("تمام. خليك قريب من السوق وقت الذروة،\nالطلبات هنا ما بتخلصش."),
    P("عينيا يا عم حسن، شكراً على النصيحة.")),
   new Chapter("معروف في الحتة","أستاذة منى","الصيدلانية",5,100,new Vector3(46f,0,11.5f),
    new Color(.85f,.85f,.88f),
    N("كابتن، الناس بقت تسأل عليك بالاسم!\nخمس طلبات وخلاص بقيت معروف في الحتة."),
    P("دي أحلى حاجة سمعتها من يوم ما بدأت\nيا أستاذة منى."),
    N("طلبات الصيدلية حساسة، الدوا لازم يوصل\nبسرعة وبهدوء، وأنا واثقة فيك."),
    P("أي طلب دوا اعتبريه أولوية عندي،\nما تقلقيش خالص."),
    N("خد المكافأة دي من الصيدلية،\nوخليك دايماً قد الثقة."),
    P("تسلمي يا أستاذة، مش هنسى وقفتك.")),
   new Chapter("الموتوسيكل بيشتكي","الأسطى رمضان","الميكانيكي",10,175,new Vector3(-30f,0,15.5f),
    new Color(.20f,.25f,.45f),
    N("صوت الموتوسيكل ده بيقول إنه تعب يا كابتن.\nعشر طلبات على الطريق مش هزار."),
    P("حاسس بيه بيقطّع في المطالع يا أسطى،\nوخايف يعطّل بيا في طلب مهم."),
    N("الصيانة أول بأول أرخص من العطلة.\nوكل ما تكبر، فكّر في موتوسيكل أقوى."),
    P("بحوّش فعلاً، نفسي أطوّره قريب."),
    N("خد دول مني مساهمة في التطوير،\nوعدّي عليّا قبل ما يعطّل بيك."),
    P("إنت سند يا أسطى رمضان، ربنا يباركلك.")),
   new Chapter("طعم النجاح","الحاجة أم كريم","صاحبة محل الكشري",20,300,new Vector3(18.5f,0,11f),
    new Color(.70f,.25f,.35f),
    N("عشرين طلب يا كابتن! اقعد كل طبق كشري\nعلى حسابي، شكلك ما كلتش من الصبح."),
    P("تسلم إيدك يا حاجة، أكلك هو اللي\nبيشيلني طول اليوم والله."),
    N("الزباين بيطلبوا الكشري وبيقولوا\nعايزين الكابتن اللي بيوصّل بسرعة."),
    P("ده من ذوقهم، وأنا بحاول ما أتأخرش\nعلى حد أبداً."),
    N("خد المكافأة دي وكلّم أهلك طمّنهم عليك،\nالأم قلبها بيحس."),
    P("حاضر يا حاجة أم كريم، ربنا يخليكي لينا.")),
   new Chapter("بركة الحتة","الشيخ عبد الرحمن","عند الجامع الكبير",35,450,new Vector3(-35.5f,0,80.5f),
    new Color(.92f,.90f,.82f),
    N("السلام عليكم يا ابني. سمعت إنك بتساعد\nكبار السن وتوصّلهم طلباتهم لباب البيت."),
    P("وعليكم السلام يا شيخنا. ده واجب،\nالحتة دي أهلي وناسي."),
    N("الأمانة في الشغل عبادة يا كابتن.\nخليك صادق في المواعيد، ربنا هيفتحلك أبواب."),
    P("دعواتك يا شيخ عبد الرحمن،\nهي دي المكسب الحقيقي."),
    N("أهل الحتة جمعولك هدية صغيرة تقديراً ليك.\nربنا يبارك في رزقك وصحتك."),
    P("جزاكم الله خيراً، مش عارف أقول إيه.")),
   new Chapter("زحمة السوق","كابتن سيد","سواق الميكروباص",55,700,new Vector3(34.5f,0,74f),
    new Color(.85f,.55f,.15f),
    N("يا كابتن! خمسة وخمسين طلب ولسه\nبتعدّي من زحمة السوق زي السهم؟"),
    P("اتعلمت الحواري المختصرة يا كابتن سيد،\nبس دايماً على مهلي عند الناس."),
    N("أنا بسوق ميكروباص من عشرين سنة،\nوبقولك: إنت بقيت علامة في الشارع ده."),
    P("شهادة أعتز بيها من سواق قديم زيك."),
    N("خد دي من سواقين الموقف كلهم،\nبنعتبرك واحد مننا خلاص."),
    P("ربنا يخليكوا، الطريق بيجمعنا دايماً.")),
   new Chapter("شاي على الكورنيش","عم فؤاد","بتاع الشاي على الكورنيش",80,1000,new Vector3(-213f,0,325.5f),
    new Color(.15f,.40f,.70f),
    N("تمانين طلب يا وحش! اقعد اشرب شاي\nوبص على النيل، إنت تستاهل تريّح."),
    P("الكورنيش ده أحلى مكان أختم بيه اليوم\nيا عم فؤاد، والشاي بتاعك مالوش حل."),
    N("فاكر أول يوم؟ كنت بتسأل على العناوين.\nدلوقتي الزباين هي اللي بتدوّر عليك."),
    P("المشوار كان طويل بس كل خطوة\nعلمتني حاجة جديدة."),
    N("خد المكافأة دي يا بطل،\nوالشاي عليّا طول ما إنت بتعدّي."),
    P("تسلم يا عم فؤاد، ده كرم كبير.")),
   new Chapter("اسم على الموبايل","نادية","صاحبة محل الموبايلات",110,1400,new Vector3(43.5f,0,-74f),
    new Color(.55f,.30f,.65f),
    N("كابتن، اسمك بقى بيظهر في تقييمات\nالزباين كل يوم، مية وعشرة طلب!"),
    P("التقييم الحلو بيجيب شغل أكتر يا نادية،\nعشان كده بحافظ على كل طلب."),
    N("فكّرت تعمل فريق توصيل صغير؟\nناس كتير عايزة تشتغل معاك وتتعلم منك."),
    P("حلمي يكبر شوية شوية،\nبس الأول أثبّت رجلي على الآخر."),
    N("خد المكافأة دي استثمار في حلمك،\nوأنا أول زبونة عند فريقك."),
    P("كلامك ده وقود يا نادية، شكراً بجد.")),
   new Chapter("أسطورة الدليفري","أستاذ وليد","مدير شركة وصّلها",150,2200,new Vector3(35f,0,325.5f),
    new Color(.12f,.14f,.22f),
    N("مية وخمسين طلب وتقييم يشرف أي شركة.\nأنا وليد من شركة وصّلها، وجاي بعرض ليك."),
    P("أهلاً يا أستاذ وليد. أنا بدأت من الصفر\nفي الحتة دي، وهي اللي عملتني."),
    N("عشان كده عايزينك تقود فريق التوصيل\nفي الحي كله، باسمك إنت."),
    P("ده حلم عمري… بس بشرط: الفريق يبقى\nمن شباب الحتة، ونتعلم كلنا مع بعض."),
    N("اتفقنا يا كابتن. دي مكافأة التوقيع،\nومن النهاردة إنت أسطورة الدليفري رسمياً."),
    P("الحمد لله! المشوار لسه بيبدأ.")),
   new Chapter("خط المترو","نادية","صاحبة محل الموبايلات",165,2600,new Vector3(92f,0,-39f),
    new Color(.55f,.30f,.65f),"قابل نادية عند محطة المترو",
    "أركب المترو وأوصل أسرع 🚇",600,"أفضل على الموتوسيكل 🏍️",300,
    N("كابتن! الشركة فتحت خط توصيل جديد\nمن محطة المترو للكورنيش، وإنت أول اسم."),
    P("أبدأ منين يا نادية؟\nالمترو ولا الموتوسيكل؟"),
    N("المترو بيعدّي الزحمة، بس الموتوسيكل\nبيوصلك لباب الزبون على طول."),
    P("تمام، هجرّب وأشوف الوقت بنفسي،\nوالأسرع هو اللي هيكمل معايا."),
    N("دي مكافأة بداية الخط الجديد،\nواختيارك هيفرق في اللي جاي."),
    P("الموسم التاني بدأ رسمياً يا نادية!")),
   new Chapter("شحنة الميناء","الأسطى رمضان","الميكانيكي",185,3200,new Vector3(338f,0,-60f),
    new Color(.20f,.25f,.45f),"قابل الأسطى رمضان في الميناء",
    "أشيل الشحنة التقيلة 💪",750,"أبدأ بالخفيفة 📦",350,
    N("يا كابتن، شحنة قطع غيار وصلت الميناء\nومحتاجينها في الورشة قبل المغرب."),
    P("أشيل التقيلة مرة واحدة يا أسطى،\nولا أقسّمها على كذا مشوار؟"),
    N("التقيلة بتخلّص بسرعة بس بتتعب المكنة،\nوالخفيفة أأمن على الطريق."),
    P("هحسبها صح: سلامة الشحنة\nوسلامة الموتوسيكل قبل السرعة."),
    N("خد مكافأة الميناء دي،\nإنت بقيت راجل المهام الصعبة."),
    P("الميناء بقى ملعبي يا أسطى رمضان.")),
   new Chapter("ظل الهرم","عم فؤاد","بتاع الشاي على الكورنيش",210,4000,new Vector3(-424f,0,-130f),
    new Color(.15f,.40f,.70f),"قابل عم فؤاد عند الأهرامات",
    "أصور السياح عند أبو الهول 📸",900,"أوصل الطلبات الأول 🛵",450,
    N("جيت لحد الأهرامات يا وحش؟\nالسياح هنا بيسألوا على الكابتن المشهور."),
    P("أصور السياح عند أبو الهول يا عم فؤاد،\nولا أخلّص طلبات الأكشاك الأول؟"),
    N("الصورة بتجيب زباين جداد،\nوالطلبات بتجيب فلوس النهاردة."),
    P("هعمل الاتنين بترتيب صح،\nالشمس هنا ما بترحمش حد."),
    N("خد مكافأة الهرم دي،\nواشرب شاي في ظل التاريخ."),
    P("من الكورنيش للأهرامات… المشوار بيكبر!")),
   new Chapter("كنز المتحف","أستاذة منى","الصيدلانية",240,4800,new Vector3(188f,0,-388f),
    new Color(.85f,.85f,.88f),"قابل أستاذة منى عند المتحف",
    "أرافق القطعة الأثرية 🏺",1100,"أوصل الدوا الأول 💊",550,
    N("كابتن، المتحف بينقل قطعة أثرية حساسة\nومحتاجين مرافقة أمينة على الطريق."),
    P("أرافق القطعة الأثرية يا أستاذة،\nولا أوصل طلبات الدوا الأول؟"),
    N("الأثرية مسؤولية كبيرة ومكافأتها أكبر،\nوالدوا ما يستناش على حد."),
    P("هظبط المواعيد بحيث محدش يتأخر،\nدي أمانة في الحالتين."),
    N("خد مكافأة المتحف دي،\nثقة الناس فيك بقت كنز لوحدها."),
    P("من الصيدلية للمتحف… شرف كبير يا أستاذة.")),
   new Chapter("وفد المطار","أستاذ وليد","مدير شركة وصّلها",275,5800,new Vector3(200f,0,442f),
    new Color(.12f,.14f,.22f),"قابل أستاذ وليد في المطار",
    "أستقبل الوفد بنفسي ✈️",1400,"أبعت فريقي وأشرف 👥",700,
    N("وفد شركاء وصّلها وصل المطار يا كابتن،\nوعايزين يقابلوا أسطورة الدليفري بنفسهم."),
    P("أستقبلهم بنفسي يا أستاذ وليد،\nولا أبعت فريقي وأشرف عليهم؟"),
    N("حضورك بيبهرهم، وإشرافك بيكبّر فريقك.\nالاختيار اختيار القائد."),
    P("هختار اللي يفيد الشركة والفريق،\nمش اللي يلمع اسمي بس."),
    N("دي مكافأة الوفد،\nالشركة كلها فخورة بيك النهاردة."),
    P("من أول طلب في الحتة لوفد المطار… الحمد لله.")),
   new Chapter("ماتش الحتة","الحاج محمود","صاحب القهوة",315,7500,new Vector3(-112f,0,-326f),
    new Color(.45f,.30f,.18f),"قابل الحاج محمود عند ملعب الحارة",
    "ألعب الماتش مع شباب الحتة ⚽",2000,"أدربهم من الخط 🏆",1000,
    N("فاكر أول يوم يا ابني؟ النهاردة شباب الحتة\nعاملين ماتش على شرفك في الملعب."),
    P("ألعب معاهم يا حاج محمود،\nولا أدربهم من على الخط؟"),
    N("اللعب بيفرّحهم، والتدريب بيعلّمهم.\nإنت بقيت القدوة في الحالتين."),
    P("هخلي اليوم ده ذكرى للحتة كلها،\nزي ما الحتة عملتني."),
    N("خد مكافأة الموسم دي يا بطل،\nالقهوة والملعب والحتة فخورين بيك."),
    P("المشوار لسه بيبدأ… والموسم الجاي أكبر!")),
  };

  const string Pref="ojol.story.";
  const float InteractRange=3.4f, DwellTime=1.5f;
  Transform player;
  GameObject panel; Text titleText, speakerText, lineText, countText, nextLabel;
  // p206 BIG LEAP 12: portrait/nameplate/reward chip/dots/choices/intro card
  GameObject introRoot, portraitRoot, choiceRow, letterbox; Text roleText, rewardText, reactText, introObjective;
  Text introChapter, introTitle, introNpc, introReward, introPlace;
  Image portraitBg, portraitFace, portraitHat, portraitRing; Text portraitInitial;
  Image[] dots=new Image[6]; Button choiceA, choiceB;
  Transform[] npcRoots; Renderer[] rings; TextMesh[] bangs;
  Transform[] npcVisuals; Vector3[] npcVisualBase; Renderer beam; Material beamMat;
  bool introActive, choiceChosen; string fullLine=""; float typeT; int visibleChars;
  static readonly string[] Places={"عند القهوة في الحتة","في السوق عند البقّال","قدام الصيدلية",
   "عند الورشة","قدام محل الكشري","عند الجامع الكبير","عند موقف الميكروباص",
   "على كورنيش النيل","قدام محل الموبايلات","على الكورنيش عند الشركة",
   "عند محطة مترو الحارة","في ميناء الشحن","عند مركز زوار الأهرامات",
   "قدام المتحف المصري","في صالة وصول المطار","عند ملعب كورة الحارة"};
  // p54 home yaw per chapter, toward the street/lane each NPC serves:
  // ahwa SE, market E, pharmacy SW, workshop SE, koshary S, mosque S,
  // microbus E, corniche S, mobile shop W, corniche S.
  static readonly float[] HomeYaw={135f,110f,-135f,135f,165f,175f,105f,190f,-105f,185f,180f,135f,150f,180f,170f,160f};
  int chapter=-1, line; float dwell, cooldown, pollTimer, cutsceneT;
  int nearNpc=-1; bool prompted, armed=true; Vector3 lastPlayerPos;
  static readonly Dictionary<Color,Material> Mats=new Dictionary<Color,Material>();
  static Material Mat(Color c){ if(!Mats.TryGetValue(c,out var m)){
   m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
   m.color=c; if(m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness",0.18f); // p59 matte cloth/skin, vertex-bakeable
   Mats[c]=m; } return m; }

  public int ChapterCount=>Chapters.Length;
  public int NpcCount=>Chapters.Length; // one NPC marker per chapter
  public bool PanelActive=>panel!=null&&panel.activeSelf;
  public int CurrentChapter=>chapter;
  public bool IsUnlocked(int i)=>i>=0&&i<Chapters.Length&&SaveSystem.Data.jobsDone>=Chapters[i].jobs;
  public bool IsClaimed(int i)=>i>=0&&i<Chapters.Length&&PlayerPrefs.GetInt(Pref+"ch"+i,0)==1;
  // p206 BIG LEAP 12 public surface (HUD/minimap/test)
  public bool IntroActive=>introActive&&introRoot&&introRoot.activeSelf;
  public bool PortraitActive=>portraitRoot&&portraitRoot.activeInHierarchy;
  public string RewardLabel=>chapter>=0?RewardOf(chapter):"";
  static string RewardOf(int i){ if(IsClaimedStatic(i)) return "المكافأة اتاخدت ✓";
    int b=Mathf.Max(Chapters[i].bonusA,Chapters[i].bonusB);
    return b>0? $"+{Chapters[i].reward} ج.م + اختيار لحد {b}"
      :$"+{Chapters[i].reward} ج.م  •  +{Mathf.Max(10,Chapters[i].reward/5)} XP"; }
  static bool IsClaimedStatic(int i)=>PlayerPrefs.GetInt(Pref+"ch"+i,0)==1;
  public int NextChapterIndex{get{ for(int i=0;i<Chapters.Length;i++)
    if(!IsClaimed(i)) return i; return -1; }}
  public string NextLabel{get{ int i=NextChapterIndex;
    return i<0?"خلصت القصة 👑":Chapters[i].npc; }}
  public Vector3 NextTarget{get{ int i=NextChapterIndex;
    return i<0?Vector3.zero:Chapters[i].at; }}
  public bool NextUnlocked{get{ int i=NextChapterIndex; return i>=0&&IsUnlocked(i); }}
  public int NextJobsLeft{get{ int i=NextChapterIndex;
    return i<0?0:Mathf.Max(0,Chapters[i].jobs-SaveSystem.Data.jobsDone); }}
  public bool BeamActive=>beam&&beam.gameObject.activeInHierarchy;
  public int VisibleChars=>visibleChars; public int FullChars=>fullLine.Length;
  public bool TypewriterDone=>visibleChars>=fullLine.Length;
  public bool ChoiceVisible=>choiceRow&&choiceRow.activeInHierarchy;
  // p264 Season 2 surface
  public int Season2Count=>6;
  public string NextObjective{get{ int i=NextChapterIndex;
    return i<0?"خلصت القصة 👑":Chapters[i].objective; }}
  public string ObjectiveOf(int i)=>Chapters[i].objective;
  public int ChoiceBonusOf(int i,int c)=>c==0?Chapters[i].bonusA:Chapters[i].bonusB;
  public string ChoiceTextOf(int i,int c)=>c==0?Chapters[i].choiceA:Chapters[i].choiceB;
  public int StoredChoice(int i)=>PlayerPrefs.GetInt(Pref+"choice"+i,-1);
  public bool CutsceneActive=>PanelActive;
  public bool LetterboxActive=>letterbox!=null&&letterbox.activeInHierarchy;
  public int CurrentLine=>line;
  public void ChooseReply(int i){
   if(!ChoiceVisible) return; choiceChosen=true;
   PlayerPrefs.SetInt(Pref+"choice"+chapter,i); PlayerPrefs.Save();
   int bonus264=i==0?Chapters[chapter].bonusA:Chapters[chapter].bonusB;
   if(reactText) reactText.text=ArabicShaper.Shape(bonus264>0
     ?$"{Chapters[chapter].npc} ابتسم: اختيارك زوّد المكافأة +{bonus264} ج.م ★"
     :(i==0?$"{Chapters[chapter].npc} ابتسم: هو ده الكلام يا كابتن! ★"
     :$"{Chapters[chapter].npc}: اسأل براحتك، أنا معاك خطوة بخطوة."));
   if(AudioManager.I) AudioManager.I.Click();
   AdvanceLine(); }

  void Awake(){ I=this; }
  void OnDestroy(){ if(I==this) I=null; }

  // root = canvas transform (dialogue panel); player = transform that follows
  // the rider (on foot and riding), same one JobSystem uses. Build once.
  public void Build(Transform root,Transform playerTf){
   if(panel!=null) return; // build once
   player=playerTf; SaveSystem.EnsureLoaded(); GuardSaveReset();
   BuildPanel(root); BuildNpcs(); RefreshMarkers();
   if(player) lastPlayerPos=player.position;
  }
  int lastJobsSeen=-1;
  void GuardSaveReset(){ // save reset (jobsDone went backwards): rewards re-arm
   int jobs=SaveSystem.Data.jobsDone;
   if(jobs==lastJobsSeen) return; lastJobsSeen=jobs; // no PlayerPrefs churn per poll
   if(jobs<PlayerPrefs.GetInt(Pref+"lastJobs",0))
    for(int i=0;i<Chapters.Length;i++) PlayerPrefs.DeleteKey(Pref+"ch"+i);
   PlayerPrefs.SetInt(Pref+"lastJobs",jobs); PlayerPrefs.Save();
  }
  static Image Img(Transform parent,string name,Vector2 anchor,Vector2 pos,Vector2 size,Color c,bool circle=false){
   Bootstrap.Flip(ref anchor,ref pos); // p245: images must mirror with Txt/Btn or EN portrait/chip stayed RTL under flipped text
   var go=new GameObject(name); go.transform.SetParent(parent,false);
   var rt=go.AddComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=anchor;
   rt.anchoredPosition=pos; rt.sizeDelta=size;
   var img=go.AddComponent<Image>(); img.color=c; img.raycastTarget=false;
   img.sprite=circle?Bootstrap.CircleSprite:Bootstrap.RoundedSprite;
   if(!circle) img.type=Image.Type.Sliced;
   return img; }
  void BuildPanel(Transform root){
   panel=new GameObject("StoryPanel"); panel.transform.SetParent(root,false);
   var rt=panel.AddComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=new Vector2(.5f,0f);
   rt.sizeDelta=new Vector2(1040,340); rt.anchoredPosition=new Vector2(0,186);
   var pimg=panel.AddComponent<Image>(); pimg.color=Bootstrap.BrandNavy;
   pimg.sprite=Bootstrap.RoundedSprite; pimg.type=Image.Type.Sliced;
   Bootstrap.PanelOutline(panel); Bootstrap.AccentStrip(panel.transform,7f);
   Bootstrap.ArtBanner(panel.transform,"story-dialogue-banner",new Vector2(.5f,1),new Vector2(0,-34),new Vector2(1040,68),.55f); // p218
   // portrait (RTL start = right): ring, coat disc, face, hat/hijab, initial
   portraitRoot=new GameObject("StoryPortrait"); portraitRoot.transform.SetParent(panel.transform,false);
   var prt=portraitRoot.AddComponent<RectTransform>(); prt.anchorMin=prt.anchorMax=new Vector2(.5f,.5f);
   prt.anchoredPosition=new Vector2(Loc.English?-402:402,48); prt.sizeDelta=new Vector2(140,140); // p244 portrait no longer covers line text
   portraitRing=Img(portraitRoot.transform,"PortraitRing",new Vector2(.5f,.5f),Vector2.zero,
    new Vector2(140,140),Bootstrap.BrandOrange,true);
   portraitBg=Img(portraitRoot.transform,"PortraitBg",new Vector2(.5f,.5f),Vector2.zero,
    new Vector2(128,128),new Color(.45f,.30f,.18f),true);
   portraitFace=Img(portraitRoot.transform,"PortraitFace",new Vector2(.5f,.5f),new Vector2(0,2),
    new Vector2(88,96),new Color(.88f,.66f,.50f),true);
   portraitHat=Img(portraitRoot.transform,"PortraitHat",new Vector2(.5f,.5f),new Vector2(0,50),
    new Vector2(112,54),new Color(.30f,.20f,.12f),true);
   Img(portraitRoot.transform,"CheekR",new Vector2(.5f,.5f),new Vector2(27,-8),
    new Vector2(18,12),new Color(.95f,.62f,.52f,.75f),true);
   Img(portraitRoot.transform,"CheekL",new Vector2(.5f,.5f),new Vector2(-27,-8),
    new Vector2(18,12),new Color(.95f,.62f,.52f,.75f),true);
   Img(portraitRoot.transform,"Mouth",new Vector2(.5f,.5f),new Vector2(0,-20),
    new Vector2(28,8),new Color(.45f,.22f,.16f),true);
   Img(portraitRoot.transform,"EyeR",new Vector2(.5f,.5f),new Vector2(18,14),
    new Vector2(11,14),Bootstrap.BrandNavySoft,true);
   Img(portraitRoot.transform,"EyeL",new Vector2(.5f,.5f),new Vector2(-18,14),
    new Vector2(11,14),Bootstrap.BrandNavySoft,true);
   Img(portraitRoot.transform,"Shoulders",new Vector2(.5f,.5f),new Vector2(0,-62),
    new Vector2(128,64),new Color(0,0,0,.18f),true);
   portraitInitial=Bootstrap.Txt(portraitRoot.transform,"",34,new Vector2(.5f,.5f),
    new Vector2(0,-58),Color.white);
   portraitInitial.rectTransform.sizeDelta=new Vector2(80,44); portraitInitial.raycastTarget=false;
   // name plate + role under portrait
   var plate244=Img(panel.transform,"NamePlate",new Vector2(.5f,.5f),new Vector2(402,-42),
    new Vector2(204,48),Bootstrap.BrandOrange);
   // p244: name/role parented to the plate -- EN mirroring moved the
   // texts to the opposite side, leaving a blank orange plate.
   speakerText=Bootstrap.Txt(plate244.transform,"",25,new Vector2(.5f,.5f),Vector2.zero,
    new Color(.05f,.09f,.19f));
   speakerText.rectTransform.sizeDelta=new Vector2(196,44); speakerText.raycastTarget=false;
   roleText=Bootstrap.Txt(plate244.transform,"",19,new Vector2(.5f,.5f),new Vector2(0,-38),
    Bootstrap.BrandMuted);
   roleText.rectTransform.sizeDelta=new Vector2(204,30); roleText.raycastTarget=false;
   // title + reward chip + chapter nav
   titleText=Bootstrap.Txt(panel.transform,"",26,new Vector2(.5f,1),new Vector2(36,-36),
    new Color(1f,.85f,.25f));
   titleText.rectTransform.sizeDelta=new Vector2(560,42); titleText.raycastTarget=false;
   Img(panel.transform,"RewardChip",new Vector2(.5f,1),new Vector2(-292,-36),
    new Vector2(204,42),new Color(.08f,.38f,.20f,.97f));
   rewardText=Bootstrap.Txt(panel.transform,"",19,new Vector2(.5f,1),new Vector2(-292,-36),
    new Color(.65f,1f,.75f));
   rewardText.rectTransform.sizeDelta=new Vector2(198,38); rewardText.raycastTarget=false;
   lineText=Bootstrap.Txt(panel.transform,"",30,new Vector2(.5f,.5f),new Vector2(-185,42),Color.white);
   lineText.rectTransform.sizeDelta=new Vector2(550,130); // p244 clear of portrait
   lineText.verticalOverflow=VerticalWrapMode.Truncate /*p235 best-fit shrinks, never spills*/; lineText.raycastTarget=false;
   reactText=Bootstrap.Txt(panel.transform,"",19,new Vector2(.5f,.5f),new Vector2(-150,-30),
    Bootstrap.BrandOrangeSoft);
   reactText.rectTransform.sizeDelta=new Vector2(620,30); reactText.raycastTarget=false;
   for(int i=0;i<dots.Length;i++){
    dots[i]=Img(panel.transform,"StoryDot"+i,new Vector2(.5f,.5f),
     new Vector2(-150+(i-2.5f)*34f,-66f),new Vector2(15,15),
     new Color(1,1,1,.28f),true);
    // p245 progress order: EN left->right, AR right->left (Img flip reversed EN)
    dots[i].rectTransform.anchoredPosition=new Vector2(
     (Loc.English?150f:-150f)+(Loc.English?(i-2.5f):(2.5f-i))*34f,-66f); }
   // reply choices (first player line)
   choiceRow=new GameObject("StoryChoices"); choiceRow.transform.SetParent(panel.transform,false);
   var crt=choiceRow.AddComponent<RectTransform>(); crt.anchorMin=crt.anchorMax=new Vector2(.5f,.5f);
   crt.anchoredPosition=new Vector2(Loc.English?150:-150,-66); crt.sizeDelta=new Vector2(620,56);
   choiceA=Bootstrap.Btn(choiceRow.transform,"أنا قدّها ★",new Vector2(.5f,.5f),
    new Vector2(158,0),new Vector2(300,54),Bootstrap.BrandOrange);
   choiceA.gameObject.name="StoryChoiceA";
   choiceA.onClick.AddListener(()=>ChooseReply(0));
   choiceB=Bootstrap.Btn(choiceRow.transform,"علّمني أكتر",new Vector2(.5f,.5f),
    new Vector2(-158,0),new Vector2(300,54),Bootstrap.BrandNavySoft);
   choiceB.gameObject.name="StoryChoiceB";
   choiceB.onClick.AddListener(()=>ChooseReply(1));
   choiceRow.SetActive(false);
   countText=Bootstrap.Txt(panel.transform,"",21,new Vector2(.5f,.5f),new Vector2(-462,-132),
    Bootstrap.BrandMuted);
   countText.rectTransform.sizeDelta=new Vector2(90,36); countText.raycastTarget=false;
   var next=Bootstrap.Btn(panel.transform,"كمّل ▶",new Vector2(.5f,.5f),new Vector2(28,-132),
    new Vector2(250,56),new Color(.13f,.62f,.28f));
   nextLabel=next.GetComponentInChildren<Text>();
   next.onClick.AddListener(()=>{ if(AudioManager.I) AudioManager.I.Click(); NextLine(); });
   var close=Bootstrap.Btn(panel.transform,"اقفل ✕",new Vector2(.5f,.5f),new Vector2(-238,-132),
    new Vector2(196,56),new Color(.48f,.24f,.24f));
   close.onClick.AddListener(()=>{ if(AudioManager.I) AudioManager.I.Click(); Close(); });
   var prev=Bootstrap.Btn(panel.transform,"‹ قبل",new Vector2(0,1),new Vector2(64,-36),
    new Vector2(112,44),Bootstrap.BrandNavySoft);
   Bootstrap.SetLabelSize(prev.GetComponentInChildren<Text>(),20);
   prev.GetComponentInChildren<Text>().text=Loc.English?"‹ Prev":ArabicShaper.Shape("‹ قبل"); // p245
   prev.onClick.AddListener(()=>{ if(AudioManager.I) AudioManager.I.Click(); OpenChapter(chapter-1); });
   { var pr=prev.GetComponent<RectTransform>(); // p245 Prev = back: right in AR, left in EN
     pr.anchorMin=pr.anchorMax=new Vector2(Loc.English?0f:1f,1f);
     pr.anchoredPosition=new Vector2(Loc.English?64:-64,-36); }
   var nxt=Bootstrap.Btn(panel.transform,"بعد ›",new Vector2(1,1),new Vector2(-64,-36),
    new Vector2(112,44),Bootstrap.BrandNavySoft);
   Bootstrap.SetLabelSize(nxt.GetComponentInChildren<Text>(),20);
   nxt.GetComponentInChildren<Text>().text=Loc.English?"Next ›":ArabicShaper.Shape("بعد ›"); // p245 was "in >"
   nxt.onClick.AddListener(()=>{ if(AudioManager.I) AudioManager.I.Click(); OpenChapter(chapter+1); });
   { var nr=nxt.GetComponent<RectTransform>(); // p245 Next = forward: left in AR, right in EN
     nr.anchorMin=nr.anchorMax=new Vector2(Loc.English?1f:0f,1f);
     nr.anchoredPosition=new Vector2(Loc.English?-64:64,-36); }
   panel.SetActive(false);
   // p264 cutscene letterbox bars (top/bottom), shown while dialogue open
   letterbox=new GameObject("StoryLetterbox"); letterbox.transform.SetParent(root,false);
   var lrt=letterbox.AddComponent<RectTransform>();
   lrt.anchorMin=Vector2.zero; lrt.anchorMax=Vector2.one; lrt.offsetMin=lrt.offsetMax=Vector2.zero;
   foreach(float ay in new[]{1f,0f}){ var bar=new GameObject("LetterboxBar");
     bar.transform.SetParent(letterbox.transform,false);
     var brt=bar.AddComponent<RectTransform>();
     brt.anchorMin=new Vector2(0f,ay); brt.anchorMax=new Vector2(1f,ay);
     brt.pivot=new Vector2(.5f,ay); brt.anchoredPosition=Vector2.zero;
     brt.sizeDelta=new Vector2(0f,54f);
     var bimg=bar.AddComponent<Image>(); bimg.color=new Color(0f,0f,0f,.92f);
     bimg.raycastTarget=false; }
   letterbox.SetActive(false);
   BuildIntro(root);
  }
  void BuildIntro(Transform root){
   introRoot=new GameObject("ChapterCard"); introRoot.transform.SetParent(root,false);
   var irt=introRoot.AddComponent<RectTransform>();
   irt.anchorMin=Vector2.zero; irt.anchorMax=Vector2.one; irt.offsetMin=irt.offsetMax=Vector2.zero;
   var dim=introRoot.AddComponent<Image>(); dim.color=new Color(.02f,.04f,.10f,.62f);
   var card=new GameObject("ChapterCardInner"); card.transform.SetParent(introRoot.transform,false);
   var crt2=card.AddComponent<RectTransform>(); crt2.anchorMin=crt2.anchorMax=new Vector2(.5f,.56f);
   crt2.sizeDelta=new Vector2(780,400); crt2.anchoredPosition=Vector2.zero;
   var cimg=card.AddComponent<Image>(); cimg.color=Bootstrap.BrandNavy;
   cimg.sprite=Bootstrap.RoundedSprite; cimg.type=Image.Type.Sliced;
   Bootstrap.PanelOutline(card); Bootstrap.AccentStrip(card.transform,9f);
   Bootstrap.ArtBanner(card.transform,"story-dialogue-banner",new Vector2(.5f,1),new Vector2(0,-70),new Vector2(780,140),.42f); // p218
   introChapter=Bootstrap.Txt(card.transform,"",30,new Vector2(.5f,1),new Vector2(0,-52),
    Bootstrap.BrandOrangeSoft);
   introChapter.rectTransform.sizeDelta=new Vector2(700,44); introChapter.raycastTarget=false;
   introTitle=Bootstrap.Txt(card.transform,"",54,new Vector2(.5f,1),new Vector2(0,-118),
    Bootstrap.BrandCream);
   introTitle.rectTransform.sizeDelta=new Vector2(740,76); introTitle.raycastTarget=false; Bootstrap.Heading(introTitle);
   introNpc=Bootstrap.Txt(card.transform,"",29,new Vector2(.5f,1),new Vector2(0,-182),
    new Color(1f,.85f,.45f));
   introNpc.rectTransform.sizeDelta=new Vector2(700,44); introNpc.raycastTarget=false;
   introPlace=Bootstrap.Txt(card.transform,"",24,new Vector2(.5f,1),new Vector2(0,-226),
    Bootstrap.BrandMuted);
   introPlace.rectTransform.sizeDelta=new Vector2(700,38); introPlace.raycastTarget=false;
   introObjective=Bootstrap.Txt(card.transform,"",23,new Vector2(.5f,1),new Vector2(0,-262),
    Bootstrap.BrandOrangeSoft);
   introObjective.rectTransform.sizeDelta=new Vector2(720,36); introObjective.raycastTarget=false;
   Img(card.transform,"IntroRewardChip",new Vector2(.5f,1),new Vector2(0,-306),
    new Vector2(330,50),new Color(.08f,.38f,.20f,.97f));
   introReward=Bootstrap.Txt(card.transform,"",24,new Vector2(.5f,1),new Vector2(0,-306),
    new Color(.65f,1f,.75f));
   introReward.rectTransform.sizeDelta=new Vector2(324,44); introReward.raycastTarget=false;
   var begin=Bootstrap.Btn(card.transform,"ابدأ الحوار ▶",new Vector2(.5f,0),new Vector2(0,42),
    new Vector2(300,60),Bootstrap.BrandOrange);
   begin.gameObject.name="ChapterBeginBtn";
   begin.onClick.AddListener(()=>{ if(AudioManager.I) AudioManager.I.Click(); NextLine(); });
   introRoot.SetActive(false);
  }
  void BuildNpcs(){
   npcRoots=new Transform[Chapters.Length];
   rings=new Renderer[Chapters.Length]; bangs=new TextMesh[Chapters.Length];
   npcVisuals=new Transform[Chapters.Length]; npcVisualBase=new Vector3[Chapters.Length];
   var skin=new Color(.85f,.65f,.5f);
   for(int i=0;i<Chapters.Length;i++){
    var ch=Chapters[i];
    var go=new GameObject("StoryNpc_"+i); go.transform.SetParent(transform,false);
    go.transform.position=ch.at; npcRoots[i]=go.transform;
    // Phase 70: ready-made licensed model per story NPC (Mint Egyptian
    // dress / Quaternius CC0), Idle clip via shared PedAnim controller.
    string[] npcModels={"PedGalabeya","PedGalabeya","PedHijab","PedWorker",
      "PedHijab","PedGalabeya","PedCasual","PedWoman","PedAbaya","PedBusiness",
      // p264 Season 2: same ready model as each returning character (S1 index)
      "PedAbaya","PedWorker","PedWoman","PedHijab","PedBusiness","PedGalabeya"};
    var visual=new GameObject("Visual"); visual.transform.SetParent(go.transform,false);
    // TryModelPed expects ped root scale hgt + root y=0.9 convention:
    // emulate with hgt=0.81 and offset so feet land on go origin.
    visual.transform.localPosition=new Vector3(0f,0.74f/0.81f,0f);
    bool female=i==2||i==4||i==7||i==8||i==10||i==13; // p264 Nadia/Mona return
    OjolEgypt.AI.PedestrianVariants.TryModelPed(visual,npcModels[i],0.81f,female,
      female?1.68f:1.78f);
    npcVisuals[i]=visual.transform; npcVisualBase[i]=visual.transform.localPosition;
    var ring=Part(go,PrimitiveType.Cylinder,new Vector3(0,.05f,0),new Vector3(2.6f,.05f,2.6f),
     Color.gray); ring.name="NpcRing"; // p58: excluded from static combine (state colour)
    rings[i]=ring.GetComponent<Renderer>();
    var bang=new GameObject("Bang"); bang.transform.SetParent(go.transform,false);
    bang.transform.localPosition=new Vector3(0,2.65f,0);
    var tm=bang.AddComponent<TextMesh>(); tm.text="!"; tm.fontSize=64; tm.characterSize=.11f;
    tm.anchor=TextAnchor.MiddleCenter; tm.alignment=TextAlignment.Center;
    tm.color=new Color(1f,.8f,.15f);
    bang.GetComponent<Renderer>().shadowCastingMode=
     UnityEngine.Rendering.ShadowCastingMode.Off;
    bangs[i]=tm;
    // Phase 70: skinned ready-made NPC must not be static-combined.
   }
   // p206: golden beam over the next story NPC (visible across the street)
   var beamGo=Part(gameObject,PrimitiveType.Cylinder,new Vector3(0,4.6f,0),
    new Vector3(.85f,4.6f,.85f),new Color(1f,.78f,.18f));
   beamGo.name="StoryBeam";
   beam=beamGo.GetComponent<Renderer>(); beam.receiveShadows=false;
   beamMat=new Material(Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Standard"));
   beamMat.color=new Color(1f,.78f,.18f,.20f);
   if(beamMat.HasProperty("_Surface")) beamMat.SetFloat("_Surface",1f);
   if(beamMat.HasProperty("_Mode")) beamMat.SetFloat("_Mode",3f);
   beamMat.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
   beamMat.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
   beamMat.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
   beamMat.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
   beamMat.SetInt("_ZWrite",0); beamMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
   beamMat.EnableKeyword("_ALPHABLEND_ON"); beamMat.renderQueue=3000;
   beam.sharedMaterial=beamMat; beamGo.SetActive(false);
  }
  static GameObject Part(GameObject parent,PrimitiveType type,Vector3 pos,Vector3 scale,Color c){
   var go=GameObject.CreatePrimitive(type); go.transform.SetParent(parent.transform,false);
   go.transform.localPosition=pos; go.transform.localScale=scale;
   DestroyImmediate(go.GetComponent<Collider>()); // markers never block; immediate so p58 combiner destroys source
   var r=go.GetComponent<Renderer>(); r.sharedMaterial=Mat(c);
   r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   return go;
  }
  void RefreshMarkers(){ // ring/bang state: locked grey ?, open gold !, done green ✓
   if(rings==null) return;
   for(int i=0;i<Chapters.Length;i++){
    bool claimed=IsClaimed(i), unlocked=IsUnlocked(i);
    rings[i].sharedMaterial=Mat(claimed?new Color(.25f,.6f,.35f)
     :unlocked?new Color(.95f,.75f,.15f):new Color(.45f,.45f,.5f));
    bangs[i].text=claimed?"•":unlocked?"!":"?"; // • = done (✓ may tofu in TextMesh default font)
    bangs[i].color=claimed?new Color(.4f,.95f,.5f)
     :unlocked?new Color(1f,.8f,.15f):new Color(.75f,.75f,.8f);
    bangs[i].transform.localScale=Vector3.one*(i==NextChapterIndex?1.35f:1f);
   }
   if(beam){ int ni=NextChapterIndex; bool show=ni>=0&&IsUnlocked(ni);
    beam.gameObject.SetActive(show);
    if(show) beam.transform.position=Chapters[ni].at+new Vector3(0,4.6f,0); }
  }
  public bool OpenChapter(int i){
   if(panel==null||i<0||i>=Chapters.Length) return false;
   SaveSystem.EnsureLoaded();
   if(!IsUnlocked(i)){
    if(Toast.I) Toast.I.Show(
     $"الفصل ده بيفتح بعد {Chapters[i].jobs} طلب — إنت عملت {SaveSystem.Data.jobsDone} 🔒");
    return false;
   }
   chapter=i; line=0; choiceChosen=false; cutsceneT=0f;
   if(letterbox){ letterbox.SetActive(true); letterbox.transform.SetAsLastSibling(); }
   panel.transform.SetAsLastSibling();
   if(reactText) reactText.text="";
   ShowLine(); panel.SetActive(true);
   introActive=true;
   if(introRoot){ introRoot.SetActive(true); introRoot.transform.SetAsLastSibling();
    var ch=Chapters[i];
    introChapter.text=ArabicShaper.Shape(i>=10
      ?$"★ الموسم التاني • الفصل {i-9} من 6 ★"
      :$"★ الفصل {i+1} من {Chapters.Length} ★");
    introTitle.text=ArabicShaper.Shape(ch.title);
    introNpc.text=ArabicShaper.Shape($"{ch.npc} — {ch.role}");
    introPlace.text=ArabicShaper.Shape(Places[i]);
    introReward.text=ArabicShaper.Shape("المكافأة: "+RewardOf(i));
    if(introObjective) introObjective.text=ArabicShaper.Shape("🎯 الهدف: "+ch.objective); }
   if(GameManager.I) GameManager.I.PushPause(this); else Time.timeScale=0f;
   return true;
  }
  void ShowLine(){
   var ch=Chapters[chapter]; var l=ch.lines[line];
   titleText.text=ArabicShaper.Shape(chapter>=10
    ?$"📖 الموسم التاني {chapter-9}/6: {ch.title}"
    :$"📖 الفصل {chapter+1}/{Chapters.Length}: {ch.title}");
   speakerText.text=ArabicShaper.Shape(l.player
    ?SaveSystem.Data.riderName:ch.npc);
   roleText.text=ArabicShaper.Shape(l.player?"كابتن التوصيل":ch.role);
   rewardText.text=ArabicShaper.Shape(RewardOf(chapter));
   // portrait colours: NPC coat / player brand navy+orange helmet
   if(portraitBg) portraitBg.color=l.player?Bootstrap.BrandNavySoft:ch.coat;
   if(portraitHat) portraitHat.color=l.player?Bootstrap.BrandOrange
     :new Color(ch.coat.r*.62f,ch.coat.g*.62f,ch.coat.b*.62f);
   if(portraitRing) portraitRing.color=l.player
     ?new Color(.45f,.80f,1f):Bootstrap.BrandOrange;
   if(portraitInitial) portraitInitial.text=ArabicShaper.Shape(l.player?"★":"★");
   // typewriter over logical text, shaped per prefix (RTL grows correctly)
   fullLine=l.text; visibleChars=0; typeT=0f; lineText.text="";
   for(int i=0;i<dots.Length;i++) if(dots[i])
     dots[i].color=i<line?new Color(.35f,.85f,.45f)
       :i==line?Bootstrap.BrandOrange:new Color(1,1,1,.28f);
   bool showChoice=line==1&&l.player&&!choiceChosen;
   if(choiceRow) choiceRow.SetActive(showChoice);
   if(showChoice){ // p264 choice labels carry their reward bonus
     var la=choiceA.GetComponentInChildren<Text>(); var lb=choiceB.GetComponentInChildren<Text>();
     if(la) la.text=ArabicShaper.Shape(ch.bonusA>0? $"{ch.choiceA}  +{ch.bonusA}":ch.choiceA);
     if(lb) lb.text=ArabicShaper.Shape(ch.bonusB>0? $"{ch.choiceB}  +{ch.bonusB}":ch.choiceB); }
   countText.text=ArabicShaper.Shape($"{line+1}/{ch.lines.Length}");
   if(nextLabel) nextLabel.text=ArabicShaper.Shape(
    line>=ch.lines.Length-1?"تمام ✓":"كمّل ▶");
  }
  public void NextLine(){
   if(!PanelActive||chapter<0) return;
   if(introActive){ introActive=false;
    if(introRoot) introRoot.SetActive(false); return; }
   if(!TypewriterDone){ visibleChars=fullLine.Length;
    lineText.text=ArabicShaper.Shape(fullLine); return; }
   AdvanceLine();
  }
  void AdvanceLine(){
   if(line<Chapters[chapter].lines.Length-1){ line++; ShowLine(); return; }
   int done=chapter; Close(); ClaimReward(done); // last line: finish + pay once
  }
  void ClaimReward(int i){
   if(IsClaimed(i)) return; // replay: no second payout
   PlayerPrefs.SetInt(Pref+"ch"+i,1);
   PlayerPrefs.SetInt(Pref+"lastJobs",SaveSystem.Data.jobsDone); PlayerPrefs.Save();
   var ch=Chapters[i];
   int c264=StoredChoice(i);
   int bonus264=c264==0?ch.bonusA:c264==1?ch.bonusB:0; // p264 choice pays
   EconomySystem.Earn(ch.reward+bonus264,"story chapter "+(i+1));
   EconomySystem.AddXp(Mathf.Max(10,(ch.reward+bonus264)/5));
   if(Toast.I) Toast.I.Show(bonus264>0
     ?$"📖 خلّصت فصل «{ch.title}»  +{ch.reward+bonus264} ج.م (اختيارك +{bonus264}) 🎉"
     :$"📖 خلّصت فصل «{ch.title}»  +{ch.reward} ج.م 🎉");
   if(AudioManager.I) AudioManager.I.Cash();
   RefreshMarkers(); OnChapterCompleted?.Invoke(i);
  }
  public void Close(){
   bool was=PanelActive;
   introActive=false; if(introRoot) introRoot.SetActive(false);
   if(letterbox) letterbox.SetActive(false);
   if(choiceRow) choiceRow.SetActive(false);
   if(panel) panel.SetActive(false);
   cooldown=2f; dwell=0f; prompted=false; armed=false; // dwell won't reopen instantly
   if(!was) return; // defensive Close() must not unpause someone else's panel
   if(GameManager.I) GameManager.I.PopPause(this); else Time.timeScale=1f;
  }
  // p264 cutscene camera: slow dolly/orbit framing NPC + player while the
  // dialogue is open (CameraRig yields via CutsceneActive). Unscaled time:
  // the game is paused during dialogue.
  void LateUpdate(){
   if(!PanelActive||chapter<0||player==null) return;
   var cam=Camera.main; if(!cam) return;
   cutsceneT+=Time.unscaledDeltaTime;
   Vector3 npc=Chapters[chapter].at; Vector3 pp=player.position;
   // opened via prev/next from far away: frame the NPC, not the midpoint
   Vector3 away=pp-npc; away.y=0f;
   if(away.magnitude>6f) pp=npc+away.normalized*6f;
   Vector3 mid=(npc+pp)*0.5f+Vector3.up*1.25f;
   Vector3 axis=pp-npc; axis.y=0f;
   if(axis.sqrMagnitude<0.04f) axis=Vector3.forward; axis.Normalize();
   Vector3 side=new Vector3(-axis.z,0f,axis.x);
   float dolly=Mathf.Lerp(7.2f,5.4f,Mathf.Clamp01(cutsceneT/6f));
   float sway=Mathf.Sin(cutsceneT*0.35f)*0.9f;
   Vector3 eye=mid+side*dolly+axis*sway+Vector3.up*1.15f;
   eye.y=Mathf.Max(eye.y,1.6f);
   // snap when opening far away (teleport/fast-travel), else smooth dolly
   cam.transform.position=Vector3.Distance(cam.transform.position,eye)>12f
     ?eye:Vector3.Lerp(cam.transform.position,eye,
     1f-Mathf.Exp(-2.6f*Time.unscaledDeltaTime));
   cam.transform.LookAt(mid);
   cam.fieldOfView=Mathf.Lerp(cam.fieldOfView,46f,
     1f-Mathf.Exp(-2f*Time.unscaledDeltaTime));
  }
  void Update(){
   if(panel==null||player==null) return;
   // p54 NPC facing: turn smoothly to the player inside 9m (dialogue
   // included, unscaled so pause does not freeze the turn), else ease
   // back to the street-facing home yaw. 10 NPCs, no allocations.
   // p206 typewriter (unscaled: dialogue pauses game time)
   if(PanelActive&&!introActive&&visibleChars<fullLine.Length){
    typeT+=Time.unscaledDeltaTime*44f;
    int n=Mathf.Min(fullLine.Length,(int)typeT);
    if(n!=visibleChars){ visibleChars=n;
     lineText.text=ArabicShaper.Shape(fullLine.Substring(0,n)); } }
   // p206 beam pulse + ring pulse on next NPC
   if(beam&&beam.gameObject.activeSelf){
    float pu=1f+0.16f*Mathf.Sin(Time.unscaledTime*3.2f);
    beam.transform.localScale=new Vector3(.85f*pu,4.6f,.85f*pu);
    if(beamMat) beamMat.color=new Color(1f,.78f,.18f,.30f+.08f*Mathf.Sin(Time.unscaledTime*3.2f)); }
   if(npcRoots!=null) for(int i=0;i<npcRoots.Length;i++){
    if(!npcRoots[i]) continue;
    // p206 idle gesture: gentle bob/sway; talking NPC nods stronger
    if(npcVisuals!=null&&npcVisuals[i]){
     bool talking=PanelActive&&chapter==i;
     float amp=talking?0.045f:0.018f, fr=talking?5.2f:1.7f;
     npcVisuals[i].localPosition=npcVisualBase[i]
       +Vector3.up*(Mathf.Sin(Time.unscaledTime*fr+i*1.37f)*amp);
     npcVisuals[i].localRotation=Quaternion.Euler(
       talking?Mathf.Sin(Time.unscaledTime*fr)*3.2f:0f,0f,
       Mathf.Sin(Time.unscaledTime*1.3f+i)*1.6f); }
    Vector3 to=player.position-npcRoots[i].position; to.y=0f;
    float targetYaw=(to.sqrMagnitude<81f&&to.sqrMagnitude>0.04f)
     ?Mathf.Atan2(to.x,to.z)*Mathf.Rad2Deg:HomeYaw[i];
    var target=Quaternion.Euler(0f,targetYaw,0f);
    npcRoots[i].rotation=Quaternion.Slerp(npcRoots[i].rotation,target,
     1f-Mathf.Exp(-3.2f*Time.unscaledDeltaTime));
   }
   var kb=Keyboard.current;
   if(PanelActive){ // E/Space/Enter advance (time is paused; input still reads)
    if(kb!=null&&(kb.eKey.wasPressedThisFrame||kb.spaceKey.wasPressedThisFrame
     ||kb.enterKey.wasPressedThisFrame)) NextLine();
    return;
   }
   cooldown-=Time.deltaTime;
   pollTimer-=Time.deltaTime;
   if(pollTimer<=0f){ pollTimer=1f; GuardSaveReset(); RefreshMarkers(); }
   Vector3 pp=player.position;
   float speed=Time.deltaTime>0f
    ?Vector3.Distance(pp,lastPlayerPos)/Time.deltaTime:0f;
   lastPlayerPos=pp;
   // nearest NPC in range + marker bob/billboard nearby (10 markers, no allocs)
   int near=-1; float best=InteractRange*InteractRange;
   for(int i=0;i<npcRoots.Length;i++){
    Vector3 np=npcRoots[i].position;
    float dx=pp.x-np.x, dz=pp.z-np.z, d2=dx*dx+dz*dz;
    if(d2<best){ best=d2; near=i; }
    if(d2<8100f){ // within 90m: bob + face camera
     var b=bangs[i].transform;
     b.localPosition=new Vector3(0,2.65f+Mathf.Sin(Time.time*2.4f+i)*.12f,0);
     var cam=Camera.main;
     if(cam) b.rotation=Quaternion.LookRotation(b.position-cam.transform.position);
    }
   }
   if(near<0){ nearNpc=-1; dwell=0f; prompted=false; armed=true; return; }
   if(near!=nearNpc){ nearNpc=near; dwell=0f; prompted=false; }
   if(cooldown>0f) return;
   if(!prompted){ prompted=true;
    if(Toast.I) Toast.I.Show(IsUnlocked(near)
     ?$"كلّم {Chapters[near].npc} — {Chapters[near].role}  [E] 💬"
     :$"{Chapters[near].npc}: الفصل بيفتح بعد {Chapters[near].jobs} طلب 🔒");
   }
   if(speed<2.5f) dwell+=Time.deltaTime; else dwell=0f; // dwell only standing still
   if((kb!=null&&kb.eKey.wasPressedThisFrame)||TouchControls.ConsumeInteract()||(armed&&dwell>DwellTime)){
    dwell=0f; prompted=false; OpenChapter(near);
   }
  }
 }
}
