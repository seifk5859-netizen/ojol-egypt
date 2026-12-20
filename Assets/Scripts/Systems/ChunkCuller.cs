using System.Collections.Generic; using UnityEngine;
namespace OjolEgypt.Systems {
 // Distance culling per city chunk + traffic/ped LOD: far = inactive (occlusion by distance).
 public class ChunkCuller : MonoBehaviour {
  public Transform player; public float chunkDist=240f, actorDist=180f;
  public List<Transform> chunks=new List<Transform>(); public List<GameObject> actors=new List<GameObject>();
  public int ActiveChunks{get;private set;} public int ActiveActors{get;private set;}
  float timer;
  void Update(){ timer-=Time.deltaTime; if(timer>0||!player) return; timer=0.5f;
   Vector3 p=player.position; int ac=0, aa=0;
   // sqrMagnitude (no sqrt per object) + 18m hysteresis band so objects sitting on the
   // boundary don't SetActive-thrash (each toggle re-registers physics/renderers).
   foreach(var c in chunks){ if(!c) continue;
    float limit=c.gameObject.activeSelf?chunkDist+18f:chunkDist;
    bool vis=(c.position-p).sqrMagnitude<limit*limit;
    if(c.gameObject.activeSelf!=vis) c.gameObject.SetActive(vis);
    if(vis) ac++; }
   foreach(var a in actors){ if(!a) continue;
    float limit=a.activeSelf?actorDist+18f:actorDist;
    bool vis=(a.transform.position-p).sqrMagnitude<limit*limit;
    if(a.activeSelf!=vis) a.SetActive(vis);
    if(vis) aa++; }
   ActiveChunks=ac; ActiveActors=aa; }
 }
}
