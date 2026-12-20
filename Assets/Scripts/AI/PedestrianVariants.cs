using System.Collections.Generic; using UnityEngine;
namespace OjolEgypt.AI {
 // Phase 7C pedestrian variety: curated Egyptian street archetypes instead of
 // full-random RGB shirts. Six kinds (shirt man, galabeya man, hijab woman,
 // kid, elderly with cane, worker in hi-vis), 6 skin tones, hair/beard/taqiya/
 // cap/hijab, backpacks and shopping bags, per-kind height + walk speed.
 // Materials are cached by colour (quantized palettes) so 80 peds share a
 // handful of materials instead of creating one per body part.
 public static class PedestrianVariants {
  static readonly Dictionary<Color,Material> Mats=new Dictionary<Color,Material>();
  internal static Material Mat(Color c){ if(!Mats.TryGetValue(c,out var m)){
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    m.color=c; Mats[c]=m; } return m; }
  static readonly Color[] Skin={ new Color(.92f,.74f,.58f),new Color(.85f,.65f,.48f),
    new Color(.76f,.55f,.40f),new Color(.66f,.45f,.32f),new Color(.55f,.37f,.26f),new Color(.45f,.30f,.21f) };
  static readonly Color[] Shirt={ new Color(.75f,.25f,.22f),new Color(.20f,.40f,.70f),
    new Color(.25f,.55f,.35f),new Color(.92f,.88f,.80f),new Color(.85f,.60f,.20f),
    new Color(.45f,.30f,.60f),new Color(.20f,.55f,.60f),new Color(.65f,.35f,.20f),
    new Color(.30f,.30f,.35f),new Color(.80f,.45f,.55f) };
  static readonly Color[] Pants={ new Color(.18f,.22f,.38f),new Color(.25f,.25f,.28f),
    new Color(.45f,.38f,.28f),new Color(.35f,.30f,.22f),new Color(.15f,.15f,.18f) };
  static readonly Color[] Galabeya={ Color.white,new Color(.88f,.84f,.74f),
    new Color(.55f,.58f,.62f),new Color(.40f,.45f,.50f),new Color(.70f,.62f,.48f) };
  static readonly Color[] Hijab={ new Color(.85f,.45f,.55f),new Color(.35f,.50f,.75f),
    new Color(.55f,.35f,.65f),new Color(.30f,.60f,.50f),new Color(.90f,.75f,.45f),
    new Color(.25f,.25f,.30f),new Color(.75f,.30f,.30f) };
  static readonly Color[] Hair={ new Color(.08f,.06f,.05f),new Color(.15f,.10f,.07f),
    new Color(.30f,.20f,.12f),new Color(.55f,.52f,.50f) }; // last = grey (elderly)
  static Color Pick(Color[] a)=>a[Random.Range(0,a.Length)];

