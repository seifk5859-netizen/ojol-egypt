using UnityEngine; using OjolEgypt.Core;
namespace OjolEgypt.Economy {
 // Anti-grind economy, phase221 HUGE LEAP 27 audit. The old stack (urgency
 // +60%, dinner x1.5, type x2.1, surge x2.15, event on EVERY job, chain
 // +50%, early+tip, daily quests ~600/game-day, duplicated story rewards)
 // bought every bike+house tier in ~28 typical jobs: money meant nothing.
 // Re-simulated hours of play (docs/ECONOMY_AUDIT.md): offer mean ~86 EGP
 // off-peak / ~113 iftar rush, typical final ~127/job, casual late/careless
 // ~58/job but always net-positive (GuaranteedFinalPay floor below).
 // First bike ~4-6 jobs, first house ~8-14, all tiers ~94 typical /
 // ~150 casual jobs, level 2 ~3-4, level 3 (VIP/long) ~7-9, level 5 ~20-27.
 // Fuel/food/repair stay background costs (~8-12% of gross), never traps.
 public static class EconomySystem {
  public static event System.Action OnMoneyChanged;
  public static event System.Action<int,int> OnLevelUp; // p213 celebration (newLevel,reward)
  public static int Money => SaveSystem.Data.money;

  // ---- cash -------------------------------------------------------------
  public static void Earn(int amount,string why){
   if(amount<=0) return;
   SaveSystem.Data.money+=amount; SaveSystem.Save(); OnMoneyChanged?.Invoke();
   Debug.Log($"+{amount} EGP {why}");
  }
  public static bool Spend(int amount){
   if(amount<0) return false;
   if(SaveSystem.Data.money<amount) return false;
   if(amount==0) return true; // free minor service: no save/event churn
   SaveSystem.Data.money-=amount; SaveSystem.Save(); OnMoneyChanged?.Invoke(); return true;
  }
  // Cash in Egypt rounds to 5s; every price/payout the player sees uses this.
  public static int RoundCash(float v)=>Mathf.Max(0,Mathf.RoundToInt(v/5f)*5);

  // ---- job pay ----------------------------------------------------------
  // Base fare covers the unpaid ride to pickup; per-km covers the delivery
  // leg. Phase 14 re-simulated (20k offers/hour band): 36 + 46/km keeps the
  // same mean pay (~84 off-peak, ~127 dinner) as 40 + 34/km but stops short
  // jobs dominating per-minute earnings and pays long/VIP legs properly.
  public const float BaseFare=32f, PerKm=42f, MinJobPay=45f;
  public const int DailyFirstBonus=25; // first completed job each day
  // Time-of-day demand: lunch/dinner rush + night-shift premium. Matches
  // DayCycle.DemandMultiplier's windows (that one scales offer rate in
  // JobSystem; this one scales pay, deliberately a bit gentler than 1.6x so
  // rush + urgency + type bonus cannot stack into a broken payout).
  public static float RushMultiplier(float hour)=>
    hour>=19f&&hour<=23f ? 1.35f :   // dinner rush
    hour>=12f&&hour<=15f ? 1.25f :   // lunch rush
    hour>=23f||hour<5f   ? 1.15f :   // night shift
    1f;
  public static bool IsRushHour(float hour)=>(hour>=12f&&hour<=15f)||(hour>=19f&&hour<=23f);
  public static bool IsNightShift(float hour)=>hour>=23f||hour<5f;
  // distanceKm = pickup->dropoff leg; urgency 0..1; tipBonus = flat EGP the
  // caller already decided (regular-customer / promised-tip events).
  // Type/event multipliers are applied by JobSystem on top of this.
  public static int JobPay(float distanceKm,float urgency,int tipBonus){
   float pay=(BaseFare+Mathf.Max(0f,distanceKm)*PerKm)
             *(1f+Mathf.Clamp01(urgency)*0.3f)
             *RushMultiplier(SaveSystem.Data.dayTime)
             +tipBonus;
   return Mathf.Max(RoundCash(MinJobPay),RoundCash(pay));
  }

