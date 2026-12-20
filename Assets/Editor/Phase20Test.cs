using UnityEditor; using UnityEngine; using System.IO; using System.Collections.Generic;
namespace OjolEgypt.EditorTools {
 // Phase 20: quality-pass verification + screenshots.
 // Unity -batchmode -projectPath . -executeMethod OjolEgypt.EditorTools.Phase20Test.Run -logFile -
 [InitializeOnLoad] public static class Phase20Test {
  static double start; static int step,fails; static string saved;
  static readonly Dictionary<int,Vector3> traffic0=new Dictionary<int,Vector3>();
  static readonly Dictionary<int,Vector3> ped0=new Dictionary<int,Vector3>();
  public static bool armed{get=>EditorPrefs.GetBool("ojol_p20",false);set=>EditorPrefs.SetBool("ojol_p20",value);}
  static Phase20Test(){EditorApplication.update+=Tick;}
  public static void Run(){armed=true;BuildScene.Build();EditorApplication.EnterPlaymode();}
  static void Check(string n,bool ok,string d=""){if(!ok)fails++;Debug.Log($"P20_CHECK {n} ok={ok} {d}");}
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
   Debug.Log("P20_SHOT "+name);}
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
    Debug.Log($"P20_PERF renderers={rends} meshVerts={verts} "+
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
      Debug.Log($"P20_JOBS meanPay={paySum/20f:F0} bad={bad}/20");
      Check("job_offers_sane",bad==0); }
    // save roundtrip
    string json=OjolEgypt.Core.SaveSystem.ExportJson();
    Check("save_roundtrip",OjolEgypt.Core.SaveSystem.ImportJson(json));
    if(pc){ pc.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear); pc.Rig.Snap(); }
    step=1;}
   else if(step==1&&t>5.5){Shot("phase20-hud.png",true);step=2;}
   else if(step==2&&t>7){Shot("phase20-closeup.png");
    var bike=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    var cam=Camera.main;
    if(bike&&cam){ Vector3 bp=bike.transform.position;
      cam.transform.position=bp+new Vector3(2.6f,1.5f,-1.2f);
      cam.transform.LookAt(bp+new Vector3(0f,1.0f,0.4f));
      var canvas=Object.FindFirstObjectByType<Canvas>();
      if(canvas)canvas.gameObject.SetActive(false);
      Shot("phase20-rider.png");
      if(canvas)canvas.gameObject.SetActive(true); }
    step=3;}
   else if(step==3&&t>10){
    int carsMoved=0,pedsMoved=0;
    foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsSortMode.None))
      if(traffic0.TryGetValue(v.GetInstanceID(),out var p0)&&Vector3.Distance(p0,v.transform.position)>3f)carsMoved++;
    foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.PedestrianAI>(FindObjectsSortMode.None))
      if(ped0.TryGetValue(v.GetInstanceID(),out var p0)&&Vector3.Distance(p0,v.transform.position)>1f)pedsMoved++;
    Debug.Log($"P20_OBSERVED carsMoved={carsMoved} pedsMoved={pedsMoved}");
    Check("traffic_moving",carsMoved>=5,carsMoved.ToString());
    Check("peds_moving",pedsMoved>=5,pedsMoved.ToString());
    var pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    var bike=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    if(bike){var rb=bike.GetComponent<Rigidbody>(); if(rb){rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;}
     bike.transform.position=new Vector3(-39f,0.6f,-16f); bike.transform.rotation=Quaternion.Euler(0,180f,0);}
    if(pc){pc.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);pc.Rig.Snap();}
    step=4;}
   else if(step==4&&t>11.5){Shot("phase20-alley.png");
    OjolEgypt.Core.SaveSystem.Data.dayTime=21.5f; step=5;}
   else if(step==5&&t>13.5){Shot("phase20-night.png");
    if(saved!=null)OjolEgypt.Core.SaveSystem.ImportJson(saved);
    Debug.Log($"P20_RESULT fails={fails}"); armed=false; EditorApplication.Exit(fails==0?0:1);}
  }
 }
}
