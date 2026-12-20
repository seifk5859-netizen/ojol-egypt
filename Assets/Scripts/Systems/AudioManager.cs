using System.Collections.Generic; using UnityEngine;
using OjolEgypt.AI; using OjolEgypt.Core; using OjolEgypt.Vehicle;
namespace OjolEgypt.Systems {
 // Phase 7C sound polish on top of the settings volumes:
 //  - engine pitch follows speed AND throttle (blips at a standstill), fades
 //    out when the tank is empty or the player walks away from the bike
 //  - ambience zones: market-street loop crossfades in near the market column
 //    (x=39) and the city bed ducks; a quiet zone around the mosque block
 //    (-39,117, phase 7A landmark) ducks both beds instead of faking a call
 //  - spatial one-shot pool for traffic horns (distance-attenuated, clip and
 //    pitch by vehicle kind); UI accept/decline/offer-ping one-shots
 //  - clip cache (no Resources.Load per Play call)
 public class AudioManager : MonoBehaviour {
  public static AudioManager I;
  public MotorbikeController bike; public Transform player;
  AudioSource engine, ambient, market, sfx;
  readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
  readonly List<AudioSource> pool=new List<AudioSource>(); int poolNext;
  float zoneTimer, marketK, quietK;
  static readonly Vector3 MosqueAt=new Vector3(-39f,0f,117f);
  const float MarketX=39f;
  void Awake(){ I=this; if(Application.isBatchMode) return;
   engine=Src("engine_loop",true,0f); ambient=Src("ambient_city_loop",true,0.35f);
   market=Src("market_ambience_loop",true,0f); sfx=Src(null,false,0.9f);
   for(int i=0;i<6;i++){ var holder=new GameObject("SpatialSfx"+i);
     holder.transform.SetParent(transform,false);
     var s=holder.AddComponent<AudioSource>();
     s.spatialBlend=1f; s.rolloffMode=AudioRolloffMode.Logarithmic;
     s.minDistance=6f; s.maxDistance=90f; s.dopplerLevel=0.35f; pool.Add(s); }
   if(engine.clip) engine.Play();
   if(ambient.clip) ambient.Play();
   if(market.clip) market.Play();
   ApplyVolumes(); }
  void Start(){ SaveSystem.EnsureLoaded(); ApplyVolumes(); } // persisted volumes (save loads after Awake)
  // Settings sliders: music = ambience beds, SFX = one-shots + engine + horns.
  // Zone crossfade factors are applied in Update; this sets the base levels.
  public void ApplyVolumes(){ var d=SaveSystem.Data;
   if(ambient) ambient.volume=0.35f*d.musicVolume*(1f-0.55f*marketK)*(1f-0.6f*quietK);
   if(market) market.volume=0.55f*d.musicVolume*marketK*(1f-0.7f*quietK);
   if(sfx) sfx.volume=d.sfxVolume; }
  AudioClip Clip(string name){ if(name==null) return null;
   if(!clips.TryGetValue(name,out var c)){ c=Resources.Load<AudioClip>("Audio/"+name); clips[name]=c; }
   return c; }
  AudioSource Src(string clip,bool loop,float vol){ var s=gameObject.AddComponent<AudioSource>();
   s.loop=loop; s.volume=vol; s.spatialBlend=0f; s.clip=Clip(clip); return s; }
  void Update(){ if(Application.isBatchMode||!engine) return;
   var d=SaveSystem.Data;
   if(bike&&engine.clip){
     float k=Mathf.Clamp01(bike.SpeedKmh/110f);
     float throttle=Mathf.Abs(bike.ThrottleInput);
     // pitch: idle putt + speed + throttle blip; volume likewise, but the
     // engine dies with an empty tank and fades as you walk away from it
     float targetPitch=0.72f+k*1.05f+throttle*0.38f*(1f-k);
     engine.pitch=Mathf.Lerp(engine.pitch,targetPitch,Time.deltaTime*5f);
     float distFade=1f;
     if(player) distFade=Mathf.Clamp01(1.15f-Vector3.Distance(player.position,bike.transform.position)/45f);
     float targetVol=d.fuel>0f?(0.10f+k*0.42f+throttle*0.18f)*d.sfxVolume*distFade:0f;
     engine.volume=Mathf.Lerp(engine.volume,targetVol,Time.deltaTime*3.5f);
   }
   // ambience zones, re-evaluated 4x/s and crossfaded smoothly
   zoneTimer-=Time.deltaTime;
   if(zoneTimer<=0f){ zoneTimer=0.25f;
     Vector3 p=player?player.position:(bike?bike.transform.position:Vector3.zero);
     float marketDist=Mathf.Abs(p.x-MarketX);           // market column runs the city's length
     float targetMarket=Mathf.Clamp01(1f-(marketDist-18f)/55f);
     float mosqueDist=Vector3.Distance(new Vector3(p.x,0,p.z),MosqueAt);
     float targetQuiet=Mathf.Clamp01(1f-(mosqueDist-25f)/45f);
     marketK=Mathf.MoveTowards(marketK,targetMarket,0.25f*0.35f);
     quietK=Mathf.MoveTowards(quietK,targetQuiet,0.25f*0.35f);
     ApplyVolumes();
   }
  }
  public void Play(string name,float vol=1f){ if(Application.isBatchMode||sfx==null) return;
   var c=Clip(name); if(c) sfx.PlayOneShot(c,vol); }
  // Spatial one-shot at a world position (traffic horns etc.).
  public void PlayAt(Vector3 pos,string name,float vol=1f,float pitch=1f){
   if(Application.isBatchMode||pool.Count==0) return;
   var c=Clip(name); if(!c) return;
   // cheap distance cull: beyond maxDistance it would be inaudible anyway
   Vector3 ear=player?player.position:(bike?bike.transform.position:Vector3.zero);
   if(Vector3.Distance(ear,pos)>95f) return;
   var s=pool[poolNext++%pool.Count];
   s.transform.position=pos; s.clip=c; s.pitch=pitch;
   s.volume=vol*SaveSystem.Data.sfxVolume; s.Play(); }
  public void TrafficHorn(Vector3 pos,VehicleKind kind){
   switch(kind){
    case VehicleKind.TukTuk: PlayAt(pos,"horn_tuktuk",0.8f,Random.Range(0.95f,1.08f)); break;
    case VehicleKind.Microbus: PlayAt(pos,"horn_tuktuk",1f,Random.Range(0.72f,0.82f)); break;
    case VehicleKind.Truck: PlayAt(pos,"horn_car",1f,Random.Range(0.78f,0.88f)); break;
    case VehicleKind.Police: PlayAt(pos,"horn_car",0.9f,Random.Range(1.05f,1.15f)); break;
    default: PlayAt(pos,"horn_car",0.85f,Random.Range(0.92f,1.1f)); break;
   } }
  public void Horn()=>Play("horn"); public void Click()=>Play("ui_click");
  public void Accept()=>Play("ui_accept"); public void Decline()=>Play("ui_decline",0.9f);
  public void OfferPing()=>Play("offer_ping",0.8f);
  public void Pickup()=>Play("pickup_chime"); public void Cash(){ Play("cash"); Play("delivery_success"); }
 }
}
