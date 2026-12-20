using System.Collections.Generic; using UnityEngine; using UnityEngine.UI; using UnityEngine.InputSystem;
using OjolEgypt.Core; using OjolEgypt.UI;
namespace OjolEgypt.Systems {
 // Phase 8B: bike paint + rider outfit/helmet colours. Choices persist in
 // PlayerPrefs (ojol.paint / ojol.outfit; outfit also mirrors SaveSystem.Data
 // .outfit so the old clothes-shop cycle and this panel agree) and are applied
 // at Build() time, so a saved look is on the bike from the first frame.
 // Painting never touches the shared/imported materials: every target renderer
 // gets ONE cloned material (cached per renderer, reused on later changes), so
 // traffic bikes / pedestrians sharing a material are unaffected and repeated
 // swatch taps allocate nothing. Targets are re-scanned on each apply (a user
 // tap, never per-frame) because RiderAnimator may add the on-foot limbs after
 // Build() ran; the clone cache makes re-scans cheap and leak-free.
 // Paint targets are the named bodywork (FuelTank/Fender/DeliveryBox/SidePanel
 // /primitive Body...), never tyres/seat/chrome/engine; if a future model has
 // none of those names we fall back to saturated-coloured renderers.
 // Outfit presets recolour shirt (Torso/UpperArm/foot Body), pants
 // (Pelvis/Thigh/Shin/foot Hips+legs) and helmet (Helmet/foot Cap; stripes get
 // a darker shade, visor/skin/shoes/gloves keep their colours).
 // Panel pauses like SettingsMenu; Esc closes. Free, like the old outfit cycle.
 public class Customization : MonoBehaviour {
  public static Customization I { get; private set; }
  static readonly Color[] Paints={
   new Color(.85f,.15f,.15f), // أحمر (الأساسي)
   new Color(.10f,.35f,.85f), // أزرق
   new Color(.10f,.60f,.28f), // أخضر
   new Color(.95f,.55f,.08f), // برتقالي
   new Color(.95f,.80f,.10f), // أصفر تاكسي
   new Color(.55f,.25f,.75f), // بنفسجي
   new Color(.92f,.92f,.94f), // أبيض
   new Color(.12f,.12f,.16f), // أسود
   new Color(.90f,.40f,.60f), // وردي
   new Color(.10f,.65f,.70f)  // تركوازي
  };
  static readonly string[] PaintNames={"أحمر","أزرق","أخضر","برتقالي","أصفر","بنفسجي","أبيض","أسود","وردي","تركوازي"};
  // shirt / pants / helmet per preset; count matches SaveSystem outfit clamp 0..5
  static readonly Color[,] Outfits={
   { new Color(.95f,.48f,.10f), new Color(.08f,.16f,.34f), new Color(.07f,.14f,.32f) }, // وصّلها برتقالي/كحلي (الأساسي) p73 navy helmet: white read as bald head in chase view
   { new Color(.80f,.20f,.18f), new Color(.20f,.20f,.24f), new Color(.15f,.15f,.18f) }, // أحمر
   { new Color(.18f,.55f,.30f), new Color(.35f,.28f,.20f), new Color(.92f,.92f,.94f) }, // أخضر
   { new Color(.92f,.60f,.12f), new Color(.25f,.35f,.55f), new Color(.85f,.15f,.15f) }, // برتقالي
   { new Color(.45f,.28f,.65f), new Color(.16f,.16f,.22f), new Color(.10f,.65f,.70f) }, // بنفسجي
   { new Color(.90f,.88f,.85f), new Color(.30f,.45f,.35f), new Color(.95f,.55f,.08f) }  // أبيض
  };
  static readonly string[] OutfitNames={"وصّلها","أحمر","أخضر","برتقالي","بنفسجي","أبيض"};
  public int PaintCount=>Paints.Length;
  public int OutfitCount=>OutfitNames.Length;
  public int CurrentPaint { get; private set; }
  public int CurrentOutfit { get; private set; }
  public Color PaintColor(int i)=>Paints[Wrap(i,Paints.Length)];
  public Color OutfitShirt(int i)=>Outfits[Wrap(i,OutfitNames.Length),0];
  public Color OutfitPants(int i)=>Outfits[Wrap(i,OutfitNames.Length),1];
  public Color OutfitHelmet(int i)=>Outfits[Wrap(i,OutfitNames.Length),2];

