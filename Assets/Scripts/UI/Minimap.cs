using UnityEngine; using UnityEngine.UI; using OjolEgypt.Jobs;
namespace OjolEgypt.UI {
 // North-up minimap: player arrow centre, job marker, compass. RenderTexture camera optional.
 public class Minimap : MonoBehaviour {
  public Transform player; public RectTransform playerArrow, jobMarker; public float worldRadius=160f, mapPixels=220f;
  void Update(){
    if(!player) return;
    if(playerArrow) playerArrow.localRotation=Quaternion.Euler(0,0,-player.eulerAngles.y);
    var job=JobSystem.I?.Active;
    if(jobMarker){
      jobMarker.gameObject.SetActive(job!=null);
      if(job!=null){ Vector3 t=(job.stage==JobStage.ToPickup||job.stage==JobStage.WaitingPickup)?job.pickup:job.dropoff;
        Vector3 rel=t-player.position; rel.y=0;
        Vector2 p=new Vector2(rel.x,rel.z)/worldRadius*(mapPixels/2f);
        p=Vector2.ClampMagnitude(p,mapPixels/2f-8f); jobMarker.anchoredPosition=p; }
    }
  }
 }
}
