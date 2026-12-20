using UnityEditor; using UnityEngine; using System.IO;
namespace OjolEgypt.EditorTools {
 // Hero-district screenshots: corner, aerial, shopfront. Batchmode play.
 [InitializeOnLoad]
 public static class HeroShot {
  static double start; static bool done; static double duskAt;
  public static bool armed { get=>EditorPrefs.GetBool("ojol_hero",false);
                             set=>EditorPrefs.SetBool("ojol_hero",value); }
  static HeroShot(){ EditorApplication.update+=Tick; }
  public static void Run(){ armed=true; BuildScene.Build(); EditorApplication.EnterPlaymode(); }
  static void Shot(string name,Vector3 pos,Vector3 look){
   var cam=Camera.main; cam.transform.position=pos; cam.transform.LookAt(look);
   var rt=new RenderTexture(1600,900,24); cam.targetTexture=rt; cam.Render();
   RenderTexture.active=rt; var tex=new Texture2D(1600,900,TextureFormat.RGB24,false);
   tex.ReadPixels(new Rect(0,0,1600,900),0,0); tex.Apply();
   Directory.CreateDirectory("Screenshots");
   File.WriteAllBytes("Screenshots/"+name,tex.EncodeToPNG());
   cam.targetTexture=null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
   Debug.Log("HERO_SHOT "+name);
  }
  static void Tick(){
   if(duskAt>0){ if(EditorApplication.timeSinceStartup-duskAt<1.6) return;
     duskAt=0; Shot("hero-dusk.png",new Vector3(2f,3.4f,14f),new Vector3(-25f,7.5f,-25f));
     EditorApplication.Exit(0); return; }
   if(!armed||!EditorApplication.isPlaying||done) return;
   if(start==0) start=EditorApplication.timeSinceStartup;
   if(EditorApplication.timeSinceStartup-start<7) return;
   done=true; armed=false;
   OjolEgypt.Core.SaveSystem.Data.dayTime=10.2f;
   var canvas=Object.FindFirstObjectByType<Canvas>();
   if(canvas) canvas.gameObject.SetActive(false);
   var hero=GameObject.Find("Chunk_3_3");
   int rends=0; long verts=0;
   if(hero) foreach(var mf in hero.GetComponentsInChildren<MeshFilter>()){
     var r=mf.GetComponent<Renderer>();
     if(r&&r.enabled){ rends++; if(mf.sharedMesh) verts+=mf.sharedMesh.vertexCount; } }
   Debug.Log($"HERO_STATS chunkRenderers={rends} chunkVerts={verts} "+
     $"totalRenderers={Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length}");
   Shot("hero-corner.png",new Vector3(2f,3.4f,14f),new Vector3(-25f,7.5f,-25f));
   Shot("hero-aerial.png",new Vector3(16f,34f,16f),new Vector3(-42f,2f,-42f));
   Shot("hero-shopfront.png",new Vector3(7f,2.6f,-23f),new Vector3(-11f,3.4f,-24f));
   OjolEgypt.Core.SaveSystem.Data.dayTime=18.1f;
   duskAt=EditorApplication.timeSinceStartup; // let DayCycle apply dusk light
  }
 }
}
