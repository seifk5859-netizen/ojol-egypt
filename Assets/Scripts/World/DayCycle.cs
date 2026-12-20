using UnityEngine; using OjolEgypt.Core;
namespace OjolEgypt.World {
 // Sun/sky/ambient/fog driven by the clock: warm low sun at dawn/dusk, white
 // noon sun, blue night ambient, procedural skybox tint+exposure, horizon haze
 // colour matched to the sky, and a slowly drifting combined cloud layer.
 // WeatherSystem still owns fog distances and dims the sun (SunDim).
 public class DayCycle : MonoBehaviour {
  public Light sun; public float dayLengthMinutes=12f; // full 24h in 12 real minutes
  public Gradient skyColor; public AnimationCurve sunIntensity;
  public float Hour => SaveSystem.Data.dayTime;
  Material sky; Transform clouds;
  void Start(){
   sky=RenderSettings.skybox;
   var c=GameObject.Find("Clouds"); if(c) clouds=c.transform;
   RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
  }
  void Update(){
    var d=SaveSystem.Data; d.dayTime += Time.deltaTime*(24f/(dayLengthMinutes*60f));
    if(d.dayTime>=24f){ d.dayTime-=24f; d.day++; SaveSystem.Save(); }
    float hour=d.dayTime;
    float dayF=Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01((hour-5.5f)/14f)*Mathf.PI)*1.6f);
    float elev=Mathf.Lerp(-8f,62f,Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01((hour-6f)/12.5f)*Mathf.PI)));
    float azim=Mathf.Lerp(-115f,115f,Mathf.Clamp01((hour-6f)/12.5f));
    float weatherDim=WeatherSystem.I?WeatherSystem.I.SunDim:1f;
    if(sun){
     sun.transform.rotation=Quaternion.Euler(Mathf.Max(elev,4f),azim,0f);
     Color warm=new Color(1f,0.62f,0.38f), noon=new Color(1f,0.96f,0.88f);
     sun.color=dayF<0.03f?new Color(0.45f,0.55f,0.85f)
                          :Color.Lerp(warm,noon,Mathf.Clamp01(elev/45f));
     sun.intensity=(dayF<0.03f?0.22f:Mathf.Lerp(0.42f,1.12f,dayF))*weatherDim;
     sun.shadowStrength=Mathf.Lerp(0.35f,0.85f,dayF);
    }
    float golden=(hour>16f&&hour<20f)?Mathf.Sin((hour-16f)/4f*Mathf.PI)
               :(hour>5f&&hour<8f)?Mathf.Sin((hour-5f)/3f*Mathf.PI):0f;
    RenderSettings.ambientSkyColor=Color.Lerp(new Color(.14f,.19f,.34f),
        new Color(.42f,.55f,.78f),dayF);
    RenderSettings.ambientEquatorColor=Color.Lerp(
        Color.Lerp(new Color(.11f,.12f,.18f),new Color(.68f,.58f,.45f),dayF),
        new Color(.92f,.58f,.36f),golden*0.55f); // warm dusk bounce
    RenderSettings.ambientGroundColor=Color.Lerp(new Color(.07f,.07f,.09f),
        new Color(.44f,.36f,.27f),dayF);
    RenderSettings.ambientIntensity=1f;
    Color horizon=Color.Lerp(new Color(.17f,.21f,.36f),new Color(.78f,.84f,.90f),dayF);
    if(hour>16.5f&&hour<19.5f) horizon=Color.Lerp(horizon,new Color(.98f,.66f,.42f),
        Mathf.Sin((hour-16.5f)/3f*Mathf.PI)*0.65f);
    if(WeatherSystem.I&&WeatherSystem.I.Current==WeatherKind.Dust)
     horizon=Color.Lerp(horizon,new Color(.82f,.68f,.47f),0.75f);
    if(WeatherSystem.I&&WeatherSystem.I.Current==WeatherKind.Rain)
     horizon=Color.Lerp(horizon,new Color(.45f,.52f,.60f),0.7f);
    RenderSettings.fogColor=horizon;
    if(sky){
     sky.SetColor("_SkyTint",Color.Lerp(new Color(.16f,.22f,.42f),
         new Color(.85f,.95f,1.25f),dayF));
     sky.SetColor("_GroundColor",Color.Lerp(new Color(.10f,.11f,.16f),new Color(.60f,.52f,.41f),dayF));
     sky.SetFloat("_Exposure",Mathf.Lerp(0.48f,1.35f,dayF)*Mathf.Lerp(0.75f,1f,weatherDim));
     sky.SetFloat("_AtmosphereThickness",Mathf.Lerp(1.2f,0.25f,dayF));
    }
    if(clouds){
     clouds.position+=Vector3.right*(Time.deltaTime*1.6f);
     if(clouds.position.x>420f) clouds.position-=Vector3.right*840f;
     var r=clouds.GetComponent<Renderer>();
     if(r) r.sharedMaterial.color=new Color(1f,1f,1f,Mathf.Lerp(0.25f,0.82f,dayF)*
        (WeatherSystem.I&&WeatherSystem.I.Current==WeatherKind.Clear?0.75f:1f));
    }
  }
  public bool IsNight => Hour<5.5f||Hour>19f;
  public float DemandMultiplier => (Hour>=12&&Hour<=15)||(Hour>=19&&Hour<=23) ? 1.6f : 1f;
 }
}
