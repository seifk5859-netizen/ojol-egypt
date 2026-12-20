using System.Collections.Generic; using System.Linq;
using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Jobs; using OjolEgypt.Systems;
namespace OjolEgypt.UI {
 // In-game phone (phase 15C offer clarity): every card answers the
 // accept/decline decision at a glance, RTL, right-aligned text with
 // accept/decline stacked on the left:
 //   line 1: icon + type • pickup shop ← customer (+ ★ best value)
 //   line 2: dropoff area • ride-to-pickup distance • delivery distance
 //   line 3: pay • estimated NET • net per km • delivery timer • pickup
 //           wait • offer tags (surge/heavy/fragile/…) or customer note,
 //           plus an expiry warning when the offer is about to rotate.
 // Offers sort chain-first, then best net-per-km, so the top card is
 // usually the right tap. Panel grew to 600x600 and cards shrank to
 // 88px so all 5 rush-hour offers fit (phase14 showed ~3, rest spilled
 // past the panel). While a job is active accept is disabled ("مشغول")
 // instead of silently doing nothing. Bootstrap owns the prefab/panel;
 // Refresh() restyles the clones.
 public class PhoneUI : MonoBehaviour {
  public GameObject panel; public Transform listRoot; public GameObject offerPrefab;
  bool laidOut;
  void OnEnable(){ Refresh(); }
  public void Toggle(){ if(!panel) return; panel.SetActive(!panel.activeSelf);
    if(panel.activeSelf) Refresh(); }

  void Layout(){
    if(laidOut||!panel||!listRoot) return; laidOut=true;
    var prt=panel.GetComponent<RectTransform>();
    prt.sizeDelta=new Vector2(600f,600f); prt.anchoredPosition=Vector2.zero;
    var lrt=listRoot as RectTransform;
    if(lrt){ lrt.offsetMin=new Vector2(16f,56f);
             lrt.offsetMax=new Vector2(-16f,-76f); }
    var vlg=listRoot.GetComponent<VerticalLayoutGroup>();
    if(vlg){ vlg.spacing=8f; vlg.childForceExpandHeight=false; }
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
      empty.rectTransform.sizeDelta=new Vector2(500f,60f);
      var ele=empty.gameObject.AddComponent<LayoutElement>();
      ele.preferredHeight=60f;
      empty.raycastTarget=false; return; }
    for(int i=0;i<offers.Count;i++){
      var j=offers[i];
      var go=Instantiate(offerPrefab,listRoot); go.SetActive(true);
      var le=go.GetComponent<LayoutElement>()??go.AddComponent<LayoutElement>();
      le.preferredHeight=88f; le.minHeight=88f;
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
        txt.text=ArabicShaper.Shape(
          $"{JobSystem.IconFor(j.type)} {JobSystem.TypeLabel(j.type)} • " +
          $"{j.pickupName} ← {j.customerName}{best}\n" +
          $"لـ {j.dropoffName}  •  استلام {Dist(j.pickupKm)}  •  " +
          $"توصيل {Dist(j.distanceKm)}{stops}\n" +
          $"الأجر {j.pay} ج.م  •  صافي ~{net}  •  " +
          $"{JobSystem.OfferNetPerKm(j):0} ج/كم  •  ⏱ {JobSystem.FormatClock(j.timeLimit)}  •  " +
          $"انتظار ~{j.waitSeconds:0} ث  •  {NoteLine(j.note)}{expiry}");
        var trt=txt.rectTransform;
        trt.anchorMin=trt.anchorMax=new Vector2(1f,.5f);
        trt.anchoredPosition=new Vector2(-198f,0f);
        trt.sizeDelta=new Vector2(380f,82f);
        txt.fontSize=17; txt.alignment=TextAnchor.MiddleRight;
        txt.horizontalOverflow=HorizontalWrapMode.Wrap;
        txt.verticalOverflow=VerticalWrapMode.Overflow;
        txt.resizeTextForBestFit=true;
        txt.resizeTextMinSize=12; txt.resizeTextMaxSize=17;
        txt.raycastTarget=false; }
      var btns=go.GetComponentsInChildren<Button>();
      for(int b=0;b<btns.Length&&b<2;b++){
        var brt=btns[b].GetComponent<RectTransform>();
        brt.anchorMin=brt.anchorMax=new Vector2(0f,.5f);
        brt.anchoredPosition=new Vector2(84f,b==0?22f:-22f);
        brt.sizeDelta=new Vector2(152f,40f);
        var blbl=btns[b].GetComponentInChildren<Text>();
        if(blbl){ blbl.fontSize=19; blbl.rectTransform.sizeDelta=new Vector2(152f,40f); } }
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
