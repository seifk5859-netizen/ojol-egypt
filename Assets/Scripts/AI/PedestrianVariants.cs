using System.Collections.Generic; using UnityEngine;
namespace OjolEgypt.AI {
 // Phase 13 pedestrian variety: curated Egyptian street archetypes with
 // readable faces and clothing detail, still fully procedural (primitives).
 // Six kinds (shirt man, galabeya man, hijab woman, uncovered woman, kid,
 // elderly with cane, worker in hi-vis) plus per-person build/head-size
 // proportions, ears/nose/eyes/brows, hair styles (short/curly/bald/bun/
 // ponytail/long/taqiya/cap/hard-hat/hijab drape), beard/moustache/glasses/
 // sunglasses, shirt stripes/pockets/collars, belts, jeans/shorts, cuffs,
 // sandals/shoes with soles, galabeya placket buttons, vest reflective
 // stripes, backpacks and shopping bags. Materials are cached by quantized
 // colour so 80 peds share a handful of materials; part count is kept
 // moderate (~22-30/ped) and ChunkCuller hides distant actors.
 // Phase 19 close-up: eye whites+pupils, lips/cheeks, nose/head-shape
 // jitter, shirt stripes/two-tone, jeans pockets+stitching, skirt,
 // galabeya embroidery + sleeve cuffs, hijab undercap band, worker
 // vest pockets + ankle bands, kid shoe lights (all conditional).
 // Hierarchy contract for PedestrianAI: Visual/{Head,ArmL,ArmR,LegL,LegR},
 // with Elbow under each arm and Shin under each leg (robe/dress kinds have
 // no leg pivots, exactly as before).
 public static class PedestrianVariants {
  static readonly Dictionary<Color,Material> Mats=new Dictionary<Color,Material>();
  internal static Material Mat(Color c){
   // quantize so derived shades (darker skin, stripe tints) share materials
   c=new Color(Mathf.Round(c.r*24f)/24f,Mathf.Round(c.g*24f)/24f,
               Mathf.Round(c.b*24f)/24f);
   if(!Mats.TryGetValue(c,out var m)){
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    m.color=c;
    if(m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness",0.18f); if(m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness",0.18f); // p59 built-in RP live prop // cloth, not plastic
    Mats[c]=m; } return m; }
  static readonly Color[] Skin={ new Color(.82f,.62f,.46f),new Color(.78f,.57f,.41f), // p214 no ghost-pale skin
    new Color(.76f,.55f,.40f),new Color(.66f,.45f,.32f),new Color(.55f,.37f,.26f),new Color(.45f,.30f,.21f) };
  static readonly Color[] Shirt={ new Color(.75f,.25f,.22f),new Color(.20f,.40f,.70f),
    new Color(.25f,.55f,.35f),new Color(.92f,.88f,.80f),new Color(.85f,.60f,.20f),
    new Color(.45f,.30f,.60f),new Color(.20f,.55f,.60f),new Color(.65f,.35f,.20f),
    new Color(.30f,.30f,.35f),new Color(.80f,.45f,.55f),new Color(.15f,.30f,.55f),
    new Color(.70f,.70f,.72f) };
  static readonly Color[] Pants={ new Color(.18f,.22f,.38f),new Color(.25f,.25f,.28f),
    new Color(.45f,.38f,.28f),new Color(.35f,.30f,.22f),new Color(.15f,.15f,.18f),
    new Color(.30f,.38f,.55f) }; // last = faded jeans
  static readonly Color[] Galabeya={ new Color(.82f,.79f,.70f),new Color(.76f,.72f,.62f), // p214 no statue white
    new Color(.55f,.58f,.62f),new Color(.40f,.45f,.50f),new Color(.70f,.62f,.48f),
    new Color(.35f,.42f,.48f) };
  static readonly Color[] Hijab={ new Color(.85f,.45f,.55f),new Color(.35f,.50f,.75f),
    new Color(.55f,.35f,.65f),new Color(.30f,.60f,.50f),new Color(.90f,.75f,.45f),
    new Color(.25f,.25f,.30f),new Color(.75f,.30f,.30f),new Color(.92f,.88f,.82f) };
  static readonly Color[] Hair={ new Color(.08f,.06f,.05f),new Color(.15f,.10f,.07f),
    new Color(.30f,.20f,.12f),new Color(.55f,.52f,.50f) }; // last = grey (elderly)
  static readonly Color Dark=new Color(.10f,.09f,.10f);
  static Color Pick(Color[] a)=>a[Random.Range(0,a.Length)];
  static Color Shade(Color c,float k)=>new Color(c.r*k,c.g*k,c.b*k);

