using UnityEngine;
namespace OjolEgypt.City {
 // HERO DISTRICT: block (3,3), the shaabi block SW of the spawn intersection,
 // rebuilt building-by-building instead of the generic Block() pass. Four
 // hand-specced buildings (different footprint/floors/facade/shop on EVERY
 // outward face, corner bays, setback top floors), recessed windows with
 // reveals/mullions/curtains and شيش shutters in mixed states, balconies with
 // corbels + baluster railings (some enclosed, laundry, plants, AC), floor
 // bands, pilasters, cornices, exposed-brick patches and weather streaks,
 // shopfronts with lit interiors, goods shelves, bordered Arabic signs on all
 // eight shops, sloped striped awnings with valances, tiled sidewalks with
 // black/white painted curbs, road edge lines/arrows/parking bays, ahwa
 // corner, sagging utility wires and dense street props.
 // Performance contract unchanged: quantized shared palette only, everything
 // static so CombineChunk merges the whole block into ~one mesh per material,
 // chunk stays in `chunks` for ChunkCuller distance culling. No new lights,
 // no textures, no per-frame code.
 // Every building also dresses its two alley/party-wall faces
 // (HeroFaceAlley: shuttered windows, AC, Juliet rails, laundry lines, soil
 // pipes, back door, barred ground windows, cables, dish) and its setback
 // top floor, so no face of any building is a blank box.
 // GENERALIZED (all districts): DistrictBlock() below builds every regular
 // block from the same HeroBuilding/HeroFace/HeroShop path at detail=0.6
 // (fewer rail bars/dentils/goods/sign-lights, block-level cloth/goods/
 // shutter/sign subsets so each chunk stays ~55 combined materials), with
 // district palettes and character: 0 shaabi (brick patches, laundry, wires,
 // ahwa), 1 market (warm cream, big awnings, display goods, lanterns),
 // 2 riverside (pale mint, palms, plants, little laundry), 3 new (taller,
 // grey/blue, glassy enclosed balconies, no laundry/brick/wires, solar
 // roofs). The hero block keeps detail=1 and its hand-specced buildings.
 public partial class CityGenerator {
  // Egyptian hero palette (quantized; a handful of extra shared materials).
  static readonly Color HStone=new Color(.80f,.72f,.58f), HStoneD=new Color(.62f,.54f,.43f),
   HBrick=new Color(.55f,.38f,.30f), HBrickD=new Color(.47f,.34f,.28f), // p95 brick desaturated: p94 alley courses orange
   HTeal=new Color(.17f,.42f,.40f), HGreen=new Color(.23f,.43f,.30f), // p25 sun-faded, not neon
   HDump=new Color(.20f,.36f,.27f), HDumpD=new Color(.15f,.27f,.20f),
   HWood=new Color(.45f,.31f,.19f), HWoodD=new Color(.44f,.32f,.20f), // p53 door panels read black
   HMetal=new Color(.43f,.45f,.47f), HMetalL=new Color(.62f,.64f,.66f),
   HGlass=new Color(.31f,.41f,.49f), HGlassL=new Color(.39f,.49f,.56f), // p112 sky-reflecting glass, p111 black slabs
   HLit=new Color(.98f,.78f,.42f), HCurtain=new Color(.92f,.88f,.80f),
   HPave=new Color(.565f,.485f,.385f), HPaveD=new Color(.405f,.345f,.265f), // p196 richer pavement stone (was pale beige slabs)
   HAsphalt=new Color(.232f,.222f,.206f), HLine=new Color(.92f,.90f,.82f), // p98 hero asphalt up with CityGenerator road
   HBlack=new Color(.13f,.13f,.14f), HWhite=new Color(.94f,.93f,.90f),
   // leaf greens match PalmLeaf[0]/[1] exactly: ficus + palm share materials
   HLeaf=new Color(.13f,.34f,.16f), HLeafL=new Color(.30f,.46f,.18f), HLeafD=new Color(.07f,.22f,.12f), // p198 varied canopy greens
   HGas=new Color(.72f,.42f,.22f), // rusty gas-bottle orange, not toy orange
   HSoil=new Color(.36f,.27f,.18f), HStreak=new Color(.45f,.40f,.34f);
  // District trim/paint/sign subsets (quantized; body colours come from
  // DistrictFacade in CityGenerator). Sign colours are indices into ShopSign.
  static readonly Color[][] DistrictTrim={
   new[]{HStone,new Color(.88f,.80f,.66f)},
   new[]{new Color(.90f,.82f,.68f),HStone},
   new[]{new Color(.90f,.90f,.84f),new Color(.82f,.86f,.80f)},
   new[]{new Color(.88f,.88f,.90f),new Color(.78f,.82f,.86f)}};
  static readonly Color[][] DistrictPaint={
   new[]{HTeal,HGreen,new Color(.55f,.25f,.15f)},
   new[]{new Color(.68f,.30f,.20f),HGreen,new Color(.82f,.59f,.20f)}, // brick/mustard canvas (=ShopSign)
   new[]{HTeal,new Color(.18f,.32f,.52f),HGreen}, // navy canvas (=ShopSign)
   new[]{new Color(.55f,.58f,.62f),new Color(.25f,.38f,.45f),HTeal}};
  static readonly int[][] DistrictSignIdx={ // p211 tighter subsets
   new[]{7,1,6,7,1}, new[]{0,3,6,0,3}, new[]{1,5,2,5,1}, new[]{2,5,2,4,5}};
  static readonly string[][] DistrictShops={
   new[]{"كشري الحارة","قهوة النيل","صيدلية الشفا","فرن بلدي","بقالة الأمين","حلاق الشباب",
    "مكتبة النور","ورشة الأمل","عصير قصب","محل موبايلات","خضار وفاكهة","جزارة البلد",
    "مطعم البرنس","كبابجي الحاتي","حلواني السعادة","محل هدوم","أدوات منزلية","سمكري السيارات",
    "فول وطعمية","مخبز المدينة"},
   new[]{"عطارة البركة","قماش الحارة","دهب ومجوهرات","توابل الشام","حلويات الشرق","أحذية وشنط",
    "أدوات مطبخ","خردوات عم سيد","عسل وطحينة","مكسرات النيل","أقمشة الحرير","سجاد وموكيت",
    "ألعاب أطفال","إكسسوارات بنات","بهارات الهند","تمر وعجوة","خضار السوق","فاكهة الموسم"},
   new[]{"كافيه الكورنيش","سمك النيل","عصير مانجو","مطعم المركب","آيس كريم البحر","قهوة الصيادين",
    "فطير مشلتت","مخبز الكورنيش","صيدلية النهر","مكتبة الضفة","حلواني الموجة","مشويات النيل",
    "بقالة الشاطئ","زهور الربيع","عصير ليمون","مطعم الضفة"},
   new[]{"سوبر ماركت المدينة","كافيه لاتيه","صيدلية الحياة","جيم القوة","موبايلات برو",
    "مطعم برجر هاوس","بيتزا روما","حلويات باريس","بوتيك الأناقة","عيادة الأسنان",
    "مكتبة المستقبل","كوفي شوب","أثاث مودرن","إلكترونيات تك","مخبز فرنسي","عطور وهدايا"}};


  // Low-poly sphere/cylinder/beam for the hero block: the detail count is
  // high, so primitive meshes (515-vert spheres) would blow the vertex budget.
  // Phase 15A: one segment dropped from each (sphere 8x5->7x4 = 54->40
  // verts, cylinder 8->7 seg = 20->16) -- thousands of lanterns/produce/
  // canopy blobs/poles pay for the new intersection/tree/shop detail.
  // UVs added so leaf/canvas/wood/concrete textures land on them; landmark
  // domes/drums use the hi-seg pair so the mosque does not go heptagonal.
  static Mesh hSphMesh,hCylMesh,hSphHiMesh,hCylHiMesh,hCanopyMesh;
  static Mesh MakeSph(int lon,int lat){
   var verts=new System.Collections.Generic.List<Vector3>();
   var tris=new System.Collections.Generic.List<int>();
   var uvs=new System.Collections.Generic.List<Vector2>();
   for(int i=0;i<=lat;i++){ float phi=Mathf.PI*i/lat;
    for(int j=0;j<=lon;j++){ float th=2f*Mathf.PI*j/lon;
     verts.Add(new Vector3(Mathf.Sin(phi)*Mathf.Cos(th),Mathf.Cos(phi),
                           Mathf.Sin(phi)*Mathf.Sin(th))*0.5f);
     uvs.Add(new Vector2(j/(float)lon,1f-i/(float)lat)); } }
   for(int i=0;i<lat;i++) for(int j=0;j<lon;j++){
    int a=i*(lon+1)+j,b=a+lon+1; tris.Add(a);tris.Add(b);tris.Add(a+1);
    tris.Add(b);tris.Add(b+1);tris.Add(a+1); }
   var mesh=new Mesh(); mesh.vertices=verts.ToArray(); mesh.uv=uvs.ToArray();
   mesh.triangles=tris.ToArray(); mesh.RecalculateNormals(); return mesh; }
  static Mesh MakeCyl(int seg){
   var verts=new System.Collections.Generic.List<Vector3>();
   var tris=new System.Collections.Generic.List<int>();
   var uvs=new System.Collections.Generic.List<Vector2>();
   for(int i=0;i<=seg;i++){ float th=2f*Mathf.PI*i/seg;
    verts.Add(new Vector3(Mathf.Cos(th)*0.5f,1f,Mathf.Sin(th)*0.5f));
    uvs.Add(new Vector2(i/(float)seg,1f));
    verts.Add(new Vector3(Mathf.Cos(th)*0.5f,-1f,Mathf.Sin(th)*0.5f));
    uvs.Add(new Vector2(i/(float)seg,0f)); }
   for(int i=0;i<seg;i++){ int a=i*2; tris.Add(a);tris.Add(a+2);tris.Add(a+1);
    tris.Add(a+1);tris.Add(a+2);tris.Add(a+3); }
   int topC=verts.Count; verts.Add(Vector3.up); uvs.Add(new Vector2(.5f,.5f));
   int botC=verts.Count; verts.Add(Vector3.down); uvs.Add(new Vector2(.5f,.5f));
   for(int i=0;i<seg;i++){ tris.Add(topC);tris.Add(i*2+2);tris.Add(i*2);
    tris.Add(botC);tris.Add(i*2+1);tris.Add(i*2+3); }
   var mesh=new Mesh(); mesh.vertices=verts.ToArray(); mesh.uv=uvs.ToArray();
   mesh.triangles=tris.ToArray(); mesh.RecalculateNormals(); return mesh; }
  static Mesh HSphMesh{ get{ if(!hSphMesh) hSphMesh=MakeSph(7,4); return hSphMesh; } }
  static Mesh HCylMesh{ get{ if(!hCylMesh) hCylMesh=MakeCyl(7); return hCylMesh; } }
  // Canopy-only sphere (8x5 = 54 verts vs 40): ficus silhouettes stop
  // faceting at street distance without paying hi-seg on every lantern.
  static Mesh HCanopyMesh{ get{ if(!hCanopyMesh) hCanopyMesh=MakeSph(8,5); return hCanopyMesh; } }
  static Mesh HSphHiMesh{ get{ if(!hSphHiMesh) hSphHiMesh=MakeSph(12,8); return hSphHiMesh; } }
  static Mesh HCylHiMesh{ get{ if(!hCylHiMesh) hCylHiMesh=MakeCyl(14); return hCylHiMesh; } }
  static GameObject HPrim(string name,Mesh mesh,Vector3 pos,Vector3 scale,Color col,Transform parent){
   if(TryBatch(parent,mesh,col,pos,scale,out var batched)) return batched;
   var go=new GameObject(name); go.transform.SetParent(BatchParent(parent),false);
   go.transform.localPosition=pos; go.transform.localScale=scale;
   go.AddComponent<MeshFilter>().sharedMesh=mesh;
   var r=go.AddComponent<MeshRenderer>(); r.sharedMaterial=Mat(col);
   r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; return go; }
  static GameObject HSph(string name,Vector3 pos,Vector3 scale,Color col,Transform parent)=>
   HPrim(name,HSphMesh,pos,scale,col,parent);
  static GameObject HCyl(string name,Vector3 pos,float diameter,float height,Color col,Transform parent)=>
   HPrim(name,HCylMesh,pos,new Vector3(diameter,height,diameter),col,parent);
  static GameObject SphHi(string name,Vector3 pos,Vector3 scale,Color col,Transform parent)=>
   HPrim(name,HSphHiMesh,pos,scale,col,parent);
  static GameObject CylHi(string name,Vector3 pos,float diameter,float height,Color col,Transform parent)=>
   HPrim(name,HCylHiMesh,pos,new Vector3(diameter,height,diameter),col,parent);
  static GameObject HBeam(string name,Vector3 a,Vector3 b,float d,Color col,Transform parent){
   var go=HCyl(name,(a+b)/2f,d,(b-a).magnitude/2f,col,parent);
   go.transform.localRotation=Quaternion.FromToRotation(Vector3.up,(b-a).normalized); return go; }
  // p124 lantern cage for any bare lit orb: dark cap/base + 4 ribs
  static void LanternCage(Transform parent,Vector3 c,float r){
   CityGenerator.Phase124Alley++;
   HCyl("LanternCap",c+Vector3.up*(r*1.12f),r*2.35f,r*0.20f,HBlack,parent);
   HCyl("LanternBase",c-Vector3.up*(r*1.02f),r*2.0f,r*0.15f,HBlack,parent);
   foreach(var rib in new[]{Vector3.right,Vector3.forward,-Vector3.right,-Vector3.forward})
    HBeam("LanternRib",c+rib*(r*1.08f)+Vector3.up*(r*0.95f),
          c+rib*(r*1.08f)-Vector3.up*(r*0.95f),0.038f,HBlack,parent); }
  // Ficus street tree (phase 15A): the old 2-3 smooth spheres read as green
  // blobs. Now a tapered trunk splitting into 4 branches, 6 layered canopy
  // masses (dark underside, mid layer, light top) in 3 greens, each rotated
  // so the leaf-mottle texture never repeats the same way, in a brick
  // planter with a stone rim. ~13 batch items vs 6; the segment drop above
  // more than pays for it city-wide.
  // Fake contact shadow: flattened dark disc (colour already in every
  // chunk via the manhole ring, so no new combined renderer). Grounds
  // props/trees/cars where the directional shadow is soft or absent.
  // 20A: 12mm skin, not a 36mm disc (blob shadows in the phase-19 shots).
  // Default y sits the skin on the 0.28 pavement top.
  static void ContactShadow(Transform parent,Vector3 pos,float dia,float y=0.286f)=>
   HCyl("ContactShadow",new Vector3(pos.x,y,pos.z),dia,0.006f,
        new Color(.10f,.10f,.11f),parent);
  void FicusTree(Transform parent,System.Random rng,Vector3 tp,Color planterCol){
   Phase99Ficus++; CityGenerator.Phase220Trees++; // p220 canopy/trunk variety
   ContactShadow(parent,tp,3.4f);
   // p99 planter less slab-like: lower body, recessed panel groove,
   // four rim bars + corner caps instead of one flat rim slab, mounded soil.
   Box("Planter",tp+Vector3.up*0.33f,new Vector3(1.9f,0.66f,1.9f),planterCol,parent,true);
   foreach(float sd in new[]{-1f,1f}){
    Box("PlanterGroove",tp+new Vector3(0f,0.36f,sd*0.96f),new Vector3(1.55f,0.10f,0.03f),HBrickD,parent,false);
    Box("PlanterGroove",tp+new Vector3(sd*0.96f,0.36f,0f),new Vector3(0.03f,0.10f,1.55f),HBrickD,parent,false);
    Box("PlanterRim",tp+new Vector3(0f,0.70f,sd*0.94f),new Vector3(2.06f,0.12f,0.20f),HStoneD,parent,false);
    Box("PlanterRim",tp+new Vector3(sd*0.94f,0.70f,0f),new Vector3(0.20f,0.12f,2.06f),HStoneD,parent,false); }
   foreach(float cx in new[]{-0.94f,0.94f}) foreach(float cz in new[]{-0.94f,0.94f})
    HSph("PlanterCorner",tp+new Vector3(cx,0.74f,cz),new Vector3(0.26f,0.18f,0.26f),HStoneD,parent);
   HSph("SoilMound",tp+Vector3.up*0.68f,new Vector3(1.65f,0.34f,1.65f),HSoil,parent);
   // p99 bent two-segment trunk + 5 uneven branches: p98 straight pole
   // under stacked discs read as broccoli on a stick.
   float lean=(float)(rng.NextDouble()-0.5)*0.55f;
   var mid=tp+new Vector3(lean*0.45f,1.85f,(float)(rng.NextDouble()-0.5)*0.35f);
   float trunkH220=2.75f+(float)rng.NextDouble()*0.75f; float trunkW220=0.42f+(float)rng.NextDouble()*0.26f;
   var top=tp+new Vector3(lean,trunkH220,(float)(rng.NextDouble()-0.5)*0.5f);
   HBeam("Trunk",tp+Vector3.up*0.55f,mid,trunkW220+0.10f,PalmCrownC,parent);
   HBeam("Trunk",mid,top,trunkW220,PalmCrownC,parent);
   HCyl("TrunkBase",tp+Vector3.up*0.92f,0.68f,0.50f,PalmCrownC,parent);
   HCyl("RootFlare",tp+Vector3.up*0.82f,0.94f,0.26f,PalmCrownC,parent);
   float phase=(float)rng.NextDouble()*Mathf.PI*2f;
   var tips=new System.Collections.Generic.List<Vector3>();
   for(int i=0;i<5;i++){ float a=phase+i/5f*Mathf.PI*2f+(float)(rng.NextDouble()-.5)*0.5f;
    float rr=1.15f+(float)rng.NextDouble()*0.85f;
    var tip=top+new Vector3(Mathf.Cos(a)*rr,0.75f+(float)rng.NextDouble()*0.95f,Mathf.Sin(a)*rr);
    tips.Add(tip);
    HBeam("Branch",top-Vector3.up*0.30f,tip,0.20f,PalmCrownC,parent);
    HBeam("Branchlet",tip,tip+new Vector3(Mathf.Cos(a+0.6f)*0.7f,0.45f,Mathf.Sin(a+0.6f)*0.7f),0.09f,PalmCrownC,parent); }
   void Blob(Vector3 pos,Vector3 scale,Color col){
    var b=HPrim("Canopy",HCanopyMesh,pos,scale,col,parent);
    b.transform.localRotation=Quaternion.Euler((float)rng.NextDouble()*50f,
        (float)rng.NextDouble()*360f,(float)rng.NextDouble()*50f); }
   // p99 crown = many smaller uneven clumps with gaps (branch tips show
   // through), no big layered discs. Dark low, dry-olive high.
   foreach(var tip in tips){
    float cs=0.95f+(float)rng.NextDouble()*0.55f;
    Blob(tip+Vector3.up*0.35f,new Vector3(cs*1.35f,cs*0.58f,cs*(0.95f+(float)rng.NextDouble()*0.45f)),
         rng.NextDouble()<0.4?HLeaf:rng.NextDouble()<0.5?HLeafL:PalmLeaf[2]); // p220 elongated clumps, dry-olive variety
    Blob(tip+new Vector3((float)(rng.NextDouble()-.5)*0.9f,0.85f+(float)rng.NextDouble()*0.5f,
         (float)(rng.NextDouble()-.5)*0.9f),
         new Vector3(1.05f+(float)rng.NextDouble()*0.55f,0.55f+(float)rng.NextDouble()*0.30f,0.85f+(float)rng.NextDouble()*0.40f),PalmLeaf[2]); }
   Blob(top+new Vector3(0.25f,1.55f,-0.15f),new Vector3(1.85f,0.82f,1.55f),HLeafL); // p220 flattened crown top, no ball
   Blob(top+new Vector3(-0.55f,2.05f,0.35f),new Vector3(1.45f,0.68f,1.25f),PalmLeaf[2]);
   Blob(top+new Vector3(0.7f,1.95f,0.55f),new Vector3(1.25f,0.62f,1.10f),HLeaf);
   for(int i=0;i<16;i++){ float a=phase+i/16f*Mathf.PI*2f+(float)rng.NextDouble()*0.45f;
    float rr=1.55f+(float)rng.NextDouble()*0.95f;
    float ts=0.48f+(float)rng.NextDouble()*0.38f;
    float yy=0.55f+(float)rng.NextDouble()*1.85f;
    Blob(top+new Vector3(Mathf.Cos(a)*rr,yy,Mathf.Sin(a)*rr),
         new Vector3(ts*1.45f,ts*0.60f,ts*1.10f),yy<1.1f?HLeafD:(i%3==0?HLeafL:i%3==1?HLeaf:PalmLeaf[2])); }
   for(int i=0;i<4;i++){ float a=phase+0.8f+i/4f*Mathf.PI*2f; // shaded underside, smaller
    Blob(top+new Vector3(Mathf.Cos(a)*1.35f,0.30f,Mathf.Sin(a)*1.35f),
         new Vector3(1.45f,0.48f,1.20f),HLeafD); }
   for(int i=0;i<3;i++){ float a=phase+i*2.1f; // aerial roots, sparse
    var tip=tips[i%tips.Count];
    HBeam("AerialRoot",tip+Vector3.down*0.15f,new Vector3(tip.x,1.05f,tip.z),0.04f,HWood,parent); }
   for(int i=0;i<6;i++){ float a=(float)rng.NextDouble()*6.28f;
    HCyl("LeafLitter",tp+new Vector3(Mathf.Cos(a)*1.30f,0.30f,Mathf.Sin(a)*1.30f),
         0.5f,0.012f,i%2==0?HLeafD:HWood,parent); }
   for(int i=0;i<3;i++){ float a=phase+i*2.1f;
    HSph("PlanterWeed",tp+new Vector3(Mathf.Cos(a)*0.66f,0.88f,Mathf.Sin(a)*0.66f),
         new Vector3(0.44f,0.34f,0.44f),HLeafL,parent); }
  }
  // Phase73: tiered sun-faded umbrella canopy. The old single thick disc
  // (7.6m x 0.64m, saturated green/red) read as a floating pill/awning roll
  // in every phase72 shot; three thin tiers + scalloped rim + finial read
  // as a real Egyptian ahwa/cart umbrella at rider eye level.
  void Umbrella(Transform parent,Vector3 pos,float dia,Color col){
   Color faded=Color.Lerp(col,HWhite,0.34f);
   HCyl("Umbrella",pos,dia,0.07f,faded,parent);
   HCyl("UmbrellaTier",pos+Vector3.up*0.17f,dia*0.68f,0.07f,
       Color.Lerp(col,HWhite,0.18f),parent);
   HCyl("UmbrellaTier",pos+Vector3.up*0.32f,dia*0.38f,0.07f,faded,parent);
   HSph("UmbrellaFinial",pos+Vector3.up*0.48f,Vector3.one*0.22f,HWoodD,parent);
  }
  // Gas bottles (أنبوبة): rusty body, shoulder band, neck + valve, so they
  // stop reading as plain orange cylinders. Row along `along`.
  void GasBottles(Transform parent,Vector3 centre,Vector3 along,int count=3){
   // p117 real butagaz scale (~0.34 dia x 0.62 tall): p116 alley shot
   // showed 1.55m orange towers blocking the حارة channel
   for(int g=0;g<count;g++){ Phase117Alley++; var p=centre+along*(g-(count-1)/2f)*0.46f;
    HCyl("GasBottle",p+Vector3.up*0.30f,0.34f,0.27f,HGas,parent);
    HCyl("GasBand",p+Vector3.up*0.47f,0.37f,0.045f,HMetal,parent);
    HCyl("GasNeck",p+Vector3.up*0.60f,0.15f,0.06f,HGas,parent);
    Box("GasValve",p+Vector3.up*0.70f,new Vector3(0.16f,0.07f,0.07f),HMetalL,parent,false); } }
  // Wooden crate with top battens (wood-plank texture does the rest).
  void Crate(Transform parent,Vector3 pos,float size,Color col){
   Box("Crate",pos,Vector3.one*size,col,parent,false);
   foreach(float sd in new[]{-1f,1f})
    Box("CrateBatten",pos+new Vector3(0f,size/2f+0.03f,sd*size*0.32f),
        new Vector3(size+0.04f,0.07f,size*0.2f),HWoodD,parent,false);
   // p94 horizontal slat shadow-lines on all four faces: p93 alley
   // crates read as plain giant wood cubes blocking the حارة
   foreach(float fy in new[]{-0.22f,0.08f}) foreach(float sd in new[]{-1f,1f}){
    Box("CrateSlat",pos+new Vector3(0f,size*fy,sd*(size/2f+0.012f)),
        new Vector3(size*0.96f,size*0.09f,0.025f),HWoodD,parent,false);
    Box("CrateSlat",pos+new Vector3(sd*(size/2f+0.012f),size*fy,0f),
        new Vector3(0.025f,size*0.09f,size*0.96f),HWoodD,parent,false); } }
  // Potted plant (phase 17A helper, shared pavement/alley/hero street):
  // tapered pot + rim roll + two offset canopy blobs. `axis` orients the
  // second blob so rows against a wall do not repeat the same silhouette.
  void PottedPlant(Transform parent,System.Random rng,Vector3 p,Vector3 axis,
                   Color potCol,float scale=1f){
   Phase176Alley++; // p176 pot fix: p175 alley pots brown drums with big green blobs; smaller pot/rim/canopy, same colours/geometry
   HCyl("Pot",p+Vector3.up*0.30f*scale,0.72f*scale,0.30f*scale,potCol,parent);
   HCyl("PotRim",p+Vector3.up*0.62f*scale,0.82f*scale,0.07f*scale,
        potCol==HBrick?HBrickD:HStoneD,parent);
   HSph("PotPlant",p+Vector3.up*0.92f*scale,
        new Vector3(0.92f,0.74f,0.92f)*scale,
        rng.NextDouble()<0.5?HLeaf:HLeafL,parent);
   HSph("PotPlant",p+axis*0.32f*scale+Vector3.up*1.16f*scale,
        new Vector3(0.60f,0.52f,0.60f)*scale,HLeafL,parent);
  }
  // Parked scooter (17A helper): length along `axis`, shield/headlight at
  // +axis, `out` is the side it faces. Rounded body/seat (scaled spheres)
  // over the box core so it reads moulded, not boxy, at arm's length.

