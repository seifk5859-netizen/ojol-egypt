using UnityEditor; using UnityEngine; using System.IO;
namespace OjolEgypt.EditorTools {
 [InitializeOnLoad] public static class Phase17Test {
  static double start; static int step,fails; static string saved;
  public static bool armed{get=>EditorPrefs.GetBool("ojol_p17",false);set=>EditorPrefs.SetBool("ojol_p17",value);}
  static Phase17Test(){EditorApplication.update+=Tick;}
  public static void Run(){armed=true;BuildScene.Build();EditorApplication.EnterPlaymode();}
  static void Check(string n,bool ok,string d=""){if(!ok)fails++;Debug.Log($"P17_CHECK {n} ok={ok} {d}");}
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
   Debug.Log("P17_SHOT "+name);}
  static void Tick(){ if(!armed||!EditorApplication.isPlaying)return;
   if(start==0)start=Time.time; double t=Time.time-start;
   if(step==0&&t>4){ saved=OjolEgypt.Core.SaveSystem.ExportJson();
    OjolEgypt.Core.SaveSystem.Data.tutorialDone=true;
    OjolEgypt.Core.SaveSystem.Data.dayTime=10.2f;
    var pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    var bike=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    var jobs=Object.FindFirstObjectByType<OjolEgypt.Jobs.JobSystem>();
    Check("components",pc&&bike&&jobs);
    int rends=Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length;
    long verts=0; foreach(var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None)) if(mf.sharedMesh) verts+=mf.sharedMesh.vertexCount;
    Debug.Log($"P17_PERF renderers={rends} meshVerts={verts}");
    Check("renderers_budget",rends<9000,rends.ToString());
    if(pc){pc.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);pc.Rig.Snap();}
    step=1;}
   else if(step==1&&t>5.5){Shot("phase17-hud.png",true);step=2;}
   else if(step==2&&t>7){Shot("phase17-closeup.png");
    var pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    var bike=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    int peds=Object.FindObjectsByType<OjolEgypt.AI.PedestrianAI>(FindObjectsSortMode.None).Length;
    int cars=Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsSortMode.None).Length;
    Debug.Log($"P17_LIFE peds={peds} traffic={cars}");
    Check("life_density",peds>=10&&cars>=8,$"peds={peds} cars={cars}");
    if(bike){var rb=bike.GetComponent<Rigidbody>(); if(rb){rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;}
     bike.transform.position=new Vector3(-39f,0.6f,-16f); bike.transform.rotation=Quaternion.Euler(0,180f,0);}
    if(pc){pc.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);pc.Rig.Snap();} step=3;}
   else if(step==3&&t>9){Shot("phase17-alley.png");
    var pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    if(pc){pc.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseFar);pc.Rig.Snap();} step=4;}
   else if(step==4&&t>10.5){Shot("phase17-city.png");
    if(saved!=null)OjolEgypt.Core.SaveSystem.ImportJson(saved);
    Debug.Log($"P17_RESULT fails={fails}"); armed=false; EditorApplication.Exit(fails==0?0:1);}
  }
 }
}