  Transform bikeVisual, riderModel, footBody;
  GameObject panel; Text paintLabel, outfitLabel;
  readonly List<Image> paintSwatches=new List<Image>();
  readonly List<Image> outfitSwatches=new List<Image>();
  readonly Dictionary<Renderer,Material> clones=new Dictionary<Renderer,Material>();
  readonly Dictionary<Renderer,Color> origColor=new Dictionary<Renderer,Color>();
  public bool PanelActive=>panel!=null&&panel.activeSelf;

  void Awake(){ I=this; }
  void OnDestroy(){ if(I==this) I=null;
   foreach(var kv in clones) if(kv.Value) Destroy(kv.Value); clones.Clear(); }
  void Update(){ var kb=Keyboard.current;
   if(PanelActive&&kb!=null&&kb.escapeKey.wasPressedThisFrame) Close(); }

  public void Build(Transform root,GameObject bike,GameObject rider,GameObject foot)=>
   Build(root,bike?bike.transform:null,rider?rider.transform:null,foot?foot.transform:null);
  public void Build(Transform root,Transform bike,Transform rider,Transform foot){
   bikeVisual=bike; riderModel=rider; footBody=foot;
   CurrentPaint=Wrap(PlayerPrefs.GetInt("ojol.paint",0),Paints.Length);
   SaveSystem.EnsureLoaded();
   CurrentOutfit=Wrap(PlayerPrefs.GetInt("ojol.outfit",SaveSystem.Data.outfit),OutfitNames.Length);
   ApplyPaint(CurrentPaint); ApplyOutfit(CurrentOutfit); // saved look, first frame
   if(root==null||panel!=null) return;
   panel=new GameObject("CustomizationPanel"); panel.transform.SetParent(root,false);
   var rt=panel.AddComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
   rt.sizeDelta=new Vector2(700,560); rt.anchoredPosition=Vector2.zero;
   panel.AddComponent<Image>().color=new Color(.06f,.09f,.15f,.97f);
   Bootstrap.Txt(panel.transform,"🎨 شكّل على ذوقك",38,new Vector2(.5f,1),new Vector2(0,-52),
     new Color(1f,.85f,.25f));
   paintLabel=Bootstrap.Txt(panel.transform,"",28,new Vector2(.5f,1),new Vector2(0,-112),Color.white);
   for(int i=0;i<Paints.Length;i++){ int idx=i;
    paintSwatches.Add(Swatch(-168f,i,Paints.Length,Paints[i],66f,56f,
      ()=>{ Click(); ApplyPaint(idx); })); }
   outfitLabel=Bootstrap.Txt(panel.transform,"",28,new Vector2(.5f,1),new Vector2(0,-262),Color.white);
   for(int i=0;i<OutfitNames.Length;i++){ int idx=i;
    outfitSwatches.Add(Swatch(-318f,i,OutfitNames.Length,Outfits[i,0],92f,78f,
      ()=>{ Click(); ApplyOutfit(idx); })); }
   // helmet colour preview strip under the outfit row (same preset index)
   Bootstrap.Txt(panel.transform,"لون الخوذة بيتبع الطقم 🪖",24,new Vector2(.5f,1),
     new Vector2(0,-388),new Color(.75f,.82f,.92f));
   var close=Bootstrap.Btn(panel.transform,"تمام ✓",new Vector2(.5f,1),new Vector2(0,-478),
     new Vector2(260,68),new Color(.15f,.65f,.3f));
   close.onClick.AddListener(()=>{ Click(); Close(); });
   panel.SetActive(false); RefreshPanel();
  }
  // One colour swatch; RTL order (first choice rightmost, like SettingsMenu).
  Image Swatch(float y,int i,int count,Color color,float spacing,float size,System.Action onTap){
   var go=new GameObject("Swatch"); go.transform.SetParent(panel.transform,false);
   var rt=go.AddComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=new Vector2(.5f,1);
   rt.anchoredPosition=new Vector2(((count-1)/2f-i)*spacing,y); rt.sizeDelta=new Vector2(size,size);
   var img=go.AddComponent<Image>(); img.color=color;
   var b=go.AddComponent<Button>(); b.targetGraphic=img;
   b.onClick.AddListener(()=>onTap());
   return img;
  }
  static void Click(){ if(AudioManager.I) AudioManager.I.Click(); }
  void RefreshPanel(){
   if(paintLabel) paintLabel.text=ArabicShaper.Shape("لون الموتوسيكل: "+PaintNames[CurrentPaint]);
   if(outfitLabel) outfitLabel.text=ArabicShaper.Shape("اللبس والخوذة: "+OutfitNames[CurrentOutfit]);
   for(int i=0;i<paintSwatches.Count;i++) Mark(paintSwatches[i],i==CurrentPaint,56f);
   for(int i=0;i<outfitSwatches.Count;i++) Mark(outfitSwatches[i],i==CurrentOutfit,78f);
  }
  static void Mark(Image img,bool selected,float size){ if(!img) return;
   float s=selected?size*1.18f:size; img.rectTransform.sizeDelta=new Vector2(s,s);
   img.color=new Color(img.color.r,img.color.g,img.color.b,selected?1f:.72f); }

