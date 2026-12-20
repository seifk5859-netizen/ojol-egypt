using UnityEngine;
namespace OjolEgypt.City {
 // HERO DISTRICT: block (3,3), the shaabi block SW of the spawn intersection,
 // rebuilt building-by-building instead of the generic Block() pass. Four
 // hand-specced buildings (different footprint/floors/facade/shop on EVERY
 // outward face, corner bays, setback top floors), recessed windows with
 // reveals/mullions/curtains and شيش shutters in mixed states, balconies with
 // corbels + baluster railings (some enclosed, laundry, plants, AC), floor
 // bands, pilasters, cornices, exposed-brick patches and weather streaks,
 // shopfronts with lit interiors, goods shelves, bordered Arabic signs on all
 // eight shops, sloped striped awnings with valances, tiled sidewalks with
 // black/white painted curbs, road edge lines/arrows/parking bays, ahwa
 // corner, sagging utility wires and dense street props.
 // Performance contract unchanged: quantized shared palette only, everything
 // static so CombineChunk merges the whole block into ~one mesh per material,
 // chunk stays in `chunks` for ChunkCuller distance culling. No new lights,
 // no textures, no per-frame code.
 public partial class CityGenerator {
  // Egyptian hero palette (quantized; a handful of extra shared materials).
  static readonly Color HStone=new Color(.80f,.72f,.58f), HStoneD=new Color(.62f,.54f,.43f),
   HBrick=new Color(.62f,.34f,.24f), HBrickD=new Color(.52f,.28f,.20f),
   HTeal=new Color(.16f,.42f,.40f), HGreen=new Color(.20f,.45f,.30f),
   HWood=new Color(.45f,.31f,.19f), HWoodD=new Color(.34f,.23f,.14f),
   HMetal=new Color(.30f,.32f,.34f), HMetalL=new Color(.62f,.64f,.66f),
   HGlass=new Color(.13f,.20f,.27f), HGlassL=new Color(.25f,.38f,.45f),
   HLit=new Color(.98f,.78f,.42f), HCurtain=new Color(.92f,.88f,.80f),
   HPave=new Color(.66f,.61f,.54f), HPaveD=new Color(.55f,.50f,.44f),
   HAsphalt=new Color(.16f,.16f,.17f), HLine=new Color(.92f,.90f,.82f),
   HBlack=new Color(.13f,.13f,.14f), HWhite=new Color(.94f,.93f,.90f),
   HLeaf=new Color(.16f,.38f,.18f), HLeafL=new Color(.24f,.47f,.21f),
   HSoil=new Color(.36f,.27f,.18f), HStreak=new Color(.45f,.40f,.34f);


  // Low-poly sphere/cylinder/beam for the hero block: the detail count is
  // high, so primitive meshes (515-vert spheres) would blow the vertex budget.
  static Mesh hSphMesh,hCylMesh;
  static Mesh HSphMesh{ get{ if(!hSphMesh){
   int lon=10,lat=7; var verts=new System.Collections.Generic.List<Vector3>();
   var tris=new System.Collections.Generic.List<int>();
   for(int i=0;i<=lat;i++){ float phi=Mathf.PI*i/lat;
    for(int j=0;j<=lon;j++){ float th=2f*Mathf.PI*j/lon;
     verts.Add(new Vector3(Mathf.Sin(phi)*Mathf.Cos(th),Mathf.Cos(phi),
                           Mathf.Sin(phi)*Mathf.Sin(th))*0.5f); } }
   for(int i=0;i<lat;i++) for(int j=0;j<lon;j++){
    int a=i*(lon+1)+j,b=a+lon+1; tris.Add(a);tris.Add(b);tris.Add(a+1);
    tris.Add(b);tris.Add(b+1);tris.Add(a+1); }
   hSphMesh=new Mesh(); hSphMesh.vertices=verts.ToArray();
   hSphMesh.triangles=tris.ToArray(); hSphMesh.RecalculateNormals(); } return hSphMesh; } }
  static Mesh HCylMesh{ get{ if(!hCylMesh){
   int seg=10; var verts=new System.Collections.Generic.List<Vector3>();
   var tris=new System.Collections.Generic.List<int>();
   for(int i=0;i<=seg;i++){ float th=2f*Mathf.PI*i/seg;
    verts.Add(new Vector3(Mathf.Cos(th)*0.5f,1f,Mathf.Sin(th)*0.5f));
    verts.Add(new Vector3(Mathf.Cos(th)*0.5f,-1f,Mathf.Sin(th)*0.5f)); }
   for(int i=0;i<seg;i++){ int a=i*2; tris.Add(a);tris.Add(a+2);tris.Add(a+1);
    tris.Add(a+1);tris.Add(a+2);tris.Add(a+3); }
   int topC=verts.Count; verts.Add(Vector3.up);
   int botC=verts.Count; verts.Add(Vector3.down);
   for(int i=0;i<seg;i++){ tris.Add(topC);tris.Add(i*2+2);tris.Add(i*2);
    tris.Add(botC);tris.Add(i*2+1);tris.Add(i*2+3); }
   hCylMesh=new Mesh(); hCylMesh.vertices=verts.ToArray();
   hCylMesh.triangles=tris.ToArray(); hCylMesh.RecalculateNormals(); } return hCylMesh; } }
  static GameObject HPrim(string name,Mesh mesh,Vector3 pos,Vector3 scale,Color col,Transform parent){
   var go=new GameObject(name); go.transform.SetParent(parent,false);
   go.transform.localPosition=pos; go.transform.localScale=scale;
   go.AddComponent<MeshFilter>().sharedMesh=mesh;
   var r=go.AddComponent<MeshRenderer>(); r.sharedMaterial=Mat(col);
   r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off; return go; }
  static GameObject HSph(string name,Vector3 pos,Vector3 scale,Color col,Transform parent)=>
   HPrim(name,HSphMesh,pos,scale,col,parent);
  static GameObject HCyl(string name,Vector3 pos,float diameter,float height,Color col,Transform parent)=>
   HPrim(name,HCylMesh,pos,new Vector3(diameter,height,diameter),col,parent);
  static GameObject HBeam(string name,Vector3 a,Vector3 b,float d,Color col,Transform parent){
   var go=HCyl(name,(a+b)/2f,d,(b-a).magnitude/2f,col,parent);
   go.transform.localRotation=Quaternion.FromToRotation(Vector3.up,(b-a).normalized); return go; }
  struct HeroSpec { public float x,z,w,d,floorH; public int floors;
   public Color body,trim,paint; public string shopZ,shopX; public Color signZ,signX;
   public bool setback,enclosed; }
  void HeroBlock(Transform parent,System.Random rng){
   var specs=new[]{
    // NE corner building: the one facing spawn on both streets.
    new HeroSpec{x=15.5f,z=15.5f,w=27f,d=27f,floors=6,floorH=3.15f,
     body=new Color(.76f,.55f,.34f),trim=HStone,paint=HTeal,
     shopZ="كشري الحارة",shopX="قهوة النيل",signZ=new Color(.75f,.15f,.1f),
     signX=new Color(0,.55f,.25f),setback=true,enclosed=false},
    new HeroSpec{x=-15.5f,z=15.5f,w=25f,d=26f,floors=5,floorH=3.05f,
     body=new Color(.72f,.48f,.36f),trim=new Color(.88f,.80f,.66f),paint=HGreen,
     shopZ="صيدلية الشفا",shopX="مكتبة النور",signZ=new Color(0,.55f,.25f),
     signX=new Color(.1f,.3f,.8f),setback=false,enclosed=true},
    new HeroSpec{x=15.5f,z=-15.5f,w=26f,d=24f,floors=7,floorH=3.0f,
     body=new Color(.80f,.64f,.40f),trim=HStone,paint=new Color(.55f,.25f,.15f),
     shopZ="فرن بلدي",shopX="عصير قصب",signZ=new Color(.95f,.6f,0),
     signX=new Color(.9f,.2f,.5f),setback=true,enclosed=false},
    new HeroSpec{x=-15.5f,z=-15.5f,w=24f,d=25f,floors=4,floorH=3.25f,
     body=new Color(.66f,.44f,.30f),trim=HStoneD,paint=HTeal,
     shopZ="بقالة الأمين",shopX="ورشة الأمل",signZ=new Color(.1f,.3f,.8f),
     signX=new Color(.55f,.57f,.60f),setback=false,enclosed=true}};
   foreach(var s in specs) HeroBuilding(parent,rng,s);
   HeroSidewalks(parent,rng);
   HeroStreetProps(parent,rng);
   HeroAlley(parent,rng);
  }

