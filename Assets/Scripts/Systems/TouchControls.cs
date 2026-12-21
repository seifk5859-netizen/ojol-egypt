using System.Collections.Generic;
using UnityEngine; using UnityEngine.UI; using UnityEngine.EventSystems;
using UnityEngine.InputSystem; using OjolEgypt.Core; using OjolEgypt.Player; using OjolEgypt.UI; using OjolEgypt.Vehicle;
namespace OjolEgypt.Systems {
 // Phase 16C touch layout (phase15-hud.png: right edge was a stacked
 // wall of clipped pills, bottom-centre buttons touched the camera
 // label). Now three tidy thumb clusters, responsive like the HUD:
 //  - right thumb: gas/brake big in the corner, ONE secondary row
 //    (reverse/stoppie/wheelie/handbrake) above them, speed pill (HUD)
 //    above that. On foot the same spots become jump/run/interact.
 //  - left thumb: joystick or steer circles.
 //  - centre: mount + control-scheme toggle as one segmented row,
 //    clear of joystick and brake in both orientations.
 //  - camera/horn/lights: ONE row of three icon+label buttons under
 //    the phone button (landscape) / under the guidance pill
 //    (portrait) instead of three stacked clipped pills.
 // ApplyLayout() repositions everything when the effective canvas
 // size changes (rotation). Safe-area inset throughout; analog
 // joystick OR steer buttons (persisted), riding <-> on-foot groups,
 // HoldButton + multi-touch unchanged.
 // Phase 19C (phase18-avenue-hud.png: pedals were two huge slabs,
 // joystick a big empty disc, utility labels clipped/spilling): pedals
 // 150x118 -> 128x96, secondary 74x44 -> 68x40, joystick 132 -> 116
 // (knob 52), centre row 44 -> 40 tall, utility row is now three
 // full-word 52x44 buttons (كاميرا/كلاكس/نور, no clipped two-line
 // icon+label) right-aligned under the phone column. Joystick axes
 // get separate curves (steer finer than throttle).
 // Phase 20: pedals grow again but as the ONLY big bottom-right
 // cluster (gas/brake 148x112 landscape, 8px safe margin, clearer
 // بنزين ▲ / فرامل labels), secondary row 72x42 directly above
 // them sharing their span, mount alone bottom-centre. The two
 // tap-toggle secondaries that never need a thumb while riding --
 // lights (auto-on at night anyway) and the joystick/steer scheme
 // toggle -- move INTO the ☰ menu drawer (Bootstrap builds the drawer
 // after us, so WireDrawer() reparents them on the first Update that
 // finds it; HUD grew the drawer to fit). Camera + horn stay out
 // under the phone: both are used mid-ride. Joystick gets a ring,
 // direction ticks and an outlined knob so it no longer reads as a
 // plain empty disc. Wheelie/stoppie stay out: they are hold inputs,
 // useless inside a drawer.
 // Phase 17: bottom-centre row is a symmetric segmented pair with a
 // real 16px gap and clear air under the HUD camera pill (they touched
 // in phase16-hud.png); gas/reverse/steer buttons now ramp their axes
 // (binary -1/1 steer snapped the front wheel) instead of stepping;
 // joystick deadzone 0.12->0.09 with a fine-control curve and the knob
 // tracks the finger raw (it lagged inside the deadzone); HoldButton
 // no longer releases on pointer-exit, so a thumb sliding a few px on
 // the gas does not cut the throttle (EventSystem still delivers the
 // pointer-up to the pressed button).
 public class TouchControls : MonoBehaviour {
  public static float Throttle, Steer;
  public static bool Brake, Handbrake, Wheelie, Stoppie, Run, JoystickActive;
  public static bool LookBackHeld; // p212 hold eye button = look behind
  public static bool ModalSuppressed240{get;private set;} // p240 panels hide touch clusters
  public static void SetModalSuppressed240(bool v){ if(ModalSuppressed240==v)return;
    ModalSuppressed240=v; if(I)I.Refresh(true); }
  static bool interactQueued;
  public static void QueueInteract()=>interactQueued=true;
  public static bool ConsumeInteract(){ bool q=interactQueued;
    interactQueued=false; return q; }
  public static bool UseJoystick{
    get=>PlayerPrefs.GetInt("ojol.joystick",1)==1;
    set{ PlayerPrefs.SetInt("ojol.joystick",value?1:0); PlayerPrefs.Save(); } }
  // p217 HUGE LEAP 23 control schemes: 0 buttons 1 wheel 2 joystick 3 tilt
  public static TouchControls I{get;private set;}
  public static int Scheme{get=>PlayerPrefs.GetInt("ojol.scheme",UseJoystick?2:0);
    set{PlayerPrefs.SetInt("ojol.scheme",Mathf.Clamp(value,0,3));PlayerPrefs.Save();
      if(I)I.Refresh(true);}}
  public static float SteerSensitivity{get=>PlayerPrefs.GetFloat("ojol.steersens",1f);
    set{PlayerPrefs.SetFloat("ojol.steersens",Mathf.Clamp(value,.4f,2f));PlayerPrefs.Save();}}
  public static float ButtonSize{get=>PlayerPrefs.GetFloat("ojol.btnsize",1f);
    set{PlayerPrefs.SetFloat("ojol.btnsize",Mathf.Clamp(value,.8f,1.3f));PlayerPrefs.Save();
      if(I)I.ApplyLayout(true);}}
  public static float ButtonOpacity{get=>PlayerPrefs.GetFloat("ojol.btnopacity",1f);
    set{PlayerPrefs.SetFloat("ojol.btnopacity",Mathf.Clamp(value,.35f,1f));PlayerPrefs.Save();
      if(I)I.ApplyOpacity();}}
  public static bool MirrorLayout{get=>PlayerPrefs.GetInt("ojol.mirror",0)==1;
    set{PlayerPrefs.SetInt("ojol.mirror",value?1:0);PlayerPrefs.Save();
      if(I)I.ApplyLayout(true);}}
  public static float TiltNeutral{get=>PlayerPrefs.GetFloat("ojol.tiltneutral",0f);
    set{PlayerPrefs.SetFloat("ojol.tiltneutral",value);PlayerPrefs.Save();}}
  public static float WheelAngle{get;private set;} public static float TiltSteer{get;private set;}
  public static float MapTilt(float accelX){ float d=accelX-TiltNeutral;
    float dz=.06f; if(Mathf.Abs(d)<dz)return 0f;
    return Mathf.Clamp(Mathf.Sign(d)*(Mathf.Abs(d)-dz)/.34f,-1f,1f)*SteerSensitivity; }
  public static float MapWheel(float deg)=>Mathf.Clamp(deg/120f,-1f,1f)*SteerSensitivity;
  public void SimulateWheel(float deg){WheelAngle=Mathf.Clamp(deg,-140f,140f);
    if(wheelRt)wheelRt.localRotation=Quaternion.Euler(0,0,-WheelAngle);
    Steer=Mathf.Clamp(MapWheel(WheelAngle),-1f,1f);}
  public void SimulateTilt(float accelX){TiltSteer=Mathf.Clamp(MapTilt(accelX),-1f,1f);Steer=TiltSteer;}
  public void CalibrateTilt(float accelX){TiltNeutral=accelX;SimulateTilt(accelX);}

