using System; using UnityEngine; using UnityEngine.UI;
using OjolEgypt.Core; using OjolEgypt.Systems;
namespace OjolEgypt.UI {
 // Phase228 HUGE LEAP 34: challenge select + results screens over the
 // AI-generated challenge banner, plus the live HUD pill (timer/score/
 // streak/integrity + next-gate distance) while a challenge runs.
 public class ChallengePanel : MonoBehaviour {
  public static ChallengePanel I { get; private set; }
  GameObject panel, content, pill, logoGo; Text pillText, titleText, closeText; Button closeBtn; // p236 chrome
  public bool PanelActive=>panel!=null&&panel.activeSelf;
  static readonly Color Gold=new Color(1f,.8f,.2f), Silver=new Color(.85f,.88f,.92f),
    Bronze=new Color(.85f,.55f,.3f);
  void Awake(){ I=this; }
  void OnDestroy(){ if(I==this) I=null; }

  static GameObject Box(Transform parent,Vector2 pos,Vector2 size,Color col,bool circle=false){
   var go=new GameObject("Box"); go.transform.SetParent(parent,false);
   var rt=go.AddComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=new Vector2(.5f,1f);
   rt.anchoredPosition=pos; rt.sizeDelta=size;
   var img=go.AddComponent<Image>(); img.sprite=circle?Bootstrap.CircleSprite:Bootstrap.RoundedSprite;
   img.type=Image.Type.Sliced; img.color=col; img.raycastTarget=false; return go; }
  static Text Txt(Transform parent,string s,int size,Vector2 pos,Color col,
      Vector2? sz=null,bool display=false){
   var t=Bootstrap.Txt(parent,s,size,new Vector2(.5f,1f),pos,col);
   if(display) t.font=Bootstrap.DisplayFont;
   t.rectTransform.sizeDelta=sz??new Vector2(760,44); t.raycastTarget=false; return t; }
  static Color MedalCol(int m)=>m>=3?Gold:m==2?Silver:m==1?Bronze:new Color(.6f,.65f,.75f);
  static string MedalBadge(int m)=>m>0?"★ "+ChallengeSystem.MedalName(m):"—";

  public void Build(Transform root){
   if(panel!=null) return;
   // live HUD pill, top-centre under the objective line
   pill=new GameObject("ChallengePill"); pill.transform.SetParent(root,false);
   var prt=pill.AddComponent<RectTransform>(); prt.anchorMin=prt.anchorMax=new Vector2(.5f,1f);
   prt.anchoredPosition=new Vector2(0,-168); prt.sizeDelta=new Vector2(560,52); // p234 below guide pill, was overlapping guide+surge
   var pimg=pill.AddComponent<Image>(); pimg.sprite=Bootstrap.RoundedSprite;
   pimg.type=Image.Type.Sliced; pimg.color=new Color(.35f,.2f,.02f,.92f);
   pimg.raycastTarget=false; Bootstrap.PanelOutline(pill,Gold);
   pillText=Bootstrap.Txt(pill.transform,"",24,new Vector2(.5f,.5f),Vector2.zero,Gold);
   pillText.rectTransform.sizeDelta=new Vector2(540,48); pillText.raycastTarget=false;
   pill.SetActive(false);

   panel=new GameObject("ChallengePanel"); panel.transform.SetParent(root,false);
   var rt=panel.AddComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
   rt.sizeDelta=new Vector2(1180,700); rt.anchoredPosition=Vector2.zero;
   var img=panel.AddComponent<Image>(); img.sprite=Bootstrap.Art("challenge-banner");
   img.type=Image.Type.Simple; img.color=new Color(.3f,.34f,.52f,.98f);
   img.preserveAspect=false; // AI banner darkened behind opaque cards
   Bootstrap.PanelOutline(panel); Bootstrap.AccentStrip(panel.transform,7f);
   logoGo=Bootstrap.ArtBanner(panel.transform,"wasselha-logo",new Vector2(.5f,1f),
     new Vector2(505,-52),new Vector2(92,92),1f,0f);
   titleText=Txt(panel.transform,"تحديات الكابتن",42,new Vector2(0,-44),Gold,null,true);
   closeBtn=Bootstrap.Btn(panel.transform,"اقفل ✕",new Vector2(0,1),new Vector2(125,-44),
     new Vector2(220,56),new Color(.15f,.65f,.3f));
   closeBtn.gameObject.name="ChallengeClose";
   closeText=closeBtn.GetComponentInChildren<Text>();
   closeBtn.onClick.AddListener(()=>{ if(AudioManager.I)AudioManager.I.Click(); Close(); });
   content=new GameObject("ChallengeContent"); content.transform.SetParent(panel.transform,false);
   var crt=content.AddComponent<RectTransform>(); crt.anchorMin=crt.anchorMax=new Vector2(.5f,1f);
   crt.pivot=new Vector2(.5f,1f); crt.anchoredPosition=Vector2.zero;
   crt.sizeDelta=new Vector2(1180,700);
   panel.SetActive(false); }

