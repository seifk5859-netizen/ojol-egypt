using System; using System.Collections.Generic; using UnityEngine;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Vehicle; using OjolEgypt.World; using OjolEgypt.Systems;
namespace OjolEgypt.Jobs {
 // Original 8 types keep their order (UI switches / saves); 6B appends 5 more:
 // gas cylinders + water jars (heavy, slow, well paid), wedding catering
 // (long, multi-stop), VIP passenger (level/rating gated), errands (buy-and-
 // return, often two stops). On top of types, a job can carry modifiers:
 // rush/night pay (EconomySystem), rain bonus, regular customer, fragile /
 // passenger-comfort care score, a mid-job event (address change / promised
 // tip), a pickup wait, and an extra stop. All of it is encoded in `note`
 // too, so the existing phone UI shows it without changes.
 public enum JobType { Food, Passenger, Parcel, Grocery, Pharmacy, Document, Flower, FurnitureHelp,
                       GasCylinder, Water, Catering, VipPassenger, Errand, Iftar, SchoolRun, PetVet, JumpStart, PortCargo, Tourist, Museum, Airport, Resort, Seafood, Luxor, Aswan, Siwa, Dahab, SaintCatherine, Fayoum, WhiteDesert } // p257/p259/p260/p261/p271/p272/p273/p274/p275/p276/p278/p279/p280 appended, order kept for old saves
 public enum JobStage { Offered, ToPickup, WaitingPickup, ToDropoff, Done, Failed }
 public enum JobEventKind { None, AddressChange, PromisedTip, RegularCustomer, WeatherBonus, GateMeet } // GateMeet appended: old saves keep their values
 [Serializable] public class Job {
  public int id; public JobType type; public JobStage stage=JobStage.Offered;
  public Vector3 pickup, dropoff; public string pickupName, dropoffName, customerName, note;
  public int pay; public float timeLimit, timeLeft; public float distanceKm;
  // phase 6B (additive; defaults keep old saves/serialization valid)
  public float pickupKm;          // player->pickup leg at generation (unpaid ride)
  public float waitSeconds;       // pickup preparation wait (timer paused)
  public bool rush, night, fragile, heavy, vip, late;
  public float careScore=1f;      // fragile goods / passenger comfort, 0..1
  public int stopsLeft; public Vector3 secondDropoff; public string secondName;
  public int promisedTip; public JobEventKind eventKind; public float offerAge;
  // phase 11: generalised multi-stop route, fragile integrity timer,
  // surge pricing baked at offer time, customer review after delivery.
  public List<Vector3> stops=new List<Vector3>();   // dropoff route, in order
  public List<string> stopNames=new List<string>();
  public int stopIndex;                             // current stop (0-based)
  public float fragileTimeLeft, fragileTimeLimit;  // integrity window
  public bool fragileDamaged;
  public float surgeMul=1f;
  public int reviewStars; public string reviewText;
  // phase 12: chain orders, explicit timed (early) bonus, review dialogue
  public bool isChain; public int chainIndex;      // 1 = first chained job
  public int earlyBonus, tipPaid, chainBonusPaid, dailyBonusPaid; // pay breakdown for review
  public bool reviewReplied;
  public int StopsTotal=>stops!=null&&stops.Count>0?stops.Count:1;
 }
 public class JobSystem : MonoBehaviour {
  public static JobSystem I; public List<Job> Offers=new List<Job>(); public Job Active;
  public Transform player; public float arriveRadius=4f;
  public int Streak { get; private set; }
  public int ChainCount { get; private set; } // chained jobs done back-to-back
  public Job PendingChain { get; private set; } // chain offer awaiting accept // on-time completions in a row; every 3rd pays +30
  public event Action<Job> OnOffer, OnStageChanged, OnCompleted;
  public event Action<string> OnEvent;    // mid-job events (also toasted directly)
  public event Action<Job,int,string> OnCustomerReview; // stars + their words
  public event Action OnSurgeChanged;
  // phase 11 surge: a district with demand pricing for a few minutes.
  public bool SurgeActive{get;private set;}
  public float SurgeMul{get;private set;}=1f;
  public string SurgeName{get;private set;}="";
  public Vector3 SurgeCenter{get;private set;}
  public float SurgeRadius{get;private set;}=210f;
  public float SurgeTimeLeft{get;private set;}
  float surgeCooldown=45f; bool halfwaySaid;
  static readonly string[] People={"أستاذ محمود","الحاجة فاطمة","كريم","نورهان","عم سيد","أم أحمد","يوسف","مريم","الحاج حسن","سارة","أستاذة هبة","عم رمضان","الحاجة زينب","أستاذ طارق","دنيا","عم جمال","أم يوسف","كابتن حسام"};
  static readonly string[] Areas={"شارع السوق","عند الجامع الكبير","جنب المدرسة","ميدان المحطة","حارة النجارين","عند الكوبري","السوق القديم","شارع البحر","جنب القهوة","موقف الميكروباص","حارة الفرن","عند البنزينة","شارع الورش","جنب الحلاق","ميدان الساعة"};
  readonly List<string> regulars=new List<string>(); // recent customers who may re-order
  int nextId=1; float offerTimer, waitTimer, prevSpeed, bumpCooldown, hintCooldown, waitAway;
  int emergencyFuelDay=-1, dailyBonusDay=-1, declinesSinceAccept;
  Rigidbody playerRb; bool suppressOfferEvent;
  static readonly JobType[] AllTypes=(JobType[])Enum.GetValues(typeof(JobType)); // cached: GetValues allocates
  // Markers sit at y=0 while the bike/player ride above it (and bridges
  // pass over streets): arrival checks must be horizontal, not 3D.
  static float FlatDist(Vector3 a,Vector3 b){ float dx=a.x-b.x,dz=a.z-b.z;
    return Mathf.Sqrt(dx*dx+dz*dz); }
  void Awake(){ I=this; }
  void Say(string msg){ OnEvent?.Invoke(msg); if(UI.Toast.I) UI.Toast.I.Show(msg); }
  // Speed of the bike the player is riding. The player object itself has no
  // Rigidbody (the bike does) -- reading it off `player` always gave 0, which
  // silently disabled the slow-arrival gate and care-score tracking.
  float SpeedMs{ get{
    if(!playerRb){ var bike=FindFirstObjectByType<MotorbikeController>();
      if(bike) playerRb=bike.GetComponent<Rigidbody>(); }
    if(!playerRb||!player) return 0f;
    if(FlatDist(player.position,playerRb.transform.position)>3f) return 0f; // on foot
    return new Vector3(playerRb.linearVelocity.x,0f,playerRb.linearVelocity.z).magnitude; } }

  void Update(){
    float dt=Time.deltaTime, hour=SaveSystem.Data.dayTime;
    UpdateSurge(dt,hour);
    // offers rotate: stale ones expire so the board never dead-ends
    for(int i=Offers.Count-1;i>=0;i--){ Offers[i].offerAge+=dt;
      if(Offers[i].offerAge>(Offers[i].isChain?110f:80f)){ if(PendingChain==Offers[i]) PendingChain=null;
        Offers.RemoveAt(i); } }
    offerTimer-=dt;
    int target=Active!=null?2:(EconomySystem.IsRushHour(hour)?5:4); // next job ready while busy
    if(Offers.Count<target&&offerTimer<=0f){ GenerateOffer();
      offerTimer=EconomySystem.IsRushHour(hour)?UnityEngine.Random.Range(2.5f,5f)
               : EconomySystem.IsNightShift(hour)?UnityEngine.Random.Range(6f,11f)
               : UnityEngine.Random.Range(4f,8f); }
    EmergencyFuel(); // p222: was Active-only; dry tank + no job = stranded
    if(Active==null) return;
    bumpCooldown-=dt; hintCooldown-=dt;
    if(Active.stage==JobStage.WaitingPickup){ // shop is preparing; timer paused (fair)
      prevSpeed=SpeedMs;
      if(player&&FlatDist(player.position,Active.pickup)>14f){
        waitAway+=dt; // grace period, then the clock runs again so leaving
        if(waitAway>12f){ Active.timeLeft-=dt; // can't pause a job forever
          if(Active.timeLeft<=0f&&!Active.late){ Active.late=true;
            Active.pay=Mathf.Max(25,EconomySystem.RoundCash(Active.pay*0.55f));
            Say("⏰ اتأخرت شوية… الأجر قل بس كمّل، الزبون مستنيك"); } }
        if(hintCooldown<=0f){ hintCooldown=5f;
          Say("ارجع عند الاستلام عشان تستلم الطلب 📍"); } }
      else { waitAway=0f; waitTimer-=dt; if(waitTimer<=0f) FinishPickup(); }
      return; }
    Active.timeLeft-=dt;
    if(Active.timeLeft<=0f&&!Active.late){ // soft fail: pay cut once, never cancel at the door
      Active.late=true; Active.pay=Mathf.Max(25,EconomySystem.RoundCash(Active.pay*0.55f));
      Say("⏰ اتأخرت شوية… الأجر قل بس كمّل، الزبون مستنيك"); }
    TrackCare(dt);
    TrackFragile(dt);
    if(Active.stage==JobStage.ToDropoff&&!halfwaySaid&&player
       &&Active.timeLeft<Active.timeLimit*0.8f
       &&FlatDist(player.position,Active.dropoff)<130f){
      halfwaySaid=true;
      string[] nearLines={"أنا مستنيك عند الباب يا كابتن، قرّبت توصل؟",
        "أنا نازل أستناك تحت، خلي بالك من الشارع","قرّبت؟ أنا شايفك على الخريطة يا كابتن"};
      Say($"💬 {Active.customerName}: {nearLines[UnityEngine.Random.Range(0,nearLines.Length)]}"); }
    Vector3 targetPos=Active.stage==JobStage.ToPickup?Active.pickup:Active.dropoff;
    if(player&&FlatDist(player.position,targetPos)<arriveRadius){
      bool mustSlow=Active.stage==JobStage.ToPickup
        ||Active.type==JobType.Passenger||Active.type==JobType.VipPassenger;
      if(mustSlow&&SpeedMs>6f){ if(hintCooldown<=0f){ hintCooldown=4f;
          Say("هدّي السرعة عشان تستلم/تنزّل بأمان 🛑"); } }
      else Advance();
    }
    prevSpeed=SpeedMs;
  }

  // Running dry mid-job used to strand the player (bike gates on fuel>0).
  // Once per in-game day a fellow rider passes you a jerrycan instead.
  void EmergencyFuel(){
    var d=SaveSystem.Data;
    if(d.fuel>0.5f) return;
    // p222: once a day free; after that only if the player truly
    // cannot afford a refill (soft-lock), never as a free-fuel farm.
    bool broke=d.money<EconomySystem.FuelRefillCost(d.fuel);
    if(emergencyFuelDay==d.day&&!broke) return;
    if(Core.GameManager.I&&Core.GameManager.I.State!=Core.GameState.Playing) return;
    emergencyFuelDay=d.day; d.fuel=18f; SaveSystem.Save();
    Say("⛽ البنزين خلص! عدّى عليك زميلك وادّاك جركن صغير، كمّل يا كابتن");
  }
  // p222: slot switch / import replaces PlayerData; a live job from the
  // old slot must not complete into (and pay) the new slot.
  public void ClearForSlotSwitch(){
    if(Active!=null) Active.stage=JobStage.Failed;
    Active=null; Offers.Clear(); PendingChain=null;
    Streak=0; ChainCount=0; offerTimer=1f; }

