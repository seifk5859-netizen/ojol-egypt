using UnityEngine; using UnityEngine.UI; using UnityEngine.EventSystems; using OjolEgypt.City; using OjolEgypt.Systems; using OjolEgypt.UI; using OjolEgypt.Jobs; using OjolEgypt.Player; using OjolEgypt.Vehicle; using OjolEgypt.AI; using OjolEgypt.World;
namespace OjolEgypt.Core {
 // Builds a playable greybox scene at runtime: city, player+bike (primitives until
 // Blender models land), traffic, pedestrians, sun. Lets us test systems before art.
 public class Bootstrap : MonoBehaviour {
  void Awake(){
    var city=new GameObject("City"); var cityGen=city.AddComponent<CityGenerator>();
    var sunGo=new GameObject("Sun"); var sun=sunGo.AddComponent<Light>(); sun.type=LightType.Directional; sun.shadows=LightShadows.Soft;
    sun.color=new Color(1f,.90f,.76f); sun.intensity=1.28f; sun.shadowStrength=0.68f; // p48 match DayCycle
    // Phase 16: tighter bias = shadows hug walls/props (contact grounding);
    // DayCycle owns colour/intensity/shadowStrength per-frame, not the bias.
    sun.shadowBias=0.03f; sun.shadowNormalBias=0.45f;
    // Gradient sky (procedural skybox, tinted by DayCycle) + trilight ambient
    // (azure sky / warm sand bounce / dusty ground) + warm horizon haze.
    // Phase 32: deeper zenith + thinner atmosphere + stronger sun and less
    // ambient fill (the phase-31 frame was flat/pastel, sky solid pale
    // blue); PostGrade finishes the look. Initial values match DayCycle's
    // noon so the first frame does not snap on its first Update.
    var skyMat=new Material(Shader.Find("Skybox/Procedural"));
    skyMat.SetColor("_SkyTint",new Color(.36f,.56f,.82f));
    skyMat.SetColor("_GroundColor",new Color(.62f,.55f,.45f));
    skyMat.SetFloat("_Exposure",1.05f); skyMat.SetFloat("_AtmosphereThickness",0.72f);
    skyMat.SetFloat("_SunSize",0.035f); skyMat.SetFloat("_SunSizeConvergence",6f);
    RenderSettings.skybox=skyMat;
    RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
    RenderSettings.ambientSkyColor=new Color(.30f,.47f,.70f);
    RenderSettings.ambientEquatorColor=new Color(.72f,.58f,.42f);
    RenderSettings.ambientGroundColor=new Color(.48f,.37f,.26f);
    RenderSettings.ambientIntensity=0.72f;
    RenderSettings.fog=true; RenderSettings.fogMode=FogMode.Linear;
    RenderSettings.fogColor=new Color(.88f,.79f,.62f);
    RenderSettings.fogStartDistance=165f; RenderSettings.fogEndDistance=560f;
    BuildClouds(); BuildHorizon(); // p33 open-area skyline ring
    var dc=new GameObject("DayCycle").AddComponent<DayCycle>(); dc.sun=sun;
    // bike greybox
    var bikeGo=new GameObject("Bike"); bikeGo.transform.position=new Vector3(0,0.6f,0);
    var rb=bikeGo.AddComponent<Rigidbody>(); rb.mass=180f;
    rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic; // p215 no tunneling
    rb.interpolation=RigidbodyInterpolation.Interpolate;
    rb.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;
    // p216: these settings were swallowed by // comments on the same
    // line, leaving a VERTICAL capsule the bike balanced on (rest
    // y=0.87, ground ray missed, throttle did nothing from rest).
    var col=bikeGo.AddComponent<CapsuleCollider>();
    col.radius=0.29f; col.height=1.85f; col.direction=2; // along bike, narrow for غرز
    col.center=new Vector3(0,-0.36f,0); // rest height y~0.6, visual wheels on road
    col.material=new PhysicsMaterial("BikeTyre"){dynamicFriction=0f,staticFriction=0f,
      frictionCombine=PhysicsMaterialCombine.Minimum}; // grip coded in MotorbikeController
    var visual=new GameObject("Visual"); visual.transform.SetParent(bikeGo.transform,false);
    // Phase 70: ready-made licensed Mint delivery motorbike + Quaternius
    // seated hero rider. No primitive bike/rider fallback.
    var bikeModel=LoadModel("DeliveryMotorbike",visual.transform,new Vector3(0,-0.3f,0),Quaternion.Euler(-90f,0,0));
    var riderModel=LoadCharacter("HeroRiderSeated",visual.transform,new Vector3(0,-0.3f,-0.05f));
    if(riderModel){ riderModel.name="Rider"; riderModel.transform.localScale=Vector3.one*1.07f; } // p214 rider reads over box
    Transform FindWheel(string n){ foreach(var t in visual.GetComponentsInChildren<Transform>(true)) if(t.name==n)return t; return null; }
    var bike=bikeGo.AddComponent<MotorbikeController>(); bike.visual=visual.transform;
    bike.frontWheel=FindWheel("FrontWheel"); bike.rearWheel=FindWheel("RearWheel");
    // player + camera
    var playerGo=new GameObject("Player"); var cc=playerGo.AddComponent<CharacterController>(); cc.enabled=false;
    var pc=playerGo.AddComponent<PlayerController>(); pc.bike=bike; pc.cc=cc;
    var footBody=new GameObject("FootBody"); footBody.transform.SetParent(playerGo.transform,false);
    LoadCharacter("HeroRider",footBody.transform,Vector3.zero); // ready-made on-foot hero
    footBody.SetActive(false);
    var rig=new GameObject("CameraRig"); pc.cameraRig=rig.transform;
    var camGo=new GameObject("Main Camera"); camGo.tag="MainCamera"; camGo.transform.SetParent(rig.transform,false);
    camGo.transform.localPosition=new Vector3(0,1.2f,-7.5f); camGo.transform.localRotation=Quaternion.Euler(12f,0,0);
    var cam=camGo.AddComponent<Camera>(); cam.farClipPlane=600f; cam.clearFlags=CameraClearFlags.Skybox; cam.backgroundColor=new Color(.55f,.75f,.92f); camGo.AddComponent<AudioListener>(); camGo.AddComponent<OjolEgypt.Systems.SoftLimiter>(); // p207
    camGo.AddComponent<PostGrade>(); // phase 32 filmic grade (World/PostGrade.cs)
    new GameObject("PerformanceManager").AddComponent<PerformanceManager>(); // after camera: its Awake reads Camera.main
    // jobs
    var jobs=new GameObject("JobSystem").AddComponent<JobSystem>(); jobs.player=playerGo.transform; // follows bike when riding, counts on-foot arrival too
    // traffic + pedestrians (phase 7C variety: pickup added, lanes cover the
    // whole grid incl. +312, spawns staggered so vehicles don't stack)
    // phase 18: first eight vehicles seed the spawn avenues (both
    // directions, 30-62m out) so the opening view is never an empty
    // boulevard; the rest spread over the grid and recycle in.
    // phase 57: sixteen seeds (p56 hud shot: one taxi and an empty
    // avenue by the time the camera settled -- the 8 seeds had all
    // driven out of frame). Staggered 26-120m on both avenues and
    // both directions so traffic is arriving, leaving and crossing
    // at any moment in the first minute, with a hand-picked kind mix
    // (no trailer/police/truck in the opening frame).
    (Vector3 pos,int dx,int dz)[] seedTraffic={
      (new Vector3(3.2f,0.7f,26f),0,1),(new Vector3(-3.2f,0.7f,44f),0,-1),
      (new Vector3(3.2f,0.7f,62f),0,1),(new Vector3(-3.2f,0.7f,84f),0,-1),
      (new Vector3(3.2f,0.7f,-34f),0,1),(new Vector3(-3.2f,0.7f,-58f),0,-1),
      (new Vector3(3.2f,0.7f,-80f),0,1),(new Vector3(-3.2f,0.7f,-98f),0,-1),
      (new Vector3(-36f,0.7f,-3.2f),1,0),(new Vector3(34f,0.7f,3.2f),-1,0),
      (new Vector3(52f,0.7f,-3.2f),1,0),(new Vector3(-58f,0.7f,3.2f),-1,0),
      (new Vector3(78f,0.7f,3.2f),-1,0),(new Vector3(-84f,0.7f,-3.2f),1,0),
      (new Vector3(3.2f,0.7f,118f),0,1),(new Vector3(-3.2f,0.7f,122f),0,-1)};
    VehicleKind[] seedKinds={VehicleKind.Microbus,VehicleKind.Taxi,
      VehicleKind.Car,VehicleKind.TukTuk,VehicleKind.Pickup,VehicleKind.Car,
      VehicleKind.Microbus,VehicleKind.Taxi,VehicleKind.TukTuk,VehicleKind.Car,
      VehicleKind.Van,VehicleKind.Microbus,VehicleKind.Taxi,VehicleKind.Pickup,
      VehicleKind.Car,VehicleKind.Microbus};
    for(int i=0;i<(Application.isBatchMode?24:64);i++){ // p215 denser traffic (Seif: lots of cars)
      var v=new GameObject("Traffic"+i); float lane=(i%9-4)*78f;
      float along=-290f+(i*53%580)+Random.Range(-12f,12f);
      v.transform.position=i<seedTraffic.Length?seedTraffic[i].pos
        :i%2==0?new Vector3(lane+3.2f,0.7f,along):new Vector3(along,0.7f,lane-3.2f);
      var kind=i<seedKinds.Length?seedKinds[i]
        :i==20||i%17==8?VehicleKind.Trailer:i%13==6?VehicleKind.Police:i%9==3?VehicleKind.Truck
        :i%5==0?VehicleKind.Microbus:i%7==0?VehicleKind.TukTuk:i%11==5?VehicleKind.Van
        :i%4==1?VehicleKind.Taxi:i%6==2?VehicleKind.Pickup:VehicleKind.Car;
      var tm=LoadModel(VehicleVariants.ModelName(kind),
        v.transform,new Vector3(0,-0.7f,0),Quaternion.Euler(-90f,0,0));
      if(tm!=null) VehicleVariants.TintPaint(tm); // ready-made licensed fleet only
      var vcol=v.AddComponent<BoxCollider>(); vcol.size=VehicleVariants.ColliderSize(kind);
      vcol.center=new Vector3(0,vcol.size.y/2f-0.7f,0); // root sits at y=0.7: keep box above ground
      var ai=v.AddComponent<TrafficAI>(); ai.kind=kind;
      if(i<seedTraffic.Length) ai.SeedHeading(seedTraffic[i].dx,seedTraffic[i].dz);
    }
    // phase 18: first twelve peds seed the spawn sidewalks
    // phase 57: eighteen -- p56 hud shot had no visible pedestrian
    Vector3[] seedPeds={
      new Vector3(8.5f,0.9f,18f),new Vector3(-8.5f,0.9f,27f),
      new Vector3(8.5f,0.9f,44f),new Vector3(-8.5f,0.9f,-20f),
      new Vector3(8.5f,0.9f,-34f),new Vector3(-8.5f,0.9f,-52f),
      new Vector3(20f,0.9f,8.5f),new Vector3(36f,0.9f,-8.5f),
      new Vector3(-24f,0.9f,-8.5f),new Vector3(-44f,0.9f,8.5f),
      new Vector3(58f,0.9f,8.5f),new Vector3(-64f,0.9f,-8.5f),
      new Vector3(8.5f,0.9f,12f),new Vector3(-8.5f,0.9f,36f),
      new Vector3(8.5f,0.9f,-14f),new Vector3(-8.5f,0.9f,-42f),
      new Vector3(28f,0.9f,8.5f),new Vector3(-34f,0.9f,8.5f)};
    for(int i=0;i<(Application.isBatchMode?27:96);i++){
      var p=new GameObject("Ped"+i);
      // spawn on a sidewalk lane (road line +-8.5), not inside a building
      float road=(Random.Range(-4,5))*78f, side=Random.value<0.5f?-8.5f:8.5f;
      float along=Random.Range(-300f,300f);
      p.transform.position=i<seedPeds.Length?seedPeds[i]
        :i%2==0?new Vector3(road+side,0.9f,along):new Vector3(along,0.9f,road+side);
      float speed=PedestrianVariants.Build(p); // archetype clothing/skin/height
      var pcol=p.AddComponent<CapsuleCollider>(); pcol.height=1.7f; pcol.radius=0.30f; // p215 forgiving ped hitbox
      var ped=p.AddComponent<PedestrianAI>(); ped.playerBike=bikeGo.transform; ped.walkSpeed=speed;
    }
    string[] shops={"Shop_Koshary","Shop_Ahwa","Shop_Pharmacy"};
    for(int i=0;i<shops.Length;i++){ var sh=new GameObject(shops[i]); sh.transform.position=new Vector3(14f+i*16f,0,18f); sh.transform.rotation=Quaternion.identity; LoadModel(shops[i],sh.transform,Vector3.zero,Quaternion.Euler(-90f,0,0));
     StaticCombiner.Combine(sh.transform,"P58Shop"); } // p58 renderer budget: FBX shop ~140 parts -> per-material
    new GameObject("GameManager").AddComponent<GameManager>();
    cityGen.player=bikeGo.transform;
    var audio=new GameObject("Audio").AddComponent<AudioManager>(); audio.bike=bike; audio.player=playerGo.transform;
    new GameObject("Quests").AddComponent<QuestSystem>();
    new GameObject("JobMarker").AddComponent<JobMarker>();
    new GameObject("JobVisuals").AddComponent<JobVisuals>(); // p210 cargo/customer/stops
    var feedback=new GameObject("DeliveryFeedback").AddComponent<DeliveryFeedback>(); // p202 juice
    jobs.OnCompleted+=j=>{ if(AudioManager.I) AudioManager.I.Cash(); if(Toast.I) Toast.I.ShowCash($"خلصت الطلب! +{j.pay} ج.م ★");
      feedback.Burst(bikeGo.transform.position,true); };
    jobs.OnStageChanged+=j=>{ if(j.stage==JobStage.ToDropoff){ if(AudioManager.I) AudioManager.I.Pickup();
      feedback.Burst(bikeGo.transform.position,false); } };
    float lastPing=-99f; // fresh-offer phone ding, at most every 25s and only while idle
    jobs.OnOffer+=j=>{ if(jobs.Active==null&&Time.time-lastPing>25f){ lastPing=Time.time;
      if(AudioManager.I) AudioManager.I.OfferPing(); } };
    var culler=new GameObject("Culler").AddComponent<ChunkCuller>(); culler.player=bikeGo.transform;
    // phase 18: culling follows the quality preset (was fixed 240/180,
    // so Medium paid High's chunk/actor cost)
    if(PerformanceManager.I){ culler.chunkDist=PerformanceManager.I.cullDistance;
      culler.actorDist=Mathf.Min(132f,PerformanceManager.I.cullDistance-35f); }
    culler.chunks=cityGen.chunks;
    foreach(var t in FindObjectsByType<TrafficAI>(FindObjectsSortMode.None)) culler.actors.Add(t.gameObject);
    foreach(var t in FindObjectsByType<PedestrianAI>(FindObjectsSortMode.None)) culler.actors.Add(t.gameObject);
    // Phase5: weather, police, achievements, walk-in interiors, rider anim, passenger
    var weather=new GameObject("Weather").AddComponent<WeatherSystem>(); weather.player=bikeGo.transform; weather.cam=cam;
    var police=new GameObject("Police").AddComponent<PoliceSystem>(); police.bike=bike; police.player=pc;
    var challenges=new GameObject("Challenges").AddComponent<ChallengeSystem>(); challenges.bike=bike; // p228
    var ach=new GameObject("Achievements").AddComponent<Achievements>(); ach.bike=bike;
    jobs.OnCompleted+=j=>ach.Check();
    var interiors=new GameObject("Interiors").AddComponent<Interiors>(); interiors.player=pc;
    var extra=new GameObject("ExtraInteriors").AddComponent<ExtraInteriors>(); extra.player=pc;
    var metroRide=new GameObject("MetroRide").AddComponent<MetroRide>(); metroRide.player=pc; // p251 rideable metro
    var feluccaRide=new GameObject("FeluccaRide").AddComponent<FeluccaRide>(); feluccaRide.player=pc; // p252 rideable felucca
    var tukMode=new GameObject("TukTukMode").AddComponent<TukTukMode>(); tukMode.player=pc; // p253 drivable tuk-tuk
    var riderAnim=visual.AddComponent<RiderAnimator>(); riderAnim.bike=bike; riderAnim.player=pc; riderAnim.footBody=footBody;
    riderAnim.Init(riderModel?riderModel.transform:null);
    visual.AddComponent<PassengerView>();
   // Phase9: rotating events/mini-games + visible bike/house upgrade tiers
   var seasons=new GameObject("Seasons").AddComponent<SeasonSystem>(); // p229 calendar/seasons
   var events=new GameObject("Events").AddComponent<EventsSystem>(); events.player=playerGo.transform;
   var upgrades=new GameObject("UpgradeVisuals").AddComponent<UpgradeVisuals>(); upgrades.bikeVisual=visual.transform;
    BuildUI(bike,jobs,bikeGo.transform,pc);
    var football=new GameObject("FootballPitch").AddComponent<FootballPitch>(); football.player=pc; // p254 shaabi pitch
    var busMode=new GameObject("MicrobusMode").AddComponent<MicrobusMode>(); busMode.player=pc; // p256 microbus route
    var biz=new GameObject("KosharyBusiness").AddComponent<KosharyBusiness>(); biz.player=pc; // p255 own koshary shop
    var port=new GameObject("PortDistrict").AddComponent<PortDistrict>(); port.player=pc; // p257 industrial port
    var cargo=new GameObject("PortCargoMode").AddComponent<PortCargoMode>(); cargo.player=pc; // p258 forklift + cargo truck
    var pyramids=new GameObject("PyramidsDistrict").AddComponent<PyramidsDistrict>(); pyramids.player=pc; // p259 pyramids excursion
    var museum=new GameObject("MuseumDistrict").AddComponent<MuseumDistrict>(); museum.player=pc; // p260 Egyptian museum
    var airport=new GameObject("AirportDistrict").AddComponent<AirportDistrict>(); airport.player=pc; // p261 airport outside city
    var pilot=new GameObject("PilotMode").AddComponent<PilotMode>(); pilot.player=pc; // p262 pilot small plane aerial tour
    var rivals=new GameObject("GhostRivals").AddComponent<GhostRivals>(); rivals.player=pc; // p265 ghost rival riders + weekly league
    var company=new GameObject("DeliveryCompany").AddComponent<DeliveryCompany>(); company.player=pc; // p266 own delivery company HQ+fleet
    var villa=new GameObject("Villa").AddComponent<Villa>(); villa.player=pc; // p267 buyable villa new district
    var wedding=new GameObject("WeddingParty").AddComponent<WeddingParty>(); wedding.player=pc; // p268 street wedding zaffa/DJ/fireworks
    var ramadan=new GameObject("RamadanFestival").AddComponent<RamadanFestival>(); ramadan.player=pc; // p269 Ramadan night festival mosque/market/cannon/mesaharati
    var newyear=new GameObject("NewYearFestival").AddComponent<NewYearFestival>(); newyear.player=pc; // p270 corniche New Year concert stage/band/lasers/fireworks/countdown
    var resort=new GameObject("RedSeaResort").AddComponent<RedSeaResort>(); resort.player=pc; // p271 Red Sea beach resort: highway, hotel, beach, swim, jet ski, seafood
    var alex=new GameObject("Alexandria").AddComponent<Alexandria>(); alex.player=pc; // p272 Alexandria: corniche, tram, library, Qaitbey citadel, seafood jobs
    var lux=new GameObject("Luxor").AddComponent<Luxor>(); lux.player=pc; // p273 Luxor: Karnak temple, balloon ride, horse carriage, tourist jobs
    var asw=new GameObject("Aswan").AddComponent<Aswan>(); asw.player=pc; // p274 Aswan: Nubian village, spice market, crocodile house, felucca, tourist jobs
    var siwa=new GameObject("Siwa").AddComponent<Siwa>(); siwa.player=pc; // p275 Siwa oasis: palm groves, Shali fortress, Cleopatra spring, salt lake swim, 4x4 safari, tourist jobs
    var dahab=new GameObject("Dahab").AddComponent<Dahab>(); dahab.player=pc; // p276 Dahab: Blue Hole diving, coral/fish, boardwalk cafes, snorkeling, tourist jobs
    var cath=new GameObject("SaintCatherine").AddComponent<SaintCatherine>(); cath.player=pc; // p278 Saint Catherine: monastery, Mount Sinai sunrise climb, camel, star camp, tourist jobs
    var fay=new GameObject("Fayoum").AddComponent<Fayoum>(); fay.player=pc; // p279 Fayoum/Wadi El Rayan: waterfalls, lake boat, sandboarding dunes, pottery village, tourist jobs
    var wd=new GameObject("WhiteDesert").AddComponent<WhiteDesert>(); wd.player=pc; // p280 White Desert: chalk formations, crystal mountain, star camp, safari, tourist jobs
    var pass=new GameObject("EgyptPassport").AddComponent<EgyptPassport>(); pass.player=pc; // p281 Egypt Passport grand tour: 32 stamps, photo stamps, guided route
    var trailer=new GameObject("TrailerMode").AddComponent<TrailerMode>(); trailer.player=pc; // p282 cinematic trailer tour + screenshot sequence
    var credits=new GameObject("CreditsPanel").AddComponent<CreditsPanel>(); // p282 scrolling credits
  }

