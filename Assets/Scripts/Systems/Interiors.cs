using System.Collections.Generic; using UnityEngine; using UnityEngine.InputSystem;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player;
namespace OjolEgypt.Systems {
 // Enterable places: walk/ride into marker -> service. Home + koshary are walk-in
 // rooms instead (walkIn=true, built by Interiors below); the rest stay instant.
 public class Place : MonoBehaviour {
  public string placeName; public Vector3 interiorPos; public string service; // fuel/repair/food/rest/customize/house
  public Transform player; public bool walkIn; float cooldown;
  void Update(){ cooldown-=Time.deltaTime;
   if(!walkIn&&player&&cooldown<=0&&Vector3.Distance(player.position,transform.position)<3.2f){ cooldown=3f; Enter(); } }
  void Enter(){ var d=SaveSystem.Data; string msg="";
   switch(service){
    case "fuel": int cost=Mathf.RoundToInt((100f-d.fuel)*1f); if(EconomySystem.Spend(cost)){d.fuel=100f;msg="فوّلت بنزين ⛽";} break;
    case "repair": int rc=EconomySystem.RepairCost(100f-d.bikeHealth); if(EconomySystem.Spend(rc)){d.bikeHealth=100f;msg="الموتوسيكل اتصلح 🔧";} break;
    case "food": if(EconomySystem.Spend(40)){d.stamina=100f;d.mealsEaten++;msg="أكلت وشربت، طاقتك كاملة 🍲";} break;
    case "rest": d.stamina=100f; d.dayTime=7f; d.day++; d.sleeps++; msg="نمت وصحيت فايق ☀️"; break;
    case "customize": d.outfit=(d.outfit+1)%6; msg="غيّرت اللبس 👕"; break;
    case "house": int hc=800*(d.houseTier+1); if(d.houseTier<3&&EconomySystem.Spend(hc)){d.houseTier++;msg="بيتك كبر 🏠";} else msg="البيت في أعلى مستوى"; break;
   }
   SaveSystem.Save(); Debug.Log(placeName+": "+msg);
   if(AudioManager.I) AudioManager.I.Click();
   if(UI.Toast.I) UI.Toast.I.Show(placeName+" — "+msg);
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
   if((kb!=null&&kb.eKey.wasPressedThisFrame)||(armed&&dwell>1.5f)){ cooldown=2.5f; dwell=0f; prompted=false; armed=false; onUse?.Invoke(); }
  }
 }
 // Walk-in interiors: home + koshary shop rooms built from primitives far east of
 // the city (x=900/970), door triggers teleport the on-foot player in/out.
 // No ceiling + no camera collision yet, so the third-person cam can clip walls.
 public class Interiors : MonoBehaviour {
  public PlayerController player;
  static readonly Dictionary<Color,Material> Mats=new Dictionary<Color,Material>();
  static Material Mat(Color c){ if(!Mats.TryGetValue(c,out var m)){
   m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard")); m.color=c; Mats[c]=m; } return m; }
  static readonly Vector3 HomeAt=new Vector3(900f,0,0), KosharyAt=new Vector3(970f,0,0);
  bool marked; float markTimer;
 void Update(){ if(marked) return; markTimer-=Time.deltaTime; if(markTimer>0f) return; markTimer=0.5f;
   var places=FindObjectsByType<Place>(FindObjectsSortMode.None); if(places.Length==0) return;
   foreach(var p in places) if(p.service=="rest"||p.service=="food") p.walkIn=true; // replaced by rooms
   marked=true; }
 void Start(){
   Room("HomeInterior",HomeAt,new Color(.92f,.85f,.72f),new Color(.55f,.38f,.25f));
   FurnishHome(HomeAt);
   Room("KosharyInterior",KosharyAt,new Color(.95f,.9f,.8f),new Color(.75f,.72f,.68f));
   FurnishKoshary(KosharyAt);
   // doors: outside spots match the city home marker + Shop_Koshary model position
   Door(new Vector3(-24f,0,-28.5f),HomeAt+new Vector3(0,0.2f,-1.2f),"ادخل بيتك 🏠");
   Door(HomeAt+new Vector3(0,0,-4.6f),new Vector3(-24f,0.2f,-32.5f),"اخرج للشارع 🚪");
   Door(new Vector3(14f,0,12.5f),KosharyAt+new Vector3(0,0.2f,-1.2f),"ادخل محل الكشري 🍲");
   Door(KosharyAt+new Vector3(0,0,-4.6f),new Vector3(14f,0.2f,8.5f),"اخرج للشارع 🚪");
   Point(HomeAt+new Vector3(-3.6f,0,3.2f),"نام على السرير 🛏️",Sleep);
   Point(HomeAt+new Vector3(3.4f,0,2.6f),"ريّح على الكنبة 🛋️",()=>{
    var d=SaveSystem.Data; d.stamina=Mathf.Min(100f,d.stamina+35f); SaveSystem.Save();
    if(UI.Toast.I) UI.Toast.I.Show("ريّحت شوية، طاقتك زادت 🛋️"); });
   Point(KosharyAt+new Vector3(0,0,3.4f),"اطلب كشري (٤٠ ج.م) 🍲",Eat);
   Point(KosharyAt+new Vector3(-3.4f,0,-0.5f),"اقعد كل على الترابيزة 🍽️",Eat);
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
  void Sleep(){ var d=SaveSystem.Data; d.stamina=100f; d.dayTime=7f; d.day++; d.sleeps++; SaveSystem.Save();
   if(UI.Toast.I) UI.Toast.I.Show("نمت وصحيت فايق ☀️ يوم جديد يا كابتن");
   if(AudioManager.I) AudioManager.I.Click(); }
  void Eat(){ var d=SaveSystem.Data;
   if(EconomySystem.Spend(40)){ d.stamina=100f; d.mealsEaten++; SaveSystem.Save();
    if(UI.Toast.I) UI.Toast.I.Show("كشري بالدقة والشطة 🍲 طاقتك كاملة");
    if(AudioManager.I) AudioManager.I.Cash(); }
   else if(UI.Toast.I) UI.Toast.I.Show("معكش ٤٠ ج.م للكشري 😅"); }
  void Room(string name,Vector3 at,Color wall,Color floor){
   var r=new GameObject(name); r.transform.SetParent(transform,false); r.transform.position=at;
   Box(r,"Floor",new Vector3(0,-0.1f,0),new Vector3(12f,0.2f,10f),floor,true);
   Box(r,"WallBack",new Vector3(0,1.6f,5f),new Vector3(12f,3.2f,0.3f),wall,true);
   Box(r,"WallL",new Vector3(-6f,1.6f,0),new Vector3(0.3f,3.2f,10f),wall,true);
   Box(r,"WallR",new Vector3(6f,1.6f,0),new Vector3(0.3f,3.2f,10f),wall,true);
   // front wall with a door gap in the middle
   Box(r,"WallFL",new Vector3(-3.6f,1.6f,-5f),new Vector3(4.8f,3.2f,0.3f),wall,true);
   Box(r,"WallFR",new Vector3(3.6f,1.6f,-5f),new Vector3(4.8f,3.2f,0.3f),wall,true);
   Box(r,"WallTop",new Vector3(0,2.9f,-5f),new Vector3(2.4f,0.6f,0.3f),wall,true);
   Box(r,"Window",new Vector3(-3f,1.9f,4.8f),new Vector3(2.2f,1.3f,0.12f),new Color(.75f,.88f,1f),false);
   Box(r,"Window",new Vector3(3f,1.9f,4.8f),new Vector3(2.2f,1.3f,0.12f),new Color(.75f,.88f,1f),false);
   var lamp=new GameObject("RoomLight"); lamp.transform.SetParent(r.transform,false);
   lamp.transform.localPosition=new Vector3(0,2.9f,0);
   var li=lamp.AddComponent<Light>(); li.type=LightType.Point; li.range=15f; li.intensity=1.1f;
   li.color=new Color(1f,.88f,.7f); li.shadows=LightShadows.None;
  }
  void FurnishHome(Vector3 at){
   var r=new GameObject("HomeFurniture"); r.transform.SetParent(transform,false); r.transform.position=at;
   Box(r,"Rug",new Vector3(0,0.03f,0.5f),new Vector3(5f,0.06f,3.6f),new Color(.65f,.18f,.2f),false);
   Box(r,"Bed",new Vector3(-3.8f,0.35f,3.4f),new Vector3(2.2f,0.7f,3.4f),new Color(.35f,.5f,.8f),true);
   Box(r,"Pillow",new Vector3(-3.8f,0.8f,4.5f),new Vector3(1.4f,0.25f,0.8f),Color.white,false);
   Box(r,"Wardrobe",new Vector3(-5.2f,1.2f,-1f),new Vector3(1.2f,2.4f,3f),new Color(.45f,.3f,.18f),true);
   Box(r,"Sofa",new Vector3(3.6f,0.45f,3.2f),new Vector3(3.4f,0.9f,1.2f),new Color(.25f,.55f,.4f),true);
   Box(r,"SofaBack",new Vector3(3.6f,1f,3.85f),new Vector3(3.4f,1.1f,0.35f),new Color(.2f,.45f,.33f),false);
   Box(r,"TV",new Vector3(3.6f,1.1f,-4.6f),new Vector3(2.4f,1.3f,0.15f),new Color(.08f,.1f,.14f),false);
   Box(r,"Table",new Vector3(0.5f,0.45f,-2.5f),new Vector3(1.8f,0.12f,1.2f),new Color(.5f,.36f,.22f),true);
   Box(r,"KitchenCounter",new Vector3(5.2f,0.55f,-1.5f),new Vector3(1.2f,1.1f,3.4f),new Color(.85f,.85f,.82f),true);
   Cyl(r,"Pot",new Vector3(5.2f,1.25f,-2.2f),0.55f,0.35f,new Color(.7f,.72f,.75f));
  }
  void FurnishKoshary(Vector3 at){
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
    foreach(float s in new[]{-1f,1f}) Cyl(r,"Stool",new Vector3(x+s*1f,0.28f,-0.5f),0.55f,0.12f,new Color(.2f,.45f,.8f));
    Cyl(r,"Bowl",new Vector3(x,0.62f,-0.5f),0.42f,0.16f,new Color(.9f,.75f,.45f)); }
   Box(r,"Fridge",new Vector3(5.2f,1f,3.6f),new Vector3(1.3f,2f,1.1f),new Color(.85f,.88f,.9f),true);
  }
  static void Cyl(GameObject parent,string name,Vector3 pos,float diameter,float height,Color c){
   var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder); go.name=name;
   go.transform.SetParent(parent.transform,false); go.transform.localPosition=pos;
   go.transform.localScale=new Vector3(diameter,height,diameter);
   Destroy(go.GetComponent<Collider>()); go.GetComponent<Renderer>().sharedMaterial=Mat(c); }
  static GameObject Box(GameObject parent,string name,Vector3 pos,Vector3 size,Color color,bool collide){
   var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name;
   go.transform.SetParent(parent.transform,false); go.transform.localPosition=pos; go.transform.localScale=size;
   go.GetComponent<Renderer>().sharedMaterial=Mat(color);
   if(!collide){ go.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    Destroy(go.GetComponent<Collider>()); }
   return go; }
 }
}
