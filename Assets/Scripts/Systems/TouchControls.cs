using UnityEngine; using UnityEngine.UI; using UnityEngine.EventSystems;
using OjolEgypt.Core; using OjolEgypt.Player; using OjolEgypt.UI; using OjolEgypt.Vehicle;
namespace OjolEgypt.Systems {
 // Phase 13 touch layout (fixes phase12-review clutter): the right cluster
 // is compact and semi-transparent so the road stays visible — gas/brake
 // keep >=170px width (thumb target + Phase11 check) but lose ~45% of
 // their area, secondary buttons shrink to one slim row each, the joystick
 // drops 240->176px, mount/toggle shrink, and camera/horn/lights become a
 // slim vertical strip on the right edge below the phone button instead of
 // a row colliding with money/rating. Everything is inset by the safe
 // area. Analog joystick OR steer buttons (persisted), riding <-> on-foot
 // context groups, HoldButton pressed feedback + multi-touch unchanged.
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
    var outline=b.gameObject.AddComponent<Outline>();
    outline.effectColor=new Color(1f,1f,1f,0.35f);
    outline.effectDistance=new Vector2(1.5f,-1.5f);
    var txt=b.GetComponentInChildren<Text>();
    if(txt){ txt.fontSize=font; txt.raycastTarget=false;
      txt.rectTransform.sizeDelta=size; }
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

    // ---- right thumb: riding (compact 2-column cluster, translucent) -----
    var gas=Big(tc.ridingGroup.transform,"GasBtn","بنزين ▲",new Vector2(1,0),
      new Vector2(-102,92),new Vector2(172,152),new Color(.13f,.62f,.25f,.60f),30);
    Hold(gas,h=>Throttle=h?1f:(Throttle>0f?0f:Throttle));
    var brake=Big(tc.ridingGroup.transform,"BrakeBtn","فرامل",new Vector2(1,0),
      new Vector2(-288,84),new Vector2(172,124),new Color(.72f,.16f,.16f,.60f),28);
    Hold(brake,h=>Brake=h);
    var rev=Big(tc.ridingGroup.transform,"ReverseBtn","رجوع ▼",new Vector2(1,0),
      new Vector2(-102,198),new Vector2(172,56),new Color(.55f,.38f,.16f,.55f),24);
    Hold(rev,h=>Throttle=h?-1f:(Throttle<0f?0f:Throttle));
    var hand=Big(tc.ridingGroup.transform,"HandbrakeBtn","فرامل يد",new Vector2(1,0),
      new Vector2(-288,174),new Vector2(172,52),new Color(.45f,.2f,.55f,.55f),23);
    Hold(hand,h=>Handbrake=h);
    var wheelie=Big(tc.ridingGroup.transform,"WheelieBtn","حصان",new Vector2(1,0),
      new Vector2(-288,228),new Vector2(172,52),new Color(.75f,.45f,.1f,.52f),23);
    Hold(wheelie,h=>Wheelie=h);
    var stoppie=Big(tc.ridingGroup.transform,"StoppieBtn","ستوبي",new Vector2(1,0),
      new Vector2(-102,252),new Vector2(172,50),new Color(.6f,.25f,.35f,.52f),23);
    Hold(stoppie,h=>Stoppie=h);

    // ---- right thumb: on foot (same spots, muscle memory) -----------------
    var jump=Big(tc.footGroup.transform,"JumpBtn","نط",new Vector2(1,0),
      new Vector2(-102,92),new Vector2(172,152),new Color(.15f,.5f,.7f,.60f),30);
    jump.onClick.AddListener(()=>pc.Jump());
    var run=Big(tc.footGroup.transform,"RunBtn","اجري",new Vector2(1,0),
      new Vector2(-288,84),new Vector2(172,124),new Color(.2f,.6f,.45f,.60f),27);
    Hold(run,h=>Run=h);
    var interact=Big(tc.footGroup.transform,"InteractBtn","تفاعل",new Vector2(1,0),
      new Vector2(-102,198),new Vector2(172,56),new Color(.7f,.55f,.15f,.62f),26);
    interact.onClick.AddListener(QueueInteract);

