using System.Collections.Generic; using UnityEngine;
using OjolEgypt.AI; using OjolEgypt.Core; using OjolEgypt.Player; using OjolEgypt.Vehicle;
namespace OjolEgypt.Systems {
 // Phase 13 sound: procedural synth layers on top of the Resources clips
 // (which still play when present; every named sound also has a generated
 // fallback so nothing is ever silent if a clip goes missing).
 //  - engine = recorded loop + generated low putt (firing-rate AM harmonics)
 //    + generated high whine; pitch/volume follow speed AND throttle, die
 //    with an empty tank, fade as you walk away; wind loop grows with speed
 //  - brake squeal + tyre skid loops driven by BrakeInput/HandbrakeOn/speed
 //  - pickup = two-note chime, dropoff/cash = coin arpeggio + success chord,
 //    offer = soft ping, UI click/accept/decline = generated blips
 //  - market crowd = generated babble loop crossfaded near the market column
 //  - mosque quiet zone: beds duck and a very soft, slow ambient pad tone
 //    fades in (plain sine partials, no voice, no call imitation)
 //  - footsteps on foot, collision thud when bike health drops, low-fuel
 //    warning beeps, lights-toggle click, spatial traffic-horn pool
 // Volumes still come from settings (music = ambience beds, SFX = rest).
 public class AudioManager : MonoBehaviour {
  public static AudioManager I;
  public MotorbikeController bike; public Transform player;
  AudioSource engine, engineLow, engineHigh, wind, brakeSqueal, skid;
  AudioSource ambient, market, crowd, mosquePad, sfx;
  readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
  readonly List<AudioSource> pool=new List<AudioSource>(); int poolNext;
  float zoneTimer, marketK, quietK, prevHealth=-1f, stepAccum, prevFuel=100f;
  bool prevLights; Vector3 prevPlayerPos; bool prevPosValid;
  static readonly Vector3 MosqueAt=new Vector3(-39f,0f,117f);
  const float MarketX=39f;
  const int SR=22050;

  void Awake(){ I=this; if(Application.isBatchMode) return;
   engine=Src("engine_loop",true,0f);
   engineLow=ProcSrc(EnginePutt(),true,0f);
   engineHigh=ProcSrc(EngineWhine(),true,0f);
   wind=ProcSrc(WindLoop(),true,0f);
   brakeSqueal=ProcSrc(SquealLoop(),true,0f);
   skid=ProcSrc(SkidLoop(),true,0f);
   ambient=Src("ambient_city_loop",true,0.35f);
   market=Src("market_ambience_loop",true,0f);
   crowd=ProcSrc(CrowdLoop(),true,0f);
   mosquePad=ProcSrc(PadLoop(),true,0f);
   sfx=Src(null,false,0.9f);
   for(int i=0;i<6;i++){ var holder=new GameObject("SpatialSfx"+i);
     holder.transform.SetParent(transform,false);
     var s=holder.AddComponent<AudioSource>();
     s.spatialBlend=1f; s.rolloffMode=AudioRolloffMode.Logarithmic;
     s.minDistance=6f; s.maxDistance=90f; s.dopplerLevel=0.35f; pool.Add(s); }
   foreach(var s in new[]{engine,engineLow,engineHigh,wind,brakeSqueal,skid,
                          ambient,market,crowd,mosquePad})
     if(s&&s.clip) s.Play();
   ApplyVolumes(); }
  void Start(){ SaveSystem.EnsureLoaded(); ApplyVolumes();
   prevHealth=SaveSystem.Data.bikeHealth; prevFuel=SaveSystem.Data.fuel;
   if(bike) prevLights=bike.LightsOn; }
  // Settings sliders: music = ambience beds, SFX = one-shots + engine + horns.
  // Zone crossfade factors are applied in Update; this sets the base levels.
  public void ApplyVolumes(){ var d=SaveSystem.Data;
   if(ambient) ambient.volume=0.35f*d.musicVolume*(1f-0.55f*marketK)*(1f-0.6f*quietK);
   if(market) market.volume=0.55f*d.musicVolume*marketK*(1f-0.7f*quietK);
   if(crowd) crowd.volume=0.34f*d.musicVolume*marketK*(1f-0.75f*quietK);
   if(mosquePad) mosquePad.volume=0.10f*d.musicVolume*quietK;
   if(sfx) sfx.volume=d.sfxVolume; }
  AudioClip Clip(string name){ if(name==null) return null;
   if(!clips.TryGetValue(name,out var c)){
     c=Resources.Load<AudioClip>("Audio/"+name)??Procedural(name);
     clips[name]=c; }
   return c; }
  AudioSource Src(string clip,bool loop,float vol){ var s=gameObject.AddComponent<AudioSource>();
   s.loop=loop; s.volume=vol; s.spatialBlend=0f; s.clip=Clip(clip); return s; }
  AudioSource ProcSrc(AudioClip clip,bool loop,float vol){
   var s=gameObject.AddComponent<AudioSource>();
   s.loop=loop; s.volume=vol; s.spatialBlend=0f; s.clip=clip; return s; }

