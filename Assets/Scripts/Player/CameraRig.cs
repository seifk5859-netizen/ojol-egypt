using System; using UnityEngine;
using OjolEgypt.AI; using OjolEgypt.Vehicle; using OjolEgypt.Core;
namespace OjolEgypt.Player {
 public enum CameraMode { ChaseNear, ChaseFar, Hood, Cinematic, Top, FirstPerson }
 // Phase 15B: default is now the close chase (the old 8.4m far default
 // left the bike tiny in frame); both chase distances pulled in ~30%,
 // base FOV narrowed so the rider reads bigger, speed pull-back and
 // look-ahead trimmed, FOV kick double-smoothed (smoothed speed input +
 // SmoothDamp with a slow release), zoom damped, slight over-shoulder
 // offset in chase so the road ahead stays visible past the rider.
 // Phase 14 camera (6 modes: chase near/far, hood, first-person,
 // cinematic auto-orbit, top-down): critically-damped follow (exp
 // smoothing, no overshoot), drag targets damped separately so touch/
 // mouse orbit has no jitter, speed-widened FOV (widens fast, narrows
 // slowly, capped), look-ahead into velocity plus a lean-into-corner
 // offset, slight distance pull-back at speed, and sphere-cast collision
 // pull-in (fast in, eased out, never collapses into the rider's head)
 // on every orbit mode. Manual drag (fed by PlayerController via
 // AddOrbit, incl. pinch zoom) temporarily overrides the auto-centre
 // behind the bike; it eases back after a couple of seconds so the
 // player never fights the camera. PhotoMode still wins by running
 // after us (PlayerController skips the rig while its panel is open).
 // Phase 19C: collision pull-in eased proportionally (was a near-snap
 // at 26 frac/s), push-out a touch quicker, plus an overlap guard so
 // the near plane never sits inside a wall after a hard pull-in; FOV
 // kick trimmed (+7.5 chase), chase a hair farther with more shoulder
 // so the box clears the road centre, zoom steps finer.
 // Phase 20: follow softened (chase pivot stiffness 20/15 -> 14/12,
 // heading recentre 1.5..3.8 -> 1.2..3.2, drag damp 16 -> 14) so the
 // camera glides instead of tracking every bump; speed FOV is now a
 // whisper (+5.5 chase / +5 FP, slower in AND out, caps 70/75) not a
 // zoom pump; collision boom minimum raised 0.9 -> 1.45m in chase
 // (1.1 elsewhere) with a fatter cast/guard sphere, so a hard pull-in
 // in a حارة stops behind the delivery box instead of inside it, and
 // the shoulder offset 0.42 -> 0.50 keeps the box off the road centre.
 // Mode names in plain Egyptian: جادون for the handlebar view.
 // Phase 21 alley camera: the phase-17 alley zoom only reacted
 // AFTER the boom was already squeezed, so entering a حارة still
 // framed a wall for a beat and the camera hugged whichever side
 // the bike entered on. Now two throttled side probes (10Hz, 3m)
 // detect the narrow street proactively: the camera pulls in
 // ~26%, rises, centres itself between the walls (damped lateral
 // shift from the probe distances), drops the shoulder offset,
 // widens FOV a touch, looks further down the alley and recentres
 // heading faster so it aligns with the حارة instead of the wall.
 // The near-plane overlap guard also treats traffic as solid, so
 // the camera no longer sits inside a passing pickup.
 // Phase 17: mode blends are timed per transition (chase<->chase quick,
 // hood/FP slower, top slowest) with the FOV gliding at blend speed
 // instead of lagging behind; cinematic entry no longer snaps pitch
 // and its orbit slows at riding speed; alley auto-zoom — when the
 // collision boom is pulled in, the camera also rises a few degrees,
 // widens FOV slightly and drops the shoulder offset so a narrow
 // حارة opens up instead of framing a wall; speed FOV uses a curve so
 // mid-speed reads, still capped and double-smoothed.
 public class CameraRig : MonoBehaviour {
  public static CameraRig Current { get; private set; }
  public Transform target;              // player root (follows bike / on foot)
  public MotorbikeController bike;
  public PlayerController player;
  public CameraMode Mode { get; private set; } = CameraMode.ChaseNear;
  public event Action<CameraMode> OnModeChanged;
  public float Fov => cam ? cam.fieldOfView : 0f;
  public float Yaw => yaw;
  public string ModeLabel => Mode switch {
    CameraMode.ChaseNear => "◉ كاميرا قريبة",
    CameraMode.ChaseFar  => "◉ كاميرا بعيدة",
    CameraMode.Hood      => "🏍 على الجادون",
    CameraMode.FirstPerson => "🪖 منظور السواق",
    CameraMode.Cinematic => "🎬 كاميرا سينمائية",
    _                    => "🗺 كاميرا من فوق" };