  // Legacy binder kept for any caller still wiring plain Buttons.
  public static void Bind(Button b,System.Action down,System.Action up){
   var t=b.gameObject.AddComponent<EventTrigger>();
   var e1=new EventTrigger.Entry{eventID=EventTriggerType.PointerDown}; e1.callback.AddListener(_=>down());
   var e2=new EventTrigger.Entry{eventID=EventTriggerType.PointerUp}; e2.callback.AddListener(_=>up());
   var e3=new EventTrigger.Entry{eventID=EventTriggerType.PointerExit}; e3.callback.AddListener(_=>up());
   t.triggers.Add(e1); t.triggers.Add(e2); t.triggers.Add(e3); }

  PlayerController pc;
  Transform root;
  GameObject ridingGroup, footGroup, joystickGroup, steerGroup, wheelGroup, tiltGroup;
  RectTransform wheelRt; Text tiltLabel;
  Text toggleLabel; bool lastRiding=true, lastJoystick=true; int lastScheme=-1;
  GameObject toggleGo, lightsGo; System.Collections.Generic.List<GameObject> utility244; bool drawerWired; float wireWait;
  bool gasHeld, revHeld, leftHeld, rightHeld; // ramped in Update
  Vector2 lastCanvas=Vector2.zero;
  readonly Dictionary<string,RectTransform> btns=
    new Dictionary<string,RectTransform>();
  RectTransform joyRt; VirtualJoystick joy;

  static GameObject Group(Transform root,string name){
    var go=new GameObject(name); go.transform.SetParent(root,false);
    var rt=go.AddComponent<RectTransform>();
    rt.anchorMin=Vector2.zero; rt.anchorMax=Vector2.one;
    rt.offsetMin=rt.offsetMax=Vector2.zero; return go; }
  static Vector2 SafePos(Vector2 anchor,Vector2 pos){
    Vector4 i=HUD.SafeInsets(); // shared safe-area math with the HUD
    if(anchor.x<0.5f) pos.x+=i.x; else if(anchor.x>0.5f) pos.x-=i.z;
    if(anchor.y<0.5f) pos.y+=i.y; else if(anchor.y>0.5f) pos.y-=i.w;
    return pos; }
  Button Big(Transform parent,string name,string label,int font=26){
    // position/size are set by ApplyLayout; build at a sane default
    var b=Bootstrap.Btn(parent,label,new Vector2(1,0),Vector2.zero,
                        new Vector2(120,60),Slate);
    b.gameObject.name=name;
    btns[name]=b.GetComponent<RectTransform>();
    var txt=b.GetComponentInChildren<Text>();
    if(txt){ txt.fontSize=font; txt.raycastTarget=false;
      txt.resizeTextForBestFit=true; // long Arabic labels shrink, never spill
      txt.resizeTextMinSize=12; txt.resizeTextMaxSize=font; }
    return b; }
  static readonly Color Slate=new Color(.10f,.14f,.22f,.78f); // p51 secondary buttons readable over bright road
  static void Hold(Button b,System.Action<bool> set){
    var hb=b.gameObject.AddComponent<HoldButton>(); hb.onHeld=set; }
  static void Tint(Button b,Color c){
    var img=b.GetComponent<Image>(); if(img) img.color=c; }
  void Place(string name,Vector2 anchor,Vector2 pos,Vector2 size){
    if(!btns.TryGetValue(name,out var rt)||!rt) return;
    if(MirrorLayout&&(anchor.x==0f||anchor.x==1f)){anchor.x=1f-anchor.x;pos.x=-pos.x;}
    if(anchor.y==0f){float k=ButtonSize;size*=k;pos.x*=k;pos.y*=k;}
    rt.anchorMin=rt.anchorMax=anchor; rt.pivot=new Vector2(.5f,.5f);
    rt.anchoredPosition=SafePos(anchor,pos); rt.sizeDelta=size;
    var txt=rt.GetComponentInChildren<Text>();
    if(txt) txt.rectTransform.sizeDelta=size; }

