using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player;
using OjolEgypt.UI; using OjolEgypt.Vehicle;
namespace OjolEgypt.Systems {
 // Phase 230 HUGE LEAP 36: garage with three bike classes at عم حسن's
 // workshop. Old scooter (ParkedScooter ready model, faded paint kept)
 // and delivery bike (hero model) are owned; the sport bike is a
 // dark-red fairing variant of the ready delivery model with the box
 // removed, bought for 12,000 EGP. Switching swaps the visible model
 // and rewires the spinning wheels; stats live in BikeClasses and
 // multiply tier tuning in MotorbikeController. Test ride = 60s on an
 // unowned bike, runtime override only, then it reverts by itself.
 // Buying/switching/test rides happen at the workshop (door or
 // interior); the menu drawer opens the same panel view-only elsewhere.
 public class Garage : MonoBehaviour {
  public static Garage I { get; private set; }
  public bool PanelActive=>panel!=null&&panel.activeSelf;
  public bool TestRideActive=>testTimer>0f;
  public float TestSecondsLeft=>Mathf.Max(0f,testTimer);
  public bool ForceAllow; // editor test / future event hooks
  public string CurrentVisualName{get;private set;}="";
  GameObject panel, content, logoGo; Text titleText, closeText; Button closeBtn; // p236 chrome
  Transform visual; MotorbikeController bike; PlayerController player;
  readonly GameObject[] roots=new GameObject[3];
  float testTimer; bool warned10;
  static readonly Color Gold=new Color(1f,.8f,.2f);
  static readonly Color[] CardCols={new Color(.32f,.36f,.34f,.97f),
    new Color(.10f,.16f,.30f,.97f),new Color(.38f,.08f,.10f,.97f)};

  void Awake(){ I=this; }
  void OnDestroy(){ if(I==this)I=null; }

  public void Build(Transform root,Transform bikeVisual,MotorbikeController b,
                    PlayerController pc){
   if(panel!=null) return;
   visual=bikeVisual; bike=b; player=pc;
   BuildVariants();
   panel=new GameObject("GaragePanel"); panel.transform.SetParent(root,false);
   var rt=panel.AddComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
   rt.sizeDelta=new Vector2(1180,700); rt.anchoredPosition=Vector2.zero;
   var img=panel.AddComponent<Image>(); img.sprite=Bootstrap.Art("garage-banner");
   img.type=Image.Type.Simple; img.color=new Color(.32f,.34f,.48f,.98f);
   img.preserveAspect=false; // AI garage banner darkened behind cards
   Bootstrap.PanelOutline(panel); Bootstrap.AccentStrip(panel.transform,7f);
   logoGo=Bootstrap.ArtBanner(panel.transform,"wasselha-logo",new Vector2(.5f,1f),
     new Vector2(505,-52),new Vector2(92,92),1f,0f);
   titleText=Txt(panel.transform,"جراج الكابتن",42,new Vector2(0,-44),Gold,
     new Vector2(760,56),true);
   closeBtn=Bootstrap.Btn(panel.transform,"اقفل ✕",new Vector2(0,1),
     new Vector2(125,-44),new Vector2(220,56),new Color(.15f,.65f,.3f));
   closeBtn.gameObject.name="GarageClose";
   closeText=closeBtn.GetComponentInChildren<Text>();
   closeBtn.onClick.AddListener(()=>{ Click(); Close(); });
   content=new GameObject("GarageContent"); content.transform.SetParent(panel.transform,false);
   var crt=content.AddComponent<RectTransform>(); crt.anchorMin=crt.anchorMax=new Vector2(.5f,1f);
   crt.pivot=new Vector2(.5f,1f); crt.anchoredPosition=Vector2.zero;
   crt.sizeDelta=new Vector2(1180,700);
   panel.SetActive(false);
   ApplyClassVisual(BikeClasses.Effective);
  }

