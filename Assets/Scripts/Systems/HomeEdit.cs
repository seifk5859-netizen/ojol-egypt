using System.Collections.Generic; using System.Globalization;
using UnityEngine; using UnityEngine.UI; using UnityEngine.InputSystem;
using OjolEgypt.Core; using OjolEgypt.Economy; using OjolEgypt.Player; using OjolEgypt.UI;
namespace OjolEgypt.Systems {
 // Phase 231 HUGE LEAP 37: home edit mode. Buy furniture pieces, place /
 // move / rotate / remove them in the walk-in home (x=900), preview a
 // piece or a wall/floor paint before paying, collision-checked placement
 // (room bounds, door swing zone, fixed furniture, other pieces), layout
 // + ownership + paint saved in PlayerData (homeLayout "id:x:z:rot;...").
 // Starter set (plant/rug/lamp) is owned and pre-placed for old saves.
 // Edit camera looks into the room over a bottom control panel; the
 // player is teleported home on open and control returns on close.
 public class HomeEdit : MonoBehaviour {
  public static HomeEdit I { get; private set; }
  public bool PanelActive=>panel!=null&&panel.activeSelf;
  public bool PreviewActive=>ghost!=null||paintPreview;
  public int PlacedCount=>placed.Count;
  public int OwnedCount{get{int n=0;for(int i=0;i<8;i++)if(Owns(i))n++;return n;}}
  public int Selected=>selected;
  public string SelectedName=>selected>=0?Names[selected]:"";
  public string LayoutString=>SaveSystem.Data.homeLayout??"";
  public static readonly Vector3 HomeAt=new Vector3(900f,0,0);
  public static readonly string[] Names={"كرسي هزاز","زرعة كبيرة","أباجورة أرضية",
   "مكتبة كتب","سجادة ملونة","ترابيزة قهوة","حوض سمك","مكتب شغل"};
  public static readonly int[] Prices={450,180,320,900,260,380,750,650};
  static readonly Vector2[] Foot={new Vector2(0.95f,1.05f),new Vector2(0.8f,0.8f),
   new Vector2(0.55f,0.55f),new Vector2(1.7f,0.5f),new Vector2(2.6f,1.8f),
   new Vector2(1.5f,0.85f),new Vector2(1.5f,0.65f),new Vector2(1.8f,0.9f)};
  static readonly Color[] PieceCol={new Color(.62f,.34f,.20f),new Color(.25f,.55f,.28f),
   new Color(.95f,.72f,.30f),new Color(.42f,.28f,.17f),new Color(.68f,.22f,.30f),
   new Color(.50f,.36f,.22f),new Color(.25f,.60f,.75f),new Color(.36f,.30f,.42f)};
  public static readonly string[] WallNames={"كريمي","أخضر نعناعي","أزرق سماوي","وردي هادي","رملي دهبي"};
  public static readonly string[] FloorNames={"خشب دافي","بلاط تركوازي","رمادي حجري","طيني","أخضر زيتوني"};
  public static readonly int[] PaintPrices={0,150,150,180,220};
  static readonly Color[] WallCols={new Color(.94f,.87f,.74f),new Color(.62f,.82f,.68f),
   new Color(.58f,.76f,.92f),new Color(.94f,.72f,.76f),new Color(.90f,.76f,.50f)};
  static readonly Color[] FloorCols={new Color(.48f,.33f,.21f),new Color(.22f,.62f,.66f),
   new Color(.55f,.56f,.58f),new Color(.70f,.40f,.28f),new Color(.45f,.55f,.32f)};
  // fixed room furniture the edit pieces may not overlap (centre, size)
  static readonly Vector4[] Fixed={ // x,z,w,d
   new Vector4(-3.8f,3.4f,2.3f,3.5f),   // bed
   new Vector4(3.6f,3.2f,3.9f,1.3f),    // sofa
   new Vector4(-5.2f,-1f,1.3f,3.1f),    // wardrobe
   new Vector4(5.2f,-1.5f,1.3f,3.5f),   // kitchen counter
   new Vector4(5.15f,1.6f,1.35f,1.2f),  // fridge
   new Vector4(0.5f,-2.5f,1.9f,1.3f),   // dining table
   new Vector4(-4.6f,-3.6f,2.3f,1.2f),  // desk
   new Vector4(3.6f,-4.55f,2.9f,0.7f),  // TV stand
   new Vector4(-1.9f,2.9f,1.5f,1.2f),   // armchair
   new Vector4(1.7f,0.9f,2.0f,1.05f),   // coffee table
   new Vector4(-3.4f,-4.55f,2.0f,0.7f), // shoe rack
   new Vector4(-2.15f,4.45f,0.95f,0.9f) // bedside
  };
  public class Placed{ public int id; public Vector2 pos; public int rot; public GameObject go; }
  readonly List<Placed> placed=new List<Placed>();
  GameObject panel, content, worldRoot, ghost, ring, wallTint, floorTint;
  Text statusText, moneyText;
  PlayerController player;
  readonly System.Collections.Generic.List<GameObject> hiddenUi=new System.Collections.Generic.List<GameObject>();
  int selected=-1; Vector2 ghostPos; int ghostRot;
  bool paintPreview, previewIsWall; int previewPaint;
  static readonly Dictionary<string,Material> Mats=new Dictionary<string,Material>();
  static Material Mat(Color c,bool ghostM=false){
   string key=c.ToString()+(ghostM?"g":"");
   if(!Mats.TryGetValue(key,out var m)){
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));
    m.color=ghostM?new Color(c.r,c.g,c.b,.55f):c;
    if(ghostM){ m.SetFloat("_Mode",3f);
     m.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
     m.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
     m.SetInt("_ZWrite",0); m.DisableKeyword("_ALPHATEST_ON");
     m.EnableKeyword("_ALPHABLEND_ON"); m.renderQueue=3000; }
    if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",0.18f);
    if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",0.18f);
    Mats[key]=m; } return m; }
  void Awake(){ I=this; }
  void OnDestroy(){ if(I==this)I=null; }
  public static bool Owns(int id)=>(SaveSystem.Data.homeOwned&(1<<id))!=0;

  public void Build(Transform root,PlayerController pc){
   if(panel!=null) return; player=pc;
   worldRoot=new GameObject("HomeEditWorld"); worldRoot.transform.position=HomeAt;
   BuildTints(); LoadLayout(); ApplyPaintVisual();
   panel=new GameObject("HomeEditPanel"); panel.transform.SetParent(root,false);
   var rt=panel.AddComponent<RectTransform>(); rt.anchorMin=rt.anchorMax=new Vector2(.5f,0f);
   rt.pivot=new Vector2(.5f,0f); rt.sizeDelta=new Vector2(1180,402); // p245 panel no longer eats room / clips floor row
   rt.anchoredPosition=new Vector2(0,8);
   var img=panel.AddComponent<Image>(); img.sprite=Bootstrap.Art("home-edit-banner");
   img.type=Image.Type.Simple; img.color=new Color(.30f,.32f,.46f,.97f);
   img.preserveAspect=false;
   Bootstrap.PanelOutline(panel); Bootstrap.AccentStrip(panel.transform,7f);
   var title=Txt(panel.transform,"رتّب بيتك يا كابتن",36,new Vector2(-360,-36),
     new Color(1f,.8f,.2f),new Vector2(520,50),true);
   moneyText=Txt(panel.transform,"",22,new Vector2(90,-36),
     Bootstrap.BrandCream,new Vector2(420,40),true);
   var close=Bootstrap.Btn(panel.transform,"خلاص، احفظ واقفل ✓",new Vector2(.5f,1f),
     new Vector2(452,-36),new Vector2(250,52),new Color(.15f,.65f,.3f));
   close.gameObject.name="HomeClose";
   close.onClick.AddListener(()=>{ Click(); Close(); });
   content=new GameObject("HomeEditContent"); content.transform.SetParent(panel.transform,false);
   var crt=content.AddComponent<RectTransform>(); crt.anchorMin=crt.anchorMax=new Vector2(.5f,1f);
   crt.pivot=new Vector2(.5f,1f); crt.anchoredPosition=Vector2.zero;
   crt.sizeDelta=new Vector2(1180,402);
   panel.SetActive(false);
  }
  static Text Txt(Transform parent,string s,int size,Vector2 pos,Color col,
      Vector2? sz=null,bool display=false){
   var t=Bootstrap.Txt(parent,s,size,new Vector2(.5f,1f),pos,col);
   if(display)t.font=Bootstrap.DisplayFont;
   t.rectTransform.sizeDelta=sz??new Vector2(700,40); t.raycastTarget=false; return t; }
  static void Click(){ if(AudioManager.I)AudioManager.I.Click(); }

  // ---- layout load/save -------------------------------------------------
  void LoadLayout(){
   var d=SaveSystem.Data;
   if(d.homeOwned==0){ // starter set for old saves
    d.homeOwned=(1<<1)|(1<<2)|(1<<4);
    d.homeLayout="1:-5.00:1.10:0;2:-0.80:4.20:0;4:0.00:-0.60:0";
    SaveSystem.Save(); }
   foreach(var p in placed) if(p.go)Destroy(p.go);
   placed.Clear();
   foreach(string part in (d.homeLayout??"").Split(';')){
    var f=part.Split(':'); if(f.Length!=4) continue;
    if(!int.TryParse(f[0],out int id)||id<0||id>7||!Owns(id)) continue;
    if(!float.TryParse(f[1],NumberStyles.Float,CultureInfo.InvariantCulture,out float x)) continue;
    if(!float.TryParse(f[2],NumberStyles.Float,CultureInfo.InvariantCulture,out float z)) continue;
    if(!int.TryParse(f[3],out int rot)) continue;
    rot=((rot%4)+4)%4;
    if(placed.Exists(q=>q.id==id)) continue;
    var pl=new Placed{id=id,pos=new Vector2(x,z),rot=rot};
    if(!IsValid(id,pl.pos,rot,null)) continue; // corrupt/hand-edited layout
    pl.go=BuildPiece(id,pl.pos,rot,false); placed.Add(pl);
   }
  }
  void SaveLayout(){
   var parts=new List<string>();
   foreach(var p in placed) parts.Add(string.Format(CultureInfo.InvariantCulture,
     "{0}:{1:F2}:{2:F2}:{3}",p.id,p.pos.x,p.pos.y,p.rot));
   SaveSystem.Data.homeLayout=string.Join(";",parts);
   SaveSystem.Save();
  }
  public void ReloadFromSave(){ LoadLayout(); ApplyPaintVisual(); ClearGhost();
   paintPreview=false; selected=-1; if(PanelActive)Refresh(); }

  // ---- collision / placement rules --------------------------------------
  static Vector2 SizeAt(int id,int rot)=>rot%2==0?Foot[id]:new Vector2(Foot[id].y,Foot[id].x);
  public bool IsValid(int id,Vector2 pos,int rot,Placed ignore){
   Vector2 s=SizeAt(id,rot);
   if(Mathf.Abs(pos.x)+s.x/2f>5.55f||Mathf.Abs(pos.y)+s.y/2f>4.55f) return false;
   // door swing / entry zone stays clear
   if(Overlap(pos,s,new Vector2(0,-4.1f),new Vector2(2.6f,1.6f))) return false;
   if(id!=4){ // rug may slide under furniture
    foreach(var fx in Fixed)
     if(Overlap(pos,s,new Vector2(fx.x,fx.y),new Vector2(fx.z,fx.w))) return false;
    foreach(var q in placed){ if(q==ignore||q.id==4) continue;
     if(Overlap(pos,s,q.pos,SizeAt(q.id,q.rot))) return false; }
   }
   return true; }
  static bool Overlap(Vector2 a,Vector2 sa,Vector2 b,Vector2 sb)=>
   Mathf.Abs(a.x-b.x)<(sa.x+sb.x)/2f-0.02f&&Mathf.Abs(a.y-b.y)<(sa.y+sb.y)/2f-0.02f;
  bool FindSpot(int id,out Vector2 pos,out int rot){
   for(rot=0;rot<4;rot++)
    for(float z=-3.6f;z<=3.61f;z+=0.4f)
     for(float x=-4.8f;x<=4.81f;x+=0.4f){
      pos=new Vector2(x,z);
      if(IsValid(id,pos,rot,null)) return true; }
   pos=Vector2.zero; rot=0; return false; }

  // ---- piece visuals ------------------------------------------------------
  GameObject Part(Transform parent,PrimitiveType type,Vector3 pos,Vector3 scale,Color c,bool ghostM){
   var g=GameObject.CreatePrimitive(type); g.transform.SetParent(parent,false);
   g.transform.localPosition=pos; g.transform.localScale=scale;
   Destroy(g.GetComponent<Collider>());
   g.GetComponent<Renderer>().sharedMaterial=Mat(c,ghostM);
   g.GetComponent<Renderer>().shadowCastingMode=
     UnityEngine.Rendering.ShadowCastingMode.Off; return g; }
  GameObject Box(Transform p,Vector3 pos,Vector3 s,Color c,bool g=false)=>
   Part(p,PrimitiveType.Cube,pos,s,c,g);
  GameObject Cyl(Transform p,Vector3 pos,float r,float h,Color c,bool g=false)=>
   Part(p,PrimitiveType.Cylinder,pos,new Vector3(r*2f,h,r*2f),c,g);
  GameObject Sph(Transform p,Vector3 pos,Vector3 s,Color c,bool g=false)=>
   Part(p,PrimitiveType.Sphere,pos,s,c,g);
  GameObject BuildPiece(int id,Vector2 pos,int rot,bool ghostM){
   var root=new GameObject("HomePiece_"+id); root.transform.SetParent(worldRoot.transform,false);
   root.transform.localPosition=new Vector3(pos.x,0,pos.y);
   root.transform.localRotation=Quaternion.Euler(0,rot*90f,0);
   var t=root.transform; Color main=PieceCol[id];
   var wood=new Color(.45f,.30f,.18f); var dark=new Color(.22f,.20f,.24f);
   switch(id){
    case 0: // rocking chair
     Box(t,new Vector3(0,.48f,0),new Vector3(.78f,.12f,.72f),main,ghostM);
     var back=Box(t,new Vector3(0,.95f,-.36f),new Vector3(.78f,.95f,.1f),main,ghostM);
     back.transform.localRotation=Quaternion.Euler(-10f,0,0);
     foreach(float sd in new[]{-1f,1f}){
      Box(t,new Vector3(sd*.42f,.68f,0),new Vector3(.09f,.08f,.7f),wood,ghostM);
      Box(t,new Vector3(sd*.4f,.24f,.28f),new Vector3(.08f,.48f,.08f),wood,ghostM);
      Box(t,new Vector3(sd*.4f,.24f,-.28f),new Vector3(.08f,.48f,.08f),wood,ghostM);
      var rock=Box(t,new Vector3(sd*.4f,.05f,0),new Vector3(.09f,.07f,1.05f),wood,ghostM);
      rock.transform.localRotation=Quaternion.Euler(4f,0,0); }
     Box(t,new Vector3(0,.58f,.05f),new Vector3(.62f,.1f,.55f),new Color(.9f,.65f,.25f),ghostM);
     break;
    case 1: // big plant
     Cyl(t,new Vector3(0,.3f,0),.34f,.6f,new Color(.65f,.35f,.22f),ghostM);
     Cyl(t,new Vector3(0,.62f,0),.38f,.1f,new Color(.75f,.45f,.28f),ghostM);
     Cyl(t,new Vector3(0,.95f,0),.045f,.7f,new Color(.35f,.25f,.16f),ghostM);
     Sph(t,new Vector3(0,1.55f,0),Vector3.one*1.05f,main,ghostM);
     Sph(t,new Vector3(-.36f,1.28f,.12f),Vector3.one*.68f,new Color(.3f,.64f,.34f),ghostM);
     Sph(t,new Vector3(.36f,1.34f,-.1f),Vector3.one*.72f,new Color(.18f,.46f,.24f),ghostM);
     break;
    case 2: // floor lamp
     Cyl(t,new Vector3(0,.05f,0),.27f,.1f,dark,ghostM);
     Cyl(t,new Vector3(0,.85f,0),.035f,1.6f,dark,ghostM);
     Cyl(t,new Vector3(0,1.78f,0),.34f,.42f,main,ghostM);
     Sph(t,new Vector3(0,1.62f,0),Vector3.one*.3f,new Color(1f,.88f,.6f),ghostM);
     break;
    case 3: // bookshelf
     Box(t,new Vector3(0,1.05f,-.2f),new Vector3(1.7f,2.1f,.08f),main,ghostM);
     foreach(float sd in new[]{-1f,1f})
      Box(t,new Vector3(sd*.82f,1.05f,0),new Vector3(.08f,2.1f,.48f),main,ghostM);
     var bookC=new[]{new Color(.8f,.25f,.2f),new Color(.2f,.45f,.8f),
       new Color(.3f,.65f,.3f),new Color(.9f,.7f,.25f),new Color(.55f,.3f,.7f)};
     for(int sh=0;sh<4;sh++){ float y=.18f+sh*.52f;
      Box(t,new Vector3(0,y,0),new Vector3(1.64f,.07f,.46f),wood,ghostM);
      for(int b=0;b<7;b++)
       Box(t,new Vector3(-.66f+b*.22f,y+.26f,.02f),new Vector3(.17f,.44f,.3f),
         bookC[(b+sh)%bookC.Length],ghostM); }
     Box(t,new Vector3(0,2.14f,0),new Vector3(1.74f,.09f,.52f),wood,ghostM);
     break;
    case 4: // rug
     Box(t,new Vector3(0,.035f,0),new Vector3(2.6f,.05f,1.8f),main,ghostM);
     Box(t,new Vector3(0,.065f,0),new Vector3(2.3f,.03f,1.5f),new Color(.92f,.78f,.52f),ghostM);
     var med=Box(t,new Vector3(0,.085f,0),new Vector3(.85f,.03f,.85f),
       new Color(.25f,.45f,.65f),ghostM);
     med.transform.localRotation=Quaternion.Euler(0,45f,0);
     break;
    case 5: // coffee table
     Box(t,new Vector3(0,.46f,0),new Vector3(1.5f,.09f,.85f),main,ghostM);
     Box(t,new Vector3(0,.18f,0),new Vector3(1.34f,.06f,.7f),wood,ghostM);
     foreach(float sx in new[]{-1f,1f})foreach(float sz in new[]{-1f,1f})
      Box(t,new Vector3(sx*.66f,.23f,sz*.34f),new Vector3(.09f,.46f,.09f),wood,ghostM);
     Sph(t,new Vector3(-.35f,.62f,0),Vector3.one*.34f,new Color(.75f,.77f,.8f),ghostM);
     Cyl(t,new Vector3(.3f,.57f,.12f),.11f,.14f,new Color(.85f,.45f,.12f),ghostM);
     Box(t,new Vector3(.45f,.55f,-.18f),new Vector3(.45f,.09f,.34f),new Color(.2f,.45f,.8f),ghostM);
     break;
    case 6: // aquarium
     Box(t,new Vector3(0,.35f,0),new Vector3(1.5f,.7f,.65f),dark,ghostM);
     Box(t,new Vector3(0,1.08f,0),new Vector3(1.44f,.72f,.58f),
       new Color(main.r,main.g,main.b,.75f),true);
     Box(t,new Vector3(0,1.48f,0),new Vector3(1.52f,.08f,.66f),dark,ghostM);
     Box(t,new Vector3(0,.76f,0),new Vector3(1.36f,.08f,.5f),new Color(.85f,.75f,.55f),ghostM);
     foreach(var f in new[]{new Vector3(-.4f,1.15f,.1f),new Vector3(.15f,1.28f,-.08f),
         new Vector3(.48f,1.02f,.14f)}){
      Sph(t,f,new Vector3(.3f,.16f,.1f),new Color(.98f,.55f,.15f),ghostM);
      var tail=Box(t,f+new Vector3(-.2f,0,0),new Vector3(.14f,.2f,.04f),
        new Color(.98f,.75f,.2f),ghostM);
      tail.transform.localRotation=Quaternion.Euler(0,0,35f); }
     Cyl(t,new Vector3(-.58f,.98f,-.12f),.07f,.42f,new Color(.25f,.65f,.35f),ghostM);
     Cyl(t,new Vector3(.62f,.95f,.12f),.06f,.36f,new Color(.3f,.7f,.4f),ghostM);
     break;
    case 7: // work desk + chair + laptop
     Box(t,new Vector3(0,.74f,0),new Vector3(1.8f,.1f,.9f),main,ghostM);
     foreach(float sd in new[]{-1f,1f})
      Box(t,new Vector3(sd*.82f,.37f,0),new Vector3(.09f,.74f,.82f),dark,ghostM);
     Box(t,new Vector3(-.25f,.83f,.02f),new Vector3(.8f,.05f,.55f),dark,ghostM);
     var scr=Box(t,new Vector3(-.25f,1.08f,-.24f),new Vector3(.8f,.52f,.05f),
       new Color(.35f,.55f,.75f),ghostM);
     scr.transform.localRotation=Quaternion.Euler(-10f,0,0);
     Cyl(t,new Vector3(.62f,1.02f,-.22f),.2f,.3f,new Color(.25f,.55f,.4f),ghostM);
     Box(t,new Vector3(.45f,.82f,.22f),new Vector3(.5f,.04f,.68f),Color.white,ghostM);
     Box(t,new Vector3(0,.46f,.78f),new Vector3(.72f,.1f,.68f),new Color(.3f,.5f,.7f),ghostM);
     Box(t,new Vector3(0,.92f,1.08f),new Vector3(.72f,.85f,.1f),new Color(.3f,.5f,.7f),ghostM);
     Cyl(t,new Vector3(0,.22f,.78f),.05f,.44f,dark,ghostM);
     break;
   }
   if(!ghostM&&id!=4){ // solid collider so the player walks around it
    var col=root.AddComponent<BoxCollider>();
    Vector2 s=Foot[id]; col.center=new Vector3(0,.55f,0);
    col.size=new Vector3(s.x,1.1f,s.y); }
   return root;
  }
  void BuildTints(){
   wallTint=new GameObject("HomeWallTint"); wallTint.transform.SetParent(worldRoot.transform,false);
   var wt=wallTint.transform;
   Box(wt,new Vector3(0,1.6f,4.8f),new Vector3(11.9f,3.15f,.06f),Color.white,true);
   Box(wt,new Vector3(-5.8f,1.6f,0),new Vector3(.06f,3.15f,9.9f),Color.white,true);
   Box(wt,new Vector3(5.8f,1.6f,0),new Vector3(.06f,3.15f,9.9f),Color.white,true);
   foreach(float sd in new[]{-1f,1f})
    Box(wt,new Vector3(sd*3.6f,1.6f,-4.8f),new Vector3(4.75f,3.15f,.06f),Color.white,true);
   floorTint=new GameObject("HomeFloorTint"); floorTint.transform.SetParent(worldRoot.transform,false);
   Box(floorTint.transform,new Vector3(0,.02f,0),new Vector3(11.9f,.03f,9.9f),Color.white,true);
  }
  void Tint(GameObject root,Color c,float alpha){
   if(!root)return;
   foreach(var r in root.GetComponentsInChildren<Renderer>())
    r.sharedMaterial=Mat(new Color(c.r,c.g,c.b,alpha),true); }
  void ApplyPaintVisual(){
   var d=SaveSystem.Data;
   int w=paintPreview&&previewIsWall?previewPaint:d.homeWall;
   int f=paintPreview&&!previewIsWall?previewPaint:d.homeFloor;
   Tint(wallTint,WallCols[w],w==0?0f:.42f);
   Tint(floorTint,FloorCols[f],f==0?0f:.38f);
   if(wallTint)wallTint.SetActive(w!=0);
   if(floorTint)floorTint.SetActive(f!=0);
  }

  // ---- actions ------------------------------------------------------------
  public void SelectPiece(int id){
   selected=id; ClearGhost();
   var pl=placed.Find(q=>q.id==id);
   if(!Owns(id)||pl==null){ // preview ghost at a free spot before buying/placing
    if(FindSpot(id,out ghostPos,out ghostRot))
     ghost=BuildPiece(id,ghostPos,ghostRot,true); }
   UpdateRing(); if(PanelActive)Refresh();
  }
  void ClearGhost(){ if(ghost)Destroy(ghost); ghost=null; }
  void UpdateRing(){
   if(ring)Destroy(ring); ring=null;
   Placed pl=selected>=0?placed.Find(q=>q.id==selected):null;
   Vector2 pos; int rot;
   if(pl!=null){ pos=pl.pos; rot=pl.rot; }
   else if(ghost!=null){ pos=ghostPos; rot=ghostRot; }
   else return;
   ring=Part(worldRoot.transform,PrimitiveType.Cylinder,
     new Vector3(pos.x,.06f,pos.y),new Vector3(1f,.04f,1f),
     new Color(1f,.62f,.22f),true);
   Vector2 s=SizeAt(selected,rot);
   ring.transform.localScale=new Vector3(s.x+.35f,.04f,s.y+.35f);
   ring.name="HomeSelectRing";
  }
  public bool BuySelected(){
   if(selected<0||Owns(selected)) return false;
   int price=Prices[selected];
   if(!EconomySystem.Spend(price)){
    ToastMsg($"معكش {price} ج.م ل{Names[selected]}، كمّل طلبات وارجع");
    if(AudioManager.I)AudioManager.I.Decline(); return false; }
   SaveSystem.Data.homeOwned|=1<<selected;
   if(AudioManager.I)AudioManager.I.Cash();
   ToastMsg($"اشتريت {Names[selected]} 🏠 حرّكها لمكانها");
   PlaceSelected(); SaveLayout(); if(PanelActive)Refresh(); return true;
  }
  public bool PlaceSelected(){ // owned but not placed (or just bought)
   if(selected<0||!Owns(selected)||placed.Exists(q=>q.id==selected)) return false;
   Vector2 pos=ghostPos; int rot=ghostRot;
   if(ghost==null&&!FindSpot(selected,out pos,out rot)) return false;
   if(!IsValid(selected,pos,rot,null)&&!FindSpot(selected,out pos,out rot)) return false;
   ClearGhost();
   var pl=new Placed{id=selected,pos=pos,rot=rot};
   pl.go=BuildPiece(selected,pos,rot,false); placed.Add(pl);
   SaveLayout(); UpdateRing(); if(PanelActive)Refresh(); return true;
  }
  public bool MoveSelected(float dx,float dz){
   if(selected<0) return false;
   var pl=placed.Find(q=>q.id==selected);
   if(pl==null){ // moving the preview ghost
    if(ghost==null) return false;
    Vector2 np=ghostPos+new Vector2(dx,dz);
    if(!IsValid(selected,np,ghostRot,null)){ Deny(); return false; }
    ghostPos=np; ghost.transform.localPosition=new Vector3(np.x,0,np.y);
    UpdateRing(); return true; }
   Vector2 target=pl.pos+new Vector2(dx,dz);
   if(!IsValid(selected,target,pl.rot,pl)){ Deny(); return false; }
   pl.pos=target;
   pl.go.transform.localPosition=new Vector3(target.x,0,target.y);
   SaveLayout(); UpdateRing(); Click(); return true;
  }
  public bool RotateSelected(){
   if(selected<0) return false;
   var pl=placed.Find(q=>q.id==selected);
   if(pl==null){
    if(ghost==null) return false;
    int nr=(ghostRot+1)%4;
    if(!IsValid(selected,ghostPos,nr,null)){ Deny(); return false; }
    ghostRot=nr; ghost.transform.localRotation=Quaternion.Euler(0,nr*90f,0);
    UpdateRing(); return true; }
   int r2=(pl.rot+1)%4;
   if(!IsValid(selected,pl.pos,r2,pl)){ Deny(); return false; }
   pl.rot=r2; pl.go.transform.localRotation=Quaternion.Euler(0,r2*90f,0);
   SaveLayout(); UpdateRing(); Click(); return true;
  }
  public bool RemoveSelected(){
   var pl=placed.Find(q=>q.id==selected); if(pl==null) return false;
   Destroy(pl.go); placed.Remove(pl); SaveLayout();
   ToastMsg($"{Names[selected]} اتشالت، تقدر تحطها تاني أي وقت");
   SelectPiece(selected); return true;
  }
  void Deny(){ ToastMsg("المكان ده مزنوق، جرّب حتة تانية 🚫");
   if(AudioManager.I)AudioManager.I.Decline(); }
  void ToastMsg(string s){ if(Toast.I)Toast.I.Show(s);
   if(statusText)statusText.text=ArabicShaper.Shape(s); }
  public void PreviewPaint(bool wall,int idx){
   paintPreview=true; previewIsWall=wall; previewPaint=Mathf.Clamp(idx,0,4);
   ApplyPaintVisual(); if(PanelActive)Refresh(); }
  public bool ApplyPaint(){
   if(!paintPreview) return false;
   var d=SaveSystem.Data;
   int ownedMask=previewIsWall?d.homeWallOwned:d.homeFloorOwned;
   if((ownedMask&(1<<previewPaint))==0){
    int price=PaintPrices[previewPaint];
    if(!EconomySystem.Spend(price)){
     ToastMsg($"الدهان بـ{price} ج.م، معكش كفاية دلوقتي");
     if(AudioManager.I)AudioManager.I.Decline(); return false; }
    if(previewIsWall)d.homeWallOwned|=1<<previewPaint;
    else d.homeFloorOwned|=1<<previewPaint;
    if(AudioManager.I)AudioManager.I.Cash(); }
   if(previewIsWall)d.homeWall=previewPaint; else d.homeFloor=previewPaint;
   paintPreview=false; SaveSystem.Save(); ApplyPaintVisual();
   ToastMsg(previewIsWall?$"الحيطة بقت {WallNames[d.homeWall]} 🎨"
     :$"الأرضية بقت {FloorNames[d.homeFloor]} 🎨");
   if(PanelActive)Refresh(); return true;
  }
  public void CancelPreview(){ paintPreview=false; ClearGhost();
   ApplyPaintVisual(); UpdateRing(); if(PanelActive)Refresh(); }

  // ---- panel ---------------------------------------------------------------
  public void Toggle(){ if(PanelActive)Close(); else Open(); }
  public void Open(){ if(panel==null)return;
   SaveSystem.EnsureLoaded(); HUD.FitPanel(panel);
   // bring the player home on foot so the edit camera frames the room
   if(player){
    var cc=player.cc; bool was=cc&&cc.enabled;
    if(cc)cc.enabled=false;
    player.transform.position=HomeAt+new Vector3(0,.2f,-3.4f);
    player.transform.rotation=Quaternion.identity;
    if(cc)cc.enabled=was;
    player.enabled=false; }
   // p231 audit: HUD banners + hero must not cover the edit panel
   hiddenUi.Clear();
   if(panel.transform.parent)foreach(Transform ch in panel.transform.parent)
     if(ch.gameObject!=panel&&ch.gameObject.activeSelf){
       hiddenUi.Add(ch.gameObject); ch.gameObject.SetActive(false); }
   if(player)player.gameObject.SetActive(false);
   panel.SetActive(true); panel.transform.SetAsLastSibling();
   if(DistrictBanner.I)DistrictBanner.I.Hide();
   if(selected<0)SelectPiece(1);
   FrameCamera();
   Refresh();
   if(GameManager.I)GameManager.I.PushPause(this); }
  public void Close(){ bool was=PanelActive;
   CancelPreview();
   if(panel)panel.SetActive(false);
   foreach(var g in hiddenUi)if(g)g.SetActive(true); hiddenUi.Clear();
   if(ring)Destroy(ring); ring=null;
   if(player){ player.gameObject.SetActive(true); player.enabled=true; }
   if(!was)return;
   SaveLayout();
   if(GameManager.I)GameManager.I.PopPause(this); }
  void FrameCamera(){
   var cam=Camera.main; if(!cam)return;
   cam.fieldOfView=62f; // p245 calmer interior framing, ceiling fan/lamp not giant foreground
   cam.transform.position=HomeAt+new Vector3(-0.4f,2.62f,-4.72f); // p245 centred, no furniture slab in lens
   cam.transform.LookAt(HomeAt+new Vector3(.25f,.12f,2.4f)); }
  void LateUpdate(){
   if(!PanelActive)return;
   FrameCamera();
   // keyboard nudge for the selected piece
   var kb=Keyboard.current; if(kb==null)return;
   float st=.4f;
   if(kb.leftArrowKey.wasPressedThisFrame)MoveSelected(-st,0);
   else if(kb.rightArrowKey.wasPressedThisFrame)MoveSelected(st,0);
   else if(kb.upArrowKey.wasPressedThisFrame)MoveSelected(0,st);
   else if(kb.downArrowKey.wasPressedThisFrame)MoveSelected(0,-st);
   else if(kb.rKey.wasPressedThisFrame)RotateSelected();
  }
  void Refresh(){
   if(content==null)return;
   for(int i=content.transform.childCount-1;i>=0;i--)
    Destroy(content.transform.GetChild(i).gameObject);
   var d=SaveSystem.Data;
   if(moneyText)moneyText.text=ArabicShaper.Shape(
     $"معاك {d.money} ج.م  •  أثاثك {OwnedCount}/8");
   // catalog row (8 cards)
   for(int id=0;id<8;id++){
    float x=(3.5f-id)*138f;
    bool own=Owns(id), isPlaced=placed.Exists(q=>q.id==id), sel=selected==id;
    var card=new GameObject("HomeCard_"+id); card.transform.SetParent(content.transform,false);
    var crt=card.AddComponent<RectTransform>(); crt.anchorMin=crt.anchorMax=new Vector2(.5f,1f);
    crt.anchoredPosition=new Vector2(x,-134f); crt.sizeDelta=new Vector2(128,118);
    var cimg=card.AddComponent<Image>(); cimg.sprite=Bootstrap.RoundedSprite;
    cimg.type=Image.Type.Sliced;
    cimg.color=sel?new Color(.96f,.45f,.08f,.97f)
      :new Color(PieceCol[id].r*.55f,PieceCol[id].g*.55f,PieceCol[id].b*.55f,.95f);
    cimg.raycastTarget=false;
    Bootstrap.PanelOutline(card,sel?new Color(1f,.85f,.3f,1f)
      :new Color(1f,.96f,.88f,.3f));
    var nm=Txt(card.transform,Names[id],19,new Vector2(0,-26),
      Color.white,new Vector2(124,44),true);
    nm.horizontalOverflow=HorizontalWrapMode.Wrap;
    Txt(card.transform,own?(isPlaced?"في البيت ✓":"عندك، حطها")
        :Prices[id]+" ج.م",17,new Vector2(0,-82),
      own?new Color(.6f,1f,.7f):new Color(1f,.85f,.4f),new Vector2(124,32),true);
    var btn=Bootstrap.Btn(content.transform,"",new Vector2(.5f,1f),
      new Vector2(x,-134f),new Vector2(128,118),new Color(0,0,0,0f));
    btn.gameObject.name="HomePiece_"+id;
    int cid=id;
    btn.onClick.AddListener(()=>{ Click(); SelectPiece(cid); });
   }
   // selected piece controls
   string selInfo=selected<0?"اختار قطعة أثاث":
     !Owns(selected)?$"{Names[selected]} — معاينة، اشتريها بـ{Prices[selected]} ج.م":
     placed.Exists(q=>q.id==selected)?$"{Names[selected]} — حرّكها بالأسهم أو لفّها":
     $"{Names[selected]} — عندك، حطها في البيت";
   statusText=Txt(content.transform,selInfo,22,new Vector2(-260,-212),
     Bootstrap.BrandCream,new Vector2(620,40),true);
   if(selected>=0&&!Owns(selected)){
    var buy=Bootstrap.Btn(content.transform,"اشتري وحطها ✓",new Vector2(.5f,1f),
      new Vector2(330,-212),new Vector2(230,54),Bootstrap.BrandOrange);
    buy.gameObject.name="HomeBuy";
    buy.onClick.AddListener(()=>{ Click(); BuySelected(); });
   } else if(selected>=0&&!placed.Exists(q=>q.id==selected)){
    var put=Bootstrap.Btn(content.transform,"حطها في البيت",new Vector2(.5f,1f),
      new Vector2(330,-212),new Vector2(230,54),Bootstrap.BrandOrange);
    put.gameObject.name="HomePlace";
    put.onClick.AddListener(()=>{ Click(); PlaceSelected(); });
   }
   // move pad + rotate/remove
   void Pad(string label,string name,Vector2 pos,System.Action act){
    var b=Bootstrap.Btn(content.transform,label,new Vector2(.5f,1f),pos,
      new Vector2(64,52),Bootstrap.BrandNavySoft);
    b.gameObject.name=name;
    b.onClick.AddListener(()=>{ Click(); act(); }); }
   Pad("▲","HomeMoveUp",new Vector2(430,-254),()=>MoveSelected(0,.4f));
   Pad("▼","HomeMoveDown",new Vector2(430,-310),()=>MoveSelected(0,-.4f));
   Pad("◀","HomeMoveLeft",new Vector2(358,-282),()=>MoveSelected(-.4f,0));
   Pad("▶","HomeMoveRight",new Vector2(502,-282),()=>MoveSelected(.4f,0));
   Pad("لف ⟳","HomeRotate",new Vector2(250,-282),()=>RotateSelected());
   var rem=Bootstrap.Btn(content.transform,"شيلها",new Vector2(.5f,1f),
     new Vector2(140,-282),new Vector2(110,52),new Color(.55f,.18f,.18f,.95f));
   rem.gameObject.name="HomeRemove";
   rem.onClick.AddListener(()=>{ Click(); RemoveSelected(); });
   // paint swatches: walls then floors, preview on tap, apply button
   Txt(content.transform,"لون الحيطة",19,new Vector2(-468,-248),
     Bootstrap.BrandCream,new Vector2(150,34),true);
   Txt(content.transform,"لون الأرضية",19,new Vector2(-468,-306),
     Bootstrap.BrandCream,new Vector2(150,34),true);
   for(int i=0;i<5;i++){
    Swatch(true,i,new Vector2(-370f+i*66f,-248f));
    Swatch(false,i,new Vector2(-370f+i*66f,-306f)); }
   if(paintPreview){
    string pn=previewIsWall?WallNames[previewPaint]:FloorNames[previewPaint];
    int mask=previewIsWall?d.homeWallOwned:d.homeFloorOwned;
    bool ownP=(mask&(1<<previewPaint))!=0;
    var ap=Bootstrap.Btn(content.transform,
      ownP?$"طبّق {pn}":$"اشتري وطبّق {pn} ({PaintPrices[previewPaint]})",
      new Vector2(.5f,1f),new Vector2(-20,-282),new Vector2(300,54),
      Bootstrap.BrandOrange);
    ap.gameObject.name="HomePaintApply";
    ap.onClick.AddListener(()=>{ Click(); ApplyPaint(); });
   }
  }
  void Swatch(bool wall,int idx,Vector2 pos){
   var d=SaveSystem.Data;
   int cur=wall?d.homeWall:d.homeFloor;
   bool previewing=paintPreview&&previewIsWall==wall&&previewPaint==idx;
   Color c=wall?WallCols[idx]:FloorCols[idx];
   var b=Bootstrap.Btn(content.transform,cur==idx?"✓":"",new Vector2(.5f,1f),
     pos,new Vector2(56,44),new Color(c.r,c.g,c.b,1f));
   b.gameObject.name=(wall?"HomeWall_":"HomeFloor_")+idx;
   if(previewing)Bootstrap.PanelOutline(b.gameObject,new Color(1f,.85f,.3f,1f));
   b.onClick.AddListener(()=>{ Click(); PreviewPaint(wall,idx); });
  }
 }
}
