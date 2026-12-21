using System.Collections; using System.Collections.Generic; using System.IO;
using UnityEngine; using UnityEngine.UI; using UnityEngine.InputSystem;
using OjolEgypt.Core; using OjolEgypt.Player; using OjolEgypt.UI;
namespace OjolEgypt.Systems {
 // Phase 8B: photo mode. Toggle() hides every canvas child except the photo
 // bar (their exact active states are restored on exit), then a free orbit
 // camera circles the player: drag (mouse/touch) to orbit, scroll / pinch /
 // +/- buttons to zoom. The game keeps running (action shots); the orbit is
 // applied in LateUpdate so it wins over PlayerController.UpdateCamera, and
 // exiting needs no camera restore -- PlayerController repositions the camera
 // absolutely next frame. Capture() hides the bar for one frame, grabs the
 // screen (filter tint included, UI excluded) and writes a PNG to
 // persistentDataPath/Screenshots. Filters are a full-screen overlay tint
 // (no post-processing package dependency): طبيعي/دافي/بارد/سيبيا/غروب/ليلي.
 public class PhotoMode : MonoBehaviour {
  public static PhotoMode I { get; private set; }
  static readonly string[] FilterNames={"طبيعي","دافي","بارد","سيبيا","غروب","ليلي"};
  static readonly Color[] FilterTints={
   new Color(0,0,0,0), new Color(1f,.62f,.25f,.16f), new Color(.35f,.60f,1f,.16f),
   new Color(.76f,.55f,.30f,.24f), new Color(1f,.40f,.55f,.15f),
   new Color(.15f,.25f,.70f,.22f) };
  public int FilterCount=>FilterNames.Length;
  public int CurrentFilter { get; private set; }
  // p212 photo frames + thirds grid, baked into the capture.
  static readonly string[] FrameNames={"من غير إطار","بولارويد","فيلم","دهبي"};
  public int FrameCount=>FrameNames.Length;
  public int CurrentFrame { get; private set; }
  public bool GridOn { get; private set; }=true;
  public string LastCapturePath { get; private set; }
  public bool PanelActive { get; private set; }

  Transform root, player; Camera cam;
  GameObject bar, tintGo; Image tint; Text filterLabel, hintLabel;
  GameObject frameGo, gridGo; Text frameLabel, frameCaption;
  Image[] frameEdges=new Image[4];
  readonly List<GameObject> hidden=new List<GameObject>();
  readonly List<bool> hiddenWasActive=new List<bool>();
  float yaw, pitch=16f, dist=7.5f; bool dragging, capturing;
  Vector2 lastPointer; float lastPinch;

  void Awake(){ I=this; }
  void OnDestroy(){ if(I==this) I=null; if(PanelActive) RestoreCanvas(); }
  void Update(){ var kb=Keyboard.current;
   if(PanelActive&&kb!=null&&(kb.escapeKey.wasPressedThisFrame||
      kb.cKey.wasPressedThisFrame)) Toggle(); }