  // Surge zones: demand pricing rotates around districts near the player
  // so it's always reachable; rush hour makes surges stronger/more often.
  // Offers whose pickup sits inside the zone bake the multiplier in.
  void UpdateSurge(float dt,float hour){
    if(SurgeActive){
      SurgeTimeLeft-=dt;
      if(SurgeTimeLeft<=0f){ SurgeActive=false; SurgeMul=1f;
        surgeCooldown=EconomySystem.IsRushHour(hour)
          ?UnityEngine.Random.Range(35f,70f)
          :UnityEngine.Random.Range(70f,130f);
        OnSurgeChanged?.Invoke();
        Say($"⚡ الطلب العالي في {SurgeName} خلص، الأسعار رجعت طبيعية"); }
      return;
    }
    surgeCooldown-=dt;
    if(surgeCooldown<=0f) TriggerSurge();
  }
  public void TriggerSurge(){
    Vector3 centre=player?player.position:Vector3.zero;
    float a=UnityEngine.Random.Range(0f,Mathf.PI*2f);
    float r=UnityEngine.Random.Range(60f,240f);
    StartSurgeAt(ClampWorld(centre+new Vector3(Mathf.Cos(a)*r,0f,
                                               Mathf.Sin(a)*r)));
  }
  public void StartSurgeAt(Vector3 centre){
    float hour=SaveSystem.Data.dayTime;
    SurgeCenter=centre; SurgeActive=true;
    SurgeName=Areas[UnityEngine.Random.Range(0,Areas.Length)];
    SurgeMul=UnityEngine.Random.Range(1.25f,1.55f)
             +(EconomySystem.IsRushHour(hour)?0.1f:0f);
    SurgeTimeLeft=UnityEngine.Random.Range(180f,300f);
    OnSurgeChanged?.Invoke();
    Say($"⚡ طلب عالي في {SurgeName} (على بعد {(int)FlatDist(centre,player?player.position:centre)}م)! الأجرة ×{SurgeMul:0.0} لفترة قصيرة، الحق!");
  }
  // Fragile integrity: after pickup the goods have a freshness/safety
  // window. It drains in real time, faster when speeding or after bumps
  // (careScore already hurt); expiring caps care and cuts the payout.
  void TrackFragile(float dt){
    if(!Active.fragile||Active.fragileDamaged
       ||Active.stage!=JobStage.ToDropoff) return;
    float drain=dt;
    if(SpeedMs*3.6f>60f) drain*=2.2f;
    else if(SpeedMs*3.6f>45f) drain*=1.4f;
    else if(SpeedMs*3.6f<15f) drain*=0.55f; // crawling carefully keeps it safe
    if(Active.careScore<0.7f) drain*=1.5f;
    Active.fragileTimeLeft-=drain;
    if(Active.fragileTimeLeft<=0f){
      Active.fragileDamaged=true;
      Active.careScore=Mathf.Min(Active.careScore,0.45f);
      Say("📦 الحاجة اتبهدلت من الطريق! الزبون هيزعل والأجر هيقل"); }
  }

  // Fragile goods / passenger comfort: hard impacts and sustained speeding
  // lower careScore, which scales final pay (0.75x..1x) and the rating.
  void TrackCare(float dt){
    if(Active.stage!=JobStage.ToDropoff) return;
    bool passenger=Active.type==JobType.Passenger||Active.type==JobType.VipPassenger||Active.type==JobType.SchoolRun;
    if(!Active.fragile&&!passenger&&!Active.heavy) return; // heavy loads shift too
    float speed=SpeedMs;
    if(dt>0f&&(prevSpeed-speed)/dt>16f&&prevSpeed-speed>1.2f&&prevSpeed>5f&&bumpCooldown<=0f){ // crash (braking tops out ~12 m/s^2)
      bumpCooldown=2f; Active.careScore=Mathf.Max(0f,Active.careScore-0.25f);
      Say(passenger?"😬 الراكب اتخض من الخبطة! سوّق بهدوء":"📦 خبطة جامدة! الحاجة ممكن تتكسر، خلي بالك"); }
    float limitKmh=passenger?65f:Active.heavy&&!Active.fragile?55f:60f;
    if(speed*3.6f<42f&&!Active.fragileDamaged&&Active.careScore<0.92f)
      Active.careScore=Mathf.Min(0.92f,Active.careScore+dt*0.008f); // calm settles them
    if(speed*3.6f>limitKmh){ Active.careScore=Mathf.Max(0f,Active.careScore-dt*0.008f);
      if(hintCooldown<=0f){ hintCooldown=6f;
        Say(passenger?"الراكب قالك: على مهلك يا كابتن 🙏":"السرعة دي خطر على الحاجة اللي معاك ⚠️"); } }
  }

