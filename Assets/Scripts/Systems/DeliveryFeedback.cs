using UnityEngine;
namespace OjolEgypt.Systems {
 // Phase 202 BIG LEAP 8: pickup/delivery juice. One pooled ParticleSystem
 // (single renderer) bursts Wasselha orange/navy/gold confetti at the
 // rider: small pop on pickup, big celebration on delivery, synced with
 // the existing chime/cash audio + Toast cash punch in Bootstrap.
 public class DeliveryFeedback : MonoBehaviour {
  public static DeliveryFeedback I;
  ParticleSystem ps; public int LastBurst { get; private set; }
  public float LastBurstAt { get; private set; } = -99f;
  void Awake() {
   I = this;
   var go = new GameObject("Confetti");
   go.transform.SetParent(transform, false);
   ps = go.AddComponent<ParticleSystem>();
   var main = ps.main;
   main.playOnAwake = false; main.loop = false;
   main.duration = 1.2f; main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.3f);
   main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 5.5f);
   main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.17f);
   main.gravityModifier = 0.85f; main.maxParticles = 220;
   main.simulationSpace = ParticleSystemSimulationSpace.World;
   var cols = new ParticleSystem.MinMaxGradient(
     new Color(1f, 0.45f, 0.08f), new Color(1f, 0.78f, 0.15f));
   cols.mode = ParticleSystemGradientMode.RandomColor;
   main.startColor = cols;
   var shape = ps.shape;
   shape.shapeType = ParticleSystemShapeType.Cone;
   shape.angle = 38f; shape.radius = 0.25f;
   var rot = ps.rotationOverLifetime;
   rot.enabled = true;
   rot.z = new ParticleSystem.MinMaxCurve(-540f, 540f);
   var size = ps.sizeOverLifetime; size.enabled = true;
   size.size = new ParticleSystem.MinMaxCurve(1f,
     AnimationCurve.EaseInOut(0f, 1f, 1f, 0.25f));
   var rend = go.GetComponent<ParticleSystemRenderer>();
   var sh = Shader.Find("Sprites/Default")
            ?? Shader.Find("Particles/Standard Unlit");
   if (sh) { rend.material = new Material(sh); rend.material.color = new Color(1f,0.55f,0.1f); }
   rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
   rend.receiveShadows = false;
  }
  public void Burst(Vector3 pos, bool big) {
   if (!ps) return;
   ps.transform.position = pos + Vector3.up * 1.5f;
   ps.transform.rotation = Quaternion.Euler(-90f, 0f, 0f); // cone up
   LastBurst = big ? 90 : 34;
   LastBurstAt = Time.time;
   ps.Emit(LastBurst);
  }
 }
}
