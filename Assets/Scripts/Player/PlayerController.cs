using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.EventSystems;
using OjolEgypt.Core; using OjolEgypt.Systems; using OjolEgypt.Vehicle; using OjolEgypt.Jobs;
namespace OjolEgypt.Player {
 // Phase 11 player: one input abstraction for keyboard (analog-ramped),
 // touch (joystick/buttons via TouchControls) and gamepad (sticks/triggers/
 // bumpers), feeding the bike or the on-foot character. Camera lives in
 // CameraRig (5 modes); this class owns mode keys, drag-orbit and zoom.
 // Keys: WASD/arrows drive/move, Space brake (riding) / jump (foot),
 // Shift handbrake (riding) / run (foot), Q/E lean (riding), R wheelie,
 // T stoppie, F mount/dismount, E interact (foot), C camera, 1-6 camera
 // direct, H horn, L lights, right-drag / touch-drag orbit, scroll /
 // pinch / +/- zoom. Phase 14: pinch zoom + resolution-scaled drag
 // sensitivity so orbit speed feels the same on every phone.
 // Phase 19C: orbit drag uses a 2-frame average instead of a low-pass
 // that kept applying phantom rotation after the finger stopped;
 // gamepad stick gets a fine-centre curve; touch axes no longer ADD
 // to keyboard axes (saturated at 1) -- the stronger input wins.
 // Phase 17 responsiveness: keyboard axes attack/release a touch
 // faster; gamepad left stick uses a radial deadzone (per-axis warped
 // diagonals and ate small steering corrections) with rescaling, right
 // stick likewise; orbit low-pass is dt-based (the old fixed 0.55 lerp
 // felt different at 30 vs 120 Hz); pinch zoom ignores sub-pixel
 // jitter and is a touch less twitchy.
 public class PlayerController : MonoBehaviour {
  public MotorbikeController bike; public Transform cameraRig;
  public CharacterController cc;
  public float walkSpeed=4.2f, runSpeed=6.5f, turnSpeed=540f;
  public bool Riding{get;private set;}=true;
  public float FootSpeed{get;private set;}
  public float LastLanding216{get;private set;} public int JumpCount216{get;private set;}
  public bool FootGrounded216=>cc&&cc.isGrounded;
  public CameraRig Rig{get;private set;}
  public CameraMode CamMode=>Rig?Rig.Mode:CameraMode.ChaseNear;
  public Vector3 Velocity=>Riding&&bike?bike.Velocity
                            :cc?cc.velocity:Vector3.zero;

  bool lookBackSrc; // p212
  float kbSteer, kbThrottle;          // exp-damped digital axes (phase 15B)
  float leanSm; Vector2 footMoveSm;   // smoothed lean / on-foot velocity
  Vector2 orbitPrev;                  // previous drag delta (phase19C 2-frame avg)
  float vy, coyote, jumpBuffer; bool jumpHeld216, wasFootGrounded216=true; float jumpGrace216; float fallVy216;
  int orbitTouchId=-1; Vector2 orbitLast;
  float pinchDist=-1f; // two-finger zoom baseline, -1 = not pinching
  readonly System.Collections.Generic.HashSet<int> uiTouches=
    new System.Collections.Generic.HashSet<int>(); // started on a button

  void Start(){
    if(cc){ cc.stepOffset=0.42f; cc.slopeLimit=52f; cc.skinWidth=0.035f;
      cc.height=1.72f; cc.radius=0.30f; cc.center=new Vector3(0f,0.88f,0f); } // p216 kerbs/ramps
    if(cameraRig){
      Rig=cameraRig.GetComponent<CameraRig>()
          ??cameraRig.gameObject.AddComponent<CameraRig>();
      Rig.target=transform; Rig.bike=bike; Rig.player=this; Rig.Snap();
    }
    if(bike) bike.OnImpact+=impact=>{ if(Rig)
      Rig.AddShake(Mathf.Clamp01((impact-3f)/9f)); };
  }
  public void CycleCamera(){ if(Rig){ Rig.Cycle(); AnnounceCamera(); } }
  public void SetCameraMode(CameraMode m){ if(Rig){ Rig.SetMode(m);
    AnnounceCamera(); } }
  void AnnounceCamera(){ /* HUD camera pill shows the mode; toast duplicated it centre-screen */ }

