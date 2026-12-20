using UnityEngine;
namespace OjolEgypt.Core {
 // Phone performance: dynamic resolution + quality scaling, distance culling,
 // capped shadows. Target 60fps mid Android, never below 30.
 public class PerformanceManager : MonoBehaviour {
  public Transform player; public float cullDistance=220f, shadowDistance=70f;
  float fpsTimer; int frames; float avgFps=60f;
  void Awake(){
    QualitySettings.vSyncCount=0; if(Application.isBatchMode){ QualitySettings.shadows=ShadowQuality.Disable; cullDistance=170f; } Application.targetFrameRate=60;
    QualitySettings.shadowDistance=shadowDistance;
    QualitySettings.shadowCascades=2; QualitySettings.anisotropicFiltering=AnisotropicFiltering.Enable;
    var cam=Camera.main; if(cam){ cam.farClipPlane=cullDistance+60f; cam.layerCullDistances=new float[32];
      for(int i=0;i<32;i++) cam.layerCullDistances[i]=cullDistance; }
  }
  void Update(){
    frames++; fpsTimer+=Time.unscaledDeltaTime;
    if(fpsTimer>=1f){ avgFps=frames/fpsTimer; frames=0; fpsTimer=0f; Adapt(); }
  }
  int tier=-1; // -1 unknown, 0 full, 1 reduced; only touch buffers/quality on tier CHANGE
  void Adapt(){ // (ResizeBuffers every second reallocates render targets = hitch)
    if(avgFps<38f&&tier!=1){ tier=1; // step down: resolution, shadows, LOD bias
      ScalableBufferManager.ResizeBuffers(0.75f,0.75f);
      QualitySettings.shadowDistance=45f; QualitySettings.lodBias=0.7f;
      if(Camera.main) Camera.main.farClipPlane=200f;
    } else if(avgFps>55f&&tier!=0){ tier=0;
      ScalableBufferManager.ResizeBuffers(1f,1f);
      QualitySettings.shadowDistance=shadowDistance; QualitySettings.lodBias=1f;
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