  // ---- fuel / repair / food ---------------------------------------------
  public const float FuelDrainPerSecond=0.14f; // at full throttle (was 0.35)
  public static float FuelPricePerUnit => 1.5f; // EGP per unit, tank = 100 (full refill 150)
  public static int FuelRefillCost(float currentFuel)=>
    RoundCash(Mathf.Max(0f,100f-currentFuel)*FuelPricePerUnit);
  // Honest net-profit estimate for the phone UI: assumes ~11 m/s average and
  // ~55% throttle duty cycle => ~7 units (~10.5 EGP) per km at the drain above.
  public static float FuelUnitsPerKm => FuelDrainPerSecond*(1000f/11f)*0.55f;
  public static int EstimatedFuelCost(float distanceKm)=>
    Mathf.RoundToInt(Mathf.Max(0f,distanceKm)*FuelUnitsPerKm*FuelPricePerUnit);
  public const int FoodCost=50;                // one koshary = full stamina
  // Damage 0..100. Scrapes under 5 are free, a wrecked bike caps at 75 EGP
  // (about half a typical job; workshop halves it) so repair never traps.
  public static int RepairCost(float damage)=>
    damage<5f ? 0 : Mathf.Min(75,RoundCash(damage*0.75f));
  // p221: phone net reserves this per job for food/repair/fines amortised,
  // and completion pay can never fall below fuel+reserve+MinimumNetProfit,
  // even late with careScore 0 -- a finished job always makes money.
  public const int OperatingReservePerJob=8, MinimumNetProfit=30;
  public static int GuaranteedFinalPay(int final,float totalKm)=>
    Mathf.Max(final,EstimatedFuelCost(totalKm)+OperatingReservePerJob+MinimumNetProfit);

  // ---- stamina drain (consumed by PlayerController) ----------------------
  // Riding 40 km/h: 0.044/s -> ~35 min before the floor. Running on foot
  // drains faster but still allows ~4.5 min of sprinting. Floor stays 10.
  public static float RideStaminaDrain(float kmh)=>Mathf.Max(0f,kmh)/900f;
  public const float RunStaminaDrain=0.35f, StaminaFloor=10f;

  // ---- progression --------------------------------------------------------
  // XP curve flattened hard vs the old level*200 (level 5 took ~80 jobs):
  // 100/160/220/280 -> level 5 in ~23 jobs at ~33 XP/job.
  public static int XpForLevel(int level)=>100+60*Mathf.Max(0,level-1);
  public static int LevelUpReward(int newLevel)=>40+25*newLevel;
  public static void AddXp(int xp){
   if(xp<=0) return;
   var d=SaveSystem.Data; d.xp+=xp;
   while(d.xp>=XpForLevel(d.level)){ d.xp-=XpForLevel(d.level); d.level++;
    int rw=LevelUpReward(d.level); Earn(rw,"level up"); OnLevelUp?.Invoke(d.level,rw); }
   SaveSystem.Save();
  }
  // Price of upgrading INTO each tier (index = target tier), p221 audit:
  // bike total 15,400 + house total 9,700 = 25,100 EGP sink, ~94 typical
  // jobs to own everything (was ~28). First tiers stay a few jobs away.
  static readonly int[] BikeCosts={0,1000,2400,4500,7500};
  public static int BikeUpgradeCost(int currentTier)=>
    currentTier>=0&&currentTier<BikeCosts.Length-1 ? BikeCosts[currentTier+1] : -1;
  static readonly int[] HouseCosts={0,1200,3000,5500};
  public static int HouseUpgradeCost(int currentTier)=>
    currentTier>=0&&currentTier<HouseCosts.Length-1 ? HouseCosts[currentTier+1] : -1;
  // Called from the workshop interact point in Interiors (explicit E/dwell,
  // never auto-spent). Returns false when maxed or unaffordable.
  public static bool TryUpgradeBike(){
   var d=SaveSystem.Data; int cost=BikeUpgradeCost(d.bikeTier);
   if(cost<0||!Spend(cost)) return false;
   d.bikeTier++; SaveSystem.Save(); return true;
  }
  public static bool TryUpgradeHouse(){
   var d=SaveSystem.Data; int cost=HouseUpgradeCost(d.houseTier);
   if(cost<0||!Spend(cost)) return false;
   d.houseTier++; SaveSystem.Save(); return true;
  }
 }
}
