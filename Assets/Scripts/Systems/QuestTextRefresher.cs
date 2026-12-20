using UnityEngine; using UnityEngine.UI; using OjolEgypt.UI;
namespace OjolEgypt.Systems {
 public class QuestTextRefresher : MonoBehaviour { public Text label;
  void Update(){ if(label&&QuestSystem.I) label.text=ArabicShaper.Shape(QuestSystem.I.CurrentText); } }
}
