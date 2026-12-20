using UnityEditor; using UnityEngine; using UnityEngine.UI; using System.IO; using System.Collections.Generic;
namespace OjolEgypt.EditorTools {
 // Phase 23 quality pass: vehicle grounding/panel depth (P24Trim),
 // darker asphalt + pavement, ficus tufts, zoomed readable minimap,
 // lighter HUD chrome, camera speed pull-back/look-ahead, job pay on
 // road distance. Screenshots: hud, closeup, alley, night.
 // xvfb-run Unity -batchmode -projectPath . -executeMethod OjolEgypt.EditorTools.Phase24Test.Run -logFile -
 [InitializeOnLoad] public static class Phase24Test {
  static double start; static int step,fails; static string saved;
  static int frame0; static Vector3 spawnPos; static Quaternion spawnRot;
  static readonly Dictionary<int,Vector3> traffic0=new Dictionary<int,Vector3>();
  static readonly Dictionary<int,Vector3> ped0=new Dictionary<int,Vector3>();
  public static bool armed{get=>EditorPrefs.GetBool("ojol_p24",false);set=>EditorPrefs.SetBool("ojol_p24",value);}
  static Phase24Test(){EditorApplication.update+=Tick;}
  public static void Run(){armed=true;BuildScene.Build();EditorApplication.EnterPlaymode();}
  static void Check(string n,bool ok,string d=""){if(!ok)fails++;Debug.Log($"P24_CHECK {n} ok={ok} {d}");}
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
   Debug.Log("P24_SHOT "+name);}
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
    if(bike){spawnPos=bike.transform.position;spawnRot=bike.transform.rotation;}
    int p23=0,p19=0;
    foreach(var tr in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)){
     if(tr.name=="P24Trim")p23++; if(tr.name=="P19Trim")p19++; }
    Debug.Log($"P24_TRIM p23={p23} p19={p19}");
    Check("vehicle_p24_trim",p23>=10,p23.ToString());
    var gas=GameObject.Find("GasBtn"); var rev=GameObject.Find("ReverseBtn");
    var wheelie=GameObject.Find("WheelieBtn"); var camB=GameObject.Find("CameraBtn");
    bool uiOk=gas&&rev&&wheelie&&camB;
    if(uiOk){ var gr=gas.GetComponent<RectTransform>(); var rr=rev.GetComponent<RectTransform>();
      var wr=wheelie.GetComponent<RectTransform>(); var cr=camB.GetComponent<RectTransform>();
      Debug.Log($"P24_UI gas={gr.sizeDelta} rev={rr.sizeDelta} wheelie={wr.sizeDelta} cam={cr.sizeDelta}");
      uiOk=gr.sizeDelta.x<=136f&&rr.sizeDelta.x>=100f&&wr.sizeDelta.x<=60f&&cr.sizeDelta.x<=60f; }
    Check("right_buttons_redesigned",uiOk);
    var map=Object.FindFirstObjectByType<OjolEgypt.UI.Minimap>();
    Check("minimap_zoomed",map&&map.worldRadius<=100f,map?map.worldRadius.ToString("F0"):"none");
    int mapRoads=0; float roadAlpha=0f;
    foreach(var mt in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
      if(mt.name=="MapRoad"&&mt.gameObject.activeInHierarchy){mapRoads++;
        var img=mt.GetComponent<Image>(); if(img)roadAlpha=Mathf.Max(roadAlpha,img.color.a);}
    Debug.Log($"P24_MINIMAP roads={mapRoads} alpha={roadAlpha:F2}");
    Check("minimap_roads_bright",mapRoads>=4&&roadAlpha>=0.5f,$"{mapRoads}/{roadAlpha:F2}");
    int rends=0;
    foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
      if(r.enabled&&r.gameObject.activeInHierarchy)rends++;
    Debug.Log($"P24_PERF renderers={rends}");
    Check("renderers_budget",rends<9000,rends.ToString());
    foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsSortMode.None))
      traffic0[v.GetInstanceID()]=v.transform.position;
    foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.PedestrianAI>(FindObjectsSortMode.None))
      ped0[v.GetInstanceID()]=v.transform.position;
    Check("traffic_present",traffic0.Count>=10,traffic0.Count.ToString());
    Check("peds_present",ped0.Count>=10,ped0.Count.ToString());
    if(jobs){ int bad=0; float paySum=0f,distSum=0f;
      for(int i=0;i<20;i++){ var j=jobs.GenerateOffer(); paySum+=j.pay;
        distSum+=j.pickupKm+j.distanceKm;
        if(j.pay<=0||j.distanceKm<=0||(j.pickupName+j.dropoffName).Contains("�"))bad++;
        jobs.Offers.Remove(j); }
      Debug.Log($"P24_JOBS meanPay={paySum/20f:F0} meanRoadKm={distSum/20f:F2} bad={bad}/20");
      Check("job_offers_sane",bad==0); }
    float crow=Vector3.Distance(Vector3.zero,new Vector3(100f,0f,100f));
    float road=OjolEgypt.Jobs.JobSystem.RoadDistance(Vector3.zero,new Vector3(100f,0f,100f));
    Check("road_distance_diagonal",road>crow*1.15f&&road<210f,road.ToString("F0"));
    string json=OjolEgypt.Core.SaveSystem.ExportJson();
    Check("save_roundtrip",OjolEgypt.Core.SaveSystem.ImportJson(json));
    if(pc){ pc.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear); pc.Rig.Snap();
      Check("camera_speed_amount",pc.Rig.SpeedAmount>=0f&&pc.Rig.SpeedAmount<=1f); }
    step=1;}
   else if(step==1&&t>6){ Shot("phase24-hud.png",true); step=2; }
   else if(step==2&&t>7.5){ Shot("phase24-closeup.png"); step=3; }
   else if(step==3&&t>10.5){
    int carsMoved=0,pedsMoved=0;
    foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsSortMode.None))
      if(traffic0.TryGetValue(v.GetInstanceID(),out var p0)&&Vector3.Distance(p0,v.transform.position)>3f)carsMoved++;
    foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.PedestrianAI>(FindObjectsSortMode.None))
      if(ped0.TryGetValue(v.GetInstanceID(),out var p0)&&Vector3.Distance(p0,v.transform.position)>1f)pedsMoved++;
    Debug.Log($"P24_OBSERVED carsMoved={carsMoved} pedsMoved={pedsMoved}");
    Check("traffic_moving",carsMoved>=5,carsMoved.ToString());
    Check("peds_moving",pedsMoved>=5,pedsMoved.ToString());
    var pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    var bike=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    if(bike){var rb=bike.GetComponent<Rigidbody>(); if(rb){rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;}
     bike.transform.position=new Vector3(-39f,0.6f,-16f); bike.transform.rotation=Quaternion.Euler(0,180f,0);}
    if(pc){pc.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);pc.Rig.Snap();}
    step=4;}
   else if(step==4&&t>13){
    var pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    float alley=pc&&pc.Rig?pc.Rig.AlleyAmount:-1f;
    Debug.Log($"P24_ALLEY inAlley={alley:F2}");
    Check("alley_camera_engaged",alley>0.25f,alley.ToString("F2"));
    Shot("phase24-alley.png");
    // night angle: back at spawn street after dark (lighting/sky check)
    var bike=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    if(bike){var rb=bike.GetComponent<Rigidbody>(); if(rb){rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;}
     bike.transform.position=spawnPos; bike.transform.rotation=spawnRot;}
    OjolEgypt.Core.SaveSystem.Data.dayTime=20.6f;
    if(pc){pc.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);pc.Rig.Snap();}
    step=5;}
   else if(step==5&&t>15.5){
    Shot("phase24-night.png");
    double fps=(Time.frameCount-frame0)/System.Math.Max(0.01,t);
    Debug.Log($"P24_FPS editorAvg={fps:F1} (software render, not a phone measure)");
    if(saved!=null)OjolEgypt.Core.SaveSystem.ImportJson(saved);
    Debug.Log($"P24_RESULT fails={fails}"); armed=false; EditorApplication.Exit(fails==0?0:1);}
  }
 }
}