  Camera cam; Transform camT;
  float yaw, pitch = 11f, manualTimer, shake;
  float distScale = 1f, distScaleT = 1f; // zoom target, damped (no step)
  float fovVel, fwdKmhSm, shoulderSm, rollSm; // FOV SmoothDamp + smoothed inputs
  float alleySm, nightSm, blendDur=0.45f; // alley auto-zoom amount / blend length
  public float AlleyAmount => alleySm; // phase21, for tests/HUD
  public float NightAmount => nightSm; // phase66, for tests/HUD
  public float SpeedAmount => Mathf.Clamp01(fwdKmhSm/115f); // phase23, for tests/HUD
  // phase212 camera leap: hold-to-look-back (B / dpad-down / touch eye),
  // smoothed 0..1 so the view swings round and back, never cuts.
  bool lookBackHeld; float lookBackSm;
  public float LookBackAmount => lookBackSm;
  public bool IsLookBack => lookBackHeld;
  public void SetLookBack(bool on) => lookBackHeld = on;
  float alleyProbeTimer, alleyL=99f, alleyR=99f, alleyCentreSm;
  readonly RaycastHit[] probeHits = new RaycastHit[8];
  float yawT, pitchT = 11f; // drag targets, damped into yaw/pitch (no jitter)
  float hoodYaw, hoodPitch;             // look-around offsets, decay to centre
  Vector3 pivotSm; bool pivotInit;
  // phase 12: 0.35s pose blend on mode switch (no hard cut between views)
  Vector3 blendOffset; Quaternion blendRot; float blendT=1f; // offset from pivot, so the blend tracks a moving bike
  readonly RaycastHit[] hits = new RaycastHit[16];
  readonly Collider[] overlap = new Collider[8]; // phase19C near-plane guard