  // ---- offer generation ---------------------------------------------------
  public Job GenerateOffer(){
    var d=SaveSystem.Data; float hour=d.dayTime;
    var type=PickType(hour,d);
    for(int t=0;t<3;t++){ int same=0; // board shouldn't be 4x the same job
      foreach(var o in Offers) if(o.type==type) same++;
      if(same<2) break; type=PickType(hour,d); }
    Vector3 centre=player?player.position:Vector3.zero;
    Vector3 pickup=centre;
    // if every offer on the board is a far pickup, bias this one near so
    // there's always a quick start available
    bool boardAllFar=Offers.Count>=2;
    foreach(var o in Offers) if(o.pickupKm<0.25f) boardAllFar=false;
    for(int t=0;t<4;t++){
      float pa=UnityEngine.Random.Range(0f,Mathf.PI*2f);
      float pr=(50f+230f*Mathf.Pow(UnityEngine.Random.value,1.35f))
               *(boardAllFar?0.55f:1f); // biased near: less unpaid riding
      pickup=SnapToStreet(centre+new Vector3(Mathf.Cos(pa)*pr,0f,Mathf.Sin(pa)*pr));
      bool crowded=false; // don't stack pickups on each other / the active target
      foreach(var o in Offers) if(FlatDist(pickup,o.pickup)<60f) crowded=true;
      if(Active!=null&&FlatDist(pickup,Active.stage==JobStage.ToPickup
          ?Active.pickup:Active.dropoff)<60f) crowded=true;
      if(!crowded) break; }
    DistRange(type,out float dMin,out float dMax);
    // long-haul offers for experienced riders: ~1.8x leg, better per-km pay
    bool longHaul=d.level>=3&&UnityEngine.Random.value<0.08f;
    // phase 15C variety: if every offer on the board is a long total
    // ride, make this one a quick hop so there's always a fast option
    bool boardNoQuick=Offers.Count>=2&&!longHaul;
    foreach(var o in Offers) if(o.pickupKm+o.distanceKm<0.5f) boardNoQuick=false;
    float dist=UnityEngine.Random.Range(dMin,dMax)*(longHaul?1.8f:boardNoQuick?0.55f:1f);
    float da=UnityEngine.Random.Range(0f,Mathf.PI*2f);
    Vector3 dropoff=SnapToStreet(pickup+new Vector3(Mathf.Cos(da)*dist,0f,Mathf.Sin(da)*dist));
    if(Vector3.Distance(pickup,dropoff)<70f) // clamped into a corner: push back out
      dropoff=SnapToStreet(pickup+(dropoff-pickup).normalized*140f);
    string customer=People[UnityEngine.Random.Range(0,People.Length)];
    for(int t=0;t<3;t++){ bool dup=false; // same customer twice on the board reads as a bug
      foreach(var o in Offers) if(o.customerName==customer) dup=true;
      if(!dup) break; customer=People[UnityEngine.Random.Range(0,People.Length)]; }
    var j=new Job{ id=nextId++, type=type, pickup=pickup, dropoff=dropoff,
      pickupName=PickupName(type), dropoffName=DropoffName(),
      customerName=customer,
      rush=EconomySystem.IsRushHour(hour), night=EconomySystem.IsNightShift(hour),
      vip=type==JobType.VipPassenger,
      fragile=type==JobType.Parcel||type==JobType.Flower||type==JobType.Pharmacy||type==JobType.PetVet||type==JobType.Tourist||type==JobType.Museum||type==JobType.Airport||type==JobType.Resort||type==JobType.Seafood||type==JobType.Luxor||type==JobType.Aswan||type==JobType.Siwa||type==JobType.Dahab||type==JobType.SaintCatherine||type==JobType.Fayoum||type==JobType.WhiteDesert, // p272-280 fragile tourist goods
      heavy=type==JobType.GasCylinder||type==JobType.Water||type==JobType.FurnitureHelp||type==JobType.PortCargo };
    for(int t=0;t<3;t++){ bool dup=false; // same shop twice reads as a bug
      foreach(var o in Offers) if(o.pickupName==j.pickupName) dup=true;
      if(!dup) break; j.pickupName=PickupName(type); }
    // p250: ~1 in 4 offers touches the metro station (pickup or
    // dropoff at a real named point), so the new area is in the loop
    float metroRoll=UnityEngine.Random.value;
    if(metroRoll<0.13f){ var mp=MetroPoints[UnityEngine.Random.Range(0,MetroPoints.Length)];
      pickup=mp.pos; j.pickup=mp.pos; j.pickupName=mp.name; MetroOffers++; }
    else if(metroRoll<0.26f){ var mp=MetroPoints[UnityEngine.Random.Range(0,MetroPoints.Length)];
      dropoff=mp.pos; j.dropoff=mp.pos; j.dropoffName=mp.name; MetroOffers++; }
    // p252: felucca loop — island cafe pickup / dock+island dropoff,
    // so the boat ride is part of the delivery day, not a side toy
    float feluccaRoll=UnityEngine.Random.value;
    if(feluccaRoll<0.10f){ var fp=FeluccaPoints[1];
      pickup=fp.pos; j.pickup=fp.pos; j.pickupName=fp.name; FeluccaOffers++; }
    else if(feluccaRoll<0.20f){ var fp=FeluccaPoints[UnityEngine.Random.Range(0,FeluccaPoints.Length)];
      dropoff=fp.pos; j.dropoff=fp.pos; j.dropoffName=fp.name; FeluccaOffers++; }
    // p257: port cargo always picks up at a real port point (warehouse/
    // yard/quay/depot) and delivers into the city; ~1 in 8 other offers
    // also drops at the port so the district is in the daily loop
    if(type==JobType.PortCargo){ var pp=PortPoints[UnityEngine.Random.Range(0,PortPoints.Length)];
      pickup=pp.pos; j.pickup=pp.pos; j.pickupName=pp.name; PortOffers++; }
    else if(UnityEngine.Random.value<0.12f){ var pp=PortPoints[UnityEngine.Random.Range(0,PortPoints.Length)];
      dropoff=pp.pos; j.dropoff=pp.pos; j.dropoffName=pp.name; PortOffers++; }
    // p259: tourist jobs pick up at a real plateau point (visitor centre /
    // photo point / camel station / souvenir row) and deliver into the city;
    // ~1 in 10 other offers drops at the plateau so the excursion is in the loop
    if(type==JobType.Tourist){ var tp=PyramidPoints[UnityEngine.Random.Range(0,PyramidPoints.Length)];
      pickup=tp.pos; j.pickup=tp.pos; j.pickupName=tp.name; PyramidOffers++; }
    else if(UnityEngine.Random.value<0.10f){ var tp=PyramidPoints[UnityEngine.Random.Range(0,PyramidPoints.Length)];
      dropoff=tp.pos; j.dropoff=tp.pos; j.dropoffName=tp.name; PyramidOffers++; }
    // p260: museum artifact jobs pick up at a real museum point
    if(type==JobType.Museum){ var mp260=MuseumPoints[UnityEngine.Random.Range(0,MuseumPoints.Length)];
      pickup=mp260.pos; j.pickup=mp260.pos; j.pickupName=mp260.name; MuseumOffers++; }
    else if(UnityEngine.Random.value<0.10f){ var mp260=MuseumPoints[UnityEngine.Random.Range(0,MuseumPoints.Length)];
      dropoff=mp260.pos; j.dropoff=mp260.pos; j.dropoffName=mp260.name; MuseumOffers++; }
    // p261: airport luggage/passenger jobs pick up at a real airport point
    if(type==JobType.Airport){ var ap261=AirportPoints[UnityEngine.Random.Range(0,AirportPoints.Length)];
      pickup=ap261.pos; j.pickup=ap261.pos; j.pickupName=ap261.name; AirportOffers++; }
    else if(UnityEngine.Random.value<0.10f){ var ap261=AirportPoints[UnityEngine.Random.Range(0,AirportPoints.Length)];
      dropoff=ap261.pos; j.dropoff=ap261.pos; j.dropoffName=ap261.name; AirportOffers++; }
    // p271: resort tourist jobs pick up at a real resort point (hotel
    // lobby / seafood restaurant / pier sunset deck / gate) and deliver
    // into the city; ~1 in 10 other offers drops at the resort so the
    // coastal highway run is part of the daily loop
    if(type==JobType.Resort){ var rp271=ResortPoints[UnityEngine.Random.Range(0,ResortPoints.Length)];
      pickup=rp271.pos; j.pickup=rp271.pos; j.pickupName=rp271.name; ResortOffers++; }
    else if(UnityEngine.Random.value<0.10f){ var rp271=ResortPoints[UnityEngine.Random.Range(0,ResortPoints.Length)];
      dropoff=rp271.pos; j.dropoff=rp271.pos; j.dropoffName=rp271.name; ResortOffers++; }
    // p272: seafood jobs always pick up at a real Alexandria point
    // (fish market / corniche shrimp restaurant / citadel / library
    // book desk) and deliver into the city; ~1 in 10 other offers
    // drops in Alexandria so the corniche run is in the daily loop
    if(type==JobType.Seafood){ var ap272=AlexPoints[UnityEngine.Random.Range(0,AlexPoints.Length)];
      pickup=ap272.pos; j.pickup=ap272.pos; j.pickupName=ap272.name; AlexOffers++; }
    else if(UnityEngine.Random.value<0.10f){ var ap272=AlexPoints[UnityEngine.Random.Range(0,AlexPoints.Length)];
      dropoff=ap272.pos; j.dropoff=ap272.pos; j.dropoffName=ap272.name; AlexOffers++; }
    // p273: Luxor tourist jobs always pick up at a real Luxor
    // point (Karnak gate / balloon field / bazaar / carriage
    // station) and deliver into the city; ~1 in 10 other offers
    // drops in Luxor so the desert highway run is in the loop
    if(type==JobType.Luxor){ var lp273=LuxorPoints[UnityEngine.Random.Range(0,LuxorPoints.Length)];
      pickup=lp273.pos; j.pickup=lp273.pos; j.pickupName=lp273.name; LuxorOffers++; }
    else if(UnityEngine.Random.value<0.10f){ var lp273=LuxorPoints[UnityEngine.Random.Range(0,LuxorPoints.Length)];
      dropoff=lp273.pos; j.dropoff=lp273.pos; j.dropoffName=lp273.name; LuxorOffers++; }
    // p274: Aswan tourist jobs pick up at a real Aswan point
    // (Nubian village / spice market / crocodile house / dock)
    if(type==JobType.Aswan){ var ap274=AswanPoints[UnityEngine.Random.Range(0,AswanPoints.Length)];
      pickup=ap274.pos; j.pickup=ap274.pos; j.pickupName=ap274.name; AswanOffers++; }
    else if(UnityEngine.Random.value<0.10f){ var ap274=AswanPoints[UnityEngine.Random.Range(0,AswanPoints.Length)];
      dropoff=ap274.pos; j.dropoff=ap274.pos; j.dropoffName=ap274.name; AswanOffers++; }
    // p275: Siwa tourist jobs pick up at a real Siwa point
    // (Shali fortress / date market / Cleopatra spring / safari camp)
    if(type==JobType.Siwa){ var sp275=SiwaPoints[UnityEngine.Random.Range(0,SiwaPoints.Length)];
      pickup=sp275.pos; j.pickup=sp275.pos; j.pickupName=sp275.name; SiwaOffers++; }
    else if(UnityEngine.Random.value<0.10f){ var sp275=SiwaPoints[UnityEngine.Random.Range(0,SiwaPoints.Length)];
      dropoff=sp275.pos; j.dropoff=sp275.pos; j.dropoffName=sp275.name; SiwaOffers++; }
    // p276: Dahab tourist jobs pick up at a real Dahab point
    // (Blue Hole pier / boardwalk cafes / dive centre / snorkel reef)
    if(type==JobType.Dahab){ var dp276=DahabPoints[UnityEngine.Random.Range(0,DahabPoints.Length)];
      pickup=dp276.pos; j.pickup=dp276.pos; j.pickupName=dp276.name; DahabOffers++; }
    else if(UnityEngine.Random.value<0.03f){ var dp276=DahabPoints[UnityEngine.Random.Range(0,DahabPoints.Length)];
      dropoff=dp276.pos; j.dropoff=dp276.pos; j.dropoffName=dp276.name; DahabOffers++; }
    // p278: Saint Catherine tourist jobs pick up at a real point
    // (monastery gate / trail start / star camp / Bedouin cafe)
    if(type==JobType.SaintCatherine){ var cp278=CathPoints[UnityEngine.Random.Range(0,CathPoints.Length)];
      pickup=cp278.pos; j.pickup=cp278.pos; j.pickupName=cp278.name; CathOffers++; }
    else if(UnityEngine.Random.value<0.02f){ var cp278=CathPoints[UnityEngine.Random.Range(0,CathPoints.Length)];
      dropoff=cp278.pos; j.dropoff=cp278.pos; j.dropoffName=cp278.name; CathOffers++; }
    // p279: Fayoum tourist jobs pick up at a real point
    // (falls deck / boat dock / pottery village / board base)
    if(type==JobType.Fayoum){ var fp279=FayPoints[UnityEngine.Random.Range(0,FayPoints.Length)];
      pickup=fp279.pos; j.pickup=fp279.pos; j.pickupName=fp279.name; FayOffers++; }
    else if(UnityEngine.Random.value<0.02f){ var fp279=FayPoints[UnityEngine.Random.Range(0,FayPoints.Length)];
      dropoff=fp279.pos; j.dropoff=fp279.pos; j.dropoffName=fp279.name; FayOffers++; }
    // p280: White Desert tourist jobs pick up at a real point
    // (mushroom rock / star camp / crystal mountain / safari point)
    if(type==JobType.WhiteDesert){ var wp280=WdPoints[UnityEngine.Random.Range(0,WdPoints.Length)];
      pickup=wp280.pos; j.pickup=wp280.pos; j.pickupName=wp280.name; WdOffers++; }
    else if(UnityEngine.Random.value<0.02f){ var wp280=WdPoints[UnityEngine.Random.Range(0,WdPoints.Length)];
      dropoff=wp280.pos; j.dropoff=wp280.pos; j.dropoffName=wp280.name; WdOffers++; }
    // p267: ~1 in 8 offers delivers to the new-district villa gate (on
    // the asphalt lane, never the sidewalk); once it is yours the board
    // says so -- delivering to your own villa is part of the loop
    if(UnityEngine.Random.value<0.12f){
      dropoff=VillaGatePoint; j.dropoff=VillaGatePoint;
      j.dropoffName=SaveSystem.Data.villaOwned
        ?"فيلتك في الحي الجديد":"فيلا الحي الجديد";
      VillaOffers++; }
    // phase23: pay/timer on ROAD distance, not crow-flight through blocks
    j.pickupKm=RoadDistance(centre,pickup)/1000f;
    j.distanceKm=RoadDistance(pickup,dropoff)/1000f;
    // multi-stop route: catering 2-3 stops, errands 2, parcels/grocery/
    // food sometimes a second order on the same run. Each extra stop pays
    // +18% stop fee and adds its leg to distance/timer (below).
    int extraStops=type==JobType.Catering?(UnityEngine.Random.value<0.4f?2:1)
      :type==JobType.Errand?1
      :UnityEngine.Random.value<(type==JobType.Parcel?0.25f
        :type==JobType.Grocery?0.2f:type==JobType.Food?0.12f:0f)?1:0;
    j.stops.Add(dropoff); j.stopNames.Add(j.dropoffName);
    Vector3 legFrom=dropoff;
    for(int i=0;i<extraStops;i++){
      float sa=UnityEngine.Random.Range(0f,Mathf.PI*2f), sd=UnityEngine.Random.Range(100f,300f);
      Vector3 stop=SnapToStreet(legFrom+new Vector3(Mathf.Cos(sa)*sd,0f,Mathf.Sin(sa)*sd));
      if(Vector3.Distance(legFrom,stop)<90f) // clamped short: push back out
        stop=SnapToStreet(legFrom+(stop-legFrom).normalized*160f);
      j.stops.Add(stop); j.stopNames.Add(DropoffName());
      j.distanceKm+=RoadDistance(legFrom,stop)/1000f; legFrom=stop; }
    j.stopsLeft=extraStops;
    if(extraStops>0){ j.secondDropoff=j.stops[1]; j.secondName=j.stopNames[1]; }
    WaitRange(type,out float wMin,out float wMax);
    j.waitSeconds=UnityEngine.Random.Range(wMin,wMax);
    float urgency=type==JobType.Pharmacy||type==JobType.Food
      ? UnityEngine.Random.Range(0.5f,1f) : UnityEngine.Random.value;
    float mul=PayMul(type)*(1f+0.18f*j.stopsLeft); // stop fee; legs already in distanceKm
    if(SurgeActive&&Vector3.Distance(pickup,SurgeCenter)<=SurgeRadius){
      j.surgeMul=SurgeMul; mul*=SurgeMul; }
    string tag="";
    var weather=WeatherSystem.I?WeatherSystem.I.Current:WeatherKind.Clear;
    if(weather==WeatherKind.Rain||weather==WeatherKind.Dust){
      mul*=weather==WeatherKind.Rain?1.2f:1.1f; j.eventKind=JobEventKind.WeatherBonus;
      tag+=weather==WeatherKind.Rain?"🌧️ بدل مطر +٢٠٪ — ":"🌪️ بدل تراب +١٠٪ — "; }
    // p204 daily event: pay multiplier + tag (iftar rush / wedding / market)
    var ev204=EventsSystem.I;
    // p221: event premium only on event-relevant jobs, not every offer
    if(ev204&&ev204.AppliesTo(type)){ mul*=ev204.PayMultiplier; tag+=ev204.JobTag; }
    var sea229=SeasonSystem.I; // p229 seasonal premium (Ramadan excluded there)
    if(sea229&&sea229.AppliesTo(type)){ mul*=sea229.PayMultiplier; tag+=sea229.JobTag; }
    // good ratings bring regulars back more often (4.5 stars -> 18% base)
    float regularChance=Mathf.Clamp(0.18f+(d.rating-4.5f)*0.25f,0.08f,0.35f);
    if(regulars.Count>0&&UnityEngine.Random.value<regularChance){
      j.customerName=regulars[UnityEngine.Random.Range(0,regulars.Count)];
      mul*=1.1f; j.eventKind=JobEventKind.RegularCustomer; tag+="❤️ زبونك الدائم — "; }
    if(longHaul){ mul*=1.12f; tag+="🛣️ مشوار طويل — "; }
    else if(boardNoQuick) tag+="⚡ مشوار سريع — ";
    if(j.vip) tag+="⭐ VIP — "; else if(j.heavy) tag+="🏋️ تقيل — ";
    else if(j.fragile) tag+="📦 قابل للكسر — ";
    if(j.surgeMul>1f) tag+=$"⚡ طلب عالي ×{j.surgeMul:0.0} — ";
    if(j.stopsLeft>0) tag+=$"🛑 {j.StopsTotal} محطات — ";
    if(j.night) tag+="🌙 وردية ليل — "; else if(j.rush) tag+="🔥 وقت ذروة — ";
    j.pay=Mathf.Max(45,EconomySystem.RoundCash(EconomySystem.JobPay(j.distanceKm,urgency,0)*Mathf.Min(mul,2.2f))); // p221 stack cap
    // a long unpaid ride to pickup earns a small capped compensation, so
    // far pickups stop being the offers nobody wants (base fare covers ~220m)
    if(j.pickupKm>0.22f){ int comp=Mathf.Min(20,
        EconomySystem.RoundCash((j.pickupKm-0.22f)*45f));
      if(comp>0){ j.pay+=comp; tag+=$"🧭 مشوار استلام +{comp} — "; } }
    // timer: both legs at a traffic-realistic 9 m/s + 35% buffer + 70s slack,
    // tightened by urgency, loosened for heavy loads. Wait time is excluded.
    // Rain/dust/night riding is genuinely slower, so the clock allows for it.
    float condMul=weather==WeatherKind.Rain?1.12f:weather==WeatherKind.Dust?1.06f:1f;
    if(ev204&&ev204.TrafficMul<0.92f) condMul*=1.08f; // p204 event streets are slower
    if(j.night) condMul*=1.05f;
    float totalM=(j.pickupKm+j.distanceKm)*1000f;
    // decline pity: after turning down 3 offers the next customer is in a
    // hurry and pays +15% (never on chain offers, which are already boosted)
    if(declinesSinceAccept>=3&&!suppressOfferEvent){
      declinesSinceAccept=0;
      j.pay=EconomySystem.RoundCash(j.pay*1.15f); tag+="⏩ زبون مستعجل +١٥٪ — "; }
    j.timeLimit=j.timeLeft=Mathf.Clamp(
      (50f+totalM/9f*1.28f)*TimerMul(type)*(1f-urgency*0.12f)*condMul,80f,900f);
    j.note=tag+Note(type);
    Offers.Add(j); if(!suppressOfferEvent) OnOffer?.Invoke(j); return j;
  }
  static Vector3 ClampWorld(Vector3 p)=>new Vector3(
    Mathf.Clamp(p.x,-318f,318f),0f,Mathf.Clamp(p.z,-318f,318f));
  // Phase 18: job points snap to a sidewalk beside a real street
  // (road lines every 78m, sidewalk centre 8.5m out, clear of the
  // junction box) instead of landing inside buildings/alleys where
  // the marker was unreachable-looking. Along-coordinate is kept, so
  // distances/pay barely move.
  public static Vector3 SnapToStreet(Vector3 p){
    p=ClampWorld(p);
    float roadX=Mathf.Round(p.x/78f)*78f, roadZ=Mathf.Round(p.z/78f)*78f;
    float dx=Mathf.Abs(p.x-roadX), dz=Mathf.Abs(p.z-roadZ);
    float Along(float v,float cross){
      float rel=v-cross;
      if(Mathf.Abs(rel)<14f) rel=(rel>=0f?1f:-1f)*14f;
      return Mathf.Clamp(cross+rel,-306f,306f); }
    if(dx<dz) return new Vector3(
      roadX+(p.x>=roadX?8.5f:-8.5f),0f,Along(p.z,roadZ));
    return new Vector3(
      Along(p.x,roadX),0f,roadZ+(p.z>=roadZ?8.5f:-8.5f)); }
  // p250 metro station delivery points (entrance + plaza kiosks),
  // all on the x=86.5 sidewalk / plaza edge, never on the roadway
  public static readonly (Vector3 pos,string name)[] MetroPoints={
    (new Vector3(86.5f,0f,-39f),"محطة مترو الحارة"),
    (new Vector3(86.5f,0f,-58f),"عصير قصب المحطة"),
    (new Vector3(86.5f,0f,-20f),"شحن واكسسوار المحطة"),
    (new Vector3(99f,0f,-63f),"كشري المحطة"),
    (new Vector3(99f,0f,-15f),"جرايد المحطة"),
    (new Vector3(86.5f,0f,273f),"محطة مترو الكورنيش"),
    (new Vector3(99f,0f,249f),"كشري محطة الكورنيش")};
  public static int MetroOffers;
  // p252 felucca points: dock ticket kiosk + island cafe delivery ring
  public static readonly (Vector3 pos,string name)[] FeluccaPoints={
    (new Vector3(54.5f,0f,329f),"مرسى الفلوكة"),
    (new Vector3(44f,0f,402.5f),"كافيه جزيرة الفلوكة")};
  public static int FeluccaOffers;
  // p257 port delivery points (warehouse doors / yard / quay / depot /
  // office), all on port asphalt aprons beside the internal roads
  public static readonly (Vector3 pos,string name)[] PortPoints={
    (new Vector3(356f,0f,-86f),"مخزن الميناء الرئيسي"),
    (new Vector3(420f,0f,-86f),"ساحة الحاويات"),
    (new Vector3(458f,0f,-117f),"رصيف السفينة"),
    (new Vector3(426f,0f,-162f),"مستودع الشاحنات"),
    (new Vector3(342f,0f,-62f),"مكتب الميناء والجمارك"),
    (new Vector3(356f,0f,-164f),"مخزن البضايع")};
  public static int PortOffers;
  // p259 pyramids delivery points (visitor centre / photo point / camel
  // station / souvenir row / sunset deck), all on plaza paving by the road
  public static readonly (Vector3 pos,string name)[] PyramidPoints={
    (new Vector3(-420f,0f,-143f),"مركز زوار الأهرامات"),
    (new Vector3(-436f,0f,-196f),"نقطة تصوير أبو الهول"),
    (new Vector3(-442f,0f,-178f),"محطة الجمال"),
    (new Vector3(-438f,0f,-130f),"سوق الهدايا التذكارية"),
    (new Vector3(-428f,0f,-234f),"منصة الغروب")};
  public static int PyramidOffers;
  public static readonly (Vector3 pos,string name)[] MuseumPoints={
    (new Vector3(195f,0f,-386f),"مدخل المتحف المصري"),
    (new Vector3(252f,0f,-430f),"رصيف تحميل الآثار"),
    (new Vector3(208f,0f,-400f),"محل هدايا المتحف"),
    (new Vector3(178f,0f,-380f),"كشك تذاكر المتحف")};
  public static int MuseumOffers;
  public static readonly (Vector3 pos,string name)[] AirportPoints={
    (new Vector3(234f,0f,430f),"مدخل مطار المدينة"),
    (new Vector3(196f,0f,420f),"موقف تاكسي المطار"),
    (new Vector3(234f,0f,446f),"استعلامات المطار"),
    (new Vector3(352f,0f,502f),"شحن المطار")};
  public static int AirportOffers;
  // p271 resort delivery points (hotel lobby / seafood restaurant /
  // pier sunset deck / resort gate), all on resort paving by the lane
  public static readonly (Vector3 pos,string name)[] ResortPoints={
    (new Vector3(408f,0f,-448f),"لوبي فندق البحر الأحمر"),
    (new Vector3(430f,0f,-392f),"مطعم السمك في المنتجع"),
    (new Vector3(524f,0f,-430f),"رصيف نقطة الغروب"),
    (new Vector3(378f,0f,-424f),"بوابة منتجع البحر الأحمر")};
  public static int ResortOffers;
  // p272 Alexandria delivery points (fish market / shrimp
  // restaurant / citadel viewpoint / library entrance), all on
  // Alexandria paving by the corniche, never on a sidewalk
  public static readonly (Vector3 pos,string name)[] AlexPoints={
    (new Vector3(-428f,0f,420f),"سوق السمك في إسكندرية"),
    (new Vector3(-500f,0f,420f),"مطعم جمبري الكورنيش"),
    (new Vector3(-384f,0f,486f),"قلعة قايتباي"),
    (new Vector3(-548f,0f,424f),"مكتبة الإسكندرية")};
  public static int AlexOffers;
  // p273 Luxor delivery points (Karnak gate / balloon field /
  // bazaar / carriage station), all on Luxor paving by the
  // corniche, never on a sidewalk
  public static readonly (Vector3 pos,string name)[] LuxorPoints={
    (new Vector3(-548f,0f,-430f),"معبد الكرنك في الأقصر"),
    (new Vector3(-384f,0f,-420f),"ميدان منطاد الأقصر"),
    (new Vector3(-436f,0f,-416f),"بازار الأقصر السياحي"),
    (new Vector3(-500f,0f,-450f),"محطة حنطور الأقصر")};
  public static int LuxorOffers;
  // p274 Aswan delivery points, all on Aswan paving by the
  // corniche, never on a sidewalk
  public static readonly (Vector3 pos,string name)[] AswanPoints={
    (new Vector3(398f,0f,-430f),"القرية النوبية في أسوان"),
    (new Vector3(516f,0f,-430f),"سوق البهارات في أسوان"),
    (new Vector3(568f,0f,-430f),"بيت التماسيح في أسوان"),
    (new Vector3(468f,0f,-468f),"مرسى فلوكة أسوان")};
  public static int AswanOffers;
  // p275 Siwa delivery points, all on Siwa paving by the main
  // street / lake shore, never on a sidewalk
  public static readonly (Vector3 pos,string name)[] SiwaPoints={
    (new Vector3(398f,0f,458f),"قلعة شالي في سيوة"),
    (new Vector3(516f,0f,456f),"سوق البلح في سيوة"),
    (new Vector3(568f,0f,462f),"عين كليوباترا في سيوة"),
    (new Vector3(560f,0f,452f),"مخيم سفاري سيوة"),
    (new Vector3(468f,0f,516f),"بحيرة ملح سيوة")};
  public static int SiwaOffers;
  // p276 Dahab delivery points, all on Dahab paving by the main
  // street / boardwalk, never on a sidewalk
  public static readonly (Vector3 pos,string name)[] DahabPoints={
    (new Vector3(540f,0f,244f),"رصيف البلو هول في دهب"),
    (new Vector3(505f,0f,160f),"كافيهات ممشى دهب"),
    (new Vector3(470f,0f,176f),"مركز الغوص في دهب"),
    (new Vector3(528f,0f,196f),"ممشى دهب"),
    (new Vector3(528f,0f,110f),"شعاب السنوركل في دهب")};
  public static int DahabOffers;
  // p278 Saint Catherine delivery points, all on town paving by
  // the main street / monastery gate, never on a sidewalk
  public static readonly (Vector3 pos,string name)[] CathPoints={
    (new Vector3(-492f,0f,96f),"بوابة دير سانت كاترين"),
    (new Vector3(-512f,0f,172f),"بداية طريق جبل موسى"),
    (new Vector3(-430f,0f,212f),"كامب النجوم في سانت كاترين"),
    (new Vector3(-452f,0f,172f),"قهوة البدوي في سانت كاترين"),
    (new Vector3(-508f,0f,172f),"هدايا سانت كاترين")};
  public static int CathOffers;
  // p279 Fayoum delivery points, all on town paving / deck /
  // village square by the main street, never on a sidewalk
  public static readonly (Vector3 pos,string name)[] FayPoints={
    (new Vector3(-136f,0f,-460f),"منصة شلالات وادي الريان"),
    (new Vector3(-108f,0f,-470f),"مرسى مركب البحيرة في الفيوم"),
    (new Vector3(-238f,0f,-428f),"قرية تونس للفخار"),
    (new Vector3(-18f,0f,-436f),"قاعدة التزحلق على الرمل"),
    (new Vector3(-172f,0f,-417f),"قهوة الشلالات في الفيوم")};
  public static int FayOffers;
  // p280 White Desert delivery points, all on chalk plain / camp
  // rug / town paving by the main street, never on a sidewalk
  public static readonly (Vector3 pos,string name)[] WdPoints={
    (new Vector3(-182f,0f,534f),"صخرة المشروم في الصحراء البيضاء"),
    (new Vector3(-105f,0f,553f),"كامب النجوم في الصحراء البيضاء"),
    (new Vector3(-16f,0f,534f),"جبل الكريستال في الصحراء البيضاء"),
    (new Vector3(-150f,0f,484f),"نقطة سفاري الصحراء البيضاء"),
    (new Vector3(-172f,0f,455f),"قهوة البدوي في البحرية")};
  public static int WdOffers;
  // p267 villa gate dropoff: west avenue lane x=237.2 (asphalt), z=195
  public static readonly Vector3 VillaGatePoint=new Vector3(237.2f,0f,195f);
  public static int VillaOffers;
  static string DropoffName()=>Areas[UnityEngine.Random.Range(0,Areas.Length)]
    +"، شارع "+UnityEngine.Random.Range(1,90);