    // ---- left thumb: joystick or steer buttons ----------------------------
    var joyBase=new GameObject("JoystickBase");
    joyBase.transform.SetParent(tc.joystickGroup.transform,false);
    var jrt=joyBase.AddComponent<RectTransform>();
    jrt.anchorMin=jrt.anchorMax=new Vector2(0,0);
    jrt.anchoredPosition=SafePos(new Vector2(0,0),new Vector2(142,292)); jrt.sizeDelta=new Vector2(176,176);
    var jimg=joyBase.AddComponent<Image>();
    jimg.color=new Color(.15f,.2f,.32f,.38f);
    var knob=new GameObject("JoystickKnob");
    knob.transform.SetParent(joyBase.transform,false);
    var krt=knob.AddComponent<RectTransform>();
    krt.anchorMin=krt.anchorMax=new Vector2(.5f,.5f);
    krt.sizeDelta=new Vector2(80,80);
    var kimg=knob.AddComponent<Image>(); kimg.color=new Color(.9f,.75f,.25f,.75f);
    kimg.raycastTarget=false;
    var joy=joyBase.AddComponent<VirtualJoystick>();
    joy.knob=krt; joy.radius=58f;
    Bootstrap.Txt(joyBase.transform,"عصاية",22,new Vector2(.5f,.5f),
      Vector2.zero,Color.white).raycastTarget=false;

    var left=Big(tc.steerGroup.transform,"SteerLeftBtn","◀",new Vector2(0,0),
      new Vector2(84,292),new Vector2(128,128),new Color(.2f,.26f,.42f,.58f),40);
    Hold(left,h=>Steer=h?-1f:(Steer<0f?0f:Steer));
    var right=Big(tc.steerGroup.transform,"SteerRightBtn","▶",new Vector2(0,0),
      new Vector2(228,292),new Vector2(128,128),new Color(.2f,.26f,.42f,.58f),40);
    Hold(right,h=>Steer=h?1f:(Steer>0f?0f:Steer));

    // ---- centre bottom: mount + control-scheme toggle ---------------------
    var mount=Big(root,"MountBtn","انزل/اركب",new Vector2(.5f,0),
      new Vector2(0,48),new Vector2(196,62),new Color(.35f,.3f,.58f,.68f),25);
    mount.onClick.AddListener(()=>{ pc.ToggleRide();
      if(AudioManager.I) AudioManager.I.Click(); });
    var toggle=Big(root,"JoystickToggleBtn","",new Vector2(.5f,0),
      new Vector2(-198,48),new Vector2(168,62),new Color(.25f,.35f,.4f,.62f),23);
    tc.toggleLabel=toggle.GetComponentInChildren<Text>();
    toggle.onClick.AddListener(()=>{ UseJoystick=!UseJoystick;
      Steer=0f; if(!pc.Riding) Throttle=0f; JoystickActive=false;
      tc.Refresh(true);
      if(AudioManager.I) AudioManager.I.Click(); });

    // ---- right-edge strip: camera / horn / lights (below phone button) ---
    var camBtn=Big(root,"CameraBtn","كاميرا",new Vector2(1,1),
      new Vector2(-58,-196),new Vector2(96,54),new Color(.25f,.3f,.48f,.58f),21);
    camBtn.onClick.AddListener(()=>{ pc.CycleCamera();
      if(AudioManager.I) AudioManager.I.Click(); });
    var horn=Big(root,"HornBtn","كلاكس",new Vector2(1,1),
      new Vector2(-58,-258),new Vector2(96,54),new Color(.9f,.7f,.12f,.62f),21);
    horn.onClick.AddListener(()=>{ if(bike) bike.Honk(); });
    var lights=Big(root,"LightsBtn","نور",new Vector2(1,1),
      new Vector2(-58,-320),new Vector2(96,54),new Color(.55f,.5f,.2f,.58f),22);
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
