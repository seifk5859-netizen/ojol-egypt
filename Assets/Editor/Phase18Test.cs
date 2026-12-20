using UnityEditor; using UnityEngine; using System.IO; using System.Collections.Generic;
namespace OjolEgypt.EditorTools {
 // Phase 18 observed test: avenue density (seeded traffic/peds actually
 // moving near spawn), parked-car count, alley colliders + clear channel,
 // rider head/box proportions, job points snapped to sidewalks, touch
 // joystick + camera modes, renderer/actor performance budget.
 // Unity -batchmode -projectPath . -executeMethod OjolEgypt.EditorTools.Phase18Test.Run -logFile -
 [InitializeOnLoad] public static class Phase18Test {
  static double start; static int step,fails; static string saved;
  static readonly Dictionary<int,Vector3> traffic0=new Dictionary<int,Vector3>();
  static readonly Dictionary<int,Vector3> ped0=new Dictionary<int,Vector3>();
  public static bool armed{get=>EditorPrefs.GetBool("ojol_p18",false);set=>EditorPrefs.SetBool("ojol_p18",value);}
  static Phase18Test(){EditorApplication.update+=Tick;}
  public static void Run(){armed=true;BuildScene.Build();EditorApplication.EnterPlaymode();}
  static void Check(string n,bool ok,string d=""){if(!ok)fails++;Debug.Log($"P18_CHECK {n} ok={ok} {d}");}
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
   Debug.Log("P18_SHOT "+name);}
  static int Near<T>(Vector3 c,float r) where T:Component{
   int n=0; foreach(var o in Object.FindObjectsByType<T>(FindObjectsSortMode.None))
     if(o.gameObject.activeInHierarchy&&(o.transform.position-c).sqrMagnitude<r*r)n++;
   return n;}
  static void Tick(){ if(!armed||!EditorApplication.isPlaying)return;
   if(start==0)start=Time.time; double t=Time.time-start;
   if(step==0&&t>4){ saved=OjolEgypt.Core.SaveSystem.ExportJson();
    OjolEgypt.Core.SaveSystem.Data.tutorialDone=true;
    OjolEgypt.Core.SaveSystem.Data.dayTime=10.2f;
    var pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    var bike=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    var jobs=Object.FindFirstObjectByType<OjolEgypt.Jobs.JobSystem>();
    Check("components",pc&&bike&&jobs);
    int rends=0; long verts=0;
    foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
      if(r.enabled&&r.gameObject.activeInHierarchy)rends++;
    foreach(var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
      if(mf.sharedMesh&&mf.gameObject.activeInHierarchy)verts+=mf.sharedMesh.vertexCount;
    var culler=Object.FindFirstObjectByType<OjolEgypt.Systems.ChunkCuller>();
    Debug.Log($"P18_PERF renderers={rends} meshVerts={verts} "+
      $"chunks={(culler?culler.ActiveChunks:-1)} actors={(culler?culler.ActiveActors:-1)} "+
      $"chunkDist={(culler?culler.chunkDist:0)} actorDist={(culler?culler.actorDist:0)}");
    Check("renderers_budget",rends<9000,rends.ToString());
    Check("culler_quality_linked",culler&&culler.chunkDist<=200f&&culler.actorDist<=155f);
    // avenue density at spawn
    Vector3 c=bike?bike.transform.position:Vector3.zero;
    int carsNear=Near<OjolEgypt.AI.TrafficAI>(c,80f);
    int pedsNear=Near<OjolEgypt.AI.PedestrianAI>(c,80f);
    Debug.Log($"P18_LIFE carsNear80={carsNear} pedsNear80={pedsNear}");
    Check("avenue_traffic",carsNear>=5,carsNear.ToString());
    Check("avenue_peds",pedsNear>=8,pedsNear.ToString());
    foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsSortMode.None))
      traffic0[v.GetInstanceID()]=v.transform.position;
    foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.PedestrianAI>(FindObjectsSortMode.None))
      ped0[v.GetInstanceID()]=v.transform.position;
    // parked cars + alley colliders (collider carriers survive combine)
    int parked=0,alleyHits=0;
    foreach(var col in Object.FindObjectsByType<BoxCollider>(
        FindObjectsInactive.Include,FindObjectsSortMode.None)){
      if(col.name=="ParkedCarHit")parked++;
      if(col.name=="AlleyHit")alleyHits++;}
    Debug.Log($"P18_DENSITY parkedCars={parked} alleyHits={alleyHits}");
    Check("parked_density",parked>=120,parked.ToString());
    Check("alley_colliders",alleyHits>=400,alleyHits.ToString());
    // hero alley channel stays clear: 1.2m wide box down its centre
    var hits=Physics.OverlapBox(new Vector3(-39f,1f,-39f),
      new Vector3(0.6f,0.9f,24f),Quaternion.identity,~0,
      QueryTriggerInteraction.Ignore);
    int blockers=0; foreach(var h in hits) if(h.name=="AlleyHit")blockers++;
    Check("alley_channel_clear",blockers==0,blockers.ToString());
    // rider head/box proportions
    Renderer boxR=null,helmetR=null,scarfR=null;
    foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)){
      if(r.name=="DeliveryBox")boxR=r;
      if(r.name=="Helmet"&&bike&&Vector3.Distance(r.bounds.center,bike.transform.position)<3f)helmetR=r;
      if(r.name=="ScarfWrap")scarfR=r;}
    if(boxR&&helmetR&&bike){
      Debug.Log($"P18_RIDER boxSize={boxR.bounds.size} boxTop={boxR.bounds.max.y:F2} "+
        $"helmetTop={helmetR.bounds.max.y:F2} scarfY={(scarfR?scarfR.bounds.center.y:0):F2} "+
        $"scarfH={(scarfR?scarfR.bounds.size.y:0):F2} bikeY={bike.transform.position.y:F2}");
      Check("box_slim",boxR.bounds.size.x<=0.54f,boxR.bounds.size.x.ToString("F2"));
      Check("helmet_above_box",helmetR.bounds.max.y>boxR.bounds.max.y+0.12f);
      Check("scarf_on_neck",scarfR&&scarfR.bounds.center.y<helmetR.bounds.center.y
        &&scarfR.bounds.center.y>boxR.bounds.center.y
        &&scarfR.bounds.size.y<0.14f);
    } else Check("rider_parts_found",false);
    // job points snapped to sidewalks, names clean
    if(jobs){ int bad=0,checkedJobs=0;
      for(int i=0;i<14;i++){ var j=jobs.GenerateOffer(); checkedJobs++;
        foreach(var pt in new[]{j.pickup,j.dropoff}){
          float rx=Mathf.Round(pt.x/78f)*78f, rz=Mathf.Round(pt.z/78f)*78f;
          float ex=Mathf.Abs(Mathf.Abs(pt.x-rx)-8.5f);
          float ez=Mathf.Abs(Mathf.Abs(pt.z-rz)-8.5f);
          if(Mathf.Min(ex,ez)>0.01f)bad++; }
        if((j.pickupName+j.dropoffName+j.customerName).Contains("�"))bad++;
        jobs.Offers.Remove(j); }
      Check("job_points_on_sidewalk",bad==0,$"bad={bad}/{checkedJobs}"); }
    // touch joystick axes + camera modes
    var joy=Object.FindFirstObjectByType<OjolEgypt.Systems.VirtualJoystick>();
    if(joy){ joy.SetValue(new Vector2(0.6f,1f));
      Check("joystick_axes",OjolEgypt.Systems.TouchControls.Steer>0.2f
        &&OjolEgypt.Systems.TouchControls.Throttle>0.5f,
        $"steer={OjolEgypt.Systems.TouchControls.Steer:F2} thr={OjolEgypt.Systems.TouchControls.Throttle:F2}");
      joy.SetValue(Vector2.zero); }
    else Check("joystick_found",false);
    if(pc){ pc.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear); pc.Rig.Snap(); }
    step=1;}
   else if(step==1&&t>5.5){Shot("phase18-avenue-hud.png",true);step=2;}
   else if(step==2&&t>7){Shot("phase18-closeup.png");
    // rider side close-up: manual camera, render immediately
    var bike=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    var cam=Camera.main;
    if(bike&&cam){ Vector3 bp=bike.transform.position;
      cam.transform.position=bp+new Vector3(2.3f,1.55f,-0.4f);
      cam.transform.LookAt(bp+new Vector3(0f,1.25f,-0.25f));
      var canvas=Object.FindFirstObjectByType<Canvas>();
      if(canvas)canvas.gameObject.SetActive(false);
      Shot("phase18-rider.png");
      if(canvas)canvas.gameObject.SetActive(true); }
    step=3;}
   else if(step==3&&t>9.5){
    // observed movement over ~5.5s
    int carsMoved=0,carsSeen=0,pedsMoved=0,pedsSeen=0; float carDist=0f,pedDist=0f;
    foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsSortMode.None)){
      if(!traffic0.TryGetValue(v.GetInstanceID(),out var p0))continue;
      float d=Vector3.Distance(p0,v.transform.position); carsSeen++; carDist+=d;
      if(d>3f)carsMoved++; }
    foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.PedestrianAI>(FindObjectsSortMode.None)){
      if(!ped0.TryGetValue(v.GetInstanceID(),out var p0))continue;
      float d=Vector3.Distance(p0,v.transform.position); pedsSeen++; pedDist+=d;
      if(d>1f)pedsMoved++; }
    Debug.Log($"P18_OBSERVED carsMoved={carsMoved}/{carsSeen} avgCar={(carsSeen>0?carDist/carsSeen:0):F1}m "+
      $"pedsMoved={pedsMoved}/{pedsSeen} avgPed={(pedsSeen>0?pedDist/pedsSeen:0):F1}m");
    Check("traffic_observed_moving",carsMoved>=6,carsMoved.ToString());
    Check("peds_observed_moving",pedsMoved>=8,pedsMoved.ToString());
    var pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    var bike=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    if(bike){var rb=bike.GetComponent<Rigidbody>(); if(rb){rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;}
     bike.transform.position=new Vector3(-39f,0.6f,-16f); bike.transform.rotation=Quaternion.Euler(0,180f,0);}
    if(pc){pc.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);pc.Rig.Snap();} step=4;}
   else if(step==4&&t>11){Shot("phase18-alley.png");
    var pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    if(pc){pc.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseFar);pc.Rig.Snap();} step=5;}
   else if(step==5&&t>12.5){Shot("phase18-city.png");
    if(saved!=null)OjolEgypt.Core.SaveSystem.ImportJson(saved);
    Debug.Log($"P18_RESULT fails={fails}"); armed=false; EditorApplication.Exit(fails==0?0:1);}
  }
 }
}