  // p78 dumpster finish: the KayKit atlas carries the toy red/green, so
  // desaturating material colour alone (p74-p76) left a solid red/green
  // slab in every shot. A dark grey-green multiply tint over the atlas
  // keeps its lid/rib shading but kills the saturation (red -> dark
  // rusty brown-green, green -> deep municipal green); untextured slots
  // desaturate as before. CityProp adds lid/ribs/plate/casters on top.
  static void DumpsterRecolor(GameObject go,bool crate=false){
   var seen=new System.Collections.Generic.Dictionary<int,Material>();
   foreach(var r in go.GetComponentsInChildren<Renderer>(true)){
    var ms=r.sharedMaterials; bool ch=false;
    for(int i=0;i<ms.Length;i++){ if(!ms[i])continue;
     int id=ms[i].GetInstanceID();
     if(!seen.TryGetValue(id,out var cl)){ cl=new Material(ms[i]);
      // p78b: untextured slots kept their FBX diffuse (blue dumpster /
      // red-green crate slabs unchanged in p78 shots) -- force palette
      // p79: URP Lit reads _BaseColor, Material.color alone left the
      // toy red/green atlas untouched in every shot; set both names.
      Color tint79=cl.mainTexture
        ?(crate?new Color(.40f,.38f,.35f):new Color(.28f,.36f,.32f))
        :(crate?new Color(.50f,.38f,.26f):HDump);
      cl.color=tint79;
      if(cl.HasProperty("_BaseColor"))cl.SetColor("_BaseColor",tint79);
      if(cl.HasProperty("_Color"))cl.SetColor("_Color",tint79);
      if(cl.HasProperty("_Smoothness"))cl.SetFloat("_Smoothness",0.32f);
      if(cl.HasProperty("_Glossiness"))cl.SetFloat("_Glossiness",0.32f);
      seen[id]=cl; }
     ms[i]=cl; ch=true; }
    if(ch)r.sharedMaterials=ms; } }
  // Phase 70: ready-made licensed parked vehicle model (Mint/Quaternius CC0).
  // Holder yaw faces fwd; FBX child uses vehicle convention Euler(-90,0,0) x100.
  static readonly System.Collections.Generic.Dictionary<Color,Material> ParkedPaintMats=
    new System.Collections.Generic.Dictionary<Color,Material>();
  void ParkedModel(Transform parent,string model,Vector3 centre,Vector3 fwd,Color? paint=null){
   var prefab=Resources.Load<GameObject>("Models/"+model); if(!prefab) return;
   var holder=new GameObject("ParkedModel_"+model);
   holder.transform.SetParent(parent,false);
   holder.transform.localPosition=centre;
   holder.transform.localRotation=Quaternion.LookRotation(fwd,Vector3.up);
   var go=Object.Instantiate(prefab,holder.transform); go.name=model;
   if(model.Contains("Dumpster")) DumpsterRecolor(go); // p78
   // p79: parked Quaternius cars kept their saturated default blue
   // (both spawn-avenue cars identical once the hit slab was gone).
   // District paint via a tiny shared-material cache (TintPaint's
   // per-car random pool cost +118 combined renderers); taxi paint
   // slots are not CarPaint, so taxis keep their livery.
   if(paint.HasValue){ Color faded79=Color.Lerp(paint.Value,HWhite,0.16f); // p197 parked paint depth (was 0.45 wash)
    foreach(var r in go.GetComponentsInChildren<Renderer>(true)){
    var ms=r.sharedMaterials; bool ch=false;
    for(int i=0;i<ms.Length;i++) if(ms[i]&&ms[i].name.StartsWith("CarPaint")){
     if(!ParkedPaintMats.TryGetValue(faded79,out var pm)){
      pm=new Material(ms[i]); pm.color=faded79;
      if(pm.HasProperty("_Smoothness"))pm.SetFloat("_Smoothness",0.85f);
      if(pm.HasProperty("_Glossiness"))pm.SetFloat("_Glossiness",0.85f);
      if(pm.HasProperty("_Metallic"))pm.SetFloat("_Metallic",0.25f);
      if(pm.HasProperty("_BaseColor"))pm.SetColor("_BaseColor",faded79);
      if(pm.HasProperty("_Color"))pm.SetColor("_Color",faded79);
      ParkedPaintMats[faded79]=pm; }
     ms[i]=pm; ch=true; }
    if(ch)r.sharedMaterials=ms; } }
   go.transform.localPosition=Vector3.zero;
   go.transform.localRotation=Quaternion.Euler(-90f,0,0);
   go.transform.localScale=Vector3.one*100f;
   foreach(var c in go.GetComponentsInChildren<Collider>()) Object.Destroy(c);
  }
  void ParkedScooter(Transform parent,Vector3 p,Vector3 axis,Vector3 outv,Color paint){
   ParkedModel(parent,"ParkedScooter",new Vector3(p.x,0.16f,p.z),axis); return;
   Vector3 a=p-axis*0.75f, b2=p+axis*0.75f;
   float yaw=Mathf.Atan2(axis.x,axis.z)*Mathf.Rad2Deg-90f;
   foreach(var wp in new[]{a,b2}){
    var wheel=HCyl("ScooterWheel",wp+Vector3.up*0.34f,0.68f,0.14f,HBlack,parent);
    wheel.transform.localRotation=Quaternion.FromToRotation(Vector3.up,outv);
    var hub=HCyl("ScooterHub",wp+outv*0.09f+Vector3.up*0.34f,0.3f,0.05f,HMetalL,parent);
    hub.transform.localRotation=wheel.transform.localRotation; }
   var body=Box("ScooterBody",p+Vector3.up*0.62f,new Vector3(1.7f,0.55f,0.55f),
       paint,parent,false);
   body.transform.localRotation=Quaternion.Euler(0f,yaw,0f);
   var cowl=HSph("ScooterCowl",p-axis*0.45f+Vector3.up*0.78f,
       new Vector3(1.05f,0.62f,0.62f),paint,parent);
   cowl.transform.localRotation=Quaternion.Euler(0f,yaw,0f);
   var shield=Box("ScooterShield",b2+Vector3.up*0.95f,new Vector3(0.14f,1.05f,0.62f),
       HWhite,parent,false);
   shield.transform.localRotation=Quaternion.Euler(0f,yaw,0f);
   var seat=HSph("ScooterSeat",p-axis*0.3f+Vector3.up*1.04f,
       new Vector3(0.98f,0.24f,0.52f),HBlack,parent);
   seat.transform.localRotation=Quaternion.Euler(0f,yaw,0f);
   var topBox=Box("ScooterTopBox",p-axis*0.95f+Vector3.up*1.25f,
       new Vector3(0.62f,0.62f,0.62f),paint,parent,false);
   topBox.transform.localRotation=Quaternion.Euler(0f,yaw,0f);
   HSph("ScooterLight",b2+outv*0.1f+Vector3.up*1.32f,Vector3.one*0.3f,HLit,parent);
   HBeam("ScooterBars",b2+Vector3.up*1.45f-outv*0.34f,
         b2+Vector3.up*1.45f+outv*0.34f,0.06f,HMetalL,parent);
   HBeam("ScooterStand",p+Vector3.up*0.42f,p+outv*0.42f+Vector3.up*0.04f,
         0.06f,HMetal,parent); // side stand down
  }
  // Parked bicycle (17A helper): length along `axis`, basket at +axis.
  void ParkedBike(Transform parent,Vector3 p,Vector3 axis,Vector3 outv,Color paint){
   ParkedModel(parent,"ParkedBicycle",new Vector3(p.x,0.16f,p.z),axis); return;
   Vector3 a=p-axis*0.85f+Vector3.up*0.42f, b2=p+axis*0.85f+Vector3.up*0.42f;
   foreach(var wp in new[]{a,b2}){
    var wheel=HCyl("BikeWheel",wp,0.84f,0.07f,HBlack,parent);
    wheel.transform.localRotation=Quaternion.FromToRotation(Vector3.up,outv);
    var hub=HCyl("BikeHub",wp+outv*0.06f,0.2f,0.05f,HMetalL,parent);
    hub.transform.localRotation=wheel.transform.localRotation; }
   HBeam("BikeFrame",a+Vector3.up*0.05f,p+Vector3.up*0.95f,0.07f,paint,parent);
   HBeam("BikeFrame",b2+Vector3.up*0.05f,p+Vector3.up*0.95f,0.07f,paint,parent);
   HBeam("BikeFrame",p-axis*0.35f+Vector3.up*0.98f,b2+Vector3.up*0.5f,0.06f,paint,parent);
   var seatB=Box("BikeSeat",p-axis*0.35f+Vector3.up*1.05f,
       new Vector3(0.42f,0.09f,0.3f),HWoodD,parent,false);
   seatB.transform.localRotation=Quaternion.Euler(0f,
       Mathf.Atan2(axis.x,axis.z)*Mathf.Rad2Deg-90f,0f);
   Box("BikeBasket",b2+Vector3.up*0.62f,new Vector3(0.55f,0.45f,0.55f),HWood,parent,false);
   HBeam("BikeBars",b2+Vector3.up*0.55f-outv*0.3f,b2+Vector3.up*0.55f+outv*0.3f,
         0.06f,HMetalL,parent);
  }
  // Tea-cart dressing shared by hero/district: glowing serving openings on
  // both long sides (mirroring-safe), counter ledges, wheels, stripe.
  void TeaCartDetails(Transform parent,Vector3 tc){
   foreach(float sd in new[]{-1f,1f}){
    Box("TeaOpening",tc+new Vector3(sd*0.7f,1.25f,0f),new Vector3(0.08f,0.95f,1.7f),ShopGlowC,parent,false);
    Box("TeaCounter",tc+new Vector3(sd*0.88f,0.72f,0f),new Vector3(0.4f,0.1f,2.0f),HWood,parent,false);
    var wheel=HCyl("TeaWheel",tc+new Vector3(0f,0.42f,sd*1.05f),0.84f,0.1f,HBlack,parent);
    wheel.transform.localRotation=Quaternion.Euler(90f,0f,0f); }
   Box("TeaStripe",tc+Vector3.up*1.78f,new Vector3(1.42f,0.18f,2.37f),HWhite,parent,false);
   for(int i=0;i<3;i++) HCyl("TeaGlass",tc+new Vector3(0.88f,0.9f,-0.6f+i*0.6f),0.16f,0.11f,HLit,parent);
  }
  // Phase 26 handcart (عربية يد): was a flat plank + 3 goods spheres on
  // disc wheels. Now slatted plank bed, post-and-rail sides/ends, spoked
  // wheels with hub/axle/mudguard arcs, pull handles with grips, support
  // legs, crates + produce piles + rolled tarp. Axis-aligned fwd only
  // (every call site is); palette colours, one collider (the bed).
  void HandCart(Transform parent,Vector3 centre,Vector3 fwd,int goodsOff){
   var side=new Vector3(fwd.z,0f,-fwd.x);
   bool zLen=Mathf.Abs(fwd.z)>0.5f;
   Vector3 P(float x,float y,float z)=>centre+side*x+Vector3.up*y+fwd*z;
   GameObject B(string n,float x,float y,float z,float sx,float sy,float sz,
                Color col,bool hit=false)=>
    Box(n,P(x,y,z),zLen?new Vector3(sx,sy,sz):new Vector3(sz,sy,sx),
        col,parent,hit);
   ContactShadow(parent,centre,3.6f,0.02f);
   for(int i=0;i<5;i++) // slatted bed planks, alternating wood tones
    B("CartPlank",-0.76f+i*0.38f,0.98f,0f,0.34f,0.12f,3.0f,
      i%2==0?HWood:new Color(.62f,.47f,.30f),i==2);
   foreach(float sd in new[]{-1f,1f}){
    B("CartFrame",sd*0.88f,0.86f,0f,0.12f,0.16f,3.0f,HWoodD); // side frame
    for(int post=0;post<4;post++)
     B("CartPost",sd*0.90f,1.32f,-1.35f+post*0.9f,0.09f,0.72f,0.09f,HWoodD);
    B("CartRail",sd*0.90f,1.62f,0f,0.08f,0.09f,2.9f,HWood);   // top rail
    B("CartRail",sd*0.90f,1.30f,0f,0.07f,0.08f,2.9f,HWoodD);  // mid rail
    // spoked wheel: tyre disc, hub, 6 spokes, mudguard arc segments
    var wc=P(sd*1.02f,0.55f,-0.15f);
    // p41 open spoked wheel: solid black disc read as a propeller in p40
    for(int seg3=0;seg3<10;seg3++){ float a0=seg3*Mathf.PI/5f,a1=(seg3+1)*Mathf.PI/5f;
     HBeam("CartWheel",wc+side*sd*0.04f+fwd*(Mathf.Cos(a0)*0.53f)+Vector3.up*(Mathf.Sin(a0)*0.53f),
       wc+side*sd*0.04f+fwd*(Mathf.Cos(a1)*0.53f)+Vector3.up*(Mathf.Sin(a1)*0.53f),
       0.09f,HBlack,parent); }
    var hub=HCyl("CartHub",wc+side*sd*0.06f,0.30f,0.09f,HMetalL,parent);
    hub.transform.localRotation=Quaternion.FromToRotation(Vector3.up,side);
    for(int sp=0;sp<6;sp++){ float a=sp*Mathf.PI/3f;
     HBeam("CartSpoke",wc+side*sd*0.08f,
       wc+side*sd*0.08f+fwd*(Mathf.Cos(a)*0.50f)+Vector3.up*(Mathf.Sin(a)*0.50f),
       0.055f,HMetalL,parent); }
    for(int seg2=0;seg2<3;seg2++){ float a=(seg2-1)*0.62f;
     var guard=B("CartGuard",sd*1.02f,0.55f+Mathf.Cos(a)*0.66f,
                 -0.15f+Mathf.Sin(a)*0.66f,0.20f,0.06f,0.55f,HMetal);
     guard.transform.localRotation=
       Quaternion.AngleAxis(-a*Mathf.Rad2Deg,side); }
    // pull handle + grip + support leg at the handle end
    HBeam("CartHandle",P(sd*0.72f,0.95f,1.45f),P(sd*0.72f,0.42f,2.65f),
          0.09f,HWoodD,parent);
    HBeam("CartGrip",P(sd*0.72f,0.42f,2.65f),P(sd*0.72f,0.36f,2.95f),
          0.11f,HBlack,parent);
    HBeam("CartLeg",P(sd*0.78f,0.90f,1.30f),P(sd*0.78f,0.02f,1.55f),
          0.09f,HWoodD,parent);
   }
   foreach(float ez in new[]{-1.45f,1.45f}){ // end rails
    B("CartEndRail",0f,1.62f,ez,1.85f,0.09f,0.08f,HWood);
    B("CartEndRail",0f,1.30f,ez,1.85f,0.08f,0.07f,HWoodD); }
   HBeam("CartAxle",P(-1.05f,0.55f,-0.15f),P(1.05f,0.55f,-0.15f),
         0.11f,HMetal,parent);
   // load: two crates, produce piles between, rolled tarp + rope
   Crate(parent,P(-0.42f,1.42f,-0.95f),0.78f,HWood);
   Crate(parent,P(0.45f,1.38f,0.85f),0.72f,new Color(.62f,.47f,.30f));
   for(int g=0;g<3;g++)
    HSph("CartGoods",P(g%2==0?-0.35f:0.38f,1.45f,-0.15f+g*0.55f),
         new Vector3(0.95f,0.52f,0.72f),Goods[(goodsOff+g)%Goods.Length],parent);
   var tarp=HCyl("CartTarp",P(0f,1.78f,-1.15f),0.42f,0.75f,
                 DistrictPaint[0][1],parent);
   tarp.transform.localRotation=Quaternion.FromToRotation(Vector3.up,side);
  }
  // Phase 74 bins: the old litter bin was a 7-seg grey cylinder with a
  // black sphere bag on top (blob in every close shot). Slatted steel
  // bin instead: hi-seg body, 10 vertical ribs, rolled rim, dark
  // opening, base ring, white sign plate facing the street, and the
  // bag tucked inside the rim instead of balanced on top.
  void LitterBin(Transform parent,Vector3 p,Vector3 fwd,Color body){
   Phase176Corniche++; // p176 bin fix: p175 corniche bins chunky green drums; slimmer shorter bin/ribs/rim/plate, same colours/geometry
   Vector3 side=new Vector3(fwd.z,0f,-fwd.x);
   CylHi("BinBase",p+Vector3.up*0.06f,0.54f,0.06f,HMetal,parent);
   CylHi("Bin",p+Vector3.up*0.52f,0.58f,0.42f,body,parent);
   for(int i=0;i<10;i++){ float a=i/10f*Mathf.PI*2f;
    Vector3 rp=p+new Vector3(Mathf.Cos(a)*0.305f,0.52f,Mathf.Sin(a)*0.305f);
    var rib=Box("BinRib",rp,new Vector3(0.05f,0.78f,0.05f),
        Color.Lerp(body,HBlack,0.35f),parent,false);
    rib.transform.localRotation=Quaternion.Euler(0f,-a*Mathf.Rad2Deg,0f); }
   CylHi("BinBand",p+Vector3.up*0.27f,0.62f,0.04f,Color.Lerp(body,HWhite,0.25f),parent);
   CylHi("BinRim",p+Vector3.up*0.96f,0.65f,0.05f,HMetal,parent);
   CylHi("BinOpening",p+Vector3.up*1.00f,0.50f,0.02f,new Color(.07f,.07f,.08f),parent);
   HSph("BinBag",p+Vector3.up*0.98f,new Vector3(0.40f,0.19f,0.40f),HBlack,parent);
   var plate=Box("BinPlate",p+fwd*0.315f+Vector3.up*0.65f,
       new Vector3(0.30f,0.23f,0.04f),HWhite,parent,false);
   plate.transform.localRotation=Quaternion.LookRotation(fwd);
   var stripe=Box("BinStripe",p+fwd*0.34f+Vector3.up*0.65f,
       new Vector3(0.21f,0.08f,0.02f),new Color(.85f,.42f,.12f),parent,false);
   stripe.transform.localRotation=Quaternion.LookRotation(fwd);
  }
  // Phase 74 manhole (p88 tones darkened again: p87 closeup/night
  // discs still read as pale plates against the .155 asphalt).
  // Real cover scale (0.70m), cast-iron close to the road.
  void ManholeCover(Transform parent,Vector3 p,float y){
   Phase111Road++; Phase112Road++; CityGenerator.Phase113Road++; CityGenerator.Phase117Road++; // p117 smaller discs: p116 closeup dark ellipses
   CylHi("ManholeRing",p+Vector3.up*y,0.54f,0.004f,new Color(.198f,.201f,.208f),parent);
   CylHi("Manhole",p+Vector3.up*(y+0.003f),0.44f,0.005f,new Color(.215f,.218f,.225f),parent);
   CylHi("ManholeInner",p+Vector3.up*(y+0.006f),0.28f,0.004f,new Color(.206f,.209f,.216f),parent);
   foreach(float sd in new[]{-1f,1f})
    Box("ManholeSlot",p+new Vector3(sd*0.14f,y+0.009f,0f),
        new Vector3(0.13f,0.004f,0.045f),new Color(.192f,.194f,.200f),parent,false); // p112 slot darker
  }
  // Phase 74 trash bag: knotted top + tie so bags stop reading as
  // black bowling balls beside the dumpsters.
  void TrashBag(Transform parent,Vector3 p,float s=1f){
   HSph("TrashBag",p+Vector3.up*0.40f*s,new Vector3(0.82f,0.78f,0.82f)*s,
       new Color(.13f,.13f,.15f),parent);
   HSph("TrashBagKnot",p+Vector3.up*0.82f*s,new Vector3(0.30f,0.34f,0.30f)*s,
       new Color(.16f,.16f,.18f),parent);
   CylHi("TrashBagTie",p+Vector3.up*0.68f*s,0.34f*s,0.05f*s,
       new Color(.55f,.48f,.38f),parent);
  }
  struct HeroSpec { public float x,z,w,d,floorH; public int floors;
   public Color body,trim,paint; public string shopZ,shopX; public Color signZ,signX;
   public bool setback,enclosed;
   // generalized districts: detail 1 = hero block, 0.6 = district blocks;
   // faceX/faceZ = outward face signs (market buildings face the lane);
   // cloth/goods/shut offsets pick a per-block palette subset (materials).
   public int district,faceX,faceZ,clothOff,goodsOff,shutOff,style; public float detail;
   // style 0..3 (phase 14): per-building identity -- balcony pattern/depth,
   // bay strips, pilasters/bands, window size, shop door side, sign/awning/
   // display type. Neighbours no longer repeat the same facade rhythm.
   public bool textZ,textX,closedZ,closedX; }
  static Color PickCloth(HeroSpec s,System.Random rng)=>
   Cloth[s.detail>=1f?rng.Next(Cloth.Length):(s.clothOff+rng.Next(4))%Cloth.Length];
  static Color PickGoods(HeroSpec s,System.Random rng)=>
   Goods[s.detail>=1f?rng.Next(Goods.Length):(s.goodsOff+rng.Next(4))%Goods.Length];
  static Color PickShut(HeroSpec s,System.Random rng)=>
   Shutter[s.detail>=1f?rng.Next(Shutter.Length):(s.shutOff+rng.Next(2))%Shutter.Length];
  void HeroBlock(Transform parent,System.Random rng){
   // Phase 17A: footprints grew inward (outer street walls unchanged) so
   // the alley cross narrows 5.0m -> 3.8m both axes: a real حارة.
   var specs=new[]{
    // NE corner building: the one facing spawn on both streets.
    new HeroSpec{x=15.45f,z=15.45f,w=27.1f,d=27.1f,floors=6,floorH=3.15f,
     body=new Color(.80f,.55f,.31f),trim=HStone,paint=HTeal,
     shopZ="كشري الحارة",shopX="قهوة النيل",signZ=ShopSign[0],
     signX=ShopSign[7],setback=true,enclosed=false,detail=1f,faceX=1,faceZ=1,style=0,textZ=true,textX=true},
    new HeroSpec{x=-14.95f,z=15.2f,w=26.1f,d=26.6f,floors=5,floorH=3.05f,
     body=new Color(.76f,.47f,.32f),trim=new Color(.88f,.80f,.66f),paint=HGreen,
     shopZ="صيدلية الشفا",shopX="مكتبة النور",signZ=ShopSign[7],
     signX=ShopSign[2],setback=false,enclosed=true,detail=1f,faceX=-1,faceZ=1,style=1,textZ=true,textX=true},
    new HeroSpec{x=15.2f,z=-14.7f,w=26.6f,d=25.6f,floors=7,floorH=3.0f,
     body=new Color(.84f,.64f,.37f),trim=HStone,paint=new Color(.55f,.25f,.15f),
     shopZ="فرن بلدي",shopX="عصير قصب",signZ=ShopSign[3],
     signX=ShopSign[4],setback=true,enclosed=false,detail=1f,faceX=1,faceZ=-1,style=2,textZ=true,textX=true},
    new HeroSpec{x=-14.7f,z=-14.95f,w=25.6f,d=26.1f,floors=4,floorH=3.25f,
     body=new Color(.70f,.43f,.27f),trim=HStoneD,paint=HTeal,
     shopZ="بقالة الأمين",shopX="ورشة الأمل",signZ=ShopSign[2],
     signX=new Color(.55f,.57f,.60f),setback=false,enclosed=true,detail=1f,faceX=-1,faceZ=-1,style=3,textZ=true,textX=true,closedX=true}};
   foreach(var s in specs) ReadyBuilding(parent,rng,s);
   HeroSidewalks(parent,rng);
   HeroStreetProps(parent,rng);
   HeroAlley(parent,rng);
  }

  // Every regular block in every district: four individually specced hero
  // buildings (own footprint/floors/body/trim/paint/shops per outward face),
  // generalized sidewalks/curbs/markings, district props and alley. Shop
  // names are drawn without repetition inside the block; six of the eight
  // shops get real Arabic text signs (the other two bordered boards), so
  // TextMesh renderers stay bounded while every shop is signed.
  void DistrictBlock(Transform parent,int district,System.Random rng,int bx,int bz){
   // Phase 17A hawari: alley gaps narrow from 4.0-6.5m to 3.2-5.0m
   // (shaabi tightest, new blocks widest); footprints below grow to keep
   // the outer street wall where it was, so density comes from the block
   // interior, not from setback forecourts.
   float gapMin=district==0?3.2f:district==1?3.6f:district==2?4.0f:4.2f;
   float gapX=gapMin+(float)rng.NextDouble()*0.9f;
   float gapZ=gapMin+(float)rng.NextDouble()*0.9f;
   int clothOff=rng.Next(Cloth.Length), goodsOff=rng.Next(Goods.Length),
       shutOff=rng.Next(Shutter.Length);
   var names=new System.Collections.Generic.List<string>(DistrictShops[district]);
   string NextShop(){ int i=rng.Next(names.Count); string n=names[i]; names.RemoveAt(i); return n; }
   Color NextSign(){ var idx=DistrictSignIdx[district];
    return ShopSign[idx[rng.Next(idx.Length)]]; }
   int shopIdx=0; // 6 of 8 shops get Arabic text, 2 get bordered boards
   for(int i=0;i<2;i++) for(int j=0;j<2;j++){
    int sx=i==0?-1:1, sz=j==0?-1:1;
    // outer wall at 28.55-29.0 (as before); width absorbs the narrower gap
    float w=28.55f+(float)rng.NextDouble()*0.45f-gapX/2f;
    float d=28.55f+(float)rng.NextDouble()*0.45f-gapZ/2f;
    int floors=district==3?5+rng.Next(0,5):district==2?4+rng.Next(0,4)
              :district==1?4+rng.Next(0,3):4+rng.Next(0,4);
    bool textZ=shopIdx++%4!=3, textX=shopIdx++%4!=3;
    double closedP=district==0?0.12:district==1?0.06:district==2?0.08:0.05;
    var s=new HeroSpec{
     x=sx*(gapX/2f+w/2f), z=sz*(gapZ/2f+d/2f), w=w, d=d, floors=floors,
     floorH=district==3?3.1f:2.95f+(float)rng.NextDouble()*0.3f,
     body=DistrictFacade[district][rng.Next(4)],
     trim=DistrictTrim[district][rng.Next(2)],
     paint=DistrictPaint[district][rng.Next(3)],
     shopZ=NextShop(), shopX=NextShop(), signZ=NextSign(), signX=NextSign(),
     setback=rng.NextDouble()<(district==3?0.25:0.4),
     enclosed=district==3||rng.NextDouble()<0.5,
     district=district, detail=0.6f, faceX=sx, faceZ=sz,
     clothOff=clothOff, goodsOff=goodsOff, shutOff=shutOff,
     textZ=textZ, textX=textX,
     closedZ=rng.NextDouble()<closedP, closedX=rng.NextDouble()<closedP,
     style=rng.Next(4)};
    ReadyBuilding(parent,rng,s);
   }
   HeroSidewalks(parent,rng,district,0.6f,true,(bx+bz)%2==0);
   DistrictProps(parent,rng,district,clothOff,goodsOff);
   DistrictAlley(parent,rng,district,gapX,gapZ,clothOff);
  }

  // Face-local box: u along the facade, v out from the wall plane.
  static GameObject FBox(Transform p,Vector3 c,Vector3 n,float u,float y,float v,
                         float su,float sy,float depth,Color col){
   var t=new Vector3(n.z,0f,-n.x);
   var pos=c+t*u+n*v+Vector3.up*y;
   var size=Mathf.Abs(n.z)>0.5f?new Vector3(su,sy,depth):new Vector3(depth,sy,su);
   return Box("Hero",pos,size,col,p,false);
  }
  static void FSign(Transform p,string text,Vector3 c,Vector3 n,float u,float y,float v,float h,
                    float maxWidth=0f){
   var t=new Vector3(n.z,0f,-n.x);
   SignText(p,text,c+t*u+n*v+Vector3.up*y,Mathf.Atan2(n.x,n.z)*Mathf.Rad2Deg+180f,h,maxWidth);
  }


  // Phase 70: ready-made licensed city buildings (Kenney/KayKit/Mint CC0,
  // Egyptian sand/brick/whitewash palettes) replacing procedural building
  // bodies. Layout, footprint, collider, Arabic shop signs, sidewalks,
  // props and alleys are unchanged; only the building visual is the model.
  static readonly string[] CityModels={
   "CityKenney_CommercialF","CityKenney_CommercialG","CityKenney_CommercialI",
   "CityKenney_CommercialJ","CityKenney_CommercialK","CityKenney_CommercialL",
   "CityKenney_CommercialM","CityKenney_CommercialN",
   "CityKenney_CommercialA","CityKenney_CommercialB","CityKenney_CommercialC",
   "CityKenney_ModularTowerA","CityKenney_ModularTowerC","CityKenney_ModularTowerD",
   "CityKenney_ModularHouseC"}; // phase71: salmon atlas strips recoloured to Egyptian palettes
  static readonly System.Collections.Generic.Dictionary<string,Material> CityPalettes=
    new System.Collections.Generic.Dictionary<string,Material>();
  void ReadyBuilding(Transform parent,System.Random rng,HeroSpec s){
   string model=CityModels[rng.Next(CityModels.Length)];
   var prefab=Resources.Load<GameObject>("Models/City/"+model)
     ??Resources.Load<GameObject>("Models/"+model);
   if(!prefab){ HeroBuilding(parent,rng,s); return; }
   float h=s.floors*s.floorH;
   int nx=s.faceX!=0?s.faceX:(s.x>0?1:-1), nz=s.faceZ!=0?s.faceZ:(s.z>0?1:-1);
   var holder=new GameObject("CityModel_"+model);
   holder.transform.SetParent(parent,false);
   holder.transform.localPosition=new Vector3(s.x,0f,s.z);
   // Front facade faces one of the two streets at the block corner.
   // Converted Kenney FBX fronts face local -Z after the -90 X import
   // rotation below; these yaws turn that front toward the street
   // normal. Phase72 screenshot review: old yaws put the detailed
   // front toward the alley and the blank back to the street; flipped 180.
   bool faceX=s.style%2==0;
   float yaw=faceX?(nx>0?-90f:90f):(nz>0?180f:0f); // p72 front was inward
   holder.transform.localRotation=Quaternion.Euler(0f,yaw,0f);
   var go=Object.Instantiate(prefab,holder.transform); go.name=model;
   if(model.Contains("Dumpster")) DumpsterRecolor(go); // p78
   go.transform.localPosition=Vector3.zero;
   go.transform.localRotation=Quaternion.Euler(-90f,0,0);
   go.transform.localScale=Vector3.one*100f;
   foreach(var col in go.GetComponentsInChildren<Collider>()) Object.Destroy(col);
   // Normalize model bounds to the spec footprint/height. Bounds are
   // world-axis aligned; when yawed 90 degrees holder local X/Z map to
   // world Z/X, so the scale components must swap or w/d distort.
   Bounds b=new Bounds(); bool any=false;
   foreach(var r in go.GetComponentsInChildren<Renderer>(true)){
     if(!any){b=r.bounds;any=true;} else b.Encapsulate(r.bounds); }
   if(any&&b.size.x>0.1f&&b.size.y>0.1f&&b.size.z>0.1f){
     holder.transform.localScale=faceX
       ?new Vector3(s.d/b.size.z,h/b.size.y,s.w/b.size.x)
       :new Vector3(s.w/b.size.x,h/b.size.y,s.d/b.size.z);
     // Re-measure and centre/ground the model on the spec footprint,
     // whatever the FBX origin is.
     Bounds b2=new Bounds(); bool any2=false;
     foreach(var r in go.GetComponentsInChildren<Renderer>(true)){
       if(!any2){b2=r.bounds;any2=true;} else b2.Encapsulate(r.bounds); }
     if(any2){ // b2 is world-space, holder position is chunk-local
       Vector3 want=parent.TransformPoint(new Vector3(s.x,0f,s.z));
       Vector3 delta=new Vector3(want.x-b2.center.x,-b2.min.y,want.z-b2.center.z);
       holder.transform.localPosition+=parent.InverseTransformVector(delta); } }
   // Egyptian palette variant for Kenney atlas buildings. Always swap,
   // including "sand": the FBX-embedded atlas is the original salmon
   // Kenney palette (phase71 pink-tower fix).
   string pal=new[]{"sand","brick","whitewash"}[rng.Next(3)];
   if(model.StartsWith("CityKenney")){
     foreach(var r in go.GetComponentsInChildren<Renderer>(true)){
       if(!r.sharedMaterial) continue;
       string key=r.sharedMaterial.GetInstanceID()+"|"+pal;
       if(!CityPalettes.TryGetValue(key,out var m)){
         m=new Material(r.sharedMaterial);
         var tex=Resources.Load<Texture2D>("Models/City/CityKenney_"+pal)
           ??Resources.Load<Texture2D>("Models/CityKenney_"+pal);
         if(tex){ m.mainTexture=tex;
           if(m.HasProperty("_BaseMap"))m.SetTexture("_BaseMap",tex); }
         CityPalettes[key]=m; }
       r.sharedMaterial=m; } }
   // Invisible collider only (phase71: phase70's visible CityHit box
   // covered the ready-made model with a flat mint/sand slab). Built
   // directly under the chunk with no mesh/renderer so CombineChunk
   // neither merges it visible nor destroys it with the Sources root.
   var hit=new GameObject("CityHit"); hit.transform.SetParent(parent,false);
   hit.transform.localPosition=new Vector3(s.x,h/2f,s.z);
   var hitCol=hit.AddComponent<BoxCollider>();
   hitCol.size=new Vector3(s.w*0.98f,h,s.d*0.98f);
   var c=new Vector3(s.x,0f,s.z);
   if(s.textZ) FSign(parent,s.shopZ,c,new Vector3(0,0,nz),0f,3.7f,s.d/2f+0.18f,1.05f,s.w*0.72f);
   if(s.textX) FSign(parent,s.shopX,c,new Vector3(nx,0,0),0f,3.7f,s.w/2f+0.18f,1.05f,s.d*0.72f);
   // p81: p80 lineup/hud left building still showed a huge blank peach
   // street wall with only the Arabic sign on it -- ReadySideFace only
   // dressed the non-front face, and several Kenney variants are blank
   // on their signed front too. Dress BOTH street faces; the overlay
   // (shopfront/windows/balconies at half+ offsets) replaces the blank
   // atlas wall with an Egyptian facade either way. Batch geometry
   // merges into the chunk, so no new renderers.
   ReadySideFace(parent,rng,s,faceX);
   ReadySideFace(parent,rng,s,!faceX);
   // p243: the two party faces (-nx/-nz) were still blank atlas walls --
   // the plain green wall and blank facades seen above/ beside the
   // market lane. Dress them as Egyptian back elevations (windows,
   // shutters, AC, pipe, back door), no shopfront, no lane clutter.
   ReadyPartyFace(parent,rng,s,new Vector3(-nx,0f,0f));
   ReadyPartyFace(parent,rng,s,new Vector3(0f,0f,-nz));
  }
  void ReadyPartyFace(Transform parent,System.Random rng,HeroSpec s,Vector3 n){
   Phase243Facades++;
   var c=new Vector3(s.x,0f,s.z);
   bool zFace=Mathf.Abs(n.z)>0.5f;
   float faceLen=zFace?s.w:s.d, half=zFace?s.d/2f:s.w/2f;
   float h=s.floors*s.floorH;
   // ground: back door + barred windows, stone plinth band
   FBox(parent,c,n,0f,0.45f,half+0.05f,faceLen*0.92f,0.9f,0.10f,HStoneD);
   FBox(parent,c,n,-faceLen*0.28f,1.35f,half+0.10f,1.15f,2.55f,0.12f,HWoodD);
   FBox(parent,c,n,-faceLen*0.28f,2.15f,half+0.18f,0.70f,0.60f,0.06f,HGlassL);
   foreach(float bu in new[]{0.02f,0.30f}){
    float u=bu*faceLen;
    FBox(parent,c,n,u,1.85f,half+0.08f,1.30f,1.55f,0.12f,s.trim);
    FBox(parent,c,n,u,1.85f,half+0.15f,1.02f,1.28f,0.09f,HGlass);
    for(int bar=0;bar<4;bar++)
     FBox(parent,c,n,u-0.36f+bar*0.24f,1.85f,half+0.21f,0.05f,1.28f,0.05f,HMetal);
   }
   // upper floors: three shuttered bays + floor band, AC on some bays
   for(int f=1;f<s.floors;f++){
    float y=0.65f+f*s.floorH;
    if(y>h-0.8f) break;
    FBox(parent,c,n,0f,y-1.02f,half+0.05f,faceLen*0.86f,0.13f,0.10f,s.trim);
    foreach(float bu in new[]{-0.32f,0f,0.32f}){
     float u=bu*faceLen;
     FBox(parent,c,n,u,y,half+0.08f,1.60f,1.95f,0.13f,s.trim);
     FBox(parent,c,n,u,y,half+0.16f,1.28f,1.68f,0.10f,
         (f+(bu>0?1:0))%3==0?HLit:HGlass);
     FBox(parent,c,n,u,y,half+0.23f,0.08f,1.68f,0.07f,HMetal);
     Color shut=PickShut(s,rng);
     FBox(parent,c,n,u-0.95f,y,half+0.13f,0.48f,1.82f,0.10f,shut);
     if((f+(bu<0?1:0))%2==0)
      FBox(parent,c,n,u+0.95f,y,half+0.13f,0.48f,1.82f,0.10f,shut);
     if(rng.NextDouble()<0.45){
      FBox(parent,c,n,u+1.10f,y-0.72f,half+0.32f,0.88f,0.64f,0.52f,HMetalL);
      FBox(parent,c,n,u+1.10f,y-0.72f,half+0.60f,0.64f,0.42f,0.05f,HMetal);
     }
    }
   }
   // soil pipe + cable break the remaining flat wall
   var t=new Vector3(n.z,0f,-n.x);
   var pipeBase=c+t*(faceLen*0.43f)+n*(half+0.26f);
   HCyl("ReadyPartyPipe",pipeBase+Vector3.up*(h/2f),0.20f,h/2f,HMetal,parent);
   HBeam("ReadyPartyCable",pipeBase+Vector3.up*(h-0.7f),
       c-t*(faceLen*0.36f)+n*(half+0.50f)+Vector3.up*(h-2.1f),0.045f,HBlack,parent);
  }
  // Phase 72: Kenney commercial models are detailed on their front but
  // almost blank on the side street face (phase71 left building). Dress
  // that second street face as an Egyptian side elevation: shopfront
  // glazing/door under the Arabic sign, shuttered windows, balconies,
  // AC units and laundry. Existing quantized colours only; all batch
  // geometry merges into the chunk, so no new renderers/materials.
  void ReadySideFace(Transform parent,System.Random rng,HeroSpec s,bool frontIsX){
   int nx=s.faceX!=0?s.faceX:(s.x>0?1:-1), nz=s.faceZ!=0?s.faceZ:(s.z>0?1:-1);
   var c=new Vector3(s.x,0f,s.z);
   var n=frontIsX?new Vector3(0f,0f,nz):new Vector3(nx,0f,0f);
   float faceLen=frontIsX?s.w:s.d, half=frontIsX?s.d/2f:s.w/2f;
   float h=s.floors*s.floorH;
   // ground-floor shopfront: stone frame, dark glazing, mullions, door
   FBox(parent,c,n,0f,1.65f,half+0.07f,faceLen*0.72f,3.1f,0.14f,s.trim);
   FBox(parent,c,n,-faceLen*0.10f,1.55f,half+0.16f,faceLen*0.48f,2.55f,0.10f,HGlass);
   for(int i=0;i<5;i++)
    FBox(parent,c,n,-faceLen*0.31f+i*faceLen*0.105f,1.55f,half+0.23f,0.09f,2.55f,0.08f,HMetal);
   FBox(parent,c,n,faceLen*0.27f,1.45f,half+0.18f,1.25f,2.85f,0.12f,HWoodD);
   FBox(parent,c,n,faceLen*0.27f,2.35f,half+0.26f,0.82f,0.72f,0.06f,HGlassL);
   // Phase73: striped supported awning over the side shop. Phase72's single
   // saturated slab floated (no poles/valance, and the x-face slope sign was
   // wrong on one side, tipping the front edge UP). Sun-faded stripes,
   // scalloped valance, front poles with feet and diagonal wall rods.
   float aw=faceLen*0.62f, au=-faceLen*0.08f;
   Color awnC=Color.Lerp(PickCloth(s,rng),HWhite,0.34f);
   var at=new Vector3(n.z,0f,-n.x);
   for(int i=0;i<4;i++){
    float u=au-aw/2f+(i+0.5f)*(aw/4f);
    var strip=FBox(parent,c,n,u,3.32f,half+0.92f,aw/4f+0.03f,0.10f,1.7f,
        i%2==0?awnC:HWhite);
    strip.transform.localRotation=Quaternion.Euler(
        Mathf.Abs(n.z)>0.5f?n.z*16f:0f,0f,Mathf.Abs(n.x)>0.5f?-n.x*16f:0f);
    FBox(parent,c,n,u,2.94f,half+1.74f,aw/4f*0.84f,0.38f,0.07f,
        i%2==0?HWhite:awnC); // valance scallop
   }
   HBeam("SideAwningRoll",c+at*(au-aw/2f)+n*(half+1.76f)+Vector3.up*3.10f,
       c+at*(au+aw/2f)+n*(half+1.76f)+Vector3.up*3.10f,0.12f,awnC,parent);
   foreach(float sd in new[]{-1f,1f}){
    var pp=c+at*(au+sd*(aw/2f-0.25f))+n*(half+1.66f);
    HBeam("SideAwningPole",pp+Vector3.up*0.28f,pp+Vector3.up*3.02f,0.12f,HMetal,parent);
    HCyl("SideAwningFoot",pp+Vector3.up*0.32f,0.42f,0.05f,HMetal,parent);
    HBeam("SideAwningRod",c+at*(au+sd*(aw/2f-0.25f))+n*(half+0.22f)+Vector3.up*2.15f,
        pp+Vector3.up*2.95f,0.06f,HMetal,parent);
   }
   // pavement display under the awning: step, crates, goods (grounded shop)
   FBox(parent,c,n,au,0.16f,half+0.85f,aw*0.8f,0.32f,1.5f,HStone);
   for(int i=0;i<3;i++){ float u=au-aw*0.30f+i*aw*0.30f;
    FBox(parent,c,n,u,0.62f,half+1.18f,1.2f,0.68f,0.95f,HWood);
    FBox(parent,c,n,u,0.99f,half+1.18f,1.24f,0.07f,0.22f,HWoodD);
    HSph("SideDisplayGoods",c+at*u+n*(half+1.18f)+Vector3.up*1.16f,
        new Vector3(1.1f,0.5f,0.85f),PickGoods(s,rng),parent);
   }
   // upper floors: three bays, shutters in mixed states, sill + lintel
   for(int f=1;f<s.floors;f++){
    float y=0.65f+f*s.floorH;
    if(y>h-0.8f) break;
    FBox(parent,c,n,0f,y-1.02f,half+0.05f,faceLen*0.86f,0.13f,0.10f,s.trim);
    foreach(float bu in new[]{-0.32f,0f,0.32f}){
     float u=bu*faceLen;
     FBox(parent,c,n,u,y,half+0.08f,1.72f,2.05f,0.13f,s.trim);
     FBox(parent,c,n,u,y,half+0.16f,1.38f,1.78f,0.10f,
         (f+(bu>0?1:0))%3==0?HLit:HGlass);
     FBox(parent,c,n,u,y,half+0.23f,0.08f,1.78f,0.07f,HMetal);
     FBox(parent,c,n,u,y+0.12f,half+0.23f,1.38f,0.08f,0.07f,HMetal);
     Color shut=PickShut(s,rng);
     FBox(parent,c,n,u-1.02f,y,half+0.13f,0.52f,1.92f,0.10f,shut);
     if((f+(bu<0?1:0))%2==0)
      FBox(parent,c,n,u+1.02f,y,half+0.13f,0.52f,1.92f,0.10f,shut);
     if(f%2==0&&bu==0f){ // balcony on the middle bay every other floor
      FBox(parent,c,n,u,y-1.12f,half+0.62f,2.65f,0.16f,1.25f,s.trim);
      FBox(parent,c,n,u,y-0.55f,half+1.22f,2.65f,0.09f,0.09f,HMetal);
      for(int rb=0;rb<7;rb++)
       FBox(parent,c,n,u-1.14f+rb*0.38f,y-0.82f,half+1.22f,0.06f,0.62f,0.06f,HMetal);
      if(rng.NextDouble()<0.75)
       FBox(parent,c,n,u-0.55f,y-0.28f,half+1.28f,0.72f,0.78f,0.05f,PickCloth(s,rng));
     } else if(rng.NextDouble()<0.55){ // wall AC with fan grille
      FBox(parent,c,n,u+1.18f,y-0.72f,half+0.34f,0.92f,0.68f,0.55f,HMetalL);
      FBox(parent,c,n,u+1.18f,y-0.72f,half+0.64f,0.68f,0.46f,0.05f,HMetal);
     }
    }
   }
   // soil pipe + cable drop break up the remaining flat wall
   float pipeU=faceLen*0.43f;
   var t=new Vector3(n.z,0f,-n.x);
   var pipeBase=c+t*pipeU+n*(half+0.28f);
   HCyl("ReadySidePipe",pipeBase+Vector3.up*(h/2f),0.22f,h/2f,HMetal,parent);
   HBeam("ReadySideCable",pipeBase+Vector3.up*(h-0.7f),
       c-t*(faceLen*0.38f)+n*(half+0.55f)+Vector3.up*(h-2.0f),0.045f,HBlack,parent);
  }
  // Phase 71: ready-made CC0 city props (Kenney/KayKit, reconverted in
  // ArtSource/convert_city_props.py). Normalized to a target height and
  // grounded/centred on the sidewalk spot; CombineChunk merges them.
  void CityProp(Transform parent,string model,Vector3 pos,float yaw,float targetH){
   var prefab=Resources.Load<GameObject>("Models/City/"+model);
   if(!prefab) return;
   var holder=new GameObject("CityProp_"+model);
   holder.transform.SetParent(parent,false);
   holder.transform.localPosition=pos;
   holder.transform.localRotation=Quaternion.Euler(0f,yaw,0f);
   var go=Object.Instantiate(prefab,holder.transform); go.name=model;
   if(model.Contains("Dumpster")) DumpsterRecolor(go); // p78
   if(model.Contains("BoxA")||model.Contains("BoxB")) DumpsterRecolor(go,true); // p78 red/green crate slabs
   go.transform.localPosition=Vector3.zero;
   go.transform.localRotation=Quaternion.Euler(-90f,0,0);
   go.transform.localScale=Vector3.one*100f;
   foreach(var col in go.GetComponentsInChildren<Collider>()) Object.Destroy(col);
   Bounds b=new Bounds(); bool any=false;
   foreach(var r in go.GetComponentsInChildren<Renderer>(true)){
     if(!any){b=r.bounds;any=true;} else b.Encapsulate(r.bounds); }
   if(any&&b.size.y>0.01f){
     float k=targetH/b.size.y; holder.transform.localScale=Vector3.one*k;
     // p78 analytic scaled bounds: re-measuring renderer.bounds right
     // after rescaling the holder proved unreliable (detail landed off
     // the prop); final centre is pos by construction below.
     Bounds b2=new Bounds(pos,b.size*k); bool any2=true;
     { Vector3 want=parent.TransformPoint(pos);
       Vector3 delta=new Vector3((want.x-b.center.x)*k,-b.min.y*k,(want.z-b.center.z)*k);
       holder.transform.localPosition+=parent.InverseTransformVector(delta); }
     bool isCrate=model.Contains("BoxA")||model.Contains("BoxB");
     if(model.Contains("Dumpster")||isCrate){ // p78 lid/ribs/plate/casters, symmetric
      // so yaw/front never matters; palette colours merge, no new draws
      Vector3 c2=pos; // p78b holder was re-centred onto pos after b2 was measured; detail must sit on pos, not the pre-shift centre
      float lx=b2.size.x, lz=b2.size.z, hh2=b2.size.y;
      bool longX=lx>=lz; float L=Mathf.Max(lx,lz), W=Mathf.Min(lx,lz);
      Vector3 LS(float along,float across,float hgt)=>longX
        ?new Vector3(along,hgt,across):new Vector3(across,hgt,along);
      Vector3 LP(float along,float across,float y)=>c2+(longX
        ?new Vector3(along,y,across):new Vector3(across,y,along));
      Box("DumpsterLid",LP(0f,0f,hh2-0.05f),LS(L*0.96f,W*0.94f,0.10f),isCrate?new Color(.42f,.31f,.20f):new Color(.16f,.28f,.21f),parent,false);
      Box("DumpsterLidSeam",LP(0f,0f,hh2+0.005f),LS(L*0.96f,0.07f,0.03f),new Color(.14f,.14f,.15f),parent,false);
      foreach(float sd in new[]{-1f,1f}){
       for(int rb=0;rb<4;rb++) Box("DumpsterRib",
         LP(-L*0.36f+rb*L*0.24f,sd*(W/2f+0.015f),hh2*0.52f),
         LS(0.09f,0.05f,hh2*0.72f),isCrate?new Color(.42f,.31f,.20f):new Color(.16f,.28f,.21f),parent,false);
       Box("DumpsterRail",LP(0f,sd*(W/2f+0.02f),hh2*0.86f),
         LS(L*0.94f,0.06f,0.09f),isCrate?new Color(.58f,.45f,.31f):new Color(.21f,.37f,.28f),parent,false);
       Box("DumpsterPlate",LP(L*0.18f,sd*(W/2f+0.03f),hh2*0.62f),
         LS(0.52f,0.03f,0.34f),new Color(.90f,.88f,.82f),parent,false);
       Box("DumpsterPlateBar",LP(L*0.18f,sd*(W/2f+0.05f),hh2*0.62f),
         LS(0.40f,0.02f,0.08f),new Color(.16f,.28f,.21f),parent,false); }
      foreach(float ax in new[]{-0.38f,0.38f}) foreach(float sd in new[]{-1f,1f})
       Box("DumpsterCaster",LP(ax*L,sd*(W/2f-0.10f),0.09f),
         LS(0.20f,0.16f,0.18f),new Color(.14f,.14f,.15f),parent,false); } }
  }
  void HeroBuilding(Transform parent,System.Random rng,HeroSpec s){
   float h=s.floors*s.floorH;
   int nx=s.faceX!=0?s.faceX:(s.x>0?1:-1), nz=s.faceZ!=0?s.faceZ:(s.z>0?1:-1);
   var c=new Vector3(s.x,0f,s.z);
   int facadeVar=(int)(s.x*3f+s.z*7f)+s.style*2+s.district; // 17A plaster variant
   Box("HeroBuilding",c+Vector3.up*(h/2f),new Vector3(s.w,h,s.d),s.body,parent,true,
       FacadeMat(s.body,facadeVar));
   // corner columns on the three street-visible corners (17A: rounded
   // scaled cylinders replace the quoin boxes -- the corner catches a
   // soft highlight instead of a knife edge, and costs fewer verts);
   // the alley corner keeps its drainpipe.
   foreach(var q in new[]{new Vector2(nx,nz),new Vector2(nx,-nz),new Vector2(-nx,nz)})
    HCyl("CornerColumn",new Vector3(s.x+q.x*(s.w/2f-0.16f),h/2f,s.z+q.y*(s.d/2f-0.16f)),
        0.44f,h/2f,s.trim,parent); // p234 was 0.72 dia proud of wall: walled chase cam in new district
   // dark dirt skirt at the foot (phase 16 contact grounding: the wall/
   // pavement seam was a clean bright line, buildings read pasted on)
   Box("BaseSkirt",c+Vector3.up*0.17f,new Vector3(s.w+0.75f,0.34f,s.d+0.75f),HSoil,parent,false);
   // stone plinth with block joints + painted ground band (typical shaabi base)
   Box("Plinth",c+Vector3.up*0.45f,new Vector3(s.w+0.35f,0.9f,s.d+0.35f),HStoneD,parent,false);
   // rounded plinth ledge rolls on all four faces (17A close-up: the
   // street-level edge the player walks beside stops being a sharp box)
   foreach(float sd in new[]{-1f,1f}){
    HBeam("PlinthRoll",new Vector3(s.x-s.w/2f,0.92f,s.z+sd*(s.d/2f+0.16f)),
         new Vector3(s.x+s.w/2f,0.92f,s.z+sd*(s.d/2f+0.16f)),0.3f,HStoneD,parent);
    HBeam("PlinthRoll",new Vector3(s.x+sd*(s.w/2f+0.16f),0.92f,s.z-s.d/2f),
         new Vector3(s.x+sd*(s.w/2f+0.16f),0.92f,s.z+s.d/2f),0.3f,HStoneD,parent);
   }
   Box("PaintBand",c+Vector3.up*1.15f,new Vector3(s.w+0.18f,0.55f,s.d+0.18f),s.paint,parent,false);
   // 20A ground-floor depth: dark damp course at the foot + shadow line
   // where the painted band meets the wall above it (existing colours).
   Box("DampCourse",c+Vector3.up*0.14f,new Vector3(s.w+0.88f,0.28f,s.d+0.88f),HStreak,parent,false); // proud of skirt/plinth
   Box("BandShadow",c+Vector3.up*1.47f,new Vector3(s.w+0.10f,0.09f,s.d+0.10f),HStreak,parent,false);
   // phase27 wall-base skirting: dark painted band above the pavement
   // (0.28..0.88, 25mm proud of the plinth, still behind door leaves at
   // v=0.24..0.28 so entrances read recessed) + shadow ledge on top.
   // The phase26 facades met the pavement in one pale plinth line.
   Box("BaseSkirting",c+Vector3.up*0.58f,new Vector3(s.w+0.40f,0.60f,s.d+0.40f),
       s.district==3?HMetal:HSoil,parent,false);
   Box("SkirtingLedge",c+Vector3.up*0.91f,new Vector3(s.w+0.46f,0.06f,s.d+0.46f),
       HStreak,parent,false);
   // main cornice: two stepped ledges + dentil row on outward faces
   Box("Cornice",c+Vector3.up*(h+0.10f),new Vector3(s.w+0.55f,0.24f,s.d+0.55f),s.trim,parent,false);
   Box("Cornice",c+Vector3.up*(h+0.34f),new Vector3(s.w+0.95f,0.26f,s.d+0.95f),s.trim,parent,false);
   // 19A cornice depth: dark shadow strip under the ledge + rounded rolls
   // on the two street faces for every district (hero keeps all four)
   Box("CorniceShadow",c+Vector3.up*(h-0.18f),new Vector3(s.w+0.22f,0.22f,s.d+0.22f),HStreak,parent,false);
   foreach(float sd in s.detail>=1f?new[]{-1f,1f}:new[]{(float)nz})
    HBeam("CorniceRoll",new Vector3(s.x-s.w/2f,h+0.47f,s.z+sd*(s.d/2f+0.46f)),
         new Vector3(s.x+s.w/2f,h+0.47f,s.z+sd*(s.d/2f+0.46f)),0.28f,s.trim,parent);
   foreach(float sd in s.detail>=1f?new[]{-1f,1f}:new[]{(float)nx})
    HBeam("CorniceRoll",new Vector3(s.x+sd*(s.w/2f+0.46f),h+0.47f,s.z-s.d/2f),
         new Vector3(s.x+sd*(s.w/2f+0.46f),h+0.47f,s.z+s.d/2f),0.28f,s.trim,parent);
   Roof(parent,s.district,rng,s.x,s.z,s.w,s.d,h+0.45f);
   if(s.setback){ // setback top floor with its own terrace parapet + pergola
    float sw=s.w-7f, sd=s.d-7f, sy=h+0.45f;
    Color setCol=s.detail>=1f?new Color(s.body.r*1.06f,s.body.g*1.06f,s.body.b*1.06f):s.body;
    Box("Setback",new Vector3(s.x-nx*1.5f,sy+1.45f,s.z-nz*1.5f),new Vector3(sw,2.9f,sd),
        setCol,parent,true,FacadeMat(setCol,facadeVar));
    Box("SetbackRoof",new Vector3(s.x-nx*1.5f,sy+3.0f,s.z-nz*1.5f),
        new Vector3(sw+0.7f,0.24f,sd+0.7f),s.trim,parent,false);
    // setback walls get windows on all four sides too (they read from the
    // street and over the alley; blank top-floor boxes were the other tell)
    foreach(var sn in new[]{new Vector3(0f,0f,nz),new Vector3(nx,0f,0f),
                            new Vector3(0f,0f,-nz),new Vector3(-nx,0f,0f)}){
     bool zf=Mathf.Abs(sn.z)>0.5f; float slen=zf?sw:sd;
     var sc=new Vector3(s.x-nx*1.5f,0f,s.z-nz*1.5f)+sn*((zf?sd:sw)/2f);
     foreach(float su in new[]{-slen/4f,slen/4f})
      AlleyWindow(parent,rng,s,sc,sn,su,sy+1.55f,1.3f,1.6f);
    }
    for(int i=0;i<4;i++){ // pergola beams over the terrace corner
     var beam=Box("Pergola",new Vector3(s.x+nx*(s.w/2f-2.2f),sy+2.55f,
        s.z+nz*(s.d/2f-4.4f+i*1.45f)),new Vector3(4.6f,0.14f,0.3f),HWood,parent,false);
     beam.transform.localRotation=Quaternion.Euler(0f,0f,0f); }
    foreach(float px in new[]{-1.9f,1.9f})
     Box("PergolaPost",new Vector3(s.x+nx*(s.w/2f-0.35f),sy+1.25f,s.z+nz*(s.d/2f-2.2f)+px),
         new Vector3(0.2f,2.5f,0.2f),HWoodD,parent,false);
    for(int i=0;i<3;i++) HSph("TerracePlant",new Vector3(s.x+nx*(s.w/2f-1.1f),sy+0.75f,
        s.z+nz*(s.d/2f-5.5f+i*2.6f)),new Vector3(1.15f,0.95f,1.15f),i%2==0?HLeaf:HLeafL,parent);
   }
   // both outward faces fully dressed
   HeroFace(parent,rng,s,new Vector3(0f,0f,nz),s.shopZ,s.signZ,s.textZ,s.closedZ);
   HeroFace(parent,rng,s,new Vector3(nx,0f,0f),s.shopX,s.signX,s.textX,s.closedX);
   // alley / party-wall faces dressed too, every building in every district:
   // no blank walls anywhere (windows/shutters/AC/laundry/pipes/back door).
   HeroFaceAlley(parent,rng,s,new Vector3(0f,0f,-nz));
   HeroFaceAlley(parent,rng,s,new Vector3(-nx,0f,0f));
   // corner bay: stacked corner balconies wrapping the street corner
   float cxp=s.x+nx*(s.w/2f), czp=s.z+nz*(s.d/2f);
   for(int f=1;f<s.floors;f++){
    if(s.style==2&&f%2==0) continue; // style 2: corner balconies alternate floors
    float y=f*s.floorH;
    Box("CornerSlab",new Vector3(cxp+nx*0.55f,y+0.02f,czp+nz*0.55f),
        new Vector3(3.4f,0.26f,3.4f),s.district==3?s.trim:HStone,parent,false);
    if(s.detail>=1f) HSph("CornerSlabRoll",new Vector3(cxp+nx*2.2f,y+0.02f,czp+nz*2.2f),
        new Vector3(0.55f,0.3f,0.55f),s.district==3?s.trim:HStone,parent); // rounded corner
    HeroRail(parent,new Vector3(cxp+nx*2.18f,y,czp+nz*0.55f),new Vector3(nx,0f,0f),3.3f,s.detail);
    HeroRail(parent,new Vector3(cxp+nx*0.55f,y,czp+nz*2.18f),new Vector3(0f,0f,nz),3.3f,s.detail);
    if(rng.NextDouble()<(s.detail>=1f?0.6:s.district==3?0.3:0.35)) HSph("CornerPlant",new Vector3(cxp+nx*1.75f,y+0.55f,czp+nz*1.75f),
        new Vector3(0.85f,0.75f,0.85f),HLeafL,parent);
   }
   // drainpipe down the corner + junction boxes / conduit runs
   HCyl("Drainpipe",new Vector3(cxp+nx*0.28f,h/2f,czp-nz*(s.d*0.30f)),0.24f,h/2f,HMetalL,parent);
   // phase27 pipe shoe: the stack now kicks out over the pavement
   // instead of vanishing into the plinth; collar where it bends.
   HBeam("DrainShoe",new Vector3(cxp+nx*0.28f,0.62f,czp-nz*(s.d*0.30f)),
         new Vector3(cxp+nx*0.88f,0.34f,czp-nz*(s.d*0.30f)),0.20f,HMetal,parent);
   HCyl("DrainCollar",new Vector3(cxp+nx*0.28f,0.78f,czp-nz*(s.d*0.30f)),
        0.32f,0.07f,HMetal,parent);
   Box("MeterBox",new Vector3(cxp+nx*0.20f,1.7f,czp-nz*(s.d*0.18f)),
       new Vector3(0.26f,1.0f,0.85f),HMetalL,parent,false); // p54 light cabinet, was dark slab
   Box("MeterDoor",new Vector3(cxp+nx*0.34f,1.7f,czp-nz*(s.d*0.18f)),
       new Vector3(0.04f,0.82f,0.66f),HMetal,parent,false);
   Box("MeterDial",new Vector3(cxp+nx*0.37f,1.92f,czp-nz*(s.d*0.18f)),
       new Vector3(0.03f,0.28f,0.40f),HGlassL,parent,false);
   Box("MeterStripe",new Vector3(cxp+nx*0.37f,1.28f,czp-nz*(s.d*0.18f)),
       new Vector3(0.03f,0.07f,0.66f),Gold,parent,false);
  }

