using UnityEngine; using OjolEgypt.Core;
namespace OjolEgypt.World {
 public class DayCycle : MonoBehaviour {
  public Light sun; public float dayLengthMinutes=12f; // full 24h in 12 real minutes
  public Gradient skyColor; public AnimationCurve sunIntensity;
  public float Hour => SaveSystem.Data.dayTime;
  void Update(){
    var d=SaveSystem.Data; d.dayTime += Time.deltaTime*(24f/(dayLengthMinutes*60f));
    if(d.dayTime>=24f){ d.dayTime-=24f; d.day++; SaveSystem.Save(); }
    float t=d.dayTime/24f;
    if(sun){ sun.transform.rotation=Quaternion.Euler(t*360f-90f,170f,0f); sun.intensity=Mathf.Clamp01(Mathf.Sin(t*Mathf.PI))*1.2f+0.05f; }
    RenderSettings.ambientIntensity=0.25f+Mathf.Clamp01(Mathf.Sin(t*Mathf.PI))*0.75f;
  }
  public bool IsNight => Hour<5.5f||Hour>19f;
  public float DemandMultiplier => (Hour>=12&&Hour<=15)||(Hour>=19&&Hour<=23) ? 1.6f : 1f; // lunch + dinner rush
 }
}
