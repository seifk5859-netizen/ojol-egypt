using UnityEngine;
namespace OjolEgypt.Core {
 // p225 HUGE LEAP 31 accessibility + options depth. One place every
 // system reads, backed by PlayerData so choices persist per save slot.
 public static class Accessibility {
  static PlayerData D=>SaveSystem.Data;
  public static float TextScale=>Mathf.Clamp(D.uiScale,0.85f,1.4f)*(D.bigText?1.18f:1f);
  public static bool Colourblind=>D.colorblindSafe;
  public static bool ReduceShake=>D.reduceShake;
  public static bool ReduceFlash=>D.reduceFlashing;
  public static bool Subtitles=>D.soundSubtitles;
  public static bool LeftHand=>D.leftHand;
  public static bool AutoAccelerate=>D.autoAccelerate;
  public static float SteeringAssist=>Mathf.Clamp01(D.steeringAssist);
  public static float ShakeScale=>ReduceShake?0.12f:1f;
  // Colourblind-safe (blue/orange, Okabe-Ito inspired) vs default amber/green.
  // Shape also differs in JobMarker (diamond pickup / sphere dropoff) so
  // colour is never the only signal.
  public static Color MarkerColor(bool pickup,bool urgent,float t){
   Color c=Colourblind
     ?(pickup?new Color(0.10f,0.45f,1f):new Color(1f,0.55f,0.05f))
     :(pickup?new Color(1f,0.72f,0.12f):new Color(0.35f,1f,0.45f));
   if(urgent){
     if(ReduceFlash) return Colourblind?new Color(0.85f,0.10f,0.45f):new Color(1f,0.30f,0.22f);
     c=Color.Lerp(c,new Color(1f,0.22f,0.18f),0.55f+0.45f*Mathf.Sin(t*8f));
   }
   return c; }
  // Sound subtitles: AudioManager reports meaningful sounds; UI shows them.
  public static event System.Action<string> OnSubtitle;
  public static string LastSubtitle{get;private set;}="";
  public static int SubtitleCount{get;private set;}
  public static void Subtitle(string text){
   if(!Subtitles||string.IsNullOrEmpty(text)) return;
   LastSubtitle=text; SubtitleCount++; OnSubtitle?.Invoke(text); }
  // Live text-size change: rescale every existing UI Text by ratio.
  public static void RescaleTexts(Transform root,float oldScale,float newScale){
   if(!root||oldScale<=0f||Mathf.Approximately(oldScale,newScale)) return;
   float r=newScale/oldScale;
   foreach(var t in root.GetComponentsInChildren<UnityEngine.UI.Text>(true)){
     t.fontSize=Mathf.Max(10,Mathf.RoundToInt(t.fontSize*r));
     if(t.resizeTextForBestFit) t.resizeTextMaxSize=t.fontSize; } } // p232 best-fit cap follows live scale
 }
}
