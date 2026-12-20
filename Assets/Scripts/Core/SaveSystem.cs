using System; using System.Collections.Generic; using System.IO; using UnityEngine;
namespace OjolEgypt.Core {
 [Serializable] public class PlayerData {
  public int money=250; public int gems=0; public float rating=5f; public int level=1; public int xp=0;
  public int jobsDone=0; public float fuel=100f; public float stamina=100f; public float bikeHealth=100f;
  public int bikeTier=0; public int houseTier=0; public int outfit=0; public string riderName="كابتن";
  public float dayTime=8f; public int day=1;
  // Phase5 stats (defaults keep old saves valid; JsonUtility leaves missing fields at these)
  public List<string> achievements=new List<string>();
  public float distanceKm=0f, rainKm=0f, topSpeedKmh=0f;
  public int fines=0, mealsEaten=0, sleeps=0;
 }
 public static class SaveSystem {
  public static PlayerData Data = new PlayerData();
  static string PathFile => Path.Combine(Application.persistentDataPath,"ojol-egypt-save.json");
  public static void Save(){ // atomic: write temp then swap, so a crash/kill mid-write can't corrupt the save
   try{ string tmp=PathFile+".tmp"; File.WriteAllText(tmp, JsonUtility.ToJson(Data,true));
    if(File.Exists(PathFile)) File.Replace(tmp,PathFile,null); else File.Move(tmp,PathFile);
   }catch(Exception e){ Debug.LogWarning(e); } }
  public static void Load(){ try{ if(File.Exists(PathFile)) Data=JsonUtility.FromJson<PlayerData>(File.ReadAllText(PathFile)) ?? new PlayerData(); }catch{ Data=new PlayerData(); }
   Sanitize(); }
  // Clamp/repair anything a corrupt, hand-edited or old-version save could contain.
  static void Sanitize(){ var d=Data; if(d==null){ Data=new PlayerData(); return; }
   d.money=Mathf.Max(0,d.money); d.gems=Mathf.Max(0,d.gems);
   d.rating=float.IsNaN(d.rating)?5f:Mathf.Clamp(d.rating,0f,5f);
   d.level=Mathf.Max(1,d.level); d.xp=Mathf.Max(0,d.xp); d.jobsDone=Mathf.Max(0,d.jobsDone);
   d.fuel=Clamp100(d.fuel); d.stamina=Clamp100(d.stamina); d.bikeHealth=Clamp100(d.bikeHealth);
   d.bikeTier=Mathf.Clamp(d.bikeTier,0,4); d.houseTier=Mathf.Max(0,d.houseTier); d.outfit=Mathf.Max(0,d.outfit);
   if(string.IsNullOrEmpty(d.riderName)) d.riderName="كابتن";
   d.dayTime=float.IsNaN(d.dayTime)?8f:Mathf.Repeat(d.dayTime,24f); d.day=Mathf.Max(1,d.day);
   d.distanceKm=NonNeg(d.distanceKm); d.rainKm=NonNeg(d.rainKm); d.topSpeedKmh=NonNeg(d.topSpeedKmh);
   d.fines=Mathf.Max(0,d.fines); d.mealsEaten=Mathf.Max(0,d.mealsEaten); d.sleeps=Mathf.Max(0,d.sleeps);
   if(d.achievements==null) d.achievements=new List<string>();
   d.achievements.RemoveAll(a=>string.IsNullOrEmpty(a));
   for(int i=d.achievements.Count-1;i>=0;i--) if(d.achievements.IndexOf(d.achievements[i])<i) d.achievements.RemoveAt(i); }
  static float Clamp100(float v)=>float.IsNaN(v)?100f:Mathf.Clamp(v,0f,100f);
  static float NonNeg(float v)=>float.IsNaN(v)||v<0f?0f:v;
  public static void Reset(){ Data=new PlayerData(); Save(); }
 }
}
