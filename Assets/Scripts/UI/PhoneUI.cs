using System.Collections.Generic; using System.Linq;
using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Jobs; using OjolEgypt.Systems;
namespace OjolEgypt.UI {
 // In-game phone (phase 16C offer clarity + fit): every card answers
 // the accept/decline decision at a glance, RTL, right-aligned text
 // with accept/decline stacked on the left as 44px-tall targets:
 //   line 1 (larger): icon + type • pickup shop ← customer (+ ★ best)
 //   line 2: dropoff area • ride-to-pickup distance • delivery distance
 //   line 3: pay • estimated NET • net per km • delivery timer • pickup
 //           wait • offer tags or customer note, plus an expiry warning
 //           when the offer is about to rotate.
 // Offers sort chain-first, then best net-per-km, so the top card is
 // usually the right tap. Panel and card heights are computed from
 // the effective canvas size on every Refresh, so all 5 rush-hour
 // offers fit without spilling in landscape AND portrait (phase15
 // fixed 600x600/88px cards overflowed both). While a job is active
 // accept is disabled ("مشغول") instead of silently doing nothing.
 // Bootstrap owns the prefab/panel; Refresh() restyles the clones.
 // Each line is shaped separately so the rich-text size tag on line 1
 // never passes through the Arabic shaper.
 public class PhoneUI : MonoBehaviour {
  public GameObject panel; public Transform listRoot; public GameObject offerPrefab;
  Text subHeader; GameObject headerArt; Button cancelBtn; // p218/p222
  // p249 HUGE phone redesign: real delivery-app phone (frame, notch,
  // status bar, map header+route, online toggle, earnings strip,
  // bottom nav طلبات/أرباح/حسابي, AI thumb on every offer card).
  Text statusText, earnText, routeText; Button onlineBtn; Button[] navBtns=new Button[22]; // p281 +Egypt Passport tab
  GameObject screenBg, notch; int tab249; bool online249=true;
  public bool Online249=>online249; public int Tab249=>tab249;
  // p277 HUGE phone v2: 20 tabs grouped شغل/فلوس/أماكن/حسابي +
  // home (favorites+recent) + search. Bottom nav = الرئيسية + 4
  // categories (big targets); tabs become large tiles in home/
  // category/search grids. Every old panel stays reachable.
  Button[] catBtns277=new Button[5]; Button[] catCard277=new Button[4];
  Button[] favBtns277=new Button[22]; InputField search277;
  Text favLbl277,recentLbl277,gridLbl277;
  int view277,cat277=-1; string query277=""; // 0 content 1 home 2 cat 3 search
  readonly HashSet<int> fav277=new HashSet<int>();
  readonly List<int> recent277=new List<int>(); bool prefs277;
  public int View277=>view277; public int Cat277=>cat277;
  public int FavCount277{get{LoadPrefs277();return fav277.Count;}}
  public int RecentCount277{get{LoadPrefs277();return recent277.Count;}}
  static readonly int[][] Cats277={new[]{0,3,4,7},new[]{1,6,8},
    new[]{5,12,13,14,15,16,17,18,19,20,21},new[]{2,9,10,11}}; // شغل فلوس أماكن حسابي
  static readonly string[] CatNames277={"شغل","فلوس","أماكن","حسابي"};
  static readonly string[] Keys277={"طلبات jobs orders","أرباح earnings money",
   "حسابي account profile","محلي shop koshary","خطي microbus line",
   "خريطة map city","دوري league rivals","شركتي company","فيلتي villa home",
   "الفرح wedding","رمضان ramadan","السنة new year","منتجع resort sea",
   "اسكندرية alexandria","الأقصر luxor","أسوان aswan","سيوة siwa",
   "دهب dahab dive snorkel","كاترين saint catherine mountain monastery camel sunrise",
   "الفيوم fayoum wadi rayan waterfalls boat sandboard pottery",
   "الصحراء البيضاء white desert chalk mushroom crystal camp safari stars",
   "جوازي جواز مصر أختام جولة passport egypt stamps tour landmarks"};
  void LoadPrefs277(){ if(prefs277)return; prefs277=true;
    string f=PlayerPrefs.GetString("ojol.phone.fav277","");
    if(f.Length==0){ fav277.UnionWith(new[]{0,1,5,2}); }
    else foreach(var x in f.Split(',')) if(int.TryParse(x,out int v)&&v>=0&&v<22)fav277.Add(v);
    foreach(var x in PlayerPrefs.GetString("ojol.phone.recent277","").Split(','))
      if(int.TryParse(x,out int v)&&v>=0&&v<22&&!recent277.Contains(v))recent277.Add(v); }
  void SavePrefs277(){ PlayerPrefs.SetString("ojol.phone.fav277",
      string.Join(",",fav277.OrderBy(x=>x)));
    PlayerPrefs.SetString("ojol.phone.recent277",string.Join(",",recent277));
    PlayerPrefs.Save(); }
  public bool IsFav277(int i){LoadPrefs277();return fav277.Contains(i);}
  public void ToggleFav277(int i){LoadPrefs277();
    if(!fav277.Remove(i))fav277.Add(i); SavePrefs277(); Refresh();}
  public List<int> SearchResults277(){ string q=(query277??"").Trim().ToLowerInvariant();
    var r=new List<int>(); if(q.Length==0)return r;
    for(int i=0;i<22;i++) if(Keys277[i].ToLowerInvariant().Contains(q))r.Add(i);
    return r; }
  public void OpenHome277(){view277=1;cat277=-1;query277="";
    if(search277)search277.SetTextWithoutNotify(""); Refresh();}
  public void OpenCategory277(int c){view277=2;cat277=Mathf.Clamp(c,0,3);
    query277=""; if(search277)search277.SetTextWithoutNotify(""); Refresh();}
  public void SetSearch277(string q){query277=q??"";
    if(search277)search277.SetTextWithoutNotify(query277);
    view277=query277.Trim().Length>0?3:1; Refresh();}
  public void OpenTab277(int idx){ LoadPrefs277();
    recent277.Remove(idx); recent277.Insert(0,idx);
    if(recent277.Count>6)recent277.RemoveRange(6,recent277.Count-6);
    SavePrefs277();
    if(AudioManager.I)AudioManager.I.Click();
    System.Action open=null;
    if(idx==3&&KosharyBusiness.I)open=()=>KosharyBusiness.I.Open();
    else if(idx==4&&MicrobusMode.I)open=()=>MicrobusMode.I.Open();
    else if(idx==5&&CityMap.I)open=()=>CityMap.I.Open();
    else if(idx==7&&DeliveryCompany.I)open=()=>DeliveryCompany.I.Open();
    else if(idx==8&&Villa.I)open=()=>Villa.I.Open();
    else if(idx==9&&WeddingParty.I)open=()=>WeddingParty.I.Open();
    else if(idx==10&&RamadanFestival.I)open=()=>RamadanFestival.I.Open();
    else if(idx==11&&NewYearFestival.I)open=()=>NewYearFestival.I.Open();
    else if(idx==12&&RedSeaResort.I)open=()=>RedSeaResort.I.Open();
    else if(idx==13&&Alexandria.I)open=()=>Alexandria.I.Open();
    else if(idx==14&&Luxor.I)open=()=>Luxor.I.Open();
    else if(idx==15&&Aswan.I)open=()=>Aswan.I.Open();
    else if(idx==16&&Siwa.I)open=()=>Siwa.I.Open();
    else if(idx==17&&Dahab.I)open=()=>Dahab.I.Open();
    else if(idx==18&&SaintCatherine.I)open=()=>SaintCatherine.I.Open();
    else if(idx==19&&Fayoum.I)open=()=>Fayoum.I.Open();
    else if(idx==20&&WhiteDesert.I)open=()=>WhiteDesert.I.Open();
    else if(idx==21&&EgyptPassport.I)open=()=>EgyptPassport.I.Open();
    if(open!=null){ if(panel)panel.SetActive(false); open(); return; }
    tab249=idx; view277=0; Refresh(); }
  float panelW=600f, panelH=640f;
  void OnEnable(){ Refresh(); }
  public void Toggle(){ if(!panel) return; Bootstrap.PanelCanvas(panel);
    panel.SetActive(!panel.activeSelf); if(panel.activeSelf) panel.transform.SetAsLastSibling(); // p199 phone above HUD cards
    if(panel.activeSelf) Refresh(); }

