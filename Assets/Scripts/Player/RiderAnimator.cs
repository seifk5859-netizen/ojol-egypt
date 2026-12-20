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
 // Mount/dismount: PlayerController still teleports, but visibility/pose now
 // cross over 0.5s — leg swings over the seat, body arcs in/out — instead of
 // popping. Mount side is read from where the player stands.
 public class RiderAnimator : MonoBehaviour {
  public MotorbikeController bike; public PlayerController player; public GameObject footBody;
  public float MountPhase { get; private set; } = 1f; // 0 = on foot, 1 = riding
  public bool IsTransitioning => MountPhase>0.001f&&MountPhase<0.999f;

  enum Role { Root, Pelvis, Torso, Neck, Head, Helmet, UpperArm, Forearm, Glove, Thigh, Shin, Shoe }
  class Part { public Transform t; public Role role; public int side; public bool isRoot;
    public Vector3 basePos, baseScale; public Quaternion baseWorldRot, totalDelta; }
  readonly List<Part> parts=new List<Part>();
  readonly Dictionary<Transform,Part> byTransform=new Dictionary<Transform,Part>();
  // on-foot procedural limbs
  Transform shoulderL,shoulderR,elbowL,elbowR,hipL,hipR,kneeL,kneeR,footHead,footCap;
  Quaternion footHeadRot, footCapRot; bool footBuilt;
  // smoothed state
  float steerSm, kmhSm, accelSm, prevKmh, headYawSm, helmetYawSm, buzzPhase, stridePhase;
  float bounce, bounceVel, prevBikeY, prevBikeVy, mountSide=1f, idleTime, moveBlendSm;
  bool prevBikeYValid;
  static Material shirtMat, pantsMat, skinMat, shoeMat;

  public void Init(params Transform[] riderRoots){
   foreach(var r in riderRoots){ if(!r) continue;
    AddPart(r,Classify(r.name,true),true);
    foreach(var c in r.GetComponentsInChildren<Transform>(true)){
     if(c==r) continue;
     var role=Classify(c.name,false);
     if(role!=Role.Root) AddPart(c,role,false); // Root here means "unclassified, skip"
    } }
   BuildFootLimbs();
  }
  void Start(){ if(parts.Count==0) BuildFootLimbs(); } // inspector-wired fallback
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
   if(!shirtMat){ shirtMat=Mat(new Color(.15f,.35f,.8f)); pantsMat=Mat(new Color(.16f,.18f,.3f));
     skinMat=Mat(new Color(.85f,.65f,.5f)); shoeMat=Mat(new Color(.12f,.12f,.14f)); }
   var body=footBody.transform.Find("Body");
   if(body){ body.localPosition=new Vector3(0,1.14f,0); body.localScale=new Vector3(.52f,.40f,.40f); }
   Limb(footBody.transform,"Hips",new Vector3(0,.84f,0),PrimitiveType.Capsule,
        Vector3.zero,new Vector3(.46f,.20f,.36f),pantsMat);
   Limb(footBody.transform,"Neck",new Vector3(0,1.60f,0),PrimitiveType.Cylinder,
        Vector3.zero,new Vector3(.16f,.14f,.16f),skinMat);
   footHead=footBody.transform.Find("Head"); footCap=footBody.transform.Find("Cap");
   if(footHead) footHeadRot=footHead.localRotation;
   if(footCap) footCapRot=footCap.localRotation;
   shoulderL=Arm(-1); shoulderR=Arm(1); hipL=Leg(-1); hipR=Leg(1);
   elbowL=shoulderL.GetChild(1); elbowR=shoulderR.GetChild(1);
   kneeL=hipL.GetChild(1); kneeR=hipR.GetChild(1);
  }
  Transform Arm(int side){
   var shoulder=Pivot(footBody.transform,side<0?"ShoulderL":"ShoulderR",
     new Vector3(side*.34f,1.40f,0));
   Limb(shoulder,"UpperArm",Vector3.zero,PrimitiveType.Capsule,
     new Vector3(0,-.17f,0),new Vector3(.15f,.30f,.15f),shirtMat);
   var elbow=Pivot(shoulder,"Elbow",new Vector3(0,-.34f,0));
   Limb(elbow,"Forearm",Vector3.zero,PrimitiveType.Capsule,
     new Vector3(0,-.15f,0),new Vector3(.13f,.26f,.13f),skinMat);
   Limb(elbow,"Hand",Vector3.zero,PrimitiveType.Sphere,
     new Vector3(0,-.32f,0),Vector3.one*.14f,skinMat);
   return shoulder;
  }
  Transform Leg(int side){
   var hip=Pivot(footBody.transform,side<0?"HipL":"HipR",new Vector3(side*.15f,.84f,0));
   Limb(hip,"Thigh",Vector3.zero,PrimitiveType.Capsule,
     new Vector3(0,-.21f,0),new Vector3(.20f,.34f,.20f),pantsMat);
   var knee=Pivot(hip,"Knee",new Vector3(0,-.42f,0));
   Limb(knee,"Shin",Vector3.zero,PrimitiveType.Capsule,
     new Vector3(0,-.19f,0),new Vector3(.16f,.32f,.16f),pantsMat);
   Limb(knee,"Shoe",Vector3.zero,PrimitiveType.Cube,
     new Vector3(0,-.38f,.07f),new Vector3(.17f,.09f,.32f),shoeMat);
   return hip;
  }
  static Transform Pivot(Transform parent,string name,Vector3 pos){
   var go=new GameObject(name); go.transform.SetParent(parent,false);
   go.transform.localPosition=pos; return go.transform; }
  static void Limb(Transform parent,string name,Vector3 pivotPos,PrimitiveType type,
                   Vector3 offset,Vector3 scale,Material mat){
   var holder=pivotPos==Vector3.zero?parent:Pivot(parent,name+"Pivot",pivotPos);
   var go=GameObject.CreatePrimitive(type); go.name=name;
   go.transform.SetParent(holder,false); go.transform.localPosition=offset;
   go.transform.localScale=scale; Destroy(go.GetComponent<Collider>());
   go.GetComponent<Renderer>().sharedMaterial=mat; }
  static Material Mat(Color c){ var m=new Material(
    Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard")); m.color=c; return m; }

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
   float accel=(kmh-prevKmh)/Mathf.Max(dt,0.001f)/3.6f; prevKmh=kmh; // m/s^2
   accelSm=Smooth(accelSm,Mathf.Clamp(accel,-9f,9f),5f,dt);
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
   bounceVel+=(-90f*bounce-11f*bounceVel)*dt;
   bounce=Mathf.Clamp(bounce+bounceVel*dt,-0.06f,0.06f);

   float breath=Mathf.Sin(t*1.6f);
   float pitch=2f+7f*k+Mathf.Clamp(-accelSm*2.2f,-9f,9f)+breath*1.1f*idle;
   float roll=-steerSm*(11f*k-3f*(1f-k))          // lean in at speed, counter at crawl
              +Mathf.Sin(t*0.7f)*1.5f*idle
              +Mathf.Sin(t*2.3f)*2f*Mathf.Clamp01(k*6f)*(1f-k); // low-speed balance wobble
   float yaw=steerSm*7f*k;
   float bob=Mathf.Sin(buzzPhase)*(0.004f+0.012f*k)+breath*0.008f*idle+bounce;
   Vector3 rootOffset=new Vector3(steerSm*0.055f*k,bob,
                                  Mathf.Clamp(-accelSm*0.012f,-0.05f,0.05f));
   // transition arc: rider slides in from the mount side, leg over the seat
   if(transitioning){
     rootOffset+=new Vector3(mountSide*(1f-e)*0.55f,swing*0.18f-(1f-e)*0.25f,-(1f-e)*0.1f);
     roll+=mountSide*(1f-e)*14f; pitch+=swing*6f; }
   // head: look into the turn, stabilise against lean/crouch; idle look-around
   float lookYaw=steerSm*(12f+16f*k)*(1f-idle)
                +(Mathf.Sin(t*0.35f)*22f+Mathf.Sin(t*0.13f)*10f)*idle;
   headYawSm=Smooth(headYawSm,lookYaw,7f,dt);
   helmetYawSm=Smooth(helmetYawSm,lookYaw,3.5f,dt); // helmet lags the head
   float glance=Mathf.Pow(Mathf.Max(0f,Mathf.Sin(t*0.21f)),8f)*14f*idle; // phone glance
   float vib=Mathf.Sin(buzzPhase)*(0.6f+2.2f*k);
   float footTap=idleTime>1.5f?Mathf.Sin(t*7f)*7f:0f;

   Quaternion rootDelta=Delta(pitch,yaw,roll);
   // Per-role extras. Spine fractions are small because they accumulate down
   // root>pelvis>torso>neck>head; they also read correctly if the FBX
   // hierarchy is flat (all parts siblings under the root). Limb extras
   // compose explicitly when the parent part is NOT an ancestor, so a flat
   // hierarchy still keeps gloves on forearms and shoes on shins.
   Quaternion UpperArmExtra(int side)=>Delta(pitch*0.2f+steerSm*side*7f*k+vib*0.6f,0f,
                                             side*(breath*1.5f*idle+2f*k));
   Quaternion ForearmExtra(int side)=>Delta(-4f*k-steerSm*side*5f*k+vib,0f,side*2f*k);
   Quaternion ThighExtra(int side)=>Delta(vib*0.4f,0f,-side*3f*k)
     *(transitioning&&side!=(int)mountSide?Delta(-28f*swing,0f,-side*30f*swing)
                                          :Quaternion.identity);
   Quaternion ShinExtra(int side)=>Delta(2f*k,0f,-side*2f*k)
     *(transitioning&&side!=(int)mountSide?Delta(35f*swing,0f,0f):Quaternion.identity);
   foreach(var p in parts){
     if(p.isRoot&&p.t.gameObject.activeSelf!=(MountPhase>0.35f))
       p.t.gameObject.SetActive(MountPhase>0.35f);
     // nearest animated ancestor (parts are collected parent-first)
     Part ancestor=null;
     for(var a=p.t.parent;a!=null;a=a.parent)
       if(byTransform.TryGetValue(a,out ancestor)) break;
     bool under(Role r)=>ancestor!=null&&ancestor.role==r;
     Quaternion extra;
     if(under(p.role)) extra=Quaternion.identity; // e.g. helmet stripes: follow parent exactly
     else extra=p.role switch{
       Role.Root=>rootDelta,
       Role.Pelvis=>Delta(pitch*0.1f,-yaw*0.5f,roll*0.05f),
       Role.Torso=>Delta(pitch*0.25f+breath*0.8f*idle,yaw*0.5f,roll*0.15f),
       Role.Neck=>Delta(-pitch*0.5f,headYawSm*0.35f,-roll*0.4f),
       Role.Head=>Delta(-pitch*0.6f+glance,headYawSm*0.65f,-roll*0.5f),
       // helmet: lag difference if it rides on the head, full lagged head
       // motion if it is a sibling mesh
       Role.Helmet=>under(Role.Head)
         ?Delta(0f,(helmetYawSm-headYawSm)*0.5f,0f)
         :Delta(-pitch*0.6f+glance,helmetYawSm*0.85f,-roll*0.5f),
       Role.UpperArm=>UpperArmExtra(p.side),
       Role.Forearm=>under(Role.UpperArm)?ForearmExtra(p.side)
                                         :ForearmExtra(p.side)*UpperArmExtra(p.side),
       Role.Glove=>Delta(vib*0.8f,0f,0f)
         *(under(Role.Forearm)||under(Role.UpperArm)?Quaternion.identity
           :ForearmExtra(p.side)*UpperArmExtra(p.side)),
       Role.Thigh=>ThighExtra(p.side),
       Role.Shin=>under(Role.Thigh)?ShinExtra(p.side)
                                   :ShinExtra(p.side)*ThighExtra(p.side),
       Role.Shoe=>Delta(p.side>0?footTap:0f,0f,0f)
         *(under(Role.Shin)||under(Role.Thigh)?Quaternion.identity
           :ShinExtra(p.side)*ThighExtra(p.side)),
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
   vel.y=0f; float speed=vel.magnitude; // cc.velocity includes gravity; horizontal only
   float moveBlend=Smooth(moveBlendSm,Smooth01(0.2f,1.4f,speed),8f,dt);
   moveBlendSm=moveBlend;
   float runBlend=Mathf.Clamp01((speed-3.6f)/2.4f);
   Vector3 localVel=player?player.transform.InverseTransformDirection(vel):Vector3.zero;
   float fwdFactor=speed>0.1f?Mathf.Clamp(localVel.z/speed,-1f,1f):0f;
   float sideFactor=speed>0.1f?Mathf.Clamp(localVel.x/speed,-1f,1f):0f;
   stridePhase+=dt*2f*Mathf.PI*speed/Mathf.Lerp(3.2f,4.2f,runBlend);
   float amp=Mathf.Lerp(30f,48f,runBlend)*moveBlend*Mathf.Abs(fwdFactor);
   float breath=Mathf.Sin(t*1.6f);
   // body bob / sway / lean (footBody local axes = player axes, forward +z)
   Vector3 offset=new Vector3(0f,
     Mathf.Abs(Mathf.Sin(stridePhase))*(0.035f+0.05f*runBlend)*moveBlend
     +breath*0.008f*(1f-moveBlend),0f);
   float bodyPitch=(3f+7f*runBlend)*moveBlend+breath*0.8f*(1f-moveBlend);
   float bodyRoll=Mathf.Sin(stridePhase)*3.5f*moveBlend
                 +Mathf.Sin(t*0.5f)*1.6f*(1f-moveBlend)+sideFactor*6f*moveBlend;
   float bodyYaw=Mathf.Sin(stridePhase)*4f*moveBlend;
   if(transitioning){ // step up/down: arc toward the bike, reach for the bars
     offset+=riding?new Vector3(mountSide*(1f-0.65f*e),swing*0.25f+e*0.35f,0f)
                    :new Vector3(-0.75f*e,swing*0.25f+e*0.35f,0f);
     bodyPitch+=swing*10f; bodyRoll+=mountSide*swing*8f; }
   footBody.transform.localPosition=offset;
   footBody.transform.localRotation=Quaternion.Euler(bodyPitch,bodyYaw,bodyRoll);
   if(!footBuilt) return;
   // legs: swing + knee bend on recovery; arms counter-swing with elbow bend
   AnimateSide(hipL,kneeL,shoulderL,elbowL,-1,amp,runBlend,moveBlend,breath,
               sideFactor,swing,transitioning);
   AnimateSide(hipR,kneeR,shoulderR,elbowR,1,amp,runBlend,moveBlend,breath,
               sideFactor,swing,transitioning);
   // head look-around when idle, stabilised while moving
   float lookYaw=(Mathf.Sin(t*0.4f)*26f+Mathf.Sin(t*0.17f)*12f)*(1f-moveBlend);
   if(footHead) footHead.localRotation=
     Quaternion.Euler(-bodyPitch*0.6f,lookYaw,-bodyRoll*0.6f)*footHeadRot;
   if(footCap) footCap.localRotation=
     Quaternion.Euler(-bodyPitch*0.6f,lookYaw*0.92f,-bodyRoll*0.6f)*footCapRot;
  }
 
  void AnimateSide(Transform hip,Transform knee,Transform shoulder,Transform elbow,
                   int side,float amp,float runBlend,float moveBlend,float breath,
                   float sideFactor,float swing,bool transitioning){
   if(!hip) return;
   float ph=stridePhase+(side>0?0f:Mathf.PI);
   float thighPitch=-Mathf.Sin(ph)*amp;
   float kneeBend=Mathf.Max(0f,-Mathf.Cos(ph))*(35f+30f*runBlend)*moveBlend+4f*moveBlend;
   float armPitch=Mathf.Sin(ph)*amp*0.75f+breath*2f*(1f-moveBlend);
   float elbowBend=-(10f+38f*runBlend)*moveBlend-8f
                   -Mathf.Max(0f,Mathf.Sin(ph))*15f*moveBlend;
   if(transitioning){ // crossing leg swings over, hands reach for the bars
     if(side!=(int)mountSide){ thighPitch+=-30f*swing; kneeBend+=40f*swing; }
     armPitch+=-45f*swing; elbowBend+=-15f*swing; }
   hip.localRotation=Quaternion.Euler(thighPitch,0f,
     side*2f+Mathf.Sin(ph)*10f*Mathf.Abs(sideFactor)*moveBlend);
   knee.localRotation=Quaternion.Euler(kneeBend,0f,0f);
   shoulder.localRotation=Quaternion.Euler(armPitch,0f,side*(6f+3f*runBlend));
   elbow.localRotation=Quaternion.Euler(elbowBend,0f,0f);
  }
 }
}