  // Face-local box: u along the facade, v out from the wall plane.
  static GameObject FBox(Transform p,Vector3 c,Vector3 n,float u,float y,float v,
                         float su,float sy,float depth,Color col){
   var t=new Vector3(n.z,0f,-n.x);
   var pos=c+t*u+n*v+Vector3.up*y;
   var size=Mathf.Abs(n.z)>0.5f?new Vector3(su,sy,depth):new Vector3(depth,sy,su);
   return Box("Hero",pos,size,col,p,false);
  }
  static void FSign(Transform p,string text,Vector3 c,Vector3 n,float u,float y,float v,float h){
   var t=new Vector3(n.z,0f,-n.x);
   SignText(p,text,c+t*u+n*v+Vector3.up*y,Mathf.Atan2(n.x,n.z)*Mathf.Rad2Deg+180f,h);
  }

  void HeroBuilding(Transform parent,System.Random rng,HeroSpec s){
   float h=s.floors*s.floorH;
   int nx=s.x>0?1:-1, nz=s.z>0?1:-1;
   var c=new Vector3(s.x,0f,s.z);
   Box("HeroBuilding",c+Vector3.up*(h/2f),new Vector3(s.w,h,s.d),s.body,parent,true);
   // stone plinth with block joints + painted ground band (typical shaabi base)
   Box("Plinth",c+Vector3.up*0.45f,new Vector3(s.w+0.35f,0.9f,s.d+0.35f),HStoneD,parent,false);
   Box("PaintBand",c+Vector3.up*1.15f,new Vector3(s.w+0.18f,0.55f,s.d+0.18f),s.paint,parent,false);
   // main cornice: two stepped ledges + dentil row on outward faces
   Box("Cornice",c+Vector3.up*(h+0.10f),new Vector3(s.w+0.55f,0.24f,s.d+0.55f),s.trim,parent,false);
   Box("Cornice",c+Vector3.up*(h+0.34f),new Vector3(s.w+0.95f,0.26f,s.d+0.95f),s.trim,parent,false);
   Roof(parent,0,rng,s.x,s.z,s.w,s.d,h+0.45f);
   if(s.setback){ // setback top floor with its own terrace parapet + pergola
    float sw=s.w-7f, sd=s.d-7f, sy=h+0.45f;
    Box("Setback",new Vector3(s.x-nx*1.5f,sy+1.45f,s.z-nz*1.5f),new Vector3(sw,2.9f,sd),
        new Color(s.body.r*1.06f,s.body.g*1.06f,s.body.b*1.06f),parent,true);
    Box("SetbackRoof",new Vector3(s.x-nx*1.5f,sy+3.0f,s.z-nz*1.5f),
        new Vector3(sw+0.7f,0.24f,sd+0.7f),s.trim,parent,false);
    for(int i=0;i<4;i++){ // pergola beams over the terrace corner
     var beam=Box("Pergola",new Vector3(s.x+nx*(s.w/2f-2.2f),sy+2.55f,
        s.z+nz*(s.d/2f-4.4f+i*1.45f)),new Vector3(4.6f,0.14f,0.3f),HWood,parent,false);
     beam.transform.localRotation=Quaternion.Euler(0f,0f,0f); }
    foreach(float px in new[]{-1.9f,1.9f})
     Box("PergolaPost",new Vector3(s.x+nx*(s.w/2f-0.35f),sy+1.25f,s.z+nz*(s.d/2f-2.2f)+px),
         new Vector3(0.2f,2.5f,0.2f),HWoodD,parent,false);
    for(int i=0;i<3;i++) HSph("TerracePlant",new Vector3(s.x+nx*(s.w/2f-1.1f),sy+0.75f,
        s.z+nz*(s.d/2f-5.5f+i*2.6f)),new Vector3(1.15f,0.95f,1.15f),i%2==0?HLeaf:HLeafL,parent);
   }
   // both outward faces fully dressed
   HeroFace(parent,rng,s,new Vector3(0f,0f,nz),s.shopZ,s.signZ);
   HeroFace(parent,rng,s,new Vector3(nx,0f,0f),s.shopX,s.signX);
   // corner bay: stacked corner balconies wrapping the street corner
   float cxp=s.x+nx*(s.w/2f), czp=s.z+nz*(s.d/2f);
   for(int f=1;f<s.floors;f++){
    float y=f*s.floorH;
    Box("CornerSlab",new Vector3(cxp+nx*0.55f,y+0.02f,czp+nz*0.55f),
        new Vector3(3.4f,0.26f,3.4f),HStone,parent,false);
    HeroRail(parent,new Vector3(cxp+nx*2.18f,y,czp+nz*0.55f),new Vector3(nx,0f,0f),3.3f);
    HeroRail(parent,new Vector3(cxp+nx*0.55f,y,czp+nz*2.18f),new Vector3(0f,0f,nz),3.3f);
    if(rng.NextDouble()<0.6) HSph("CornerPlant",new Vector3(cxp+nx*1.75f,y+0.55f,czp+nz*1.75f),
        new Vector3(0.85f,0.75f,0.85f),HLeafL,parent);
   }
   // drainpipe down the corner + junction boxes / conduit runs
   HCyl("Drainpipe",new Vector3(cxp+nx*0.28f,h/2f,czp-nz*(s.d*0.30f)),0.24f,h/2f,HMetalL,parent);
   Box("MeterBox",new Vector3(cxp+nx*0.22f,1.7f,czp-nz*(s.d*0.18f)),
       new Vector3(0.3f,1.0f,0.85f),HMetal,parent,false);
  }