  // Compact alley window: surround, glass, mullion, sill and شيش shutters in
  // mixed states (closed / open flat / one side shut); new blocks get a
  // roller-shutter box instead. ~6 boxes, palette colours already in the
  // chunk, so no new combined materials. Also used on setback walls.
  void AlleyWindow(Transform parent,System.Random rng,HeroSpec s,Vector3 c,Vector3 n,
                   float u,float y,float w,float hh){
   // 20A layer order: surround face at v=0.09, glass front at 0.075 --
   // glass was proud of the surround and read pasted on the wall.
   FBox(parent,c,n,u,y,0.03f,w+0.36f,hh+0.36f,0.12f,s.trim);          // surround plate
   Phase112Glass++; bool lit=rng.NextDouble()<0.14; // p112 fewer day-lit windows
   FBox(parent,c,n,u,y,0.05f,w,hh,0.05f,                              // glass recessed in reveal
        lit?HLit:(rng.NextDouble()<(s.district==3?0.7:0.5)?HGlassL:HGlass));
   if(s.detail>=1f&&rng.NextDouble()<0.4) // curtain strip (hero only)
    FBox(parent,c,n,u-w*0.27f,y+0.06f,0.085f,w*0.4f,hh*0.84f,0.04f,HCurtain);
   FBox(parent,c,n,u,y,0.10f,0.08f,hh,0.05f,HWoodD);                  // mullion
   FBox(parent,c,n,u,y-hh/2f-0.12f,0.20f,w+0.5f,0.14f,0.38f,s.trim); // sill
   if(s.district==3){ // roller shutter housing, no شيش in new blocks
    if(rng.NextDouble()<0.75)
     FBox(parent,c,n,u,y+hh/2f+0.22f,0.16f,w+0.24f,0.3f,0.24f,HMetalL);
    return;
   }
   Color shut=PickShut(s,rng);
   double state=rng.NextDouble()+(s.district==2?0.18:0.0);
   if(state<0.32){ // closed شيش
    if(s.detail<1f) FBox(parent,c,n,u,y,0.16f,w,hh,0.06f,shut); // one leaf at district detail
    else { foreach(float sd in new[]{-1f,1f})
     FBox(parent,c,n,u+sd*w*0.26f,y,0.16f,w*0.5f,hh,0.06f,shut);
    FBox(parent,c,n,u,y,0.20f,w*0.92f,0.07f,0.04f,HBlack); } // slat line, hero only
   } else { // open flat against the wall (sometimes one leaf left shut)
    foreach(float sd in new[]{-1f,1f}){
     if(state>0.8f&&sd>0){ FBox(parent,c,n,u+sd*w*0.26f,y,0.16f,w*0.5f,hh,0.06f,shut); continue; }
     FBox(parent,c,n,u+sd*(w*0.5f+0.30f),y,0.09f,w*0.44f,hh,0.06f,shut);
    }
   }
  }

  // Alley / party-wall face: the two faces that used to be blank boxes.
  // Floor bands + edge pilasters, a back door with lamp/step/canopy, barred
  // ground windows, meter boxes, shuttered windows on every upper floor,
  // AC units, shallow Juliet rails (a full balcony would meet the opposite
  // building across a 4-6.5m alley), laundry lines, soil/drain pipes with
  // collars and junction boxes, a sagging service cable, exposed-brick
  // patches with weather streaks and a wall satellite dish. District
  // character follows the outward faces: laundry/brick/cables fade out in
  // riverside and vanish in new blocks, which get roller shutters instead.
  // Everything is static batch geometry in colours the chunk already uses,
  // so CombineChunk draw calls and ChunkCuller behaviour are unchanged;
  // protrusion stays under ~1.1m so opposing faces never clash in the alley.
  // Perf trim at detail<1 (hero face untouched): 2 wider window bays instead
  // of 3, single-leaf closed shutters, AC without grille, 1 ground bar, no
  // meter conduit, 3 laundry items, junction box once, 2 cable segments, 1
  // streak per patch. Expected items/face (6 floors): ~170 -> ~110 (-35%),
  // i.e. ~27k fewer batch items city-wide; bands/pilasters/door/pipes/
  // laundry stay, so no wall reads blank.
  void HeroFaceAlley(Transform parent,System.Random rng,HeroSpec s,Vector3 n){
   bool zFace=Mathf.Abs(n.z)>0.5f;
   float len=zFace?s.w:s.d, half=(zFace?s.d:s.w)/2f;
   var c=new Vector3(s.x,0f,s.z)+n*half;
   var t=new Vector3(n.z,0f,-n.x);
   float h=s.floors*s.floorH;
   bool hero=s.detail>=1f;
   for(int f=1;f<s.floors;f++)
    FBox(parent,c,n,0f,f*s.floorH-0.12f,0.09f,len,0.26f,0.2f,s.trim);
   CityGenerator.Phase123Alley++; // p123 dado band: p122 lower alley walls blank beige planes
   FBox(parent,c,n,0f,0.42f,0.045f,len-0.6f,0.84f,0.09f,HStoneD);
   FBox(parent,c,n,0f,0.88f,0.07f,len-0.6f,0.10f,0.14f,s.trim);
   foreach(float sd in new[]{-1f,1f}) // edge pilasters frame the face
    FBox(parent,c,n,sd*(len/2f-0.45f),h/2f+0.6f,0.08f,0.7f,h-1.2f,0.18f,
         hero?new Color(s.body.r*0.92f,s.body.g*0.92f,s.body.b*0.92f):s.trim);
   // back door near one corner: frame, leaf, handle, canopy, step, lamp
   float doorSide=rng.NextDouble()<0.5?-1f:1f, doorU=doorSide*(len/2f-2.4f);
   CityGenerator.Phase167Alley++; // p167 back-door detail: narrower leaf + stiles/panels/rail read as door even cropped (second guess for alley post, ruled out by unchanged shot; real post was sign drain stub, see HawariWallDressing). Colours already in chunk
   FBox(parent,c,n,doorU,1.5f,0.08f,1.75f,3.0f,0.2f,HStoneD);
   FBox(parent,c,n,doorU,1.42f,0.17f,1.30f,2.85f,0.14f,HWoodD);
   foreach(float dst in new[]{-0.56f,0.56f})
    FBox(parent,c,n,doorU+dst,1.42f,0.255f,0.14f,2.70f,0.03f,HWood); // door stiles
   foreach(float dpy in new[]{0.78f,1.95f})
    FBox(parent,c,n,doorU,dpy,0.25f,0.82f,0.92f,0.03f,HWood); // recessed-look panels
   FBox(parent,c,n,doorU,1.38f,0.26f,1.16f,0.14f,0.03f,HWood); // mid rail
   FBox(parent,c,n,doorU-doorSide*0.5f,1.42f,0.27f,0.15f,0.15f,0.09f,Gold);
   FBox(parent,c,n,doorU,3.22f,0.6f,2.4f,0.14f,1.2f,s.trim);          // canopy
   FBox(parent,c,n,doorU,0.12f,0.55f,2.1f,0.24f,1.1f,HStone);         // step
   var adl=c+t*(doorU+doorSide*1.3f)+n*0.38f+Vector3.up*2.85f;
   HSph("AlleyDoorLamp",adl,Vector3.one*0.4f,HLit,parent); LanternCage(parent,adl,0.20f);
   // p54 meter cabinet beside the door: p53 alley shot identified the
   // plain HMetal slab (conduit into its top, west wall in shade) as a
   // floating black/grey box. Light cabinet paint, framed door leaf,
   // dial glass, vents, handle, cap and a slimmer conduit now read as
   // an electricity meter box at riding distance, palette colours only.
   float mu=doorU-doorSide*1.55f;
   FBox(parent,c,n,mu,1.65f,0.15f,0.85f,1.05f,0.22f,HMetalL);       // cabinet
   FBox(parent,c,n,mu,2.22f,0.17f,0.95f,0.09f,0.30f,HStoneD);       // rain cap
   FBox(parent,c,n,mu,1.65f,0.27f,0.68f,0.88f,0.03f,HMetal);        // door leaf
   FBox(parent,c,n,mu,1.92f,0.29f,0.44f,0.30f,0.02f,HGlassL);       // dial glass
   FBox(parent,c,n,mu,1.92f,0.30f,0.30f,0.05f,0.02f,HWhite);        // dial face strip
   foreach(float vy in new[]{1.42f,1.30f,1.18f})
    FBox(parent,c,n,mu-0.12f,vy,0.29f,0.40f,0.045f,0.02f,HBlack);   // vents
   FBox(parent,c,n,mu+0.26f,1.62f,0.30f,0.06f,0.22f,0.04f,Gold);    // handle
   FBox(parent,c,n,mu,1.08f,0.29f,0.68f,0.07f,0.02f,Gold);          // warning stripe
   FBox(parent,c,n,mu,2.85f,0.12f,0.08f,1.25f,0.08f,HMetalL); // conduit (p55: all districts)
   // p55 cable run + junction box + house number plate + doorbell:
   // phase54-alley cabinet still floated on a bare wall
   FBox(parent,c,n,mu+doorSide*0.45f,2.62f,0.10f,0.85f,0.07f,0.07f,HBlack);
   FBox(parent,c,n,mu+doorSide*0.92f,2.42f,0.13f,0.30f,0.42f,0.16f,HMetalL);
   FBox(parent,c,n,doorU+doorSide*1.08f,2.25f,0.10f,0.36f,0.26f,0.05f,HWhite);
   FBox(parent,c,n,doorU+doorSide*1.08f,2.25f,0.13f,0.24f,0.07f,0.02f,HBlack);
   FBox(parent,c,n,doorU+doorSide*1.08f,1.55f,0.12f,0.10f,0.16f,0.06f,Gold);
   // barred ground-floor windows (kitchen/bathroom size)
   foreach(float gu in new[]{-len/4f,len/4f}){
    FBox(parent,c,n,gu,1.85f,0.06f,1.5f,1.35f,0.14f,s.trim);
    FBox(parent,c,n,gu,1.85f,0.11f,1.25f,1.1f,0.07f,HGlassL);
    CityGenerator.Phase122Alley++; // p122 barred-window curtain: p121 foreground flat dark slab
    FBox(parent,c,n,gu-0.29f,1.85f,0.155f,0.56f,1.04f,0.035f,HCurtain);
    foreach(float cf in new[]{-0.45f,-0.29f,-0.13f})
     FBox(parent,c,n,gu+cf,1.85f,0.175f,0.035f,1.04f,0.02f,HStreak);
    foreach(float bar in hero?new[]{-0.32f,0.32f}:new[]{0f}) // 1 bar at district detail
     FBox(parent,c,n,gu+bar,1.85f,0.2f,0.07f,1.1f,0.05f,HMetal);
    FBox(parent,c,n,gu,1.85f,0.2f,1.25f,0.06f,0.05f,HMetal); // horizontal grille rail
    FBox(parent,c,n,gu,1.1f,0.2f,1.7f,0.13f,0.36f,s.trim);
   }
   // upper floors: shuttered windows + AC + Juliet rails + flower boxes.
   // District detail runs 2 wider bays instead of 3 (windows 15 -> 10 on a
   // 6-floor face, the single biggest alley saving); hero keeps 3.
   int bays=hero?3:2; float bayW=len/bays;
   double acP=hero?0.5:s.district==3?0.5:s.district==2?0.35:0.3;
   double julietP=hero?0.4:s.district==3?0.10:0.16;
   for(int f=1;f<s.floors;f++){
    float y0=f*s.floorH;
    for(int b=0;b<bays;b++){
     float u=-len/2f+(b+0.5f)*bayW;
     AlleyWindow(parent,rng,s,c,n,u,y0+1.72f,hero?1.6f:1.8f,1.9f);
     bool acRoll=rng.NextDouble()<acP; // roll always: rng stream must not shift the whole city
     if(f==1&&acRoll&&!hero) rng.NextDouble(); // drip roll the skipped unit would have consumed
     if(f>1&&acRoll){ // AC unit (+ grille on hero); p78 none at sign/blade height
      float au=u+(hero?bayW*0.30f:2.15f);
      FBox(parent,c,n,au,y0+0.78f,0.4f,1.15f,0.82f,0.58f,HWhite);
      if(hero||y0<9f) FBox(parent,c,n,au,y0+0.78f,0.71f,0.95f,0.62f,0.05f,HMetalL);
      if(y0<9f){ // 19A fan disc on street-visible floors (all detail levels)
       var fan=HCyl("ACFan",c+t*au+n*0.76f+Vector3.up*(y0+0.78f),0.55f,0.035f,HMetal,parent);
       fan.transform.localRotation=Quaternion.FromToRotation(Vector3.up,n); }
      // 17A drip detail: condensate streak down the wall + dark puddle
      // on the alley floor below (the classic hawari AC drip), drip pipe
      // on the hero block. Existing colours, ~2 items per AC.
      if(hero||rng.NextDouble()<0.65){
       FBox(parent,c,n,au+0.4f,y0-0.35f,0.05f,0.22f,1.5f,0.04f,HStreak);
       if(hero) FBox(parent,c,n,au+0.45f,y0+0.05f,0.3f,0.09f,0.75f,0.09f,HMetalL);
       HCyl("DripPuddle",c+t*(au+0.4f)+n*0.62f+Vector3.up*0.086f,0.95f,0.004f,
            new Color(.10f,.10f,.11f),parent);
      }
     }
     if(rng.NextDouble()<julietP){ // shallow Juliet rail under the window
      FBox(parent,c,n,u,y0+1.18f,0.58f,2.3f,0.1f,0.1f,HMetal);
      foreach(float sd in new[]{-1f,1f})
       FBox(parent,c,n,u+sd*1.08f,y0+0.82f,0.58f,0.09f,0.72f,0.09f,HMetal);
     }
     if(rng.NextDouble()<(s.district==2?0.3:0.12)){ // flower box on the sill
      FBox(parent,c,n,u,y0+0.72f,0.42f,1.3f,0.32f,0.38f,HBrick);
      HSph("AlleyFlowers",c+t*u+n*0.45f+Vector3.up*(y0+1.02f),
          new Vector3(1.2f,0.42f,0.42f),HLeafL,parent);
     }
    }
   }
   // laundry lines strung along the face (none in new blocks)
   int lines=hero?2:s.district==0?2:s.district==1?(rng.NextDouble()<0.5?2:1)
             :s.district==2?1:0;
   for(int i=0;i<lines&&s.floors>2;i++){
    int f=1+rng.Next(0,s.floors-1);
    float y=f*s.floorH+2.42f;
    HBeam("AlleyLaundryLine",c+t*(-len/3f)+n*0.95f+Vector3.up*y,
          c+t*(len/3f)+n*0.95f+Vector3.up*(y-0.3f),0.04f,HBlack,parent);
    int items=hero?3+rng.Next(0,2):3;
    for(int cl=0;cl<items;cl++){
     float u=-len/3f+(cl+0.5f)*((len*2f/3f)/items);
     // p114 smaller sun-faded garments, varied drop: p113 beige slabs
     // filled the alley frame top. p81: 3 hanging strips with folds.
     Phase114Alley++;
     Color clothC=Color.Lerp(PickCloth(s,rng),HWhite,0.46f); Phase115Laundry++; // p115
     for(int fs=0;fs<3;fs++)
      FBox(parent,c,n,u-0.23f+fs*0.23f,
           y-0.44f-(u+len/3f)/(len*2f/3f)*0.3f-(fs%2)*0.09f,
           0.97f+(fs%2)*0.045f,0.21f,0.72f-(fs%2)*0.16f,0.04f,clothC); // p115b
    }
   }
   // soil/drain pipes: main stack opposite the door + thinner painted pipe
   float pipeU=-doorSide*(len/2f-1.15f);
   HCyl("AlleyPipe",c+t*pipeU+n*0.3f+Vector3.up*(h/2f),0.26f,h/2f,HMetalL,parent);
   for(int f=1;f<s.floors;f+=2){
    FBox(parent,c,n,pipeU,f*s.floorH,0.3f,0.4f,0.16f,0.4f,HMetal);    // collar
    if(hero||f==1){ // junction box: p54 light body + door inset + stripe (was plain dark slab)
     FBox(parent,c,n,pipeU+0.55f,f*s.floorH+0.9f,0.16f,0.55f,0.7f,0.20f,HMetalL);
     FBox(parent,c,n,pipeU+0.55f,f*s.floorH+0.9f,0.27f,0.42f,0.56f,0.03f,HMetal);
     FBox(parent,c,n,pipeU+0.55f,f*s.floorH+0.62f,0.29f,0.42f,0.06f,0.02f,Gold); }
   }
   HBeam("AlleyPipeElbow",c+t*pipeU+n*0.3f+Vector3.up*0.55f,
         c+t*pipeU+n*0.95f+Vector3.up*0.08f,0.22f,HMetalL,parent);
   if(rng.NextDouble()<0.65)
    HCyl("AlleyPipe2",c+t*(doorSide*(len/2f-0.95f))+n*0.24f+Vector3.up*(h/2f),
        0.16f,h/2f,s.paint,parent);
   // sagging service cable along the face (underground in new blocks)
   if(s.district!=3){
    Vector3 prev=c+t*(-len/2f+0.4f)+n*0.38f+Vector3.up*3.55f;
    int segs=hero?3:2;
    for(int seg=1;seg<=segs;seg++){
     float u=-len/2f+0.4f+seg*((len-0.8f)/segs);
     var pt=c+t*u+n*0.38f+Vector3.up*(3.55f-Mathf.Sin(seg/(float)segs*Mathf.PI)*0.35f);
     HBeam("AlleyCable",prev,pt,0.045f,HBlack,parent); prev=pt;
    }
   }
   // exposed-brick patches + weather streaks (shaabi wear)
   // p167 patches flush/thin/smaller/lighter (quality pass while
   // hunting the alley post; real post was the sign drain stub in
   // HawariWallDressing, identified by HBrickD material bisect).
   int patches=hero?2:s.district==0?2:s.district==1?2:s.district==2?1:0;
   for(int i=0;i<patches;i++){
    CityGenerator.Phase167Alley++;
    float u=(float)(rng.NextDouble()-0.5)*(len-8f), y=3.4f+(float)rng.NextDouble()*(h-5.5f);
    FBox(parent,c,n,u,y,0.02f,0.9f+(float)rng.NextDouble()*0.7f,0.55f,0.03f,
         rng.NextDouble()<0.5?HBrick:HBrick); // p167b lighter: HBrickD front face cropped beside camera still read as post
    for(int b2=0;b2<(hero?2:1);b2++)
     FBox(parent,c,n,u,y-0.32f+b2*0.32f,0.08f,1.4f,0.06f,0.05f,HStreak);
   }
   // wall satellite dish on an upper floor
   if(rng.NextDouble()<(hero?0.55:s.district<=1?0.35:0.15)&&s.floors>2){
    float u=(float)(rng.NextDouble()-0.5)*(len-7f), y=(s.floors-1)*s.floorH+1.9f;
    FBox(parent,c,n,u,y-0.55f,0.3f,0.12f,1.1f,0.12f,HMetal);
    var dish=HCyl("AlleyDish",c+t*u+n*0.62f+Vector3.up*y,1.35f,0.09f,HWhite,parent);
    dish.transform.localRotation=Quaternion.Euler(
        Mathf.Abs(n.z)>0.5f?n.z*52f:0f,Mathf.Atan2(n.x,n.z)*Mathf.Rad2Deg,
        Mathf.Abs(n.x)>0.5f?-n.x*52f:0f);
   }
  }
  void HeroFace(Transform parent,System.Random rng,HeroSpec s,Vector3 n,string shop,Color signC,bool textSign=true,bool closed=false){
   bool zFace=Mathf.Abs(n.z)>0.5f;
   float len=zFace?s.w:s.d;                       // facade length
   float half=(zFace?s.d:s.w)/2f;                 // wall plane offset
   var c=new Vector3(s.x,0f,s.z)+n*half;          // point on the wall plane
   float h=s.floors*s.floorH;
   // pilasters between bays + floor bands + dentils under the cornice.
   // Phase 14 style identity: bay rhythm, pilaster presence/width, band
   // treatment and painted bay strips differ building to building.
   float bayDiv=s.detail>=1f?6.5f:s.style==0?8.5f:s.style==1?7.6f:s.style==2?9.2f:8.0f;
   int bays=Mathf.Max(3,Mathf.RoundToInt(len/bayDiv));
   if(s.style==1||s.style==3) for(int i=0;i<=bays;i++){ // styles 0/2 use bay strips, no pilasters
    float u=-len/2f+i*(len/bays);
    FBox(parent,c,n,u,h/2f+0.6f,0.10f,s.style==1?1.15f:0.85f,h-1.2f,0.22f,
         s.detail>=1f?new Color(s.body.r*0.92f,s.body.g*0.92f,s.body.b*0.92f):s.trim);
    if(s.detail>=1f) FBox(parent,c,n,u,1.55f,0.16f,1.05f,0.5f,0.34f,s.trim); // pilaster base
   }
   if(s.style==0||s.style==2) // full-height bay strip behind each stack
    for(int b=0;b<bays;b++)
     FBox(parent,c,n,-len/2f+(b+0.5f)*(len/bays),h/2f+1.4f,0.035f,len/bays*0.60f,h-2.8f,0.07f,
          s.style==2?s.paint:s.trim);
   for(int f=1;f<s.floors;f++){
    if(s.style==2&&f<s.floors-1) continue; // style 2: no floor bands
    FBox(parent,c,n,0f,f*s.floorH-0.12f,0.09f,len,s.style==1?0.38f:0.26f,0.2f,s.trim);
    // 20A shadow line under the band ledge: flat facades get a floor rhythm
    FBox(parent,c,n,0f,f*s.floorH-0.30f,0.05f,len,0.08f,0.1f,HStreak);
    if(s.style==3) FBox(parent,c,n,0f,f*s.floorH-0.42f,0.07f,len,0.12f,0.16f,s.paint);
   }
   float dentil=s.detail>=1f?1.7f:5.8f; // 15A/17A trim (pays for alley dressing)
   for(int i=0;i<Mathf.FloorToInt(len/dentil);i++) // 19A chunkier corbels, same count
    FBox(parent,c,n,-len/2f+0.8f+i*dentil,h-0.34f,0.20f,s.detail>=1f?0.55f:0.95f,0.42f,0.42f,s.trim);
   // exposed-brick patches + weather streaks (shaabi wear; none in new blocks)
   int patches=s.detail>=1f?3:s.district==0?2:s.district==1?2:s.district==2?1:0;
   for(int i=0;i<patches;i++){
    float u=(float)(rng.NextDouble()-0.5)*(len-5f), y=2.2f+(float)rng.NextDouble()*(h-4f);
    CityGenerator.Phase167Alley++; // p167 flush/thin patch, see HeroFaceAlley
    FBox(parent,c,n,u,y,0.02f,1.0f+(float)rng.NextDouble()*0.8f,0.6f,0.03f,
         rng.NextDouble()<0.5?HBrick:HBrick); // p167b lighter/smaller, see HeroFaceAlley
    for(int b=0;b<2;b++) FBox(parent,c,n,u,y-0.3f+b*0.4f,0.09f,1.5f,0.06f,0.05f,HStreak);
   }
   HeroShop(parent,rng,s,c,n,len,shop,signC,textSign,closed);
   // residential entrance beside the shop: recessed door, canopy, steps, lamp
   float doorU=(s.style%2==1?-1f:1f)*(len/2f-2.1f); // entrance side flips by style
   FBox(parent,c,n,doorU,1.55f,0.10f,2.0f,3.1f,0.24f,HStoneD);
   FBox(parent,c,n,doorU,1.45f,0.20f,1.55f,2.9f,0.16f,HWoodD);
   FBox(parent,c,n,doorU,1.45f,0.30f,0.09f,2.9f,0.06f,HMetalL);
   FBox(parent,c,n,doorU+0.55f,1.45f,0.32f,0.16f,0.16f,0.1f,Gold);
   FBox(parent,c,n,doorU,3.35f,0.85f,2.7f,0.16f,1.8f,signC);
   FBox(parent,c,n,doorU,0.14f,0.75f,2.3f,0.28f,1.5f,HStone);
   FBox(parent,c,n,doorU,0.05f,1.35f,2.6f,0.1f,0.9f,HPaveD);
   var dlp=c+new Vector3(n.z,0f,-n.x)*(doorU-1.35f)+n*0.4f+Vector3.up*2.95f;
   HSph("DoorLamp",dlp,Vector3.one*0.42f,HLit,parent); LanternCage(parent,dlp,0.21f);
   // phase24 entrance finish: recessed door panels, intercom, number plate
   foreach(float py in new[]{0.85f,1.95f}) foreach(float px in new[]{-0.38f,0.38f})
    FBox(parent,c,n,doorU+px,py,0.30f,0.58f,0.85f,0.05f,HWood);
   FBox(parent,c,n,doorU+1.18f,1.65f,0.24f,0.30f,0.62f,0.12f,HMetal);
   FBox(parent,c,n,doorU+1.18f,1.82f,0.32f,0.18f,0.18f,0.05f,HGlassL);
   FBox(parent,c,n,doorU-1.18f,2.35f,0.22f,0.52f,0.40f,0.08f,HWhite);
   FBox(parent,c,n,doorU-1.18f,2.35f,0.28f,0.34f,0.24f,0.05f,signC);
   // upper floors: balcony pattern is the building's style signature --
   // 0 checkerboard, 1 stacked columns, 2 full rows on alternate floors,
   // 3 sparse random with Juliet rails mixed in (phase 14 anti-repetition).
   float winW=s.style==0?1.4f:s.style==1?1.55f:s.style==2?1.7f:1.5f;
   float winH=s.style==0?1.85f:s.style==1?1.95f:s.style==2?2.05f:1.9f;
   for(int f=1;f<s.floors;f++){
    float y0=f*s.floorH;
    for(int b=0;b<bays;b++){
     float u=-len/2f+(b+0.5f)*(len/bays);
     bool balcony=s.style==0?(b+f)%2==0||rng.NextDouble()<0.2f
                 :s.style==1?b%2==0
                 :s.style==2?f%2==1
                 :rng.NextDouble()<(s.district==3?0.48:s.district==2?0.36:0.42);
     if(balcony&&s.style==3&&rng.NextDouble()<0.3f){ // Juliet instead of a slab
      HeroWindow(parent,rng,s,c,n,u,y0+1.72f,winW,winH);
      HeroRail(parent,c+new Vector3(n.z,0f,-n.x)*u+n*0.62f+Vector3.up*(y0+0.55f),
               n,winW+0.9f,s.detail,true);
     }
     else if(balcony) HeroBalcony(parent,rng,s,c,n,u,y0,len/bays-0.7f,f);
     else HeroWindow(parent,rng,s,c,n,u,y0+1.72f,winW,winH);
     double acP=s.detail>=1f?0.55:s.district==3?0.45:s.district==2?0.32:0.25;
     if(rng.NextDouble()<acP){ // AC unit + drip pipe under a random bay
      float au=u+(float)(rng.NextDouble()-0.5)*2.4f;
      // p78: first-floor ACs sat at sign height (y0+0.72, front v=0.72)
      // directly over the shop sign text (centre 4.35, front v=0.78) and
      // occluded it in p77-closeup. Push them past the sign span
      // (su/sw as in HeroShop) or drop the unit if no room remains.
      // p78b: shifting to the sign edge still overlapped in projection
      // (corner faces) -- no first-floor AC on a sign face at all; the
      // floors above keep the full AC density.
      if(f==1) au=999f;
      if(au<900f){
      FBox(parent,c,n,au,y0+0.72f,0.42f,1.15f,0.82f,0.6f,HWhite);
      FBox(parent,c,n,au,y0+0.72f,0.74f,0.95f,0.62f,0.05f,HMetalL);
      if(y0<9f){ // 19A fan disc, street-visible floors
       var fan=HCyl("ACFan",c+new Vector3(n.z,0f,-n.x)*au+n*0.79f+Vector3.up*(y0+0.72f),
           0.55f,0.035f,HMetal,parent);
       fan.transform.localRotation=Quaternion.FromToRotation(Vector3.up,n); }
      if(s.detail>=1f){ // hero: drip pipe + wall streak + pavement puddle
       FBox(parent,c,n,au+0.45f,y0+0.1f,0.18f,0.09f,0.7f,0.09f,HMetalL);
       FBox(parent,c,n,au+0.4f,y0-0.4f,0.05f,0.22f,1.4f,0.04f,HStreak);
       HCyl("DripPuddle",c+new Vector3(n.z,0f,-n.x)*(au+0.4f)+n*0.85f+Vector3.up*0.286f,
            0.95f,0.004f,new Color(.10f,.10f,.11f),parent);
      }
      }
     }
    }
   }
  }