  JobType PickType(float hour,PlayerData d){
    bool night=EconomySystem.IsNightShift(hour), rush=EconomySystem.IsRushHour(hour);
    float W(JobType t){ float w=t switch{
      JobType.Food=>22f, JobType.Passenger=>18f, JobType.Parcel=>14f, JobType.Grocery=>10f,
      JobType.Pharmacy=>8f, JobType.Document=>7f, JobType.Flower=>5f, JobType.FurnitureHelp=>4f,
      JobType.GasCylinder=>5f, JobType.Water=>5f, JobType.Errand=>6f,
      JobType.Catering=>d.level>=2?3f:0f,
      JobType.Iftar=>(hour>=16f&&hour<=20f)?9f:1.5f, JobType.SchoolRun=>(hour>=6f&&hour<=9f)||(hour>=13f&&hour<=16f)?8f:1f,
      JobType.PetVet=>3f, JobType.JumpStart=>4f, JobType.PortCargo=>d.level>=2?7f:3f, JobType.Tourist=>d.level>=2?6f:2.5f, JobType.Museum=>d.level>=2?6f:2.5f, JobType.Airport=>d.level>=2?6f:2.5f, JobType.Resort=>d.level>=2?6f:2.5f, JobType.Seafood=>d.level>=2?6f:2.5f, JobType.Luxor=>d.level>=2?6f:2.5f, JobType.Aswan=>d.level>=2?6f:2.5f, JobType.Siwa=>d.level>=2?6f:2.5f, JobType.Dahab=>d.level>=2?2.5f:1.2f, JobType.SaintCatherine=>d.level>=2?2.2f:1.0f, JobType.Fayoum=>d.level>=2?2.0f:0.9f, JobType.WhiteDesert=>d.level>=2?0.9f:0.45f, // p276/p278/p279/p280 rarer: economy mean guard
      JobType.VipPassenger=>(d.level>=3||d.rating>=4.8f)?2f+Mathf.Max(0f,d.rating-4.5f)*4f:0f, _=>1f };
      if(rush&&(t==JobType.Food||t==JobType.Catering)) w*=1.8f;
      var evW=EventsSystem.I; // p204 event demand shapes the board
      if(evW){ if(evW.Kind==EventKind.Ramadan){
          if(t==JobType.Iftar)w*=3.2f; else if(t==JobType.Food||t==JobType.Catering)w*=1.7f; }
        else if(evW.Kind==EventKind.Wedding){
          if(t==JobType.Catering)w*=3f; else if(t==JobType.Flower||t==JobType.Passenger)w*=1.8f; }
        else { if(t==JobType.Grocery||t==JobType.Errand)w*=3.4f;
               else if(t==JobType.Food)w*=1.4f; } }
      if(SeasonSystem.I) w*=SeasonSystem.I.WeightMul(t); // p229 seasonal demand
      if(night){ if(t==JobType.Food||t==JobType.Pharmacy||t==JobType.Passenger||t==JobType.VipPassenger) w*=1.5f;
                 if(t==JobType.Grocery||t==JobType.Flower||t==JobType.FurnitureHelp) w*=0.3f; }
      return w; }
    float total=0f; foreach(var t in AllTypes) total+=W(t);
    float roll=UnityEngine.Random.value*total;
    foreach(var t in AllTypes){ roll-=W(t); if(roll<=0f) return t; }
    return JobType.Food;
  }
  static float PayMul(JobType t)=>t switch{ // p221 compressed stack
    JobType.Passenger=>1.1f, JobType.VipPassenger=>1.8f, JobType.Catering=>1.55f,
    JobType.GasCylinder=>1.32f, JobType.Water=>1.25f, JobType.FurnitureHelp=>1.35f,
    JobType.Pharmacy=>1.18f, JobType.Grocery=>1.1f, JobType.Errand=>1.15f,
    JobType.Flower=>1.1f, JobType.Document=>1.0f, JobType.Iftar=>1.22f,
    JobType.SchoolRun=>1.15f, JobType.PetVet=>1.18f, JobType.JumpStart=>1.25f, JobType.PortCargo=>1.38f, JobType.Tourist=>1.42f, JobType.Museum=>1.5f, JobType.Airport=>1.45f, JobType.Resort=>1.48f, JobType.Seafood=>1.5f, JobType.Luxor=>1.55f, JobType.Aswan=>1.55f, JobType.Siwa=>1.55f, JobType.Dahab=>1.45f, JobType.SaintCatherine=>1.5f, JobType.Fayoum=>1.5f, JobType.WhiteDesert=>1.4f, _=>1f };
  static float TimerMul(JobType t)=>t switch{
    JobType.Food=>0.9f, JobType.Pharmacy=>0.85f, JobType.Passenger=>0.95f,
    JobType.VipPassenger=>0.95f, JobType.GasCylinder=>1.3f, JobType.Water=>1.25f,
    JobType.FurnitureHelp=>1.3f, JobType.Catering=>1.15f, JobType.Iftar=>0.8f,
    JobType.SchoolRun=>0.9f, JobType.Flower=>0.95f, JobType.PetVet=>1.1f, JobType.PortCargo=>1.3f, JobType.Tourist=>1.35f, JobType.Museum=>1.4f, JobType.Airport=>1.35f, JobType.Resort=>1.4f, JobType.Seafood=>1.35f, JobType.Luxor=>1.4f, JobType.Aswan=>1.4f, JobType.Siwa=>1.4f, JobType.Dahab=>1.4f, JobType.SaintCatherine=>1.45f, JobType.Fayoum=>1.45f, JobType.WhiteDesert=>1.5f,
    _=>1f };
  static void DistRange(JobType t,out float min,out float max){
    switch(t){ case JobType.VipPassenger: min=350f; max=750f; break;
      case JobType.Catering: min=300f; max=650f; break;
      case JobType.GasCylinder: case JobType.Water: case JobType.FurnitureHelp:
        min=120f; max=380f; break;
      case JobType.Document: case JobType.Flower: min=150f; max=450f; break;
      default: min=120f; max=420f; break; } }
  static void WaitRange(JobType t,out float min,out float max){
    switch(t){ case JobType.Catering: min=10f; max=18f; break;
      case JobType.Grocery: case JobType.Errand: min=6f; max=12f; break;
      case JobType.Food: min=4f; max=10f; break;
      case JobType.Passenger: case JobType.VipPassenger: min=2f; max=5f; break;
      case JobType.GasCylinder: case JobType.Water: min=3f; max=7f; break;
      default: min=2f; max=6f; break; } }
  static int XpBonus(JobType t)=>t switch{
    JobType.VipPassenger=>15, JobType.Catering=>15, JobType.PortCargo=>12, JobType.Tourist=>12, JobType.GasCylinder=>8,
    JobType.Water=>8, JobType.FurnitureHelp=>8, JobType.Errand=>6, JobType.Museum=>14, JobType.Airport=>13, JobType.Resort=>13, JobType.Seafood=>13, JobType.Luxor=>14, JobType.Aswan=>14, JobType.Siwa=>14, JobType.Dahab=>15, JobType.SaintCatherine=>16, JobType.Fayoum=>16, JobType.WhiteDesert=>17, _=>0 };
  static string PickupName(JobType t){
    string[] names=t switch{
      JobType.Food=>new[]{"كشري الحارة","مطعم الحاج","قهوة الحتة","محل عصير قصب","فرن بلدي","حلواني السكر","فول وطعمية الأصيل","مشويات أبو علي"},
      JobType.Pharmacy=>new[]{"صيدلية النور","صيدلية الشفا","صيدلية الحي"},
      JobType.Grocery=>new[]{"سوبر ماركت الخير","بقالة عم حسن","سوق الخضار"},
      JobType.GasCylinder=>new[]{"مستودع الأنابيب","محل غاز الحارة"},
      JobType.Water=>new[]{"محطة المية","محل جراكن النيل"},
      JobType.Catering=>new[]{"مطبخ الولائم","قاعة الأفراح","حلواني السكر"},
      JobType.VipPassenger=>new[]{"فندق النيل","كافيه الروف","مول المدينة"},
      JobType.Flower=>new[]{"محل ورد الياسمين","مشتل الورد البلدي"},
      JobType.Document=>new[]{"مكتب المحاماة","شركة الشحن السريع"},
      JobType.FurnitureHelp=>new[]{"ورشة النجارين","معرض الموبيليا"},
      JobType.Errand=>new[]{"السوق القديم","محل موبايلات","مكتبة النور"},
      JobType.Iftar=>new[]{"مائدة الرحمن","مطبخ الحارة","حلواني السكر"},
      JobType.SchoolRun=>new[]{"مدرسة النور","حضانة البراعم"},
      JobType.PetVet=>new[]{"عيادة الحيوانات","محل عصافير الحارة"},
      JobType.JumpStart=>new[]{"ورشة الأسطى رمضان","محل بطاريات"},
      JobType.PortCargo=>new[]{"مخزن الميناء الرئيسي","ساحة الحاويات","رصيف السفينة"},
      JobType.Tourist=>new[]{"مركز زوار الأهرامات","نقطة تصوير أبو الهول","محطة الجمال"},
      JobType.Museum=>new[]{"مدخل المتحف المصري","رصيف تحميل الآثار","محل هدايا المتحف"},
      JobType.Airport=>new[]{"مدخل مطار المدينة","موقف تاكسي المطار","شحن المطار"},
      JobType.Resort=>new[]{"لوبي فندق البحر الأحمر","مطعم السمك في المنتجع","بوابة منتجع البحر الأحمر"},
      JobType.Seafood=>new[]{"سوق السمك في إسكندرية","مطعم جمبري الكورنيش","مكتبة الإسكندرية"},
      JobType.Luxor=>new[]{"معبد الكرنك في الأقصر","ميدان منطاد الأقصر","بازار الأقصر السياحي"},
      JobType.Aswan=>new[]{"القرية النوبية في أسوان","سوق البهارات في أسوان","بيت التماسيح في أسوان"},
      JobType.Siwa=>new[]{"قلعة شالي في سيوة","سوق البلح في سيوة","عين كليوباترا في سيوة"},
      JobType.Dahab=>new[]{"رصيف البلو هول في دهب","كافيهات ممشى دهب","مركز الغوص في دهب"},
      JobType.SaintCatherine=>new[]{"بوابة دير سانت كاترين","بداية طريق جبل موسى","كامب النجوم في سانت كاترين"},
      JobType.Fayoum=>new[]{"منصة شلالات وادي الريان","مرسى مركب البحيرة في الفيوم","قرية تونس للفخار"},
      JobType.WhiteDesert=>new[]{"صخرة المشروم في الصحراء البيضاء","كامب النجوم في الصحراء البيضاء","جبل الكريستال في الصحراء البيضاء"},
      JobType.Passenger=>new[]{"موقف الميكروباص","محطة المترو","ميدان المحطة"},
      _=>new[]{"مخزن الطرود","محل موبايلات"} };
    return names[UnityEngine.Random.Range(0,names.Length)]; }
  static string Note(JobType t){
    string[] notes=t switch{
      JobType.Food=>new[]{"الأكل سخن، متتأخرش","الكشري بالدقة والشطة، خلي بالك","العصير هيبوظ لو اتأخرت"},
      JobType.Passenger=>new[]{"سواقة هادية لو سمحت","مستعجل على الشغل يا كابتن","نزلني عند أول الشارع","معايا شنط، ساعدني فيها"},
      JobType.VipPassenger=>new[]{"عايز أوصل من غير ما أحس بالمطبات","الشنطة دي غالية، خلي بالك عليها"},
      JobType.Parcel=>new[]{"خلي بالك، قابل للكسر","الطرد ده هدية، متبهدلوش","فيه إزاز جوه، على مهلك"},
      JobType.Pharmacy=>new[]{"الدواء ده مهم، بسرعة لو سمحت","الحاجة تعبانة ومستنية الدواء"},
      JobType.GasCylinder=>new[]{"الأنبوبة تقيلة، سوّق على مهلك","الغاز خلص والعيال جعانة"},
      JobType.Water=>new[]{"جركنين مية، المية قاطعة عندنا","متوقعش المية في الطريق"},
      JobType.Catering=>new[]{"عزومة فرح! الأكل لازم يوصل سخن","دي طلبية العروسة، متغلطش في العنوان"},
      JobType.Errand=>new[]{"هاتلي الحاجة دي وارجعلي بيها","اشتري وارجع، هحاسبك على المشوار"},
      JobType.Flower=>new[]{"بوكيه لخطيبتي، وصّله سليم","الورد هيدبل لو اتأخرت"},
      JobType.Document=>new[]{"ورق مهم، لازم يوصل النهاردة"},
      JobType.FurnitureHelp=>new[]{"ساعدني نطلع الكنبة دي","خلي بالك من الخشب، لسه جديد"},
      JobType.Grocery=>new[]{"الطلبية تقيلة شوية، معلش","البيض في الكيس، على مهلك","الخضار طازة، وصّله بسرعة"},
      JobType.Iftar=>new[]{"وجبات إفطار للصايمين، قبل المغرب لو سمحت","التمر والعصير مع الوجبات"},
      JobType.SchoolRun=>new[]{"العيال مستنيين عند البوابة","سوّق على مهلك، معانا أطفال"},
      JobType.PetVet=>new[]{"القطة تعبانة، ودّيها للدكتور بهدوء","الكلب خايف، متعملش صوت عالي"},
      JobType.JumpStart=>new[]{"العربية عطلانة، هات وصلة بطارية","محتاجينك تشغّل العربية بسرعة"},
      JobType.PortCargo=>new[]{"شحنة من الميناء، تقيلة شوية يا كابتن","البضاعة وصلت بالسفينة، وصّلها بسرعة"},
      JobType.Tourist=>new[]{"صور وهدايا سياح من الأهرامات، خلي بالك عليها","السياح مستنيين عند أبو الهول يا كابتن"},
      JobType.Museum=>new[]{"صندوق آثار للترميم، خلي بالك عليه قوي","قطعة متحف لازم توصل سليمة يا كابتن"},
      JobType.Airport=>new[]{"شنط مسافر لسه واصل، وصّلها بسرعة يا كابتن","طيارتي قربت، الشنطة دي لازم توصل المطار"},
      JobType.Resort=>new[]{"هدايا وشنط سياح من المنتجع، خلي بالك عليها","السياح مستنيين عند بوابة المنتجع يا كابتن"},
      JobType.Seafood=>new[]{"سمك وجمبري على التلج، وصّله طازة يا كابتن","طلبية مطعم من سوق السمك، متتأخرش"},
      JobType.Luxor=>new[]{"هدايا وتماثيل سياح من الكرنك، خلي بالك عليها","تذاكر منطاد للسياح، وصّلها قبل الشروق يا كابتن"},
      JobType.Aswan=>new[]{"بهارات وكركديه للسياح من أسوان، خلي بالك عليها","هدايا نوبية ملونة، وصّلها قبل رحلة الفلوكة يا كابتن"},
      JobType.Siwa=>new[]{"بلح وملح سيوي للسياح، خلي بالك عليه","تذاكر سفاري للسياح، وصّلها قبل طلعة الكثبان يا كابتن"},
      JobType.Dahab=>new[]{"معدات غوص للسياح، خلي بالك عليها من المية","تذاكر بلو هول للسياح، وصّلها قبل الغطسة يا كابتن"},
      JobType.SaintCatherine=>new[]{"أعشاب وهدايا جبلية للسياح، خلي بالك عليها","تذاكر طلعة الشروق للسياح، وصّلها قبل الفجر يا كابتن"},
      JobType.Fayoum=>new[]{"فخار فيومي ملون للسياح، خلي بالك عليه من الكسر","تذاكر مركب البحيرة للسياح، وصّلها قبل الجولة يا كابتن"},
      JobType.WhiteDesert=>new[]{"كريستال أبيض للسياح، خلي بالك عليه من الكسر","تذاكر سفاري الصحراء البيضاء للسياح، وصّلها قبل الطلعة يا كابتن"},
      _=>new[]{"شكرًا يا كابتن"} };
    return notes[UnityEngine.Random.Range(0,notes.Length)]; }