  void HeroFace(Transform parent,System.Random rng,HeroSpec s,Vector3 n,string shop,Color signC){
   bool zFace=Mathf.Abs(n.z)>0.5f;
   float len=zFace?s.w:s.d;                       // facade length
   float half=(zFace?s.d:s.w)/2f;                 // wall plane offset
   var c=new Vector3(s.x,0f,s.z)+n*half;          // point on the wall plane
   float h=s.floors*s.floorH;
   // pilasters between bays + floor bands + dentils under the cornice
   int bays=Mathf.Max(3,Mathf.RoundToInt(len/6.5f));
   for(int i=0;i<=bays;i++){
    float u=-len/2f+i*(len/bays);
    FBox(parent,c,n,u,h/2f+0.6f,0.10f,0.85f,h-1.2f,0.22f,
         new Color(s.body.r*0.92f,s.body.g*0.92f,s.body.b*0.92f));
    FBox(parent,c,n,u,1.55f,0.16f,1.05f,0.5f,0.34f,s.trim); // pilaster capital/base
   }
   for(int f=1;f<s.floors;f++)
    FBox(parent,c,n,0f,f*s.floorH-0.12f,0.09f,len,0.26f,0.2f,s.trim);
   for(int i=0;i<Mathf.FloorToInt(len/1.7f);i++)
    FBox(parent,c,n,-len/2f+0.8f+i*1.7f,h-0.32f,0.16f,0.55f,0.34f,0.3f,s.trim);
   // exposed-brick patches + weather streaks (shaabi wear, kept subtle)
   for(int i=0;i<3;i++){
    float u=(float)(rng.NextDouble()-0.5)*(len-5f), y=2.2f+(float)rng.NextDouble()*(h-4f);
    FBox(parent,c,n,u,y,0.045f,1.6f+(float)rng.NextDouble()*1.8f,1.1f,0.07f,
         rng.NextDouble()<0.5?HBrick:HBrickD);
    for(int b=0;b<3;b++) FBox(parent,c,n,u,y-0.35f+b*0.35f,0.09f,1.5f,0.06f,0.05f,HStreak);
   }
   HeroShop(parent,rng,s,c,n,len,shop,signC);
   // residential entrance beside the shop: recessed door, canopy, steps, lamp
   float doorU=len/2f-2.1f;
   FBox(parent,c,n,doorU,1.55f,0.10f,2.0f,3.1f,0.24f,HStoneD);
   FBox(parent,c,n,doorU,1.45f,0.20f,1.55f,2.9f,0.16f,HWoodD);
   FBox(parent,c,n,doorU,1.45f,0.30f,0.09f,2.9f,0.06f,HMetalL);
   FBox(parent,c,n,doorU+0.55f,1.45f,0.32f,0.16f,0.16f,0.1f,Gold);
   FBox(parent,c,n,doorU,3.35f,0.85f,2.7f,0.16f,1.8f,signC);
   FBox(parent,c,n,doorU,0.14f,0.75f,2.3f,0.28f,1.5f,HStone);
   FBox(parent,c,n,doorU,0.05f,1.35f,2.6f,0.1f,0.9f,HPaveD);
   HSph("DoorLamp",c+new Vector3(n.z,0f,-n.x)*(doorU-1.35f)+n*0.4f+Vector3.up*2.95f,
       Vector3.one*0.42f,HLit,parent);
   // upper floors
   for(int f=1;f<s.floors;f++){
    float y0=f*s.floorH;
    for(int b=0;b<bays;b++){
     float u=-len/2f+(b+0.5f)*(len/bays);
     bool balcony=(b+f)%2==0||rng.NextDouble()<0.35;
     if(balcony) HeroBalcony(parent,rng,s,c,n,u,y0,len/bays-0.7f);
     else HeroWindow(parent,rng,c,n,u,y0+1.72f,1.55f,1.95f);
     if(rng.NextDouble()<0.55){ // AC unit + drip pipe under a random bay
      float au=u+(float)(rng.NextDouble()-0.5)*2.4f;
      FBox(parent,c,n,au,y0+0.72f,0.42f,1.15f,0.82f,0.6f,HWhite);
      FBox(parent,c,n,au,y0+0.72f,0.74f,0.95f,0.62f,0.05f,HMetalL);
      FBox(parent,c,n,au+0.45f,y0+0.1f,0.18f,0.09f,0.7f,0.09f,HMetalL);
     }
    }
   }
  }

