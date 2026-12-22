using System.Collections.Generic;
using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Jobs; using OjolEgypt.UI; using OjolEgypt.AI;
using OjolEgypt.Economy;
namespace OjolEgypt.Systems {
 // p265 HUGE LEAP 71: ghost rival riders. Three AI delivery captains
 // race the SAME order the player accepts: same pickup, same dropoff,
 // on real traffic lanes (right-hand lane offsets on the 78m grid,
 // braking for cars ahead, ghost = no collider so they can never
 // shove the player or traffic). Live leaderboard pill + finish
 // podium + weekly league (points every race, cash prizes at week
 // rollover) + phone league tab. Ready-made models only
 // (DeliveryMotorbike + HeroRiderSeated, ghost-tinted per rival).
 public class GhostRivals : MonoBehaviour {
  public static GhostRivals I;
  public static bool RaceEnabled=true; // test harness disables until its block
  public Player.PlayerController player;
  public const int RivalCount=3;
  public static readonly string[] Names={"كابتن شريف","كابتن مروان","كابتن يوسف"};
  public static readonly string[] Nicknames={"الصاروخ","الغرزة","الهادي"};
  public static readonly string[] BikeNames={"موتوسيكل تركوازي","موتوسيكل أحمر","موتوسيكل بنفسجي"};
  public static readonly Color[] RivalColors={
    new Color(.05f,.75f,.80f),new Color(.92f,.22f,.25f),new Color(.62f,.35f,.95f)};
  static readonly float[] Skill={10.6f,9.7f,8.9f}; // cruise m/s per rival
  public static int BonusFor(int pos)=>pos==1?60:pos==2?35:pos==3?20:10;
  public static int PointsFor(int pos)=>pos==1?10:pos==2?7:pos==3?4:2;
  public static int PrizeFor(int pos)=>pos==1?1500:pos==2?900:pos==3?500:250;

  class Rival{
   public GameObject go; public Transform visual,wheelF,wheelR,plate;
   public List<Vector3> route=new List<Vector3>();
   public float total=1f,travelled,speed,pickupAt,waitLeft;
   public bool waiting,finished; public float finishTime;
   public int stage; // 0 to pickup, 1 waiting, 2 to dropoff, 3 done
   public float Progress=>finished?1f:Mathf.Clamp01(travelled/Mathf.Max(1f,total));
  }
  readonly Rival[] rivals=new Rival[RivalCount];
  Job raceJob; float raceClock,playerTotal=1f,despawnAt=-1f;
  int finishedCount; bool allRivalsDoneSaid;
  public bool RaceActive=>raceJob!=null;
  public int RaceJobId=>raceJob!=null?raceJob.id:-1;
  public int LastPlayerPos{get;private set;}
  public int LastBonus{get;private set;}
  public int LastPoints{get;private set;}
  public int LastPrize{get;private set;}
  public string LastFinishSummary{get;private set;}="";
  public bool RivalFinished(int i)=>rivals[i]!=null&&rivals[i].finished;
  public int RivalStage(int i)=>rivals[i]!=null?rivals[i].stage:-1;
  public float RivalProgress(int i)=>rivals[i]!=null?rivals[i].Progress:0f;
  public Vector3 RivalPos(int i)=>rivals[i]!=null&&rivals[i].go
    ?rivals[i].go.transform.position:Vector3.zero;
  public bool RivalVisible(int i)=>rivals[i]!=null&&rivals[i].go
    &&rivals[i].go.activeInHierarchy;
  public float PlayerProgress{ get{
    if(raceJob==null) return 0f;
    if(LastPlayerPos>0&&despawnAt>0f) return 1f;
    Vector3 pp=PlayerPos();
    float remain;
    if(raceJob.stage==JobStage.WaitingPickup)
      remain=JobSystem.RoadDistance(raceJob.pickup,FinalDrop());
    else if(JobSystem.IsPickupStage(raceJob))
      remain=JobSystem.RoadDistance(pp,raceJob.pickup)
            +JobSystem.RoadDistance(raceJob.pickup,FinalDrop());
    else remain=JobSystem.RoadDistance(pp,FinalDrop());
    return Mathf.Clamp01(1f-remain/Mathf.Max(1f,playerTotal)); } }
  // live rank 1..4 (finished first, then by progress)
  public int PlayerLivePos{ get{
    if(raceJob==null) return 0;
    int pos=1; float mine=PlayerProgress;
    for(int i=0;i<RivalCount;i++){
      if(rivals[i]==null) continue;
      if(rivals[i].finished&&mine<1f) pos++;
      else if(rivals[i].Progress>mine+0.001f) pos++; }
    return Mathf.Clamp(pos,1,4); } }
  public struct Standing{ public string name,bike; public int points;
    public bool isPlayer; public Color color; }
  public int LeagueWeekNow=>(SaveSystem.Data.day-1)/7+1;
  public int RivalPoints(int i){
    var parts=(SaveSystem.Data.leagueRivalPoints??"0,0,0").Split(',');
    int v; return i<parts.Length&&int.TryParse(parts[i],out v)?Mathf.Max(0,v):0; }
  void SetRivalPoints(int i,int v){
    var p=new[]{RivalPoints(0),RivalPoints(1),RivalPoints(2)};
    p[i]=Mathf.Max(0,v);
    SaveSystem.Data.leagueRivalPoints=p[0]+","+p[1]+","+p[2]; }
  public List<Standing> Standings(){
    var d=SaveSystem.Data;
    var list=new List<Standing>{
      new Standing{name="إنت يا كابتن",bike="موتوسيكلك",
        points=d.leaguePoints,isPlayer=true,color=Bootstrap.BrandOrange}};
    for(int i=0;i<RivalCount;i++)
      list.Add(new Standing{name=Names[i]+" «"+Nicknames[i]+"»",
        bike=BikeNames[i],points=RivalPoints(i),color=RivalColors[i]});
    list.Sort((a,b)=>b.points.CompareTo(a.points));
    return list; }
  public int PlayerLeaguePos{ get{
    var s=Standings();
    for(int i=0;i<s.Count;i++) if(s[i].isPlayer) return i+1;
    return 4; } }

