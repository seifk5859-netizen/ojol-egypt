using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine; using System.IO;
namespace OjolEgypt.EditorTools {
 public static class BuildScene {
  [MenuItem("OjolEgypt/Build Main Scene")]
  public static void Build(){
    var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
    var go=new GameObject("Bootstrap"); go.AddComponent<OjolEgypt.Core.Bootstrap>();
    Directory.CreateDirectory("Assets/Scenes");
    EditorSceneManager.SaveScene(scene,"Assets/Scenes/Main.unity");
    EditorBuildSettings.scenes=new[]{ new EditorBuildSettingsScene("Assets/Scenes/Main.unity",true) };
    Debug.Log("SCENE_BUILT");
  }
  public static void Screenshot(){
    PlayScreenshot.armed=true; Build();
    EditorApplication.EnterPlaymode();
  }
 }
 // Captures screenshot a few seconds into play mode, then exits editor (batchmode).
 [InitializeOnLoad]
 public static class PlayScreenshot {
  static double start; static bool done; public static bool armed { get=>EditorPrefs.GetBool("ojol_shot",false); set=>EditorPrefs.SetBool("ojol_shot",value); }
  static PlayScreenshot(){ EditorApplication.update+=Tick; }
  static void Tick(){
    if(!armed||!EditorApplication.isPlaying||done) return;
    if(start==0) start=EditorApplication.timeSinceStartup;
    if(EditorApplication.timeSinceStartup-start>6){
      done=true;
      Directory.CreateDirectory("Screenshots");
      var bike=GameObject.Find("Bike"); foreach(var r in bike.GetComponentsInChildren<Renderer>()) Debug.Log("RENDERER "+r.name+" bounds="+r.bounds.center+" size="+r.bounds.size);
      Debug.Log("BIKE_POS "+(bike?bike.transform.position.ToString():"null")+" renderers="+(bike?bike.GetComponentsInChildren<Renderer>().Length:0));
      var cam=Camera.main; cam.transform.position=new Vector3(-3.5f,2f,-5f); cam.transform.LookAt(new Vector3(0f,1f,0f)); var rt=new RenderTexture(1280,720,24);
      cam.targetTexture=rt; cam.Render();
      RenderTexture.active=rt; var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);
      tex.ReadPixels(new Rect(0,0,1280,720),0,0); tex.Apply();
      File.WriteAllBytes("Screenshots/gameplay.png",tex.EncodeToPNG());
      armed=false; Debug.Log("SCREENSHOT_TAKEN");
      EditorApplication.Exit(0);
    }
  }
 }
}
namespace OjolEgypt.EditorTools {
 // End-to-end job loop test in play mode: accept offer, teleport pickup->dropoff,
 // assert money/jobsDone increased, capture 2 screenshots, exit 0/1.
 [InitializeOnLoad]
 public static class PlayJobTest {
  static double start; static int step; static int money0, jobs0; public static bool armed { get=>EditorPrefs.GetBool("ojol_test",false); set=>EditorPrefs.SetBool("ojol_test",value); }
  static PlayJobTest(){ EditorApplication.update+=Tick; }
  public static void Run(){ armed=true; BuildScene.Build(); EditorApplication.EnterPlaymode(); }
  static void Shot(string name){ var cam=Camera.main; var rt=new RenderTexture(1280,720,24);
   cam.targetTexture=rt; cam.Render(); RenderTexture.active=rt;
   var tex=new Texture2D(1280,720,TextureFormat.RGB24,false); tex.ReadPixels(new Rect(0,0,1280,720),0,0); tex.Apply();
   Directory.CreateDirectory("Screenshots"); File.WriteAllBytes("Screenshots/"+name,tex.EncodeToPNG());
   cam.targetTexture=null; }
  static void Tick(){
   if(!armed||!EditorApplication.isPlaying) return;
   if(start==0) start=EditorApplication.timeSinceStartup;
   double t=EditorApplication.timeSinceStartup-start;
   var jobs=OjolEgypt.Jobs.JobSystem.I; var bike=GameObject.Find("Bike");
   if(step==0&&t>3){ money0=OjolEgypt.Core.SaveSystem.Data.money; jobs0=OjolEgypt.Core.SaveSystem.Data.jobsDone;
    if(jobs.Offers.Count==0) jobs.GenerateOffer();
    jobs.Accept(jobs.Offers[0]); Debug.Log("TEST accepted pay="+jobs.Active.pay); step=1; }
   else if(step==1&&t>4){ bike.transform.position=jobs.Active.pickup+Vector3.up*0.7f;
    bike.GetComponent<Rigidbody>().linearVelocity=Vector3.zero; step=2; }
   else if(step==2&&t>6){ Debug.Log("TEST stage after pickup="+jobs.Active?.stage);
    bike.transform.position=jobs.Active.dropoff+Vector3.up*0.7f;
    bike.GetComponent<Rigidbody>().linearVelocity=Vector3.zero; step=3; }
   else if(step==3&&t>8){
    var d=OjolEgypt.Core.SaveSystem.Data;
    bool ok=jobs.Active==null&&d.jobsDone==jobs0+1&&d.money>money0;
    Debug.Log($"TEST_RESULT ok={ok} money {money0}->{d.money} jobs {jobs0}->{d.jobsDone}");
    OjolEgypt.Core.SaveSystem.Data.dayTime=10f; bike.transform.position=new Vector3(0,0.7f,0); bike.transform.rotation=Quaternion.identity; var cam=Camera.main; cam.transform.position=bike.transform.position+new Vector3(-6f,3.5f,-8f);
    cam.transform.LookAt(bike.transform.position+Vector3.up);
    Shot("gameplay.png");
    cam.transform.position=new Vector3(0,26f,-42f); cam.transform.LookAt(new Vector3(0,2f,20f));
    Shot("city-overview.png");
    Debug.Log("SCREENSHOTS_TAKEN drawcalls~renderers="+Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length);
    armed=false; EditorApplication.Exit(ok?0:1); }
  }
 }
}
