using UnityEngine;
namespace OjolEgypt.Core {
 // Phase 230 HUGE LEAP 36: three bike classes in the garage. The old
 // scooter and the delivery bike are owned from the start (existing
 // saves keep the delivery bike they already ride); the sport bike is
 // the big-money sink. Class multiplies the per-tier tuning in
 // MotorbikeController, so workshop tier upgrades still matter on
 // every bike. TestOverride is the 60s test ride: runtime only, never
 // written to the save.
 public static class BikeClasses {
  public const int Count=3;
  public static readonly string[] Names={"الفيسبا القديمة","وصّلها دليفري","الرياضي الأحمر"};
  public static readonly string[] Blurbs={
   "بطيئة وحنينة، بس بنزينها قليل وحمولتها على قدها",
   "حصان الشغل: توازن سرعة وحمولة وبنزين",
   "وحش سرعة وميل، بس بياكل بنزين وحمولته بتتعبه"};
  public static readonly int[] Prices={0,0,12000};
  // multipliers vs delivery baseline
  public static readonly float[] TopMul={0.82f,1f,1.22f};
  public static readonly float[] AccelMul={0.78f,1f,1.28f};
  public static readonly float[] GripMul={0.88f,1f,1.12f};
  public static readonly float[] BrakeMul={0.85f,1f,1.18f};
  public static readonly float[] LeanMax={32f,38f,44f};
  public static readonly float[] FuelMul={0.75f,1f,1.45f}; // old sips, sport drinks
  public static readonly float[] LoadMul={1.15f,1f,1.35f}; // extra load penalty factor
  public static int TestOverride=-1;
  public static int Clamp(int c)=>Mathf.Clamp(c,0,Count-1);
  public static int Effective=>TestOverride>=0?Clamp(TestOverride)
    :Clamp(SaveSystem.Data.bikeClass);
  public static bool Owns(int c)=>(SaveSystem.Data.ownedBikes&(1<<Clamp(c)))!=0;
  // headline stats for the garage cards (tier included)
  public static int TopKmh(int c,int tier){
   float[] tops={16f,20f,24f,28f,33f};
   return Mathf.RoundToInt(tops[Mathf.Clamp(tier,0,4)]*TopMul[Clamp(c)]*3.6f); }
  public static int AccelPct(int c)=>Mathf.RoundToInt(AccelMul[Clamp(c)]*100f);
  public static int GripPct(int c)=>Mathf.RoundToInt(GripMul[Clamp(c)]*100f);
 }
}
