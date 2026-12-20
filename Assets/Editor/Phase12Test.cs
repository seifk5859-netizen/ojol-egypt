using UnityEditor; using UnityEngine; using System.IO; using System.Collections.Generic;
namespace OjolEgypt.EditorTools {
 // Phase 12: distinct hood vs first-person, smooth mode blend, chain orders,
 // explicit early (timed) bonus + pay breakdown, customer review reply
 // dialogue, warm dusk / readable night lighting. Screenshots: HUD, first,
 // chase, dusk.
 [InitializeOnLoad] public static class Phase12Test {
  static double start; static int step,fails;
  static string savedJson; static float hoodY,firstY,rating0; static int money0;
  static OjolEgypt.Jobs.JobSystem jobs; static Transform player;
  static OjolEgypt.Player.PlayerController pc;
  static OjolEgypt.Vehicle.MotorbikeController bike; static Rigidbody rb;
  static OjolEgypt.Jobs.Job chainJob;
  public static bool armed{get=>EditorPrefs.GetBool("ojol_p12",false);
    set=>EditorPrefs.SetBool("ojol_p12",value);}
  static Phase12Test(){EditorApplication.update+=Tick;}
  public static void Run(){armed=true;BuildScene.Build();
    EditorApplication.EnterPlaymode();}
  static void Check(string n,bool ok,string d=""){if(!ok)fails++;
    Debug.Log($"P12_CHECK {n} ok={ok} {d}");}
  static void Shot(string name){var cam=Camera.main;
    var rt=new RenderTexture(1280,720,24);var prev=cam.targetTexture;
    cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
    var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);
    tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();
    cam.targetTexture=prev;RenderTexture.active=null;
    Directory.CreateDirectory("Screenshots");
    File.WriteAllBytes("Screenshots/"+name,tex.EncodeToPNG());
    Object.Destroy(tex);Object.Destroy(rt);}
  static void ShotHud(string name){
    var canvas=Object.FindFirstObjectByType<Canvas>();var cam=Camera.main;
    var tut=GameObject.Find("TutorialPanel");if(tut)tut.SetActive(false);
    canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=cam;
    canvas.planeDistance=1f;
    int w=Screen.width,h=Screen.height;
    var rt=new RenderTexture(w,h,24);var prev=cam.targetTexture;
    cam.targetTexture=rt;cam.Render();cam.Render();
    RenderTexture.active=rt;
    var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
    tex.ReadPixels(new Rect(0,0,w,h),0,0);tex.Apply();
    cam.targetTexture=prev;RenderTexture.active=null;
    Directory.CreateDirectory("Screenshots");
    File.WriteAllBytes("Screenshots/"+name,tex.EncodeToPNG());
    Object.Destroy(tex);Object.Destroy(rt);
    canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;}
  static void Teleport(Vector3 p){rb.linearVelocity=Vector3.zero;
    rb.angularVelocity=Vector3.zero;
    bike.transform.position=p+Vector3.up*0.6f;player.position=p+Vector3.up*0.6f;}
  static void Tick(){if(!armed||!EditorApplication.isPlaying)return;
   if(start==0)start=Time.time;
   double t=Time.time-start;
   if(step==0&&t>3){
    savedJson=OjolEgypt.Core.SaveSystem.ExportJson();
    OjolEgypt.Core.SaveSystem.Data.tutorialDone=true;
    OjolEgypt.Core.SaveSystem.Data.dayTime=10f;
    jobs=Object.FindFirstObjectByType<OjolEgypt.Jobs.JobSystem>();
    pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    bike=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    player=pc?pc.transform:null;rb=bike?bike.GetComponent<Rigidbody>():null;
    Check("components",jobs&&pc&&bike&&pc.Rig);
    var labels=new HashSet<string>();
    for(int i=0;i<6;i++){labels.Add(pc.Rig.ModeLabel);pc.CycleCamera();}
    Check("camera_modes_6",labels.Count==6,string.Join("/",labels));
    Teleport(Vector3.zero);bike.transform.rotation=Quaternion.identity;
    pc.Rig.Snap();
    pc.SetCameraMode(OjolEgypt.Player.CameraMode.Hood);step=1;}
   else if(step==1&&t>4.2){
    hoodY=Camera.main.transform.position.y-bike.transform.position.y;
    pc.SetCameraMode(OjolEgypt.Player.CameraMode.FirstPerson);
    Check("blend_starts",pc.Rig.BlendT<1f,$"blend={pc.Rig.BlendT:0.00}");
    step=2;}
   else if(step==2&&t>5.4){
    firstY=Camera.main.transform.position.y-bike.transform.position.y;
    Check("hood_vs_first",firstY>hoodY+0.3f&&pc.Rig.BlendT>=1f,
      $"hoodY={hoodY:0.00} firstY={firstY:0.00}");
    Shot("phase12-first.png");
    pc.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseFar);step=3;}
   else if(step==3&&t>6.6){
    ShotHud("phase12-hud.png");
    // chain order: spawn near player, accept, run it fast for early bonus
    rating0=OjolEgypt.Core.SaveSystem.Data.rating;
    money0=OjolEgypt.Core.SaveSystem.Data.money;
    chainJob=jobs.SpawnChainOffer(player.position,1);
    float pickupDist=Vector3.Distance(chainJob.pickup,player.position);
    Check("chain_spawn_near",chainJob.isChain&&chainJob.chainIndex==1
      &&pickupDist<130f&&jobs.PendingChain==chainJob,
      $"pickupDist={pickupDist:0} pay={chainJob.pay}");
    chainJob.waitSeconds=0f;chainJob.fragile=false;
    chainJob.timeLimit=chainJob.timeLeft=600f;
    chainJob.pickup=new Vector3(0f,0f,20f);
    chainJob.stops=new List<Vector3>{new Vector3(0f,0f,78f)};
    chainJob.stopNames=new List<string>{"محطة السلسلة"};
    chainJob.dropoff=chainJob.stops[0];chainJob.dropoffName=chainJob.stopNames[0];
    chainJob.stopsLeft=0;
    jobs.Accept(chainJob);
    Check("chain_accept",jobs.Active==chainJob&&jobs.PendingChain==null);
    Teleport(chainJob.pickup);step=4;}
   else if(step==4&&t>8.0){
    Check("chain_picked_up",jobs.Active!=null
      &&jobs.Active.stage==OjolEgypt.Jobs.JobStage.ToDropoff);
    if(jobs.Active!=null)Teleport(jobs.Active.dropoff);step=5;}
   else if(step==5&&t>9.4){
    Check("chain_complete_early_bonus",jobs.Active==null
      &&chainJob.earlyBonus>0&&chainJob.chainBonusPaid>0
      &&jobs.ChainCount==1
      &&OjolEgypt.Core.SaveSystem.Data.money>money0,
      $"early={chainJob.earlyBonus} chainBonus={chainJob.chainBonusPaid} tip={chainJob.tipPaid} pay={chainJob.pay}");
    var panel=GameObject.Find("CustomerReview");
    Check("review_panel",panel&&panel.activeInHierarchy
      &&GameObject.Find("ReviewReply0")!=null);
    ShotHud("phase12-review.png");
    // reply dialogue via HUD (choice 0 = thanks)
    var hud=Object.FindFirstObjectByType<OjolEgypt.UI.HUD>();
    if(hud)hud.Reply(0);
    Check("review_reply",chainJob.reviewReplied
      &&OjolEgypt.Core.SaveSystem.Data.rating>=rating0,
      $"rating {rating0:0.00}->{OjolEgypt.Core.SaveSystem.Data.rating:0.00}");
    string again=jobs.ReplyToReview(chainJob,0);
    Check("reply_once_only",again=="");
    // dusk lighting shot
    OjolEgypt.Core.SaveSystem.Data.dayTime=18.1f;
    Teleport(new Vector3(0f,0f,-40f));
    bike.transform.rotation=Quaternion.Euler(0f,25f,0f);pc.Rig.Snap();
    step=6;}
   else if(step==6&&t>11.0){
    Shot("phase12-dusk.png");
    Check("dusk_warm",RenderSettings.ambientEquatorColor.r>
      RenderSettings.ambientEquatorColor.b,
      $"equator={RenderSettings.ambientEquatorColor}");
    OjolEgypt.Core.SaveSystem.Data.dayTime=23f;step=7;}
   else if(step==7&&t>12.2){
    Shot("phase12-night.png");
    Check("night_readable",RenderSettings.ambientSkyColor.b>0.25f,
      $"sky={RenderSettings.ambientSkyColor} fog={RenderSettings.fogColor}");
    if(savedJson!=null)OjolEgypt.Core.SaveSystem.ImportJson(savedJson);
    Debug.Log($"P12_RESULT fails={fails}");
    armed=false;EditorApplication.Exit(fails==0?0:1);}}
 }
}