  // ---- flow -----------------------------------------------------------------
  public void Accept(Job j){
    if(Active!=null||j==null||!Offers.Contains(j)) return;
    Offers.Remove(j); Active=j; j.stage=JobStage.ToPickup; j.careScore=1f;
    j.late=false; j.promisedTip=0; j.reviewReplied=false;
    j.earlyBonus=j.tipPaid=j.chainBonusPaid=j.dailyBonusPaid=0;
    declinesSinceAccept=0;
    if(PendingChain==j) PendingChain=null;
    if(!j.isChain) ChainCount=0;
    j.stopIndex=0; j.fragileDamaged=false; halfwaySaid=false;
    if(j.stops==null||j.stops.Count==0){ j.stops=new List<Vector3>{j.dropoff};
      j.stopNames=new List<string>{j.dropoffName}; }
    prevSpeed=SpeedMs; OnStageChanged?.Invoke(j);
    Say($"✅ قبلت الطلب: استلم من {j.pickupName} • الأجر {j.pay} ج.م (صافي ~{EstimatedNet(j)})"); // p235 dropoff in objective; long toast truncated/leaked
    Say($"💬 {j.customerName}: {AcceptLine(j.type)}"); }
  public void Decline(Job j){ Offers.Remove(j); declinesSinceAccept++; // no penalty, ever
    if(PendingChain==j){ PendingChain=null; ChainCount=0; } }
  public void AbandonActive(){ // for a future cancel button; tiny rating cost only
    if(Active==null) return; Active.stage=JobStage.Failed; Active=null; Streak=0; ChainCount=0;
    var d=SaveSystem.Data; d.rating=Mathf.Clamp(d.rating-0.01f,3.5f,5f); SaveSystem.Save();
    Say("لغيت الطلب، مفيش مشكلة يا كابتن"); }
  void Advance(){
    if(Active.stage==JobStage.ToPickup){
      Active.stage=JobStage.WaitingPickup; waitTimer=Active.waitSeconds; waitAway=0f;
      OnStageChanged?.Invoke(Active);
      Say(Active.type==JobType.Passenger||Active.type==JobType.VipPassenger
        ?"الراكب بيجهز ويركب… 🧍":$"بيجهزولك الطلب في {Active.pickupName}… ⏳");
      if(waitTimer<=0.1f) FinishPickup(); }
    else if(Active.stage==JobStage.ToDropoff){
      if(Active.stopIndex<Active.StopsTotal-1){ // next stop on the route;
        // marker/HUD/minimap read dropoff, so they follow automatically
        Active.stopIndex++; Active.stopsLeft=Active.StopsTotal-1-Active.stopIndex;
        Active.dropoff=Active.stops[Active.stopIndex];
        Active.dropoffName=Active.stopNames[Active.stopIndex];
        Active.timeLeft+=20f; Active.timeLimit+=20f; halfwaySaid=false;
        OnStageChanged?.Invoke(Active);
        Say($"🛑 خلصت محطة {Active.stopIndex}، اللي جاية: {Active.dropoffName}"); }
      else Complete(); }
  }
  void FinishPickup(){
    Active.stage=JobStage.ToDropoff; OnStageChanged?.Invoke(Active);
    prevSpeed=SpeedMs;
    if(Active.fragile){ // integrity window from the delivery leg itself,
      // not the whole clock (which includes the pickup ride already done)
      float legM=FlatDist(player?player.position:Active.pickup,Active.dropoff);
      for(int i=Active.stopIndex+1;i<Active.StopsTotal;i++)
        legM+=FlatDist(Active.stops[i-1],Active.stops[i]);
      Active.fragileTimeLimit=Active.fragileTimeLeft=
        Mathf.Clamp(legM/9f*1.45f,45f,420f); }
    Say(Active.type==JobType.Passenger||Active.type==JobType.VipPassenger
      ?"الراكب ركب، يلا بينا 🏍️":"استلمت الطلب، يلا على الزبون 🏍️");
    // one mid-job surprise on ~35% of jobs
    if(UnityEngine.Random.value>0.35f) return; // weather/regular tags don't block this
    float eventRoll=UnityEngine.Random.value;
    if(eventRoll<0.4f){ // customer changed the address
      float a=UnityEngine.Random.Range(0f,Mathf.PI*2f), shift=UnityEngine.Random.Range(90f,220f);
      Vector3 old=Active.dropoff;
      Active.dropoff=SnapToStreet(old+new Vector3(Mathf.Cos(a)*shift,0f,Mathf.Sin(a)*shift));
      if(Active.stopIndex<Active.stops.Count)
        Active.stops[Active.stopIndex]=Active.dropoff;
      Active.distanceKm+=Vector3.Distance(old,Active.dropoff)/1000f;
      Active.pay=EconomySystem.RoundCash(Active.pay*1.25f)+10;
      Active.timeLeft+=50f; Active.timeLimit+=50f;
      Active.eventKind=JobEventKind.AddressChange;
      Say("📍 الزبون غيّر العنوان! الأجر زاد ٢٥٪ والوقت اتمدد"); }
    else if(eventRoll<0.75f){ // promised tip for a fast, careful arrival
      Active.promisedTip=Active.vip?UnityEngine.Random.Range(30,51):UnityEngine.Random.Range(15,31);
      Active.eventKind=JobEventKind.PromisedTip;
      Say($"💸 الزبون وعدك ببقشيش {Active.promisedTip} ج.م لو وصلت بدري وبسلامة!"); }
    else if(player&&FlatDist(player.position,Active.dropoff)>200f){
      // customer comes down and meets you partway: shorter final leg,
      // same pay (a small kindness, not a pay cut)
      Vector3 meet=Vector3.MoveTowards(Active.dropoff,player.position,70f);
      meet.y=0f; Active.dropoff=SnapToStreet(meet);
      if(Active.stopIndex<Active.stops.Count)
        Active.stops[Active.stopIndex]=Active.dropoff;
      Active.eventKind=JobEventKind.GateMeet;
      Say("🚪 الزبون نازل يقابلك عند أول الشارع، المشوار قصر شوية!"); }
    else { // too close for a gate meet: fall back to the promised tip
      Active.promisedTip=UnityEngine.Random.Range(15,31);
      Active.eventKind=JobEventKind.PromisedTip;
      Say($"💸 الزبون وعدك ببقشيش {Active.promisedTip} ج.م لو وصلت بدري وبسلامة!"); }
  }
  void Complete(){
    var j=Active; j.stage=JobStage.Done;
    bool passenger=j.type==JobType.Passenger||j.type==JobType.VipPassenger||j.type==JobType.SchoolRun;
    float frac=j.timeLimit>0f?j.timeLeft/j.timeLimit:0f;
    float tipScale=Mathf.Clamp(j.pay/90f,0.6f,1.8f); // tip fits the fare
    int tip=j.late?0:Mathf.RoundToInt(tipScale*(frac>0.5f?UnityEngine.Random.Range(10,25)
                    :frac>0.25f?UnityEngine.Random.Range(5,15)
                    :UnityEngine.Random.Range(0,7)));
    if(j.vip) tip*=2;
    if(j.promisedTip>0&&frac>0.25f){ int promised=j.promisedTip;
      // the promise was "early AND in one piece": rough handling halves it
      if((j.fragile||passenger)&&j.careScore<0.7f) promised/=2;
      tip=Mathf.Max(tip,promised); }
    float careFactor=(j.fragile||passenger)?0.75f+0.25f*j.careScore
      :j.heavy?0.92f+0.08f*j.careScore:1f; // heavy: gentler care scaling
    Streak=j.late?0:Streak+1;
    int streakBonus=(!j.late&&Streak%3==0)?20+5*Mathf.Min(Streak/3-1,4):0; // grows with the run, capped
    // phase 12 timed bonus: finishing with >40% of the clock left pays an
    // explicit early bonus (shown in the review breakdown), scaled by frac.
    j.earlyBonus=(!j.late&&frac>0.4f)
      ? Mathf.Min(30,EconomySystem.RoundCash(j.pay*0.2f*Mathf.Clamp01((frac-0.4f)/0.5f))) : 0; // capped: no runaway stack with tip+surge
    j.tipPaid=tip;
    j.chainBonusPaid=j.isChain?EconomySystem.RoundCash(j.pay*0.05f*Mathf.Min(j.chainIndex,5)):0;
    // first completed job of the day pays a small "start of shift" bonus
    if(dailyBonusDay!=SaveSystem.Data.day){ dailyBonusDay=SaveSystem.Data.day;
      j.dailyBonusPaid=EconomySystem.DailyFirstBonus; }
    int final=EconomySystem.GuaranteedFinalPay(
      EconomySystem.RoundCash(j.pay*careFactor)+tip+streakBonus
      +j.earlyBonus+j.chainBonusPaid+j.dailyBonusPaid,j.pickupKm+j.distanceKm);
    j.pay=final; // so completion toasts/UI show the true total incl. tip
    EconomySystem.Earn(final,"job "+j.type);
    EconomySystem.AddXp(18+Mathf.RoundToInt(j.distanceKm*22f)+XpBonus(j.type)
      +(j.late?0:6)+((j.fragile||passenger)&&j.careScore>=0.9f?4:0)
      +(j.StopsTotal-1)*3); // each extra stop is extra work
    var d=SaveSystem.Data; d.jobsDone++;
    if(j.dropoffName!=null&&(j.dropoffName.Contains("فيلا")||j.dropoffName.Contains("فيلتك")))
      d.villaDeliveries++; // p267 deliveries to the villa
    if(j.type==JobType.Resort){ d.resortJobs++; // p271 resort loop
      d.resortEarned+=final; }
    if(j.type==JobType.Seafood){ d.alexJobs++; // p272 seafood loop
      d.alexEarned+=final; }
    if(j.type==JobType.Luxor){ d.luxJobs++; // p273 Luxor loop
      d.luxEarned+=final; }
    if(j.type==JobType.Aswan){ d.aswJobs++; // p274 Aswan loop
      d.aswEarned+=final; }
    if(j.type==JobType.Siwa){ d.siwaJobs++; // p275 Siwa loop
      d.siwaEarned+=final; }
    if(j.type==JobType.Dahab){ d.dahabJobs++; // p276 Dahab loop
      d.dahabEarned+=final; }
    if(j.type==JobType.SaintCatherine){ d.cathJobs++; // p278 Saint Catherine loop
      d.cathEarned+=final; }
    if(j.type==JobType.Fayoum){ d.fayJobs++; // p279 Fayoum loop
      d.fayEarned+=final; }
    if(j.type==JobType.WhiteDesert){ d.wdJobs++; // p280 White Desert loop
      d.wdEarned+=final; }
    // customer review: stars from punctuality + care, in their own words
    int stars=5;
    if(j.late) stars-=2;
    if((j.fragile||passenger)&&j.careScore<0.5f) stars-=2;
    else if((j.fragile||passenger)&&j.careScore<0.8f) stars-=1;
    if(j.fragileDamaged) stars-=1;
    j.reviewStars=Mathf.Clamp(stars,1,5);
    j.reviewText=ReviewLine(j);
    float ratingDelta=(j.reviewStars-3)*0.02f;
    d.rating=Mathf.Clamp(d.rating+(j.vip?ratingDelta*2f:ratingDelta),3.5f,5f);
    SaveSystem.Save();
    if(!regulars.Contains(j.customerName)){ regulars.Add(j.customerName);
      if(regulars.Count>6) regulars.RemoveAt(0); }
    OnCompleted?.Invoke(j);
    OnCustomerReview?.Invoke(j,j.reviewStars,j.reviewText);
    Active=null;
    if(j.isChain) ChainCount=j.chainIndex;
    MaybeSpawnChain(j);
    // after OnCompleted so it isn't overwritten by the completion toast
    if(streakBonus>0) Say($"🔥 {Streak} طلبات ورا بعض في المعاد! بونص سلسلة +{streakBonus} ج.م");
    if(j.dailyBonusPaid>0) Say($"🌅 أول طلب في اليوم! بونص بداية الوردية +{j.dailyBonusPaid} ج.م");
    offerTimer=Mathf.Min(offerTimer,1.5f); // keep the loop tight
  }

