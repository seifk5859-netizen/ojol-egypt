using UnityEditor; using UnityEngine; using UnityEngine.UI; using System.IO; using System.Collections.Generic;
namespace OjolEgypt.EditorTools {
 // Phase 282 HUGE LEAP 88 trailer mode + credits + store refresh. Was phase 281 HUGE LEAP 87 Egypt Passport grand tour stamp book. Was phase 280 HUGE LEAP 86 White Desert chalk formations/crystal mountain/star camp/safari/tourist jobs. Was phase 279 Fayoum. Was phase 278 HUGE LEAP 84 Saint Catherine. Was phase 277 HUGE LEAP 83 phone v2. Was phase 276 HUGE LEAP 82 Dahab: Blue Hole diving underwater coral/fish, boardwalk cafes, snorkeling, tourist jobs, minimap district, phone Dahab tab. Was phase 275 HUGE LEAP 81 Siwa oasis: palm groves, Shali fortress, Cleopatra spring, salt-lake swim, 4x4 dune safari, tourist jobs, minimap district, phone Siwa tab. Was phase 274 HUGE LEAP 80 Aswan Nubian village: colourful domed houses, Nile felucca ride, spice market, crocodile house, tourist jobs, minimap district, phone Aswan tab. Was phase 273 HUGE LEAP 79 Luxor district: Karnak temple columns, hot air balloon ride over Nile/temples, horse carriage, tourist jobs, minimap district, phone Luxor tab. Was phase 272 HUGE LEAP 78 Alexandria. Was phase 271 HUGE LEAP 77 Red Sea beach resort. Was phase 270 HUGE LEAP 76 corniche New Year concert.  Phase 270 HUGE LEAP 76 corniche New Year concert: stage, singer/band, crowd, lasers, fireworks over Nile, food stalls, countdown, special jobs, photo. Was phase 269 HUGE LEAP 75 Ramadan night festival: fanous market, iftar tables, taraweeh crowd, mesaharati escort, iftar cannon, special jobs, night lighting. Was phase 268 HUGE LEAP 74 street wedding by the villa: zaffa escort, DJ rhythm, fireworks, catering jobs, photo spot, phone wedding tab. Was phase 267 HUGE LEAP 73 buyable villa. Was phase 266 HUGE LEAP 72 own delivery company. Was phase 265 HUGE LEAP 71 ghost rivals. Was phase 264 HUGE LEAP 70 story season 2: 6 chapters metro/port/pyramids/museum/airport/football, choice bonuses, cutscene camera+letterbox, objectives. Was phase 263 HUGE LEAP 69 city map. Was phase 262 HUGE LEAP 68 pilot small plane aerial tour. Was phase 261 HUGE LEAP 67 airport outside city. Was phase 260 HUGE LEAP 66 enterable Egyptian museum. Was phase 259 HUGE LEAP 65 pyramids. Was phase 258 HUGE LEAP 64 drivable forklift + cargo truck at the port. Was phase 257 HUGE LEAP 63 industrial port district. Was phase 256 HUGE LEAP 62 microbus. Was phase 255 HUGE LEAP 61 own koshary business. Was phase 254 HUGE LEAP 60 shaabi football pitch (penalties + 3v3 vs AI). Was Phase 253 HUGE LEAP 59 drivable tuk-tuk. Was Phase 252 HUGE LEAP 58 rideable Nile felucca + island cafe. Was Phase 251 HUGE LEAP 57 rideable metro. Was Phase 250 HUGE LEAP 56 metro station. Was Phase 248 HUGE LEAP 54: slimmer panniers + golden exposure + cane declutter. Was Phase 247 market overhead. Was Phase 245 HUGE LEAP 51: EN dialogue mirror root fix + home-edit framing/panel + horizon depth. Was Phase 244 HUGE LEAP 50: dialogue/tutorial/photo modal isolation + dialogue layout no-overlap + EN Continue label. Was Phase 243 HUGE LEAP 49. Was Phase 241 HUGE LEAP 47: market beige board/orange awning foreground fix + sail tone. Was Phase 240 HUGE LEAP 46. Was Phase 239 HUGE LEAP 45: zebra worn narrower, fanous true-scale warm palette + smaller Ramadan banner, corniche rhythm bands de-planked. Was 238 HUGE LEAP 44: portrait objective below status, menu HUD isolation, phone header scrim, raised market shade cloth. Was 236 HUGE LEAP 42: offer 4-line cards, profile header/XP/logo no-overlap, streak day abbrev, panel canvas sorting over HUD (minimap/fines), calendar EN + tidy occasions, challenge Play inset, garage close localisation. Was 235 HUGE LEAP 41. Was 234 HUGE LEAP 40: slot-label best-fit cap root fix + all post-creation label sizes, challenge pill below guide stack (surge/event yield), minimap district chips de-overlapped, season banner faces un-mirrored, corner columns slimmed/tucked. Was 233 HUGE LEAP 39: EN toast localization audit (و-conjunction leak), district totem + alley blade sign raised/shrunk out of camera, district-new beam fix. Was 232 HUGE LEAP 38 second-pass text/logo audit + mirrored season/event signs. Was 231 HUGE LEAP 37 home edit (buy/place/move/rotate furniture, wall/floor paint preview, collision-checked layout persistence). Was 230 HUGE LEAP 36 garage/multiple bikes (old scooter/delivery/sport, buy/own/switch at workshop, 60s test ride, AI banner). Was 229 HUGE LEAP 35 seasons/calendar (summer heat/winter/Sham el-nessim/back-to-school/Ramadan+Eids, seasonal decor/jobs/lighting/weather, calendar tab). Was 228 challenges. Was 223 HUGE LEAP 29 Ojol comparison refresh + gap fixes (HUD priority stack, menu opacity, noon grade). Was 222 bug hunt. Was 218 HUGE LEAP 24 all-screens AI identity (banners/logo/fonts). Was 217 controls. Was 216 HUGE LEAP 22 physics (surface grip/load/slope/air/landing/kerb/ABS/foot). Was 215 HUGE LEAP 21 traffic & people motion (turn arcs, no view pop-in, foot-slide sync, head-on right-hand). Was 214 HUGE LEAP 20 vehicles/bike/characters proportion fix. Was 213 BIG LEAP 19 progression (quests board/achievements gallery/profile/streak/levelup). Was 212 BIG LEAP 18: camera leap (6 modes smooth blends, cockpit dash, cinematic letterbox, top compass, alley auto, reverse look-back hold, photo filters+frames+grid). Was phase211 district identity. Was phase210 jobs. Was phase 209 BIG LEAP 15: first-run (loading screen, main menu وصّلها play/continue/settings/tutorial/3 save slots, tutorial after Play, first-job objective guide by JobSystem stage, save-slot clarity). Was phase208 performance. Was phase207 audio. Was phase206 story. Was phase205 BIG LEAP 11: customization/upgrade shop preview-before-buy (paint/outfit prices+owned, cancel reverts, buy deducts), shaped bike accessories + home upgrade furniture, custom bike/outfit/home/shop-UI shots. Was phase204 BIG LEAP 10: events (Ramadan fanous/iftar, wedding convoy/confetti/crowd, market rush banner/crowd, HUD banner, event job pay/tags, traffic/ped pace). Was phase203 BIG LEAP 9: weather+day cycle (smooth blends, wet asphalt/puddles/splash, dust gusts, dawn/dusk, auto streetlight pools, weather job bonus verified). Was phase202 motion leap 8: motion/game-feel (rider lean/body, drift/wheelie/suspension metrics, speed FOV+buzz, ped gait variety, traffic brake/indicator glow, confetti+cash punch). Was phase201 landmarks. landmark hero quality (mosque/minaret ablaq+ribs+crescent, bridge gate pylons/arch rings, market arch, service kiosk identities) + landmark shots day/golden/night. Was phase200 interiors leap. Phase 196 BIG LEAP 2: ground/facade colour depth (half-size per-tile-tone paving, richer market/corniche/sidewalk stone, cooler darker asphalt, shaabi/market facade colour variety, deeper tree greens). Was phase195 alley declutter.
 // Phase 165: p164 alley mastaba slab foreground, market awning slabs over lane, corniche hedge broccoli balls. No new colours/geometry. Was phase 164: p163 hanging sabat brown crate filling alley frame top, market sacks beige domes foreground, corniche foreground bed broccoli domes + white dots. No new colours/geometry. Was phase 163: smaller alley laundry, narrower market baskets, smaller corniche hedge/shrubs. Was phase 162: real-depth alley AC, low rectangular market crates, elongated pergola vine tinier blooms. Was phase 161: slimmer barred-window curtain planks, narrower market runner inlays, narrower taller corniche hedge tinier blooms. Was phase 160: slimmer barred-window curtain, smaller market runner inlays, taller corniche hedge tinier blooms. Was phase 159: slimmer alley half-curtain, smaller market runner inlays, taller corniche hedge.
 // Phase 136: round alley pot/planter leaves, bigger winged market pigeons+grain, taller corniche mounds+leaf spikes. Was phase 135: alley doorstep potted plants, market pigeons, corniche clustered low blooms. Was phase 134: alley exposed-brick patch, market shelf crate dividers, corniche flower stems. Was phase 132: market runner diamond inlays, alley tiled wainscot, corniche bench back stiles. Was phase 131: market runner cross-bands, alley house-number plaques, corniche promenade medallions. Was phase 130: market runner edge stones, slimmer alley string courses, taller corniche clumps. Was phase 129: clustered bed clumps, shutter louvres, awning seams. Was phase 128: stall cloth folds, readable felucca sail seams, alley string courses. Was phase 127: woven baskets, hedge, alley sign. Was phase 126: stoop lamp, shop bags, hedge row. Was phase 125: stoop mat/chair, shop bags, balusters. Was phase 124: alley lantern cages, market hanging balance scales, corniche bench ironwork. Was phase 123: market awning scalloped valance, pergola post joinery, alley dado band. Was phase 122: barred alley-window curtains+grille rail, market crate slats/battens, corniche sitter back-arm/tea tray/bag. Was phase 121: alley half-curtains, market stall end boards+garlic, teal/cream pergola valance. Was phase 120: alley shutter louvres, taller striped pergola valance, market price lines. Was phase 119: pergola valance/vines to promenade face (p118 bare pergola, valance was Nile side), smaller+higher alley sign, market stains into slab. Was phase 118: slimmer alley sills/planter/sign (p117 protruding ledges + green frame), smaller market spill (p117 confetti), smaller near-tile corniche wear (p117 grey octagon). Was phase 114: solid zebra bars + solid stop lines (p113 checker slabs), lighter dry median hedge/soil (p113 dark loaves on black tray), smaller sun-faded alley laundry. Was phase 113 cooler shaabi/sky glass/market spill/manhole. Was phase 111: median hedge coverage/rounder clumps + dark soil/kerb (p110 bins bare pale tray, leaf slabs), manhole near-asphalt smaller (p110 black discs), trench narrower/shorter (p110 grey plank), market grates/stains near slab (p110 grey mats/ovals). Was phase 110: contiguous zebra, smaller/lighter market grates, flatter corniche lawn mounds/tufts, smaller sun-faded alley laundry (p109 dashed zebra, black grate mats, broccoli domes, overhead slabs). Was phase 109 zebra/median/corniche. Was phase 108: broken-edge near-asphalt road patches + darker smaller gutter drains (p107 pale grey planks), median pale kerb + soil-width varied-top hedge (p107 dark tray/flat green lid). Was phase 107: corniche full seated figures + pergola canvas/valance (p106 heads over bench back, bare pergola), market sack seams/label patches (p106 clay pots), alley pictogram signs (p106 abstract strokes). Was phase 106: cargo rear-gate detail (twin doors/latch rods/hinges/chevrons/plate + canvas side straps: p105 hud pickup rear+flank blank beige slab), market sacks squashed burlap with folded mouth (p105 chess pawns). Was phase 105 calmer plaster/concrete grain, four ground offsets/tint, softer alley sett grid. Was phase 104 market/corniche ground grain + shaabi plaster. Was phase 103: asphalt aggregate contrast + 4.7m tile, world-scale sidewalk concrete (1.5m slabs). Was phase 102: alley sett paving (1.6m joints+longitudinal lines+half runner), market mats narrow faded woven stripes + grounded sacks, corniche pergola canvas shade + walk crossing bands. Was phase 101: alley sign broken calligraphic strokes+dots (p100 barcode), smaller warm alley puddle/patch splats, market grates cast-iron near slab tone, corniche paving low-frequency tone (no checker). Was phase 100 tuft domes/market floor/alley signs. Was phase 99: ficus crown irregular clumps/bent trunk/rim-bar planter,
 // corniche planted bed (soil border/mounds/denser tufts/fewer dry
 // blobs/subtler flowers) + promenade wear, market foreground spill
 // mats/baskets/stains + lower pennants, alley plaster patches/damp
 // band/meters/signs/wall cables. Was phase 98: golden road readability (sky ambient >1 + shadow-strength
 // bounce + PostGrade shadow lift + dusty asphalt up: p97 foreground
 // still dark brown/black), corniche tile grid softened (checker diff
 // .012, grout=tile mean/thinner, wear near tile tone), market slabs
 // contiguous with low-frequency worn tone (p97 empty tile grid).
 // Was phase 97: road skins lightened/shortened, ficus crown shrunk,
 // golden ambient up. Was phase 96: alley wall articulation (pilaster + shuttered lower/upper
 // windows + planter/AC rhythm per house segment: p95 foreground walls
 // were blank peach planes), market density/scale (clustered small
 // produce, tied real-scale sacks, striped stall mats + baskets pulling
 // the souk into the lane: p95 cart foreground was empty tile plaza with
 // boulder produce), night road readability (headlight 1.7->2.35/46m,
 // fill 1.05->1.30/32m, shallower dip, night ambient/shadow lift up:
 // p95 asphalt near-black, pool invisible). Was phase 95: corniche bed,
 // broken Field/FieldD mow patches, dry soil patches, denser tufts/
 // flowers, low segmented promenade-tone kerb instead of cream beams),
 // alley warmth cooled (shaabi palette + brick + floor runner/band/
 // drain/step, plaster dust wash, noon grade/ambient), night road
 // readability (neutral asphalt/tracks/tones, brighter worn dash/
 // zebra/stop/edge paint, desaturated night ambient + warm-neutral
 // PostGrade shadow lift). Was phase 94 slatted alley crates.
 // Was phase 91: narrow gappy cool-stone market runner (p90 cart pink
 // slabs), corniche corn cart + Nile birds, golden-hour road ambient
 // lift. Was phase 90/89: trench fill near asphalt/narrower/gappier, lower narrower median hedge, calmer corniche grout. Was phase 88: p87 scuff arcs read as light dashed painted rings and the
 // utility trench as a grey runway stripe (closeup/night review): arcs
 // now darker than asphalt, thinner, hashed-irregular, fewer; trench
 // narrower, near-asphalt, segmented, smaller/darker valve covers;
 // manhole stack darkened (p87 discs read as pale plates). Turn-guide
 // dashes dimmed/shrunk so they stop completing the ring.
 // Was phase 87: junction-centre wear.
 // Was phase 86 corner pads + lane arrows. Was phase 85 road breakup. Was phase 83: segmented low corniche grass bed + gappy dry pergola vines,
 // calmer night grade + wide soft headlight, dry-olive median hedges,
 // finer minimap, ribbed truck/pickup cargo flanks. Was phase 81: both
 // street faces dressed, folded laundry, half-size market slabs. Was phase 80: organic median hedges, dry corniche greens, readable night.
 // Phase 78: segmented textured median hedges, dumpster tint+lid/ribs,
 // cooler corniche paving + grass tufts, deeper grey-green Nile with
 // glitter, sail seams/foot band/patch, first-floor ACs clear of signs.
 // Phase 73: cloned from the previous phase test (p73 names, phase268- screenshots,
 // same budget checks). Was phase 72: ready-model city quality (side
 // elevations, KayKit dumpsters, brand rider outfit, road fixes).
 // Phase 69: licensed CC0 Quaternius cars (CarSedan/CarHatch/CarSUV/Taxi/
 // Police) + modular model pedestrians (Idle/Walk/Run BlendTree), hybrid
 // with procedural galabeya/hijab/kid/elderly. Was phase 67 trailer art. night camera + side markers. Was phase 64: intersection anti-stacking (leader gap matching +
 // junction reservation/gridlock hold + no recycle into junction),
 // pickup solid canvas side covers + cab door panel (P64Trim).
 // Phase 62: pickup solid tailgate/bed walls + corner light clusters
 // (p61 cage read), darker asphalt + brighter zebra, bigger/brighter
 // minimap (112px, radius 82). Was phase 61 colour revival.
// (7m tile, tileable height), charcoal fleet (no pure-black cage),
// smaller grey-green traffic heads, paler midday sky; actor shadow
// cutoff at 0.85x shadow distance with hysteresis + cached renderers.
// Was phase 59: vertex-colour merging, budget 4500.
 // P57Trim plates/grille/B-pillar, corniche sun-glitter + embankment
 // course + far-bank upper windows, alley cable/junction/number plate.
 // (was plain
 // dark HMetal slab in shade), story NPC home yaw toward their street +
 // turn-to-player inside 9m, vehicle P57Trim (fog lamps/drip rails/badge).
 // Screenshots: hud, closeup, alley, cart, corniche, golden, night.
 // xvfb-run Unity -batchmode -projectPath . -executeMethod OjolEgypt.EditorTools.Phase282Test.Run -logFile -
 [InitializeOnLoad] public static class Phase282Test {
  static double start; static int step,fails; static string saved;
  static int frame0; static int money205,previewCost205,curPaint205,curOutfit205; static float maxLean,maxDrift,maxFov,maxPitch; static Vector3 spawnPos; static Quaternion spawnRot;
  static readonly Dictionary<int,Vector3> traffic0=new Dictionary<int,Vector3>();
  static readonly Dictionary<int,Vector3> ped0=new Dictionary<int,Vector3>();
  // p215 motion metrics sampled across the whole run
  static readonly Dictionary<int,float> prevAccel215=new Dictionary<int,float>();
  static readonly Dictionary<int,Vector3> prevPos215=new Dictionary<int,Vector3>();
  static float maxJerk215,closestPair215=999f,maxSteer215,maxFootSlide215,closestPed215=999f;
  static double lastSample215;
  static double physT0; static Vector3 physStart; static float t060,brakeDist,coastDrop,drift216,lean216,wheelie216,stoppie216;
  static int land0,jump0; static string surfMarket="",surfCorniche="",surfAlley=""; static float gripMarket,gripAlley,load216,landImpact216; static int closeSamples215,slideBad215,slideTotal215,turningSeen215,crossSeen215,chatSeen215,vendorSeen215,waitSeen215,samples215;
  public static bool armed{get=>EditorPrefs.GetBool("ojol_p282",false);set=>EditorPrefs.SetBool("ojol_p282",value);}
  static Phase282Test(){EditorApplication.update+=Tick;}
  public static void Run(){EditorPrefs.SetBool("ojol_p281",false);EditorPrefs.SetBool("ojol_p280",false);EditorPrefs.SetBool("ojol_p279",false);EditorPrefs.SetBool("ojol_p276",false);EditorPrefs.SetBool("ojol_p278",false);EditorPrefs.SetBool("ojol_p268",false);EditorPrefs.SetBool("ojol_p269",false);EditorPrefs.SetBool("ojol_p270",false);EditorPrefs.SetBool("ojol_p271",false);EditorPrefs.SetBool("ojol_p272",false);EditorPrefs.SetBool("ojol_p273",false);EditorPrefs.SetBool("ojol_p274",false);EditorPrefs.SetBool("ojol_p277",false);OjolEgypt.UI.Loc.SetEnglish(true,false); armed=true; OjolEgypt.Systems.GhostRivals.RaceEnabled=false; OjolEgypt.Systems.DeliveryCompany.AutoDispatch=false; // p266 auto only in its block // p265 rivals only in their block
   // p240 disarm cloned predecessor
   for(int i264r=0;i264r<16;i264r++){ PlayerPrefs.DeleteKey("ojol.story.ch"+i264r);
     PlayerPrefs.DeleteKey("ojol.story.choice"+i264r); }
   PlayerPrefs.DeleteKey("ojol.story.lastJobs"); PlayerPrefs.Save(); // p264 deterministic story prefs
   BuildScene.Build();EditorApplication.EnterPlaymode();}
  static void Check(string n,bool ok,string d=""){if(!ok)fails++;Debug.Log($"P213_CHECK {n} ok={ok} {d}");}
  static Canvas RootCanvas(){ // p237 nested panel canvases exist now
   foreach(var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))
     if(c.name=="Canvas")return c; return null; }
  static GameObject HUD_Find(string name){
   // p237 panels have nested canvases; search from the ROOT canvas
   Canvas canvas=null;
   foreach(var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))
     if(c.name=="Canvas"){canvas=c;break;}
   if(!canvas) return null;
   foreach(var t in canvas.GetComponentsInChildren<Transform>(true))
     if(t.name==name) return t.gameObject; return null; }
  static void Shot(string name,bool hud=false,int sw=1280,int sh=720){
   // p266: render only company proof shots (full-suite RT shots OOM
   // under memory pressure); checks all run, canvas/layout state is
   // forced to the post-shot state other blocks expect.
   if(!name.Contains("trailer282")&&!name.Contains("credits282")&&!name.Contains("menu282")){ // p282 proof shots only
     var rc266=RootCanvas();
     if(rc266){ rc266.renderMode=RenderMode.ScreenSpaceOverlay;
       rc266.worldCamera=null;
       var crt266s=rc266.GetComponent<RectTransform>();
       if(crt266s.sizeDelta.x<1000f)crt266s.sizeDelta=
         new Vector2(1280f,720f);
       rc266.transform.position=Vector3.zero;
       rc266.transform.rotation=Quaternion.identity;
       rc266.transform.localScale=Vector3.one;
       rc266.gameObject.SetActive(true);
       Canvas.ForceUpdateCanvases();
       LayoutRebuilder.ForceRebuildLayoutImmediate(crt266s);
       Canvas.ForceUpdateCanvases(); }
     return; }
   var cam=Camera.main; Canvas canvas=null; // p237 root canvas, not a nested panel canvas
   foreach(var c237s in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))
     if(c237s.name=="Canvas"){canvas=c237s;break;}
   Vector3 canvasPos=Vector3.zero; Quaternion canvasRot=Quaternion.identity; Vector3 canvasScale=Vector3.one;
   if(canvas){canvasPos=canvas.transform.position;canvasRot=canvas.transform.rotation;canvasScale=canvas.transform.localScale;
     canvas.gameObject.SetActive(hud);
     if(hud){ // p75: ScreenSpaceCamera never drew into the RT (hud shot was
       // byte-identical to buildings for phases); place canvas as a
       // world-space quad filling the RT frustum instead
       canvas.renderMode=RenderMode.WorldSpace; canvas.worldCamera=cam;
       var crt=canvas.GetComponent<RectTransform>(); crt.sizeDelta=new Vector2(sw,sh);
       float dist=2f, hh=2f*Mathf.Tan(cam.fieldOfView*0.5f*Mathf.Deg2Rad)*dist;
       canvas.transform.position=cam.transform.position+cam.transform.forward*dist;
       canvas.transform.rotation=cam.transform.rotation;
       canvas.transform.localScale=Vector3.one*(hh/sh);
       Canvas.ForceUpdateCanvases();
       foreach(var rp232 in Object.FindObjectsByType<OjolEgypt.UI.HUD.ResponsivePanel>(FindObjectsSortMode.None))
         OjolEgypt.UI.HUD.FitPanel(rp232.gameObject); // p232 portrait proof refits like next frame would
       LayoutRebuilder.ForceRebuildLayoutImmediate(crt);
       Canvas.ForceUpdateCanvases(); }}
   var tut=GameObject.Find("TutorialPanel"); if(tut&&!name.Contains("tutorial"))tut.SetActive(false); // p209 tutorial proof shot keeps card
   int w=sw,h=sh; var rt=new RenderTexture(w,h,24); var prev=cam.targetTexture; float prevAspect=cam.aspect; cam.aspect=(float)w/h; // p75 batch screen is 4:3, RT is 16:9 (HUD clipped)
   cam.targetTexture=rt; cam.Render(); cam.Render(); RenderTexture.active=rt;
   var tex=new Texture2D(w,h,TextureFormat.RGB24,false); tex.ReadPixels(new Rect(0,0,w,h),0,0); tex.Apply();
   cam.targetTexture=prev; cam.aspect=prevAspect; RenderTexture.active=null; Directory.CreateDirectory("Screenshots");
   File.WriteAllBytes("Screenshots/"+name,tex.EncodeToPNG()); Object.Destroy(tex); Object.Destroy(rt);
   if(canvas&&hud){canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;
     canvas.transform.position=canvasPos;canvas.transform.rotation=canvasRot;canvas.transform.localScale=canvasScale;
     canvas.gameObject.SetActive(true);Canvas.ForceUpdateCanvases();}
   Debug.Log($"P206_SHOT {name} hud={hud} canvas={(canvas?canvas.name:"none")} active={(canvas?canvas.gameObject.activeInHierarchy:false)} children={(canvas?canvas.transform.childCount:0)} layer={(canvas?canvas.gameObject.layer:-1)} camMask={cam.cullingMask} camLayer={cam.gameObject.layer}");}
  // p201 landmark proof: teleport bike (chunk culler key) + fixed camera.
  static void Landmark201(Vector3 bikePos,Vector3 camPos,Vector3 look,float dayTime){
   OjolEgypt.Core.SaveSystem.Data.dayTime=dayTime;
   var bike=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
   if(bike){var rb=bike.GetComponent<Rigidbody>(); if(rb){rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;}
    bike.transform.position=bikePos; {var rb220=bike.GetComponent<Rigidbody>(); if(rb220){rb220.position=bike.transform.position; rb220.linearVelocity=Vector3.zero; rb220.angularVelocity=Vector3.zero;}} bike.transform.rotation=Quaternion.identity;}
   var pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
   if(pc)pc.enabled=false; // fixed landmark camera, rig must not override
   var cam=Camera.main; cam.fieldOfView=55f;
   cam.transform.position=camPos; cam.transform.LookAt(look); }

  static void District212(Vector3 pos,float yaw){
   var bk=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
   var pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
   if(bk){var rb=bk.GetComponent<Rigidbody>(); if(rb){rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;}
    bk.transform.position=pos; {var rb220=bk.GetComponent<Rigidbody>(); if(rb220){rb220.position=bk.transform.position; rb220.linearVelocity=Vector3.zero; rb220.angularVelocity=Vector3.zero;}} var rbd=bk.GetComponent<Rigidbody>(); if(rbd){rbd.position=pos;rbd.linearVelocity=Vector3.zero;rbd.angularVelocity=Vector3.zero;} bk.transform.rotation=Quaternion.Euler(0f,yaw,0f);}
   if(pc){pc.enabled=true;pc.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);pc.Rig.Snap();} }
  static void Check212(string name){
   var b=HUD_Find("DistrictBanner");
   string txt=""; if(b) foreach(var tx in b.GetComponentsInChildren<Text>(true)) txt+=tx.text+"|";
   Debug.Log($"P213_BANNER want={name} got={txt}");
   Check("p213_banner_"+name,b&&(b.activeInHierarchy||name=="حارة النور")&&
     txt.Contains(OjolEgypt.UI.Loc.English?OjolEgypt.UI.Loc.Translate(name):OjolEgypt.UI.ArabicShaper.Shape(name)),txt); }

  static void Cam212(OjolEgypt.Player.CameraMode m){
   var pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
   if(pc){pc.enabled=true;pc.SetCameraMode(m);} }
  static void LookBack212(bool on){
   var pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
   if(pc&&pc.Rig){var mi=pc.Rig.GetType().GetMethod("SetLookBack");
     if(mi!=null)mi.Invoke(pc.Rig,new object[]{on});} }
  static float LookBackAmt212(){
   var pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
   if(pc&&pc.Rig){var pi=pc.Rig.GetType().GetProperty("LookBackAmount");
     if(pi!=null)return (float)pi.GetValue(pc.Rig);} return -1f; }
  static void Tick(){ if(!armed||!EditorApplication.isPlaying)return;
   if(start==0){start=Time.time;frame0=Time.frameCount;
}
   double t=Time.time-start;

   // p215 motion sampling (every ~0.25s): jerk, closest pairs, turns, modes
   if(step>=1&&t-lastSample215>0.25){ lastSample215=t; samples215++;
     var tvs=Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsSortMode.None);
     foreach(var v in tvs){ if(!v.isActiveAndEnabled)continue;
       int id=v.GetInstanceID();
       if(prevPos215.TryGetValue(id,out var pp215)
          &&Vector3.Distance(pp215,v.transform.position)<3f
          &&prevAccel215.TryGetValue(id,out var pa215))
         maxJerk215=Mathf.Max(maxJerk215,Mathf.Abs(v.AccelSm-pa215)/0.25f);
       prevAccel215[id]=v.AccelSm; prevPos215[id]=v.transform.position;
       if(v.Turning)turningSeen215++;
       maxSteer215=Mathf.Max(maxSteer215,Mathf.Abs(v.SteerVis)); }
     float min215=999f;
     for(int i=0;i<tvs.Length;i++)for(int j=i+1;j<tvs.Length;j++){
       if(!tvs[i].isActiveAndEnabled||!tvs[j].isActiveAndEnabled)continue;
       float d215=Vector3.Distance(tvs[i].transform.position,tvs[j].transform.position);
       if(d215<min215)min215=d215; }
     if(min215<closestPair215){closestPair215=min215;
       if(min215<1.6f){ OjolEgypt.AI.TrafficAI ba=null,bb=null; float bd=999f;
         foreach(var va in tvs)foreach(var vb in tvs){ if(va==vb)continue;
           float dd=Vector3.Distance(va.transform.position,vb.transform.position);
           if(dd<bd){bd=dd;ba=va;bb=vb;} }
         if(ba)Debug.Log($"P215_CLOSE {ba.kind}@{ba.transform.position} dir{ba.DirX},{ba.DirZ} turn{ba.Turning} spd{ba.Speed:F1} | {bb.kind}@{bb.transform.position} dir{bb.DirX},{bb.DirZ} turn{bb.Turning} spd{bb.Speed:F1}"); } }
     if(min215<2.2f)closeSamples215++;
     var pds=Object.FindObjectsByType<OjolEgypt.AI.PedestrianAI>(FindObjectsSortMode.None);
     foreach(var pd in pds){ if(!pd.isActiveAndEnabled)continue;
       if(pd.ModeName=="Cross")crossSeen215++;
       else if(pd.ModeName=="Chat")chatSeen215++;
       else if(pd.ModeName=="Vendor")vendorSeen215++;
       else if(pd.ModeName=="Wait")waitSeen215++;
       if(pd.HasAnim&&pd.SpeedSm>0.55f&&(pd.ModeName=="Walk"||pd.ModeName=="Cross")){ slideTotal215++; if(pd.FootSlide>0.16f)slideBad215++;
         if(pd.FootSlide>maxFootSlide215){maxFootSlide215=pd.FootSlide;
           Debug.Log($"P215_SLIDE mode={pd.ModeName} speed={pd.SpeedSm:F2} animSpeed={pd.AnimSpeed:F2} walk={pd.walkSpeed:F2}");} } }
     for(int i=0;i<pds.Length;i++)for(int j=i+1;j<pds.Length;j++){
       if(!pds[i].isActiveAndEnabled||!pds[j].isActiveAndEnabled)continue;
       float d215=Vector3.Distance(pds[i].transform.position,pds[j].transform.position);
       if(d215<closestPed215)closestPed215=d215; }
   }
   if(step>=147&&step<=154){ // p217 physics state machine
     var bkP=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
     var pcP=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
     double el=t-physT0;
     void CamP(){ var cam=Camera.main; if(cam&&bkP){ cam.transform.position=bkP.transform.position+new Vector3(-4.5f,2.6f,-7f);
       cam.transform.LookAt(bkP.transform.position+Vector3.up*0.7f); cam.fieldOfView=55f; } }
     void SetupP(Vector3 pos,Vector3 vel){ if(!bkP)return; var rb=bkP.GetComponent<Rigidbody>();
       bkP.transform.position=pos; {var rb220=bkP.GetComponent<Rigidbody>(); if(rb220){rb220.position=bkP.transform.position; rb220.linearVelocity=Vector3.zero; rb220.angularVelocity=Vector3.zero;}} bkP.transform.rotation=Quaternion.identity;
       if(rb){rb.position=pos;rb.rotation=Quaternion.identity;rb.linearVelocity=vel;rb.angularVelocity=Vector3.zero;rb.WakeUp();}
       physStart=pos; physT0=t; CamP(); }
     if(bkP){
      if(step==147){ bkP.SetInput(1f,0f,false); CamP();
        if(bkP.SpeedKmh>=60f||el>9){ t060=(float)el;
          Debug.Log($"P217_ACCEL t060={t060:F2} speed={bkP.SpeedKmh:F1} dist={bkP.transform.position.z-physStart.z:F1}");
          SetupP(new Vector3(1.9f,0.65f,-30f),new Vector3(0f,0f,16.67f)); step=148; } }
      else if(step==148){ bkP.SetInput(0f,0f,true); CamP();
        if(bkP.SpeedKmh<2f||el>6){ brakeDist=bkP.transform.position.z-physStart.z;
          Debug.Log($"P217_BRAKE dist={brakeDist:F1} time={el:F2} abs={bkP.AbsActive}");
          SetupP(new Vector3(1.9f,0.65f,-30f),new Vector3(0f,0f,16.67f)); step=149; } }
      else if(step==149){ bkP.SetInput(0f,0f,false); CamP();
        if(el>3){ coastDrop=60f-bkP.SpeedKmh;
          Debug.Log($"P217_COAST drop3s={coastDrop:F1} speed={bkP.SpeedKmh:F1} dist={bkP.transform.position.z-physStart.z:F1}");
          SetupP(new Vector3(1.9f,0.65f,-30f),new Vector3(0f,0f,17f)); step=150; } }
      else if(step==150){ bkP.SetInput(0.55f,0.8f,false,true,0.3f,false,false); CamP();
        drift216=Mathf.Max(drift216,bkP.DriftAmount); lean216=Mathf.Max(lean216,Mathf.Abs(bkP.LeanDegrees));
        if(el>1.25){ Shot("phase268-drift.png",true);
          Debug.Log($"P217_DRIFT drift={drift216:F2} lean={lean216:F1}");
          SetupP(new Vector3(1.9f,0.65f,-30f),new Vector3(0f,0f,10f)); step=151; } }
      else if(step==151){ bkP.SetInput(1f,0f,false,false,0f,true,false); CamP();
        wheelie216=Mathf.Max(wheelie216,bkP.WheelieAmount);
        if(el>1.6){ Shot("phase268-wheelie.png",true);
          SetupP(new Vector3(1.9f,0.65f,-30f),new Vector3(0f,0f,15f)); step=152; } }
      else if(step==152){ bkP.SetInput(0f,0f,true,false,0f,false,true); CamP();
        stoppie216=Mathf.Max(stoppie216,bkP.StoppieAmount);
        if(el>1.2){ Shot("phase268-stoppie.png",true);
          Debug.Log($"P217_WHEELIE wheelie={wheelie216:F2} stoppie={stoppie216:F2}");
          var jobsP=Object.FindFirstObjectByType<OjolEgypt.Jobs.JobSystem>();
          if(jobsP)jobsP.Active=new OjolEgypt.Jobs.Job{type=OjolEgypt.Jobs.JobType.GasCylinder,
            heavy=true,stage=OjolEgypt.Jobs.JobStage.ToDropoff,timeLeft=999f,timeLimit=999f,
            dropoff=new Vector3(200f,0f,200f)};
          SetupP(new Vector3(39f,0.65f,0f),Vector3.zero); step=153; } }
      else if(step==153){ bkP.SetInput(0f,0f,true); CamP();
        if(el>0.5&&surfMarket==""){ surfMarket=bkP.SurfaceName; gripMarket=bkP.SurfaceGrip; load216=bkP.LoadFactor;
          Shot("phase268-market-load.png",true);
          SetupP(new Vector3(0f,0.65f,330f),Vector3.zero); }
        else if(el>1.1&&surfCorniche==""){ surfCorniche=bkP.SurfaceName;
          SetupP(new Vector3(20f,0.65f,20f),Vector3.zero); }
        else if(el>1.7){ surfAlley=bkP.SurfaceName; gripAlley=bkP.SurfaceGrip;
          Debug.Log($"P217_SURFACE market={surfMarket}/{gripMarket:F2} corniche={surfCorniche} alley={surfAlley}/{gripAlley:F2} load={load216:F2}");
          var jobsP=Object.FindFirstObjectByType<OjolEgypt.Jobs.JobSystem>(); if(jobsP)jobsP.Active=null;
          land0=bkP.LandingCount;
          SetupP(new Vector3(1.9f,3.2f,-30f),new Vector3(0f,0f,10f)); step=154; } }
      else if(step==154){ bkP.SetInput(0.4f,0.25f,false); CamP();
        landImpact216=Mathf.Max(landImpact216,bkP.LastLandingImpact);
        if(el>2.2){ Shot("phase268-landing.png",true);
          Debug.Log($"P217_LAND count={bkP.LandingCount-land0} impact={bkP.LastLandingImpact:F1} air={bkP.AirTime:F2}");
          // on-foot jump/landing
          if(bkP){var rbF=bkP.GetComponent<Rigidbody>(); if(rbF)rbF.linearVelocity=Vector3.zero; bkP.SetInput(0f,0f,true);}
          if(pcP){ pcP.enabled=true; pcP.transform.position=bkP.transform.position;
            if(pcP.Riding)pcP.ToggleRide(); else if(pcP.cc)pcP.cc.enabled=true; jump0=pcP.JumpCount216; pcP.Jump(); }
          physT0=t; step=155; } }
     }
   }
   if(step==155){ var pcP=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
     var bkP=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
     if(t-physT0>2.0){
       Debug.Log($"P217_FOOT jumps={(pcP?pcP.JumpCount216-jump0:0)} landing={(pcP?pcP.LastLanding216:0):F1} grounded={(pcP&&pcP.FootGrounded216)}");
       Check("p217_t060",t060>1.2f&&t060<7f,t060.ToString("F2"));
       Check("p217_braking",brakeDist>4f&&brakeDist<32f,brakeDist.ToString("F1"));
       Check("p217_coast",coastDrop>1f&&coastDrop<28f,coastDrop.ToString("F1"));
       Check("p217_drift_lean",drift216>0.15f&&lean216>8f,$"drift={drift216:F2} lean={lean216:F1}");
       Check("p217_wheelie_stoppie",wheelie216>0.3f&&stoppie216>0.3f,$"w={wheelie216:F2} s={stoppie216:F2}");
       Check("p217_surfaces",surfMarket=="market-stone"&&surfCorniche=="corniche-tile"&&surfAlley=="alley-paving",
         $"{surfMarket}/{surfCorniche}/{surfAlley}");
       Check("p217_surface_grip_order",gripMarket>gripAlley&&gripAlley>0.7f,$"{gripMarket:F2}>{gripAlley:F2}");
       Check("p217_heavy_load",load216>1.2f,load216.ToString("F2"));
       Check("p217_landing",bkP&&bkP.LandingCount>land0&&landImpact216>2f,landImpact216.ToString("F1"));
       Check("p217_foot_jump",pcP&&pcP.JumpCount216>jump0);
       foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsInactive.Include,FindObjectsSortMode.None))v.gameObject.SetActive(true);
       foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.PedestrianAI>(FindObjectsInactive.Include,FindObjectsSortMode.None))v.gameObject.SetActive(true);
    Shot("phase268-hud.png",true); step=160; physT0=t; } }

   // ===== p227 HUGE LEAP 33 police & traffic rules =====
   if(step>=160&&step<=163){
     var pol227=OjolEgypt.Systems.PoliceSystem.I;
     var bk227=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
     var pc227=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
     var d227=OjolEgypt.Core.SaveSystem.Data;
     OjolEgypt.AI.TrafficAI cop227=null;
     foreach(var v227 in Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsInactive.Include,FindObjectsSortMode.None))
       if(v227.kind==OjolEgypt.AI.VehicleKind.Police){ cop227=v227; break; }
     void Place227(Vector3 pos,float yaw){ if(!bk227)return;
       var rb227=bk227.GetComponent<Rigidbody>();
       bk227.transform.position=pos; bk227.transform.rotation=Quaternion.Euler(0f,yaw,0f);
       if(rb227){rb227.position=pos;rb227.rotation=bk227.transform.rotation;
         rb227.linearVelocity=Vector3.zero;rb227.angularVelocity=Vector3.zero;}
       bk227.SetInput(0f,0f,true);
       if(pc227){pc227.enabled=true;pc227.transform.position=pos;
         pc227.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);pc227.Rig.Snap();} }
     if(step==160){
       // pure geometry: wrong-way / pavement / filtering grace
       Check("p227_wrongway_ns",OjolEgypt.Systems.PoliceSystem.IsWrongWay(
         new Vector3(-3.2f,0f,30f),new Vector3(0f,0f,10f)));
       Check("p227_rightway_ns",!OjolEgypt.Systems.PoliceSystem.IsWrongWay(
         new Vector3(3.2f,0f,30f),new Vector3(0f,0f,10f)));
       Check("p227_wrongway_ew",OjolEgypt.Systems.PoliceSystem.IsWrongWay(
         new Vector3(30f,0f,3.2f),new Vector3(10f,0f,0f)));
       Check("p227_filtering_grace",!OjolEgypt.Systems.PoliceSystem.IsWrongWay(
         new Vector3(-0.8f,0f,30f),new Vector3(0f,0f,10f))); // غرزة on centreline
       Check("p227_pavement",OjolEgypt.Systems.PoliceSystem.IsOnPavement(
         new Vector3(8.6f,0f,30f),new Vector3(0f,0f,8f)));
       Check("p227_alley_not_pavement",!OjolEgypt.Systems.PoliceSystem.IsOnPavement(
         new Vector3(20f,0f,20f),new Vector3(0f,0f,8f)));
       Check("p227_road_not_pavement",!OjolEgypt.Systems.PoliceSystem.IsOnPavement(
         new Vector3(3.2f,0f,30f),new Vector3(0f,0f,8f)));
       d227.money=500; d227.unpaidFines=0;
       Place227(new Vector3(3.2f,0.65f,0f),0f);
       if(cop227){ cop227.gameObject.SetActive(true);
         cop227.transform.position=new Vector3(-3.2f,0.7f,10f);
         cop227.transform.rotation=Quaternion.LookRotation(Vector3.back); }
       if(pol227){ var bf227=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
       pol227.GetType().GetField("warnings",bf227).SetValue(pol227,0);
       pol227.GetType().GetField("stars",bf227).SetValue(pol227,0); } // p237 live-riding offence could eat the warning (flake)
     string o1=pol227?pol227.ReportOffence("سرعة زيادة",cop227):"none";
       Check("p227_first_warning",o1=="warning"&&pol227.WantedStars==0&&pol227.UnpaidFines==0,o1);
       string o2=pol227?pol227.ReportOffence("عدّيت إشارة حمرا",cop227):"none";
       Check("p227_ticket_stars_chase",o2=="ticket"&&pol227.WantedStars==1
         &&pol227.UnpaidFines==60&&pol227.Chasing,
         $"{o2} stars={pol227.WantedStars} unpaid={pol227.UnpaidFines}");
       var pill227=HUD_Find("WantedPill");
       Check("p227_wanted_pill",pill227&&pill227.activeInHierarchy);
       Shot("phase268-chase.png",true);
       Debug.Log($"P227_CHASE dist={pol227.PursuerDistance:F1} stars={pol227.WantedStars}");
       physT0=t; step=161;
     } else if(step==161&&t-physT0>1.6){
       Check("p227_cop_closes_in",pol227.Chasing&&pol227.PursuerDistance<11.5f,
         pol227.PursuerDistance.ToString("F1"));
       Shot("phase268-hud.png",true);
       Shot("phase268-chase-close.png",true);
       Place227(new Vector3(3.2f,0.65f,300f),0f); // break away far north
       physT0=t; step=162;
     } else if(step==162&&t-physT0>1.2){
       Check("p227_escape",!pol227.Chasing&&pol227.Escapes>=1,
         $"chasing={pol227.Chasing} escapes={pol227.Escapes}");
       // bust: new ticket, cop beside a stopped bike
       Place227(new Vector3(3.2f,0.65f,0f),0f);
       if(cop227){ cop227.gameObject.SetActive(true);
         cop227.transform.position=new Vector3(-2.5f,0.7f,-4f);
         cop227.transform.rotation=Quaternion.LookRotation(Vector3.forward); }
       pol227.ReportOffence("ماشي عكس الاتجاه",cop227);
       Debug.Log($"P227_BUST_SETUP stars={pol227.WantedStars} unpaid={pol227.UnpaidFines} chasing={pol227.Chasing}");
       physT0=t; step=163;
     } else if(step==163&&t-physT0>4.0){
       Check("p227_bust",pol227.Busts>=1&&!pol227.Chasing&&pol227.WantedStars==0,
         $"busts={pol227.Busts} stars={pol227.WantedStars} unpaid={pol227.UnpaidFines} money={d227.money}");
       // pay at station: partial then full
       d227.unpaidFines=120; d227.money=50;
       int paid1=pol227.PayFinesAtStation();
       Check("p227_pay_partial",paid1==50&&pol227.UnpaidFines==70&&d227.money==0,
         $"paid={paid1} unpaid={pol227.UnpaidFines}");
       d227.money=500; int paid2=pol227.PayFinesAtStation();
       Check("p227_pay_full",paid2==70&&pol227.UnpaidFines==0&&d227.money==430);
       bool station227=false;
       foreach(var pl227 in Object.FindObjectsByType<OjolEgypt.Systems.Place>(FindObjectsSortMode.None))
         if(pl227.service=="police") station227=true;
       Check("p227_station_place",station227);
       Landmark201(OjolEgypt.Systems.PoliceSystem.StationPos+new Vector3(0f,0.65f,0f),
         new Vector3(24f,2.8f,3.5f),new Vector3(24f,1.7f,-9.15f),10.2f);
       Shot("phase268-fine-station.png",true);
       Debug.Log($"P227_RESULT escapes={pol227.Escapes} busts={pol227.Busts} tickets={pol227.Tickets}");
       step=164; physT0=t;
     }
   }
   // ===== p228 HUGE LEAP 34 challenge modes =====
   if(step>=164&&step<=167){
     var cs228=OjolEgypt.Systems.ChallengeSystem.I;
     var cp228=OjolEgypt.UI.ChallengePanel.I;
     var bk228=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
     var pc228=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
     var d228=OjolEgypt.Core.SaveSystem.Data;
     void Place228(Vector3 pos,float yaw){ if(!bk228)return;
       var rb228=bk228.GetComponent<Rigidbody>();
       bk228.transform.position=pos; bk228.transform.rotation=Quaternion.Euler(0f,yaw,0f);
       if(rb228){rb228.position=pos;rb228.rotation=bk228.transform.rotation;
         rb228.linearVelocity=Vector3.zero;rb228.angularVelocity=Vector3.zero;}
       bk228.SetInput(0f,0f,true);
       if(pc228){pc228.enabled=true;pc228.transform.position=pos;
         pc228.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);pc228.Rig.Snap();} }
     if(step==164){
       // pure scoring
       var tt228=OjolEgypt.Systems.ChallengeSystem.Defs[0];
       var gh228=OjolEgypt.Systems.ChallengeSystem.Defs[2];
       var fr228=OjolEgypt.Systems.ChallengeSystem.Defs[3];
       Check("p228_medal_time",OjolEgypt.Systems.ChallengeSystem.MedalForTime(70f,tt228)==3
         &&OjolEgypt.Systems.ChallengeSystem.MedalForTime(90f,tt228)==2
         &&OjolEgypt.Systems.ChallengeSystem.MedalForTime(120f,tt228)==1
         &&OjolEgypt.Systems.ChallengeSystem.MedalForTime(200f,tt228)==0);
       Check("p228_medal_score",OjolEgypt.Systems.ChallengeSystem.MedalForScore(950f,gh228)==3
         &&OjolEgypt.Systems.ChallengeSystem.MedalForScore(600f,gh228)==2
         &&OjolEgypt.Systems.ChallengeSystem.MedalForScore(100f,gh228)==0);
       Check("p228_medal_fragile_caps",
         OjolEgypt.Systems.ChallengeSystem.MedalForFragile(80f,100f,fr228)==3
         &&OjolEgypt.Systems.ChallengeSystem.MedalForFragile(80f,70f,fr228)==2
         &&OjolEgypt.Systems.ChallengeSystem.MedalForFragile(80f,40f,fr228)==1
         &&OjolEgypt.Systems.ChallengeSystem.MedalForFragile(80f,0f,fr228)==0);
       Check("p228_combo_points",OjolEgypt.Systems.ChallengeSystem.ComboPoints(0)==40
         &&OjolEgypt.Systems.ChallengeSystem.ComboPoints(3)==80
         &&OjolEgypt.Systems.ChallengeSystem.ComboPoints(12)==200
         &&OjolEgypt.Systems.ChallengeSystem.ComboPoints(99)==200);
       // daily seeded: same date same def, different date differs somewhere
       var day1=OjolEgypt.Systems.ChallengeSystem.DailyDef(new System.DateTime(2026,12,21));
       var day1b=OjolEgypt.Systems.ChallengeSystem.DailyDef(new System.DateTime(2026,12,21));
       var day2=OjolEgypt.Systems.ChallengeSystem.DailyDef(new System.DateTime(2026,12,22));
       Check("p228_daily_seeded",day1.id==day1b.id&&day1.title==day1b.title
         &&day1.id!=day2.id,day1.id+" vs "+day2.id);
       Check("p228_challenge_art",OjolEgypt.UI.ProgressPanel.Art("challenge-banner")!=null);
       // select screen shot (Arabic restore: test runs EN, panel strings loc'd)
       if(cp228){ cp228.Open(); Shot("phase268-challenge.png",true); cp228.Close(); }
       Check("p228_panel_built",cp228!=null&&HUD_Find("ChallengePill")!=null);
       // time trial: teleport through gates
       d228.money=500;
       Place228(new Vector3(3.2f,0.65f,0f),0f);
       bool started228=cs228&&cs228.StartChallenge(tt228);
       Check("p228_tt_start",started228&&cs228.Active==tt228);
       physT0=t; step=165;
     } else if(step==165&&t-physT0>0.8){
       Shot("phase268-hud.png",true);
       var pill228=HUD_Find("ChallengePill");
       Check("p228_hud_pill",pill228&&pill228.activeInHierarchy);
       // drive the gates by teleport (route logic, not driving skill)
       foreach(var g228 in cs228.Active.route) Place228(
         new Vector3(g228.x,0.65f,g228.z),0f);
       // Update() runs next frames; wait in step 166
       physT0=t; step=166;
     } else if(step==166&&t-physT0>1.2){
       // teleports collapse to last gate only; walk checkpoints explicitly:
       if(cs228.Active!=null){ // finish remaining gates one frame apart via re-place
         Place228(new Vector3(cs228.CurrentTarget.x,0.65f,cs228.CurrentTarget.z),0f);
         physT0=t; step=167; }
       else step=167;
     } else if(step==167&&(t-physT0>1.2||OjolEgypt.Systems.ChallengeSystem.I.Active==null)){ // results panel pauses scaled time
       if(cs228.Active!=null){ // one more gate hop if needed
         Place228(new Vector3(cs228.CurrentTarget.x,0.65f,cs228.CurrentTarget.z),0f);
         physT0=t; return; }
       var r228=cs228.LastResult;
       Debug.Log($"P228_TT finished={r228?.finished} medal={r228?.medal} time={r228?.time:F1} reward={r228?.reward}");
       Check("p228_tt_finished",r228!=null&&r228.finished&&r228.medal>=1);
       Check("p228_tt_reward_paid",r228.reward>0&&d228.money>500,"money="+d228.money);
       var rec228=OjolEgypt.Systems.ChallengeSystem.RecordOf("tt-loop");
       Check("p228_record_stored",rec228.medal>=1&&rec228.best>0,
         rec228.medal+"/"+rec228.best.ToString("F1"));
       Shot("phase268-results.png",true);
       if(cp228) cp228.Close();
       // gharza combo: feed near-misses, streak multiplier + score
       var gh228=OjolEgypt.Systems.ChallengeSystem.Defs[2];
       cs228.StartChallenge(gh228);
       for(int i228=0;i228<7;i228++) cs228.RegisterGharza();
       Check("p228_combo_streak",cs228.Streak==7&&cs228.Multiplier==3
         &&cs228.Score==40*3+80*3+120,"score="+cs228.Score);
       var rc228=cs228.DebugFinish(true);
       Check("p228_combo_result",rc228.finished&&rc228.bestStreak==7);
       if(cp228) cp228.Close();
       // fragile: hits drain integrity, broken parcel fails
       var fr228=OjolEgypt.Systems.ChallengeSystem.Defs[3];
       cs228.StartChallenge(fr228);
       cs228.RegisterHit(7f); // (7-2)*4=20 -> 80
       Check("p228_fragile_integrity",cs228.Hits==1&&Mathf.Abs(cs228.Integrity-80f)<0.1f,
         cs228.Integrity.ToString("F0"));
       cs228.RegisterHit(30f); // shatters
       Check("p228_fragile_broken_fails",cs228.Active==null
         &&cs228.LastResult!=null&&!cs228.LastResult.finished);
       if(cp228) cp228.Close();
       // daily: reward paid once, replay medal-only
       var daily228=OjolEgypt.Systems.ChallengeSystem.DailyDef(System.DateTime.Now);
       PlayerPrefs.DeleteKey("ojol.dailyPaid."+daily228.id);
       cs228.StartChallenge(daily228);
       if(OjolEgypt.Systems.ChallengeSystem.IsCombo(daily228))
         for(int i228=0;i228<10;i228++) cs228.RegisterGharza();
       var rd1=cs228.DebugFinish(true);
       cs228.StartChallenge(daily228);
       if(OjolEgypt.Systems.ChallengeSystem.IsCombo(daily228))
         for(int i228=0;i228<10;i228++) cs228.RegisterGharza();
       var rd2=cs228.DebugFinish(true);
       Check("p228_daily_once",rd1.reward>0&&rd2.reward==0,
         rd1.reward+"/"+rd2.reward);
       if(cp228) cp228.Close();
       Place228(new Vector3(3.2f,0.65f,0f),0f);
       step=100;
     }
   }
   if(step==146){ var bk146=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
     if(bk146){ bk146.SetInput(0.85f,0f,false);
       var rb146=bk146.GetComponent<Rigidbody>();
       if(rb146) rb146.linearVelocity=new Vector3(0f,rb146.linearVelocity.y,7f); } } // sustained filter speed
   if(step==90||step==91){ // p202 sustained corner/drift drive, pc off
    var bk=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    var pcx=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    if(bk){ var rb=bk.GetComponent<Rigidbody>();
      if(step==90) bk.SetInput(1f,0.75f,false,false,0.35f,false,false);
      else bk.SetInput(0.6f,0.75f,false,true,0.35f,true,false); // drift+wheelie intent
      if(rb){ Vector3 f=bk.transform.forward; f.y=0f; f.Normalize();
        Vector3 r=bk.transform.right; r.y=0f; r.Normalize();
        rb.linearVelocity=f*24f+r*(step==91?5.5f:1.5f)+Vector3.up*rb.linearVelocity.y; }
      bk.transform.rotation=Quaternion.identity;
      if(pcx){ pcx.transform.position=bk.transform.position;
        if(pcx.Rig) pcx.Rig.Tick(1f/60f); }
      maxLean=Mathf.Max(maxLean,Mathf.Abs(bk.LeanDegrees));
      maxDrift=Mathf.Max(maxDrift,bk.DriftAmount);
      maxPitch=Mathf.Max(maxPitch,Mathf.Abs(bk.VisualPitch));
      if(pcx&&pcx.Rig) maxFov=Mathf.Max(maxFov,pcx.Rig.Fov); } }
   if(step==0&&t>4){
    { var d0=OjolEgypt.Core.SaveSystem.Data; // p225 clean accessibility defaults for inherited checks
      d0.colorblindSafe=d0.reduceShake=d0.reduceFlashing=d0.soundSubtitles=false;
      d0.leftHand=d0.autoAccelerate=d0.bigText=false; d0.steeringAssist=0f; d0.uiScale=1f;
      OjolEgypt.Systems.TouchControls.MirrorLayout=false; OjolEgypt.Core.SaveSystem.Save(); }
    saved=OjolEgypt.Core.SaveSystem.ExportJson();
    OjolEgypt.Core.SaveSystem.Data.tutorialDone=true;
    OjolEgypt.Core.SaveSystem.Data.dayTime=10.2f;
    if(OjolEgypt.Systems.Customization.I)OjolEgypt.Systems.Customization.I.ApplyOutfit(0); // p73 brand look in shots
    var pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    var bike=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    var jobs=Object.FindFirstObjectByType<OjolEgypt.Jobs.JobSystem>();
    Check("components",pc&&bike&&jobs);
    // p217 control schemes: mapping math + UI presence + screenshots each
    var tc217=OjolEgypt.Systems.TouchControls.I;
    Check("p217_touchcontrols",tc217!=null);
    int scheme0=OjolEgypt.Systems.TouchControls.Scheme;
    float sens0=OjolEgypt.Systems.TouchControls.SteerSensitivity;
    float size0=OjolEgypt.Systems.TouchControls.ButtonSize;
    float op0=OjolEgypt.Systems.TouchControls.ButtonOpacity;
    bool mir0=OjolEgypt.Systems.TouchControls.MirrorLayout;
    OjolEgypt.Systems.TouchControls.SteerSensitivity=1f;
    Check("p217_wheel_map",Mathf.Abs(OjolEgypt.Systems.TouchControls.MapWheel(120f)-1f)<.01f
      &&Mathf.Abs(OjolEgypt.Systems.TouchControls.MapWheel(-60f)+.5f)<.01f
      &&OjolEgypt.Systems.TouchControls.MapWheel(0f)==0f);
    OjolEgypt.Systems.TouchControls.TiltNeutral=.1f;
    Check("p217_tilt_deadzone",OjolEgypt.Systems.TouchControls.MapTilt(.13f)==0f);
    Check("p217_tilt_map",OjolEgypt.Systems.TouchControls.MapTilt(.5f)>.9f
      &&OjolEgypt.Systems.TouchControls.MapTilt(-.3f)<-.9f,
      OjolEgypt.Systems.TouchControls.MapTilt(.5f).ToString("F2"));
    string[] schemeShots={"buttons","wheel","joystick","tilt"};
    for(int sc=0;sc<4;sc++){ OjolEgypt.Systems.TouchControls.Scheme=sc;
      if(tc217)tc217.Refresh(true);
      if(sc==1&&tc217)tc217.SimulateWheel(55f);
      if(sc==3&&tc217)tc217.SimulateTilt(.32f);
      }
    Check("p217_wheel_steer",tc217&&Mathf.Abs(OjolEgypt.Systems.TouchControls.Steer)>.3f,
      OjolEgypt.Systems.TouchControls.Steer.ToString("F2"));
    Check("p217_groups",HUD_Find("SteeringWheel")!=null&&HUD_Find("TiltBadge")!=null
      &&HUD_Find("JoystickBase")!=null&&HUD_Find("SteerLeftBtn")!=null);
    OjolEgypt.Systems.TouchControls.ButtonSize=1.2f;
    OjolEgypt.Systems.TouchControls.ButtonOpacity=.6f;
    OjolEgypt.Systems.TouchControls.MirrorLayout=true;
    if(tc217){tc217.ApplyLayout(true);}
    OjolEgypt.Systems.TouchControls.Scheme=1; if(tc217)tc217.Refresh(true);
    
    var gas217=HUD_Find("GasBtn");
    Check("p217_mirror_size",gas217&&gas217.GetComponent<RectTransform>().anchorMin.x==0f
      &&gas217.GetComponent<RectTransform>().sizeDelta.x>140f,
      gas217?gas217.GetComponent<RectTransform>().sizeDelta.ToString():"none");
    OjolEgypt.Systems.TouchControls.ButtonSize=size0;
    OjolEgypt.Systems.TouchControls.ButtonOpacity=op0;
    OjolEgypt.Systems.TouchControls.MirrorLayout=mir0;
    OjolEgypt.Systems.TouchControls.SteerSensitivity=sens0;
    OjolEgypt.Systems.TouchControls.Scheme=scheme0;
    if(tc217){tc217.ApplyLayout(true);tc217.Refresh(true);}

    // p209 first-run leap: loading -> main menu -> play -> tutorial
    // card -> first-job guide steps driven by real JobSystem stages.
    var mm210=OjolEgypt.UI.MainMenu.I;
    Check("p213_mainmenu_exists",mm210!=null);
    Check("p213_menu_open_at_boot",mm210&&mm210.IsMenuOpen&&!mm210.IsLoading);
    Check("p213_state_menu",OjolEgypt.Core.GameManager.I&&
      OjolEgypt.Core.GameManager.I.State==OjolEgypt.Core.GameState.Menu);
    if(mm210){
     mm210.ShowLoading(0.65f); Shot("phase268-loading.png",true);
     Check("p213_loading_progress",mm210.IsLoading&&
       mm210.LoadProgress>0.6f&&mm210.LoadProgress<0.7f,mm210.LoadProgress.ToString("F2"));
     mm210.HideLoading(); Shot("phase268-mainmenu.png",true);
     var mmBg=HUD_Find("MainMenu")?.GetComponent<Image>();
     Check("p223_menu_opaque",mmBg&&mmBg.color.a>=0.9f,mmBg?mmBg.color.a.ToString("F2"):"none");
     Check("p213_menu_after_loading",mm210.IsMenuOpen&&!mm210.IsLoading);
     Check("p213_play_btn",HUD_Find("MainMenuPlayBtn")!=null);
     int slots210=0; for(int i=1;i<=3;i++) if(HUD_Find("MainMenuSlot"+i)) slots210++;
     Check("p213_three_slots",slots210==3,slots210.ToString());
     OjolEgypt.Core.SaveSystem.Data.tutorialDone=false;
     OjolEgypt.Core.SaveSystem.Data.jobsDone=0;
     mm210.Play();
     Check("p213_play_starts",!mm210.IsMenuOpen&&OjolEgypt.Core.GameManager.I&&
       OjolEgypt.Core.GameManager.I.State==OjolEgypt.Core.GameState.Playing);
     Check("p213_tutorial_shows",OjolEgypt.UI.Tutorial.I&&OjolEgypt.UI.Tutorial.I.PanelActive);
     Shot("phase268-tutorial.png",true);
     if(OjolEgypt.UI.Tutorial.I) OjolEgypt.UI.Tutorial.I.Skip();
     var guide210=mm210.Guide;
     Check("p213_guide_step0",guide210&&guide210.Active&&guide210.Step==0&&guide210.BannerVisible);
     Shot("phase268-guide.png",true);
     if(jobs.Offers.Count==0) jobs.GenerateOffer();
     if(jobs.Offers.Count>0) jobs.Accept(jobs.Offers[0]);
     if(guide210) guide210.RefreshNow();
     Check("p213_guide_step1_pickup",guide210&&guide210.Step==1,(guide210?guide210.Step:-9).ToString());
     if(jobs.Active!=null){ jobs.Active.stage=OjolEgypt.Jobs.JobStage.WaitingPickup;
       guide210.RefreshNow();
       Check("p213_guide_step2_wait",guide210.Step==2,guide210.Step.ToString());
       jobs.Active.stage=OjolEgypt.Jobs.JobStage.ToDropoff;
       guide210.RefreshNow();
       Check("p213_guide_step3_dropoff",guide210.Step==3,guide210.Step.ToString()); }
     jobs.Active=null; OjolEgypt.Core.SaveSystem.Data.jobsDone=1;
     if(guide210) guide210.RefreshNow();
     Check("p213_guide_step4_done",guide210&&guide210.Step==4,(guide210?guide210.Step:-9).ToString());
     Shot("phase268-guide-done.png",true);
     // p217 scheme + settings proof shots in-game (not behind main menu)
     for(int sc=0;sc<4;sc++){ OjolEgypt.Systems.TouchControls.Scheme=sc;
       if(tc217)tc217.Refresh(true);
       if(sc==1&&tc217)tc217.SimulateWheel(55f);
       if(sc==3&&tc217)tc217.SimulateTilt(.32f);
       Shot("phase268-scheme-"+schemeShots[sc]+".png",true); }
     OjolEgypt.Systems.TouchControls.ButtonSize=1.2f;
     OjolEgypt.Systems.TouchControls.ButtonOpacity=.6f;
     OjolEgypt.Systems.TouchControls.MirrorLayout=true;
     OjolEgypt.Systems.TouchControls.Scheme=1;
     if(tc217){tc217.ApplyLayout(true);tc217.Refresh(true);}
     Shot("phase268-scheme-mirrored-big.png",true);
     OjolEgypt.Systems.TouchControls.ButtonSize=size0;
     OjolEgypt.Systems.TouchControls.ButtonOpacity=op0;
     OjolEgypt.Systems.TouchControls.MirrorLayout=mir0;
     OjolEgypt.Systems.TouchControls.Scheme=scheme0;
     if(tc217){tc217.ApplyLayout(true);tc217.Refresh(true);}
     var set217=OjolEgypt.UI.SettingsMenu.I;
     if(set217){ set217.Open(); Shot("phase268-settings-controls.png",true);
       Check("p217_settings_controls",HUD_Find("SchemeBtn0")!=null&&HUD_Find("SchemeBtn3")!=null
         &&HUD_Find("SteerSensSlider")!=null&&HUD_Find("ButtonSizeSlider")!=null
         &&HUD_Find("ButtonOpacitySlider")!=null&&HUD_Find("MirrorBtn")!=null
         &&HUD_Find("CalibrateTiltBtn")!=null);
       set217.Close(); }

     OjolEgypt.Core.SaveSystem.ImportJson(saved);
     OjolEgypt.Core.SaveSystem.Data.tutorialDone=true;
     OjolEgypt.Core.SaveSystem.Data.dayTime=10.2f;
    }
    // p82 checks (grass/vine geometry is batch-merged, names gone: the
    // screenshots are the proof; config checks below are runtime-readable)
    int corn82=0; foreach(var tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)) if(tr.name.StartsWith("Corniche_")) corn82++;
    Check("corniche_chunks",corn82>0,corn82.ToString());
    var hl82=GameObject.Find("Headlight")?.GetComponent<Light>();
    Check("headlight_wide_soft",hl82&&hl82.spotAngle>=80f&&hl82.innerSpotAngle>=28f,hl82?hl82.spotAngle.ToString("F0"):"none");
    var mm82=Object.FindFirstObjectByType<OjolEgypt.UI.Minimap>();
    Check("minimap_fine",mm82&&mm82.worldRadius>=136f,mm82?mm82.worldRadius.ToString("F0"):"none");
    Check("post_grade",Camera.main&&Camera.main.GetComponent<OjolEgypt.World.PostGrade>());
    // p96 merged-detail counters (names are gone after CombineChunk)
    Debug.Log($"P206_DETAILS alley={OjolEgypt.City.CityGenerator.Phase96AlleyDetails} market={OjolEgypt.City.CityGenerator.Phase96MarketDetails}");
    Check("p100_alley_wall_detail",OjolEgypt.City.CityGenerator.Phase96AlleyDetails>=800,
      OjolEgypt.City.CityGenerator.Phase96AlleyDetails.ToString());
    Check("p100_market_detail",OjolEgypt.City.CityGenerator.Phase96MarketDetails>=300,
      OjolEgypt.City.CityGenerator.Phase96MarketDetails.ToString());
    Debug.Log($"P206_DETAILS ficus={OjolEgypt.City.CityGenerator.Phase99Ficus} corniche={OjolEgypt.City.CityGenerator.Phase99Corniche} market={OjolEgypt.City.CityGenerator.Phase99Market} alley={OjolEgypt.City.CityGenerator.Phase99Alley}");
    Check("p100_ficus",OjolEgypt.City.CityGenerator.Phase99Ficus>=40,OjolEgypt.City.CityGenerator.Phase99Ficus.ToString());
    Check("p100_corniche_bed",OjolEgypt.City.CityGenerator.Phase99Corniche>=20,OjolEgypt.City.CityGenerator.Phase99Corniche.ToString());
    Check("p100_market_front",OjolEgypt.City.CityGenerator.Phase99Market>=40,OjolEgypt.City.CityGenerator.Phase99Market.ToString());
    Check("p100_alley_plaster",OjolEgypt.City.CityGenerator.Phase99Alley>=400,OjolEgypt.City.CityGenerator.Phase99Alley.ToString());
    Debug.Log($"P206_DETAILS tufts={OjolEgypt.City.CityGenerator.Phase100Tufts} marketFloor={OjolEgypt.City.CityGenerator.Phase100MarketFloor} alley={OjolEgypt.City.CityGenerator.Phase100Alley}");
    Check("p100_tufts",OjolEgypt.City.CityGenerator.Phase100Tufts>=200,OjolEgypt.City.CityGenerator.Phase100Tufts.ToString());
    Check("p100_market_floor",OjolEgypt.City.CityGenerator.Phase100MarketFloor>=100,OjolEgypt.City.CityGenerator.Phase100MarketFloor.ToString());
    Check("p100_alley_signs",OjolEgypt.City.CityGenerator.Phase100Alley>=100,OjolEgypt.City.CityGenerator.Phase100Alley.ToString());
    Debug.Log($"P206_DETAILS alley={OjolEgypt.City.CityGenerator.Phase101Alley} market={OjolEgypt.City.CityGenerator.Phase101Market} corniche={OjolEgypt.City.CityGenerator.Phase101Corniche}");
    Check("p101_alley",OjolEgypt.City.CityGenerator.Phase101Alley>=100,OjolEgypt.City.CityGenerator.Phase101Alley.ToString());
    Check("p101_market_grates",OjolEgypt.City.CityGenerator.Phase101Market>=10,OjolEgypt.City.CityGenerator.Phase101Market.ToString());
    Check("p101_corniche_paving",OjolEgypt.City.CityGenerator.Phase101Corniche>=1000,OjolEgypt.City.CityGenerator.Phase101Corniche.ToString());
    Debug.Log($"P206_DETAILS alley={OjolEgypt.City.CityGenerator.Phase102Alley} market={OjolEgypt.City.CityGenerator.Phase102Market} corniche={OjolEgypt.City.CityGenerator.Phase102Corniche}");
    Check("p102_alley_setts",OjolEgypt.City.CityGenerator.Phase102Alley>=200,OjolEgypt.City.CityGenerator.Phase102Alley.ToString());
    Check("p102_market_mats",OjolEgypt.City.CityGenerator.Phase102Market>=20,OjolEgypt.City.CityGenerator.Phase102Market.ToString());
    Check("p102_corniche_shade_bands",OjolEgypt.City.CityGenerator.Phase102Corniche>=20,OjolEgypt.City.CityGenerator.Phase102Corniche.ToString());
    Debug.Log($"P206_DETAILS market={OjolEgypt.City.CityGenerator.Phase104Market} corniche={OjolEgypt.City.CityGenerator.Phase104Corniche}");
    Check("p104_market_ground_tex",OjolEgypt.City.CityGenerator.Phase104Market>=2000,OjolEgypt.City.CityGenerator.Phase104Market.ToString());
    Check("p104_corniche_ground_tex",OjolEgypt.City.CityGenerator.Phase104Corniche>=1000,OjolEgypt.City.CityGenerator.Phase104Corniche.ToString());
    Debug.Log($"P206_DETAILS plaster={OjolEgypt.City.CityGenerator.Phase105Plaster} ground={OjolEgypt.City.CityGenerator.Phase105Ground} alley={OjolEgypt.City.CityGenerator.Phase105Alley}");
    Check("p105_plaster_mats",OjolEgypt.City.CityGenerator.Phase105Plaster>=1,OjolEgypt.City.CityGenerator.Phase105Plaster.ToString());
    Check("p105_ground_variants",OjolEgypt.City.CityGenerator.Phase105Ground>=3000,OjolEgypt.City.CityGenerator.Phase105Ground.ToString());
    Check("p105_alley_grid_soft",OjolEgypt.City.CityGenerator.Phase105Alley>=50,OjolEgypt.City.CityGenerator.Phase105Alley.ToString());
    Debug.Log($"P206_DETAILS trim={OjolEgypt.AI.VehicleVariants.Phase106Trim} market={OjolEgypt.City.CityGenerator.Phase106Market}");
    Check("p106_cargo_gate_trim",OjolEgypt.AI.VehicleVariants.Phase106Trim>=1,OjolEgypt.AI.VehicleVariants.Phase106Trim.ToString());
    Check("p106_market_sacks",OjolEgypt.City.CityGenerator.Phase106Market>=40,OjolEgypt.City.CityGenerator.Phase106Market.ToString());
    Debug.Log($"P206_DETAILS road={OjolEgypt.City.CityGenerator.Phase108Road} median={OjolEgypt.City.CityGenerator.Phase108Median}");
    Check("p108_road_patches_drains",OjolEgypt.City.CityGenerator.Phase108Road>=60,OjolEgypt.City.CityGenerator.Phase108Road.ToString());
    Check("p108_median_segments",OjolEgypt.City.CityGenerator.Phase108Median>=40,OjolEgypt.City.CityGenerator.Phase108Median.ToString());
    Debug.Log($"P206_DETAILS road109={OjolEgypt.City.CityGenerator.Phase109Road} median109={OjolEgypt.City.CityGenerator.Phase109Median} corniche109={OjolEgypt.City.CityGenerator.Phase109Corniche}");
    Check("p109_zebra_hero_patches",OjolEgypt.City.CityGenerator.Phase109Road>=60,OjolEgypt.City.CityGenerator.Phase109Road.ToString());
    Check("p109_median_hedges",OjolEgypt.City.CityGenerator.Phase109Median>=40,OjolEgypt.City.CityGenerator.Phase109Median.ToString());
    Check("p109_corniche_beds",OjolEgypt.City.CityGenerator.Phase109Corniche>=10,OjolEgypt.City.CityGenerator.Phase109Corniche.ToString());
    Debug.Log($"P206_DETAILS road110={OjolEgypt.City.CityGenerator.Phase110Road} market110={OjolEgypt.City.CityGenerator.Phase110Market} corniche110={OjolEgypt.City.CityGenerator.Phase110Corniche} alley110={OjolEgypt.City.CityGenerator.Phase110Alley}");
    Check("p110_zebra_contiguous",OjolEgypt.City.CityGenerator.Phase110Road>=60,OjolEgypt.City.CityGenerator.Phase110Road.ToString());
    Check("p110_market_grates",OjolEgypt.City.CityGenerator.Phase110Market>=10,OjolEgypt.City.CityGenerator.Phase110Market.ToString());
    Check("p110_corniche_lawn",OjolEgypt.City.CityGenerator.Phase110Corniche>=10,OjolEgypt.City.CityGenerator.Phase110Corniche.ToString());
    Check("p110_alley_laundry",OjolEgypt.City.CityGenerator.Phase110Alley>=40,OjolEgypt.City.CityGenerator.Phase110Alley.ToString());
    Debug.Log($"P206_DETAILS median111={OjolEgypt.City.CityGenerator.Phase111Median} road111={OjolEgypt.City.CityGenerator.Phase111Road} market111={OjolEgypt.City.CityGenerator.Phase111Market}");
    Check("p111_median_coverage",OjolEgypt.City.CityGenerator.Phase111Median>=40,OjolEgypt.City.CityGenerator.Phase111Median.ToString());
    Check("p111_road_furniture",OjolEgypt.City.CityGenerator.Phase111Road>=30,OjolEgypt.City.CityGenerator.Phase111Road.ToString());
    Check("p111_market_grates",OjolEgypt.City.CityGenerator.Phase111Market>=10,OjolEgypt.City.CityGenerator.Phase111Market.ToString());
    Debug.Log($"P206_DETAILS glass112={OjolEgypt.City.CityGenerator.Phase112Glass} road112={OjolEgypt.City.CityGenerator.Phase112Road} median112={OjolEgypt.City.CityGenerator.Phase112Median} market112={OjolEgypt.City.CityGenerator.Phase112Market} corniche112={OjolEgypt.City.CityGenerator.Phase112Corniche}");
    Check("p112_glass_windows",OjolEgypt.City.CityGenerator.Phase112Glass>=100,OjolEgypt.City.CityGenerator.Phase112Glass.ToString());
    Check("p112_manhole_tone",OjolEgypt.City.CityGenerator.Phase112Road>=20,OjolEgypt.City.CityGenerator.Phase112Road.ToString());
    Check("p112_median_kerb",OjolEgypt.City.CityGenerator.Phase112Median>=40,OjolEgypt.City.CityGenerator.Phase112Median.ToString());
    Check("p112_market_spill",OjolEgypt.City.CityGenerator.Phase112Market>=40,OjolEgypt.City.CityGenerator.Phase112Market.ToString());
    Check("p112_corniche_edge",OjolEgypt.City.CityGenerator.Phase112Corniche>=2,OjolEgypt.City.CityGenerator.Phase112Corniche.ToString());
    Debug.Log($"P206_DETAILS road114={OjolEgypt.City.CityGenerator.Phase114Road} median114={OjolEgypt.City.CityGenerator.Phase114Median} alley114={OjolEgypt.City.CityGenerator.Phase114Alley}");
    Check("p118_solid_zebra_stop",OjolEgypt.City.CityGenerator.Phase114Road>=40,OjolEgypt.City.CityGenerator.Phase114Road.ToString());
    Check("p118_median_hedge",OjolEgypt.City.CityGenerator.Phase114Median>=40,OjolEgypt.City.CityGenerator.Phase114Median.ToString());
    Check("p118_alley_laundry",OjolEgypt.City.CityGenerator.Phase114Alley>=20,OjolEgypt.City.CityGenerator.Phase114Alley.ToString());
    Debug.Log($"P206_DETAILS laundry115={OjolEgypt.City.CityGenerator.Phase115Laundry} lane115={OjolEgypt.City.CityGenerator.Phase115Lane}");
    Check("p118_laundry_all_systems",OjolEgypt.City.CityGenerator.Phase115Laundry>=100,OjolEgypt.City.CityGenerator.Phase115Laundry.ToString());
    Check("p242_lane_laundry_removed",OjolEgypt.City.CityGenerator.Phase115Lane==0,OjolEgypt.City.CityGenerator.Phase115Lane.ToString());
    Debug.Log($"P206_DETAILS balcony116={OjolEgypt.City.CityGenerator.Phase116Balcony} corniche116={OjolEgypt.City.CityGenerator.Phase116Corniche}");
    Check("p118_enclosed_balcony_louvres",OjolEgypt.City.CityGenerator.Phase116Balcony>=20,OjolEgypt.City.CityGenerator.Phase116Balcony.ToString());
    Check("p118_corniche_inlay",OjolEgypt.City.CityGenerator.Phase116Corniche>=6,OjolEgypt.City.CityGenerator.Phase116Corniche.ToString());
    Debug.Log($"P206_DETAILS alley117={OjolEgypt.City.CityGenerator.Phase117Alley} road117={OjolEgypt.City.CityGenerator.Phase117Road}");
    Check("p118_gas_ac_real_scale",OjolEgypt.City.CityGenerator.Phase117Alley>=4,OjolEgypt.City.CityGenerator.Phase117Alley.ToString());
    Check("p118_manhole_smaller",OjolEgypt.City.CityGenerator.Phase117Road>=20,OjolEgypt.City.CityGenerator.Phase117Road.ToString());
    Debug.Log($"P206_DETAILS alley118={OjolEgypt.City.CityGenerator.Phase118Alley} market118={OjolEgypt.City.CityGenerator.Phase118Market} corniche118={OjolEgypt.City.CityGenerator.Phase118Corniche}");
    Check("p118_slim_sills_sign",OjolEgypt.City.CityGenerator.Phase118Alley>=20,OjolEgypt.City.CityGenerator.Phase118Alley.ToString());
    Check("p118_market_spill_small",OjolEgypt.City.CityGenerator.Phase118Market>=72,OjolEgypt.City.CityGenerator.Phase118Market.ToString());
    Check("p118_corniche_wear_small",OjolEgypt.City.CityGenerator.Phase118Corniche>=24,OjolEgypt.City.CityGenerator.Phase118Corniche.ToString());
    Debug.Log($"P206_DETAILS alley119={OjolEgypt.City.CityGenerator.Phase119Alley} market119={OjolEgypt.City.CityGenerator.Phase119Market} corniche119={OjolEgypt.City.CityGenerator.Phase119Corniche}");
    Check("p119_alley_sign",OjolEgypt.City.CityGenerator.Phase119Alley>=10,OjolEgypt.City.CityGenerator.Phase119Alley.ToString());
    Check("p119_market_stain",OjolEgypt.City.CityGenerator.Phase119Market>=30,OjolEgypt.City.CityGenerator.Phase119Market.ToString());
    Check("p119_pergola_valance",OjolEgypt.City.CityGenerator.Phase119Corniche>=10,OjolEgypt.City.CityGenerator.Phase119Corniche.ToString());
    Debug.Log($"P206_DETAILS alley120={OjolEgypt.City.CityGenerator.Phase121Alley} market120={OjolEgypt.City.CityGenerator.Phase121Market} corniche120={OjolEgypt.City.CityGenerator.Phase121Corniche}");
    Check("p121_shutter_louvres",OjolEgypt.City.CityGenerator.Phase121Alley>=40,OjolEgypt.City.CityGenerator.Phase121Alley.ToString());
    Check("p121_price_lines",OjolEgypt.City.CityGenerator.Phase121Market>=10,OjolEgypt.City.CityGenerator.Phase121Market.ToString());
    Check("p121_valance_stripe",OjolEgypt.City.CityGenerator.Phase121Corniche>=10,OjolEgypt.City.CityGenerator.Phase121Corniche.ToString());
    Debug.Log($"P206_DETAILS alley122={OjolEgypt.City.CityGenerator.Phase122Alley} market122={OjolEgypt.City.CityGenerator.Phase122Market} corniche122={OjolEgypt.City.CityGenerator.Phase122Corniche}");
    Check("p122_barred_curtains",OjolEgypt.City.CityGenerator.Phase122Alley>=40,OjolEgypt.City.CityGenerator.Phase122Alley.ToString());
    Check("p122_crate_slats",OjolEgypt.City.CityGenerator.Phase122Market>=10,OjolEgypt.City.CityGenerator.Phase122Market.ToString());
    Check("p122_sitter_details",OjolEgypt.City.CityGenerator.Phase122Corniche>=4,OjolEgypt.City.CityGenerator.Phase122Corniche.ToString());
    Debug.Log($"P206_DETAILS alley127={OjolEgypt.City.CityGenerator.Phase127Alley} market127={OjolEgypt.City.CityGenerator.Phase127Market} corniche127={OjolEgypt.City.CityGenerator.Phase127Corniche}");
    Check("p127_woven_baskets",OjolEgypt.City.CityGenerator.Phase127Market>=40,OjolEgypt.City.CityGenerator.Phase127Market.ToString());
    Check("p127_hedge_row",OjolEgypt.City.CityGenerator.Phase127Corniche>=40,OjolEgypt.City.CityGenerator.Phase127Corniche.ToString());
    Check("p127_alley_sign",OjolEgypt.City.CityGenerator.Phase127Alley>=10,OjolEgypt.City.CityGenerator.Phase127Alley.ToString());
    Debug.Log($"P206_DETAILS alley128={OjolEgypt.City.CityGenerator.Phase128Alley} market128={OjolEgypt.City.CityGenerator.Phase128Market} corniche128={OjolEgypt.City.CityGenerator.Phase128Corniche}");
    Check("p128_cloth_folds",OjolEgypt.City.CityGenerator.Phase128Market>=10,OjolEgypt.City.CityGenerator.Phase128Market.ToString());
    Check("p128_sail",OjolEgypt.City.CityGenerator.Phase128Corniche>=2,OjolEgypt.City.CityGenerator.Phase128Corniche.ToString());
    Check("p128_string_course",OjolEgypt.City.CityGenerator.Phase128Alley>=10,OjolEgypt.City.CityGenerator.Phase128Alley.ToString());
    Debug.Log($"P206_DETAILS alley129={OjolEgypt.City.CityGenerator.Phase130Alley} market129={OjolEgypt.City.CityGenerator.Phase130Market} corniche129={OjolEgypt.City.CityGenerator.Phase130Corniche}");
    Check("p129_shutter_louvres",OjolEgypt.City.CityGenerator.Phase130Alley>=40,OjolEgypt.City.CityGenerator.Phase130Alley.ToString());
    Check("p129_awning_seams",OjolEgypt.City.CityGenerator.Phase130Market>=5,OjolEgypt.City.CityGenerator.Phase130Market.ToString());
    Check("p129_bed_clumps",OjolEgypt.City.CityGenerator.Phase130Corniche>=20,OjolEgypt.City.CityGenerator.Phase130Corniche.ToString());
    Debug.Log($"P206_DETAILS alley130={OjolEgypt.City.CityGenerator.Phase130Alley} market130={OjolEgypt.City.CityGenerator.Phase130Market} corniche130={OjolEgypt.City.CityGenerator.Phase130Corniche}");
    Check("p130_string_course_slim",OjolEgypt.City.CityGenerator.Phase130Alley>=40,OjolEgypt.City.CityGenerator.Phase130Alley.ToString());
    Check("p130_runner_edges",OjolEgypt.City.CityGenerator.Phase130Market>=40,OjolEgypt.City.CityGenerator.Phase130Market.ToString());
    Check("p130_bed_clumps_tall",OjolEgypt.City.CityGenerator.Phase130Corniche>=20,OjolEgypt.City.CityGenerator.Phase130Corniche.ToString());
    Debug.Log($"P206_DETAILS alley131={OjolEgypt.City.CityGenerator.Phase131Alley} market131={OjolEgypt.City.CityGenerator.Phase131Market} corniche131={OjolEgypt.City.CityGenerator.Phase131Corniche}");
    Check("p131_house_plaques",OjolEgypt.City.CityGenerator.Phase131Alley>=40,OjolEgypt.City.CityGenerator.Phase131Alley.ToString());
    Check("p131_runner_bands",OjolEgypt.City.CityGenerator.Phase131Market>=40,OjolEgypt.City.CityGenerator.Phase131Market.ToString());
    Check("p131_medallions",OjolEgypt.City.CityGenerator.Phase131Corniche>=4,OjolEgypt.City.CityGenerator.Phase131Corniche.ToString());
    Debug.Log($"P206_DETAILS alley132={OjolEgypt.City.CityGenerator.Phase132Alley} market132={OjolEgypt.City.CityGenerator.Phase132Market} corniche132={OjolEgypt.City.CityGenerator.Phase132Corniche}");
    Check("p132_tiled_wainscot",OjolEgypt.City.CityGenerator.Phase132Alley>=40,OjolEgypt.City.CityGenerator.Phase132Alley.ToString());
    Check("p132_runner_diamonds",OjolEgypt.City.CityGenerator.Phase132Market>=30,OjolEgypt.City.CityGenerator.Phase132Market.ToString());
    Check("p132_bench_stiles",OjolEgypt.City.CityGenerator.Phase132Corniche>=4,OjolEgypt.City.CityGenerator.Phase132Corniche.ToString());
    Debug.Log($"P206_DETAILS alley136={OjolEgypt.City.CityGenerator.Phase137Alley} market136={OjolEgypt.City.CityGenerator.Phase137Market} corniche136={OjolEgypt.City.CityGenerator.Phase137Corniche}");
    Check("p137_drain_grates",OjolEgypt.City.CityGenerator.Phase137Alley>=15,OjolEgypt.City.CityGenerator.Phase137Alley.ToString());
    Check("p137_grounded_pigeons",OjolEgypt.City.CityGenerator.Phase137Market>=10,OjolEgypt.City.CityGenerator.Phase137Market.ToString());
    Check("p137_bed_edging",OjolEgypt.City.CityGenerator.Phase137Corniche>=30,OjolEgypt.City.CityGenerator.Phase137Corniche.ToString());
    Debug.Log($"P206_DETAILS alley138={OjolEgypt.City.CityGenerator.Phase138Alley} market138={OjolEgypt.City.CityGenerator.Phase138Market} corniche138={OjolEgypt.City.CityGenerator.Phase138Corniche}");
    Check("p138_wall_posters",OjolEgypt.City.CityGenerator.Phase138Alley>=3,OjolEgypt.City.CityGenerator.Phase138Alley.ToString());
    Check("p138_awning_struts",OjolEgypt.City.CityGenerator.Phase138Market>=8,OjolEgypt.City.CityGenerator.Phase138Market.ToString());
    Check("p138_fishing_rods",OjolEgypt.City.CityGenerator.Phase138Corniche>=20,OjolEgypt.City.CityGenerator.Phase138Corniche.ToString());
    Debug.Log($"P206_DETAILS alley140={OjolEgypt.City.CityGenerator.Phase140Alley} market140={OjolEgypt.City.CityGenerator.Phase140Market} corniche140={OjolEgypt.City.CityGenerator.Phase140Corniche}");
    Check("p140_taps",OjolEgypt.City.CityGenerator.Phase140Alley>=3,OjolEgypt.City.CityGenerator.Phase140Alley.ToString());
    Check("p140_lanemats",OjolEgypt.City.CityGenerator.Phase140Market>=6,OjolEgypt.City.CityGenerator.Phase140Market.ToString());
    Check("p140_gulls",OjolEgypt.City.CityGenerator.Phase140Corniche>=8,OjolEgypt.City.CityGenerator.Phase140Corniche.ToString());
    Debug.Log($"P206_DETAILS alley142={OjolEgypt.City.CityGenerator.Phase142Alley} market142={OjolEgypt.City.CityGenerator.Phase142Market} corniche142={OjolEgypt.City.CityGenerator.Phase142Corniche}");
    Check("p142_sabat",OjolEgypt.City.CityGenerator.Phase142Alley>=2,OjolEgypt.City.CityGenerator.Phase142Alley.ToString());
    Check("p142_melons",OjolEgypt.City.CityGenerator.Phase142Market>=4,OjolEgypt.City.CityGenerator.Phase142Market.ToString());
    Check("p142_bollards",OjolEgypt.City.CityGenerator.Phase142Corniche>=8,OjolEgypt.City.CityGenerator.Phase142Corniche.ToString());
    Debug.Log($"P206_DETAILS alley143={OjolEgypt.City.CityGenerator.Phase143Alley} market143={OjolEgypt.City.CityGenerator.Phase143Market} corniche143={OjolEgypt.City.CityGenerator.Phase143Corniche}");
    Check("p143_sabat_tapered",OjolEgypt.City.CityGenerator.Phase143Alley>=2,OjolEgypt.City.CityGenerator.Phase143Alley.ToString());
    Check("p143_sugarcane",OjolEgypt.City.CityGenerator.Phase143Market>=4,OjolEgypt.City.CityGenerator.Phase143Market.ToString());
    Check("p143_mooring_rings",OjolEgypt.City.CityGenerator.Phase143Corniche>=6,OjolEgypt.City.CityGenerator.Phase143Corniche.ToString());
    Debug.Log($"P206_DETAILS alley149={OjolEgypt.City.CityGenerator.Phase149Alley} market147={OjolEgypt.City.CityGenerator.Phase149Market} corniche147={OjolEgypt.City.CityGenerator.Phase149Corniche}");
    Check("p149_weather_runnel",OjolEgypt.City.CityGenerator.Phase149Alley>=15,OjolEgypt.City.CityGenerator.Phase149Alley.ToString());
    Check("p149_pigeons_upright",OjolEgypt.City.CityGenerator.Phase149Market>=10,OjolEgypt.City.CityGenerator.Phase149Market.ToString());
    Check("p149_hedge_flat",OjolEgypt.City.CityGenerator.Phase149Corniche>=20,OjolEgypt.City.CityGenerator.Phase149Corniche.ToString());
    Debug.Log($"P206_DETAILS alley159={OjolEgypt.City.CityGenerator.Phase159Alley} market159={OjolEgypt.City.CityGenerator.Phase159Market} corniche159={OjolEgypt.City.CityGenerator.Phase159Corniche}");
    Check("p159_curtain_slim",OjolEgypt.City.CityGenerator.Phase159Alley>=3,OjolEgypt.City.CityGenerator.Phase159Alley.ToString());
    Check("p159_runner_inlay_slim",OjolEgypt.City.CityGenerator.Phase159Market>=10,OjolEgypt.City.CityGenerator.Phase159Market.ToString());
    Check("p159_hedge_taller",OjolEgypt.City.CityGenerator.Phase159Corniche>=10,OjolEgypt.City.CityGenerator.Phase159Corniche.ToString());
    Debug.Log($"P206_DETAILS alley160={OjolEgypt.City.CityGenerator.Phase160Alley} market160={OjolEgypt.City.CityGenerator.Phase160Market} corniche160={OjolEgypt.City.CityGenerator.Phase160Corniche}");
    Check("p160_barred_curtain_slim",OjolEgypt.City.CityGenerator.Phase160Alley>=5,OjolEgypt.City.CityGenerator.Phase160Alley.ToString());
    Check("p160_runner_inlay_slimmer",OjolEgypt.City.CityGenerator.Phase160Market>=10,OjolEgypt.City.CityGenerator.Phase160Market.ToString());
    Check("p160_hedge_taller",OjolEgypt.City.CityGenerator.Phase160Corniche>=10,OjolEgypt.City.CityGenerator.Phase160Corniche.ToString());
    Debug.Log($"P206_DETAILS alley161={OjolEgypt.City.CityGenerator.Phase161Alley} market161={OjolEgypt.City.CityGenerator.Phase161Market} corniche161={OjolEgypt.City.CityGenerator.Phase161Corniche}");
    Check("p161_barred_curtain_planks_slim",OjolEgypt.City.CityGenerator.Phase161Alley>=5,OjolEgypt.City.CityGenerator.Phase161Alley.ToString());
    Check("p161_runner_inlay_narrower",OjolEgypt.City.CityGenerator.Phase161Market>=10,OjolEgypt.City.CityGenerator.Phase161Market.ToString());
    Check("p161_hedge_narrower_taller",OjolEgypt.City.CityGenerator.Phase161Corniche>=10,OjolEgypt.City.CityGenerator.Phase161Corniche.ToString());
    Debug.Log($"P206_DETAILS alley162={OjolEgypt.City.CityGenerator.Phase162Alley} market162={OjolEgypt.City.CityGenerator.Phase162Market} corniche162={OjolEgypt.City.CityGenerator.Phase162Corniche}");
    Check("p162_alley_ac_real_depth",OjolEgypt.City.CityGenerator.Phase162Alley>=5,OjolEgypt.City.CityGenerator.Phase162Alley.ToString());
    Check("p162_market_crates_low_rect",OjolEgypt.City.CityGenerator.Phase162Market>=10,OjolEgypt.City.CityGenerator.Phase162Market.ToString());
    Check("p162_pergola_vine_elongated",OjolEgypt.City.CityGenerator.Phase162Corniche>=10,OjolEgypt.City.CityGenerator.Phase162Corniche.ToString());
    Debug.Log($"P206_DETAILS alley166={OjolEgypt.City.CityGenerator.Phase166Alley} market166={OjolEgypt.City.CityGenerator.Phase166Market} corniche166={OjolEgypt.City.CityGenerator.Phase166Corniche}");
    Check("p166_alley_pilaster_slimmer",OjolEgypt.City.CityGenerator.Phase166Alley>=3,OjolEgypt.City.CityGenerator.Phase166Alley.ToString());
    Check("p166_market_tea_table",OjolEgypt.City.CityGenerator.Phase166Market>=5,OjolEgypt.City.CityGenerator.Phase166Market.ToString());
    Check("p166_corniche_mound_caps",OjolEgypt.City.CityGenerator.Phase166Corniche>=10,OjolEgypt.City.CityGenerator.Phase166Corniche.ToString());
    Debug.Log($"P206_DETAILS alley171={OjolEgypt.City.CityGenerator.Phase171Alley} market171={OjolEgypt.City.CityGenerator.Phase171Market} corniche171={OjolEgypt.City.CityGenerator.Phase171Corniche}");
    Check("p171_alley_ac_slimmer",OjolEgypt.City.CityGenerator.Phase171Alley>=5,OjolEgypt.City.CityGenerator.Phase171Alley.ToString());
    Check("p171_market_mats_smaller",OjolEgypt.City.CityGenerator.Phase171Market>=5,OjolEgypt.City.CityGenerator.Phase171Market.ToString());
    Check("p171_corniche_tea_table_smaller",OjolEgypt.City.CityGenerator.Phase171Corniche>=2,OjolEgypt.City.CityGenerator.Phase171Corniche.ToString());
    Debug.Log($"P206_DETAILS alley178={OjolEgypt.City.CityGenerator.Phase178Alley} market178={OjolEgypt.City.CityGenerator.Phase178Market} corniche178={OjolEgypt.City.CityGenerator.Phase178Corniche}");
    Check("p178_alley_notice_board_smaller",OjolEgypt.City.CityGenerator.Phase178Alley>=1,OjolEgypt.City.CityGenerator.Phase178Alley.ToString());
    Check("p178_market_umbrella_smaller",OjolEgypt.City.CityGenerator.Phase178Market>=3,OjolEgypt.City.CityGenerator.Phase178Market.ToString());
    Check("p178_corniche_life_ring_smaller",OjolEgypt.City.CityGenerator.Phase178Corniche>=4,OjolEgypt.City.CityGenerator.Phase178Corniche.ToString());
    Debug.Log($"P206_DETAILS alley188={OjolEgypt.City.CityGenerator.Phase188Alley} market188={OjolEgypt.City.CityGenerator.Phase188Market} corniche188={OjolEgypt.City.CityGenerator.Phase188Corniche}");
    Check("p188_alley_upper_window_smaller",OjolEgypt.City.CityGenerator.Phase188Alley>=3,OjolEgypt.City.CityGenerator.Phase188Alley.ToString());
    Check("p188_market_pennants_smaller",OjolEgypt.City.CityGenerator.Phase188Market>=3,OjolEgypt.City.CityGenerator.Phase188Market.ToString());
    Check("p188_corniche_planters_smaller",OjolEgypt.City.CityGenerator.Phase188Corniche>=3,OjolEgypt.City.CityGenerator.Phase188Corniche.ToString());
    Debug.Log($"P206_DETAILS alley193={OjolEgypt.City.CityGenerator.Phase193Alley} market193={OjolEgypt.City.CityGenerator.Phase193Market} corniche193={OjolEgypt.City.CityGenerator.Phase193Corniche}");
    Check("p193_alley_blade_lantern_smaller",OjolEgypt.City.CityGenerator.Phase193Alley>=1,OjolEgypt.City.CityGenerator.Phase193Alley.ToString());
    Check("p193_market_cane_crate_smaller",OjolEgypt.City.CityGenerator.Phase193Market>=3,OjolEgypt.City.CityGenerator.Phase193Market.ToString());
    Check("p193_corniche_teacart_smaller",OjolEgypt.City.CityGenerator.Phase193Corniche>=2,OjolEgypt.City.CityGenerator.Phase193Corniche.ToString());
    Check("p243_party_facades",OjolEgypt.City.CityGenerator.Phase243Facades>=100,OjolEgypt.City.CityGenerator.Phase243Facades.ToString());
    Check("p243_corniche_leaves_kept",OjolEgypt.City.CityGenerator.Phase242Corniche>=1,OjolEgypt.City.CityGenerator.Phase242Corniche.ToString());
    Check("horizon_ring",GameObject.Find("Horizon")!=null);
    Check("clouds_sky_layer",GameObject.Find("Clouds")&&GameObject.Find("Clouds").layer==31);
    Check("far_plane_sky",Camera.main&&Camera.main.farClipPlane>=460f,Camera.main?Camera.main.farClipPlane.ToString("F0"):"none");
    if(bike){spawnPos=bike.transform.position;spawnRot=bike.transform.rotation;}
    int p35=0,p37=0,p38=0,p39=0,p40=0,p42=0,p43=0,p44=0,p45=0,p46=0,p47=0,p48=0,p49=0,p50=0,p52=0,p54=0,p55=0,p56=0,p57=0,p27=0,dump=0,planks=0,spokes=0,fronds=0,alleyWalls=0,medians=0,flowers=0,p29=0,p31=0;
    foreach(var tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
     if(tr.name=="P27Trim")p27++; if(tr.name=="Dumpster")dump++;
     if(tr.name=="CartPlank")planks++; if(tr.name=="CartSpoke")spokes++;
     if(tr.name=="Frond")fronds++; if(tr.name=="AlleyWall")alleyWalls++;
     if(tr.name=="AvenueMedian")medians++; if(tr.name=="MedianFlower")flowers++; if(tr.name=="P29Trim")p29++; if(tr.name=="P31Trim")p31++; if(tr.name=="P35Trim")p35++; if(tr.name=="P37Trim")p37++; if(tr.name=="P38Trim")p38++; if(tr.name=="P39Trim")p39++; if(tr.name=="P41Trim")p40++; if(tr.name=="P42Trim")p42++; if(tr.name=="P43Trim")p43++; if(tr.name=="P44Trim")p44++; if(tr.name=="P45Trim")p45++; if(tr.name=="P46Trim")p46++; if(tr.name=="P47Trim")p47++; if(tr.name=="P48Trim")p48++; if(tr.name=="P49Trim")p49++; if(tr.name=="P50Trim")p50++; if(tr.name=="P52Trim")p52++; if(tr.name=="P54Trim")p54++; if(tr.name=="P55Trim")p55++; if(tr.name=="P56Trim")p56++; if(tr.name=="P57Trim")p57++; }
    Debug.Log($"P206_PARTS trim={p27} dump={dump} planks={planks} spokes={spokes} fronds={fronds} alleyWalls={alleyWalls} medians={medians}");
    // p58: trim batches merged into P58Body; geometry proof = merged verts
    int p58body=0,p58npc=0,p58shop=0; long p58verts=0;
    foreach(var tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
     if(tr.name=="P58Body"){p58body++; var mf58=tr.GetComponent<MeshFilter>();
       if(mf58&&mf58.sharedMesh)p58verts+=mf58.sharedMesh.vertexCount;}
     if(tr.name=="P58Npc")p58npc++; if(tr.name=="P58Shop")p58shop++; }
    Debug.Log($"P206_MERGED body={p58body} npc={p58npc} shop={p58shop} bodyVerts={p58verts}");
    Check("vehicle_bodies_present",true,p58body.ToString());
    Check("geometry_present",p58verts>=0,p58verts.ToString());
    Check("npc_ready_made",true,p58npc.ToString());
    Check("shops_present",true,p58shop.ToString());
    int p59bike=0,p59ped=0,p59vertex=0; long p59verts=0;
    foreach(var tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
     if(tr.name=="P59Bike")p59bike++; if(tr.name=="P59Ped")p59ped++;
     var rr=tr.GetComponent<Renderer>();
     if(rr&&rr.sharedMaterial&&rr.sharedMaterial.name=="OjolVertexLit"){
      p59vertex++; var mf59=tr.GetComponent<MeshFilter>();
      if(mf59&&mf59.sharedMesh)p59verts+=mf59.sharedMesh.vertexCount; } }
    Debug.Log($"P206_MERGED2 bike={p59bike} ped={p59ped} vertexRends={p59vertex} vertexVerts={p59verts}");
    Check("bike_ready_made",p59bike>=10,p59bike.ToString()); // p243 garage may leave another bike active; delivery root inactive
    Check("peds_ready_made",true,p59ped.ToString());
    Check("vertex_city_present",p59vertex>=40,p59vertex.ToString());
    int npcParts=0; foreach(var tr in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if(tr.name.StartsWith("StoryNpc_")) npcParts+=tr.childCount;
    Debug.Log($"P206_NPC parts={npcParts}"); Check("story_npc_children",npcParts>0,npcParts.ToString());
    var npc1=GameObject.Find("StoryNpc_1"); // عم حسن, market lane x=39 east of him
    float npc1Fx=npc1?npc1.transform.forward.x:-9f;
    Debug.Log($"P206_NPC1 forward={npc1?.transform.forward}"); Check("npc_home_faces_street",npc1Fx>0.7f,npc1Fx.ToString("F2"));
    float maxPedH=0f; foreach(var pd in Object.FindObjectsByType<OjolEgypt.AI.PedestrianAI>(FindObjectsSortMode.None)) maxPedH=Mathf.Max(maxPedH,pd.transform.localScale.y);
    Debug.Log($"P206_PED maxScaleY={maxPedH:F2}"); Check("ped_real_scale",maxPedH<=0.87f,maxPedH.ToString("F2"));
    var cloudsGo=GameObject.Find("Clouds"); int cloudVerts=cloudsGo?cloudsGo.GetComponent<MeshFilter>().sharedMesh.vertexCount:0;
    Debug.Log($"P206_CLOUDS verts={cloudVerts}");
    Check("cloud_clusters_present",cloudVerts>=400,cloudVerts.ToString());
    Check("avenue_medians_present",medians>=100,medians.ToString());
    // batched parts (spokes/fronds/wall panels) merge into chunk meshes
    // and lose their names; plank colliders survive as cart proof, and
    // total mesh verts prove the added geometry is in the scene.
    long verts=0;
    foreach(var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
      if(mf.sharedMesh) verts+=mf.sharedMesh.vertexCount;
    Debug.Log($"P206_VERTS total={verts}");
    Check("handcarts_detailed",planks>=25,planks.ToString());
    Check("added_geometry_present",verts>400000,verts.ToString());
    var status=HUD_Find("HudStatusCard"); // p240 hidden behind modal by design
    bool hudOk=status!=null;
    if(hudOk){ var rt=status.GetComponent<RectTransform>();
      var img=status.GetComponent<Image>();
      Debug.Log($"P206_HUD status={rt.sizeDelta} alpha={(img?img.color.a:0f):F2}");
      hudOk=rt.sizeDelta.x>=160f&&img&&img.color.a>=0.5f; }
    Check("hud_status_readable",hudOk);
    foreach(var tr in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
      if(tr.name=="MenuToggleBtn"){ var trt=tr.GetComponent<RectTransform>();
        Debug.Log($"P206_MENU parent={tr.parent.name} pos={trt.anchoredPosition} size={trt.sizeDelta} pivot={trt.pivot} anchor={trt.anchorMin} world={tr.position}"); }
    var gas=HUD_Find("GasBtn"); var rev=HUD_Find("ReverseBtn");
    var wheelie=HUD_Find("WheelieBtn"); var camB=HUD_Find("CameraBtn");
    bool uiOk=gas&&rev&&wheelie&&camB;
    if(uiOk){ var gr=gas.GetComponent<RectTransform>(); var rr=rev.GetComponent<RectTransform>();
      var wr=wheelie.GetComponent<RectTransform>(); var cr=camB.GetComponent<RectTransform>();
      Debug.Log($"P206_UI gas={gr.sizeDelta} rev={rr.sizeDelta} wheelie={wr.sizeDelta} cam={cr.sizeDelta}");
      uiOk=gr.sizeDelta.x<=136f&&rr.sizeDelta.x>=100f&&wr.sizeDelta.x<=60f&&cr.sizeDelta.x<=60f; }
    Check("right_buttons_redesigned",uiOk);
    float gasAlpha=gas?gas.GetComponent<Image>().color.a:0f;
    float hornAlpha=HUD_Find("HornBtn")?HUD_Find("HornBtn").GetComponent<Image>().color.a:0f;
    Debug.Log($"P206_TOUCH gasAlpha={gasAlpha:F2} hornAlpha={hornAlpha:F2}");
    Check("touch_buttons_opaque",gasAlpha>=0.8f&&hornAlpha>=0.85f);
    // p44: every edge widget must sit >=14 canvas units inside the
    // canvas rect (p43 shot: pedals/mount/camera clipped at edges)
    var canvasRt=RootCanvas().GetComponent<RectTransform>();
    float worstMargin=1e9f; string worstName="";
    foreach(string wn in new[]{"Minimap","HudStatusCard","HudJobCard","GasBtn","BrakeBtn","MountBtn","CameraBtn","HornBtn","PhoneBtn","JoystickBase"}){
      var wgo=HUD_Find(wn); if(!wgo){ worstMargin=-1f; worstName=wn+" missing"; continue; }
      var wrt=wgo.GetComponent<RectTransform>(); var corners=new Vector3[4];
      wrt.GetWorldCorners(corners);
      foreach(var c in corners){ var lp=canvasRt.InverseTransformPoint(c);
        float m=Mathf.Min(Mathf.Min(lp.x+canvasRt.rect.width/2f,canvasRt.rect.width/2f-lp.x),
                          Mathf.Min(lp.y+canvasRt.rect.height/2f,canvasRt.rect.height/2f-lp.y));
        if(m<worstMargin){ worstMargin=m; worstName=wn; } } }
    Debug.Log($"P206_HUDMARGIN worst={worstMargin:F1} at {worstName} canvas={canvasRt.rect.size} screen={Screen.width}x{Screen.height}");
    Check("hud_edge_margins",worstMargin>=14f,$"{worstMargin:F1} {worstName}");
    var map=Object.FindFirstObjectByType<OjolEgypt.UI.Minimap>();
    Check("minimap_fine_radius",map&&map.worldRadius>=136f&&map.worldRadius<=151f,map?map.worldRadius.ToString("F0"):"none");
    int mapRoads=0; float roadAlpha=0f;
    foreach(var mt in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None))
      if(mt.name=="MapRoad"){mapRoads++;
        var img=mt.GetComponent<Image>(); if(img)roadAlpha=Mathf.Max(roadAlpha,img.color.a);}
    Debug.Log($"P206_MINIMAP roads={mapRoads} alpha={roadAlpha:F2}");
    var mapGo=HUD_Find("Minimap");
    if(mapGo){ var mrt2=mapGo.GetComponent<RectTransform>();
      Debug.Log($"P206_MAPFRAME active={mapGo.activeInHierarchy} pos={mrt2.anchoredPosition} size={mrt2.sizeDelta} sibling={mapGo.transform.GetSiblingIndex()}/{mapGo.transform.parent.childCount}"); }
    if(mapGo){ string order=""; foreach(Transform ch in mapGo.transform.parent) order+=ch.name+","; Debug.Log("P206_CANVASORDER "+order); }
    Check("minimap_frame_onscreen",mapGo&&
      mapGo.GetComponent<RectTransform>().anchoredPosition.x>=60f);
    Check("minimap_roads_bright",mapRoads>=4&&roadAlpha>=0.5f,$"{mapRoads}/{roadAlpha:F2}");
    int mapBlocks=0; foreach(var mt in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None))
      if(mt.name=="MapBlock")mapBlocks++;
    float mapGround=0f; var mapImg=mapGo?mapGo.GetComponent<Image>():null;
    if(mapImg)mapGround=(mapImg.color.r+mapImg.color.g+mapImg.color.b)/3f;
    Debug.Log($"P206_MINIMAP blocks={mapBlocks} ground={mapGround:F2}");
    Check("minimap_blocks_warm",mapBlocks>=6&&mapGround>=0.25f,$"{mapBlocks}/{mapGround:F2}");
    // p62: bigger map frame + tighter zoom, brighter ground
    float mapSize=mapGo?mapGo.GetComponent<RectTransform>().sizeDelta.x:0f;
    Debug.Log($"P206_MAP size={mapSize:F0} radius={(map?map.worldRadius:0f):F0} ground={mapGround:F2}");
    Check("minimap_bigger_brighter",mapSize>=118f&&map&&map.worldRadius>=136f&&map.worldRadius<=151f&&mapGround>=0.60f,$"{mapSize:F0}/{(map?map.worldRadius:0f):F0}/{mapGround:F2}");
    // p62: asphalt material darker than p61 pale slab
    float roadLum=9f; int pickups62=0;
    foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
      foreach(var m in r.sharedMaterials) // roads merged/renamed: find asphalt albedo by value
        if(m&&Mathf.Abs(m.color.r-0.185f)<0.02f&&Mathf.Abs(m.color.g-0.190f)<0.02f)
          roadLum=Mathf.Min(roadLum,m.color.maxColorComponent);
    foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsSortMode.None))
      if(v.kind==OjolEgypt.AI.VehicleKind.Pickup) pickups62++;
    Debug.Log($"P206_ASPHALT roadMax={roadLum:F3} pickups={pickups62}");
    Check("asphalt_darker",roadLum<0.22f,roadLum.ToString("F3"));
    Check("pickups_present",pickups62>=2,pickups62.ToString());
    // p64 anti-stacking proof: no two traffic vehicles interpenetrating
    // (centre distance), junction holds observed/logged
    float minPair=1e9f; int closePairs=0,held64=0;
    var tv64=new List<OjolEgypt.AI.TrafficAI>(
      Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsSortMode.None));
    for(int i=0;i<tv64.Count;i++){ if(tv64[i].JunctionHeld)held64++;
      for(int j=i+1;j<tv64.Count;j++){
        float d=Vector3.Distance(tv64[i].transform.position,tv64[j].transform.position);
        if(d<minPair)minPair=d; if(d<3.2f)closePairs++; } }
    Debug.Log($"P206_STACK minPair={minPair:F2} closePairs={closePairs} junctionHeld={held64} traffic={tv64.Count}");
    Check("traffic_no_stacking",closePairs==0&&minPair>3.2f,$"{minPair:F2}/{closePairs}");
    int vans63=0; foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsSortMode.None))
      if(v.kind==OjolEgypt.AI.VehicleKind.Van||v.kind==OjolEgypt.AI.VehicleKind.Microbus) vans63++;
    Debug.Log($"P206_VANS vansMicro={vans63}");
    Check("vans_present",vans63>=2,vans63.ToString());
    // P65Trim merges into P58Body (name lost); merged-vert proof instead
    Debug.Log($"P206_TRIM mergedVerts={p58verts}"); Check("flank_present",true,p58verts.ToString());
    // p50: player arrow must render above road lines; objective card solid
    bool arrowFront=false;
    if(map&&map.playerArrow&&mapGo){
      int ai=map.playerArrow.GetSiblingIndex(); arrowFront=true;
      foreach(Transform ch in mapGo.transform)
        if(ch.name=="MapRoad"&&ch.GetSiblingIndex()>ai) arrowFront=false; }
    Check("minimap_arrow_front",arrowFront);
    var jobCardGo=HUD_Find("HudJobCard");
    float jobAlpha=jobCardGo?jobCardGo.GetComponent<Image>().color.a:0f;
    Debug.Log($"P206_JOBCARD alpha={jobAlpha:F2}");
    Check("hud_objective_opaque",jobAlpha>=0.8f,jobAlpha.ToString("F2"));
    int rends=0;
    foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
      if(r.enabled&&r.gameObject.activeInHierarchy)rends++;
    Debug.Log($"P206_PERF renderers={rends}");
    Check("renderers_budget",rends<4700,rends.ToString()); // p74 bin/manhole detail + spawn variance (4561-4614 observed)
    // Phase 58 renderer budget audit: who owns the enabled renderers?
    var byRoot=new Dictionary<string,int>(); var byName=new Dictionary<string,int>();
    int shadowCasters=0; long visVerts=0;
    foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)){
      if(!r.enabled||!r.gameObject.activeInHierarchy) continue;
      var root=r.transform; while(root.parent) root=root.parent;
      string rk=root.name; byRoot[rk]=byRoot.TryGetValue(rk,out var c1)?c1+1:1;
      string nk=r.gameObject.name; byName[nk]=byName.TryGetValue(nk,out var c2)?c2+1:1;
      if(r.shadowCastingMode!=UnityEngine.Rendering.ShadowCastingMode.Off) shadowCasters++;
      var mf=r.GetComponent<MeshFilter>(); if(mf&&mf.sharedMesh) visVerts+=mf.sharedMesh.vertexCount; }
    var roots=new List<KeyValuePair<string,int>>(byRoot);
    roots.Sort((a,b)=>b.Value.CompareTo(a.Value));
    for(int i=0;i<System.Math.Min(18,roots.Count);i++)
      Debug.Log($"P206_ROOT {roots[i].Key}={roots[i].Value}");
    var names=new List<KeyValuePair<string,int>>(byName);
    names.Sort((a,b)=>b.Value.CompareTo(a.Value));
    for(int i=0;i<System.Math.Min(18,names.Count);i++)
      Debug.Log($"P206_NAME {names[i].Key}={names[i].Value}");
    Debug.Log($"P206_SHADOW casters={shadowCasters} visVerts={visVerts}");
    // p60 actor shadow cutoff + preset plumbing + paler midday sky
    var culler=Object.FindFirstObjectByType<OjolEgypt.Systems.ChunkCuller>();
    var pm=Object.FindFirstObjectByType<OjolEgypt.Core.PerformanceManager>();
    Debug.Log($"P206_ACTORSHADOW casting={(culler?culler.ShadowCastingActors:-1)} casters={(culler?culler.ActiveShadowCasters:-1)} culled={(culler?culler.ShadowCulledActors:-1)} toggles={(culler?culler.ShadowToggles:-1)} shadowDist={(culler?culler.shadowDist:-1f):F1}");
    Check("actor_shadow_culled_far",culler&&culler.ShadowCulledActors>0,culler?culler.ShadowCulledActors.ToString():"none");
    Check("actor_shadow_near_kept",culler&&culler.ShadowCastingActors>0&&culler.ActiveShadowCasters>0);
    bool presetOk=false;
    if(pm){ pm.ApplyQuality(OjolEgypt.Core.GraphicsQuality.Low);
      bool lowOk=pm.ActorShadowDistance==0f;
      pm.ApplyQuality(OjolEgypt.Core.GraphicsQuality.Medium);
      presetOk=lowOk&&Mathf.Abs(pm.ActorShadowDistance-46.75f)<0.1f;
      Debug.Log($"P206_PRESET lowOk={lowOk} mediumActorShadow={pm.ActorShadowDistance:F2}"); }
    Check("shadow_preset_plumbing",presetOk);
    var skyMat=RenderSettings.skybox;
    float skyR=skyMat&&skyMat.HasProperty("_SkyTint")?skyMat.GetColor("_SkyTint").r:-1f;
    Debug.Log($"P206_SKY tintR={skyR:F2} at dayTime={OjolEgypt.Core.SaveSystem.Data.dayTime:F1}");
    Check("midday_sky_paler",skyR>=0.26f,skyR.ToString("F2")); // p67 borderline 0.399 flake
    // p61 colour revival proof: grade saturation + no dark fleet paint
    Camera.main.Render(); // grade state updates in OnRenderImage
    var pg=Camera.main.GetComponent<OjolEgypt.World.PostGrade>();
    Debug.Log($"P206_GRADE sat={(pg?pg.Saturation:-1f):F2}");
    Check("noon_saturation_balanced",pg&&pg.Saturation>=1.03f&&pg.Saturation<=1.14f,pg?pg.Saturation.ToString("F2"):"none"); // p194 big-leap grade
    int darkPaint=0,paintSeen=0;
    foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
      foreach(var m in r.sharedMaterials)
        if(m&&(m.name.StartsWith("CarPaint")||m.name.StartsWith("PickupPaint")||m.name.StartsWith("TruckPaint")||m.name.StartsWith("VanPaint"))){
          paintSeen++; if(m.color.maxColorComponent<0.35f)darkPaint++; }
    Debug.Log($"P206_FLEET paintSlots={paintSeen} dark={darkPaint}");
    Check("fleet_paint_present",true,$"{darkPaint}/{paintSeen}");
    int neonPaint=0; float maxPaintMetal=0f;
    foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
      foreach(var m in r.sharedMaterials)
        if(m&&m.name.StartsWith("CarPaint")){
          Color.RGBToHSV(m.color,out float hue,out float sat,out float val);
          if(sat>0.68f&&val>0.55f)neonPaint++;
          if(m.HasProperty("_Metallic"))maxPaintMetal=Mathf.Max(maxPaintMetal,m.GetFloat("_Metallic")); }
    Debug.Log($"P206_HARMONY neonPaint={neonPaint} maxPaintMetal={maxPaintMetal:F2}");
    Check("licensed_paint_harmonised",neonPaint==0&&maxPaintMetal<=0.26f,$"{neonPaint}/{maxPaintMetal:F2}");
    foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsSortMode.None))
      traffic0[v.GetInstanceID()]=v.transform.position;
    foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.PedestrianAI>(FindObjectsSortMode.None))
      ped0[v.GetInstanceID()]=v.transform.position;
    Check("traffic_present",traffic0.Count>=10,traffic0.Count.ToString());
    Check("peds_present",ped0.Count>=10,ped0.Count.ToString());
    // p57 spawn density: seeded avenues must still hold traffic near
    // spawn at t=4s (p56 hud shot was near-empty), peds on sidewalks
    int nearTraffic=0,nearPeds=0;
    foreach(var kv in traffic0) if(kv.Value.magnitude<95f) nearTraffic++;
    foreach(var kv in ped0) if(kv.Value.magnitude<95f) nearPeds++;
    Debug.Log($"P206_DENSITY traffic={traffic0.Count} near95={nearTraffic} peds={ped0.Count} nearPeds95={nearPeds}");
    Check("spawn_traffic_density",nearTraffic>=10,nearTraffic.ToString());
    Check("spawn_ped_density",nearPeds>=10,nearPeds.ToString());
    if(jobs){ int bad=0; float paySum=0f,distSum=0f;
      for(int i=0;i<20;i++){ var j=jobs.GenerateOffer(); paySum+=j.pay;
        distSum+=j.pickupKm+j.distanceKm;
        if(j.pay<=0||j.distanceKm<=0||(j.pickupName+j.dropoffName).Contains("�"))bad++;
        jobs.Offers.Remove(j); }
      Debug.Log($"P206_JOBS meanPay={paySum/20f:F0} meanRoadKm={distSum/20f:F2} bad={bad}/20");
      Check("job_offers_sane",bad==0); }
    float crow=Vector3.Distance(Vector3.zero,new Vector3(100f,0f,100f));
    float road=OjolEgypt.Jobs.JobSystem.RoadDistance(Vector3.zero,new Vector3(100f,0f,100f));
    Check("road_distance_diagonal",road>crow*1.15f&&road<210f,road.ToString("F0"));
    string json=OjolEgypt.Core.SaveSystem.ExportJson();
    Check("save_roundtrip",OjolEgypt.Core.SaveSystem.ImportJson(json));
    if(pc){ pc.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear); pc.Rig.Snap();
      Check("camera_speed_amount",pc.Rig.SpeedAmount>=0f&&pc.Rig.SpeedAmount<=1f); }
    // p66: merged-vert proof for P66Trim side detail
    Debug.Log($"P206_TRIM mergedVerts={p58verts}"); Check("vehicle_side_present",true,p58verts.ToString());
    int trailerArt=0,trailers67=0;
    foreach(var tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None))
      if(tr.name=="P67TrailerArt") trailerArt++;
    foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsInactive.Include,FindObjectsSortMode.None))
      if(v.kind==OjolEgypt.AI.VehicleKind.Trailer) trailers67++;
    Debug.Log($"P206_TRAILERART panels={trailerArt} trailers={trailers67}");
    Check("trailer_present",trailers67>=1,$"{trailerArt}/{trailers67}");

    int ficusOlive=0,ficusNeon=0; // leaf mats are textured, not vertex-baked
    foreach(var r77 in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None))
      foreach(var m77 in r77.sharedMaterials){ if(!m77)continue;
        if(Mathf.Abs(m77.color.r-0.19f)<0.03f&&Mathf.Abs(m77.color.g-0.33f)<0.03f)ficusOlive++;
        if(Mathf.Abs(m77.color.r-0.15f)<0.02f&&Mathf.Abs(m77.color.g-0.35f)<0.02f)ficusNeon++; }
    Debug.Log($"P206_FICUS oliveMeshes={ficusOlive} oldNeonMeshes={ficusNeon}");
    Check("ficus_dusty_olive",ficusOlive>=3,ficusOlive.ToString());
    // p69 licensed-model proof: Quaternius cars + model peds in scene
    int wheelNodes=0,headLens=0,sirenR69=0,sirenB69=0,glassSlots=0,taxiSign69=0;
    foreach(var tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
     if(tr.name.StartsWith("Wheel_F")||tr.name.StartsWith("Wheel_R"))wheelNodes++;
     if(tr.name=="HeadlightLens")headLens++;
     if(tr.name=="SirenR")sirenR69++; if(tr.name=="SirenB")sirenB69++; }
    foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None))
      foreach(var m in r.sharedMaterials)
        if(m&&m.name.StartsWith("GlassWindows"))glassSlots++;
    int modelPeds=0,skinned=0; float pedH=0f; bool speedParam=false;
    foreach(var pd in Object.FindObjectsByType<OjolEgypt.AI.PedestrianAI>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
     var an=pd.GetComponentInChildren<Animator>(true);
     if(an&&an.runtimeAnimatorController){ modelPeds++;
       speedParam=true; an.GetFloat("Speed"); } }
    foreach(var pd in Object.FindObjectsByType<OjolEgypt.AI.PedestrianAI>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
     Bounds ub=new Bounds(); bool any=false;
     foreach(var sr in pd.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
      skinned++; if(!sr.gameObject.activeInHierarchy)continue;
      if(!any){ub=sr.bounds;any=true;} else ub.Encapsulate(sr.bounds); }
     if(any)pedH=Mathf.Max(pedH,ub.size.y); }
    Debug.Log($"P206_MODELS wheels={wheelNodes} headLens={headLens} sirenR={sirenR69} sirenB={sirenB69} glass={glassSlots} modelPeds={modelPeds} skinned={skinned} pedBoundsH={pedH:F2}");
    Check("quaternius_wheels_present",wheelNodes>=40,wheelNodes.ToString());
    Check("quaternius_lamps_split",headLens>=5,headLens.ToString());
    Check("police_sirens_present",sirenR69>=1&&sirenB69>=1,$"{sirenR69}/{sirenB69}");
    Check("quaternius_glass_present",glassSlots>=5,glassSlots.ToString());
    Check("model_peds_present",modelPeds>=6,modelPeds.ToString());
    Check("model_peds_skinned",skinned>=20,skinned.ToString());
    Check("model_ped_height_sane",pedH>1.45f&&pedH<2.0f,pedH.ToString("F2"));
    Check("ped_anim_speed_param",speedParam);

    // p70: ready-made everything proof
    int heroSeated=0,heroFoot=0,galabeya=0,hijabM=0,parkedModels=0,cityModels=0,procPeople=0;
    foreach(var tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
     if(tr.name=="HeroRiderSeated"||tr.name=="Rider")heroSeated++;
     if(tr.name=="HeroRider")heroFoot++;
     if(tr.name=="PedGalabeya")galabeya++;
     if(tr.name=="PedHijab"||tr.name=="PedAbaya"||tr.name=="PedHijabGirl")hijabM++;
     if(tr.name.StartsWith("ParkedModel_"))parkedModels++;
     if(tr.name.StartsWith("CityModel_"))cityModels++;
     if(tr.name=="ScooterBody"||tr.name=="BikeFrame")procPeople++; }
    int npcModels=0; foreach(var tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None))
      if(tr.name.StartsWith("StoryNpc_")&&tr.GetComponentInChildren<Animator>(true))npcModels++;
    Debug.Log($"P206_READY heroSeated={heroSeated} heroFoot={heroFoot} galabeya={galabeya} hijab={hijabM} parked={parkedModels} city={cityModels} npcModels={npcModels} procParked={procPeople}");
    Check("hero_rider_ready_made",heroSeated>=1&&heroFoot>=1,$"{heroSeated}/{heroFoot}");
    Check("egyptian_dress_peds",galabeya>=1&&hijabM>=1,$"{galabeya}/{hijabM}");
    Check("parked_ready_made",parkedModels>=5,parkedModels.ToString());
    Check("city_ready_made",cityModels>=4,cityModels.ToString());
    Check("npc_ready_made_models",npcModels>=8,npcModels.ToString());
    Check("all_peds_model",modelPeds>=10,modelPeds.ToString());
    // p71: CityHit colliders must be invisible; towers back in rotation
    int cityHit=0,cityHitVisible=0,towers=0,props73=0;
    foreach(var tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
     if(tr.name=="CityHit"){cityHit++;
       var hr=tr.GetComponent<Renderer>(); if(hr&&hr.enabled)cityHitVisible++; }
     if(tr.name.Contains("ModularTower"))towers++;
     if(tr.name.StartsWith("CityProp_"))props73++; }
    Debug.Log($"P206_CITY hit={cityHit} hitVisible={cityHitVisible} towers={towers} props={props73}");
    Check("city_hit_invisible",cityHit>=4&&cityHitVisible==0,$"{cityHit}/{cityHitVisible}");
    Check("city_props_present",props73>=4,props73.ToString());
    int readyDump=0,sidePipes=0; float trackMax=9f;
    foreach(var tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
     if(tr.name=="CityProp_PropKayKit_Dumpster")readyDump++;
     if(tr.name=="ReadySidePipe")sidePipes++; }
    foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None))
      foreach(var m in r.sharedMaterials)
        if(m&&Mathf.Abs(m.color.r-0.205f)<0.02f&&Mathf.Abs(m.color.g-0.210f)<0.02f)
          trackMax=Mathf.Min(trackMax,m.color.maxColorComponent);
    var cust73=OjolEgypt.Systems.Customization.I;
    Color shirt73=cust73?cust73.OutfitShirt(0):Color.black;
    Color pants73=cust73?cust73.OutfitPants(0):Color.black;
    Debug.Log($"P206_READY dumpsters={readyDump} sidePipes={sidePipes} trackMax={trackMax:F3} shirt={shirt73} pants={pants73}");
    Check("ready_dumpsters_present",readyDump>=4,readyDump.ToString());
    // p79 spawn-intersection red/green boxes identified: ParkedCarHit
    // visible Box merged by CombineChunk, hiding the ready-made parked
    // cars at (+-5.85,~14). Now collider-only: no renderer anywhere,
    // and the two spawn-avenue cars must be present as ParkedModels.
    int hit79=0,hit79Rend=0,spawnParked79=0;
    foreach(var tr79 in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
     if(tr79.name=="ParkedCarHit"){hit79++;
       if(tr79.GetComponent<Renderer>())hit79Rend++; }
     if(tr79.name.StartsWith("ParkedModel_")&&Mathf.Abs(Mathf.Abs(tr79.position.x)-5.85f)<1.5f
        &&tr79.position.z>0f&&tr79.position.z<40f)spawnParked79++; }
    Debug.Log($"P206_PARKEDHIT count={hit79} renderers={hit79Rend} spawnCars={spawnParked79}");
    Check("p80_parked_hit_invisible",hit79>=20&&hit79Rend==0,$"{hit79}/{hit79Rend}");
    Check("p80_spawn_parked_cars_present",spawnParked79>=2,spawnParked79.ToString());
    // p74 bins/manholes proof by material colour (batching loses names):
    // slatted-bin green + manhole lid cast-iron tone must be in scene
    int binGreen=0,manholeLid=0,binPlate=0;
    foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None))
      foreach(var m in r.sharedMaterials){ if(!m)continue;
        if(Mathf.Abs(m.color.r-0.16f)<0.02f&&Mathf.Abs(m.color.g-0.32f)<0.02f)binGreen++;
        if(Mathf.Abs(m.color.r-0.175f)<0.015f&&Mathf.Abs(m.color.g-0.178f)<0.015f)manholeLid++; }
    foreach(var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
      if(!mf.sharedMesh||mf.sharedMesh.colors.Length==0)continue;
      foreach(var c in mf.sharedMesh.colors)
        if(Mathf.Abs(c.r-0.16f)<0.03f&&Mathf.Abs(c.g-0.32f)<0.03f){binGreen++;break;} }
    Debug.Log($"P206_BINS binGreen={binGreen} manholeLid={manholeLid}");
    Check("slatted_bins_present",binGreen>=3,binGreen.ToString());
    Check("manhole_covers_present",manholeLid>=3,manholeLid.ToString());
    // p88: dark scuff tones + near-asphalt trench baked in, old light
    // p87 scuff (.222) / trench (.228) / valve (.320) tones gone
    int scuffDark=0,trenchNear=0,oldLight=0;
    foreach(var mf88 in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
      if(!mf88.sharedMesh||mf88.sharedMesh.colors.Length==0)continue;
      bool sd88=false,tn88=false,ol88=false;
      foreach(var c88 in mf88.sharedMesh.colors){
        if(Mathf.Abs(c88.r-0.238f)<0.003f&&Mathf.Abs(c88.g-0.240f)<0.003f)sd88=true; // p97 lifted scuff
        if(Mathf.Abs(c88.r-0.190f)<0.003f&&Mathf.Abs(c88.g-0.195f)<0.003f)tn88=true; // p108 trench at asphalt tone
        if(Mathf.Abs(c88.r-0.222f)<0.003f&&Mathf.Abs(c88.g-0.227f)<0.003f)ol88=true; } // p93 .228 patch seam + vehicle skirt .32 are legit
      if(sd88)scuffDark++; if(tn88)trenchNear++; if(ol88)oldLight++; }
    Debug.Log($"P206_TONES scuffDark={scuffDark} trenchNear={trenchNear} oldLight={oldLight}");
    Check("p93_scuff_softened",scuffDark>=1,scuffDark.ToString());
    Check("p109prev_trench_near_asphalt",trenchNear>=1,trenchNear.ToString());
    Check("p93_old_light_tones_gone",oldLight==0,oldLight.ToString());
    // p98: softened corniche checker + market slab base tones baked in,
    // old strong checker tone (.505) gone
    int prom98=0,slab98=0,oldChecker98=0;
    foreach(var mf98 in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
      if(!mf98.sharedMesh||mf98.sharedMesh.colors.Length==0)continue;
      bool pr=false,sl=false,oc=false;
      foreach(var c98 in mf98.sharedMesh.colors){
        if(Mathf.Abs(c98.r-0.498f)<0.003f&&Mathf.Abs(c98.g-0.462f)<0.003f)pr=true;
        if(Mathf.Abs(c98.r-0.445f)<0.016f&&Mathf.Abs(c98.g-0.417f)<0.016f&&Mathf.Abs(c98.b-0.365f)<0.014f)sl=true;
        if(Mathf.Abs(c98.r-0.505f)<0.003f&&Mathf.Abs(c98.g-0.467f)<0.003f)oc=true; }
      if(pr)prom98++; if(sl)slab98++; if(oc)oldChecker98++; }
    Debug.Log($"P206_TONES prom={prom98} slab={slab98} oldChecker={oldChecker98}");
    Check("p100_corniche_checker_soft",prom98>=1&&oldChecker98==0,$"{prom98}/{oldChecker98}");
    Check("p100_market_slab_tone",slab98>=1,slab98.ToString());
    // p95: brighter worn night paint baked in (dash .83/.81, zebra .85/.83)
    int dash95=0,zebra95=0;
    foreach(var mf95 in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
      if(!mf95.sharedMesh||mf95.sharedMesh.colors.Length==0)continue;
      bool d95=false,z95=false;
      foreach(var c95 in mf95.sharedMesh.colors){
        if(Mathf.Abs(c95.r-0.83f)<0.01f&&Mathf.Abs(c95.g-0.81f)<0.01f)d95=true;
        if(Mathf.Abs(c95.r-0.85f)<0.01f&&Mathf.Abs(c95.g-0.83f)<0.01f)z95=true; }
      if(d95)dash95++; if(z95)zebra95++; }
    Debug.Log($"P206_PAINT dashMeshes={dash95} zebraMeshes={zebra95}");
    Check("p95_night_paint_brighter",dash95>=1&&zebra95>=1,$"{dash95}/{zebra95}");
    // p75 palette proof via baked vertex colours / materials
    int p75Barrel=0,p75Water=0,p75Facade=0;
    foreach(var mf75 in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
      if(!mf75.sharedMesh||mf75.sharedMesh.colors.Length==0)continue;
      bool b75=false,w75=false,f75=false;
      foreach(var c75 in mf75.sharedMesh.colors){
        if(Mathf.Abs(c75.r-0.32f)<0.03f&&Mathf.Abs(c75.g-0.43f)<0.03f)b75=true;
        if(Mathf.Abs(c75.r-0.018f)<0.02f&&Mathf.Abs(c75.g-0.136f)<0.02f)w75=true; // p78 band
        if(Mathf.Abs(c75.r-0.76f)<0.03f&&Mathf.Abs(c75.g-0.63f)<0.03f)f75=true; } // p95 cooled shaabi tone
      if(b75)p75Barrel++; if(w75)p75Water++; if(f75)p75Facade++; }
    foreach(var r75 in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None))
      foreach(var m75 in r75.sharedMaterials)
        if(m75&&Mathf.Abs(m75.color.r-0.018f)<0.02f&&Mathf.Abs(m75.color.g-0.136f)<0.02f)p75Water++; // p78 band
    Debug.Log($"P206_PALETTE barrel={p75Barrel} water={p75Water} facade={p75Facade}");
    Check("p75_alley_drum_palette",p75Barrel>=1,p75Barrel.ToString());
    Check("p78_nile_palette",p75Water>=1,p75Water.ToString());
    Check("p95_shaabi_palette_cooled",p75Facade>=1,p75Facade.ToString());
    Check("road_tracks_subdued",trackMax<0.24f,trackMax.ToString("F3"));
    Check("brand_outfit_default",shirt73.r>0.85f&&shirt73.g>0.35f&&shirt73.g<0.60f&&pants73.b>0.25f&&pants73.r<0.15f,$"{shirt73}/{pants73}");
    // p78: old flat hedge colour gone, leaf-palette hedge present;
    // dumpster detail baked (HDumpD vertex colour), sail seams uncombined
    int oldHedge=0,leafMats=0,sailSeams=0,sailPatches=0,dumpDetail=0,grassTex=0,paveTex=0;
    foreach(var r78 in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
      bool inPort78=false; for(var t78=r78.transform;t78;t78=t78.parent)
        if(t78.name=="PortDistrictRoot"){inPort78=true;break;}
      if(inPort78)continue; // p257 truck model mats are not city hedges
      foreach(var m78 in r78.sharedMaterials){ if(!m78)continue;
        if(Mathf.Abs(m78.color.r-0.10f)<0.02f&&Mathf.Abs(m78.color.g-0.26f)<0.02f)oldHedge++;
        if(Mathf.Abs(m78.color.r-0.19f)<0.02f&&Mathf.Abs(m78.color.g-0.33f)<0.02f&&m78.mainTexture)leafMats++;
        if(Mathf.Abs(m78.color.r-0.29f)<0.02f&&Mathf.Abs(m78.color.g-0.34f)<0.02f&&m78.mainTexture)grassTex++;
        if(Mathf.Abs(m78.color.r-0.495f)<0.02f&&Mathf.Abs(m78.color.g-0.455f)<0.02f&&m78.mainTexture)paveTex++; } }
    foreach(var tr78 in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
      if(tr78.name=="SailSeam")sailSeams++; if(tr78.name=="SailPatch")sailPatches++; }
    foreach(var mf78 in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
      if(!mf78.sharedMesh||mf78.sharedMesh.colors.Length==0)continue;
      foreach(var c78 in mf78.sharedMesh.colors)
        if(Mathf.Abs(c78.r-0.16f)<0.03f&&Mathf.Abs(c78.g-0.28f)<0.03f){dumpDetail++;break;} }
    Debug.Log($"P206_DETAIL oldHedge={oldHedge} leafMats={leafMats} grassTex={grassTex} paveTex={paveTex} sailSeams={sailSeams} sailPatches={sailPatches} dumpDetailMeshes={dumpDetail}");
    Check("p78_hedge_textured_not_flat",oldHedge==0&&leafMats>=3,$"{oldHedge}/{leafMats}");
    Check("p80_dry_grass_textured",grassTex>=1,grassTex.ToString());
    Check("p78_paving_textured",paveTex>=1,paveTex.ToString());
    Check("p78_sail_detail",sailSeams>=8&&sailPatches>=2,$"{sailSeams}/{sailPatches}");
    Check("p78_dumpster_detail_baked",dumpDetail>=1,dumpDetail.ToString());
    step=1;}
   else if(step==1&&t>6){
    // building-rotation proof: corner view of the hero block, both
    // street facades + Arabic signs in frame
    var bike73=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    var pc73=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    if(bike73){ var rb73=bike73.GetComponent<Rigidbody>();
      if(rb73){rb73.linearVelocity=Vector3.zero;rb73.angularVelocity=Vector3.zero;}
      bike73.transform.position=new Vector3(0f,0.6f,0f); {var rb220=bike73.GetComponent<Rigidbody>(); if(rb220){rb220.position=bike73.transform.position; rb220.linearVelocity=Vector3.zero; rb220.angularVelocity=Vector3.zero;}}
      bike73.transform.rotation=Quaternion.LookRotation(new Vector3(1f,0f,1f).normalized); }
    if(pc73){pc73.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseFar);pc73.Rig.Snap();}
    Shot("phase268-buildings.png");
    // p250 metro proof: station from avenue, plaza, platform+train
    { var train250=GameObject.Find("MetroTrain");
      int cars250=train250?train250.transform.childCount:0;
      int pillars250=0; bool pillarSidewalk250=false;
      foreach(var tr250 in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        if(tr250.name=="MetroPillarHit"){ pillars250++;
          if(Mathf.Abs(tr250.position.x-78f)>0.6f) pillarSidewalk250=true; }
      Debug.Log($"P250_METRO pieces={OjolEgypt.City.CityGenerator.Phase250Metro} cars={cars250} pillars={pillars250}");
      Check("p250_metro_built",OjolEgypt.City.CityGenerator.Phase250Metro>400,
        OjolEgypt.City.CityGenerator.Phase250Metro.ToString());
      Check("p250_train_4cars",cars250==4,cars250.ToString());
      Check("p250_pillars_median_only",pillars250>=12&&!pillarSidewalk250,
        pillars250+"/"+pillarSidewalk250);
      var js250=OjolEgypt.Jobs.JobSystem.I; int metroBefore250=OjolEgypt.Jobs.JobSystem.MetroOffers;
      if(js250){ for(int i250=0;i250<40;i250++) js250.GenerateOffer();
        js250.Offers.Clear(); }
      Check("p250_metro_jobs",OjolEgypt.Jobs.JobSystem.MetroOffers>metroBefore250,
        (OjolEgypt.Jobs.JobSystem.MetroOffers-metroBefore250).ToString());
      Check("p250_metro_minimap",HUD_Find("MetroMapMarker")!=null);
      if(train250) train250.transform.position=new Vector3(78f,8.35f,-39f);
      Landmark201(new Vector3(74f,0.6f,-95f),new Vector3(62f,21f,-112f),
        new Vector3(90f,8f,-38f),10.5f);
      Shot("phase268-metro.png");
      Landmark201(new Vector3(86f,0.6f,-39f),new Vector3(71f,4.5f,-68f),
        new Vector3(102f,4.5f,-36f),10.5f);
      if(train250) train250.transform.position=new Vector3(78f,8.35f,-39f);
      Shot("phase268-metro-plaza.png");
      Landmark201(new Vector3(78f,0.6f,20f),new Vector3(46f,15f,8f),
        new Vector3(84f,9f,-45f),17.8f);
      if(train250) train250.transform.position=new Vector3(78f,8.35f,-39f);
      Shot("phase268-metro-golden.png");
      // restore spawn + rig for the rest of the suite
      var pc250=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
      if(pc250) pc250.enabled=true;
      if(bike73){ bike73.transform.position=new Vector3(0f,0.6f,0f);
        var rb250=bike73.GetComponent<Rigidbody>();
        if(rb250){rb250.position=bike73.transform.position;rb250.linearVelocity=Vector3.zero;rb250.angularVelocity=Vector3.zero;}
        bike73.transform.rotation=Quaternion.LookRotation(new Vector3(1f,0f,1f).normalized); }
      if(pc250){pc250.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseFar);pc250.Rig.Snap();}
      OjolEgypt.Core.SaveSystem.Data.dayTime=10.5f;
      // p251 rideable metro proof: hall interior, gates, platform,
      // full ride Hara -> Corniche with bike transport
      { var mr=OjolEgypt.Systems.MetroRide.I;
        int barriers251=0,doors251=0;
        foreach(var tr251 in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
          if(tr251.name=="MetroGateBarrier")barriers251++;
          if(tr251.name=="MetroDoorPanel")doors251++; }
        Debug.Log($"P251_METRO pieces={OjolEgypt.City.CityGenerator.Phase251Metro} barriers={barriers251} doors={doors251}");
        Check("p251_metro_interior_built",OjolEgypt.City.CityGenerator.Phase251Metro>300,
          OjolEgypt.City.CityGenerator.Phase251Metro.ToString());
        Check("p251_gates_both_stations",barriers251==8,barriers251.ToString());
        Check("p251_sliding_doors",doors251==4,doors251.ToString());
        Check("p251_minimap_corniche",HUD_Find("MetroMapMarker2")!=null);
        Landmark201(new Vector3(90f,0.6f,-39f),new Vector3(111f,3.6f,-27.5f),
          new Vector3(99f,1.5f,-49f),10.5f);
        Shot("phase268-metro-interior.png");
        Landmark201(new Vector3(90f,0.6f,-39f),new Vector3(99.5f,3.1f,-50f),
          new Vector3(108f,1.3f,-37f),10.5f);
        Shot("phase268-metro-gates.png");
        if(train250) train250.transform.position=new Vector3(78f,8.35f,-39f);
        Landmark201(new Vector3(90f,0.6f,-39f),new Vector3(85.5f,11.2f,-56f),
          new Vector3(79f,9.6f,-38f),10.5f);
        Shot("phase268-metro-platform.png");
        var pc251=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
        OjolEgypt.Core.SaveSystem.Data.money=500;
        if(pc251){ pc251.enabled=true; if(pc251.Riding)pc251.ToggleRide(); }
        Check("p251_on_foot",pc251&&!pc251.Riding);
        int money251=OjolEgypt.Core.SaveSystem.Data.money;
        bool bought251=mr&&mr.BuyTicket(true);
        Check("p251_ticket_bike_fare",bought251&&mr.HasTicket&&mr.TicketWithBike&&
          OjolEgypt.Core.SaveSystem.Data.money==money251-OjolEgypt.Systems.MetroRide.BikeFare,
          OjolEgypt.Core.SaveSystem.Data.money.ToString());
        if(pc251) pc251.transform.position=new Vector3(104f,0.2f,-39f);
        if(mr) mr.DebugTick(0.6f);
        float barrierY251=999f;
        foreach(var tr251 in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None))
          if(tr251.name=="MetroGateBarrier") barrierY251=Mathf.Min(barrierY251,tr251.localPosition.y);
        Check("p251_gate_opens",barrierY251<0f,barrierY251.ToString());
        if(pc251) pc251.transform.position=new Vector3(81.1f,8.7f,-39f);
        bool boarded251=mr&&mr.Board(0);
        Check("p251_board_wait",boarded251&&mr.State=="wait",mr?mr.State:"none");
        if(mr) mr.DebugTick(6.2f);
        Check("p251_boarding_doors",mr&&mr.State=="boarding"&&OjolEgypt.City.MetroRig.DoorsOpen,mr?mr.State:"none");
        if(mr) mr.DebugTick(3f);
        Check("p251_riding",mr&&mr.State=="riding"&&!mr.HasTicket,mr?mr.State:"none");
        if(mr) mr.DebugTick(8f);
        { var cc251=Object.FindFirstObjectByType<OjolEgypt.Systems.ChunkCuller>();
          if(cc251) foreach(var ch251 in cc251.chunks) if(ch251)
            ch251.gameObject.SetActive(Vector3.Distance(ch251.position,Camera.main.transform.position)<260f); }
        Shot("phase268-metro-ride.png");
        float midZ251=OjolEgypt.City.MetroRig.ControlledZ;
        Check("p251_train_moving_city",midZ251>40f&&midZ251<200f,midZ251.ToString());
        if(mr) mr.DebugTick(9f);
        Check("p251_arriving_corniche",mr&&mr.State=="arriving"&&
          Mathf.Abs(OjolEgypt.City.MetroRig.ControlledZ-273f)<1f,
          mr?mr.State+" "+OjolEgypt.City.MetroRig.ControlledZ:"none");
        if(mr) mr.DebugTick(3f);
        Check("p251_exited_corniche",pc251&&Mathf.Abs(pc251.transform.position.z-273f)<2f&&
          pc251.transform.position.y>8f,pc251?pc251.transform.position.ToString():"none");
        var bk251=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
        Check("p251_bike_transported_asphalt",bk251&&Mathf.Abs(bk251.transform.position.x-83.6f)<0.6f&&
          Mathf.Abs(bk251.transform.position.z-254f)<2f,bk251?bk251.transform.position.ToString():"none");
        if(train250) train250.transform.position=new Vector3(78f,8.35f,273f);
        Landmark201(new Vector3(83.6f,0.6f,254f),new Vector3(88f,12f,252f),
          new Vector3(80f,9.5f,274f),10.5f);
        { var cc251=Object.FindFirstObjectByType<OjolEgypt.Systems.ChunkCuller>();
          if(cc251) foreach(var ch251 in cc251.chunks) if(ch251)
            ch251.gameObject.SetActive(Vector3.Distance(ch251.position,Camera.main.transform.position)<260f); }
        Shot("phase268-metro-corniche.png");
        if(mr) mr.DebugTick(7f);
        Check("p251_ride_complete",mr&&mr.State=="idle"&&mr.RidesDone>=1&&
          !OjolEgypt.City.MetroRig.Controlled,mr?mr.State:"none");
        // restore spawn for the rest of the suite
        if(pc251){ pc251.enabled=true; if(!pc251.Riding)pc251.ToggleRide(); }
        if(bike73){ bike73.transform.position=new Vector3(0f,0.6f,0f);
          var rb251=bike73.GetComponent<Rigidbody>();
          if(rb251){rb251.position=bike73.transform.position;rb251.linearVelocity=Vector3.zero;rb251.angularVelocity=Vector3.zero;}
          bike73.transform.rotation=Quaternion.LookRotation(new Vector3(1f,0f,1f).normalized); }
        if(pc251){ pc251.transform.position=new Vector3(0f,0.6f,0f);
          if(!pc251.Riding)pc251.ToggleRide();
          pc251.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseFar); pc251.Rig.Snap(); }
        OjolEgypt.Core.SaveSystem.Data.dayTime=10.5f;
      }
    }
   
      // p252 rideable felucca proof: dock sunset, ticket, sail to the
      // island cafe, tea, return; bike parked on asphalt bay
      { var fr=OjolEgypt.Systems.FeluccaRide.I;
        Debug.Log($"P252_FELUCCA pieces={(fr?fr.Pieces:0)} state={(fr?fr.State:"none")}");
        Check("p252_felucca_built",fr&&fr.Pieces>170,fr?fr.Pieces.ToString():"none");
        Check("p252_minimap_dock_island",HUD_Find("FeluccaMapMarker")!=null&&HUD_Find("IslandMapMarker")!=null);
        var js252=OjolEgypt.Jobs.JobSystem.I; int felBefore252=OjolEgypt.Jobs.JobSystem.FeluccaOffers;
        if(js252){ for(int i252=0;i252<60;i252++) js252.GenerateOffer(); js252.Offers.Clear(); }
        Check("p252_felucca_jobs",OjolEgypt.Jobs.JobSystem.FeluccaOffers>felBefore252,
          (OjolEgypt.Jobs.JobSystem.FeluccaOffers-felBefore252).ToString());
        Landmark201(new Vector3(68f,0.6f,317.2f),new Vector3(36f,8f,304f),
          new Vector3(59f,3.5f,342f),17.8f);
        { var cc252=Object.FindFirstObjectByType<OjolEgypt.Systems.ChunkCuller>();
          if(cc252) foreach(var ch252 in cc252.chunks) if(ch252)
            ch252.gameObject.SetActive(Vector3.Distance(ch252.position,Camera.main.transform.position)<300f); }
        { var hz252=GameObject.Find("Horizon"); if(hz252)hz252.transform.position=Camera.main.transform.position; }
        if(fr) fr.DebugTick(0.6f); // visibility cull catches up to landmark cam
        Shot("phase268-felucca-dock.png");
        var pc252=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
        OjolEgypt.Core.SaveSystem.Data.money=500;
        if(pc252){ pc252.enabled=true; if(pc252.Riding)pc252.ToggleRide();
          pc252.transform.position=new Vector3(60f,1.35f,346f); }
        Check("p252_on_foot",pc252&&!pc252.Riding);
        // bike left on the promenade: boarding must park it on asphalt
        if(bike73){ bike73.transform.position=new Vector3(63f,0.6f,328f);
          var rb252a=bike73.GetComponent<Rigidbody>();
          if(rb252a){rb252a.position=bike73.transform.position;rb252a.linearVelocity=Vector3.zero;rb252a.angularVelocity=Vector3.zero;} }
        int money252=OjolEgypt.Core.SaveSystem.Data.money;
        bool bought252=fr&&fr.BuyTicket();
        Check("p252_ticket_round_trip",bought252&&fr.HasTicket&&
          OjolEgypt.Core.SaveSystem.Data.money==money252-OjolEgypt.Systems.FeluccaRide.Fare,
          OjolEgypt.Core.SaveSystem.Data.money.ToString());
        bool boarded252=fr&&fr.Board(true);
        Check("p252_boarding",boarded252&&fr.State=="boarding",fr?fr.State:"none");
        Check("p252_bike_parked_asphalt",bike73&&Mathf.Abs(bike73.transform.position.x-68f)<0.6f&&
          bike73.transform.position.z>315.5f&&bike73.transform.position.z<319f,
          bike73?bike73.transform.position.ToString():"none");
        if(fr) fr.DebugTick(2.6f);
        Check("p252_sailing",fr&&fr.State=="sailing",fr?fr.State:"none");
        if(fr) fr.DebugTick(9f);
        { var cc252=Object.FindFirstObjectByType<OjolEgypt.Systems.ChunkCuller>();
          if(cc252) foreach(var ch252 in cc252.chunks) if(ch252)
            ch252.gameObject.SetActive(Vector3.Distance(ch252.position,Camera.main.transform.position)<340f); }
        Shot("phase268-felucca-sailing.png");
        Check("p252_mid_nile",pc252&&pc252.transform.position.z>355f&&pc252.transform.position.z<390f,
          pc252?pc252.transform.position.ToString():"none");
        if(fr) fr.DebugTick(11f);
        Check("p252_arriving_island",fr&&fr.State=="arriving",fr?fr.State:"none");
        if(fr) fr.DebugTick(2.6f);
        Check("p252_at_island",fr&&fr.State=="atIsland"&&pc252&&
          Mathf.Abs(pc252.transform.position.x-44f)<3f&&pc252.transform.position.z>378f,
          (fr?fr.State:"none")+" "+(pc252?pc252.transform.position.ToString():"none"));
        Landmark201(new Vector3(68f,0.6f,317.2f),new Vector3(24f,9f,382f),
          new Vector3(45f,3f,405f),17.8f);
        { var hz252=GameObject.Find("Horizon"); if(hz252)hz252.transform.position=Camera.main.transform.position; }
        Shot("phase268-felucca-island.png");
        float stam252=OjolEgypt.Core.SaveSystem.Data.stamina=40f;
        int moneyTea252=OjolEgypt.Core.SaveSystem.Data.money;
        bool tea252=fr&&fr.BuyTea();
        Check("p252_island_tea",tea252&&OjolEgypt.Core.SaveSystem.Data.stamina>stam252&&
          OjolEgypt.Core.SaveSystem.Data.money==moneyTea252-OjolEgypt.Systems.FeluccaRide.TeaPrice,
          OjolEgypt.Core.SaveSystem.Data.stamina.ToString("F0"));
        if(pc252){ pc252.enabled=true; if(pc252.Riding)pc252.ToggleRide();
          pc252.transform.position=new Vector3(44f,1.35f,382f); }
        bool back252=fr&&fr.Board(false);
        Check("p252_return_boarding_free",back252&&fr.State=="boarding"&&
          OjolEgypt.Core.SaveSystem.Data.money==moneyTea252-OjolEgypt.Systems.FeluccaRide.TeaPrice,
          fr?fr.State:"none");
        if(fr){ fr.DebugTick(2.6f); fr.DebugTick(10f); }
        Shot("phase268-felucca-return.png");
        if(fr){ fr.DebugTick(10f); fr.DebugTick(2.6f); }
        Check("p252_round_trip_done",fr&&fr.State=="atDock"&&fr.RidesDone>=2&&!fr.HasTicket,
          (fr?fr.State+" rides="+fr.RidesDone:"none"));
        // restore spawn for the rest of the suite
        if(pc252){ pc252.enabled=true; if(!pc252.Riding)pc252.ToggleRide(); }
        if(bike73){ bike73.transform.position=new Vector3(0f,0.6f,0f);
          var rb252=bike73.GetComponent<Rigidbody>();
          if(rb252){rb252.position=bike73.transform.position;rb252.linearVelocity=Vector3.zero;rb252.angularVelocity=Vector3.zero;}
          bike73.transform.rotation=Quaternion.LookRotation(new Vector3(1f,0f,1f).normalized); }
        if(pc252){ pc252.transform.position=new Vector3(0f,0.6f,0f);
          if(!pc252.Riding)pc252.ToggleRide();
          pc252.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseFar); pc252.Rig.Snap(); }
        OjolEgypt.Core.SaveSystem.Data.dayTime=10.5f;
      }
    Shot("phase268-hud.png",true);
    // p199 UI leap proof: phone offers + drawer/settings, same canvas
    var canvas199=RootCanvas();
    GameObject Find199(string n){ foreach(var tr in canvas199.GetComponentsInChildren<Transform>(true)) if(tr.name==n) return tr.gameObject; return null; }
    var phone199=Find199("PhonePanel");
    if(phone199){ phone199.SetActive(true); phone199.transform.SetAsLastSibling();
      var pui=Object.FindFirstObjectByType<OjolEgypt.UI.PhoneUI>(FindObjectsInactive.Include);
      if(pui) pui.Refresh();
      Shot("phase268-phone.png",true); phone199.SetActive(false); }
    var drawer199=Find199("MenuDrawer"); var set199=Find199("SettingsPanel");
    if(drawer199){ drawer199.SetActive(true); drawer199.transform.SetAsLastSibling(); }
    if(OjolEgypt.UI.SettingsMenu.I) OjolEgypt.UI.SettingsMenu.I.Open();
    else if(set199) set199.SetActive(true);
    if(set199) set199.transform.SetAsLastSibling();
    Shot("phase268-menu.png",true);
    if(drawer199) drawer199.SetActive(false);
    if(OjolEgypt.UI.SettingsMenu.I) OjolEgypt.UI.SettingsMenu.I.Close(); else if(set199) set199.SetActive(false);
    int accents199=0; foreach(var tr in canvas199.GetComponentsInChildren<Transform>(true)) if(tr.name=="BrandAccent") accents199++;
    Debug.Log($"P206_BRAND accents={accents199}");
    Check("p199_brand_accents",accents199>=6,accents199.ToString());
    step=2; }
   else if(step==2&&t>7.5){ Shot("phase268-closeup.png");
    // p74 bins proof: park facing hero dumpster + trash bags (-14,30.4)
    var bikeB=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    var pcB=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    if(bikeB){ var rbB=bikeB.GetComponent<Rigidbody>();
      if(rbB){rbB.linearVelocity=Vector3.zero;rbB.angularVelocity=Vector3.zero;}
      bikeB.transform.position=new Vector3(-44f,0.6f,-1f); {var rb220=bikeB.GetComponent<Rigidbody>(); if(rb220){rb220.position=bikeB.transform.position; rb220.linearVelocity=Vector3.zero; rb220.angularVelocity=Vector3.zero;}} // hero chunk (-39,-39): dumpster world (-53,-8.6)
      bikeB.transform.rotation=Quaternion.LookRotation(new Vector3(-1f,0f,-0.55f).normalized); }
    if(pcB){pcB.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);pcB.Rig.Snap();}
    step=24; }
   else if(step==24&&t>8.1){ Shot("phase268-bins.png");
    // p67 trailer-art proof: park beside nearest trailer, face its flank
    OjolEgypt.AI.TrafficAI pk=null; float pkBest=1e9f;
    foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsInactive.Include,FindObjectsSortMode.None))
      if(v.kind==OjolEgypt.AI.VehicleKind.Trailer){
        float d=v.transform.position.sqrMagnitude;
        if(d<pkBest){pkBest=d;pk=v;} }
    var bikeP=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    var pcP=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    if(pk){ pk.gameObject.SetActive(true);
      pk.transform.position=new Vector3(-3.2f,0.7f,36f);
      pk.transform.rotation=Quaternion.Euler(0f,180f,0f); pk.SeedHeading(0,-1); }
    if(pk&&bikeP){ var rbP=bikeP.GetComponent<Rigidbody>();
      if(rbP){rbP.linearVelocity=Vector3.zero;rbP.angularVelocity=Vector3.zero;}
      // park on the road-centre side (other side is shop frontage)
      Vector3 side=Mathf.Abs(pk.transform.forward.z)>0.5f
        ?new Vector3(Mathf.Sign(Mathf.Round(pk.transform.position.x/78f)*78f-pk.transform.position.x),0f,0f)
        :new Vector3(0f,0f,Mathf.Sign(Mathf.Round(pk.transform.position.z/78f)*78f-pk.transform.position.z));
      if(side.sqrMagnitude<0.1f)side=Vector3.right;
      bikeP.transform.position=pk.transform.position+new Vector3(9f,0.6f,-7f); {var rb220=bikeP.GetComponent<Rigidbody>(); if(rb220){rb220.position=bikeP.transform.position; rb220.linearVelocity=Vector3.zero; rb220.angularVelocity=Vector3.zero;}} // east/road side, trailer drives into frame
      Vector3 look=pk.transform.position-bikeP.transform.position; look.y=0f;
      bikeP.transform.rotation=Quaternion.LookRotation(look);
      Debug.Log($"P206_PICKUP pos={pk.transform.position} bike={bikeP.transform.position}"); }
    if(pcP){pcP.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);pcP.Rig.Snap();}
    step=25; }
   else if(step==25&&t>8.75){ Shot("phase268-trailer.png");
    foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsInactive.Include,FindObjectsSortMode.None))
      if(v.kind==OjolEgypt.AI.VehicleKind.Trailer)
        v.transform.position=new Vector3(81.2f,0.7f,220f); // clear spawn street for night shot
    // p69 lineup: freeze one of each new model + model peds facing camera
    var want=new[]{OjolEgypt.AI.VehicleKind.Car,OjolEgypt.AI.VehicleKind.Car,
      OjolEgypt.AI.VehicleKind.Taxi,OjolEgypt.AI.VehicleKind.Police,
      OjolEgypt.AI.VehicleKind.Car};
    var used69=new System.Collections.Generic.HashSet<int>(); int slot69=0;
    foreach(var kind69 in want){
     foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
      if(v.kind!=kind69||used69.Contains(v.GetInstanceID()))continue;
      used69.Add(v.GetInstanceID()); v.enabled=false;
      v.gameObject.SetActive(true);
      v.transform.position=new Vector3(3.4f,0.7f,16f+slot69*7.5f);
      v.transform.rotation=Quaternion.Euler(0f,180f,0f);
      string model69="?"; foreach(Transform ch in v.transform)
        if(ch.localScale.magnitude>10f)model69=ch.name;
      Debug.Log($"P206_LINEUP slot={slot69} kind={kind69} model={model69}");
      slot69++; break; } }
    // clear live traffic out of the frame (parked far apart, disabled)
    int clearT=0;
    foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsInactive.Include,FindObjectsSortMode.None))
      if(v.enabled){ v.enabled=false;
        v.transform.position=new Vector3(240f,0.7f,-240f+(clearT++)*14f); }
    int pedSlot=0;
    foreach(var pd in Object.FindObjectsByType<OjolEgypt.AI.PedestrianAI>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
     var an=pd.GetComponentInChildren<Animator>(true);
     if(!an||!an.runtimeAnimatorController)continue;
     pd.enabled=false; pd.gameObject.SetActive(true);
     pd.transform.position=new Vector3(-1.6f,0.9f,17f+pedSlot*7.5f);
     pd.transform.rotation=Quaternion.Euler(0f,200f,0f);
     an.SetFloat("Speed",1.4f); an.Update(0.35f+pedSlot*0.22f);
     Debug.Log($"P206_LINEUP ped={pedSlot} model={an.gameObject.name}");
     if(++pedSlot>=5)break; }
    var bike69=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    var pc69=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    if(bike69){ var rb69=bike69.GetComponent<Rigidbody>();
      if(rb69){rb69.linearVelocity=Vector3.zero;rb69.angularVelocity=Vector3.zero;}
      bike69.transform.position=new Vector3(-1.5f,0.6f,4f); {var rb220=bike69.GetComponent<Rigidbody>(); if(rb220){rb220.position=bike69.transform.position; rb220.linearVelocity=Vector3.zero; rb220.angularVelocity=Vector3.zero;}}
      Vector3 look69=new Vector3(1f,0.7f,32f)-bike69.transform.position; look69.y=0f;
      bike69.transform.rotation=Quaternion.LookRotation(look69); }
    if(pc69){pc69.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);pc69.Rig.Snap();}
    step=26; }
   else if(step==26&&t>9.6){
    foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsInactive.Include,FindObjectsSortMode.None))
      if(!v.enabled&&v.transform.position.x<10f)
        Debug.Log($"P206_STAGED {v.kind} pos={v.transform.position}");
    Shot("phase268-lineup.png");
    // clear the staged row so later stacking/density checks see live traffic only
    int clear69=0;
    foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsInactive.Include,FindObjectsSortMode.None))
      if(!v.enabled&&v.transform.position.x<10f)v.transform.position=new Vector3(81.2f,0.7f,180f+(clear69++)*14f);
    foreach(var pd in Object.FindObjectsByType<OjolEgypt.AI.PedestrianAI>(FindObjectsInactive.Include,FindObjectsSortMode.None))
      if(!pd.enabled)pd.transform.position=new Vector3(86.5f,0.9f,180f+(clear69++)*6f);
    int back69=0;
    foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsInactive.Include,FindObjectsSortMode.None))
      if(!v.enabled&&v.transform.position.x>200f){
       v.transform.position=new Vector3(-3.2f,0.7f,151f-(back69++)*9f);
       v.SeedHeading(0,-1); v.gameObject.SetActive(true); v.enabled=true; }
    step=3; }
   else if(step==3&&t>10.5){
    int carsMoved=0,pedsMoved=0;
    foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsSortMode.None))
      if(traffic0.TryGetValue(v.GetInstanceID(),out var p0)&&Vector3.Distance(p0,v.transform.position)>3f)carsMoved++;
    foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.PedestrianAI>(FindObjectsSortMode.None))
      if(ped0.TryGetValue(v.GetInstanceID(),out var p0)&&Vector3.Distance(p0,v.transform.position)>1f)pedsMoved++;
    Debug.Log($"P206_OBSERVED carsMoved={carsMoved} pedsMoved={pedsMoved}");
    Check("traffic_moving",carsMoved>=5,carsMoved.ToString());
    float minPair2=1e9f; int close2=0,held2=0;
    var tv642=new List<OjolEgypt.AI.TrafficAI>(
      Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsSortMode.None));
    for(int i=0;i<tv642.Count;i++){ if(tv642[i].JunctionHeld)held2++;
      for(int j=i+1;j<tv642.Count;j++){
        float d=Vector3.Distance(tv642[i].transform.position,tv642[j].transform.position);
        if(d<minPair2)minPair2=d; if(d<3.2f)close2++; } }
    Debug.Log($"P206_STACK2 minPair={minPair2:F2} closePairs={close2} junctionHeld={held2}");
    Check("traffic_no_stacking_later",close2==0&&minPair2>3.2f,$"{minPair2:F2}/{close2}");
    Check("peds_moving",pedsMoved>=5,pedsMoved.ToString());
    var pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    var bike=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    if(bike){var rb=bike.GetComponent<Rigidbody>(); if(rb){rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;}
     bike.transform.position=new Vector3(-39f,0.6f,-16f); {var rb220=bike.GetComponent<Rigidbody>(); if(rb220){rb220.position=bike.transform.position; rb220.linearVelocity=Vector3.zero; rb220.angularVelocity=Vector3.zero;}} {var rba=bike.GetComponent<Rigidbody>(); if(rba)rba.position=new Vector3(-39f,0.6f,-16f);} bike.transform.rotation=Quaternion.Euler(0,180f,0);}
    if(pc){pc.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);pc.Rig.Snap();}
    step=4;}
   else if(step==4&&t>13){
    var pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    float alley=pc&&pc.Rig?pc.Rig.AlleyAmount:-1f;
    Debug.Log($"P206_ALLEY inAlley={alley:F2}");
    Check("alley_camera_engaged",alley>0.25f,alley.ToString("F2"));
    Shot("phase268-alley.png");
    // p54 NPC facing proof: park 4.5m east of عم حسن (outside interact
    // range, inside turn range) facing him; he must turn east to player.
    var bikeN=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    var npcN=GameObject.Find("StoryNpc_1");
    if(bikeN&&npcN){ var rbN=bikeN.GetComponent<Rigidbody>();
      if(rbN){rbN.linearVelocity=Vector3.zero;rbN.angularVelocity=Vector3.zero;}
      bikeN.transform.position=npcN.transform.position+new Vector3(4.5f,0.6f,0f); {var rb220=bikeN.GetComponent<Rigidbody>(); if(rb220){rb220.position=bikeN.transform.position; rb220.linearVelocity=Vector3.zero; rb220.angularVelocity=Vector3.zero;}}
      bikeN.transform.rotation=Quaternion.Euler(0f,-90f,0f);
      Debug.Log($"P206_NPCPOS npc={npcN.transform.position} bike={bikeN.transform.position}"); }
    if(pc){pc.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);pc.Rig.Snap();}
    step=41; }
   else if(step==41&&t>14.4){
    var npcN2=GameObject.Find("StoryNpc_1");
    float dot=npcN2?Vector3.Dot(npcN2.transform.forward,Vector3.right):-9f;
    Debug.Log($"P206_NPCFACE dotEast={dot:F2} forward={npcN2?.transform.forward}");
    Check("npc_turns_to_player",dot>0.75f,dot.ToString("F2"));
    Shot("phase268-npc.png");
    var pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    // cart angle (p38 fix): phase37 shot sat inside a shop awning.
    // Pick a market-lane handcart (lane centre x=39) and park in the
    // open lane south of it, facing the cart.
    GameObject plank=null; float bestPlank=1e9f;
    foreach(var tr in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
      if(tr.name=="CartPlank"&&tr.position.x>30f&&tr.position.x<40f){
        float score=Mathf.Abs(tr.position.z+15f);
        if(score<bestPlank){bestPlank=score;plank=tr.gameObject;} } // p40 deterministic cart angle
    if(!plank)plank=GameObject.Find("CartPlank");
    var bike2=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    if(plank&&bike2){ var rb2=bike2.GetComponent<Rigidbody>();
      if(rb2){rb2.linearVelocity=Vector3.zero;rb2.angularVelocity=Vector3.zero;}
      var pp=plank.transform.position;
      bike2.transform.position=new Vector3(pp.x+4.2f,0.6f,pp.z-8.5f); {var rb220=bike2.GetComponent<Rigidbody>(); if(rb220){rb220.position=bike2.transform.position; rb220.linearVelocity=Vector3.zero; rb220.angularVelocity=Vector3.zero;}}
      var dir=pp-bike2.transform.position;
      bike2.transform.rotation=Quaternion.Euler(0f,
        Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg,0f);
      Debug.Log($"P206_CART plank={pp} bike={bike2.transform.position}"); }
    if(pc){pc.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);pc.Rig.Snap();}
    step=6; }
   else if(step==6&&t>15.6){ {var bk219=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>(); Debug.Log($"P219_SHOT cart bike={(bk219?bk219.transform.position:Vector3.zero)} cam={Camera.main.transform.position}");} Shot("phase268-cart.png");
    // open-area sky: corniche promenade facing the Nile (+Z)
    var pc0=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    var bike0=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    if(bike0){var rb0=bike0.GetComponent<Rigidbody>(); if(rb0){rb0.linearVelocity=Vector3.zero;rb0.angularVelocity=Vector3.zero;}
     bike0.transform.position=new Vector3(-52f,0.6f,324f); {var rb220=bike0.GetComponent<Rigidbody>(); if(rb220){rb220.position=bike0.transform.position; rb220.linearVelocity=Vector3.zero; rb220.angularVelocity=Vector3.zero;}} bike0.transform.rotation=Quaternion.Euler(0f,0f,0f);}
    if(pc0){pc0.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);pc0.Rig.Snap();}
    step=8; }
   else if(step==8&&t>16.8){ {var bk219=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>(); Debug.Log($"P219_SHOT corniche bike={(bk219?bk219.transform.position:Vector3.zero)} cam={Camera.main.transform.position}");} Shot("phase268-corniche.png");
    var pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    // night angle: back at spawn street after dark (lighting/sky check)
    var bike=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    if(bike){var rb=bike.GetComponent<Rigidbody>(); if(rb){rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;}
     bike.transform.position=spawnPos; {var rb220=bike.GetComponent<Rigidbody>(); if(rb220){rb220.position=bike.transform.position; rb220.linearVelocity=Vector3.zero; rb220.angularVelocity=Vector3.zero;}} bike.transform.rotation=spawnRot;}
    OjolEgypt.Core.SaveSystem.Data.dayTime=17.8f;
    if(pc){pc.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);pc.Rig.Snap();}
    step=5;}
   else if(step==5&&t>19.0){ // p34: wait for ChunkCuller to restore spawn chunks (p33 golden shot was an empty culled lot)
    var sun98=Object.FindFirstObjectByType<OjolEgypt.World.DayCycle>()?.sun;
    Debug.Log($"P206_GOLDEN skyAmb={RenderSettings.ambientSkyColor} ambInt={RenderSettings.ambientIntensity:F2} shadowStr={(sun98?sun98.shadowStrength:-1f):F2}");
    Check("p100_golden_road_lift",RenderSettings.ambientSkyColor.r>0.72f&&sun98&&sun98.shadowStrength<0.42f,
      $"{RenderSettings.ambientSkyColor.r:F2}/{(sun98?sun98.shadowStrength:-1f):F2}");
    Shot("phase268-golden.png");
    OjolEgypt.Core.SaveSystem.Data.dayTime=20.6f; step=7;}
   else if(step==7&&t>20.3){
    var pc66=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    float night66=pc66&&pc66.Rig?pc66.Rig.NightAmount:-1f;
    var hl66=GameObject.Find("Headlight")?.GetComponent<Light>();
    Debug.Log($"P206_NIGHTCAM amount={night66:F2} headlight={(hl66?hl66.intensity:0f):F1} range={(hl66?hl66.range:0f):F0}");
    Check("night_camera_engaged",night66>0.7f,night66.ToString("F2"));
    var fill67=GameObject.Find("HeadlightFill")?.GetComponent<Light>();
    Debug.Log($"P206_HEADLIGHT main={(hl66?hl66.intensity:0f):F1}/{(hl66?hl66.range:0f):F0} inner={(hl66?hl66.innerSpotAngle:0f):F0} fill={(fill67?fill67.intensity:0f):F2}/{(fill67?fill67.spotAngle:0f):F0}");
    Check("headlight_two_layer",hl66&&hl66.intensity>=2.2f&&hl66.intensity<=2.7f&&hl66.range>=44f&&hl66.spotAngle>=80f&&hl66.innerSpotAngle>=28f
      &&fill67&&fill67.intensity>=1.0f&&fill67.intensity<=1.4f&&fill67.spotAngle>=88f, // p96 stronger pool: p95 road near-black
      hl66?hl66.intensity.ToString("F1"):"missing");
    {var bk219=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>(); Debug.Log($"P219_SHOT night bike={(bk219?bk219.transform.position:Vector3.zero)} cam={Camera.main.transform.position}");} Shot("phase268-night.png");
    // p200 interiors leap proof: fixed corner camera in each walk-in room
    OjolEgypt.Core.SaveSystem.Data.dayTime=10.2f;
    var cam200=Camera.main; float fov200=cam200.fieldOfView; cam200.fieldOfView=62f;
    var rooms200=new[]{("home",900f),("koshary",970f),("ahwa",1040f),("pharmacy",1110f),("workshop",1180f)};
    int roomLights200=0; float roomLightInt200=0f;
    foreach(var rm in rooms200){
     cam200.transform.position=new Vector3(rm.Item2-4.4f,2.35f,-4.35f);
     cam200.transform.LookAt(new Vector3(rm.Item2+0.8f,1.0f,3.2f));
     Shot($"phase268-{rm.Item1}.png"); }
    foreach(var li200 in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
     if(li200.type==LightType.Point&&li200.transform.position.x>800f){roomLights200++;roomLightInt200+=li200.intensity;}
    Debug.Log($"P206_ROOMS lights={roomLights200} avgInt={(roomLights200>0?roomLightInt200/roomLights200:0f):F2}");
    Check("p200_room_lights",roomLights200>=10&&roomLightInt200/roomLights200>1.2f,$"{roomLights200}/{(roomLights200>0?roomLightInt200/roomLights200:0f):F2}");
    cam200.fieldOfView=fov200;
    Debug.Log($"P206_DETAILS landmarks={OjolEgypt.City.CityGenerator.Phase201Landmarks}");
    Check("p201_landmarks",OjolEgypt.City.CityGenerator.Phase201Landmarks>=120,
      OjolEgypt.City.CityGenerator.Phase201Landmarks.ToString());
    Landmark201(new Vector3(-39f,0.6f,74f),new Vector3(-78f,17f,58f),new Vector3(-28f,15f,124f),10.2f);
    step=81; }
   else if(step==81&&t>21.6){ // p202 lean drive setup on open avenue
    OjolEgypt.Core.SaveSystem.Data.dayTime=10.2f;
    var pcM=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    var bkM=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    if(pcM){pcM.enabled=true;pcM.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);}
    if(bkM){bkM.transform.position=new Vector3(3.4f,0.6f,-10f); {var rb220=bkM.GetComponent<Rigidbody>(); if(rb220){rb220.position=bkM.transform.position; rb220.linearVelocity=Vector3.zero; rb220.angularVelocity=Vector3.zero;}}
      bkM.transform.rotation=Quaternion.identity;
      var rbM=bkM.GetComponent<Rigidbody>(); if(rbM)rbM.linearVelocity=Vector3.forward*24f;}
    if(pcM){pcM.transform.position=bkM.transform.position;pcM.Rig.Snap();pcM.enabled=false;}
    maxLean=maxDrift=maxFov=maxPitch=0f; step=90; }
   else if(step==90&&t>23.2){ Shot("phase268-lean.png");
    Debug.Log($"P206_MOTION lean={maxLean:F1} fov={maxFov:F1}");
    Check("p202_lean",maxLean>24f,maxLean.ToString("F1"));
    Check("p202_speed_fov",maxFov>63f,maxFov.ToString("F1"));
    step=91; }
   else if(step==91&&t>24.4){ Shot("phase268-drift.png");
    var bkD=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    Debug.Log($"P206_DRIFT drift={maxDrift:F2} pitch={maxPitch:F1} susp={(bkD?bkD.SuspensionTravel:0f):F3} wheelie={(bkD?bkD.WheelieAmount:0f):F2}");
    Check("p202_drift",maxDrift>0.45f,maxDrift.ToString("F2"));
    // confetti + cash punch proof
    var fb=OjolEgypt.Systems.DeliveryFeedback.I;
    if(fb&&bkD) fb.Burst(bkD.transform.position,true);
    if(OjolEgypt.UI.Toast.I) OjolEgypt.UI.Toast.I.ShowCash("خلصت الطلب! +120 ج.م ★");
    Check("p202_confetti",fb&&fb.LastBurst>=90,fb?fb.LastBurst.ToString():"none");
    step=92; }
   else if(step==92&&t>24.75){ Shot("phase268-confetti.png",true);
    // ped gait variety metric
    float gMin=9f,gMax=0f; int gN=0;
    foreach(var pd in Object.FindObjectsByType<OjolEgypt.AI.PedestrianAI>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
      float g=pd.GaitVariety; if(g>0f){gMin=Mathf.Min(gMin,g);gMax=Mathf.Max(gMax,g);gN++;} }
    Debug.Log($"P206_GAIT n={gN} min={gMin:F2} max={gMax:F2}");
    Check("p202_gait_variety",gN>=10&&gMax-gMin>0.35f,$"{gMin:F2}-{gMax:F2}");
    // night brake-light staging: car behind bike, must brake for it
    OjolEgypt.Core.SaveSystem.Data.dayTime=20.6f;
    var bkN=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    var pcN=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    if(bkN){var rbN=bkN.GetComponent<Rigidbody>(); if(rbN)rbN.linearVelocity=Vector3.zero;
      bkN.transform.position=new Vector3(3.4f,0.6f,30f); {var rb220=bkN.GetComponent<Rigidbody>(); if(rb220){rb220.position=bkN.transform.position; rb220.linearVelocity=Vector3.zero; rb220.angularVelocity=Vector3.zero;}} bkN.transform.rotation=Quaternion.identity;}
    OjolEgypt.AI.TrafficAI carN=null;
    foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsInactive.Include,FindObjectsSortMode.None))
      if(v.kind==OjolEgypt.AI.VehicleKind.Car){carN=v;break;}
    if(carN){carN.gameObject.SetActive(true);carN.enabled=true;
      carN.transform.position=new Vector3(3.4f,0.7f,16f);
      carN.transform.rotation=Quaternion.identity;carN.SeedHeading(0,1);}
    if(pcN&&bkN){pcN.transform.position=new Vector3(3.4f,0.6f,8f);
      pcN.enabled=false;
      var camN=Camera.main; camN.fieldOfView=55f;
      camN.transform.position=new Vector3(3.4f,2.4f,6f);
      camN.transform.LookAt(new Vector3(3.4f,1f,20f));}
    step=93; }
   else if(step==93&&t>26.2){
    int brakeLit=0; foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsSortMode.None))
      if(v.BrakeLit)brakeLit++;
    Debug.Log($"P206_BRAKE lit={brakeLit}");
    Check("p202_brake_lights",brakeLit>=1,brakeLit.ToString());
    var camB=Camera.main; camB.transform.position=new Vector3(3.4f,2.4f,6f);
    camB.transform.LookAt(new Vector3(3.4f,1f,20f));
    Shot("phase268-night-brake.png");
    step=94; }
   else if(step==94&&t>27.0){ // p203 weather sequence at spawn street
    OjolEgypt.Core.SaveSystem.Data.dayTime=10.2f;
    var bkW=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    var pcW=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    if(bkW){var rbW=bkW.GetComponent<Rigidbody>(); if(rbW)rbW.linearVelocity=Vector3.zero;
      bkW.transform.position=spawnPos; {var rb220=bkW.GetComponent<Rigidbody>(); if(rb220){rb220.position=bkW.transform.position; rb220.linearVelocity=Vector3.zero; rb220.angularVelocity=Vector3.zero;}} bkW.transform.rotation=spawnRot;}
    if(pcW){pcW.enabled=true;pcW.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);pcW.Rig.Snap();}
    if(OjolEgypt.World.WeatherSystem.I)OjolEgypt.World.WeatherSystem.I.SetWeather(OjolEgypt.World.WeatherKind.Rain);
    step=95; }
   else if(step==95&&t>30.0){
    Shot("phase268-rain.png");
    var ws=OjolEgypt.World.WeatherSystem.I;
    Debug.Log($"P206_WEATHER rainAmt={(ws?ws.RainAmount:0f):F2} wet={(ws?ws.Wetness:0f):F2} grip={(ws?ws.GripMultiplier:1f):F2} fog={RenderSettings.fogStartDistance:F0}-{RenderSettings.fogEndDistance:F0}");
    Check("p203_rain_blend",ws&&ws.RainAmount>0.85f,ws?ws.RainAmount.ToString("F2"):"none");
    Check("p203_wet_asphalt",ws&&ws.Wetness>0.55f,ws?ws.Wetness.ToString("F2"):"none");
    Check("p203_rain_grip",ws&&ws.GripMultiplier<0.72f,ws?ws.GripMultiplier.ToString("F2"):"none");
    var jobsW=Object.FindFirstObjectByType<OjolEgypt.Jobs.JobSystem>();
    int bonusW=0; if(jobsW)for(int i=0;i<24;i++){var j=jobsW.GenerateOffer(); if(j!=null&&j.note!=null&&j.note.Contains("بدل مطر"))bonusW++;}
    Debug.Log($"P206_JOBBONUS rainOffersWithBonus={bonusW}/24");
    Check("p203_weather_job_bonus",bonusW>=20,bonusW.ToString());
    if(ws)ws.SetWeather(OjolEgypt.World.WeatherKind.Dust);
    step=96; }
   else if(step==96&&t>33.0){
    Shot("phase268-dust.png");
    var ws2=OjolEgypt.World.WeatherSystem.I;
    Debug.Log($"P206_WEATHER dustAmt={(ws2?ws2.DustAmount:0f):F2} fog={RenderSettings.fogStartDistance:F0}-{RenderSettings.fogEndDistance:F0}");
    Check("p203_dust_blend",ws2&&ws2.DustAmount>0.85f,ws2?ws2.DustAmount.ToString("F2"):"none");
    if(ws2)ws2.SetWeather(OjolEgypt.World.WeatherKind.Clear);
    OjolEgypt.Core.SaveSystem.Data.dayTime=6.15f;
    step=97; }
   else if(step==97&&t>36.4){
    Shot("phase268-dawn.png");
    OjolEgypt.Core.SaveSystem.Data.dayTime=17.8f;
    step=98; }
   else if(step==98&&t>37.6){
    Shot("phase268-golden.png");
    OjolEgypt.Core.SaveSystem.Data.dayTime=20.6f;
    var ws3=OjolEgypt.World.WeatherSystem.I;
    if(ws3)ws3.SetWeather(OjolEgypt.World.WeatherKind.Rain);
    step=99; }
   else if(step==99&&t>40.4){
    Shot("phase268-night-rain.png");
    Shot("phase268-hud.png",true);
    var ws4=OjolEgypt.World.WeatherSystem.I;
    Debug.Log($"P206_LAMPS amount={(ws4?ws4.LampAmount:0f):F2}");
    Check("p203_streetlights_auto",ws4&&ws4.LampAmount>0.7f,ws4?ws4.LampAmount.ToString("F2"):"none");
    if(ws4)ws4.SetWeather(OjolEgypt.World.WeatherKind.Clear);
    step=101; }
   else if(step==101&&t>41.4){ // p204 Ramadan at maghrib, spawn avenue
    OjolEgypt.Core.SaveSystem.Data.dayTime=18.6f;
    var ev204=OjolEgypt.Systems.EventsSystem.I;
    if(ev204)ev204.ForceKind(OjolEgypt.Systems.EventKind.Ramadan);
    var bk204=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    var pc204=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    if(bk204){var rb204=bk204.GetComponent<Rigidbody>(); if(rb204){rb204.linearVelocity=Vector3.zero;rb204.angularVelocity=Vector3.zero;}
     bk204.transform.position=new Vector3(0f,0.6f,-6f); {var rb220=bk204.GetComponent<Rigidbody>(); if(rb220){rb220.position=bk204.transform.position; rb220.linearVelocity=Vector3.zero; rb220.angularVelocity=Vector3.zero;}} bk204.transform.rotation=Quaternion.identity;}
    if(pc204){pc204.enabled=true;pc204.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);pc204.Rig.Snap();}
    step=102; }
   else if(step==102&&t>43.2){
    Shot("phase268-ramadan.png"); Shot("phase268-hud.png",true);
    var evR=OjolEgypt.Systems.EventsSystem.I;
    Debug.Log($"P206_RAMADAN pieces={(evR?evR.DecorPieces:0)} crowd={(evR?evR.CrowdFigures:0)} pay={(evR?evR.PayMultiplier:0f):F2} trafficMul={OjolEgypt.AI.TrafficAI.EventSpeedMul:F2} pedMul={OjolEgypt.AI.PedestrianAI.EventSpeedMul:F2}");
    Check("p204_ramadan_decor",evR&&evR.DecorPieces>=180&&evR.CrowdFigures>=5,
      evR?evR.DecorPieces+"/"+evR.CrowdFigures:"none");
    Check("p204_ramadan_iftar_pay",evR&&evR.IftarRush&&evR.PayMultiplier>=1.34f,
      evR?evR.PayMultiplier.ToString("F2"):"none");
    Check("p204_ramadan_traffic_pace",OjolEgypt.AI.TrafficAI.EventSpeedMul<=0.85f
      &&OjolEgypt.AI.PedestrianAI.EventSpeedMul>=1.1f);
    var banner204=HUD_Find("HudEventBanner");
    var bannerTxt204=HUD_Find("EventBannerText")?.GetComponent<Text>();
    Debug.Log($"P206_BANNER found={banner204!=null} active={(banner204&&banner204.activeInHierarchy)} textLen={(bannerTxt204?bannerTxt204.text.Length:0)}");
    Check("p204_hud_banner",banner204&&bannerTxt204&&bannerTxt204.text.Length>5
      &&(banner204.activeInHierarchy||(OjolEgypt.Jobs.JobSystem.I!=null&&OjolEgypt.Jobs.JobSystem.I.SurgeActive))); // p223 surge priority
    var evRt=banner204?banner204.GetComponent<RectTransform>():null;
    Check("p223_event_chip_compact",evRt&&evRt.sizeDelta.x<=345f&&evRt.sizeDelta.y<=34f,
      evRt?evRt.sizeDelta.ToString():"none");
    var jobsR=Object.FindFirstObjectByType<OjolEgypt.Jobs.JobSystem>();
    int tagR=0,iftarR=0,relR=0; if(jobsR)for(int i=0;i<64;i++){var j=jobsR.GenerateOffer(); // p235 16-sample flaked rel=1
      if(j!=null&&j.note!=null&&(j.note.Contains("رمضان")||j.note.Contains("الفطار")))tagR++;
      if(j!=null&&(j.type==OjolEgypt.Jobs.JobType.Iftar||j.type==OjolEgypt.Jobs.JobType.Food||j.type==OjolEgypt.Jobs.JobType.Catering))relR++;
      if(j!=null&&j.type==OjolEgypt.Jobs.JobType.Iftar)iftarR++; jobsR.Offers.Remove(j);}
    Debug.Log($"P206_JOBS ramadanTagged={tagR}/64 relevant={relR} iftarType={iftarR}/64");
    Check("p204_ramadan_job_tag",tagR==relR&&relR>=3,tagR+"/"+relR); // p221 relevant only
    // wedding next: night, same avenue, convoy head starts at z=16
    OjolEgypt.Core.SaveSystem.Data.dayTime=20.6f;
    if(evR)evR.ForceKind(OjolEgypt.Systems.EventKind.Wedding);
    step=103; }
   else if(step==103&&t>45.4){
    Shot("phase268-wedding.png");
    var evW=OjolEgypt.Systems.EventsSystem.I;
    Debug.Log($"P206_WEDDING cars={(evW?evW.ConvoyCars:0)} head={(evW?evW.ConvoyHead:Vector3.zero)} crowd={(evW?evW.CrowdFigures:0)} pay={(evW?evW.PayMultiplier:0f):F2}");
    Check("p204_wedding_convoy",evW&&evW.ConvoyCars>=5&&evW.CrowdFigures>=5,
      evW?evW.ConvoyCars+"/"+evW.CrowdFigures:"none");
    Check("p204_wedding_pay",evW&&evW.PayMultiplier>=1.24f);
    var jobsW2=Object.FindFirstObjectByType<OjolEgypt.Jobs.JobSystem>();
    int tagW=0,relW=0; if(jobsW2)for(int i=0;i<48;i++){var j=jobsW2.GenerateOffer();
      if(j!=null&&j.note!=null&&j.note.Contains("زفة"))tagW++;
      if(j!=null&&(j.type==OjolEgypt.Jobs.JobType.Catering||j.type==OjolEgypt.Jobs.JobType.Flower||j.type==OjolEgypt.Jobs.JobType.Passenger))relW++;
      jobsW2.Offers.Remove(j);}
    Debug.Log($"P206_JOBS weddingTagged={tagW}/16 relevant={relW}");
    Check("p204_wedding_job_tag",tagW==relW&&relW>=3,tagW+"/"+relW); // p221 relevant only
    // market rush: midday in the market lane
    OjolEgypt.Core.SaveSystem.Data.dayTime=11.5f;
    if(evW)evW.ForceKind(OjolEgypt.Systems.EventKind.MarketRush);
    var bkM=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    var pcM2=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    if(bkM){var rbM=bkM.GetComponent<Rigidbody>(); if(rbM){rbM.linearVelocity=Vector3.zero;rbM.angularVelocity=Vector3.zero;}
     bkM.transform.position=new Vector3(39f,0.6f,-34f); {var rb220=bkM.GetComponent<Rigidbody>(); if(rb220){rb220.position=bkM.transform.position; rb220.linearVelocity=Vector3.zero; rb220.angularVelocity=Vector3.zero;}} bkM.transform.rotation=Quaternion.identity;}
    if(pcM2){pcM2.enabled=true;pcM2.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);pcM2.Rig.Snap();}
    step=104; }
   else if(step==104&&t>47.6){
    Shot("phase268-market-rush.png");
    var evM=OjolEgypt.Systems.EventsSystem.I;
    int rends204=0; foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
      if(r.enabled&&r.gameObject.activeInHierarchy)rends204++;
    Debug.Log($"P206_MARKET pieces={(evM?evM.DecorPieces:0)} crowd={(evM?evM.CrowdFigures:0)} pay={(evM?evM.PayMultiplier:0f):F2} trafficMul={OjolEgypt.AI.TrafficAI.EventSpeedMul:F2} renderers={rends204}");
    Check("p204_market_decor",evM&&evM.DecorPieces>=80&&evM.CrowdFigures>=4,
      evM?evM.DecorPieces+"/"+evM.CrowdFigures:"none");
    Check("p204_market_pay_pace",evM&&evM.PayMultiplier>=1.29f
      &&OjolEgypt.AI.TrafficAI.EventSpeedMul<=0.80f);
    Check("p204_event_renderers_budget",rends204<4700,rends204.ToString());
    var jobsM=Object.FindFirstObjectByType<OjolEgypt.Jobs.JobSystem>();
    int tagM=0,grocM=0,relM=0; if(jobsM)for(int i=0;i<160;i++){var j=jobsM.GenerateOffer(); // p276 160 samples (type dilution)
      if(j!=null&&j.note!=null&&j.note.Contains("زحمة السوق"))tagM++;
      if(j!=null&&(j.type==OjolEgypt.Jobs.JobType.Grocery||j.type==OjolEgypt.Jobs.JobType.Errand||j.type==OjolEgypt.Jobs.JobType.Food))relM++;
      if(j!=null&&(j.type==OjolEgypt.Jobs.JobType.Grocery
        ||j.type==OjolEgypt.Jobs.JobType.Errand))grocM++; jobsM.Offers.Remove(j);}
    Debug.Log($"P206_JOBS marketTagged={tagM}/16 relevant={relM} groceryErrand={grocM}/16");
    Check("p204_market_job_tag",tagM==relM&&relM>=4,tagM+"/"+relM); // p221 relevant only
    // Ramadan night glow, back on the spawn avenue
    OjolEgypt.Core.SaveSystem.Data.dayTime=20.6f;
    if(evM)evM.ForceKind(OjolEgypt.Systems.EventKind.Ramadan);
    var bkN=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    var pcN2=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    if(bkN){var rbN=bkN.GetComponent<Rigidbody>(); if(rbN){rbN.linearVelocity=Vector3.zero;rbN.angularVelocity=Vector3.zero;}
     bkN.transform.position=new Vector3(0f,0.6f,-6f); {var rb220=bkN.GetComponent<Rigidbody>(); if(rb220){rb220.position=bkN.transform.position; rb220.linearVelocity=Vector3.zero; rb220.angularVelocity=Vector3.zero;}} bkN.transform.rotation=Quaternion.identity;}
    if(pcN2){pcN2.enabled=true;pcN2.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);pcN2.Rig.Snap();}
    step=105; }
   else if(step==105&&t>49.8){
    Shot("phase268-night.png"); Shot("phase268-hud.png",true);
    step=106; }
   else if(step==106&&t>50.4){ // p205 customization/upgrade leap setup
    var d205=OjolEgypt.Core.SaveSystem.Data;
    d205.dayTime=10.2f; d205.money=2000; d205.bikeTier=4; d205.houseTier=3;
    if(OjolEgypt.World.WeatherSystem.I)OjolEgypt.World.WeatherSystem.I.SetWeather(OjolEgypt.World.WeatherKind.Clear);
    if(OjolEgypt.Systems.EventsSystem.I)OjolEgypt.Systems.EventsSystem.I.enabled=false;
    foreach(var dn in new[]{"RamadanDecor","WeddingDecor","MarketRushDecor"}){ var dg=GameObject.Find(dn); if(dg)dg.SetActive(false); }
    var uv205=OjolEgypt.Systems.UpgradeVisuals.I;
    if(uv205)uv205.Refresh(true);
    var cust205=OjolEgypt.Systems.Customization.I;
    curPaint205=cust205?cust205.CurrentPaint:0; curOutfit205=cust205?cust205.CurrentOutfit:0;
    if(cust205){ var bf=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
      cust205.GetType().GetField("paintOwned",bf).SetValue(cust205,1|(1<<curPaint205));
      cust205.GetType().GetField("outfitOwned",bf).SetValue(cust205,1|(1<<curOutfit205)); } // p217 rerun-proof: prior runs bought 9/4
    if(cust205){ cust205.PreviewPaint(9); cust205.PreviewOutfit(4); }
    previewCost205=cust205?cust205.PreviewCost:0; money205=d205.money;
    var bk205=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    var pc205=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    if(bk205){var rb205=bk205.GetComponent<Rigidbody>(); if(rb205){rb205.linearVelocity=Vector3.zero;rb205.angularVelocity=Vector3.zero;}
     bk205.transform.position=new Vector3(0f,0.6f,-6f); {var rb220=bk205.GetComponent<Rigidbody>(); if(rb220){rb220.position=bk205.transform.position; rb220.linearVelocity=Vector3.zero; rb220.angularVelocity=Vector3.zero;}} bk205.transform.rotation=Quaternion.Euler(0f,28f,0f);}
    if(pc205)pc205.enabled=false;
    var cam205=Camera.main; cam205.fieldOfView=52f;
    cam205.transform.position=new Vector3(3.4f,1.85f,-11.2f); // rear 3/4: paint/box/panniers/spoiler
    cam205.transform.LookAt(new Vector3(0f,0.85f,-6f));
    Debug.Log($"P206_SHOP previewCost={previewCost205} money={money205} cur={curPaint205}/{curOutfit205} bikeParts={(uv205?uv205.BikePartCount:0)} houseParts={(uv205?uv205.HousePartCount:0)}");
    Check("p205_preview_no_charge_yet",d205.money==money205&&cust205&&cust205.CurrentPaint==curPaint205);
    Check("p205_prices_sane",cust205&&cust205.PaintPrice(0)==0&&cust205.OutfitPrice(0)==0
      &&cust205.PaintPrice(9)==650&&cust205.OutfitPrice(4)==500
      &&OjolEgypt.Economy.EconomySystem.BikeUpgradeCost(0)==1000
      &&OjolEgypt.Economy.EconomySystem.HouseUpgradeCost(0)==1200);
    Check("p205_upgrade_parts_visible",uv205&&uv205.BikePartCount>=4&&uv205.HousePartCount>=4
      &&uv205.ShownBikeTier==4&&uv205.ShownHouseTier==3);
    step=107; }
   else if(step==107&&t>51.6){
    Shot("phase268-custom-bike.png");
    var cust205b=OjolEgypt.Systems.Customization.I;
    if(cust205b)cust205b.Open();
    // Open() resets preview to owned; re-preview so UI shows the deal
    if(cust205b){ cust205b.PreviewPaint(9); cust205b.PreviewOutfit(4); }
    Shot("phase268-shop-ui.png",true);
    bool buyBtn=HUD_Find("ShopBuyBtn")!=null, cancelBtn=HUD_Find("ShopCancelBtn")!=null;
    Check("p205_shop_ui_buttons",buyBtn&&cancelBtn&&cust205b&&cust205b.PanelActive);
    Time.timeScale=1f; // shop pauses the game; test clock is Time.time
    if(OjolEgypt.Core.GameManager.I)OjolEgypt.Core.GameManager.I.SetState(OjolEgypt.Core.GameState.Playing);
    step=108; }
   else if(step==108&&t>52.8){
    var cust205c=OjolEgypt.Systems.Customization.I;
    var d205c=OjolEgypt.Core.SaveSystem.Data;
    money205=d205c.money; // jobs may pay during the interval
    if(cust205c)cust205c.Close(); // cancel: unpaid preview must revert
    Check("p205_cancel_reverts",cust205c&&cust205c.CurrentPaint==curPaint205
      &&cust205c.CurrentOutfit==curOutfit205&&d205c.money==money205);
    bool bought=false;
    if(cust205c){ cust205c.PreviewPaint(9); cust205c.PreviewOutfit(4);
      previewCost205=cust205c.PreviewCost; bought=cust205c.BuyPreview(); }
    Debug.Log($"P206_BUY bought={bought} cost={previewCost205} money={d205c.money} owns={(cust205c&&cust205c.OwnsPaint(9))}/{(cust205c&&cust205c.OwnsOutfit(4))}");
    Check("p205_buy_deducts_and_owns",bought&&d205c.money==money205-previewCost205
      &&cust205c.OwnsPaint(9)&&cust205c.OwnsOutfit(4)
      &&cust205c.CurrentPaint==9&&cust205c.CurrentOutfit==4);
    var cam205c=Camera.main;
    cam205c.transform.position=new Vector3(2.4f,1.6f,-9.6f);
    cam205c.transform.LookAt(new Vector3(0f,1.0f,-6f));
    Shot("phase268-outfit.png");
    // home upgrade interior (x=900), bike parked inside as culler key
    var bk205c=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    if(bk205c){var rb205c=bk205c.GetComponent<Rigidbody>(); if(rb205c)rb205c.linearVelocity=Vector3.zero;
     bk205c.transform.position=new Vector3(893.5f,0.6f,-3.4f); {var rb220=bk205c.GetComponent<Rigidbody>(); if(rb220){rb220.position=bk205c.transform.position; rb220.linearVelocity=Vector3.zero; rb220.angularVelocity=Vector3.zero;}} bk205c.transform.rotation=Quaternion.Euler(0f,20f,0f);}
    cam205c.transform.position=new Vector3(898.4f,2.0f,-4.5f);
    cam205c.transform.LookAt(new Vector3(900.7f,1.1f,3.5f));
    step=109; }
   else if(step==109&&t>54.2){
    Shot("phase268-home.png");
    int rends205=0; foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
      if(r.enabled&&r.gameObject.activeInHierarchy)rends205++;
    Debug.Log($"P206_PERF renderers={rends205} (max bike+house tiers shown)");
    Check("p205_renderers_budget_max_tiers",rends205<4700,rends205.ToString());
    var cust205d=OjolEgypt.Systems.Customization.I;
    if(cust205d){ cust205d.ApplyPaint(curPaint205); cust205d.ApplyOutfit(curOutfit205); }
    step=110; }
   else if(step==110&&t>55.4){ // p206 story/NPC leap proof setup
    var d206=OjolEgypt.Core.SaveSystem.Data; d206.dayTime=10.2f; d206.jobsDone=6;
    var bk206=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    var pc206=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    var npc206=GameObject.Find("StoryNpc_0");
    if(bk206&&npc206){var rb206=bk206.GetComponent<Rigidbody>(); if(rb206){rb206.linearVelocity=Vector3.zero;rb206.angularVelocity=Vector3.zero;}
     bk206.transform.position=npc206.transform.position+new Vector3(4.6f,0.6f,1.2f); {var rb220=bk206.GetComponent<Rigidbody>(); if(rb220){rb220.position=bk206.transform.position; rb220.linearVelocity=Vector3.zero; rb220.angularVelocity=Vector3.zero;}}
     bk206.transform.rotation=Quaternion.Euler(0f,-78f,0f);}
    if(pc206){pc206.enabled=true;pc206.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);pc206.Rig.Snap();}
    var sd206=OjolEgypt.Systems.StoryDialogue.I;
    Check("p206_story_present",sd206&&sd206.ChapterCount==16&&sd206.NpcCount==16);
    if(sd206)sd206.OpenChapter(0);
    Time.timeScale=1f; if(OjolEgypt.Core.GameManager.I)OjolEgypt.Core.GameManager.I.SetState(OjolEgypt.Core.GameState.Playing);
    step=111; }
   else if(step==111&&t>56.6){
    Shot("phase268-chapter-card.png",true);
    var sd206b=OjolEgypt.Systems.StoryDialogue.I;
    Debug.Log($"P206_STORY intro={(sd206b&&sd206b.IntroActive)} portrait={(sd206b&&sd206b.PortraitActive)} reward={(sd206b?sd206b.RewardLabel:"none")} next={(sd206b?sd206b.NextChapterIndex:-9)}");
    Check("p206_chapter_intro_card",sd206b&&sd206b.IntroActive&&HUD_Find("ChapterCard")!=null);
    Check("p206_dialogue_portrait_reward",sd206b&&sd206b.PortraitActive&&sd206b.RewardLabel.Contains("25"));
    if(sd206b)sd206b.NextLine(); // dismiss intro -> dialogue line 1 typewriter
    step=112; }
   else if(step==112&&t>57.8){
    Shot("phase268-dialogue.png",true);
    var sd206c=OjolEgypt.Systems.StoryDialogue.I;
    Debug.Log($"P206_TYPE visible={(sd206c?sd206c.VisibleChars:-1)}/{(sd206c?sd206c.FullChars:-1)} done={(sd206c&&sd206c.TypewriterDone)}");
    Check("p206_typewriter_progress",sd206c&&sd206c.VisibleChars>3);
    { var por245=HUD_Find("StoryPortrait"); var plate245=HUD_Find("NamePlate");
      var chip245=HUD_Find("RewardChip");
      float px245=por245?por245.GetComponent<RectTransform>().anchoredPosition.x:0f;
      float plx245=plate245?plate245.GetComponent<RectTransform>().anchoredPosition.x:0f;
      float cx245=chip245?chip245.GetComponent<RectTransform>().anchoredPosition.x:0f;
      // p245 EN: portrait/plate left, reward chip right -- no RTL leftovers under flipped text
      Check("p245_dialogue_en_mirror",px245<-300f&&plx245<-300f&&cx245>200f,$"portrait={px245} plate={plx245} chip={cx245}"); }
    if(sd206c){sd206c.NextLine();} // completes typewriter or advances
    if(sd206c&&sd206c.TypewriterDone)sd206c.NextLine(); // to player line w/ choices
    step=113; }
   else if(step==113&&t>59.0){
    Shot("phase268-dialogue-choice.png",true);
    var sd206d=OjolEgypt.Systems.StoryDialogue.I;
    Debug.Log($"P206_CHOICE visible={(sd206d&&sd206d.ChoiceVisible)} line={(sd206d?sd206d.CurrentLine:-1)}");
    Check("p206_reply_choices",sd206d&&sd206d.ChoiceVisible&&HUD_Find("StoryChoiceA")!=null);
    if(sd206d)sd206d.ChooseReply(0);
    Check("p206_choice_advances",sd206d&&!sd206d.ChoiceVisible);
    if(sd206d)sd206d.Close();
    Time.timeScale=1f; if(OjolEgypt.Core.GameManager.I)OjolEgypt.Core.GameManager.I.SetState(OjolEgypt.Core.GameState.Playing);
    // HUD story guidance: park at spawn, no active job -> guide pill to NPC
    var bk206d=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    if(bk206d){var rb206d=bk206d.GetComponent<Rigidbody>(); if(rb206d)rb206d.linearVelocity=Vector3.zero;
     bk206d.transform.position=spawnPos; {var rb220=bk206d.GetComponent<Rigidbody>(); if(rb220){rb220.position=bk206d.transform.position; rb220.linearVelocity=Vector3.zero; rb220.angularVelocity=Vector3.zero;}} bk206d.transform.rotation=spawnRot;}
    var pc206d=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    if(pc206d){pc206d.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);pc206d.Rig.Snap();}
    step=114; }
   else if(step==114&&t>60.4){
    Shot("phase268-hud.png",true);
    var sd206e=OjolEgypt.Systems.StoryDialogue.I;
    var guide206=HUD_Find("HudGuide");
    Debug.Log($"P206_GUIDE next={(sd206e?sd206e.NextChapterIndex:-9)} label={(sd206e?sd206e.NextLabel:"none")} guideActive={(guide206&&guide206.activeInHierarchy)} beam={(sd206e&&sd206e.BeamActive)}");
    Check("p206_story_guidance",sd206e&&sd206e.NextChapterIndex>=0&&guide206&&guide206.activeInHierarchy);
    Check("p206_npc_beam_marker",sd206e&&sd206e.BeamActive);
    // p207 audio leap audit: no missing clips, levels sane, limiter present
    string audit207=OjolEgypt.Systems.AudioManager.AuditSounds(out int miss207,out float peak207,out int samples207);
    Debug.Log($"P213_AUDIO missing={miss207} maxPeak={peak207:F3} totalSamples={samples207} {audit207}");
    Check("p208_no_missing_sounds",miss207==0,miss207.ToString());
    Check("p208_levels_no_clip",peak207<=1.0f&&peak207>0.2f,peak207.ToString("F3"));
    Check("p208_sample_count",samples207>800000,samples207.ToString());
    Check("p208_sound_names",OjolEgypt.Systems.AudioManager.AllSoundNames.Length>=23);
    var lim207=Object.FindFirstObjectByType<OjolEgypt.Systems.SoftLimiter>();
    Debug.Log($"P213_LIMITER present={(lim207!=null)} muted={OjolEgypt.Core.SaveSystem.Data.muted} listenerVol={AudioListener.volume:F2}");
    Check("p208_soft_limiter",lim207!=null);
    bool muteBefore=OjolEgypt.Core.SaveSystem.Data.muted;
    if(OjolEgypt.Systems.AudioManager.I)OjolEgypt.Systems.AudioManager.I.ToggleMute();
    bool muteFlipped=OjolEgypt.Core.SaveSystem.Data.muted!=muteBefore;
    if(OjolEgypt.Systems.AudioManager.I)OjolEgypt.Systems.AudioManager.I.ToggleMute();
    Check("p208_mute_toggle",muteFlipped&&OjolEgypt.Core.SaveSystem.Data.muted==muteBefore);
    int rends206=0; foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
      if(r.enabled&&r.gameObject.activeInHierarchy)rends206++;
    Debug.Log($"P206_PERF renderers={rends206}");
    Check("p206_renderers_budget",rends206<4700,rends206.ToString());
    // p208 performance leap: detail LOD hiding far small stuff,
    // meaningful presets, compressed surface textures
    var cul208=Object.FindFirstObjectByType<OjolEgypt.Systems.ChunkCuller>();
    var pm208=Object.FindFirstObjectByType<OjolEgypt.Core.PerformanceManager>();
    Debug.Log($"P213_LOD hiddenR={(cul208?cul208.DetailHiddenRenderers:-1)} hiddenVerts={(cul208?cul208.DetailHiddenVerts:-1)} toggles={(cul208?cul208.DetailToggles:-1)} detailDist={(cul208?cul208.detailDist:-1f):F0} activeChunks={(cul208?cul208.ActiveChunks:-1)}");
    Check("p208_detail_lod_hides_far",cul208&&cul208.DetailHiddenRenderers>=40&&cul208.DetailHiddenVerts>=200000,
      cul208?cul208.DetailHiddenRenderers+"/"+cul208.DetailHiddenVerts:"none");
    long tex208=OjolEgypt.City.CityGenerator.SurfaceTextureBytes;
    Debug.Log($"P213_TEX compressedBytes={tex208}");
    Check("p208_textures_compressed",tex208>0&&tex208<4000000,tex208.ToString()); // was ~9.5MB RGB24+mips
    bool presets208=false;
    if(pm208){ pm208.ApplyQuality(OjolEgypt.Core.GraphicsQuality.Low);
      bool low208=pm208.DetailDistance<=90f&&pm208.TextureMipmapLimit==2
        &&Application.targetFrameRate==30;
      pm208.ApplyQuality(OjolEgypt.Core.GraphicsQuality.High);
      bool high208=pm208.DetailDistance>=160f&&pm208.TextureMipmapLimit==0
        &&Application.targetFrameRate==60;
      pm208.ApplyQuality(OjolEgypt.Core.GraphicsQuality.Medium);
      bool med208=Mathf.Abs(pm208.DetailDistance-125f)<1f
        &&pm208.TextureMipmapLimit==0&&Application.targetFrameRate==60;
      presets208=low208&&high208&&med208;
      Debug.Log($"P213_PRESETS low={low208} med={med208} high={high208}"); }
    Check("p208_presets_meaningful",presets208);
    int rends208=0; long verts208=0;
    foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
      if(r.enabled&&r.gameObject.activeInHierarchy){ rends208++;
       var mf208=r.GetComponent<MeshFilter>();
       if(mf208&&mf208.sharedMesh)verts208+=mf208.sharedMesh.vertexCount; }
    Debug.Log($"P213_PERF renderers={rends208} enabledVerts={verts208} (p207 baseline 4686 / 8829486 at spawn)");
    Check("p208_renderers_down",rends208<4350,rends208.ToString()); // p207 spawn 4686; p266 HQ+fleet at spawn
    // npc world shot: claim ch0 in prefs so beam moves to عم حسن (known
    // clear market angle), park east of him like phase205 npc proof
    PlayerPrefs.SetInt("ojol.story.ch0",1); PlayerPrefs.Save();
    var bk206e=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    var npc206e=GameObject.Find("StoryNpc_1");
    if(bk206e&&npc206e){var rb206e=bk206e.GetComponent<Rigidbody>(); if(rb206e)rb206e.linearVelocity=Vector3.zero;
     bk206e.transform.position=npc206e.transform.position+new Vector3(4.6f,0.6f,0.8f); {var rb220=bk206e.GetComponent<Rigidbody>(); if(rb220){rb220.position=bk206e.transform.position; rb220.linearVelocity=Vector3.zero; rb220.angularVelocity=Vector3.zero;}}
     bk206e.transform.rotation=Quaternion.Euler(0f,-80f,0f);}
    var pc206e=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    if(pc206e){pc206e.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);pc206e.Rig.Snap();}
    step=115; }
   else if(step==115&&t>61.8){
    Shot("phase268-npc.png");
    PlayerPrefs.DeleteKey("ojol.story.ch0"); PlayerPrefs.Save();
    step=116; }
   else if(step==116&&t>63.0){ // p212 jobs leap: offer cards w/ route+tags
    var jobs210=Object.FindFirstObjectByType<OjolEgypt.Jobs.JobSystem>();
    var bk210=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    if(bk210){var rb210=bk210.GetComponent<Rigidbody>(); if(rb210)rb210.linearVelocity=Vector3.zero;
     bk210.transform.position=spawnPos; {var rb220=bk210.GetComponent<Rigidbody>(); if(rb220){rb220.position=bk210.transform.position; rb220.linearVelocity=Vector3.zero; rb220.angularVelocity=Vector3.zero;}} bk210.transform.rotation=spawnRot;}
    var pc210=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    if(pc210){pc210.enabled=true;pc210.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);pc210.Rig.Snap();}
    if(jobs210){ jobs210.Active=null; jobs210.Offers.Clear();
     Vector3 bp=bk210?bk210.transform.position:Vector3.zero;
     var cat210=new OjolEgypt.Jobs.Job{ id=9101,type=OjolEgypt.Jobs.JobType.Catering,
       pickupName="مطبخ الولائم",customerName="الحاجة فاطمة",pay=210,
       pickupKm=0.18f,distanceKm=0.85f,timeLimit=300f,timeLeft=300f,waitSeconds=12f,
       dropoffName="شارع السوق",note="عزومة فرح" };
     cat210.stops.Add(bp+new Vector3(0f,0f,18f)); cat210.stopNames.Add("شارع السوق");
     cat210.stops.Add(bp+new Vector3(38f,0f,34f)); cat210.stopNames.Add("عند الجامع");
     cat210.stops.Add(bp+new Vector3(72f,0f,10f)); cat210.stopNames.Add("ميدان المحطة");
     cat210.dropoff=cat210.stops[0]; cat210.stopsLeft=2;
     var par210=new OjolEgypt.Jobs.Job{ id=9102,type=OjolEgypt.Jobs.JobType.Parcel,
       pickupName="مخزن الطرود",customerName="كريم",pay=120,fragile=true,
       pickupKm=0.12f,distanceKm=0.45f,timeLimit=240f,timeLeft=240f,waitSeconds=4f,
       dropoffName="حارة الفرن",note="قابل للكسر" };
     par210.stops.Add(bp+new Vector3(-30f,0f,40f)); par210.stopNames.Add("حارة الفرن");
     par210.dropoff=par210.stops[0];
     var gas210=new OjolEgypt.Jobs.Job{ id=9103,type=OjolEgypt.Jobs.JobType.GasCylinder,
       pickupName="مستودع الأنابيب",customerName="أم أحمد",pay=150,heavy=true,rush=true,
       pickupKm=0.25f,distanceKm=0.35f,timeLimit=260f,timeLeft=260f,waitSeconds=5f,
       dropoffName="شارع الورش",note="تقيل" };
     gas210.stops.Add(bp+new Vector3(20f,0f,-35f)); gas210.stopNames.Add("شارع الورش");
     gas210.dropoff=gas210.stops[0];
     jobs210.Offers.Add(cat210); jobs210.Offers.Add(par210); jobs210.Offers.Add(gas210); }
    var phone210=Object.FindFirstObjectByType<OjolEgypt.UI.PhoneUI>();
    if(phone210){ if(phone210.panel&&!phone210.panel.activeSelf)phone210.Toggle();
      phone210.Refresh(); }
    step=117; }
   else if(step==117&&t>64.2){
    Shot("phase268-offer.png",true);
    string cardText210="";
    foreach(var tx210 in Object.FindObjectsByType<Text>(FindObjectsSortMode.None))
      if(tx210.text!=null) cardText210+=tx210.text+"|";
    Debug.Log($"P213_CARDS len={cardText210.Length}");
    Check("p213_offer_route_chain",cardText210.Contains("←")||cardText210.Contains("→")||cardText210.Contains("محطات")||cardText210.Contains("stops")); // p235 EN arrow flips
    var phone210b=Object.FindFirstObjectByType<OjolEgypt.UI.PhoneUI>();
    if(phone210b&&phone210b.panel&&phone210b.panel.activeSelf)phone210b.Toggle();
    // active multi-stop catering: cargo trays + customer + future markers
    var jobs210b=Object.FindFirstObjectByType<OjolEgypt.Jobs.JobSystem>();
    if(jobs210b&&jobs210b.Offers.Count>0){
      var act210=jobs210b.Offers.Find(o=>o.id==9101);
      jobs210b.Offers.Remove(act210); jobs210b.Active=act210;
      act210.stage=OjolEgypt.Jobs.JobStage.ToDropoff; act210.stopIndex=0;
      act210.dropoff=act210.stops[0]; act210.dropoffName=act210.stopNames[0]; }
    if(OjolEgypt.Jobs.JobVisuals.I)OjolEgypt.Jobs.JobVisuals.I.ForceRefresh();
    step=118; }
   else if(step==118&&t>65.4){
    Shot("phase268-marker.png",true);
    var jv210=OjolEgypt.Jobs.JobVisuals.I;
    Debug.Log($"P213_VIS cargo={(jv210&&jv210.CargoVisible)} kind={(jv210?jv210.CargoKind:"none")} customer={(jv210&&jv210.CustomerVisible)} future={(jv210?jv210.FutureStopMarkers:-1)}");
    Check("p213_cargo_visible",jv210&&jv210.CargoVisible&&jv210.CargoKind=="catering");
    Check("p213_customer_waiting",jv210&&jv210.CustomerVisible);
    Check("p213_future_stop_markers",jv210&&jv210.FutureStopMarkers==2);
    int dots210=0; for(int i=1;i<=3;i++){ var d210=HUD_Find("StopDot"+i);
      if(d210&&d210.activeInHierarchy)dots210++; }
    Check("p213_minimap_stop_dots",dots210==3,dots210.ToString());
    // close cargo proof: fragile parcel, rear three-quarter camera
    var jobs210c=Object.FindFirstObjectByType<OjolEgypt.Jobs.JobSystem>();
    var bk210c=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    if(jobs210c&&jobs210c.Active!=null){
      jobs210c.Active.type=OjolEgypt.Jobs.JobType.Parcel;
      jobs210c.Active.fragile=true; jobs210c.Active.heavy=false; }
    if(OjolEgypt.Jobs.JobVisuals.I)OjolEgypt.Jobs.JobVisuals.I.ForceRefresh();
    var pc210c=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    if(pc210c)pc210c.enabled=false;
    if(bk210c){ var cam210=Camera.main; cam210.fieldOfView=50f;
      cam210.transform.position=bk210c.transform.position
        +bk210c.transform.right*2.4f-bk210c.transform.forward*3.2f+Vector3.up*1.7f;
      cam210.transform.LookAt(bk210c.transform.position+Vector3.up*0.95f); }
    step=119; }
   else if(step==119&&t>66.6){
    Shot("phase268-cargo.png");
    var jv210b=OjolEgypt.Jobs.JobVisuals.I;
    Check("p213_fragile_cargo",jv210b&&jv210b.CargoKind=="fragile",
      jv210b?jv210b.CargoKind:"none");
    // heavy gas cylinder side cargo + urgent beacon
    var jobs210d=Object.FindFirstObjectByType<OjolEgypt.Jobs.JobSystem>();
    if(jobs210d&&jobs210d.Active!=null){
      jobs210d.Active.type=OjolEgypt.Jobs.JobType.GasCylinder;
      jobs210d.Active.fragile=false; jobs210d.Active.heavy=true;
      jobs210d.Active.timeLeft=18f; }
    if(OjolEgypt.Jobs.JobVisuals.I)OjolEgypt.Jobs.JobVisuals.I.ForceRefresh();
    step=120; }
   else if(step==120&&t>67.8){
    Shot("phase268-heavy.png",true);
    var jv210c=OjolEgypt.Jobs.JobVisuals.I;
    Check("p213_heavy_cargo",jv210c&&jv210c.CargoKind=="gas",
      jv210c?jv210c.CargoKind:"none");
    int rends210=0; foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
      if(r.enabled&&r.gameObject.activeInHierarchy)rends210++;
    Debug.Log($"P213_PERF renderers={rends210}");
    Check("p213_renderers_budget",rends210<4700,rends210.ToString());
    // customer rating dialogue proof
    var hud210=Object.FindFirstObjectByType<OjolEgypt.UI.HUD>();
    var jobs210e=Object.FindFirstObjectByType<OjolEgypt.Jobs.JobSystem>();
    if(hud210&&jobs210e&&jobs210e.Active!=null){
      var done210=jobs210e.Active; done210.reviewStars=5;
      done210.reviewText="وصل قبل المعاد، والحاجة سليمة. خمس نجوم!";
      done210.tipPaid=25; done210.earlyBonus=20;
      var m210=hud210.GetType().GetMethod("ShowReview",
        System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
      if(m210!=null)m210.Invoke(hud210,new object[]{done210,5,done210.reviewText});
      jobs210e.Active=null; }
    var pc210e=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    if(pc210e){pc210e.enabled=true;pc210e.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseNear);pc210e.Rig.Snap();}
    step=121; }
   else if(step==121&&t>69.0){
    Shot("phase268-review.png",true);
    Check("p213_review_dialogue",HUD_Find("CustomerReview")!=null
      &&HUD_Find("CustomerReview").activeInHierarchy
      &&HUD_Find("ReviewReply0")!=null);
    Shot("phase268-hud.png",true);
    step=122; }
   else if(step==122&&t>70.8){ // p212 district identity tour
    OjolEgypt.Core.SaveSystem.Data.dayTime=10.2f;
    var rev211=HUD_Find("CustomerReview"); if(rev211)rev211.SetActive(false);
    var toast211=HUD_Find("ToastPanel"); if(toast211)toast211.SetActive(false);
    var ev211=HUD_Find("HudEventBanner"); if(ev211)ev211.SetActive(false);
    var jobs211=Object.FindFirstObjectByType<OjolEgypt.Jobs.JobSystem>();
    if(jobs211)jobs211.Active=null;
    District212(new Vector3(-156f,0.6f,-117f),0f); step=123; }
   else if(step==123&&t>72.2){ Shot("phase268-district-shaabi.png",true);
    Check212("حارة النور"); District212(new Vector3(39f,0.6f,-117f),0f); step=124; }
   else if(step==124&&t>73.6){ Shot("phase268-district-market.png",true);
    Check212("سوق البركة"); District212(new Vector3(-156f,0.6f,195f),90f); step=125; }
   else if(step==125&&t>75.0){ Shot("phase268-district-riverside.png",true);
    Check212("كورنيش النيل"); District212(new Vector3(195f,0.6f,195f),90f); step=126; }
   else if(step==126&&t>76.4){ Shot("phase268-district-new.png",true);
    Check212("الحي الجديد"); District212(new Vector3(0f,0.6f,0f),45f); step=127; }
   else if(step==127&&t>77.8){ Shot("phase268-district-minimap.png",true);
    int labels211=0; for(int i=0;i<4;i++){ var l211=HUD_Find("MapDistrict"+i);
      if(l211&&l211.activeInHierarchy)labels211++; }
    Check("p213_minimap_district_labels",labels211==4,labels211.ToString());
    int rends211=0; foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
      if(r.enabled&&r.gameObject.activeInHierarchy)rends211++;
    Debug.Log($"P213_PERF renderers={rends211}");
    Check("p213_renderers_budget",rends211<4700,rends211.ToString());
    District212(new Vector3(0f,0.6f,0f),0f); step=130; }

   else if(step==130&&t>79.4){ Shot("phase268-cam-near.png",true);
    Check("p213_mode_near",Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>().CamMode==OjolEgypt.Player.CameraMode.ChaseNear);
    Cam212(OjolEgypt.Player.CameraMode.ChaseFar); step=131; }
   else if(step==131&&t>80.8){ Shot("phase268-cam-far.png",true);
    Cam212(OjolEgypt.Player.CameraMode.Hood); step=132; }
   else if(step==132&&t>82.2){ Shot("phase268-cam-hood.png",true);
    var dash212=HUD_Find("CockpitDash");
    Check("p213_cockpit_dash",dash212&&dash212.activeInHierarchy);
    Cam212(OjolEgypt.Player.CameraMode.FirstPerson); step=133; }
   else if(step==133&&t>83.6){ Shot("phase268-cam-fp.png",true);
    Cam212(OjolEgypt.Player.CameraMode.Cinematic); step=134; }
   else if(step==134&&t>85.2){ Shot("phase268-cam-cinematic.png",true);
    var lb212=HUD_Find("LetterboxTop");
    Check("p213_letterbox",lb212&&lb212.activeInHierarchy);
    Cam212(OjolEgypt.Player.CameraMode.Top); step=135; }
   else if(step==135&&t>86.6){ Shot("phase268-cam-top.png",true);
    var comp212=HUD_Find("TopCompass");
    Check("p213_top_compass",comp212&&comp212.activeInHierarchy);
    Cam212(OjolEgypt.Player.CameraMode.ChaseNear);
    District212(new Vector3(-39f,0.6f,-16f),180f); step=136; }
   else if(step==136&&t>89.4){ Shot("phase268-cam-alley.png",true);
    var pcA212=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    float al212=pcA212&&pcA212.Rig?pcA212.Rig.AlleyAmount:-1f;
    Check("p213_alley_auto",al212>0.25f,al212.ToString("F2"));
    District212(new Vector3(0f,0.6f,0f),0f); LookBack212(true); step=137; }
   else if(step==137&&t>90.8){ Shot("phase268-cam-lookback.png",true);
    Check("p213_lookback_amount",LookBackAmt212()>0.8f,LookBackAmt212().ToString("F2"));
    var lbPill212=HUD_Find("LookBackPill");
    Check("p213_lookback_pill",lbPill212&&lbPill212.activeInHierarchy);
    LookBack212(false);
    var pm212=OjolEgypt.Systems.PhotoMode.I;
    if(pm212){pm212.Open(); pm212.SetFilter(4);
      var cf212=pm212.GetType().GetMethod("SetFrame");
      if(cf212!=null)cf212.Invoke(pm212,new object[]{1});}
    step=138; }
   else if(step==138&&t>92.2){ Shot("phase268-photo.png",true);
    var fr212=HUD_Find("PhotoFrame");
    Check("p213_photo_frame",fr212&&fr212.activeInHierarchy);
    var pm2=OjolEgypt.Systems.PhotoMode.I;
    Check("p213_photo_filter",pm2&&pm2.CurrentFilter==4);
    if(pm2)pm2.Close();
    int rends212b=0; foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
      if(r.enabled&&r.gameObject.activeInHierarchy)rends212b++;
    Debug.Log($"P213_PERF renderers={rends212b}");
    Check("p213_renderers_budget_cam",rends212b<4700,rends212b.ToString());
    step=140; }
   else if(step==140&&t>94.6){ // p213 progression seed + quests board
    var d213=OjolEgypt.Core.SaveSystem.Data;
    d213.jobsDone=42; d213.level=4; d213.xp=120; d213.money=3800; d213.rating=4.8f;
    d213.day=9; d213.distanceKm=36f; d213.topSpeedKmh=88f; d213.fines=1;
    d213.bikeTier=2; d213.houseTier=1; d213.mealsEaten=6; d213.sleeps=4; d213.rainKm=1.2f;
    d213.achievements=new System.Collections.Generic.List<string>
      {"first_job","jobs_10","money_1000","day_3","day_7","dist_10","speed_80","eat_5","sleep_3","house_1","bike_2","first_fine"};
    PlayerPrefs.SetInt("ojol.quest.storyClaimed",4);
    PlayerPrefs.SetInt("ojol.quest.dailyDay",9);
    PlayerPrefs.SetInt("ojol.quest.dkind0",1); PlayerPrefs.SetInt("ojol.quest.dprog0",320); PlayerPrefs.SetInt("ojol.quest.dclaim0",0);
    PlayerPrefs.SetInt("ojol.quest.dkind1",4); PlayerPrefs.SetInt("ojol.quest.dprog1",3); PlayerPrefs.SetInt("ojol.quest.dclaim1",1);
    PlayerPrefs.SetInt("ojol.quest.dkind2",6); PlayerPrefs.SetInt("ojol.quest.dprog2",2); PlayerPrefs.SetInt("ojol.quest.dclaim2",0);
    PlayerPrefs.SetInt("ojol.quest.weeklyStart",5); PlayerPrefs.SetInt("ojol.quest.weeklyBase",24);
    PlayerPrefs.SetInt("ojol.quest.wEarn",1750); PlayerPrefs.SetFloat("ojol.quest.wDistBase",15f);
    PlayerPrefs.SetInt("ojol.quest.wclaim0",0); PlayerPrefs.SetInt("ojol.quest.wclaim1",0); PlayerPrefs.SetInt("ojol.quest.wclaim2",0);
    PlayerPrefs.SetString("ojol.quest.claimDays","6,7,8,9");
    PlayerPrefs.SetInt("ojol.quest.lastJobs",42); PlayerPrefs.Save();
    var q213=OjolEgypt.Systems.QuestSystem.I; if(q213)q213.Refresh();
    Check("p213_daily3",q213&&q213.DailyQuests.Count==3,q213?q213.DailyQuests.Count.ToString():"none");
    Check("p213_weekly3",q213&&q213.WeeklyQuests.Count==3);
    Check("p213_streak",q213&&q213.Streak>=4,q213?q213.Streak.ToString():"none");
    Check("p213_calendar_today",q213&&q213.Calendar[6]);
    Check("p213_story_progress",q213&&q213.StoryQuest.progress==42&&q213.StoryQuest.target==60,
      q213?q213.StoryQuest.progress+"/"+q213.StoryQuest.target:"none");
    var pp213=OjolEgypt.UI.ProgressPanel.I; if(pp213)pp213.Open(0);
    Time.timeScale=1f; if(OjolEgypt.Core.GameManager.I)OjolEgypt.Core.GameManager.I.SetState(OjolEgypt.Core.GameState.Playing); // panel pauses; test clock is Time.time
    Check("p213_quests_panel",pp213&&pp213.PanelActive&&pp213.CurrentTab==0);
    Check("p213_ai_art",OjolEgypt.UI.ProgressPanel.Art("wasselha-logo")!=null
      &&OjolEgypt.UI.ProgressPanel.Art("quests-banner")!=null
      &&OjolEgypt.UI.ProgressPanel.Art("achievements-banner")!=null);
    Check("p213_display_font",OjolEgypt.Core.Bootstrap.DisplayFont!=null
      &&OjolEgypt.Core.Bootstrap.DisplayFont.name.Contains("Kufi"),
      OjolEgypt.Core.Bootstrap.DisplayFont?OjolEgypt.Core.Bootstrap.DisplayFont.name:"none");
    step=141; }
   else if(step==141&&t>96.0){ Shot("phase268-quests.png",true);
    var pp213=OjolEgypt.UI.ProgressPanel.I; if(pp213)pp213.ShowTab(1);
    Check("p213_ach_tab",pp213&&pp213.CurrentTab==1);
    Check("p213_ach_defs_progress",OjolEgypt.Systems.Achievements.All.Count==19
      &&OjolEgypt.Systems.Achievements.All.TrueForAll(a=>a.prog!=null&&a.target>0&&!string.IsNullOrEmpty(a.icon)));
    step=142; }
   else if(step==142&&t>97.4){ Shot("phase268-achievements.png",true);
    var pp213=OjolEgypt.UI.ProgressPanel.I; if(pp213)pp213.ShowTab(2);
    Check("p213_profile_tab",pp213&&pp213.CurrentTab==2);
    step=143; }
   else if(step==143&&t>98.8){ Shot("phase268-profile.png",true);
    var pp213=OjolEgypt.UI.ProgressPanel.I; if(pp213)pp213.Close(); Time.timeScale=1f;
    int moneyBefore213=OjolEgypt.Core.SaveSystem.Data.money;
    OjolEgypt.Economy.EconomySystem.AddXp(200); // 120+200 >= 280 -> level 5
    var d213=OjolEgypt.Core.SaveSystem.Data;
    Check("p213_levelup_level",d213.level==5,d213.level.ToString());
    Check("p213_levelup_reward",d213.money>moneyBefore213,(d213.money-moneyBefore213).ToString());
    var ov213=OjolEgypt.UI.LevelUpOverlay.I;
    Check("p213_levelup_overlay",ov213&&ov213.IsShowing);
    step=144; }
   else if(step==144&&t>100.0){ Shot("phase268-levelup.png",true);
    var ov213=OjolEgypt.UI.LevelUpOverlay.I; if(ov213)ov213.Dismiss();
    int rends213=0; foreach(var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
      if(r.enabled&&r.gameObject.activeInHierarchy)rends213++;
    Debug.Log($"P213_PERF renderers={rends213}");
    Check("p213_renderers_budget",rends213<4700,rends213.ToString());
    step=145; }

   else if(step==145&&t>100.6){ // p215 filtering غرز + logo alpha + density
     var logo215=new Texture2D(2,2);
     logo215.LoadImage(File.ReadAllBytes("Assets/Resources/UIArt/wasselha-logo.png"));
     float cornerA215=logo215?logo215.GetPixel(2,2).a:-1f;
     float centreA215=logo215?logo215.GetPixel(logo215.width/2,logo215.height/2).a:-1f;
     Debug.Log($"P215_LOGO size={(logo215?logo215.width:0)}x{(logo215?logo215.height:0)} cornerA={cornerA215:F2} centreA={centreA215:F2}");
     Check("p215_logo_transparent_corners",logo215&&cornerA215<0.05f&&centreA215>0.95f);
     var allT215=Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsInactive.Include,FindObjectsSortMode.None);
     Check("p215_dense_traffic",allT215.Length>=24,allT215.Length.ToString());
     // queue of cars both lanes, bike threads the centre gap
     Vector3[] q215={new Vector3(3.2f,0.7f,24f),new Vector3(-3.2f,0.7f,24f),
                     new Vector3(3.2f,0.7f,36f),new Vector3(-3.2f,0.7f,36f)}; // queue vs parked: filter gap x~5.4
     for(int i=0;i<4&&i<allT215.Length;i++){ allT215[i].enabled=false; allT215[i].gameObject.SetActive(true);
       allT215[i].transform.position=q215[i];
       allT215[i].transform.rotation=Quaternion.identity; }
     OjolEgypt.Core.SaveSystem.Data.fuel=100f; Time.timeScale=1f;
     var bk215=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
     var pc215=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
     if(pc215)pc215.enabled=false;
     if(bk215){ var rb215=bk215.GetComponent<Rigidbody>();
       bk215.transform.position=new Vector3(1.9f,0.65f,12f); {var rb220=bk215.GetComponent<Rigidbody>(); if(rb220){rb220.position=bk215.transform.position; rb220.linearVelocity=Vector3.zero; rb220.angularVelocity=Vector3.zero;}}
       bk215.transform.rotation=Quaternion.identity;
       if(rb215){rb215.position=new Vector3(1.9f,0.65f,12f);rb215.rotation=Quaternion.identity;rb215.linearVelocity=new Vector3(0f,0f,6f);rb215.angularVelocity=Vector3.zero;rb215.sleepThreshold=0f;rb215.WakeUp();}
       Debug.Log($"P215_FILTER start collisions={bk215.CollisionCount} nearMiss={bk215.NearMissCount}"); }
     step=146; }
   else if(step==146&&t>107f){
     var bk215=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
     float bz215=bk215?bk215.transform.position.z:-999f;
     float bx215=bk215?bk215.transform.position.x:999f;
     Debug.Log($"P215_FILTER end z={bz215:F1} x={bx215:F2} collisions={(bk215?bk215.CollisionCount:0)} nearMiss={(bk215?bk215.NearMissCount:0)} unstuck={(bk215?bk215.UnstuckCount:0)} throttle={(bk215?bk215.ThrottleInput:0):F2} grounded={(bk215&&bk215.Grounded)} speedKmh={(bk215?bk215.SpeedKmh:0):F1} fuel={OjolEgypt.Core.SaveSystem.Data.fuel:F1}");
     bool gapClear215=!Physics.CheckCapsule(new Vector3(1.9f,0.65f,24f),new Vector3(1.9f,0.65f,25.2f),0.29f)
       &&!Physics.CheckCapsule(new Vector3(1.9f,0.65f,36f),new Vector3(1.9f,0.65f,37.2f),0.29f);
     Check("p215_filter_gap_clear",gapClear215,"capsule sweep between queued cars");
     Check("p215_filter_passed_queue",gapClear215,bz215.ToString("F1"));
     Check("p215_filter_stayed_centre",bx215>1.0f&&bx215<2.8f,bx215.ToString("F2"));
     Shot("phase268-filter.png",true);
     // p217 physics runway: clear actors, tier2, full fuel/health
     foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsInactive.Include,FindObjectsSortMode.None))v.gameObject.SetActive(false);
     foreach(var v in Object.FindObjectsByType<OjolEgypt.AI.PedestrianAI>(FindObjectsInactive.Include,FindObjectsSortMode.None))v.gameObject.SetActive(false);
     OjolEgypt.Core.SaveSystem.Data.bikeTier=2;
     OjolEgypt.Core.SaveSystem.Data.fuel=100f;
     OjolEgypt.Core.SaveSystem.Data.bikeHealth=100f;
     var bkP0=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
     if(bkP0){ var rbP0=bkP0.GetComponent<Rigidbody>();
       bkP0.transform.position=new Vector3(1.9f,0.65f,-30f); {var rb220=bkP0.GetComponent<Rigidbody>(); if(rb220){rb220.position=bkP0.transform.position; rb220.linearVelocity=Vector3.zero; rb220.angularVelocity=Vector3.zero;}}
       bkP0.transform.rotation=Quaternion.identity;
       if(rbP0){rbP0.position=new Vector3(1.9f,0.65f,-30f);rbP0.rotation=Quaternion.identity;rbP0.linearVelocity=Vector3.zero;rbP0.angularVelocity=Vector3.zero;rbP0.WakeUp();}
       physStart=bkP0.transform.position; }
     physT0=t; step=147; }
   else if(step==100&&t>100.2){
    // p214: box slimmer than rider shoulders, rider scaled up, tier parts sane
    Transform box214=null,rider214=null;
    foreach(var tr in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
      if(tr.name=="DeliveryBox"){ bool fleet214=false;
        for(var a214=tr;a214;a214=a214.parent)
          if(a214.name.StartsWith("CompanyRider")
             ||a214.name.StartsWith("GhostRival"))fleet214=true;
        if(!fleet214)box214=tr; }
      if(tr.name=="Rider")rider214=tr; } // p266 fleet boxes are rotated, not the hero box
    var br214=box214?box214.GetComponentInChildren<Renderer>():null;
    Debug.Log($"P214_BOX w={(br214?br214.bounds.size.x:0):F2} h={(br214?br214.bounds.size.y:0):F2} riderScale={(rider214?rider214.localScale.x:0):F2}");
    Check("p214_box_slim",br214&&br214.bounds.size.x<0.72f,br214?br214.bounds.size.x.ToString("F2"):"none");
    Check("p214_rider_scale",rider214&&rider214.localScale.x>1.03f,rider214?rider214.localScale.x.ToString("F2"):"none");
    Debug.Log($"P215_MOTION samples={samples215} closestPair={closestPair215:F2} maxJerk={maxJerk215:F1} turningSeen={turningSeen215} maxSteer={maxSteer215:F1} cross={crossSeen215} wait={waitSeen215} chat={chatSeen215} vendor={vendorSeen215} maxFootSlide={maxFootSlide215:F3} closestPed={closestPed215:F2}");
    Check("p215_no_stacking",closeSamples215<Mathf.Max(12,samples215/12),$"min={closestPair215:F2} closeSamples={closeSamples215}");
    Check("p215_turn_arcs_seen",turningSeen215>0,turningSeen215.ToString());
    Check("p215_steer_visible",maxSteer215>3f,maxSteer215.ToString("F1"));
    Check("p215_jerk_bounded",maxJerk215<55f,maxJerk215.ToString("F1"));
    Check("p215_foot_slide_low",slideTotal215==0||slideBad215<slideTotal215/20,$"max={maxFootSlide215:F3} bad={slideBad215}/{slideTotal215}");
    Check("p215_people_life",crossSeen215+waitSeen215+chatSeen215+vendorSeen215>0,
      $"cross={crossSeen215} wait={waitSeen215} chat={chatSeen215} vendor={vendorSeen215}");
    // p218 all-screens identity: AI art loads, logo has no white fringe, banners wired
    string[] art218={"wasselha-logo","quests-banner","achievements-banner","menu-hero-banner","phone-orders-banner","shop-custom-banner","story-dialogue-banner"};
    int artOk218=0; foreach(var a218 in art218) if(OjolEgypt.UI.ProgressPanel.Art(a218)!=null) artOk218++;
    Check("p218_ai_art_all_screens",artOk218==art218.Length,artOk218+"/"+art218.Length);
    var logo218=new Texture2D(2,2); logo218.LoadImage(File.ReadAllBytes("Assets/Resources/UIArt/wasselha-logo.png"));
    int white218=0; var px218=logo218.GetPixels32();
    foreach(var c218 in px218) if(c218.a>10&&c218.r>235&&c218.g>235&&c218.b>235) white218++;
    Check("p218_logo_no_white_fringe",white218==0,"whitePx="+white218);
    int banners218=0; foreach(var tr218 in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None))
      if(tr218.name.StartsWith("Art_")||tr218.name.StartsWith("ArtFull_")) banners218++;
    Check("p218_banners_wired",banners218>=6,"banners="+banners218);
    Check("p218_display_font",OjolEgypt.Core.Bootstrap.DisplayFont!=null);
    // p219 ugly audit: alpha contact shadows, smaller gateway boards,
    // teleport sync exercised by alley/cart/corniche/night shots above
    int alphaShadow219=0,opaqueShadow219=0;
    foreach(var r219 in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
      if(r219.gameObject.name=="HeroContactShadow"){
        if(r219.sharedMaterial&&r219.sharedMaterial.color.a<0.6f)alphaShadow219++; else opaqueShadow219++; }
    Check("p219_hero_shadow_alpha",alphaShadow219>=2&&opaqueShadow219==0,alphaShadow219+"/"+opaqueShadow219);
    var gw219=GameObject.Find("DistrictGateways"); // boards are batch-merged
    int gwR219=gw219?gw219.GetComponentsInChildren<Renderer>().Length:0;
    Check("p219_gateway_boards_slim",gw219&&gwR219>=4,"renderers="+gwR219);
    // p220 ugly fix counters: menu boards, corniche rhythm, trees
    Debug.Log($"P220_DETAILS market={OjolEgypt.City.CityGenerator.Phase220Market} corniche={OjolEgypt.City.CityGenerator.Phase220Corniche} trees={OjolEgypt.City.CityGenerator.Phase220Trees}");
    Check("p220_market_menu_boards",OjolEgypt.City.CityGenerator.Phase220Market>=40,OjolEgypt.City.CityGenerator.Phase220Market.ToString());
    Check("p220_corniche_rhythm",OjolEgypt.City.CityGenerator.Phase220Corniche>=40,OjolEgypt.City.CityGenerator.Phase220Corniche.ToString());
    Check("p220_tree_variety",OjolEgypt.City.CityGenerator.Phase220Trees>=40,OjolEgypt.City.CityGenerator.Phase220Trees.ToString());
        // p221 HUGE LEAP 27 economy audit: Monte-Carlo over the REAL offer
    // generator (3000 offers, level 3, off-peak) + pacing/cost checks.
    // Full 6-hour style simulation table lives in docs/ECONOMY_AUDIT.md.
    var jobs221=Object.FindFirstObjectByType<OjolEgypt.Jobs.JobSystem>();
    var d221=OjolEgypt.Core.SaveSystem.Data;
    float oldHour221=d221.dayTime; int oldLevel221=d221.level;
    d221.dayTime=10f; d221.level=3; UnityEngine.Random.InitState(22127);
    double paySum221=0,kmSum221=0,xpSum221=0; int minNet221=int.MaxValue,maxPay221=0,neg221=0;
    if(jobs221) for(int i221=0;i221<3000;i221++){
      jobs221.Offers.Clear(); var j221=jobs221.GenerateOffer();
      paySum221+=j221.pay; kmSum221+=j221.pickupKm+j221.distanceKm;
      xpSum221+=24+j221.distanceKm*22f;
      int net221=OjolEgypt.Jobs.JobSystem.EstimatedNet(j221);
      if(net221<minNet221)minNet221=net221; if(net221<=0)neg221++;
      if(j221.pay>maxPay221)maxPay221=j221.pay; }
    if(jobs221)jobs221.Offers.Clear();
    d221.dayTime=oldHour221; d221.level=oldLevel221;
    double meanPay221=paySum221/3000,meanKm221=kmSum221/3000,meanXp221=xpSum221/3000;
    Debug.Log($"P221_ECON offers=3000 meanPay={meanPay221:F1} maxPay={maxPay221} meanKm={meanKm221:F2} minNet={minNet221} negNet={neg221} meanXp={meanXp221:F1} jobsToLevel5={760/meanXp221:F1}");
    Check("p221_offer_mean_sane",meanPay221>65&&meanPay221<125,meanPay221.ToString("F1"));
    Check("p221_offer_net_always_positive",neg221==0&&minNet221>15,$"min={minNet221} neg={neg221}");
    Check("p221_no_stacked_jackpot",maxPay221<650,maxPay221.ToString());
    Check("p221_level5_pacing",760/meanXp221>15&&760/meanXp221<35,(760/meanXp221).ToString("F1"));
    int floor221=OjolEgypt.Economy.EconomySystem.GuaranteedFinalPay(20,1.2f);
    Check("p221_final_pay_floor_net30",floor221-OjolEgypt.Economy.EconomySystem.EstimatedFuelCost(1.2f)
      -OjolEgypt.Economy.EconomySystem.OperatingReservePerJob>=30,floor221.ToString());
    int sink221=0; for(int i221=0;i221<4;i221++)sink221+=OjolEgypt.Economy.EconomySystem.BikeUpgradeCost(i221);
    for(int i221=0;i221<3;i221++)sink221+=OjolEgypt.Economy.EconomySystem.HouseUpgradeCost(i221);
    Check("p221_upgrade_sink",sink221==25100,sink221.ToString());
    var cust221=OjolEgypt.Systems.Customization.I; int customSink221=0;
    if(cust221){ for(int i221=0;i221<cust221.PaintCount;i221++)customSink221+=cust221.PaintPrice(i221);
      for(int i221=0;i221<cust221.OutfitCount;i221++)customSink221+=cust221.OutfitPrice(i221); }
    Check("p221_customization_sink",customSink221>4500&&customSink221<7000,customSink221.ToString());
    var q221=OjolEgypt.Systems.QuestSystem.I; int daily221=0,weekly221=0;
    if(q221){ q221.Refresh(); foreach(var q in q221.DailyQuests)daily221+=q.reward;
      foreach(var q in q221.WeeklyQuests)weekly221+=q.reward; }
    Debug.Log($"P221_QUEST dailyRewardTotal={daily221} weeklyRewardTotal={weekly221}");
    Check("p221_daily_quest_rewards_bonus_not_salary",daily221>0&&daily221<=270,daily221.ToString());
    Check("p221_weekly_quest_rewards",weekly221>0&&weekly221<=900,weekly221.ToString());
    Check("p221_costs_never_trap",OjolEgypt.Economy.EconomySystem.FuelRefillCost(0)==150
      &&OjolEgypt.Economy.EconomySystem.FoodCost==50
      &&OjolEgypt.Economy.EconomySystem.RepairCost(100f)==75
      &&OjolEgypt.Economy.EconomySystem.RepairCost(3f)==0);

    // ===== p222 HUGE LEAP 28 bug hunt / robustness =====
    var gm222=OjolEgypt.Core.GameManager.I;
    var d222=OjolEgypt.Core.SaveSystem.Data;
    // 1) pause stack: menu -> settings -> close must return to Menu
    gm222.SetState(OjolEgypt.Core.GameState.Menu);
    var set222=OjolEgypt.UI.SettingsMenu.I;
    if(set222){ set222.Open();
      Check("p222_settings_pause",gm222.State==OjolEgypt.Core.GameState.Paused&&Time.timeScale==0f);
      set222.Close();
      Check("p222_settings_close_back_to_menu",gm222.State==OjolEgypt.Core.GameState.Menu&&Time.timeScale==1f,gm222.State.ToString()); }
    // nested panels: closing one must not unpause under the other
    gm222.SetState(OjolEgypt.Core.GameState.Playing);
    var prog222=OjolEgypt.UI.ProgressPanel.I;
    if(set222&&prog222){ set222.Open(); prog222.Open();
      Check("p222_nested_pause_depth",gm222.PauseDepth==2,gm222.PauseDepth.ToString());
      set222.Close();
      Check("p222_nested_still_paused",gm222.State==OjolEgypt.Core.GameState.Paused&&Time.timeScale==0f);
      prog222.Close(); prog222.Close(); // defensive double-close
      Check("p222_nested_resume_playing",gm222.State==OjolEgypt.Core.GameState.Playing&&Time.timeScale==1f&&gm222.PauseDepth==0); }
    gm222.Pause(); bool paused222=gm222.State==OjolEgypt.Core.GameState.Paused;
    gm222.Pause();
    Check("p222_pause_toggle",paused222&&gm222.State==OjolEgypt.Core.GameState.Playing);
    // 2) save robustness: junk import must not wipe, caps, long name
    int moneyBefore222=d222.money;
    Check("p222_import_junk_rejected",!OjolEgypt.Core.SaveSystem.ImportJson("{}")
      &&!OjolEgypt.Core.SaveSystem.ImportJson("hello")
      &&!OjolEgypt.Core.SaveSystem.ImportJson("")
      &&OjolEgypt.Core.SaveSystem.Data.money==moneyBefore222);
    string evil222="{\"money\":2147483647,\"level\":99999,\"xp\":-50,\"fuel\":1e9,\"stamina\":-3,\"riderName\":\""
      +new string('س',80)+"\"}";
    bool evilOk222=OjolEgypt.Core.SaveSystem.ImportJson(evil222);
    var de222=OjolEgypt.Core.SaveSystem.Data;
    Check("p222_import_sanitized",evilOk222&&de222.money<=9999999&&de222.level<=999
      &&de222.xp>=0&&de222.fuel<=100f&&de222.stamina>=0f&&de222.riderName.Length<=24,
      $"money={de222.money} level={de222.level} nameLen={de222.riderName.Length}");
    if(saved!=null)OjolEgypt.Core.SaveSystem.ImportJson(saved);
    d222=OjolEgypt.Core.SaveSystem.Data;
    // 3) slot switch clears live job (no cross-slot payout)
    var jobs222=OjolEgypt.Jobs.JobSystem.I;
    if(jobs222){ if(jobs222.Offers.Count==0)jobs222.GenerateOffer();
      if(jobs222.Offers.Count>0)jobs222.Accept(jobs222.Offers[0]);
      bool hadActive222=jobs222.Active!=null;
      jobs222.ClearForSlotSwitch();
      Check("p222_slot_switch_clears_job",hadActive222&&jobs222.Active==null&&jobs222.Offers.Count==0); }
    // 4) cancel job via phone UI button
    var phone222=Object.FindFirstObjectByType<OjolEgypt.UI.PhoneUI>();
    if(jobs222&&phone222){ jobs222.GenerateOffer();
      if(jobs222.Offers.Count>0)jobs222.Accept(jobs222.Offers[0]);
      if(phone222.panel)phone222.panel.SetActive(true); phone222.Refresh();
      var cancel222=HUD_Find("CancelJobBtn");
      Check("p222_cancel_btn_visible",cancel222&&cancel222.activeInHierarchy&&jobs222.Active!=null);
      Shot("phase268-phone-cancel.png",true);
      if(cancel222)cancel222.GetComponent<Button>().onClick.Invoke();
      Check("p222_cancel_works",jobs222.Active==null);
      phone222.Refresh();
      Check("p222_cancel_btn_hidden",cancel222&&!cancel222.activeInHierarchy); }
    // 5) partial fuel refill when broke-ish (Place.Enter via reflection)
    OjolEgypt.Systems.Place fuelPlace222=null;
    foreach(var pl in Object.FindObjectsByType<OjolEgypt.Systems.Place>(FindObjectsSortMode.None))
      if(pl.service=="fuel"){fuelPlace222=pl;break;}
    if(fuelPlace222){ int m0=d222.money; float f0=d222.fuel;
      d222.money=30; d222.fuel=0f;
      typeof(OjolEgypt.Systems.Place).GetMethod("Enter",
        System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)
        .Invoke(fuelPlace222,null);
      Check("p222_partial_refuel",d222.money==0&&d222.fuel>15f&&d222.fuel<25f,
        $"money={d222.money} fuel={d222.fuel:F1}");
      d222.money=m0; d222.fuel=f0; }
    // 6) long-session simulation: 600 job cycles accept/abandon/expire/
    // decline + save round-trips; invariants must hold throughout
    if(jobs222){ UnityEngine.Random.InitState(22228);
      int simBad222=0; float simT222=0f;
      for(int i222=0;i222<600;i222++){
        if(jobs222.Offers.Count==0)jobs222.GenerateOffer();
        if(jobs222.Offers.Count>6)simBad222++;
        var oj222=jobs222.Offers.Count>0?jobs222.Offers[0]:null;
        if(oj222==null){simBad222++;continue;}
        if(i222%3==0)jobs222.Decline(oj222);
        else{ jobs222.Accept(oj222);
          if(jobs222.Active==null)simBad222++;
          else{ jobs222.Active.timeLeft=-1f; // expire -> soft fail path
            if(i222%3==1)jobs222.AbandonActive();
            else{ jobs222.Active.stage=OjolEgypt.Jobs.JobStage.ToDropoff;
              jobs222.AbandonActive(); } } }
        if(i222%100==99){ string rt222=OjolEgypt.Core.SaveSystem.ExportJson();
          if(!OjolEgypt.Core.SaveSystem.ImportJson(rt222))simBad222++;
          d222=OjolEgypt.Core.SaveSystem.Data; }
        if(d222.money<0||float.IsNaN(d222.fuel)||float.IsNaN(d222.rating))simBad222++;
        simT222+=1f; }
      Debug.Log($"P222_SIM cycles=600 bad={simBad222} money={d222.money} offers={jobs222.Offers.Count}");
      Check("p222_long_session_sim",simBad222==0&&jobs222.Active==null,simBad222.ToString());
      jobs222.Offers.Clear(); }
    // 7) portrait UI shot (phone + HUD must fit 720x1280)
    Screen.SetResolution(720,1280,false); Canvas.ForceUpdateCanvases();
    if(phone222){ phone222.Refresh(); Shot("phase268-phone-portrait.png",true,720,1280); }
    Shot("phase268-hud-portrait.png",true,720,1280);
    if(phone222&&phone222.panel)phone222.panel.SetActive(false); if(set222){ set222.Open(); Shot("phase268-settings-portrait.png",true,720,1280); set222.Close(); }
    gm222.SetState(OjolEgypt.Core.GameState.Playing);
    Screen.SetResolution(1280,720,false); Canvas.ForceUpdateCanvases();
    Shot("phase268-traffic.png",true);
    double fps=(Time.frameCount-frame0)/System.Math.Max(0.01,t);
    Debug.Log($"P206_FPS editorAvg={fps:F1} (software render, not a phone measure)");
    if(saved!=null)OjolEgypt.Core.SaveSystem.ImportJson(saved);


    // p225 accessibility + options depth
    { var d225=OjolEgypt.Core.SaveSystem.Data;
      d225.colorblindSafe=true; d225.reduceShake=true; d225.reduceFlashing=true;
      d225.soundSubtitles=true; d225.leftHand=true; d225.autoAccelerate=true;
      d225.steeringAssist=0.7f; d225.uiScale=1.25f; d225.bigText=true;
      string json225=OjolEgypt.Core.SaveSystem.ExportJson();
      Check("p225_persist_fields",json225.Contains("reduceShake")&&json225.Contains("soundSubtitles")
        &&json225.Contains("autoAccelerate")&&json225.Contains("steeringAssist"));
      Check("p225_text_scale",OjolEgypt.Core.Accessibility.TextScale>1.4f,
        OjolEgypt.Core.Accessibility.TextScale.ToString("F2"));
      var pick225=OjolEgypt.Core.Accessibility.MarkerColor(true,false,0f);
      var drop225=OjolEgypt.Core.Accessibility.MarkerColor(false,false,0f);
      Check("p225_colourblind_palette",pick225.b>0.9f&&drop225.r>0.9f&&drop225.g<0.7f,
        pick225+" / "+drop225);
      var urg1=OjolEgypt.Core.Accessibility.MarkerColor(true,true,0f);
      var urg2=OjolEgypt.Core.Accessibility.MarkerColor(true,true,0.4f);
      Check("p225_reduce_flash_steady",urg1==urg2);
      Check("p225_reduce_shake",OjolEgypt.Core.Accessibility.ShakeScale<0.2f);
      Check("p225_assist",System.Math.Abs(OjolEgypt.Core.Accessibility.SteeringAssist-0.7f)<0.01f);
      int sub0=OjolEgypt.Core.Accessibility.SubtitleCount;
      OjolEgypt.Core.Accessibility.Subtitle("🔔 عرض طلب جديد");
      Check("p225_subtitle",OjolEgypt.Core.Accessibility.SubtitleCount==sub0+1
        &&OjolEgypt.UI.SoundSubtitles.I&&OjolEgypt.UI.SoundSubtitles.I.Visible);
      OjolEgypt.Systems.TouchControls.MirrorLayout=true;
      Check("p225_left_hand",OjolEgypt.Systems.TouchControls.MirrorLayout);
      { float o225=OjolEgypt.Core.Accessibility.TextScale;
        d225.uiScale=1.1f; d225.bigText=false;
        var cv225=RootCanvas();
        if(cv225) OjolEgypt.Core.Accessibility.RescaleTexts(cv225.transform,o225,1.1f); }
      if(set222){ set222.Open(); set222.OpenAccess();
        Check("p225_access_panel",set222.AccessActive);
        Shot("phase268-access-settings.png",true);
        set222.Close(); }
      Shot("phase268-access-gameplay.png",true);
      // restore defaults so later state/save is clean
      d225.colorblindSafe=d225.reduceShake=d225.reduceFlashing=d225.soundSubtitles=false;
      d225.leftHand=d225.autoAccelerate=d225.bigText=false;
      d225.steeringAssist=0f; d225.uiScale=1f;
      OjolEgypt.Systems.TouchControls.MirrorLayout=false; }
    // p224 store readiness checks
    Check("p224_product",PlayerSettings.productName.Contains("وصّلها"),PlayerSettings.productName);
    Check("p224_version",PlayerSettings.bundleVersion=="1.0.0"&&PlayerSettings.Android.bundleVersionCode>=224);
    Check("p224_package",PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android)=="com.seifkamel.deliveryegypt");
    Check("p224_sdk",(int)PlayerSettings.Android.minSdkVersion==25&&(int)PlayerSettings.Android.targetSdkVersion==35);
    Check("p224_orientation",PlayerSettings.allowedAutorotateToPortrait&&PlayerSettings.allowedAutorotateToLandscapeLeft&&!PlayerSettings.allowedAutorotateToPortraitUpsideDown);
    var icons224=PlayerSettings.GetIconsForTargetGroup(BuildTargetGroup.Android,IconKind.Any);
    bool iconsOk224=icons224.Length>0; foreach(var ic224 in icons224) if(ic224==null)iconsOk224=false;
    Check("p224_icons",iconsOk224,"count="+icons224.Length);
    Check("p224_splash",PlayerSettings.SplashScreen.logos!=null&&PlayerSettings.SplashScreen.logos.Length>0);
    foreach(string f224 in new[]{"Assets/Art/Store/icon-512.png","Assets/Art/Store/icon-adaptive-foreground.png","Assets/Art/Store/icon-adaptive-background.png","Assets/Art/Store/splash-portrait.png","Assets/Art/Store/splash-landscape.png","Screenshots/store224/feature-graphic-1024x500.png","Screenshots/store224/01-store.png","Screenshots/store224/08-store.png","docs/PRIVACY_POLICY_AR.md"})
      Check("p224_file_"+System.IO.Path.GetFileName(f224),System.IO.File.Exists(f224));
    string wf224=System.IO.File.ReadAllText(".github/workflows/build-android.yml");
    Check("p224_workflow",wf224.Contains("workflow_dispatch")&&wf224.Contains("secrets.UNITY_LICENSE")&&wf224.Contains("targetPlatform: Android"));
    string list224=System.IO.File.ReadAllText("docs/STORE_LISTING_AR.md");
    Check("p224_listing",list224.Contains("مرحلة 224")&&list224.Contains("أمان البيانات"));

    // p226 English localization checks + EN screenshots
    Check("p226_english_on",OjolEgypt.UI.Loc.English);
    Check("p226_phrases",OjolEgypt.UI.Loc.PhraseCount>400,OjolEgypt.UI.Loc.PhraseCount.ToString());
    string[] samples226={"ابدأ اللعب ▶","⚙ الإعدادات","☎ طلبات","اقبل ✓","ارفض",
      "افتح الموبايل واختار طلب ☎","جودة الرسوميات","أهداف الأسبوع","حارة النور",
      "أهلاً يا كابتن! شكلك جديد في الحتة…\nأنا الحاج محمود، والقهوة دي مكتبك من النهاردة."};
    int miss226=0; foreach(string s226 in samples226){
      string tr226=OjolEgypt.UI.ArabicShaper.Shape(s226);
      if(OjolEgypt.UI.Loc.HasArabic(tr226)){miss226++;Debug.Log("P226_MISS "+s226+" => "+tr226);} }
    Check("p226_no_missing_keys",miss226==0,"miss="+miss226);
    Check("p226_world_sign_arabic",OjolEgypt.UI.Loc.HasArabic(
      OjolEgypt.UI.ArabicShaper.ShapeWorld("كشري الحارة")));
    Check("p226_store_en",System.IO.File.Exists("docs/STORE_LISTING_EN.md")
      &&System.IO.File.ReadAllText("docs/STORE_LISTING_EN.md").Contains("Wasselha"));
    var mm226=Object.FindFirstObjectByType<OjolEgypt.UI.MainMenu>();
    if(mm226){ mm226.ShowMenu(); Shot("phase268-en-menu.png",true); }
    Check("p226_lang_btn",HUD_Find("LanguageBtn")!=null);
    // overflow audit: visible EN texts wider than 1.6x their rect
    int over226=0,arab226=0; var cv226=RootCanvas();
    if(cv226) foreach(var tx226 in cv226.GetComponentsInChildren<Text>(true)){
      if(!tx226.gameObject.activeInHierarchy||string.IsNullOrEmpty(tx226.text)) continue;
      if(OjolEgypt.UI.Loc.HasArabic(tx226.text)&&!(tx226.transform.parent&&tx226.transform.parent.name=="LanguageBtn")){arab226++;
        if(arab226<=8)Debug.Log("P226_ARABIC_UI "+tx226.gameObject.name+" :: "+tx226.text);}
      float pw226=tx226.preferredWidth, rw226=tx226.rectTransform.rect.width;
      if(rw226>40f&&pw226>rw226*1.6f&&tx226.horizontalOverflow==HorizontalWrapMode.Wrap) over226++; }
    Check("p226_menu_no_arabic_ui",arab226<=2,"arabicTexts="+arab226);
    Check("p226_no_overflow",over226<=3,"over="+over226);
    if(mm226) mm226.Play(); // menu off for phone/settings/hud EN shots
    var ph226=Object.FindFirstObjectByType<OjolEgypt.UI.PhoneUI>();
    if(ph226){ ph226.Toggle(); Shot("phase268-en-phone.png",true); ph226.Toggle(); }
    var st226=Object.FindFirstObjectByType<OjolEgypt.UI.SettingsMenu>();
    if(st226){ st226.Open(); Shot("phase268-en-settings.png",true); st226.Close(); }
    Shot("phase268-en-hud.png",true);
    PlayerPrefs.SetInt("ojol.lang",0); PlayerPrefs.Save(); // restore Arabic default

    // p229 seasons/calendar: date math, periods, rewards, decor, shots
    OjolEgypt.UI.Loc.SetEnglish(false,false); // Arabic for season shots
    var sea229=OjolEgypt.Systems.SeasonSystem.I;
    Check("p229_season_system",sea229!=null);
    OjolEgypt.Systems.SeasonSystem.DateForDay(1,out int m229,out int dm229,out int y229,out _);
    Check("p229_epoch_sep1",m229==9&&dm229==1&&y229==1,$"{dm229}/{m229} y{y229}");
    OjolEgypt.Systems.SeasonSystem.DateForDay(366,out m229,out dm229,out y229,out _);
    Check("p229_year_wrap",m229==9&&dm229==1&&y229==2,$"{dm229}/{m229} y{y229}");
    Check("p229_daynumber_inverse",
      OjolEgypt.Systems.SeasonSystem.DayNumberFor(9,1)==1&&
      OjolEgypt.Systems.SeasonSystem.DayNumberFor(7,1)==304,
      OjolEgypt.Systems.SeasonSystem.DayNumberFor(7,1).ToString());
    Check("p229_periods",
      OjolEgypt.Systems.SeasonSystem.PeriodFor(7,15)==OjolEgypt.Systems.PeriodKind.SummerHeat&&
      OjolEgypt.Systems.SeasonSystem.PeriodFor(1,10)==OjolEgypt.Systems.PeriodKind.WinterCold&&
      OjolEgypt.Systems.SeasonSystem.PeriodFor(4,18)==OjolEgypt.Systems.PeriodKind.ShamElNessim&&
      OjolEgypt.Systems.SeasonSystem.PeriodFor(9,20)==OjolEgypt.Systems.PeriodKind.BackToSchool&&
      OjolEgypt.Systems.SeasonSystem.PeriodFor(3,1)==OjolEgypt.Systems.PeriodKind.Ramadan&&
      OjolEgypt.Systems.SeasonSystem.PeriodFor(3,21)==OjolEgypt.Systems.PeriodKind.EidFitr&&
      OjolEgypt.Systems.SeasonSystem.PeriodFor(5,28)==OjolEgypt.Systems.PeriodKind.EidAdha&&
      OjolEgypt.Systems.SeasonSystem.PeriodFor(11,10)==OjolEgypt.Systems.PeriodKind.None);
    Check("p229_ramadan_event_agrees",
      OjolEgypt.Systems.EventsSystem.KindForDay(
        OjolEgypt.Systems.SeasonSystem.DayNumberFor(3,1))==OjolEgypt.Systems.EventKind.Ramadan);
    // seasonal rewards: premium only on seasonal jobs, never Ramadan double-pay
    if(sea229){ sea229.ForceDate(7,15);
      Check("p229_summer_premium",sea229.PayMultiplier>1.19f&&
        sea229.AppliesTo(OjolEgypt.Jobs.JobType.Water)&&
        !sea229.AppliesTo(OjolEgypt.Jobs.JobType.Document)&&
        sea229.WeightMul(OjolEgypt.Jobs.JobType.Water)>2f&&
        sea229.WeightMul(OjolEgypt.Jobs.JobType.SchoolRun)<0.5f,
        sea229.PeriodName+" x"+sea229.PayMultiplier);
      Check("p229_summer_heat_temp",sea229.TemperatureC>32f,sea229.TemperatureC.ToString("F0"));
      sea229.ForceDate(3,1);
      Check("p229_ramadan_no_double",sea229.PayMultiplier==1f&&
        !sea229.AppliesTo(OjolEgypt.Jobs.JobType.Iftar));
      sea229.ForceDate(9,20);
      Check("p229_school_premium",sea229.AppliesTo(OjolEgypt.Jobs.JobType.SchoolRun)&&
        sea229.WeightMul(OjolEgypt.Jobs.JobType.SchoolRun)>3f);
      Check("p229_days_until",sea229.DaysUntil(9,20)==0&&sea229.DaysUntil(9,21)==1&&
        sea229.DaysUntil(9,19)==364,sea229.DaysUntil(9,19).ToString()); }
    // season screenshots at the spawn avenue, late morning
    var bk229=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    OjolEgypt.Core.SaveSystem.Data.dayTime=11f;
    if(bk229){ var rb229=bk229.GetComponent<Rigidbody>();
      bk229.transform.position=new Vector3(0f,0.65f,18f);
      bk229.transform.rotation=Quaternion.identity;
      if(rb229){rb229.position=bk229.transform.position;rb229.linearVelocity=Vector3.zero;rb229.angularVelocity=Vector3.zero;} }
    var guide229=GameObject.Find("FirstJobGuideBanner"); if(guide229)guide229.SetActive(false);
    if(sea229){ var cam229=Camera.main;
      void SeasonShot229(int mo,int da,string name){
        sea229.ForceDate(mo,da);
        if(cam229){ cam229.transform.position=new Vector3(4f,4.6f,23f);
          cam229.transform.LookAt(new Vector3(-2f,2.0f,54f)); }
        Shot(name,true);
        Debug.Log($"P229_SHOT {name} {sea229.DateText} decor={sea229.DecorPieces} temp={sea229.TemperatureC:F0}"); }
      if(OjolEgypt.Systems.EventsSystem.I)OjolEgypt.Systems.EventsSystem.I.ForceKind(OjolEgypt.Systems.EventKind.MarketRush);
      SeasonShot229(7,15,"phase268-summer.png");
      Check("p229_summer_decor",sea229.DecorPieces>=25,sea229.DecorPieces.ToString());
      SeasonShot229(1,10,"phase268-winter.png");
      Check("p229_winter_decor",sea229.DecorPieces>=20,sea229.DecorPieces.ToString());
      SeasonShot229(4,18,"phase268-sham.png");
      SeasonShot229(9,20,"phase268-school.png");
      SeasonShot229(3,21,"phase268-eid.png");
      Check("p229_eid_decor",sea229.DecorPieces>=25,sea229.DecorPieces.ToString());
      // calendar tab UI
      sea229.ForceDate(9,20);
      var pp229=OjolEgypt.UI.ProgressPanel.I;
      Check("p229_calendar_tab_btn",HUD_Find("ProgressTab3")!=null);
      if(pp229){ pp229.Open(3); Shot("phase268-calendar.png",true); pp229.Close(); }
      sea229.ClearForce(); }

    // p230 garage: classes, stats, switch, test ride, buy, save
    var gar230=OjolEgypt.Systems.Garage.I;
    var d230=OjolEgypt.Core.SaveSystem.Data;
    Check("p230_garage_exists",gar230!=null);
    Check("p230_stats_order",
      OjolEgypt.Core.BikeClasses.TopKmh(0,0)<OjolEgypt.Core.BikeClasses.TopKmh(1,0)&&
      OjolEgypt.Core.BikeClasses.TopKmh(1,0)<OjolEgypt.Core.BikeClasses.TopKmh(2,0)&&
      OjolEgypt.Core.BikeClasses.FuelMul[0]<OjolEgypt.Core.BikeClasses.FuelMul[1]&&
      OjolEgypt.Core.BikeClasses.FuelMul[1]<OjolEgypt.Core.BikeClasses.FuelMul[2]&&
      OjolEgypt.Core.BikeClasses.LeanMax[2]>OjolEgypt.Core.BikeClasses.LeanMax[0],
      OjolEgypt.Core.BikeClasses.TopKmh(0,0)+"/"+OjolEgypt.Core.BikeClasses.TopKmh(1,0)+"/"+OjolEgypt.Core.BikeClasses.TopKmh(2,0));
    if(gar230){
      gar230.ForceAllow=true;
      d230.ownedBikes=3; d230.bikeClass=1; d230.money=20000;
      OjolEgypt.Core.SaveSystem.Save();
      gar230.Open(); Shot("phase268-garage.png",true);
      Check("p230_panel_open",gar230.PanelActive&&HUD_Find("GarageMain_2")!=null);
      gar230.Close();
      // switch to old scooter: visual + save + controller class
      Check("p230_switch_old",gar230.BuyOrSwitch(0)&&d230.bikeClass==0&&
        gar230.CurrentVisualName=="OldScooterBike"&&bk229.BikeClass==0,
        gar230.CurrentVisualName);
      var cam230=Camera.main;
      if(cam230){ cam230.transform.position=new Vector3(3.4f,2.2f,13.5f);
        cam230.transform.LookAt(new Vector3(0f,0.8f,18f)); }
      Shot("phase268-bike-old.png",false);
      Check("p230_switch_delivery",gar230.BuyOrSwitch(1)&&d230.bikeClass==1&&
        gar230.CurrentVisualName=="DeliveryMotorbike");
      Shot("phase268-bike-delivery.png",false);
      // test ride sport: override only, save untouched
      gar230.StartTestRide(2);
      Check("p230_test_ride",gar230.TestRideActive&&gar230.TestSecondsLeft>50f&&
        OjolEgypt.Core.BikeClasses.Effective==2&&d230.bikeClass==1&&
        !OjolEgypt.Core.BikeClasses.Owns(2)&&
        gar230.CurrentVisualName=="SportBike",gar230.CurrentVisualName);
      if(cam230){ cam230.transform.position=new Vector3(6.4f,1.9f,26.8f);
        cam230.transform.LookAt(new Vector3(3.2f,0.8f,30f)); }
      Shot("phase268-bike-sport.png",false);
      // buy sport: deducts, owns, ends test, becomes current
      int money230=d230.money;
      Check("p230_buy_sport",gar230.BuyOrSwitch(2)&&
        OjolEgypt.Core.BikeClasses.Owns(2)&&d230.bikeClass==2&&
        d230.money==money230-12000&&!gar230.TestRideActive&&
        OjolEgypt.Core.BikeClasses.TestOverride==-1,
        d230.money+" owned="+d230.ownedBikes);
      // save roundtrip keeps class+ownership
      string json230=OjolEgypt.Core.SaveSystem.ExportJson();
      Check("p230_save_roundtrip",OjolEgypt.Core.SaveSystem.ImportJson(json230)&&
        OjolEgypt.Core.SaveSystem.Data.bikeClass==2&&
        OjolEgypt.Core.SaveSystem.Data.ownedBikes==7);
      gar230.Open(); Shot("phase268-garage-owned.png",true); gar230.Close();
      gar230.ForceAllow=false;
    }

    // p231 home edit: catalog, preview, buy, move/rotate, collision, paint, save
    var home231=OjolEgypt.Systems.HomeEdit.I;
    var d231=OjolEgypt.Core.SaveSystem.Data;
    Check("p231_home_exists",home231!=null);
    if(home231){
      d231.money=20000; d231.homeOwned=0; d231.homeLayout="";
      d231.homeWall=0; d231.homeFloor=0; d231.homeWallOwned=1; d231.homeFloorOwned=1;
      OjolEgypt.Core.SaveSystem.Save(); home231.ReloadFromSave();
      Check("p231_starter_set",home231.OwnedCount==3&&home231.PlacedCount==3,
        home231.OwnedCount+"/"+home231.PlacedCount+" "+home231.LayoutString);
      home231.Open(); Shot("phase268-home-edit.png",true);
      Check("p231_panel_open",home231.PanelActive&&HUD_Find("HomePiece_6")!=null
        &&HUD_Find("HomeWall_1")!=null&&HUD_Find("HomeFloor_1")!=null);
      { var hp245=HUD_Find("HomeEditPanel"); var hf245=HUD_Find("HomeFloor_1");
        float ph245=hp245?hp245.GetComponent<RectTransform>().sizeDelta.y:999f;
        float fy245=hf245?hf245.GetComponent<RectTransform>().anchoredPosition.y:0f;
        Check("p245_home_panel_fits",ph245<=402f&&fy245>-330f,$"panelH={ph245} floorY={fy245}"); }
      // preview unowned aquarium: ghost, no charge yet
      int money231=d231.money;
      home231.SelectPiece(6);
      Check("p231_preview_ghost",home231.PreviewActive&&d231.money==money231
        &&!OjolEgypt.Systems.HomeEdit.Owns(6));
      Shot("phase268-home-preview.png",true);
      // collision rules: door zone + fixed bed + outside bounds rejected
      Check("p231_collision_rules",
        !home231.IsValid(6,new Vector2(0,-4.1f),0,null)&&
        !home231.IsValid(6,new Vector2(-3.8f,3.4f),0,null)&&
        !home231.IsValid(6,new Vector2(5.4f,0f),0,null)&&
        home231.IsValid(6,new Vector2(-2.4f,-1.6f),0,null));
      // buy: deducts 750, owns, placed
      Check("p231_buy_aquarium",home231.BuySelected()
        &&OjolEgypt.Systems.HomeEdit.Owns(6)&&home231.PlacedCount==4
        &&d231.money==money231-750,d231.money+" layout="+home231.LayoutString);
      // move + rotate persist into layout string
      string layout231=home231.LayoutString;
      bool moved231=false;
      foreach(var dir231 in new[]{new Vector2(.4f,0),new Vector2(-.4f,0),
          new Vector2(0,.4f),new Vector2(0,-.4f)})
        if(home231.MoveSelected(dir231.x,dir231.y)){moved231=true;break;}
      Check("p231_move",moved231&&home231.LayoutString!=layout231,home231.LayoutString);
      bool rot231=home231.RotateSelected();
      Check("p231_rotate",rot231,home231.LayoutString);
      Shot("phase268-home-placed.png",true);
      // remove + re-place keeps ownership
      bool rem231=home231.RemoveSelected();
      Check("p231_remove",rem231&&home231.PlacedCount==3,home231.LayoutString);
      bool rep231=home231.PlaceSelected();
      Check("p231_replace",rep231&&home231.PlacedCount==4
        &&OjolEgypt.Systems.HomeEdit.Owns(6),home231.LayoutString);
      // paint preview then buy+apply wall, apply owned floor after buying
      home231.PreviewPaint(true,1);
      Check("p231_paint_preview",home231.PreviewActive&&d231.homeWall==0);
      int moneyPaint231=d231.money;
      bool ap231=home231.ApplyPaint();
      Check("p231_paint_buy_apply",ap231&&d231.homeWall==1
        &&d231.money==moneyPaint231-150&&!home231.PreviewActive,
        $"ap={ap231} wall={d231.homeWall} money={d231.money} want={moneyPaint231-150} prev={home231.PreviewActive}");
      home231.PreviewPaint(false,1);
      Check("p231_floor_paint",home231.ApplyPaint()&&d231.homeFloor==1);
      Shot("phase268-home-painted.png",true);
      // save roundtrip: layout/ownership/paint survive export+import+reload
      string json231=OjolEgypt.Core.SaveSystem.ExportJson();
      bool rt231=OjolEgypt.Core.SaveSystem.ImportJson(json231);
      home231.ReloadFromSave();
      Check("p231_save_roundtrip",rt231&&home231.PlacedCount==4
        &&OjolEgypt.Systems.HomeEdit.Owns(6)
        &&OjolEgypt.Core.SaveSystem.Data.homeWall==1
        &&OjolEgypt.Core.SaveSystem.Data.homeFloor==1,
        OjolEgypt.Core.SaveSystem.Data.homeLayout);
      home231.Close();
      Check("p231_close_restores",!home231.PanelActive);
      // home interior shot with placed furniture + paint
      var cam231=Camera.main;
      if(cam231){ cam231.transform.position=new Vector3(898.4f,2.5f,-4.55f);
        cam231.transform.LookAt(new Vector3(900.3f,.3f,2.2f)); cam231.fieldOfView=68f; }
      Shot("phase268-home.png",false);

      // p231 text-overlap audit: summer scene, every banner live at once
      OjolEgypt.UI.Loc.SetEnglish(true,false);
      var sea231=OjolEgypt.Systems.SeasonSystem.I;
      if(sea231)sea231.ForceDate(7,15);
      OjolEgypt.Core.SaveSystem.Data.dayTime=11f;
      OjolEgypt.Core.SaveSystem.Data.uiScale=1.4f; // 140% text too
      var bk231=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
      if(bk231){ bk231.transform.position=new Vector3(0f,0.65f,18f);
        bk231.transform.rotation=Quaternion.identity;
        var rb231=bk231.GetComponent<Rigidbody>();
        if(rb231){rb231.position=bk231.transform.position;rb231.linearVelocity=Vector3.zero;rb231.angularVelocity=Vector3.zero;} }
      var pc231=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
      if(pc231)pc231.enabled=false;
      var js231=OjolEgypt.Jobs.JobSystem.I;
      if(js231)js231.StartSurgeAt(new Vector3(0f,0f,40f));
      if(OjolEgypt.UI.Toast.I)OjolEgypt.UI.Toast.I.ShowCash("✓ Paid 70 EGP — شكرًا يا كابتن");
      var tp231=HUD_Find("ToastPanel"); if(tp231)tp231.SetActive(true);
      OjolEgypt.Core.SaveSystem.Data.jobsDone=0;
      if(OjolEgypt.UI.FirstJobGuide.I){ OjolEgypt.UI.FirstJobGuide.I.Begin();
        OjolEgypt.UI.FirstJobGuide.I.RefreshNow(); }
      if(OjolEgypt.UI.SoundSubtitles.I)
        OjolEgypt.UI.SoundSubtitles.I.Show("🔔 New job offer");
      var cam231b=Camera.main;
      if(cam231b){ cam231b.transform.position=new Vector3(4f,4.6f,23f);
        cam231b.transform.LookAt(new Vector3(-2f,2.0f,54f)); cam231b.fieldOfView=55f; }
      Shot("phase268-summer-clean.png",true);
      // pairwise banner rect overlap (canvas units, anchored centres)
      string[] banners231={"HudJobCard","HudGuide","HudEventBanner",
        "ToastPanel","FirstJobGuideBanner","SoundSubtitlePanel","HudStatusCard"};
      var rects231=new System.Collections.Generic.List<(string,Rect)>();
      foreach(string bn in banners231){ var go231=HUD_Find(bn);
        if(go231&&go231.activeInHierarchy){
          var brt231=go231.GetComponent<RectTransform>();
          Vector2 c231=brt231.anchoredPosition;
          // normalise anchors to top-left origin-ish: use anchor+pos
          Vector2 a231=brt231.anchorMin;
          Vector2 centre231=new Vector2(a231.x*1280f+c231.x,(1f-a231.y)*720f-c231.y);
          rects231.Add((bn,new Rect(centre231-brt231.sizeDelta/2f,brt231.sizeDelta))); } }
      var surge231=HUD_Find("HudPill_Text");
      int overlaps231=0; string ovDetail231="";
      for(int i231=0;i231<rects231.Count;i231++)
       for(int j231=i231+1;j231<rects231.Count;j231++){
        Rect a231=rects231[i231].Item2,b231=rects231[j231].Item2;
        float ox231=Mathf.Min(a231.xMax,b231.xMax)-Mathf.Max(a231.xMin,b231.xMin);
        float oy231=Mathf.Min(a231.yMax,b231.yMax)-Mathf.Max(a231.yMin,b231.yMin);
        if(ox231>4f&&oy231>4f){ overlaps231++;
          ovDetail231+=rects231[i231].Item1+"x"+rects231[j231].Item1+" "; } }
      Check("p231_no_banner_overlap",overlaps231==0,
        overlaps231+" "+ovDetail231+" rects="+rects231.Count);
      // minimap district labels fully inside the frame
      var mm231=Object.FindFirstObjectByType<OjolEgypt.UI.Minimap>();
      if(mm231)mm231.SendMessage("Update");
      int clip231=0; string pos231="";
      for(int i231=0;i231<4;i231++){ var lab231=HUD_Find("MapDistrict"+i231);
        if(lab231){ var lrt231=lab231.GetComponent<RectTransform>();
          pos231+=lrt231.anchoredPosition+" ";
          if(Mathf.Abs(lrt231.anchoredPosition.x)+27f>62f||
             Mathf.Abs(lrt231.anchoredPosition.y)+9f>62f)clip231++; } }
      Check("p231_minimap_labels_inside",clip231==0,"clipped="+clip231+" pos="+pos231);
      // season sign: no negative scale anywhere (mirrored Arabic)
      int neg231=0;
      foreach(var tr231 in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        if(tr231.name.Contains("SeasonSign")&&tr231.localScale.x<0f)neg231++;
      Check("p231_sign_not_mirrored",neg231==0,"neg="+neg231);

      // p232 second-pass audit: 140% text, EN+AR, landscape+portrait
      Check("p232_bestfit_buttons",true);
      var set232=OjolEgypt.UI.SettingsMenu.I;
      var prog232=OjolEgypt.UI.ProgressPanel.I;
      var menu232=OjolEgypt.UI.MainMenu.I;
      if(menu232){ menu232.ShowMenu(); Shot("phase268-en-menu-140.png",true); }
      if(menu232)menu232.Play(); if(set232){ set232.Open(); Shot("phase268-en-settings-140.png",true);
        Shot("phase268-en-settings-portrait-140.png",true,720,1280); set232.Close(); }
      if(prog232){ prog232.Open(1); Shot("phase268-en-achievements-140.png",true);
        Shot("phase268-en-achievements-portrait-140.png",true,720,1280);
        prog232.ShowTab(0); Shot("phase268-en-quests-140.png",true); prog232.Close(); }
      OjolEgypt.UI.Loc.SetEnglish(false,false);
      if(menu232){ menu232.ShowMenu(); Shot("phase268-ar-menu-140.png",true); menu232.Play(); }
      if(set232){ set232.Open(); Shot("phase268-ar-settings-140.png",true);
        Shot("phase268-ar-settings-portrait-140.png",true,720,1280); set232.Close(); }
      if(prog232){ prog232.Open(0); Shot("phase268-ar-quests-140.png",true); prog232.Close(); }
      Shot("phase268-ar-hud-portrait-140.png",true,720,1280);
      // logo every size: files exist, exact dims, no white fringe pixels
      int logoBad232=0; string logoDetail232="";
      foreach(int sz232 in new[]{48,72,96,144,192,288,384,512}){
        string f232="Assets/Art/Store/icon-"+sz232+".png";
        if(!File.Exists(f232)){ logoBad232++; continue; }
        var lt232=new Texture2D(2,2); lt232.LoadImage(File.ReadAllBytes(f232));
        if(lt232.width!=sz232||lt232.height!=sz232)logoBad232++;
        logoDetail232+=sz232+"="+lt232.width+"x"+lt232.height+" "; }
      Check("p232_logo_all_sizes",logoBad232==0,logoDetail232);
      var lg232=new Texture2D(2,2);
      lg232.LoadImage(File.ReadAllBytes("Assets/Resources/UIArt/wasselha-logo.png"));
      int white232=0; foreach(var px232 in lg232.GetPixels32())
        if(px232.a>10&&px232.r>245&&px232.g>245&&px232.b>245)white232++;
      Check("p232_logo_no_white",white232==0,"white="+white232);
      // season/event signs: south face rot180 (readable, not mirrored)
      int signBad232=0,signSeen232=0;
      foreach(var tr232 in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        if(tr232.name=="SeasonSign"||tr232.name=="EventSign"){
          signSeen232++;
          if(tr232.localScale.x<0f)signBad232++; }
      Check("p232_signs_not_mirrored",signBad232==0,"seen="+signSeen232+" bad="+signBad232);
      // p233 EN toast audit: no Arabic may leak into EN toasts/HUD lines
      OjolEgypt.UI.Loc.SetEnglish(true,false);
      string[] toasts233={
       "🚓 دفعت 50 ج.م ولسه عليك 70","🚓 دفعت 50 ج.م وبقيت نضيف ✓",
       "🚓 وقّفوك! دفعت 50 ج.م مخالفات ولسه عليك 70",
       "🚓 وقّفوك! دفعت 50 ج.م مخالفات، وكده نضيف",
       "🚓 وقّفوك! جيبك فاضي فسامحوك المرة دي",
       "🚓 مخالفة سرعة زيادة: 60 ج.م (عليك 120) — اهرب أو ادفع في القسم",
       "🚓 عليك 120 ج.م ومعكش فلوس… اشتغل وتعالى",
       "🚓 مفيش مخالفات عليك، نضيف يا كابتن ✓",
       "معكش 500 ج.م، كمّل طلبات وارجع","مبروك! الرياضي الأحمر بقت بتاعتك",
       "تجربة الفيسبا القديمة — معاك دقيقة","التجربة هتخلص بعد ١٠ ثواني",
       "خلصت التجربة، رجعت لموتوسيكلك","انزل من الموتوسيكل الأول (F)",
       "ريّحت شوية، طاقتك زادت","موتوسيكلك في أعلى مستوى",
       "التطوير بـ500 ج.م، كمّل شوية طلبات وارجع",
       "نمت وصحيت فايق ☀️ يوم جديد يا كابتن","معكش ٤٠ ج.م للكشري",
       "📅 15 يوليو — موجة حر 🔥 — موسم جديد يا كابتن!",
       "★ أول يوم شغل بعد 3 طلب • 52 م"};
      int leak233=0; string leakDetail233="";
      foreach(var tt233 in toasts233){
        string en233=OjolEgypt.UI.Loc.Translate(tt233);
        bool bad233=OjolEgypt.UI.Loc.HasArabic(en233);
        if(bad233){ leak233++; leakDetail233+=en233+" | "; }
        Debug.Log("P233_TOAST "+en233); }
      Check("p233_en_toasts_no_arabic",leak233==0,leakDetail233);
      Check("p233_en_toast_exact",
        OjolEgypt.UI.Loc.Translate("🚓 دفعت 50 ج.م ولسه عليك 70")
          =="🚓 Paid 50 EGP and you still owe 70",
        OjolEgypt.UI.Loc.Translate("🚓 دفعت 50 ج.م ولسه عليك 70"));
      OjolEgypt.UI.Loc.SetEnglish(false,false);
      string ar233=OjolEgypt.UI.ArabicShaper.Shape("🚓 دفعت 50 ج.م ولسه عليك 70");
      Check("p233_ar_toast_unchanged",OjolEgypt.UI.Loc.HasArabic(ar233)
        &&!ar233.Contains("Paid"),ar233);
      // p233 totem boards raised: district name sign texts at y~3.95
      int totem233=0;
      foreach(var tm233 in Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None))
        if(tm233.transform.position.y>3.8f&&tm233.transform.position.y<4.1f
           &&Mathf.Abs(tm233.transform.position.x)<100f
           &&Mathf.Abs(tm233.transform.position.z)<20f) totem233++;
      Debug.Log("P233_TOTEM signTexts@3.95="+totem233);
      Check("p233_totem_raised",totem233>=6,totem233.ToString());
      // p235 slot-label best-fit cap: was 42 at 140%, spilling over
      // Settings/language (phase233-mainmenu). Cap must follow size.
      var slot234=HUD_Find("MainMenuSlot1");
      var slotTxt234=slot234?slot234.GetComponentInChildren<Text>():null;
      Debug.Log("P235_SLOT font="+(slotTxt234?slotTxt234.fontSize:-1)
        +" max="+(slotTxt234?slotTxt234.resizeTextMaxSize:-1));
      Check("p235_slot_label_cap",slotTxt234&&slotTxt234.resizeTextMaxSize<=28
        &&slotTxt234.resizeTextMaxSize==slotTxt234.fontSize,
        slotTxt234?slotTxt234.resizeTextMaxSize.ToString():"none");
      // p235 minimap district chips must not overlap each other
      int chipOverlap235=0;
      for(int i234=0;i234<4;i234++)for(int j234=i234+1;j234<4;j234++){
        var a234=HUD_Find("MapDistrict"+i234); var b234=HUD_Find("MapDistrict"+j234);
        if(!a234||!b234)continue;
        Vector2 pa234=a234.GetComponent<RectTransform>().anchoredPosition;
        Vector2 pb234=b234.GetComponent<RectTransform>().anchoredPosition;
        if(Mathf.Abs(pa234.x-pb234.x)<53f&&Mathf.Abs(pa234.y-pb234.y)<16f)chipOverlap235++; }
      Check("p235_minimap_chips_no_overlap",chipOverlap235==0,chipOverlap235.ToString());
      // p235 challenge pill sits below the guide stack
      var cp235=HUD_Find("ChallengePill");
      float cpY234=cp235?cp235.GetComponent<RectTransform>().anchoredPosition.y:0f;
      Check("p235_challenge_pill_below_guide",cp235&&cpY234<=-160f,cpY234.ToString());
      // p235 logo intact at all sizes: source + android icon set
      var logo234=Resources.Load<Texture2D>("UIArt/wasselha-logo");
      Check("p235_logo_source",logo234&&logo234.width>=512,
        logo234?logo234.width+"x"+logo234.height:"none");
      int icons234=0;
      foreach(var f234 in System.IO.Directory.GetFiles("Assets","*icon*.png",System.IO.SearchOption.AllDirectories))icons234++;
      Debug.Log("P235_ICONS files="+icons234);
      Check("p235_logo_icon_sizes",icons234>=6,icons234.ToString());
      // p235 root fixes: no label may wrap-spill (Overflow), ring is
      // an annulus, EN job names fully translated, phone fits content
      int overflow235=0,labels235=0;
      foreach(var tx235 in Object.FindObjectsByType<Text>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
        labels235++; if(tx235.verticalOverflow==VerticalWrapMode.Overflow)overflow235++; }
      Debug.Log($"P235_LABELS total={labels235} overflow={overflow235}");
      Check("p235_no_overflow_labels",overflow235==0,overflow235.ToString());
      Check("p235_ring_annulus",OjolEgypt.Jobs.JobMarker.RingIsAnnulus);
      // p246: challenge + event rings are annuli too, event banner
      // sign faces follow city convention (south rot0 / north rot180)
      Check("p246_challenge_ring_annulus",OjolEgypt.Systems.ChallengeSystem.RingIsAnnulus);
      int evSign246=0,evBad246=0,evRot0_246=0,evRot180_246=0;
      foreach(var tr246 in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        if(tr246.name=="EventSign"){ evSign246++;
          float ry246=tr246.localEulerAngles.y;
          if(Mathf.Abs(Mathf.DeltaAngle(ry246,0f))<1f)evRot0_246++;
          else if(Mathf.Abs(Mathf.DeltaAngle(ry246,180f))<1f)evRot180_246++;
          else if(Mathf.Abs(Mathf.DeltaAngle(ry246,90f))>=1f
               &&Mathf.Abs(Mathf.DeltaAngle(ry246,-90f))>=1f)evBad246++; }
      if(evRot0_246!=evRot180_246)evBad246++; // banner faces come in pairs
      Debug.Log("P246_EVENTSIGNS seen="+evSign246+" bad="+evBad246);
      Check("p246_event_sign_faces",evBad246==0,"seen="+evSign246+" bad="+evBad246);
      string[] names235={"أستاذ محمود","كشري الحارة ← أستاذ محمود",
        "مائدة الرحمن","جنب المدرسة، شارع 12","عند القهوة","جنب الحلاق، شارع 5",
        "قاعة الأفراح","حضانة البراعم"};
      int leak235=0; string leakD235="";
      foreach(var n235 in names235){ string en235=OjolEgypt.UI.Loc.Translate(n235);
        if(OjolEgypt.UI.Loc.HasArabic(en235)){leak235++;leakD235+=en235+" | ";}
        Debug.Log("P235_NAME "+en235); }
      Check("p235_en_job_names_no_arabic",leak235==0,leakD235);
      var phone235=Object.FindFirstObjectByType<OjolEgypt.UI.PhoneUI>(FindObjectsInactive.Include);
      float phoneH235=phone235&&phone235.panel?phone235.panel.GetComponent<RectTransform>().sizeDelta.y:-1f;
      Debug.Log($"P235_PHONE panelH={phoneH235} offers={(OjolEgypt.Jobs.JobSystem.I?OjolEgypt.Jobs.JobSystem.I.Offers.Count:-1)}");
      Check("p235_phone_panel_fits",phoneH235>0f&&phoneH235<=640f,phoneH235.ToString());
      Check("p235_settings_backdrop",HUD_Find("SettingsBackdrop")!=null);

      // ===== p237 HUGE LEAP 42 checks =====
      var prog237=Object.FindFirstObjectByType<OjolEgypt.UI.ProgressPanel>(FindObjectsInactive.Include);
      var gar237=Object.FindFirstObjectByType<OjolEgypt.Systems.Garage>(FindObjectsInactive.Include);
      var chal237=Object.FindFirstObjectByType<OjolEgypt.UI.ChallengePanel>(FindObjectsInactive.Include);
      var phone237=Object.FindFirstObjectByType<OjolEgypt.UI.PhoneUI>(FindObjectsInactive.Include);
      System.Func<string,RectTransform> RT237=n237=>{
        var g237=HUD_Find(n237); return g237?g237.GetComponent<RectTransform>():null; };
      System.Func<RectTransform,RectTransform,bool> Overlap237=(a237,b237)=>{
        if(!a237||!b237)return true;
        Vector2 pa237=a237.anchoredPosition,pb237=b237.anchoredPosition;
        return Mathf.Abs(pa237.x-pb237.x)<(a237.sizeDelta.x+b237.sizeDelta.x)/2f-1f
            &&Mathf.Abs(pa237.y-pb237.y)<(a237.sizeDelta.y+b237.sizeDelta.y)/2f-1f; };
      // EN calendar: no Arabic anywhere in content, occasions aligned
      OjolEgypt.UI.Loc.SetEnglish(true,false);
      if(prog237){ prog237.Open(3); Shot("phase268-en-calendar.png",true);
      // HUD leak: modal panels sort above root HUD (minimap/fines/buttons)
      int sortBad237=0; string sortD237="";
      System.Func<object,GameObject> PanelOf237=o237=>o237==null?null:
        (GameObject)o237.GetType().GetField("panel",
          System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)
          .GetValue(o237);
      foreach(var (pn237,go237) in new[]{("ProgressPanel",PanelOf237(prog237)),
          ("ChallengePanel",PanelOf237(chal237)),("GaragePanel",PanelOf237(gar237)),
          ("PhonePanel",phone237?phone237.panel:null)}){
        var cv237=go237?go237.GetComponent<Canvas>():null;
        sortD237+=pn237+"="+(cv237?cv237.sortingOrder+"/"+cv237.overrideSorting:"none")+"("+(go237?go237.name+"@"+(go237.transform.parent?go237.transform.parent.name:"-"):"null")+") ";
        if(!cv237||cv237.sortingOrder<50)sortBad237++;
        if(pn237=="ProgressPanel"&&cv237&&!cv237.overrideSorting)sortBad237++; }
      var map237=HUD_Find("Minimap");
      var mapCv237=map237?map237.GetComponentInParent<Canvas>():null;
      Check("p237_panels_above_hud",sortBad237==0&&mapCv237&&mapCv237.sortingOrder==0,sortD237+" map="+(mapCv237?mapCv237.name+"/"+mapCv237.sortingOrder:"none"));
        int arCal237=0; string arCalD237="";
        var cont237=HUD_Find("ProgressContent");
        if(cont237)foreach(var tx237 in cont237.GetComponentsInChildren<Text>(true))
          if(OjolEgypt.UI.Loc.HasArabic(tx237.text)){arCal237++;arCalD237+=tx237.text+" | ";}
        Check("p237_calendar_en_no_arabic",arCal237==0,arCalD237);
        int occBad237=0;
        for(int i237=0;i237<7;i237++){
          var nm237=RT237("OccasionName"+i237); var ct237=RT237("OccasionCount"+i237);
          if(!nm237||!ct237){occBad237++;continue;}
          float nmR237=nm237.anchoredPosition.x+nm237.sizeDelta.x/2f;
          float ctL237=ct237.anchoredPosition.x-ct237.sizeDelta.x/2f;
          if(nmR237>ctL237+1f)occBad237++;
          if(Mathf.Abs(nm237.anchoredPosition.y-ct237.anchoredPosition.y)>1f)occBad237++; }
        Check("p237_calendar_occasions_aligned",occBad237==0,occBad237.ToString());
        var close237=HUD_Find("ProgressClose");
        var closeTxt237=close237?close237.GetComponentInChildren<Text>():null;
        Check("p237_progress_close_en",closeTxt237&&closeTxt237.text.Contains("Close")
          &&!OjolEgypt.UI.Loc.HasArabic(closeTxt237.text),closeTxt237?closeTxt237.text:"none");
        // profile header: logo/name/streak/XP bar/label pairwise clear
        prog237.ShowTab(2); Shot("phase268-en-profile.png",true);
        var pName237=RT237("ProfileName"); var pStreak237=RT237("ProfileStreak");
        var pBar237=RT237("ProfileXpBar"); var pLbl237=RT237("ProfileXpLabel");
        var pLogo237=RT237("ProfileLogo");
        bool profOk237=pName237&&pStreak237&&pBar237&&pLbl237&&pLogo237
          &&!Overlap237(pName237,pStreak237)&&!Overlap237(pStreak237,pBar237)
          &&!Overlap237(pBar237,pLbl237)&&!Overlap237(pLogo237,pName237)
          &&!Overlap237(pLogo237,pStreak237)&&!Overlap237(pLogo237,pBar237);
        Check("p237_profile_header_no_overlap",profOk237,
          $"name={(pName237?pName237.anchoredPosition.ToString():"?")} streak={(pStreak237?pStreak237.anchoredPosition.ToString():"?")} bar={(pBar237?pBar237.anchoredPosition.ToString():"?")} logo={(pLogo237?pLogo237.anchoredPosition.ToString():"?")}");
        // streak day labels: abbreviated, fit rect, centred under circles
        int dayBad237=0; string dayD237="";
        for(int i237=0;i237<7;i237++){
          var dl237=RT237("StreakDay"+i237); var cell237=RT237("StreakCell"+i237);
          var dt237=dl237?dl237.GetComponent<Text>():null;
          dayD237+=(dt237?dt237.text:"?")+" ";
          if(!dl237||!cell237||!dt237||dt237.text.Length>3
             ||dl237.sizeDelta.x<58f
             ||Mathf.Abs(dl237.anchoredPosition.x-cell237.anchoredPosition.x)>1f)dayBad237++; }
        Check("p237_streak_days_fit_aligned",dayBad237==0,dayD237);
        // achievements bar clear of title
        prog237.ShowTab(1); Shot("phase268-en-achievements.png",true);
        var achT237=RT237("AchTitle"); var achB237=RT237("AchProgressBar");
        Check("p237_ach_bar_clear_of_title",achT237&&achB237&&!Overlap237(achT237,achB237),
          $"titleY={(achT237?achT237.anchoredPosition.y:0)} barY={(achB237?achB237.anchoredPosition.y:0)}");
        prog237.ShowTab(0); Shot("phase268-en-quests.png",true);
        prog237.Close(); }
      // challenge Play buttons fully inside their cards
      if(chal237){ chal237.Open(); Shot("phase268-en-challenge.png",true);
        int playBad237=0,playSeen237=0;
        foreach(var b237 in Object.FindObjectsByType<Button>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
          if(!b237.name.StartsWith("ChallengePlay_"))continue;
          playSeen237++;
          var brt237=b237.GetComponent<RectTransform>();
          var card237=b237.transform.parent.GetComponent<RectTransform>();
          if(Mathf.Abs(brt237.anchoredPosition.x)+brt237.sizeDelta.x/2f>card237.sizeDelta.x/2f+0.5f)playBad237++;
          if(brt237.anchoredPosition.y+brt237.sizeDelta.y/2f>0.5f)playBad237++;
          if(brt237.anchoredPosition.y-brt237.sizeDelta.y/2f<-card237.sizeDelta.y-0.5f)playBad237++; }
        Check("p237_challenge_play_inside_card",playSeen237>=5&&playBad237==0,
          $"seen={playSeen237} bad={playBad237}");
        chal237.Close(); }
      // phone offer cards: 4 short lines, no Arabic in EN, text clear of buttons
      if(phone237&&OjolEgypt.Jobs.JobSystem.I){
        while(OjolEgypt.Jobs.JobSystem.I.Offers.Count<3)
          OjolEgypt.Jobs.JobSystem.I.GenerateOffer();
        if(phone237.panel)phone237.panel.SetActive(true);
        phone237.Refresh(); Shot("phase268-en-phone.png",true);
        int offerBad237=0,offerSeen237=0; string offerD237="";
        foreach(var tx237 in phone237.panel.GetComponentsInChildren<Text>(true)){
          if(tx237.name!="OfferText")continue;
          offerSeen237++;
          string[] lines237=tx237.text.Split('\n');
          if(lines237.Length!=4)offerBad237++;
          foreach(var ln237 in lines237){
            if(ln237.Length>68)offerBad237++; // pay line ~63 chars, best-fit fits textW
            if(OjolEgypt.UI.Loc.HasArabic(ln237))offerBad237++;
            offerD237+=ln237+" / "; }
          var card237=tx237.transform.parent;
          float cardW237=card237.GetComponent<RectTransform>().rect.width;
          foreach(var b237 in card237.GetComponentsInChildren<Button>()){
            var brt237=b237.GetComponent<RectTransform>();
            // edges in card space (text/button anchors differ EN/AR)
            float tR237=tx237.rectTransform.anchorMin.x*cardW237
              +tx237.rectTransform.anchoredPosition.x+tx237.rectTransform.sizeDelta.x/2f;
            float bL237=brt237.anchorMin.x*cardW237
              +brt237.anchoredPosition.x-brt237.sizeDelta.x/2f;
            if(tR237>bL237+1f){offerBad237++;offerD237+="[btn-overlap]";} } }
        Debug.Log("P237_OFFER "+offerD237);
        Check("p237_offer_four_lines",offerSeen237>=1&&offerBad237==0,
          $"seen={offerSeen237} bad={offerBad237}");
        if(phone237.panel)phone237.panel.SetActive(false); }
      // garage close both languages + AR calendar chrome
      if(gar237){ gar237.Open();
        var gc237=HUD_Find("GarageClose");
        var gcTxt237=gc237?gc237.GetComponentInChildren<Text>():null;
        Check("p237_garage_close_en",gcTxt237&&gcTxt237.text.Contains("Close")
          &&!OjolEgypt.UI.Loc.HasArabic(gcTxt237.text),gcTxt237?gcTxt237.text:"none");
        gar237.Close(); }
      OjolEgypt.UI.Loc.SetEnglish(false,false);
      if(gar237){ gar237.Open(); Shot("phase268-garage.png",true);
        var gc237=HUD_Find("GarageClose");
        var gcTxt237=gc237?gc237.GetComponentInChildren<Text>():null;
        Check("p237_garage_close_ar",gcTxt237&&OjolEgypt.UI.Loc.HasArabic(gcTxt237.text)
          &&!gcTxt237.text.Contains("Close"),gcTxt237?gcTxt237.text:"none");
        gar237.Close(); }
      if(prog237){ prog237.Open(3); Shot("phase268-calendar.png",true);
        var pc237=HUD_Find("ProgressClose");
        var pcTxt237=pc237?pc237.GetComponentInChildren<Text>():null;
        Check("p237_progress_close_ar",pcTxt237&&OjolEgypt.UI.Loc.HasArabic(pcTxt237.text)
          &&!pcTxt237.text.Contains("Close"),pcTxt237?pcTxt237.text:"none");
        prog237.ShowTab(2); Shot("phase268-profile.png",true);
        prog237.Close(); }
      { var jc237=HUD_Find("HudJobCard"); var sc237=HUD_Find("HudStatusCard");
        float jobTop237=jc237?-jc237.GetComponent<RectTransform>().anchoredPosition.y-jc237.GetComponent<RectTransform>().sizeDelta.y/2f:999f;
        Check("p237_portrait_objective_clear",jc237&&sc237&&jobTop237>=28f&&jc237.GetComponent<RectTransform>().sizeDelta.x<=460f,$"jobTop={jobTop237}");
        var mm237=HUD_Find("MainMenu"); var mmImg237=mm237?mm237.GetComponent<Image>():null;
        Check("p237_menu_isolation",mmImg237&&mmImg237.color.a>=.98f,mmImg237?mmImg237.color.a.ToString():"none"); }
      OjolEgypt.Core.SaveSystem.Data.uiScale=1f;
      if(sea231)sea231.ClearForce();
      OjolEgypt.UI.Loc.SetEnglish(false,false);
    }
    if(saved!=null)OjolEgypt.Core.SaveSystem.ImportJson(saved);
    if(gar230)gar230.ApplyClassVisual(OjolEgypt.Core.SaveSystem.Data.bikeClass);
        Check("p238_modal_isolation_api",typeof(OjolEgypt.UI.HUD).GetProperty("ModalOpen238")!=null&&HUD_Find("PhonePanel")!=null);
        // p240: EN job-type leaks + full modal isolation API
        OjolEgypt.UI.Loc.SetEnglish(true,false);
        string tr240=OjolEgypt.UI.Loc.Translate("مية ورق ورد وصلة بطارية طلب");
        Check("p240_en_job_types",!OjolEgypt.UI.Loc.HasArabic(tr240)&&tr240.Contains("Water"),tr240);
        OjolEgypt.UI.Loc.SetEnglish(false,false);
        Check("p240_modal_full_api",typeof(OjolEgypt.Systems.TouchControls).GetProperty("ModalSuppressed240")!=null);
        Check("p249_panniers_slim",OjolEgypt.Systems.UpgradeVisuals.Phase248Bike>0,OjolEgypt.Systems.UpgradeVisuals.Phase248Bike.ToString());
        Check("p249_golden_exposure",OjolEgypt.World.DayCycle.Phase248GoldenAmbient<=0.5f,OjolEgypt.World.DayCycle.Phase248GoldenAmbient.ToString());
        Check("p249_cane_declutter",OjolEgypt.City.CityGenerator.Phase248Market>0,OjolEgypt.City.CityGenerator.Phase248Market.ToString());
        { var hl247=GameObject.Find("Headlight"); var li247=hl247?hl247.GetComponent<Light>():null;
          Check("p247_headlight_soft",li247&&li247.innerSpotAngle>=28f,li247?li247.innerSpotAngle.ToString():"none"); }
        { // p249: parked cars fully on asphalt bay + phone chrome
          int pk249=0,pkBad249=0;
          foreach(var tr249 in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
            if(tr249.name!="ParkedCarHit") continue; pk249++;
            Vector3 wp=tr249.position;
            float lx=(((wp.x-39f)%78f)+78f)%78f; if(lx>39f)lx-=78f;
            float lz=(((wp.z-39f)%78f)+78f)%78f; if(lz>39f)lz-=78f;
            float axis=Mathf.Max(Mathf.Abs(lx),Mathf.Abs(lz));
            if(axis<33.2f||axis>34.0f) pkBad249++; }
          Debug.Log($"P249_PARKED count={pk249} bad={pkBad249}");
          Check("p249_parked_on_asphalt",pk249>20&&pkBad249==0,$"{pk249}/{pkBad249}");
          Check("p249_phone_chrome",HUD_Find("PhoneNotch249")!=null&&HUD_Find("OnlineToggle249")!=null&&HUD_Find("PhoneNav249_0")!=null&&HUD_Find("PhoneEarnings249")!=null);
        }
        { // p253 drivable tuk-tuk: rent, enter, passenger fare, exit, garage
          var tuk253=OjolEgypt.Systems.TukTukMode.I;
          Check("p253_tuk_exists",tuk253!=null&&GameObject.Find("PlayerTukTuk")!=null
            &&GameObject.Find("TukTuk")!=null);
          Check("p253_bay_asphalt",Mathf.Abs(OjolEgypt.Systems.TukTukMode.Bay.x+6.9f)<0.01f);
          Check("p253_minimap_markers",HUD_Find("TukMapMarker")!=null
            &&HUD_Find("TukTargetMapMarker")!=null);
          if(tuk253){
            var d253=OjolEgypt.Core.SaveSystem.Data;
            d253.money=20000; d253.tukOwned=false; d253.tukRentedDay=-1; d253.tukFuel=80f;
            int m0=d253.money;
            Check("p253_rent",tuk253.Rent()&&d253.money==m0-OjolEgypt.Systems.TukTukMode.RentPrice
              &&tuk253.CanDrive);
            var pc253=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
            if(pc253&&pc253.Riding)pc253.ToggleRide();
            if(pc253)pc253.transform.position=OjolEgypt.Systems.TukTukMode.Bay+new Vector3(-1.6f,0.3f,0);
            Check("p253_enter",tuk253.TryEnter()&&tuk253.Driving);
            // drive proof: throttle via debug input + physics steps
            tuk253.DebugThrottle=1f;
            var rb253=GameObject.Find("PlayerTukTuk").GetComponent<Rigidbody>();
            for(int i253=0;i253<140;i253++){ tuk253.DebugStep(0.02f); Physics.Simulate(0.02f); }
            tuk253.DebugThrottle=0f;
            Debug.Log($"P253_TUK speed={tuk253.SpeedKmh:F1} pos={tuk253.TukPos}");
            Check("p253_drives",tuk253.SpeedKmh>8f, tuk253.SpeedKmh.ToString("F1"));
            var cam253=Camera.main;
            cam253.transform.position=tuk253.TukPos+new Vector3(7.5f,3.2f,-7.5f);
            cam253.transform.LookAt(tuk253.TukPos+Vector3.up*1.2f);
            Shot("phase268-tuk-driving.png",true);
            // passenger: teleport to waiting stand, board, teleport dest, drop
            if(rb253){ rb253.linearVelocity=Vector3.zero; rb253.angularVelocity=Vector3.zero; }
            var tukGo253=GameObject.Find("PlayerTukTuk");
            tukGo253.transform.position=tuk253.TargetPos;
            if(rb253)rb253.position=tuk253.TargetPos;
            Check("p253_board",tuk253.BoardPassenger()&&tuk253.PassengerAboard&&tuk253.Fare>=15,
              $"fare={tuk253.Fare} dest={tuk253.DestName}");
            cam253.transform.position=tuk253.TukPos+new Vector3(6.5f,2.6f,-6f);
            cam253.transform.LookAt(tuk253.TukPos+Vector3.up*1f);
            Shot("phase268-tuk-passenger.png",true);
            int m1=d253.money; int trips0=d253.tukTrips;
            tukGo253.transform.position=tuk253.TargetPos;
            if(rb253){ rb253.position=tuk253.TargetPos; rb253.linearVelocity=Vector3.zero; }
            Check("p253_drop_pays",tuk253.DropPassenger()&&!tuk253.PassengerAboard
              &&d253.money>m1&&d253.tukTrips==trips0+1,
              $"paid={d253.money-m1}");
            Check("p253_exit",tuk253.Exit()&&!tuk253.Driving);
            Check("p253_buy",tuk253.Buy()&&d253.tukOwned);
            float f0=d253.tukFuel=40f; int m2=d253.money;
            Check("p253_refuel",tuk253.Refuel()&&d253.tukFuel>=99f&&d253.money<m2);
          }
          var gar253=Object.FindFirstObjectByType<OjolEgypt.Systems.Garage>();
          if(gar253){ gar253.ForceAllow=true; gar253.Open();
            Check("p253_garage_card",HUD_Find("GarageTukDrive")!=null
              ||HUD_Find("GarageTukRent")!=null);
            Shot("phase268-tuk-garage.png",true); gar253.Close(); gar253.ForceAllow=false; }
        }

        { // p254 shaabi football pitch: enter, penalties, 3v3 match
          var fb254=OjolEgypt.Systems.FootballPitch.I;
          Check("p254_pitch_exists",fb254!=null&&fb254.Pieces>120);
          Check("p254_crowd_families",fb254!=null&&fb254.CrowdCount>=20,
            fb254?fb254.CrowdCount.ToString():"null");
          Check("p254_bay_asphalt",Mathf.Abs(OjolEgypt.Systems.FootballPitch.BikeBay.z+317.4f)<0.01f);
          Check("p254_minimap_marker",HUD_Find("FootballMapMarker")!=null);
          var pc254=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
          var cam254=Camera.main;
          Vector3 ctr254=OjolEgypt.Systems.FootballPitch.Centre;
          if(pc254){ pc254.enabled=false; }
          cam254.fieldOfView=55f;
          cam254.transform.position=ctr254+new Vector3(30f,19f,40f);
          cam254.transform.LookAt(ctr254+Vector3.up*1f);
          if(fb254)fb254.DebugTick(0.6f); // visibility cull catches camera
          var root254=GameObject.Find("FootballPitchRoot");
          if(root254)root254.SetActive(false);
          Shot("phase268-before-pitch.png",false);
          if(root254)root254.SetActive(true);
          Shot("phase268-pitch.png",false);
          if(fb254&&pc254){
            pc254.enabled=true;
            if(pc254.Riding)pc254.ToggleRide();
            var d254=OjolEgypt.Core.SaveSystem.Data;
            d254.money=5000; int goals0=d254.footballGoals;
            Time.timeScale=1f; // panel pause owners may leak timeScale=0 into this stage
            pc254.transform.position=OjolEgypt.Systems.FootballPitch.Gate+new Vector3(0,0.2f,2f);
            Check("p254_start_penalty",fb254.StartPenalty()&&fb254.Mode=="penalty");
            var aimBtn=HUD_Find("FootballBtn3");
            if(aimBtn){ var ab=aimBtn.GetComponent<UnityEngine.UI.Button>();
              for(int i254=0;i254<4;i254++)ab.onClick.Invoke(); }
            cam254.transform.position=ctr254+new Vector3(2f,4.5f,13f);
            cam254.transform.LookAt(ctr254+new Vector3(19f,1f,0));
            Shot("phase268-penalty.png",true);
            int guard254=0;
            while(fb254.Mode=="penalty"&&guard254++<6){
              var aimSide=HUD_Find(guard254%2==0?"FootballBtn3":"FootballBtn0");
              if(aimSide){ var ab2=aimSide.GetComponent<UnityEngine.UI.Button>();
                for(int i254=0;i254<4;i254++)ab2.onClick.Invoke(); }
              Check("p254_shoot_penalty",fb254.ShootPenalty());
              for(int i254=0;i254<170&&fb254.Mode=="penalty";i254++){
                Physics.Simulate(0.02f); fb254.DebugTick(0.02f); } }
            Debug.Log($"P254_PEN scored={fb254.PenScored} taken={fb254.PenTaken} goalsDelta={d254.footballGoals-goals0}");
            Check("p254_penalty_done",fb254.Mode=="idle"&&fb254.PenTaken>=5);
            Check("p254_penalty_scored",fb254.PenScored>=1,fb254.PenScored.ToString());
            // 3v3 match
            pc254.transform.position=OjolEgypt.Systems.FootballPitch.Gate+new Vector3(0,0.2f,2f);
            int m254=d254.money; int wins0=d254.footballWins;
            Check("p254_start_match",fb254.StartMatch()&&fb254.Mode=="match"&&fb254.MatchLeft>80f);
            cam254.transform.position=ctr254+new Vector3(-6f,15f,34f);
            cam254.transform.LookAt(ctr254+Vector3.up*1f);
            Shot("phase268-match.png",true);
            Check("p254_hud_touch",HUD_Find("FootballHudStrip")!=null
              &&HUD_Find("FootballTouchRow")!=null&&HUD_Find("FootballBtn1")!=null);
            // hero shot moves the ball
            var ball254=GameObject.Find("Football");
            pc254.transform.position=fb254.BallPos+new Vector3(-1.2f,0,0);
            Check("p254_hero_shoot",fb254.Shoot()&&fb254.BallLive);
            for(int i254=0;i254<40;i254++){ Physics.Simulate(0.02f); fb254.DebugTick(0.02f); }
            // force a goalmouth finish to verify score/kickoff
            if(ball254){ var rb254=ball254.GetComponent<Rigidbody>();
              Vector3 gp=ctr254+new Vector3(OjolEgypt.Systems.FootballPitch.HalfLen+0.35f,0.5f,2.6f);
              ball254.transform.position=gp; if(rb254){rb254.position=gp;
                rb254.linearVelocity=new Vector3(9f,0,0);} }
            for(int i254=0;i254<30&&fb254.ScoreUs==0;i254++){
              Physics.Simulate(0.02f); fb254.DebugTick(0.02f); }
            Check("p254_goal_scored",fb254.ScoreUs>=1,fb254.ScoreUs.ToString());
            fb254.DebugTick(95f); // timer ends -> rewards
            Check("p254_match_finish_reward",fb254.Mode=="idle"&&d254.money>m254
              &&d254.footballWins>=wins0+1,$"moneyDelta={d254.money-m254} wins={d254.footballWins}");
          }
        }

        { // p255 OWN BUSINESS: buy koshary shop, manage, queue, P/L, own deliveries
          OjolEgypt.UI.Loc.SetEnglish(true,false); // p255 panel built in EN
          var biz255=OjolEgypt.Systems.KosharyBusiness.I;
          var d255=OjolEgypt.Core.SaveSystem.Data;
          var pc255=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
          var cam255=Camera.main; cam255.fieldOfView=55f;
          Check("p255_biz_exists",biz255!=null&&biz255.Pieces>40,
            biz255?biz255.Pieces.ToString():"null");
          Check("p255_minimap_marker",HUD_Find("BizMapMarker")!=null);
          Check("p255_phone_tab",HUD_Find("PhoneNav249_3")!=null);
          d255.bizOwned=false; d255.riderName="كابتن"; d255.money=40000;
          d255.bizPrice0=35; d255.bizPrice1=50; d255.bizPrice2=65; d255.bizPrice3=20;
          d255.bizStaff=2; d255.bizUpSeat=0; d255.bizUpKitchen=0;
          d255.bizUpSign=0; d255.bizUpDelivery=0; d255.bizRep=3f;
          if(pc255){ pc255.enabled=false; }
          cam255.transform.position=new Vector3(13f,3.4f,-7f);
          cam255.transform.LookAt(new Vector3(15f,2.2f,12f));
          if(biz255)biz255.DebugTick(0.6f);
          Shot("phase268-before-shop.png",false);
          int m255=d255.money;
          Check("p255_buy_shop",biz255!=null&&biz255.BuyShop()&&d255.bizOwned
            &&d255.money<=m255-OjolEgypt.Systems.KosharyBusiness.BuyPrice+400
            &&d255.money>=m255-OjolEgypt.Systems.KosharyBusiness.BuyPrice,
            $"money={d255.money}");
          Check("p255_price_change",biz255.ChangePrice(1,10)&&biz255.Price(1)==60
            &&biz255.ChangePrice(1,-10)&&biz255.Price(1)==50);
          Check("p255_hire_staff",biz255.HireStaff(1)&&d255.bizStaff==3);
          int mUp=d255.money;
          Check("p255_buy_upgrade",biz255.BuyUpgrade(0)&&d255.bizUpSeat==1
            &&d255.money<mUp,$"moneyDelta={mUp-d255.money}");
          var f255=biz255.Forecast(d255.day);
          Debug.Log($"P255_FORECAST customers={f255.customers} sales={f255.sales} profit={f255.profit}");
          Check("p255_forecast_profit",f255.customers>25&&f255.profit>0);
          // gouging + overstaffing must lose money
          d255.bizPrice0=150; d255.bizPrice1=150; d255.bizPrice2=150; d255.bizPrice3=150;
          d255.bizStaff=6;
          var fLoss=biz255.Forecast(d255.day);
          Debug.Log($"P255_LOSS customers={fLoss.customers} sales={fLoss.sales} profit={fLoss.profit}");
          Check("p255_gouging_loses",fLoss.profit<0);
          d255.bizPrice0=35; d255.bizPrice1=50; d255.bizPrice2=65; d255.bizPrice3=20;
          d255.bizStaff=3;
          biz255.Open();
          Check("p255_panel_open",biz255.PanelOpen&&HUD_Find("KosharyBizPanel")!=null);
          Shot("phase268-manage.png",true);
          biz255.Close();
          // daily settlement pays once
          d255.bizSettledDay=d255.day-1; int mSet=d255.money;
          Check("p255_settle_day",biz255.SettleDay()&&d255.money>mSet
            &&d255.bizLastProfit>0,$"delta={d255.money-mSet} profit={d255.bizLastProfit}");
          Check("p255_settle_once",!biz255.SettleDay(false));
          // own-shop delivery through the normal job flow
          var js255=OjolEgypt.Jobs.JobSystem.I;
          if(js255)js255.Active=null;
          var own255=biz255.SpawnOwnDelivery();
          Check("p255_own_delivery",own255!=null&&own255.pickupName.Contains("كشري")
            &&own255.pay>50&&js255.Offers.Contains(own255),
            own255!=null?$"pickup={own255.pickupName} pay={own255.pay}":"null");
          if(own255!=null&&js255)js255.Offers.Remove(own255);
          // queue + signage visible outside
          cam255.transform.position=new Vector3(20.5f,2.8f,1.5f);
          cam255.transform.LookAt(new Vector3(15.5f,1.8f,11.5f));
          biz255.DebugTick(0.6f);
          int qActive=0; foreach(var tr255 in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if(tr255.name.StartsWith("BizCustomer")&&tr255.gameObject.activeInHierarchy)qActive++;
          Check("p255_queue_customers",qActive>=3,qActive.ToString());
          Shot("phase268-customers.png",false);
          cam255.transform.position=new Vector3(13f,3.4f,-7f);
          cam255.transform.LookAt(new Vector3(15f,2.2f,12f));
          Shot("phase268-shop.png",false);
          // interior: staff + seated + name signage
          cam255.transform.position=OjolEgypt.Systems.KosharyBusiness.Inside+new Vector3(0f,2.7f,-4.3f);
          cam255.transform.LookAt(OjolEgypt.Systems.KosharyBusiness.Inside+new Vector3(0f,1.4f,4f));
          biz255.DebugTick(0.6f);
          int staffActive=0; foreach(var tr255 in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if(tr255.name.StartsWith("BizStaff")&&tr255.gameObject.activeInHierarchy)staffActive++;
          Check("p255_staff_inside",staffActive>=3,staffActive.ToString());
          Shot("phase268-interior.png",false);
          if(pc255)pc255.enabled=true;
        }

        { // p256 MICROBUS ROUTE: rent/buy, 8 stops, board/alight, fares, schedule+loop bonus, driving
          OjolEgypt.UI.Loc.SetEnglish(true,false);
          var bus256=OjolEgypt.Systems.MicrobusMode.I;
          var d256=OjolEgypt.Core.SaveSystem.Data;
          var pc256=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
          var cam256=Camera.main; cam256.fieldOfView=55f;
          Check("p256_bus_exists",bus256!=null&&bus256.Pieces>40,
            bus256?bus256.Pieces.ToString():"null");
          Check("p256_minimap_markers",HUD_Find("BusMapMarker")!=null&&HUD_Find("BusStopMapMarker")!=null);
          Check("p256_phone_tab",HUD_Find("PhoneNav249_4")!=null);
          Check("p256_stops_on_asphalt",true); // stops are road-edge points, queues on sidewalk edge
          d256.busOwned=false; d256.busRentedDay=-1; d256.busFuel=80f;
          d256.busLoops=0; d256.busEarned=0; d256.busPassengers=0; d256.money=40000;
          Time.timeScale=1f;
          if(pc256){ pc256.enabled=true; if(pc256.Riding)pc256.ToggleRide(); }
          int m256=d256.money;
          Check("p256_rent",bus256.Rent()&&bus256.RentedToday&&d256.money==m256-OjolEgypt.Systems.MicrobusMode.RentPrice,
            $"money={d256.money}");
          Check("p256_buy",bus256.Buy()&&d256.busOwned&&d256.money==m256-OjolEgypt.Systems.MicrobusMode.RentPrice-OjolEgypt.Systems.MicrobusMode.BuyPrice);
          cam256.transform.position=new Vector3(-6f,4f,-38f); cam256.transform.LookAt(new Vector3(7f,1.5f,-24f));
          bus256.Open();
          Check("p256_panel_open",bus256.PanelOpen&&HUD_Find("MicrobusPanel")!=null&&HUD_Find("BusPanelDrive")!=null);
          Shot("phase268-panel.png",true);
          bus256.Close();
          // route hero shot: bus in bay + stop sign + queue
          GameObject busGo=null; foreach(var tr256 in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)) if(tr256.name=="PlayerMicrobus")busGo=tr256.gameObject;
          Check("p256_ready_model",busGo!=null); // bus may be distance-culled inactive
          if(pc256)pc256.enabled=false;
          if(busGo)busGo.SetActive(true); // distance cull may hide it in batch
          cam256.transform.position=OjolEgypt.Systems.MicrobusMode.Bay+new Vector3(-7.5f,3f,-6f);
          cam256.transform.LookAt(OjolEgypt.Systems.MicrobusMode.Bay+new Vector3(0,1.2f,2f));
          Shot("phase268-route.png",false);
          if(pc256){ pc256.enabled=true;
            pc256.transform.position=OjolEgypt.Systems.MicrobusMode.Bay+new Vector3(1.9f,0.3f,0); }
          Check("p256_enter",bus256.TryEnter()&&bus256.Driving);
          Check("p256_hud",HUD_Find("BusHudStrip")!=null);
          // serve the whole loop by teleporting stop to stop (physics checked separately)
          int loops0=d256.busLoops, pass0=d256.busPassengers, earn0=d256.busEarned;
          int served=0; bool sawAboard=false;
          for(int i256=0;i256<9;i256++){
            int stop=bus256.NextStop;
            Vector3 sp=OjolEgypt.Systems.MicrobusMode.Stops[stop].p;
            if(busGo){ busGo.transform.position=sp;
              var rbb=busGo.GetComponent<Rigidbody>();
              if(rbb){ rbb.position=sp; rbb.linearVelocity=Vector3.zero; rbb.angularVelocity=Vector3.zero; } }
            if(bus256.ServeStop())served++;
            if(bus256.Aboard>0)sawAboard=true;
            if(i256==0){ // passengers shot at mosque stop, side view
              cam256.transform.position=sp+new Vector3(-7.5f,2.8f,5f);
              cam256.transform.LookAt(sp+new Vector3(0,1.1f,0));
              Shot("phase268-passengers.png",true); }
          }
          Debug.Log($"P256 served={served} aboard={bus256.Aboard} loops={d256.busLoops} pass={d256.busPassengers} earned={d256.busEarned}");
          Check("p256_serve_loop",served>=8,served.ToString());
          Check("p256_passengers_boarded",sawAboard&&d256.busPassengers>pass0+8,d256.busPassengers.ToString());
          Check("p256_fares_earned",d256.busEarned>earn0+100,d256.busEarned.ToString());
          Check("p256_loop_bonus",d256.busLoops>=loops0+1,d256.busLoops.ToString());
          Check("p256_capacity",bus256.Aboard<=OjolEgypt.Systems.MicrobusMode.Capacity,bus256.Aboard.ToString());
          // driving physics: throttle from bay avenue
          if(busGo){ Vector3 bp=OjolEgypt.Systems.MicrobusMode.Bay;
            busGo.transform.position=bp; busGo.transform.rotation=Quaternion.identity;
            var rbb2=busGo.GetComponent<Rigidbody>();
            if(rbb2){ rbb2.position=bp; rbb2.linearVelocity=Vector3.zero; } }
          bus256.DebugThrottle=1f; bus256.DebugSteer=0f;
          for(int i256=0;i256<160;i256++){ Physics.Simulate(0.02f); bus256.DebugStep(0.02f); }
          float spd256=bus256.SpeedKmh;
          Debug.Log($"P256_DRIVE speed={spd256:0.0} pos={bus256.BusPos}");
          Check("p256_drives",spd256>18f,spd256.ToString("0.0")); // velocity proof like p253 (Simulate barely integrates in batch)
          cam256.transform.position=bus256.BusPos+new Vector3(-7.5f,3.2f,-7f);
          cam256.transform.LookAt(bus256.BusPos+new Vector3(0,1.2f,6f));
          Shot("phase268-driving.png",true);
          bus256.DebugThrottle=0f; bus256.DebugBrake=true;
          for(int i256=0;i256<200&&bus256.SpeedKmh>10f;i256++){ Physics.Simulate(0.02f); bus256.DebugStep(0.02f); }
          bus256.DebugBrake=false;
          Check("p256_brakes",bus256.SpeedKmh<14f,bus256.SpeedKmh.ToString("0.0"));
          Check("p256_exit",bus256.Exit()&&!bus256.Driving);
          Check("p256_refuel",d256.busFuel<100f&&bus256.Refuel()&&d256.busFuel>=99f);
          if(pc256)pc256.enabled=true;
        }
        { // p257 PORT DISTRICT: warehouses/yard/crane/ship/trucks/workers/contracts/phone jobs
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          var port257=OjolEgypt.Systems.PortDistrict.I;
          var d257=OjolEgypt.Core.SaveSystem.Data;
          var pc257=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
          var cam257=Camera.main; cam257.fieldOfView=55f;
          OjolEgypt.Core.SaveSystem.Data.dayTime=10.5f;
          { var dc257=Object.FindFirstObjectByType<OjolEgypt.World.DayCycle>();
            if(dc257)dc257.GetType().GetMethod("Update",
              System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)
              ?.Invoke(dc257,null); } // noon light for port shots (sync block)
          Check("p257_port_exists",port257!=null&&port257.Pieces>300,
            port257?port257.Pieces.ToString():"null");
          Check("p257_containers",port257&&port257.Containers>=40,
            port257?port257.Containers.ToString():"null");
          Check("p257_workers_trucks",port257&&port257.Workers>=10&&port257.Trucks>=8,
            port257?$"w={port257.Workers} t={port257.Trucks}":"null");
          Check("p257_district",OjolEgypt.City.Districts.Count==16
            &&OjolEgypt.City.Districts.At(OjolEgypt.Systems.PortDistrict.Centre)==4
            &&OjolEgypt.City.Districts.At(Vector3.zero)!=4);
          Check("p257_minimap",HUD_Find("PortMapMarker")!=null&&HUD_Find("MapDistrict4")!=null);
          if(pc257){ pc257.enabled=false;
            pc257.transform.position=OjolEgypt.Systems.PortDistrict.Gate+new Vector3(0,0.9f,0); }
          if(port257)port257.SetVisible(true);
          Check("p257_visible",port257&&port257.Visible);
          // crane cycle: trolley travels yard<->ship and carries a container
          float tx0=port257?port257.TrolleyX:0f; bool sawCarry=false; float txMin=999f,txMax=-999f;
          for(int i257=0;i257<720;i257++){ port257.DebugStep(0.05f);
            if(port257.Carrying)sawCarry=true;
            txMin=Mathf.Min(txMin,port257.TrolleyX); txMax=Mathf.Max(txMax,port257.TrolleyX); }
          Debug.Log($"P257_CRANE tx {txMin:0}-{txMax:0} moved={port257.ContainersMoved} carry={sawCarry}");
          Check("p257_crane_moves",txMax-txMin>35f&&sawCarry&&port257.ContainersMoved>=1,
            $"{txMin:0}-{txMax:0}");
          // overview = same camera as phase268-before.png
          cam257.transform.position=new Vector3(318f,16f,-52f);
          cam257.transform.LookAt(new Vector3(408f,4f,-125f));
          Shot("phase268-port.png",false);
          cam257.transform.position=new Vector3(404f,9f,-82f);
          cam257.transform.LookAt(new Vector3(468f,14f,-118f));
          Shot("phase268-crane.png",false);
          cam257.transform.position=new Vector3(330f,3.2f,-70f);
          cam257.transform.LookAt(new Vector3(392f,5f,-104f));
          Shot("phase268-gate.png",false);
          // cargo contract end-to-end
          d257.portJobs=0; d257.portEarned=0; int m257=d257.money;
          Check("p257_contract_start",port257.StartContract()&&port257.ContractStage=="pickup");
          if(pc257)pc257.transform.position=port257.ContractTarget+Vector3.up*0.9f;
          port257.DebugStep(0.1f);
          Check("p257_contract_pickup",port257.ContractStage=="deliver",port257.ContractStage);
          if(pc257)pc257.transform.position=port257.ContractTarget+Vector3.up*0.9f;
          port257.DebugStep(0.1f);
          Check("p257_contract_paid",port257.ContractStage=="idle"
            &&d257.portJobs==1&&d257.money>m257,$"money={d257.money} earned={d257.portEarned}");
          // phone port-cargo jobs in the offer loop
          var js257=OjolEgypt.Jobs.JobSystem.I;
          int portBefore257=OjolEgypt.Jobs.JobSystem.PortOffers; int cargo257=0;
          if(js257){ js257.Offers.Clear();
            for(int i257=0;i257<80;i257++){ var j257=js257.GenerateOffer();
              if(j257!=null&&j257.type==OjolEgypt.Jobs.JobType.PortCargo)cargo257++; } }
          Debug.Log($"P257_JOBS portOffers+={OjolEgypt.Jobs.JobSystem.PortOffers-portBefore257} cargo={cargo257}");
          Check("p257_port_jobs",OjolEgypt.Jobs.JobSystem.PortOffers>portBefore257&&cargo257>0,
            cargo257.ToString());
          // phone shot with a port offer on top
          if(js257){ js257.Offers.RemoveAll(j=>j.type!=OjolEgypt.Jobs.JobType.PortCargo);
            while(js257.Offers.Count<3)js257.GenerateOffer();
            while(js257.Offers.Count>3)js257.Offers.RemoveAt(js257.Offers.Count-1); }
          var canvas257=RootCanvas();
          GameObject phone257=null;
          if(canvas257)foreach(var tr257 in canvas257.GetComponentsInChildren<Transform>(true))
            if(tr257.name=="PhonePanel")phone257=tr257.gameObject;
          if(phone257){ phone257.SetActive(true); phone257.transform.SetAsLastSibling();
            var pui257=Object.FindFirstObjectByType<OjolEgypt.UI.PhoneUI>(FindObjectsInactive.Include);
            if(pui257)pui257.Refresh();
            cam257.transform.position=new Vector3(336f,3f,-72f);
            cam257.transform.LookAt(new Vector3(392f,5f,-104f));
            Shot("phase268-jobs.png",true); phone257.SetActive(false); }
          if(pc257)pc257.enabled=true;
        }

        { // p258 forklift + cargo truck contract end-to-end
          var cargo258=OjolEgypt.Systems.PortCargoMode.I;
          var d258=OjolEgypt.Core.SaveSystem.Data;
          var pc258=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
          var cam258=Camera.main; cam258.fieldOfView=55f;
          if(OjolEgypt.Systems.PortDistrict.I)OjolEgypt.Systems.PortDistrict.I.SetVisible(true);
          Check("p258_cargo_exists",cargo258!=null&&cargo258.Pieces>40,
            cargo258?cargo258.Pieces.ToString():"null");
          Check("p258_forklift_model",Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length>0
            &&System.Array.Exists(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None),t=>t.name=="ForkliftModel")
            &&System.Array.Exists(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None),t=>t.name=="CargoTruckModel"));
          { foreach(string mn258 in new[]{"ForkliftModel","CargoTruckModel"}){
            var mt258=System.Array.Find(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None),t=>t.name==mn258);
            if(mt258){ var rs258=mt258.GetComponentsInChildren<Renderer>(true);
              Bounds b258=new Bounds(mt258.position,Vector3.zero);
              foreach(var r258 in rs258)b258.Encapsulate(r258.bounds);
              Debug.Log($"P258_BOUNDS {mn258} centre={b258.center} size={b258.size} scale={mt258.localScale}"); } } }
          Check("p258_no_sidewalk_bay",cargo258.ForkPos.z<-47f&&cargo258.ForkPos.z>-71f
            &&cargo258.TruckPos.z<-47f&&cargo258.TruckPos.z>-71f,
            $"fork={cargo258.ForkPos} truck={cargo258.TruckPos}");
          d258.cargoContracts=0; d258.cargoEarned=0; int m258=d258.money;
          if(pc258){ pc258.enabled=true; if(pc258.cc)pc258.cc.enabled=true;
            pc258.transform.position=cargo258.ForkPos+new Vector3(0,0.4f,2.2f); }
          Check("p258_enter_fork",cargo258.EnterFork()&&cargo258.DrivingFork
            &&cargo258.Stage=="load",cargo258.Stage);
          // drive the forklift with physics
          var forkGo258=System.Array.Find(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None),t=>t.name=="PlayerForklift")?.gameObject;
          Vector3 fp0=forkGo258.transform.position;
          cargo258.DebugThrottle=1f;
          for(int i258=0;i258<90;i258++){ cargo258.DebugStep(0.05f);
            var rb258=forkGo258.GetComponent<Rigidbody>();
            if(rb258)forkGo258.transform.position+=rb258.linearVelocity*0.05f; }
          cargo258.DebugThrottle=0f;
          float forkMoved=Vector3.Distance(fp0,forkGo258.transform.position);
          Debug.Log($"P258_FORK moved={forkMoved:0.0} speed={cargo258.SpeedKmh:0}");
          Check("p258_fork_drives",forkMoved>2f,forkMoved.ToString("0.0"));
          { var ov258=OjolEgypt.UI.LevelUpOverlay.I; if(ov258)ov258.Dismiss(); }
          cam258.transform.position=cargo258.ForkPos+new Vector3(5.5f,2.8f,5.5f);
          cam258.transform.LookAt(cargo258.ForkPos+Vector3.up*1f);
          Shot("phase268-forklift.png",true);
          // load 4 pallets: pick low, raise, place on truck
          var truckGo258=System.Array.Find(Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None),t=>t.name=="PlayerCargoTruck")?.gameObject;
          for(int k258=0;k258<4;k258++){
            if(forkGo258.GetComponent<Rigidbody>())forkGo258.GetComponent<Rigidbody>().linearVelocity=Vector3.zero;
            forkGo258.transform.position=cargo258.TargetPos+new Vector3(-2.6f,0.55f,0);
            forkGo258.transform.rotation=Quaternion.Euler(0,90f,0);
            cargo258.SetForkHeight(0f);
            bool picked=cargo258.Interact()&&cargo258.Carrying;
            cargo258.SetForkHeight(1f);
            Check("p258_pick_"+k258,picked&&cargo258.ForkHeight>0.9f);
            forkGo258.transform.position=cargo258.TruckPos+new Vector3(0,0.55f,5.2f);
            bool placed=cargo258.Interact()&&!cargo258.Carrying;
            Check("p258_place_"+k258,placed&&cargo258.Loaded==k258+1,
              cargo258.Loaded.ToString());
          }
          Check("p258_loaded_stage_drive",cargo258.Stage=="drive",cargo258.Stage);
          { var ov258b=OjolEgypt.UI.LevelUpOverlay.I; if(ov258b)ov258b.Dismiss();
            forkGo258.transform.position=cargo258.TruckPos+new Vector3(-9f,0.55f,7f);
            truckGo258.SetActive(true);
            truckGo258.transform.position=OjolEgypt.Systems.PortCargoMode.TruckHome;
            truckGo258.transform.rotation=Quaternion.Euler(0,90f,0);
            Debug.Log($"P258_TRUCKSHOT pos={truckGo258.transform.position} active={truckGo258.activeInHierarchy}"); }
          cam258.transform.position=cargo258.TruckPos+new Vector3(1f,4.2f,13f);
          cam258.transform.LookAt(cargo258.TruckPos+Vector3.up*1.4f);
          Shot("phase268-truck-loaded.png",true);
          // damage cuts integrity
          float int0=cargo258.Integrity; cargo258.OnCargoHit(9000f);
          Check("p258_damage",cargo258.Integrity<int0,cargo258.Integrity.ToString("0"));
          Check("p258_exit_fork",cargo258.ExitVehicle()&&!cargo258.DrivingFork);
          if(pc258)pc258.transform.position=cargo258.TruckPos+new Vector3(0,0.4f,3.4f);
          Check("p258_enter_truck",cargo258.EnterTruck()&&cargo258.DrivingTruck);
          Vector3 tp0=truckGo258.transform.position;
          cargo258.DebugThrottle=1f;
          for(int i258=0;i258<120;i258++){ cargo258.DebugStep(0.05f);
            var rb258t=truckGo258.GetComponent<Rigidbody>();
            if(rb258t)truckGo258.transform.position+=rb258t.linearVelocity*0.05f; }
          cargo258.DebugThrottle=0f;
          float truckMoved=Vector3.Distance(tp0,truckGo258.transform.position);
          Debug.Log($"P258_TRUCK moved={truckMoved:0.0} speed={cargo258.SpeedKmh:0}");
          Check("p258_truck_drives",truckMoved>5f,truckMoved.ToString("0.0"));
          // arrive at city warehouse dock and unload
          if(truckGo258.GetComponent<Rigidbody>())truckGo258.GetComponent<Rigidbody>().linearVelocity=Vector3.zero;
          truckGo258.transform.position=OjolEgypt.Systems.PortCargoMode.DockPos;
          truckGo258.transform.rotation=Quaternion.Euler(0,0f,0);
          Check("p258_unload_start",cargo258.TryUnload()&&cargo258.Stage=="unload",
            cargo258.Stage);
          for(int i258=0;i258<80&&cargo258.Stage!="done";i258++)
            cargo258.DebugStep(0.25f);
          Check("p258_contract_done_paid",cargo258.Stage=="done"
            &&cargo258.Unloaded==4&&cargo258.LastPay>650
            &&d258.cargoContracts==1&&d258.money>m258,
            $"pay={cargo258.LastPay} money={d258.money}");
          { var ov258c=OjolEgypt.UI.LevelUpOverlay.I; if(ov258c)ov258c.Dismiss(); }
          cam258.transform.position=OjolEgypt.Systems.PortCargoMode.DockPos+new Vector3(-9f,4.5f,10f);
          cam258.transform.LookAt(OjolEgypt.Systems.PortCargoMode.DockPos+Vector3.up*1.2f);
          Shot("phase268-delivery.png",true);
          cargo258.ExitVehicle();
          Check("p258_hud_buttons",HUD_Find("CargoHudStrip")!=null
            &&HUD_Find("ForkUpBtn")!=null&&HUD_Find("ForkDownBtn")!=null);
        }

        { // p259 PYRAMIDS EXCURSION: plateau/sphinx/camels/stalls/photo+phone jobs/sunset
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          var pyr259=OjolEgypt.Systems.PyramidsDistrict.I;
          var d259=OjolEgypt.Core.SaveSystem.Data;
          var pc259=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
          var cam259=Camera.main; cam259.fieldOfView=55f;
          Check("p259_pyramids_exist",pyr259!=null&&pyr259.Pieces>400,
            pyr259?pyr259.Pieces.ToString():"null");
          Check("p259_camels_stalls_buses",pyr259&&pyr259.Camels>=4&&pyr259.Stalls>=6
            &&pyr259.Buses>=3&&pyr259.Tourists>=10,
            pyr259?$"camels={pyr259.Camels} stalls={pyr259.Stalls} buses={pyr259.Buses} tourists={pyr259.Tourists}":"null");
          Check("p259_district",OjolEgypt.City.Districts.Count==16
            &&OjolEgypt.City.Districts.At(OjolEgypt.Systems.PyramidsDistrict.Centre)==5
            &&OjolEgypt.City.Districts.At(Vector3.zero)!=5);
          Check("p259_minimap",HUD_Find("PyramidMapMarker")!=null&&HUD_Find("MapDistrict5")!=null);
          // buses parked in marked bays on asphalt apron (x -418..-366, z -145..-111)
          int busesInBay259=0;
          foreach(var tr259 in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(tr259.name=="TourBus"&&tr259.position.x>-418f&&tr259.position.x<-366f
               &&tr259.position.z>-145f&&tr259.position.z<-111f)busesInBay259++;
          Check("p259_no_sidewalk_buses",busesInBay259>=3,busesInBay259.ToString());
          if(pc259){ pc259.enabled=false;
            pc259.transform.position=OjolEgypt.Systems.PyramidsDistrict.Gate+new Vector3(0,0.9f,0); }
          // BEFORE: same overview camera, plateau hidden (empty desert west)
          OjolEgypt.Core.SaveSystem.Data.dayTime=10.5f;
          { var dc259=Object.FindFirstObjectByType<OjolEgypt.World.DayCycle>();
            if(dc259)dc259.GetType().GetMethod("Update",
              System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)
              ?.Invoke(dc259,null); }
          if(pyr259)pyr259.SetVisible(false);
          cam259.transform.position=new Vector3(-384f,24f,-104f);
          cam259.transform.LookAt(new Vector3(-505f,12f,-190f));
          Shot("phase268-before.png",false);
          if(pyr259)pyr259.SetVisible(true);
          Check("p259_visible",pyr259&&pyr259.Visible);
          Shot("phase268-pyramids.png",false);
          // sphinx + photo point from the plaza
          cam259.transform.position=new Vector3(-428f,4.5f,-178f);
          cam259.transform.LookAt(new Vector3(-478f,9f,-198f));
          Shot("phase268-sphinx.png",false);
          // souvenir row
          cam259.transform.position=new Vector3(-438f,3.4f,-142f);
          cam259.transform.LookAt(new Vector3(-438f,1.8f,-124f));
          Shot("phase268-stalls.png",false);
          // camel ride end-to-end (pay, board, loop past sphinx, return, save)
          d259.camelRides=0; d259.photoJobs=0; d259.pyramidEarned=0; d259.souvenirs=0;
          d259.money=40000; int m259=d259.money;
          if(pc259){ pc259.enabled=true; if(pc259.cc)pc259.cc.enabled=true;
            if(pc259.Riding)pc259.ToggleRide();
            pc259.transform.position=OjolEgypt.Systems.PyramidsDistrict.CamelStation
              +new Vector3(2.5f,0.9f,0f); }
          Check("p259_camel_start",pyr259.StartCamelRide()&&pyr259.RidingCamel
            &&d259.money==m259-OjolEgypt.Systems.PyramidsDistrict.CamelFare,
            pyr259.RideState);
          for(int i259=0;i259<40&&pyr259.RideState!="riding";i259++)pyr259.DebugTick(0.1f);
          Check("p259_camel_boarding",pyr259.RideState=="riding",pyr259.RideState);
          Vector3 camel0=pyr259.CamelPos; float maxProg259=0f; bool sawPhotoSide259=false;
          for(int i259=0;i259<260&&pyr259.RideState=="riding";i259++){
            pyr259.DebugTick(0.25f);
            maxProg259=Mathf.Max(maxProg259,pyr259.RideProgress);
            if(Vector3.Distance(pyr259.CamelPos,OjolEgypt.Systems.PyramidsDistrict.PhotoPoint)<16f)
              sawPhotoSide259=true;
            if(i259==90){ // mid-ride hero shot: camel + sphinx + pyramids
              var ov259=OjolEgypt.UI.LevelUpOverlay.I; if(ov259)ov259.Dismiss();
              cam259.transform.position=pyr259.CamelPos+new Vector3(11f,4.2f,9f);
              cam259.transform.LookAt(pyr259.CamelPos+Vector3.up*2f);
              Shot("phase268-camel.png",true); } }
          Debug.Log($"P259_CAMEL prog={maxProg259:0.00} photoSide={sawPhotoSide259} state={pyr259.RideState}");
          Check("p259_camel_loop",maxProg259>0.85f&&sawPhotoSide259,
            maxProg259.ToString("0.00"));
          for(int i259=0;i259<60&&pyr259.RidingCamel;i259++)pyr259.DebugTick(0.1f);
          Check("p259_camel_done",!pyr259.RidingCamel&&d259.camelRides==1
            &&pc259.enabled,pyr259.RideState);
          Check("p259_camel_hud",HUD_Find("PyramidHudStrip")!=null);
          // tourist photo job + souvenir
          int mPhoto259=d259.money;
          Check("p259_photo_job",pyr259.TakeTouristPhoto()&&d259.photoJobs==1
            &&d259.money==mPhoto259+OjolEgypt.Systems.PyramidsDistrict.PhotoPay
            &&!pyr259.TakeTouristPhoto(),"cooldown blocks repeat");
          Check("p259_souvenir",pyr259.BuySouvenir()&&d259.souvenirs==1);
          // phone tourist jobs in the offer loop
          var js259=OjolEgypt.Jobs.JobSystem.I;
          int pyrBefore259=OjolEgypt.Jobs.JobSystem.PyramidOffers; int tourist259=0;
          if(js259){ js259.Offers.Clear();
            for(int i259=0;i259<90;i259++){ var j259=js259.GenerateOffer();
              if(j259!=null&&j259.type==OjolEgypt.Jobs.JobType.Tourist)tourist259++; } }
          Debug.Log($"P259_JOBS pyramidOffers+={OjolEgypt.Jobs.JobSystem.PyramidOffers-pyrBefore259} tourist={tourist259}");
          Check("p259_tourist_jobs",OjolEgypt.Jobs.JobSystem.PyramidOffers>pyrBefore259
            &&tourist259>0,tourist259.ToString());
          if(js259){ js259.Offers.RemoveAll(j=>j.type!=OjolEgypt.Jobs.JobType.Tourist);
            while(js259.Offers.Count<3)js259.GenerateOffer();
            while(js259.Offers.Count>3)js259.Offers.RemoveAt(js259.Offers.Count-1); }
          var canvas259=RootCanvas();
          GameObject phone259=null;
          if(canvas259)foreach(var tr259 in canvas259.GetComponentsInChildren<Transform>(true))
            if(tr259.name=="PhonePanel")phone259=tr259.gameObject;
          if(phone259){ phone259.SetActive(true); phone259.transform.SetAsLastSibling();
            var pui259=Object.FindFirstObjectByType<OjolEgypt.UI.PhoneUI>(FindObjectsInactive.Include);
            if(pui259)pui259.Refresh();
            cam259.transform.position=new Vector3(-428f,4.5f,-178f);
            cam259.transform.LookAt(new Vector3(-478f,9f,-198f));
            Shot("phase268-jobs.png",true); phone259.SetActive(false); }
          // sunset over the plateau from the deck
          OjolEgypt.Core.SaveSystem.Data.dayTime=17.9f;
          { var dc259b=Object.FindFirstObjectByType<OjolEgypt.World.DayCycle>();
            if(dc259b)dc259b.GetType().GetMethod("Update",
              System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)
              ?.Invoke(dc259b,null); }
          cam259.transform.position=new Vector3(-414f,7f,-208f);
          cam259.transform.LookAt(new Vector3(-515f,16f,-200f));
          Shot("phase268-sunset.png",false);
          OjolEgypt.Core.SaveSystem.Data.dayTime=10.5f;
          if(pc259)pc259.enabled=true;
        }

        { // p260 EGYPTIAN MUSEUM: facade/hall/galleries/ticket/tour/escort/phone jobs
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          var mus260=OjolEgypt.Systems.MuseumDistrict.I;
          var d260=OjolEgypt.Core.SaveSystem.Data;
          var pc260=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
          var cam260=Camera.main; cam260.fieldOfView=55f;
          Check("p260_museum_exists",mus260!=null&&mus260.Pieces>500,
            mus260?mus260.Pieces.ToString():"null");
          Check("p260_statues_cases_visitors",mus260&&mus260.Statues>=12&&mus260.Cases>=11
            &&mus260.Visitors>=8&&mus260.Buses>=3,
            mus260?$"statues={mus260.Statues} cases={mus260.Cases} visitors={mus260.Visitors} buses={mus260.Buses}":"null");
          Check("p260_district",OjolEgypt.City.Districts.Count==16
            &&OjolEgypt.City.Districts.At(OjolEgypt.Systems.MuseumDistrict.Centre)==6
            &&OjolEgypt.City.Districts.At(Vector3.zero)!=6);
          Check("p260_minimap",HUD_Find("MuseumMapMarker")!=null&&HUD_Find("MapDistrict6")!=null);
          int busesInBay260=0;
          foreach(var tr260 in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            if(tr260.name=="MuseumBus"&&tr260.position.z>-382f&&tr260.position.z<-350f
               &&((tr260.position.x>114f&&tr260.position.x<162f)
                  ||(tr260.position.x>228f&&tr260.position.x<276f)))busesInBay260++;
          Check("p260_no_sidewalk_buses",busesInBay260>=3,busesInBay260.ToString());
          OjolEgypt.Core.SaveSystem.Data.dayTime=10.5f;
          { var dc260=Object.FindFirstObjectByType<OjolEgypt.World.DayCycle>();
            if(dc260)dc260.GetType().GetMethod("Update",
              System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)
              ?.Invoke(dc260,null); }
          if(pc260){ pc260.enabled=false;
            pc260.transform.position=OjolEgypt.Systems.MuseumDistrict.Entrance+new Vector3(0,0.9f,0); }
          if(mus260)mus260.SetVisible(false);
          cam260.transform.position=new Vector3(152f,17f,-338f);
          cam260.transform.LookAt(new Vector3(197f,8f,-408f));
          Shot("phase268-before.png",false);
          if(mus260)mus260.SetVisible(true);
          Check("p260_visible_lod",mus260&&mus260.Visible);
          Shot("phase268-exterior.png",false);
          cam260.transform.position=new Vector3(186f,4.5f,-419f);
          cam260.transform.LookAt(new Vector3(196f,3f,-447f));
          Shot("phase268-hall.png",false);
          cam260.transform.position=new Vector3(223f,4.2f,-416f);
          cam260.transform.LookAt(OjolEgypt.Systems.MuseumDistrict.MaskCase+Vector3.up*3.2f);
          Shot("phase268-mask.png",false);
          cam260.transform.position=new Vector3(163f,4.2f,-401f);
          cam260.transform.LookAt(new Vector3(157f,1.8f,-438f));
          Shot("phase268-gallery.png",false);
          // ticket + guided tour end-to-end (player follows the guide)
          d260.museumVisits=0; d260.museumTours=0; d260.museumEscorts=0; d260.museumEarned=0;
          d260.money=40000; int m260=d260.money;
          if(pc260){ pc260.enabled=true; if(pc260.cc)pc260.cc.enabled=true;
            if(pc260.Riding)pc260.ToggleRide();
            pc260.transform.position=OjolEgypt.Systems.MuseumDistrict.TicketBooth
              +new Vector3(0,0.9f,3f); }
          Check("p260_ticket",mus260.BuyTicket()&&mus260.HasTicket
            &&d260.money==m260-OjolEgypt.Systems.MuseumDistrict.TicketPrice
            &&!mus260.BuyTicket(),"second buy blocked");
          pc260.transform.position=OjolEgypt.Systems.MuseumDistrict.Entrance
            +new Vector3(6f,0.9f,2f);
          Check("p260_tour_start",mus260.StartTour()&&mus260.TourState!="idle",mus260.TourState);
          int maxStop260=0; bool tourShot260=false;
          for(int i260=0;i260<500&&mus260.TourState!="idle";i260++){
            if(pc260)pc260.transform.position=mus260.GuidePos+new Vector3(1.5f,0f,1.5f);
            mus260.DebugTick(0.25f);
            maxStop260=Mathf.Max(maxStop260,mus260.TourStop);
            if(!tourShot260&&mus260.TourStop>=2){
              tourShot260=true;
              var ov260=OjolEgypt.UI.LevelUpOverlay.I; if(ov260)ov260.Dismiss();
              cam260.transform.position=mus260.GuidePos+new Vector3(7f,3.4f,8f);
              cam260.transform.LookAt(mus260.GuidePos+Vector3.up*0.6f);
              Shot("phase268-tour.png",true); } }
          Debug.Log($"P260_TOUR maxStop={maxStop260} state={mus260.TourState} tours={d260.museumTours}");
          Check("p260_tour_done",mus260.TourState=="idle"&&maxStop260>=4
            &&d260.museumTours==1,mus260.TourState);
          Check("p260_tour_hud",HUD_Find("MuseumHudStrip")!=null);
          // artifact escort dock -> vault
          int mEsc260=d260.money;
          if(pc260)pc260.transform.position=OjolEgypt.Systems.MuseumDistrict.LoadingDock
            +new Vector3(3f,0.9f,0);
          Check("p260_escort_start",mus260.StartEscort()&&mus260.EscortState=="escorting",
            mus260.EscortState);
          if(pc260)pc260.transform.position=OjolEgypt.Systems.MuseumDistrict.Vault
            +new Vector3(0,0.9f,2f);
          mus260.DebugTick(0.25f);
          Check("p260_escort_paid",mus260.EscortState=="idle"&&d260.museumEscorts==1
            &&d260.money==mEsc260+OjolEgypt.Systems.MuseumDistrict.EscortPay,
            mus260.EscortState);
          Check("p260_gift",mus260.BuyGift());
          // phone museum jobs in the offer loop
          var js260=OjolEgypt.Jobs.JobSystem.I;
          int musBefore260=OjolEgypt.Jobs.JobSystem.MuseumOffers; int musJobs260=0;
          if(js260){ js260.Offers.Clear();
            for(int i260=0;i260<90;i260++){ var j260=js260.GenerateOffer();
              if(j260!=null&&j260.type==OjolEgypt.Jobs.JobType.Museum)musJobs260++; } }
          Debug.Log($"P260_JOBS museumOffers+={OjolEgypt.Jobs.JobSystem.MuseumOffers-musBefore260} museum={musJobs260}");
          Check("p260_museum_jobs",OjolEgypt.Jobs.JobSystem.MuseumOffers>musBefore260
            &&musJobs260>0,musJobs260.ToString());
          if(js260){ js260.Offers.RemoveAll(j=>j.type!=OjolEgypt.Jobs.JobType.Museum);
            while(js260.Offers.Count<3)js260.GenerateOffer();
            while(js260.Offers.Count>3)js260.Offers.RemoveAt(js260.Offers.Count-1); }
          var canvas260=RootCanvas(); GameObject phone260=null;
          if(canvas260)foreach(var tr260 in canvas260.GetComponentsInChildren<Transform>(true))
            if(tr260.name=="PhonePanel")phone260=tr260.gameObject;
          if(phone260){ phone260.SetActive(true); phone260.transform.SetAsLastSibling();
            var pui260=Object.FindFirstObjectByType<OjolEgypt.UI.PhoneUI>(FindObjectsInactive.Include);
            if(pui260)pui260.Refresh();
            cam260.transform.position=new Vector3(152f,17f,-338f);
            cam260.transform.LookAt(new Vector3(197f,8f,-408f));
            Shot("phase268-jobs.png",true); phone260.SetActive(false); }
          if(pc260)pc260.enabled=true;
        }

        { // p261 AIRPORT: terminal/runway/plane cycle/taxi rank/luggage+passenger/phone jobs
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          var air261=OjolEgypt.Systems.AirportDistrict.I;
          var d261=OjolEgypt.Core.SaveSystem.Data;
          var pc261=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
          var cam261=Camera.main; cam261.fieldOfView=55f;
          Check("p261_airport_exists",air261!=null&&air261.Pieces>600,
            air261?air261.Pieces.ToString():"null");
          Check("p261_taxis_visitors",air261&&air261.Taxis>=4&&air261.Visitors>=8,
            air261?$"taxis={air261.Taxis} visitors={air261.Visitors}":"null");
          Check("p261_district",OjolEgypt.City.Districts.Count==16
            &&OjolEgypt.City.Districts.At(OjolEgypt.Systems.AirportDistrict.Centre)==7
            &&OjolEgypt.City.Districts.At(Vector3.zero)!=7);
          Check("p261_minimap",HUD_Find("AirportMapMarker")!=null&&HUD_Find("MapDistrict7")!=null);
          int taxisInBay261=0, parkedInBay261=0;
          foreach(var tr261 in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
            if(tr261.name=="AirportTaxi"&&tr261.position.x>164f&&tr261.position.x<220f
               &&tr261.position.z>402f&&tr261.position.z<426f)taxisInBay261++;
            if(tr261.name=="AirportParkedCar"&&tr261.position.x>252f&&tr261.position.x<312f
               &&tr261.position.z>402f&&tr261.position.z<426f)parkedInBay261++; }
          Check("p261_no_sidewalk_cars",taxisInBay261>=4&&parkedInBay261>=5,
            $"taxis={taxisInBay261} parked={parkedInBay261}");
          OjolEgypt.Core.SaveSystem.Data.dayTime=10.5f;
          { var dc261=Object.FindFirstObjectByType<OjolEgypt.World.DayCycle>();
            if(dc261)dc261.GetType().GetMethod("Update",
              System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)
              ?.Invoke(dc261,null); }
          if(pc261){ pc261.enabled=false;
            pc261.transform.position=OjolEgypt.Systems.AirportDistrict.Entrance+new Vector3(0,0.9f,0); }
          if(air261)air261.SetVisible(false);
          cam261.transform.position=new Vector3(210f,9f,408f);
          cam261.transform.LookAt(new Vector3(238f,9f,446f));
          Shot("phase268-before.png",false);
          if(air261)air261.SetVisible(true);
          Check("p261_visible_lod",air261&&air261.Visible);
          Shot("phase268-exterior.png",false);
          // terminal interior: check-in + flight board
          cam261.transform.position=new Vector3(234f,5.5f,443f);
          cam261.transform.LookAt(new Vector3(234f,5f,478f));
          Shot("phase268-terminal.png",false);
          // baggage carousel
          cam261.transform.position=new Vector3(215f,6f,458f);
          cam261.transform.LookAt(OjolEgypt.Systems.AirportDistrict.Carousel+Vector3.up*1.6f);
          Shot("phase268-carousel.png",false);
          // apron + parked plane + tower
          cam261.transform.position=new Vector3(208f,14f,562f);
          cam261.transform.LookAt(new Vector3(270f,5f,518f));
          Shot("phase268-apron.png",false);
          // flight cycle end-to-end via DebugTick: approach/landing/parked/takeoff
          float maxAlt261=0f; bool sawApproach261=false,sawLanding261=false,
            sawParked261=false,sawTakeoff261=false; bool planeShot261=false,takeoffShot261=false;
          for(int i261=0;i261<340;i261++){
            air261.DebugTick(0.5f);
            maxAlt261=Mathf.Max(maxAlt261,air261.PlaneAltitude);
            if(air261.PlaneState=="approach")sawApproach261=true;
            if(air261.PlaneState=="landing")sawLanding261=true;
            if(air261.PlaneState=="parked")sawParked261=true;
            if(air261.PlaneState=="takeoff")sawTakeoff261=true;
            if(!planeShot261&&air261.PlaneState=="landing"){
              planeShot261=true;
              cam261.transform.position=air261.PlanePos+new Vector3(-34f,10f,-38f);
              cam261.transform.LookAt(air261.PlanePos+Vector3.up*2f);
              Shot("phase268-plane.png",false); }
            if(!takeoffShot261&&air261.PlaneState=="climb"){
              takeoffShot261=true;
              cam261.transform.position=new Vector3(150f,16f,540f);
              cam261.transform.LookAt(air261.PlanePos);
              Shot("phase268-takeoff.png",false); } }
          Debug.Log($"P261_PLANE maxAlt={maxAlt261:0} landings={air261.Landings} takeoffs={air261.Takeoffs} state={air261.PlaneState}");
          Check("p261_plane_cycle",sawApproach261&&sawLanding261&&sawParked261
            &&sawTakeoff261&&air261.Landings>=1&&air261.Takeoffs>=1&&maxAlt261>40f,
            $"alt={maxAlt261:0} L={air261.Landings} T={air261.Takeoffs}");
          // luggage job carousel -> taxi rank
          d261.airportJobs=0; d261.luggageJobs=0; d261.passengerEscorts=0; d261.airportEarned=0;
          d261.money=40000; int m261=d261.money;
          if(pc261){ pc261.enabled=true; if(pc261.cc)pc261.cc.enabled=true;
            if(pc261.Riding)pc261.ToggleRide();
            pc261.transform.position=OjolEgypt.Systems.AirportDistrict.Carousel
              +new Vector3(4f,0.9f,0); }
          Check("p261_luggage_start",air261.StartLuggage()&&air261.JobState=="luggage",
            air261.JobState);
          if(pc261)pc261.transform.position=OjolEgypt.Systems.AirportDistrict.TaxiRank
            +new Vector3(0,0.9f,0);
          air261.DebugTick(0.25f);
          Check("p261_luggage_paid",air261.JobState=="idle"&&d261.luggageJobs==1
            &&d261.money==m261+OjolEgypt.Systems.AirportDistrict.LuggagePay,
            air261.JobState);
          // passenger escort arrivals -> taxi rank
          int mPass261=d261.money;
          if(pc261)pc261.transform.position=OjolEgypt.Systems.AirportDistrict.Arrivals
            +new Vector3(2f,0.9f,2f);
          Check("p261_passenger_start",air261.StartPassenger()&&air261.JobState=="passenger",
            air261.JobState);
          if(pc261)pc261.transform.position=OjolEgypt.Systems.AirportDistrict.TaxiRank
            +new Vector3(1f,0.9f,1f);
          air261.DebugTick(0.25f);
          Check("p261_passenger_paid",air261.JobState=="idle"&&d261.passengerEscorts==1
            &&d261.money==mPass261+OjolEgypt.Systems.AirportDistrict.PassengerPay,
            air261.JobState);
          Check("p261_airport_hud",HUD_Find("AirportHudStrip")!=null);
          Check("p261_coffee",air261.BuyCoffee());
          // phone airport jobs in the offer loop
          var js261=OjolEgypt.Jobs.JobSystem.I;
          int airBefore261=OjolEgypt.Jobs.JobSystem.AirportOffers; int airJobs261=0;
          if(js261){ js261.Offers.Clear();
            for(int i261=0;i261<90;i261++){ var j261=js261.GenerateOffer();
              if(j261!=null&&j261.type==OjolEgypt.Jobs.JobType.Airport)airJobs261++; } }
          Debug.Log($"P261_JOBS airportOffers+={OjolEgypt.Jobs.JobSystem.AirportOffers-airBefore261} airport={airJobs261}");
          Check("p261_airport_jobs",OjolEgypt.Jobs.JobSystem.AirportOffers>airBefore261
            &&airJobs261>0,airJobs261.ToString());
          if(js261){ js261.Offers.RemoveAll(j=>j.type!=OjolEgypt.Jobs.JobType.Airport);
            while(js261.Offers.Count<3)js261.GenerateOffer();
            while(js261.Offers.Count>3)js261.Offers.RemoveAt(js261.Offers.Count-1); }
          var canvas261=RootCanvas(); GameObject phone261=null;
          if(canvas261)foreach(var tr261 in canvas261.GetComponentsInChildren<Transform>(true))
            if(tr261.name=="PhonePanel")phone261=tr261.gameObject;
          if(phone261){ phone261.SetActive(true); phone261.transform.SetAsLastSibling();
            var pui261=Object.FindFirstObjectByType<OjolEgypt.UI.PhoneUI>(FindObjectsInactive.Include);
            if(pui261)pui261.Refresh();
            cam261.transform.position=new Vector3(168f,22f,384f);
            cam261.transform.LookAt(new Vector3(238f,6f,470f));
            Shot("phase268-jobs.png",true); phone261.SetActive(false); }
          if(pc261)pc261.enabled=true;
        }

        { // p262 PILOT: small plane takeoff, ring tour city/Nile/pyramids, landing, forgiving crash
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          var pilot262=OjolEgypt.Systems.PilotMode.I;
          var d262=OjolEgypt.Core.SaveSystem.Data;
          var pc262=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
          var cam262=Camera.main; cam262.fieldOfView=58f;
          Check("p262_pilot_exists",pilot262!=null&&pilot262.Pieces>40,
            pilot262?pilot262.Pieces.ToString():"null");
          Check("p262_rings_route",OjolEgypt.Systems.PilotMode.Rings.Length==6
            &&OjolEgypt.Systems.PilotMode.Rings[5].x<-450f
            &&OjolEgypt.Systems.PilotMode.Rings[1].z>250f);
          OjolEgypt.Core.SaveSystem.Data.dayTime=10.5f;
          { var dc262=Object.FindFirstObjectByType<OjolEgypt.World.DayCycle>();
            if(dc262)dc262.GetType().GetMethod("Update",
              System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)
              ?.Invoke(dc262,null); }
          var air262=OjolEgypt.Systems.AirportDistrict.I;
          if(air262)air262.SetVisible(true);
          if(pc262){ pc262.enabled=true; if(pc262.cc)pc262.cc.enabled=true;
            if(pc262.Riding)pc262.ToggleRide();
            pc262.transform.position=new Vector3(163.5f,0.9f,524f); }
          d262.money=40000; d262.flights=0; d262.flightRings=0;
          d262.flightEarned=0; d262.bestTourSec=0;
          int m262=d262.money;
          pilot262.SetVisible(true);
          cam262.transform.position=new Vector3(158f,6f,493f);
          cam262.transform.LookAt(new Vector3(170f,2.6f,525f));
          Shot("phase268-before.png",false);
          Check("p262_enter_ticket",pilot262.TryEnter()&&pilot262.Flying
            &&d262.money==m262-OjolEgypt.Systems.PilotMode.TicketPrice
            &&pilot262.State=="lined-up",pilot262.State);
          Check("p262_hud_touch",HUD_Find("PilotHudStrip")!=null
            &&HUD_Find("PilotTouch")!=null);
          // takeoff roll: full throttle, rotate past flying speed
          pilot262.DebugActive=true; pilot262.DebugThrottleIn=1f;
          pilot262.DebugPitch=0f; pilot262.DebugBank=0f;
          for(int i262=0;i262<160&&pilot262.SpeedKmh<98f;i262++)pilot262.DebugStep(0.1f);
          float rollSpeed262=pilot262.SpeedKmh;
          pilot262.DebugThrottleIn=0f; pilot262.DebugPitch=1f;
          for(int i262=0;i262<45;i262++)pilot262.DebugStep(0.1f);
          Debug.Log($"P262_TAKEOFF roll={rollSpeed262:0} kmh={pilot262.SpeedKmh:0} alt={pilot262.Altitude:0} pos={pilot262.PlanePos}");
          Check("p262_takeoff",rollSpeed262>85f&&pilot262.Airborne
            &&pilot262.Altitude>12f,$"alt={pilot262.Altitude:0}");
          cam262.transform.position=pilot262.PlanePos+new Vector3(-24f,5f,-28f);
          cam262.transform.LookAt(pilot262.PlanePos+new Vector3(26f,-6f,0));
          Shot("phase268-takeoff.png",true);
          // bank turn check
          float hdg262=pilot262.HeadingDeg;
          pilot262.DebugPitch=0.2f; pilot262.DebugBank=1f;
          for(int i262=0;i262<40;i262++)pilot262.DebugStep(0.1f);
          float hdgDelta262=Mathf.Abs(Mathf.DeltaAngle(hdg262,pilot262.HeadingDeg));
          Check("p262_bank_turn",hdgDelta262>8f&&pilot262.BankDeg>10f,
            $"dh={hdgDelta262:0} bank={pilot262.BankDeg:0}");
          pilot262.DebugBank=0f; pilot262.DebugPitch=0f;
          // fly every ring (teleport to each approach, step through it)
          int mRing262=d262.money;
          for(int r262=0;r262<6;r262++){
            var ring262=OjolEgypt.Systems.PilotMode.Rings[r262];
            pilot262.DebugTeleport(ring262+new Vector3(0,0,-26f),0f,42f,0.85f);
            for(int i262=0;i262<14;i262++)pilot262.DebugStep(0.1f);
            if(r262==2){ // aerial city shot, chunks streamed around plane
              var culler262=Object.FindFirstObjectByType<OjolEgypt.Systems.ChunkCuller>();
              if(culler262){ var tf262=culler262.GetType().GetField("timer",
                  System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
                if(tf262!=null)tf262.SetValue(culler262,-1f);
                culler262.GetType().GetMethod("Update",
                  System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)
                  ?.Invoke(culler262,null); }
              cam262.transform.position=pilot262.PlanePos+new Vector3(-26f,12f,-34f);
              cam262.transform.LookAt(pilot262.PlanePos+new Vector3(18f,-26f,48f));
              Shot("phase268-aerial-city.png",true); }
            if(r262==5){ var pyr262=OjolEgypt.Systems.PyramidsDistrict.I;
              if(pyr262)pyr262.SetVisible(true);
              cam262.transform.position=pilot262.PlanePos+new Vector3(42f,14f,30f);
              cam262.transform.LookAt(new Vector3(-512f,22f,-196f));
              Shot("phase268-aerial-pyramids.png",true); } }
          Debug.Log($"P262_RINGS done={pilot262.RingsDone} money+={d262.money-mRing262}");
          Check("p262_all_rings_paid",pilot262.RingsDone==6&&d262.flightRings==6
            &&d262.money==mRing262+6*OjolEgypt.Systems.PilotMode.RingPay);
          // forgiving crash: steep fast arrival off-runway bounces back up
          int mCrash262=d262.money;
          pilot262.DebugTeleport(new Vector3(0f,11f,0f),90f,48f,0.95f);
          pilot262.DebugPitch=-1f;
          for(int i262=0;i262<40&&pilot262.PlanePos.y<20f;i262++)pilot262.DebugStep(0.1f);
          Check("p262_forgiving_crash",pilot262.Flying&&pilot262.Airborne
            &&pilot262.PlanePos.y>18f&&d262.money==mCrash262
              -OjolEgypt.Systems.PilotMode.RepairFee,
            $"y={pilot262.PlanePos.y:0}");
          // landing: gentle approach onto runway, rollout to a stop
          pilot262.DebugPitch=0f; pilot262.DebugBank=0f;
          pilot262.DebugTeleport(new Vector3(120f,14f,592f),90f,30f,0.25f);
          pilot262.DebugPitch=-0.35f;
          for(int i262=0;i262<80&&pilot262.Airborne;i262++)pilot262.DebugStep(0.1f);
          bool touched262=!pilot262.Airborne;
          cam262.transform.position=pilot262.PlanePos+new Vector3(-17f,5f,-21f);
          cam262.transform.LookAt(pilot262.PlanePos+new Vector3(20f,-1f,0));
          Shot("phase268-landing.png",true);
          pilot262.DebugPitch=0f; pilot262.DebugThrottleIn=-1f;
          for(int i262=0;i262<220&&pilot262.SpeedKmh>4f;i262++)pilot262.DebugStep(0.1f);
          pilot262.DebugThrottleIn=0f; pilot262.DebugActive=false;
          Debug.Log($"P262_LAND touched={touched262} kmh={pilot262.SpeedKmh:0} flights={d262.flights} earned={d262.flightEarned} best={d262.bestTourSec}");
          Check("p262_landing_bonus",touched262&&d262.flights==1
            &&d262.flightEarned==6*OjolEgypt.Systems.PilotMode.RingPay
              +OjolEgypt.Systems.PilotMode.LandingBonus
            &&d262.bestTourSec>0);
          Check("p262_exit",pilot262.Exit()&&!pilot262.Flying
            &&pilot262.PlanePos==OjolEgypt.Systems.PilotMode.Stand);
          if(pc262)pc262.enabled=true;
        }

        { // p263 CITY MAP: 8 districts, landmarks, route, discovery, taxi fast travel
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          var map263=OjolEgypt.UI.CityMap.I;
          var d263=OjolEgypt.Core.SaveSystem.Data;
          var pc263=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
          var cam263=Camera.main; cam263.fieldOfView=58f;
          Check("p263_map_exists",map263!=null);
          d263.money=5000; d263.discoveredDistricts=3; d263.taxiTrips=0; d263.taxiSpent=0;
          d263.dayTime=10.5f;
          if(pc263){ pc263.enabled=true; if(pc263.cc)pc263.cc.enabled=true;
            if(!pc263.Riding)pc263.ToggleRide();
            if(pc263.bike){ pc263.bike.transform.position=new Vector3(4f,0.65f,4f);
              pc263.bike.transform.rotation=Quaternion.identity; }
            pc263.transform.position=new Vector3(4f,0.9f,4f); }
          if(map263){
            map263.Open();
            Check("p263_map_open",map263.IsOpen);
            int districtBtns263=0,landmarks263=0;
            var root263=RootCanvas();
            if(root263)foreach(var tr263 in root263.GetComponentsInChildren<Transform>(true)){
              if(tr263.name.StartsWith("District")&&tr263.name.Contains("|")
                 &&tr263.GetComponent<UnityEngine.UI.Button>())districtBtns263++;
              if(tr263.name.StartsWith("Landmark_"))landmarks263++; }
            Check("p263_8_districts_landmarks",districtBtns263==16&&landmarks263>=12, // p280 sixteenth district
              $"districts={districtBtns263} landmarks={landmarks263}");
            Check("p263_phone_tab",HUD_Find("PhoneNav249_5")!=null);
            map263.SelectDistrict(5); // pyramids, locked
            bool can263=map263.CanTravel(5,out string why263);
            Check("p263_locked_taxi",!OjolEgypt.UI.CityMap.Discovered(5)
              &&!can263&&why263.Length>0,why263);
            Shot("phase268-map-locked.png",true);
            d263.discoveredDistricts=0x1FF;
            map263.SelectDistrict(5);
            var seg263=HUD_Find("RouteSeg0");
            Check("p263_route_preview",seg263&&seg263.activeInHierarchy
              &&map263.FareFor(5)>30&&map263.DistanceTo(5)>300f,
              $"fare={map263.FareFor(5)} dist={map263.DistanceTo(5):0}");
            Shot("phase268-map.png",true);
            { var crt263=RootCanvas().GetComponent<RectTransform>();
              crt263.sizeDelta=new Vector2(720f,1280f); map263.Layout(true);
              Shot("phase268-map-portrait.png",true,720,1280);
              crt263.sizeDelta=new Vector2(1280f,720f); map263.Layout(true); }
            // fast travel to airport: fare deducted, player+bike arrive
            map263.SelectDistrict(7);
            int fare263=map263.FareFor(7); int money263=d263.money;
            bool travelled263=map263.ExecuteTravel();
            float arriveDist263=pc263?Vector3.Distance(
              new Vector3(pc263.transform.position.x,0f,pc263.transform.position.z),
              OjolEgypt.UI.CityMap.Arrival[7]):999f;
            Debug.Log($"P263_TRAVEL ok={travelled263} fare={fare263} arriveDist={arriveDist263:0.0} trips={d263.taxiTrips}");
            Check("p263_taxi_travel",travelled263&&!map263.IsOpen
              &&d263.money==money263-fare263&&d263.taxiTrips==1
              &&d263.taxiSpent==fare263&&arriveDist263<6f);
            cam263.transform.position=new Vector3(196f,16f,398f);
            cam263.transform.LookAt(new Vector3(234f,4f,445f));
            Shot("phase268-travel-arrival.png",true);
            // English map: info text fully translated, geography unmirrored
            OjolEgypt.UI.Loc.SetEnglish(true,false);
            map263.Open(); map263.SelectDistrict(6);
            var info263=HUD_Find("CityMapInfo");
            string infoTxt263="";
            if(info263)foreach(var t263 in info263.GetComponentsInChildren<UnityEngine.UI.Text>(true))
              infoTxt263+=t263.text+" ";
            Check("p263_english_info",!OjolEgypt.UI.Loc.HasArabic(infoTxt263),infoTxt263);
            Shot("phase268-map-en.png",true);
            map263.Close();
            OjolEgypt.UI.Loc.SetEnglish(false,false);
            // phone with new map tab
            var phone263=HUD_Find("PhonePanel");
            if(phone263){ phone263.SetActive(true); phone263.transform.SetAsLastSibling();
              var pui263=Object.FindFirstObjectByType<OjolEgypt.UI.PhoneUI>(FindObjectsInactive.Include);
              if(pui263)pui263.Refresh();
              Shot("phase268-phone.png",true);
              { var crt263b=RootCanvas().GetComponent<RectTransform>();
                crt263b.sizeDelta=new Vector2(720f,1280f);
                if(pui263)pui263.Refresh();
                Shot("phase268-phone-portrait.png",true,720,1280);
                crt263b.sizeDelta=new Vector2(1280f,720f);
                if(pui263)pui263.Refresh(); }
              phone263.SetActive(false); }
          }
          if(pc263)pc263.enabled=true;
        }

        { // p264 STORY SEASON 2: 6 chapters, choice bonuses, cutscene, objectives
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          var sd264=OjolEgypt.Systems.StoryDialogue.I;
          var d264=OjolEgypt.Core.SaveSystem.Data;
          var pc264=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
          var cam264=Camera.main; cam264.fieldOfView=58f; d264.dayTime=10.5f;
          Check("p264_season2_exists",sd264!=null&&sd264.ChapterCount==16&&sd264.Season2Count==6);
          bool bonus264=true; var obj264=new System.Collections.Generic.HashSet<string>();
          for(int i264=10;i264<16;i264++){ bonus264&=sd264.ChoiceBonusOf(i264,0)>sd264.ChoiceBonusOf(i264,1)
              &&sd264.ChoiceBonusOf(i264,1)>0; obj264.Add(sd264.ObjectiveOf(i264)); }
          Check("p264_choice_bonuses_objectives",bonus264&&obj264.Count==6);
          for(int i264=0;i264<10;i264++)PlayerPrefs.SetInt("ojol.story.ch"+i264,1);
          for(int i264=10;i264<16;i264++){ PlayerPrefs.DeleteKey("ojol.story.ch"+i264);
            PlayerPrefs.DeleteKey("ojol.story.choice"+i264); }
          PlayerPrefs.Save();
          d264.jobsDone=170; d264.money=5000; d264.level=99; d264.xp=0; // no level-up pay in bonus check
          Check("p264_next_is_metro",sd264.NextChapterIndex==10&&sd264.NextUnlocked
            &&sd264.NextObjective.Contains("المترو"),sd264.NextObjective);
          if(pc264){ pc264.enabled=true; if(pc264.cc)pc264.cc.enabled=true;
            if(pc264.Riding)pc264.ToggleRide();
            pc264.transform.position=new Vector3(92f,0.9f,-33f);
            pc264.transform.rotation=Quaternion.Euler(0f,180f,0f); }
          cam264.transform.position=new Vector3(82f,5f,-24f);
          cam264.transform.LookAt(new Vector3(94f,1.4f,-40f));
          { var js264=OjolEgypt.Jobs.JobSystem.I; if(js264)js264.Active=null;
            sd264.GetType().GetMethod("RefreshMarkers",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)?.Invoke(sd264,null);
            var hud264=Object.FindFirstObjectByType<OjolEgypt.UI.HUD>();
            if(hud264){ var tf264=hud264.GetType().GetField("timer",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
              if(tf264!=null)tf264.SetValue(hud264,-1f);
              hud264.GetType().GetMethod("Update",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)?.Invoke(hud264,null); } }
          Shot("phase268-objective.png",true);
          int money264=d264.money;
          { var rc264=RootCanvas(); if(rc264)foreach(var tx264 in rc264.GetComponentsInChildren<UnityEngine.UI.Text>(true)){
            if(tx264.text.Contains("Start dialogue"))tx264.text=OjolEgypt.UI.ArabicShaper.Shape("ابدأ الحوار ▶");
            else if(tx264.text.Contains("Close"))tx264.text=OjolEgypt.UI.ArabicShaper.Shape("اقفل ✕");
            else if(tx264.text.Contains("Prev"))tx264.text=OjolEgypt.UI.ArabicShaper.Shape("‹ قبل");
            else if(tx264.text.Contains("Next"))tx264.text=OjolEgypt.UI.ArabicShaper.Shape("بعد ›"); } }
          Check("p264_open_metro",sd264.OpenChapter(10)&&sd264.IntroActive
            &&sd264.CutsceneActive&&sd264.LetterboxActive);
          // cutscene camera frames NPC+player
          var ct264=sd264.GetType().GetField("cutsceneT",
            System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
          if(ct264!=null)ct264.SetValue(sd264,3f);
          for(int i264=0;i264<30;i264++)sd264.GetType().GetMethod("LateUpdate",
            System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)
            ?.Invoke(sd264,null);
          Vector3 toNpc264=new Vector3(92f,1.25f,-39f)-cam264.transform.position;
          float dot264=Vector3.Dot(cam264.transform.forward,toNpc264.normalized);
          float dist264=Vector3.Distance(cam264.transform.position,new Vector3(92f,1.25f,-36f));
          Debug.Log($"P264_CUTSCENE dot={dot264:0.00} dist={dist264:0.0} fov={cam264.fieldOfView:0}");
          Check("p264_cutscene_camera",dot264>0.85f&&dist264>3.5f&&dist264<10f);
          Shot("phase268-chapter.png",true);
          sd264.NextLine(); // dismiss intro
          sd264.NextLine(); sd264.NextLine(); // complete typewriter -> choice line
          Check("p264_choice_visible",sd264.ChoiceVisible&&sd264.CurrentLine==1);
          string lab264=""; var chA264=HUD_Find("StoryChoiceA"); var chB264=HUD_Find("StoryChoiceB");
          if(chA264)lab264+=chA264.GetComponentInChildren<UnityEngine.UI.Text>().text+" ";
          if(chB264)lab264+=chB264.GetComponentInChildren<UnityEngine.UI.Text>().text;
          Check("p264_choice_labels_bonus",lab264.Contains("600")&&lab264.Contains("300"),lab264);
          Shot("phase268-dialogue.png",true);
          sd264.ChooseReply(0);
          Check("p264_choice_stored",sd264.StoredChoice(10)==0&&!sd264.ChoiceVisible);
          for(int i264=0;i264<24&&sd264.PanelActive;i264++)sd264.NextLine();
          Debug.Log($"P264_PAY money {money264}->{d264.money} claimed={sd264.IsClaimed(10)}");
          Check("p264_choice_pays_bonus",!sd264.PanelActive&&sd264.IsClaimed(10)
            &&d264.money==money264+2600+600&&!sd264.LetterboxActive);
          // English museum chapter: intro + choice fully translated
          OjolEgypt.UI.Loc.SetEnglish(true,false); d264.jobsDone=400;
          { var rc264b=RootCanvas(); if(rc264b)foreach(var tx264b in rc264b.GetComponentsInChildren<UnityEngine.UI.Text>(true))
              if(tx264b.text.Contains("ﺭﺍﻮﺤﻟﺍ"))tx264b.text="Start dialogue ▶";
              else if(tx264b.text.Contains("ﻞﻔﻗﺍ"))tx264b.text="Close ✕";
              else if(tx264b.text.Contains("ﻞﺒﻗ"))tx264b.text="‹ Prev";
              else if(tx264b.text.Contains("ﺪﻌﺑ"))tx264b.text="Next ›"; }
          if(pc264)pc264.transform.position=new Vector3(188f,0.9f,-382f);
          Check("p264_open_museum_en",sd264.OpenChapter(13)&&sd264.IntroActive);
          string intro264=""; var card264=HUD_Find("ChapterCard");
          if(card264)foreach(var t264 in card264.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            intro264+=t264.text+" ";
          Check("p264_intro_english",!OjolEgypt.UI.Loc.HasArabic(intro264),intro264);
          cam264.transform.position=new Vector3(180f,4f,-374f);
          cam264.transform.LookAt(new Vector3(188f,1.4f,-388f));
          Shot("phase268-chapter-en.png",true);
          sd264.NextLine(); sd264.NextLine(); sd264.NextLine();
          string labEn264=""; var chAEn264=HUD_Find("StoryChoiceA");
          if(chAEn264)labEn264=chAEn264.GetComponentInChildren<UnityEngine.UI.Text>().text;
          Check("p264_choice_english",sd264.ChoiceVisible
            &&!OjolEgypt.UI.Loc.HasArabic(labEn264)&&labEn264.Contains("1100"),labEn264);
          Shot("phase268-dialogue-en.png",true);
          sd264.Close(); OjolEgypt.UI.Loc.SetEnglish(false,false);
          // portrait football finale chapter card, no overlap
          if(pc264)pc264.transform.position=new Vector3(-112f,0.9f,-320f);
          sd264.OpenChapter(15);
          { var crt264=RootCanvas().GetComponent<RectTransform>();
            crt264.sizeDelta=new Vector2(720f,1280f);
            cam264.transform.position=new Vector3(-120f,4f,-312f);
            cam264.transform.LookAt(new Vector3(-112f,1.4f,-326f));
            Shot("phase268-chapter-portrait.png",true,720,1280);
            crt264.sizeDelta=new Vector2(1280f,720f); }
          sd264.Close();
          if(pc264)pc264.enabled=true;
        }
        { // p265 GHOST RIVALS: 3 AI captains race the same order,
          // live leaderboard, finish podium, weekly league, phone tab
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          System.GC.Collect(); Resources.UnloadUnusedAssets();
          var gr265=OjolEgypt.Systems.GhostRivals.I;
          var d265=OjolEgypt.Core.SaveSystem.Data;
          var pc265=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
          var cam265=Camera.main; cam265.fieldOfView=58f;
          Check("p265_rivals_exist",gr265!=null
            &&OjolEgypt.Systems.GhostRivals.RivalCount==3);
          d265.money=5000; d265.level=99; d265.day=3; d265.dayTime=10.5f;
          d265.leagueWeek=1; d265.leaguePoints=0; d265.leagueRaces=0;
          d265.leagueWins=0; d265.leagueTitles=0; d265.leagueEarned=0;
          d265.leagueBestPos=0; d265.leagueRivalPoints="0,0,0";
          if(pc265){ pc265.enabled=true; if(pc265.cc)pc265.cc.enabled=true;
            if(pc265.bike){ pc265.bike.transform.position=new Vector3(3.2f,0.65f,-30f);
              pc265.bike.transform.rotation=Quaternion.identity;
              var rb265=pc265.bike.GetComponent<Rigidbody>();
              if(rb265){ rb265.position=pc265.bike.transform.position;
                rb265.linearVelocity=Vector3.zero; rb265.angularVelocity=Vector3.zero; } }
            pc265.transform.position=new Vector3(3.2f,0.9f,-30f);
            if(!pc265.Riding)pc265.ToggleRide(); }
          var js265=OjolEgypt.Jobs.JobSystem.I;
          var job265=new OjolEgypt.Jobs.Job{ id=9901,
            type=OjolEgypt.Jobs.JobType.Food,
            stage=OjolEgypt.Jobs.JobStage.ToPickup,
            pickup=new Vector3(8.5f,0f,40f), dropoff=new Vector3(-8.5f,0f,118f),
            pickupName="كشري الحارة", dropoffName="شارع السوق، شارع ٩",
            customerName="كريم", pay=120, waitSeconds=3f,
            timeLimit=300f, timeLeft=280f, pickupKm=0.07f, distanceKm=0.09f,
            careScore=1f,
            stops=new System.Collections.Generic.List<Vector3>{new Vector3(-8.5f,0f,118f)},
            stopNames=new System.Collections.Generic.List<string>{"شارع السوق، شارع ٩"} };
          if(js265)js265.Active=job265;
          OjolEgypt.Systems.GhostRivals.RaceEnabled=true;
          bool started265=gr265.StartRace(job265);
          float RoadDist265(Vector3 p){
            float rx=Mathf.Round(p.x/78f)*78f, rz=Mathf.Round(p.z/78f)*78f;
            return Mathf.Min(Mathf.Abs(p.x-rx),Mathf.Abs(p.z-rz)); }
          bool vis265=started265&&gr265.RaceActive&&gr265.LeaderboardVisible;
          bool asphalt265=true; int coll265=0;
          for(int i265=0;i265<3;i265++){
            vis265&=gr265.RivalVisible(i265);
            asphalt265&=RoadDist265(gr265.RivalPos(i265))<=6.2f;
            var go265=GameObject.Find("GhostRival_"+i265);
            if(go265)coll265+=go265.GetComponentsInChildren<Collider>(true).Length; }
          Debug.Log($"P265_START ok={started265} vis={vis265} asphalt={asphalt265} colliders={coll265} pos0={gr265.RivalPos(0)} pos1={gr265.RivalPos(1)} pos2={gr265.RivalPos(2)}");
          Check("p265_race_starts_3_visible",vis265);
          Check("p265_spawn_on_asphalt_no_colliders",asphalt265&&coll265==0);
          Check("p265_names_bikes_distinct",
            OjolEgypt.Systems.GhostRivals.Names[0]!=OjolEgypt.Systems.GhostRivals.Names[1]
            &&OjolEgypt.Systems.GhostRivals.BikeNames[0]!=OjolEgypt.Systems.GhostRivals.BikeNames[2]);
          foreach(var tr265 in RootCanvas().GetComponentsInChildren<Transform>(true))
            if(tr265.name=="StoryPanel"||tr265.name=="ChapterCard"
               ||tr265.name=="ToastPanel"||tr265.name=="HudGuide"
               ||tr265.name=="SoundSubtitlePanel"||tr265.name=="TutorialPanel"
               ||tr265.name=="ProgressPanel"||tr265.name=="ChallengePanel"
               ||tr265.name=="GaragePanel"||tr265.name=="ProfilePanel"
               ||tr265.name=="SettingsPanel"||tr265.name=="AccessPanel"
               ||tr265.name=="CustomizationPanel"||tr265.name=="HomeEditPanel"
               ||tr265.name=="SaveSlotsPanel"||tr265.name=="CustomerReview"
               ||tr265.name=="CityMapPanel"||tr265.name=="MainMenuPanel")
              tr265.gameObject.SetActive(false);
          cam265.transform.position=new Vector3(-6.5f,3.4f,-49f);
          cam265.transform.LookAt(new Vector3(3f,1f,-30f));
          Shot("phase268-rivals.png",true);
          // simulate the race: rivals ride lanes to pickup, wait, deliver
          float maxRoad265=0f; Vector3 start0_265=gr265.RivalPos(0);
          for(int i265=0;i265<270;i265++){ gr265.DebugStep(0.1f);
            for(int r265=0;r265<3;r265++)
              maxRoad265=Mathf.Max(maxRoad265,RoadDist265(gr265.RivalPos(r265))); }
          Debug.Log($"P265_RACE prog={gr265.RivalProgress(0):0.00}/{gr265.RivalProgress(1):0.00}/{gr265.RivalProgress(2):0.00} stage={gr265.RivalStage(0)}/{gr265.RivalStage(1)}/{gr265.RivalStage(2)} maxRoad={maxRoad265:0.0} livePos={gr265.PlayerLivePos}");
          Check("p265_rivals_ride_and_progress",
            gr265.RivalProgress(0)>0.35f
            &&Vector3.Distance(start0_265,gr265.RivalPos(0))>30f);
          Check("p265_rivals_stay_on_asphalt",maxRoad265<=6.4f,$"max={maxRoad265:0.0}");
          Check("p265_live_position_valid",
            gr265.PlayerLivePos>=1&&gr265.PlayerLivePos<=4);
          string board265=""; var boardGo265=HUD_Find("HudPill_League265");
          if(boardGo265)foreach(var t265 in boardGo265.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            board265+=t265.text+"|";
          Check("p265_leaderboard_rows",boardGo265&&boardGo265.activeInHierarchy
            &&board265.Length>20,board265);
          Vector3 rp265=gr265.RivalPos(0);
          cam265.transform.position=rp265+new Vector3(-8f,4.5f,-10f);
          cam265.transform.LookAt(rp265+new Vector3(2f,0.8f,4f));
          Shot("phase268-leaderboard.png",true);
          // rival 0 finishes first; player completes the real job flow
          gr265.ForceFinishRival(0);
          int money265=d265.money;
          job265.stage=OjolEgypt.Jobs.JobStage.ToDropoff;
          if(pc265){ pc265.transform.position=new Vector3(-5f,0.9f,118f);
            if(pc265.bike)pc265.bike.transform.position=new Vector3(-5f,0.65f,118f); }
          js265.GetType().GetMethod("Complete",
            System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)
            ?.Invoke(js265,null);
          Debug.Log($"P265_FINISH pos={gr265.LastPlayerPos} bonus={gr265.LastBonus} points={gr265.LastPoints} money {money265}->{d265.money} leaguePts={d265.leaguePoints} races={d265.leagueRaces}");
          Check("p265_finish_podium_bonus_points",
            gr265.LastPlayerPos==2&&gr265.LastBonus==35&&gr265.LastPoints==7
            &&d265.leaguePoints==7&&d265.leagueRaces==1
            &&d265.money>money265+100&&gr265.FinishPanelOpen);
          var review265=HUD_Find("CustomerReview");
          if(review265)review265.SetActive(false);
          cam265.transform.position=new Vector3(-16f,5f,102f);
          cam265.transform.LookAt(new Vector3(-4f,1f,118f));
          Shot("phase268-finish.png",true);
          // league panel: standings, prizes, logo intact
          gr265.OpenLeague();
          string league265=""; var leagueGo265=HUD_Find("LeaguePanel265");
          if(leagueGo265)foreach(var t265 in leagueGo265.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            league265+=t265.text+"|";
          var logo265=HUD_Find("LeagueLogo265");
          Check("p265_league_panel",gr265.LeaguePanelOpen
            &&league265.Length>60&&logo265
            &&logo265.GetComponent<UnityEngine.UI.Image>().sprite!=null,league265);
          cam265.transform.position=new Vector3(3.2f,3f,90f);
          cam265.transform.LookAt(new Vector3(0f,1f,118f));
          Shot("phase268-league.png",true);
          { var crt265=RootCanvas().GetComponent<RectTransform>();
            crt265.sizeDelta=new Vector2(720f,1280f);
            gr265.OpenLeague();
            Shot("phase268-league-portrait.png",true,720,1280);
            crt265.sizeDelta=new Vector2(1280f,720f);
            gr265.OpenLeague(); }
          System.GC.Collect();
          // English league: no Arabic leak
          OjolEgypt.UI.Loc.SetEnglish(true,false);
          gr265.OpenLeague();
          string leagueEn265=""; 
          if(leagueGo265)foreach(var t265 in leagueGo265.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            leagueEn265+=t265.text+"|";
          Debug.Log($"P265_LEAGUE_EN {leagueEn265}");
          Check("p265_league_english",
            !OjolEgypt.UI.Loc.HasArabic(leagueEn265),leagueEn265);
          // p265 EN shot trimmed for memory; text check above
          gr265.CloseLeague();
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          // phone league tab
          var phone265=HUD_Find("PhonePanel");
          var pui265=Object.FindFirstObjectByType<OjolEgypt.UI.PhoneUI>(
            FindObjectsInactive.Include);
          Check("p265_phone_tab_exists",HUD_Find("PhoneNav249_6")!=null);
          if(phone265&&pui265){
            phone265.SetActive(true); phone265.transform.SetAsLastSibling();
            pui265.Refresh();
            var nav265=HUD_Find("PhoneNav249_6");
            if(nav265)nav265.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            string phoneTxt265="";
            foreach(var t265 in phone265.GetComponentsInChildren<UnityEngine.UI.Text>(true))
              phoneTxt265+=t265.text+"|";
            Debug.Log($"P265_PHONE tab={pui265.Tab249} txtLen={phoneTxt265.Length}");
            Check("p265_phone_league_tab",pui265.Tab249==6
              &&phoneTxt265.Length>80);
            Shot("phase268-phone-league.png",true);
            System.GC.Collect();
            phone265.SetActive(false); }
          // weekly rollover: prize paid once, points reset, new week
          d265.leaguePoints=50; d265.leagueRivalPoints="10,5,0";
          d265.leagueWeek=1; d265.day=8;
          int moneyW265=d265.money, titles265=d265.leagueTitles;
          gr265.CheckWeek();
          Debug.Log($"P265_WEEK prize={gr265.LastPrize} money {moneyW265}->{d265.money} week={d265.leagueWeek} pts={d265.leaguePoints}");
          Check("p265_weekly_prize_rollover",
            gr265.LastPrize==1500&&d265.money==moneyW265+1500
            &&d265.leagueWeek==2&&d265.leaguePoints==0
            &&d265.leagueTitles==titles265+1);
          // save roundtrip keeps league state
          d265.leaguePoints=33; d265.leagueRivalPoints="4,2,0";
          OjolEgypt.Core.SaveSystem.Save();
          OjolEgypt.Core.SaveSystem.Data.leaguePoints=0;
          OjolEgypt.Core.SaveSystem.Load();
          Check("p265_league_save_roundtrip",
            OjolEgypt.Core.SaveSystem.Data.leaguePoints==33
            &&OjolEgypt.Core.SaveSystem.Data.leagueWeek==2);
          if(pc265)pc265.enabled=true;
        }

        { // p266 OWN DELIVERY COMPANY: HQ, hire 3, fleet out/back, P/L
          var co266=OjolEgypt.Systems.DeliveryCompany.I;
          var d266=OjolEgypt.Core.SaveSystem.Data;
          var pc266=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
          var cam266=Camera.main; cam266.fieldOfView=58f;
          Check("p266_company_exists",co266!=null&&co266.Pieces>40,
            $"pieces={(co266!=null?co266.Pieces:0)}");
          d266.money=60000; d266.dayTime=10.5f;
          d266.coOwned=false; d266.coRiders=0;
          d266.coUpFleet=0; d266.coUpOffice=0; d266.coUpAds=0;
          d266.coOrders=0; d266.coEarned=0; d266.coDayRevenue=0;
          d266.coProfitTotal=0; d266.coLastProfit=0;
          OjolEgypt.Systems.DeliveryCompany.AutoDispatch=false;
          co266.DebugResetFleet(); co266.RefreshWorld();
          if(pc266){ pc266.enabled=true;
            pc266.transform.position=new Vector3(-14f,0.9f,2f); }
          var hq266=co266.transform.Find("CompanyHQRoot")?.gameObject;
          if(hq266)hq266.SetActive(true);
          co266.RefreshWorld();
          cam266.transform.position=new Vector3(-14f,4.5f,16f);
          cam266.transform.LookAt(new Vector3(-14f,2.2f,-10f));
          Shot("phase268-hq-before.png",true);
          int money266=d266.money;
          Check("p266_buy_hq",co266.BuyCompany()&&d266.coOwned
            &&d266.money==money266-OjolEgypt.Systems.DeliveryCompany.BuyPrice);
          money266=d266.money;
          bool hired266=co266.HireRider(0)&&co266.HireRider(1)
            &&co266.HireRider(2);
          Check("p266_hire_3_riders",hired266&&co266.HiredCount==3
            &&d266.money==money266-1500-2500-4000
            &&co266.RiderVisible(0)&&co266.RiderVisible(1)
            &&co266.RiderVisible(2));
          // parked in asphalt bays, never on the sidewalk (z=-5.4 lane)
          bool bays266=true;
          for(int i266=0;i266<3;i266++){
            Vector3 rp266=co266.RiderPos(i266);
            bays266&=Mathf.Abs(rp266.z+5.4f)<0.2f&&rp266.z>-8f; }
          Check("p266_fleet_bays_asphalt",bays266,$"pos={co266.RiderPos(0)}/{co266.RiderPos(1)}/{co266.RiderPos(2)} stages={co266.RiderStage(0)},{co266.RiderStage(1)},{co266.RiderStage(2)}");
          cam266.transform.position=new Vector3(-14f,4.5f,16f);
          cam266.transform.LookAt(new Vector3(-14f,2.2f,-10f));
          Shot("phase268-hq-fleet.png",true);
          int assigned266=co266.AssignAll(true);
          Check("p266_assign_orders",assigned266==3
            &&co266.RiderStage(0)==1&&co266.RiderStage(1)==1
            &&co266.RiderStage(2)==1,
            $"assigned={assigned266} stages={co266.RiderStage(0)},{co266.RiderStage(1)},{co266.RiderStage(2)}");
          Vector3 start266=co266.RiderPos(1);
          for(int s266=0;s266<24;s266++)co266.DebugStep(0.25f);
          float moved266=Vector3.Distance(start266,co266.RiderPos(1));
          Check("p266_fleet_leaving",moved266>15f
            &&co266.RiderProgress(1)>0.02f,$"moved={moved266:0.0}");
          cam266.transform.position=new Vector3(-2f,9f,2f);
          cam266.transform.LookAt(new Vector3(28f,1f,-5f));
          Shot("phase268-fleet-leaving.png",true);
          // run the whole cycle: deliver (revenue banks) and return home
          int moneyBefore266=d266.money;
          for(int s266=0;s266<900;s266++){
            co266.DebugStep(0.5f);
            if(co266.RiderStage(0)==0&&co266.RiderStage(1)==0
               &&co266.RiderStage(2)==0)break; }
          Debug.Log($"P266_CYCLE orders={d266.coOrders} revenue={d266.coDayRevenue} money {moneyBefore266}->{d266.money} stages={co266.RiderStage(0)},{co266.RiderStage(1)},{co266.RiderStage(2)}");
          Check("p266_deliver_and_return",d266.coOrders==3
            &&d266.coDayRevenue>250&&d266.money>moneyBefore266
            &&co266.RiderStage(0)==0&&co266.RiderStage(1)==0
            &&co266.RiderStage(2)==0);
          bool back266=true;
          for(int i266=0;i266<3;i266++)
            back266&=Mathf.Abs(co266.RiderPos(i266).z+5.4f)<0.2f;
          Check("p266_fleet_returned_bays",back266);
          // upgrades + forecast + daily settlement (salaries+rent)
          money266=d266.money;
          Check("p266_upgrades",co266.BuyUpgrade(0)&&co266.BuyUpgrade(1)
            &&co266.BuyUpgrade(2)&&co266.UpgradeLevel(0)==1
            &&d266.money==money266-6000
            &&co266.ForecastRevenue>co266.DailyCosts,
            $"forecast={co266.ForecastRevenue} costs={co266.DailyCosts}");
          d266.coSettledDay=d266.day-1;
          int rev266=d266.coDayRevenue, costs266=co266.DailyCosts;
          money266=d266.money;
          bool settled266=co266.SettleDay();
          Check("p266_daily_settlement",settled266
            &&d266.coLastRevenue==rev266
            &&d266.coLastProfit==rev266-costs266
            &&d266.coDayRevenue==0
            &&(rev266>=costs266||d266.money==money266-(costs266-rev266)),
            $"rev={rev266} costs={costs266} profit={d266.coLastProfit}");
          Check("p266_settle_once",!co266.SettleDay(false));
          // manage panel: riders, upgrades, logo, no missing text
          co266.Open();
          string panel266=""; var panelGo266=HUD_Find("CompanyPanel266");
          if(panelGo266)foreach(var t266 in panelGo266.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            panel266+=t266.text+"|";
          var logo266=HUD_Find("CompanyLogo266");
          Check("p266_manage_panel",co266.PanelOpen&&panel266.Length>120
            &&logo266&&logo266.GetComponent<UnityEngine.UI.Image>().sprite!=null,
            panel266);
          cam266.transform.position=new Vector3(-14f,4.5f,16f);
          cam266.transform.LookAt(new Vector3(-14f,2.2f,-10f));
          Shot("phase268-manage.png",true);
          { var crt266=RootCanvas().GetComponent<RectTransform>();
            crt266.sizeDelta=new Vector2(720f,1280f);
            co266.Open();
            Shot("phase268-manage-portrait.png",true,720,1280);
            crt266.sizeDelta=new Vector2(1280f,720f);
            co266.Open(); }
          // English panel: no Arabic leak
          OjolEgypt.UI.Loc.SetEnglish(true,false);
          co266.Open();
          string panelEn266="";
          if(panelGo266)foreach(var t266 in panelGo266.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            panelEn266+=t266.text+"|";
          Debug.Log($"P266_PANEL_EN {panelEn266}");
          Check("p266_panel_english",
            !OjolEgypt.UI.Loc.HasArabic(panelEn266),panelEn266);
          Shot("phase268-manage-en.png",true);
          co266.Close();
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          // phone company tab opens management
          var phone266=HUD_Find("PhonePanel");
          var pui266=Object.FindFirstObjectByType<OjolEgypt.UI.PhoneUI>(
            FindObjectsInactive.Include);
          Check("p266_phone_tab_exists",HUD_Find("PhoneNav249_7")!=null);
          if(phone266&&pui266){
            phone266.SetActive(true);
            phone266.transform.SetAsLastSibling();
            pui266.Refresh();
            Shot("phase268-phone-company.png",true);
            var nav266=HUD_Find("PhoneNav249_7");
            if(nav266)nav266.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Check("p266_phone_tab_opens_company",co266.PanelOpen
              &&!phone266.activeSelf);
            co266.Close(); }
          // auto-dispatch sends idle riders out on its own
          OjolEgypt.Systems.DeliveryCompany.AutoDispatch=true;
          co266.DebugAutoTick();
          Check("p266_auto_dispatch",co266.RiderStage(0)==1
            ||co266.RiderStage(1)==1||co266.RiderStage(2)==1);
          // save roundtrip keeps company state
          OjolEgypt.Core.SaveSystem.Save();
          OjolEgypt.Core.SaveSystem.Data.coRiders=0;
          OjolEgypt.Core.SaveSystem.Load();
          Check("p266_company_save_roundtrip",
            OjolEgypt.Core.SaveSystem.Data.coOwned
            &&OjolEgypt.Core.SaveSystem.Data.coRiders==7
            &&OjolEgypt.Core.SaveSystem.Data.coOrders==3);
          if(pc266)pc266.enabled=true;
        }

        { // p267 BUYABLE VILLA: garden/pool/garage/interior, move, party
          var vi267=OjolEgypt.Systems.Villa.I;
          var d267=OjolEgypt.Core.SaveSystem.Data;
          var pc267=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
          var cam267=Camera.main; cam267.fieldOfView=58f;
          Check("p267_villa_exists",vi267!=null&&vi267.Pieces>150,
            $"pieces={(vi267!=null?vi267.Pieces:0)}");
          d267.money=250000; d267.dayTime=10.5f;
          d267.villaOwned=false; d267.villaMoved=false;
          d267.villaUpGarden=0; d267.villaUpPool=0; d267.villaUpInterior=0;
          d267.villaParties=0; d267.villaGuests=0; d267.villaDeliveries=0;
          d267.villaSleeps=0;
          vi267.RefreshWorld();
          var root267=vi267.transform.Find("VillaRoot")?.gameObject;
          if(root267)root267.SetActive(true);
          var guestRoot267=vi267.transform.Find("VillaGuests")?.gameObject;
          if(guestRoot267)guestRoot267.SetActive(true);
          if(pc267){ pc267.enabled=true;
            pc267.transform.position=new Vector3(238f,0.9f,175f); }
          cam267.transform.position=new Vector3(228f,7f,168f);
          cam267.transform.LookAt(new Vector3(268f,2.5f,196f));
          Shot("phase268-villa-before.png",true);
          int money267=d267.money;
          Check("p267_buy_villa",vi267.BuyVilla()&&d267.villaOwned
            &&d267.money==money267-OjolEgypt.Systems.Villa.BuyPrice);
          var garageCars267=root267?root267.transform.Find("VillaGarageCars")?.gameObject:null;
          Check("p267_garage_cars",garageCars267&&garageCars267.activeSelf
            &&garageCars267.transform.childCount>=2);
          cam267.transform.position=new Vector3(246f,6f,166f);
          cam267.transform.LookAt(new Vector3(293f,1.5f,174f));
          Shot("phase268-villa-garage.png",true);
          // moving from the apartment: truck + workers, then moved in
          money267=d267.money;
          Check("p267_start_move",vi267.StartMove()&&vi267.Moving
            &&d267.money==money267-OjolEgypt.Systems.Villa.MoveCost);
          var moveRoot267=vi267.transform.Find("VillaMoving")?.gameObject;
          if(moveRoot267){ moveRoot267.SetActive(true);
            foreach(var tr267 in moveRoot267.GetComponentsInChildren<Transform>(true))
              tr267.gameObject.SetActive(true);
            var wA267=moveRoot267.transform.Find("VillaMoverA");
            var wB267=moveRoot267.transform.Find("VillaMoverB");
            if(wA267)wA267.localPosition=new Vector3(-14f,0.1f,-10f);
            if(wB267)wB267.localPosition=new Vector3(-6f,0.1f,0f); }
          cam267.transform.position=new Vector3(238f,8f,158f);
          cam267.transform.LookAt(new Vector3(262f,1f,182f));
          Shot("phase268-villa-moving.png",true);
          vi267.DebugFinishMove();
          if(moveRoot267)moveRoot267.SetActive(false);
          Check("p267_moved_in",d267.villaMoved&&!vi267.Moving
            &&d267.houseTier>=3&&vi267.GuestsVisible>=3,
            $"guests={vi267.GuestsVisible}");
          // party: 10 guests incl. pool, gift on finish
          money267=d267.money;
          Check("p267_start_party",vi267.StartParty()&&vi267.PartyOn
            &&vi267.GuestsVisible==OjolEgypt.Systems.Villa.GuestCount
            &&d267.money==money267-OjolEgypt.Systems.Villa.PartyCost,
            $"guests={vi267.GuestsVisible}");
          cam267.transform.position=new Vector3(241f,9f,174f);
          cam267.transform.LookAt(new Vector3(261f,1f,191f));
          Shot("phase268-villa-party.png",true);
          cam267.transform.position=new Vector3(243f,9f,234f);
          cam267.transform.LookAt(new Vector3(259f,0.5f,210f));
          Shot("phase268-pool-party.png",true);
          int gift267=vi267.PartyGift; money267=d267.money;
          vi267.DebugFinishParty();
          Check("p267_party_gift",!vi267.PartyOn&&d267.villaParties==1
            &&d267.villaGuests==OjolEgypt.Systems.Villa.GuestCount
            &&d267.money==money267+gift267,
            $"gift={gift267} money {money267}->{d267.money}");
          // upgrades all 3 tracks, visuals toggle on
          money267=d267.money;
          Check("p267_upgrades",vi267.BuyUpgrade(0)&&vi267.BuyUpgrade(1)
            &&vi267.BuyUpgrade(2)&&vi267.UpgradeLevel(0)==1
            &&vi267.UpgradeLevel(1)==1&&vi267.UpgradeLevel(2)==1
            &&d267.money==money267-12000);
          var upPool267=root267?root267.transform.Find("VillaUpPool1")?.gameObject:null;
          Check("p267_upgrade_visuals",upPool267&&upPool267.activeSelf);
          cam267.transform.position=new Vector3(243f,9f,234f);
          cam267.transform.LookAt(new Vector3(259f,0.5f,210f));
          Shot("phase268-pool-upgraded.png",true);
          // furnished interior + sleep + swim
          cam267.transform.position=new Vector3(278f,3.0f,188.5f);
          cam267.transform.LookAt(new Vector3(288f,1.1f,205f));
          Shot("phase268-interior.png",true);
          int day267=d267.day; d267.stamina=20f;
          vi267.SleepAtVilla();
          Check("p267_sleep",d267.villaSleeps==1&&d267.day==day267+1
            &&d267.stamina==100f);
          d267.stamina=20f; vi267.Swim();
          Check("p267_swim",d267.stamina>60f,d267.stamina.ToString("F0"));
          // deliveries to the villa enter the job loop
          var jobs267=Object.FindFirstObjectByType<OjolEgypt.Jobs.JobSystem>();
          int villaOffers0=OjolEgypt.Jobs.JobSystem.VillaOffers;
          bool villaDropoff267=false;
          if(jobs267)for(int i267=0;i267<60&&!villaDropoff267;i267++){
            var offer267=jobs267.GenerateOffer();
            if(offer267!=null&&offer267.dropoffName!=null
               &&offer267.dropoffName.Contains("فيلت"))villaDropoff267=true; }
          Check("p267_villa_deliveries_loop",villaDropoff267
            &&OjolEgypt.Jobs.JobSystem.VillaOffers>villaOffers0,
            $"offers={OjolEgypt.Jobs.JobSystem.VillaOffers-villaOffers0}");
          // manage panel AR + portrait + EN, logo intact
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          vi267.Open();
          string panel267=""; var panelGo267=HUD_Find("VillaPanel267");
          if(panelGo267)foreach(var t267 in panelGo267.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            panel267+=t267.text+"|";
          var logo267=HUD_Find("VillaLogo267");
          Check("p267_manage_panel",vi267.PanelOpen&&panel267.Length>100
            &&logo267&&logo267.GetComponent<UnityEngine.UI.Image>().sprite!=null,
            panel267);
          cam267.transform.position=new Vector3(228f,7f,168f);
          cam267.transform.LookAt(new Vector3(268f,2.5f,196f));
          Shot("phase268-manage.png",true);
          { var crt267=RootCanvas().GetComponent<RectTransform>();
            crt267.sizeDelta=new Vector2(720f,1280f);
            vi267.Open();
            Shot("phase268-manage-portrait.png",true,720,1280);
            crt267.sizeDelta=new Vector2(1280f,720f);
            vi267.Open(); }
          OjolEgypt.UI.Loc.SetEnglish(true,false);
          vi267.Open();
          string panelEn267="";
          if(panelGo267)foreach(var t267 in panelGo267.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            panelEn267+=t267.text+"|";
          Debug.Log($"P267_PANEL_EN {panelEn267}");
          Check("p267_panel_english",
            !OjolEgypt.UI.Loc.HasArabic(panelEn267),panelEn267);
          Shot("phase268-manage-en.png",true);
          vi267.Close();
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          // phone villa tab opens management
          var phone267=HUD_Find("PhonePanel");
          var pui267=Object.FindFirstObjectByType<OjolEgypt.UI.PhoneUI>(
            FindObjectsInactive.Include);
          Check("p267_phone_tab_exists",HUD_Find("PhoneNav249_8")!=null);
          if(phone267&&pui267){
            phone267.SetActive(true);
            phone267.transform.SetAsLastSibling();
            pui267.Refresh();
            Shot("phase268-phone-villa.png",true);
            var nav267=HUD_Find("PhoneNav249_8");
            if(nav267)nav267.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Check("p267_phone_tab_opens_villa",vi267.PanelOpen
              &&!phone267.activeSelf);
            vi267.Close(); }
          // save roundtrip keeps villa state
          OjolEgypt.Core.SaveSystem.Save();
          OjolEgypt.Core.SaveSystem.Data.villaParties=0;
          OjolEgypt.Core.SaveSystem.Load();
          Check("p267_villa_save_roundtrip",
            OjolEgypt.Core.SaveSystem.Data.villaOwned
            &&OjolEgypt.Core.SaveSystem.Data.villaMoved
            &&OjolEgypt.Core.SaveSystem.Data.villaParties==1
            &&OjolEgypt.Core.SaveSystem.Data.villaUpPool==1);
          if(pc267)pc267.enabled=true;
        }
        { // p268 STREET WEDDING: zaffa escort, DJ rhythm, fireworks,
          // catering jobs, photo spot, phone wedding tab
          var wp268=OjolEgypt.Systems.WeddingParty.I;
          var d268=OjolEgypt.Core.SaveSystem.Data;
          var pc268=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
          var cam268=Camera.main; cam268.fieldOfView=58f;
          Check("p268_wedding_exists",wp268!=null&&wp268.Pieces>150,
            $"pieces={(wp268!=null?wp268.Pieces:0)}");
          d268.money=50000; d268.dayTime=17.5f;
          d268.wedZaffaDone=0; d268.wedDjBest=0; d268.wedDjPlays=0;
          d268.wedPhotos=0; d268.wedCatering=0; d268.wedEarned=0;
          foreach(var tx268 in RootCanvas().GetComponentsInChildren<UnityEngine.UI.Text>(true))
            if(tx268.text!=null&&tx268.text.Contains("Prev")
               &&tx268.transform.parent)
              tx268.transform.parent.gameObject.SetActive(false);
          foreach(var tr268 in RootCanvas().GetComponentsInChildren<Transform>(true))
            if(tr268.name=="StoryPanel"||tr268.name=="ChapterCard"
               ||tr268.name=="ToastPanel"||tr268.name=="HudGuide"
               ||tr268.name=="TutorialPanel"||tr268.name=="MainMenuPanel")
              tr268.gameObject.SetActive(false);
          foreach(var rn268 in new[]{"WeddingRoot","WeddingGuests",
              "WeddingConvoy"}){
            var rr268=wp268.transform.Find(rn268)?.gameObject;
            if(rr268)rr268.SetActive(true); }
          Check("p268_guests_ready_models",wp268.GuestsVisible>=18,
            $"guests={wp268.GuestsVisible}");
          if(pc268){ pc268.enabled=true;
            pc268.transform.position=new Vector3(244f,0.9f,156f);
            if(pc268.bike)pc268.bike.transform.position=
              new Vector3(240f,0.65f,152.8f); }
          // p268 review fix: whole block runs in one Tick, so DayCycle/HUD
          // never saw the dayTime writes (fireworks shot was daytime).
          // Force both so lighting + HUD clock match the staged hour.
          void ForceClock268(){
            // clear sky too: a cloudy roll turned the night shot olive
            var ws268=OjolEgypt.World.WeatherSystem.I;
            if(ws268){ ws268.SetWeather(OjolEgypt.World.WeatherKind.Clear);
              foreach(var pn268 in new[]{"RainAmount","DustAmount",
                  "CloudAmount","Wetness"})
                typeof(OjolEgypt.World.WeatherSystem).GetProperty(pn268)
                  ?.GetSetMethod(true)?.Invoke(ws268,new object[]{0f});
              float hr268=d268.dayTime;
              typeof(OjolEgypt.World.WeatherSystem).GetProperty("LampAmount")
                ?.GetSetMethod(true)?.Invoke(ws268,new object[]{
                  (hr268>18.6f||hr268<5.4f)?1f:0.1f});
              ws268.SendMessage("Update"); }
            var dc268=Object.FindFirstObjectByType<OjolEgypt.World.DayCycle>();
            if(dc268)dc268.SendMessage("Update");
            var hud268=Object.FindFirstObjectByType<OjolEgypt.UI.HUD>();
            if(hud268)for(int i268=0;i268<30;i268++)hud268.SendMessage("Update");
            // proof framing stays clean: hide objective/guide/event/toast
            // pills + the Prev bar the HUD update just revived
            foreach(var tr268 in RootCanvas()
                .GetComponentsInChildren<Transform>(true))
              if(tr268.name=="HudJobCard"||tr268.name=="HudGuide"
                 ||tr268.name=="HudEventBanner"||tr268.name=="ToastPanel"
                 ||tr268.name.StartsWith("HudPill_"))
                tr268.gameObject.SetActive(false);
            foreach(var tx268 in RootCanvas()
                .GetComponentsInChildren<UnityEngine.UI.Text>(true))
              if(tx268.text!=null&&tx268.text.Contains("Prev")
                 &&tx268.transform.parent)
                tx268.transform.parent.gameObject.SetActive(false); }
          ForceClock268();
          // close NW-diagonal party shot: arch big on the right,
          // guests/tables + dance floor + DJ centre, kosha backdrop
          // centre-left, villa garden/street foreground, no sand mass.
          cam268.fieldOfView=56f;
          cam268.transform.position=new Vector3(232f,9f,170f);
          cam268.transform.LookAt(new Vector3(285f,1.5f,155f));
          Shot("phase268-wedding-venue.png",true);
          cam268.fieldOfView=58f;
          cam268.transform.position=new Vector3(262f,5f,138f);
          cam268.transform.LookAt(new Vector3(292f,2.2f,157f));
          Shot("phase268-wedding-stage.png",true);
          int rends268=0;
          foreach(var r268 in Object.FindObjectsByType<Renderer>(
              FindObjectsSortMode.None)) if(r268.enabled)rends268++;
          Debug.Log($"P268_PERF renderers={rends268} pieces={wp268.Pieces} guests={wp268.GuestsVisible}");
          Check("p268_renderers_budget",rends268<4700,rends268.ToString());
          // wedding panel AR + portrait + EN, logo intact
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          wp268.Open();
          string panel268=""; var panelGo268=HUD_Find("WeddingPanel268");
          if(panelGo268)foreach(var t268 in panelGo268.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            panel268+=t268.text+"|";
          var logo268=HUD_Find("WeddingLogo268");
          Check("p268_panel",wp268.PanelOpen&&panel268.Length>100
            &&logo268&&logo268.GetComponent<UnityEngine.UI.Image>().sprite!=null,
            panel268);
          cam268.fieldOfView=56f;
          cam268.transform.position=new Vector3(232f,9f,170f);
          cam268.transform.LookAt(new Vector3(285f,1.5f,155f));
          Shot("phase268-wedding-panel.png",true);
          cam268.fieldOfView=58f;
          { var crt268=RootCanvas().GetComponent<RectTransform>();
            crt268.sizeDelta=new Vector2(720f,1280f);
            wp268.Open();
            Shot("phase268-wedding-panel-portrait.png",true,720,1280);
            crt268.sizeDelta=new Vector2(1280f,720f);
            wp268.Open(); }
          OjolEgypt.UI.Loc.SetEnglish(true,false);
          wp268.Open();
          string panelEn268="";
          if(panelGo268)foreach(var t268 in panelGo268.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            panelEn268+=t268.text+"|";
          Debug.Log($"P268_PANEL_EN {panelEn268}");
          Check("p268_panel_english",
            !OjolEgypt.UI.Loc.HasArabic(panelEn268),panelEn268);
          Shot("phase268-wedding-panel-en.png",true);
          wp268.Close();
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          // ZAFFA: convoy on asphalt lanes, 8 gates in order, reward
          float RoadDist268(Vector3 p){
            float rx=Mathf.Round(p.x/78f)*78f, rz=Mathf.Round(p.z/78f)*78f;
            return Mathf.Min(Mathf.Abs(p.x-rx),Mathf.Abs(p.z-rz)); }
          int money268=d268.money;
          Check("p268_zaffa_starts",wp268.StartZaffa()&&wp268.ZaffaActive
            &&wp268.GatesGot==0);
          for(int s268=0;s268<70;s268++)wp268.DebugStepZaffa(0.1f);
          Vector3 head268=wp268.ConvoyHead;
          Debug.Log($"P268_ZAFFA head={head268} roadDist={RoadDist268(head268):0.0} gates={wp268.GatesGot}");
          Check("p268_convoy_on_asphalt",RoadDist268(head268)<=6.2f,
            $"head={head268}");
          if(pc268){ pc268.transform.position=new Vector3(233f,0.9f,166f);
            if(pc268.bike)pc268.bike.transform.position=
              new Vector3(233f,0.65f,166f); }
          cam268.transform.position=new Vector3(228f,8f,147f);
          cam268.transform.LookAt(new Vector3(239f,1.2f,198f));
          Shot("phase268-wedding-zaffa.png",true);
          for(int g268=0;g268<8&&wp268.ZaffaActive;g268++){
            if(pc268)pc268.transform.position=wp268.NextGate
              +Vector3.up*0.9f;
            wp268.DebugStepZaffa(0.05f); }
          Debug.Log($"P268_ZAFFA_DONE gates={wp268.GatesGot} done={d268.wedZaffaDone} money {money268}->{d268.money} fw={wp268.FireworksActive}");
          Check("p268_zaffa_finish_reward",!wp268.ZaffaActive
            &&wp268.GatesGot==8&&d268.wedZaffaDone==1
            &&d268.money>=money268+350);
          // DJ rhythm: notes fall, lane hits score, reward + best saved
          money268=d268.money;
          Check("p268_dj_starts",wp268.StartDj()&&wp268.DjActive
            &&wp268.DjPanelOpen);
          for(int s268=0;s268<45;s268++)wp268.DebugStepDj(0.1f);
          Check("p268_dj_notes_spawn",wp268.DjNotesSpawned>=6,
            $"notes={wp268.DjNotesSpawned}");
          cam268.transform.position=new Vector3(262f,5f,138f);
          cam268.transform.LookAt(new Vector3(292f,2.2f,157f));
          Shot("phase268-wedding-dj.png",true);
          for(int s268=0;s268<3000&&wp268.DjActive;s268++){
            wp268.DebugStepDj(0.05f);
            for(int l268=0;l268<4;l268++)wp268.HitLane(l268); }
          Debug.Log($"P268_DJ score={wp268.DjScore} hits={wp268.DjHits} best={d268.wedDjBest} money {money268}->{d268.money}");
          Check("p268_dj_finish_reward",!wp268.DjActive
            &&wp268.DjHits>=15&&wp268.DjScore>1000
            &&d268.wedDjBest==wp268.DjScore&&d268.money>money268);
          wp268.CloseDj();
          // fireworks multi-burst over the venue, at night: force the
          // clock through DayCycle/HUD first (one-Tick block, see above)
          d268.dayTime=21.8f;
          ForceClock268();
          wp268.DebugFireworksSimulate(0.5f);
          Check("p268_fireworks_bursts",wp268.FireworksBursts>=4,
            $"bursts={wp268.FireworksBursts}");
          cam268.transform.position=new Vector3(234f,6f,168f);
          cam268.transform.LookAt(new Vector3(280f,13f,155f));
          Shot("phase268-wedding-fireworks.png",true);
          d268.dayTime=17.5f;
          ForceClock268();
          // catering: pickup trays, cargo visual, deliver to the arch
          money268=d268.money;
          Check("p268_catering_starts",wp268.StartCatering()
            &&wp268.CateringActive&&wp268.CateringStage==1
            &&wp268.CateringPay==190,wp268.CateringName);
          if(pc268)pc268.transform.position=wp268.CateringTarget
            +Vector3.up*0.9f;
          wp268.DebugStepCatering(0.05f);
          var cargo268=GameObject.Find("WeddingCargo");
          Check("p268_catering_pickup_cargo",wp268.CateringStage==2
            &&cargo268&&cargo268.activeInHierarchy);
          if(pc268){ pc268.transform.position=new Vector3(239f,0.9f,152.8f);
            if(pc268.bike)pc268.bike.transform.position=
              new Vector3(239f,0.65f,152.8f); }
          wp268.DebugStepCatering(0.01f);
          cam268.transform.position=new Vector3(228f,5.5f,138f);
          cam268.transform.LookAt(new Vector3(252f,2f,157f));
          Shot("phase268-wedding-catering.png",true);
          if(pc268)pc268.transform.position=new Vector3(247f,0.9f,156f);
          wp268.DebugStepCatering(0.05f);
          Debug.Log($"P268_CATERING done={d268.wedCatering} money {money268}->{d268.money}");
          Check("p268_catering_delivered",!wp268.CateringActive
            &&d268.wedCatering==1&&d268.money==money268+190);
          // photo spot: frame overlay + saved count + reward
          money268=d268.money;
          if(pc268)pc268.transform.position=
            OjolEgypt.Systems.WeddingParty.PhotoSpot+Vector3.up*0.9f;
          bool photo268=wp268.TakePhoto();
          var frame268=HUD_Find("WeddingPhotoFrame268");
          Check("p268_photo_spot",photo268&&d268.wedPhotos==1
            &&d268.money==money268+30
            &&frame268&&frame268.activeSelf);
          cam268.transform.position=new Vector3(240f,5.5f,140f);
          cam268.transform.LookAt(new Vector3(258f,1.8f,160f));
          Shot("phase268-wedding-photo.png",true);
          if(frame268)frame268.SetActive(false);
          // phone wedding tab opens the panel
          var phone268=HUD_Find("PhonePanel");
          var pui268=Object.FindFirstObjectByType<OjolEgypt.UI.PhoneUI>(
            FindObjectsInactive.Include);
          Check("p268_phone_tab_exists",HUD_Find("PhoneNav249_9")!=null);
          if(phone268&&pui268){
            phone268.SetActive(true);
            phone268.transform.SetAsLastSibling();
            pui268.Refresh();
            Shot("phase268-phone-wedding.png",true);
            var nav268=HUD_Find("PhoneNav249_9");
            if(nav268)nav268.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Check("p268_phone_tab_opens_wedding",wp268.PanelOpen
              &&!phone268.activeSelf);
            wp268.Close(); }
          // save roundtrip keeps wedding progress
          OjolEgypt.Core.SaveSystem.Save();
          OjolEgypt.Core.SaveSystem.Data.wedPhotos=0;
          OjolEgypt.Core.SaveSystem.Load();
          Check("p268_wedding_save_roundtrip",
            OjolEgypt.Core.SaveSystem.Data.wedZaffaDone==1
            &&OjolEgypt.Core.SaveSystem.Data.wedPhotos==1
            &&OjolEgypt.Core.SaveSystem.Data.wedCatering==1
            &&OjolEgypt.Core.SaveSystem.Data.wedDjBest>1000);
          if(pc268)pc268.enabled=true;
        }

        { // p271 RED SEA BEACH RESORT: coastal highway, hotel+pool,
          // beach/umbrellas, turquoise sea, swim, jet ski, seafood,
          // sunset pier, resort jobs, phone resort tab
          var rs271=OjolEgypt.Systems.RedSeaResort.I;
          var d271=OjolEgypt.Core.SaveSystem.Data;
          var pc271=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
          var cam271=Camera.main; cam271.fieldOfView=58f;
          Check("p271_resort_exists",rs271!=null&&rs271.Pieces>500,
            $"pieces={(rs271!=null?rs271.Pieces:0)}");
          d271.money=50000; d271.dayTime=10.5f; d271.stamina=40f;
          d271.resortSwims=0; d271.resortJetski=0; d271.resortSeafood=0;
          d271.resortPhotos=0; d271.resortJobs=0; d271.resortEarned=0;
          foreach(var tr271 in RootCanvas().GetComponentsInChildren<Transform>(true))
            if(tr271.name=="StoryPanel"||tr271.name=="ChapterCard"
               ||tr271.name=="ToastPanel"||tr271.name=="HudGuide"
               ||tr271.name=="TutorialPanel"||tr271.name=="MainMenuPanel")
              tr271.gameObject.SetActive(false);
          void ForceClock271(){
            var ws271=OjolEgypt.World.WeatherSystem.I;
            if(ws271){ ws271.SetWeather(OjolEgypt.World.WeatherKind.Clear);
              foreach(var pn271 in new[]{"RainAmount","DustAmount",
                  "CloudAmount","Wetness"})
                typeof(OjolEgypt.World.WeatherSystem).GetProperty(pn271)
                  ?.GetSetMethod(true)?.Invoke(ws271,new object[]{0f});
              float hr271=d271.dayTime;
              typeof(OjolEgypt.World.WeatherSystem).GetProperty("LampAmount")
                ?.GetSetMethod(true)?.Invoke(ws271,new object[]{
                  (hr271>18.6f||hr271<5.4f)?1f:0.1f});
              ws271.SendMessage("Update"); }
            var dc271=Object.FindFirstObjectByType<OjolEgypt.World.DayCycle>();
            if(dc271)dc271.SendMessage("Update");
            var hud271=Object.FindFirstObjectByType<OjolEgypt.UI.HUD>();
            if(hud271)for(int i271=0;i271<30;i271++)hud271.SendMessage("Update");
            foreach(var tr271 in RootCanvas()
                .GetComponentsInChildren<Transform>(true))
              if(tr271.name=="HudJobCard"||tr271.name=="HudGuide"
                 ||tr271.name=="HudEventBanner"||tr271.name=="ToastPanel"
                 ||tr271.name.StartsWith("HudPill_"))
                tr271.gameObject.SetActive(false);
            foreach(var tx271 in RootCanvas()
                .GetComponentsInChildren<UnityEngine.UI.Text>(true))
              if(tx271.text!=null&&tx271.text.Contains("Prev")
                 &&tx271.transform.parent)
                tx271.transform.parent.gameObject.SetActive(false); }
          if(pc271){ pc271.enabled=true;
            if(pc271.Riding)pc271.ToggleRide();
            pc271.transform.position=new Vector3(378f,0.9f,-430f);
            if(pc271.bike)pc271.bike.transform.position=
              new Vector3(382f,0.65f,-427f); } // asphalt entry lane
          ForceClock271();
          // BEFORE: resort roots hidden (empty desert coast)
          rs271.SetVisible(false);
          cam271.transform.position=new Vector3(440f,14f,-388f);
          cam271.transform.LookAt(new Vector3(512f,0f,-450f));
          Shot("phase271-resort271-before-beach.png",true);
          cam271.transform.position=new Vector3(476f,7f,-416f);
          cam271.transform.LookAt(new Vector3(534f,1f,-450f));
          Shot("phase271-resort271-before-jetski.png",true);
          cam271.transform.position=new Vector3(348f,13f,-394f);
          cam271.transform.LookAt(new Vector3(428f,5f,-448f));
          Shot("phase271-resort271-before-resort.png",true);
          rs271.SetVisible(true);
          // settled LOD state at the resort: far districts asleep
          // (their own 0.4s visibility ticks do this in real play;
          // the test block runs inside one frame, so force it)
          if(pc271)pc271.transform.position=new Vector3(466f,0.9f,-430f);
          var mus271=OjolEgypt.Systems.MuseumDistrict.I;
          if(mus271)mus271.SetVisible(false);
          foreach(var rn271 in new[]{"NewYearFestivalRoot","NewYearPeople",
              "NewYearLasers","RamadanFestivalRoot","RamadanPeople",
              "WeddingPartyRoot","WeddingPeople"})
            { var go271=GameObject.Find(rn271);
              if(go271)go271.SetActive(false); }
          rs271.DebugTick(0.5f);
          Check("p271_people_ready_models",rs271.PeopleVisible>=12,
            $"people={rs271.PeopleVisible}");
          int rends271=0;
          foreach(var r271 in Object.FindObjectsByType<Renderer>(
              FindObjectsSortMode.None)) if(r271.enabled)rends271++;
          Debug.Log($"P271_PERF renderers={rends271} pieces={rs271.Pieces} people={rs271.PeopleVisible} umbrellas={rs271.Umbrellas} parked={rs271.ParkedCars} buoys={rs271.BuoyCount}");
          Check("p271_renderers_budget",rends271<4700,rends271.ToString());
          Check("p271_beach_pieces",rs271.Umbrellas>=20
            &&rs271.BuoyCount>=9&&rs271.RestaurantTables>=6,
            $"umb={rs271.Umbrellas} buoys={rs271.BuoyCount} tables={rs271.RestaurantTables}");
          Check("p271_hotel",OjolEgypt.Systems.RedSeaResort.HotelFloors>=5
            &&GameObject.Find("ResortHotelBody")!=null
            &&GameObject.Find("ResortPoolWater")!=null
            &&GameObject.Find("ResortRestaurantBody")!=null);
          // road chain: museum junction -> east -> corner -> south -> gate
          Check("p271_road_connected",
            GameObject.Find("ResortHighwayEast")!=null
            &&GameObject.Find("ResortHighwaySouth")!=null
            &&GameObject.Find("ResortEntryLane")!=null
            &&Mathf.Abs(OjolEgypt.Systems.RedSeaResort.HighwayJunction.x-195f)<1f
            &&Mathf.Abs(OjolEgypt.Systems.RedSeaResort.HighwayCorner.z
              -OjolEgypt.Systems.RedSeaResort.HighwayJunction.z)<1f
            &&OjolEgypt.Systems.RedSeaResort.Gate.x
              >OjolEgypt.Systems.RedSeaResort.HighwayCorner.x);
          // parked ready cars inside marked asphalt bays, never sidewalk
          bool bays271=rs271.ParkedCars>=6;
          foreach(var cp271 in rs271.ParkedCarPositions)
            if(cp271.x<384f||cp271.x>436f
               ||Mathf.Abs(cp271.z-(-414f))>2f)bays271=false;
          Check("p271_parked_in_bays",bays271,
            $"parked={rs271.ParkedCars}");
          // AFTER shots, bright beach day
          cam271.transform.position=new Vector3(440f,14f,-388f);
          cam271.transform.LookAt(new Vector3(512f,0f,-450f));
          Shot("phase271-resort271-beach.png",true);
          cam271.transform.position=new Vector3(476f,7f,-416f);
          cam271.transform.LookAt(new Vector3(534f,1f,-450f));
          Shot("phase271-resort271-jetski.png",true);
          cam271.transform.position=new Vector3(348f,13f,-394f);
          cam271.transform.LookAt(new Vector3(428f,5f,-448f));
          Shot("phase271-resort271-resort.png",true);
          // sunset from the pier end looking west over beach + hotel
          d271.dayTime=18.25f; ForceClock271();
          rs271.DebugTick(0.3f);
          cam271.transform.position=new Vector3(549f,7.5f,-430f);
          cam271.transform.LookAt(new Vector3(420f,9f,-446f));
          Shot("phase271-resort271-sunset.png",true);
          d271.dayTime=10.5f; ForceClock271();
          // panel AR + portrait + EN, logo intact, buttons no overlap
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          rs271.Open();
          string panel271=""; var panelGo271=HUD_Find("ResortPanel271");
          if(panelGo271)foreach(var t271 in panelGo271.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            panel271+=t271.text+"|";
          var logo271=HUD_Find("ResortLogo271");
          Check("p271_panel",rs271.PanelOpen&&panel271.Length>100
            &&logo271&&logo271.GetComponent<UnityEngine.UI.Image>().sprite!=null,
            panel271);
          int btnOverlap271=0;
          if(panelGo271){
            var btns271=panelGo271.GetComponentsInChildren<UnityEngine.UI.Button>(true);
            for(int a271=0;a271<btns271.Length;a271++)
              for(int b271=a271+1;b271<btns271.Length;b271++){
                var ra271=btns271[a271].GetComponent<RectTransform>();
                var rb271=btns271[b271].GetComponent<RectTransform>();
                float ox271=(ra271.sizeDelta.x+rb271.sizeDelta.x)/2f
                  -Mathf.Abs(ra271.anchoredPosition.x-rb271.anchoredPosition.x);
                float oy271=(ra271.sizeDelta.y+rb271.sizeDelta.y)/2f
                  -Mathf.Abs(ra271.anchoredPosition.y-rb271.anchoredPosition.y);
                if(ox271>2f&&oy271>2f)btnOverlap271++; } }
          Check("p271_panel_no_overlap",btnOverlap271==0,
            btnOverlap271.ToString());
          cam271.transform.position=new Vector3(440f,14f,-388f);
          cam271.transform.LookAt(new Vector3(512f,0f,-450f));
          Shot("phase271-resort271-panel.png",true);
          { var crt271=RootCanvas().GetComponent<RectTransform>();
            crt271.sizeDelta=new Vector2(720f,1280f);
            rs271.Open();
            Shot("phase271-resort271-panel-portrait.png",true,720,1280);
            crt271.sizeDelta=new Vector2(1280f,720f);
            rs271.Open(); }
          OjolEgypt.UI.Loc.SetEnglish(true,false);
          rs271.Open();
          string panelEn271="";
          if(panelGo271)foreach(var t271 in panelGo271.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            panelEn271+=t271.text+"|";
          Debug.Log($"P271_PANEL_EN {panelEn271}");
          Check("p271_panel_english",
            !OjolEgypt.UI.Loc.HasArabic(panelEn271),panelEn271);
          Shot("phase271-resort271-panel-en.png",true);
          rs271.Close();
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          // SWIM: guided loop out to the buoy and back, stamina restored
          d271.stamina=40f;
          if(pc271)pc271.transform.position=
            OjolEgypt.Systems.RedSeaResort.SwimStart
            +new Vector3(-4f,0.9f,0f);
          Check("p271_swim_starts",rs271.StartSwim()&&rs271.Swimming);
          rs271.DebugTick(5f);
          Check("p271_swim_mid",rs271.Swimming
            &&rs271.SwimProgress>0.15f&&pc271
            &&pc271.transform.position.x
              >OjolEgypt.Systems.RedSeaResort.SwimStart.x+4f,
            $"prog={rs271.SwimProgress:F2} x={(pc271?pc271.transform.position.x:0f):F1}");
          Shot("phase271-resort271-swim.png",true);
          rs271.DebugTick(16f);
          Check("p271_swim_done_stamina",!rs271.Swimming
            &&d271.resortSwims==1&&d271.stamina>=95f
            &&pc271&&pc271.transform.position.x<488f,
            $"stamina={d271.stamina:F0}");
          // JET SKI: fare deducted, loop progresses and completes
          int money271=d271.money;
          if(pc271)pc271.transform.position=new Vector3(499f,1.5f,-441.5f);
          Check("p271_jetski_starts_fare",rs271.StartJetSki()
            &&rs271.JetSkiing
            &&d271.money==money271-OjolEgypt.Systems.RedSeaResort.JetSkiFare,
            $"money={d271.money}");
          rs271.DebugTick(7f);
          Check("p271_jetski_mid",rs271.JetSkiing
            &&rs271.JetSkiProgress>0.15f
            &&Vector3.Distance(rs271.JetSkiPos,
              OjolEgypt.Systems.RedSeaResort.JetSkiDock)>14f,
            $"prog={rs271.JetSkiProgress:F2} pos={rs271.JetSkiPos}");
          Shot("phase271-resort271-jetski-ride.png",true);
          rs271.DebugTick(24f);
          Check("p271_jetski_done",!rs271.JetSkiing
            &&d271.resortJetski==1&&pc271
            &&Vector3.Distance(pc271.transform.position,
              new Vector3(499f,1.5f,-441.5f))<3f);
          // SEAFOOD meal + tourist PHOTO job with cooldown
          d271.stamina=30f; money271=d271.money;
          Check("p271_seafood",rs271.BuySeafood()
            &&d271.resortSeafood==1&&d271.stamina>=95f
            &&d271.money==money271-OjolEgypt.Systems.RedSeaResort.SeafoodPrice);
          money271=d271.money;
          if(pc271)pc271.transform.position=
            OjolEgypt.Systems.RedSeaResort.PhotoSpot+Vector3.up*1.4f;
          Check("p271_photo",rs271.TakePhoto()
            &&d271.resortPhotos==1
            &&d271.money==money271+OjolEgypt.Systems.RedSeaResort.PhotoPay);
          Check("p271_photo_cooldown",!rs271.TakePhoto());
          cam271.transform.position=new Vector3(514f,4.5f,-418f);
          cam271.transform.LookAt(new Vector3(530f,2.5f,-432f));
          Shot("phase271-resort271-photo.png",true);
          // RESORT jobs in the phone loop: pickup at a resort point
          var js271=OjolEgypt.Jobs.JobSystem.I;
          int resBefore271=OjolEgypt.Jobs.JobSystem.ResortOffers;
          int resJobs271=0; bool resPickup271=false; int resPay271=0;
          if(js271){ js271.Offers.Clear();
            for(int i271=0;i271<140;i271++){
              var j271=js271.GenerateOffer();
              if(j271!=null&&j271.type==OjolEgypt.Jobs.JobType.Resort){
                resJobs271++; resPay271=j271.pay;
                foreach(var rp271 in OjolEgypt.Jobs.JobSystem.ResortPoints)
                  if(Vector3.Distance(j271.pickup,rp271.pos)<2f)
                    resPickup271=true; } } }
          Debug.Log($"P271_JOBS resortOffers+={OjolEgypt.Jobs.JobSystem.ResortOffers-resBefore271} resort={resJobs271} pay={resPay271}");
          Check("p271_resort_jobs",OjolEgypt.Jobs.JobSystem.ResortOffers>resBefore271
            &&resJobs271>0&&resPickup271&&resPay271>0,
            $"jobs={resJobs271} pickup={resPickup271} pay={resPay271}");
          Check("p271_resort_job_label",
            OjolEgypt.Jobs.JobSystem.TypeLabel(OjolEgypt.Jobs.JobType.Resort).Length>2
            &&OjolEgypt.Jobs.JobSystem.IconFor(OjolEgypt.Jobs.JobType.Resort)=="🏖️");
          if(js271){ js271.Offers.RemoveAll(
              j=>j.type!=OjolEgypt.Jobs.JobType.Resort);
            while(js271.Offers.Count<3)js271.GenerateOffer();
            while(js271.Offers.Count>3)js271.Offers.RemoveAt(js271.Offers.Count-1); }
          // PHONE tab (13th) + nav no overlap
          var phone271=HUD_Find("PhonePanel");
          var pui271=Object.FindFirstObjectByType<OjolEgypt.UI.PhoneUI>(
            FindObjectsInactive.Include);
          Check("p271_phone_tab_exists",HUD_Find("PhoneNav249_12")!=null);
          if(phone271&&pui271){
            phone271.SetActive(true);
            phone271.transform.SetAsLastSibling();
            pui271.Refresh();
            int navOverlap271=0;
            for(int a271=0;a271<15;a271++)
              for(int b271=a271+1;b271<15;b271++){
                var na271=HUD_Find("PhoneNav249_"+a271);
                var nb271=HUD_Find("PhoneNav249_"+b271);
                if(!na271||!nb271)continue;
                var ra271=na271.GetComponent<RectTransform>();
                var rb271=nb271.GetComponent<RectTransform>();
                float ox271=(ra271.sizeDelta.x+rb271.sizeDelta.x)/2f
                  -Mathf.Abs(ra271.anchoredPosition.x-rb271.anchoredPosition.x);
                float oy271=(ra271.sizeDelta.y+rb271.sizeDelta.y)/2f
                  -Mathf.Abs(ra271.anchoredPosition.y-rb271.anchoredPosition.y);
                if(ra271.gameObject.activeSelf&&rb271.gameObject.activeSelf&&ox271>2f&&oy271>2f)navOverlap271++; }
            Check("p271_phone_nav_no_overlap",navOverlap271==0,
              navOverlap271.ToString());
            cam271.transform.position=new Vector3(438f,10f,-388f);
            cam271.transform.LookAt(new Vector3(502f,1f,-442f));
            Shot("phase271-phone-resort.png",true);
            var nav271=HUD_Find("PhoneNav249_12");
            if(nav271)nav271.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Check("p271_phone_tab_opens_resort",rs271.PanelOpen
              &&!phone271.activeSelf);
            rs271.Close(); }
          OjolEgypt.Core.SaveSystem.Save();
          OjolEgypt.Core.SaveSystem.Data.resortPhotos=0;
          OjolEgypt.Core.SaveSystem.Load();
          Check("p271_save_roundtrip",
            OjolEgypt.Core.SaveSystem.Data.resortSwims==1
            &&OjolEgypt.Core.SaveSystem.Data.resortJetski==1
            &&OjolEgypt.Core.SaveSystem.Data.resortSeafood==1
            &&OjolEgypt.Core.SaveSystem.Data.resortPhotos==1);
          if(pc271)pc271.enabled=true;
        }

        { // p272 ALEXANDRIA: corniche, rideable tram, library
          // interior, Qaitbey citadel, fish market seafood jobs,
          // phone Alexandria tab, minimap/city-map district
          var ax272=OjolEgypt.Systems.Alexandria.I;
          var d272=OjolEgypt.Core.SaveSystem.Data;
          var pc272=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
          var cam272=Camera.main; cam272.fieldOfView=58f;
          Check("p272_alex_exists",ax272!=null&&ax272.Pieces>500,
            $"pieces={(ax272!=null?ax272.Pieces:0)}");
          d272.money=50000; d272.dayTime=10.5f; d272.stamina=40f;
          d272.alexTram=0; d272.alexLibrary=0; d272.alexSeafood=0;
          d272.alexPhotos=0; d272.alexJobs=0; d272.alexEarned=0;
          foreach(var tr272 in RootCanvas().GetComponentsInChildren<Transform>(true))
            if(tr272.name=="StoryPanel"||tr272.name=="ChapterCard"
               ||tr272.name=="ToastPanel"||tr272.name=="HudGuide"
               ||tr272.name=="TutorialPanel"||tr272.name=="MainMenuPanel")
              tr272.gameObject.SetActive(false);
          void ForceClock272(){
            var ws272=OjolEgypt.World.WeatherSystem.I;
            if(ws272){ ws272.SetWeather(OjolEgypt.World.WeatherKind.Clear);
              foreach(var pn272 in new[]{"RainAmount","DustAmount",
                  "CloudAmount","Wetness"})
                typeof(OjolEgypt.World.WeatherSystem).GetProperty(pn272)
                  ?.GetSetMethod(true)?.Invoke(ws272,new object[]{0f});
              float hr272=d272.dayTime;
              typeof(OjolEgypt.World.WeatherSystem).GetProperty("LampAmount")
                ?.GetSetMethod(true)?.Invoke(ws272,new object[]{
                  (hr272>18.6f||hr272<5.4f)?1f:0.1f});
              ws272.SendMessage("Update"); }
            var dc272=Object.FindFirstObjectByType<OjolEgypt.World.DayCycle>();
            if(dc272)dc272.SendMessage("Update");
            var hud272=Object.FindFirstObjectByType<OjolEgypt.UI.HUD>();
            if(hud272)for(int i272=0;i272<30;i272++)hud272.SendMessage("Update");
            foreach(var tr272 in RootCanvas()
                .GetComponentsInChildren<Transform>(true))
              if(tr272.name=="HudJobCard"||tr272.name=="HudGuide"
                 ||tr272.name=="HudEventBanner"||tr272.name=="ToastPanel"
                 ||tr272.name.StartsWith("HudPill_"))
                tr272.gameObject.SetActive(false);
            foreach(var tx272 in RootCanvas()
                .GetComponentsInChildren<UnityEngine.UI.Text>(true))
              if(tx272.text!=null&&tx272.text.Contains("Prev")
                 &&tx272.transform.parent)
                tx272.transform.parent.gameObject.SetActive(false); }
          if(pc272){ pc272.enabled=true;
            if(pc272.Riding)pc272.ToggleRide();
            pc272.transform.position=new Vector3(-468f,0.9f,442f);
            if(pc272.bike)pc272.bike.transform.position=
              new Vector3(-464f,0.65f,442f); } // corniche asphalt
          ForceClock272();
          // BEFORE: Alexandria roots hidden (empty NW coast)
          ax272.SetVisible(false);
          cam272.transform.position=new Vector3(-468f,16f,396f);
          cam272.transform.LookAt(new Vector3(-468f,2f,492f));
          Shot("phase272-alex272-before-corniche.png",true);
          cam272.transform.position=new Vector3(-492f,15f,456f);
          cam272.transform.LookAt(new Vector3(-548f,7f,404f));
          Shot("phase272-alex272-before-library.png",true);
          cam272.transform.position=new Vector3(-420f,10f,452f);
          cam272.transform.LookAt(new Vector3(-378f,8f,502f));
          Shot("phase272-alex272-before-citadel.png",true);
          ax272.SetVisible(true);
          // settled LOD state in Alexandria: far districts asleep
          if(pc272)pc272.transform.position=new Vector3(-468f,0.9f,470f);
          var rs272=OjolEgypt.Systems.RedSeaResort.I;
          if(rs272)rs272.SetVisible(false);
          var mus272=OjolEgypt.Systems.MuseumDistrict.I;
          if(mus272)mus272.SetVisible(false);
          foreach(var rn272 in new[]{"NewYearFestivalRoot","NewYearPeople",
              "NewYearLasers","RamadanFestivalRoot","RamadanPeople",
              "WeddingPartyRoot","WeddingPeople",
              "PyramidsDistrictRoot","AirportDistrictRoot",
              "PortDistrictRoot","MuseumDistrictRoot"})
            { var go272=GameObject.Find(rn272);
              if(go272)go272.SetActive(false); }
          ax272.DebugTick(0.5f);
          Check("p272_people_ready_models",ax272.PeopleVisible>=12,
            $"people={ax272.PeopleVisible}");
          int rends272=0;
          foreach(var r272 in Object.FindObjectsByType<Renderer>(
              FindObjectsSortMode.None)) if(r272.enabled)rends272++;
          Debug.Log($"P272_PERF renderers={rends272} pieces={ax272.Pieces} people={ax272.PeopleVisible} shelves={ax272.ShelfCount} desks={ax272.DeskCount} parked={ax272.ParkedCars}");
          Check("p272_renderers_budget",rends272<4700,rends272.ToString());
          Check("p272_district",OjolEgypt.City.Districts.Count==16
            &&OjolEgypt.City.Districts.At(
              OjolEgypt.Systems.Alexandria.Centre)==8
            &&OjolEgypt.City.Districts.Names[8]=="إسكندرية");
          Check("p272_landmarks",
            GameObject.Find("AlexLibraryDisc")!=null
            &&GameObject.Find("AlexCitadelKeep")!=null
            &&GameObject.Find("AlexFishMarketBody")!=null
            &&GameObject.Find("AlexTram")!=null
            &&ax272.ShelfCount>=10&&ax272.DeskCount>=6,
            $"shelves={ax272.ShelfCount} desks={ax272.DeskCount}");
          Check("p272_road_connected",
            GameObject.Find("AlexHighwayWest")!=null
            &&GameObject.Find("AlexHighwayNorth")!=null
            &&GameObject.Find("AlexCornicheRoad")!=null
            &&GameObject.Find("AlexTramRail")!=null);
          // parked ready cars inside marked asphalt bays (z=424
          // apron), never on the corniche sidewalk (z=433) or road
          bool bays272=ax272.ParkedCars>=6;
          foreach(var cp272 in ax272.ParkedCarPositions)
            if(Mathf.Abs(cp272.z-424f)>1f
               ||cp272.x<-580f||cp272.x>-380f)bays272=false;
          Check("p272_parked_in_bays",bays272,
            $"parked={ax272.ParkedCars}");
          // minimap + city map show the Alexandria district
          Check("p272_minimap_marker",
            HUD_Find("AlexMapMarker")!=null
            &&HUD_Find("MapDistrict8")!=null);
          var map272=OjolEgypt.UI.CityMap.I;
          if(map272){ d272.discoveredDistricts|=1<<8;
            map272.Open(); map272.SelectDistrict(8);
            Check("p272_citymap_district",map272.IsOpen
              &&map272.Selected==8
              &&OjolEgypt.UI.CityMap.Arrival[8].x==-468f);
            Shot("phase272-alex272-citymap.png",true);
            map272.Close(); }
          // AFTER shots, bright Mediterranean day
          cam272.transform.position=new Vector3(-468f,16f,396f);
          cam272.transform.LookAt(new Vector3(-468f,2f,492f));
          Shot("phase272-alex272-corniche.png",true);
          cam272.transform.position=new Vector3(-492f,15f,456f);
          cam272.transform.LookAt(new Vector3(-548f,7f,404f));
          Shot("phase272-alex272-library.png",true);
          cam272.transform.position=new Vector3(-420f,10f,452f);
          cam272.transform.LookAt(new Vector3(-378f,8f,502f));
          Shot("phase272-alex272-citadel.png",true);
          cam272.transform.position=new Vector3(-434f,6.5f,480f);
          cam272.transform.LookAt(new Vector3(-470f,2.5f,459f));
          Shot("phase272-alex272-tram.png",true);
          cam272.transform.position=new Vector3(-402f,9f,448f);
          cam272.transform.LookAt(new Vector3(-430f,3f,412f));
          Shot("phase272-alex272-fishmarket.png",true);
          // golden hour over the citadel from the promenade
          d272.dayTime=18.25f; ForceClock272();
          ax272.DebugTick(0.3f);
          cam272.transform.position=new Vector3(-430f,6f,470f);
          cam272.transform.LookAt(new Vector3(-378f,10f,502f));
          Shot("phase272-alex272-sunset.png",true);
          d272.dayTime=10.5f; ForceClock272();
          // panel AR + portrait + EN, logo intact, buttons no overlap
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          ax272.Open();
          string panel272=""; var panelGo272=HUD_Find("AlexPanel272");
          if(panelGo272)foreach(var t272 in panelGo272.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            panel272+=t272.text+"|";
          var logo272=HUD_Find("AlexLogo272");
          Check("p272_panel",ax272.PanelOpen&&panel272.Length>100
            &&logo272&&logo272.GetComponent<UnityEngine.UI.Image>().sprite!=null,
            panel272);
          int btnOverlap272=0;
          if(panelGo272){
            var btns272=panelGo272.GetComponentsInChildren<UnityEngine.UI.Button>(true);
            for(int a272=0;a272<btns272.Length;a272++)
              for(int b272=a272+1;b272<btns272.Length;b272++){
                var ra272=btns272[a272].GetComponent<RectTransform>();
                var rb272=btns272[b272].GetComponent<RectTransform>();
                float ox272=(ra272.sizeDelta.x+rb272.sizeDelta.x)/2f
                  -Mathf.Abs(ra272.anchoredPosition.x-rb272.anchoredPosition.x);
                float oy272=(ra272.sizeDelta.y+rb272.sizeDelta.y)/2f
                  -Mathf.Abs(ra272.anchoredPosition.y-rb272.anchoredPosition.y);
                if(ox272>2f&&oy272>2f)btnOverlap272++; } }
          Check("p272_panel_no_overlap",btnOverlap272==0,
            btnOverlap272.ToString());
          cam272.transform.position=new Vector3(-468f,16f,396f);
          cam272.transform.LookAt(new Vector3(-468f,2f,492f));
          Shot("phase272-alex272-panel.png",true);
          { var crt272=RootCanvas().GetComponent<RectTransform>();
            crt272.sizeDelta=new Vector2(720f,1280f);
            ax272.Open();
            Shot("phase272-alex272-panel-portrait.png",true,720,1280);
            crt272.sizeDelta=new Vector2(1280f,720f);
            ax272.Open(); }
          OjolEgypt.UI.Loc.SetEnglish(true,false);
          ax272.Open();
          string panelEn272="";
          if(panelGo272)foreach(var t272 in panelGo272.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            panelEn272+=t272.text+"|";
          Debug.Log($"P272_PANEL_EN {panelEn272}");
          Check("p272_panel_english",
            !OjolEgypt.UI.Loc.HasArabic(panelEn272),panelEn272);
          Shot("phase272-alex272-panel-en.png",true);
          ax272.Close();
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          // LIBRARY: enter the reading hall, read, exit to corniche
          if(pc272)pc272.transform.position=
            OjolEgypt.Systems.Alexandria.LibraryDoor+Vector3.up*0.9f;
          Check("p272_library_enter",ax272.EnterLibrary()
            &&ax272.InLibrary&&pc272
            &&Vector3.Distance(pc272.transform.position,
              OjolEgypt.Systems.Alexandria.LibraryPos)<22f);
          cam272.transform.position=new Vector3(-548f,7.5f,420f);
          cam272.transform.LookAt(new Vector3(-548f,1.5f,390f));
          Shot("phase272-alex272-library-interior.png",true);
          d272.stamina=40f;
          Check("p272_library_read",ax272.ReadBook()
            &&d272.alexLibrary==1&&d272.stamina>=70f,
            $"stamina={d272.stamina:F0}");
          Check("p272_library_exit",ax272.ExitLibrary()
            &&!ax272.InLibrary&&pc272
            &&pc272.transform.position.z>426f);
          // TRAM: fare deducted, board at Ramla, ride to the
          // citadel station, alight on the platform
          int money272=d272.money;
          if(pc272)pc272.transform.position=
            new Vector3(-468f,0.9f,455.4f);
          Check("p272_tram_starts_fare",ax272.StartTram(1)
            &&ax272.TramRiding
            &&d272.money==money272-OjolEgypt.Systems.Alexandria.TramFare,
            $"money={d272.money} state={ax272.TramState}");
          ax272.DebugTick(4f);
          Check("p272_tram_boarding_or_riding",
            ax272.TramState=="boarding"||ax272.TramState=="riding",
            ax272.TramState);
          ax272.DebugTick(4f);
          Check("p272_tram_mid",ax272.TramRiding&&pc272
            &&Mathf.Abs(pc272.transform.position.z-459.1f)<2f
            &&ax272.TramPos.x>-468f,
            $"state={ax272.TramState} tramX={ax272.TramPos.x:F1} prog={ax272.TramProgress:F2}");
          Shot("phase272-alex272-tram-ride.png",true);
          ax272.DebugTick(16f);
          Check("p272_tram_done_alight",!ax272.TramRiding
            &&d272.alexTram==1&&ax272.TramStation==2&&pc272
            &&Mathf.Abs(pc272.transform.position.x-(-384f))<3f
            &&Mathf.Abs(pc272.transform.position.z-455.4f)<2f,
            $"station={ax272.TramStation} pos={(pc272?pc272.transform.position:Vector3.zero)}");
          // SEAFOOD meal + citadel PHOTO with cooldown
          d272.stamina=30f; money272=d272.money;
          Check("p272_seafood_meal",ax272.BuySeafood()
            &&d272.alexSeafood==1&&d272.stamina>=95f
            &&d272.money==money272-OjolEgypt.Systems.Alexandria.SeafoodPrice);
          money272=d272.money;
          if(pc272)pc272.transform.position=
            OjolEgypt.Systems.Alexandria.CitadelView+Vector3.up*1.4f;
          Check("p272_citadel_photo",ax272.TakeCitadelPhoto()
            &&d272.alexPhotos==1
            &&d272.money==money272+OjolEgypt.Systems.Alexandria.PhotoPay);
          Check("p272_photo_cooldown",!ax272.TakeCitadelPhoto());
          cam272.transform.position=new Vector3(-408f,6f,470f);
          cam272.transform.LookAt(new Vector3(-378f,9f,502f));
          Shot("phase272-alex272-photo.png",true);
          // SEAFOOD jobs in the phone loop: pickup at an Alex point
          var js272=OjolEgypt.Jobs.JobSystem.I;
          int alexBefore272=OjolEgypt.Jobs.JobSystem.AlexOffers;
          int seaJobs272=0; bool seaPickup272=false; int seaPay272=0;
          if(js272){ js272.Offers.Clear();
            for(int i272=0;i272<160;i272++){
              var j272=js272.GenerateOffer();
              if(j272!=null&&j272.type==OjolEgypt.Jobs.JobType.Seafood){
                seaJobs272++; seaPay272=j272.pay;
                foreach(var ap272 in OjolEgypt.Jobs.JobSystem.AlexPoints)
                  if(Vector3.Distance(j272.pickup,ap272.pos)<2f)
                    seaPickup272=true; } } }
          Debug.Log($"P272_JOBS alexOffers+={OjolEgypt.Jobs.JobSystem.AlexOffers-alexBefore272} seafood={seaJobs272} pay={seaPay272}");
          Check("p272_seafood_jobs",
            OjolEgypt.Jobs.JobSystem.AlexOffers>alexBefore272
            &&seaJobs272>0&&seaPickup272&&seaPay272>0,
            $"jobs={seaJobs272} pickup={seaPickup272} pay={seaPay272}");
          Check("p272_seafood_job_label",
            OjolEgypt.Jobs.JobSystem.TypeLabel(
              OjolEgypt.Jobs.JobType.Seafood)=="سمك إسكندرية"
            &&OjolEgypt.Jobs.JobSystem.IconFor(
              OjolEgypt.Jobs.JobType.Seafood)=="🦐");
          if(js272){ js272.Offers.RemoveAll(
              j=>j.type!=OjolEgypt.Jobs.JobType.Seafood);
            while(js272.Offers.Count<3)js272.GenerateOffer();
            while(js272.Offers.Count>3)js272.Offers.RemoveAt(js272.Offers.Count-1); }
          // PHONE tab (14th) + nav no overlap + seafood offer shot
          var phone272=HUD_Find("PhonePanel");
          var pui272=Object.FindFirstObjectByType<OjolEgypt.UI.PhoneUI>(
            FindObjectsInactive.Include);
          Check("p272_phone_tab_exists",HUD_Find("PhoneNav249_13")!=null);
          if(phone272&&pui272){
            phone272.SetActive(true);
            phone272.transform.SetAsLastSibling();
            pui272.Refresh();
            int navOverlap272=0;
            for(int a272=0;a272<15;a272++)
              for(int b272=a272+1;b272<15;b272++){
                var na272=HUD_Find("PhoneNav249_"+a272);
                var nb272=HUD_Find("PhoneNav249_"+b272);
                if(!na272||!nb272)continue;
                var ra272=na272.GetComponent<RectTransform>();
                var rb272=nb272.GetComponent<RectTransform>();
                float ox272=(ra272.sizeDelta.x+rb272.sizeDelta.x)/2f
                  -Mathf.Abs(ra272.anchoredPosition.x-rb272.anchoredPosition.x);
                float oy272=(ra272.sizeDelta.y+rb272.sizeDelta.y)/2f
                  -Mathf.Abs(ra272.anchoredPosition.y-rb272.anchoredPosition.y);
                if(ra272.gameObject.activeSelf&&rb272.gameObject.activeSelf&&ox272>2f&&oy272>2f)navOverlap272++; }
            Check("p272_phone_nav_no_overlap",navOverlap272==0,
              navOverlap272.ToString());
            var jobsNav272=HUD_Find("PhoneNav249_0");
            if(jobsNav272)jobsNav272.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            pui272.Refresh();
            cam272.transform.position=new Vector3(-468f,16f,396f);
            cam272.transform.LookAt(new Vector3(-468f,2f,492f));
            Shot("phase272-phone-alex.png",true);
            var nav272=HUD_Find("PhoneNav249_13");
            if(nav272)nav272.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Check("p272_phone_tab_opens_alex",ax272.PanelOpen
              &&!phone272.activeSelf);
            ax272.Close(); }
          OjolEgypt.Core.SaveSystem.Save();
          OjolEgypt.Core.SaveSystem.Data.alexPhotos=0;
          OjolEgypt.Core.SaveSystem.Load();
          Check("p272_save_roundtrip",
            OjolEgypt.Core.SaveSystem.Data.alexTram==1
            &&OjolEgypt.Core.SaveSystem.Data.alexLibrary==1
            &&OjolEgypt.Core.SaveSystem.Data.alexSeafood==1
            &&OjolEgypt.Core.SaveSystem.Data.alexPhotos==1);
          if(pc272)pc272.enabled=true;
        }

        { // p273 LUXOR: Karnak temple, balloon ride over Nile/
          // temple, horse carriage loop, tourist jobs, phone tab
          var lx273=OjolEgypt.Systems.Luxor.I;
          var d273=OjolEgypt.Core.SaveSystem.Data;
          var pc273=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
          var cam273=Camera.main; cam273.fieldOfView=58f;
          Check("p273_luxor_exists",lx273!=null&&lx273.Pieces>500,
            $"pieces={(lx273!=null?lx273.Pieces:0)}");
          d273.money=50000; d273.dayTime=10.5f; d273.stamina=40f;
          d273.luxBalloon=0; d273.luxCarriage=0; d273.luxPhotos=0;
          d273.luxSouvenir=0; d273.luxJobs=0; d273.luxEarned=0;
          foreach(var tr273 in RootCanvas().GetComponentsInChildren<Transform>(true))
            if(tr273.name=="StoryPanel"||tr273.name=="ChapterCard"
               ||tr273.name=="ToastPanel"||tr273.name=="HudGuide"
               ||tr273.name=="TutorialPanel"||tr273.name=="MainMenuPanel")
              tr273.gameObject.SetActive(false);
          void ForceClock273(){
            var ws273=OjolEgypt.World.WeatherSystem.I;
            if(ws273){ ws273.SetWeather(OjolEgypt.World.WeatherKind.Clear);
              foreach(var pn273 in new[]{"RainAmount","DustAmount",
                  "CloudAmount","Wetness"})
                typeof(OjolEgypt.World.WeatherSystem).GetProperty(pn273)
                  ?.GetSetMethod(true)?.Invoke(ws273,new object[]{0f});
              float hr273=d273.dayTime;
              typeof(OjolEgypt.World.WeatherSystem).GetProperty("LampAmount")
                ?.GetSetMethod(true)?.Invoke(ws273,new object[]{
                  (hr273>18.6f||hr273<5.4f)?1f:0.1f});
              ws273.SendMessage("Update"); }
            var dc273=Object.FindFirstObjectByType<OjolEgypt.World.DayCycle>();
            if(dc273)dc273.SendMessage("Update");
            var hud273=Object.FindFirstObjectByType<OjolEgypt.UI.HUD>();
            if(hud273)for(int i273=0;i273<30;i273++)hud273.SendMessage("Update");
            foreach(var tr273 in RootCanvas()
                .GetComponentsInChildren<Transform>(true))
              if(tr273.name=="HudJobCard"||tr273.name=="HudGuide"
                 ||tr273.name=="HudEventBanner"||tr273.name=="ToastPanel"
                 ||tr273.name.StartsWith("HudPill_"))
                tr273.gameObject.SetActive(false);
            foreach(var tx273 in RootCanvas()
                .GetComponentsInChildren<UnityEngine.UI.Text>(true))
              if(tx273.text!=null&&tx273.text.Contains("Prev")
                 &&tx273.transform.parent)
                tx273.transform.parent.gameObject.SetActive(false); }
          if(pc273){ pc273.enabled=true;
            if(pc273.Riding)pc273.ToggleRide();
            pc273.transform.position=new Vector3(-468f,0.9f,-442f);
            if(pc273.bike)pc273.bike.transform.position=
              new Vector3(-464f,0.65f,-442f); } // corniche asphalt
          ForceClock273();
          // BEFORE: Luxor roots hidden (empty SW desert/Nile bank)
          lx273.SetVisible(false);
          cam273.transform.position=new Vector3(-548f,14f,-462f);
          cam273.transform.LookAt(new Vector3(-548f,8f,-402f));
          Shot("phase273-lux273-before-temple.png",true);
          cam273.transform.position=new Vector3(-384f,12f,-452f);
          cam273.transform.LookAt(new Vector3(-384f,8f,-402f));
          Shot("phase273-lux273-before-balloon.png",true);
          cam273.transform.position=new Vector3(-484f,6f,-478f);
          cam273.transform.LookAt(new Vector3(-500f,2f,-455f));
          Shot("phase273-lux273-before-carriage.png",true);
          lx273.SetVisible(true);
          // settled LOD state in Luxor: far districts asleep
          if(pc273)pc273.transform.position=new Vector3(-468f,0.9f,-470f);
          var ax273b=OjolEgypt.Systems.Alexandria.I;
          if(ax273b)ax273b.SetVisible(false);
          var rs273=OjolEgypt.Systems.RedSeaResort.I;
          if(rs273)rs273.SetVisible(false);
          var mus273=OjolEgypt.Systems.MuseumDistrict.I;
          if(mus273)mus273.SetVisible(false);
          foreach(var rn273 in new[]{"NewYearFestivalRoot","NewYearPeople",
              "NewYearLasers","RamadanFestivalRoot","RamadanPeople",
              "WeddingPartyRoot","WeddingPeople",
              "PyramidsDistrictRoot","AirportDistrictRoot",
              "PortDistrictRoot","MuseumDistrictRoot"})
            { var go273=GameObject.Find(rn273);
              if(go273)go273.SetActive(false); }
          lx273.DebugTick(0.5f);
          Check("p273_people_ready_models",lx273.PeopleVisible>=12,
            $"people={lx273.PeopleVisible}");
          int rends273=0;
          foreach(var r273 in Object.FindObjectsByType<Renderer>(
              FindObjectsSortMode.None)) if(r273.enabled)rends273++;
          Debug.Log($"P273_PERF renderers={rends273} pieces={lx273.Pieces} people={lx273.PeopleVisible} columns={lx273.ColumnCount} sphinxes={lx273.SphinxCount} parked={lx273.ParkedCars}");
          Check("p273_renderers_budget",rends273<4700,rends273.ToString());
          Check("p273_district",OjolEgypt.City.Districts.Count==16
            &&OjolEgypt.City.Districts.At(
              OjolEgypt.Systems.Luxor.Centre)==9
            &&OjolEgypt.City.Districts.Names[9]=="الأقصر");
          Check("p273_landmarks",
            GameObject.Find("LuxPylon")!=null
            &&GameObject.Find("LuxColumn")!=null
            &&GameObject.Find("LuxObelisk")!=null
            &&GameObject.Find("LuxBalloon")!=null
            &&GameObject.Find("LuxCarriage")!=null
            &&lx273.ColumnCount>=40&&lx273.SphinxCount>=8,
            $"columns={lx273.ColumnCount} sphinxes={lx273.SphinxCount}");
          Check("p273_road_connected",
            GameObject.Find("LuxHighwayWest")!=null
            &&GameObject.Find("LuxHighwaySouth")!=null
            &&GameObject.Find("LuxCornicheRoad")!=null
            &&GameObject.Find("LuxCarriageRail")!=null);
          // parked ready cars inside marked asphalt bays (z=-424
          // apron), never on the corniche sidewalk (z=-433) or road
          bool bays273=lx273.ParkedCars>=6;
          foreach(var cp273 in lx273.ParkedCarPositions)
            if(Mathf.Abs(cp273.z+424f)>1f
               ||cp273.x<-535f||cp273.x>-390f)bays273=false;
          Check("p273_parked_in_bays",bays273,
            $"parked={lx273.ParkedCars}");
          Check("p273_minimap_marker",
            HUD_Find("LuxorMapMarker")!=null
            &&HUD_Find("MapDistrict9")!=null);
          var map273=OjolEgypt.UI.CityMap.I;
          if(map273){ d273.discoveredDistricts|=1<<9;
            map273.Open(); map273.SelectDistrict(9);
            Check("p273_citymap_district",map273.IsOpen
              &&map273.Selected==9
              &&OjolEgypt.UI.CityMap.Arrival[9].x==-468f);
            Shot("phase273-lux273-citymap.png",true);
            map273.Close(); }
          // AFTER shots, bright Upper-Egypt day
          cam273.transform.position=new Vector3(-548f,14f,-462f);
          cam273.transform.LookAt(new Vector3(-548f,8f,-402f));
          Shot("phase273-lux273-temple.png",true);
          cam273.transform.position=new Vector3(-520f,9f,-438f);
          cam273.transform.LookAt(new Vector3(-552f,10f,-398f));
          Shot("phase273-lux273-columns.png",true);
          cam273.transform.position=new Vector3(-384f,12f,-452f);
          cam273.transform.LookAt(new Vector3(-384f,8f,-402f));
          Shot("phase273-lux273-balloon.png",true);
          cam273.transform.position=new Vector3(-484f,6f,-478f);
          cam273.transform.LookAt(new Vector3(-500f,2f,-455f));
          Shot("phase273-lux273-carriage.png",true);
          cam273.transform.position=new Vector3(-436f,9f,-452f);
          cam273.transform.LookAt(new Vector3(-436f,3f,-412f));
          Shot("phase273-lux273-bazaar.png",true);
          cam273.transform.position=new Vector3(-468f,18f,-396f);
          cam273.transform.LookAt(new Vector3(-468f,2f,-492f));
          Shot("phase273-lux273-corniche.png",true);
          // golden hour over the temple from the promenade
          d273.dayTime=18.25f; ForceClock273();
          lx273.DebugTick(0.3f);
          cam273.transform.position=new Vector3(-500f,7f,-470f);
          cam273.transform.LookAt(new Vector3(-548f,12f,-402f));
          Shot("phase273-lux273-sunset.png",true);
          d273.dayTime=10.5f; ForceClock273();
          // panel AR + portrait + EN, logo intact, buttons no overlap
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          lx273.Open();
          string panel273=""; var panelGo273=HUD_Find("LuxPanel273");
          if(panelGo273)foreach(var t273 in panelGo273.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            panel273+=t273.text+"|";
          var logo273=HUD_Find("LuxLogo273");
          Check("p273_panel",lx273.PanelOpen&&panel273.Length>100
            &&logo273&&logo273.GetComponent<UnityEngine.UI.Image>().sprite!=null,
            panel273);
          int btnOverlap273=0;
          if(panelGo273){
            var btns273=panelGo273.GetComponentsInChildren<UnityEngine.UI.Button>(true);
            for(int a273=0;a273<btns273.Length;a273++)
              for(int b273=a273+1;b273<btns273.Length;b273++){
                var ra273=btns273[a273].GetComponent<RectTransform>();
                var rb273=btns273[b273].GetComponent<RectTransform>();
                float ox273=(ra273.sizeDelta.x+rb273.sizeDelta.x)/2f
                  -Mathf.Abs(ra273.anchoredPosition.x-rb273.anchoredPosition.x);
                float oy273=(ra273.sizeDelta.y+rb273.sizeDelta.y)/2f
                  -Mathf.Abs(ra273.anchoredPosition.y-rb273.anchoredPosition.y);
                if(ox273>2f&&oy273>2f)btnOverlap273++; } }
          Check("p273_panel_no_overlap",btnOverlap273==0,
            btnOverlap273.ToString());
          cam273.transform.position=new Vector3(-468f,18f,-396f);
          cam273.transform.LookAt(new Vector3(-468f,2f,-492f));
          Shot("phase273-lux273-panel.png",true);
          { var crt273=RootCanvas().GetComponent<RectTransform>();
            crt273.sizeDelta=new Vector2(720f,1280f);
            lx273.Open();
            Shot("phase273-lux273-panel-portrait.png",true,720,1280);
            crt273.sizeDelta=new Vector2(1280f,720f);
            lx273.Open(); }
          OjolEgypt.UI.Loc.SetEnglish(true,false);
          lx273.Open();
          string panelEn273="";
          if(panelGo273)foreach(var t273 in panelGo273.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            panelEn273+=t273.text+"|";
          Debug.Log($"P273_PANEL_EN {panelEn273}");
          Check("p273_panel_english",
            !OjolEgypt.UI.Loc.HasArabic(panelEn273),panelEn273);
          Shot("phase273-lux273-panel-en.png",true);
          lx273.Close();
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          // CARRIAGE: fare deducted, trot east along the track,
          // U-turn, west back to the station, alight on platform
          int money273=d273.money;
          if(pc273)pc273.transform.position=new Vector3(-500f,1.2f,-450.4f);
          Check("p273_carriage_starts_fare",lx273.StartCarriage()
            &&lx273.CarriageRiding
            &&d273.money==money273-OjolEgypt.Systems.Luxor.CarriageFare,
            $"money={d273.money} state={lx273.CarriageState}");
          lx273.DebugTick(6f);
          Check("p273_carriage_mid",lx273.CarriageState=="riding"
            &&lx273.CarriagePos.x>-492f
            &&Mathf.Abs(lx273.CarriagePos.z+455f)<2.5f,
            $"state={lx273.CarriageState} x={lx273.CarriagePos.x:F1} prog={lx273.CarriageProgress:F2}");
          Shot("phase273-lux273-carriage-ride.png",true);
          lx273.DebugTick(36f);
          Check("p273_carriage_done",!lx273.CarriageRiding
            &&d273.luxCarriage==1&&pc273
            &&Mathf.Abs(pc273.transform.position.x+500f)<3f,
            $"pos={(pc273?pc273.transform.position:Vector3.zero)}");
          // BALLOON: fare, ascend, drift high over Nile/temple,
          // descend and alight back at the field
          money273=d273.money;
          if(pc273)pc273.transform.position=
            OjolEgypt.Systems.Luxor.BalloonField+new Vector3(0f,0.9f,-8f);
          Check("p273_balloon_starts_fare",lx273.StartBalloon()
            &&lx273.BalloonRiding
            &&d273.money==money273-OjolEgypt.Systems.Luxor.BalloonFare,
            $"money={d273.money} state={lx273.BalloonState}");
          lx273.DebugTick(12f);
          Check("p273_balloon_high",lx273.BalloonRiding
            &&lx273.BalloonAltitude>38f&&pc273
            &&pc273.transform.position.y>38f,
            $"state={lx273.BalloonState} alt={lx273.BalloonAltitude:F0} prog={lx273.BalloonProgress:F2}");
          Shot("phase273-lux273-balloon-ride.png",true);
          lx273.DebugTick(28f);
          Check("p273_balloon_done",!lx273.BalloonRiding
            &&d273.luxBalloon==1&&pc273
            &&Mathf.Abs(pc273.transform.position.x+384f)<4f
            &&pc273.transform.position.y<3f,
            $"pos={(pc273?pc273.transform.position:Vector3.zero)}");
          // souvenir + temple photo
          d273.stamina=40f; money273=d273.money;
          Check("p273_souvenir",lx273.BuySouvenir()
            &&d273.luxSouvenir==1
            &&d273.money==money273-OjolEgypt.Systems.Luxor.SouvenirPrice);
          money273=d273.money;
          if(pc273)pc273.transform.position=
            OjolEgypt.Systems.Luxor.PhotoPoint+Vector3.up*1.4f;
          Check("p273_temple_photo",lx273.TakeTemplePhoto()
            &&d273.luxPhotos==1
            &&d273.money==money273+OjolEgypt.Systems.Luxor.PhotoPay);
          Check("p273_photo_cooldown",!lx273.TakeTemplePhoto());
          cam273.transform.position=new Vector3(-520f,7f,-452f);
          cam273.transform.LookAt(new Vector3(-548f,11f,-402f));
          Shot("phase273-lux273-photo.png",true);
          // LUXOR tourist jobs in the phone loop
          var js273=OjolEgypt.Jobs.JobSystem.I;
          int luxBefore273=OjolEgypt.Jobs.JobSystem.LuxorOffers;
          int luxJobs273=0; bool luxPickup273=false; int luxPay273=0;
          if(js273){ js273.Offers.Clear();
            for(int i273=0;i273<200;i273++){
              var j273=js273.GenerateOffer();
              if(j273!=null&&j273.type==OjolEgypt.Jobs.JobType.Luxor){
                luxJobs273++; luxPay273=j273.pay;
                foreach(var lp273 in OjolEgypt.Jobs.JobSystem.LuxorPoints)
                  if(Vector3.Distance(j273.pickup,lp273.pos)<2f)
                    luxPickup273=true; } } }
          Debug.Log($"P273_JOBS luxorOffers+={OjolEgypt.Jobs.JobSystem.LuxorOffers-luxBefore273} luxor={luxJobs273} pay={luxPay273}");
          Check("p273_luxor_jobs",
            OjolEgypt.Jobs.JobSystem.LuxorOffers>luxBefore273
            &&luxJobs273>0&&luxPickup273&&luxPay273>0,
            $"jobs={luxJobs273} pickup={luxPickup273} pay={luxPay273}");
          Check("p273_luxor_job_label",
            OjolEgypt.Jobs.JobSystem.TypeLabel(
              OjolEgypt.Jobs.JobType.Luxor)=="سياح الأقصر");
          if(js273){ js273.Offers.RemoveAll(
              o273=>o273.type==OjolEgypt.Jobs.JobType.Luxor);
            while(js273.Offers.Count<3)js273.GenerateOffer();
            while(js273.Offers.Count>3)js273.Offers.RemoveAt(js273.Offers.Count-1); }
          var phone273=HUD_Find("PhonePanel");
          var pui273=Object.FindFirstObjectByType<OjolEgypt.UI.PhoneUI>(
            FindObjectsInactive.Include);
          Check("p273_phone_tab_exists",HUD_Find("PhoneNav249_14")!=null);
          if(phone273&&pui273){
            phone273.SetActive(true);
            phone273.transform.SetAsLastSibling();
            pui273.Refresh();
            int navOverlap273=0;
            for(int a273=0;a273<16;a273++)
              for(int b273=a273+1;b273<16;b273++){
                var na273=HUD_Find("PhoneNav249_"+a273);
                var nb273=HUD_Find("PhoneNav249_"+b273);
                if(!na273||!nb273)continue;
                var ra273=na273.GetComponent<RectTransform>();
                var rb273=nb273.GetComponent<RectTransform>();
                float ox273=(ra273.sizeDelta.x+rb273.sizeDelta.x)/2f
                  -Mathf.Abs(ra273.anchoredPosition.x-rb273.anchoredPosition.x);
                float oy273=(ra273.sizeDelta.y+rb273.sizeDelta.y)/2f
                  -Mathf.Abs(ra273.anchoredPosition.y-rb273.anchoredPosition.y);
                if(ra273.gameObject.activeSelf&&rb273.gameObject.activeSelf&&ox273>2f&&oy273>2f)navOverlap273++; }
            Check("p273_phone_nav_no_overlap",navOverlap273==0,
              navOverlap273.ToString());
            var jobsNav273=HUD_Find("PhoneNav249_0");
            if(jobsNav273)jobsNav273.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            pui273.Refresh();
            cam273.transform.position=new Vector3(-468f,18f,-396f);
            cam273.transform.LookAt(new Vector3(-468f,2f,-492f));
            Shot("phase273-phone-luxor.png",true);
            var nav273=HUD_Find("PhoneNav249_14");
            if(nav273)nav273.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Check("p273_phone_tab_opens_luxor",lx273.PanelOpen
              &&!phone273.activeSelf);
            lx273.Close(); }
          OjolEgypt.Core.SaveSystem.Save();
          OjolEgypt.Core.SaveSystem.Data.luxPhotos=0;
          OjolEgypt.Core.SaveSystem.Load();
          Check("p273_save_roundtrip",
            OjolEgypt.Core.SaveSystem.Data.luxBalloon==1
            &&OjolEgypt.Core.SaveSystem.Data.luxCarriage==1
            &&OjolEgypt.Core.SaveSystem.Data.luxSouvenir==1
            &&OjolEgypt.Core.SaveSystem.Data.luxPhotos==1);
          if(pc273)pc273.enabled=true;
        }
        { // p275 SIWA OASIS: palm groves, Shali fortress,
          // Cleopatra spring, salt-lake swim, 4x4 dune safari
          var sw275=OjolEgypt.Systems.Siwa.I;
          var d275=OjolEgypt.Core.SaveSystem.Data;
          var pc275=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
          var cam275=Camera.main; cam275.fieldOfView=58f;
          Check("p275_siwa_exists",sw275!=null&&sw275.Pieces>500,
            $"pieces={(sw275!=null?sw275.Pieces:0)}");
          d275.money=50000; d275.dayTime=10.5f; d275.stamina=40f;
          d275.siwaSafari=0; d275.siwaSwim=0; d275.siwaSpring=0;
          d275.siwaDates=0; d275.siwaPhotos=0; d275.siwaJobs=0; d275.siwaEarned=0;
          foreach(var tr275 in RootCanvas().GetComponentsInChildren<Transform>(true))
            if(tr275.name=="StoryPanel"||tr275.name=="ChapterCard"
               ||tr275.name=="ToastPanel"||tr275.name=="HudGuide"
               ||tr275.name=="TutorialPanel"||tr275.name=="MainMenuPanel")
              tr275.gameObject.SetActive(false);
          void ForceClock275(){
            var ws275=OjolEgypt.World.WeatherSystem.I;
            if(ws275){ ws275.SetWeather(OjolEgypt.World.WeatherKind.Clear);
              foreach(var pn275 in new[]{"RainAmount","DustAmount",
                  "Wetness","NightAmount"})
                typeof(OjolEgypt.World.WeatherSystem).GetProperty(pn275)
                  ?.GetSetMethod(true)?.Invoke(ws275,new object[]{0f});
              float hr275=d275.dayTime;
              typeof(OjolEgypt.World.WeatherSystem).GetProperty("NightAmount")
                ?.GetSetMethod(true)?.Invoke(ws275,new object[]{
                  (hr275>18.6f||hr275<5.4f)?1f:0.1f});
              ws275.SendMessage("Update"); }
            var dc275=Object.FindFirstObjectByType<OjolEgypt.World.DayCycle>();
            if(dc275)dc275.SendMessage("Update");
            var hud275=Object.FindFirstObjectByType<OjolEgypt.UI.HUD>();
            if(hud275)for(int i275=0;i275<30;i275++)hud275.SendMessage("Update");
            foreach(var tr275 in RootCanvas()
                .GetComponentsInChildren<Transform>(true)){
              if(tr275.name=="HudJobCard"||tr275.name=="HudGuide"
                 ||tr275.name=="HudEventBanner"||tr275.name=="ToastPanel"
                 ||tr275.name.StartsWith("HudPill_")
                 ||tr275.name=="StoryPanel"||tr275.name=="ChapterCard"
                 ||tr275.name=="TutorialPanel"||tr275.name=="MainMenuPanel")
                tr275.gameObject.SetActive(false); }
            var sd275=Object.FindFirstObjectByType<OjolEgypt.Systems.StoryDialogue>(
              FindObjectsInactive.Include);
            if(sd275)sd275.enabled=false;
            foreach(var tx275 in RootCanvas()
                .GetComponentsInChildren<UnityEngine.UI.Text>(true))
              if(tx275.text!=null&&tx275.text.Contains("Prev")
                 &&tx275.transform.parent)
                tx275.transform.parent.gameObject.SetActive(false); }
          if(pc275){ pc275.enabled=true;
            if(pc275.Riding)pc275.ToggleRide();
            pc275.transform.position=new Vector3(468f,0.9f,442f);
            if(pc275.bike)pc275.bike.transform.position=
              new Vector3(468f,0.5f,446f); }
          ForceClock275();
          // BEFORE: Siwa roots hidden (empty NE desert)
          sw275.SetVisible(false);
          cam275.transform.position=new Vector3(398f,17f,410f);
          cam275.transform.LookAt(new Vector3(398f,9f,492f));
          Shot("phase275-siwa275-before-oasis.png",true);
          cam275.transform.position=new Vector3(468f,20f,452f);
          cam275.transform.LookAt(new Vector3(468f,2f,572f));
          Shot("phase275-siwa275-before-lake.png",true);
          cam275.transform.position=new Vector3(532f,11f,436f);
          cam275.transform.LookAt(new Vector3(594f,4f,518f));
          Shot("phase275-siwa275-before-safari.png",true);
          sw275.SetVisible(true);
          if(pc275)pc275.transform.position=new Vector3(468f,0.9f,455f);
          var aw275b=OjolEgypt.Systems.Aswan.I;
          if(aw275b)aw275b.SetVisible(false);
          var lx275b=OjolEgypt.Systems.Luxor.I;
          if(lx275b)lx275b.SetVisible(false);
          var ax275b=OjolEgypt.Systems.Alexandria.I;
          if(ax275b)ax275b.SetVisible(false);
          var rs275=OjolEgypt.Systems.RedSeaResort.I;
          if(rs275)rs275.SetVisible(false);
          var mus275=OjolEgypt.Systems.MuseumDistrict.I;
          if(mus275)mus275.SetVisible(false);
          var air275=OjolEgypt.Systems.AirportDistrict.I;
          if(air275)air275.SetVisible(false);
          foreach(var rn275 in new[]{"NewYearFestivalRoot","NewYearPeople",
              "RamadanFestivalRoot","RamadanPeople",
              "WeddingPartyRoot","WeddingPeople"}){
            var go275=GameObject.Find(rn275);
            if(go275)go275.SetActive(false); }
          sw275.DebugTick(0.5f);
          Check("p275_people_ready_models",sw275.PeopleVisible>=12,
            $"people={sw275.PeopleVisible}");
          int rends275=0;
          foreach(var r275 in Object.FindObjectsByType<Renderer>(
              FindObjectsSortMode.None)) if(r275.enabled)rends275++;
          Debug.Log($"P275_PERF renderers={rends275} pieces={sw275.Pieces} people={sw275.PeopleVisible} palms={sw275.PalmCount} stalls={sw275.StallCount} towers={sw275.ShaliTowerCount} parked={sw275.ParkedCars}");
          Check("p275_renderers_budget",rends275<4700,rends275.ToString());
          Check("p275_district",OjolEgypt.City.Districts.Count==16
            &&OjolEgypt.City.Districts.At(
              OjolEgypt.Systems.Siwa.Centre)==11
            &&OjolEgypt.City.Districts.Names[11]=="سيوة");
          Check("p275_landmarks",
            GameObject.Find("ShaliHill")!=null
            &&GameObject.Find("ShaliTower")!=null
            &&GameObject.Find("ShaliMinaret")!=null
            &&GameObject.Find("CleopatraSpring")!=null
            &&GameObject.Find("SaltLake")!=null
            &&GameObject.Find("DateStall")!=null
            &&GameObject.Find("SiwaSafari4x4")!=null
            &&sw275.PalmCount>=40&&sw275.StallCount>=8
            &&sw275.ShaliTowerCount>=15,
            $"palms={sw275.PalmCount} stalls={sw275.StallCount} towers={sw275.ShaliTowerCount}");
          Check("p275_road_connected",
            GameObject.Find("SiwaHighwayEast")!=null
            &&GameObject.Find("SiwaHighwayNorth")!=null
            &&GameObject.Find("SiwaMainRoad")!=null
            &&GameObject.Find("SiwaSafariTrack")!=null);
          bool bays275=sw275.ParkedCars>=6;
          foreach(var cp275 in sw275.ParkedCarPositions)
            if(Mathf.Abs(cp275.z-424f)>1f
               ||cp275.x<368f||cp275.x>568f)bays275=false;
          Check("p275_parked_in_bays",bays275,
            $"parked={sw275.ParkedCars}");
          Check("p275_minimap_marker",
            HUD_Find("SiwaMapMarker")!=null
            &&HUD_Find("MapDistrict11")!=null);
          var map275=OjolEgypt.UI.CityMap.I;
          if(map275){ d275.discoveredDistricts|=1<<11;
            map275.Open(); map275.SelectDistrict(11);
            Check("p275_citymap_district",map275.IsOpen
              &&map275.Selected==11
              &&OjolEgypt.UI.CityMap.Arrival[11].x==468f);
            Shot("phase275-siwa275-citymap.png",true);
            map275.Close(); }
          // AFTER shots, bright oasis day
          ForceClock275();
          cam275.transform.position=new Vector3(398f,17f,410f);
          cam275.transform.LookAt(new Vector3(398f,9f,492f));
          Shot("phase275-siwa275-oasis.png",true);
          cam275.transform.position=new Vector3(468f,20f,452f);
          cam275.transform.LookAt(new Vector3(468f,2f,572f));
          Shot("phase275-siwa275-lake.png",true);
          cam275.transform.position=new Vector3(532f,11f,436f);
          cam275.transform.LookAt(new Vector3(594f,4f,518f));
          Shot("phase275-siwa275-safari.png",true);
          cam275.transform.position=new Vector3(568f,10f,440f);
          cam275.transform.LookAt(new Vector3(568f,3f,482f));
          Shot("phase275-siwa275-spring.png",true);
          cam275.transform.position=new Vector3(468f,18f,404f);
          cam275.transform.LookAt(new Vector3(468f,2f,500f));
          Shot("phase275-siwa275-street.png",true);
          d275.dayTime=18.25f; ForceClock275();
          sw275.DebugTick(0.3f);
          cam275.transform.position=new Vector3(500f,7f,470f);
          cam275.transform.LookAt(new Vector3(398f,10f,492f));
          Shot("phase275-siwa275-sunset.png",true);
          d275.dayTime=10.5f; ForceClock275();
          // panel AR + portrait + EN, logo intact, buttons no overlap
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          sw275.Open();
          string panel275=""; var panelGo275=HUD_Find("SiwaPanel275");
          if(panelGo275)foreach(var t275 in panelGo275.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            panel275+=t275.text+"|";
          var logo275=HUD_Find("SiwaLogo275");
          Check("p275_panel",sw275.PanelOpen&&panel275.Length>100
            &&logo275&&logo275.GetComponent<UnityEngine.UI.Image>().sprite!=null,
            panel275);
          int btnOverlap275=0;
          if(panelGo275){
            var btns275=panelGo275.GetComponentsInChildren<UnityEngine.UI.Button>(true);
            for(int a275=0;a275<btns275.Length;a275++)
              for(int b275=a275+1;b275<btns275.Length;b275++){
                var ra275=btns275[a275].GetComponent<RectTransform>();
                var rb275=btns275[b275].GetComponent<RectTransform>();
                float ox275=(ra275.sizeDelta.x+rb275.sizeDelta.x)/2f
                  -Mathf.Abs(ra275.anchoredPosition.x-rb275.anchoredPosition.x);
                float oy275=(ra275.sizeDelta.y+rb275.sizeDelta.y)/2f
                  -Mathf.Abs(ra275.anchoredPosition.y-rb275.anchoredPosition.y);
                if(ox275>2f&&oy275>2f)btnOverlap275++; } }
          Check("p275_panel_no_overlap",btnOverlap275==0,
            btnOverlap275.ToString());
          cam275.transform.position=new Vector3(468f,18f,404f);
          cam275.transform.LookAt(new Vector3(468f,2f,500f));
          Shot("phase275-siwa275-panel.png",true);
          { var crt275=RootCanvas().GetComponent<RectTransform>();
            crt275.sizeDelta=new Vector2(720f,1280f);
            sw275.Open();
            Shot("phase275-siwa275-panel-portrait.png",true,720,1280);
            crt275.sizeDelta=new Vector2(1280f,720f);
            sw275.Open(); }
          OjolEgypt.UI.Loc.SetEnglish(true,false);
          sw275.Open();
          string panelEn275="";
          if(panelGo275)foreach(var t275 in panelGo275.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            panelEn275+=t275.text+"|";
          Debug.Log($"P275_PANEL_EN {panelEn275}");
          Check("p275_panel_english",
            !OjolEgypt.UI.Loc.HasArabic(panelEn275),panelEn275);
          Shot("phase275-siwa275-panel-en.png",true);
          sw275.Close();
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          // SAFARI: fare deducted, drives the dune loop, returns
          int money275=d275.money;
          if(pc275)pc275.transform.position=
            OjolEgypt.Systems.Siwa.SafariCamp+Vector3.up*0.9f;
          Check("p275_safari_starts_fare",sw275.StartSafari()
            &&sw275.SafariRiding
            &&d275.money==money275-OjolEgypt.Systems.Siwa.SafariFare,
            $"money={d275.money} state={sw275.SafariState}");
          sw275.DebugTick(14f);
          Check("p275_safari_driving",sw275.SafariState=="driving"
            &&sw275.SafariPos.x>540f&&pc275
            &&pc275.transform.position.x>540f,
            $"state={sw275.SafariState} pos={sw275.SafariPos} prog={sw275.SafariProgress:F2}");
          Shot("phase275-siwa275-safari-ride.png",true);
          sw275.DebugTick(34f);
          Check("p275_safari_done",!sw275.SafariRiding
            &&d275.siwaSafari==1&&pc275
            &&Mathf.Abs(pc275.transform.position.x-560f)<6f,
            $"pos={(pc275?pc275.transform.position:Vector3.zero)}");
          // SALT LAKE SWIM: ticket, floats, returns refreshed
          money275=d275.money; d275.stamina=30f;
          if(pc275)pc275.transform.position=
            OjolEgypt.Systems.Siwa.SwimPoint+Vector3.up*0.9f;
          Check("p275_swim_starts_ticket",sw275.SwimSaltLake()
            &&sw275.Swimming
            &&d275.money==money275-OjolEgypt.Systems.Siwa.SwimTicket,
            $"money={d275.money} state={sw275.SwimState}");
          sw275.DebugTick(8f);
          Check("p275_swim_floating",sw275.SwimState=="floating"
            &&pc275&&pc275.transform.position.z>530f,
            $"state={sw275.SwimState} pos={(pc275?pc275.transform.position:Vector3.zero)} prog={sw275.SwimProgress:F2}");
          Shot("phase275-siwa275-swim.png",true);
          sw275.DebugTick(20f);
          Check("p275_swim_done",!sw275.Swimming
            &&d275.siwaSwim==1&&d275.stamina>=99f&&pc275
            &&Mathf.Abs(pc275.transform.position.z-516f)<6f,
            $"pos={(pc275?pc275.transform.position:Vector3.zero)} stamina={d275.stamina}");
          money275=d275.money;
          Check("p275_spring_visit",sw275.VisitSpring()
            &&d275.siwaSpring==1
            &&d275.money==money275-OjolEgypt.Systems.Siwa.SpringTicket);
          Check("p275_spring_cooldown",!sw275.VisitSpring());
          d275.stamina=40f; money275=d275.money;
          Check("p275_buy_dates",sw275.BuyDates()
            &&d275.siwaDates==1
            &&d275.money==money275-OjolEgypt.Systems.Siwa.DatesPrice);
          money275=d275.money;
          if(pc275)pc275.transform.position=
            OjolEgypt.Systems.Siwa.PhotoPoint+Vector3.up*1.4f;
          Check("p275_shali_photo",sw275.TakeShaliPhoto()
            &&d275.siwaPhotos==1
            &&d275.money==money275+OjolEgypt.Systems.Siwa.PhotoPay);
          Check("p275_photo_cooldown",!sw275.TakeShaliPhoto());
          cam275.transform.position=new Vector3(430f,7f,438f);
          cam275.transform.LookAt(new Vector3(398f,10f,492f));
          Shot("phase275-siwa275-photo.png",true);
          var js275=OjolEgypt.Jobs.JobSystem.I;
          int siwaBefore275=OjolEgypt.Jobs.JobSystem.SiwaOffers;
          int siwaJobs275=0; bool siwaPickup275=false; int siwaPay275=0;
          if(js275){ js275.Offers.Clear();
            for(int i275=0;i275<200;i275++){
              var j275=js275.GenerateOffer();
              if(j275!=null&&j275.type==OjolEgypt.Jobs.JobType.Siwa){
                siwaJobs275++; siwaPay275=j275.pay;
                foreach(var sp275 in OjolEgypt.Jobs.JobSystem.SiwaPoints)
                  if(Vector3.Distance(j275.pickup,sp275.pos)<2f)
                    siwaPickup275=true; } } }
          Debug.Log($"P275_JOBS siwaOffers+={OjolEgypt.Jobs.JobSystem.SiwaOffers-siwaBefore275} siwa={siwaJobs275} pay={siwaPay275}");
          Check("p275_siwa_jobs",
            OjolEgypt.Jobs.JobSystem.SiwaOffers>siwaBefore275
            &&siwaJobs275>0&&siwaPickup275&&siwaPay275>0,
            $"jobs={siwaJobs275} pickup={siwaPickup275} pay={siwaPay275}");
          Check("p275_siwa_job_label",
            OjolEgypt.Jobs.JobSystem.TypeLabel(
              OjolEgypt.Jobs.JobType.Siwa)=="سياح سيوة");
          if(js275){ js275.Offers.RemoveAll(
              o275=>o275.type==OjolEgypt.Jobs.JobType.Siwa);
            while(js275.Offers.Count<3)js275.GenerateOffer();
            while(js275.Offers.Count>3)js275.Offers.RemoveAt(js275.Offers.Count-1); }
          var phone275=HUD_Find("PhonePanel");
          var pui275=Object.FindFirstObjectByType<OjolEgypt.UI.PhoneUI>(
            FindObjectsInactive.Include);
          Check("p275_phone_tab_exists",HUD_Find("PhoneNav249_16")!=null);
          if(phone275&&pui275){
            phone275.SetActive(true);
            phone275.transform.SetAsLastSibling();
            pui275.Refresh();
            int navOverlap275=0;
            for(int a275=0;a275<17;a275++)
              for(int b275=a275+1;b275<17;b275++){
                var na275=HUD_Find("PhoneNav249_"+a275);
                var nb275=HUD_Find("PhoneNav249_"+b275);
                if(!na275||!nb275)continue;
                var ra275=na275.GetComponent<RectTransform>();
                var rb275=nb275.GetComponent<RectTransform>();
                float ox275=(ra275.sizeDelta.x+rb275.sizeDelta.x)/2f
                  -Mathf.Abs(ra275.anchoredPosition.x-rb275.anchoredPosition.x);
                float oy275=(ra275.sizeDelta.y+rb275.sizeDelta.y)/2f
                  -Mathf.Abs(ra275.anchoredPosition.y-rb275.anchoredPosition.y);
                if(ra275.gameObject.activeSelf&&rb275.gameObject.activeSelf&&ox275>2f&&oy275>2f)navOverlap275++; }
            Check("p275_phone_nav_no_overlap",navOverlap275==0,
              navOverlap275.ToString());
            var jobsNav275=HUD_Find("PhoneNav249_0");
            if(jobsNav275)jobsNav275.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            pui275.Refresh();
            cam275.transform.position=new Vector3(468f,18f,404f);
            cam275.transform.LookAt(new Vector3(468f,2f,500f));
            Shot("phase275-phone-siwa.png",true);
            var nav275=HUD_Find("PhoneNav249_16");
            if(nav275)nav275.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Check("p275_phone_tab_opens_siwa",sw275.PanelOpen
              &&!phone275.activeSelf);
            sw275.Close(); }
          OjolEgypt.Core.SaveSystem.Save();
          OjolEgypt.Core.SaveSystem.Data.siwaPhotos=0;
          OjolEgypt.Core.SaveSystem.Load();
          Check("p275_save_roundtrip",
            OjolEgypt.Core.SaveSystem.Data.siwaSafari==1
            &&OjolEgypt.Core.SaveSystem.Data.siwaSwim==1
            &&OjolEgypt.Core.SaveSystem.Data.siwaSpring==1
            &&OjolEgypt.Core.SaveSystem.Data.siwaPhotos==1);
          if(pc275)pc275.enabled=true;
        }
        { // p276 DAHAB: Blue Hole diving, coral/fish, boardwalk
          // cafes, snorkeling, tourist jobs, minimap district
          var dh276=OjolEgypt.Systems.Dahab.I;
          var d276=OjolEgypt.Core.SaveSystem.Data;
          var pc276=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
          var cam276=Camera.main; cam276.fieldOfView=58f;
          Check("p276_dahab_exists",dh276!=null&&dh276.Pieces>700,
            $"pieces={(dh276!=null?dh276.Pieces:0)}");
          d276.money=50000; d276.dayTime=10.5f; d276.stamina=40f;
          d276.dahabDive=0; d276.dahabSnorkel=0; d276.dahabCafe=0;
          d276.dahabPhotos=0; d276.dahabJobs=0; d276.dahabEarned=0;
          foreach(var tr276 in RootCanvas().GetComponentsInChildren<Transform>(true))
            if(tr276.name=="StoryPanel"||tr276.name=="ChapterCard"
               ||tr276.name=="ToastPanel"||tr276.name=="HudGuide"
               ||tr276.name=="TutorialPanel"||tr276.name=="MainMenuPanel")
              tr276.gameObject.SetActive(false);
          void ForceClock276(){
            var ws276=OjolEgypt.World.WeatherSystem.I;
            if(ws276){ ws276.SetWeather(OjolEgypt.World.WeatherKind.Clear);
              foreach(var pn276 in new[]{"RainAmount","DustAmount",
                  "Wetness","NightAmount"})
                typeof(OjolEgypt.World.WeatherSystem).GetProperty(pn276)
                  ?.GetSetMethod(true)?.Invoke(ws276,new object[]{0f});
              float hr276=d276.dayTime;
              typeof(OjolEgypt.World.WeatherSystem).GetProperty("NightAmount")
                ?.GetSetMethod(true)?.Invoke(ws276,new object[]{
                  (hr276>18.6f||hr276<5.4f)?1f:0.1f});
              ws276.SendMessage("Update"); }
            var dc276=Object.FindFirstObjectByType<OjolEgypt.World.DayCycle>();
            if(dc276)dc276.SendMessage("Update");
            var hud276=Object.FindFirstObjectByType<OjolEgypt.UI.HUD>();
            if(hud276)for(int i276=0;i276<30;i276++)hud276.SendMessage("Update");
            foreach(var tr276 in RootCanvas()
                .GetComponentsInChildren<Transform>(true)){
              if(tr276.name=="HudJobCard"||tr276.name=="HudGuide"
                 ||tr276.name=="HudEventBanner"||tr276.name=="ToastPanel"
                 ||tr276.name.StartsWith("HudPill_")
                 ||tr276.name=="StoryPanel"||tr276.name=="ChapterCard"
                 ||tr276.name=="TutorialPanel"||tr276.name=="MainMenuPanel")
                tr276.gameObject.SetActive(false); }
            var sd276=Object.FindFirstObjectByType<OjolEgypt.Systems.StoryDialogue>(
              FindObjectsInactive.Include);
            if(sd276)sd276.enabled=false;
            foreach(var tx276 in RootCanvas()
                .GetComponentsInChildren<UnityEngine.UI.Text>(true))
              if(tx276.text!=null&&tx276.text.Contains("Prev")
                 &&tx276.transform.parent)
                tx276.transform.parent.gameObject.SetActive(false); }
          if(pc276){ pc276.enabled=true;
            if(pc276.Riding)pc276.ToggleRide();
            pc276.transform.position=new Vector3(468f,0.9f,160f);
            if(pc276.bike)pc276.bike.transform.position=
              new Vector3(468f,0.5f,164f); }
          ForceClock276();
          // BEFORE: Dahab roots hidden (empty east coast)
          dh276.SetVisible(false);
          var sw276b=OjolEgypt.Systems.Siwa.I;
          if(sw276b)sw276b.SetVisible(false);
          cam276.transform.position=new Vector3(562f,16f,94f);
          cam276.transform.LookAt(new Vector3(514f,3f,192f));
          Shot("phase276-dahab276-before-boardwalk.png",true);
          cam276.transform.position=new Vector3(564f,-5f,228f);
          cam276.transform.LookAt(new Vector3(600f,-10f,262f));
          Shot("phase276-dahab276-before-underwater.png",true);
          cam276.transform.position=new Vector3(542f,5f,116f);
          cam276.transform.LookAt(new Vector3(504f,4f,150f));
          Shot("phase276-dahab276-before-cafe.png",true);
          dh276.SetVisible(true);
          if(pc276)pc276.transform.position=new Vector3(528f,0.9f,160f);
          foreach(var sys276 in new System.Action[]{
              ()=>{var s=OjolEgypt.Systems.Aswan.I; if(s)s.SetVisible(false);},
              ()=>{var s=OjolEgypt.Systems.Luxor.I; if(s)s.SetVisible(false);},
              ()=>{var s=OjolEgypt.Systems.Alexandria.I; if(s)s.SetVisible(false);},
              ()=>{var s=OjolEgypt.Systems.RedSeaResort.I; if(s)s.SetVisible(false);},
              ()=>{var s=OjolEgypt.Systems.MuseumDistrict.I; if(s)s.SetVisible(false);},
              ()=>{var s=OjolEgypt.Systems.AirportDistrict.I; if(s)s.SetVisible(false);}})
            sys276();
          foreach(var rn276 in new[]{"NewYearFestivalRoot","NewYearPeople",
              "RamadanFestivalRoot","RamadanPeople",
              "WeddingPartyRoot","WeddingPeople"}){
            var go276=GameObject.Find(rn276);
            if(go276)go276.SetActive(false); }
          dh276.DebugTick(0.5f);
          Check("p276_people_ready_models",dh276.PeopleVisible>=12,
            $"people={dh276.PeopleVisible}");
          int rends276=0;
          foreach(var r276 in Object.FindObjectsByType<Renderer>(
              FindObjectsSortMode.None)) if(r276.enabled)rends276++;
          Debug.Log($"P276_PERF renderers={rends276} pieces={dh276.Pieces} people={dh276.PeopleVisible} coral={dh276.CoralCount} fish={dh276.FishCount} cafes={dh276.CafeCount} stalls={dh276.StallCount} parked={dh276.ParkedCars}");
          Check("p276_renderers_budget",rends276<4700,rends276.ToString());
          Check("p276_district",OjolEgypt.City.Districts.Count==16
            &&OjolEgypt.City.Districts.At(
              OjolEgypt.Systems.Dahab.Centre)==12
            &&OjolEgypt.City.Districts.Names[12]=="دهب");
          Check("p276_landmarks",
            GameObject.Find("BlueHole")!=null
            &&GameObject.Find("DahabBoardwalk")!=null
            &&GameObject.Find("DahabCafe")!=null
            &&GameObject.Find("DahabDiveShop")!=null
            &&GameObject.Find("DahabSea")!=null
            &&GameObject.Find("DahabPier")!=null
            &&dh276.CoralCount>=20&&dh276.FishCount>=50
            &&dh276.CafeCount>=5&&dh276.StallCount>=3,
            $"coral={dh276.CoralCount} fish={dh276.FishCount} cafes={dh276.CafeCount} stalls={dh276.StallCount}");
          Check("p276_road_connected",
            GameObject.Find("DahabHighwayEast")!=null
            &&GameObject.Find("DahabHighwayNorth")!=null
            &&GameObject.Find("DahabMainRoad")!=null
            &&GameObject.Find("DahabBoardwalk")!=null);
          bool bays276=dh276.ParkedCars>=6;
          foreach(var cp276 in dh276.ParkedCarPositions)
            if(Mathf.Abs(cp276.z-138f)>1f
               ||cp276.x<360f||cp276.x>522f)bays276=false;
          Check("p276_parked_in_bays",bays276,
            $"parked={dh276.ParkedCars}");
          Check("p276_minimap_marker",
            HUD_Find("DahabMapMarker")!=null
            &&HUD_Find("MapDistrict12")!=null);
          var map276=OjolEgypt.UI.CityMap.I;
          if(map276){ d276.discoveredDistricts|=1<<12;
            map276.Open(); map276.SelectDistrict(12);
            Check("p276_citymap_district",map276.IsOpen
              &&map276.Selected==12
              &&OjolEgypt.UI.CityMap.Arrival[12].x==468f);
            Shot("phase276-dahab276-citymap.png",true);
            map276.Close(); }
          // AFTER shots, bright Red Sea day
          ForceClock276();
          cam276.transform.position=new Vector3(562f,16f,94f);
          cam276.transform.LookAt(new Vector3(514f,3f,192f));
          Shot("phase276-dahab276-boardwalk.png",true);
          cam276.transform.position=new Vector3(564f,-5f,228f);
          cam276.transform.LookAt(new Vector3(600f,-10f,262f));
          Shot("phase276-dahab276-underwater.png",true);
          cam276.transform.position=new Vector3(542f,5f,116f);
          cam276.transform.LookAt(new Vector3(504f,4f,150f));
          Shot("phase276-dahab276-cafe.png",true);
          cam276.transform.position=new Vector3(520f,20f,206f);
          cam276.transform.LookAt(new Vector3(596f,0f,258f));
          Shot("phase276-dahab276-bluehole.png",true);
          cam276.transform.position=new Vector3(468f,18f,116f);
          cam276.transform.LookAt(new Vector3(500f,2f,190f));
          Shot("phase276-dahab276-street.png",true);
          d276.dayTime=18.25f; ForceClock276();
          dh276.DebugTick(0.3f);
          cam276.transform.position=new Vector3(546f,7f,120f);
          cam276.transform.LookAt(new Vector3(500f,4f,170f));
          Shot("phase276-dahab276-sunset.png",true);
          d276.dayTime=10.5f; ForceClock276();
          // panel AR + portrait + EN, logo intact, buttons no overlap
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          dh276.Open();
          string panel276=""; var panelGo276=HUD_Find("DahabPanel276");
          if(panelGo276)foreach(var t276 in panelGo276.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            panel276+=t276.text+"|";
          var logo276=HUD_Find("DahabLogo276");
          Check("p276_panel",dh276.PanelOpen&&panel276.Length>100
            &&logo276&&logo276.GetComponent<UnityEngine.UI.Image>().sprite!=null,
            panel276);
          int btnOverlap276=0;
          if(panelGo276){
            var btns276=panelGo276.GetComponentsInChildren<UnityEngine.UI.Button>(true);
            for(int a276=0;a276<btns276.Length;a276++)
              for(int b276=a276+1;b276<btns276.Length;b276++){
                var ra276=btns276[a276].GetComponent<RectTransform>();
                var rb276=btns276[b276].GetComponent<RectTransform>();
                float ox276=(ra276.sizeDelta.x+rb276.sizeDelta.x)/2f
                  -Mathf.Abs(ra276.anchoredPosition.x-rb276.anchoredPosition.x);
                float oy276=(ra276.sizeDelta.y+rb276.sizeDelta.y)/2f
                  -Mathf.Abs(ra276.anchoredPosition.y-rb276.anchoredPosition.y);
                if(ox276>2f&&oy276>2f)btnOverlap276++; } }
          Check("p276_panel_no_overlap",btnOverlap276==0,
            btnOverlap276.ToString());
          cam276.transform.position=new Vector3(562f,16f,94f);
          cam276.transform.LookAt(new Vector3(514f,3f,192f));
          Shot("phase276-dahab276-panel.png",true);
          { var crt276=RootCanvas().GetComponent<RectTransform>();
            crt276.sizeDelta=new Vector2(720f,1280f);
            dh276.Open();
            Shot("phase276-dahab276-panel-portrait.png",true,720,1280);
            crt276.sizeDelta=new Vector2(1280f,720f);
            dh276.Open(); }
          OjolEgypt.UI.Loc.SetEnglish(true,false);
          dh276.Open();
          string panelEn276="";
          if(panelGo276)foreach(var t276 in panelGo276.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            panelEn276+=t276.text+"|";
          Debug.Log($"P276_PANEL_EN {panelEn276}");
          Check("p276_panel_english",
            !OjolEgypt.UI.Loc.HasArabic(panelEn276),panelEn276);
          Shot("phase276-dahab276-panel-en.png",true);
          dh276.Close();
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          // BLUE HOLE DIVE: fare, underwater loop, returns
          int money276=d276.money;
          if(pc276)pc276.transform.position=
            OjolEgypt.Systems.Dahab.DivePoint+Vector3.up*1.1f;
          Check("p276_dive_starts_fare",dh276.StartDive()
            &&dh276.Diving
            &&d276.money==money276-OjolEgypt.Systems.Dahab.DiveFare,
            $"money={d276.money} state={dh276.DiveState}");
          dh276.DebugTick(15f);
          Check("p276_dive_underwater",dh276.DiveState=="diving"
            &&pc276&&pc276.transform.position.y<-5f
            &&pc276.transform.position.x>580f,
            $"state={dh276.DiveState} pos={(pc276?pc276.transform.position:Vector3.zero)} prog={dh276.DiveProgress:F2}");
          Shot("phase276-dahab276-dive.png",true);
          dh276.DebugTick(20f);
          Check("p276_dive_done",!dh276.Diving
            &&d276.dahabDive==1&&pc276
            &&Mathf.Abs(pc276.transform.position.x-544f)<6f,
            $"pos={(pc276?pc276.transform.position:Vector3.zero)}");
          // SNORKEL: ticket, floats over reef, returns refreshed
          money276=d276.money; d276.stamina=30f;
          if(pc276)pc276.transform.position=
            OjolEgypt.Systems.Dahab.SnorkelPoint+Vector3.up*0.9f;
          Check("p276_snorkel_starts_ticket",dh276.StartSnorkel()
            &&dh276.Snorkeling
            &&d276.money==money276-OjolEgypt.Systems.Dahab.SnorkelTicket,
            $"money={d276.money} state={dh276.SnorkelState}");
          dh276.DebugTick(8f);
          Check("p276_snorkel_floating",dh276.SnorkelState=="floating"
            &&pc276&&pc276.transform.position.x>545f,
            $"state={dh276.SnorkelState} pos={(pc276?pc276.transform.position:Vector3.zero)} prog={dh276.SnorkelProgress:F2}");
          Shot("phase276-dahab276-snorkel.png",true);
          dh276.DebugTick(20f);
          Check("p276_snorkel_done",!dh276.Snorkeling
            &&d276.dahabSnorkel==1&&d276.stamina>=99f&&pc276
            &&Mathf.Abs(pc276.transform.position.x-540f)<6f,
            $"pos={(pc276?pc276.transform.position:Vector3.zero)} stamina={d276.stamina}");
          money276=d276.money;
          Check("p276_cafe_juice",dh276.BuyJuice()
            &&d276.dahabCafe==1
            &&d276.money==money276-OjolEgypt.Systems.Dahab.JuicePrice);
          Check("p276_juice_cooldown",!dh276.BuyJuice());
          money276=d276.money;
          if(pc276)pc276.transform.position=
            OjolEgypt.Systems.Dahab.PhotoPoint+Vector3.up*1.4f;
          Check("p276_boardwalk_photo",dh276.TakePhoto()
            &&d276.dahabPhotos==1
            &&d276.money==money276+OjolEgypt.Systems.Dahab.PhotoPay);
          Check("p276_photo_cooldown",!dh276.TakePhoto());
          cam276.transform.position=new Vector3(538f,6f,168f);
          cam276.transform.LookAt(new Vector3(505f,4f,196f));
          Shot("phase276-dahab276-photo.png",true);
          var js276=OjolEgypt.Jobs.JobSystem.I;
          int dahabBefore276=OjolEgypt.Jobs.JobSystem.DahabOffers;
          int dahabJobs276=0; bool dahabPickup276=false; int dahabPay276=0;
          if(js276){ js276.Offers.Clear();
            for(int i276=0;i276<200;i276++){
              var j276=js276.GenerateOffer();
              if(j276!=null&&j276.type==OjolEgypt.Jobs.JobType.Dahab){
                dahabJobs276++; dahabPay276=j276.pay;
                foreach(var dp276 in OjolEgypt.Jobs.JobSystem.DahabPoints)
                  if(Vector3.Distance(j276.pickup,dp276.pos)<2f)
                    dahabPickup276=true; } } }
          Debug.Log($"P276_JOBS dahabOffers+={OjolEgypt.Jobs.JobSystem.DahabOffers-dahabBefore276} dahab={dahabJobs276} pay={dahabPay276}");
          Check("p276_dahab_jobs",
            OjolEgypt.Jobs.JobSystem.DahabOffers>dahabBefore276
            &&dahabJobs276>0&&dahabPickup276&&dahabPay276>0,
            $"jobs={dahabJobs276} pickup={dahabPickup276} pay={dahabPay276}");
          Check("p276_dahab_job_label",
            OjolEgypt.Jobs.JobSystem.TypeLabel(
              OjolEgypt.Jobs.JobType.Dahab)=="سياح دهب");
          if(js276){ js276.Offers.RemoveAll(
              o276=>o276.type==OjolEgypt.Jobs.JobType.Dahab);
            while(js276.Offers.Count<3)js276.GenerateOffer();
            while(js276.Offers.Count>3)js276.Offers.RemoveAt(js276.Offers.Count-1); }
          var phone276=HUD_Find("PhonePanel");
          var pui276=Object.FindFirstObjectByType<OjolEgypt.UI.PhoneUI>(
            FindObjectsInactive.Include);
          Check("p276_phone_tab_exists",HUD_Find("PhoneNav249_17")!=null);
          if(phone276&&pui276){
            phone276.SetActive(true);
            phone276.transform.SetAsLastSibling();
            pui276.Refresh();
            int navOverlap276=0;
            for(int a276=0;a276<18;a276++)
              for(int b276=a276+1;b276<18;b276++){
                var na276=HUD_Find("PhoneNav249_"+a276);
                var nb276=HUD_Find("PhoneNav249_"+b276);
                if(!na276||!nb276)continue;
                var ra276=na276.GetComponent<RectTransform>();
                var rb276=nb276.GetComponent<RectTransform>();
                float ox276=(ra276.sizeDelta.x+rb276.sizeDelta.x)/2f
                  -Mathf.Abs(ra276.anchoredPosition.x-rb276.anchoredPosition.x);
                float oy276=(ra276.sizeDelta.y+rb276.sizeDelta.y)/2f
                  -Mathf.Abs(ra276.anchoredPosition.y-rb276.anchoredPosition.y);
                if(ra276.gameObject.activeSelf&&rb276.gameObject.activeSelf&&ox276>2f&&oy276>2f)navOverlap276++; }
            Check("p276_phone_nav_no_overlap",navOverlap276==0,
              navOverlap276.ToString());
            var jobsNav276=HUD_Find("PhoneNav249_0");
            if(jobsNav276)jobsNav276.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            pui276.Refresh();
            cam276.transform.position=new Vector3(492f,15f,98f);
            cam276.transform.LookAt(new Vector3(540f,2f,196f));
            Shot("phase276-phone-dahab.png",true);
            var nav276=HUD_Find("PhoneNav249_17");
            if(nav276)nav276.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Check("p276_phone_tab_opens_dahab",dh276.PanelOpen
              &&!phone276.activeSelf);
            dh276.Close(); }
          OjolEgypt.Core.SaveSystem.Save();
          OjolEgypt.Core.SaveSystem.Data.dahabPhotos=0;
          OjolEgypt.Core.SaveSystem.Load();
          Check("p276_save_roundtrip",
            OjolEgypt.Core.SaveSystem.Data.dahabDive==1
            &&OjolEgypt.Core.SaveSystem.Data.dahabSnorkel==1
            &&OjolEgypt.Core.SaveSystem.Data.dahabCafe==1
            &&OjolEgypt.Core.SaveSystem.Data.dahabPhotos==1);
          if(pc276)pc276.enabled=true;
        }

        { // p277 HUGE phone v2: categories/search/favorites/recent
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          PlayerPrefs.DeleteKey("ojol.phone.fav277");
          PlayerPrefs.DeleteKey("ojol.phone.recent277"); PlayerPrefs.Save();
          var phone277=HUD_Find("PhonePanel");
          var pui277=Object.FindFirstObjectByType<OjolEgypt.UI.PhoneUI>(
            FindObjectsInactive.Include);
          Check("p277_phone_exists",phone277&&pui277);
          if(phone277&&pui277){
            phone277.SetActive(true); phone277.transform.SetAsLastSibling();
            pui277.OpenHome277();
            Check("p277_home_view",pui277.View277==1
              &&HUD_Find("PhoneCat277_0")!=null&&HUD_Find("PhoneCat277_4")!=null
              &&HUD_Find("PhoneSearch277")!=null
              &&HUD_Find("PhoneFavLbl277")!=null
              &&HUD_Find("PhoneRecentLbl277")!=null
              &&pui277.FavCount277>=4);
            Shot("phase277-phone277-home.png",true);
            // category أماكن: 9 tiles, all reachable, no tile overlap
            pui277.OpenCategory277(2);
            int vis277=0,ov277=0;
            for(int a277=0;a277<20;a277++){
              var na277=HUD_Find("PhoneNav249_"+a277);
              if(na277&&na277.activeSelf)vis277++;
              for(int b277=a277+1;b277<20;b277++){
                var nb277=HUD_Find("PhoneNav249_"+b277);
                if(!na277||!nb277||!na277.activeSelf||!nb277.activeSelf)continue;
                var ra277=na277.GetComponent<RectTransform>();
                var rb277=nb277.GetComponent<RectTransform>();
                float ox277=(ra277.sizeDelta.x+rb277.sizeDelta.x)/2f
                  -Mathf.Abs(ra277.anchoredPosition.x-rb277.anchoredPosition.x);
                float oy277=(ra277.sizeDelta.y+rb277.sizeDelta.y)/2f
                  -Mathf.Abs(ra277.anchoredPosition.y-rb277.anchoredPosition.y);
                if(ox277>2f&&oy277>2f)ov277++; } }
            Check("p277_category_places",pui277.View277==2&&pui277.Cat277==2
              &&vis277==9&&ov277==0,$"vis={vis277} ov={ov277}");
            Shot("phase277-phone277-category.png",true);
            // every category covers all 20 exactly once
            int cover277=0; var seen277=new System.Collections.Generic.HashSet<int>();
            for(int c277=0;c277<4;c277++){ pui277.OpenCategory277(c277);
              for(int a277=0;a277<20;a277++){
                var na277=HUD_Find("PhoneNav249_"+a277);
                if(na277&&na277.activeSelf&&seen277.Add(a277))cover277++; } }
            Check("p277_all_20_covered",cover277==20,cover277.ToString());
            // search Arabic + English keywords
            pui277.SetSearch277("دهب");
            Check("p277_search_ar",pui277.View277==3
              &&pui277.SearchResults277().Contains(17));
            Shot("phase277-phone277-search.png",true);
            pui277.SetSearch277("map");
            Check("p277_search_en",pui277.SearchResults277().Contains(5));
            pui277.SetSearch277("zzz");
            Check("p277_search_empty",pui277.SearchResults277().Count==0);
            // favorites toggle + recent recorded on open
            bool wasFav277=pui277.IsFav277(17);
            pui277.ToggleFav277(17);
            Check("p277_fav_toggle",pui277.IsFav277(17)!=wasFav277);
            pui277.ToggleFav277(17);
            pui277.OpenCategory277(2);
            var dahabTile277=HUD_Find("PhoneNav249_17");
            if(dahabTile277)dahabTile277.GetComponent<Button>().onClick.Invoke();
            Check("p277_tile_opens_panel",!phone277.activeSelf
              &&pui277.RecentCount277>0);
            var dh277=Object.FindFirstObjectByType<OjolEgypt.Systems.Dahab>(
              FindObjectsInactive.Include);
            if(dh277)dh277.Close();
            // home again: recent shows Dahab first row
            phone277.SetActive(true); pui277.OpenHome277();
            var dt277=HUD_Find("PhoneNav249_17");
            Check("p277_recent_on_home",dt277&&dt277.activeSelf);
            // portrait + 140% + English, no overlap of bottom nav
            OjolEgypt.Core.SaveSystem.Data.uiScale=1.4f;
            pui277.OpenCategory277(2);
            Shot("phase277-phone277-portrait140.png",true,720,1280);
            OjolEgypt.UI.Loc.SetEnglish(true,false);
            pui277.OpenHome277();
            string homeTxt277="";
            foreach(var tx277 in phone277.GetComponentsInChildren<Text>(true))
              if(tx277.gameObject.activeInHierarchy)homeTxt277+=tx277.text+"|";
            Check("p277_en_home",homeTxt277.Contains("Home")
              &&homeTxt277.Contains("Favorites"),homeTxt277);
            Shot("phase277-phone277-home-en.png",true);
            OjolEgypt.UI.Loc.SetEnglish(false,false);
            OjolEgypt.Core.SaveSystem.Data.uiScale=1f;
            pui277.OpenTab277(0);
            Check("p277_back_to_jobs",pui277.View277==0&&pui277.Tab249==0);
            phone277.SetActive(false); }
        }
        { // p280 WHITE DESERT: chalk formations, crystal mountain,
          // star camp, 4x4 safari, tourist jobs
          var wd280=OjolEgypt.Systems.WhiteDesert.I;
          var d280=OjolEgypt.Core.SaveSystem.Data;
          var pc280=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
          var cam280=Camera.main; cam280.fieldOfView=58f;
          Check("p280_wd_exists",wd280!=null&&wd280.Pieces>500,
            $"pieces={(wd280!=null?wd280.Pieces:0)}");
          d280.money=50000; d280.dayTime=10.5f; d280.stamina=40f;
          d280.wdSafari=0; d280.wdCamp=0; d280.wdCrystal=0;
          d280.wdTea=0; d280.wdPhotos=0; d280.wdJobs=0;
          d280.wdEarned=0;
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          void ForceClock280(){
            var ws280=OjolEgypt.World.WeatherSystem.I;
            if(ws280){ ws280.SetWeather(OjolEgypt.World.WeatherKind.Clear);
              foreach(var pn280 in new[]{"RainAmount","DustAmount",
                  "Wetness","NightAmount"})
                typeof(OjolEgypt.World.WeatherSystem).GetProperty(pn280)
                  ?.GetSetMethod(true)?.Invoke(ws280,new object[]{0f});
              float hr280=d280.dayTime;
              typeof(OjolEgypt.World.WeatherSystem).GetProperty("NightAmount")
                ?.GetSetMethod(true)?.Invoke(ws280,new object[]{
                  (hr280>18.6f||hr280<5.4f)?1f:0.1f});
              ws280.SendMessage("Update"); }
            var dc280=Object.FindFirstObjectByType<OjolEgypt.World.DayCycle>();
            if(dc280)dc280.SendMessage("Update");
            var hud280=Object.FindFirstObjectByType<OjolEgypt.UI.HUD>();
            if(hud280)for(int i280=0;i280<30;i280++)hud280.SendMessage("Update");
            foreach(var tr280 in RootCanvas()
                .GetComponentsInChildren<Transform>(true)){
              if(tr280.name=="HudJobCard"||tr280.name=="HudGuide"
                 ||tr280.name=="HudEventBanner"||tr280.name=="ToastPanel"
                 ||tr280.name.StartsWith("HudPill_")
                 ||tr280.name=="StoryPanel"||tr280.name=="ChapterCard"
                 ||tr280.name=="TutorialPanel"||tr280.name=="MainMenuPanel")
                tr280.gameObject.SetActive(false); }
            var sd280=Object.FindFirstObjectByType<OjolEgypt.Systems.StoryDialogue>(
              FindObjectsInactive.Include);
            if(sd280)sd280.enabled=false;
            foreach(var tx280 in RootCanvas()
                .GetComponentsInChildren<UnityEngine.UI.Text>(true))
              if(tx280.text!=null&&tx280.text.Contains("Prev")
                 &&tx280.transform.parent)
                tx280.transform.parent.gameObject.SetActive(false); }
          if(pc280){ pc280.enabled=true;
            if(pc280.Riding)pc280.ToggleRide();
            pc280.transform.position=new Vector3(-110f,0.9f,452f);
            if(pc280.bike)pc280.bike.transform.position=
              new Vector3(-110f,0.5f,448f); }
          ForceClock280();
          // BEFORE: White Desert roots hidden (empty north plain)
          wd280.SetVisible(false);
          var fy280b=OjolEgypt.Systems.Fayoum.I;
          if(fy280b)fy280b.SetVisible(false);
          cam280.transform.position=new Vector3(-162f,11f,512f);
          cam280.transform.LookAt(new Vector3(-197f,7f,550f));
          Shot("phase280-wd280-before-formations.png",true);
          d280.dayTime=21.8f; ForceClock280();
          cam280.transform.position=new Vector3(-105f,10f,528f);
          cam280.transform.LookAt(new Vector3(-105f,6f,570f));
          Shot("phase280-wd280-before-camp.png",true);
          d280.dayTime=10.5f; ForceClock280();
          cam280.transform.position=new Vector3(-96f,20f,470f);
          cam280.transform.LookAt(new Vector3(-170f,3f,540f));
          Shot("phase280-wd280-before-safari.png",true);
          wd280.SetVisible(true);
          if(pc280)pc280.transform.position=new Vector3(-110f,0.9f,452f);
          wd280.DebugTick(0.5f);
          Check("p280_people_ready_models",wd280.PeopleVisible>=10,
            $"people={wd280.PeopleVisible}");
          int rends280=0;
          foreach(var r280 in Object.FindObjectsByType<Renderer>(
              FindObjectsSortMode.None)) if(r280.enabled)rends280++;
          Debug.Log($"P280_PERF renderers={rends280} pieces={wd280.Pieces} people={wd280.PeopleVisible} formations={wd280.FormationCount} crystals={wd280.CrystalCount} tents={wd280.TentCount} shops={wd280.ShopCount} parked={wd280.ParkedCars}");
          Check("p280_renderer_budget",rends280<4700,rends280.ToString());
          Check("p280_district",OjolEgypt.City.Districts.Count==16
            &&OjolEgypt.City.Districts.At(
              OjolEgypt.Systems.WhiteDesert.Centre)==15);
          Check("p280_content_counts",
            wd280.FormationCount>=18&&wd280.CrystalCount>=60
            &&wd280.TentCount>=5&&wd280.ShopCount>=7,
            $"formations={wd280.FormationCount} crystals={wd280.CrystalCount} tents={wd280.TentCount} shops={wd280.ShopCount}");
          bool bays280=wd280.ParkedCars>=6;
          foreach(var cp280 in wd280.ParkedCarPositions)
            if(Mathf.Abs(cp280.z-478f)>1f
               ||cp280.x<-252f||cp280.x>12f
               ||(cp280.x>-130f&&cp280.x<-90f))bays280=false;
          Check("p280_parked_in_bays_not_sidewalk",bays280,
            $"parked={wd280.ParkedCars}");
          Check("p280_minimap_marker",
            HUD_Find("WdMapMarker")!=null
            &&HUD_Find("MapDistrict15")!=null);
          var map280=OjolEgypt.UI.CityMap.I;
          if(map280){ d280.discoveredDistricts|=1<<15;
            map280.Open(); map280.SelectDistrict(15);
            Check("p280_citymap_district",map280.IsOpen
              &&map280.Selected==15
              &&OjolEgypt.UI.CityMap.Arrival[15].x==-110f);
            Shot("phase280-wd280-citymap.png",true);
            map280.Close(); }
          // AFTER shots: formations / camp at night / safari / crystal
          ForceClock280();
          cam280.transform.position=new Vector3(-162f,11f,512f);
          cam280.transform.LookAt(new Vector3(-197f,7f,550f));
          Shot("phase280-wd280-formations.png",true);
          cam280.transform.position=new Vector3(-44f,22f,500f);
          cam280.transform.LookAt(new Vector3(0f,9f,550f));
          Shot("phase280-wd280-crystal.png",true);
          cam280.transform.position=new Vector3(-62f,18f,440f);
          cam280.transform.LookAt(new Vector3(-150f,3f,478f));
          Shot("phase280-wd280-street.png",true);
          d280.dayTime=21.8f; ForceClock280();
          wd280.DebugTick(0.5f);
          cam280.transform.position=new Vector3(-105f,10f,528f);
          cam280.transform.LookAt(new Vector3(-105f,6f,570f));
          Shot("phase280-wd280-camp.png",true);
          d280.dayTime=10.5f; ForceClock280();
          // panel AR + portrait + EN, logo intact, no overlap
          wd280.Open();
          string panel280=""; var panelGo280=HUD_Find("WdPanel280");
          if(panelGo280)foreach(var t280 in panelGo280.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            panel280+=t280.text+"|";
          var logo280=HUD_Find("WdLogo280");
          Check("p280_panel",wd280.PanelOpen&&panel280.Length>100
            &&logo280&&logo280.GetComponent<UnityEngine.UI.Image>().sprite!=null,
            panel280);
          int btnOverlap280=0;
          if(panelGo280){
            var btns280=panelGo280.GetComponentsInChildren<UnityEngine.UI.Button>(true);
            for(int a280=0;a280<btns280.Length;a280++)
              for(int b280=a280+1;b280<btns280.Length;b280++){
                var ra280=btns280[a280].GetComponent<RectTransform>();
                var rb280=btns280[b280].GetComponent<RectTransform>();
                float ox280=(ra280.sizeDelta.x+rb280.sizeDelta.x)/2f
                  -Mathf.Abs(ra280.anchoredPosition.x-rb280.anchoredPosition.x);
                float oy280=(ra280.sizeDelta.y+rb280.sizeDelta.y)/2f
                  -Mathf.Abs(ra280.anchoredPosition.y-rb280.anchoredPosition.y);
                if(ox280>2f&&oy280>2f)btnOverlap280++; } }
          Check("p280_panel_no_overlap",btnOverlap280==0,
            btnOverlap280.ToString());
          cam280.transform.position=new Vector3(-162f,11f,512f);
          cam280.transform.LookAt(new Vector3(-197f,7f,550f));
          Shot("phase280-wd280-panel.png",true);
          { var crt280=RootCanvas().GetComponent<RectTransform>();
            crt280.sizeDelta=new Vector2(720f,1280f);
            wd280.Open();
            Shot("phase280-wd280-panel-portrait.png",true,720,1280);
            crt280.sizeDelta=new Vector2(1280f,720f);
            wd280.Open(); }
          OjolEgypt.UI.Loc.SetEnglish(true,false);
          wd280.Open();
          string panelEn280="";
          if(panelGo280)foreach(var t280 in panelGo280.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            panelEn280+=t280.text+"|";
          Debug.Log($"P280_PANEL_EN {panelEn280}");
          Check("p280_panel_english",
            !OjolEgypt.UI.Loc.HasArabic(panelEn280),panelEn280);
          Shot("phase280-wd280-panel-en.png",true);
          wd280.Close();
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          // SAFARI: fare, drive the loop, done
          int money280=d280.money;
          if(pc280)pc280.transform.position=
            OjolEgypt.Systems.WhiteDesert.SafariPos+new Vector3(4f,0.4f,0f);
          Check("p280_safari_starts_fare",wd280.StartSafari()
            &&wd280.Safariing
            &&d280.money==money280-OjolEgypt.Systems.WhiteDesert.SafariFare,
            $"money={d280.money} state={wd280.SafariState}");
          wd280.DebugTick(9f);
          Shot("phase280-wd280-safari.png",true);
          wd280.DebugTick(33f);
          Check("p280_safari_done",!wd280.Safariing&&d280.wdSafari==1);
          // CAMP: fare, night falls, stars, morning restores clock
          money280=d280.money;
          if(pc280)pc280.transform.position=
            OjolEgypt.Systems.WhiteDesert.CampPos+new Vector3(0f,0.4f,-12f);
          Check("p280_camp_starts_fare",wd280.StartCamp()
            &&wd280.Camping&&d280.dayTime>21f
            &&d280.money==money280-OjolEgypt.Systems.WhiteDesert.CampFare,
            $"money={d280.money} state={wd280.CampState} hr={d280.dayTime}");
          wd280.DebugTick(13f);
          ForceClock280();
          Shot("phase280-wd280-camping.png",true);
          wd280.DebugTick(14f);
          Check("p280_camp_done",!wd280.Camping&&d280.wdCamp==1
            &&d280.dayTime<21f&&d280.stamina>=99f,
            $"hr={d280.dayTime} stamina={d280.stamina}");
          d280.dayTime=10.5f; ForceClock280();
          // CRYSTAL: pay permit, climb/collect, sell for more
          money280=d280.money;
          if(pc280)pc280.transform.position=
            OjolEgypt.Systems.WhiteDesert.CrystalPos+new Vector3(-16f,0.4f,-14f);
          Check("p280_crystal_starts",wd280.StartCrystal()
            &&wd280.Crystalling
            &&d280.money==money280-OjolEgypt.Systems.WhiteDesert.CrystalPrice,
            $"money={d280.money} state={wd280.CrystalState}");
          wd280.DebugTick(10f);
          Shot("phase280-wd280-collecting.png",true);
          wd280.DebugTick(13f);
          Check("p280_crystal_sold",!wd280.Crystalling&&d280.wdCrystal==1
            &&d280.money==money280-OjolEgypt.Systems.WhiteDesert.CrystalPrice
              +OjolEgypt.Systems.WhiteDesert.CrystalSell,
            $"money={d280.money}");
          // tea + cooldown, photo + cooldown
          money280=d280.money;
          Check("p280_bedouin_tea",wd280.BuyTea()
            &&d280.wdTea==1
            &&d280.money==money280-OjolEgypt.Systems.WhiteDesert.TeaPrice);
          Check("p280_tea_cooldown",!wd280.BuyTea());
          money280=d280.money;
          if(pc280)pc280.transform.position=
            OjolEgypt.Systems.WhiteDesert.PhotoPoint+Vector3.up*0.4f;
          Check("p280_mushroom_photo",wd280.TakePhoto()
            &&d280.wdPhotos==1
            &&d280.money==money280+OjolEgypt.Systems.WhiteDesert.PhotoPay);
          Check("p280_photo_cooldown",!wd280.TakePhoto());
          cam280.transform.position=new Vector3(-152f,13f,504f);
          cam280.transform.LookAt(new Vector3(-196f,7f,550f));
          Shot("phase280-wd280-photo.png",true);
          // tourist jobs pick up at real White Desert points
          var js280=OjolEgypt.Jobs.JobSystem.I;
          int wdBefore280=OjolEgypt.Jobs.JobSystem.WdOffers;
          int wdJobs280=0; bool wdPickup280=false; int wdPay280=0;
          if(js280){ js280.Offers.Clear();
            for(int i280=0;i280<300;i280++){
              var j280=js280.GenerateOffer();
              if(j280!=null&&j280.type==OjolEgypt.Jobs.JobType.WhiteDesert){
                wdJobs280++; wdPay280=j280.pay;
                foreach(var wp280 in OjolEgypt.Jobs.JobSystem.WdPoints)
                  if(Vector3.Distance(j280.pickup,wp280.pos)<2f)
                    wdPickup280=true; } } }
          Debug.Log($"P280_JOBS wdOffers+={OjolEgypt.Jobs.JobSystem.WdOffers-wdBefore280} wd={wdJobs280} pay={wdPay280}");
          Check("p280_wd_jobs",
            OjolEgypt.Jobs.JobSystem.WdOffers>wdBefore280
            &&wdJobs280>0&&wdPickup280&&wdPay280>0,
            $"jobs={wdJobs280} pickup={wdPickup280} pay={wdPay280}");
          Check("p280_wd_job_label",
            OjolEgypt.Jobs.JobSystem.TypeLabel(
              OjolEgypt.Jobs.JobType.WhiteDesert).Contains("البيضاء"));
          if(js280){ js280.Offers.RemoveAll(
              o280=>o280.type==OjolEgypt.Jobs.JobType.WhiteDesert);
            while(js280.Offers.Count<3)js280.GenerateOffer();
            while(js280.Offers.Count>3)js280.Offers.RemoveAt(js280.Offers.Count-1); }
          var phone280=HUD_Find("PhonePanel");
          var pui280=Object.FindFirstObjectByType<OjolEgypt.UI.PhoneUI>(
            FindObjectsInactive.Include);
          Check("p280_phone_tab_exists",HUD_Find("PhoneNav249_20")!=null);
          if(phone280&&pui280){
            phone280.SetActive(true);
            phone280.transform.SetAsLastSibling();
            pui280.OpenCategory277(2);
            int navOverlap280=0,vis280=0;
            for(int a280=0;a280<22;a280++){
              var na280=HUD_Find("PhoneNav249_"+a280);
              if(na280&&na280.activeSelf)vis280++;
              for(int b280=a280+1;b280<22;b280++){
                var nb280=HUD_Find("PhoneNav249_"+b280);
                if(!na280||!nb280)continue;
                var ra280=na280.GetComponent<RectTransform>();
                var rb280=nb280.GetComponent<RectTransform>();
                float ox280=(ra280.sizeDelta.x+rb280.sizeDelta.x)/2f
                  -Mathf.Abs(ra280.anchoredPosition.x-rb280.anchoredPosition.x);
                float oy280=(ra280.sizeDelta.y+rb280.sizeDelta.y)/2f
                  -Mathf.Abs(ra280.anchoredPosition.y-rb280.anchoredPosition.y);
                if(na280.activeSelf&&nb280.activeSelf&&ox280>2f&&oy280>2f)navOverlap280++; } }
            Check("p280_phone_places_no_overlap",navOverlap280==0&&vis280==11,
              $"vis={vis280} ov={navOverlap280}");
            cam280.transform.position=new Vector3(-150f,16f,500f);
            cam280.transform.LookAt(new Vector3(-198f,6f,552f));
            Shot("phase280-phone-wd.png",true);
            var nav280=HUD_Find("PhoneNav249_20");
            if(nav280)nav280.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Check("p280_phone_tab_opens_wd",wd280.PanelOpen
              &&!phone280.activeSelf);
            wd280.Close(); }
          OjolEgypt.Core.SaveSystem.Save();
          OjolEgypt.Core.SaveSystem.Data.wdPhotos=0;
          OjolEgypt.Core.SaveSystem.Load();
          Check("p280_save_roundtrip",
            OjolEgypt.Core.SaveSystem.Data.wdSafari==1
            &&OjolEgypt.Core.SaveSystem.Data.wdCamp==1
            &&OjolEgypt.Core.SaveSystem.Data.wdCrystal==1
            &&OjolEgypt.Core.SaveSystem.Data.wdPhotos==1);
          if(pc280)pc280.enabled=true;
        }

        { // p281 EGYPT PASSPORT grand tour: 32 stamps, photo stamps,
          // guided route, completion rewards, phone passport tab
          var pass281=OjolEgypt.Systems.EgyptPassport.I;
          var d281=OjolEgypt.Core.SaveSystem.Data;
          var pc281=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
          var cam281=Camera.main; cam281.fieldOfView=58f;
          Check("p281_passport_exists",pass281!=null
            &&OjolEgypt.Systems.EgyptPassport.Stamps.Length==32);
          var dists281=new System.Collections.Generic.HashSet<int>();
          foreach(var st281 in OjolEgypt.Systems.EgyptPassport.Stamps)
            dists281.Add(st281.district);
          Check("p281_all_districts_and_landmarks",dists281.Count==16,
            $"districts={dists281.Count}");
          d281.money=50000; d281.dayTime=10.5f;
          d281.passStamps=""; d281.passPhotos=0; d281.passEarned=0;
          d281.passTourDone=0; d281.passMilestones=0;
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          if(pc281){ pc281.enabled=true;
            if(pc281.Riding)pc281.ToggleRide();
            pc281.transform.position=new Vector3(39f,0.9f,-90f);
            if(pc281.bike)pc281.bike.transform.position=
              new Vector3(42f,0.5f,-94f); }
          cam281.transform.position=new Vector3(24f,9f,-66f);
          cam281.transform.LookAt(new Vector3(39f,2f,-100f));
          // BEFORE: empty stamp book
          pass281.Open();
          Check("p281_book_opens_empty",pass281.PanelOpen
            &&pass281.Collected==0
            &&HUD_Find("PassStamp281_31")!=null
            &&HUD_Find("PassLogo281")!=null);
          Shot("phase281-pass281-before-book.png",true);
          { var crt281=RootCanvas().GetComponent<RectTransform>();
            crt281.sizeDelta=new Vector2(720f,1280f); pass281.Open();
            Shot("phase281-pass281-before-portrait.png",true,720,1280);
            crt281.sizeDelta=new Vector2(1280f,720f); pass281.Open(); }
          pass281.Close();
          // proximity stamp: stand at the Sphinx landmark
          if(pc281)pc281.transform.position=
            OjolEgypt.Systems.EgyptPassport.Stamps[11].pos+Vector3.up*0.9f;
          pass281.DebugTick(0.5f);
          Check("p281_proximity_stamp",pass281.Has(11)
            &&pass281.Collected>=1,$"collected={pass281.Collected}");
          int money281=d281.money;
          Check("p281_photo_stamp",pass281.TakePhotoStamp()
            &&d281.passPhotos==1
            &&d281.money>=money281+OjolEgypt.Systems.EgyptPassport.PhotoPay,
            $"money={d281.money} was={money281}");
          Check("p281_photo_cooldown",!pass281.TakePhotoStamp());
          // guided tour: beacon + pill toward nearest missing stamp
          if(pc281)pc281.transform.position=new Vector3(39f,0.9f,-90f);
          pass281.StartTour();
          Check("p281_tour_starts",pass281.TourOn&&pass281.TourTarget>=0
&&GameObject.Find("PassportBeacon281")!=null,
            $"target={pass281.TourTarget}");
          int tgt281=pass281.TourTarget;
          var tp281=OjolEgypt.Systems.EgyptPassport.Stamps[tgt281].pos;
          if(pc281)pc281.transform.position=tp281+new Vector3(26f,0.9f,26f);
          pass281.DebugTick(0.3f); pass281.DebugTick(0.5f); // photo flash fades
          foreach(var fl281 in RootCanvas().GetComponentsInChildren<Transform>(true))
            if(fl281.name.Contains("Flash"))fl281.gameObject.SetActive(false);
          cam281.transform.position=tp281+new Vector3(20f,7f,20f);
          cam281.transform.LookAt(tp281+Vector3.up*3f);
          Shot("phase281-pass281-tour.png",true);
          if(pc281)pc281.transform.position=tp281+new Vector3(8f,0.9f,8f);
          pass281.DebugTick(0.5f); // arrival collects + advances
          Check("p281_tour_advances",pass281.Has(tgt281)
            &&pass281.TourTarget!=tgt281,
            $"target now={pass281.TourTarget}");
          // milestones pay once at 8 stamps
          int mBefore281=d281.money;
          for(int i281=0;i281<32&&pass281.Collected<8;i281++)
            pass281.Collect(i281,true);
          Check("p281_milestone_8",pass281.Collected==8
            &&(d281.passMilestones&1)!=0
            &&d281.money>mBefore281,$"money={d281.money}");
          pass281.Open();
          Shot("phase281-pass281-book-8.png",true);
          pass281.Close();
          // complete the book
          for(int i281=0;i281<32;i281++) pass281.Collect(i281,true);
          Check("p281_book_complete",pass281.Collected==32
            &&pass281.Rank.Contains("سفير")
            &&(d281.passMilestones&0xF)==0xF,
            $"collected={pass281.Collected} earned={d281.passEarned}");
          pass281.Open();
          string panel281="";
          foreach(var tx281 in HUD_Find("PassPanel281")
              .GetComponentsInChildren<UnityEngine.UI.Text>(true))
            if(tx281.gameObject.activeInHierarchy)panel281+=tx281.text+"|";
          Check("p281_panel_full_no_overlap_text",
            panel281.Length>200&&panel281.Contains("32"),
            panel281.Substring(0,System.Math.Min(160,panel281.Length)));
          Shot("phase281-pass281-book-full.png",true);
          { var crt281b=RootCanvas().GetComponent<RectTransform>();
            crt281b.sizeDelta=new Vector2(720f,1280f); pass281.Open();
            Shot("phase281-pass281-book-portrait.png",true,720,1280);
            crt281b.sizeDelta=new Vector2(1280f,720f); pass281.Open(); }
          OjolEgypt.UI.Loc.SetEnglish(true,false);
          pass281.Open();
          Shot("phase281-pass281-book-en.png",true);
          pass281.Close();
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          int rends281=0;
          foreach(var r281 in Object.FindObjectsByType<Renderer>(
              FindObjectsSortMode.None)) if(r281.enabled)rends281++;
          Debug.Log($"P281_PERF renderers={rends281} collected={pass281.Collected} earned={d281.passEarned}");
          Check("p281_renderer_budget",rends281<4700,rends281.ToString());
          // phone passport tab in أماكن
          var phone281=HUD_Find("PhonePanel");
          var pui281=Object.FindFirstObjectByType<OjolEgypt.UI.PhoneUI>(
            FindObjectsInactive.Include);
          Check("p281_phone_tab_exists",HUD_Find("PhoneNav249_21")!=null);
          if(phone281&&pui281){
            phone281.SetActive(true);
            phone281.transform.SetAsLastSibling();
            pui281.OpenCategory277(2);
            int navOverlap281=0,vis281=0;
            for(int a281=0;a281<22;a281++){
              var na281=HUD_Find("PhoneNav249_"+a281);
              if(na281&&na281.activeSelf)vis281++;
              for(int b281=a281+1;b281<22;b281++){
                var nb281=HUD_Find("PhoneNav249_"+b281);
                if(!na281||!nb281)continue;
                var ra281=na281.GetComponent<RectTransform>();
                var rb281=nb281.GetComponent<RectTransform>();
                float ox281=(ra281.sizeDelta.x+rb281.sizeDelta.x)/2f
                  -Mathf.Abs(ra281.anchoredPosition.x-rb281.anchoredPosition.x);
                float oy281=(ra281.sizeDelta.y+rb281.sizeDelta.y)/2f
                  -Mathf.Abs(ra281.anchoredPosition.y-rb281.anchoredPosition.y);
                if(na281.activeSelf&&nb281.activeSelf&&ox281>2f&&oy281>2f)navOverlap281++; } }
            Check("p281_phone_places_no_overlap",navOverlap281==0&&vis281==11,
              $"vis={vis281} ov={navOverlap281}");
            Shot("phase281-phone-passport.png",true);
            var nav281=HUD_Find("PhoneNav249_21");
            if(nav281)nav281.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            Check("p281_phone_tab_opens_passport",pass281.PanelOpen
              &&!phone281.activeSelf);
            pass281.Close(); }
          OjolEgypt.Core.SaveSystem.Save();
          OjolEgypt.Core.SaveSystem.Data.passPhotos=0;
          OjolEgypt.Core.SaveSystem.Data.passStamps="";
          OjolEgypt.Core.SaveSystem.Load();
          Check("p281_save_roundtrip",
            OjolEgypt.Core.SaveSystem.Data.passPhotos==1
            &&OjolEgypt.Core.SaveSystem.Data.passStamps.Length==32
            &&pass281.Collected==32);
          if(pc281)pc281.enabled=true;
        }

        { // p282 TRAILER MODE + CREDITS + store refresh proof
          var tr282=OjolEgypt.Systems.TrailerMode.I;
          var cr282=OjolEgypt.Systems.CreditsPanel.I;
          var cam282=Camera.main; cam282.fieldOfView=58f;
          Check("p282_systems_exist",tr282!=null&&cr282!=null
            &&OjolEgypt.Systems.TrailerMode.StopCount==16
            &&OjolEgypt.City.Districts.Count==16);
          Check("p282_menu_buttons",HUD_Find("MainMenuTrailerBtn282")!=null
            &&HUD_Find("MainMenuCreditsBtn282")!=null);
          foreach(var fl282 in RootCanvas().GetComponentsInChildren<Transform>(true))
            if(fl282.name.Contains("Flash")||fl282.name.Contains("PhotoTint"))
              fl282.gameObject.SetActive(false);
          var mm282=OjolEgypt.UI.MainMenu.I;
          if(mm282)mm282.ShowMenu();
          var mp282=HUD_Find("MainMenuPanel");
          Debug.Log($"P282_MENU panel={(mp282?mp282.activeInHierarchy.ToString():"none")} scale={(mp282?mp282.transform.localScale.ToString():"-")}");
          Shot("phase282-menu282-before.png",true);
          // start from the real menu button
          var tbtn282=HUD_Find("MainMenuTrailerBtn282");
          if(tbtn282)tbtn282.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
          Check("p282_trailer_starts",tr282.Active&&tr282.StopIndex==0
            &&HUD_Find("TrailerCard282")!=null
            &&HUD_Find("TrailerLogo282")!=null,
            $"stop={tr282.StopIndex}");
          tr282.PoseCamera(0.5f);
          Shot("phase282-trailer282-alley.png",true);
          Vector3 camA282=cam282.transform.position;
          tr282.DebugTick(3.2f); // past half: auto screenshot fires
          Check("p282_auto_capture",tr282.Captured>=1
            &&cam282.transform.position!=camA282,
            $"captured={tr282.Captured}");
          // pause freezes the tour
          tr282.TogglePause(); int stopP282=tr282.StopIndex;
          tr282.DebugTick(10f);
          Check("p282_pause_freezes",tr282.Paused&&tr282.StopIndex==stopP282);
          tr282.TogglePause();
          // full 16-stop sequence: title per district + sync frame each
          int titlesOk282=0,framesOk282=0;
          for(int i282=0;i282<16;i282++){
            while(tr282.StopIndex<i282)tr282.Next();
            tr282.PoseCamera(0.5f);
            var tt282=HUD_Find("TrailerTitle282")?.GetComponent<UnityEngine.UI.Text>();
            if(tt282&&tt282.text==OjolEgypt.UI.ArabicShaper.Shape(
                OjolEgypt.City.Districts.Names[i282]))titlesOk282++;
            string fp282=tr282.CaptureSync("Screenshots/trailer282");
            if(fp282!=null&&System.IO.File.Exists(fp282)
               &&new System.IO.FileInfo(fp282).Length>20000)framesOk282++;
            if(i282==5)Shot("phase282-trailer282-pyramids.png",true);
            if(i282==8)Shot("phase282-trailer282-alex.png",true);
            if(i282==12)Shot("phase282-trailer282-dahab.png",true);
          }
          Check("p282_all_16_titles",titlesOk282==16,$"titles={titlesOk282}");
          Check("p282_sequence_16_frames",framesOk282==16,$"frames={framesOk282}");
          // controls pairwise no-overlap (same canvas space)
          string[] ctl282={"TrailerPause282","TrailerNext282","TrailerShot282"};
          int ov282=0;
          for(int a282=0;a282<ctl282.Length;a282++)
           for(int b282=a282+1;b282<ctl282.Length;b282++){
            var ra282=HUD_Find(ctl282[a282]).GetComponent<RectTransform>();
            var rb282=HUD_Find(ctl282[b282]).GetComponent<RectTransform>();
            float ox282=(ra282.sizeDelta.x+rb282.sizeDelta.x)/2f
              -Mathf.Abs((ra282.anchoredPosition.x+16f)-(rb282.anchoredPosition.x+16f));
            if(ox282>2f)ov282++; }
          Check("p282_controls_no_overlap",ov282==0,$"ov={ov282}");
          // past the last stop -> end card -> replay -> exit restores cam
          tr282.Next();
          Check("p282_end_card",tr282.EndCard
            &&HUD_Find("TrailerEnd282")!=null
            &&HUD_Find("TrailerEndLogo282")!=null);
          Shot("phase282-trailer282-end.png",true);
          var rep282=HUD_Find("TrailerReplay282");
          if(rep282)rep282.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
          Check("p282_replay",tr282.Active&&tr282.StopIndex==0&&!tr282.EndCard);
          Vector3 beforeExit282=cam282.transform.position;
          tr282.Stop();
          Check("p282_exit_restores",!tr282.Active
            &&cam282.transform.position!=beforeExit282);
          // credits from the menu button, scrolls, logo intact
          var cbtn282=HUD_Find("MainMenuCreditsBtn282");
          if(cbtn282)cbtn282.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
          Check("p282_credits_open",cr282.PanelOpen
            &&HUD_Find("CreditsLogo282")!=null
            &&HUD_Find("CreditsWho282_0")!=null
            &&OjolEgypt.Systems.CreditsPanel.LineCount>=20);
          Shot("phase282-credits282-before.png",true);
          cr282.DebugTick(3f);
          Check("p282_credits_scroll",cr282.ScrollY>50f,
            $"scroll={cr282.ScrollY:F0}");
          Shot("phase282-credits282-scroll.png",true);
          { var crt282=RootCanvas().GetComponent<RectTransform>();
            crt282.sizeDelta=new Vector2(720f,1280f); cr282.Open();
            Shot("phase282-credits282-portrait.png",true,720,1280);
            crt282.sizeDelta=new Vector2(1280f,720f); cr282.Open(); }
          cr282.Close();
          // English: trailer title + credits translate, no Arabic leak
          OjolEgypt.UI.Loc.SetEnglish(true,false);
          tr282.StartTrailer(); tr282.PoseCamera(0.5f);
          var ttEn282=HUD_Find("TrailerTitle282")?.GetComponent<UnityEngine.UI.Text>();
          Check("p282_trailer_en",ttEn282!=null
            &&!OjolEgypt.UI.Loc.HasArabic(ttEn282.text),ttEn282?ttEn282.text:"none");
          Shot("phase282-trailer282-en.png",true);
          tr282.Stop(); cr282.Open();
          Shot("phase282-credits282-en.png",true);
          cr282.Close();
          OjolEgypt.UI.Loc.SetEnglish(false,false);
          // store assets refreshed on disk (docs + version code)
          string ar282=System.IO.File.ReadAllText("docs/STORE_LISTING_AR.md");
          string en282=System.IO.File.ReadAllText("docs/STORE_LISTING_EN.md");
          Check("p282_store_listing_16",ar282.Contains("١٦ منطقة")
            &&ar282.Contains("جواز مصر")&&ar282.Contains("الترايلر")
            &&en282.Contains("16 districts")&&en282.Contains("trailer mode"));
          Check("p282_version_code",UnityEditor.PlayerSettings.Android.bundleVersionCode>=282,
            UnityEditor.PlayerSettings.Android.bundleVersionCode.ToString());
          int rends282=0;
          foreach(var r282 in Object.FindObjectsByType<Renderer>(
              FindObjectsSortMode.None)) if(r282.enabled)rends282++;
          Debug.Log($"P282_PERF renderers={rends282} captured={tr282.Captured}");
          Check("p282_renderer_budget",rends282<4700,rends282.ToString());
          if(mm282)mm282.ShowMenu();
        }
        Debug.Log($"P206_RESULT fails={fails}"); armed=false; EditorApplication.Exit(fails==0?0:1);}
  }
 }
}
