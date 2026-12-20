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
   public Chapter(string ti,string n,string r,int j,int rew,Vector3 a,Color c,params Line[] l){
    title=ti; npc=n; role=r; jobs=j; reward=rew; at=a; coat=c; lines=l; } }
  static Line N(string t)=>new Line(false,t);
  static Line P(string t)=>new Line(true,t);

  // jobs thresholds spread over the whole arc (story ends ~150, see EconomySystem)
  static readonly Chapter[] Chapters={
   new Chapter("أول يوم شغل","الحاج محمود","صاحب القهوة",0,50,new Vector3(30f,0,11.5f),
    new Color(.45f,.30f,.18f),
    N("أهلاً يا كابتن! شكلك جديد في الحتة…\nأنا الحاج محمود، والقهوة دي مكتبك من النهاردة."),
    P("أهلاً يا حاج. أنا لسه بادئ توصيل،\nوالموتوسيكل ده كل اللي حيلتي."),
    N("كل الكبار بدأوا كده يا ابني.\nالمهم الزبون يوصله الأوردر سخن وانت مبتسم."),
    P("حاضر يا حاج، هثبت نفسي طلب ورا طلب."),
    N("خد دي عربون محبة، وعدّي عليّا\nكل ما تخلّص شوية طلبات، عندي كلام ليك."),
    P("ربنا يخليك يا حاج محمود!")),
   new Chapter("أول طلب","عم حسن","البقّال في السوق",1,75,new Vector3(34.5f,0,-20f),
    new Color(.25f,.45f,.30f),
    N("إنت اللي وصّلت أول أوردر من شوية؟\nالزبون كلمني قال عليك كلام حلو أوي."),
    P("بجد يا عم حسن؟ كنت متوتر وأنا بسوق،\nبس وصل في معاده الحمد لله."),
    N("السوق ده قلب الحتة يا كابتن،\nواللي يكسب ثقة التجار يكسب الشغل كله."),
    P("أنا جاهز لأي طلب، خضار ولا بقالة ولا غيره."),
    N("تمام. خليك قريب من السوق وقت الذروة،\nالطلبات هنا ما بتخلصش."),
    P("عينيا يا عم حسن، شكراً على النصيحة.")),
   new Chapter("معروف في الحتة","أستاذة منى","الصيدلانية",5,150,new Vector3(46f,0,11.5f),
    new Color(.85f,.85f,.88f),
    N("كابتن، الناس بقت تسأل عليك بالاسم!\nخمس طلبات وخلاص بقيت معروف في الحتة."),
    P("دي أحلى حاجة سمعتها من يوم ما بدأت\nيا أستاذة منى."),
    N("طلبات الصيدلية حساسة، الدوا لازم يوصل\nبسرعة وبهدوء، وأنا واثقة فيك."),
    P("أي طلب دوا اعتبريه أولوية عندي،\nما تقلقيش خالص."),
    N("خد المكافأة دي من الصيدلية،\nوخليك دايماً قد الثقة."),
    P("تسلمي يا أستاذة، مش هنسى وقفتك.")),
   new Chapter("الموتوسيكل بيشتكي","الأسطى رمضان","الميكانيكي",10,250,new Vector3(-30f,0,15.5f),
    new Color(.20f,.25f,.45f),
    N("صوت الموتوسيكل ده بيقول إنه تعب يا كابتن.\nعشر طلبات على الطريق مش هزار."),
    P("حاسس بيه بيقطّع في المطالع يا أسطى،\nوخايف يعطّل بيا في طلب مهم."),
    N("الصيانة أول بأول أرخص من العطلة.\nوكل ما تكبر، فكّر في موتوسيكل أقوى."),
    P("بحوّش فعلاً، نفسي أطوّره قريب."),
    N("خد دول مني مساهمة في التطوير،\nوعدّي عليّا قبل ما يعطّل بيك."),
    P("إنت سند يا أسطى رمضان، ربنا يباركلك.")),
   new Chapter("طعم النجاح","الحاجة أم كريم","صاحبة محل الكشري",20,400,new Vector3(18.5f,0,11f),
    new Color(.70f,.25f,.35f),
    N("عشرين طلب يا كابتن! اقعد كل طبق كشري\nعلى حسابي، شكلك ما كلتش من الصبح."),
    P("تسلم إيدك يا حاجة، أكلك هو اللي\nبيشيلني طول اليوم والله."),
    N("الزباين بيطلبوا الكشري وبيقولوا\nعايزين الكابتن اللي بيوصّل بسرعة."),
    P("ده من ذوقهم، وأنا بحاول ما أتأخرش\nعلى حد أبداً."),
    N("خد المكافأة دي وكلّم أهلك طمّنهم عليك،\nالأم قلبها بيحس."),
    P("حاضر يا حاجة أم كريم، ربنا يخليكي لينا.")),
   new Chapter("بركة الحتة","الشيخ عبد الرحمن","عند الجامع الكبير",35,600,new Vector3(-35.5f,0,80.5f),
    new Color(.92f,.90f,.82f),
    N("السلام عليكم يا ابني. سمعت إنك بتساعد\nكبار السن وتوصّلهم طلباتهم لباب البيت."),
    P("وعليكم السلام يا شيخنا. ده واجب،\nالحتة دي أهلي وناسي."),
    N("الأمانة في الشغل عبادة يا كابتن.\nخليك صادق في المواعيد، ربنا هيفتحلك أبواب."),
    P("دعواتك يا شيخ عبد الرحمن،\nهي دي المكسب الحقيقي."),
    N("أهل الحتة جمعولك هدية صغيرة تقديراً ليك.\nربنا يبارك في رزقك وصحتك."),
    P("جزاكم الله خيراً، مش عارف أقول إيه.")),
   new Chapter("زحمة السوق","كابتن سيد","سواق الميكروباص",55,900,new Vector3(34.5f,0,74f),
    new Color(.85f,.55f,.15f),
    N("يا كابتن! خمسة وخمسين طلب ولسه\nبتعدّي من زحمة السوق زي السهم؟"),
    P("اتعلمت الحواري المختصرة يا كابتن سيد،\nبس دايماً على مهلي عند الناس."),
    N("أنا بسوق ميكروباص من عشرين سنة،\nوبقولك: إنت بقيت علامة في الشارع ده."),
    P("شهادة أعتز بيها من سواق قديم زيك."),
    N("خد دي من سواقين الموقف كلهم،\nبنعتبرك واحد مننا خلاص."),
    P("ربنا يخليكوا، الطريق بيجمعنا دايماً.")),
   new Chapter("شاي على الكورنيش","عم فؤاد","بتاع الشاي على الكورنيش",80,1300,new Vector3(-213f,0,325.5f),
    new Color(.15f,.40f,.70f),
    N("تمانين طلب يا وحش! اقعد اشرب شاي\nوبص على النيل، إنت تستاهل تريّح."),
    P("الكورنيش ده أحلى مكان أختم بيه اليوم\nيا عم فؤاد، والشاي بتاعك مالوش حل."),
    N("فاكر أول يوم؟ كنت بتسأل على العناوين.\nدلوقتي الزباين هي اللي بتدوّر عليك."),
    P("المشوار كان طويل بس كل خطوة\nعلمتني حاجة جديدة."),
    N("خد المكافأة دي يا بطل،\nوالشاي عليّا طول ما إنت بتعدّي."),
    P("تسلم يا عم فؤاد، ده كرم كبير.")),
   new Chapter("اسم على الموبايل","نادية","صاحبة محل الموبايلات",110,1800,new Vector3(43.5f,0,-74f),
    new Color(.55f,.30f,.65f),
    N("كابتن، اسمك بقى بيظهر في تقييمات\nالزباين كل يوم، مية وعشرة طلب!"),
    P("التقييم الحلو بيجيب شغل أكتر يا نادية،\nعشان كده بحافظ على كل طلب."),
    N("فكّرت تعمل فريق توصيل صغير؟\nناس كتير عايزة تشتغل معاك وتتعلم منك."),
    P("حلمي يكبر شوية شوية،\nبس الأول أثبّت رجلي على الآخر."),
    N("خد المكافأة دي استثمار في حلمك،\nوأنا أول زبونة عند فريقك."),
    P("كلامك ده وقود يا نادية، شكراً بجد.")),
   new Chapter("أسطورة الدليفري","أستاذ وليد","مدير شركة وصّلها",150,3000,new Vector3(35f,0,325.5f),
    new Color(.12f,.14f,.22f),
    N("مية وخمسين طلب وتقييم يشرف أي شركة.\nأنا وليد من شركة وصّلها، وجاي بعرض ليك."),
    P("أهلاً يا أستاذ وليد. أنا بدأت من الصفر\nفي الحتة دي، وهي اللي عملتني."),
    N("عشان كده عايزينك تقود فريق التوصيل\nفي الحي كله، باسمك إنت."),
    P("ده حلم عمري… بس بشرط: الفريق يبقى\nمن شباب الحتة، ونتعلم كلنا مع بعض."),
    N("اتفقنا يا كابتن. دي مكافأة التوقيع،\nومن النهاردة إنت أسطورة الدليفري رسمياً."),
    P("الحمد لله! المشوار لسه بيبدأ.")),
  };

  const string Pref="ojol.story.";
  const float InteractRange=3.4f, DwellTime=1.5f;
  Transform player;
  GameObject panel; Text titleText, speakerText, lineText, countText, nextLabel;
  Transform[] npcRoots; Renderer[] rings; TextMesh[] bangs;
  // p54 home yaw per chapter, toward the street/lane each NPC serves:
  // ahwa SE, market E, pharmacy SW, workshop SE, koshary S, mosque S,
  // microbus E, corniche S, mobile shop W, corniche S.
  static readonly float[] HomeYaw={135f,110f,-135f,135f,165f,175f,105f,190f,-105f,185f};
  int chapter=-1, line; float dwell, cooldown, pollTimer;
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
  void BuildPanel(Transform root){
   panel=new GameObject("StoryPanel"); panel.transform.SetParent(root,false);
   var rt=panel.AddComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=new Vector2(.5f,0f);
   rt.sizeDelta=new Vector2(980,300); rt.anchoredPosition=new Vector2(0,168);
   panel.AddComponent<Image>().color=new Color(.06f,.08f,.14f,.96f);
   titleText=Bootstrap.Txt(panel.transform,"",27,new Vector2(.5f,1),new Vector2(0,-34),
    new Color(1f,.85f,.25f));
   speakerText=Bootstrap.Txt(panel.transform,"",30,new Vector2(.5f,1),new Vector2(0,-78),
    new Color(1f,.75f,.35f));
   lineText=Bootstrap.Txt(panel.transform,"",30,new Vector2(.5f,.5f),new Vector2(0,6),Color.white);
   lineText.rectTransform.sizeDelta=new Vector2(900,120);
   lineText.verticalOverflow=VerticalWrapMode.Overflow;
   countText=Bootstrap.Txt(panel.transform,"",22,new Vector2(0,0),new Vector2(70,34),
    new Color(.7f,.75f,.85f));
   countText.rectTransform.sizeDelta=new Vector2(120,40);
   var next=Bootstrap.Btn(panel.transform,"كمّل ▶",new Vector2(.5f,0),new Vector2(150,36),
    new Vector2(240,58),new Color(.15f,.65f,.3f));
   nextLabel=next.GetComponentInChildren<Text>();
   next.onClick.AddListener(()=>{ if(AudioManager.I) AudioManager.I.Click(); NextLine(); });
   var close=Bootstrap.Btn(panel.transform,"اقفل ✕",new Vector2(.5f,0),new Vector2(-150,36),
    new Vector2(200,58),new Color(.45f,.25f,.25f));
   close.onClick.AddListener(()=>{ if(AudioManager.I) AudioManager.I.Click(); Close(); });
   var prev=Bootstrap.Btn(panel.transform,"الفصل اللي قبله",new Vector2(0,1),new Vector2(125,-34),
    new Vector2(230,50),new Color(.25f,.3f,.45f));
   prev.onClick.AddListener(()=>{ if(AudioManager.I) AudioManager.I.Click(); OpenChapter(chapter-1); });
   var nxt=Bootstrap.Btn(panel.transform,"الفصل اللي بعده",new Vector2(1,1),new Vector2(-125,-34),
    new Vector2(230,50),new Color(.25f,.3f,.45f));
   nxt.onClick.AddListener(()=>{ if(AudioManager.I) AudioManager.I.Click(); OpenChapter(chapter+1); });
   panel.SetActive(false);
  }
  void BuildNpcs(){
   npcRoots=new Transform[Chapters.Length];
   rings=new Renderer[Chapters.Length]; bangs=new TextMesh[Chapters.Length];
   var skin=new Color(.85f,.65f,.5f);
   for(int i=0;i<Chapters.Length;i++){
    var ch=Chapters[i];
    var go=new GameObject("StoryNpc_"+i); go.transform.SetParent(transform,false);
    go.transform.position=ch.at; npcRoots[i]=go.transform;
    // p53 detailed NPC: p52 cart shot was a green capsule, arms lost in
    // the coat, yellow disc cap, no face. Shoulders/placket/sash, arms
    // angled forward with skin hands, face + beard/moustache, headwear
    // per character (taqiya/turban/hijab/cap/suit), facing the street.
    bool female=i==2||i==4||i==8;
    Color coat=ch.coat, dark=new Color(coat.r*.72f,coat.g*.72f,coat.b*.72f);
    Color skinI=new Color(.85f-.05f*(i%3),.65f-.04f*(i%3),.5f-.03f*(i%3));
    go.transform.rotation=Quaternion.Euler(0f,HomeYaw[i],0f); // p54 per-NPC street-facing yaw (p53 sign rule faced عم حسن SW, back to the market lane)
    Part(go,PrimitiveType.Cylinder,new Vector3(0,.55f,0),new Vector3(.60f,.55f,.56f),coat); // robe skirt
    Part(go,PrimitiveType.Cylinder,new Vector3(0,.08f,0),new Vector3(.64f,.08f,.60f),dark); // hem
    Part(go,PrimitiveType.Capsule,new Vector3(0,1.12f,0),new Vector3(.54f,.34f,.46f),coat); // torso
    Part(go,PrimitiveType.Sphere,new Vector3(0,1.38f,0),new Vector3(.62f,.34f,.48f),coat); // shoulders
    Part(go,PrimitiveType.Cylinder,new Vector3(0,.98f,0),new Vector3(.56f,.07f,.52f),dark); // sash/belt
    Part(go,PrimitiveType.Cube,new Vector3(0,1.24f,.24f),new Vector3(.09f,.42f,.04f),dark); // placket
    for(int b=0;b<3;b++) Part(go,PrimitiveType.Cube,new Vector3(0,1.38f-b*.14f,.27f),
      Vector3.one*.04f,new Color(.9f,.85f,.7f)); // buttons
    if(i==2) foreach(float sx in new[]{-1f,1f}) // pharmacist lab-coat lapels
      Part(go,PrimitiveType.Cube,new Vector3(sx*.13f,1.30f,.24f),new Vector3(.16f,.34f,.03f),
        new Color(.96f,.96f,.97f));
    if(i==4) Part(go,PrimitiveType.Cube,new Vector3(0,.92f,.27f),new Vector3(.42f,.52f,.03f),
      new Color(.92f,.88f,.80f)); // koshary apron
    if(i==9){ Part(go,PrimitiveType.Cube,new Vector3(0,1.22f,.25f),new Vector3(.20f,.44f,.03f),
        new Color(.94f,.94f,.95f)); // suit shirt
      Part(go,PrimitiveType.Cube,new Vector3(0,1.18f,.27f),new Vector3(.07f,.38f,.03f),
        new Color(.55f,.12f,.16f)); } // tie
    foreach(float sx in new[]{-1f,1f}){
     var arm=Part(go,PrimitiveType.Capsule,new Vector3(sx*.35f,1.12f,.10f),
       new Vector3(.16f,.30f,.16f),coat);
     arm.transform.localRotation=Quaternion.Euler(38f,0f,sx*14f); // forearms forward
     Part(go,PrimitiveType.Sphere,new Vector3(sx*.40f,.86f,.28f),Vector3.one*.15f,skinI); // hand
     Part(go,PrimitiveType.Cube,new Vector3(sx*.16f,.05f,.16f),new Vector3(.18f,.10f,.36f),
      new Color(.25f,.18f,.12f)); } // shoe
    Part(go,PrimitiveType.Cylinder,new Vector3(0,1.52f,0),new Vector3(.17f,.12f,.17f),skinI); // neck
    Part(go,PrimitiveType.Sphere,new Vector3(0,1.72f,0),new Vector3(.42f,.46f,.42f),skinI); // head
    foreach(float sx in new[]{-1f,1f}){
     Part(go,PrimitiveType.Sphere,new Vector3(sx*.09f,1.76f,.215f),Vector3.one*.045f,
       new Color(.08f,.06f,.05f)); // eye
     Part(go,PrimitiveType.Cube,new Vector3(sx*.09f,1.83f,.20f),new Vector3(.09f,.025f,.02f),
       new Color(.15f,.10f,.07f)); } // brow
    Part(go,PrimitiveType.Sphere,new Vector3(0,1.70f,.22f),new Vector3(.07f,.10f,.07f),skinI); // nose
    if(female){ // hijab drape over head/shoulders, face framed
     Part(go,PrimitiveType.Sphere,new Vector3(0,1.78f,-.06f),new Vector3(.50f,.52f,.50f),
       i==2?new Color(.35f,.50f,.75f):i==4?new Color(.92f,.88f,.82f):new Color(.55f,.35f,.65f));
     Part(go,PrimitiveType.Cylinder,new Vector3(0,1.48f,-.04f),new Vector3(.52f,.16f,.50f),
       i==2?new Color(.35f,.50f,.75f):i==4?new Color(.92f,.88f,.82f):new Color(.55f,.35f,.65f));
     Part(go,PrimitiveType.Sphere,new Vector3(0,1.72f,.05f),new Vector3(.40f,.44f,.40f),skinI);
     foreach(float sx in new[]{-1f,1f})
       Part(go,PrimitiveType.Sphere,new Vector3(sx*.09f,1.76f,.24f),Vector3.one*.045f,
         new Color(.08f,.06f,.05f));
     Part(go,PrimitiveType.Cube,new Vector3(0,1.60f,.24f),new Vector3(.10f,.03f,.02f),
       new Color(.65f,.30f,.28f)); // lips
    } else {
     if(i!=9) Part(go,PrimitiveType.Sphere,new Vector3(0,1.63f,.15f),new Vector3(.32f,.26f,.26f),
       i==5?new Color(.80f,.80f,.78f):new Color(.16f,.11f,.08f)); // beard
     Part(go,PrimitiveType.Cube,new Vector3(0,1.63f,.22f),new Vector3(.16f,.04f,.03f),
       i==5?new Color(.80f,.80f,.78f):new Color(.16f,.11f,.08f)); // moustache
     if(i==0||i==5){ // turban wrap
       Part(go,PrimitiveType.Cylinder,new Vector3(0,1.94f,0),new Vector3(.50f,.16f,.50f),
         new Color(.94f,.92f,.86f));
       Part(go,PrimitiveType.Sphere,new Vector3(0,2.02f,0),new Vector3(.42f,.24f,.42f),
         new Color(.94f,.92f,.86f));
     } else if(i==3||i==6){ // work cap with brim
       Part(go,PrimitiveType.Sphere,new Vector3(0,1.90f,0),new Vector3(.46f,.26f,.46f),
         i==3?new Color(.20f,.25f,.45f):new Color(.85f,.55f,.15f));
       Part(go,PrimitiveType.Cube,new Vector3(0,1.86f,.28f),new Vector3(.34f,.04f,.24f),
         i==3?new Color(.16f,.20f,.38f):new Color(.72f,.45f,.12f));
     } else if(i==9){ // suit hair
       Part(go,PrimitiveType.Sphere,new Vector3(0,1.90f,-.03f),new Vector3(.44f,.28f,.44f),
         new Color(.10f,.08f,.07f));
     } else { // taqiya
       Part(go,PrimitiveType.Cylinder,new Vector3(0,1.93f,0),new Vector3(.44f,.13f,.44f),
         new Color(.92f,.88f,.80f)); }
    }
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
    // Phase 58 renderer budget: ~29 detail parts -> one mesh per
    // material; ring (state colour) and bang (bob/billboard) stay live.
    StaticCombiner.Combine(go.transform,"P58Npc",
     t=>t.name=="NpcRing"||t.name=="Bang");
   }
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
   }
  }
  public bool OpenChapter(int i){
   if(panel==null||i<0||i>=Chapters.Length) return false;
   SaveSystem.EnsureLoaded();
   if(!IsUnlocked(i)){
    if(Toast.I) Toast.I.Show(
     $"الفصل ده بيفتح بعد {Chapters[i].jobs} طلب — إنت عملت {SaveSystem.Data.jobsDone} 🔒");
    return false;
   }
   chapter=i; line=0; ShowLine(); panel.SetActive(true);
   if(GameManager.I) GameManager.I.SetState(GameState.Paused); else Time.timeScale=0f;
   return true;
  }
  void ShowLine(){
   var ch=Chapters[chapter]; var l=ch.lines[line];
   titleText.text=ArabicShaper.Shape(
    $"📖 الفصل {chapter+1}/{Chapters.Length}: {ch.title}");
   speakerText.text=ArabicShaper.Shape(l.player
    ?SaveSystem.Data.riderName:$"{ch.npc} — {ch.role}");
   speakerText.color=l.player?new Color(.55f,.85f,1f):new Color(1f,.75f,.35f);
   lineText.text=ArabicShaper.Shape(l.text);
   countText.text=ArabicShaper.Shape($"{line+1}/{ch.lines.Length}");
   if(nextLabel) nextLabel.text=ArabicShaper.Shape(
    line>=ch.lines.Length-1?"تمام ✓":"كمّل ▶");
  }
  public void NextLine(){
   if(!PanelActive||chapter<0) return;
   if(line<Chapters[chapter].lines.Length-1){ line++; ShowLine(); return; }
   int done=chapter; Close(); ClaimReward(done); // last line: finish + pay once
  }
  void ClaimReward(int i){
   if(IsClaimed(i)) return; // replay: no second payout
   PlayerPrefs.SetInt(Pref+"ch"+i,1);
   PlayerPrefs.SetInt(Pref+"lastJobs",SaveSystem.Data.jobsDone); PlayerPrefs.Save();
   var ch=Chapters[i];
   EconomySystem.Earn(ch.reward,"story chapter "+(i+1));
   EconomySystem.AddXp(Mathf.Max(10,ch.reward/5));
   if(Toast.I) Toast.I.Show($"📖 خلّصت فصل «{ch.title}»  +{ch.reward} ج.م 🎉");
   if(AudioManager.I) AudioManager.I.Cash();
   RefreshMarkers(); OnChapterCompleted?.Invoke(i);
  }
  public void Close(){
   bool was=PanelActive;
   if(panel) panel.SetActive(false);
   cooldown=2f; dwell=0f; prompted=false; armed=false; // dwell won't reopen instantly
   if(!was) return; // defensive Close() must not unpause someone else's panel
   if(GameManager.I) GameManager.I.SetState(GameState.Playing); else Time.timeScale=1f;
  }
  void Update(){
   if(panel==null||player==null) return;
   // p54 NPC facing: turn smoothly to the player inside 9m (dialogue
   // included, unscaled so pause does not freeze the turn), else ease
   // back to the street-facing home yaw. 10 NPCs, no allocations.
   if(npcRoots!=null) for(int i=0;i<npcRoots.Length;i++){
    if(!npcRoots[i]) continue;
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
