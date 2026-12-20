using UnityEngine; using OjolEgypt.Core;
namespace OjolEgypt.World {
 // Phase 32: filmic colour grade (Hidden/Ojol/Grade) on the main
 // camera -- the frame was flat/pastel with a solid-blue sky. Single
 // OnRenderImage pass, so it also applies when tests/PhotoMode do
 // cam.Render() into a RenderTexture. Parameters are recomputed in
 // OnRenderImage from SaveSystem.Data.dayTime (same dayF/golden
 // curves as DayCycle) so a screenshot taken the same frame the clock
 // is set already shows the right grade; cost is a dozen SetFloats.
 // Quality: Low preset or the minimal adaptation tier drops sharpen
 // and grain (keywords off = fewer taps); grain is High-only. The
 // core grade (curve/saturation/split/vignette/dither) always runs --
 // it is one fullscreen pass either way. ScreenSpaceOverlay UI is
 // drawn after camera image effects, so the HUD stays ungraded.
 [RequireComponent(typeof(Camera))]
 public class PostGrade : MonoBehaviour {
  Material mat; int lastQualityFrame = -999;
  public float Saturation{get;private set;}=1f; // p61 test-visible grade state
  void Awake(){
   var cam = GetComponent<Camera>();
   cam.allowHDR = false;   // LDR temp target: cheaper, grade is tuned for it
   cam.allowMSAA = true;   // keep quality-preset AA through the blit
   var sh = Shader.Find("Hidden/Ojol/Grade");
   if(sh) mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
   else Debug.LogWarning("PostGrade: Hidden/Ojol/Grade not found, grade off");
  }
  void OnDestroy(){ if(mat) Destroy(mat); }
  void OnRenderImage(RenderTexture src, RenderTexture dst){
   if(!mat){ Graphics.Blit(src, dst); return; }
   ApplyQualityKeywords();
   float hour = SaveSystem.Data.dayTime;
   float dayF = Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01((hour - 5.5f) / 14f) * Mathf.PI) * 1.6f);
   float golden = (hour > 16f && hour < 20f) ? Mathf.Sin((hour - 16f) / 4f * Mathf.PI)
                : (hour > 5f && hour < 8f) ? Mathf.Sin((hour - 5f) / 3f * Mathf.PI) : 0f;
   float nightW = Mathf.Clamp01((0.25f - dayF) / 0.25f); // p83 same gate as DayCycle: noon/golden untouched
   // p83: LDR frame clips before this pass, so night must not gain
   // exposure (that re-blows white paint/zebra); instead negative
   // contrast lifts the asphalt shadows and compresses highlights.
   float exposure  = Mathf.Lerp(1.04f, 1.02f, dayF) + golden * 0.10f + nightW * 0.035f; // p98 golden exposure up: p97 road foreground still near-black
   float contrast  = Mathf.Lerp(0.06f, 0.22f, dayF) - golden * 0.07f - nightW * 0.12f; // p194 // p98 golden contrast down lifts shadowed asphalt, highlights compress
   float satur     = Mathf.Lerp(0.92f, 1.12f, dayF) + golden * 0.06f; // p194 colour pop // p95 noon saturation down: p94 alley still orange
   float vibrance  = Mathf.Lerp(0.10f, 0.20f, dayF); // p194 dull facades wake up // p75
   float warmth    = Mathf.Lerp(-0.012f, 0.002f, dayF) + golden * 0.030f; // p95 less blue night / less warm noon
   float split     = Mathf.Lerp(0.70f, 1.00f, dayF);
   float vignette  = Mathf.Lerp(0.24f, 0.30f, dayF) - golden * 0.04f - nightW * 0.04f; // p92 golden corners; p83 night
   float sharpen   = Mathf.Lerp(0.30f, 0.45f, dayF); // p194 clarity
   if(WeatherSystem.I){
    switch(WeatherSystem.I.Current){
     case WeatherKind.Rain:   satur *= 0.82f; warmth -= 0.02f; exposure *= 0.98f; break;
     case WeatherKind.Dust:   satur *= 0.90f; warmth += 0.03f; break;
     case WeatherKind.Cloudy: satur *= 0.92f; break;
    }
   }
   mat.SetFloat("_Exposure", exposure);
   mat.SetFloat("_Contrast", contrast);
   Saturation=satur;
   mat.SetFloat("_Saturation", satur);
   mat.SetFloat("_Vibrance", vibrance);
   mat.SetFloat("_Warmth", warmth);
   mat.SetFloat("_Split", split);
   mat.SetFloat("_Vignette", vignette);
   mat.SetFloat("_Sharpen", sharpen);
   mat.SetFloat("_Grain", 0.014f);
   mat.SetFloat("_GrainSeed", (Time.frameCount % 64) * 17.31f);
   // p83 stronger blue-teal shadow lift at night only: raises dark
   // asphalt without touching highlights (tint scales with (1-luma)^2)
   mat.SetVector("_ShadowTint", Vector4.Lerp(Vector4.Lerp(new Vector4(-0.012f, 0.010f, 0.016f, 0f),
       new Vector4(0.100f, 0.064f, 0.020f, 0f), golden), // p98b warm shadow lift up a touch more after first p98 shot review
       new Vector4(0.020f, 0.021f, 0.016f, 0f), nightW)); // p96 stronger warm-neutral shadow lift: p95 road near-black, highlights untouched
   mat.SetVector("_HighlightTint", new Vector4(0.034f, 0.014f, -0.028f, 0f)); // p194 warm highlights
   mat.SetFloat("_Glow", Mathf.Lerp(0.10f,0.22f,dayF)+golden*0.18f+nightW*0.25f); // p194 highlight bloom-ish
   mat.SetFloat("_Clarity", Mathf.Lerp(0.18f,0.34f,dayF)); // warm highlights
   Graphics.Blit(src, dst, mat);
  }
  // Keyword toggles recompile/select variants, so only re-check a few
  // times a second (preset/tier changes are rare events anyway).
  void ApplyQualityKeywords(){
   if(Time.frameCount - lastQualityFrame < 30) return;
   lastQualityFrame = Time.frameCount;
   var pm = PerformanceManager.I;
   bool low = pm && (pm.Current == GraphicsQuality.Low || pm.Tier >= 2);
   bool high = pm && pm.Current == GraphicsQuality.High && pm.Tier == 0;
   SetKeyword("_SHARPEN_ON", !low);
   SetKeyword("_GRAIN_ON", high);
  }
  void SetKeyword(string kw, bool on){
   if(on == mat.IsKeywordEnabled(kw)) return;
   if(on) mat.EnableKeyword(kw); else mat.DisableKeyword(kw);
  }
 }
}