  // Recessed window: protruding surround, glass set back in a dark reveal,
  // mullion cross, sill + lintel, curtain, شيش shutters open/closed/half.
  void HeroWindow(Transform parent,System.Random rng,HeroSpec s,Vector3 c,Vector3 n,
                  float u,float y,float w,float hh,bool simple=false){
   // 19A reveal depth: street-visible floors get a real jamb frame
   // (2 side jambs + head, sill closes the bottom) protruding 0.29m with
   // the glass set back at 0.10m; upper floors keep the layered plate
   // stack (surround/reveal/glass borders) at no extra item cost.
   Color frameC=s.detail>=1f?HStone:s.trim;
   // 20A real jambs on hero every floor + district two street floors
   // (was first floor only); glass front v=0.09 behind jamb face 0.29.
   if(!simple&&(s.detail>=1f||y<8.5f)){
    foreach(float sd in new[]{-1f,1f})
     FBox(parent,c,n,u+sd*(w/2f+0.11f),y,0.14f,0.22f,hh+0.42f,0.30f,frameC);
    FBox(parent,c,n,u,y+hh/2f+0.11f,0.14f,w+0.44f,0.22f,0.30f,frameC);
   } else FBox(parent,c,n,u,y,0.04f,w+0.42f,hh+0.42f,0.16f,frameC); // surround plate
   if(!simple) FBox(parent,c,n,u,y,0.07f,w+0.14f,hh+0.14f,0.10f,HBlack); // dark reveal
   Phase112Glass++; bool lit=rng.NextDouble()<0.16; // p112 fewer day-lit windows
   FBox(parent,c,n,u,y,0.06f,w,hh,0.06f,lit?HLit:(rng.NextDouble()<(s.district==3?0.7:0.5)?HGlassL:HGlass)); // glass set back
   if(!simple&&rng.NextDouble()<(s.detail>=1f?0.55:0.12)) // curtain behind the glass
    FBox(parent,c,n,u-w*0.26f,y+0.08f,0.095f,w*0.44f,hh*0.86f,0.04f,HCurtain);
   FBox(parent,c,n,u,y,0.11f,0.09f,hh,0.06f,HWoodD);                  // mullions
   if(!simple) FBox(parent,c,n,u,y+hh*0.18f,0.11f,w,0.09f,0.06f,HWoodD);
   FBox(parent,c,n,u,y-hh/2f-0.16f,0.26f,w+0.55f,0.16f,0.46f,s.detail>=1f?HStone:s.trim); // sill
   if(!simple&&(s.detail>=1f||y<8.5f)) // lintel: hero all floors, district street floors
    FBox(parent,c,n,u,y+hh/2f+0.30f,0.20f,w+0.6f,0.2f,0.34f,s.detail>=1f?HStone:s.trim);
   if(simple) return;
   Color shut=PickShut(s,rng);
   double state=rng.NextDouble()+(s.district==3?0.45:s.district==2?0.18:0.0); // new blocks: shutters mostly open
   if(state<0.34){ // closed شيش with slats
    foreach(float sd in new[]{-1f,1f}){
     FBox(parent,c,n,u+sd*w*0.26f,y,0.18f,w*0.5f,hh,0.07f,shut);
     for(int sl=0;sl<(s.detail>=1f?3:1);sl++)
      FBox(parent,c,n,u+sd*w*0.26f,y-hh*0.3f+sl*hh*0.3f,0.23f,w*0.44f,0.07f,0.04f,HBlack);
    }
   } else if(state<0.78){ // open flat against the wall (one side sometimes shut)
    foreach(float sd in new[]{-1f,1f}){
     if(state>0.62f&&sd>0){ FBox(parent,c,n,u+sd*w*0.26f,y,0.18f,w*0.5f,hh,0.07f,shut); continue; }
     FBox(parent,c,n,u+sd*(w*0.5f+0.34f),y,0.10f,w*0.46f,hh,0.07f,shut);
     if(s.detail>=1f) FBox(parent,c,n,u+sd*(w*0.5f+0.34f),y,0.15f,w*0.36f,0.1f,0.04f,HWoodD);
    }
   }
   if(rng.NextDouble()<(s.district==2?0.4:s.district==3?0.15:0.20)){ // flower box
    FBox(parent,c,n,u,y-hh/2f-0.02f,0.42f,w*0.85f,0.34f,0.4f,HBrick);
    HSph("Flowers",c+new Vector3(n.z,0f,-n.x)*u+n*0.45f+Vector3.up*(y-hh/2f+0.28f),
        new Vector3(w*0.8f,0.45f,0.45f),rng.NextDouble()<0.5?HLeafL:new Color(.85f,.35f,.45f),parent);
   }
  }

  // Balcony: slab on corbels, baluster railing (or enclosed شيش), door-window
  // behind, laundry line, plant, storage. Rail centre passed in world space.
  void HeroRail(Transform parent,Vector3 centre,Vector3 n,float len,float detail=1f,bool simple=false,
                Color? railCol=null){
   var t=new Vector3(n.z,0f,-n.x); Color rc=railCol??HMetal;
   FBox(parent,centre,n,0f,1.02f,0f,len,0.13f,0.13f,rc);   // top rail
   if(simple){ foreach(float sd in new[]{-1f,1f}) // side rail: posts only
     FBox(parent,centre,n,sd*len/2f,0.55f,0f,0.15f,1.1f,0.15f,rc); return; }
   FBox(parent,centre,n,0f,0.16f,0f,len,0.09f,0.09f,rc);   // bottom rail
   if(len>4f) FBox(parent,centre,n,0f,0.60f,0f,len,0.07f,0.07f,rc); // 19A mid rail (fronts)
   int bars=Mathf.Max(3,Mathf.FloorToInt(len/(detail>=1f?0.62f:1.9f))); // 19A denser bars
   for(int i=0;i<=bars;i++)
    FBox(parent,centre,n,-len/2f+i*(len/bars),0.59f,0f,0.07f,0.86f,0.07f,railCol??HMetalL);
   foreach(float sd in new[]{-1f,1f}) // newel posts with ball finials
    FBox(parent,centre,n,sd*len/2f,0.55f,0f,0.15f,1.1f,0.15f,rc);
  }
  void HeroBalcony(Transform parent,System.Random rng,HeroSpec s,Vector3 c,Vector3 n,
                   float u,float y0,float bw,int floor=2){
   if(s.detail<1f) bw=Mathf.Min(bw,6.2f);
   float depth=s.style==0?1.5f:s.style==1?1.65f:s.style==2?1.85f:1.6f;
   Color slab=s.district==3?s.trim:s.style==1?s.paint:s.style==3?s.trim:HStone;
   FBox(parent,c,n,u,y0+0.03f,depth/2f,bw,0.26f,depth,slab); // slab
   // rounded slab front edge (17A): one cylinder roll per balcony
   // (district detail: street-visible floors only, perf gate)
   var bt2=new Vector3(n.z,0f,-n.x);
   if(s.detail>=1f||floor<=3)
    HBeam("BalconyRoll",c+bt2*(u-bw/2f)+n*depth+Vector3.up*(y0+0.03f),
         c+bt2*(u+bw/2f)+n*depth+Vector3.up*(y0+0.03f),0.27f,slab,parent);
   if(s.detail>=1f) foreach(float sd in new[]{-1f,1f}) // hero side rolls too
    HBeam("BalconyRoll",c+bt2*(u+sd*bw/2f)+n*0.1f+Vector3.up*(y0+0.03f),
         c+bt2*(u+sd*bw/2f)+n*depth+Vector3.up*(y0+0.03f),0.27f,slab,parent);
   FBox(parent,c,n,u,y0-0.16f,depth/2f,bw-0.3f,0.14f,depth-0.25f,HStoneD);
   FBox(parent,c,n,u,y0-0.30f,0.06f,bw*0.94f,0.16f,0.1f,HStreak); // fake AO under slab
   // p116: slab underside was a blank beige board filling alley frame
   // tops (phase115/116-alley). Joist strips under the slab read as
   // structure from below.
   for(int js=0;js<4;js++) FBox(parent,c,n,u-bw*0.36f+js*(bw*0.24f),y0-0.24f,depth/2f,0.14f,0.10f,depth-0.2f,HWoodD);
   foreach(float sd in (s.detail>=1f?new[]{-0.38f,0f,0.38f}:new[]{-0.36f,0.36f})){ // corbels
    var t=new Vector3(n.z,0f,-n.x);
    HBeam("Corbel",c+t*(u+sd*bw)+n*0.12f+Vector3.up*(y0-0.95f),
         c+t*(u+sd*bw)+n*(depth-0.25f)+Vector3.up*(y0-0.18f),0.17f,HStoneD,parent);
   }
   // tall balcony door + side window behind the rail
   HeroWindow(parent,rng,s,c,n,u-bw*0.24f,y0+1.55f,1.25f,2.45f);
   HeroWindow(parent,rng,s,c,n,u+bw*0.27f,y0+1.80f,1.15f,1.7f,s.detail<1f);
   var t2=new Vector3(n.z,0f,-n.x);
   if(s.enclosed&&rng.NextDouble()<(s.district==3?0.7:s.style==1?0.65:0.4)){ // enclosed balcony
    Color shut=PickShut(s,rng);
    FBox(parent,c,n,u,y0+0.62f,depth-0.06f,bw,0.95f,0.1f,s.district==3?s.paint:shut);
    // p116: enclosed lower panel was a blank beige slab filling alley
    // frame tops (phase115-alley). Louvre slats + panel divisions break it.
    Phase116Balcony++;
    for(int lv=0;lv<3;lv++) FBox(parent,c,n,u,y0+0.32f+lv*0.30f,depth+0.005f,bw*0.96f,0.07f,0.04f,HWoodD);
    for(int pd=1;pd<4;pd++) FBox(parent,c,n,u-bw/2f+pd*(bw/4f),y0+0.62f,depth+0.005f,0.08f,0.95f,0.04f,HWoodD);
    FBox(parent,c,n,u,y0+1.78f,depth-0.06f,bw,1.3f,0.08f,HGlassL);
    int encMull=s.detail>=1f?4:3;
    for(int i=0;i<encMull;i++) FBox(parent,c,n,u-bw/2f+i*(bw/(encMull-1)),y0+1.78f,depth-0.01f,0.1f,1.3f,0.06f,HWoodD);
    FBox(parent,c,n,u,y0+2.5f,depth/2f,bw+0.25f,0.14f,depth+0.2f,HStoneD); // cap slab
   } else {
    FBox(parent,c,n,u,y0+0.03f,depth+0.02f,bw,0.13f,0.05f,s.paint); // slab edge stripe
    Color? railCol=s.style==2?s.paint:(Color?)null; // painted rails on style 2
    HeroRail(parent,c+t2*u+n*(depth-0.07f)+Vector3.up*(y0+0.16f),n,bw,s.detail,false,railCol);
    foreach(float sd in new[]{-1f,1f}) // side rails back to the wall
     HeroRail(parent,c+t2*(u+sd*bw/2f)+n*(depth/2f)+Vector3.up*(y0+0.16f),t2*sd,depth-0.1f,s.detail,s.detail<1f,railCol);
    // No laundry on the first floor: it hung in front of the shop sign
    // (phase-13 screenshots). Elsewhere varied sizes/heights, sun-faded cloth.
    double laundryP=floor<2?0.0:s.detail>=1f?0.5:s.district==0?0.45:s.district==1?0.35:s.district==2?0.18:0.0;
    if(rng.NextDouble()<laundryP){
     FBox(parent,c,n,u,y0+1.62f,depth+0.05f,bw*0.82f,0.045f,0.045f,HBlack);
     int items=s.detail>=1f?2+rng.Next(0,3):2+rng.Next(0,2);
     for(int i=0;i<items;i++){
      // p115: balcony items were single 1.0x1.1m slabs (the overhead
      // boards p114 still showed). Garment scale, 3 folded strips.
      Phase115Laundry++;
      float iw=0.48f+(float)rng.NextDouble()*0.28f, ih=0.52f+(float)rng.NextDouble()*0.34f;
      float iu=u-bw*0.32f+i*(bw*0.64f/Mathf.Max(1,items-1))+(float)(rng.NextDouble()-0.5)*0.3f;
      Color bc=Color.Lerp(PickCloth(s,rng),HWhite,0.36f);
      for(int fs=0;fs<3;fs++)
       FBox(parent,c,n,iu-iw/3f+fs*(iw/3f),y0+1.62f-(ih-(fs%2)*0.14f)/2f-(fs%2)*0.05f,
            depth+0.07f+(fs%2)*0.03f,iw/3f-0.02f,ih-(fs%2)*0.14f,0.04f,bc);
     }
    }
    if(rng.NextDouble()<(s.district==2?0.55:0.4)) HSph("BalconyPlant",
        c+t2*(u+bw*0.36f)+n*(depth-0.4f)+Vector3.up*(y0+0.55f),
        new Vector3(0.8f,0.7f,0.8f),HLeaf,parent);
    if(rng.NextDouble()<(s.district==3?0.1:0.3)) FBox(parent,c,n,u-bw*0.34f,y0+0.55f,0.55f,0.9f,0.8f,0.7f,
        PickGoods(s,rng)); // storage crate / jerry can
   }
  }

  // Shopfront: recessed lit interior with shelves/goods, columns, bordered
  // Arabic sign + blade sign, sloped striped awning with scalloped valance,
  // display crates, menu board, hanging lanterns, step.
  void HeroShop(Transform parent,System.Random rng,HeroSpec s,Vector3 c,Vector3 n,
                float len,string shop,Color signC,bool textSign=true,bool closed=false){
   float sw=len-6.2f, dir=s.style%2==1?-1f:1f, su=-1.6f*dir; // door bay side by style
   FBox(parent,c,n,su,1.75f,0.12f,sw+0.7f,3.5f,0.26f,s.trim);            // surround
   FBox(parent,c,n,su,1.65f,0.20f,sw,3.1f,0.18f,
        closed?new Color(.55f,.57f,.60f):ShopGlowC); // warm lit interior (15A dusk glow)
   if(closed){
    for(int i=0;i<6;i++) FBox(parent,c,n,su,0.45f+i*0.5f,0.32f,sw,0.09f,0.05f,HMetalL);
    FBox(parent,c,n,su+sw*0.3f,1.1f,0.36f,0.7f,1.4f,0.08f,HMetal);      // wicket door
   } else {
    FBox(parent,c,n,su,2.85f,0.26f,sw*0.94f,0.5f,0.06f,s.style==1?HGlassL:HLit); // top light strip
    FBox(parent,c,n,su,0.55f,0.27f,sw*0.94f,0.55f,0.06f,new Color(.30f,.22f,.16f)); // counter shadow
    for(int sh=0;sh<2;sh++){                                             // shelves + goods
     FBox(parent,c,n,su,1.05f+sh*0.95f,0.30f,sw*0.9f,0.09f,0.3f,HWood);
     float step=s.detail>=1f?1.55f:s.district==1?2.6f:3.4f; // 15A trim, goods silhouette vs glow
     int items=(sh==0||s.detail>=1f||s.district==1)?Mathf.FloorToInt(sw/step):0;
     for(int i=0;i<items;i++)
      FBox(parent,c,n,su-sw*0.42f+i*step,1.38f+sh*0.95f,0.32f,0.72f,0.58f,0.34f,
           PickGoods(s,rng));
    }
    int mull=Mathf.FloorToInt(sw/(s.detail>=1f?2.6f:3.6f));                                  // glass + mullions
    for(int i=0;i<=mull;i++)
     FBox(parent,c,n,su-sw/2f+i*(sw/mull),1.65f,0.46f,0.14f,3.1f,0.1f,HMetalL);
    FBox(parent,c,n,su,3.12f,0.46f,sw,0.16f,0.1f,HMetalL);
    FBox(parent,c,n,su,0.22f,0.46f,sw,0.44f,0.12f,s.paint);             // kick plate
    // open door leaf, angled
    var t=new Vector3(n.z,0f,-n.x);
    var door=FBox(parent,c,n,su+dir*sw*0.38f,1.5f,0.75f,1.35f,2.95f,0.1f,HGlassL);
    door.transform.localRotation=Quaternion.Euler(0f,
        Mathf.Atan2(n.x,n.z)*Mathf.Rad2Deg+dir*38f,0f);
    FBox(parent,c,n,su+dir*sw*0.38f,1.5f,0.82f,0.12f,0.5f,0.08f,Gold);  // handle
    // 19A glass reflection streak + worn threshold mat at the door
    var streak=FBox(parent,c,n,su-dir*sw*0.18f,1.9f,0.50f,0.55f,2.6f,0.04f,HGlassL);
    streak.transform.localRotation=Quaternion.Euler(0f,Mathf.Atan2(n.x,n.z)*Mathf.Rad2Deg,24f);
    FBox(parent,c,n,su+dir*sw*0.38f,0.30f,1.15f,1.7f,0.07f,1.1f,HMetal);
    // phase24 shop depth: shaded side walls, hanging lamps on cords,
    // glass posters + price tags, glossy floor strip, door frame.
    foreach(float sd in new[]{-1f,1f})
     FBox(parent,c,n,su+sd*sw*0.47f,1.65f,0.30f,sw*0.07f,3.0f,0.10f,HStreak);
    for(int i=0;i<3;i++){ float lu=su-sw*0.3f+i*sw*0.3f;
     FBox(parent,c,n,lu,2.92f,0.40f,0.045f,0.42f,0.045f,HBlack);
     HSph("ShopLamp",c+new Vector3(n.z,0f,-n.x)*lu+n*0.42f+Vector3.up*2.62f,
          new Vector3(0.42f,0.34f,0.42f),HLit,parent); }
    foreach(float pu in new[]{-0.30f,0.22f}){
     FBox(parent,c,n,su+pu*sw,1.95f,0.53f,0.95f,1.25f,0.04f,HWhite);
     FBox(parent,c,n,su+pu*sw,2.18f,0.56f,0.78f,0.62f,0.04f,signC);
     FBox(parent,c,n,su+pu*sw,1.62f,0.56f,0.66f,0.30f,0.04f,HLit); }
    FBox(parent,c,n,su,0.16f,0.52f,sw*0.92f,0.16f,0.06f,HGlassL); // floor sheen
    FBox(parent,c,n,su+dir*sw*0.38f,2.98f,0.55f,1.5f,0.14f,0.12f,HWoodD); // door head
   }
   foreach(float sd in new[]{-1f,1f}){                                   // columns + capitals
    FBox(parent,c,n,su+sd*(sw/2f+0.55f),1.8f,0.30f,0.75f,3.6f,0.55f,s.trim);
    FBox(parent,c,n,su+sd*(sw/2f+0.55f),3.68f,0.34f,1.0f,0.3f,0.7f,s.trim);
   }
   // phase27 ground-floor depth (phase26 shopfronts sat flat on the
   // pavement): dark recessed door jambs/head, a worn dark threshold
   // slab over the pavement top (0.28) and a stone step in front of
   // it, plus a rainwater pipe beside the shopfront (opposite the door
   // bay, clear of sign board and corner column) with collar + shoe.
   float doorU2=closed?su+sw*0.30f:su+dir*sw*0.38f;
   if(!closed){
    foreach(float sd in new[]{-1f,1f})
     FBox(parent,c,n,doorU2+sd*0.84f,1.62f,0.40f,0.20f,2.68f,0.55f,HBlack);
    FBox(parent,c,n,doorU2,3.02f,0.40f,1.88f,0.20f,0.55f,HBlack);
   }
   FBox(parent,c,n,doorU2,0.315f,0.80f,2.0f,0.07f,1.0f,HBlack);   // threshold, top 0.35
   FBox(parent,c,n,doorU2,0.295f,1.72f,2.35f,0.03f,0.55f,HStoneD); // step, top 0.31
   var pt2=new Vector3(n.z,0f,-n.x);
   float pipeU=su-dir*(sw/2f+0.95f);
   HCyl("ShopDrainpipe",c+pt2*pipeU+n*0.30f+Vector3.up*1.95f,0.20f,1.65f,HMetal,parent);
   HCyl("ShopDrainCollar",c+pt2*pipeU+n*0.30f+Vector3.up*3.42f,0.28f,0.06f,HMetalL,parent);
   HBeam("ShopDrainShoe",c+pt2*pipeU+n*0.30f+Vector3.up*0.58f,
         c+pt2*pipeU+n*0.82f+Vector3.up*0.33f,0.17f,HMetal,parent);
   // sign board by style: 0 bordered, 1 plain panel, 2 tall inset panel,
   // 3 panel with a white bottom stripe. Text fitted to the board width.
   float signH=s.style==2?1.55f:1.25f, signY=s.style==2?4.5f:4.35f;
   FBox(parent,c,n,su,signY,0.38f,sw+1.6f,signH,0.5f,signC);
   if(s.style==0){ FBox(parent,c,n,su,signY,0.66f,sw+1.25f,0.95f,0.06f,HWhite);
    FBox(parent,c,n,su,signY,0.70f,sw+0.95f,0.72f,0.05f,signC); }
   else if(s.style==2) FBox(parent,c,n,su,signY,0.66f,sw+1.1f,1.15f,0.06f,HWhite);
   else if(s.style==3) FBox(parent,c,n,su,signY-0.48f,0.66f,sw+1.6f,0.28f,0.06f,HWhite);
   FBox(parent,c,n,su,signY+signH/2f+0.09f,0.42f,sw+2.0f,0.18f,0.62f,s.trim); // string course
   var st2=new Vector3(n.z,0f,-n.x); // rounded sign-board top edge (17A)
   HBeam("SignRoll",c+st2*(su-(sw+1.6f)/2f)+n*0.6f+Vector3.up*(signY+signH/2f),
         c+st2*(su+(sw+1.6f)/2f)+n*0.6f+Vector3.up*(signY+signH/2f),0.3f,signC,parent);
   FBox(parent,c,n,su,signY-signH/2f-0.06f,0.66f,sw+1.6f,0.1f,0.08f,HLit);   // lit underline
   FBox(parent,c,n,su,signY-signH/2f-0.20f,0.30f,sw+1.2f,0.14f,0.34f,HStreak); // 20A sign shadow gap
   if(textSign) FSign(parent,shop,c,n,su,signY+(s.style==3?0.14f:0f),0.78f,
                      s.style==2?1.15f:1.0f,sw+0.9f);
   else { // p220: lettering bars read as blank boards in market/street shots; real Arabic shop name on every board
    CityGenerator.Phase220Market++;
    FSign(parent,shop,c,n,su,signY+(s.style==3?0.14f:0f),0.78f,1.0f,sw+1.2f); }
   int signLights=s.detail>=1f?5:s.style==1?0:2;
   for(int i=0;i<signLights;i++) HSph("SignLight",
       c+new Vector3(n.z,0f,-n.x)*(su-sw*0.4f+i*(sw*0.8f/Mathf.Max(1,signLights-1)))+n*0.72f+Vector3.up*3.62f,
       Vector3.one*0.3f,HLit,parent);
   // perpendicular blade sign with border
   var bt=new Vector3(n.z,0f,-n.x);
   var blade=Box("BladeSign",c+bt*(su-dir*(sw/2f+0.4f))+n*1.15f+Vector3.up*3.95f, // p241 smaller/higher, was blank beige board
       Mathf.Abs(n.z)>0.5f?new Vector3(0.18f,1.35f,1.45f):new Vector3(1.45f,1.35f,0.18f),
       s.detail>=1f?ShopSign[rng.Next(ShopSign.Length)]:signC,parent,false);
   foreach(float sd in new[]{-1f,1f}){ // white inset + lettering bars, BOTH
    // blade faces (20A): reads signed from either direction along the
    // street, no TextMesh and no mirrored-text risk.
    Box("BladeInset",c+bt*(su-dir*(sw/2f+0.4f)+sd*0.11f)+n*1.15f+Vector3.up*3.95f,
        Mathf.Abs(n.z)>0.5f?new Vector3(0.05f,1.05f,1.15f):new Vector3(1.15f,1.05f,0.05f),
        new Color(.10f,.20f,.34f),parent,false); // p241 dark inset, no blank board
    foreach(float by in new[]{4.18f,3.82f})
     Box("BladeBar",c+bt*(su-dir*(sw/2f+0.4f)+sd*0.145f)+n*1.15f+Vector3.up*by,
         Mathf.Abs(n.z)>0.5f?new Vector3(0.04f,0.18f,0.85f):new Vector3(0.85f,0.18f,0.04f),
         HWhite,parent,false);
    // phase22 pictogram medallion: blank blade signs read as empty
    // green slabs in phase21-closeup; a bordered disc + inner dot
    // reads as a shop emblem from either direction, no mirrored text
    var med=HCyl("BladeMedallion",
        c+bt*(su-dir*(sw/2f+0.4f)+sd*0.16f)+n*1.15f+Vector3.up*3.98f,
        0.62f,0.025f,signC,parent);
    med.transform.localRotation=Quaternion.FromToRotation(Vector3.up,bt*sd);
    var dot=HCyl("BladeMedallionDot",
        c+bt*(su-dir*(sw/2f+0.4f)+sd*0.19f)+n*1.15f+Vector3.up*3.98f,
        0.30f,0.025f,HLit,parent);
    dot.transform.localRotation=med.transform.localRotation;
   }
   Box("BladeArm",c+bt*(su-dir*(sw/2f+0.4f))+n*0.55f+Vector3.up*4.70f,
       Mathf.Abs(n.z)>0.5f?new Vector3(0.12f,0.12f,1.5f):new Vector3(1.5f,0.12f,0.12f),
       HMetal,parent,false);
   HBeam("BladeBrace",c+bt*(su-dir*(sw/2f+0.4f))+n*0.15f+Vector3.up*3.85f,
         c+bt*(su-dir*(sw/2f+0.4f))+n*1.1f+Vector3.up*4.67f,0.07f,HMetal,parent); // 19A brace
   // Phase73 awning: phase72's 2.9m-deep saturated canopy + fat front roll
   // floated 3m off the facade on hair-thin poles (the green rolls in every
   // shot). Shallower 1.95m sun-faded تندة, thin front bar, side cheeks,
   // stout poles with feet and diagonal rods -- visibly hung on the shop.
   Color awnC=Color.Lerp(signC,HWhite,0.38f);
   if(s.style==2){
    var canopy=FBox(parent,c,n,su,3.42f,1.05f,sw+0.4f,0.14f,2.0f,awnC);
    canopy.transform.localRotation=Quaternion.Euler(
        Mathf.Abs(n.z)>0.5f?n.z*10f:0f,0f,Mathf.Abs(n.x)>0.5f?-n.x*10f:0f);
    for(int i=0;i<3;i++)
     FBox(parent,c,n,su-sw/2f+(i+0.5f)*(sw/3f),3.16f,2.02f,sw/3f*0.84f,0.36f,0.07f,
         i%2==0?HWhite:awnC); // canopy valance scallops
   }
   int stripes=s.style>=2?0:Mathf.FloorToInt(sw/(s.detail>=1f?2.6f:s.style==1?3.4f:s.district==1?3.2f:3.8f)); // p73 fewer stripes, renderer budget
   for(int i=0;i<stripes;i++){
    float u=su-sw/2f+(i+0.5f)*(sw/stripes);
    var strip=FBox(parent,c,n,u,3.30f,1.08f,sw/stripes+0.03f,0.11f,1.95f,
                   i%2==0?awnC:HWhite);
    strip.transform.localRotation=Quaternion.Euler(
        Mathf.Abs(n.z)>0.5f?n.z*16f:0f,0f,Mathf.Abs(n.x)>0.5f?-n.x*16f:0f);
    FBox(parent,c,n,u,2.86f,2.02f,sw/stripes*0.84f,0.40f,0.07f,
         i%2==0?HWhite:awnC);                                           // valance scallop
   }
   if(s.style==3) FBox(parent,c,n,su,3.05f,0.55f,sw,0.5f,0.08f,awnC); // hanging valance, no awning
   if(s.style<2){ // thin front bar the valance hangs from (was fat roll)
    HBeam("AwningBar",c+st2*(su-sw/2f)+n*2.04f+Vector3.up*3.04f,
         c+st2*(su+sw/2f)+n*2.04f+Vector3.up*3.04f,0.12f,awnC,parent);
    foreach(float sd in new[]{-1f,1f}){ // side cheek flaps close the ends
     var cheek=FBox(parent,c,n,su+sd*sw/2f,3.08f,1.08f,0.07f,0.52f,1.9f,awnC);
     cheek.transform.localRotation=Quaternion.Euler(
         Mathf.Abs(n.z)>0.5f?n.z*16f:0f,0f,Mathf.Abs(n.x)>0.5f?-n.x*16f:0f);
    }
   }
   foreach(float sd in new[]{-1f,1f}){
    if(s.style>=3) break;
    var pp=c+bt*(su+sd*sw*0.46f)+n*1.95f;
    HBeam("AwningRod",c+bt*(su+sd*sw*0.46f)+n*0.25f+Vector3.up*2.1f,
         pp+Vector3.up*2.95f,0.06f,HMetal,parent);
    HBeam("AwningPole",pp+Vector3.up*0.28f,pp+Vector3.up*2.98f,0.13f,HMetal,parent);
    HCyl("AwningFoot",pp+Vector3.up*0.32f,0.44f,0.05f,HMetal,parent);
   }
   // pavement display: crates, goods piles, menu A-board, lanterns, step
   FBox(parent,c,n,su,0.10f,1.05f,sw*0.7f,0.2f,1.7f,HStone);
   int crates=s.detail>=1f||s.district==1?3:2;
   for(int i=0;i<crates;i++){
    float u=su-sw*0.34f+i*(sw*0.68f/Mathf.Max(1,crates-1));
    if(s.style==1){ // grain/spice sacks instead of crates
     HSph("DisplaySack",c+bt*u+n*1.55f+Vector3.up*0.5f,new Vector3(1.15f,0.95f,1.0f),
         HStone,parent);
     HSph("DisplayGoods",c+bt*u+n*1.55f+Vector3.up*1.05f,new Vector3(0.95f,0.4f,0.85f),
         PickGoods(s,rng),parent);
    } else if(s.style==3){ // display table with goods
     FBox(parent,c,n,u,0.92f,1.55f,1.7f,0.12f,1.1f,HWood);
     foreach(float lx in new[]{-0.7f,0.7f})
      FBox(parent,c,n,u+lx,0.45f,1.55f,0.12f,0.9f,0.9f,HWoodD);
     HSph("DisplayGoods",c+bt*u+n*1.55f+Vector3.up*1.2f,new Vector3(1.45f,0.5f,0.95f),
         PickGoods(s,rng),parent);
    } else {
     FBox(parent,c,n,u,0.55f,1.55f,1.25f,0.85f,1.0f,HWood);
     FBox(parent,c,n,u,1.0f,1.55f,1.29f,0.08f,0.24f,HWoodD); // crate batten
     HSph("DisplayGoods",c+bt*u+n*1.55f+Vector3.up*1.18f,new Vector3(1.2f,0.55f,0.95f),
         PickGoods(s,rng),parent);
    }
   }
   FBox(parent,c,n,su-sw*0.34f,1.32f,1.95f,0.85f,0.55f,0.06f,HWhite); // 19A price card in goods pile
   var menu=FBox(parent,c,n,su+dir*sw*0.44f,0.72f,1.9f,1.05f,1.45f,0.09f,HWhite);
   menu.transform.localRotation=Quaternion.Euler(
       Mathf.Abs(n.z)>0.5f?n.z*14f:0f,Mathf.Atan2(n.x,n.z)*Mathf.Rad2Deg,
       Mathf.Abs(n.x)>0.5f?-n.x*14f:0f);
   int lanterns=s.detail>=1f||s.district==1?3:2;
   for(int i=0;i<lanterns;i++){ var slp=c+bt*(su-sw*0.36f+i*(sw*0.72f/Mathf.Max(1,lanterns-1)))+n*1.85f+Vector3.up*2.45f;
    HSph("ShopLantern",slp,Vector3.one*0.46f,HLit,parent); LanternCage(parent,slp,0.23f); }
  }

