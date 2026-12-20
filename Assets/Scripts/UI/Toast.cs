using UnityEngine; using UnityEngine.UI;
namespace OjolEgypt.UI {
 public class Toast : MonoBehaviour {
  public static Toast I; public Text label; float hideAt;
  void Awake(){ I=this; }
  public void Show(string msg){ if(label){ label.text=ArabicShaper.Shape(msg); label.gameObject.SetActive(true); hideAt=Time.time+3.5f; } }
  void Update(){ if(label&&label.gameObject.activeSelf&&Time.time>hideAt) label.gameObject.SetActive(false); }
 }
}