  // Recessed window: protruding surround, glass set back in a dark reveal,
  // mullion cross, sill + lintel, curtain, شيش shutters open/closed/half.
  void HeroWindow(Transform parent,System.Random rng,Vector3 c,Vector3 n,
                  float u,float y,float w,float hh){
   FBox(parent,c,n,u,y,0.07f,w+0.42f,hh+0.42f,0.16f,HStone);          // surround
   FBox(parent,c,n,u,y,0.10f,w+0.14f,hh+0.14f,0.14f,HBlack);          // dark reveal
   bool lit=rng.NextDouble()<0.24;
   FBox(parent,c,n,u,y,0.13f,w,hh,0.08f,lit?HLit:(rng.NextDouble()<0.5?HGlass:HGlassL));
   if(rng.NextDouble()<0.55) // curtain half-drawn behind the glass line
    FBox(parent,c,n,u-w*0.26f,y+0.08f,0.18f,w*0.44f,hh*0.86f,0.04f,HCurtain);
   FBox(parent,c,n,u,y,0.20f,0.09f,hh,0.06f,HWoodD);                  // mullions
   FBox(parent,c,n,u,y+hh*0.18f,0.20f,w,0.09f,0.06f,HWoodD);
   FBox(parent,c,n,u,y-hh/2f-0.16f,0.24f,w+0.55f,0.16f,0.42f,HStone); // sill
   FBox(parent,c,n,u,y+hh/2f+0.30f,0.18f,w+0.6f,0.2f,0.3f,HStone);    // lintel
   Color shut=Shutter[rng.Next(Shutter.Length)];
   double state=rng.NextDouble();
   if(state<0.34){ // closed شيش with slats
    foreach(float sd in new[]{-1f,1f}){
     FBox(parent,c,n,u+sd*w*0.26f,y,0.24f,w*0.5f,hh,0.07f,shut);
     for(int sl=0;sl<3;sl++)
      FBox(parent,c,n,u+sd*w*0.26f,y-hh*0.3f+sl*hh*0.3f,0.29f,w*0.44f,0.07f,0.04f,HBlack);
    }
   } else if(state<0.78){ // open flat against the wall (one side sometimes shut)
    foreach(float sd in new[]{-1f,1f}){
     if(state>0.62f&&sd>0){ FBox(parent,c,n,u+sd*w*0.26f,y,0.24f,w*0.5f,hh,0.07f,shut); continue; }
     FBox(parent,c,n,u+sd*(w*0.5f+0.34f),y,0.14f,w*0.46f,hh,0.07f,shut);
     FBox(parent,c,n,u+sd*(w*0.5f+0.34f),y,0.19f,w*0.36f,0.1f,0.04f,HWoodD);
    }
   }
   if(rng.NextDouble()<0.3){ // flower box on the sill
    FBox(parent,c,n,u,y-hh/2f-0.02f,0.42f,w*0.85f,0.34f,0.4f,HBrick);
    HSph("Flowers",c+new Vector3(n.z,0f,-n.x)*u+n*0.45f+Vector3.up*(y-hh/2f+0.28f),
        new Vector3(w*0.8f,0.45f,0.45f),rng.NextDouble()<0.5?HLeafL:new Color(.85f,.35f,.45f),parent);
   }
  }

  // Balcony: slab on corbels, baluster railing (or enclosed شيش), door-window
  // behind, laundry line, plant, storage. Rail centre passed in world space.
  void HeroRail(Transform parent,Vector3 centre,Vector3 n,float len){
   var t=new Vector3(n.z,0f,-n.x);
   FBox(parent,centre,n,0f,1.02f,0f,len,0.13f,0.13f,HMetal);   // top rail
   FBox(parent,centre,n,0f,0.16f,0f,len,0.09f,0.09f,HMetal);   // bottom rail
   int bars=Mathf.Max(3,Mathf.FloorToInt(len/0.72f));
   for(int i=0;i<=bars;i++)
    FBox(parent,centre,n,-len/2f+i*(len/bars),0.59f,0f,0.07f,0.86f,0.07f,HMetalL);
   foreach(float sd in new[]{-1f,1f}) // newel posts with ball finials
    FBox(parent,centre,n,sd*len/2f,0.55f,0f,0.15f,1.1f,0.15f,HMetal);
  }
  void HeroBalcony(Transform parent,System.Random rng,HeroSpec s,Vector3 c,Vector3 n,
                   float u,float y0,float bw){
   float depth=1.65f;
   FBox(parent,c,n,u,y0+0.03f,depth/2f,bw,0.26f,depth,HStone);            // slab
   FBox(parent,c,n,u,y0-0.16f,depth/2f,bw-0.3f,0.14f,depth-0.25f,HStoneD);
   foreach(float sd in new[]{-0.38f,0f,0.38f}){                            // corbels
    var t=new Vector3(n.z,0f,-n.x);
    HBeam("Corbel",c+t*(u+sd*bw)+n*0.12f+Vector3.up*(y0-0.95f),
         c+t*(u+sd*bw)+n*(depth-0.25f)+Vector3.up*(y0-0.18f),0.17f,HStoneD,parent);
   }
   // tall balcony door + side window behind the rail
   HeroWindow(parent,rng,c,n,u-bw*0.24f,y0+1.55f,1.25f,2.45f);
   HeroWindow(parent,rng,c,n,u+bw*0.27f,y0+1.80f,1.15f,1.7f);
   var t2=new Vector3(n.z,0f,-n.x);
   if(s.enclosed&&rng.NextDouble()<0.55){ // enclosed balcony: شيش + glass band
    Color shut=Shutter[rng.Next(Shutter.Length)];
    FBox(parent,c,n,u,y0+0.62f,depth-0.06f,bw,0.95f,0.1f,shut);
    FBox(parent,c,n,u,y0+1.78f,depth-0.06f,bw,1.3f,0.08f,HGlassL);
    for(int i=0;i<4;i++) FBox(parent,c,n,u-bw/2f+i*bw/3f,y0+1.78f,depth-0.01f,0.1f,1.3f,0.06f,HWoodD);
    FBox(parent,c,n,u,y0+2.5f,depth/2f,bw+0.25f,0.14f,depth+0.2f,HStoneD); // cap slab
   } else {
    HeroRail(parent,c+t2*u+n*(depth-0.07f)+Vector3.up*(y0+0.16f),n,bw);
    foreach(float sd in new[]{-1f,1f}) // side rails back to the wall
     HeroRail(parent,c+t2*(u+sd*bw/2f)+n*(depth/2f)+Vector3.up*(y0+0.16f),t2*sd,depth-0.1f);
    if(rng.NextDouble()<0.65){ // laundry over the rail
     FBox(parent,c,n,u,y0+1.62f,depth+0.05f,bw*0.82f,0.045f,0.045f,HBlack);
     int items=2+rng.Next(0,3);
     for(int i=0;i<items;i++)
      FBox(parent,c,n,u-bw*0.32f+i*(bw*0.64f/Mathf.Max(1,items-1)),y0+1.12f,depth+0.07f,
           0.78f,0.82f,0.06f,Cloth[rng.Next(Cloth.Length)]);
    }
    if(rng.NextDouble()<0.5) HSph("BalconyPlant",
        c+t2*(u+bw*0.36f)+n*(depth-0.4f)+Vector3.up*(y0+0.55f),
        new Vector3(0.8f,0.7f,0.8f),HLeaf,parent);
    if(rng.NextDouble()<0.35) FBox(parent,c,n,u-bw*0.34f,y0+0.55f,0.55f,0.9f,0.8f,0.7f,
        Goods[rng.Next(Goods.Length)]); // storage crate / jerry can
   }
  }