  Vector3 PlayerPos()=>player?player.transform.position
    :(JobSystem.I&&JobSystem.I.player?JobSystem.I.player.position:Vector3.zero);
  Vector3 FinalDrop(){
    if(raceJob==null) return Vector3.zero;
    return raceJob.stops!=null&&raceJob.stops.Count>0
      ?raceJob.stops[raceJob.stops.Count-1]:raceJob.dropoff; }
  static bool InCity(Vector3 p)=>Mathf.Abs(p.x)<=335f&&Mathf.Abs(p.z)<=335f;

  void Awake(){ I=this; }
  void Start(){
    BuildUI();
    if(JobSystem.I){
      JobSystem.I.OnStageChanged+=OnStage;
      JobSystem.I.OnCompleted+=OnPlayerCompleted; }
    CheckWeek(); }
  void OnDestroy(){
    if(JobSystem.I){
      JobSystem.I.OnStageChanged-=OnStage;
      JobSystem.I.OnCompleted-=OnPlayerCompleted; } }
  void OnStage(Job j){
    if(RaceEnabled&&j!=null&&j.stage==JobStage.ToPickup
       &&(raceJob==null||raceJob.id!=j.id)) StartRace(j); }
  void OnPlayerCompleted(Job j){
    if(raceJob!=null&&j!=null&&j.id==raceJob.id) FinishPlayerRace(); }

  // ---- weekly league -------------------------------------------------
  public void CheckWeek(){
    var d=SaveSystem.Data;
    if(d.leagueWeek<=0){ d.leagueWeek=LeagueWeekNow; SaveSystem.Save(); return; }
    if(LeagueWeekNow>d.leagueWeek) AwardWeek(); }
  // pays the prize for the current standing, resets points, new week
  public int AwardWeek(){
    var d=SaveSystem.Data;
    int pos=PlayerLeaguePos;
    int prize=PrizeFor(pos);
    LastPrize=prize; d.leagueEarned+=prize;
    if(pos==1) d.leagueTitles++;
    EconomySystem.Earn(prize,"weekly league");
    d.leaguePoints=0; d.leagueRivalPoints="0,0,0";
    d.leagueWeek=LeagueWeekNow;
    SaveSystem.Save();
    if(Toast.I) Toast.I.ShowCash(
      $"🏆 دوري الأسبوع خلص! مركزك {pos} وجايزتك {prize} ج.م");
    RefreshLeaguePanel();
    return prize; }

