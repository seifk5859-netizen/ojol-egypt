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
  static readonly Color[] Skin={ new Color(.92f,.74f,.58f),new Color(.85f,.65f,.48f),
    new Color(.76f,.55f,.40f),new Color(.66f,.45f,.32f),new Color(.55f,.37f,.26f),new Color(.45f,.30f,.21f) };
  static readonly Color[] Shirt={ new Color(.75f,.25f,.22f),new Color(.20f,.40f,.70f),
    new Color(.25f,.55f,.35f),new Color(.92f,.88f,.80f),new Color(.85f,.60f,.20f),
    new Color(.45f,.30f,.60f),new Color(.20f,.55f,.60f),new Color(.65f,.35f,.20f),
    new Color(.30f,.30f,.35f),new Color(.80f,.45f,.55f),new Color(.15f,.30f,.55f),
    new Color(.70f,.70f,.72f) };
  static readonly Color[] Pants={ new Color(.18f,.22f,.38f),new Color(.25f,.25f,.28f),
    new Color(.45f,.38f,.28f),new Color(.35f,.30f,.22f),new Color(.15f,.15f,.18f),
    new Color(.30f,.38f,.55f) }; // last = faded jeans
  static readonly Color[] Galabeya={ Color.white,new Color(.88f,.84f,.74f),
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

   // Phase 68: licensed CC0 Quaternius modular characters (docs/LICENSES.md)
   // for the plain-clothes archetypes, with the pack's Idle/Walk/Run clips
   // driven by PedestrianAI.SetAnim(Speed). Galabeya/hijab/kid/elderly stay
   // procedural -- the pack has no Egyptian dress, and those archetypes are
   // the street's identity. Model height 1.86m authored, FBX cm units like
   // the traffic models (x100), faces -Y in Blender so Euler(-90,0,0).
   string pedModel=worker?"PedWorker":woman?"PedWoman"
     :!kid&&!elderly&&!galabeya&&!hijab&&!female
       ?new[]{"PedCasual","PedCasual","PedHoodie","PedBusiness"}[Random.Range(0,4)]
       :null;
   if(pedModel!=null&&Random.value<0.86f&&TryModelPed(pv,pedModel,hgt,female))
     return worker?Random.Range(1.25f,1.70f):Random.Range(1.15f,1.65f);

   Color robe=Pick(Galabeya), hijabC=Pick(Hijab), dress=Pick(Hijab);
   Color top=galabeya?robe:hijab?dress:worker?new Color(.30f,.35f,.55f):shirt;
   float torsoW=0.50f*(0.92f+0.16f*(build-0.86f)/0.32f);
   if(galabeya){ // long robe: tapered body, shoulders, placket + buttons, hem
    Part(pv,"Body",PrimitiveType.Cylinder,new Vector3(0,-0.14f,0),
         new Vector3(0.62f,0.72f,0.58f),robe);
    Part(pv,"Hem",PrimitiveType.Cylinder,new Vector3(0,-0.80f,0),
         new Vector3(0.66f,0.10f,0.62f),Shade(robe,0.88f));
    Part(pv,"Shoulders",PrimitiveType.Sphere,new Vector3(0,0.50f,0),
         new Vector3(torsoW+0.10f,0.42f,0.48f),robe);
    Part(pv,"Placket",PrimitiveType.Cube,new Vector3(0,0.34f,0.26f),
         new Vector3(0.09f,0.52f,0.05f),Shade(robe,0.82f));
    for(int i=0;i<3;i++)
     Part(pv,"Button",PrimitiveType.Cube,new Vector3(0,0.52f-i*0.16f,0.29f),
          Vector3.one*0.045f,Shade(robe,0.55f));
    Part(pv,"Pocket",PrimitiveType.Cube,new Vector3(0.17f,0.42f,0.24f),
         new Vector3(0.13f,0.15f,0.04f),Shade(robe,0.9f));
    if(Random.value<0.5f){ // embroidered V at the neckline
     foreach(float sd in new[]{-1f,1f}){
      var vArm=Part(pv,"Embroidery",PrimitiveType.Cube,
        new Vector3(sd*0.09f,0.56f,0.26f),new Vector3(0.035f,0.24f,0.03f),
        Shade(robe,0.62f));
      vArm.transform.localRotation=Quaternion.Euler(0f,0f,sd*32f); } }
    if(Random.value<0.45f) // embroidered back yoke stripe
     Part(pv,"BackYoke",PrimitiveType.Cube,new Vector3(0,0.52f,-0.25f),
          new Vector3(0.36f,0.08f,0.025f),Shade(robe,0.72f));
    Feet(pv,skin,galabeya:true);
   } else if(hijab){ // dress/abaya cone + torso + waist sash
    Part(pv,"Body",PrimitiveType.Cylinder,new Vector3(0,-0.27f,0),
         new Vector3(0.60f,0.58f,0.58f),dress);
    Part(pv,"Hem",PrimitiveType.Cylinder,new Vector3(0,-0.82f,0),
         new Vector3(0.64f,0.08f,0.62f),Shade(dress,0.85f));
    Part(pv,"Torso",PrimitiveType.Capsule,new Vector3(0,0.42f,0),
         new Vector3(torsoW,0.42f,0.44f),dress);
    Part(pv,"Sash",PrimitiveType.Cylinder,new Vector3(0,0.16f,0),
         new Vector3(0.54f,0.09f,0.52f),Shade(dress,0.7f));
    Feet(pv,skin,galabeya:false);
   } else {
    // torso with collar, chest stripe or pocket, belt; hips block
    Part(pv,"Body",PrimitiveType.Capsule,new Vector3(0,0.32f,0),
         new Vector3(torsoW,0.50f,0.44f),top);
    Part(pv,"Hips",PrimitiveType.Sphere,new Vector3(0,-0.02f,0),
         new Vector3(torsoW*0.92f,0.34f,0.42f),woman&&Random.value<0.4f?dress:pants);
    Part(pv,"Collar",PrimitiveType.Cylinder,new Vector3(0,0.68f,0),
         new Vector3(0.30f,0.09f,0.28f),Shade(top,0.78f));
    if(worker){
     Part(pv,"Vest",PrimitiveType.Cube,new Vector3(0,0.34f,0),
          new Vector3(torsoW+0.06f,0.54f,0.50f),new Color(.95f,.55f,.10f));
     foreach(float y in new[]{0.46f,0.24f}) // reflective silver stripes
      Part(pv,"VestStripe",PrimitiveType.Cube,new Vector3(0,y,0),
           new Vector3(torsoW+0.08f,0.07f,0.52f),new Color(.85f,.88f,.90f));
     foreach(float px in new[]{-0.15f,0.15f}) // vest pockets
      Part(pv,"VestPocket",PrimitiveType.Cube,new Vector3(px,0.14f,0.26f),
           new Vector3(0.16f,0.14f,0.03f),new Color(.85f,.45f,.08f));
    } else if(Random.value<0.30f){ // phase19 horizontal stripes (2-3 bands)
     Color band=Pick(Shirt); int bands=Random.value<0.5f?2:3;
     for(int i=0;i<bands;i++)
      Part(pv,"Stripe",PrimitiveType.Cube,new Vector3(0,0.52f-i*0.17f,0),
           new Vector3(torsoW+0.03f,0.075f,0.47f),band);
    } else if(Random.value<0.45f) // chest stripe (football-shirt style)
     Part(pv,"Stripe",PrimitiveType.Cube,new Vector3(0,0.42f,0),
          new Vector3(torsoW+0.03f,0.13f,0.47f),Pick(Shirt));
    else if(Random.value<0.30f){ // two-tone yoke + chest logo dot
     Part(pv,"Yoke",PrimitiveType.Cube,new Vector3(0,0.58f,0),
          new Vector3(torsoW+0.02f,0.20f,0.46f),Shade(top,0.72f));
     Part(pv,"LogoDot",PrimitiveType.Cylinder,new Vector3(0.13f,0.50f,0.235f),
          new Vector3(0.09f,0.015f,0.09f),Pick(Shirt)).transform.localRotation=
          Quaternion.Euler(90f,0f,0f);
    } else // chest pocket + button line
     Part(pv,"Pocket",PrimitiveType.Cube,new Vector3(-0.14f,0.46f,0.23f),
          new Vector3(0.13f,0.14f,0.04f),Shade(top,0.82f));
    Part(pv,"Belt",PrimitiveType.Cylinder,new Vector3(0,0.06f,0),
         new Vector3(torsoW*0.96f,0.08f,0.45f),new Color(.25f,.17f,.11f));
    Part(pv,"Buckle",PrimitiveType.Cube,new Vector3(0,0.06f,0.23f),
         new Vector3(0.11f,0.06f,0.03f),new Color(.75f,.76f,.78f));
    if(!worker&&Random.value<0.5f) // shirt back print / number panel
     Part(pv,"BackPrint",PrimitiveType.Cube,new Vector3(0,0.44f,-0.225f),
          new Vector3(0.30f,0.26f,0.025f),Pick(Shirt));
    bool shorts=kid||(!female&&Random.value<0.18f);
    if(woman&&Random.value<0.45f) // phase19 skirt over the hips/thighs
     Part(pv,"Skirt",PrimitiveType.Cylinder,new Vector3(0,-0.22f,0),
          new Vector3(0.56f,0.30f,0.52f),dress);
    foreach(float side in new[]{-1f,1f}){ // leg pivots at the hip for swing
     var hip=new GameObject(side<0?"LegL":"LegR"); hip.transform.SetParent(pv.transform,false);
     hip.transform.localPosition=new Vector3(side*0.14f,-0.02f,0f);
     Part(hip,"Thigh",PrimitiveType.Capsule,new Vector3(0,-0.22f,0),
          new Vector3(0.21f,0.26f,0.21f),shorts?pants:pants);
     if(!shorts&&Random.value<0.6f){ // jeans front pocket + stitch line
      Part(hip,"JeanPocket",PrimitiveType.Cube,new Vector3(side*0.04f,-0.10f,0.10f),
           new Vector3(0.13f,0.14f,0.03f),Shade(pants,0.82f));
      Part(hip,"Stitch",PrimitiveType.Cube,new Vector3(-side*0.085f,-0.24f,0.105f),
           new Vector3(0.018f,0.34f,0.015f),new Color(.85f,.62f,.30f)); }
     var knee=new GameObject("Shin"); knee.transform.SetParent(hip.transform,false);
     knee.transform.localPosition=new Vector3(0,-0.44f,0f);
     Part(knee,"ShinMesh",PrimitiveType.Capsule,new Vector3(0,-0.20f,0),
          new Vector3(0.17f,0.24f,0.17f),shorts?skin:pants);
     if(!shorts) Part(knee,"Cuff",PrimitiveType.Cylinder,new Vector3(0,-0.38f,0),
          new Vector3(0.19f,0.08f,0.19f),Shade(pants,0.8f));
     if(worker) Part(knee,"AnkleBand",PrimitiveType.Cylinder,
          new Vector3(0,-0.30f,0),new Vector3(0.19f,0.055f,0.19f),
          new Color(.85f,.88f,.90f)); // hi-vis trouser band
     Shoe(knee,skin,sandal:Random.value<0.30f,lightUp:kid&&Random.value<0.6f);
    }
   }
   // neck + head pivot (face/hair ride along when PedestrianAI looks around)
   Part(pv,"Neck",PrimitiveType.Cylinder,new Vector3(0,0.80f,0),
        new Vector3(0.17f,0.16f,0.17f),Shade(skin,0.92f));
   var head=new GameObject("Head"); head.transform.SetParent(pv.transform,false);
   head.transform.localPosition=new Vector3(0,1.05f,0);
   float hs=0.38f*headK;
   float faceW=Random.Range(0.88f,0.98f); // phase19 head-shape variety
   Part(head,"Skull",PrimitiveType.Sphere,Vector3.zero,
        new Vector3(hs*faceW,hs*Random.Range(1.0f,1.10f),hs*0.98f),skin);
   Part(head,"Jaw",PrimitiveType.Sphere,new Vector3(0,-hs*0.34f,hs*0.10f),
        new Vector3(hs*0.72f,hs*0.62f,hs*0.72f),skin);
   foreach(float side in new[]{-1f,1f}){
    Part(head,"Ear",PrimitiveType.Sphere,new Vector3(side*hs*0.46f,0,0),
         new Vector3(0.07f,0.11f,0.09f),Shade(skin,0.95f));
    Part(head,"EyeWhite",PrimitiveType.Sphere,
         new Vector3(side*hs*0.20f,hs*0.08f,hs*0.435f),
         new Vector3(0.062f,0.048f,0.035f),new Color(.96f,.95f,.93f));
    Part(head,"Eye",PrimitiveType.Sphere,
         new Vector3(side*hs*0.20f,hs*0.08f,hs*0.465f),
         Vector3.one*0.032f,Dark);
    Part(head,"Cheek",PrimitiveType.Sphere,
         new Vector3(side*hs*0.30f,-hs*0.16f,hs*0.36f),
         new Vector3(0.09f,0.07f,0.06f),
         female?new Color(.88f,.58f,.52f):Shade(skin,0.96f));
    var brow=Part(head,"Brow",PrimitiveType.Cube,
         new Vector3(side*hs*0.20f,hs*0.24f,hs*0.45f),
         new Vector3(0.09f,0.025f,0.03f),elderly?Hair[3]:Hair[1]);
    brow.transform.localRotation=Quaternion.Euler(0,0,side*-6f);
   }
   float noseK=Random.Range(0.85f,1.2f);
   Part(head,"Nose",PrimitiveType.Sphere,new Vector3(0,-hs*0.08f,hs*0.50f),
        new Vector3(0.07f*noseK,0.10f*noseK,0.08f),Shade(skin,0.9f));
   Part(head,"Mouth",PrimitiveType.Cube,new Vector3(0,-hs*0.34f,hs*0.42f),
        new Vector3(female?0.10f:0.09f,female?0.035f:0.022f,0.03f),
        female?new Color(.72f,.32f,.34f):Shade(skin,0.55f)); // lips / mouth line

   Color hair=elderly?Hair[3]:Pick(Hair);
   if(hijab){
    Part(head,"Hijab",PrimitiveType.Sphere,new Vector3(0,0.07f,-0.06f),
         new Vector3(0.47f,0.55f,0.47f),hijabC);
    Part(head,"HijabFrame",PrimitiveType.Sphere,new Vector3(0,0.10f,0.10f),
         new Vector3(0.40f,0.30f,0.34f),hijabC); // forehead band, face stays open
    Part(head,"Undercap",PrimitiveType.Cube,new Vector3(0,0.155f,0.155f),
         new Vector3(0.30f,0.045f,0.10f),Shade(hijabC,0.72f)); // phase19 undercap edge
    Part(head,"HijabPin",PrimitiveType.Sphere,new Vector3(0.17f,-0.02f,0.14f),
         Vector3.one*0.035f,new Color(.85f,.72f,.30f)); // gold pin
    Part(pv,"HijabDrape",PrimitiveType.Cylinder,new Vector3(0,0.76f,-0.03f),
         new Vector3(0.54f,0.32f,0.54f),hijabC);
    if(Random.value<0.35f) Part(pv,"HijabTrim",PrimitiveType.Cylinder,
         new Vector3(0,0.62f,-0.03f),new Vector3(0.56f,0.05f,0.56f),Shade(hijabC,0.75f));
   } else if(worker&&Random.value<0.55f){ // hard hat + brim
    Color hat=Pick(new[]{new Color(.95f,.75f,.15f),Color.white,new Color(.85f,.30f,.20f)});
    Part(head,"HardHat",PrimitiveType.Sphere,new Vector3(0,0.10f,0),
         new Vector3(0.44f,0.30f,0.44f),hat);
    Part(head,"HardHatBrim",PrimitiveType.Cylinder,new Vector3(0,0.03f,0),
         new Vector3(0.50f,0.04f,0.50f),hat);
   } else if(galabeya&&Random.value<0.7f){ // taqiya skullcap + side hair
    Part(head,"Taqiya",PrimitiveType.Cylinder,new Vector3(0,0.16f,0),
         new Vector3(0.40f,0.10f,0.40f),
         Pick(new[]{Color.white,new Color(.85f,.80f,.70f),new Color(.45f,.40f,.35f)}));
    Part(head,"HairBack",PrimitiveType.Sphere,new Vector3(0,0.02f,-0.07f),
         new Vector3(0.40f,0.30f,0.36f),hair);
   } else if(Random.value<(kid?0.5f:0.28f)){ // baseball cap + brim + button
    Color cap=Pick(Shirt);
    Part(head,"Cap",PrimitiveType.Sphere,new Vector3(0,0.11f,-0.02f),
         new Vector3(0.43f,0.29f,0.43f),cap);
    var brim=Part(head,"Brim",PrimitiveType.Cube,new Vector3(0,0.06f,0.26f),
         new Vector3(0.34f,0.04f,0.24f),Shade(cap,0.85f));
    brim.transform.localRotation=Quaternion.Euler(7f,0,0);
    Part(head,"CapButton",PrimitiveType.Cube,new Vector3(0,0.26f,-0.02f),
         Vector3.one*0.06f,Shade(cap,0.8f));
   } else if(woman){ // bun / ponytail / long hair
    float style=Random.value;
    Part(head,"Hair",PrimitiveType.Sphere,new Vector3(0,0.09f,-0.06f),
         new Vector3(0.42f,0.38f,0.42f),hair);
    if(style<0.4f) Part(head,"Bun",PrimitiveType.Sphere,new Vector3(0,0.20f,-0.22f),
         Vector3.one*0.20f,hair);
    else if(style<0.7f){ var tail=Part(head,"Ponytail",PrimitiveType.Capsule,
         new Vector3(0,-0.22f,-0.24f),new Vector3(0.15f,0.34f,0.15f),hair);
      tail.transform.localRotation=Quaternion.Euler(-12f,0,0); }
    else Part(head,"HairLong",PrimitiveType.Capsule,new Vector3(0,-0.30f,-0.16f),
         new Vector3(0.40f,0.42f,0.22f),hair);
   } else if(elderly||Random.value<0.16f){ // bald / thinning: side fringe only
    Part(head,"HairSides",PrimitiveType.Sphere,new Vector3(0,-0.02f,-0.08f),
         new Vector3(0.41f,0.30f,0.38f),hair);
   } else if(Random.value<0.35f){ // curly mop: three puffs
    Part(head,"Hair",PrimitiveType.Sphere,new Vector3(0,0.12f,-0.04f),
         new Vector3(0.43f,0.34f,0.43f),hair);
    foreach(float side in new[]{-1f,1f})
     Part(head,"HairPuff",PrimitiveType.Sphere,new Vector3(side*0.14f,0.20f,0.05f),
          Vector3.one*0.22f,hair);
   } else // short back-and-sides, face reads clearly
    Part(head,"Hair",PrimitiveType.Sphere,new Vector3(0,0.10f,-0.06f),
         new Vector3(0.41f,0.35f,0.41f),hair);
   if(!female&&!kid&&Random.value<(galabeya||elderly?0.55f:0.28f)) // beard
    Part(head,"Beard",PrimitiveType.Sphere,new Vector3(0,-0.15f,0.10f),
         new Vector3(0.31f,0.32f,0.27f),hair);
   else if(!female&&!kid&&Random.value<0.30f) // moustache only
    Part(head,"Moustache",PrimitiveType.Cube,new Vector3(0,-0.10f,0.18f),
         new Vector3(0.16f,0.04f,0.05f),hair);
   if(elderly&&Random.value<0.6f||Random.value<0.10f){ // glasses / sunglasses
    Color frame=Random.value<0.5f?Dark:new Color(.05f,.05f,.08f);
    foreach(float side in new[]{-1f,1f})
     Part(head,"Lens",PrimitiveType.Cube,new Vector3(side*0.09f,0.03f,0.19f),
          new Vector3(0.13f,0.10f,0.03f),frame);
    Part(head,"GlassesBridge",PrimitiveType.Cube,new Vector3(0,0.05f,0.19f),
         new Vector3(0.06f,0.025f,0.03f),frame);
   }
   foreach(float side in new[]{-1f,1f}){ // arm pivots at the shoulder
    var sh=new GameObject(side<0?"ArmL":"ArmR"); sh.transform.SetParent(pv.transform,false);
    sh.transform.localPosition=new Vector3(side*(torsoW*0.5f+0.09f),0.60f,0f);
    Part(sh,"ShoulderPad",PrimitiveType.Sphere,Vector3.zero,
         Vector3.one*0.20f,top);
    bool longSleeve=galabeya||hijab||worker||Random.value<0.35f;
    Part(sh,"UpperArm",PrimitiveType.Capsule,new Vector3(0,-0.18f,0),
         new Vector3(0.17f,0.24f,0.17f),longSleeve?top:skin);
    if(!longSleeve) Part(sh,"Sleeve",PrimitiveType.Cylinder,new Vector3(0,-0.08f,0),
         new Vector3(0.20f,0.14f,0.20f),top); // short sleeve cuff
    var elbow=new GameObject("Elbow"); elbow.transform.SetParent(sh.transform,false);
    elbow.transform.localPosition=new Vector3(0,-0.38f,0f);
    Part(elbow,"Forearm",PrimitiveType.Capsule,new Vector3(0,-0.16f,0),
         new Vector3(0.14f,0.22f,0.14f),longSleeve?top:skin);
    if(longSleeve&&(galabeya||hijab)) // embroidered cuff band
     Part(elbow,"CuffBand",PrimitiveType.Cylinder,new Vector3(0,-0.29f,0),
          new Vector3(0.155f,0.05f,0.155f),Shade(top,0.7f));
    if(side<0&&Random.value<0.4f) // watch / wristband
     Part(elbow,"Watch",PrimitiveType.Cylinder,new Vector3(0,-0.30f,0),
          new Vector3(0.16f,0.06f,0.16f),Pick(Shirt));
    Part(elbow,"Hand",PrimitiveType.Sphere,new Vector3(0,-0.36f,0),
         new Vector3(0.13f,0.16f,0.13f),worker?new Color(.85f,.70f,.30f):skin);
    if(side>0&&Random.value<0.30f){ // shopping bag in the right hand
     Color bagC=Pick(new[]{Color.white,new Color(.9f,.8f,.5f),new Color(.6f,.8f,.9f)});
     Part(elbow,"Bag",PrimitiveType.Cube,new Vector3(0.05f,-0.62f,0),
          new Vector3(0.34f,0.42f,0.20f),bagC);
     Part(elbow,"BagStripe",PrimitiveType.Cube,new Vector3(0.05f,-0.50f,0),
          new Vector3(0.35f,0.08f,0.21f),Pick(Shirt));
    }
    if(side<0&&Random.value<0.16f) // phone in the left hand
     Part(elbow,"Phone",PrimitiveType.Cube,new Vector3(0,-0.40f,0.06f),
          new Vector3(0.13f,0.22f,0.03f),Dark);
   }
   if(elderly){ // cane with handle in the right hand
    var cane=Part(pv,"Cane",PrimitiveType.Cylinder,new Vector3(0.50f,-0.38f,0.10f),
      new Vector3(0.055f,0.52f,0.055f),new Color(.45f,.32f,.20f));
    cane.transform.localRotation=Quaternion.Euler(8f,0f,-6f);
    Part(pv,"CaneHandle",PrimitiveType.Cube,new Vector3(0.45f,0.16f,0.03f),
         Vector3.one*0.09f,new Color(.35f,.24f,.15f));
   }
   if(!galabeya&&!hijab&&Random.value<(kid?0.5f:0.22f)){ // backpack + flap + straps
    Color pack=Pick(Shirt);
    Part(pv,"Backpack",PrimitiveType.Cube,new Vector3(0,0.34f,-0.34f),
         new Vector3(0.44f,0.58f,0.24f),pack);
    Part(pv,"BackpackFlap",PrimitiveType.Cube,new Vector3(0,0.56f,-0.36f),
         new Vector3(0.46f,0.16f,0.26f),Shade(pack,0.75f));
    Part(pv,"BackpackPocket",PrimitiveType.Cube,new Vector3(0,0.18f,-0.48f),
         new Vector3(0.28f,0.24f,0.06f),Shade(pack,1.15f));
   }
   if(!female&&!kid&&!galabeya&&!worker&&Random.value<0.14f){
    // off-duty delivery rider: helmet carried in the right hand
    Part(pv,"CarriedHelmet",PrimitiveType.Sphere,
      new Vector3(0.52f,-0.34f,0.04f),new Vector3(0.34f,0.30f,0.34f),
      Pick(new[]{new Color(.95f,.75f,.15f),new Color(.85f,.25f,.20f),
                 new Color(.20f,.35f,.70f),Color.white}));
    Part(pv,"CarriedVisor",PrimitiveType.Sphere,
      new Vector3(0.52f,-0.30f,0.16f),new Vector3(0.26f,0.14f,0.14f),Dark);
    Part(pv,"HelmetStrap",PrimitiveType.Cube,
      new Vector3(0.52f,-0.10f,0.04f),new Vector3(0.05f,0.22f,0.02f),Dark);
   }
   if(galabeya&&Random.value<0.30f){ // keffiyeh / shawl over shoulders
    Color shawl=Pick(new[]{new Color(.85f,.82f,.75f),new Color(.55f,.30f,.25f),
                           new Color(.35f,.40f,.50f)});
    Part(pv,"Shawl",PrimitiveType.Cylinder,new Vector3(0,0.58f,-0.02f),
         new Vector3(0.60f,0.16f,0.56f),shawl);
    Part(pv,"ShawlTail",PrimitiveType.Cube,new Vector3(0.18f,0.28f,-0.27f),
         new Vector3(0.24f,0.42f,0.04f),Shade(shawl,0.88f));
   }
   if(woman&&Random.value<0.35f) // handbag on the shoulder
    Part(pv,"Handbag",PrimitiveType.Cube,new Vector3(-0.42f,0.02f,0),
         new Vector3(0.16f,0.34f,0.36f),Pick(Hijab));
   return kid?Random.Range(1.05f,1.55f):elderly?Random.Range(0.62f,0.92f)
         :worker?Random.Range(1.25f,1.70f):Random.Range(1.15f,1.65f);
  }
  // Phase 68 model ped: instantiate the FBX under Visual, assign the shared
  // PedAnim controller (BlendTree on Speed: Idle/Walk/Run, clips from the
  // pack -- same rig for every modular character), tint skin/clothing from
  // pooled clones so the crowd does not read as five clones.
  static readonly Dictionary<string,Material> PedTintPool=
    new Dictionary<string,Material>();
  static bool TryModelPed(GameObject pv,string model,float hgt,bool female){
   var prefab=Resources.Load<GameObject>("Models/"+model);
   var ctrl=Resources.Load<RuntimeAnimatorController>("Models/PedAnim");
   if(!prefab||!ctrl) return false; // procedural fallback below
   var go=Object.Instantiate(prefab,pv.transform);
   go.name=model;
   float targetH=female?Random.Range(1.62f,1.74f):Random.Range(1.70f,1.84f); // p69 match procedural adults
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
   Color clothTint=Pick(new[]{new Color(1f,.96f,.90f),new Color(.92f,.97f,1.05f),
     new Color(.88f,.90f,.94f),new Color(1.05f,.94f,.88f),new Color(.94f,1f,.96f),
     new Color(.82f,.86f,.92f),new Color(1.02f,1f,.94f)});
   foreach(var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
    r.updateWhenOffscreen=true; // bind-pose bounds would cull mid-stride
    r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On; // p69 ground the model crowd
    r.receiveShadows=true;
    var ms=r.sharedMaterials; bool changed=false;
    for(int i=0;i<ms.Length;i++){
     if(!ms[i]) continue;
     string n=ms[i].name;
     Color? tint=n.StartsWith("Skin")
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
  // visible feet under a robe/dress hem (sandals mostly)
  static void Feet(GameObject pv,Color skin,bool galabeya){
   foreach(float side in new[]{-1f,1f}){
    var foot=new GameObject(side<0?"FootL":"FootR");
    foot.transform.SetParent(pv.transform,false);
    foot.transform.localPosition=new Vector3(side*0.15f,-0.88f,0.05f);
    Shoe(foot,skin,sandal:galabeya||Random.value<0.5f,localY:0f);
   }
  }
  static void Shoe(GameObject parent,Color skin,bool sandal,float localY=-0.40f,bool lightUp=false){
   if(sandal){ // sole + toe strap, toes read as skin
    Part(parent,"Sole",PrimitiveType.Cube,new Vector3(0,localY,0.07f),
         new Vector3(0.19f,0.05f,0.34f),new Color(.40f,.28f,.17f));
    Part(parent,"Toes",PrimitiveType.Sphere,new Vector3(0,localY+0.04f,0.16f),
         new Vector3(0.17f,0.08f,0.16f),skin);
    Part(parent,"Strap",PrimitiveType.Cube,new Vector3(0,localY+0.07f,0.08f),
         new Vector3(0.19f,0.04f,0.10f),new Color(.30f,.20f,.12f));
   } else {
    Color shoe=Pick(new[]{Color.white,new Color(.2f,.2f,.22f),
                          new Color(.5f,.35f,.2f),new Color(.75f,.25f,.25f)});
    Part(parent,"Shoe",PrimitiveType.Cube,new Vector3(0,localY+0.04f,0.06f),
         new Vector3(0.20f,0.11f,0.33f),shoe);
    Part(parent,"Sole",PrimitiveType.Cube,new Vector3(0,localY-0.02f,0.06f),
         new Vector3(0.21f,0.05f,0.35f),Color.white);
    Part(parent,"ToeCap",PrimitiveType.Cube,new Vector3(0,localY+0.04f,0.22f),
         new Vector3(0.19f,0.10f,0.12f),Shade(shoe,0.85f));
    Part(parent,"HeelReflector",PrimitiveType.Cube,new Vector3(0,localY+0.05f,-0.11f),
         new Vector3(0.14f,0.05f,0.025f),new Color(.85f,.15f,.12f));
    Part(parent,"Laces",PrimitiveType.Cube,new Vector3(0,localY+0.10f,0.08f),
         new Vector3(0.11f,0.025f,0.15f),Color.white);
    if(lightUp) Part(parent,"ShoeLight",PrimitiveType.Sphere,
         new Vector3(0.10f,localY+0.03f,-0.05f),Vector3.one*0.045f,
         new Color(.35f,.85f,.95f)); // kid light-up heel
   }
  }
  static GameObject Part(GameObject parent,string name,PrimitiveType type,Vector3 pos,Vector3 scale,Color color){
   var go=GameObject.CreatePrimitive(type); go.name=name; go.transform.SetParent(parent.transform,false);
   go.transform.localPosition=pos; go.transform.localScale=scale;
   Object.Destroy(go.GetComponent<Collider>());
   go.GetComponent<Renderer>().sharedMaterial=Mat(color); return go; }
 }
}
