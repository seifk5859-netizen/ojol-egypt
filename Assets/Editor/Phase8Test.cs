using UnityEditor; using UnityEngine; using System.IO;
namespace OjolEgypt.EditorTools {
 [InitializeOnLoad] public static class Phase8Test {
  static double start; static int step,fails; static string savedJson; static float fpsSum; static int fpsN;
  public static bool armed{get=>EditorPrefs.GetBool("ojol_p8",false);set=>EditorPrefs.SetBool("ojol_p8",value);}
  static Phase8Test(){EditorApplication.update+=Tick;}
  public static void Run(){armed=true;BuildScene.Build();EditorApplication.EnterPlaymode();}
  static void Check(string n,bool ok,string d=""){if(!ok)fails++;Debug.Log($"P8_CHECK {n} ok={ok} {d}");}
  static void Shot(string name){var cam=Camera.main;var rt=new RenderTexture(1280,720,24);var prev=cam.targetTexture;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();cam.targetTexture=prev;RenderTexture.active=null;Directory.CreateDirectory("Screenshots");File.WriteAllBytes("Screenshots/"+name,tex.EncodeToPNG());Object.Destroy(tex);Object.Destroy(rt);}
  static void Tick(){if(!armed||!EditorApplication.isPlaying)return;if(start==0)start=EditorApplication.timeSinceStartup;double t=EditorApplication.timeSinceStartup-start;
   if(step==0&&t>3){savedJson=JsonUtility.ToJson(OjolEgypt.Core.SaveSystem.Data);
    var story=Object.FindFirstObjectByType<OjolEgypt.Systems.StoryDialogue>();
    var profile=Object.FindFirstObjectByType<OjolEgypt.UI.ProfilePanel>();
    var cust=Object.FindFirstObjectByType<OjolEgypt.Systems.Customization>();
    var photo=Object.FindFirstObjectByType<OjolEgypt.Systems.PhotoMode>();
    var extra=Object.FindFirstObjectByType<OjolEgypt.Systems.ExtraInteriors>();
    Check("components",story&&profile&&cust&&photo&&extra,$"{story!=null} {profile!=null} {cust!=null} {photo!=null} {extra!=null}");
    if(story){Check("story_content",story.ChapterCount==10&&story.NpcCount==10);
      int money0=OjolEgypt.Core.SaveSystem.Data.money; bool opened=story.OpenChapter(0);
      Check("dialogue_open_pause",opened&&story.PanelActive&&Time.timeScale==0f);
      for(int i=0;i<10&&story.PanelActive;i++)story.NextLine();
      Check("dialogue_finish_resume",!story.PanelActive&&Time.timeScale==1f,$"money {money0}->{OjolEgypt.Core.SaveSystem.Data.money}");}
    if(profile){profile.Open();Check("profile_open",profile.PanelActive&&profile.LeaderboardRows==8);Shot("phase8-profile.png");profile.Close();Check("profile_close",!profile.PanelActive&&Time.timeScale==1f);}
    if(cust){cust.Open();Check("custom_open",cust.PanelActive&&cust.PaintCount==10);cust.ApplyPaint(3);cust.ApplyOutfit(2);Check("custom_apply",cust.CurrentPaint==3&&cust.CurrentOutfit==2);Shot("phase8-custom.png");cust.Close();}
    if(photo){photo.Open();Check("photo_open",photo.PanelActive);photo.CycleFilter();Check("photo_filter",photo.CurrentFilter==1);Shot("phase8-photo.png");photo.Close();Check("photo_close",!photo.PanelActive);}
    if(extra)Check("extra_interiors",extra.RoomCount==3);
    int renderers=Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length;
    Check("renderer_budget",renderers<9000,$"renderers={renderers}");
    step=1;}
   else if(step==1){fpsSum+=1f/Mathf.Max(Time.unscaledDeltaTime,0.0001f);fpsN++;
    if(t>7){Check("fps_sample",fpsN>30,$"avgFps={(fpsN>0?fpsSum/fpsN:0):F1} frames={fpsN}");
     Shot("phase8-gameplay.png");
     if(savedJson!=null){OjolEgypt.Core.SaveSystem.Data=JsonUtility.FromJson<OjolEgypt.Core.PlayerData>(savedJson);OjolEgypt.Core.SaveSystem.Save();}
     Debug.Log($"P8_RESULT fails={fails}");armed=false;EditorApplication.Exit(fails==0?0:1);}}
  }
 }
}
