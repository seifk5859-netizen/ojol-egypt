using System.Collections.Generic; using UnityEngine;
namespace OjolEgypt.Core {
 public enum GameState { Boot, Menu, Playing, Paused, JobComplete }
 public class GameManager : MonoBehaviour {
  public static GameManager I { get; private set; }
  public GameState State { get; private set; } = GameState.Boot;
  public event System.Action<GameState> OnStateChanged;
  // p222 pause stack: panels used to SetState(Playing) on close, so
  // closing Settings opened from the main menu started the game, and
  // closing one of two stacked panels unpaused the world under the
  // other. Owners hold the pause; last release restores the state
  // from before the first panel opened.
  readonly HashSet<object> pauseOwners=new HashSet<object>();
  GameState prePause=GameState.Playing;
  public int PauseDepth=>pauseOwners.Count;
  public void PushPause(object owner){
   if(owner==null) owner=this;
   if(pauseOwners.Count==0&&State!=GameState.Paused) prePause=State;
   pauseOwners.Add(owner);
   if(State!=GameState.Paused){ State=GameState.Paused; OnStateChanged?.Invoke(State); }
   Time.timeScale=0f; }
  public void PopPause(object owner){
   if(owner==null) owner=this;
   if(!pauseOwners.Remove(owner)) return; // defensive close: not ours
   if(pauseOwners.Count>0){ Time.timeScale=0f; return; }
   State=prePause==GameState.Paused?GameState.Playing:prePause;
   Time.timeScale=1f; OnStateChanged?.Invoke(State); }
  void Awake(){ if(I!=null){Destroy(gameObject);return;} I=this; DontDestroyOnLoad(gameObject); Application.targetFrameRate=60; }
  void Start(){ SaveSystem.Load(); SetState(GameState.Menu); }
  public void SetState(GameState s){
   if(s!=GameState.Paused) pauseOwners.Clear(); // explicit transition wins
   State=s; Time.timeScale = s==GameState.Paused?0f:1f; OnStateChanged?.Invoke(s); }
  public void StartGame()=>SetState(GameState.Playing);
  public void Pause(){ // only toggles during play, never out of the menu
   if(State==GameState.Playing) PushPause(this);
   else if(State==GameState.Paused) PopPause(this); }
  // Android kills backgrounded apps without OnApplicationQuit: persist on pause/focus loss
  // (dayTime/fuel/stamina/distance otherwise only save on money events or midnight).
  void OnApplicationPause(bool paused){ if(paused) SaveSystem.Save(); }
  void OnApplicationFocus(bool focused){ if(!focused) SaveSystem.Save(); }
  void OnApplicationQuit()=>SaveSystem.Save();
  void OnDestroy(){ if(I==this){ I=null; Time.timeScale=1f; } }
 }
}
