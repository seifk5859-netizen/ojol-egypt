using System.Collections.Generic; using UnityEngine; using UnityEngine.UI; using UnityEngine.InputSystem;
using OjolEgypt.Core; using OjolEgypt.UI; using OjolEgypt.Economy;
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
 // Phase 205 BIG LEAP 11: shop preview-before-buy. Tapping a swatch previews
 // it live on bike/rider WITHOUT saving or charging; Buy applies+persists,
 // Cancel/Esc reverts to the owned look. Brand paint/outfit are free, other
 // colours cost 120-450 EGP (about 1.5-5 jobs, cosmetics never gate play),
 // owned sets persist as PlayerPrefs bitmasks; legacy current look is owned.
 // Panel also quotes next bike/home upgrade prices + what they add.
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
  static readonly int[] PaintPrices={0,250,250,300,350,450,300,500,400,650}; // p221 ~2-5 jobs each
  static readonly int[] OutfitPrices={0,300,320,350,500,400};
  public int PaintCount=>Paints.Length;
  public int OutfitCount=>OutfitNames.Length;
  public int CurrentPaint { get; private set; }
  public int CurrentOutfit { get; private set; }
  public int PreviewPaintIndex { get; private set; }
  public int PreviewOutfitIndex { get; private set; }
  int paintOwned, outfitOwned;
  public int PaintPrice(int i)=>PaintPrices[Wrap(i,PaintPrices.Length)];
  public int OutfitPrice(int i)=>OutfitPrices[Wrap(i,OutfitPrices.Length)];
  public bool OwnsPaint(int i)=>(paintOwned&(1<<Wrap(i,Paints.Length)))!=0;
  public bool OwnsOutfit(int i)=>(outfitOwned&(1<<Wrap(i,OutfitNames.Length)))!=0;
  public int PreviewCost=>(OwnsPaint(PreviewPaintIndex)?0:PaintPrice(PreviewPaintIndex))
                         +(OwnsOutfit(PreviewOutfitIndex)?0:OutfitPrice(PreviewOutfitIndex));
  public Color PaintColor(int i)=>Paints[Wrap(i,Paints.Length)];
  public Color OutfitShirt(int i)=>Outfits[Wrap(i,OutfitNames.Length),0];
  public Color OutfitPants(int i)=>Outfits[Wrap(i,OutfitNames.Length),1];
  public Color OutfitHelmet(int i)=>Outfits[Wrap(i,OutfitNames.Length),2];

  Transform bikeVisual, riderModel, footBody;
  GameObject panel; Text paintLabel, outfitLabel, statusLabel, balanceLabel;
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
   paintOwned=PlayerPrefs.GetInt("ojol.paintOwned",1)|(1<<CurrentPaint)|1;
   outfitOwned=PlayerPrefs.GetInt("ojol.outfitOwned",1)|(1<<CurrentOutfit)|1;
   PreviewPaintIndex=CurrentPaint; PreviewOutfitIndex=CurrentOutfit;
   ApplyPaint(CurrentPaint); ApplyOutfit(CurrentOutfit); // saved look, first frame
   if(root==null||panel!=null) return;
   panel=new GameObject("CustomizationPanel"); panel.transform.SetParent(root,false);
   var rt=panel.AddComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
   rt.sizeDelta=new Vector2(860,660); rt.anchoredPosition=Vector2.zero;
   var panelImg=panel.AddComponent<Image>(); panelImg.color=new Color(.05f,.08f,.17f,.98f);
   panelImg.sprite=Bootstrap.RoundedSprite; panelImg.type=Image.Type.Sliced;
   Bootstrap.PanelOutline(panel);
   var head=new GameObject("ShopHeader"); head.transform.SetParent(panel.transform,false);
   var hrt=head.AddComponent<RectTransform>(); hrt.anchorMin=hrt.anchorMax=new Vector2(.5f,1);
   hrt.anchoredPosition=new Vector2(0,-44); hrt.sizeDelta=new Vector2(860,88);
   var himg=head.AddComponent<Image>(); himg.sprite=Bootstrap.Art("shop-custom-banner"); himg.color=new Color(.55f,.55f,.62f,.95f); // p218 AI shop art dimmed for title
   himg.raycastTarget=false;
   var shopTitle=Bootstrap.Txt(panel.transform,"محل التخصيص — جرّب قبل ما تشتري",38,new Vector2(.5f,1),new Vector2(0,-44),Bootstrap.BrandCream); Bootstrap.Heading(shopTitle);
   balanceLabel=Bootstrap.Txt(panel.transform,"",26,new Vector2(.5f,1),new Vector2(0,-108),
     new Color(1f,.85f,.35f));
   paintLabel=Bootstrap.Txt(panel.transform,"",28,new Vector2(.5f,1),new Vector2(0,-152),Color.white);
   for(int i=0;i<Paints.Length;i++){ int idx=i;
    paintSwatches.Add(Swatch(-208f,i,Paints.Length,Paints[i],72f,60f,
      ()=>{ Click(); PreviewPaint(idx); },PaintPrices[i])); }
   outfitLabel=Bootstrap.Txt(panel.transform,"",28,new Vector2(.5f,1),new Vector2(0,-292),Color.white);
   for(int i=0;i<OutfitNames.Length;i++){ int idx=i;
    outfitSwatches.Add(Swatch(-352f,i,OutfitNames.Length,Outfits[i,0],104f,82f,
      ()=>{ Click(); PreviewOutfit(idx); },OutfitPrices[i])); }
   // helmet colour preview strip under the outfit row (same preset index)
   statusLabel=Bootstrap.Txt(panel.transform,"",25,new Vector2(.5f,1),
     new Vector2(0,-442),new Color(.82f,.90f,1f));
   statusLabel.rectTransform.sizeDelta=new Vector2(820,86);
   var buy=Bootstrap.Btn(panel.transform,"اشتري وطبّق",new Vector2(.5f,1),new Vector2(150,-572),
     new Vector2(280,72),new Color(.15f,.65f,.3f));
   buy.gameObject.name="ShopBuyBtn";
   buy.onClick.AddListener(()=>{ Click(); if(BuyPreview()) Close(); });
   var close=Bootstrap.Btn(panel.transform,"إلغاء",new Vector2(.5f,1),new Vector2(-170,-572),
     new Vector2(220,72),new Color(.35f,.38f,.46f));
   close.gameObject.name="ShopCancelBtn";
   close.onClick.AddListener(()=>{ Click(); Close(); });
   panel.SetActive(false); RefreshPanel();
  }
  // One colour swatch; RTL order (first choice rightmost, like SettingsMenu).
  Image Swatch(float y,int i,int count,Color color,float spacing,float size,System.Action onTap,int price){
   var go=new GameObject("Swatch"); go.transform.SetParent(panel.transform,false);
   var rt=go.AddComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=new Vector2(.5f,1);
   rt.anchoredPosition=new Vector2(((count-1)/2f-i)*spacing,y); rt.sizeDelta=new Vector2(size,size);
   var img=go.AddComponent<Image>(); img.color=color;
   img.sprite=Bootstrap.RoundedSprite; img.type=Image.Type.Sliced;
   Bootstrap.PanelOutline(go,new Color(1f,1f,1f,.35f));
   var b=go.AddComponent<Button>(); b.targetGraphic=img;
   b.onClick.AddListener(()=>onTap());
   var tag=Bootstrap.Txt(go.transform,price==0?"مجاني":price.ToString(),17,
     new Vector2(.5f,.5f),new Vector2(0,-size*0.30f),Color.white);
   tag.name="SwatchTag"; tag.rectTransform.sizeDelta=new Vector2(size,26);
   tag.raycastTarget=false;
   return img;
  }
  static void Click(){ if(AudioManager.I) AudioManager.I.Click(); }
  void RefreshPanel(){
   SaveSystem.EnsureLoaded(); var d=SaveSystem.Data;
   if(balanceLabel) balanceLabel.text=ArabicShaper.Shape(
     "معاك "+d.money+" ج.م  •  المعاينة على الموتوسيكل وراك، الشراء عند التأكيد بس");
   if(paintLabel) paintLabel.text=ArabicShaper.Shape("لون الموتوسيكل: "+PaintNames[PreviewPaintIndex]
     +(OwnsPaint(PreviewPaintIndex)?"  (عندك)":"  — "+PaintPrice(PreviewPaintIndex)+" ج.م"));
   if(outfitLabel) outfitLabel.text=ArabicShaper.Shape("اللبس والخوذة: "+OutfitNames[PreviewOutfitIndex]
     +(OwnsOutfit(PreviewOutfitIndex)?"  (عندك)":"  — "+OutfitPrice(PreviewOutfitIndex)+" ج.م"));
   if(statusLabel){
    int bc=EconomySystem.BikeUpgradeCost(d.bikeTier), hc=EconomySystem.HouseUpgradeCost(d.houseTier);
    string bikeNext=bc<0?"الموتوسيكل أعلى مستوى":("تطوير الموتوسيكل الجاي "+bc+" ج.م عند الورشة (إكسسوارات باينة)");
    string houseNext=hc<0?"البيت أعلى مستوى":("تكبير البيت الجاي "+hc+" ج.م عند السمسار (أثاث باين)");
    statusLabel.text=ArabicShaper.Shape("الإجمالي: "+PreviewCost+" ج.م\n"+bikeNext+"  •  "+houseNext);
   }
   for(int i=0;i<paintSwatches.Count;i++){ Mark(paintSwatches[i],i==PreviewPaintIndex,60f);
     Tag(paintSwatches[i],OwnsPaint(i)); }
   for(int i=0;i<outfitSwatches.Count;i++){ Mark(outfitSwatches[i],i==PreviewOutfitIndex,82f);
     Tag(outfitSwatches[i],OwnsOutfit(i)); }
  }
  static void Tag(Image img,bool owned){
   var tag=img.transform.Find("SwatchTag")?.GetComponent<Text>();
   if(tag&&owned) tag.text=ArabicShaper.Shape("عندك ✓"); }
  static void Mark(Image img,bool selected,float size){ if(!img) return;
   float s=selected?size*1.18f:size; img.rectTransform.sizeDelta=new Vector2(s,s);
   img.color=new Color(img.color.r,img.color.g,img.color.b,selected?1f:.72f); }

  public void Toggle(){ if(PanelActive) Close(); else Open(); }
  public void Open(){ if(panel==null) return;
   PreviewPaintIndex=CurrentPaint; PreviewOutfitIndex=CurrentOutfit;
   RefreshPanel(); panel.SetActive(true); panel.transform.SetAsLastSibling();
   if(GameManager.I) GameManager.I.SetState(GameState.Paused); else Time.timeScale=0f; }
  public void Close(){ // cancel any unpaid preview
   if(PreviewPaintIndex!=CurrentPaint) ApplyPaint(CurrentPaint,false);
   if(PreviewOutfitIndex!=CurrentOutfit) ApplyOutfit(CurrentOutfit,false);
   PreviewPaintIndex=CurrentPaint; PreviewOutfitIndex=CurrentOutfit;
   if(panel) panel.SetActive(false);
   if(GameManager.I) GameManager.I.SetState(GameState.Playing); else Time.timeScale=1f; }
  public void PreviewPaint(int index){ PreviewPaintIndex=Wrap(index,Paints.Length);
   ApplyPaint(PreviewPaintIndex,false); RefreshPanel(); }
  public void PreviewOutfit(int index){ PreviewOutfitIndex=Wrap(index,OutfitNames.Length);
   ApplyOutfit(PreviewOutfitIndex,false); RefreshPanel(); }
  public bool BuyPreview(){
   int cost=PreviewCost;
   if(cost>0&&!EconomySystem.Spend(cost)){
    if(Toast.I) Toast.I.Show("معكش "+cost+" ج.م، كمّل طلبات وارجع");
    if(AudioManager.I) AudioManager.I.Decline();
    RefreshPanel(); return false; }
   paintOwned|=1<<PreviewPaintIndex; outfitOwned|=1<<PreviewOutfitIndex;
   PlayerPrefs.SetInt("ojol.paintOwned",paintOwned);
   PlayerPrefs.SetInt("ojol.outfitOwned",outfitOwned); PlayerPrefs.Save();
   ApplyPaint(PreviewPaintIndex); ApplyOutfit(PreviewOutfitIndex);
   if(cost>0&&AudioManager.I) AudioManager.I.Cash();
   if(Toast.I) Toast.I.Show(cost>0?("اتطبق الشكل الجديد -"+cost+" ج.م"):"اتطبق الشكل الجديد");
   RefreshPanel(); return true;
  }

  public void ApplyPaint(int index)=>ApplyPaint(index,true);
  public void ApplyPaint(int index,bool persist){
   int idx=Wrap(index,Paints.Length);
   if(persist){ CurrentPaint=idx;
    PlayerPrefs.SetInt("ojol.paint",CurrentPaint); PlayerPrefs.Save(); }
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
    Color paint=Paints[idx];
    foreach(var r in targets)
     Tint(r,r.name.ToLowerInvariant().Contains("deliverybox")?Shade(paint,.72f):paint);
   }
   RefreshPanel();
  }
  public void ApplyOutfit(int index)=>ApplyOutfit(index,true);
  public void ApplyOutfit(int index,bool persist){
   int idx=Wrap(index,OutfitNames.Length);
   if(persist){ CurrentOutfit=idx;
    PlayerPrefs.SetInt("ojol.outfit",CurrentOutfit); PlayerPrefs.Save();
    SaveSystem.EnsureLoaded(); SaveSystem.Data.outfit=CurrentOutfit; SaveSystem.Save(); }
   Color shirt=Outfits[idx,0], pants=Outfits[idx,1], helmet=Outfits[idx,2];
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