  // Phase 32: puffy billboard clouds, one combined mesh = one draw
  // call (Ojol/Clouds shader; centre/size/alpha ride in uv2/uv3/uv4).
  // The old flattened spheres sat at y=120-175 over +-410m -- past the
  // camera far plane (cull+35) and layer-cull distance, so they never
  // rendered and the sky was solid blue. Now the layer follows the
  // camera (DayCycle) with puffs 55-165m out: a low cumulus layer
  // (y 40-66, big soft puffs peeking over the skyline in the gameplay
  // view) plus a high wispy layer (y 105-160) for look-up/photo views.
  // Seeded so the sky is stable between runs; first puffs are seeded
  // ahead of spawn (+Z) so the opening frame already has clouds.
  static void BuildClouds(){
   var rng=new System.Random(777);
   var verts=new System.Collections.Generic.List<Vector3>();
   var uv2=new System.Collections.Generic.List<Vector4>();
   var uv3=new System.Collections.Generic.List<Vector4>();
   var uv4=new System.Collections.Generic.List<Vector4>();
   var tris=new System.Collections.Generic.List<int>();
   void Puff(float ang,float radius,float y,float halfH,float aspect,float alpha){
    var centre=new Vector3(Mathf.Sin(ang)*radius,y,Mathf.Cos(ang)*radius);
    float flip=rng.NextDouble()<0.5?-1f:1f;
    float atlas=rng.NextDouble()<0.5?0f:0.5f;
    int b=verts.Count;
    foreach(var corner in new[]{new Vector2(-1,-1),new Vector2(1,-1),
                                new Vector2(1,1),new Vector2(-1,1)}){
     verts.Add(centre); // dummy position; shader billboards from uv2
     uv2.Add(new Vector4(centre.x,centre.y,centre.z,halfH));
     uv3.Add(new Vector4(corner.x,corner.y,alpha,aspect*flip));
     uv4.Add(new Vector4(atlas,0f,0f,0f));
    }
    tris.AddRange(new[]{b,b+1,b+2,b,b+2,b+3});
   }
   float R(float a,float b)=>(float)(a+rng.NextDouble()*(b-a));
   // p35: one huge wide puff read as a solid white ellipse (phase34
   // corniche). Clouds are now clusters of 3-4 smaller overlapping
   // puffs with sky gaps between clusters, lower alpha, rounder aspect.
   void Cluster(float ang,float radius,float y,float s){
    // p198 BIG LEAP 4: cumulus towers -- 4-6 puffs, a stacked crown puff
    // over the middle, rounder aspect and denser alpha so clouds read
    // volumetric over the skyline instead of faint smears at frame top
    int n=4+(rng.NextDouble()<0.6f?2:1);
    for(int k=0;k<n;k++){
     float dx=(k-(n-1)/2f)*s*R(0.72f,1.05f);
     float dome=1f-Mathf.Abs(k-(n-1)/2f)/Mathf.Max(n/2f,1f);
     Puff(ang+dx/Mathf.Max(radius,1f),radius+R(-6f,6f),
          y+R(-1.5f,2.5f)+dome*s*0.34f,s*R(0.46f,0.66f),
          R(1.35f,1.95f),R(0.72f,0.92f)); }
    Puff(ang,radius+R(-4f,4f),y+s*0.52f,s*R(0.40f,0.52f),R(1.25f,1.6f),R(0.85f,1f)); }
   for(int i=0;i<8;i++) // seeded ahead of spawn, above the skyline
    Cluster(R(-0.95f,0.95f),R(78f,130f),R(26f,40f),R(17f,24f)); // p198b in gameplay frame (v1 still above frame)
   for(int i=0;i<32;i++) // low cumulus ring
    Cluster(R(0f,Mathf.PI*2f),60f+Mathf.Pow((float)rng.NextDouble(),0.7f)*85f,
         R(24f,44f),R(15f,22f)); // p198b
   for(int i=0;i<16;i++) // high wispy layer
    Puff(R(0f,Mathf.PI*2f),R(45f,165f),R(110f,165f),R(9f,17f),
         R(3.2f,5.2f),R(0.16f,0.34f));
   var mesh=new Mesh();
   mesh.SetVertices(verts); mesh.SetUVs(1,uv2); mesh.SetUVs(2,uv3);
   mesh.SetUVs(3,uv4); mesh.SetTriangles(tris,0);
   mesh.bounds=new Bounds(new Vector3(0f,90f,0f),new Vector3(420f,240f,420f));
   var go=new GameObject("Clouds"); go.layer=31; // sky layer: exempt from chunk cull distances
   go.AddComponent<MeshFilter>().sharedMesh=mesh;
   var r=go.AddComponent<MeshRenderer>();
   var mat=new Material(Shader.Find("Ojol/Clouds"));
   mat.mainTexture=MakeCloudAtlas();
   mat.SetColor("_TopColor",new Color(1.02f,1f,0.96f,0.92f));
   mat.SetColor("_BaseColor",new Color(0.72f,0.78f,0.88f,1f));
   mat.SetFloat("_Tile",380f);
   r.sharedMaterial=mat;
   r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   r.receiveShadows=false;
   r.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;
   r.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
   r.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
  }

