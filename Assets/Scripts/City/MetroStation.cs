using UnityEngine;
namespace OjolEgypt.City {
 // Phase 250 HUGE LEAP 56: a NEW place, not polish. Elevated metro
 // (مترو الحارة) on a viaduct over the x=78 avenue the full length of
 // the city, station + entrance hall + plaza + 4 kiosk shops replacing
 // the SE corner block (117,-39), a 4-car train that runs, brakes and
 // dwells at the platform, delivery points at the entrance/kiosks wired
 // into JobSystem, and an M marker on the minimap. Pillars sit in the
 // road median (never on a sidewalk, never in a junction box).
 public partial class CityGenerator {
  public static int Phase250Metro; public static int Phase251Metro;
  public static readonly Vector3 MetroEntrance=new Vector3(86.5f,0f,-39f);
  static readonly Color MetroRed=new Color(.78f,.10f,.12f),
   MetroCream=new Color(.96f,.93f,.86f), MetroNavy=new Color(.07f,.13f,.28f),
   MetroConcrete=new Color(.72f,.70f,.66f), MetroConcreteD=new Color(.55f,.53f,.49f),
   MetroSteel=new Color(.32f,.36f,.40f), MetroGlass=new Color(.16f,.30f,.40f),
   MetroYellow=new Color(.98f,.76f,.10f);

  static void Hit(Transform parent,Vector3 pos,Vector3 size,string name="MetroHit"){
   var go=new GameObject(name); go.transform.SetParent(parent,false);
   go.transform.localPosition=pos;
   go.AddComponent<BoxCollider>().size=size; Phase250Metro++; }

