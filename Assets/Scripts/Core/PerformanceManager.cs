using UnityEngine;
namespace OjolEgypt.Core {
 public enum GraphicsQuality { Low=0, Medium=1, High=2 }
 // Phone performance: player-chosen quality preset (Low/Medium/High: shadows,
 // render resolution, LOD, cull distance, AA) as the CEILING, plus dynamic
 // resolution/quality scaling under it when fps sags. Target 60fps mid
 // Android, never below 30. Built-in RP, so QualitySettings apply directly.
 public class PerformanceManager : MonoBehaviour {
  public static PerformanceManager I { get; private set; }
  public Transform player; public float cullDistance=220f, shadowDistance=70f;
  public GraphicsQuality Current { get; private set; } = GraphicsQuality.Medium;
  public float ResScale { get; private set; } = 0.85f; // preset resolution scale
  float baseLodBias=0.85f;
  float fpsTimer; int frames; float avgFps=60f;
  void Awake(){
    I=this;
    QualitySettings.vSyncCount=0; Application.targetFrameRate=60;
    var cam=Camera.main; if(cam) cam.allowDynamicResolution=true; // ScalableBufferManager needs this
    ApplyQuality((GraphicsQuality)Mathf.Clamp(SaveSystem.Data.graphicsQuality,0,2));
  }
  void Start(){ // save may load after Awake (GameManager.Start): re-apply persisted preset
    SaveSystem.EnsureLoaded();
    ApplyQuality((GraphicsQuality)Mathf.Clamp(SaveSystem.Data.graphicsQuality,0,2));
  }
  void OnDestroy(){ if(I==this) I=null; }
  // Applies a preset immediately and remembers it in the save data (caller saves).
  public void ApplyQuality(GraphicsQuality q){
    Current=q; SaveSystem.Data.graphicsQuality=(int)q; tier=-1; // re-adapt under new ceiling
    switch(q){
     case GraphicsQuality.Low: // weakest phones / battery saver
      ResScale=0.65f; cullDistance=150f; shadowDistance=0f; baseLodBias=0.6f;
      QualitySettings.shadows=ShadowQuality.Disable; QualitySettings.shadowCascades=0;
      QualitySettings.shadowResolution=ShadowResolution.Low;
      QualitySettings.antiAliasing=0; QualitySettings.anisotropicFiltering=AnisotropicFiltering.Disable;
      QualitySettings.pixelLightCount=0; break;
     case GraphicsQuality.High:
      ResScale=1f; cullDistance=240f; shadowDistance=85f; baseLodBias=1.2f;
      QualitySettings.shadows=ShadowQuality.All; QualitySettings.shadowCascades=4;
      QualitySettings.shadowResolution=ShadowResolution.High;
      QualitySettings.antiAliasing=4; QualitySettings.anisotropicFiltering=AnisotropicFiltering.ForceEnable;
      QualitySettings.pixelLightCount=2; break;
     default: // Medium: the shipped default balance
      ResScale=0.85f; cullDistance=195f; shadowDistance=55f; baseLodBias=0.85f;
      QualitySettings.shadows=ShadowQuality.HardOnly; QualitySettings.shadowCascades=2;
      QualitySettings.shadowResolution=ShadowResolution.Medium;
      QualitySettings.antiAliasing=2; QualitySettings.anisotropicFiltering=AnisotropicFiltering.Enable;
      QualitySettings.pixelLightCount=1; break;
    }
    if(Application.isBatchMode) QualitySettings.shadows=ShadowQuality.Disable; // headless tests stay fast
    QualitySettings.shadowDistance=shadowDistance;
    QualitySettings.lodBias=baseLodBias;
    ScalableBufferManager.ResizeBuffers(ResScale,ResScale);
    var cam=Camera.main;
    if(cam){ cam.allowDynamicResolution=true; cam.farClipPlane=cullDistance+60f;
      cam.layerCullDistances=new float[32];
      for(int i=0;i<32;i++) cam.layerCullDistances[i]=cullDistance; }
  }
  void Update(){
    frames++; fpsTimer+=Time.unscaledDeltaTime;
    if(fpsTimer>=1f){ avgFps=frames/fpsTimer; frames=0; fpsTimer=0f; Adapt(); }
  }
  int tier=-1; // -1 unknown, 0 full, 1 reduced; only touch buffers/quality on tier CHANGE
  void Adapt(){ // (ResizeBuffers every second reallocates render targets = hitch)
    if(avgFps<38f&&tier!=1){ tier=1; // step down under the preset ceiling
      float s=Mathf.Max(0.5f,ResScale*0.8f);
      ScalableBufferManager.ResizeBuffers(s,s);
      QualitySettings.shadowDistance=shadowDistance*0.65f;
      QualitySettings.lodBias=baseLodBias*0.75f;
      if(Camera.main) Camera.main.farClipPlane=cullDistance*0.85f+40f;
    } else if(avgFps>55f&&tier!=0){ tier=0; // back up to the chosen preset, never above
      ScalableBufferManager.ResizeBuffers(ResScale,ResScale);
      QualitySettings.shadowDistance=shadowDistance; QualitySettings.lodBias=baseLodBias;
      if(Camera.main) Camera.main.farClipPlane=cullDistance+60f;
    }
  }
  public float AvgFps=>avgFps;
 }
 // Simple pool to avoid Instantiate/Destroy spikes (traffic, peds, effects).
 public class Pool<T> where T:Component {
  readonly System.Collections.Generic.Queue<T> q=new System.Collections.Generic.Queue<T>();
  readonly System.Func<T> factory;
  public Pool(System.Func<T> f){ factory=f; }
  public T Get(){ T t=null; while(q.Count>0&&t==null) t=q.Dequeue(); // skip destroyed entries
   if(t==null) t=factory(); if(t==null) return null; t.gameObject.SetActive(true); return t; }
  public void Release(T t){ if(t==null||q.Contains(t)) return; // double-release would hand one object to two users
   t.gameObject.SetActive(false); q.Enqueue(t); }
 }
}
