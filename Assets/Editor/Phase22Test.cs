using UnityEditor; using UnityEngine; using System.IO; using System.Collections.Generic;
namespace OjolEgypt.EditorTools {
 // Phase 22: delivery-box side art + alley camera + perf verification.
 // Unity -batchmode -projectPath . -executeMethod OjolEgypt.EditorTools.Phase22Test.Run -logFile -
 [InitializeOnLoad] public static class Phase22Test {
  static double start; static int step,fails; static string saved;
  static int frame0; static float alleyOpen;
  static readonly Dictionary<int,Vector3> traffic0=new Dictionary<int,Vector3>();
  static readonly Dictionary<int,Vector3> ped0=new Dictionary<int,Vector3>();
  public static bool armed{get=>EditorPrefs.GetBool("ojol_p22",false);set=>EditorPrefs.SetBool("ojol_p22",value);}
  static Phase22Test(){EditorApplication.update+=Tick;}
  public static void Run(){armed=true;BuildScene.Build();EditorApplication.EnterPlaymode();}
  static void Check(string n,bool ok,string d=""){if(!ok)fails++;Debug.Log($"P22_CHECK {n} ok={ok} {d}");}
  static void Shot(string name,bool hud=false){
   var cam=Camera.main; var canvas=Object.FindFirstObjectByType<Canvas>();
   if(canvas){canvas.gameObject.SetActive(hud);
     if(hud){canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=cam;canvas.planeDistance=1f;}}
   var tut=GameObject.Find("TutorialPanel"); if(tut)tut.SetActive(false);
   int w=1280,h=720; var rt=new RenderTexture(w,h,24); var prev=cam.targetTexture;
   cam.targetTexture=rt; cam.Render(); cam.Render(); RenderTexture.active=rt;
   var tex=new Texture2D(w,h,TextureFormat.RGB24,false); tex.ReadPixels(new Rect(0,0,w,h),0,0); tex.Apply();
   cam.targetTexture=prev; RenderTexture.active=null; Directory.CreateDirectory("Screenshots");
   File.WriteAllBytes("Screenshots/"+name,tex.EncodeToPNG()); Object.Destroy(tex); Object.Destroy(rt);
   if(canvas&&hud){canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;canvas.gameObject.SetActive(true);}
   Debug.Log("P22_SHOT "+name);}
  static Transform FindDeep(string name){
   foreach(var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
     if(t.name==name) return t; return null; }
  static void Tick(){ if(!armed||!EditorApplication.isPlaying)return;
   if(start==0){start=Time.time;frame0=Time.frameCount;}
   double t=Time.time-start;
   if(step==0&&t>4){ saved=OjolEgypt.Core.SaveSystem.ExportJson();
    OjolEgypt.Core.SaveSystem.Data.tutorialDone=true;
    OjolEgypt.Core.SaveSystem.Data.dayTime=10.2f;
    var pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    var bike=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    var jobs=Object.FindFirstObjectByType<OjolEgypt.Jobs.JobSystem>();
    Check("components",pc&&bike&&jobs);
    // --- delivery box side art (phase21)
    foreach(string n in new[]{"BoxArtR","BoxArtL","BoxArtBack"}){
     var a=FindDeep(n); var r=a?a.GetComponent<Renderer>():null;
     bool ok=a&&a.gameObject.activeInHierarchy&&r&&r.sharedMaterial
             &&r.sharedMaterial.mainTexture;
     Vector3 s=r?r.bounds.size:Vector3.zero;
     Debug.Log($"P22_BOXART {n} size={s} pos={(a?a.position:Vector3.zero)} fwd={(a?a.forward:Vector3.zero)} shader={(r&&r.sharedMaterial?r.sharedMaterial.shader.name:"none")} tex={(r&&r.sharedMaterial&&r.sharedMaterial.mainTexture?r.sharedMaterial.mainTexture.name:"none")}");
     Check("boxart_"+n,ok);
     // square-ish face, plausible box scale (not a 5m slab, not invisible)
     float mx=Mathf.Max(s.x,Mathf.Max(s.y,s.z));
     Check("boxart_size_"+n,mx>0.25f&&mx<0.55f,mx.ToString("F2")); }
    int blankDecals=0;
    foreach(var tr in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
     if(tr.name.StartsWith("BoxLogo")&&tr.gameObject.activeInHierarchy)blankDecals++;
    Check("blank_fbx_decals_hidden",blankDecals==0,blankDecals.ToString());
    // passenger box-hide now targets the real FBX parts
    var pv=Object.FindFirstObjectByType<OjolEgypt.AI.PassengerView>();
    int parts=0;
    if(pv){ var f=typeof(OjolEgypt.AI.PassengerView).GetField("boxParts",
      System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
      var list=f!=null?f.GetValue(pv) as System.Collections.IList:null;
      parts=list!=null?list.Count:0; }
    Check("passenger_box_parts",parts>=3,parts.ToString());
    int rends=0; long verts=0;
    foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
      if(r.enabled&&r.gameObject.activeInHierarchy)rends++;
    foreach(var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
      if(mf.sharedMesh&&mf.gameObject.activeInHierarchy)verts+=mf.sharedMesh.vertexCount;
    var culler=Object.FindFirstObjectByType<OjolEgypt.Systems.ChunkCuller>();
    Debug.Log($"P22_PERF renderers={rends} meshVerts={verts} "+
      $"chunks={(culler?culler.ActiveChunks:-1)} actors={(culler?culler.ActiveActors:-1)}");
    Check("renderers_budget",rends<9000,rends.ToString());
    foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsSortMode.None))
      traffic0[v.GetInstanceID()]=v.transform.position;
    foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.PedestrianAI>(FindObjectsSortMode.None))
      ped0[v.GetInstanceID()]=v.transform.position;
    Check("traffic_present",traffic0.Count>=10,traffic0.Count.ToString());
    Check("peds_present",ped0.Count>=10,ped0.Count.ToString());
    if(jobs){ int bad=0; float paySum=0f;
      for(int i=0;i<20;i++){ var j=jobs.GenerateOffer(); paySum+=j.pay;
        if(j.pay<=0||(j.pickupName+j.dropoffName).Contains("�"))bad++;
        jobs.Offers.Remove(j); }
      Debug.Log($"P22_JOBS meanPay={paySum/20f:F0} bad={bad}/20");
      Check("job_offers_sane",bad==0); }
    // phase22: road distance beats crow-flight on a diagonal target
    float crow=Vector3.Distance(Vector3.zero,new Vector3(100f,0f,100f));
    float road=OjolEgypt.Jobs.JobSystem.RoadDistance(Vector3.zero,new Vector3(100f,0f,100f));
    Debug.Log($"P22_ROADDIST crow={crow:F0} road={road:F0}");
    Check("road_distance_diagonal",road>crow*1.15f&&road<210f,road.ToString("F0"));
    float straight=OjolEgypt.Jobs.JobSystem.RoadDistance(Vector3.zero,new Vector3(0f,0f,100f));
    Check("road_distance_straight",straight>95f&&straight<110f,straight.ToString("F0"));
    int mapRoads=0;
    foreach(var mt in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
      if(mt.name=="MapRoad"&&mt.gameObject.activeInHierarchy)mapRoads++;
    Debug.Log($"P22_MINIMAP roads={mapRoads}");
    Check("minimap_roads",mapRoads>=4,mapRoads.ToString());
    int trims=0;
    foreach(var vt in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
      if(vt.name=="P19Trim")trims++;
    Check("vehicle_trim_present",trims>=5,trims.ToString());
    string json=OjolEgypt.Core.SaveSystem.ExportJson();
    Check("save_roundtrip",OjolEgypt.Core.SaveSystem.ImportJson(json));
    if(pc){ pc.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear); pc.Rig.Snap(); }
    step=1;}
   else if(step==1&&t>6){ // open street: alley amount should be low
    var pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    alleyOpen=pc&&pc.Rig?pc.Rig.AlleyAmount:-1f;
    Debug.Log($"P22_ALLEY open={alleyOpen:F2}");
    Shot("phase22-hud.png",true); step=2;}
   else if(step==2&&t>7.5){ Shot("phase22-closeup.png");
    var bike=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    var cam=Camera.main; var artR=FindDeep("BoxArtR");
    var canvas=Object.FindFirstObjectByType<Canvas>();
    if(bike&&cam&&artR){ var r=artR.GetComponent<Renderer>();
      Vector3 c=r.bounds.center;
      if(canvas)canvas.gameObject.SetActive(false);
      cam.transform.position=c+bike.transform.right*2.1f+Vector3.up*0.30f;
      cam.transform.LookAt(c); Shot("phase22-box-side.png");
      var artB=FindDeep("BoxArtBack"); Vector3 cb=artB.GetComponent<Renderer>().bounds.center;
      cam.transform.position=cb-bike.transform.forward*2.3f+Vector3.up*0.45f;
      cam.transform.LookAt(cb); Shot("phase22-box-rear.png");
      if(canvas)canvas.gameObject.SetActive(true); }
    step=3;}
   else if(step==3&&t>10.5){
    int carsMoved=0,pedsMoved=0;
    foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsSortMode.None))
      if(traffic0.TryGetValue(v.GetInstanceID(),out var p0)&&Vector3.Distance(p0,v.transform.position)>3f)carsMoved++;
    foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.PedestrianAI>(FindObjectsSortMode.None))
      if(ped0.TryGetValue(v.GetInstanceID(),out var p0)&&Vector3.Distance(p0,v.transform.position)>1f)pedsMoved++;
    Debug.Log($"P22_OBSERVED carsMoved={carsMoved} pedsMoved={pedsMoved}");
    Check("traffic_moving",carsMoved>=5,carsMoved.ToString());
    Check("peds_moving",pedsMoved>=5,pedsMoved.ToString());
    var pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    var bike=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    if(bike){var rb=bike.GetComponent<Rigidbody>(); if(rb){rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;}
     bike.transform.position=new Vector3(-39f,0.6f,-16f); bike.transform.rotation=Quaternion.Euler(0,180f,0);}
    if(pc){pc.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);pc.Rig.Snap();}
    step=4;}
   else if(step==4&&t>13){ // alley: probes should have engaged
    var pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    var bike=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    var cam=Camera.main;
    float alley=pc&&pc.Rig?pc.Rig.AlleyAmount:-1f;
    float camDist=cam&&bike?Vector3.Distance(
      new Vector3(cam.transform.position.x,0,cam.transform.position.z),
      new Vector3(bike.transform.position.x,0,bike.transform.position.z)):-1f;
    Debug.Log($"P22_ALLEY inAlley={alley:F2} openWas={alleyOpen:F2} camDist={camDist:F2} fov={(cam?cam.fieldOfView:0):F1}");
    Check("alley_camera_engaged",alley>0.25f,alley.ToString("F2"));
    Check("alley_camera_pulled_in",camDist>1.2f&&camDist<4.3f,camDist.ToString("F2"));
    Shot("phase22-alley.png");
    double fps=(Time.frameCount-frame0)/System.Math.Max(0.01,t);
    Debug.Log($"P22_FPS editorAvg={fps:F1} (software render, not a phone measure)");
    if(saved!=null)OjolEgypt.Core.SaveSystem.ImportJson(saved);
    Debug.Log($"P22_RESULT fails={fails}"); armed=false; EditorApplication.Exit(fails==0?0:1);}
  }
 }
}