  // Parked car (phase 16): the bays were painted but always empty, so the
  // 14m streets read wide and vacant vs Ojol Life. ~19 batch items in
  // colours every chunk already carries (district paint, glass, black/
  // white/metal/lit, brick tail-lights) + one collider box. p249 root
  // fix (Seif: cars on sidewalk in golden shot): centre 33.60 local --
  // pavement ends 32.40, curb 32.34-32.76, car edges 32.67-34.52 so
  // wheels/body are fully on asphalt in the bay, clear of the traffic
  // lane (centre offset 3.2 from road centre 39, vehicle edge 34.90).
  void ParkedCar(Transform parent,Vector3 centre,Vector3 fwd,Color paint,bool taxi){
   var side=new Vector3(fwd.z,0f,-fwd.x);
   float by=centre.y;
   void CB(float u,float y,float v,float su,float sy,float sv,Color col){
    var size=Mathf.Abs(fwd.z)>0.5f?new Vector3(su,sy,sv):new Vector3(sv,sy,su);
    Box("ParkedCar",centre+side*u+fwd*v+Vector3.up*(y-by),size,col,parent,false);
   }
   ParkedModel(parent,taxi?"Taxi":new[]{"CarSedan","CarHatch","CarSUV"}[(int)(Mathf.Abs(centre.x*7f+centre.z*13f))%3],
     new Vector3(centre.x,0.10f,centre.z),fwd,paint);
   // p79 invisible collider only: the old visible Box was merged by
   // CombineChunk (disabling the source renderer did not remove the
   // combined copy), so a plain red/green slab hid the ready-made car
   // at the spawn intersection. Same pattern as CityHit/AlleyHit.
   var hit79=new GameObject("ParkedCarHit"); hit79.transform.SetParent(parent,false);
   hit79.transform.localPosition=centre+Vector3.up*0.75f;
   hit79.AddComponent<BoxCollider>().size=
       Mathf.Abs(fwd.z)>0.5f?new Vector3(1.85f,1.5f,4.5f):new Vector3(4.5f,1.5f,1.85f);
   return; // phase70 ready-made parked car above
   CB(0f,by+0.58f,0f,1.82f,0.62f,4.45f,paint);                    // lower body
   CB(0f,by+0.92f,0.1f,1.86f,0.16f,4.5f,paint);                   // shoulder line
   CB(0f,by+1.18f,-0.18f,1.68f,0.52f,2.35f,HGlass);               // glasshouse
   CB(0f,by+1.48f,-0.18f,1.62f,0.11f,2.25f,taxi?HWhite:paint);    // roof (taxi = white)
   foreach(float sd in new[]{-1f,1f}){
    CB(sd*0.86f,by+1.18f,-0.18f,0.09f,0.52f,0.14f,paint);         // B-pillar
    CB(sd*0.93f,by+0.62f,0f,0.05f,0.14f,4.3f,HBlack);             // side rub strip
    CB(sd*0.98f,by+1.08f,0.95f,0.22f,0.16f,0.3f,paint);           // mirror
    CB(sd*0.58f,by+0.72f,2.26f,0.42f,0.2f,0.07f,HLit);            // headlight
    CB(sd*0.58f,by+0.74f,-2.26f,0.42f,0.18f,0.07f,HBrick);        // tail-light
    foreach(float wv in new[]{-1.45f,1.45f}){
     var wheel=HCyl("CarWheel",centre+side*(sd*0.82f)+fwd*wv+Vector3.up*0.34f,
         0.68f,0.13f,HBlack,parent);
     wheel.transform.localRotation=Quaternion.FromToRotation(Vector3.up,side);
     var hub=HCyl("CarHub",centre+side*(sd*0.95f)+fwd*wv+Vector3.up*0.34f,
         0.32f,0.05f,HMetalL,parent);
     hub.transform.localRotation=wheel.transform.localRotation;
    }
   }
   CB(0f,by+0.42f,2.28f,1.86f,0.3f,0.14f,HBlack);                 // bumpers
   CB(0f,by+0.42f,-2.28f,1.86f,0.3f,0.14f,HBlack);
   CB(0f,by+0.66f,2.32f,0.62f,0.3f,0.05f,HWhite);                 // plate
   if(taxi) CB(0f,by+0.58f,0f,1.87f,0.2f,4.46f,HBlack);           // taxi waist band
  }

  // Tiled sidewalks round the block, black/white painted curbs, corner ramp,
  // road edge lines, lane arrows, parking bays and a drain grate. Hero block
  // (detail=1): painted curbs east+north, stone west+south, full markings.
  // District blocks: painted curbs all round (4m segments), edge lines and
  // arrows on all four streets, parking bays on two alternating sides.
  // pavement=false (mosque): curbs/markings only, courtyard untouched.
  void HeroSidewalks(Transform parent,System.Random rng,int district=0,float detail=1f,
                     bool pavement=true,bool baysEastNorth=true){
   bool hero=detail>=1f;
   Color band=district==1?new Color(.82f,.59f,.20f):district==2?HTeal:district==3?new Color(.42f,.54f,.70f):HBrick; // p211 pavement band = district accent
   if(pavement) foreach(int sd in new[]{-1,1}){
    // pavement slabs; E/W shorter so corners do not overlap (z-fighting)
    Box("Pavement",new Vector3(sd*30.6f,0.14f,0f),new Vector3(3.6f,0.28f,56.8f),HPave,parent,true);
    Box("Pavement",new Vector3(0f,0.14f,sd*30.6f),new Vector3(64f,0.28f,3.6f),HPave,parent,true);
    float joint=hero?4f:8f; int nj=Mathf.FloorToInt(60f/joint); // 19A finer slab joints
    for(int i=0;i<nj;i++){
     float t=-28f+i*joint+joint/2f;
     // 20A flush skins on the 0.28 pavement top (was 25mm strips)
     Box("TileJoint",new Vector3(sd*30.6f,0.284f,t),new Vector3(3.6f,0.008f,0.09f),HPaveD,parent,false);
     Box("TileJoint",new Vector3(t,0.284f,sd*30.6f),new Vector3(0.09f,0.008f,3.6f),HPaveD,parent,false);
    }
    // 19A longitudinal joint splitting the pavement into two slab rows
    Box("TileJoint",new Vector3(sd*30.6f,0.284f,0f),new Vector3(0.09f,0.008f,56.8f),HPaveD,parent,false);
    Box("TileJoint",new Vector3(0f,0.284f,sd*30.6f),new Vector3(64f,0.008f,0.09f),HPaveD,parent,false);
    Box("PaveBand",new Vector3(sd*29.15f,0.284f,0f),new Vector3(0.55f,0.008f,56.8f),band,parent,false);
    Box("PaveBand",new Vector3(0f,0.284f,sd*29.15f),new Vector3(64f,0.008f,0.55f),band,parent,false);
   }
   // painted curb segments (أسود وأبيض); hero keeps plain stone west/south
   float seg=hero?2f:3.2f; int nseg=Mathf.RoundToInt(64f/seg); // 19A finer paint blocks
   for(int i=0;i<nseg;i++){
    float t=-32f+seg/2f+i*seg; Color curb=i%2==0?HBlack:HWhite;
    Box("Curb",new Vector3(32.55f,0.17f,t),new Vector3(0.42f,0.34f,seg),curb,parent,false);
    Box("Curb",new Vector3(t,0.17f,32.55f),new Vector3(seg,0.34f,0.42f),curb,parent,false);
    Box("Curb",new Vector3(-32.55f,0.17f,t),new Vector3(0.42f,0.34f,seg),hero?HStoneD:curb,parent,false);
    Box("Curb",new Vector3(t,0.17f,-32.55f),new Vector3(seg,0.34f,0.42f),hero?HStoneD:curb,parent,false);
   }
   // corner ramp (+ tactile strip on the hero corner)
   var ramp=Box("CurbRamp",new Vector3(33.4f,0.10f,33.4f),new Vector3(3.2f,0.2f,3.2f),HPaveD,parent,true);
   ramp.transform.localRotation=Quaternion.Euler(0f,45f,0f);
   if(hero) for(int i=0;i<4;i++) HCyl("Tactile",new Vector3(31.6f+i*0.55f,0.29f,31.6f+i*0.55f),
       0.34f,0.008f,new Color(.95f,.75f,.2f),parent);
   // 20A gutter shadow line at the kerb foot + flush edge lines (top
   // 0.040): the black/white curb now sits between a dark gutter and a
   // pale line instead of melting into pale pavement and dark asphalt.
   foreach(int sd in new[]{-1,1}){
    Box("GutterShadow",new Vector3(sd*33.02f,0.034f,0f),new Vector3(0.30f,0.006f,64f),
        new Color(.208f,.202f,.192f),parent,false); // p73 gutter a shade under asphalt, no dark rail
    Box("GutterShadow",new Vector3(0f,0.034f,sd*33.02f),new Vector3(64f,0.006f,0.30f),
        new Color(.208f,.202f,.192f),parent,false);
    Box("EdgeLine",new Vector3(sd*33.6f,0.036f,0f),new Vector3(0.32f,0.008f,64f),HLine,parent,false);
    Box("EdgeLine",new Vector3(0f,0.036f,sd*33.6f),new Vector3(64f,0.008f,0.32f),HLine,parent,false);
   }
   // phase27 carriageway wear (phase26 main road read wide/empty/flat):
   // segmented dark tyre-polish strips on the near lane of all four
   // streets (lane centre 35.8, tyre lines 35.05/36.55; the neighbour
   // block paints the far lane the same way, so no street is doubled),
   // plus varied tar-seamed patches and angled cracks. Flush skins
   // only, no colliders: tyre top 0.039 under the 0.040 bay/arrow
   // paint, patch/crack tops 0.041, every underside below the layer
   // beneath it so no coplanar faces z-fight. Deterministic hash from
   // the chunk position (rng untouched, rest of the city unchanged);
   // colours are the existing gutter/patch palette, no new materials.
   float Hash27(float a,float b){ float hh=Mathf.Sin(a*127.1f+b*311.7f)*43758.5453f;
    return hh-Mathf.Floor(hh); }
   float seed27=parent.position.x*0.37f+parent.position.z*0.91f;
   for(int sideIdx=0;sideIdx<4;sideIdx++){
    bool xSide=sideIdx<2; float sd=sideIdx%2==0?1f:-1f;
    Vector3 RP(float radial,float t,float y)=>xSide
     ?new Vector3(sd*radial,y,t):new Vector3(t,y,sd*radial);
    Vector3 RS(float radialW,float alongL,float thick)=>xSide
     ?new Vector3(radialW,thick,alongL):new Vector3(alongL,thick,radialW);
    foreach(float tyre in new[]{35.05f,36.55f})
     for(int i=0;i<5;i++){
      float h1=Hash27(seed27+sideIdx*17f+tyre,i*3.1f);
      float h2=Hash27(seed27+sideIdx*29f,i*5.7f+tyre);
      Box("TyreTrack",RP(tyre+(h1-0.5f)*0.16f,-22f+i*11f+(h2-0.5f)*1.2f,0.036f),
          RS(0.26f+h2*0.06f,4.4f+h1*1.4f,0.006f),
          (i+sideIdx)%3==0?new Color(.288f,.284f,.272f):new Color(.300f,.296f,.284f),parent,false); // p97 shorter/lighter: p96 foreground dark planks
     }
    int wearN=district==3?1:2; // new blocks: half the patching/cracking
    for(int k=0;k<wearN;k++){
     float h1=Hash27(seed27+sideIdx*41f,k*7.3f+1f);
     float h2=Hash27(seed27+sideIdx*53f,k*9.1f+2f);
     float h3=Hash27(seed27+sideIdx*67f,k*11.7f+3f);
     float pw=1.0f+h2*0.9f, pl=1.4f+h3*1.3f; // p109 smaller patch footprint
     float prad=34.9f+h3*3.4f, pt=(h1-0.5f)*44f;
     Phase109Road++; // p109 hero patch: p108 single 2.7x3.8 rectangle +
     // full seam frame = dark plank in hud/lineup foreground. Three
     // offset rotated sub-slabs in existing chunk tones, partial tar
     // edge only, no frame.
     for(int ps3=0;ps3<3;ps3++){
      float f3=ps3/3f, lat3=(Hash27(seed27+ps3*3.7f,pt)-0.5f)*pw*0.55f;
      float segL3=pl*(0.42f+Hash27(seed27+ps3,pt+5f)*0.22f);
      float segW3=pw*(0.72f+Hash27(seed27+ps3*2f,pt*2f)*0.38f);
      Color pc3=ps3==1?new Color(.272f,.268f,.262f)
        :(h2<0.5f?new Color(.292f,.292f,.298f):new Color(.266f,.262f,.254f));
      var sub3=Box("RoadPatch",RP(prad+lat3,pt+(f3-0.33f)*pl,0.036f+ps3*0.0015f),
          RS(segW3,segL3,0.006f),pc3,parent,false);
      sub3.transform.localRotation=Quaternion.Euler(0f,(Hash27(seed27+ps3*7f,pt)-0.5f)*10f,0f); }
     foreach(float sd3 in new[]{-1f,1f}){
      if(sd3<0f&&h2<0.35f) continue;
      Box("RoadPatchSeam",RP(prad+sd3*pw*0.52f,pt+(h2-0.5f)*pl*0.4f,0.0355f),
          RS(0.07f,pl*0.55f,0.005f),new Color(.16f,.155f,.15f),parent,false); } // crack tone reused
     var crack=Box("RoadCrack",RP(37.6f+h1*1.1f,(h3-0.5f)*46f,0.039f),
         RS(0.09f,1.9f+h2*1.1f,0.004f),new Color(.16f,.155f,.15f),parent,false);
     crack.transform.localRotation=Quaternion.Euler(0f,(h2-0.5f)*50f,0f);
    }
   }
   // lane arrows, rotated consistently round the block (hero pattern):
   // +x street points +z, -x street -z, +z street +x, -z street -x.
   void Arrow(float x,float z,float dx,float dz){
    // 20A flush paint + chevron head (the rotated 1.9m diamond read as a
    // floating light polygon, not an arrow).
    Box("ArrowShaft",new Vector3(x,0.036f,z),
        Mathf.Abs(dz)>0.5f?new Vector3(0.45f,0.008f,3.6f):new Vector3(3.6f,0.008f,0.45f),HLine,parent,false);
    var dir=new Vector3(dx,0f,dz); var perp=new Vector3(dz,0f,-dx);
    var tip=new Vector3(x,0.036f,z)+dir*2.55f;
    foreach(float sd in new[]{-1f,1f}){
     var v=(-dir*0.77f+perp*sd*0.64f).normalized; // bar axis, 40deg off shaft
     var bar=Box("ArrowHead",tip+v*0.72f,new Vector3(1.55f,0.008f,0.45f),HLine,parent,false);
     bar.transform.localRotation=Quaternion.Euler(0f,Mathf.Atan2(-v.z,v.x)*Mathf.Rad2Deg,0f);
    }
   }
   if(hero){ Arrow(42.2f,-18f,0f,1f); Arrow(42.2f,14f,0f,1f);
             Arrow(-14f,35.8f,1f,0f); Arrow(18f,35.8f,1f,0f); }
   else { Arrow(42.2f,-10f,0f,1f); Arrow(-42.2f,10f,0f,-1f);
          Arrow(-10f,35.8f,1f,0f); Arrow(10f,-35.8f,-1f,0f); }
   // parking bays along two sides (hero: east; district: alternating pair)
   void Bays(bool eastSide,int sd){
    for(int i=0;i<5;i++){ float t=-26f+i*6.4f;
     Box("BayLine",eastSide?new Vector3(sd*33.60f,0.036f,t):new Vector3(t,0.036f,sd*33.60f),
         eastSide?new Vector3(1.95f,0.008f,0.28f):new Vector3(0.28f,0.008f,1.95f),HLine,parent,false);
     if(i==4) Box("BayLine",eastSide?new Vector3(sd*33.60f,0.036f,t+6.4f):new Vector3(t+6.4f,0.036f,sd*33.60f),
         eastSide?new Vector3(1.95f,0.008f,0.28f):new Vector3(0.28f,0.008f,1.95f),HLine,parent,false);
    }
    Box("BayLine",eastSide?new Vector3(sd*34.62f,0.036f,-13.2f):new Vector3(-13.2f,0.036f,sd*34.62f),
        eastSide?new Vector3(0.28f,0.008f,32f):new Vector3(32f,0.008f,0.28f),HLine,parent,false);
   }
   if(hero) Bays(true,1);
   else if(baysEastNorth){ Bays(true,1); Bays(false,1); }
   else { Bays(true,-1); Bays(false,-1); }
   // parked cars fill the bays (phase 16). Hero/spawn corner gets five
   // (east street + north street, one white-roof taxi); district and
   // market blocks get one per bay side at seeded spots clear of the
   // speed bump (east bump z=-18 / north bump x=18) and corner props.
   if(pavement){
    Color CarPaint(int i)=>DistrictPaint[district][i%3];
    if(hero){
     ParkedCar(parent,new Vector3(33.60f,0.10f,-20.5f),Vector3.forward,CarPaint(0),false);
     ParkedCar(parent,new Vector3(33.60f,0.10f,0.5f),Vector3.forward,HWhite,true);
     ParkedCar(parent,new Vector3(33.60f,0.10f,13f),Vector3.forward,CarPaint(2),false);
     ParkedCar(parent,new Vector3(-14f,0.10f,33.60f),Vector3.right,CarPaint(1),false);
     ParkedCar(parent,new Vector3(12.5f,0.10f,33.60f),Vector3.right,CarPaint(0),false);
     // phase 18 avenue density: one more car on each spawn avenue, clear
     // of the zebra/stop line, so the first view is a lived-in street
     ParkedCar(parent,new Vector3(33.60f,0.10f,24f),Vector3.forward,CarPaint(1),false);
     ParkedCar(parent,new Vector3(24f,0.10f,33.60f),Vector3.right,CarPaint(2),true);
    } else {
     int sd=baysEastNorth?1:-1;
     float[] spots={-21f,-6f,8f};
     float t1=spots[rng.Next(spots.Length)], t2=spots[rng.Next(spots.Length)];
     // p99 spawn avenue guarantee: RNG stream shifts (ficus/market detail)
     // left only 1 parked car in the opening view (p80 check); the chunk
     // north of hero always parks one in frame, whatever the stream does.
     if(Mathf.Abs(parent.position.x+39f)<1f&&Mathf.Abs(parent.position.z-39f)<1f) t1=-6f;
     ParkedCar(parent,new Vector3(sd*33.60f,0.10f,t1),
         sd>0?Vector3.forward:Vector3.back,CarPaint(rng.Next(3)),rng.NextDouble()<0.25);
     if(district!=3) // new blocks stay neater, but no avenue is one-sided
      ParkedCar(parent,new Vector3(t2,0.10f,sd*33.60f),
          sd>0?Vector3.right:Vector3.left,CarPaint(rng.Next(3)),rng.NextDouble()<0.25);
     // phase 18: opposite kerb car on the east/west avenue (the side the
     // bay pair never dressed read empty from the saddle)
     float t3=t1<-10f?8f:t1<0f?-21f:-6f; // a different bay than t1
     ParkedCar(parent,new Vector3(-sd*33.60f,0.10f,t3),
         sd>0?Vector3.back:Vector3.forward,CarPaint(rng.Next(3)),
         rng.NextDouble()<0.2);
     if(Mathf.Abs(parent.position.x+39f)<1f&&Mathf.Abs(parent.position.z-39f)<1f)
      ParkedCar(parent,new Vector3(33.60f,0.10f,-6f),Vector3.forward,CarPaint(1),false); // p99 second spawn-avenue car
    }
   }
   // drain grate + patched asphalt (+ oil stain on the hero corner)
   // 20A all flush skins on the asphalt (tops 0.037-0.041)
   Box("Drain",new Vector3(33.9f,0.036f,24f),new Vector3(0.9f,0.008f,1.8f),HMetal,parent,false);
   for(int i=0;i<(hero?5:3);i++) Box("DrainSlot",new Vector3(33.9f,0.041f,23.35f+i*0.33f),
       new Vector3(0.7f,0.004f,0.13f),HBlack,parent,false);
   if(hero||district!=3){ // smaller, darker, tar-seamed (was a pale 5.5x4 slab)
    Box("PatchSeam",new Vector3(40f,0.034f,-6f),new Vector3(4.0f,0.006f,3.0f),
        new Color(.262f,.258f,.252f),parent,false); // p97 seam up
    Box("Patch",new Vector3(40f,0.037f,-6f),new Vector3(3.8f,0.008f,2.8f),
        new Color(.284f,.282f,.284f),parent,false); } // p97 patch up
   if(hero) HCyl("OilStain",new Vector3(36.5f,0.034f,8f),1.9f,0.004f,new Color(.172f,.168f,.160f),parent); // p73 smaller/softer
   // second gutter drain (north street) + kerbside manhole with dark ring
   Box("Drain",new Vector3(-18f,0.036f,33.9f),new Vector3(1.8f,0.008f,0.9f),HMetal,parent,false);
   for(int i=0;i<3;i++) Box("DrainSlot",new Vector3(-18.65f+i*0.65f,0.041f,33.9f),
       new Vector3(0.3f,0.004f,0.7f),HBlack,parent,false);
   ManholeCover(parent,new Vector3(36.8f,0f,14f),0.033f); // p74 detailed cover
   // bollards guarding the corner pavement
   if(pavement) foreach(float t in (hero?new[]{24f,28f,32f}:new[]{27f,31f})){
    HCyl("Bollard",new Vector3(31.9f,0.55f,t),0.34f,0.55f,HMetal,parent);
    HCyl("Bollard",new Vector3(t,0.55f,31.9f),0.34f,0.55f,HMetal,parent);
    HCyl("BollardBand",new Vector3(31.9f,0.92f,t),0.37f,0.09f,HWhite,parent);
    HCyl("BollardBand",new Vector3(t,0.92f,31.9f),0.37f,0.09f,HWhite,parent);
    HSph("BollardCap",new Vector3(31.9f,1.1f,t),new Vector3(0.38f,0.3f,0.38f),HMetal,parent);
    HSph("BollardCap",new Vector3(t,1.1f,31.9f),new Vector3(0.38f,0.3f,0.38f),HMetal,parent);
   }
   // 20A kerb rolls lowered/flattened (centre 0.30, dia 0.26: top 0.43,
   // was a 0.36 log topping at 0.51 over a 0.34 curb). District blocks
   // lose the long stone roll entirely -- it capped the black/white
   // painted curb and killed the edge contrast; paint now reads from
   // above as well as from the street. Hero keeps paint-matched rolls
   // on the spawn streets and a stone roll on its stone W/S curbs.
   if(hero&&pavement)
    for(int i=0;i<32;i++){ float t=-32f+i*2f; // segments match the curb paint
     Color curb=i%2==0?HBlack:HWhite;
     HBeam("KerbRoll",new Vector3(32.55f,0.30f,t),new Vector3(32.55f,0.30f,t+2f),
           0.26f,curb,parent);
     HBeam("KerbRoll",new Vector3(t,0.30f,32.55f),new Vector3(t+2f,0.30f,32.55f),
           0.26f,curb,parent);
    }
   if(hero&&pavement){
     HBeam("KerbRoll",new Vector3(-32.55f,0.30f,-32f),new Vector3(-32.55f,0.30f,32f),0.26f,HStoneD,parent);
     HBeam("KerbRoll",new Vector3(-32f,0.30f,-32.55f),new Vector3(32f,0.30f,-32.55f),0.26f,HStoneD,parent);
   }
   if(pavement) AvenueDensity(parent,rng,district,hero);
   if(pavement) SidewalkClutter(parent,rng,district,hero,baysEastNorth);
  }

  // Phase 28 narrow avenues: the 13m carriageway still read as an empty
  // slab between parked rows. Egyptian main streets are split by a planted
  // median (جزيرة وسطى) with U-turn gaps, median lamps and festive banner
  // strings overhead. Built on the east+north street of every block only,
  // so each shared street gets exactly one median/string set. Lanes stay
  // at 35.8/42.2 (vehicle half-width ~1m): the 1.5m median at road centre
  // 39 leaves both lanes fully clear, and gaps at t~-18/+18 keep the
  // speed-bump crossings and mid-block turns open. Segment ends get
  // black/white noses + lit reflectors so the median reads at night.
  void AvenueDensity(Transform parent,System.Random rng,int district,bool hero){
   float[][] segs={new[]{-27f,-21f},new[]{-14f,-2f},new[]{2f,14f},new[]{21f,28f}};
   foreach(bool east in new[]{true,false}){
    Vector3 MP(float t,float y)=>east?new Vector3(39f,y,t):new Vector3(t,y,39f);
    Vector3 MS(float w,float len,float h)=>east?new Vector3(w,h,len):new Vector3(len,h,w);
    foreach(var seg in segs){
     float len=seg[1]-seg[0], mid=(seg[0]+seg[1])/2f;
     Phase108Median++; // p108 median: p107 dark tray + flat green top
     Phase111Median++; Phase112Median++; Phase114Median++; // p114 dry soil up: p113 black tray under hedge
     Box("AvenueMedian",MP(mid,0.14f),MS(1.55f,len,0.28f),
         HPave,parent,true); // p112 kerb back to pave, soil strip covers top
     Box("MedianSoil",MP(mid,0.30f),MS(1.30f,len-0.5f,0.07f),new Color(.44f,.35f,.24f),parent,false); // p114 dry dusty soil
     // painted noses at both ends (black/white, like the kerbs)
     foreach(float end in seg){
      Box("MedianNose",MP(end,0.18f),MS(1.62f,0.50f,0.36f), // p109 nose flush with kerb, p108 tray ends
          end<mid?new Color(.22f,.22f,.22f):new Color(.62f,.60f,.55f),parent,false); // p31 soft nose paint
      Box("MedianReflector",MP(end+(end<mid?-0.30f:0.30f),0.34f),
          MS(0.5f,0.08f,0.18f),HLit,parent,false);
     }
     // trimmed hedge masses along the soil strip (district 3: neater,
     // fewer, paler); jittered so no two segments repeat a silhouette
     int hedges=district==3?3:5; // p111 coverage: p110 3 units left most of segment bare
     for(int i=0;i<hedges;i++){
      float t=seg[0]+len*(i+0.5f)/hedges+(float)(rng.NextDouble()-0.5)*0.8f;
      // p78 segmented clipped hedge in registered leaf palette (HLeafD/
      // HLeaf/HLeafL carry the foliage texture + bump and merge into the
      // chunk's existing leaf groups): p77 single box in an unregistered
      // flat colour vertex-baked to a solid neon-green slab. Three
      // jittered segments with shadow gaps, a dark skirt at the soil
      // line and flattened leaf clumps breaking the straight top edge.
      // p80 organic hedge: p79 clipped boxes still read as green
      // Minecraft blocks down the avenue. Overlapping flattened leaf
      // masses, lower and narrower, with soil gaps and no top slab.
      // p83 clipped band, not caterpillar: p82 six tall humps + top
      // cones (tops ~1.1-1.25, width 0.84-0.94) read as dark green
      // caterpillar/cone blobs. Now one low wide flat-topped band --
      // tops aligned ~0.67-0.69, width 1.08-1.16 (soil strip is 1.25),
      // unit shortened to ~1.9m so soil gaps show between hedge masses
      // even on the short segments, no top cones, only thin light
      // flecks. Same registered HLeafD/HLeaf/HLeafL (foliage texture,
      // already merged in chunk) but a lighter dry-olive mix: half the
      // clumps and every fleck are HLeafL.
      Phase109Median++; // p109 hedge: p108 skirt box + soil rim = green
      // tray with red dots. No skirt; 8 wider overlapping clumps
      // overhang the soil, staggered across, varied tops.
      Vector3 hedgeAcross=east?Vector3.right:Vector3.forward;
      for(int hs=0;hs<6;hs++){ // p111b fewer, less scalloped
       float ht=t-0.90f+hs*0.36f+(((hs*7+i)%3)-1)*0.03f; // p111 longer unit
       float hh=0.50f+((hs*5+i)%4)*0.04f; // p111 taller, less slab
       float hwid=1.10f+((hs*3+i)%3)*0.05f, hlen=0.44f+((hs+i)%3)*0.04f; // p111 rounder clumps
       float side=(hs%3-1)*0.07f; // stagger across the soil strip
       HSph("MedianHedgeClump",
           MP(ht,0.74f-hh/2f+(hs+i)%2*0.02f)+hedgeAcross*side,
           east?new Vector3(hwid,hh,hlen):new Vector3(hlen,hh,hwid),
           (hs+i)%3==0?HLeaf:HLeafL,parent); // p114 no HLeafD: p113 dark green loaves
       if(hs%2==1) HSph("MedianHedgeFleck",MP(ht+0.05f,0.77f)-hedgeAcross*side,
           east?new Vector3(0.42f,0.10f,0.30f):new Vector3(0.30f,0.10f,0.42f),
           HLeafL,parent); }
      // p29 bougainvillea dots so hedges stop reading as green blobs
      for(int fl=0;fl<3;fl++){ float ft=t-0.55f+fl*0.55f;
       HSph("MedianFlower",MP(ft,0.80f),new Vector3(0.08f,0.06f,0.08f), // p109 smaller dots
           fl%2==0?new Color(.66f,.30f,.34f):new Color(.80f,.58f,.28f),parent); } // p83 lower/smaller on the clipped band
     }
    }
    // one date palm per avenue (not in new blocks), offset from the lamp
    // so the median has vertical rhythm without closing the view
    if(district!=3){ float palmT=east?8f:-8f;
     if(east) Palm(parent,rng,39f,palmT); else Palm(parent,rng,palmT,39f); }
    // one double-arm median lamp per street, arms over both lanes
    float lampT=east?-8f:8f; var lp=MP(lampT,0f);
    HCyl("MedianLampPost",lp+Vector3.up*2.9f,0.26f,2.9f,HMetal,parent);
    HCyl("MedianLampBase",lp+Vector3.up*0.55f,0.6f,0.4f,HMetal,parent);
    Vector3 across=east?Vector3.right:Vector3.forward;
    foreach(float sd in new[]{-1f,1f}){
     HBeam("MedianLampArm",lp+Vector3.up*5.75f,
           lp+across*(sd*1.9f)+Vector3.up*6.15f,0.12f,HMetal,parent);
     var head=Box("MedianLampHead",lp+across*(sd*2.05f)+Vector3.up*6.1f,
         east?new Vector3(1.05f,0.2f,0.45f):new Vector3(0.45f,0.2f,1.05f),
         HLit,parent,false);
     HSph("MedianLampGlow",lp+across*(sd*2.05f)+Vector3.up*5.94f,
         new Vector3(0.55f,0.24f,0.4f),HLit,parent);
    }
    // banner strings across the avenue (not in the neat new blocks):
    // sagging wire + coloured flags overhead narrow the street visually
    // and give the chase camera something to pass under, Ojol-style.
    if(district!=3) foreach(float bt in new[]{-6f,15f}){
     Vector3 a=east?new Vector3(32.9f,6.5f,bt):new Vector3(bt,6.5f,32.9f);
     Vector3 b=east?new Vector3(45.1f,6.5f,bt):new Vector3(bt,6.5f,45.1f);
     Vector3 prev=a;
     for(int i=1;i<=6;i++){
      float t=i/6f;
      var p=Vector3.Lerp(a,b,t)+Vector3.down*(Mathf.Sin(t*Mathf.PI)*0.75f);
      HBeam("AvenueString",prev,p,0.045f,HBlack,parent); prev=p;
     }
     int flags=hero?9:7;
     for(int f=0;f<flags;f++){
      float t=(f+0.5f)/flags;
      var fp=Vector3.Lerp(a,b,t)+Vector3.down*(Mathf.Sin(t*Mathf.PI)*0.75f+0.52f);
      var flag=Box("AvenueFlag",fp,
          east?new Vector3(0.06f,0.95f,0.8f):new Vector3(0.8f,0.95f,0.06f),
          Cloth[(f+(east?0:3))%Cloth.Length],parent,false);
      flag.transform.localRotation=Quaternion.Euler(
          east?8f:0f,0f,east?0f:-8f);
     }
    }
   }
  }

