using System; using System.Collections.Generic; using UnityEngine;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Vehicle;
namespace OjolEgypt.Systems {
 // Phase228 HUGE LEAP 34: challenge modes — time-trial checkpoint routes,
 // غرزة near-miss combo streak, fragile no-hit delivery run, seeded daily
 // challenge, medals + rewards + results screen (UI/ChallengePanel).
 // Scoring is pure/static so the phase test can verify it exactly.
 public enum ChallengeKind { TimeTrial, GharzaCombo, Fragile, Daily }
 public class ChallengeDef {
  public string id, title, desc, icon;
  public ChallengeKind kind;
  public Vector3[] route;          // checkpoints (route modes)
  public float parGold, parSilver, parBronze; // seconds, or score for combo
  public int rewardGold, rewardSilver, rewardBronze;
  public float duration;           // combo window length
 }
 public class ChallengeResult {
  public ChallengeDef def; public bool finished; public int medal; // 0 none 1 bronze 2 silver 3 gold
  public float time, score; public int hits, bestStreak, reward, xp;
  public bool newBest, dailyRewardPaid;
 }
 public class ChallengeSystem : MonoBehaviour {
  public static ChallengeSystem I { get; private set; }
  public MotorbikeController bike;
  public ChallengeDef Active { get; private set; }
  public int Checkpoint { get; private set; }
  public float Elapsed { get; private set; }
  public float TimeLeft => Active!=null&&Active.duration>0f
    ? Mathf.Max(0f,Active.duration-Elapsed) : 0f;
  public int Score { get; private set; }
  public int Streak { get; private set; }
  public int BestStreak { get; private set; }
  public int Multiplier => Mathf.Clamp(1+Streak/3,1,5); // x1..x5 every 3 غرزات
  public int Hits { get; private set; }
  public float Integrity { get; private set; } = 100f;
  public ChallengeResult LastResult { get; private set; }
  public event Action<ChallengeResult> OnFinished;
  float streakWindow, lastNearMissCheck; int nearMissSeen;
  GameObject markerRoot; Transform markerRing, markerBall; Material markerMat;
  public static bool RingIsAnnulus{get;private set;} // p246 test hook

  // ---- definitions -------------------------------------------------------
  static Vector3 P(float x,float z)=>new Vector3(x,0f,z);
  public static readonly ChallengeDef[] Defs = {
   new ChallengeDef{ id="tt-loop", kind=ChallengeKind.TimeTrial, icon="◷",
    title="سباق الحتة", desc="لفة كاملة حوالين الحي: ٤ بوابات دهب وارجع لنقطة البداية. الدهب تحت ٧٥ ثانية!",
    route=new[]{P(3.2f,74.8f),P(74.8f,74.8f),P(81.2f,3.2f),P(3.2f,-3.2f)},
    parGold=75f,parSilver=100f,parBronze=135f,rewardGold=220,rewardSilver=140,rewardBronze=80 },
   new ChallengeDef{ id="tt-corniche", kind=ChallengeKind.TimeTrial, icon="◷",
    title="طريق الكورنيش", desc="من الحارة للسوق للكورنيش: ٥ بوابات على الطرق الرئيسية. الدهب تحت ١١٠ ثانية!",
    route=new[]{P(3.2f,74.8f),P(74.8f,74.8f),P(81.2f,159.2f),P(159.2f,159.2f),P(159.2f,237.2f)},
    parGold=110f,parSilver=145f,parBronze=190f,rewardGold=300,rewardSilver=190,rewardBronze=110 },
   new ChallengeDef{ id="gharza", kind=ChallengeKind.GharzaCombo, icon="⚡",
    title="كومبو الغرزات", desc="٩٠ ثانية: عدّي جنب العربيات قريب وبسرعة. كل ٣ غرزات ورا بعض المضاعف يعلى لحد ×٥!",
    duration=90f,parGold=900f,parSilver=550f,parBronze=300f,
    rewardGold=260,rewardSilver=170,rewardBronze=100 },
   new ChallengeDef{ id="fragile", kind=ChallengeKind.Fragile, icon="▣",
    title="توصيلة الإزاز", desc="وصّل طرد إزاز عبر ٤ بوابات من غير ما تخبط. كل خبطة بتنقص سلامة الطرد!",
    route=new[]{P(-3.2f,-74.8f),P(-74.8f,-74.8f),P(-81.2f,-3.2f),P(-3.2f,3.2f)},
    parGold=95f,parSilver=130f,parBronze=180f,rewardGold=280,rewardSilver=180,rewardBronze=100 },
  };
  // Daily: seeded by calendar date — same challenge for everyone that day.
  public static ChallengeDef DailyDef(DateTime date){
   int seed=date.Year*10000+date.Month*100+date.Day;
   var rng=new System.Random(seed);
   var baseDef=Defs[rng.Next(Defs.Length)];
   int rot=rng.Next(4); bool mirror=rng.Next(2)==0;
   var d=new ChallengeDef{ id="daily-"+seed, kind=ChallengeKind.Daily,
    icon="★", title="تحدي النهاردة: "+baseDef.title,
    desc="تحدي متولد من تاريخ النهاردة — مكافأته بتتدفع مرة واحدة بس!",
    duration=baseDef.duration,
    parGold=baseDef.parGold,parSilver=baseDef.parSilver,parBronze=baseDef.parBronze,
    rewardGold=baseDef.rewardGold+120,rewardSilver=baseDef.rewardSilver+80,
    rewardBronze=baseDef.rewardBronze+50 };
   if(baseDef.route!=null){ d.route=new Vector3[baseDef.route.Length];
    for(int i=0;i<d.route.Length;i++){ Vector3 p=baseDef.route[i];
     if(mirror) p.x=-p.x;
     for(int r=0;r<rot;r++){ float x=p.x; p.x=-p.z; p.z=x; } // rotate 90° steps
     d.route[i]=p; } }
   return d; }
  public static bool IsCombo(ChallengeDef d)=>
    d!=null&&(d.kind==ChallengeKind.GharzaCombo||d.duration>0f);
  public static bool IsFragile(ChallengeDef d)=>
    d!=null&&d.id!=null&&(d.id.StartsWith("fragile")||d.title.Contains("الإزاز"));

