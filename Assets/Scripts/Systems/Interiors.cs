using System.Collections.Generic; using UnityEngine; using UnityEngine.InputSystem;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player; using OjolEgypt.UI;
namespace OjolEgypt.Systems {
 // Enterable places: walk/ride into marker -> service. Home + koshary are walk-in
 // rooms instead (walkIn=true, built by Interiors below); the rest stay instant.
 public class Place : MonoBehaviour {
  public string placeName; public Vector3 interiorPos; public string service; // fuel/repair/food/rest/customize/house
  public Transform player; public bool walkIn; float cooldown;
  // The glowing marker ring sits 4.5m in front of the kiosk (CityGenerator);
  // trigger there, not inside the kiosk geometry.
  public Vector3 TriggerPos=>transform.position+new Vector3(0,0,-4.5f);
  void Update(){ cooldown-=Time.deltaTime;
   if(!walkIn&&player&&cooldown<=0&&Vector3.Distance(player.position,TriggerPos)<3.2f){ cooldown=3f; Enter(); } }
  void Enter(){ var d=SaveSystem.Data; string msg=""; bool ok=true;
   switch(service){
    case "fuel": { int cost=EconomySystem.FuelRefillCost(d.fuel);
      if(d.fuel>97f){ msg="التانك مليان أصلاً ⛽"; }
      else if(EconomySystem.Spend(cost)){ d.fuel=100f; msg=$"فوّلت بنزين ⛽ -{cost} ج.م"; }
      else if(d.money>0){ // p222 partial refill: buy what you can afford
        int spend=d.money; float units=spend/EconomySystem.FuelPricePerUnit;
        EconomySystem.Spend(spend); d.fuel=Mathf.Min(100f,d.fuel+units);
        msg=$"فوّلت على قد فلوسك ⛽ -{spend} ج.م"; }
      else { ok=false; msg=$"معكش {cost} ج.م للبنزين 😅"; } break; }
    case "repair": { int rc=EconomySystem.RepairCost(100f-d.bikeHealth);
      if(d.bikeHealth>97f){ msg="الموتوسيكل سليم، مش محتاج تصليح 🔧"; }
      else if(EconomySystem.Spend(rc)){ d.bikeHealth=100f; msg=$"الموتوسيكل اتصلح 🔧 -{rc} ج.م"; }
      else if(d.money>0&&rc>0){ int spend=d.money; // p222 partial repair
        EconomySystem.Spend(spend);
        d.bikeHealth=Mathf.Min(100f,d.bikeHealth+(100f-d.bikeHealth)*spend/rc);
        msg=$"صلّحت على قد فلوسك 🔧 -{spend} ج.م"; }
      else { ok=false; msg=$"معكش {rc} ج.م للتصليح 😅"; } break; }
    case "food": if(d.stamina>97f){ msg="شبعان وطاقتك كاملة 🍲"; }
      else if(EconomySystem.Spend(EconomySystem.FoodCost)){ d.stamina=100f; d.mealsEaten++; msg="أكلت وشربت، طاقتك كاملة 🍲"; }
      else { ok=false; msg=$"معكش {EconomySystem.FoodCost} ج.م للأكل 😅"; } break;
    case "rest": d.stamina=100f; d.dayTime=7f; d.day++; d.sleeps++; msg="نمت وصحيت فايق ☀️"; break;
    case "customize": if(Customization.I){ Customization.I.Open(); msg="جرّب اللبس والألوان قبل ما تشتري"; } else { d.outfit=(d.outfit+1)%6; msg="غيّرت اللبس"; } break;
    // house/bike upgrades are big spends: explicit interact points in
    // Interiors handle them, never this auto-trigger.
    case "house": msg="اقف عند العلامة واضغط E عشان تكبّر البيت 🏠"; break;
    case "police": // p227 pay tickets at the station (partial ok)
     if(PoliceSystem.I) PoliceSystem.I.PayFinesAtStation();
     msg=""; break;
   }
   SaveSystem.Save(); Debug.Log(placeName+": "+msg);
   if(AudioManager.I){ if(ok) AudioManager.I.Click(); else AudioManager.I.Decline(); }
   if(UI.Toast.I&&msg.Length>0) UI.Toast.I.Show(placeName+" — "+msg);
  }
 }
 // One interactable spot (door / bed / counter...): press E nearby, or just stand
 // there 1.5s (touch-friendly, matches the old auto-trigger places).
 public class InteractPoint : MonoBehaviour {
  public string prompt; public System.Action onUse; public PlayerController player;
  public bool needsOnFoot=true; float dwell, cooldown; bool prompted, armed=true;
  void Update(){
   cooldown-=Time.deltaTime; if(!player||cooldown>0f) return;
   float d=Vector3.Distance(player.transform.position,transform.position);
   if(d>2.6f){ dwell=0f; prompted=false; armed=true; return; }
   if(needsOnFoot&&player.Riding){
    if(!prompted){ prompted=true; if(UI.Toast.I) UI.Toast.I.Show("انزل من الموتوسيكل الأول (F) 🏍️"); }
    dwell=0f; return; }
   if(!prompted){ prompted=true; if(UI.Toast.I) UI.Toast.I.Show(prompt+"  [E]"); }
   dwell+=Time.deltaTime;
   var kb=Keyboard.current;
   if((kb!=null&&kb.eKey.wasPressedThisFrame)||TouchControls.ConsumeInteract()||(armed&&dwell>1.5f)){ cooldown=2.5f; dwell=0f; prompted=false; armed=false; onUse?.Invoke(); }
  }
 }
 // Walk-in interiors: home + koshary shop rooms built from primitives far east of
 // the city (x=900/970), door triggers teleport the on-foot player in/out.
 // Phase 6A: real ceilings + exterior roofs (parapet/tank), ceiling fans,
 // two-tone walls, curtains, posters, Arabic signs, richer furnishing. Static
 // meshes combine per room by material; the camera now collision-pulls inside
 // (PlayerController.UpdateCamera), so the roof no longer clips the view.
 public class Interiors : MonoBehaviour {
  public PlayerController player;
  static readonly Dictionary<Color,Material> Mats=new Dictionary<Color,Material>();
  static Texture2D grainTex;
  static Material Mat(Color c){ if(!Mats.TryGetValue(c,out var m)){
   m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard")); m.color=c;
   // bulbs / TV glow emit (no extra real lights: one point light per room),
   // glass gets a reflective finish; everything else matte plaster/wood.
   bool glow=c==new Color(1f,.88f,.6f)||c==new Color(.35f,.55f,.75f)||c==new Color(.75f,.88f,1f);
   bool glass=c==new Color(.7f,.85f,.9f)||c==new Color(.75f,.88f,1f);
      if(!grainTex){ grainTex=new Texture2D(256,256,TextureFormat.RGB24,true);
    var px=new Color[256*256]; var rng=new System.Random(200);
    for(int y=0;y<256;y++)for(int x=0;x<256;x++){
     float n=0.94f+0.06f*(float)rng.NextDouble();
     float blotch=0.98f+0.02f*Mathf.Sin(x*0.11f)*Mathf.Cos(y*0.09f);
     float v=n*blotch; px[y*256+x]=new Color(v,v*0.995f,v*0.985f); }
    grainTex.SetPixels(px); grainTex.Apply(true);
    grainTex.wrapMode=TextureWrapMode.Repeat; grainTex.anisoLevel=4; }
   bool shell=false; foreach(var sc in new[]{new Color(0.94f,0.87f,0.74f),new Color(0.48f,0.33f,0.21f),new Color(0.96f,0.91f,0.81f),new Color(0.78f,0.72f,0.64f),new Color(0.94f,0.87f,0.72f),new Color(0.52f,0.4f,0.29f),new Color(0.95f,0.97f,0.95f),new Color(0.7f,0.76f,0.74f),new Color(0.86f,0.83f,0.76f),new Color(0.4f,0.39f,0.37f),new Color(0.98f,0.94f,0.86f)}) if(c==sc) shell=true;
   if(shell) m.mainTexture=grainTex; // p200 grain on room shell only: textured mats skip vertex-colour baking, budget! m.mainTextureScale=new Vector2(2f,2f);
   if(glow){ m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",c*0.9f); }
   if(c==new Color(.98f,.94f,.86f)){ m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",c*0.32f); }
   if(m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness",glass?0.85f:0.15f); if(m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness",glass?0.85f:0.15f); // p59 built-in RP live prop
   if(m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness",glass?0.85f:0.15f);
   Mats[c]=m; } return m; }
  static readonly Vector3 HomeAt=new Vector3(900f,0,0), KosharyAt=new Vector3(970f,0,0);
  bool marked; float markTimer;
  readonly List<Transform> fans=new List<Transform>();
 void Update(){
   foreach(var f in fans) if(f) f.Rotate(0f,260f*Time.deltaTime,0f); // ceiling fans
   if(marked) return; markTimer-=Time.deltaTime; if(markTimer>0f) return; markTimer=0.5f;
   var places=FindObjectsByType<Place>(FindObjectsSortMode.None); if(places.Length==0) return;
   foreach(var p in places) if(p.service=="rest"||p.service=="food"||p.service=="house") p.walkIn=true; // rooms / explicit point
   marked=true; }
 void Start(){
   CombineStatic(Room("HomeInterior",HomeAt,new Color(.94f,.87f,.74f),new Color(.48f,.33f,.21f),new Color(.38f,.52f,.45f)));
   CombineStatic(FurnishHome(HomeAt));
   CombineStatic(Room("KosharyInterior",KosharyAt,new Color(.96f,.91f,.81f),new Color(.78f,.72f,.64f),new Color(.20f,.48f,.40f)));
   CombineStatic(FurnishKoshary(KosharyAt));
   // doors: outside spots match the city home marker + Shop_Koshary model position
   Door(new Vector3(-24f,0,-28.5f),HomeAt+new Vector3(0,0.2f,-1.2f),"ادخل بيتك 🏠");
   Door(HomeAt+new Vector3(0,0,-4.6f),new Vector3(-24f,0.2f,-32.5f),"اخرج للشارع 🚪");
   Door(new Vector3(14f,0,12.5f),KosharyAt+new Vector3(0,0.2f,-1.2f),"ادخل محل الكشري 🍲");
   Door(KosharyAt+new Vector3(0,0,-4.6f),new Vector3(14f,0.2f,8.5f),"اخرج للشارع 🚪");
   Point(HomeAt+new Vector3(-3.6f,0,3.2f),"نام على السرير 🛏️",Sleep);
   Point(HomeAt+new Vector3(2.2f,0,-3.6f),"رتّب بيتك 🏠",()=>{
    if(HomeEdit.I)HomeEdit.I.Open(); }); // p231 home edit mode
   Point(HomeAt+new Vector3(3.4f,0,2.6f),"ريّح على الكنبة 🛋️",()=>{
    var d=SaveSystem.Data; d.stamina=Mathf.Min(100f,d.stamina+35f); SaveSystem.Save();
    if(UI.Toast.I) UI.Toast.I.Show("ريّحت شوية، طاقتك زادت 🛋️"); });
   Point(KosharyAt+new Vector3(0,0,3.4f),"اطلب كشري (٤٠ ج.م) 🍲",Eat);
   Point(KosharyAt+new Vector3(-3.4f,0,-0.5f),"اقعد كل على الترابيزة 🍽️",Eat);
   // Big spends are explicit (E / dwell at the marker, prompt shows the deal):
   // bike upgrade at the workshop (was unreachable: no UI called TryUpgradeBike),
   // house upgrade at the broker (was auto-spent by walking into the marker).
   Point(new Vector3(-30f,0,19.5f),"طوّر الموتوسيكل عند الورشة 🔧",UpgradeBike);
   Point(new Vector3(-46f,0,-12.5f),"كبّر البيت عند السمسار 🏠",UpgradeHouse);
   // p58 renderer budget: merge across rooms by material (fans spin)
   StaticCombiner.Combine(transform,"P58Interior",t=>t.name=="FanRotor");
  }
  void Teleport(Vector3 to){
   if(!player) return; var cc=player.cc; bool was=cc&&cc.enabled;
   if(cc) cc.enabled=false; player.transform.position=to; if(cc) cc.enabled=was;
   if(AudioManager.I) AudioManager.I.Click();
  }
  void Door(Vector3 at,Vector3 to,string prompt){
   var frame=new GameObject("Door"); frame.transform.SetParent(transform,false); frame.transform.position=at;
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
  void UpgradeBike(){ var d=SaveSystem.Data; int cost=EconomySystem.BikeUpgradeCost(d.bikeTier);
   if(cost<0){ if(UI.Toast.I) UI.Toast.I.Show("موتوسيكلك في أعلى مستوى 🏍️👑"); return; }
   if(EconomySystem.TryUpgradeBike()){
     if(UI.Toast.I) UI.Toast.I.Show($"موتوسيكل جديد! مستوى {d.bikeTier+1} 🏍️ -{cost} ج.م");
     if(AudioManager.I) AudioManager.I.Cash(); }
   else { if(UI.Toast.I) UI.Toast.I.Show($"التطوير بـ{cost} ج.م، كمّل شوية طلبات وارجع 💪");
     if(AudioManager.I) AudioManager.I.Decline(); } }
  void UpgradeHouse(){ var d=SaveSystem.Data; int cost=EconomySystem.HouseUpgradeCost(d.houseTier);
   if(cost<0){ if(UI.Toast.I) UI.Toast.I.Show("البيت في أعلى مستوى 🏠👑"); return; }
   if(EconomySystem.TryUpgradeHouse()){
     if(UI.Toast.I) UI.Toast.I.Show($"بيتك كبر! مستوى {d.houseTier+1} 🏠 -{cost} ج.م");
     if(AudioManager.I) AudioManager.I.Cash(); }
   else { if(UI.Toast.I) UI.Toast.I.Show($"تكبير البيت بـ{cost} ج.م، كمّل شوية طلبات وارجع 💪");
     if(AudioManager.I) AudioManager.I.Decline(); } }
  void Sleep(){ var d=SaveSystem.Data; d.stamina=100f; d.dayTime=7f; d.day++; d.sleeps++; SaveSystem.Save();
   if(UI.Toast.I) UI.Toast.I.Show("نمت وصحيت فايق ☀️ يوم جديد يا كابتن");
   if(AudioManager.I) AudioManager.I.Click(); }
  void Eat(){ var d=SaveSystem.Data;
   if(EconomySystem.Spend(EconomySystem.FoodCost)){ d.stamina=100f; d.mealsEaten++; SaveSystem.Save();
    if(UI.Toast.I) UI.Toast.I.Show("كشري بالدقة والشطة 🍲 طاقتك كاملة");
    if(AudioManager.I) AudioManager.I.Cash(); }
   else { if(UI.Toast.I) UI.Toast.I.Show("معكش ٤٠ ج.م للكشري 😅");
     if(AudioManager.I) AudioManager.I.Decline(); } }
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
   // ceiling (collides, so the camera pulls under it) + exterior roof above
   Box(r,"Ceiling",new Vector3(0,3.32f,0),new Vector3(12.4f,0.24f,10.4f),new Color(.98f,.94f,.86f),true);
   Box(r,"RoofSlab",new Vector3(0,3.56f,0),new Vector3(12.9f,0.24f,10.9f),new Color(.62f,.42f,.32f),false);
   Box(r,"Parapet",new Vector3(0,3.95f,-5.25f),new Vector3(12.9f,0.55f,0.3f),wall,false);
   Box(r,"Parapet",new Vector3(0,3.95f,5.25f),new Vector3(12.9f,0.55f,0.3f),wall,false);
   Box(r,"Parapet",new Vector3(-6.3f,3.95f,0),new Vector3(0.3f,0.55f,10.9f),wall,false);
   Box(r,"Parapet",new Vector3(6.3f,3.95f,0),new Vector3(0.3f,0.55f,10.9f),wall,false);
   Cyl(r,"RoofTank",new Vector3(4.2f,4.55f,3.2f),2.1f,1.7f,new Color(.16f,.16f,.19f));
   Box(r,"RoofDish",new Vector3(-4.4f,4.15f,-3.4f),new Vector3(1.4f,0.14f,1.4f),new Color(.85f,.85f,.87f),false);
   // ceiling beams + cornice + two-tone wall band + skirting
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
   // front wall with a door gap in the middle
   Box(r,"WallFL",new Vector3(-3.6f,1.6f,-5f),new Vector3(4.8f,3.2f,0.3f),wall,true);
   Box(r,"WallFR",new Vector3(3.6f,1.6f,-5f),new Vector3(4.8f,3.2f,0.3f),wall,true);
   Box(r,"WallTop",new Vector3(0,2.9f,-5f),new Vector3(2.4f,0.6f,0.3f),wall,true);
   foreach(float wx in new[]{-3f,3f}){ // framed windows with curtains + sill
    Box(r,"WinFrame",new Vector3(wx,1.9f,4.8f),new Vector3(2.45f,1.55f,0.1f),new Color(.45f,.32f,.20f),false);
    Box(r,"Window",new Vector3(wx,1.9f,4.76f),new Vector3(2.2f,1.3f,0.12f),new Color(.75f,.88f,1f),false);
    Box(r,"WinBar",new Vector3(wx,1.9f,4.7f),new Vector3(0.09f,1.3f,0.06f),new Color(.45f,.32f,.20f),false);
    Box(r,"Curtain",new Vector3(wx-1.05f,1.95f,4.62f),new Vector3(0.5f,1.7f,0.1f),new Color(.72f,.30f,.32f),false);
    Box(r,"Curtain",new Vector3(wx+1.05f,1.95f,4.62f),new Vector3(0.5f,1.7f,0.1f),new Color(.72f,.30f,.32f),false);
    Box(r,"Sill",new Vector3(wx,1.08f,4.68f),new Vector3(2.6f,0.12f,0.3f),Color.white,false);
   }
   // open door leaf against the front wall + wall clock + poster
   var leaf=Box(r,"DoorLeaf",new Vector3(-1.75f,1.25f,-4.55f),new Vector3(1.15f,2.5f,0.09f),new Color(.42f,.30f,.18f),false);
   leaf.transform.localRotation=Quaternion.Euler(0f,38f,0f);
   var clock=Cyl(r,"Clock",new Vector3(0,2.55f,4.78f),0.85f,0.09f,Color.white);
   clock.transform.localRotation=Quaternion.Euler(90f,0f,0f);
   Box(r,"Poster",new Vector3(-5.8f,2f,1.5f),new Vector3(0.07f,1.5f,1.1f),new Color(.2f,.5f,.75f),false);
   Box(r,"Poster",new Vector3(5.8f,2f,-1.5f),new Vector3(0.07f,1.5f,1.1f),new Color(.85f,.55f,.15f),false);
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
  // مروحة سقف: static down-rod + spinning 3-blade rotor (kept out of combining)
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
  GameObject FurnishHome(Vector3 at){
   var r=new GameObject("HomeFurniture"); r.transform.SetParent(transform,false); r.transform.position=at;
   Box(r,"Rug",new Vector3(0,0.03f,0.5f),new Vector3(5f,0.06f,3.6f),new Color(.48f,.14f,.16f),false);
   Box(r,"Bed",new Vector3(-3.8f,0.35f,3.4f),new Vector3(2.2f,0.7f,3.4f),new Color(.30f,.42f,.62f),true);
   Box(r,"Pillow",new Vector3(-3.8f,0.8f,4.5f),new Vector3(1.4f,0.25f,0.8f),Color.white,false);
   Box(r,"Wardrobe",new Vector3(-5.2f,1.2f,-1f),new Vector3(1.2f,2.4f,3f),new Color(.45f,.3f,.18f),true);
   Box(r,"Sofa",new Vector3(3.6f,0.45f,3.2f),new Vector3(3.4f,0.9f,1.2f),new Color(.25f,.55f,.4f),true);
   Box(r,"SofaBack",new Vector3(3.6f,1f,3.85f),new Vector3(3.4f,1.1f,0.35f),new Color(.2f,.45f,.33f),false);
   Box(r,"TV",new Vector3(3.6f,1.1f,-4.6f),new Vector3(2.4f,1.3f,0.15f),new Color(.08f,.1f,.14f),false);
   Box(r,"Table",new Vector3(0.5f,0.45f,-2.5f),new Vector3(1.8f,0.12f,1.2f),new Color(.5f,.36f,.22f),true);
   Box(r,"KitchenCounter",new Vector3(5.2f,0.55f,-1.5f),new Vector3(1.2f,1.1f,3.4f),new Color(.85f,.85f,.82f),true);
   Cyl(r,"Pot",new Vector3(5.2f,1.25f,-2.2f),0.55f,0.35f,new Color(.7f,.72f,.75f));
   // Phase 6A detail: blanket/headboard, cushions, TV stand, shelves+books,
   // desk+chair, kitchen cabinets/fridge, wall AC, plant, rug border
   Box(r,"RugBorder",new Vector3(0,0.015f,0.5f),new Vector3(5.5f,0.03f,4.1f),new Color(.45f,.25f,.35f),false);
   Box(r,"Blanket",new Vector3(-3.8f,0.78f,2.9f),new Vector3(2.25f,0.18f,2.2f),new Color(.62f,.28f,.24f),false);
   Box(r,"Headboard",new Vector3(-3.8f,1f,4.95f),new Vector3(2.3f,1.5f,0.18f),new Color(.45f,.3f,.18f),false);
   foreach(float sd in new[]{-1f,1f}) Box(r,"SofaArm",new Vector3(3.6f+sd*1.78f,0.72f,3.2f),new Vector3(0.34f,1.05f,1.25f),new Color(.2f,.45f,.33f),false);
   foreach(float lx in new[]{2.15f,5.05f}) foreach(float lz in new[]{2.75f,3.65f})
    Box(r,"SofaLeg",new Vector3(lx,0.09f,lz),new Vector3(0.14f,0.18f,0.14f),new Color(.4f,.28f,.17f),false);
   Box(r,"SofaShadow",new Vector3(3.6f,0.035f,3.2f),new Vector3(4.0f,0.03f,1.7f),new Color(.45f,.25f,.35f),false);
   Box(r,"BedShadow",new Vector3(-3.8f,0.035f,3.4f),new Vector3(2.7f,0.03f,3.9f),new Color(.45f,.25f,.35f),false);
   Box(r,"Cushion",new Vector3(2.7f,0.98f,3.55f),new Vector3(0.85f,0.55f,0.3f),new Color(.9f,.65f,.25f),false);
   Box(r,"Cushion",new Vector3(4.5f,0.98f,3.55f),new Vector3(0.85f,0.55f,0.3f),new Color(.3f,.55f,.75f),false);
   Box(r,"TVStand",new Vector3(3.6f,0.32f,-4.55f),new Vector3(2.8f,0.64f,0.55f),new Color(.4f,.28f,.17f),true);
   Box(r,"TVGlow",new Vector3(3.6f,1.12f,-4.5f),new Vector3(2.2f,1.15f,0.06f),new Color(.35f,.55f,.75f),false);
   Box(r,"Shelf",new Vector3(-5.65f,1.9f,2.2f),new Vector3(0.5f,0.09f,2.6f),new Color(.5f,.36f,.22f),false);
   var bookC=new[]{new Color(.8f,.25f,.2f),new Color(.2f,.45f,.8f),new Color(.3f,.65f,.3f),new Color(.9f,.7f,.25f),new Color(.55f,.3f,.7f)};
   for(int b=0;b<6;b++) Box(r,"Book",new Vector3(-5.65f,2.18f,1.25f+b*0.34f),new Vector3(0.34f,0.5f,0.24f),bookC[b%bookC.Length],false);
   Box(r,"Desk",new Vector3(-4.6f,0.72f,-3.6f),new Vector3(2.2f,0.12f,1.1f),new Color(.5f,.36f,.22f),true);
   Box(r,"Chair",new Vector3(-4.6f,0.45f,-2.6f),new Vector3(0.85f,0.12f,0.85f),new Color(.35f,.5f,.65f),false);
   Box(r,"ChairBack",new Vector3(-4.6f,0.95f,-2.25f),new Vector3(0.85f,0.9f,0.12f),new Color(.35f,.5f,.65f),false);
   Box(r,"Cabinet",new Vector3(5.55f,2.25f,-1.5f),new Vector3(0.7f,1.1f,3.2f),new Color(.65f,.5f,.35f),false);
   Box(r,"Fridge",new Vector3(5.15f,0.95f,1.6f),new Vector3(1.25f,1.9f,1.1f),new Color(.85f,.88f,.9f),true);
   Box(r,"WallAC",new Vector3(0,2.72f,-4.7f),new Vector3(1.9f,0.62f,0.4f),new Color(.88f,.88f,.86f),false);
   Cyl(r,"PlantPot",new Vector3(-5.2f,0.35f,4.2f),0.7f,0.7f,new Color(.65f,.35f,.22f));
   var leaves=GameObject.CreatePrimitive(PrimitiveType.Sphere); leaves.name="Plant";
   leaves.transform.SetParent(r.transform,false); leaves.transform.localPosition=new Vector3(-5.2f,1.25f,4.2f);
   leaves.transform.localScale=new Vector3(1.1f,1.3f,1.1f); Destroy(leaves.GetComponent<Collider>());
   leaves.GetComponent<Renderer>().sharedMaterial=Mat(new Color(.28f,.55f,.28f));
   // ---- detail pass: living corner, dining set, kitchen worktop, entry --
   // coffee table on the rug with teapot, book stack and remote
   Box(r,"CoffeeTable",new Vector3(1.7f,0.42f,0.9f),new Vector3(1.9f,0.1f,0.95f),new Color(.5f,.36f,.22f),true);
   foreach(float lx in new[]{0.9f,2.5f}) foreach(float lz in new[]{0.55f,1.25f})
    Box(r,"CoffeeLeg",new Vector3(lx,0.2f,lz),new Vector3(0.1f,0.4f,0.1f),new Color(.4f,.28f,.17f),false);
   Box(r,"CoffeeShelf",new Vector3(1.7f,0.16f,0.9f),new Vector3(1.7f,0.06f,0.8f),new Color(.45f,.3f,.18f),false);
   Sph(r,"Teapot",new Vector3(1.25f,0.62f,0.85f),Vector3.one*0.36f,new Color(.75f,.77f,.8f));
   Cyl(r,"TeaGlass",new Vector3(1.62f,0.58f,1.05f),0.18f,0.24f,new Color(.85f,.45f,.12f));
   Box(r,"BookStack",new Vector3(2.2f,0.54f,0.8f),new Vector3(0.55f,0.14f,0.42f),new Color(.2f,.45f,.8f),false);
   Box(r,"BookStack",new Vector3(2.2f,0.68f,0.8f),new Vector3(0.48f,0.13f,0.38f),new Color(.8f,.25f,.2f),false);
   Box(r,"Remote",new Vector3(1.95f,0.5f,1.2f),new Vector3(0.34f,0.05f,0.13f),new Color(.12f,.12f,.14f),false);
   // armchair + floor lamp + side table with mug
   Box(r,"Armchair",new Vector3(-1.9f,0.45f,2.9f),new Vector3(1.15f,0.75f,1.05f),new Color(.60f,.26f,.28f),true);
   Box(r,"ArmchairBack",new Vector3(-1.9f,1.05f,3.42f),new Vector3(1.15f,1.05f,0.28f),new Color(.62f,.25f,.27f),false);
   foreach(float sd in new[]{-1f,1f})
    Box(r,"Armrest",new Vector3(-1.9f+sd*0.62f,0.72f,2.9f),new Vector3(0.24f,0.55f,1.05f),new Color(.62f,.25f,.27f),false);
   Cyl(r,"LampBase",new Vector3(5.35f,0.06f,4.35f),0.55f,0.12f,new Color(.35f,.35f,.37f));
   Cyl(r,"LampPole",new Vector3(5.35f,0.95f,4.35f),0.09f,0.85f,new Color(.35f,.35f,.37f));
   Cyl(r,"LampShade",new Vector3(5.35f,1.95f,4.35f),0.58f,0.15f,new Color(.92f,.85f,.72f));
   Sph(r,"LampBulb",new Vector3(5.35f,1.82f,4.35f),Vector3.one*0.3f,new Color(1f,.88f,.6f));
   Cyl(r,"SideTable",new Vector3(1.15f,0.55f,3.5f),0.85f,0.09f,new Color(.5f,.36f,.22f));
   Cyl(r,"SideTableLeg",new Vector3(1.15f,0.27f,3.5f),0.12f,0.54f,new Color(.4f,.28f,.17f));
   Cyl(r,"Mug",new Vector3(1.0f,0.7f,3.4f),0.22f,0.26f,new Color(.3f,.55f,.75f));
   // dining chairs + table setting + pendant over the table
   foreach(var ch in new[]{new Vector3(0.5f,0,-1.5f),new Vector3(-0.75f,0,-2.5f)}){
    Box(r,"DiningChair",ch+new Vector3(0,0.46f,0),new Vector3(0.62f,0.1f,0.62f),new Color(.55f,.38f,.22f),false);
    Box(r,"DiningChairBack",ch+new Vector3(0,0.92f,ch.z>-2f?0.3f:0f),new Vector3(0.62f,0.85f,0.1f),new Color(.55f,.38f,.22f),false);
    Box(r,"DiningChairLegs",ch+new Vector3(0,0.22f,0),new Vector3(0.52f,0.44f,0.52f),new Color(.45f,.3f,.18f),false);
   }
   foreach(float px in new[]{0.05f,0.95f}) Cyl(r,"Plate",new Vector3(px,0.55f,-2.5f),0.44f,0.05f,Color.white);
   Sph(r,"FruitBowl",new Vector3(0.5f,0.62f,-2.5f),new Vector3(0.62f,0.34f,0.62f),new Color(.85f,.55f,.15f));
   Cyl(r,"PendantCord",new Vector3(0.5f,2.85f,-2.5f),0.05f,0.7f,new Color(.2f,.2f,.2f));
   Cyl(r,"PendantShade",new Vector3(0.5f,2.42f,-2.5f),0.6f,0.17f,new Color(.25f,.55f,.4f));
   Sph(r,"PendantBulb",new Vector3(0.5f,2.24f,-2.5f),Vector3.one*0.28f,new Color(1f,.88f,.6f));
   // kitchen worktop: sink + faucet, burners, kettle, dish rack, utensil rail
   Box(r,"Sink",new Vector3(5.2f,1.12f,-0.55f),new Vector3(0.95f,0.08f,1.05f),new Color(.62f,.65f,.68f),false);
   Cyl(r,"FaucetPost",new Vector3(5.62f,1.38f,-0.55f),0.09f,0.28f,new Color(.75f,.77f,.8f));
   var faucet=Cyl(r,"FaucetArm",new Vector3(5.4f,1.64f,-0.55f),0.08f,0.5f,new Color(.75f,.77f,.8f));
   faucet.transform.localRotation=Quaternion.Euler(0f,0f,90f);
   foreach(float bz in new[]{-2.75f,-2.05f}) Cyl(r,"Burner",new Vector3(5.2f,1.13f,bz),0.52f,0.06f,new Color(.15f,.15f,.17f));
   Cyl(r,"Kettle",new Vector3(5.2f,1.34f,-2.75f),0.5f,0.23f,new Color(.75f,.77f,.8f));
   Box(r,"DishRack",new Vector3(5.25f,1.2f,0.35f),new Vector3(0.85f,0.18f,0.9f),new Color(.35f,.5f,.65f),false);
   for(int pl=0;pl<3;pl++){ var plate=Cyl(r,"RackPlate",new Vector3(5.25f,1.45f,0.12f+pl*0.24f),0.52f,0.05f,Color.white);
    plate.transform.localRotation=Quaternion.Euler(78f,0f,0f); }
   Box(r,"UtensilRail",new Vector3(5.72f,1.62f,-1.5f),new Vector3(0.06f,0.06f,2.4f),new Color(.62f,.64f,.66f),false);
   for(int ut=0;ut<3;ut++){
    var pan=Cyl(r,"Pan",new Vector3(5.66f,1.28f,-2.2f+ut*0.7f),0.46f,0.035f,new Color(.25f,.25f,.28f));
    pan.transform.localRotation=Quaternion.Euler(0f,0f,90f);
    Box(r,"PanHandle",new Vector3(5.66f,1.58f,-2.2f+ut*0.7f),new Vector3(0.07f,0.34f,0.07f),new Color(.15f,.15f,.17f),false);
   }
   // fridge magnets + handle, wardrobe door lines + handles
   foreach(var mg in new[]{new Vector3(4.5f,1.55f,1.3f),new Vector3(4.5f,1.3f,1.75f),new Vector3(4.5f,1.7f,1.9f)})
    Box(r,"Magnet",mg,new Vector3(0.05f,0.16f,0.16f),new Color(.85f,.3f,.25f),false);
   Box(r,"FridgeHandle",new Vector3(4.52f,1.25f,1.12f),new Vector3(0.07f,0.7f,0.07f),new Color(.62f,.64f,.66f),false);
   foreach(float wz in new[]{-1.75f,-1f,-0.25f})
    Box(r,"WardrobeLine",new Vector3(-4.58f,1.2f,wz),new Vector3(0.05f,2.25f,0.06f),new Color(.34f,.22f,.13f),false);
   foreach(float wz in new[]{-1.15f,-0.85f})
    Box(r,"WardrobeHandle",new Vector3(-4.55f,1.15f,wz),new Vector3(0.08f,0.42f,0.08f),new Color(.85f,.65f,.25f),false);
   // bedside table with lamp/book/clock, desk laptop + lamp + papers
   Box(r,"Bedside",new Vector3(-2.15f,0.32f,4.45f),new Vector3(0.85f,0.64f,0.8f),new Color(.5f,.36f,.22f),true);
   Cyl(r,"BedsideLamp",new Vector3(-2.3f,1.0f,4.55f),0.42f,0.24f,new Color(.92f,.85f,.72f));
   Sph(r,"BedsideBulb",new Vector3(-2.3f,0.9f,4.55f),Vector3.one*0.24f,new Color(1f,.88f,.6f));
   Box(r,"BedsideBook",new Vector3(-1.95f,0.7f,4.3f),new Vector3(0.42f,0.1f,0.32f),new Color(.3f,.65f,.3f),false);
   Box(r,"AlarmClock",new Vector3(-2.15f,0.78f,4.72f),new Vector3(0.4f,0.28f,0.12f),new Color(.12f,.12f,.14f),false);
   Box(r,"Laptop",new Vector3(-4.7f,0.82f,-3.6f),new Vector3(0.85f,0.06f,0.6f),new Color(.3f,.32f,.35f),false);
   var lapScreen=Box(r,"LaptopScreen",new Vector3(-4.7f,1.08f,-3.88f),new Vector3(0.85f,0.55f,0.05f),new Color(.35f,.55f,.75f),false);
   lapScreen.transform.localRotation=Quaternion.Euler(-12f,0f,0f);
   Cyl(r,"DeskLamp",new Vector3(-5.35f,1.12f,-3.25f),0.4f,0.24f,new Color(.25f,.55f,.4f));
   Box(r,"Papers",new Vector3(-4.05f,0.8f,-3.45f),new Vector3(0.55f,0.04f,0.75f),Color.white,false);
   // entry: shoe rack with shoes, coat hooks with jacket and cap
   foreach(float sy in new[]{0.22f,0.62f})
    Box(r,"ShoeShelf",new Vector3(-3.4f,sy,-4.55f),new Vector3(1.9f,0.08f,0.55f),new Color(.5f,.36f,.22f),false);
   foreach(float sx in new[]{-4.25f,-2.55f})
    Box(r,"ShoeRackSide",new Vector3(sx,0.42f,-4.55f),new Vector3(0.08f,0.85f,0.55f),new Color(.45f,.3f,.18f),false);
   var shoeC=new[]{new Color(.25f,.25f,.28f),new Color(.85f,.85f,.85f),new Color(.65f,.25f,.2f)};
   for(int sh2=0;sh2<3;sh2++) foreach(float sd in new[]{-0.16f,0.16f})
    Box(r,"Shoe",new Vector3(-3.95f+sh2*0.58f+sd,0.36f+(sh2==1?0.4f:0f),-4.5f),
        new Vector3(0.24f,0.16f,0.52f),shoeC[sh2],false);
   Box(r,"CoatBoard",new Vector3(5.1f,1.95f,-4.8f),new Vector3(1.5f,0.32f,0.08f),new Color(.5f,.36f,.22f),false);
   Box(r,"Jacket",new Vector3(4.85f,1.25f,-4.68f),new Vector3(0.62f,1.15f,0.18f),new Color(.25f,.4f,.65f),false);
   Sph(r,"Cap",new Vector3(5.5f,1.78f,-4.66f),new Vector3(0.42f,0.26f,0.42f),new Color(.85f,.3f,.25f));
   SignText(r,"بيتي",new Vector3(0,2.6f,-4.72f),180f,0.55f,new Color(.45f,.28f,.16f));
   return r;
  }
  GameObject FurnishKoshary(Vector3 at){
   var r=new GameObject("KosharyFurniture"); r.transform.SetParent(transform,false); r.transform.position=at;
   Box(r,"Counter",new Vector3(0,0.6f,4f),new Vector3(7f,1.2f,1.1f),new Color(.8f,.25f,.18f),true);
   Box(r,"CounterTop",new Vector3(0,1.28f,4f),new Vector3(7.3f,0.14f,1.35f),new Color(.92f,.9f,.85f),false);
   Box(r,"MenuBoard",new Vector3(0,2.3f,4.8f),new Vector3(4.5f,1.1f,0.12f),new Color(.12f,.3f,.2f),false);
   Cyl(r,"BigPot",new Vector3(-2.2f,1.65f,4f),0.95f,0.65f,new Color(.75f,.77f,.8f)); // حلة الكشري
   Cyl(r,"SaucePot",new Vector3(-0.6f,1.55f,4f),0.6f,0.45f,new Color(.65f,.2f,.12f));
   Cyl(r,"OnionTray",new Vector3(0.9f,1.45f,4f),0.7f,0.22f,new Color(.85f,.65f,.35f));
   for(int i=0;i<3;i++){ float x=-3.6f+i*3.6f;
    Cyl(r,"Table",new Vector3(x,0.5f,-0.5f),1.15f,0.1f,Color.white);
    Cyl(r,"TableLeg",new Vector3(x,0.25f,-0.5f),0.14f,0.5f,new Color(.4f,.4f,.42f));
    foreach(float s in new[]{-1f,1f}){ Cyl(r,"Stool",new Vector3(x+s*1f,0.48f,-0.5f),0.52f,0.07f,new Color(.2f,.45f,.8f));
     Cyl(r,"StoolLeg",new Vector3(x+s*1f,0.23f,-0.5f),0.11f,0.23f,new Color(.4f,.4f,.42f));
     Cyl(r,"StoolBase",new Vector3(x+s*1f,0.04f,-0.5f),0.42f,0.035f,new Color(.4f,.4f,.42f)); }
    Cyl(r,"Bowl",new Vector3(x,0.62f,-0.5f),0.42f,0.16f,new Color(.9f,.75f,.45f)); }
   Box(r,"Fridge",new Vector3(5.2f,1f,3.6f),new Vector3(1.3f,2f,1.1f),new Color(.85f,.88f,.9f),true);
   // Phase 6A detail: tile band, hanging lamps, shelves of jars, counter glass,
   // bowl rows, extra seating, Arabic menu/sign text
   for(int i=0;i<8;i++) Box(r,"Tile",new Vector3(-5.25f+i*1.5f,1.35f,4.8f),new Vector3(1.42f,0.55f,0.07f),
       i%2==0?new Color(.25f,.55f,.45f):Color.white,false);
   foreach(float lx in new[]{-3.6f,0f,3.6f}){
    Cyl(r,"LampCord",new Vector3(lx,2.85f,-0.5f),0.05f,0.7f,new Color(.2f,.2f,.2f));
    Cyl(r,"LampShade",new Vector3(lx,2.42f,-0.5f),0.62f,0.17f,new Color(.8f,.3f,.18f));
    var bulb=GameObject.CreatePrimitive(PrimitiveType.Sphere); bulb.name="Bulb";
    bulb.transform.SetParent(r.transform,false); bulb.transform.localPosition=new Vector3(lx,2.22f,-0.5f);
    bulb.transform.localScale=Vector3.one*0.3f; Destroy(bulb.GetComponent<Collider>());
    bulb.GetComponent<Renderer>().sharedMaterial=Mat(new Color(1f,.88f,.6f)); }
   Box(r,"Shelf",new Vector3(-5.6f,2.1f,3.4f),new Vector3(0.55f,0.09f,2.8f),new Color(.5f,.36f,.22f),false);
   var jarC=new[]{new Color(.85f,.6f,.2f),new Color(.7f,.25f,.15f),new Color(.4f,.65f,.3f),new Color(.9f,.8f,.5f)};
   for(int j=0;j<5;j++) Cyl(r,"Jar",new Vector3(-5.6f,2.42f,2.35f+j*0.55f),0.4f,0.55f,jarC[j%jarC.Length]);
   Box(r,"CounterGlass",new Vector3(1.9f,1.75f,4f),new Vector3(2.6f,0.85f,0.08f),new Color(.7f,.85f,.9f),false);
   for(int b=0;b<4;b++) Cyl(r,"BowlRow",new Vector3(-2.9f+b*0.75f,1.42f,3.55f),0.5f,0.18f,new Color(.9f,.75f,.45f));
   Box(r,"Sink",new Vector3(5.35f,0.55f,0.6f),new Vector3(1.1f,1.1f,2.2f),new Color(.75f,.78f,.8f),true);
   // ---- detail pass: counter dressing, table condiments, wall tiles ----
   for(int p=0;p<4;p++) // cream panels + foot rail on the counter front
    Box(r,"CounterPanel",new Vector3(-2.55f+p*1.7f,0.62f,3.42f),new Vector3(1.35f,0.85f,0.06f),
        new Color(.92f,.9f,.85f),false);
   var footRail=Cyl(r,"FootRail",new Vector3(0,0.22f,3.28f),0.09f,3.4f,new Color(.62f,.64f,.66f));
   footRail.transform.localRotation=Quaternion.Euler(0f,0f,90f);
   Box(r,"CashRegister",new Vector3(2.95f,1.58f,4.25f),new Vector3(0.85f,0.5f,0.7f),new Color(.25f,.27f,.3f),false);
   Box(r,"RegisterScreen",new Vector3(2.95f,1.95f,4.42f),new Vector3(0.7f,0.45f,0.07f),new Color(.35f,.55f,.75f),false);
   Box(r,"RegisterKeys",new Vector3(2.95f,1.42f,3.95f),new Vector3(0.75f,0.08f,0.4f),new Color(.85f,.85f,.82f),false);
   Box(r,"Scale",new Vector3(-3.25f,1.5f,4.1f),new Vector3(0.7f,0.32f,0.7f),new Color(.8f,.82f,.85f),false);
   Cyl(r,"ScalePan",new Vector3(-3.25f,1.72f,4.1f),0.62f,0.07f,new Color(.62f,.64f,.66f));
   Cyl(r,"BreadBasket",new Vector3(-1.55f,1.45f,3.62f),0.85f,0.24f,new Color(.65f,.45f,.25f));
   foreach(float bx in new[]{-1.75f,-1.4f}) Sph(r,"Bread",new Vector3(bx,1.62f,3.62f),
       new Vector3(0.5f,0.28f,0.42f),new Color(.85f,.65f,.38f));
   for(int bw=0;bw<3;bw++) Cyl(r,"StackedBowl",new Vector3(3.45f,1.45f+bw*0.17f,3.68f),
       0.52f,0.16f,new Color(.9f,.75f,.45f));
   // شطة ودقة bottles, tissue box and a plate on every table, extra stools
   for(int i=0;i<3;i++){ float x=-3.6f+i*3.6f;
    Cyl(r,"ShataBottle",new Vector3(x+0.32f,0.72f,-0.78f),0.16f,0.18f,new Color(.8f,.18f,.12f));
    Cyl(r,"DaqqaBottle",new Vector3(x+0.32f,0.72f,-0.42f),0.16f,0.18f,new Color(.45f,.28f,.14f));
    Box(r,"TissueBox",new Vector3(x-0.34f,0.66f,-0.5f),new Vector3(0.42f,0.2f,0.26f),new Color(.3f,.6f,.8f),false);
    Cyl(r,"SidePlate",new Vector3(x-0.05f,0.58f,-0.18f),0.4f,0.05f,Color.white);
    foreach(float s in new[]{-1f,1f}){ Cyl(r,"Stool",new Vector3(x,0.48f,-0.5f+s*1f),0.52f,0.07f,new Color(.85f,.45f,.15f));
     Cyl(r,"StoolLeg",new Vector3(x,0.23f,-0.5f+s*1f),0.11f,0.23f,new Color(.4f,.4f,.42f));
     Cyl(r,"StoolBase",new Vector3(x,0.04f,-0.5f+s*1f),0.42f,0.035f,new Color(.4f,.4f,.42f)); }
   }
   // tiled wainscot on both side walls, mirror, menu price bars
   foreach(float sd in new[]{-1f,1f}) for(int tl=0;tl<6;tl++)
    Box(r,"WallTile",new Vector3(sd*5.8f,0.85f,-3.75f+tl*1.5f),new Vector3(0.07f,0.62f,1.42f),
        tl%2==0?new Color(.25f,.55f,.45f):Color.white,false);
   Box(r,"MirrorFrame",new Vector3(-5.8f,2.05f,-2f),new Vector3(0.08f,1.25f,1.9f),new Color(.45f,.32f,.20f),false);
   Box(r,"Mirror",new Vector3(-5.74f,2.05f,-2f),new Vector3(0.05f,1.08f,1.72f),new Color(.7f,.85f,.9f),false);
   for(int mb=0;mb<3;mb++) Box(r,"MenuBar",new Vector3(-1.2f+mb*1.2f,1.92f,4.72f),
       new Vector3(0.9f,0.14f,0.05f),Color.white,false);
   // fridge drink rows behind glass, gas cylinder, crates, mop bucket, runner
   Box(r,"FridgeGlass",new Vector3(5.2f,1.3f,3.02f),new Vector3(1.05f,1.35f,0.06f),new Color(.7f,.85f,.9f),false);
   var canC=new[]{new Color(.85f,.25f,.2f),new Color(.25f,.5f,.85f),new Color(.3f,.7f,.35f)};
   for(int cn=0;cn<6;cn++) Cyl(r,"DrinkCan",new Vector3(4.85f+(cn%3)*0.35f,0.95f+(cn/3)*0.65f,3.12f),
       0.24f,0.22f,canC[cn%3]);
   Cyl(r,"GasCylinder",new Vector3(-4.65f,0.62f,4.3f),0.72f,0.62f,new Color(.85f,.45f,.12f));
   Cyl(r,"GasValve",new Vector3(-4.65f,1.34f,4.3f),0.2f,0.2f,new Color(.62f,.64f,.66f));
   Box(r,"Crate",new Vector3(5.25f,0.45f,-4.25f),Vector3.one*0.9f,new Color(.55f,.4f,.25f),true);
   Box(r,"Crate",new Vector3(5.25f,1.32f,-4.25f),Vector3.one*0.8f,new Color(.62f,.47f,.3f),false);
   Cyl(r,"MopBucket",new Vector3(-5.35f,0.32f,-4.35f),0.68f,0.32f,new Color(.85f,.7f,.2f));
   var mop=Cyl(r,"MopHandle",new Vector3(-5.55f,1.05f,-4.5f),0.07f,0.85f,new Color(.5f,.36f,.22f));
   mop.transform.localRotation=Quaternion.Euler(14f,0f,10f);
   Box(r,"Runner",new Vector3(0,0.045f,-2.9f),new Vector3(3.2f,0.035f,1.7f),new Color(.25f,.55f,.45f),false);
   Box(r,"RunnerIn",new Vector3(0,0.055f,-2.9f),new Vector3(2.7f,0.03f,1.25f),new Color(.75f,.72f,.68f),false);
   Box(r,"CounterShadow",new Vector3(0,0.035f,3.85f),new Vector3(7.6f,0.03f,1.9f),new Color(.45f,.25f,.35f),false);
   SignText(r,"كشري بالدقة والشطة",new Vector3(0,2.32f,4.68f),0f,0.52f,Color.white);
   SignText(r,"أهلاً بيك",new Vector3(0,2.65f,-4.72f),180f,0.55f,new Color(.7f,.2f,.15f));
   return r;
  }
  // Shaped Arabic wall text (fictional signage), one draw call per sign.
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
  // Combine a room root's static meshes by material (fans/signs/lights stay
  // dynamic); collider carriers keep colliders with renderers disabled.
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