  // per-mode framing: distance, default pitch, base FOV, follow stiffness
  static void Frame(CameraMode m, out float dist, out float defPitch,
                    out float baseFov, out float stiff) {
    switch (m) {
      // Phase 15B framing: near 3.9m/FOV57 fills ~1/3 of frame height
      // with bike+rider; far is the old near; cinematic closer too.
      // phase 18: a touch farther/higher + stronger shoulder offset so
      // the delivery box stops filling the centre and hiding the road
      case CameraMode.ChaseNear: dist=5.4f; defPitch=14f; baseFov=57f; stiff=14f; break; // p43 pulled back, box clear of centre
      case CameraMode.Hood:      dist=0f;    defPitch=6f;  baseFov=64f; stiff=40f; break; // p212 eye past mirrors
      case CameraMode.FirstPerson: dist=0f;  defPitch=5f;  baseFov=68f; stiff=40f; break;
      case CameraMode.Cinematic: dist=7.6f;  defPitch=12f; baseFov=47f; stiff=6f;  break; // p212 slower dolly
      case CameraMode.Top:       dist=30f;   defPitch=76f; baseFov=55f; stiff=9f;  break; // p212 wider map view
      default:                   dist=6.6f;  defPitch=15f; baseFov=60f; stiff=12f; break;
    }
  }
  void Awake() { Current = this; }
  void OnDestroy() { if (Current == this) Current = null; }
  bool EnsureCam() {
    if (camT) return true;
    cam = GetComponentInChildren<Camera>();
    if (!cam) return false;
    camT = cam.transform; cam.nearClipPlane = 0.08f;
    if (target) { pivotSm = target.position; pivotInit = true;
      yaw = yawT = target.eulerAngles.y; }
    return true;
  }
  public void SetMode(CameraMode m) {
    if (m == Mode) return;
    if (EnsureCam()) { blendOffset = camT.position - pivotSm;
      blendRot = camT.rotation; blendT = 0f;
      // bigger viewpoint change = longer glide; chase<->chase is a nudge
      bool fpOld = Mode == CameraMode.Hood || Mode == CameraMode.FirstPerson;
      bool fpNew = m == CameraMode.Hood || m == CameraMode.FirstPerson;
      blendDur = (m == CameraMode.Top || Mode == CameraMode.Top) ? 0.7f
        : (fpOld != fpNew || m == CameraMode.Cinematic
           || Mode == CameraMode.Cinematic) ? 0.55f : 0.35f; }
    Mode = m; hoodYaw = hoodPitch = 0f; // keep frac: ease out, never clip
    Frame(m, out _, out float dp, out _, out _);
    if (m != CameraMode.Cinematic) pitchT = dp; // eased in Tick, no snap
    manualTimer = 0f; // let auto-centre carry the transition
    OnModeChanged?.Invoke(m);
  }
  public void Cycle() => SetMode((CameraMode)(((int)Mode + 1) % 6));
  public bool IsFirstPerson => Mode == CameraMode.FirstPerson;
  public float BlendT => blendT;
  // Drag orbit. Sensitivity is applied by the caller (settings slider).
  public void AddOrbit(float dYaw, float dPitch) {
    manualTimer = 2.5f;
    bool fpActive = (Mode == CameraMode.Hood || Mode == CameraMode.FirstPerson)
                    && (!player || player.Riding);
    if (fpActive) {
      hoodYaw = Mathf.Clamp(hoodYaw + dYaw, -65f, 65f);
      hoodPitch = Mathf.Clamp(hoodPitch + dPitch, -28f, 32f);
    } else {
      yawT += dYaw;
      pitchT = Mathf.Clamp(pitchT + dPitch, Mode == CameraMode.Top ? 45f : -8f,
                           Mode == CameraMode.Top ? 85f : 58f);
    }
  }
  public void Zoom(float steps) => // scroll/pinch, orbit modes (not hood/FP);
    distScaleT = Mathf.Clamp(distScaleT - steps * 0.10f, 0.55f, 1.45f); // damped in Tick
  public void AddShake(float amount) =>
    shake = Mathf.Min(0.6f, shake + amount * Accessibility.ShakeScale); // p225
  public void Snap() { frac = 1f; blendT = 1f; manualTimer = 0f;
    distScale = distScaleT = 1f; fovVel = 0f; fwdKmhSm = 0f; shoulderSm = 0f;
    rollSm = 0f; alleySm = 0f; nightSm = 0f; alleyCentreSm = 0f;
    lookBackHeld = false; lookBackSm = 0f; // p212
    alleyL = alleyR = 99f; alleyProbeTimer = 0f;
    if (target) { pivotSm = target.position;
      pivotInit = true; yaw = yawT = target.eulerAngles.y; } }

  static float Damp(float cur, float target, float rate, float dt) =>
    Mathf.Lerp(cur, target, 1f - Mathf.Exp(-rate * dt));
  static float DampAngle(float cur, float target, float rate, float dt) =>
    cur + Mathf.DeltaAngle(cur, target) * (1f - Mathf.Exp(-rate * dt));

