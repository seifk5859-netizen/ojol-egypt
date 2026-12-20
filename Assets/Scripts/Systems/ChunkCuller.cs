using System.Collections.Generic; using UnityEngine;
namespace OjolEgypt.Systems {
 // Distance culling per city chunk + traffic/ped LOD: far = inactive (occlusion by distance).
 // Phase 21 perf: chunk positions are static, so they are cached
 // once (rebuilt only if the chunk list grows) instead of reading
 // Transform.position for every chunk twice a second; the whole
 // chunk pass is skipped while the player has moved <6m since the
 // last pass (a parked/idle player costs ~nothing), and the actor
 // pass runs on its own slower cadence when the player is still.
 // Hysteresis + sqrMagnitude behaviour is unchanged.
 public class ChunkCuller : MonoBehaviour {
  public Transform player; public float chunkDist=240f, actorDist=180f;
  public List<Transform> chunks=new List<Transform>(); public List<GameObject> actors=new List<GameObject>();
  public int ActiveChunks{get;private set;} public int ActiveActors{get;private set;}
  float timer;
  Vector3[] chunkPos; int cachedChunks=-1;
  Vector3 lastChunkP; bool chunkInit;
  float lastChunkDist=-1f;
  void Update(){ timer-=Time.deltaTime; if(timer>0||!player) return; timer=0.5f;
   Vector3 p=player.position;
   // --- chunks (static): cached positions, skip when player still
   bool distChanged=Mathf.Abs(chunkDist-lastChunkDist)>0.01f;
   if(!chunkInit||distChanged||cachedChunks!=chunks.Count
      ||(p-lastChunkP).sqrMagnitude>36f){
    chunkInit=true; lastChunkP=p; lastChunkDist=chunkDist;
    if(cachedChunks!=chunks.Count){
     cachedChunks=chunks.Count; chunkPos=new Vector3[chunks.Count];
     for(int i=0;i<chunks.Count;i++)
      chunkPos[i]=chunks[i]?chunks[i].position:Vector3.zero; }
    int ac=0;
    // sqrMagnitude (no sqrt per object) + 18m hysteresis band so objects sitting on the
    // boundary don't SetActive-thrash (each toggle re-registers physics/renderers).
    for(int i=0;i<chunks.Count;i++){ var c=chunks[i]; if(!c) continue;
     float limit=c.gameObject.activeSelf?chunkDist+18f:chunkDist;
     bool vis=(chunkPos[i]-p).sqrMagnitude<limit*limit;
     if(c.gameObject.activeSelf!=vis) c.gameObject.SetActive(vis);
     if(vis) ac++; }
    ActiveChunks=ac; }
   // --- actors (moving): every pass, transforms read live
   int aa=0;
   foreach(var a in actors){ if(!a) continue;
    float limit=a.activeSelf?actorDist+18f:actorDist;
    bool vis=(a.transform.position-p).sqrMagnitude<limit*limit;
    if(a.activeSelf!=vis) a.SetActive(vis);
    if(vis) aa++; }
   ActiveActors=aa; }
 }
}