  public void Jump(){ if(!Riding){jumpBuffer=0.26f;jumpGrace216=0.20f;} } // touch tap = full-ish hop
  // exp-damped axis: attack/release/reverse rates, snapped at the ends
  // so full lock / full throttle are actually reached
  static float DampAxis(float cur,float target,float attack,float release,
                        float reverse,float dt){
    float rate=target==0f?release
      :cur!=0f&&Mathf.Sign(target)!=Mathf.Sign(cur)?reverse:attack;
    float next=Mathf.Lerp(cur,target,1f-Mathf.Exp(-rate*dt));
    return Mathf.Abs(next-target)<0.003f?target:next; }

  void Update(){
    float dt=Mathf.Min(Time.deltaTime,0.05f);
    var kb=Keyboard.current; var mouse=Mouse.current; var pad=Gamepad.current;

    // ---- gather axes -------------------------------------------------------
    float hT=0f, vT=0f, lean=0f;
    bool brake=false, handbrake=false, run=false, wheelie=false,
         stoppie=false;
    if(kb!=null){
      if(kb.dKey.isPressed||kb.rightArrowKey.isPressed) hT+=1f;
      if(kb.aKey.isPressed||kb.leftArrowKey.isPressed) hT-=1f;
      if(kb.wKey.isPressed||kb.upArrowKey.isPressed) vT+=1f;
      if(kb.sKey.isPressed||kb.downArrowKey.isPressed) vT-=1f;
      if(kb.qKey.isPressed) lean-=1f;
      if(kb.eKey.isPressed&&Riding) lean+=1f;
      brake=kb.spaceKey.isPressed&&Riding;
      handbrake=(kb.leftShiftKey.isPressed||kb.rightShiftKey.isPressed)&&Riding;
      run=(kb.leftShiftKey.isPressed||kb.rightShiftKey.isPressed)&&!Riding;
      wheelie=kb.rKey.isPressed; stoppie=kb.tKey.isPressed;
      if(kb.fKey.wasPressedThisFrame) ToggleRide();
      if(kb.spaceKey.wasPressedThisFrame&&!Riding) Jump();
      jumpHeld216=kb.spaceKey.isPressed;
      if(kb.eKey.wasPressedThisFrame&&!Riding) TouchControls.QueueInteract();
      if(kb.hKey.wasPressedThisFrame&&bike) bike.Honk();
      // p212 hold B to look back over your shoulder (edge-triggered so
      // other callers/tests can also drive Rig.SetLookBack directly)
      bool lbSrc=kb.bKey.isPressed||TouchControls.LookBackHeld||
        (pad!=null&&pad.dpad.down.isPressed);
      if(Rig&&lbSrc!=lookBackSrc){ lookBackSrc=lbSrc; Rig.SetLookBack(lbSrc); }
      if(kb.lKey.wasPressedThisFrame&&bike) bike.ToggleLights();
      bool photo=(PhotoMode.I&&PhotoMode.I.PanelActive)||(TrailerMode.I&&TrailerMode.I.Active); // p282 trailer parks + owns camera
      if(!photo){
        if(kb.cKey.wasPressedThisFrame) CycleCamera();
        if(kb.digit1Key.wasPressedThisFrame) SetCameraMode(CameraMode.ChaseNear);
        if(kb.digit2Key.wasPressedThisFrame) SetCameraMode(CameraMode.ChaseFar);
        if(kb.digit3Key.wasPressedThisFrame) SetCameraMode(CameraMode.Hood);
        if(kb.digit4Key.wasPressedThisFrame) SetCameraMode(CameraMode.FirstPerson);
        if(kb.digit5Key.wasPressedThisFrame) SetCameraMode(CameraMode.Top);
        if(kb.digit6Key.wasPressedThisFrame) SetCameraMode(CameraMode.Cinematic);
        if(Rig&&kb.equalsKey.wasPressedThisFrame) Rig.Zoom(1f);
        if(Rig&&kb.minusKey.wasPressedThisFrame) Rig.Zoom(-1f);
      }
    }
    if((PhotoMode.I&&PhotoMode.I.PanelActive)||(TrailerMode.I&&TrailerMode.I.Active)){ // panel open: park, don't drive blind
      hT=vT=lean=0f; brake=Riding; handbrake=wheelie=stoppie=false; }
    // Digital keys exp-damp to analog (phase 15B: replaces linear ramps,
    // whose constant rate + hard stop felt steppy at the ends). Fast
    // attack, faster release, fastest through centre on a reversal
    // (W->S braking, A->D) so responsiveness is kept, ends are soft.
    kbSteer=DampAxis(kbSteer,hT,9.5f,15f,17f,dt); // phase17: snappier, still soft ends
    kbThrottle=DampAxis(kbThrottle,vT,7.5f,13f,17f,dt);
    float h=kbSteer, v=kbThrottle;
    if(pad!=null){
      // radial deadzone: direction preserved, magnitude rescaled from
      // the edge so small corrections register without a step
      Vector2 Radial(Vector2 s,float dz){
        float m=s.magnitude;
        return m<=dz?Vector2.zero
          :s/m*Mathf.Clamp01((m-dz)/(1f-dz)); }
      Vector2 stick=Radial(pad.leftStick.ReadValue(),0.14f);
      // fine centre: small stick = small correction, full = full lock
      stick=new Vector2(Mathf.Sign(stick.x)*Mathf.Pow(Mathf.Abs(stick.x),1.2f),
                        Mathf.Sign(stick.y)*Mathf.Pow(Mathf.Abs(stick.y),1.1f));
      if(stick.x!=0f) h=stick.x;
      if(!Riding&&stick.y!=0f) v=stick.y;
      float trig=pad.rightTrigger.ReadValue()-pad.leftTrigger.ReadValue();
      if(Riding&&Mathf.Abs(trig)>0.05f)
        v=Mathf.Sign(trig)*(Mathf.Abs(trig)-0.05f)/0.95f;
      brake|=pad.buttonWest.isPressed&&Riding;          // X / square
      handbrake|=pad.buttonEast.isPressed&&Riding;      // B / circle
      wheelie|=pad.buttonNorth.isPressed&&Riding;       // Y / triangle
      if(pad.leftShoulder.isPressed) lean-=1f;
      if(pad.rightShoulder.isPressed) lean+=1f;
      run|=!Riding&&stick.magnitude>0.82f; // rescaled stick: ~0.85 raw
      if(pad.buttonSouth.wasPressedThisFrame){ if(Riding) ToggleRide();
        else Jump(); }
      if(pad.buttonNorth.wasPressedThisFrame&&!Riding)
        TouchControls.QueueInteract();
      if(pad.dpad.up.wasPressedThisFrame) CycleCamera();
      if(Rig&&pad.dpad.right.wasPressedThisFrame) Rig.Zoom(1f);
      if(Rig&&pad.dpad.left.wasPressedThisFrame) Rig.Zoom(-1f);
      Vector2 rs=Radial(pad.rightStick.ReadValue(),0.15f);
      if(Rig&&rs!=Vector2.zero)
        Rig.AddOrbit(rs.x*140f*dt,-rs.y*90f*dt);
    }
    // touch axes: joystick is already analog; strongest input wins
    // (adding saturated both axes whenever two sources overlapped)
    if(Mathf.Abs(TouchControls.Steer)>Mathf.Abs(h)) h=TouchControls.Steer;
    if(Mathf.Abs(TouchControls.Throttle)>Mathf.Abs(v)) v=TouchControls.Throttle;
    brake|=TouchControls.Brake; handbrake|=TouchControls.Handbrake;
    wheelie|=TouchControls.Wheelie; stoppie|=TouchControls.Stoppie;
    run|=TouchControls.Run;

    // p225 accessibility driving aids
    if(Riding&&Accessibility.AutoAccelerate&&!brake&&!handbrake&&v<0.65f) v=0.65f;
    if(Riding&&Accessibility.SteeringAssist>0f&&bike&&JobSystem.I&&JobSystem.I.Active!=null){
      Vector3 tgt=JobSystem.TargetOf(JobSystem.I.Active);
      Vector3 to=tgt-bike.transform.position; to.y=0f;
      if(to.sqrMagnitude>16f){
        float ang=Vector3.SignedAngle(bike.transform.forward,to.normalized,Vector3.up);
        float desired=Mathf.Clamp(ang/38f,-1f,1f);
        // assist fills in, never fights a deliberate strong input
        float w=Accessibility.SteeringAssist*0.6f*(1f-Mathf.Abs(h)*0.7f);
        h=Mathf.Clamp(Mathf.Lerp(h,desired,w),-1f,1f); } }
    if((PhotoMode.I&&PhotoMode.I.PanelActive)||(TrailerMode.I&&TrailerMode.I.Active)){ h=v=lean=0f;
      brake=Riding; handbrake=wheelie=stoppie=false; }

    // lean was binary (Q/E, bumpers): damp it so roll eases in/out
    leanSm=Mathf.Lerp(leanSm,lean,1f-Mathf.Exp(-6.5f*dt));
    if(Mathf.Abs(leanSm-lean)<0.002f) leanSm=lean;

    // ---- apply -------------------------------------------------------------
    if(Riding&&bike){
      bike.SetInput(v,h,brake,handbrake,leanSm,wheelie,stoppie);
      transform.position=bike.transform.position;
      transform.rotation=bike.transform.rotation;
      FootSpeed=0f;
    } else if(cc){
      if(bike) bike.SetInput(0f,0f,true); // parked bike stays parked
      float yaw=Rig?Rig.Yaw:transform.eulerAngles.y;
      Vector3 move=Quaternion.Euler(0f,yaw,0f)*new Vector3(h,0f,v);
      // p216 foot physics: fast attack, planted stop, weaker air
      // control, slope-aware speed (uphill slower, downhill capped)
      bool grounded216=cc.isGrounded;
      float rate216=!grounded216?2.6f
        :(move.magnitude>footMoveSm.magnitude?11f:14f);
      footMoveSm=Vector2.Lerp(footMoveSm,new Vector2(move.x,move.z),
                              1f-Mathf.Exp(-rate216*dt));
      Vector3 smMove=new Vector3(footMoveSm.x,0f,footMoveSm.y);
      float mag=Mathf.Clamp01(smMove.magnitude);
      float slopeF216=1f;
      if(grounded216&&Physics.Raycast(transform.position+Vector3.up*0.4f,
          Vector3.down,out var gh216,1.1f)&&mag>0.05f){
        float uphill=Vector3.Dot(smMove.normalized,gh216.normal);
        slopeF216=Mathf.Clamp(1f+uphill*0.85f,0.62f,1.12f); }
      FootSpeed=mag*(run?runSpeed:walkSpeed)*slopeF216;
      if(mag>0.02f){
        if(mag>0.08f) transform.rotation=Quaternion.RotateTowards(
          transform.rotation,Quaternion.LookRotation(smMove.normalized),
          turnSpeed*(grounded216?1f:0.45f)*dt);
        cc.Move(smMove.normalized*FootSpeed*dt);
      }
      // jump: coyote + buffer + variable height (release = short hop)
      if(grounded216){ coyote=0.12f;
        if(!wasFootGrounded216){ LastLanding216=Mathf.Max(0f,-fallVy216);
          if(LastLanding216>5f) footMoveSm*=0.55f; } // landing plant
        if(vy<0f) vy=-2f; }
      else coyote-=dt;
      wasFootGrounded216=grounded216; fallVy216=vy;
      jumpBuffer-=dt;
      if(jumpBuffer>0f&&coyote>0f){ vy=6.6f; jumpBuffer=0f; coyote=0f; JumpCount216++; }
      jumpGrace216-=dt; if(!jumpHeld216&&jumpGrace216<=0f&&vy>2.6f) vy=2.6f; // variable jump cut
      vy-=(vy>0f?17f:24f)*dt; // floatier rise, snappier fall
      vy=Mathf.Max(vy,-16f);
      cc.Move(Vector3.up*vy*dt);
    }

    // ---- camera drag / zoom ------------------------------------------------
    if(Rig){
      // settings slider, live; scaled to the 1280 reference width so a
      // drag turns the camera the same amount on any screen resolution
      float sens=0.25f*SaveSystem.Data.sensitivity*
                 1280f/Mathf.Max(320f,Screen.width);
      if(mouse!=null&&mouse.rightButton.isPressed){
        // 2-frame average smooths uneven delta reports without the
        // old low-pass tail that rotated on after the mouse stopped
        Vector2 d=mouse.delta.ReadValue();
        Vector2 avg=(d+orbitPrev)*0.5f; orbitPrev=d;
        Rig.AddOrbit(avg.x*sens,-avg.y*sens);
      } else if(orbitTouchId<0) orbitPrev=Vector2.zero; // not mid touch-drag
      if(mouse!=null){
        float scroll=mouse.scroll.ReadValue().y;
        if(scroll!=0f) Rig.Zoom(Mathf.Sign(scroll));
      }
      ReadTouchOrbit(sens);
    }

    // gentle stamina drain (floor 10, never harsh): eat/sleep to refill
    var pd=SaveSystem.Data;
    float drain=Riding&&bike
      ?OjolEgypt.Economy.EconomySystem.RideStaminaDrain(bike.SpeedKmh)
      :(run&&FootSpeed>0.5f
        ?OjolEgypt.Economy.EconomySystem.RunStaminaDrain:0f);
    if(drain>0f) pd.stamina=Mathf.Max(10f,pd.stamina-drain*dt);
  }