  // Called from PlayerController.LateUpdate (after movement, before render).
  public void Tick(float dt) {
    if (OjolEgypt.Systems.StoryDialogue.I && OjolEgypt.Systems.StoryDialogue.I.CutsceneActive) return; // p264 story cutscene owns camera
    if (!target || !EnsureCam() || dt <= 0f) return;
    dt = Mathf.Min(dt, 0.05f);
    manualTimer -= dt;
    // p212 look-back swing: fast enough to check traffic, eased both ways
    lookBackSm = Damp(lookBackSm, lookBackHeld ? 1f : 0f,
                      lookBackHeld ? 7f : 5f, dt);
    if (!lookBackHeld && lookBackSm < 0.002f) lookBackSm = 0f;
    float lb = lookBackSm * lookBackSm * (3f - 2f * lookBackSm); // smoothstep
    float yawEff = yaw + 180f * lb; // orbit modes swing round the bike
    bool riding = !player || player.Riding;
    float speedKmh = riding && bike ? bike.SpeedKmh : 0f;
    Frame(Mode, out float dist, out float defPitch, out float baseFov,
          out float stiff);
    if (!riding && Mode != CameraMode.Top) dist *= 0.72f; // tighter on foot
    // phase66 night camera: p65 night shot sat on the delivery-box lid
    // (overlap guard + dark foreground). After dark the chase pulls
    // back/up, shoulders over further and looks down-road so the lit
    // street, not the box, fills the frame. Smooth dusk transition.
    float hour66 = SaveSystem.Data.dayTime;
    float nightT = hour66 > 18.2f && hour66 < 23.9f
      ? Mathf.Clamp01((hour66 - 18.2f) / 1.2f)
      : hour66 < 6.2f ? Mathf.Clamp01((6.2f - hour66) / 1.2f) : 0f;
    nightSm = Damp(nightSm, nightT, 1.6f, dt);
    bool chase66 = Mode == CameraMode.ChaseNear || Mode == CameraMode.ChaseFar
                   || Mode == CameraMode.Cinematic;
    if (chase66) { dist *= 1f + nightSm * 0.16f; defPitch += nightSm * 3.5f; }

    // ---- heading follow ---------------------------------------------------
    if (manualTimer > 0f && !(riding && (Mode == CameraMode.Hood
        || Mode == CameraMode.FirstPerson))) { // on foot hood/FP orbit too
      // damped drag: raw touch/mouse deltas never reach the camera raw
      yaw = DampAngle(yaw, yawT, 14f, dt); // phase20: softer drag glide
      pitch = Damp(pitch, pitchT, 14f, dt);
    } else if (Mode == CameraMode.Cinematic) {
      if (manualTimer <= 0f) {
        // slow auto-orbit, slower while actually riding fast so the
        // view does not swing across traffic; pitch eases to the sway
        // (direct assignment snapped on mode entry)
        yaw += dt * Mathf.Lerp(9f, 4f, Mathf.Clamp01(speedKmh / 70f));
        pitch = Damp(pitch, 15f + Mathf.Sin(Time.time * 0.16f) * 7f,
                     2.5f, dt); }
      yawT = yaw; pitchT = pitch;
      dist *= 1f + Mathf.Sin(Time.time * 0.09f) * 0.16f;
    } else if (manualTimer <= 0f && !(riding && (Mode == CameraMode.Hood
               || Mode == CameraMode.FirstPerson))) {
      // ease back behind the direction of travel; stiffer at speed so fast
      // corners don't leave the camera staring at a wall, looser at a crawl
      // so low-speed manoeuvring doesn't swing the view around.
      float heading = riding && bike ? bike.transform.eulerAngles.y
                                     : target.eulerAngles.y;
      float rate = riding ? Mathf.Lerp(1.2f, 3.2f, Mathf.Clamp01(speedKmh / 70f))
                            + (bike ? Mathf.Abs(bike.LeanDegrees) / 32f * 1.0f : 0f)
                            + alleySm * 1.4f // phase21: align with the حارة, not its wall
                          : 0.9f; // lean = turning: recentre sooner in alleys
      if (riding || (player && player.FootSpeed > 0.6f))
        yaw = DampAngle(yaw, heading, rate, dt);
      // faster when far (mode switch to Top), gentle for small corrections
      pitch = Damp(pitch, defPitch,
                   Mathf.Abs(pitch - defPitch) > 25f ? 5f : 2.2f, dt);
      yawT = yaw; pitchT = pitch; // next drag starts from here, no jump
    }
    hoodYaw = Damp(hoodYaw, 0f, manualTimer > 0f ? 0.4f : 3.5f, dt);
    hoodPitch = Damp(hoodPitch, 0f, manualTimer > 0f ? 0.4f : 3.5f, dt);

    // ---- smoothed pivot ---------------------------------------------------
    Vector3 pivotTarget = target.position + Vector3.up * 1.45f; // phase18: frame bike+road, not sky
    if (!pivotInit) { pivotSm = pivotTarget; pivotInit = true; }
    pivotSm = Vector3.Lerp(pivotSm, pivotTarget, 1f - Mathf.Exp(-stiff * dt));
    // never let damping lag put the pivot metres behind at full speed
    pivotSm = Vector3.MoveTowards(pivotSm, pivotTarget,
                                  Mathf.Max(0f, Vector3.Distance(pivotSm, pivotTarget) - 1.0f));

    Vector3 lookTarget;
    if ((Mode == CameraMode.Hood || Mode == CameraMode.FirstPerson) && bike && riding) {
      // Hood: low over the cowl, bars fill the frame bottom, little roll.
      // FirstPerson: rider's eyes, full lean roll, look-around offsets.
      // p212: old hood eye sat INSIDE the windshield/mirrors (giant black
      // lollipops filled phase212-before hood/fp shots). Hood eye now sits
      // ahead of the screen over the front cowl; FP eye forward of the
      // mirror stalks, so bars/mirrors frame the bottom instead of blocking.
      Vector3 eye = Mode == CameraMode.Hood
        ? bike.transform.TransformPoint(new Vector3(0f, 1.16f, 0.98f))
        : bike.transform.TransformPoint(new Vector3(0f, 1.64f, 0.34f));
      camT.position = Vector3.Lerp(camT.position, eye,
                                    1f - Mathf.Exp(-60f * dt)); // near-rigid: no swim/clip into bars
      float roll = bike.LeanDegrees *
                   (Mode == CameraMode.Hood ? 0.18f : 0.55f);
      alleySm = Damp(alleySm, 0f, 3f, dt); // no stale alley widen on exit
      camT.rotation = bike.transform.rotation *
        Quaternion.Euler(defPitch + hoodPitch, hoodYaw + 180f * lb,
                         roll * (1f - lb)); // p212 look over shoulder
      lookTarget = camT.position + camT.forward * 10f;
    } else {
      // hood/FP on foot: dist is 0 in the frame table, use a close chase;
      // chase modes pull back slightly at speed so traffic reads earlier
      distScale = Damp(distScale, distScaleT, 9f, dt); // smooth zoom glide
      float d = (dist > 0f ? dist : 3.6f) * distScale *
        (riding && Mode != CameraMode.Top
          ? 1f + Mathf.Clamp01(speedKmh / 115f) * 0.18f : 1f); // phase23: real speed pull-back, traffic reads earlier
      // alley camera (phase21): side probes + boom squeeze drive
      // alleySm; the camera pulls in, rises and centres between
      // the walls (FOV widens below) so the alley ahead reads
      // instead of the wall behind. In fast, out slower.
      if (Mode != CameraMode.Top) ProbeAlley(dt);
      float alleyT = Mode != CameraMode.Top ? AlleyTarget() : 0f;
      alleySm = Damp(alleySm, alleyT, alleyT > alleySm ? 7f : 2.2f, dt); // p219 engage before wall fills frame
      d *= 1f - alleySm * 0.30f;
      float centreT = alleyL < 3f && alleyR < 3f
        ? Mathf.Clamp((alleyR - alleyL) * 0.5f, -0.8f, 0.8f) * alleySm : 0f;
      alleyCentreSm = Damp(alleyCentreSm, centreT, 3f, dt);
      float usePitch = Mode == CameraMode.Top ? pitch
        : (dist > 0f ? pitch : 14f) + alleySm * 7f;
      // Top uses pitch too (drag used to do nothing there); at the 72-degree
      // default this matches the old fixed offset.
      // over-shoulder: chase sits a touch right of the rider (fades out
      // while the player drag-orbits, and in top/cinematic), so at 3.9m
      // the delivery box doesn't hide the road ahead
      bool chase = Mode == CameraMode.ChaseNear || Mode == CameraMode.ChaseFar;
      shoulderSm = Damp(shoulderSm,
        chase && manualTimer <= 0f ? (0.50f + nightSm * 0.18f) * (1f - alleySm) * (1f - lb) : 0f, 3.5f, dt);
      Vector3 offset = Quaternion.Euler(usePitch, yawEff, 0f) *
                       new Vector3(shoulderSm + alleyCentreSm, 0f,
                                   Mode == CameraMode.Top ? -d * 1.05f : -d);
      Vector3 desired = pivotSm + offset;
      Vector3 pos = desired;
      if (Mode != CameraMode.Top) pos = Collide(pivotSm, desired, dt);
      pos.y = Mathf.Max(pos.y, 0.35f); // never under the street
      camT.position = pos;
      // look slightly ahead of travel so corners open up early
      Vector3 vel = riding && bike ? bike.Velocity : Vector3.zero;
      Vector3 ahead = Vector3.ClampMagnitude(
        new Vector3(vel.x, 0f, vel.z) * 0.20f, 2.4f) * // phase23 longer look-ahead at speed
        (manualTimer > 0f ? 0.3f : 1f); // trimmed: bike stays centred/big
      // lean into the corner: look toward the inside of the turn
      Vector3 corner = riding && bike && Mode != CameraMode.Top
        ? bike.transform.right *
          Mathf.Clamp(-bike.LeanDegrees / 32f, -1f, 1f) * 0.55f
        : Vector3.zero;
      // phase21: in an alley look further down it (bike drops in
      // frame, exit/props read earlier) instead of at the box
      Vector3 nightLook = chase66
        ? Quaternion.Euler(0f, yawEff, 0f) * Vector3.forward * (nightSm * 1.5f)
          - Vector3.up * (nightSm * 0.10f) : Vector3.zero; // phase66
      Vector3 alleyLook = Mode != CameraMode.Top
        ? Quaternion.Euler(0f, yawEff, 0f) * Vector3.forward * (alleySm * 1.3f)
          - Vector3.up * (alleySm * 0.12f) : Vector3.zero;
      lookTarget = pivotSm - Vector3.up * 0.05f + // frame the bike, not the sky
                   (Mode == CameraMode.Top
                     ? Quaternion.Euler(0f, yawEff, 0f) * Vector3.forward * 5f
                     : ahead * (1f - lb) + corner * (1f - lb) + alleyLook + nightLook);
      camT.LookAt(lookTarget);
      // phase 16: a whisper of camera roll into the lean (chase/
      // cinematic only, damped, capped ~2deg) so corners feel
      // banked instead of the horizon staying dead level
      float rollTarget = riding && bike && Mode != CameraMode.Top
        ? Mathf.Clamp(bike.LeanDegrees * 0.11f, -3.6f, 3.6f) : 0f;
      rollSm = Damp(rollSm, rollTarget, 5f, dt);
      if (Mathf.Abs(rollSm) > 0.01f)
        camT.rotation = camT.rotation *
          Quaternion.AngleAxis(rollSm, Vector3.forward);
    }

    // ---- speed FOV + impact shake ----------------------------------------
    float fwdKmh = riding && bike ? Mathf.Max(0f, bike.ForwardSpeedKmh) : 0f;
    // smooth the speed feeding the kick first: throttle blips and bumps
    // must not pump the FOV frame to frame
    // phase 16: kick is now a subtle speed cue, not a zoom pump
    // (+9deg chase / +8 FP at full speed, slower in and out)
    fwdKmhSm = Damp(fwdKmhSm, fwdKmh, fwdKmh > fwdKmhSm ? 1.8f : 1.0f, dt);
    bool fp = Mode == CameraMode.Hood || Mode == CameraMode.FirstPerson;
    // curved kick: mid-speed already reads, top end still capped;
    // alley squeeze widens a touch more (orbit modes only)
    float kick = nightSm * 2.0f + Mathf.Pow(Mathf.Clamp01(fwdKmhSm / 115f), 0.85f) *
                 (fp ? 8f : 9f) + (fp ? 0f : alleySm * 3.5f) // p202 speed rush
                 + (Mode == CameraMode.Cinematic
                    ? Mathf.Sin(Time.time * 0.11f) * 2.2f : 0f); // p212 cinematic FOV breathing
    float fovTarget = Mathf.Min(baseFov + kick, fp ? 78f : 74f);
    // critically-damped glide: widens with a rush, narrows slowly (no
    // pumping when the rider lifts off for a corner), never overshoots;
    // during a mode blend it glides at blend speed, not behind it
    float fovSmooth = blendT < 1f ? 0.3f
      : fovTarget > cam.fieldOfView ? 0.8f : 1.4f;
    cam.fieldOfView = Mathf.SmoothDamp(cam.fieldOfView, fovTarget,
      ref fovVel, fovSmooth, 26f, dt);
    if (blendT < 1f) { // ease from the previous pose into the new mode
      blendT = Mathf.Min(1f, blendT + dt / blendDur);
      float e = blendT * blendT * blendT *
                (blendT * (blendT * 6f - 15f) + 10f); // smootherstep
      camT.position = Vector3.Lerp(pivotSm + blendOffset, camT.position, e);
      camT.rotation = Quaternion.Slerp(blendRot, camT.rotation, e);
    }
    // p202: whisper of speed vibration (road buzz), far below impact shake
    float buzz = riding && bike ? Mathf.Pow(Mathf.Clamp01(fwdKmhSm / 115f), 2f) * 0.012f * Accessibility.ShakeScale : 0f; // p225
    if (buzz > 0.001f)
      camT.position += new Vector3(Mathf.Sin(Time.time * 47f),
        Mathf.Cos(Time.time * 59f), 0f) * buzz;
    if (shake > 0.001f) {
      shake = Damp(shake, 0f, 7f, dt);
      float t = Time.time * 55f;
      camT.position += new Vector3(Mathf.Sin(t) , Mathf.Cos(t * 1.3f),
                                   Mathf.Sin(t * 0.7f)) * shake * 0.14f;
    }
    transform.position = pivotSm;
    transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
  }

