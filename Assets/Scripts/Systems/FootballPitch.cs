using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using UnityEngine.InputSystem;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player;
using OjolEgypt.City; using OjolEgypt.AI;
namespace OjolEgypt.Systems {
 // Phase 254 HUGE LEAP 60: playable shaabi football pitch «ملعب الحارة»
 // on the vacant lot south of the shaabi district (centre -117,-348).
 // Enter through the gate on foot: penalty shootout (5 kicks, aim +
 // charge, keeper dives) and a 3v3 mini match vs AI (hero + 2 ready-
 // model teammates vs 2 + keeper), real ball Rigidbody physics,
 // dribble/pass/shoot/tackle, goals/score/timer, family crowd behind
 // the cage fence cheering goals, cash+XP rewards saved to the profile.
 // Coach كابتن حمادة links it to the story (Haj Mahmoud's ahwa team).
 // Bike bay is ON THE ASPHALT of the south road, never the sidewalk.
 [DefaultExecutionOrder(920)]
 public class FootballPitch : MonoBehaviour {
  public static FootballPitch I;
  public PlayerController player;
  public static readonly Vector3 Centre=new Vector3(-117f,0f,-348f);
  public static readonly Vector3 Gate=new Vector3(-117f,0f,-330.5f);
  public static readonly Vector3 BikeBay=new Vector3(-109f,0.6f,-317.4f); // asphalt
  public const float HalfLen=22f, HalfWid=14f; // goals at x=Centre.x+-HalfLen
  public string Mode{get;private set;}="idle"; // idle/penalty/match
  public int PenTaken{get;private set;} public int PenScored{get;private set;}
  public int ScoreUs{get;private set;} public int ScoreThem{get;private set;}
  public float MatchLeft{get;private set;}
  public int Pieces{get;private set;} public int CrowdCount{get;private set;}
  public bool BallLive=>ballVel.magnitude>0.4f;
  public Vector3 BallPos=>ball?ball.position:Centre+Vector3.up*0.36f;
  GameObject root, hudStrip, touchRow; Text hudText;
  Transform ball; Rigidbody ballRb; Vector3 ballVel;
  class Actor{ public Transform t; public Animator anim; public int team; //0 us 1 them
    public Vector3 home; public float speed; public bool keeper; public float kickCd; }
  readonly List<Actor> actors=new List<Actor>(); // AI only (hero is player)
  readonly List<Transform> crowd=new List<Transform>();
  readonly List<float> crowdBaseY=new List<float>();
  float aimZ, charge, phaseT, cheerT, visT, msgT; string msg="";
  bool penBallOut, penResolved; Vector3 keeperDive; float keeperT;
  Actor penKeeper; Transform coachT;
  static readonly Color Navy=new Color(.07f,.13f,.28f),
   Orange=new Color(.96f,.45f,.08f), Teal=new Color(.05f,.42f,.44f),
   Cream=new Color(.96f,.92f,.82f), White=new Color(.97f,.95f,.90f),
   Grass=new Color(.15f,.40f,.19f), GrassD=new Color(.12f,.34f,.16f),
   Dirt=new Color(.62f,.50f,.34f), Red=new Color(.78f,.16f,.14f),
   Blue=new Color(.12f,.30f,.78f), Glow=new Color(1f,.82f,.45f),
   Steel=new Color(.42f,.46f,.50f), Wood=new Color(.45f,.32f,.20f);
  readonly Dictionary<Color,Material> mats=new Dictionary<Color,Material>();
  Material Mat(Color c){ if(!mats.TryGetValue(c,out var m)){
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    m.color=c; if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",0.18f);
    if(c.a<0.99f){ m.SetFloat("_Surface",1f); m.SetFloat("_Blend",0f);
      m.SetFloat("_ZWrite",0f); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
      m.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent; }
    mats[c]=m; } return m; }
  GameObject Prim(string n,PrimitiveType t,Vector3 p,Vector3 s,Color c,Transform parent,bool col=false){
   var go=GameObject.CreatePrimitive(t); go.name=n; go.transform.SetParent(parent,false);
   go.transform.localPosition=p; go.transform.localScale=s;
   go.GetComponent<Renderer>().sharedMaterial=Mat(c);
   if(!col){ var cc=go.GetComponent<Collider>(); if(cc)Destroy(cc); }
   Pieces++; return go; }
  GameObject Box(string n,Vector3 p,Vector3 s,Color c,Transform parent,bool col=false)=>
   Prim(n,PrimitiveType.Cube,p,s,c,parent,col);
  GameObject Cyl(string n,Vector3 p,float d,float h,Color c,Transform parent,bool col=false)=>
   Prim(n,PrimitiveType.Cylinder,p,new Vector3(d,h*0.5f,d),c,parent,col);
  void Sign(Transform parent,string text,Vector3 p,float rotY,float h,float w)=>
   CityGenerator.SignText(parent,text,p,rotY,h,w);
  void Point(Vector3 at,string prompt,System.Action use){
   var go=new GameObject("FootballInteract"); go.transform.SetParent(transform,false);
   go.transform.position=at;
   var ip=go.AddComponent<InteractPoint>(); ip.prompt=prompt; ip.onUse=use; ip.player=player; }
  void Awake(){ I=this; }
  void Start(){ var rngState=Random.state; // building crowd/actors must not shift downstream random systems (renderer variance)
   BuildPitch(); BuildBall(); BuildActors(); BuildCrowd(); BuildHud();
   Point(Gate+new Vector3(-3.4f,0,0),"كلّم كابتن حمادة مدرب الحارة ⚽",TalkCoach);
   Point(Gate+new Vector3(0f,0,0),"العب ضربات جزاء (٥ شوطات) ⚽",()=>StartPenalty());
   Point(Gate+new Vector3(3.4f,0,0),"العب ماتش ٣ ضد ٣ (٩٠ ثانية) 🏆",()=>StartMatch());
   PlaceIdle(); SetVisible(false); Random.state=rngState; } // renderer budget at spawn
  void SetVisible(bool on){
   if(root)root.SetActive(on);
   foreach(var a in actors) if(a.t)a.t.gameObject.SetActive(on);
   foreach(var cf in crowd) if(cf)cf.gameObject.SetActive(on);
   if(ball)ball.gameObject.SetActive(on);
   if(coachT)coachT.gameObject.SetActive(on); }
  // ---------- pitch build ----------
  void BuildPitch(){
   root=new GameObject("FootballPitchRoot"); root.transform.SetParent(transform,false);
   var t=root.transform; Vector3 c=Centre;
   // worn shaabi surface: striped grass + dirt patches, raised slab
   Box("PitchSlab",c+new Vector3(0,0.04f,0),new Vector3(HalfLen*2+6f,0.1f,HalfWid*2+6f),Dirt,t,true);
   for(int i=0;i<8;i++) Box("GrassStripe",
     c+new Vector3(-HalfLen+ (i+0.5f)*(HalfLen*2/8f),0.11f,0),
     new Vector3(HalfLen*2/8f,0.05f,HalfWid*2),i%2==0?Grass:GrassD,t);
   var rng=new System.Random(254);
   for(int i=0;i<12;i++) Cyl("DirtPatch",
     c+new Vector3((float)(rng.NextDouble()*2-1)*(HalfLen-2f),0.145f,
       (float)(rng.NextDouble()*2-1)*(HalfWid-2f)),
     0.5f+(float)rng.NextDouble()*0.7f,0.03f,new Color(.30f,.34f,.19f),t);
   // white lines
   void Line(Vector3 p,Vector3 s)=>Box("PitchLine",c+p+Vector3.up*0.16f,s,White,t);
   Line(new Vector3(0,0,-HalfWid),new Vector3(HalfLen*2,0.03f,0.22f));
   Line(new Vector3(0,0,HalfWid),new Vector3(HalfLen*2,0.03f,0.22f));
   Line(new Vector3(-HalfLen,0,0),new Vector3(0.22f,0.03f,HalfWid*2));
   Line(new Vector3(HalfLen,0,0),new Vector3(0.22f,0.03f,HalfWid*2));
   Line(Vector3.zero,new Vector3(0.22f,0.03f,HalfWid*2));
   for(int i=0;i<28;i++){ float a=i/28f*Mathf.PI*2f;
     var seg=Box("CentreCircle",c+new Vector3(Mathf.Cos(a)*4.6f,0.16f,Mathf.Sin(a)*4.6f),
       new Vector3(1.05f,0.03f,0.22f),White,t);
     seg.transform.localRotation=Quaternion.Euler(0,-a*Mathf.Rad2Deg,0); }
   Cyl("CentreSpot",c+Vector3.up*0.16f,0.5f,0.03f,White,t);
   foreach(float sx in new[]{-1f,1f}){ // boxes + penalty spots
     Line(new Vector3(sx*(HalfLen-6f),0,0),new Vector3(0.22f,0.03f,15f));
     Line(new Vector3(sx*(HalfLen-3f),0,-7.5f),new Vector3(6f,0.03f,0.22f));
     Line(new Vector3(sx*(HalfLen-3f),0,7.5f),new Vector3(6f,0.03f,0.22f));
     Cyl("PenaltySpot",c+new Vector3(sx*(HalfLen-7f),0.16f,0),0.45f,0.03f,White,t);
     BuildGoal(t,sx); }
   // cage fence: posts + rails + translucent mesh walls (ball stays in)
   float fx=HalfLen+2.6f, fz=HalfWid+2.6f;
   var meshCol=new Color(.75f,.80f,.82f,0.16f);
   foreach(float sz in new[]{-1f,1f}){
     Box("FenceMesh",c+new Vector3(0,1.7f,sz*fz),new Vector3(fx*2,3.4f,0.08f),meshCol,t,true)
       .GetComponent<Renderer>().enabled=false; // invisible cage wall, crowd visible
     Box("FenceRail",c+new Vector3(0,1.75f,sz*fz),new Vector3(fx*2,0.07f,0.07f),Steel,t);
     Box("FenceRail",c+new Vector3(0,2.6f,sz*fz),new Vector3(fx*2,0.07f,0.07f),Steel,t);
     Box("FenceRail",c+new Vector3(0,3.45f,sz*fz),new Vector3(fx*2,0.12f,0.12f),Steel,t);
     Box("FenceRail",c+new Vector3(0,0.35f,sz*fz),new Vector3(fx*2,0.12f,0.12f),Steel,t);
     for(int i=0;i<=10;i++) Cyl("FencePost",
       c+new Vector3(-fx+i*(fx*2/10f),1.75f,sz*fz),0.14f,3.5f,Steel,t,true); }
   foreach(float sx in new[]{-1f,1f}){
     Box("FenceMesh",c+new Vector3(sx*fx,1.7f,0),new Vector3(0.08f,3.4f,fz*2),meshCol,t,true)
       .GetComponent<Renderer>().enabled=false;
     Box("FenceRail",c+new Vector3(sx*fx,1.75f,0),new Vector3(0.07f,0.07f,fz*2),Steel,t);
     Box("FenceRail",c+new Vector3(sx*fx,2.6f,0),new Vector3(0.07f,0.07f,fz*2),Steel,t);
     Box("FenceRail",c+new Vector3(sx*fx,3.45f,0),new Vector3(0.12f,0.12f,fz*2),Steel,t);
     for(int i=0;i<=7;i++) Cyl("FencePost",
       c+new Vector3(sx*fx,1.75f,-fz+i*(fz*2/7f)),0.14f,3.5f,Steel,t,true); }
   // entrance arch on the north fence + sign both faces
   foreach(float px in new[]{-3.6f,3.6f})
     Cyl("GatePost",Gate+new Vector3(px,2.4f,0),0.3f,4.8f,Teal,t,true);
   Box("GateBoard",Gate+new Vector3(0,4.9f,0),new Vector3(9.4f,1.5f,0.35f),Navy,t);
   Box("GateTrim",Gate+new Vector3(0,5.78f,0),new Vector3(9.7f,0.22f,0.45f),Orange,t);
   Sign(t,"ملعب الحارة",Gate+new Vector3(0,4.9f,0.22f),180f,1.0f,8.2f);
   Sign(t,"ملعب الحارة",Gate+new Vector3(0,4.9f,-0.22f),0f,1.0f,8.2f);
   // banners on the fence (families' side) + floodlights
   (string txt,Color col,float x)[] banners={
     ("الحارة فوق الكل",Red,-13f),("وصّلها بتشجع",Orange,0f),("أهلاً بالضيوف",Teal,13f)};
   foreach(var b in banners){
     Box("Banner",c+new Vector3(b.x,2.55f,fz+0.12f),new Vector3(9f,1.25f,0.08f),b.col,t);
     Sign(t,b.txt,c+new Vector3(b.x,2.55f,fz+0.2f),180f,0.72f,8.2f);
     Box("Banner",c+new Vector3(b.x,2.55f,-fz-0.12f),new Vector3(9f,1.25f,0.08f),b.col,t);
     Sign(t,b.txt,c+new Vector3(b.x,2.55f,-fz-0.2f),0f,0.72f,8.2f); }
   foreach(float sx in new[]{-1f,1f}) foreach(float sz in new[]{-1f,1f}){
     Vector3 p=c+new Vector3(sx*(fx+1.6f),0,sz*(fz+1.6f));
     Cyl("FloodPost",p+Vector3.up*4.2f,0.22f,8.4f,Steel,t,true);
     Box("FloodHead",p+Vector3.up*8.6f,new Vector3(1.7f,0.8f,0.3f),Navy,t)
       .transform.LookAt(c+Vector3.up*1f);
     for(int i=0;i<3;i++) Prim("FloodLamp",PrimitiveType.Sphere,
       p+Vector3.up*8.6f+new Vector3((i-1)*0.5f,0,0),Vector3.one*0.34f,Glow,t); }
   // benches + tea cart + scoreboard by the gate
   foreach(float bx in new[]{-9f,9f}){
     Box("Bench",c+new Vector3(bx,0.55f,fz+2.2f),new Vector3(5f,0.16f,0.7f),Wood,t,true);
     Box("BenchBack",c+new Vector3(bx,1.05f,fz+2.55f),new Vector3(5f,0.7f,0.12f),Wood,t);
     foreach(float lx in new[]{-2.1f,2.1f})
       Box("BenchLeg",c+new Vector3(bx+lx,0.28f,fz+2.2f),new Vector3(0.18f,0.55f,0.6f),Steel,t); }
   Box("TeaCart",Gate+new Vector3(-7.5f,0.75f,2.6f),new Vector3(2.2f,1.1f,1.2f),Teal,t,true);
   Cyl("TeaUrn",Gate+new Vector3(-7.9f,1.65f,2.6f),0.55f,0.75f,Steel,t);
   Cyl("TeaUmbrella",Gate+new Vector3(-7.5f,2.9f,2.6f),3.4f,0.5f,Orange,t);
   Sign(t,"شاي وكورة",Gate+new Vector3(-7.5f,0.8f,3.25f),180f,0.42f,2f);
   Box("ScoreBoard",c+new Vector3(0,3.1f,-fz-1.4f),new Vector3(8.6f,2.2f,0.3f),Navy,t);
   Sign(t,"الحارة × الضيوف",c+new Vector3(0,3.55f,-fz-1.22f),180f,0.62f,7.6f);
   Sign(t,"ملعب الحارة",c+new Vector3(0,2.55f,-fz-1.22f),180f,0.5f,6f);
   // bike bay ON THE ASPHALT of the south road (z -317.4, road -319..-305)
   foreach(float lx in new[]{-112.5f,-105.5f})
     Box("BikeBayLine",new Vector3(lx,0.06f,-317.4f),new Vector3(0.18f,0.03f,3.2f),White,t);
   foreach(float lz in new[]{-319f,-315.8f})
     Box("BikeBayLine",new Vector3(-109f,0.06f,lz),new Vector3(7.2f,0.03f,0.18f),White,t);
   StaticCombiner.Combine(t,"FootballPitchMerged",
     tr=>tr.name=="SignText"||tr.name.Contains("FenceMesh")); }
  void BuildGoal(Transform t,float sx){
   Vector3 g=Centre+new Vector3(sx*HalfLen,0,0);
   foreach(float pz in new[]{-3.4f,3.4f})
     Cyl("GoalPost",g+new Vector3(0,1.25f,pz),0.16f,2.5f,White,t,true);
   var bar=Cyl("GoalBar",g+new Vector3(0,2.5f,0),0.16f,6.96f,White,t,true);
   bar.transform.localRotation=Quaternion.Euler(90f,0,0);
   var net=new Color(.95f,.95f,.92f,0.07f);
   Box("GoalNetBack",g+new Vector3(sx*1.5f,1.25f,0),new Vector3(0.06f,2.5f,6.8f),net,t,true).GetComponent<Renderer>().enabled=false;
   Box("GoalNetTop",g+new Vector3(sx*0.75f,2.52f,0),new Vector3(1.5f,0.06f,6.8f),net,t).GetComponent<Renderer>().enabled=false;
   foreach(float pz in new[]{-3.4f,3.4f})
     Box("GoalNetSide",g+new Vector3(sx*0.75f,1.25f,pz),new Vector3(1.5f,2.5f,0.06f),net,t).GetComponent<Renderer>().enabled=false;
   for(int i=0;i<7;i++) Box("NetLine",g+new Vector3(sx*1.5f,1.25f,-3f+i*1f),
     new Vector3(0.03f,2.5f,0.03f),White,t);
   for(int i=0;i<4;i++) Box("NetLine",g+new Vector3(sx*1.5f,0.4f+i*0.6f,0),
     new Vector3(0.03f,0.03f,6.8f),White,t);
   foreach(float pz in new[]{-3.4f,3.4f}){ // red-white post stripes
     Cyl("PostStripe",g+new Vector3(0,0.55f,pz),0.19f,0.5f,Red,t);
     Cyl("PostStripe",g+new Vector3(0,1.65f,pz),0.19f,0.5f,Red,t); } }
  void BuildBall(){
   var go=GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name="Football";
   // root-level rigidbody: a child rigidbody's transform never synced
   // back under Physics.Simulate in tests (ball froze at the spot)
   go.transform.SetParent(null,false);
   go.transform.localScale=Vector3.one*0.44f;
   go.GetComponent<Renderer>().sharedMaterial=Mat(White);
   // black patches so spin reads
   for(int i=0;i<6;i++){ float a=i/6f*Mathf.PI*2f;
     var p=Prim("BallPatch",PrimitiveType.Sphere,
       new Vector3(Mathf.Cos(a)*0.46f,(i%2==0?0.28f:-0.28f),Mathf.Sin(a)*0.46f),
       Vector3.one*0.42f,Navy,go.transform); p.transform.localPosition=
       new Vector3(Mathf.Cos(a)*0.46f,(i%2==0?0.28f:-0.28f),Mathf.Sin(a)*0.46f); }
   ball=go.transform;
   ballRb=go.AddComponent<Rigidbody>(); ballRb.mass=0.45f;
   ballRb.isKinematic=true; // arcade ball physics integrated in StepBall
   // (runtime rigidbody never advanced under manual Physics.Simulate in
   // batch tests; manual integration is deterministic everywhere)
   var col=go.GetComponent<SphereCollider>(); col.isTrigger=true;
   col.material=new PhysicsMaterial("Ball"){bounciness=0.62f,
     dynamicFriction=0.45f,staticFriction=0.5f,
     bounceCombine=PhysicsMaterialCombine.Maximum}; }
  Actor MakeActor(string name,int team,Vector3 home,bool keeper,float speed){
   var go=new GameObject(name); go.transform.SetParent(transform,false);
   go.transform.position=home+Vector3.up*0.9f;
   PedestrianVariants.Build(go); // ready-model character only
   // team kit tint: cloth -> red (us) / blue (them), keeper orange/green
   Color kit=keeper?(team==0?Orange:new Color(.15f,.65f,.30f))
                    :(team==0?Red:Blue);
   foreach(var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
     var ms=r.sharedMaterials;
     for(int i=0;i<ms.Length;i++){ if(!ms[i])continue; string n=ms[i].name;
       if(n.StartsWith("Skin")||n.StartsWith("Hair")||n.StartsWith("Eye"))continue;
       var m=new Material(ms[i]); m.color=kit;
       if(m.HasProperty("_Color"))m.SetColor("_Color",kit);
       ms[i]=m; }
     r.sharedMaterials=ms; }
   var ring=Cyl("TeamRing",new Vector3(0,-0.82f,0),1.05f,0.05f,
     new Color(kit.r,kit.g,kit.b,0.55f),go.transform);
   ring.transform.localPosition=new Vector3(0,-0.82f,0);
   var a=new Actor{t=go.transform,team=team,home=home,speed=speed,keeper=keeper,
     anim=go.GetComponentInChildren<Animator>()};
   actors.Add(a); return a; }
  void BuildActors(){
   Vector3 c=Centre;
   MakeActor("Mate1",0,c+new Vector3(-9f,0,-6f),false,4.6f);
   MakeActor("Mate2",0,c+new Vector3(-13f,0,6f),false,4.4f);
   MakeActor("OurKeeper",0,c+new Vector3(-HalfLen+1.2f,0,0),true,4.2f);
   MakeActor("Opp1",1,c+new Vector3(9f,0,5f),false,4.7f);
   MakeActor("Opp2",1,c+new Vector3(13f,0,-6f),false,4.5f);
   penKeeper=MakeActor("TheirKeeper",1,c+new Vector3(HalfLen-0.6f,0,0),true,4.6f); }
  void BuildCrowd(){
   // families behind the cage: ready models, kids on shoulders row
   var rng=new System.Random(60);
   for(int i=0;i<22;i++){
     float side=i%2==0?1f:-1f;
     float x=Centre.x-19f+(i/2)*3.6f+(float)rng.NextDouble()*1.4f;
     float z=Centre.z+side*(HalfWid+4.6f+(i%3)*0.9f);
     var go=new GameObject("PitchFamily"+i); go.transform.SetParent(transform,false);
     go.transform.position=new Vector3(x,0.9f,z);
     go.transform.rotation=Quaternion.Euler(0,side>0?180f:0f,0);
     PedestrianVariants.Build(go); CrowdCount++;
     crowd.Add(go.transform); crowdBaseY.Add(0.9f); }
   // coach by the gate
   var coach=new GameObject("CoachHamada"); coach.transform.SetParent(transform,false);
   coach.transform.position=Gate+new Vector3(-3.4f,0.9f,-1.6f);
   coach.transform.rotation=Quaternion.Euler(0,160f,0);
   PedestrianVariants.Build(coach); CrowdCount++; coachT=coach.transform; }
  void BuildHud(){
   Canvas rootCanvas=null;
   foreach(var cv in FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))
     if(cv.name=="Canvas"){ rootCanvas=cv; break; }
   if(!rootCanvas) return;
   hudStrip=new GameObject("FootballHudStrip");
   hudStrip.transform.SetParent(rootCanvas.transform,false);
   var rt=hudStrip.AddComponent<RectTransform>();
   rt.anchorMin=rt.anchorMax=new Vector2(.5f,1f); rt.pivot=new Vector2(.5f,1f);
   rt.anchoredPosition=new Vector2(0,-86); rt.sizeDelta=new Vector2(760,56);
   var img=hudStrip.AddComponent<Image>(); img.sprite=Bootstrap.RoundedSprite;
   img.type=Image.Type.Sliced; img.color=new Color(.05f,.09f,.19f,.93f);
   img.raycastTarget=false;
   hudText=Bootstrap.Txt(hudStrip.transform,"",25,new Vector2(.5f,.5f),Vector2.zero,Cream);
   hudText.rectTransform.sizeDelta=new Vector2(740,50); hudText.raycastTarget=false;
   hudStrip.SetActive(false);
   // touch action row (bottom centre, clear of joystick/pedals corners)
   touchRow=new GameObject("FootballTouchRow");
   touchRow.transform.SetParent(rootCanvas.transform,false);
   var trt=touchRow.AddComponent<RectTransform>();
   trt.anchorMin=trt.anchorMax=new Vector2(.5f,0f); trt.pivot=new Vector2(.5f,0f);
   trt.anchoredPosition=new Vector2(0,70); trt.sizeDelta=new Vector2(560,84);
   (string label,System.Action act)[] btns={
     ("◀ تصويب",()=>aimZ=Mathf.Clamp(aimZ-0.7f,-3.1f,3.1f)),
     ("⚽ شوط",()=>Shoot()),
     ("تمريرة",()=>Pass()),
     ("تصويب ▶",()=>aimZ=Mathf.Clamp(aimZ+0.7f,-3.1f,3.1f)),
     ("خروج",()=>EndMode(true))};
   for(int i=0;i<btns.Length;i++){
     var b=new GameObject("FootballBtn"+i); b.transform.SetParent(touchRow.transform,false);
     var brt=b.AddComponent<RectTransform>();
     brt.anchorMin=brt.anchorMax=new Vector2(.5f,.5f); brt.pivot=new Vector2(.5f,.5f);
     brt.anchoredPosition=new Vector2(-224f+i*112f,0); brt.sizeDelta=new Vector2(104,76);
     var bi=b.AddComponent<Image>(); bi.sprite=Bootstrap.RoundedSprite;
     bi.type=Image.Type.Sliced;
     bi.color=i==1?Orange:new Color(.07f,.13f,.28f,.92f);
     var btn=b.AddComponent<Button>(); var act=btns[i].act;
     btn.onClick.AddListener(()=>act());
     var tx=Bootstrap.Txt(b.transform,btns[i].label,22,new Vector2(.5f,.5f),Vector2.zero,White);
     tx.rectTransform.sizeDelta=new Vector2(100,70); tx.raycastTarget=false; }
   touchRow.SetActive(false); }
  // ---------- flow ----------
  void TalkCoach(){
   var d=SaveSystem.Data;
   Toast(d.footballWins>0
     ? $"كابتن حمادة: بطل الحارة! كسبت {d.footballWins} ماتش وسجلت {d.footballGoals} جون ⚽ الحاج محمود بيقولك القهوة عليّا"
     : "كابتن حمادة: أهلاً يا كابتن! الحاج محمود قال إنك سريع… ورّينا سرعتك في الملعب، بلنتيات ولا ماتش؟ ⚽");
   if(AudioManager.I)AudioManager.I.Click(); }
  bool CanStart(){
   if(Mode!="idle") return false;
   if(player&&player.Riding){ Toast("انزل من الموتوسيكل الأول (F) 🏍️"); return false; }
   return true; }
  void ParkBike(){
   if(!player||!player.bike) return;
   if(Vector3.Distance(player.bike.transform.position,BikeBay)>110f) return;
   var bike=player.bike; var rb=bike.GetComponent<Rigidbody>();
   bike.transform.position=BikeBay; bike.transform.rotation=Quaternion.Euler(0f,90f,0f);
   if(rb){ rb.position=BikeBay; rb.linearVelocity=Vector3.zero; rb.angularVelocity=Vector3.zero; } }
  public bool StartPenalty(){
   if(!CanStart()) return false;
   Mode="penalty"; SetVisible(true); PenTaken=0; PenScored=0; ParkBike(); ShowHud(true);
   SetupPenalty();
   Toast("ضربات جزاء ⚽ صوّب بـ A/D أو الأسهم، ودوس مسافة أو زرار الشوط");
   if(AudioManager.I)AudioManager.I.Click(); return true; }
  void SetupPenalty(){
   aimZ=0f; charge=0f; penBallOut=false; penResolved=false; keeperT=0f;
   Vector3 spot=Centre+new Vector3(HalfLen-7f,0.45f,0);
   PlaceBall(spot);
   if(player){ player.transform.position=Centre+new Vector3(HalfLen-10.5f,0.2f,0);
     player.transform.rotation=Quaternion.Euler(0,90f,0);
     if(player.Rig)player.Rig.Snap(); }
   if(penKeeper!=null) penKeeper.t.position=Centre+new Vector3(HalfLen-0.6f,0.9f,0);
   foreach(var a in actors) if(a!=penKeeper)
     a.t.position=a.home+Vector3.up*0.9f;
   RefreshHud(); }
  public bool StartMatch(){
   if(!CanStart()) return false;
   Mode="match"; SetVisible(true); ScoreUs=0; ScoreThem=0; MatchLeft=90f; ParkBike(); ShowHud(true);
   Kickoff(true);
   Toast("ماتش الحارة 🏆 إنت الأحمر — مسافة شوط، K تمريرة، واجري بالكورة");
   if(AudioManager.I)AudioManager.I.Click(); return true; }
  void Kickoff(bool ours){
   PlaceBall(Centre+Vector3.up*0.45f);
   foreach(var a in actors) a.t.position=a.home+Vector3.up*0.9f;
   if(player){ player.transform.position=Centre+new Vector3(ours?-2.2f:2.2f,0.2f,0);
     player.transform.rotation=Quaternion.Euler(0,ours?90f:-90f,0);
     if(player.Rig)player.Rig.Snap(); }
   RefreshHud(); }
  void PlaceBall(Vector3 p){
   if(!ball) return; ball.position=p;
   ballVel=Vector3.zero;
   if(ballRb)ballRb.position=p; }
  void PlaceIdle(){
   PlaceBall(Centre+Vector3.up*0.45f);
   foreach(var a in actors) a.t.position=a.home+Vector3.up*0.9f; }
  void ShowHud(bool on){
   if(hudStrip)hudStrip.SetActive(on);
   if(touchRow)touchRow.SetActive(on); }
  public void EndMode(bool announce){
   if(Mode=="idle") return;
   Mode="idle"; ShowHud(false); PlaceIdle();
   if(player){ player.transform.position=Gate+new Vector3(0,0.2f,2.2f);
     if(player.Rig)player.Rig.Snap(); }
   if(announce) Toast("خلصنا لعب ⚽ موتوسيكلك راكن على الأسفلت بره الملعب");
   SaveSystem.Save(); }
  void FinishPenalty(){
   int reward=PenScored*10+(PenScored>=4?30:0);
   var d=SaveSystem.Data; d.footballPens+=PenScored; d.footballGoals+=PenScored;
   if(reward>0){ EconomySystem.Earn(reward,"penalties"); EconomySystem.AddXp(10+PenScored*4); }
   cheerT=2.5f;
   Toast($"خلصت البلنتيات ⚽ سجلت {PenScored} من ٥ — كسبت {reward} ج.م");
   if(AudioManager.I)AudioManager.I.Cash();
   EndMode(false); }
  void FinishMatch(){
   var d=SaveSystem.Data;
   int reward=ScoreUs>ScoreThem?120:ScoreUs==ScoreThem?40:15;
   reward+=ScoreUs*10;
   if(ScoreUs>ScoreThem)d.footballWins++;
   d.footballGoals+=ScoreUs;
   EconomySystem.Earn(reward,"football match");
   EconomySystem.AddXp(ScoreUs>ScoreThem?35:15);
   cheerT=3f;
   Toast(ScoreUs>ScoreThem
     ? $"كسبنا {ScoreUs}-{ScoreThem} 🏆 أبطال الحارة! +{reward} ج.م"
     : ScoreUs==ScoreThem? $"تعادل {ScoreUs}-{ScoreThem} ⚽ +{reward} ج.م"
     : $"خسرنا {ScoreUs}-{ScoreThem} 😅 +{reward} ج.م — العب تاني يا كابتن");
   if(AudioManager.I)AudioManager.I.Cash();
   EndMode(false); }
  // ---------- actions ----------
  public bool Shoot(){
   if(Mode=="penalty") return ShootPenalty();
   if(Mode!="match"||!player) return false;
   Vector3 pp=player.transform.position;
   if(Vector3.Distance(pp,BallPos)>2.0f) return false;
   Vector3 goal=Centre+new Vector3(HalfLen,0.6f,Mathf.Clamp(aimZ,-3f,3f));
   Vector3 dir=(goal-BallPos); dir.y=0f;
   Kick(dir.normalized,13.5f,2.6f);
   Toast("شوطة! ⚽"); return true; }
  public bool ShootPenalty(){
   if(Mode!="penalty"||penBallOut) return false;
   penBallOut=true; penResolved=false; keeperT=0f;
   // keeper reads the aim with error: well-placed corners beat him
   float read=(Random.value<0.5f?-2.3f:2.3f)+Random.Range(-0.4f,0.4f);
   keeperDive=new Vector3(0,0,read); // keeper commits: wrong side = goal
   Vector3 target=Centre+new Vector3(HalfLen+0.8f,0.75f+Mathf.Abs(aimZ)*0.22f,aimZ);
   Vector3 dir=target-BallPos;
   Kick(dir.normalized,15.5f,dir.y*1.15f);
   return true; }
  public bool Pass(){
   if(Mode!="match"||!player) return false;
   if(Vector3.Distance(player.transform.position,BallPos)>2.0f) return false;
   Actor best=null; float bd=999f;
   foreach(var a in actors) if(a.team==0&&!a.keeper){
     float d=Vector3.Distance(a.t.position,BallPos);
     if(d<bd){ bd=d; best=a; } }
   if(best==null) return false;
   Vector3 dir=best.t.position-BallPos; dir.y=0f;
   Kick(dir.normalized,Mathf.Clamp(bd*0.95f,5f,11f),0.4f);
   Toast("تمريرة حلوة 👟"); return true; }
  void Kick(Vector3 dir,float power,float lift){
   ballVel=dir*power+Vector3.up*lift;
   if(AudioManager.I)AudioManager.I.Click(); }
  // ---------- update ----------
  void Update(){ Tick(Time.deltaTime); }
  public void DebugTick(float sec){ Tick(sec); }
  void Tick(float dt){
   // crowd idle bob / goal cheer
   cheerT=Mathf.Max(0f,cheerT-dt);
   float amp=cheerT>0f?0.34f:0.05f, fr=cheerT>0f?9f:2.2f;
   for(int i=0;i<crowd.Count;i++) if(crowd[i]){
     Vector3 p=crowd[i].position;
     p.y=crowdBaseY[i]+Mathf.Abs(Mathf.Sin(Time.time*fr+i*1.7f))*amp;
     crowd[i].position=p; }
   visT-=dt;
   if(visT<=0f){ visT=0.5f;
     var cam=Camera.main;
     Vector3 cp=cam?cam.transform.position:Centre;
     bool near=Mode!="idle"||Vector3.Distance(cp,Centre)<120f;
     SetVisible(near); }
   if(Mode=="idle") return;
   var kb=Keyboard.current;
   if(kb!=null){
     if(kb.aKey.isPressed||kb.leftArrowKey.isPressed)
       aimZ=Mathf.Clamp(aimZ-dt*4.2f,-3.1f,3.1f);
     if(kb.dKey.isPressed||kb.rightArrowKey.isPressed)
       aimZ=Mathf.Clamp(aimZ+dt*4.2f,-3.1f,3.1f);
     if(kb.spaceKey.wasPressedThisFrame||kb.jKey.wasPressedThisFrame) Shoot();
     if(kb.kKey.wasPressedThisFrame) Pass();
     if(kb.escapeKey.wasPressedThisFrame) EndMode(true); }
   StepBall(dt);
   if(Mode=="penalty") TickPenalty(dt);
   else if(Mode=="match") TickMatch(dt);
   RefreshHud(); }
  void StepBall(float dt){
   if(!ball||ballVel.sqrMagnitude<0.0001f) return;
   int steps=Mathf.Max(1,Mathf.CeilToInt(dt/0.008f));
   float h=dt/steps;
   for(int i=0;i<steps;i++){
     ballVel.y-=18f*h; // arcade gravity, snappier than 9.8 at this scale
     Vector3 p=ball.position+ballVel*h;
     float rest=0.36f; // pitch top + radius
     if(p.y<rest){ p.y=rest;
       if(ballVel.y<-1.2f) ballVel.y=-ballVel.y*0.55f; else ballVel.y=0f;
       float damp=Mathf.Exp(-1.15f*h); ballVel.x*=damp; ballVel.z*=damp;
       if(Mathf.Abs(ballVel.x)<0.12f)ballVel.x=0f;
       if(Mathf.Abs(ballVel.z)<0.12f)ballVel.z=0f; }
     // cage fence bounce (goal mouth lets the ball into the net)
     float fx=HalfLen+2.3f, fz=HalfWid+2.3f;
     bool inMouth=Mathf.Abs(p.z-Centre.z)<3.4f&&p.y<2.6f;
     float xLim=inMouth?HalfLen+1.25f:fx;
     if(Mathf.Abs(p.x-Centre.x)>xLim){ p.x=Centre.x+Mathf.Sign(p.x-Centre.x)*xLim;
       ballVel.x=-ballVel.x*0.55f; }
     if(Mathf.Abs(p.z-Centre.z)>fz){ p.z=Centre.z+Mathf.Sign(p.z-Centre.z)*fz;
       ballVel.z=-ballVel.z*0.55f; }
     // goal posts
     foreach(float sx in new[]{-1f,1f}) foreach(float pz in new[]{-3.4f,3.4f}){
       Vector3 post=Centre+new Vector3(sx*HalfLen,0,pz);
       Vector3 d=p-post; d.y=0f;
       if(d.magnitude<0.32f&&p.y<2.6f&&d.magnitude>0.001f){
         Vector3 n=d.normalized;
         ballVel-=1.6f*Vector3.Dot(ballVel,n)*n;
         p=post+n*0.32f+Vector3.up*p.y; } }
     ball.position=p;
     if(ballRb)ballRb.position=p;
     Vector3 flat=new Vector3(ballVel.x,0,ballVel.z);
     if(flat.magnitude>0.1f) ball.Rotate(Vector3.Cross(Vector3.up,flat.normalized),
       flat.magnitude*h/0.22f*Mathf.Rad2Deg,Space.World);
   } }
  void TickPenalty(float dt){
   if(penKeeper!=null&&penBallOut){ // dive
     keeperT+=dt;
     Vector3 baseP=Centre+new Vector3(HalfLen-0.6f,0.9f,0);
     float u=Mathf.Clamp01(keeperT/0.42f);
     penKeeper.t.position=baseP+keeperDive*u+Vector3.up*Mathf.Sin(u*Mathf.PI)*0.35f;
     penKeeper.t.rotation=Quaternion.Euler(0,-90f,keeperDive.z*16f*u);
     SetAnim(penKeeper,3f); }
   else if(penKeeper!=null){ // shuffle on the line
     penKeeper.t.position=Centre+new Vector3(HalfLen-0.6f,0.9f,
       Mathf.Sin(Time.time*2.4f)*0.8f);
     penKeeper.t.rotation=Quaternion.Euler(0,-90f,0);
     SetAnim(penKeeper,0.6f); }
   if(!penBallOut||penResolved) return;
   Vector3 bp=BallPos;
   bool crossed=bp.x>Centre.x+HalfLen+0.15f;
   bool stopped=ballVel.magnitude<0.6f&&keeperT>0.8f;
   if(crossed||stopped||keeperT>2.2f){
     penResolved=true; PenTaken++;
     bool goal=crossed&&Mathf.Abs(bp.z-Centre.z)<3.4f&&bp.y<2.6f
       &&Mathf.Abs(bp.z-(Centre.z+keeperDive.z))>0.9f;
     if(goal){ PenScored++; cheerT=2f; Toast("جووون! ⚽🎉"); }
     else Toast(crossed?"صدها الحارس! 🧤":"بره! 😅");
     if(PenTaken>=5){ phaseT=0f; FinishPenalty(); }
     else SetupPenalty(); } }
  void TickMatch(float dt){
   MatchLeft-=dt;
   if(MatchLeft<=0f){ MatchLeft=0f; FinishMatch(); return; }
   Vector3 bp=BallPos;
   // goal check
   if(Mathf.Abs(bp.x-Centre.x)>HalfLen+0.2f&&Mathf.Abs(bp.z-Centre.z)<3.4f&&bp.y<2.6f){
     if(bp.x>Centre.x){ ScoreUs++; cheerT=2.6f; Toast($"جووون للحارة! ⚽ {ScoreUs}-{ScoreThem}"); }
     else { ScoreThem++; Toast($"جون للضيوف 😅 {ScoreUs}-{ScoreThem}"); }
     if(AudioManager.I)AudioManager.I.Cash();
     Kickoff(bp.x<Centre.x); return; }
   // hero dribble: close ball rolls ahead of his run
   if(player&&!player.Riding){
     Vector3 pp=player.transform.position; pp.y=bp.y;
     float d=Vector3.Distance(pp,bp);
     if(d<1.05f){
       Vector3 fwd=player.transform.forward; fwd.y=0f;
       float sp=player.FootSpeed;
       if(sp>0.6f) ballVel=
         fwd.normalized*Mathf.Clamp(sp*1.35f,2.2f,7.5f)
         +Vector3.up*ballVel.y; } }
   // AI
   Actor nearestOpp=null,nearestMate=null; float ndO=999f,ndM=999f;
   foreach(var a in actors){ if(a.keeper)continue;
     float d=Vector3.Distance(a.t.position,bp);
     if(a.team==1&&d<ndO){ ndO=d; nearestOpp=a; }
     if(a.team==0&&d<ndM){ ndM=d; nearestMate=a; } }
   foreach(var a in actors){
     a.kickCd-=dt;
     Vector3 target;
     if(a.keeper){
       float gx=Centre.x+(a.team==0?-HalfLen+1.2f:HalfLen-1.2f);
       target=new Vector3(gx,0.9f,Centre.z+Mathf.Clamp((bp.z-Centre.z)*0.55f,-3f,3f));
       MoveActor(a,target,dt);
       a.t.rotation=Quaternion.Euler(0,a.team==0?90f:-90f,0);
       if(Vector3.Distance(a.t.position,bp)<1.5f&&a.kickCd<=0f){
         a.kickCd=1.2f;
         Vector3 clear=new Vector3(a.team==0?1f:-1f,0,Random.Range(-0.6f,0.6f));
         Kick(clear.normalized,11f,3.2f); Toast("الحارس شالها! 🧤"); }
       continue; }
     bool chaser=a==nearestOpp||(a==nearestMate&&
       (!player||Vector3.Distance(player.transform.position,bp)>6f));
     if(chaser) target=bp;
     else { // support / marking shape, shifted by ball x
       float shift=Mathf.Clamp((bp.x-Centre.x)*0.35f,-7f,7f);
       target=a.home+new Vector3(shift,0.9f,Mathf.Sin(Time.time*0.7f+a.home.z)*1.2f); }
     MoveActor(a,target,dt);
     float distBall=Vector3.Distance(a.t.position,bp);
     if(distBall<1.25f&&a.kickCd<=0f){
       a.kickCd=0.9f;
       if(a.team==1){ // opponent shoots or dribbles toward our goal
         if(bp.x<Centre.x-6f){
           Vector3 goal=Centre+new Vector3(-HalfLen,0.5f,Random.Range(-2.4f,2.4f));
           Vector3 dir=goal-bp; dir.y=0f; Kick(dir.normalized,12f,2.2f);
           Toast("شوطة للضيوف! 😬"); }
         else { Vector3 dir=new Vector3(-1f,0,Random.Range(-0.5f,0.5f));
           Kick(dir.normalized,6.5f,0.3f); } }
       else { // teammate: pass to hero or shoot if close
         if(bp.x>Centre.x+9f){
           Vector3 goal=Centre+new Vector3(HalfLen,0.5f,Random.Range(-2.6f,2.6f));
           Vector3 dir=goal-bp; dir.y=0f; Kick(dir.normalized,12.5f,2.4f);
           Toast("شوطة من زميلك! ⚽"); }
         else if(player){ Vector3 dir=player.transform.position-bp; dir.y=0f;
           Kick(dir.normalized,7.5f,0.3f); } } } }
   // keep ball inside the cage vertically sane
   if(ball&&ball.position.y<0.2f) ball.position=new Vector3(ball.position.x,0.22f,ball.position.z); }
  void MoveActor(Actor a,Vector3 target,float dt){
   Vector3 p=a.t.position; target.y=0.9f;
   Vector3 to=target-p; to.y=0f;
   float d=to.magnitude;
   if(d>0.35f){
     Vector3 step=to.normalized*Mathf.Min(d,a.speed*dt);
     a.t.position=p+step;
     a.t.rotation=Quaternion.RotateTowards(a.t.rotation,
       Quaternion.LookRotation(to.normalized),540f*dt);
     SetAnim(a,Mathf.Clamp01(d/4f)*3.2f); }
   else SetAnim(a,0f); }
  void SetAnim(Actor a,float speed){
   if(a.anim&&a.anim.isActiveAndEnabled) a.anim.SetFloat("Speed",speed); }
  void RefreshHud(){
   if(!hudText) return;
   string s=Mode=="penalty"
     ? $"⚽ ضربات جزاء — شوطة {Mathf.Min(PenTaken+1,5)} من ٥ • سجلت {PenScored} • صوّب A/D وشوط مسافة"
     : Mode=="match"
     ? $"🏆 الحارة {ScoreUs} - {ScoreThem} الضيوف • {Mathf.CeilToInt(MatchLeft)} ثانية • مسافة شوط K تمريرة"
     : "";
   if(hudText.text!=OjolEgypt.UI.ArabicShaper.Shape(s))
     hudText.text=OjolEgypt.UI.ArabicShaper.Shape(s); }
  static void Toast(string m){ if(UI.Toast.I) UI.Toast.I.Show(m); }
 }
}
