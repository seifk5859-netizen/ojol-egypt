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
 //
 // Phase 59: per-material merging still left one renderer per colour
 // (city 2,929 / bike 385 / scene 6,623 enabled). Flat matte materials
 // (no texture, no bump, no emission, no metal, low gloss -- the vast
 // majority of trim/prop colours) now bake their colour into vertex
 // colours and merge into ONE mesh per shadow mode under the shared
 // Ojol/VertexLit material. Textured/glossy/emissive/metal materials
 // keep the phase-58 per-material path untouched, so finishes, sign
 // art, glass and glow read exactly as before.
 public static class StaticCombiner {
  static Material vertexMat;
  public static Material VertexMaterial{
   get{ if(!vertexMat){
     var sh=Shader.Find("Ojol/VertexLit");
     if(sh) vertexMat=new Material(sh){name="OjolVertexLit"};
    } return vertexMat; } }
  // Only materials whose entire look is "matte colour" may bake.
  public static bool IsVertexEligible(Material m){
   if(!m||!VertexMaterial) return false;
   string sn=m.shader?m.shader.name:"";
   if(sn!="Standard"&&sn!="Universal Render Pipeline/Lit") return false;
   if(m.mainTexture) return false;
   if(m.HasProperty("_BumpMap")&&m.GetTexture("_BumpMap")) return false;
   if(m.HasProperty("_EmissionMap")&&m.GetTexture("_EmissionMap")) return false;
   if(m.IsKeywordEnabled("_EMISSION")){
    Color e=m.HasProperty("_EmissionColor")?m.GetColor("_EmissionColor"):Color.black;
    if(e.maxColorComponent>0.01f) return false; }
   if(m.HasProperty("_Metallic")&&m.GetFloat("_Metallic")>0.05f) return false;
   float gloss=m.HasProperty("_Glossiness")?m.GetFloat("_Glossiness")
              :m.HasProperty("_Smoothness")?m.GetFloat("_Smoothness"):0f;
   if(gloss>0.30f) return false;
   if(m.color.a<0.99f||m.renderQueue>2100) return false;
   return true; }
  public struct VertexItem{ public Mesh mesh; public int subMesh;
   public Matrix4x4 matrix; public Color color; }
  // Manual merge (CombineMeshes cannot stamp a per-instance colour).
  // Normals use the inverse-transpose; negative-determinant matrices
  // (mirrored FBX parts) flip winding so faces stay outward.
  public static Mesh BuildVertexMesh(List<VertexItem> items,string name){
   int vTotal=0,tTotal=0;
   // Phase 60: GetTriangles allocates a fresh int[] per call and was
   // called twice per item (count, then copy) across thousands of
   // startup merges -- cache each array once and reuse it below.
   var itemTris=new int[items.Count][];
   for(int i=0;i<items.Count;i++){ vTotal+=items[i].mesh.vertexCount;
    itemTris[i]=items[i].mesh.GetTriangles(items[i].subMesh);
    tTotal+=itemTris[i].Length; }
   var verts=new Vector3[vTotal]; var norms=new Vector3[vTotal];
   var cols=new Color[vTotal]; var uvs=new Vector2[vTotal];
   var tris=new int[tTotal]; int vo=0,to=0,idx=0;
   foreach(var it in items){
    var srcV=it.mesh.vertices; var srcN=it.mesh.normals;
    var srcC=it.mesh.colors; var srcU=it.mesh.uv;
    bool hasC=srcC!=null&&srcC.Length==srcV.Length;
    bool hasU=srcU!=null&&srcU.Length==srcV.Length;
    bool hasN=srcN!=null&&srcN.Length==srcV.Length;
    Matrix4x4 m=it.matrix, nm=m.inverse.transpose;
    for(int i=0;i<srcV.Length;i++){
     verts[vo+i]=m.MultiplyPoint3x4(srcV[i]);
     norms[vo+i]=hasN?nm.MultiplyVector(srcN[i]).normalized:Vector3.up;
     cols[vo+i]=hasC?it.color*srcC[i]:it.color;
     uvs[vo+i]=hasU?srcU[i]:Vector2.zero; }
    var srcT=itemTris[idx++];
    bool flip=m.determinant<0f;
    for(int i=0;i<srcT.Length;i+=3){
     tris[to+i]=vo+srcT[i];
     tris[to+i+1]=vo+srcT[flip?i+2:i+1];
     tris[to+i+2]=vo+srcT[flip?i+1:i+2]; }
    vo+=srcV.Length; to+=srcT.Length; }
   var mesh=new Mesh{name=name};
   mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
   mesh.vertices=verts; mesh.normals=norms; mesh.colors=cols;
   mesh.uv=uvs; mesh.triangles=tris; mesh.RecalculateBounds();
   return mesh; }
  public static int Combine(Transform root,string mergedName,
                            Func<Transform,bool> excludeSubtree=null){
   if(!root||root.Find(mergedName)) return 0; // once per root
   var groups=new Dictionary<string,List<CombineInstance>>();
   var groupMat=new Dictionary<string,Material>();
   var groupShadow=new Dictionary<string,UnityEngine.Rendering.ShadowCastingMode>();
   var groupRecv=new Dictionary<string,bool>();
   var vGroups=new Dictionary<string,List<VertexItem>>();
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
     if(IsVertexEligible(mats[sub])){
      string vk="v|"+(int)r.shadowCastingMode+"|"+(r.receiveShadows?1:0);
      if(!vGroups.TryGetValue(vk,out var vlist)){
       vGroups[vk]=vlist=new List<VertexItem>();
       groupShadow[vk]=r.shadowCastingMode; groupRecv[vk]=r.receiveShadows; }
      vlist.Add(new VertexItem{mesh=mf.sharedMesh,subMesh=sub,
       matrix=root.worldToLocalMatrix*mf.transform.localToWorldMatrix,
       color=mats[sub].color});
      continue; }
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
   foreach(var kv in vGroups){
    if(kv.Value.Count<2&&groups.Count>0){ /* single flat part: still
      merge it -- one vertex renderer replaces one colour renderer,
      never worse, and keeps the source-destroy logic uniform */ }
    var go=new GameObject(mergedName); go.transform.SetParent(root,false);
    go.AddComponent<MeshFilter>().sharedMesh=
      BuildVertexMesh(kv.Value,mergedName+"VertexMesh");
    var r=go.AddComponent<MeshRenderer>(); r.sharedMaterial=VertexMaterial;
    r.shadowCastingMode=groupShadow[kv.Key];
    r.receiveShadows=groupRecv[kv.Key];
    merged++; }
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
    else{ // p59: never take excluded/animated children down with a
     // merged parent part -- reparent them first (world pose kept)
     for(int i=mf.transform.childCount-1;i>=0;i--)
      mf.transform.GetChild(i).SetParent(mf.transform.parent,true);
     UnityEngine.Object.Destroy(mf.gameObject); }
   }
   return merged;
  }
 }
}
