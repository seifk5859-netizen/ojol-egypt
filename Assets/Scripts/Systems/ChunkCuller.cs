using System.Collections.Generic; using UnityEngine;
namespace OjolEgypt.Systems {
 // Distance culling per city chunk + traffic/ped LOD: far = inactive (occlusion by distance).
 public class ChunkCuller : MonoBehaviour {
  public Transform player; public float chunkDist=240f, actorDist=180f;
  public List<Transform> chunks=new List<Transform>(); public List<GameObject> actors=new List<GameObject>();
  float timer;
  void Update(){ timer-=Time.deltaTime; if(timer>0||!player) return; timer=0.5f;
   foreach(var c in chunks){ if(!c) continue;
    bool vis=Vector3.Distance(player.position,c.position)<chunkDist;
    if(c.gameObject.activeSelf!=vis) c.gameObject.SetActive(vis); }
   foreach(var a in actors){ if(!a) continue;
    bool vis=Vector3.Distance(player.position,a.transform.position)<actorDist;
    if(a.activeSelf!=vis) a.SetActive(vis); } }
 }
}