  // Builds the "Visual" child parts under root, sets root scale (height/build),
  // returns the walk speed for this archetype.
  public static float Build(GameObject root){
   var pv=new GameObject("Visual"); pv.transform.SetParent(root.transform,false);
   Color skin=Pick(Skin), shirt=Pick(Shirt), pants=Pick(Pants);
   float roll=Random.value;
   bool kid=roll<0.08f, elderly=!kid&&roll<0.16f, worker=!kid&&!elderly&&roll<0.24f;
   bool galabeya=!kid&&!worker&&Random.value<(elderly?0.55f:0.28f);
   bool hijab=!kid&&!galabeya&&!worker&&Random.value<0.42f;
   float hgt=kid?Random.Range(0.62f,0.76f):elderly?Random.Range(0.88f,0.97f):Random.Range(0.92f,1.10f);
   root.transform.localScale=new Vector3(Random.Range(0.88f,1.12f),hgt,1f);
   if(elderly) pv.transform.localRotation=Quaternion.Euler(9f,0f,0f); // slight hunch

   Color robe=Pick(Galabeya), hijabC=Pick(Hijab);
   if(galabeya){ // long robe: tapered cylinder, no visible legs
    Part(pv,"Body",PrimitiveType.Cylinder,new Vector3(0,-0.12f,0),new Vector3(0.60f,0.74f,0.60f),robe);
    Part(pv,"Shoulders",PrimitiveType.Sphere,new Vector3(0,0.52f,0),new Vector3(0.58f,0.42f,0.50f),robe);
   } else if(hijab){ // dress/abaya cone + torso
    Color dress=Pick(Hijab);
    Part(pv,"Body",PrimitiveType.Cylinder,new Vector3(0,-0.25f,0),new Vector3(0.58f,0.60f,0.58f),dress);
    Part(pv,"Torso",PrimitiveType.Capsule,new Vector3(0,0.42f,0),new Vector3(0.48f,0.42f,0.46f),dress);
   } else {
    Part(pv,"Body",PrimitiveType.Capsule,new Vector3(0,0.30f,0),new Vector3(0.50f,0.52f,0.48f),
      worker?new Color(.30f,.35f,.55f):shirt);
    if(worker) Part(pv,"Vest",PrimitiveType.Cube,new Vector3(0,0.32f,0),new Vector3(0.54f,0.55f,0.52f),
      new Color(.95f,.55f,.10f)); // hi-vis orange vest
    foreach(float side in new[]{-1f,1f}){ // leg pivots at the hip for swing
     var hip=new GameObject(side<0?"LegL":"LegR"); hip.transform.SetParent(pv.transform,false);
     hip.transform.localPosition=new Vector3(side*0.14f,-0.02f,0f);
     Part(hip,"Leg",PrimitiveType.Capsule,new Vector3(0,-0.42f,0),new Vector3(0.21f,0.44f,0.21f),pants);
     Part(hip,"Shoe",PrimitiveType.Cube,new Vector3(0,-0.86f,0.06f),new Vector3(0.20f,0.10f,0.32f),
       Pick(new[]{Color.white,new Color(.2f,.2f,.22f),new Color(.5f,.35f,.2f)}));
    }
   }
   Part(pv,"Head",PrimitiveType.Sphere,new Vector3(0,1.05f,0),Vector3.one*0.38f,skin);
   if(hijab){
    Color hc=Pick(Hijab);
    Part(pv,"Hijab",PrimitiveType.Sphere,new Vector3(0,1.10f,-0.05f),new Vector3(0.47f,0.54f,0.47f),hc);
    Part(pv,"HijabDrape",PrimitiveType.Cylinder,new Vector3(0,0.78f,-0.03f),new Vector3(0.52f,0.30f,0.52f),hc);
   } else {
    Color hair=elderly?Hair[3]:Pick(Hair);
    if(galabeya&&Random.value<0.7f) // taqiya skullcap
     Part(pv,"Taqiya",PrimitiveType.Cylinder,new Vector3(0,1.22f,0),new Vector3(0.40f,0.08f,0.40f),
       Pick(new[]{Color.white,new Color(.85f,.80f,.70f),new Color(.45f,.40f,.35f)}));
    else if(Random.value<(kid?0.55f:0.30f)){ // baseball cap + brim
     Color cap=Pick(Shirt);
     Part(pv,"Cap",PrimitiveType.Sphere,new Vector3(0,1.16f,-0.02f),new Vector3(0.42f,0.28f,0.42f),cap);
     Part(pv,"Brim",PrimitiveType.Cube,new Vector3(0,1.13f,0.24f),new Vector3(0.34f,0.05f,0.24f),cap);
    } else // hair cap, slightly back so the face reads
     Part(pv,"Hair",PrimitiveType.Sphere,new Vector3(0,1.13f,-0.05f),new Vector3(0.40f,0.34f,0.40f),hair);
    if(!kid&&Random.value<(galabeya||elderly?0.55f:0.30f)) // beard
     Part(pv,"Beard",PrimitiveType.Sphere,new Vector3(0,0.92f,0.10f),new Vector3(0.30f,0.30f,0.26f),hair);
   }
   foreach(float side in new[]{-1f,1f}){ // arm pivots at the shoulder
    var sh=new GameObject(side<0?"ArmL":"ArmR"); sh.transform.SetParent(pv.transform,false);
    sh.transform.localPosition=new Vector3(side*0.34f,0.58f,0f);
    Color sleeve=galabeya?robe:hijab?hijabC:worker?new Color(.30f,.35f,.55f):shirt;
    Part(sh,"Arm",PrimitiveType.Capsule,new Vector3(0,-0.34f,0),new Vector3(0.17f,0.40f,0.17f),sleeve);
    Part(sh,"Hand",PrimitiveType.Sphere,new Vector3(0,-0.72f,0),Vector3.one*0.15f,skin);
    if(side>0&&Random.value<0.30f) // shopping bag in the right hand
     Part(sh,"Bag",PrimitiveType.Cube,new Vector3(0.05f,-0.95f,0),new Vector3(0.34f,0.42f,0.20f),
       Pick(new[]{Color.white,new Color(.9f,.8f,.5f),new Color(.6f,.8f,.9f)}));
   }
   if(elderly){ // cane in the right hand
    var cane=Part(pv,"Cane",PrimitiveType.Cylinder,new Vector3(0.48f,-0.35f,0.10f),
      new Vector3(0.06f,0.50f,0.06f),new Color(.45f,.32f,.20f));
    cane.transform.localRotation=Quaternion.Euler(8f,0f,-6f);
   }
   if(!galabeya&&!hijab&&Random.value<(kid?0.5f:0.22f)) // backpack (students/kids)
    Part(pv,"Backpack",PrimitiveType.Cube,new Vector3(0,0.35f,-0.36f),new Vector3(0.44f,0.58f,0.24f),Pick(Shirt));
   return kid?Random.Range(1.05f,1.55f):elderly?Random.Range(0.62f,0.92f):Random.Range(1.15f,1.65f);
  }
  static GameObject Part(GameObject parent,string name,PrimitiveType type,Vector3 pos,Vector3 scale,Color color){
   var go=GameObject.CreatePrimitive(type); go.name=name; go.transform.SetParent(parent.transform,false);
   go.transform.localPosition=pos; go.transform.localScale=scale;
   Object.Destroy(go.GetComponent<Collider>());
   go.GetComponent<Renderer>().sharedMaterial=Mat(color); return go; }
 }
}
