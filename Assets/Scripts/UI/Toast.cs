using System.Collections.Generic;
using UnityEngine; using UnityEngine.UI;
namespace OjolEgypt.UI {
 // Phase 15C: panel/label are relaid out by HUD (bottom-centre, clear of
 // the surge/guidance pills). Reading time scales with message length and
 // long messages shrink instead of overflowing the panel.
 // Phase 19C: messages QUEUE instead of overwriting each other -- job
 // accept fired "accepted" + the customer's line in the same frame and
 // the first was never seen. Queue is capped; a queued message gets a
 // shorter slot so a burst cannot backlog for half a minute.
 public class Toast : MonoBehaviour {
  public static Toast I; public Text label; float hideAt, punch; public float Punch=>punch;
  readonly Queue<string> pending=new Queue<string>();
  void Awake(){ I=this; }
  public void Show(string msg){
    if(!label||string.IsNullOrEmpty(msg)) return;
    if(label.gameObject.activeSelf){
      if(pending.Count>=3) pending.Dequeue(); // drop oldest, keep newest
      pending.Enqueue(msg); return; }
    Display(msg); }
  public void ShowCash(string msg){ Show(msg); punch=1f; } // p202 cash popup
  void Display(string msg){
    label.text=ArabicShaper.Shape(msg);
    label.fontSize=Mathf.RoundToInt((msg.Length<=34?22:msg.Length<=55?19:16)*OjolEgypt.Core.Accessibility.TextScale); // p232 honour 140%
    label.resizeTextForBestFit=true;
    label.resizeTextMinSize=12; label.resizeTextMaxSize=label.fontSize;
    label.gameObject.SetActive(true);
    float slot=Mathf.Clamp(2.2f+msg.Length*0.045f,2.5f,5f);
    if(pending.Count>0) slot=Mathf.Min(slot,2.8f); // keep the queue moving
    hideAt=Time.time+slot; }
  void Update(){
    if(punch>0.001f){ punch=Mathf.Max(0f,punch-Time.deltaTime*2.2f);
      if(label) label.transform.localScale=Vector3.one*(1f+Mathf.Sin(punch*Mathf.PI)*0.22f); }
    else if(label&&label.transform.localScale!=Vector3.one) label.transform.localScale=Vector3.one;
    if(!label||!label.gameObject.activeSelf||Time.time<=hideAt) return;
    if(pending.Count>0) Display(pending.Dequeue());
    else label.gameObject.SetActive(false); }
 }
}