  // ---- station block (chunk local, centre world 117,-39) ----
  void MetroBlock(Transform parent,System.Random rng,string station="الحارة"){
   // plaza paving: warm stone field, red/cream guide bands to entrance
   Box("MetroPlaza",new Vector3(-13f,0.10f,0f),new Vector3(38f,0.20f,64f),
       new Color(.76f,.68f,.55f),parent,false);
   for(int i=0;i<9;i++) Box("MetroPlazaBand",new Vector3(-30f+i*4.4f,0.21f,0f),
       new Vector3(0.5f,0.03f,64f),i%2==0?MetroRed:MetroCream,parent,false);
   for(int i=0;i<7;i++) Box("MetroPlazaBandZ",new Vector3(-13f,0.205f,-27f+i*9f),
       new Vector3(38f,0.03f,0.45f),MetroConcreteD,parent,false);
   Box("MetroGuide",new Vector3(-24f,0.23f,0f),new Vector3(16f,0.04f,2.2f),MetroRed,parent,false);
   Phase250Metro+=24;
   // east buildings keep the street wall + density behind the plaza
   string[] eastShops={"مكتبة المحطة","حلواني السلام"};
   for(int j=0;j<2;j++){ int sz=j==0?-1:1;
    ReadyBuilding(parent,rng,new HeroSpec{
     x=19f,z=sz*16.5f,w=25f,d=29f,floors=6,floorH=3.1f,
     body=DistrictFacade[3][j],trim=DistrictTrim[3][0],paint=DistrictPaint[3][j],
     shopZ=eastShops[j],shopX=eastShops[1-j],
     signZ=ShopSign[j*2],signX=ShopSign[j*2+1],
     setback=false,enclosed=true,district=3,detail=0.6f,faceX=1,faceZ=sz,
     clothOff=j*3,goodsOff=j*2,shutOff=j,textZ=true,textX=true,
     closedZ=false,closedX=false,style=j+1}); }
   // entrance hall: stone base, glass west front, red band + big sign
   float hx=-13f;
   MetroHallInterior(parent,hx,station); // p251 hollow enterable hall
   Box("MetroHallBase",new Vector3(hx,0.55f,0f),new Vector3(17.6f,1.1f,27.6f),StoneD,parent,false);
   Box("MetroHallRoof",new Vector3(hx,6.55f,0f),new Vector3(18.4f,0.7f,28.4f),MetroNavy,parent,false);
   Box("MetroHallBand",new Vector3(hx-8.56f,5.35f,0f),new Vector3(0.18f,1.7f,27.2f),MetroRed,parent,false);
   SignText(parent,"محطة مترو "+station,new Vector3(hx-8.72f,5.35f,0f),90f,1.05f,20f);
   Box("MetroHallBandE",new Vector3(hx+8.56f,5.35f,0f),new Vector3(0.18f,1.7f,27.2f),MetroRed,parent,false);
   SignText(parent,"محطة مترو "+station,new Vector3(hx+8.72f,5.35f,0f),-90f,1.05f,20f);
   foreach(float sz in new[]{-1f,1f}){
    Box("MetroHallBandSide",new Vector3(hx,5.35f,sz*13.56f),new Vector3(17.2f,1.7f,0.18f),MetroRed,parent,false);
    SignText(parent,"محطة "+station,new Vector3(hx,5.35f,sz*13.72f),sz<0?0f:180f,1.0f,15f); }
   // glass front + mullions + doors (west, facing the avenue)
   Box("MetroGlass",new Vector3(hx-8.58f,2.45f,0f),new Vector3(0.14f,3.9f,24f),MetroGlass,parent,false);
   for(int i=0;i<9;i++) Box("MetroMullion",new Vector3(hx-8.68f,2.45f,-12f+i*3f),
       new Vector3(0.10f,3.9f,0.22f),MetroSteel,parent,false);
   for(int i=0;i<4;i++){ float dz=-9f+i*6f;
    Box("MetroDoor",new Vector3(hx-8.70f,1.55f,dz),new Vector3(0.10f,3.1f,2.4f),MetroNavy,parent,false);
    Box("MetroDoorGlass",new Vector3(hx-8.76f,2.0f,dz),new Vector3(0.06f,1.7f,1.9f),LitGlass,parent,false); }
   // M roundel totem at the plaza corner (readable from spawn avenue)
   Cyl("MetroTotemPost",new Vector3(-29f,2.2f,-13f),0.32f,2.2f,MetroSteel,parent);
   var disc=Cyl("MetroRoundel",new Vector3(-29f,5.2f,-13f),2.6f,0.22f,MetroRed,parent);
   disc.transform.localRotation=Quaternion.Euler(90f,0f,0f);
   SignText(parent,"مترو",new Vector3(-29f,5.2f,-13.32f),0f,0.85f,2.2f);
   SignText(parent,"مترو",new Vector3(-29f,5.2f,-12.68f),180f,0.85f,2.2f);
   Box("MetroTotemSign",new Vector3(-29f,3.55f,-13f),new Vector3(4.6f,0.85f,0.16f),MetroNavy,parent,false);
   SignText(parent,"مترو",new Vector3(-29f,3.55f,-13.12f),0f,0.6f,4f);
   SignText(parent,"مترو",new Vector3(-29f,3.55f,-12.88f),180f,0.6f,4f);
   Hit(parent,new Vector3(-29f,2.2f,-13f),new Vector3(0.5f,4.4f,0.5f));
   // ticket windows + machines + turnstiles on the plaza face
   for(int i=0;i<3;i++){ float dz=-8f+i*8f;
    Box("MetroTicketWin",new Vector3(hx-8.72f,2.5f,dz+2.6f),new Vector3(0.10f,1.5f,2.6f),MetroYellow,parent,false);
    Box("MetroTicketGlass",new Vector3(hx-8.78f,2.6f,dz+2.6f),new Vector3(0.06f,1.1f,2.2f),MetroGlass,parent,false); }
   SignText(parent,"شباك التذاكر",new Vector3(hx-8.80f,3.65f,2.6f),90f,0.5f,7f);
   for(int i=0;i<4;i++){ float dz=-10.5f+i*3.2f;
    Box("MetroTurnstile",new Vector3(-24.5f,0.65f,dz),new Vector3(1.7f,1.3f,0.55f),MetroSteel,parent,false);
    Box("MetroTurnTop",new Vector3(-24.5f,1.36f,dz),new Vector3(1.7f,0.12f,0.6f),MetroRed,parent,false);
    Box("MetroTurnArm",new Vector3(-24.5f,1.05f,dz+0.75f),new Vector3(0.08f,0.08f,1.0f),MetroSteel,parent,false);
    Hit(parent,new Vector3(-24.5f,0.65f,dz),new Vector3(1.7f,1.3f,0.55f)); }
   for(int i=0;i<3;i++){ float dz=6f+i*3.4f;
    Box("MetroTicketMachine",new Vector3(-24.5f,0.95f,dz),new Vector3(0.9f,1.9f,1.1f),MetroNavy,parent,false);
    Box("MetroMachineScreen",new Vector3(-24.98f,1.35f,dz),new Vector3(0.06f,0.7f,0.8f),LitGlass,parent,false);
    Box("MetroMachineSlot",new Vector3(-24.98f,0.75f,dz),new Vector3(0.06f,0.14f,0.6f),MetroYellow,parent,false);
    Hit(parent,new Vector3(-24.5f,0.95f,dz),new Vector3(0.9f,1.9f,1.1f)); }
   // line map board: red line, station dots, names
   Box("MetroMapBoard",new Vector3(-25.5f,2.0f,-18f),new Vector3(0.18f,2.6f,6.4f),MetroCream,parent,false);
   Box("MetroMapFrame",new Vector3(-25.62f,3.42f,-18f),new Vector3(0.14f,0.3f,6.7f),MetroRed,parent,false);
   Box("MetroMapLine",new Vector3(-25.62f,2.25f,-18f),new Vector3(0.06f,0.18f,5.6f),MetroRed,parent,false);
   for(int i=0;i<6;i++) Sph("MetroMapDot",new Vector3(-25.66f,2.25f,-20.6f+i*1.05f),
       Vector3.one*0.30f,i==2?MetroYellow:MetroNavy,parent);
   SignText(parent,"الخط الأحمر",new Vector3(-25.66f,3.0f,-18f),90f,0.55f,5.5f);
   SignText(parent,"الحارة • السوق • الكورنيش",new Vector3(-25.66f,1.35f,-18f),90f,0.42f,6f);
   Hit(parent,new Vector3(-25.5f,1.6f,-18f),new Vector3(0.4f,3.2f,6.4f));
   // clock over the entrance
   var clock=Cyl("MetroClock",new Vector3(hx-9.0f,7.6f,0f),1.7f,0.18f,MetroCream,parent);
   clock.transform.localRotation=Quaternion.Euler(0f,0f,90f);
   Box("MetroClockHand",new Vector3(hx-9.14f,7.85f,0f),new Vector3(0.05f,0.55f,0.09f),MetroNavy,parent,false);
   var hand2=Box("MetroClockHand2",new Vector3(hx-9.14f,7.6f,0.28f),new Vector3(0.05f,0.09f,0.6f),MetroNavy,parent,false);
   // footbridge hall -> platform (enclosed, glass sides, red roof)
   Box("MetroBridgeFloor",new Vector3(-28.5f,7.9f,0f),new Vector3(15f,0.5f,4.6f),MetroConcrete,parent,true); // p251 walkable
   Box("MetroLanding",new Vector3(-31f,7.9f,4.6f),new Vector3(6.5f,0.5f,8.2f),MetroConcrete,parent,true);
   Hit(parent,new Vector3(-28.5f,9.4f,-2.35f),new Vector3(15f,2.6f,0.3f));
   Hit(parent,new Vector3(-28.5f,9.4f,2.35f),new Vector3(15f,2.6f,0.3f));
   Phase251Metro+=4;
   Box("MetroBridgeRoof",new Vector3(-28.5f,10.9f,0f),new Vector3(15f,0.45f,5.2f),MetroRed,parent,false);
   foreach(float sz in new[]{-2.25f,2.25f}){
    Box("MetroBridgeGlass",new Vector3(-28.5f,9.45f,sz),new Vector3(15f,2.4f,0.14f),MetroGlass,parent,false);
    for(int i=0;i<6;i++) Box("MetroBridgePost",new Vector3(-35f+i*2.7f,9.45f,sz),
        new Vector3(0.22f,2.9f,0.22f),MetroSteel,parent,false); }
   // external stairs plaza -> bridge (south side, visible Egyptian detail)
   for(int i=0;i<10;i++) Box("MetroStair",new Vector3(-22f-i*0.95f,0.45f+i*0.78f,8.5f),
       new Vector3(1.0f,0.5f+i*0.0f,3.4f),MetroConcrete,parent,false);
   Beam("MetroStairRail",new Vector3(-21.5f,1.6f,6.9f),new Vector3(-31f,9.2f,6.9f),0.09f,MetroSteel,parent);
   Beam("MetroStairRail",new Vector3(-21.5f,1.6f,10.1f),new Vector3(-31f,9.2f,10.1f),0.09f,MetroSteel,parent);
   { var ramp=new GameObject("MetroStairRamp"); ramp.transform.SetParent(parent,false);
     ramp.transform.localPosition=new Vector3(-26.5f,3.75f,8.5f);
     ramp.transform.localRotation=Quaternion.Euler(0f,0f,-39f);
     ramp.AddComponent<BoxCollider>().size=new Vector3(12.6f,0.35f,3.4f); Phase251Metro++; }
   // 4 kiosk shops round the plaza (delivery points)
   MetroKiosk(parent,new Vector3(-18f,0f,-24f),0,"عصير قصب المحطة",new Color(.20f,.55f,.25f),rng);
   MetroKiosk(parent,new Vector3(-4f,0f,-24f),0,"كشري المحطة",MetroRed,rng);
   MetroKiosk(parent,new Vector3(-18f,0f,24f),1,"جرايد ومجلات",MetroNavy,rng);
   MetroKiosk(parent,new Vector3(-4f,0f,24f),1,"شحن واكسسوار",new Color(.85f,.45f,.08f),rng);
   // benches, planters, palms, bike rack, queue rails
   for(int i=0;i<5;i++){ float bz=-20f+i*10f;
    Box("MetroBench",new Vector3(-27.5f,0.55f,bz),new Vector3(0.7f,0.14f,3.2f),Wood,parent,false);
    Box("MetroBenchBack",new Vector3(-27.15f,1.0f,bz),new Vector3(0.12f,0.8f,3.2f),WoodD,parent,false);
    foreach(float lz in new[]{-1.3f,1.3f})
     Box("MetroBenchLeg",new Vector3(-27.5f,0.28f,bz+lz),new Vector3(0.6f,0.56f,0.16f),MetroSteel,parent,false);
    Hit(parent,new Vector3(-27.5f,0.55f,bz),new Vector3(0.8f,1.1f,3.2f)); }
   for(int i=0;i<6;i++){ float pz=-25f+i*10f;
    Cyl("MetroPlanter",new Vector3(0f,0.45f,pz),1.7f,0.45f,StoneD,parent);
    Sph("MetroShrub",new Vector3(0f,1.25f,pz),new Vector3(1.5f,1.1f,1.5f),
        new Color(.22f,.42f,.24f),parent);
    Hit(parent,new Vector3(0f,0.6f,pz),new Vector3(1.6f,1.2f,1.6f)); }
   for(int i=0;i<4;i++){ float pz=-21f+i*14f;
    Cyl("MetroPalmTrunk",new Vector3(2f,2.6f,pz),0.42f,2.6f,new Color(.45f,.36f,.26f),parent);
    for(int f=0;f<6;f++){ float a=f/6f*Mathf.PI*2f;
     Beam("MetroPalmFrond",new Vector3(2f,5.3f,pz),
       new Vector3(2f+Mathf.Cos(a)*2.4f,4.7f,pz+Mathf.Sin(a)*2.4f),0.13f,
       new Color(.24f,.48f,.26f),parent); }
    Hit(parent,new Vector3(2f,1.4f,pz),new Vector3(0.6f,2.8f,0.6f)); }
   for(int i=0;i<5;i++){ float bz=14f+i*1.1f;
    Beam("MetroBikeRack",new Vector3(-28f,0.1f,bz),new Vector3(-28f,0.95f,bz),0.07f,MetroSteel,parent);
    Beam("MetroBikeRackTop",new Vector3(-28f,0.95f,bz),new Vector3(-27.2f,0.95f,bz),0.07f,MetroSteel,parent); }
   Phase250Metro+=90;
   HeroSidewalks(parent,rng,3,0.6f,true,true);
  }


