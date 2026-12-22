using System.Collections.Generic; using UnityEngine;
using UnityEngine.Rendering;
namespace OjolEgypt.Systems {
 // Distance culling per city chunk + traffic/ped LOD: far = inactive (occlusion by distance).
 // Phase 21 perf: chunk positions are static, so they are cached
 // once (rebuilt only if the chunk list grows) instead of reading
 // Transform.position for every chunk twice a second; the whole
 // chunk pass is skipped while the player has moved <6m since the
 // last pass (a parked/idle player costs ~nothing), and the actor
 // pass runs on its own slower cadence when the player is still.
 // Hysteresis + sqrMagnitude behaviour is unchanged.
 // Phase 60 perf: actor shadow-casting cutoff. QualitySettings.
 // shadowDistance already frustum-culls casters past it, but every
 // traffic/ped renderer inside it is still submitted to every shadow
 // cascade -- at 85-100% of shadow distance an actor's shadow is a
 // few texels in the outer cascade and invisible at play distance,
 // yet it costs a full shadow draw per merged batch. Actors past
 // shadowDist (PerformanceManager sets it to 85% of the preset/tier
 // shadow distance, 0 on Low) have their casters switched Off and
 // restored to their ORIGINAL mode when they come back inside it.
 // Renderer lists are cached per actor on first sight (no per-pass
 // GetComponentsInChildren), modes are written ONLY on a threshold
 // crossing, and an 8m hysteresis band stops boundary thrash (each
 // write rebuilds shadow render lists). Pooled/recycled actors keep
 // their slot; replaced/destroyed entries are detected and re-cached.
 public class ChunkCuller : MonoBehaviour {
  public Transform player; public float chunkDist=240f, actorDist=180f;
  // Phase 208 detail LOD: a chunk stays visible to chunkDist (building
  // mass/skyline), but its small stuff -- Combined groups whose bounds
  // are under 9m tall (p260: 7->9 keeps spawn renderer budget with 7 districts) (props, ground detail, awnings, stalls) and the
  // Arabic SignText meshes (unreadable past ~90m) -- is disabled past
  // detailDist from the chunk centre (near edge is ~32m closer, fog
  // starts at 165m). At spawn this hides most of the ~8.8M enabled
  // verts' far detail + ~100 sign draw calls with no visible change.
  // 15m hysteresis, writes only on crossing, stats for the test.
  public float detailDist=125f;
  public int DetailHiddenRenderers{get;private set;}
  public long DetailHiddenVerts{get;private set;}
  public int DetailToggles{get;private set;}
  Renderer[][] detailRends; long[][] detailVerts; bool[] detailOn;
  // Actor shadow cutoff in metres; <=0 = actors never cast (Low).
  // Clamped to QualitySettings.shadowDistance when that is smaller.
  public float shadowDist=47f;
  public List<Transform> chunks=new List<Transform>(); public List<GameObject> actors=new List<GameObject>();
  public int ActiveChunks{get;private set;} public int ActiveActors{get;private set;}
  // Phase 60 measurable stats (Phase60Test): actors currently casting,
  // their renderer count, actors visible but shadow-culled, and the
  // cumulative actor-level shadow flips after initialisation (must
  // stay flat while the player/actors are stationary -- hysteresis).
  public int ShadowCastingActors{get;private set;}
  public int ActiveShadowCasters{get;private set;}
  public int ShadowCulledActors{get;private set;}
  public int ShadowToggles{get;private set;}
  float timer;
  Vector3[] chunkPos; int cachedChunks=-1;
  Vector3 lastChunkP; bool chunkInit;
  float lastChunkDist=-1f, lastDetailDist=-1f;
  void BuildDetailCache(int i,Transform chunk){
   var list=new List<Renderer>(); var verts=new List<long>();
   foreach(var r in chunk.GetComponentsInChildren<Renderer>(true)){
    bool detail=r.gameObject.name=="SignText"
      ||(r.gameObject.name=="Combined"&&r.bounds.size.y<10f);
    if(!detail) continue;
    list.Add(r);
    var mf=r.GetComponent<MeshFilter>();
    verts.Add(mf&&mf.sharedMesh?mf.sharedMesh.vertexCount:0); }
   detailRends[i]=list.ToArray(); detailVerts[i]=verts.ToArray(); }
  // Per-actor shadow cache, parallel to `actors` by index.
  GameObject[] actorRef; Transform[] actorTr;
  Renderer[][] casters; ShadowCastingMode[][] casterMode;
  bool[] shadowOn, shadowInit;
  void EnsureActorCache(){
   if(actorRef!=null&&actorRef.Length==actors.Count) return;
   int n=actors.Count, keep=actorRef!=null?Mathf.Min(n,actorRef.Length):0;
   var nRef=new GameObject[n]; var nTr=new Transform[n];
   var nCast=new Renderer[n][]; var nMode=new ShadowCastingMode[n][];
   var nOn=new bool[n]; var nInit=new bool[n];
   for(int i=0;i<keep;i++) if(ReferenceEquals(actorRef[i],actors[i])){
    nRef[i]=actorRef[i]; nTr[i]=actorTr[i]; nCast[i]=casters[i];
    nMode[i]=casterMode[i]; nOn[i]=shadowOn[i]; nInit[i]=shadowInit[i]; }
   actorRef=nRef; actorTr=nTr; casters=nCast; casterMode=nMode;
   shadowOn=nOn; shadowInit=nInit; }
  void BuildCasterCache(int i,GameObject a){
   // Include inactive children (sirens, lamps toggled later) so the
   // restore covers them; only original casters are ever touched --
   // renderers authored Off (glass, markers, glow) stay Off.
   var all=a.GetComponentsInChildren<Renderer>(true);
   int n=0; for(int k=0;k<all.Length;k++)
    if(all[k].shadowCastingMode!=ShadowCastingMode.Off) n++;
   casters[i]=new Renderer[n]; casterMode[i]=new ShadowCastingMode[n];
   int w=0; for(int k=0;k<all.Length;k++)
    if(all[k].shadowCastingMode!=ShadowCastingMode.Off){
     casters[i][w]=all[k]; casterMode[i][w]=all[k].shadowCastingMode; w++; } }
  void ApplyShadow(int i,bool on){
   var list=casters[i]; if(list==null) return;
   for(int k=0;k<list.Length;k++){ var r=list[k]; if(!r) continue;
    r.shadowCastingMode=on?casterMode[i][k]:ShadowCastingMode.Off; } }
  public void ForceRefresh(){ timer=0f; Update(); } // p282 trailer stop teleport
 void Update(){ timer-=Time.deltaTime; if(timer>0||!player) return; timer=0.5f;
   Vector3 p=player.position;
   // --- chunks (static): cached positions, skip when player still
   bool distChanged=Mathf.Abs(chunkDist-lastChunkDist)>0.01f
     ||Mathf.Abs(detailDist-lastDetailDist)>0.01f;
   if(!chunkInit||distChanged||cachedChunks!=chunks.Count
      ||(p-lastChunkP).sqrMagnitude>36f){
    chunkInit=true; lastChunkP=p; lastChunkDist=chunkDist;
    lastDetailDist=detailDist;
    if(cachedChunks!=chunks.Count){
     cachedChunks=chunks.Count; chunkPos=new Vector3[chunks.Count];
     detailRends=new Renderer[chunks.Count][];
     detailVerts=new long[chunks.Count][];
     detailOn=new bool[chunks.Count];
     for(int i=0;i<chunks.Count;i++){ detailOn[i]=true;
      chunkPos[i]=chunks[i]?chunks[i].position:Vector3.zero; } }
    float chunkOnSq=chunkDist*chunkDist;
    float chunkOff=chunkDist+18f, chunkOffSq=chunkOff*chunkOff;
    float detOnSq=detailDist*detailDist;
    float detOff=detailDist+15f, detOffSq=detOff*detOff;
    int ac=0, hiddenR=0; long hiddenV=0;
    // sqrMagnitude (no sqrt per object) + 18m hysteresis band so objects sitting on the
    // boundary don't SetActive-thrash (each toggle re-registers physics/renderers).
    for(int i=0;i<chunks.Count;i++){ var c=chunks[i]; if(!c) continue;
     var go=c.gameObject; bool was=go.activeSelf;
     float dSq=(chunkPos[i]-p).sqrMagnitude;
     bool vis=dSq<(was?chunkOffSq:chunkOnSq);
     if(was!=vis) go.SetActive(vis);
     if(vis){ ac++;
      if(detailRends[i]==null) BuildDetailCache(i,c);
      bool want=dSq<(detailOn[i]?detOffSq:detOnSq);
      if(want!=detailOn[i]){ detailOn[i]=want; DetailToggles++;
       var list=detailRends[i];
       for(int k=0;k<list.Length;k++) if(list[k]) list[k].enabled=want; }
      if(!detailOn[i]){ hiddenR+=detailRends[i].Length;
       var vv=detailVerts[i];
       for(int k=0;k<vv.Length;k++) hiddenV+=vv[k]; } } }
    ActiveChunks=ac; DetailHiddenRenderers=hiddenR;
    DetailHiddenVerts=hiddenV; }
   // --- actors (moving): every pass, transforms read live
   EnsureActorCache();
   float actorOnSq=actorDist*actorDist;
   float actorOff=actorDist+18f, actorOffSq=actorOff*actorOff;
   float effShadow=shadowDist;
   float qsShadow=QualitySettings.shadowDistance;
   if(qsShadow>0f&&qsShadow<effShadow) effShadow=qsShadow;
   float shadowOnSq=effShadow>0f?effShadow*effShadow:-1f;
   float shadowOff=effShadow+8f;
   float shadowOffSq=effShadow>0f?shadowOff*shadowOff:-1f;
   int aa=0, castActors=0, castRenderers=0, culledActors=0;
   for(int i=0;i<actors.Count;i++){ var a=actors[i];
    if(!ReferenceEquals(actorRef[i],a)){ // replaced/recycled slot
     actorRef[i]=a; actorTr[i]=a?a.transform:null;
     casters[i]=null; casterMode[i]=null; shadowInit[i]=false; }
    if(!a) continue; // destroyed entry: skip, keep list shape for UI/tests
    if(!actorTr[i]) actorTr[i]=a.transform;
    bool was=a.activeSelf;
    float dSq=(actorTr[i].position-p).sqrMagnitude;
    bool vis=dSq<(was?actorOffSq:actorOnSq);
    if(vis){
     aa++;
     if(casters[i]==null) BuildCasterCache(i,a);
     // Desired shadow state with hysteresis: on inside shadowDist,
     // off past shadowDist+8, unchanged in between. First sight uses
     // the band midpoint so a boundary actor starts settled.
     bool want;
     if(effShadow<=0f) want=false;
     else if(!shadowInit[i]){ float mid=effShadow+4f; want=dSq<mid*mid; }
     else if(shadowOn[i]) want=dSq<shadowOffSq;
     else want=dSq<shadowOnSq;
     if(!shadowInit[i]){ shadowInit[i]=true; shadowOn[i]=want;
      if(!want) ApplyShadow(i,false); } // authored modes already on
     else if(want!=shadowOn[i]){ shadowOn[i]=want; ShadowToggles++;
      ApplyShadow(i,want); }
     if(shadowOn[i]){ castActors++;
      var list=casters[i];
      for(int k=0;k<list.Length;k++) if(list[k]) castRenderers++; }
     else if(casters[i].Length>0) culledActors++;
    }
    // Shadow state is settled BEFORE activation so a reappearing
    // actor never renders one frame with the wrong casters.
    if(was!=vis) a.SetActive(vis); }
   ActiveActors=aa; ShadowCastingActors=castActors;
   ActiveShadowCasters=castRenderers; ShadowCulledActors=culledActors; }
 }
}
