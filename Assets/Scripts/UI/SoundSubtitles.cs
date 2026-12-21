using UnityEngine; using UnityEngine.UI; using OjolEgypt.Core;
namespace OjolEgypt.UI {
 // p225: captions for meaningful sounds (offer ping, pickup, cash, horns)
 // for deaf/hard-of-hearing players or muted play. Bottom-centre pill,
 // above touch controls, auto-hides.
 public class SoundSubtitles : MonoBehaviour {
  public static SoundSubtitles I{get;private set;}
  GameObject panel; Text label; float hideAt;
  public bool Visible=>panel&&panel.activeSelf;
  public string Current=>label?label.text:"";
  void Awake(){ I=this; Accessibility.OnSubtitle+=Show; }
  void OnDestroy(){ Accessibility.OnSubtitle-=Show; if(I==this)I=null; }
  public void Build(Transform root){
   panel=new GameObject("SoundSubtitlePanel"); panel.transform.SetParent(root,false);
   var rt=panel.AddComponent<RectTransform>();
   rt.anchorMin=rt.anchorMax=new Vector2(.5f,0f);
   rt.anchoredPosition=new Vector2(0,268); rt.sizeDelta=new Vector2(600,56); // p231 above guide banner
   var img=panel.AddComponent<Image>(); img.sprite=Bootstrap.RoundedSprite;
   img.type=Image.Type.Sliced; img.color=new Color(.03f,.05f,.10f,.88f);
   img.raycastTarget=false; Bootstrap.PanelOutline(panel);
   label=Bootstrap.Txt(panel.transform,"",26,new Vector2(.5f,.5f),Vector2.zero,Bootstrap.BrandCream);
   label.raycastTarget=false; label.rectTransform.sizeDelta=new Vector2(580,50);
   label.horizontalOverflow=HorizontalWrapMode.Wrap;
   label.resizeTextForBestFit=true; label.resizeTextMinSize=14; label.resizeTextMaxSize=26;
   panel.SetActive(false); }
  public void Show(string text){
   if(!panel) return;
   label.text=ArabicShaper.Shape(text);
   panel.SetActive(true); hideAt=Time.unscaledTime+2.6f; }
  void Update(){ if(panel&&panel.activeSelf&&Time.unscaledTime>hideAt)
    panel.SetActive(false); }
 }
}