  // Shopfront: recessed lit interior with shelves/goods, columns, bordered
  // Arabic sign + blade sign, sloped striped awning with scalloped valance,
  // display crates, menu board, hanging lanterns, step.
  void HeroShop(Transform parent,System.Random rng,HeroSpec s,Vector3 c,Vector3 n,
                float len,string shop,Color signC){
   float sw=len-6.2f, su=-1.6f; // leaves room for the entrance door bay
   bool closed=shop=="ورشة الأمل";
   FBox(parent,c,n,su,1.75f,0.12f,sw+0.7f,3.5f,0.26f,s.trim);            // surround
   FBox(parent,c,n,su,1.65f,0.20f,sw,3.1f,0.18f,
        closed?new Color(.55f,.57f,.60f):new Color(.20f,.16f,.12f));     // interior/shutter
   if(closed){
    for(int i=0;i<6;i++) FBox(parent,c,n,su,0.45f+i*0.5f,0.32f,sw,0.09f,0.05f,HMetalL);
    FBox(parent,c,n,su+sw*0.3f,1.1f,0.36f,0.7f,1.4f,0.08f,HMetal);      // wicket door
   } else {
    FBox(parent,c,n,su,2.85f,0.26f,sw*0.94f,0.5f,0.06f,HLit);           // warm interior glow
    for(int sh=0;sh<2;sh++){                                             // shelves + goods
     FBox(parent,c,n,su,1.05f+sh*0.95f,0.30f,sw*0.9f,0.09f,0.3f,HWood);
     int items=Mathf.FloorToInt(sw/1.55f);
     for(int i=0;i<items;i++)
      FBox(parent,c,n,su-sw*0.42f+i*1.55f,1.38f+sh*0.95f,0.32f,0.72f,0.58f,0.34f,
           Goods[rng.Next(Goods.Length)]);
    }
    int mull=Mathf.FloorToInt(sw/2.6f);                                  // glass + mullions
    for(int i=0;i<=mull;i++)
     FBox(parent,c,n,su-sw/2f+i*(sw/mull),1.65f,0.46f,0.14f,3.1f,0.1f,HMetalL);
    FBox(parent,c,n,su,3.12f,0.46f,sw,0.16f,0.1f,HMetalL);
    FBox(parent,c,n,su,0.22f,0.46f,sw,0.44f,0.12f,s.paint);             // kick plate
    // open door leaf, angled
    var t=new Vector3(n.z,0f,-n.x);
    var door=FBox(parent,c,n,su+sw*0.38f,1.5f,0.75f,1.35f,2.95f,0.1f,HGlassL);
    door.transform.localRotation=Quaternion.Euler(0f,
        Mathf.Atan2(n.x,n.z)*Mathf.Rad2Deg+38f,0f);
    FBox(parent,c,n,su+sw*0.38f,1.5f,0.82f,0.12f,0.5f,0.08f,Gold);      // handle
   }
   foreach(float sd in new[]{-1f,1f}){                                   // columns + capitals
    FBox(parent,c,n,su+sd*(sw/2f+0.55f),1.8f,0.30f,0.75f,3.6f,0.55f,s.trim);
    FBox(parent,c,n,su+sd*(sw/2f+0.55f),3.68f,0.34f,1.0f,0.3f,0.7f,s.trim);
   }
   // sign board: coloured panel, white border, Arabic name, under-lights
   FBox(parent,c,n,su,4.35f,0.38f,sw+1.6f,1.25f,0.5f,signC);
   FBox(parent,c,n,su,4.35f,0.66f,sw+1.25f,0.95f,0.06f,HWhite);
   FBox(parent,c,n,su,4.35f,0.70f,sw+0.95f,0.72f,0.05f,signC);
   FSign(parent,shop,c,n,su,4.35f,0.78f,1.05f);
   for(int i=0;i<5;i++) HSph("SignLight",
       c+new Vector3(n.z,0f,-n.x)*(su-sw*0.4f+i*sw*0.2f)+n*0.72f+Vector3.up*3.62f,
       Vector3.one*0.3f,HLit,parent);
   // perpendicular blade sign with border
   var bt=new Vector3(n.z,0f,-n.x);
   var blade=Box("BladeSign",c+bt*(su-sw/2f-0.4f)+n*1.35f+Vector3.up*3.6f,
       Mathf.Abs(n.z)>0.5f?new Vector3(0.18f,1.9f,2.0f):new Vector3(2.0f,1.9f,0.18f),
       ShopSign[rng.Next(ShopSign.Length)],parent,false);
   Box("BladeArm",c+bt*(su-sw/2f-0.4f)+n*0.65f+Vector3.up*4.45f,
       Mathf.Abs(n.z)>0.5f?new Vector3(0.12f,0.12f,1.5f):new Vector3(1.5f,0.12f,0.12f),
       HMetal,parent,false);
   // sloped striped awning + scalloped valance + support rods
   int stripes=Mathf.FloorToInt(sw/1.8f);
   for(int i=0;i<stripes;i++){
    float u=su-sw/2f+(i+0.5f)*(sw/stripes);
    var strip=FBox(parent,c,n,u,3.28f,1.55f,sw/stripes+0.03f,0.12f,2.9f,
                   i%2==0?signC:HWhite);
    strip.transform.localRotation=Quaternion.Euler(
        Mathf.Abs(n.z)>0.5f?n.z*16f:0f,0f,Mathf.Abs(n.x)>0.5f?-n.x*16f:0f);
    FBox(parent,c,n,u,2.82f,2.92f,sw/stripes*0.82f,0.42f,0.07f,
         i%2==0?HWhite:signC);                                           // valance scallop
   }
   foreach(float sd in new[]{-1f,1f})
    HBeam("AwningRod",c+bt*(su+sd*sw*0.46f)+n*0.25f+Vector3.up*2.1f,
         c+bt*(su+sd*sw*0.46f)+n*2.85f+Vector3.up*2.95f,0.07f,HMetal,parent);
   // pavement display: crates, goods piles, menu A-board, lanterns, step
   FBox(parent,c,n,su,0.10f,1.05f,sw*0.7f,0.2f,1.7f,HStone);
   for(int i=0;i<3;i++){
    float u=su-sw*0.34f+i*sw*0.3f;
    FBox(parent,c,n,u,0.55f,2.15f,1.25f,0.85f,1.0f,HWood);
    HSph("DisplayGoods",c+bt*u+n*2.15f+Vector3.up*1.18f,new Vector3(1.2f,0.55f,0.95f),
        Goods[rng.Next(Goods.Length)],parent);
   }
   var menu=FBox(parent,c,n,su+sw*0.44f,0.72f,2.5f,1.05f,1.45f,0.09f,HWhite);
   menu.transform.localRotation=Quaternion.Euler(
       Mathf.Abs(n.z)>0.5f?n.z*14f:0f,Mathf.Atan2(n.x,n.z)*Mathf.Rad2Deg,
       Mathf.Abs(n.x)>0.5f?-n.x*14f:0f);
   for(int i=0;i<3;i++) HSph("ShopLantern",
       c+bt*(su-sw*0.36f+i*sw*0.36f)+n*2.75f+Vector3.up*2.45f,Vector3.one*0.46f,HLit,parent);
  }

