using UnityEngine; using UnityEngine.UI; using UnityEngine.EventSystems;
using OjolEgypt.Core; using OjolEgypt.Player; using OjolEgypt.UI; using OjolEgypt.Vehicle;
namespace OjolEgypt.Systems {
 // Phase 11 touch layout: big thumb targets (gas/brake >=170px at the
 // 1280x720 reference), analog virtual joystick OR steer buttons (player's
 // choice, persisted), context groups that swap riding <-> on-foot
 // (gas/brake/reverse/handbrake/wheelie/stoppie vs jump/run/interact),
 // camera/horn/lights cluster, mount + joystick toggle. HoldButton gives
 // pressed feedback and multi-touch (gas + steer + handbrake together).
 // Axes are analog -1..1; PlayerController/bike smooth them further.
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
  static Button Big(Transform parent,string name,string label,Vector2 anchor,
                    Vector2 pos,Vector2 size,Color color,int font=30){
    var b=Bootstrap.Btn(parent,label,anchor,pos,size,color);
    b.gameObject.name=name;
    var txt=b.GetComponentInChildren<Text>(); if(txt) txt.fontSize=font;
    return b; }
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
    var gas=Big(tc.ridingGroup.transform,"GasBtn","بنزين ▲",new Vector2(1,0),
      new Vector2(-125,140),new Vector2(205,205),new Color(.13f,.62f,.25f,.88f),34);
    Hold(gas,h=>Throttle=h?1f:(Throttle>0f?0f:Throttle));
    var brake=Big(tc.ridingGroup.transform,"BrakeBtn","فرامل",new Vector2(1,0),
      new Vector2(-345,125),new Vector2(170,170),new Color(.72f,.16f,.16f,.88f),32);
    Hold(brake,h=>Brake=h);
    var rev=Big(tc.ridingGroup.transform,"ReverseBtn","رجوع ▼",new Vector2(1,0),
      new Vector2(-125,330),new Vector2(185,115),new Color(.55f,.38f,.16f,.88f));
    Hold(rev,h=>Throttle=h?-1f:(Throttle<0f?0f:Throttle));
    var hand=Big(tc.ridingGroup.transform,"HandbrakeBtn","فرامل يد",new Vector2(1,0),
      new Vector2(-345,285),new Vector2(170,110),new Color(.45f,.2f,.55f,.88f),26);
    Hold(hand,h=>Handbrake=h);
    var wheelie=Big(tc.ridingGroup.transform,"WheelieBtn","حصان",new Vector2(1,0),
      new Vector2(-345,410),new Vector2(170,100),new Color(.75f,.45f,.1f,.88f),26);
    Hold(wheelie,h=>Wheelie=h);
    var stoppie=Big(tc.ridingGroup.transform,"StoppieBtn","ستوبي",new Vector2(1,0),
      new Vector2(-125,455),new Vector2(185,90),new Color(.6f,.25f,.35f,.85f),26);
    Hold(stoppie,h=>Stoppie=h);

    // ---- right thumb: on foot (same spots, muscle memory) -----------------
    var jump=Big(tc.footGroup.transform,"JumpBtn","نط",new Vector2(1,0),
      new Vector2(-125,140),new Vector2(205,205),new Color(.15f,.5f,.7f,.88f),34);
    jump.onClick.AddListener(()=>pc.Jump());
    var run=Big(tc.footGroup.transform,"RunBtn","اجري",new Vector2(1,0),
      new Vector2(-345,125),new Vector2(170,170),new Color(.2f,.6f,.45f,.88f),30);
    Hold(run,h=>Run=h);
    var interact=Big(tc.footGroup.transform,"InteractBtn","تفاعل",new Vector2(1,0),
      new Vector2(-125,330),new Vector2(185,115),new Color(.7f,.55f,.15f,.9f),30);
    interact.onClick.AddListener(QueueInteract);

