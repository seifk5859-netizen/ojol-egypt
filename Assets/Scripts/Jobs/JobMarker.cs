using UnityEngine; using OjolEgypt.Core;
namespace OjolEgypt.Jobs {
 // Guidance at the current job target (phase 15C): a THIN translucent
 // beam (was a 2.2m-wide opaque-looking cylinder — the material never
 // enabled blending, so alpha was ignored), a pulsing ground ring at
 // the arrive radius, and a bobbing/spinning chevron above the spot.
 // Colour matches the HUD arrow + minimap marker: amber = go pick up,
 // green = go deliver. Works with the HUD guidance pill for bearing.
 public class JobMarker : MonoBehaviour {
  GameObject root; Transform chevron, ring, beam; GameObject dropBall; // p225 shape cue
  Material beamMat, solidMat;
  static readonly Color PickupCol=new Color(1f,0.72f,0.12f);
  static readonly Color DropCol=new Color(0.35f,1f,0.45f);
  static Material MakeMat(float alpha){
   var m=new Material(Shader.Find("Universal Render Pipeline/Unlit")
                      ??Shader.Find("Unlit/Color"));
   // actually blend: URP Unlit surface-type + Standard fallback knobs
   if(m.HasProperty("_Surface")) m.SetFloat("_Surface",1f);
   if(m.HasProperty("_Mode")) m.SetFloat("_Mode",3f);
   m.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
   m.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
   m.SetInt("_ZWrite",0);
   m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
   m.EnableKeyword("_ALPHABLEND_ON");
   m.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent;
   m.color=new Color(1f,0.72f,0.12f,alpha);
   return m; }
  static GameObject Part(Transform parent,string name,PrimitiveType type,
                         Vector3 pos,Vector3 scale,Material mat){
   var go=GameObject.CreatePrimitive(type); go.name=name;
   Destroy(go.GetComponent<Collider>());
   go.transform.SetParent(parent,false);
   go.transform.localPosition=pos; go.transform.localScale=scale;
   var r=go.GetComponent<Renderer>(); r.sharedMaterial=mat;
   r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   r.receiveShadows=false;
   return go; }
  void Start(){
   root=new GameObject("JobMarker");
   beamMat=MakeMat(0.30f); solidMat=MakeMat(0.85f);
   beam=Part(root.transform,"JobBeam",PrimitiveType.Cylinder,
        new Vector3(0f,9f,0f),new Vector3(0.9f,9f,0.9f),beamMat).transform;
   ring=Part(root.transform,"JobRing",PrimitiveType.Cylinder,
             new Vector3(0f,0.06f,0f),new Vector3(8f,0.06f,8f),beamMat).transform;
   // chevron: flattened cube on its corner reads as a floating diamond
   var ch=Part(root.transform,"JobChevron",PrimitiveType.Cube,
               new Vector3(0f,3.4f,0f),new Vector3(0.85f,0.85f,0.85f),solidMat);
   ch.transform.localRotation=Quaternion.Euler(45f,45f,0f);
   chevron=ch.transform;
   dropBall=Part(root.transform,"JobDropBall",PrimitiveType.Sphere,
             new Vector3(0f,3.4f,0f),new Vector3(0.95f,0.95f,0.95f),solidMat);
   dropBall.SetActive(false);
   root.SetActive(false); }
  void Update(){
   var j=JobSystem.I?.Active;
   if(j==null||!root){ if(root) root.SetActive(false); return; }
   root.SetActive(true);
   Vector3 t=JobSystem.TargetOf(j);
   root.transform.position=new Vector3(t.x,0f,t.z);
   bool pickup=JobSystem.IsPickupStage(j);
   // p225 colourblind palette + steady urgent colour under reduce-flash
   Color c=Accessibility.MarkerColor(pickup,j.late||j.timeLeft<25f,Time.time);
   if(dropBall){ dropBall.SetActive(!pickup);
     dropBall.transform.localPosition=new Vector3(0f,3.4f+Mathf.Sin(Time.time*3f)*0.35f,0f); }
   if(chevron) chevron.gameObject.SetActive(pickup);
   // phase19C: beam fades/shortens as you arrive (it filled the view at
   // the door) and stays tall+visible from across the district; the
   // ring now matches the 4m arrive radius exactly (8m across)
   var pl=JobSystem.I.player;
   float dist=pl?Vector3.Distance(
     new Vector3(pl.position.x,0f,pl.position.z),t):120f;
   float near=Mathf.Clamp01(dist/90f); // 0 at the marker, 1 far away
   beamMat.color=new Color(c.r,c.g,c.b,Mathf.Lerp(0.10f,0.32f,near));
   solidMat.color=new Color(c.r,c.g,c.b,0.85f);
   if(beam){ float h=Mathf.Lerp(3.5f,9f,near);
     beam.localScale=new Vector3(0.9f,h,0.9f);
     beam.localPosition=new Vector3(0f,h,0f); }
   if(chevron){
     chevron.localPosition=new Vector3(0f,3.4f+Mathf.Sin(Time.time*3f)*0.35f,0f);
     chevron.localRotation=Quaternion.Euler(45f,45f+Time.time*90f,0f); }
   if(ring){ float s=8f+Mathf.Sin(Time.time*4f)*0.5f; // breathe at arrive radius
     ring.localScale=new Vector3(s,0.06f,s); }
  }
 }
}