  // ---- pure scoring ------------------------------------------------------
  public static int MedalForTime(float t,ChallengeDef d)=>
    t<=d.parGold?3:t<=d.parSilver?2:t<=d.parBronze?1:0;
  public static int MedalForScore(float s,ChallengeDef d)=>
    s>=d.parGold?3:s>=d.parSilver?2:s>=d.parBronze?1:0;
  public static int MedalForFragile(float t,float integrity,ChallengeDef d){
   if(integrity<=0f) return 0;
   int m=MedalForTime(t,d);
   if(integrity<55f) m=Mathf.Min(m,1);       // battered parcel caps at bronze
   else if(integrity<85f) m=Mathf.Min(m,2);  // gold needs a near-clean run
   return m; }
  public static int RewardFor(ChallengeDef d,int medal)=>
    medal>=3?d.rewardGold:medal==2?d.rewardSilver:medal==1?d.rewardBronze:25;
  public static int ComboPoints(int streakBefore)=>
    40*Mathf.Clamp(1+streakBefore/3,1,5); // 40..200 per غرزة by multiplier
  public static string MedalName(int m)=>
    m>=3?"دهب":m==2?"فضة":m==1?"برونز":"من غير ميدالية";
  public static string FmtTime(float t){
   int m=Mathf.FloorToInt(t/60f); float s=t-m*60f;
   return m>0?$"{m}:{s:00.0}":$"{s:0.0} ث"; }

  // ---- records (SaveData.challengeRecords "id|medal|best") --------------
  public static (int medal,float best) RecordOf(string id){
   SaveSystem.EnsureLoaded();
   foreach(var r in SaveSystem.Data.challengeRecords){
     var p=r.Split('|'); if(p.Length==3&&p[0]==id)
       return (int.TryParse(p[1],out var m)?m:0,
               float.TryParse(p[2],System.Globalization.NumberStyles.Float,
                 System.Globalization.CultureInfo.InvariantCulture,out var b)?b:0f); }
   return (0,0f); }
  static bool StoreRecord(ChallengeDef d,int medal,float value,bool higherBetter){
   var (oldMedal,oldBest)=RecordOf(d.id);
   bool newBest=oldBest<=0f||(higherBetter?value>oldBest:value<oldBest);
   int bestMedal=Mathf.Max(oldMedal,medal);
   float best=newBest?value:oldBest;
   var list=SaveSystem.Data.challengeRecords;
   list.RemoveAll(r=>r.StartsWith(d.id+"|"));
   list.Add(d.id+"|"+bestMedal+"|"+
     best.ToString("0.0",System.Globalization.CultureInfo.InvariantCulture));
   return newBest; }