  // p251: hollow ENTERABLE hall. West doors -> ticket machines (north
  // wall) -> fare gates (barriers toggled by MetroRide after buying)
  // -> south exit -> external stairs -> footbridge -> platform.
  void MetroHallInterior(Transform parent,float hx,string station){
   Color tile=new Color(.88f,.84f,.76f), tileD=new Color(.62f,.58f,.52f);
   // floor + red guide path + tile rhythm
   Box("MetroHallFloor",new Vector3(hx,0.16f,0f),new Vector3(17f,0.32f,27f),tile,parent,true);
   for(int i=0;i<8;i++) Box("MetroHallTileLine",new Vector3(hx-7.4f+i*2.1f,0.335f,0f),
       new Vector3(0.12f,0.03f,26.6f),tileD,parent,false);
   for(int i=0;i<12;i++) Box("MetroHallTileLineZ",new Vector3(hx,0.335f,-12.1f+i*2.2f),
       new Vector3(16.6f,0.03f,0.12f),tileD,parent,false);
   Box("MetroHallGuide",new Vector3(hx-3.5f,0.36f,0f),new Vector3(10f,0.04f,1.6f),MetroRed,parent,false);
   Box("MetroHallGuideS",new Vector3(hx+4.5f,0.36f,6.5f),new Vector3(1.6f,0.04f,13f),MetroRed,parent,false);
   // walls (collide): west with 3 door gaps, east solid, north solid,
   // south with exit gap at local x hx+7
   float wx=hx-8.5f, ex=hx+8.5f;
   foreach(var seg in new[]{(-13.5f,-10.6f),(-7.4f,-1.6f),(1.6f,7.4f),(10.6f,13.5f)}){
    float c=(seg.Item1+seg.Item2)/2f, w=seg.Item2-seg.Item1;
    Box("MetroHallWallW",new Vector3(wx,3.1f,c),new Vector3(0.45f,6.2f,w),Stone,parent,true); }
   foreach(float dz in new[]{-9f,0f,9f})
    Box("MetroHallLintel",new Vector3(wx,4.85f,dz),new Vector3(0.45f,2.7f,3.2f),Stone,parent,true);
   Box("MetroHallWallE",new Vector3(ex,3.1f,0f),new Vector3(0.45f,6.2f,27f),Stone,parent,true);
   Box("MetroHallWallN",new Vector3(hx,3.1f,-13.5f),new Vector3(17f,6.2f,0.45f),Stone,parent,true);
   Box("MetroHallWallS",new Vector3(hx-1.5f,3.1f,13.5f),new Vector3(14f,6.2f,0.45f),Stone,parent,true);
   Box("MetroHallWallS2",new Vector3(hx+8f,3.1f,13.5f),new Vector3(1f,6.2f,0.45f),Stone,parent,true);
   Box("MetroHallLintelS",new Vector3(hx+6.5f,4.85f,13.5f),new Vector3(3f,2.7f,0.45f),Stone,parent,true);
   // ceiling + light panels + red band inside
   Box("MetroHallCeil",new Vector3(hx,6.05f,0f),new Vector3(17f,0.3f,27f),MetroCream,parent,true);
   for(int i=0;i<4;i++) for(int j=0;j<3;j++)
    Box("MetroHallLight",new Vector3(hx-6f+i*4f,5.86f,-8f+j*8f),
        new Vector3(2.6f,0.1f,1.1f),LitGlass,parent,false);
   Box("MetroHallBandIn",new Vector3(ex-0.28f,4.6f,0f),new Vector3(0.1f,1.1f,24f),MetroRed,parent,false);
   SignText(parent,"محطة "+station+" — الخط الأحمر",new Vector3(ex-0.42f,4.6f,0f),90f,0.72f,18f);
   SignText(parent,"تذاكر",new Vector3(hx-4f,4.2f,-13.2f),180f,0.7f,8f);
   SignText(parent,"للرصيف ←",new Vector3(hx+6.5f,3.9f,13.2f),0f,0.62f,7f);
   SignText(parent,"خروج",new Vector3(wx+0.35f,3.9f,0f),-90f,0.6f,6f);
   Box("MetroHallLiningE",new Vector3(ex-0.26f,3.6f,0f),new Vector3(0.08f,4.4f,26.6f),tile,parent,false);
   Box("MetroHallLiningN",new Vector3(hx,3.6f,-13.24f),new Vector3(16.6f,4.4f,0.08f),tile,parent,false);
   Box("MetroHallLiningS",new Vector3(hx,3.6f,13.24f),new Vector3(16.6f,4.4f,0.08f),tile,parent,false);
   Box("MetroHallWainscotE",new Vector3(ex-0.28f,0.85f,0f),new Vector3(0.08f,1.7f,26.6f),
       new Color(.16f,.42f,.40f),parent,false);
   // columns + wall tile wainscot + posters/map inside
   foreach(float cz in new[]{-9f,0f,9f}){
    Cyl("MetroHallCol",new Vector3(hx-5.5f,3f,cz),0.85f,3f,MetroConcrete,parent);
    Cyl("MetroHallColBand",new Vector3(hx-5.5f,1.6f,cz),0.95f,0.3f,MetroRed,parent);
    Hit(parent,new Vector3(hx-5.5f,3f,cz),new Vector3(0.9f,6f,0.9f)); }
   Box("MetroHallWainscot",new Vector3(hx,0.85f,-13.24f),new Vector3(16.6f,1.7f,0.08f),
       new Color(.16f,.42f,.40f),parent,false);
   Box("MetroHallMap",new Vector3(hx+3f,2.9f,-13.2f),new Vector3(7f,2.2f,0.1f),MetroCream,parent,false);
   Box("MetroHallMapLine",new Vector3(hx+3f,2.9f,-13.12f),new Vector3(6.2f,0.16f,0.06f),MetroRed,parent,false);
   for(int i=0;i<5;i++) Sph("MetroHallMapDot",new Vector3(hx+0.6f+i*1.2f,2.9f,-13.1f),
       Vector3.one*0.32f,i==(station=="الحارة"?0:4)?MetroYellow:MetroNavy,parent);
   SignText(parent,"الحارة • السوق • الكورنيش",new Vector3(hx+3f,3.75f,-13.12f),180f,0.45f,6.5f);
   foreach(float pz in new[]{-7f,7f}){
    Box("MetroHallPoster",new Vector3(ex-0.3f,2.7f,pz),new Vector3(0.1f,2.4f,3.2f),
        pz<0?MetroYellow:MetroCream,parent,false);
    Box("MetroHallPosterBar",new Vector3(ex-0.38f,3.6f,pz),new Vector3(0.06f,0.5f,3.2f),MetroRed,parent,false); }
   SignText(parent,"حافظ على نضافة المحطة",new Vector3(ex-0.45f,2.4f,-7f),90f,0.42f,3f);
   // ticket machines inside (north wall) + queue rails
   for(int i=0;i<3;i++){ float mx=hx-6.5f+i*3f;
    Box("MetroMachineIn",new Vector3(mx,1.15f,-12.6f),new Vector3(1.5f,2.3f,0.9f),MetroNavy,parent,true);
    Box("MetroMachineInScreen",new Vector3(mx,1.65f,-12.12f),new Vector3(1.1f,0.85f,0.06f),LitGlass,parent,false);
    Box("MetroMachineInSlot",new Vector3(mx,0.9f,-12.12f),new Vector3(0.8f,0.16f,0.06f),MetroYellow,parent,false);
    Box("MetroMachineInStripe",new Vector3(mx,2.18f,-12.12f),new Vector3(1.5f,0.24f,0.06f),MetroRed,parent,false); }
   SignText(parent,"تذكرة ١٠ ج.م",new Vector3(hx-3.5f,2.75f,-12.1f),180f,0.5f,7f);
   for(int i=0;i<4;i++) Cyl("MetroQueuePost",new Vector3(hx-7.5f+i*2.7f,0.55f,-10.6f),
       0.14f,0.55f,MetroSteel,parent);
   Beam("MetroQueueRail",new Vector3(hx-7.5f,1.05f,-10.6f),new Vector3(hx+0.6f,1.05f,-10.6f),
       0.07f,MetroRed,parent);
   // fare gates: 5 units, 4 lanes, barrier panel per lane (MetroRide
   // slides them open after a ticket is bought)
   float gx=hx+2.5f;
   for(int i=0;i<5;i++){ float gz=-10f+i*5f;
    Box("MetroGateUnit",new Vector3(gx,0.62f,gz),new Vector3(2.2f,1.24f,0.65f),MetroSteel,parent,true);
    Box("MetroGateTop",new Vector3(gx,1.3f,gz),new Vector3(2.2f,0.12f,0.7f),MetroNavy,parent,false);
    Sph("MetroGateLamp",new Vector3(gx-0.8f,1.45f,gz),Vector3.one*0.26f,MetroRed,parent); }
   for(int i=0;i<4;i++){ float gz=-7.5f+i*5f;
    var bar=Box("MetroGateBarrier",new Vector3(gx,0.72f,gz),new Vector3(0.14f,1.15f,4.3f),
        new Color(.85f,.30f,.16f),parent,true);
    bar.name="MetroGateBarrier"; }
   Box("MetroGateSignBoard",new Vector3(gx,3.35f,0f),new Vector3(0.14f,0.85f,9f),MetroNavy,parent,false);
   foreach(float pz2 in new[]{-4.2f,4.2f}) Cyl("MetroGateSignPost",new Vector3(gx,1.7f,pz2),0.12f,1.7f,MetroSteel,parent);
   SignText(parent,"بوابات التذاكر",new Vector3(gx-0.14f,3.35f,0f),90f,0.55f,8.5f);
   SignText(parent,"بوابات التذاكر",new Vector3(gx+0.14f,3.35f,0f),-90f,0.55f,8.5f);
   // benches + vending + help desk inside
   foreach(float bz in new[]{-8f,8f}){
    Box("MetroHallBench",new Vector3(hx-6.8f,0.62f,bz),new Vector3(0.75f,0.14f,3.6f),Wood,parent,true);
    Box("MetroHallBenchBack",new Vector3(hx-7.2f,1.1f,bz),new Vector3(0.12f,0.8f,3.6f),WoodD,parent,false); }
   Box("MetroVending",new Vector3(hx+6.8f,1.15f,-12.5f),new Vector3(1.7f,2.3f,1f),MetroRed,parent,true);
   Box("MetroVendingGlass",new Vector3(hx+6.8f,1.4f,-11.96f),new Vector3(1.3f,1.5f,0.06f),LitGlass,parent,false);
   Box("MetroHelpDesk",new Vector3(hx+6.5f,0.62f,10.5f),new Vector3(3.4f,1.24f,1.2f),MetroNavy,parent,true);
   SignText(parent,"استعلامات",new Vector3(hx+6.5f,1.7f,9.85f),0f,0.5f,3.2f);
   // warm interior lights (2 point lights per hall)
   foreach(float lz in new[]{-7f,7f}){
    var lg=new GameObject("MetroHallLightPt"); lg.transform.SetParent(parent,false);
    lg.transform.localPosition=new Vector3(hx,5.2f,lz);
    var li=lg.AddComponent<Light>(); li.type=LightType.Point; li.range=22f;
    li.intensity=1.6f; li.color=new Color(1f,.9f,.76f); li.shadows=LightShadows.None; }
   Phase251Metro+=120;
  }

