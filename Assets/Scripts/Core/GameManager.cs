using UnityEngine;
namespace OjolEgypt.Core {
 public enum GameState { Boot, Menu, Playing, Paused, JobComplete }
 public class GameManager : MonoBehaviour {
  public static GameManager I { get; private set; }
  public GameState State { get; private set; } = GameState.Boot;
  public event System.Action<GameState> OnStateChanged;
  void Awake(){ if(I!=null){Destroy(gameObject);return;} I=this; DontDestroyOnLoad(gameObject); Application.targetFrameRate=60; }
  void Start(){ SaveSystem.Load(); SetState(GameState.Menu); }
  public void SetState(GameState s){ State=s; Time.timeScale = s==GameState.Paused?0f:1f; OnStateChanged?.Invoke(s); }
  public void StartGame()=>SetState(GameState.Playing);
  public void Pause()=>SetState(State==GameState.Paused?GameState.Playing:GameState.Paused);
  // Android kills backgrounded apps without OnApplicationQuit: persist on pause/focus loss
  // (dayTime/fuel/stamina/distance otherwise only save on money events or midnight).
  void OnApplicationPause(bool paused){ if(paused) SaveSystem.Save(); }
  void OnApplicationFocus(bool focused){ if(!focused) SaveSystem.Save(); }
  void OnApplicationQuit()=>SaveSystem.Save();
  void OnDestroy(){ if(I==this){ I=null; Time.timeScale=1f; } }
 }
}
