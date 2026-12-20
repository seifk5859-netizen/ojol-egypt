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
    Build();
    EditorApplication.EnterPlaymode();
  }
 }
 // Captures screenshot a few seconds into play mode, then exits editor (batchmode).
 [InitializeOnLoad]
 public static class PlayScreenshot {
  static double start; static bool done;
  static PlayScreenshot(){ EditorApplication.update+=Tick; }
  static void Tick(){
    if(!EditorApplication.isPlaying||done) return;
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
      Debug.Log("SCREENSHOT_TAKEN");
      EditorApplication.Exit(0);
    }
  }
 }
}