  void MetroKiosk(Transform parent,Vector3 c,int flip,string name,Color acc,System.Random rng){
   float dir=flip==0?1f:-1f; // front faces plaza centre (+z north row)
   Box("MetroKiosk",c+new Vector3(0f,1.65f,0f),new Vector3(7.5f,3.3f,3.6f),
       Color.Lerp(acc,MetroCream,0.55f),parent,false);
   Hit(parent,c+new Vector3(0f,1.65f,0f),new Vector3(7.5f,3.3f,3.6f));
   Box("MetroKioskRoof",c+new Vector3(0f,3.45f,0f),new Vector3(8.1f,0.3f,4.2f),acc,parent,false);
   Box("MetroKioskOpen",c+new Vector3(-0.6f,1.85f,dir*1.84f),new Vector3(5.2f,2.1f,0.12f),LitGlass,parent,false);
   for(int sh=0;sh<2;sh++){ Box("MetroKioskShelf",c+new Vector3(-0.6f,1.45f+sh*0.8f,dir*1.95f),
       new Vector3(4.8f,0.08f,0.3f),Wood,parent,false);
    for(int g=0;g<7;g++) Box("MetroKioskGoods",c+new Vector3(-2.7f+g*0.7f,1.72f+sh*0.8f,dir*1.97f),
       new Vector3(0.46f,0.46f,0.22f),Goods[(g+sh*3)%Goods.Length],parent,false); }
   Box("MetroKioskCounter",c+new Vector3(-0.6f,0.95f,dir*2.15f),new Vector3(5.6f,0.14f,0.7f),Wood,parent,false);
   Box("MetroKioskDoor",c+new Vector3(2.9f,1.45f,dir*1.84f),new Vector3(1.1f,2.9f,0.12f),WoodD,parent,false);
   // striped awning on poles
   for(int s=0;s<6;s++){ var aw=Box("MetroKioskAwning",
       c+new Vector3(-3.1f+s*1.25f,3.15f,dir*2.55f),new Vector3(1.25f,0.08f,1.9f),
       s%2==0?acc:MetroCream,parent,false);
    aw.transform.localRotation=Quaternion.Euler(dir*16f,0f,0f); }
   foreach(float px in new[]{-3.4f,3.4f})
    Cyl("MetroKioskPole",c+new Vector3(px,1.5f,dir*3.25f),0.11f,1.5f,MetroSteel,parent);
   Box("MetroKioskSign",c+new Vector3(0f,4.05f,dir*1.2f),new Vector3(7.6f,1.0f,0.16f),acc,parent,false);
   SignText(parent,name,c+new Vector3(0f,4.05f,dir*1.32f),dir>0?180f:0f,0.62f,7f);
   Box("MetroKioskSignBack",c+new Vector3(0f,4.05f,-dir*1.2f),new Vector3(7.6f,1.0f,0.16f),acc,parent,false);
   SignText(parent,name,c+new Vector3(0f,4.05f,-dir*1.32f),dir>0?0f:180f,0.62f,7f);
   Box("MetroKioskBackWin",c+new Vector3(-1.2f,2.1f,-dir*1.94f),new Vector3(3.4f,1.5f,0.12f),MetroGlass,parent,false);
   Box("MetroKioskBackPoster",c+new Vector3(2.2f,1.9f,-dir*1.94f),new Vector3(1.7f,2.0f,0.12f),MetroYellow,parent,false);
   Box("MetroKioskBackWin2",c+new Vector3(-3.1f,2.1f,-dir*1.94f),new Vector3(1.1f,1.5f,0.12f),LitGlass,parent,false);
   Box("MetroKioskBackStripe",c+new Vector3(0f,0.65f,-dir*1.84f),new Vector3(7.5f,0.5f,0.12f),acc,parent,false);
   Phase250Metro+=37;
  }

