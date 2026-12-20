using UnityEditor; using UnityEngine; using System.Collections.Generic; using System.IO;
namespace OjolEgypt.EditorTools {
 // Phase 7C: variety + sound + balance + bug-hunt play test. Run headless:
 // Unity -batchmode -projectPath . -executeMethod OjolEgypt.EditorTools.Phase7CTest.Run -logFile -
 // Asserts vehicle/ped variety, new audio clips, police/traffic-light phase
 // agreement, phone offers visible, job slow-arrival gate (SpeedMs fix),
 // economy bounds and bike-upgrade purchase; screenshot; restores prior save.
 [InitializeOnLoad]
 public static class Phase7CTest {
  static double start; static int step, fails; static string savedJson;
  public static bool armed { get=>EditorPrefs.GetBool("ojol_p7c",false); set=>EditorPrefs.SetBool("ojol_p7c",value); }
  static Phase7CTest(){ EditorApplication.update+=Tick; }
  public static void Run(){ armed=true; BuildScene.Build(); EditorApplication.EnterPlaymode(); }
  static void Check(string name,bool ok,string detail=""){ if(!ok) fails++;
   Debug.Log($"P7C_CHECK {name} ok={ok} {detail}"); }
  static void Shot(string name){ var cam=Camera.main; var rt=new RenderTexture(1280,720,24);
   cam.targetTexture=rt; cam.Render(); RenderTexture.active=rt;
   var tex=new Texture2D(1280,720,TextureFormat.RGB24,false); tex.ReadPixels(new Rect(0,0,1280,720),0,0); tex.Apply();
   Directory.CreateDirectory("Screenshots"); File.WriteAllBytes("Screenshots/"+name,tex.EncodeToPNG());
   cam.targetTexture=null; RenderTexture.active=null; Object.Destroy(rt); Object.Destroy(tex);
   Debug.Log($"P7C_SHOT {name}"); }
  static void Tick(){
   if(!armed||!EditorApplication.isPlaying) return;
   if(start==0) start=EditorApplication.timeSinceStartup;
   double t=EditorApplication.timeSinceStartup-start;
   var jobs=OjolEgypt.Jobs.JobSystem.I; var bike=GameObject.Find("Bike");
   var d=OjolEgypt.Core.SaveSystem.Data;
   if(step==0&&t>3){
    savedJson=JsonUtility.ToJson(d);
    // --- vehicle variety: all 7 kinds spawn (incl. new Pickup) ---
    var traffic=Object.FindObjectsByType<OjolEgypt.AI.TrafficAI>(FindObjectsInactive.Include,FindObjectsSortMode.None);
    var kinds=new HashSet<OjolEgypt.AI.VehicleKind>();
    foreach(var v in traffic) kinds.Add(v.kind);
    Check("vehicle_kinds",kinds.Count==7,$"count={traffic.Length} kinds={string.Join(",",kinds)}");
    // --- pedestrian variety: speed spread + many clothing colours, on sidewalks ---
    var peds=Object.FindObjectsByType<OjolEgypt.AI.PedestrianAI>(FindObjectsInactive.Include,FindObjectsSortMode.None);
    float sMin=99f,sMax=0f; var colors=new HashSet<Color>(); int onSidewalk=0;
    foreach(var p in peds){ sMin=Mathf.Min(sMin,p.walkSpeed); sMax=Mathf.Max(sMax,p.walkSpeed);
     foreach(var r in p.GetComponentsInChildren<Renderer>()) if(r.sharedMaterial) colors.Add(r.sharedMaterial.color);
     Vector3 pos=p.transform.position;
     float mx=Mathf.Abs(Mathf.Repeat(pos.x,78f)), mz=Mathf.Abs(Mathf.Repeat(pos.z,78f));
     bool laneX=Mathf.Abs(mx-8.5f)<2f||Mathf.Abs(mx-69.5f)<2f;
     bool laneZ=Mathf.Abs(mz-8.5f)<2f||Mathf.Abs(mz-69.5f)<2f;
     if(laneX||laneZ) onSidewalk++; }
    Check("ped_variety",peds.Length>=16&&sMax-sMin>0.25f&&colors.Count>=12,
      $"peds={peds.Length} speed={sMin:0.00}..{sMax:0.00} colours={colors.Count}");
    Check("ped_sidewalks",onSidewalk>=peds.Length*3/4,$"onSidewalk={onSidewalk}/{peds.Length}");
    // --- new audio clips load from Resources ---
    bool clips=true; string missing="";
    foreach(var n in new[]{"horn_car","horn_tuktuk","ui_accept","ui_decline","offer_ping","market_ambience_loop"})
     if(Resources.Load<AudioClip>("Audio/"+n)==null){ clips=false; missing+=n+" "; }
    Check("audio_clips",clips,"missing="+missing);
    Check("audio_manager",OjolEgypt.Systems.AudioManager.I!=null);
    if(OjolEgypt.Systems.AudioManager.I)
      OjolEgypt.Systems.AudioManager.I.TrafficHorn(Vector3.zero,OjolEgypt.AI.VehicleKind.Truck); // no crash (batch: no-op)
    // --- police red phase == visible traffic-light phase, both axes ---
    bool agree=true;
    for(int i=-2;i<=2;i++) foreach(bool ns in new[]{true,false}){
     var p=new Vector3(i*78f,0,(i+1)*78f);
     bool red=OjolEgypt.City.TrafficLights.StateAt(p,ns)==OjolEgypt.City.TrafficLights.State.Red;
     if(OjolEgypt.Systems.PoliceSystem.LightIsRed(p,ns)!=red) agree=false; }
    Check("police_light_phase",agree);
    // --- phone offers are visible after Refresh (inactive-clone bug) ---
    while(jobs.Offers.Count<3) jobs.GenerateOffer();
    var phone=Object.FindFirstObjectByType<OjolEgypt.UI.PhoneUI>();
    phone.Refresh();
    int shown=0,total=0;
    foreach(Transform c in phone.listRoot){ total++; if(c.gameObject.activeSelf) shown++; }
    Check("phone_offers_visible",total>0&&shown==total,$"shown={shown}/{total}");
    // --- economy bounds (anti-grind simulation targets) ---
    d.dayTime=10f;
    int payShort=OjolEgypt.Economy.EconomySystem.JobPay(0.15f,0f,0);
    int payLong=OjolEgypt.Economy.EconomySystem.JobPay(0.6f,0.8f,0);
    Check("economy_pay",payShort>=45&&payLong>payShort&&payLong<=220,$"short={payShort} long={payLong}");
    Check("economy_costs",OjolEgypt.Economy.EconomySystem.FuelRefillCost(0f)==100
      &&OjolEgypt.Economy.EconomySystem.RepairCost(100f)==45
      &&OjolEgypt.Economy.EconomySystem.RepairCost(3f)==0
      &&OjolEgypt.Economy.EconomySystem.BikeUpgradeCost(0)==600
      &&OjolEgypt.Economy.EconomySystem.BikeUpgradeCost(4)==-1);
    d.money=5000; d.bikeTier=0;
    bool upgraded=OjolEgypt.Economy.EconomySystem.TryUpgradeBike();
    Check("bike_upgrade_buyable",upgraded&&d.bikeTier==1&&d.money==4400,$"tier={d.bikeTier} money={d.money}");
    // --- place trigger sits at the marker ring, not inside the kiosk ---
    var place=Object.FindFirstObjectByType<OjolEgypt.Systems.Place>();
    Check("place_trigger",place!=null&&Mathf.Abs(place.TriggerPos.z-(place.transform.position.z-4.5f))<0.01f,
      place?place.placeName:"none");
    // --- job slow-arrival gate: fast fly-through must NOT complete pickup ---
    d.fuel=100f; d.dayTime=10f;
    if(jobs.Active==null){ if(jobs.Offers.Count==0) jobs.GenerateOffer(); jobs.Accept(jobs.Offers[0]); }
    step=1;
   }
   else if(step==1){ // hold the bike at the pickup at speed for ~1s
    var pl=GameObject.Find("Player");
    bike.transform.position=jobs.Active.pickup+Vector3.up*0.7f;
    if(pl) pl.transform.position=bike.transform.position;
    bike.GetComponent<Rigidbody>().linearVelocity=new Vector3(10f,0,0);
    if(t>4.2){ Check("job_fast_arrival_blocked",
        jobs.Active!=null&&jobs.Active.stage==OjolEgypt.Jobs.JobStage.ToPickup,
        $"stage={jobs.Active?.stage}");
      bike.GetComponent<Rigidbody>().linearVelocity=Vector3.zero; step=2; }
   }
   else if(step==2&&t>6){ // stopped at pickup -> waiting/dropoff leg begins
    Check("job_slow_arrival_advances",jobs.Active!=null&&
      (jobs.Active.stage==OjolEgypt.Jobs.JobStage.WaitingPickup||jobs.Active.stage==OjolEgypt.Jobs.JobStage.ToDropoff),
      $"stage={jobs.Active?.stage}");
    // screenshot: market street with traffic + peds
    d.dayTime=10f; bike.transform.position=new Vector3(39f,0.7f,-20f);
    bike.transform.rotation=Quaternion.identity;
    bike.GetComponent<Rigidbody>().linearVelocity=Vector3.zero;
    var cam=Camera.main; cam.transform.position=new Vector3(24f,7f,-38f);
    cam.transform.LookAt(new Vector3(39f,1.5f,10f)); Shot("phase7c-market.png");
    if(savedJson!=null){ OjolEgypt.Core.SaveSystem.Data=JsonUtility.FromJson<OjolEgypt.Core.PlayerData>(savedJson);
     OjolEgypt.Core.SaveSystem.Save(); }
    Debug.Log($"P7C_RESULT fails={fails}");
    armed=false; EditorApplication.Exit(fails==0?0:1);
   }
  }
 }
}