  // ---- race setup ------------------------------------------------------
  public bool StartRace(Job j){
    if(j==null) return false;
    if(!InCity(j.pickup)||!InCity(j.dropoff)){
      // rivals race city orders only; far districts stay solo
      raceJob=null; HideLeaderboard(); return false; }
    raceJob=j; raceClock=0f; finishedCount=0; allRivalsDoneSaid=false;
    LastPlayerPos=0; LastBonus=0; LastPoints=0; despawnAt=-1f;
    Vector3 pp=PlayerPos();
    playerTotal=Mathf.Max(60f,JobSystem.RoadDistance(pp,j.pickup)
      +JobSystem.RoadDistance(j.pickup,FinalDrop()));
    Vector3 pickupCurb=CurbPoint(j.pickup), dropCurb=CurbPoint(FinalDrop());
    for(int i=0;i<RivalCount;i++){
      var r=rivals[i]??(rivals[i]=new Rival());
      if(!r.go) BuildRival(i,r);
      r.go.SetActive(true);
      Vector3 spawn=SpawnPoint(pp,j.pickup,i);
      r.route=BuildRoute(spawn,pickupCurb,dropCurb,out r.pickupAt);
      r.total=RouteLength(r.route); r.travelled=0f; r.speed=0f;
      r.waiting=false; r.finished=false; r.stage=0; r.waitLeft=0f;
      r.go.transform.position=spawn+Vector3.up*0.35f;
      FaceAlong(r,0f);
    }
    ShowLeaderboard();
    if(Toast.I) Toast.I.Show(
      "🏁 سباق طلب! شريف ومروان ويوسف بيوصّلوا نفس الطلب — اوصل قبلهم");
    if(AudioManager.I) AudioManager.I.OfferPing();
    return true; }
  // curb point on asphalt beside the sidewalk target (never sidewalk):
  // pull the 8.5m sidewalk point back to the 5.4m parking edge
  static Vector3 CurbPoint(Vector3 p){
    float roadX=Mathf.Round(p.x/78f)*78f, roadZ=Mathf.Round(p.z/78f)*78f;
    if(Mathf.Abs(p.x-roadX)<Mathf.Abs(p.z-roadZ))
      return new Vector3(roadX+Mathf.Sign(p.x-roadX)*5.4f,0f,p.z);
    return new Vector3(p.x,0f,roadZ+Mathf.Sign(p.z-roadZ)*5.4f); }
  // start line beside/behind the player, all on right-half asphalt
  Vector3 SpawnPoint(Vector3 pp,Vector3 target,int i){
    float roadX=Mathf.Round(pp.x/78f)*78f, roadZ=Mathf.Round(pp.z/78f)*78f;
    bool vertical=Mathf.Abs(pp.x-roadX)<=Mathf.Abs(pp.z-roadZ);
    float[] lanes={3.2f,5.6f,1.4f}; float[] backs={4f,8f,12f};
    if(vertical){
      float dir=target.z>=pp.z?1f:-1f;
      return new Vector3(roadX+dir*lanes[i],0f,
        Mathf.Clamp(pp.z-dir*backs[i],-312f,312f)); }
    float dirX=target.x>=pp.x?1f:-1f;
    return new Vector3(Mathf.Clamp(pp.x-dirX*backs[i],-312f,312f),0f,
      roadZ-dirX*lanes[i]); }
  // Manhattan route on lane offsets: from -> pickup curb -> drop curb
  List<Vector3> BuildRoute(Vector3 from,Vector3 pickup,Vector3 drop,
                           out float pickupAt){
    var pts=new List<Vector3>{from};
    AppendLeg(pts,from,pickup);
    pickupAt=RouteLength(pts);
    AppendLeg(pts,pickup,drop);
    return pts; }
  void AppendLeg(List<Vector3> pts,Vector3 from,Vector3 to){
    // intersections nearest each end, then L-route between them
    Vector3 a=new Vector3(Mathf.Round(from.x/78f)*78f,0f,
                          Mathf.Round(from.z/78f)*78f);
    Vector3 b=new Vector3(Mathf.Round(to.x/78f)*78f,0f,
                          Mathf.Round(to.z/78f)*78f);
    var corners=new List<Vector3>{from};
    if(Mathf.Abs(a.x-b.x)>1f&&Mathf.Abs(a.z-b.z)>1f){
      corners.Add(new Vector3(b.x,0f,a.z)); }
    corners.Add(b); corners.Add(to);
    for(int i=1;i<corners.Count;i++){
      Vector3 p0=corners[i-1],p1=corners[i];
      if(Vector3.Distance(p0,p1)<2f) continue;
      // lane-offset both ends of a road-aligned segment (right-hand)
      Vector3 d=(p1-p0).normalized;
      Vector3 right=new Vector3(d.z,0f,-d.x); // facing d, right side
      bool aligned=Mathf.Abs(d.x)<0.05f||Mathf.Abs(d.z)<0.05f;
      Vector3 q0=p0,q1=p1;
      if(aligned&&i>1&&i<corners.Count-1){ q0=p0+right*3.2f; q1=p1+right*3.2f; }
      else if(aligned&&i==corners.Count-1&&corners.Count>2){
        q0=p0+right*3.2f; } // approach the curb from the lane
      if(pts.Count==0||Vector3.Distance(pts[pts.Count-1],q0)>1.5f)
        pts.Add(q0);
      pts.Add(q1); }
    // dedupe near-identical neighbours
    for(int i=pts.Count-1;i>0;i--)
      if(Vector3.Distance(pts[i],pts[i-1])<1.2f) pts.RemoveAt(i); }
  static float RouteLength(List<Vector3> pts){
    float s=0f;
    for(int i=1;i<pts.Count;i++) s+=Vector3.Distance(pts[i],pts[i-1]);
    return Mathf.Max(1f,s); }
  Vector3 PointAt(Rival r,float dist,out Vector3 dir){
    float acc=0f; dir=Vector3.forward;
    for(int i=1;i<r.route.Count;i++){
      float seg=Vector3.Distance(r.route[i],r.route[i-1]);
      if(dist<=acc+seg||i==r.route.Count-1){
        float t=seg>0.01f?Mathf.Clamp01((dist-acc)/seg):0f;
        dir=(r.route[i]-r.route[i-1]).normalized;
        return Vector3.Lerp(r.route[i-1],r.route[i],t); }
      acc+=seg; }
    return r.route[r.route.Count-1]; }
  void FaceAlong(Rival r,float dist){
    Vector3 dir; Vector3 p=PointAt(r,dist,out dir);
    r.go.transform.position=p+Vector3.up*0.35f;
    if(dir.sqrMagnitude>0.01f){
      Quaternion want=Quaternion.LookRotation(dir,Vector3.up);
      r.go.transform.rotation=Quaternion.Slerp(
        r.go.transform.rotation,want,0.35f); }
    if(r.visual){ // lean with speed, gentle bob
      float lean=Mathf.Clamp(r.speed*0.7f,0f,7f);
      r.visual.localRotation=Quaternion.Euler(0f,0f,
        Mathf.Sin(raceClock*2.1f+dist*0.05f)*lean*0.25f);
      r.visual.localPosition=new Vector3(0f,
        Mathf.Sin(raceClock*9f+dist*0.6f)*0.012f*Mathf.Clamp01(r.speed/6f),0f); }
    float spin=r.speed*Time.deltaTime*160f;
    if(r.wheelF) r.wheelF.Rotate(spin,0f,0f,Space.Self);
    if(r.wheelR) r.wheelR.Rotate(spin,0f,0f,Space.Self);
    if(r.plate&&Camera.main){ // name plate always faces the camera
      r.plate.rotation=Quaternion.LookRotation(
        r.plate.position-Camera.main.transform.position,Vector3.up); } }