  // ---- viaduct + platform + train (world space, x=78 avenue) ----
  void MetroViaduct(){
   for(int seg=0;seg<8;seg++){
    float cz=-273f+seg*78f;
    var chunk=new GameObject("MetroViaduct_"+seg);
    chunk.transform.SetParent(transform,false);
    chunk.transform.position=new Vector3(78f,0f,cz);
    chunks.Add(chunk.transform); BeginBatch(chunk.transform);
    Transform p=chunk.transform;
    // deck + parapets + track bed + rails + sleepers
    Box("MetroDeck",new Vector3(0f,7.55f,0f),new Vector3(8.6f,0.9f,78f),MetroConcrete,p,false);
    Box("MetroDeckEdge",new Vector3(-4.35f,7.15f,0f),new Vector3(0.35f,0.5f,78f),MetroRed,p,false);
    Box("MetroDeckEdge",new Vector3(4.35f,7.15f,0f),new Vector3(0.35f,0.5f,78f),MetroRed,p,false);
    foreach(float sx in new[]{-4.05f,4.05f}){
     Box("MetroParapet",new Vector3(sx,8.55f,0f),new Vector3(0.35f,1.15f,78f),MetroConcreteD,p,false);
     Box("MetroParapetCap",new Vector3(sx,9.18f,0f),new Vector3(0.5f,0.14f,78f),MetroSteel,p,false); }
    Box("MetroTrackBed",new Vector3(0f,8.06f,0f),new Vector3(4.4f,0.14f,78f),
        new Color(.30f,.28f,.26f),p,false);
    foreach(float rx in new[]{-0.75f,0.75f})
     Box("MetroRail",new Vector3(rx,8.24f,0f),new Vector3(0.14f,0.20f,78f),
         new Color(.62f,.64f,.66f),p,false);
    for(int i=0;i<26;i++) Box("MetroSleeper",new Vector3(0f,8.14f,-37.5f+i*3f),
        new Vector3(2.6f,0.10f,0.55f),WoodD,p,false);
    // catenary-free third rail + cable trough (Cairo metro flavour)
    Box("MetroThirdRail",new Vector3(1.85f,8.30f,0f),new Vector3(0.16f,0.16f,78f),MetroYellow,p,false);
    Box("MetroCableTrough",new Vector3(-3.2f,8.15f,0f),new Vector3(0.7f,0.3f,78f),MetroSteel,p,false);
    for(int i=0;i<12;i++) Box("MetroDeckRib",new Vector3(0f,6.95f,-35.75f+i*6.5f),
        new Vector3(8.6f,0.35f,0.55f),MetroConcreteD,p,false); // underside structure
    // pillars in the median, clear of junction boxes (z multiple of 78)
    foreach(float pz in new[]{-26f,0f,26f}){
     float wz=cz+pz; if(Mathf.Abs(Mathf.Repeat(wz+39f,78f)-39f)<12f) continue;
     Cyl("MetroPillar",new Vector3(0f,3.55f,pz),1.7f,3.55f,MetroConcrete,p);
     Box("MetroPillarBase",new Vector3(0f,0.45f,pz),new Vector3(2.6f,0.9f,2.6f),MetroConcreteD,p,false);
     Cyl("MetroPillarBand",new Vector3(0f,2.2f,pz),1.86f,0.28f,MetroRed,p);
     Box("MetroCrosshead",new Vector3(0f,6.85f,pz),new Vector3(7.6f,0.8f,1.9f),MetroConcreteD,p,false);
     Hit(p,new Vector3(0f,3.55f,pz),new Vector3(1.8f,7.1f,1.8f),"MetroPillarHit");
     Phase250Metro+=6; }
    if(seg==3) MetroPlatform(p,"الحارة"); if(seg==7) MetroPlatform(p,"الكورنيش"); // p251 two stations
    EndBatch();
   }
   MetroTrain();
  }

