using System.Collections.Generic; using UnityEngine;
using OjolEgypt.Core;
namespace OjolEgypt.Systems {
 // Phase 214 HUGE LEAP 20: tier parts slimmed to real proportions
 // (p213 rear view: spoiler wing + orange pannier slabs + ball mirrors
 // hid the rider). Phase 9 + 205 BIG LEAP 11: bike/house upgrades you can SEE, now with
 // shaped parts (oval mirrors, glass windshield, panniers with lids/straps/
 // reflectors, chrome exhaust, crash bars, gold pinstripe, neon side strips;
 // home rug medallion, leafy plants, TV scene+stand, AC vents, book rows,
 // chandelier arms/bulbs, floor lamp, coffee table, curtains, framed art).
 // Parts merge per root (StaticCombiner vertex-bakes matte colours) so the
 // richer silhouettes cost only a handful of renderers. PreviewBikeTier /
 // PreviewHouseTier build a tier WITHOUT saving (shop preview-before-buy);
 // Refresh(true) restores the owned tier. Polls tiers 2x/sec.
 public class UpgradeVisuals : MonoBehaviour {
  public static UpgradeVisuals I { get; private set; }
  public Transform bikeVisual;
  readonly List<GameObject> bikeParts=new List<GameObject>();
  readonly List<GameObject> houseParts=new List<GameObject>();
  int shownBike=-1, shownHouse=-1; float timer;
  public int ShownBikeTier=>shownBike;
  public static int Phase248Bike; // p248 slimmer/lighter panniers
  public int ShownHouseTier=>shownHouse;
  public int BikePartCount{get{int n=0;foreach(var g in bikeParts)if(g)n+=g.GetComponentsInChildren<Renderer>(true).Length;return n;}}
  public int HousePartCount{get{int n=0;foreach(var g in houseParts)if(g)n+=g.GetComponentsInChildren<Renderer>(true).Length;return n;}}
  static readonly Dictionary<string,Material> Mats=new Dictionary<string,Material>();
  static Material Mat(Color c,bool glow=false,bool chrome=false,bool glass=false){
   string key=c.ToString()+(glow?"g":"")+(chrome?"c":"")+(glass?"t":"");
   if(!Mats.TryGetValue(key,out var m)){
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    m.color=c;
    if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",0.15f);
    if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",0.15f); // matte: vertex-bake eligible, merges to ~1 renderer
    if(glow){ m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",c*1.8f); }
    if(chrome){ if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",0.85f);
      if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",0.9f);
      if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",0.9f); }
    if(glass){ m.SetFloat("_Mode",3f); m.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
      m.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
      m.SetInt("_ZWrite",0); m.DisableKeyword("_ALPHATEST_ON");
      m.EnableKeyword("_ALPHABLEND_ON"); m.renderQueue=3000;
      if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",0.9f);
      if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",0.9f); }
    Mats[key]=m; } return m; }
  void Awake(){ I=this; }
  void OnDestroy(){ if(I==this)I=null; }
  void Start(){ Refresh(true); }
  void Update(){ timer-=Time.deltaTime; if(timer>0f) return; timer=0.5f; Refresh(false); }
  public void Refresh(bool force){ SaveSystem.EnsureLoaded(); var d=SaveSystem.Data;
   if(force||d.bikeTier!=shownBike){ shownBike=d.bikeTier; BuildBike(d.bikeTier); }
   if(force||d.houseTier!=shownHouse){ shownHouse=d.houseTier; BuildHouse(d.houseTier); } }
  // Shop preview: show a tier you do not own yet; nothing is saved/spent.
  public void PreviewBikeTier(int tier){ shownBike=Mathf.Clamp(tier,0,4); BuildBike(shownBike); }
  public void PreviewHouseTier(int tier){ shownHouse=Mathf.Clamp(tier,0,3); BuildHouse(shownHouse); }

  GameObject Part(Transform parent,PrimitiveType type,Vector3 pos,Vector3 scale,Color c,
                  bool glow=false,bool chrome=false,bool glass=false){
   var g=GameObject.CreatePrimitive(type); g.transform.SetParent(parent,false);
   g.transform.localPosition=pos; g.transform.localScale=scale;
   Destroy(g.GetComponent<Collider>());
   g.GetComponent<Renderer>().sharedMaterial=Mat(c,glow,chrome,glass); return g; }
  GameObject Box(Transform p,Vector3 pos,Vector3 s,Color c,bool glow=false)=>
   Part(p,PrimitiveType.Cube,pos,s,c,glow);
  GameObject Sph(Transform p,Vector3 pos,Vector3 s,Color c,bool glow=false)=>
   Part(p,PrimitiveType.Sphere,pos,s,c,glow);
  GameObject Cyl(Transform p,Vector3 pos,float r,float h,Color c,bool chrome=false)=>
   Part(p,PrimitiveType.Cylinder,pos,new Vector3(r*2f,h*0.5f,r*2f),c,false,chrome);

  void BuildBike(int tier){ foreach(var g in bikeParts) if(g) Destroy(g); bikeParts.Clear();
   if(!bikeVisual) return; var root=new GameObject("BikeTierParts"); root.transform.SetParent(bikeVisual,false);
   bikeParts.Add(root); var t=root.transform;
   var black=new Color(.10f,.10f,.13f); var dark=new Color(.16f,.17f,.20f);
   var chromeC=new Color(.85f,.90f,.95f); var orange=new Color(.95f,.48f,.10f);
   if(tier>=1){ // oval mirrors on stems + railed rear rack + crash bars
    foreach(float sd in new[]{-1f,1f}){
     var stem=Cyl(t,new Vector3(sd*0.40f,1.28f,0.70f),0.022f,0.34f,black);
     stem.transform.localRotation=Quaternion.Euler(0,0,sd*-18f);
     Sph(t,new Vector3(sd*0.42f,1.34f,0.70f),new Vector3(0.16f,0.11f,0.04f),black);
     Sph(t,new Vector3(sd*0.42f,1.34f,0.725f),new Vector3(0.13f,0.08f,0.025f),chromeC)
       .GetComponent<Renderer>().sharedMaterial=Mat(chromeC,false,true);
     // crash bar loop each side
     var bar=Cyl(t,new Vector3(sd*0.34f,0.42f,0.28f),0.028f,0.62f,black);
     bar.transform.localRotation=Quaternion.Euler(90f,0,0);
     Cyl(t,new Vector3(sd*0.34f,0.42f,0.58f),0.028f,0.30f,black);
     Cyl(t,new Vector3(sd*0.34f,0.42f,-0.02f),0.028f,0.30f,black);
    }
    Box(t,new Vector3(0,0.62f,-1.12f),new Vector3(0.56f,0.04f,0.42f),dark);
    foreach(float sd in new[]{-1f,1f})
     Box(t,new Vector3(sd*0.27f,0.68f,-1.12f),new Vector3(0.03f,0.09f,0.42f),black);
    Box(t,new Vector3(0,0.68f,-1.32f),new Vector3(0.56f,0.09f,0.035f),black);
    Box(t,new Vector3(0,0.60f,-1.43f),new Vector3(0.30f,0.09f,0.03f),new Color(.85f,.12f,.12f),true);
   }
   if(tier>=2){ // tinted windshield + frame, panniers, chrome exhaust
    var ws=Part(t,PrimitiveType.Cube,new Vector3(0,1.28f,0.94f),
      new Vector3(0.50f,0.46f,0.025f),new Color(.65f,.82f,.95f,.38f),false,false,true);
    ws.transform.localRotation=Quaternion.Euler(-18f,0,0);
    var wf=Box(t,new Vector3(0,0.99f,1.03f),new Vector3(0.64f,0.06f,0.06f),black);
    wf.transform.localRotation=Quaternion.Euler(-18f,0,0);
    foreach(float sd in new[]{-1f,1f}){
     Phase248Bike++; // p248 was twin black slabs hiding rear wheel
     Box(t,new Vector3(sd*0.34f,0.55f,-0.84f),new Vector3(0.16f,0.28f,0.48f),new Color(.20f,.23f,.30f));
     Box(t,new Vector3(sd*0.34f,0.71f,-0.84f),new Vector3(0.18f,0.04f,0.50f),dark);
     Box(t,new Vector3(sd*0.425f,0.66f,-0.84f),new Vector3(0.015f,0.05f,0.42f),orange);
     Box(t,new Vector3(sd*0.43f,0.55f,-0.84f),new Vector3(0.015f,0.20f,0.07f),black);
     Box(t,new Vector3(sd*0.43f,0.46f,-1.04f),new Vector3(0.015f,0.07f,0.11f),
         new Color(.9f,.15f,.12f),true);
    }
    var muff=Cyl(t,new Vector3(0.30f,0.34f,-0.72f),0.085f,0.72f,chromeC,true);
    muff.transform.localRotation=Quaternion.Euler(90f,0,0);
    var tip=Cyl(t,new Vector3(0.30f,0.34f,-1.10f),0.065f,0.06f,black);
    tip.transform.localRotation=Quaternion.Euler(90f,0,0);
   }
   if(tier>=3){ // gold pinstripe + twin headlight housings + seat stitch
    var gold=new Color(.95f,.72f,.18f);
    foreach(float sd in new[]{-1f,1f}){
     Box(t,new Vector3(sd*0.245f,0.52f,0.05f),new Vector3(0.025f,0.07f,1.55f),gold,true);
     Cyl(t,new Vector3(sd*0.19f,0.94f,1.00f),0.085f,0.12f,black)
       .transform.localRotation=Quaternion.Euler(90f,0,0);
     Cyl(t,new Vector3(sd*0.19f,0.94f,1.07f),0.065f,0.04f,new Color(1f,.94f,.68f))
       .transform.localRotation=Quaternion.Euler(90f,0,0);
     var lens=t.GetChild(t.childCount-1).GetComponent<Renderer>();
     lens.sharedMaterial=Mat(new Color(1f,.94f,.68f),true);
    }
    Box(t,new Vector3(0,0.86f,-0.42f),new Vector3(0.34f,0.025f,0.05f),gold);
    Box(t,new Vector3(0,0.86f,-0.72f),new Vector3(0.34f,0.025f,0.05f),gold);
   }
   if(tier>=4){ // p214: NO spoiler wing (read as a table over the box);
    // slim teal pinstripes + low grab rail + tail cowl instead
    var neon=new Color(.08f,.42f,.50f);
    foreach(float sd in new[]{-1f,1f}){
     Box(t,new Vector3(sd*0.26f,0.22f,-0.05f),new Vector3(0.018f,0.025f,1.30f),neon,true);
     var rail=Cyl(t,new Vector3(sd*0.20f,0.78f,-1.22f),0.022f,0.30f,black);
     rail.transform.localRotation=Quaternion.Euler(90f,0,0);
    }
    Box(t,new Vector3(0,0.80f,-1.34f),new Vector3(0.42f,0.045f,0.05f),black);
    Box(t,new Vector3(0,0.74f,-1.30f),new Vector3(0.40f,0.10f,0.22f),dark);
    Box(t,new Vector3(0,0.80f,-1.40f),new Vector3(0.30f,0.035f,0.03f),orange,true);
   }
   StaticCombiner.Combine(t,"P205BikeMerged");
  }

  void Plant(Transform t,Vector3 at,float s){
   Cyl(t,at+new Vector3(0,0.28f*s,0),0.30f*s,0.56f*s,new Color(.62f,.34f,.20f));
   Cyl(t,at+new Vector3(0,0.58f*s,0),0.34f*s,0.10f*s,new Color(.72f,.42f,.26f));
   Cyl(t,at+new Vector3(0,0.85f*s,0),0.035f*s,0.55f*s,new Color(.35f,.25f,.16f));
   Sph(t,at+new Vector3(0,1.30f*s,0),Vector3.one*0.95f*s,new Color(.22f,.55f,.28f));
   Sph(t,at+new Vector3(-0.32f*s,1.08f*s,0.10f*s),Vector3.one*0.62f*s,new Color(.28f,.62f,.32f));
   Sph(t,at+new Vector3(0.32f*s,1.12f*s,-0.08f*s),Vector3.one*0.66f*s,new Color(.18f,.48f,.26f));
  }
  void BuildHouse(int tier){ foreach(var g in houseParts) if(g) Destroy(g); houseParts.Clear();
   var root=new GameObject("HouseTierParts"); root.transform.position=new Vector3(900f,0,0);
   houseParts.Add(root); var t=root.transform;
   if(tier>=1){ // patterned rug, leafy plant, painted band + framed art
    Box(t,new Vector3(0,0.03f,0.5f),new Vector3(4.6f,0.05f,3.1f),new Color(.62f,.18f,.24f));
    Box(t,new Vector3(0,0.045f,0.5f),new Vector3(4.15f,0.03f,2.65f),new Color(.78f,.42f,.28f));
    var med=Box(t,new Vector3(0,0.06f,0.5f),new Vector3(1.25f,0.03f,1.25f),new Color(.92f,.78f,.52f));
    med.transform.localRotation=Quaternion.Euler(0,45f,0);
    Plant(t,new Vector3(-5.1f,0,-3.7f),1f);
    Box(t,new Vector3(0,2.52f,4.8f),new Vector3(11.8f,0.46f,0.08f),new Color(.28f,.52f,.68f));
    Box(t,new Vector3(-3.2f,2.05f,4.78f),new Vector3(1.5f,1.05f,0.07f),new Color(.45f,.30f,.18f));
    Box(t,new Vector3(-3.2f,2.05f,4.73f),new Vector3(1.28f,0.84f,0.05f),new Color(.95f,.62f,.20f));
    Sph(t,new Vector3(-3.2f,2.18f,4.68f),new Vector3(0.42f,0.42f,0.06f),new Color(.98f,.85f,.35f),true);
   }
   if(tier>=2){ // TV with scene + stand, vented AC, bookshelf with books
    Box(t,new Vector3(0,0.42f,4.45f),new Vector3(3.0f,0.55f,0.55f),new Color(.40f,.27f,.17f));
    Box(t,new Vector3(0,0.72f,4.45f),new Vector3(3.15f,0.07f,0.62f),new Color(.55f,.38f,.24f));
    Box(t,new Vector3(0,1.72f,4.66f),new Vector3(2.7f,1.55f,0.10f),new Color(.06f,.07f,.10f));
    Box(t,new Vector3(0,1.72f,4.59f),new Vector3(2.48f,1.34f,0.04f),new Color(.20f,.48f,.72f));
    Sph(t,new Vector3(-0.75f,2.02f,4.55f),new Vector3(0.38f,0.38f,0.05f),new Color(.98f,.78f,.30f));
    Box(t,new Vector3(0.25f,1.32f,4.55f),new Vector3(1.85f,0.42f,0.04f),new Color(.26f,.56f,.34f));
    Box(t,new Vector3(4.6f,2.78f,4.68f),new Vector3(1.85f,0.58f,0.34f),new Color(.93f,.93f,.95f));
    for(int i=0;i<4;i++)
     Box(t,new Vector3(4.6f,2.62f+i*0.11f,4.49f),new Vector3(1.55f,0.045f,0.04f),
         new Color(.55f,.60f,.66f));
    Box(t,new Vector3(5.55f,1.25f,-1f),new Vector3(0.48f,2.5f,2.25f),new Color(.42f,.28f,.17f));
    var bookCols=new[]{new Color(.75f,.25f,.22f),new Color(.22f,.45f,.75f),
      new Color(.30f,.62f,.35f),new Color(.92f,.68f,.22f),new Color(.55f,.32f,.68f)};
    for(int shelf=0;shelf<3;shelf++){
     Box(t,new Vector3(5.28f,0.55f+shelf*0.72f,-1f),new Vector3(0.07f,0.06f,2.0f),
         new Color(.58f,.40f,.25f));
     for(int b=0;b<7;b++)
      Box(t,new Vector3(5.27f,0.82f+shelf*0.72f,-1.82f+b*0.27f),
          new Vector3(0.09f,0.46f,0.20f),bookCols[(b+shelf)%bookCols.Length]);
    }
   }
   if(tier>=3){ // chandelier, gold art, floor lamp, coffee table, curtains
    Cyl(t,new Vector3(0,3.02f,0.5f),0.035f,0.42f,new Color(.15f,.15f,.17f));
    Sph(t,new Vector3(0,2.78f,0.5f),Vector3.one*0.30f,new Color(.95f,.72f,.20f),true);
    for(int i=0;i<6;i++){ float a=i*Mathf.PI/3f;
     Vector3 dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
     var arm=Cyl(t,new Vector3(dir.x*0.34f,2.82f,0.5f+dir.z*0.34f),0.028f,0.68f,
                 new Color(.85f,.62f,.18f));
     arm.transform.localRotation=Quaternion.Euler(dir.z*90f,0,-dir.x*90f);
     Sph(t,new Vector3(dir.x*0.68f,2.92f,0.5f+dir.z*0.68f),Vector3.one*0.17f,
         new Color(1f,.88f,.55f),true);
    }
    Box(t,new Vector3(-5.8f,2.0f,-1.5f),new Vector3(0.08f,1.75f,1.35f),new Color(.95f,.72f,.20f),true);
    Box(t,new Vector3(-5.74f,2.0f,-1.5f),new Vector3(0.05f,1.50f,1.12f),new Color(.22f,.48f,.66f));
    Plant(t,new Vector3(5.1f,0,-3.7f),1.15f);
    Cyl(t,new Vector3(-4.7f,0.75f,3.9f),0.035f,1.5f,new Color(.25f,.25f,.28f));
    Cyl(t,new Vector3(-4.7f,0.04f,3.9f),0.30f,0.08f,new Color(.25f,.25f,.28f));
    Part(t,PrimitiveType.Cylinder,new Vector3(-4.7f,1.68f,3.9f),
         new Vector3(0.72f,0.28f,0.72f),new Color(1f,.82f,.50f),true);
    Box(t,new Vector3(0,0.46f,1.15f),new Vector3(1.9f,0.09f,0.95f),new Color(.48f,.32f,.20f));
    foreach(float sx in new[]{-0.82f,0.82f})foreach(float sz in new[]{0.78f,1.52f})
     Cyl(t,new Vector3(sx,0.22f,sz),0.045f,0.44f,new Color(.32f,.21f,.13f));
    Cyl(t,new Vector3(-0.35f,0.58f,1.15f),0.16f,0.16f,new Color(.85f,.85f,.88f));
    Cyl(t,new Vector3(0.38f,0.56f,1.05f),0.11f,0.12f,new Color(.75f,.25f,.22f));
    foreach(float sd in new[]{-1f,1f}){
     Box(t,new Vector3(sd*2.05f,1.95f,4.78f),new Vector3(0.55f,2.15f,0.09f),
         new Color(.58f,.20f,.28f));
     Box(t,new Vector3(sd*1.78f,1.95f,4.76f),new Vector3(0.16f,2.15f,0.10f),
         new Color(.72f,.30f,.36f));
    }
   }
   StaticCombiner.Combine(t,"P205HouseMerged");
  }
 }
}
