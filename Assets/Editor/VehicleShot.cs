using UnityEditor; using UnityEngine; using System.IO; using System.Collections.Generic;
using OjolEgypt.AI;
namespace OjolEgypt.EditorTools {
 // Traffic-vehicle verification: every kind spawns its Blender model (not the
 // primitive fallback), paint tints vary, police sirens exist for
 // PoliceSystem, tri/renderer counts per vehicle, in-traffic + lineup shots.
 [InitializeOnLoad]
 public static class VehicleShot {
  static double start; static int step, fails, frame0; static double t0;
  public static bool armed { get=>EditorPrefs.GetBool("ojol_veh",false);
                             set=>EditorPrefs.SetBool("ojol_veh",value); }
  static VehicleShot(){ EditorApplication.update+=Tick; }
  public static void Run(){ armed=true; BuildScene.Build(); EditorApplication.EnterPlaymode(); }
  static void Check(string n,bool ok,string d=""){ if(!ok) fails++;
   Debug.Log($"VEH_CHECK {n} ok={ok} {d}"); }
  static void Shot(string name,Vector3 pos,Vector3 look){
   var cam=Camera.main; cam.transform.position=pos; cam.transform.LookAt(look);
   var rt=new RenderTexture(1600,900,24); cam.targetTexture=rt; cam.Render();
   RenderTexture.active=rt; var tex=new Texture2D(1600,900,TextureFormat.RGB24,false);
   tex.ReadPixels(new Rect(0,0,1600,900),0,0); tex.Apply();
   Directory.CreateDirectory("Screenshots/traffic_vehicles");
   File.WriteAllBytes("Screenshots/traffic_vehicles/"+name,tex.EncodeToPNG());
   cam.targetTexture=null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
   Debug.Log("VEH_SHOT "+name); }
  static long Tris(GameObject go){ long t=0;
   foreach(var mf in go.GetComponentsInChildren<MeshFilter>(true))
    if(mf.sharedMesh) for(int i=0;i<mf.sharedMesh.subMeshCount;i++)
     t+=(long)mf.sharedMesh.GetIndexCount(i)/3;
   return t; }
  static void Tick(){
   if(!armed||!EditorApplication.isPlaying) return;
   if(start==0){ start=EditorApplication.timeSinceStartup; frame0=Time.frameCount; t0=Time.realtimeSinceStartup; }
   double el=EditorApplication.timeSinceStartup-start;
   if(step==0&&el>8){ step=1;
    OjolEgypt.Core.SaveSystem.Data.dayTime=10.2f;
    var canvas=Object.FindFirstObjectByType<Canvas>();
    if(canvas) canvas.gameObject.SetActive(false);
    var traffic=Object.FindObjectsByType<TrafficAI>(FindObjectsSortMode.None);
    Debug.Log($"VEH_STATS traffic={traffic.Length} fps={(Time.frameCount-frame0)/(Time.realtimeSinceStartup-t0):F1}");
    var kinds=new HashSet<VehicleKind>(); var paintCols=new HashSet<string>();
    string[] models={"CarSedan","CarHatch","CarSUV","Taxi","Police","Pickup",
      "PickupLoad","TruckBox","TruckTarp","TrailerTruck","PanelVan","Microbus","TukTuk"};
    foreach(var t in traffic){
     kinds.Add(t.kind);
     string child=t.transform.childCount>0?t.transform.GetChild(0).name:"<none>";
     bool isModel=System.Array.IndexOf(models,child)>=0;
     Check("model_"+t.kind,isModel,$"child={child}");
     int rends=t.GetComponentsInChildren<Renderer>(true).Length;
     Debug.Log($"VEH_VEHICLE kind={t.kind} model={child} tris={Tris(t.gameObject)} renderers={rends}");
     foreach(var r in t.GetComponentsInChildren<Renderer>(true))
      foreach(var m in r.sharedMaterials)
       if(m&&m.name.StartsWith("CarPaint")) paintCols.Add(m.color.ToString());
    }
    foreach(VehicleKind k in System.Enum.GetValues(typeof(VehicleKind)))
     Check("kind_present_"+k,kinds.Contains(k));
    Check("paint_tints_vary",paintCols.Count>=2,$"distinct={paintCols.Count}");
    bool sirenR=false,sirenB=false;
    foreach(var tr in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)){
     if(tr.name=="SirenR") sirenR=true; if(tr.name=="SirenB") sirenB=true; }
    Check("sirens_exist",sirenR&&sirenB,$"R={sirenR} B={sirenB}");
    Shot("unity_intraffic.png",new Vector3(11f,6.5f,-15f),new Vector3(-2f,1f,12f));
    Shot("unity_street.png",new Vector3(3.2f,2.0f,-13f),new Vector3(3.2f,1.2f,14f));
    // lineup: one of each kind across the z=0 road, facing the camera
    var seen=new Dictionary<VehicleKind,TrafficAI>();
    foreach(var t in traffic) if(!seen.ContainsKey(t.kind)) seen[t.kind]=t;
    var order=new[]{VehicleKind.Car,VehicleKind.Taxi,VehicleKind.Police,
      VehicleKind.Pickup,VehicleKind.Van,VehicleKind.Microbus,VehicleKind.TukTuk,
      VehicleKind.Truck,VehicleKind.Trailer};
    for(int i=0;i<order.Length;i++){ var t=seen[order[i]];
     t.enabled=false; t.gameObject.SetActive(true);
     t.transform.position=new Vector3(-26f+i*6.5f,0.7f,4f);
     t.transform.rotation=Quaternion.Euler(0,180f,0); }
   }
   if(step==1&&el>10){ step=2;
    Shot("unity_lineup.png",new Vector3(0f,5.5f,-17f),new Vector3(0f,1.2f,4f));
    Shot("unity_lineup_side.png",new Vector3(-30f,3.2f,-9f),new Vector3(6f,1.2f,4f));
    Debug.Log($"VEH_DONE fails={fails}");
    armed=false; EditorApplication.Exit(fails>0?1:0);
   }
  }
 }
}
