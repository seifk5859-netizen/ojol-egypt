using System.Collections.Generic; using UnityEngine;
using OjolEgypt.AI; using OjolEgypt.City; using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player; using OjolEgypt.Vehicle;
namespace OjolEgypt.Systems {
 // Light-touch traffic police: only offences a nearby, line-of-sight police car can
 // see count. First offence = warning, repeats = small fine (capped at your cash,
 // never negative). Warnings forgive themselves after 2 clean minutes.
 // Red-light offences read the same TrafficLights phase the visible lamps and
 // traffic use (phase 6 grid), along the player's approach axis.
 public class PoliceSystem : MonoBehaviour {
  public static PoliceSystem I;
  public MotorbikeController bike; public PlayerController player;
  public float speedLimitKmh=50f, offenceKmh=58f, sightRange=48f, fineEgp=40f; // p221
  readonly List<Transform> cops=new List<Transform>();
  readonly List<GameObject> sirensR=new List<GameObject>(), sirensB=new List<GameObject>();
  int warnings; float cooldown, cleanTimer, scanTimer, speedingFor; string lastCell="";
  void Awake(){ I=this; }
  void Start(){
   foreach(var t in FindObjectsByType<TrafficAI>(FindObjectsSortMode.None))
    if(t.kind==VehicleKind.Police){ cops.Add(t.transform);
     foreach(var c in t.GetComponentsInChildren<Transform>(true)){
      if(c.name=="SirenR") sirensR.Add(c.gameObject);
      if(c.name=="SirenB") sirensB.Add(c.gameObject); } }
  }
  public static bool LightIsRed(Vector3 p,bool northSouth=true)=>
   TrafficLights.StateAt(p,northSouth)==TrafficLights.State.Red;
  void Update(){
   bool alert=cooldown>14f; // flash fast right after an offence, slow otherwise
   bool phase=((int)(Time.time/(alert?0.22f:0.6f))%2)==0;
   foreach(var s in sirensR) if(s) s.SetActive(phase);
   foreach(var s in sirensB) if(s) s.SetActive(!phase);
   cooldown-=Time.deltaTime; cleanTimer-=Time.deltaTime;
   if(cleanTimer<=0f&&warnings>0){ warnings=0; }
   scanTimer-=Time.deltaTime; if(scanTimer>0f||!bike||!player||!player.Riding) return;
   scanTimer=0.2f;
   float kmh=bike.SpeedKmh; Vector3 p=bike.transform.position;
   string offence=null;
   if(kmh>offenceKmh){ speedingFor+=0.2f; if(speedingFor>1.4f) offence="سرعة زيادة"; } else speedingFor=0f;
   // red-light-ish: crossing an intersection centre fast while its phase is red
   float gx=p.x/78f, gz=p.z/78f;
   var vel=bike.GetComponent<Rigidbody>().linearVelocity;
   bool northSouth=Mathf.Abs(vel.z)>=Mathf.Abs(vel.x); // approach axis
   if(Mathf.Abs(gx-Mathf.Round(gx))<0.07f&&Mathf.Abs(gz-Mathf.Round(gz))<0.07f&&kmh>32f&&LightIsRed(p,northSouth)){
    string cell=Mathf.Round(gx)+","+Mathf.Round(gz);
    if(cell!=lastCell){ offence="عدّيت إشارة حمرا"; lastCell=cell; }
   }
   if(offence==null||cooldown>0f) return;
   if(!CopCanSee(p)) return; // nobody saw it, no punishment
   cooldown=20f; cleanTimer=120f; speedingFor=0f;
   if(warnings==0){ warnings=1;
    if(UI.Toast.I) UI.Toast.I.Show($"🚓 الظابط شافك: {offence}! دي تحذير بس، خلي بالك");
   } else {
    int fine=Mathf.Min((int)fineEgp,SaveSystem.Data.money); // capped, never below zero
    if(fine>0) EconomySystem.Spend(fine);
    SaveSystem.Data.fines++; SaveSystem.Save();
    if(UI.Toast.I) UI.Toast.I.Show(fine>0?$"🚓 مخالفة {offence}: -{fine} ج.م":"🚓 مخالفة… بس جيبك فاضي، الظابط سامحك");
   }
   if(AudioManager.I) AudioManager.I.TrafficHorn(p,VehicleKind.Police);
  }
  bool CopCanSee(Vector3 p){
   foreach(var cop in cops){
    if(!cop||!cop.gameObject.activeInHierarchy) continue;
    float d=Vector3.Distance(cop.position,p); if(d>sightRange) continue;
    Vector3 from=cop.position+Vector3.up*1.4f, to=p+Vector3.up*1f;
    if(Physics.Raycast(from,(to-from).normalized,out var hit,d)&&hit.transform!=bike.transform
       &&!hit.transform.IsChildOf(cop)) continue; // building in the way
    return true;
   }
   return false;
  }
 }
}
