using System.Collections.Generic; using UnityEngine; using OjolEgypt.Vehicle;
namespace OjolEgypt.Player {
 // Procedural animation for the segmented-but-unrigged rider (phase 6B).
 // Rider.fbx is separate named meshes (Pelvis/Torso/Neck/Head/Helmet,
 // UpperArm/Forearm/Glove, Thigh/Shin/Shoe, mirrored as -1/1), so each part
 // is rotated about its own origin by a delta expressed in bike-visual axes
 // (pitch + = crouch forward, yaw + = look right, roll + = top tilts left).
 // Deltas compose down the hierarchy, so nested parts (visor, stripes,
 // gloves) follow their parents and only add their own secondary motion.
 // Riding: lean-in with speed (counter-lean at crawl), accel/brake rock,
 // speed crouch, engine buzz, suspension bounce spring, head look-into-turn
 // with lean stabilisation, helmet lag, arm push/pull asymmetry, knee grip,
 // idle breathing / look-around / phone glance / foot tap.
 // On foot: the primitive body gains procedural arm/leg pivots (built here,
 // since Bootstrap's foot body is just capsule+head+cap) and gets a real
 // walk/run cycle (stride from speed, knee/elbow bend, counter-swing, bob,
 // sway), idle weight-shift and look-around.
 // Phase 17 smoothness: root pitch/roll/yaw and root offset are exp-damped
 // (accel is derived from smoothed speed with a deadband, so torso rock no
 // longer steps with raw speed deltas), the rider couples slightly to the
 // bike's visual lean, gear-shift/head-check/foot-tap onsets fade in, and
 // on-foot run/strafe blends and head look are smoothed too.
 // Mount/dismount: PlayerController still teleports, but visibility/pose now
 // cross over 0.5s — leg swings over the seat, body arcs in/out — instead of
 // popping. Mount side is read from where the player stands.
 public class RiderAnimator : MonoBehaviour {
  public MotorbikeController bike; public PlayerController player; public GameObject footBody;
  public float MountPhase { get; private set; } = 1f; // 0 = on foot, 1 = riding
  public bool IsTransitioning => MountPhase>0.001f&&MountPhase<0.999f;

  enum Role { Root, Pelvis, Torso, Neck, Head, Helmet, UpperArm, Forearm, Glove, Thigh, Shin, Shoe }
  class Part { public Transform t; public Role role; public int side; public bool isRoot;
    public Vector3 basePos, baseScale; public Quaternion baseWorldRot, totalDelta;
    public Part ancestor; } // cached at Init: no parent-chain walk per frame
  readonly List<Part> parts=new List<Part>();
  readonly Dictionary<Transform,Part> byTransform=new Dictionary<Transform,Part>();
  // on-foot procedural limbs
  Transform shoulderL,shoulderR,elbowL,elbowR,hipL,hipR,kneeL,kneeR,footHead,footCap;
  Transform shoeL,shoeR,phoneProp; float footIdleTime;
  Quaternion footHeadRot, footCapRot; bool footBuilt;
  // smoothed state
  float steerSm, kmhSm, accelSm, prevKmh, headYawSm, helmetYawSm, buzzPhase, stridePhase;
  float bounce, bounceVel, prevBikeY, prevBikeVy, mountSide=1f, idleTime, moveBlendSm;
  float headPitchSm, helmetPitchSm;              // head/helmet pitch lag (yaw already lagged)
 float brakeSm;                                  // phase 19 brake-push smoothing
  float phoneBlend, airBlend, prevAirBlend, landSquash; // on-foot phone raise / jump / landing
  float prevFootYaw, footYawRateSm; bool footYawValid, prevBikeYValid;
  // phase 14 secondary motion: throttle wrist, gear-shift foot, head check
  // on steer onset, idle stretch, fluttering scarf, on-foot shoulder bag
  float gearFlick, gearTarget, prevGearBand, headCheck, prevSteerAbs;
  float rootPitchSm, rootRollSm, rootYawSm; Vector3 offsetSm;
  float runBlendSm, fwdFactorSm, sideFactorSm, footLookYawSm;
  Transform scarf, scarfTail, bagPivot;
  static Material shirtMat, pantsMat, skinMat, shoeMat;
  static Material hairMat, darkMat, vestMat, trimMat, soleMat;
  static Material visorMat, reflMat, redMat; bool riderDetailBuilt;

