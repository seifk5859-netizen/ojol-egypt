using UnityEditor; using UnityEngine; using System.IO; using System.Collections.Generic;
namespace OjolEgypt.EditorTools {
 // Phase 10: full playthrough + balance audit + store screenshot set.
 [InitializeOnLoad] public static class Phase10Test {
  static double start; static int step,fails,jobsDone0,money0; static string savedJson;
  static OjolEgypt.Jobs.JobSystem jobs; static Transform player;
  public static bool armed{get=>EditorPrefs.GetBool("ojol_p10",false);set=>EditorPrefs.SetBool("ojol_p10",value);}
  static Phase10Test(){EditorApplication.update+=Tick;}
  public static void Run(){armed=true;BuildScene.Build();EditorApplication.EnterPlaymode();}
  static void Check(string n,bool ok,string d=""){if(!ok)fails++;Debug.Log($"P10_CHECK {n} ok={ok} {d}");}
  static void Shot(string name){var cam=Camera.main;var rt=new RenderTexture(1280,720,24);var prev=cam.targetTexture;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();cam.targetTexture=prev;RenderTexture.active=null;Directory.CreateDirectory("Screenshots/store");File.WriteAllBytes("Screenshots/store/"+name,tex.EncodeToPNG());Object.Destroy(tex);Object.Destroy(rt);}
  static void Teleport(Vector3 p){ // player + bike together, stopped
   var bike=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
   if(bike){var rb=bike.GetComponent<Rigidbody>();rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;
     bike.transform.position=p+Vector3.up*0.6f;}
   if(player)player.position=p+Vector3.up*0.6f;}
  static void Tick(){if(!armed||!EditorApplication.isPlaying)return;if(start==0)start=EditorApplication.timeSinceStartup;double t=EditorApplication.timeSinceStartup-start;
   if(step==0&&t>3){savedJson=OjolEgypt.Core.SaveSystem.ExportJson();
    jobs=Object.FindFirstObjectByType<OjolEgypt.Jobs.JobSystem>();
    player=jobs?jobs.player:null;
    Check("components",jobs&&player);
    // balance audit: 300 offers, pay/timer/net sanity, all 17 types labelled
    var types=new HashSet<OjolEgypt.Jobs.JobType>(); long paySum=0; int minPay=int.MaxValue,maxPay=0; float timerSum=0; int negNet=0;
    for(int i=0;i<300;i++){var j=jobs.GenerateOffer();types.Add(j.type);paySum+=j.pay;timerSum+=j.timeLimit;
      minPay=Mathf.Min(minPay,j.pay);maxPay=Mathf.Max(maxPay,j.pay);
      if(OjolEgypt.Jobs.JobSystem.EstimatedNet(j)<=0)negNet++;}
    jobs.Offers.Clear();
    Debug.Log($"P10_BALANCE meanPay={paySum/300} min={minPay} max={maxPay} meanTimer={timerSum/300:F0}s negNet={negNet}/300 typesSeen={types.Count}");
    Check("balance_pay",paySum/300>=55&&paySum/300<=160&&minPay>=45);
    Check("balance_net",negNet==0);
    bool labels=true;foreach(OjolEgypt.Jobs.JobType ty in System.Enum.GetValues(typeof(OjolEgypt.Jobs.JobType)))
      if(OjolEgypt.Jobs.JobSystem.TypeLabel(ty)=="طلب")labels=false;
    Check("all_types_labelled",labels);
    money0=OjolEgypt.Core.SaveSystem.Data.money;jobsDone0=OjolEgypt.Core.SaveSystem.Data.jobsDone;
    Shot("01-gameplay.png");step=1;}
   else if(step==1&&t>5){ // accept a job and ride the loop via teleports
    if(jobs.Offers.Count==0)jobs.GenerateOffer();
    var j=jobs.Offers[0];j.waitSeconds=0.1f;jobs.Accept(j);
    Check("accept",jobs.Active==j&&j.stage==OjolEgypt.Jobs.JobStage.ToPickup);
    Teleport(j.pickup);step=2;}
   else if(step==2&&t>8){
    Check("pickup_stage",jobs.Active!=null&&(jobs.Active.stage==OjolEgypt.Jobs.JobStage.WaitingPickup||jobs.Active.stage==OjolEgypt.Jobs.JobStage.ToDropoff),jobs.Active?.stage.ToString());
    if(jobs.Active!=null)Teleport(jobs.Active.dropoff);step=3;}
   else if(step==3&&t>11){ // multi-stop may need one more leg
    if(jobs.Active!=null){Teleport(jobs.Active.dropoff);step=4;}else step=5;}
   else if(step==4&&t>14){step=5;}
   else if(step==5&&t>16){
    Check("job_completed",jobs.Active==null&&OjolEgypt.Core.SaveSystem.Data.jobsDone==jobsDone0+1,
      $"jobs {jobsDone0}->{OjolEgypt.Core.SaveSystem.Data.jobsDone}");
    Check("job_paid",OjolEgypt.Core.SaveSystem.Data.money>money0,
      $"money {money0}->{OjolEgypt.Core.SaveSystem.Data.money}");
    // save/load roundtrip preserves progress
    string json=OjolEgypt.Core.SaveSystem.ExportJson();
    Check("save_roundtrip",OjolEgypt.Core.SaveSystem.ImportJson(json)&&OjolEgypt.Core.SaveSystem.Data.jobsDone==jobsDone0+1);
    int renderers=Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None).Length;
    Check("renderer_budget",renderers<10000,$"renderers={renderers}");
    Teleport(Vector3.zero);step=6;} // bring chunks back before overview
   else if(step==6&&t>18){
    var cam=Camera.main;cam.transform.position=new Vector3(-85f,62f,-135f);cam.transform.LookAt(new Vector3(10f,0f,30f));
    Shot("02-city-overview.png");step=7;}
   else if(step==7&&t>20){
    if(savedJson!=null)OjolEgypt.Core.SaveSystem.ImportJson(savedJson);
    Debug.Log($"P10_RESULT fails={fails}");armed=false;EditorApplication.Exit(fails==0?0:1);}}
 }
}
