using UnityEngine; using OjolEgypt.Vehicle;
namespace OjolEgypt.Systems {
 public class AudioManager : MonoBehaviour {
  public static AudioManager I; AudioSource engine, ambient, sfx; public MotorbikeController bike;
  void Awake(){ I=this; if(Application.isBatchMode) return;
   engine=Src("engine_loop",true,0.0f); ambient=Src("ambient_city_loop",true,0.35f); sfx=Src(null,false,0.9f);
   if(engine.clip) engine.Play(); if(ambient.clip) ambient.Play(); }
  AudioSource Src(string clip,bool loop,float vol){ var s=gameObject.AddComponent<AudioSource>();
   s.loop=loop; s.volume=vol; s.spatialBlend=0f; if(clip!=null) s.clip=Resources.Load<AudioClip>("Audio/"+clip); return s; }
  void Update(){ if(Application.isBatchMode) return; if(bike&&engine.clip){ float k=Mathf.Clamp01(bike.SpeedKmh/110f);
   engine.pitch=0.75f+k*1.1f; engine.volume=Mathf.Lerp(engine.volume,0.12f+k*0.5f,Time.deltaTime*3f); } }
  public void Play(string name){ if(Application.isBatchMode||sfx==null) return; var c=Resources.Load<AudioClip>("Audio/"+name); if(c) sfx.PlayOneShot(c); }
  public void Horn()=>Play("horn"); public void Click()=>Play("ui_click");
  public void Pickup()=>Play("pickup_chime"); public void Cash(){ Play("cash"); Play("delivery_success"); }
 }
}