  public void Init(params Transform[] riderRoots){
   // Phase 20 proportions vs bike/box: the rider read slight next to
   // the delivery box. Broaden the hero rider 4% and add 1.5% height
   // (hands move ~1.5cm out, still on the grips; box shrinks ~12% in
   // MotorbikeController, so the rider now owns the silhouette).
   // Axis-mapped like the vehicle pass; done before basePos capture.
   foreach(var r in riderRoots){
    if(!r||r.localScale.magnitude<10f) continue; // hero FBX only
    Vector3 ls=r.localScale; float[] f={1.04f,1.015f,1.0f};
    Vector3[] axes={transform.right,transform.up,transform.forward};
    for(int i=0;i<3;i++){
     Vector3 unit=i==0?Vector3.right:i==1?Vector3.up:Vector3.forward;
     Vector3 dir=r.TransformDirection(unit).normalized;
     int best=0; float bestDot=-1f;
     for(int a=0;a<3;a++){ float d=Mathf.Abs(Vector3.Dot(dir,axes[a]));
      if(d>bestDot){ bestDot=d; best=a; } }
     ls[i]*=f[best]; }
    r.localScale=ls; }
   foreach(var r in riderRoots){ if(!r) continue;
    AddPart(r,Classify(r.name,true),true);
    foreach(var c in r.GetComponentsInChildren<Transform>(true)){
     if(c==r) continue;
     var role=Classify(c.name,false);
     if(role!=Role.Root) AddPart(c,role,false); // Root here means "unclassified, skip"
    } }
   foreach(var part in parts) // resolve nearest animated ancestor once
     for(var a=part.t.parent;a!=null;a=a.parent)
       if(byTransform.TryGetValue(a,out var anc)){ part.ancestor=anc; break; }
   BuildRiderDetail();
   BuildScarf();
   BuildFootLimbs();
  }
  // Phase 15B close-up rider detail, attached to the FBX parts so it
  // rides every animation delta: glossy visor + trim + chin vent +
  // crown stripe + rear reflector on the helmet, reflective back
  // stripes / zipper / chest patch on the jacket, glove cuffs and
  // knuckle pads, sleeve stripes, knee pads, shoe heel reflectors.
  // All cubes except the visor shell; offsets are in visual axes and
  // converted through the part transform (FBX nodes carry import scale,
  // compensated like MotorbikeController's spoke reflectors).
  Part BiggestPart(Role role,int side=0){ Part best=null; float bestVol=-1f;
   foreach(var part in parts){ if(part.role!=role) continue;
     if(side!=0&&part.side!=side) continue;
     var r=part.t.GetComponentInChildren<Renderer>();
     float vol=r?r.bounds.size.x*r.bounds.size.y*r.bounds.size.z:0f;
     if(vol>bestVol){ bestVol=vol; best=part; } } return best; }
  void AttachDetail(Part part,string name,PrimitiveType type,Vector3 offset,
                    Vector3 scale,Material mat,Vector3 euler=default){
   if(part==null) return;
   var go=GameObject.CreatePrimitive(type); go.name=name;
   Destroy(go.GetComponent<Collider>());
   Vector3 baseVisual=transform.InverseTransformPoint(part.t.position);
   Vector3 world=transform.TransformPoint(baseVisual+offset);
   go.transform.SetParent(part.t,false);
   go.transform.localPosition=part.t.InverseTransformPoint(world);
   go.transform.localRotation=Quaternion.Inverse(part.t.rotation)*
     transform.rotation*Quaternion.Euler(euler);
   Vector3 ls=part.t.lossyScale;
   go.transform.localScale=new Vector3(
     scale.x/Mathf.Max(0.001f,Mathf.Abs(ls.x)),
     scale.y/Mathf.Max(0.001f,Mathf.Abs(ls.y)),
     scale.z/Mathf.Max(0.001f,Mathf.Abs(ls.z)));
   go.GetComponent<Renderer>().sharedMaterial=mat; }
  void BuildRiderDetail(){
   if(riderDetailBuilt||parts.Count==0) return; riderDetailBuilt=true;
   if(!vestMat){ vestMat=Mat(new Color(.95f,.52f,.10f),0.28f,true);
     trimMat=Mat(new Color(.88f,.90f,.92f),0.55f); darkMat=Mat(new Color(.08f,.08f,.10f),0.35f); }
   if(!visorMat){ visorMat=Mat(new Color(.10f,.16f,.24f),0.94f); // glossy visor
     if(visorMat.HasProperty("_Metallic")) visorMat.SetFloat("_Metallic",0.55f);
     reflMat=Mat(new Color(.85f,.88f,.90f),0.60f);
     if(reflMat.HasProperty("_EmissionColor")){ reflMat.EnableKeyword("_EMISSION");
       reflMat.SetColor("_EmissionColor",new Color(.40f,.42f,.43f)); }
     redMat=Mat(new Color(.85f,.12f,.10f),0.60f); }
   var helmet=BiggestPart(Role.Helmet);
   AttachDetail(helmet,"VisorDetail",PrimitiveType.Sphere,
     new Vector3(0,.01f,.13f),new Vector3(.26f,.12f,.09f),visorMat);
   AttachDetail(helmet,"VisorTrim",PrimitiveType.Cube,
     new Vector3(0,.085f,.17f),new Vector3(.30f,.035f,.03f),vestMat);
   AttachDetail(helmet,"ChinVent",PrimitiveType.Cube,
     new Vector3(0,-.13f,.16f),new Vector3(.12f,.05f,.03f),darkMat);
   AttachDetail(helmet,"CrownStripe",PrimitiveType.Cube,
     new Vector3(0,.165f,-.01f),new Vector3(.06f,.02f,.22f),vestMat); // phase18: was a plank through the helmet
   AttachDetail(helmet,"HelmetReflector",PrimitiveType.Cube,
     new Vector3(0,-.02f,-.20f),new Vector3(.12f,.05f,.025f),redMat);
   // phase 16: visor pivot discs, chin strap + buckle, rear vent,
   // neck roll -- the helmet stops reading as a plain ball close up
   foreach(int side in new[]{-1,1})
     AttachDetail(helmet,"VisorPivot",PrimitiveType.Sphere,
       new Vector3(side*.155f,.03f,.10f),Vector3.one*.055f,darkMat);
   AttachDetail(helmet,"ChinStrap",PrimitiveType.Cube,
     new Vector3(0,-.185f,.05f),new Vector3(.16f,.03f,.16f),darkMat);
   AttachDetail(helmet,"RearVent",PrimitiveType.Cube,
     new Vector3(0,.10f,-.185f),new Vector3(.14f,.045f,.03f),darkMat);
   AttachDetail(helmet,"NeckRoll",PrimitiveType.Cylinder,
     new Vector3(0,-.16f,-.02f),new Vector3(.27f,.035f,.27f),darkMat);
   // phase 19: lower shell edge trim defines the helmet/head boundary
   // (the white shell read as one ball), rear spoiler lip + side dots
   AttachDetail(helmet,"ShellEdge",PrimitiveType.Cylinder,
     new Vector3(0,-.115f,-.01f),new Vector3(.315f,.028f,.315f),vestMat);
   AttachDetail(helmet,"SpoilerLip",PrimitiveType.Cube,
     new Vector3(0,.055f,-.205f),new Vector3(.20f,.025f,.07f),darkMat,
     new Vector3(-16f,0f,0f));
   foreach(int sd in new[]{-1,1})
     AttachDetail(helmet,"SideReflector",PrimitiveType.Sphere,
       new Vector3(sd*.165f,-.06f,-.06f),Vector3.one*.04f,reflMat);
   var torso=BiggestPart(Role.Torso);
   if(torso==null) foreach(var part in parts) if(part.isRoot) torso=part;
   float zOff=torso!=null&&torso.role==Role.Torso?0.17f:0.22f;
   // phase18: back stripes ride the visual, not the torso part --
   // part-parenting swung them off the jacket like white planks
   Limb(transform,"JacketBackStripe",Vector3.zero,PrimitiveType.Cube,
     new Vector3(0,1.14f,-0.185f),new Vector3(.34f,.055f,.02f),reflMat);
   Limb(transform,"JacketBackStripe2",Vector3.zero,PrimitiveType.Cube,
     new Vector3(0,0.94f,-0.175f),new Vector3(.34f,.055f,.02f),reflMat);
   foreach(int side in new[]{-1,1}){
     var glove=BiggestPart(Role.Glove,side);
     // phase 16 rounded glove/boot detail: cylinder cuff, domed
     // knuckle pad, thumb blob, finger ridge; boot shaft + ankle
     // strap so shoes read as riding boots, not slippers
     AttachDetail(glove,"GloveCuff",PrimitiveType.Cylinder,
       new Vector3(0,.07f,-.02f),new Vector3(.115f,.025f,.115f),darkMat);
     AttachDetail(glove,"KnucklePad",PrimitiveType.Sphere,
       new Vector3(0,.02f,.06f),new Vector3(.145f,.055f,.105f),darkMat);
     AttachDetail(glove,"GloveThumb",PrimitiveType.Sphere,
       new Vector3(-side*.06f,-.02f,.05f),new Vector3(.055f,.09f,.055f),darkMat);
     AttachDetail(glove,"FingerRidge",PrimitiveType.Capsule,
       new Vector3(0,-.03f,.085f),new Vector3(.045f,.045f,.045f),darkMat,
       new Vector3(0,0,90f));
     // phase 19: three curled fingers wrapping the grip (bar axis = x),
     // so the hand reads as holding on, not hovering as a black blob
     for(int fi=0;fi<3;fi++)
       AttachDetail(glove,"Finger",PrimitiveType.Capsule,
         new Vector3((fi-1)*.038f,-.055f,.045f),
         new Vector3(.032f,.032f,.032f),darkMat,new Vector3(0,0,90f));
     AttachDetail(BiggestPart(Role.UpperArm,side),"SleeveStripe",
       PrimitiveType.Cube,new Vector3(0,-.10f,0),
       new Vector3(.17f,.05f,.17f),reflMat);
     AttachDetail(BiggestPart(Role.Thigh,side),"KneePad",
       PrimitiveType.Sphere,new Vector3(0,-.18f,.14f),
       new Vector3(.165f,.205f,.055f),darkMat);
     AttachDetail(BiggestPart(Role.UpperArm,side),"ShoulderPad",
       PrimitiveType.Sphere,new Vector3(side*.02f,.03f,0),
       new Vector3(.145f,.145f,.145f),vestMat); // round, not an orange disc
     AttachDetail(BiggestPart(Role.Forearm,side),"ElbowPad",
       PrimitiveType.Sphere,new Vector3(0,.01f,-.07f),
       new Vector3(.13f,.15f,.05f),darkMat);
     var shoe=BiggestPart(Role.Shoe,side);
     AttachDetail(shoe,"HeelReflector",PrimitiveType.Cube,
       new Vector3(0,.01f,-.15f),new Vector3(.12f,.05f,.025f),redMat);
     AttachDetail(shoe,"ToeStripe",PrimitiveType.Cube,
       new Vector3(0,.05f,.13f),new Vector3(.15f,.04f,.06f),vestMat);
     AttachDetail(shoe,"BootStrap",PrimitiveType.Cylinder,
       new Vector3(0,.07f,-.03f),new Vector3(.165f,.02f,.165f),vestMat);
     AttachDetail(shoe,"ToeCap",PrimitiveType.Sphere,
       new Vector3(0,.02f,.15f),new Vector3(.15f,.09f,.10f),darkMat);
   }
  }
  void Start(){ if(parts.Count==0){ BuildScarf(); BuildFootLimbs(); } } // inspector-wired fallback
  static Role Classify(string name,bool isRoot){
   string n=name.ToLowerInvariant();
   if(n.Contains("forearm")) return Role.Forearm;
   if(n.Contains("upperarm")||n.Contains("arm")) return Role.UpperArm;
   if(n.Contains("glove")||n.Contains("hand")) return Role.Glove;
   if(n.Contains("thigh")) return Role.Thigh;
   if(n.Contains("shin")) return Role.Shin;
   if(n.Contains("shoe")||n.Contains("foot")) return Role.Shoe;
   if(n.Contains("pelvis")||n.Contains("hip")) return Role.Pelvis;
   if(n.Contains("torso")||n.Contains("chest")||n.Contains("back")||
      n.Contains("jacket")||n.Contains("collar")) return Role.Torso;
   if(n.Contains("neck")) return Role.Neck;
   if(n.Contains("helmet")||n.Contains("visor")||n.Contains("chinstrap")) return Role.Helmet;
   if(n.Contains("head")) return Role.Head;
   return Role.Root;
  }
  void AddPart(Transform t,Role role,bool isRoot){
   if(byTransform.ContainsKey(t)) return;
   // side from actual position in visual space (name suffix is ambiguous)
   float x=transform.InverseTransformPoint(t.position).x;
   int side=x>0.02f?1:x<-0.02f?-1:(t.name.Contains("-1")?-1:1);
   var p=new Part{ t=t, role=role, side=side, isRoot=isRoot,
     basePos=t.localPosition, baseScale=t.localScale, baseWorldRot=t.rotation,
     totalDelta=Quaternion.identity };
   parts.Add(p); byTransform[t]=p;
  }