  // Tiled sidewalks round the block, black/white painted curbs on the two
  // spawn-facing streets, corner ramp, road edge lines, lane arrows, parking
  // bays and a drain grate. Local +39 = road centre lines east/north.
  void HeroSidewalks(Transform parent,System.Random rng){
   foreach(int sd in new[]{-1,1}){
    // pavement slabs (east/west + north/south), tile joints every 2m
    Box("Pavement",new Vector3(sd*30.6f,0.14f,0f),new Vector3(3.6f,0.28f,64f),HPave,parent,true);
    Box("Pavement",new Vector3(0f,0.14f,sd*30.6f),new Vector3(64f,0.28f,3.6f),HPave,parent,true);
    for(int i=0;i<16;i++){
     Box("TileJoint",new Vector3(sd*30.6f,0.29f,-30f+i*4f),new Vector3(3.6f,0.03f,0.09f),HPaveD,parent,false);
     Box("TileJoint",new Vector3(-30f+i*4f,0.29f,sd*30.6f),new Vector3(0.09f,0.03f,3.6f),HPaveD,parent,false);
    }
    Box("PaveBand",new Vector3(sd*29.15f,0.29f,0f),new Vector3(0.55f,0.03f,64f),HBrick,parent,false);
    Box("PaveBand",new Vector3(0f,0.29f,sd*29.15f),new Vector3(64f,0.03f,0.55f),HBrick,parent,false);
   }
   // painted curb segments (أسود وأبيض) east + north, plain stone west/south
   for(int i=0;i<32;i++){
    Color curb=i%2==0?HBlack:HWhite;
    Box("Curb",new Vector3(32.55f,0.17f,-31f+i*2f),new Vector3(0.42f,0.34f,2f),curb,parent,false);
    Box("Curb",new Vector3(-31f+i*2f,0.17f,32.55f),new Vector3(2f,0.34f,0.42f),curb,parent,false);
    Box("Curb",new Vector3(-32.55f,0.17f,-31f+i*2f),new Vector3(0.42f,0.34f,2f),HStoneD,parent,false);
    Box("Curb",new Vector3(-31f+i*2f,0.17f,-32.55f),new Vector3(2f,0.34f,0.42f),HStoneD,parent,false);
   }
   // corner ramp + tactile strip at the spawn corner
   var ramp=Box("CurbRamp",new Vector3(33.4f,0.10f,33.4f),new Vector3(3.2f,0.2f,3.2f),HPaveD,parent,true);
   ramp.transform.localRotation=Quaternion.Euler(0f,45f,0f);
   for(int i=0;i<4;i++) HCyl("Tactile",new Vector3(31.6f+i*0.55f,0.31f,31.6f+i*0.55f),
       0.34f,0.03f,new Color(.95f,.75f,.2f),parent);
   // road markings on the east (x=39) and north (z=39) streets
   Box("EdgeLine",new Vector3(33.6f,0.055f,0f),new Vector3(0.32f,0.03f,72f),HLine,parent,false);
   Box("EdgeLine",new Vector3(0f,0.055f,33.6f),new Vector3(72f,0.03f,0.32f),HLine,parent,false);
   foreach(float az in new[]{-18f,14f}){ // straight-ahead arrows, east street
    Box("ArrowShaft",new Vector3(42.2f,0.055f,az),new Vector3(0.55f,0.03f,4.4f),HLine,parent,false);
    var head=Box("ArrowHead",new Vector3(42.2f,0.055f,az+2.9f),new Vector3(1.9f,0.03f,1.9f),HLine,parent,false);
    head.transform.localRotation=Quaternion.Euler(0f,45f,0f);
   }
   foreach(float ax in new[]{-14f,18f}){ // arrows, north street
    Box("ArrowShaft",new Vector3(ax,0.055f,35.8f),new Vector3(4.4f,0.03f,0.55f),HLine,parent,false);
    var head=Box("ArrowHead",new Vector3(ax+2.9f,0.055f,35.8f),new Vector3(1.9f,0.03f,1.9f),HLine,parent,false);
    head.transform.localRotation=Quaternion.Euler(0f,45f,0f);
   }
   for(int i=0;i<5;i++){ // parking bays along the east curb
    float z=-26f+i*6.4f;
    Box("BayLine",new Vector3(35.4f,0.055f,z),new Vector3(3.4f,0.03f,0.28f),HLine,parent,false);
    if(i==4) Box("BayLine",new Vector3(35.4f,0.055f,z+6.4f),new Vector3(3.4f,0.03f,0.28f),HLine,parent,false);
   }
   Box("BayLine",new Vector3(37.05f,0.055f,-13.2f),new Vector3(0.28f,0.03f,32f),HLine,parent,false);
   // drain grate + patched asphalt + oil stain near the corner
   Box("Drain",new Vector3(33.9f,0.06f,24f),new Vector3(0.9f,0.04f,1.8f),HMetal,parent,false);
   for(int i=0;i<5;i++) Box("DrainSlot",new Vector3(33.9f,0.085f,23.35f+i*0.33f),
       new Vector3(0.7f,0.02f,0.13f),HBlack,parent,false);
   Box("Patch",new Vector3(40f,0.045f,-6f),new Vector3(5.5f,0.025f,4f),
       new Color(.20f,.20f,.21f),parent,false);
   HCyl("OilStain",new Vector3(36.5f,0.05f,8f),2.6f,0.02f,new Color(.10f,.10f,.11f),parent);
   // bollards guarding the spawn corner pavement
   foreach(float t in new[]{24f,28f,32f}){
    HCyl("Bollard",new Vector3(31.9f,0.55f,t),0.34f,0.55f,HMetal,parent);
    HCyl("Bollard",new Vector3(t,0.55f,31.9f),0.34f,0.55f,HMetal,parent);
    HCyl("BollardBand",new Vector3(31.9f,0.92f,t),0.37f,0.09f,HWhite,parent);
    HCyl("BollardBand",new Vector3(t,0.92f,31.9f),0.37f,0.09f,HWhite,parent);
   }
  }

