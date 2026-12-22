using System.Collections.Generic; using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player;
using OjolEgypt.City; using OjolEgypt.AI; using OjolEgypt.Jobs; using OjolEgypt.UI;
namespace OjolEgypt.Systems {
 // Phase 255 HUGE LEAP 61: OWN BUSINESS — buy the alley koshary shop
 // «كشري الكابتن», manage menu prices / staff / upgrades, a living
 // customer queue outside + seated customers and staff inside, daily
 // profit/loss settled to your money, deliveries spawned from YOUR
 // shop, exterior+interior signage carrying the player's name, and a
 // «محلي» tab in the phone. Queue/tables sit on the shop sidewalk
 // frontage; no vehicle is ever placed there (p249 rule intact).
 [DefaultExecutionOrder(930)]
 public class KosharyBusiness : MonoBehaviour {
  public static KosharyBusiness I;
  public PlayerController player;
  public static readonly Vector3 Door=new Vector3(14f,0f,12.5f);
  public static readonly Vector3 Inside=new Vector3(970f,0f,0f);
  public const int BuyPrice=12000;
  public static readonly string[] Items={"كشري صغير","كشري كبير","طاجن كشري","عصير قصب"};
  public static readonly int[] FairPrice={35,50,65,20};
  public static readonly string[] UpgradeNames=
    {"قعدة أكبر","مطبخ أسرع","يافطة مضيئة","توصيل من المحل"};
  public bool Owned=>SaveSystem.Data.bizOwned;
  public int QueueCount{get;private set;}
  public int ServedLive{get;private set;}
  public int Pieces{get;private set;}
  public bool PanelOpen=>panel&&panel.activeSelf;
  GameObject root,figRoot,ownedRoot,panel,buyBtnGo,settleBtnGo,deliverBtnGo;
  Text statsText,forecastText,titleText;
  readonly Text[] priceTexts=new Text[4];
  readonly Text[] upTexts=new Text[4];
  Text staffText;
  readonly List<Transform> queue=new List<Transform>();
  readonly List<Transform> staffFigs=new List<Transform>();
  readonly List<Transform> seated=new List<Transform>();
  TextMesh signOut,signIn,menuIn;
  float serveT,visT; int lastDay=-1;
  static readonly Color Navy=new Color(.07f,.13f,.28f),
   Orange=new Color(.96f,.45f,.08f), Cream=new Color(.96f,.92f,.82f),
   Red=new Color(.78f,.16f,.14f), Teal=new Color(.05f,.42f,.44f),
   Green=new Color(.14f,.55f,.28f), Wood=new Color(.45f,.32f,.20f),
   Steel=new Color(.55f,.58f,.62f), Glow=new Color(1f,.82f,.45f);
  readonly Dictionary<Color,Material> mats=new Dictionary<Color,Material>();
  Material Mat(Color c){ if(!mats.TryGetValue(c,out var m)){
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    m.color=c; if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",0.2f);
    mats[c]=m; } return m; }
  GameObject Prim(string n,PrimitiveType t,Vector3 p,Vector3 s,Color c,Transform parent){
   var go=GameObject.CreatePrimitive(t); go.name=n; go.transform.SetParent(parent,false);
   go.transform.localPosition=p; go.transform.localScale=s;
   go.GetComponent<Renderer>().sharedMaterial=Mat(c);
   var cc=go.GetComponent<Collider>(); if(cc)Destroy(cc);
   Pieces++; return go; }
  GameObject Box(string n,Vector3 p,Vector3 s,Color c,Transform parent)=>
   Prim(n,PrimitiveType.Cube,p,s,c,parent);
  GameObject Cyl(string n,Vector3 p,float d,float h,Color c,Transform parent)=>
   Prim(n,PrimitiveType.Cylinder,p,new Vector3(d,h*0.5f,d),c,parent);
  string ShopName{ get{ var n=SaveSystem.Data.riderName;
    return "كشري "+(string.IsNullOrWhiteSpace(n)?"الكابتن":n); } }
  void Awake(){ I=this; }
  void Start(){ var rngState=Random.state;
   SaveSystem.EnsureLoaded(); lastDay=SaveSystem.Data.day;
   BuildExterior(); BuildInteriorLife(); BuildPanel();
   Point(Door+new Vector3(3.6f,0,-1.6f),
     Owned?"إدارة محلك 🍲":"اشتري محل الكشري 🍲",Open);
   Point(Inside+new Vector3(3.6f,0,2.6f),"إدارة المحل 🍲",Open);
   RefreshWorld(); if(root)root.SetActive(false);
   if(figRoot)figRoot.SetActive(false); Random.state=rngState; }
  void Point(Vector3 at,string prompt,System.Action use){
   var go=new GameObject("BizInteract"); go.transform.SetParent(transform,false);
   go.transform.position=at;
   var ip=go.AddComponent<InteractPoint>(); ip.prompt=prompt; ip.onUse=use; ip.player=player; }
  // ---------- world build ----------
  void BuildExterior(){
   root=new GameObject("KosharyBizRoot"); root.transform.SetParent(transform,false);
   var t=root.transform;
   // big sign board over the shopfront (street side, readable rot 0)
   Box("BizSignBoard",new Vector3(14f,5.9f,9.2f),new Vector3(9.6f,1.5f,0.35f),Navy,t);
   Box("BizSignTrim",new Vector3(14f,6.73f,9.2f),new Vector3(9.9f,0.2f,0.45f),Orange,t);
   Box("BizSignTrim2",new Vector3(14f,5.07f,9.2f),new Vector3(9.9f,0.16f,0.45f),Orange,t);
   signOut=Sign(t,"كشري الحارة",new Vector3(14f,5.9f,8.97f),0f,0.8f,8.8f);
   // striped awning over the door + menu board + planters
   for(int i=0;i<6;i++) Box("BizAwning",
     new Vector3(11.6f+i*0.98f,3.25f,11.25f),new Vector3(0.98f,0.09f,1.7f),
     i%2==0?Red:Cream,t).transform.localRotation=Quaternion.Euler(-14f,0,0);
   Box("BizMenuBoard",new Vector3(8.6f,1.25f,10.7f),new Vector3(1.5f,2.1f,0.14f),Teal,t);
   Sign(t,"المنيو",new Vector3(8.6f,2.05f,10.6f),0f,0.5f,1.3f);
   Sign(t,"صغير • كبير",new Vector3(8.6f,1.45f,10.6f),0f,0.34f,1.35f);
   Sign(t,"طاجن • قصب",new Vector3(8.6f,0.95f,10.6f),0f,0.34f,1.35f);
   foreach(float px in new[]{9.8f,18.4f}){
     Cyl("BizPlanter",new Vector3(px,0.35f,10.55f),0.85f,0.7f,Red,t);
     Prim("BizPlant",PrimitiveType.Sphere,new Vector3(px,1.05f,10.55f),
       new Vector3(0.95f,0.75f,0.95f),Green,t); }
   // queue rope posts along the frontage (sidewalk, clear of the road)
   for(int i=0;i<5;i++){
     Cyl("QueuePost",new Vector3(12.8f+i*1.9f,0.5f,8.15f),0.09f,1.0f,Steel,t);
     Prim("QueueKnob",PrimitiveType.Sphere,new Vector3(12.8f+i*1.9f,1.05f,8.15f),
       Vector3.one*0.17f,Glow,t);
     if(i<4) Box("QueueRope",new Vector3(13.75f+i*1.9f,0.88f,8.15f),
       new Vector3(1.9f,0.06f,0.06f),Red,t); }
   // owned-only dressing: outdoor tables, lanterns, lit sign bulbs
   ownedRoot=new GameObject("KosharyBizOwned"); ownedRoot.transform.SetParent(t,false);
   var o=ownedRoot.transform;
   foreach(float tx in new[]{10.6f,20.8f}){
     Cyl("BizTable",new Vector3(tx,0.72f,8.95f),1.15f,0.09f,Cream,o);
     Cyl("BizTableLeg",new Vector3(tx,0.36f,8.95f),0.13f,0.72f,Steel,o);
     foreach(float s in new[]{-1f,1f}){
       Cyl("BizStool",new Vector3(tx+s*0.95f,0.48f,8.95f),0.5f,0.08f,Orange,o);
       Cyl("BizStoolLeg",new Vector3(tx+s*0.95f,0.24f,8.95f),0.1f,0.48f,Steel,o); }
     Cyl("BizBowl",new Vector3(tx,0.84f,8.95f),0.42f,0.16f,new Color(.9f,.75f,.45f),o); }
   for(int i=0;i<9;i++) Prim("SignBulb",PrimitiveType.Sphere,
     new Vector3(9.8f+i*1.05f,6.97f,8.95f),Vector3.one*0.2f,Glow,o);
   for(int i=0;i<5;i++){
     Cyl("BizLantern",new Vector3(11f+i*1.5f,2.95f,10.85f),0.34f,0.42f,
       new[]{Red,Orange,Teal,Glow,Green}[i],o); }
   // customer queue: ready-model people facing the counter window
   // (figRoot is NEVER static-combined: merged figures froze/vanished)
   figRoot=new GameObject("KosharyBizFigures");
   figRoot.transform.SetParent(transform,false);
   for(int i=0;i<8;i++){
     var go=new GameObject("BizCustomer"+i); go.transform.SetParent(figRoot.transform,false);
     go.transform.position=QueueSlot(i); go.transform.rotation=Quaternion.Euler(0,0,0);
     PedestrianVariants.Build(go); queue.Add(go.transform); }
   QueueCount=queue.Count;
   StaticCombiner.Combine(t,"KosharyBizMerged",
     tr=>tr.name=="SignText"||tr.name.StartsWith("BizCustomer")); }
  Vector3 QueueSlot(int i)=>new Vector3(12.6f+i*0.95f,0.9f,8.9f);
  void BuildInteriorLife(){
   var t=root.transform;
   Box("BizInBoard",Inside+new Vector3(0,2.72f,3.42f),new Vector3(6.4f,0.85f,0.16f),Navy,t);
   Box("BizInTrim",Inside+new Vector3(0,3.2f,3.42f),new Vector3(6.6f,0.12f,0.2f),Orange,t);
   signIn=Sign(t,"كشري الحارة",Inside+new Vector3(0,2.72f,3.28f),0f,0.6f,6f);
   menuIn=Sign(t,"",Inside+new Vector3(0,0.82f,3.28f),0f,0.36f,6.8f);
   // staff behind the counter + seated customers at the tables
   for(int i=0;i<6;i++){
     var go=new GameObject("BizStaff"+i); go.transform.SetParent(figRoot.transform,false);
     go.transform.position=Inside+new Vector3(-2.6f+i*1.05f,0.9f,4.85f);
     go.transform.rotation=Quaternion.Euler(0,180f,0);
     PedestrianVariants.Build(go); staffFigs.Add(go.transform); }
   foreach(float tx in new[]{-3.6f,0f,3.6f}) foreach(float s in new[]{-1f,1f}){
     var go=new GameObject("BizSeated"); go.transform.SetParent(figRoot.transform,false);
     go.transform.position=Inside+new Vector3(tx+s*1f,0.42f,-0.5f);
     go.transform.rotation=Quaternion.Euler(0,s>0?-90f:90f,0);
     PedestrianVariants.Build(go); seated.Add(go.transform); } }
  TextMesh Sign(Transform parent,string text,Vector3 p,float rotY,float h,float w){
   CityGenerator.SignText(parent,text,p,rotY,h,w);
   // SignText appends as last child named SignText
   for(int i=parent.childCount-1;i>=0;i--){
     var c=parent.GetChild(i);
     if(c.name=="SignText") return c.GetComponent<TextMesh>(); }
   return null; }
  void RefreshWorld(){
   var d=SaveSystem.Data;
   if(ownedRoot)ownedRoot.SetActive(d.bizOwned);
   string nm=d.bizOwned?ShopName:"كشري الحارة";
   if(signOut)signOut.text=ArabicShaper.ShapeWorld(nm);
   if(signIn)signIn.text=ArabicShaper.ShapeWorld(nm);
   if(menuIn)menuIn.text=ArabicShaper.ShapeWorld(
     $"صغير {Price(0)} • كبير {Price(1)} • طاجن {Price(2)} • قصب {Price(3)}");
   for(int i=0;i<staffFigs.Count;i++)
     staffFigs[i].gameObject.SetActive(d.bizOwned&&i<d.bizStaff);
   for(int i=0;i<seated.Count;i++)
     seated[i].gameObject.SetActive(d.bizOwned&&i<2+d.bizUpSeat*2);
   for(int i=0;i<queue.Count;i++)
     queue[i].gameObject.SetActive(d.bizOwned&&i<QueueTarget()); }
  int QueueTarget(){ var f=Forecast(SaveSystem.Data.day);
   return Mathf.Clamp(2+f.customers/22,2,8); }
  // ---------- economy ----------
  public int Price(int i){ var d=SaveSystem.Data;
   int[] p={d.bizPrice0,d.bizPrice1,d.bizPrice2,d.bizPrice3};
   return p[Mathf.Clamp(i,0,3)]; }
  void SetPrice(int i,int v){ var d=SaveSystem.Data;
   v=Mathf.Clamp(v,10,150);
   if(i==0)d.bizPrice0=v; else if(i==1)d.bizPrice1=v;
   else if(i==2)d.bizPrice2=v; else d.bizPrice3=v; }
  public int UpgradeLevel(int i){ var d=SaveSystem.Data;
   int[] u={d.bizUpSeat,d.bizUpKitchen,d.bizUpSign,d.bizUpDelivery};
   return u[Mathf.Clamp(i,0,3)]; }
  public static int UpgradeCost(int lvl)=>lvl>=3?-1:900+lvl*1100;
  public struct DayForecast{ public int customers,sales,ingredients,wages,rent,profit; }
  public DayForecast Forecast(int day){
   var d=SaveSystem.Data;
   float avg=(Price(0)+Price(1)*1.4f+Price(2)*0.8f+Price(3)*0.9f)/4.1f;
   float fair=(FairPrice[0]+FairPrice[1]*1.4f+FairPrice[2]*0.8f+FairPrice[3]*0.9f)/4.1f;
   float priceFactor=Mathf.Clamp(Mathf.Pow(fair/Mathf.Max(1f,avg),2.6f),0.03f,1.5f); // p255 elastic demand: gouging empties the shop
   float capacity=20f+d.bizStaff*7f+d.bizUpSeat*6f+d.bizUpKitchen*4f
     +d.bizUpSign*5f+d.bizUpDelivery*6f+d.bizRep*3f;
   var rng=new System.Random(day*7919+255);
   float dayFactor=0.88f+(float)rng.NextDouble()*0.28f;
   int customers=Mathf.Max(0,Mathf.RoundToInt(capacity*priceFactor*dayFactor));
   int sales=Mathf.RoundToInt(customers*avg);
   int ingredients=Mathf.RoundToInt(sales*(0.46f-d.bizUpKitchen*0.03f));
   int wages=d.bizStaff*120, rent=550;
   return new DayForecast{customers=customers,sales=sales,
     ingredients=ingredients,wages=wages,rent=rent,
     profit=sales-ingredients-wages-rent}; }
  public bool BuyShop(){
   var d=SaveSystem.Data; if(d.bizOwned)return false;
   if(!EconomySystem.Spend(BuyPrice)){
     Toast($"المحل بـ{BuyPrice} ج.م، كمّل طلبات وارجع 💪"); Decline(); return false; }
   d.bizOwned=true; d.bizSettledDay=d.day; d.bizRep=Mathf.Max(d.bizRep,3f);
   EconomySystem.AddXp(60); SaveSystem.Save(); RefreshWorld(); RefreshPanel();
   Toast($"مبروك! {ShopName} بقى محلك 🍲👑 ظبط الأسعار والعمال من تاب «محلي»");
   if(AudioManager.I)AudioManager.I.Cash(); return true; }
  public bool SettleDay(bool announce=true){
   var d=SaveSystem.Data;
   if(!d.bizOwned||d.bizSettledDay>=d.day)return false;
   var f=Forecast(d.day); d.bizSettledDay=d.day;
   d.bizLastSales=f.sales; d.bizLastProfit=f.profit;
   d.bizCustomers+=f.customers; d.bizTotalProfit+=f.profit;
   if(f.profit>0)EconomySystem.Earn(f.profit,"koshary shop day");
   else if(f.profit<0){ int pay=Mathf.Min(d.money,-f.profit);
     if(pay>0)EconomySystem.Spend(pay); }
   float avg=(Price(0)+Price(1)+Price(2)+Price(3))/4f;
   d.bizRep=Mathf.Clamp(d.bizRep+(avg<=48f?0.15f:avg>=75f?-0.35f:-0.05f)
     +(f.profit>0?0.05f:-0.1f),1f,5f);
   SaveSystem.Save(); RefreshWorld(); RefreshPanel();
   if(announce)Toast(f.profit>=0
     ?$"حساب {ShopName} 🍲 زباين {f.customers} • مبيعات {f.sales} • صافي +{f.profit} ج.م"
     :$"حساب {ShopName} 😅 زباين {f.customers} • مبيعات {f.sales} • خسارة {f.profit} ج.م — راجع الأسعار");
   if(AudioManager.I){ if(f.profit>=0)AudioManager.I.Cash(); else AudioManager.I.Decline(); }
   return true; }
  public bool HireStaff(int delta){
   var d=SaveSystem.Data; if(!d.bizOwned)return false;
   int n=Mathf.Clamp(d.bizStaff+delta,1,6);
   if(n==d.bizStaff)return false;
   d.bizStaff=n; SaveSystem.Save(); RefreshWorld(); RefreshPanel();
   Toast(delta>0?$"وظفت عامل جديد 👨‍🍳 بقوا {n} (أجر {n*120} ج.م/يوم)"
                 :$"قللت العمال، بقوا {n}"); Click(); return true; }
  public bool BuyUpgrade(int i){
   var d=SaveSystem.Data; if(!d.bizOwned)return false;
   int lvl=UpgradeLevel(i), cost=UpgradeCost(lvl);
   if(cost<0){ Toast($"{UpgradeNames[i]} في أعلى مستوى 👑"); return false; }
   if(!EconomySystem.Spend(cost)){
     Toast($"ترقية {UpgradeNames[i]} بـ{cost} ج.م، كمّل شوية 💪"); Decline(); return false; }
   if(i==0)d.bizUpSeat++; else if(i==1)d.bizUpKitchen++;
   else if(i==2)d.bizUpSign++; else d.bizUpDelivery++;
   SaveSystem.Save(); RefreshWorld(); RefreshPanel();
   Toast($"طوّرت {UpgradeNames[i]} لمستوى {lvl+1} 🍲 -{cost} ج.م");
   if(AudioManager.I)AudioManager.I.Cash(); return true; }
  public bool ChangePrice(int i,int delta){
   if(!Owned)return false;
   SetPrice(i,Price(i)+delta); SaveSystem.Save();
   RefreshWorld(); RefreshPanel(); Click(); return true; }
  // delivery order FROM your own shop, through the normal job flow
  public Job SpawnOwnDelivery(){
   var d=SaveSystem.Data;
   if(!d.bizOwned||JobSystem.I==null)return null;
   if(JobSystem.I.Active!=null){ Toast("عندك طلب شغال، خلّصه الأول 🏍️"); return null; }
   Vector3[] spots={new Vector3(-39f,0,8.5f),new Vector3(39f,0,-8.5f),
     new Vector3(8.5f,0,-39f),new Vector3(-8.5f,0,39f),
     new Vector3(78f,0,8.5f),new Vector3(-78f,0,-8.5f)};
   string[] areas={"شارع السوق","عند الجامع الكبير","جنب المدرسة",
     "ميدان المحطة","حارة النجارين","عند الكوبري"};
   int k=Random.Range(0,spots.Length);
   float km=Vector3.Distance(Door,spots[k])/1000f;
   int pay=EconomySystem.RoundCash(Price(1)+25f+km*42f
     +d.bizUpDelivery*8f);
   var j=new Job{type=JobType.Food,pickup=Door+new Vector3(0,0,-2.5f),
     dropoff=spots[k],pickupName=ShopName,dropoffName=areas[k],
     customerName="زبون محلك",pay=pay,distanceKm=km,pickupKm=0.05f,
     waitSeconds=Mathf.Max(2f,7f-d.bizUpKitchen*1.5f),
     timeLimit=240f,timeLeft=240f,note="من محلك 🍲 — الكشري بالدقة والشطة",
     stops=new List<Vector3>{spots[k]},
     stopNames=new List<string>{areas[k]}};
   JobSystem.I.Offers.Insert(0,j);
   Toast($"طلب توصيل من {ShopName} 🍲 افتح الموبايل واقبله");
   Click(); return j; }
  // ---------- live loop ----------
  void Update(){
   var d=SaveSystem.Data;
   if(d.day!=lastDay){ // new day: settle yesterday's shop account
     if(d.bizOwned&&d.bizSettledDay<lastDay){ int keep=d.day;
       d.day=lastDay; SettleDay(); d.day=keep; SaveSystem.Save(); }
     lastDay=d.day; RefreshWorld(); }
   visT-=Time.deltaTime;
   if(visT<=0f){ visT=0.4f;
     Vector3 pp=player?player.transform.position:Vector3.zero;
     Vector3 cp=Camera.main?Camera.main.transform.position:pp;
     bool near=Vector3.Distance(pp,Door)<26f||Vector3.Distance(cp,Door)<26f
       ||Vector3.Distance(pp,Inside)<40f||Vector3.Distance(cp,Inside)<40f;
     if(root&&root.activeSelf!=near)root.SetActive(near);
     bool nearFig=Vector3.Distance(pp,Door)<15f||Vector3.Distance(cp,Door)<15f
       ||Vector3.Distance(pp,Inside)<30f||Vector3.Distance(cp,Inside)<30f;
     if(figRoot&&figRoot.activeSelf!=nearFig)figRoot.SetActive(nearFig); }
   if(!d.bizOwned||!root||!root.activeSelf)return;
   // queue shuffle: front customer gets served, everyone steps up
   serveT-=Time.deltaTime;
   float speed=1f+d.bizStaff*0.25f+d.bizUpKitchen*0.2f;
   if(serveT<=0f){ serveT=4.5f/speed; ServedLive++;
     var first=queue[0]; queue.RemoveAt(0); queue.Add(first);
     int target=QueueTarget();
     for(int i=0;i<queue.Count;i++)
       queue[i].gameObject.SetActive(i<target); }
   for(int i=0;i<queue.Count;i++){
     var q=queue[i]; if(!q.gameObject.activeSelf)continue;
     Vector3 goal=QueueSlot(i)+Vector3.up*(Mathf.Sin(Time.time*2.2f+i*1.3f)*0.03f);
     q.position=Vector3.Lerp(q.position,goal,Time.deltaTime*2.4f);
     q.rotation=Quaternion.Euler(0,Mathf.Sin(Time.time*0.9f+i)*7f,0); }
   for(int i=0;i<staffFigs.Count;i++) if(staffFigs[i].gameObject.activeSelf){
     var s=staffFigs[i];
     s.position=Inside+new Vector3(-2.6f+i*1.05f
       +Mathf.Sin(Time.time*1.6f+i*2f)*0.22f,0.9f,4.85f); } }
  public void DebugTick(float dt){ visT=0f; serveT-=dt; Update(); }
  void Toast(string m){ if(UI.Toast.I)UI.Toast.I.Show(m); }
  void Click(){ if(AudioManager.I)AudioManager.I.Click(); }
  void Decline(){ if(AudioManager.I)AudioManager.I.Decline(); }
  // ---------- management panel ----------
  void BuildPanel(){
   Canvas rootCanvas=null;
   foreach(var cv in FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))
     if(cv.name=="Canvas"){ rootCanvas=cv; break; }
   if(!rootCanvas)return;
   panel=new GameObject("KosharyBizPanel");
   panel.transform.SetParent(rootCanvas.transform,false);
   var rt=panel.AddComponent<RectTransform>();
   rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f); rt.sizeDelta=new Vector2(760,690);
   var img=panel.AddComponent<Image>(); img.sprite=Bootstrap.RoundedSprite;
   img.type=Image.Type.Sliced; img.color=Bootstrap.BrandNavy;
   Bootstrap.PanelOutline(panel); Bootstrap.AccentStrip(panel.transform,7f);
   Bootstrap.PanelCanvas(panel,55);
   Bootstrap.ArtBanner(panel.transform,"phone-orders-banner",
     new Vector2(.5f,1f),new Vector2(0,-64),new Vector2(724,96),.95f,.42f);
   titleText=Bootstrap.Txt(panel.transform,"محلي 🍲",34,
     new Vector2(.5f,1f),new Vector2(0,-64),Bootstrap.BrandCream);
   titleText.font=Bootstrap.DisplayFont;
   titleText.rectTransform.sizeDelta=new Vector2(700,52);
   statsText=Bootstrap.Txt(panel.transform,"",20,
     new Vector2(.5f,1f),new Vector2(0,-138),Bootstrap.BrandCream);
   statsText.rectTransform.sizeDelta=new Vector2(724,64);
   statsText.lineSpacing=1.1f;
   // menu price rows
   for(int i=0;i<4;i++){ int idx=i; float y=-192f-i*50f;
     var lbl=Bootstrap.Txt(panel.transform,Items[i],21,
       new Vector2(.5f,1f),new Vector2(215f,y),Bootstrap.BrandCream);
     lbl.rectTransform.sizeDelta=new Vector2(220,44);
     lbl.alignment=Loc.English?TextAnchor.MiddleLeft:TextAnchor.MiddleRight;
     priceTexts[i]=Bootstrap.Txt(panel.transform,"",22,
       new Vector2(.5f,1f),new Vector2(40f,y),new Color(1f,.75f,.4f));
     priceTexts[i].rectTransform.sizeDelta=new Vector2(150,44);
     MkBtn(panel.transform,"-5",new Vector2(.5f,1f),new Vector2(-95f,y),
       new Vector2(78,44),Bootstrap.BrandNavySoft,()=>ChangePrice(idx,-5));
     MkBtn(panel.transform,"+5",new Vector2(.5f,1f),new Vector2(-185f,y),
       new Vector2(78,44),Orange,()=>ChangePrice(idx,5)); }
   // staff row
   float sy=-400f;
   var sl=Bootstrap.Txt(panel.transform,"العمال 👨‍🍳",21,
     new Vector2(.5f,1f),new Vector2(215f,sy),Bootstrap.BrandCream);
   sl.rectTransform.sizeDelta=new Vector2(220,44);
   sl.alignment=Loc.English?TextAnchor.MiddleLeft:TextAnchor.MiddleRight;
   staffText=Bootstrap.Txt(panel.transform,"",22,
     new Vector2(.5f,1f),new Vector2(40f,sy),new Color(1f,.75f,.4f));
   staffText.rectTransform.sizeDelta=new Vector2(150,44);
   MkBtn(panel.transform,"قلّل",new Vector2(.5f,1f),new Vector2(-95f,sy),
     new Vector2(78,44),Bootstrap.BrandNavySoft,()=>HireStaff(-1));
   MkBtn(panel.transform,"وظّف",new Vector2(.5f,1f),new Vector2(-185f,sy),
     new Vector2(78,44),Orange,()=>HireStaff(1));
   // upgrade buttons 2x2
   for(int i=0;i<4;i++){ int idx=i;
     float x=(i%2==0)?182f:-182f, y=sy-56f-(i/2)*54f;
     var b=MkBtn(panel.transform,UpgradeNames[i],new Vector2(.5f,1f),
       new Vector2(x,y),new Vector2(348,48),Bootstrap.BrandNavySoft,
       ()=>BuyUpgrade(idx));
     upTexts[i]=b.GetComponentInChildren<Text>(); }
   forecastText=Bootstrap.Txt(panel.transform,"",19,
     new Vector2(.5f,0f),new Vector2(0,122),new Color(.75f,.95f,.8f));
   forecastText.rectTransform.sizeDelta=new Vector2(724,36);
   buyBtnGo=MkBtn(panel.transform,$"اشتري المحل بـ{BuyPrice} ج.م 🍲",
     new Vector2(.5f,0f),new Vector2(0,64),new Vector2(430,56),Orange,
     ()=>BuyShop()).gameObject;
   settleBtnGo=MkBtn(panel.transform,"اقفل حساب اليوم 💰",
     new Vector2(.5f,0f),new Vector2(185f,64),new Vector2(330,56),Green,
     ()=>{ if(!SettleDay())Toast("حساب النهاردة اتقفل خلاص 🍲"); }).gameObject;
   deliverBtnGo=MkBtn(panel.transform,"طلب توصيل من محلي 🏍️",
     new Vector2(.5f,0f),new Vector2(-185f,64),new Vector2(330,56),Orange,
     ()=>{ if(SpawnOwnDelivery()!=null)Close(); }).gameObject;
   MkBtn(panel.transform,"اقفل ✕",new Vector2(1f,1f),new Vector2(-62,-30),
     new Vector2(104,44),new Color(.62f,.16f,.16f,1f),Close);
   panel.SetActive(false); }
  Button MkBtn(Transform parent,string label,Vector2 anchor,Vector2 pos,
      Vector2 size,Color col,System.Action act){
   var b=Bootstrap.Btn(parent,label,anchor,pos,size,col);
   var lbl=b.GetComponentInChildren<Text>();
   if(lbl){ Bootstrap.SetLabelSize(lbl,20);
     lbl.rectTransform.sizeDelta=new Vector2(size.x-12f,size.y); }
   b.onClick.AddListener(()=>act()); return b; }
  public void Open(){ if(!panel)return; Bootstrap.PanelCanvas(panel,55);
   panel.SetActive(true); panel.transform.SetAsLastSibling(); RefreshPanel(); }
  public void Close(){ if(panel)panel.SetActive(false); }
  public void RefreshPanel(){
   if(!panel)return; var d=SaveSystem.Data; var f=Forecast(d.day);
   if(titleText)titleText.text=ArabicShaper.Shape(
     d.bizOwned?ShopName+" 🍲":"محل الكشري للبيع 🍲");
   if(statsText)statsText.text=ArabicShaper.Shape(d.bizOwned
     ?$"معاك {d.money} ج.م • سمعة المحل ★{d.bizRep:0.0} • زباين لحد دلوقتي {d.bizCustomers}\n"
      +$"آخر يوم: مبيعات {d.bizLastSales} • صافي {d.bizLastProfit} ج.م • إجمالي أرباح المحل {d.bizTotalProfit} ج.م"
     :$"معاك {d.money} ج.م • المحل بـ{BuyPrice} ج.م\n"
      +"اشتريه وظبط الأسعار والعمال والترقيات، وكل يوم حسابه بيوصلك مكسب أو خسارة");
   for(int i=0;i<4;i++) if(priceTexts[i])
     priceTexts[i].text=ArabicShaper.Shape($"{Price(i)} ج.م");
   if(staffText)staffText.text=ArabicShaper.Shape(
     $"{d.bizStaff} • {d.bizStaff*120} ج/يوم");
   for(int i=0;i<4;i++) if(upTexts[i]){
     int lvl=UpgradeLevel(i),cost=UpgradeCost(lvl);
     upTexts[i].text=ArabicShaper.Shape(cost<0
       ?$"{UpgradeNames[i]} ★{lvl} أعلى مستوى"
       :$"{UpgradeNames[i]} ★{lvl} • ترقية {cost} ج.م"); }
   if(forecastText)forecastText.text=ArabicShaper.Shape(
     $"توقع النهاردة: زباين ~{f.customers} • مبيعات ~{f.sales} • خامات {f.ingredients} • أجور {f.wages} • إيجار {f.rent} • صافي ~{f.profit} ج.م");
   if(buyBtnGo)buyBtnGo.SetActive(!d.bizOwned);
   if(settleBtnGo)settleBtnGo.SetActive(d.bizOwned);
   if(deliverBtnGo)deliverBtnGo.SetActive(d.bizOwned); }
 }
}
