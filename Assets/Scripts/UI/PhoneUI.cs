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
  float panelW=600f, panelH=640f;
  void OnEnable(){ Refresh(); }
  public void Toggle(){ if(!panel) return; Bootstrap.PanelCanvas(panel);
    panel.SetActive(!panel.activeSelf); if(panel.activeSelf) panel.transform.SetAsLastSibling(); // p199 phone above HUD cards
    if(panel.activeSelf) Refresh(); }

  void Layout(){
    if(!panel||!listRoot) return;
    Vector2 s=HUD.CanvasSize(panel.transform);
    panelW=Mathf.Min(600f,s.x-16f);
    // p235: panel height follows the offers (was fixed 640: one offer
    // left a huge empty navy slab, phase234-phone). 0=art+line, else
    // header 106 + cards + close row 58.
    int nOffers=JobSystem.I?JobSystem.I.Offers.Count:0;
    float wantH=nOffers==0?430f:180f+nOffers*150f+(nOffers-1)*8f; // p236 4-line cards
    panelH=Mathf.Min(Mathf.Min(640f,wantH),s.y-32f);
    var prt=panel.GetComponent<RectTransform>();
    prt.anchorMin=prt.anchorMax=new Vector2(.5f,.5f);
    prt.sizeDelta=new Vector2(panelW,panelH);
    prt.anchoredPosition=Vector2.zero;
    prt.localScale=Vector3.one;
    var lrt=listRoot as RectTransform;
    if(lrt){ lrt.offsetMin=new Vector2(14f,58f);
             lrt.offsetMax=new Vector2(-14f,-106f); } // p218 banner header
    var vlg=listRoot.GetComponent<VerticalLayoutGroup>();
    if(vlg){ vlg.spacing=8f; vlg.childForceExpandHeight=false;
             vlg.childForceExpandWidth=true; }
    if(!headerArt){ headerArt=Bootstrap.ArtBanner(panel.transform,"phone-orders-banner",
        new Vector2(.5f,1f),new Vector2(0f,-48f),new Vector2(panelW,96f),.96f,.62f); // p237 stronger header scrim
      headerArt.transform.SetAsFirstSibling(); }
    headerArt.GetComponent<RectTransform>().sizeDelta=new Vector2(panelW,96f);
    // title (Bootstrap's) + sorting hint under it, close button below
    foreach(var t in panel.GetComponentsInChildren<Text>(true)){
      if(t.transform.parent!=panel.transform) continue;
      if(t==subHeader) continue;
      t.rectTransform.anchorMin=t.rectTransform.anchorMax=new Vector2(.5f,1f);
      t.rectTransform.anchoredPosition=new Vector2(0f,-32f);
      t.rectTransform.sizeDelta=new Vector2(panelW-32f,38f);
      t.fontSize=28; t.font=Bootstrap.DisplayFont; t.color=Bootstrap.BrandCream; t.raycastTarget=false; } // p218
    if(!subHeader){
      subHeader=Bootstrap.Txt(panel.transform,
        "مرتبة بالأحسن صافي لكل كم ★",14,new Vector2(.5f,1f),
        new Vector2(0f,-64f),new Color(1f,.72f,.38f)); // p199
      subHeader.raycastTarget=false; }
    subHeader.rectTransform.anchoredPosition=new Vector2(0f,-64f);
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
    crt2.anchoredPosition=new Vector2(-Mathf.Min(150f,panelW/2f-95f),29f);
    crt2.sizeDelta=new Vector2(170f,46f);
    foreach(var b in panel.GetComponentsInChildren<Button>(true)){
      if(b.transform.parent!=panel.transform||b==cancelBtn) continue; // close button
      var brt=b.GetComponent<RectTransform>();
      brt.anchorMin=brt.anchorMax=new Vector2(.5f,0f);
      brt.anchoredPosition=new Vector2( // p222 make room for cancel
        JobSystem.I&&JobSystem.I.Active!=null?105f:0f,29f);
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
    if(JobSystem.I==null) return;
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
    float listH=panelH-106f-58f; // p218
    float cardH=Mathf.Clamp((listH-(offers.Count-1)*8f)/offers.Count,
                            84f,150f); // p236 4 short lines, never an orphan wrap
    float cardW=panelW-28f;
    float textW=cardW-136f; // p236 text rect clear of 112px button column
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
        trt.anchoredPosition=new Vector2((en?1f:-1f)*(textW/2f+8f),0f);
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