  void Update(){ if(Application.isBatchMode||!engine) return;
   var d=SaveSystem.Data; float dt=Time.deltaTime;
   if(bike){
     float k=Mathf.Clamp01(bike.SpeedKmh/110f);
     float throttle=Mathf.Abs(bike.ThrottleInput);
     float distFade=1f;
     if(player) distFade=Mathf.Clamp01(1.15f-Vector3.Distance(player.position,bike.transform.position)/45f);
     float alive=d.fuel>0f?1f:0f;
     // recorded loop sits under the generated layers
     float targetPitch=0.72f+k*1.05f+throttle*0.38f*(1f-k);
     engine.pitch=Mathf.Lerp(engine.pitch,targetPitch,dt*5f);
     engine.volume=Mathf.Lerp(engine.volume,
       alive*(0.05f+k*0.20f+throttle*0.08f)*d.sfxVolume*distFade,dt*3.5f);
     // low putt: pitch tracks rpm, loudest at idle/low speed
     engineLow.pitch=Mathf.Lerp(engineLow.pitch,
       0.8f+k*1.5f+throttle*0.45f*(1f-k),dt*6f);
     engineLow.volume=Mathf.Lerp(engineLow.volume,
       alive*(0.16f+throttle*0.14f)*(1f-k*0.55f)*d.sfxVolume*distFade,dt*4f);
     // high whine takes over as speed builds
     engineHigh.pitch=Mathf.Lerp(engineHigh.pitch,0.7f+k*1.3f,dt*5f);
     engineHigh.volume=Mathf.Lerp(engineHigh.volume,
       alive*k*k*0.13f*d.sfxVolume*distFade,dt*4f);
     wind.pitch=0.8f+k*0.7f;
     wind.volume=Mathf.Lerp(wind.volume,
       Mathf.Pow(k,1.6f)*0.30f*d.sfxVolume*distFade,dt*2.5f);
     // brakes: squeal under firm braking at speed, skid on handbrake slides
     float squealK=bike.BrakeInput&&bike.SpeedKmh>18f
       ?Mathf.Clamp01((bike.SpeedKmh-18f)/50f):0f;
     brakeSqueal.pitch=0.9f+k*0.5f;
     brakeSqueal.volume=Mathf.Lerp(brakeSqueal.volume,
       squealK*0.10f*d.sfxVolume*distFade,dt*10f);
     float skidK=bike.HandbrakeOn&&bike.SpeedKmh>22f
       ?Mathf.Clamp01((bike.SpeedKmh-22f)/45f):0f;
     skid.volume=Mathf.Lerp(skid.volume,skidK*0.20f*d.sfxVolume*distFade,dt*8f);
     if(bike.LightsOn!=prevLights){ prevLights=bike.LightsOn; Click(); }
   }
   // collision thud: bike health only drops on impacts
   if(prevHealth>=0f&&d.bikeHealth<prevHealth-1.5f)
     PlayProc("thud",Mathf.Clamp01((prevHealth-d.bikeHealth)/18f)+0.35f);
   prevHealth=d.bikeHealth;
   // low-fuel warnings at 15% and 5%
   if((prevFuel>15f&&d.fuel<=15f)||(prevFuel>5f&&d.fuel<=5f))
     PlayProc("fuel_warn",0.8f);
   prevFuel=d.fuel;
   // footsteps while on foot (stride-length accumulator)
   if(player){
     if(prevPosValid){
       Vector3 delta=player.position-prevPlayerPos; delta.y=0f;
       var pc=player.GetComponent<PlayerController>();
       if(pc&&!pc.Riding){
         stepAccum+=delta.magnitude;
         float stride=delta.magnitude/Mathf.Max(dt,0.001f)>3.6f?2.1f:1.35f;
         if(stepAccum>stride){ stepAccum=0f;
           PlayProc("step",Random.Range(0.5f,0.8f),Random.Range(0.9f,1.12f)); }
       } else stepAccum=0f;
     }
     prevPlayerPos=player.position; prevPosValid=true;
   }
   // ambience zones, re-evaluated 4x/s and crossfaded smoothly
   zoneTimer-=dt;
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
  void PlayProc(string name,float vol=1f,float pitch=1f){
   if(Application.isBatchMode||sfx==null) return;
   if(!clips.TryGetValue("proc:"+name,out var c)){
     c=Procedural(name); clips["proc:"+name]=c; }
   if(c){ float old=sfx.pitch; sfx.pitch=pitch;
     sfx.PlayOneShot(c,vol); sfx.pitch=old; } }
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
  public void Horn(){ Play("horn"); PlayProc("horn_layer",0.5f); }
  public void Click(){ Play("ui_click"); }
  public void Accept(){ Play("ui_accept"); PlayProc("accept_layer",0.45f); }
  public void Decline(){ Play("ui_decline",0.9f); }
  public void OfferPing(){ Play("offer_ping",0.8f); PlayProc("ping_layer",0.35f); }
  public void Pickup(){ Play("pickup_chime"); PlayProc("pickup_layer",0.55f); }
  public void Cash(){ Play("cash"); Play("delivery_success");
                      PlayProc("coins",0.7f); }

  // ---- procedural synth ----------------------------------------------------
  // All clips are generated once and cached. Loop clips use whole-cycle
  // frequencies / crossfaded noise so they loop without clicks.
  static AudioClip Make(string name,float seconds,System.Func<float,float> fn){
   int n=Mathf.Max(1,(int)(seconds*SR));
   var data=new float[n];
   for(int i=0;i<n;i++) data[i]=Mathf.Clamp(fn(i/(float)SR),-1f,1f);
   var clip=AudioClip.Create(name,n,1,SR,false);
   clip.SetData(data,0); return clip; }
  static float Env(float t,float attack,float decay)=>
    Mathf.Clamp01(t/Mathf.Max(attack,0.001f))*Mathf.Exp(-t/Mathf.Max(decay,0.01f));
  static float Note(float t,float start,float freq,float decay,float amp=1f){
   float lt=t-start; if(lt<0f) return 0f;
   return amp*Env(lt,0.008f,decay)*
     (Mathf.Sin(2f*Mathf.PI*freq*lt)+0.35f*Mathf.Sin(4f*Mathf.PI*freq*lt)
      +0.12f*Mathf.Sin(6f*Mathf.PI*freq*lt)); }
  static System.Random rng=new System.Random(12345);
  static float White()=>(float)(rng.NextDouble()*2.0-1.0);
  // seamless filtered-noise loop: generate, lowpass, crossfade tail into head
  static AudioClip NoiseLoop(string name,float seconds,float smooth,float amp,
                             float wobbleHz=0f,float wobbleDepth=0f){
   int n=(int)(seconds*SR); var data=new float[n]; float lp=0f;
   for(int i=0;i<n;i++){ lp+=smooth*(White()-lp); data[i]=lp; }
   int fade=Mathf.Min(n/4,SR/2);
   for(int i=0;i<fade;i++){ float k=i/(float)fade;
     data[i]=data[i]*k+data[n-fade+i]*(1f-k); }
   float peak=0.001f; foreach(float v in data) peak=Mathf.Max(peak,Mathf.Abs(v));
   for(int i=0;i<n;i++){ float t=i/(float)SR;
     float wob=wobbleHz>0f?1f-wobbleDepth+ wobbleDepth*
       (0.5f+0.5f*Mathf.Sin(2f*Mathf.PI*wobbleHz*t)):1f;
     data[i]=data[i]/peak*amp*wob; }
   var clip=AudioClip.Create(name,n,1,SR,false); clip.SetData(data,0);
   return clip; }

  static AudioClip EnginePutt(){ // 1s loop, 55Hz fundamental = whole cycles
   return Make("proc_engine_low",1f,t=>{
     float firing=0.55f+0.45f*Mathf.Sin(2f*Mathf.PI*27.5f*t); // putt-putt AM
     float s=Mathf.Sin(2f*Mathf.PI*55f*t)*0.7f
            +Mathf.Sin(2f*Mathf.PI*110f*t)*0.35f
            +Mathf.Sin(2f*Mathf.PI*165f*t)*0.18f
            +Mathf.Sin(2f*Mathf.PI*220f*t)*0.08f;
     return s*firing*0.55f; }); }
  static AudioClip EngineWhine(){
   return Make("proc_engine_high",1f,t=>
     (Mathf.Sin(2f*Mathf.PI*440f*t)*0.4f+Mathf.Sin(2f*Mathf.PI*880f*t)*0.2f
      +Mathf.Sin(2f*Mathf.PI*1320f*t)*0.08f)
     *(0.8f+0.2f*Mathf.Sin(2f*Mathf.PI*13f*t))*0.5f); }
  static AudioClip WindLoop()=>NoiseLoop("proc_wind",3f,0.04f,0.7f,0.23f,0.45f);
  static AudioClip SkidLoop()=>NoiseLoop("proc_skid",1.5f,0.35f,0.55f,7f,0.3f);
  static AudioClip SquealLoop(){
   return Make("proc_brake",1f,t=>
     (Mathf.Sin(2f*Mathf.PI*2400f*t)+0.4f*Mathf.Sin(2f*Mathf.PI*3600f*t))
     *(0.7f+0.3f*Mathf.Sin(2f*Mathf.PI*9f*t))*0.22f); }
  static AudioClip CrowdLoop(){ // babble: bandpassed noise + random chirps
   var chirps=new List<(float at,float freq,float len)>();
   var r=new System.Random(777);
   for(int i=0;i<90;i++) chirps.Add(((float)r.NextDouble()*4f,
     300f+(float)r.NextDouble()*700f,0.08f+(float)r.NextDouble()*0.22f));
   var noise=NoiseLoop("tmp",4f,0.10f,0.5f,0.31f,0.35f);
   var data=new float[noise.samples]; noise.GetData(data,0);
   return Make("proc_crowd",4f,t=>{
     float s=data[Mathf.Min(data.Length-1,(int)(t*SR))]*0.8f;
     foreach(var c in chirps){ float lt=t-c.at;
       if(lt>=0f&&lt<c.len){ float env=Mathf.Sin(Mathf.PI*lt/c.len);
         s+=env*0.10f*Mathf.Sin(2f*Mathf.PI*(c.freq+lt*300f)*lt); } }
     return s; }); }
  static AudioClip PadLoop(){ // soft ambient pad, slow-breathing sine partials
   return Make("proc_pad",8f,t=>{
     float breathe=0.65f+0.35f*Mathf.Sin(2f*Mathf.PI*0.125f*t);
     float s=Mathf.Sin(2f*Mathf.PI*196f*t)*0.34f      // G3
            +Mathf.Sin(2f*Mathf.PI*294f*t)*0.20f      // D4
            +Mathf.Sin(2f*Mathf.PI*392f*t)*0.12f;     // G4
     return s*breathe*0.5f; }); }

  static AudioClip Procedural(string name){
   switch(name){
    case "ui_click": case "click":
     return Make("proc_click",0.09f,t=>Note(t,0f,1250f,0.03f,0.5f));
    case "ui_accept": case "accept_layer":
     return Make("proc_accept",0.45f,t=>
       Note(t,0f,659f,0.16f,0.55f)+Note(t,0.09f,880f,0.22f,0.55f));
    case "ui_decline":
     return Make("proc_decline",0.4f,t=>
       Note(t,0f,330f,0.14f,0.5f)+Note(t,0.11f,247f,0.2f,0.5f));
    case "offer_ping": case "ping_layer":
     return Make("proc_ping",0.7f,t=>
       Note(t,0f,1047f,0.3f,0.5f)+Note(t,0.16f,1319f,0.35f,0.4f));
    case "pickup_chime": case "pickup_layer": // bag rustle + two-note chime
     return Make("proc_pickup",0.8f,t=>
       Note(t,0.05f,784f,0.25f,0.55f)+Note(t,0.20f,1175f,0.35f,0.55f));
    case "cash": case "coins": // coin arpeggio
     return Make("proc_coins",0.9f,t=>
       Note(t,0f,1319f,0.18f,0.45f)+Note(t,0.08f,1568f,0.18f,0.45f)
       +Note(t,0.16f,2093f,0.28f,0.5f)+Note(t,0.28f,2637f,0.4f,0.4f));
    case "delivery_success": // warm major chord swell
     return Make("proc_success",1.1f,t=>
       (Note(t,0f,523f,0.5f,0.4f)+Note(t,0.02f,659f,0.5f,0.35f)
        +Note(t,0.04f,784f,0.55f,0.35f)+Note(t,0.30f,1047f,0.5f,0.4f)));
    case "horn": case "horn_car": case "horn_layer":
     return Make("proc_horn",0.55f,t=>{
       float env=Mathf.Clamp01(t/0.03f)*Mathf.Clamp01((0.55f-t)/0.12f);
       return env*0.5f*(Mathf.Sin(2f*Mathf.PI*370f*t)
                        +Mathf.Sin(2f*Mathf.PI*466f*t)*0.8f
                        +Mathf.Sin(2f*Mathf.PI*740f*t)*0.25f); });
    case "horn_tuktuk":
     return Make("proc_horn_tuk",0.4f,t=>{
       float env=Mathf.Clamp01(t/0.02f)*Mathf.Clamp01((0.4f-t)/0.1f);
       return env*0.5f*(Mathf.Sin(2f*Mathf.PI*620f*t)
                        +Mathf.Sin(2f*Mathf.PI*930f*t)*0.4f); });
    case "engine_loop": return EnginePutt();
    case "ambient_city_loop": return NoiseLoop("proc_city",4f,0.03f,0.45f,0.17f,0.4f);
    case "market_ambience_loop": return CrowdLoop();
    case "thud":
     return Make("proc_thud",0.35f,t=>
       Env(t,0.005f,0.09f)*(Mathf.Sin(2f*Mathf.PI*70f*t)*0.9f
                            +Mathf.Sin(2f*Mathf.PI*120f*t)*0.4f));
    case "step":
     return Make("proc_step",0.14f,t=>
       Env(t,0.004f,0.045f)*Mathf.Sin(2f*Mathf.PI*95f*t)*0.55f);
    case "fuel_warn":
     return Make("proc_fuel",0.7f,t=>
       Note(t,0f,880f,0.12f,0.45f)+Note(t,0.22f,880f,0.12f,0.45f)
       +Note(t,0.44f,1175f,0.18f,0.45f));
    default: return null;
   } }
 }
}