  // Builds the "Visual" child parts under root, sets root scale (height/build),
  // returns the walk speed for this archetype.
  public static float Build(GameObject root){
   var pv=new GameObject("Visual"); pv.transform.SetParent(root.transform,false);
   Color skin=Pick(Skin), shirt=Pick(Shirt), pants=Pick(Pants);
   float roll=Random.value;
   bool kid=roll<0.08f, elderly=!kid&&roll<0.16f, worker=!kid&&!elderly&&roll<0.24f;
   bool galabeya=!kid&&!worker&&Random.value<(elderly?0.55f:0.26f);
   bool hijab=!kid&&!galabeya&&!worker&&Random.value<0.34f;
   bool woman=!kid&&!galabeya&&!worker&&!hijab&&Random.value<0.38f; // uncovered hair
   bool female=hijab||woman;
   // p39 real scale: authored visual spans y -0.93..1.28 around a root
   // at y=0.9, so scale 1.0 made 2.2m giants beside the bike (phase38
   // golden/closeup). Adult 0.76-0.86 = 1.68-1.90m; visual offset keeps
   // feet planted on the ground at the smaller scale.
   float hgt=kid?Random.Range(0.52f,0.62f):elderly?Random.Range(0.72f,0.79f)
             :female?Random.Range(0.74f,0.83f):Random.Range(0.76f,0.86f);
   float build=Random.Range(0.74f,0.96f);          // slim .. stocky
   float headK=kid?Random.Range(1.02f,1.14f):Random.Range(0.88f,1.0f);
   root.transform.localScale=new Vector3(build,hgt,build);
   pv.transform.localPosition=new Vector3(0f,(0.93f*hgt-0.9f)/hgt,0f);
   if(elderly) pv.transform.localRotation=Quaternion.Euler(9f,0f,0f); // slight hunch

   // Phase 70: EVERY pedestrian is a ready-made licensed model.
   // Egyptian dress = Mint CC0 galabeya/hijab/abaya rigged onto the
   // Quaternius armature (Idle/Walk/Run); plain clothes/worker/woman =
   // Quaternius CC0 modular. No procedural people remain.
   string pedModel=
     kid?(Random.value<0.55f?"PedHijabGirl":"PedCasual")
     :galabeya||elderly?"PedGalabeya"
     :hijab?(Random.value<0.5f?"PedHijab":"PedAbaya")
     :worker?(Random.value<0.5f?"PedWorker":"PedFarmer")
     :woman?(Random.value<0.6f?"PedWoman":"PedHijab")
     :new[]{"PedCasual","PedCasual","PedHoodie","PedBusiness","PedFarmer"}[Random.Range(0,5)];
   float targetH=kid?Random.Range(1.08f,1.28f):elderly?Random.Range(1.58f,1.70f)
     :female?Random.Range(1.62f,1.74f):Random.Range(1.70f,1.84f);
   if(!TryModelPed(pv,pedModel,hgt,female,targetH))
     TryModelPed(pv,"PedCasual",hgt,female,targetH); // licensed fallback only
   return kid?Random.Range(1.05f,1.55f):elderly?Random.Range(0.62f,0.92f)
         :worker?Random.Range(1.25f,1.70f):Random.Range(1.15f,1.65f);
  }