  public void Toggle(){ if(PanelActive) Close(); else Open(); }
  public void Open(){ if(panel==null) return; RefreshPanel(); panel.SetActive(true);
   if(GameManager.I) GameManager.I.SetState(GameState.Paused); else Time.timeScale=0f; }
  public void Close(){ if(panel) panel.SetActive(false);
   if(GameManager.I) GameManager.I.SetState(GameState.Playing); else Time.timeScale=1f; }

  public void ApplyPaint(int index){
   CurrentPaint=Wrap(index,Paints.Length);
   PlayerPrefs.SetInt("ojol.paint",CurrentPaint); PlayerPrefs.Save();
   if(bikeVisual){
    var targets=new List<Renderer>();
    foreach(var r in bikeVisual.GetComponentsInChildren<Renderer>(true)){
     if(riderModel&&r.transform.IsChildOf(riderModel)) continue;
     string n=r.name.ToLowerInvariant();
     if(n.Contains("logo")||n.Contains("latch")||n.Contains("reflector")||
        n.Contains("tyre")||n.Contains("tire")||n.Contains("wheel")||n.Contains("seat")||
        n.Contains("rider")||n.Contains("helmet")) continue;
     if(n.Contains("fueltank")||n.Contains("tank")||n.Contains("fender")||
        n.Contains("deliverybox")||n.Contains("sidepanel")||n.Contains("panel")||
        n.Contains("fairing")||n.Contains("mudguard")||n.Contains("chaincover")||
        n.Contains("headlightbucket")||n=="body")
      targets.Add(r);
    }
    if(targets.Count==0) // unnamed future model: repaint only vivid bodywork
     foreach(var r in bikeVisual.GetComponentsInChildren<Renderer>(true)){
      if(riderModel&&r.transform.IsChildOf(riderModel)) continue;
      Color c=OriginalColor(r); float mx=Mathf.Max(c.r,Mathf.Max(c.g,c.b));
      float mn=Mathf.Min(c.r,Mathf.Min(c.g,c.b));
      if(mx>0.25f&&mx-mn>0.28f) targets.Add(r);
     }
    Color paint=Paints[CurrentPaint];
    foreach(var r in targets)
     Tint(r,r.name.ToLowerInvariant().Contains("deliverybox")?Shade(paint,.72f):paint);
   }
   RefreshPanel();
  }
  public void ApplyOutfit(int index){
   CurrentOutfit=Wrap(index,OutfitNames.Length);
   PlayerPrefs.SetInt("ojol.outfit",CurrentOutfit); PlayerPrefs.Save();
   SaveSystem.EnsureLoaded(); SaveSystem.Data.outfit=CurrentOutfit; SaveSystem.Save();
   Color shirt=Outfits[CurrentOutfit,0], pants=Outfits[CurrentOutfit,1],
         helmet=Outfits[CurrentOutfit,2];
   if(riderModel) Dress(riderModel,shirt,pants,helmet,false);
   else if(bikeVisual) Dress(bikeVisual,shirt,pants,helmet,false); // primitive Rider/Helmet
   if(footBody) Dress(footBody,shirt,pants,helmet,true);
   RefreshPanel();
  }
  // onFoot: foot Body/Cap are clothing and its Forearm is skin; on the bike
  // visual "Body" is the bike itself and the model Forearm is a jacket sleeve.
  void Dress(Transform root,Color shirt,Color pants,Color helmet,bool onFoot){
   foreach(var r in root.GetComponentsInChildren<Renderer>(true)){
    string n=r.name.ToLowerInvariant();
    string mn=r.sharedMaterial?r.sharedMaterial.name.ToLowerInvariant():"";
    if(mn.Contains("helmetstripe")){ Tint(r,Shade(helmet,.55f)); continue; } // p73 stripe before shell: "helmet" matched it first, stripe vanished
    if(mn.Contains("helmet")){ Tint(r,helmet); continue; }
    if(mn.Contains("pants")||mn.Contains("trouser")){ Tint(r,pants); continue; }
    if(mn.Contains("jacketnavy")){ Tint(r,pants); continue; } // p72 keep two-tone delivery jacket
    if(mn.Contains("jacket")||mn.Contains("shirt")||mn.Contains("vest")){ Tint(r,shirt); continue; }
    if(n.Contains("visor")||n.Contains("glove")||
       n.Contains("head")||n.Contains("neck")||n.Contains("hand")) continue; // skin/gear
    if(onFoot&&n.Contains("forearm")) continue;
    if(n.Contains("helmetstripe")) Tint(r,Shade(helmet,.55f));
    else if(n.Contains("helmet")||(onFoot&&n=="cap")) Tint(r,helmet);
    else if(n.Contains("pelvis")||n.Contains("thigh")||n.Contains("shin")||n=="hips"||
            n.Contains("pants")||n.Contains("feet"))
     Tint(r,pants);
    else if(n.Contains("torso")||n.Contains("jacket")||n.Contains("upperarm")||
            n.Contains("forearm")||n.Contains("body")||n=="rider") Tint(r,shirt);
   }
  }
  Color OriginalColor(Renderer r){
   if(!origColor.TryGetValue(r,out var c)){
    c=r.sharedMaterial?r.sharedMaterial.color:Color.white; origColor[r]=c; }
   return c;
  }
  // Clone-once-then-tint: the imported/shared material is never mutated.
  void Tint(Renderer r,Color color){
   if(!r) return;
   if(!clones.TryGetValue(r,out var m)||m==null){
    OriginalColor(r);
    m=r.sharedMaterial?new Material(r.sharedMaterial)
      :new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    m.name=r.name+"_OjolTint"; clones[r]=m; r.sharedMaterial=m;
   }
   m.color=color; // [MainColor]: _BaseColor on URP Lit, _Color on Standard
   if(m.HasProperty("_BaseColor")) m.SetColor("_BaseColor",color);
  }
  static Color Shade(Color c,float f)=>new Color(c.r*f,c.g*f,c.b*f,c.a);
  static int Wrap(int i,int count)=>count<=0?0:((i%count)+count)%count;
 }
}