    // ---- left thumb: joystick or steer buttons ----------------------------
    var joyBase=new GameObject("JoystickBase");
    joyBase.transform.SetParent(tc.joystickGroup.transform,false);
    var jrt=joyBase.AddComponent<RectTransform>();
    jrt.anchorMin=jrt.anchorMax=new Vector2(0,0);
    jrt.anchoredPosition=new Vector2(175,320); jrt.sizeDelta=new Vector2(240,240);
    var jimg=joyBase.AddComponent<Image>();
    jimg.color=new Color(.15f,.2f,.32f,.55f);
    var knob=new GameObject("JoystickKnob");
    knob.transform.SetParent(joyBase.transform,false);
    var krt=knob.AddComponent<RectTransform>();
    krt.anchorMin=krt.anchorMax=new Vector2(.5f,.5f);
    krt.sizeDelta=new Vector2(104,104);
    var kimg=knob.AddComponent<Image>(); kimg.color=new Color(.9f,.75f,.25f,.9f);
    kimg.raycastTarget=false;
    var joy=joyBase.AddComponent<VirtualJoystick>();
    joy.knob=krt; joy.radius=78f;
    Bootstrap.Txt(joyBase.transform,"عصاية",26,new Vector2(.5f,.5f),
      Vector2.zero,Color.white).raycastTarget=false;

    var left=Big(tc.steerGroup.transform,"SteerLeftBtn","◀",new Vector2(0,0),
      new Vector2(100,320),new Vector2(155,155),new Color(.2f,.26f,.42f,.88f),44);
    Hold(left,h=>Steer=h?-1f:(Steer<0f?0f:Steer));
    var right=Big(tc.steerGroup.transform,"SteerRightBtn","▶",new Vector2(0,0),
      new Vector2(275,320),new Vector2(155,155),new Color(.2f,.26f,.42f,.88f),44);
    Hold(right,h=>Steer=h?1f:(Steer>0f?0f:Steer));

    // ---- centre bottom: mount + control-scheme toggle ---------------------
    var mount=Big(root,"MountBtn","انزل/اركب",new Vector2(.5f,0),
      new Vector2(0,64),new Vector2(230,88),new Color(.35f,.3f,.58f,.9f),28);
    mount.onClick.AddListener(()=>{ pc.ToggleRide();
      if(AudioManager.I) AudioManager.I.Click(); });
    var toggle=Big(root,"JoystickToggleBtn","",new Vector2(.5f,0),
      new Vector2(-255,64),new Vector2(210,88),new Color(.25f,.35f,.4f,.9f),25);
    tc.toggleLabel=toggle.GetComponentInChildren<Text>();
    toggle.onClick.AddListener(()=>{ UseJoystick=!UseJoystick;
      Steer=0f; if(!pc.Riding) Throttle=0f; JoystickActive=false;
      tc.Refresh(true);
      if(AudioManager.I) AudioManager.I.Click(); });

    // ---- top-right cluster: camera / horn / lights ------------------------
    var camBtn=Big(root,"CameraBtn","كاميرا",new Vector2(1,1),
      new Vector2(-65,-155),new Vector2(95,85),new Color(.25f,.3f,.48f,.9f),24);
    camBtn.onClick.AddListener(()=>{ pc.CycleCamera();
      if(AudioManager.I) AudioManager.I.Click(); });
    var horn=Big(root,"HornBtn","كلاكس",new Vector2(1,1),
      new Vector2(-170,-155),new Vector2(95,85),new Color(.9f,.7f,.12f,.92f),24);
    horn.onClick.AddListener(()=>{ if(bike) bike.Honk(); });
    var lights=Big(root,"LightsBtn","نور",new Vector2(1,1),
      new Vector2(-275,-155),new Vector2(95,85),new Color(.55f,.5f,.2f,.9f),26);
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
    if(img) img.color=h?baseColor*0.65f:baseColor;
    if(rt) rt.localScale=h?Vector3.one*0.94f:Vector3.one; }
  public void OnPointerDown(PointerEventData e)=>Set(true);
  public void OnPointerUp(PointerEventData e)=>Set(false);
  public void OnPointerExit(PointerEventData e)=>Set(false);
  void OnDisable()=>Set(false);
 }

 // Analog stick: x = steer / strafe, y = throttle / forward. Deadzone with
 // rescaling so small tilts still register smoothly.
 public class VirtualJoystick : MonoBehaviour, IPointerDownHandler,
                                IDragHandler, IPointerUpHandler {
  public RectTransform knob; public float radius=78f;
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