  void MetroPlatform(Transform p,string station){
   // side platforms both sides of the single track, canopy, signs
   foreach(float sx in new[]{-1f,1f}){
    Box("MetroPlatform",new Vector3(sx*3.05f,8.35f,0f),new Vector3(2.5f,0.7f,84f),
        MetroConcrete,p,true); // p251 walkable platform
    Hit(p,new Vector3(sx*1.78f,9.3f,0f),new Vector3(0.25f,1.3f,84f),"MetroPlatformEdgeHit");
    Hit(p,new Vector3(sx*4.28f,9.3f,0f),new Vector3(0.25f,1.3f,84f),"MetroPlatformBackHit");
    Box("MetroTactile",new Vector3(sx*2.05f,8.73f,0f),new Vector3(0.45f,0.05f,84f),MetroYellow,p,false);
    Box("MetroPlatformEdge",new Vector3(sx*1.82f,8.72f,0f),new Vector3(0.14f,0.06f,84f),MetroCream,p,false);
    // canopy on slim columns
    var roof=Box("MetroCanopy",new Vector3(sx*3.05f,12.35f,0f),new Vector3(3.6f,0.28f,84f),
        MetroRed,p,false);
    Box("MetroCanopyTrim",new Vector3(sx*1.35f,12.05f,0f),new Vector3(0.22f,0.5f,84f),MetroCream,p,false);
    for(int i=0;i<8;i++){ float cz=-36.75f+i*10.5f;
     Cyl("MetroCanopyCol",new Vector3(sx*4.05f,10.5f,cz),0.30f,1.85f,MetroSteel,p);
     Sph("MetroPlatformLamp",new Vector3(sx*3.05f,11.95f,cz+5f),Vector3.one*0.42f,LitGlass,p); }
    for(int i=0;i<5;i++){ float bz=-32f+i*16f;
     Box("MetroPlatBench",new Vector3(sx*3.6f,9.15f,bz),new Vector3(0.65f,0.13f,3.4f),Wood,p,false);
     Box("MetroPlatBenchBack",new Vector3(sx*3.95f,9.6f,bz),new Vector3(0.12f,0.75f,3.4f),WoodD,p,false); }
    // hanging station signs, readable from platform and street
    for(int i=0;i<3;i++){ float sz=-28f+i*28f;
     Box("MetroPlatSign",new Vector3(sx*3.05f,11.15f,sz),new Vector3(0.16f,1.05f,9.5f),MetroNavy,p,false);
     SignText(p,"محطة "+station,new Vector3(sx*3.05f-0.12f,11.15f,sz),90f,0.68f,9f);
     SignText(p,"محطة "+station,new Vector3(sx*3.05f+0.12f,11.15f,sz),-90f,0.68f,9f); }
    // destination boards + posters on the parapet
    for(int i=0;i<4;i++){ float pz=-30f+i*20f;
     Box("MetroPoster",new Vector3(sx*4.22f,9.85f,pz),new Vector3(0.10f,1.7f,2.6f),
         i%2==0?MetroYellow:MetroCream,p,false);
     Box("MetroPosterBar",new Vector3(sx*4.29f,10.45f,pz),new Vector3(0.06f,0.4f,2.6f),MetroRed,p,false); }
    Phase250Metro+=60;
   }
   SignText(p,station=="الحارة"?"اتجاه الكورنيش":"اتجاه الحارة",new Vector3(3.05f,10.35f,18f),-90f,0.5f,8f);
   SignText(p,"خليك ورا الخط الأصفر",new Vector3(-3.05f,10.35f,-18f),90f,0.5f,8f);
   Phase251Metro+=8;
  }


