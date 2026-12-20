using UnityEngine; using UnityEngine.UI;
namespace OjolEgypt.Systems {
 public class QuestTextRefresher : MonoBehaviour { public Text label;
  void Update(){ if(label&&QuestSystem.I) label.text=QuestSystem.I.CurrentText; } }
}