  public void Build(Transform canvasRoot,PlayerController pc,Camera camera)=>
   Build(canvasRoot,pc?pc.transform:null,camera);
  public void Build(Transform canvasRoot,Transform playerT,Camera camera){
   root=canvasRoot; player=playerT; cam=camera;
   if(root==null||bar!=null) return;
   // filter tint first (under the bar, over the 3D view), never blocks input
   tintGo=new GameObject("PhotoTint"); tintGo.transform.SetParent(root,false);
   var trt=tintGo.AddComponent<RectTransform>();
   trt.anchorMin=Vector2.zero; trt.anchorMax=Vector2.one;
   trt.offsetMin=trt.offsetMax=Vector2.zero;
   tint=tintGo.AddComponent<Image>(); tint.color=FilterTints[0]; tint.raycastTarget=false;
   tintGo.SetActive(false);
   BuildFrame212();
   bar=new GameObject("PhotoBar"); bar.transform.SetParent(root,false);
   var brt=bar.AddComponent<RectTransform>(); brt.anchorMin=brt.anchorMax=new Vector2(.5f,0);
   brt.anchoredPosition=new Vector2(0,64); brt.sizeDelta=new Vector2(1060,104); // p212 frame+grid btns
   var barImg=bar.AddComponent<Image>(); barImg.sprite=Bootstrap.RoundedSprite; barImg.type=Image.Type.Sliced; barImg.color=Bootstrap.BrandNavy; Bootstrap.PanelOutline(bar); Bootstrap.AccentStrip(bar.transform,6f); // p218
   var shoot=Bootstrap.Btn(bar.transform,"📸 صوّر",new Vector2(.5f,.5f),new Vector2(375,0),
     new Vector2(230,76),new Color(.15f,.65f,.3f));
   shoot.onClick.AddListener(Capture);
   filterLabel=Bootstrap.Txt(bar.transform,"",26,new Vector2(.5f,.5f),new Vector2(130,0),Color.white);
   var filter=Bootstrap.Btn(bar.transform,"",new Vector2(.5f,.5f),new Vector2(130,0),
     new Vector2(200,76),new Color(.35f,.3f,.55f));
   // label sits on top of its button (created before it would be underneath)
   filterLabel.raycastTarget=false; filterLabel.transform.SetAsLastSibling();
   filter.onClick.AddListener(()=>{ Click(); CycleFilter(); });
   frameLabel=Bootstrap.Txt(bar.transform,"",24,new Vector2(.5f,.5f),new Vector2(-85,0),Color.white);
   var frameBtn=Bootstrap.Btn(bar.transform,"",new Vector2(.5f,.5f),new Vector2(-85,0),
     new Vector2(200,76),new Color(.55f,.38f,.12f));
   frameLabel.raycastTarget=false; frameLabel.transform.SetAsLastSibling();
   frameBtn.onClick.AddListener(()=>{ Click(); CycleFrame(); });
   var gridBtn=Bootstrap.Btn(bar.transform,"▦",new Vector2(.5f,.5f),new Vector2(-235,0),
     new Vector2(84,76),new Color(.25f,.3f,.45f));
   gridBtn.onClick.AddListener(()=>{ Click(); GridOn=!GridOn; RefreshFrame(); });
   var zoomIn=Bootstrap.Btn(bar.transform,"+",new Vector2(.5f,.5f),new Vector2(-325,0),
     new Vector2(84,76),new Color(.25f,.3f,.45f));
   zoomIn.onClick.AddListener(()=>dist=Mathf.Clamp(dist-1.2f,2.6f,16f));
   var zoomOut=Bootstrap.Btn(bar.transform,"−",new Vector2(.5f,.5f),new Vector2(-415,0),
     new Vector2(84,76),new Color(.25f,.3f,.45f));
   zoomOut.onClick.AddListener(()=>dist=Mathf.Clamp(dist+1.2f,2.6f,16f));
   var exit=Bootstrap.Btn(bar.transform,"✕",new Vector2(.5f,.5f),new Vector2(-492,0),
     new Vector2(64,76),new Color(.6f,.2f,.2f));
   exit.onClick.AddListener(()=>{ Click(); Toggle(); });
   hintLabel=Bootstrap.Txt(root,"اسحب عشان تلف حوالين نفسك 📷",26,new Vector2(.5f,1),
     new Vector2(0,-48),Color.white);
   hintLabel.raycastTarget=false; hintLabel.gameObject.SetActive(false);
   bar.SetActive(false); RefreshFilter(); RefreshFrame();
  }
  // p212: frame = 4 border strips + caption, grid = thirds lines.
  void BuildFrame212(){
   frameGo=new GameObject("PhotoFrame"); frameGo.transform.SetParent(root,false);
   var frt=frameGo.AddComponent<RectTransform>();
   frt.anchorMin=Vector2.zero; frt.anchorMax=Vector2.one;
   frt.offsetMin=frt.offsetMax=Vector2.zero;
   for(int i=0;i<4;i++){
    var e=new GameObject("FrameEdge"+i); e.transform.SetParent(frameGo.transform,false);
    e.AddComponent<RectTransform>();
    frameEdges[i]=e.AddComponent<Image>(); frameEdges[i].raycastTarget=false; }
   frameCaption=Bootstrap.Txt(frameGo.transform,"وصّلها 📸",30,
     new Vector2(.5f,0),new Vector2(0,44),new Color(.15f,.15f,.2f));
   frameCaption.raycastTarget=false;
   gridGo=new GameObject("PhotoGrid"); gridGo.transform.SetParent(root,false);
   var grt=gridGo.AddComponent<RectTransform>();
   grt.anchorMin=Vector2.zero; grt.anchorMax=Vector2.one;
   grt.offsetMin=grt.offsetMax=Vector2.zero;
   for(int i=0;i<4;i++){
    var l=new GameObject("GridLine"+i); l.transform.SetParent(gridGo.transform,false);
    var lrt=l.AddComponent<RectTransform>();
    bool vert=i<2; float f=i%2==0?1f/3f:2f/3f;
    lrt.anchorMin=vert?new Vector2(f,0):new Vector2(0,f);
    lrt.anchorMax=vert?new Vector2(f,1):new Vector2(1,f);
    lrt.offsetMin=vert?new Vector2(-1,0):new Vector2(0,-1);
    lrt.offsetMax=vert?new Vector2(1,0):new Vector2(0,1);
    var li=l.AddComponent<Image>(); li.color=new Color(1,1,1,.35f);
    li.raycastTarget=false; }
   frameGo.SetActive(false); gridGo.SetActive(false);
  }
  void Edge212(int i,Vector2 aMin,Vector2 aMax,Vector2 oMin,Vector2 oMax,Color c){
   var rt=frameEdges[i].rectTransform;
   rt.anchorMin=aMin; rt.anchorMax=aMax; rt.offsetMin=oMin; rt.offsetMax=oMax;
   frameEdges[i].color=c; frameEdges[i].gameObject.SetActive(c.a>0f); }
  void RefreshFrame(){
   if(frameLabel) frameLabel.text=ArabicShaper.Shape("🖼 "+FrameNames[CurrentFrame]);
   if(!frameGo) return;
   frameGo.SetActive(PanelActive&&CurrentFrame>0);
   if(gridGo) gridGo.SetActive(PanelActive&&GridOn);
   var clear=new Color(0,0,0,0);
   if(CurrentFrame==1){ var w=new Color(.97f,.96f,.93f,1f); // polaroid
    Edge212(0,new Vector2(0,1),Vector2.one,new Vector2(0,-26),Vector2.zero,w);
    Edge212(1,Vector2.zero,new Vector2(1,0),Vector2.zero,new Vector2(0,96),w);
    Edge212(2,Vector2.zero,new Vector2(0,1),Vector2.zero,new Vector2(26,0),w);
    Edge212(3,new Vector2(1,0),Vector2.one,new Vector2(-26,0),Vector2.zero,w);
    if(frameCaption) frameCaption.gameObject.SetActive(true);
   } else if(CurrentFrame==2){ var k=new Color(0,0,0,.96f); // film
    Edge212(0,new Vector2(0,1),Vector2.one,new Vector2(0,-72),Vector2.zero,k);
    Edge212(1,Vector2.zero,new Vector2(1,0),Vector2.zero,new Vector2(0,72),k);
    Edge212(2,Vector2.zero,new Vector2(0,1),Vector2.zero,Vector2.zero,clear);
    Edge212(3,new Vector2(1,0),Vector2.one,Vector2.zero,Vector2.zero,clear);
    if(frameCaption) frameCaption.gameObject.SetActive(false);
   } else if(CurrentFrame==3){ var g=new Color(.85f,.62f,.18f,1f); // gold
    Edge212(0,new Vector2(0,1),Vector2.one,new Vector2(0,-10),Vector2.zero,g);
    Edge212(1,Vector2.zero,new Vector2(1,0),Vector2.zero,new Vector2(0,10),g);
    Edge212(2,Vector2.zero,new Vector2(0,1),Vector2.zero,new Vector2(10,0),g);
    Edge212(3,new Vector2(1,0),Vector2.one,new Vector2(-10,0),Vector2.zero,g);
    if(frameCaption) frameCaption.gameObject.SetActive(false);
   }
  }
  public void CycleFrame(){
   CurrentFrame=(CurrentFrame+1)%FrameNames.Length; RefreshFrame(); }
  public void SetFrame(int index){
   CurrentFrame=((index%FrameNames.Length)+FrameNames.Length)%FrameNames.Length;
   RefreshFrame(); }
  static void Click(){ if(AudioManager.I) AudioManager.I.Click(); }
  void RefreshFilter(){
   if(tint) tint.color=FilterTints[CurrentFilter];
   if(filterLabel) filterLabel.text=ArabicShaper.Shape("🎨 "+FilterNames[CurrentFilter]);
  }
  public void CycleFilter(){
   CurrentFilter=(CurrentFilter+1)%FilterNames.Length; RefreshFilter(); }
  public void SetFilter(int index){
   CurrentFilter=((index%FilterNames.Length)+FilterNames.Length)%FilterNames.Length;
   RefreshFilter(); }