  void Clear(){ for(int i=content.transform.childCount-1;i>=0;i--)
    DestroyImmediate(content.transform.GetChild(i).gameObject); } // p236 no ghost cards
  public void Toggle(){ if(PanelActive) Close(); else Open(); }
  void RefreshChrome(){ // p236 current-language chrome on Open
   bool en=Loc.English;
   if(titleText) titleText.text=ArabicShaper.Shape("تحديات الكابتن");
   if(closeText) closeText.text=ArabicShaper.Shape("اقفل ✕");
   if(closeBtn){ var crt=closeBtn.GetComponent<RectTransform>();
     crt.anchorMin=crt.anchorMax=new Vector2(en?1f:0f,1f);
     crt.anchoredPosition=new Vector2(en?-125f:125f,-44); }
   if(logoGo) logoGo.GetComponent<RectTransform>().anchoredPosition=
     new Vector2(en?-505f:505f,-52); }
  public void Open(){ if(panel==null) return;
   SaveSystem.EnsureLoaded(); RefreshChrome(); HUD.FitPanel(panel);
   panel.SetActive(true); Bootstrap.PanelCanvas(panel); panel.transform.SetAsLastSibling();
   if(DistrictBanner.I) DistrictBanner.I.Hide(); BuildSelect();
   if(GameManager.I) GameManager.I.PushPause(this); else Time.timeScale=0f; }
  public void Close(){ bool was=PanelActive; if(panel) panel.SetActive(false);
   if(!was) return;
   if(GameManager.I) GameManager.I.PopPause(this); else Time.timeScale=1f; }

  void Card(ChallengeDef d,Vector2 pos,bool daily){
   var (medal,best)=ChallengeSystem.RecordOf(d.id);
   var card=Box(content.transform,pos,new Vector2(545,170),
     daily?new Color(.3f,.22f,.05f,.96f):Bootstrap.BrandNavySoft);
   Bootstrap.PanelOutline(card,daily?Gold:new Color(1f,.62f,.22f,.4f));
   var disc=Box(card.transform,new Vector2(Loc.English?-222f:222f,-48),new Vector2(62,62),
     daily?new Color(.85f,.6f,.1f):Bootstrap.BrandOrange,true);
   Txt(disc.transform,d.icon,30,new Vector2(0,-31),Color.white,new Vector2(62,44));
   var title=Txt(card.transform,d.title,24,new Vector2(20,-30),Color.white,
     new Vector2(330,40),true);
   title.alignment=Loc.English?TextAnchor.MiddleLeft:TextAnchor.MiddleRight;
   var desc=Txt(card.transform,d.desc,17,new Vector2(-38,-80),Bootstrap.BrandCream,
     new Vector2(440,54));
   desc.alignment=Loc.English?TextAnchor.MiddleLeft:TextAnchor.MiddleRight;
   desc.horizontalOverflow=HorizontalWrapMode.Wrap;
   string par=ChallengeSystem.IsCombo(d)
     ?$"دهب {d.parGold:0} • فضة {d.parSilver:0} • برونز {d.parBronze:0} نقطة"
     :$"دهب {ChallengeSystem.FmtTime(d.parGold)} • فضة {ChallengeSystem.FmtTime(d.parSilver)} • برونز {ChallengeSystem.FmtTime(d.parBronze)}";
   var parT=Txt(card.transform,par,16,new Vector2(-60,-140),Gold,new Vector2(300,30)); // p236 clear of Play btn
   parT.alignment=Loc.English?TextAnchor.MiddleLeft:TextAnchor.MiddleRight;
   string rec=medal>0
     ?MedalBadge(medal)+(best>0?(ChallengeSystem.IsCombo(d)
        ?$" • أحسن {best:0}":$" • أحسن {ChallengeSystem.FmtTime(best)}"):"")
     :""; // p228 blank until played: long daily title needs the room
   var recT=Txt(card.transform,rec,17,new Vector2(-200,-30),MedalCol(medal),
     new Vector2(160,32));
   var btn=Bootstrap.Btn(card.transform,"العب ▶",new Vector2(.5f,1f),
     new Vector2(200,-138),new Vector2(120,44),Bootstrap.BrandOrange); // p236 inset: was 222, protruding past card edge
   btn.gameObject.name="ChallengePlay_"+d.id;
   var bl=btn.GetComponentInChildren<Text>(); Bootstrap.SetLabelSize(bl,22);
   btn.onClick.AddListener(()=>{ if(AudioManager.I)AudioManager.I.Click();
     Close();
     if(ChallengeSystem.I) ChallengeSystem.I.StartChallenge(d); }); }