  void HeroStreetProps(Transform parent,System.Random rng){
   // double-arm lamps on the spawn corner + mid-block
   foreach(var lp in new[]{new Vector3(30.8f,0f,30.8f),new Vector3(30.8f,0f,-2f),
                           new Vector3(-2f,0f,30.8f)}){
    HCyl("LampPost",lp+Vector3.up*3.1f,0.3f,3.1f,HMetal,parent);
    HCyl("LampBase",lp+Vector3.up*0.45f,0.62f,0.45f,HMetal,parent);
    foreach(float sd in new[]{-1f,1f}){
     HBeam("LampArm",lp+Vector3.up*6.15f,lp+new Vector3(sd*1.7f,6.55f,0f),0.13f,HMetal,parent);
     Box("LampHead",lp+new Vector3(sd*1.85f,6.5f,0f),new Vector3(1.05f,0.2f,0.45f),HLit,parent,false);
    }
   }
   // utility poles + sagging wire spans across the corner (catenary segments)
   var poles=new[]{new Vector3(31.2f,0f,12f),new Vector3(31.2f,0f,-20f),
                   new Vector3(12f,0f,31.2f),new Vector3(-20f,0f,31.2f)};
   foreach(var pp in poles){
    Box("Pole",pp+Vector3.up*3.9f,new Vector3(0.34f,7.8f,0.34f),HWoodD,parent,false);
    Box("Crossarm",pp+Vector3.up*7.45f,new Vector3(2.4f,0.18f,0.18f),HWoodD,parent,false);
    Box("Crossarm",pp+Vector3.up*6.85f,new Vector3(0.18f,0.18f,2.0f),HWoodD,parent,false);
    for(int i=0;i<3;i++) HCyl("Insulator",pp+new Vector3(-0.95f+i*0.95f,7.68f,0f),
        0.17f,0.12f,HWhite,parent);
    Box("PoleBox",pp+Vector3.up*3.4f+new Vector3(0.3f,0f,0f),new Vector3(0.28f,0.9f,0.7f),HMetal,parent,false);
   }
   void SagWire(Vector3 a,Vector3 b,float sag){
    int seg=7; Vector3 prev=a;
    for(int i=1;i<=seg;i++){
     float t=i/(float)seg;
     var p=Vector3.Lerp(a,b,t)+Vector3.down*(Mathf.Sin(t*Mathf.PI)*sag);
     HBeam("Wire",prev,p,0.05f,HBlack,parent); prev=p;
    }
   }
   for(int w=0;w<3;w++){
    float off=-0.95f+w*0.95f;
    SagWire(poles[0]+new Vector3(off,7.75f,0f),poles[1]+new Vector3(off,7.75f,0f),1.15f);
    SagWire(poles[2]+new Vector3(off,7.75f,0f),poles[3]+new Vector3(off,7.75f,0f),1.15f);
   }
   SagWire(poles[0]+Vector3.up*7.1f,new Vector3(29f,13.5f,29f),0.8f); // service drop to hero bldg
   SagWire(poles[2]+Vector3.up*7.1f,new Vector3(24f,10.5f,29f),0.7f);
   // ahwa corner on the NE pavement: tables, chairs, shisha, big umbrella
   HCyl("AhwaUmbrella",new Vector3(27.5f,3.35f,27.5f),7.6f,0.32f,HGreen,parent);
   HCyl("UmbPole",new Vector3(27.5f,1.7f,27.5f),0.16f,1.7f,HWoodD,parent);
   foreach(var tp in new[]{new Vector3(24.8f,0f,27.5f),new Vector3(27.5f,0f,24.6f),
                           new Vector3(30f,0f,27.8f)}){
    HCyl("AhwaTable",tp+Vector3.up*0.78f,1.25f,0.06f,HMetalL,parent);
    HCyl("AhwaLeg",tp+Vector3.up*0.39f,0.15f,0.39f,HMetal,parent);
    HSph("Teapot",tp+Vector3.up*1.02f,Vector3.one*0.36f,HMetalL,parent);
    HCyl("Shisha",tp+new Vector3(0.85f,0.42f,0.3f),0.34f,0.42f,new Color(.15f,.4f,.7f),parent);
    HBeam("ShishaStem",tp+new Vector3(0.85f,0.8f,0.3f),tp+new Vector3(0.85f,1.35f,0.3f),0.08f,Gold,parent);
    foreach(float sd in new[]{-1f,1f}){
     Box("ChairSeat",tp+new Vector3(sd*1.05f,0.5f,0f),new Vector3(0.62f,0.1f,0.62f),HWood,parent,false);
     Box("ChairBack",tp+new Vector3(sd*1.36f,0.95f,0f),new Vector3(0.09f,0.85f,0.62f),HWood,parent,false);
     foreach(float lz in new[]{-0.24f,0.24f})
      Box("ChairLeg",tp+new Vector3(sd*1.05f,0.25f,lz),new Vector3(0.09f,0.5f,0.09f),HWoodD,parent,false);
    }
   }
   // tea cart, gas bottles, crates, dumpster + bags, poster board, trees
   Box("TeaCart",new Vector3(30.5f,0.95f,18f),new Vector3(1.35f,1.35f,2.3f),
       new Color(.15f,.4f,.7f),parent,true);
   HCyl("CartUmbrella",new Vector3(30.3f,3.15f,18f),4.8f,0.3f,new Color(.9f,.3f,.3f),parent);
   HCyl("Urn",new Vector3(30.3f,2.05f,17.4f),0.62f,0.4f,HMetalL,parent);
   for(int i=0;i<3;i++) HCyl("GasBottle",new Vector3(30.6f,0.68f,-14f+i*0.9f),
       0.66f,0.62f,new Color(.85f,.45f,.12f),parent);
   for(int i=0;i<4;i++) Box("Crate",new Vector3(30.4f,0.5f+(i>1?0.95f:0f),-24f+(i%2)*1.15f),
       Vector3.one*0.95f,i%2==0?HWood:new Color(.62f,.47f,.30f),parent,false);
   Box("Dumpster",new Vector3(-30.2f,0.85f,26f),new Vector3(1.6f,1.5f,2.9f),HGreen,parent,true);
   Box("DumpsterLid",new Vector3(-30.2f,1.68f,26f),new Vector3(1.7f,0.14f,3.0f),
       new Color(.16f,.36f,.24f),parent,false);
   for(int i=0;i<3;i++) HSph("TrashBag",new Vector3(-29.2f,0.42f,23.9f+i*0.95f),
       new Vector3(0.85f,0.8f,0.85f),HBlack,parent);
   Box("PosterBoard",new Vector3(18f,1.7f,31.9f),new Vector3(4.6f,2.5f,0.16f),HWoodD,parent,false);
   for(int i=0;i<6;i++) Box("Poster",new Vector3(16.3f+(i%3)*1.7f,2.15f-(i/3)*1.05f,32.02f),
       new Vector3(1.35f,0.9f,0.05f),Cloth[i%Cloth.Length],parent,false);
   // ficus trees in square planters + palms at the far corners
   foreach(var tp in new[]{new Vector3(30.6f,0f,6f),new Vector3(6f,0f,30.6f),
                           new Vector3(30.6f,0f,-30.6f)}){
    Box("Planter",tp+Vector3.up*0.4f,new Vector3(2.0f,0.8f,2.0f),HBrick,parent,true);
    Box("Soil",tp+Vector3.up*0.82f,new Vector3(1.8f,0.08f,1.8f),HSoil,parent,false);
    HCyl("Trunk",tp+Vector3.up*2.2f,0.55f,1.45f,HWoodD,parent);
    HSph("Canopy",tp+Vector3.up*4.9f,new Vector3(4.4f,3.4f,4.4f),HLeaf,parent);
    HSph("Canopy",tp+new Vector3(1.3f,4.0f,0.8f),new Vector3(2.9f,2.4f,2.9f),HLeafL,parent);
    HSph("Canopy",tp+new Vector3(-1.2f,4.2f,-0.9f),new Vector3(2.6f,2.2f,2.6f),HLeaf,parent);
   }
   Palm(parent,rng,-30.6f,-30.6f); Palm(parent,rng,-30.6f,8f);
   // parked handcart + bicycle-ish frame by the bakery side
   Box("Cart",new Vector3(30.2f,1.0f,-6f),new Vector3(1.9f,0.18f,3.0f),HWood,parent,true);
   foreach(float sd in new[]{-1f,1f}){
    var wheel=HCyl("CartWheel",new Vector3(30.2f+sd*1.05f,0.52f,-6f),1.05f,0.1f,HBlack,parent);
    wheel.transform.localRotation=Quaternion.Euler(0f,0f,90f);
    HBeam("CartHandle",new Vector3(30.2f+sd*0.7f,1.0f,-4.5f),
         new Vector3(30.2f+sd*0.7f,0.3f,-3.3f),0.09f,HWoodD,parent);
   }
   for(int i=0;i<3;i++) HSph("CartGoods",new Vector3(30.2f,1.38f,-6.9f+i*0.9f),
       new Vector3(1.55f,0.6f,0.85f),Goods[i%Goods.Length],parent);
  }

