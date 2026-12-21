using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using OjolEgypt.AI; using OjolEgypt.City; using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player; using OjolEgypt.Vehicle;
namespace OjolEgypt.Systems {
 // Phase 227 HUGE LEAP 33 police & traffic-rules depth.
 // Fair by design (the anti-Ojol grind rule applies to cops too):
 //  * only offences a nearby police car with line-of-sight actually sees
 //    count -- nobody saw it, no punishment;
 //  * first offence = warning, then a ticket (unpaid fine, pay it at the
 //    police station kiosk «قسم الشرطة», partial payment allowed), then
 //    wanted stars 1-3 and a chase you can genuinely escape;
 //  * the pursuer is capped below a well-ridden bike, turns wide, slows
 //    near you and never rams; breaking sight/distance for a few seconds
 //    ends the chase, clean riding decays stars, fines are capped and
 //    cash never goes negative.
 // Offences: speeding, red light, wrong way (sustained, deep in the
 // oncoming lane -- filtering between cars never counts), pavement
 // riding (sustained on the sidewalk strip, not kerb hops or alleys).
 public class PoliceSystem : MonoBehaviour {
  public static PoliceSystem I;
  public MotorbikeController bike; public PlayerController player;
  public float speedLimitKmh=50f, offenceKmh=58f, sightRange=48f;
  public static readonly Vector3 StationPos=new Vector3(24f,0f,-6.45f); // p227 قسم الشرطة marker
  const float Pitch=78f, RoadHalf=7f;
  readonly List<TrafficAI> cops=new List<TrafficAI>();
  readonly List<GameObject> sirensR=new List<GameObject>(), sirensB=new List<GameObject>();
  int warnings, stars, escapes, busts, tickets;
  float cooldown, cleanTimer, scanTimer, speedingFor, wrongFor, paveFor, grace=15f;
  float starDecay, escapeFor, bustFor, hornTimer, copSpeed, copSpeed2;
  string lastCell="", lastOffence="";
  TrafficAI pursuer, pursuer2;
  GameObject wantedPill; Text wantedText; float pillTimer;
  public int WantedStars=>stars;
  public int Warnings=>warnings;
  public bool Chasing=>pursuer!=null;
  public int Escapes=>escapes; public int Busts=>busts; public int Tickets=>tickets;
  public string LastOffence=>lastOffence;
  public int UnpaidFines=>SaveSystem.Data!=null?SaveSystem.Data.unpaidFines:0;
  public float PursuerDistance=>pursuer&&bike?Vector3.Distance(pursuer.transform.position,bike.transform.position):999f;
  void Awake(){ I=this; }
  void Start(){
   foreach(var t in FindObjectsByType<TrafficAI>(FindObjectsSortMode.None))
    if(t.kind==VehicleKind.Police){ cops.Add(t);
     foreach(var c in t.GetComponentsInChildren<Transform>(true)){
      if(c.name=="SirenR") sirensR.Add(c.gameObject);
      if(c.name=="SirenB") sirensB.Add(c.gameObject); } }
   BuildWantedPill();
  }
  public static bool LightIsRed(Vector3 p,bool northSouth=true)=>
   TrafficLights.StateAt(p,northSouth)==TrafficLights.State.Red;
  // ---- pure geometry (testable): offsets from the nearest road centres
  public static void RoadOffsets(Vector3 p,out float dx,out float dz){
   dx=p.x-Mathf.Round(p.x/Pitch)*Pitch;
   dz=p.z-Mathf.Round(p.z/Pitch)*Pitch; }
  // Wrong way = deep in the oncoming lane, moving along the road axis.
  // Right-hand traffic: heading +Z rides at dx>0, +X rides at dz<0.
  public static bool IsWrongWay(Vector3 p,Vector3 vel){
   RoadOffsets(p,out float dx,out float dz);
   float kmh=new Vector2(vel.x,vel.z).magnitude*3.6f; if(kmh<18f) return false;
   if(Mathf.Abs(dx)<=RoadHalf&&Mathf.Abs(dz)>RoadHalf&&Mathf.Abs(vel.z)>Mathf.Abs(vel.x)*1.6f)
    return Mathf.Abs(dx)>2.0f&&Mathf.Sign(vel.z)!=Mathf.Sign(dx);
   if(Mathf.Abs(dz)<=RoadHalf&&Mathf.Abs(dx)>RoadHalf&&Mathf.Abs(vel.x)>Mathf.Abs(vel.z)*1.6f)
    return Mathf.Abs(dz)>2.0f&&Mathf.Sign(vel.x)==Mathf.Sign(dz);
   return false; }
  // Pavement = the sidewalk strip just outside the asphalt (7.4..10.4m
  // from a road centre) away from corners; alleys/market/corniche sit
  // far from any road centreline and never count.
  public static bool IsOnPavement(Vector3 p,Vector3 vel){
   float kmh=new Vector2(vel.x,vel.z).magnitude*3.6f; if(kmh<15f) return false;
   RoadOffsets(p,out float dx,out float dz);
   float ax=Mathf.Abs(dx), az=Mathf.Abs(dz);
   bool stripX=ax>7.4f&&ax<10.4f&&az>11f;
   bool stripZ=az>7.4f&&az<10.4f&&ax>11f;
   return stripX||stripZ; }
  static int FineFor(string offence)=>offence switch{
   "عدّيت إشارة حمرا"=>60, "ماشي عكس الاتجاه"=>50,
   "راكب على الرصيف"=>35, _=>40};
  void Update(){
   float dt=Time.deltaTime;
   bool alert=Chasing||cooldown>8f;
   bool phase=((int)(Time.time/(alert?0.2f:0.6f))%2)==0;
   foreach(var s in sirensR) if(s) s.SetActive(phase);
   foreach(var s in sirensB) if(s) s.SetActive(!phase);
   cooldown-=dt; grace-=dt; pillTimer-=dt;
   if(pillTimer<=0f){ pillTimer=0.25f; RefreshPill(); }
   if(!bike||!player) return;
   if(Chasing) TickChase(dt);
   else if(stars>0){ // clean riding cools the stars down
    starDecay-=dt;
    if(starDecay<=0f){ stars--; starDecay=40f;
     if(stars==0){ warnings=0;
      if(UI.Toast.I) UI.Toast.I.Show("🚓 الشرطة نسيتك، سوق على مهلك"); }
     RefreshPill(); } }
   cleanTimer-=dt;
   if(cleanTimer<=0f&&warnings>0&&stars==0) warnings=0;
   scanTimer-=dt; if(scanTimer>0f||!player.Riding) return;
   scanTimer=0.2f;
   float kmh=bike.SpeedKmh; Vector3 p=bike.transform.position;
   var vel=bike.GetComponent<Rigidbody>().linearVelocity;
   string offence=null;
   if(kmh>offenceKmh){ speedingFor+=0.2f;
    if(speedingFor>(kmh>85f?0.6f:1.4f)) offence="سرعة زيادة"; } else speedingFor=0f;
   float gx=p.x/Pitch, gz=p.z/Pitch;
   bool northSouth=Mathf.Abs(vel.z)>=Mathf.Abs(vel.x);
   if(offence==null&&Mathf.Abs(gx-Mathf.Round(gx))<0.07f&&Mathf.Abs(gz-Mathf.Round(gz))<0.07f
      &&kmh>32f&&LightIsRed(p,northSouth)){
    string cell=Mathf.Round(gx)+","+Mathf.Round(gz);
    if(cell!=lastCell){ offence="عدّيت إشارة حمرا"; lastCell=cell; } }
   if(offence==null&&IsWrongWay(p,vel)){ wrongFor+=0.2f;
    if(wrongFor>1.2f) offence="ماشي عكس الاتجاه"; } else wrongFor=0f;
   if(offence==null&&IsOnPavement(p,vel)){ paveFor+=0.2f;
    if(paveFor>1.5f) offence="راكب على الرصيف"; } else paveFor=0f;
   if(offence==null||cooldown>0f||grace>0f) return;
   if(!CopCanSee(p,out var witness)) return; // nobody saw it
   ReportOffence(offence,witness);
  }
  // One witnessed offence: warning -> ticket+stars+chase. Public so the
  // phase test (and future story beats) can drive it deterministically.
  public string ReportOffence(string offence,TrafficAI witness=null){
   lastOffence=offence; cooldown=12f; cleanTimer=120f;
   speedingFor=wrongFor=paveFor=0f;
   if(AudioManager.I&&bike) AudioManager.I.TrafficHorn(bike.transform.position,VehicleKind.Police);
   if(warnings==0&&stars==0){ warnings=1; RefreshPill();
    if(UI.Toast.I) UI.Toast.I.Show($"🚓 الظابط شافك: {offence}! دي تحذير بس، خلي بالك");
    return "warning"; }
   warnings++;
   stars=Mathf.Clamp(stars+1,1,3); starDecay=40f; tickets++;
   int fine=FineFor(offence)*stars;
   var d=SaveSystem.Data;
   d.unpaidFines=Mathf.Clamp(d.unpaidFines+fine,0,600);
   d.fines++; SaveSystem.Save();
   if(UI.Toast.I) UI.Toast.I.Show(
    $"🚓 مخالفة {offence}: {fine} ج.م (عليك {d.unpaidFines}) — اهرب أو ادفع في القسم");
   StartChase(witness);
   RefreshPill();
   return "ticket";
  }
  TrafficAI NearestCop(Vector3 p,float maxDist,TrafficAI exclude=null){
   TrafficAI best=null; float bd=maxDist;
   foreach(var c in cops){ if(!c||c==exclude||!c.gameObject.activeInHierarchy) continue;
    float dist=Vector3.Distance(c.transform.position,p);
    if(dist<bd){ bd=dist; best=c; } }
   return best; }
  void StartChase(TrafficAI witness){
   if(!bike) return;
   if(!pursuer){
    pursuer=witness&&witness.gameObject.activeInHierarchy?witness
      :NearestCop(bike.transform.position,110f);
    if(pursuer){ pursuer.enabled=false; copSpeed=6f; escapeFor=bustFor=0f; } }
   if(stars>=3&&!pursuer2){
    pursuer2=NearestCop(bike.transform.position,110f,pursuer);
    if(pursuer2){ pursuer2.enabled=false; copSpeed2=6f; } }
  }
  void EndChase(bool escaped){
   foreach(var c in new[]{pursuer,pursuer2}) if(c){
    // hand the car back to traffic AI on its current heading
    int dx=Mathf.Abs(c.transform.forward.x)>Mathf.Abs(c.transform.forward.z)
      ?(c.transform.forward.x>0?1:-1):0;
    int dz=dx==0?(c.transform.forward.z>0?1:-1):0;
    c.SeedHeading(dx,dz); c.enabled=true; }
   pursuer=pursuer2=null; escapeFor=bustFor=0f;
   if(escaped){ escapes++; starDecay=18f; // escaped: stars cool faster
    if(UI.Toast.I) UI.Toast.I.Show("🚓 هربت منهم يا كابتن! بس المخالفات لسه عليك");
    if(AudioManager.I) AudioManager.I.Click(); }
   RefreshPill();
  }
  void DriveCop(TrafficAI cop,ref float speed,float dt){
   if(!cop||!bike) return;
   Vector3 p=cop.transform.position, target=bike.transform.position;
   var rb=bike.GetComponent<Rigidbody>();
   if(rb) target+=new Vector3(rb.linearVelocity.x,0f,rb.linearVelocity.z)*0.35f;
   Vector3 to=target-p; to.y=0f; float dist=to.magnitude;
   // fair cap: below a well-ridden bike, slower as it closes in
   float cap=(16.5f+stars*1.3f)*Mathf.Clamp01((dist-5f)/22f+0.25f);
   speed=Mathf.MoveTowards(speed,cap,(cap>speed?5.5f:9f)*dt);
   if(dist>0.5f){
    Quaternion want=Quaternion.LookRotation(to.normalized);
    cop.transform.rotation=Quaternion.RotateTowards(
      cop.transform.rotation,want,52f*dt); // wide, readable turns
    // building ahead? veer toward the nearest road centreline
    Vector3 ahead=p+cop.transform.forward*6f;
    if(Physics.Raycast(p+Vector3.up,ahead-p,out var hit,6f)
       &&hit.transform!=bike.transform&&!hit.transform.IsChildOf(cop.transform)){
     RoadOffsets(p,out float dx,out float dz);
     Vector3 road=Mathf.Abs(dx)<Mathf.Abs(dz)
       ?new Vector3(p.x-dx,p.y,p.z):new Vector3(p.x,p.y,p.z-dz);
     Vector3 side=(road-p); side.y=0f;
     if(side.sqrMagnitude>0.1f)
      cop.transform.rotation=Quaternion.RotateTowards(cop.transform.rotation,
        Quaternion.LookRotation(side.normalized),70f*dt);
     speed=Mathf.Min(speed,7f); }
    Vector3 np=p+cop.transform.forward*speed*dt; np.y=p.y;
    cop.transform.position=np; }
  }
  void TickChase(float dt){
   DriveCop(pursuer,ref copSpeed,dt);
   if(pursuer2) DriveCop(pursuer2,ref copSpeed2,dt);
   hornTimer-=dt;
   if(hornTimer<=0f){ hornTimer=3.5f;
    if(AudioManager.I&&pursuer)
     AudioManager.I.TrafficHorn(pursuer.transform.position,VehicleKind.Police); }
   float dist=PursuerDistance, kmh=bike.SpeedKmh;
   bool seen=CopCanSee(bike.transform.position,out _);
   // bust: boxed in / stopped next to the cop for a couple of seconds
   if((dist<6.5f&&kmh<10f)||(dist<4.5f&&kmh<25f)){ bustFor+=dt;
    if(bustFor>2.2f){ Bust(); return; } }
   else bustFor=Mathf.Max(0f,bustFor-dt*1.5f);
   // escape: far away or out of sight, sustained -- alleys work
   bool hidden=!seen||dist>75f;
   if(hidden){ escapeFor+=dt;
    if(escapeFor>(kmh<25f?3.5f:5f)){ EndChase(true); return; } }
   else escapeFor=Mathf.Max(0f,escapeFor-dt*2f);
   if(dist>150f) EndChase(true); // hopeless pursuit, they give up
  }
  void Bust(){
   busts++;
   var d=SaveSystem.Data;
   int paid=Mathf.Min(d.money,d.unpaidFines);
   if(paid>0) EconomySystem.Spend(paid);
   d.unpaidFines-=paid; SaveSystem.Save();
   stars=0; warnings=0;
   EndChase(false);
   if(UI.Toast.I) UI.Toast.I.Show(paid>0
    ?$"🚓 وقّفوك! دفعت {paid} ج.م مخالفات"+(d.unpaidFines>0?$" ولسه عليك {d.unpaidFines}":"، وكده نضيف")
    :"🚓 وقّفوك! جيبك فاضي فسامحوك المرة دي");
   RefreshPill();
  }
  // Pay (part of) the ticket stack at the station kiosk. Returns paid.
  public int PayFinesAtStation(){
   var d=SaveSystem.Data;
   if(d.unpaidFines<=0){
    if(UI.Toast.I) UI.Toast.I.Show("🚓 مفيش مخالفات عليك، نضيف يا كابتن ✓");
    return 0; }
   int paid=Mathf.Min(d.money,d.unpaidFines);
   if(paid<=0){
    if(UI.Toast.I) UI.Toast.I.Show($"🚓 عليك {d.unpaidFines} ج.م ومعكش فلوس… اشتغل وتعالى");
    return 0; }
   EconomySystem.Spend(paid); d.unpaidFines-=paid;
   if(d.unpaidFines==0){ stars=0; warnings=0; if(Chasing) EndChase(false); }
   SaveSystem.Save(); RefreshPill();
   if(UI.Toast.I) UI.Toast.I.Show(d.unpaidFines>0
    ?$"🚓 دفعت {paid} ج.م ولسه عليك {d.unpaidFines}"
    :$"🚓 دفعت {paid} ج.م وبقيت نضيف ✓");
   if(AudioManager.I) AudioManager.I.Cash();
   return paid;
  }
  bool CopCanSee(Vector3 p,out TrafficAI witness){
   witness=null;
   foreach(var cop in cops){
    if(!cop||!cop.gameObject.activeInHierarchy) continue;
    float d=Vector3.Distance(cop.transform.position,p);
    if(d>sightRange&&(cop!=pursuer&&cop!=pursuer2||d>90f)) continue;
    Vector3 from=cop.transform.position+Vector3.up*1.4f, to=p+Vector3.up*1f;
    if(Physics.Raycast(from,(to-from).normalized,out var hit,d)
       &&hit.transform!=bike.transform&&!hit.transform.IsChildOf(cop.transform)
       &&!hit.transform.IsChildOf(bike.transform)) continue;
    witness=cop; return true; }
   return false; }
  // ---- wanted-stars HUD pill (built here so HUD layout stays untouched)
  void BuildWantedPill(){
   var canvas=FindFirstObjectByType<Canvas>(); if(!canvas) return;
   wantedPill=new GameObject("WantedPill");
   wantedPill.transform.SetParent(canvas.transform,false);
   var img=wantedPill.AddComponent<Image>();
   img.color=new Color(0.45f,0.06f,0.10f,0.92f);
   var rt=wantedPill.GetComponent<RectTransform>();
   rt.anchorMin=rt.anchorMax=new Vector2(0f,1f); rt.pivot=new Vector2(.5f,.5f);
   bool portrait=UI.HUD.CanvasSize(canvas.transform).x<920f;
   rt.anchoredPosition=new Vector2(104f,portrait?-428f:-252f);
   rt.sizeDelta=new Vector2(184f,38f);
   var go=new GameObject("WantedText"); go.transform.SetParent(wantedPill.transform,false);
   wantedText=go.AddComponent<Text>();
   var any=canvas.GetComponentInChildren<Text>(true);
   if(any) wantedText.font=any.font;
   wantedText.fontSize=17; wantedText.alignment=TextAnchor.MiddleCenter;
   wantedText.color=Color.white; wantedText.resizeTextForBestFit=true;
   wantedText.resizeTextMinSize=11; wantedText.resizeTextMaxSize=17;
   var trt=wantedText.rectTransform;
   trt.anchorMin=Vector2.zero; trt.anchorMax=Vector2.one;
   trt.offsetMin=new Vector2(6f,2f); trt.offsetMax=new Vector2(-6f,-2f);
   wantedPill.SetActive(false);
   RefreshPill();
  }
  void RefreshPill(){
   if(!wantedPill||!wantedText) return;
   int unpaid=UnpaidFines;
   bool show=(stars>0||unpaid>0||warnings>0)&&!TouchControls.ModalSuppressed240; // p240 fines pill yields to panels
   wantedPill.SetActive(show);
   if(!show) return;
   string starStr=stars>0?new string('★',stars)+new string('☆',3-stars):"⚠";
   string msg=unpaid>0?$"🚓 {starStr} مخالفات {unpaid} ج.م"
     :$"🚓 {starStr} خلي بالك";
   wantedText.text=UI.ArabicShaper.Shape(msg);
  }
 }
}
