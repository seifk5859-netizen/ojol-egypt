using System.Collections.Generic; using UnityEngine;
using OjolEgypt.AI; using OjolEgypt.Vehicle;
namespace OjolEgypt.Jobs {
 // Phase 210 BIG LEAP 16 (jobs depth): the job is now VISIBLE in the
 // world, not just text. (1) Cargo on the bike matches the job: fragile
 // parcel with red stripe+tape, gas cylinder / water jerrycans strapped
 // at the sides, food bag, grocery bags, bouquet, envelope, catering
 // trays, pet carrier, battery+cables, rolled rug, VIP suitcase. Heavy
 // loads get straps; an urgent/late job pulses an amber beacon on the
 // cargo; damaged fragile cargo sits tilted. Cargo wobbles with speed.
 // (2) A person waits at the target: shop hand at pickup, the customer
 // at dropoff -- ready-model figure facing you, bouncing, speech bubble
 // with "!", ring at their feet. (3) Future stops of a multi-stop route
 // get dim numbered mini-markers so the whole route reads at a glance.
 // Renderer cost: cargo ~4-9, customer = 1 model, stops <=2x4.
 public class JobVisuals : MonoBehaviour {
  public static JobVisuals I;
  public bool CargoVisible=>cargoRoot&&cargoRoot.activeInHierarchy;
  public string CargoKind{get;private set;}="";
  public bool CustomerVisible=>customerRoot&&customerRoot.activeInHierarchy;
  public int FutureStopMarkers{get;private set;}
  GameObject cargoRoot, customerRoot, bubble;
  Transform cargoTilt, beacon;
  readonly List<GameObject> stopMarkers=new List<GameObject>();
  int builtJobId=-1; JobStage builtStage; JobType builtType; bool builtDamaged;
  static readonly Dictionary<Color,Material> Mats=new Dictionary<Color,Material>();
  static Material Mat(Color c,float smooth=0.25f){
   if(!Mats.TryGetValue(c,out var m)){
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    m.color=c;
    if(m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness",smooth);
    Mats[c]=m; }
   return m; }
  static GameObject Part(Transform parent,string name,PrimitiveType type,
                         Vector3 pos,Vector3 scale,Color col,
                         Vector3 euler=default,float smooth=0.25f){
   var go=GameObject.CreatePrimitive(type); go.name=name;
   var col2=go.GetComponent<Collider>(); if(col2) Destroy(col2);
   go.transform.SetParent(parent,false);
   go.transform.localPosition=pos; go.transform.localScale=scale;
   go.transform.localRotation=Quaternion.Euler(euler);
   go.GetComponent<Renderer>().sharedMaterial=Mat(col,smooth);
   return go; }
  void Awake(){ I=this; }
  public void ForceRefresh(){ builtJobId=-1; }
  void Update(){
   var j=JobSystem.I?.Active;
   if(j==null){ if(cargoRoot) cargoRoot.SetActive(false);
     if(customerRoot) customerRoot.SetActive(false);
     foreach(var s in stopMarkers) if(s) s.SetActive(false);
     FutureStopMarkers=0; CargoKind=""; return; }
   if(j.id!=builtJobId||j.stage!=builtStage||j.type!=builtType
      ||j.fragileDamaged!=builtDamaged) Rebuild(j);
   // cargo wobble + urgent beacon pulse
   if(cargoTilt){
     var bike=FindFirstObjectByType<MotorbikeController>();
     float kmh=bike?bike.SpeedKmh:0f;
     float wob=Mathf.Sin(Time.time*7f)*Mathf.Clamp01(kmh/55f)*4f;
     float tilt=j.fragileDamaged?14f:j.careScore<0.6f?7f:0f;
     cargoTilt.localRotation=Quaternion.Euler(0f,0f,wob+tilt); }
   if(beacon){
     bool urgent=j.late||j.timeLeft<25f;
     beacon.gameObject.SetActive(urgent);
     if(urgent){ float s=0.11f+0.05f*Mathf.Sin(Time.time*9f);
       beacon.localScale=new Vector3(s,s,s); } }
   // customer faces the player, bounces, bubble pulses
   if(customerRoot&&customerRoot.activeInHierarchy){
     var pl=JobSystem.I.player;
     Vector3 target=JobSystem.TargetOf(j);
     customerRoot.transform.position=new Vector3(target.x+1.55f,0f,target.z+1.55f);
     if(pl){ Vector3 d=pl.position-customerRoot.transform.position; d.y=0f;
       if(d.sqrMagnitude>0.04f)
         customerRoot.transform.rotation=Quaternion.LookRotation(d); }
     float bounce=Mathf.Abs(Mathf.Sin(Time.time*3.2f))*0.07f;
     var person=customerRoot.transform.Find("Person");
     if(person) person.localPosition=new Vector3(0f,0.9f+bounce,0f);
     if(bubble){ float bs=1f+0.12f*Mathf.Sin(Time.time*4f);
       bubble.transform.localScale=new Vector3(bs,bs,bs);
       if(Camera.main) bubble.transform.rotation=Camera.main.transform.rotation; } }
   // future stop markers breathe
   for(int i=0;i<stopMarkers.Count;i++){
     var s=stopMarkers[i]; if(!s||!s.activeInHierarchy) continue;
     var ch=s.transform.Find("StopChevron");
     if(ch){ ch.localPosition=new Vector3(0f,2.6f+Mathf.Sin(Time.time*2.4f+i)*0.25f,0f);
       ch.localRotation=Quaternion.Euler(45f,45f+Time.time*70f,0f); } }
  }
  void Rebuild(Job j){
   builtJobId=j.id; builtStage=j.stage; builtType=j.type;
   builtDamaged=j.fragileDamaged;
   BuildCargo(j); BuildCustomer(j); BuildStopMarkers(j);
  }
  void BuildCargo(Job j){
   if(cargoRoot) Destroy(cargoRoot);
   cargoRoot=null; cargoTilt=null; beacon=null; CargoKind="";
   if(j.stage!=JobStage.ToDropoff) return; // nothing on the bike yet
   var bike=FindFirstObjectByType<MotorbikeController>();
   if(!bike) return;
   Transform parent=bike.visual?bike.visual:bike.transform;
   cargoRoot=new GameObject("JobCargo");
   cargoRoot.transform.SetParent(parent,false);
   cargoRoot.transform.localPosition=new Vector3(0f,1.52f,-0.92f); // p210 on TOP of delivery box, visible in chase view
   var tilt=new GameObject("CargoTilt"); tilt.transform.SetParent(cargoRoot.transform,false);
   cargoTilt=tilt.transform;
   var card=new Color(.72f,.55f,.36f); var tape=new Color(.88f,.82f,.70f);
   var red=new Color(.85f,.15f,.12f); var dark=new Color(.16f,.16f,.18f);
   var strap=new Color(.10f,.12f,.20f);
   void Straps(float w,float h){
     Part(tilt.transform,"CargoStrap",PrimitiveType.Cube,
       new Vector3(0f,0f,0f),new Vector3(w+0.02f,h+0.02f,0.05f),strap);
     Part(tilt.transform,"CargoStrap2",PrimitiveType.Cube,
       new Vector3(0f,0f,0f),new Vector3(0.05f,h+0.02f,w+0.02f),strap); }
   switch(j.type){
    case JobType.GasCylinder:
     CargoKind="gas";
     Part(tilt.transform,"CargoGas",PrimitiveType.Cylinder,
       new Vector3(0.40f,-0.42f,0.05f),new Vector3(0.34f,0.42f,0.34f),
       new Color(.90f,.45f,.10f),default,0.45f);
     Part(tilt.transform,"CargoGasValve",PrimitiveType.Cylinder,
       new Vector3(0.40f,0.06f,0.05f),new Vector3(0.10f,0.08f,0.10f),dark);
     Part(tilt.transform,"CargoGasStrap",PrimitiveType.Cube,
       new Vector3(0.40f,-0.42f,0.05f),new Vector3(0.37f,0.07f,0.37f),strap);
     break;
    case JobType.Water:
     CargoKind="water";
     foreach(float sx in new[]{-0.42f,0.42f}){
       Part(tilt.transform,"CargoWater",PrimitiveType.Cube,
         new Vector3(sx,-0.45f,0.05f),new Vector3(0.30f,0.52f,0.24f),
         new Color(.20f,.55f,.85f),default,0.5f);
       Part(tilt.transform,"CargoWaterCap",PrimitiveType.Cylinder,
         new Vector3(sx,-0.14f,0.05f),new Vector3(0.09f,0.05f,0.09f),
         new Color(.95f,.80f,.15f)); }
     break;
    case JobType.Food: case JobType.Iftar:
     CargoKind="food";
     Part(tilt.transform,"CargoFoodBag",PrimitiveType.Cube,
       Vector3.zero,new Vector3(0.40f,0.44f,0.30f),new Color(.92f,.85f,.70f));
     Part(tilt.transform,"CargoFoodFold",PrimitiveType.Cube,
       new Vector3(0f,0.25f,0f),new Vector3(0.42f,0.07f,0.32f),
       new Color(.96f,.45f,.08f));
     Part(tilt.transform,"CargoFoodStripe",PrimitiveType.Cube,
       new Vector3(0f,-0.05f,-0.16f),new Vector3(0.30f,0.12f,0.02f),
       new Color(.96f,.45f,.08f));
     break;
    case JobType.Grocery: case JobType.Errand:
     CargoKind="grocery";
     foreach(float sx in new[]{-0.40f,0.40f}){
       Part(tilt.transform,"CargoBag",PrimitiveType.Cube,
         new Vector3(sx,-0.42f,0.05f),new Vector3(0.28f,0.44f,0.22f),
         sx<0?new Color(.95f,.90f,.80f):new Color(.55f,.75f,.45f));
       Part(tilt.transform,"CargoBagTop",PrimitiveType.Sphere,
         new Vector3(sx,-0.17f,0.05f),new Vector3(0.24f,0.14f,0.18f),
         new Color(.35f,.65f,.30f)); }
     break;
    case JobType.Flower:
     CargoKind="flower";
     Part(tilt.transform,"CargoBouquet",PrimitiveType.Cylinder,
       new Vector3(0f,-0.05f,0f),new Vector3(0.30f,0.30f,0.30f),
       new Color(.95f,.90f,.85f),new Vector3(18f,0f,0f));
     var cols=new[]{new Color(.90f,.25f,.35f),new Color(.95f,.75f,.20f),
                    new Color(.85f,.45f,.75f),new Color(.95f,.95f,.95f)};
     for(int i=0;i<4;i++)
       Part(tilt.transform,"CargoBloom",PrimitiveType.Sphere,
         new Vector3(-0.12f+0.08f*i,0.24f+(i%2)*0.07f,-0.05f),
         new Vector3(0.15f,0.15f,0.15f),cols[i]);
     break;
    case JobType.Document:
     CargoKind="document";
     Part(tilt.transform,"CargoEnvelope",PrimitiveType.Cube,
       new Vector3(0f,0.02f,-0.05f),new Vector3(0.44f,0.30f,0.04f),
       new Color(.95f,.92f,.82f),new Vector3(-12f,0f,0f));
     Part(tilt.transform,"CargoSeal",PrimitiveType.Cylinder,
       new Vector3(0f,0.02f,-0.09f),new Vector3(0.09f,0.02f,0.09f),red,
       new Vector3(90f,0f,0f));
     break;
    case JobType.Catering:
     CargoKind="catering";
     for(int i=0;i<3;i++)
       Part(tilt.transform,"CargoTray",PrimitiveType.Cylinder,
         new Vector3(0f,-0.16f+i*0.15f,0f),new Vector3(0.52f,0.06f,0.52f),
         i==2?new Color(.85f,.85f,.88f):new Color(.70f,.72f,.75f),default,0.6f);
     Part(tilt.transform,"CargoTrayLid",PrimitiveType.Sphere,
       new Vector3(0f,0.16f,0f),new Vector3(0.44f,0.18f,0.44f),
       new Color(.90f,.90f,.93f),default,0.65f);
     Straps(0.54f,0.55f);
     break;
    case JobType.PetVet:
     CargoKind="pet";
     Part(tilt.transform,"CargoCarrier",PrimitiveType.Cube,
       Vector3.zero,new Vector3(0.46f,0.36f,0.34f),new Color(.25f,.60f,.70f));
     for(int i=0;i<4;i++)
       Part(tilt.transform,"CargoGrille",PrimitiveType.Cube,
         new Vector3(-0.15f+i*0.10f,0f,-0.18f),new Vector3(0.03f,0.28f,0.02f),dark);
     Part(tilt.transform,"CargoHandle",PrimitiveType.Cube,
       new Vector3(0f,0.23f,0f),new Vector3(0.24f,0.04f,0.06f),dark);
     break;
    case JobType.JumpStart:
     CargoKind="battery";
     Part(tilt.transform,"CargoBattery",PrimitiveType.Cube,
       Vector3.zero,new Vector3(0.40f,0.30f,0.26f),dark);
     Part(tilt.transform,"CargoBattTop",PrimitiveType.Cube,
       new Vector3(0f,0.17f,0f),new Vector3(0.34f,0.05f,0.20f),
       new Color(.30f,.30f,.34f));
     Part(tilt.transform,"CargoCableR",PrimitiveType.Cylinder,
       new Vector3(-0.10f,0.22f,0f),new Vector3(0.16f,0.03f,0.16f),red);
     Part(tilt.transform,"CargoCableB",PrimitiveType.Cylinder,
       new Vector3(0.12f,0.22f,0f),new Vector3(0.16f,0.03f,0.16f),
       new Color(.10f,.10f,.12f));
     break;
    case JobType.FurnitureHelp:
     CargoKind="rug";
     Part(tilt.transform,"CargoRug",PrimitiveType.Cylinder,
       new Vector3(0f,0.05f,0f),new Vector3(0.24f,0.55f,0.24f),
       new Color(.65f,.20f,.25f),new Vector3(0f,0f,90f));
     Part(tilt.transform,"CargoRugBand",PrimitiveType.Cylinder,
       new Vector3(0f,0.05f,0f),new Vector3(0.26f,0.06f,0.26f),
       new Color(.90f,.75f,.35f),new Vector3(0f,0f,90f));
     break;
    case JobType.VipPassenger:
     CargoKind="suitcase";
     Part(tilt.transform,"CargoSuitcase",PrimitiveType.Cube,
       new Vector3(0.42f,-0.40f,0.05f),new Vector3(0.20f,0.52f,0.38f),
       new Color(.25f,.18f,.12f),default,0.5f);
     Part(tilt.transform,"CargoSuitTrim",PrimitiveType.Cube,
       new Vector3(0.42f,-0.40f,0.05f),new Vector3(0.22f,0.06f,0.40f),
       new Color(.85f,.70f,.30f),default,0.6f);
     break;
    case JobType.Passenger: case JobType.SchoolRun:
     CargoKind="passenger"; // the person rides; spare helmet on the rack
     Part(tilt.transform,"CargoHelmet",PrimitiveType.Sphere,
       new Vector3(0f,-0.02f,0f),new Vector3(0.30f,0.26f,0.32f),
       new Color(.95f,.80f,.15f),default,0.55f);
     Part(tilt.transform,"CargoVisor",PrimitiveType.Cube,
       new Vector3(0f,0.0f,0.15f),new Vector3(0.24f,0.09f,0.04f),
       new Color(.15f,.25f,.40f),default,0.7f);
     break;
    case JobType.PortCargo: // p257 wooden shipping crate, anchor stencil band
     CargoKind="portcrate";
     Part(tilt.transform,"CargoCrate",PrimitiveType.Cube,
       Vector3.zero,new Vector3(0.52f,0.44f,0.42f),new Color(.62f,.48f,.30f));
     foreach(float sx in new[]{-0.18f,0.18f})
       Part(tilt.transform,"CargoCrateSlat",PrimitiveType.Cube,
         new Vector3(sx,0f,-0.22f),new Vector3(0.08f,0.46f,0.02f),
         new Color(.45f,.32f,.18f));
     Part(tilt.transform,"CargoCrateBand",PrimitiveType.Cube,
       new Vector3(0f,0.10f,-0.22f),new Vector3(0.54f,0.10f,0.02f),
       new Color(.05f,.42f,.44f));
     Straps(0.54f,0.46f);
     break;
    case JobType.Seafood: // p272 ice box with fish + shrimp on top
     CargoKind="seafood";
     Part(tilt.transform,"CargoIceBox",PrimitiveType.Cube,
       Vector3.zero,new Vector3(0.54f,0.36f,0.42f),new Color(.85f,.92f,.95f));
     Part(tilt.transform,"CargoIceLid",PrimitiveType.Cube,
       new Vector3(0f,0.21f,0f),new Vector3(0.56f,0.08f,0.44f),
       new Color(.10f,.45f,.65f));
     Part(tilt.transform,"CargoFish",PrimitiveType.Sphere,
       new Vector3(-0.08f,0.30f,0f),new Vector3(0.42f,0.12f,0.16f),
       new Color(.72f,.78f,.84f),default,0.6f);
     Part(tilt.transform,"CargoShrimp",PrimitiveType.Sphere,
       new Vector3(0.20f,0.30f,0.08f),new Vector3(0.16f,0.12f,0.16f),
       new Color(.95f,.45f,.15f));
     Straps(0.56f,0.44f);
     break;
    case JobType.Luxor: // p273 souvenir crate + mini obelisk + scarab
     CargoKind="luxor";
     Part(tilt.transform,"CargoSouvenirCrate",PrimitiveType.Cube,
       Vector3.zero,new Vector3(0.54f,0.38f,0.42f),new Color(.72f,.34f,.20f));
     Part(tilt.transform,"CargoCrateBandLux",PrimitiveType.Cube,
       new Vector3(0f,0.10f,-0.22f),new Vector3(0.56f,0.10f,0.02f),
       new Color(.88f,.66f,.20f),default,0.6f);
     Part(tilt.transform,"CargoMiniObelisk",PrimitiveType.Cube,
       new Vector3(-0.16f,0.38f,0f),new Vector3(0.14f,0.42f,0.14f),
       new Color(.88f,.77f,.58f));
     Part(tilt.transform,"CargoObeliskTip",PrimitiveType.Sphere,
       new Vector3(-0.16f,0.64f,0f),new Vector3(0.15f,0.16f,0.15f),
       new Color(.95f,.72f,.20f),default,0.7f);
     Part(tilt.transform,"CargoScarab",PrimitiveType.Sphere,
       new Vector3(0.18f,0.26f,0.05f),new Vector3(0.22f,0.14f,0.18f),
       new Color(.10f,.72f,.74f),default,0.7f);
     Straps(0.56f,0.44f);
     break;
    case JobType.Aswan: // p274 spice crate + hibiscus sack + mini dome
     CargoKind="aswan";
     Part(tilt.transform,"CargoSpiceCrate",PrimitiveType.Cube,
       Vector3.zero,new Vector3(0.54f,0.38f,0.42f),new Color(.08f,.42f,.78f));
     Part(tilt.transform,"CargoCrateBandAsw",PrimitiveType.Cube,
       new Vector3(0f,0.10f,-0.22f),new Vector3(0.56f,0.10f,0.02f),
       new Color(.94f,.48f,.62f),default,0.6f);
     Part(tilt.transform,"CargoHibiscusSack",PrimitiveType.Sphere,
       new Vector3(-0.16f,0.34f,0f),new Vector3(0.30f,0.34f,0.30f),
       new Color(.62f,.10f,.30f));
     Part(tilt.transform,"CargoSpiceMound",PrimitiveType.Sphere,
       new Vector3(0.17f,0.30f,0.05f),new Vector3(0.26f,0.22f,0.26f),
       new Color(.94f,.62f,.08f),default,0.6f);
     Part(tilt.transform,"CargoMiniDome",PrimitiveType.Sphere,
       new Vector3(0.17f,0.48f,0.05f),new Vector3(0.20f,0.16f,0.20f),
       new Color(.08f,.68f,.66f),default,0.7f);
     Straps(0.56f,0.44f);
     break;
    case JobType.Siwa: // p275 date crate + salt sack + palm frond
     CargoKind="siwa";
     Part(tilt.transform,"CargoDateCrate",PrimitiveType.Cube,
       Vector3.zero,new Vector3(0.54f,0.38f,0.42f),new Color(.45f,.24f,.12f));
     Part(tilt.transform,"CargoCrateBandSiwa",PrimitiveType.Cube,
       new Vector3(0f,0.10f,-0.22f),new Vector3(0.56f,0.10f,0.02f),
       new Color(.05f,.45f,.40f),default,0.6f);
     Part(tilt.transform,"CargoSaltSack",PrimitiveType.Sphere,
       new Vector3(-0.16f,0.34f,0f),new Vector3(0.30f,0.34f,0.30f),
       new Color(.95f,.94f,.88f));
     Part(tilt.transform,"CargoDateMound",PrimitiveType.Sphere,
       new Vector3(0.17f,0.30f,0.05f),new Vector3(0.26f,0.22f,0.26f),
       new Color(.82f,.52f,.16f),default,0.6f);
     Part(tilt.transform,"CargoPalmFrond",PrimitiveType.Cube,
       new Vector3(0.17f,0.5f,0.05f),new Vector3(0.05f,0.3f,0.05f),
       new Color(.18f,.50f,.22f),default,0.7f);
     Straps(0.56f,0.44f);
     break;
    case JobType.Dahab: // p276 dive tank + mask crate + fins
     CargoKind="dahab";
     Part(tilt.transform,"CargoDiveCrate",PrimitiveType.Cube,
       Vector3.zero,new Vector3(0.54f,0.36f,0.42f),new Color(.02f,.42f,.78f));
     Part(tilt.transform,"CargoDiveTank",PrimitiveType.Cylinder,
       new Vector3(-0.15f,0.42f,0f),new Vector3(0.20f,0.52f,0.20f),
       new Color(.85f,.78f,.25f),default,0.7f);
     Part(tilt.transform,"CargoDiveMask",PrimitiveType.Cube,
       new Vector3(0.17f,0.34f,-0.10f),new Vector3(0.26f,0.14f,0.10f),
       new Color(.10f,.75f,.85f),default,0.8f);
     Part(tilt.transform,"CargoDiveFin",PrimitiveType.Cube,
       new Vector3(0.17f,0.52f,0.10f),new Vector3(0.08f,0.34f,0.30f),
       new Color(.96f,.45f,.08f),default,0.7f);
     Straps(0.56f,0.44f);
     break;
    case JobType.SaintCatherine: // p278 herb bundle + lantern crate
     CargoKind="catherine";
     Part(tilt.transform,"CargoHerbCrate",PrimitiveType.Cube,
       Vector3.zero,new Vector3(0.54f,0.36f,0.42f),new Color(.58f,.34f,.20f));
     Part(tilt.transform,"CargoHerbs",PrimitiveType.Sphere,
       new Vector3(-0.14f,0.38f,0f),new Vector3(0.34f,0.30f,0.34f),
       new Color(.18f,.50f,.22f),default,0.7f);
     Part(tilt.transform,"CargoLantern",PrimitiveType.Cylinder,
       new Vector3(0.17f,0.42f,0f),new Vector3(0.20f,0.42f,0.20f),
       new Color(1f,.78f,.38f),default,0.7f);
     Straps(0.56f,0.44f);
     break;
    case JobType.Fayoum: // p279 painted pottery crate
     CargoKind="fayoum";
     Part(tilt.transform,"CargoPotCrate",PrimitiveType.Cube,
       Vector3.zero,new Vector3(0.54f,0.34f,0.42f),new Color(.66f,.36f,.22f));
     Part(tilt.transform,"CargoPot",PrimitiveType.Sphere,
       new Vector3(-0.13f,0.36f,0f),new Vector3(0.32f,0.38f,0.32f),
       new Color(.10f,.34f,.72f),default,0.7f);
     Part(tilt.transform,"CargoPot2",PrimitiveType.Sphere,
       new Vector3(0.16f,0.32f,0f),new Vector3(0.26f,0.32f,0.26f),
       new Color(.05f,.50f,.50f),default,0.7f);
     Straps(0.56f,0.44f);
     break;
    case JobType.WhiteDesert: // p280 chalk-white crystal crate
     CargoKind="whitedesert";
     Part(tilt.transform,"CargoChalkCrate",PrimitiveType.Cube,
       Vector3.zero,new Vector3(0.54f,0.34f,0.42f),new Color(.92f,.88f,.78f));
     Part(tilt.transform,"CargoCrystal",PrimitiveType.Cube,
       new Vector3(-0.13f,0.38f,0f),new Vector3(0.2f,0.42f,0.2f),
       new Color(.75f,.92f,1f),default,0.7f);
     Part(tilt.transform,"CargoCrystal2",PrimitiveType.Cube,
       new Vector3(0.16f,0.33f,0f),new Vector3(0.16f,0.32f,0.16f),
       new Color(1f,.72f,.30f),default,0.7f);
     Straps(0.56f,0.44f);
     break;
    case JobType.Tourist: // p259 camera bag + mini pyramid souvenir
     CargoKind="tourist";
     Part(tilt.transform,"CargoCamBag",PrimitiveType.Cube,
       Vector3.zero,new Vector3(0.48f,0.38f,0.36f),new Color(.16f,.16f,.20f));
     Part(tilt.transform,"CargoCamLens",PrimitiveType.Cylinder,
       new Vector3(0f,0.02f,-0.24f),new Vector3(0.20f,0.10f,0.20f),
       new Color(.30f,.55f,.85f),new Vector3(90f,0f,0f),0.8f);
     var mini259=Part(tilt.transform,"CargoMiniPyramid",PrimitiveType.Cube,
       new Vector3(0.30f,0.24f,0.05f),new Vector3(0.26f,0.30f,0.26f),
       new Color(.85f,.62f,.18f),new Vector3(0f,45f,0f),0.6f);
     Straps(0.50f,0.40f);
     break;
    case JobType.Museum: // p260 artifact crate, gold mask stencil + teal band
     CargoKind="museum";
     Part(tilt.transform,"CargoArtifactCrate",PrimitiveType.Cube,
       Vector3.zero,new Vector3(0.52f,0.46f,0.44f),new Color(.55f,.40f,.24f));
     Part(tilt.transform,"CargoCrateBand",PrimitiveType.Cube,
       new Vector3(0f,0.12f,-0.23f),new Vector3(0.54f,0.12f,0.02f),
       new Color(.05f,.45f,.46f));
     Part(tilt.transform,"CargoMaskStencil",PrimitiveType.Sphere,
       new Vector3(0f,-0.08f,-0.23f),new Vector3(0.26f,0.32f,0.05f),
       new Color(.96f,.78f,.32f),default,0.7f);
     Straps(0.54f,0.48f);
     break;
    case JobType.Airport: // p261 suitcase with handle + travel stickers
     CargoKind="airport";
     Part(tilt.transform,"CargoSuitcase",PrimitiveType.Cube,
       Vector3.zero,new Vector3(0.50f,0.58f,0.30f),new Color(.04f,.48f,.52f));
     Part(tilt.transform,"CargoSuitcaseStrap",PrimitiveType.Cube,
       new Vector3(0f,0f,-0.16f),new Vector3(0.52f,0.12f,0.02f),
       new Color(.96f,.45f,.08f));
     Part(tilt.transform,"CargoSuitcaseHandle",PrimitiveType.Cube,
       new Vector3(0f,0.36f,0f),new Vector3(0.28f,0.07f,0.10f),
       new Color(.16f,.17f,.20f));
     Part(tilt.transform,"CargoSticker",PrimitiveType.Cube,
       new Vector3(-0.13f,0.14f,-0.16f),new Vector3(0.14f,0.14f,0.02f),
       new Color(.88f,.64f,.16f));
     Straps(0.52f,0.60f);
     break;
    case JobType.Resort: // p271 beach bag + rolled towel + snorkel mask
     CargoKind="resort";
     Part(tilt.transform,"CargoBeachBag",PrimitiveType.Cube,
       Vector3.zero,new Vector3(0.52f,0.44f,0.34f),
       new Color(.92f,.35f,.58f));
     Part(tilt.transform,"CargoBeachBagBand",PrimitiveType.Cube,
       new Vector3(0f,0.06f,-0.18f),new Vector3(0.54f,0.14f,0.02f),
       new Color(.10f,.72f,.74f));
     Part(tilt.transform,"CargoTowelRoll",PrimitiveType.Cylinder,
       new Vector3(0f,0.34f,0.02f),new Vector3(0.20f,0.26f,0.20f),
       new Color(.96f,.78f,.18f),new Vector3(0f,0f,90f));
     Part(tilt.transform,"CargoSnorkelMask",PrimitiveType.Cube,
       new Vector3(-0.14f,-0.10f,-0.19f),new Vector3(0.24f,0.12f,0.04f),
       new Color(.35f,.65f,.95f),default,0.7f);
     Straps(0.54f,0.46f);
     break;
    default: // Parcel / Pharmacy / fragile: taped box, red fragile stripe
     CargoKind=j.fragile?"fragile":"parcel";
     Part(tilt.transform,"CargoBox",PrimitiveType.Cube,
       Vector3.zero,new Vector3(0.46f,0.40f,0.38f),card);
     Part(tilt.transform,"CargoTape",PrimitiveType.Cube,
       new Vector3(0f,0.205f,0f),new Vector3(0.10f,0.02f,0.40f),tape);
     Part(tilt.transform,"CargoFragileStripe",PrimitiveType.Cube,
       new Vector3(0f,0.08f,-0.20f),new Vector3(0.48f,0.09f,0.02f),red);
     Part(tilt.transform,"CargoLabel",PrimitiveType.Cube,
       new Vector3(0f,-0.10f,-0.20f),new Vector3(0.22f,0.14f,0.02f),
       new Color(.97f,.97f,.95f));
     if(j.heavy) Straps(0.48f,0.42f);
     break;
   }
   if(j.heavy&&CargoKind!="catering"&&CargoKind!="gas")
     Part(tilt.transform,"CargoHeavyBand",PrimitiveType.Cube,
       new Vector3(0f,-0.30f,0f),new Vector3(0.95f,0.05f,0.45f),strap);
   var bc=Part(tilt.transform,"CargoBeacon",PrimitiveType.Sphere,
     new Vector3(0.30f,0.38f,-0.10f),new Vector3(0.11f,0.11f,0.11f),
     new Color(1f,0.55f,0.08f),default,0.8f);
   beacon=bc.transform; bc.SetActive(false);
  }
  void BuildCustomer(Job j){
   if(customerRoot) Destroy(customerRoot);
   customerRoot=new GameObject("JobCustomer");
   var person=new GameObject("Person");
   person.transform.SetParent(customerRoot.transform,false);
   person.transform.localPosition=new Vector3(0f,0.9f,0f);
   PedestrianVariants.Build(person); // ready-model figure, idle anim
   // ground ring so they read as "the person" from down the street
   var ring=Part(customerRoot.transform,"CustomerRing",PrimitiveType.Cylinder,
     new Vector3(0f,0.05f,0f),new Vector3(1.5f,0.05f,1.5f),
     JobSystem.IsPickupStage(j)?new Color(1f,0.72f,0.12f):new Color(0.35f,1f,0.45f));
   ring.GetComponent<Renderer>().shadowCastingMode=
     UnityEngine.Rendering.ShadowCastingMode.Off;
   // speech bubble with "!" -- they are waiting for YOU
   bubble=new GameObject("CustomerBubble");
   bubble.transform.SetParent(customerRoot.transform,false);
   bubble.transform.localPosition=new Vector3(0.50f,2.30f,0f);
   Part(bubble.transform,"BubbleBody",PrimitiveType.Sphere,
     Vector3.zero,new Vector3(0.72f,0.58f,0.12f),new Color(.98f,.97f,.94f));
   Part(bubble.transform,"BubbleTail",PrimitiveType.Cube,
     new Vector3(-0.16f,-0.24f,0f),new Vector3(0.12f,0.12f,0.06f),
     new Color(.98f,.97f,.94f),new Vector3(0f,0f,45f));
   var tm=new GameObject("BubbleBang").AddComponent<TextMesh>();
   tm.transform.SetParent(bubble.transform,false);
   tm.transform.localPosition=new Vector3(0f,0f,-0.08f);
   tm.text="!"; tm.fontSize=64; tm.characterSize=0.011f;
   tm.anchor=TextAnchor.MiddleCenter; tm.alignment=TextAlignment.Center;
   tm.color=new Color(.96f,.45f,.08f);
   Vector3 target=JobSystem.TargetOf(j);
   customerRoot.transform.position=new Vector3(target.x+1.55f,0f,target.z+1.55f);
  }
  void BuildStopMarkers(Job j){
   foreach(var s in stopMarkers) if(s) Destroy(s);
   stopMarkers.Clear(); FutureStopMarkers=0;
   if(j.stage!=JobStage.ToDropoff||j.StopsTotal<=1) return;
   for(int i=j.stopIndex+1;i<j.StopsTotal;i++){
     var root=new GameObject("FutureStop"+(i+1));
     Vector3 p=j.stops[i];
     root.transform.position=new Vector3(p.x,0f,p.z);
     var dim=new Color(.45f,.70f,1f);
     Part(root.transform,"StopBeam",PrimitiveType.Cylinder,
       new Vector3(0f,5f,0f),new Vector3(0.55f,5f,0.55f),dim);
     Part(root.transform,"StopRing",PrimitiveType.Cylinder,
       new Vector3(0f,0.06f,0f),new Vector3(5.5f,0.06f,5.5f),dim);
     var ch=Part(root.transform,"StopChevron",PrimitiveType.Cube,
       new Vector3(0f,2.6f,0f),new Vector3(0.6f,0.6f,0.6f),dim,
       new Vector3(45f,45f,0f));
     var tm=new GameObject("StopNumber").AddComponent<TextMesh>();
     tm.transform.SetParent(root.transform,false);
     tm.transform.localPosition=new Vector3(0f,3.6f,0f);
     tm.text=(i+1).ToString(); tm.fontSize=72; tm.characterSize=0.02f;
     tm.anchor=TextAnchor.MiddleCenter; tm.alignment=TextAlignment.Center;
     tm.color=Color.white;
     stopMarkers.Add(root); FutureStopMarkers++; }
  }
 }
}