  // Drawer-local placement: no safe-area offset (the drawer itself is
  // already safe-placed by the HUD), anchor top-centre like MenuBtn.
  void PlaceLocal(string name,Vector2 pos,Vector2 size){
    if(!btns.TryGetValue(name,out var rt)||!rt) return;
    rt.anchorMin=rt.anchorMax=new Vector2(.5f,1f);
    rt.pivot=new Vector2(.5f,.5f);
    rt.anchoredPosition=pos; rt.sizeDelta=size;
    var txt=rt.GetComponentInChildren<Text>();
    if(txt) txt.rectTransform.sizeDelta=size; }
  // Park lights + scheme toggle in the menu drawer once Bootstrap has
  // built it (it is created after BuildLayout). Until then both stay
  // hidden so they never flash at the screen corner; if no drawer
  // ever appears (test scene), fall back to showing them in place.
  void WireDrawer(){
    if(drawerWired) return;
    var drawer=HUD.FindDeep(root,"MenuDrawer");
    if(!drawer){ wireWait+=Time.deltaTime;
      if(wireWait>2f){ drawerWired=true; // no drawer: keep them visible
        if(toggleGo) toggleGo.SetActive(true);
        if(lightsGo) lightsGo.SetActive(true);
        Place("JoystickToggleBtn",new Vector2(.5f,0),new Vector2(-116,32),
              new Vector2(96,44));
        Place("LightsBtn",new Vector2(1,1),new Vector2(-194,-118),
              new Vector2(68,44)); }
      return; }
    drawerWired=true;
    if(lightsGo){ lightsGo.transform.SetParent(drawer.transform,false);
      lightsGo.SetActive(true); }
    if(toggleGo){ toggleGo.transform.SetParent(drawer.transform,false);
      toggleGo.SetActive(true); }
    PlaceLocal("LightsBtn",new Vector2(0,-348),new Vector2(196,48));
    PlaceLocal("JoystickToggleBtn",new Vector2(0,-404),new Vector2(196,48));
  }

