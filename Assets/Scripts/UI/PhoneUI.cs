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
  Text subHeader;
  float panelW=600f, panelH=640f;
  void OnEnable(){ Refresh(); }
  public void Toggle(){ if(!panel) return; panel.SetActive(!panel.activeSelf);
    if(panel.activeSelf) Refresh(); }

  void Layout(){
    if(!panel||!listRoot) return;
    Vector2 s=HUD.CanvasSize(panel.transform);
    panelW=Mathf.Min(600f,s.x-16f);
    panelH=Mathf.Min(640f,s.y-32f);
    var prt=panel.GetComponent<RectTransform>();
    prt.anchorMin=prt.anchorMax=new Vector2(.5f,.5f);
    prt.sizeDelta=new Vector2(panelW,panelH);
    prt.anchoredPosition=Vector2.zero;
    prt.localScale=Vector3.one;
    var lrt=listRoot as RectTransform;
    if(lrt){ lrt.offsetMin=new Vector2(14f,58f);
             lrt.offsetMax=new Vector2(-14f,-84f); }
    var vlg=listRoot.GetComponent<VerticalLayoutGroup>();
    if(vlg){ vlg.spacing=8f; vlg.childForceExpandHeight=false;
             vlg.childForceExpandWidth=true; }
    // title (Bootstrap's) + sorting hint under it, close button below
    foreach(var t in panel.GetComponentsInChildren<Text>(true)){
      if(t.transform.parent!=panel.transform) continue;
      if(t==subHeader) continue;
      t.rectTransform.anchorMin=t.rectTransform.anchorMax=new Vector2(.5f,1f);
      t.rectTransform.anchoredPosition=new Vector2(0f,-32f);
      t.rectTransform.sizeDelta=new Vector2(panelW-32f,38f);
      t.fontSize=26; t.raycastTarget=false; }
    if(!subHeader){
      subHeader=Bootstrap.Txt(panel.transform,
        "مرتبة بالأحسن صافي لكل كم ★",14,new Vector2(.5f,1f),
        new Vector2(0f,-64f),new Color(.75f,.82f,.92f));
      subHeader.raycastTarget=false; }
    subHeader.rectTransform.anchoredPosition=new Vector2(0f,-64f);
    subHeader.rectTransform.sizeDelta=new Vector2(panelW-32f,22f);
    foreach(var b in panel.GetComponentsInChildren<Button>(true)){
      if(b.transform.parent!=panel.transform) continue; // close button
      var brt=b.GetComponent<RectTransform>();
      brt.anchorMin=brt.anchorMax=new Vector2(.5f,0f);
      brt.anchoredPosition=new Vector2(0f,29f);
      brt.sizeDelta=new Vector2(184f,46f);
      var bl=b.GetComponentInChildren<Text>();
      if(bl){ bl.fontSize=20; bl.rectTransform.sizeDelta=new Vector2(184f,46f); } }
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
    foreach(Transform c in listRoot) Destroy(c.gameObject);
    if(JobSystem.I==null) return;
    var offers=new List<Job>(JobSystem.I.Offers);
    offers.Sort((a,b)=>{
      if(a.isChain!=b.isChain) return a.isChain?-1:1;
      return JobSystem.OfferNetPerKm(b).CompareTo(JobSystem.OfferNetPerKm(a)); });
    bool busy=JobSystem.I.Active!=null;
    if(offers.Count==0){
      var empty=Bootstrap.Txt(listRoot,
        busy?"عندك طلب شغال — خلّصه الأول ★":"مفيش طلبات دلوقتي… استنى ثواني ☎",
        22,new Vector2(.5f,.5f),Vector2.zero,new Color(.85f,.9f,1f));
      empty.rectTransform.sizeDelta=new Vector2(panelW-64f,60f);
      var ele=empty.gameObject.AddComponent<LayoutElement>();
      ele.preferredHeight=60f;
      empty.raycastTarget=false; return; }
    // card height from the space actually available: 5 offers always
    // fit, fewer offers get taller, more readable cards
    float listH=panelH-84f-58f;
    float cardH=Mathf.Clamp((listH-(offers.Count-1)*8f)/offers.Count,
                            72f,104f);
    float cardW=panelW-28f;
    float textW=cardW-138f; // 112px button column + padding
    for(int i=0;i<offers.Count;i++){
      var j=offers[i];
      var go=Instantiate(offerPrefab,listRoot); go.SetActive(true);
      var le=go.GetComponent<LayoutElement>()??go.AddComponent<LayoutElement>();
      le.preferredHeight=cardH; le.minHeight=cardH;
      var cardImg=go.GetComponent<Image>();
      if(cardImg) cardImg.color=j.isChain
        ?new Color(.13f,.26f,.18f,.97f)      // chain: green tint
        :i==0?new Color(.16f,.22f,.34f,.97f) // best value: brighter
              :new Color(.13f,.17f,.25f,.95f);
      int net=JobSystem.EstimatedNet(j);
      float expireIn=(j.isChain?110f:80f)-j.offerAge;
      string best=i==0&&offers.Count>1&&!j.isChain?"  ★ أحسن قيمة":"";
      string expiry=expireIn<25f?$"  •  بينتهي كمان {Mathf.Max(0,(int)expireIn)} ث":"";
      string stops=j.StopsTotal>1?$"  •  {j.StopsTotal} محطات":"";
      var txt=go.GetComponentInChildren<Text>();
      if(txt){
        string line1=$"{JobSystem.IconFor(j.type)} {JobSystem.TypeLabel(j.type)} • " +
                     $"{j.pickupName} ← {j.customerName}{best}";
        string line2=$"لـ {j.dropoffName}  •  استلام {Dist(j.pickupKm)}  •  " +
                     $"توصيل {Dist(j.distanceKm)}  •  الكل {Dist(j.pickupKm+j.distanceKm)}{stops}";
        string line3=$"★ الأجر {j.pay} ج.م  •  صافي بعد البنزين ~{net}  •  " +
                     $"{JobSystem.OfferNetPerKm(j):0} ج/كم  •  ⏱ {JobSystem.FormatClock(j.timeLimit)}  •  " +
                     $"انتظار ~{j.waitSeconds:0} ث  •  {NoteLine(j.note)}{expiry}";
        txt.text="<size=20>"+ArabicShaper.Shape(line1)+"</size>\n"+
                 ArabicShaper.Shape(line2)+"\n"+
                 ArabicShaper.Shape(line3);
        var trt=txt.rectTransform;
        trt.anchorMin=trt.anchorMax=new Vector2(1f,.5f);
        trt.pivot=new Vector2(.5f,.5f);
        trt.anchoredPosition=new Vector2(-(textW/2f+10f),0f);
        trt.sizeDelta=new Vector2(textW,cardH-6f);
        txt.fontSize=17; txt.alignment=TextAnchor.MiddleRight;
        txt.horizontalOverflow=HorizontalWrapMode.Wrap;
        txt.verticalOverflow=VerticalWrapMode.Overflow;
        txt.resizeTextForBestFit=true;
        txt.resizeTextMinSize=12; txt.resizeTextMaxSize=17;
        txt.raycastTarget=false; }
      var btns=go.GetComponentsInChildren<Button>();
      float bh=Mathf.Clamp((cardH-10f)/2f,34f,44f);
      for(int b=0;b<btns.Length&&b<2;b++){
        var brt=btns[b].GetComponent<RectTransform>();
        brt.anchorMin=brt.anchorMax=new Vector2(0f,.5f);
        brt.pivot=new Vector2(.5f,.5f);
        brt.anchoredPosition=new Vector2(64f,b==0?bh/2f+3f:-(bh/2f+3f));
        brt.sizeDelta=new Vector2(112f,bh);
        var blbl=btns[b].GetComponentInChildren<Text>();
        if(blbl){ blbl.fontSize=b==0?19:17;
          blbl.rectTransform.sizeDelta=new Vector2(112f,bh);
          blbl.resizeTextForBestFit=true;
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
