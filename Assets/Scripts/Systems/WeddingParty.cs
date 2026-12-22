using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using UnityEngine.InputSystem;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player;
using OjolEgypt.City; using OjolEgypt.UI;
namespace OjolEgypt.Systems {
 // p268 HUGE LEAP 74: STREET WEDDING by the villa. The south street in
 // front of the villa fence (z=156, x 244..304) is closed Egyptian
 // style: flower arch «فرح سعيد», red carpet, kosha stage with bride +
 // groom (ready models), DJ booth + speakers, flashing dance floor,
 // guest tables, string lights, catering table, photo corner with a
 // photographer whose flash pops. Playable systems on top:
 //  - ZAFFA ESCORT: 4 decorated ready-model cars drive the real lanes
 //    around the villa block (west avenue -> north street -> east
 //    street -> venue east barrier); escort them on the bike through
 //    8 glowing gates in order, generous timer, cash + XP + fireworks.
 //  - DJ RHYTHM: 4-lane beat panel (tap buttons or D/F/J/K), notes
 //    fall to the hit line, score/combo, guests dance harder.
 //  - FIREWORKS: multi-burst coloured particle show over the venue.
 //  - CATERING JOBS: trays / wedding cake / zaffa flowers, pickup
 //    marker -> cargo visual on the bike -> deliver to the arch.
 //  - PHOTO SPOT: pose corner, frame overlay + screenshot saved,
 //    cash + XP per photo.
 // Works whether the villa is owned or not. Cars/guests are ready
 // models only; convoy + parked cars stay on asphalt lanes, never on
 // the sidewalk. Roots sleep when far (LOD), decor is merged.
 [DefaultExecutionOrder(946)]
 public class WeddingParty : MonoBehaviour {
  public static WeddingParty I;
  public PlayerController player;
  public static readonly Vector3 Centre=new Vector3(273f,0f,156f);
  public static readonly Vector3 Arch=new Vector3(248f,0f,156f);
  public static readonly Vector3 PhotoSpot=new Vector3(256f,0f,161f);
  public const int GuestCount=16;
  public const int CarCount=4;
  public const int GateCount=8;
  public const int ZaffaReward=350;
  public bool PanelOpen=>panel&&panel.activeSelf;
  public bool DjPanelOpen=>djPanel&&djPanel.activeSelf;
  public bool ZaffaActive{get;private set;}
  public int GatesGot{get;private set;}
  public float ZaffaTimeLeft{get;private set;}
  public Vector3 NextGate=>GatesGot<GateCount?GatePts[GatesGot]:Arch;
  public Vector3 ConvoyHead=>cars.Count>0?cars[0].position:Vector3.zero;
  public bool DjActive{get;private set;}
  public int DjScore{get;private set;}
  public int DjCombo{get;private set;}
  public int DjHits{get;private set;}
  public int DjNotesSpawned{get;private set;}
  public bool FireworksActive=>fwBurstsLeft>0;
  public int FireworksBursts{get;private set;}
  public bool CateringActive=>cateringStage>0;
  public int CateringStage=>cateringStage;
  public string CateringName=>CateringNames[cateringIdx];
  public int CateringPay=>CateringPays[cateringIdx];
  public Vector3 CateringTarget=>cateringStage==1
    ?CateringPickups[cateringIdx]:Arch;
  public int Pieces{get;private set;}
  public int GuestsVisible{ get{ int n=0;
    foreach(var g in guests) if(g.go&&g.go.activeInHierarchy)n++;
    return n; } }
  static readonly string[] CateringNames=
    {"صواني الكيترنج","تورتة الفرح","ورد الزفة"};
  static readonly string[] CateringShops=
    {"مطبخ الحي الجديد","حلواني السعادة","محل ورد الياسمين"};
  static readonly int[] CateringPays={190,230,160};
  static readonly Vector3[] CateringPickups={
    new Vector3(237.2f,0f,117f),new Vector3(162f,0f,152.8f),
    new Vector3(237.2f,0f,195f)};
  // zaffa route on real lanes round the villa block (right-hand lanes,
  // corner points cut across the intersection asphalt only)
  static readonly Vector3[] Route={
    new Vector3(176f,0f,152.8f),new Vector3(231f,0f,152.8f),
    new Vector3(237.2f,0f,159f),new Vector3(237.2f,0f,224.8f),
    new Vector3(243f,0f,230.8f),new Vector3(302f,0f,230.8f),
    new Vector3(308.8f,0f,224.8f),new Vector3(308.8f,0f,165f),
    new Vector3(306.5f,0f,159.2f)};
  static readonly Vector3[] GatePts={
    new Vector3(224f,0f,152.8f),new Vector3(237.2f,0f,182f),
    new Vector3(237.2f,0f,212f),new Vector3(262f,0f,230.8f),
    new Vector3(294f,0f,230.8f),new Vector3(308.8f,0f,202f),
    new Vector3(308.8f,0f,172f),new Vector3(306.5f,0f,159.2f)};
  static float RouteLength{ get{ float s=0f;
    for(int i=1;i<Route.Length;i++)s+=Vector3.Distance(Route[i-1],Route[i]);
    return s; } }
  static void SampleRoute(float dist,out Vector3 pos,out Vector3 fwd){
   float d=Mathf.Clamp(dist,0f,RouteLength);
   for(int i=1;i<Route.Length;i++){
     float len=Vector3.Distance(Route[i-1],Route[i]);
     if(d>len){ d-=len; continue; }
     pos=Vector3.Lerp(Route[i-1],Route[i],len>0f?d/len:0f);
     fwd=(Route[i]-Route[i-1]).normalized; return; }
   pos=Route[Route.Length-1]; fwd=Vector3.left; }

  class Guest{ public GameObject go; public float ph; public bool dancer;
   public Vector3 home; public float yaw; }
  readonly List<Guest> guests=new List<Guest>();
  readonly List<Transform> cars=new List<Transform>();
  readonly List<Renderer> danceTiles=new List<Renderer>();
  readonly List<ParticleSystem> fireworks=new List<ParticleSystem>();
  GameObject root,guestRoot,convoyRoot,fxRoot,gateRing,cargoRoot;
  GameObject panel,djPanel,pill,photoFrame,flashGo;
  Text statsText,titleText,pillTitle,pillBody,djScoreText,djTitleText,photoCapText;
  Text cateringBtnText,zaffaBtnText;
  Transform brideT,groomT,photogT,djGuestT;
  float visT,panelT,pillT,convoyDist=42f,hornT,flashT,photoFrameT;
  float fwTimer,cateringTimeLeft,photoCooldown;
  int fwBurstsLeft,fwIdx,cateringStage,cateringIdx;
  bool visible;
  // DJ rhythm state
  class Note{ public GameObject go; public int lane; public float y;
   public bool done; }
  readonly List<Note> notes=new List<Note>();
  static readonly int[] DjPattern={0,1,2,3,2,1,0,2,1,3,2,0,1,2,3,1,
    0,2,3,2,1,0,2,1};
  float djSpawnT; int djSpawned,djMisses;
  static readonly Color Navy=new Color(.07f,.13f,.28f),
   Orange=new Color(.96f,.45f,.08f), Cream=new Color(.96f,.92f,.82f),
   White=new Color(.97f,.95f,.90f), Pink=new Color(.92f,.35f,.58f),
   PinkD=new Color(.72f,.18f,.40f), Red=new Color(.72f,.16f,.20f),
   Gold=new Color(.88f,.66f,.20f), Glow=new Color(1f,.82f,.45f),
   Teal=new Color(.05f,.45f,.46f), Hedge=new Color(.15f,.42f,.22f),
   Wood=new Color(.45f,.32f,.20f), WoodD=new Color(.33f,.22f,.14f),
   Steel=new Color(.55f,.58f,.62f), Dark=new Color(.13f,.13f,.16f),
   Purple=new Color(.48f,.25f,.72f), Sky=new Color(.35f,.65f,.95f);
  readonly Dictionary<Color,Material> mats=new Dictionary<Color,Material>();
  Material Mat(Color c,bool glow=false){
   var key=glow?new Color(c.r,c.g,c.b,0.5f):c;
   if(!mats.TryGetValue(key,out var m)){
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")
      ??Shader.Find("Standard"));
    m.color=c; if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",0.25f);
    if(glow){ m.EnableKeyword("_EMISSION");
      m.SetColor("_EmissionColor",c*1.6f); }
    mats[key]=m; } return m; }
  GameObject Prim(string n,PrimitiveType t,Vector3 p,Vector3 s,Color c,
      Transform parent,bool glow=false){
   var go=GameObject.CreatePrimitive(t); go.name=n;
   go.transform.SetParent(parent,false);
   go.transform.localPosition=p; go.transform.localScale=s;
   go.GetComponent<Renderer>().sharedMaterial=Mat(c,glow);
   var cc=go.GetComponent<Collider>(); if(cc)Destroy(cc);
   Pieces++; return go; }
  GameObject Box(string n,Vector3 p,Vector3 s,Color c,Transform parent,
      bool glow=false)=>Prim(n,PrimitiveType.Cube,p,s,c,parent,glow);
  GameObject Cyl(string n,Vector3 p,float d,float h,Color c,
      Transform parent,bool glow=false)=>
   Prim(n,PrimitiveType.Cylinder,p,new Vector3(d,h*0.5f,d),c,parent,glow);
  GameObject Sph(string n,Vector3 p,Vector3 s,Color c,Transform parent,
      bool glow=false)=>Prim(n,PrimitiveType.Sphere,p,s,c,parent,glow);
  void Beam(Transform parent,Vector3 a,Vector3 b,float thick,Color c){
   Vector3 mid=(a+b)*0.5f,dir=b-a; float len=dir.magnitude;
   var g=Box("WeddingBeam",mid,new Vector3(thick,thick,len),c,parent);
   if(len>0.01f)g.transform.localRotation=
     Quaternion.LookRotation(dir.normalized); }
  void Sign(Transform parent,string text,Vector3 p,float rotY,
      float h,float w)=>CityGenerator.SignText(parent,text,p,rotY,h,w);
  void Point(Vector3 at,string prompt,System.Action use){
   var go=new GameObject("WeddingInteract");
   go.transform.SetParent(transform,false); go.transform.position=at;
   var ip=go.AddComponent<InteractPoint>();
   ip.prompt=prompt; ip.onUse=use; ip.player=player;
   ip.needsOnFoot=true; }
  void Awake(){ I=this; }
  void Start(){ var rngState=Random.state;
   SaveSystem.EnsureLoaded();
   cateringIdx=SaveSystem.Data.wedCatering%CateringNames.Length;
   BuildVenue(); BuildGuests(); BuildConvoy(); BuildFireworks();
   BuildGateRing(); BuildUI();
   Point(Arch+new Vector3(0f,0f,5.5f),"الفرح 💒",Open);
   Point(new Vector3(287f,0f,150.8f),"شغّل الـDJ 🎧",()=>StartDj());
   Point(PhotoSpot,"اتصور في ركن الصور 📸",()=>TakePhoto());
   Point(new Vector3(259f,0f,150.5f),"طلبات كيترنج الفرح 🍽️",
     ()=>StartCatering());
   PlaceConvoy();
   if(root)root.SetActive(false);
   if(guestRoot)guestRoot.SetActive(false);
   if(convoyRoot)convoyRoot.SetActive(false);
   Random.state=rngState; }