  void ApplyOpacity(){ foreach(var g in new[]{ridingGroup,footGroup,joystickGroup,steerGroup,wheelGroup,tiltGroup})
      if(g){var cg=g.GetComponent<CanvasGroup>(); if(!cg)cg=g.AddComponent<CanvasGroup>(); cg.alpha=ButtonOpacity;} }
  // All coordinates are pre-safe-area, centre-based. Landscape ref
  // 1280x720; portrait ref ~532 wide. Rows/columns share edges with
  // the HUD stacks (money/phone column, mount row, speed pill) so the
  // whole screen reads as a grid, with >=6px gaps everywhere.
  void PlaceLeft(RectTransform rt,float c,float size){ if(!rt)return;
    Vector2 a=MirrorLayout?new Vector2(1,0):new Vector2(0,0); float k=ButtonSize;
    rt.anchorMin=rt.anchorMax=a;
    rt.anchoredPosition=SafePos(a,new Vector2((MirrorLayout?-c:c)*k,c*k));
    rt.sizeDelta=new Vector2(size*k,size*k); }
  void PlaceTilt(){ var go=HUD.FindDeep(root,"TiltBadge"); if(!go)return;
    var rt=go.GetComponent<RectTransform>(); Vector2 a=MirrorLayout?new Vector2(1,0):new Vector2(0,0);
    rt.anchorMin=rt.anchorMax=a;
    rt.anchoredPosition=SafePos(a,new Vector2((MirrorLayout?-92:92)*ButtonSize,66*ButtonSize));
    rt.sizeDelta=new Vector2(168,92)*ButtonSize; }
  public void ApplyLayout(bool force=false){
    if(!root) return;
    Vector2 s=HUD.CanvasSize(root);
    if(!force&&(s-lastCanvas).sqrMagnitude<4f) return;
    lastCanvas=s;
    bool port=s.x<920f;
    Vector2 br=new Vector2(1,0), bl=new Vector2(0,0),
            bc=new Vector2(.5f,0), tr=new Vector2(1,1);
    if(!port){
      // right thumb: gas/brake 148x112, secondary row 4x72x42 above
      // sharing the pedal span (pedals 8..120, secondary 126..168,
      // HUD speed pill 174..208); 8px margin + safe area throughout
      // phase24 right cluster: pedals 132x100 (was 148x112 slabs),
      // ONE wide secondary pair (رجوع/فرامل يد, readable 17px) above,
      // wheelie/stoppie as small circles stacked on the right edge
      // clear of the pedals; speed pill (HUD) sits above the pair.
      Place("GasBtn",br,new Vector2(-86,68),new Vector2(132,100)); // p44 20px corner margin, p43 pedals clipped
      Place("BrakeBtn",br,new Vector2(-228,68),new Vector2(132,100));
      Place("JumpBtn",br,new Vector2(-86,68),new Vector2(132,100));
      Place("RunBtn",br,new Vector2(-228,68),new Vector2(132,100));
      Place("ReverseBtn",br,new Vector2(-86,144),new Vector2(132,44));
      Place("HandbrakeBtn",br,new Vector2(-228,144),new Vector2(132,44));
      Place("WheelieBtn",br,new Vector2(-48,210),new Vector2(56,56));
      Place("StoppieBtn",br,new Vector2(-114,210),new Vector2(56,56));
      Place("InteractBtn",br,new Vector2(-157,144),new Vector2(272,44));
      // left thumb
      PlaceLeft(joyRt,86,128); PlaceLeft(wheelRt,100,168); PlaceTilt();
      if(joy) joy.radius=42f;
      Place("SteerLeftBtn",bl,new Vector2(66,76),new Vector2(88,88));
      Place("SteerRightBtn",bl,new Vector2(162,76),new Vector2(88,88));
      // mount alone bottom-centre (scheme toggle lives in the menu),
      // clear of joystick (ends x140) and brake (starts ~x960)
      Place("MountBtn",bc,new Vector2(0,44),new Vector2(136,44)); // p44 bottom margin 22, was clipped
      // camera/horn under the phone button (lights is in the menu)
      // phase24: camera/horn round icon buttons under طلبات
      Place("CameraBtn",tr,new Vector2(-50,-148),new Vector2(56,56)); // p44 gap under phone pill, p43 circles tucked under it
      Place("HornBtn",tr,new Vector2(-118,-148),new Vector2(56,56));
      Place("LookBackBtn",tr,new Vector2(-186,-148),new Vector2(56,56)); // p212
    } else {
      // portrait: narrower pedals, secondary row matches their span,
      // mount alone above the joystick, camera/horn right under the
      // guidance pill (HUD portrait stack)
      // pedals 10..114, secondary 120..162, HUD speed pill 173..207
      Place("GasBtn",br,new Vector2(-72,66),new Vector2(108,96)); // p44 inset
      Place("BrakeBtn",br,new Vector2(-188,66),new Vector2(108,96));
      Place("JumpBtn",br,new Vector2(-72,66),new Vector2(108,96));
      Place("RunBtn",br,new Vector2(-188,66),new Vector2(108,96));
      Place("ReverseBtn",br,new Vector2(-72,140),new Vector2(108,44));
      Place("HandbrakeBtn",br,new Vector2(-188,140),new Vector2(108,44));
      Place("WheelieBtn",br,new Vector2(-46,200),new Vector2(52,52));
      Place("StoppieBtn",br,new Vector2(-108,200),new Vector2(52,52));
      Place("InteractBtn",br,new Vector2(-130,140),new Vector2(224,44));
      PlaceLeft(joyRt,80,120); PlaceLeft(wheelRt,94,156); PlaceTilt();
      if(joy) joy.radius=40f;
      Place("SteerLeftBtn",bl,new Vector2(54,66),new Vector2(84,84));
      Place("SteerRightBtn",bl,new Vector2(146,66),new Vector2(84,84));
      Place("MountBtn",bl,new Vector2(132,208),new Vector2(200,46));
      Place("CameraBtn",tr,new Vector2(-50,-292),new Vector2(56,56));
      Place("HornBtn",tr,new Vector2(-118,-292),new Vector2(56,56));
      Place("LookBackBtn",tr,new Vector2(-186,-292),new Vector2(56,56)); // p212
    }
  }

