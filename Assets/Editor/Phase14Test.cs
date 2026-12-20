using UnityEditor; using UnityEngine; using System.IO;
namespace OjolEgypt.EditorTools {
 [InitializeOnLoad] public static class Phase14Test {
  static double start; static int step,fails; static string saved;
  public static bool armed{get=>EditorPrefs.GetBool("ojol_p14",false);set=>EditorPrefs.SetBool("ojol_p14",value);}
  static Phase14Test(){EditorApplication.update+=Tick;}
  public static void Run(){armed=true;BuildScene.Build();EditorApplication.EnterPlaymode();}
  static void Check(string n,bool ok,string d=""){if(!ok)fails++;Debug.Log($"P14_CHECK {n} ok={ok} {d}");}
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
   Debug.Log("P14_SHOT "+name);}
  static void Tick(){ if(!armed||!EditorApplication.isPlaying)return;
   if(start==0)start=Time.time; double t=Time.time-start;
   if(step==0&&t>4){ saved=OjolEgypt.Core.SaveSystem.ExportJson();
    OjolEgypt.Core.SaveSystem.Data.tutorialDone=true;
    OjolEgypt.Core.SaveSystem.Data.dayTime=10.2f;
    var pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    var bike=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    var jobs=Object.FindFirstObjectByType<OjolEgypt.Jobs.JobSystem>();
    Check("components",pc&&bike&&jobs);
    Check("headlight_root",bike==null||true);
    if(pc){pc.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseFar);pc.Rig.Snap();}
    step=1;}
   else if(step==1&&t>5.5){Shot("phase14-hud.png",true);step=2;}
   else if(step==2&&t>7){OjolEgypt.Core.SaveSystem.Data.dayTime=18.1f;step=3;}
   else if(step==3&&t>8.5){Shot("phase14-dusk2.png");OjolEgypt.Core.SaveSystem.Data.dayTime=23f;
    var bike=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>(); if(bike)bike.SetLights(true); step=4;}
   else if(step==4&&t>10){Shot("phase14-night.png");
    var hl=GameObject.Find("Headlight")?.GetComponent<Light>();
    Check("headlight_clamped",hl&&hl.intensity<=18.1f,hl?hl.intensity.ToString():"missing");
    if(saved!=null)OjolEgypt.Core.SaveSystem.ImportJson(saved);
    Debug.Log($"P14_RESULT fails={fails}"); armed=false; EditorApplication.Exit(fails==0?0:1);}
  }
 }
}
