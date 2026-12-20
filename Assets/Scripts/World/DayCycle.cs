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
 // Phase 20: night lifted to readable (moon 0.30 -> 0.42 blue, sky/
 // equator/ground ambient all raised with a warm streetlight bounce
 // on the equator, sky exposure 0.55 -> 0.78, horizon brighter blue,
 // nearer night fog for depth) -- facades and the road must read
 // without the headlight; golden hour warmer (sun low colour deeper
 // apricot, equator/horizon blends stronger, dawn horizon now warms
 // like dusk). Noon values untouched: pale dusty sky stays.
 // Phase 14: noon sky desaturated further toward dusty blue-grey and the
 // sun disc shrunk (the phase-13 horizon glowed saturated yellow-green
 // where warm sun scatter met the blue tint); dusk horizon/sun pulled from
 // yellow toward apricot; night ambient/fog lifted so unlit facades read
 // as dark blue-grey instead of black; the player headlight is clamped
 // here (see LateUpdate) because its 160-unit spot blew out the street.
 // Phase 27: noon was pale/flat (phase26-hud grey-blue wash, weak
 // shadows). Warmer noon sun, deeper azure sky tint with thinner
 // atmosphere + higher sky exposure, warm sand horizon/equator/ground
 // bounce, slightly less ambient fill and stronger shadowStrength for
 // contrast. Every night endpoint (dayF=0: moon, ambient, horizon,
 // sky, fog) is unchanged, so night readability is preserved.
 public class DayCycle : MonoBehaviour {
  public Light sun; public float dayLengthMinutes=12f; // full 24h in 12 real minutes
  public Gradient skyColor; public AnimationCurve sunIntensity;
  public float Hour => SaveSystem.Data.dayTime;
  Material sky; Transform clouds; Light headlight;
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
     Color warm=new Color(1f,0.62f,0.40f), noon=new Color(1f,0.88f,0.72f); // p27 warmer noon
     sun.color=dayF<0.03f?new Color(0.62f,0.72f,0.95f) // moonlight blue
                          :Color.Lerp(warm,noon,Mathf.Clamp01(elev/45f));
     sun.intensity=(dayF<0.03f?0.62f:Mathf.Lerp(0.45f,1.05f,dayF))*weatherDim;
     sun.shadowStrength=Mathf.Lerp(0.25f,0.88f,dayF); // soft moon, defined noon
    }
    float golden=(hour>16f&&hour<20f)?Mathf.Sin((hour-16f)/4f*Mathf.PI)
               :(hour>5f&&hour<8f)?Mathf.Sin((hour-5f)/3f*Mathf.PI):0f;
    RenderSettings.ambientSkyColor=Color.Lerp(new Color(.30f,.38f,.58f),
        new Color(.32f,.48f,.68f),dayF); // p27 deeper azure, not grey
    RenderSettings.ambientEquatorColor=Color.Lerp(
        // night equator is warm sodium streetlight bounce, not blue
        Color.Lerp(new Color(.30f,.28f,.30f),new Color(.68f,.56f,.42f),dayF),
        new Color(.92f,.60f,.38f),golden*0.65f); // warm golden bounce
    RenderSettings.ambientGroundColor=Color.Lerp(new Color(.16f,.14f,.16f),
        new Color(.46f,.36f,.26f),dayF); // p27 warm sand bounce
    RenderSettings.ambientIntensity=Mathf.Lerp(1.55f,0.78f,dayF); // p30 night lift // p25 night lift; p27 less noon fill
    Color horizon=Color.Lerp(new Color(.32f,.38f,.55f),new Color(.86f,.78f,.64f),dayF); // p27 warm haze
    if(hour>16.5f&&hour<19.5f) horizon=Color.Lerp(horizon,new Color(.95f,.62f,.40f),
        Mathf.Sin((hour-16.5f)/3f*Mathf.PI)*0.75f); // apricot, not yellow
    if(hour>5f&&hour<8f) horizon=Color.Lerp(horizon,new Color(.92f,.64f,.44f),
        Mathf.Sin((hour-5f)/3f*Mathf.PI)*0.55f); // dawn warms like dusk
    if(WeatherSystem.I&&WeatherSystem.I.Current==WeatherKind.Dust)
     horizon=Color.Lerp(horizon,new Color(.82f,.68f,.47f),0.75f);
    if(WeatherSystem.I&&WeatherSystem.I.Current==WeatherKind.Rain)
     horizon=Color.Lerp(horizon,new Color(.45f,.52f,.60f),0.7f);
    RenderSettings.fogColor=horizon;
    if(!WeatherSystem.I||WeatherSystem.I.Current==WeatherKind.Clear){
     // Soft midday haze: skyline chunks (~240m cull radius) sit ~30% into
     // the fog and melt into the warm horizon instead of ending on a line.
     // nearer at night so the brighter horizon still gives depth
     RenderSettings.fogStartDistance=Mathf.Lerp(100f,150f,dayF); // p27 less noon wash
     RenderSettings.fogEndDistance=Mathf.Lerp(430f,540f,dayF);
    }
    if(sky){
     sky.SetColor("_SkyTint",Color.Lerp(new Color(.28f,.36f,.58f),
         new Color(.45f,.62f,.78f),dayF)); // p27 azure noon zenith
     sky.SetColor("_GroundColor",Color.Lerp(new Color(.17f,.19f,.28f),new Color(.62f,.55f,.45f),dayF)); // p27 warm ground
     sky.SetFloat("_Exposure",Mathf.Lerp(0.78f,0.92f,dayF)*Mathf.Lerp(0.75f,1f,weatherDim));
     sky.SetFloat("_AtmosphereThickness",Mathf.Lerp(1.0f,0.85f,dayF)); // p27 less pale wash
     if(sky.HasProperty("_SunSize")) sky.SetFloat("_SunSize",0.035f);
     if(sky.HasProperty("_SunSizeConvergence")) sky.SetFloat("_SunSizeConvergence",6f);
    }
    if(clouds){
     clouds.position+=Vector3.right*(Time.deltaTime*1.6f);
     if(clouds.position.x>420f) clouds.position-=Vector3.right*840f;
     var r=clouds.GetComponent<Renderer>();
     if(r) r.sharedMaterial.color=new Color(1f,0.95f,0.88f,Mathf.Lerp(0.12f,0.62f,dayF)*
        (WeatherSystem.I&&WeatherSystem.I.Current==WeatherKind.Clear?0.8f:1f));
    }
  }
  // Headlight blowout guard: MotorbikeController (not owned here) switches
  // its spot to intensity 160, which in URP physical units whites out the
  // whole street (phase-12 night shot). Clamp to a readable beam and soften
  // its cone; root fix for the parent is 160 -> ~40 in MotorbikeController.
  void LateUpdate(){
    if(!headlight){ var go=GameObject.Find("Headlight");
     if(go) headlight=go.GetComponent<Light>(); }
    if(headlight&&headlight.intensity>15f){ // p25 wider pool, still no blowout
     headlight.intensity=15f; headlight.range=36f;
     headlight.spotAngle=46f; headlight.innerSpotAngle=22f; }
  }
  public bool IsNight => Hour<5.5f||Hour>19f;
  public float DemandMultiplier => (Hour>=12&&Hour<=15)||(Hour>=19&&Hour<=23) ? 1.6f : 1f;
 }
}