  // ---- on-foot body: add pivoted limbs to Bootstrap's capsule body --------
  void BuildFootLimbs(){
   if(footBuilt||!footBody) return; footBuilt=true;
   if(!shirtMat){ shirtMat=Mat(new Color(.15f,.35f,.8f),0.10f,true); pantsMat=Mat(new Color(.16f,.18f,.3f),0.12f,true);
     skinMat=Mat(new Color(.85f,.65f,.5f),0.38f); shoeMat=Mat(new Color(.12f,.12f,.14f),0.45f);
     hairMat=Mat(new Color(.10f,.07f,.05f),0.32f); darkMat=Mat(new Color(.08f,.08f,.10f),0.35f);
     vestMat=Mat(new Color(.95f,.52f,.10f),0.28f,true); trimMat=Mat(new Color(.88f,.90f,.92f),0.55f);
     soleMat=Mat(Color.white,0.50f); }
   var body=footBody.transform.Find("Body");
   if(body){ body.localPosition=new Vector3(0,1.14f,0); body.localScale=new Vector3(.50f,.40f,.38f); } // phase20: less barrel torso
   Limb(footBody.transform,"Hips",new Vector3(0,.84f,0),PrimitiveType.Capsule,
        Vector3.zero,new Vector3(.46f,.20f,.36f),pantsMat);
   Limb(footBody.transform,"Neck",new Vector3(0,1.60f,0),PrimitiveType.Cylinder,
        Vector3.zero,new Vector3(.16f,.14f,.16f),skinMat);
   // delivery jacket detail: hi-vis vest band + reflective stripe, zipper,
   // collar, chest pocket, belt with buckle (all ride the torso sway)
   Limb(footBody.transform,"VestBand",new Vector3(0,1.22f,0),PrimitiveType.Cylinder,
        Vector3.zero,new Vector3(.55f,.20f,.43f),vestMat);
   Limb(footBody.transform,"ReflectiveStripe",new Vector3(0,1.22f,0),PrimitiveType.Cylinder,
        Vector3.zero,new Vector3(.57f,.055f,.45f),trimMat);
   Limb(footBody.transform,"Zipper",new Vector3(0,1.16f,.215f),PrimitiveType.Cube,
        Vector3.zero,new Vector3(.035f,.52f,.02f),darkMat);
   Limb(footBody.transform,"Collar",new Vector3(0,1.50f,0),PrimitiveType.Cylinder,
        Vector3.zero,new Vector3(.30f,.09f,.28f),vestMat);
   Limb(footBody.transform,"ChestPocket",new Vector3(-.15f,1.36f,.21f),PrimitiveType.Cube,
        Vector3.zero,new Vector3(.14f,.15f,.03f),vestMat);
   Limb(footBody.transform,"Belt",new Vector3(0,.92f,0),PrimitiveType.Cylinder,
        Vector3.zero,new Vector3(.48f,.07f,.40f),darkMat);
   Limb(footBody.transform,"Buckle",new Vector3(0,.92f,.21f),PrimitiveType.Cube,
        Vector3.zero,new Vector3(.11f,.06f,.02f),trimMat);
   if(!redMat) redMat=Mat(new Color(.85f,.12f,.10f),0.60f);
   Limb(footBody.transform,"BackStripe",new Vector3(0,1.30f,-.215f),
        PrimitiveType.Cube,Vector3.zero,new Vector3(.44f,.07f,.025f),trimMat);
   Limb(footBody.transform,"BackPatch",new Vector3(0,1.44f,-.21f),
        PrimitiveType.Cube,Vector3.zero,new Vector3(.20f,.12f,.025f),vestMat);
   footHead=footBody.transform.Find("Head"); footCap=footBody.transform.Find("Cap");
   // proportions: Bootstrap's head (0.40) read bobble-headed against a 0.52
   // torso; shrink head/cap toward real ratios (face parts are placed in
   // world units divided by parent scale, so they follow automatically)
   if(footHead){ footHead.localScale=Vector3.one*0.325f; // phase20
     footHead.localPosition=new Vector3(0,1.73f,0); }
   if(footCap){ footCap.localScale=new Vector3(0.365f,0.105f,0.365f);
     footCap.localPosition=new Vector3(0,1.885f,0); }
   // shoulder bag: diagonal strap + satchel at the left hip, sways with lag
   var strap=Limb2(footBody.transform,"BagStrap",new Vector3(0.02f,1.22f,0.20f),
     PrimitiveType.Cube,new Vector3(0.07f,0.62f,0.02f),darkMat);
   strap.localRotation=Quaternion.Euler(0,0,38f);
   bagPivot=Pivot(footBody.transform,"BagPivot",new Vector3(-0.30f,1.02f,0.02f));
   Limb(bagPivot,"Satchel",Vector3.zero,PrimitiveType.Cube,
     new Vector3(0,-0.16f,0),new Vector3(0.30f,0.34f,0.13f),vestMat);
   Limb(bagPivot,"SatchelFlap",Vector3.zero,PrimitiveType.Cube,
     new Vector3(0,-0.05f,0.075f),new Vector3(0.30f,0.16f,0.02f),darkMat);
   Limb(bagPivot,"SatchelBuckle",Vector3.zero,PrimitiveType.Cube,
     new Vector3(0,-0.13f,0.09f),new Vector3(0.09f,0.06f,0.02f),trimMat);
   if(footHead) footHeadRot=footHead.localRotation;
   if(footCap) footCapRot=footCap.localRotation;
   BuildFace();
   shoulderL=Arm(-1); shoulderR=Arm(1); hipL=Leg(-1); hipR=Leg(1);
   elbowL=shoulderL.Find("Elbow"); elbowR=shoulderR.Find("Elbow");
   kneeL=hipL.Find("Knee"); kneeR=hipR.Find("Knee");
   shoeL=kneeL.Find("ShoePivot"); shoeR=kneeR.Find("ShoePivot");
   // phone prop in the left hand, shown only for the idle glance
   var phoneGo=new GameObject("PhoneProp"); phoneGo.transform.SetParent(elbowL,false);
   phoneGo.transform.localPosition=new Vector3(0,-.36f,.07f);
   phoneGo.transform.localRotation=Quaternion.Euler(-18f,0,0);
   phoneProp=phoneGo.transform;
   Limb(phoneProp,"PhoneBody",Vector3.zero,PrimitiveType.Cube,Vector3.zero,
        new Vector3(.14f,.24f,.025f),darkMat);
   Limb(phoneProp,"PhoneScreen",new Vector3(0,0,.016f),PrimitiveType.Cube,Vector3.zero,
        new Vector3(.12f,.21f,.006f),Mat(new Color(.55f,.80f,.95f),0.85f));
   phoneGo.SetActive(false);
  }
  // Face/hair/cap detail as children of the existing Head/Cap primitives.
  // Those parents are non-uniformly scaled, so positions/scales are divided
  // by the parent scale to land at the intended world size.
  void BuildFace(){
   if(footHead){
    ChildPart(footHead,"Jaw",PrimitiveType.Sphere,new Vector3(0,-.11f,.03f),
              new Vector3(.28f,.24f,.28f),skinMat);
    ChildPart(footHead,"Beard",PrimitiveType.Sphere,new Vector3(0,-.14f,.075f),
              new Vector3(.27f,.20f,.20f),hairMat);
    ChildPart(footHead,"Nose",PrimitiveType.Sphere,new Vector3(0,-.02f,.17f),
              new Vector3(.07f,.10f,.08f),skinMat);
    ChildPart(footHead,"Mouth",PrimitiveType.Cube,new Vector3(0,-.095f,.155f),
              new Vector3(.09f,.022f,.03f),darkMat);
    ChildPart(footHead,"HairBack",PrimitiveType.Sphere,new Vector3(0,.05f,-.06f),
              new Vector3(.41f,.34f,.38f),hairMat);
    foreach(float side in new[]{-1f,1f}){
     ChildPart(footHead,"Ear",PrimitiveType.Sphere,new Vector3(side*.17f,0,0),
               new Vector3(.07f,.11f,.09f),skinMat);
     ChildPart(footHead,"Eye",PrimitiveType.Sphere,new Vector3(side*.065f,.04f,.155f),
               Vector3.one*.045f,darkMat);
     var brow=ChildPart(footHead,"Brow",PrimitiveType.Cube,
               new Vector3(side*.065f,.09f,.16f),new Vector3(.09f,.025f,.03f),hairMat);
     brow.localRotation=Quaternion.Euler(0,0,side*-7f);
    }
   }
   if(footCap){ // brim + front panel + button on Bootstrap's cap cylinder
    var brim=ChildPart(footCap,"CapBrim",PrimitiveType.Cube,new Vector3(0,-.045f,.26f),
              new Vector3(.34f,.035f,.26f),vestMat);
    brim.localRotation=Quaternion.Euler(8f,0,0);
    ChildPart(footCap,"CapPanel",PrimitiveType.Sphere,new Vector3(0,.02f,.10f),
              new Vector3(.30f,.13f,.26f),trimMat);
    ChildPart(footCap,"CapPatch",PrimitiveType.Cube,new Vector3(0,.01f,.20f),
              new Vector3(.14f,.08f,.03f),trimMat);
    ChildPart(footCap,"CapButton",PrimitiveType.Sphere,new Vector3(0,.075f,0),
              Vector3.one*.07f,vestMat);
   }
  }
  static Transform ChildPart(Transform parent,string name,PrimitiveType type,
                             Vector3 worldOffset,Vector3 worldScale,Material mat){
   var go=GameObject.CreatePrimitive(type); go.name=name;
   go.transform.SetParent(parent,false);
   Vector3 ps=parent.localScale;
   go.transform.localPosition=new Vector3(worldOffset.x/ps.x,worldOffset.y/ps.y,worldOffset.z/ps.z);
   go.transform.localScale=new Vector3(worldScale.x/ps.x,worldScale.y/ps.y,worldScale.z/ps.z);
   Destroy(go.GetComponent<Collider>());
   go.GetComponent<Renderer>().sharedMaterial=mat;
   return go.transform; }
  Transform Arm(int side){
   var shoulder=Pivot(footBody.transform,side<0?"ShoulderL":"ShoulderR",
     new Vector3(side*.30f,1.40f,0)); // phase20 shoulders in
   Limb(shoulder,"ShoulderPad",Vector3.zero,PrimitiveType.Sphere,
     Vector3.zero,Vector3.one*.21f,shirtMat);
   Limb(shoulder,"UpperArm",Vector3.zero,PrimitiveType.Capsule,
     new Vector3(0,-.17f,0),new Vector3(.15f,.30f,.15f),shirtMat);
   Limb(shoulder,"SleeveCuff",Vector3.zero,PrimitiveType.Cylinder,
     new Vector3(0,-.30f,0),new Vector3(.17f,.08f,.17f),vestMat);
   var elbow=Pivot(shoulder,"Elbow",new Vector3(0,-.34f,0));
   Limb(elbow,"Forearm",Vector3.zero,PrimitiveType.Capsule,
     new Vector3(0,-.15f,0),new Vector3(.13f,.26f,.13f),skinMat);
   Limb(elbow,"Wristband",Vector3.zero,PrimitiveType.Cylinder,
     new Vector3(0,-.27f,0),new Vector3(.15f,.06f,.15f),vestMat);
   Limb(elbow,"Hand",Vector3.zero,PrimitiveType.Sphere,
     new Vector3(0,-.32f,0),new Vector3(.13f,.17f,.13f),skinMat);
   Limb(elbow,"Thumb",Vector3.zero,PrimitiveType.Sphere,
     new Vector3(-side*.06f,-.30f,.05f),new Vector3(.06f,.09f,.06f),skinMat);
   return shoulder;
  }
  Transform Leg(int side){
   var hip=Pivot(footBody.transform,side<0?"HipL":"HipR",new Vector3(side*.15f,.84f,0));
   Limb(hip,"Thigh",Vector3.zero,PrimitiveType.Capsule,
     new Vector3(0,-.21f,0),new Vector3(.20f,.34f,.20f),pantsMat);
   var knee=Pivot(hip,"Knee",new Vector3(0,-.42f,0));
   Limb(knee,"KneePatch",Vector3.zero,PrimitiveType.Sphere,
     new Vector3(0,-.02f,.07f),new Vector3(.15f,.16f,.09f),pantsMat);
   Limb(knee,"Shin",Vector3.zero,PrimitiveType.Capsule,
     new Vector3(0,-.19f,0),new Vector3(.16f,.32f,.16f),pantsMat);
   Limb(knee,"Cuff",Vector3.zero,PrimitiveType.Cylinder,
     new Vector3(0,-.34f,0),new Vector3(.18f,.07f,.18f),pantsMat);
   var shoePivot=Pivot(knee,"ShoePivot",new Vector3(0,-.40f,0));
   Limb(shoePivot,"Shoe",Vector3.zero,PrimitiveType.Sphere,
     new Vector3(0,.035f,.05f),new Vector3(.175f,.105f,.33f),shoeMat);
   Limb(shoePivot,"Sole",Vector3.zero,PrimitiveType.Cube,
     new Vector3(0,-.03f,.06f),new Vector3(.19f,.045f,.35f),soleMat);
   Limb(shoePivot,"ToeCap",Vector3.zero,PrimitiveType.Cube,
     new Vector3(0,.03f,.22f),new Vector3(.17f,.09f,.12f),vestMat);
   Limb(shoePivot,"HeelReflector",Vector3.zero,PrimitiveType.Cube,
     new Vector3(0,.05f,-.11f),new Vector3(.14f,.05f,.025f),
     redMat?redMat:vestMat);
   Limb(shoePivot,"Laces",Vector3.zero,PrimitiveType.Cube,
     new Vector3(0,.09f,.08f),new Vector3(.10f,.025f,.14f),soleMat);
   return hip;
  }
  static Transform Pivot(Transform parent,string name,Vector3 pos){
   var go=new GameObject(name); go.transform.SetParent(parent,false);
   go.transform.localPosition=pos; return go.transform; }
  static Transform Limb2(Transform parent,string name,Vector3 pos,PrimitiveType type,
                   Vector3 scale,Material mat){
   var go=GameObject.CreatePrimitive(type); go.name=name;
   go.transform.SetParent(parent,false); go.transform.localPosition=pos;
   go.transform.localScale=scale; Destroy(go.GetComponent<Collider>());
   go.GetComponent<Renderer>().sharedMaterial=mat; return go.transform; }
  static void Limb(Transform parent,string name,Vector3 pivotPos,PrimitiveType type,
                   Vector3 offset,Vector3 scale,Material mat){
   var holder=pivotPos==Vector3.zero?parent:Pivot(parent,name+"Pivot",pivotPos);
   var go=GameObject.CreatePrimitive(type); go.name=name;
   go.transform.SetParent(holder,false); go.transform.localPosition=offset;
   go.transform.localScale=scale; Destroy(go.GetComponent<Collider>());
   go.GetComponent<Renderer>().sharedMaterial=mat; }
  // Phase 32: built-in RP reads _Glossiness (not _Smoothness); fabric
  // mats get a shared weave albedo+bump so jacket/vest/shirt stop reading
  // as flat plastic. The rider FBX materials themselves are upgraded by
  // MotorbikeController.UpgradeHeroMaterials (rider sits under visual).
  static Texture2D fabricTex,fabricNorm;
  static void EnsureFabric(){
   if(fabricTex) return;
   var rng=new System.Random(3217);
   float Weave(int x,int y)=>((x/2+y/2)%2)*0.7f+
     (((x/16)*374761393+(y/16)*668265263)%1000)/1000f*0.3f;
   Texture2D Make(bool linear,System.Func<int,int,Color> f){
    var t=new Texture2D(128,128,TextureFormat.RGB24,true,linear);
    t.wrapMode=TextureWrapMode.Repeat; t.filterMode=FilterMode.Bilinear;
    var px=new Color[128*128];
    for(int y=0;y<128;y++) for(int x=0;x<128;x++) px[y*128+x]=f(x,y);
    t.SetPixels(px); t.Apply(true,true); return t; }
   fabricTex=Make(false,(x,y)=>{ float n=0.90f+Weave(x,y)*0.10f+
     ((float)rng.NextDouble()-0.5f)*0.03f; return new Color(n,n,n); });
   fabricNorm=Make(true,(x,y)=>{
    float H(int xx,int yy)=>Weave(((xx%128)+128)%128,((yy%128)+128)%128);
    float dx=(H(x+1,y-1)+2f*H(x+1,y)+H(x+1,y+1))-(H(x-1,y-1)+2f*H(x-1,y)+H(x-1,y+1));
    float dy=(H(x-1,y+1)+2f*H(x,y+1)+H(x+1,y+1))-(H(x-1,y-1)+2f*H(x,y-1)+H(x+1,y-1));
    var n=new Vector3(-dx*1.1f,-dy*1.1f,4f).normalized;
    return new Color(n.x*.5f+.5f,n.y*.5f+.5f,n.z*.5f+.5f); }); }
  static Material Mat(Color c,float smooth=0.15f,bool fabric=false){
   var m=new Material(
    Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
   m.color=c;
   if(m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness",smooth);
   if(m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness",smooth);
   if(m.HasProperty("_Metallic")) m.SetFloat("_Metallic",smooth>=0.7f?0.3f:0f);
   if(fabric){ EnsureFabric();
    if(m.HasProperty("_MainTex")){ m.SetTexture("_MainTex",fabricTex);
     m.SetTextureScale("_MainTex",new Vector2(5f,5f)); }
    if(m.HasProperty("_BaseMap")){ m.SetTexture("_BaseMap",fabricTex);
     m.SetTextureScale("_BaseMap",new Vector2(5f,5f)); }
    if(m.HasProperty("_BumpMap")){ m.SetTexture("_BumpMap",fabricNorm);
     m.SetTextureScale("_BumpMap",new Vector2(5f,5f));
     if(m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale",0.5f);
     m.EnableKeyword("_NORMALMAP"); } }
   return m; }

  // Delivery scarf behind the neck (child of the bike visual = this
  // transform): two segments fluttering with speed, a cheap wind read.
  void BuildScarf(){
   if(scarf) return;
   if(!vestMat){ vestMat=Mat(new Color(.95f,.52f,.10f),0.28f,true); trimMat=Mat(new Color(.88f,.90f,.92f),0.55f); }
   // phase 18: wrap sits on the neck (visual y~1.18; head centre is
   // ~1.35) and is slimmer -- at 1.34/0.30 wide it read as an orange
   // cylinder swallowing the helmet in every close-up
   scarf=Pivot(transform,"Scarf",new Vector3(0,1.18f,-0.02f));
   Limb(scarf,"ScarfWrap",Vector3.zero,PrimitiveType.Cylinder,
     new Vector3(0,0.01f,0.02f),new Vector3(0.22f,0.04f,0.22f),vestMat);
   scarfTail=Pivot(scarf,"ScarfTail",new Vector3(0.05f,0f,-0.05f));
   Limb(scarfTail,"ScarfCloth",Vector3.zero,PrimitiveType.Cube,
     new Vector3(0,-0.06f,-0.07f),new Vector3(0.10f,0.03f,0.17f),vestMat);
  }

  // ---- helpers --------------------------------------------------------------
  static float Smooth01(float a,float b,float x){ float t=Mathf.Clamp01((x-a)/(b-a));
    return t*t*(3f-2f*t); }
  static float Smooth(float cur,float target,float rate,float dt)=>
    Mathf.Lerp(cur,target,1f-Mathf.Exp(-rate*dt));
  // delta rotation in bike-visual axes (this transform = visual)
  Quaternion Delta(float pitch,float yaw,float roll)=>
    Quaternion.AngleAxis(yaw,transform.up)*
    Quaternion.AngleAxis(pitch,transform.right)*
    Quaternion.AngleAxis(roll,transform.forward);

  void Update(){
   float dt=Mathf.Min(Time.deltaTime,0.05f); if(dt<=0f) return;
   float t=Time.time;
   bool riding=!player||player.Riding;
   // remember which side the player mounts from; dismount is always +right
   if(!riding&&player&&bike){
     float relX=bike.transform.InverseTransformPoint(player.transform.position).x;
     if(Mathf.Abs(relX)>0.3f) mountSide=Mathf.Sign(relX); }
   if(!riding&&MountPhase>=0.999f) mountSide=1f;
   MountPhase=Mathf.MoveTowards(MountPhase,riding?1f:0f,dt/0.5f);
   float e=MountPhase*MountPhase*(3f-2f*MountPhase); // eased 0 foot .. 1 riding
   float swing=Mathf.Sin(e*Mathf.PI);                  // leg-over arc, peaks mid-transition
   bool transitioning=IsTransitioning;

   // ---- riding inputs, smoothed ----
   float kmh=bike?bike.SpeedKmh:0f;
   kmhSm=Smooth(kmhSm,kmh,6f,dt);
   // accel from the *smoothed* speed (raw deltas jitter at low fps and
   // rocked the torso in steps), deadbanded so cruise is truly still
   float accel=(kmhSm-prevKmh)/Mathf.Max(dt,0.001f)/3.6f; prevKmh=kmhSm;
   if(Mathf.Abs(accel)<0.18f) accel=0f;
   accelSm=Smooth(accelSm,Mathf.Clamp(accel,-7f,7f),4.5f,dt);
   steerSm=Smooth(steerSm,bike?bike.SteerInput:0f,10f,dt);
   float k=Mathf.Clamp01(kmhSm/70f);
   float idle=1f-Smooth01(0f,8f,kmhSm);
   idleTime=kmhSm<2f?idleTime+dt:0f;
   buzzPhase+=dt*(10f+26f*k);
   // suspension bounce: spring kicked by vertical velocity changes (bumps/landing)
   if(bike&&riding){
     float y=bike.transform.position.y;
     if(prevBikeYValid){ float vy=(y-prevBikeY)/dt;
       bounceVel+=Mathf.Clamp(prevBikeVy-vy,-3f,3f)*0.18f; prevBikeVy=vy; }
     prevBikeY=y; prevBikeYValid=true;
   } else prevBikeYValid=false;
   int bSteps=dt>0.025f?2:1; float bh=dt/bSteps; // stable at low fps
   for(int i=0;i<bSteps;i++){ bounceVel+=(-90f*bounce-11f*bounceVel)*bh;
     bounce=Mathf.Clamp(bounce+bounceVel*bh,-0.06f,0.06f); }

   float breath=Mathf.Sin(t*1.6f);
   float wheelie=bike?bike.WheelieAmount:0f, stoppie=bike?bike.StoppieAmount:0f;
   // counter the bike's own pitch in a wheelie/stoppie so the rider stays
   // nearer vertical instead of rotating rigidly with the machine
   float pitch=2f+7f*k+Mathf.Clamp(-accelSm*2.2f,-9f,9f)+breath*1.1f*idle
              +wheelie*10f-stoppie*7f;
   float roll=-steerSm*(11f*k-3f*(1f-k))          // lean in at speed, counter at crawl
              +(bike?bike.LeanDegrees*0.10f:0f)  // couple to the bike's lean
              +Mathf.Sin(t*0.7f)*1.5f*idle
              +Mathf.Sin(t*2.3f)*2f*Mathf.Clamp01(k*6f)*(1f-k); // low-speed balance wobble
   float yaw=steerSm*7f*k;
   // engine buzz + a detuned second harmonic so it reads as vibration,
   // not a metronome; hips shift back when the front wheel is up. The
   // buzz rides on top of the smoothed offset so damping can't kill it.
   float buzzBob=Mathf.Sin(buzzPhase)*(0.004f+0.012f*k)
            +Mathf.Sin(buzzPhase*2.13f)*0.003f*k;
   Vector3 rootOffset=new Vector3(steerSm*0.055f*k,
                                  breath*0.008f*idle+bounce+wheelie*0.02f,
                                  Mathf.Clamp(-accelSm*0.012f,-0.05f,0.05f)
                                  -wheelie*0.04f-stoppie*0.03f);
   // transition arc: rider slides in from the mount side, leg over the seat
   if(transitioning){
     rootOffset+=new Vector3(mountSide*(1f-e)*0.55f,swing*0.18f-(1f-e)*0.25f,-(1f-e)*0.1f);
     roll+=mountSide*(1f-e)*14f; pitch+=swing*6f; }
   // root pose/offset exp-damped: steer/accel steps from the fixed-step
   // bike no longer step the silhouette; rates stay high enough that
   // the rider still answers the bars immediately
   pitch=rootPitchSm=Smooth(rootPitchSm,pitch,10f,dt);
   roll=rootRollSm=Smooth(rootRollSm,roll,10f,dt);
   yaw=rootYawSm=Smooth(rootYawSm,yaw,9f,dt);
   offsetSm=new Vector3(Smooth(offsetSm.x,rootOffset.x,12f,dt),
                        Smooth(offsetSm.y,rootOffset.y,12f,dt),
                        Smooth(offsetSm.z,rootOffset.z,12f,dt));
   rootOffset=offsetSm+Vector3.up*buzzBob;
   // head: look into the turn, stabilise against lean/crouch; idle look-around
   // occasional mirror/shoulder check at town speed (not at crawl, where
   // the idle look-around owns the head, nor flat-out, where it stays put)
   float mirror=Mathf.Pow(Mathf.Max(0f,Mathf.Sin(t*0.11f+1.7f)),24f)*24f
     *(Mathf.Sin(t*0.055f)>0f?1f:-1f)*(1f-idle)
     *Smooth01(0.08f,0.25f,k)*(1f-Smooth01(0.75f,0.95f,k));
   float lookYaw=steerSm*(12f+16f*k)*(1f-idle)+mirror
                +(Mathf.Sin(t*0.35f)*22f+Mathf.Sin(t*0.13f)*10f)*idle;
   headYawSm=Smooth(headYawSm,lookYaw+steerSm*26f*headCheck,7f,dt);
   helmetYawSm=Smooth(helmetYawSm,lookYaw,3.5f,dt); // helmet lags the head
   float glance=Mathf.Pow(Mathf.Max(0f,Mathf.Sin(t*0.21f)),8f)*14f*idle; // phone glance
   // head pitch is smoothed too (was applied raw, so accel steps snapped
   // the head); helmet pitch lags a little further behind
   headPitchSm=Smooth(headPitchSm,-pitch*0.6f+glance
     +Mathf.Clamp(bounceVel*2.2f,-2.5f,2.5f),6f,dt); // phase19 bump nod
   helmetPitchSm=Smooth(helmetPitchSm,-pitch*0.6f+glance,3.2f,dt);
   float vib=Mathf.Sin(buzzPhase)*(0.6f+2.2f*k)
            +Mathf.Sin(buzzPhase*1.7f)*0.5f*k;
   float footTap=Mathf.Sin(t*7f)*7f*Smooth01(1.5f,2.6f,idleTime); // fades in

   // gear-shift foot: flick when speed crosses a shift band under power
   float gearBand=Mathf.Floor(kmhSm/22f);
   if(gearBand!=prevGearBand){ if(accelSm>0.8f) gearTarget=1f; prevGearBand=gearBand; }
   gearTarget*=Mathf.Exp(-5f*dt);
   gearFlick=Smooth(gearFlick,gearTarget,18f,dt); // fast attack, no shoe pop
   // head check: quick glance into the turn when steering first bites
   float steerAbs=Mathf.Abs(steerSm);
   if(steerAbs>0.45f&&prevSteerAbs<=0.45f&&k>0.15f) headCheck=1f;
   prevSteerAbs=steerAbs; headCheck*=Mathf.Exp(-2.6f*dt);
   float throttleIn=bike?bike.ThrottleInput:0f;
   brakeSm=Smooth(brakeSm,bike&&bike.BrakeInput?1f:0f,7f,dt);
   // idle stretch: after a long standstill, hands come off the bars briefly
   float stretch=0f;
   if(idleTime>9f){ float cyc=(idleTime-9f)%16f;
     if(cyc<2.6f) stretch=Mathf.Sin(cyc/2.6f*Mathf.PI); }
   if(scarf){ scarf.gameObject.SetActive(MountPhase>0.35f);
     float flutter=Mathf.Sin(t*(6f+14f*k)+buzzPhase*0.3f);
     scarf.localPosition=new Vector3(rootOffset.x,1.18f+rootOffset.y,
                                     -0.02f+rootOffset.z);
     // tail hangs down at rest, streams back with speed; the wrap
     // itself stays level on the neck (phase 18)
     scarf.localRotation=Quaternion.Euler(0f,Mathf.Sin(t*7.3f)*(2f+5f*k),
                                          -roll*0.5f+Mathf.Sin(t*3.1f)*6f*k);
     if(scarfTail) scarfTail.localRotation=Quaternion.Euler(
       -30f+42f*k+flutter*(3f+9f*k)+Mathf.Sin(t*(8f+16f*k)+1.2f)*(4f+10f*k),
       Mathf.Sin(t*2.7f)*10f*k,0f); }
   Quaternion rootDelta=Delta(pitch,yaw,roll);
   // Per-role extras. Spine fractions are small because they accumulate down
   // root>pelvis>torso>neck>head; they also read correctly if the FBX
   // hierarchy is flat (all parts siblings under the root). Limb extras
   // compose explicitly when the parent part is NOT an ancestor, so a flat
   // hierarchy still keeps gloves on forearms and shoes on shins.
   // phase 19: limb extras precomputed once per side (the old local
   // functions allocated a closure + recomputed per part every frame);
   // brake push through the arms, knees grip harder with speed/lean.
   var uaExtra=new Quaternion[2]; var faExtra=new Quaternion[2];
   var thExtra=new Quaternion[2]; var shExtra=new Quaternion[2];
   for(int si=0;si<2;si++){ int side=si==0?-1:1;
     uaExtra[si]=Delta(pitch*0.2f+steerSm*side*7f*k+vib*0.6f
                       -95f*stretch+brakeSm*4f,0f,
                       side*(breath*1.5f*idle+2f*k+26f*stretch));
     faExtra[si]=Delta(-4f*k-steerSm*side*5f*k+vib-brakeSm*5f,0f,side*2f*k);
     thExtra[si]=Delta(vib*0.4f,-side*(1.5f+3.5f*k),-side*3f*k)
       *(transitioning&&side!=(int)mountSide?Delta(-28f*swing,0f,-side*30f*swing)
                                            :Quaternion.identity);
     shExtra[si]=Delta(2f*k,0f,-side*2f*k)
       *(transitioning&&side!=(int)mountSide?Delta(35f*swing,0f,0f):Quaternion.identity);
   }
   foreach(var p in parts){
     if(p.isRoot&&p.t.gameObject.activeSelf!=(MountPhase>0.35f))
       p.t.gameObject.SetActive(MountPhase>0.35f);
     Part ancestor=p.ancestor;
     bool under(Role r)=>ancestor!=null&&ancestor.role==r;
     Quaternion extra;
     if(under(p.role)) extra=Quaternion.identity; // e.g. helmet stripes: follow parent exactly
     else extra=p.role switch{
       Role.Root=>rootDelta,
       Role.Pelvis=>Delta(pitch*0.1f,-yaw*0.5f,roll*0.05f),
       // shoulders drop a touch further into the turn than the pelvis
       Role.Torso=>Delta(pitch*0.25f+breath*0.8f*idle,yaw*0.5f,roll*0.18f+steerSm*3f*k),
       Role.Neck=>Delta(-pitch*0.5f,headYawSm*0.35f,-roll*0.4f),
       Role.Head=>Delta(headPitchSm,headYawSm*0.65f,-roll*0.5f),
       // helmet: lag difference if it rides on the head, full lagged head
       // motion if it is a sibling mesh
       Role.Helmet=>under(Role.Head)
         ?Delta(helmetPitchSm-headPitchSm,(helmetYawSm-headYawSm)*0.5f,0f)
         :Delta(helmetPitchSm,helmetYawSm*0.85f,-roll*0.5f),
       Role.UpperArm=>uaExtra[p.side>0?1:0],
       Role.Forearm=>under(Role.UpperArm)?faExtra[p.side>0?1:0]
                                         :faExtra[p.side>0?1:0]*uaExtra[p.side>0?1:0],
       // right wrist rolls with the throttle, left hand squeezes on brake
       Role.Glove=>Delta(vib*0.8f+(p.side>0?throttleIn*16f
                         :(bike&&bike.BrakeInput?-9f:0f)),0f,0f)
         *(under(Role.Forearm)||under(Role.UpperArm)?Quaternion.identity
           :faExtra[p.side>0?1:0]*uaExtra[p.side>0?1:0]),
       Role.Thigh=>thExtra[p.side>0?1:0],
       Role.Shin=>under(Role.Thigh)?shExtra[p.side>0?1:0]
                                   :shExtra[p.side>0?1:0]*thExtra[p.side>0?1:0],
       // right foot taps at idle, left foot flicks for gear shifts
       Role.Shoe=>Delta(p.side>0?footTap:-gearFlick*17f,0f,0f)
         *(under(Role.Shin)||under(Role.Thigh)?Quaternion.identity
           :shExtra[p.side>0?1:0]*thExtra[p.side>0?1:0]),
       _=>Quaternion.identity };
     if(p.isRoot&&p.role!=Role.Root) extra=extra*rootDelta; // e.g. primitive helmet root
     p.totalDelta=ancestor!=null?extra*ancestor.totalDelta:extra;
     if(p.t.parent)
       p.t.localRotation=Quaternion.Inverse(p.t.parent.rotation)*p.totalDelta*p.baseWorldRot;
     if(p.isRoot) p.t.localPosition=p.basePos+rootOffset;
     if(p.role==Role.Torso) // breathing chest
       p.t.localScale=p.baseScale*(1f+breath*0.015f*(0.4f+0.6f*idle));
   }

   // ---- on-foot body ----
   if(footBody){
     if(footBody.activeSelf!=(MountPhase<0.65f)) footBody.SetActive(MountPhase<0.65f);
     if(MountPhase<0.65f) AnimateFoot(dt,t,e,swing,transitioning,riding);
   }
  }

  void AnimateFoot(float dt,float t,float e,float swing,bool transitioning,bool riding){
   Vector3 vel=player?player.Velocity:Vector3.zero;
   float velY=vel.y; vel.y=0f; float speed=vel.magnitude; // horizontal only
   // airborne blend (jump/fall) + a landing squash when it ends
   prevAirBlend=airBlend;
   airBlend=Smooth(airBlend,!transitioning&&(velY>1.0f||velY<-2.5f)?1f:0f,8f,dt);
   if(prevAirBlend>0.6f&&airBlend<=0.6f) landSquash=1f;
   landSquash*=Mathf.Exp(-6f*dt);
   float moveBlend=Smooth(moveBlendSm,Smooth01(0.2f,1.4f,speed),8f,dt);
   moveBlendSm=moveBlend;
   // run/strafe blends smoothed: raw speed steps used to pop stride
   // amplitude and body lean when crossing the run threshold
   runBlendSm=Smooth(runBlendSm,Mathf.Clamp01((speed-3.6f)/2.4f),7f,dt);
   float runBlend=runBlendSm;
   Vector3 localVel=player?player.transform.InverseTransformDirection(vel):Vector3.zero;
   fwdFactorSm=Smooth(fwdFactorSm,
     speed>0.1f?Mathf.Clamp(localVel.z/speed,-1f,1f):0f,10f,dt);
   sideFactorSm=Smooth(sideFactorSm,
     speed>0.1f?Mathf.Clamp(localVel.x/speed,-1f,1f):0f,10f,dt);
   float fwdFactor=fwdFactorSm, sideFactor=sideFactorSm;
   stridePhase+=dt*2f*Mathf.PI*speed/Mathf.Lerp(3.2f,4.2f,runBlend);
   float amp=Mathf.Lerp(30f,48f,runBlend)*moveBlend*Mathf.Abs(fwdFactor);
   float breath=Mathf.Sin(t*1.6f);
   // body bob / sway / lean (footBody local axes = player axes, forward +z)
   // sin^2 bob: same shape as |sin| but without the velocity cusp at
   // foot-strike; idle weight shifts slowly from foot to foot
   float bobShape=Mathf.Sin(stridePhase); bobShape*=bobShape;
   Vector3 offset=new Vector3(Mathf.Sin(t*0.45f)*0.03f*(1f-moveBlend),
     bobShape*(0.035f+0.05f*runBlend)*moveBlend
     +Mathf.Sin(stridePhase*2f)*0.008f*moveBlend // phase19 head/torso bob
     +breath*0.008f*(1f-moveBlend)-landSquash*0.06f,0f);
   float bodyPitch=(3f+7f*runBlend)*moveBlend+breath*0.8f*(1f-moveBlend)
                  +airBlend*6f+landSquash*8f;
   // lean into on-foot turns from the actual heading change
   if(player){ Vector3 f=player.transform.forward;
     float yawNow=Mathf.Atan2(f.x,f.z)*Mathf.Rad2Deg;
     if(footYawValid){ float rate=Mathf.Clamp(
         Mathf.DeltaAngle(prevFootYaw,yawNow)/dt,-180f,180f);
       footYawRateSm=Smooth(footYawRateSm,rate,6f,dt); }
     prevFootYaw=yawNow; footYawValid=true; }
   float bodyRoll=Mathf.Sin(stridePhase)*3.5f*moveBlend
                 +Mathf.Sin(t*0.5f)*1.6f*(1f-moveBlend)+sideFactor*6f*moveBlend
                 +Mathf.Clamp(-footYawRateSm*0.03f,-7f,7f)*moveBlend;
   float bodyYaw=Mathf.Sin(stridePhase)*4f*moveBlend;
   if(transitioning){ // step up/down: arc toward the bike, reach for the bars
     offset+=riding?new Vector3(mountSide*(1f-0.65f*e),swing*0.25f+e*0.35f,0f)
                    :new Vector3(-0.75f*e,swing*0.25f+e*0.35f,0f);
     bodyPitch+=swing*10f; bodyRoll+=mountSide*swing*8f; }
   footBody.transform.localPosition=offset;
   footBody.transform.localRotation=Quaternion.Euler(bodyPitch,bodyYaw,bodyRoll);
   if(!footBuilt) return;
   // legs: swing + knee bend on recovery; arms counter-swing with elbow bend
   AnimateSide(hipL,kneeL,shoulderL,elbowL,shoeL,-1,amp,runBlend,moveBlend,breath,
               sideFactor,swing,transitioning,airBlend,landSquash);
   AnimateSide(hipR,kneeR,shoulderR,elbowR,shoeR,1,amp,runBlend,moveBlend,breath,
               sideFactor,swing,transitioning,airBlend,landSquash);
   // head look-around when idle, stabilised while moving; after a few idle
   // seconds the phone comes out and the head drops to it for a while
   footIdleTime=moveBlend<0.15f&&!transitioning?footIdleTime+dt:0f;
   bool phoneOut=footIdleTime>3.5f&&Mathf.Sin(t*0.35f)>-0.2f;
   // raise/lower the phone over ~0.3s instead of snapping the arm up
   phoneBlend=Smooth(phoneBlend,phoneOut?1f:0f,7f,dt);
   if(phoneProp&&phoneProp.gameObject.activeSelf!=(phoneBlend>0.05f))
     phoneProp.gameObject.SetActive(phoneBlend>0.05f);
   float lookYaw=(Mathf.Sin(t*0.4f)*26f+Mathf.Sin(t*0.17f)*12f)*(1f-moveBlend);
   float lookPitch=30f*phoneBlend;
   lookYaw*=1f-0.75f*phoneBlend;
   footLookYawSm=Smooth(footLookYawSm,lookYaw,7f,dt); lookYaw=footLookYawSm;
   if(footHead) footHead.localRotation=
     Quaternion.Euler(-bodyPitch*0.6f+lookPitch,lookYaw,-bodyRoll*0.6f)*footHeadRot;
   if(footCap) footCap.localRotation=
     Quaternion.Euler(-bodyPitch*0.6f+lookPitch,lookYaw*0.92f,-bodyRoll*0.6f)*footCapRot;
   if(phoneBlend>0.001f&&elbowL) // blend toward the phone pose, elbow tucked
     elbowL.localRotation=Quaternion.Slerp(elbowL.localRotation,
       Quaternion.Euler(-78f,0,10f),phoneBlend);
   if(bagPivot) // satchel lags the stride, settles when idle
     bagPivot.localRotation=Quaternion.Euler(
       Mathf.Sin(stridePhase-0.7f)*9f*moveBlend+airBlend*-14f,0f,
       Mathf.Sin(stridePhase-0.4f)*6f*moveBlend+bodyRoll*0.4f);
   if(phoneBlend>0.001f&&shoulderL)
     shoulderL.localRotation=Quaternion.Slerp(shoulderL.localRotation,
       Quaternion.Euler(-34f,0,-8f),phoneBlend);
  }
 
  void AnimateSide(Transform hip,Transform knee,Transform shoulder,Transform elbow,
                   Transform shoe,int side,float amp,float runBlend,float moveBlend,float breath,
                   float sideFactor,float swing,bool transitioning,float air,float squash){
   if(!hip) return;
   float ph=stridePhase+(side>0?0f:Mathf.PI);
   float thighPitch=-Mathf.Sin(ph)*amp;
   float kneeBend=Mathf.Max(0f,-Mathf.Cos(ph))*(35f+30f*runBlend)*moveBlend+4f*moveBlend;
   float armPitch=Mathf.Sin(ph-0.38f)*amp*0.75f+breath*2f*(1f-moveBlend); // phase19 arm lag
   float elbowBend=-(10f+38f*runBlend)*moveBlend-8f
                   -Mathf.Max(0f,Mathf.Sin(ph))*15f*moveBlend;
   if(transitioning){ // crossing leg swings over, hands reach for the bars
     if(side!=(int)mountSide){ thighPitch+=-30f*swing; kneeBend+=40f*swing; }
     armPitch+=-45f*swing; elbowBend+=-15f*swing; }
   if(air>0.001f){ // jump/fall: legs trail and tuck, arms come up for balance
     thighPitch=Mathf.Lerp(thighPitch,side>0?-38f:-16f,air);
     kneeBend=Mathf.Lerp(kneeBend,side>0?58f:32f,air);
     armPitch=Mathf.Lerp(armPitch,-52f,air);
     elbowBend=Mathf.Lerp(elbowBend,-28f,air); }
   kneeBend+=squash*26f; // landing absorbs through the knees
   hip.localRotation=Quaternion.Euler(thighPitch,0f,
     side*2f+Mathf.Sin(ph)*10f*Mathf.Abs(sideFactor)*moveBlend);
   knee.localRotation=Quaternion.Euler(kneeBend,0f,0f);
   shoulder.localRotation=Quaternion.Euler(armPitch,0f,
     side*(6f+3f*runBlend+36f*air));
   elbow.localRotation=Quaternion.Euler(elbowBend,0f,0f);
   if(shoe){ // toe-off push at the back of the stride, flat at strike
     float toeOff=Mathf.Max(0f,Mathf.Cos(ph))*(16f+22f*runBlend)*moveBlend;
     float heelUp=Mathf.Max(0f,-Mathf.Sin(ph))*7f*moveBlend;
     shoe.localRotation=Quaternion.Euler(toeOff-heelUp,0f,0f); }
  }
 }
}