  // ---- chain orders (phase 12) ----------------------------------------------
  // After a delivery, a nearby pickup often chains straight into the next
  // job: short unpaid leg, +10% per chain link, keeps the loop flowing.
  public Job SpawnChainOffer(Vector3 near,int chainIndex){
    suppressOfferEvent=true; var j=GenerateOffer(); suppressOfferEvent=false;
    Offers.Remove(j);
    float a=UnityEngine.Random.Range(0f,Mathf.PI*2f);
    float r=UnityEngine.Random.Range(35f,110f);
    j.pickup=SnapToStreet(near+new Vector3(Mathf.Cos(a)*r,0f,Mathf.Sin(a)*r));
    j.pickupName=PickupName(j.type);
    j.pickupKm=Vector3.Distance(near,j.pickup)/1000f;
    j.isChain=true; j.chainIndex=chainIndex; j.offerAge=0f;
    if(j.surgeMul>1f&&(!SurgeActive||FlatDist(j.pickup,SurgeCenter)>SurgeRadius)){
      j.pay=EconomySystem.RoundCash(j.pay/j.surgeMul); // surge was for the old pickup
      j.note=j.note.Replace($"⚡ طلب عالي ×{j.surgeMul:0.0} — ",""); j.surgeMul=1f; }
    j.pay=EconomySystem.RoundCash(j.pay*(1f+0.05f*Mathf.Min(chainIndex,5)));
    j.timeLimit=j.timeLeft=Mathf.Clamp( // clock was sized for the old pickup leg
      (50f+(j.pickupKm+j.distanceKm)*1000f/9f*1.28f)*TimerMul(j.type),80f,900f);
    j.note=$"🔗 طلب متسلسل ×{chainIndex} — الاستلام قريب منك! "+j.note;
    Offers.Insert(0,j); PendingChain=j; OnOffer?.Invoke(j); return j; }
  void MaybeSpawnChain(Job done){
    float chance=done.careScore>=0.9f?0.7f:0.55f; // good work gets recommended
    if(done.late||UnityEngine.Random.value>chance) return;
    var j=SpawnChainOffer(done.dropoff,ChainCount+1);
    Say($"🔗 طلب متسلسل قريب منك في {j.pickupName} — اقبله من الموبايل وكمل السلسلة!"); }