  // Phase 14 street life on the pavement + one speed bump per block (east
  // road on even blocks, north road on odd, so neighbours never duplicate
  // it on the shared street). Bins, pots, crates, gas bottles, a parked
  // bicycle or scooter: ~20 batch items per block in existing colours.
  void SidewalkClutter(Transform parent,System.Random rng,int district,bool hero,bool eastBump){
   // speed bump (مطب) across the carriageway, black/yellow segments
   for(int i=0;i<6;i++){
    float t=-4.5f+i*1.8f; Color seg=i%2==0?HBlack:HWhite; // colours already in every chunk
    if(eastBump) Box("SpeedBump",new Vector3(39f+t,0.07f,-18f),new Vector3(1.8f,0.14f,0.95f),seg,parent,false);
    else Box("SpeedBump",new Vector3(18f,0.07f,39f+t),new Vector3(0.95f,0.14f,1.8f),seg,parent,false);
   }
   int spots=hero?10:6; // 19A: one more prop spot per block
   for(int i=0;i<spots;i++){
    int edge=rng.Next(4); float t=-25f+(float)rng.NextDouble()*50f;
    // point on the pavement ring, 1.6m from the kerb, facing the street
    Vector3 p=edge==0?new Vector3(31.65f,0f,t):edge==1?new Vector3(-31.65f,0f,t)
             :edge==2?new Vector3(t,0f,31.65f):new Vector3(t,0f,-31.65f); // kerb side, clear of shop displays
    Vector3 fwd=edge==0?Vector3.right:edge==1?Vector3.left:edge==2?Vector3.forward:Vector3.back;
    Vector3 side=new Vector3(fwd.z,0f,-fwd.x);
    ContactShadow(parent,p,2.1f,0.286f); // phase 16 grounding for clutter
    double kind=rng.NextDouble();
    if(kind<0.22){ // litter bin (p74 slatted steel)
     LitterBin(parent,p,fwd,district==3?new Color(.34f,.38f,.40f)
                                        :new Color(.16f,.32f,.24f));
    } else if(kind<0.42){ // potted plant by the shopfront
     PottedPlant(parent,rng,p,side,district==3?HStoneD:HBrick);
    } else if(kind<0.60){ // stacked crates / gas bottles
     if(district<=1&&rng.NextDouble()<0.5f) GasBottles(parent,p,side);
     else { Crate(parent,p+Vector3.up*0.48f,0.95f,HWood);
      if(rng.NextDouble()<0.6f) Crate(parent,p+Vector3.up*1.4f,0.85f,
          new Color(.62f,.47f,.30f)); }
    } else if(kind<0.72){ // parked bicycle leaning at the kerb
     ParkedBike(parent,p,side,fwd,DistrictPaint[district][0]);
    } else if(kind<0.84){ // parked scooter with delivery top-box
     ParkedScooter(parent,p,side,fwd,DistrictPaint[district][rng.Next(3)]);
    } else if(kind<0.90){ // 19A flattened cardboard stack by the shop
     for(int ci=0;ci<3;ci++){ var card=Box("Cardboard",p+Vector3.up*(0.34f+ci*0.13f),
         new Vector3(1.25f-ci*0.12f,0.11f,0.95f),HStone,parent,false);
      card.transform.localRotation=Quaternion.Euler(0f,(float)(rng.NextDouble()-0.5)*36f,0f); }
     Box("CardboardTape",p+Vector3.up*0.66f,new Vector3(1.05f,0.05f,0.22f),HWoodD,parent,false);
    } else if(kind<0.95){ // 19A bucket + broom (shopfront sweeping kit)
     HCyl("Bucket",p+Vector3.up*0.42f,0.62f,0.36f,HGreen,parent);
     HCyl("BucketWater",p+Vector3.up*0.76f,0.52f,0.04f,HGlassL,parent);
     HBeam("Broom",p+side*0.45f+Vector3.up*0.15f,p-side*0.1f+Vector3.up*1.55f,0.07f,HWood,parent);
     Box("BroomHead",p+side*0.52f+Vector3.up*0.22f,new Vector3(0.55f,0.3f,0.18f),HWoodD,parent,false);
    } else { // 19A crate of water bottles awaiting the shop
     Box("BottleCrate",p+Vector3.up*0.42f,new Vector3(1.05f,0.55f,0.8f),HWood,parent,false);
     foreach(float bx in new[]{-0.3f,0f,0.3f}) foreach(float bz in new[]{-0.18f,0.18f})
      HCyl("WaterBottle",p+side*bx+fwd*bz+Vector3.up*0.95f,0.24f,0.34f,HGlassL,parent);
    }
   }
  }

  void HeroStreetProps(Transform parent,System.Random rng){
   // phase71 ready-made props on the spawn-corner sidewalks
   CityProp(parent,"PropKayKit_Bench",new Vector3(30.2f,0f,8f),-90f,0.9f);
   CityProp(parent,"PropKenney_Planter",new Vector3(30.2f,0f,14f),0f,0.8f);
   CityProp(parent,"PropKenney_ParasolA",new Vector3(26.5f,0f,30.2f),0f,2.6f);
   CityProp(parent,"PropKenney_ConstructionCone",new Vector3(31f,0f,-8f),0f,0.75f);
   CityProp(parent,"PropKayKit_BoxA",new Vector3(29.8f,0f,-14f),20f,0.8f);
   CityProp(parent,"PropKayKit_Bush",new Vector3(8f,0f,30.2f),0f,0.9f);
   CityProp(parent,"PropKayKit_Dumpster",new Vector3(-14f,0f,30.4f),90f,1.35f);
   CityProp(parent,"PropKenney_TreeSmall",new Vector3(-8f,0f,30.2f),0f,3.2f);
   // double-arm lamps on the spawn corner + mid-block
   foreach(var lp in new[]{new Vector3(30.8f,0f,30.8f),new Vector3(30.8f,0f,-2f),
                           new Vector3(-2f,0f,30.8f)}){
    HCyl("LampPost",lp+Vector3.up*3.1f,0.3f,3.1f,HMetal,parent);
    HCyl("LampBase",lp+Vector3.up*0.45f,0.62f,0.45f,HMetal,parent);
    foreach(float sd in new[]{-1f,1f}){
     HBeam("LampArm",lp+Vector3.up*6.15f,lp+new Vector3(sd*1.7f,6.55f,0f),0.13f,HMetal,parent);
     Box("LampHead",lp+new Vector3(sd*1.85f,6.5f,0f),new Vector3(1.05f,0.2f,0.45f),HLit,parent,false);
     HSph("LampGlow",lp+new Vector3(sd*1.85f,6.34f,0f),new Vector3(0.55f,0.24f,0.4f),HLit,parent);
    }
   }
   // utility poles + sagging wire spans across the corner (catenary segments)
   var poles=new[]{new Vector3(31.2f,0f,12f),new Vector3(31.2f,0f,-20f),
                   new Vector3(12f,0f,31.2f),new Vector3(-20f,0f,31.2f)};
   foreach(var pp in poles){
    Box("Pole",pp+Vector3.up*3.9f,new Vector3(0.34f,7.8f,0.34f),HWoodD,parent,false);
    Box("Crossarm",pp+Vector3.up*7.45f,new Vector3(2.4f,0.18f,0.18f),HWoodD,parent,false);
    Box("Crossarm",pp+Vector3.up*6.85f,new Vector3(0.18f,0.18f,2.0f),HWoodD,parent,false);
    for(int i=0;i<3;i++) HCyl("Insulator",pp+new Vector3(-0.95f+i*0.95f,7.68f,0f),
        0.17f,0.12f,HWhite,parent);
    Box("PoleBox",pp+Vector3.up*3.4f+new Vector3(0.3f,0f,0f),new Vector3(0.28f,0.9f,0.7f),HMetal,parent,false);
   }
   void SagWire(Vector3 a,Vector3 b,float sag){
    int seg=7; Vector3 prev=a;
    for(int i=1;i<=seg;i++){
     float t=i/(float)seg;
     var p=Vector3.Lerp(a,b,t)+Vector3.down*(Mathf.Sin(t*Mathf.PI)*sag);
     HBeam("Wire",prev,p,0.05f,HBlack,parent); prev=p;
    }
   }
   for(int w=0;w<3;w++){
    float off=-0.95f+w*0.95f;
    SagWire(poles[0]+new Vector3(off,7.75f,0f),poles[1]+new Vector3(off,7.75f,0f),1.15f);
    SagWire(poles[2]+new Vector3(off,7.75f,0f),poles[3]+new Vector3(off,7.75f,0f),1.15f);
   }
   SagWire(poles[0]+Vector3.up*7.1f,new Vector3(29f,13.5f,29f),0.8f); // service drop to hero bldg
   SagWire(poles[2]+Vector3.up*7.1f,new Vector3(24f,10.5f,29f),0.7f);
   // phase 16: festive banner wire across the spawn corner (pole to pole
   // over the ahwa), flags on the catenary -- the first thing seen at spawn
   SagWire(poles[0]+Vector3.up*7.3f,poles[2]+Vector3.up*7.3f,1.0f);
   for(int f=0;f<9;f++){
    float t=(f+0.5f)/9f;
    var fp=Vector3.Lerp(poles[0],poles[2],t)+Vector3.up*(7.3f-Mathf.Sin(t*Mathf.PI)*1.0f-0.55f);
    var flag=Box("CornerFlag",fp,new Vector3(0.85f,1.05f,0.06f),
        Cloth[f%Cloth.Length],parent,false);
    flag.transform.localRotation=Quaternion.Euler(0f,45f,10f);
   }
   // sack pile + stacked chairs by the corner shop (density at spawn)
   foreach(var sp2 in new[]{new Vector3(29.6f,0.55f,22.5f),new Vector3(29.6f,0.55f,23.6f),
                            new Vector3(29.6f,1.35f,23.05f)})
    HSph("CornerSack",sp2,new Vector3(1.05f,0.9f,1.05f),HStone,parent);
   HSph("CornerGoods",new Vector3(29.6f,1.95f,23.05f),new Vector3(0.9f,0.45f,0.9f),
       Goods[1],parent);
   for(int i=0;i<3;i++)
    Box("StackedChair",new Vector3(23.2f,0.45f+i*0.42f,29.8f),
        new Vector3(0.65f,0.12f,0.65f),HWood,parent,false);
   // ahwa corner on the NE pavement: tables, chairs, shisha, big umbrella
   Umbrella(parent,new Vector3(27.5f,3.35f,27.5f),6.4f,HGreen); // p73 tiered, was floating disc
   HCyl("UmbPole",new Vector3(27.5f,1.7f,27.5f),0.16f,1.7f,HWoodD,parent);
   foreach(var tp in new[]{new Vector3(24.8f,0f,27.5f),new Vector3(27.5f,0f,24.6f),
                           new Vector3(30f,0f,27.8f)}){
    HCyl("AhwaTable",tp+Vector3.up*0.78f,1.25f,0.06f,HMetalL,parent);
    HCyl("AhwaLeg",tp+Vector3.up*0.39f,0.15f,0.39f,HMetal,parent);
    HSph("Teapot",tp+Vector3.up*1.02f,Vector3.one*0.36f,HMetalL,parent);
    HCyl("Shisha",tp+new Vector3(0.85f,0.42f,0.3f),0.34f,0.42f,new Color(.15f,.4f,.7f),parent);
    HBeam("ShishaStem",tp+new Vector3(0.85f,0.8f,0.3f),tp+new Vector3(0.85f,1.35f,0.3f),0.08f,Gold,parent);
    foreach(float sd in new[]{-1f,1f}){
     Box("ChairSeat",tp+new Vector3(sd*1.05f,0.5f,0f),new Vector3(0.62f,0.1f,0.62f),HWood,parent,false);
     Box("ChairBack",tp+new Vector3(sd*1.36f,0.95f,0f),new Vector3(0.09f,0.85f,0.62f),HWood,parent,false);
     foreach(float lz in new[]{-0.24f,0.24f})
      Box("ChairLeg",tp+new Vector3(sd*1.05f,0.25f,lz),new Vector3(0.09f,0.5f,0.09f),HWoodD,parent,false);
    }
   }
   // tea cart, gas bottles, crates, dumpster + bags, poster board, trees
   ContactShadow(parent,new Vector3(30.5f,0f,18f),3.2f);
   ContactShadow(parent,new Vector3(-30.2f,0f,26f),3.6f);
   ContactShadow(parent,new Vector3(30.2f,0f,-6f),3.4f);
   Box("TeaCart",new Vector3(30.5f,0.95f,18f),new Vector3(1.35f,1.35f,2.3f),
       Color.Lerp(ShopSign[2],HStone,0.5f),parent,true); // p73 faded, was blue slab
   Umbrella(parent,new Vector3(30.3f,3.15f,18f),4.2f,ShopSign[0]); // p73 tiered
   HCyl("Urn",new Vector3(30.3f,2.05f,17.4f),0.62f,0.4f,HMetalL,parent);
   TeaCartDetails(parent,new Vector3(30.5f,0f,18f));
   GasBottles(parent,new Vector3(30.6f,0f,-14f),Vector3.forward);
   for(int i=0;i<4;i++) Crate(parent,new Vector3(30.4f,0.5f+(i>1?0.95f:0f),-24f+(i%2)*1.15f),
       0.95f,i%2==0?HWood:new Color(.62f,.47f,.30f));
   CityProp(parent,"PropKayKit_Dumpster",new Vector3(-30.2f,0f,26f),90f,1.35f); // p72 ready-made, was green procedural cube
   for(int i=0;i<3;i++) TrashBag(parent,new Vector3(-29.2f,0f,23.9f+i*0.95f));
   Box("PosterBoard",new Vector3(18f,1.7f,31.9f),new Vector3(4.6f,2.5f,0.16f),HWoodD,parent,false);
   for(int i=0;i<6;i++) Box("Poster",new Vector3(16.3f+(i%3)*1.7f,2.15f-(i/3)*1.05f,32.02f),
       new Vector3(1.35f,0.9f,0.05f),Cloth[i%Cloth.Length],parent,false);
   // ficus trees in square planters + palms at the far corners
   foreach(var tp in new[]{new Vector3(30.6f,0f,6f),new Vector3(6f,0f,30.6f),
                           new Vector3(30.6f,0f,-30.6f)})
    FicusTree(parent,rng,tp,HBrick);
   Palm(parent,rng,-30.6f,-30.6f); Palm(parent,rng,-30.6f,8f);
   // parked handcart + bicycle-ish frame by the bakery side
   HandCart(parent,new Vector3(30.2f,0f,-6f),Vector3.forward,0);
   // ---- phase 17A spawn-street density (hero block only) ----
   // newspaper/magazine stand on the east pavement, sloped rack of
   // coloured covers under a small canopy, facing the street
   ContactShadow(parent,new Vector3(31.5f,0f,23.5f),3.0f);
   Box("NewsStand",new Vector3(31.5f,0.95f,23.5f),new Vector3(1.15f,1.35f,2.5f),
       Color.Lerp(HTeal,HStone,0.42f),parent,true); // p73 faded teal booth
   Box("NewsStandStripe",new Vector3(32.09f,1.52f,23.5f),new Vector3(0.05f,0.22f,2.5f),
       HWhite,parent,false);
   Box("NewsStandBase",new Vector3(31.5f,0.34f,23.5f),new Vector3(1.3f,0.24f,2.65f),
       HStoneD,parent,false);
   var rack=Box("NewsRack",new Vector3(32.12f,1.25f,23.5f),
       new Vector3(0.1f,1.25f,2.35f),HWoodD,parent,false);
   rack.transform.localRotation=Quaternion.Euler(0f,0f,-16f);
   for(int row=0;row<2;row++) for(int col=0;col<4;col++){
    var mag=Box("Magazine",new Vector3(32.2f-row*0.17f,1.62f-row*0.58f,
        22.62f+col*0.58f),new Vector3(0.06f,0.5f,0.44f),
        Cloth[(row*4+col)%Cloth.Length],parent,false);
    mag.transform.localRotation=Quaternion.Euler(0f,0f,-16f);
   }
   for(int i=0;i<4;i++){ // p73 striped canopy, thin front bar + poles
    var nc=Box("NewsCanopy",new Vector3(31.7f,2.05f,22.45f+i*0.7f),
        new Vector3(1.9f,0.09f,0.72f),
        i%2==0?Color.Lerp(ShopSign[0],HWhite,0.38f):HWhite,parent,false);
    nc.transform.localRotation=Quaternion.Euler(0f,0f,12f);
    Box("NewsValance",new Vector3(32.58f,1.72f,22.45f+i*0.7f),
        new Vector3(0.06f,0.34f,0.58f),
        i%2==0?HWhite:Color.Lerp(ShopSign[0],HWhite,0.38f),parent,false);
   }
   HBeam("NewsCanopyBar",new Vector3(32.6f,1.90f,22.1f),
         new Vector3(32.6f,1.90f,24.9f),0.11f,Color.Lerp(ShopSign[0],HWhite,0.38f),parent);
   foreach(float pz in new[]{22.25f,24.75f})
    HBeam("NewsCanopyPole",new Vector3(32.55f,0.28f,pz),
        new Vector3(32.55f,1.88f,pz),0.11f,HMetal,parent);
   HSph("NewsLantern",new Vector3(32.45f,1.62f,23.5f),Vector3.one*0.36f,HLit,parent); LanternCage(parent,new Vector3(32.45f,1.62f,23.5f),0.18f);
   // parked scooter pair (delivery top-boxes) + bicycle, kerb side
   ContactShadow(parent,new Vector3(31.65f,0f,-11f),2.4f);
   ParkedScooter(parent,new Vector3(31.65f,0.28f,-11f),Vector3.forward,
       Vector3.right,HTeal);
   ContactShadow(parent,new Vector3(-6f,0f,31.65f),2.4f);
   ParkedScooter(parent,new Vector3(-6f,0.28f,31.65f),Vector3.right,
       Vector3.forward,ShopSign[0]);
   ParkedBike(parent,new Vector3(24f,0.28f,31.65f),Vector3.right,
       Vector3.forward,HGreen);
   // potted-plant row along the north shopfronts + crate stack east
   foreach(float px in new[]{-18f,-12f,10f,14.5f})
    PottedPlant(parent,rng,new Vector3(px,0.28f,31.7f),Vector3.right,HBrick,1.05f);
   Crate(parent,new Vector3(30.5f,0.78f,-17f),1.0f,HWood);
   Crate(parent,new Vector3(30.5f,1.68f,-17.1f),0.85f,new Color(.62f,.47f,.30f));
   HSph("CornerSack",new Vector3(30.5f,0.72f,-15.8f),new Vector3(1.0f,0.88f,1.0f),
       HStone,parent);
   HSph("CornerGoods",new Vector3(30.5f,2.28f,-17.1f),new Vector3(0.85f,0.42f,0.85f),
       Goods[2],parent);
   // string lights along both spawn shopfronts, sagging between fixings
   foreach(bool east in new[]{true,false}){
    Vector3 prev=east?new Vector3(30.2f,4.95f,-4f):new Vector3(-4f,4.95f,30.2f);
    for(int seg=1;seg<=4;seg++){
     float t=-4f+seg*8f;
     var pt=east?new Vector3(30.2f,4.95f,t):new Vector3(t,4.95f,30.2f);
     var mid=(prev+pt)/2f+Vector3.down*0.38f;
     HBeam("ShopString",prev,mid,0.04f,HBlack,parent);
     HBeam("ShopString",mid,pt,0.04f,HBlack,parent);
     for(int b=0;b<2;b++){
      float f=0.3f+b*0.4f;
      var bp=Vector3.Lerp(prev,pt,f)+Vector3.down*(Mathf.Sin(f*Mathf.PI)*0.38f+0.16f);
      HSph("ShopBulb",bp,Vector3.one*0.3f,HLit,parent);
     }
     prev=pt;
    }
   }
  }

  // District street props: the hero prop vocabulary (double-arm lamps,
  // utility poles + sagging wires, ficus/palms, ahwa corner, tea cart, gas
  // bottles, crates, dumpster, poster board, handcart, benches, bus stop)
  // mirrored to a random corner and flavoured per district. New blocks get
  // no poles/wires (underground) and neat planters instead of clutter.
  void DistrictProps(Transform parent,System.Random rng,int district,int clothOff,int goodsOff){
   int sx=rng.NextDouble()<0.5?-1:1, sz=rng.NextDouble()<0.5?-1:1;
   Vector3 P(float x,float z)=>new Vector3(sx*x,0f,sz*z);
   // phase71 ready-made props, mirrored with the district corner
   CityProp(parent,"PropKayKit_Bench",P(30.2f,8f),sx>0?-90f:90f,0.9f);
   CityProp(parent,"PropKenney_Planter",P(30.2f,14f),0f,0.8f);
   CityProp(parent,"PropKayKit_Bush",P(8f,30.2f),0f,0.9f);
   CityProp(parent,"PropKenney_ConstructionCone",P(31f,-8f),0f,0.75f);
   CityProp(parent,district==1?"PropKenney_ParasolB":"PropKayKit_BoxB",
       P(26.5f,30.2f),rng.Next(360),district==1?2.6f:0.8f);
   Color lampCol=district==1?HWoodD:district==2?new Color(.16f,.38f,.36f):district==3?HMetalL:HMetal; // p211 lamp paint per district
   foreach(var lp in new[]{P(30.8f,30.8f),P(30.8f,-2f),P(-2f,30.8f)}){
    HCyl("LampPost",lp+Vector3.up*3.1f,0.3f,3.1f,lampCol,parent);
    HCyl("LampBase",lp+Vector3.up*0.45f,0.62f,0.45f,lampCol,parent);
    foreach(float sd in new[]{-1f,1f}){
     HBeam("LampArm",lp+Vector3.up*6.15f,lp+new Vector3(sd*1.7f,6.55f,0f),0.13f,lampCol,parent);
     Box("LampHead",lp+new Vector3(sd*1.85f,6.5f,0f),new Vector3(1.05f,0.2f,0.45f),HLit,parent,false);
     HSph("LampGlow",lp+new Vector3(sd*1.85f,6.34f,0f),new Vector3(0.55f,0.24f,0.4f),HLit,parent);
    }
   }
   if(district!=3){ // utility poles + sagging wires (not in new blocks)
    var poles=new[]{P(31.2f,12f),P(31.2f,-20f),P(12f,31.2f),P(-20f,31.2f)};
    foreach(var pp in poles){
     Box("Pole",pp+Vector3.up*3.9f,new Vector3(0.34f,7.8f,0.34f),HWoodD,parent,false);
     Box("Crossarm",pp+Vector3.up*7.45f,new Vector3(2.4f,0.18f,0.18f),HWoodD,parent,false);
     Box("Crossarm",pp+Vector3.up*6.85f,new Vector3(0.18f,0.18f,2.0f),HWoodD,parent,false);
     for(int i=0;i<3;i++) HCyl("Insulator",pp+new Vector3(-0.95f+i*0.95f,7.68f,0f),
         0.17f,0.12f,HWhite,parent);
     Box("PoleBox",pp+Vector3.up*3.4f+new Vector3(0.3f,0f,0f),new Vector3(0.28f,0.9f,0.7f),HMetal,parent,false);
    }
    void SagWire(Vector3 a,Vector3 b,float sag){
     int seg=5; Vector3 prev=a;
     for(int i=1;i<=seg;i++){ float t=i/(float)seg;
      var pt=Vector3.Lerp(a,b,t)+Vector3.down*(Mathf.Sin(t*Mathf.PI)*sag);
      HBeam("Wire",prev,pt,0.05f,HBlack,parent); prev=pt; }
    }
    foreach(float off in new[]{-0.95f,0.95f}){
     SagWire(poles[0]+new Vector3(off,7.75f,0f),poles[1]+new Vector3(off,7.75f,0f),1.15f);
     SagWire(poles[2]+new Vector3(off,7.75f,0f),poles[3]+new Vector3(off,7.75f,0f),1.15f);
    }
    SagWire(poles[0]+Vector3.up*7.1f,P(29f,29f)+Vector3.up*12f,0.8f); // service drop
    if(district<=1){ // phase 16 corner banner wire + flags (shaabi/market)
     SagWire(poles[0]+Vector3.up*7.3f,poles[2]+Vector3.up*7.3f,1.0f);
     for(int f=0;f<7;f++){
      float t=(f+0.5f)/7f;
      var fp=Vector3.Lerp(poles[0],poles[2],t)
             +Vector3.up*(7.3f-Mathf.Sin(t*Mathf.PI)*1.0f-0.55f);
      int fci=(clothOff+f)%Cloth.Length; if(fci==4)fci=0; // p241 no cream blank board
      // p243: single faded panels read as blank boards above the market.
      // Smaller two-tone split pennants with a hem stripe instead.
      Phase243Facades++;
      for(int fs=0;fs<2;fs++){
       var flag=Box("CornerFlag",fp+Vector3.up*(0.42f-fs*0.30f),
           new Vector3(0.42f,0.30f,0.05f),
           fs==0?Cloth[fci]:Cloth[(fci+3)%Cloth.Length],parent,false);
       flag.transform.localRotation=Quaternion.Euler(0f,sx*sz*45f,10f); }
     }
    }
   }
   // trees: palms on the riverside, ficus in planters elsewhere
   foreach(var tp in new[]{P(30.6f,6f),P(6f,30.6f),P(30.6f,-30.6f),P(-30.6f,30.6f)}){
    if(district==2||(district!=3&&rng.NextDouble()<0.25)){ Palm(parent,rng,tp.x,tp.z); continue; }
    FicusTree(parent,rng,tp,district==3?HStoneD:HBrick);
   }
   // ahwa corner (shaabi/market) or benches + planters (riverside/new)
   if(district<=1&&rng.NextDouble()<0.5){
    var ac=P(27.5f,27.5f);
    Umbrella(parent,ac+Vector3.up*3.35f,6.4f,district==1?new Color(.82f,.59f,.20f):HGreen); // p211 market mustard ahwa
    HCyl("UmbPole",ac+Vector3.up*1.7f,0.16f,1.7f,HWoodD,parent);
    foreach(var tp in new[]{P(24.8f,27.5f),P(27.5f,24.6f),P(30f,27.8f)}){
     HCyl("AhwaTable",tp+Vector3.up*0.78f,1.25f,0.06f,HMetalL,parent);
     HCyl("AhwaLeg",tp+Vector3.up*0.39f,0.15f,0.39f,HMetal,parent);
     HSph("Teapot",tp+Vector3.up*1.02f,Vector3.one*0.36f,HMetalL,parent);
     HCyl("Shisha",tp+new Vector3(0.85f,0.42f,0.3f),0.34f,0.42f,new Color(.15f,.4f,.7f),parent);
     foreach(float sd in new[]{-1f,1f}){
      Box("ChairSeat",tp+new Vector3(sd*1.05f,0.5f,0f),new Vector3(0.62f,0.1f,0.62f),HWood,parent,false);
      Box("ChairBack",tp+new Vector3(sd*1.36f,0.95f,0f),new Vector3(0.09f,0.85f,0.62f),HWood,parent,false);
      foreach(float lz in new[]{-0.24f,0.24f})
       Box("ChairLeg",tp+new Vector3(sd*1.05f,0.25f,lz),new Vector3(0.09f,0.5f,0.09f),HWoodD,parent,false);
     }
    }
   } else {
    foreach(float t in new[]{18f,24f}){
     var bp=P(t,30.9f);
     Box("Bench",bp+Vector3.up*0.5f,new Vector3(2.8f,0.16f,0.75f),HWood,parent,false);
     Box("BenchBack",bp+new Vector3(0f,1.0f,sz*0.38f),new Vector3(2.8f,0.7f,0.13f),HWood,parent,false);
     foreach(float lx in new[]{-1.2f,1.2f})
      Box("BenchLeg",bp+new Vector3(lx,0.25f,0f),new Vector3(0.16f,0.5f,0.65f),HMetal,parent,false);
     var pl=P(t-4.5f,30.9f);
     Box("Planter",pl+Vector3.up*0.35f,new Vector3(1.9f,0.7f,0.95f),district==2?HTeal:district==3?HStoneD:HBrick,parent,false); // p211 planter paint
     HSph("Shrub",pl+Vector3.up*0.95f,new Vector3(1.7f,0.85f,0.85f),HLeafL,parent);
     HSph("Shrub",pl+new Vector3(0.45f,1.25f,0f),new Vector3(1.0f,0.65f,0.7f),HLeaf,parent);
    }
   }
   if(district<=2&&rng.NextDouble()<0.55){ // tea cart
    var tc=P(30.5f,18f);
    ContactShadow(parent,tc,3.2f);
    Box("TeaCart",tc+Vector3.up*0.95f,new Vector3(1.35f,1.35f,2.3f),
        Color.Lerp(ShopSign[2],HStone,0.5f),parent,true); // p73 faded
    Umbrella(parent,tc+new Vector3(-0.2f,3.15f,0f),4.2f,DistrictPaint[district][0]); // p211 tea-cart umbrella = district paint
    HCyl("Urn",tc+new Vector3(-0.2f,2.05f,-0.6f),0.62f,0.4f,HMetalL,parent);
    TeaCartDetails(parent,tc);
   }
   if(district<=1){ // gas bottles + crates + poster board + handcart clutter
    GasBottles(parent,P(30.6f,-14f),Vector3.forward);
    for(int i=0;i<4;i++){ var cp=P(30.4f,-24f+(i%2)*1.15f);
     Crate(parent,cp+Vector3.up*(0.5f+(i>1?0.95f:0f)),0.95f,
         i%2==0?HWood:new Color(.62f,.47f,.30f)); }
    // sack pile between crates and gas bottles (phase 16 pavement density)
    foreach(float sz2 in new[]{-19.8f,-18.7f}){
     var sp3=P(30.3f,sz2);
     HSph("SackPile",sp3+Vector3.up*0.55f,new Vector3(1.05f,0.9f,1.05f),HStone,parent); }
    HSph("SackGoods",P(30.3f,-19.25f)+Vector3.up*1.3f,new Vector3(0.9f,0.5f,0.9f),
        Goods[(goodsOff+1)%Goods.Length],parent);
    var pb=P(18f,31.9f);
    Box("PosterBoard",pb+Vector3.up*1.7f,new Vector3(4.6f,2.5f,0.16f),HWoodD,parent,false);
    for(int i=0;i<6;i++){ var pp2=P(16.3f+(i%3)*1.7f,32.02f);
     Box("Poster",pp2+Vector3.up*(2.15f-(i/3)*1.05f),new Vector3(1.35f,0.9f,0.05f),
         Cloth[(clothOff+i%3)%Cloth.Length],parent,false); }
    if(rng.NextDouble()<0.6)
     HandCart(parent,P(30.2f,-6f),new Vector3(0f,0f,sz),goodsOff);
   }
   // dumpster + bags on the far corner, bus stop on one edge sometimes
   var dp=P(-30.2f,26f);
   ContactShadow(parent,dp,3.6f);
   CityProp(parent,"PropKayKit_Dumpster",dp,sx>0?90f:-90f,1.35f); // p72 ready-made dumpster
   for(int i=0;i<3;i++) TrashBag(parent,P(-29.2f,23.9f+i*0.95f));
   if(rng.NextDouble()<0.35){
    float bx=(float)(rng.NextDouble()-.5)*30f; var bs=new Vector3(bx,0f,sz*30.2f);
    foreach(float sd in new[]{-2.2f,2.2f})
     Box("BusPost",bs+new Vector3(sd,1.4f,0f),new Vector3(0.16f,2.8f,0.16f),HMetal,parent,false);
    Box("BusRoof",bs+Vector3.up*2.9f,new Vector3(5.4f,0.14f,1.9f),DistrictPaint[district][0],parent,false); // p211 bus-stop roof
    Box("BusBench",bs+new Vector3(0f,0.55f,-sz*0.4f),new Vector3(4.4f,0.14f,0.55f),HWood,parent,false);
    Box("BusSign",bs+new Vector3(3.2f,2.5f,sz*0.6f),new Vector3(0.9f,1.1f,0.1f),DistrictPaint[district][0],parent,false); // p211 bus-stop sign
   }
  }

  // ---- Phase 17A hawari (حارة) dressing ----------------------------------
  // The alley cross between the four buildings, now 3.2-5.0m wide, dressed
  // as a lived-in Egyptian حارة instead of a bare gap: paved floor with
  // centre drain, cross bands, worn patches and entrance steps up to the
  // pavement; stone entrance arches (pilasters + rounded columns, lintel
  // sign board, flattened voussoir arch, hanging lantern, flanking pots)
  // at the mouths; laundry strung across both arms and diagonally over
  // the crossing; sagging service cables and bracket wall lamps; and
  // wall-hugging stations alternating sides along both arms -- crate
  // stacks, parked scooters/bicycles, potted plants, gas bottles,
  // barrel+sacks, stoops with steps/chair/pot, AC units dripping into a
  // bucket over a puddle, benches, hanging blade signs. Props hug the
  // walls (inner edge ~0.9-1.0m off the wall, alternating sides) so a
  // >=2.2m clear channel survives even in a 3.2m shaabi alley; no
  // colliders on props (existing clutter convention), floor slabs do
  // collide. District character: shaabi/market densest with arches and
  // gas bottles, riverside more pots and one arch, new blocks plain
  // portal frames, no laundry/cables/gas. Hero block: all four arches,
  // 14 stations, two Arabic hanging signs. Everything is batch geometry
  // in palette colours the chunk already carries, so combined draw calls
  // are unchanged; ~140-200 items/block district, ~300 hero (one chunk).
  void DistrictAlley(Transform parent,System.Random rng,int district,float gapX,float gapZ,int clothOff)=>
   Hawari(parent,rng,district,gapX,gapZ,clothOff,false);
  void HeroAlley(Transform parent,System.Random rng)=>
   Hawari(parent,rng,0,3.8f,3.8f,0,true);

