using UnityEditor; using UnityEngine; using UnityEngine.UI;
namespace OjolEgypt.EditorTools {
 // Phase 7B: tutorial + pause/settings + graphics quality play test. Run headless:
 // Unity -batchmode -projectPath . -executeMethod OjolEgypt.EditorTools.Phase7BTest.Run -logFile -
 // Asserts first-run tutorial flow + saved flag, settings sliders/pause, quality
 // presets via PerformanceManager, persistence roundtrip; restores prior save.
 [InitializeOnLoad]
 public static class Phase7BTest {
  static double start; static int step; static string savedJson; static int fails;
  public static bool armed { get=>EditorPrefs.GetBool("ojol_p7b",false); set=>EditorPrefs.SetBool("ojol_p7b",value); }
  static Phase7BTest(){ EditorApplication.update+=Tick; }
  public static void Run(){ armed=true; BuildScene.Build(); EditorApplication.EnterPlaymode(); }
  static void Check(string name,bool ok,string detail=""){ if(!ok) fails++;
   Debug.Log($"P7B_CHECK {name} ok={ok} {detail}"); }
  static void Tick(){
   if(!armed||!EditorApplication.isPlaying) return;
   if(start==0) start=EditorApplication.timeSinceStartup;
   double t=EditorApplication.timeSinceStartup-start;
   var d=OjolEgypt.Core.SaveSystem.Data;
   if(step==0&&t>2.5){
    savedJson=JsonUtility.ToJson(d);
    var tut=Object.FindFirstObjectByType<OjolEgypt.UI.Tutorial>();
    var set=Object.FindFirstObjectByType<OjolEgypt.UI.SettingsMenu>();
    var pm=OjolEgypt.Core.PerformanceManager.I;
    Check("components_present",tut!=null&&set!=null&&pm!=null,$"tut={tut!=null} set={set!=null} pm={pm!=null}");
    if(tut==null||set==null||pm==null){ step=1; return; }
    // tutorial: first run shows, steps advance, finish sets+persists flag, no re-show
    d.tutorialDone=false; tut.BeginIfFirstRun();
    Check("tutorial_first_run_shows",tut.PanelActive&&tut.StepIndex==0,$"active={tut.PanelActive} step={tut.StepIndex}/{tut.StepCount}");
    bool shaped=false;
    foreach(var tx in GameObject.Find("TutorialPanel").GetComponentsInChildren<Text>(true))
     foreach(char c in tx.text) if(c>='\uFE80'&&c<='\uFEFF') shaped=true;
    Check("tutorial_arabic_shaped",shaped);
    tut.Next(); Check("tutorial_next_advances",tut.PanelActive&&tut.StepIndex==1);
    for(int i=0;i<12&&tut.PanelActive;i++) tut.Next();
    Check("tutorial_finish_sets_flag",!tut.PanelActive&&d.tutorialDone);
    tut.BeginIfFirstRun(); Check("tutorial_not_reshown",!tut.PanelActive);
    tut.ShowAgain(); bool replay=tut.PanelActive; tut.Skip();
    Check("tutorial_replay_and_skip",replay&&!tut.PanelActive&&d.tutorialDone);
    // settings: open pauses, sliders write through to save data live
    set.Open();
    Check("settings_open_pauses",set.PanelActive&&Time.timeScale==0f,$"active={set.PanelActive} ts={Time.timeScale}");
    var sliders=GameObject.Find("SettingsPanel").GetComponentsInChildren<Slider>(true);
    Check("settings_three_sliders",sliders.Length==3,$"count={sliders.Length}");
    if(sliders.Length==3){
     sliders[0].value=0.3f; sliders[1].value=0.4f; sliders[2].value=1.8f;
     Check("settings_sliders_apply",Mathf.Abs(d.musicVolume-0.3f)<0.01f&&Mathf.Abs(d.sfxVolume-0.4f)<0.01f
       &&Mathf.Abs(d.sensitivity-1.8f)<0.01f,
       $"music={d.musicVolume} sfx={d.sfxVolume} sens={d.sensitivity}");
    }
    // graphics presets via PerformanceManager (shadows off in batchmode by design)
    set.SetQuality(0);
    Check("quality_low",pm.Current==OjolEgypt.Core.GraphicsQuality.Low&&Mathf.Abs(QualitySettings.lodBias-0.6f)<0.01f
      &&pm.cullDistance==150f&&Mathf.Abs(pm.ResScale-0.65f)<0.01f,
      $"cur={pm.Current} lod={QualitySettings.lodBias} cull={pm.cullDistance} res={pm.ResScale}");
    set.SetQuality(2);
    Check("quality_high",pm.Current==OjolEgypt.Core.GraphicsQuality.High&&Mathf.Abs(QualitySettings.lodBias-1.2f)<0.01f
      &&pm.cullDistance==240f&&pm.shadowDistance==85f&&QualitySettings.antiAliasing==4,
      $"cur={pm.Current} lod={QualitySettings.lodBias} cull={pm.cullDistance} shadow={pm.shadowDistance} aa={QualitySettings.antiAliasing}");
    set.SetQuality(1);
    Check("quality_medium",pm.Current==OjolEgypt.Core.GraphicsQuality.Medium&&d.graphicsQuality==1);
    set.Close();
    Check("settings_close_resumes",!set.PanelActive&&Time.timeScale==1f,$"active={set.PanelActive} ts={Time.timeScale}");
    // persistence roundtrip
    OjolEgypt.Core.SaveSystem.Load(); d=OjolEgypt.Core.SaveSystem.Data;
    Check("settings_persisted",Mathf.Abs(d.musicVolume-0.3f)<0.01f&&Mathf.Abs(d.sfxVolume-0.4f)<0.01f
      &&Mathf.Abs(d.sensitivity-1.8f)<0.01f&&d.graphicsQuality==1&&d.tutorialDone,
      $"music={d.musicVolume} sfx={d.sfxVolume} sens={d.sensitivity} q={d.graphicsQuality} tut={d.tutorialDone}");
    step=1;
   }
   else if(step==1){
    if(savedJson!=null){ OjolEgypt.Core.SaveSystem.Data=JsonUtility.FromJson<OjolEgypt.Core.PlayerData>(savedJson);
     OjolEgypt.Core.SaveSystem.Save(); }
    Debug.Log($"P7B_RESULT fails={fails}");
    armed=false; EditorApplication.Exit(fails==0?0:1);
   }
  }
 }
}