  // ---- customer rating dialogue (phase 12) ----------------------------------
  // Replying to the review once: thanks/apology/promise. A good reply nudges
  // rating up and can turn the customer into a regular; returns their words.
  public string ReplyToReview(Job j,int choice){ // 0 thanks 1 sorry 2 promise
    if(j==null||j.reviewReplied) return "";
    j.reviewReplied=true;
    var d=SaveSystem.Data;
    float gain=choice==1&&j.reviewStars<5?0.02f:0.01f;
    d.rating=Mathf.Clamp(d.rating+gain,3.5f,5f); SaveSystem.Save();
    if(!regulars.Contains(j.customerName)){ regulars.Add(j.customerName);
      if(regulars.Count>6) regulars.RemoveAt(0); }
    string line=choice switch{
      1=>j.reviewStars<5?"معلش يا كابتن، حصل خير. المرة الجاية أحسن إن شاء الله"
                        :"ولا يهمك، إنت عملت اللي عليك",
      2=>"تمام، هستناك المرة الجاية وأشوف الفرق",
      _=>"العفو يا كابتن، هطلبك تاني أكيد ❤️" };
    Say($"💬 {j.customerName}: {line}");
    return line; }

  // ---- customer dialogue ----------------------------------------------------
  static string AcceptLine(JobType t)=>t switch{
    JobType.Food=>"الأكل سخن يا كابتن، متتأخرش عليّا",
    JobType.Pharmacy=>"الدواء مهم، ربنا يخليك بسرعة",
    JobType.Passenger=>"أنا عند الموقف، لابس أزرق",
    JobType.VipPassenger=>"مستنيك عند المدخل، بهدوء لو سمحت",
    JobType.Catering=>"العزومة النهاردة، خلي بالك من العناوين",
    JobType.GasCylinder=>"الغاز خلص، العيال جعانة يا كابتن",
    JobType.Iftar=>"قبل المغرب يا كابتن، الصايمين مستنيين",
    JobType.SchoolRun=>"العيال عند البوابة، على مهلك بيهم",
    JobType.PetVet=>"القطة في البوكس، متخضهاش يا كابتن",
    JobType.Grocery=>"الطلبية جاهزة عند الكاشير",
    JobType.Errand=>"الحاجة عند المحل، هحاسبك لما ترجع",
    _=>"تمام يا كابتن، أنا مستنيك" };
  static string ReviewLine(Job j){
    bool passenger=j.type==JobType.Passenger||j.type==JobType.VipPassenger||j.type==JobType.SchoolRun;
    if(j.reviewStars>=5&&passenger)
      return new[]{"سواقة هادية ومريحة، تسلم يا كابتن","وصلت بدري ومن غير ما أحس بالمطبات"}[UnityEngine.Random.Range(0,2)];
    if(j.reviewStars>=5&&j.type==JobType.Food)
      return new[]{"الأكل وصل سخن زي ما هو، خمس نجوم!","أسرع توصيلة أكل جربتها، شكرًا"}[UnityEngine.Random.Range(0,2)];
    if(j.reviewStars<=2&&j.fragileDamaged)
      return "الحاجة وصلت متبهدلة، زعلت جدًا";
    string[] lines=j.reviewStars switch{
      5=>new[]{"أسرع كابتن في المنطقة، تسلم إيدك!","وصل قبل المعاد، والحاجة سليمة. خمس نجوم!","سواقة محترمة وذوق، هطلبك تاني"},
      4=>new[]{"كويس جدًا، تأخير بسيط بس","وصل تمام، شكرًا يا كابتن","خدمة حلوة، على مهلك شوية بس"},
      3=>new[]{"وصل، بس اتأخرت عليّا","مقبول، بس خلي بالك المرة الجاية","الحاجة وصلت، الطريق كان طويل"},
      2=>new[]{"اتأخرت كتير والحاجة اتبهدلت","مش مبسوط، السواقة كانت صعبة"},
      _=>new[]{"تجربة وحشة، مش هطلب تاني","الحاجة وصلت متبهدلة ومتأخرة"} };
    return lines[UnityEngine.Random.Range(0,lines.Length)]; }