  void BuildRival(int i,Rival r){
    r.go=new GameObject("GhostRival_"+i);
    r.visual=new GameObject("Visual").transform;
    r.visual.SetParent(r.go.transform,false);
    var bike=LoadReady("DeliveryMotorbike",r.visual,
      new Vector3(0f,-0.3f,0f),Quaternion.Euler(-90f,0f,0f),true);
    var rider=LoadReady("HeroRiderSeated",r.visual,
      new Vector3(0f,-0.3f,-0.05f),Quaternion.identity,false);
    if(rider) rider.transform.localScale=Vector3.one*1.07f;
    GhostTint(r.visual,RivalColors[i]);
    foreach(var t in r.visual.GetComponentsInChildren<Transform>(true)){
      if(t.name=="FrontWheel") r.wheelF=t;
      if(t.name=="RearWheel") r.wheelR=t;
      if(t.name=="DeliveryBox"){
        var ls=t.localScale; ls.x*=0.7f; t.localScale=ls; } }
    // coloured ring under the bike (flat annulus look via squashed disc)
    var ring=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
    ring.name="RivalRing"; ring.transform.SetParent(r.go.transform,false);
    ring.transform.localPosition=new Vector3(0f,-0.30f,0f);
    ring.transform.localScale=new Vector3(1.5f,0.03f,1.5f);
    DestroyImmediate(ring.GetComponent<Collider>());
    var rm=new Material(Shader.Find("Universal Render Pipeline/Lit")
      ??Shader.Find("Standard"));
    rm.color=new Color(RivalColors[i].r,RivalColors[i].g,RivalColors[i].b,0.55f);
    MakeTransparent(rm);
    ring.GetComponent<Renderer>().sharedMaterial=rm;
    ring.GetComponent<Renderer>().shadowCastingMode=
      UnityEngine.Rendering.ShadowCastingMode.Off;
    // name plate (world text stays Arabic, like shop signs)
    var plateGo=new GameObject("RivalPlate");
    plateGo.transform.SetParent(r.go.transform,false);
    plateGo.transform.localPosition=new Vector3(0f,2.05f,0f);
    var tm=plateGo.AddComponent<TextMesh>();
    var font=Resources.Load<Font>("Fonts/OjolArabicUI-Bold")
      ??Resources.Load<Font>("Fonts/NotoSansArabic-Bold");
    if(font) tm.font=font;
    tm.text=ArabicShaper.ShapeWorld(Names[i]+" «"+Nicknames[i]+"»");
    tm.fontSize=64; tm.characterSize=0.042f;
    tm.anchor=TextAnchor.MiddleCenter; tm.alignment=TextAlignment.Center;
    tm.color=RivalColors[i];
    var pr=plateGo.GetComponent<Renderer>();
    if(font) pr.sharedMaterial=font.material;
    pr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    r.plate=plateGo.transform;
    r.go.SetActive(false); }
  static GameObject LoadReady(string name,Transform parent,Vector3 pos,
                              Quaternion rot,bool vehicleScale){
    var prefab=Resources.Load<GameObject>("Models/"+name);
    if(!prefab){ Debug.LogWarning("Rival model missing: "+name); return null; }
    var go=Object.Instantiate(prefab,parent); go.name=name;
    go.transform.localPosition=pos; go.transform.localRotation=rot;
    go.transform.localScale=vehicleScale?Vector3.one*100f:Vector3.one;
    foreach(var c in go.GetComponentsInChildren<Collider>()) DestroyImmediate(c);
    foreach(var rd in go.GetComponentsInChildren<Renderer>(true)){
      rd.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
      if(rd is SkinnedMeshRenderer smr) smr.updateWhenOffscreen=true; }
    return go; }
  static void MakeTransparent(Material m){
    if(m.HasProperty("_Surface")) m.SetFloat("_Surface",1f);
    m.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
    m.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
    m.SetInt("_ZWrite",0);
    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
    m.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent; }
  static readonly Dictionary<string,Material> ghostMatCache=
    new Dictionary<string,Material>();
  static void GhostTint(Transform root,Color tint){
    foreach(var rd in root.GetComponentsInChildren<Renderer>(true)){
      var mats=rd.sharedMaterials;
      for(int k=0;k<mats.Length;k++){
        if(!mats[k]) continue;
        string key=mats[k].GetInstanceID()+"|"+tint;
        Material m;
        if(ghostMatCache.TryGetValue(key,out m)){ mats[k]=m; continue; }
        m=new Material(mats[k]); ghostMatCache[key]=m;
        Color c=m.HasProperty("_BaseColor")?m.GetColor("_BaseColor"):m.color;
        Color mixed=Color.Lerp(c,tint,0.45f); mixed.a=0.62f;
        if(m.HasProperty("_BaseColor")) m.SetColor("_BaseColor",mixed);
        m.color=mixed;
        MakeTransparent(m);
        mats[k]=m; }
      rd.sharedMaterials=mats; } }

