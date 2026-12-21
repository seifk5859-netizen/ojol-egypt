using System.Collections.Generic; using UnityEngine;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player; using OjolEgypt.UI;
namespace OjolEgypt.Systems {
 // Phase 8B: three more walk-in rooms in the Interiors primitive style --
 // ahwa (قهوة), pharmacy (صيدلية), workshop (ورشة) -- continuing the far-east
 // interior strip (home x=900, koshary x=970, these at 1040/1110/1180).
 // Build is via Start(); just set the player field (same wiring as Interiors).
 // Outside doors sit in front of the Bootstrap Shop_Ahwa / Shop_Pharmacy models
 // (x=30/46, z=18) and beside the ورشة عم حسن kiosk (-30,24; side door so it
 // never overlaps the existing bike-upgrade point at its marker). Doors use
 // InteractPoint (E / dwell, on-foot only) and teleport like Interiors.
 // Services: tea/coffee restore stamina cheaply, medicine restores more, and
 // workshop repair is half price -- so the repair Place is marked walkIn
 // (auto-trigger off) once the city exists, making the discount the real price
 // of walking in instead of a second charge after the marker already billed.
 // Static meshes combine per room by material; fans are the only movers and
 // Update allocates nothing (the place scan stops once it succeeds).
 public class ExtraInteriors : MonoBehaviour {
  public PlayerController player;
  public const int Rooms=3;
  public int RoomCount=>Rooms;
  public const int TeaCost=15, CoffeeCost=20, MedicineCost=40; // p221
  public const float RepairDiscount=0.5f; // half of EconomySystem.RepairCost
  public static readonly Vector3 AhwaAt=new Vector3(1040f,0,0);
  public static readonly Vector3 PharmacyAt=new Vector3(1110f,0,0);
  public static readonly Vector3 WorkshopAt=new Vector3(1180f,0,0);