  // ---- UI helpers (phone/HUD can adopt these; not required) ------------------
  public static string TypeLabel(JobType t)=>t switch{
    JobType.Food=>"أكل", JobType.Passenger=>"راكب", JobType.Parcel=>"طرد",
    JobType.Grocery=>"بقالة", JobType.Pharmacy=>"صيدلية", JobType.Document=>"ورق",
    JobType.Flower=>"ورد", JobType.FurnitureHelp=>"نقل عفش", JobType.GasCylinder=>"أنبوبة غاز",
    JobType.Water=>"مية", JobType.Catering=>"عزومة", JobType.VipPassenger=>"راكب VIP",
    JobType.Errand=>"مشوار", JobType.Iftar=>"إفطار صايم", JobType.SchoolRun=>"مشوار مدرسة",
    JobType.PetVet=>"بيطري", JobType.JumpStart=>"وصلة بطارية", JobType.PortCargo=>"شحن ميناء", JobType.Tourist=>"سياح أهرامات", JobType.Museum=>"آثار متحف", JobType.Airport=>"شنط مطار", JobType.Resort=>"طلبات منتجع", JobType.Seafood=>"سمك إسكندرية", JobType.Luxor=>"سياح الأقصر", JobType.Aswan=>"سياح أسوان", JobType.Siwa=>"سياح سيوة", JobType.Dahab=>"سياح دهب", JobType.SaintCatherine=>"سياح كاترين", JobType.Fayoum=>"سياح الفيوم", JobType.WhiteDesert=>"سياح البيضاء", _=>"طلب" };
  public static string IconFor(JobType t)=>t switch{
    JobType.Food=>"🍔", JobType.Passenger=>"🧍", JobType.Parcel=>"📦", JobType.Grocery=>"🛒",
    JobType.Pharmacy=>"💊", JobType.Document=>"✉️", JobType.Flower=>"🌹",
    JobType.FurnitureHelp=>"🛋️", JobType.GasCylinder=>"🔥", JobType.Water=>"💧",
    JobType.Catering=>"🎉", JobType.VipPassenger=>"⭐", JobType.Errand=>"🧾",
    JobType.Iftar=>"🌙", JobType.SchoolRun=>"🎒", JobType.PetVet=>"🐱",
    JobType.JumpStart=>"🔋", JobType.PortCargo=>"⚓", JobType.Tourist=>"🔺", JobType.Museum=>"🏛️", JobType.Airport=>"✈️", JobType.Resort=>"🏖️", JobType.Seafood=>"🦐", JobType.Luxor=>"🎈", JobType.Aswan=>"⛵", JobType.Siwa=>"🌴", JobType.Dahab=>"🤿", JobType.SaintCatherine=>"⛰️", JobType.Fayoum=>"🌊", JobType.WhiteDesert=>"🏜️", _=>"📦" };
  public static int EstimatedNet(Job j)=> // p221 fuel + food/repair reserve
    j.pay-EconomySystem.EstimatedFuelCost(j.pickupKm+j.distanceKm)
         -EconomySystem.OperatingReservePerJob;
  // phase 15C: one definition of "where am I going" for HUD guidance,
  // minimap marker and the 3D beam, so they can never disagree
  public static bool IsPickupStage(Job j)=>
    j!=null&&(j.stage==JobStage.ToPickup||j.stage==JobStage.WaitingPickup);
  public static Vector3 TargetOf(Job j)=>
    j==null?Vector3.zero:IsPickupStage(j)?j.pickup:j.dropoff;
  // value density for sorting/labelling offers: net EGP per total km
  public static float OfferNetPerKm(Job j)=>
    EstimatedNet(j)/Mathf.Max(0.1f,j.pickupKm+j.distanceKm);
  public static string FormatClock(float seconds){
    int s=Mathf.Max(0,Mathf.CeilToInt(seconds));
    return $"{s/60}:{s%60:00}"; }
  // ---- phase 17 guidance: ONE next-step sentence for the HUD banner ---
  // Icon + verb + place + distance + ETA, so the player never has to
  // decode the objective card mid-ride. Pickup ◉ amber, dropoff ★
  // green, waiting ◷ (glyphs verified in the UI font; emoji are not).
  // Returned unshaped; the HUD shapes it like every other label.
  public float WaitRemaining=>Active!=null
    &&Active.stage==JobStage.WaitingPickup?Mathf.Max(0f,waitTimer):0f;
  public static string StageIcon(Job j)=>j==null?""
    :j.stage==JobStage.WaitingPickup?"◷"
    :IsPickupStage(j)?"◉":"★";
  public static string TargetName(Job j)=>j==null?""
    :IsPickupStage(j)?j.pickupName:j.dropoffName;
  // Phase 22: guidance distance follows the street grid, not the crow
  // line. Targets snap to sidewalks beside 78m-grid roads, so the ride
  // is ~Manhattan with a small diagonal allowance on the final block;
  // crow-flight ETA under-promised by up to 40% on diagonal targets.
  public static float RoadDistance(Vector3 from,Vector3 to){
    float dx=Mathf.Abs(to.x-from.x), dz=Mathf.Abs(to.z-from.z);
    float man=dx+dz, crow=Mathf.Sqrt(dx*dx+dz*dz);
    return Mathf.Lerp(crow,man,0.82f); }
  public static string DistanceText(float distM)=>
    distM<1000f?$"{(distM<30f?distM:Mathf.Round(distM/5f)*5f):0} م"
               :$"{distM/1000f:0.00} كم"; // 5m steps past 30m: no flicker
  // ETA takes ROAD distance (RoadDistance) x1.08 traffic allowance,
  // and a 22 km/h city
  // cruise while stopped/slow so it is useful before moving and never
  // absurdly optimistic at speed.
  public static float EtaSeconds(float distM,float speedKmh){
    float useKmh=speedKmh<8f?22f:Mathf.Clamp(speedKmh,8f,60f);
    return distM*1.08f/(useKmh/3.6f); }
  public static string EtaText(float distM,float speedKmh){
    // 5s steps: a per-second ETA reads as flicker, not information
    int sec=Mathf.RoundToInt(EtaSeconds(distM,speedKmh)/5f)*5;
    return sec<60?$"~{sec} ث":$"~{sec/60}:{sec%60:00} د"; }
  public static string GuidanceText(Job j,float distM,float speedKmh,
                                    float waitLeft){
    if(j==null) return "";
    if(j.stage==JobStage.WaitingPickup)
      return distM>14f
        ?$"◷ ارجع لـ {j.pickupName} • {DistanceText(distM)}"
        :$"◷ بيجهز في {j.pickupName}… باقي {Mathf.CeilToInt(waitLeft)} ث";
    string verb=IsPickupStage(j)?$"◉ استلم من {j.pickupName}"
      :j.StopsTotal>1
        ?$"★ محطة {j.stopIndex+1}/{j.StopsTotal} {j.dropoffName}"+
         (j.stopIndex<j.StopsTotal-1
           ?$" • باقي {j.StopsTotal-1-j.stopIndex}":" • الأخيرة!")
        :$"★ وصّل لـ {j.customerName} - {j.dropoffName}";
    if(distM<18f) return verb+" • وصلت! هدّي واقف عند العلامة";
    if(distM<45f) return verb+$" • قرّبت، {DistanceText(distM)}، هدّي";
    return verb+$" • {DistanceText(distM)} • وصول {EtaText(distM,speedKmh)}";
  }
 }
}
