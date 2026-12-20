using UnityEditor; using UnityEngine; using System.IO; using System.Collections.Generic;
namespace OjolEgypt.EditorTools {
 // Phase 11: camera modes/damping/FOV/collision, analog vehicle controls
 // (steer ramp, handbrake drift grip, wheelie/stoppie, horn/lights),
 // on-foot jump, touch joystick + big-button layout, deeper jobs
 // (surge pricing, 3-stop route, fragile timer, customer review).
 // Captures HUD (canvas rendered through camera) + hood/top screenshots.
 [InitializeOnLoad] public static class Phase11Test {
  static double start; static int step,fails,jobsDone0,reviewStars,hornCount;
  static string savedJson,reviewText; static float latNoHand,steerEarly,footY0; static bool steerMid;
  static OjolEgypt.Jobs.JobSystem jobs; static Transform player;
  static OjolEgypt.Player.PlayerController pc;
  static OjolEgypt.Vehicle.MotorbikeController bike; static Rigidbody rb;
  static GameObject wall;
  public static bool armed{get=>EditorPrefs.GetBool("ojol_p11",false);
    set=>EditorPrefs.SetBool("ojol_p11",value);}
  static Phase11Test(){EditorApplication.update+=Tick;}
  public static void Run(){armed=true;BuildScene.Build();
    EditorApplication.EnterPlaymode();}
  static void Check(string n,bool ok,string d=""){if(!ok)fails++;
    Debug.Log($"P11_CHECK {n} ok={ok} {d}");}
  static void Shot(string name){var cam=Camera.main;
    var rt=new RenderTexture(1280,720,24);var prev=cam.targetTexture;
    cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
    var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);
    tex.ReadPixels(new Rect(0,0,1280,720),0,0);tex.Apply();
    cam.targetTexture=prev;RenderTexture.active=null;
    Directory.CreateDirectory("Screenshots");
    File.WriteAllBytes("Screenshots/"+name,tex.EncodeToPNG());
    Object.Destroy(tex);Object.Destroy(rt);}
  static void ShotHud(string name){ // overlay canvas -> camera canvas;
    // render at real screen res or CanvasScaler crops the layout
    var canvas=Object.FindFirstObjectByType<Canvas>();var cam=Camera.main;
    var tut=GameObject.Find("TutorialPanel");if(tut)tut.SetActive(false);
    canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=cam;
    canvas.planeDistance=1f;
    int w=Screen.width,h=Screen.height;
    var rt=new RenderTexture(w,h,24);var prev=cam.targetTexture;
    cam.targetTexture=rt;cam.Render();cam.Render(); // font atlas warm-up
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
   double t=Time.time-start; // game clock: batchmode frames lag editor time
   if(step==0&&t>3){
    savedJson=OjolEgypt.Core.SaveSystem.ExportJson();
    OjolEgypt.Core.SaveSystem.Data.tutorialDone=true;
    jobs=Object.FindFirstObjectByType<OjolEgypt.Jobs.JobSystem>();
    pc=Object.FindFirstObjectByType<OjolEgypt.Player.PlayerController>();
    bike=Object.FindFirstObjectByType<OjolEgypt.Vehicle.MotorbikeController>();
    player=pc?pc.transform:null;rb=bike?bike.GetComponent<Rigidbody>():null;
    Check("components",jobs&&pc&&bike&&pc.Rig);
    // camera: cycle all five modes, labels distinct
    var labels=new HashSet<string>();
    for(int i=0;i<5;i++){labels.Add(pc.Rig.ModeLabel);pc.CycleCamera();}
    Check("camera_modes",labels.Count==5,string.Join("/",labels));
    pc.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseFar);
    // touch layout: big buttons + joystick analog + scheme toggle
    var gas=GameObject.Find("GasBtn");var brake=GameObject.Find("BrakeBtn");
    var gasLabel=gas?gas.GetComponentInChildren<UnityEngine.UI.Text>():null;
    Check("button_labels",gasLabel&&gasLabel.text.Length>2,
      gasLabel?gasLabel.text:"null");
    Check("big_buttons",gas&&brake
      &&gas.GetComponent<RectTransform>().sizeDelta.x>=170f
      &&brake.GetComponent<RectTransform>().sizeDelta.x>=170f);
    var joy=Object.FindFirstObjectByType<OjolEgypt.Systems.VirtualJoystick>();
    Check("joystick_exists",joy!=null);
    if(joy){joy.SetValue(new Vector2(0.6f,-0.4f));
      Check("joystick_analog",
        Mathf.Abs(OjolEgypt.Systems.TouchControls.Steer-0.6f)<0.15f
        &&OjolEgypt.Systems.TouchControls.Throttle<-0.2f,
        $"steer={OjolEgypt.Systems.TouchControls.Steer:0.00} thr={OjolEgypt.Systems.TouchControls.Throttle:0.00}");
      joy.SetValue(Vector2.zero);}
    var tc=Object.FindFirstObjectByType<OjolEgypt.Systems.TouchControls>();
    OjolEgypt.Systems.TouchControls.UseJoystick=false;tc.Refresh(true);
    Check("steer_buttons_mode",GameObject.Find("SteerLeftBtn")!=null
      &&GameObject.Find("SteerLeftBtn").activeInHierarchy);
    OjolEgypt.Systems.TouchControls.UseJoystick=true;tc.Refresh(true);
    // horn + lights
    bike.OnHorn+=()=>hornCount++;bike.Honk();
    bool before=bike.LightsOn;bike.ToggleLights();
    Check("horn_lights",hornCount==1&&bike.LightsOn!=before);
    bike.ToggleLights();
    ShotHud("phase11-hud.png");
    pc.enabled=false; // drive bike directly for control checks
    Teleport(Vector3.zero);bike.transform.rotation=Quaternion.identity;
    bike.SetInput(0f,-1f,false);step=1;}
   else if(step==1){ // full left, then flip: actual steer must ramp, not snap
    if(bike.SteerInput<-0.9f){bike.SetInput(0f,1f,false);
      steerEarly=bike.SteerInput;Time.timeScale=0.1f;step=2;}}
   else if(step==2){
    if(bike.SteerInput>0.05f&&bike.SteerInput<0.95f)steerMid=true;
    if(bike.SteerInput<=0.95f)return;
    Time.timeScale=1f;
    Check("analog_steer_ramp",steerEarly<-0.9f&&steerMid,
      $"atFlip={steerEarly:0.00} sawMid={steerMid} now={bike.SteerInput:0.00}");
    // drift: forward+lateral velocity, no handbrake first
    Teleport(Vector3.zero);bike.transform.rotation=Quaternion.identity;
    rb.linearVelocity=bike.transform.forward*10f+bike.transform.right*4f;
    bike.SetInput(0f,0f,false);step=3;}
   else if(step==3&&t>4.9){
    latNoHand=Mathf.Abs(Vector3.Dot(rb.linearVelocity,bike.transform.right))
      /Mathf.Max(1f,Vector3.Dot(rb.linearVelocity,bike.transform.forward));
    Teleport(Vector3.zero);bike.transform.rotation=Quaternion.identity;
    rb.linearVelocity=bike.transform.forward*10f+bike.transform.right*4f;
    bike.SetInput(0f,0f,false,true,0f,false,false);step=4;}
   else if(step==4&&t>5.6){
    float latHand=Mathf.Abs(Vector3.Dot(rb.linearVelocity,bike.transform.right))
      /Mathf.Max(1f,Vector3.Dot(rb.linearVelocity,bike.transform.forward));
    Check("handbrake_drift_grip",latHand>latNoHand*1.3f,
      $"driftRatio noHand={latNoHand:0.00} hand={latHand:0.00}");
    Teleport(new Vector3(0f,0f,-60f));bike.transform.rotation=Quaternion.identity;
    bike.SetInput(1f,0f,false,false,0f,true,false);step=5;}
   else if(step==5){ // keep speed up while wheelie builds
    rb.linearVelocity=bike.transform.forward*11f;
    if(t>6.9){float pitch=bike.visual.localEulerAngles.x;
      Check("wheelie",bike.WheelieAmount>0.4f&&pitch>300f&&pitch<358f,
        $"amt={bike.WheelieAmount:0.00} pitch={pitch:0}");
      Teleport(new Vector3(0f,0f,-60f));
      bike.SetInput(0f,0f,true,false,0f,false,true);step=6;}}
   else if(step==6){
    rb.linearVelocity=bike.transform.forward*11f;
    if(t>7.8){Check("stoppie",bike.StoppieAmount>0.4f,
        $"amt={bike.StoppieAmount:0.00}");
      bike.SetInput(0f,0f,true);pc.enabled=true;
      Teleport(new Vector3(0f,0f,-200f));
      bike.transform.rotation=Quaternion.identity;pc.Rig.Snap();step=7;}}
   else if(step==7){ // speed FOV: hold ~94 km/h, FOV must widen past base
    rb.linearVelocity=bike.transform.forward*26f;
    if(t>9.2){Check("speed_fov",Camera.main.fieldOfView>68f,
        $"fov={Camera.main.fieldOfView:0.0} kmh={bike.SpeedKmh:0}");
      Teleport(Vector3.zero);bike.transform.rotation=Quaternion.identity;
      pc.Rig.Snap();
      wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
      wall.transform.position=new Vector3(0f,4f,-5f);
      wall.transform.localScale=new Vector3(14f,8f,2f);step=8;}}
   else if(step==8&&t>10.2){ // camera collision pull-in vs wall behind
    float d=Vector3.Distance(Camera.main.transform.position,
      player.position+Vector3.up*1.55f);
    Check("camera_collision",d<6.5f,$"camDist={d:0.0} desired~8.4");
    Object.Destroy(wall);
    pc.SetCameraMode(OjolEgypt.Player.CameraMode.Hood);step=9;}
   else if(step==9&&t>10.9){
    float d=Vector3.Distance(Camera.main.transform.position,
      bike.transform.position);
    Check("hood_cam",d<2.2f,$"eyeDist={d:0.00}");
    Shot("phase11-hood.png");
    pc.SetCameraMode(OjolEgypt.Player.CameraMode.Top);step=10;}
   else if(step==10&&t>11.7){
    Check("top_cam",Camera.main.transform.position.y>18f,
      $"y={Camera.main.transform.position.y:0}");
    Shot("phase11-top.png");
    pc.SetCameraMode(OjolEgypt.Player.CameraMode.ChaseFar);
    Teleport(Vector3.zero);rb.linearVelocity=Vector3.zero;
    pc.ToggleRide();step=11;}
   else if(step==11&&t>12.4){
    Check("dismount",!pc.Riding);
    footY0=player.position.y;pc.Jump();step=12;}
   else if(step==12&&t>12.85){
    Check("jump",player.position.y>footY0+0.2f,
      $"y {footY0:0.00}->{player.position.y:0.00}");
    step=13;}
   else if(step==13&&t>13.8){pc.ToggleRide();
    Check("remount",pc.Riding);
    // surge pricing on offers near the player
    jobs.StartSurgeAt(player.position);
    int surgeOffers=0;for(int i=0;i<30;i++){var j=jobs.GenerateOffer();
      if(j.surgeMul>1f)surgeOffers++;}
    Check("surge_offers",jobs.SurgeActive&&surgeOffers>0,
      $"surge {surgeOffers}/30 mul={jobs.SurgeMul:0.0}");
    jobs.Offers.Clear();
    // crafted 3-stop fragile job
    jobsDone0=OjolEgypt.Core.SaveSystem.Data.jobsDone;
    jobs.OnCustomerReview+=(j,stars,text)=>{reviewStars=stars;reviewText=text;};
    var job=jobs.GenerateOffer();jobs.Offers.Remove(job);
    job.fragile=true;job.waitSeconds=0f;job.timeLimit=job.timeLeft=600f;
    job.pickup=new Vector3(0f,0f,20f); // on road lines, not inside blocks
    job.stops=new List<Vector3>{new Vector3(0f,0f,78f),
      new Vector3(78f,0f,78f),new Vector3(78f,0f,0f)};
    job.stopNames=new List<string>{"محطة أ","محطة ب","محطة ج"};
    job.dropoff=job.stops[0];job.dropoffName=job.stopNames[0];
    job.stopsLeft=2;jobs.Offers.Add(job);jobs.Accept(job);
    Check("accept_multistop",jobs.Active==job&&job.StopsTotal==3);
    Teleport(job.pickup);step=14;}
   else if(step==14&&t>15.2){
    Check("fragile_timer_started",jobs.Active!=null
      &&jobs.Active.stage==OjolEgypt.Jobs.JobStage.ToDropoff
      &&jobs.Active.fragileTimeLeft>0f,
      jobs.Active==null?"no active":$"stage={jobs.Active.stage} ft={jobs.Active.fragileTimeLeft:0}");
    if(jobs.Active!=null)jobs.Active.fragileTimeLeft=0.15f;step=15;}
   else if(step==15&&t>16.1){
    Check("fragile_timer_expires",jobs.Active!=null
      &&jobs.Active.fragileDamaged&&jobs.Active.careScore<=0.45f);
    if(jobs.Active!=null)Teleport(jobs.Active.dropoff);step=16;}
   else if(step==16&&t>17.3){
    Check("stop1_advances",jobs.Active!=null&&jobs.Active.stopIndex==1,
      jobs.Active==null?"done early":$"idx={jobs.Active.stopIndex}");
    if(jobs.Active!=null)Teleport(jobs.Active.dropoff);step=17;}
   else if(step==17&&t>18.5){
    Check("stop2_advances",jobs.Active!=null&&jobs.Active.stopIndex==2,
      jobs.Active==null?"done early":$"idx={jobs.Active.stopIndex}");
    if(jobs.Active!=null)Teleport(jobs.Active.dropoff);step=18;}
   else if(step==18&&t>19.8){
    Check("multistop_complete_review",jobs.Active==null
      &&OjolEgypt.Core.SaveSystem.Data.jobsDone==jobsDone0+1
      &&reviewStars>=1&&reviewStars<=5&&!string.IsNullOrEmpty(reviewText),
      $"stars={reviewStars} text={reviewText}");
    var panel=GameObject.Find("CustomerReview");
    Check("review_panel_shown",panel&&panel.activeInHierarchy);
    ShotHud("phase11-review.png");
    if(savedJson!=null)OjolEgypt.Core.SaveSystem.ImportJson(savedJson);
    Debug.Log($"P11_RESULT fails={fails}");
    armed=false;EditorApplication.Exit(fails==0?0:1);}}
 }
}