  void BuildSelect(){
   Clear();
   Txt(content.transform,"اختار تحديك يا كابتن — ميداليات ومكافآت على قد شطارتك",
     24,new Vector2(0,-104),Bootstrap.BrandCream,new Vector2(1000,40));
   var daily=ChallengeSystem.DailyDef(DateTime.Now);
   Card(daily,new Vector2(0,-210),true);
   for(int i=0;i<ChallengeSystem.Defs.Length;i++)
     Card(ChallengeSystem.Defs[i],
       new Vector2(i%2==0?285f:-285f,-405f-(i/2)*190f),false);
   if(ChallengeSystem.I&&ChallengeSystem.I.Active!=null)
     Txt(content.transform,"فيه تحدي شغال دلوقتي: "+
       ChallengeSystem.I.Active.title,22,new Vector2(0,-660),
       new Color(1f,.6f,.5f),new Vector2(900,36)); }

  public void ShowResults(ChallengeResult r){
   if(panel==null||r==null) return;
   HUD.FitPanel(panel); panel.SetActive(true); panel.transform.SetAsLastSibling();
   if(DistrictBanner.I) DistrictBanner.I.Hide(); Clear();
   if(GameManager.I) GameManager.I.PushPause(this); else Time.timeScale=0f;
   // big medal disc over the banner
   var disc=Box(content.transform,new Vector2(0,-235),new Vector2(150,150),
     r.finished?MedalCol(r.medal):new Color(.4f,.42f,.5f),true);
   Bootstrap.PanelOutline(disc,Color.white);
   Txt(disc.transform,r.finished&&r.medal>0?"★":"✕",72,new Vector2(0,-75),
     new Color(.25f,.15f,.02f),new Vector2(150,110),true);
   Txt(content.transform,r.finished
       ?(r.medal>0?"ميدالية "+ChallengeSystem.MedalName(r.medal)+" يا كابتن!"
                  :"خلصت التحدي من غير ميدالية")
       :"التحدي ما كملش",
     40,new Vector2(0,-345),Gold,new Vector2(1000,56),true);
   Txt(content.transform,r.def.title,26,new Vector2(0,-392),
     Bootstrap.BrandCream,new Vector2(900,40),true);
   string stats=ChallengeSystem.IsCombo(r.def)
     ?$"النقط {r.score} • أحسن سلسلة {r.bestStreak} غرزة"
     :$"الوقت {ChallengeSystem.FmtTime(r.time)}"+
       (ChallengeSystem.IsFragile(r.def)?$" • خبطات {r.hits}":"");
   if(r.newBest&&r.finished) stats+=" • رقم قياسي جديد! ★";
   Txt(content.transform,stats,26,new Vector2(0,-440),Color.white,
     new Vector2(1000,44));
   string reward=r.finished
     ?(r.reward>0?$"المكافأة +{r.reward} ج.م • +{r.xp} XP"
                  :"مكافأة النهاردة اتاخدت قبل كده — الميدالية بس")
     :"جرب تاني يا كابتن، الميدالية مستنياك";
   Txt(content.transform,reward,26,new Vector2(0,-488),
     new Color(.5f,1f,.6f),new Vector2(1000,44));
   var again=Bootstrap.Btn(content.transform,"العب تاني ↻",new Vector2(.5f,1f),
     new Vector2(170,-575),new Vector2(300,60),Bootstrap.BrandOrange);
   again.gameObject.name="ChallengeAgain";
   again.onClick.AddListener(()=>{ if(AudioManager.I)AudioManager.I.Click();
     Close(); if(ChallengeSystem.I) ChallengeSystem.I.StartChallenge(r.def); });
   var list=Bootstrap.Btn(content.transform,"كل التحديات",new Vector2(.5f,1f),
     new Vector2(-170,-575),new Vector2(300,60),Bootstrap.BrandNavySoft);
   list.gameObject.name="ChallengeList";
   list.onClick.AddListener(()=>{ if(AudioManager.I)AudioManager.I.Click();
     BuildSelect(); }); }

  void Update(){
   var cs=ChallengeSystem.I;
   bool on=cs!=null&&cs.Active!=null;
   if(pill) pill.SetActive(on);
   if(!on||!pillText) return;
   // p234: sit under the HUD guide stack in both orientations
   var prt=pill.GetComponent<RectTransform>();
   bool port=Screen.height>Screen.width;
   prt.anchoredPosition=new Vector2(0,port?-272f:-168f);
   prt.sizeDelta=new Vector2(port?520f:560f,52f);
   pillText.rectTransform.sizeDelta=new Vector2(port?500f:540f,48f);
   var d=cs.Active;
   string s;
   if(ChallengeSystem.IsCombo(d))
     s=$"⚡ {d.title} • {cs.TimeLeft:0} ث • النقط {cs.Score} • سلسلة {cs.Streak} ×{cs.Multiplier}";
   else if(ChallengeSystem.IsFragile(d))
     s=$"▣ {d.title} • {ChallengeSystem.FmtTime(cs.Elapsed)} • سلامة الطرد {cs.Integrity:0}٪ • بوابة {cs.Checkpoint+1}/{d.route.Length} • {cs.TargetDistance:0} م";
   else
     s=$"◷ {d.title} • {ChallengeSystem.FmtTime(cs.Elapsed)} • بوابة {cs.Checkpoint+1}/{d.route.Length} • {cs.TargetDistance:0} م";
   pillText.text=ArabicShaper.Shape(s); }
 }
}
