using UnityEditor; using UnityEngine; using System.Collections.Generic; using System.IO;
namespace OjolEgypt.EditorTools {
 // Phase 6C: bug-hunt + perf play test. Run headless:
 // Unity -batchmode -projectPath . -executeMethod OjolEgypt.EditorTools.Phase6CTest.Run -logFile -
 // Asserts save sanitize/roundtrip, job loop, weather grip, achievements; profiles
 // frame times + draw calls; writes Screenshots/phase6-*.png; restores prior save.
 public class Phase6Probe : MonoBehaviour {
  public List<float> frameMs=new List<float>(); public bool recording;
  public OjolEgypt.Vehicle.MotorbikeController driveBike; public bool driving;
  void Update(){ if(recording) frameMs.Add(Time.unscaledDeltaTime*1000f); }
  void FixedUpdate(){ if(driving&&driveBike) driveBike.SetInput(1f,0f,false); }
  void LateUpdate(){ if(driving&&driveBike) driveBike.SetInput(1f,0f,false); }
 }
 [InitializeOnLoad]
 public static class Phase6CTest {
  static double start; static int step; static string savedJson; static int fails;
  static Phase6Probe probe; static Vector3[] traffic0; static float driveSpeed; static Vector3 driveFrom;
  public static bool armed { get=>EditorPrefs.GetBool("ojol_p6c",false); set=>EditorPrefs.SetBool("ojol_p6c",value); }
  static Phase6CTest(){ EditorApplication.update+=Tick; }
  public static void Run(){ armed=true; BuildScene.Build(); EditorApplication.EnterPlaymode(); }
  static void Check(string name,bool ok,string detail=""){ if(!ok) fails++;
   Debug.Log($"P6C_CHECK {name} ok={ok} {detail}"); }
  static void Shot(string name){ var cam=Camera.main; var rt=new RenderTexture(1280,720,24);
   cam.targetTexture=rt; cam.Render(); RenderTexture.active=rt;
   var tex=new Texture2D(1280,720,TextureFormat.RGB24,false); tex.ReadPixels(new Rect(0,0,1280,720),0,0); tex.Apply();
   Directory.CreateDirectory("Screenshots"); File.WriteAllBytes("Screenshots/"+name,tex.EncodeToPNG());
   cam.targetTexture=null; RenderTexture.active=null; Object.Destroy(rt); Object.Destroy(tex);
   Debug.Log($"P6C_SHOT {name} drawCalls={UnityStats.drawCalls} batches={UnityStats.batches} tris={UnityStats.triangles} verts={UnityStats.vertices}"); }
  static void Tick(){
   if(!armed||!EditorApplication.isPlaying) return;
   if(start==0) start=EditorApplication.timeSinceStartup;
   double t=EditorApplication.timeSinceStartup-start;
   var jobs=OjolEgypt.Jobs.JobSystem.I; var bike=GameObject.Find("Bike");
   var d=OjolEgypt.Core.SaveSystem.Data;
   if(step==0&&t>2.5){
    savedJson=JsonUtility.ToJson(d);
    Debug.Log($"P6C_INPUT keyboard={(UnityEngine.InputSystem.Keyboard.current!=null)} mouse={(UnityEngine.InputSystem.Mouse.current!=null)}");
    // save sanitize + roundtrip
    d.money=-999; d.fuel=9999f; d.dayTime=25.5f; d.rating=99f; d.bikeTier=99;
    d.achievements=new List<string>{"x","x","",null};
    OjolEgypt.Core.SaveSystem.Save(); OjolEgypt.Core.SaveSystem.Load(); d=OjolEgypt.Core.SaveSystem.Data;
    Check("save_sanitize",d.money==0&&d.fuel==100f&&Mathf.Abs(d.dayTime-1.5f)<0.01f&&d.rating==5f&&d.bikeTier==4&&d.achievements.Count==1,
      $"money={d.money} fuel={d.fuel} dayTime={d.dayTime} rating={d.rating} tier={d.bikeTier} ach={d.achievements.Count}");
    d.money=500; d.fuel=100f; d.dayTime=10f; d.jobsDone=0; d.achievements.Clear(); OjolEgypt.Core.SaveSystem.Save();
    var traffic=Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsInactive.Include,FindObjectsSortMode.None);
    traffic0=new Vector3[traffic.Length]; for(int i=0;i<traffic.Length;i++) traffic0[i]=traffic[i].transform.position;
    probe=new GameObject("P6CProbe").AddComponent<Phase6Probe>();
    // drive test: PlayerController would overwrite SetInput with (0,0) each frame
    var pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>(); if(pc) pc.enabled=false;
    probe.driveBike=bike.GetComponent<OjolEgypt.Vehicle.MotorbikeController>(); probe.driving=true;
    Debug.Log($"P6C_DRIVE_SETUP pcFound={pc!=null} pcEnabled={pc?.enabled} fuel={d.fuel} bikeY={bike.transform.position.y:0.00} groundedRay={Physics.Raycast(bike.transform.position+Vector3.up*0.3f,Vector3.down,0.8f)}");
    driveFrom=bike.transform.position;
step=1;
   }
   else if(step==1){ // hold throttle ~2.5s of play time
    bike.GetComponent<OjolEgypt.Vehicle.MotorbikeController>().SetInput(1f,0f,false);
    if(t>5){ driveSpeed=bike.GetComponent<OjolEgypt.Vehicle.MotorbikeController>().SpeedKmh;
     float dist=Vector3.Distance(driveFrom,bike.transform.position);
     Check("drive",driveSpeed>15f&&dist>8f,$"speedKmh={driveSpeed:0.0} dist={dist:0.0}m pos={bike.transform.position}");
     probe.driving=false;
    Debug.Log($"P6C_DRIVE_END throttle={bike.GetComponent<OjolEgypt.Vehicle.MotorbikeController>().ThrottleInput} fuel={d.fuel:0.00} rbVel={bike.GetComponent<Rigidbody>().linearVelocity} rbSleep={bike.GetComponent<Rigidbody>().IsSleeping()}");
    bike.GetComponent<OjolEgypt.Vehicle.MotorbikeController>().SetInput(0f,0f,true);
     var pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>(); if(pc) pc.enabled=true;
     probe.recording=true; step=2; }
   }
   else if(step==2&&t>10){ // 5s profile window
    probe.recording=false; var ms=probe.frameMs; ms.Sort();
    float sum=0; foreach(var v in ms) sum+=v;
    float avg=ms.Count>0?sum/ms.Count:0, p95=ms.Count>0?ms[Mathf.Min(ms.Count-1,(int)(ms.Count*0.95f))]:0;
    var culler=Object.FindFirstObjectByType<OjolEgypt.Systems.ChunkCuller>();
    int rendTotal=Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length;
    int rendActive=0; foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if(r.enabled&&r.gameObject.activeInHierarchy) rendActive++;
    var traffic=Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsInactive.Include,FindObjectsSortMode.None);
    float moved=0; int activeTraffic=0;
    for(int i=0;i<traffic.Length&&i<traffic0.Length;i++){ moved+=Vector3.Distance(traffic0[i],traffic[i].transform.position); if(traffic[i].gameObject.activeInHierarchy) activeTraffic++; }
    Debug.Log($"P6C_PERF frames={ms.Count} avgMs={avg:0.00} avgFps={(avg>0?1000f/avg:0):0.0} p95Ms={p95:0.00} worstMs={(ms.Count>0?ms[ms.Count-1]:0):0.00} renderersActive={rendActive}/{rendTotal} chunksActive={culler?.ActiveChunks}/{culler?.chunks.Count} actorsActive={culler?.ActiveActors}/{culler?.actors.Count} trafficActive={activeTraffic}/{traffic.Length} trafficMovedTotal={moved:0.0}m batchMode={Application.isBatchMode} gpu={SystemInfo.graphicsDeviceName}");
    Check("traffic_moves",moved>5f,$"moved={moved:0.0}m");
    // job loop
    if(jobs.Offers.Count==0) jobs.GenerateOffer();
    jobs.Accept(jobs.Offers[0]); Debug.Log($"P6C_JOB accepted type={jobs.Active.type} pay={jobs.Active.pay} distKm={jobs.Active.distanceKm:0.00}");
    step=3;
   }
   else if(step==3&&t>11){ var pl=GameObject.Find("Player"); bike.transform.position=jobs.Active.pickup+Vector3.up*0.7f;
    if(pl) pl.transform.position=bike.transform.position;
    bike.GetComponent<Rigidbody>().linearVelocity=Vector3.zero;
    if(jobs.Active.stage==OjolEgypt.Jobs.JobStage.ToDropoff||t>40) step=4; }
   else if(step==4){ Check("job_pickup_stage",jobs.Active!=null&&jobs.Active.stage==OjolEgypt.Jobs.JobStage.ToDropoff,$"stage={jobs.Active?.stage}");
    step=5; }
   else if(step==5){
    if(jobs.Active!=null){ var pl=GameObject.Find("Player"); bike.transform.position=jobs.Active.dropoff+Vector3.up*0.7f;
     if(pl) pl.transform.position=bike.transform.position;
     bike.GetComponent<Rigidbody>().linearVelocity=Vector3.zero; }
    if(jobs.Active!=null&&t<=55) return;
    Check("job_complete",jobs.Active==null&&d.jobsDone==1&&d.money>500,$"money={d.money} jobsDone={d.jobsDone}");
    var ach=OjolEgypt.Systems.Achievements.I; if(ach) ach.Check();
    Check("achievement_first_job",ach!=null&&ach.IsUnlocked("first_job"),$"unlocked={ach?.UnlockedCount}");
    var w=OjolEgypt.World.WeatherSystem.I;
    if(w){ w.SetWeather(OjolEgypt.World.WeatherKind.Rain); }
    Check("weather_rain_grip",w!=null&&w.IsRain&&Mathf.Abs(w.GripMultiplier-0.62f)<0.001f,$"grip={w?.GripMultiplier}");
    bool anyRed=false,anyGreen=false;
    for(int i=-2;i<=2;i++){ bool r=OjolEgypt.Systems.PoliceSystem.LightIsRed(new Vector3(i*78f,0,i*78f)); anyRed|=r; anyGreen|=!r; }
    Debug.Log($"P6C_POLICE copsSeenCheck lightRedSeen={anyRed} lightGreenSeen={anyGreen} fines={d.fines}");
    // screenshots: rain gameplay, clear city, clear gameplay
    d.dayTime=10f; bike.transform.position=new Vector3(0,0.7f,0); bike.transform.rotation=Quaternion.identity;
    bike.GetComponent<Rigidbody>().linearVelocity=Vector3.zero;
    var cam=Camera.main; cam.transform.position=bike.transform.position+new Vector3(-6f,3.5f,-8f);
    cam.transform.LookAt(bike.transform.position+Vector3.up); Shot("phase6-rain.png");
    if(w) w.SetWeather(OjolEgypt.World.WeatherKind.Clear);
    step=6;
   }
   else if(step==6){ // let fog/tint settle a beat
    var cam=Camera.main;
    cam.transform.position=bike.transform.position+new Vector3(-6f,3.5f,-8f);
    cam.transform.LookAt(bike.transform.position+Vector3.up); Shot("phase6-gameplay.png");
    cam.transform.position=new Vector3(0,26f,-42f); cam.transform.LookAt(new Vector3(0,2f,20f));
    Shot("phase6-city.png");
    // restore pre-test save
    if(savedJson!=null){ OjolEgypt.Core.SaveSystem.Data=JsonUtility.FromJson<OjolEgypt.Core.PlayerData>(savedJson);
     OjolEgypt.Core.SaveSystem.Save(); }
    Debug.Log($"P6C_RESULT fails={fails}");
    armed=false; EditorApplication.Exit(fails==0?0:1);
   }
  }
 }
}
