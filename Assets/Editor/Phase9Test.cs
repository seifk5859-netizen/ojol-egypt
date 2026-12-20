using UnityEditor; using UnityEngine; using System.IO;
namespace OjolEgypt.EditorTools {
 [InitializeOnLoad] public static class Phase9Test {
  static double start; static int step,fails; static string savedJson; static int savedSlot;
  public static bool armed{get=>EditorPrefs.GetBool("ojol_p9",false);set=>EditorPrefs.SetBool("ojol_p9",value);}
  static Phase9Test(){EditorApplication.update+=Tick;}
  public static void Run(){armed=true;BuildScene.Build();EditorApplication.EnterPlaymode();}
  static void Check(string n,bool ok,string d=""){if(!ok)fails++;Debug.Log($"P9_CHECK {n} ok={ok} {d}");}
  static void Shot(string name){var cam=Camera.main;var rt=new RenderTexture(1280,720,24);var prev=cam.targetTexture;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();cam.targetTexture=prev;RenderTexture.active=null;Directory.CreateDirectory("Screenshots");File.WriteAllBytes("Screenshots/"+name,tex.EncodeToPNG());Object.Destroy(tex);Object.Destroy(rt);}
  static void Tick(){if(!armed||!EditorApplication.isPlaying)return;if(start==0)start=EditorApplication.timeSinceStartup;double t=EditorApplication.timeSinceStartup-start;
   if(step==0&&t>3){savedJson=OjolEgypt.Core.SaveSystem.ExportJson();savedSlot=OjolEgypt.Core.SaveSystem.ActiveSlot;
    var ev=Object.FindFirstObjectByType<OjolEgypt.Systems.EventsSystem>();
    var up=Object.FindFirstObjectByType<OjolEgypt.Systems.UpgradeVisuals>();
    var saves=Object.FindFirstObjectByType<OjolEgypt.UI.SaveSlotsPanel>();
    var jobs=Object.FindFirstObjectByType<OjolEgypt.Jobs.JobSystem>();
    Check("components",ev&&up&&saves&&jobs);
    if(ev){Check("event_rotation",OjolEgypt.Systems.EventsSystem.KindForDay(3)==OjolEgypt.Systems.EventKind.Ramadan
      &&OjolEgypt.Systems.EventsSystem.KindForDay(4)==OjolEgypt.Systems.EventKind.Wedding
      &&OjolEgypt.Systems.EventsSystem.KindForDay(5)==OjolEgypt.Systems.EventKind.MarketRush);
     ev.Setup(3);Check("ramadan_mini",ev.Kind==OjolEgypt.Systems.EventKind.Ramadan&&ev.MiniActive&&ev.Need==8);
     int money0=OjolEgypt.Core.SaveSystem.Data.money;
     for(int i=0;i<8;i++)ev.Collect();
     Check("ramadan_reward",!ev.MiniActive&&OjolEgypt.Core.SaveSystem.Data.money>money0
       &&OjolEgypt.Core.SaveSystem.Data.eventWins>=1,$"money {money0}->{OjolEgypt.Core.SaveSystem.Data.money}");
     ev.Setup(4);Check("wedding_mini",ev.Kind==OjolEgypt.Systems.EventKind.Wedding&&ev.Need==6);
     ev.Setup(5);Check("market_mini",ev.Kind==OjolEgypt.Systems.EventKind.MarketRush&&ev.Need==10);}
    if(jobs){bool sawNew=false;for(int i=0;i<60;i++){var j=jobs.GenerateOffer();
      if((int)j.type>=13)sawNew=true;}
     Check("new_job_types",sawNew&&OjolEgypt.Jobs.JobSystem.TypeLabel(OjolEgypt.Jobs.JobType.Iftar).Length>0);
     jobs.Offers.Clear();}
    if(up){OjolEgypt.Core.SaveSystem.Data.bikeTier=4;OjolEgypt.Core.SaveSystem.Data.houseTier=3;up.Refresh(true);
     Check("upgrade_visuals",GameObject.Find("BikeTierParts")!=null&&GameObject.Find("HouseTierParts")!=null);}
    if(saves){saves.Open();Check("saves_open",saves.PanelActive&&Time.timeScale==0f);Shot("phase9-saves.png");saves.Close();
     Check("saves_close",!saves.PanelActive&&Time.timeScale==1f);}
    string json=OjolEgypt.Core.SaveSystem.ExportJson();
    Check("export_import",OjolEgypt.Core.SaveSystem.ImportJson(json)&&!OjolEgypt.Core.SaveSystem.ImportJson("{bad"));
    OjolEgypt.Core.SaveSystem.Data.bigText=true;saves.ApplyAccessibility();
    Check("accessibility",OjolEgypt.Core.SaveSystem.Data.bigText);
    int renderers=Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length;
    Check("renderer_budget",renderers<10000,$"renderers={renderers}");
    Shot("phase9-gameplay.png");step=1;}
   else if(step==1&&t>6){
    if(savedJson!=null){OjolEgypt.Core.SaveSystem.ImportJson(savedJson);}
    Debug.Log($"P9_RESULT fails={fails}");armed=false;EditorApplication.Exit(fails==0?0:1);}}
 }
}