  void Hawari(Transform parent,System.Random rng,int district,float gapX,float gapZ,
              int clothOff,bool hero){
   Color trim=district==3?HStoneD:DistrictPaint[district][0];
   // Paved floor arms (collide: the player walks the حارة) + drain/bands.
   // 20A worn concrete, not pale planks: darker HPaveD body (the HPave
   // top UV stretched its tile joints into long pale strips), flush
   // transverse slab joints every 3.2m, damp strips along both walls.
   Box("AlleyFloor",new Vector3(0f,0f,0f),new Vector3(gapX,0.16f,57.6f),HStreak,parent,true); // phase23 worn dark, not pale planks
   Box("AlleyFloor",new Vector3(0f,0.006f,0f),new Vector3(57.6f,0.16f,gapZ),HStreak,parent,true);
   foreach(bool armZ in new[]{true,false}){
    float gap=armZ?gapX:gapZ; float top=armZ?0.08f:0.086f;
    Box("AlleyDrain",new Vector3(0f,top+0.004f,0f),
        armZ?new Vector3(0.45f,0.008f,57.6f):new Vector3(57.6f,0.008f,0.45f),
        HBlack,parent,false); // p95 dark drain channel: p94 pale blue-grey stripe down the حارة
    for(int gr=0;gr<9;gr++){ float gt=-27.2f+gr*6.4f; Phase137Alley++; // p137 drain grate bars: p136 alley drain was one bare dark stripe in foreground
     foreach(float gb in new[]{-0.16f,0f,0.16f})
      Box("AlleyDrainBar",armZ?new Vector3(gb,top+0.010f,gt):new Vector3(gt,top+0.010f,gb),
          armZ?new Vector3(0.06f,0.012f,0.42f):new Vector3(0.42f,0.012f,0.06f),
          new Color(.385f,.355f,.31f),parent,false); } // joint tone: HMetal read as white dashes in r1 foreground
    foreach(float sd in new[]{-1f,1f}) // damp/worn strip at each wall foot
     Box("AlleyEdge",armZ?new Vector3(sd*(gap/2f-0.28f),top+0.003f,0f)
                         :new Vector3(0f,top+0.003f,sd*(gap/2f-0.28f)),
         armZ?new Vector3(0.56f,0.006f,57.6f):new Vector3(57.6f,0.006f,0.56f),
         HStreak,parent,false);
    for(int i=0;i<17;i++){ float t=-25.6f+i*3.2f; Phase102Alley++; Phase105Alley++; // p102 sett joints: p101 3.2m pale slabs
     Box("AlleyJoint",armZ?new Vector3(0f,top+0.009f,t):new Vector3(t,top+0.009f,0f),
         armZ?new Vector3(gap,0.010f,0.045f):new Vector3(0.045f,0.010f,gap),
         new Color(.385f,.355f,.31f),parent,false); } // p105 narrower/nearer floor tone
    foreach(float lo in new[]{-0.30f,0.30f}){ Phase102Alley++; // p195 fewer sett lines
     Box("AlleySettLine",armZ?new Vector3(lo*gap,top+0.009f,0f):new Vector3(0f,top+0.009f,lo*gap),
         armZ?new Vector3(0.04f,0.010f,57.6f):new Vector3(57.6f,0.010f,0.04f),
         new Color(.390f,.360f,.315f),parent,false); }
    for(int i=0;i<6;i++){ float t=-24f+i*9.6f; // cross bands, flush
     Box("AlleyBand",armZ?new Vector3(0f,top+0.005f,t):new Vector3(t,top+0.005f,0f),
         armZ?new Vector3(gap,0.01f,0.55f):new Vector3(0.55f,0.01f,gap),
         district<=1?new Color(.48f,.42f,.35f):HStoneD,parent,false); } // p95 band cooled: p94 floor flat peach
    for(int i=0;i<3;i++){ // worn dark patches, flush skins
     float t=-18f+i*17f+(float)rng.NextDouble()*4f;
     float off=(rng.NextDouble()<0.5?-1f:1f)*gap*0.26f;
     Phase101Alley++;
     HCyl("AlleyPatch",armZ?new Vector3(off,top+0.004f,t):new Vector3(t,top+0.004f,off),
          0.72f,0.004f,new Color(.355f,.325f,.275f),parent); } // p101b warm-dark: r1 still pale grey heptagon in foreground
    // p40 worn centre runner + damp puddles: alley floor read as one
    // flat pale slab in p39 shot
    for(int rs=0;rs<18;rs++){ float rt=-28f+rs*3.2f; Phase102Alley++;
     Box("AlleyRunner",armZ?new Vector3(0f,top+0.0035f,rt):new Vector3(rt,top+0.0035f,0f),
        armZ?new Vector3(gap*0.52f,0.005f,3.12f):new Vector3(3.12f,0.005f,gap*0.52f),
        rs%2==0?new Color(.405f,.375f,.328f):new Color(.393f,.363f,.318f),parent,false); } // p105 runner checker halved
    for(int pd=0;pd<2;pd++){ float pt=-21f+pd*28f+(float)rng.NextDouble()*5f;
     float po=(rng.NextDouble()<0.5?-1f:1f)*gap*0.22f;
     Phase101Alley++;
     float pdia=0.34f+(float)rng.NextDouble()*0.22f;
     var pcol=new Color(.335f,.305f,.255f); // p101b warm-dark damp, not blue-grey
     HCyl("AlleyPuddle",armZ?new Vector3(po,top+0.006f,pt):new Vector3(pt,top+0.006f,po),
          pdia,0.004f,pcol,parent);
     HCyl("AlleyPuddle",armZ?new Vector3(po+0.16f,top+0.007f,pt+0.12f):new Vector3(pt+0.12f,top+0.007f,po+0.16f),
          pdia*0.62f,0.004f,pcol,parent); } // overlap breaks heptagon edge
    foreach(float sgn in new[]{-1f,1f}){ // entrance steps up to the pavement
     Box("AlleyStep",armZ?new Vector3(0f,0.10f,sgn*28.35f):new Vector3(sgn*28.35f,0.10f,0f),
         armZ?new Vector3(gap-0.3f,0.20f,0.95f):new Vector3(0.95f,0.20f,gap-0.3f),
         HStoneD,parent,false); // p95 step stone down: p94 foreground peach slab
     Box("AlleyStep",armZ?new Vector3(0f,0.065f,sgn*27.5f):new Vector3(sgn*27.5f,0.065f,0f),
         armZ?new Vector3(gap-0.3f,0.13f,0.8f):new Vector3(0.8f,0.13f,gap-0.3f),
         HPaveD,parent,false);
    }
   }
   // entrance arches: hero all four mouths, shaabi/market a facing pair,
   // riverside one, new blocks plain portal frames
   bool archZ=hero||rng.NextDouble()<0.5;
   if(hero) foreach(bool az in new[]{true,false}) foreach(float sgn in new[]{-1f,1f})
    HawariArch(parent,rng,az,sgn,az?gapX:gapZ,trim,clothOff,false);
   else if(district<=1) foreach(float sgn in new[]{-1f,1f})
    HawariArch(parent,rng,archZ,sgn,archZ?gapX:gapZ,trim,clothOff,false);
   else if(district==2)
    HawariArch(parent,rng,archZ,1f,archZ?gapX:gapZ,trim,clothOff,false);
   else foreach(float sgn in new[]{-1f,1f})
    HawariArch(parent,rng,archZ,sgn,archZ?gapX:gapZ,trim,clothOff,true);
   // laundry across both arms (+ diagonal over the crossing, shaabi/market)
   float[] lineT={-19f,-9.5f,9.5f,19f};
   int linesZ=hero?2:district==0?2:district==1?1:district==2?1:0; // p195 declutter: spaced laundry
   int linesX=hero?1:district==0?1:district==1?1:district==2?0:0;
   for(int i=0;i<linesZ;i++) HawariLaundry(parent,rng,true,lineT[i],gapX,clothOff,hero);
   for(int i=0;i<linesX;i++) HawariLaundry(parent,rng,false,lineT[(i*2+1)%4],gapZ,clothOff,hero);
   if(false){ // p195 diagonal laundry removed
    var da=new Vector3(-gapX/2f,6.9f,-gapZ/2f); var db=new Vector3(gapX/2f,6.5f,gapZ/2f);
    var dm=(da+db)/2f+Vector3.down*0.35f;
    HBeam("AlleyLine",da,dm,0.045f,HBlack,parent);
    HBeam("AlleyLine",dm,db,0.045f,HBlack,parent);
    for(int cl=0;cl<2;cl++){
     var lp=Vector3.Lerp(da,db,0.32f+cl*0.36f)+Vector3.down*0.62f; Phase115Laundry++;
     // p81: folded strips, was one flat rectangle
     for(int fs=0;fs<3;fs++){
      var cloth=Box("Laundry",lp+new Vector3(-0.17f+fs*0.17f,-(fs%2)*0.08f,0.17f-fs*0.17f),
          new Vector3(0.23f,0.68f-(fs%2)*0.16f,0.04f), // p115 garment scale
          Color.Lerp(Cloth[(clothOff+cl*2)%Cloth.Length],Canvas,0.55f),parent,false);
      cloth.transform.localRotation=Quaternion.Euler(0f,45f,0f); }
    }
   }
   // sagging service cables across the arms (underground in new blocks)
   if(district!=3) foreach(var cab in new[]{new Vector3(1f,-14f,4.5f)}){ // p195 one cable
    bool az=cab.x>0.5f; float gap=az?gapX:gapZ;
    var A=az?Vector3.forward:Vector3.right; var C=az?Vector3.right:Vector3.forward;
    Vector3 prev=C*(-gap/2f)+A*cab.y+Vector3.up*cab.z;
    for(int seg=1;seg<=3;seg++){
     float f=seg/3f;
     var pt=C*(-gap/2f+f*gap)+A*cab.y
            +Vector3.up*(cab.z-Mathf.Sin(f*Mathf.PI)*0.4f);
     HBeam("AlleyCable",prev,pt,0.045f,HBlack,parent); prev=pt;
    }
    Box("AlleyJunction",C*(-gap/2f+0.16f)+A*cab.y+Vector3.up*(cab.z-0.55f),
        az?new Vector3(0.3f,0.7f,0.55f):new Vector3(0.55f,0.7f,0.3f),HMetal,parent,false);
   }
   // bracket wall lamps alternating sides along the arms
   int lamps=hero?2:2; // p195 fewer lanterns
   for(int i=0;i<lamps;i++){
    bool az=i%2==0; float gap=az?gapX:gapZ, side=i%4<2?1f:-1f;
    float t=-16.5f+i*22f;
    var A=az?Vector3.forward:Vector3.right; var C=az?Vector3.right:Vector3.forward;
    var wall=C*(side*gap/2f)+A*t;
    HBeam("AlleyLampArm",wall+Vector3.up*3.55f,
          wall-C*(side*0.55f)+Vector3.up*3.68f,0.06f,HMetal,parent);
    var lampC=wall-C*(side*0.58f)+Vector3.up*3.50f;
    HSph("AlleyLamp",lampC,Vector3.one*0.32f,HLit,parent); // phase18: was a view-blocking orb
    CityGenerator.Phase124Alley++; // p124 lantern cage: p123 bare yellow orb on a stick
    HCyl("AlleyLampCap",lampC+Vector3.up*0.20f,0.44f,0.06f,HBlack,parent);
    HCyl("AlleyLampBase",lampC-Vector3.up*0.19f,0.36f,0.05f,HBlack,parent);
    HBeam("AlleyLampDrop",lampC-Vector3.up*0.24f,lampC-Vector3.up*0.38f,0.035f,HMetal,parent);
    foreach(var rib in new[]{Vector3.right,Vector3.forward,-Vector3.right,-Vector3.forward})
     HBeam("AlleyLampRib",lampC+rib*0.185f+Vector3.up*0.18f,
           lampC+rib*0.185f-Vector3.up*0.18f,0.042f,HBlack,parent);
   }
   // crossing: shrine lamp on a wire + lantern cluster (shaabi/market)
   HBeam("AlleyWire",new Vector3(-gapX/2f,4.95f,0f),new Vector3(gapX/2f,4.95f,0f),
         0.05f,HBlack,parent);
   HSph("AlleyLamp",new Vector3(0f,4.22f,0f),Vector3.one*0.36f,HLit,parent);
   HCyl("AlleyLampCap",new Vector3(0f,4.44f,0f),0.50f,0.07f,HBlack,parent);
   HCyl("AlleyLampBase",new Vector3(0f,4.02f,0f),0.38f,0.05f,HBlack,parent);
   if(false) foreach(float sd in new[]{-1f,1f}){ // p195 crossing cluster removed, central lamp stays
    HSph("AlleyLantern",new Vector3(sd*0.55f,4.55f,0f),Vector3.one*0.27f,HLit,parent);
    HCyl("AlleyLanternCap",new Vector3(sd*0.55f,4.71f,0f),0.38f,0.05f,HBlack,parent);
    HCyl("AlleyLanternBase",new Vector3(sd*0.55f,4.40f,0f),0.30f,0.04f,HBlack,parent); }
   HawariWallDressing(parent,rng,district,gapX,gapZ,hero);
   // wall-hugging stations, alternating sides, seeded along both arms
   int stations=hero?7:district==0?6:district==1?5:district==2?4:3; // p195 ~50% fewer ground stations, wider channel
   var cand=new System.Collections.Generic.List<Vector3>();
   foreach(bool az in new[]{true,false})
    foreach(float t in new[]{-22f,-16.5f,-11f,-6.5f,6.5f,11f,16.5f,22f})
     cand.Add(new Vector3(az?1f:0f,t,0f));
   var usedSides=new System.Collections.Generic.Dictionary<string,float>();
   for(int i=0;i<stations&&cand.Count>0;i++){
    int k=rng.Next(cand.Count); var cd=cand[k]; cand.RemoveAt(k);
    bool az=cd.x>0.5f;
    float side=(i%2==0?1f:-1f)*(rng.NextDouble()<0.25?-1f:1f);
    // phase 18 colliders: never dress both walls at the same station --
    // opposing props would leave <1m clear in a 3.2m حارة
    string key=(az?"z":"x")+cd.y.ToString("0.0");
    if(usedSides.TryGetValue(key,out float otherSide)&&otherSide!=side)
      side=otherSide;
    usedSides[key]=side;
    HawariStation(parent,rng,district,az,cd.y,side,az?gapX:gapZ,clothOff,hero);
   }
   if(hero){ // Arabic hanging signs facing the north/east mouths (spawn side)
    HawariBlade(parent,true,19.5f,1f,gapX,trim,"حارة النور");
    HawariBlade(parent,false,19.5f,-1f,gapZ,trim,"قهوة الحارة");
   }
  }

  // Collider-only box for alley props/arches (phase 18): no renderer, so
  // CombineChunk leaves it alone and ChunkCuller still owns its lifetime.
  // Sized to the prop's real footprint, inner edge <=~1.0m off the wall.
  static void AlleyHit(Transform parent,Vector3 pos,Vector3 size){
   var go=new GameObject("AlleyHit"); go.transform.SetParent(parent,false);
   go.transform.localPosition=pos;
   var c=go.AddComponent<BoxCollider>(); c.size=size; }
  // Entrance arch at one alley mouth (along = sgn*27.6, at the mouth
  // street wall): pilasters with rounded columns, lintel + sign board,
  // flattened voussoir arch with keystone, hanging lantern, flanking pots.
  void HawariArch(Transform parent,System.Random rng,bool armZ,float sgn,float gap,
                  Color trim,int clothOff,bool portalOnly){
   var A=armZ?Vector3.forward:Vector3.right; var C=armZ?Vector3.right:Vector3.forward;
   Vector3 P(float across,float y,float alongOff)=>
    C*across+Vector3.up*y+A*(sgn*27.6f+alongOff);
   void AB(float across,float y,float alongOff,float sAcross,float sY,float sAlong,Color col)=>
    Box("HawariArch",P(across,y,alongOff),
        armZ?new Vector3(sAcross,sY,sAlong):new Vector3(sAlong,sY,sAcross),
        col,parent,false);
   foreach(float sd in new[]{-1f,1f}){
    AB(sd*(gap/2f-0.22f),1.8f,0f,0.5f,3.6f,0.85f,HStone);          // pilaster
    AlleyHit(parent,P(sd*(gap/2f-0.22f),1.8f,0f),
        armZ?new Vector3(0.5f,3.6f,0.85f):new Vector3(0.85f,3.6f,0.5f));
    HCyl("ArchColumn",P(sd*(gap/2f-0.5f),1.8f,0f),0.44f,1.8f,HStone,parent);
    AB(sd*(gap/2f-0.22f),3.72f,0f,0.72f,0.28f,1.05f,HStoneD);      // capital
    AB(sd*(gap/2f-0.22f),0.25f,0f,0.66f,0.5f,1.0f,HStoneD);        // base
    PottedPlant(parent,rng,P(sd*(gap/2f-0.48f),0.28f,sgn*1.7f),A,HBrick,0.65f); // phase27: was 0.9, blocked the mouth
   }
   AB(0f,4.12f,0f,gap+0.5f,0.55f,0.8f,trim);                        // lintel
   AB(0f,4.12f,sgn*0.46f,gap*0.68f,0.42f,0.1f,HWhite);             // sign board
   AB(0f,4.12f,sgn*0.53f,gap*0.52f,0.24f,0.06f,trim);              // sign inset
   { var nOut=A*sgn; float rotOut=Mathf.Atan2(nOut.x,nOut.z)*Mathf.Rad2Deg+180f; // p240 arch board was blank green/white slab (phase239-alley)
     SignText(parent,"أهلاً بيكم",P(0f,4.12f,sgn*0.60f),rotOut,0.30f,gap*0.50f);
     SignText(parent,"أهلاً بيكم",P(0f,4.12f,-sgn*0.46f),rotOut+180f,0.30f,gap*0.50f); }
   if(!portalOnly){
    float R=gap/2f-0.05f;
    for(int i=0;i<6;i++){ // voussoir stones on a flattened semicircle
     float th=(15f+i*30f)*Mathf.Deg2Rad;
     var stone=Box("ArchStone",P(Mathf.Cos(th)*R,4.4f+Mathf.Sin(th)*R*0.72f,0f),
         armZ?new Vector3(0.95f,0.55f,0.7f):new Vector3(0.7f,0.55f,0.95f),
         i%2==0?HStone:HStoneD,parent,false);
     stone.transform.localRotation=armZ
        ?Quaternion.Euler(0f,0f,15f+i*30f-90f)
        :Quaternion.Euler(90f-(15f+i*30f),0f,0f);
    }
    AB(0f,4.5f+R*0.72f,0f,0.55f,0.85f,0.78f,trim);                 // keystone
   }
   HBeam("ArchLanternWire",P(0f,3.85f,0f),P(0f,3.62f,0f),0.04f,HBlack,parent);
   // phase18: two small side lanterns, not one orb in the camera path
   foreach(float sd in new[]{-1f,1f}){
    var alc=P(sd*(gap/2f-0.55f),3.62f,0f);
    HSph("ArchLantern",alc,Vector3.one*0.22f,HLit,parent);
    CityGenerator.Phase124Alley++; // p124 arch lantern cage: p123 bare orb beside alley sign
    HCyl("ArchLanternCap",alc+Vector3.up*0.14f,0.32f,0.05f,HBlack,parent);
    HCyl("ArchLanternBase",alc-Vector3.up*0.13f,0.26f,0.04f,HBlack,parent);
    foreach(var rib in new[]{Vector3.right,Vector3.forward,-Vector3.right,-Vector3.forward})
     HBeam("ArchLanternRib",alc+rib*0.13f+Vector3.up*0.12f,
           alc+rib*0.13f-Vector3.up*0.12f,0.034f,HBlack,parent); }
  }

  // Laundry line across one alley arm: sagging wire, varied cloth sizes.
  void HawariLaundry(Transform parent,System.Random rng,bool armZ,float t,float gap,
                     int clothOff,bool hero){
   var A=armZ?Vector3.forward:Vector3.right; var C=armZ?Vector3.right:Vector3.forward;
   float y=5.1f+(float)rng.NextDouble()*3.2f;
   var a=C*(-gap/2f-0.2f)+A*t+Vector3.up*y;
   var b=C*(gap/2f+0.2f)+A*t+Vector3.up*(y-0.3f);
   var m=(a+b)/2f+Vector3.down*0.32f;
   HBeam("AlleyLine",a,m,0.045f,HBlack,parent);
   HBeam("AlleyLine",m,b,0.045f,HBlack,parent);
   int items=hero?4:3;
   for(int cl=0;cl<items;cl++){
    float f=(cl+0.5f)/items;
    CityGenerator.Phase185Alley++; CityGenerator.Phase163Alley++; Phase110Alley++; Phase115Laundry++; float w=0.31f+(float)rng.NextDouble()*0.13f, hh=0.34f+(float)rng.NextDouble()*0.16f; // p185 laundry fix: p184 overhead laundry still beige slabs at alley frame top; smaller more sun-faded garments, same colours/geometry. Was p163 laundry fix
    var lp=Vector3.Lerp(a,b,f)
           +Vector3.down*(Mathf.Sin(f*Mathf.PI)*0.32f+hh/2f);
    // p81: p80 alley laundry read as flat grey/red slabs overhead.
    // Three folded strips per item with hem offsets break the slab.
    Color clothC=Color.Lerp(Cloth[(clothOff+rng.Next(hero?Cloth.Length:4))%Cloth.Length],Canvas,0.66f); // p185 more sun-faded (Canvas already in chunk, renderer budget)
    for(int fs=0;fs<3;fs++){
     float off=-w/3f+fs*(w/3f);
     var sp=lp+(armZ?new Vector3(off,-(fs%2)*0.08f,(fs%2)*0.05f)
                    :new Vector3((fs%2)*0.05f,-(fs%2)*0.08f,off));
     var cloth=Box("Laundry",sp,
        armZ?new Vector3(w/3f-0.02f,hh-(fs%2)*0.16f,0.035f)
            :new Vector3(0.035f,hh-(fs%2)*0.16f,w/3f-0.02f),
        clothC,parent,false);
     cloth.transform.localRotation=armZ
        ?Quaternion.Euler((float)(rng.NextDouble()-0.5)*10f,0f,0f)
        :Quaternion.Euler(0f,0f,(float)(rng.NextDouble()-0.5)*10f); }
   }
  }

  // Hanging blade sign perpendicular to an alley wall, lantern under its
  // outer end; hero signs carry Arabic text facing the alley mouth.
  void HawariBlade(Transform parent,bool armZ,float t,float side,float gap,
                   Color col,string text=null){
   var A=armZ?Vector3.forward:Vector3.right; var C=armZ?Vector3.right:Vector3.forward;
   CityGenerator.Phase193Alley++; CityGenerator.Phase173Alley++; // p193 blade-lantern fix: p192 lantern/cage chunky foreground; smaller/tucked, same colours/geometry. Was p173 blade-sign fix: p172 sign board large over lane; smaller board/inset/text, same colours/geometry
   // p233: phase232-alley the hero حارة النور blade (1.32m board at
   // y2.98, inner edge 0.46m off alley centre) walled the right half
   // of the chase camera. Raised to y3.85, shrunk to 1.05x0.62 and
   // tucked to the wall (inner edge >=0.85m off centre in the 3.8m
   // hero alley) so it reads overhead, never in the camera path.
   var centre=C*(side*(gap/2f-0.55f))+A*t+Vector3.up*3.85f;
   Box("BladeSign",centre,armZ?new Vector3(1.05f,0.62f,0.09f):new Vector3(0.09f,0.62f,1.05f),
       col,parent,false);
   foreach(float sd in new[]{-1f,1f})
    Box("BladeInset",centre+A*(sd*0.06f),
        armZ?new Vector3(0.84f,0.42f,0.04f):new Vector3(0.04f,0.42f,0.84f),
        HWhite,parent,false);
   HBeam("BladeArm",C*(side*gap/2f)+A*t+Vector3.up*4.32f,
         centre+Vector3.up*0.36f,0.06f,HMetal,parent);
   var blp=C*(side*(gap/2f-0.60f))+A*t+Vector3.up*3.52f;
   HSph("BladeLantern",blp,Vector3.one*0.19f,HLit,parent); LanternCage(parent,blp,0.095f);
   if(text!=null){ // 20A text on BOTH faces, each rotated for its own
    // reader (never seen mirrored through the board from behind)
    float rotY=armZ?180f:270f;
    SignText(parent,text,centre+A*0.09f,rotY,0.40f,0.95f);
    SignText(parent,text,centre-A*0.09f,rotY+180f,0.40f,0.95f);
   }
  }


