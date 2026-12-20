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
 }
}