  void Awake(){ I=this; }
  void OnDestroy(){ if(I==this) I=null; }
  void Start(){ if(bike) bike.OnImpact+=OnBikeImpact; BuildMarker(); }
  void OnBikeImpact(float impact){
   if(Active==null||!IsFragile(Active)||impact<2.5f) return;
   Hits++; Integrity=Mathf.Max(0f,Integrity-(impact-2f)*4f);
   if(UI.Toast.I) UI.Toast.I.Show($"خبطة! سلامة الطرد {Integrity:0}٪");
   if(Integrity<=0f) Finish(false); }
  // test hook + real near-miss feed share this path
  public void RegisterGharza(){
   if(Active==null||!IsCombo(Active)) return;
   Score+=ComboPoints(Streak); Streak++;
   BestStreak=Mathf.Max(BestStreak,Streak); streakWindow=6f;
   if(UI.Toast.I) UI.Toast.I.ShowCash($"غرزة ×{Multiplier}! النقط {Score}"); }
  public void RegisterHit(float impact)=>OnBikeImpact(impact);

  public bool StartChallenge(ChallengeDef def){
   if(def==null||Active!=null) return false;
   SaveSystem.EnsureLoaded();
   Active=def; Checkpoint=0; Elapsed=0f; Score=0; Streak=0; BestStreak=0;
   Hits=0; Integrity=100f; streakWindow=0f;
   nearMissSeen=bike?bike.NearMissCount:0;
   if(UI.Toast.I) UI.Toast.I.Show("بدأ التحدي: "+def.title);
   if(AudioManager.I) AudioManager.I.OfferPing();
   return true; }
  public void Abandon(){ if(Active!=null) Finish(false,true); }
  public Vector3 CurrentTarget=>Active!=null&&Active.route!=null
    &&Checkpoint<Active.route.Length?Active.route[Checkpoint]:Vector3.zero;
  public float TargetDistance=>bike&&Active!=null&&Active.route!=null
    ?Vector3.Distance(bike.transform.position,CurrentTarget):0f;

  void Update(){
   if(markerRoot) markerRoot.SetActive(Active!=null&&Active.route!=null);
   if(Active==null) return;
   Elapsed+=Time.deltaTime;
   if(streakWindow>0f){ streakWindow-=Time.deltaTime;
     if(streakWindow<=0f&&Streak>0){ Streak=0;
       if(UI.Toast.I) UI.Toast.I.Show("انقطع الكومبو!"); } }
   // real غرزات from the bike feed the combo
   if(bike&&IsCombo(Active)&&bike.NearMissCount>nearMissSeen){
     int n=bike.NearMissCount-nearMissSeen; nearMissSeen=bike.NearMissCount;
     for(int i=0;i<n;i++) RegisterGharza(); }
   if(Active.route!=null&&bike){
     Vector3 t=CurrentTarget; Vector3 p=bike.transform.position;
     float dx=p.x-t.x,dz=p.z-t.z;
     if(dx*dx+dz*dz<81f){ // 9m gate radius
       Checkpoint++;
       if(AudioManager.I) AudioManager.I.Pickup();
       if(Checkpoint>=Active.route.Length){ Finish(true); return; }
       if(UI.Toast.I) UI.Toast.I.Show(
         $"بوابة {Checkpoint}/{Active.route.Length} ✓ اللي بعدها {TargetDistance:0} م"); }
     if(markerRoot){ markerRoot.transform.position=new Vector3(t.x,0f,t.z);
       float pulse=1f+Mathf.Sin(Time.time*4f)*0.08f;
       if(markerRing) markerRing.localScale=new Vector3(4.5f*pulse,1f,4.5f*pulse); // p246 annulus outer r=4.5m
       if(markerBall) markerBall.localPosition=
         new Vector3(0f,3.6f+Mathf.Sin(Time.time*3f)*0.4f,0f); } }
   if(IsCombo(Active)&&Elapsed>=Active.duration) Finish(true);
   else if(Active.route!=null&&Elapsed>Active.parBronze+120f) Finish(false);
  }

