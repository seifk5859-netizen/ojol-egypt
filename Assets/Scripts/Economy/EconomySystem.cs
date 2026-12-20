using UnityEngine; using OjolEgypt.Core;
namespace OjolEgypt.Economy {
 // Anti-grind economy: generous base pay, cheap fuel/repair, no pay-to-progress walls.
 public static class EconomySystem {
  public static event System.Action OnMoneyChanged;
  public static int Money => SaveSystem.Data.money;
  public static void Earn(int amount,string why){ SaveSystem.Data.money+=Mathf.Max(0,amount); SaveSystem.Save(); OnMoneyChanged?.Invoke(); Debug.Log($"+{amount} EGP {why}"); }
  public static bool Spend(int amount){ if(SaveSystem.Data.money<amount) return false; SaveSystem.Data.money-=amount; SaveSystem.Save(); OnMoneyChanged?.Invoke(); return true; }
  public static int JobPay(float distanceKm,float urgency,int tipBonus){
    float basePay = 35f + distanceKm*28f;           // ~35 EGP minimum, scales with distance
    float pay = basePay * (1f+urgency*0.5f) + tipBonus;
    return Mathf.RoundToInt(pay);
  }
  public static int FuelPricePerUnit => 1;          // deliberately cheap vs original's complaints
  public static int RepairCost(float damage) => Mathf.RoundToInt(damage*0.6f);
  public static void AddXp(int xp){ var d=SaveSystem.Data; d.xp+=xp; while(d.xp>=d.level*200){ d.xp-=d.level*200; d.level++; Earn(100+d.level*25,"level up"); } SaveSystem.Save(); }
 }
}