  public void Toggle(){ if(PanelActive) Close(); else Open(); }
  public void Open(){
   if(PanelActive||root==null||bar==null) return;
   PanelActive=true; dragging=false; lastPinch=0f;
   if(player) yaw=player.eulerAngles.y+180f; // start facing the player's front
   pitch=16f; dist=7.5f;
   hidden.Clear(); hiddenWasActive.Clear();
   foreach(Transform child in root){
    if(child.gameObject==bar||child.gameObject==tintGo||
       child.gameObject==frameGo||child.gameObject==gridGo||
       (hintLabel&&child.gameObject==hintLabel.gameObject)) continue;
    hidden.Add(child.gameObject); hiddenWasActive.Add(child.gameObject.activeSelf);
    child.gameObject.SetActive(false);
   }
   tintGo.SetActive(true); bar.SetActive(true); bar.transform.SetAsLastSibling();
   RefreshFrame(); // p212 frame+grid on
   if(hintLabel){ hintLabel.gameObject.SetActive(true);
    hintLabel.transform.SetAsLastSibling(); }
  }
  public void Close(){
   if(!PanelActive) return; PanelActive=false; dragging=false;
   RestoreCanvas();
   if(bar) bar.SetActive(false);
   if(tintGo) tintGo.SetActive(false);
   if(frameGo) frameGo.SetActive(false);
   if(gridGo) gridGo.SetActive(false);
   if(hintLabel) hintLabel.gameObject.SetActive(false);
  }
  void RestoreCanvas(){
   for(int i=0;i<hidden.Count;i++) if(hidden[i]) hidden[i].SetActive(hiddenWasActive[i]);
   hidden.Clear(); hiddenWasActive.Clear();
  }

