using System; using System.IO; using UnityEngine;
namespace OjolEgypt.Core {
 [Serializable] public class PlayerData {
  public int money=250; public int gems=0; public float rating=5f; public int level=1; public int xp=0;
  public int jobsDone=0; public float fuel=100f; public float stamina=100f; public float bikeHealth=100f;
  public int bikeTier=0; public int houseTier=0; public int outfit=0; public string riderName="كابتن";
  public float dayTime=8f; public int day=1;
 }
 public static class SaveSystem {
  public static PlayerData Data = new PlayerData();
  static string PathFile => Path.Combine(Application.persistentDataPath,"ojol-egypt-save.json");
  public static void Save(){ try{ File.WriteAllText(PathFile, JsonUtility.ToJson(Data,true)); }catch(Exception e){ Debug.LogWarning(e); } }
  public static void Load(){ try{ if(File.Exists(PathFile)) Data=JsonUtility.FromJson<PlayerData>(File.ReadAllText(PathFile)) ?? new PlayerData(); }catch{ Data=new PlayerData(); } }
  public static void Reset(){ Data=new PlayerData(); Save(); }
 }
}