  // Phase 33: distant skyline ring (one combined mesh, layer 31) that
  // rides with the camera like the clouds. Open areas -- corniche over
  // the Nile, canal/bridge, city edge, market gaps -- used to end on a
  // hard ground edge against solid sky; now hazy rooftops, a few thin
  // minarets and a low dune band sit at ~400m where fog (~60%) melts
  // them into the horizon. Vertex colours carry two haze tones;
  // DayCycle tints the material per hour.
  static void BuildHorizon(){
   var rng=new System.Random(4242);
   var verts=new System.Collections.Generic.List<Vector3>();
   var cols=new System.Collections.Generic.List<Color>();
   var tris=new System.Collections.Generic.List<int>();
   void BoxAt(float ang,float radius,float w,float h,float depth,Color c){
    var centre=new Vector3(Mathf.Sin(ang)*radius,h/2f-2f,Mathf.Cos(ang)*radius);
    var right=new Vector3(Mathf.Cos(ang),0f,-Mathf.Sin(ang));
    var fwd=new Vector3(Mathf.Sin(ang),0f,Mathf.Cos(ang));
    int b=verts.Count;
    foreach(var sgn in new[]{new Vector3(-1,-1,-1),new Vector3(1,-1,-1),
        new Vector3(1,1,-1),new Vector3(-1,1,-1),new Vector3(-1,-1,1),
        new Vector3(1,-1,1),new Vector3(1,1,1),new Vector3(-1,1,1)}){
     verts.Add(centre+right*(sgn.x*w/2f)+Vector3.up*(sgn.y*h/2f)+fwd*(sgn.z*depth/2f));
     cols.Add(c); }
    foreach(int idx in new[]{0,1,2,0,2,3, 5,4,7,5,7,6, 4,0,3,4,3,7,
        1,5,6,1,6,2, 3,2,6,3,6,7}) tris.Add(b+idx);
   }
   float R(float a,float b)=>(float)(a+rng.NextDouble()*(b-a));
   // p34: bluer haze + per-box tone jitter + gaps + roof parapets, and a
   // lower nearer band -- the p33 ring read as one flat cardboard wall,
   // worst over the Nile where it merged with the far bank.
   Color Jit(Color c,float amt){ float j=R(-amt,amt);
     return new Color(c.r+j,c.g+j*0.9f,c.b+j*0.6f); }
   var near=new Color(.50f,.52f,.47f); var far=new Color(.55f,.58f,.62f); // p245 deeper blue-grey/warm haze, was washed beige cardboard
   for(int i=0;i<120;i++){ // far rooftops
    if(rng.NextDouble()<0.14) continue; // sky gaps between clusters
    float ang=i/120f*Mathf.PI*2f+R(-0.02f,0.02f);
    if(ang>1.42f&&ang<2.28f) continue; // p257 port district sector (east)
    if(ang>0.18f&&ang<0.82f) continue; // p261 airport sector (north-east)
    float cluster=0.5f+0.5f*Mathf.Sin(ang*3f+1.7f)*Mathf.Sin(ang*7f);
    float rad=R(395f,435f), w=R(16f,34f), h=R(8f,16f)+cluster*13f;
    BoxAt(ang,rad,w,h,R(12f,22f),Jit(rng.NextDouble()<0.38?new Color(.62f,.55f,.46f):far,0.05f)); // p245 warm rooftops among cool haze
    if(rng.NextDouble()<0.55) // parapet / rooftop block breaks the slab top
     BoxAt(ang+R(-0.012f,0.012f),rad,w*R(0.35f,0.6f),h+R(1.5f,3.5f),10f,Jit(far,0.03f));
    if(rng.NextDouble()<0.10) // minaret silhouette
     BoxAt(ang+0.03f,410f,3.2f,R(30f,42f),3.2f,Jit(far,0.02f));
   }
   for(int i=0;i<70;i++){ // nearer, lower band (dunes / low blocks)
    if(rng.NextDouble()<0.22) continue;
    float ang=i/70f*Mathf.PI*2f+R(-0.03f,0.03f);
    if(ang>1.42f&&ang<2.28f) continue; // p257 port sector
    if(ang>0.18f&&ang<0.82f) continue; // p261 airport sector
    BoxAt(ang,R(335f,370f),R(20f,42f),R(2.8f,6f),R(14f,24f),Jit(rng.NextDouble()<0.45?new Color(.42f,.50f,.38f):near,0.04f)); // p245 lower green/dune band
   }
   var mesh=new Mesh();
   mesh.SetVertices(verts); mesh.SetColors(cols); mesh.SetTriangles(tris,0);
   mesh.bounds=new Bounds(new Vector3(0f,20f,0f),new Vector3(940f,140f,940f));
   var go=new GameObject("Horizon"); go.layer=31;
   go.AddComponent<MeshFilter>().sharedMesh=mesh;
   var r=go.AddComponent<MeshRenderer>();
   r.sharedMaterial=new Material(Shader.Find("Ojol/Horizon"));
   r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   r.receiveShadows=false;
   r.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;
   r.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
   r.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
  }
  // Two puff variants side by side (512x256 atlas): clustered gaussian
  // blobs with a flatter base, eroded by fbm value noise so edges are
  // soft and irregular instead of a radial-gradient ellipse.
  static Texture2D MakeCloudAtlas(){
   const int W=512,H=256;
   var tex=new Texture2D(W,H,TextureFormat.RGBA32,true);
   var px=new Color[W*H];
   for(int variant=0;variant<2;variant++){
    var rng=new System.Random(1234+variant*999);
    var blobs=new System.Collections.Generic.List<(float x,float y,float r,float w)>();
    for(int i=0;i<19;i++){ // p198 denser cumulus cores
     float bx=0.14f+(float)rng.NextDouble()*0.72f;
     float dome=1f-Mathf.Abs(bx-0.5f)*1.5f; // taller in the middle
     float by=0.34f+(float)rng.NextDouble()*0.44f*Mathf.Max(dome,0.25f); // p198 taller domes
     blobs.Add((bx,by,0.07f+(float)rng.NextDouble()*0.10f,
                0.55f+(float)rng.NextDouble()*0.55f));
    }
    for(int y=0;y<H;y++) for(int x=0;x<W/2;x++){
     float u=x/(W/2f), v=y/(float)H;
     float density=0f;
     foreach(var b in blobs){
      float dx=(u-b.x)*1.55f, dy=v-b.y; // blobs wider than tall
      density+=b.w*Mathf.Exp(-(dx*dx+dy*dy)/(b.r*b.r));
     }
     float noise=Fbm(u*6f+variant*13.7f,v*6f);
     float d=density*(0.55f+0.75f*noise); // p35 stronger erosion
     float a=SStep(0.36f,0.88f,d)*0.98f;  // p198 solid cores, eroded edges
     a*=SStep(0.14f,0.34f,v);       // flat-ish cumulus base
     a*=1f-SStep(0.86f,1f,v);       // never touch atlas edge
     a*=SStep(0f,0.10f,u)*(1f-SStep(0.90f,1f,u));
     // R carries internal density shading for the shader (puff cores
     // bright, eroded edges darker) instead of a flat white fill.
     float shade=Mathf.Clamp01(0.22f+d*0.72f); // p198 core/base contrast
     px[y*W+x+variant*(W/2)]=new Color(shade,shade,shade,Mathf.Clamp01(a));
    }
   }
   tex.SetPixels(px); tex.Apply(true);
   tex.wrapMode=TextureWrapMode.Clamp; tex.filterMode=FilterMode.Bilinear;
   tex.anisoLevel=2;
   return tex;
  }
  // GLSL-style smoothstep (Mathf.SmoothStep lerps between two values).
  static float SStep(float e0,float e1,float x){
   float t=Mathf.Clamp01((x-e0)/(e1-e0)); return t*t*(3f-2f*t); }
  static float Fbm(float x,float y){
   float s=0f,amp=0.55f;
   for(int o=0;o<3;o++){ s+=amp*ValueNoise(x,y); x=x*2.13f+7.3f; y=y*2.13f+3.1f; amp*=0.5f; }
   return s; // ~0..1
  }
  static float ValueNoise(float x,float y){
   int xi=Mathf.FloorToInt(x), yi=Mathf.FloorToInt(y);
   float xf=x-xi, yf=y-yi;
   float sx=xf*xf*(3f-2f*xf), sy=yf*yf*(3f-2f*yf);
   float h00=Hash2(xi,yi),h10=Hash2(xi+1,yi),h01=Hash2(xi,yi+1),h11=Hash2(xi+1,yi+1);
   return Mathf.Lerp(Mathf.Lerp(h00,h10,sx),Mathf.Lerp(h01,h11,sx),sy);
  }
  static float Hash2(int x,int y){
   uint h=(uint)(x*374761393+y*668265263); h=(h^(h>>13))*1274126177u;
   return ((h^(h>>16))&0xffffff)/16777216f;
  }
  static Font uiFont;
  static Font displayFont;
  public static Font DisplayFont{ get{ if(displayFont==null)
     displayFont=Resources.Load<Font>("Fonts/OjolKufiDisplay")??UiFont;
   return displayFont; } } // p213 Kufi display headings
  internal static Font UiFont{ get{ if(uiFont==null)
     uiFont=Resources.Load<Font>("Fonts/OjolArabicUI-Bold")
         ?? Resources.Load<Font>("Fonts/NotoSansArabic-Bold")
         ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
   return uiFont; } }
  // Phase199 BIG LEAP 5: وصّلها brand system (orange/navy/cream)
  internal static readonly Color BrandOrange=new Color(.96f,.45f,.08f,1f);
  internal static readonly Color BrandOrangeSoft=new Color(1f,.62f,.22f,1f);
  internal static readonly Color BrandNavy=new Color(.05f,.09f,.19f,.92f);
  internal static readonly Color BrandNavySoft=new Color(.10f,.16f,.30f,.95f);
  internal static readonly Color BrandCream=new Color(1f,.96f,.88f,1f);
  internal static readonly Color BrandMuted=new Color(.78f,.84f,.94f,1f);
  internal static void AccentStrip(Transform parent,float h=5f,Color? col=null){
   var go=new GameObject("BrandAccent"); go.transform.SetParent(parent,false);
   var rt=go.AddComponent<RectTransform>();
   rt.anchorMin=new Vector2(0f,1f); rt.anchorMax=new Vector2(1f,1f);
   rt.pivot=new Vector2(.5f,1f); rt.anchoredPosition=new Vector2(0f,-2f);
   rt.sizeDelta=new Vector2(-18f,h);
   var img=go.AddComponent<Image>(); img.sprite=RoundedSprite;
   img.type=Image.Type.Sliced; img.color=col??BrandOrange;
   img.raycastTarget=false; }
  // p218 HUGE LEAP 24: shared AI-art identity helpers for every screen.
  static readonly System.Collections.Generic.Dictionary<string,Sprite> artCache=
    new System.Collections.Generic.Dictionary<string,Sprite>();
  internal static Sprite Art(string name){
   if(!artCache.TryGetValue(name,out var sp))
     artCache[name]=sp=Resources.Load<Sprite>("UIArt/"+name);
   return sp; }
  internal static GameObject ArtBanner(Transform parent,string name,Vector2 anchor,
      Vector2 pos,Vector2 size,float alpha=1f,float dim=.38f){
   if(name=="wasselha-logo") Flip(ref anchor,ref pos); // p232 logo mirrors with LTR, never over title/close
   var go=new GameObject("Art_"+name); go.transform.SetParent(parent,false);
   var rt=go.AddComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=anchor;
   rt.anchoredPosition=pos; rt.sizeDelta=size;
   var img=go.AddComponent<Image>(); img.sprite=Art(name);
   img.color=new Color(1f,1f,1f,alpha); img.preserveAspect=false;
   img.raycastTarget=false;
   if(dim>0f){ var d=new GameObject("ArtDim"); d.transform.SetParent(go.transform,false);
     var drt=d.AddComponent<RectTransform>(); drt.anchorMin=Vector2.zero;
     drt.anchorMax=Vector2.one; drt.offsetMin=drt.offsetMax=Vector2.zero;
     var dimg=d.AddComponent<Image>(); dimg.color=new Color(.03f,.05f,.12f,dim);
     dimg.raycastTarget=false; } // p218 title readability over AI art
   return go; }
  internal static GameObject ArtFull(Transform parent,string name,float alpha){
   var go=new GameObject("ArtFull_"+name); go.transform.SetParent(parent,false);
   var rt=go.AddComponent<RectTransform>(); rt.anchorMin=Vector2.zero;
   rt.anchorMax=Vector2.one; rt.offsetMin=rt.offsetMax=Vector2.zero;
   var img=go.AddComponent<Image>(); img.sprite=Art(name);
   img.color=new Color(1f,1f,1f,alpha); img.preserveAspect=false;
   img.raycastTarget=false; return go; }
  internal static void Heading(Text t){ if(t) t.font=DisplayFont; }
  // p234: resizing a label AFTER Btn/Txt left resizeTextMaxSize at the
  // creation cap (30*scale), so best-fit grew slot labels back to 42px
  // at 140% and they spilled over neighbours (phase233-mainmenu).
  // Always set font+cap together, scaled.
  internal static void SetLabelSize(Text t,int baseSize){
   if(!t) return;
   t.fontSize=Mathf.Max(10,Mathf.RoundToInt(baseSize*Accessibility.TextScale));
   t.resizeTextForBestFit=true; t.resizeTextMinSize=10;
   t.resizeTextMaxSize=t.fontSize; }
  // p236 HUD-leak root fix: full-screen panels get a nested canvas
  // with override sorting above the root HUD canvas (order 0), so the
  // minimap (frame SetAsLastSibling in Minimap.Start), the wanted/
  // fines pill (built late by PoliceSystem) and corner touch buttons
  // can never render over an open panel again (phase235-quests/
  // profile/challenge/garage). HUD.CanvasSize reads the ROOT canvas.
  internal static void PanelCanvas(GameObject go,int order=50){
   if(!go) return;
   var cv=go.GetComponent<Canvas>();
   if(cv==null) cv=go.AddComponent<Canvas>(); // Unity fake-null: ?? never fires
   cv.overrideSorting=true; cv.sortingOrder=order;
   if(!go.GetComponent<GraphicRaycaster>()) go.AddComponent<GraphicRaycaster>(); }
  internal static void PanelOutline(GameObject go,Color? col=null){
   if(!go||go.GetComponent<Outline>())return;
   var ol=go.AddComponent<Outline>();
   ol.effectColor=col??new Color(1f,.62f,.22f,.55f);
   ol.effectDistance=new Vector2(1.6f,-1.6f); }
  // p226 LTR flip: authored RTL (start=right); English mirrors anchor+pos x.
  internal static void Flip(ref Vector2 anchor,ref Vector2 pos){
   if(UI.Loc.English){ anchor.x=1f-anchor.x; pos.x=-pos.x; } }
  internal static Text Txt(Transform parent,string text,int size,Vector2 anchor,Vector2 pos,Color color){
   Flip(ref anchor,ref pos);
   var go=new GameObject("Text"); go.transform.SetParent(parent,false);
   var t=go.AddComponent<Text>(); t.text=ArabicShaper.Shape(text); t.fontSize=Mathf.Max(10,Mathf.RoundToInt(size*Accessibility.TextScale)); // p225 t.color=color;
   t.font=UiFont;
   t.alignment=TextAnchor.MiddleCenter; t.horizontalOverflow=HorizontalWrapMode.Wrap;
   t.verticalOverflow=VerticalWrapMode.Truncate; // p232 best-fit needs Truncate; it shrinks instead of hiding
   t.resizeTextForBestFit=true; t.resizeTextMinSize=10; // p232 140% text shrinks to its rect, never spills over neighbours
   t.resizeTextMaxSize=t.fontSize;
   var rt=go.GetComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=anchor; rt.anchoredPosition=pos; rt.sizeDelta=new Vector2(520,60);
   var sh=go.AddComponent<Shadow>(); sh.effectColor=new Color(.02f,.04f,.09f,0.55f); sh.effectDistance=new Vector2(1.4f,-1.4f);
   return t; }
  // Phase 14: procedural rounded-rect (9-slice) + circle sprites so every
  // panel/button is a soft translucent pill instead of a sharp rectangle.
  // White SDF textures, tinted per-Image; generated once, no art assets.
  static Sprite roundedSprite, circleSprite;
  internal static Sprite RoundedSprite{ get{ if(!roundedSprite)
     roundedSprite=MakeShapeSprite(64,18f); return roundedSprite; } }
  internal static Sprite CircleSprite{ get{ if(!circleSprite)
     circleSprite=MakeShapeSprite(96,48f); return circleSprite; } }
  static Sprite MakeShapeSprite(int size,float radius){
   var tex=new Texture2D(size,size,TextureFormat.RGBA32,false);
   float half=size/2f;
   for(int y=0;y<size;y++) for(int x=0;x<size;x++){
    // signed distance to the rounded rect (negative = inside)
    float qx=Mathf.Abs(x+0.5f-half)-(half-radius);
    float qy=Mathf.Abs(y+0.5f-half)-(half-radius);
    float d=Mathf.Sqrt(Mathf.Max(qx,0f)*Mathf.Max(qx,0f)+
                       Mathf.Max(qy,0f)*Mathf.Max(qy,0f))
            +Mathf.Min(Mathf.Max(qx,qy),0f)-radius;
    float a=Mathf.Clamp01(0.5f-d); // 1px anti-aliased edge
    tex.SetPixel(x,y,new Color(1f,1f,1f,a));
   }
   tex.Apply();
   float border=radius>=half?0f:radius;
   return Sprite.Create(tex,new Rect(0,0,size,size),new Vector2(.5f,.5f),
                        100f,0,SpriteMeshType.FullRect,
                        new Vector4(border,border,border,border)); }
  internal static Button Btn(Transform parent,string label,Vector2 anchor,Vector2 pos,Vector2 size,Color color){
   Flip(ref anchor,ref pos);
   var go=new GameObject("Btn_"+label); go.transform.SetParent(parent,false);
   var img=go.AddComponent<Image>(); img.color=color;
   img.sprite=RoundedSprite; img.type=Image.Type.Sliced;
   var rt=go.GetComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=anchor; rt.anchoredPosition=pos; rt.sizeDelta=size;
   var b=go.AddComponent<Button>(); b.targetGraphic=img;
   var cb=b.colors; cb.normalColor=Color.white;
   cb.highlightedColor=new Color(1.12f,1.10f,1.05f,1f);
   cb.pressedColor=new Color(.82f,.80f,.78f,1f);
   cb.disabledColor=new Color(.55f,.55f,.58f,.65f);
   cb.fadeDuration=.08f; b.colors=cb;
   PanelOutline(go,new Color(1f,.96f,.88f,.28f));
   var t=Txt(go.transform,label,30,new Vector2(.5f,.5f),Vector2.zero,Color.white);
   // label rect = button rect (was Txt's 520x60 overflow box, which stole
   // touches/camera-drags far outside the visible button) and never blocks
   t.rectTransform.sizeDelta=new Vector2(Mathf.Max(20f,size.x-14f),Mathf.Max(20f,size.y)); t.raycastTarget=false;
   t.horizontalOverflow=HorizontalWrapMode.Wrap; t.resizeTextForBestFit=true;
   t.resizeTextMinSize=10; t.resizeTextMaxSize=t.fontSize; // p232 button labels fit at 140%
   // p235: Overflow let a wrapped 2nd line spill over neighbours
   // (Steering/wheel over Controls+Tilt, Layout/normal over العربية
   // in phase234-settings). Truncate+best-fit shrinks to one line
   // inside the button; full-height rect keeps Arabic line-height in.
   t.verticalOverflow=VerticalWrapMode.Truncate;
   return b; }
  // Drawer menu button (phase 14): the five menu entries live in a drawer
  // under the minimap instead of a permanent wall down the left edge.
  // 196x48, icon slot on the right (RTL start), label right-aligned beside
  // it. Icons must be glyphs present in OjolArabicUI-Bold (verified:
  // ⚙ ☺ ✎ ◉ ▣); colour emoji render blank in that font.
  internal static Button MenuBtn(Transform parent,string icon,string label,Vector2 pos,Color color){
   var b=Btn(parent,"",new Vector2(.5f,1),pos,new Vector2(196,48),color);
   b.gameObject.name="MenuBtn_"+label;
   var blank=b.GetComponentInChildren<Text>();
   if(blank) blank.gameObject.SetActive(false);
   var ic=Txt(b.transform,icon,23,new Vector2(.5f,.5f),new Vector2(74,0),BrandOrangeSoft);
   ic.rectTransform.sizeDelta=new Vector2(36,38); ic.raycastTarget=false;
   var lb=Txt(b.transform,label,21,new Vector2(.5f,.5f),new Vector2(-16,0),Color.white);
   lb.rectTransform.sizeDelta=new Vector2(148,38); lb.raycastTarget=false;
   lb.alignment=UI.Loc.English?TextAnchor.MiddleLeft:TextAnchor.MiddleRight; // p226
   return b; }
  static Slider Bar(Transform parent,Vector2 anchor,Vector2 pos,Color fill){
   var go=new GameObject("Bar"); go.transform.SetParent(parent,false);
   var rt=go.AddComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=anchor; rt.anchoredPosition=pos; rt.sizeDelta=new Vector2(220,18);
   var bg=go.AddComponent<Image>(); bg.color=new Color(0,0,0,0.45f);
   var fillGo=new GameObject("Fill"); fillGo.transform.SetParent(go.transform,false);
   var fi=fillGo.AddComponent<Image>(); fi.color=fill;
   var frt=fillGo.GetComponent<RectTransform>(); frt.anchorMin=Vector2.zero; frt.anchorMax=Vector2.one; frt.offsetMin=frt.offsetMax=Vector2.zero;
   var s=go.AddComponent<Slider>(); s.minValue=0; s.maxValue=1; s.value=1; s.fillRect=frt; s.interactable=false;
   return s; }
  void BuildUI(MotorbikeController bike,JobSystem jobs,Transform player,PlayerController pc){
   if(!FindObjectOfType<EventSystem>()){ var es=new GameObject("EventSystem");
     es.AddComponent<EventsSystem>(); es.AddComponent<StandaloneInputModule>(); }
   var canvasGo=new GameObject("Canvas"); var canvas=canvasGo.AddComponent<Canvas>();
   canvas.renderMode=RenderMode.ScreenSpaceOverlay;
   var scaler=canvasGo.AddComponent<CanvasScaler>();
   scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
   scaler.referenceResolution=new Vector2(1280,720);
   scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
   scaler.matchWidthOrHeight=0.65f; // landscape phones: favour height so
   // corner-anchored controls keep their size on 19.5:9 screens
   canvasGo.AddComponent<GraphicRaycaster>();
   var root=canvasGo.transform;
   var hud=new GameObject("HUD").AddComponent<HUD>(); hud.bike=bike; hud.jobs=jobs; hud.player=pc;
   hud.moneyText=Txt(root,"",34,new Vector2(1,1),new Vector2(-180,-40),new Color(1f,.85f,.2f));
   hud.ratingText=Txt(root,"",26,new Vector2(1,1),new Vector2(-180,-85),Color.white);
   hud.clockText=Txt(root,"",26,new Vector2(0,1),new Vector2(180,-40),Color.white);
   hud.speedText=Txt(root,"",40,new Vector2(1,0),new Vector2(-345,530),Color.white);
   hud.camText=Txt(root,"",24,new Vector2(1,1),new Vector2(-170,-222),new Color(.8f,.9f,1f));
   hud.surgeText=Txt(root,"",27,new Vector2(.5f,1),new Vector2(0,-138),new Color(1f,.75f,.2f));
   hud.surgeText.gameObject.SetActive(false);
   hud.jobText=Txt(root,"",28,new Vector2(.5f,1),new Vector2(0,-45),new Color(.6f,1f,.7f));
   hud.fuelBar=Bar(root,new Vector2(0,1),new Vector2(150,-90),new Color(.95f,.55f,.1f));
   hud.staminaBar=Bar(root,new Vector2(0,1),new Vector2(150,-118),new Color(.3f,.85f,.4f));
   hud.bikeBar=Bar(root,new Vector2(0,1),new Vector2(150,-146),new Color(.4f,.6f,1f));
   var questText=Txt(root,"",20,new Vector2(.5f,1),new Vector2(0,-112),new Color(1f,.9f,.6f));
   hud.questText=questText; // HUD re-lays it inside the objective card
   var subs=new GameObject("SoundSubtitles").AddComponent<SoundSubtitles>(); subs.Build(root); // p225
   var toast=new GameObject("Toast").AddComponent<Toast>();
   var toastPanel=new GameObject("ToastPanel"); toastPanel.transform.SetParent(root,false);
   var tprt=toastPanel.AddComponent<RectTransform>();
   tprt.anchorMin=tprt.anchorMax=new Vector2(.5f,.74f); // below surge pill, no overlap tprt.sizeDelta=new Vector2(600,58);
   var tpimg=toastPanel.AddComponent<Image>();
   tpimg.sprite=RoundedSprite; tpimg.type=Image.Type.Sliced;
   tpimg.color=BrandNavy; PanelOutline(toastPanel); tpimg.raycastTarget=false;
   toast.label=Txt(toastPanel.transform,"",27,new Vector2(.5f,.5f),Vector2.zero,Color.white);
   toast.label.rectTransform.sizeDelta=new Vector2(576,50);
   toast.label.horizontalOverflow=HorizontalWrapMode.Wrap;
   toast.label.verticalOverflow=VerticalWrapMode.Truncate /*p235 best-fit shrinks, never spills*/;
   toast.label.raycastTarget=false;
   toast.label.gameObject.SetActive(false); toastPanel.SetActive(false);
   hud.toastPanel=toastPanel; hud.toastLabel=toast.label; // HUD syncs panel<->label
   // minimap frame + markers
   var mapGo=new GameObject("Minimap"); mapGo.transform.SetParent(root,false);
   var mrt=mapGo.AddComponent<RectTransform>();
   // phase 14: minimap top-left under the status card (was bottom-left,
   // buried under the joystick); 138px, marker range matches the frame
   Vector4 safeTop=HUD.SafeInsets();
   mrt.anchorMin=mrt.anchorMax=new Vector2(0,1);
   mrt.anchoredPosition=new Vector2(81+safeTop.x,-225-safeTop.w);
   mrt.sizeDelta=new Vector2(138,138);
   var mimg=mapGo.AddComponent<Image>();
   mimg.sprite=RoundedSprite; mimg.type=Image.Type.Sliced;
   mimg.color=new Color(.93f,.89f,.76f,.98f); mimg.raycastTarget=false;
   var arrow=Txt(mapGo.transform,"▲",26,new Vector2(.5f,.5f),Vector2.zero,Color.white);
   arrow.raycastTarget=false;
   var marker=Txt(mapGo.transform,"●",24,new Vector2(.5f,.5f),Vector2.zero,new Color(1f,.75f,.1f));
   marker.raycastTarget=false;
   var minimap=new GameObject("MinimapLogic").AddComponent<Minimap>();
   minimap.player=player; minimap.playerArrow=arrow.rectTransform;
   minimap.jobMarker=marker.rectTransform; minimap.mapPixels=138f;
   // p211 district entry banner (tracks the bike across district lines)
   var districtBanner=new GameObject("DistrictBannerLogic")
     .AddComponent<DistrictBanner>();
   districtBanner.player=bike.transform;
   // phone panel
   var phonePanel=new GameObject("PhonePanel"); phonePanel.transform.SetParent(root,false);
   var prt=phonePanel.AddComponent<RectTransform>(); prt.anchorMin=prt.anchorMax=new Vector2(.5f,.5f);
   prt.sizeDelta=new Vector2(560,520); prt.anchoredPosition=Vector2.zero;
   var ppimg=phonePanel.AddComponent<Image>();
   ppimg.sprite=RoundedSprite; ppimg.type=Image.Type.Sliced;
   ppimg.color=BrandNavy; PanelOutline(phonePanel); AccentStrip(phonePanel.transform,7f);
   Txt(phonePanel.transform,"☎ وصّلها — طلبات قريبة",34,new Vector2(.5f,1),new Vector2(0,-45),Color.white);
   var list=new GameObject("List"); list.transform.SetParent(phonePanel.transform,false);
   var lrt=list.AddComponent<RectTransform>(); lrt.anchorMin=new Vector2(0,0); lrt.anchorMax=new Vector2(1,1);
   lrt.offsetMin=new Vector2(20,70); lrt.offsetMax=new Vector2(-20,-90);
   var vlg=list.AddComponent<VerticalLayoutGroup>(); vlg.spacing=12; vlg.childForceExpandHeight=false;
   // offer prefab template (hidden)
   var offer=new GameObject("Offer"); offer.transform.SetParent(phonePanel.transform,false);
   offer.AddComponent<RectTransform>().sizeDelta=new Vector2(520,105);
   var ofimg=offer.AddComponent<Image>();
   ofimg.sprite=RoundedSprite; ofimg.type=Image.Type.Sliced;
   ofimg.color=BrandCream;
   Txt(offer.transform,"",24,new Vector2(.5f,.5f),new Vector2(0,18),Color.white);
   var acc=Btn(offer.transform,"اقبل ✓",new Vector2(.5f,0),new Vector2(-120,28),new Vector2(200,48),BrandOrange);
   var dec=Btn(offer.transform,"ارفض",new Vector2(.5f,0),new Vector2(120,28),new Vector2(200,48),BrandNavySoft);
   offer.SetActive(false);
   var phone=new GameObject("PhoneUI").AddComponent<PhoneUI>();
   phone.panel=phonePanel; phone.listRoot=list.transform; phone.offerPrefab=offer;
   phonePanel.SetActive(false);
   // phase 14: phone button top-right under the money pill, same width,
   // so the right edge reads money -> orders -> camera/horn/lights
   var phoneBtn=Btn(root,"☎ طلبات",new Vector2(1,1),
     new Vector2(-122-HUD.SafeInsets().z,-94-HUD.SafeInsets().w),
     new Vector2(220,52),new Color(.96f,.45f,.08f,.96f)); // ☎ is in the UI font, 📱 was not
   phoneBtn.gameObject.name="PhoneBtn";
   var phoneLbl=phoneBtn.GetComponentInChildren<Text>(); SetLabelSize(phoneLbl,25);
   phoneBtn.onClick.AddListener(()=>{ phone.Toggle(); if(AudioManager.I) AudioManager.I.Click(); });
   var closeBtn=Btn(phonePanel.transform,"اقفل ✕",new Vector2(.5f,0),new Vector2(0,35),new Vector2(200,52),BrandNavySoft);
   closeBtn.onClick.AddListener(()=>{ phone.Toggle(); if(AudioManager.I) AudioManager.I.Click(); });
   // phase 11 touch layout: big thumb buttons + joystick option,
   // riding/on-foot context groups, camera/horn/lights cluster
   TouchControls.BuildLayout(root,pc,bike);
   hud.BuildReview(root); // customer review card after each delivery
   // quest text refresher
   var qr=new GameObject("QuestRefresher").AddComponent<QuestTextRefresher>(); qr.label=questText;
   // Phase7: pause/settings menu + first-run tutorial (panels last = on top)
   var settings=new GameObject("SettingsMenu").AddComponent<SettingsMenu>();
   // Phase 14 menu drawer: one ☰ toggle beside the minimap opens a
   // drawer with the five entries (settings/profile/customize/photo/
   // save) instead of five permanent buttons walling off the left edge.
   // Drawer items close the drawer when tapped. Safe-area aware.
   Vector4 safe=HUD.SafeInsets();
   var drawer=new GameObject("MenuDrawer"); drawer.transform.SetParent(root,false);
   var drt=drawer.AddComponent<RectTransform>();
   drt.anchorMin=drt.anchorMax=new Vector2(0,1);
   drt.anchoredPosition=new Vector2(122+safe.x,-612-safe.w); // p263 +map
   drt.sizeDelta=new Vector2(220,616);
   var dimg=drawer.AddComponent<Image>();
   dimg.sprite=RoundedSprite; dimg.type=Image.Type.Sliced;
   dimg.color=BrandNavy; PanelOutline(drawer); AccentStrip(drawer.transform,6f);
   var drawerTitle=Txt(drawer.transform,"القائمة",20,new Vector2(.5f,1),
                       new Vector2(0,-24),BrandOrangeSoft);
   drawerTitle.rectTransform.sizeDelta=new Vector2(196,32);
   drawerTitle.raycastTarget=false;
   var menuBtns=new System.Collections.Generic.List<Button>();
   var menuToggle=Btn(root,"☰ القائمة",new Vector2(0,1),
     new Vector2(154+safe.x,-145-safe.w),new Vector2(80,46),
     new Color(.05f,.09f,.19f,.92f));
   menuToggle.gameObject.name="MenuToggleBtn";
   var mtLbl=menuToggle.GetComponentInChildren<Text>();
   SetLabelSize(mtLbl,15);
   menuToggle.onClick.AddListener(()=>{ drawer.SetActive(!drawer.activeSelf);
     if(drawer.activeSelf) drawer.transform.SetAsLastSibling();
     if(AudioManager.I) AudioManager.I.Click(); });
   drawer.SetActive(false);
   Color menuCol=BrandNavySoft;
   var pauseBtn=MenuBtn(drawer.transform,"⚙","إعدادات",new Vector2(0,-68),menuCol);
   menuBtns.Add(pauseBtn);
   pauseBtn.onClick.AddListener(()=>{ settings.Toggle(); if(AudioManager.I) AudioManager.I.Click(); });
   settings.Build(root);
   // Phase8: story/NPC dialogue, profile/achievements/leaderboard, paint/outfit, photo mode
   var story=new GameObject("StoryDialogue").AddComponent<StoryDialogue>(); story.Build(root,player);
   var profile=new GameObject("ProfilePanel").AddComponent<ProfilePanel>(); profile.Build(root);
   var progress=new GameObject("ProgressPanel").AddComponent<ProgressPanel>(); progress.Build(root); // p213
   var levelUp=new GameObject("LevelUpOverlay").AddComponent<LevelUpOverlay>(); levelUp.Build(root); // p213
   var cust=new GameObject("Customization").AddComponent<Customization>();
   var visualT=GameObject.Find("Visual")?.transform;
   cust.Build(root,visualT,visualT?visualT.Find("Rider"):null,GameObject.Find("FootBody")?.transform);
   var photo=new GameObject("PhotoMode").AddComponent<PhotoMode>(); photo.Build(root,pc,Camera.main);
   var profileBtn=MenuBtn(drawer.transform,"☺","بروفايل",new Vector2(0,-124),menuCol);
   menuBtns.Add(profileBtn);
   profileBtn.onClick.AddListener(()=>{ progress.Toggle(2); if(AudioManager.I) AudioManager.I.Click(); }); // p213 profile tab
   var custBtn=MenuBtn(drawer.transform,"✎","تخصيص",new Vector2(0,-180),menuCol);
   menuBtns.Add(custBtn);
   custBtn.onClick.AddListener(()=>{ cust.Toggle(); if(AudioManager.I) AudioManager.I.Click(); });
   var photoBtn=MenuBtn(drawer.transform,"◉","تصوير",new Vector2(0,-236),menuCol);
   menuBtns.Add(photoBtn);
   photoBtn.onClick.AddListener(()=>{ photo.Toggle(); if(AudioManager.I) AudioManager.I.Click(); });
   var saves=new GameObject("SaveSlotsPanel").AddComponent<SaveSlotsPanel>();
   saves.Build(root,canvasGo.GetComponent<CanvasScaler>());
   var saveBtn=MenuBtn(drawer.transform,"▣","حفظ",new Vector2(0,-292),menuCol);
   menuBtns.Add(saveBtn);
   var progressBtn=MenuBtn(drawer.transform,"★","تقدمي",new Vector2(0,-348),menuCol); // p213 quests board
   menuBtns.Add(progressBtn);
   progressBtn.onClick.AddListener(()=>{ progress.Toggle(0); if(AudioManager.I) AudioManager.I.Click(); });
   var challengePanel=new GameObject("ChallengePanel").AddComponent<ChallengePanel>();
   challengePanel.Build(root); // p228 challenge modes + results
   var challengeBtn=MenuBtn(drawer.transform,"⚡","تحديات",new Vector2(0,-404),menuCol);
   menuBtns.Add(challengeBtn);
   challengeBtn.onClick.AddListener(()=>{ challengePanel.Toggle(); if(AudioManager.I) AudioManager.I.Click(); });
   var garage=new GameObject("Garage").AddComponent<Garage>(); // p230 bike classes
   garage.Build(root,visualT,bike,pc);
   var garageBtn=MenuBtn(drawer.transform,"◉","جراج",new Vector2(0,-460),menuCol);
   menuBtns.Add(garageBtn);
   garageBtn.onClick.AddListener(()=>{ garage.Toggle(); if(AudioManager.I) AudioManager.I.Click(); });
   var homeEdit=new GameObject("HomeEdit").AddComponent<HomeEdit>(); // p231 home edit mode
   homeEdit.Build(root,pc);
   var homeBtn=MenuBtn(drawer.transform,"⌂","بيتي",new Vector2(0,-516),menuCol);
   menuBtns.Add(homeBtn);
   homeBtn.onClick.AddListener(()=>{ homeEdit.Toggle(); if(AudioManager.I) AudioManager.I.Click(); });
   var cityMap=new GameObject("CityMap").AddComponent<CityMap>(); // p263 full city map
   cityMap.player=pc; cityMap.Build(root);
   var mapBtn=MenuBtn(drawer.transform,"◎","خريطة المدينة",new Vector2(0,-572),menuCol);
   menuBtns.Add(mapBtn);
   mapBtn.onClick.AddListener(()=>{ cityMap.Open(); if(AudioManager.I) AudioManager.I.Click(); });
   foreach(var mb in menuBtns) mb.onClick.AddListener(()=>drawer.SetActive(false));
   saveBtn.onClick.AddListener(()=>{ saves.Toggle(); if(AudioManager.I) AudioManager.I.Click(); });
   var tutorial=new GameObject("Tutorial").AddComponent<Tutorial>();
   tutorial.Build(root); settings.tutorial=tutorial;
   // Phase 209 first-run leap: loading screen -> main menu (title/
   // play/settings/tutorial/save slots) on top of everything; Play
   // arms the tutorial + first-job guide.
   var mainMenu=new GameObject("MainMenu").AddComponent<MainMenu>();
   mainMenu.Build(root,settings,tutorial);
   // p236: every modal/full-screen panel sorts above the live HUD
   // (minimap, fines pill, corner buttons); toast + level-up above all.
   foreach(var pn in new[]{"ProgressPanel","ChallengePanel","GaragePanel",
       "ProfilePanel","PhonePanel","SettingsPanel","AccessPanel",
       "CustomizationPanel","HomeEditPanel","SaveSlotsPanel","StoryPanel",
       "CustomerReview","TutorialPanel","ChapterCard","PhotoBar","CityMapPanel",
       "LeaguePanel265","LeagueFinishPanel265"}) // p265
     { var pg=HUD.FindDeep(root,pn); PanelCanvas(pg,50);
       if(pg&&!pg.GetComponent<OjolEgypt.UI.ModalIsolation238>())
         pg.AddComponent<OjolEgypt.UI.ModalIsolation238>(); } // p238
   PanelCanvas(HUD.FindDeep(root,"SettingsBackdrop"),40);
   PanelCanvas(HUD.FindDeep(root,"TutorialPanel"),60);
   PanelCanvas(HUD.FindDeep(root,"LevelUpOverlay"),80);
   PanelCanvas(toastPanel,90);
  }

