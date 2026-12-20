using UnityEngine;
namespace OjolEgypt.Jobs {
 // Glowing beam + floating arrow at current job target; also auto-accepts first offer in test mode.
 public class JobMarker : MonoBehaviour {
  GameObject beam; Transform arrow;
  void Start(){ beam=GameObject.CreatePrimitive(PrimitiveType.Cylinder); beam.name="JobBeam";
   Destroy(beam.GetComponent<Collider>()); beam.transform.localScale=new Vector3(2.2f,25f,2.2f);
   var m=new Material(Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Unlit/Color"));
   m.color=new Color(1f,0.75f,0.1f,0.55f); beam.GetComponent<Renderer>().sharedMaterial=m;
   beam.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   var a=GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(a.GetComponent<Collider>());
   a.transform.SetParent(beam.transform,false); a.transform.localScale=new Vector3(0.5f,0.02f,0.5f);
   a.GetComponent<Renderer>().sharedMaterial=m; arrow=a.transform; beam.SetActive(false); }
  void Update(){ var j=JobSystem.I?.Active; if(j==null){ beam.SetActive(false); return; }
   beam.SetActive(true); Vector3 t=(j.stage==JobStage.ToPickup||j.stage==JobStage.WaitingPickup)?j.pickup:j.dropoff;
   beam.transform.position=new Vector3(t.x,12f,t.z);
   if(arrow) arrow.localPosition=new Vector3(0,0.35f+Mathf.Sin(Time.time*3f)*0.01f,0); }
 }
}