  // Phase 22 alley wall dressing: phase21-alley.png walls were huge flat
  // orange slabs with a green stripe -- the stations dressed the floor
  // but nothing dressed the wall itself. Flush (<=0.16m proud, no
  // colliders, palette colours only) skirting + string course, panel
  // seams, soil pipes with brackets, barred vents, house doors with
  // frames/steps/handles, meter boxes and notice boards break both
  // walls into believable house frontages. Deterministic per station.
  void HawariWallDressing(Transform parent,System.Random rng,int district,
                          float gapX,float gapZ,bool hero){
   foreach(bool armZ in new[]{true,false}){
    float gap=armZ?gapX:gapZ;
    var A=armZ?Vector3.forward:Vector3.right;
    var C=armZ?Vector3.right:Vector3.forward;
    foreach(float side in new[]{-1f,1f}){
     Vector3 P(float inset,float y,float t)=>
      A*t+C*(side*gap/2f-side*inset)+Vector3.up*y;
     void WB(float inset,float y,float t,float sAlong,float sY,float sAcross,Color col)=>
      Box("AlleyWall",P(inset,y,t),
          armZ?new Vector3(sAcross,sY,sAlong):new Vector3(sAlong,sY,sAcross),
          col,parent,false);
     void WS(float inset,float y,float t,Vector3 scale,Color col)=>
      HSph("AlleyLeaf",P(inset,y,t),scale,col,parent); // p136 round leaf clumps
     // phase26 per-house paint panels: phase25-alley walls were two huge
     // flat orange slabs. Each 6m house frontage now gets its own sun-faded
     // paint (ground + upper storey, offset rhythm), flush 5cm proud so
     // doors/windows/pipes (prouder) still layer over it, palette colours
     // only. Brick-course lines + a patched-plaster rectangle per house
     // break the remaining flat read at riding distance.
     Color[] housePaint=DistrictFacade[district]; // district body palette, already in chunk
     // p233: dressing must stop at the crossing opening. Segment panels/
     // bands (5.66m long) and the continuous skirting/string courses ran
     // straight across the perpendicular arm, reading as light wooden
     // beams/posts framing the camera at eye level (phase232
     // district-new + alley). Skip segments whose span enters the
     // crossing; split continuous runs at its edge. No new geometry.
     float crossHalf=(armZ?gapZ:gapX)/2f+0.15f;
     for(int seg=0;seg<10;seg++){
      float tc=-27f+seg*5.76f+(side>0f?1.44f:-1.44f);
      if(tc-2.83f<crossHalf&&tc+2.83f>-crossHalf) continue;
      WB(0.025f,1.72f,tc,5.66f,2.55f,0.05f,housePaint[(seg+district+(side>0f?1:0))%4]);
      WB(0.025f,4.72f,tc,5.66f,2.95f,0.05f,housePaint[(seg+2+district+(armZ?0:1))%4]);
      for(int course=0;course<1;course++) // p195 // exposed brick courses, ground storey
       WB(0.055f,0.95f+course*0.62f,tc-1.55f,2.5f,0.07f,0.02f,
          course%2==0?HBrick:HBrickD);
      WB(0.055f,5.15f,tc+1.45f,1.7f,0.95f,0.02f, // patched plaster, upper
         seg%2==0?HStoneD:HBrick);
      // small shuttered vent high on every other house (upper wall life)
      if(seg%4==0){ CityGenerator.Phase184Alley++; // p195 rarer vent // p184 vent fix: p183 upper vent large beige/green board foreground; smaller flusher vent/shutter/bar, same colours/geometry
       WB(0.06f,5.58f,tc-1.35f,0.72f,0.80f,0.08f,HStoneD);
       WB(0.10f,5.58f,tc-1.35f,0.55f,0.64f,0.05f,
          DistrictPaint[district][seg%3]);
       WB(0.14f,5.58f,tc-1.35f,0.04f,0.64f,0.025f,HBlack);
      }
      // p96: p95 alley foreground was still two huge blank peach planes;
      // the older dressing sat too far apart to read at riding distance.
      // Every house segment now has a stone pilaster, a shuttered lower
      // window, an upper window with planter/AC rhythm, and a damp base
      // patch. All flush (<=0.24m proud), existing palette materials only,
      // so the merged renderer count stays flat.
      CityGenerator.Phase128Alley++; CityGenerator.Phase130Alley++; // p130 slimmer/flusher: p129 courses read as protruding shelves
      WB(0.035f,3.42f,tc,5.5f,0.11f,0.07f,HStoneD);
      WB(0.028f,3.31f,tc,5.5f,0.045f,0.055f,HStone);
      WB(0.035f,5.62f,tc,5.5f,0.10f,0.07f,HStoneD);
      Phase96AlleyDetails++; CityGenerator.Phase157Alley++; CityGenerator.Phase118Alley++; CityGenerator.Phase166Alley++; // p166 pilaster fix: p165 pilaster still brown post filling alley foreground right; slimmer/flusher, same colours/geometry // p157 pilaster fix: p156 stone pilaster read as huge brown board foreground right; slimmer/flusher, same colours/geometry // p118 slimmer sills/planter/sign: p117 protruding beige ledges + oversized green frame
      WB(0.055f,3.05f,tc-2.78f,0.12f,6.10f,0.08f,HStone); // p157b slimmer/lighter: first pass still brown board at frame edge
      WB(0.075f,3.05f,tc-2.78f,0.05f,5.72f,0.04f,HStreak);
      float winT=tc+((seg+(side>0f?1:0))%2==0?1.55f:-0.35f);
      CityGenerator.Phase186Alley++; // p186 lower-window fix: p185 foreground window frame/glass/shutters filled alley left; smaller frame/glass/shutters/sill, same colours/geometry
      WB(0.08f,2.02f,winT,1.04f,1.28f,0.15f,HStone);
      WB(0.14f,2.02f,winT,0.78f,1.02f,0.09f,seg%6==0?HLit:HGlass); // p96 fewer lit panes: daytime yellow shutters read wrong
      WB(0.19f,2.02f,winT,0.055f,1.02f,0.045f,HWoodD);
      WB(0.19f,2.02f,winT,0.78f,0.055f,0.045f,HWoodD);
      if(seg%3==0){ CityGenerator.Phase121Alley++; CityGenerator.Phase159Alley++; // p159 curtain fix: p158 cream half-curtain read as huge board foreground left (not the p158 shutter); narrower/shorter/flusher, tucked to window side, same colours/geometry. Was p121 half-curtain
       WB(0.155f,2.06f,winT-0.27f,0.24f,0.84f,0.03f,HCurtain);
       foreach(float cf in new[]{-0.34f,-0.27f,-0.20f}) WB(0.175f,2.06f,winT+cf,0.022f,0.84f,0.02f,HStreak); }
      foreach(float sh in new[]{-1f,1f}){
       CityGenerator.Phase158Alley++; // p158 shutter fix: p157 cream shutter read as huge board foreground left; narrower/shorter, same colours/geometry
       WB(0.13f,2.02f,winT+sh*0.63f,0.24f,1.06f,0.10f,
          DistrictPaint[district][(seg+(sh>0f?1:0))%3]); // district paint already in chunk: no new combined renderer
       CityGenerator.Phase120Alley++; CityGenerator.Phase129Alley++; // p129 louvers thicker: p128 slats invisible, shutters solid green slabs
       for(int lv=0;lv<6;lv++) WB(0.20f,1.60f+lv*0.17f,winT+sh*0.63f,0.19f,0.058f,0.035f,HWoodD);
       WB(0.20f,2.02f,winT+sh*0.63f,0.045f,1.06f,0.035f,HWoodD); }
      WB(0.13f,1.30f,winT,1.10f,0.10f,0.22f,HStoneD); // p118 sill depth .40->.26
      // p131 ceramic house-number plaque beside the lower window:
      // p130 alley walls still read as plain plaster between windows.
      // Teal plaque + cream inset + two numeral strokes, flush, all
      // palette colours already merged in this chunk.
      if(seg%3==0){ CityGenerator.Phase131Alley++; // p195 fewer plaques
      float plaqueT=winT-1.22f;
      WB(0.10f,2.35f,plaqueT,0.44f,0.56f,0.07f,HTeal); // p131b bigger: first pass plaque too small to read
      WB(0.145f,2.35f,plaqueT,0.32f,0.44f,0.03f,HCurtain);
      WB(0.165f,2.42f,plaqueT-0.06f,0.055f,0.26f,0.02f,HTeal);
      WB(0.165f,2.28f,plaqueT+0.06f,0.13f,0.055f,0.02f,HTeal); }
      // p132 tiled wainscot: p131 alley foreground walls were blank plaster
      // below the windows. Alternating teal/cream ceramic tiles (palette
      // colours already in chunk) run under each house frontage.
      CityGenerator.Phase132Alley++;
      for(int tw=0;tw<4;tw++) // p195 sparser wainscot
       WB(0.075f,0.92f,tc-2.45f+tw*1.40f,0.62f,0.34f,0.035f,
          (tw+seg)%2==0?HTeal:HCurtain);
      WB(0.08f,1.13f,tc,5.66f,0.07f,0.045f,HStoneD);
      // p133 rain downpipe: p132 house frontages had no vertical service
      // line between pilaster and window. Pipe + brackets + shoe, flush
      // palette metal already merged in this chunk.
      if(seg%2==0){ CityGenerator.Phase182Alley++; CityGenerator.Phase174Alley++; CityGenerator.Phase133Alley++; // p195 fewer downpipes // p182 downpipe fix: p181 downpipes still thick dark posts foreground; slimmer flusher pipe/brackets/shoe/hopper, same colours/geometry. Was p174 downpipe fix: p173 alley downpipes thick dark posts foreground; slimmer flusher pipe/brackets/shoe/hopper, same colours/geometry
      WB(0.13f,3.05f,tc-2.52f,0.065f,5.70f,0.065f,HMetal);
      foreach(float bpy in new[]{1.15f,2.95f,4.75f})
       WB(0.09f,bpy,tc-2.52f,0.15f,0.07f,0.11f,HMetalL);
      WB(0.19f,0.28f,tc-2.52f,0.065f,0.30f,0.19f,HMetal); // shoe kicking out at base
      WB(0.13f,5.95f,tc-2.52f,0.14f,0.12f,0.10f,HMetalL); } // hopper head
      // p134 exposed-brick patch: p133 wall between window and segment
      // edge was blank plaster. Staggered brick courses, flush, palette.
      if(seg%3==1){ CityGenerator.Phase134Alley++; // p195 rarer brick patch
      for(int br=0;br<3;br++) for(int bc=0;bc<2;bc++)
       WB(0.03f,1.70f+br*0.15f,tc+2.08f+bc*0.26f+(br%2)*0.11f,0.23f,0.12f,0.025f,
          (br+bc)%2==0?HBrick:HBrickD); }
      // p138 wall posters: p137 alley foreground walls still had blank
      // plaster/grey slabs between window and brick patch. Two overlapping
      // faded posters with headline bars, flush, palette colours only.
      if(winT<0f&&seg%3==0){ CityGenerator.Phase156Alley++; CityGenerator.Phase138Alley++; // p156 poster fix: p155 cream poster + scribble lines filled alley foreground; smaller posters, same colours
       WB(0.06f,1.95f,tc+1.28f,0.60f,0.82f,0.04f,HCurtain);
       WB(0.09f,2.22f,tc+1.28f,0.44f,0.14f,0.03f,DistrictPaint[district][seg%3]);
       foreach(float pl3 in new[]{0f,1f,2f})
        WB(0.065f,1.94f-pl3*0.14f,tc+1.28f,0.32f-pl3*0.06f,0.04f,0.02f,HStreak);
       WB(0.055f,1.66f,tc+1.52f,0.36f,0.46f,0.025f,DistrictPaint[district][(seg+1)%3]);
       WB(0.075f,1.76f,tc+1.52f,0.24f,0.08f,0.02f,HCurtain); }
      // p139 hanging birdcage: p138 alley walls between poster and window
      // were still blank plaster slabs in the foreground. Bracket + domed
      // barred cage + perch + songbird, proud of the wall, palette only.
      if(seg%4==2){ CityGenerator.Phase179Alley++; CityGenerator.Phase139Alley++; // p179 birdcage fix: p178 cage/bracket oversized proud of alley wall; smaller cage/bird, bracket pulled in, same colours/geometry
       float cgT=tc-1.95f;
       HBeam("CageBracket",P(0.05f,3.08f,cgT),P(0.58f,3.08f,cgT),0.05f,HBlack,parent);
       HBeam("CageBrace",P(0.05f,2.76f,cgT),P(0.52f,3.06f,cgT),0.04f,HBlack,parent);
       HBeam("CageHook",P(0.58f,3.08f,cgT),P(0.58f,2.92f,cgT),0.03f,HBlack,parent);
       WS(0.58f,2.84f,cgT,new Vector3(0.44f,0.26f,0.44f),HMetalL); // domed top
       WB(0.58f,2.30f,cgT,0.47f,0.07f,0.47f,HWoodD); // tray base
       for(int cb=0;cb<8;cb++){ float ca=cb/8f*Mathf.PI*2f;
        WB(0.58f+Mathf.Cos(ca)*0.20f,2.58f,cgT+Mathf.Sin(ca)*0.20f,0.025f,0.48f,0.025f,HMetal); }
       WB(0.58f,2.80f,cgT,0.45f,0.04f,0.45f,HMetal); // top ring band
       WB(0.58f,2.50f,cgT,0.33f,0.035f,0.035f,HWood); // perch
       WS(0.58f,2.62f,cgT,new Vector3(0.15f,0.19f,0.15f),HLit); // songbird body
       WS(0.58f,2.74f,cgT+0.05f,new Vector3(0.10f,0.10f,0.10f),HTeal); } // head
      // p140 wall tap + bucket + hose coil: p139 alley wall base between
      // pots was bare plaster, birdcage cropped at frame edge. Existing
      // palette colours only (renderer budget), flush to wall.
      if(seg%4==1){ CityGenerator.Phase190Alley++; CityGenerator.Phase140Alley++; // p190 tap-bucket fix: p189 teal bucket green block foreground right; smaller bucket/rim/handle closer to wall, same colours/geometry CityGenerator.Phase150Alley++; CityGenerator.Phase153Alley++; // p153 bucket fix: p152 bucket still green bin foreground; smaller closer to wall, same colours // p150 tap fix: p149 teal bucket read as green fridge block foreground + red wheel cross oversized; smaller bucket/handle, same colours
       float tpT=tc-0.55f;
       WB(0.10f,1.05f,tpT,0.07f,1.10f,0.07f,HMetal); // riser pipe
       HBeam("TapArm",P(0.10f,1.58f,tpT),P(0.42f,1.58f,tpT),0.055f,HMetal,parent);
       HBeam("TapSpout",P(0.42f,1.58f,tpT),P(0.42f,1.36f,tpT),0.05f,HMetalL,parent);
       WB(0.30f,1.68f,tpT,0.15f,0.035f,0.035f,ShopSign[0]); // wheel handle
       WB(0.30f,1.68f,tpT,0.035f,0.035f,0.15f,ShopSign[0]);
       HCyl("TapBucket",P(0.30f,0.20f,tpT),0.30f,0.20f,HTeal,parent); // p150b round bucket: square read as fridge block
       HCyl("TapBucketRim",P(0.30f,0.42f,tpT),0.34f,0.025f,HMetalL,parent); // bucket rim
       WS(0.30f,0.40f,tpT,new Vector3(0.26f,0.06f,0.26f),HGlass); // water surface
       HBeam("BucketHandle",P(0.30f,0.45f,tpT-0.15f),P(0.30f,0.67f,tpT),0.024f,HMetal,parent);
       HBeam("BucketHandle",P(0.30f,0.67f,tpT),P(0.30f,0.45f,tpT+0.15f),0.024f,HMetal,parent);
       for(int hc=0;hc<8;hc++){ float ha=hc/8f*Mathf.PI*2f;
        WB(0.14f,0.95f+Mathf.Sin(ha)*0.30f,tpT+0.85f+Mathf.Cos(ha)*0.30f,0.07f,0.07f,0.07f,HLeaf); } } // hose coil
      // p141 doorstep shoe rack: p140 alley wall base was bare plaster
      // between pot and window. Two-shelf rack with slipper pairs, flush
      // to wall, palette colours already in chunk. p141b every segment:
      // even-only racks were cropped/hidden in the alley shot.
      if(seg%3==0){ CityGenerator.Phase191Alley++; // p195 shoe racks 1/3 CityGenerator.Phase172Alley++; // p191 shoe-rack fix: p190 rack slatted board foreground right; smaller flush shelves/sides/slippers, same colours/geometry CityGenerator.Phase154Alley++; CityGenerator.Phase141Alley++; CityGenerator.Phase145Alley++; CityGenerator.Phase146Alley++; // p172 shoe-rack fix: p171 rack slatted board foreground right; smaller flush shelves/sides/slippers, same colours/geometry. // p154 shoe-rack fix: p153 rack huge slatted bench foreground; smaller flush rack, same colours // p146 slipper fix: p145 same-colour sole+toe still read as teal/black bricks; HWoodD sole + thin strap + heel, colours already in chunk
       float srT=tc+0.85f;
       foreach(float sy2 in new[]{0.14f,0.38f})
        WB(0.13f,sy2,srT,0.72f,0.04f,0.24f,HWoodD); // shelves
       foreach(float sx4 in new[]{-0.34f,0.34f})
        WB(0.13f,0.26f,srT+sx4,0.04f,0.46f,0.24f,HWood); // sides
       for(int pr=0;pr<4;pr++){ float py2=pr<2?0.18f:0.42f;
        float pt2=srT+(pr%2==0?-0.16f:0.16f)+(pr<2?0.02f:-0.02f);
        Color shoeC=pr%2==0?HBlack:HTeal; // p141b two shoe colours only (renderer budget)
        foreach(float so2 in new[]{-0.058f,0.058f}){
         WB(0.15f,py2,pt2+so2,0.08f,0.025f,0.22f,HWoodD); // dark sole (shelf colour), toe out
         WB(0.21f,py2+0.032f,pt2+so2,0.08f,0.028f,0.05f,shoeC); // strap over toes
         WB(0.11f,py2+0.028f,pt2+so2,0.07f,0.036f,0.036f,shoeC); } } } // heel pad
      // p142 hanging sabat basket: p141 upper alley wall between poster
      // and planter was blank plaster. Rope from above + woven basket with
      // groceries, proud of wall, palette colours already in chunk.
      if(seg%8==0){ CityGenerator.Phase183Alley++; CityGenerator.Phase164Alley++; CityGenerator.Phase142Alley++; CityGenerator.Phase143Alley++; CityGenerator.Phase144Alley++; // p183 sabat fix: p182 hanging basket still brown crate top-centre alley; smaller basket/groceries tucked to wall, same colours/geometry // p164 sabat fix: p163 hanging basket still brown crate filling alley frame top; smaller basket/groceries, same colours/geometry. Was p144 sabat fix
       float sbT=tc+1.95f;
       HBeam("SabatRope",P(0.58f,6.30f,sbT),P(0.58f,3.82f,sbT),0.06f,HBlack,parent);
       foreach(float so3 in new[]{-0.18f,0.18f})
        HBeam("SabatSling",P(0.58f,3.82f,sbT),P(0.58f,3.56f,sbT+so3),0.05f,HBlack,parent);
       WB(0.58f,3.26f,sbT,0.28f,0.14f,0.28f,HWoodD); // tapered foot
       WB(0.58f,3.40f,sbT,0.38f,0.17f,0.38f,HWoodD); // belly
       foreach(float by2 in new[]{3.29f,3.42f})
        WB(0.58f,by2,sbT,0.40f,0.035f,0.40f,HWood); // weave bands
       foreach(float bs2 in new[]{-0.16f,-0.055f,0.055f,0.16f})
        HBeam("SabatSlat",P(0.70f,3.22f,sbT+bs2*0.7f),P(0.79f,3.54f,sbT+bs2),0.045f,HWood,parent); // splayed front slats
       WB(0.58f,3.54f,sbT,0.47f,0.06f,0.47f,HWood); // rim
       WS(0.58f,3.65f,sbT-0.11f,new Vector3(0.28f,0.19f,0.24f),HCurtain); // bread sack (colour in every alley chunk)
       WS(0.56f,3.66f,sbT+0.12f,new Vector3(0.25f,0.21f,0.23f),HBrick); // tomato bundle
       WS(0.68f,3.68f,sbT+0.02f,new Vector3(0.19f,0.16f,0.19f),HLeaf); } // herb bundle (p144 HLeaf already in chunk via doorstep pot; HTeal cost renderers)
      // p135 doorstep potted plant: p134 alley foreground wall base was
      // bare plaster. Terracotta pot + rim + leaf clumps, flush to wall.
      if(seg%2==0){ CityGenerator.Phase187Alley++; CityGenerator.Phase135Alley++; CityGenerator.Phase136Alley++; CityGenerator.Phase147Alley++; CityGenerator.Phase151Alley++; // p187 pot fix: p186 doorstep pots/foliage still green balls foreground; smaller pot/rim/foliage, same colours/geometry. Was p151 pot fix: p150 square pot read as brown drum/block left of rider; round smaller terracotta pot + lower foliage, same colours. Was p147 pot fix: p146 doorstep foliage big green balls on mastaba/foreground; smaller offset clumps, same colours
      HCyl("DoorPot",P(0.22f,0.20f,tc+2.38f),0.33f,0.20f,HBrick,parent);
      HCyl("DoorPotRim",P(0.22f,0.42f,tc+2.38f),0.38f,0.035f,HBrickD,parent);
      WS(0.22f,0.60f,tc+2.38f,new Vector3(0.29f,0.24f,0.29f),HLeaf);
      WS(0.27f,0.74f,tc+2.27f,new Vector3(0.19f,0.17f,0.19f),HLeafL);
      WS(0.26f,0.72f,tc+2.52f,new Vector3(0.17f,0.16f,0.17f),HLeaf);
      WS(0.30f,0.57f,tc+2.38f,new Vector3(0.17f,0.15f,0.17f),HLeafL); }
      float upT=tc+((seg+(armZ?1:0))%2==0?-1.15f:1.25f);
      CityGenerator.Phase188Alley++; // p188 upper-window fix: p187 upper window frame/glass filled alley foreground; smaller frame/glass/mullion, same colours/geometry
      WB(0.08f,4.80f,upT,0.92f,1.10f,0.16f,HStone);
      WB(0.14f,4.80f,upT,0.68f,0.86f,0.09f,seg%8==1?HLit:HGlassL);
      WB(0.19f,4.80f,upT,0.045f,0.86f,0.045f,HWoodD);
      if(seg%4==0){ // p195 planter spaced under the upper window
       CityGenerator.Phase181Alley++; CityGenerator.Phase152Alley++; CityGenerator.Phase170Alley++; // p181 upper-planter fix: p180 planter/foliage still brown crate top-centre of alley shot; narrower flusher box, smaller lower foliage, same colours/geometry. Was p170 planter fix
       WB(0.08f,4.14f,upT,0.54f,0.10f,0.13f,HBrick);
       foreach(float lf in new[]{-0.17f,0f,0.17f})
        WS(0.10f,4.23f,upT+lf,new Vector3(0.14f,0.12f,0.14f),lf==0f?HLeafL:HLeaf);
      } else if(seg%4==2){ // p195 AC spaced + grille + drip streak, alternating rhythm
       CityGenerator.Phase162Alley++; CityGenerator.Phase171Alley++; // p171 AC fix: p170 AC white block protruding top-right alley shot; slimmer flush unit/grille/streak, same colours/geometry. Was p162 AC fix
       WB(0.13f,3.94f,upT,0.68f,0.46f,0.26f,HWhite);
       WB(0.27f,3.94f,upT,0.52f,0.30f,0.05f,HMetal); // p162 grille on existing metal tone (renderer budget)
       WB(0.05f,3.28f,upT+0.24f,0.13f,0.80f,0.04f,HStreak);
      }
      WB(0.06f,0.72f,tc+1.95f,1.55f,0.72f,0.05f,seg%2==0?HStreak:HBrickD);
      // p99 plaster variation + damp skirting + flush wall props: p98
      // alley still had large flat peach planes between the windows.
      // All existing palette colours, <=0.22m proud, alley width intact.
      Phase99Alley++; CityGenerator.Phase192Alley++; CityGenerator.Phase148Alley++; // p192 patch fix: p191 plaster/damp patches still flat slabs foreground; smaller patches/damp segments, same colours/geometry. Was p148 patch fix: p147 plaster patches still big flat grey/peach slabs foreground; smaller patches, same colours/count
      WB(0.04f,2.35f+((seg*37)%3)*0.55f,tc-1.9f+((seg*53)%3)*0.8f,
         0.80f+((seg*29)%3)*0.25f,0.60f,0.025f,
         housePaint[(seg+1+district)%4]); // repainted plaster patch
      WB(0.04f,1.15f,tc+0.6f-((seg*41)%3)*0.7f,0.72f,0.50f,0.025f,
         seg%3==0?HStoneD:seg%2==0?HStone:housePaint[(seg+3)%4]); // patched lower plaster
      for(int db=0;db<1;db++) // p195 calmer damp over the skirting
       if((seg+db)%4!=0)
        WB(0.07f,0.54f,tc-1.85f+db*1.85f,1.5f,0.44f,0.035f,
           db%2==0?HStreak:HBrickD);
      if(seg%4==0){ // p195 meter spaced + conduit, flush
       WB(0.13f,1.62f,tc-2.25f,0.48f,0.66f,0.14f,HMetalL);
       WB(0.21f,1.74f,tc-2.25f,0.32f,0.26f,0.03f,HGlassL);
       WB(0.09f,2.85f,tc-2.25f,0.09f,1.85f,0.08f,HMetal);
      } else if(seg%4==2){ // p195 sign spaced, flush
       CityGenerator.Phase119Alley++; // p119 sign smaller+higher: p118 foreground board filled frame at head height
       CityGenerator.Phase127Alley++; // p127 sign smaller+higher+screws: p126 teal plaque filled right foreground
       WB(0.06f,3.04f,tc+2.3f,0.38f,0.24f,0.06f,DistrictPaint[district][seg%3]);
       WB(0.10f,3.04f,tc+2.3f,0.29f,0.15f,0.03f,HCurtain);
       foreach(float sx3 in new[]{-0.15f,0.15f}) foreach(float sy3 in new[]{-0.085f,0.085f})
        WB(0.12f,3.04f+sy3,tc+2.3f+sx3,0.025f,0.025f,0.02f,HBlack);
       // p107 painted pictogram: p101 fake lettering strokes still read
       // as abstract barcode in the foreground. A tea-glass / scissors /
       // loaf motif reads as a real hand-painted shop sign at any size.
       Phase100Alley++; Phase101Alley++; Phase107Alley++;
       float bx=tc+2.3f; int v101=(seg*7+district)%3;
       if(v101==0){ // tea glass on saucer
        WB(0.12f,3.08f,bx,0.11f,0.17f,0.02f,HBrickD);
        WB(0.125f,3.13f,bx,0.08f,0.07f,0.02f,HLit);
        WB(0.12f,2.965f,bx,0.20f,0.03f,0.02f,HStreak);
       } else if(v101==1){ // crossed scissors blades + finger rings
        WB(0.12f,3.06f,bx-0.05f,0.035f,0.20f,0.02f,HStreak);
        WB(0.12f,3.06f,bx+0.05f,0.035f,0.20f,0.02f,HBrickD);
        WB(0.12f,2.94f,bx-0.09f,0.07f,0.07f,0.02f,HStreak);
        WB(0.12f,2.94f,bx+0.09f,0.07f,0.07f,0.02f,HBrickD);
       } else { // baladi loaf with score marks
        WB(0.12f,3.05f,bx,0.25f,0.13f,0.02f,HLit);
        foreach(float sc in new[]{-0.09f,0f,0.09f})
         WB(0.125f,3.05f,bx+sc,0.03f,0.09f,0.02f,HBrickD); }
       CityGenerator.Phase167Alley++; // p167 IDENTIFIED alley right-edge brown post by material bisect (HBrickD): this drain stub under the small sign, beside the alley camera, read as a free-standing wood post. Slimmer/flush/HStreak so it reads as a wall conduit
       WB(0.05f,1.72f,tc+2.3f,0.05f,2.0f,0.04f,HStreak); // drain stub to raised sign
      }
      if(seg%4==1){ // p195 second window spaced shutter window: p99 upper
       // wall between main windows was a blank peach plane in foreground
       Phase100Alley++;
       float uw=tc-1.85f;
       WB(0.09f,4.95f,uw,0.78f,1.0f,0.16f,HStone);
       WB(0.15f,4.95f,uw,0.56f,0.80f,0.09f,HGlass);
       WB(0.19f,4.95f,uw,0.05f,0.80f,0.04f,HWoodD);
       foreach(float sh2 in new[]{-1f,1f}){
        WB(0.13f,4.95f,uw+sh2*0.52f,0.26f,0.92f,0.10f,
           DistrictPaint[district][(seg+(sh2>0f?2:0))%3]);
        CityGenerator.Phase120Alley++; CityGenerator.Phase129Alley++;
        for(int lv=0;lv<5;lv++) WB(0.20f,4.62f+lv*0.17f,uw+sh2*0.52f,0.21f,0.065f,0.04f,HWoodD);
        WB(0.20f,4.95f,uw+sh2*0.52f,0.045f,0.92f,0.04f,HWoodD); }
       WB(0.13f,4.38f,uw,0.92f,0.10f,0.24f,HStoneD); } // p118 upper sill slimmer
      // sagging wall cable at first-floor height, segment to segment
      if(seg%2==0){ HBeam("AlleyWallCable",P(0.12f,3.62f,tc-2.8f),P(0.14f,3.42f,tc),0.035f,HBlack,parent); // p195 cables half
      HBeam("AlleyWallCable",P(0.14f,3.42f,tc),P(0.12f,3.62f,tc+2.8f),0.035f,HBlack,parent); }
     }
     // continuous skirting + string course (the wall's horizontal read),
     // split at the crossing opening (p233: was a beam across the lane)
     void WBRun(float inset,float y,float sY,float sAcross,Color col){
      float a=crossHalf-0.05f, len=28.8f-a, c=a+len/2f;
      WB(inset,y,-c,len,sY,sAcross,col); WB(inset,y,c,len,sY,sAcross,col); }
     WBRun(0.07f,0.32f,0.64f,0.14f,district==3?HStoneD:HStreak);
     WBRun(0.06f,3.18f,0.14f,0.12f,HStoneD); // p31 slimmer string course
     WBRun(0.05f,6.05f,0.18f,0.10f,HStoneD);
     for(int i=0;i<9;i++){
      float t=-24f+i*6f+(side>0f?1.5f:-1.5f);
      if(Mathf.Abs(t)<3.4f) continue; // keep the crossing clear
      int kind=(i+(armZ?0:2)+(side>0f?1:0)+district)%4;
      // vertical panel seam between houses
      WB(0.04f,3.1f,t-2.9f,0.10f,6.2f,0.08f,HStreak);
      if(kind==0){ // house door: frame, leaf, panels, handle, step, number plate
       WB(0.08f,1.32f,t,1.24f,2.64f,0.16f,HStone);
       WB(0.13f,1.26f,t,1.02f,2.44f,0.10f,
          DistrictPaint[district][i%3]);
       foreach(float py in new[]{0.78f,1.72f})
        WB(0.19f,py,t,0.72f,0.72f,0.04f,HWood); // p53 panel lighter than leaf
       WB(0.20f,1.26f,t+0.36f,0.07f,0.30f,0.05f,Gold);
       WB(0.34f,0.10f,t,1.35f,0.20f,0.68f,HStoneD);
       WB(0.17f,2.82f,t,0.42f,0.30f,0.05f,HWhite);
      } else if(kind==1){ // barred vent/window with sill + lintel
       CityGenerator.Phase168Alley++; // p168 barred-window fix: p167 window filled alley left foreground; smaller frame/glass/bars/sill, same colours/geometry
       WB(0.07f,2.05f,t,1.02f,1.22f,0.12f,HStone);
       WB(0.12f,2.05f,t,0.82f,1.02f,0.08f,HGlassL); // p53 barred window not black slab
       CityGenerator.Phase122Alley++; CityGenerator.Phase160Alley++; CityGenerator.Phase161Alley++; // p161 curtain fix: p160 barred-window curtain still two cream planks foreground left; narrower/shorter, folds tucked closer, same colours/geometry. Was p160 curtain fix
       WB(0.17f,2.10f,t-0.32f,0.17f,0.72f,0.03f,HCurtain); // proud of glass front (.16), behind bars
       foreach(float cf in new[]{-0.38f,-0.32f,-0.26f})
        WB(0.19f,2.10f,t+cf,0.018f,0.72f,0.02f,HStone);
       for(int b=-1;b<=1;b++)
        WB(0.17f,2.05f,t+b*0.25f,0.045f,1.02f,0.04f,HMetal);
       WB(0.17f,2.05f,t,0.82f,0.045f,0.04f,HMetal);
       WB(0.15f,1.38f,t,1.16f,0.12f,0.28f,HStoneD);
       WB(0.13f,2.74f,t,1.16f,0.14f,0.24f,HStone);
      } else if(kind==2){ // soil pipe + brackets + meter box + cable drop
       CityGenerator.Phase169Alley++; // p169 soil-pipe fix: p168 pipes thick dark posts filling alley foreground; slimmer/flush pipe+brackets+meter, same colours/geometry
       HBeam("AlleyPipe",P(0.11f,0.15f,t),P(0.11f,5.9f,t),0.10f,
             district<=1?HBrickD:HMetal,parent);
       foreach(float py in new[]{1.1f,2.9f,4.7f})
        WB(0.07f,py,t,0.22f,0.07f,0.14f,HMetal);
       WB(0.11f,1.55f,t+0.75f,0.48f,0.66f,0.13f,HMetalL);
       WB(0.19f,1.68f,t+0.75f,0.32f,0.26f,0.03f,HGlassL);
       HBeam("AlleyDrop",P(0.10f,4.35f,t+0.75f),P(0.10f,1.95f,t+0.75f),
             0.045f,HBlack,parent);
      } else if(i%2==0){ // p195 notice boards half: frame + layered paper notices
       CityGenerator.Phase178Alley++; // p178 notice-board fix: p177 board huge cream slab at alley frame edge; smaller frame/notices/header, same colours/geometry
       WB(0.08f,1.95f,t,1.22f,1.56f,0.12f,HWoodD);
       WB(0.14f,1.95f,t,1.04f,1.38f,0.05f,HCurtain);
       for(int n=0;n<4;n++)
        WB(0.18f,1.62f+(n/2)*0.66f,t-0.26f+(n%2)*0.52f,
           0.39f,0.49f,0.03f,Cloth[(n+i+district)%Cloth.Length]);
       WB(0.16f,2.82f,t,1.32f,0.13f,0.26f,HWood);
      }
      // p149 IDENTIFIED grey board: this weather streak (0.55x1.25m
      // HStreak slab under the string course) was the plain grey
      // vertical board on the p148 alley right wall. Now a narrow
      // flush damp runnel hanging from the course, same colour/count.
      if(i%4==0){ CityGenerator.Phase149Alley++; // p195 streaks rarer
       WB(0.015f,2.66f,t+1.9f,0.24f,0.88f,0.03f,HStreak); }
     }
    }
   }
  }

  // One wall-hugging prop station in the alley. `inset` is distance from
  // the wall face; everything stays within ~1.05m of the wall.
  void HawariStation(Transform parent,System.Random rng,int district,bool armZ,
                     float t,float side,float gap,int clothOff,bool hero){
   var A=armZ?Vector3.forward:Vector3.right; var C=armZ?Vector3.right:Vector3.forward;
   float wall=side*gap/2f;
   Vector3 P(float inset,float y,float tOff=0f)=>
    A*(t+tOff)+C*(wall-side*inset)+Vector3.up*y;
   void AB(float inset,float y,float tOff,float sAlong,float sY,float sAcross,Color col)=>
    Box("HawariProp",P(inset,y,tOff),
        armZ?new Vector3(sAcross,sY,sAlong):new Vector3(sAlong,sY,sAcross),
        col,parent,false);
   void Hit(float inset,float y,float sAlong,float sY,float sAcross)=>
    AlleyHit(parent,P(inset,y),armZ?new Vector3(sAcross,sY,sAlong)
                                   :new Vector3(sAlong,sY,sAcross));
   ContactShadow(parent,P(0.62f,0f),2.0f,0.088f);
   double r=rng.NextDouble();
   if(r<0.20){ // crate stack with goods on top
    // p94 real produce-crate scale (0.62/0.54m, stack ~1.25m): p93
    // 1.0+0.85m cubes stacked 1.9m tall walled off the 3.8m حارة
    Hit(0.42f,0.62f,0.85f,1.25f,0.72f);
    Crate(parent,P(0.40f,0.39f),0.62f,HWood);
    Crate(parent,P(0.40f,0.39f,0.72f),0.58f,new Color(.58f,.44f,.28f));
    if(rng.NextDouble()<0.7) Crate(parent,P(0.40f,0.96f,0.10f),0.54f,
        new Color(.62f,.47f,.30f));
    if(rng.NextDouble()<0.6) HSph("AlleyGoods",P(0.40f,1.32f,0.10f),
        new Vector3(0.55f,0.30f,0.55f),Goods[(clothOff+rng.Next(4))%Goods.Length],parent);
   } else if(r<0.36){ // parked scooter / bicycle against the wall
    Hit(0.60f,0.70f,2.0f,1.4f,0.70f);
    if(rng.NextDouble()<0.65)
     ParkedScooter(parent,P(0.62f,0.08f),A*(rng.NextDouble()<0.5?1f:-1f),C*side,
         DistrictPaint[district][rng.Next(3)]);
    else
     ParkedBike(parent,P(0.5f,0.08f),A*(rng.NextDouble()<0.5?1f:-1f),C*side,
         DistrictPaint[district][0]);
   } else if(r<0.52){ // potted plants row
    Hit(0.55f,0.42f,2.3f,0.84f,0.72f); // phase27: collider shrinks with the pots
    Color pot=district==3?HStoneD:HBrick;
    // phase27: scales 0.72/0.88/0.68 -> ~0.65 max; canopies were
    // oversized and blocked the حارة channel in phase26 shots.
    PottedPlant(parent,rng,P(0.46f,0.08f,-0.85f),A,pot,0.55f);
    PottedPlant(parent,rng,P(0.54f,0.08f,0f),A,pot,0.65f);
    PottedPlant(parent,rng,P(0.46f,0.08f,0.85f),A,pot,0.52f);
   } else if(r<0.62&&district<=1){ // gas bottles waiting for the cart
    Hit(0.52f,0.42f,1.2f,0.85f,0.65f); // p117 hit follows real bottle height
    GasBottles(parent,P(0.55f,0.08f),A,2);
   } else if(r<0.72){ // barrel + grain sacks
    CityGenerator.Phase177Alley++; // p177 barrel/sack fix: p176 orange drum + sack domes prominent in alley; slimmer drum, smaller sacks, same colours/geometry
    Hit(0.56f,0.65f,2.7f,1.3f,0.90f);
    // p75 real drum scale (0.62m dia x 0.90m: HCyl height is half-height);
    // p74 drum was 0.80x1.20m saturated blue and sacks were 0.9m boulders
    HCyl("AlleyBarrel",P(0.50f,0.48f),0.55f,0.40f,new Color(.32f,.43f,.50f),parent);
    HCyl("BarrelBand",P(0.50f,0.27f),0.58f,0.032f,HMetal,parent);
    HCyl("BarrelBand",P(0.50f,0.68f),0.58f,0.032f,HMetal,parent);
    HCyl("BarrelLid",P(0.50f,0.89f),0.52f,0.022f,new Color(.38f,.48f,.54f),parent);
    HSph("AlleySack",P(0.52f,0.34f,0.92f),new Vector3(0.63f,0.54f,0.63f),new Color(.68f,.60f,.47f),parent);
    HSph("AlleySack",P(0.50f,0.31f,-0.88f),new Vector3(0.58f,0.51f,0.58f),new Color(.68f,.60f,.47f) /* p177 sack tone unified (renderer budget) */,parent);
   } else if(r<0.82){ // stoop: platform, step, pot, chair, wall lamp
    CityGenerator.Phase180Alley++; CityGenerator.Phase165Alley++; // p180 stoop fix: p179 platform/mat/chair still broad yellow slab foreground left; shallower platform/mat/step/chair tucked to wall, same colours/geometry. Was p165 stoop fix: p164 mastaba platform+mat huge beige/yellow slab filling alley foreground; shallower platform/mat/step tucked to wall, same colours/geometry
    Hit(0.48f,0.85f,2.35f,1.7f,0.80f);
    AB(0.36f,0.21f,0f,2.05f,0.28f,0.72f,HStone);
    AB(0.80f,0.10f,0.45f,1.05f,0.14f,0.34f,HPaveD);
    // p125 woven mat on the stoop: p124 platform was a plain beige slab
    // filling the alley foreground; striped حصيرة + step nosing instead
    for(int ms=0;ms<6;ms++){ CityGenerator.Phase125Alley++;
     AB(0.36f,0.375f,-0.85f+ms*0.34f,0.30f,0.045f,0.64f,
        ms%2==0?Cloth[(clothOff+ms)%Cloth.Length]:HBrick); } // p125b terracotta weave, not white slabs
    AB(0.80f,0.175f,0.45f,1.05f,0.03f,0.34f,HStoneD);                  // step nosing
    PottedPlant(parent,rng,P(0.46f,0.45f,-0.75f),A,HBrick,0.6f); // phase27: was 0.8
    CityGenerator.Phase189Alley++; CityGenerator.Phase155Alley++; // p189 stoop-chair fix: p188 yellow cushion/chair still broad slab foreground left; smaller chair/cushion/back tucked to wall, same colours/geometry. Was p155 stoop chair fix
    AB(0.38f,0.70f,0.50f,0.40f,0.07f,0.40f,HWood);                    // chair seat
    AB(0.38f,0.76f,0.50f,0.34f,0.045f,0.34f,Cloth[(clothOff+2)%Cloth.Length]); // seat cushion
    // p125 slatted chair back: p124 solid wood slab
    foreach(float cp in new[]{-0.18f,0.18f})
     AB(0.18f,1.02f,0.50f+cp,0.05f,0.60f,0.06f,HWoodD);              // back posts
    for(int cs=0;cs<3;cs++) AB(0.18f,0.85f+cs*0.19f,0.50f,0.40f,0.10f,0.045f,HWood);
    AB(0.54f,0.49f,0.50f,0.33f,0.30f,0.06f,HWoodD);                    // chair legs slab
    // p126 stoop lamp bracket: p125 single diagonal stick + square cage
    // read as a black sign on a pole; wall plate + level arm + brace + drop
    CityGenerator.Phase175Alley++; CityGenerator.Phase126Alley++; // p175 stoop-lamp fix: p174 bracket/globe prominent foreground left; shorter arm, slimmer plate, smaller globe/cage, same colours/geometry
    AB(0.05f,2.42f,0.85f,0.10f,0.50f,0.09f,HMetal);
    HBeam("StoopLampArm",P(0.07f,2.64f,0.85f),P(0.44f,2.64f,0.85f),0.040f,HMetal,parent);
    HBeam("StoopLampBrace",P(0.07f,2.32f,0.85f),P(0.38f,2.62f,0.85f),0.027f,HMetal,parent);
    HBeam("StoopLampDrop",P(0.44f,2.64f,0.85f),P(0.44f,2.57f,0.85f),0.027f,HMetal,parent);
    HSph("StoopLamp",P(0.44f,2.48f,0.85f),Vector3.one*0.22f,HLit,parent); LanternCage(parent,P(0.44f,2.48f,0.85f),0.11f);
   } else if(r<0.90){ // AC unit dripping into a bucket over a puddle
    Phase117Alley++; // p117 real AC scale + grille slats: p116 beige slabs at frame top
    AB(0.30f,2.75f,0f,0.86f,0.60f,0.50f,HWhite);
    AB(0.57f,2.75f,0f,0.70f,0.44f,0.05f,HMetalL);                    // grille
    for(int gs=0;gs<3;gs++) AB(0.60f,2.62f+gs*0.13f,0f,0.66f,0.035f,0.03f,HMetal);
    AB(0.04f,1.55f,0.4f,0.22f,1.6f,0.04f,HStreak);                   // wet streak
    AB(0.55f,1.9f,0.45f,0.08f,0.95f,0.08f,HMetalL);                  // drip pipe
    Hit(0.60f,0.36f,0.65f,0.72f,0.70f); // bucket only; AC is overhead
    HCyl("DripBucket",P(0.62f,0.36f,0.45f),0.46f,0.28f,HMetal,parent);
    HCyl("DripPuddle",P(0.78f,0.088f,0.45f),1.05f,0.004f,
         new Color(.10f,.10f,.11f),parent);
   } else if(r<0.95){ // bench against the wall + pot
    CityGenerator.Phase157Alley++; CityGenerator.Phase167Alley++; // p167 bench back slatted/lower (first guess for alley post, ruled out; real post was sign drain stub, see HawariWallDressing). Same colours
    Hit(0.56f,0.68f,2.45f,1.36f,0.85f);
    AB(0.55f,0.58f,0f,2.2f,0.14f,0.7f,HWood);
    AB(0.20f,0.84f,0f,2.2f,0.15f,0.07f,HWood); // lower back slat
    AB(0.20f,1.06f,0f,2.2f,0.14f,0.07f,HWood); // top back slat, gap between
    foreach(float lx in new[]{-1.0f,1.0f}) AB(0.55f,0.33f,lx,0.16f,0.5f,0.6f,HMetal);
    PottedPlant(parent,rng,P(0.46f,0.08f,1.65f),A,district==3?HStoneD:HBrick,0.65f); // phase27: was 0.9
   } else { // hanging blade sign
    HawariBlade(parent,armZ,t,side,gap,
        DistrictPaint[district][rng.Next(3)]);
   }
  }
 }
}
