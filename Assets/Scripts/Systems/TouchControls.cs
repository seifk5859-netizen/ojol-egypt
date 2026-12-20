using UnityEngine; using UnityEngine.UI; using UnityEngine.EventSystems;
using OjolEgypt.Core; using OjolEgypt.Player; using OjolEgypt.UI; using OjolEgypt.Vehicle;
namespace OjolEgypt.Systems {
 // Phase 15C touch layout (phase14 screenshot: joystick + right-side
 // buttons still ate ~1/3 of the screen): everything shrank ~20% and
 // went more translucent, grouped into three thumb clusters only.
 // Right thumb: gas/brake stay 176px wide (thumb target + Phase11
 // check) but shorter, one slim secondary row above them, speed pill
 // (HUD) over that row. Left thumb: 128px joystick (was 168) or 88px
 // steer circles in the corner. Camera/horn/lights: one slim
 // semi-transparent strip on the right edge under the phone button.
 // Bottom-centre: compact mount + control-scheme toggle. Safe-area
 // inset throughout; analog joystick OR steer buttons (persisted),
 // riding <-> on-foot context groups, HoldButton + multi-touch same.
 public class TouchControls : MonoBehaviour {
  public static float Throttle, Steer;
  public static bool Brake, Handbrake, Wheelie, Stoppie, Run, JoystickActive;
  static bool interactQueued;
  public static void QueueInteract()=>interactQueued=true;
  public static bool ConsumeInteract(){ bool q=interactQueued;
    interactQueued=false; return q; }
  public static bool UseJoystick{
    get=>PlayerPrefs.GetInt("ojol.joystick",1)==1;
    set{ PlayerPrefs.SetInt("ojol.joystick",value?1:0); PlayerPrefs.Save(); } }

  // Legacy binder kept for any caller still wiring plain Buttons.
  public static void Bind(Button b,System.Action down,System.Action up){
   var t=b.gameObject.AddComponent<EventTrigger>();
   var e1=new EventTrigger.Entry{eventID=EventTriggerType.PointerDown}; e1.callback.AddListener(_=>down());
   var e2=new EventTrigger.Entry{eventID=EventTriggerType.PointerUp}; e2.callback.AddListener(_=>up());
   var e3=new EventTrigger.Entry{eventID=EventTriggerType.PointerExit}; e3.callback.AddListener(_=>up());
   t.triggers.Add(e1); t.triggers.Add(e2); t.triggers.Add(e3); }

  PlayerController pc;
  GameObject ridingGroup, footGroup, joystickGroup, steerGroup;
  Text toggleLabel; bool lastRiding=true, lastJoystick=true;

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
  static Button Big(Transform parent,string name,string label,Vector2 anchor,
                    Vector2 pos,Vector2 size,Color color,int font=26){
    var b=Bootstrap.Btn(parent,label,anchor,SafePos(anchor,pos),size,color);
    b.gameObject.name=name;
    var txt=b.GetComponentInChildren<Text>();
    if(txt){ txt.fontSize=font; txt.raycastTarget=false;
      txt.rectTransform.sizeDelta=size;
      txt.resizeTextForBestFit=true; // long Arabic labels shrink, never spill
      txt.resizeTextMinSize=14; txt.resizeTextMaxSize=font; }
    return b; }
  static readonly Color Slate=new Color(.10f,.14f,.22f,.42f);
  static void Hold(Button b,System.Action<bool> set){
    var hb=b.gameObject.AddComponent<HoldButton>(); hb.onHeld=set; }

