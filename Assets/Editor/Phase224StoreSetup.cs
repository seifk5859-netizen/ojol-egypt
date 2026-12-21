using UnityEditor; using UnityEngine; using System.Collections.Generic;
namespace OjolEgypt.EditorTools {
 // Phase224 store readiness: apply icon/adaptive/splash/version/android settings.
 [InitializeOnLoad] public static class Phase224StoreSetup {
  // Android module exists on CI but not this VM: apply adaptive icon on load
  // wherever the module is present, only if not already set.
  static Phase224StoreSetup(){ EditorApplication.delayCall+=()=>{ try{
    System.Type kindT=null;
    foreach(var asm in System.AppDomain.CurrentDomain.GetAssemblies()){
      kindT=asm.GetType("UnityEditor.Android.AndroidPlatformIconKind"); if(kindT!=null)break; }
    if(kindT==null) return;
    object k=System.Enum.Parse(kindT,"Adaptive");
    var get=typeof(PlayerSettings).GetMethod("GetPlatformIcons",new[]{typeof(BuildTargetGroup),kindT});
    var adaptive=(PlatformIcon[])get.Invoke(null,new[]{BuildTargetGroup.Android,k});
    bool needs=false; foreach(var ic in adaptive) if(ic.GetTexture(0)==null) needs=true;
    if(!needs||adaptive.Length==0) return;
    var fg=Tex("Assets/Art/Store/icon-adaptive-foreground.png");
    var bg=Tex("Assets/Art/Store/icon-adaptive-background.png");
    if(fg==null||bg==null) return;
    foreach(var ic in adaptive){ ic.SetTexture(fg,0); ic.SetTexture(bg,1); }
    typeof(PlayerSettings).GetMethod("SetPlatformIcons",
      new[]{typeof(BuildTargetGroup),kindT,typeof(PlatformIcon[])})
      .Invoke(null,new object[]{BuildTargetGroup.Android,k,adaptive});
    AssetDatabase.SaveAssets(); Debug.Log("P224_ADAPTIVE applied on load count="+adaptive.Length);
  }catch(System.Exception e){ Debug.LogWarning("P224_ADAPTIVE_LOAD_FAIL "+e.Message); } }; }
  static Texture2D Tex(string p){ return AssetDatabase.LoadAssetAtPath<Texture2D>(p); }
  public static void Apply(){
   AssetDatabase.Refresh();
   PlayerSettings.companyName="SeifKamel";
   PlayerSettings.productName="وصّلها: دليفري مصر";
   PlayerSettings.bundleVersion="1.0.0";
   PlayerSettings.Android.bundleVersionCode=224;
   PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,"com.seifkamel.deliveryegypt");
   PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel25;
   PlayerSettings.Android.targetSdkVersion=(AndroidSdkVersions)35;
   PlayerSettings.defaultInterfaceOrientation=UIOrientation.AutoRotation;
   PlayerSettings.allowedAutorotateToPortrait=true;
   PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
   PlayerSettings.allowedAutorotateToLandscapeLeft=true;
   PlayerSettings.allowedAutorotateToLandscapeRight=true;
   // Legacy/any icons at every size Unity asks for
   int[] sizes=PlayerSettings.GetIconSizesForTargetGroup(BuildTargetGroup.Android,IconKind.Any);
   var icons=new Texture2D[sizes.Length];
   for(int i=0;i<sizes.Length;i++){
     int best=512; foreach(int s in new[]{48,72,96,144,192,288,384,432,512}) if(s>=sizes[i]){best=s;break;}
     icons[i]=Tex($"Assets/Art/Store/icon-{best}.png");
     Debug.Log($"P224_ICON size={sizes[i]} tex={best} ok={icons[i]!=null}");}
   PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Android,icons,IconKind.Any);
   // Adaptive icon (foreground in safe zone + navy background)
   try{ // reflection: Android extensions assembly is not referenced by default
     System.Type kindT=null;
     foreach(var asm in System.AppDomain.CurrentDomain.GetAssemblies()){
       kindT=asm.GetType("UnityEditor.Android.AndroidPlatformIconKind"); if(kindT!=null)break; }
     var fg=Tex("Assets/Art/Store/icon-adaptive-foreground.png");
     var bg=Tex("Assets/Art/Store/icon-adaptive-background.png");
     if(kindT==null) Debug.LogWarning("P224_ADAPTIVE kind type not loaded");
     else{
       object adaptiveKind=System.Enum.Parse(kindT,"Adaptive");
       var get=typeof(PlayerSettings).GetMethod("GetPlatformIcons",
         new[]{typeof(BuildTargetGroup),kindT});
       var set=typeof(PlayerSettings).GetMethod("SetPlatformIcons",
         new[]{typeof(BuildTargetGroup),kindT,typeof(PlatformIcon[])});
       var adaptive=(PlatformIcon[])get.Invoke(null,new[]{BuildTargetGroup.Android,adaptiveKind});
       foreach(var ic in adaptive){ ic.SetTexture(fg,0); ic.SetTexture(bg,1); }
       set.Invoke(null,new object[]{BuildTargetGroup.Android,adaptiveKind,adaptive});
       Debug.Log($"P224_ADAPTIVE count={adaptive.Length} fg={fg!=null} bg={bg!=null}"); }
   }catch(System.Exception e){ Debug.LogWarning("P224_ADAPTIVE_FAIL "+e); }
   // Splash: navy background + clean logo (Unity logo stays: Personal licence)
   PlayerSettings.SplashScreen.backgroundColor=new Color(0.051f,0.129f,0.278f,1f);
   var sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/UIArt/wasselha-logo.png");
   if(sprite!=null){
     PlayerSettings.SplashScreen.logos=new[]{
       PlayerSettings.SplashScreenLogo.Create(1.2f,sprite)};
     Debug.Log("P224_SPLASH logo set");
   }
   AssetDatabase.SaveAssets();
   Debug.Log($"P224_SETTINGS product={PlayerSettings.productName} version={PlayerSettings.bundleVersion} code={PlayerSettings.Android.bundleVersionCode} pkg={PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android)} min={(int)PlayerSettings.Android.minSdkVersion} target={(int)PlayerSettings.Android.targetSdkVersion} orient={PlayerSettings.defaultInterfaceOrientation}");
  }
 }
}
