using System.Collections.Generic; using System.IO;
using UnityEngine; using UnityEngine.UI;
using OjolEgypt.City; using OjolEgypt.Core; using OjolEgypt.Player; using OjolEgypt.UI;
namespace OjolEgypt.Systems {
 // p282 HUGE LEAP 88: TRAILER MODE «الترايلر» + CREDITS «صنّاع اللعبة».
 // Trailer: a cinematic auto tour over all 16 districts — letterbox
 // bars, a title card per district (name + tagline + counter +
 // progress), slow orbit/dolly camera around each hero landmark,
 // fade between stops, pause/next/exit, and an automatic screenshot
 // sequence (one clean frame per district saved to
 // persistentDataPath/Trailer282) so a store trailer strip can be
 // cut from real gameplay. Ends on a logo end-card with replay /
 // credits / exit. Player is parked and the camera rig yields while
 // it runs (PlayerController checks TrailerMode.Active, like photo).
 // Credits: scrolling honour roll (Seif, Muse, Unity, CC0 model
 // packs, OFL fonts, AI UI art) with the clean logo, no white edges.
 [DefaultExecutionOrder(958)]
 public class TrailerMode : MonoBehaviour {
  public static TrailerMode I;
  public PlayerController player;
  public const int StopCount=16;
  public const float StopSeconds=6f;
  // orbit radius / height / look height per district (landmark scale)
  static readonly float[] Radius={56,56,56,62,72,116,72,84,74,92,60,70,58,78,62,66};
  static readonly float[] Height={23,25,20,24,24,37,27,27,27,31,19,27,13,29,20,22};
  static readonly float[] LookY={6,5,5,8,10,12,8,10,10,10,5,8,3,9,5,6};
  // camera centre per stop: district arrival for the dense core
  // (landmark orbit clipped through buildings), hero landmark for
  // the expansion districts. Reviewed on the 16-frame contact sheet.
  static readonly Vector3[] Centre={
   new Vector3(-74,0,-74),new Vector3(39,0,-117),new Vector3(-74,0,230),
   new Vector3(152,0,152),new Vector3(458,0,-117),new Vector3(-470,0,-196),
   new Vector3(195,0,-392),new Vector3(326,0,512),new Vector3(-384,0,488),
   new Vector3(-548,0,-424),new Vector3(398,0,-404),new Vector3(398,0,486),
   new Vector3(585,0,258),new Vector3(-522,0,96),new Vector3(-150,0,-478),
   new Vector3(-195,0,548)};
  public bool Active{get;private set;}
  public bool Paused{get;private set;}
  public int StopIndex{get;private set;}=-1;
  public int Captured{get;private set;}
  public bool EndCard{get;private set;}
  public string CaptureDir=>Path.Combine(Application.persistentDataPath,"Trailer282");
  GameObject root,controls,endCardGo;
  Image fade,progressFill;
  Text titleText,tagText,countText,pauseLabel;
  Camera cam; Vector3 savedPos; Quaternion savedRot; float savedFov;
  Vector3 savedPlayerPos,savedBikePos; Quaternion savedPlayerRot,savedBikeRot;
  bool menuWasOpen;
  float t; bool shotDone,controlsHiddenForShot;
  static readonly Color Navy=new Color(.05f,.09f,.19f,.94f),
   Orange=new Color(.96f,.45f,.08f), Cream=new Color(.97f,.93f,.83f),
   Muted=new Color(.78f,.84f,.94f), Red=new Color(.72f,.22f,.18f),
   Green=new Color(.14f,.55f,.34f), Black=new Color(0f,0f,0f,1f);
  void Awake(){ I=this; }
  void OnDestroy(){ if(I==this)I=null; }
  Transform CanvasRoot(){
   foreach(var cv in FindObjectsByType<Canvas>(
       FindObjectsInactive.Include,FindObjectsSortMode.None))
     if(cv.name=="Canvas")return cv.transform;
   return null; }
  static GameObject Box(Transform p,string name,Vector2 aMin,Vector2 aMax,
      Vector2 pos,Vector2 size,Color col,bool rounded=false){
   var go=new GameObject(name); go.transform.SetParent(p,false);
   var rt=go.AddComponent<RectTransform>();
   rt.anchorMin=aMin; rt.anchorMax=aMax; rt.pivot=new Vector2(.5f,.5f);
   rt.anchoredPosition=pos; rt.sizeDelta=size;
   var img=go.AddComponent<Image>(); img.color=col; img.raycastTarget=false;
   if(rounded){ img.sprite=Bootstrap.RoundedSprite; img.type=Image.Type.Sliced; }
   return go; }
  Button MkBtn(Transform p,string label,Vector2 pos,Vector2 size,Color col,
      System.Action act,string name,Vector2? anchor=null){
   var b=Bootstrap.Btn(p,label,anchor??new Vector2(.5f,0f),pos,size,col);
   b.name=name;
   var lbl=b.GetComponentInChildren<Text>();
   if(lbl){ Bootstrap.SetLabelSize(lbl,20);
     lbl.rectTransform.sizeDelta=new Vector2(size.x-10f,size.y); }
   b.onClick.AddListener(()=>act()); return b; }
  void BuildUI(){
   var rootC=CanvasRoot(); if(!rootC||root)return;
   root=new GameObject("TrailerRoot282");
   root.transform.SetParent(rootC,false);
   var rt=root.AddComponent<RectTransform>();
   rt.anchorMin=Vector2.zero; rt.anchorMax=Vector2.one;
   rt.offsetMin=rt.offsetMax=Vector2.zero;
   Bootstrap.PanelCanvas(root,65);
   if(!root.GetComponent<ModalIsolation238>())
     root.AddComponent<ModalIsolation238>();
   // letterbox bars (cinema frame)
   Box(root.transform,"TrailerBarTop282",new Vector2(0f,1f),new Vector2(1f,1f),
     new Vector2(0f,-38f),new Vector2(0f,76f),Black);
   Box(root.transform,"TrailerBarBottom282",new Vector2(0f,0f),new Vector2(1f,0f),
     new Vector2(0f,38f),new Vector2(0f,76f),Black);
   // district title card, bottom-start above the lower bar
   var card=Box(root.transform,"TrailerCard282",new Vector2(1f,0f),new Vector2(1f,0f),
     new Vector2(-316f,150f),new Vector2(600f,128f),Navy,true);
   Bootstrap.PanelOutline(card);
   var strip=Box(card.transform,"TrailerStrip282",new Vector2(.5f,1f),new Vector2(.5f,1f),
     new Vector2(0f,-5f),new Vector2(576f,7f),Orange,true);
   titleText=Bootstrap.Txt(card.transform,"",40,new Vector2(.5f,.5f),
     new Vector2(0f,26f),Cream);
   titleText.name="TrailerTitle282"; titleText.font=Bootstrap.DisplayFont;
   titleText.rectTransform.sizeDelta=new Vector2(576f,56f);
   titleText.raycastTarget=false;
   tagText=Bootstrap.Txt(card.transform,"",21,new Vector2(.5f,.5f),
     new Vector2(0f,-26f),Muted);
   tagText.name="TrailerTag282";
   tagText.rectTransform.sizeDelta=new Vector2(576f,40f);
   tagText.raycastTarget=false;
   countText=Bootstrap.Txt(root.transform,"",22,new Vector2(0f,1f),
     new Vector2(120f,-38f),Cream);
   countText.name="TrailerCount282";
   countText.rectTransform.sizeDelta=new Vector2(220f,40f);
   countText.raycastTarget=false;
   var logo=new GameObject("TrailerLogo282");
   logo.transform.SetParent(root.transform,false);
   var lrt=logo.AddComponent<RectTransform>();
   lrt.anchorMin=lrt.anchorMax=new Vector2(.5f,1f);
   lrt.anchoredPosition=new Vector2(0f,-38f);
   lrt.sizeDelta=new Vector2(64f,64f);
   var limg=logo.AddComponent<Image>();
   limg.sprite=Bootstrap.Art("wasselha-logo"); limg.raycastTarget=false;
   // progress bar along the top bar's lower edge
   var pbg=Box(root.transform,"TrailerProgBg282",new Vector2(0f,1f),new Vector2(1f,1f),
     new Vector2(0f,-80f),new Vector2(0f,6f),new Color(1f,1f,1f,.18f));
   var pfg=Box(root.transform,"TrailerProg282",new Vector2(0f,1f),new Vector2(0f,1f),
     Vector2.zero,new Vector2(0f,6f),Orange);
   var prt=pfg.GetComponent<RectTransform>();
   prt.pivot=new Vector2(0f,.5f); prt.anchoredPosition=new Vector2(0f,-80f);
   progressFill=pfg.GetComponent<Image>();
   // controls row, bottom-end inside the lower bar
   controls=new GameObject("TrailerControls282");
   controls.transform.SetParent(root.transform,false);
   var crt=controls.AddComponent<RectTransform>();
   crt.anchorMin=crt.anchorMax=new Vector2(0f,0f);
   crt.pivot=new Vector2(0f,.5f);
   crt.anchoredPosition=new Vector2(16f,38f);
   crt.sizeDelta=new Vector2(620f,64f);
   pauseLabel=MkBtn(controls.transform,"⏸ إيقاف",new Vector2(86f,0f),
     new Vector2(164f,54f),Bootstrap.BrandNavySoft,TogglePause,
     "TrailerPause282",new Vector2(0f,.5f)).GetComponentInChildren<Text>();
   MkBtn(controls.transform,"التالي ⏭",new Vector2(262f,0f),
     new Vector2(164f,54f),Orange,Next,"TrailerNext282",new Vector2(0f,.5f));
   MkBtn(controls.transform,"📸 صوّر",new Vector2(438f,0f),
     new Vector2(164f,54f),Green,()=>CaptureNow(),"TrailerShot282",new Vector2(0f,.5f));
   MkBtn(root.transform,"اخرج ✕",new Vector2(-96f,38f),
     new Vector2(164f,54f),Red,Stop,"TrailerExit282",new Vector2(1f,0f));
   // fade veil above everything in the trailer root
   var fadeGo=Box(root.transform,"TrailerFade282",Vector2.zero,Vector2.one,
     Vector2.zero,Vector2.zero,new Color(0f,0f,0f,0f));
   fade=fadeGo.GetComponent<Image>();
   BuildEndCard();
   root.SetActive(false); }
  void BuildEndCard(){
   endCardGo=Box(root.transform,"TrailerEnd282",Vector2.zero,Vector2.one,
     Vector2.zero,Vector2.zero,new Color(.03f,.05f,.11f,.96f));
   var logo=new GameObject("TrailerEndLogo282");
   logo.transform.SetParent(endCardGo.transform,false);
   var lrt=logo.AddComponent<RectTransform>();
   lrt.anchorMin=lrt.anchorMax=new Vector2(.5f,.5f);
   lrt.anchoredPosition=new Vector2(0f,190f);
   lrt.sizeDelta=new Vector2(190f,190f);
   var limg=logo.AddComponent<Image>();
   limg.sprite=Bootstrap.Art("wasselha-logo"); limg.raycastTarget=false;
   var title=Bootstrap.Txt(endCardGo.transform,"وصّلها: دليفري مصر",58,
     new Vector2(.5f,.5f),new Vector2(0f,52f),Cream);
   title.name="TrailerEndTitle282"; title.font=Bootstrap.DisplayFont;
   title.rectTransform.sizeDelta=new Vector2(900f,84f);
   title.raycastTarget=false;
   var sub=Bootstrap.Txt(endCardGo.transform,
     "١٦ منطقة • جواز مصر • طلب ورا طلب يا كابتن",27,
     new Vector2(.5f,.5f),new Vector2(0f,-14f),
     new Color(1f,.62f,.22f));
   sub.name="TrailerEndSub282";
   sub.rectTransform.sizeDelta=new Vector2(900f,44f);
   sub.raycastTarget=false;
   MkBtn(endCardGo.transform,"↻ شغّل تاني",new Vector2(240f,-120f),
     new Vector2(230f,62f),Orange,()=>StartTrailer(),"TrailerReplay282",new Vector2(.5f,.5f));
   MkBtn(endCardGo.transform,"🎬 صنّاع اللعبة",new Vector2(0f,-120f),
     new Vector2(230f,62f),Bootstrap.BrandNavySoft,
     ()=>{ Stop(); if(CreditsPanel.I)CreditsPanel.I.Open(); },
     "TrailerCredits282",new Vector2(.5f,.5f));
   MkBtn(endCardGo.transform,"اخرج ✕",new Vector2(-240f,-120f),
     new Vector2(230f,62f),Red,Stop,"TrailerEndExit282",new Vector2(.5f,.5f));
   endCardGo.SetActive(false); }
  public void StartTrailer(){
   if(!root)BuildUI(); if(!root)return;
   cam=Camera.main; if(!cam)return;
   if(!Active){ savedPos=cam.transform.position;
     savedRot=cam.transform.rotation; savedFov=cam.fieldOfView;
     // p282: the tour teleports the parked player to each stop so
     // chunk culling loads that district; restore everything on exit.
     if(player){ savedPlayerPos=player.transform.position;
       savedPlayerRot=player.transform.rotation;
       if(player.bike){ savedBikePos=player.bike.transform.position;
         savedBikeRot=player.bike.transform.rotation; } }
     menuWasOpen=MainMenu.I&&MainMenu.I.IsMenuOpen;
     if(menuWasOpen)MainMenu.I.HideMenuOnly(); }
   Active=true; Paused=false; EndCard=false; Captured=0;
   root.SetActive(true); root.transform.SetAsLastSibling();
   if(endCardGo)endCardGo.SetActive(false);
   if(controls)controls.SetActive(true);
   GoStop(0);
   if(UI.Toast.I)UI.Toast.I.Show("🎬 الترايلر بدأ — جولة سينمائية في ١٦ منطقة"); }
  public void Stop(){
   if(!Active)return;
   Active=false; EndCard=false; StopIndex=-1;
   if(root)root.SetActive(false);
   if(cam){ cam.transform.position=savedPos;
     cam.transform.rotation=savedRot; cam.fieldOfView=savedFov; }
   if(player){ Teleport(player.transform,savedPlayerPos,savedPlayerRot);
     if(player.bike)Teleport(player.bike.transform,savedBikePos,savedBikeRot); }
   if(menuWasOpen&&MainMenu.I)MainMenu.I.ShowMenu();
   menuWasOpen=false; }
  static void Teleport(Transform tr,Vector3 pos,Quaternion rot){
   tr.position=pos; tr.rotation=rot;
   var rb=tr.GetComponent<Rigidbody>();
   if(rb){ rb.position=pos; rb.rotation=rot;
     rb.linearVelocity=Vector3.zero; rb.angularVelocity=Vector3.zero; } }
  public void TogglePause(){ Paused=!Paused; RefreshLabels(); }
  public void Next(){ if(EndCard)return;
   if(StopIndex+1>=StopCount)ShowEnd(); else GoStop(StopIndex+1); }
  void ShowEnd(){ EndCard=true; StopIndex=StopCount;
   if(endCardGo){ endCardGo.SetActive(true);
     endCardGo.transform.SetAsLastSibling(); }
   if(controls)controls.SetActive(false);
   if(fade)fade.color=new Color(0f,0f,0f,0f);
   RefreshLabels(); }
  void GoStop(int i){
   StopIndex=Mathf.Clamp(i,0,StopCount-1); t=0f; shotDone=false;
   if(player){ var c=Centre[StopIndex];
     var dest=c+new Vector3(16f,0.9f,16f);
     Teleport(player.transform,dest,Quaternion.identity);
     if(player.bike)Teleport(player.bike.transform,
       dest+new Vector3(2.5f,0f,0f),Quaternion.identity);
     var cc=FindFirstObjectByType<ChunkCuller>();
     if(cc)cc.ForceRefresh(); }
   ForceDistrictsVisible();
   RefreshLabels(); PoseCamera(0f); }
  // p282: expansion districts hide until the player is near
  // (0.25s vis check); the tour arrives by teleport, so force the
  // hero geometry on for the stop instead of fading into empty sand.
  void ForceDistrictsVisible(){
   // only the current stop's district: forcing all 13 at once blew
   // the renderer budget (6400 in the p282 test run).
   if(PortDistrict.I)PortDistrict.I.SetVisible(StopIndex==4);
   if(PyramidsDistrict.I)PyramidsDistrict.I.SetVisible(StopIndex==5);
   if(MuseumDistrict.I)MuseumDistrict.I.SetVisible(StopIndex==6);
   if(AirportDistrict.I)AirportDistrict.I.SetVisible(StopIndex==7);
   if(Alexandria.I)Alexandria.I.SetVisible(StopIndex==8);
   if(Luxor.I)Luxor.I.SetVisible(StopIndex==9);
   if(Aswan.I)Aswan.I.SetVisible(StopIndex==10);
   if(Siwa.I)Siwa.I.SetVisible(StopIndex==11);
   if(Dahab.I)Dahab.I.SetVisible(StopIndex==12);
   if(SaintCatherine.I)SaintCatherine.I.SetVisible(StopIndex==13);
   if(Fayoum.I)Fayoum.I.SetVisible(StopIndex==14);
   if(WhiteDesert.I)WhiteDesert.I.SetVisible(StopIndex==15);
   if(RedSeaResort.I)RedSeaResort.I.SetVisible(false); }
  void RefreshLabels(){
   if(titleText)titleText.text=ArabicShaper.Shape(
     StopIndex>=0&&StopIndex<StopCount?Districts.Names[StopIndex]:"وصّلها");
   if(tagText)tagText.text=ArabicShaper.Shape(
     StopIndex>=0&&StopIndex<StopCount?Districts.Taglines[StopIndex]:"");
   if(countText)countText.text=ArabicShaper.Shape(
     $"🎬 {Mathf.Min(StopIndex+1,StopCount)} / {StopCount}");
   if(pauseLabel)pauseLabel.text=ArabicShaper.Shape(
     Paused?"▶ كمّل":"⏸ إيقاف"); }
  // Deterministic camera pose for stop progress u in [0,1]:
  // slow 55-degree orbit + gentle dolly-in around the landmark.
  public void PoseCamera(float u){
   if(!cam)cam=Camera.main; if(!cam||StopIndex<0||StopIndex>=StopCount)return;
   var centre=Centre[StopIndex];
   float ang=(StopIndex*137.5f+u*55f)*Mathf.Deg2Rad;
   float r=Radius[StopIndex]*(1f-0.16f*u);
   var pos=centre+new Vector3(Mathf.Sin(ang)*r,Height[StopIndex]*(1f-0.12f*u),
     Mathf.Cos(ang)*r);
   cam.transform.position=pos;
   cam.transform.LookAt(centre+Vector3.up*LookY[StopIndex]);
   cam.fieldOfView=52f; }
  // One clean frame for the sequence. In game: end-of-frame capture
  // with the control row hidden (title card stays, like a trailer).
  public string CaptureNow(){
   Directory.CreateDirectory(CaptureDir);
   string path=Path.Combine(CaptureDir,
     $"trailer-{Mathf.Clamp(StopIndex,0,15)+1:00}.png");
   if(controls){ controls.SetActive(false); controlsHiddenForShot=true; }
   StartCoroutine(CaptureRoutine(path));
   Captured++; return path; }
  System.Collections.IEnumerator CaptureRoutine(string path){
   yield return new WaitForEndOfFrame();
   try{ int w=Mathf.Max(2,Screen.width),h=Mathf.Max(2,Screen.height);
    var shot=new Texture2D(w,h,TextureFormat.RGB24,false);
    shot.ReadPixels(new Rect(0,0,w,h),0,0); shot.Apply();
    File.WriteAllBytes(path,shot.EncodeToPNG()); Destroy(shot);
   }catch(System.Exception e){
    Debug.LogWarning("Trailer capture failed: "+e.Message); }
   controlsHiddenForShot=false;
   if(controls&&Active&&!EndCard)controls.SetActive(true); }
  // Synchronous RT frame (tests / store sequence): camera only.
  public string CaptureSync(string dir,int w=1280,int h=720){
   if(!cam)cam=Camera.main; if(!cam)return null;
   Directory.CreateDirectory(dir);
   var cc2=FindFirstObjectByType<ChunkCuller>();
   if(cc2)cc2.ForceRefresh();
   ForceDistrictsVisible();
   string path=Path.Combine(dir,
     $"trailer-{Mathf.Clamp(StopIndex,0,15)+1:00}.png");
   var rt=new RenderTexture(w,h,24);
   var prev=cam.targetTexture; float prevAspect=cam.aspect;
   cam.aspect=(float)w/h; cam.targetTexture=rt; cam.Render();
   var prevActive=RenderTexture.active; RenderTexture.active=rt;
   var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
   tex.ReadPixels(new Rect(0,0,w,h),0,0); tex.Apply();
   File.WriteAllBytes(path,tex.EncodeToPNG());
   RenderTexture.active=prevActive; cam.targetTexture=prev;
   cam.aspect=prevAspect; Destroy(rt); Destroy(tex);
   Captured++; return path; }
  public void DebugTick(float dt){ Tick(dt); }
  void Update(){ Tick(Time.deltaTime); }
  void Tick(float dt){
   if(!Active||Paused||EndCard)return;
   t+=dt;
   float u=Mathf.Clamp01(t/StopSeconds);
   PoseCamera(u);
   if(fade){ float a=t<0.6f?1f-t/0.6f
       :t>StopSeconds-0.6f?(t-(StopSeconds-0.6f))/0.6f:0f;
     fade.color=new Color(0f,0f,0f,Mathf.Clamp01(a)); }
   if(progressFill){ float w=HUD.CanvasSize(root.transform).x;
     progressFill.rectTransform.sizeDelta=new Vector2(
       w*(StopIndex+u)/StopCount,6f); }
   if(!shotDone&&t>=StopSeconds*0.5f){ shotDone=true; CaptureNow(); }
   if(t>=StopSeconds)Next(); }
 }