  // Drag on empty screen (not on a button) orbits the camera on touch;
  // two fingers pinch to zoom. Touches starting on UI never orbit, so
  // thumbs on gas/brake/joystick don't fight the camera.
  void ReadTouchOrbit(float sens){
    var touch=Touchscreen.current;
    if(touch==null) return;
    // collect pressed touches that didn't start on UI
    int count=0; Vector2 p0=Vector2.zero,p1=Vector2.zero;
    foreach(var t in touch.touches){
      int id=t.touchId.ReadValue();
      if(!t.press.isPressed){ uiTouches.Remove(id); continue; }
      if(t.press.wasPressedThisFrame){
        bool overUi=EventSystem.current&&
          EventSystem.current.IsPointerOverGameObject(id);
        if(overUi) uiTouches.Add(id);
        else if(orbitTouchId<0){ orbitTouchId=id;
          orbitLast=t.position.ReadValue(); }
      }
      if(uiTouches.Contains(id)) continue; // thumb on gas/joystick: no pinch
      if(count==0) p0=t.position.ReadValue();
      else if(count==1) p1=t.position.ReadValue();
      count++;
    }
    if(count>=2){ // pinch: zoom by finger-distance change, cancel orbit
      float dist=Vector2.Distance(p0,p1);
      if(pinchDist>0f&&Rig&&Mathf.Abs(dist-pinchDist)>0.6f)
        Rig.Zoom((dist-pinchDist)/70f); // deadband + gentler than /55
      pinchDist=dist; orbitTouchId=-1;
      return;
    }
    pinchDist=-1f;
    foreach(var t in touch.touches){
      if(t.press.isPressed&&t.touchId.ReadValue()==orbitTouchId){
        Vector2 pos=t.position.ReadValue();
        Vector2 d=pos-orbitLast; orbitLast=pos;
        Vector2 avg=(d+orbitPrev)*0.5f; orbitPrev=d; // 2-frame average
        Rig.AddOrbit(avg.x*sens*0.9f,-avg.y*sens*0.9f);
      } else if(!t.press.isPressed&&t.touchId.ReadValue()==orbitTouchId){
        orbitTouchId=-1;
      }
    }
  }

