using UnityEngine; using OjolEgypt.Core;
namespace OjolEgypt.World {
 // Sun/sky/ambient/fog driven by the clock: warm low sun at dawn/dusk, pale
 // warm noon sun, blue night ambient, procedural skybox tint+exposure, horizon
 // haze colour matched to the sky, and a slowly drifting combined cloud layer.
 // Noon is deliberately desaturated and dusty (Egyptian midday haze, not a
 // royal-blue postcard sky): the sky tint stays below 1.0 in every channel,
 // atmosphere thickness stays high so the zenith pales toward the horizon,
 // exposure/sun/ambient are pulled down, and the fog horizon is warm sand
 // rather than blue-grey, so facades keep their colour instead of washing out.
 // WeatherSystem still owns fog distances for cloudy/rain/dust and dims the
 // sun (SunDim); clear weather gets a nearer, softer haze from here because
 // WeatherSystem's clear distances (170..560) left the skyline unfogged
 // against a hard horizon line.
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
     Color warm=new Color(1f,0.60f,0.36f), noon=new Color(1f,0.94f,0.84f);
     sun.color=dayF<0.03f?new Color(0.45f,0.55f,0.85f)
                          :Color.Lerp(warm,noon,Mathf.Clamp01(elev/45f));
     sun.intensity=(dayF<0.03f?0.22f:Mathf.Lerp(0.40f,0.98f,dayF))*weatherDim;
     sun.shadowStrength=Mathf.Lerp(0.35f,0.72f,dayF); // softer noon shadows
    }
    float golden=(hour>16f&&hour<20f)?Mathf.Sin((hour-16f)/4f*Mathf.PI)
               :(hour>5f&&hour<8f)?Mathf.Sin((hour-5f)/3f*Mathf.PI):0f;
    RenderSettings.ambientSkyColor=Color.Lerp(new Color(.14f,.19f,.34f),
        new Color(.36f,.46f,.60f),dayF); // pale dusty blue, not saturated
    RenderSettings.ambientEquatorColor=Color.Lerp(
        Color.Lerp(new Color(.11f,.12f,.18f),new Color(.62f,.54f,.43f),dayF),
        new Color(.88f,.56f,.36f),golden*0.5f); // warm dusk bounce
    RenderSettings.ambientGroundColor=Color.Lerp(new Color(.07f,.07f,.09f),
        new Color(.42f,.35f,.27f),dayF);
    RenderSettings.ambientIntensity=Mathf.Lerp(1f,0.9f,dayF);
    Color horizon=Color.Lerp(new Color(.17f,.21f,.36f),new Color(.80f,.79f,.73f),dayF);
    if(hour>16.5f&&hour<19.5f) horizon=Color.Lerp(horizon,new Color(.95f,.64f,.42f),
        Mathf.Sin((hour-16.5f)/3f*Mathf.PI)*0.65f);
    if(WeatherSystem.I&&WeatherSystem.I.Current==WeatherKind.Dust)
     horizon=Color.Lerp(horizon,new Color(.82f,.68f,.47f),0.75f);
    if(WeatherSystem.I&&WeatherSystem.I.Current==WeatherKind.Rain)
     horizon=Color.Lerp(horizon,new Color(.45f,.52f,.60f),0.7f);
    RenderSettings.fogColor=horizon;
    if(!WeatherSystem.I||WeatherSystem.I.Current==WeatherKind.Clear){
     // Soft midday haze: skyline chunks (~240m cull radius) sit ~30% into
     // the fog and melt into the warm horizon instead of ending on a line.
     RenderSettings.fogStartDistance=130f; RenderSettings.fogEndDistance=500f;
    }
    if(sky){
     sky.SetColor("_SkyTint",Color.Lerp(new Color(.14f,.20f,.38f),
         new Color(.60f,.70f,.82f),dayF));
     sky.SetColor("_GroundColor",Color.Lerp(new Color(.10f,.11f,.16f),new Color(.72f,.64f,.50f),dayF));
     sky.SetFloat("_Exposure",Mathf.Lerp(0.45f,0.90f,dayF)*Mathf.Lerp(0.75f,1f,weatherDim));
     sky.SetFloat("_AtmosphereThickness",Mathf.Lerp(1.1f,1.15f,dayF));
    }
    if(clouds){
     clouds.position+=Vector3.right*(Time.deltaTime*1.6f);
     if(clouds.position.x>420f) clouds.position-=Vector3.right*840f;
     var r=clouds.GetComponent<Renderer>();
     if(r) r.sharedMaterial.color=new Color(1f,0.97f,0.92f,Mathf.Lerp(0.18f,0.55f,dayF)*
        (WeatherSystem.I&&WeatherSystem.I.Current==WeatherKind.Clear?0.8f:1f));
    }
  }
  public bool IsNight => Hour<5.5f||Hour>19f;
  public float DemandMultiplier => (Hour>=12&&Hour<=15)||(Hour>=19&&Hour<=23) ? 1.6f : 1f;
 }
}
