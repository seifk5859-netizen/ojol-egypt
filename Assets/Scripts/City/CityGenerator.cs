
using System.Collections.Generic; using UnityEngine; using OjolEgypt.Systems; using OjolEgypt.UI;
namespace OjolEgypt.City {
 // Expanded procedural Egyptian city: 4 districts (shaabi / market / riverside / new),
 // market street with stalls, alleys, props, enterable place markers, chunked for culling.
 // Phase 6A art polish: two decorated faces per building (windows/shutters/balconies/
 // laundry/AC), parapet roofs with tanks/dishes/pigeon coops/solar panels, striped
 // awnings, fictional Arabic shop signage (TextMesh, 2 per block), street props
 // (utility poles+wires, gas cylinders, dumpsters, bus stops, palms), crosswalks,
 // and a full traffic-light grid traffic actually obeys (see TrafficLights below).
 // Performance: every colour comes from a small shared palette (no per-box random
 // colours -> no material explosion), static meshes are combined per chunk by
 // material and the source objects destroyed, roads combine into one root, and
 // traffic-light groups join the chunk list so ChunkCuller distance-culls them.
 // Hero quality generalized: every regular block in all four districts is
 // built by DistrictBlock (HeroDistrict.cs) from the hero building/face/shop
 // path at district detail, market-street corner buildings included; the old
 // plain-box Block/Building pass is gone. All four faces of every building
 // are dressed: the two alley/party-wall faces get HeroFaceAlley (shuttered
 // windows, AC, Juliet rails, laundry, soil pipes, back door, cables), so
 // no blank walls remain. CITY_STATS logs combined renderer
 // /vertex/material/sign counts and generation time after every build.
 // Phase 7A landmarks: mosque (dome+minaret) replacing one central-north block,
 // corniche + Nile along the north edge (promenade, railing, palms, bobbing
 // feluccas, far bank), a canal down the east edge with an arched road bridge
 // on the z=0 road and a footbridge over the canal mouth, and a richer market
 // (striped sloped awnings, lanterns, produce, handcarts, ahwa corner, shade
 // cloth, entrance arches). Landmarks are ordinary chunks in `chunks`, built
 // from the same shared palette and mesh-combined like every block; only the
 // feluccas stay dynamic (excluded in CombineChunk, bobbed by FeluccaRig).
 // Phase 17A hawari + close-up: alley gaps narrow to 3.2-5.0m with the
 // footprint growing to keep the street wall (HeroDistrict.Hawari dresses
 // the cross: paved floor/steps, entrance arches, cross-alley laundry,
 // wall-hugging crates/scooters/pots/gas/stoops/AC-drip buckets, hanging
 // blade signs, wall lamps, sagging cables); facade plaster gets 3 shared
 // variants per colour (offset/scale/brick-through flip, see FacadeMat) so
 // neighbouring buildings stop wearing the identical wall; rounded rolls
 // (scaled cylinders) soften plinth/balcony/sign/awning/kerb edges and
 // corner quoins become corner columns. All batch geometry in existing
 // palette colours; offsets: district dentils/sidewalk clutter trimmed.
 // Phase 19A close-up hand-finish: asphalt texture/wear at finer scale
 // (3.5m tile, small patches, hairline cracks; the phase-18 huge dark
 // slabs were geometry patches/wheel-tracks/centre diamond, all shrunk
 // and softened), deeper window reveals + lintels, AC fan discs, denser
 // balcony rails, finer awning stripes + segmented valances, shop glass
 // streaks/price cards, finer curb segments + stone kerb rolls, denser
 // sidewalk clutter with cardboard/bucket/bottle props. No new palette
 // colours (combined renderer/material count flat); offsets: corner
 // slab rolls hero-only, fewer turn guides/patch streaks/shop mullions.
 // Phase 20A flush paint: every road marking/patch/drain/manhole is now a
 // <=12mm skin whose underside sits on the asphalt top (NS 0.030 / EW
 // 0.032), not a 25-60mm slab floating over it -- the pale polygons with
 // lit side faces in the phase-19 shots. Layer order above asphalt:
 // shoulder band < kerb dust < tyre polish < patch seam < patch/crack <
 // paint. Corner hatching and the rotated centre diamond are gone.
 public partial class CityGenerator : MonoBehaviour {
  public int blocksX=8, blocksZ=8; public float blockSize=64f, roadWidth=14f; public int seed=1407;
  public List<Transform> chunks=new List<Transform>();
 // Phase 96 build counters: merged alley/market detail loses object names,
 // so tests read these instead of pretending screenshot-only proof is enough.
 public static int Phase96AlleyDetails, Phase96MarketDetails;
 public static int Phase99Ficus,Phase99Corniche,Phase99Market,Phase99Alley;
 public static int Phase100Tufts,Phase100MarketFloor,Phase100Alley;
 public static int Phase101Alley,Phase101Market,Phase101Corniche;
 public static int Phase102Alley,Phase102Market,Phase102Corniche;
 public static int Phase103Road,Phase103Walk;
 public static int Phase104Market,Phase104Corniche;
 public static int Phase105Plaster,Phase105Ground,Phase105Alley;
 public static int Phase106Market;
 public static int Phase107Corniche,Phase107Market,Phase107Alley;
 public static int Phase108Road,Phase108Median;
 public static int Phase109Road,Phase109Median,Phase109Corniche;
 public static int Phase110Road,Phase110Market,Phase110Corniche,Phase110Alley;
 public static int Phase111Median,Phase111Road,Phase111Market;
 public static int Phase112Glass,Phase112Road,Phase112Median,Phase112Market,Phase112Corniche;
 public static int Phase113Alley,Phase113Glass,Phase113Market,Phase113Road;
 public static int Phase114Road,Phase114Median,Phase114Alley;
 public static int Phase115Laundry,Phase115Lane;
 public static int Phase116Balcony,Phase116Corniche;
 public static int Phase117Alley,Phase117Road;
 public static int Phase118Alley,Phase118Market,Phase118Corniche;
 public static int Phase119Alley,Phase119Market,Phase119Corniche;
 public static int Phase120Alley,Phase120Market,Phase120Corniche;
 public static int Phase121Alley,Phase121Market,Phase121Corniche;
 public static int Phase122Alley,Phase122Market,Phase122Corniche;
 public static int Phase123Alley,Phase123Market,Phase123Corniche;
 public static int Phase124Alley,Phase124Market,Phase124Corniche;
 public static int Phase125Alley,Phase125Market,Phase125Corniche;
 public static int Phase126Alley,Phase126Market,Phase126Corniche;
 public static int Phase127Alley,Phase127Market,Phase127Corniche;
 public static int Phase128Alley,Phase128Market,Phase128Corniche;
 public static int Phase129Alley,Phase129Market,Phase129Corniche;
 public static int Phase130Alley,Phase130Market,Phase130Corniche;
 public static int Phase131Alley,Phase131Market,Phase131Corniche;
 public static int Phase132Alley,Phase132Market,Phase132Corniche;
 public static int Phase133Alley,Phase133Market,Phase133Corniche;
 public static int Phase134Alley,Phase134Market,Phase134Corniche;
 public static int Phase135Alley,Phase135Market,Phase135Corniche;
 public static int Phase136Alley,Phase136Market,Phase136Corniche;
 public static int Phase137Alley,Phase137Market,Phase137Corniche;
 public static int Phase138Alley,Phase138Market,Phase138Corniche;
 public static int Phase139Alley,Phase139Market,Phase139Corniche;
 public static int Phase140Alley,Phase140Market,Phase140Corniche;
 public static int Phase141Alley,Phase141Market,Phase141Corniche;
 public static int Phase142Alley,Phase142Market,Phase142Corniche;
 public static int Phase143Alley,Phase143Market,Phase143Corniche;
 public static int Phase144Alley,Phase144Market,Phase144Corniche;
 public static int Phase145Alley,Phase145Market,Phase145Corniche;
 public static int Phase146Alley,Phase146Market,Phase146Corniche;
 public static int Phase147Alley,Phase147Market,Phase147Corniche;
 public static int Phase148Alley,Phase148Market,Phase148Corniche;
 public static int Phase149Alley,Phase149Market,Phase149Corniche;
 public static int Phase150Alley,Phase150Market,Phase150Corniche;
 public static int Phase151Alley,Phase151Market,Phase151Corniche;
 public static int Phase152Alley,Phase152Market,Phase152Corniche;
 public static int Phase153Alley,Phase153Market,Phase153Corniche;
 public static int Phase154Alley,Phase154Market,Phase154Corniche;
 public static int Phase155Alley,Phase155Market,Phase155Corniche;
 public static int Phase156Alley,Phase156Market,Phase156Corniche;
 public static int Phase157Alley,Phase157Market,Phase157Corniche;
 public static int Phase158Alley,Phase158Market,Phase158Corniche;
 public static int Phase159Alley,Phase159Market,Phase159Corniche;
 public static int Phase160Alley,Phase160Market,Phase160Corniche;
 public static int Phase161Alley,Phase161Market,Phase161Corniche;
 public static int Phase162Alley,Phase162Market,Phase162Corniche;
 public static int Phase163Alley,Phase163Market,Phase163Corniche;
 public static int Phase164Alley,Phase164Market,Phase164Corniche;
 public static int Phase165Alley,Phase165Market,Phase165Corniche;
 public static int Phase166Alley,Phase166Market,Phase166Corniche;
 public static int Phase167Alley,Phase167Market,Phase167Corniche;
 public static int Phase168Alley,Phase168Market,Phase168Corniche;
 public static int Phase169Alley,Phase169Market,Phase169Corniche;
 public static int Phase170Alley,Phase170Market,Phase170Corniche;
 public static int Phase171Alley,Phase171Market,Phase171Corniche;
 public static int Phase172Alley,Phase172Market,Phase172Corniche;
 public static int Phase173Alley,Phase173Market,Phase173Corniche;
 public static int Phase174Alley,Phase174Market,Phase174Corniche;
 public static int Phase175Alley,Phase175Market,Phase175Corniche;
 public static int Phase176Alley,Phase176Market,Phase176Corniche;
 public static int Phase177Alley,Phase177Market,Phase177Corniche;
 public static int Phase178Alley,Phase178Market,Phase178Corniche;
 public static int Phase179Alley,Phase179Market,Phase179Corniche;
 public static int Phase180Alley,Phase180Market,Phase180Corniche;
 public static int Phase181Alley,Phase181Market,Phase181Corniche;
 public static int Phase182Alley,Phase182Market,Phase182Corniche;
 public static int Phase183Alley,Phase183Market,Phase183Corniche;
 public static int Phase184Alley,Phase184Market,Phase184Corniche;
 public static int Phase185Alley,Phase185Market,Phase185Corniche;
 public static int Phase186Alley,Phase186Market,Phase186Corniche;
 public static int Phase187Alley,Phase187Market,Phase187Corniche;
 public static int Phase188Alley,Phase188Market,Phase188Corniche;
 public static int Phase189Alley,Phase189Market,Phase189Corniche;
 public static int Phase190Alley,Phase190Market,Phase190Corniche;
 public static int Phase191Alley,Phase191Market,Phase191Corniche;
 public static int Phase192Alley,Phase192Market,Phase192Corniche;
 public static int Phase193Alley,Phase193Market,Phase193Corniche;
 public static int Phase201Landmarks; // p201 landmark hero pass counter
 public static int Phase220Market,Phase220Corniche,Phase220Trees; // p220 ugly fix: boards/paving/trees
 public static int Phase241Market,Phase241Corniche,Phase242Market,Phase242Corniche; // p241 market beige board/orange awning + sail
 public static int Phase243Facades;
 public static int Phase247Market,Phase247Corniche,Phase248Market; // p247 overhead declutter + calmer corniche/Nile // p243 ready-building party faces dressed (blank facades above market / plain green wall)
  static readonly Dictionary<Color,Material> Mats=new Dictionary<Color,Material>();
  static Material Mat(Color c){ if(!Mats.TryGetValue(c,out var m)){
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard")); m.color=c;
    // Egyptian matte plaster/brick by default; glass colours get a reflective
    // finish and lit windows a warm emission so dusk streets glow.
    bool glass=c==new Color(.12f,.16f,.22f)||c==new Color(.16f,.22f,.28f)||
               c==new Color(.20f,.30f,.34f)||c==new Color(.13f,.20f,.27f)||c==new Color(.25f,.38f,.45f);
    bool lit=c==new Color(.98f,.78f,.42f)||c==ShopGlowC||c==new Color(1f,.8f,.15f);
    bool water=c==WaterC||c==WaterL||c==new Color(.01f,.10f,.13f)||c==new Color(.018f,.135f,.155f)||c==new Color(.03f,.17f,.18f); // p78 deeper grey-green bands, p77 read flat cyan
    // Phase 32: built-in RP reads _Glossiness (not _Smoothness) -- set both
    // everywhere or the finish silently stays at the shader default.
    if(m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness",glass?0.92f:water?0.22f:0.16f); // p36 water: sky reflection washed the Nile pale
    if(m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness",glass?0.92f:water?0.22f:0.16f);
    if(m.HasProperty("_Metallic")) m.SetFloat("_Metallic",glass?0.75f:0f);
    if(glass){ // sky-gradient sheen texture + boosted tint: metallic env
     // reflection gives the fresnel-ish edge glow flat dark glass lacked;
     // per-colour U offset so the five glass tones don't share one sheen.
     Color gc=c*1.5f; m.color=gc;
     if(m.HasProperty("_BaseColor")) m.SetColor("_BaseColor",gc);
     if(m.HasProperty("_Color")) m.SetColor("_Color",gc);
     SetTex(m,11,1f,1f,Mathf.Abs(c.r*7f+c.g*13f+c.b*29f)%1f);
     m.EnableKeyword("_EMISSION"); // faint interior glow: glass never
     m.SetColor("_EmissionColor",c*0.07f); } // reads pitch-black at night
    else if(water){ SetTex(m,13,42f,42f); // p78 finer ripple repeat, 24 stretched over 78m read flat
     // grazing-angle sky fresnel washed the Nile near-white in p36 shots
     if(m.HasProperty("_EnvMapIntensity")) m.SetFloat("_EnvMapIntensity",0.25f);
     if(m.HasProperty("_EnvironmentReflectionIntensity")) m.SetFloat("_EnvironmentReflectionIntensity",0.25f); }
    // Phase 15A dusk readability (lighting itself lives outside City/): lit
    // windows/lamps emit harder, shop interiors glow warm, place markers read.
    if(lit){ m.EnableKeyword("_EMISSION");
     float e=c==ShopGlowC?0.75f:c==new Color(1f,.8f,.15f)?0.7f:1.15f;
     m.SetColor("_EmissionColor",c*e);
     if(c!=new Color(1f,.8f,.15f)) SetTex(m,12,1f,1f); } // blinds/panes (not the place marker)
    else if(!glass&&!water) ApplySurfaceTex(m,c);
    Mats[c]=m; } return m; }
  // Phase 15A procedural surface textures: ONE shared 256px texture per
  // surface kind (plaster / brick-under-plaster / brick / concrete / asphalt
  // / leaf mottle / wood planks / canvas weave / stone block / dirt), tinted
  // by the quantized palette colour and applied IN PLACE to the shared colour
  // material, so combined-renderer/material counts do not grow (roads get two
  // dedicated asphalt materials, shop glow one). Cube/sphere/cylinder/frond
  // meshes all carry UVs now. Texture values average ~0.95-0.98 so dusk does
  // not get darker; the variation is what breaks the flat-colour read.
  // Facade bodies: cube side UVs run 0..1 over the whole wall, so plaster is
  // authored at wall scale (grain, streaks, patches, foot grime, faint brick
  // courses showing through on warm shaabi brick). Other surfaces tile.
  static readonly Color ShopGlowC=new Color(.72f,.50f,.27f); // p76 deeper amber, p75 night shopfront blew white-yellow
  static readonly Dictionary<int,Texture2D> TexCache=new Dictionary<int,Texture2D>();
  public static long SurfaceTextureBytes; // p208 compressed albedo total
  static float TexHash(int x,int y,int seed){ unchecked{
    int h=x*374761393+y*668265263+seed*974634711; h=(h^(h>>13))*1274126177;
    return ((h^(h>>16))&0xffff)/65535f; } }
  static float TexNoise(float x,float y,int cell,int seed){ // tileable value noise, 256-space
    int period=256/cell; float gx=x/cell, gy=y/cell;
    int x0=Mathf.FloorToInt(gx), y0=Mathf.FloorToInt(gy);
    float fx=gx-x0, fy=gy-y0; fx=fx*fx*(3f-2f*fx); fy=fy*fy*(3f-2f*fy);
    float a=TexHash(x0%period,y0%period,seed), b=TexHash((x0+1)%period,y0%period,seed);
    float c=TexHash(x0%period,(y0+1)%period,seed), d=TexHash((x0+1)%period,(y0+1)%period,seed);
    return Mathf.Lerp(Mathf.Lerp(a,b,fx),Mathf.Lerp(c,d,fx),fy); }
  // Phase 32: every kind also authors a height field from the SAME pattern
  // data (mortar/joints/gaps recessed, aggregate/patches raised) and bakes
  // a 256px tangent-space normal map from it -- one shared bump texture per
  // kind, applied to the same shared materials, so renderer/material counts
  // are unchanged and chunk combining is untouched. Plaster/brick-through/
  // asphalt albedo goes 512px (the surfaces that fill the screen); pattern
  // math stays in 256-space (u,v) so feature scale is identical, only the
  // grain/micro detail gets finer. New kinds: 10 brushed metal, 11 glass
  // sky-gradient, 12 lit-window blinds, 13 water ripple. Mean luminance is
  // normalized per kind after authoring, so richer contrast cannot darken
  // the night read.
  static readonly Dictionary<int,Texture2D> NormCache=new Dictionary<int,Texture2D>();
  static readonly float[] KindSmooth={0.18f,0.18f,0.14f,0.30f,0.24f,0.08f,0.34f, // p194 sheen // p60 asphalt sheen down again (grazing tile grid)
    0.08f,0.16f,0.05f,0.55f,0.92f,0.40f,0.46f}; // p78 water gloss up for sparkle (env intensity capped in Mat)
  static readonly float[] KindBump={0.62f,0.52f,0.80f,0.58f,0.30f,1.2f,1.0f, // p194 relief reads in sun // p105 plaster/concrete relief calmed // p93 exposed-brick bump halved again: p92 alley courses embossed/orange // p60 asphalt bump halved: bump edge = tile seam line
    0.55f,1.1f,1.0f,0.5f,0f,0f,1.1f};
  static Texture2D SurfaceTex(int kind){
   if(TexCache.TryGetValue(kind,out var cached)) return cached;
   int S=(kind<=5||kind==8||kind==13)?512:256, seed= // p198 foliage 512 // p194 hero surfaces 512
   1407+kind*131;
   float k=S/256f;
   var tex=new Texture2D(S,S,TextureFormat.RGB24,true);
   // Repeat even for plaster (phase 17A): facade variants offset/scale U
   // per building; V stays 0..1 so foot grime/parapet lines never tile.
   tex.wrapMode=TextureWrapMode.Repeat;
   tex.filterMode=FilterMode.Bilinear; tex.anisoLevel=8; // p194 grazing-angle detail
   var rng=new System.Random(seed); var px=new Color[S*S];
   var ht=new float[S*S];
   var streak=new float[256];
   for(int x=0;x<256;x++) streak[x]=rng.NextDouble()<0.08?0.13f:0f;
   for(int i=1;i<256;i++) streak[i]=Mathf.Max(streak[i],streak[i-1]*0.82f);
   for(int i=0;i<256;i++) streak[i]=Mathf.Max(streak[i],streak[(i-1+256)%256]*0.82f); // wrap seam
   for(int y=0;y<S;y++) for(int x=0;x<S;x++){
    float u=x/k, w=y/k;                 // pattern space, always 256
    float v=y/(float)S;                 // 0 = foot of wall (plaster kinds)
    float blotch=TexNoise(u,w,32,seed)-0.5f, fine=TexNoise(u,w,8,seed+7)-0.5f;
    float micro=TexNoise(u,w,4,seed+21)-0.5f;
    float grain=((float)rng.NextDouble()-0.5f)*0.05f;
    float n=0.98f+blotch*0.19f+fine*0.10f+micro*0.05f+grain, tr=1f, tg=1f, tb=1f;
    float hh=blotch*0.35f+fine*0.30f+micro*0.35f+grain*1.4f;
    int row=(int)(w/16f); bool mortar=w%16f<2f||(u+(row%2)*21f)%42f<2f;
    switch(kind){
     case 0: case 1: // plaster / brick showing through plaster
      // p105: p104 shaabi walls read as coarse sandpaper/brick courses at
      // gameplay distance -- keep large dust blotches, cut fine/micro/grain
      // and bump so plaster is a surface, not noise. Mean renormalized below.
      n=0.98f+blotch*0.20f+fine*0.10f+micro*0.045f+grain*0.7f; // p194 plaster life
      hh=blotch*0.42f+fine*0.30f+micro*0.24f+grain*0.7f;
      if(kind==1){ float brickVar=(TexHash((int)((u+(row%2)*21f)/42f),row,seed+3)-0.5f)*0.09f;
       float show=Mathf.Clamp01((TexNoise(u,w,64,seed+11)-0.40f)*2.2f);
       n+=show*(brickVar-(mortar?0.11f:0f)); tr=1f+show*0.010f; tb=1f-show*0.025f;
       hh+=show*(mortar?-0.28f:0.09f+brickVar*0.6f); }
      // warm dust wash: sun-bleached top, sandy foot (phase 16 saturation)
      tr+=0.005f; tb-=0.015f+v*0.01f; // p95 plaster dust wash calmed: p94 alley glowed orange
      n-=streak[(int)u%256]*(0.35f+0.65f*(1f-v)); // rain streaks
      hh-=streak[(int)u%256]*0.5f;
      n-=Mathf.Max(0f,0.17f-v)*1.7f;                // foot grime, deeper/wider
      n-=Mathf.Max(0f,v-0.93f)*0.8f;                // parapet shadow line
      if(w%43f<1f){ n-=0.03f; hh-=0.12f; }          // faint floor shadow lines
      break;
     case 2: // exposed brick (planters, patches, bands)
      float bv=(TexHash((int)((u+(row%2)*21f)/42f),row,seed+3)-0.5f);
      n=0.99f+bv*0.11f+fine*0.06f+micro*0.03f+grain-(mortar?0.15f:0f); // p93 paler/desaturated brick: p92 alley read orange cardboard
      tr=0.995f+bv*0.015f; tg=1.0f; tb=0.975f-bv*0.01f;
      hh=mortar?-0.45f:0.16f+bv*0.32f+fine*0.2f; break;
     case 3: // concrete / pavement tiles / painted curb
      // p196 BIG LEAP 2: market/corniche/sidewalk foregrounds were wide
      // pale slabs -- tiles halve (64->32 pattern px), each tile gets its
      // own hash tone + warm/cool cast, joints darken. Mean renormalized
      // below so night does not sink.
      int tx3=(int)(u/32f), tz3=(int)(w/32f);
      float tile=(TexHash(tx3,tz3,seed+51)-0.5f)*0.15f
                +(((tx3+tz3)%2==0)?0.014f:-0.014f);
      float tileHue=TexHash(tx3,tz3,seed+53)-0.5f;
      bool joint=u%32f<2f||w%32f<2f;
      // p105: p104 market/corniche foreground was speckled sandpaper --
      // pitting is now sparse/shallow and high-frequency terms are cut;
      // blotch + joints still carry worn concrete at world scale.
      n=0.97f+tile+blotch*0.26f+fine*0.13f+micro*0.06f+grain*0.9f-(joint?0.13f:0f); // p196 paving v2: joints softened (v1 read bathroom grid)
      if(rng.NextDouble()<0.030) n-=0.075f;
      tr=1.025f+tileHue*0.05f; tb=0.945f-tileHue*0.06f; // p196 per-tile warm/cool stone
      hh=joint?-0.70f:tile*2.2f+fine*0.45f+micro*0.45f; break; // p196 joint relief
     case 4: // asphalt aggregate + sandy dust settled in the blotches
      // p60: tile is 7m now (RoadMat repeat halved) so the repeat grid
      // falls outside gameplay read; a big soft octave (cell 64, ~1.75m
      // features) carries the worn variation instead of the 3.5m tile
      // rhythm, and every contrast term is roughly halved vs p59, whose
      // closeup/hud shots read as a dark tile grid, not a road.
      float big=TexNoise(u,w,64,seed+41)-0.5f; // cell must divide 256 to tile
      float clus=TexNoise(u,w,16,seed+43)-0.5f; // p103 aggregate clusters ~0.3m
      // p103: p60-p97 halved every term until foreground asphalt was one
      // flat grey slab in p102 shots; contrast back up (mean renormalized
      // below, tile seamless) at a finer 4.7m repeat in RoadMat.
      n=0.96f+big*0.14f+clus*0.13f+blotch*0.07f+fine*0.14f+micro*0.07f+grain*1.1f; // p196 asphalt aggregate
      float sp=(float)rng.NextDouble();
      if(sp<0.12f) n+=0.14f; else if(sp<0.24f) n-=0.16f; // aggregate flecks, no height step
      float dust=Mathf.Clamp01(big*2.2f+blotch*1.2f); // pale dust patches
      tr=1f+dust*0.11f; tg=1f+dust*0.05f; tb=1f-dust*0.07f;
      // p60 seamless height: ONLY tileable noise (fine/micro wrap);
      // the old hh carried per-pixel grain + speckle steps, whose tile
      // edge discontinuity baked a dark bump seam every repeat.
      hh=fine*0.26f+micro*0.30f; break; // p194
     case 5: // foliage two-tone: deep blue-green shade clusters, warm
      // yellow-green sun flecks on top -- discs read volumetric, not flat
      float clump=TexNoise(u,w,14,seed+5), leaf=TexNoise(u,w,5,seed+9);
      n=0.38f+clump*0.56f+leaf*0.36f; // p198 leaf-cluster depth, less broccoli
      float lf=(float)rng.NextDouble();
      if(lf<0.16f) n-=0.16f; else if(lf>0.86f) n+=0.10f; // p198 shade/sun flecks
      float sun=Mathf.Clamp01((n-0.78f)*2.2f), shade=Mathf.Clamp01((0.62f-n)*1.8f);
      tr=0.96f+sun*0.16f-shade*0.04f; tg=0.99f+sun*0.04f; tb=0.90f+shade*0.10f-sun*0.04f; // p77 less yellow sun fleck
      hh=(clump-0.5f)*1.1f+(leaf-0.5f)*0.8f; break;
     case 6: // wood planks (crates, stalls, shutters, benches)
      int prow=(int)(w/32f);
      bool gap=w%32f<2f, pend=(u+(prow%2)*42f)%85f<2f;
      float ridge=Mathf.Sin(w*1.7f+TexNoise(u,w,64,seed+13)*9f);
      n=0.97f+fine*0.06f+grain*0.6f+ridge*0.018f-(gap?0.16f:0f)-(pend?0.08f:0f); // p39 calmer wood: facades read as vertical planks
      tr=1.03f; tb=0.93f;
      hh=gap?-0.8f:pend?-0.45f:ridge*0.22f+fine*0.3f; break;
     case 7: // canvas weave (awnings, signs, laundry, goods, posters)
      n=0.98f+blotch*0.09f+fine*0.06f+((x+y)%2)*0.035f-((u%4f<1f)?0.025f:0f);
      tr=1.01f; tb=0.97f;
      hh=((x+y)%2)*0.3f-0.15f+fine*0.2f; break;
     case 8: // stone block (plinths, mosque, corniche)
      int srow=(int)(w/32f); bool sj=w%32f<2f||(u+(srow%2)*42f)%85f<2f;
      float sv=(TexHash((int)((u+(srow%2)*42f)/85f),srow,seed+3)-0.5f);
      n=0.97f+sv*0.15f+fine*0.07f+micro*0.04f+grain-(sj?0.23f:0f);
      tr=1.02f; tb=0.95f;
      hh=sj?-0.75f:sv*0.6f+fine*0.35f; break;
     case 10: // brushed/scratched metal + settled dust (AC, rails, tanks)
      float brush=Mathf.Sin(w*6.3f+TexNoise(u,w,32,seed+17)*4f)*0.018f;
      n=0.97f+blotch*0.07f+brush+grain*0.7f;
      if(rng.NextDouble()<0.012) n+=0.10f;          // bright scratch flecks
      float mdust=Mathf.Clamp01(blotch*2f);
      tr=1f+mdust*0.05f; tb=1f-mdust*0.04f;
      hh=brush*3f+micro*0.25f; break;
     case 11: // glass: bright sky at top, dark interior below, one diagonal
      // sheen band + faint vertical dust streaks (multiplier on tint)
      float sheen=Mathf.Clamp01(1f-Mathf.Abs((u*0.55f+w*0.85f)%256f-120f)/46f);
      n=0.42f+v*0.62f+sheen*sheen*0.38f-streak[(int)u%256]*0.35f+fine*0.03f;
      tr=0.94f; tg=1.0f; tb=1.10f; hh=0f; break;    // cool sky cast
     case 12: // lit window: 2x2 panes at different warmth, blind slats over
      // the top half, curtain edge -- shared, but structured, not a flat slab
      int pane=((int)(u/128f))+((int)(w/128f))*2;
      float pw=new[]{1.0f,0.82f,0.92f,0.70f}[pane];
      n=pw+fine*0.04f;
      if(v>0.52f&&w%9f<3f) n*=0.72f;                // blind slats
      if(u%128f<10f||u%128f>118f||w%128f<8f) n*=0.55f; // frame/curtain edge
      tr=1.02f; tb=0.88f; hh=0f; break;
     case 13: // water: two ripple octaves + sun-fleck sparkle (p78:
      // albedo barely moved and the Nile read as one flat cyan sheet)
      float rip=TexNoise(u,w,18,seed+5)*0.55f+TexNoise(u,w,7,seed+9)*0.30f
               +TexNoise(u,w,3,seed+13)*0.15f;
      n=0.66f+rip*0.52f; tr=0.82f; tg=1.02f; tb=1.06f; // p198 teal Nile (tint was commented out)
      if(rip>0.70f) n+=0.34f; // p198 sun glitter crests
      hh=(rip-0.5f)*1.9f; break;
     default: // dirt / soil
      n=0.95f+blotch*0.18f+fine*0.12f+micro*0.06f+grain;
      if(rng.NextDouble()<0.05){ n+=0.15f; hh+=0.5f; }
      tr=1.03f; tb=0.92f; hh+=fine*0.6f+micro*0.5f; break;
    }
    n=Mathf.Clamp(n,0.30f,1f);
    px[y*S+x]=new Color(Mathf.Clamp01(n*tr),Mathf.Clamp01(n*tg),Mathf.Clamp01(n*tb));
    ht[y*S+x]=hh;
   }
   if(kind<=1) for(int p=0;p<16;p++){ // p105 fewer/softer repaired-plaster patches (p104 rectangles read as decals), soft value steps
    int pw=(int)((10+rng.Next(30))*k),ph=(int)((8+rng.Next(20))*k),px0=rng.Next(S),
        py0=p<6?rng.Next(S/4):rng.Next(S-ph); // first few: damp patches at the foot
    float f=(p<5?0.90f:0.94f)+(float)rng.NextDouble()*0.08f;
    bool brick=rng.NextDouble()<0.20f;
    for(int y=py0;y<py0+ph;y++) for(int x=0;x<pw;x++){ // x wraps (U offset seam)
     int i=y*S+(px0+x)%S; var c0=px[i];
     bool edge=x<2||y<py0+2||x>=pw-2||y>=py0+ph-2; // patch lip catches light
     float ff=edge?f*0.97f:f;
     px[i]=brick?new Color(c0.r*ff,c0.g*ff*0.92f,c0.b*ff*0.86f)
                    :new Color(c0.r*ff,c0.g*ff,c0.b*ff);
     ht[i]+=edge?-0.16f:0.10f; } }
   if(kind<=1) for(int p=0;p<7;p++){ // hairline plaster cracks
    float cx=rng.Next(S),cy=rng.Next(S),ang=(float)rng.NextDouble()*6.28f;
    for(int s2=0;s2<36;s2++){
     ang+=(float)(rng.NextDouble()-0.5)*0.5f;
     cx+=Mathf.Cos(ang)*1.5f*k; cy+=Mathf.Sin(ang)*1.5f*k;
     int ix=((Mathf.RoundToInt(cx)%S)+S)%S, iy=Mathf.Clamp(Mathf.RoundToInt(cy),0,S-1);
     int i=iy*S+ix; var c0=px[i];
     px[i]=new Color(c0.r*0.88f,c0.g*0.88f,c0.b*0.88f); ht[i]-=0.5f; } }
   if(kind==4){ // phase33: repair wear as soft irregular feathered blobs.
    // The old 14 hard rectangles with dark tar edges repeated every 3.5m
    // tile and read as paving-slab seams across the whole carriageway.
    for(int p=0;p<9;p++){
     int pw=(int)((30+rng.Next(52))*k),ph=(int)((22+rng.Next(40))*k),
         px0=rng.Next(S),py0=rng.Next(S);
     float f=0.968f+(float)rng.NextDouble()*0.045f; // p103 repair blobs read again
     for(int y=0;y<ph;y++) for(int x=0;x<pw;x++){
      float ex=(x/(float)pw-0.5f)*2f, ey=(y/(float)ph-0.5f)*2f;
      float d=ex*ex+ey*ey+ (TexNoise((px0+x)/k,(py0+y)/k,24,seed+31+p)-0.5f)*0.55f;
      float m=Mathf.Clamp01((1f-d)*2.2f); m=m*m*(3f-2f*m); // feathered edge
      if(m<=0f) continue;
      int i=((py0+y)%S)*S+(px0+x)%S; var c0=px[i];
      float ff=Mathf.Lerp(1f,f,m);
      px[i]=new Color(c0.r*ff,c0.g*ff,c0.b*ff);
      ht[i]+=0.10f*m; } }
    for(int p=0;p<9;p++){ // wandering crack, 1px hairline (19A: was 2px
     float cx=rng.Next(S),cy=rng.Next(S),ang=(float)rng.NextDouble()*6.28f;
     for(int s2=0;s2<42;s2++){ // ~0.9m long at the 3.5m tile, not 3m)
      ang+=(float)(rng.NextDouble()-0.5)*0.55f;
      cx+=Mathf.Cos(ang)*1.6f*k; cy+=Mathf.Sin(ang)*1.6f*k;
      int i=((Mathf.RoundToInt(cy)%S)+S)%S*S+((Mathf.RoundToInt(cx)%S)+S)%S;
      var c0=px[i]; px[i]=new Color(c0.r*0.90f,c0.g*0.90f,c0.b*0.90f); // p103 hairline visible, not slash
      ht[i]-=0.15f; } }
   }
   // Normalize mean luminance to the pre-phase-32 level per kind: contrast
   // goes up, average (and therefore night readability) does not move.
   float target=new[]{0.95f,0.94f,0.93f,0.95f,0.94f,0.80f,0.94f,0.97f,0.95f,
     0.93f,0.96f,0f,0f,0.95f}[kind];
   if(target>0f){ double sum=0; foreach(var c0 in px) sum+=(c0.r+c0.g+c0.b)/3.0;
    float f=(float)(target/(sum/px.Length));
    for(int i=0;i<px.Length;i++){ var c0=px[i];
     px[i]=new Color(Mathf.Clamp01(c0.r*f),Mathf.Clamp01(c0.g*f),Mathf.Clamp01(c0.b*f)); } }
   tex.SetPixels(px); tex.Apply(true,false);
   // Phase 208: GPU-compress the procedural albedo (ETC2/ASTC on
   // Android, DXT in editor): ~6x less texture memory/bandwidth for
   // noise-style surfaces; normal maps stay uncompressed (artifacts
   // there read as wrong lighting). Then drop the CPU copy.
   tex.Compress(true); tex.Apply(false,true);
   SurfaceTextureBytes+=UnityEngine.Profiling.Profiler
     .GetRuntimeMemorySizeLong(tex);
   TexCache[kind]=tex;
   if(KindBump[kind]>0f) NormCache[kind]=BakeNormal(ht,S,kind);
   return tex; }
  // Sobel height->normal at 256px regardless of albedo size (bump detail
  // past that aliases on mobile anyway). X wraps (facade U offsets, tiling
  // kinds); Y wraps except plaster, whose V is the wall height.
  static Texture2D BakeNormal(float[] ht,int S,int kind){
   int N=S, stride=1; // p194 normals at albedo res (512 hero kinds)
   var tex=new Texture2D(N,N,TextureFormat.RGB24,true,true); // linear
   tex.wrapMode=TextureWrapMode.Repeat; tex.filterMode=FilterMode.Bilinear;
   tex.anisoLevel=8;
   var px=new Color[N*N];
   float H(int x,int y){ x=((x%N)+N)%N;
    y=kind<=1?Mathf.Clamp(y,0,N-1):((y%N)+N)%N;
    return ht[(y*stride)*S+x*stride]; }
   float str=kind==5?1.6f:kind==13?2.2f:2.6f;
   for(int y=0;y<N;y++) for(int x=0;x<N;x++){
    float dx=(H(x+1,y-1)+2f*H(x+1,y)+H(x+1,y+1))
            -(H(x-1,y-1)+2f*H(x-1,y)+H(x-1,y+1));
    float dy=(H(x-1,y+1)+2f*H(x,y+1)+H(x+1,y+1))
            -(H(x-1,y-1)+2f*H(x,y-1)+H(x+1,y-1));
    var nrm=new Vector3(-dx*str,-dy*str,4f).normalized;
    px[y*N+x]=new Color(nrm.x*0.5f+0.5f,nrm.y*0.5f+0.5f,nrm.z*0.5f+0.5f); }
   tex.SetPixels(px); tex.Apply(true,true); return tex; }
  static void SetTex(Material m,int kind,float rx,float ry,float ox=0f,float oy=0f){
   var t=SurfaceTex(kind);
   var scale=new Vector2(rx,ry); var off=new Vector2(ox,oy);
   if(m.HasProperty("_BaseMap")){ m.SetTexture("_BaseMap",t);
    m.SetTextureScale("_BaseMap",scale); m.SetTextureOffset("_BaseMap",off); }
   if(m.HasProperty("_MainTex")){ m.SetTexture("_MainTex",t);
    m.SetTextureScale("_MainTex",scale); m.SetTextureOffset("_MainTex",off); }
   // Phase 32 bump from the same height field; identical ST so albedo
   // features and their relief stay registered under facade variants.
   if(NormCache.TryGetValue(kind,out var nrm)&&m.HasProperty("_BumpMap")){
    m.SetTexture("_BumpMap",nrm);
    m.SetTextureScale("_BumpMap",scale); m.SetTextureOffset("_BumpMap",off);
    if(m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale",KindBump[kind]);
    m.EnableKeyword("_NORMALMAP"); }
   if(kind==12&&m.HasProperty("_EmissionMap")){ // lit panes emit unevenly
    m.SetTexture("_EmissionMap",t);
    m.SetTextureScale("_EmissionMap",scale);
    m.SetTextureOffset("_EmissionMap",off); }
   float sm=KindSmooth[kind];
   if(m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness",sm);
   if(m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness",sm);
   if(kind==10&&m.HasProperty("_Metallic")) m.SetFloat("_Metallic",0.75f); }
  static void SetFinish(Material m,float smooth,float metallic){
   if(m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness",smooth);
   if(m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness",smooth);
   if(m.HasProperty("_Metallic")) m.SetFloat("_Metallic",metallic); }
  static bool InPal(Color c,Color[] pal){ foreach(var p in pal) if(c==p) return true; return false; }
  // Which shared surface (if any) a palette colour wears. Exact-colour sets
  // first, then a warmth heuristic so ad-hoc shaabi browns (pilasters,
  // setbacks) get plaster too. Unknown colours stay flat by design.
  static void ApplySurfaceTex(Material m,Color c){
   if(c==HLeaf||c==HLeafL||c==HLeafD||InPal(c,PalmLeaf)||c==Reed||c==Field||c==FieldD||
      c==new Color(.28f,.55f,.28f)){ SetTex(m,5,6f,4f); return; }
   if(c==HBrick||c==HBrickD){ SetTex(m,2,2f,2f); return; }
   if(c==HWood||c==HWoodD||c==Wood||c==WoodD||InPal(c,Shutter)||
      c==new Color(.62f,.47f,.30f)||c==new Color(.4f,.3f,.2f)||
      c==new Color(.48f,.34f,.20f)||c==new Color(.6f,.45f,.3f)||
      c==new Color(.55f,.4f,.25f)){ SetTex(m,6,1f,1f); return; }
   if(c==HStone||c==HStoneD||c==Stone||c==StoneD||c==new Color(.72f,.66f,.56f)||
      c==new Color(.84f,.76f,.64f)){ SetTex(m,8,2f,2f); return; }
   if(c==new Color(.45f,.42f,.38f)){ SetTex(m,9,48f,48f); return; } // city ground
   if(c==HSoil){ SetTex(m,9,4f,4f); return; }
   if(c==HAsphalt||c==new Color(.20f,.20f,.21f)||c==new Color(.23f,.23f,.24f)||
      c==new Color(.155f,.155f,.165f)){
    SetTex(m,4,3f,3f); return; } // patches / landing road
   if(c==HPave||c==HPaveD||c==Paving||c==HWhite||c==Color.white||c==HBlack||
      c==new Color(.48f,.44f,.40f)||c==new Color(.85f,.85f,.85f)||
      c==new Color(.85f,.85f,.87f)||c==new Color(.55f,.57f,.60f)||
      c==new Color(.72f,.42f,.22f)){ SetTex(m,3,2f,2f); return; } // incl. rusty gas bottles
   // Phase 32 metal vs painted-metal vs gloss paint: bare metal is
   // reflective, painted metal (dumpsters, gas bottles, dome, rails)
   // keeps a satin clearcoat feel, shop signs are gloss paint on board
   // while cloth/canvas stays matte -- same textures, different finish.
   if(c==HMetal||c==HMetalL){ SetTex(m,10,2f,2f); return; }
   if(c==Gold){ SetTex(m,10,2f,2f); SetFinish(m,0.38f,1f); return; }
   if(c==HDump||c==HDumpD||c==HGas||c==DomeTeal||c==RailGreen){
    SetTex(m,10,2f,2f); SetFinish(m,0.45f,0.25f); return; }
   if(InPal(c,ShopSign)){ SetTex(m,7,2f,2f); SetFinish(m,0.38f,0.05f); return; }
   if(InPal(c,Cloth)||InPal(c,Goods)||c==Canvas||c==HTeal||
      c==HGreen||c==new Color(.78f,.68f,.50f)){ SetTex(m,7,2f,2f); return; }
   foreach(var row in DistrictPaint) if(InPal(c,row)){
    SetTex(m,7,2f,2f); SetFinish(m,0.32f,0.05f); return; }
   // p75 exact-colour surfaces that used to fall through flat:
   // alley drum painted metal, grain sacks canvas, corniche slabs concrete
   if(c==new Color(.32f,.43f,.50f)||c==new Color(.38f,.48f,.54f)){
    SetTex(m,10,2f,2f); SetFinish(m,0.45f,0.25f); return; }
   if(c==new Color(.68f,.60f,.47f)||c==new Color(.62f,.55f,.44f)){
    SetTex(m,7,2f,2f); return; }
   if(c==new Color(.58f,.49f,.37f)||c==new Color(.565f,.475f,.355f)||
      c==new Color(.50f,.46f,.41f)||c==new Color(.485f,.445f,.395f)){ // p78 tiles concrete tex; runner/border/grout flat vertex (budget)
    SetTex(m,3,1f,1f); return; }
   if(c==new Color(.29f,.34f,.20f)){ SetTex(m,5,3f,2f); return; } // p95 leaf clusters at readable scale: p94 bed flat pale slab (10x3 grain invisible)
   if(c==new Color(1.12f,1.08f,.98f)){ SetTex(m,7,3f,3f); return; } // p78 sail cloth weave, >1 albedo vs shade
   float warm=c.r-c.b;
   // p75 U-only repeat: alley house panels are 5.66m wide, brick courses
   // rendered giant at (1,1); V stays wall-height for foot grime.
   // p104: shaabi facade paint (warm ~0.25) fell under both thresholds and
   // rendered as flat peach cardboard in p103 alley/hud shots -- plaster
   // now starts at warm 0.20 for wall-bright colours.
   if(warm>0.34f&&c.r>0.45f&&c.g>0.33f){ Phase105Plaster++; SetTex(m,1,2f,1f); }
   else if(InPal(c,DistrictFacade[0])){ Phase105Plaster++; Phase113Alley++; SetTex(m,0,1.5f,1f); } // p113 cooler shaabi plaster // exact shaabi row only: broad heuristic unmerged dozens of baked props
  }
  // Phase 17A facade variation: 3 shared variants per body colour --
  // variant 0 as before, 1 offset+narrower plaster grain, 2 offset+wider
  // grain and (on warm walls) the other plaster kind, so a shaabi block
  // mixes brick-showing-through and plain plaster neighbours. Per chunk
  // this adds at most a couple of combined renderers (one body material
  // per building either way; variants only stop same-colour neighbours
  // merging). HeroBuilding picks the variant from its spec hash.
  static readonly Dictionary<Color,Material[]> facadeMats=
   new Dictionary<Color,Material[]>();
  static Material FacadeMat(Color c,int variant=0){
   variant=((variant%3)+3)%3;
   if(!facadeMats.TryGetValue(c,out var arr)){ arr=new Material[3]; facadeMats[c]=arr; }
   if(arr[variant]) return arr[variant];
   var m=new Material(Mat(c));
   int kind=c.r-c.b>0.34f?1:0;
   if(variant==2&&c.r-c.b>0.27f) kind=1-kind;
   SetTex(m,kind,variant==1?0.82f:variant==2?1.22f:1f,1f,
          variant==1?0.37f:variant==2?0.68f:0f);
   arr[variant]=m; return m; }
  // Phase 16: warmer + more saturated (Ojol Life reads sun-baked, not pastel
  // grey); riverside/new keep their identity but lose the cold cast.
  static readonly Color[][] DistrictFacade={
   new[]{new Color(.78f,.60f,.46f),new Color(.72f,.52f,.42f),new Color(.82f,.64f,.52f),new Color(.68f,.56f,.48f)}, // p211 shaabi warm brick/sand/rose only (sage/blue-grey diluted identity)
   new[]{new Color(.94f,.68f,.38f),new Color(.90f,.74f,.44f),new Color(.96f,.80f,.50f),new Color(.86f,.58f,.38f)}, // p211 market saturated ochre/amber/terracotta
   new[]{new Color(.55f,.84f,.64f),new Color(.40f,.78f,.62f),new Color(.68f,.88f,.60f),new Color(.42f,.80f,.78f)}, // p211 riverside mint/teal/aqua, clearly greenest
   new[]{new Color(.92f,.90f,.84f),new Color(.68f,.80f,.94f),new Color(.94f,.88f,.78f),new Color(.76f,.86f,.92f)}}; // p211 new pale cream/sky, coolest + cleanest
  // Muted Egyptian canvas palette for awnings/signs/umbrellas (sun-faded, no
  // saturated magenta/purple/primary red): brick red, faded teal, navy,
  // mustard, olive, dusty aqua, terracotta, deep green. Slot order is load-
  // bearing: DistrictSignIdx subsets pick district character from these.
  static readonly Color[] ShopSign={ new Color(.85f,.28f,.16f),new Color(.08f,.62f,.55f),
   new Color(.12f,.34f,.75f),new Color(.98f,.68f,.12f),new Color(.45f,.68f,.22f),
   new Color(.20f,.75f,.65f),new Color(.92f,.45f,.18f),new Color(.14f,.58f,.30f) }; // p61 saturated signs/awnings
  // Palm palette (quantized): two trunk browns, three frond greens (first two
  // match HLeaf/HLeafL so they share those materials), dry skirt, two date tones.
  static readonly Color PalmTrunkC=new Color(.47f,.36f,.24f), PalmCrownC=new Color(.36f,.28f,.18f),
   PalmDry=new Color(.52f,.48f,.26f), PalmDate=new Color(.70f,.45f,.20f), // p75 dates muted
   PalmDateD=new Color(.60f,.33f,.13f);
  static readonly Color[] PalmLeaf={ new Color(.145f,.32f,.145f),new Color(.25f,.40f,.17f),
   new Color(.28f,.38f,.19f) }; // p99 drier olive crown top
  // Quantized palettes: shared materials keep CombineChunk groups (draw calls) low.
  // Phase 14: laundry/goods desaturated to sun-faded Egyptian tones; the old
  // primary-colour squares read as toy blocks against the plaster facades.
  static readonly Color[] Cloth={ new Color(.78f,.36f,.32f),new Color(.45f,.58f,.72f),new Color(.89f,.75f,.38f),
   new Color(.44f,.69f,.43f),new Color(.94f,.91f,.84f),new Color(.80f,.62f,.66f),new Color(.58f,.54f,.68f),new Color(.86f,.58f,.32f) };
  static readonly Color[] Goods={ new Color(.82f,.33f,.20f),new Color(.89f,.58f,.20f),new Color(.42f,.66f,.31f),
   new Color(.89f,.75f,.36f),new Color(.60f,.40f,.24f),new Color(.85f,.72f,.50f) };
  static readonly Color[] Glass={ new Color(.27f,.37f,.45f),new Color(.33f,.43f,.50f),
   new Color(.98f,.78f,.42f),new Color(.36f,.46f,.50f) }; // p113 sky-reflecting city glass, p112 dark slabs; 3rd = lit
  static readonly Color[] Shutter={ new Color(.25f,.45f,.35f),new Color(.45f,.32f,.20f),new Color(.35f,.45f,.55f) };
  static int signTexts; // Arabic TextMesh signs created this Generate()
  static Font signFont; static bool signFontTried;
  static Font SignFont{ get{ if(!signFontTried){ signFontTried=true;
    signFont=Resources.Load<Font>("Fonts/OjolArabicUI-Bold")??Resources.Load<Font>("Fonts/NotoSansArabic-Bold"); }
   return signFont; } }
  public Transform player;
  Transform roadsRoot;
  // Source objects for the chunk being built go under one "Sources" child so
  // CombineChunk can destroy ~thousands of them with a single DestroyImmediate
  // (collider carriers are reparented out first). Only direct chunk children
  // are redirected; felucca/traffic/place subtrees keep their own parents.
  static Transform batchRoot,batchSources;
  // Non-collider detail in a batch is recorded, not rendered: a bare
  // GameObject carries the transform (callers may still rotate it) and
  // CombineChunk merges the record directly. Hundreds of thousands of
  // MeshFilter/Renderer pairs were the city-build bottleneck.
  struct BatchItem{ public Mesh mesh; public Material mat; public Transform t; }
  static readonly Dictionary<Transform,List<BatchItem>> batchItems=
   new Dictionary<Transform,List<BatchItem>>();
  static List<BatchItem> currentBatch;
  static void BeginBatch(Transform root){ batchRoot=root;
   var src=new GameObject("Sources"); src.transform.SetParent(root,false);
   batchSources=src.transform;
   currentBatch=new List<BatchItem>(); batchItems[root]=currentBatch; }
  static void EndBatch(){ batchRoot=null; batchSources=null; currentBatch=null; }
  static bool TryBatch(Transform parent,Mesh mesh,Color color,Vector3 pos,Vector3 scale,
                       out GameObject go)=>TryBatchMat(parent,mesh,Mat(color),pos,scale,out go);
  static bool TryBatchMat(Transform parent,Mesh mesh,Material mat,Vector3 pos,Vector3 scale,
                       out GameObject go){
   go=null;
   if(currentBatch==null||parent!=batchRoot) return false;
   go=new GameObject("Batch"); go.transform.SetParent(batchSources,false);
   go.transform.localPosition=pos; go.transform.localScale=scale;
   currentBatch.Add(new BatchItem{mesh=mesh,mat=mat,t=go.transform});
   return true;
  }
  static Transform BatchParent(Transform parent)=>
   parent!=null&&parent==batchRoot&&batchSources?batchSources:parent;
  void Start(){ Debug.Log("CITY start"); Generate(); Debug.Log("CITY done chunks="+chunks.Count); }
  public void Generate(){
   var genWatch=System.Diagnostics.Stopwatch.StartNew(); signTexts=0;
  Phase96AlleyDetails=0; Phase96MarketDetails=0;
  Phase99Ficus=0;Phase99Corniche=0;Phase99Market=0;Phase99Alley=0;
  Phase100Tufts=0;Phase100MarketFloor=0;Phase100Alley=0;
  Phase101Alley=0;Phase101Market=0;Phase101Corniche=0;
  Phase102Alley=0;Phase102Market=0;Phase102Corniche=0;
  Phase103Road=0;Phase103Walk=0;
  Phase104Market=0;Phase104Corniche=0;
  Phase105Plaster=0;Phase105Ground=0;Phase105Alley=0;Phase106Market=0;
  Phase107Corniche=0;Phase107Market=0;Phase107Alley=0;
  Phase108Road=0;Phase108Median=0;Phase109Road=0;Phase109Median=0;Phase109Corniche=0;
  Phase110Road=0;Phase110Market=0;Phase110Corniche=0;Phase110Alley=0;
  Phase111Median=0;Phase111Road=0;Phase111Market=0;
  Phase112Glass=0;Phase112Road=0;Phase112Median=0;Phase112Market=0;Phase112Corniche=0;
  Phase113Alley=0;Phase113Glass=0;Phase113Market=0;Phase113Road=0;
  Phase114Road=0;Phase114Median=0;Phase114Alley=0;
  Phase115Laundry=0;Phase115Lane=0;
  Phase116Balcony=0;Phase116Corniche=0;
  Phase117Alley=0;Phase117Road=0;
  Phase118Alley=0;Phase118Market=0;Phase118Corniche=0;
  Phase119Alley=0;Phase119Market=0;Phase119Corniche=0;
  Phase120Alley=0;Phase120Market=0;Phase120Corniche=0;
  Phase121Alley=0;Phase121Market=0;Phase121Corniche=0;
  Phase122Alley=0;Phase122Market=0;Phase122Corniche=0;
  Phase123Alley=0;Phase123Market=0;Phase123Corniche=0;
  Phase124Alley=0;Phase124Market=0;Phase124Corniche=0;
  Phase125Alley=0;Phase125Market=0;Phase125Corniche=0;
  Phase126Alley=0;Phase126Market=0;Phase126Corniche=0;
  Phase127Alley=0;Phase127Market=0;Phase127Corniche=0;
  Phase128Alley=0;Phase128Market=0;Phase128Corniche=0;
  Phase129Alley=0;Phase129Market=0;Phase129Corniche=0;
  Phase130Alley=0;Phase130Market=0;Phase130Corniche=0;
  Phase131Alley=0;Phase131Market=0;Phase131Corniche=0;
  Phase132Alley=0;Phase132Market=0;Phase132Corniche=0;
  Phase133Alley=0;Phase133Market=0;Phase133Corniche=0;
  Phase134Alley=0;Phase134Market=0;Phase134Corniche=0;
  Phase135Alley=0;Phase135Market=0;Phase135Corniche=0;
  Phase136Alley=0;Phase136Market=0;Phase136Corniche=0;
  Phase137Alley=0;Phase137Market=0;Phase137Corniche=0;
  Phase138Alley=0;Phase138Market=0;Phase138Corniche=0;
  Phase139Alley=0;Phase139Market=0;Phase139Corniche=0;
  Phase140Alley=0;Phase140Market=0;Phase140Corniche=0;
  Phase141Alley=0;Phase141Market=0;Phase141Corniche=0;
  Phase142Alley=0;Phase142Market=0;Phase142Corniche=0;
  Phase143Alley=0;Phase143Market=0;Phase143Corniche=0;
  Phase144Alley=0;Phase144Market=0;Phase144Corniche=0;
  Phase145Alley=0;Phase145Market=0;Phase145Corniche=0;
  Phase146Alley=0;Phase146Market=0;Phase146Corniche=0;
  Phase147Alley=0;Phase147Market=0;Phase147Corniche=0;
  Phase148Alley=0;Phase148Market=0;Phase148Corniche=0;
  Phase149Alley=0;Phase149Market=0;Phase149Corniche=0;
  Phase150Alley=0;Phase150Market=0;Phase150Corniche=0;
  Phase151Alley=0;Phase151Market=0;Phase151Corniche=0;
  Phase152Alley=0;Phase152Market=0;Phase152Corniche=0;
  Phase153Alley=0;Phase153Market=0;Phase153Corniche=0;
  Phase154Alley=0;Phase154Market=0;Phase154Corniche=0;
  Phase155Alley=0;Phase155Market=0;Phase155Corniche=0;
  Phase156Alley=0;Phase156Market=0;Phase156Corniche=0;
  Phase157Alley=0;Phase157Market=0;Phase157Corniche=0;
  Phase158Alley=0;Phase158Market=0;Phase158Corniche=0;
  Phase159Alley=0;Phase159Market=0;Phase159Corniche=0;
  Phase160Alley=0;Phase160Market=0;Phase160Corniche=0;
  Phase161Alley=0;Phase161Market=0;Phase161Corniche=0;
  Phase162Alley=0;Phase162Market=0;Phase162Corniche=0;
  Phase163Alley=0;Phase163Market=0;Phase163Corniche=0;
  Phase164Alley=0;Phase164Market=0;Phase164Corniche=0;
  Phase165Alley=0;Phase165Market=0;Phase165Corniche=0;
  Phase166Alley=0;Phase166Market=0;Phase166Corniche=0;
  Phase167Alley=0;Phase167Market=0;Phase167Corniche=0;
  Phase168Alley=0;Phase168Market=0;Phase168Corniche=0;
  Phase169Alley=0;Phase169Market=0;Phase169Corniche=0;
  Phase170Alley=0;Phase170Market=0;Phase170Corniche=0;
  Phase171Alley=0;Phase171Market=0;Phase171Corniche=0;
  Phase172Alley=0;Phase172Market=0;Phase172Corniche=0;
  Phase173Alley=0;Phase173Market=0;Phase173Corniche=0;
  Phase174Alley=0;Phase174Market=0;Phase174Corniche=0;
  Phase175Alley=0;Phase175Market=0;Phase175Corniche=0;
  Phase176Alley=0;Phase176Market=0;Phase176Corniche=0;
  Phase177Alley=0;Phase177Market=0;Phase177Corniche=0;
  Phase178Alley=0;Phase178Market=0;Phase178Corniche=0;
  Phase179Alley=0;Phase179Market=0;Phase179Corniche=0;
  Phase180Alley=0;Phase180Market=0;Phase180Corniche=0;
  Phase181Alley=0;Phase181Market=0;Phase181Corniche=0;
  Phase182Alley=0;Phase182Market=0;Phase182Corniche=0;
  Phase183Alley=0;Phase183Market=0;Phase183Corniche=0;
  Phase184Alley=0;Phase184Market=0;Phase184Corniche=0;
  Phase185Alley=0;Phase185Market=0;Phase185Corniche=0;
  Phase186Alley=0;Phase186Market=0;Phase186Corniche=0;
  Phase187Alley=0;Phase187Market=0;Phase187Corniche=0;
  Phase188Alley=0;Phase188Market=0;Phase188Corniche=0;
  Phase189Alley=0;Phase189Market=0;Phase189Corniche=0;
  Phase190Alley=0;Phase190Market=0;Phase190Corniche=0;
  Phase191Alley=0;Phase191Market=0;Phase191Corniche=0;
  Phase192Alley=0;Phase192Market=0;Phase192Corniche=0;
  Phase193Alley=0;Phase193Market=0;Phase193Corniche=0;
  Phase247Market=0;Phase247Corniche=0;Phase248Market=0;Phase250Metro=0;Phase251Metro=0; Phase201Landmarks=0; Phase220Market=0;Phase220Corniche=0;Phase220Trees=0;
   var rng=new System.Random(seed);
   float pitch=blockSize+roadWidth, totalX=blocksX*pitch, totalZ=blocksZ*pitch;
   roadsRoot=new GameObject("Roads").transform; roadsRoot.SetParent(transform,false);
   BeginBatch(roadsRoot);
   Box("Ground",new Vector3(0,-0.55f,0),new Vector3(totalX+120,1,totalZ+120),new Color(.45f,.42f,.38f),roadsRoot,true);
   for(int x=0;x<=blocksX;x++) Road(new Vector3(-totalX/2+x*pitch,0.01f,0),new Vector3(roadWidth,0.04f,totalZ));
   // EW roads only 2mm over NS at crossings (was y=0.02, top 0.06, which
   // buried EW dashes/edge lines/bay lines painted at y~0.05)
   for(int z=0;z<=blocksZ;z++) Road(new Vector3(0,0.012f,-totalZ/2+z*pitch),new Vector3(totalX,0.04f,roadWidth));
   Crosswalks(pitch,totalX,totalZ); EndBatch();
   for(int bx=0;bx<blocksX;bx++) for(int bz=0;bz<blocksZ;bz++){
    float cx=-totalX/2+bx*pitch+blockSize/2+roadWidth/2;
    float cz=-totalZ/2+bz*pitch+blockSize/2+roadWidth/2;
    int district=(bx>=blocksX/2?1:0)+(bz>=blocksZ/2?2:0); if(bx==blocksX/2) district=1; // market column
    var chunk=new GameObject($"Chunk_{bx}_{bz}"); chunk.transform.SetParent(transform,false);
    chunk.transform.position=new Vector3(cx,0,cz); chunks.Add(chunk.transform);
    BeginBatch(chunk.transform);
    if(bx==3&&bz==3) HeroBlock(chunk.transform,rng); // hero district, SW of spawn
    else if(bx==3&&bz==5){ Mosque(chunk.transform,rng); // landmark block, west of the market
     HeroSidewalks(chunk.transform,rng,2,0.6f,false); } // curbs/markings round the courtyard
    else if(bx==5&&bz==3) MetroBlock(chunk.transform,rng,"الحارة"); // p250 metro station corner
    else if(bx==5&&bz==7) MetroBlock(chunk.transform,rng,"الكورنيش"); // p251 corniche station
    else if(bx==7&&bz==6){ /* p267 villa plot: Systems.Villa builds the
       compound on this whole new-district block (273,195) */ }
    else if(bx==blocksX/2) MarketStreet(chunk.transform,rng,bz);
    else DistrictBlock(chunk.transform,district,rng,bx,bz); // hero quality, every district
    EndBatch();
   }
   Landmarks(rng,pitch,totalX,totalZ);
   MetroViaduct(); // p250 elevated metro over x=78 avenue
   DistrictGateways(); // p211 named totems at district entries
   Places(rng);
   TrafficLightGrid(pitch,totalX,totalZ);
   long buildMs=genWatch.ElapsedMilliseconds;
   CombineChunk(roadsRoot,false); // flat ground/roads cast no shadows
   foreach(var chunk in chunks) CombineChunk(chunk);
   long combineMs=genWatch.ElapsedMilliseconds-buildMs;
   // Perf evidence: combined renderers/verts/materials actually in the city.
   int rends=0; long verts=0; var mats=new HashSet<Material>();
   void Count(Transform root){ foreach(var mf in root.GetComponentsInChildren<MeshFilter>()){
     if(mf.name!="Combined") continue; // sources destroyed; lamps/feluccas/signs excluded
     var r=mf.GetComponent<Renderer>(); if(!r||!mf.sharedMesh) continue;
     rends++; verts+=mf.sharedMesh.vertexCount; mats.Add(r.sharedMaterial); } }
   Count(roadsRoot); foreach(var chunk in chunks) Count(chunk);
   Debug.Log($"CITY_STATS chunks={chunks.Count} combinedRenderers={rends} combinedVerts={verts} "+
     $"materials={mats.Count} signTexts={signTexts} genMs={genWatch.ElapsedMilliseconds} buildMs={buildMs} combineMs={combineMs}");
  }

  // ---- roofs (shared by hero/district buildings) ----
  void Roof(Transform parent,int district,System.Random rng,float x,float z,float w,float d,float h){
   Box("RoofSlab",new Vector3(x,h+0.30f,z),new Vector3(w-0.4f,0.16f,d-0.4f),new Color(.48f,.44f,.40f),parent,false);
   // parapet
   Box("Parapet",new Vector3(x,h+0.62f,z-d/2f+0.15f),new Vector3(w,0.75f,0.3f),new Color(.78f,.70f,.60f),parent,false);
   Box("Parapet",new Vector3(x,h+0.62f,z+d/2f-0.15f),new Vector3(w,0.75f,0.3f),new Color(.78f,.70f,.60f),parent,false);
   Box("Parapet",new Vector3(x-w/2f+0.15f,h+0.62f,z),new Vector3(0.3f,0.75f,d),new Color(.78f,.70f,.60f),parent,false);
   Box("Parapet",new Vector3(x+w/2f-0.15f,h+0.62f,z),new Vector3(0.3f,0.75f,d),new Color(.78f,.70f,.60f),parent,false);
   // lighter stone coping caps the parapet so rooflines read at dusk
   Box("Coping",new Vector3(x,h+1.04f,z-d/2f+0.15f),new Vector3(w+0.18f,0.15f,0.48f),HStone,parent,false);
   Box("Coping",new Vector3(x,h+1.04f,z+d/2f-0.15f),new Vector3(w+0.18f,0.15f,0.48f),HStone,parent,false);
   Box("Coping",new Vector3(x-w/2f+0.15f,h+1.04f,z),new Vector3(0.48f,0.15f,d+0.18f),HStone,parent,false);
   Box("Coping",new Vector3(x+w/2f-0.15f,h+1.04f,z),new Vector3(0.48f,0.15f,d+0.18f),HStone,parent,false);
   // stairwell bulkhead + door
   Box("Bulkhead",new Vector3(x-w*0.28f,h+1.35f,z+d*0.22f),new Vector3(3.4f,2.2f,3.4f),new Color(.84f,.76f,.64f),parent,false);
   Box("BulkDoor",new Vector3(x-w*0.28f,h+1.1f,z+d*0.22f-1.76f),new Vector3(1.1f,1.9f,0.12f),new Color(.35f,.25f,.18f),parent,false);
   Color tankC=rng.NextDouble()<0.5?new Color(.16f,.16f,.19f):new Color(.28f,.42f,.58f);
   Cyl("Tank",new Vector3(x+w*0.27f,h+1.25f,z-d*0.2f),2.3f,1.9f,tankC,parent);
   Sph("TankCap",new Vector3(x+w*0.27f,h+3.12f,z-d*0.2f),new Vector3(2.28f,0.55f,2.28f),
       tankC,parent); // domed lid: tank stops reading as a cut cylinder
   if(rng.NextDouble()<0.6) Cyl("Tank",new Vector3(x+w*0.27f,h+1.0f,z+d*0.25f),1.7f,1.4f,new Color(.16f,.16f,.19f),parent);
   // satellite dish on a pole, tilted
   Box("DishPole",new Vector3(x-w*0.05f,h+0.9f,z-d*0.32f),new Vector3(0.12f,1.2f,0.12f),new Color(.4f,.4f,.42f),parent,false);
   var dish=Cyl("Dish",new Vector3(x-w*0.05f,h+1.65f,z-d*0.32f),1.5f,0.18f,new Color(.85f,.85f,.87f),parent);
   dish.transform.localRotation=Quaternion.Euler(48f,rng.Next(0,360),0f);
   if(district==0&&rng.NextDouble()<0.45){ // pigeon coop (برج حمام) in shaabi roofs
    Box("Coop",new Vector3(x+w*0.05f,h+1.5f,z+d*0.28f),new Vector3(2.6f,2.4f,2.6f),new Color(.58f,.44f,.30f),parent,false);
    Box("CoopRoof",new Vector3(x+w*0.05f,h+2.85f,z+d*0.28f),new Vector3(3.1f,0.18f,3.1f),new Color(.45f,.34f,.22f),parent,false);
    for(int s=0;s<3;s++) Box("CoopSlat",new Vector3(x+w*0.05f-0.8f+s*0.8f,h+1.6f,z+d*0.28f-1.36f),
        new Vector3(0.45f,1.1f,0.08f),new Color(.25f,.18f,.12f),parent,false);
   }
   if(district==3&&rng.NextDouble()<0.6){ // solar water heater panel, new blocks
    var panel=Box("Solar",new Vector3(x+w*0.02f,h+1.05f,z+d*0.3f),new Vector3(3.2f,0.14f,2.2f),
        new Color(.10f,.18f,.32f),parent,false);
    panel.transform.localRotation=Quaternion.Euler(-24f,0f,0f);
   }
   if(rng.NextDouble()<0.5) Box("RoofAC",new Vector3(x-w*0.32f,h+0.75f,z-d*0.3f),
       new Vector3(1.2f,0.85f,0.9f),new Color(.85f,.85f,.85f),parent,false);
   if(district==1&&rng.NextDouble()<0.6){ // market roof: crates + lantern
    Box("RoofCrate",new Vector3(x+w*0.05f,h+0.8f,z-d*0.05f),Vector3.one*1.1f,new Color(.55f,.4f,.25f),parent,false);
    Box("RoofCrate",new Vector3(x+w*0.05f,h+1.85f,z-d*0.05f),Vector3.one*0.95f,new Color(.62f,.47f,.30f),parent,false);
    Sph("RoofLantern",new Vector3(x-w*0.15f,h+1.5f,z+d*0.05f),Vector3.one*0.5f,new Color(.98f,.78f,.42f),parent);
   }
   if(district==2&&rng.NextDouble()<0.6) // riverside roof planters
    foreach(float px in new[]{-0.18f,0.14f}){
     Box("RoofPlanter",new Vector3(x+w*px,h+0.65f,z+d*0.32f),new Vector3(2.2f,0.6f,1.0f),
         new Color(.62f,.45f,.35f),parent,false);
     Sph("RoofShrub",new Vector3(x+w*px,h+1.2f,z+d*0.32f),new Vector3(2.0f,0.9f,0.9f),
         new Color(.28f,.55f,.28f),parent);
    }
   if(district==3){ // new blocks: glass skylight + extra AC
    Box("Skylight",new Vector3(x+w*0.08f,h+0.75f,z-d*0.08f),new Vector3(3.4f,0.7f,2.6f),
        new Color(.20f,.30f,.34f),parent,false);
    Box("RoofAC",new Vector3(x-w*0.05f,h+0.75f,z+d*0.34f),new Vector3(1.2f,0.85f,0.9f),
        new Color(.85f,.85f,.85f),parent,false);
   }
   Box("Pipe",new Vector3(x+w/2f-0.35f,h/2f,z-d/2f-0.18f),new Vector3(0.18f,h,0.18f),new Color(.55f,.52f,.48f),parent,false);
  }
  // Fictional Arabic signage: shaped text on the sign board. One draw call each,
  // parented to the chunk so distance culling applies.
  // Phase 14 sign fix: the legacy font material (GUI/Text Shader) is
  // ZTest Always + Cull Off, so every sign in the city drew THROUGH walls,
  // trees and awnings, mirrored when seen from behind -- the floating tiny
  // Arabic fragments all over the phase-13 screenshots. Signs now use one
  // shared URP Unlit material sampling the same font atlas, depth-tested
  // (LEqual), back-face culled, transparent queue. Text is also fitted to
  // its board width (long names used to overflow the board on both sides).
  static Material signMat;
  static Material SignMat{ get{ if(!signMat&&SignFont){
    // Depth-tested sign material. The legacy font material (GUI/Text Shader)
    // is ZTest Always + Cull Off and ignores unity_GUIZTestMode, so every
    // sign drew THROUGH walls/trees/awnings, mirrored from behind -- the
    // floating tiny Arabic fragments in the phase-13 screenshots. Signs use
    // one shared URP Unlit material instead, sampling a white-RGB copy of
    // the font atlas (atlas RGB is black, glyph lives in alpha; Unlit would
    // multiply it into black text). The dynamic atlas only contains glyphs
    // requested so far, so request the full sign charset (Arabic
    // presentation forms + ASCII, which also covers HUD text sharing this
    // font) BEFORE copying, or later signs render as slivers.
    var charset=new System.Text.StringBuilder();
    for(int ch=0x20;ch<=0x7E;ch++) charset.Append((char)ch);
    for(int ch=0xFB50;ch<=0xFBFF;ch++) charset.Append((char)ch);
    for(int ch=0xFE70;ch<=0xFEFF;ch++) charset.Append((char)ch);
    SignFont.RequestCharactersInTexture(charset.ToString(),64);
    var sh=Shader.Find("Universal Render Pipeline/Unlit")??Shader.Find("Unlit/Transparent");
    signMat=new Material(sh);
    var src=SignFont.material.mainTexture; Texture atlas=src;
    if(src){
     var rt=RenderTexture.GetTemporary(src.width,src.height,0,RenderTextureFormat.ARGB32);
     Graphics.Blit(src,rt);
     var prev=RenderTexture.active; RenderTexture.active=rt;
     var copy=new Texture2D(src.width,src.height,TextureFormat.RGBA32,true);
     copy.ReadPixels(new Rect(0,0,src.width,src.height),0,0);
     RenderTexture.active=prev; RenderTexture.ReleaseTemporary(rt);
     var px=copy.GetPixels32();
     for(int i=0;i<px.Length;i++){ px[i].r=255; px[i].g=255; px[i].b=255; }
     copy.SetPixels32(px); copy.Apply(true,false); atlas=copy; }
    if(signMat.HasProperty("_BaseMap")) signMat.SetTexture("_BaseMap",atlas);
    if(signMat.HasProperty("_MainTex")) signMat.SetTexture("_MainTex",atlas);
    if(signMat.HasProperty("_BaseColor")) signMat.SetColor("_BaseColor",new Color(1f,.96f,.85f,1f));
    if(signMat.HasProperty("_Color")) signMat.SetColor("_Color",new Color(1f,.96f,.85f,1f));
    if(signMat.HasProperty("_Surface")) signMat.SetFloat("_Surface",1f); // transparent
    if(signMat.HasProperty("_Blend")) signMat.SetFloat("_Blend",0f);     // alpha blend
    // URP declares these as float properties: SetFloat is the call that
    // reliably lands (cf. palm _Cull in Palm()); SetInt kept alongside.
    // Phase 20A: if _Cull/_ZTest silently kept shader defaults a sign
    // could read mirrored through its board from behind (phase-19 قهوة).
    if(signMat.HasProperty("_SrcBlend")){ signMat.SetFloat("_SrcBlend",
        (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
     signMat.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha); }
    if(signMat.HasProperty("_DstBlend")){ signMat.SetFloat("_DstBlend",
        (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
     signMat.SetInt("_DstBlend",
        (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); }
    if(signMat.HasProperty("_ZWrite")){ signMat.SetFloat("_ZWrite",0f);
     signMat.SetInt("_ZWrite",0); }
    if(signMat.HasProperty("_ZTest")){ signMat.SetFloat("_ZTest",
        (float)UnityEngine.Rendering.CompareFunction.LessEqual);
     signMat.SetInt("_ZTest",
        (int)UnityEngine.Rendering.CompareFunction.LessEqual); }
    if(signMat.HasProperty("_Cull")){ signMat.SetFloat("_Cull",
        (float)UnityEngine.Rendering.CullMode.Back);
     signMat.SetInt("_Cull",(int)UnityEngine.Rendering.CullMode.Back); }
    signMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
    signMat.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent; }
   return signMat; } }
  // Sign orientation convention (checked phase 15A against phase-14 shots):
  // TextMesh reads correctly viewed from its local -Z, so rotY must point
  // local +Z INTO the wall (away from the reader): FSign uses
  // atan2(n.x,n.z)+180 for outward normal n, the market arch/mosque/places
  // use 0 for a south-facing reader and 180 for north, stall signs +-90.
  // The phase-14 shopfront sign reads correctly (not mirrored); the real
  // faults were glyphs taller than the board and dark boards at dusk, fixed
  // by the 8.2 factor below + lit underline strips in HeroShop.
  public static void SignText(Transform parent,string text,Vector3 pos,float rotY,float height,
                       float maxWidth=0f){
   if(!SignFont) return; signTexts++;
   var go=new GameObject("SignText"); go.transform.SetParent(parent,false);
   go.transform.localPosition=pos; go.transform.localRotation=Quaternion.Euler(0f,rotY,0f);
   var tm=go.AddComponent<TextMesh>(); tm.font=SignFont; tm.text=ArabicShaper.ShapeWorld(text);
   tm.richText=false;
   tm.fontSize=64; tm.characterSize=height*8.2f/64f; tm.anchor=TextAnchor.MiddleCenter;
   tm.alignment=TextAlignment.Center; tm.color=new Color(1f,.96f,.85f);
   var r=go.GetComponent<Renderer>(); r.sharedMaterial=SignMat??SignFont.material;
   r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   go.transform.localScale=Vector3.one; // never negative: no mirrored text
   if(maxWidth>0f){ // squeeze (never stretch) long names onto their board.
    // Estimate from glyph count: renderer.bounds is unreliable here (mesh
    // generation timing squeezed signs to a sliver in testing).
    float w=text.Length*height*0.42f;
    if(w>maxWidth) go.transform.localScale=new Vector3(maxWidth/w,1f,1f); }
  }

  // Shared palm meshes (built once, batch-combined like everything else):
  // trunk = 8-sided tapered tube, origin at the base, y 0..1, radius profile
  // flared at the foot and zig-zagging station to station so the ring scars
  // read in the shading; frond = unit-length V-fold blade on a drooping arc
  // (+X out, tip curling down) with angled leaflet triangles for the feather
  // silhouette. One batch item per trunk/frond, colours from the quantized
  // palm palette only, so a palm adds no per-instance materials.
  static Mesh palmTrunkMesh,palmFrondMesh; static bool palmCullSet;
  static Mesh PalmTrunkMesh{ get{ if(!palmTrunkMesh){
   int seg=8,stations=15; var verts=new List<Vector3>(); var tris=new List<int>();
   var uvs=new List<Vector2>();
   for(int i=0;i<stations;i++){ float t=i/(stations-1f);
    float r=(0.26f-0.11f*t+0.07f*Mathf.Exp(-t*9f))*(i%2==0?1.07f:0.94f); // p75 median-scale trunk, was 0.93m dia in 1.55m median
    for(int j=0;j<=seg;j++){ float th=2f*Mathf.PI*j/seg;
     verts.Add(new Vector3(Mathf.Cos(th)*r,t,Mathf.Sin(th)*r));
     uvs.Add(new Vector2(j/(float)seg,t)); } }
   for(int i=0;i<stations-1;i++) for(int j=0;j<seg;j++){
    int a=i*(seg+1)+j,b=a+seg+1; tris.Add(a);tris.Add(b);tris.Add(a+1);
    tris.Add(b);tris.Add(b+1);tris.Add(a+1); }
   int topC=verts.Count; verts.Add(Vector3.up); uvs.Add(new Vector2(.5f,1f));
   int topRing=(stations-1)*(seg+1);
   for(int j=0;j<seg;j++){ tris.Add(topC);tris.Add(topRing+j+1);tris.Add(topRing+j); }
   palmTrunkMesh=new Mesh(); palmTrunkMesh.vertices=verts.ToArray(); palmTrunkMesh.uv=uvs.ToArray();
   palmTrunkMesh.triangles=tris.ToArray(); palmTrunkMesh.RecalculateNormals(); }
   return palmTrunkMesh; } }
  static Mesh PalmFrondMesh{ get{ if(!palmFrondMesh){
   var verts=new List<Vector3>(); var tris=new List<int>(); var uvs=new List<Vector2>();
   float ArcY(float t)=>0.20f*t-0.52f*t*t; // rise, then droop: tip at -0.32
   foreach(float t in new[]{0f,0.22f,0.45f,0.68f,0.86f,1f}){
    float w=0.17f*Mathf.Sin(Mathf.PI*Mathf.Min(t*1.12f,1f))+0.012f, y=ArcY(t); // p26 broad blade, not a stick
    verts.Add(new Vector3(t,y-0.02f,-w)); uvs.Add(new Vector2(t,0f));
    verts.Add(new Vector3(t,y+0.03f*(1f-t),0f)); uvs.Add(new Vector2(t,.5f)); // centre rib
    verts.Add(new Vector3(t,y-0.02f,w)); uvs.Add(new Vector2(t,1f)); }
   for(int i=0;i<5;i++){ int a=i*3,b=a+3;
    tris.Add(a);tris.Add(a+1);tris.Add(b); tris.Add(a+1);tris.Add(b+1);tris.Add(b);
    tris.Add(a+1);tris.Add(a+2);tris.Add(b+1); tris.Add(a+2);tris.Add(b+2);tris.Add(b+1); }
   foreach(float t in new[]{0.16f,0.34f,0.52f,0.70f,0.86f}) // leaflets, both sides
    foreach(float sd in new[]{-1f,1f}){
     int a=verts.Count; float y=ArcY(t);
     verts.Add(new Vector3(t,y,sd*0.01f)); uvs.Add(new Vector2(t,.5f));
     verts.Add(new Vector3(t+0.045f,y-0.01f,sd*0.01f)); uvs.Add(new Vector2(t+.05f,.5f));
     verts.Add(new Vector3(t+0.20f,y-0.09f,sd*(0.17f+0.13f*(1f-t)))); // p26 long leaflets
     uvs.Add(new Vector2(t+.14f,sd>0?1f:0f));
     if(sd>0){ tris.Add(a);tris.Add(a+2);tris.Add(a+1); }
     else { tris.Add(a);tris.Add(a+1);tris.Add(a+2); } }
   palmFrondMesh=new Mesh(); palmFrondMesh.vertices=verts.ToArray(); palmFrondMesh.uv=uvs.ToArray();
   palmFrondMesh.triangles=tris.ToArray(); palmFrondMesh.RecalculateNormals(); }
   return palmFrondMesh; } }
  // Date palm: leaning ringed trunk, fibre crown, two frond tiers (8 drooping
  // lower + 6 raised upper, varied greens/lengths/pitch) + 3 upright spear
  // leaves + a dry skirt of dead fronds, and 2-3 hanging date clusters.
  // ~29 batch items / ~1.4k verts vs the old 12 items / ~0.3k (box trunk +
  // flat fronds); the alley-face trim in HeroDistrict more than pays for it.
  void Palm(Transform parent,System.Random rng,float x,float z){
   if(!palmCullSet){ palmCullSet=true; // frond blades are single surfaces
    foreach(var c in PalmLeaf) Mat(c).SetFloat("_Cull",0f);
    Mat(PalmDry).SetFloat("_Cull",0f); }
   float h=6.3f+(float)rng.NextDouble()*1.7f;
   float leanA=(float)rng.NextDouble()*Mathf.PI*2f;
   float tilt=0.03f+(float)rng.NextDouble()*0.09f; // radians, gentle lean
   var dir=new Vector3(Mathf.Cos(leanA),0f,Mathf.Sin(leanA));
   var trunk=HPrim("PalmTrunk",PalmTrunkMesh,new Vector3(x,-0.15f,z),
       new Vector3(1f,h,1f),PalmTrunkC,parent);
   trunk.transform.localRotation=Quaternion.AngleAxis(tilt*Mathf.Rad2Deg,
       new Vector3(dir.z,0f,-dir.x));
   var crown=new Vector3(x,0f,z)+dir*(Mathf.Sin(tilt)*h)
       +Vector3.up*(Mathf.Cos(tilt)*h-0.15f);
   Phase220Trees++; Sph("PalmCrown",crown+Vector3.down*0.18f,new Vector3(0.78f,0.66f,0.78f),PalmCrownC,parent); // p220 crown ball shrunk, fronds carry silhouette
   float phase=(float)rng.NextDouble()*Mathf.PI*2f;
   void Frond(float a,float pitch,float len,Color col,float yOff){
    var f=HPrim("Frond",PalmFrondMesh,crown+Vector3.up*yOff,
        new Vector3(len,len,len),col,parent);
    f.transform.localRotation=Quaternion.AngleAxis(-a*Mathf.Rad2Deg,Vector3.up)
        *Quaternion.AngleAxis(pitch,Vector3.forward); }
   for(int i=0;i<9;i++) // p26 lower tier denser: 9 long drooping fronds
    Frond(phase+i/9f*Mathf.PI*2f+(float)(rng.NextDouble()-0.5)*0.20f,
        -2f+(float)rng.NextDouble()*14f,3.05f+(float)rng.NextDouble()*0.4f, // p75 fronds inside median airspace
        rng.NextDouble()<0.75?PalmLeaf[rng.Next(2)]:PalmLeaf[2],0f);
   for(int i=0;i<7;i++) // p26 upper tier: 7 raised, lighter new growth
    Frond(phase+0.39f+i/7f*Mathf.PI*2f+(float)(rng.NextDouble()-0.5)*0.20f,
        24f+(float)rng.NextDouble()*16f,2.7f+(float)rng.NextDouble()*0.4f,
        PalmLeaf[1+rng.Next(2)],0.22f);
   for(int i=0;i<3;i++) // spear leaves at the heart
    Frond(phase+0.8f+i/3f*Mathf.PI*2f,52f+(float)rng.NextDouble()*16f,
        2.0f+(float)rng.NextDouble()*0.4f,PalmLeaf[2],0.3f);
   for(int i=0;i<5;i++) // dry skirt of dead fronds under the crown (p26: 5)
    Frond(phase+0.3f+i/5f*Mathf.PI*2f,-34f-(float)rng.NextDouble()*14f,
        1.5f+(float)rng.NextDouble()*0.5f,PalmDry,-0.28f);
   int clusters=2+(rng.NextDouble()<0.5?1:0); // hanging date bunches (بلح)
   for(int i=0;i<clusters;i++){
    float a=phase+0.7f+i*2.1f;
    var pos=crown+new Vector3(Mathf.Cos(a)*0.45f,-0.72f,Mathf.Sin(a)*0.45f);
    HBeam("DateStem",crown+Vector3.down*0.25f,pos+Vector3.up*0.38f,0.07f,PalmCrownC,parent);
    Sph("Dates",pos,new Vector3(0.42f,0.66f,0.42f),i%2==0?PalmDate:PalmDateD,parent); // p75 date balls were orange melons
    Sph("Dates",pos+new Vector3(Mathf.Cos(a)*0.17f,-0.28f,Mathf.Sin(a)*0.17f),
        new Vector3(0.32f,0.46f,0.32f),i%2==0?PalmDateD:PalmDate,parent);
   }
  }

  void MarketStreet(Transform parent,System.Random rng,int bz){
   // paved pedestrian lane with cross bands and a centre drain channel
   Box("LanePaving",new Vector3(0,0.07f,0),new Vector3(13.5f,0.14f,62f),HPaveD,parent,true); // p40 darker base
   // dark contact strips under both stall rows: stalls sat on bare ground
   // with no shadow line and read pasted on (phase 16 grounding)
   foreach(float sd in new[]{-1f,1f}) for(int ss=0;ss<10;ss++) // p48 segmented per stall, was 62m dark strip
    Box("StallShadow",new Vector3(sd*9f,0.03f,-blockSize/2+4f+ss*6.2f),new Vector3(5.0f,0.06f,4.4f),
        HPaveD,parent,false); // p159 stall shadow on HPaveD (renderer budget)
   for(int i=0;i<8;i++) Box("LaneBand",new Vector3(0,0.144f,-28f+i*8f),
       new Vector3(13.5f,0.008f,0.22f),HPaveD,parent,false); // p159 band on HPaveD (renderer budget), was p60 slab tone
   Box("LaneDrain",new Vector3(0,0.144f,0),new Vector3(0.34f,0.008f,62f),HPaveD,parent,false); // p159 drain on HPaveD (renderer budget)
   // p40: break the giant pale slab -- slab joints every 3.1m, worn
   // centre runner, dusty patches (flush skins, existing palette)
   for(int j=0;j<20;j++) Box("LaneJoint",new Vector3(0,0.146f,-29.5f+j*3.1f),
       new Vector3(13.5f,0.006f,0.09f),HPaveD,parent,false);
   foreach(float lx in new[]{-3.4f,3.4f}) Box("LaneJoint",new Vector3(lx,0.146f,0),
       new Vector3(0.09f,0.006f,62f),HPaveD,parent,false);
   // p91: runner was 3.9x3.0m pink slabs covering the stone field
   // (p90 cart foreground) -- now narrow, gappy, cool stone segments
   for(int rs=0;rs<40;rs++) Box("LaneRunner",new Vector3(0,0.1505f,-30.2f+rs*1.55f),
       new Vector3(1.9f,0.005f,1.38f),new Color(.438f,.410f,.360f),parent,false, // p159 unified runner tone (renderer budget)
       GroundMat(false,rs%2)); // p104 grained: flat runner read as grey mats on textured slabs
   // p130 runner edges: p129 cart foreground was one bare slab field, the
   // centre runner tone-matched the slabs and vanished. Segmented edge
   // stones in the existing diamond terracotta / HPaveD tones draw two
   // worn leading lines down the lane (no new colours, no new renderer).
   for(int rs=0;rs<40;rs++){ Phase130Market++;
    foreach(float ex in new[]{-1.08f,1.08f})
     Box("LaneRunnerEdge",new Vector3(ex,0.153f,-30.2f+rs*1.55f),
         new Vector3(0.16f,0.008f,1.50f), // p130b near-continuous: alternating gappy read as scattered planks
         rs%4==3?HPaveD:new Color(.47f,.35f,.27f),parent,false); }
   // p131 runner cross-bands: p130 cart foreground centre runner was
   // still one plain beige strip between the new edge lines. Worn
   // transverse stone bands (3 segments, existing terracotta/HPaveD
   // tones) break it into a laid market runner at riding distance.
   for(int rb=0;rb<20;rb++){ Phase131Market++; Phase159Market++; Phase160Market++; Phase161Market++; // p161 runner fix: p160 foreground bands still brown cardboard strips on empty tile; narrower/thinner inlays, same colours/geometry. Was p160 runner fix: p159 foreground bands/diamonds still cardboard strips; smaller inlays, same colours/geometry. Was p159 runner fix: p158 foreground bands/diamonds read as scattered cardboard sheets; smaller inlays, same colours/geometry
    for(int rbs=0;rbs<3;rbs++)
     Box("LaneRunnerBand",new Vector3(-0.62f+rbs*0.62f,0.156f,-29.5f+rb*3.1f),
         new Vector3(0.30f,0.007f,0.12f),
         (rb+rbs)%3==0?HPaveD:new Color(.47f,.35f,.27f),parent,false); }
   // p132 runner diamond inlays: p131 cart foreground centre runner was
   // still a plain beige strip between cross-bands. Flush rotated stone
   // diamonds (existing terracotta/HPaveD) mark each bay centre.
   for(int rd=0;rd<19;rd++){ Phase132Market++;
    var rdi=Box("LaneRunnerDiamond",new Vector3(0,0.158f,-27.95f+rd*3.1f),
        new Vector3(0.23f,0.007f,0.23f), // p161b smaller diamond inlay, was p160
        rd%2==0?new Color(.47f,.35f,.27f):HPaveD,parent,false);
    rdi.transform.localRotation=Quaternion.Euler(0f,45f,0f); }
   // p135 market pigeons: p134 cart foreground lane was empty tile
   // between runner and stalls. Pecking flock hugging runner edges
   // (ride line stays clear), palette metal/teal already in chunk.
   for(int pg=0;pg<14;pg++){ Phase155Market++; Phase153Market++; Phase135Market++; // p153 pigeon fix: p152 flock still duck-like foreground; narrower shorter body/wings/head/tail, same colours
    Phase136Market++; Phase137Market++; Phase147Market++; Phase148Market++; Phase149Market++; // p149 pigeon fix: p148 flock still flattened ducks foreground; rounder upright body, head raised, shorter tail, same colours. Was p148 pigeon fix: p147 flock still scattered ducks mid-lane; narrower body, head down pecking, same colours. Was p147 pigeon fix: p146 flock read as dark ducks in foreground; smaller body, pale wings/head, pecking pose, same colours
    float pgx=(pg%2==0?-1f:1f)*(1.80f+(pg%3)*0.30f), pgz=-27f+pg*4.1f+(pg%3)*0.6f;
    float hd=(pg%2==0?1f:-1f); // facing along lane, alternating
    Sph("PigeonBody",new Vector3(pgx,0.255f,pgz),new Vector3(0.145f,0.175f,0.22f),HMetalL,parent); // p155 smaller real-scale pigeon, same colours
    foreach(float lg in new[]{-0.06f,0.06f}){ // thin legs+feet grounding the bird
     Box("PigeonLeg",new Vector3(pgx+lg,0.185f,pgz+hd*0.04f),new Vector3(0.025f,0.07f,0.025f),new Color(.47f,.35f,.27f),parent,false);
     Box("PigeonFoot",new Vector3(pgx+lg,0.155f,pgz+hd*0.07f),new Vector3(0.05f,0.012f,0.09f),new Color(.47f,.35f,.27f),parent,false); }
    foreach(float wg in new[]{-1f,1f}){
     var wing=Sph("PigeonWing",new Vector3(pgx+wg*0.095f,0.29f,pgz-hd*0.025f),
         new Vector3(0.06f,0.045f,0.20f),HMetalL,parent);
     wing.transform.localRotation=Quaternion.Euler(0f,wg*10f,0f); }
    Sph("PigeonNeck",new Vector3(pgx,0.345f,pgz+hd*0.11f),Vector3.one*0.072f,Goods[2],parent); // p147b neck on market green already in chunk (HTeal cost a Combined per market chunk, renderer budget)
    Sph("PigeonHead",new Vector3(pgx,0.39f,pgz+hd*0.155f),Vector3.one*0.062f,HMetal,parent);
    var tail=Box("PigeonTail",new Vector3(pgx,0.245f,pgz-hd*0.17f),
        new Vector3(0.095f,0.02f,0.11f),HMetal,parent,false);
    tail.transform.localRotation=Quaternion.Euler(hd*18f,0f,0f);
    foreach(float gr in new[]{-0.16f,0.02f,0.18f}) // scattered grain they peck at
     Sph("PigeonGrain",new Vector3(pgx+gr*0.6f,0.175f,pgz+hd*(0.34f+Mathf.Abs(gr))),
         new Vector3(0.05f,0.02f,0.05f),new Color(.47f,.35f,.27f),parent); }
   for(int d2=0;d2<14;d2++){ float dz=-28f+d2*4.3f+(float)rng.NextDouble()*2f;
    float dx=(d2%2==0?-1f:1f)*(3.8f+(float)rng.NextDouble()*1.8f); // p46 hug stall rows
    Cyl("LaneDust",new Vector3(dx,0.148f,dz),0.75f+(float)rng.NextDouble()*0.55f,0.004f,
        new Color(.50f,.44f,.36f),parent); } // p159 unified dust tone (renderer budget)
   // p56: checker tile inlay + terracotta borders -- p55 npc shot lane
   // read as giant bare beige slabs despite joints/runner
   foreach(float bx2 in new[]{-6.35f,6.35f}) Box("LaneBorder",new Vector3(bx2,0.149f,0),
       new Vector3(0.55f,0.006f,62f),new Color(.47f,.35f,.27f),parent,false); // p159 border on runner terracotta (renderer budget)
   for(int ti=0;ti<40;ti++) foreach(float tx2 in new[]{-5.4f,5.4f})
    Box("LaneTile",new Vector3(tx2,0.149f,-30.2f+ti*1.55f),new Vector3(0.85f,0.006f,0.85f),
        new Color(.545f,.460f,.354f),parent,false); // p159 unified lane tile tone (renderer budget), was p98 checker
   for(int ti=0;ti<20;ti++) Box("LaneDiamond",new Vector3(0,0.154f,-29.5f+ti*3.1f),
       new Vector3(0.22f,0.006f,0.22f),new Color(.47f,.35f,.27f),parent,false) // p94 smaller/desaturated: p93 red diamonds scattered foreground
       .transform.localRotation=Quaternion.Euler(0f,45f,0f); // p57 deep terracotta, was pale peach squares
   // p57 stone-slab field: p56 cart/npc shots still read as giant pale
   // beige slabs -- the runner/tiles only dressed the edges. Full-width
   // slabs (6 across x 40 rows, tonal checker with dark gaps showing
   // the base between) give the lane a real paved-stone scale; tones
   // stay warm grey-brown so produce/awnings keep the colour.
   // p81: slabs halved again (12x60, ~1.1m) -- p80 cart foreground
   // still read as giant bare tiles at chase-camera height.
   // p92: slabs halved again (24x120, ~0.55m) + calmer checker --
   // p91 npc foreground still read as huge pale tiles at chase height
   for(int row=0;row<120;row++) for(int col=0;col<24;col++){
    // p98 contiguous slabs (no gap/side-face grid lines) with a
    // low-frequency tone: 6x4-slab worn patches + a whisper per slab.
    // p97 cart foreground was an empty regular tile grid; large soft
    // patches read as worn stone instead of bathroom tiles.
    float tone=(((row/3)*17+(col/2)*29)%7-3)*0.003f+((row*17+col*29)%5-2)*0.0012f; // p98b smaller/softer patches: 6x4 read as big rectangles
    Phase104Market++; // p104 concrete grain at world scale, was flat colour
    Box("LaneSlab",new Vector3(-6.325f+col*0.55f,0.147f,-30.75f+row*0.5175f),
        new Vector3(0.55f,0.005f,0.5175f),
        new Color(.445f+tone,.417f+tone,.365f+tone*0.8f),parent,false,
        GroundMat(false,(row*7+col*13)%4)); }
   // drain grates along the centre channel + worn stall-front strips
   for(int gr=0;gr<10;gr++){ Phase101Market++; Phase110Market++; Phase111Market++; // p111 grate near slab tone/smaller: p110 npc foreground grey barcode mats
    Box("LaneGrate",new Vector3(0,0.153f,-27.9f+gr*6.2f),
        new Vector3(0.34f,0.006f,0.48f),new Color(.442f,.417f,.370f),parent,false);
    foreach(float gs in new[]{-0.12f,0f,0.12f})
     Box("LaneGrateSlot",new Vector3(gs,0.155f,-27.9f+gr*6.2f),
         new Vector3(0.045f,0.004f,0.35f),new Color(.365f,.343f,.305f),parent,false);
    Box("LaneGrateBar",new Vector3(0,0.156f,-27.9f+gr*6.2f),
        new Vector3(0.32f,0.004f,0.045f),new Color(.395f,.37f,.33f),parent,false); }
   Phase100MarketFloor+=160; // p104 LaneWear skins removed: textured slabs carry the wear, flat skins read as grey mats
   // p112 market spill: fallen produce + leaf litter hugging both lane
   // edges so the cart foreground stops reading as bare tile (p111);
   // deterministic offsets, Goods colours already merged in this chunk.
   for(int sp=0;sp<72;sp++){ Phase112Market++; Phase113Market++; Phase118Market++; // p118 spill smaller: p117 cart foreground confetti dots
    float spx=(sp%2==0?-1f:1f)*(1.35f+((sp*37)%10)*0.17f);
    float spz=-29f+sp*0.82f+((sp*23)%10-5)*0.09f;
    if(sp%4==3){ var lf=Box("LaneLeaf",new Vector3(spx,0.158f,spz),new Vector3(0.16f,0.012f,0.11f),
        sp%8==3?Goods[2]:new Color(.55f,.47f,.35f),parent,false);
     lf.transform.localRotation=Quaternion.Euler(0f,(sp*41)%160,0f); }
    else Sph("LaneSpill",new Vector3(spx,0.175f,spz),new Vector3(0.13f,0.10f,0.13f),Goods[sp%Goods.Length],parent); }
   // rows of stalls with coloured canopies/umbrellas + goods along a pedestrian lane
   for(int s=0;s<10;s++){ float z=-blockSize/2+4f+s*6.2f;
    foreach(float side in new[]{-9f,9f}){
     Box("Stall",new Vector3(side,1.1f,z),new Vector3(4.5f,2.2f,3.5f),new Color(.6f,.45f,.3f),parent,true);
     HBeam("StallRoll",new Vector3(side-Mathf.Sign(side)*2.25f,2.2f,z-1.75f),
         new Vector3(side-Mathf.Sign(side)*2.25f,2.2f,z+1.75f),0.3f,
         new Color(.48f,.34f,.20f),parent); // rounded counter lip
     if(rng.NextDouble()<0.4){ Phase178Market++; // market umbrella p178: p177 canopy 4.8m disc dwarfed stall/lane; smaller/lower canopy+pole, same colours/geometry
      Box("UmbPole",new Vector3(side,2.12f,z),new Vector3(0.12f,2.45f,0.12f),new Color(.4f,.3f,.2f),parent,false);
      MarketUmbrella(parent,new Vector3(side,3.62f,z),3.55f,ShopSign[rng.Next(ShopSign.Length)]); // p73
     } else { // striped awning sloping down toward the lane
      Phase241Market++; Phase183Market++; Phase165Market++; // p241 awning narrower/higher pulled to stall (p240 orange slab over frame). Was p183 awning fix: p182 striped roofs still huge flat slabs over lane; shallower/thinner canopy, fascia/poles/valance pulled in, same colours/geometry. Was p165 awning fix: p164 striped roofs huge flat slabs jutting over lane; shallower/thinner canopy, fascia/poles/valance pulled in, same colours/geometry
      Color awn=Color.Lerp(ShopSign[rng.Next(ShopSign.Length)],Canvas,0.34f); // p73 sun-faded
      for(int st=0;st<5;st++){ var strip=Box("Awning",new Vector3(side+Mathf.Sign(side)*0.45f,3.32f,z-1.68f+st*0.84f),
          new Vector3(3.45f,0.07f,0.84f),st%2==0?awn:Canvas,parent,false);
       strip.transform.localRotation=Quaternion.Euler(0f,0f,Mathf.Sign(side)*13f); }
      Phase129Market++; // p129 awning seams: p128 striped roof flat slab from above, no canvas structure
      for(int st=0;st<6;st++){ var rib=Box("AwningSeam",new Vector3(side+Mathf.Sign(side)*0.45f,3.40f,z-2.10f+st*0.84f),
          new Vector3(3.45f,0.035f,0.09f),st%2==0?Canvas:awn,parent,false); // awning palette only: no new combined renderer
       rib.transform.localRotation=Quaternion.Euler(0f,0f,Mathf.Sign(side)*13f); }
      { var fascia=Box("AwningFascia",new Vector3(side-Mathf.Sign(side)*1.24f,2.92f,z),
          new Vector3(0.08f,0.16f,4.2f),awn,parent,false); }
      Box("AwningPole",new Vector3(side-Mathf.Sign(side)*1.18f,1.50f,z-1.8f),new Vector3(0.12f,3.0f,0.12f),
          HWoodD,parent,false); // p165 pole on strut tone (renderer budget)
      Box("AwningPole",new Vector3(side-Mathf.Sign(side)*1.18f,1.50f,z+1.8f),new Vector3(0.12f,3.0f,0.12f),
          HWoodD,parent,false); // p165 pole on strut tone (renderer budget)
      Phase138Market++; // p138 awning struts: p137 striped roofs floated on two bare poles, no structure to fascia
      foreach(float pz3 in new[]{-1.8f,1.8f})
       Beam("AwningStrut",new Vector3(side-Mathf.Sign(side)*1.18f,1.70f,z+pz3),
           new Vector3(side-Mathf.Sign(side)*1.24f,2.92f,z+pz3*0.55f),0.075f,HWoodD,parent); // p138b longer/thicker: first pass invisible in cart shot
      Phase123Market++; // p123 awning valance: p122 striped roof read as flat slab, no front edge
      for(int st=0;st<5;st++){
       Box("AwningValance",new Vector3(side-Mathf.Sign(side)*1.20f,2.86f-(st%2)*0.05f,z-1.68f+st*0.84f),
           new Vector3(0.05f,0.52f-(st%2)*0.10f,0.80f),st%2==0?Canvas:awn,parent,false);
       Sph("AwningScallop",new Vector3(side-Mathf.Sign(side)*1.20f,2.62f-(st%2)*0.10f,z-1.68f+st*0.84f),
           new Vector3(0.06f,0.16f,0.62f),st%2==0?awn:Canvas,parent); }
     }
     for(int c=0;c<3;c++) Box("Goods",new Vector3(side+(c-1)*1.4f,2.35f,z),new Vector3(1.1f,0.35f,2.6f),
       Goods[rng.Next(Goods.Length)],parent,false);
     // p96: one 1.15m sphere read as a pale boulder in p95 cart shot;
     // clustered small produce in a shallow crate reads as fruit/veg.
     for(int c=0;c<2;c++){
      float px=side+(c-0.5f)*2.2f, pz=z+(c==0?-0.7f:0.7f);
      Box("ProduceCrate",new Vector3(px,2.48f,pz),new Vector3(1.05f,0.22f,1.05f),
          new Color(.55f,.4f,.25f),parent,false);
      for(int g3=0;g3<7;g3++){
       float ga=g3/7f*Mathf.PI*2f;
       Sph("Produce",new Vector3(px+Mathf.Cos(ga)*0.30f,2.66f+(g3==6?0.13f:0f),
           pz+Mathf.Sin(ga)*0.30f),Vector3.one*(g3==6?0.38f:0.34f),
           Goods[(s+c+g3)%Goods.Length],parent); }
      Phase96MarketDetails++;
     }
     Phase179Market++; // p179 stall-lantern/price-board fix: p178 lantern ball + white board oversized over stall front; smaller lantern/board/lines, same colours/geometry
     Sph("Lantern",new Vector3(side-Mathf.Sign(side)*2.5f,2.42f,z),Vector3.one*0.34f,
         new Color(.98f,.78f,.42f),parent); // فانوس over the counter
     // p220 menu board: p219 price boards were blank white slabs with
     // barcode lines. Coloured board + cream inset + real Arabic
     // item/price text + price ticks, readable from the lane.
     Phase220Market++; Phase120Market++;
     { float sgn220=Mathf.Sign(side);
       string[] menu220={"طماطم ٢٥","بطاطس ١٨","برتقال ٣٠","بهارات ٤٥","تمر ٦٠","عيش بلدي ٥","جبنة قريش ٤٠","زيتون ٥٥"};
       Color board220=ShopSign[(s+(side>0?2:5))%ShopSign.Length];
       Box("PriceBoard",new Vector3(side-sgn220*2.32f,1.82f,z-1.1f),new Vector3(0.07f,0.72f,1.02f),board220,parent,false);
       Box("PriceBoardInset",new Vector3(side-sgn220*2.37f,1.82f,z-1.1f),new Vector3(0.03f,0.58f,0.88f),HWoodD,parent,false); // dark inset: cream SignText was invisible on Canvas
       Box("PriceBoardHead",new Vector3(side-sgn220*2.39f,2.06f,z-1.1f),new Vector3(0.03f,0.10f,0.88f),Canvas,parent,false);
       SignText(parent,menu220[(s*2+(side>0?1:0)+bz)%menu220.Length],
           new Vector3(side-sgn220*2.42f,1.86f,z-1.1f),sgn220>0?90f:-90f,0.30f,0.92f);
       for(int pl2=0;pl2<2;pl2++) Box("PriceLine",new Vector3(side-sgn220*2.40f,1.66f-pl2*0.11f,z-1.1f),
           new Vector3(0.02f,0.035f,0.58f-pl2*0.16f),Canvas,parent,false); }
     Phase185Market++; Phase121Market++; // p185 stall-end fix: p184 end board still broad flat coloured slab facing lane; smaller board/lines/garlic, same colours/geometry. Was p121 stall end wall
     Phase242Market++; // p242 stall ends signed BOTH ends: p241 cart cam saw blank mint board backs
     foreach(float ez242 in new[]{-1.79f,1.79f}){
      Box("StallEndBoard",new Vector3(side,1.58f,z+ez242),new Vector3(1.45f,0.78f,0.06f),
         Cloth[(s+(side>0?1:4))%Cloth.Length],parent,false);
      for(int el=0;el<3;el++) Box("StallEndLine",new Vector3(side-0.15f+el*0.12f,1.82f-el*0.24f,z+ez242+Mathf.Sign(ez242)*0.04f),
         new Vector3(1.25f-el*0.28f,0.07f,0.03f),Canvas,parent,false); }
     // p220 stall-end menu art: end boards were flat colour slabs with
     // white bars. Arabic offer text on the lane-facing end.
     Phase220Market++;
     { string[] offer220={"عرض اليوم","طازة يا بلدي","أسعار زمان","من المزرعة","حلو ومرخص"};
       SignText(parent,offer220[(s+(side>0?2:0))%offer220.Length],
           new Vector3(side,1.60f,z-1.88f),0f,0.34f,1.35f);
       SignText(parent,offer220[(s+(side>0?2:0)+3)%offer220.Length],
           new Vector3(side,1.60f,z+1.88f),180f,0.34f,1.35f); } // p242 far end too
     Phase174Market++; Phase124Market++; // p174 balance fix: p173 hanging scale pans/beam prominent over stall front; smaller beam/pans/weights, same colours/geometry. Was p124 hanging balance
     { float scx=side-Mathf.Sign(side)*2.48f, scz=z+1.15f;
       Beam("ScaleChain",new Vector3(scx,2.72f,scz),new Vector3(scx,2.42f,scz),0.032f,HBlack,parent);
       Beam("ScaleBeam",new Vector3(scx,2.42f,scz-0.44f),new Vector3(scx,2.39f,scz+0.44f),0.040f,HMetal,parent);
       Sph("ScalePivot",new Vector3(scx,2.44f,scz),Vector3.one*0.10f,HMetal,parent); // p144 Gold was sole use in market chunks (renderer budget)
       foreach(float pz in new[]{-0.44f,0.44f}){
        float py=pz<0?2.42f:2.39f;
        Beam("ScaleString",new Vector3(scx,py,scz+pz),new Vector3(scx,2.06f,scz+pz),0.022f,HBlack,parent);
        Cyl("ScalePan",new Vector3(scx,2.02f,scz+pz),0.42f,0.035f,HMetalL,parent);
        Sph("ScaleWeights",new Vector3(scx,2.09f,scz+pz),new Vector3(0.20f,0.09f,0.20f),
            pz<0?Goods[(s+2)%Goods.Length]:HBlack,parent); } }
     // p125 hanging bag bundle on the awning pole: p124 stall fronts
     // had goods/scale/price board but nothing a customer carries away in
     { float bgx=side-Mathf.Sign(side)*2.45f, bgz=z+1.8f;
       // p126 bags proud of the valance + bigger + striped: p125 bundle
       // hid behind the scallops and was invisible in the cart shot
       Beam("BagHook",new Vector3(bgx,2.66f,bgz),new Vector3(bgx-Mathf.Sign(side)*0.78f,2.66f,bgz),0.04f,HBlack,parent);
       for(int bg=0;bg<4;bg++){ Phase177Market++; Phase125Market++; Phase126Market++; // p177 shop-bag fix: p176 hanging bags big coloured sacks over stall front; smaller bags/stripes, same colours/geometry
        float by=2.42f-bg*0.38f, bx2=bgx-Mathf.Sign(side)*(0.74f+(bg%2)*0.08f);
        Beam("BagTie",new Vector3(bgx-Mathf.Sign(side)*0.78f,2.66f,bgz),new Vector3(bx2,by+0.22f,bgz+(bg-1.5f)*0.06f),0.022f,HBlack,parent);
        Sph("ShopBag",new Vector3(bx2,by,bgz+(bg-1.5f)*0.06f),new Vector3(0.47f,0.56f,0.24f),
            bg%2==0?Canvas:Cloth[(s+bg)%Cloth.Length],parent);
        Box("ShopBagStripe",new Vector3(bx2-Mathf.Sign(side)*0.23f,by,bgz+(bg-1.5f)*0.06f),
            new Vector3(0.035f,0.12f,0.17f),bg%2==0?Cloth[(s+bg)%Cloth.Length]:Canvas,parent,false); } }
     foreach(float hx in new[]{-1.32f,1.32f}){
      Box("StallEndString",new Vector3(side+hx,1.86f,z-1.82f),new Vector3(0.035f,0.66f,0.035f),HBlack,parent,false);
      for(int hb2=0;hb2<3;hb2++) Sph("StallEndGarlic",new Vector3(side+hx,1.66f-hb2*0.20f,z-1.84f),
          Vector3.one*0.14f,hb2%2==0?Canvas:Goods[(s+hb2)%Goods.Length],parent); }
     Box("Crate",new Vector3(side-Mathf.Sign(side)*3.1f,0.20f,z+1.2f),
         new Vector3(0.52f,0.38f,0.60f),new Color(.55f,.4f,.25f),parent,false);
     Phase168Market++; Phase162Market++; Phase157Market++; Phase122Market++; // p168 crate fix: p167 crates still tan blocks foreground left; smaller low produce crates, same colours/geometry. Was p162 crate fix
     foreach(float cy in new[]{0.09f,0.20f,0.31f})
      Box("CrateSlat",new Vector3(side-Mathf.Sign(side)*3.37f,cy,z+1.2f),
          new Vector3(0.04f,0.05f,0.56f),HWoodD,parent,false);
     foreach(float cz in new[]{-0.23f,0.23f})
      Box("CrateBatten",new Vector3(side-Mathf.Sign(side)*3.38f,0.20f,z+1.2f+cz),
          new Vector3(0.04f,0.36f,0.07f),HWoodD,parent,false);
     if(rng.NextDouble()<0.6) Box("Crate",new Vector3(side-Mathf.Sign(side)*3.1f,0.57f,z+1.2f),
         new Vector3(0.45f,0.32f,0.52f),new Color(.55f,.4f,.25f),parent,false); // stacked crate, base-crate tone (renderer budget)
     // p96 tied sack at real scale (was 0.85m boulder): body, neck, tie band
     Phase164Market++; Phase106Market++; // p164 sack fix: p163 sacks still beige domes foreground; smaller settled burlap, same colours/geometry. Was p106 sacks
     Sph("Sack",new Vector3(side-Mathf.Sign(side)*3.0f,0.24f,z-1.3f),new Vector3(0.70f,0.37f,0.58f),
         new Color(.55f,.47f,.35f),parent); // wide squashed burlap, settled under its load
     Sph("SackFold",new Vector3(side-Mathf.Sign(side)*3.0f+0.08f,0.46f,z-1.36f),new Vector3(0.27f,0.16f,0.24f),
         new Color(.55f,.47f,.35f) /* p162 sack-fold on sack tone (renderer budget) */,parent); // folded-over mouth, off-centre
     Cyl("SackTie",new Vector3(side-Mathf.Sign(side)*3.0f+0.05f,0.43f,z-1.33f),0.24f,0.035f,HWoodD,parent);
     Phase107Market++; // p107 burlap read: stitched seam + printed patch, was clay pot
     foreach(float so in new[]{-0.18f,0.18f})
      Box("SackSeam",new Vector3(side-Mathf.Sign(side)*3.34f,0.26f,z-1.3f+so),
          new Vector3(0.025f,0.27f,0.03f),HWoodD,parent,false);
     Box("SackPatch",new Vector3(side-Mathf.Sign(side)*3.35f,0.27f,z-1.3f),
         new Vector3(0.025f,0.16f,0.24f),Canvas,parent,false);
     Box("SackPatchStripe",new Vector3(side-Mathf.Sign(side)*3.37f,0.32f,z-1.3f),
         new Vector3(0.025f,0.05f,0.24f),ShopSign[0],parent,false);
     // p139 parked handcart: p138 cart foreground lane edges were empty
     // paving between mats and runner. Wood deck on two big spoked wheels,
     // handles toward the lane, crates+produce load, inner edge |x|~3.7
     // so the riding channel stays clear. Palette colours only.
     if(s%3==0){ Phase191Market++; Phase182Market++; // p191 handcart fix: p190 cart still tan structure foreground left; smaller deck/rails/wheels/crates/produce tucked to stall, same colours/geometry Phase172Market++; Phase169Market++; Phase139Market++; // p182 handcart fix: p181 cart still tan structure foreground left; smaller deck/rails/wheels/crates/produce tucked to stall, same colours/geometry. Was p172 handcart fix: p171 cart deck/crates/wheels tan structure foreground left; smaller deck/rails/wheels/crates/produce, same colours/geometry. Was p169 handcart fix: p168 cart deck/crates tan blocks foreground left; smaller deck/rails/crates/produce, same colours/geometry
      float hcx=side-Mathf.Sign(side)*5.08f, hcz=z+2.35f; // p139b prouder: first pass cropped at frame edge
      var deck=Box("HandcartDeck",new Vector3(hcx,0.70f,hcz),new Vector3(0.96f,0.06f,0.66f),
          HWood,parent,false);
      deck.transform.localRotation=Quaternion.Euler(0f,0f,Mathf.Sign(side)*4f);
      foreach(float dz2 in new[]{-0.48f,0.48f})
       Box("HandcartRail",new Vector3(hcx,0.80f,hcz+dz2*0.64f),new Vector3(0.96f,0.11f,0.045f),HWoodD,parent,false);
      foreach(float wz in new[]{-0.60f,0.60f}){
       var hub=new Vector3(hcx+Mathf.Sign(side)*0.18f,0.42f,hcz+wz*0.72f);
       Cyl("HandcartHub",hub,0.14f,0.06f,HBlack,parent).transform.localRotation=Quaternion.Euler(90f,0f,0f);
       for(int sp2=0;sp2<8;sp2++){ float a1=sp2/8f*Mathf.PI*2f,a2=(sp2+1)/8f*Mathf.PI*2f;
        Beam("HandcartRim",hub+new Vector3(Mathf.Cos(a1)*0.39f,Mathf.Sin(a1)*0.39f,0f),
            hub+new Vector3(Mathf.Cos(a2)*0.39f,Mathf.Sin(a2)*0.39f,0f),0.055f,HWoodD,parent); // p172 smaller wheels
        if(sp2%2==0) Beam("HandcartSpoke",hub,
            hub+new Vector3(Mathf.Cos(a1)*0.37f,Mathf.Sin(a1)*0.37f,0f),0.035f,HWood,parent); } }
      foreach(float hz2 in new[]{-0.42f,0.42f}){
       Beam("HandcartHandle",new Vector3(hcx-Mathf.Sign(side)*0.50f,0.74f,hcz+hz2*0.72f),
           new Vector3(hcx-Mathf.Sign(side)*1.02f,0.50f,hcz+hz2*0.72f),0.055f,HWoodD,parent);
       Beam("HandcartLeg",new Vector3(hcx-Mathf.Sign(side)*0.44f,0.70f,hcz+hz2*0.72f),
           new Vector3(hcx-Mathf.Sign(side)*0.51f,0.15f,hcz+hz2*0.72f),0.055f,HWoodD,parent); }
      Box("HandcartCrate",new Vector3(hcx+Mathf.Sign(side)*0.19f,0.90f,hcz-0.13f),
          new Vector3(0.44f,0.29f,0.37f),new Color(.55f,.4f,.25f),parent,false);
      Box("HandcartCrate",new Vector3(hcx-Mathf.Sign(side)*0.26f,0.88f,hcz+0.15f),
          new Vector3(0.36f,0.25f,0.33f),new Color(.62f,.47f,.30f),parent,false);
      for(int hp=0;hp<5;hp++) Sph("HandcartProduce",
          new Vector3(hcx+Mathf.Sign(side)*0.19f+(hp%3-1)*0.11f,1.11f,hcz-0.13f+(hp/3-0.5f)*0.14f),
          Vector3.one*0.15f,Goods[(s+hp)%Goods.Length],parent); }
     // p140 striped ground mats on lane edges: p139 cart foreground was
     // wide bare paving between runner and stalls. Flat woven strips with
     // fringe, existing palette colours only (renderer budget), no collide.
     if(s%2==0){ Phase140Market++; Phase171Market++; // p171 lane-mat fix: p170 mats pale slabs foreground; smaller stripes/fringe, same colours/geometry
      float mgx=side-Mathf.Sign(side)*3.55f;
      for(int ms=0;ms<5;ms++) Box("LaneMatStripe",new Vector3(mgx,0.165f,z-0.92f+ms*0.46f),
          new Vector3(1.34f,0.03f,0.43f),ms%2==0?ShopSign[0]:Canvas,parent,false);
      for(int mf=0;mf<6;mf++) Box("LaneMatFringe",new Vector3(mgx-0.40f+mf*0.16f,0.165f,z+1.20f),
          new Vector3(0.05f,0.025f,0.18f),Canvas,parent,false); }
     // p141 market tea corner: p140 lane edges between handcart/mat
     // stalls were still bare paving. Two plastic chairs + round tea
     // table with pot/glasses, lane channel clear, palette colours only.
     if(s%3==1){ Phase186Market++; Phase173Market++; Phase141Market++; Phase166Market++; Phase167Market++; // p173 tea-corner fix: p172 white table/chairs foreground left; smaller table/pot/glasses/chairs, same colours/geometry. Was p167 tea-chair fix: p166 white chair backs tall boards foreground left; lower backs/top, same colours/geometry. Was p166 tea-table fix: p165 white disc on hairline pole read as floating UFO foreground; smaller thicker top, stouter leg, smaller foot, same colours/geometry
      float txx=side-Mathf.Sign(side)*4.35f, txz=z-2.35f;
      Cyl("TeaTableTop",new Vector3(txx,0.64f,txz),0.48f,0.05f,Canvas,parent);
      Cyl("TeaTableLeg",new Vector3(txx,0.36f,txz),0.10f,0.27f,HMetal,parent);
      Cyl("TeaTableFoot",new Vector3(txx,0.17f,txz),0.26f,0.035f,HMetal,parent);
      Sph("TeaPot",new Vector3(txx,0.76f,txz),new Vector3(0.18f,0.16f,0.18f),HMetalL,parent);
      Beam("TeaSpout",new Vector3(txx+0.08f,0.78f,txz),new Vector3(txx+0.22f,0.86f,txz),0.028f,HMetalL,parent);
      foreach(float ga in new[]{-0.18f,0.18f})
       Cyl("TeaGlass",new Vector3(txx+ga,0.72f,txz+ga*0.6f),0.07f,0.06f,Goods[1],parent); // p144 amber tea, Goods already in chunk; Gold cost renderers
      foreach(float cz2 in new[]{-0.62f,0.62f}){
       Color chairC=Canvas; // p144 white plastic chair: Canvas already in every market chunk (tea table top/cloth trim); ShopSign[0] cost a merged renderer in chunks without it (renderer budget 4700)
       Box("PlasticChairSeat",new Vector3(txx,0.42f,txz+cz2),new Vector3(0.42f,0.05f,0.40f),chairC,parent,false);
       foreach(float bx3 in new[]{-0.16f,0f,0.16f})
        Box("PlasticChairBack",new Vector3(txx+bx3,0.64f,txz+cz2+Mathf.Sign(cz2)*0.21f),
            new Vector3(0.09f,0.36f,0.04f),chairC,parent,false);
       Box("PlasticChairTop",new Vector3(txx,0.84f,txz+cz2+Mathf.Sign(cz2)*0.21f),
           new Vector3(0.43f,0.07f,0.04f),chairC,parent,false);
       foreach(float lx2 in new[]{-0.17f,0.17f}) foreach(float lz2 in new[]{-0.16f,0.16f})
        Beam("PlasticChairLeg",new Vector3(txx+lx2,0.40f,txz+cz2+lz2),
            new Vector3(txx+lx2*1.15f,0.16f,txz+cz2+lz2*1.15f),0.045f,chairC,parent); } }
     // p142 watermelon pile: p141 lane edges on s%3==2 stalls were bare
     // paving between mats/crates. Straw mat + striped melons + cut half,
     // lane channel clear, Goods/Canvas/HBlack already in this chunk.
     if(s%3==2){ Phase192Market++; Phase170Market++; Phase142Market++; // p192 melon fix: p191 melon pile green domes foreground; smaller mat/melons/stripes/half tucked to stall, same colours/geometry. Was p170 melon fix: p169 melon pile green domes foreground right; smaller mat/melons/stripes/half, same colours/geometry
      float wmx=side-Mathf.Sign(side)*4.48f, wmz=z-2.55f; // p142b prouder: first pass hidden behind stalls
      Box("MelonMat",new Vector3(wmx,0.17f,wmz),new Vector3(1.46f,0.04f,1.30f),Canvas,parent,false);
      foreach(float mz2 in new[]{-0.62f,0f,0.62f})
       Box("MelonMatStripe",new Vector3(wmx,0.195f,wmz+mz2*0.76f),new Vector3(1.46f,0.02f,0.11f),HWoodD,parent,false);
      for(int wm=0;wm<6;wm++){ float mx2=wmx+(wm%3-1)*0.44f, mz3=wmz+(wm/3-0.5f)*0.55f;
       Sph("Watermelon",new Vector3(mx2,0.34f,mz3),new Vector3(0.46f,0.37f,0.58f),Goods[2],parent);
       foreach(float st2 in new[]{-0.18f,0f,0.18f})
        Beam("MelonStripe",new Vector3(mx2+st2*0.75f,0.49f,mz3-0.24f),new Vector3(mx2+st2*0.75f,0.49f,mz3+0.24f),0.034f,HBlack,parent); }
      Sph("WatermelonTop",new Vector3(wmx,0.66f,wmz),new Vector3(0.46f,0.37f,0.58f),Goods[2],parent);
      Sph("MelonHalf",new Vector3(wmx-Mathf.Sign(side)*0.65f,0.28f,wmz+0.42f),
          new Vector3(0.37f,0.25f,0.46f),Goods[0],parent); }
     // p143 sugarcane bundle: p142 s%3==1 lane edges were bare paving
     // between tea corners and crates. Leaning cane stalks tied at the
     // waist + cut pieces in a crate, Goods[2]/HWood already in chunk.
     if(s%3==1){ Phase193Market++; Phase156Market++; Phase154Market++; Phase143Market++; Phase144Market++; Phase145Market++; Phase146Market++; Phase150Market++; Phase151Market++; Phase152Market++; // p154 cane fix: p153 bundle still green ladder centre-frame; 4 shorter stalks tucked to stall, same colours // p152 cane fix: p151 bundle still bright green ladder centre-frame; thinner stalks/nodes/tie, same colours. Was p151 cane fix: p150 bundle still bright green fence centre-frame; 5 stalks leaning harder into stall, shorter leaves, same colours. Was p150 cane fix: p149 bundle still bright green fence centre-frame; thinner shorter stalks, same colours. Was p146 cane fix: p145 pale Canvas stalks read as white signposts; green segmented stalks with Canvas node rings + two drooping leaves each, same colours
      float scx=side-Mathf.Sign(side)*4.30f, scz=z+2.45f;
      for(int sc=0;sc<3;sc++){ float so=(sc-1f)*0.15f; float topY=0.82f+(sc%3)*0.05f; Phase248Market++; // p248 cane spider-leg leaves shortened
       Vector3 cb=new Vector3(scx+so*0.4f,0.16f,scz+so*1.35f);
       Vector3 ct=new Vector3(scx+Mathf.Sign(side)*0.66f+so,topY,scz+so*1.25f);
       for(int sg=0;sg<2;sg++){ Vector3 a=Vector3.Lerp(cb,ct,sg/2f), b=Vector3.Lerp(cb,ct,(sg+1)/2f);
        Beam("Sugarcane",a,b,0.056f,Goods[2],parent);
        if(sg<1) Beam("CaneNode",Vector3.Lerp(cb,ct,0.482f),Vector3.Lerp(cb,ct,0.518f),0.084f,Canvas,parent); }
       Beam("CaneLeaf",ct,new Vector3(ct.x+Mathf.Sign(side)*0.14f,topY+0.05f,ct.z+so*0.7f),0.032f,Goods[2],parent);
       Beam("CaneLeaf",new Vector3(ct.x+Mathf.Sign(side)*0.34f,topY+0.16f,ct.z+so*1.6f),
           new Vector3(ct.x+Mathf.Sign(side)*0.60f,topY-0.14f,ct.z+so*2.4f),0.038f,Goods[2],parent);
 }
      Beam("CaneTie",new Vector3(scx+Mathf.Sign(side)*0.30f,0.82f,scz-0.32f),
          new Vector3(scx+Mathf.Sign(side)*0.30f,0.82f,scz+0.32f),0.08f,HWood,parent);
      Box("CaneCrate",new Vector3(scx-Mathf.Sign(side)*0.62f,0.32f,scz+0.88f),
          new Vector3(0.72f,0.38f,0.72f),HWood,parent,false); // p193 cane-crate fix: p192 crate/pieces chunky foreground; smaller tucked to stall, same colours/geometry
      foreach(float cp in new[]{-0.18f,0f,0.18f})
       Cyl("CanePiece",new Vector3(scx-Mathf.Sign(side)*0.62f+cp,0.62f,scz+0.88f+cp*0.6f),0.11f,0.28f,Canvas,parent); }
     // p40 stall dressing: counter cloth, shelf tiers with produce rows,
     // corner posts, hanging garlic/onion strings -- stalls read as
     // bare brick boxes in the p39 cart shot
     float fx=side-Mathf.Sign(side)*2.28f;
     Phase180Market++; // p180 stall-front fix: p179 cloth/shelves broad heavy slab over lane; narrower cloth/folds/shelves/produce/rims, same colours/geometry
     Box("StallCloth",new Vector3(fx,1.50f,z),new Vector3(0.07f,1.00f,3.0f),
         Cloth[(s+(side>0?3:0))%Cloth.Length],parent,false);
     Box("StallClothTrim",new Vector3(fx-Mathf.Sign(side)*0.02f,2.08f,z),
         new Vector3(0.09f,0.12f,3.0f),Canvas,parent,false);
     Phase128Market++; // p128 cloth folds: p127 stall front flat coloured slab
     for(int cf2=0;cf2<7;cf2++)
      Box("StallClothFold",new Vector3(fx-Mathf.Sign(side)*0.045f,1.48f,z-1.32f+cf2*0.44f),
          new Vector3(0.03f,0.94f,0.12f),cf2%2==0?Canvas:HWoodD,parent,false);
     foreach(float pz in new[]{-1.65f,1.65f})
      Box("StallPost",new Vector3(fx,1.35f,z+pz),new Vector3(0.14f,2.7f,0.14f),
          new Color(.4f,.3f,.2f),parent,false);
     Phase176Market++; // p176 stall-produce fix: p175 shelf mounds big domes over stall front; smaller lower mounds, same colours/geometry
     for(int tier=0;tier<2;tier++){
      float ty=0.85f+tier*0.62f;
      Box("StallShelf",new Vector3(fx-Mathf.Sign(side)*0.25f,ty,z),
          new Vector3(0.48f,0.06f,2.9f),new Color(.55f,.4f,.25f),parent,false);
      for(int g2=0;g2<6;g2++)
       Sph("StallProduce",new Vector3(fx-Mathf.Sign(side)*0.25f,ty+0.12f,z-1.20f+g2*0.48f),
           new Vector3(0.34f,0.26f,0.34f),Goods[(g2+tier+s)%Goods.Length],parent); } // p42 full produce mounds, p41 dots
     // p53 shelf crate rims + hanging scale + price tags: produce sat as
     // loose eggs on bare planks in the p52 cart shot
     foreach(float ty2 in new[]{0.85f,1.47f}){
      Box("StallRim",new Vector3(fx-Mathf.Sign(side)*0.49f,ty2+0.09f,z),
          new Vector3(0.05f,0.18f,2.9f),new Color(.48f,.34f,.20f),parent,false);
      foreach(float rz in new[]{-1.42f,1.42f})
       Box("StallRim",new Vector3(fx-Mathf.Sign(side)*0.25f,ty2+0.09f,z+rz),
           new Vector3(0.48f,0.18f,0.05f),new Color(.48f,.34f,.20f),parent,false); }
     Phase134Market++; // p134 crate dividers: p133 shelf produce sat in one long trough
     foreach(float ty3 in new[]{0.85f,1.47f}) for(int dv=0;dv<5;dv++)
      Box("StallDivider",new Vector3(fx-Mathf.Sign(side)*0.49f,ty3+0.11f,z-1.16f+dv*0.58f),
          new Vector3(0.06f,0.22f,0.06f),HWoodD,parent,false);
     Box("ScalePost",new Vector3(fx-Mathf.Sign(side)*0.35f,2.05f,z+1.35f),
         new Vector3(0.05f,0.85f,0.05f),HMetal,parent,false);
     Box("ScaleBeam",new Vector3(fx-Mathf.Sign(side)*0.35f,2.46f,z+1.35f),
         new Vector3(0.05f,0.05f,0.85f),HMetal,parent,false);
     foreach(float pz2 in new[]{-0.38f,0.38f}){
      Box("ScaleChain",new Vector3(fx-Mathf.Sign(side)*0.35f,2.30f,z+1.35f+pz2),
          new Vector3(0.03f,0.30f,0.03f),HMetal,parent,false);
      Cyl("ScalePan",new Vector3(fx-Mathf.Sign(side)*0.35f,2.13f,z+1.35f+pz2),
          0.42f,0.05f,HMetalL,parent); }
     for(int tg=0;tg<3;tg++)
      Box("PriceTag",new Vector3(fx-Mathf.Sign(side)*0.60f,1.02f+(tg%2)*0.62f,z-1.05f+tg*1.05f),
          new Vector3(0.04f,0.30f,0.42f),tg%2==0?HWhite:new Color(.95f,.80f,.25f),parent,false);
     for(int hs=0;hs<3;hs++){ float hz=z-1.1f+hs*1.1f;
      Box("HangString",new Vector3(fx-Mathf.Sign(side)*0.18f,2.45f,hz),
          new Vector3(0.04f,0.55f,0.04f),HBlack,parent,false);
      for(int hb=0;hb<3;hb++)
       Sph("HangGoods",new Vector3(fx-Mathf.Sign(side)*0.18f,2.28f-hb*0.22f,hz),
           Vector3.one*0.15f,hs%2==0?Canvas:Goods[(s+hs)%Goods.Length],parent); } // p41 garlic bulbs
     // p96: striped ground mat + two produce baskets in front of every
     // stall. p95 cart foreground was a huge empty tile plaza because all
     // dressing hugged the stall row; mats/baskets pull the souk into the
     // lane without blocking the riding channel (inner edge |x|=4.35).
     {
      float mx=side-Mathf.Sign(side)*3.55f;
      int matIdx=(s+(side>0?0:3))%Cloth.Length; if(matIdx==4)matIdx=0; // never cream: p96 first pass read as white sheet
      Phase102Market++;
      for(int ms=0;ms<10;ms++) // p102 woven narrow stripes, sun-faded: p101 pastel sheets
       Box("StallMat",new Vector3(mx,0.158f,z-2.16f+ms*0.48f),
           new Vector3(2.35f,0.018f,0.44f),
           ms%2==0?Color.Lerp(Cloth[matIdx],Canvas,0.22f):new Color(.515f,.445f,.345f),parent,false);
      foreach(float me in new[]{-1.22f,1.22f})
       Box("StallMatEdge",new Vector3(mx+me,0.160f,z),
           new Vector3(0.10f,0.020f,4.85f),HWoodD,parent,false);
      foreach(float bz2 in new[]{-1.55f,1.55f}){
       Phase163Market++; // p163 basket fix: p162 baskets read as brown barrels foreground; narrower/lower woven baskets, same colours/geometry
       Cyl("Basket",new Vector3(mx-Mathf.Sign(side)*0.55f,0.28f,z+bz2),0.54f,0.16f,HWood,parent);
       Cyl("BasketRim",new Vector3(mx-Mathf.Sign(side)*0.55f,0.45f,z+bz2),0.60f,0.04f,HWoodD,parent);
       Phase127Market++; // p127 woven basket: p126 smooth brown barrels, identical domes
       foreach(float wy in new[]{0.20f,0.31f,0.41f})
        Cyl("BasketWeave",new Vector3(mx-Mathf.Sign(side)*0.55f,wy,z+bz2),0.565f,0.024f,HWoodD,parent);
       Phase133Market++; // p133 vertical woven stakes: p132 baskets read as stacked discs
       for(int stk=0;stk<10;stk++){ float sa=stk/10f*Mathf.PI*2f;
        var stake=Box("BasketStake",new Vector3(mx-Mathf.Sign(side)*0.55f+Mathf.Cos(sa)*0.265f,0.31f,z+bz2+Mathf.Sin(sa)*0.265f),
            new Vector3(0.04f,0.30f,0.04f),HWoodD,parent,false);
        stake.transform.localRotation=Quaternion.Euler(0f,-sa*Mathf.Rad2Deg,0f); }
       Sph("BasketMound",new Vector3(mx-Mathf.Sign(side)*0.55f,0.61f,z+bz2),Vector3.one*0.25f,
           Goods[(s+(bz2>0?3:1))%Goods.Length],parent);
       for(int g4=0;g4<5;g4++){
        float ba=g4/5f*Mathf.PI*2f;
        Sph("BasketProduce",new Vector3(mx-Mathf.Sign(side)*0.55f+Mathf.Cos(ba)*0.15f,
            0.55f,z+bz2+Mathf.Sin(ba)*0.15f),Vector3.one*0.23f,
            Goods[(s+g4+(bz2>0?2:0))%Goods.Length],parent); } }
      Phase96MarketDetails++;
     }
     // p99 souk reaches toward the camera path: on alternating stalls a
     // second narrower mat + baskets/crate/sack at |x|~3.9 (inner edge
     // 3.35, clear riding channel stays ~6.7m), plus worn ground stains.
     // p98 cart bottom half was empty flat slabs.
     if(true){ // p99b every stall: r1 alternating left cart foreground empty
      Phase99Market++;
      float mx2=side-Mathf.Sign(side)*4.35f; // p249 front row tucked to stalls, riding channel widened ~2m (was baskets scattered in lane)
      int mat2=(s+2+(side>0?0:3))%Cloth.Length; if(mat2==4)mat2=1;
      Phase102Market++;
      for(int ms=0;ms<8;ms++)
       Box("StallMatFront",new Vector3(mx2,0.158f,z-1.68f+ms*0.48f),
           new Vector3(1.15f,0.018f,0.44f),
           ms%2==0?Color.Lerp(Cloth[mat2],Canvas,0.22f):new Color(.515f,.445f,.345f),parent,false);
      foreach(float bz3 in new[]{-1.15f,0.15f,1.35f}){
       Phase187Market++; Phase175Market++; Phase163Market++; // p187 front-basket fix: p186 foreground baskets still brown barrels; smaller lower baskets/produce, same colours/geometry. Was p175 front-basket fix: p174 foreground baskets brown barrels; smaller lower baskets/produce, same colours/geometry
       Cyl("BasketFront",new Vector3(mx2,0.23f,z+bz3),0.37f,0.12f,HWood,parent);
       Cyl("BasketFrontRim",new Vector3(mx2,0.36f,z+bz3),0.42f,0.030f,HWoodD,parent);
       Phase127Market++;
       foreach(float wy in new[]{0.17f,0.25f,0.33f})
        Cyl("BasketFrontWeave",new Vector3(mx2,wy,z+bz3),0.395f,0.018f,HWoodD,parent);
       Phase133Market++;
       for(int stk=0;stk<10;stk++){ float sa=stk/10f*Mathf.PI*2f+0.31f;
        var stake=Box("BasketFrontStake",new Vector3(mx2+Mathf.Cos(sa)*0.180f,0.25f,z+bz3+Mathf.Sin(sa)*0.180f),
            new Vector3(0.030f,0.22f,0.030f),HWoodD,parent,false);
        stake.transform.localRotation=Quaternion.Euler(0f,-sa*Mathf.Rad2Deg,0f); }
       Sph("BasketFrontMound",new Vector3(mx2,0.46f,z+bz3),Vector3.one*0.17f,
           Goods[(s+2)%Goods.Length],parent);
       for(int g6=0;g6<5;g6++){ float ba2=g6/5f*Mathf.PI*2f;
        Sph("BasketFrontProduce",new Vector3(mx2+Mathf.Cos(ba2)*0.105f,0.42f,z+bz3+Mathf.Sin(ba2)*0.105f),
            Vector3.one*0.15f,Goods[(s+g6+1)%Goods.Length],parent); } }
      Phase189Market++; // p189 front-crate fix: p188 market front crate chunky wood cube at lane edge; smaller lower crate tucked to stall, same colours/geometry
      Box("FrontCrate",new Vector3(mx2-Mathf.Sign(side)*0.02f,0.34f,z+2.05f),new Vector3(0.50f,0.52f,0.50f),
          new Color(.55f,.4f,.25f),parent,false);
      Phase190Market++; Phase164Market++; Phase106Market++; // p190 front-sack fix: p189 sack beige dome at lane edge; smaller lower sack/fold/tie tucked to stall, same colours/geometry. Was p164 front sack smaller
      Sph("FrontSack",new Vector3(mx2-Mathf.Sign(side)*0.04f,0.27f,z-2.0f),new Vector3(0.58f,0.31f,0.48f), // p106 squashed burlap
          new Color(.55f,.47f,.35f),parent);
      Sph("FrontSackFold",new Vector3(mx2-0.06f,0.44f,z-2.05f),new Vector3(0.22f,0.13f,0.20f),
          new Color(.55f,.47f,.35f) /* p162 sack-fold on sack tone (renderer budget) */,parent);
      Cyl("FrontSackTie",new Vector3(mx2-0.03f,0.42f,z-2.02f),0.20f,0.03f,HWoodD,parent);
      Phase107Market++;
      foreach(float so in new[]{-0.16f,0.16f})
       Box("FrontSackSeam",new Vector3(mx2-Mathf.Sign(side)*0.29f,0.27f,z-2.0f+so),
           new Vector3(0.025f,0.22f,0.03f),HWoodD,parent,false);
      Box("FrontSackPatch",new Vector3(mx2-Mathf.Sign(side)*0.30f,0.29f,z-2.0f),
          new Vector3(0.025f,0.13f,0.20f),Canvas,parent,false);
      Box("FrontSackPatchStripe",new Vector3(mx2-Mathf.Sign(side)*0.32f,0.33f,z-2.0f),
          new Vector3(0.025f,0.045f,0.20f),ShopSign[1],parent,false);
      for(int stn=0;stn<3;stn++){ Phase119Market++; // p119 stain into slab tone/smaller: p118 grey ovals in cart foreground
       var stain=Cyl("LaneStain",new Vector3(mx2-Mathf.Sign(side)*(0.9f+stn*0.55f),0.152f,
           z-1.6f+stn*1.5f+((s*31+stn*17)%10-5)*0.06f),0.7f,0.004f, // deterministic, no RNG shift
           stn%2==0?new Color(.452f,.426f,.376f):new Color(.455f,.429f,.379f),parent); // p119 nearer slab tone
       stain.transform.localScale=new Vector3(0.27f+((s*13+stn*7)%10)*0.019f,0.004f,
           0.18f+((s*7+stn*11)%10)*0.014f);
       stain.transform.localRotation=Quaternion.Euler(0f,((s*19+stn*23)%60),0f);
       var stain2=Cyl("LaneStain",stain.transform.position+new Vector3(0.18f,0.001f,0.12f),0.7f,0.004f,
           new Color(.449f,.423f,.373f),parent); // p119 overlap into slab
       stain2.transform.localScale=new Vector3(0.24f,0.004f,0.16f);
       stain2.transform.localRotation=Quaternion.Euler(0f,((s*29+stn*31)%80),0f); }
     }
     // phase 16: goods spill to the lane edge (Ojol souk density) -- crate
     // stack + produce pile narrowing the walkway, no collider like the rest
     if(rng.NextDouble()<0.75){ Phase181Market++; // p181 lane-crate fix: p180 lane crates/produce chunky blocks spilling into market lane; smaller crate/slats/produce tucked to stall, same colours/geometry
      float ex=side-Mathf.Sign(side)*4.45f;
      Box("LaneCrate",new Vector3(ex,0.35f,z+0.9f),Vector3.one*0.56f,
          new Color(.55f,.4f,.25f),parent,false);
      foreach(float ry in new[]{0.18f,0.39f,0.58f}) // slats on lane face
       Box("LaneCrateSlat",new Vector3(ex-Mathf.Sign(side)*0.30f,ry,z+0.9f),
           new Vector3(0.04f,0.08f,0.54f),HWoodD,parent,false);
      for(int g5=0;g5<6;g5++){
       float la=g5/6f*Mathf.PI*2f;
       Sph("LaneProduce",new Vector3(ex+Mathf.Cos(la)*0.16f,0.70f,z+0.9f+Mathf.Sin(la)*0.16f),
           Vector3.one*0.24f,Goods[(s+g5)%Goods.Length],parent); }
      if(rng.NextDouble()<0.5){
       Phase164Market++; Phase106Market++; // p164 lane sack smaller
       Sph("LaneSack",new Vector3(ex,0.33f,z-0.6f), // p106 squashed burlap
           new Vector3(0.68f,0.37f,0.56f),new Color(.55f,.47f,.35f),parent);
       Sph("LaneSackFold",new Vector3(ex+0.07f,0.54f,z-0.66f),new Vector3(0.27f,0.15f,0.23f),
           new Color(.55f,.47f,.35f) /* p162 sack-fold on sack tone (renderer budget) */,parent);
       Cyl("LaneSackTie",new Vector3(ex+0.04f,0.51f,z-0.63f),0.23f,0.035f,HWoodD,parent);
       Phase107Market++;
       foreach(float so in new[]{-0.17f,0.17f})
        Box("LaneSackSeam",new Vector3(ex-Mathf.Sign(side)*0.34f,0.35f,z-0.6f+so),
            new Vector3(0.025f,0.27f,0.03f),HWoodD,parent,false);
       Box("LaneSackPatch",new Vector3(ex-Mathf.Sign(side)*0.35f,0.37f,z-0.6f),
           new Vector3(0.025f,0.16f,0.24f),Canvas,parent,false);
       Box("LaneSackPatchStripe",new Vector3(ex-Mathf.Sign(side)*0.37f,0.42f,z-0.6f),
           new Vector3(0.025f,0.05f,0.24f),ShopSign[0],parent,false); }
      Phase96MarketDetails++;
     }
     if((s==1||s==4||s==7||s==9)&&(side<0)==(s%2==1)){ // Arabic stall sign, 4 per block
      string[] stallNames={"عطارة","خضار طازة","فاكهة الموسم","قماش","بهارات","حلويات"};
      float sgn=Mathf.Sign(side);
      Phase158Market++; // p158 sign fix: p157 stall sign board read as huge blue slab and text clipped by awning; slimmer board/text raised clear, same colours/geometry
      Box("StallSign",new Vector3(side-sgn*2.35f,2.92f,z),new Vector3(0.12f,0.64f,2.55f),
          ShopSign[(s+bz)%ShopSign.Length],parent,false);
      SignText(parent,stallNames[(s+bz)%stallNames.Length],
          new Vector3(side-sgn*2.48f,2.92f,z),sgn>0?90f:-90f,0.44f,2.35f);
      Box("StallSignGlow",new Vector3(side-sgn*2.44f,2.56f,z),new Vector3(0.07f,0.09f,2.55f),
          HLit,parent,false);
      Box("StallSignBack",new Vector3(side-sgn*2.27f,2.92f,z),new Vector3(0.05f,0.46f,2.2f),
          HWhite,parent,false); // 20A finished back face, text stays lane-side
     }
    } }
   // string lights + banner flags across the lane
   for(int s=0;s<4;s++){ float z=-blockSize/2+8f+s*16f; Phase184Market++; // p184 market-string fix: p183 flags/bulbs large flat slabs overhead; smaller pennants/bulbs, same colours/geometry
    Box("StringWire",new Vector3(0,5.4f,z),new Vector3(19f,0.04f,0.04f),new Color(.12f,.12f,.12f),parent,false);
    for(int b=0;b<7;b++) Sph("Bulb",new Vector3(-8.4f+b*2.8f,5.18f,z),Vector3.one*0.13f,
        Cloth[b%Cloth.Length],parent);
    for(int f=0;f<5;f++) for(int fs=0;fs<2;fs++){ // p94 faded split pennants, was flat saturated slabs
     var flag=Box("Flag",new Vector3(-6f+f*3f-0.16f+fs*0.32f,5.15f-fs*0.07f,z+4f+(fs%2)*0.04f),
        new Vector3(0.26f,0.50f-fs*0.11f,0.04f),
        Color.Lerp(Cloth[(f+s)%Cloth.Length],Canvas,0.32f),parent,false);
     flag.transform.localRotation=Quaternion.Euler(0f,0f,10f+(fs%2)*6f); }
   }
   // p99 lower pennant strings between the light strings so the market
   // ceiling reads in the foreground too (p98 flags sat high/far)
   for(int s3=0;s3<3;s3++){ float z=-24.8f+s3*24.8f; Phase188Market++; Phase247Market++; // p247 3 strings not 5, ceiling declutter // p188 pennant fix: p187 lower market pennants still flat slabs overhead; smaller pennants, same colours/geometry
    Box("PennantWire",new Vector3(0,4.95f,z),new Vector3(15f,0.035f,0.035f),new Color(.12f,.12f,.12f),parent,false);
    for(int f2=0;f2<7;f2++){
     float fx2=-6.4f+f2*2.13f, sag=4.88f-Mathf.Sin((f2+0.5f)/7f*Mathf.PI)*0.24f;
     var pf=Box("Pennant",new Vector3(fx2,sag-0.22f,z),new Vector3(0.26f,0.38f,0.035f),
        Color.Lerp(Cloth[(f2+s3)%Cloth.Length],Canvas,0.32f),parent,false);
     pf.transform.localRotation=Quaternion.Euler(0f,0f,(f2%2==0?7f:-7f)); } }
   // handcarts (عربية يد) parked in the lane, loaded with produce
   for(int c=0;c<5;c++){ float z=-24f+c*12f, x=(c%2==0?-4.6f:4.6f);
    HandCart(parent,new Vector3(x,0.14f,z),Vector3.forward,c*2);
    if(c%2==0){ Box("UmbPole",new Vector3(x,2.0f,z),new Vector3(0.12f,2.4f,0.12f),
        new Color(.4f,.3f,.2f),parent,false);
     MarketUmbrella(parent,new Vector3(x,3.62f,z),3.0f, // p241 smaller/higher, was orange slab over cart cam
        ShopSign[rng.Next(ShopSign.Length)]); } // p73
   }
   // shade cloth strips strung over the lane between the light strings
   for(int s2=0;s2<4;s2++){ float z=-16f+s2*16f;
    for(int st=0;st<1;st++){ Phase242Market++; // p242 one shade strip, p241 ceiling still busy // p240 fewer/narrower: phase239-cart overhead was a cluttered ceiling of blank boards
     Phase241Market++; Phase220Market++;
     for(int seg220=0;seg220<8;seg220++){
      var cloth=Box("ShadeCloth",new Vector3(-5.69f+seg220*1.625f,8.35f,z-2.4f+st*4.8f), // p241 higher/narrower striped, no beige board
        new Vector3(1.30f,0.06f,0.58f),
        seg220%2==0?Cloth[(seg220+st+s2*2)%Cloth.Length]:new Color(.16f,.34f,.40f),parent,false);
      cloth.transform.localRotation=Quaternion.Euler(st%2==0?5f:-5f,0f,0f); } } }
   // laundry strung across the lane between the corner buildings (17A:
   // the souk lane gets the hawari treatment overhead, not just flags)
   foreach(float lz in new float[0]){ Phase242Market++; // p242 lane laundry removed: blank hanging panels cluttered cart frame top (Seif declutter)
    Vector3 la=new Vector3(-14.5f,8.5f,lz), lb=new Vector3(14.5f,8.2f,lz); // p241 raised out of frame top
    Vector3 lm=(la+lb)/2f+Vector3.down*0.45f;
    HBeam("LaneLaundryLine",la,lm,0.045f,HBlack,parent);
    HBeam("LaneLaundryLine",lm,lb,0.045f,HBlack,parent);
    for(int cl=0;cl<4;cl++){
     float t=(cl+0.5f)/4f;
     var lp=Vector3.Lerp(la,lb,t)+Vector3.down*(Mathf.Sin(t*Mathf.PI)*0.45f+0.46f);
     // p115 garment scale: p114 lane items 1.14x1.15m slabs overhead.
     // p37 cloth in 3 hanging strips with varied lengths/folds, not slabs
     Phase115Lane++;
     for(int fs=0;fs<3;fs++){
      var cloth=Box("LaneLaundry",lp+new Vector3(-0.30f+fs*0.30f,-(fs%2)*0.09f,(fs%2)*0.05f),
          new Vector3(0.24f,0.60f-(fs%2)*0.14f,0.04f),
          Color.Lerp(Cloth[(cl+(lz>0?3:0))%Cloth.Length],Canvas,0.22f),parent,false); // p241 smaller/saturated, no beige slab
      cloth.transform.localRotation=Quaternion.Euler((fs-1)*5f,0f,(cl%2==0?4f:-4f)+(fs-1)*3f); }
    }
   }
   // ahwa corner at the north end of the lane: tables, stools, big umbrella
   MarketUmbrella(parent,new Vector3(0,3.55f,27.5f),5.0f,ShopSign[7]); // p241 // p73
   Box("UmbPole",new Vector3(0,1.55f,27.5f),new Vector3(0.14f,3.1f,0.14f),new Color(.4f,.3f,.2f),parent,false);
   foreach(float tx in new[]{-4.2f,0f,4.2f}){
    Cyl("AhwaTable",new Vector3(tx,0.78f,27.5f),1.15f,0.07f,new Color(.75f,.75f,.72f),parent);
    Cyl("AhwaLeg",new Vector3(tx,0.38f,27.5f),0.14f,0.38f,new Color(.35f,.35f,.37f),parent);
    foreach(float sx in new[]{-1.05f,1.05f})
     Box("Stool",new Vector3(tx+sx,0.28f,27.5f),new Vector3(0.55f,0.56f,0.55f),new Color(.55f,.4f,.25f),parent,false);
    Sph("Teapot",new Vector3(tx,0.98f,27.5f),Vector3.one*0.16f,new Color(.85f,.85f,.87f),parent);
   }
   // entrance arch where the market street meets the city (both ends)
   if(bz==0||bz==blocksZ-1){ float gz=bz==0?-30f:30f; int outDir=bz==0?-1:1;
    // p201 hero market gate: ablaq pylons, stepped caps + mini domes,
    // double beam, gold-trimmed deep-teal sign (cream text was invisible
    // on the old white board), hanging lantern row. No lane clutter.
    Phase201Landmarks+=34;
    foreach(float px in new[]{-7.5f,7.5f}){
     Box("ArchPost",new Vector3(px,3.4f,gz),new Vector3(1.5f,6.8f,1.5f),Stone,parent,true);
     Box("ArchPostBase",new Vector3(px,0.55f,gz),new Vector3(2.1f,1.1f,2.1f),StoneD,parent,false);
     foreach(float by in new[]{2.1f,4.1f,5.9f})
      Box("ArchAblaq",new Vector3(px,by,gz),new Vector3(1.62f,0.62f,1.62f),StoneD,parent,false);
     Box("ArchCap",new Vector3(px,7.05f,gz),new Vector3(2.1f,0.5f,2.1f),DomeTeal,parent,false);
     Box("ArchCap2",new Vector3(px,7.5f,gz),new Vector3(1.6f,0.42f,1.6f),Stone,parent,false);
     SphHi("ArchDome",new Vector3(px,8.35f,gz),new Vector3(1.7f,1.35f,1.7f),DomeTeal,parent);
     Sph("ArchFinial",new Vector3(px,9.35f,gz),Vector3.one*0.42f,Gold,parent);
     Sph("Lantern",new Vector3(px,5.9f,gz+outDir*0.95f),Vector3.one*0.62f,LitGlass,parent); }
    Box("ArchBeam",new Vector3(0,6.9f,gz),new Vector3(17.4f,1.7f,1.05f),DomeTeal,parent,false);
    Box("ArchBeamTrim",new Vector3(0,7.82f,gz),new Vector3(17.6f,0.18f,1.15f),Gold,parent,false);
    Box("ArchBeamTrim",new Vector3(0,5.98f,gz),new Vector3(17.6f,0.18f,1.15f),Gold,parent,false);
    Box("ArchSign",new Vector3(0,6.9f,gz+outDir*0.58f),new Vector3(10.5f,1.45f,0.14f),new Color(.10f,.20f,.34f),parent,false);
    Box("ArchSign",new Vector3(0,6.9f,gz-outDir*0.58f),new Vector3(10.5f,1.45f,0.14f),new Color(.10f,.20f,.34f),parent,false);
    foreach(float lx in new[]{-5.4f,-2.7f,0f,2.7f,5.4f}){
     Beam("ArchLanternCord",new Vector3(lx,5.95f,gz),new Vector3(lx,5.45f,gz),0.045f,WoodD,parent);
     Sph("ArchLantern",new Vector3(lx,5.22f,gz),Vector3.one*0.5f,LitGlass,parent); }
    SignText(parent,"سوق الحارة",new Vector3(0,6.9f,gz+outDir*0.72f),outDir<0?0f:180f,1.0f,9.8f);
    SignText(parent,"سوق الحارة",new Vector3(0,6.9f,gz-outDir*0.72f),outDir<0?180f:0f,1.0f,9.8f); // 20A inner face too
    for(int f=0;f<7;f++) for(int fs=0;fs<2;fs++){ // p94 faded split pennants
     var flag=Box("Flag",new Vector3(-6f+f*2f-0.17f+fs*0.34f,5.92f-fs*0.08f,gz+(fs%2)*0.04f),
        new Vector3(0.32f,0.72f-fs*0.14f,0.05f),
        Color.Lerp(Cloth[f%Cloth.Length],Canvas,0.32f),parent,false);
     flag.transform.localRotation=Quaternion.Euler(0f,0f,9f+(fs%2)*6f); }
   }
   // corner buildings at hero quality: shops face the lane and the street
   int mCloth=rng.Next(Cloth.Length), mGoods=rng.Next(Goods.Length), mShut=rng.Next(Shutter.Length);
   var mNames=new List<string>(DistrictShops[1]);
   string MShop(){ int k=rng.Next(mNames.Count); string n=mNames[k]; mNames.RemoveAt(k); return n; }
   Color MSign(){ var idx=DistrictSignIdx[1]; return ShopSign[idx[rng.Next(idx.Length)]]; }
   for(int i=0;i<2;i++) for(int j=0;j<2;j++){
    int sx=i==0?-1:1, sz=j==0?-1:1;
    HeroBuilding(parent,rng,new HeroSpec{
     x=sx*22.5f, z=sz*21.5f, w=16f, d=15f, floors=4+rng.Next(0,3),
     floorH=3.0f+(float)rng.NextDouble()*0.2f,
     body=DistrictFacade[1][rng.Next(4)], trim=DistrictTrim[1][rng.Next(2)],
     paint=DistrictPaint[1][rng.Next(3)],
     shopZ=MShop(), shopX=MShop(), signZ=MSign(), signX=MSign(),
     setback=rng.NextDouble()<0.35, enclosed=rng.NextDouble()<0.5,
     district=1, detail=0.6f, faceX=-sx, faceZ=sz,
     clothOff=mCloth, goodsOff=mGoods, shutOff=mShut,
     textZ=i==j, textX=true,
     closedZ=rng.NextDouble()<0.06, closedX=rng.NextDouble()<0.06,
     style=rng.Next(4)});
   }
   HeroSidewalks(parent,rng,1,0.6f,true,bz%2==0);
   DistrictProps(parent,rng,1,mCloth,mGoods);
  }


  // p211 district gateway totems: accent board + name on both faces at
  // the four entries a rider actually crosses (centre intersection
  // corners + east of the market strip). Few merged boxes + 8 sign
  // texts; no clutter, they replace nothing and block no lane.
  void DistrictGateways(){
   var root=new GameObject("DistrictGateways"); root.transform.SetParent(transform,false);
   chunks.Add(root.transform); BeginBatch(root.transform);
   void Totem(int d,Vector3 pos,float rotY){
    var acc=Districts.Accent[d];
    // p233: board raised+shrunk (3.6x1.0@3.35 -> 2.9x0.85@3.95) so it
    // reads over the rider's head and never walls the chase camera at
    // the intersection corners; post slimmer, same palette/count.
    var post=Box("DistrictPost",pos+Vector3.up*1.95f,new Vector3(.24f,3.9f,.24f),HMetal,root.transform,true);
    post.transform.localRotation=Quaternion.Euler(0f,rotY,0f);
    var board=Box("DistrictBoard",pos+Vector3.up*3.95f,new Vector3(2.9f,.85f,.16f),acc,root.transform,false);
    board.transform.localRotation=Quaternion.Euler(0f,rotY,0f);
    var trim=Box("DistrictBoardTrim",pos+Vector3.up*4.43f,new Vector3(3.05f,.12f,.22f),HWhite,root.transform,false);
    trim.transform.localRotation=Quaternion.Euler(0f,rotY,0f);
    Vector3 n=new Vector3(Mathf.Sin(rotY*Mathf.Deg2Rad),0f,Mathf.Cos(rotY*Mathf.Deg2Rad));
    SignText(root.transform,Districts.Names[d],pos+Vector3.up*3.95f+n*0.12f,rotY+180f,0.52f,2.65f);
    SignText(root.transform,Districts.Names[d],pos+Vector3.up*3.95f-n*0.12f,rotY,0.52f,2.65f);
   }
   Totem(0,new Vector3(-12.5f,0f,-12.5f),45f);   // حارة النور SW corner
   Totem(2,new Vector3(-12.5f,0f,12.5f),135f);   // كورنيش النيل NW corner
   Totem(1,new Vector3(12.5f,0f,-12.5f),-45f);   // سوق البركة SE of centre
   Totem(3,new Vector3(90.5f,0f,12.5f),-135f);   // الحي الجديد east of market strip
   EndBatch();
  }

  // ---- landmarks (Phase 7A) ---------------------------------------------------
  // Shared landmark palette (quantized like the rest: a handful of materials).
  static readonly Color Stone=new Color(.90f,.81f,.65f), StoneD=new Color(.66f,.56f,.43f),
   DomeTeal=new Color(.06f,.36f,.32f), Gold=new Color(1f,.72f,.18f), // p201 landmark contrast: ivory stone, deep teal, bright gold
   WaterC=new Color(.01f,.16f,.20f), WaterL=new Color(.38f,.58f,.55f), // p198 deeper teal Nile + bright current
   Paving=new Color(.465f,.445f,.405f), RailGreen=new Color(.20f,.35f,.32f), // p196 corniche stone down
   Field=new Color(.36f,.42f,.27f), FieldD=new Color(.26f,.34f,.22f), // p80 dry field greens, p79 saturated blobs
   Reed=new Color(.35f,.51f,.31f), DarkGlass=new Color(.30f,.40f,.47f), // p113 sky glass, p112 dark slabs
   LitGlass=new Color(.98f,.78f,.42f), Wood=new Color(.55f,.40f,.25f),
   WoodD=new Color(.42f,.30f,.19f), Canvas=new Color(.96f,.93f,.85f);

  // Mosque on its own block: walled courtyard (south gate), prayer hall with
  // arched windows, teal dome on a windowed drum, corner turrets, ablution
  // fountain, and a ~36m minaret with two balconies as the skyline marker.
  void Mosque(Transform parent,System.Random rng){
   float e=blockSize/2f;
   Box("Court",new Vector3(0,0.06f,0),new Vector3(blockSize-2f,0.12f,blockSize-2f),
       new Color(.72f,.66f,.56f),parent,false);
   for(int i=0;i<7;i++) Box("CourtBand",new Vector3(-27f+i*9f,0.13f,0),
       new Vector3(0.5f,0.03f,blockSize-4f),StoneD,parent,false);
   // p201 hero courtyard: teal/stone processional path gate->portal with
   // diamond inlays + medallion (was one pale empty slab in p200 shot)
   Phase201Landmarks+=24;
   Box("CourtPath",new Vector3(0,0.145f,-19f),new Vector3(8.2f,0.04f,26f),DomeTeal,parent,false);
   Box("CourtPathIn",new Vector3(0,0.16f,-19f),new Vector3(6.4f,0.04f,25f),StoneD,parent,false);
   for(int i=0;i<6;i++){ var dia=Box("CourtDiamond",new Vector3(0,0.19f,-29f+i*4.2f),
       new Vector3(1.15f,0.04f,1.15f),i%2==0?DomeTeal:Gold,parent,false);
    dia.transform.localRotation=Quaternion.Euler(0f,45f,0f); }
   CylHi("CourtMedallion",new Vector3(0,0.17f,-19f),5.2f,0.035f,DomeTeal,parent);
   CylHi("CourtMedallionIn",new Vector3(0,0.20f,-19f),3.6f,0.035f,Gold,parent);
   CylHi("CourtMedallionCore",new Vector3(0,0.23f,-19f),2.0f,0.035f,DomeTeal,parent);
   // perimeter wall with stepped merlons; south side leaves an 8m gate gap
   void Wall(Vector3 pos,Vector3 size){ Box("CourtWall",pos,size,Stone,parent,true);
    Box("WallCoping",pos+Vector3.up*(size.y/2f+0.12f),new Vector3(size.x+0.3f,0.24f,size.z+0.3f),StoneD,parent,false); }
   Wall(new Vector3(0,1.1f,e-0.4f),new Vector3(blockSize,2.2f,0.8f));
   Wall(new Vector3(-e+0.4f,1.1f,0),new Vector3(0.8f,2.2f,blockSize));
   Wall(new Vector3(e-0.4f,1.1f,0),new Vector3(0.8f,2.2f,blockSize));
   Wall(new Vector3(-(4f+(e-4f)/2f),1.1f,-e+0.4f),new Vector3(e-4f,2.2f,0.8f));
   Wall(new Vector3(4f+(e-4f)/2f,1.1f,-e+0.4f),new Vector3(e-4f,2.2f,0.8f));
   for(int i=0;i<15;i++){ float t=-28f+i*4f; // merlons (شرفات) north + south walls
    Box("Merlon",new Vector3(t,2.75f,e-0.4f),new Vector3(1.1f,0.85f,0.7f),Stone,parent,false);
    if(Mathf.Abs(t)>5f) Box("Merlon",new Vector3(t,2.75f,-e+0.4f),new Vector3(1.1f,0.85f,0.7f),Stone,parent,false); }
   // gate portal + name sign, facing the street to the south
   foreach(float px in new[]{-4.6f,4.6f}){
    Box("GatePylon",new Vector3(px,3.1f,-e+0.4f),new Vector3(1.8f,6.2f,1.6f),Stone,parent,true);
    SphHi("GateDome",new Vector3(px,6.7f,-e+0.4f),new Vector3(1.9f,1.5f,1.9f),DomeTeal,parent);
    Sph("Lantern",new Vector3(px*0.72f,4.6f,-e-0.5f),Vector3.one*0.55f,LitGlass,parent); }
   Box("GateLintel",new Vector3(0,5.9f,-e+0.4f),new Vector3(11f,1.3f,1.3f),DomeTeal,parent,false);
   Box("GateSign",new Vector3(0,5.9f,-e-0.32f),new Vector3(8.2f,1.2f,0.14f),DomeTeal,parent,false); // p201 cream text on deep teal (was white-on-white, invisible)
   Box("GateSignTrim",new Vector3(0,6.56f,-e-0.34f),new Vector3(8.4f,0.12f,0.16f),Gold,parent,false);
   Box("GateSignTrim",new Vector3(0,5.24f,-e-0.34f),new Vector3(8.4f,0.12f,0.16f),Gold,parent,false);
   Phase201Landmarks+=3;
   SignText(parent,"مسجد النور",new Vector3(0,5.9f,-e-0.45f),0f,0.72f,7f);
   // prayer hall
   float hz=9f, hh=11f;
   Box("Hall",new Vector3(0,hh/2f,hz),new Vector3(36f,hh,24f),Stone,parent,true);
   Box("HallPlinth",new Vector3(0,0.5f,hz),new Vector3(36.6f,1f,24.6f),StoneD,parent,false);
   Box("HallCornice",new Vector3(0,hh+0.25f,hz),new Vector3(37.2f,0.5f,25.2f),StoneD,parent,false);
   Box("HallRoof",new Vector3(0,hh+0.55f,hz),new Vector3(35f,0.18f,23f),new Color(.48f,.44f,.40f),parent,false);
   // p201 ablaq striped stone bands round the hall + teal tile frieze
   Phase201Landmarks+=18;
   foreach(float by in new[]{2.2f,8.6f}){
    Box("AblaqBand",new Vector3(0,by,hz-12.08f),new Vector3(36.2f,0.85f,0.18f),StoneD,parent,false);
    Box("AblaqBand",new Vector3(0,by,hz+12.08f),new Vector3(36.2f,0.85f,0.18f),StoneD,parent,false);
    Box("AblaqBand",new Vector3(-18.08f,by,hz),new Vector3(0.18f,0.85f,24.2f),StoneD,parent,false);
    Box("AblaqBand",new Vector3(18.08f,by,hz),new Vector3(0.18f,0.85f,24.2f),StoneD,parent,false); }
   Box("TileFrieze",new Vector3(0,10.15f,hz-12.1f),new Vector3(36.3f,0.7f,0.2f),DomeTeal,parent,false);
   for(int i=0;i<12;i++) Box("FriezeDiamond",new Vector3(-16.5f+i*3f,10.15f,hz-12.24f),
       new Vector3(0.55f,0.55f,0.08f),Gold,parent,false).transform.localRotation=Quaternion.Euler(0f,0f,45f);
   for(int i=0;i<9;i++){ float t=-16f+i*4f;
    Box("Merlon",new Vector3(t,hh+1.05f,hz-11.6f),new Vector3(1.2f,0.9f,0.7f),Stone,parent,false);
    Box("Merlon",new Vector3(t,hh+1.05f,hz+11.6f),new Vector3(1.2f,0.9f,0.7f),Stone,parent,false); }
   // arched windows: frame + tall glass + arch cap, some lit
   void ArchWin(Vector3 pos,bool side){
    var frame=side?new Vector3(0.18f,5.2f,2.1f):new Vector3(2.1f,5.2f,0.18f);
    Box("WinFrame",pos,frame,StoneD,parent,false);
    Phase113Glass++; Color glass=rng.NextDouble()<0.55?LitGlass:DarkGlass; // p201 warmer mosque windows day/golden/night
    Box("ArchWindow",pos+(side?new Vector3(Mathf.Sign(pos.x)*0.08f,0,0):new Vector3(0,0,-0.08f)),
        side?new Vector3(0.18f,4.6f,1.6f):new Vector3(1.6f,4.6f,0.18f),glass,parent,false);
    Sph("WinArch",pos+Vector3.up*2.6f,side?new Vector3(0.3f,1.6f,1.6f):new Vector3(1.6f,1.6f,0.3f),glass,parent); }
   foreach(float wx in new[]{-14f,-7f,7f,14f}) ArchWin(new Vector3(wx,5.6f,hz-12.05f),false);
   foreach(float wz in new[]{hz-7f,hz,hz+7f}){
    ArchWin(new Vector3(-18.05f,5.6f,wz),true); ArchWin(new Vector3(18.05f,5.6f,wz),true); }
   // entrance portal (pishtaq) on the south face
   Box("Portal",new Vector3(0,4.6f,hz-12.7f),new Vector3(8.5f,9.2f,1.6f),StoneD,parent,true);
   Box("PortalArch",new Vector3(0,4.1f,hz-13.55f),new Vector3(4.6f,7.4f,0.2f),DomeTeal,parent,false);
   SphHi("PortalArchTop",new Vector3(0,7.8f,hz-13.55f),new Vector3(4.6f,2.6f,0.35f),DomeTeal,parent);
   Box("MosqueDoor",new Vector3(0,2.6f,hz-13.68f),new Vector3(3.4f,5.2f,0.18f),WoodD,parent,false);
   Box("DoorSplit",new Vector3(0,2.6f,hz-13.8f),new Vector3(0.14f,5.2f,0.06f),Gold,parent,false);
   Box("PortalBand",new Vector3(0,9.55f,hz-13.2f),new Vector3(8.9f,0.7f,0.5f),DomeTeal,parent,false);
   for(int i=0;i<5;i++) Box("BandBar",new Vector3(-3.2f+i*1.6f,9.55f,hz-13.5f),
       new Vector3(0.9f,0.4f,0.06f),Gold,parent,false);
   Box("ShoeRack",new Vector3(5.6f,0.55f,hz-13.2f),new Vector3(2.6f,1.1f,0.7f),Wood,parent,false);
   // dome on a windowed drum + gold finial
   CylHi("Drum",new Vector3(0,hh+2.0f,hz),17f,1.5f,Stone,parent);
   for(int i=0;i<8;i++){ float a=i/8f*Mathf.PI*2f;
    var dw=Box("DrumWindow",new Vector3(Mathf.Cos(a)*8.45f,hh+2.0f,hz+Mathf.Sin(a)*8.45f),
        new Vector3(1.3f,2.0f,0.18f),i%3==0?LitGlass:DarkGlass,parent,false);
    dw.transform.localRotation=Quaternion.Euler(0f,90f-a*Mathf.Rad2Deg,0f); }
   CylHi("DrumRing",new Vector3(0,hh+3.6f,hz),18f,0.28f,StoneD,parent);
   SphHi("Dome",new Vector3(0,hh+4.6f,hz),new Vector3(17.5f,11f,17.5f),DomeTeal,parent);
   // p201 dome ribs: gold meridian ribs so the dome reads modelled,
   // not one flat green hemisphere (p200 mosque shot)
   Phase201Landmarks+=16;
   for(int i=0;i<12;i++){ float a=i/12f*Mathf.PI*2f;
    Beam("DomeRib",new Vector3(Mathf.Cos(a)*8.55f,hh+3.9f,hz+Mathf.Sin(a)*8.55f),
        new Vector3(Mathf.Cos(a)*2.2f,hh+9.3f,hz+Mathf.Sin(a)*2.2f),0.34f,Gold,parent); }
   CylHi("DomeBaseRing",new Vector3(0,hh+3.75f,hz),18.2f,0.22f,Gold,parent);
   Cyl("Finial",new Vector3(0,hh+10.6f,hz),0.22f,1.1f,Gold,parent);
   Sph("FinialBall",new Vector3(0,hh+11.0f,hz),Vector3.one*0.85f,Gold,parent);
   Sph("FinialBall",new Vector3(0,hh+11.9f,hz),Vector3.one*0.55f,Gold,parent);
   // p201 gold crescent over the dome: arc of small gold beads
   Phase201Landmarks+=9;
   for(int i=0;i<9;i++){ float a=Mathf.Lerp(-2.25f,2.25f,i/8f);
    Sph("Crescent",new Vector3(Mathf.Sin(a)*1.05f,hh+13.15f-Mathf.Cos(a)*1.05f,hz),
        Vector3.one*0.42f,Gold,parent); }
   // corner turrets with mini domes
   foreach(float tx in new[]{-16.5f,16.5f}) foreach(float tz in new[]{hz-10.5f,hz+10.5f}){
    CylHi("Turret",new Vector3(tx,hh+1.6f,tz),3.2f,1.6f,Stone,parent);
    SphHi("TurretDome",new Vector3(tx,hh+3.6f,tz),new Vector3(3.6f,2.8f,3.6f),DomeTeal,parent);
    Sph("TurretBall",new Vector3(tx,hh+5.2f,tz),Vector3.one*0.45f,Gold,parent); }
   // minaret (مئذنة): square base, two balconies, stacked conical cap
   float mx=24.5f, mz=19f;
   Box("MinaretBase",new Vector3(mx,7f,mz),new Vector3(5.2f,14f,5.2f),Stone,parent,true);
   Phase201Landmarks+=12; // p201 minaret ablaq stripes
   foreach(float by in new[]{3.4f,7.4f,11.4f}){
    Box("MinaretAblaq",new Vector3(mx,by,mz-2.66f),new Vector3(5.35f,1.05f,0.14f),StoneD,parent,false);
    Box("MinaretAblaq",new Vector3(mx,by,mz+2.66f),new Vector3(5.35f,1.05f,0.14f),StoneD,parent,false);
    Box("MinaretAblaq",new Vector3(mx-2.66f,by,mz),new Vector3(0.14f,1.05f,5.35f),StoneD,parent,false);
    Box("MinaretAblaq",new Vector3(mx+2.66f,by,mz),new Vector3(0.14f,1.05f,5.35f),StoneD,parent,false); }
   Box("MinaretPlinth",new Vector3(mx,0.6f,mz),new Vector3(6f,1.2f,6f),StoneD,parent,false);
   for(int i=0;i<3;i++) Box("MinaretWin",new Vector3(mx,4f+i*4f,mz-2.68f),
       new Vector3(0.9f,1.9f,0.16f),i==1?LitGlass:DarkGlass,parent,false);
   Box("MinaretDoor",new Vector3(mx,1.5f,mz-2.68f),new Vector3(1.6f,3f,0.18f),WoodD,parent,false);
   void Balcony(float y,float r){
    Phase201Landmarks+=3; // p201 muqarnas corbel tiers under each balcony
    CylHi("Muqarnas",new Vector3(mx,y-0.55f,mz),r*1.55f,0.28f,StoneD,parent);
    CylHi("Muqarnas",new Vector3(mx,y-0.95f,mz),r*1.25f,0.28f,DomeTeal,parent);
    CylHi("Muqarnas",new Vector3(mx,y-1.35f,mz),r*0.95f,0.28f,StoneD,parent);
    CylHi("Balcony",new Vector3(mx,y,mz),r*2f,0.3f,StoneD,parent);
    CylHi("BalconyRail",new Vector3(mx,y+1.15f,mz),r*2f,0.09f,RailGreen,parent);
    for(int i=0;i<10;i++){ float a=i/10f*Mathf.PI*2f;
     Box("RailPost",new Vector3(mx+Mathf.Cos(a)*(r-0.12f),y+0.6f,mz+Mathf.Sin(a)*(r-0.12f)),
         new Vector3(0.13f,1.1f,0.13f),RailGreen,parent,false); } }
   Balcony(14.3f,3.6f);
   CylHi("MinaretShaft",new Vector3(mx,20.5f,mz),3.1f,6f,Stone,parent); // 14.5..26.5
   Cyl("ShaftRing",new Vector3(mx,17.5f,mz),3.7f,0.22f,DomeTeal,parent);
   for(int i=0;i<4;i++){ float a=i/4f*Mathf.PI*2f+0.4f;
    Box("ShaftWin",new Vector3(mx+Mathf.Cos(a)*1.58f,22.5f,mz+Mathf.Sin(a)*1.58f),
        new Vector3(0.7f,1.6f,0.14f),LitGlass,parent,false); }
   Balcony(26.8f,2.7f);
   CylHi("MinaretTop",new Vector3(mx,29.6f,mz),2.3f,2.4f,Stone,parent); // 27.2..32
   CylHi("MinaretCap",new Vector3(mx,32.9f,mz),3.3f,0.85f,DomeTeal,parent);
   Cyl("MinaretCap",new Vector3(mx,34.3f,mz),2.2f,0.8f,DomeTeal,parent);
   Cyl("MinaretCap",new Vector3(mx,35.6f,mz),1.1f,0.75f,DomeTeal,parent);
   Cyl("Finial",new Vector3(mx,36.9f,mz),0.16f,0.8f,Gold,parent);
   Sph("FinialBall",new Vector3(mx,37.3f,mz),Vector3.one*0.6f,Gold,parent);
   // ablution fountain (ميضأة) + courtyard palms, benches, lamps
   float fx=-19f, fz=-15f;
   CylHi("Fountain",new Vector3(fx,0.55f,fz),7.5f,0.55f,StoneD,parent);
   CylHi("FountainWater",new Vector3(fx,1.12f,fz),6.6f,0.06f,WaterL,parent);
   Cyl("FountainCol",new Vector3(fx,2.2f,fz),0.7f,1.1f,Stone,parent);
   SphHi("FountainDome",new Vector3(fx,4.1f,fz),new Vector3(4.6f,3f,4.6f),DomeTeal,parent);
   Sph("FinialBall",new Vector3(fx,5.9f,fz),Vector3.one*0.45f,Gold,parent);
   for(int i=0;i<6;i++){ float a=i/6f*Mathf.PI*2f;
    Box("Tap",new Vector3(fx+Mathf.Cos(a)*3.85f,0.85f,fz+Mathf.Sin(a)*3.85f),
        new Vector3(0.22f,0.5f,0.22f),Gold,parent,false); }
   Palm(parent,rng,-26f,24f); Palm(parent,rng,26f,-24f);
   Palm(parent,rng,-26f,-24f); Palm(parent,rng,13f,-20f);
   foreach(float bx2 in new[]{-11f,11f}){
    Box("Bench",new Vector3(bx2,0.5f,-19f),new Vector3(2.8f,0.16f,0.75f),Wood,parent,false);
    Box("BenchLeg",new Vector3(bx2-1.2f,0.25f,-19f),new Vector3(0.16f,0.5f,0.65f),RailGreen,parent,false);
    Box("BenchLeg",new Vector3(bx2+1.2f,0.25f,-19f),new Vector3(0.16f,0.5f,0.65f),RailGreen,parent,false); }
   foreach(float lx in new[]{-14f,14f}){
    Box("LampPost",new Vector3(lx,2.6f,-12f),new Vector3(0.22f,5.2f,0.22f),RailGreen,parent,false);
    Sph("LampGlobe",new Vector3(lx,5.5f,-12f),Vector3.one*0.65f,LitGlass,parent); }
  }

  // Corniche + Nile (north edge), canal (east edge) and its bridge. Every
  // segment is a chunk in `chunks`, so ChunkCuller + CombineChunk apply as-is.
  void Landmarks(System.Random rng,float pitch,float totalX,float totalZ){
   var rig=new GameObject("Feluccas").AddComponent<FeluccaRig>();
   for(int i=0;i<=blocksX;i++){ // 8 corniche segments + canal-mouth corner
    var chunk=new GameObject($"Corniche_{i}"); chunk.transform.SetParent(transform,false);
    chunk.transform.position=new Vector3(-totalX/2+pitch/2+i*pitch,0,totalZ/2+24f);
    chunks.Add(chunk.transform); BeginBatch(chunk.transform);
    CornicheChunk(chunk.transform,rng,i,rig); EndBatch();
   }
   for(int seg=0;seg<blocksZ;seg++){
    var chunk=new GameObject($"Canal_{seg}"); chunk.transform.SetParent(transform,false);
    chunk.transform.position=new Vector3(totalX/2+40f,0,-totalZ/2+pitch/2+seg*pitch);
    chunks.Add(chunk.transform); BeginBatch(chunk.transform);
    CanalChunk(chunk.transform,rng,-totalZ/2+pitch/2+seg*pitch); EndBatch();
   }
   var bridge=new GameObject("Bridge"); bridge.transform.SetParent(transform,false);
   bridge.transform.position=new Vector3(totalX/2+40f,0,0); chunks.Add(bridge.transform);
   BeginBatch(bridge.transform); Bridge(bridge.transform,rng); EndBatch();
  }

  // One 78m corniche segment: promenade, railing over the embankment, Nile
  // water with current streaks, far bank with palms/houses, feluccas.
  // Segment 8 is the canal mouth: promenade interrupted, footbridge across.
  void CornicheChunk(Transform parent,System.Random rng,int i,FeluccaRig rig){
   bool mouth=i==blocksX;
   Box("NileWater",new Vector3(0,0f,48f),new Vector3(78f,0.1f,92f),WaterC,parent,false);
   // p34: denser, shorter current/sparkle streaks (7 long bars read as
   // white planks floating on flat blue in the phase-33 corniche shot)
   // p36 depth bands: dark near bank, teal mid-river, pale far shore --
   // one flat blue sheet read as a swimming pool in the p35 shot
   Box("WaterBand",new Vector3(0,0.055f,14f),new Vector3(78f,0.02f,26f),new Color(.008f,.13f,.17f),parent,false); // p198
   Box("WaterBand",new Vector3(0,0.06f,46f),new Vector3(78f,0.02f,38f),new Color(.015f,.20f,.23f),parent,false); // p198
   Box("WaterBand",new Vector3(0,0.065f,80f),new Vector3(78f,0.02f,30f),new Color(.022f,.22f,.235f),parent,false); // p247 far band closer to mid
   // p78 broken band edges: staggered overlap strips so the three depth
   // bands stop reading as three flat rectangles with ruler-straight seams
   for(int s=0;s<16;s++){ float bx=-36f+s*4.8f+(float)(rng.NextDouble()-.5)*2f;
    Box("WaterBandEdge",new Vector3(bx,0.062f,27f+(float)(rng.NextDouble()-.5)*3f),
        new Vector3(3.4f+(float)rng.NextDouble()*2.4f,0.02f,2.6f),new Color(.015f,.20f,.23f),parent,false); // p198
    Box("WaterBandEdge",new Vector3(bx+2f,0.068f,65f+(float)(rng.NextDouble()-.5)*3f),
        new Vector3(3.4f+(float)rng.NextDouble()*2.4f,0.02f,2.6f),new Color(.03f,.26f,.27f),parent,false); } // p198
   for(int s=0;s<55;s++){ Phase247Corniche++; Box("Current",new Vector3((float)(rng.NextDouble()-.5)*72f,0.08f,
       5f+(float)rng.NextDouble()*82f),new Vector3(0.5f+(float)rng.NextDouble()*1.1f,0.025f,0.11f),WaterL,parent,false); }
   // p78 dark current lanes: depth variation the pale streaks alone lacked
   for(int s=0;s<22;s++) Box("CurrentDark",new Vector3((float)(rng.NextDouble()-.5)*70f,0.078f,
       6f+(float)rng.NextDouble()*80f),new Vector3(1.6f+(float)rng.NextDouble()*3.2f,0.02f,0.5f),
       new Color(.01f,.09f,.11f),parent,false);
   for(int s=0;s<10;s++) Box("Foam",new Vector3(-35f+s*7.8f+(float)(rng.NextDouble()-.5)*2f,0.085f,2.6f),
       new Vector3(2.6f+(float)rng.NextDouble()*2.2f,0.025f,0.34f),new Color(.55f,.68f,.64f),parent,false); // p247 foam softer, was white planks
   for(int s=0;s<7;s++) Box("Reflection",new Vector3(-30f+s*10f+(float)(rng.NextDouble()-.5)*3f,0.075f,84f),
       new Vector3(0.7f,0.025f,9f),new Color(.30f,.44f,.40f),parent,false); // p78 far-bank reflection darker
   // p55 sun-glitter lane: short bright dashes along a diagonal band
   // (phase54-corniche water was one flat sheet despite the streaks)
   for(int s=0;s<34;s++){ float gz=6f+s*2.6f+(float)(rng.NextDouble()-.5)*2f; // p78 denser shorter glitter lane
    Box("Glitter",new Vector3(-24f+gz*0.42f+(float)(rng.NextDouble()-.5)*8f,0.09f,gz),
       new Vector3(0.45f+(float)rng.NextDouble()*1.0f,0.025f,0.11f),
       new Color(.58f,.70f,.64f),parent,false); }
   // p55 segmented pale stone course along the embankment lip, so the
   // water edge reads built, not a colour boundary
   for(int s=0;s<13;s++) Box("EmbankCourse",new Vector3(-36f+s*6f,0.44f,0.35f),
       new Vector3(5.7f,0.14f,0.9f),s%2==0?Stone:StoneD,parent,false);
   // p34 far bank village: striped field plots, a dirt track, a palm
   // grove and a row of varied houses with windows/roofs (was one flat
   // green strip + 2 palms + a single pale box = cardboard horizon)
   for(int f=0;f<6;f++) Box("FarField",new Vector3(-32.5f+f*13f,0.1f,97f),
       new Vector3(13f,1.2f,15f),f%2==0?Field:FieldD,parent,false);
   Box("FarTrack",new Vector3(0,0.72f,92.5f),new Vector3(78f,0.06f,2.2f),
       new Color(.66f,.55f,.42f),parent,false);
   for(int f=0;f<7;f++) Palm(parent,rng,-33f+f*11f+(float)(rng.NextDouble()-.5)*4f,
       93.5f+(float)rng.NextDouble()*5f);
   for(int h=0;h<5;h++){ float hx=-30f+h*15f+(float)(rng.NextDouble()-.5)*3f;
    float hw=8f+(float)rng.NextDouble()*4f, hh=3.6f+(float)rng.NextDouble()*3.2f;
    Color hc=h%3==0?Stone:h%3==1?Canvas:StoneD;
    Box("FarHouse",new Vector3(hx,0.7f+hh/2f,101f),new Vector3(hw,hh,7f),hc,parent,false);
    Box("FarRoof",new Vector3(hx,0.85f+hh,101f),new Vector3(hw+0.7f,0.35f,7.7f),
        h%2==0?WoodD:DomeTeal,parent,false);
    for(int w=0;w<3;w++) Box("FarWindow",new Vector3(hx-hw/3f+w*hw/3f,1.6f+hh*0.35f,97.4f),
        new Vector3(1.0f,1.3f,0.15f),DarkGlass,parent,false);
    // p55 upper window row + shutters: one window row read as a
    // cardboard strip on the far bank (phase54-corniche)
    for(int w=0;w<3;w++){ Box("FarWindowUp",new Vector3(hx-hw/3f+w*hw/3f,0.7f+hh*0.78f,97.4f),
        new Vector3(0.9f,1.1f,0.15f),DarkGlass,parent,false);
     Box("FarShutter",new Vector3(hx-hw/3f+w*hw/3f-0.75f,0.7f+hh*0.78f,97.42f),
        new Vector3(0.4f,1.1f,0.12f),h%2==0?DomeTeal:WoodD,parent,false); }
    Box("FarDoor",new Vector3(hx,1.7f,97.4f),new Vector3(1.1f,2.0f,0.15f),WoodD,parent,false);
    Box("FarAwning",new Vector3(hx,2.85f,97.1f),new Vector3(2.2f,0.12f,0.9f),h%2==0?DomeTeal:Gold,parent,false);
    Cyl("FarTank",new Vector3(hx+hw*0.28f,1.35f+hh,101f),1.1f,0.55f,StoneD,parent); }
   // p36 second village row + round shade trees: one row of flat boxes
   // on the horizon read as cardboard cut-outs in the p35 shot
   for(int h=0;h<4;h++){ float hx=-26f+h*17f+(float)(rng.NextDouble()-.5)*4f;
    float hw=9f+(float)rng.NextDouble()*4f, hh=5f+(float)rng.NextDouble()*3.5f;
    Box("FarHouse2",new Vector3(hx,0.7f+hh/2f,109f),new Vector3(hw,hh,7f),h%2==0?StoneD:Canvas,parent,false);
    Box("FarRoof2",new Vector3(hx,0.85f+hh,109f),new Vector3(hw+0.7f,0.35f,7.7f),new Color(.62f,.38f,.28f),parent,false);
    for(int w=0;w<3;w++) Box("FarWindow2",new Vector3(hx-hw/3f+w*hw/3f,2f+hh*0.4f,105.4f),
        new Vector3(1.0f,1.3f,0.15f),DarkGlass,parent,false); }
   for(int tr2=0;tr2<6;tr2++){ float tx2=-34f+tr2*13.5f+(float)(rng.NextDouble()-.5)*4f;
    Box("FarTrunk",new Vector3(tx2,2.2f,95f),new Vector3(0.45f,3.4f,0.45f),WoodD,parent,false);
    Phase220Trees++; // p220 far trees: two smooth balls -> uneven flattened clumps, varied greens
    Sph("FarTree",new Vector3(tx2-0.9f,4.7f,95f),new Vector3(2.7f,1.7f,2.4f),FieldD,parent);
    Sph("FarTree",new Vector3(tx2+1.0f,5.3f,95f),new Vector3(2.4f,1.6f,2.2f),Field,parent);
    Sph("FarTree",new Vector3(tx2+0.1f,6.0f,95f),new Vector3(1.9f,1.3f,1.8f),tr2%2==0?Field:FieldD,parent);
    Sph("FarTree",new Vector3(tx2-1.7f,5.5f,95.4f),new Vector3(1.5f,1.1f,1.4f),Field,parent); }
   for(int f=0;f<12;f++) Box("CropLine",new Vector3(-35.75f+f*6.5f,0.74f,97f),
       new Vector3(0.5f,0.08f,14f),f%2==0?FieldD:Reed,parent,false);
   if(i%3==1){ // village minaret on the far bank
    Box("FarMinaret",new Vector3(24f,7f,102f),new Vector3(1.8f,13f,1.8f),Stone,parent,false);
    Cyl("FarMinaretTop",new Vector3(24f,14.6f,102f),2.2f,1.6f,DomeTeal,parent);
    Sph("FarMinaretBall",new Vector3(24f,16.6f,102f),Vector3.one*0.5f,Gold,parent); }
   // p34 reeds + moored rowboats along the near embankment
   for(int r2=0;r2<8;r2++){ float rx=-34f+r2*9.5f+(float)(rng.NextDouble()-.5)*3f;
    Box("Reeds",new Vector3(rx,0.55f,3.2f),new Vector3(0.8f,1.8f,0.8f),Reed,parent,false);
    Box("Reeds",new Vector3(rx+0.7f,0.4f,3.8f),new Vector3(0.55f,1.3f,0.55f),FieldD,parent,false); }
   for(int b=0;b<2;b++){ float bx2=-20f+b*38f+(float)(rng.NextDouble()-.5)*6f;
    var boat=new GameObject("Rowboat"); boat.transform.SetParent(parent,false);
    boat.transform.localPosition=new Vector3(bx2,0.12f,6.5f);
    boat.transform.localRotation=Quaternion.Euler(0f,(float)(rng.NextDouble()-.5)*24f,0f);
    var bt=boat.transform;
    Box("RowHull",new Vector3(0,0.3f,0),new Vector3(4.6f,0.6f,1.5f),b==0?DomeTeal:WoodD,bt,false);
    Box("RowDeck",new Vector3(0,0.62f,0),new Vector3(4.2f,0.12f,1.25f),Wood,bt,false);
    Box("RowBench",new Vector3(-0.9f,0.78f,0),new Vector3(0.5f,0.12f,1.2f),Wood,bt,false);
    Box("RowBench",new Vector3(1.1f,0.78f,0),new Vector3(0.5f,0.12f,1.2f),Wood,bt,false);
    Beam("Oar",new Vector3(0.2f,0.8f,0.5f),new Vector3(1.8f,0.35f,2.2f),0.07f,WoodD,bt); }
   if(mouth){ // canal flows through here into the Nile
    Box("Promenade",new Vector3(-26f,0.09f,-8f),new Vector3(26f,0.18f,16f),Paving,parent,false);
    Box("Promenade",new Vector3(26f,0.09f,-8f),new Vector3(26f,0.18f,16f),Paving,parent,false);
    Box("CanalWater",new Vector3(0,0f,-13f),new Vector3(24f,0.1f,30f),WaterC,parent,false);
    foreach(float bx in new[]{-12.8f,12.8f}) // canal bank walls up to the mouth
     Box("BankWall",new Vector3(bx,0.35f,-15f),new Vector3(1.2f,1.1f,18f),StoneD,parent,true);
    // arched footbridge over the canal mouth, deck segments rideable on foot
    for(int s=0;s<7;s++){ float x=-15f+s*5f, y=0.55f+1.5f*(1f-Mathf.Pow(x/17.5f,2f));
     var deck=Box("Footbridge",new Vector3(x,y,-8f),new Vector3(5.6f,0.35f,4.2f),Wood,parent,true);
     deck.transform.localRotation=Quaternion.Euler(0f,0f,-Mathf.Atan(2f*1.5f*x/306f)*Mathf.Rad2Deg);
     foreach(float rz in new[]{-9.9f,-6.1f})
      Box("FootRail",new Vector3(x,y+0.75f,rz),new Vector3(5.4f,0.14f,0.14f),RailGreen,parent,false);
     Box("FootPost",new Vector3(x,y+0.35f,-9.9f),new Vector3(0.14f,0.85f,0.14f),RailGreen,parent,false);
     Box("FootPost",new Vector3(x,y+0.35f,-6.1f),new Vector3(0.14f,0.85f,0.14f),RailGreen,parent,false); }
    Palm(parent,rng,-26f,-11f); Palm(parent,rng,27f,-11f);
    Felucca(parent,rig,new Vector3(6f,0.02f,34f),1.15f,-18f,rng);
    return;
   }
   // p34 promenade: tiled 6.5x8m slabs in two close tones (one 78m box
   // stretched its texture into giant beige planks), a darker central
   // walk strip, grass/flower beds along the road edge, shade pergolas,
   // bins and bollards -- the phase-33 shot was an empty beige slab.
   // p36 finer 3.25x4m tiles (6.5x8m slabs still read as giant planks)
   // p37 finer 1.63x2m tiles in close warm tones: 3.25x4 checker read
   // as giant bathroom tiles filling the p36 corniche foreground
   for(int tx=0;tx<96;tx++) for(int tz=0;tz<16;tz++){ // p101 low-frequency worn patches, no checker: p100 foreground still read as bathroom tile grid
    Phase101Corniche++;
    float ptone=(((tx/5)*13+(tz/2)*29)%7-3)*0.0045f+((tx*17+tz*31)%5-2)*0.0016f+(((tx/2)+(tz))%2)*0.006f; // p220 visible stone rhythm, was washed-out wide tile
    Phase104Corniche++; // p104 concrete grain at world scale, was flat colour
    Box("Promenade",new Vector3(-38.2f+tx*0.8125f,0.09f,-15f+tz*1f),
        new Vector3(0.8125f,0.18f,1f),new Color(.462f+ptone,.430f+ptone,.382f+ptone*0.8f),parent,false, // p247 deeper, was washed pale
        GroundMat(true,(tx*11+tz*5)%4)); }
   for(int tx=0;tx<48;tx++) foreach(float wz in new[]{-8.8f,-7.2f}) // p92 two checker rows, was one 3.2m pink band
    Box("WalkStrip",new Vector3(-38.2f+tx*1.625f,0.20f,wz),
       new Vector3(1.60f,0.04f,1.57f),(tx+(wz<-8f?0:1))%2==0?new Color(.510f,.426f,.358f):new Color(.500f,.418f,.350f),parent,false,
       GroundMat(true,tx%2)); // p104 grained like promenade: flat strip read as brown band
   // p38 inlaid runner: teal/stone diamonds down the walk strip + edge
   // lines, so the promenade foreground has a designed pattern to ride
   // over instead of one empty slab (phase37-corniche foreground).
   foreach(float ez in new[]{-9.55f,-6.45f}){ Phase112Corniche++;
    Box("WalkEdge",new Vector3(0,0.225f,ez),new Vector3(78f,0.025f,0.08f),new Color(.63f,.56f,.45f),parent,false); } // p112 edge into paving, p111 yellow rope across frame
   for(int tb=0;tb<6;tb++){ Phase102Corniche++; // p102 designed crossing bands break empty foreground paving
    Phase116Corniche++; Box("WalkBand",new Vector3(-32.5f+tb*13f,0.228f,-8f),new Vector3(0.42f,0.022f,3.1f),new Color(.44f,.48f,.43f),parent,false); // p116 narrower grey-teal, was saturated teal stripe across frame
    Box("WalkBandLine",new Vector3(-32.5f+tb*13f,0.232f,-8f),new Vector3(0.14f,0.024f,3.1f),new Color(.78f,.68f,.50f),parent,false); }
   for(int d=0;d<24;d++){ var dia=Box("PromenadeInlay",new Vector3(-37.4f+d*3.25f,0.23f,-8f),
       new Vector3(0.26f,0.03f,0.26f),d%2==0?new Color(.44f,.48f,.43f):StoneD,parent,false); // p116 smaller paving-close inlay, was pickup-like diamond
    dia.transform.localRotation=Quaternion.Euler(0f,45f,0f);
    Box("PromenadeInlayDot",new Vector3(-37.4f+d*3.25f,0.245f,-8f),
        new Vector3(0.09f,0.03f,0.09f),d%2==0?StoneD:new Color(.44f,.48f,.43f),parent,false); } // p116 dot into paving tones
   // patterned border band along the railing: alternating teal diamonds
   Box("BorderStrip",new Vector3(0,0.205f,-1.6f),new Vector3(78f,0.025f,1.5f),new Color(.60f,.54f,.45f),parent,false); // p78 border into paving tone
   for(int d=0;d<39;d++){ var dia=Box("BorderDiamond",new Vector3(-38f+d*2f,0.225f,-1.6f),
       new Vector3(0.32f,0.03f,0.32f),new Color(.44f,.48f,.43f),parent,false); // p116 smaller grey-teal border diamond
    dia.transform.localRotation=Quaternion.Euler(0f,45f,0f); }
   // p131 promenade medallions: p130 corniche foreground/midground was
   // one wide bare tile field. Flat stone medallions on the walk band
   // (existing grey-teal / StoneD / paving tones, flush skins) give
   // the promenade a laid pattern without blocking the riding line.
   for(int md2=0;md2<7;md2++){ Phase131Corniche++;
    float mdx2=-39f+md2*13f;
    Cyl("PromenadeMedallion",new Vector3(mdx2,0.222f,-8f),1.95f,0.02f, // p131b bigger: first pass ring vanished behind rider
        new Color(.44f,.48f,.43f),parent);
    Cyl("PromenadeMedallionIn",new Vector3(mdx2,0.234f,-8f),1.28f,0.02f,
        new Color(.60f,.54f,.45f),parent);
    var mdia=Box("PromenadeMedallionDia",new Vector3(mdx2,0.246f,-8f),
        new Vector3(0.52f,0.02f,0.52f),new Color(.44f,.48f,.43f),parent,false); // p131b grey-teal diamond on cream, StoneD was invisible
    mdia.transform.localRotation=Quaternion.Euler(0f,45f,0f); }
   for(int s=0;s<6;s++) Box("PavingBand",new Vector3(-32.5f+s*13f,0.173f,-8f),
       new Vector3(0.10f,0.016f,16f),new Color(.470f,.435f,.383f),parent,false); // p98b band flush + tile-mean tone
   // p220 corniche paving rhythm: p219 foreground was one wide pale
   // tile field. Flush transverse stone bands every 6.5m + two
   // diamond inlay rows (terracotta/teal, existing tones) + planter
   // rhythm squares along the bed edge. No raised clutter, ride line clear.
   for(int tb220=0;tb220<12;tb220++){ Phase220Corniche++;
    for(int dash220=0;dash220<4;dash220++)
     Box("PavingRhythmBand",new Vector3(-35.75f+tb220*6.5f,0.196f,-14f+dash220*4f),
        new Vector3(0.16f,0.02f,1.7f),tb220%2==0?new Color(.50f,.42f,.34f):new Color(.48f,.50f,.45f),parent,false); } // p239 bands were scattered planks
   foreach(float rz220 in new[]{-11.6f,-4.4f})
    for(int d220=0;d220<24;d220++){ Phase220Corniche++;
     var dia220=Box("PavingRhythmDiamond",new Vector3(-37.4f+d220*3.25f,0.205f,rz220),
         new Vector3(0.30f,0.02f,0.30f),d220%2==0?new Color(.47f,.35f,.27f):new Color(.44f,.48f,.43f),parent,false);
     dia220.transform.localRotation=Quaternion.Euler(0f,45f,0f); }
   for(int pl220=0;pl220<8;pl220++){ Phase220Corniche++; // low planter rhythm, spaced, not clutter
    float px220=-34.1f+pl220*9.75f;
    Box("CornichePlanter220",new Vector3(px220,0.32f,-11.6f),new Vector3(1.5f,0.42f,0.9f),StoneD,parent,false);
    Box("CornichePlanterSoil220",new Vector3(px220,0.55f,-11.6f),new Vector3(1.34f,0.08f,0.74f),new Color(.32f,.24f,.17f),parent,false);
    for(int sh220=0;sh220<3;sh220++)
     Sph("CornichePlanterShrub220",new Vector3(px220-0.42f+sh220*0.42f,0.72f,-11.6f+(sh220%2==0?-0.10f:0.12f)),
         new Vector3(0.72f,0.30f,0.46f),sh220%2==0?FieldD:Field,parent); } // elongated shrub, not ball
   // p44 foreground grout: p43 paving read as empty brown slabs in the
   // lower half of the shot -- fine dark joints both ways + worn patches
   // + fallen leaves give the near ground scale and wear.
   var grout=new Color(.492f,.456f,.404f); // p98 grout = tile mean exactly, thinner below
   for(int gz=0;gz<17;gz++) Box("PavingGrout",new Vector3(0,0.173f,-16f+gz*1f),
       new Vector3(78f,0.016f,0.016f),grout,parent,false); // p98b grout flush with tile top (.18): proud strips' shaded sides drew the grid
   for(int gx2=0;gx2<49;gx2++) Box("PavingGrout",new Vector3(-39f+gx2*1.625f,0.173f,-8f),
       new Vector3(0.016f,0.016f,16f),grout,parent,false); // p98b flush grout
   for(int wp=0;wp<24;wp++){ Phase118Corniche++; var wear=Cyl("PavingWear",new Vector3(-36f+wp*5.4f+(float)(rng.NextDouble()-.5)*2f,
       0.19f,-13.5f+(float)rng.NextDouble()*11f),0.7f,0.015f,
       wp%2==0?new Color(.486f,.450f,.398f):new Color(.478f,.443f,.391f),parent); // p118 wear nearer tile + half scale: p117 grey octagon slab
    wear.transform.localScale=new Vector3(0.30f+(float)rng.NextDouble()*0.38f,0.015f,0.24f+(float)rng.NextDouble()*0.30f);
    wear.transform.localRotation=Quaternion.Euler(0f,(wp*37)%70,0f); }
   for(int lf=0;lf<6;lf++){ Phase242Corniche++; // p249 fewer fallen leaves
    var leaf=Box("FallenLeaf",new Vector3(-37f+(float)rng.NextDouble()*74f,
       0.215f,-14.5f+(float)rng.NextDouble()*12f),new Vector3(0.11f,0.015f,0.08f), // p242 fewer/smaller, p241 read as scattered planks // p51 leaves smaller, p50 read as paper scraps
       lf%3==0?new Color(.55f,.42f,.20f):lf%3==1?new Color(.35f,.45f,.22f):new Color(.62f,.50f,.28f),parent,false);
    leaf.transform.localRotation=Quaternion.Euler(0f,(float)rng.NextDouble()*180f,0f); }
   for(int g=0;g<4;g++){ float gx=-29.25f+g*19.5f; // grass + flower beds
    // p95 foreground bed rework (p94 shot: huge flat pale-green slabs,
    // bright white curb beams crossing the frame, sparse toy flowers):
    // bed sits lower, mow stripes are broken per-segment patches in the
    // registered Field/FieldD foliage (was a continuous flat overlay
    // bridging the paved gaps into one 15m slab), dry soil patches and
    // denser tufts break the top, and the edging is low segmented kerb
    // blocks in promenade tones instead of one cream StoneD beam.
    Phase99Corniche++;
    for(int seg82=0;seg82<3;seg82++){ Box("GrassBed",new Vector3(gx-5.1f+seg82*5.1f,0.16f,-13.85f),new Vector3(3.5f,0.10f,1.55f),new Color(.29f,.34f,.20f),parent,false);
     // p99 soil border inside the kerb + low mounds: bed reads planted,
     // not flat green patches pasted on tile (p98 foreground)
     foreach(float ez3 in new[]{-13.16f,-14.54f})
      Box("BedSoilEdge",new Vector3(gx-5.1f+seg82*5.1f,0.20f,ez3),new Vector3(3.5f,0.04f,0.13f),new Color(.32f,.24f,.17f),parent,false);
     foreach(float ex3 in new[]{-1.66f,1.66f})
      Box("BedSoilEdge",new Vector3(gx-5.1f+seg82*5.1f+ex3,0.20f,-13.85f),new Vector3(0.13f,0.04f,1.55f),new Color(.32f,.24f,.17f),parent,false);
     for(int eb=0;eb<4;eb++){ Phase137Corniche++; // p137 front stone edging: p136 foreground bed edge was a flat soil strip on tile
      Box("BedEdgeBlock",new Vector3(gx-6.35f+seg82*5.1f+eb*0.85f,0.20f,-13.04f),
          new Vector3(0.78f,0.16f,0.18f),new Color(.32f,.24f,.17f),parent,false); } // soil tone only: HPaveD alt added a renderer per chunk, busting budget
     Phase109Corniche++; Phase110Corniche++; // p110 bed: p109 tall narrow mounds =
     // broccoli domes in foreground. Wider, flatter, overlapping lawn swells.
     for(int md=0;md<3;md++){ Phase129Corniche++; Phase130Corniche++; // p130 clumps taller+narrower: p129 still flat discs from chase cam
      float mdx=gx-6.2f+seg82*5.1f+md*1.1f, mdz=-13.85f+(md%2==0?-0.20f:0.20f);
      Phase189Corniche++; Phase184Corniche++; Phase168Corniche++; Phase164Corniche++; // p189 mound fix: p188 foreground bed mounds still flat discs; smaller lower mounds/caps/spikes, same colours/geometry. Was p184 mound fix: p183 foreground bed mounds still broccoli discs; smaller lower mounds/caps/spikes/heads, same colours/geometry Phase136Corniche++; // p168 mound fix: p167 foreground bed mounds still broccoli domes; smaller lower mounds/caps, same colours/geometry. Was p164 mound fix: p163 foreground bed still broccoli domes + white dots; smaller mounds/caps/spikes/heads, same colours/geometry. Was p136 taller mounds
      Sph("GrassMound",new Vector3(mdx-0.18f,0.22f,mdz-0.07f),
          new Vector3(0.22f,0.23f,0.20f),md%2==0?FieldD:new Color(.29f,.34f,.20f),parent);
      Sph("GrassMound",new Vector3(mdx+0.14f,0.23f,mdz+0.09f),
          new Vector3(0.20f,0.25f,0.18f),md%2==0?Field:FieldD,parent);
      foreach(float spk in new[]{-0.18f,0.02f,0.20f}){
       var spike=Sph("GrassSpike",new Vector3(mdx+spk,0.33f,mdz+(spk>0f?0.07f:-0.05f)),
           new Vector3(0.030f,0.060f,0.030f),FieldD,parent); // p166 shorter: p165 spikes still cactus nubs on foreground mounds
       spike.transform.localRotation=Quaternion.Euler(spk*40f,0f,spk*-55f); }
      Sph("GrassMound",new Vector3(mdx+0.01f,0.20f,mdz-0.18f),
          new Vector3(0.20f,0.16f,0.18f),new Color(.29f,.34f,.20f),parent);
      Sph("GrassMound",new Vector3(gx-5.85f+seg82*5.1f+md*1.1f,0.21f,-13.85f+(md%2==0?0.12f:-0.12f)),
          new Vector3(0.22f,0.16f,0.19f),md%2==0?Field:FieldD,parent);
      Phase133Corniche++; Phase166Corniche++; // p166 cap fix: p165 foreground mound caps still lily-pad discs; smaller lower caps, same colours/geometry. Was p133 leaf caps
      Sph("GrassMoundCap",new Vector3(mdx-0.07f,0.28f,mdz+0.02f),
          new Vector3(0.10f,0.07f,0.10f),md%2==0?Field:FieldD,parent);
      Sph("GrassMoundCap",new Vector3(mdx+0.10f,0.29f,mdz+0.09f),
          new Vector3(0.10f,0.08f,0.09f),md%2==0?FieldD:Field,parent);
      Phase157Corniche++; Phase134Corniche++; Phase135Corniche++; // p157 bloom fix: p156 mound flower heads still candy dots foreground; smaller lower Canvas heads (renderer budget), same geometry // p135 clustered low blooms: p134 tall thin stems read as lollipops in foreground bed
      foreach(float flo in new[]{-0.14f,0.10f}){
       Box("FlowerStem",new Vector3(mdx+flo,0.37f,mdz+0.04f),new Vector3(0.02f,0.04f,0.02f),FieldD,parent,false);
       Sph("FlowerHead",new Vector3(mdx+flo,0.41f,mdz+0.04f),Vector3.one*0.030f,
           Canvas,parent);
       Sph("FlowerHead",new Vector3(mdx+flo+0.07f,0.39f,mdz+0.08f),Vector3.one*0.026f,
           Canvas,parent);
       Sph("FlowerHead",new Vector3(mdx+flo-0.06f,0.38f,mdz-0.03f),Vector3.one*0.022f,
           Canvas,parent); } } }
    for(int seg82=0;seg82<3;seg82++) for(int ms=0;ms<4;ms++){ Phase169Corniche++; // p169 bed-surface fix: p168 foreground stripes/dry patches read as flat mats; smaller stripes/patches/stones, same colours/geometry
     var stripe=Box("GrassStripe",new Vector3(gx-6.35f+seg82*5.1f+ms*0.85f,0.208f,-13.85f+(ms%2==0?-0.18f:0.18f)),
        new Vector3(0.32f,0.010f,0.44f),ms%2==0?FieldD:new Color(.29f,.34f,.20f),parent,false); // p130 smaller/lower: p129 flat mats on bed top
     stripe.transform.localRotation=Quaternion.Euler(0f,(ms%2==0?-4f:5f),0f); }
    for(int dp=0;dp<4;dp++){ float dpx=gx-5.4f+dp*3.4f+(float)(rng.NextDouble()-.5)*0.7f;
     var dry=Cyl("GrassDryPatch",new Vector3(dpx,0.212f,-13.85f+(float)(rng.NextDouble()-.5)*0.95f),
        0.7f,0.012f,new Color(.30f,.22f,.15f),parent); // planter-soil tone, already in chunk
     dry.transform.localScale=new Vector3(0.34f+(float)rng.NextDouble()*0.26f,0.012f,0.21f+(float)rng.NextDouble()*0.16f); // p99 smaller // p95b ellipse, box read as brown mats
     dry.transform.localRotation=Quaternion.Euler(0f,(float)rng.NextDouble()*50f-25f,0f); }
    for(int seg82=0;seg82<3;seg82++) foreach(float ez2 in new[]{-13.02f,-14.68f})
     for(int kb=0;kb<4;kb++) Box("GrassEdge",new Vector3(gx-6.42f+seg82*5.1f+kb*0.88f,0.17f,ez2),
        new Vector3(0.78f,0.12f,0.14f),new Color(.498f,.462f,.410f),parent,false); // p156 unified kerb tone (renderer budget)
    for(int st2=0;st2<3;st2++) Cyl("SteppingStone",new Vector3(gx-4f+st2*4f,0.23f,-13.85f),
        0.36f,0.035f,new Color(.498f,.462f,.410f),parent); // p156 stepping stone on kerb tone (renderer budget)
    // p78 grass tufts: crossed thin clumps so the foreground bed stops
    // reading as a flat green carpet in the corniche shot
    for(int tf=0;tf<58;tf++){ float tfx=gx-6.9f+tf*0.245f+(float)(rng.NextDouble()-.5)*0.4f;
     float tfz=-13.85f+(float)(rng.NextDouble()-.5)*1.15f;
     // p100 low clustered domes: p99 crossed thin boxes read as green
     // X/+ marks from the chase camera. Same palette, merged chunk.
     Phase100Tufts++; Phase191Corniche++; Phase148Corniche++; Phase170Corniche++; Phase186Corniche++; // p191 tuft fix: p190 foreground bed still dotted discs; smaller lower tufts, same colours/geometry // p170 tuft fix: p169 foreground bed still dotted lily discs; smaller lower tufts, same colours // p148 tuft fix: p147 foreground bed still dotted lily discs + cactus spikes; smaller lower tufts, same colours
     float ts2=0.098f+((tf*37)%10)*0.006f;
     Sph("GrassTuft",new Vector3(tfx,0.218f,tfz),new Vector3(ts2,0.042f,ts2*0.80f), // p110 low tufts, p109 domes dotted the bed
         tf%3==0?Field:tf%3==1?FieldD:new Color(.29f,.34f,.20f),parent);
     Sph("GrassTuft",new Vector3(tfx+0.05f,0.228f,tfz+0.03f),new Vector3(ts2*0.58f,0.037f,ts2*0.50f),
         tf%3==0?FieldD:Field,parent);
     float spin=(float)rng.NextDouble()*90f; // keep RNG stream position of old tuft rotation
     if(spin<-1f) Debug.Log(spin); }
    // p83 small clustered shrubs: p82 three smooth mounds (tops ~0.54)
    // read as green domes, and two of the five sat in the paved gaps
    // between the p82 bed segments. Now two clusters per bed segment
    // (gaps stay paved), each four small flat clumps (tops ~0.40-0.48)
    // in Field/FieldD + the bed tone -- all registered foliage colours
    // already merged in this chunk, so no new renderer.
    for(int sh=0;sh<6;sh++){ float shx=gx-6.05f+(sh/2)*5.1f+(sh%2)*1.9f;
     Phase187Corniche++; Phase174Corniche++; Phase163Corniche++; // p187 shrub fix: p186 foreground bed shrubs still flat broccoli discs; smaller lower shrubs, same colours/geometry. Was p174 shrub fix: p173 foreground bed shrubs still flat broccoli discs; smaller lower shrubs, same colours/geometry. Was p163 hedge fix
     Sph("GrassShrub",new Vector3(shx-0.16f,0.29f,-14.02f),new Vector3(0.21f,0.10f,0.18f),sh%2==0?Field:FieldD,parent);
     Sph("GrassShrub",new Vector3(shx+0.13f,0.30f,-13.72f),new Vector3(0.23f,0.11f,0.19f),sh%2==0?FieldD:Field,parent);
     Sph("GrassShrub",new Vector3(shx+0.02f,0.28f,-13.88f),new Vector3(0.19f,0.095f,0.17f),FieldD,parent); // p163 dry shrub on FieldD (renderer budget)
     Sph("GrassShrub",new Vector3(shx+(sh%2==0?0.29f:-0.31f),0.27f,-14.10f),new Vector3(0.16f,0.09f,0.14f),Field,parent); }
    // p126 clipped hedge row on the bed front edge: p125 foreground bed
    // read as flat green slab with grey stones from the chase camera
    // p165 hedge fix: p164 foreground hedge still separate broccoli balls; elongated low overlapping clumps read as clipped strip, same colours/geometry
    for(int hg=0;hg<18;hg++){ Phase182Corniche++; Phase165Corniche++; Phase163Corniche++; Phase161Corniche++; Phase160Corniche++; Phase159Corniche++; Phase156Corniche++; Phase154Corniche++; Phase126Corniche++; Phase127Corniche++; Phase145Corniche++; Phase146Corniche++; Phase147Corniche++; Phase149Corniche++; Phase151Corniche++; Phase152Corniche++; // p182 hedge fix: p181 foreground hedge still flat discs; narrower lower clumps, same colours/geometry. Was p161 hedge fix: p160 foreground hedge still flat lily-pad discs + white dots; narrower/taller clumps, tinier blooms, same Field/FieldD/Canvas. Was p160 hedge fix
     float hgx=gx-6.8f+hg*0.80f;
     for(int hb=0;hb<3;hb++){ float hx=hgx+(hb%3-1)*0.21f;
      float hz=-13.30f+(hb%2)*0.07f; float hy=0.30f+((hg+hb)%3)*0.012f;
      Sph("BedHedge",new Vector3(hx,hy,hz),
          new Vector3(0.32f,0.13f+((hg+hb)%2)*0.015f,0.12f),(hg+hb)%2==0?FieldD:Field,parent); }
     if(hg%3==0) Sph("BedHedgeBloom",new Vector3(hgx,0.37f,-13.18f),Vector3.one*0.008f,
         Canvas,parent); } // p156 blooms on Canvas (renderer budget, candy colours gone)
    for(int fl=0;fl<10;fl++){ float flx=gx-6.4f+fl*1.42f, flz=-13.85f+(fl%3-1)*0.42f; // p95 denser flower clusters, smaller heads (p94 toy lollipops)
     Box("FlowerStem",new Vector3(flx,0.27f,flz),new Vector3(0.03f,0.10f,0.03f),FieldD,parent,false);
     for(int fp=0;fp<4;fp++) Sph("Flower",new Vector3(flx+(fp%2-0.5f)*0.11f,0.335f+(fp==1?0.02f:0f),flz+(fp/2-0.5f)*0.09f),
        Vector3.one*0.016f,Canvas,parent); } } // p161 tinier flower heads, was p160, was p156 flowers on Canvas (renderer budget)
   foreach(float px2 in new[]{-19.5f,19.5f}){ Phase180Corniche++; Phase172Corniche++; // p180 pergola-shade fix: p179 shade/valance/slats heavy checker canopy; narrower shade/slats, shorter valance, same colours/geometry // p172 pergola-beam fix: p171 beams/slats thick timber frame; slimmer slats/beams/sides, same colours/geometry. Shade pergola over benches
    foreach(float ox in new[]{-2.6f,2.6f}) foreach(float oz in new[]{-1.6f,1.6f}){
     Phase158Corniche++; Phase167Corniche++; // p167 pergola fix: p166 posts still thick brown pillars foreground; slimmer post/base/collar/brace, same colours/geometry. Was p158 pergola fix: p157 posts read as thick brown pillars; slimmer post/base/collar/brace, same colours/geometry
     Box("PergolaPost",new Vector3(px2+ox,1.5f,-5.5f+oz),new Vector3(0.14f,3f,0.14f),WoodD,parent,false);
     Phase123Corniche++; // p123 post joinery: p122 posts plain sticks meeting beams with no structure
     Box("PergolaPostBase",new Vector3(px2+ox,0.14f,-5.5f+oz),new Vector3(0.28f,0.28f,0.28f),StoneD,parent,false);
     Box("PergolaPostCollar",new Vector3(px2+ox,2.62f,-5.5f+oz),new Vector3(0.22f,0.12f,0.22f),WoodD,parent,false); // p167 collar on WoodD already in chunk (renderer budget)
     Beam("PergolaBrace",new Vector3(px2+ox,2.18f,-5.5f+oz),
         new Vector3(px2+ox+(ox<0?0.62f:-0.62f),2.88f,-5.5f+oz),0.07f,WoodD,parent); }
    for(int sl=0;sl<6;sl++) Box("PergolaSlat",new Vector3(px2-2.75f+sl*1.1f,3.08f,-5.5f),
        new Vector3(0.36f,0.08f,3.7f),Wood,parent,false);
    Phase102Corniche++;
    for(int sh2=0;sh2<5;sh2++){ Phase183Corniche++; Phase107Corniche++; // p183 pergola-shade fix: p182 shade still solid grey roof slabs; narrower/shallower shade+valance, same colours/geometry // p107 full canvas: p106 narrow strips invisible, pergola read bare
     var shade=Box("PergolaShade",new Vector3(px2-2.2f+sh2*1.1f,3.24f-(sh2%2)*0.03f,-5.5f),
        new Vector3(1.02f,0.03f,3.55f),StoneD,parent,false); // p167 shade on StoneD already in chunk (renderer budget: r1 4700). Was p162 one shade tone
     shade.transform.localRotation=Quaternion.Euler(0f,0f,sh2%2==0?1.5f:-1.5f);
     // p119: valance was at z=-4.08, the Nile face -- hidden from the
     // chase camera, pergola read bare in p118. Hang it on the promenade
     // face (z=-7.22, camera side of the front beam) instead.
     Phase155Corniche++; Phase119Corniche++; Phase120Corniche++; Phase121Corniche++; Phase150Corniche++; Phase153Corniche++; // p153 valance fix: p152 checker strip still sign-like; shorter raised drop, same colours // p150 valance fix: p149 checker valance read as sign board; shorter drop, same colours. Was p121 valance contrast: p120 tan-on-tan read as plain slab
     Box("PergolaValance",new Vector3(px2-2.2f+sh2*1.1f,2.82f,-7.22f),
         new Vector3(1.02f,0.13f,0.05f),sh2%2==0?RailGreen:Canvas,parent,false); // p155 shorter raised valance, less checker sign
     Box("PergolaValanceStripe",new Vector3(px2-2.2f+sh2*1.1f,2.745f,-7.26f),
         new Vector3(1.02f,0.035f,0.03f),sh2%2==0?Canvas:RailGreen,parent,false); }
    Box("PergolaBeam",new Vector3(px2,2.95f,-7.1f),new Vector3(5.8f,0.16f,0.20f),WoodD,parent,false);
    Box("PergolaBeam",new Vector3(px2,2.95f,-3.9f),new Vector3(5.8f,0.16f,0.20f),WoodD,parent,false);
    foreach(float ox in new[]{-2.6f,2.6f}) Box("PergolaSide",new Vector3(px2+ox,2.95f,-5.5f),
        new Vector3(0.20f,0.16f,3.45f),WoodD,parent,false);
    // p83 trailing front-edge vine, slats bare: p82 back+front+centre
    // rows of round blobs read as watermelons on top hiding the slats,
    // in five unregistered flat colours (no foliage texture, five extra
    // merged renderers in this chunk). Now Field/FieldD only (registered
    // foliage, already merged here): small flat clusters mostly spilling
    // over the front beam with gaps between, sparse patches at the back
    // corners, nothing over the centre slats (z=-5.5 stays timber).
    foreach(float ox in new[]{-2.45f,2.45f}){ // back corner patches only
     Phase162Corniche++; // p162 vine fix: p161 pergola vine round blobs + white bloom balls on beam; elongated low vine, tinier blooms, same colours/geometry
     Sph("PergolaVine",new Vector3(px2+ox,3.18f,-6.98f),
         new Vector3(0.58f,0.13f,0.30f),FieldD,parent);
     Sph("PergolaVine",new Vector3(px2+ox+(ox<0?0.30f:-0.30f),3.14f,-6.80f),
         new Vector3(0.42f,0.11f,0.24f),Field,parent);
     Sph("PergolaBloom",new Vector3(px2+ox,3.26f,-6.82f),
         Vector3.one*0.07f,Canvas,parent); } // p159 bloom on Canvas (renderer budget)
    foreach(float ox in new[]{-2.6f,2.6f}) // hanging vine strands at posts
     Sph("PergolaVineDrop",new Vector3(px2+ox,2.74f,-7.28f),new Vector3(0.15f,0.44f,0.15f), // p119 promenade face
         FieldD,parent); // p83 thinner/shorter strand
    for(int vc=0;vc<5;vc++){ float vx=px2-2.35f+vc*1.18f; // gaps between clusters
     Phase162Corniche++;
     Sph("PergolaVineFront",new Vector3(vx,3.16f,-7.12f),new Vector3(0.60f,0.13f,0.30f), // p162 elongated vine, was round blob
         vc%2==0?Field:FieldD,parent);
     Sph("PergolaVineFront",new Vector3(vx+0.30f,3.08f,-7.34f),new Vector3(0.42f,0.11f,0.24f), // p119 trailing over promenade face
         vc%2==0?FieldD:Field,parent); // trailing over the front face
     if(vc%2==0) Sph("PergolaVineDrop",new Vector3(vx-0.18f,2.92f,-7.36f), // p119
         new Vector3(0.11f,0.30f,0.11f),FieldD,parent); // hanging tendril
     if(vc%2==1) Sph("PergolaBloomFront",new Vector3(vx+0.12f,3.24f,-7.26f), // p119
         Vector3.one*0.07f,Canvas,parent); } // p159 bloom on Canvas (renderer budget)
    // p42 seated couple on the pergola bench: corniche was empty of people
    foreach(float sx2 in new[]{-0.8f,0.55f}){ // p107 full seated figures: p106 heads only over bench back
     Phase107Corniche++;
     Color shirt=sx2<0?new Color(.25f,.45f,.75f):new Color(.85f,.38f,.42f);
     Color skin=new Color(.72f,.52f,.38f);
     Box("BenchSitterBody",new Vector3(px2+sx2,0.95f,-3.95f),new Vector3(0.54f,0.78f,0.38f),
         shirt,parent,false); // torso rises clear of the bench back (top ~1.14)
     Sph("BenchSitterShoulders",new Vector3(px2+sx2,1.30f,-3.95f),new Vector3(0.60f,0.26f,0.40f),shirt,parent);
     Sph("BenchSitterHead",new Vector3(px2+sx2,1.56f,-3.92f),Vector3.one*0.37f,skin,parent);
     if(sx2<0){ // cap + brim toward the Nile
      Sph("BenchSitterCap",new Vector3(px2+sx2,1.68f,-3.96f),new Vector3(0.42f,0.22f,0.42f),HBlack,parent);
      Box("BenchSitterBrim",new Vector3(px2+sx2,1.64f,-3.68f),new Vector3(0.34f,0.05f,0.26f),HBlack,parent,false);
     } else { // hijab drape over head and shoulders
      Sph("BenchSitterHijab",new Vector3(px2+sx2,1.60f,-3.98f),new Vector3(0.46f,0.50f,0.46f),Canvas,parent);
      Cyl("BenchSitterDrape",new Vector3(px2+sx2,1.28f,-3.98f),0.62f,0.34f,Canvas,parent); }
     foreach(float ax in new[]{-0.34f,0.34f}) // arms down to lap
      Beam("BenchSitterArm",new Vector3(px2+sx2+ax,1.22f,-3.92f),
           new Vector3(px2+sx2+ax*0.55f,0.76f,-3.42f),0.15f,shirt,parent);
     foreach(float lx2 in new[]{-0.15f,0.15f}){
      Box("BenchSitterThigh",new Vector3(px2+sx2+lx2,0.66f,-3.58f),new Vector3(0.20f,0.18f,0.72f),
          new Color(.25f,.25f,.30f),parent,false);
      Box("BenchSitterShin",new Vector3(px2+sx2+lx2,0.32f,-3.28f),new Vector3(0.18f,0.56f,0.18f),
          new Color(.25f,.25f,.30f),parent,false);
      Box("BenchSitterShoe",new Vector3(px2+sx2+lx2,0.07f,-3.20f),new Vector3(0.20f,0.11f,0.36f),
          HBlack,parent,false); }
     Phase122Corniche++; // p122 sitter read from behind: p121 heads/shoulders only over bench back
     Beam("BenchSitterBackArm",new Vector3(px2+sx2+(sx2<0?-0.30f:0.30f),1.26f,-3.98f),
          new Vector3(px2+sx2+(sx2<0?-0.62f:0.62f),1.17f,-4.24f),0.14f,shirt,parent);
     Sph("BenchSitterHand",new Vector3(px2+sx2+(sx2<0?-0.66f:0.66f),1.16f,-4.26f),
         Vector3.one*0.15f,skin,parent); }
    // p122 tea tray + bag hung on the bench back (camera side)
    Cyl("BenchTeaTray",new Vector3(px2-0.12f,0.63f,-3.52f),0.52f,0.035f,HMetal,parent);
    foreach(float tx2 in new[]{-0.13f,0.13f})
     Cyl("BenchTeaGlass",new Vector3(px2-0.12f+tx2,0.72f,-3.52f),0.11f,0.09f,
         new Color(.78f,.42f,.14f),parent);
    Box("BenchBag",new Vector3(px2+1.18f,0.82f,-4.34f),new Vector3(0.42f,0.52f,0.16f),
        ShopSign[0],parent,false);
    Box("BenchBagFlap",new Vector3(px2+1.18f,1.02f,-4.43f),new Vector3(0.44f,0.16f,0.03f),
        Canvas,parent,false);
    Beam("BenchBagStrap",new Vector3(px2+1.02f,1.06f,-4.34f),
        new Vector3(px2+1.18f,1.20f,-4.24f),0.045f,HBlack,parent);
    foreach(float ox in new[]{-1.6f,1.6f})
     Sph("PergolaLantern",new Vector3(px2+ox,2.55f,-5.5f),Vector3.one*0.34f,LitGlass,parent); }
   // p45 foreground planters along promenade edge: near ground was
   // empty slabs between camera and benches in p44 corniche shot
   for(int pl=0;pl<6;pl++){ Phase188Corniche++; Phase185Corniche++; Phase177Corniche++; float plx=-32.5f+pl*13f; // p188 planter fix: p187 foreground planter shrubs still dark discs at frame edge; lower planter, smaller shrubs/flowers, same colours/geometry. Was p185 planter fix
    Box("CornichePlanter",new Vector3(plx,0.31f,-11.8f),new Vector3(2.70f,0.38f,0.70f),StoneD,parent,false);
    Box("PlanterSoil",new Vector3(plx,0.52f,-11.8f),new Vector3(2.50f,0.05f,0.54f),new Color(.30f,.22f,.15f),parent,false);
    for(int ps=0;ps<4;ps++) Sph("PlanterShrub",new Vector3(plx-0.96f+ps*0.64f,0.66f,-11.8f+(ps%2==0?-0.09f:0.09f)),
        new Vector3(0.40f,0.25f,0.36f),ps%2==0?Field:FieldD,parent);
    for(int pf=0;pf<5;pf++) Sph("PlanterFlower",new Vector3(plx-1.08f+pf*0.54f,0.78f,-11.62f),
        Vector3.one*0.06f,Canvas /* p177 planter flowers on Canvas already in chunk (renderer budget) */,parent); }
   foreach(float bx3 in new[]{-32f,-6.5f,6.5f,32f}) // bins + bollards (p74 slatted)
    LitterBin(parent,new Vector3(bx3,0f,-2.2f),Vector3.back,new Color(.16f,.32f,.24f));
   for(int bo=0;bo<7;bo++) Cyl("Bollard",new Vector3(-36f+bo*12f,0.4f,-15.4f),
       0.34f,0.4f,StoneD,parent);
   // p40 fishermen at the railing: rods angled over the water, buckets,
   // stools -- corniche foreground was empty paving in p39 shot
   foreach(float fxp in new[]{-28f,-9f,10f,29f}){ Phase190Corniche++; // p190 fisherman-clutter fix: p189 bucket/stool/box chunky blocks at rail; smaller lower clutter, same colours/geometry
    Beam("FishRod",new Vector3(fxp,1.05f,-1.15f),new Vector3(fxp+0.8f,2.6f,2.6f),0.035f,WoodD,parent);
    Beam("FishLine",new Vector3(fxp+0.8f,2.6f,2.6f),new Vector3(fxp+0.85f,0.25f,2.75f),0.012f,Canvas,parent);
    Cyl("FishBucket",new Vector3(fxp-0.68f,0.28f,-1.45f),0.46f,0.28f,ShopSign[1],parent);
    Box("FishStool",new Vector3(fxp+0.12f,0.26f,-1.80f),new Vector3(0.46f,0.52f,0.46f),Wood,parent,false);
    Box("FishBox",new Vector3(fxp+0.88f,0.24f,-1.68f),new Vector3(0.68f,0.47f,0.52f),new Color(.55f,.4f,.25f),parent,false); }
   foreach(float txp in new[]{-15f,15f}){ Phase171Corniche++; // p171 tea-table fix: p170 white disc table centre promenade; smaller top/stools, same colours/geometry
    Cyl("TeaTable",new Vector3(txp,0.74f,-4.9f),0.88f,0.07f,Canvas,parent); // p171 Canvas already in corniche chunk (renderer budget)
    Cyl("TeaLeg",new Vector3(txp,0.37f,-4.9f),0.14f,0.37f,HMetal,parent);
    Sph("Teapot",new Vector3(txp,0.92f,-4.9f),Vector3.one*0.16f,HMetalL,parent); // p171 existing metal tone (renderer budget)
    foreach(float sxp in new[]{-0.82f,0.82f})
     Box("Stool",new Vector3(txp+sxp,0.26f,-4.9f),new Vector3(0.48f,0.52f,0.48f),Wood,parent,false); }
   Box("Embankment",new Vector3(0,-0.1f,1.2f),new Vector3(78f,1.0f,2.4f),StoneD,parent,false);
   // railing: curb (collider, keeps the bike out of the Nile) + posts + rails
   Box("RailCurb",new Vector3(0,0.38f,-0.3f),new Vector3(78f,0.55f,0.45f),StoneD,parent,true);
   Box("RailTop",new Vector3(0,1.42f,-0.3f),new Vector3(78f,0.14f,0.14f),RailGreen,parent,false);
   Box("RailMid",new Vector3(0,0.98f,-0.3f),new Vector3(78f,0.09f,0.09f),RailGreen,parent,false);
   for(int p=0;p<13;p++){ Box("RailPost",new Vector3(-36f+p*6f,0.95f,-0.3f),
       new Vector3(0.16f,1.05f,0.16f),RailGreen,parent,false);
    Sph("RailCap",new Vector3(-36f+p*6f,1.55f,-0.3f),Vector3.one*0.24f,RailGreen,parent); }
   for(int p=0;p<104;p++){ Phase125Corniche++; // p125 denser balusters: p124 1.5m gaps read as bare rails
    Box("Baluster",new Vector3(-38.625f+p*0.75f,0.95f,-0.3f),
       new Vector3(0.055f,0.85f,0.055f),RailGreen,parent,false); }
   // p138 fishing rods on railing: p137 corniche rail/water edge was bare
   // green bars. Leaning rods + line + bucket + tackle box, palette only.
   for(int fr=0;fr<6;fr++){ Phase138Corniche++;
    float frx=-32.5f+fr*13f;
    Beam("FishRod",new Vector3(frx,0.35f,-1.55f),new Vector3(frx+0.55f,2.85f,0.75f),0.055f,HBlack,parent); // p138b thicker: first pass hairline
    Beam("FishLine",new Vector3(frx+0.55f,2.85f,0.75f),new Vector3(frx+0.62f,0.55f,1.05f),0.012f,HMetalL,parent);
    Cyl("FishBucket",new Vector3(frx-0.45f,0.46f,-1.35f),0.56f,0.50f,RailGreen,parent);
    Box("TackleBox",new Vector3(frx+0.42f,0.34f,-1.42f),new Vector3(0.52f,0.26f,0.34f),HWoodD,parent,false);
    Box("TackleLid",new Vector3(frx+0.42f,0.50f,-1.42f),new Vector3(0.56f,0.07f,0.38f),HMetal,parent,false); }
   // p139 bicycles leaning on the railing: p138 promenade between benches
   // and rail was bare paving/green bars. Spoked wheels (rim segments, no
   // solid discs), frame tubes, seat, handlebar, front basket. Palette only.
   foreach(float bcx in new[]{-26f,-13f,13f,26f}){ Phase139Corniche++; // p139b bigger/red frame: first pass tiny at rail
    float bcz=-1.65f;
    foreach(float wx in new[]{-0.52f,0.52f}){
     var hub=new Vector3(bcx+wx,0.60f,bcz);
     Cyl("BikeHub",hub,0.09f,0.06f,HMetal,parent).transform.localRotation=Quaternion.Euler(90f,0f,0f);
     for(int sp3=0;sp3<10;sp3++){ float a1=sp3/10f*Mathf.PI*2f,a2=(sp3+1)/10f*Mathf.PI*2f;
      Beam("BikeRim",hub+new Vector3(Mathf.Cos(a1)*0.42f,Mathf.Sin(a1)*0.42f,0f),
          hub+new Vector3(Mathf.Cos(a2)*0.42f,Mathf.Sin(a2)*0.42f,0f),0.045f,HBlack,parent);
      if(sp3%2==0) Beam("BikeSpoke",hub,
          hub+new Vector3(Mathf.Cos(a1)*0.40f,Mathf.Sin(a1)*0.40f,0f),0.022f,HMetalL,parent); } }
    var bb=new Vector3(bcx-0.05f,0.55f,bcz); var seatT=new Vector3(bcx-0.30f,1.12f,bcz);
    var headT=new Vector3(bcx+0.44f,1.10f,bcz);
    Beam("BikeFrame",bb,seatT,0.06f,ShopSign[0],parent);
    Beam("BikeFrame",bb,headT,0.06f,ShopSign[0],parent);
    Beam("BikeFrame",seatT,headT,0.055f,ShopSign[0],parent);
    Beam("BikeFrame",bb,new Vector3(bcx-0.52f,0.52f,bcz),0.04f,RailGreen,parent);
    Beam("BikeFork",headT,new Vector3(bcx+0.52f,0.52f,bcz),0.04f,RailGreen,parent);
    Box("BikeSeat",seatT+Vector3.up*0.05f,new Vector3(0.30f,0.07f,0.20f),HWoodD,parent,false);
    Beam("BikeBars",headT+new Vector3(0.02f,0.10f,-0.26f),headT+new Vector3(0.02f,0.10f,0.26f),0.04f,HMetal,parent);
    Box("BikeBasket",new Vector3(bcx+0.62f,0.82f,bcz),new Vector3(0.34f,0.30f,0.44f),HWood,parent,false);
    Box("BikeBasketRim",new Vector3(bcx+0.62f,0.99f,bcz),new Vector3(0.38f,0.06f,0.48f),HWoodD,parent,false);
    Beam("BikeStand",bb,new Vector3(bcx-0.18f,0.20f,bcz-0.30f),0.035f,HMetal,parent); }
   // p140 gulls on rail caps + rope coils: p139 rail/water edge read as
   // bare green bars, bikes hidden behind benches. Existing colours only.
   foreach(float gx in new[]{-30f,-12f,6f,24f}){ Phase140Corniche++;
    Sph("GullBody",new Vector3(gx,1.82f,-0.3f),new Vector3(0.56f,0.34f,0.32f),Canvas,parent);
    Sph("GullHead",new Vector3(gx+0.27f,2.02f,-0.3f),Vector3.one*0.22f,Canvas,parent);
    Beam("GullBeak",new Vector3(gx+0.36f,2.01f,-0.3f),new Vector3(gx+0.56f,1.97f,-0.3f),0.045f,ShopSign[1],parent);
    Box("GullWing",new Vector3(gx-0.03f,1.84f,-0.44f),new Vector3(0.36f,0.05f,0.16f),HMetalL,parent,false);
    Box("GullTail",new Vector3(gx-0.26f,1.80f,-0.3f),new Vector3(0.20f,0.04f,0.16f),HMetalL,parent,false);
    foreach(float lx in new[]{-0.06f,0.06f})
     Beam("GullLeg",new Vector3(gx+lx,1.66f,-0.3f),new Vector3(gx+lx,1.52f,-0.3f),0.025f,HBlack,parent);
    for(int rc=0;rc<8;rc++){ float a1=rc/8f*Mathf.PI*2f,a2=(rc+1)/8f*Mathf.PI*2f;
     Beam("RopeCoil",new Vector3(gx+1.6f+Mathf.Cos(a1)*0.34f,0.20f,-2.55f+Mathf.Sin(a1)*0.34f),
         new Vector3(gx+1.6f+Mathf.Cos(a2)*0.34f,0.20f,-2.55f+Mathf.Sin(a2)*0.34f),0.07f,HWood,parent); } }
   // p141 life rings on the rail: p140 rail between bikes/gulls still
   // read as bare green bars over flat water. Segmented ring (canvas +
   // red quarters, both already in this chunk) hung facing promenade.
   foreach(float lrx in new[]{-19.5f,-3f,13.5f,30f}){ Phase178Corniche++; Phase141Corniche++; // p178 life-ring fix: p177 ring oversized on rail right foreground; smaller ring/rope, same colours/geometry
    Beam("LifeRingRope",new Vector3(lrx,1.48f,-0.42f),new Vector3(lrx,1.20f,-0.58f),0.032f,HBlack,parent);
    for(int lr=0;lr<12;lr++){ float a1=lr/12f*Mathf.PI*2f,a2=(lr+1)/12f*Mathf.PI*2f;
     Beam("LifeRing",new Vector3(lrx+Mathf.Cos(a1)*0.29f,0.90f+Mathf.Sin(a1)*0.29f,-0.58f),
         new Vector3(lrx+Mathf.Cos(a2)*0.29f,0.90f+Mathf.Sin(a2)*0.29f,-0.58f),0.11f,
         lr%3==0?ShopSign[0]:Canvas,parent); } }
   // p142 mooring bollards: p141 rail/promenade between life rings was
   // bare bars over flat water. Cast bollard + cap + sagging rope to the
   // rail, HBlack/HMetal/HWood already in this chunk.
   foreach(float box2 in new[]{-24f,-8f,8f,24f}){ Phase142Corniche++;
    Cyl("BollardBase",new Vector3(box2,0.24f,-1.60f),0.66f,0.10f,HBlack,parent); // p142b prouder/thicker rope
    Cyl("BollardPost",new Vector3(box2,0.58f,-1.60f),0.44f,0.60f,HBlack,parent);
    Cyl("BollardCap",new Vector3(box2,0.94f,-1.60f),0.60f,0.18f,HMetal,parent);
    Beam("BollardRope",new Vector3(box2,0.88f,-1.60f),new Vector3(box2+0.85f,0.66f,-1.00f),0.08f,HWood,parent);
    Beam("BollardRope",new Vector3(box2+0.85f,0.66f,-1.00f),new Vector3(box2+1.70f,1.02f,-0.42f),0.08f,HWood,parent); }
   // p143 mooring rings + rope coils: p142 promenade tile between
   // bollards was still wide empty paving. Iron ring set in a stone
   // pad + flat coiled rope beside each bollard, HBlack/HWood/HMetal
   // already in this chunk, walk channel clear.
   foreach(float box3 in new[]{-16f,6.5f,16f}){ Phase143Corniche++; Phase144Corniche++; // p144 ring fix: p143 centre ring hid behind bench, black pad read as hole; rings in bench gaps, wood pad (HWood already in chunk: coil/bollard rope; StoneD pad cost renderers), closer to camera
    Box("RingPad",new Vector3(box3,0.20f,-2.95f),new Vector3(1.20f,0.07f,1.20f),HWood,parent,false);
    for(int rg=0;rg<10;rg++){ float a1=rg/10f*Mathf.PI*2f,a2=(rg+1)/10f*Mathf.PI*2f;
     Beam("MooringRing",new Vector3(box3+Mathf.Cos(a1)*0.42f,0.30f,-2.95f+Mathf.Sin(a1)*0.42f),
         new Vector3(box3+Mathf.Cos(a2)*0.42f,0.30f,-2.95f+Mathf.Sin(a2)*0.42f),0.13f,HBlack,parent); }
    for(int rc=0;rc<12;rc++){ float a1=rc/12f*Mathf.PI*2f,a2=(rc+1)/12f*Mathf.PI*2f;
     Beam("RopeCoil",new Vector3(box3+1.35f+Mathf.Cos(a1)*0.50f,0.28f,-2.95f+Mathf.Sin(a1)*0.50f),
         new Vector3(box3+1.35f+Mathf.Cos(a2)*0.50f,0.28f,-2.95f+Mathf.Sin(a2)*0.50f),0.13f,HWood,parent);
     Beam("RopeCoilTop",new Vector3(box3+1.35f+Mathf.Cos(a1)*0.32f,0.40f,-2.95f+Mathf.Sin(a1)*0.32f),
         new Vector3(box3+1.35f+Mathf.Cos(a2)*0.32f,0.40f,-2.95f+Mathf.Sin(a2)*0.32f),0.12f,HWood,parent); } }
   foreach(float px in new[]{-26f,0f,26f}){
    Box("Planter",new Vector3(px,0.35f,-12.5f),new Vector3(3.4f,0.7f,3.4f),new Color(.62f,.45f,.35f),parent,false);
    Box("PlanterRim",new Vector3(px,0.74f,-12.5f),new Vector3(3.65f,0.14f,3.65f),StoneD,parent,false);
    Box("PlanterSoil",new Vector3(px,0.8f,-12.5f),new Vector3(3.1f,0.08f,3.1f),new Color(.32f,.24f,.17f),parent,false);
    foreach(float ox in new[]{-1.15f,1.15f}) foreach(float oz in new[]{-1.15f,1.15f}){
     Sph("PlanterShrub",new Vector3(px+ox,1.05f,-12.5f+oz),new Vector3(0.95f,0.65f,0.95f),FieldD,parent);
     Sph("PlanterBloom",new Vector3(px+ox,1.32f,-12.5f+oz),Vector3.one*0.3f,
         ox>0?new Color(.85f,.35f,.40f):Canvas,parent); } // p144 Canvas already in corniche chunk; Gold bloom cost renderers
    Palm(parent,rng,px,-12.5f); }
   foreach(float bx in new[]{-19.5f,-13f,0f,13f,19.5f}){ // p36 slatted benches facing the water
    Phase175Corniche++; // p175 bench fix: p174 bench slats thick/heavy on promenade; slimmer shorter seat/back slats, same colours/geometry
    Box("BenchPad",new Vector3(bx,0.205f,-3.85f),new Vector3(3.4f,0.025f,1.6f),
        new Color(.46f,.42f,.36f),parent,false); // p38 contact pad grounds bench
    for(int sl=0;sl<3;sl++) Box("BenchSeat",new Vector3(bx,0.55f,-3.85f+sl*0.25f),
        new Vector3(2.8f,0.07f,0.20f),sl%2==0?Wood:WoodD,parent,false);
    for(int sl=0;sl<3;sl++){ var bk=Box("BenchBack",new Vector3(bx,0.72f+sl*0.17f,-4.18f-sl*0.04f), // p107 real back height
        new Vector3(2.8f,0.13f,0.07f),sl%2==0?WoodD:Wood,parent,false);
     bk.transform.localRotation=Quaternion.Euler(-14f,0f,0f); }
    // p132 bench back stiles: p131 corniche bench backs were three plain
    // floating slats. Iron verticals on the camera face tie them into a
    // real bench frame (existing RailGreen, merged, no new renderer).
    Phase132Corniche++;
    foreach(float stx in new[]{-0.9f,0f,0.9f}){
     var bst=Box("BenchBackStile",new Vector3(bx+stx,0.88f,-4.30f),
         new Vector3(0.09f,0.74f,0.07f),RailGreen,parent,false);
     bst.transform.localRotation=Quaternion.Euler(-14f,0f,0f); }
    foreach(float ox in new[]{-1.35f,1.35f}){
     Box("BenchLeg",new Vector3(bx+ox,0.28f,-3.6f),new Vector3(0.14f,0.55f,0.75f),RailGreen,parent,false);
     Box("BenchArm",new Vector3(bx+ox,0.78f,-3.65f),new Vector3(0.12f,0.09f,0.85f),RailGreen,parent,false);
     Box("BenchBackPost",new Vector3(bx+ox,0.62f,-4.2f),new Vector3(0.12f,1.05f,0.12f),RailGreen,parent,false);
     Phase124Corniche++; // p124 bench ironwork: p123 bench ends plain leg/arm sticks
     Beam("BenchSideBrace",new Vector3(bx+ox,0.18f,-3.28f),new Vector3(bx+ox,0.74f,-4.14f),0.09f,RailGreen,parent);
     Box("BenchFoot",new Vector3(bx+ox,0.24f,-3.72f),new Vector3(0.20f,0.08f,1.02f),RailGreen,parent,false);
     Sph("BenchBolt",new Vector3(bx+ox+(ox<0?-0.09f:0.09f),0.78f,-3.65f),Vector3.one*0.09f,HMetal,parent); } }
   foreach(float lx in new[]{-32f,0f,32f}){ Phase179Corniche++; // p179 corniche-lamp fix: p178 lamp post/arm/globes thick heavy foreground right; slimmer post/arm, smaller globes/base, same colours/geometry. Double-arm corniche lamps (p34 denser)
    Cyl("LampBase",new Vector3(lx,0.30f,-6f),0.62f,0.30f,StoneD,parent);
    Cyl("LampCollar",new Vector3(lx,1.05f,-6f),0.34f,0.14f,RailGreen,parent);
    Box("LampPost",new Vector3(lx,2.9f,-6f),new Vector3(0.18f,5.8f,0.18f),RailGreen,parent,false);
    Box("LampArm",new Vector3(lx,5.85f,-6f),new Vector3(2.8f,0.12f,0.12f),RailGreen,parent,false);
    Sph("LampGlobe",new Vector3(lx-1.32f,5.68f,-6f),Vector3.one*0.44f,LitGlass,parent);
    Sph("LampGlobe",new Vector3(lx+1.32f,5.68f,-6f),Vector3.one*0.44f,LitGlass,parent); }
   // p91 corniche life: corn/tea cart + crates + stools on every
   // segment (alternating side), birds over the Nile -- p90 corniche
   // read as empty paving + flat water despite benches/pergolas.
   { Phase192Corniche++; Phase173Corniche++; float cx=(i%2==0?24f:-24f); // p192 corn-cart fix: p191 cart big tan wood box left foreground; smaller cart/top/pot/cobs/umbrella, same colours/geometry. Was p173 corn-cart fix: p172 cart big tan wood box left foreground; smaller cart/top/pot/cobs/crate/sack/stools, same colours/geometry
    Box("CornCart",new Vector3(cx,0.80f,-9.5f),new Vector3(1.88f,1.20f,1.20f),Wood,parent,true); // p173 Wood already in corniche chunk (renderer budget)
    Box("CornCartTop",new Vector3(cx,1.46f,-9.5f),new Vector3(2.06f,0.11f,1.36f),WoodD,parent,false);
    Cyl("CornPot",new Vector3(cx-0.43f,1.69f,-9.5f),0.66f,0.33f,HMetalL,parent);
    for(int cn=0;cn<5;cn++){ var cob=Sph("CornCob",new Vector3(cx+0.20f+cn*0.17f,1.65f,-9.68f+(cn%2)*0.36f),
        new Vector3(0.13f,0.27f,0.13f),new Color(.92f,.72f,.25f),parent);
     cob.transform.localRotation=Quaternion.Euler(18f,0f,-14f); }
    MarketUmbrella(parent,new Vector3(cx,2.82f,-9.5f),3.5f,ShopSign[(i+2)%ShopSign.Length]);
    Box("UmbPole",new Vector3(cx,1.74f,-9.5f),new Vector3(0.10f,1.95f,0.10f),WoodD,parent,false);
    Phase181Corniche++; // p181 corn-cart clutter fix: p180 crate/sack/stools chunky wood blocks foreground left; smaller crate/sack/stools tucked to cart, same colours/geometry
    Box("CornCrate",new Vector3(cx+1.55f,0.30f,-8.7f),Vector3.one*0.58f,WoodD,parent,false); // p173 WoodD already in chunk
    Sph("CornSack",new Vector3(cx-1.55f,0.30f,-8.8f),new Vector3(0.62f,0.58f,0.62f),Canvas,parent); // p173 Canvas already in chunk
    foreach(float stx in new[]{-0.95f,0f,0.95f})
     Box("Stool",new Vector3(cx+stx,0.21f,-7.0f),new Vector3(0.42f,0.42f,0.42f),Wood,parent,false); }
   for(int bd=0;bd<7;bd++){ float bx=-30f+bd*9f+(float)(rng.NextDouble()-.5)*5f;
    float by=13f+(float)rng.NextDouble()*7f, bz=18f+(float)rng.NextDouble()*38f;
    Beam("NileBird",new Vector3(bx-0.55f,by+0.22f,bz),new Vector3(bx,by,bz),0.045f,HBlack,parent);
    Beam("NileBird",new Vector3(bx,by,bz),new Vector3(bx+0.55f,by+0.22f,bz),0.045f,HBlack,parent); }
   if(i%3==1){ Phase193Corniche++; // p193 tea-cart fix: p192 cart/umbrella/stools chunky blocks; smaller/lower, same colours/geometry
    Box("TeaCart",new Vector3(-19f,0.86f,-9f),new Vector3(2.32f,1.34f,1.44f),Color.Lerp(ShopSign[2],HStone,0.5f),parent,true); // p73 faded
    MarketUmbrella(parent,new Vector3(-19f,2.82f,-9f),3.6f,ShopSign[0]); // p73
    Box("UmbPole",new Vector3(-19f,1.78f,-9f),new Vector3(0.10f,2.0f,0.10f),WoodD,parent,false);
    Sph("Teapot",new Vector3(-19.5f,1.72f,-9f),Vector3.one*0.36f,new Color(.85f,.85f,.87f),parent);
    for(int st=0;st<3;st++) Box("Stool",new Vector3(-21.2f+st*1.25f,0.24f,-6.9f),
        new Vector3(0.47f,0.48f,0.47f),Wood,parent,false);
   }
   if(i==1||i==3||i==5||i==6)
    Felucca(parent,rig,new Vector3((float)(rng.NextDouble()-.5)*36f,0.02f,26f+(float)rng.NextDouble()*30f),
        0.95f+(float)rng.NextDouble()*0.35f,(float)rng.NextDouble()*50f-25f,rng);
  }

  // Felucca (فلوكة): hull, lateen yard + triangular sail, crates, lantern.
  // Parts stay uncombined under a "Felucca" root; FeluccaRig bobs the root.
  void Felucca(Transform parent,FeluccaRig rig,Vector3 pos,float scale,float rotY,System.Random rng){
   var root=new GameObject("Felucca"); root.transform.SetParent(parent,false);
   root.transform.localPosition=pos; root.transform.localRotation=Quaternion.Euler(0f,rotY,0f);
   root.transform.localScale=Vector3.one*scale;
   var t=root.transform;
   Box("Hull",new Vector3(0,0.35f,0),new Vector3(7.2f,0.85f,1.9f),WoodD,t,false);
   var bow=Box("Bow",new Vector3(4.1f,0.75f,0),new Vector3(1.9f,0.7f,1.15f),WoodD,t,false);
   bow.transform.localRotation=Quaternion.Euler(0f,0f,26f);
   var stern=Box("Stern",new Vector3(-4.0f,0.7f,0),new Vector3(1.7f,0.7f,1.3f),WoodD,t,false);
   stern.transform.localRotation=Quaternion.Euler(0f,0f,-22f);
   Box("Deck",new Vector3(0,0.82f,0),new Vector3(6.6f,0.14f,1.55f),Wood,t,false);
   Box("Gunwale",new Vector3(0,0.95f,0.85f),new Vector3(6.8f,0.16f,0.14f),DomeTeal,t,false);
   Box("Gunwale",new Vector3(0,0.95f,-0.85f),new Vector3(6.8f,0.16f,0.14f),DomeTeal,t,false);
   Box("Bench",new Vector3(-2.2f,1.05f,0),new Vector3(0.7f,0.14f,1.4f),Wood,t,false);
   Box("Crate",new Vector3(2.4f,1.3f,0.2f),Vector3.one*0.85f,Wood,t,false);
   Sph("Sack",new Vector3(1.4f,1.2f,-0.25f),new Vector3(0.8f,0.7f,0.8f),new Color(.78f,.68f,.50f),t);
   Beam("Mast",new Vector3(0.4f,0.8f,0),new Vector3(0.9f,7.6f,0),0.2f,WoodD,t);
   Beam("Yard",new Vector3(-3.6f,9.2f,0.06f),new Vector3(3.9f,1.9f,0.06f),0.15f,WoodD,t);
   // p78 sail cloth: brighter off-white weave (Canvas in shade read as
   // plain brown board), horizontal seams both faces, faded teal foot
   // band, a repair patch and bolt-rope edges. Seams interpolate across
   // the lateen triangle A(peak) B(clew) C(tack).
   var sA=new Vector3(-3.45f,8.95f,0.06f); var sB=new Vector3(3.75f,2.05f,0.06f);
   var sC=new Vector3(-2.7f,1.55f,0.06f);
   Phase128Corniche++; // p128 sail read: p127 sail plain brown triangle, seams invisible
   Phase241Corniche++; Tri("Sail",sA,sB,sC,new Color(1.20f,1.13f,.96f),t); // p241 sail not blown beige board
   foreach(float sd in new[]{0.045f,-0.045f}){
    for(int sm=1;sm<=3;sm++){ float f=sm/4f; // 3 seams/side (renderer budget)
     Beam("SailSeam",Vector3.Lerp(sA,sC,f)+Vector3.forward*sd,
          Vector3.Lerp(sA,sB,f)+Vector3.forward*sd,0.07f,
          new Color(.60f,.55f,.44f),t); }
    Beam("SailFootBand",Vector3.Lerp(sC,sB,0.02f)+Vector3.up*0.22f+Vector3.forward*sd,
         Vector3.Lerp(sC,sB,0.92f)+Vector3.up*0.22f+Vector3.forward*sd,0.26f,DomeTeal,t);
    Beam("SailBoltRope",sA+Vector3.forward*sd,sC+Vector3.forward*sd,0.05f,WoodD,t);
    Beam("SailBoltRope",sC+Vector3.forward*sd,sB+Vector3.forward*sd,0.05f,WoodD,t); }
   var patch=Box("SailPatch",new Vector3(-1.15f,4.35f,0.11f),
       new Vector3(1.15f,0.80f,0.03f),DomeTeal,t,false); // p241 visible teal repair patch
   patch.transform.localRotation=Quaternion.Euler(0f,0f,-14f);
   var patch2=Box("SailPatch",new Vector3(-1.15f,4.35f,0.01f),
       new Vector3(1.15f,0.80f,0.03f),DomeTeal,t,false); // p241 visible teal repair patch
   patch2.transform.localRotation=patch.transform.localRotation;
   Beam("Rope",new Vector3(0.9f,7.6f,0),new Vector3(4.6f,1.3f,0),0.05f,WoodD,t);
   Beam("Rope",new Vector3(0.9f,7.6f,0),new Vector3(-4.4f,1.2f,0),0.05f,WoodD,t);
   Beam("Rope",new Vector3(-2.7f,1.55f,0.06f),new Vector3(-3.6f,1.0f,0),0.05f,WoodD,t);
   Box("Flag",new Vector3(1.35f,7.45f,0),new Vector3(0.95f,0.5f,0.05f),DomeTeal,t,false);
   Sph("Lantern",new Vector3(-3.7f,1.65f,0),Vector3.one*0.4f,LitGlass,t);
   rig.Register(t,(float)rng.NextDouble()*6.28f);
  }

  // One 78m canal segment (ترعة) down the east edge: water, west towpath with
  // railing, east fields with crop rows and palms, reeds along both banks.
  void CanalChunk(Transform parent,System.Random rng,float segZ){
   Box("CanalWater",new Vector3(0,0f,0),new Vector3(24f,0.1f,78f),WaterC,parent,false);
   for(int s=0;s<6;s++) Box("Current",new Vector3((float)(rng.NextDouble()-.5)*16f,0.07f,
       (float)(rng.NextDouble()-.5)*66f),new Vector3(0.55f,0.03f,8f+(float)rng.NextDouble()*10f),WaterL,parent,false);
   Box("Towpath",new Vector3(-17f,0.09f,0),new Vector3(10f,0.18f,78f),Paving,parent,false);
   Box("BankWall",new Vector3(-12.4f,-0.1f,0),new Vector3(1.6f,1.0f,78f),StoneD,parent,false);
   // railing curb keeps the bike out; gap where the bridge crosses (z=0)
   if(Mathf.Abs(Mathf.Abs(segZ)-39f)<1f){
    float gz=segZ<0?1f:-1f; // gap at the end nearest z=0
    Box("RailCurb",new Vector3(-12.6f,0.38f,-gz*4.5f),new Vector3(0.45f,0.55f,69f),StoneD,parent,true);
   } else Box("RailCurb",new Vector3(-12.6f,0.38f,0),new Vector3(0.45f,0.55f,78f),StoneD,parent,true);
   Box("RailTop",new Vector3(-12.6f,1.42f,0),new Vector3(0.14f,0.14f,78f),RailGreen,parent,false);
   Box("RailMid",new Vector3(-12.6f,0.98f,0),new Vector3(0.09f,0.09f,78f),RailGreen,parent,false);
   for(int p=0;p<13;p++) Box("RailPost",new Vector3(-12.6f,0.95f,-36f+p*6f),
       new Vector3(0.16f,1.05f,0.16f),RailGreen,parent,false);
   // east bank: fields with crop rows, palm line, dirt track
   Box("Field",new Vector3(27f,0.05f,0),new Vector3(30f,0.5f,78f),Field,parent,false);
   for(int r=0;r<5;r++) Box("CropRow",new Vector3(17f+r*5.5f,0.36f,0),
       new Vector3(1.7f,0.22f,78f),r%2==0?FieldD:Reed,parent,false);
   Box("DirtTrack",new Vector3(14.8f,0.32f,0),new Vector3(2.6f,0.06f,78f),
       new Color(.66f,.55f,.42f),parent,false);
   Palm(parent,rng,15.5f,-22f); Palm(parent,rng,15.5f,14f);
   if(rng.NextDouble()<0.7) Palm(parent,rng,-19f,(float)(rng.NextDouble()-.5)*50f);
   for(int r2=0;r2<9;r2++){ float rz=(float)(rng.NextDouble()-.5)*72f; // reeds (بوص)
    float rx=(r2%2==0?-11.2f:11.2f)+(float)(rng.NextDouble()-.5)*1.2f;
    Box("Reeds",new Vector3(rx,0.55f,rz),new Vector3(0.7f,1.7f,0.7f),Reed,parent,false);
    Box("Reeds",new Vector3(rx+0.5f,0.4f,rz+0.6f),new Vector3(0.5f,1.3f,0.5f),FieldD,parent,false); }
   foreach(float lz in new[]{-26f,26f}){
    Box("LampPost",new Vector3(-20f,3f,lz),new Vector3(0.24f,6f,0.24f),RailGreen,parent,false);
    Sph("LampGlobe",new Vector3(-20f,6.25f,lz),Vector3.one*0.55f,LitGlass,parent); }
   Box("Bench",new Vector3(-15.5f,0.55f,0),new Vector3(0.8f,0.16f,3f),Wood,parent,false);
   Box("BenchBack",new Vector3(-16.05f,1.05f,0),new Vector3(0.13f,0.7f,3f),Wood,parent,false);
   if(segZ<-200f){ // sluice gate (هدّار) closing the south end of the canal
    Box("SluiceDeck",new Vector3(0,2.6f,-36f),new Vector3(27f,0.5f,3.2f),StoneD,parent,true);
    foreach(float px in new[]{-12f,-4f,4f,12f})
     Box("SluicePier",new Vector3(px,1.1f,-36f),new Vector3(1.6f,3.2f,2.6f),Stone,parent,true);
    foreach(float gx in new[]{-8f,0f,8f})
     Box("SluiceGate",new Vector3(gx,0.9f,-36f),new Vector3(6.2f,2.4f,0.35f),RailGreen,parent,false);
    foreach(float px in new[]{-12f,12f})
     Sph("LampGlobe",new Vector3(px,3.6f,-36f),Vector3.one*0.55f,LitGlass,parent);
   }
   if(Mathf.Abs(segZ-39f)<1f){ // moored rowboat by the east bank, near the bridge
    var boat=new GameObject("Rowboat"); boat.transform.SetParent(parent,false);
    boat.transform.localPosition=new Vector3(8.5f,0.02f,20f);
    boat.transform.localRotation=Quaternion.Euler(0f,14f,0f);
    Box("Hull",new Vector3(0,0.3f,0),new Vector3(1.7f,0.7f,5.6f),new Color(.25f,.4f,.65f),boat.transform,false);
    Box("Deck",new Vector3(0,0.68f,0),new Vector3(1.35f,0.12f,5.0f),Wood,boat.transform,false);
    Box("Bench",new Vector3(0,0.85f,-1.2f),new Vector3(1.3f,0.12f,0.6f),Wood,boat.transform,false);
    Box("Crate",new Vector3(0,1.1f,1.4f),Vector3.one*0.8f,Wood,boat.transform,false);
    Beam("Oar",new Vector3(0.8f,0.9f,-0.6f),new Vector3(2.1f,0.15f,0.9f),0.09f,WoodD,boat.transform);
   }
  }

  // Arched road bridge over the canal on the z=0 road: segmented deck the bike
  // can ride, parapets, piers, arch ribs, lamps, east landing into the fields.
  void Bridge(Transform parent,System.Random rng){
   float DeckY(float x)=>0.45f+2.1f*(1f-Mathf.Pow(x/40f,2f));
   for(int s=0;s<9;s++){ float x=-36f+s*9f, y=DeckY(x);
    float slope=-Mathf.Atan(2f*2.1f*x/1600f)*Mathf.Rad2Deg;
    var deck=Box("BridgeDeck",new Vector3(x,y,0),new Vector3(9.6f,0.55f,12f),StoneD,parent,true);
    deck.transform.localRotation=Quaternion.Euler(0f,0f,slope);
    var surf=Box("BridgeRoad",new Vector3(x,y+0.32f,0),new Vector3(9.6f,0.1f,10.6f),
        new Color(.16f,.16f,.17f),parent,false);
    surf.transform.localRotation=Quaternion.Euler(0f,0f,slope);
    var dash=Box("Dash",new Vector3(x,y+0.375f,0),new Vector3(3.2f,0.01f,0.35f),
        new Color(.9f,.85f,.6f),parent,false);
    dash.transform.localRotation=Quaternion.Euler(0f,0f,slope);
    foreach(float pz in new[]{-5.75f,5.75f}){
     var par=Box("Parapet",new Vector3(x,y+0.95f,pz),new Vector3(9.6f,1.05f,0.45f),Stone,parent,true);
     par.transform.localRotation=Quaternion.Euler(0f,0f,slope);
     var cope=Box("ParapetTop",new Vector3(x,y+1.55f,pz),new Vector3(9.6f,0.18f,0.7f),DomeTeal,parent,false);
     cope.transform.localRotation=Quaternion.Euler(0f,0f,slope);
     Phase201Landmarks+=2; // p201 parapet posts + gold edge line read at distance
     var post=Box("ParapetPost",new Vector3(x,y+1.15f,pz),new Vector3(0.55f,1.5f,0.72f),StoneD,parent,false);
     post.transform.localRotation=Quaternion.Euler(0f,0f,slope);
     var edge=Box("DeckEdge",new Vector3(x,y+0.42f,pz*0.92f),new Vector3(9.6f,0.09f,0.28f),Gold,parent,false);
     edge.transform.localRotation=Quaternion.Euler(0f,0f,slope);
     // arch rib under the deck edge
     Beam("ArchRib",new Vector3(x-4.5f,DeckY(x-4.5f)-0.7f,pz),new Vector3(x+4.5f,DeckY(x+4.5f)-0.7f,pz),
         0.55f,StoneD,parent);
    }
   }
   foreach(float rs in new[]{-1f,1f}){ // approach ramps: road level up to deck
    var ramp=Box("BridgeRamp",new Vector3(rs*43.5f,0.28f,0),new Vector3(8f,0.4f,10.6f),
        new Color(.16f,.16f,.17f),parent,true);
    ramp.transform.localRotation=Quaternion.Euler(0f,0f,rs*4.5f); }
   foreach(float px in new[]{-8f,8f}){ // piers standing in the canal
    Box("Pier",new Vector3(px,0.6f,0),new Vector3(2.6f,3.6f,10.5f),Stone,parent,true);
    Phase201Landmarks+=4; // p201 pier ablaq band + cutwater noses
    Box("PierBand",new Vector3(px,1.9f,0),new Vector3(2.85f,0.55f,10.7f),DomeTeal,parent,false);
    foreach(float pz in new[]{-5.9f,5.9f}){
     var nose=Box("Cutwater",new Vector3(px,0.7f,pz),new Vector3(1.7f,2.6f,1.7f),StoneD,parent,false);
     nose.transform.localRotation=Quaternion.Euler(0f,45f,0f); } }
   // p201 arch face rings on both elevations + twin gate pylons each end:
   // the bridge was a thin pale slab from the towpath (p200 bridge shot)
   Phase201Landmarks+=40;
   foreach(float pz in new[]{-6.15f,6.15f})
    for(int s2=0;s2<13;s2++){ float ax=-30f+s2*5f;
     Beam("ArchRing",new Vector3(ax,DeckY(ax)-0.85f,pz),
         new Vector3(ax+5f,DeckY(ax+5f)-0.85f,pz),0.85f,DomeTeal,parent);
     Beam("ArchRingGold",new Vector3(ax,DeckY(ax)-1.45f,pz),
         new Vector3(ax+5f,DeckY(ax+5f)-1.45f,pz),0.32f,Gold,parent); }
   foreach(float gx in new[]{-40f,40f}) foreach(float gz2 in new[]{-6.4f,6.4f}){
    Box("BridgeGate",new Vector3(gx,3.1f,gz2),new Vector3(1.7f,6.2f,1.7f),Stone,parent,true);
    Box("BridgeGateBase",new Vector3(gx,0.6f,gz2),new Vector3(2.3f,1.2f,2.3f),StoneD,parent,false);
    foreach(float by in new[]{2.2f,4.4f})
     Box("BridgeGateAblaq",new Vector3(gx,by,gz2),new Vector3(1.84f,0.6f,1.84f),StoneD,parent,false);
    Box("BridgeGateCap",new Vector3(gx,6.45f,gz2),new Vector3(2.25f,0.5f,2.25f),DomeTeal,parent,false);
    SphHi("BridgeGateDome",new Vector3(gx,7.35f,gz2),new Vector3(1.8f,1.4f,1.8f),DomeTeal,parent);
    Sph("BridgeGateBall",new Vector3(gx,8.4f,gz2),Vector3.one*0.44f,Gold,parent);
    Sph("BridgeGateLamp",new Vector3(gx,5.35f,gz2*0.86f),Vector3.one*0.58f,LitGlass,parent); }
   foreach(float lx in new[]{-27f,0f,27f}) foreach(float lz in new[]{-5.75f,5.75f}){
    Box("BridgeLamp",new Vector3(lx,DeckY(lx)+3.4f,lz),new Vector3(0.22f,4.2f,0.22f),RailGreen,parent,false);
    Sph("LampGlobe",new Vector3(lx,DeckY(lx)+5.75f,lz),Vector3.one*0.6f,LitGlass,parent); }
   // name board on the south parapet, read from the towpath
   Box("BridgeSign",new Vector3(0,DeckY(0)+0.95f,-6.05f),new Vector3(10.5f,1.25f,0.14f),new Color(.10f,.20f,.34f),parent,false); // p201 cream on navy
   Box("BridgeSign",new Vector3(0,DeckY(0)+0.95f,6.05f),new Vector3(10.5f,1.25f,0.14f),new Color(.10f,.20f,.34f),parent,false);
   Box("BridgeSignTrim",new Vector3(0,DeckY(0)+1.64f,-6.06f),new Vector3(10.7f,0.12f,0.16f),Gold,parent,false);
   Box("BridgeSignTrim",new Vector3(0,DeckY(0)+1.64f,6.06f),new Vector3(10.7f,0.12f,0.16f),Gold,parent,false);
   Phase201Landmarks+=4;
   SignText(parent,"كوبري الترعة",new Vector3(0,DeckY(0)+0.95f,-6.2f),0f,0.85f,9.8f);
   SignText(parent,"كوبري الترعة",new Vector3(0,DeckY(0)+0.95f,6.2f),180f,0.85f,9.8f);
   // east landing: road stub into the fields + palms + crates
   Box("LandingRoad",new Vector3(52f,0.22f,0),new Vector3(26f,0.44f,10.6f),new Color(.16f,.16f,.17f),parent,true);
   for(int ld=0;ld<4;ld++) Box("LandingDash",new Vector3(43f+ld*6f,0.445f,0),
       new Vector3(3f,0.01f,0.35f),new Color(.9f,.85f,.6f),parent,false); // 20A flush dashes
   Palm(parent,rng,46f,-9f); Palm(parent,rng,58f,9f); Palm(parent,rng,63f,-8f);
   Box("Crate",new Vector3(44f,0.45f,7.5f),Vector3.one*0.9f,Wood,parent,false);
   Box("Crate",new Vector3(44f,1.32f,7.5f),Vector3.one*0.82f,new Color(.62f,.47f,.30f),parent,false);
   Cyl("Barrel",new Vector3(45.4f,0.55f,7.2f),0.75f,1.1f,new Color(.25f,.4f,.65f),parent);
  }

  // ---- traffic lights ---------------------------------------------------------
  // One group per intersection, added to `chunks` so ChunkCuller culls it by
  // distance. Poles/heads/dim lamps combine into a few meshes; the single lit
  // lamp per head stays dynamic with a shared emissive material swapped by one
  // TrafficLightRig updater (no per-lamp Update, 2 dynamic draws per visible
  // intersection). Corners avoid (+8.5,+8.5), where PoliceSystem puts its lamps.
  void TrafficLightGrid(float pitch,float totalX,float totalZ){
   var rig=new GameObject("TrafficLights").AddComponent<TrafficLightRig>();
   for(int ix=0;ix<=blocksX;ix++) for(int iz=0;iz<=blocksZ;iz++){
    var center=new Vector3(-totalX/2+ix*pitch,0,-totalZ/2+iz*pitch);
    var group=new GameObject($"Lights_{ix}_{iz}"); group.transform.SetParent(transform,false);
    group.transform.position=center; chunks.Add(group.transform);
    LightPole(group.transform,center,new Vector3(8.6f,0,-8.6f),true,rig);   // NS axis
    LightPole(group.transform,center,new Vector3(-8.6f,0,8.6f),false,rig);  // EW axis
   }
  }
  void LightPole(Transform group,Vector3 center,Vector3 corner,bool ns,TrafficLightRig rig){
   var statik=new GameObject("Static"); statik.transform.SetParent(group,false);
   // p60: housing was a big pure-black hanging box in every shot.
   // Smaller head, dark grey-green painted metal (never Color.black),
   // thinner pole/arm, and a lighter back panel + ribs so the rear
   // face the player actually sees has structure. All batch boxes in
   // flat colours -> vertex-merged, zero new renderers.
   var housing=new Color(.17f,.19f,.18f); var housingBack=new Color(.24f,.26f,.24f);
   Box("LightPole",corner+new Vector3(0,2.7f,0),new Vector3(0.20f,5.4f,0.20f),new Color(.30f,.31f,.33f),statik.transform,false);
   Vector3 toCenter=-corner.normalized; toCenter.y=0;
   var arm=Box("LightArm",corner+toCenter*1.9f+new Vector3(0,5.35f,0),new Vector3(4.2f,0.14f,0.14f),
       new Color(.30f,.31f,.33f),statik.transform,false);
   arm.transform.localRotation=Quaternion.Euler(0f,Mathf.Atan2(-toCenter.z,toCenter.x)*Mathf.Rad2Deg,0f);
   Vector3 head=corner+toCenter*3.6f+new Vector3(0,4.75f,0);
   Box("LightHead",head,new Vector3(0.48f,1.34f,0.48f),housing,statik.transform,false);
   Box("LightHeadBack",head-toCenter*0.26f,new Vector3(0.03f,1.20f,0.40f),housingBack,statik.transform,false) // thickness along arm axis
       .transform.localRotation=Quaternion.Euler(0f,Mathf.Atan2(-toCenter.z,toCenter.x)*Mathf.Rad2Deg,0f);
   foreach(float ry in new[]{0.42f,0f,-0.42f}) // back ribs / lamp doors
    Box("LightHeadRib",head-toCenter*0.285f+new Vector3(0,ry,0),new Vector3(0.02f,0.05f,0.34f),housing,statik.transform,false)
       .transform.localRotation=Quaternion.Euler(0f,Mathf.Atan2(-toCenter.z,toCenter.x)*Mathf.Rad2Deg,0f);
   Box("LightVisor",head+new Vector3(0,0.72f,0),new Vector3(0.62f,0.10f,0.62f),housing,statik.transform,false);
   foreach(float dy in new[]{0.42f,0f,-0.42f}) // dim lamp sockets (combined)
    Sph("LampSocket",head+new Vector3(0,dy,0),Vector3.one*0.34f,new Color(.20f,.20f,.20f),statik.transform);
   Box("PedSignal",corner+new Vector3(0,2.6f,0),new Vector3(0.42f,0.60f,0.26f),housing,statik.transform,false);
   var lamp=Sph("Lamp",head+new Vector3(0,0.42f,0),Vector3.one*0.38f,new Color(1f,.15f,.1f),group);
   rig.Register(lamp.GetComponent<Renderer>(),center,ns,head);
  }

  // Merge a root's static meshes by shared material: thousands of boxes ->
  // a few dozen draw calls. Source objects without colliders are destroyed;
  // collider carriers keep their collider with the renderer disabled.
  static void CombineChunk(Transform chunk,bool castShadow=true){
   var groups=new Dictionary<Material,List<CombineInstance>>();
   // Phase 59: flat matte colours bake into ONE vertex-coloured mesh
   // per chunk (StaticCombiner.IsVertexEligible); textured/glossy/
   // emissive materials keep their per-material Combined renderer.
   var vItems=new List<StaticCombiner.VertexItem>();
   var sources=new List<MeshFilter>();
   if(batchItems.TryGetValue(chunk,out var items)){
    batchItems.Remove(chunk);
    foreach(var item in items){
     var mtx=Matrix4x4.TRS(item.t.localPosition,item.t.localRotation,item.t.localScale);
     if(StaticCombiner.IsVertexEligible(item.mat)){
      vItems.Add(new StaticCombiner.VertexItem{mesh=item.mesh,subMesh=0,
       matrix=mtx,color=item.mat.color}); continue; }
     if(!groups.TryGetValue(item.mat,out var list))
      groups[item.mat]=list=new List<CombineInstance>();
     // Sources root is identity under the chunk: local TRS is chunk-local.
     list.Add(new CombineInstance{mesh=item.mesh,transform=mtx});
    }
   }
   foreach(var mf in chunk.GetComponentsInChildren<MeshFilter>()){
    var r=mf.GetComponent<Renderer>(); if(!r||!mf.sharedMesh||!r.enabled) continue;
    if(mf.name=="Lamp") continue; // dynamic traffic lamp, material swapped at runtime
    bool dynamic=false; // felucca parts bob at runtime, never combined
    for(var t=mf.transform;t&&t!=chunk;t=t.parent) if(t.name.StartsWith("Felucca")||t.name=="MetroGateBarrier"){ dynamic=true; break; } // p251 gate barriers slide
    if(dynamic){ if(mf.name=="MetroGateBarrier") mf.transform.SetParent(chunk,false); continue; } // p251 survive Sources purge
    var mtx2=chunk.worldToLocalMatrix*mf.transform.localToWorldMatrix;
    if(StaticCombiner.IsVertexEligible(r.sharedMaterial))
     vItems.Add(new StaticCombiner.VertexItem{mesh=mf.sharedMesh,subMesh=0,
      matrix=mtx2,color=r.sharedMaterial.color});
    else{
     if(!groups.TryGetValue(r.sharedMaterial,out var list)) groups[r.sharedMaterial]=list=new List<CombineInstance>();
     list.Add(new CombineInstance{mesh=mf.sharedMesh,transform=mtx2}); }
    sources.Add(mf);
   }
   if(vItems.Count>0){
    var vgo=new GameObject("Combined"); vgo.transform.SetParent(chunk,false);
    vgo.AddComponent<MeshFilter>().sharedMesh=
      StaticCombiner.BuildVertexMesh(vItems,"CombinedVertexMesh");
    var vr=vgo.AddComponent<MeshRenderer>();
    vr.sharedMaterial=StaticCombiner.VertexMaterial;
    vr.shadowCastingMode=castShadow?UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.Off; }
   foreach(var kv in groups){
    var go=new GameObject("Combined"); go.transform.SetParent(chunk,false);
    var mesh=new Mesh(); mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
    mesh.CombineMeshes(kv.Value.ToArray(),true,true);
    // Phase 32: bump maps need tangents; primitive sources carry them,
    // custom frond/awning meshes do not -- rebuild only when missing.
    if(mesh.tangents==null||mesh.tangents.Length!=mesh.vertexCount)
     mesh.RecalculateTangents();
    go.AddComponent<MeshFilter>().sharedMesh=mesh;
    var r=go.AddComponent<MeshRenderer>(); r.sharedMaterial=kv.Key;
    r.shadowCastingMode=castShadow?UnityEngine.Rendering.ShadowCastingMode.On:UnityEngine.Rendering.ShadowCastingMode.Off;
   }
   var srcRoot=chunk.Find("Sources");
   foreach(var mf in sources){
    if(mf.GetComponent<Collider>()){ // keep collider, drop renderer
     mf.GetComponent<Renderer>().enabled=false;
     if(srcRoot) mf.transform.SetParent(chunk,false); // local coords unchanged (Sources is identity)
    } else if(!srcRoot) Object.DestroyImmediate(mf.gameObject);
   }
   if(srcRoot) Object.DestroyImmediate(srcRoot.gameObject); // thousands of sources at once
  }
  // Phase73 tiered market umbrella (see HeroDistrict.Umbrella): the old
  // 5.6m x 0.7m saturated disc read as a floating green pill over stalls.
  void MarketUmbrella(Transform parent,Vector3 pos,float dia,Color col){
   Color faded=Color.Lerp(col,Canvas,0.34f);
   Cyl("Umbrella",pos,dia,0.07f,faded,parent);
   Cyl("UmbrellaTier",pos+Vector3.up*0.17f,dia*0.68f,0.07f,
       Color.Lerp(col,Canvas,0.18f),parent);
   Cyl("UmbrellaTier",pos+Vector3.up*0.32f,dia*0.38f,0.07f,faded,parent);
   Sph("UmbrellaFinial",pos+Vector3.up*0.48f,Vector3.one*0.22f,HWoodD,parent);
   for(int i=0;i<8;i++){ float a=i*Mathf.PI/4f;
    Sph("UmbrellaScallop",pos+new Vector3(Mathf.Cos(a)*(dia/2f-0.08f),-0.06f,
        Mathf.Sin(a)*(dia/2f-0.08f)),Vector3.one*(dia*0.085f),
        i%2==0?faded:Canvas,parent); }
  }
  void Places(System.Random rng){
   // Phase73: phase72 "facade-flush" kiosks were still centred INSIDE the
   // building footprints (e.g. food at (24,12), wall at z=10, 4m-deep body
   // z=10..14) -- only a blank saturated slab showed at the wall plane:
   // the blue/orange/yellow placeholder boxes in every phase72 shot, sign
   // and awning buried in the Kenney model. Now each service is a shallow
   // Egyptian lean-to كشك proud of the facade on the 3m pavement: back
   // against the wall (wall plane +/-10), 1.7m deep body, lit opening with
   // shelves/goods, counter, striped supported awning, bordered Arabic
   // sign, side posters, crates/barrel. Front is local -Z; yaw turns it
   // to the street. Place.TriggerPos is an unrotated world (0,0,-4.5)
   // offset (Interiors.cs), so the holder is offset to land the trigger
   // exactly on the pavement marker in front of the kiosk.
   (string name,string svc,Vector3 pos,float yaw,Color c)[] defs={
    ("بنزينة الحارة","fuel",new Vector3(9.15f,0,-24),90f,ShopSign[3]),
    ("ورشة عم حسن","repair",new Vector3(-9.15f,0,24),-90f,new Color(.3f,.34f,.4f)),
    ("مطعم البرنس","food",new Vector3(20.5f,0,9.15f),0f,ShopSign[0]),
    ("بيتك","rest",new Vector3(-24,0,-9.15f),180f,ShopSign[4]),
    ("محل هدوم","customize",new Vector3(46,0,-9.15f),180f,ShopSign[1]),
    ("سمسار البيوت","house",new Vector3(-46,0,-9.15f),180f,ShopSign[2]),
    ("قسم الشرطة","police",new Vector3(24,0,-9.15f),180f,new Color(.10f,.18f,.42f))}; // p227
   foreach(var d in defs){
    var go=new GameObject("Place_"+d.svc); go.transform.SetParent(transform,false);
    go.transform.localRotation=Quaternion.Euler(0f,d.yaw,0f);
    Vector3 front=Quaternion.Euler(0f,d.yaw,0f)*Vector3.back;
    Vector3 marker=d.pos+front*2.7f;
    go.transform.position=marker+Vector3.forward*4.5f; // trigger == marker
    var body=new GameObject("KioskBody"); body.transform.SetParent(go.transform,false);
    body.transform.localPosition=Quaternion.Euler(0f,-d.yaw,0f)*(d.pos-go.transform.position)
        +Vector3.up*0.28f; // sit on pavement top
    Transform t=body.transform;
    Color faded=Color.Lerp(d.c,HStone,0.55f), awnC=Color.Lerp(d.c,Canvas,0.36f);
    Box("KioskShadow",new Vector3(0,0.02f,-0.5f),new Vector3(6.6f,0.04f,3.9f),
        new Color(.16f,.14f,.12f),t,false); // contact grounding on pavement
    Box("KioskPlinth",new Vector3(0,0.22f,0),new Vector3(5.9f,0.44f,2.0f),HStoneD,t,false);
    Box("KioskStep",new Vector3(0,0.07f,-1.3f),new Vector3(4.6f,0.14f,0.65f),HStone,t,false);
    Box("Kiosk",new Vector3(0,1.85f,0),new Vector3(5.6f,3.1f,1.7f),faded,t,true);
    foreach(float px in new[]{-2.68f,2.68f}) foreach(float pz in new[]{-0.78f,0.78f})
     Box("KioskPost",new Vector3(px,1.85f,pz),new Vector3(0.3f,3.1f,0.3f),HWhite,t,false);
    Box("KioskCornice",new Vector3(0,3.36f,0),new Vector3(5.95f,0.16f,2.05f),HWhite,t,false);
    Box("KioskRoof",new Vector3(0,3.52f,0),new Vector3(6.15f,0.2f,2.25f),
        new Color(.42f,.35f,.28f),t,false);
    // lit serving opening: shelves + goods rows + mullions + counter
    Box("KioskOpening",new Vector3(-0.45f,1.78f,-0.87f),new Vector3(4.1f,2.15f,0.14f),ShopGlowC,t,false);
    for(int sh=0;sh<2;sh++){
     Box("KioskShelf",new Vector3(-0.45f,1.32f+sh*0.82f,-0.97f),
         new Vector3(3.8f,0.08f,0.3f),HWood,t,false);
     for(int g=0;g<6;g++)
      Box("KioskGoods",new Vector3(-2.05f+g*0.64f,1.58f+sh*0.82f,-0.99f),
          new Vector3(0.44f,0.44f,0.24f),Goods[(g+sh*3)%Goods.Length],t,false);
    }
    foreach(float mx in new[]{-2.35f,-0.45f,1.45f})
     Box("KioskMullion",new Vector3(mx,1.78f,-1.0f),new Vector3(0.13f,2.15f,0.08f),HMetal,t,false);
    Box("KioskLowerPanel",new Vector3(-0.45f,0.55f,-0.89f),new Vector3(4.3f,0.62f,0.1f),awnC,t,false);
    Box("KioskCounter",new Vector3(-0.45f,0.94f,-1.18f),new Vector3(4.7f,0.13f,0.6f),HWood,t,false);
    foreach(float bx in new[]{-2.3f,1.4f})
     Beam("KioskBracket",new Vector3(bx,0.55f,-0.88f),new Vector3(bx,0.9f,-1.4f),0.07f,HMetal,t);
    // glazed door leaf at the right bay
    Box("KioskDoor",new Vector3(2.05f,1.55f,-0.88f),new Vector3(1.05f,2.6f,0.12f),HWoodD,t,false);
    Box("KioskDoorGlass",new Vector3(2.05f,2.05f,-0.96f),new Vector3(0.72f,1.15f,0.06f),HLit,t,false);
    Box("KioskDoorHandle",new Vector3(1.68f,1.45f,-0.98f),new Vector3(0.09f,0.42f,0.07f),Gold,t,false);
    // side poster boards (both cheeks read dressed from along the street)
    foreach(float sx in new[]{-1f,1f}){
     Box("KioskPoster",new Vector3(sx*2.84f,1.95f,-0.1f),new Vector3(0.08f,1.7f,1.15f),HWhite,t,false);
     Box("KioskPosterArt",new Vector3(sx*2.89f,2.2f,-0.1f),new Vector3(0.05f,0.95f,0.88f),awnC,t,false);
     Box("KioskPosterBar",new Vector3(sx*2.89f,1.42f,-0.1f),new Vector3(0.05f,0.3f,0.88f),HLit,t,false);
    }
    // p243: kiosk back was a plain mint/green wall from the market lane.
    // Dress it: inset panel, barred window, back door, colour stripes,
    // and the service name readable from behind too.
    Phase243Facades++;
    Box("KioskBackPanel",new Vector3(-0.45f,1.85f,0.87f),new Vector3(4.1f,2.3f,0.10f),HWhite,t,false);
    Box("KioskBackWindow",new Vector3(-1.35f,2.05f,0.94f),new Vector3(1.5f,1.25f,0.08f),HGlass,t,false);
    foreach(float bx in new[]{-1.85f,-1.35f,-0.85f})
     Box("KioskBackBar",new Vector3(bx,2.05f,0.99f),new Vector3(0.06f,1.25f,0.05f),HMetal,t,false);
    Box("KioskBackDoor",new Vector3(1.55f,1.45f,0.90f),new Vector3(1.05f,2.5f,0.10f),HWoodD,t,false);
    Box("KioskBackDoorGlass",new Vector3(1.55f,1.95f,0.97f),new Vector3(0.68f,0.95f,0.05f),HLit,t,false);
    Box("KioskBackStripe",new Vector3(-0.45f,0.72f,0.94f),new Vector3(4.1f,0.34f,0.06f),d.c,t,false);
    SignText(t,d.name,new Vector3(-0.45f,3.02f,0.96f),180f,0.42f,3.8f);
    // bordered Arabic sign board on roof struts, lit underline
    foreach(float sx in new[]{-2.2f,2.2f})
     Beam("KioskSignStrut",new Vector3(sx,3.55f,-0.5f),new Vector3(sx,4.15f,-0.95f),0.08f,HMetal,t);
    Box("Sign",new Vector3(0,4.02f,-0.98f),new Vector3(6.0f,1.0f,0.26f),d.c,t,false);
    Box("SignInset",new Vector3(0,4.02f,-1.13f),new Vector3(5.6f,0.7f,0.06f),HWhite,t,false);
    Box("SignPanel",new Vector3(0,4.02f,-1.17f),new Vector3(5.3f,0.52f,0.05f),d.c,t,false);
    Box("SignGlow",new Vector3(0,3.47f,-1.12f),new Vector3(6.0f,0.09f,0.07f),HLit,t,false);
    SignText(t,d.name,new Vector3(0,4.02f,-1.22f),0f,0.54f,5.0f);
    // p201 service identity: tall totem sign readable down the street,
    // coloured fascia band, warm under-sign light strip, and one hero
    // prop per service (pumps/tyres/menu/rack) instead of generic crates.
    Phase201Landmarks+=14;
    Beam("TotemPole",new Vector3(-3.35f,0f,-2.05f),new Vector3(-3.35f,6.4f,-2.05f),0.18f,HMetal,t);
    Box("TotemSign",new Vector3(-3.35f,5.65f,-2.05f),new Vector3(1.5f,1.85f,0.16f),d.c,t,false);
    Box("TotemInset",new Vector3(-3.35f,5.65f,-2.15f),new Vector3(1.15f,1.5f,0.06f),HWhite,t,false);
    Box("TotemMark",new Vector3(-3.35f,5.95f,-2.20f),new Vector3(0.75f,0.75f,0.05f),d.c,t,false)
      .transform.localRotation=Quaternion.Euler(0f,0f,45f);
    Box("TotemBar",new Vector3(-3.35f,5.12f,-2.20f),new Vector3(0.85f,0.18f,0.05f),Gold,t,false);
    // p243 totem + roof-sign backs dressed (blank beige boards over market)
    Box("TotemInsetBack",new Vector3(-3.35f,5.65f,-1.95f),new Vector3(1.15f,1.5f,0.06f),HWhite,t,false);
    Box("TotemMarkBack",new Vector3(-3.35f,5.95f,-1.90f),new Vector3(0.75f,0.75f,0.05f),d.c,t,false)
      .transform.localRotation=Quaternion.Euler(0f,0f,45f);
    Box("TotemBarBack",new Vector3(-3.35f,5.12f,-1.90f),new Vector3(0.85f,0.18f,0.05f),Gold,t,false);
    Box("SignInsetBack",new Vector3(0,4.02f,-0.83f),new Vector3(5.6f,0.7f,0.06f),HWhite,t,false);
    Box("SignPanelBack",new Vector3(0,4.02f,-0.79f),new Vector3(5.3f,0.52f,0.05f),d.c,t,false);
    SignText(t,d.name,new Vector3(0,4.02f,-0.74f),180f,0.54f,5.0f);
    Sph("TotemLamp",new Vector3(-3.35f,6.78f,-2.05f),Vector3.one*0.4f,HLit,t);
    Box("FasciaBand",new Vector3(0,3.28f,-0.92f),new Vector3(5.75f,0.34f,0.10f),d.c,t,false);
    Box("FasciaGlow",new Vector3(0,3.06f,-0.95f),new Vector3(5.75f,0.08f,0.06f),HLit,t,false);
    if(d.svc=="fuel"){ // twin pumps with screens, hoses, price totem bars
     foreach(float px in new[]{-2.15f,-0.75f}){
      Box("Pump",new Vector3(px,0.95f,-1.72f),new Vector3(0.72f,1.5f,0.5f),HWhite,t,false);
      Box("PumpTop",new Vector3(px,1.78f,-1.72f),new Vector3(0.82f,0.18f,0.58f),d.c,t,false);
      Box("PumpScreen",new Vector3(px,1.32f,-1.99f),new Vector3(0.48f,0.42f,0.05f),HLit,t,false);
      Box("PumpPanel",new Vector3(px,0.72f,-1.99f),new Vector3(0.48f,0.55f,0.05f),d.c,t,false);
      Beam("PumpHose",new Vector3(px+0.38f,1.45f,-1.72f),new Vector3(px+0.52f,0.55f,-1.72f),0.07f,HBlack,t); }
     Box("PumpIsland",new Vector3(-1.45f,0.10f,-1.72f),new Vector3(2.5f,0.2f,1.0f),HStoneD,t,false);
    } else if(d.svc=="repair"){ // tyre stack + tool board
     for(int i=0;i<3;i++){ Cyl("Tyre",new Vector3(-2.35f,0.28f+i*0.42f,-1.55f),0.95f,0.20f,HBlack,t);
      Cyl("TyreHub",new Vector3(-2.35f,0.28f+i*0.42f,-1.55f),0.42f,0.21f,HMetal,t); }
     Box("ToolBoard",new Vector3(-0.9f,1.55f,-1.02f),new Vector3(1.5f,1.7f,0.08f),HWoodD,t,false);
     foreach(float tx in new[]{-1.35f,-0.9f,-0.45f})
      Box("Tool",new Vector3(tx,1.55f,-1.10f),new Vector3(0.14f,0.95f,0.05f),HMetal,t,false);
    } else if(d.svc=="food"){ // menu board + serving pot
     Box("MenuBoard",new Vector3(-2.45f,1.15f,-1.75f),new Vector3(0.95f,1.7f,0.09f),HWoodD,t,false);
     Box("MenuPaper",new Vector3(-2.45f,1.25f,-1.82f),new Vector3(0.72f,1.35f,0.04f),HWhite,t,false);
     foreach(float my in new[]{1.65f,1.3f,0.95f})
      Box("MenuLine",new Vector3(-2.45f,my,-1.86f),new Vector3(0.52f,0.09f,0.03f),d.c,t,false);
     Cyl("ServingPot",new Vector3(-0.9f,1.22f,-1.25f),0.85f,0.28f,HMetal,t);
     Sph("PotLid",new Vector3(-0.9f,1.55f,-1.25f),new Vector3(0.8f,0.35f,0.8f),HMetal,t);
    } else if(d.svc=="customize"){ // clothes rack with coloured garments
     Beam("RackBar",new Vector3(-2.6f,2.05f,-1.65f),new Vector3(-0.7f,2.05f,-1.65f),0.07f,HMetal,t);
     foreach(float rx in new[]{-2.6f,-0.7f})
      Beam("RackLeg",new Vector3(rx,0.05f,-1.65f),new Vector3(rx,2.05f,-1.65f),0.07f,HMetal,t);
     for(int i=0;i<5;i++)
      Box("Garment",new Vector3(-2.38f+i*0.42f,1.45f,-1.65f),new Vector3(0.34f,1.05f,0.07f),
          Goods[i%Goods.Length],t,false);
    } else if(d.svc=="house"){ // key sign + house silhouette board
     Box("HouseBoard",new Vector3(-2.3f,1.5f,-1.7f),new Vector3(1.15f,1.5f,0.09f),HWhite,t,false);
     Box("HouseBody",new Vector3(-2.3f,1.25f,-1.78f),new Vector3(0.72f,0.62f,0.04f),d.c,t,false);
     Box("HouseRoof",new Vector3(-2.3f,1.72f,-1.78f),new Vector3(0.85f,0.3f,0.04f),HWoodD,t,false)
       .transform.localRotation=Quaternion.Euler(0f,0f,45f);
     Sph("KeyRing",new Vector3(-1.15f,1.75f,-1.72f),Vector3.one*0.34f,Gold,t);
     Beam("KeyShaft",new Vector3(-1.15f,1.6f,-1.72f),new Vector3(-1.15f,0.95f,-1.72f),0.09f,Gold,t);
    } else if(d.svc=="police"){ // p227 shield board + red/blue lamps
     Box("ShieldBoard",new Vector3(-2.3f,1.55f,-1.7f),new Vector3(1.15f,1.6f,0.09f),HWhite,t,false);
     Box("Shield",new Vector3(-2.3f,1.62f,-1.78f),new Vector3(0.78f,0.95f,0.04f),d.c,t,false);
     Box("ShieldStar",new Vector3(-2.3f,1.78f,-1.82f),new Vector3(0.42f,0.42f,0.03f),Gold,t,false)
       .transform.localRotation=Quaternion.Euler(0f,0f,45f);
     Box("ShieldBar",new Vector3(-2.3f,1.18f,-1.82f),new Vector3(0.6f,0.14f,0.03f),Gold,t,false);
     Sph("LampRed",new Vector3(-1.15f,2.5f,-1.72f),Vector3.one*0.34f,new Color(.9f,.15f,.15f),t);
     Sph("LampBlue",new Vector3(-0.72f,2.5f,-1.72f),Vector3.one*0.34f,new Color(.15f,.3f,.95f),t);
     Beam("LampBar",new Vector3(-1.35f,2.28f,-1.72f),new Vector3(-0.52f,2.28f,-1.72f),0.07f,HMetal,t);
    } else { // rest: doorstep planters + welcome mat
     foreach(float px in new[]{-2.35f,1.15f}){
      Cyl("DoorPot",new Vector3(px,0.32f,-1.7f),0.62f,0.30f,HWoodD,t);
      Sph("DoorPlant",new Vector3(px,0.85f,-1.7f),new Vector3(0.85f,0.7f,0.85f),FieldD,t); }
     Box("WelcomeMat",new Vector3(-0.45f,0.06f,-1.85f),new Vector3(1.9f,0.05f,0.85f),d.c,t,false);
    }
    // striped sloped awning: valance scallops, front bar, poles, rods, lanterns
    for(int s=0;s<7;s++){
     float x=-2.46f+s*0.82f;
     var strip=Box("Awning",new Vector3(x,3.08f,-1.58f),new Vector3(0.84f,0.1f,1.55f),
         s%2==0?awnC:Canvas,t,false);
     strip.transform.localRotation=Quaternion.Euler(-16f,0f,0f);
     Box("AwningValance",new Vector3(x,2.68f,-2.3f),new Vector3(0.68f,0.38f,0.07f),
         s%2==0?Canvas:awnC,t,false);
    }
    Beam("AwningBar",new Vector3(-2.87f,2.86f,-2.3f),new Vector3(2.87f,2.86f,-2.3f),0.11f,awnC,t);
    foreach(float px in new[]{-2.68f,2.68f}){
     Beam("AwningPole",new Vector3(px,0.02f,-2.22f),new Vector3(px,2.84f,-2.22f),0.12f,HMetal,t);
     Cyl("AwningFoot",new Vector3(px,0.05f,-2.22f),0.44f,0.05f,HMetal,t);
     Beam("AwningRod",new Vector3(px,2.15f,-0.88f),new Vector3(px,2.8f,-2.2f),0.06f,HMetal,t);
    }
    foreach(float lx in new[]{-1.8f,1.8f}){
     Beam("KioskLanternCord",new Vector3(lx,2.86f,-2.15f),new Vector3(lx,2.58f,-2.15f),0.04f,HBlack,t);
     Sph("KioskLantern",new Vector3(lx,2.42f,-2.15f),Vector3.one*0.34f,HLit,t);
    }
    // crates + ribbed barrel beside the booth, on the pavement
    Box("Crate",new Vector3(3.45f,0.45f,-0.9f),Vector3.one*0.9f,HWood,t,false);
    Box("CrateBatten",new Vector3(3.45f,0.93f,-0.9f),new Vector3(0.94f,0.07f,0.2f),HWoodD,t,false);
    Box("Crate",new Vector3(3.5f,1.3f,-0.85f),Vector3.one*0.78f,new Color(.62f,.47f,.30f),t,false);
    Sph("KioskSack",new Vector3(3.45f,0.38f,0.25f),new Vector3(0.95f,0.76f,0.95f),HStone,t);
    Cyl("Barrel",new Vector3(-3.45f,0.55f,-0.9f),0.78f,0.55f,
        Color.Lerp(new Color(.25f,.4f,.65f),HStone,0.35f),t);
    Cyl("BarrelRib",new Vector3(-3.45f,0.82f,-0.9f),0.84f,0.06f,HMetal,t);
    Cyl("BarrelRib",new Vector3(-3.45f,0.3f,-0.9f),0.84f,0.06f,HMetal,t);
    // pavement marker ring (trigger point), small enough to sit on the walk
    Cyl("Marker",new Vector3(0,0.03f,-2.7f),2.4f,0.03f,new Color(1f,.8f,.15f),t);
    Cyl("MarkerCore",new Vector3(0,0.055f,-2.7f),1.5f,0.025f,HWhite,t);
    var place=go.AddComponent<Place>(); place.placeName=d.name; place.service=d.svc; place.player=player;
    // Phase 59: static merge; sign text + collider survive.
    StaticCombiner.Combine(go.transform,"P59Place");
   }
  }
  // Two dedicated asphalt materials: the aggregate texture tiles at world
  // scale (~7m) along each orientation instead of stretching over the whole
  // 624m slab. +2 combined renderers in the roads root, total.
  static Material roadMatV,roadMatH;
  static Material RoadMat(bool vertical){
   var m=vertical?roadMatV:roadMatH;
   if(!m){ m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    var asphalt=new Color(.172f,.174f,.186f); // p196 cooler/darker road vs warm pavements (was .198 dusty: street read flat grey-beige)
    m.color=asphalt; // set both names: grazing-angle shots washed pale in testing
    if(m.HasProperty("_BaseColor")) m.SetColor("_BaseColor",asphalt);
    if(m.HasProperty("_Color")) m.SetColor("_Color",asphalt);
    // finish (0.30 grazing sheen + aggregate bump) set by SetTex kind 4
    SetTex(m,4,vertical?3f:134f,vertical?134f:3f); // p103 ~4.7m tile: 7m tile + halved contrast read flat in p102
    if(vertical) roadMatV=m; else roadMatH=m; }
   return m; }
  // p203 wet asphalt: rain darkens the road and raises smoothness so it
  // mirrors sky/lamps; pavements darken less. Called by WeatherSystem as
  // wetness eases in/out; dry values are the p196 originals.
  public static void SetWetness(float w){
   var dry=new Color(.172f,.174f,.186f);
   var wet=new Color(.085f,.095f,.115f);
   foreach(var m in new[]{roadMatV,roadMatH}){ if(!m)continue;
    var c=Color.Lerp(dry,wet,w); m.color=c;
    if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c);
    if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",Mathf.Lerp(0.24f,0.88f,w));
    if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",Mathf.Lerp(0f,0.25f,w)); }
   foreach(var m in new[]{walkMatV,walkMatH}){ if(!m)continue;
    var c=Color.Lerp(HPave,HPave*0.62f,w); m.color=c;
    if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c);
    if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",Mathf.Lerp(0.30f,0.62f,w)); }
  }
  // p103 sidewalk material at world scale: shared HPave concrete repeated
  // 2x over a 64m walk box = 32m tiles, so pavements were pale flat slabs
  // in every shot. Dedicated mats repeat the 3m concrete tile along the
  // walk (1.5m slab quarters + joints), +2 combined renderers total.
  static Material walkMatV,walkMatH;
  static Material WalkMat(bool vertical){
   var m=vertical?walkMatV:walkMatH;
   if(!m){ m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    m.color=HPave;
    if(m.HasProperty("_BaseColor")) m.SetColor("_BaseColor",HPave);
    if(m.HasProperty("_Color")) m.SetColor("_Color",HPave);
    SetTex(m,3,vertical?1f:21f,vertical?21f:1f);
    if(vertical) walkMatV=m; else walkMatH=m; }
   return m; }
  // p104 ground-slab materials: market lane slabs and corniche promenade
  // boxes carried ad-hoc colours that matched no surface kind, so 2,880+
  // foreground slabs rendered flat vertex colour (p103 cart/corniche).
  // Two offset variants per tint of the concrete kind at ~3m texture
  // scale; per-slab hash picks the variant so joints/grain never align
  // into a grid, replacing dozens of per-tone flat materials per chunk.
  static readonly Material[] groundMats=new Material[8]; // p105 four offsets per tint (was two: joints aligned)
  static Material GroundMat(bool corniche,int variant){
   int idx=(corniche?4:0)+((variant%4)+4)%4; Phase105Ground++;
   var m=groundMats[idx];
   if(!m){ m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    var tint=corniche?new Color(.425f,.415f,.375f):new Color(.398f,.348f,.268f); // p196 rich warm market stone / cooler corniche stone
    m.color=tint;
    if(m.HasProperty("_BaseColor")) m.SetColor("_BaseColor",tint);
    if(m.HasProperty("_Color")) m.SetColor("_Color",tint);
    SetTex(m,3,0.42f,0.42f,(idx%4)*0.23f,((idx*3)%4)*0.19f); // p196 finer tile pattern on slabs
    groundMats[idx]=m; }
   return m; }
  void Road(Vector3 pos,Vector3 size){
   Phase103Road++;
   bool vertical=size.z>size.x;
   Box("Road",pos,size,new Color(.16f,.16f,.17f),roadsRoot,false,RoadMat(vertical));
   // Phase 16 street narrowing by eye: polished dark wheel tracks on both
   // lanes + sandy dust drifts against both kerbs (existing road materials,
   // 4 long boxes per street, under the dashes/zebras). The 14m carriageway
   // stops reading as one empty slab; tracks run through junctions like
   // real tyre polish. Lane centres match TrafficAI's +-3.2 offset.
   // 20A flush skins (asphalt top = pos.y+0.020): tyre polish is two
   // 0.55m bands per lane at the +-0.75m tyre lines, not one 1.35m slab;
   // kerb dust narrows to the gutter. Tops: dust +0.024, polish +0.025.
   // p73: full-length unbroken bands crossing every junction in both
   // directions read as a dark tramline grid in the p72 closeup (p71's
   // lighter bands read as a pale grid -- colour alone cannot fix it,
   // rendered asphalt sits between the two). Tyre polish is now broken
   // segments with gaps, slight lateral wander and alternating tone a
   // shade under the asphalt, and stops before each junction like the
   // dashes; kerb dust is segmented the same way.
   float roadLen=vertical?size.z:size.x;
   float SegHash(float a,float b){ float h=Mathf.Sin(a*127.1f+b*311.7f)*43758.5453f;
    return h-Mathf.Floor(h); }
   foreach(float sd in new[]{-1f,1f}){
    foreach(float tw in new[]{-0.75f,0.75f})
     for(int i=0;i<Mathf.FloorToInt(roadLen/14f);i++){
      float along=-roadLen/2f+i*14f+7f;
      if(Mathf.Abs(along/78f-Mathf.Round(along/78f))*78f<13f) continue; // junction mouth
      float h1=SegHash(along,sd*3.2f+tw+(vertical?pos.x:pos.z));
      float h2=SegHash(along*1.7f,tw*9f+(vertical?pos.x:pos.z));
      float lat=sd*3.2f+tw+(h1-0.5f)*0.22f, segLen=4.2f+h2*2.0f; // p97 shorter: p96 tracks read as dark planks in foreground
      Box("WheelTrack",pos+(vertical?new Vector3(lat,0.0225f,along+(h2-0.5f)*1.5f)
                                     :new Vector3(along+(h2-0.5f)*1.5f,0.0225f,lat)),
          vertical?new Vector3(0.24f,0.005f,segLen):new Vector3(segLen,0.005f,0.24f),
          (i+(tw>0?1:0))%2==0?new Color(.292f,.288f,.280f)
                              :new Color(.302f,.298f,.290f),roadsRoot,false); // p97 up toward rendered asphalt: vertex skins render darker than textured road
     }
    for(int i=0;i<Mathf.FloorToInt(roadLen/16f);i++){
     float along=-roadLen/2f+i*16f+8f;
     if(Mathf.Abs(along/78f-Mathf.Round(along/78f))*78f<12f) continue;
     float h1=SegHash(along*0.9f,sd*6.72f+(vertical?pos.x:pos.z));
     float segLen=9f+h1*3.5f;
     Box("KerbDust",pos+(vertical?new Vector3(sd*6.72f,0.022f,along)
                                  :new Vector3(along,0.022f,sd*6.72f)),
         vertical?new Vector3(0.32f,0.004f,segLen):new Vector3(segLen,0.004f,0.32f),
         new Color(.268f,.250f,.208f),roadsRoot,false); // p73 segmented, subdued
    }
   }
   // p85 road-surface breakup: p84 carriageway still read as one flat
   // grey slab in every shot. Large, very low-contrast warm/cool tonal
   // fields (staggered per lane, stopping at junctions) + faded broken
   // edge lines between driving and parking lanes. All flush skins in
   // the merged roads root, under tracks/dashes, no new renderers.
   foreach(float sd in new[]{-1f,1f}){
    for(int i=0;i<Mathf.FloorToInt(roadLen/13f);i++){
     float along=-roadLen/2f+i*13f+6.5f+(sd>0?6.5f:0f);
     if(Mathf.Abs(along/78f-Mathf.Round(along/78f))*78f<14f) continue;
     float h1=SegHash(along*0.7f,sd*11f+(vertical?pos.x:pos.z));
     Color tone=h1<0.5f?new Color(.262f,.254f,.242f):new Color(.254f,.256f,.252f); // p97 fields up: p96 lane-sized dark rectangles
     float tlen=9.5f+h1*2.5f;
     Box("RoadTone",pos+(vertical?new Vector3(sd*3.15f,0.021f,along)
                                  :new Vector3(along,0.021f,sd*3.15f)),
         vertical?new Vector3(6.1f,0.003f,tlen):new Vector3(tlen,0.003f,6.1f),
         tone,roadsRoot,false);
    }
    for(int i=0;i<Mathf.FloorToInt(roadLen/7f);i++){
     float along=-roadLen/2f+i*7f+3.5f;
     if(Mathf.Abs(along/78f-Mathf.Round(along/78f))*78f<11f) continue;
     if(SegHash(along*1.3f,sd*17f+(vertical?pos.x:pos.z))<0.25f) continue; // worn away
     Box("EdgeLine",pos+(vertical?new Vector3(sd*4.92f,0.023f,along)
                                  :new Vector3(along,0.023f,sd*4.92f)),
         vertical?new Vector3(0.14f,0.005f,3.4f):new Vector3(3.4f,0.005f,0.14f),
         new Color(.63f,.62f,.55f),roadsRoot,false); // p95 edge line readable at night
    }
   }
   int n=Mathf.FloorToInt((vertical?size.z:size.x)/8f);
   // Phase 14 road wear: the 14m streets read as empty dark slabs. Deterministic
   // hash (no rng plumbing) places asphalt patches, tar-snakes, cracks,
   // manholes and edge drains, and fades alternate centre dashes; all batch
   // boxes in existing colours, combined into the roads root (~+600 items).
   float Hash(float a,float b){ float h=Mathf.Sin(a*127.1f+b*311.7f)*43758.5453f;
    return h-Mathf.Floor(h); }
   for(int i=0;i<n;i++){ Vector3 p=pos; if(vertical) p.z=-size.z/2+i*8f+4f; else p.x=-size.x/2+i*8f+4f;
    // skip dashes inside intersections (crosswalks live there)
    float along=vertical?p.z:p.x;
    if(Mathf.Abs(along/78f-Mathf.Round(along/78f))*78f<10f) continue;
    // p84 worn centre paint: p83 dashes were long clean cream planks.
    // Two shorter segments with a chipped gap, alternating faded tones;
    // same merged roads root, no new renderer.
    for(int ds=0;ds<2;ds++){
     Color dash=(i+ds)%3==0?new Color(.70f,.68f,.58f):new Color(.83f,.81f,.71f); // p95 dashes up: p94 night markings dim
     float doff=ds==0?-0.82f:0.82f;
     Vector3 dp=p+Vector3.up*0.024f+(vertical?new Vector3(0f,0f,doff):new Vector3(doff,0f,0f));
     Box("Dash",dp,vertical?new Vector3(0.22f,0.008f,1.42f):new Vector3(1.42f,0.008f,0.22f),dash,roadsRoot,false); }
    float h1=Hash(along,vertical?pos.x:pos.z), h2=Hash(along*1.7f,vertical?pos.x+9f:pos.z+9f);
    float lat=(h1-0.5f)*9f; // lateral offset inside the carriageway
    Vector3 q=p+(vertical?new Vector3(lat,0f,(h2-0.5f)*4f):new Vector3((h2-0.5f)*4f,0f,lat));
    if(h1<0.42f){ // p108 patched asphalt: p107 foreground patches were
     // single pale-grey rectangles (planks) with a full seam frame.
     // Now three overlapping offset sub-slabs in near-asphalt tones,
     // each slightly rotated, tar only as two partial edge strips.
     Phase108Road++;
     float pw2=1.0f+h2*1.1f, pl2=1.4f+h1*1.8f;
     for(int ps2=0;ps2<3;ps2++){
      float f0=ps2/3f, latO=(Hash(along+ps2*3.1f,lat)-0.5f)*pw2*0.55f;
      float segL=pl2*(0.42f+Hash(along*2f+ps2,lat+5f)*0.22f);
      float segW=pw2*(0.72f+Hash(along+ps2,lat*2f)*0.38f);
      Vector3 pq=q+(vertical?new Vector3(latO,0f,(f0-0.33f)*pl2)
                             :new Vector3((f0-0.33f)*pl2,0f,latO));
      // reuse existing road-skin tones (scuffB/trench/seam) so merged
      // roads gain no new material groups / renderers
      // p108b: .25 skins rendered pale grey vs textured asphalt;
      // crack/grate tones (.188/.190) sit on the road surface
      Color pc=ps2==1?new Color(.252f,.254f,.262f) // p109b flat skins render far darker than textured asphalt: .19 = black plank
             :(h2<0.5f?new Color(.238f,.240f,.248f):new Color(.252f,.254f,.262f)); // scuff tones reused
      var patch=Box("RoadPatch",pq+Vector3.up*(0.024f+ps2*0.0015f),
          vertical?new Vector3(segW,0.007f,segL):new Vector3(segL,0.007f,segW),
          pc,roadsRoot,false);
      patch.transform.localRotation=Quaternion.Euler(0f,(Hash(along+ps2*7f,lat)-0.5f)*9f,0f); }
     foreach(float sd2 in new[]{-1f,1f}){ // partial tar edge, not a frame
      if(sd2<0f&&h2<0.35f) continue;
      Vector3 sq=q+(vertical?new Vector3(sd2*pw2*0.52f,0f,(h2-0.5f)*pl2*0.4f)
                             :new Vector3((h2-0.5f)*pl2*0.4f,0f,sd2*pw2*0.52f));
      Box("RoadPatchSeam",sq+Vector3.up*0.023f,
          vertical?new Vector3(0.07f,0.006f,pl2*0.55f):new Vector3(pl2*0.55f,0.006f,0.07f),
          new Color(.208f,.202f,.192f),roadsRoot,false); } // p109b tar edge a shade under patch, not black frame
    } else if(h1<0.62f){ // tar snake: two thin angled segments, not a plank
     for(int cs=0;cs<2;cs++){
      var cq=q+(vertical?new Vector3((cs-0.5f)*0.5f,0f,(cs-0.5f)*1.9f)
                        :new Vector3((cs-0.5f)*1.9f,0f,(cs-0.5f)*0.5f));
      var crack=Box("Crack",cq+Vector3.up*0.025f,
          vertical?new Vector3(0.05f,0.008f,2.1f):new Vector3(2.1f,0.008f,0.05f),
          new Color(.188f,.192f,.204f),roadsRoot,false); // p93 crack softened
      crack.transform.localRotation=Quaternion.Euler(0f,(h2-0.5f)*44f+(cs==0?-13f:13f),0f); } }
    // 20A manhole flush: HCyl height is a half-height, so 0.04 meant an
    // 80mm disc standing 45mm proud of the road (blob in the shots).
    if(i%4==1){ var mp=p+(vertical?new Vector3(h2<0.5f?-3.4f:3.4f,0f,2f)
                                   :new Vector3(2f,0f,h2<0.5f?-3.4f:3.4f));
     ManholeCover(roadsRoot,mp,0.023f); } // p74 detailed cover
    if(i%3==0){ // gutter drain grate against alternate kerbs
     float side=(i/3)%2==0?-6.35f:6.35f;
     var dp=p+(vertical?new Vector3(side,0f,-2f):new Vector3(-2f,0f,side));
     Phase108Road++; // p108 drain: p107 pale grey plank; darker/smaller
     Box("GutterDrain",dp+Vector3.up*0.024f,
         vertical?new Vector3(0.68f,0.008f,1.30f):new Vector3(1.30f,0.008f,0.68f),
         new Color(.232f,.234f,.240f),roadsRoot,false); // p109b oil tone: .188 rendered black plank
     foreach(float ds in new[]{-0.40f,0f,0.40f}) // grate slots, flush on top
      Box("DrainSlot",dp+(vertical?new Vector3(0f,0.029f,ds):new Vector3(ds,0.029f,0f)),
          vertical?new Vector3(0.48f,0.004f,0.13f):new Vector3(0.13f,0.004f,0.48f),
          new Color(.188f,.192f,.204f),roadsRoot,false); } // p109b slot shade under drain
   }
   // Sidewalks in per-block segments: the old full-length slabs ran straight
   // across every intersection mouth (pale strips over the carriageway in
   // the phase-14 shots). Segments stop at the crosswalks; block pavement
   // + painted curbs carry the corner. Concrete-textured HPave throughout.
   float hw=roadWidth/2f+1.5f, pitch2=blockSize+roadWidth;
   int segs=vertical?blocksZ:blocksX; float total=(vertical?blocksZ:blocksX)*pitch2;
   for(int i=0;i<segs;i++){ float along=-total/2f+(i+0.5f)*pitch2;
    // 20A shoulder band: a flush lighter-asphalt parking lane against
    // each kerb (stops at junctions like the walks) so the 14m carriage-
    // way reads as parking + two lanes, not one empty slab.
    if(vertical){
     Phase103Walk++; Box("Walk",new Vector3(pos.x-hw,0.06f,along),new Vector3(3f,0.12f,blockSize),HPave,roadsRoot,false,WalkMat(true));
     Phase103Walk++; Box("Walk",new Vector3(pos.x+hw,0.06f,along),new Vector3(3f,0.12f,blockSize),HPave,roadsRoot,false,WalkMat(true));
     foreach(float sd in new[]{-1f,1f})
      Box("Shoulder",new Vector3(pos.x+sd*5.85f,pos.y+0.0215f,along),
          new Vector3(2.3f,0.003f,blockSize),new Color(.205f,.208f,.218f),roadsRoot,false); // p108 shoulder near asphalt, was pale lane strip
    } else {
     Phase103Walk++; Box("Walk",new Vector3(along,0.06f,pos.z-hw),new Vector3(blockSize,0.12f,3f),HPave,roadsRoot,false,WalkMat(false));
     Phase103Walk++; Box("Walk",new Vector3(along,0.06f,pos.z+hw),new Vector3(blockSize,0.12f,3f),HPave,roadsRoot,false,WalkMat(false));
     foreach(float sd in new[]{-1f,1f})
      Box("Shoulder",new Vector3(along,pos.y+0.0215f,pos.z+sd*5.85f),
          new Vector3(blockSize,0.003f,2.3f),new Color(.205f,.208f,.218f),roadsRoot,false); // p108 shoulder near asphalt, was pale lane strip
    } }
  }
  // Zebra crossings + stop lines on all four arms of every intersection.
  // Combined into the roads root: ~20 boxes each, a handful of draw calls total.
  void Crosswalks(float pitch,float totalX,float totalZ){
   var white=new Color(.66f,.64f,.56f); // p239 zebra worn paint: p238 bars were huge bright slabs in traffic shot
   for(int ix=0;ix<=blocksX;ix++) for(int iz=0;iz<=blocksZ;iz++){
    float cx=-totalX/2+ix*pitch, cz=-totalZ/2+iz*pitch;
    // 20A flush paint (top 0.040, ~10mm over the EW asphalt): six
    // stripes spanning kerb to kerb, worn alternate only slightly dimmer
    // (the old alternate read as yellow slabs). Stripes stay elongated
    // along the road they cross, centred on each arm.
    foreach(int s in new[]{-1,1}){
     Phase109Road++; Phase110Road++; Phase114Road++;
     // p114 solid zebra bars: p113 3-segment checker (alternate +
     // dimmer middle segment) read as pale paving slabs floating on
     // the asphalt in hud/closeup/night, not paint. One solid bar per
     // stripe, single worn-white tone, 2.6m band.
     for(int i=0;i<8;i++){
       Box("Zebra",new Vector3(cx-5.95f+i*1.7f,0.036f,cz+s*9.6f),
           new Vector3(0.62f,0.008f,2.3f),white,roadsRoot,false);
       Box("Zebra",new Vector3(cx+s*9.6f,0.036f,cz-5.95f+i*1.7f),
           new Vector3(2.3f,0.008f,0.62f),white,roadsRoot,false);
     }
     // p114 solid stop line (was p84 four chipped segments = dashed)
     var sc=new Color(.62f,.60f,.52f); // p239 stop line worn, not cream beam
     Box("StopLine",new Vector3(cx-s*3.2f,0.036f,cz+s*11.6f),
         new Vector3(5.6f,0.008f,0.28f),sc,roadsRoot,false);
     Box("StopLine",new Vector3(cx+s*11.6f,0.036f,cz+s*3.2f),
         new Vector3(0.28f,0.008f,5.6f),sc,roadsRoot,false);
    }
    ManholeCover(roadsRoot,new Vector3(cx+2.5f,0f,cz-2.5f),0.033f); // p74
    // Phase 15A intersection dressing (paint/drains only, no colliders, so
    // traffic paths are untouched): worn centre diamond, turning-guide
    // dashes, corner hatching, gutter drains, a second manhole and a street
    // sign pole on the corner the traffic lights/police lamps do not use.
    var worn=new Color(.72f,.68f,.52f); var drainC=new Color(.232f,.234f,.240f); // p109b oil tone, .188 black plank
    // 20A: rotated centre diamond + diagonal corner hatches deleted --
    // they were the angled light polygons floating over the junction.
    // Turn guides stay as small flush tangent dashes on the turning arc.
    // p88 guides dimmed/shrunk: at full worn-paint brightness they
    // completed the p87 scuff ring and read as one painted circle
    var guideC=new Color(.50f,.47f,.38f);
    for(int q=0;q<4;q++) for(int dsh=0;dsh<2;dsh++){
     float a=(q*90f+24f+dsh*42f)*Mathf.Deg2Rad;
     var guide=Box("TurnGuide",new Vector3(cx+Mathf.Cos(a)*5.6f,0.036f,cz+Mathf.Sin(a)*5.6f),
         new Vector3(0.85f,0.008f,0.18f),guideC,roadsRoot,false);
     guide.transform.localRotation=Quaternion.Euler(0f,-a*Mathf.Rad2Deg-90f,0f); }
    Box("GutterDrain",new Vector3(cx+6.55f,0.036f,cz+9.8f),new Vector3(0.68f,0.008f,1.30f),drainC,roadsRoot,false);
    Box("GutterDrain",new Vector3(cx-6.55f,0.036f,cz-9.8f),new Vector3(0.68f,0.008f,1.30f),drainC,roadsRoot,false);
    Box("GutterDrain",new Vector3(cx+9.8f,0.036f,cz-6.55f),new Vector3(1.30f,0.008f,0.68f),drainC,roadsRoot,false);
    Box("GutterDrain",new Vector3(cx-9.8f,0.036f,cz+6.55f),new Vector3(1.30f,0.008f,0.68f),drainC,roadsRoot,false);
    ManholeCover(roadsRoot,new Vector3(cx-3f,0f,cz+3f),0.033f); // p74
    // street-name sign pole, SW corner (NE has the police lamp, NW/SE lights)
    var sp=new Vector3(cx-8.6f,0f,cz-8.6f);
    Box("SignPole",sp+Vector3.up*1.7f,new Vector3(0.18f,3.4f,0.18f),HMetal,roadsRoot,false);
    Cyl("SignPoleBase",sp+Vector3.up*0.25f,0.55f,0.25f,HStoneD,roadsRoot);
    Color boardC=(ix+iz)%2==0?ShopSign[1]:ShopSign[2];
    Box("StreetSign",sp+Vector3.up*3.15f,new Vector3(2.3f,0.58f,0.1f),boardC,roadsRoot,false);
    foreach(float sf in new[]{-1f,1f}){ // 20A stripe both faces
     Box("StreetSignStripe",sp+new Vector3(0f,3.15f,sf*0.07f),new Vector3(1.9f,0.3f,0.05f),HWhite,roadsRoot,false);
     Box("StreetSignStripe",sp+new Vector3(sf*0.07f,2.5f,0f),new Vector3(0.05f,0.3f,1.9f),HWhite,roadsRoot,false); }
    Box("StreetSign",sp+Vector3.up*2.5f,new Vector3(0.1f,0.58f,2.3f),boardC,roadsRoot,false);
    // p86 corner pavement pads: sidewalks stopped at each arm, leaving
    // bare asphalt L-gaps at all four corners (p85 shots: poles/signs
    // stood on carriageway). 3x3m pads join both walks, black/white
    // kerb segments on the two street edges, tactile strips facing each
    // crossing, a dropped ramp wedge and a reflector bollard per corner.
    // All batch boxes/cyls in roadsRoot: merged, no new renderers, and
    // pads sit outside the 14m carriageway so traffic paths are clear.
    foreach(float sx in new[]{-1f,1f}) foreach(float sz in new[]{-1f,1f}){
     float px=cx+sx*8.5f, pz=cz+sz*8.5f;
     Box("CornerPad",new Vector3(px,0.06f,pz),new Vector3(3f,0.12f,3f),HPave,roadsRoot,false);
     for(int k=0;k<3;k++){ float off=-1f+k*1f;
      Color kc=k%2==0?HWhite:new Color(.16f,.16f,.17f);
      Box("CornerKerb",new Vector3(px+off,0.09f,cz+sz*7.06f),new Vector3(0.96f,0.18f,0.14f),kc,roadsRoot,false);
      Box("CornerKerb",new Vector3(cx+sx*7.06f,0.09f,pz+off),new Vector3(0.14f,0.18f,0.96f),kc,roadsRoot,false); }
     // tactile warning strips set back from each kerb, facing crossings
     Box("Tactile",new Vector3(px,0.135f,cz+sz*7.55f),new Vector3(1.8f,0.03f,0.45f),
         new Color(.72f,.58f,.30f),roadsRoot,false);
     Box("Tactile",new Vector3(cx+sx*7.55f,0.135f,pz),new Vector3(0.45f,0.03f,1.8f),
         new Color(.72f,.58f,.30f),roadsRoot,false);
     // dropped ramp wedge on the diagonal + reflector bollard
     var ramp=Box("CornerRamp",new Vector3(cx+sx*7.35f,0.045f,cz+sz*7.35f),
         new Vector3(1.5f,0.09f,1.5f),HPave,roadsRoot,false);
     ramp.transform.localRotation=Quaternion.Euler(sz*5f,45f,-sx*5f);
     Cyl("CornerBollard",new Vector3(cx+sx*7.55f,0.42f,cz+sz*7.55f),0.22f,0.42f,
         new Color(.30f,.31f,.33f),roadsRoot);
     Cyl("BollardBand",new Vector3(cx+sx*7.55f,0.72f,cz+sz*7.55f),0.24f,0.07f,
         new Color(.85f,.80f,.62f),roadsRoot);
    }
    // p86 faded lane-direction arrows on each approach lane (Egyptian
    // avenues carry them; p85 arms were bare asphalt between stop line
    // and dashes). Shaft + two head strokes, worn paint, flush skins.
    foreach(int s in new[]{-1,1}){
     // NS approach: lane x=cx-s*3.2, travel direction -s in z
     float ax=cx-s*3.2f, az=cz+s*16.5f;
     Box("LaneArrow",new Vector3(ax,0.036f,az),new Vector3(0.42f,0.008f,2.6f),worn,roadsRoot,false);
     foreach(float hs in new[]{-1f,1f}){
      var ah=Box("LaneArrowHead",new Vector3(ax+hs*0.55f,0.036f,az-s*1.55f),
          new Vector3(0.36f,0.008f,1.5f),worn,roadsRoot,false);
      ah.transform.localRotation=Quaternion.Euler(0f,hs*s*38f,0f); }
     // EW approach: lane z=cz+s*3.2, travel direction -s in x
     float bx=cx+s*16.5f, bz=cz+s*3.2f;
     Box("LaneArrow",new Vector3(bx,0.036f,bz),new Vector3(2.6f,0.008f,0.42f),worn,roadsRoot,false);
     foreach(float hs in new[]{-1f,1f}){
      var ah=Box("LaneArrowHead",new Vector3(bx-s*1.55f,0.036f,bz+hs*0.55f),
          new Vector3(1.5f,0.008f,0.36f),worn,roadsRoot,false);
      ah.transform.localRotation=Quaternion.Euler(0f,-hs*s*38f,0f); }
    }
    // p87 junction-centre wear: p86 closeup/night shots were a huge
    // empty asphalt slab inside the crosswalks. Real Egyptian junctions
    // carry polished turning arcs, a patched utility trench, oil stains
    // where traffic idles and slotted corner grates. All flush skins in
    // roadsRoot (batch-merged, no colliders, traffic paths untouched).
    // p88: p87 arcs (.222, lighter than the .155 asphalt, paired radii,
    // uniform 13-degree spacing) read as dashed painted rings in the
    // closeup/night shots. Polished tyre rubber is DARKER than asphalt:
    // two dark tones, one hashed track per dash, irregular angle/radius/
    // length/width, some dashes missing entirely per quadrant.
    var scuffA=new Color(.238f,.240f,.248f); var scuffB=new Color(.252f,.254f,.262f); // p97 scuffs up: vertex skins render far darker than textured asphalt
    for(int q=0;q<4;q++) for(int dsh=0;dsh<3;dsh++){
     uint hh=(uint)(ix*73856093)^(uint)(iz*19349663)^(uint)(q*83492791)^(uint)(dsh*297121507);
     hh^=hh>>13; hh*=0x5bd1e995u; hh^=hh>>15;
     float h1=(hh&1023)/1023f, h2=((hh>>10)&1023)/1023f, h3=((hh>>20)&1023)/1023f;
     if(h1<0.22f) continue; // missing dash breaks the ring
     float a=(q*90f+16f+dsh*24f+(h2-0.5f)*14f)*Mathf.Deg2Rad;
     float rr=4.15f+h3*1.15f;
     var arc=Box("TurnScuff",new Vector3(cx+Mathf.Cos(a)*rr,0.034f,cz+Mathf.Sin(a)*rr),
         new Vector3(0.45f+h1*0.55f,0.006f,0.10f+h2*0.07f),
         h3<0.5f?scuffA:scuffB,roadsRoot,false);
     arc.transform.localRotation=Quaternion.Euler(0f,-a*Mathf.Rad2Deg-90f+(h1-0.5f)*10f,0f); }
    // p88 trench: was 0.85m wide at .228 = grey runway stripe down the
    // junction centre. Now 0.44m, near-asphalt tone, broken into three
    // patched segments with gaps, hairline seams, small dark valves.
    bool trenchNS=((ix+iz)%2==0);
    float tOff=((ix*3+iz)%3-1)*1.35f;
    Phase111Road++; var trenchC=new Color(.272f,.274f,.282f); var seamC=new Color(.246f,.248f,.256f); // p111b vertex skins render darker than textured asphalt // p111 trench narrower/shorter: p110 lineup grey plank // p109b trench at rendered-asphalt tone: p108 .19 flat skin = black plank foreground
    foreach(float segC in new[]{-4.35f,0f,4.35f}){
     float segL=segC==0f?2.55f:2.75f; // p111 bigger gaps
     Box("UtilityTrench",new Vector3(cx+(trenchNS?tOff:segC),0.035f,cz+(trenchNS?segC:tOff)),
         trenchNS?new Vector3(0.22f,0.007f,segL):new Vector3(segL,0.007f,0.22f), // p111 narrower
         trenchC,roadsRoot,false);
     foreach(float sd in new[]{-1f,1f})
      Box("TrenchSeam",new Vector3(cx+(trenchNS?tOff+sd*0.135f:segC),0.036f,cz+(trenchNS?segC:tOff+sd*0.135f)),
          trenchNS?new Vector3(0.035f,0.008f,segL):new Vector3(segL,0.008f,0.035f),
          seamC,roadsRoot,false); }
    for(int v=0;v<3;v++){ float vo=-4.4f+v*4.4f; // square valve covers on the trench
     Box("ValveCover",new Vector3(cx+(trenchNS?tOff:vo),0.038f,cz+(trenchNS?vo:tOff)),
         new Vector3(0.27f,0.008f,0.27f),new Color(.264f,.266f,.272f),roadsRoot,false); } // p111 valve smaller/near asphalt
    var oil=new Color(.232f,.234f,.240f); // p97 oil up
    // idle oil stains just inside each stop line, flattened discs
    foreach(int s in new[]{-1,1}){
     Cyl("OilStain",new Vector3(cx-s*3.2f,0.034f,cz+s*10.4f),1.15f,0.004f,oil,roadsRoot);
     Cyl("OilStain",new Vector3(cx+s*10.4f,0.034f,cz+s*3.2f),1.0f,0.004f,oil,roadsRoot); }
    // slots on the four corner grates (were plain grey slabs); positions
    // match the GutterDrain boxes above exactly
    foreach(var gp in new[]{new Vector2(6.55f,9.8f),new Vector2(-6.55f,-9.8f),
                            new Vector2(9.8f,-6.55f),new Vector2(-9.8f,6.55f)}){
     bool nsGrate=Mathf.Abs(gp.y)>Mathf.Abs(gp.x);
     for(int sl=0;sl<3;sl++){ float so=-0.5f+sl*0.5f;
      Box("GrateSlot",new Vector3(cx+gp.x+(nsGrate?0f:so),0.040f,cz+gp.y+(nsGrate?so:0f)),
          nsGrate?new Vector3(0.58f,0.005f,0.15f):new Vector3(0.15f,0.005f,0.58f),
          new Color(.188f,.192f,.204f),roadsRoot,false); } } // p109b grate slot shade
   }
  }
  static Mesh cubeMesh;
  static Mesh CubeMesh{ get{ if(!cubeMesh){ var tmp=GameObject.CreatePrimitive(PrimitiveType.Cube);
    cubeMesh=tmp.GetComponent<MeshFilter>().sharedMesh; Object.DestroyImmediate(tmp); } return cubeMesh; } }
  // Shared-cube box: hundreds of thousands are created per city build, so no
  // CreatePrimitive/collider churn; a BoxCollider is added only when asked.
  static GameObject Box(string name,Vector3 pos,Vector3 size,Color color,Transform parent,bool collide,
                        Material matOverride=null){
   if(!collide&&TryBatchMat(parent,CubeMesh,matOverride??Mat(color),pos,size,out var batched)) return batched;
   var go=new GameObject(name); go.transform.SetParent(BatchParent(parent),false);
   go.transform.localPosition=pos; go.transform.localScale=size;
   go.AddComponent<MeshFilter>().sharedMesh=CubeMesh;
   var r=go.AddComponent<MeshRenderer>(); r.sharedMaterial=matOverride??Mat(color);
   if(collide) go.AddComponent<BoxCollider>();
   else r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   return go;
  }
  // Low-poly shared meshes (HeroDistrict) instead of 515-vert primitives:
  // same size semantics (unit sphere / 2-tall cylinder), no colliders.
  static GameObject Cyl(string name,Vector3 pos,float diameter,float height,Color color,Transform parent)=>
   HPrim(name,HCylMesh,pos,new Vector3(diameter,height,diameter),color,parent);
  // Cylinder stretched between two points (ropes, handles, arch ribs).
  // Primitive cylinder is 2 units tall, hence the /2 like Cyl's height scale.
  static GameObject Beam(string name,Vector3 a,Vector3 b,float d,Color color,Transform parent){
   var go=Cyl(name,(a+b)/2f,d,(b-a).magnitude/2f,color,parent);
   go.transform.localRotation=Quaternion.FromToRotation(Vector3.up,(b-a).normalized); return go;
  }
  // Double-sided triangle (felucca sail): 2 tris, shared canvas material.
  static GameObject Tri(string name,Vector3 a,Vector3 b,Vector3 c,Color color,Transform parent){
   var go=new GameObject(name); go.transform.SetParent(parent,false);
   var mesh=new Mesh(); mesh.vertices=new[]{a,b,c}; mesh.triangles=new[]{0,1,2,0,2,1};
   mesh.normals=new[]{Vector3.forward,Vector3.forward,Vector3.forward}; /* canvas lit both sides */
   mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.up};
   go.AddComponent<MeshFilter>().sharedMesh=mesh;
   var r=go.AddComponent<MeshRenderer>(); var m=Mat(color); m.SetFloat("_Cull",0f); // double-sided sail
   r.sharedMaterial=m; r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; return go;
  }
  static GameObject Sph(string name,Vector3 pos,Vector3 scale,Color color,Transform parent)=>
   HPrim(name,HSphMesh,pos,scale,color,parent);
 }

 // Shared traffic-light phase clock: 20s cycle, NS and EW axes alternate with
 // yellow + all-red clearance, desynced per intersection. TrafficAI reads the
 // same function, so the visible lamps and the stopping behaviour always agree.
 // (PoliceSystem keeps its own simpler red-phase for offences; untouched.)
 public static class TrafficLights {
  public enum State { Green, Yellow, Red }
  public const float Cycle=20f;
  public static State StateAt(Vector3 center,bool northSouth){
   int gx=Mathf.RoundToInt(center.x/78f), gz=Mathf.RoundToInt(center.z/78f);
   float offset=(((gx*3+gz*7)%4)+4)%4*5f;
   float t=Mathf.Repeat(Time.time+offset,Cycle);
   if(northSouth) return t<8f?State.Green:t<9.5f?State.Yellow:State.Red;
   return t>=10f&&t<18f?State.Green:t>=18f&&t<19.5f?State.Yellow:State.Red;
  }
 }
 // Swaps the shared emissive lamp materials + lamp height (red top, green
 // bottom) for every registered head, 5x/s. Culled groups skip rendering;
 // material state is still correct when they come back into range.
 public class TrafficLightRig : MonoBehaviour {
  struct Lamp { public Renderer rend; public Vector3 center, head; public bool ns; public TrafficLights.State last; }
  readonly List<Lamp> lamps=new List<Lamp>();
  Material redMat, yellowMat, greenMat; float timer;
  static Material LampMat(Color c){
   var m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
   m.color=c; m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",c*1.6f); return m; }
  void Awake(){ redMat=LampMat(new Color(1f,.15f,.1f)); yellowMat=LampMat(new Color(1f,.75f,.1f));
   greenMat=LampMat(new Color(.15f,.95f,.3f)); }
  public void Register(Renderer rend,Vector3 center,bool ns,Vector3 head)=>
   lamps.Add(new Lamp{rend=rend,center=center,ns=ns,head=head,last=(TrafficLights.State)(-1)});
  void Update(){
   timer-=Time.deltaTime; if(timer>0f) return; timer=0.2f;
   for(int i=0;i<lamps.Count;i++){ var l=lamps[i]; if(!l.rend) continue;
    var s=TrafficLights.StateAt(l.center,l.ns); if(s==l.last) continue;
    l.last=s; lamps[i]=l;
    l.rend.sharedMaterial=s==TrafficLights.State.Red?redMat:s==TrafficLights.State.Yellow?yellowMat:greenMat;
    float dy=s==TrafficLights.State.Red?0.42f:s==TrafficLights.State.Yellow?0f:-0.42f; // p60 matches smaller head
    l.rend.transform.localPosition=l.head+new Vector3(0,dy,0);
   }
  }
 }
 // Bobs/rolls the feluccas at anchor. Culled chunks skip the work entirely;
 // a handful of boats, no per-boat Update.
 public class FeluccaRig : MonoBehaviour {
  struct Boat { public Transform t; public Vector3 pos; public Quaternion rot; public float phase; }
  readonly List<Boat> boats=new List<Boat>();
  public void Register(Transform t,float phase)=>
   boats.Add(new Boat{t=t,pos=t.localPosition,rot=t.localRotation,phase=phase});
  void Update(){
   float time=Time.time;
   for(int i=0;i<boats.Count;i++){ var b=boats[i];
    if(!b.t||!b.t.gameObject.activeInHierarchy) continue;
    b.t.localPosition=b.pos+Vector3.up*(Mathf.Sin(time*0.9f+b.phase)*0.12f);
    b.t.localRotation=b.rot*Quaternion.Euler(Mathf.Sin(time*0.7f+b.phase)*1.6f,0f,
        Mathf.Sin(time*0.55f+b.phase*1.7f)*2.4f);
   }
  }
 }
}