  static readonly Dictionary<Color,Material> Mats=new Dictionary<Color,Material>();
  static Texture2D grainTex;
  static Material Mat(Color c){ if(!Mats.TryGetValue(c,out var m)){
   m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
   m.color=c;
   // bulbs / string lights / TV / ceiling panels emit (no extra real
   // lights: one point light per room), glass gets a reflective finish.
   bool glow=c==new Color(1f,.88f,.6f)||c==new Color(1f,.82f,.45f)||
             c==new Color(.3f,.6f,.35f)||c==new Color(.9f,.97f,1f)||c==new Color(.75f,.88f,1f);
   bool glass=c==new Color(.7f,.85f,.9f)||c==new Color(.75f,.88f,1f)||
              c==new Color(.65f,.82f,.88f);
      if(!grainTex){ grainTex=new Texture2D(256,256,TextureFormat.RGB24,true);
    var px=new Color[256*256]; var rng=new System.Random(200);
    for(int y=0;y<256;y++)for(int x=0;x<256;x++){
     float n=0.94f+0.06f*(float)rng.NextDouble();
     float blotch=0.98f+0.02f*Mathf.Sin(x*0.11f)*Mathf.Cos(y*0.09f);
     float v=n*blotch; px[y*256+x]=new Color(v,v*0.995f,v*0.985f); }
    grainTex.SetPixels(px); grainTex.Apply(true);
    grainTex.wrapMode=TextureWrapMode.Repeat; grainTex.anisoLevel=4; }
   bool shell=false; foreach(var sc in new[]{new Color(0.94f,0.87f,0.74f),new Color(0.48f,0.33f,0.21f),new Color(0.96f,0.91f,0.81f),new Color(0.72f,0.66f,0.58f),new Color(0.94f,0.87f,0.72f),new Color(0.52f,0.4f,0.29f),new Color(0.95f,0.97f,0.95f),new Color(0.7f,0.76f,0.74f),new Color(0.86f,0.83f,0.76f),new Color(0.4f,0.39f,0.37f),new Color(0.98f,0.94f,0.86f)}) if(c==sc) shell=true;
   if(shell) m.mainTexture=grainTex; // p200 grain on room shell only: textured mats skip vertex-colour baking, budget! m.mainTextureScale=new Vector2(2f,2f);
   if(glow){ m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",c*0.9f); }
   if(c==new Color(.98f,.94f,.86f)){ m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",c*0.32f); }
   if(m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness",glass?0.85f:0.15f); if(m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness",glass?0.85f:0.15f); // p59 built-in RP live prop
   if(m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness",glass?0.85f:0.15f);
   Mats[c]=m; } return m; }
  readonly List<Transform> fans=new List<Transform>();
  bool marked, built; float markTimer;

  void Update(){
   foreach(var f in fans) if(f) f.Rotate(0f,260f*Time.deltaTime,0f);
   if(marked) return; markTimer-=Time.deltaTime; if(markTimer>0f) return; markTimer=0.5f;
   var places=FindObjectsByType<Place>(FindObjectsSortMode.None); if(places.Length==0) return;
   foreach(var p in places) if(p.service=="repair") p.walkIn=true; // repair lives indoors now
   marked=true;
  }
  void Start(){
   if(built) return; built=true;
   CombineStatic(Room("AhwaInterior",AhwaAt,new Color(.94f,.87f,.72f),
     new Color(.52f,.40f,.29f),new Color(.18f,.42f,.33f)));
   CombineStatic(FurnishAhwa(AhwaAt));
   CombineStatic(Room("PharmacyInterior",PharmacyAt,new Color(.95f,.97f,.95f),
     new Color(.70f,.76f,.74f),new Color(.13f,.52f,.31f)));
   CombineStatic(FurnishPharmacy(PharmacyAt));
   CombineStatic(Room("WorkshopInterior",WorkshopAt,new Color(.86f,.83f,.76f),
     new Color(.40f,.39f,.37f),new Color(.30f,.34f,.42f)));
   CombineStatic(FurnishWorkshop(WorkshopAt));
   Door(new Vector3(30f,0,12.5f),AhwaAt+new Vector3(0,0.2f,-1.2f),"ادخل القهوة ☕",0f);
   Door(AhwaAt+new Vector3(0,0,-4.6f),new Vector3(30f,0.2f,8.5f),"اخرج للشارع 🚪",0f);
   Door(new Vector3(46f,0,12.5f),PharmacyAt+new Vector3(0,0.2f,-1.2f),"ادخل الصيدلية 💊",0f);
   Door(PharmacyAt+new Vector3(0,0,-4.6f),new Vector3(46f,0.2f,8.5f),"اخرج للشارع 🚪",0f);
   Door(new Vector3(-26.6f,0,24f),WorkshopAt+new Vector3(0,0.2f,-1.2f),"ادخل الورشة 🔧",90f);
   Door(WorkshopAt+new Vector3(0,0,-4.6f),new Vector3(-22.8f,0.2f,24f),"اخرج للشارع 🚪",0f);
   Point(AhwaAt+new Vector3(0,0,3.2f),"اطلب شاي بالنعناع (١٠ ج.م) 🍵",Tea);
   Point(AhwaAt+new Vector3(-3.6f,0,-0.5f),"اقعد اشرب قهوة (١٥ ج.م) ☕",Coffee);
   Point(PharmacyAt+new Vector3(0,0,3.2f),"اشتري دوا ومنشط (٣٠ ج.م) 💊",Medicine);
   Point(WorkshopAt+new Vector3(-2.6f,0,2.8f),"صلّح الموتوسيكل بنص التمن 🔧",Repair);
   Point(WorkshopAt+new Vector3(3.8f,0,-1.6f),"طوّر الموتوسيكل عند عم حسن 🔧",UpgradeBike);
   Point(WorkshopAt+new Vector3(0.6f,0,3.2f),"الجراج: اشتري وبدّل موتوسيكلات 🏍️",OpenGarage); // p230
   StaticCombiner.Combine(transform,"P58Interior",t=>t.name=="FanRotor"); // p58
  }

  // ---- services -------------------------------------------------------------
  void Tea()=>Drink(TeaCost,35f,"شاي بالنعناع على القهوة 🍵 طاقتك رجعت");
  void Coffee()=>Drink(CoffeeCost,50f,"قهوة مظبوطة ☕ فوقت على طول");
  void Drink(int cost,float stamina,string okMsg){
   var d=SaveSystem.Data;
   if(d.stamina>97f){ Toast2("طاقتك كاملة أصلاً، اقعد استمتع بالجو ☕"); return; }
   if(EconomySystem.Spend(cost)){ d.stamina=Mathf.Min(100f,d.stamina+stamina);
    SaveSystem.Save(); Toast2(okMsg+$" -{cost} ج.م"); Cash(); }
   else { Toast2($"معكش {cost} ج.م 😅"); Decline(); }
  }
  void Medicine(){
   var d=SaveSystem.Data;
   if(d.stamina>97f){ Toast2("انت زي الفل، مش محتاج دوا 💪"); return; }
   if(EconomySystem.Spend(MedicineCost)){ d.stamina=Mathf.Min(100f,d.stamina+65f);
    SaveSystem.Save(); Toast2($"خدت الدوا والفيتامينات 💊 نشاطك رجع -{MedicineCost} ج.م"); Cash(); }
   else { Toast2($"معكش {MedicineCost} ج.م للدوا 😅"); Decline(); }
  }
  void Repair(){
   var d=SaveSystem.Data;
   int full=EconomySystem.RepairCost(100f-d.bikeHealth);
   int cost=EconomySystem.RoundCash(full*RepairDiscount);
   if(d.bikeHealth>97f){ Toast2("الموتوسيكل سليم يا كابتن، مش محتاج تصليح 🔧"); return; }
   if(cost==0||EconomySystem.Spend(cost)){ d.bikeHealth=100f; SaveSystem.Save();
    Toast2(cost==0?"خدش بسيط، عم حسن صلّحه ببلاش 🔧"
                  :$"الموتوسيكل اتصلح عند عم حسن 🔧 -{cost} ج.م (نص التمن)"); Cash(); }
   else { Toast2($"التصليح هنا بـ{cost} ج.م بس، كمّل طلب وارجع 💪"); Decline(); }
  }
  void UpgradeBike(){ var d=SaveSystem.Data; int cost=EconomySystem.BikeUpgradeCost(d.bikeTier);
   if(cost<0){ Toast2("موتوسيكلك في أعلى مستوى 🏍️👑"); return; }
   if(EconomySystem.TryUpgradeBike()){
     Toast2($"موتوسيكل جديد! مستوى {d.bikeTier+1} 🏍️ -{cost} ج.م"); Cash(); }
   else { Toast2($"التطوير بـ{cost} ج.م، كمّل شوية طلبات وارجع 💪"); Decline(); } }
  void OpenGarage(){ if(Garage.I) Garage.I.Open(); }
  static void Toast2(string msg){ if(Toast.I) Toast.I.Show(msg); }
  static void Cash(){ if(AudioManager.I) AudioManager.I.Cash(); }
  static void Decline(){ if(AudioManager.I) AudioManager.I.Decline(); }

  // ---- doors / points ---------------------------------------------------------
  void Teleport(Vector3 to){
   if(!player) return; var cc=player.cc; bool was=cc&&cc.enabled;
   if(cc) cc.enabled=false; player.transform.position=to; if(cc) cc.enabled=was;
   if(AudioManager.I) AudioManager.I.Click();
  }
  void Door(Vector3 at,Vector3 to,string prompt,float rotY){
   var frame=new GameObject("Door"); frame.transform.SetParent(transform,false);
   frame.transform.position=at; frame.transform.rotation=Quaternion.Euler(0f,rotY,0f);
   Box(frame,"Post",new Vector3(-1f,1.3f,0),new Vector3(0.25f,2.6f,0.25f),new Color(.4f,.28f,.18f),false);
   Box(frame,"Post",new Vector3(1f,1.3f,0),new Vector3(0.25f,2.6f,0.25f),new Color(.4f,.28f,.18f),false);
   Box(frame,"Lintel",new Vector3(0,2.65f,0),new Vector3(2.3f,0.3f,0.3f),new Color(.4f,.28f,.18f),false);
   var ring=GameObject.CreatePrimitive(PrimitiveType.Cylinder); ring.name="DoorRing";
   ring.transform.SetParent(frame.transform,false); ring.transform.localPosition=new Vector3(0,0.06f,0);
   ring.transform.localScale=new Vector3(2.6f,0.1f,2.6f); Destroy(ring.GetComponent<Collider>());
   ring.GetComponent<Renderer>().sharedMaterial=Mat(new Color(1f,.8f,.15f));
   Point(at,prompt,()=>Teleport(to));
  }
  void Point(Vector3 at,string prompt,System.Action use){
   var go=new GameObject("Interact"); go.transform.SetParent(transform,false); go.transform.position=at;
   var ip=go.AddComponent<InteractPoint>(); ip.prompt=prompt; ip.onUse=use; ip.player=player;
  }

  // ---- room shell (Interiors.Room, same dimensions/colliders) -----------------
  GameObject Room(string name,Vector3 at,Color wall,Color floor,Color band){
   var r=new GameObject(name); r.transform.SetParent(transform,false); r.transform.position=at;
   Box(r,"Floor",new Vector3(0,-0.1f,0),new Vector3(12f,0.2f,10f),floor,true);
   for(int i=0;i<5;i++) Box(r,"FloorStrip",new Vector3(-4.8f+i*2.4f,0.012f,0),new Vector3(0.14f,0.025f,10f),
       new Color(floor.r*0.75f,floor.g*0.75f,floor.b*0.75f),false);
   // tiled floor pattern: band-colour border, dark inner border, corner
   // diamonds and a centre medallion (flat inlay boxes, combined as usual)
   var floorDark=new Color(floor.r*0.75f,floor.g*0.75f,floor.b*0.75f);
   foreach(float sd in new[]{-1f,1f}){
    Box(r,"FloorBorder",new Vector3(0,0.03f,sd*4.35f),new Vector3(11.3f,0.035f,0.42f),band,false);
    Box(r,"FloorBorder",new Vector3(sd*5.35f,0.03f,0),new Vector3(0.42f,0.035f,9.3f),band,false);
    Box(r,"FloorBorderIn",new Vector3(0,0.032f,sd*3.95f),new Vector3(10.5f,0.035f,0.16f),floorDark,false);
    Box(r,"FloorBorderIn",new Vector3(sd*4.95f,0.032f,0),new Vector3(0.16f,0.035f,8.5f),floorDark,false);
    foreach(float sz in new[]{-1f,1f}){
     var dia=Box(r,"FloorDiamond",new Vector3(sd*5.35f,0.035f,sz*4.35f),
         new Vector3(0.62f,0.04f,0.62f),Color.white,false);
     dia.transform.localRotation=Quaternion.Euler(0f,45f,0f);
    }
   }
   var med=Box(r,"FloorMedallion",new Vector3(0,0.028f,0),new Vector3(1.7f,0.03f,1.7f),band,false);
   med.transform.localRotation=Quaternion.Euler(0f,45f,0f);
   var medIn=Box(r,"FloorMedallionIn",new Vector3(0,0.034f,0),new Vector3(1.05f,0.03f,1.05f),floorDark,false);
   medIn.transform.localRotation=Quaternion.Euler(0f,45f,0f);
   Box(r,"Ceiling",new Vector3(0,3.32f,0),new Vector3(12.4f,0.24f,10.4f),new Color(.98f,.94f,.86f),true);
   Box(r,"RoofSlab",new Vector3(0,3.56f,0),new Vector3(12.9f,0.24f,10.9f),new Color(.62f,.42f,.32f),false);
   Box(r,"Parapet",new Vector3(0,3.95f,-5.25f),new Vector3(12.9f,0.55f,0.3f),wall,false);
   Box(r,"Parapet",new Vector3(0,3.95f,5.25f),new Vector3(12.9f,0.55f,0.3f),wall,false);
   Box(r,"Parapet",new Vector3(-6.3f,3.95f,0),new Vector3(0.3f,0.55f,10.9f),wall,false);
   Box(r,"Parapet",new Vector3(6.3f,3.95f,0),new Vector3(0.3f,0.55f,10.9f),wall,false);
   Cyl(r,"RoofTank",new Vector3(4.2f,4.55f,3.2f),2.1f,1.7f,new Color(.16f,.16f,.19f));
   Box(r,"RoofDish",new Vector3(-4.4f,4.15f,-3.4f),new Vector3(1.4f,0.14f,1.4f),new Color(.85f,.85f,.87f),false);
   foreach(float bx in new[]{-4f,0f,4f})
    Box(r,"Beam",new Vector3(bx,3.16f,0),new Vector3(0.15f,0.13f,10f),new Color(.65f,.5f,.35f),false);
   Box(r,"WallBand",new Vector3(0,0.55f,4.82f),new Vector3(12f,1.1f,0.08f),band,false);
   Box(r,"WallBand",new Vector3(-5.82f,0.55f,0),new Vector3(0.08f,1.1f,10f),band,false);
   Box(r,"WallBand",new Vector3(5.82f,0.55f,0),new Vector3(0.08f,1.1f,10f),band,false);
   Box(r,"Cornice",new Vector3(0,3.02f,4.82f),new Vector3(12f,0.18f,0.1f),Color.white,false);
   Box(r,"Skirting",new Vector3(0,0.09f,4.83f),new Vector3(12f,0.18f,0.07f),new Color(.4f,.3f,.2f),false);
   // two-tone band wraps the front wall too (either side of the door), with
   // a white chair rail on top of the band all round the room
   foreach(float sd in new[]{-1f,1f}){
    Box(r,"WallBandF",new Vector3(sd*3.6f,0.55f,-4.82f),new Vector3(4.8f,1.1f,0.08f),band,false);
    Box(r,"ChairRail",new Vector3(sd*3.6f,1.14f,-4.8f),new Vector3(4.8f,0.09f,0.1f),Color.white,false);
    Box(r,"ChairRail",new Vector3(sd*5.8f,1.14f,0),new Vector3(0.1f,0.09f,10f),Color.white,false);
   }
   Box(r,"ChairRail",new Vector3(0,1.14f,4.8f),new Vector3(12f,0.09f,0.1f),Color.white,false);
   // framed pictures either side of the door + corner wall sconces
   // (emissive bulbs only; the room keeps its single point light)
   foreach(float sd in new[]{-1f,1f}){
    Box(r,"PictureFrame",new Vector3(sd*3.6f,2.35f,-4.82f),new Vector3(1.5f,1.05f,0.07f),
        new Color(.45f,.32f,.20f),false);
    Box(r,"PictureArt",new Vector3(sd*3.6f,2.35f,-4.77f),new Vector3(1.28f,0.84f,0.05f),
        sd<0?new Color(.2f,.5f,.75f):new Color(.85f,.55f,.15f),false);
    Box(r,"PictureArtIn",new Vector3(sd*3.6f,2.28f,-4.73f),new Vector3(0.7f,0.42f,0.04f),
        sd<0?new Color(.85f,.55f,.15f):new Color(.25f,.55f,.45f),false);
   }
   foreach(var sc in new[]{new Vector3(-5.78f,2.5f,-4.3f),new Vector3(5.78f,2.5f,4.3f)}){
    float inward=sc.x<0?1f:-1f;
    Box(r,"SconceArm",sc+new Vector3(inward*0.16f,-0.12f,0),new Vector3(0.34f,0.07f,0.07f),
        new Color(.35f,.35f,.37f),false);
    Cyl(r,"SconceShade",sc+new Vector3(inward*0.34f,0.02f,0),0.36f,0.14f,band);
    var sb=GameObject.CreatePrimitive(PrimitiveType.Sphere); sb.name="SconceBulb";
    sb.transform.SetParent(r.transform,false);
    sb.transform.localPosition=sc+new Vector3(inward*0.34f,-0.16f,0);
    sb.transform.localScale=Vector3.one*0.22f; Destroy(sb.GetComponent<Collider>());
    sb.GetComponent<Renderer>().sharedMaterial=Mat(new Color(1f,.88f,.6f));
   }
   Box(r,"WallBack",new Vector3(0,1.6f,5f),new Vector3(12f,3.2f,0.3f),wall,true);
   Box(r,"WallL",new Vector3(-6f,1.6f,0),new Vector3(0.3f,3.2f,10f),wall,true);
   Box(r,"WallR",new Vector3(6f,1.6f,0),new Vector3(0.3f,3.2f,10f),wall,true);
   Box(r,"WallFL",new Vector3(-3.6f,1.6f,-5f),new Vector3(4.8f,3.2f,0.3f),wall,true);
   Box(r,"WallFR",new Vector3(3.6f,1.6f,-5f),new Vector3(4.8f,3.2f,0.3f),wall,true);
   Box(r,"WallTop",new Vector3(0,2.9f,-5f),new Vector3(2.4f,0.6f,0.3f),wall,true);
   foreach(float wx in new[]{-3f,3f}){
    Box(r,"WinFrame",new Vector3(wx,1.9f,4.8f),new Vector3(2.45f,1.55f,0.1f),new Color(.45f,.32f,.20f),false);
    Box(r,"Window",new Vector3(wx,1.9f,4.76f),new Vector3(2.2f,1.3f,0.12f),new Color(.75f,.88f,1f),false);
    Box(r,"WinBar",new Vector3(wx,1.9f,4.7f),new Vector3(0.09f,1.3f,0.06f),new Color(.45f,.32f,.20f),false);
    Box(r,"Curtain",new Vector3(wx-1.05f,1.95f,4.62f),new Vector3(0.5f,1.7f,0.1f),new Color(.72f,.30f,.32f),false);
    Box(r,"Curtain",new Vector3(wx+1.05f,1.95f,4.62f),new Vector3(0.5f,1.7f,0.1f),new Color(.72f,.30f,.32f),false);
    Box(r,"Sill",new Vector3(wx,1.08f,4.68f),new Vector3(2.6f,0.12f,0.3f),Color.white,false);
   }
   var leaf=Box(r,"DoorLeaf",new Vector3(-1.75f,1.25f,-4.55f),new Vector3(1.15f,2.5f,0.09f),new Color(.42f,.30f,.18f),false);
   leaf.transform.localRotation=Quaternion.Euler(0f,38f,0f);
   var clock=Cyl(r,"Clock",new Vector3(0,2.55f,4.78f),0.85f,0.09f,Color.white);
   clock.transform.localRotation=Quaternion.Euler(90f,0f,0f);
   Box(r,"WallAC",new Vector3(0,2.72f,-4.7f),new Vector3(1.9f,0.62f,0.4f),new Color(.88f,.88f,.86f),false);
   CeilingFan(at);
   var lamp=new GameObject("RoomLight"); lamp.transform.SetParent(r.transform,false);
   lamp.transform.localPosition=new Vector3(0,2.9f,0);
   var li=lamp.AddComponent<Light>(); li.type=LightType.Point; li.range=17f; li.intensity=2.35f;
   li.color=new Color(1f,.84f,.62f); li.shadows=LightShadows.None;
   var fill=new GameObject("RoomFill"); fill.transform.SetParent(r.transform,false);
   fill.transform.localPosition=new Vector3(0,2.35f,-3.6f);
   var fl=fill.AddComponent<Light>(); fl.type=LightType.Point; fl.range=11f;
   fl.intensity=0.85f; fl.color=new Color(1f,.9f,.74f); fl.shadows=LightShadows.None;
   return r;
  }
  void CeilingFan(Vector3 at){
   var root=new GameObject("CeilingFan"); root.transform.SetParent(transform,false);
   root.transform.position=at+new Vector3(0,3.2f,0);
   Cyl(root,"FanRod",new Vector3(0,-0.18f,0),0.09f,0.36f,new Color(.35f,.35f,.37f));
   var rotor=new GameObject("FanRotor"); rotor.transform.SetParent(root.transform,false);
   rotor.transform.localPosition=new Vector3(0,-0.4f,0);
   Cyl(rotor,"FanHub",Vector3.zero,0.42f,0.22f,new Color(.75f,.72f,.68f));
   for(int b=0;b<3;b++){ float a=b*120f*Mathf.Deg2Rad;
    var blade=Box(rotor,"FanBlade",new Vector3(Mathf.Cos(a)*0.95f,0,Mathf.Sin(a)*0.95f),
        new Vector3(1.55f,0.05f,0.42f),new Color(.82f,.78f,.72f),false);
    blade.transform.localRotation=Quaternion.Euler(0f,-a*Mathf.Rad2Deg,7f); }
   fans.Add(rotor.transform);
  }

  // ---- furnishing -------------------------------------------------------------
  GameObject FurnishAhwa(Vector3 at){
   var r=new GameObject("AhwaFurniture"); r.transform.SetParent(transform,false); r.transform.position=at;
   Box(r,"Counter",new Vector3(0,0.55f,4.1f),new Vector3(7f,1.1f,1.1f),new Color(.45f,.30f,.18f),true);
   Box(r,"CounterTop",new Vector3(0,1.16f,4.1f),new Vector3(7.3f,0.12f,1.35f),new Color(.85f,.82f,.78f),false);
   Box(r,"BackShelf",new Vector3(0,2.15f,4.75f),new Vector3(6.4f,0.09f,0.45f),new Color(.5f,.36f,.22f),false);
   var jarC=new[]{new Color(.80f,.58f,.30f),new Color(.64f,.34f,.24f),new Color(.45f,.62f,.40f),new Color(.86f,.76f,.54f)};
   for(int j=0;j<8;j++) Cyl(r,"Jar",new Vector3(-2.8f+j*0.8f,2.45f,4.75f),0.42f,0.52f,jarC[j%jarC.Length]);
   // برّاد الشاي على البوتاجاز + كوبايات شاي
   Box(r,"Stove",new Vector3(2.2f,1.32f,4.1f),new Vector3(1.1f,0.22f,0.9f),new Color(.25f,.25f,.28f),false);
   Cyl(r,"Kettle",new Vector3(2.2f,1.68f,4.1f),0.62f,0.52f,new Color(.75f,.77f,.8f));
   Sph(r,"KettleLid",new Vector3(2.2f,1.98f,4.1f),Vector3.one*0.34f,new Color(.6f,.62f,.65f));
   var spout=Cyl(r,"KettleSpout",new Vector3(1.82f,1.78f,4.1f),0.14f,0.55f,new Color(.75f,.77f,.8f));
   spout.transform.localRotation=Quaternion.Euler(0f,0f,55f);
   for(int g=0;g<4;g++) Cyl(r,"TeaGlass",new Vector3(-1.6f+g*0.55f,1.36f,3.85f),0.2f,0.28f,
       new Color(.85f,.45f,.12f)); // شاي تقيل
   Cyl(r,"SugarBowl",new Vector3(-0.2f,1.32f,4.3f),0.42f,0.22f,Color.white);
   Box(r,"MenuBoard",new Vector3(-4.6f,2.1f,4.8f),new Vector3(2.2f,1.2f,0.1f),new Color(.15f,.25f,.2f),false);
   // ترابيزات رخام وكراسي قهوة + شيشة + دومينو
   float[] tx={-3.6f,0f,3.6f};
   for(int i=0;i<3;i++){
    Cyl(r,"AhwaTable",new Vector3(tx[i],0.72f,-0.5f),1.25f,0.09f,new Color(.88f,.86f,.82f));
    Cyl(r,"TableLeg",new Vector3(tx[i],0.36f,-0.5f),0.16f,0.72f,new Color(.3f,.3f,.32f));
    foreach(float s in new[]{-1f,1f}){
     Box(r,"ChairSeat",new Vector3(tx[i]+s*1.05f,0.46f,-0.5f),new Vector3(0.55f,0.09f,0.55f),
         new Color(.55f,.38f,.22f),false);
     Box(r,"ChairBack",new Vector3(tx[i]+s*1.32f,0.85f,-0.5f),new Vector3(0.09f,0.85f,0.55f),
         new Color(.55f,.38f,.22f),false);
     Box(r,"ChairLegs",new Vector3(tx[i]+s*1.05f,0.22f,-0.5f),new Vector3(0.45f,0.44f,0.45f),
         new Color(.42f,.30f,.18f),false);
    }
    Cyl(r,"TeaOnTable",new Vector3(tx[i]+0.3f,0.9f,-0.3f),0.2f,0.28f,new Color(.85f,.45f,.12f));
   }
   for(int dmn=0;dmn<5;dmn++) Box(r,"Domino",new Vector3(-0.35f+dmn*0.18f,0.8f,-0.75f),
       new Vector3(0.14f,0.04f,0.28f),Color.white,false);
   // شيشة جنب الترابيزة اللي في النص
   Cyl(r,"ShishaBase",new Vector3(1.15f,0.32f,-0.5f),0.42f,0.64f,new Color(.2f,.45f,.75f));
   Cyl(r,"ShishaStem",new Vector3(1.15f,0.95f,-0.5f),0.09f,0.75f,new Color(.7f,.72f,.75f));
   Cyl(r,"ShishaTray",new Vector3(1.15f,1.18f,-0.5f),0.5f,0.05f,new Color(.6f,.62f,.65f));
   Sph(r,"ShishaHead",new Vector3(1.15f,1.42f,-0.5f),Vector3.one*0.3f,new Color(.65f,.35f,.22f));
   var hose=Cyl(r,"ShishaHose",new Vector3(0.82f,0.75f,-0.5f),0.07f,0.95f,new Color(.7f,.2f,.2f));
   hose.transform.localRotation=Quaternion.Euler(0f,0f,38f);
   Box(r,"Bench",new Vector3(-5.35f,0.45f,-1.5f),new Vector3(0.9f,0.9f,4.4f),new Color(.25f,.45f,.35f),true);
   Box(r,"TV",new Vector3(5.78f,2.15f,0.5f),new Vector3(0.14f,1.25f,2.3f),new Color(.08f,.1f,.14f),false);
   Box(r,"TVGlow",new Vector3(5.7f,2.15f,0.5f),new Vector3(0.06f,1.1f,2.1f),new Color(.3f,.6f,.35f),false); // ماتش شغال
   Box(r,"Poster",new Vector3(-5.8f,2f,2.2f),new Vector3(0.07f,1.5f,1.1f),new Color(.85f,.55f,.15f),false);
   for(int s=0;s<7;s++) Sph(r,"StringLight",new Vector3(-4.5f+s*1.5f,2.78f-Mathf.Sin(s/6f*Mathf.PI)*0.22f,-3.4f),
       Vector3.one*0.2f,new Color(1f,.82f,.45f));
   Cyl(r,"PlantPot",new Vector3(5.2f,0.35f,-4.2f),0.7f,0.7f,new Color(.65f,.35f,.22f));
   Sph(r,"Plant",new Vector3(5.2f,1.25f,-4.2f),new Vector3(1.1f,1.3f,1.1f),new Color(.28f,.55f,.28f));
   // ---- detail pass: front tables, games, hookah row, counter dressing --
   foreach(float fx in new[]{-3.6f,3.6f}){ // two smaller tables by the door
    Cyl(r,"AhwaTable",new Vector3(fx,0.72f,-3.25f),1.05f,0.09f,new Color(.88f,.86f,.82f));
    Cyl(r,"TableLeg",new Vector3(fx,0.36f,-3.25f),0.16f,0.72f,new Color(.3f,.3f,.32f));
    foreach(float s in new[]{-1f,1f}){
     Box(r,"ChairSeat",new Vector3(fx+s*0.95f,0.46f,-3.25f),new Vector3(0.55f,0.09f,0.55f),
         new Color(.55f,.38f,.22f),false);
     Box(r,"ChairBack",new Vector3(fx+s*1.2f,0.85f,-3.25f),new Vector3(0.09f,0.85f,0.55f),
         new Color(.55f,.38f,.22f),false);
     Box(r,"ChairLegs",new Vector3(fx+s*0.95f,0.22f,-3.25f),new Vector3(0.45f,0.44f,0.45f),
         new Color(.42f,.30f,.18f),false);
    }
    Cyl(r,"TeaOnTable",new Vector3(fx+0.25f,0.9f,-3.1f),0.2f,0.28f,new Color(.85f,.45f,.12f));
   }
   // backgammon board + cards on the middle table, bench cushions
   Box(r,"Backgammon",new Vector3(0f,0.8f,-0.85f),new Vector3(0.85f,0.07f,0.6f),new Color(.5f,.34f,.2f),false);
   for(int bg=0;bg<6;bg++) Box(r,"BackgammonPoint",new Vector3(-0.32f+bg*0.13f,0.85f,-0.85f),
       new Vector3(0.09f,0.03f,0.42f),bg%2==0?Color.white:new Color(.25f,.2f,.16f),false);
   for(int cd=0;cd<4;cd++){ var card=Box(r,"Card",new Vector3(3.35f+cd*0.16f,0.79f,-0.72f),
       new Vector3(0.24f,0.02f,0.34f),Color.white,false);
    card.transform.localRotation=Quaternion.Euler(0f,cd*14f,0f); }
   foreach(float bz in new[]{-2.9f,-1.5f,-0.1f})
    Box(r,"BenchCushion",new Vector3(-5.35f,0.98f,bz),new Vector3(0.85f,0.18f,1.25f),
        new Color(.72f,.30f,.32f),false);
   // spare hookahs lined up by the right wall
   foreach(float hz in new[]{2.6f,3.6f}){
    Cyl(r,"ShishaBase",new Vector3(5.45f,0.32f,hz),0.42f,0.64f,new Color(.2f,.45f,.75f));
    Cyl(r,"ShishaStem",new Vector3(5.45f,0.95f,hz),0.09f,0.75f,new Color(.7f,.72f,.75f));
    Sph(r,"ShishaHead",new Vector3(5.45f,1.42f,hz),Vector3.one*0.3f,new Color(.65f,.35f,.22f));
   }
   // glasses shelf, tray of teas, cash drawer, mint pot, pendants over counter
   Box(r,"GlassShelf",new Vector3(4.55f,2.15f,4.75f),new Vector3(2.2f,0.09f,0.45f),new Color(.5f,.36f,.22f),false);
   for(int gl=0;gl<5;gl++) Cyl(r,"Glass",new Vector3(3.75f+gl*0.4f,2.36f,4.75f),0.2f,0.17f,
       new Color(.7f,.85f,.9f));
   Cyl(r,"TeaTray",new Vector3(-2.6f,1.26f,3.85f),0.85f,0.06f,new Color(.75f,.77f,.8f));
   foreach(float gx in new[]{-2.8f,-2.45f}) Cyl(r,"TeaGlass",new Vector3(gx,1.42f,3.85f),
       0.2f,0.28f,new Color(.85f,.45f,.12f));
   Box(r,"CashDrawer",new Vector3(-3.1f,0.82f,3.52f),new Vector3(1.1f,0.42f,0.08f),new Color(.35f,.24f,.15f),false);
   Box(r,"DrawerHandle",new Vector3(-3.1f,0.82f,3.46f),new Vector3(0.4f,0.07f,0.06f),new Color(.85f,.65f,.25f),false);
   Cyl(r,"MintPot",new Vector3(3.3f,1.4f,4.35f),0.45f,0.19f,new Color(.65f,.35f,.22f));
   Sph(r,"Mint",new Vector3(3.3f,1.66f,4.35f),new Vector3(0.62f,0.5f,0.62f),new Color(.28f,.55f,.28f));
   foreach(float lx in new[]{-2.2f,2.2f}){
    Cyl(r,"PendantCord",new Vector3(lx,2.9f,4.1f),0.05f,0.6f,new Color(.2f,.2f,.2f));
    Cyl(r,"PendantShade",new Vector3(lx,2.52f,4.1f),0.56f,0.16f,new Color(.2f,.45f,.35f));
    Sph(r,"PendantBulb",new Vector3(lx,2.36f,4.1f),Vector3.one*0.26f,new Color(1f,.88f,.6f));
   }
   // TV antenna, runner rug, framed poster on the left wall
   foreach(float sd in new[]{-1f,1f}){ var ant=Cyl(r,"Antenna",new Vector3(5.78f,3.05f,0.5f+sd*0.3f),
       0.04f,0.75f,new Color(.62f,.64f,.66f));
    ant.transform.localRotation=Quaternion.Euler(sd*38f,0f,0f); }
   Box(r,"Runner",new Vector3(0,0.045f,-3.25f),new Vector3(4.6f,0.035f,1.6f),new Color(.65f,.18f,.2f),false);
   Box(r,"RunnerIn",new Vector3(0,0.055f,-3.25f),new Vector3(4.1f,0.03f,1.15f),new Color(.85f,.7f,.45f),false);
   Box(r,"PosterFrame",new Vector3(-5.8f,2.05f,-3.6f),new Vector3(0.08f,1.35f,1.05f),new Color(.45f,.32f,.20f),false);
   Box(r,"PosterArt",new Vector3(-5.74f,2.05f,-3.6f),new Vector3(0.05f,1.18f,0.88f),new Color(.55f,.3f,.55f),false);
   Sph(r,"PosterMoon",new Vector3(-5.7f,2.3f,-3.6f),new Vector3(0.06f,0.5f,0.5f),new Color(.95f,.85f,.5f));
   Box(r,"CounterShadow",new Vector3(0,0.035f,3.95f),new Vector3(7.6f,0.03f,1.9f),new Color(.35f,.24f,.15f),false);
   foreach(float tx2 in new[]{-3.6f,0f,3.6f}) Cyl(r,"TableShadow",new Vector3(tx2,0.03f,-0.5f),1.45f,0.025f,new Color(.52f,.40f,.29f));
   Box(r,"SignBoard",new Vector3(0,2.68f,4.8f),new Vector3(3.4f,0.85f,0.08f),new Color(.15f,.25f,.2f),false);
   SignText(r,"قهوة الحارة",new Vector3(0,2.68f,4.72f),0f,0.55f,Color.white);
   SignText(r,"شاي وقهوة وشيشة",new Vector3(-4.6f,2.1f,4.68f),0f,0.34f,Color.white);
   return r;
  }
  GameObject FurnishPharmacy(Vector3 at){
   var r=new GameObject("PharmacyFurniture"); r.transform.SetParent(transform,false); r.transform.position=at;
   var boxC=new[]{new Color(.78f,.42f,.36f),new Color(.42f,.58f,.74f),new Color(.45f,.68f,.48f),
                  new Color(.88f,.72f,.42f),Color.white,new Color(.62f,.52f,.72f)};
   // أرفف أدوية على الحيطة اللي ورا
   for(int unit=0;unit<3;unit++){ float ux=-3.9f+unit*3.9f;
    Box(r,"ShelfUnit",new Vector3(ux,1.45f,4.55f),new Vector3(3.4f,2.9f,0.55f),
        new Color(.92f,.93f,.92f),true);
    for(int shelf=0;shelf<4;shelf++){ float sy=0.45f+shelf*0.68f;
     Box(r,"ShelfBoard",new Vector3(ux,sy,4.22f),new Vector3(3.2f,0.07f,0.5f),
         new Color(.75f,.78f,.76f),false);
     for(int b=0;b<7;b++) Box(r,"MedicineBox",
       new Vector3(ux-1.35f+b*0.45f,sy+0.24f,4.22f),new Vector3(0.34f,0.42f,0.3f),
       boxC[(unit*7+shelf*3+b)%boxC.Length],false);
    }
   }
   Box(r,"Counter",new Vector3(0,0.55f,2.9f),new Vector3(6.4f,1.1f,1f),Color.white,true);
   Box(r,"CounterStripe",new Vector3(0,0.95f,2.38f),new Vector3(6.4f,0.3f,0.06f),
       new Color(.15f,.6f,.35f),false);
   Box(r,"CounterGlass",new Vector3(-1.8f,1.55f,2.9f),new Vector3(2.6f,0.85f,0.08f),
       new Color(.7f,.85f,.9f),false);
   for(int b=0;b<4;b++) Box(r,"CounterBox",new Vector3(0.6f+b*0.55f,1.32f,2.9f),
       new Vector3(0.4f,0.45f,0.35f),boxC[b%boxC.Length],false);
   Cyl(r,"Sanitizer",new Vector3(2.7f,1.35f,2.9f),0.22f,0.5f,new Color(.6f,.85f,.9f));
   // صليب الصيدلية الأخضر
   Box(r,"CrossV",new Vector3(5.8f,2.3f,1.2f),new Vector3(0.1f,1.5f,0.5f),new Color(.12f,.65f,.3f),false);
   Box(r,"CrossH",new Vector3(5.8f,2.3f,1.2f),new Vector3(0.1f,0.5f,1.5f),new Color(.12f,.65f,.3f),false);
   Box(r,"Fridge",new Vector3(-5.15f,1f,3.4f),new Vector3(1.3f,2f,1.1f),new Color(.85f,.9f,.92f),true);
   Box(r,"FridgeGlass",new Vector3(-5.15f,1.25f,2.82f),new Vector3(1f,1.3f,0.06f),
       new Color(.65f,.82f,.88f),false);
   // ميزان + كراسي انتظار + كراتين
   Box(r,"Scale",new Vector3(4.9f,0.12f,-3.6f),new Vector3(0.75f,0.24f,0.75f),new Color(.8f,.82f,.85f),false);
   Cyl(r,"ScalePost",new Vector3(4.9f,0.85f,-3.85f),0.1f,1.25f,new Color(.6f,.62f,.65f));
   var dial=Cyl(r,"ScaleDial",new Vector3(4.9f,1.6f,-3.85f),0.55f,0.12f,Color.white);
   dial.transform.localRotation=Quaternion.Euler(90f,0f,0f);
   for(int c=0;c<4;c++){
    Box(r,"WaitSeat",new Vector3(-4.2f+c*1.15f,0.46f,-4.35f),new Vector3(0.95f,0.1f,0.6f),
        new Color(.25f,.55f,.75f),false);
    Box(r,"WaitBack",new Vector3(-4.2f+c*1.15f,0.9f,-4.62f),new Vector3(0.95f,0.8f,0.1f),
        new Color(.25f,.55f,.75f),false);
    Box(r,"WaitLegs",new Vector3(-4.2f+c*1.15f,0.22f,-4.35f),new Vector3(0.85f,0.44f,0.5f),
        new Color(.5f,.52f,.55f),false);
   }
   Box(r,"Crate",new Vector3(5.1f,0.45f,3.1f),Vector3.one*0.9f,new Color(.75f,.62f,.42f),true);
   Box(r,"Crate",new Vector3(5.1f,1.32f,3.1f),Vector3.one*0.8f,new Color(.8f,.68f,.48f),false);
   Box(r,"Poster",new Vector3(-5.8f,2f,-1f),new Vector3(0.07f,1.5f,1.1f),new Color(.3f,.65f,.8f),false);
   Cyl(r,"PlantPot",new Vector3(-5.2f,0.35f,-4.2f),0.7f,0.7f,new Color(.3f,.6f,.4f));
   Sph(r,"Plant",new Vector3(-5.2f,1.2f,-4.2f),new Vector3(1f,1.2f,1f),new Color(.28f,.55f,.28f));
   // ---- detail pass: aisle gondola, counter tech, cooler, light panels --
   // double-sided aisle shelf (keeps the door-to-counter path clear)
   Box(r,"Gondola",new Vector3(-2.9f,0.78f,-0.6f),new Vector3(0.95f,1.55f,3.7f),
       new Color(.92f,.93f,.92f),true);
   Box(r,"GondolaTop",new Vector3(-2.9f,1.62f,-0.6f),new Vector3(1.1f,0.1f,3.85f),
       new Color(.13f,.52f,.31f),false);
   foreach(float sd in new[]{-1f,1f}) for(int shelf=0;shelf<2;shelf++){
    float sy=0.55f+shelf*0.62f;
    Box(r,"GondolaBoard",new Vector3(-2.9f+sd*0.55f,sy,-0.6f),new Vector3(0.34f,0.06f,3.5f),
        new Color(.75f,.78f,.76f),false);
    for(int b=0;b<6;b++) Box(r,"GondolaBox",
      new Vector3(-2.9f+sd*0.56f,sy+0.24f,-2.05f+b*0.58f),new Vector3(0.3f,0.42f,0.42f),
      boxC[(shelf*6+b+(sd>0?3:0))%boxC.Length],false);
   }
   // counter: monitor + keyboard, prescription bags, small scale, panels
   Box(r,"Monitor",new Vector3(1.85f,1.62f,3.25f),new Vector3(1.05f,0.68f,0.08f),new Color(.15f,.16f,.18f),false);
   Box(r,"MonitorGlow",new Vector3(1.85f,1.62f,3.2f),new Vector3(0.92f,0.56f,0.05f),new Color(.9f,.97f,1f),false);
   Box(r,"MonitorStand",new Vector3(1.85f,1.2f,3.25f),new Vector3(0.16f,0.28f,0.16f),new Color(.3f,.32f,.35f),false);
   Box(r,"Keyboard",new Vector3(1.85f,1.16f,2.82f),new Vector3(0.95f,0.06f,0.36f),new Color(.85f,.86f,.88f),false);
   for(int bg=0;bg<3;bg++) Box(r,"PrescriptionBag",new Vector3(-2.7f+bg*0.5f,1.32f,2.85f),
       new Vector3(0.38f,0.5f,0.24f),Color.white,false);
   Box(r,"CounterScale",new Vector3(-0.9f,1.22f,3.1f),new Vector3(0.62f,0.18f,0.62f),new Color(.8f,.82f,.85f),false);
   for(int p=0;p<4;p++) Box(r,"CounterPanel",new Vector3(-2.4f+p*1.6f,0.55f,2.37f),
       new Vector3(1.3f,0.8f,0.06f),new Color(.88f,.92f,.9f),false);
   // water cooler, sanitizer stand by the door, floor guide strip
   Box(r,"Cooler",new Vector3(5.3f,0.55f,-4.35f),new Vector3(0.85f,1.1f,0.85f),new Color(.9f,.92f,.94f),true);
   Cyl(r,"CoolerBottle",new Vector3(5.3f,1.48f,-4.35f),0.58f,0.38f,new Color(.65f,.82f,.88f));
   Box(r,"SanitizerStand",new Vector3(1.85f,0.6f,-4.3f),new Vector3(0.16f,1.2f,0.16f),new Color(.5f,.52f,.55f),false);
   Cyl(r,"SanitizerBottle",new Vector3(1.85f,1.44f,-4.3f),0.26f,0.24f,new Color(.6f,.85f,.9f));
   Box(r,"GuideStrip",new Vector3(0,0.045f,-1.2f),new Vector3(0.5f,0.035f,6.4f),new Color(.45f,.68f,.48f),false);
   // fluorescent ceiling panels (emissive) + health poster frames
   foreach(float px in new[]{-2.8f,2.8f}){
    Box(r,"LightPanelFrame",new Vector3(px,3.16f,0),new Vector3(2.6f,0.09f,1.1f),new Color(.75f,.78f,.76f),false);
    Box(r,"LightPanel",new Vector3(px,3.11f,0),new Vector3(2.4f,0.06f,0.92f),new Color(.9f,.97f,1f),false);
   }
   foreach(float pz in new[]{-2.6f,3.4f}){
    Box(r,"PosterFrame",new Vector3(5.8f,2.05f,pz),new Vector3(0.08f,1.3f,1.0f),new Color(.45f,.32f,.20f),false);
    Box(r,"PosterArt",new Vector3(5.74f,2.05f,pz),new Vector3(0.05f,1.12f,0.84f),
        pz<0?new Color(.3f,.65f,.8f):new Color(.15f,.6f,.35f),false);
   }
   // fridge bottle rows behind the glass
   for(int bt=0;bt<6;bt++) Cyl(r,"FridgeBottle",new Vector3(-5.45f+(bt%3)*0.32f,0.95f+(bt/3)*0.62f,2.95f),
       0.22f,0.24f,boxC[bt%boxC.Length]);
   Box(r,"CounterShadow",new Vector3(0,0.035f,2.8f),new Vector3(7.0f,0.03f,1.7f),new Color(.75f,.78f,.76f),false);
   SignText(r,"صيدلية الشفا",new Vector3(0,2.95f,4.6f),0f,0.5f,new Color(.12f,.55f,.3f));
   return r;
  }
  GameObject FurnishWorkshop(Vector3 at){
   var r=new GameObject("WorkshopFurniture"); r.transform.SetParent(transform,false); r.transform.position=at;
   // رافعة وعليها موتوسيكل بيتصلح
   Box(r,"Lift",new Vector3(-2.6f,0.28f,0.6f),new Vector3(1.5f,0.55f,3.6f),new Color(.75f,.3f,.15f),true);
   Box(r,"LiftTop",new Vector3(-2.6f,0.6f,0.6f),new Vector3(1.7f,0.1f,3.9f),new Color(.4f,.42f,.45f),false);
   Box(r,"BikeBody",new Vector3(-2.6f,1.15f,0.6f),new Vector3(0.42f,0.5f,1.7f),new Color(.15f,.35f,.8f),false);
   Box(r,"BikeSeat",new Vector3(-2.6f,1.48f,0.25f),new Vector3(0.4f,0.16f,0.8f),Color.black,false);
   Box(r,"BikeBox",new Vector3(-2.6f,1.72f,-0.35f),new Vector3(0.55f,0.55f,0.55f),new Color(.1f,.6f,.25f),false);
   foreach(float wz in new[]{1.45f,-0.25f}){
    var wheel=Cyl(r,"BikeWheel",new Vector3(-2.6f,0.95f,wz),0.64f,0.14f,Color.black);
    wheel.transform.localRotation=Quaternion.Euler(0f,0f,90f);
    var hub=Cyl(r,"BikeHub",new Vector3(-2.6f,0.95f,wz),0.24f,0.17f,new Color(.7f,.72f,.75f));
    hub.transform.localRotation=Quaternion.Euler(0f,0f,90f);
   }
   var bars=Cyl(r,"Handlebar",new Vector3(-2.6f,1.72f,1.35f),0.07f,0.85f,new Color(.6f,.62f,.65f));
   bars.transform.localRotation=Quaternion.Euler(0f,0f,90f);
   Cyl(r,"OilStain",new Vector3(-1.2f,0.02f,1.6f),1.15f,0.04f,new Color(.12f,.12f,.14f));
   // بنك شغل + لوحة عدة
   Box(r,"Workbench",new Vector3(1.6f,0.5f,4.25f),new Vector3(6.2f,1f,1.15f),new Color(.45f,.34f,.22f),true);
   Box(r,"BenchTop",new Vector3(1.6f,1.06f,4.25f),new Vector3(6.5f,0.12f,1.35f),new Color(.6f,.62f,.65f),false);
   Box(r,"Pegboard",new Vector3(1.6f,2.15f,4.8f),new Vector3(5.6f,1.5f,0.1f),new Color(.7f,.55f,.35f),false);
   var toolC=new[]{new Color(.8f,.25f,.2f),new Color(.6f,.62f,.65f),new Color(.25f,.45f,.8f),
                   new Color(.9f,.7f,.2f)};
   for(int t=0;t<9;t++) Box(r,"Tool",new Vector3(-0.7f+t*0.58f,2.15f,4.68f),
       new Vector3(0.13f,0.75f,0.07f),toolC[t%toolC.Length],false);
   Box(r,"Vise",new Vector3(-0.9f,1.3f,4.2f),new Vector3(0.55f,0.4f,0.5f),new Color(.25f,.4f,.65f),false);
   Box(r,"Toolbox",new Vector3(3.2f,1.32f,4.25f),new Vector3(1.1f,0.42f,0.55f),new Color(.8f,.18f,.15f),false);
   Cyl(r,"OilCan",new Vector3(4.3f,1.38f,4.25f),0.3f,0.52f,new Color(.9f,.6f,.15f));
   // كاوتش احتياطي + براميل زيت + كمبروسر
   for(int t=0;t<3;t++){
    Cyl(r,"SpareTyre",new Vector3(-5.1f,0.24f+t*0.46f,3.9f),1.05f,0.42f,new Color(.13f,.13f,.15f));
    Cyl(r,"TyreHub",new Vector3(-5.1f,0.24f+t*0.46f,3.9f),0.45f,0.45f,new Color(.65f,.67f,.7f));
   }
   foreach(float bz in new[]{2.2f,0.9f})
    Cyl(r,"OilBarrel",new Vector3(5.25f,0.58f,bz),0.85f,1.16f,new Color(.25f,.4f,.65f));
   var tank=Cyl(r,"Compressor",new Vector3(4.9f,0.55f,-3.6f),0.85f,1.9f,new Color(.75f,.3f,.15f));
   tank.transform.localRotation=Quaternion.Euler(0f,0f,90f);
   Box(r,"CompressorMotor",new Vector3(4.9f,1.12f,-3.6f),new Vector3(0.7f,0.45f,0.6f),
       new Color(.3f,.32f,.35f),false);
   // أرفف قطع غيار
   Box(r,"PartsShelf",new Vector3(-5.55f,1.4f,-1.8f),new Vector3(0.7f,2.8f,3.6f),
       new Color(.4f,.42f,.46f),true);
   var partC=new[]{new Color(.78f,.58f,.32f),new Color(.62f,.32f,.24f),new Color(.45f,.60f,.40f),
                   new Color(.84f,.74f,.52f),new Color(.40f,.52f,.70f)};
   for(int shelf=0;shelf<4;shelf++) for(int b=0;b<4;b++)
    Box(r,"PartBox",new Vector3(-5.12f,0.55f+shelf*0.68f,-3.1f+b*0.85f),
        new Vector3(0.28f,0.5f,0.65f),partC[(shelf*4+b)%partC.Length],false);
   Box(r,"SpareBox",new Vector3(1.8f,0.42f,-3.9f),Vector3.one*0.85f,new Color(.1f,.6f,.25f),true);
   Box(r,"Poster",new Vector3(5.8f,2f,-0.6f),new Vector3(0.07f,1.5f,1.1f),new Color(.8f,.3f,.2f),false);
   foreach(float lx in new[]{-2.6f,1.6f}){
    Cyl(r,"LampCord",new Vector3(lx,2.9f,0.6f),0.05f,0.6f,new Color(.2f,.2f,.2f));
    Cyl(r,"LampShade",new Vector3(lx,2.52f,0.6f),0.6f,0.16f,new Color(.35f,.38f,.42f));
    Sph(r,"Bulb",new Vector3(lx,2.34f,0.6f),Vector3.one*0.28f,new Color(1f,.88f,.6f));
   }
   // ---- detail pass: drawers, engine stand, helmets, bay lines, clutter -
   for(int dr=0;dr<4;dr++){ // workbench drawer fronts + handles
    Box(r,"Drawer",new Vector3(-0.6f+dr*1.45f,0.52f,3.65f),new Vector3(1.25f,0.78f,0.06f),
        new Color(.38f,.42f,.46f),false);
    Box(r,"DrawerHandle",new Vector3(-0.6f+dr*1.45f,0.72f,3.6f),new Vector3(0.55f,0.07f,0.06f),
        new Color(.75f,.77f,.8f),false);
   }
   // engine block on a stand in the corner
   foreach(float lx in new[]{-5.15f,-4.35f}) foreach(float lz in new[]{-3.95f,-3.25f})
    Box(r,"EngineStandLeg",new Vector3(lx,0.35f,lz),new Vector3(0.12f,0.7f,0.12f),new Color(.3f,.32f,.35f),false);
   Box(r,"EngineBlock",new Vector3(-4.75f,0.95f,-3.6f),new Vector3(0.95f,0.55f,0.85f),new Color(.42f,.44f,.48f),true);
   Box(r,"EngineHead",new Vector3(-4.75f,1.32f,-3.6f),new Vector3(0.8f,0.22f,0.7f),new Color(.6f,.62f,.65f),false);
   for(int cy=0;cy<3;cy++) Cyl(r,"EngineCyl",new Vector3(-5.05f+cy*0.3f,1.52f,-3.6f),
       0.2f,0.12f,new Color(.25f,.27f,.3f));
   // helmet shelf + exhaust pipes rack on the right wall
   Box(r,"HelmetShelf",new Vector3(5.62f,2.05f,1.7f),new Vector3(0.62f,0.09f,2.2f),new Color(.5f,.36f,.22f),false);
   foreach(var hm in new[]{new Vector3(5.6f,2.32f,1.15f),new Vector3(5.6f,2.32f,2.25f)}){
    Sph(r,"Helmet",hm,new Vector3(0.52f,0.46f,0.52f),hm.z<1.7f?new Color(.85f,.3f,.25f):new Color(.95f,.8f,.15f));
    Box(r,"HelmetVisor",hm+new Vector3(-0.24f,0.02f,0),new Vector3(0.1f,0.18f,0.4f),new Color(.15f,.18f,.22f),false);
   }
   foreach(float pz in new[]{-2.1f,-1.65f,-1.2f}){
    Cyl(r,"ExhaustPipe",new Vector3(5.62f,1.05f,pz),0.24f,1.05f,new Color(.72f,.74f,.77f));
    Cyl(r,"ExhaustTip",new Vector3(5.62f,2.18f,pz),0.32f,0.09f,new Color(.3f,.32f,.35f));
   }
   // painted bay lines around the lift + floor drain
   foreach(float sd in new[]{-1f,1f}){
    Box(r,"BayLine",new Vector3(-2.6f+sd*1.35f,0.04f,0.6f),new Vector3(0.18f,0.03f,4.6f),
        new Color(.95f,.8f,.2f),false);
    Box(r,"BayLine",new Vector3(-2.6f,0.04f,0.6f+sd*2.3f),new Vector3(2.9f,0.03f,0.18f),
        new Color(.95f,.8f,.2f),false);
   }
   Cyl(r,"FloorDrain",new Vector3(0.4f,0.035f,-2.2f),0.62f,0.04f,new Color(.3f,.32f,.35f));
   // bench stool, articulated work lamp, calendar, air-hose coils
   Cyl(r,"StoolSeat",new Vector3(0.4f,0.68f,3.05f),0.72f,0.12f,new Color(.65f,.25f,.2f));
   Cyl(r,"StoolPost",new Vector3(0.4f,0.34f,3.05f),0.14f,0.32f,new Color(.5f,.52f,.55f));
   Cyl(r,"StoolBase",new Vector3(0.4f,0.05f,3.05f),0.62f,0.09f,new Color(.35f,.37f,.4f));
   var lampArm=Cyl(r,"WorkLampArm",new Vector3(4.35f,1.75f,4.45f),0.08f,1.15f,new Color(.3f,.32f,.35f));
   lampArm.transform.localRotation=Quaternion.Euler(0f,0f,42f);
   Cyl(r,"WorkLampShade",new Vector3(3.95f,2.12f,4.45f),0.55f,0.42f,new Color(.75f,.3f,.15f));
   Sph(r,"WorkLampBulb",new Vector3(3.95f,1.96f,4.45f),Vector3.one*0.26f,new Color(1f,.88f,.6f));
   Box(r,"CalendarFrame",new Vector3(-5.8f,2.3f,3.9f),new Vector3(0.07f,1.45f,1.15f),new Color(.45f,.32f,.20f),false);
   Box(r,"Calendar",new Vector3(-5.75f,2.3f,3.9f),new Vector3(0.05f,1.28f,0.98f),Color.white,false);
   Box(r,"CalendarHead",new Vector3(-5.72f,2.78f,3.9f),new Vector3(0.04f,0.3f,0.98f),new Color(.8f,.25f,.2f),false);
   for(int hc=0;hc<3;hc++) Cyl(r,"HoseCoil",new Vector3(4.9f,0.16f+hc*0.17f,-2.45f),
       0.95f-hc*0.14f,0.15f,new Color(.2f,.35f,.6f));
   // cardboard boxes, broom, battery charger with cables, spare mirrors
   Box(r,"Cardboard",new Vector3(2.6f,0.42f,-4.35f),Vector3.one*0.85f,new Color(.75f,.62f,.42f),true);
   Box(r,"Cardboard",new Vector3(3.5f,0.36f,-4.4f),Vector3.one*0.72f,new Color(.8f,.68f,.48f),false);
   Box(r,"CardboardTape",new Vector3(2.6f,0.86f,-4.35f),new Vector3(0.86f,0.04f,0.2f),new Color(.6f,.48f,.32f),false);
   var broom=Cyl(r,"BroomHandle",new Vector3(-5.6f,0.95f,4.45f),0.07f,1.7f,new Color(.5f,.36f,.22f));
   broom.transform.localRotation=Quaternion.Euler(12f,0f,-8f);
   Box(r,"BroomHead",new Vector3(-5.45f,0.16f,4.62f),new Vector3(0.55f,0.32f,0.18f),new Color(.85f,.7f,.35f),false);
   Box(r,"Charger",new Vector3(-1.15f,0.32f,-4.35f),new Vector3(0.75f,0.62f,0.55f),new Color(.25f,.4f,.65f),true);
   Box(r,"ChargerDial",new Vector3(-1.15f,0.48f,-4.05f),new Vector3(0.42f,0.3f,0.05f),Color.white,false);
   foreach(float sd in new[]{-1f,1f}){
    Cyl(r,"MirrorStem",new Vector3(-5.72f,2.2f,1.6f+sd*0.45f),0.06f,0.3f,new Color(.62f,.64f,.66f));
    Box(r,"Mirror",new Vector3(-5.66f,2.5f,1.6f+sd*0.45f),new Vector3(0.07f,0.34f,0.5f),
        new Color(.7f,.85f,.9f),false);
   }
   Box(r,"BenchShadow",new Vector3(1.6f,0.035f,4.1f),new Vector3(6.8f,0.03f,1.9f),new Color(.3f,.32f,.35f),false);
   Box(r,"SignBoard",new Vector3(0,2.72f,4.8f),new Vector3(3.6f,0.85f,0.08f),new Color(.3f,.32f,.35f),false);
   SignText(r,"ورشة عم حسن",new Vector3(0,2.72f,4.72f),0f,0.55f,Color.white);
   SignText(r,"تصليح بنص التمن",new Vector3(0,2.6f,-4.72f),180f,0.45f,new Color(.3f,.35f,.5f));
   return r;
  }
  static Font signFont; static bool signFontTried;
  static void SignText(GameObject parent,string text,Vector3 pos,float rotY,float height,Color color){
   if(!signFontTried){ signFontTried=true;
    signFont=Resources.Load<Font>("Fonts/OjolArabicUI-Bold")??Resources.Load<Font>("Fonts/NotoSansArabic-Bold"); }
   if(!signFont) return;
   var go=new GameObject("SignText"); go.transform.SetParent(parent.transform,false);
   go.transform.localPosition=pos; go.transform.localRotation=Quaternion.Euler(0f,rotY,0f);
   var tm=go.AddComponent<TextMesh>(); tm.font=signFont; tm.text=ArabicShaper.ShapeWorld(text);
   tm.fontSize=64; tm.characterSize=height*10f/64f; tm.anchor=TextAnchor.MiddleCenter;
   tm.alignment=TextAlignment.Center; tm.color=color;
   var rend=go.GetComponent<Renderer>(); rend.sharedMaterial=signFont.material;
   rend.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
  }
  // Same combine as Interiors: static meshes merged by material, collider
  // carriers keep colliders with renderers disabled, signs/lights stay live.
  static void CombineStatic(GameObject root){
   var groups=new Dictionary<Material,List<CombineInstance>>();
   var sources=new List<MeshFilter>();
   foreach(var mf in root.GetComponentsInChildren<MeshFilter>()){
    var rend=mf.GetComponent<Renderer>(); if(!rend||!mf.sharedMesh||!rend.enabled) continue;
    if(!groups.TryGetValue(rend.sharedMaterial,out var list)) groups[rend.sharedMaterial]=list=new List<CombineInstance>();
    list.Add(new CombineInstance{mesh=mf.sharedMesh,
      transform=root.transform.worldToLocalMatrix*mf.transform.localToWorldMatrix});
    sources.Add(mf);
   }
   foreach(var kv in groups){
    var go=new GameObject("Combined"); go.transform.SetParent(root.transform,false);
    var mesh=new Mesh(); mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
    mesh.CombineMeshes(kv.Value.ToArray(),true,true);
    go.AddComponent<MeshFilter>().sharedMesh=mesh;
    var rend=go.AddComponent<MeshRenderer>(); rend.sharedMaterial=kv.Key;
    rend.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   }
   foreach(var mf in sources){
    if(mf.GetComponent<Collider>()) mf.GetComponent<Renderer>().enabled=false;
    else Destroy(mf.gameObject);
   }
  }
  static GameObject Cyl(GameObject parent,string name,Vector3 pos,float diameter,float height,Color c){
   var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder); go.name=name;
   go.transform.SetParent(parent.transform,false); go.transform.localPosition=pos;
   go.transform.localScale=new Vector3(diameter,height,diameter);
   Destroy(go.GetComponent<Collider>()); go.GetComponent<Renderer>().sharedMaterial=Mat(c); return go; }
  static GameObject Sph(GameObject parent,string name,Vector3 pos,Vector3 scale,Color c){
   var go=GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name=name;
   go.transform.SetParent(parent.transform,false); go.transform.localPosition=pos;
   go.transform.localScale=scale;
   Destroy(go.GetComponent<Collider>()); go.GetComponent<Renderer>().sharedMaterial=Mat(c); return go; }
  static GameObject Box(GameObject parent,string name,Vector3 pos,Vector3 size,Color color,bool collide){
   var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name;
   go.transform.SetParent(parent.transform,false); go.transform.localPosition=pos; go.transform.localScale=size;
   go.GetComponent<Renderer>().sharedMaterial=Mat(color);
   if(!collide){ go.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    Destroy(go.GetComponent<Collider>()); }
   return go; }
 }
}
