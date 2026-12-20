using UnityEngine; using UnityEngine.UI;
namespace OjolEgypt.UI {
 // Phase 15C: panel/label are relaid out by HUD (bottom-centre, clear of
 // the surge/guidance pills). Here: reading time scales with message
 // length and long messages shrink instead of overflowing the panel.
 public class Toast : MonoBehaviour {
  public static Toast I; public Text label; float hideAt;
  void Awake(){ I=this; }
  public void Show(string msg){
    if(!label) return;
    label.text=ArabicShaper.Shape(msg);
    label.fontSize=msg.Length<=34?22:msg.Length<=55?19:16;
    label.resizeTextForBestFit=true;
    label.resizeTextMinSize=12; label.resizeTextMaxSize=label.fontSize;
    label.gameObject.SetActive(true);
    hideAt=Time.time+Mathf.Clamp(2.2f+msg.Length*0.045f,2.5f,5f); }
  void Update(){ if(label&&label.gameObject.activeSelf&&Time.time>hideAt)
    label.gameObject.SetActive(false); }
 }
}