  // ---- ready-model variants ------------------------------------------
  void BuildVariants(){
   if(!visual) return;
   foreach(Transform t in visual)
    if(t.name=="DeliveryMotorbike") roots[1]=t.gameObject;
   roots[0]=SpawnVariant("ParkedScooter","OldScooterBike",new Vector3(0,-0.14f,0));
   roots[2]=SpawnVariant("DeliveryMotorbike","SportBike",new Vector3(0,-0.3f,0));
   if(roots[0]) RenameDeep(roots[0].transform,"Body","OldBody"); // keep faded paint
   if(roots[2]){
    RenameDeep(roots[2].transform,"Body","SportFairing"); // paint shop leaves it red
    foreach(var t in roots[2].GetComponentsInChildren<Transform>(true))
     if(t.name=="DeliveryBox"){ t.name="SportBoxRemoved"; t.gameObject.SetActive(false); } // no box on a sport bike
    TintSport(roots[2].transform);
    roots[2].transform.localScale=Vector3.one*104f; // model import scale is x100
   }
   // variants stay unmerged: combiner on inactive roots ate the sport
   // fairing in the first screenshot pass; part counts are small.
  }
  GameObject SpawnVariant(string model,string name,Vector3 pos){
   var prefab=Resources.Load<GameObject>("Models/"+model);
   if(!prefab){ Debug.LogWarning("Garage model missing: "+model); return null; }
   var go=Object.Instantiate(prefab,visual); go.name=name;
   go.transform.localPosition=pos;
   go.transform.localRotation=Quaternion.Euler(-90f,0,0);
   go.transform.localScale=Vector3.one*100f;
   foreach(var c in go.GetComponentsInChildren<Collider>()) Destroy(c);
   go.SetActive(false); return go;
  }
  static void RenameDeep(Transform root,string from,string to){
   foreach(var t in root.GetComponentsInChildren<Transform>(true))
    if(t.name==from) t.name=to; }
  static void TintSport(Transform root){
   foreach(var r in root.GetComponentsInChildren<Renderer>(true)){
    if(r.name!="SportFairing") continue;
    var m=new Material(r.sharedMaterial);
    var col=new Color(.62f,.06f,.08f);
    m.color=col; if(m.HasProperty("_BaseColor")) m.SetColor("_BaseColor",col);
    if(m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness",0.9f);
    if(m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness",0.9f);
    if(m.HasProperty("_Metallic")) m.SetFloat("_Metallic",0.3f);
    r.sharedMaterial=m; } }
  public void ApplyClassVisual(int c){
   c=BikeClasses.Clamp(c);
   for(int i=0;i<3;i++) if(roots[i]) roots[i].SetActive(i==c);
   CurrentVisualName=roots[c]?roots[c].name:"";
   if(visual){ var tier=visual.Find("BikeTierParts");
    if(tier) tier.gameObject.SetActive(c==1); } // delivery accessories only
   if(bike&&roots[c]){
    Transform f=null,r=null;
    foreach(var t in roots[c].GetComponentsInChildren<Transform>(true)){
     if(t.name=="FrontWheel") f=t; if(t.name=="RearWheel") r=t; }
    bike.SetWheels(f,r);
   }
  }

  // ---- panel ----------------------------------------------------------
  static GameObject Box(Transform parent,Vector2 pos,Vector2 size,Color col){
   var go=new GameObject("Box"); go.transform.SetParent(parent,false);
   var rt=go.AddComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=new Vector2(.5f,1f);
   rt.anchoredPosition=pos; rt.sizeDelta=size;
   var img=go.AddComponent<Image>(); img.sprite=Bootstrap.RoundedSprite;
   img.type=Image.Type.Sliced; img.color=col; img.raycastTarget=false; return go; }
  static Text Txt(Transform parent,string s,int size,Vector2 pos,Color col,
      Vector2? sz=null,bool display=false){
   var t=Bootstrap.Txt(parent,s,size,new Vector2(.5f,1f),pos,col);
   if(display) t.font=Bootstrap.DisplayFont;
   t.rectTransform.sizeDelta=sz??new Vector2(760,44); t.raycastTarget=false; return t; }
  static void Click(){ if(AudioManager.I) AudioManager.I.Click(); }

  public bool NearWorkshop{
   get{ if(ForceAllow||!player) return true;
    Vector3 p=player.transform.position;
    return Vector3.Distance(p,new Vector3(-26f,0,24f))<32f
        || Vector3.Distance(p,new Vector3(1180f,0,0))<32f; } }

  public void Toggle(){ if(PanelActive) Close(); else Open(); }
  void RefreshChrome(){ // p236 Close follows current language (was EN "Close" in AR)
   bool en=Loc.English;
   if(closeText) closeText.text=ArabicShaper.Shape("اقفل ✕");
   if(closeBtn){ var crt=closeBtn.GetComponent<RectTransform>();
     crt.anchorMin=crt.anchorMax=new Vector2(en?1f:0f,1f);
     crt.anchoredPosition=new Vector2(en?-125f:125f,-44); }
   if(logoGo) logoGo.GetComponent<RectTransform>().anchoredPosition=
     new Vector2(en?-505f:505f,-52); }
  public void Open(){ if(panel==null) return;
   SaveSystem.EnsureLoaded(); RefreshChrome(); HUD.FitPanel(panel);
   panel.SetActive(true); Bootstrap.PanelCanvas(panel); panel.transform.SetAsLastSibling();
   if(DistrictBanner.I) DistrictBanner.I.Hide(); Refresh();
   if(GameManager.I) GameManager.I.PushPause(this); else Time.timeScale=0f; }
  public void Close(){ bool was=PanelActive; if(panel) panel.SetActive(false);
   if(!was) return;
   if(GameManager.I) GameManager.I.PopPause(this); else Time.timeScale=1f; }

  void Refresh(){
   for(int i=content.transform.childCount-1;i>=0;i--)
    DestroyImmediate(content.transform.GetChild(i).gameObject); // p236 no ghost cards
   var d=SaveSystem.Data; bool near=NearWorkshop;
   if(titleText) titleText.text=ArabicShaper.Shape("جراج الكابتن");
   Txt(content.transform,near
     ?"اختار موتوسيكلك يا كابتن — التبديل والتجربة عند عم حسن"
     :"الشراء والتبديل والتجربة عند ورشة عم حسن",
     24,new Vector2(0,-100),Bootstrap.BrandCream,new Vector2(1000,40));
   Txt(content.transform,$"معاك {d.money} ج.م  •  مستوى التطوير {d.bikeTier+1}",
     22,new Vector2(0,-136),Gold,new Vector2(700,36));
   for(int c=0;c<3;c++) Card(c,new Vector2((1.5f-c)*292f,-378f),near);
   TukCard(new Vector2(-438f,-378f),near); // p253 tuk-tuk 4th card
   BusStrip(near); // p256 microbus route strip
  }
  void StatBar(Transform card,string label,float pct,float y,Color col){
   var t=Txt(card,label,17,new Vector2(72,y),Bootstrap.BrandCream,
     new Vector2(112,30));
   t.alignment=Loc.English?TextAnchor.MiddleLeft:TextAnchor.MiddleRight;
   Box(card,new Vector2(-58,y),new Vector2(132,16),new Color(0,0,0,.45f));
   float w=132f*Mathf.Clamp01(pct);
   Box(card,new Vector2(-58f-(132f-w)/2f,y),new Vector2(Mathf.Max(8f,w),16),col);
  }
  void Card(int c,Vector2 pos,bool near){
   var d=SaveSystem.Data;
   bool owned=BikeClasses.Owns(c), current=d.bikeClass==c&&!TestRideActive;
   var card=Box(content.transform,pos,new Vector2(275,426),CardCols[c]);
   Bootstrap.PanelOutline(card,current?Gold:new Color(1f,.62f,.22f,.4f));
   Txt(card.transform,BikeClasses.Names[c],30,new Vector2(0,-38),
     current?Gold:Color.white,new Vector2(262,46),true);
   var blurb=Txt(card.transform,BikeClasses.Blurbs[c],18,new Vector2(0,-92),
     Bootstrap.BrandCream,new Vector2(258,58));
   blurb.horizontalOverflow=HorizontalWrapMode.Wrap;
   StatBar(card.transform,"السرعة",BikeClasses.TopMul[c]/1.25f,-148f,
     Bootstrap.BrandOrange);
   StatBar(card.transform,"التسارع",BikeClasses.AccelMul[c]/1.3f,-186f,
     new Color(.3f,.8f,.45f));
   StatBar(card.transform,"الثبات",BikeClasses.GripMul[c]/1.15f,-224f,
     new Color(.35f,.65f,.95f));
   StatBar(card.transform,"توفير بنزين",1.15f-BikeClasses.FuelMul[c]*0.55f,-262f,
     new Color(.95f,.8f,.3f));
   Txt(card.transform,$"أقصى سرعة {BikeClasses.TopKmh(c,d.bikeTier)} كم/س",
     20,new Vector2(0,-300),Color.white,new Vector2(258,34));
   string state=current?"راكبها دلوقتي ✓"
     :owned?"عندك في الجراج":$"{BikeClasses.Prices[c]} ج.م";
   Txt(card.transform,state,22,new Vector2(0,-338),
     current?Gold:Bootstrap.BrandCream,new Vector2(258,36),true);
   if(!current){
    var btn=Bootstrap.Btn(card.transform,owned?"اركبها":"اشتريها",
      new Vector2(.5f,1f),new Vector2(owned?0f:66f,-408f),
      new Vector2(owned?220f:128f,56),Bootstrap.BrandOrange);
    btn.gameObject.name="GarageMain_"+c;
    btn.interactable=near;
    int cc=c;
    btn.onClick.AddListener(()=>{ Click(); if(BuyOrSwitch(cc)) Refresh(); });
    if(!owned){
     var test=Bootstrap.Btn(card.transform,"جرّبها دقيقة",
       new Vector2(.5f,1f),new Vector2(-70f,-408f),
       new Vector2(128,56),Bootstrap.BrandNavySoft);
     test.gameObject.name="GarageTest_"+c;
     test.interactable=near&&!TestRideActive;
     test.onClick.AddListener(()=>{ Click(); StartTestRide(cc); });
    }
   }
  }

  // p253: tuk-tuk card — rent for the day / buy / refuel / drive
  void TukCard(Vector2 pos,bool near){
   var d=SaveSystem.Data; var tuk=TukTukMode.I;
   bool owned=d.tukOwned, rented=tuk&&tuk.RentedToday;
   var card=Box(content.transform,pos,new Vector2(275,426),
     new Color(.05f,.34f,.36f,.97f));
   Bootstrap.PanelOutline(card,owned||rented?Gold:new Color(1f,.62f,.22f,.4f));
   Txt(card.transform,"توكتوك الحارة 🛺",28,new Vector2(0,-38),
     owned||rented?Gold:Color.white,new Vector2(262,46),true);
   var blurb=Txt(card.transform,"شغل ركاب في الحواري: زباين وأجرة وبقشيش",
     18,new Vector2(0,-92),Bootstrap.BrandCream,new Vector2(258,58));
   blurb.horizontalOverflow=HorizontalWrapMode.Wrap;
   StatBar(card.transform,"السرعة",0.55f,-148f,Bootstrap.BrandOrange);
   StatBar(card.transform,"المناورة",0.95f,-186f,new Color(.3f,.8f,.45f));
   StatBar(card.transform,"الحمولة",0.8f,-224f,new Color(.35f,.65f,.95f));
   StatBar(card.transform,"توفير بنزين",0.85f,-262f,new Color(.95f,.8f,.3f));
   Txt(card.transform,$"بنزين {Mathf.RoundToInt(d.tukFuel)}% • مشاوير {d.tukTrips}",
     19,new Vector2(0,-300),Color.white,new Vector2(258,34));
   Txt(card.transform,owned?"بتاعك ✓":rented?"مأجره النهاردة ✓"
     :$"إيجار {TukTukMode.RentPrice} / شراء {TukTukMode.BuyPrice} ج.م",
     20,new Vector2(0,-338),owned||rented?Gold:Bootstrap.BrandCream,
     new Vector2(258,36),true);
   if(owned||rented){
    var drive=Bootstrap.Btn(card.transform,"سوقه 🛺",new Vector2(.5f,1f),
      new Vector2(66f,-408f),new Vector2(128,56),Bootstrap.BrandOrange);
    drive.gameObject.name="GarageTukDrive"; drive.interactable=near&&tuk!=null;
    drive.onClick.AddListener(()=>{ Click(); Close();
      if(player&&player.Riding)player.ToggleRide();
      if(player)player.transform.position=TukTukMode.Bay+new Vector3(-1.6f,0.3f,0);
      if(tuk)tuk.TryEnter(); });
    var fuel=Bootstrap.Btn(card.transform,"فوّل ⛽",new Vector2(.5f,1f),
      new Vector2(-70f,-408f),new Vector2(128,56),Bootstrap.BrandNavySoft);
    fuel.gameObject.name="GarageTukFuel"; fuel.interactable=near&&tuk!=null;
    fuel.onClick.AddListener(()=>{ Click(); if(tuk&&tuk.Refuel())Refresh(); });
   } else {
    var rent=Bootstrap.Btn(card.transform,"أجّر اليوم",new Vector2(.5f,1f),
      new Vector2(66f,-408f),new Vector2(128,56),Bootstrap.BrandOrange);
    rent.gameObject.name="GarageTukRent"; rent.interactable=near&&tuk!=null;
    rent.onClick.AddListener(()=>{ Click(); if(tuk&&tuk.Rent())Refresh(); });
    var buy=Bootstrap.Btn(card.transform,"اشتريه",new Vector2(.5f,1f),
      new Vector2(-70f,-408f),new Vector2(128,56),Bootstrap.BrandNavySoft);
    buy.gameObject.name="GarageTukBuy"; buy.interactable=near&&tuk!=null;
    buy.onClick.AddListener(()=>{ Click(); if(tuk&&tuk.Buy())Refresh(); });
   }
  }

  // p256: microbus route strip — rent / buy / drive / refuel
  void BusStrip(bool near){
   var d=SaveSystem.Data; var bus=MicrobusMode.I;
   bool owned=d.busOwned, rented=bus&&bus.RentedToday;
   var card=Box(content.transform,new Vector2(0,-648f),new Vector2(1150,86),
     new Color(.06f,.30f,.34f,.97f));
   Bootstrap.PanelOutline(card,owned||rented?Gold:new Color(1f,.62f,.22f,.4f));
   var title=Txt(card.transform,"ميكروباص الخط 🚐",26,new Vector2(400,-24),
     owned||rented?Gold:Color.white,new Vector2(320,40),true);
   title.alignment=TextAnchor.MiddleRight;
   var info=Txt(card.transform,
     $"خط ٨ محطات • أجرة {MicrobusMode.Fare} ج.م • سولار {Mathf.RoundToInt(d.busFuel)}% • لفات {d.busLoops} • "+
     (owned?"بتاعك ✓":rented?"مأجره النهاردة ✓":$"إيجار {MicrobusMode.RentPrice} / شراء {MicrobusMode.BuyPrice} ج.م"),
     19,new Vector2(60,-58),Bootstrap.BrandCream,new Vector2(760,32));
   info.alignment=TextAnchor.MiddleRight;
   if(owned||rented){
    var drive=Bootstrap.Btn(card.transform,"سوق الخط 🚐",new Vector2(.5f,1f),
      new Vector2(-330f,-44f),new Vector2(220,58),Bootstrap.BrandOrange);
    drive.gameObject.name="GarageBusDrive"; drive.interactable=near&&bus!=null;
    drive.onClick.AddListener(()=>{ Click(); Close();
      if(player&&player.Riding)player.ToggleRide();
      if(player)player.transform.position=MicrobusMode.Bay+new Vector3(1.9f,0.3f,0);
      if(bus)bus.TryEnter(); });
    var fuel=Bootstrap.Btn(card.transform,"فوّل ⛽",new Vector2(.5f,1f),
      new Vector2(-510f,-44f),new Vector2(130,58),Bootstrap.BrandNavySoft);
    fuel.gameObject.name="GarageBusFuel"; fuel.interactable=near&&bus!=null;
    fuel.onClick.AddListener(()=>{ Click(); if(bus&&bus.Refuel())Refresh(); });
   } else {
    var rent=Bootstrap.Btn(card.transform,"أجّر اليوم",new Vector2(.5f,1f),
      new Vector2(-330f,-44f),new Vector2(220,58),Bootstrap.BrandOrange);
    rent.gameObject.name="GarageBusRent"; rent.interactable=near&&bus!=null;
    rent.onClick.AddListener(()=>{ Click(); if(bus&&bus.Rent())Refresh(); });
    var buy=Bootstrap.Btn(card.transform,"اشتريه",new Vector2(.5f,1f),
      new Vector2(-510f,-44f),new Vector2(130,58),Bootstrap.BrandNavySoft);
    buy.gameObject.name="GarageBusBuy"; buy.interactable=near&&bus!=null;
    buy.onClick.AddListener(()=>{ Click(); if(bus&&bus.Buy())Refresh(); });
   }
  }
  // ---- actions ----------------------------------------------------------
  public bool BuyOrSwitch(int c){
   c=BikeClasses.Clamp(c); var d=SaveSystem.Data;
   if(!BikeClasses.Owns(c)){
    int price=BikeClasses.Prices[c];
    if(!EconomySystem.Spend(price)){
     if(Toast.I) Toast.I.Show($"معكش {price} ج.م، كمّل طلبات وارجع");
     if(AudioManager.I) AudioManager.I.Decline(); return false; }
    d.ownedBikes|=1<<c;
    if(AudioManager.I) AudioManager.I.Cash();
    if(Toast.I) Toast.I.Show($"مبروك! {BikeClasses.Names[c]} بقت بتاعتك 🏍️");
   }
   testTimer=0f; BikeClasses.TestOverride=-1; // buying ends any test ride
   d.bikeClass=c; SaveSystem.Save();
   ApplyClassVisual(c);
   if(Toast.I&&BikeClasses.Owns(c))
    Toast.I.Show($"ركبت {BikeClasses.Names[c]} 🏍️");
   return true;
  }
  public void StartTestRide(int c){
   c=BikeClasses.Clamp(c);
   BikeClasses.TestOverride=c; testTimer=60f; warned10=false;
   ApplyClassVisual(c); Close();
   // put bike + rider on the street outside the workshop, mounted
   if(bike){
    bike.transform.position=new Vector3(3.2f,0.6f,30f); // open avenue by workshop
    bike.transform.rotation=Quaternion.identity;
    var rb=bike.GetComponent<Rigidbody>();
    if(rb){ rb.position=bike.transform.position; rb.rotation=bike.transform.rotation;
     rb.linearVelocity=Vector3.zero; rb.angularVelocity=Vector3.zero; }
   }
   if(player){
    player.transform.position=new Vector3(3.2f,0.6f,30f);
    if(!player.Riding) player.ToggleRide();
   }
   if(Toast.I) Toast.I.Show($"تجربة {BikeClasses.Names[c]} — معاك دقيقة 🏍️");
   if(AudioManager.I) AudioManager.I.OfferPing();
  }
  void Update(){
   if(testTimer<=0f) return;
   testTimer-=Time.deltaTime;
   if(!warned10&&testTimer<=10f){ warned10=true;
    if(Toast.I) Toast.I.Show("التجربة هتخلص بعد ١٠ ثواني ⏱️"); }
   if(testTimer<=0f){
    BikeClasses.TestOverride=-1;
    ApplyClassVisual(SaveSystem.Data.bikeClass);
    if(Toast.I) Toast.I.Show("خلصت التجربة، رجعت لموتوسيكلك 🏍️");
   }
  }
 }
}