  static GameObject LoadModel(string name,Transform parent,Vector3 pos,Quaternion rot){
    if(string.IsNullOrEmpty(name)) return null;
    var prefab=Resources.Load<GameObject>("Models/"+name); if(prefab==null){ Debug.LogWarning("Model missing: "+name); return null; }
    var go=Object.Instantiate(prefab,parent); go.name=name; go.transform.localPosition=pos; go.transform.localRotation=rot; go.transform.localScale=Vector3.one*100f;
    foreach(var c in go.GetComponentsInChildren<Collider>()) Object.Destroy(c);
    return go;
  }
  // Armature characters import at metre scale (unlike vehicle FBX x100).
  static GameObject LoadCharacter(string name,Transform parent,Vector3 pos){
    var prefab=Resources.Load<GameObject>("Models/"+name);
    if(prefab==null){ Debug.LogWarning("Character missing: "+name); return null; }
    var go=Object.Instantiate(prefab,parent); go.name=name;
    go.transform.localPosition=pos; go.transform.localRotation=Quaternion.identity;
    go.transform.localScale=Vector3.one;
    foreach(var c in go.GetComponentsInChildren<Collider>()) Object.Destroy(c);
    foreach(var r in go.GetComponentsInChildren<Renderer>(true)){
      r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
      if(r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen=true; }
    return go;
  }
  static GameObject Part(GameObject parent,string name,PrimitiveType type,Vector3 pos,Vector3 scale,Color color){
    var go=GameObject.CreatePrimitive(type); go.name=name; go.transform.SetParent(parent.transform,false);
    go.transform.localPosition=pos; go.transform.localScale=scale;
    Destroy(go.GetComponent<Collider>());
    var m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard")); m.color=color;
    go.GetComponent<Renderer>().sharedMaterial=m; return go;
  }
 }
}