  void Layout(){
    if(!panel||!listRoot) return;
    Vector2 s=HUD.CanvasSize(panel.transform);
    bool portrait249=s.x<s.y;
    panelW=Mathf.Min(portrait249?460f:700f,s.x-16f); // p249 phone-shaped
    // p235: panel height follows the offers (was fixed 640: one offer
    // left a huge empty navy slab, phase234-phone). 0=art+line, else
    // header 106 + cards + close row 58.
    int nOffers=JobSystem.I?JobSystem.I.Offers.Count:0;
    float wantH=view277!=0?640f:nOffers==0?560f:300f+nOffers*150f+(nOffers-1)*8f; // p277 grids need full phone
    panelH=Mathf.Min(Mathf.Min(640f,Mathf.Max(560f,wantH)),Mathf.Max(420f,s.y-20f));
    var prt=panel.GetComponent<RectTransform>();
    prt.anchorMin=prt.anchorMax=new Vector2(.5f,.5f);
    prt.sizeDelta=new Vector2(panelW,panelH);
    prt.anchoredPosition=Vector2.zero;
    prt.localScale=Vector3.one;
    var lrt=listRoot as RectTransform;
    if(lrt){ lrt.offsetMin=new Vector2(18f,118f);
             lrt.offsetMax=new Vector2(-18f,-204f); } // p249 status+map+earn / nav+close
    var vlg=listRoot.GetComponent<VerticalLayoutGroup>();
    if(vlg){ vlg.spacing=8f; vlg.childForceExpandHeight=false;
             vlg.childForceExpandWidth=true; }
    if(!screenBg){ screenBg=new GameObject("PhoneScreen249");
      screenBg.transform.SetParent(panel.transform,false);
      var simg=screenBg.AddComponent<Image>(); simg.sprite=Bootstrap.RoundedSprite;
      simg.type=Image.Type.Sliced; simg.color=new Color(.98f,.95f,.89f,1f);
      simg.raycastTarget=false; screenBg.transform.SetAsFirstSibling(); }
    { var srt=screenBg.GetComponent<RectTransform>();
      srt.anchorMin=srt.anchorMax=new Vector2(.5f,.5f);
      srt.anchoredPosition=Vector2.zero;
      srt.sizeDelta=new Vector2(panelW-16f,panelH-16f); }
    if(!headerArt){ headerArt=Bootstrap.ArtBanner(panel.transform,"phone-orders-banner",
        new Vector2(.5f,1f),new Vector2(0f,-86f),new Vector2(panelW-32f,92f),.98f,.30f); // p249 map header
      headerArt.transform.SetSiblingIndex(1); }
    { var hrt=headerArt.GetComponent<RectTransform>();
      hrt.anchoredPosition=new Vector2(0f,-86f);
      hrt.sizeDelta=new Vector2(panelW-32f,92f); }
    if(!notch){ notch=new GameObject("PhoneNotch249");
      notch.transform.SetParent(panel.transform,false);
      var nimg=notch.AddComponent<Image>(); nimg.sprite=Bootstrap.RoundedSprite;
      nimg.type=Image.Type.Sliced; nimg.color=new Color(.02f,.03f,.06f,1f);
      nimg.raycastTarget=false; }
    { var nrt=notch.GetComponent<RectTransform>();
      nrt.anchorMin=nrt.anchorMax=new Vector2(.5f,1f);
      nrt.anchoredPosition=new Vector2(0f,-14f); nrt.sizeDelta=new Vector2(110f,20f);
      notch.transform.SetAsLastSibling(); }
    if(!statusText){ statusText=Bootstrap.Txt(panel.transform,"",15,
        new Vector2(.5f,1f),new Vector2(0f,-14f),new Color(.07f,.11f,.22f));
      statusText.name="PhoneStatus249"; statusText.raycastTarget=false; }
    { var d249=SaveSystem.Data; int h249=(int)d249.dayTime;
      int m249=(int)((d249.dayTime-h249)*60);
      statusText.text=ArabicShaper.Shape($"وصّلها  {h249:00}:{m249:00}   بطارية {Mathf.Clamp01(d249.stamina/100f)*100f:0}%  ▂▄▆");
      statusText.rectTransform.anchoredPosition=new Vector2(-(panelW/4f+30f),-14f);
      statusText.rectTransform.sizeDelta=new Vector2(panelW/2f-70f,22f); }
    if(!routeText){ routeText=Bootstrap.Txt(panel.transform,"",16,
        new Vector2(.5f,1f),new Vector2(0f,-112f),Color.white);
      routeText.name="PhoneRoute249"; routeText.raycastTarget=false; }
    routeText.text=ArabicShaper.Shape(view277==1?"كل حاجة في مكانها يا كابتن"
       :view277==2?CatNames277[Mathf.Clamp(cat277,0,3)]+" — اختار اللي عايزه"
       :view277==3?"نتايج البحث"
       :tab249==1?"أرباحك وطلباتك النهاردة"
       :tab249==6?"دوري الكباتن الأسبوعي"
      :tab249==2?"حساب الكابتن ومستواك":"● إنت هنا  ←  طلبات قريبة منك  ←  الزبون");
    routeText.rectTransform.anchoredPosition=new Vector2(0f,-112f);
    routeText.rectTransform.sizeDelta=new Vector2(panelW-48f,24f);
    if(!onlineBtn){ onlineBtn=Bootstrap.Btn(panel.transform,"متصل ●",
        new Vector2(.5f,1f),new Vector2(0f,-152f),new Vector2(190f,44f),
        new Color(.10f,.62f,.30f,1f));
      onlineBtn.name="OnlineToggle249";
      onlineBtn.onClick.AddListener(()=>{ online249=!online249;
        if(AudioManager.I) AudioManager.I.Click(); Refresh(); }); }
    { var ort=onlineBtn.GetComponent<RectTransform>();
      ort.anchorMin=ort.anchorMax=new Vector2(.5f,1f);
      ort.anchoredPosition=new Vector2(panelW/2f-118f,-152f);
      ort.sizeDelta=new Vector2(190f,44f);
      var oimg=onlineBtn.GetComponent<Image>();
      if(oimg) oimg.color=online249?new Color(.10f,.62f,.30f,1f)
                                   :new Color(.45f,.48f,.52f,1f);
      var olbl=onlineBtn.GetComponentInChildren<Text>();
      if(olbl){ olbl.text=ArabicShaper.Shape(online249?"متصل ● جاهز":"غير متصل ○");
        Bootstrap.SetLabelSize(olbl,19);
        olbl.rectTransform.sizeDelta=new Vector2(190f,44f); } }
    if(!earnText){ earnText=Bootstrap.Txt(panel.transform,"",17,
        new Vector2(.5f,1f),new Vector2(0f,-152f),new Color(.07f,.11f,.22f));
      earnText.name="PhoneEarnings249"; earnText.raycastTarget=false; }
    { var d249=SaveSystem.Data;
      earnText.text=ArabicShaper.Shape(
        $"معاك {d249.money} ج.م • {d249.jobsDone} طلب • ★{d249.rating:0.00}");
      earnText.rectTransform.anchoredPosition=new Vector2(-(panelW/2f-150f),-152f);
      earnText.rectTransform.sizeDelta=new Vector2(panelW-300f,44f); }
    LoadPrefs277();
    string[] nav249={"☎ طلبات","★ أرباح","☺ حسابي","🍲 محلي","🚐 خطي","🗺 خريطة","🏆 دوري","🏢 شركتي","🏡 فيلتي","💒 الفرح","🌙 رمضان","🎆 السنة","🏖 منتجع","🚋 اسكندرية","🎈 الأقصر","⛵ أسوان","🌴 سيوة","🤿 دهب","⛰️ كاترين","🌊 الفيوم","🏜️ البيضاء","🛂 جوازي"};
    for(int ni=0;ni<22;ni++){ int idx=ni;
      if(!navBtns[ni]){ navBtns[ni]=Bootstrap.Btn(panel.transform,nav249[ni],
          new Vector2(.5f,1f),new Vector2(0f,-300f),new Vector2(150f,64f),
          Bootstrap.BrandNavySoft);
        navBtns[ni].name="PhoneNav249_"+ni;
        navBtns[ni].onClick.AddListener(()=>OpenTab277(idx));
        // p277 favorite star on tile corner
        var fb=Bootstrap.Btn(navBtns[ni].transform,"★",new Vector2(1f,1f),
          new Vector2(-16f,-16f),new Vector2(32f,32f),
          new Color(.96f,.62f,.10f,1f));
        fb.name="PhoneFav277_"+ni;
        fb.onClick.AddListener(()=>ToggleFav277(idx));
        favBtns277[ni]=fb; }
      navBtns[ni].gameObject.SetActive(false); }
    // p277 bottom nav: الرئيسية + 4 categories, big targets
    string[] catNav277={"⌂ الرئيسية","☎ شغل","★ فلوس","🗺 أماكن","☺ حسابي"};
    for(int ci=0;ci<5;ci++){ int c=ci;
      if(!catBtns277[ci]){ catBtns277[ci]=Bootstrap.Btn(panel.transform,catNav277[ci],
          new Vector2(.5f,0f),new Vector2(0f,86f),new Vector2(120f,50f),
          Bootstrap.BrandNavySoft);
        catBtns277[ci].name="PhoneCat277_"+ci;
        catBtns277[ci].onClick.AddListener(()=>{ if(AudioManager.I)AudioManager.I.Click();
          if(c==0)OpenHome277(); else OpenCategory277(c-1); }); }
      float cw277=(panelW-56f)/5f;
      var crt277=catBtns277[ci].GetComponent<RectTransform>();
      crt277.anchorMin=crt277.anchorMax=new Vector2(.5f,0f);
      float order277=Loc.English?ci:(4-ci); // RTL: home at right
      crt277.anchoredPosition=new Vector2((order277-2f)*(cw277+6f),86f);
      crt277.sizeDelta=new Vector2(cw277,50f);
      bool on277=(ci==0&&view277==1)||(ci>0&&view277==2&&cat277==ci-1);
      var cimg277=catBtns277[ci].GetComponent<Image>();
      if(cimg277)cimg277.color=on277?Bootstrap.BrandOrange:Bootstrap.BrandNavySoft;
      var clbl277=catBtns277[ci].GetComponentInChildren<Text>();
      if(clbl277){ clbl277.text=ArabicShaper.Shape(catNav277[ci]);
        Bootstrap.SetLabelSize(clbl277,19);
        clbl277.rectTransform.sizeDelta=new Vector2(cw277,50f); } }
    // p277 search field (home/category/search views)
    if(!search277){ var sgo=new GameObject("PhoneSearch277");
      sgo.transform.SetParent(panel.transform,false);
      var simg2=sgo.AddComponent<Image>(); simg2.sprite=Bootstrap.RoundedSprite;
      simg2.type=Image.Type.Sliced; simg2.color=Color.white;
      search277=sgo.AddComponent<InputField>();
      var stxt=Bootstrap.Txt(sgo.transform,"",19,new Vector2(.5f,.5f),
        Vector2.zero,new Color(.07f,.11f,.22f));
      stxt.alignment=Loc.English?TextAnchor.MiddleLeft:TextAnchor.MiddleRight;
      stxt.raycastTarget=false;
      var sph=Bootstrap.Txt(sgo.transform,"🔍 دور على أي حاجة…",18,
        new Vector2(.5f,.5f),Vector2.zero,new Color(.45f,.48f,.52f));
      sph.alignment=Loc.English?TextAnchor.MiddleLeft:TextAnchor.MiddleRight;
      sph.raycastTarget=false;
      search277.textComponent=stxt; search277.placeholder=sph;
      search277.onValueChanged.AddListener(q=>{ query277=q;
        int nv=(q??"").Trim().Length>0?3:1;
        if(nv!=view277){ view277=nv; Refresh(); }
        else if(view277==3) Refresh(); }); }
    { var srt2=search277.GetComponent<RectTransform>();
      srt2.anchorMin=srt2.anchorMax=new Vector2(.5f,1f);
      srt2.anchoredPosition=new Vector2(0f,-188f);
      srt2.sizeDelta=new Vector2(panelW-48f,42f);
      search277.gameObject.SetActive(view277!=0);
      foreach(var tx277 in search277.GetComponentsInChildren<Text>(true)){
        tx277.rectTransform.sizeDelta=new Vector2(panelW-80f,42f);
        tx277.alignment=Loc.English?TextAnchor.MiddleLeft:TextAnchor.MiddleRight;
        Bootstrap.SetLabelSize(tx277,19); }
      if(search277.placeholder is Text ph277)
        ph277.text=ArabicShaper.Shape("🔍 دور على أي حاجة…"); }
    // p277 section labels
    System.Func<string,Text> MkLbl277=name=>{
      var t=Bootstrap.Txt(panel.transform,"",19,new Vector2(.5f,1f),
        Vector2.zero,new Color(.07f,.11f,.22f));
      t.name=name; t.raycastTarget=false;
      t.alignment=Loc.English?TextAnchor.MiddleLeft:TextAnchor.MiddleRight;
      t.font=Bootstrap.DisplayFont; return t; };
    if(!favLbl277)favLbl277=MkLbl277("PhoneFavLbl277");
    if(!recentLbl277)recentLbl277=MkLbl277("PhoneRecentLbl277");
    if(!gridLbl277)gridLbl277=MkLbl277("PhoneGridLbl277");
    favLbl277.text=ArabicShaper.Shape("★ المفضلة");
    recentLbl277.text=ArabicShaper.Shape("◷ الأخيرة");
    foreach(var lb277 in new[]{favLbl277,recentLbl277,gridLbl277}){
      lb277.rectTransform.anchorMin=lb277.rectTransform.anchorMax=new Vector2(.5f,1f);
      lb277.rectTransform.sizeDelta=new Vector2(panelW-56f,36f);
      lb277.alignment=Loc.English?TextAnchor.MiddleLeft:TextAnchor.MiddleRight;
      Bootstrap.SetLabelSize(lb277,19); }
    favLbl277.gameObject.SetActive(view277==1);
    recentLbl277.gameObject.SetActive(view277==1);
    gridLbl277.gameObject.SetActive(view277==2||view277==3);
    favLbl277.rectTransform.anchoredPosition=new Vector2(0f,-228f);
    recentLbl277.rectTransform.anchoredPosition=new Vector2(0f,-322f);
    gridLbl277.rectTransform.anchoredPosition=new Vector2(0f,-228f);
    // p277 tile grids
    System.Action<System.Collections.Generic.List<int>,float,int,float> Grid277=
      (idxs,topY,cols,tileH)=>{
      float tw=(panelW-48f-(cols-1)*10f)/cols;
      for(int k=0;k<idxs.Count;k++){ int idx=idxs[k];
        var b=navBtns[idx]; b.gameObject.SetActive(true);
        int col=k%cols,row=k/cols;
        float xoff=(col-(cols-1)/2f)*(tw+10f);
        if(!Loc.English)xoff=-xoff; // RTL first tile at right
        var rt=b.GetComponent<RectTransform>();
        rt.anchorMin=rt.anchorMax=new Vector2(.5f,1f);
        rt.anchoredPosition=new Vector2(xoff,topY-row*(tileH+10f));
        rt.sizeDelta=new Vector2(tw,tileH);
        var img=b.GetComponent<Image>();
        if(img)img.color=tab249==idx&&view277==0?Bootstrap.BrandOrange
          :new Color(.13f,.22f,.40f,1f);
        var lbl=b.GetComponentInChildren<Text>();
        if(lbl){ lbl.text=ArabicShaper.Shape(nav249[idx]);
          Bootstrap.SetLabelSize(lbl,20);
          lbl.rectTransform.sizeDelta=new Vector2(tw-8f,tileH); }
        if(favBtns277[idx]){ var frt=favBtns277[idx].GetComponent<RectTransform>();
          frt.anchorMin=frt.anchorMax=new Vector2(Loc.English?1f:0f,1f);
          frt.anchoredPosition=new Vector2(Loc.English?-16f:16f,-16f);
          frt.sizeDelta=new Vector2(32f,32f);
          var fimg=favBtns277[idx].GetComponent<Image>();
          if(fimg)fimg.color=fav277.Contains(idx)
            ?new Color(.96f,.62f,.10f,1f):new Color(.55f,.58f,.62f,.85f);
          var flbl=favBtns277[idx].GetComponentInChildren<Text>();
          if(flbl){ flbl.text=fav277.Contains(idx)?"★":"☆";
            Bootstrap.SetLabelSize(flbl,18);
            flbl.rectTransform.sizeDelta=new Vector2(32f,32f); } } } };
    if(view277==1){ // home: favorites + recent + category cards
      var favs=new System.Collections.Generic.List<int>();
      foreach(int i in fav277.OrderBy(x=>x)) if(favs.Count<4)favs.Add(i);
      if(favs.Count==0)favs.AddRange(new[]{0,1,5,2});
      Grid277(favs,-272f,4,62f);
      var rec=new System.Collections.Generic.List<int>();
      foreach(int i in recent277) if(rec.Count<4&&!favs.Contains(i))rec.Add(i);
      foreach(int i in new[]{3,13,17,12}) if(rec.Count<4&&!favs.Contains(i)&&!rec.Contains(i))rec.Add(i);
      Grid277(rec,-366f,4,62f);
      gridLbl277.gameObject.SetActive(true);
      gridLbl277.text=ArabicShaper.Shape("الفئات");
      gridLbl277.rectTransform.anchoredPosition=new Vector2(0f,-416f);
      for(int ci=0;ci<4;ci++){ int c=ci;
        if(!catCard277[ci]){ catCard277[ci]=Bootstrap.Btn(panel.transform,
            CatNames277[ci]+"  ("+Cats277[ci].Length+")",new Vector2(.5f,1f),
            Vector2.zero,new Vector2(150f,54f),Bootstrap.BrandOrange);
          catCard277[ci].name="PhoneCatCard277_"+ci;
          catCard277[ci].onClick.AddListener(()=>OpenCategory277(c)); }
        catCard277[ci].gameObject.SetActive(true);
        float tw2=(panelW-58f)/4f;
        var rt2=catCard277[ci].GetComponent<RectTransform>();
        rt2.anchorMin=rt2.anchorMax=new Vector2(.5f,1f);
        float xo=(ci-1.5f)*(tw2+10f); if(!Loc.English)xo=-xo;
        rt2.anchoredPosition=new Vector2(xo,-458f);
        rt2.sizeDelta=new Vector2(tw2,54f);
        var l2=catCard277[ci].GetComponentInChildren<Text>();
        if(l2){ l2.text=ArabicShaper.Shape(CatNames277[ci]+"  ("+Cats277[ci].Length+")");
          Bootstrap.SetLabelSize(l2,19);
          l2.rectTransform.sizeDelta=new Vector2(tw2-6f,54f); } }
    } else {
      for(int ci=0;ci<4;ci++) if(catCard277[ci])
        catCard277[ci].gameObject.SetActive(false);
      if(view277==2){ var idxs=new System.Collections.Generic.List<int>(
          Cats277[Mathf.Clamp(cat277,0,3)]);
        gridLbl277.text=ArabicShaper.Shape(
          CatNames277[Mathf.Clamp(cat277,0,3)]+"  ("+idxs.Count+")");
        Grid277(idxs,-270f,idxs.Count>9?4:3,idxs.Count>9?52f:idxs.Count>7?46f:70f); } // p280 10 place tiles 4 cols fit above bottom nav
      else if(view277==3){ var res=SearchResults277();
        gridLbl277.text=ArabicShaper.Shape(res.Count>0
          ?"لقينا "+res.Count:"مفيش حاجة بالاسم ده");
        Grid277(res,-272f,4,52f); } }
    // title (Bootstrap's) + sorting hint under it, close button below
    foreach(var t in panel.GetComponentsInChildren<Text>(true)){
      if(t.transform.parent!=panel.transform) continue;
      if(t==subHeader||t==statusText||t==routeText||t==earnText||t==favLbl277||t==recentLbl277||t==gridLbl277) continue; // p277 labels keep own slots
      t.rectTransform.anchorMin=t.rectTransform.anchorMax=new Vector2(.5f,1f);
      t.rectTransform.anchoredPosition=new Vector2(0f,-62f);
      t.rectTransform.sizeDelta=new Vector2(panelW-32f,38f);
      t.fontSize=28; t.font=Bootstrap.DisplayFont; t.color=Bootstrap.BrandCream; t.raycastTarget=false; } // p218
    if(!subHeader){
      subHeader=Bootstrap.Txt(panel.transform,
        "مرتبة بالأحسن صافي لكل كم ★",14,new Vector2(.5f,1f),
        new Vector2(0f,-178f),new Color(.85f,.38f,.05f)); // p249
      subHeader.raycastTarget=false; }
    subHeader.gameObject.SetActive(view277==0); // p277 search takes its slot
    subHeader.rectTransform.anchoredPosition=new Vector2(0f,-186f);
    subHeader.rectTransform.sizeDelta=new Vector2(panelW-32f,22f);
    // p222 cancel-active-job button (AbandonActive existed with no UI):
    // created once, shown only while a job is running.
    if(!cancelBtn){
      cancelBtn=Bootstrap.Btn(panel.transform,"إلغاء الطلب ✖",
        new Vector2(.5f,0f),new Vector2(-150f,29f),new Vector2(170f,46f),
        new Color(.62f,.16f,.16f,1f));
      cancelBtn.name="CancelJobBtn";
      var clbl=cancelBtn.GetComponentInChildren<Text>();
      if(clbl){ clbl.fontSize=19; clbl.resizeTextForBestFit=true;
        clbl.resizeTextMinSize=13; clbl.resizeTextMaxSize=19;
        clbl.rectTransform.sizeDelta=new Vector2(170f,46f); }
      cancelBtn.onClick.AddListener(()=>{
        if(JobSystem.I) JobSystem.I.AbandonActive();
        if(AudioManager.I) AudioManager.I.Decline();
        Refresh(); }); }
    cancelBtn.gameObject.SetActive(JobSystem.I&&JobSystem.I.Active!=null);
    var crt2=cancelBtn.GetComponent<RectTransform>();
    crt2.anchorMin=crt2.anchorMax=new Vector2(.5f,0f);
    crt2.anchoredPosition=new Vector2(-Mathf.Min(150f,panelW/2f-95f),34f);
    crt2.sizeDelta=new Vector2(170f,46f);
    foreach(var b in panel.GetComponentsInChildren<Button>(true)){
      if(b.transform.parent!=panel.transform||b==cancelBtn||b==onlineBtn||System.Array.IndexOf(navBtns,b)>=0||System.Array.IndexOf(catBtns277,b)>=0||System.Array.IndexOf(catCard277,b)>=0) continue; // close button
      var brt=b.GetComponent<RectTransform>();
      brt.anchorMin=brt.anchorMax=new Vector2(.5f,0f);
      brt.anchoredPosition=new Vector2( // p222 make room for cancel
        JobSystem.I&&JobSystem.I.Active!=null?105f:0f,34f);
      brt.sizeDelta=new Vector2(184f,46f);
      var bl=b.GetComponentInChildren<Text>();
      if(bl){ Bootstrap.SetLabelSize(bl,20); bl.rectTransform.sizeDelta=new Vector2(184f,46f); } }
  }
  static string Dist(float km)=>km<1f?$"{km*1000f:0} م":$"{km:0.00} كم";
  // note = "tag — tag — customer flavour"; show tags, keep flavour only
  // when there are no tags (space is for decision numbers first)
  static string NoteLine(string note){
    if(string.IsNullOrEmpty(note)) return "";
    string[] parts=note.Split(new[]{" — "},System.StringSplitOptions.None);
    if(parts.Length<=1) return "«"+note+"»";
    return string.Join(" • ",parts.Take(parts.Length-1)); }

