using UnityEngine; using UnityEngine.UI; using UnityEngine.EventSystems; using OjolEgypt.City; using OjolEgypt.Systems; using OjolEgypt.UI; using OjolEgypt.Jobs; using OjolEgypt.Player; using OjolEgypt.Vehicle; using OjolEgypt.AI; using OjolEgypt.World;
namespace OjolEgypt.Core {
 // Builds a playable greybox scene at runtime: city, player+bike (primitives until
 // Blender models land), traffic, pedestrians, sun. Lets us test systems before art.
 public class Bootstrap : MonoBehaviour {
  void Awake(){
    var city=new GameObject("City"); var cityGen=city.AddComponent<CityGenerator>();
    var sunGo=new GameObject("Sun"); var sun=sunGo.AddComponent<Light>(); sun.type=LightType.Directional; sun.shadows=LightShadows.Soft;
    sun.color=new Color(1f,.94f,.84f); sun.intensity=0.98f; sun.shadowStrength=0.72f;
    // Phase 16: tighter bias = shadows hug walls/props (contact grounding);
    // DayCycle owns colour/intensity/shadowStrength per-frame, not the bias.
    sun.shadowBias=0.03f; sun.shadowNormalBias=0.45f;
    // Gradient sky (procedural skybox, tinted by DayCycle) + trilight ambient
    // (pale dusty blue / sand bounce / dusty ground) + warm horizon haze.
    // Initial values match DayCycle's noon so the first frame is already the
    // pale warm Egyptian midday, not a saturated royal-blue sky that then
    // snaps softer on DayCycle's first Update.
    var skyMat=new Material(Shader.Find("Skybox/Procedural"));
    skyMat.SetColor("_SkyTint",new Color(.58f,.68f,.80f));
    skyMat.SetColor("_GroundColor",new Color(.58f,.52f,.43f));
    skyMat.SetFloat("_Exposure",0.95f); skyMat.SetFloat("_AtmosphereThickness",0.95f);
    skyMat.SetFloat("_SunSize",0.04f); skyMat.SetFloat("_SunSizeConvergence",6f);
    RenderSettings.skybox=skyMat;
    RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
    RenderSettings.ambientSkyColor=new Color(.36f,.46f,.60f);
    RenderSettings.ambientEquatorColor=new Color(.62f,.54f,.43f);
    RenderSettings.ambientGroundColor=new Color(.42f,.35f,.27f);
    RenderSettings.ambientIntensity=0.9f;
    RenderSettings.fog=true; RenderSettings.fogMode=FogMode.Linear;
    RenderSettings.fogColor=new Color(.80f,.79f,.73f);
    RenderSettings.fogStartDistance=130f; RenderSettings.fogEndDistance=500f;
    BuildClouds();
    var dc=new GameObject("DayCycle").AddComponent<DayCycle>(); dc.sun=sun;
    // bike greybox
    var bikeGo=new GameObject("Bike"); bikeGo.transform.position=new Vector3(0,0.6f,0);
    var rb=bikeGo.AddComponent<Rigidbody>(); rb.mass=180f; rb.constraints=RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;
    var col=bikeGo.AddComponent<CapsuleCollider>(); col.radius=0.35f; col.height=1.9f; col.direction=2; col.center=new Vector3(0,0.1f,0); col.material=new PhysicsMaterial("BikeTyre"){dynamicFriction=0f,staticFriction=0f,frictionCombine=PhysicsMaterialCombine.Minimum}; // lateral grip coded in MotorbikeController; ground friction must not stall drive force
    var visual=new GameObject("Visual"); visual.transform.SetParent(bikeGo.transform,false);
    var bikeModel=LoadModel("DeliveryMotorbike",visual.transform,new Vector3(0,-0.3f,0),Quaternion.Euler(-90f,0,0));
    var riderModel=LoadModel("Rider",visual.transform,new Vector3(0,-0.3f,0),Quaternion.Euler(-90f,0,0));
    Part(visual,"Body",PrimitiveType.Cube,new Vector3(0,0.15f,0),new Vector3(0.42f,0.5f,1.7f),new Color(.85f,.15f,.15f));
    Part(visual,"Seat",PrimitiveType.Cube,new Vector3(0,0.48f,-0.35f),new Vector3(0.4f,0.16f,0.8f),Color.black);
    Part(visual,"DeliveryBox",PrimitiveType.Cube,new Vector3(0,0.75f,-0.95f),new Vector3(0.55f,0.55f,0.55f),new Color(.1f,.6f,.25f));
    var fw=Part(visual,"FrontWheel",PrimitiveType.Cylinder,new Vector3(0,-0.25f,0.85f),new Vector3(0.64f,0.09f,0.64f),Color.black);
    var rw=Part(visual,"RearWheel",PrimitiveType.Cylinder,new Vector3(0,-0.25f,-0.85f),new Vector3(0.64f,0.09f,0.64f),Color.black);
    fw.transform.rotation=rw.transform.rotation=Quaternion.Euler(0,0,90f);
    var primRider=Part(visual,"Rider",PrimitiveType.Capsule,new Vector3(0,0.95f,-0.15f),new Vector3(0.55f,0.75f,0.55f),new Color(.15f,.35f,.8f));
    var primHelmet=Part(visual,"Helmet",PrimitiveType.Sphere,new Vector3(0,1.62f,-0.05f),Vector3.one*0.42f,new Color(.95f,.8f,.1f));
    if(bikeModel!=null) foreach(Transform t in visual.transform) if(t.gameObject!=bikeModel&&t.gameObject!=riderModel) t.gameObject.SetActive(false);
    var bike=bikeGo.AddComponent<MotorbikeController>(); bike.visual=visual.transform; bike.frontWheel=fw.transform; bike.rearWheel=rw.transform;
    // player + camera
    var playerGo=new GameObject("Player"); var cc=playerGo.AddComponent<CharacterController>(); cc.enabled=false;
    var pc=playerGo.AddComponent<PlayerController>(); pc.bike=bike; pc.cc=cc;
    var footBody=new GameObject("FootBody"); footBody.transform.SetParent(playerGo.transform,false);
    Part(footBody,"Body",PrimitiveType.Capsule,new Vector3(0,0.95f,0),new Vector3(0.52f,0.8f,0.52f),new Color(.15f,.35f,.8f));
    Part(footBody,"Head",PrimitiveType.Sphere,new Vector3(0,1.78f,0),Vector3.one*0.4f,new Color(.85f,.65f,.5f));
    Part(footBody,"Cap",PrimitiveType.Cylinder,new Vector3(0,1.95f,0),new Vector3(0.44f,0.12f,0.44f),new Color(.95f,.8f,.1f));
    footBody.SetActive(false);
    var rig=new GameObject("CameraRig"); pc.cameraRig=rig.transform;
    var camGo=new GameObject("Main Camera"); camGo.tag="MainCamera"; camGo.transform.SetParent(rig.transform,false);
    camGo.transform.localPosition=new Vector3(0,1.2f,-7.5f); camGo.transform.localRotation=Quaternion.Euler(12f,0,0);
    var cam=camGo.AddComponent<Camera>(); cam.farClipPlane=600f; cam.clearFlags=CameraClearFlags.Skybox; cam.backgroundColor=new Color(.55f,.75f,.92f); camGo.AddComponent<AudioListener>();
    new GameObject("PerformanceManager").AddComponent<PerformanceManager>(); // after camera: its Awake reads Camera.main
    // jobs
    var jobs=new GameObject("JobSystem").AddComponent<JobSystem>(); jobs.player=playerGo.transform; // follows bike when riding, counts on-foot arrival too
    // traffic + pedestrians (phase 7C variety: pickup added, lanes cover the
    // whole grid incl. +312, spawns staggered so vehicles don't stack)
    // phase 18: first eight vehicles seed the spawn avenues (both
    // directions, 30-62m out) so the opening view is never an empty
    // boulevard; the rest spread over the grid and recycle in.
    (Vector3 pos,int dx,int dz)[] seedTraffic={
      (new Vector3(3.2f,0.7f,34f),0,1),(new Vector3(-3.2f,0.7f,52f),0,-1),
      (new Vector3(3.2f,0.7f,-46f),0,1),(new Vector3(-3.2f,0.7f,-30f),0,-1),
      (new Vector3(38f,0.7f,-3.2f),1,0),(new Vector3(58f,0.7f,3.2f),-1,0),
      (new Vector3(-42f,0.7f,-3.2f),1,0),(new Vector3(-62f,0.7f,3.2f),-1,0)};
    for(int i=0;i<(Application.isBatchMode?20:48);i++){
      var v=new GameObject("Traffic"+i); float lane=(i%9-4)*78f;
      float along=-290f+(i*53%580)+Random.Range(-12f,12f);
      v.transform.position=i<seedTraffic.Length?seedTraffic[i].pos
        :i%2==0?new Vector3(lane+3.2f,0.7f,along):new Vector3(along,0.7f,lane-3.2f);
      var kind=i%17==8?VehicleKind.Trailer:i%13==6?VehicleKind.Police:i%9==3?VehicleKind.Truck
        :i%5==0?VehicleKind.Microbus:i%7==0?VehicleKind.TukTuk:i%11==5?VehicleKind.Van
        :i%4==1?VehicleKind.Taxi:i%6==2?VehicleKind.Pickup:VehicleKind.Car;
      var tm=LoadModel(VehicleVariants.ModelName(kind),
        v.transform,new Vector3(0,-0.7f,0),Quaternion.Euler(-90f,0,0));
      if(tm==null) VehicleVariants.Build(v,kind); // primitive fallback
      else VehicleVariants.TintPaint(tm); // per-vehicle paint colour
      var vcol=v.AddComponent<BoxCollider>(); vcol.size=VehicleVariants.ColliderSize(kind);
      vcol.center=new Vector3(0,vcol.size.y/2f-0.7f,0); // root sits at y=0.7: keep box above ground
      var ai=v.AddComponent<TrafficAI>(); ai.kind=kind;
      if(i<seedTraffic.Length) ai.SeedHeading(seedTraffic[i].dx,seedTraffic[i].dz);
    }
    // phase 18: first twelve peds seed the spawn sidewalks
    Vector3[] seedPeds={
      new Vector3(8.5f,0.9f,18f),new Vector3(-8.5f,0.9f,27f),
      new Vector3(8.5f,0.9f,44f),new Vector3(-8.5f,0.9f,-20f),
      new Vector3(8.5f,0.9f,-34f),new Vector3(-8.5f,0.9f,-52f),
      new Vector3(20f,0.9f,8.5f),new Vector3(36f,0.9f,-8.5f),
      new Vector3(-24f,0.9f,-8.5f),new Vector3(-44f,0.9f,8.5f),
      new Vector3(58f,0.9f,8.5f),new Vector3(-64f,0.9f,-8.5f)};
    for(int i=0;i<(Application.isBatchMode?24:80);i++){
      var p=new GameObject("Ped"+i);
      // spawn on a sidewalk lane (road line +-8.5), not inside a building
      float road=(Random.Range(-4,5))*78f, side=Random.value<0.5f?-8.5f:8.5f;
      float along=Random.Range(-300f,300f);
      p.transform.position=i<seedPeds.Length?seedPeds[i]
        :i%2==0?new Vector3(road+side,0.9f,along):new Vector3(along,0.9f,road+side);
      float speed=PedestrianVariants.Build(p); // archetype clothing/skin/height
      p.AddComponent<CapsuleCollider>().height=1.7f;
      var ped=p.AddComponent<PedestrianAI>(); ped.playerBike=bikeGo.transform; ped.walkSpeed=speed;
    }
    string[] shops={"Shop_Koshary","Shop_Ahwa","Shop_Pharmacy"};
    for(int i=0;i<shops.Length;i++){ var sh=new GameObject(shops[i]); sh.transform.position=new Vector3(14f+i*16f,0,18f); sh.transform.rotation=Quaternion.identity; LoadModel(shops[i],sh.transform,Vector3.zero,Quaternion.Euler(-90f,0,0)); }
    new GameObject("GameManager").AddComponent<GameManager>();
    cityGen.player=bikeGo.transform;
    var audio=new GameObject("Audio").AddComponent<AudioManager>(); audio.bike=bike; audio.player=playerGo.transform;
    new GameObject("Quests").AddComponent<QuestSystem>();
    new GameObject("JobMarker").AddComponent<JobMarker>();
    jobs.OnCompleted+=j=>{ if(AudioManager.I) AudioManager.I.Cash(); if(Toast.I) Toast.I.Show($"خلصت الطلب! +{j.pay} ج.م ★"); };
    jobs.OnStageChanged+=j=>{ if(j.stage==JobStage.ToDropoff&&AudioManager.I) AudioManager.I.Pickup(); };
    float lastPing=-99f; // fresh-offer phone ding, at most every 25s and only while idle
    jobs.OnOffer+=j=>{ if(jobs.Active==null&&Time.time-lastPing>25f){ lastPing=Time.time;
      if(AudioManager.I) AudioManager.I.OfferPing(); } };
    var culler=new GameObject("Culler").AddComponent<ChunkCuller>(); culler.player=bikeGo.transform;
    // phase 18: culling follows the quality preset (was fixed 240/180,
    // so Medium paid High's chunk/actor cost)
    if(PerformanceManager.I){ culler.chunkDist=PerformanceManager.I.cullDistance;
      culler.actorDist=Mathf.Min(150f,PerformanceManager.I.cullDistance-35f); }
    culler.chunks=cityGen.chunks;
    foreach(var t in FindObjectsByType<TrafficAI>(FindObjectsSortMode.None)) culler.actors.Add(t.gameObject);
    foreach(var t in FindObjectsByType<PedestrianAI>(FindObjectsSortMode.None)) culler.actors.Add(t.gameObject);
    // Phase5: weather, police, achievements, walk-in interiors, rider anim, passenger
    var weather=new GameObject("Weather").AddComponent<WeatherSystem>(); weather.player=bikeGo.transform; weather.cam=cam;
    var police=new GameObject("Police").AddComponent<PoliceSystem>(); police.bike=bike; police.player=pc;
    var ach=new GameObject("Achievements").AddComponent<Achievements>(); ach.bike=bike;
    jobs.OnCompleted+=j=>ach.Check();
    var interiors=new GameObject("Interiors").AddComponent<Interiors>(); interiors.player=pc;
    var extra=new GameObject("ExtraInteriors").AddComponent<ExtraInteriors>(); extra.player=pc;
    var riderAnim=visual.AddComponent<RiderAnimator>(); riderAnim.bike=bike; riderAnim.player=pc; riderAnim.footBody=footBody;
    if(riderModel!=null) riderAnim.Init(riderModel.transform); else riderAnim.Init(primRider.transform,primHelmet.transform);
    visual.AddComponent<PassengerView>();
   // Phase9: rotating events/mini-games + visible bike/house upgrade tiers
   var events=new GameObject("Events").AddComponent<EventsSystem>(); events.player=playerGo.transform;
   var upgrades=new GameObject("UpgradeVisuals").AddComponent<UpgradeVisuals>(); upgrades.bikeVisual=visual.transform;
    BuildUI(bike,jobs,bikeGo.transform,pc);
  }

