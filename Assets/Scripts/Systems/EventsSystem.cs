using System.Collections.Generic; using UnityEngine;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.UI;
namespace OjolEgypt.Systems {
 // Phase 9 events/mini-games, rotating by in-game day:
 //  Ramadan  - lantern strings over main streets + light 8 lantern checkpoints
 //  Wedding  - decorated convoy loops the block; ride through 6 confetti gates
 //  Market   - rush: grab 10 glowing crates around the market street
 // Checkpoint mini-game: drive/walk through the glowing ring before the timer;
 // generous time, cash + XP reward, never punishes failure. Decorations are
 // emissive primitives (no extra lights) and respect reduceFlashing.
 public enum EventKind { Ramadan, Wedding, MarketRush }
 public class EventsSystem : MonoBehaviour {
  public static EventsSystem I; public Transform player;
  public EventKind Kind { get; private set; }
  public bool MiniActive { get; private set; }
  public int Got { get; private set; } public int Need { get; private set; }
  public float TimeLeft { get; private set; }
  readonly List<GameObject> decor=new List<GameObject>();
  readonly List<Transform> convoy=new List<Transform>();
  readonly List<Material> glowMats=new List<Material>();
  GameObject ring; int lastDay=-1; float convoyT, hornT;
  static readonly Dictionary<Color,Material> Mats=new Dictionary<Color,Material>();
  static Material Mat(Color c,bool glow=false){ var key=glow?new Color(c.r,c.g,c.b,0.5f):c;
   if(!Mats.TryGetValue(key,out var m)){ m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    m.color=c; if(m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness",0.18f); // p59 matte decor
    if(glow){ m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor",c*1.6f); } Mats[key]=m; } return m; }
  void Awake(){ I=this; }
  void OnDestroy(){ if(I==this) I=null; }
  void Start(){ SaveSystem.EnsureLoaded(); Setup(SaveSystem.Data.day); }
  public static EventKind KindForDay(int day)=>(EventKind)(((day%3)+3)%3);
  public string Title=>Kind==EventKind.Ramadan?"🌙 رمضان كريم — نوّر الفوانيس"
    :Kind==EventKind.Wedding?"💒 زفة فرح — عدّي من بوابات الاحتفال":"🛒 زحمة السوق — اجمع الصناديق";
  public void Setup(int day){ Kind=KindForDay(day); lastDay=day;
   foreach(var g in decor) if(g) Destroy(g); decor.Clear(); convoy.Clear(); glowMats.Clear();
   if(Kind==EventKind.Ramadan) BuildLanterns();
   else if(Kind==EventKind.Wedding) BuildConvoy();
   else BuildCrates();
   foreach(var g in decor) if(g) StaticCombiner.Combine(g.transform,"P58Decor"); // p58: glow pulse rides shared materials
   StartMini(); }
  void Update(){ var d=SaveSystem.Data;
   if(d.day!=lastDay&&lastDay>0){ Setup(d.day); Say(Title+" — حدث النهاردة بدأ!"); }
   float pulse=d.reduceFlashing?1f:0.75f+0.45f*Mathf.Sin(Time.time*3f);
   foreach(var m in glowMats) if(m) m.SetColor("_EmissionColor",m.color*1.6f*pulse);
   if(convoy.Count>0){ convoyT+=Time.deltaTime*0.045f; hornT-=Time.deltaTime;
    for(int i=0;i<convoy.Count;i++){ float t=convoyT-i*0.035f;
     float x=Mathf.Cos(t)*120f, z=Mathf.Sin(t)*120f;
     convoy[i].position=new Vector3(x,0.7f,z);
     convoy[i].rotation=Quaternion.LookRotation(new Vector3(-Mathf.Sin(t),0,Mathf.Cos(t))); }
    if(hornT<=0f&&player&&Vector3.Distance(player.position,convoy[0].position)<70f){
     hornT=Random.Range(4f,9f); if(AudioManager.I) AudioManager.I.Horn(); } }
   if(!MiniActive||!player||!ring) return;
   TimeLeft-=Time.deltaTime;
   ring.transform.Rotate(0f,90f*Time.deltaTime,0f);
   if(TimeLeft<=0f){ MiniActive=false; ring.SetActive(false);
     Say("الحدث خلص المرة دي، مفيش مشكلة — ارجع بكرة 🎉"); return; }
   if(Vector3.Distance(player.position,ring.transform.position)<5f) Collect(); }
  void StartMini(){ Got=0; Need=Kind==EventKind.Ramadan?8:Kind==EventKind.Wedding?6:10;
   TimeLeft=Need*45f; MiniActive=true; PlaceRing(); }
  void PlaceRing(){ if(!ring){ ring=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
     ring.name="EventRing"; Destroy(ring.GetComponent<Collider>());
     ring.transform.localScale=new Vector3(7f,0.25f,7f);
     var m=Mat(new Color(1f,.75f,.15f),true); ring.GetComponent<Renderer>().sharedMaterial=m; glowMats.Add(m); }
   ring.SetActive(true);
   Vector3 c=player?player.position:Vector3.zero;
   float a=Random.Range(0f,Mathf.PI*2f), r=Random.Range(60f,180f);
   Vector3 p=Kind==EventKind.MarketRush
     ? new Vector3(Random.Range(-60f,60f),0.4f,Random.Range(-160f,160f)) // market column area
     : c+new Vector3(Mathf.Cos(a)*r,0f,Mathf.Sin(a)*r);
   ring.transform.position=new Vector3(Mathf.Clamp(p.x,-400f,400f),0.4f,Mathf.Clamp(p.z,-400f,400f)); }
  public void Collect(){ if(!MiniActive) return; Got++;
   if(Kind==EventKind.Ramadan){ SaveSystem.Data.lanternsLit++; }
   if(AudioManager.I) AudioManager.I.Pickup();
   if(Got>=Need){ MiniActive=false; if(ring) ring.SetActive(false);
     int reward=Kind==EventKind.Wedding?220:180;
     EconomySystem.Earn(reward,"event "+Kind); EconomySystem.AddXp(40);
     SaveSystem.Data.eventWins++; SaveSystem.Save();
     Say($"🎉 خلصت حدث النهاردة! +{reward} ج.م"); if(AudioManager.I) AudioManager.I.Cash(); }
   else { Say($"{Title.Split('—')[0]} {Got}/{Need} ⭐"); PlaceRing(); } }
  void Say(string m){ if(Toast.I) Toast.I.Show(m); }
  GameObject Box(Transform parent,Vector3 pos,Vector3 scale,Color c,bool glow=false){
   var g=GameObject.CreatePrimitive(PrimitiveType.Cube); g.transform.SetParent(parent,false);
   g.transform.localPosition=pos; g.transform.localScale=scale; Destroy(g.GetComponent<Collider>());
   var m=Mat(c,glow); g.GetComponent<Renderer>().sharedMaterial=m; if(glow) glowMats.Add(m); return g; }
  void BuildLanterns(){ var root=new GameObject("RamadanDecor"); decor.Add(root);
   Color[] cols={new Color(1f,.6f,.1f),new Color(.9f,.2f,.3f),new Color(.2f,.8f,.5f),new Color(.3f,.5f,1f)};
   for(int s=0;s<6;s++){ float z=-195f+s*78f; // strings across main east-west streets
    for(int i=0;i<9;i++){ float x=-64f+i*16f; float sag=6.2f-Mathf.Sin(i/8f*Mathf.PI)*1.1f;
     Box(root.transform,new Vector3(x,sag,z),new Vector3(0.08f,0.7f,0.08f),Color.black);
     Box(root.transform,new Vector3(x,sag-0.65f,z),new Vector3(0.55f,0.8f,0.55f),cols[(i+s)%4],true);
     Box(root.transform,new Vector3(x,sag-0.18f,z),new Vector3(0.7f,0.14f,0.7f),new Color(.85f,.65f,.2f)); } }
   // crescent over market entrance
   Box(root.transform,new Vector3(0,11f,-170f),new Vector3(3.2f,3.2f,0.3f),new Color(1f,.85f,.25f),true); }
  void BuildConvoy(){ Color[] cols={Color.white,new Color(.9f,.3f,.4f),new Color(.3f,.5f,.9f),new Color(.95f,.75f,.2f)};
   for(int i=0;i<4;i++){ var car=new GameObject("WeddingCar"+i); decor.Add(car); convoy.Add(car.transform);
    Box(car.transform,new Vector3(0,0.55f,0),new Vector3(1.8f,0.7f,4.2f),cols[i]);
    Box(car.transform,new Vector3(0,1.15f,-0.2f),new Vector3(1.6f,0.6f,2.2f),new Color(.15f,.2f,.3f));
    for(int w=0;w<4;w++) Box(car.transform,new Vector3(w%2==0?-0.85f:0.85f,0.32f,w<2?1.35f:-1.35f),
      new Vector3(0.3f,0.64f,0.64f),Color.black);
    // ribbons + flowers (emissive pops, no lights)
    Box(car.transform,new Vector3(0,1.55f,0.6f),new Vector3(1.2f,0.25f,0.8f),new Color(1f,.45f,.65f),true);
    Box(car.transform,new Vector3(-0.7f,1.0f,2.1f),new Vector3(0.35f,0.35f,0.2f),new Color(1f,.3f,.4f),true);
    Box(car.transform,new Vector3(0.7f,1.0f,2.1f),new Vector3(0.35f,0.35f,0.2f),Color.white,true); } }
  void BuildCrates(){ var root=new GameObject("MarketRushDecor"); decor.Add(root);
   for(int i=0;i<24;i++){ float x=(i%2==0?-11f:11f)+Random.Range(-2f,2f), z=-170f+i*15f;
    Box(root.transform,new Vector3(x,0.45f,z),new Vector3(1.1f,0.9f,1.1f),new Color(.65f,.45f,.25f));
    Box(root.transform,new Vector3(x,1.05f,z),new Vector3(0.9f,0.35f,0.9f),
      i%3==0?new Color(.9f,.45f,.15f):i%3==1?new Color(.35f,.75f,.3f):new Color(.9f,.25f,.25f),i%4==0); } }
 }
}