  // ---- venue: closed street in front of the villa fence ----
  void FlowerStand(Transform t,Vector3 p,float s=1f){
   Cyl("WeddingStandPot",p+Vector3.up*0.45f*s,0.62f*s,0.9f*s,Gold,t);
   Sph("WeddingStandLeaves",p+Vector3.up*1.08f*s,
     new Vector3(0.95f,0.7f,0.95f)*s,Hedge,t);
   Sph("WeddingStandFlowers",p+Vector3.up*1.38f*s,
     new Vector3(0.78f,0.6f,0.78f)*s,Pink,t);
   Sph("WeddingStandFlowers2",p+new Vector3(0.3f,1.55f,0.2f)*s,
     Vector3.one*0.55f*s,White,t);
   Sph("WeddingStandFlowers3",p+new Vector3(-0.32f,1.5f,-0.15f)*s,
     Vector3.one*0.5f*s,Red,t); }
  void BuildVenue(){
   root=new GameObject("WeddingRoot");
   root.transform.SetParent(transform,false);
   root.transform.position=Centre;
   var t=root.transform;
   // red carpet down the closed street + gold edges
   Box("WeddingCarpet",new Vector3(-2f,0.06f,0f),
     new Vector3(52f,0.07f,4.4f),Red,t);
   foreach(float cz in new[]{-2.35f,2.35f})
     Box("WeddingCarpetEdge",new Vector3(-2f,0.07f,cz),
       new Vector3(52f,0.08f,0.3f),Gold,t);
   // entrance arch (west) with both faces signed, never mirrored:
   // west face reads rot90 like the villa gate, east face rot-90
   foreach(float az in new[]{-5.6f,5.6f}){
     Cyl("WeddingArchPillar",new Vector3(-25f,2.6f,az),0.85f,5.2f,
       Cream,t);
     Cyl("WeddingArchBand",new Vector3(-25f,4.4f,az),1.0f,0.5f,Pink,t);
     Cyl("WeddingArchBand2",new Vector3(-25f,1.1f,az),1.0f,0.5f,Gold,t);
     FlowerStand(t,new Vector3(-26.6f,0f,az),1.25f); }
   Box("WeddingArchTop",new Vector3(-25f,5.55f,0f),
     new Vector3(0.7f,1.15f,12.6f),PinkD,t);
   Box("WeddingArchTrim",new Vector3(-25f,6.22f,0f),
     new Vector3(0.8f,0.22f,12.9f),Gold,t,true);
   for(int i=0;i<11;i++)
     Sph("WeddingArchFlower",new Vector3(-25f,6.05f,-5.5f+i*1.1f),
       Vector3.one*0.52f,new[]{Pink,White,Red,Gold}[i%4],t);
   Sign(t,"فرح سعيد",new Vector3(-25.45f,5.55f,0f),90f,0.85f,9f);
   Sign(t,"ألف مبروك",new Vector3(-24.55f,5.55f,0f),-90f,0.85f,9f);
   // kosha stage (east end) + backdrop + sofa + flowers
   Box("WeddingStage",new Vector3(23f,0.32f,0f),
     new Vector3(11f,0.64f,12f),Cream,t);
   Box("WeddingStageTrim",new Vector3(17.6f,0.68f,0f),
     new Vector3(0.35f,0.18f,12f),Gold,t,true);
   for(int i=0;i<3;i++)
     Box("WeddingStageStep",new Vector3(16.9f-i*0.55f,0.14f+i*0.17f,0f),
       new Vector3(0.6f,0.28f+i*0.0f,3.4f),Cream,t);
   Box("WeddingBackdrop",new Vector3(28.2f,3.1f,0f),
     new Vector3(0.4f,6.2f,12.4f),PinkD,t);
   Box("WeddingBackdropTrim",new Vector3(28.2f,6.35f,0f),
     new Vector3(0.5f,0.3f,12.7f),Gold,t,true);
   Sign(t,"ألف مبروك",new Vector3(27.9f,5.3f,0f),90f,0.95f,10f);
   Sign(t,"ليلة العمر",new Vector3(27.9f,4.15f,0f),90f,0.55f,7f);
   for(int i=0;i<9;i++)
     Sph("WeddingBackdropFlower",new Vector3(27.85f,3.3f,-5.2f+i*1.3f),
       Vector3.one*0.55f,new[]{White,Pink,Gold}[i%3],t);
   Box("WeddingKoshaSofa",new Vector3(25.6f,1.05f,0f),
     new Vector3(1.5f,0.85f,4.6f),Purple,t);
   Box("WeddingKoshaBack",new Vector3(26.25f,1.75f,0f),
     new Vector3(0.45f,1.7f,4.6f),Purple,t);
   foreach(float kz in new[]{-2.1f,2.1f})
     Box("WeddingKoshaArm",new Vector3(25.6f,1.45f,kz),
       new Vector3(1.5f,0.9f,0.5f),Gold,t);
   FlowerStand(t,new Vector3(19.5f,0.64f,-4.8f),1.3f);
   FlowerStand(t,new Vector3(19.5f,0.64f,4.8f),1.3f);
   // DJ booth south of the dance floor: table, decks, speaker stacks
   Box("WeddingDjTable",new Vector3(14f,0.85f,-5.4f),
     new Vector3(3.2f,0.16f,1.2f),Navy,t);
   foreach(float px in new[]{12.7f,15.3f})
     Box("WeddingDjLeg",new Vector3(px,0.42f,-5.4f),
       new Vector3(0.2f,0.84f,1.0f),Dark,t);
   foreach(float px in new[]{13.2f,14.8f}){
     Cyl("WeddingDjDeck",new Vector3(px,1.0f,-5.4f),0.85f,0.12f,Dark,t);
     Cyl("WeddingDjLabel",new Vector3(px,1.08f,-5.4f),0.34f,0.05f,
       Orange,t); }
   Box("WeddingDjMixer",new Vector3(14f,1.02f,-5.4f),
     new Vector3(0.7f,0.14f,0.7f),Steel,t);
   Sign(t,"دي جي الفرح",new Vector3(14f,1.75f,-4.72f),180f,0.42f,3.4f);
   Box("WeddingDjSignBoard",new Vector3(14f,1.75f,-4.85f),
     new Vector3(3.6f,0.75f,0.16f),Purple,t);
   foreach(float px in new[]{11.2f,16.8f}){
     Box("WeddingSpeaker",new Vector3(px,1.15f,-5.4f),
       new Vector3(1.0f,2.3f,1.0f),Dark,t);
     foreach(float py in new[]{0.75f,1.6f}){
       var cone=Cyl("WeddingSpeakerCone",new Vector3(px,py,-4.82f),
         0.66f,0.14f,px<14f?Pink:Orange,t);
       cone.transform.localRotation=Quaternion.Euler(90f,0f,0f); } }
   // flashing dance floor (animated tiles excluded from the merge)
   for(int ix=0;ix<6;ix++) for(int iz=0;iz<3;iz++){
     var tile=Box("WeddingDanceTile",
       new Vector3(3.2f+ix*1.95f,0.09f,-1.95f+iz*1.95f),
       new Vector3(1.85f,0.07f,1.85f),Navy,t);
     var m=new Material(Shader.Find("Universal Render Pipeline/Lit")
       ??Shader.Find("Standard"));
     m.color=(ix+iz)%2==0?PinkD:Navy;
     m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",m.color*0.7f);
     tile.GetComponent<Renderer>().sharedMaterial=m;
     danceTiles.Add(tile.GetComponent<Renderer>()); }
   // guest tables both sides: cloth, plates, centrepiece, chairs
   foreach(float tx in new[]{-18f,-10f,-2f})
     foreach(float tz in new[]{-5.1f,5.1f}){
       Cyl("WeddingTable",new Vector3(tx,0.78f,tz),2.3f,0.14f,White,t);
       Cyl("WeddingTableCloth",new Vector3(tx,0.42f,tz),2.05f,0.72f,
         Pink,t);
       Cyl("WeddingTableBase",new Vector3(tx,0.12f,tz),1.1f,0.24f,
         Gold,t);
       for(int i=0;i<4;i++){
         float a=i*Mathf.PI*0.5f+0.4f;
         Cyl("WeddingPlate",
           new Vector3(tx+Mathf.Cos(a)*0.78f,0.89f,tz+Mathf.Sin(a)*0.78f),
           0.42f,0.05f,i%2==0?Gold:Teal,t);
         Vector3 cp=new Vector3(tx+Mathf.Cos(a)*1.65f,0f,
           tz+Mathf.Sin(a)*1.65f);
         Box("WeddingChair",cp+Vector3.up*0.48f,
           new Vector3(0.62f,0.1f,0.62f),Cream,t);
         var back=Box("WeddingChairBack",
           cp+new Vector3(Mathf.Cos(a)*0.3f,0.95f,Mathf.Sin(a)*0.3f),
           new Vector3(0.62f,0.95f,0.1f),Gold,t);
         back.transform.localRotation=Quaternion.Euler(0f,
           -a*Mathf.Rad2Deg+90f,0f); }
       Sph("WeddingCentrepiece",new Vector3(tx,1.25f,tz),
         Vector3.one*0.62f,Red,t);
       Cyl("WeddingVase",new Vector3(tx,0.98f,tz),0.3f,0.35f,Gold,t); }
   // catering table: trays, 3-tier cake, juice dispensers
   Box("WeddingCateringTable",new Vector3(-14f,0.8f,-5.6f),
     new Vector3(5.2f,0.14f,1.5f),White,t);
   foreach(float px in new[]{-16.2f,-11.8f})
     Box("WeddingCateringLeg",new Vector3(px,0.4f,-5.6f),
       new Vector3(0.2f,0.8f,1.2f),Steel,t);
   for(int i=0;i<3;i++){
     Cyl("WeddingTray",new Vector3(-15.8f+i*1.5f,0.95f,-5.6f),
       1.15f,0.1f,Steel,t);
     Sph("WeddingTrayFood",new Vector3(-15.8f+i*1.5f,1.12f,-5.6f),
       new Vector3(0.95f,0.42f,0.95f),
       new[]{Orange,Red,Gold}[i],t); }
   Cyl("WeddingCake1",new Vector3(-11.2f,1.05f,-5.6f),1.15f,0.42f,White,t);
   Cyl("WeddingCake2",new Vector3(-11.2f,1.42f,-5.6f),0.85f,0.36f,Pink,t);
   Cyl("WeddingCake3",new Vector3(-11.2f,1.74f,-5.6f),0.55f,0.32f,White,t);
   Sph("WeddingCakeTop",new Vector3(-11.2f,2.02f,-5.6f),
     Vector3.one*0.3f,Red,t);
   Sign(t,"كيترنج الفرح",new Vector3(-14f,2.15f,-4.78f),180f,0.45f,4.2f);
   Box("WeddingCateringBoard",new Vector3(-14f,2.15f,-4.92f),
     new Vector3(4.6f,0.8f,0.16f),Teal,t);
   // photo corner: flower frame + sign (north side, by the arch)
   foreach(float px in new[]{-19.2f,-15.8f}){
     Cyl("WeddingPhotoPost",new Vector3(px,1.5f,5.6f),0.22f,3.0f,Gold,t);
     FlowerStand(t,new Vector3(px,0f,6.3f),0.95f); }
   Box("WeddingPhotoTop",new Vector3(-17.5f,3.05f,5.6f),
     new Vector3(3.9f,0.28f,0.28f),Gold,t);
   for(int i=0;i<5;i++)
     Sph("WeddingPhotoFlower",new Vector3(-19f+i*0.78f,3.3f,5.6f),
       Vector3.one*0.42f,new[]{Pink,White,Red}[i%3],t);
   Sign(t,"ركن الصور",new Vector3(-17.5f,3.62f,5.6f),0f,0.5f,3.6f);
   Box("WeddingPhotoBoard",new Vector3(-17.5f,3.62f,5.78f),
     new Vector3(3.8f,0.8f,0.16f),Purple,t);
   // string lights + pennants across the street
   Color[] bulbCols={Glow,Pink,Sky,Orange,Teal};
   for(int row=0;row<6;row++){
     float x=-21f+row*7.6f;
     foreach(float pz in new[]{-6.6f,6.6f})
       Cyl("WeddingLightPole",new Vector3(x,3.1f,pz),0.16f,6.2f,Dark,t);
     Vector3 a=new Vector3(x,6.1f,-6.6f),b=new Vector3(x,6.1f,6.6f);
     Vector3 prev=a;
     for(int i=1;i<=8;i++){
       float tt=i/8f; Vector3 p=Vector3.Lerp(a,b,tt);
       p.y-=Mathf.Sin(tt*Mathf.PI)*0.85f;
       Beam(t,prev,p,0.045f,Dark); prev=p; }
     for(int i=0;i<11;i++){
       float tt=(i+0.5f)/11f; Vector3 p=Vector3.Lerp(a,b,tt);
       p.y-=Mathf.Sin(tt*Mathf.PI)*0.85f+0.28f;
       Sph("WeddingBulb",p,Vector3.one*0.3f,bulbCols[(i+row)%5],t); } }
   // flower stands lining the carpet
   for(int i=0;i<7;i++) foreach(float fz in new[]{-3.4f,3.4f})
     FlowerStand(t,new Vector3(-21f+i*6.4f,0f,fz),0.9f);
   // street-closure barriers + cones at both ends (on the asphalt)
   foreach(float bx in new[]{-29.5f,31.5f}){
     for(int i=0;i<4;i++){
       var bar=Box("WeddingBarrier",new Vector3(bx,0.75f,-4.8f+i*3.2f),
         new Vector3(0.28f,0.5f,3.0f),i%2==0?Red:White,t);
       foreach(float lz in new[]{-1.2f,1.2f})
         Box("WeddingBarrierLeg",
           new Vector3(bx,0.3f,-4.8f+i*3.2f+lz),
           new Vector3(0.7f,0.6f,0.18f),Dark,t); }
     for(int i=0;i<5;i++){
       Cyl("WeddingCone",new Vector3(bx+(bx<0?-1.6f:1.6f),0.42f,
         -5.6f+i*2.8f),0.55f,0.85f,Orange,t);
       Cyl("WeddingConeBand",new Vector3(bx+(bx<0?-1.6f:1.6f),0.55f,
         -5.6f+i*2.8f),0.42f,0.2f,White,t); } }
   Sign(t,"الشارع مقفول للفرح",new Vector3(-29.7f,1.9f,0f),90f,0.5f,6f);
   Box("WeddingClosureBoard",new Vector3(-29.45f,1.9f,0f),
     new Vector3(0.18f,0.95f,6.4f),Navy,t);
   StaticCombiner.Combine(t,"WeddingMerged",
     tr=>tr.name=="SignText"||tr.name=="WeddingDanceTile"); }
  // ---- people: ready models only ----
  Guest MakeGuest(string model,Vector3 localPos,float yaw,bool female,
      bool dancer){
   var go=new GameObject("WeddingGuest_"+model);
   go.transform.SetParent(guestRoot.transform,false);
   go.transform.localPosition=localPos;
   go.transform.localRotation=Quaternion.Euler(0f,yaw,0f);
   var visual=new GameObject("Visual");
   visual.transform.SetParent(go.transform,false);
   visual.transform.localPosition=new Vector3(0f,0.74f/0.81f,0f);
   OjolEgypt.AI.PedestrianVariants.TryModelPed(visual,model,0.81f,
     female,female?1.68f:1.78f);
   var g=new Guest{go=go,home=localPos,yaw=yaw,dancer=dancer,
     ph=guests.Count*1.31f};
   guests.Add(g); return g; }
  void BuildGuests(){
   guestRoot=new GameObject("WeddingGuests");
   guestRoot.transform.SetParent(transform,false);
   guestRoot.transform.position=Centre;
   string[] models={"PedWoman","PedHijab","PedCasual","PedGalabeya",
     "PedAbaya","PedBusiness","PedHoodie","PedHijabGirl","PedWoman",
     "PedCasual","PedGalabeya","PedHijab","PedBusiness","PedAbaya",
     "PedHoodie","PedWoman"};
   // 8 dancers on/around the dance floor, 8 by the tables + carpet
   Vector3[] spots={
     new Vector3(5f,0f,-1.2f),new Vector3(7f,0f,1.4f),
     new Vector3(9f,0f,-1.6f),new Vector3(11f,0f,1.2f),
     new Vector3(6f,0f,2.9f),new Vector3(10f,0f,-3.1f),
     new Vector3(13f,0f,0.4f),new Vector3(3.4f,0f,0.8f),
     new Vector3(-17f,0f,-3.6f),new Vector3(-9f,0f,3.7f),
     new Vector3(-1f,0f,-3.7f),new Vector3(-19.5f,0f,3.4f),
     new Vector3(-12f,0f,3.6f),new Vector3(-5f,0f,-3.5f),
     new Vector3(0.5f,0f,3.8f),new Vector3(-15f,0f,1.8f)};
   for(int i=0;i<GuestCount;i++){
     bool female=i==0||i==1||i==4||i==7||i==8||i==11||i==13||i==15;
     MakeGuest(models[i],spots[i],i*53f%360f,female,i<8); }
   // bride + groom on the kosha, facing the guests (west)
   var bride=MakeGuest("PedWoman",new Vector3(23.2f,0.64f,-1.15f),
     -90f,true,false);
   brideT=bride.go.transform;
   Cyl("WeddingBrideDress",new Vector3(0f,0.42f,0f),1.0f,0.85f,White,
     brideT);
   Cyl("WeddingBrideDress2",new Vector3(0f,0.92f,0f),0.64f,0.55f,White,
     brideT);
   Box("WeddingBrideVeil",new Vector3(0f,1.42f,-0.3f),
     new Vector3(0.58f,1.15f,0.07f),White,brideT);
   Sph("WeddingBouquet",new Vector3(0f,1.02f,0.42f),
     Vector3.one*0.42f,Pink,brideT);
   Sph("WeddingBouquet2",new Vector3(0.14f,1.14f,0.44f),
     Vector3.one*0.3f,Red,brideT);
   var groom=MakeGuest("PedBusiness",new Vector3(23.2f,0.64f,1.15f),
     -90f,false,false);
   groomT=groom.go.transform;
   Box("WeddingGroomBowtie",new Vector3(0f,1.4f,0.26f),
     new Vector3(0.3f,0.14f,0.1f),Red,groomT);
   Sph("WeddingGroomFlower",new Vector3(0.2f,1.28f,0.27f),
     Vector3.one*0.2f,White,groomT);
   // DJ behind the booth + photographer at the photo corner
   var dj=MakeGuest("PedHoodie",new Vector3(14f,0f,-6.55f),0f,false,true);
   djGuestT=dj.go.transform;
   Cyl("WeddingDjPhones",new Vector3(0f,1.66f,0f),0.52f,0.16f,Dark,djGuestT);
   var ph=MakeGuest("PedCasual",new Vector3(-17.5f,0f,1.6f),0f,false,
     false);
   photogT=ph.go.transform;
   Box("WeddingCamera",new Vector3(0f,1.42f,0.38f),
     new Vector3(0.42f,0.3f,0.34f),Dark,photogT);
   Cyl("WeddingCameraLens",new Vector3(0f,1.42f,0.62f),0.2f,0.18f,
     Steel,photogT).transform.localRotation=Quaternion.Euler(90f,0f,0f);
   flashGo=Sph("WeddingGlowFlash",new Vector3(0f,1.72f,0.45f),
     Vector3.one*0.3f,Glow,photogT,true);
   flashGo.SetActive(false); }
  // ---- zaffa convoy: decorated ready-model cars ----
  void BuildConvoy(){
   convoyRoot=new GameObject("WeddingConvoy");
   convoyRoot.transform.SetParent(transform,false);
   string[] models={"CarSedan","CarSUV","CarHatch","CarSedan"};
   for(int i=0;i<CarCount;i++){
     var car=new GameObject("WeddingCar"+i);
     car.transform.SetParent(convoyRoot.transform,false);
     cars.Add(car.transform);
     var prefab=Resources.Load<GameObject>("Models/"+models[i]);
     if(prefab){
       var go=Object.Instantiate(prefab,car.transform);
       go.name=models[i];
       go.transform.localPosition=new Vector3(0f,-0.7f,0f);
       go.transform.localRotation=Quaternion.Euler(-90f,0f,0f);
       go.transform.localScale=Vector3.one*100f;
       foreach(var c in go.GetComponentsInChildren<Collider>())
         DestroyImmediate(c);
       foreach(var rd in go.GetComponentsInChildren<Renderer>(true))
         rd.shadowCastingMode=
           UnityEngine.Rendering.ShadowCastingMode.Off;
       OjolEgypt.AI.VehicleVariants.TintPaint(go); }
     var ct=car.transform;
     Color[] fl={Pink,White,Red};
     for(int f=0;f<7;f++)
       Sph("WeddingCarFlower",new Vector3(-0.72f+f*0.24f,0.62f,1.74f),
         Vector3.one*0.24f,fl[f%3],ct);
     for(int f=0;f<5;f++)
       Sph("WeddingCarFlower2",new Vector3(-0.48f+f*0.24f,1.06f,0.55f),
         Vector3.one*0.21f,fl[(f+1)%3],ct);
     var bowL=Box("WeddingCarBow",new Vector3(-0.34f,1.26f,-0.15f),
       new Vector3(0.48f,0.1f,0.28f),Pink,ct,true);
     bowL.transform.localRotation=Quaternion.Euler(0f,28f,0f);
     var bowR=Box("WeddingCarBow2",new Vector3(0.34f,1.26f,-0.15f),
       new Vector3(0.48f,0.1f,0.28f),Pink,ct,true);
     bowR.transform.localRotation=Quaternion.Euler(0f,-28f,0f);
     Beam(ct,new Vector3(0f,0.8f,2.08f),new Vector3(-0.78f,0.56f,1.15f),
       0.09f,White);
     Beam(ct,new Vector3(0f,0.8f,2.08f),new Vector3(0.78f,0.56f,1.15f),
       0.09f,White);
     if(i==0){ // bride car gets the big heart of flowers on the roof
       for(int f=0;f<8;f++){
         float a=f*Mathf.PI/4f;
         Sph("WeddingCarHeart",
           new Vector3(Mathf.Cos(a)*0.42f,1.34f,-0.15f+Mathf.Sin(a)*0.42f),
           Vector3.one*0.26f,f%2==0?Red:Pink,ct); } } } }
  void PlaceConvoy(){
   for(int i=0;i<cars.Count;i++){
     SampleRoute(convoyDist-i*9.5f,out Vector3 p,out Vector3 fwd);
     cars[i].position=p+Vector3.up*0.7f;
     if(fwd.sqrMagnitude>0.01f)
       cars[i].rotation=Quaternion.LookRotation(fwd); } }
  void BuildGateRing(){
   gateRing=new GameObject("WeddingGateRing");
   gateRing.transform.localScale=new Vector3(3.6f,1f,3.6f);
   gateRing.AddComponent<MeshFilter>().sharedMesh=
     OjolEgypt.Jobs.JobMarker.AnnulusMesh();
   var rr=gateRing.AddComponent<MeshRenderer>();
   rr.sharedMaterial=Mat(Gold,true);
   rr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   rr.receiveShadows=false;
   // floating beacon pillar so the gate reads from far away
   var beam=Cyl("WeddingGateBeam",new Vector3(0f,4.5f,0f),0.5f,9f,
     Gold,gateRing.transform,true);
   beam.transform.localScale=new Vector3(0.05f,4.5f,0.05f);
   gateRing.SetActive(false); }
  // ---- fireworks: coloured particle bursts over the venue ----
  void BuildFireworks(){
   fxRoot=new GameObject("WeddingFireworks");
   fxRoot.transform.SetParent(transform,false);
   fxRoot.transform.position=Centre;
   Color[] cols={Pink,Gold,Sky,new Color(.45f,.95f,.55f),Purple,Orange};
   var sh=Shader.Find("Universal Render Pipeline/Particles/Unlit")
     ??Shader.Find("Particles/Standard Unlit")
     ??Shader.Find("Universal Render Pipeline/Unlit")
     ??Shader.Find("Standard");
   for(int i=0;i<6;i++){
     var go=new GameObject("WeddingFirework"+i);
     go.transform.SetParent(fxRoot.transform,false);
     go.transform.localPosition=new Vector3(-18f+i*7.6f,19f+(i%3)*3.2f,
       (i%2==0?-3f:3f));
     var ps=go.AddComponent<ParticleSystem>();
     var main=ps.main;
     main.duration=0.2f; main.loop=false; main.playOnAwake=false;
     main.startLifetime=new ParticleSystem.MinMaxCurve(1.3f,2.1f);
     main.startSpeed=new ParticleSystem.MinMaxCurve(11f,19f);
     main.startSize=new ParticleSystem.MinMaxCurve(0.4f,0.75f);
     main.startColor=cols[i]*1.7f; // HDR-bright: reads as a burst, not dots
     main.gravityModifier=0.34f;
     main.simulationSpace=ParticleSystemSimulationSpace.World;
     main.maxParticles=340;
     var em=ps.emission; em.enabled=false;
     var shape=ps.shape; shape.shapeType=ParticleSystemShapeType.Sphere;
     shape.radius=0.35f;
     var col=ps.colorOverLifetime; col.enabled=true;
     var grad=new Gradient();
     grad.SetKeys(
       new[]{new GradientColorKey(Color.white,0f),
             new GradientColorKey(cols[i],0.35f),
             new GradientColorKey(cols[i],1f)},
       new[]{new GradientAlphaKey(1f,0f),new GradientAlphaKey(1f,0.6f),
             new GradientAlphaKey(0f,1f)});
     col.color=new ParticleSystem.MinMaxGradient(grad);
     var rend=go.GetComponent<ParticleSystemRenderer>();
     var m=new Material(sh); m.color=cols[i]*1.35f;
     if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",cols[i]*1.35f);
     // round soft dots, not squares (p203 weather alpha-blend recipe)
     m.mainTexture=SoftDotTex();
     if(m.HasProperty("_BaseMap"))m.SetTexture("_BaseMap",SoftDotTex());
     if(m.HasProperty("_Surface"))m.SetFloat("_Surface",1f);
     if(m.HasProperty("_Blend"))m.SetFloat("_Blend",1f); // additive
     m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
     m.EnableKeyword("_ALPHABLEND_ON");
     if(m.HasProperty("_SrcBlend")){ m.SetFloat("_SrcBlend",
       (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
       m.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha); }
     if(m.HasProperty("_DstBlend")){ m.SetFloat("_DstBlend",
       (float)UnityEngine.Rendering.BlendMode.One);
       m.SetInt("_DstBlend",
         (int)UnityEngine.Rendering.BlendMode.One); }
     if(m.HasProperty("_ZWrite")){ m.SetFloat("_ZWrite",0f);
       m.SetInt("_ZWrite",0); }
     m.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent;
     rend.sharedMaterial=m;
     rend.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
     fireworks.Add(ps); } }
  static Texture2D softDotTex;
  static Texture2D SoftDotTex(){ if(softDotTex)return softDotTex;
   softDotTex=new Texture2D(64,64,TextureFormat.RGBA32,false);
   for(int y=0;y<64;y++)for(int x=0;x<64;x++){
     float dx=(x-31.5f)/31.5f,dy=(y-31.5f)/31.5f;
     float a=Mathf.Clamp01(1f-Mathf.Sqrt(dx*dx+dy*dy));
     softDotTex.SetPixel(x,y,new Color(1f,1f,1f,a*a)); }
   softDotTex.Apply(); return softDotTex; }
  public bool StartFireworks(){
   if(fwBurstsLeft>0)return false;
   fwBurstsLeft=9; fwTimer=0f;
   Toast("الألعاب النارية بدأت 🎆 بص للسما فوق الفرح");
   return true; }
  void StepFireworks(float dt){
   if(fwBurstsLeft<=0)return;
   fwTimer-=dt;
   if(fwTimer>0f)return;
   fwTimer=0.5f; fwBurstsLeft--;
   var ps=fireworks[fwIdx%fireworks.Count]; fwIdx++;
   ps.Emit(165); FireworksBursts++;
   if(AudioManager.I){
     AudioManager.I.PlayAt(ps.transform.position,"claps",0.7f,0.9f);
     AudioManager.I.WeddingHorn(Centre); } }
  public void DebugFireworksSimulate(float seconds){
   if(fwBurstsLeft<=0)StartFireworks();
   // stagger six bursts so they hang at different ages/radii together
   for(int i=0;i<6;i++){ fwTimer=0f; StepFireworks(0.01f);
     foreach(var ps in fireworks)
       ps.Simulate(Mathf.Max(0.05f,seconds/6f),true,false,true); } }
  // ---- zaffa escort ----
  public bool StartZaffa(){
   if(ZaffaActive)return false;
   ZaffaActive=true; GatesGot=0; ZaffaTimeLeft=300f;
   convoyDist=42f; hornT=1f; PlaceConvoy();
   if(convoyRoot)convoyRoot.SetActive(true);
   if(gateRing){ gateRing.SetActive(true);
     gateRing.transform.position=GatePts[0]+Vector3.up*0.09f; }
   pillT=0f; UpdatePill(0f);
   Toast("الزفة اتحركت 💒 رافق العربيات وعدّي من البوابات الدهبي بالترتيب");
   if(AudioManager.I)AudioManager.I.WeddingHorn(ConvoyHead);
   RefreshPanel(); return true; }
  void FinishZaffa(bool complete){
   ZaffaActive=false;
   if(pill&&!CateringActive)pill.SetActive(false);
   if(gateRing)gateRing.SetActive(false);
   var d=SaveSystem.Data;
   if(complete){
     int bonus=Mathf.Clamp((int)(ZaffaTimeLeft/6f),0,60);
     int pay=ZaffaReward+bonus;
     EconomySystem.Earn(pay,"wedding zaffa");
     EconomySystem.AddXp(70);
     d.wedZaffaDone++; d.wedEarned+=pay; SaveSystem.Save();
     Toast($"الزفة وصلت الفرح 🎉 ألف مبروك! +{pay} ج.م");
     StartFireworks();
     if(AudioManager.I)AudioManager.I.Cash(); }
   else Toast("الزفة خلصت المرة دي، جرّب تاني من الفرح 💒");
   RefreshPanel(); }
  public void DebugStepZaffa(float dt)=>StepZaffa(dt);
  void StepZaffa(float dt){
   if(!ZaffaActive)return;
   ZaffaTimeLeft-=dt;
   if(convoyDist<RouteLength-2f){
     convoyDist=Mathf.Min(RouteLength-2f,convoyDist+6.5f*dt);
     PlaceConvoy(); }
   hornT-=dt;
   if(hornT<=0f){ hornT=4.5f;
     if(AudioManager.I)AudioManager.I.WeddingHorn(ConvoyHead); }
   if(gateRing)gateRing.transform.Rotate(0f,70f*dt,0f);
   Vector3 pp=player?player.transform.position:Vector3.zero;
   if(GatesGot<GateCount
       &&Vector3.Distance(pp,GatePts[GatesGot])<6.5f){
     GatesGot++;
     if(AudioManager.I)AudioManager.I.Pickup();
     if(GatesGot>=GateCount){ FinishZaffa(true); return; }
     Toast($"بوابة الزفة {GatesGot}/{GateCount} 💒 كمّل ورا العربيات");
     if(gateRing)gateRing.transform.position=
       GatePts[GatesGot]+Vector3.up*0.09f; }
   if(ZaffaTimeLeft<=0f)FinishZaffa(false); }
  // ---- DJ rhythm ----
  public bool StartDj(){
   if(DjActive){ OpenDj(); return false; }
   DjActive=true; DjScore=0; DjCombo=0; DjHits=0; djMisses=0;
   djSpawned=0; DjNotesSpawned=0; djSpawnT=0.4f;
   foreach(var n in notes)if(n.go)Destroy(n.go);
   notes.Clear();
   OpenDj();
   Toast("الدي جي اشتغل 🎧 دوس الزرار لما النغمة توصل للخط الدهبي");
   RefreshPanel(); return true; }
  void FinishDj(){
   DjActive=false;
   var d=SaveSystem.Data;
   d.wedDjPlays++;
   if(DjScore>d.wedDjBest)d.wedDjBest=DjScore;
   int pay=40+DjHits*6+(DjScore>=1800?80:0);
   EconomySystem.Earn(pay,"wedding dj");
   EconomySystem.AddXp(35);
   d.wedEarned+=pay; SaveSystem.Save();
   Toast($"الدي جي خلّص 🎧 نقطك {DjScore} • +{pay} ج.م");
   if(AudioManager.I)AudioManager.I.Cash();
   StartFireworks();
   RefreshDjText(); RefreshPanel(); }
  public void DebugStepDj(float dt)=>StepDj(dt);
  void StepDj(float dt){
   if(!DjActive)return;
   djSpawnT-=dt;
   if(djSpawned<DjPattern.Length&&djSpawnT<=0f){
     djSpawnT=0.62f;
     SpawnNote(DjPattern[djSpawned]); djSpawned++; DjNotesSpawned++;
     if(AudioManager.I)AudioManager.I.Play(
       djSpawned%2==0?"claps":"fanous_chime",0.55f); }
   bool anyAlive=false;
   foreach(var n in notes){
     if(n.done)continue;
     anyAlive=true;
     n.y-=185f*dt;
     if(n.go)n.go.GetComponent<RectTransform>().anchoredPosition=
       new Vector2(LaneX(n.lane),n.y);
     if(n.y<-228f){ n.done=true; djMisses++; DjCombo=0;
       if(n.go)n.go.SetActive(false); RefreshDjText(); } }
   if(djSpawned>=DjPattern.Length&&!anyAlive)FinishDj(); }
  // Bootstrap.Btn flips button x in English; notes must match
  static float LaneX(int lane)=>(Loc.English?-1f:1f)*(lane-1.5f)*180f;
  void SpawnNote(int lane){
   if(!djPanel)return;
   var go=new GameObject("WeddingDjNote");
   go.transform.SetParent(djPanel.transform,false);
   var rt=go.AddComponent<RectTransform>();
   rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
   rt.sizeDelta=new Vector2(58f,58f);
   rt.anchoredPosition=new Vector2(LaneX(lane),175f);
   var img=go.AddComponent<Image>();
   img.sprite=Bootstrap.CircleSprite; img.raycastTarget=false;
   img.color=new[]{Pink,Orange,Teal,Purple}[lane];
   var lbl=Bootstrap.Txt(go.transform,"♪",30,new Vector2(.5f,.5f),
     Vector2.zero,Color.white);
   lbl.rectTransform.sizeDelta=new Vector2(58f,58f);
   lbl.raycastTarget=false;
   notes.Add(new Note{go=go,lane=lane,y=175f}); }
  public bool HitLane(int lane){
   if(!DjActive)return false;
   Note best=null; float bestDist=999f;
   foreach(var n in notes){
     if(n.done||n.lane!=lane)continue;
     float dd=Mathf.Abs(n.y+172f);
     if(dd<bestDist){ bestDist=dd; best=n; } }
   if(best==null||bestDist>62f){
     DjCombo=0; RefreshDjText(); return false; }
   best.done=true; if(best.go)best.go.SetActive(false);
   DjHits++; DjCombo++;
   DjScore+=(bestDist<26f?150:90)+Mathf.Min(DjCombo,10)*5;
   if(AudioManager.I)AudioManager.I.Pickup();
   RefreshDjText(); return true; }
  // ---- catering jobs ----
  public bool StartCatering(){
   if(CateringActive)return false;
   cateringIdx=SaveSystem.Data.wedCatering%CateringNames.Length;
   cateringStage=1; cateringTimeLeft=300f;
   if(gateRing){ gateRing.SetActive(true);
     gateRing.transform.position=CateringTarget+Vector3.up*0.09f; }
   pillT=0f; UpdatePill(0f);
   Toast($"طلب كيترنج 🍽️ هات {CateringName} من {CateringShops[cateringIdx]} ووصّله لقوس الفرح • الأجر {CateringPay} ج.م");
   RefreshPanel(); return true; }
  void BuildCargo(){
   if(cargoRoot)Destroy(cargoRoot);
   cargoRoot=new GameObject("WeddingCargo");
   var t=cargoRoot.transform;
   if(cateringIdx==0){
     for(int i=0;i<3;i++){
       Cyl("WeddingCargoTray",new Vector3(0f,0.1f+i*0.22f,0f),
         0.85f-i*0.1f,0.09f,Steel,t);
       Sph("WeddingCargoFood",new Vector3(0f,0.24f+i*0.22f,0f),
         new Vector3(0.66f,0.3f,0.66f),new[]{Orange,Red,Gold}[i],t); } }
   else if(cateringIdx==1){
     Cyl("WeddingCargoCake1",new Vector3(0f,0.2f,0f),0.85f,0.4f,White,t);
     Cyl("WeddingCargoCake2",new Vector3(0f,0.55f,0f),0.62f,0.34f,Pink,t);
     Cyl("WeddingCargoCake3",new Vector3(0f,0.86f,0f),0.4f,0.3f,White,t);
     Sph("WeddingCargoCakeTop",new Vector3(0f,1.1f,0f),
       Vector3.one*0.24f,Red,t); }
   else{
     Cyl("WeddingCargoWrap",new Vector3(0f,0.25f,0f),0.4f,0.55f,Cream,t);
     for(int i=0;i<7;i++){
       float a=i*Mathf.PI*2f/7f;
       Sph("WeddingCargoFlower",
         new Vector3(Mathf.Cos(a)*0.3f,0.72f,Mathf.Sin(a)*0.3f),
         Vector3.one*0.34f,new[]{Pink,White,Red}[i%3],t); }
     Sph("WeddingCargoFlowerC",new Vector3(0f,0.9f,0f),
       Vector3.one*0.38f,Pink,t); } }
  public void DebugStepCatering(float dt)=>StepCatering(dt);
  void StepCatering(float dt){
   if(!CateringActive)return;
   cateringTimeLeft-=dt;
   if(cateringTimeLeft<=0f){
     cateringStage=0;
     if(cargoRoot)cargoRoot.SetActive(false);
     if(gateRing&&!ZaffaActive)gateRing.SetActive(false);
     Toast("طلب الكيترنج فات وقته، خد طلب جديد من الفرح 🍽️");
     RefreshPanel(); return; }
   Vector3 pp=player?player.transform.position:Vector3.zero;
   if(cateringStage==2&&cargoRoot&&player){
     Vector3 back=player.Riding&&player.bike
       ?-player.bike.transform.forward:-player.transform.forward;
     back.y=0f;
     cargoRoot.transform.position=pp+back.normalized*0.95f
       +Vector3.up*1.45f;
     cargoRoot.transform.rotation=Quaternion.Euler(0f,
       player.transform.eulerAngles.y,0f); }
   if(Vector3.Distance(pp,CateringTarget)>7f)return;
   if(cateringStage==1){
     cateringStage=2; BuildCargo();
     if(gateRing)gateRing.transform.position=Arch+Vector3.up*0.09f;
     Toast($"استلمت {CateringName} 🍽️ وصّله لقوس الفرح عند الفيلا");
     if(AudioManager.I)AudioManager.I.Pickup(); }
   else{
     cateringStage=0;
     if(cargoRoot)cargoRoot.SetActive(false);
     if(gateRing&&!ZaffaActive)gateRing.SetActive(false);
     if(pill&&!ZaffaActive)pill.SetActive(false);
     var d=SaveSystem.Data;
     EconomySystem.Earn(CateringPay,"wedding catering");
     EconomySystem.AddXp(40);
     d.wedCatering++; d.wedEarned+=CateringPay; SaveSystem.Save();
     cateringIdx=d.wedCatering%CateringNames.Length;
     Toast($"الكيترنج وصل الفرح 🎉 +{CateringPay} ج.م");
     if(AudioManager.I)AudioManager.I.Cash();
     RefreshPanel(); } }
  // ---- photo spot ----
  public bool TakePhoto(){
   Vector3 pp=player?player.transform.position:Vector3.zero;
   if(Vector3.Distance(pp,PhotoSpot)>16f){
     Toast("روح ركن الصور عند قوس الفرح الأول 📸"); return false; }
   if(photoCooldown>0f)return false;
   photoCooldown=3f; flashT=0.35f;
   if(flashGo)flashGo.SetActive(true);
   if(photoCapText)photoCapText.text=ArabicShaper.Shape("فرح سعيد 💒");
   if(photoFrame){ photoFrame.SetActive(true);
     photoFrame.transform.SetAsLastSibling(); photoFrameT=1.6f; }
   var d=SaveSystem.Data; d.wedPhotos++;
   int pay=30; EconomySystem.Earn(pay,"wedding photo");
   EconomySystem.AddXp(10); d.wedEarned+=pay; SaveSystem.Save();
   try{ // same render-texture capture as PhotoMode (no extra module)
     var cam=Camera.main;
     if(cam&&Screen.width>0&&Screen.height>0){
       string dir=System.IO.Path.Combine(
         Application.persistentDataPath,"Screenshots");
       System.IO.Directory.CreateDirectory(dir);
       var rt=new RenderTexture(Screen.width,Screen.height,24);
       var prev=cam.targetTexture; cam.targetTexture=rt; cam.Render();
       RenderTexture.active=rt;
       var shot=new Texture2D(Screen.width,Screen.height,
         TextureFormat.RGB24,false);
       shot.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
       shot.Apply();
       cam.targetTexture=prev; RenderTexture.active=null;
       Destroy(rt);
       System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir,
         "wedding-photo-"+d.wedPhotos+".png"),shot.EncodeToPNG());
       Destroy(shot); } }catch{}
   Toast($"صورة الفرح اتاخدت 📸 +{pay} ج.م • صورك {d.wedPhotos}");
   if(AudioManager.I)AudioManager.I.Pickup();
   RefreshPanel(); return true; }
  // ---- live loop ----
  void Update(){
   float dt=Time.deltaTime;
   visT-=dt;
   if(visT<=0f){ visT=0.4f;
     Vector3 pp=player?player.transform.position:Vector3.zero;
     Vector3 cp=Camera.main?Camera.main.transform.position:pp;
     visible=Vector3.Distance(pp,Centre)<280f
       ||Vector3.Distance(cp,Centre)<280f
       ||ZaffaActive||CateringActive;
     if(root&&root.activeSelf!=visible)root.SetActive(visible);
     if(guestRoot&&guestRoot.activeSelf!=visible)
       guestRoot.SetActive(visible);
     if(convoyRoot&&convoyRoot.activeSelf!=visible)
       convoyRoot.SetActive(visible); }
   if(panel&&panel.activeSelf){
     panelT-=dt;
     if(panelT<=0f){ panelT=0.6f; RefreshPanel(); }
     FitPanel(panel,780f,680f); }
   if(djPanel&&djPanel.activeSelf)FitPanel(djPanel,780f,680f);
   if(photoFrameT>0f){ photoFrameT-=dt;
     if(photoFrameT<=0f&&photoFrame)photoFrame.SetActive(false); }
   if(photoCooldown>0f)photoCooldown-=dt;
   if(flashT>0f){ flashT-=dt;
     if(flashT<=0f&&flashGo)flashGo.SetActive(false); }
   else if(visible&&Random.value<dt*0.25f){
     flashT=0.18f; if(flashGo)flashGo.SetActive(true); }
   StepZaffa(dt); StepDj(dt); StepCatering(dt); StepFireworks(dt);
   UpdatePill(dt);
   if(DjActive&&Keyboard.current!=null){
     var kb=Keyboard.current;
     if(kb.dKey.wasPressedThisFrame)HitLane(0);
     if(kb.fKey.wasPressedThisFrame)HitLane(1);
     if(kb.jKey.wasPressedThisFrame)HitLane(2);
     if(kb.kKey.wasPressedThisFrame)HitLane(3); }
   if(!visible&&!DjActive)return;
   bool party=DjActive||ZaffaActive||fwBurstsLeft>0;
   for(int i=0;i<danceTiles.Count;i++){
     var m=danceTiles[i].sharedMaterial;
     Color c=party?Color.HSVToRGB(
       Mathf.Repeat(Time.time*0.3f+i*0.07f,1f),0.72f,0.92f)
       :(i%2==0?PinkD:Navy);
     m.color=c; m.SetColor("_EmissionColor",c*(party?0.85f:0.35f)); }
   foreach(var g in guests){
     if(!g.go||!g.go.activeInHierarchy)continue;
     bool isCouple=g.go.transform==brideT||g.go.transform==groomT;
     float amp=isCouple?0.04f:g.dancer?(DjActive?0.22f:0.14f):0.06f;
     float speed=DjActive?4.2f:2.6f;
     g.go.transform.localPosition=g.home+Vector3.up*
       Mathf.Abs(Mathf.Sin(Time.time*speed+g.ph))*amp;
     g.go.transform.localRotation=Quaternion.Euler(0f,
       g.yaw+Mathf.Sin(Time.time*1.4f+g.ph)*(isCouple?6f:34f),0f); } }
  void FitPanel(GameObject p,float w,float h){
   Vector2 s=HUD.CanvasSize(p.transform);
   float sc=Mathf.Min(1f,Mathf.Min((s.x-16f)/w,(s.y-16f)/h));
   p.transform.localScale=Vector3.one*Mathf.Max(0.4f,sc); }
  void UpdatePill(float dt){
   if(!pill)return;
   bool show=ZaffaActive||CateringActive;
   if(pill.activeSelf!=show)pill.SetActive(show);
   if(!show)return;
   pillT-=dt; if(pillT>0f)return; pillT=0.25f;
   Vector3 pp=player?player.transform.position:Vector3.zero;
   if(ZaffaActive){
     pillTitle.text=ArabicShaper.Shape("💒 زفة الفرح");
     pillBody.text=ArabicShaper.Shape(
       $"بوابات {GatesGot}/{GateCount} • باقي {(int)ZaffaTimeLeft} ث\n"
       +$"البوابة الجاية على بعد {(int)Vector3.Distance(pp,NextGate)} م"); }
   else{
     pillTitle.text=ArabicShaper.Shape("🍽️ كيترنج الفرح");
     pillBody.text=ArabicShaper.Shape(
       (cateringStage==1
         ?$"هات {CateringName} من {CateringShops[cateringIdx]}"
         :$"وصّل {CateringName} لقوس الفرح")
       +$"\nالأجر {CateringPay} ج.م • على بعد "
       +$"{(int)Vector3.Distance(pp,CateringTarget)} م"); } }
  // ---- UI: wedding panel + DJ panel + HUD pill + photo frame ----
  Transform CanvasRoot(){
   foreach(var cv in FindObjectsByType<Canvas>(
       FindObjectsInactive.Include,FindObjectsSortMode.None))
     if(cv.name=="Canvas")return cv.transform;
   return null; }
  GameObject MakePanel(Transform rootC,string name){
   var p=new GameObject(name);
   p.transform.SetParent(rootC,false);
   var rt=p.AddComponent<RectTransform>();
   rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
   rt.sizeDelta=new Vector2(780f,680f);
   var img=p.AddComponent<Image>();
   img.sprite=Bootstrap.RoundedSprite; img.type=Image.Type.Sliced;
   img.color=new Color(.10f,.05f,.14f,.97f);
   Bootstrap.PanelOutline(p); Bootstrap.AccentStrip(p.transform,7f);
   Bootstrap.PanelCanvas(p,55);
   if(!p.GetComponent<ModalIsolation238>())
     p.AddComponent<ModalIsolation238>();
   return p; }
  Button MkBtn(Transform parent,string label,Vector2 pos,Vector2 size,
      Color col,System.Action act,string name=null){
   var b=Bootstrap.Btn(parent,label,new Vector2(.5f,.5f),pos,size,col);
   if(name!=null)b.name=name;
   var lbl=b.GetComponentInChildren<Text>();
   if(lbl){ Bootstrap.SetLabelSize(lbl,21);
     lbl.rectTransform.sizeDelta=new Vector2(size.x-12f,size.y); }
   b.onClick.AddListener(()=>act()); return b; }
  void AddLogo(GameObject p,string name){
   var logo=new GameObject(name);
   logo.transform.SetParent(p.transform,false);
   var lrt=logo.AddComponent<RectTransform>();
   lrt.anchorMin=lrt.anchorMax=new Vector2(.5f,.5f);
   lrt.anchoredPosition=new Vector2(332f,282f);
   lrt.sizeDelta=new Vector2(64f,64f);
   var limg=logo.AddComponent<Image>();
   limg.sprite=Bootstrap.Art("wasselha-logo"); limg.raycastTarget=false; }
  void BuildUI(){
   var rootC=CanvasRoot(); if(!rootC)return;
   // HUD pill (left-centre, clear of minimap/joystick)
   pill=new GameObject("HudPill_Wedding268");
   pill.transform.SetParent(rootC,false);
   var prt=pill.AddComponent<RectTransform>();
   prt.anchorMin=prt.anchorMax=new Vector2(0f,0.5f);
   prt.pivot=new Vector2(0f,0.5f);
   prt.anchoredPosition=new Vector2(14f,40f);
   prt.sizeDelta=new Vector2(252f,118f);
   var pimg=pill.AddComponent<Image>();
   pimg.sprite=Bootstrap.RoundedSprite; pimg.type=Image.Type.Sliced;
   pimg.color=new Color(.14f,.05f,.16f,.90f); pimg.raycastTarget=false;
   Bootstrap.PanelOutline(pill);
   pillTitle=Bootstrap.Txt(pill.transform,"",20,new Vector2(.5f,1f),
     new Vector2(0f,-24f),new Color(1f,.72f,.82f));
   pillTitle.name="WeddingPillTitle268";
   pillTitle.rectTransform.sizeDelta=new Vector2(240f,32f);
   pillTitle.raycastTarget=false;
   pillBody=Bootstrap.Txt(pill.transform,"",18,new Vector2(.5f,1f),
     new Vector2(0f,-72f),Color.white);
   pillBody.name="WeddingPillBody268";
   pillBody.rectTransform.sizeDelta=new Vector2(240f,58f);
   pillBody.lineSpacing=1.15f; pillBody.raycastTarget=false;
   pill.SetActive(false);
   // photo frame overlay
   photoFrame=new GameObject("WeddingPhotoFrame268");
   photoFrame.transform.SetParent(rootC,false);
   var frt=photoFrame.AddComponent<RectTransform>();
   frt.anchorMin=Vector2.zero; frt.anchorMax=Vector2.one;
   frt.offsetMin=frt.offsetMax=Vector2.zero;
   for(int i=0;i<4;i++){
     var e=new GameObject("WeddingFrameEdge"+i);
     e.transform.SetParent(photoFrame.transform,false);
     var ert=e.AddComponent<RectTransform>();
     bool vert=i<2;
     ert.anchorMin=vert?new Vector2(i,0f):new Vector2(0f,i-2);
     ert.anchorMax=vert?new Vector2(i,1f):new Vector2(1f,i-2);
     ert.pivot=new Vector2(i==1?1f:0f,i==3?1f:0f);
     ert.sizeDelta=vert?new Vector2(26f,0f):new Vector2(0f,26f);
     ert.anchoredPosition=Vector2.zero;
     var eimg=e.AddComponent<Image>();
     eimg.color=Gold; eimg.raycastTarget=false; }
   var cap=photoCapText=Bootstrap.Txt(photoFrame.transform,"فرح سعيد 💒",34,
     new Vector2(.5f,0f),new Vector2(0f,122f),Cream);
   cap.name="WeddingPhotoCaption268";
   cap.font=Bootstrap.DisplayFont;
   cap.rectTransform.sizeDelta=new Vector2(520f,52f);
   cap.raycastTarget=false;
   photoFrame.SetActive(false);
   // main wedding panel
   panel=MakePanel(rootC,"WeddingPanel268");
   Bootstrap.ArtBanner(panel.transform,"achievements-banner",
     new Vector2(.5f,.5f),new Vector2(0f,282f),new Vector2(744f,88f),
     .95f,.45f);
   AddLogo(panel,"WeddingLogo268");
   titleText=Bootstrap.Txt(panel.transform,"فرح الشارع 💒",34,
     new Vector2(.5f,.5f),new Vector2(-34f,282f),Bootstrap.BrandCream);
   titleText.name="WeddingTitle268";
   titleText.font=Bootstrap.DisplayFont;
   titleText.rectTransform.sizeDelta=new Vector2(600f,52f);
   titleText.raycastTarget=false;
   statsText=Bootstrap.Txt(panel.transform,"",20,new Vector2(.5f,.5f),
     new Vector2(0f,168f),Bootstrap.BrandCream);
   statsText.name="WeddingStats268";
   statsText.rectTransform.sizeDelta=new Vector2(736f,128f);
   statsText.lineSpacing=1.15f; statsText.raycastTarget=false;
   var zaffa=MkBtn(panel.transform,"ابدأ الزفة 💒",
     new Vector2(188f,58f),new Vector2(356f,62f),PinkD,
     ()=>{ Close(); StartZaffa(); },"WeddingZaffaBtn268");
   zaffaBtnText=zaffa.GetComponentInChildren<Text>();
   MkBtn(panel.transform,"العب دي جي 🎧",
     new Vector2(-188f,58f),new Vector2(356f,62f),Purple,
     ()=>StartDj(),"WeddingDjBtn268");
   MkBtn(panel.transform,"ألعاب نارية 🎆",
     new Vector2(188f,-22f),new Vector2(356f,62f),Orange,
     ()=>{ StartFireworks(); RefreshPanel(); },"WeddingFwBtn268");
   var cat=MkBtn(panel.transform,"طلب كيترنج 🍽️",
     new Vector2(-188f,-22f),new Vector2(356f,62f),Teal,
     ()=>{ Close(); StartCatering(); },"WeddingCateringBtn268");
   cateringBtnText=cat.GetComponentInChildren<Text>();
   MkBtn(panel.transform,"اتصور في ركن الصور 📸",
     new Vector2(188f,-102f),new Vector2(356f,62f),
     new Color(.16f,.5f,.72f),()=>{ Close(); TakePhoto(); },
     "WeddingPhotoBtn268");
   MkBtn(panel.transform,"روح للفرح 🗺️",
     new Vector2(-188f,-102f),new Vector2(356f,62f),
     Bootstrap.BrandNavySoft,()=>{ Close();
       Toast("الفرح في الشارع اللي جنوب فيلا الحي الجديد 💒"); },
     "WeddingGoBtn268");
   MkBtn(panel.transform,"اقفل ✕",new Vector2(0f,-196f),
     new Vector2(230f,54f),new Color(.62f,.16f,.16f),Close,
     "WeddingClose268");
   panel.SetActive(false);
   // DJ rhythm panel
   djPanel=MakePanel(rootC,"WeddingDjPanel268");
   AddLogo(djPanel,"WeddingDjLogo268");
   djTitleText=Bootstrap.Txt(djPanel.transform,"دي جي الفرح 🎧",34,
     new Vector2(.5f,.5f),new Vector2(-34f,282f),Bootstrap.BrandCream);
   djTitleText.name="WeddingDjTitle268";
   djTitleText.font=Bootstrap.DisplayFont;
   djTitleText.rectTransform.sizeDelta=new Vector2(600f,52f);
   djTitleText.raycastTarget=false;
   djScoreText=Bootstrap.Txt(djPanel.transform,"",22,
     new Vector2(.5f,.5f),new Vector2(0f,222f),
     new Color(1f,.82f,.5f));
   djScoreText.name="WeddingDjScore268";
   djScoreText.rectTransform.sizeDelta=new Vector2(720f,66f);
   djScoreText.lineSpacing=1.12f; djScoreText.raycastTarget=false;
   for(int lane=0;lane<4;lane++){
     var laneBg=new GameObject("WeddingDjLane"+lane);
     laneBg.transform.SetParent(djPanel.transform,false);
     var lrt=laneBg.AddComponent<RectTransform>();
     lrt.anchorMin=lrt.anchorMax=new Vector2(.5f,.5f);
     lrt.anchoredPosition=new Vector2(LaneX(lane),0f);
     lrt.sizeDelta=new Vector2(150f,392f);
     var limg=laneBg.AddComponent<Image>();
     limg.sprite=Bootstrap.RoundedSprite; limg.type=Image.Type.Sliced;
     limg.color=new Color(1f,1f,1f,0.07f); limg.raycastTarget=false; }
   var hitLine=new GameObject("WeddingDjHitLine268");
   hitLine.transform.SetParent(djPanel.transform,false);
   var hrt=hitLine.AddComponent<RectTransform>();
   hrt.anchorMin=hrt.anchorMax=new Vector2(.5f,.5f);
   hrt.anchoredPosition=new Vector2(0f,-172f);
   hrt.sizeDelta=new Vector2(720f,8f);
   var himg=hitLine.AddComponent<Image>();
   himg.color=Gold; himg.raycastTarget=false;
   string[] laneLabels={"🥁 طبلة","🎺 مزمار","👏 سقفة","🎵 نغمة"};
   Color[] laneCols={PinkD,Orange,Teal,Purple};
   for(int lane=0;lane<4;lane++){ int idx=lane;
     var b=MkBtn(djPanel.transform,laneLabels[lane],
       new Vector2(LaneX(lane),-262f),new Vector2(164f,86f),
       laneCols[lane],()=>HitLane(idx),"WeddingDjLaneBtn"+lane);
     var bl=b.GetComponentInChildren<Text>();
     if(bl)Bootstrap.SetLabelSize(bl,22); }
   var djClose=MkBtn(djPanel.transform,"اقفل ✕",
     new Vector2(332f,196f),new Vector2(96f,46f),
     new Color(.62f,.16f,.16f),CloseDj,"WeddingDjCloseTop268");
   var dcl=djClose.GetComponentInChildren<Text>();
   if(dcl)Bootstrap.SetLabelSize(dcl,18);
   djPanel.SetActive(false); }
  void RefreshDjText(){
   if(djTitleText)djTitleText.text=ArabicShaper.Shape("دي جي الفرح 🎧");
   if(djPanel)foreach(var b in djPanel.GetComponentsInChildren<Button>(true)){
     var lbl=b.GetComponentInChildren<Text>(); if(!lbl)continue;
     string[] laneLabels={"🥁 طبلة","🎺 مزمار","👏 سقفة","🎵 نغمة"};
     if(b.name.StartsWith("WeddingDjLaneBtn"))
       lbl.text=ArabicShaper.Shape(
         laneLabels[b.name[b.name.Length-1]-'0']);
     else if(b.name=="WeddingDjCloseTop268")
       lbl.text=ArabicShaper.Shape("اقفل ✕"); }
   if(!djScoreText)return;
   djScoreText.text=ArabicShaper.Shape(DjActive
     ?$"النقط {DjScore} • كومبو ×{DjCombo} • أصبت {DjHits}\n"
      +"دوس الزرار لما النغمة توصل للخط الدهبي"
     :$"خلصت! نقطك {DjScore} • أحسن نقط {SaveSystem.Data.wedDjBest}"); }
  public void Open(){
   if(!panel)BuildUI(); if(!panel)return;
   Bootstrap.PanelCanvas(panel,55);
   panel.SetActive(true); panel.transform.SetAsLastSibling();
   FitPanel(panel,780f,680f);
   panelT=0f; RefreshPanel(); }
  public void Close(){ if(panel)panel.SetActive(false); }
  public void OpenDj(){
   if(!djPanel)BuildUI(); if(!djPanel)return;
   Close();
   Bootstrap.PanelCanvas(djPanel,56);
   djPanel.SetActive(true); djPanel.transform.SetAsLastSibling();
   FitPanel(djPanel,780f,680f);
   RefreshDjText(); }
  public void CloseDj(){ if(djPanel)djPanel.SetActive(false); }
  public void RefreshPanel(){
   if(!panel)return; var d=SaveSystem.Data;
   if(!CateringActive)
     cateringIdx=d.wedCatering%CateringNames.Length;
   if(titleText)titleText.text=ArabicShaper.Shape("فرح الشارع 💒");
   if(statsText)statsText.text=ArabicShaper.Shape(
     $"الفرح في الشارع اللي جنوب فيلا الحي الجديد، مفتوح للكل 💒\n"
     +$"زفات خلصتها {d.wedZaffaDone} • أحسن نقط دي جي {d.wedDjBest} • صور {d.wedPhotos}\n"
     +$"طلبات كيترنج {d.wedCatering} • كسبت من الفرح {d.wedEarned} ج.م\n"
     +(ZaffaActive?$"الزفة شغالة: بوابات {GatesGot}/{GateCount}"
       :CateringActive?$"طلب كيترنج شغال: {CateringName} • {CateringPay} ج.م"
       :DjActive?"الدي جي شغال، الضيوف بيرقصوا"
       :"اختار: زفة، دي جي، ألعاب نارية، كيترنج أو صورة"));
   if(zaffaBtnText)zaffaBtnText.text=ArabicShaper.Shape(ZaffaActive
     ?$"الزفة شغالة {GatesGot}/{GateCount} 💒":"ابدأ الزفة 💒");
   if(cateringBtnText)cateringBtnText.text=ArabicShaper.Shape(
     CateringActive?$"كيترنج شغال 🍽️ {CateringPay} ج.م"
       :$"طلب كيترنج 🍽️ {CateringName} • {CateringPay} ج.م");
   foreach(var b in panel.GetComponentsInChildren<Button>(true)){
     var lbl=b.GetComponentInChildren<Text>(); if(!lbl)continue;
     if(b.name=="WeddingDjBtn268")lbl.text=
       ArabicShaper.Shape("العب دي جي 🎧");
     else if(b.name=="WeddingFwBtn268")lbl.text=
       ArabicShaper.Shape("ألعاب نارية 🎆");
     else if(b.name=="WeddingPhotoBtn268")lbl.text=
       ArabicShaper.Shape("اتصور في ركن الصور 📸");
     else if(b.name=="WeddingGoBtn268")lbl.text=
       ArabicShaper.Shape("روح للفرح 🗺️");
     else if(b.name=="WeddingClose268")lbl.text=
       ArabicShaper.Shape("اقفل ✕"); } }
  public string PhoneWeddingText(){
   var d=SaveSystem.Data;
   return $"💒 فرح الشارع عند الفيلا\n"
     +$"زفات {d.wedZaffaDone} • دي جي {d.wedDjBest} • صور {d.wedPhotos}"; }
  void Toast(string m){ if(UI.Toast.I)UI.Toast.I.Show(m); }
 }
}
