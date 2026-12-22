using System; using System.Collections.Generic; using System.IO; using UnityEngine;
namespace OjolEgypt.Core {
 [Serializable] public class PlayerData {
  public int money=250; public int gems=0; public float rating=5f; public int level=1; public int xp=0;
  public int jobsDone=0; public float fuel=100f; public float stamina=100f; public float bikeHealth=100f;
  public int bikeTier=0; public int houseTier=0; public int outfit=0; public string riderName="كابتن";
  public int bikeClass=1; public int ownedBikes=3; // p230 garage: bit0 old, bit1 delivery, bit2 sport
  // p231 home edit: owned furniture bitmask + placed layout "id:x:z:rot;..."
  // (empty layout = starter set), wall/floor paint index + owned paint masks.
  public int homeOwned=0; public string homeLayout="";
  public int homeWall=0, homeFloor=0, homeWallOwned=1, homeFloorOwned=1;
  public float dayTime=8f; public int day=1;
  // Phase5 stats (defaults keep old saves valid; JsonUtility leaves missing fields at these)
  public List<string> achievements=new List<string>();
  public float distanceKm=0f, rainKm=0f, topSpeedKmh=0f;
  public int fines=0, mealsEaten=0, sleeps=0;
  public int unpaidFines=0; // p227 tickets owed, paid at قسم الشرطة
  public List<string> challengeRecords=new List<string>(); // p228 "id|medal|best"
  // Phase7 settings/tutorial (defaults keep old saves valid)
  public bool tutorialDone=false;
  public float musicVolume=0.8f, sfxVolume=0.9f, sensitivity=1f; public bool muted=false; // p207 // sensitivity 0.3..2.5
  public int graphicsQuality=1; // 0 Low, 1 Medium, 2 High (PerformanceManager)
  // Phase9 accessibility + events (defaults keep old saves valid)
  public float uiScale=1f; public bool colorblindSafe=false, reduceFlashing=false, bigText=false;
  // p225 accessibility depth
  public bool reduceShake=false, soundSubtitles=false, leftHand=false, autoAccelerate=false;
  public float steeringAssist=0f; // 0..1 gentle pull toward job target
  public int eventWins=0, lanternsLit=0;
  public int footballWins=0, footballGoals=0, footballPens=0; // p254 shaabi pitch
  // p255 own koshary business: owned, menu prices, staff, upgrades, daily P/L
  public bool bizOwned=false; public int bizPrice0=35,bizPrice1=50,bizPrice2=65,bizPrice3=20;
  public int bizStaff=2,bizUpSeat=0,bizUpKitchen=0,bizUpSign=0,bizUpDelivery=0;
  public int bizSettledDay=0,bizLastSales=0,bizLastProfit=0,bizTotalProfit=0,bizCustomers=0;
  public float bizRep=3f;
  public int portJobs=0, portEarned=0; // p257 port cargo contracts
  public int cargoContracts=0, cargoEarned=0; // p258 forklift/truck contracts
  public int camelRides=0, photoJobs=0, pyramidEarned=0, souvenirs=0; // p259 pyramids
  public int museumVisits=0, museumTours=0, museumEscorts=0, museumEarned=0; // p260 museum
  public int airportJobs=0, luggageJobs=0, passengerEscorts=0, airportEarned=0; // p261 airport
  public int flights=0, flightRings=0, flightEarned=0, bestTourSec=0; // p262 pilot aerial tour
  public bool busOwned=false; public int busRentedDay=-1; public float busFuel=80f; public int busLoops=0, busEarned=0, busPassengers=0; // p256 microbus route
  public bool tukOwned=false; public int tukRentedDay=-1; public float tukFuel=80f; public int tukTrips=0, tukEarned=0; // p253 drivable tuk-tuk
  public int discoveredDistricts=3; public int taxiTrips=0, taxiSpent=0; // p263 city map fast travel
  // p265 ghost rivals weekly league
  public int leagueWeek=0, leaguePoints=0, leagueRaces=0, leagueWins=0;
  public int leagueTitles=0, leagueEarned=0, leagueBestPos=0;
  public string leagueRivalPoints="0,0,0";
  // p266 own delivery company: HQ, hired riders bitmask, upgrades, P/L
  public bool coOwned=false; public int coRiders=0;
  public int coUpFleet=0,coUpOffice=0,coUpAds=0;
  public int coOrders=0,coEarned=0,coDayRevenue=0;
  public int coSettledDay=0,coLastRevenue=0,coLastProfit=0,coProfitTotal=0;
  public float coRep=3f;
  // p267 buyable villa in the new district: owned, moved in from the
  // apartment, 3 upgrade tracks (garden/pool/interior), party + delivery stats
  public bool villaOwned=false, villaMoved=false;
  public int villaUpGarden=0,villaUpPool=0,villaUpInterior=0;
  public int villaParties=0,villaGuests=0,villaDeliveries=0,villaSleeps=0;
  // p268 street wedding by the villa: zaffa escorts done, DJ best
  // score + plays, photos taken, catering jobs done, wedding earnings
  public int wedZaffaDone=0,wedDjBest=0,wedDjPlays=0;
  public int wedPhotos=0,wedCatering=0,wedEarned=0;
  // p269 Ramadan night festival: cannon shots, mesaharati rounds,
  // special jobs, taraweeh, fanous bought, festival earnings
  public int ramCannon=0,ramMesaharati=0,ramJobs=0;
  public int ramTaraweeh=0,ramFanous=0,ramEarned=0;
  // p270 corniche New Year concert: countdowns, concerts, jobs,
  // photos, party hats, festival earnings
  public int nyCountdown=0,nyConcerts=0,nyJobs=0;
  public int nyPhotos=0,nyHats=0,nyEarned=0;
  // p271 Red Sea beach resort: swims, jet-ski rides, seafood meals,
  // tourist photos, resort jobs delivered, resort earnings
  public int resortSwims=0,resortJetski=0,resortSeafood=0;
  public int resortPhotos=0,resortJobs=0,resortEarned=0;
  // p272 Alexandria: tram rides, library books, seafood meals,
  // citadel photos, seafood jobs delivered, Alexandria earnings
  public int alexTram=0,alexLibrary=0,alexSeafood=0;
  public int alexPhotos=0,alexJobs=0,alexEarned=0;
  // p273 Luxor: balloon rides, carriage loops, temple photos,
  // bazaar souvenirs, tourist jobs delivered, Luxor earnings
  public int luxBalloon=0,luxCarriage=0,luxPhotos=0;
  public int luxSouvenir=0,luxJobs=0,luxEarned=0;
  // p274 Aswan: felucca rides, crocodile visits, spice buys,
  // village photos, tourist jobs delivered, Aswan earnings
  public int aswFelucca=0,aswCroc=0,aswSpice=0;
  public int aswPhotos=0,aswJobs=0,aswEarned=0;
  // p275 Siwa: safari rides, salt-lake swims, spring visits,
  // date buys, Shali photos, tourist jobs, Siwa earnings
  public int siwaSafari=0,siwaSwim=0,siwaSpring=0;
  public int siwaDates=0,siwaPhotos=0,siwaJobs=0,siwaEarned=0;
  // p276 Dahab: Blue Hole dives, snorkels, cafe juices,
  // boardwalk photos, tourist jobs, Dahab earnings
  public int dahabDive=0,dahabSnorkel=0,dahabCafe=0;
  public int dahabPhotos=0,dahabJobs=0,dahabEarned=0;
  // p278 Saint Catherine: sunrise climbs, camel rides, star-camp
  // nights, Bedouin teas, monastery photos, tourist jobs, earnings
  public int cathClimb=0,cathCamel=0,cathCamp=0;
  public int cathTea=0,cathPhotos=0,cathJobs=0,cathEarned=0;
  // p279 Fayoum: boat rides, sandboard runs, pots sold, teas,
  // waterfall photos, tourist jobs, earnings
  public int fayBoat=0,fayBoard=0,fayPot=0;
  public int fayTea=0,fayPhotos=0,fayJobs=0,fayEarned=0;
  // p280 White Desert: safaris, camp nights, crystals sold, teas,
  // mushroom photos, tourist jobs, earnings
  public int wdSafari=0,wdCamp=0,wdCrystal=0;
  public int wdTea=0,wdPhotos=0,wdJobs=0,wdEarned=0;
  // p281 Egypt Passport: 32 stamp bits as 0/1 string, photo
  // stamps, passport earnings, tours finished, milestone mask
  public string passStamps=""; public int passPhotos=0,passEarned=0;
  public int passTourDone=0,passMilestones=0;
  public int language=0; // p226 0 Arabic RTL, 1 English LTR (PlayerPrefs ojol.lang is authority)
 }
 public static class SaveSystem {
  public static PlayerData Data = new PlayerData();
  // Phase9: 3 save slots + cloud-ready JSON export/import. Active slot in
  // PlayerPrefs; slot 1 keeps the legacy filename so old saves just work.
  public static int ActiveSlot{ get=>Mathf.Clamp(PlayerPrefs.GetInt("ojol.slot",1),1,3);
   set{ PlayerPrefs.SetInt("ojol.slot",Mathf.Clamp(value,1,3)); PlayerPrefs.Save(); } }
  static string SlotPath(int slot)=>Path.Combine(Application.persistentDataPath,
   slot<=1?"ojol-egypt-save.json":$"ojol-egypt-save{slot}.json");
  static string PathFile => SlotPath(ActiveSlot);
  public static bool SlotExists(int slot)=>File.Exists(SlotPath(slot));
  public static string SlotSummary(int slot){ try{ if(!SlotExists(slot)) return "فاضية";
    var d=JsonUtility.FromJson<PlayerData>(File.ReadAllText(SlotPath(slot)));
    return d==null?"فاضية":$"يوم {d.day} • مستوى {d.level} • {d.money} ج.م • {d.jobsDone} طلب";
   }catch{ return "تالفة"; } }
  public static void SwitchSlot(int slot){ Save(); ActiveSlot=slot; loaded=false; Load(); }
  public static string ExportJson()=>JsonUtility.ToJson(Data,true); // cloud-ready payload
  public static bool ImportJson(string json){ try{
    // p222: "{}"/"null"/random clipboard text used to "succeed" and
    // wipe progress to defaults; require a real save-shaped payload.
    if(string.IsNullOrWhiteSpace(json)||!json.Contains("\"money\"")
       ||!json.Contains("\"level\"")) return false;
    var d=JsonUtility.FromJson<PlayerData>(json);
    if(d==null) return false; Data=d; Sanitize(); Save(); return true; }catch{ return false; } }
  public static void Save(){ // atomic: write temp then swap, so a crash/kill mid-write can't corrupt the save
   try{ string tmp=PathFile+".tmp"; File.WriteAllText(tmp, JsonUtility.ToJson(Data,true));
    if(File.Exists(PathFile)) File.Replace(tmp,PathFile,null); else File.Move(tmp,PathFile);
   }catch(Exception e){ Debug.LogWarning(e); } }
  static bool loaded;
  public static void Load(){ try{ if(File.Exists(PathFile)) Data=JsonUtility.FromJson<PlayerData>(File.ReadAllText(PathFile)) ?? new PlayerData(); }catch{ Data=new PlayerData(); }
   loaded=true; Sanitize(); }
  // Start() order vs GameManager (which Loads) is undefined: UI/settings call this
  // so they never read pre-load defaults or re-load over live progress.
  public static void EnsureLoaded(){ if(!loaded) Load(); }
  // Clamp/repair anything a corrupt, hand-edited or old-version save could contain.
  static void Sanitize(){ var d=Data; if(d==null){ Data=new PlayerData(); return; }
   // p222 caps: hand-edited saves with int.MaxValue money/level broke
   // UI formatting and XP loops; clamp to generous-but-sane ceilings.
   d.money=Mathf.Clamp(d.money,0,9999999); d.gems=Mathf.Clamp(d.gems,0,999999);
   d.rating=float.IsNaN(d.rating)?5f:Mathf.Clamp(d.rating,0f,5f);
   d.level=Mathf.Clamp(d.level,1,999); d.xp=Mathf.Clamp(d.xp,0,999999);
   d.jobsDone=Mathf.Clamp(d.jobsDone,0,9999999);
   d.fuel=Clamp100(d.fuel); d.stamina=Clamp100(d.stamina); d.bikeHealth=Clamp100(d.bikeHealth);
   d.bikeTier=Mathf.Clamp(d.bikeTier,0,4); d.houseTier=Mathf.Clamp(d.houseTier,0,3); d.outfit=Mathf.Clamp(d.outfit,0,5);
   d.bikeClass=Mathf.Clamp(d.bikeClass,0,2); d.ownedBikes=(d.ownedBikes&7)|3; // p230 old+delivery always owned
   if((d.ownedBikes&(1<<d.bikeClass))==0) d.bikeClass=1;
   d.homeOwned&=0xFF; // p231 8 furniture pieces
   d.homeWall=Mathf.Clamp(d.homeWall,0,4); d.homeFloor=Mathf.Clamp(d.homeFloor,0,4);
   d.homeWallOwned=(d.homeWallOwned&0x1F)|1; d.homeFloorOwned=(d.homeFloorOwned&0x1F)|1;
   if((d.homeWallOwned&(1<<d.homeWall))==0) d.homeWall=0;
   if((d.homeFloorOwned&(1<<d.homeFloor))==0) d.homeFloor=0;
   if(d.homeLayout==null) d.homeLayout="";
   if(d.homeLayout.Length>400) d.homeLayout=d.homeLayout.Substring(0,400);
   if(string.IsNullOrWhiteSpace(d.riderName)) d.riderName="كابتن";
   d.riderName=d.riderName.Trim();
   if(d.riderName.Length>24) d.riderName=d.riderName.Substring(0,24); // p222 UI overflow
   d.dayTime=float.IsNaN(d.dayTime)?8f:Mathf.Repeat(d.dayTime,24f); d.day=Mathf.Max(1,d.day);
   d.distanceKm=NonNeg(d.distanceKm); d.rainKm=NonNeg(d.rainKm); d.topSpeedKmh=NonNeg(d.topSpeedKmh);
   d.fines=Mathf.Max(0,d.fines); d.unpaidFines=Mathf.Clamp(d.unpaidFines,0,600); d.mealsEaten=Mathf.Max(0,d.mealsEaten); d.sleeps=Mathf.Max(0,d.sleeps);
   d.musicVolume=float.IsNaN(d.musicVolume)?0.8f:Mathf.Clamp01(d.musicVolume);
   d.sfxVolume=float.IsNaN(d.sfxVolume)?0.9f:Mathf.Clamp01(d.sfxVolume);
   d.sensitivity=float.IsNaN(d.sensitivity)?1f:Mathf.Clamp(d.sensitivity,0.3f,2.5f);
   d.graphicsQuality=Mathf.Clamp(d.graphicsQuality,0,2);
   d.uiScale=float.IsNaN(d.uiScale)?1f:Mathf.Clamp(d.uiScale,0.85f,1.4f);
   d.steeringAssist=float.IsNaN(d.steeringAssist)?0f:Mathf.Clamp01(d.steeringAssist);
   d.language=Mathf.Clamp(d.language,0,1);
   if(d.passStamps==null)d.passStamps="";
   if(d.passStamps.Length>32)d.passStamps=d.passStamps.Substring(0,32);
   d.passPhotos=Mathf.Max(0,d.passPhotos); d.passEarned=Mathf.Max(0,d.passEarned);
   d.passTourDone=Mathf.Max(0,d.passTourDone); d.passMilestones&=0xF;
   d.discoveredDistricts=(d.discoveredDistricts&0xFFFF)|3; // p280 sixteenth district // p263 home districts always known
   d.taxiTrips=Mathf.Max(0,d.taxiTrips); d.taxiSpent=Mathf.Max(0,d.taxiSpent);
   d.leagueWeek=Mathf.Max(0,d.leagueWeek); d.leaguePoints=Mathf.Max(0,d.leaguePoints);
   d.leagueRaces=Mathf.Max(0,d.leagueRaces); d.leagueWins=Mathf.Max(0,d.leagueWins);
   d.leagueTitles=Mathf.Max(0,d.leagueTitles); d.leagueEarned=Mathf.Max(0,d.leagueEarned);
   d.leagueBestPos=Mathf.Clamp(d.leagueBestPos,0,4);
   if(string.IsNullOrEmpty(d.leagueRivalPoints)
      ||d.leagueRivalPoints.Split(',').Length!=3) d.leagueRivalPoints="0,0,0";
   d.coRiders&=7;
   d.coUpFleet=Mathf.Clamp(d.coUpFleet,0,3);
   d.coUpOffice=Mathf.Clamp(d.coUpOffice,0,3);
   d.coUpAds=Mathf.Clamp(d.coUpAds,0,3);
   d.coOrders=Mathf.Max(0,d.coOrders); d.coEarned=Mathf.Max(0,d.coEarned);
   d.coDayRevenue=Mathf.Max(0,d.coDayRevenue);
   d.coSettledDay=Mathf.Max(0,d.coSettledDay);
   d.coRep=float.IsNaN(d.coRep)?3f:Mathf.Clamp(d.coRep,1f,5f);
   d.villaUpGarden=Mathf.Clamp(d.villaUpGarden,0,3);
   d.villaUpPool=Mathf.Clamp(d.villaUpPool,0,3);
   d.villaUpInterior=Mathf.Clamp(d.villaUpInterior,0,3);
   if(d.villaMoved)d.villaOwned=true;
   d.villaParties=Mathf.Max(0,d.villaParties);
   d.villaGuests=Mathf.Max(0,d.villaGuests);
   d.villaDeliveries=Mathf.Max(0,d.villaDeliveries);
   d.villaSleeps=Mathf.Max(0,d.villaSleeps);
   d.wedZaffaDone=Mathf.Max(0,d.wedZaffaDone);
   d.wedDjBest=Mathf.Max(0,d.wedDjBest);
   d.wedDjPlays=Mathf.Max(0,d.wedDjPlays);
   d.wedPhotos=Mathf.Max(0,d.wedPhotos);
   d.wedCatering=Mathf.Max(0,d.wedCatering);
   d.wedEarned=Mathf.Max(0,d.wedEarned);
   d.ramCannon=Mathf.Max(0,d.ramCannon);
   d.ramMesaharati=Mathf.Max(0,d.ramMesaharati);
   d.ramJobs=Mathf.Max(0,d.ramJobs);
   d.nyCountdown=Mathf.Max(0,d.nyCountdown);
   d.nyConcerts=Mathf.Max(0,d.nyConcerts);
   d.nyJobs=Mathf.Max(0,d.nyJobs);
   d.nyPhotos=Mathf.Max(0,d.nyPhotos);
   d.nyHats=Mathf.Max(0,d.nyHats);
   d.nyEarned=Mathf.Max(0,d.nyEarned);
   d.resortSwims=Mathf.Max(0,d.resortSwims);
   d.resortJetski=Mathf.Max(0,d.resortJetski);
   d.resortSeafood=Mathf.Max(0,d.resortSeafood);
   d.resortPhotos=Mathf.Max(0,d.resortPhotos);
   d.resortJobs=Mathf.Max(0,d.resortJobs);
   d.resortEarned=Mathf.Max(0,d.resortEarned);
   d.alexTram=Mathf.Max(0,d.alexTram);
   d.alexLibrary=Mathf.Max(0,d.alexLibrary);
   d.alexSeafood=Mathf.Max(0,d.alexSeafood);
   d.alexPhotos=Mathf.Max(0,d.alexPhotos);
   d.alexJobs=Mathf.Max(0,d.alexJobs);
   d.alexEarned=Mathf.Max(0,d.alexEarned);
   d.luxBalloon=Mathf.Max(0,d.luxBalloon);
   d.luxCarriage=Mathf.Max(0,d.luxCarriage);
   d.luxPhotos=Mathf.Max(0,d.luxPhotos);
   d.luxSouvenir=Mathf.Max(0,d.luxSouvenir);
   d.luxJobs=Mathf.Max(0,d.luxJobs);
   d.luxEarned=Mathf.Max(0,d.luxEarned);
   d.aswFelucca=Mathf.Max(0,d.aswFelucca);
   d.aswCroc=Mathf.Max(0,d.aswCroc);
   d.aswSpice=Mathf.Max(0,d.aswSpice);
   d.aswPhotos=Mathf.Max(0,d.aswPhotos);
   d.aswJobs=Mathf.Max(0,d.aswJobs);
   d.aswEarned=Mathf.Max(0,d.aswEarned);
   d.siwaSafari=Mathf.Max(0,d.siwaSafari);
   d.siwaSwim=Mathf.Max(0,d.siwaSwim);
   d.siwaSpring=Mathf.Max(0,d.siwaSpring);
   d.siwaDates=Mathf.Max(0,d.siwaDates);
   d.siwaPhotos=Mathf.Max(0,d.siwaPhotos);
   d.siwaJobs=Mathf.Max(0,d.siwaJobs);
   d.siwaEarned=Mathf.Max(0,d.siwaEarned);
   d.dahabDive=Mathf.Max(0,d.dahabDive);
   d.dahabSnorkel=Mathf.Max(0,d.dahabSnorkel);
   d.dahabCafe=Mathf.Max(0,d.dahabCafe);
   d.dahabPhotos=Mathf.Max(0,d.dahabPhotos);
   d.dahabJobs=Mathf.Max(0,d.dahabJobs);
   d.dahabEarned=Mathf.Max(0,d.dahabEarned);
   d.cathClimb=Mathf.Max(0,d.cathClimb);
   d.cathCamel=Mathf.Max(0,d.cathCamel);
   d.cathCamp=Mathf.Max(0,d.cathCamp);
   d.cathTea=Mathf.Max(0,d.cathTea);
   d.cathPhotos=Mathf.Max(0,d.cathPhotos);
   d.cathJobs=Mathf.Max(0,d.cathJobs);
   d.cathEarned=Mathf.Max(0,d.cathEarned);
   d.fayBoat=Mathf.Max(0,d.fayBoat);
   d.fayBoard=Mathf.Max(0,d.fayBoard);
   d.fayPot=Mathf.Max(0,d.fayPot);
   d.fayTea=Mathf.Max(0,d.fayTea);
   d.fayPhotos=Mathf.Max(0,d.fayPhotos);
   d.fayJobs=Mathf.Max(0,d.fayJobs);
   d.fayEarned=Mathf.Max(0,d.fayEarned);
   d.wdSafari=Mathf.Max(0,d.wdSafari);
   d.wdCamp=Mathf.Max(0,d.wdCamp);
   d.wdCrystal=Mathf.Max(0,d.wdCrystal);
   d.wdTea=Mathf.Max(0,d.wdTea);
   d.wdPhotos=Mathf.Max(0,d.wdPhotos);
   d.wdJobs=Mathf.Max(0,d.wdJobs);
   d.wdEarned=Mathf.Max(0,d.wdEarned);
   d.ramTaraweeh=Mathf.Max(0,d.ramTaraweeh);
   d.ramFanous=Mathf.Max(0,d.ramFanous);
   d.ramEarned=Mathf.Max(0,d.ramEarned);
   d.bizPrice0=Mathf.Clamp(d.bizPrice0,10,150); d.bizPrice1=Mathf.Clamp(d.bizPrice1,10,150);
   d.bizPrice2=Mathf.Clamp(d.bizPrice2,10,150); d.bizPrice3=Mathf.Clamp(d.bizPrice3,10,150);
   d.bizStaff=Mathf.Clamp(d.bizStaff,1,6);
   d.bizUpSeat=Mathf.Clamp(d.bizUpSeat,0,3); d.bizUpKitchen=Mathf.Clamp(d.bizUpKitchen,0,3);
   d.bizUpSign=Mathf.Clamp(d.bizUpSign,0,3); d.bizUpDelivery=Mathf.Clamp(d.bizUpDelivery,0,3);
   d.bizRep=float.IsNaN(d.bizRep)?3f:Mathf.Clamp(d.bizRep,1f,5f);
   d.bizCustomers=Mathf.Max(0,d.bizCustomers); d.bizSettledDay=Mathf.Max(0,d.bizSettledDay);
   d.flights=Mathf.Max(0,d.flights); d.flightRings=Mathf.Max(0,d.flightRings);
   d.flightEarned=Mathf.Max(0,d.flightEarned); d.bestTourSec=Mathf.Max(0,d.bestTourSec);
   d.airportJobs=Mathf.Max(0,d.airportJobs); d.luggageJobs=Mathf.Max(0,d.luggageJobs);
   d.passengerEscorts=Mathf.Max(0,d.passengerEscorts); d.airportEarned=Mathf.Max(0,d.airportEarned);
   d.museumVisits=Mathf.Max(0,d.museumVisits); d.museumTours=Mathf.Max(0,d.museumTours);
   d.museumEscorts=Mathf.Max(0,d.museumEscorts); d.museumEarned=Mathf.Max(0,d.museumEarned);
   d.camelRides=Mathf.Max(0,d.camelRides); d.photoJobs=Mathf.Max(0,d.photoJobs);
   d.pyramidEarned=Mathf.Max(0,d.pyramidEarned); d.souvenirs=Mathf.Max(0,d.souvenirs);
   d.footballWins=Mathf.Max(0,d.footballWins); d.footballGoals=Mathf.Max(0,d.footballGoals); d.footballPens=Mathf.Max(0,d.footballPens);
   d.eventWins=Mathf.Max(0,d.eventWins); d.lanternsLit=Mathf.Max(0,d.lanternsLit);
   if(d.challengeRecords==null) d.challengeRecords=new List<string>();
   d.challengeRecords.RemoveAll(r=>string.IsNullOrEmpty(r)||r.Split('|').Length!=3);
   if(d.achievements==null) d.achievements=new List<string>();
   d.achievements.RemoveAll(a=>string.IsNullOrEmpty(a));
   for(int i=d.achievements.Count-1;i>=0;i--) if(d.achievements.IndexOf(d.achievements[i])<i) d.achievements.RemoveAt(i); }
  static float Clamp100(float v)=>float.IsNaN(v)?100f:Mathf.Clamp(v,0f,100f);
  static float NonNeg(float v)=>float.IsNaN(v)||v<0f?0f:v;
  public static void Reset(){ Data=new PlayerData(); Save(); }
 }
}