  // Phase 21: side probes for alley detection. Throttled to 10Hz
  // (walls do not move; 2 short raycasts), same ignore rules as the
  // boom cast. Distances feed alleySm + the centring shift in Tick.
  void ProbeAlley(float dt) {
    alleyProbeTimer -= dt;
    if (alleyProbeTimer > 0f || !target) return;
    alleyProbeTimer = 0.1f;
    Vector3 origin = target.position + Vector3.up * 1.25f;
    Vector3 right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
    alleyR = ProbeSide(origin, right);
    alleyL = ProbeSide(origin, -right);
  }
  float ProbeSide(Vector3 origin, Vector3 dir) {
    float best = 99f;
    int n = Physics.RaycastNonAlloc(origin, dir, probeHits, 3f, ~0,
                                    QueryTriggerInteraction.Ignore);
    for (int i = 0; i < n; i++) {
      var t = probeHits[i].transform;
      if (target && (t == target || t.IsChildOf(target))) continue;
      if (bike && (t == bike.transform || t.IsChildOf(bike.transform))) continue;
      if (t.GetComponentInParent<TrafficAI>() ||
          t.GetComponentInParent<PedestrianAI>()) continue;
      if (probeHits[i].normal.y > 0.65f &&
          probeHits[i].point.y < origin.y - 0.8f) continue; // street/kerb
      best = Mathf.Min(best, probeHits[i].distance);
    }
    return best;
  }
  float AlleyTarget() {
    float boom = frac < 0.78f ? Mathf.Clamp01((0.78f - frac) / 0.45f) : 0f;
    // both walls close = a حارة, even before the boom is squeezed
    float narrow = alleyL < 2.8f && alleyR < 2.8f
      ? Mathf.Clamp01((2.8f - Mathf.Max(alleyL, alleyR)) / 1.4f) : 0f;
    // hugging one wall counts too (camera would clip that side)
    float hug = Mathf.Clamp01((1.0f - Mathf.Min(alleyL, alleyR)) / 0.7f) * 0.7f;
    return Mathf.Max(boom, Mathf.Max(narrow, hug));
  }