  public static TouchControls BuildLayout(Transform root,PlayerController pc,
                                          MotorbikeController bike){
    var tc=new GameObject("TouchControls").AddComponent<TouchControls>();
    tc.pc=pc;
    tc.ridingGroup=Group(root,"TouchRiding");
    tc.footGroup=Group(root,"TouchOnFoot");
    tc.joystickGroup=Group(root,"TouchJoystick");
    tc.steerGroup=Group(root,"TouchSteerButtons");

    // ---- right thumb: riding ---------------------------------------------
    // gas/brake in the corner, one slim secondary row above them
    // (right-to-left: reverse nearest the gas thumb, then stoppie,
    // wheelie, handbrake). Cluster spans x926..1268, bottom16..193.
    var gas=Big(tc.ridingGroup.transform,"GasBtn","بنزين ▲",new Vector2(1,0),
      new Vector2(-100,82),new Vector2(176,132),new Color(.10f,.55f,.22f,.52f),28);
    Hold(gas,h=>Throttle=h?1f:(Throttle>0f?0f:Throttle));
    var brake=Big(tc.ridingGroup.transform,"BrakeBtn","فرامل",new Vector2(1,0),
      new Vector2(-288,72),new Vector2(176,112),new Color(.65f,.14f,.14f,.52f),26);
    Hold(brake,h=>Brake=h);
    var rev=Big(tc.ridingGroup.transform,"ReverseBtn","رجوع ▼",new Vector2(1,0),
      new Vector2(-50,172),new Vector2(76,42),Slate,18);
    Hold(rev,h=>Throttle=h?-1f:(Throttle<0f?0f:Throttle));
    var stoppie=Big(tc.ridingGroup.transform,"StoppieBtn","ستوبي",new Vector2(1,0),
      new Vector2(-134,172),new Vector2(76,42),Slate,18);
    Hold(stoppie,h=>Stoppie=h);
    var wheelie=Big(tc.ridingGroup.transform,"WheelieBtn","حصان",new Vector2(1,0),
      new Vector2(-218,172),new Vector2(76,42),Slate,18);
    Hold(wheelie,h=>Wheelie=h);
    var hand=Big(tc.ridingGroup.transform,"HandbrakeBtn","فرامل يد",new Vector2(1,0),
      new Vector2(-302,172),new Vector2(76,42),Slate,18);
    Hold(hand,h=>Handbrake=h);

    // ---- right thumb: on foot (same spots, muscle memory) -----------------
    var jump=Big(tc.footGroup.transform,"JumpBtn","نط",new Vector2(1,0),
      new Vector2(-100,82),new Vector2(176,132),new Color(.12f,.42f,.62f,.52f),28);
    jump.onClick.AddListener(()=>pc.Jump());
    var run=Big(tc.footGroup.transform,"RunBtn","اجري",new Vector2(1,0),
      new Vector2(-288,72),new Vector2(176,112),new Color(.12f,.50f,.38f,.52f),25);
    Hold(run,h=>Run=h);
    var interact=Big(tc.footGroup.transform,"InteractBtn","تفاعل",new Vector2(1,0),
      new Vector2(-94,172),new Vector2(164,42),new Color(.55f,.42f,.10f,.55f),21);
    interact.onClick.AddListener(QueueInteract);

    // ---- left thumb: joystick or steer buttons ----------------------------
    var joyBase=new GameObject("JoystickBase");
    joyBase.transform.SetParent(tc.joystickGroup.transform,false);
    var jrt=joyBase.AddComponent<RectTransform>();
    jrt.anchorMin=jrt.anchorMax=new Vector2(0,0);
    jrt.anchoredPosition=SafePos(new Vector2(0,0),new Vector2(88,88));
    jrt.sizeDelta=new Vector2(128,128);
    var jimg=joyBase.AddComponent<Image>();
    jimg.sprite=Bootstrap.CircleSprite; // round base, not a dark square
    jimg.color=new Color(.10f,.14f,.22f,.32f);
    var knob=new GameObject("JoystickKnob");
    knob.transform.SetParent(joyBase.transform,false);
    var krt=knob.AddComponent<RectTransform>();
    krt.anchorMin=krt.anchorMax=new Vector2(.5f,.5f);
    krt.sizeDelta=new Vector2(56,56);
    var kimg=knob.AddComponent<Image>();
    kimg.sprite=Bootstrap.CircleSprite;
    kimg.color=new Color(.92f,.76f,.25f,.65f);
    kimg.raycastTarget=false;
    var joy=joyBase.AddComponent<VirtualJoystick>();
    joy.knob=krt; joy.radius=42f;

    var left=Big(tc.steerGroup.transform,"SteerLeftBtn","◀",new Vector2(0,0),
      new Vector2(64,76),new Vector2(88,88),Slate,32);
    left.GetComponent<Image>().sprite=Bootstrap.CircleSprite;
    left.GetComponent<Image>().type=Image.Type.Simple;
    Hold(left,h=>Steer=h?-1f:(Steer<0f?0f:Steer));
    var right=Big(tc.steerGroup.transform,"SteerRightBtn","▶",new Vector2(0,0),
      new Vector2(164,76),new Vector2(88,88),Slate,32);
    right.GetComponent<Image>().sprite=Bootstrap.CircleSprite;
    right.GetComponent<Image>().type=Image.Type.Simple;
    Hold(right,h=>Steer=h?1f:(Steer>0f?0f:Steer));

    // ---- centre bottom: mount + control-scheme toggle ---------------------
    var mount=Big(root,"MountBtn","انزل/اركب",new Vector2(.5f,0),
      new Vector2(84,36),new Vector2(152,46),new Color(.30f,.24f,.55f,.55f),22);
    mount.onClick.AddListener(()=>{ pc.ToggleRide();
      if(AudioManager.I) AudioManager.I.Click(); });
    var toggle=Big(root,"JoystickToggleBtn","",new Vector2(.5f,0),
      new Vector2(-58,36),new Vector2(116,46),Slate,20);
    tc.toggleLabel=toggle.GetComponentInChildren<Text>();
    toggle.onClick.AddListener(()=>{ UseJoystick=!UseJoystick;
      Steer=0f; if(!pc.Riding) Throttle=0f; JoystickActive=false;
      tc.Refresh(true);
      if(AudioManager.I) AudioManager.I.Click(); });

    // ---- right-edge strip: camera / horn / lights -------------------------
    // one slim semi-transparent strip under the phone button, 6px gaps
    // so it reads as a single cluster (money -> orders -> these)
    var camBtn=Big(root,"CameraBtn","◉ كاميرا",new Vector2(1,1),
      new Vector2(-54,-128),new Vector2(84,40),Slate,17);
    camBtn.onClick.AddListener(()=>{ pc.CycleCamera();
      if(AudioManager.I) AudioManager.I.Click(); });
    var horn=Big(root,"HornBtn","♪ كلاكس",new Vector2(1,1),
      new Vector2(-54,-174),new Vector2(84,40),Slate,17);
    horn.onClick.AddListener(()=>{ if(bike) bike.Honk(); });
    var lights=Big(root,"LightsBtn","☀ نور",new Vector2(1,1),
      new Vector2(-54,-220),new Vector2(84,40),Slate,17);
    lights.onClick.AddListener(()=>{ if(bike) bike.ToggleLights();
      if(AudioManager.I) AudioManager.I.Click(); });

    tc.Refresh(true);
    return tc;
  }
  void Update(){ if(pc&&(pc.Riding!=lastRiding||UseJoystick!=lastJoystick))
    Refresh(false); }
  public void Refresh(bool force){
    bool riding=!pc||pc.Riding;
    if(!force&&riding==lastRiding&&UseJoystick==lastJoystick) return;
    lastRiding=riding; lastJoystick=UseJoystick;
    if(ridingGroup) ridingGroup.SetActive(riding);
    if(footGroup) footGroup.SetActive(!riding);
    if(joystickGroup) joystickGroup.SetActive(UseJoystick);
    if(steerGroup) steerGroup.SetActive(!UseJoystick);
    if(toggleLabel) toggleLabel.text=ArabicShaper.Shape(
      UseJoystick?"عصاية":"أزرار");
    // never leave a held input stuck on after a group swap
    Brake=Handbrake=Wheelie=Stoppie=Run=false;
    if(!UseJoystick) JoystickActive=false;
  }
 }

 // Press-and-hold with visual feedback; EventSystem gives multi-touch.
 public class HoldButton : MonoBehaviour, IPointerDownHandler,
                             IPointerUpHandler, IPointerExitHandler {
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
  public void OnPointerExit(PointerEventData e)=>Set(false);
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
    Value=m<0.12f?Vector2.zero:v.normalized*((m-0.12f)/0.88f);
    if(knob) knob.anchoredPosition=Value*radius;
    TouchControls.Steer=Value.x; TouchControls.Throttle=Value.y;
    TouchControls.JoystickActive=m>=0.12f;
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
}