  public void Refresh(){
    if(!listRoot||!offerPrefab) return;
    Layout();
    var stale=new List<GameObject>();
    foreach(Transform c in listRoot) stale.Add(c.gameObject);
    foreach(var g in stale) DestroyImmediate(g); // p222 deferred Destroy left ghost cards; collect first (hierarchy mutates)
    if(listRoot)listRoot.gameObject.SetActive(view277==0); // p277 grids are panel tiles
    if(view277!=0)return;
    if(JobSystem.I==null) return;
    if(tab249!=0||!online249){ // p249 earnings/account/offline screens
      var d249=SaveSystem.Data;
      string body249=tab249==6&&GhostRivals.I?GhostRivals.I.PhoneLeagueText()
        :!online249?"إنت غير متصل ○\nدوس «غير متصل» فوق عشان تستقبل طلبات"
        :tab249==1?$"أرباح النهاردة\nمعاك {d249.money} ج.م\nخلصت {d249.jobsDone} طلب • مستوى {d249.level}\nتقييمك ★{d249.rating:0.00}"
        :$"حساب الكابتن\nمستوى {d249.level} • {d249.xp} XP\nيوم {d249.day} • بنزين {d249.fuel:0}%\nحالة الموتوسيكل {d249.bikeHealth:0}%";
      var art249=Bootstrap.ArtBanner(listRoot,tab249==6?"achievements-banner":tab249==1?"quests-banner":"menu-hero-banner",
        new Vector2(.5f,.5f),Vector2.zero,new Vector2(panelW-72f,180f),.97f,.18f);
      art249.AddComponent<LayoutElement>().preferredHeight=180f;
      var txt249=Bootstrap.Txt(listRoot,body249,23,new Vector2(.5f,.5f),
        Vector2.zero,new Color(.07f,.11f,.22f));
      txt249.rectTransform.sizeDelta=new Vector2(panelW-72f,190f);
      txt249.lineSpacing=1.15f; txt249.raycastTarget=false;
      txt249.gameObject.AddComponent<LayoutElement>().preferredHeight=190f;
      return; }
    var offers=new List<Job>(JobSystem.I.Offers);
    offers.Sort((a,b)=>{
      if(a.isChain!=b.isChain) return a.isChain?-1:1;
      return JobSystem.OfferNetPerKm(b).CompareTo(JobSystem.OfferNetPerKm(a)); });
    bool busy=JobSystem.I.Active!=null;
    if(offers.Count==0){
      var emptyArt=Bootstrap.ArtBanner(listRoot,"phone-orders-banner",
        new Vector2(.5f,.5f),Vector2.zero,new Vector2(panelW-56f,190f),.95f,.15f);
      var aele=emptyArt.AddComponent<LayoutElement>(); aele.preferredHeight=190f;
      var empty=Bootstrap.Txt(listRoot,
        busy?"عندك طلب شغال — خلّصه الأول ★":"مفيش طلبات دلوقتي… استنى ثواني ☎",
        22,new Vector2(.5f,.5f),Vector2.zero,new Color(1f,.96f,.88f));
      empty.rectTransform.sizeDelta=new Vector2(panelW-64f,60f);
      var ele=empty.gameObject.AddComponent<LayoutElement>();
      ele.preferredHeight=60f;
      empty.raycastTarget=false; return; }
    // card height from the space actually available: 5 offers always
    // fit, fewer offers get taller, more readable cards
    float listH=panelH-204f-118f; // p249
    float cardH=Mathf.Clamp((listH-(offers.Count-1)*8f)/offers.Count,
                            84f,150f); // p236 4 short lines, never an orphan wrap
    float cardW=panelW-36f;
    float textW=cardW-248f; // p249 clear of AI thumb + button column
    for(int i=0;i<offers.Count;i++){
      var j=offers[i];
      var go=Instantiate(offerPrefab,listRoot); go.SetActive(true);
      var le=go.GetComponent<LayoutElement>()??go.AddComponent<LayoutElement>();
      le.preferredHeight=cardH; le.minHeight=cardH;
      var cardImg=go.GetComponent<Image>();
      if(cardImg) cardImg.color=j.isChain
        ?new Color(.82f,.94f,.84f,.98f)      // p199 chain: pale green card
        :i==0?new Color(1f,.90f,.76f,.99f)   // p199 best: warm cream-orange
              :new Color(1f,.96f,.88f,.98f); // p199 cream cards on navy phone
      Bootstrap.PanelOutline(go,i==0?new Color(.96f,.45f,.08f,.9f)
                                   :new Color(.05f,.09f,.19f,.35f));
      if(i==0) Bootstrap.AccentStrip(go.transform,6f);
      { bool en249=Loc.English; // p249 AI food/shop thumb on every card
        var thumb=Bootstrap.ArtBanner(go.transform,"phone-orders-banner",
          new Vector2(en249?0f:1f,.5f),
          new Vector2(en249?52f:-52f,0f),new Vector2(96f,cardH-14f),1f,.05f);
        thumb.name="OfferThumb249"; }
      int net=JobSystem.EstimatedNet(j);
      float expireIn=(j.isChain?110f:80f)-j.offerAge;
      string best=i==0&&offers.Count>1&&!j.isChain?"  ★ الأفضل":""; // p235 short: was wrapping line1
      string expiry=expireIn<25f?$" • بينتهي {Mathf.Max(0,(int)expireIn)}ث":""; // p236 compact, no wrap
      string stops=j.StopsTotal>1?$"  •  {j.StopsTotal} محطات":"";
      var txt=go.GetComponentInChildren<Text>();
      if(txt){
        txt.gameObject.name="OfferText"; // p236 test hook
        // p236: translate BEFORE truncating (EN names are longer:
        // "At the petrol station, street 9"), then ellipsis-cap each
        // name so no line can wrap into an orphan (phase235-phone).
        System.Func<string,int,string> Nm=(v,n)=>{
          if(v==null) return "";
          if(Loc.English) v=Loc.Translate(v);
          return v.Length>n?v.Substring(0,n-1).TrimEnd()+"…":v; };
        // p235: truncating names BEFORE translation broke the phrase
        // match, leaking reversed Arabic into EN cards (phase234-phone
        // "…محمّد"). Keep whole names; best-fit shrinks the line.
        // p236 four short lines (was 3 long ones orphan-wrapping):
        // 1 type+pickup  2 customer+dropoff  3 distances  4 pay/net/time
        string line1=$"{JobSystem.IconFor(j.type)} {JobSystem.TypeLabel(j.type)} • " +
                     $"{Nm(j.pickupName,26)}{best}";
        string route=j.StopsTotal>1
          ?$"{Nm(j.stopNames[0],24)} ← +{j.StopsTotal-1}"
          :Nm(j.dropoffName,30);
        string line2=$"← {Nm(j.customerName,18)} • {route}";
        string line3=$"استلام {Dist(j.pickupKm)}  •  توصيل {Dist(j.distanceKm)}{stops}";
        string tags=(j.fragile?"📦 قابل للكسر  ":"")
          +(j.heavy?"🏋 تقيل  ":"")+(j.vip?"⭐ VIP  ":"")
          +(j.surgeMul>1f?$"⚡×{j.surgeMul:0.0}  ":"")
          +(j.isChain?"🔗 متسلسل  ":"")
          +(j.rush?"🔥 ذروة  ":j.night?"🌙 ليل  ":"");
        // p236 compact separators: 3-digit pay+net wrapped "wait ~9\ns"
        string line4=$"★{j.pay} ج.م • صافي ~{net} • " +
                     $"{JobSystem.OfferNetPerKm(j):0} ج/كم • ⏱{JobSystem.FormatClock(j.timeLimit)}" +
                     (tags.Length>0?" • "+tags.TrimEnd()
                       :$" • انتظار ~{j.waitSeconds:0}ث{expiry}");
        txt.text="<size=17>"+ArabicShaper.Shape(line1)+"</size>\n"+
                 ArabicShaper.Shape(line2)+"\n"+
                 ArabicShaper.Shape(line3)+"\n"+
                 ArabicShaper.Shape(line4);
        var trt=txt.rectTransform;
        // p235 EN mirrors the card: text left-aligned, buttons right
        // (was RTL layout with EN text ragged against the right edge).
        bool en=Loc.English;
        trt.anchorMin=trt.anchorMax=new Vector2(en?0f:1f,.5f);
        trt.pivot=new Vector2(.5f,.5f);
        trt.anchoredPosition=new Vector2((en?1f:-1f)*(textW/2f+112f),0f); // p249 thumb slot
        trt.sizeDelta=new Vector2(textW,cardH-6f);
        txt.fontSize=15; txt.lineSpacing=0.78f; txt.color=new Color(.07f,.11f,.22f); // p236 4 lines fit the card
        txt.alignment=en?TextAnchor.MiddleLeft:TextAnchor.MiddleRight; // p199 navy on cream
        txt.horizontalOverflow=HorizontalWrapMode.Wrap;
        txt.verticalOverflow=VerticalWrapMode.Truncate; // p235 3 lines shrink, never spill
        txt.resizeTextForBestFit=true;
        txt.resizeTextMinSize=11; txt.resizeTextMaxSize=15;
        txt.raycastTarget=false; }
      var btns=go.GetComponentsInChildren<Button>();
      float bh=Mathf.Clamp((cardH-10f)/2f,34f,44f);
      for(int b=0;b<btns.Length&&b<2;b++){
        var brt=btns[b].GetComponent<RectTransform>();
        brt.anchorMin=brt.anchorMax=new Vector2(Loc.English?1f:0f,.5f); // p235 mirror
        brt.pivot=new Vector2(.5f,.5f);
        brt.anchoredPosition=new Vector2((Loc.English?-64f:64f),b==0?bh/2f+3f:-(bh/2f+3f));
        brt.sizeDelta=new Vector2(112f,bh);
        var blbl=btns[b].GetComponentInChildren<Text>();
        var bimg=btns[b].GetComponent<Image>();
        if(bimg) bimg.color=b==0?new Color(.96f,.45f,.08f,1f)
                                 :new Color(.10f,.16f,.30f,1f); // p199
        if(blbl){ blbl.color=Color.white; blbl.fontSize=b==0?20:17;
          blbl.rectTransform.sizeDelta=new Vector2(112f,bh);
          blbl.resizeTextForBestFit=true;
          blbl.verticalOverflow=VerticalWrapMode.Truncate; // p235
          blbl.resizeTextMinSize=13;
          blbl.resizeTextMaxSize=b==0?19:17; } }
      if(btns.Length>0){
        btns[0].interactable=!busy;
        if(busy){ var bl=btns[0].GetComponentInChildren<Text>();
          if(bl) bl.text=ArabicShaper.Shape("مشغول ★"); }
        btns[0].onClick.AddListener(()=>{ JobSystem.I.Accept(j);
          if(AudioManager.I) AudioManager.I.Accept(); Toggle(); }); }
      if(btns.Length>1) btns[1].onClick.AddListener(()=>{ JobSystem.I.Decline(j);
        if(AudioManager.I) AudioManager.I.Decline(); Refresh(); });
    }
  }
 }
}