  // Phase 68 model ped: instantiate the FBX under Visual, assign the shared
  // PedAnim controller (BlendTree on Speed: Idle/Walk/Run, clips from the
  // pack -- same rig for every modular character), tint skin/clothing from
  // pooled clones so the crowd does not read as five clones.
  static readonly Dictionary<string,Material> PedTintPool=
    new Dictionary<string,Material>();
  public static bool TryModelPed(GameObject pv,string model,float hgt,bool female,float targetH=0f){
   var prefab=Resources.Load<GameObject>("Models/"+model);
   var ctrl=Resources.Load<RuntimeAnimatorController>("Models/PedAnim");
   if(!prefab||!ctrl) return false; // procedural fallback below
   var go=Object.Instantiate(prefab,pv.transform);
   go.name=model;
   if(targetH<=0f)targetH=female?Random.Range(1.62f,1.74f):Random.Range(1.70f,1.84f);
   // unlike the cars, the armature FBX imports at metre scale already
   // (Blender armature scale 100 cancels the cm bone units on export)
   float s=targetH/(hgt*1.86f);
   go.transform.localScale=new Vector3(s,s,s);
   go.transform.localRotation=Quaternion.identity; // armature FBX is Y-up in Unity (unlike the car meshes)
   // root sits at y=0.9, pavement top ~0.16: feet local y=(0.16-0.9)/hgt
   // (Visual's own offset is overwritten by PedestrianAI.Animate's bob,
   // which is disabled for model peds -- the clip carries the bob)
   go.transform.localPosition=new Vector3(0f,-0.74f/hgt,0f);
   foreach(var c in go.GetComponentsInChildren<Collider>()) Object.Destroy(c);
   var anim=go.GetComponentInChildren<Animator>();
   if(!anim) anim=go.AddComponent<Animator>();
   anim.runtimeAnimatorController=ctrl;
   anim.applyRootMotion=false;
   anim.cullingMode=AnimatorCullingMode.CullUpdateTransforms;
   anim.SetFloat("Speed",0f);
   anim.Update(Random.Range(0f,1.2f)); // desync the crowd's stride phase
   Color skinTone=Pick(Skin);
   // p69 curated warm/cool/desaturated tints; independent RGB rolls made
   // magenta/green outfits that fought the licensed models' authored cloth
   // p197 saturated street cloth (p196 crowd washed grey-beige)
   Color clothTint=Pick(new[]{new Color(1.25f,.62f,.55f),new Color(.55f,.80f,1.25f),
     new Color(.50f,1.10f,.72f),new Color(1.30f,.95f,.45f),new Color(.62f,.58f,1.15f),
     new Color(1.15f,.70f,.95f),new Color(.85f,1.05f,.55f),new Color(1.05f,.98f,.90f)});
   foreach(var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
    r.updateWhenOffscreen=true; // bind-pose bounds would cull mid-stride
    r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On; // p69 ground the model crowd
    r.receiveShadows=true;
    var ms=r.sharedMaterials; bool changed=false;
    for(int i=0;i<ms.Length;i++){
     if(!ms[i]) continue;
     string n=ms[i].name;
     Color? tint=n.Contains("Mat")&&ms[i].mainTexture!=null?(Color?)null
       :n.StartsWith("Skin")
       ?new Color(Mathf.Clamp01(skinTone.r/0.92f),Mathf.Clamp01(skinTone.g/0.74f),
                  Mathf.Clamp01(skinTone.b/0.58f))
       :n.StartsWith("Hair")||n.StartsWith("Eye")||n.StartsWith("Moustache")
         ?(Color?)null:clothTint;
     if(tint==null) continue;
     string key=ms[i].GetInstanceID()+"|"+tint.Value.r.ToString("F2")+","+
       tint.Value.g.ToString("F2")+","+tint.Value.b.ToString("F2");
     if(!PedTintPool.TryGetValue(key,out var pooled)){
      pooled=new Material(ms[i]);
      pooled.color=new Color(ms[i].color.r*tint.Value.r,
                             ms[i].color.g*tint.Value.g,
                             ms[i].color.b*tint.Value.b,ms[i].color.a);
      if(pooled.HasProperty("_Color")) pooled.SetColor("_Color",pooled.color);
      if(pooled.HasProperty("_Smoothness")) pooled.SetFloat("_Smoothness",0.16f);
      if(pooled.HasProperty("_Glossiness")) pooled.SetFloat("_Glossiness",0.16f);
      PedTintPool[key]=pooled; }
     ms[i]=pooled; changed=true; }
    if(changed) r.sharedMaterials=ms; }
   return true; }
 }
}
