using UnityEngine; using UnityEngine.UI; using OjolEgypt.Core; using OjolEgypt.Jobs;
namespace OjolEgypt.UI {
 // Phase 16C minimap: 96px translucent square tucked under the status
 // card (landscape, menu pill beside it) or under the objective card
 // on the left (portrait, menu pill below it) — positions match the
 // HUD stacks in both orientations and follow rotation. North tick,
 // pulsing stage-coloured job marker (amber = pickup, green =
 // dropoff, matching the HUD guidance arrow and the 3D beam).
 // Bootstrap still creates it at the old size/place; Start() relayouts.
 public class Minimap : MonoBehaviour {
  public Transform player; public RectTransform playerArrow, jobMarker;
  public float worldRadius=190f, mapPixels=84f;
  Text markerText;
  RectTransform frame;
  Vector2 lastCanvas=Vector2.zero;
  void Start(){
   if(!playerArrow) return;
   frame=playerArrow.parent as RectTransform;
   if(frame){
     var img=frame.GetComponent<Image>();
     if(img) img.color=new Color(.05f,.09f,.08f,.38f); // translucent
     if(!frame.GetComponent<Outline>()){
       var ol=frame.gameObject.AddComponent<Outline>();
       ol.effectColor=new Color(1f,1f,1f,.16f);
       ol.effectDistance=new Vector2(1f,-1f); }
     var north=Bootstrap.Txt(frame,"ش",13,new Vector2(.5f,1f),
                             new Vector2(0f,-10f),new Color(1f,1f,1f,.65f));
     north.rectTransform.sizeDelta=new Vector2(20f,20f);
     north.raycastTarget=false; }
   var arrowText=playerArrow.GetComponent<Text>();
   if(arrowText){ arrowText.fontSize=20;
     arrowText.color=new Color(1f,1f,1f,.92f); }
   playerArrow.sizeDelta=new Vector2(30f,30f);
   if(jobMarker){ jobMarker.sizeDelta=new Vector2(26f,26f);
     markerText=jobMarker.GetComponent<Text>();
     if(markerText) markerText.fontSize=18; }
   ApplyLayout(true);
  }
  void ApplyLayout(bool force=false){
   if(!frame) return;
   Vector2 s=HUD.CanvasSize(frame);
   if(!force&&(s-lastCanvas).sqrMagnitude<4f) return;
   lastCanvas=s;
   bool port=s.x<920f;
   mapPixels=84f; // phase19C: smaller, matches the shrunk status card
   Vector4 safe=HUD.SafeInsets();
   frame.anchorMin=frame.anchorMax=new Vector2(0f,1f);
   frame.pivot=new Vector2(.5f,.5f);
   // landscape: x10..94, top118..202 (8px under status, menu beside it)
   // portrait:  x8..92,  top210..294 (under objective, beside guide)
   frame.anchoredPosition=port
     ?new Vector2(50f+safe.x,-252f-safe.w)
     :new Vector2(52f+safe.x,-160f-safe.w);
   frame.sizeDelta=new Vector2(mapPixels,mapPixels);
  }
  void Update(){
    ApplyLayout(); // rotation / resize
    if(!player) return;
    if(playerArrow) playerArrow.localRotation=Quaternion.Euler(0,0,-player.eulerAngles.y);
    var job=JobSystem.I?.Active;
    if(jobMarker){
      jobMarker.gameObject.SetActive(job!=null);
      if(job!=null){
        Vector3 rel=JobSystem.TargetOf(job)-player.position; rel.y=0;
        Vector2 p=new Vector2(rel.x,rel.z)/worldRadius*(mapPixels/2f);
        p=Vector2.ClampMagnitude(p,mapPixels/2f-8f); // edge = "that way"
        jobMarker.anchoredPosition=p;
        float pulse=1f+0.28f*Mathf.Sin(Time.time*5f);
        jobMarker.localScale=new Vector3(pulse,pulse,1f);
        if(markerText){ // stage icon matches the guidance banner
          string icon=JobSystem.StageIcon(job);
          if(markerText.text!=icon) markerText.text=icon;
          markerText.color=JobSystem.IsPickupStage(job)
            ?new Color(1f,.75f,.15f):new Color(.45f,1f,.55f); } }
    }
  }
 }
}
