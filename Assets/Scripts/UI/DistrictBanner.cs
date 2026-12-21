using UnityEngine; using UnityEngine.UI; using OjolEgypt.City; using OjolEgypt.Core;
namespace OjolEgypt.UI {
 // Phase 211 BIG LEAP 17: "you are entering X" banner. Slides in under
 // the top HUD pills when the bike crosses into another district, with
 // the district accent strip + tagline, then fades. A 0.6s dwell stops
 // border flicker when riding along a boundary road.
 public class DistrictBanner : MonoBehaviour {
  public static DistrictBanner I { get; private set; } // p228 hide under results
  void Awake(){ I=this; }
  public void Hide(){ if(panel) panel.SetActive(false); }
  public Transform player;
  GameObject panel; RectTransform rt; CanvasGroup group;
  Image strip; Text title, tagline;
  int current=-1, pending=-1; float pendingSince, hideAt, shownAt;
  readonly float[] lastShown=new float[Districts.Count];
  void Start(){
   var canvas=Object.FindFirstObjectByType<Canvas>(); if(!canvas) return;
   panel=new GameObject("DistrictBanner");
   panel.transform.SetParent(canvas.transform,false);
   rt=panel.AddComponent<RectTransform>();
   rt.anchorMin=rt.anchorMax=new Vector2(.5f,1f);
   rt.pivot=new Vector2(.5f,.5f);
   rt.anchoredPosition=new Vector2(0f,-262f); // p231 below top priority stack
   rt.sizeDelta=new Vector2(430f,66f);
   var img=panel.AddComponent<Image>();
   img.sprite=Bootstrap.RoundedSprite; img.type=Image.Type.Sliced;
   img.color=new Color(.05f,.09f,.19f,.90f); img.raycastTarget=false;
   Bootstrap.PanelOutline(panel,new Color(1f,.96f,.88f,.35f));
   group=panel.AddComponent<CanvasGroup>(); group.alpha=0f;
   var stripGo=new GameObject("DistrictStrip");
   stripGo.transform.SetParent(panel.transform,false);
   var srt=stripGo.AddComponent<RectTransform>();
   srt.anchorMin=new Vector2(1f,0f); srt.anchorMax=new Vector2(1f,1f);
   srt.pivot=new Vector2(1f,.5f); srt.anchoredPosition=Vector2.zero;
   srt.sizeDelta=new Vector2(10f,-14f);
   strip=stripGo.AddComponent<Image>(); strip.raycastTarget=false;
   title=Bootstrap.Txt(panel.transform,"",30,new Vector2(.5f,.5f),
     new Vector2(-6f,13f),Color.white);
   title.rectTransform.sizeDelta=new Vector2(400f,40f);
   title.horizontalOverflow=HorizontalWrapMode.Wrap;
   title.resizeTextForBestFit=true; title.resizeTextMinSize=18; title.resizeTextMaxSize=30;
   title.raycastTarget=false;
   tagline=Bootstrap.Txt(panel.transform,"",17,new Vector2(.5f,.5f),
     new Vector2(-6f,-17f),new Color(.96f,.90f,.76f));
   tagline.rectTransform.sizeDelta=new Vector2(400f,26f);
   tagline.horizontalOverflow=HorizontalWrapMode.Wrap;
   tagline.resizeTextForBestFit=true; tagline.resizeTextMinSize=11; tagline.resizeTextMaxSize=17;
   tagline.raycastTarget=false;
   panel.SetActive(false);
   for(int i=0;i<lastShown.Length;i++) lastShown[i]=-100f;
  }
  void Update(){
   if(!panel||!player) return;
   bool playing=!GameManager.I||GameManager.I.State==GameState.Playing
     ||GameManager.I.State==GameState.JobComplete;
   if(playing){
    int d=Districts.At(player.position);
    if(d!=current){
     if(d!=pending){ pending=d; pendingSince=Time.time; }
     else if(Time.time-pendingSince>0.6f){
      current=d; pending=-1;
      Show(d); // always announce: a stale banner naming the last
               // district is worse than a repeat (dwell stops flicker)
     }
    } else pending=-1;
   }
   if(panel.activeSelf){
    float age=Time.time-shownAt;
    float a=age<0.35f?age/0.35f:Time.time>hideAt
      ?Mathf.Max(0f,1f-(Time.time-hideAt)/0.6f):1f;
    group.alpha=a;
    rt.anchoredPosition=new Vector2(0f,-262f+(1f-Mathf.Min(1f,age/0.35f))*26f);
    if(Time.time>hideAt+0.6f) panel.SetActive(false);
   }
  }
  void Show(int d){
   lastShown[d]=Time.time; shownAt=Time.time; hideAt=Time.time+3.4f;
   strip.color=Districts.Accent[d];
   title.text=ArabicShaper.Shape(Districts.Names[d]);
   tagline.text=ArabicShaper.Shape(Districts.Taglines[d]);
   panel.SetActive(true);
   panel.transform.SetAsLastSibling(); // above pills, below nothing vital
   group.alpha=0f;
  }
 }
}
