using UnityEngine; using OjolEgypt.Core; using OjolEgypt.Systems;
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
 // Phase 83 night rebalance (phase82-night: white microbus rear 35%
 // clipped, asphalt lum ~36/255, facades near-daylight): the fault was
 // ratio, not exposure -- LDR gamma clips in-scene before PostGrade, so
 // verticals (equator ambient + moon + stacked headlight) summed >2x on
 // white paint while up-facing asphalt only got blue sky ambient at a
 // grazing headlight angle. Fix is gated by nightW (dayF<0.25) so noon
 // and golden hour are bit-identical: equator/moon/fog/sky pulled down,
 // sky ambient (what the road sees) raised, headlight stack cut in
 // MotorbikeController, PostGrade lifts shadows instead of exposure.
 // Phase 32 visual leap: sun noon 1.05 -> 1.28 with less ambient fill
 // (0.78 -> 0.72) for real contrast, deeper azure zenith + thinner
 // atmosphere (0.85 -> 0.72) + sky exposure 1.05 so the gradient reads
 // deep-blue overhead to warm sand at the horizon, clear fog pushed
 // out (150/540 -> 165/560) so midground facades stop washing out.
 // Clouds are billboard puffs now (Bootstrap.BuildClouds/OjolClouds):
 // this drives their top/base tint + alpha (apricot at golden hour,
 // grey in rain, sandy in dust, dark blue at night), the drift, and
 // keeps the layer centred on the camera. Night endpoints unchanged
 // again; PostGrade (World/PostGrade.cs) finishes the frame.
 public class DayCycle : MonoBehaviour {
  public static float Phase248GoldenAmbient=0.45f; // p248 golden facades were blown yellow
  public Light sun; public float dayLengthMinutes=12f; // full 24h in 12 real minutes
  public Gradient skyColor; public AnimationCurve sunIntensity;
  public float Hour => SaveSystem.Data.dayTime;
  Material sky; Transform clouds; Material cloudMat; Light headlight;
  Transform horizon; Material horizonMat; // p33 skyline ring
  Transform camT; float cloudDrift;
  void Start(){
   sky=RenderSettings.skybox;
   var c=GameObject.Find("Clouds");
   if(c){ clouds=c.transform;
    var r=c.GetComponent<Renderer>(); if(r) cloudMat=r.sharedMaterial; }
   var hz=GameObject.Find("Horizon");
   if(hz){ horizon=hz.transform;
    var r=hz.GetComponent<Renderer>(); if(r) horizonMat=r.sharedMaterial; }
   if(Camera.main) camT=Camera.main.transform;
   RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
  }
  void Update(){
    var d=SaveSystem.Data; d.dayTime += Time.deltaTime*(24f/(dayLengthMinutes*60f));
    if(d.dayTime>=24f){ d.dayTime-=24f; d.day++; SaveSystem.Save(); }
    float hour=d.dayTime;
    float dayF=Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01((hour-5.5f)/14f)*Mathf.PI)*1.6f);
    float nightW=Mathf.Clamp01((0.25f-dayF)/0.25f); // p83 1=deep night, 0 by golden/noon
    float elev=Mathf.Lerp(-8f,62f,Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01((hour-6f)/12.5f)*Mathf.PI)))
        +(SeasonSystem.I?SeasonSystem.I.SunElevOffset*Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01((hour-6f)/12.5f)*Mathf.PI)):0f); // p229 winter sun lower, summer higher
    float azim=Mathf.Lerp(-115f,115f,Mathf.Clamp01((hour-6f)/12.5f));
    float weatherDim=WeatherSystem.I?WeatherSystem.I.SunDim:1f;
    float golden=(hour>16f&&hour<20f)?Mathf.Sin((hour-16f)/4f*Mathf.PI)
               :(hour>5f&&hour<8f)?Mathf.Sin((hour-5f)/3f*Mathf.PI):0f;
    if(sun){
     sun.transform.rotation=Quaternion.Euler(Mathf.Max(elev,4f),azim,0f);
     Color warm=new Color(1f,0.60f,0.38f), noon=new Color(1f,0.90f,0.76f); // p32 warm noon
     sun.color=dayF<0.03f?new Color(0.62f,0.72f,0.95f) // moonlight blue
                          :Color.Lerp(warm,noon,Mathf.Clamp01(elev/45f));
     if(WeatherSystem.I){ // p203 grey rain light / sandy dust light
      sun.color=Color.Lerp(sun.color,new Color(.72f,.76f,.82f),WeatherSystem.I.RainAmount*0.85f);
      sun.color=Color.Lerp(sun.color,new Color(.92f,.78f,.58f),WeatherSystem.I.DustAmount*0.85f); }
     if(SeasonSystem.I&&dayF>=0.03f) sun.color*=SeasonSystem.I.SunTint; // p229 seasonal light
     sun.intensity=(dayF<0.03f?0.42f:Mathf.Lerp(0.62f,1.42f,dayF))*(1f-golden*0.18f)*weatherDim; // p248 golden sun tamed // p194 big leap: real sun key, ambient cut below // p83 moon grazes verticals, barely touches road: was blowing white rears // p32 stronger sun
     sun.shadowStrength=Mathf.Lerp(0.25f,0.84f,dayF)*(1f-golden*0.30f); // p194 grounding shadows // p98 golden bounce fills building shadow: p97 foreground road near-black at 4deg sun; p48 softer noon
    }
    // p83 trilight split by facing: sky ambient is what up-facing
    // asphalt/zebra receive, equator is what facades/vehicle rears
    // receive -- raise the former, cut the latter, or white paint
    // clips while the road stays black. Blended by nightW only.
    // p91 golden road lift: p90 golden foreground asphalt near-black
    // while facades glowed -- sky/ground ambient (what up-facing road
    // receives) warm up at golden hour only, noon/night unchanged.
    RenderSettings.ambientSkyColor=Color.Lerp(Color.Lerp(Color.Lerp(new Color(.30f,.38f,.58f),
        new Color(.34f,.50f,.72f),dayF), // p194 cooler sky fill
        new Color(.96f,.84f,.70f),golden*0.75f), // p98 sky ambient >1 golden-only: up-facing road was still dark brown in p97 despite p97 lift
        new Color(.60f,.62f,.68f),nightW); // p198 night road lift: p197 asphalt still near-black
    RenderSettings.ambientEquatorColor=Color.Lerp(Color.Lerp(
        // night equator is warm sodium streetlight bounce, not blue
        Color.Lerp(new Color(.29f,.27f,.30f),new Color(.62f,.52f,.40f),dayF), // p194 less flat facade fill
        new Color(.80f,.54f,.36f),golden*0.35f), // p98 equator blend cut so facades don't blow while sky/road lift
        new Color(.38f,.32f,.24f),nightW); // p198 sodium streetlight bounce
    RenderSettings.ambientGroundColor=Color.Lerp(Color.Lerp(Color.Lerp(new Color(.18f,.16f,.18f),
        new Color(.44f,.36f,.27f),dayF), // p95 noon ground bounce cooled a touch
        new Color(.82f,.62f,.46f),golden*0.65f), // p98 warm ground bounce up at golden
        new Color(.15f,.13f,.12f),nightW); // p95 ground bounce warm-neutral
    RenderSettings.ambientIntensity=Mathf.Lerp(1.22f,0.82f,dayF) // p194 contrast
        *Mathf.Lerp(1f,0.98f,nightW)*(1f+golden*Phase248GoldenAmbient)*(SeasonSystem.I?SeasonSystem.I.AmbientMul:1f); // p229 // p98 golden ambient up again, equator cut above keeps facades put
    Color horizon=Color.Lerp(new Color(.32f,.38f,.55f),new Color(.78f,.76f,.66f),dayF); // p194 less yellow wash // p32 warm sand haze
    if(hour>16.5f&&hour<19.5f) horizon=Color.Lerp(horizon,new Color(.95f,.62f,.40f),
        Mathf.Sin((hour-16.5f)/3f*Mathf.PI)*0.75f); // apricot, not yellow
    if(hour>5f&&hour<8f) horizon=Color.Lerp(horizon,new Color(.92f,.64f,.44f),
        Mathf.Sin((hour-5f)/3f*Mathf.PI)*0.55f); // dawn warms like dusk
    horizon=Color.Lerp(horizon,new Color(.20f,.26f,.41f),nightW*0.85f); // p83 p82 horizon glowed dusk-bright behind a black road
    // p203 fog/horizon follow blended weather amounts, not a switch
    if(WeatherSystem.I){
     horizon=Color.Lerp(horizon,new Color(.66f,.70f,.74f),WeatherSystem.I.CloudAmount*0.65f);
     horizon=Color.Lerp(horizon,new Color(.78f,.68f,.52f),WeatherSystem.I.DustAmount*0.85f);
     horizon=Color.Lerp(horizon,new Color(.42f,.48f,.56f),WeatherSystem.I.RainAmount*0.85f); }
    RenderSettings.fogColor=horizon;
    // p203 fog distances are owned by WeatherSystem.LateUpdate (blended);
    // clear-weather depth haze 120/470 lives there now.
    if(sky){
     // p60: midday zenith was saturated royal blue (p59 closeup/
     // corniche). Paler, warmer tint + thicker atmosphere below
     // hazes it toward the sand horizon; night endpoint unchanged.
     Color skyTint=Color.Lerp(new Color(.28f,.36f,.58f),
         new Color(.38f,.56f,.80f),dayF); // p223 dusty Egyptian noon zenith, less royal blue
     if(WeatherSystem.I){ // p203 weather owns the sky too (was blue in rain)
      skyTint=Color.Lerp(skyTint,new Color(.48f,.52f,.58f),WeatherSystem.I.CloudAmount*0.8f);
      skyTint=Color.Lerp(skyTint,new Color(.74f,.67f,.57f),WeatherSystem.I.DustAmount*0.94f);
      skyTint=Color.Lerp(skyTint,new Color(.44f,.47f,.52f),WeatherSystem.I.RainAmount*0.97f); }
     sky.SetColor("_SkyTint",skyTint);
     sky.SetColor("_GroundColor",Color.Lerp(new Color(.17f,.19f,.28f),new Color(.62f,.55f,.45f),dayF)); // warm ground
     sky.SetFloat("_Exposure",Mathf.Lerp(0.78f,1.06f,dayF)*Mathf.Lerp(0.55f,1f,weatherDim)
         *Mathf.Lerp(1f,0.78f,nightW)); // p83 night sky was dusk-blue // p60 noon exposure down a touch
     float atmo=Mathf.Lerp(1.0f,0.76f,dayF);
     if(WeatherSystem.I)atmo+=WeatherSystem.I.RainAmount*0.35f+WeatherSystem.I.DustAmount*0.8f+WeatherSystem.I.CloudAmount*0.5f; // p203 haze kills blue zenith in weather
     sky.SetFloat("_AtmosphereThickness",atmo);
     if(sky.HasProperty("_SunSize")) sky.SetFloat("_SunSize",0.035f);
     if(sky.HasProperty("_SunSizeConvergence")) sky.SetFloat("_SunSizeConvergence",6f);
    }
    if(cloudMat){
     // Billboard puffs (Ojol/Clouds): sunlit top / shaded base tints,
     // apricot at golden hour, dark blue at night, grey in rain,
     // sandy in dust. Alpha is a global multiplier over per-puff alpha.
     Color top=Color.Lerp(new Color(.24f,.29f,.42f),new Color(1.08f,1.04f,.98f),dayF); // p198
     Color baseC=Color.Lerp(new Color(.14f,.18f,.28f),new Color(.56f,.64f,.80f),dayF); // p198 blue-grey cloud bases
     float alpha=Mathf.Lerp(0.70f,0.98f,dayF); // p198
     top=Color.Lerp(top,new Color(1.05f,.68f,.46f),golden*0.8f); // warm-lit
     baseC=Color.Lerp(baseC,new Color(.55f,.44f,.54f),golden*0.7f); // mauve base
     if(WeatherSystem.I){ // p203 blended cloud tint + faster drift in weather
      top=Color.Lerp(top,new Color(.62f,.66f,.72f),WeatherSystem.I.CloudAmount*0.75f);
      baseC=Color.Lerp(baseC,new Color(.44f,.48f,.55f),WeatherSystem.I.CloudAmount*0.75f);
      top=Color.Lerp(top,new Color(.40f,.44f,.50f),WeatherSystem.I.RainAmount);
      baseC=Color.Lerp(baseC,new Color(.28f,.31f,.36f),WeatherSystem.I.RainAmount);
      top=Color.Lerp(top,new Color(.88f,.74f,.54f),WeatherSystem.I.DustAmount);
      baseC=Color.Lerp(baseC,new Color(.72f,.60f,.44f),WeatherSystem.I.DustAmount);
      alpha=Mathf.Max(alpha,Mathf.Max(WeatherSystem.I.RainAmount,WeatherSystem.I.CloudAmount));
      alpha*=1f-0.3f*WeatherSystem.I.DustAmount; }
     top.a=alpha;
     cloudMat.SetColor("_TopColor",top);
     cloudMat.SetColor("_BaseColor",baseC);
     cloudDrift=Mathf.Repeat(cloudDrift+Time.deltaTime*(1.1f+(WeatherSystem.I?WeatherSystem.I.RainAmount*2.2f+WeatherSystem.I.DustAmount*4.5f:0f)),380f); // p203 clouds race in dust
     cloudMat.SetFloat("_Drift",cloudDrift);
    }
    // p33 horizon tint follows the hour (fog does most of the blending)
    if(horizonMat){
     Color tint=Color.Lerp(new Color(.30f,.34f,.48f),Color.white,dayF);
     tint=Color.Lerp(tint,new Color(1.05f,.72f,.52f),golden*0.55f);
     horizonMat.SetColor("_Tint",tint);
    }
  }
  // Headlight blowout guard: MotorbikeController (not owned here) switches
  // its spot to intensity 160, which in URP physical units whites out the
  // whole street (phase-12 night shot). Clamp to a readable beam and soften
  // its cone; root fix for the parent is 160 -> ~40 in MotorbikeController.
  void LateUpdate(){
    // Cloud layer rides with the camera (sky-like, no parallax) so
    // puffs always stay inside the far plane / layer-cull distance;
    // drift is a shader offset, so following never fights it.
    if(clouds||horizon){
     if(!camT&&Camera.main) camT=Camera.main.transform;
     if(camT){ var p=new Vector3(camT.position.x,0f,camT.position.z);
      if(clouds) clouds.position=p;
      if(horizon) horizon.position=p; }
    }
    if(!headlight){ var go=GameObject.Find("Headlight");
     if(go) headlight=go.GetComponent<Light>(); }
    if(headlight&&headlight.intensity>8.5f){ // p67 clamp keeps the two-layer beam shape
     headlight.intensity=2.45f; headlight.range=46f; // p247 // p198 // p96 match MotorbikeController beam
     headlight.spotAngle=84f; headlight.innerSpotAngle=34f; } // p247 // p82 edge out of frame
  }
  public bool IsNight => Hour<5.5f||Hour>19f;
  public float DemandMultiplier => (Hour>=12&&Hour<=15)||(Hour>=19&&Hour<=23) ? 1.6f : 1f;
 }
}