  // One combined mesh of flattened puffs = one transparent draw call,
  // drifted slowly by DayCycle. Seeded so the sky is stable between runs.
  static void BuildClouds(){
   var rng=new System.Random(777);
   var combines=new System.Collections.Generic.List<CombineInstance>();
   var puff=GameObject.CreatePrimitive(PrimitiveType.Sphere);
   var puffMesh=puff.GetComponent<MeshFilter>().sharedMesh;
   Object.DestroyImmediate(puff);
   for(int i=0;i<26;i++){
    float cx=(float)(rng.NextDouble()-0.5)*820f, cz=(float)(rng.NextDouble()-0.5)*820f;
    float cy=120f+(float)rng.NextDouble()*55f;
    int n=3+rng.Next(0,4);
    for(int j=0;j<n;j++){
     var m=Matrix4x4.TRS(
       new Vector3(cx+(float)(rng.NextDouble()-0.5)*46f,cy+(float)(rng.NextDouble()-0.5)*7f,
                   cz+(float)(rng.NextDouble()-0.5)*26f),
       Quaternion.Euler(0f,(float)rng.NextDouble()*180f,0f),
       new Vector3(34f+(float)rng.NextDouble()*38f,6.5f+(float)rng.NextDouble()*4f,
                   17f+(float)rng.NextDouble()*16f));
     combines.Add(new CombineInstance{mesh=puffMesh,transform=m});
    }
   }
   var go=new GameObject("Clouds");
   var mesh=new Mesh(); mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
   mesh.CombineMeshes(combines.ToArray(),true,true);
   go.AddComponent<MeshFilter>().sharedMesh=mesh;
   var r=go.AddComponent<MeshRenderer>();
   var mat=new Material(Shader.Find("Standard"));
   mat.SetFloat("_Mode",3f); // transparent
   mat.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
   mat.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
   mat.SetInt("_ZWrite",0); mat.DisableKeyword("_ALPHATEST_ON");
   mat.EnableKeyword("_ALPHABLEND_ON"); mat.renderQueue=3000;
   mat.color=new Color(1f,0.97f,0.92f,0.44f); // warm, wispy; DayCycle drives alpha
   r.sharedMaterial=mat;
   r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   r.receiveShadows=false;
  }
  static Font uiFont;
  internal static Font UiFont{ get{ if(uiFont==null)
     uiFont=Resources.Load<Font>("Fonts/OjolArabicUI-Bold")
         ?? Resources.Load<Font>("Fonts/NotoSansArabic-Bold")
         ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
   return uiFont; } }
  internal static Text Txt(Transform parent,string text,int size,Vector2 anchor,Vector2 pos,Color color){
   var go=new GameObject("Text"); go.transform.SetParent(parent,false);
   var t=go.AddComponent<Text>(); t.text=ArabicShaper.Shape(text); t.fontSize=size; t.color=color;
   t.font=UiFont;
   t.alignment=TextAnchor.MiddleCenter; t.horizontalOverflow=HorizontalWrapMode.Overflow;
   t.verticalOverflow=VerticalWrapMode.Overflow; // Arabic font line-height > label rect at font>=28: Truncate hid whole labels
   var rt=go.GetComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=anchor; rt.anchoredPosition=pos; rt.sizeDelta=new Vector2(520,60);
   var sh=go.AddComponent<Shadow>(); sh.effectColor=new Color(0,0,0,0.7f); sh.effectDistance=new Vector2(2,-2);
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
   var go=new GameObject("Btn_"+label); go.transform.SetParent(parent,false);
   var img=go.AddComponent<Image>(); img.color=color;
   img.sprite=RoundedSprite; img.type=Image.Type.Sliced;
   var rt=go.GetComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=anchor; rt.anchoredPosition=pos; rt.sizeDelta=size;
   var b=go.AddComponent<Button>(); b.targetGraphic=img;
   var t=Txt(go.transform,label,30,new Vector2(.5f,.5f),Vector2.zero,Color.white);
   // label rect = button rect (was Txt's 520x60 overflow box, which stole
   // touches/camera-drags far outside the visible button) and never blocks
   t.rectTransform.sizeDelta=size; t.raycastTarget=false;
   t.horizontalOverflow=HorizontalWrapMode.Wrap;
   t.verticalOverflow=VerticalWrapMode.Overflow; // Arabic line-height > rect: Truncate hid labels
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
   var ic=Txt(b.transform,icon,22,new Vector2(.5f,.5f),new Vector2(74,0),Color.white);
   ic.rectTransform.sizeDelta=new Vector2(36,38); ic.raycastTarget=false;
   var lb=Txt(b.transform,label,21,new Vector2(.5f,.5f),new Vector2(-16,0),Color.white);
   lb.rectTransform.sizeDelta=new Vector2(148,38); lb.raycastTarget=false;
   lb.alignment=TextAnchor.MiddleRight;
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
   var toast=new GameObject("Toast").AddComponent<Toast>();
   var toastPanel=new GameObject("ToastPanel"); toastPanel.transform.SetParent(root,false);
   var tprt=toastPanel.AddComponent<RectTransform>();
   tprt.anchorMin=tprt.anchorMax=new Vector2(.5f,.74f); // below surge pill, no overlap tprt.sizeDelta=new Vector2(600,58);
   var tpimg=toastPanel.AddComponent<Image>();
   tpimg.sprite=RoundedSprite; tpimg.type=Image.Type.Sliced;
   tpimg.color=new Color(.04f,.07f,.12f,.72f); tpimg.raycastTarget=false;
   toast.label=Txt(toastPanel.transform,"",27,new Vector2(.5f,.5f),Vector2.zero,Color.white);
   toast.label.rectTransform.sizeDelta=new Vector2(576,50);
   toast.label.horizontalOverflow=HorizontalWrapMode.Wrap;
   toast.label.verticalOverflow=VerticalWrapMode.Overflow;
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
   mimg.color=new Color(.08f,.12f,.1f,.62f); mimg.raycastTarget=false;
   var arrow=Txt(mapGo.transform,"▲",26,new Vector2(.5f,.5f),Vector2.zero,Color.white);
   arrow.raycastTarget=false;
   var marker=Txt(mapGo.transform,"●",24,new Vector2(.5f,.5f),Vector2.zero,new Color(1f,.75f,.1f));
   marker.raycastTarget=false;
   var minimap=new GameObject("MinimapLogic").AddComponent<Minimap>();
   minimap.player=player; minimap.playerArrow=arrow.rectTransform;
   minimap.jobMarker=marker.rectTransform; minimap.mapPixels=138f;
   // phone panel
   var phonePanel=new GameObject("PhonePanel"); phonePanel.transform.SetParent(root,false);
   var prt=phonePanel.AddComponent<RectTransform>(); prt.anchorMin=prt.anchorMax=new Vector2(.5f,.5f);
   prt.sizeDelta=new Vector2(560,520); prt.anchoredPosition=Vector2.zero;
   var ppimg=phonePanel.AddComponent<Image>();
   ppimg.sprite=RoundedSprite; ppimg.type=Image.Type.Sliced;
   ppimg.color=new Color(.07f,.09f,.14f,.95f);
   Txt(phonePanel.transform,"☎ وصّلها — طلبات قريبة",32,new Vector2(.5f,1),new Vector2(0,-45),Color.white);
   var list=new GameObject("List"); list.transform.SetParent(phonePanel.transform,false);
   var lrt=list.AddComponent<RectTransform>(); lrt.anchorMin=new Vector2(0,0); lrt.anchorMax=new Vector2(1,1);
   lrt.offsetMin=new Vector2(20,70); lrt.offsetMax=new Vector2(-20,-90);
   var vlg=list.AddComponent<VerticalLayoutGroup>(); vlg.spacing=12; vlg.childForceExpandHeight=false;
   // offer prefab template (hidden)
   var offer=new GameObject("Offer"); offer.transform.SetParent(phonePanel.transform,false);
   offer.AddComponent<RectTransform>().sizeDelta=new Vector2(520,105);
   var ofimg=offer.AddComponent<Image>();
   ofimg.sprite=RoundedSprite; ofimg.type=Image.Type.Sliced;
   ofimg.color=new Color(.15f,.2f,.3f,1f);
   Txt(offer.transform,"",24,new Vector2(.5f,.5f),new Vector2(0,18),Color.white);
   var acc=Btn(offer.transform,"اقبل ✓",new Vector2(.5f,0),new Vector2(-120,28),new Vector2(200,48),new Color(.15f,.65f,.3f));
   var dec=Btn(offer.transform,"ارفض",new Vector2(.5f,0),new Vector2(120,28),new Vector2(200,48),new Color(.6f,.2f,.2f));
   offer.SetActive(false);
   var phone=new GameObject("PhoneUI").AddComponent<PhoneUI>();
   phone.panel=phonePanel; phone.listRoot=list.transform; phone.offerPrefab=offer;
   phonePanel.SetActive(false);
   // phase 14: phone button top-right under the money pill, same width,
   // so the right edge reads money -> orders -> camera/horn/lights
   var phoneBtn=Btn(root,"☎ طلبات",new Vector2(1,1),
     new Vector2(-122-HUD.SafeInsets().z,-94-HUD.SafeInsets().w),
     new Vector2(220,52),new Color(.08f,.38f,.75f,.82f)); // ☎ is in the UI font, 📱 was not
   phoneBtn.gameObject.name="PhoneBtn";
   var phoneLbl=phoneBtn.GetComponentInChildren<Text>(); if(phoneLbl) phoneLbl.fontSize=25;
   phoneBtn.onClick.AddListener(()=>{ phone.Toggle(); if(AudioManager.I) AudioManager.I.Click(); });
   var closeBtn=Btn(phonePanel.transform,"اقفل ✕",new Vector2(.5f,0),new Vector2(0,35),new Vector2(200,52),new Color(.4f,.4f,.45f));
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
   drt.anchoredPosition=new Vector2(122+safe.x,-472-safe.w);
   drt.sizeDelta=new Vector2(220,336);
   var dimg=drawer.AddComponent<Image>();
   dimg.sprite=RoundedSprite; dimg.type=Image.Type.Sliced;
   dimg.color=new Color(.04f,.07f,.12f,.88f);
   var drawerTitle=Txt(drawer.transform,"القائمة",20,new Vector2(.5f,1),
                       new Vector2(0,-20),new Color(1f,.9f,.55f));
   drawerTitle.rectTransform.sizeDelta=new Vector2(196,32);
   drawerTitle.raycastTarget=false;
   var menuBtns=new System.Collections.Generic.List<Button>();
   var menuToggle=Btn(root,"☰ القائمة",new Vector2(0,1),
     new Vector2(154+safe.x,-145-safe.w),new Vector2(80,46),
     new Color(.10f,.14f,.22f,.58f));
   menuToggle.gameObject.name="MenuToggleBtn";
   var mtLbl=menuToggle.GetComponentInChildren<Text>();
   if(mtLbl) mtLbl.fontSize=15;
   menuToggle.onClick.AddListener(()=>{ drawer.SetActive(!drawer.activeSelf);
     if(drawer.activeSelf) drawer.transform.SetAsLastSibling();
     if(AudioManager.I) AudioManager.I.Click(); });
   drawer.SetActive(false);
   Color menuCol=new Color(.13f,.18f,.28f,.92f);
   var pauseBtn=MenuBtn(drawer.transform,"⚙","إعدادات",new Vector2(0,-68),menuCol);
   menuBtns.Add(pauseBtn);
   pauseBtn.onClick.AddListener(()=>{ settings.Toggle(); if(AudioManager.I) AudioManager.I.Click(); });
   settings.Build(root);
   // Phase8: story/NPC dialogue, profile/achievements/leaderboard, paint/outfit, photo mode
   var story=new GameObject("StoryDialogue").AddComponent<StoryDialogue>(); story.Build(root,player);
   var profile=new GameObject("ProfilePanel").AddComponent<ProfilePanel>(); profile.Build(root);
   var cust=new GameObject("Customization").AddComponent<Customization>();
   var visualT=GameObject.Find("Visual")?.transform;
   cust.Build(root,visualT,visualT?visualT.Find("Rider"):null,GameObject.Find("FootBody")?.transform);
   var photo=new GameObject("PhotoMode").AddComponent<PhotoMode>(); photo.Build(root,pc,Camera.main);
   var profileBtn=MenuBtn(drawer.transform,"☺","بروفايل",new Vector2(0,-124),menuCol);
   menuBtns.Add(profileBtn);
   profileBtn.onClick.AddListener(()=>{ profile.Toggle(); if(AudioManager.I) AudioManager.I.Click(); });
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
   foreach(var mb in menuBtns) mb.onClick.AddListener(()=>drawer.SetActive(false));
   saveBtn.onClick.AddListener(()=>{ saves.Toggle(); if(AudioManager.I) AudioManager.I.Click(); });
   var tutorial=new GameObject("Tutorial").AddComponent<Tutorial>();
   tutorial.Build(root); settings.tutorial=tutorial;
  }

  static GameObject LoadModel(string name,Transform parent,Vector3 pos,Quaternion rot){
    if(string.IsNullOrEmpty(name)) return null;
    var prefab=Resources.Load<GameObject>("Models/"+name); if(prefab==null){ Debug.LogWarning("Model missing: "+name); return null; }
    var go=Object.Instantiate(prefab,parent); go.name=name; go.transform.localPosition=pos; go.transform.localRotation=rot; go.transform.localScale=Vector3.one*100f;
    foreach(var c in go.GetComponentsInChildren<Collider>()) Object.Destroy(c);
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