  // ---- race simulation -------------------------------------------------
  void Update(){
    float dt=Time.deltaTime;
    if(despawnAt>0f&&Time.time>despawnAt){
      despawnAt=-1f; raceJob=null;
      for(int i=0;i<RivalCount;i++)
        if(rivals[i]!=null&&rivals[i].go) rivals[i].go.SetActive(false);
      HideLeaderboard(); }
    if(raceJob!=null){
      // abandoned / slot-switched job cancels the race cleanly
      if(LastPlayerPos==0&&(JobSystem.I==null||JobSystem.I.Active==null
         ||JobSystem.I.Active.id!=raceJob.id)){
        raceJob=null;
        for(int i=0;i<RivalCount;i++)
          if(rivals[i]!=null&&rivals[i].go) rivals[i].go.SetActive(false);
        HideLeaderboard(); }
      else StepRace(dt); }
    if(finishPanel&&finishPanel.activeSelf&&Time.time>finishHideAt)
      finishPanel.SetActive(false);
    UpdateLeaderboard();
    if(leaguePanel&&leaguePanel.activeSelf){
      Vector2 s=HUD.CanvasSize(leaguePanel.transform);
      if((s-lastLeagueCanvas).sqrMagnitude>4f) LayoutLeague(); } }
  public void DebugStep(float dt){ if(raceJob!=null) StepRace(dt); }
  void StepRace(float dt){
    raceClock+=dt; boardTimer-=dt;
    if(boardTimer<=0f) UpdateLeaderboard(true);
    for(int i=0;i<RivalCount;i++){
      var r=rivals[i]; if(r==null||r.finished) continue;
      if(r.waiting){
        r.waitLeft-=dt; r.speed=0f;
        if(r.waitLeft<=0f){ r.waiting=false; r.stage=2; }
        FaceAlong(r,r.travelled); continue; }
      float cruise=Skill[i]*(0.94f+0.10f*Mathf.Sin(raceClock*0.35f+i*2.1f));
      // slow for the next corner
      Vector3 dirNow; PointAt(r,r.travelled+9f,out dirNow);
      Vector3 dirHere; PointAt(r,r.travelled,out dirHere);
      if(Vector3.Dot(dirNow,dirHere)<0.72f) cruise=Mathf.Min(cruise,5.2f);
      // brake for traffic ahead in the same lane (ghost, never shoves)
      Vector3 pos=r.go.transform.position;
      if(trafficCache==null||Time.time>trafficCacheAt){
        trafficCache=Object.FindObjectsByType<TrafficAI>(
          FindObjectsSortMode.None);
        trafficCacheAt=Time.time+1.5f; }
      foreach(var car in trafficCache){
        if(!car) continue;
        if(!car.isActiveAndEnabled) continue;
        Vector3 rel=car.transform.position-pos; rel.y=0f;
        float ahead=Vector3.Dot(rel,dirHere);
        float side=Mathf.Abs(Vector3.Dot(rel,
          new Vector3(dirHere.z,0f,-dirHere.x)));
        if(ahead>1.5f&&ahead<9f&&side<1.7f){
          cruise=Mathf.Min(cruise,Mathf.Max(2.2f,car.Speed)); break; } }
      r.speed=Mathf.MoveTowards(r.speed,cruise,
        (r.speed<cruise?3.4f:7f)*dt);
      r.travelled+=r.speed*dt;
      if(r.stage==0&&r.travelled>=r.pickupAt){
        r.travelled=r.pickupAt; r.waiting=true; r.stage=1;
        r.waitLeft=Mathf.Max(2f,raceJob.waitSeconds*0.6f); }
      else if(r.travelled>=r.total){
        r.travelled=r.total; r.finished=true; r.stage=3;
        r.finishTime=raceClock; finishedCount++;
        if(Toast.I&&LastPlayerPos==0) Toast.I.Show(
          $"🏁 {Names[i]} وصّل! إنت مركزك {PlayerLivePos} دلوقتي");
        if(finishedCount>=RivalCount&&!allRivalsDoneSaid){
          allRivalsDoneSaid=true;
          if(Toast.I) Toast.I.Show(
            "المنافسين التلاتة خلصوا — كمّل طلبك عادي، أجرك كامل"); } }
      FaceAlong(r,r.travelled); } }
  public void ForceFinishRival(int i){
    var r=rivals[i]; if(r==null||r.finished) return;
    r.travelled=r.total; r.waiting=false; r.finished=true; r.stage=3;
    r.finishTime=raceClock; finishedCount++;
    FaceAlong(r,r.travelled); }

  void FinishPlayerRace(){
    int pos=finishedCount+1;
    LastPlayerPos=pos;
    LastBonus=BonusFor(pos); LastPoints=PointsFor(pos);
    var d=SaveSystem.Data;
    d.leagueRaces++; d.leaguePoints+=LastPoints;
    d.leagueEarned+=LastBonus;
    if(pos==1) d.leagueWins++;
    if(d.leagueBestPos==0||pos<d.leagueBestPos) d.leagueBestPos=pos;
    // rivals bank their league points by final rank (progress order)
    var order=new List<int>{0,1,2};
    order.Sort((a,b)=>{
      var ra=rivals[a]; var rb=rivals[b];
      if(ra.finished&&rb.finished)
        return ra.finishTime.CompareTo(rb.finishTime);
      if(ra.finished) return -1;
      if(rb.finished) return 1;
      return rb.Progress.CompareTo(ra.Progress); });
    int rank=1;
    foreach(int i in order){
      if(rank==pos) rank++; // player's slot
      SetRivalPoints(i,RivalPoints(i)+PointsFor(rank));
      rank++; }
    EconomySystem.Earn(LastBonus,"ghost race P"+pos);
    SaveSystem.Save();
    LastFinishSummary=pos==1?"كسبت السباق يا بطل! 🏆"
      :$"خلصت مركز {pos} من 4";
    if(Toast.I) Toast.I.ShowCash(
      $"🏁 {LastFinishSummary} بونص سباق +{LastBonus} ج.م • +{LastPoints} نقطة دوري");
    if(AudioManager.I) AudioManager.I.Cash();
    ShowFinishPanel(pos);
    despawnAt=Time.time+6f;
    RefreshLeaguePanel(); }