  // Sphere-cast pivot->desired and pull in before walls/ceilings so alleys
  // and interiors never clip. Pull-in is fast, push-out eased (no popping).
  // Player, bike, traffic and pedestrians never block the camera.
  float frac = 1f;
  Vector3 Collide(Vector3 pivot, Vector3 desired, float dt) {
    Vector3 delta = desired - pivot;
    float dist = delta.magnitude;
    float targetFrac = 1f;
    if (dist > 0.01f) {
      int n = Physics.SphereCastNonAlloc(pivot, 0.38f, delta / dist, hits,
                                         dist, ~0, QueryTriggerInteraction.Ignore);
      for (int i = 0; i < n; i++) {
        var t = hits[i].transform;
        if (target && (t == target || t.IsChildOf(target))) continue;
        if (bike && (t == bike.transform || t.IsChildOf(bike.transform))) continue;
        if (t.GetComponentInParent<PedestrianAI>()) continue;
        // the street/ground plane is not a wall: the y-clamp below handles
        // it, and treating it as one collapsed the boom on every slope
        if (hits[i].normal.y > 0.65f && hits[i].point.y < pivot.y - 0.8f)
          continue;
        targetFrac = Mathf.Min(targetFrac,
                               Mathf.Clamp01(hits[i].distance / dist));
      }
    }
    // never closer than the delivery box: chase stops 1.45m behind
    // the pivot (0.9m put the near plane inside the box on a hard
    // alley pull-in), other orbit modes 1.1m
    float minBoom = (Mode == CameraMode.ChaseNear
                     || Mode == CameraMode.ChaseFar) ? 1.45f + nightSm * 0.85f : 1.1f; // p66 box clear at night
    targetFrac = Mathf.Max(targetFrac,
                           Mathf.Clamp(minBoom / Mathf.Max(dist, 0.01f), 0.08f, 0.6f));
    // phase19C: pull-in proportional to how deep the wall cuts (a graze
    // eases, a head-on wall still beats the clip), push-out steady
    float rate = targetFrac < frac
      ? Mathf.Clamp((frac - targetFrac) * 34f, 7f, 30f) : 3.2f;
    frac = Mathf.MoveTowards(frac, targetFrac, rate * dt);
    Vector3 pos = pivot + delta * frac;
    // overlap guard: sphere-cast can leave the near plane inside a
    // side wall the boom never crossed; step back toward the pivot
    // until clear (bounded). Phase 21: traffic counts as solid
    // HERE (not in the boom cast, so a car passing behind does not
    // yank the boom) -- the camera steps out of a pickup body
    // instead of framing its interior. Peds stay ignored.
    for (int step = 0; step < 14; step++) { // p56: 4x0.22m left camera inside a police car behind player (p55 hud shot)
      int m = Physics.OverlapSphereNonAlloc(pos, 0.22f, overlap,
                                            ~0, QueryTriggerInteraction.Ignore);
      bool inside = false;
      for (int i = 0; i < m; i++) {
        var t = overlap[i].transform;
        if (target && (t == target || t.IsChildOf(target))) continue;
        if (bike && (t == bike.transform || t.IsChildOf(bike.transform))) continue;
        // phase22: traffic IS solid here (the phase21 code skipped it,
        // contradicting the comment above -- camera sat inside pickups)
        if (t.GetComponentInParent<PedestrianAI>()) continue;
        if (overlap[i].bounds.max.y < pivot.y - 0.8f) continue; // street
        inside = true; break; }
      if (!inside) break;
      pos = Vector3.MoveTowards(pos, pivot, 0.35f);
    }
    return pos;
  }
 }
}
