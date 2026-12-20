using UnityEditor; using UnityEditor.Animations; using UnityEngine;
namespace OjolEgypt.EditorTools {
 // Phase 68 one-time asset setup for the licensed CC0 Quaternius models
 // (docs/LICENSES.md): ped FBXs get Generic rig + looping Idle/Walk/Run
 // clips, and Resources/Models/PedAnim.controller is (re)built as a 1D
 // BlendTree on the Speed float PedestrianAI.SetAnim already drives
 // (Idle 0 / Walk 1.4 / Run 3.4 m/s). Clips come from PedCasual; every
 // modular character shares the same rig/bone names, so one controller
 // serves all five. Re-run after reconverting the FBXs:
 //   Unity -batchmode -projectPath . -executeMethod OjolEgypt.EditorTools.Phase68Setup.Setup -quit
 public static class Phase68Setup {
  // Phase 68 discovery: StaticCombiner's CombineMeshes merge produces
  // EMPTY meshes in play mode for non-readable FBX meshes (every
  // FBX-material P58Body group measured verts=0, microbus included);
  // the procedural trim overlay clad the old bodies so it read as
  // solid, but the Quaternius bodies showed as cages. Marking the
  // model FBXs readable fixes the merge everywhere (meshes are small).
  static void MakeModelsReadable(){
   foreach(var dir in new[]{"Assets/Resources/Models","Assets/Art/Models"})
    foreach(var guid in AssetDatabase.FindAssets("t:Model",new[]{dir})){
     string path=AssetDatabase.GUIDToAssetPath(guid);
     if(!path.EndsWith(".fbx"))continue;
     var imp=AssetImporter.GetAtPath(path) as ModelImporter;
     if(imp&&!imp.isReadable){ imp.isReadable=true; imp.SaveAndReimport();
       Debug.Log("P68_SETUP readable "+path); } } }
  static readonly string[] Peds={"PedCasual","PedHoodie","PedBusiness",
                                 "PedWorker","PedWoman"};
  public static void Setup(){
   MakeModelsReadable();
   foreach(var name in Peds)
   foreach(var dir in new[]{"Assets/Resources/Models/","Assets/Art/Models/"}){
    string path=dir+name+".fbx";
    var imp=AssetImporter.GetAtPath(path) as ModelImporter;
    if(!imp){ Debug.LogError("P68_SETUP missing "+path); continue; }
    imp.animationType=ModelImporterAnimationType.Generic;
    imp.importAnimation=true;
    imp.optimizeGameObjects=false; // bone transforms must stay addressable
    var clips=imp.defaultClipAnimations;
    foreach(var c in clips){
     c.loopTime=true;
     // take names arrive as CharacterArmature|Walk etc; keep the tail
     int bar=c.name.LastIndexOf('|');
     if(bar>=0) c.name=c.name.Substring(bar+1);
     Debug.Log($"P68_SETUP {name} clip {c.name} {c.firstFrame}-{c.lastFrame}");
    }
    imp.clipAnimations=clips;
    imp.SaveAndReimport();
   }
   // collect clips from PedCasual
   AnimationClip idle=null,walk=null,run=null;
   foreach(var o in AssetDatabase.LoadAllAssetsAtPath(
             "Assets/Resources/Models/PedCasual.fbx")){
    if(o is AnimationClip clip&&!clip.name.StartsWith("__preview")){
     Debug.Log("P68_SETUP subclip "+clip.name+" len="+clip.length.ToString("F2"));
     if(clip.name.EndsWith("Idle")) idle=clip;
     else if(clip.name.EndsWith("Walk")) walk=clip;
     else if(clip.name.EndsWith("Run")) run=clip;
    }
   }
   if(!idle||!walk||!run){
    Debug.LogError("P68_SETUP clips missing idle="+idle+" walk="+walk+" run="+run);
    return; }
   string ctrlPath="Assets/Resources/Models/PedAnim.controller";
   AssetDatabase.DeleteAsset(ctrlPath);
   var ctrl=AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
   ctrl.AddParameter("Speed",AnimatorControllerParameterType.Float);
   var tree=new BlendTree{name="PedLocomotion",blendType=BlendTreeType.Simple1D,
     blendParameter="Speed",useAutomaticThresholds=false};
   AssetDatabase.AddObjectToAsset(tree,ctrl);
   tree.AddChild(idle,0f); tree.AddChild(walk,1.4f); tree.AddChild(run,3.4f);
   var state=ctrl.layers[0].stateMachine.AddState("Locomotion");
   state.motion=tree;
   ctrl.layers[0].stateMachine.defaultState=state;
   EditorUtility.SetDirty(ctrl);
   AssetDatabase.SaveAssets();
   Debug.Log("P68_SETUP done controller="+ctrlPath);
  }
 }
}
