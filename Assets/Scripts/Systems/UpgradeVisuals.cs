using System.Collections.Generic; using UnityEngine;
using OjolEgypt.Core;
namespace OjolEgypt.Systems {
 // Phase 9: bike/house upgrades you can SEE. Bike tier parts attach to the
 // bike Visual (rack+mirrors -> windshield -> gold trim+lights -> neon
 // underglow strip, emissive only). House tiers add furniture/paint/AC/TV/
 // plants inside the walk-in home (x=900) and a nicer facade sign outside.
 // Polls tiers 2x/sec so workshop/broker purchases show immediately.
 public class UpgradeVisuals : MonoBehaviour {
  public Transform bikeVisual;
  readonly List<GameObject> bikeParts=new List<GameObject>();
  readonly List<GameObject> houseParts=new List<GameObject>();
  int shownBike=-1, shownHouse=-1; float timer;
  static readonly Dictionary<Color,Material> Mats=new Dictionary<Color,Material>();
  static Material Mat(Color c,bool glow=false){ var key=glow?new Color(c.r,c.g,c.b,.5f):c;
   if(!Mats.TryGetValue(key,out var m)){ m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    m.color=c; if(glow){ m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",c*1.8f); } Mats[key]=m; } return m; }
  void Start(){ Refresh(true); }
  void Update(){ timer-=Time.deltaTime; if(timer>0f) return; timer=0.5f; Refresh(false); }
  public void Refresh(bool force){ SaveSystem.EnsureLoaded(); var d=SaveSystem.Data;
   if(force||d.bikeTier!=shownBike){ shownBike=d.bikeTier; BuildBike(d.bikeTier); }
   if(force||d.houseTier!=shownHouse){ shownHouse=d.houseTier; BuildHouse(d.houseTier); } }
  GameObject Box(Transform parent,Vector3 pos,Vector3 scale,Color c,bool glow=false){
   var g=GameObject.CreatePrimitive(PrimitiveType.Cube); g.transform.SetParent(parent,false);
   g.transform.localPosition=pos; g.transform.localScale=scale; Destroy(g.GetComponent<Collider>());
   g.GetComponent<Renderer>().sharedMaterial=Mat(c,glow); return g; }
  void BuildBike(int tier){ foreach(var g in bikeParts) if(g) Destroy(g); bikeParts.Clear();
   if(!bikeVisual) return; var root=new GameObject("BikeTierParts"); root.transform.SetParent(bikeVisual,false);
   bikeParts.Add(root); var t=root.transform;
   if(tier>=1){ // mirrors + bigger rack
    Box(t,new Vector3(-0.42f,1.25f,0.72f),new Vector3(0.06f,0.3f,0.06f),Color.black);
    Box(t,new Vector3(0.42f,1.25f,0.72f),new Vector3(0.06f,0.3f,0.06f),Color.black);
    Box(t,new Vector3(-0.48f,1.45f,0.72f),new Vector3(0.24f,0.16f,0.05f),new Color(.8f,.9f,1f));
    Box(t,new Vector3(0.48f,1.45f,0.72f),new Vector3(0.24f,0.16f,0.05f),new Color(.8f,.9f,1f));
    Box(t,new Vector3(0,0.62f,-1.15f),new Vector3(0.7f,0.08f,0.5f),new Color(.25f,.25f,.28f)); }
   if(tier>=2){ // windshield + side boxes
    var ws=Box(t,new Vector3(0,1.25f,0.95f),new Vector3(0.62f,0.65f,0.05f),new Color(.75f,.88f,1f));
    ws.transform.localRotation=Quaternion.Euler(-18f,0,0);
    Box(t,new Vector3(-0.45f,0.55f,-0.85f),new Vector3(0.28f,0.45f,0.7f),new Color(.15f,.15f,.18f));
    Box(t,new Vector3(0.45f,0.55f,-0.85f),new Vector3(0.28f,0.45f,0.7f),new Color(.15f,.15f,.18f)); }
   if(tier>=3){ // gold trim + twin headlights
    Box(t,new Vector3(0,0.42f,0.2f),new Vector3(0.46f,0.09f,1.5f),new Color(.95f,.75f,.2f),true);
    Box(t,new Vector3(-0.22f,0.95f,1.02f),new Vector3(0.2f,0.2f,0.1f),new Color(1f,.95f,.7f),true);
    Box(t,new Vector3(0.22f,0.95f,1.02f),new Vector3(0.2f,0.2f,0.1f),new Color(1f,.95f,.7f),true); }
   if(tier>=4){ // neon underglow + spoiler
    Box(t,new Vector3(0,0.08f,0),new Vector3(0.7f,0.06f,1.9f),new Color(.1f,.85f,.95f),true);
    Box(t,new Vector3(0,1.25f,-1.25f),new Vector3(0.85f,0.07f,0.35f),new Color(.12f,.12f,.16f));
    Box(t,new Vector3(-0.3f,1.05f,-1.25f),new Vector3(0.07f,0.35f,0.07f),Color.black);
    Box(t,new Vector3(0.3f,1.05f,-1.25f),new Vector3(0.07f,0.35f,0.07f),Color.black); } }
  void BuildHouse(int tier){ foreach(var g in houseParts) if(g) Destroy(g); houseParts.Clear();
   var root=new GameObject("HouseTierParts"); root.transform.position=new Vector3(900f,0,0);
   houseParts.Add(root); var t=root.transform;
   if(tier>=1){ // rug, plant, wall paint band
    Box(t,new Vector3(0,0.03f,0.5f),new Vector3(4.5f,0.05f,3f),new Color(.65f,.2f,.25f));
    Box(t,new Vector3(-5.2f,0.4f,-3.8f),new Vector3(0.7f,0.8f,0.7f),new Color(.6f,.35f,.2f));
    Box(t,new Vector3(-5.2f,1.25f,-3.8f),new Vector3(0.9f,0.9f,0.9f),new Color(.25f,.6f,.3f));
    Box(t,new Vector3(0,2.5f,4.8f),new Vector3(11.8f,0.5f,0.08f),new Color(.3f,.55f,.7f)); }
   if(tier>=2){ // TV, AC, bookshelf
    Box(t,new Vector3(0,1.7f,4.72f),new Vector3(2.6f,1.5f,0.12f),new Color(.08f,.1f,.16f),true);
    Box(t,new Vector3(4.6f,2.75f,4.7f),new Vector3(1.8f,0.55f,0.35f),new Color(.92f,.92f,.94f));
    Box(t,new Vector3(5.55f,1.2f,-1f),new Vector3(0.5f,2.4f,2.2f),new Color(.45f,.3f,.18f));
    for(int i=0;i<3;i++) Box(t,new Vector3(5.28f,0.65f+i*0.7f,-1f),new Vector3(0.08f,0.45f,1.9f),
      new Color(.3f+i*.2f,.45f,.7f-i*.15f)); }
   if(tier>=3){ // chandelier, gold frame, second plant, balcony flowers outside sign
    Box(t,new Vector3(0,2.95f,0.5f),new Vector3(0.08f,0.5f,0.08f),Color.black);
    Box(t,new Vector3(0,2.65f,0.5f),new Vector3(1.1f,0.3f,1.1f),new Color(1f,.85f,.35f),true);
    Box(t,new Vector3(-5.8f,2f,-1.5f),new Vector3(0.08f,1.7f,1.3f),new Color(.95f,.75f,.2f),true);
    Box(t,new Vector3(5.2f,0.4f,-3.8f),new Vector3(0.7f,0.8f,0.7f),new Color(.6f,.35f,.2f));
    Box(t,new Vector3(5.2f,1.3f,-3.8f),new Vector3(1f,1f,1f),new Color(.2f,.65f,.35f)); } }
 }
}
