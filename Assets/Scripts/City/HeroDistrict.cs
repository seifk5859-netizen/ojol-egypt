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
   HBrick=new Color(.68f,.35f,.23f), HBrickD=new Color(.55f,.28f,.19f),
   HTeal=new Color(.13f,.48f,.44f), HGreen=new Color(.17f,.50f,.30f),
   HWood=new Color(.45f,.31f,.19f), HWoodD=new Color(.34f,.23f,.14f),
   HMetal=new Color(.30f,.32f,.34f), HMetalL=new Color(.62f,.64f,.66f),
   HGlass=new Color(.13f,.20f,.27f), HGlassL=new Color(.25f,.38f,.45f),
   HLit=new Color(.98f,.78f,.42f), HCurtain=new Color(.92f,.88f,.80f),
   HPave=new Color(.73f,.66f,.55f), HPaveD=new Color(.59f,.52f,.43f),
   HAsphalt=new Color(.16f,.16f,.17f), HLine=new Color(.92f,.90f,.82f),
   HBlack=new Color(.13f,.13f,.14f), HWhite=new Color(.94f,.93f,.90f),
   // leaf greens match PalmLeaf[0]/[1] exactly: ficus + palm share materials
   HLeaf=new Color(.17f,.42f,.20f), HLeafL=new Color(.26f,.52f,.23f),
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
  static readonly int[][] DistrictSignIdx={
   new[]{7,1,2,3,6}, new[]{0,3,6,7,1}, new[]{1,2,5,4}, new[]{2,5,4,1}};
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
  // Ficus street tree (phase 15A): the old 2-3 smooth spheres read as green
  // blobs. Now a tapered trunk splitting into 4 branches, 6 layered canopy
  // masses (dark underside, mid layer, light top) in 3 greens, each rotated
  // so the leaf-mottle texture never repeats the same way, in a brick
  // planter with a stone rim. ~13 batch items vs 6; the segment drop above
  // more than pays for it city-wide.
  // Fake contact shadow: flattened dark disc (colour already in every
  // chunk via the manhole ring, so no new combined renderer). Grounds
  // props/trees/cars where the directional shadow is soft or absent.
  static void ContactShadow(Transform parent,Vector3 pos,float dia,float y=0.30f)=>
   HCyl("ContactShadow",new Vector3(pos.x,y,pos.z),dia,0.018f,
        new Color(.10f,.10f,.11f),parent);
  void FicusTree(Transform parent,System.Random rng,Vector3 tp,Color planterCol){
   ContactShadow(parent,tp,3.4f);
   Box("Planter",tp+Vector3.up*0.4f,new Vector3(2.0f,0.8f,2.0f),planterCol,parent,true);
   Box("PlanterRim",tp+Vector3.up*0.84f,new Vector3(2.2f,0.14f,2.2f),HStoneD,parent,false);
   Box("Soil",tp+Vector3.up*0.86f,new Vector3(1.8f,0.08f,1.8f),HSoil,parent,false);
   float lean=(float)(rng.NextDouble()-0.5)*0.5f;
   var top=tp+new Vector3(lean,3.1f,(float)(rng.NextDouble()-0.5)*0.5f);
   HBeam("Trunk",tp+Vector3.up*0.7f,top,0.52f,HWoodD,parent);
   HCyl("TrunkBase",tp+Vector3.up*1.0f,0.78f,0.55f,HWoodD,parent);
   float phase=(float)rng.NextDouble()*Mathf.PI*2f;
   for(int i=0;i<4;i++){ float a=phase+i/4f*Mathf.PI*2f;
    var tip=top+new Vector3(Mathf.Cos(a)*1.5f,1.15f,Mathf.Sin(a)*1.5f);
    HBeam("Branch",top-Vector3.up*0.35f,tip,0.22f,HWoodD,parent); }
   void Blob(Vector3 off,Vector3 scale,Color col){
    // non-uniform jitter: no two canopy masses share a silhouette
    scale=new Vector3(scale.x*(0.88f+(float)rng.NextDouble()*0.24f),scale.y,
                      scale.z*(0.88f+(float)rng.NextDouble()*0.24f));
    var b=HPrim("Canopy",HCanopyMesh,top+off,scale,col,parent);
    b.transform.localRotation=Quaternion.Euler((float)rng.NextDouble()*40f,
        (float)rng.NextDouble()*360f,(float)rng.NextDouble()*40f); }
   Blob(new Vector3(0f,1.0f,0f),new Vector3(4.8f,2.4f,4.8f),HLeaf);           // dark underside
   for(int i=0;i<4;i++){ float a=phase+0.6f+i/4f*Mathf.PI*2f;                  // mid layer (15A: 3)
    Blob(new Vector3(Mathf.Cos(a)*1.55f,1.7f,Mathf.Sin(a)*1.55f),
         new Vector3(2.9f,2.2f,2.9f),i%2==0?HLeafL:HLeaf); }
   Blob(new Vector3(0.3f,2.6f,-0.2f),new Vector3(3.6f,2.4f,3.6f),HLeafL);     // light crown
   Blob(new Vector3(-1.15f,2.25f,0.95f),new Vector3(2.3f,1.8f,2.3f),PalmLeaf[2]);
   Blob(new Vector3(1.25f,2.35f,0.8f),new Vector3(2.0f,1.6f,2.0f),PalmLeaf[2]); // sun-side tuft
   Blob(new Vector3(-0.4f,3.15f,-0.7f),new Vector3(2.2f,1.5f,2.2f),HLeafL);   // top highlight
  }
  // Gas bottles (أنبوبة): rusty body, shoulder band, neck + valve, so they
  // stop reading as plain orange cylinders. Row along `along`.
  void GasBottles(Transform parent,Vector3 centre,Vector3 along){
   for(int g=0;g<3;g++){ var p=centre+along*(g-1)*0.85f;
    HCyl("GasBottle",p+Vector3.up*0.62f,0.66f,0.56f,HGas,parent);
    HCyl("GasBand",p+Vector3.up*0.95f,0.70f,0.09f,HMetal,parent);
    HCyl("GasNeck",p+Vector3.up*1.28f,0.26f,0.14f,HGas,parent);
    Box("GasValve",p+Vector3.up*1.48f,new Vector3(0.3f,0.14f,0.14f),HMetalL,parent,false); } }
  // Wooden crate with top battens (wood-plank texture does the rest).
  void Crate(Transform parent,Vector3 pos,float size,Color col){
   Box("Crate",pos,Vector3.one*size,col,parent,false);
   foreach(float sd in new[]{-1f,1f})
    Box("CrateBatten",pos+new Vector3(0f,size/2f+0.03f,sd*size*0.32f),
        new Vector3(size+0.04f,0.07f,size*0.2f),HWoodD,parent,false); }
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
  void DumpsterDetails(Transform parent,Vector3 dp){
   for(int i=0;i<3;i++) Box("DumpsterRib",dp+new Vector3(0f,1.79f,-0.95f+i*0.95f),
       new Vector3(1.74f,0.08f,0.22f),HGreen,parent,false);
   foreach(float sd in new[]{-1f,1f}){
    Box("DumpsterStripe",dp+new Vector3(sd*0.82f,1.15f,0f),new Vector3(0.05f,0.3f,2.5f),HWhite,parent,false);
    var wheel=HCyl("DumpsterWheel",dp+new Vector3(0f,0.24f,sd*1.15f),0.48f,0.12f,HBlack,parent);
    wheel.transform.localRotation=Quaternion.Euler(0f,0f,90f); }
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
   var specs=new[]{
    // NE corner building: the one facing spawn on both streets.
    new HeroSpec{x=15.5f,z=15.5f,w=27f,d=27f,floors=6,floorH=3.15f,
     body=new Color(.80f,.55f,.31f),trim=HStone,paint=HTeal,
     shopZ="كشري الحارة",shopX="قهوة النيل",signZ=ShopSign[0],
     signX=ShopSign[7],setback=true,enclosed=false,detail=1f,faceX=1,faceZ=1,style=0,textZ=true,textX=true},
    new HeroSpec{x=-15.5f,z=15.5f,w=25f,d=26f,floors=5,floorH=3.05f,
     body=new Color(.76f,.47f,.32f),trim=new Color(.88f,.80f,.66f),paint=HGreen,
     shopZ="صيدلية الشفا",shopX="مكتبة النور",signZ=ShopSign[7],
     signX=ShopSign[2],setback=false,enclosed=true,detail=1f,faceX=-1,faceZ=1,style=1,textZ=true,textX=true},
    new HeroSpec{x=15.5f,z=-15.5f,w=26f,d=24f,floors=7,floorH=3.0f,
     body=new Color(.84f,.64f,.37f),trim=HStone,paint=new Color(.55f,.25f,.15f),
     shopZ="فرن بلدي",shopX="عصير قصب",signZ=ShopSign[3],
     signX=ShopSign[4],setback=true,enclosed=false,detail=1f,faceX=1,faceZ=-1,style=2,textZ=true,textX=true},
    new HeroSpec{x=-15.5f,z=-15.5f,w=24f,d=25f,floors=4,floorH=3.25f,
     body=new Color(.70f,.43f,.27f),trim=HStoneD,paint=HTeal,
     shopZ="بقالة الأمين",shopX="ورشة الأمل",signZ=ShopSign[2],
     signX=new Color(.55f,.57f,.60f),setback=false,enclosed=true,detail=1f,faceX=-1,faceZ=-1,style=3,textZ=true,textX=true,closedX=true}};
   foreach(var s in specs) HeroBuilding(parent,rng,s);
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
   float gapX=4f+(float)rng.NextDouble()*2.5f, gapZ=4f+(float)rng.NextDouble()*2.5f;
   int clothOff=rng.Next(Cloth.Length), goodsOff=rng.Next(Goods.Length),
       shutOff=rng.Next(Shutter.Length);
   var names=new System.Collections.Generic.List<string>(DistrictShops[district]);
   string NextShop(){ int i=rng.Next(names.Count); string n=names[i]; names.RemoveAt(i); return n; }
   Color NextSign(){ var idx=DistrictSignIdx[district];
    return ShopSign[idx[rng.Next(idx.Length)]]; }
   int shopIdx=0; // 6 of 8 shops get Arabic text, 2 get bordered boards
   for(int i=0;i<2;i++) for(int j=0;j<2;j++){
    int sx=i==0?-1:1, sz=j==0?-1:1;
    float w=Mathf.Min(23f+(float)rng.NextDouble()*3.5f,29.2f-gapX/2f);
    float d=Mathf.Min(23f+(float)rng.NextDouble()*3.5f,29.2f-gapZ/2f);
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
    HeroBuilding(parent,rng,s);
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

  void HeroBuilding(Transform parent,System.Random rng,HeroSpec s){
   float h=s.floors*s.floorH;
   int nx=s.faceX!=0?s.faceX:(s.x>0?1:-1), nz=s.faceZ!=0?s.faceZ:(s.z>0?1:-1);
   var c=new Vector3(s.x,0f,s.z);
   Box("HeroBuilding",c+Vector3.up*(h/2f),new Vector3(s.w,h,s.d),s.body,parent,true,FacadeMat(s.body));
   // corner quoin strips on the three street-visible corners (trim identity
   // the flat box corners lacked); the alley corner keeps its drainpipe.
   foreach(var q in new[]{new Vector2(nx,nz),new Vector2(nx,-nz),new Vector2(-nx,nz)})
    Box("Quoin",new Vector3(s.x+q.x*(s.w/2f-0.05f),h/2f,s.z+q.y*(s.d/2f-0.05f)),
        new Vector3(0.62f,h,0.62f),s.trim,parent,false);
   // dark dirt skirt at the foot (phase 16 contact grounding: the wall/
   // pavement seam was a clean bright line, buildings read pasted on)
   Box("BaseSkirt",c+Vector3.up*0.17f,new Vector3(s.w+0.75f,0.34f,s.d+0.75f),HSoil,parent,false);
   // stone plinth with block joints + painted ground band (typical shaabi base)
   Box("Plinth",c+Vector3.up*0.45f,new Vector3(s.w+0.35f,0.9f,s.d+0.35f),HStoneD,parent,false);
   Box("PaintBand",c+Vector3.up*1.15f,new Vector3(s.w+0.18f,0.55f,s.d+0.18f),s.paint,parent,false);
   // main cornice: two stepped ledges + dentil row on outward faces
   Box("Cornice",c+Vector3.up*(h+0.10f),new Vector3(s.w+0.55f,0.24f,s.d+0.55f),s.trim,parent,false);
   Box("Cornice",c+Vector3.up*(h+0.34f),new Vector3(s.w+0.95f,0.26f,s.d+0.95f),s.trim,parent,false);
   Roof(parent,s.district,rng,s.x,s.z,s.w,s.d,h+0.45f);
   if(s.setback){ // setback top floor with its own terrace parapet + pergola
    float sw=s.w-7f, sd=s.d-7f, sy=h+0.45f;
    Color setCol=s.detail>=1f?new Color(s.body.r*1.06f,s.body.g*1.06f,s.body.b*1.06f):s.body;
    Box("Setback",new Vector3(s.x-nx*1.5f,sy+1.45f,s.z-nz*1.5f),new Vector3(sw,2.9f,sd),
        setCol,parent,true,FacadeMat(setCol));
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
    HeroRail(parent,new Vector3(cxp+nx*2.18f,y,czp+nz*0.55f),new Vector3(nx,0f,0f),3.3f,s.detail);
    HeroRail(parent,new Vector3(cxp+nx*0.55f,y,czp+nz*2.18f),new Vector3(0f,0f,nz),3.3f,s.detail);
    if(rng.NextDouble()<(s.detail>=1f?0.6:s.district==3?0.3:0.45)) HSph("CornerPlant",new Vector3(cxp+nx*1.75f,y+0.55f,czp+nz*1.75f),
        new Vector3(0.85f,0.75f,0.85f),HLeafL,parent);
   }
   // drainpipe down the corner + junction boxes / conduit runs
   HCyl("Drainpipe",new Vector3(cxp+nx*0.28f,h/2f,czp-nz*(s.d*0.30f)),0.24f,h/2f,HMetalL,parent);
   Box("MeterBox",new Vector3(cxp+nx*0.22f,1.7f,czp-nz*(s.d*0.18f)),
       new Vector3(0.3f,1.0f,0.85f),HMetal,parent,false);
  }

  // Compact alley window: surround, glass, mullion, sill and شيش shutters in
  // mixed states (closed / open flat / one side shut); new blocks get a
  // roller-shutter box instead. ~6 boxes, palette colours already in the
  // chunk, so no new combined materials. Also used on setback walls.
  void AlleyWindow(Transform parent,System.Random rng,HeroSpec s,Vector3 c,Vector3 n,
                   float u,float y,float w,float hh){
   FBox(parent,c,n,u,y,0.06f,w+0.36f,hh+0.36f,0.14f,s.trim);          // surround
   bool lit=rng.NextDouble()<0.26;
   FBox(parent,c,n,u,y,0.11f,w,hh,0.07f,
        lit?HLit:(rng.NextDouble()<(s.district==3?0.7:0.5)?HGlassL:HGlass));
   if(s.detail>=1f&&rng.NextDouble()<0.4) // curtain strip (hero only)
    FBox(parent,c,n,u-w*0.27f,y+0.06f,0.15f,w*0.4f,hh*0.84f,0.04f,HCurtain);
   FBox(parent,c,n,u,y,0.16f,0.08f,hh,0.05f,HWoodD);                  // mullion
   FBox(parent,c,n,u,y-hh/2f-0.12f,0.20f,w+0.5f,0.14f,0.38f,s.trim); // sill
   if(s.district==3){ // roller shutter housing, no شيش in new blocks
    if(rng.NextDouble()<0.75)
     FBox(parent,c,n,u,y+hh/2f+0.22f,0.16f,w+0.24f,0.3f,0.24f,HMetalL);
    return;
   }
   Color shut=PickShut(s,rng);
   double state=rng.NextDouble()+(s.district==2?0.18:0.0);
   if(state<0.32){ // closed شيش
    if(s.detail<1f) FBox(parent,c,n,u,y,0.20f,w,hh,0.06f,shut); // one leaf at district detail
    else { foreach(float sd in new[]{-1f,1f})
     FBox(parent,c,n,u+sd*w*0.26f,y,0.20f,w*0.5f,hh,0.06f,shut);
    FBox(parent,c,n,u,y,0.24f,w*0.92f,0.07f,0.04f,HBlack); } // slat line, hero only
   } else { // open flat against the wall (sometimes one leaf left shut)
    foreach(float sd in new[]{-1f,1f}){
     if(state>0.8f&&sd>0){ FBox(parent,c,n,u+sd*w*0.26f,y,0.20f,w*0.5f,hh,0.06f,shut); continue; }
     FBox(parent,c,n,u+sd*(w*0.5f+0.30f),y,0.12f,w*0.44f,hh,0.06f,shut);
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
   foreach(float sd in new[]{-1f,1f}) // edge pilasters frame the face
    FBox(parent,c,n,sd*(len/2f-0.45f),h/2f+0.6f,0.08f,0.7f,h-1.2f,0.18f,
         hero?new Color(s.body.r*0.92f,s.body.g*0.92f,s.body.b*0.92f):s.trim);
   // back door near one corner: frame, leaf, handle, canopy, step, lamp
   float doorSide=rng.NextDouble()<0.5?-1f:1f, doorU=doorSide*(len/2f-2.4f);
   FBox(parent,c,n,doorU,1.5f,0.08f,1.9f,3.0f,0.2f,HStoneD);
   FBox(parent,c,n,doorU,1.42f,0.17f,1.45f,2.85f,0.14f,HWoodD);
   FBox(parent,c,n,doorU-doorSide*0.5f,1.42f,0.27f,0.15f,0.15f,0.09f,Gold);
   FBox(parent,c,n,doorU,3.22f,0.6f,2.4f,0.14f,1.2f,s.trim);          // canopy
   FBox(parent,c,n,doorU,0.12f,0.55f,2.1f,0.24f,1.1f,HStone);         // step
   HSph("AlleyDoorLamp",c+t*(doorU+doorSide*1.3f)+n*0.38f+Vector3.up*2.85f,
       Vector3.one*0.4f,HLit,parent);
   // meter boxes + conduit beside the door
   FBox(parent,c,n,doorU-doorSide*1.55f,1.65f,0.2f,0.85f,1.05f,0.3f,HMetal);
   if(hero) FBox(parent,c,n,doorU-doorSide*1.55f,2.85f,0.14f,0.12f,1.4f,0.12f,HMetalL);
   // barred ground-floor windows (kitchen/bathroom size)
   foreach(float gu in new[]{-len/4f,len/4f}){
    FBox(parent,c,n,gu,1.85f,0.06f,1.5f,1.35f,0.14f,s.trim);
    FBox(parent,c,n,gu,1.85f,0.11f,1.25f,1.1f,0.07f,HGlass);
    foreach(float bar in hero?new[]{-0.32f,0.32f}:new[]{0f}) // 1 bar at district detail
     FBox(parent,c,n,gu+bar,1.85f,0.2f,0.07f,1.1f,0.05f,HMetal);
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
     if(rng.NextDouble()<acP){ // AC unit (+ grille/drip pipe on hero only)
      float au=u+(hero?bayW*0.30f:2.15f);
      FBox(parent,c,n,au,y0+0.78f,0.4f,1.15f,0.82f,0.58f,HWhite);
      if(hero){ FBox(parent,c,n,au,y0+0.78f,0.71f,0.95f,0.62f,0.05f,HMetalL);
       FBox(parent,c,n,au+0.45f,y0+0.12f,0.16f,0.09f,0.55f,0.09f,HMetalL); }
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
     FBox(parent,c,n,u,y-0.62f-(u+len/3f)/(len*2f/3f)*0.3f,0.97f,
          1.05f,1.1f,0.06f,PickCloth(s,rng));
    }
   }
   // soil/drain pipes: main stack opposite the door + thinner painted pipe
   float pipeU=-doorSide*(len/2f-1.15f);
   HCyl("AlleyPipe",c+t*pipeU+n*0.3f+Vector3.up*(h/2f),0.26f,h/2f,HMetalL,parent);
   for(int f=1;f<s.floors;f+=2){
    FBox(parent,c,n,pipeU,f*s.floorH,0.3f,0.4f,0.16f,0.4f,HMetal);    // collar
    if(hero||f==1) // junction boxes: every collar on hero, one at district detail
     FBox(parent,c,n,pipeU+0.55f,f*s.floorH+0.9f,0.18f,0.55f,0.7f,0.22f,HMetal);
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
   int patches=hero?2:s.district==0?2:s.district==1?2:s.district==2?1:0;
   for(int i=0;i<patches;i++){
    float u=(float)(rng.NextDouble()-0.5)*(len-6f), y=2.4f+(float)rng.NextDouble()*(h-4.5f);
    FBox(parent,c,n,u,y,0.04f,1.5f+(float)rng.NextDouble()*1.6f,1.05f,0.07f,
         rng.NextDouble()<0.5?HBrick:HBrickD);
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
    if(s.style==3) FBox(parent,c,n,0f,f*s.floorH-0.42f,0.07f,len,0.12f,0.16f,s.paint);
   }
   float dentil=s.detail>=1f?1.7f:4.6f; // 15A trim
   for(int i=0;i<Mathf.FloorToInt(len/dentil);i++)
    FBox(parent,c,n,-len/2f+0.8f+i*dentil,h-0.32f,0.16f,0.55f,0.34f,0.3f,s.trim);
   // exposed-brick patches + weather streaks (shaabi wear; none in new blocks)
   int patches=s.detail>=1f?3:s.district==0?2:s.district==1?2:s.district==2?1:0;
   for(int i=0;i<patches;i++){
    float u=(float)(rng.NextDouble()-0.5)*(len-5f), y=2.2f+(float)rng.NextDouble()*(h-4f);
    FBox(parent,c,n,u,y,0.045f,1.6f+(float)rng.NextDouble()*1.8f,1.1f,0.07f,
         rng.NextDouble()<0.5?HBrick:HBrickD);
    for(int b=0;b<3;b++) FBox(parent,c,n,u,y-0.35f+b*0.35f,0.09f,1.5f,0.06f,0.05f,HStreak);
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
   HSph("DoorLamp",c+new Vector3(n.z,0f,-n.x)*(doorU-1.35f)+n*0.4f+Vector3.up*2.95f,
       Vector3.one*0.42f,HLit,parent);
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
      FBox(parent,c,n,au,y0+0.72f,0.42f,1.15f,0.82f,0.6f,HWhite);
      FBox(parent,c,n,au,y0+0.72f,0.74f,0.95f,0.62f,0.05f,HMetalL);
      if(s.detail>=1f) FBox(parent,c,n,au+0.45f,y0+0.1f,0.18f,0.09f,0.7f,0.09f,HMetalL);
     }
    }
   }
  }

  // Recessed window: protruding surround, glass set back in a dark reveal,
  // mullion cross, sill + lintel, curtain, شيش shutters open/closed/half.
  void HeroWindow(Transform parent,System.Random rng,HeroSpec s,Vector3 c,Vector3 n,
                  float u,float y,float w,float hh,bool simple=false){
   FBox(parent,c,n,u,y,0.07f,w+0.42f,hh+0.42f,0.16f,s.detail>=1f?HStone:s.trim); // surround
   if(!simple) FBox(parent,c,n,u,y,0.10f,w+0.14f,hh+0.14f,0.14f,HBlack); // dark reveal
   bool lit=rng.NextDouble()<0.32;
   FBox(parent,c,n,u,y,0.13f,w,hh,0.08f,lit?HLit:(rng.NextDouble()<(s.district==3?0.7:0.5)?HGlassL:HGlass));
   if(!simple&&rng.NextDouble()<(s.detail>=1f?0.55:0.18)) // curtain behind the glass
    FBox(parent,c,n,u-w*0.26f,y+0.08f,0.18f,w*0.44f,hh*0.86f,0.04f,HCurtain);
   FBox(parent,c,n,u,y,0.20f,0.09f,hh,0.06f,HWoodD);                  // mullions
   if(!simple) FBox(parent,c,n,u,y+hh*0.18f,0.20f,w,0.09f,0.06f,HWoodD);
   FBox(parent,c,n,u,y-hh/2f-0.16f,0.24f,w+0.55f,0.16f,0.42f,s.detail>=1f?HStone:s.trim); // sill
   if(!simple&&s.detail>=1f) FBox(parent,c,n,u,y+hh/2f+0.30f,0.18f,w+0.6f,0.2f,0.3f,HStone); // lintel
   if(simple) return;
   Color shut=PickShut(s,rng);
   double state=rng.NextDouble()+(s.district==3?0.45:s.district==2?0.18:0.0); // new blocks: shutters mostly open
   if(state<0.34){ // closed شيش with slats
    foreach(float sd in new[]{-1f,1f}){
     FBox(parent,c,n,u+sd*w*0.26f,y,0.24f,w*0.5f,hh,0.07f,shut);
     for(int sl=0;sl<(s.detail>=1f?3:1);sl++)
      FBox(parent,c,n,u+sd*w*0.26f,y-hh*0.3f+sl*hh*0.3f,0.29f,w*0.44f,0.07f,0.04f,HBlack);
    }
   } else if(state<0.78){ // open flat against the wall (one side sometimes shut)
    foreach(float sd in new[]{-1f,1f}){
     if(state>0.62f&&sd>0){ FBox(parent,c,n,u+sd*w*0.26f,y,0.24f,w*0.5f,hh,0.07f,shut); continue; }
     FBox(parent,c,n,u+sd*(w*0.5f+0.34f),y,0.14f,w*0.46f,hh,0.07f,shut);
     if(s.detail>=1f) FBox(parent,c,n,u+sd*(w*0.5f+0.34f),y,0.19f,w*0.36f,0.1f,0.04f,HWoodD);
    }
   }
   if(rng.NextDouble()<(s.district==2?0.4:s.district==3?0.15:0.25)){ // flower box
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
   int bars=Mathf.Max(3,Mathf.FloorToInt(len/(detail>=1f?0.72f:2.6f))); // 15A trim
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
   FBox(parent,c,n,u,y0-0.16f,depth/2f,bw-0.3f,0.14f,depth-0.25f,HStoneD);
   FBox(parent,c,n,u,y0-0.30f,0.06f,bw*0.94f,0.16f,0.1f,HStreak); // fake AO under slab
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
      float iw=0.6f+(float)rng.NextDouble()*0.42f, ih=0.62f+(float)rng.NextDouble()*0.5f;
      float iu=u-bw*0.32f+i*(bw*0.64f/Mathf.Max(1,items-1))+(float)(rng.NextDouble()-0.5)*0.3f;
      FBox(parent,c,n,iu,y0+1.62f-ih/2f,depth+0.07f,iw,ih,0.06f,PickCloth(s,rng));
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
    int mull=Mathf.FloorToInt(sw/(s.detail>=1f?2.6f:3.2f));                                  // glass + mullions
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
   }
   foreach(float sd in new[]{-1f,1f}){                                   // columns + capitals
    FBox(parent,c,n,su+sd*(sw/2f+0.55f),1.8f,0.30f,0.75f,3.6f,0.55f,s.trim);
    FBox(parent,c,n,su+sd*(sw/2f+0.55f),3.68f,0.34f,1.0f,0.3f,0.7f,s.trim);
   }
   // sign board by style: 0 bordered, 1 plain panel, 2 tall inset panel,
   // 3 panel with a white bottom stripe. Text fitted to the board width.
   float signH=s.style==2?1.55f:1.25f, signY=s.style==2?4.5f:4.35f;
   FBox(parent,c,n,su,signY,0.38f,sw+1.6f,signH,0.5f,signC);
   if(s.style==0){ FBox(parent,c,n,su,signY,0.66f,sw+1.25f,0.95f,0.06f,HWhite);
    FBox(parent,c,n,su,signY,0.70f,sw+0.95f,0.72f,0.05f,signC); }
   else if(s.style==2) FBox(parent,c,n,su,signY,0.66f,sw+1.1f,1.15f,0.06f,HWhite);
   else if(s.style==3) FBox(parent,c,n,su,signY-0.48f,0.66f,sw+1.6f,0.28f,0.06f,HWhite);
   FBox(parent,c,n,su,signY+signH/2f+0.09f,0.42f,sw+2.0f,0.18f,0.62f,s.trim); // string course
   FBox(parent,c,n,su,signY-signH/2f-0.06f,0.66f,sw+1.6f,0.1f,0.08f,HLit);   // lit underline
   if(textSign) FSign(parent,shop,c,n,su,signY+(s.style==3?0.14f:0f),0.78f,
                      s.style==2?1.15f:1.0f,sw+0.9f);
   else for(int b=0;b<3;b++) // board with lettering bars (no TextMesh)
    FBox(parent,c,n,su-sw*0.28f+b*sw*0.28f,signY,0.74f,sw*0.18f,0.42f,0.05f,HWhite);
   int signLights=s.detail>=1f?5:s.style==1?0:2;
   for(int i=0;i<signLights;i++) HSph("SignLight",
       c+new Vector3(n.z,0f,-n.x)*(su-sw*0.4f+i*(sw*0.8f/Mathf.Max(1,signLights-1)))+n*0.72f+Vector3.up*3.62f,
       Vector3.one*0.3f,HLit,parent);
   // perpendicular blade sign with border
   var bt=new Vector3(n.z,0f,-n.x);
   var blade=Box("BladeSign",c+bt*(su-dir*(sw/2f+0.4f))+n*1.35f+Vector3.up*3.6f,
       Mathf.Abs(n.z)>0.5f?new Vector3(0.18f,1.9f,2.0f):new Vector3(2.0f,1.9f,0.18f),
       s.detail>=1f?ShopSign[rng.Next(ShopSign.Length)]:signC,parent,false);
   foreach(float sd in new[]{-1f,1f}) // white inset panel on both blade faces
    Box("BladeInset",c+bt*(su-dir*(sw/2f+0.4f)+sd*0.11f)+n*1.35f+Vector3.up*3.6f,
        Mathf.Abs(n.z)>0.5f?new Vector3(0.05f,1.45f,1.55f):new Vector3(1.55f,1.45f,0.05f),
        HWhite,parent,false);
   Box("BladeArm",c+bt*(su-dir*(sw/2f+0.4f))+n*0.65f+Vector3.up*4.45f,
       Mathf.Abs(n.z)>0.5f?new Vector3(0.12f,0.12f,1.5f):new Vector3(1.5f,0.12f,0.12f),
       HMetal,parent,false);
   // awning by style: 0/1 sloped stripes, 2 flat canopy slab, 3 valance only
   if(s.style==2){
    var canopy=FBox(parent,c,n,su,3.42f,1.45f,sw+0.4f,0.16f,3.1f,signC);
    canopy.transform.localRotation=Quaternion.Euler(
        Mathf.Abs(n.z)>0.5f?n.z*7f:0f,0f,Mathf.Abs(n.x)>0.5f?-n.x*7f:0f);
    FBox(parent,c,n,su,3.28f,2.95f,sw+0.4f,0.34f,0.08f,HWhite);
   }
   int stripes=s.style>=2?0:Mathf.FloorToInt(sw/(s.detail>=1f?1.8f:s.style==1?3.0f:s.district==1?2.8f:3.8f)); // 15A trim
   for(int i=0;i<stripes;i++){
    float u=su-sw/2f+(i+0.5f)*(sw/stripes);
    var strip=FBox(parent,c,n,u,3.28f,1.55f,sw/stripes+0.03f,0.12f,2.9f,
                   i%2==0?signC:HWhite);
    strip.transform.localRotation=Quaternion.Euler(
        Mathf.Abs(n.z)>0.5f?n.z*16f:0f,0f,Mathf.Abs(n.x)>0.5f?-n.x*16f:0f);
    if(s.detail>=1f) FBox(parent,c,n,u,2.82f,2.92f,sw/stripes*0.82f,0.42f,0.07f,
         i%2==0?HWhite:signC);                                           // valance scallop
   }
   if(s.detail<1f&&s.style<2) FBox(parent,c,n,su,2.82f,2.92f,sw,0.42f,0.07f,signC); // plain valance
   if(s.style==3) FBox(parent,c,n,su,3.05f,0.55f,sw,0.5f,0.08f,signC); // hanging valance, no awning
   foreach(float sd in new[]{-1f,1f})
    HBeam("AwningRod",c+bt*(su+sd*sw*0.46f)+n*0.25f+Vector3.up*2.1f,
         c+bt*(su+sd*sw*0.46f)+n*2.85f+Vector3.up*2.95f,0.07f,HMetal,parent);
   // pavement display: crates, goods piles, menu A-board, lanterns, step
   FBox(parent,c,n,su,0.10f,1.05f,sw*0.7f,0.2f,1.7f,HStone);
   int crates=s.detail>=1f||s.district==1?3:2;
   for(int i=0;i<crates;i++){
    float u=su-sw*0.34f+i*(sw*0.68f/Mathf.Max(1,crates-1));
    if(s.style==1){ // grain/spice sacks instead of crates
     HSph("DisplaySack",c+bt*u+n*2.15f+Vector3.up*0.5f,new Vector3(1.15f,0.95f,1.0f),
         HStone,parent);
     HSph("DisplayGoods",c+bt*u+n*2.15f+Vector3.up*1.05f,new Vector3(0.95f,0.4f,0.85f),
         PickGoods(s,rng),parent);
    } else if(s.style==3){ // display table with goods
     FBox(parent,c,n,u,0.92f,2.15f,1.7f,0.12f,1.1f,HWood);
     foreach(float lx in new[]{-0.7f,0.7f})
      FBox(parent,c,n,u+lx,0.45f,2.15f,0.12f,0.9f,0.9f,HWoodD);
     HSph("DisplayGoods",c+bt*u+n*2.15f+Vector3.up*1.2f,new Vector3(1.45f,0.5f,0.95f),
         PickGoods(s,rng),parent);
    } else {
     FBox(parent,c,n,u,0.55f,2.15f,1.25f,0.85f,1.0f,HWood);
     FBox(parent,c,n,u,1.0f,2.15f,1.29f,0.08f,0.24f,HWoodD); // crate batten
     HSph("DisplayGoods",c+bt*u+n*2.15f+Vector3.up*1.18f,new Vector3(1.2f,0.55f,0.95f),
         PickGoods(s,rng),parent);
    }
   }
   var menu=FBox(parent,c,n,su+dir*sw*0.44f,0.72f,2.5f,1.05f,1.45f,0.09f,HWhite);
   menu.transform.localRotation=Quaternion.Euler(
       Mathf.Abs(n.z)>0.5f?n.z*14f:0f,Mathf.Atan2(n.x,n.z)*Mathf.Rad2Deg,
       Mathf.Abs(n.x)>0.5f?-n.x*14f:0f);
   int lanterns=s.detail>=1f||s.district==1?3:2;
   for(int i=0;i<lanterns;i++) HSph("ShopLantern",
       c+bt*(su-sw*0.36f+i*(sw*0.72f/Mathf.Max(1,lanterns-1)))+n*2.75f+Vector3.up*2.45f,Vector3.one*0.46f,HLit,parent);
  }

  // Parked car (phase 16): the bays were painted but always empty, so the
  // 14m streets read wide and vacant vs Ojol Life. ~19 batch items in
  // colours every chunk already carries (district paint, glass, black/
  // white/metal/lit, brick tail-lights) + one collider box. Parked half
  // on the pavement Egyptian-style (centre 33.15 local, inner wheels on
  // the kerb) so the traffic lane at +-3.2 stays visually clear.
  void ParkedCar(Transform parent,Vector3 centre,Vector3 fwd,Color paint,bool taxi){
   var side=new Vector3(fwd.z,0f,-fwd.x);
   float by=centre.y;
   void CB(float u,float y,float v,float su,float sy,float sv,Color col){
    var size=Mathf.Abs(fwd.z)>0.5f?new Vector3(su,sy,sv):new Vector3(sv,sy,su);
    Box("ParkedCar",centre+side*u+fwd*v+Vector3.up*(y-by),size,col,parent,false);
   }
   CB(0f,0.05f,0f,2.35f,0.05f,5.0f,new Color(.10f,.10f,.11f)); // contact shadow (road level)
   Box("ParkedCarHit",centre+Vector3.up*0.75f,
       Mathf.Abs(fwd.z)>0.5f?new Vector3(1.85f,1.5f,4.5f):new Vector3(4.5f,1.5f,1.85f),
       paint,parent,true);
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
   Color band=district==2?HTeal:district==3?new Color(.55f,.58f,.62f):HBrick;
   if(pavement) foreach(int sd in new[]{-1,1}){
    // pavement slabs; E/W shorter so corners do not overlap (z-fighting)
    Box("Pavement",new Vector3(sd*30.6f,0.14f,0f),new Vector3(3.6f,0.28f,56.8f),HPave,parent,true);
    Box("Pavement",new Vector3(0f,0.14f,sd*30.6f),new Vector3(64f,0.28f,3.6f),HPave,parent,true);
    float joint=hero?4f:12f; int nj=Mathf.FloorToInt(60f/joint); // 15A trim: 8f->12f
    for(int i=0;i<nj;i++){
     float t=-28f+i*joint+joint/2f;
     Box("TileJoint",new Vector3(sd*30.6f,0.29f,t),new Vector3(3.6f,0.03f,0.09f),HPaveD,parent,false);
     Box("TileJoint",new Vector3(t,0.29f,sd*30.6f),new Vector3(0.09f,0.03f,3.6f),HPaveD,parent,false);
    }
    Box("PaveBand",new Vector3(sd*29.15f,0.29f,0f),new Vector3(0.55f,0.03f,56.8f),band,parent,false);
    Box("PaveBand",new Vector3(0f,0.29f,sd*29.15f),new Vector3(64f,0.03f,0.55f),band,parent,false);
   }
   // painted curb segments (أسود وأبيض); hero keeps plain stone west/south
   float seg=hero?2f:4f; int nseg=Mathf.RoundToInt(64f/seg);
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
   if(hero) for(int i=0;i<4;i++) HCyl("Tactile",new Vector3(31.6f+i*0.55f,0.31f,31.6f+i*0.55f),
       0.34f,0.03f,new Color(.95f,.75f,.2f),parent);
   // road edge lines on all four streets (64m: stop at the intersections)
   foreach(int sd in new[]{-1,1}){
    Box("EdgeLine",new Vector3(sd*33.6f,0.055f,0f),new Vector3(0.32f,0.03f,64f),HLine,parent,false);
    Box("EdgeLine",new Vector3(0f,0.055f,sd*33.6f),new Vector3(64f,0.03f,0.32f),HLine,parent,false);
   }
   // lane arrows, rotated consistently round the block (hero pattern):
   // +x street points +z, -x street -z, +z street +x, -z street -x.
   void Arrow(float x,float z,float dx,float dz){
    Box("ArrowShaft",new Vector3(x,0.055f,z),
        Mathf.Abs(dz)>0.5f?new Vector3(0.55f,0.03f,4.4f):new Vector3(4.4f,0.03f,0.55f),HLine,parent,false);
    var head=Box("ArrowHead",new Vector3(x+dx*2.9f,0.055f,z+dz*2.9f),
        new Vector3(1.9f,0.03f,1.9f),HLine,parent,false);
    head.transform.localRotation=Quaternion.Euler(0f,45f,0f);
   }
   if(hero){ Arrow(42.2f,-18f,0f,1f); Arrow(42.2f,14f,0f,1f);
             Arrow(-14f,35.8f,1f,0f); Arrow(18f,35.8f,1f,0f); }
   else { Arrow(42.2f,-10f,0f,1f); Arrow(-42.2f,10f,0f,-1f);
          Arrow(-10f,35.8f,1f,0f); Arrow(10f,-35.8f,-1f,0f); }
   // parking bays along two sides (hero: east; district: alternating pair)
   void Bays(bool eastSide,int sd){
    for(int i=0;i<5;i++){ float t=-26f+i*6.4f;
     Box("BayLine",eastSide?new Vector3(sd*35.4f,0.055f,t):new Vector3(t,0.055f,sd*35.4f),
         eastSide?new Vector3(3.4f,0.03f,0.28f):new Vector3(0.28f,0.03f,3.4f),HLine,parent,false);
     if(i==4) Box("BayLine",eastSide?new Vector3(sd*35.4f,0.055f,t+6.4f):new Vector3(t+6.4f,0.055f,sd*35.4f),
         eastSide?new Vector3(3.4f,0.03f,0.28f):new Vector3(0.28f,0.03f,3.4f),HLine,parent,false);
    }
    Box("BayLine",eastSide?new Vector3(sd*37.05f,0.055f,-13.2f):new Vector3(-13.2f,0.055f,sd*37.05f),
        eastSide?new Vector3(0.28f,0.03f,32f):new Vector3(32f,0.03f,0.28f),HLine,parent,false);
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
     ParkedCar(parent,new Vector3(33.15f,0.10f,-20.5f),Vector3.forward,CarPaint(0),false);
     ParkedCar(parent,new Vector3(33.15f,0.10f,0.5f),Vector3.forward,HWhite,true);
     ParkedCar(parent,new Vector3(33.15f,0.10f,13f),Vector3.forward,CarPaint(2),false);
     ParkedCar(parent,new Vector3(-14f,0.10f,33.15f),Vector3.right,CarPaint(1),false);
     ParkedCar(parent,new Vector3(12.5f,0.10f,33.15f),Vector3.right,CarPaint(0),false);
    } else {
     int sd=baysEastNorth?1:-1;
     float[] spots={-21f,-6f,8f};
     float t1=spots[rng.Next(spots.Length)], t2=spots[rng.Next(spots.Length)];
     ParkedCar(parent,new Vector3(sd*33.15f,0.10f,t1),
         sd>0?Vector3.forward:Vector3.back,CarPaint(rng.Next(3)),rng.NextDouble()<0.25);
     if(district!=3) // new blocks: one car only, streets stay neat
      ParkedCar(parent,new Vector3(t2,0.10f,sd*33.15f),
          sd>0?Vector3.right:Vector3.left,CarPaint(rng.Next(3)),rng.NextDouble()<0.25);
    }
   }
   // drain grate + patched asphalt (+ oil stain on the hero corner)
   Box("Drain",new Vector3(33.9f,0.06f,24f),new Vector3(0.9f,0.04f,1.8f),HMetal,parent,false);
   for(int i=0;i<(hero?5:3);i++) Box("DrainSlot",new Vector3(33.9f,0.085f,23.35f+i*0.33f),
       new Vector3(0.7f,0.02f,0.13f),HBlack,parent,false);
   if(hero||district!=3) Box("Patch",new Vector3(40f,0.045f,-6f),new Vector3(5.5f,0.025f,4f),
       new Color(.20f,.20f,.21f),parent,false);
   if(hero) HCyl("OilStain",new Vector3(36.5f,0.05f,8f),2.6f,0.02f,new Color(.10f,.10f,.11f),parent);
   // second gutter drain (north street) + kerbside manhole with dark ring
   Box("Drain",new Vector3(-18f,0.06f,33.9f),new Vector3(1.8f,0.04f,0.9f),HMetal,parent,false);
   for(int i=0;i<3;i++) Box("DrainSlot",new Vector3(-18.65f+i*0.65f,0.085f,33.9f),
       new Vector3(0.3f,0.02f,0.7f),HBlack,parent,false);
   HCyl("ManholeRing",new Vector3(36.8f,0.05f,14f),1.35f,0.03f,new Color(.10f,.10f,.11f),parent);
   HCyl("Manhole",new Vector3(36.8f,0.065f,14f),1.05f,0.03f,new Color(.28f,.28f,.30f),parent);
   // bollards guarding the corner pavement
   if(pavement) foreach(float t in (hero?new[]{24f,28f,32f}:new[]{27f,31f})){
    HCyl("Bollard",new Vector3(31.9f,0.55f,t),0.34f,0.55f,HMetal,parent);
    HCyl("Bollard",new Vector3(t,0.55f,31.9f),0.34f,0.55f,HMetal,parent);
    HCyl("BollardBand",new Vector3(31.9f,0.92f,t),0.37f,0.09f,HWhite,parent);
    HCyl("BollardBand",new Vector3(t,0.92f,31.9f),0.37f,0.09f,HWhite,parent);
   }
   if(pavement) SidewalkClutter(parent,rng,district,hero,baysEastNorth);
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
   int spots=hero?7:6; // 15A: denser pavement life
   for(int i=0;i<spots;i++){
    int edge=rng.Next(4); float t=-25f+(float)rng.NextDouble()*50f;
    // point on the pavement ring, 1.6m from the kerb, facing the street
    Vector3 p=edge==0?new Vector3(31.65f,0f,t):edge==1?new Vector3(-31.65f,0f,t)
             :edge==2?new Vector3(t,0f,31.65f):new Vector3(t,0f,-31.65f); // kerb side, clear of shop displays
    Vector3 fwd=edge==0?Vector3.right:edge==1?Vector3.left:edge==2?Vector3.forward:Vector3.back;
    Vector3 side=new Vector3(fwd.z,0f,-fwd.x);
    ContactShadow(parent,p,2.1f,0.295f); // phase 16 grounding for clutter
    double kind=rng.NextDouble();
    if(kind<0.22){ // litter bin
     HCyl("Bin",p+Vector3.up*0.55f,0.72f,0.55f,district==3?HMetalL:HMetal,parent);
     HCyl("BinRim",p+Vector3.up*1.12f,0.78f,0.07f,HMetal,parent);
     HSph("BinBag",p+Vector3.up*1.22f,new Vector3(0.62f,0.4f,0.62f),HBlack,parent);
    } else if(kind<0.42){ // potted plant by the shopfront
     HCyl("Pot",p+Vector3.up*0.35f,0.85f,0.35f,district==3?HStoneD:HBrick,parent);
     HCyl("PotRim",p+Vector3.up*0.72f,0.95f,0.08f,district==3?HStoneD:HBrickD,parent);
     HSph("PotPlant",p+Vector3.up*1.05f,new Vector3(1.05f,0.85f,1.05f),
          rng.NextDouble()<0.5?HLeaf:HLeafL,parent);
     HSph("PotPlant",p+side*0.38f+Vector3.up*1.32f,new Vector3(0.7f,0.6f,0.7f),HLeafL,parent);
    } else if(kind<0.60){ // stacked crates / gas bottles
     if(district<=1&&rng.NextDouble()<0.5f) GasBottles(parent,p,side);
     else { Crate(parent,p+Vector3.up*0.48f,0.95f,HWood);
      if(rng.NextDouble()<0.6f) Crate(parent,p+Vector3.up*1.4f,0.85f,
          new Color(.62f,.47f,.30f)); }
    } else if(kind<0.80){ // parked bicycle leaning at the kerb
     Vector3 a=p-side*0.85f+Vector3.up*0.42f, b2=p+side*0.85f+Vector3.up*0.42f;
     foreach(var wp in new[]{a,b2}){
      var wheel=HCyl("BikeWheel",wp,0.84f,0.07f,HBlack,parent);
      wheel.transform.localRotation=Quaternion.FromToRotation(Vector3.up,fwd); }
     HBeam("BikeFrame",a+Vector3.up*0.05f,p+Vector3.up*0.95f,0.07f,DistrictPaint[district][0],parent);
     HBeam("BikeFrame",b2+Vector3.up*0.05f,p+Vector3.up*0.95f,0.07f,DistrictPaint[district][0],parent);
     Box("BikeSeat",p-side*0.35f+Vector3.up*1.05f,new Vector3(0.42f,0.09f,0.3f),HWoodD,parent,false);
     Box("BikeBasket",b2+Vector3.up*0.62f,new Vector3(0.55f,0.45f,0.55f),HWood,parent,false);
     HBeam("BikeBars",b2+Vector3.up*0.55f-fwd*0.3f,b2+Vector3.up*0.55f+fwd*0.3f,0.06f,HMetalL,parent);
    } else { // parked scooter: shield, floor, seat, wheels
     Vector3 a=p-side*0.75f, b2=p+side*0.75f;
     foreach(var wp in new[]{a,b2}){
      var wheel=HCyl("ScooterWheel",wp+Vector3.up*0.34f,0.68f,0.14f,HBlack,parent);
      wheel.transform.localRotation=Quaternion.FromToRotation(Vector3.up,fwd); }
     var body=Box("ScooterBody",p+Vector3.up*0.62f,new Vector3(1.7f,0.55f,0.55f),
         DistrictPaint[district][rng.Next(3)],parent,false);
     body.transform.localRotation=Quaternion.Euler(0f,Mathf.Atan2(side.x,side.z)*Mathf.Rad2Deg-90f,0f);
     var shield=Box("ScooterShield",b2+Vector3.up*0.95f,new Vector3(0.14f,1.05f,0.62f),
         HWhite,parent,false);
     shield.transform.localRotation=Quaternion.Euler(0f,Mathf.Atan2(side.x,side.z)*Mathf.Rad2Deg-90f,0f);
     var seat=Box("ScooterSeat",p-side*0.3f+Vector3.up*1.02f,new Vector3(0.95f,0.16f,0.5f),HBlack,parent,false);
     seat.transform.localRotation=body.transform.localRotation;
     // delivery top-box + headlight + handlebar: parked Ojol scooter, not a blob
     var topBox=Box("ScooterTopBox",p-side*0.95f+Vector3.up*1.25f,new Vector3(0.62f,0.62f,0.62f),
         DistrictPaint[district][rng.Next(3)],parent,false);
     topBox.transform.localRotation=body.transform.localRotation;
     HSph("ScooterLight",b2+fwd*0.1f+Vector3.up*1.32f,Vector3.one*0.3f,HLit,parent);
     HBeam("ScooterBars",b2+Vector3.up*1.45f-fwd*0.34f,b2+Vector3.up*1.45f+fwd*0.34f,0.06f,HMetalL,parent);
    }
   }
  }

  void HeroStreetProps(Transform parent,System.Random rng){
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
   HCyl("AhwaUmbrella",new Vector3(27.5f,3.35f,27.5f),7.6f,0.32f,HGreen,parent);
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
       ShopSign[2],parent,true);
   HCyl("CartUmbrella",new Vector3(30.3f,3.15f,18f),4.8f,0.3f,ShopSign[0],parent);
   HCyl("Urn",new Vector3(30.3f,2.05f,17.4f),0.62f,0.4f,HMetalL,parent);
   TeaCartDetails(parent,new Vector3(30.5f,0f,18f));
   GasBottles(parent,new Vector3(30.6f,0f,-14f),Vector3.forward);
   for(int i=0;i<4;i++) Crate(parent,new Vector3(30.4f,0.5f+(i>1?0.95f:0f),-24f+(i%2)*1.15f),
       0.95f,i%2==0?HWood:new Color(.62f,.47f,.30f));
   Box("Dumpster",new Vector3(-30.2f,0.85f,26f),new Vector3(1.6f,1.5f,2.9f),HGreen,parent,true);
   Box("DumpsterLid",new Vector3(-30.2f,1.68f,26f),new Vector3(1.7f,0.14f,3.0f),
       new Color(.16f,.36f,.24f),parent,false);
   DumpsterDetails(parent,new Vector3(-30.2f,0f,26f));
   for(int i=0;i<3;i++) HSph("TrashBag",new Vector3(-29.2f,0.42f,23.9f+i*0.95f),
       new Vector3(0.85f,0.8f,0.85f),HBlack,parent);
   Box("PosterBoard",new Vector3(18f,1.7f,31.9f),new Vector3(4.6f,2.5f,0.16f),HWoodD,parent,false);
   for(int i=0;i<6;i++) Box("Poster",new Vector3(16.3f+(i%3)*1.7f,2.15f-(i/3)*1.05f,32.02f),
       new Vector3(1.35f,0.9f,0.05f),Cloth[i%Cloth.Length],parent,false);
   // ficus trees in square planters + palms at the far corners
   foreach(var tp in new[]{new Vector3(30.6f,0f,6f),new Vector3(6f,0f,30.6f),
                           new Vector3(30.6f,0f,-30.6f)})
    FicusTree(parent,rng,tp,HBrick);
   Palm(parent,rng,-30.6f,-30.6f); Palm(parent,rng,-30.6f,8f);
   // parked handcart + bicycle-ish frame by the bakery side
   Box("Cart",new Vector3(30.2f,1.0f,-6f),new Vector3(1.9f,0.18f,3.0f),HWood,parent,true);
   foreach(float sd in new[]{-1f,1f}){
    var wheel=HCyl("CartWheel",new Vector3(30.2f+sd*1.05f,0.52f,-6f),1.05f,0.1f,HBlack,parent);
    wheel.transform.localRotation=Quaternion.Euler(0f,0f,90f);
    HBeam("CartHandle",new Vector3(30.2f+sd*0.7f,1.0f,-4.5f),
         new Vector3(30.2f+sd*0.7f,0.3f,-3.3f),0.09f,HWoodD,parent);
   }
   for(int i=0;i<3;i++) HSph("CartGoods",new Vector3(30.2f,1.38f,-6.9f+i*0.9f),
       new Vector3(1.55f,0.6f,0.85f),Goods[i%Goods.Length],parent);
  }

  // District street props: the hero prop vocabulary (double-arm lamps,
  // utility poles + sagging wires, ficus/palms, ahwa corner, tea cart, gas
  // bottles, crates, dumpster, poster board, handcart, benches, bus stop)
  // mirrored to a random corner and flavoured per district. New blocks get
  // no poles/wires (underground) and neat planters instead of clutter.
  void DistrictProps(Transform parent,System.Random rng,int district,int clothOff,int goodsOff){
   int sx=rng.NextDouble()<0.5?-1:1, sz=rng.NextDouble()<0.5?-1:1;
   Vector3 P(float x,float z)=>new Vector3(sx*x,0f,sz*z);
   Color lampCol=district==3?HMetalL:HMetal;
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
      var flag=Box("CornerFlag",fp,new Vector3(0.85f,1.05f,0.06f),
          Cloth[(clothOff+f)%Cloth.Length],parent,false);
      flag.transform.localRotation=Quaternion.Euler(0f,sx*sz*45f,10f);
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
    HCyl("AhwaUmbrella",ac+Vector3.up*3.35f,7.6f,0.32f,HGreen,parent);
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
     Box("Planter",pl+Vector3.up*0.35f,new Vector3(1.9f,0.7f,0.95f),HBrick,parent,false);
     HSph("Shrub",pl+Vector3.up*0.95f,new Vector3(1.7f,0.85f,0.85f),HLeafL,parent);
     HSph("Shrub",pl+new Vector3(0.45f,1.25f,0f),new Vector3(1.0f,0.65f,0.7f),HLeaf,parent);
    }
   }
   if(district<=2&&rng.NextDouble()<0.55){ // tea cart
    var tc=P(30.5f,18f);
    ContactShadow(parent,tc,3.2f);
    Box("TeaCart",tc+Vector3.up*0.95f,new Vector3(1.35f,1.35f,2.3f),
        ShopSign[2],parent,true);
    HCyl("CartUmbrella",tc+new Vector3(-0.2f,3.15f,0f),4.8f,0.3f,ShopSign[0],parent);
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
    if(rng.NextDouble()<0.6){ var hc=P(30.2f,-6f);
     Box("Cart",hc+Vector3.up*1.0f,new Vector3(1.9f,0.18f,3.0f),HWood,parent,true);
     foreach(float sd in new[]{-1f,1f}){
      var wheel=HCyl("CartWheel",hc+new Vector3(sd*1.05f,0.52f,0f),1.05f,0.1f,HBlack,parent);
      wheel.transform.localRotation=Quaternion.Euler(0f,0f,90f);
      HBeam("CartHandle",hc+new Vector3(sd*0.7f,1.0f,1.5f*sz),hc+new Vector3(sd*0.7f,0.3f,2.7f*sz),0.09f,HWoodD,parent);
     }
     for(int i=0;i<3;i++) HSph("CartGoods",hc+new Vector3(0f,1.38f,-0.9f+i*0.9f),
         new Vector3(1.55f,0.6f,0.85f),Goods[(goodsOff+i)%Goods.Length],parent);
    }
   }
   // dumpster + bags on the far corner, bus stop on one edge sometimes
   var dp=P(-30.2f,26f);
   ContactShadow(parent,dp,3.6f);
   Box("Dumpster",dp+Vector3.up*0.85f,new Vector3(1.6f,1.5f,2.9f),HGreen,parent,true);
   Box("DumpsterLid",dp+Vector3.up*1.68f,new Vector3(1.7f,0.14f,3.0f),
       new Color(.16f,.36f,.24f),parent,false);
   DumpsterDetails(parent,dp);
   for(int i=0;i<3;i++){ var bp2=P(-29.2f,23.9f+i*0.95f);
    HSph("TrashBag",bp2+Vector3.up*0.42f,new Vector3(0.85f,0.8f,0.85f),HBlack,parent); }
   if(rng.NextDouble()<0.35){
    float bx=(float)(rng.NextDouble()-.5)*30f; var bs=new Vector3(bx,0f,sz*30.2f);
    foreach(float sd in new[]{-2.2f,2.2f})
     Box("BusPost",bs+new Vector3(sd,1.4f,0f),new Vector3(0.16f,2.8f,0.16f),HMetal,parent,false);
    Box("BusRoof",bs+Vector3.up*2.9f,new Vector3(5.4f,0.14f,1.9f),ShopSign[2],parent,false);
    Box("BusBench",bs+new Vector3(0f,0.55f,-sz*0.4f),new Vector3(4.4f,0.14f,0.55f),HWood,parent,false);
    Box("BusSign",bs+new Vector3(3.2f,2.5f,sz*0.6f),new Vector3(0.9f,1.1f,0.1f),ShopSign[2],parent,false);
   }
  }

  // District alley cross between the four buildings: clotheslines where the
  // district hangs laundry, crates/barrel, shrine lamp; new blocks get bins
  // and planters instead. Lines span the actual building gap.
  void DistrictAlley(Transform parent,System.Random rng,int district,float gapX,float gapZ,int clothOff){
   int lines=district==0?3:district==1?2:district==2?1:0;
   for(int i=0;i<lines;i++){
    float y=5.2f+i*2.6f, z=-14f+i*13f;
    HBeam("AlleyLine",new Vector3(-gapX/2f,y,z),new Vector3(gapX/2f,y-0.35f,z),0.045f,HBlack,parent);
    for(int cl=0;cl<3;cl++)
     Box("Laundry",new Vector3(-gapX/4f+cl*gapX/4f,y-0.62f,z),
         new Vector3(1.1f,1.15f,0.07f),Cloth[(clothOff+rng.Next(4))%Cloth.Length],parent,false);
   }
   for(int i=0;i<3;i++) Crate(parent,new Vector3((i-1)*1.15f,0.5f,gapZ/2f+2f),0.95f,HWood);
   HCyl("AlleyBarrel",new Vector3(gapX/2f-0.8f,0.6f,-5f),0.8f,0.6f,new Color(.28f,.42f,.58f),parent);
   HCyl("BarrelBand",new Vector3(gapX/2f-0.8f,0.95f,-5f),0.84f,0.07f,HMetal,parent);
   if(district==3) foreach(float px in new[]{-gapX/2f+0.9f,gapX/2f-0.9f}){
    Box("AlleyPlanter",new Vector3(px,0.4f,6f),new Vector3(1.4f,0.8f,1.4f),HStoneD,parent,true);
    HSph("AlleyShrub",new Vector3(px,1.15f,6f),new Vector3(1.25f,0.9f,1.25f),HLeaf,parent);
    HSph("AlleyShrub",new Vector3(px+0.35f,1.5f,6.2f),new Vector3(0.8f,0.65f,0.8f),HLeafL,parent);
   }
   HSph("AlleyLamp",new Vector3(0f,3.6f,0f),Vector3.one*0.5f,HLit,parent);
   HBeam("AlleyWire",new Vector3(-gapX/2f,4.6f,0f),new Vector3(gapX/2f,4.6f,0f),0.05f,HBlack,parent);
  }

  // Alley cross between the four buildings: clotheslines, crates, shrine lamp.
  void HeroAlley(Transform parent,System.Random rng){
   for(int i=0;i<3;i++){
    float y=5.2f+i*2.6f;
    HBeam("AlleyLine",new Vector3(-2.2f,y,-14f+i*13f),new Vector3(2.2f,y-0.35f,-14f+i*13f),
         0.045f,HBlack,parent);
    for(int cl=0;cl<3;cl++)
     Box("Laundry",new Vector3(-1.4f+cl*1.4f,y-0.62f,-14f+i*13f),
         new Vector3(1.1f,1.15f,0.07f),Cloth[rng.Next(Cloth.Length)],parent,false);
   }
   for(int i=0;i<3;i++) Crate(parent,new Vector3((i-1)*1.15f,0.5f,4.5f),0.95f,HWood);
   HCyl("AlleyBarrel",new Vector3(1.6f,0.6f,-5f),0.8f,0.6f,new Color(.28f,.42f,.58f),parent);
   HCyl("BarrelBand",new Vector3(1.6f,0.95f,-5f),0.84f,0.07f,HMetal,parent);
   HSph("AlleyLamp",new Vector3(0f,3.6f,0f),Vector3.one*0.5f,HLit,parent);
   HBeam("AlleyWire",new Vector3(-2.4f,4.6f,0f),new Vector3(2.4f,4.6f,0f),0.05f,HBlack,parent);
  }
 }
}
