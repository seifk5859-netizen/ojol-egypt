using System; using System.Collections.Generic; using UnityEngine;
namespace OjolEgypt.Systems {
 // Phase 58 renderer budget: the fleet/NPC/shop detail passes added
 // dozens of tiny merged-trim batches per actor (each phase's trim is
 // 3-6 renderers), so 20 traffic vehicles alone owned ~3.6k enabled
 // renderers and the scene broke the 9k budget (9,139 measured).
 // This merges every static MeshFilter under a root into one mesh per
 // (material, shadow mode, receive-shadow) -- geometry, materials and
 // shading are untouched, only draw calls collapse. Dynamic subtrees
 // (wheels, lamps with per-vehicle cloned materials, sirens, fan
 // rotors, marker rings) are excluded by name and keep working.
 // Collider carriers keep their collider with the renderer disabled,
 // exactly like CityGenerator.CombineChunk.
 public static class StaticCombiner {
  public static int Combine(Transform root,string mergedName,
                            Func<Transform,bool> excludeSubtree=null){
   if(!root||root.Find(mergedName)) return 0; // once per root
   var groups=new Dictionary<string,List<CombineInstance>>();
   var groupMat=new Dictionary<string,Material>();
   var groupShadow=new Dictionary<string,UnityEngine.Rendering.ShadowCastingMode>();
   var groupRecv=new Dictionary<string,bool>();
   var sources=new List<MeshFilter>();
   foreach(var mf in root.GetComponentsInChildren<MeshFilter>(true)){
    var r=mf.GetComponent<MeshRenderer>();
    if(!r||!mf.sharedMesh||!r.enabled) continue;
    bool excluded=false;
    for(var t=mf.transform;t&&t!=root;t=t.parent)
     if(excludeSubtree!=null&&excludeSubtree(t)){ excluded=true; break; }
    if(excluded) continue;
    var mats=r.sharedMaterials;
    for(int sub=0;sub<mats.Length&&sub<mf.sharedMesh.subMeshCount;sub++){
     if(!mats[sub]) continue;
     string key=mats[sub].GetInstanceID()+"|"+(int)r.shadowCastingMode
                +"|"+(r.receiveShadows?1:0);
     if(!groups.TryGetValue(key,out var list)){
      groups[key]=list=new List<CombineInstance>();
      groupMat[key]=mats[sub]; groupShadow[key]=r.shadowCastingMode;
      groupRecv[key]=r.receiveShadows; }
     list.Add(new CombineInstance{mesh=mf.sharedMesh,subMeshIndex=sub,
      transform=root.worldToLocalMatrix*mf.transform.localToWorldMatrix});
    }
    sources.Add(mf);
   }
   if(sources.Count<2) return 0;
   int merged=0;
   foreach(var kv in groups){
    var go=new GameObject(mergedName); go.transform.SetParent(root,false);
    var mesh=new Mesh{name=mergedName+"Mesh"};
    mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
    mesh.CombineMeshes(kv.Value.ToArray(),true,true);
    if(mesh.tangents==null||mesh.tangents.Length!=mesh.vertexCount)
     mesh.RecalculateTangents(); // bump-mapped finishes need tangents
    go.AddComponent<MeshFilter>().sharedMesh=mesh;
    var r=go.AddComponent<MeshRenderer>(); r.sharedMaterial=groupMat[kv.Key];
    r.shadowCastingMode=groupShadow[kv.Key];
    r.receiveShadows=groupRecv[kv.Key];
    merged++;
   }
   foreach(var mf in sources){
    if(mf.GetComponent<Collider>()) mf.GetComponent<Renderer>().enabled=false;
    else UnityEngine.Object.Destroy(mf.gameObject);
   }
   return merged;
  }
 }
}