  public static TouchControls BuildLayout(Transform root,PlayerController pc,
                                          MotorbikeController bike){
    var tc=new GameObject("TouchControls").AddComponent<TouchControls>();
    tc.pc=pc; tc.root=root; I=tc;
    tc.ridingGroup=Group(root,"TouchRiding");
    tc.footGroup=Group(root,"TouchOnFoot");
    tc.joystickGroup=Group(root,"TouchJoystick");
    tc.steerGroup=Group(root,"TouchSteerButtons");
    tc.wheelGroup=Group(root,"TouchWheel"); tc.tiltGroup=Group(root,"TouchTilt");

    // ---- right thumb: riding ---------------------------------------------
    var gas=tc.Big(tc.ridingGroup.transform,"GasBtn","بنزين ▲",27);
    Tint(gas,new Color(.08f,.52f,.20f,.84f)); // p51 solid pedal, p50 washed over asphalt
    Hold(gas,h=>tc.gasHeld=h); // axis ramped in Update, no step
    var brake=tc.Big(tc.ridingGroup.transform,"BrakeBtn","فرامل",26);
    Tint(brake,new Color(.62f,.12f,.12f,.84f)); // p51
    Hold(brake,h=>Brake=h);
    var rev=tc.Big(tc.ridingGroup.transform,"ReverseBtn","رجوع ▼",18);
    Hold(rev,h=>tc.revHeld=h);
    var stoppie=tc.Big(tc.ridingGroup.transform,"StoppieBtn","▼",20);
    Hold(stoppie,h=>Stoppie=h);
    var wheelie=tc.Big(tc.ridingGroup.transform,"WheelieBtn","▲",20);
    Hold(wheelie,h=>Wheelie=h);
    var hand=tc.Big(tc.ridingGroup.transform,"HandbrakeBtn","فرامل يد",18);
    Hold(hand,h=>Handbrake=h);

    // ---- right thumb: on foot (same spots, muscle memory) -----------------
    var jump=tc.Big(tc.footGroup.transform,"JumpBtn","نط ▲",27);
    Tint(jump,new Color(.12f,.42f,.62f,.60f));
    jump.onClick.AddListener(()=>pc.Jump());
    var run=tc.Big(tc.footGroup.transform,"RunBtn","اجري »",25);
    Tint(run,new Color(.12f,.50f,.38f,.60f));
    Hold(run,h=>Run=h);
    var interact=tc.Big(tc.footGroup.transform,"InteractBtn","تفاعل",21);
    Tint(interact,new Color(.55f,.42f,.10f,.62f));
    interact.onClick.AddListener(QueueInteract);

    // ---- left thumb: joystick or steer buttons ----------------------------
    var joyBase=new GameObject("JoystickBase");
    joyBase.transform.SetParent(tc.joystickGroup.transform,false);
    var jrt=joyBase.AddComponent<RectTransform>();
    jrt.anchorMin=jrt.anchorMax=new Vector2(0,0);
    jrt.anchoredPosition=SafePos(new Vector2(0,0),new Vector2(76,76));
    jrt.sizeDelta=new Vector2(128,128);
    tc.joyRt=jrt;
    var jimg=joyBase.AddComponent<Image>();
    jimg.sprite=Bootstrap.CircleSprite; // round base, not a dark square
    jimg.color=new Color(.05f,.09f,.19f,.62f); // p199 brand navy joystick
    var jol=joyBase.AddComponent<Outline>(); // rim so the disc reads
    jol.effectColor=new Color(1f,1f,1f,.22f);
    jol.effectDistance=new Vector2(1.5f,-1.5f);
    // inner ring + direction ticks (phase20: was a plain empty disc)
    var ring=new GameObject("JoystickRing");
    ring.transform.SetParent(joyBase.transform,false);
    var rrt=ring.AddComponent<RectTransform>();
    rrt.anchorMin=rrt.anchorMax=new Vector2(.5f,.5f);
    rrt.sizeDelta=new Vector2(104,104);
    var rimg=ring.AddComponent<Image>();
    rimg.sprite=Bootstrap.CircleSprite;
    rimg.color=new Color(1f,1f,1f,.07f); rimg.raycastTarget=false;
    string[] ticks={"▲","▼","◀","▶"};
    Vector2[] tickPos={new Vector2(0,50),new Vector2(0,-50),
                       new Vector2(-50,0),new Vector2(50,0)};
    for(int i=0;i<4;i++){
      var tick=Bootstrap.Txt(joyBase.transform,ticks[i],14,
        new Vector2(.5f,.5f),tickPos[i],new Color(1f,1f,1f,.50f));
      tick.rectTransform.sizeDelta=new Vector2(22,22);
      tick.raycastTarget=false; }
    var knob=new GameObject("JoystickKnob");
    knob.transform.SetParent(joyBase.transform,false);
    var krt=knob.AddComponent<RectTransform>();
    krt.anchorMin=krt.anchorMax=new Vector2(.5f,.5f);
    krt.sizeDelta=new Vector2(56,56);
    var kimg=knob.AddComponent<Image>();
    kimg.sprite=Bootstrap.CircleSprite;
    kimg.color=new Color(.96f,.45f,.08f,.85f); // p199 orange knob
    kimg.raycastTarget=false;
    var kol=knob.AddComponent<Outline>();
    kol.effectColor=new Color(0f,0f,0f,.35f);
    kol.effectDistance=new Vector2(1.5f,-1.5f);
    var kdot=Bootstrap.Txt(knob.transform,"●",16,new Vector2(.5f,.5f),
                           Vector2.zero,new Color(.25f,.18f,.02f,.8f));
    kdot.rectTransform.sizeDelta=new Vector2(24,24);
    kdot.raycastTarget=false;
    tc.joy=joyBase.AddComponent<VirtualJoystick>();
    tc.joy.knob=krt; tc.joy.radius=42f;

    var left=tc.Big(tc.steerGroup.transform,"SteerLeftBtn","◀",32);
    left.GetComponent<Image>().sprite=Bootstrap.CircleSprite;
    left.GetComponent<Image>().type=Image.Type.Simple;
    Hold(left,h=>tc.leftHeld=h);
    var right=tc.Big(tc.steerGroup.transform,"SteerRightBtn","▶",32);
    right.GetComponent<Image>().sprite=Bootstrap.CircleSprite;
    right.GetComponent<Image>().type=Image.Type.Simple;
    Hold(right,h=>tc.rightHeld=h);

    // ---- p217 steering wheel (drag rotate) + tilt badge -------------------
    var wheelBase=new GameObject("SteeringWheel");
    wheelBase.transform.SetParent(tc.wheelGroup.transform,false);
    var wrt=wheelBase.AddComponent<RectTransform>(); wrt.anchorMin=wrt.anchorMax=new Vector2(0,0);
    wrt.anchoredPosition=new Vector2(92,92); wrt.sizeDelta=new Vector2(168,168); tc.wheelRt=wrt;
    var wimg=wheelBase.AddComponent<Image>(); wimg.sprite=Bootstrap.CircleSprite;
    wimg.color=new Color(.96f,.45f,.08f,.95f); // rim ring
    var inner=new GameObject("WheelInner"); inner.transform.SetParent(wheelBase.transform,false);
    var irt=inner.AddComponent<RectTransform>(); irt.anchorMin=irt.anchorMax=new Vector2(.5f,.5f);
    irt.sizeDelta=new Vector2(146,146);
    var iimg=inner.AddComponent<Image>(); iimg.sprite=Bootstrap.CircleSprite;
    iimg.color=new Color(.05f,.09f,.19f,.55f); iimg.raycastTarget=false;
    for(int i=0;i<3;i++){ var spoke=new GameObject("WheelSpoke"+i);
      spoke.transform.SetParent(wheelBase.transform,false);
      var srt=spoke.AddComponent<RectTransform>(); srt.anchorMin=srt.anchorMax=new Vector2(.5f,.5f);
      srt.sizeDelta=new Vector2(134,14); srt.localRotation=Quaternion.Euler(0,0,i*60f);
      var simg=spoke.AddComponent<Image>(); simg.sprite=Bootstrap.RoundedSprite; simg.type=Image.Type.Sliced;
      simg.color=new Color(.10f,.14f,.22f,.92f); simg.raycastTarget=false; }
    var hub=new GameObject("WheelHub"); hub.transform.SetParent(wheelBase.transform,false);
    var hrt=hub.AddComponent<RectTransform>(); hrt.anchorMin=hrt.anchorMax=new Vector2(.5f,.5f);
    hrt.sizeDelta=new Vector2(50,50);
    var himg=hub.AddComponent<Image>(); himg.sprite=Bootstrap.CircleSprite;
    himg.color=new Color(.96f,.45f,.08f,.96f); himg.raycastTarget=false;
    var htxt=Bootstrap.Txt(hub.transform,"وصّلها",17,new Vector2(.5f,.5f),Vector2.zero,Color.white);
    htxt.rectTransform.sizeDelta=new Vector2(56,30); htxt.raycastTarget=false;
    var topMark=Bootstrap.Txt(wheelBase.transform,"▲",24,new Vector2(.5f,.5f),new Vector2(0,68),
      new Color(.96f,.45f,.08f,1f));
    topMark.rectTransform.sizeDelta=new Vector2(30,30); topMark.raycastTarget=false;
    wheelBase.AddComponent<SteeringWheel>().owner=tc;
    var tiltBadge=tc.Big(tc.tiltGroup.transform,"TiltBadge","ميل الموبايل ◀ ▶",20);
    Tint(tiltBadge,new Color(.05f,.09f,.19f,.88f)); tc.tiltLabel=tiltBadge.GetComponentInChildren<Text>();
    tiltBadge.onClick.AddListener(()=>{ tc.CalibrateTilt(tc.ReadAccelX());
      if(AudioManager.I)AudioManager.I.Click(); });

    // ---- centre: mount + control-scheme toggle ----------------------------
    var mount=tc.Big(root,"MountBtn","انزل/اركب",20);
    Tint(mount,new Color(.05f,.09f,.19f,.92f)); // p199 brand navy mount
    mount.onClick.AddListener(()=>{ pc.ToggleRide();
      if(AudioManager.I) AudioManager.I.Click(); });
    var toggle=tc.Big(root,"JoystickToggleBtn","",19);
    tc.toggleGo=toggle.gameObject; tc.utility244=new System.Collections.Generic.List<GameObject>();
    tc.toggleLabel=toggle.GetComponentInChildren<Text>();
    toggle.gameObject.SetActive(false); // shown once parked in the drawer
    toggle.onClick.AddListener(()=>{ Scheme=(Scheme+1)%4;
      Steer=0f; if(!pc.Riding) Throttle=0f; JoystickActive=false;
      if(AudioManager.I) AudioManager.I.Click(); });

    // ---- utility row: camera / horn (lights lives in the menu) -----------
    // phase24: wheelie/stoppie + camera/horn are round icon buttons
    foreach(var cb in new[]{wheelie,stoppie}){
      cb.GetComponent<Image>().sprite=Bootstrap.CircleSprite;
      cb.GetComponent<Image>().type=Image.Type.Simple; }
    var camBtn=tc.Big(root,"CameraBtn","◉",24); tc.utility244.Add(camBtn.gameObject);
    camBtn.GetComponent<Image>().sprite=Bootstrap.CircleSprite;
    camBtn.GetComponent<Image>().type=Image.Type.Simple;
    Tint(camBtn,new Color(.05f,.09f,.19f,.92f)); // p199 brand navy camera
    camBtn.onClick.AddListener(()=>{ pc.CycleCamera();
      if(AudioManager.I) AudioManager.I.Click(); });
    var horn=tc.Big(root,"HornBtn","♪",24); tc.utility244.Add(horn.gameObject);
    horn.GetComponent<Image>().sprite=Bootstrap.CircleSprite;
    horn.GetComponent<Image>().type=Image.Type.Simple;
    Tint(horn,new Color(.96f,.45f,.08f,.95f)); // p199 brand orange horn
    horn.onClick.AddListener(()=>{ if(bike) bike.Honk(); });
    var eye=tc.Big(root,"LookBackBtn","ورا",19); tc.utility244.Add(eye.gameObject); // p212 hold to look behind
    eye.GetComponent<Image>().sprite=Bootstrap.CircleSprite;
    eye.GetComponent<Image>().type=Image.Type.Simple;
    Tint(eye,new Color(.05f,.09f,.19f,.92f));
    Hold(eye,h=>LookBackHeld=h);
    var lights=tc.Big(root,"LightsBtn","☀ نور الموتوسيكل",19);
    tc.lightsGo=lights.gameObject;
    lights.gameObject.SetActive(false); // shown once parked in the drawer
    lights.onClick.AddListener(()=>{ if(bike) bike.ToggleLights();
      if(AudioManager.I) AudioManager.I.Click(); });

    tc.ApplyLayout(true);
    tc.Refresh(true); tc.ApplyOpacity();
    return tc;
  }
  static float Ramp(float cur,float target,float attack,float release,
                    float dt){
    float rate=target==0f?release
      :cur!=0f&&Mathf.Sign(target)!=Mathf.Sign(cur)?attack*1.6f:attack;
    float next=Mathf.Lerp(cur,target,1f-Mathf.Exp(-rate*dt));
    return Mathf.Abs(next-target)<0.004f?target:next; }
  void Update(){
    ApplyLayout(); // rotation / resize
    WireDrawer(); // park lights/toggle in the menu once it exists
    if(pc&&(pc.Riding!=lastRiding||Scheme!=lastScheme)) Refresh(false);
    if(Scheme==3&&pc&&pc.Riding) SimulateTilt(ReadAccelX());
    if(Scheme==1&&!SteeringWheel.Held&&Mathf.Abs(WheelAngle)>0.1f)
      SimulateWheel(Mathf.Lerp(WheelAngle,0f,1f-Mathf.Exp(-7f*Mathf.Min(Time.deltaTime,.05f))));
    // Button axes ramp like the keyboard's (phase17): full lock/full
    // throttle still reached in ~0.15s, release is faster, reversal
    // fastest. The joystick owns the axes while deflected.
    if(!JoystickActive&&Scheme!=1&&Scheme!=3){
      float dt=Mathf.Min(Time.deltaTime,0.05f);
      float steerT=(rightHeld?1f:0f)-(leftHeld?1f:0f);
      float thrT=(gasHeld?1f:0f)-(revHeld?1f:0f);
      Steer=Ramp(Steer,Mathf.Clamp(steerT*SteerSensitivity,-1f,1f),14f,18f,dt);
      Throttle=Ramp(Throttle,thrT,8f,12f,dt);
    } }
  public float ReadAccelX(){ var a=Accelerometer.current;
    if(a==null)return TiltNeutral; if(!a.enabled)InputSystem.EnableDevice(a);
    Vector3 g=a.acceleration.ReadValue();
    // landscape: roll axis is y in device space; portrait x. Sign: tilt right = steer right.
    return Screen.width>=Screen.height?-g.y:g.x; }
  public void Refresh(bool force){
    bool riding=!pc||pc.Riding;
    if(!force&&riding==lastRiding&&Scheme==lastScheme) return;
    lastRiding=riding; lastScheme=Scheme; lastJoystick=Scheme==2;
    bool show=!ModalSuppressed240; // p240 no pedals/joystick behind panels
    if(ridingGroup) ridingGroup.SetActive(show&&riding);
    if(footGroup) footGroup.SetActive(show&&!riding);
    // on foot always joystick (wheel/tilt are riding schemes)
    if(joystickGroup) joystickGroup.SetActive(show&&(!riding||Scheme==2));
    if(steerGroup) steerGroup.SetActive(show&&riding&&Scheme==0);
    if(wheelGroup) wheelGroup.SetActive(show&&riding&&Scheme==1);
    if(tiltGroup) tiltGroup.SetActive(show&&riding&&Scheme==3);
    if(utility244!=null) foreach(var u244 in utility244) if(u244)u244.SetActive(show); // p244 utility row yields to panels
    string[] schemeNames={"أزرار","دريكسيون","عصاية","ميل الموبايل"};
    if(toggleLabel) toggleLabel.text=ArabicShaper.Shape("التحكم: "+schemeNames[Scheme]);
    // never leave a held input stuck on after a group swap
    Brake=Handbrake=Wheelie=Stoppie=Run=false;
    gasHeld=revHeld=leftHeld=rightHeld=false;
    if(Scheme!=2) JoystickActive=false; Steer=0f; WheelAngle=0f;
    if(wheelRt)wheelRt.localRotation=Quaternion.identity; ApplyOpacity();
  }
 }

