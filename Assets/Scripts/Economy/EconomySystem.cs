using UnityEngine; using OjolEgypt.Core;
namespace OjolEgypt.Economy {
 // Anti-grind economy (phase 6B rebalance). Design targets, measured against the
 // actual job geometry (pickup leg + delivery leg ~= 0.55-0.75 km, ~2.5-4 min/job):
 //  - a normal job pays ~80 EGP avg (60-105 typical) and nets ~100 with tip
 //    after fuel; dinner-rush jobs net ~145. Simulated over the type table.
 //  - first bike upgrade (600) in ~6 jobs, first house upgrade (800) in ~8,
 //    level 5 in ~23 jobs, every bike+house tier in ~125 jobs (story ends
 //    at 150). Nothing essential is ever gated behind a grind wall.
 //  - fuel/food/repair are background costs (~5% of earnings), never traps:
 //    a full tank lasts ~8 km full-throttle / ~14 km mixed (~20 jobs), a meal is
 //    half a job, a full repair is under one job.
 // Drain rates below are consumed by MotorbikeController (FuelDrainPerSecond)
 // and PlayerController (RideStaminaDrain/RunStaminaDrain); phone net-profit
 // uses EstimatedFuelCost. Phase 7C re-simulated: mean pay ~74, net ~89/job
 // after tip+fuel, timers ~124s for a ~0.44km job -- anti-grind targets hold,
 // so pay/timers were left unchanged.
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
  public const float BaseFare=36f, PerKm=46f, MinJobPay=45f;
  public const int DailyFirstBonus=40; // first completed job each day
  // Time-of-day demand: lunch/dinner rush + night-shift premium. Matches
  // DayCycle.DemandMultiplier's windows (that one scales offer rate in
  // JobSystem; this one scales pay, deliberately a bit gentler than 1.6x so
  // rush + urgency + type bonus cannot stack into a broken payout).
  public static float RushMultiplier(float hour)=>
    hour>=19f&&hour<=23f ? 1.50f :   // dinner rush
    hour>=12f&&hour<=15f ? 1.35f :   // lunch rush
    hour>=23f||hour<5f   ? 1.25f :   // night shift
    1f;
  public static bool IsRushHour(float hour)=>(hour>=12f&&hour<=15f)||(hour>=19f&&hour<=23f);
  public static bool IsNightShift(float hour)=>hour>=23f||hour<5f;
  // distanceKm = pickup->dropoff leg; urgency 0..1; tipBonus = flat EGP the
  // caller already decided (regular-customer / promised-tip events).
  // Type/event multipliers are applied by JobSystem on top of this.
  public static int JobPay(float distanceKm,float urgency,int tipBonus){
   float pay=(BaseFare+Mathf.Max(0f,distanceKm)*PerKm)
             *(1f+Mathf.Clamp01(urgency)*0.6f)
             *RushMultiplier(SaveSystem.Data.dayTime)
             +tipBonus;
   return Mathf.Max(RoundCash(MinJobPay),RoundCash(pay));
  }

  // ---- fuel / repair / food ---------------------------------------------
  public const float FuelDrainPerSecond=0.14f; // at full throttle (was 0.35)
  public static int FuelPricePerUnit => 1;     // EGP per unit, tank = 100
  public static int FuelRefillCost(float currentFuel)=>
    RoundCash(Mathf.Max(0f,100f-currentFuel)*FuelPricePerUnit);
  // Honest net-profit estimate for the phone UI: assumes ~11 m/s average and
  // ~55% throttle duty cycle => ~7 units (7 EGP) per km at the drain above.
  public static float FuelUnitsPerKm => FuelDrainPerSecond*(1000f/11f)*0.55f;
  public static int EstimatedFuelCost(float distanceKm)=>
    Mathf.RoundToInt(Mathf.Max(0f,distanceKm)*FuelUnitsPerKm*FuelPricePerUnit);
  public const int FoodCost=40;                // one koshary = full stamina
  // Damage 0..100. Scrapes under 5 are free, a wrecked bike caps at 45 EGP
  // (less than one job) so repair is never a reason to stop playing.
  public static int RepairCost(float damage)=>
    damage<5f ? 0 : Mathf.Min(45,RoundCash(damage*0.5f));

  // ---- stamina drain (consumed by PlayerController) ----------------------
  // Riding 40 km/h: 0.044/s -> ~35 min before the floor. Running on foot
  // drains faster but still allows ~4.5 min of sprinting. Floor stays 10.
  public static float RideStaminaDrain(float kmh)=>Mathf.Max(0f,kmh)/900f;
  public const float RunStaminaDrain=0.35f, StaminaFloor=10f;

  // ---- progression --------------------------------------------------------
  // XP curve flattened hard vs the old level*200 (level 5 took ~80 jobs):
  // 100/160/220/280 -> level 5 in ~23 jobs at ~33 XP/job.
  public static int XpForLevel(int level)=>100+60*Mathf.Max(0,level-1);
  public static int LevelUpReward(int newLevel)=>75+50*newLevel;
  public static void AddXp(int xp){
   if(xp<=0) return;
   var d=SaveSystem.Data; d.xp+=xp;
   while(d.xp>=XpForLevel(d.level)){ d.xp-=XpForLevel(d.level); d.level++;
    int rw=LevelUpReward(d.level); Earn(rw,"level up"); OnLevelUp?.Invoke(d.level,rw); }
   SaveSystem.Save();
  }
  // Price of upgrading INTO each tier (index = target tier). Bike tier 1 at
  // 600 lands right where the story quest points at the workshop (~15 jobs
  // with money to spare); house prices match Interiors' existing 800/1600/2400.
  static readonly int[] BikeCosts={0,600,1400,2600,4500};
  public static int BikeUpgradeCost(int currentTier)=>
    currentTier>=0&&currentTier<BikeCosts.Length-1 ? BikeCosts[currentTier+1] : -1;
  public static int HouseUpgradeCost(int currentTier)=>
    currentTier>=0&&currentTier<3 ? 800*(currentTier+1) : -1;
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