  static Material metroGlassClear;
  // p251: the car you actually ride in — hollow cabin, window openings
  // with clear glass, bench seats, poles, straps, ads, route map and
  // sliding east doors (panels named for MetroRide to animate).
  void MetroRideCar(Transform t){
   if(!metroGlassClear){ metroGlassClear=new Material(Shader.Find("Standard"));
    metroGlassClear.color=new Color(.55f,.75f,.85f,.14f);
    metroGlassClear.SetFloat("_Mode",3f); metroGlassClear.SetFloat("_Surface",1f);
    metroGlassClear.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
    metroGlassClear.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
    metroGlassClear.SetFloat("_ZWrite",0f); metroGlassClear.renderQueue=3000;
    metroGlassClear.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
    metroGlassClear.EnableKeyword("_ALPHABLEND_ON");
    metroGlassClear.SetOverrideTag("RenderType","Transparent"); }
   Color seat=new Color(.16f,.34f,.62f), seatD=new Color(.08f,.20f,.42f);
   // shell: floor, skirt, stripe, roof, AC (same silhouette as sisters)
   Box("MetroCarFloor",new Vector3(0f,0.52f,0f),new Vector3(3.1f,0.24f,18.4f),MetroSteel,t,false);
   foreach(float sx2 in new[]{-1.58f,1.58f}) Box("MetroCarStripe",new Vector3(sx2,1.0f,0f),new Vector3(0.08f,0.72f,18.45f),MetroRed,t,false); // side bands only, cabin stays open
   Box("MetroCarSkirt",new Vector3(0f,0.35f,0f),new Vector3(2.9f,0.7f,18.2f),MetroSteel,t,false);
   Box("MetroCarRoof",new Vector3(0f,3.62f,0f),new Vector3(2.8f,0.35f,18.0f),MetroConcreteD,t,false);
   Box("MetroCarAC",new Vector3(0f,3.95f,0f),new Vector3(1.9f,0.35f,7f),MetroSteel,t,false);
   Box("MetroCarCeil",new Vector3(0f,3.42f,0f),new Vector3(3.0f,0.12f,18.2f),MetroCream,t,false);
   foreach(float lz in new[]{-6f,0f,6f})
    Box("MetroCarLightStrip",new Vector3(0f,3.34f,lz),new Vector3(0.7f,0.07f,4.6f),LitGlass,t,false);
   foreach(float bz in new[]{-6.5f,6.5f})
    Box("MetroBogie",new Vector3(0f,0.12f,bz),new Vector3(2.4f,0.5f,3.4f),
        new Color(.14f,.14f,.15f),t,false);
   // end walls with gangway doors
   foreach(float ez in new[]{-9.1f,9.1f}){
    Box("MetroCarEnd",new Vector3(0f,2.0f,ez),new Vector3(3.1f,2.9f,0.18f),MetroCream,t,false);
    Box("MetroGangway",new Vector3(0f,1.75f,ez),new Vector3(1.15f,2.3f,0.24f),MetroNavy,t,false);
    Box("MetroGangwayGlass",new Vector3(0f,2.25f,ez),new Vector3(0.7f,0.8f,0.28f),MetroGlass,t,false); }
   foreach(float sx in new[]{-1.52f,1.52f}){
    // lower + upper wall bands, pillars between window openings
    Box("MetroCarLower",new Vector3(sx,1.05f,0f),new Vector3(0.14f,1.15f,18.4f),MetroCream,t,false);
    Box("MetroCarUpper",new Vector3(sx,3.18f,0f),new Vector3(0.14f,0.62f,18.4f),MetroCream,t,false);
    for(int i=0;i<9;i++) Box("MetroCarPillar",new Vector3(sx,2.25f,-8.6f+i*2.15f),
        new Vector3(0.16f,1.3f,0.34f),MetroCream,t,false);
    // clear glass panes in the openings (city stays visible)
    for(int i=0;i<8;i++){ float gz=-7.52f+i*2.15f;
     if(sx>0&&(Mathf.Abs(gz+4.6f)<1.2f||Mathf.Abs(gz-4.6f)<1.2f)) continue; // door bays
     Box("MetroCarPane",new Vector3(sx,2.25f,gz),new Vector3(0.05f,1.24f,1.78f),
         MetroGlass,t,false,metroGlassClear); }
    // bench seats along both walls + backs + seat dividers
    for(int i=0;i<6;i++){ float sz=-7.5f+i*3f;
     if(sx>0&&Mathf.Abs(sz)<4.6f) continue; // keep east door bays clear
     Box("MetroSeat",new Vector3(sx*0.82f,1.02f,sz),new Vector3(0.85f,0.16f,2.7f),seat,t,false);
     Box("MetroSeatBack",new Vector3(sx*1.28f,1.5f,sz),new Vector3(0.16f,0.85f,2.7f),seatD,t,false);
     Box("MetroSeatBase",new Vector3(sx*0.9f,0.72f,sz),new Vector3(0.7f,0.45f,2.6f),MetroSteel,t,false); }
    // ad posters + route map above the windows
    for(int i=0;i<3;i++){ float az=-6f+i*6f;
     Box("MetroAd",new Vector3(sx*0.94f,3.18f,az),new Vector3(0.06f,0.52f,2.6f),
         i%2==0?MetroYellow:MetroCream,t,false);
     Box("MetroAdBar",new Vector3(sx*0.90f,3.34f,az),new Vector3(0.05f,0.18f,2.6f),MetroRed,t,false); }
   }
   SignText(t,"الحارة ← الكورنيش",new Vector3(-1.38f,3.18f,0f),90f,0.34f,5f);
   SignText(t,"المحطة الجاية",new Vector3(1.38f,3.18f,0f),-90f,0.34f,5f);
   // sliding doors: east pair animated, west pair fixed shut
   foreach(float dz in new[]{-4.6f,4.6f}){
    foreach(float side in new[]{-1f,1f}){
     var dp=Box("MetroDoorPanel",new Vector3(1.54f,1.78f,dz+side*0.44f),
         new Vector3(0.1f,2.35f,0.86f),MetroNavy,t,false);
     dp.name="MetroDoorPanel";
     Box("MetroDoorPanelGlass",new Vector3(1.60f,2.3f,dz+side*0.44f),
         new Vector3(0.05f,0.95f,0.6f),MetroGlass,t,false,metroGlassClear); }
    foreach(float side in new[]{-1f,1f})
     Box("MetroDoorPanelW",new Vector3(-1.54f,1.78f,dz+side*0.44f),
         new Vector3(0.1f,2.35f,0.86f),MetroNavy,t,false); }
   // vertical poles + ceiling rail + hanging straps
   Beam("MetroCeilRail",new Vector3(0f,3.28f,-8.6f),new Vector3(0f,3.28f,8.6f),0.07f,MetroSteel,t);
   for(int i=0;i<5;i++){ float pz=-7.2f+i*3.6f;
    Cyl("MetroPole",new Vector3(0f,1.95f,pz),0.09f,1.35f,MetroSteel,t); }
   for(int i=0;i<10;i++){ float pz=-8f+i*1.78f;
    Beam("MetroStrap",new Vector3(0f,3.28f,pz),new Vector3(0f,2.92f,pz),0.045f,MetroNavy,t);
    var ring=Cyl("MetroStrapRing",new Vector3(0f,2.82f,pz),0.17f,0.04f,MetroRed,t);
    ring.transform.localRotation=Quaternion.Euler(90f,0f,0f); }
   // floor guide stripe + priority seat sign
   Box("MetroCarFloorStripe",new Vector3(0f,0.66f,0f),new Vector3(0.5f,0.03f,17.6f),MetroYellow,t,false);
   SignText(t,"أولوية لكبار السن",new Vector3(-1.38f,2.0f,-7.5f),90f,0.3f,2.4f);
   var lg=new GameObject("MetroCarLightPt"); lg.transform.SetParent(t,false);
   lg.transform.localPosition=new Vector3(0f,3.1f,0f);
   var li=lg.AddComponent<Light>(); li.type=LightType.Point; li.range=13f;
   li.intensity=1.35f; li.color=new Color(1f,.93f,.82f); li.shadows=LightShadows.None;
   Phase251Metro+=110;
  }