  // Alley cross between the four buildings: clotheslines, crates, shrine lamp.
  void HeroAlley(Transform parent,System.Random rng){
   for(int i=0;i<3;i++){
    float y=5.2f+i*2.6f;
    HBeam("AlleyLine",new Vector3(-2.2f,y,-14f+i*13f),new Vector3(2.2f,y-0.35f,-14f+i*13f),
         0.045f,HBlack,parent);
    for(int cl=0;cl<3;cl++)
     Box("Laundry",new Vector3(-1.4f+cl*1.4f,y-0.62f,-14f+i*13f),
         new Vector3(1.1f,1.15f,0.07f),Cloth[rng.Next(Cloth.Length)],parent,false);
   }
   for(int i=0;i<3;i++) Box("AlleyCrate",new Vector3((i-1)*1.15f,0.5f,4.5f),
       Vector3.one*0.95f,HWood,parent,false);
   HCyl("AlleyBarrel",new Vector3(1.6f,0.6f,-5f),0.8f,0.6f,new Color(.25f,.4f,.65f),parent);
   HSph("AlleyLamp",new Vector3(0f,3.6f,0f),Vector3.one*0.5f,HLit,parent);
   HBeam("AlleyWire",new Vector3(-2.4f,4.6f,0f),new Vector3(2.4f,4.6f,0f),0.05f,HBlack,parent);
  }
 }
}
