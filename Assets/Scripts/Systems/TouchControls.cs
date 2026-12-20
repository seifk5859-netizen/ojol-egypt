using UnityEngine; using UnityEngine.UI; using UnityEngine.EventSystems;
namespace OjolEgypt.Systems {
 // On-screen buttons feeding PlayerController touch axes; works mouse+touch.
 public class TouchControls : MonoBehaviour {
  public static float Throttle, Steer; public static bool Brake;
  public static void Bind(Button b,System.Action down,System.Action up){
   var t=b.gameObject.AddComponent<EventTrigger>();
   var e1=new EventTrigger.Entry{eventID=EventTriggerType.PointerDown}; e1.callback.AddListener(_=>down());
   var e2=new EventTrigger.Entry{eventID=EventTriggerType.PointerUp}; e2.callback.AddListener(_=>up());
   var e3=new EventTrigger.Entry{eventID=EventTriggerType.PointerExit}; e3.callback.AddListener(_=>up());
   t.triggers.Add(e1); t.triggers.Add(e2); t.triggers.Add(e3); }
 }
}