  // ---- UI: leaderboard pill, finish podium, league panel ---------------
  GameObject board,finishPanel,leaguePanel;
  Text boardTitle,finishTitle,finishBody,leagueTitle,leagueSub,leagueBody;
  readonly Text[] boardRows=new Text[4];
  readonly Image[] boardBars=new Image[4];
  float finishHideAt,boardTimer,trafficCacheAt; Vector2 lastLeagueCanvas;
  TrafficAI[] trafficCache;
  public bool LeaderboardVisible=>board&&board.activeSelf;
  public bool FinishPanelOpen=>finishPanel&&finishPanel.activeSelf;
  public bool LeaguePanelOpen=>leaguePanel&&leaguePanel.activeSelf;
  Transform CanvasRoot(){
    foreach(var c in Object.FindObjectsByType<Canvas>(
               FindObjectsInactive.Include,FindObjectsSortMode.None))
      if(c.name=="Canvas") return c.transform;
    return null; }
  void BuildUI(){
    var root=CanvasRoot(); if(!root) return;
    // live leaderboard (left-centre, clear of minimap/joystick)
    board=new GameObject("HudPill_League265");
    board.transform.SetParent(root,false);
    var brt=board.AddComponent<RectTransform>();
    brt.anchorMin=brt.anchorMax=new Vector2(0f,0.5f);
    brt.pivot=new Vector2(0f,0.5f);
    brt.anchoredPosition=new Vector2(14f,40f);
    brt.sizeDelta=new Vector2(238f,168f);
    var bimg=board.AddComponent<Image>();
    bimg.sprite=Bootstrap.RoundedSprite; bimg.type=Image.Type.Sliced;
    bimg.color=new Color(.05f,.09f,.19f,.88f); bimg.raycastTarget=false;
    Bootstrap.PanelOutline(board);
    boardTitle=Bootstrap.Txt(board.transform,"🏁 سباق الطلب",19,
      new Vector2(.5f,1f),new Vector2(0f,-20f),Bootstrap.BrandOrangeSoft);
    boardTitle.name="LeagueBoardTitle";
    boardTitle.rectTransform.sizeDelta=new Vector2(226f,30f);
    boardTitle.raycastTarget=false;
    for(int i=0;i<4;i++){
      var row=Bootstrap.Txt(board.transform,"",16,
        new Vector2(.5f,1f),new Vector2(0f,-52f-i*30f),Color.white);
      row.name="LeagueBoardRow"+i;
      row.rectTransform.sizeDelta=new Vector2(222f,26f);
      row.alignment=Loc.English?TextAnchor.MiddleLeft:TextAnchor.MiddleRight;
      row.raycastTarget=false;
      boardRows[i]=row;
      var barGo=new GameObject("LeagueBoardBar"+i);
      barGo.transform.SetParent(board.transform,false);
      var bart=barGo.AddComponent<RectTransform>();
      bart.anchorMin=bart.anchorMax=new Vector2(.5f,1f);
      bart.anchoredPosition=new Vector2(0f,-66f-i*30f);
      bart.sizeDelta=new Vector2(210f,5f);
      var barImg=barGo.AddComponent<Image>();
      barImg.sprite=Bootstrap.RoundedSprite; barImg.type=Image.Type.Sliced;
      barImg.raycastTarget=false;
      boardBars[i]=barImg; }
    board.SetActive(false);
    // finish podium
    finishPanel=MakePanel(root,"LeagueFinishPanel265",520f,380f);
    finishTitle=Bootstrap.Txt(finishPanel.transform,"",30,
      new Vector2(.5f,.5f),new Vector2(0f,140f),Bootstrap.BrandCream);
    finishTitle.name="LeagueFinishTitle";
    finishTitle.font=Bootstrap.DisplayFont;
    finishTitle.rectTransform.sizeDelta=new Vector2(480f,48f);
    finishTitle.raycastTarget=false;
    finishBody=Bootstrap.Txt(finishPanel.transform,"",21,
      new Vector2(.5f,.5f),new Vector2(0f,8f),Color.white);
    finishBody.name="LeagueFinishBody";
    finishBody.rectTransform.sizeDelta=new Vector2(470f,220f);
    finishBody.lineSpacing=1.25f; finishBody.raycastTarget=false;
    var fClose=Bootstrap.Btn(finishPanel.transform,"تمام يا كابتن ✓",
      new Vector2(.5f,.5f),new Vector2(0f,-142f),
      new Vector2(240f,52f),Bootstrap.BrandOrange);
    fClose.name="LeagueFinishClose";
    fClose.onClick.AddListener(()=>{ finishPanel.SetActive(false);
      if(AudioManager.I) AudioManager.I.Click(); });
    finishPanel.SetActive(false);
    // league panel (phone tab + direct open)
    leaguePanel=MakePanel(root,"LeaguePanel265",760f,600f);
    var logo=new GameObject("LeagueLogo");
    logo.transform.SetParent(leaguePanel.transform,false);
    var lrt=logo.AddComponent<RectTransform>();
    lrt.anchorMin=lrt.anchorMax=new Vector2(.5f,.5f);
    lrt.sizeDelta=new Vector2(64f,64f);
    var limg=logo.AddComponent<Image>();
    limg.sprite=Bootstrap.Art("wasselha-logo"); limg.raycastTarget=false;
    logo.name="LeagueLogo265";
    leagueTitle=Bootstrap.Txt(leaguePanel.transform,"🏆 دوري الكباتن",34,
      new Vector2(.5f,.5f),new Vector2(0f,250f),Bootstrap.BrandCream);
    leagueTitle.name="LeagueTitle265";
    leagueTitle.font=Bootstrap.DisplayFont;
    leagueTitle.rectTransform.sizeDelta=new Vector2(560f,50f);
    leagueTitle.raycastTarget=false;
    leagueSub=Bootstrap.Txt(leaguePanel.transform,"",19,
      new Vector2(.5f,.5f),new Vector2(0f,208f),Bootstrap.BrandOrangeSoft);
    leagueSub.name="LeagueSub265";
    leagueSub.rectTransform.sizeDelta=new Vector2(700f,34f);
    leagueSub.raycastTarget=false;
    leagueBody=Bootstrap.Txt(leaguePanel.transform,"",22,
      new Vector2(.5f,.5f),new Vector2(0f,10f),Color.white);
    leagueBody.name="LeagueBody265";
    leagueBody.rectTransform.sizeDelta=new Vector2(700f,360f);
    leagueBody.lineSpacing=1.35f; leagueBody.raycastTarget=false;
    var lClose=Bootstrap.Btn(leaguePanel.transform,"اقفل ✕",
      new Vector2(.5f,.5f),new Vector2(0f,-252f),
      new Vector2(200f,52f),Bootstrap.BrandNavySoft);
    lClose.name="LeagueClose265";
    lClose.onClick.AddListener(()=>{ CloseLeague();
      if(AudioManager.I) AudioManager.I.Click(); });
    leaguePanel.SetActive(false); }
  GameObject MakePanel(Transform root,string name,float w,float h){
    var p=new GameObject(name); p.transform.SetParent(root,false);
    var rt=p.AddComponent<RectTransform>();
    rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f); rt.pivot=new Vector2(.5f,.5f);
    rt.sizeDelta=new Vector2(w,h); rt.anchoredPosition=Vector2.zero;
    var img=p.AddComponent<Image>();
    img.sprite=Bootstrap.RoundedSprite; img.type=Image.Type.Sliced;
    img.color=new Color(.04f,.07f,.15f,.97f);
    Bootstrap.PanelOutline(p); Bootstrap.AccentStrip(p.transform,7f);
    Bootstrap.PanelCanvas(p,55);
    if(!p.GetComponent<ModalIsolation238>())
      p.AddComponent<ModalIsolation238>();
    return p; }
  void ShowLeaderboard(){ if(board){ board.SetActive(true);
    boardTimer=0f; UpdateLeaderboard(true); } }
  void HideLeaderboard(){ if(board) board.SetActive(false); }
  void UpdateLeaderboard(bool force=false){
    if(!board||raceJob==null) return;
    if(!force&&boardTimer>0f) return;
    boardTimer=0.25f;
    var hud=Object.FindFirstObjectByType<HUD>();
    bool modal=hud&&hud.ModalOpen238;
    board.SetActive(!modal);
    if(modal) return;
    var entries=new List<(string name,float prog,Color col,bool done)>{
      ("إنت",PlayerProgress,Bootstrap.BrandOrange,LastPlayerPos>0)};
    for(int i=0;i<RivalCount;i++)
      entries.Add((Names[i],RivalProgress(i),RivalColors[i],
                   RivalFinished(i)));
    entries.Sort((a,b)=>b.prog.CompareTo(a.prog));
    boardTitle.text=ArabicShaper.Shape("🏁 سباق الطلب — مركزك "
      +PlayerLivePos+" من 4");
    for(int i=0;i<4;i++){
      var e=entries[i];
      boardRows[i].text=ArabicShaper.Shape(
        $"{i+1}. {e.name}  {(e.done?"🏁 وصل":((int)(e.prog*100f))+"%")}");
      boardRows[i].color=e.col;
      var bart=boardBars[i].rectTransform;
      float w=Mathf.Max(8f,210f*e.prog);
      bart.sizeDelta=new Vector2(w,5f);
      bart.anchoredPosition=new Vector2(
        Loc.English?-(210f-w)/2f:(210f-w)/2f,-66f-i*30f);
      boardBars[i].color=e.col; } }
  void ShowFinishPanel(int pos){
    if(!finishPanel) return;
    var lines=new List<string>();
    var order=new List<(string name,float prog,bool done,float rank)>{
      ("إنت يا كابتن",1f,true,pos)};
    for(int i=0;i<RivalCount;i++)
      order.Add((Names[i]+" «"+Nicknames[i]+"»",
                 RivalProgress(i),RivalFinished(i),
                 RivalFinished(i)?rivals[i].finishTime/10000f
                                  :10f-RivalProgress(i)));
    order.Sort((a,b)=>a.rank.CompareTo(b.rank));
    string[] medals={"1.","2.","3.","4."};
    for(int i=0;i<4;i++)
      lines.Add($"{medals[i]} {order[i].name}"
        +(order[i].done?" — وصّل":" — لسه في الطريق "
          +(int)(order[i].prog*100f)+"%"));
    finishTitle.text=ArabicShaper.Shape(LastFinishSummary);
    finishBody.text=ArabicShaper.Shape(string.Join("\n",lines)
      +$"\nبونص السباق +{LastBonus} ج.م • نقاط دوري +{LastPoints}"
      +$"\nمركزك في دوري الأسبوع: {PlayerLeaguePos} من 4"
      +$" • نقاطك {SaveSystem.Data.leaguePoints}");
    LayoutFinish();
    finishPanel.SetActive(true);
    finishPanel.transform.SetAsLastSibling();
    finishHideAt=Time.time+8f; }
  void LayoutFinish(){
    if(!finishPanel) return;
    Vector2 s=HUD.CanvasSize(finishPanel.transform);
    float w=Mathf.Min(520f,s.x-24f),h=Mathf.Min(380f,s.y-24f);
    finishPanel.GetComponent<RectTransform>().sizeDelta=new Vector2(w,h);
    finishTitle.rectTransform.anchoredPosition=new Vector2(0f,h/2f-52f);
    finishTitle.rectTransform.sizeDelta=new Vector2(w-40f,48f);
    finishBody.rectTransform.anchoredPosition=new Vector2(0f,6f);
    finishBody.rectTransform.sizeDelta=new Vector2(w-50f,h-170f);
    foreach(var b in finishPanel.GetComponentsInChildren<Button>(true)){
      b.GetComponent<RectTransform>().anchoredPosition=
        new Vector2(0f,-h/2f+44f); } }
  public void OpenLeague(){
    if(finishPanel) finishPanel.SetActive(false);
    if(!leaguePanel) BuildUI();
    if(!leaguePanel) return;
    LayoutLeague(); RefreshLeaguePanel();
    leaguePanel.SetActive(true);
    leaguePanel.transform.SetAsLastSibling(); }
  public void CloseLeague(){ if(leaguePanel) leaguePanel.SetActive(false); }
  void LayoutLeague(){
    if(!leaguePanel) return;
    Vector2 s=HUD.CanvasSize(leaguePanel.transform);
    lastLeagueCanvas=s;
    float w=Mathf.Min(760f,s.x-24f),h=Mathf.Min(620f,s.y-24f);
    leaguePanel.GetComponent<RectTransform>().sizeDelta=new Vector2(w,h);
    var logo=HUD.FindDeep(leaguePanel.transform,"LeagueLogo265");
    if(logo) logo.GetComponent<RectTransform>().anchoredPosition=
      new Vector2(Loc.English?-w/2f+52f:w/2f-52f,h/2f-48f);
    leagueTitle.rectTransform.anchoredPosition=new Vector2(0f,h/2f-48f);
    leagueTitle.rectTransform.sizeDelta=new Vector2(w-240f,50f);
    leagueSub.rectTransform.anchoredPosition=new Vector2(0f,h/2f-92f);
    leagueSub.rectTransform.sizeDelta=new Vector2(w-48f,34f);
    leagueBody.rectTransform.anchoredPosition=new Vector2(0f,-16f);
    leagueBody.rectTransform.sizeDelta=new Vector2(w-56f,h-250f);
    foreach(var b in leaguePanel.GetComponentsInChildren<Button>(true))
      b.GetComponent<RectTransform>().anchoredPosition=
        new Vector2(0f,-h/2f+44f); }
  void RefreshLeaguePanel(){
    if(!leagueBody) return;
    foreach(var b in leaguePanel.GetComponentsInChildren<Button>(true)){
      var bl=b.GetComponentInChildren<Text>();
      if(bl) bl.text=ArabicShaper.Shape("اقفل ✕"); }
    var d=SaveSystem.Data;
    leagueTitle.text=ArabicShaper.Shape("🏆 دوري الكباتن الأسبوعي");
    int daysLeft=7-((d.day-1)%7);
    leagueSub.text=ArabicShaper.Shape(
      $"الأسبوع {d.leagueWeek} • باقي {daysLeft} يوم • مركزك {PlayerLeaguePos} من 4");
    var lines=new List<string>();
    var st=Standings();
    string[] medals={"1.","2.","3.","4."};
    for(int i=0;i<st.Count;i++)
      lines.Add($"{medals[i]} {st[i].name} — {st[i].bike}"
        +$" • {st[i].points} نقطة • جايزة {PrizeFor(i+1)} ج.م");
    lines.Add("");
    lines.Add(RaceActive&&LastPlayerPos==0
      ?$"🏁 سباق شغال دلوقتي — مركزك {PlayerLivePos} من 4"
      :LastPlayerPos>0?$"🏁 آخر سباق خلصته مركز {LastPlayerPos} من 4"
      :"كل طلب تقبله بيبدأ سباق ضد شريف ومروان ويوسف");
    lines.Add("بونص السباق: الأول +60 • التاني +35 • التالت +20 • الرابع +10");
    lines.Add($"سباقاتك {d.leagueRaces} • كسبت {d.leagueWins}"
      +$" • ألقاب دوري {d.leagueTitles} • أرباح دوري {d.leagueEarned} ج.م");
    leagueBody.text=ArabicShaper.Shape(string.Join("\n",lines)); }
  // phone league tab body (PhoneUI renders it as an app screen)
  public string PhoneLeagueText(){
    var d=SaveSystem.Data;
    var lines=new List<string>{
      $"🏆 دوري الكباتن — الأسبوع {d.leagueWeek}",
      $"مركزك {PlayerLeaguePos} من 4 • نقاطك {d.leaguePoints}"};
    var st=Standings();
    string[] medals={"1.","2.","3.","4."};
    for(int i=0;i<st.Count;i++)
      lines.Add($"{medals[i]} {st[i].name} • {st[i].points} نقطة"
        +$" • {PrizeFor(i+1)} ج.م");
    lines.Add(RaceActive&&LastPlayerPos==0
      ?$"🏁 سباق شغال — مركزك {PlayerLivePos} من 4"
      :"اقبل أي طلب واسبق شريف ومروان ويوسف");
    return string.Join("\n",lines); }
 }
}
