using UnityEngine;
namespace OjolEgypt.Core {
 public enum GraphicsQuality { Low=0, Medium=1, High=2 }
 // Phone performance: player-chosen quality preset (Low/Medium/High: shadows,
 // render resolution, LOD, cull distance, AA) as the CEILING, plus dynamic
 // resolution/quality scaling under it when fps sags. Target 60fps mid
 // Android, never below 30. Built-in RP, so QualitySettings apply directly.
 // Phase 20: hysteresis kept and a post-change COOLDOWN added (8s
 // after stepping down, 12s after stepping up, 5s after a preset
 // change) during which windows are counted but cannot flip the tier
 // again -- ResizeBuffers hitches and the fps rebound right after a
 // step-down were the two oscillation paths left. Up-threshold
 // 55 -> 56 (a phone hovering at 55-56 stays put), EMA softened
 // 0.5 -> 0.4, and a genuinely drowning phone (<27fps EMA) steps
 // down on ONE window instead of waiting two.
 // Phase 60: ApplyTier also drives ChunkCuller.shadowDist at 85% of
 // the effective (preset x tier) shadow distance -- traffic/ped
 // casters in the outer 15% of the shadow range are a few texels in
 // the last cascade but cost a shadow draw per batch per cascade.
 // Buildings/props/player keep casting to the full shadowDistance,
 // so the grounded look at play distance is unchanged; Low (shadow
 // distance 0) turns actor casting off entirely.
 // Phase 19C: adaptation is two-tier with hysteresis (2 bad windows to
 // step down, 3 good to step up, EMA fps, loading hitches ignored) so
 // it cannot oscillate; every tier/preset change also drives the
 // ChunkCuller + camera layer-cull distances (previously only Bootstrap
 // linked them once, so changing quality in Settings never moved the
 // culler, and the reduced tier never shrank draw distance).
 public class PerformanceManager : MonoBehaviour {
  public static PerformanceManager I { get; private set; }
  public Transform player; public float cullDistance=220f, shadowDistance=70f;
  public GraphicsQuality Current { get; private set; } = GraphicsQuality.Medium;
  public float ResScale { get; private set; } = 0.85f; // preset resolution scale
  // Phase 60, for tests/UI: shadow distance actually in force after
  // preset x tier, and the actor-caster cutoff derived from it.
  public float EffectiveShadowDistance { get; private set; }
  public float ActorShadowDistance { get; private set; }
  // Phase 208: presets now also move detail-LOD distance, texture
  // mipmap limit (memory/bandwidth) and frame-rate target (pacing/
  // battery), so Low/Medium/High are meaningfully different phones,
  // not just shadow toggles. Tier 2 (drowning) adds one mipmap level.
  public float DetailDistance { get; private set; }
  public int TextureMipmapLimit { get; private set; }
  float baseLodBias=0.85f;
  float baseDetailDist=125f; int baseMipmapLimit;
  float fpsTimer; int frames; float avgFps=60f;
  float warmup=3f; int lowWindows, highWindows; // phase19C hysteresis
  float tierCooldown; // phase20: no tier flip right after a flip
  Systems.ChunkCuller culler;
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
    Current=q; SaveSystem.Data.graphicsQuality=(int)q; // re-adapt under new ceiling
    switch(q){
     case GraphicsQuality.Low: // weakest phones / battery saver
      ResScale=0.65f; cullDistance=150f; shadowDistance=0f; baseLodBias=0.6f;
      baseDetailDist=85f; baseMipmapLimit=2; // quarter-res textures
      Application.targetFrameRate=30; // stable 30 beats stuttery 60
      QualitySettings.shadows=ShadowQuality.Disable; QualitySettings.shadowCascades=0;
      QualitySettings.shadowResolution=ShadowResolution.Low;
      QualitySettings.antiAliasing=0; QualitySettings.anisotropicFiltering=AnisotropicFiltering.Disable;
      QualitySettings.pixelLightCount=0; break;
     case GraphicsQuality.High:
      ResScale=1f; cullDistance=240f; shadowDistance=85f; baseLodBias=1.2f;
      baseDetailDist=165f; baseMipmapLimit=0;
      Application.targetFrameRate=60;
      QualitySettings.shadows=ShadowQuality.All; QualitySettings.shadowCascades=4;
      QualitySettings.shadowResolution=ShadowResolution.High;
      QualitySettings.antiAliasing=4; QualitySettings.anisotropicFiltering=AnisotropicFiltering.ForceEnable;
      QualitySettings.pixelLightCount=2; break;
     default: // Medium: the shipped default balance
      ResScale=0.85f; cullDistance=195f; shadowDistance=55f; baseLodBias=0.85f;
      baseDetailDist=125f; baseMipmapLimit=0;
      Application.targetFrameRate=60;
      QualitySettings.shadows=ShadowQuality.HardOnly; QualitySettings.shadowCascades=2;
      QualitySettings.shadowResolution=ShadowResolution.Medium;
      QualitySettings.antiAliasing=2; QualitySettings.anisotropicFiltering=AnisotropicFiltering.Enable;
      QualitySettings.pixelLightCount=1; break;
    }
    if(Application.isBatchMode) QualitySettings.shadows=ShadowQuality.Disable; // headless tests stay fast
    lowWindows=highWindows=0;
    ApplyTier(0); // full preset; adaptation steps down from here
    tierCooldown=5f; // let the new preset settle before judging it
  }
  // One place that pushes a tier (0 full / 1 reduced / 2 minimal) to
  // buffers, shadows, LOD, camera culling AND the chunk culler, so
  // they can never disagree. Only called on tier CHANGE (ResizeBuffers
  // reallocates render targets = hitch if done per second).
  void ApplyTier(int t){
    tier=t;
    float res=t==0?ResScale:t==1?Mathf.Max(0.5f,ResScale*0.8f)
                                 :Mathf.Max(0.45f,ResScale*0.65f);
    float cull=cullDistance*(t==0?1f:t==1?0.85f:0.72f);
    ScalableBufferManager.ResizeBuffers(res,res);
    EffectiveShadowDistance=shadowDistance*(t==0?1f:t==1?0.65f:0.4f);
    ActorShadowDistance=EffectiveShadowDistance*0.85f;
    QualitySettings.shadowDistance=EffectiveShadowDistance;
    QualitySettings.lodBias=baseLodBias*(t==0?1f:t==1?0.75f:0.55f);
    DetailDistance=baseDetailDist*(t==0?1f:t==1?0.85f:0.7f);
    TextureMipmapLimit=baseMipmapLimit+(t==2?1:0);
    QualitySettings.globalTextureMipmapLimit=TextureMipmapLimit;
    var cam=Camera.main;
    if(cam){ cam.allowDynamicResolution=true; cam.farClipPlane=Mathf.Max(cull+35f,470f); // p33 sky layer (clouds/horizon, layer 31) lives past chunk cull
      var lcd=new float[32];
      for(int i=0;i<32;i++) lcd[i]=cull;
      lcd[31]=520f;
      cam.layerCullDistances=lcd; }
    if(!culler) culler=FindFirstObjectByType<Systems.ChunkCuller>();
    if(culler){ culler.chunkDist=cull;
      culler.actorDist=Mathf.Min(124f,cull-35f); // p261 actor LOD cap (8 districts)
      culler.shadowDist=ActorShadowDistance;
      culler.detailDist=DetailDistance; }
  }
  void Update(){
    float dt=Time.unscaledDeltaTime;
    if(tierCooldown>0f) tierCooldown-=dt;
    if(warmup>0f){ warmup-=dt; return; } // scene load hitch != slow phone
    if(dt>0.25f) return; // pause / focus loss frame, not a perf signal
    frames++; fpsTimer+=dt;
    if(fpsTimer>=1f){
      float inst=frames/fpsTimer; frames=0; fpsTimer=0f;
      avgFps=avgFps*0.6f+inst*0.4f; // EMA: one bad second cannot flip tier
      Adapt(); }
  }
  int tier; // 0 full, 1 reduced, 2 minimal (under the preset ceiling)
  public int Tier=>tier;
  void Adapt(){
    if(tierCooldown>0f){ lowWindows=highWindows=0; return; } // settle first
    if(avgFps<38f){ lowWindows++; highWindows=0;
      // <27fps is drowning: one window is enough evidence
      if((lowWindows>=2||avgFps<27f)&&tier<2){
        lowWindows=0; ApplyTier(tier+1); tierCooldown=8f; } }
    else if(avgFps>56f){ highWindows++; lowWindows=0;
      if(highWindows>=3&&tier>0){
        highWindows=0; ApplyTier(tier-1); tierCooldown=12f; } }
    else { lowWindows=highWindows=0; } // dead band 38..56: hold tier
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