 // Press-and-hold with visual feedback; EventSystem gives multi-touch.
 public class HoldButton : MonoBehaviour, IPointerDownHandler,
                             IPointerUpHandler { // no exit-release: see header
  public System.Action<bool> onHeld;
  Image img; Color baseColor; RectTransform rt; bool held;
  void Awake(){ img=GetComponent<Image>(); rt=GetComponent<RectTransform>();
    if(img) baseColor=img.color; }
  void Set(bool h){ if(held==h) return; held=h; onHeld?.Invoke(h);
    if(img){ Color c=baseColor;
      if(h){ c=new Color(Mathf.Min(1f,c.r*1.35f+0.12f),
                         Mathf.Min(1f,c.g*1.35f+0.12f),
                         Mathf.Min(1f,c.b*1.35f+0.12f),
                         Mathf.Min(1f,c.a+0.35f)); }
      img.color=c; }
    if(rt) rt.localScale=h?Vector3.one*0.95f:Vector3.one; }
  public void OnPointerDown(PointerEventData e)=>Set(true);
  public void OnPointerUp(PointerEventData e)=>Set(false);
  void OnDisable()=>Set(false);
 }

 // Analog stick: x = steer / strafe, y = throttle / forward. Deadzone with
 // rescaling so small tilts still register smoothly.
 public class VirtualJoystick : MonoBehaviour, IPointerDownHandler,
                                IDragHandler, IPointerUpHandler {
  public RectTransform knob; public float radius=58f;
  public Vector2 Value{get;private set;}
  RectTransform rt;
  void Awake()=>rt=GetComponent<RectTransform>();
  void Apply(Vector2 local){
    Vector2 v=Vector2.ClampMagnitude(local/radius,1f);
    float m=v.magnitude;
    // 0.09 deadzone (was 0.12: small corrections felt dead), rescaled
    // so there is no step at the edge, gentle curve for fine control
    // at small tilt while full tilt still gives full lock/throttle
    float mag=m<0.09f?0f:Mathf.Pow((m-0.09f)/0.91f,1.1f);
    Value=m>0.0001f?v/m*mag:Vector2.zero;
    if(knob) knob.anchoredPosition=v*radius; // knob tracks finger raw
    // phase19C per-axis feel: steer gets a finer centre (small tilts =
    // small corrections, full tilt still full lock), throttle stays
    // near-linear so the bike answers the thumb
    TouchControls.Steer=Mathf.Clamp(Mathf.Sign(Value.x)*Mathf.Pow(Mathf.Abs(Value.x),1.25f)*TouchControls.SteerSensitivity,-1f,1f);
    TouchControls.Throttle=Mathf.Sign(Value.y)*Mathf.Pow(Mathf.Abs(Value.y),1.05f);
    TouchControls.JoystickActive=m>=0.09f;
  }
  public void SetValue(Vector2 v)=>Apply(v*radius); // tests / accessibility
  void FromEvent(PointerEventData e){
    if(RectTransformUtility.ScreenPointToLocalPointInRectangle(
         rt,e.position,e.pressEventCamera,out Vector2 local)) Apply(local); }
  public void OnPointerDown(PointerEventData e)=>FromEvent(e);
  public void OnDrag(PointerEventData e)=>FromEvent(e);
  public void OnPointerUp(PointerEventData e){ Apply(Vector2.zero);
    TouchControls.JoystickActive=false; }
  void OnDisable(){ if(TouchControls.JoystickActive){
    TouchControls.Steer=0f; TouchControls.Throttle=0f;
    TouchControls.JoystickActive=false; } Value=Vector2.zero;
    if(knob) knob.anchoredPosition=Vector2.zero; }
 }

 // p217 drag-rotate steering wheel: angle delta around centre, spring return.
 public class SteeringWheel : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler {
  public TouchControls owner; public static bool Held{get;private set;}
  RectTransform rt; float lastAng;
  void Awake()=>rt=GetComponent<RectTransform>();
  float Angle(PointerEventData e){
    RectTransformUtility.ScreenPointToLocalPointInRectangle(rt,e.position,e.pressEventCamera,out Vector2 l);
    return Mathf.Atan2(l.y,l.x)*Mathf.Rad2Deg; }
  public void OnPointerDown(PointerEventData e){Held=true;lastAng=Angle(e);}
  public void OnDrag(PointerEventData e){ float a=Angle(e);
    float d=Mathf.DeltaAngle(lastAng,a); lastAng=a;
    if(owner)owner.SimulateWheel(TouchControls.WheelAngle-d); } // drag top right = clockwise = steer right
  public void OnPointerUp(PointerEventData e)=>Held=false;
  void OnDisable()=>Held=false;
 }
}