  void LateUpdate(){
    // PhotoMode's orbit runs in its own LateUpdate and must win while open.
    if(Rig&&!(PhotoMode.I&&PhotoMode.I.PanelActive)&&!(TrailerMode.I&&TrailerMode.I.Active))
      Rig.Tick(Time.deltaTime);
  }

  readonly Collider[] spotHits=new Collider[12];
  Vector3 DismountSpot(){
    Vector3[] dirs={transform.right,-transform.right,
                    -transform.forward,transform.forward};
    foreach(var dir in dirs){
      Vector3 cand=transform.position+dir*1.15f+Vector3.up*0.1f;
      int n=Physics.OverlapSphereNonAlloc(cand+Vector3.up*0.9f,0.34f,spotHits);
      bool blocked=false;
      for(int i=0;i<n;i++){ var t=spotHits[i].transform;
        if(t==transform||t.IsChildOf(transform)) continue;
        if(bike&&(t==bike.transform||t.IsChildOf(bike.transform))) continue;
        if(spotHits[i].isTrigger) continue;
        blocked=true; break; }
      if(!blocked) return cand;
    }
    return transform.position+Vector3.up*0.1f; // boxed in: step off in place
  }
  public void ToggleRide(){
    if(Riding){
      if(bike&&bike.SpeedKmh>22f){ // no jumping off at speed
        if(UI.Toast.I) UI.Toast.I.Show("هدّي الأول قبل ما تنزل! 🛑");
        return; }
      Riding=false;
      if(bike) bike.SetInput(0f,0f,true,false,0f,false,false);
      transform.position=DismountSpot();
      footMoveSm=Vector2.zero; vy=0f; coyote=0.14f; if(cc) cc.enabled=true; // p216 dismount jump window
    } else if(bike&&bike.SpeedKmh<20f&&Vector3.Distance(transform.position,
                                     bike.transform.position)<2.8f){
      Riding=true; if(cc) cc.enabled=false;
      transform.position=bike.transform.position;
      transform.rotation=bike.transform.rotation;
    } else if(UI.Toast.I) UI.Toast.I.Show("قرّب من الموتوسيكل عشان تركب 🏍️");
  }
 }
}
