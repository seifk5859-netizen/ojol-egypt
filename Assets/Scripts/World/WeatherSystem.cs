using UnityEngine;
namespace OjolEgypt.World {
 public enum WeatherKind { Clear, Cloudy, Rain, Dust }
 // Slow-cycling weather: fog + camera tint + sun dim + rain/dust particles that
 // follow the player. GripMultiplier is read by MotorbikeController (wet/sandy road).
 public class WeatherSystem : MonoBehaviour {
  public static WeatherSystem I;
  public WeatherKind Current { get; private set; } = WeatherKind.Clear;
  public Transform player; public Camera cam;
  public float GripMultiplier => Current switch{ WeatherKind.Rain=>0.62f, WeatherKind.Dust=>0.8f, WeatherKind.Cloudy=>0.95f, _=>1f };
  public float SunDim => Current switch{ WeatherKind.Rain=>0.45f, WeatherKind.Dust=>0.6f, WeatherKind.Cloudy=>0.7f, _=>1f };
  public bool IsRain => Current==WeatherKind.Rain;
  float nextChange; ParticleSystem rain, dust; Color bgTarget=new Color(.55f,.75f,.92f);
  void Awake(){ I=this; rain=MakeParticles("Rain",700,0.035f,new Color(.75f,.85f,1f,.55f),new Vector3(1.5f,-22f,0),true);
   dust=MakeParticles("Dust",160,0.55f,new Color(.85f,.72f,.5f,.28f),new Vector3(9f,-0.6f,2.5f),false);
   nextChange=Time.time+Random.Range(75f,150f); Apply(false); }
  void Update(){
   if(Time.time>nextChange){ nextChange=Time.time+Random.Range(90f,180f); SetWeather(Pick()); }
   if(player){ Vector3 p=player.position+Vector3.up*(Current==WeatherKind.Rain?17f:7f);
    rain.transform.position=p; dust.transform.position=p; }
   if(cam) cam.backgroundColor=Color.Lerp(cam.backgroundColor,bgTarget,Time.deltaTime*0.5f);
  }
  WeatherKind Pick(){ float r=Random.value; // Egypt: dust more likely than rain
   var k=r<0.5f?WeatherKind.Clear:r<0.74f?WeatherKind.Cloudy:r<0.88f?WeatherKind.Dust:WeatherKind.Rain;
   return k==Current?WeatherKind.Clear:k; }
  public void SetWeather(WeatherKind k){ if(k==Current) return; Current=k; Apply(true); }
  void Apply(bool toast){
   RenderSettings.fog=true; // always some haze; DayCycle owns fog colour RenderSettings.fogMode=FogMode.Linear;
   switch(Current){
    case WeatherKind.Cloudy: Fog(new Color(.62f,.68f,.74f),70f,340f); bgTarget=new Color(.62f,.68f,.74f); break;
    case WeatherKind.Rain:   Fog(new Color(.45f,.52f,.6f),25f,190f);  bgTarget=new Color(.45f,.52f,.6f); break;
    case WeatherKind.Dust:   Fog(new Color(.82f,.68f,.47f),18f,150f); bgTarget=new Color(.82f,.68f,.47f); break;
    default: Fog(new Color(.78f,.84f,.90f),170f,560f); bgTarget=new Color(.55f,.75f,.92f); break;
   }
   SetEmitting(rain,Current==WeatherKind.Rain); SetEmitting(dust,Current==WeatherKind.Dust);
   if(toast&&UI.Toast.I) UI.Toast.I.Show(Current switch{
    WeatherKind.Rain=>"الدنيا بتمطر 🌧️ خلي بالك، الطريق بيزحلق",
    WeatherKind.Dust=>"عاصفة ترابية 🌪️ الرؤية وحشة، هدّي السرعة",
    WeatherKind.Cloudy=>"الجو غيّم ☁️", _=>"الجو صفا ☀️"});
  }
  static void Fog(Color c,float start,float end){ RenderSettings.fogColor=c; RenderSettings.fogStartDistance=start; RenderSettings.fogEndDistance=end; }
  static void SetEmitting(ParticleSystem ps,bool on){ if(!ps) return;
   var em=ps.emission; em.enabled=on; if(on&&!ps.isPlaying) ps.Play(); }
  ParticleSystem MakeParticles(string name,int rate,float size,Color color,Vector3 vel,bool stretch){
   var go=new GameObject(name); go.transform.SetParent(transform,false);
   var ps=go.AddComponent<ParticleSystem>();
   var main=ps.main; main.loop=true; main.startLifetime=stretch?0.85f:3.2f; main.startSpeed=0f;
   main.startSize=size; main.startColor=color; main.maxParticles=rate*2;
   main.simulationSpace=ParticleSystemSimulationSpace.World;
   var em=ps.emission; em.rateOverTime=rate; em.enabled=false;
   var shape=ps.shape; shape.shapeType=ParticleSystemShapeType.Box; shape.scale=new Vector3(46f,2f,46f);
   var velMod=ps.velocityOverLifetime; velMod.enabled=true;
   velMod.x=new ParticleSystem.MinMaxCurve(vel.x); velMod.y=new ParticleSystem.MinMaxCurve(vel.y); velMod.z=new ParticleSystem.MinMaxCurve(vel.z);
   var rend=go.GetComponent<ParticleSystemRenderer>();
   rend.material=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")??Shader.Find("Particles/Standard Unlit"));
   rend.material.color=color; if(rend.material.HasProperty("_BaseColor")) rend.material.SetColor("_BaseColor",color); rend.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   if(stretch){ rend.renderMode=ParticleSystemRenderMode.Stretch; rend.velocityScale=0.06f; rend.lengthScale=1.6f; }
   return ps;
  }
 }
}
