using UnityEngine; using UnityEngine.UI; using UnityEngine.InputSystem;
using OjolEgypt.Core; using OjolEgypt.Systems;
namespace OjolEgypt.UI {
 // Phase 9: 3 save slots (switch = save current, load other), cloud-ready
 // JSON export/import via clipboard, and accessibility toggles: UI scale,
 // big text, colourblind-safe markers, reduce flashing. All persist.
 public class SaveSlotsPanel : MonoBehaviour {
  public static SaveSlotsPanel I; GameObject panel; Text[] slotLabels=new Text[3];
  Text status; CanvasScaler scaler;
  public bool PanelActive=>panel!=null&&panel.activeSelf;
  void Awake(){ I=this; }
  void OnDestroy(){ if(I==this) I=null; }
  void Update(){ var kb=Keyboard.current;
   if(PanelActive&&kb!=null&&kb.escapeKey.wasPressedThisFrame) Close(); }
  public void Build(Transform root,CanvasScaler canvasScaler){ scaler=canvasScaler;
   ApplyAccessibility();
   panel=new GameObject("SaveSlotsPanel"); panel.transform.SetParent(root,false);
   var rt=panel.AddComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
   rt.sizeDelta=new Vector2(720,640); panel.AddComponent<Image>().color=new Color(.06f,.09f,.15f,.97f);
   Bootstrap.Txt(panel.transform,"💾 الحفظ والإتاحة",38,new Vector2(.5f,1),new Vector2(0,-50),new Color(1f,.85f,.25f));
   for(int i=0;i<3;i++){ int slot=i+1;
    slotLabels[i]=Bootstrap.Txt(panel.transform,"",26,new Vector2(.5f,1),new Vector2(90,-125-i*78),Color.white);
    var b=Bootstrap.Btn(panel.transform,"العب",new Vector2(.5f,1),new Vector2(-250,-125-i*78),
      new Vector2(150,58),new Color(.15f,.55f,.75f));
    b.onClick.AddListener(()=>{ Click(); SwitchTo(slot); }); }
   var exp=Bootstrap.Btn(panel.transform,"📤 نسخ نسخة احتياطية",new Vector2(.5f,1),new Vector2(175,-375),
     new Vector2(320,60),new Color(.35f,.3f,.55f));
   exp.onClick.AddListener(()=>{ Click(); GUIUtility.systemCopyBuffer=SaveSystem.ExportJson();
     SetStatus("اتنسخت النسخة الاحتياطية، الصقها في أي مكان آمن 📤"); });
   var imp=Bootstrap.Btn(panel.transform,"📥 استيراد من النسخ",new Vector2(.5f,1),new Vector2(-175,-375),
     new Vector2(320,60),new Color(.55f,.35f,.15f));
   imp.onClick.AddListener(()=>{ Click();
     bool ok=SaveSystem.ImportJson(GUIUtility.systemCopyBuffer);
     SetStatus(ok?"تم الاستيراد بنجاح ✅":"النسخة مش صالحة ❌"); Refresh(); ApplyAccessibility(); });
   ToggleRow(-455,"نص كبير 🔠",()=>SaveSystem.Data.bigText,v=>SaveSystem.Data.bigText=v);
   ToggleRow(-520,"ألوان آمنة لعمى الألوان 🎨",()=>SaveSystem.Data.colorblindSafe,v=>SaveSystem.Data.colorblindSafe=v);
   ToggleRow(-585,"تقليل الوميض ✨",()=>SaveSystem.Data.reduceFlashing,v=>SaveSystem.Data.reduceFlashing=v);
   status=Bootstrap.Txt(panel.transform,"",24,new Vector2(.5f,0),new Vector2(0,32),new Color(.7f,.95f,.75f));
   panel.SetActive(false); Refresh(); }
  void ToggleRow(float y,string label,System.Func<bool> get,System.Action<bool> set){
   var t=Bootstrap.Txt(panel.transform,"",27,new Vector2(.5f,1),new Vector2(80,y),Color.white);
   void RefreshRow()=>t.text=ArabicShaper.Shape(label+"  "+(get()?"✅ شغال":"⬜ مطفي"));
   var b=Bootstrap.Btn(panel.transform,"بدّل",new Vector2(.5f,1),new Vector2(-250,y),
     new Vector2(150,52),new Color(.25f,.3f,.45f));
   b.onClick.AddListener(()=>{ Click(); set(!get()); SaveSystem.Save(); RefreshRow(); ApplyAccessibility(); });
   RefreshRow(); }
  public void ApplyAccessibility(){ SaveSystem.EnsureLoaded(); var d=SaveSystem.Data;
   float scale=d.uiScale*(d.bigText?1.18f:1f);
   if(scaler) scaler.referenceResolution=new Vector2(1280f/scale,720f/scale); }
  public void SwitchTo(int slot){ if(slot==SaveSystem.ActiveSlot){ SetStatus("إنت بتلعب في الخانة دي أصلاً ✅"); return; }
   SaveSystem.SwitchSlot(slot); ApplyAccessibility(); Refresh();
   SetStatus($"بقيت في خانة {slot} 💾"); if(Toast.I) Toast.I.Show($"خانة حفظ {slot} — {SaveSystem.SlotSummary(slot)}"); }
  void Refresh(){ for(int i=0;i<3;i++) if(slotLabels[i])
   slotLabels[i].text=ArabicShaper.Shape($"خانة {i+1}{(SaveSystem.ActiveSlot==i+1?" ⭐":"")}: {SaveSystem.SlotSummary(i+1)}"); }
  void SetStatus(string s){ if(status) status.text=ArabicShaper.Shape(s); }
  static void Click(){ if(AudioManager.I) AudioManager.I.Click(); }
  public void Toggle(){ if(PanelActive) Close(); else Open(); }
  public void Open(){ if(!panel) return; Refresh(); HUD.FitPanel(panel);
   panel.SetActive(true);
   if(GameManager.I) GameManager.I.SetState(GameState.Paused); else Time.timeScale=0f; }
  public void Close(){ if(panel) panel.SetActive(false); SaveSystem.Save();
   if(GameManager.I) GameManager.I.SetState(GameState.Playing); else Time.timeScale=1f; }
 }
}