  ChallengeResult Finish(bool finished,bool abandoned=false){
   var def=Active; if(def==null) return null;
   Active=null;
   var r=new ChallengeResult{ def=def,finished=finished,time=Elapsed,
     score=Score,hits=Hits,bestStreak=BestStreak };
   if(finished){
     r.medal=IsCombo(def)?MedalForScore(Score,def)
       :IsFragile(def)?MedalForFragile(Elapsed,Integrity,def)
       :MedalForTime(Elapsed,def);
     r.reward=RewardFor(def,r.medal);
     r.xp=15+r.medal*15;
     bool daily=def.kind==ChallengeKind.Daily;
     string dailyKey="ojol.dailyPaid."+def.id;
     if(daily&&PlayerPrefs.GetInt(dailyKey,0)==1){
       r.reward=0; r.dailyRewardPaid=false; } // replay for medal, no double pay
     else { r.dailyRewardPaid=daily;
       if(daily){ PlayerPrefs.SetInt(dailyKey,1); PlayerPrefs.Save(); } }
     if(r.reward>0) EconomySystem.Earn(r.reward,"challenge "+def.id);
     EconomySystem.AddXp(r.xp);
     r.newBest=StoreRecord(def,r.medal,
       IsCombo(def)?Score:Elapsed,IsCombo(def));
     SaveSystem.Save();
     if(AudioManager.I) AudioManager.I.Cash();
   }
   LastResult=r; OnFinished?.Invoke(r);
   if(UI.ChallengePanel.I) UI.ChallengePanel.I.ShowResults(r);
   return r; }
  // test hook: force-finish with current state
  public ChallengeResult DebugFinish(bool finished=true)=>Finish(finished);

  void BuildMarker(){
   markerRoot=new GameObject("ChallengeMarker");
   markerMat=new Material(Shader.Find("Universal Render Pipeline/Unlit")
     ??Shader.Find("Unlit/Color"));
   if(markerMat.HasProperty("_Surface")) markerMat.SetFloat("_Surface",1f);
   if(markerMat.HasProperty("_Mode")) markerMat.SetFloat("_Mode",3f);
   markerMat.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
   markerMat.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
   markerMat.SetInt("_ZWrite",0);
   markerMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
   markerMat.EnableKeyword("_ALPHABLEND_ON");
   markerMat.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent;
   markerMat.color=new Color(1f,0.78f,0.15f,0.85f); // gold gate ring
   GameObject Part(string n,PrimitiveType t,Vector3 pos,Vector3 sc){
     var go=GameObject.CreatePrimitive(t); go.name=n;
     Destroy(go.GetComponent<Collider>());
     go.transform.SetParent(markerRoot.transform,false);
     go.transform.localPosition=pos; go.transform.localScale=sc;
     var rr=go.GetComponent<Renderer>(); rr.sharedMaterial=markerMat;
     rr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
     rr.receiveShadows=false; return go; }
   // p246: beam gets its own faint material; the old shared 0.55-alpha
   // solid cylinder ring read as a giant yellow pancake sealing the
   // market lane (phase245-cart). Ring is now a flat annulus like the
   // job marker (p235), road/produce visible inside it.
   var beamMat=new Material(markerMat); beamMat.color=new Color(1f,0.78f,0.15f,0.20f);
   var beamGo=Part("ChallengeBeam",PrimitiveType.Cylinder,new Vector3(0f,11f,0f),
        new Vector3(0.7f,11f,0.7f));
   beamGo.GetComponent<Renderer>().sharedMaterial=beamMat;
   var ringGo=new GameObject("ChallengeRing");
   ringGo.transform.SetParent(markerRoot.transform,false);
   ringGo.transform.localPosition=new Vector3(0f,0.07f,0f);
   ringGo.transform.localScale=new Vector3(4.5f,1f,4.5f);
   ringGo.AddComponent<MeshFilter>().sharedMesh=OjolEgypt.Jobs.JobMarker.AnnulusMesh();
   var rrr=ringGo.AddComponent<MeshRenderer>(); rrr.sharedMaterial=markerMat;
   rrr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   rrr.receiveShadows=false; markerRing=ringGo.transform; RingIsAnnulus=true;
   var ball=Part("ChallengeBall",PrimitiveType.Sphere,
        new Vector3(0f,3.6f,0f),new Vector3(1.1f,1.1f,1.1f));
   ball.transform.localRotation=Quaternion.Euler(45f,45f,0f);
   markerBall=ball.transform;
   markerRoot.SetActive(false); }
 }
}