 // p282 credits: scrolling honour roll over the brand navy panel.
 [DefaultExecutionOrder(959)]
 public class CreditsPanel : MonoBehaviour {
  public static CreditsPanel I;
  public bool PanelOpen=>panel&&panel.activeSelf;
  public float ScrollY{get;private set;}
  GameObject panel; RectTransform scrollRt;
  static readonly string[] Lines={
   "فكرة وإخراج وقيادة المشروع","سيف",
   "تطوير وبرمجة وتصميم وبناء العالم","Muse — مساعد ذكاء اصطناعي",
   "المحرك","Unity 6000.3 LTS",
   "موديلات العربيات والشخصيات (CC0)","Quaternius",
   "موديلات الموتوسيكل والميكروباص والتوكتوك (CC0)","Mint",
   "مباني المدينة والمحلات (CC0)","Kenney City Kit • KayKit",
   "الخطوط العربية (SIL OFL)","Noto Kufi Arabic • Noto Sans Arabic",
   "صور واجهات مولّدة بالذكاء الاصطناعي","شعار وبانرات «وصّلها»",
   "أصوات وموسيقى","مولّدة برمجيًا جوه اللعبة",
   "شكر خاص","لكل كابتن دليفري بيجري في شوارع مصر 🛵",
   "وصّلها: دليفري مصر","طلب ورا طلب… لحد ما تبقى أسطورة الحتة"};
  public static int LineCount=>Lines.Length;
  void Awake(){ I=this; }
  void OnDestroy(){ if(I==this)I=null; }
  Transform CanvasRoot(){
   foreach(var cv in FindObjectsByType<Canvas>(
       FindObjectsInactive.Include,FindObjectsSortMode.None))
     if(cv.name=="Canvas")return cv.transform;
   return null; }
  void BuildUI(){
   var rootC=CanvasRoot(); if(!rootC||panel)return;
   panel=new GameObject("CreditsPanel282");
   panel.transform.SetParent(rootC,false);
   var rt=panel.AddComponent<RectTransform>();
   rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
   rt.sizeDelta=new Vector2(880f,680f);
   var img=panel.AddComponent<Image>();
   img.sprite=Bootstrap.RoundedSprite; img.type=Image.Type.Sliced;
   img.color=new Color(.05f,.09f,.19f,.985f);
   Bootstrap.PanelOutline(panel); Bootstrap.AccentStrip(panel.transform,7f);
   Bootstrap.PanelCanvas(panel,56);
   if(!panel.GetComponent<ModalIsolation238>())
     panel.AddComponent<ModalIsolation238>();
   var logo=new GameObject("CreditsLogo282");
   logo.transform.SetParent(panel.transform,false);
   var lrt=logo.AddComponent<RectTransform>();
   lrt.anchorMin=lrt.anchorMax=new Vector2(.5f,.5f);
   lrt.anchoredPosition=new Vector2(368f,282f);
   lrt.sizeDelta=new Vector2(88f,88f);
   var limg=logo.AddComponent<Image>();
   limg.sprite=Bootstrap.Art("wasselha-logo"); limg.raycastTarget=false;
   var title=Bootstrap.Txt(panel.transform,"🎬 صنّاع اللعبة",42,
     new Vector2(.5f,.5f),new Vector2(-70f,282f),Bootstrap.BrandCream);
   title.name="CreditsTitle282"; title.font=Bootstrap.DisplayFont;
   title.rectTransform.sizeDelta=new Vector2(620f,64f);
   title.raycastTarget=false;
   // masked scrolling viewport between title and buttons
   var view=new GameObject("CreditsView282");
   view.transform.SetParent(panel.transform,false);
   var vrt=view.AddComponent<RectTransform>();
   vrt.anchorMin=vrt.anchorMax=new Vector2(.5f,.5f);
   vrt.anchoredPosition=new Vector2(0f,-36f);
   vrt.sizeDelta=new Vector2(820f,520f);
   var vimg=view.AddComponent<Image>();
   vimg.color=new Color(1f,1f,1f,0.04f); vimg.raycastTarget=false;
   view.AddComponent<RectMask2D>();
   var body=new GameObject("CreditsBody282");
   body.transform.SetParent(view.transform,false);
   scrollRt=body.AddComponent<RectTransform>();
   scrollRt.anchorMin=scrollRt.anchorMax=new Vector2(.5f,1f);
   scrollRt.pivot=new Vector2(.5f,1f);
   scrollRt.anchoredPosition=new Vector2(0f,0f);
   scrollRt.sizeDelta=new Vector2(780f,Lines.Length/2*104f+60f);
   for(int i=0;i<Lines.Length;i+=2){ int pair=i/2;
    var role=Bootstrap.Txt(body.transform,Lines[i],21,new Vector2(.5f,1f),
      new Vector2(0f,-(pair*104f+34f)),new Color(.96f,.62f,.26f));
    role.name="CreditsRole282_"+pair;
    role.rectTransform.sizeDelta=new Vector2(760f,36f);
    role.raycastTarget=false;
    var who=Bootstrap.Txt(body.transform,Lines[i+1],30,new Vector2(.5f,1f),
      new Vector2(0f,-(pair*104f+74f)),Bootstrap.BrandCream);
    who.name="CreditsWho282_"+pair;
    who.rectTransform.sizeDelta=new Vector2(760f,44f);
    who.raycastTarget=false; }
   var close=Bootstrap.Btn(panel.transform,"اقفل ✕",new Vector2(.5f,.5f),
     new Vector2(240f,-312f),new Vector2(240f,54f),
     new Color(.72f,.22f,.18f));
   close.name="CreditsClose282";
   Bootstrap.SetLabelSize(close.GetComponentInChildren<Text>(),21);
   close.onClick.AddListener(Close);
   var trailer=Bootstrap.Btn(panel.transform,"🎬 شوف الترايلر",
     new Vector2(.5f,.5f),new Vector2(-240f,-312f),
     new Vector2(240f,54f),Bootstrap.BrandOrange);
   trailer.name="CreditsTrailer282";
   Bootstrap.SetLabelSize(trailer.GetComponentInChildren<Text>(),21);
   trailer.onClick.AddListener(()=>{ Close();
     if(TrailerMode.I)TrailerMode.I.StartTrailer(); });
   panel.SetActive(false); }
  void FitPanel(){ if(!panel)return;
   Vector2 s=HUD.CanvasSize(panel.transform);
   float sc=Mathf.Min(1f,Mathf.Min((s.x-16f)/880f,(s.y-16f)/680f));
   panel.transform.localScale=Vector3.one*Mathf.Max(0.4f,sc); }
  public void Open(){ if(!panel)BuildUI(); if(!panel)return;
   Bootstrap.PanelCanvas(panel,56);
   panel.SetActive(true); panel.transform.SetAsLastSibling();
   ScrollY=0f; ApplyScroll(); FitPanel(); HUD.FitPanel(panel); }
  public void Close(){ if(panel)panel.SetActive(false); }
  void ApplyScroll(){ if(scrollRt)
    scrollRt.anchoredPosition=new Vector2(0f,ScrollY); }
  public void DebugTick(float dt){ Tick(dt); }
  void Update(){ Tick(Time.deltaTime); }
  void Tick(float dt){
   if(!PanelOpen)return;
   float max=Mathf.Max(0f,Lines.Length/2*104f+60f-520f);
   ScrollY+=dt*36f;
   if(ScrollY>max+120f)ScrollY=0f; // loop the honour roll
   ApplyScroll(); }
 }
}