  void LateUpdate(){
   if(!PanelActive||!player||!cam) return;
   ReadOrbitInput();
   Vector3 pivot=player.position+Vector3.up*1.35f;
   Quaternion rot=Quaternion.Euler(pitch,yaw,0f);
   Vector3 pos=pivot+rot*new Vector3(0,0,-dist);
   pos.y=Mathf.Max(pos.y,0.35f); // never under the street
   cam.transform.position=pos;
   cam.transform.LookAt(pivot);
  }
  // Drag anywhere not on the bar; scroll/pinch zoom. No per-frame allocations.
  void ReadOrbitInput(){
   var touch=Touchscreen.current;
   if(touch!=null&&touch.touches.Count>=2&&
      touch.touches[0].press.isPressed&&touch.touches[1].press.isPressed){
    float pinch=Vector2.Distance(touch.touches[0].position.ReadValue(),
                                 touch.touches[1].position.ReadValue());
    if(lastPinch>0f) dist=Mathf.Clamp(dist-(pinch-lastPinch)*0.02f,2.6f,16f);
    lastPinch=pinch; dragging=false; return;
   }
   lastPinch=0f;
   bool pressed=false; Vector2 pointer=Vector2.zero;
   var mouse=Mouse.current;
   if(mouse!=null){
    pressed=mouse.leftButton.isPressed||mouse.rightButton.isPressed;
    pointer=mouse.position.ReadValue();
    float scroll=mouse.scroll.ReadValue().y;
    if(scroll!=0f) dist=Mathf.Clamp(dist-Mathf.Sign(scroll)*0.9f,2.6f,16f);
   }
   if(touch!=null&&touch.primaryTouch.press.isPressed){
    pressed=true; pointer=touch.primaryTouch.position.ReadValue(); }
   if(!pressed){ dragging=false; return; }
   if(pointer.y<130f){ dragging=false; return; } // photo bar strip: buttons own it
   if(dragging){
    Vector2 d=pointer-lastPointer;
    yaw+=d.x*0.28f; pitch=Mathf.Clamp(pitch-d.y*0.22f,-8f,62f);
   }
   dragging=true; lastPointer=pointer;
  }

  public void Capture(){
   if(capturing) return;
   if(!PanelActive){ if(Toast.I) Toast.I.Show("افتح وضع التصوير الأول 📷"); return; }
   StartCoroutine(CaptureRoutine());
  }
  IEnumerator CaptureRoutine(){
   capturing=true;
   if(bar) bar.SetActive(false);
   if(gridGo) gridGo.SetActive(false); // grid guides, frame+filter bake in
   if(hintLabel) hintLabel.gameObject.SetActive(false);
   if(Toast.I&&Toast.I.label) Toast.I.label.gameObject.SetActive(false); // no UI in shot
   yield return new WaitForEndOfFrame(); // tint stays: the filter is in the shot
   Texture2D shot=null;
   try{
    var rt=new RenderTexture(Screen.width,Screen.height,24); var prev=cam.targetTexture;
    cam.targetTexture=rt; cam.Render(); RenderTexture.active=rt;
    shot=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
    shot.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0); shot.Apply();
    cam.targetTexture=prev; RenderTexture.active=null; Destroy(rt);
    string dir=Path.Combine(Application.persistentDataPath,"Screenshots");
    Directory.CreateDirectory(dir);
    string file="ojol-"+System.DateTime.Now.ToString("yyyyMMdd-HHmmss")+".png";
    LastCapturePath=Path.Combine(dir,file);
    File.WriteAllBytes(LastCapturePath,shot.EncodeToPNG());
    Debug.Log("PhotoMode saved "+LastCapturePath);
    if(Toast.I) Toast.I.Show("اتصورت! 📸 اتحفظت في الصور");
    Click();
   }catch(System.Exception e){
    Debug.LogWarning("PhotoMode capture failed: "+e.Message);
    if(Toast.I) Toast.I.Show("الصورة ماتحفظتش 😅 جرّب تاني");
   }finally{
    if(shot) Destroy(shot);
    if(PanelActive){ if(bar) bar.SetActive(true);
     if(hintLabel) hintLabel.gameObject.SetActive(true); RefreshFrame(); }
    capturing=false;
   }
  }
 }
}