  void MetroTrain(){
   var root=new GameObject("MetroTrain"); root.transform.SetParent(transform,false);
   var rig=root.AddComponent<MetroRig>();
   for(int car=0;car<4;car++){
    var c=new GameObject("MetroCar"+car); c.transform.SetParent(root.transform,false);
    c.transform.localPosition=new Vector3(0f,0f,(car-1.5f)*19.2f);
    Transform t=c.transform;
    if(car==1){ MetroRideCar(t); Phase250Metro+=24; continue; } // p251 ride cabin
    Box("MetroCarBody",new Vector3(0f,1.95f,0f),new Vector3(3.1f,3.1f,18.4f),MetroCream,t,false);
    Box("MetroCarStripe",new Vector3(0f,1.15f,0f),new Vector3(3.18f,0.85f,18.45f),MetroRed,t,false);
    Box("MetroCarSkirt",new Vector3(0f,0.35f,0f),new Vector3(2.9f,0.7f,18.2f),MetroSteel,t,false);
    Box("MetroCarRoof",new Vector3(0f,3.62f,0f),new Vector3(2.8f,0.35f,18.0f),MetroConcreteD,t,false);
    Box("MetroCarAC",new Vector3(0f,3.95f,0f),new Vector3(1.9f,0.35f,7f),MetroSteel,t,false);
    foreach(float sx in new[]{-1.57f,1.57f}){
     Box("MetroCarWindows",new Vector3(sx,2.65f,0f),new Vector3(0.06f,1.05f,17.4f),MetroGlass,t,false);
     for(int d=0;d<4;d++) Box("MetroCarDoor",new Vector3(sx,1.75f,-6.9f+d*4.6f),
         new Vector3(0.08f,2.5f,1.7f),MetroNavy,t,false); }
    foreach(float bz in new[]{-6.5f,6.5f})
     Box("MetroBogie",new Vector3(0f,0.12f,bz),new Vector3(2.4f,0.5f,3.4f),
         new Color(.14f,.14f,.15f),t,false);
    if(car==0||car==3){ float fz=car==0?-9.25f:9.25f;
     Box("MetroCabGlass",new Vector3(0f,2.7f,fz),new Vector3(2.5f,1.15f,0.10f),MetroGlass,t,false);
     foreach(float hx in new[]{-1.05f,1.05f})
      Sph("MetroHeadlight",new Vector3(hx,1.35f,fz),Vector3.one*0.42f,LitGlass,t);
     Box("MetroDestSign",new Vector3(0f,3.45f,fz),new Vector3(2.2f,0.5f,0.10f),MetroNavy,t,false); }
    Phase250Metro+=24;
   }
   rig.train=root.transform;
  }
 }

 // Train cycle (44s): approach from south, brake into محطة الحارة,
 // dwell 7s, depart north, loop. Smoothstep legs = real accel/brake.
 public class MetroRig : MonoBehaviour {
  public Transform train;
  public static float TrainZ{get;private set;}
  public static bool Dwelling{get;private set;}
  // p251: MetroRide takes control for a real passenger trip
  public static bool Controlled; public static float ControlledZ;
  public static bool DoorsOpen;
  const float StationZ=-39f, Span=340f, Cycle=44f;
  void Update(){
   if(!train) return;
   if(Controlled){ TrainZ=ControlledZ; Dwelling=DoorsOpen;
     train.localPosition=new Vector3(78f,8.35f,ControlledZ); return; }
   float t=Mathf.Repeat(Time.time,Cycle);
   float z; Dwelling=false;
   if(t<14f){ float u=t/14f; z=Mathf.Lerp(StationZ-Span,StationZ,u*u*(3f-2f*u)); }
   else if(t<21f){ z=StationZ; Dwelling=true; }
   else if(t<35f){ float u=(t-21f)/14f; z=Mathf.Lerp(StationZ,StationZ+Span,u*u*(3f-2f*u)); }
   else z=StationZ+Span+((t-35f)/9f)*Span*2f-Span*0f; // offstage return leg
   if(t>=35f) z=Mathf.Lerp(StationZ+Span,StationZ-Span,(t-35f)/9f);
   TrainZ=z;
   train.localPosition=new Vector3(78f,8.35f,z);
  }
 }
}
