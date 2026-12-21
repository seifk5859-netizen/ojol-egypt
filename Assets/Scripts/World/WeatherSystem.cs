using UnityEngine; using OjolEgypt.Core; using OjolEgypt.Systems; using System.Collections.Generic;
namespace OjolEgypt.World {
 public enum WeatherKind { Clear, Cloudy, Rain, Dust }
 // Phase 203 BIG LEAP 9: weather is now blended, not switched. Rain/dust/
 // cloud amounts ease in/out over ~3s and drive everything proportionally:
 // fog distances, sun dim (DayCycle), sky/ambient/cloud tint (DayCycle),
 // particle rates, wet asphalt (CityGenerator.SetWetness darkens + raises
 // smoothness so the road mirrors the sky), puddle ellipses and ground
 // splash while it rains, soft gusting dust haze (was orange squares),
 // and streetlight pools that fade in automatically at dusk/night and
 // during daytime rain/dust. Grip eases with the amounts too.
 // Job weather bonus (+20% rain/+10% dust pay, +12%/+6% time) lives in
 // JobSystem and was re-verified this phase (24/24 rain offers tagged).
 public class WeatherSystem : MonoBehaviour {
  public static WeatherSystem I;
  public WeatherKind Current { get; private set; } = WeatherKind.Clear;
  public Transform player; public Camera cam;
  public float RainAmount{get;private set;} public float DustAmount{get;private set;}
  public float CloudAmount{get;private set;} public float Wetness{get;private set;}
  public float LampAmount{get;private set;}
  public float GripMultiplier => 1f-0.38f*RainAmount-0.20f*DustAmount-0.05f*CloudAmount;
  public float SunDim => 1f-0.55f*RainAmount-0.40f*DustAmount-0.30f*CloudAmount;
  public bool IsRain => Current==WeatherKind.Rain;
  float nextChange; ParticleSystem rain, dust, splash;
  Mesh puddleMesh, poolMesh; Material puddleMat, poolMat;
  Vector2Int puddleCell=new Vector2Int(9999,9999), poolCell=new Vector2Int(9999,9999);
  float wetApplied=-1f, gust;
  void Awake(){ I=this;
   rain=MakeParticles("Rain",2200,0.028f,new Color(.85f,.92f,1f,.80f),new Vector3(2.2f,-24f,0),true,0.8f);
   splash=MakeParticles("Splash",650,0.045f,new Color(.82f,.90f,1f,.55f),new Vector3(0,1.5f,0),false,0.38f);
   var spMain=splash.main; spMain.gravityModifier=0.55f;
   var sShape=splash.shape; sShape.scale=new Vector3(42f,0.4f,42f);
   dust=MakeParticles("Dust",340,2.0f,new Color(.88f,.76f,.56f,.32f),new Vector3(10f,-0.4f,3f),false,3.4f);
   var dMain=dust.main; dMain.startSize=new ParticleSystem.MinMaxCurve(1.2f,2.6f);
   dMain.startRotation=new ParticleSystem.MinMaxCurve(0f,6.28f);
   var dRot=dust.rotationOverLifetime; dRot.enabled=true;
   dRot.z=new ParticleSystem.MinMaxCurve(0.25f);
   puddleMat=FlatMat(new Color(0f,0f,0f,1f),true);
   poolMat=FlatMat(new Color(0f,0f,0f,1f),true);
   foreach(var m in new[]{puddleMat,poolMat}){
    m.mainTexture=SoftTex();
    if(m.HasProperty("_BaseMap"))m.SetTexture("_BaseMap",SoftTex()); }
   puddleMesh=MakeFlatMesh("Puddles",puddleMat); poolMesh=MakeFlatMesh("LampPools",poolMat);
   nextChange=Time.time+Random.Range(75f,150f); }
  void Update(){
   if(Time.time>nextChange){ nextChange=Time.time+Random.Range(90f,180f); SetWeather(Pick()); }
   float k=1f-Mathf.Exp(-Time.deltaTime*0.85f); // ~3s ease, no pops
   RainAmount=Mathf.Lerp(RainAmount,Current==WeatherKind.Rain?1f:0f,k);
   DustAmount=Mathf.Lerp(DustAmount,Current==WeatherKind.Dust?1f:0f,k);
   CloudAmount=Mathf.Lerp(CloudAmount,Current==WeatherKind.Cloudy?1f:0f,k);
   Wetness=Mathf.Clamp01(Wetness+(RainAmount>0.03f?RainAmount*0.42f:-0.016f)*Time.deltaTime);
   if(Mathf.Abs(Wetness-wetApplied)>0.012f){ wetApplied=Wetness;
    City.CityGenerator.SetWetness(Wetness); puddleCell=new Vector2Int(9999,9999); }
   // streetlights: on at night, fading through dusk/dawn, and in dark weather
   float hour=SaveSystem.Data.dayTime;
   float night=(hour>18.6f||hour<5.4f)?1f:(hour>17.4f)?(hour-17.4f)/1.2f:(hour<6.6f)?1f-(hour-5.4f)/1.2f:0f;
   float lampT=Mathf.Max(Mathf.Clamp01(night),Mathf.Max(RainAmount,DustAmount)*0.75f);
   LampAmount=Mathf.Lerp(LampAmount,lampT,k);
   gust=Mathf.Sin(Time.time*0.55f)*0.5f+Mathf.Sin(Time.time*1.37f)*0.3f;
   if(player){ Vector3 p=player.position;
    rain.transform.position=p+Vector3.up*17f;
    dust.transform.position=p+Vector3.up*6f;
    splash.transform.position=new Vector3(p.x,0.12f,p.z);
    UpdateFlatMeshes(p); }
   SetRate(rain,2200f*RainAmount); SetRate(splash,650f*RainAmount);
   SetRate(dust,340f*DustAmount*(1f+0.45f*gust));
   var dVel=dust.velocityOverLifetime;
   dVel.x=new ParticleSystem.MinMaxCurve(10f+7f*gust);
   SetFlat(puddleMat,new Color(.13f,.17f,.23f,1f)*Wetness);
   SetFlat(poolMat,new Color(1f,.70f,.36f,1f)*(0.07f*LampAmount*(1f+0.7f*Wetness))); // p247 softer pools
  }
  void LateUpdate(){ // fog distances blended (DayCycle owns fog colour)
   float start=120f,end=470f;
   start=Mathf.Lerp(start,62f,CloudAmount); end=Mathf.Lerp(end,330f,CloudAmount);
   start=Mathf.Lerp(start,20f,DustAmount);  end=Mathf.Lerp(end,145f,DustAmount);
   start=Mathf.Lerp(start,26f,RainAmount);  end=Mathf.Lerp(end,185f,RainAmount);
   RenderSettings.fog=true; RenderSettings.fogMode=FogMode.Linear;
   RenderSettings.fogStartDistance=start; RenderSettings.fogEndDistance=end;
  }
  WeatherKind Pick(){ float r=Random.value; // p229 seasonal odds: summer dust, winter rain
   float rain=SeasonSystem.I?SeasonSystem.I.RainOdds:0.12f;
   float dust=SeasonSystem.I?SeasonSystem.I.DustOdds:0.14f;
   var k=r<0.5f?WeatherKind.Clear:r<1f-dust-rain?WeatherKind.Cloudy
        :r<1f-rain?WeatherKind.Dust:WeatherKind.Rain;
   return k==Current?WeatherKind.Clear:k; }
  public void SetWeather(WeatherKind k){ if(k==Current) return; Current=k;
   if(UI.Toast.I) UI.Toast.I.Show(k switch{
    WeatherKind.Rain=>"الدنيا بتمطر 🌧️ خلي بالك، الطريق بيزحلق",
    WeatherKind.Dust=>"عاصفة ترابية 🌪️ الرؤية وحشة، هدّي السرعة",
    WeatherKind.Cloudy=>"الجو غيّم ☁️", _=>"الجو صفا ☀️"}); }
  static void SetRate(ParticleSystem ps,float rate){ if(!ps) return;
   var em=ps.emission; em.rateOverTime=Mathf.Max(0f,rate); em.enabled=rate>1f;
   if(rate>1f&&!ps.isPlaying) ps.Play(); }
  // Puddle ellipses + lamp pools: one mesh each, rebuilt only when the
  // player crosses a grid cell. Deterministic hash placement on roads.
  void UpdateFlatMeshes(Vector3 p){
   var cell=new Vector2Int(Mathf.FloorToInt(p.x/39f),Mathf.FloorToInt(p.z/39f));
   if(cell!=puddleCell){ puddleCell=cell; BuildPuddles(cell); }
   if(cell!=poolCell){ poolCell=cell; BuildPools(cell); }
  }
  static float Hash(int a,int b,int s){ float h=Mathf.Sin(a*127.1f+b*311.7f+s*74.7f)*43758.5453f;
   return h-Mathf.Floor(h); }
  void BuildPuddles(Vector2Int cell){
   var verts=new List<Vector3>(); var uvs=new List<Vector2>(); var tris=new List<int>();
   float grow=0.45f+0.55f*Wetness;
   for(int cx=cell.x-1;cx<=cell.x+1;cx++)for(int cz=cell.y-1;cz<=cell.y+1;cz++)
    for(int i=0;i<7;i++){
     float gx=cx*39f+Hash(cx,cz,i)*39f, gz=cz*39f+Hash(cz,cx,i+9)*39f;
     float roadX=Mathf.Round(gx/78f)*78f, roadZ=Mathf.Round(gz/78f)*78f;
     Vector3 c=Mathf.Abs(gx-roadX)<Mathf.Abs(gz-roadZ)
       ?new Vector3(roadX+(Hash(cx,cz,i+3)-0.5f)*7f,0.05f,gz)
       :new Vector3(gx,0.05f,roadZ+(Hash(cz,cx,i+5)-0.5f)*7f);
     float rx=(1.6f+Hash(cx,cz,i+7)*2.6f)*grow, rz=rx*(0.45f+Hash(cz,cx,i+11)*0.4f);
     Quad(verts,uvs,tris,c,rx,rz,Hash(cx,cz,i+13)*Mathf.PI); }
   puddleMesh.Clear(); puddleMesh.SetVertices(verts); puddleMesh.SetUVs(0,uvs);
   puddleMesh.SetTriangles(tris,0); puddleMesh.RecalculateBounds(); }
  void BuildPools(Vector2Int cell){
   var verts=new List<Vector3>(); var uvs=new List<Vector2>(); var tris=new List<int>();
   for(int cx=cell.x-2;cx<=cell.x+2;cx++)for(int cz=cell.y-2;cz<=cell.y+2;cz++){
    if((cx+cz)%2!=0) continue;
    Quad(verts,uvs,tris,new Vector3(cx*39f,0.045f,cz*39f),5.5f,5.5f,0f); } // p247 smaller pools
   poolMesh.Clear(); poolMesh.SetVertices(verts); poolMesh.SetUVs(0,uvs);
   poolMesh.SetTriangles(tris,0); poolMesh.RecalculateBounds(); }
  static void SetFlat(Material m,Color c){ if(!m)return; m.color=c;
   if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c); }
  static void Quad(List<Vector3> verts,List<Vector2> uvs,List<int> tris,
      Vector3 c,float rx,float rz,float rot){
   int b=verts.Count;
   var corners=new[]{new Vector2(-1,-1),new Vector2(1,-1),new Vector2(1,1),new Vector2(-1,1)};
   foreach(var q in corners){ float lx=q.x*rx,lz=q.y*rz;
    verts.Add(c+new Vector3(lx*Mathf.Cos(rot)-lz*Mathf.Sin(rot),0f,
                            lx*Mathf.Sin(rot)+lz*Mathf.Cos(rot)));
    uvs.Add(new Vector2(q.x*0.5f+0.5f,q.y*0.5f+0.5f)); }
   tris.Add(b);tris.Add(b+2);tris.Add(b+1);tris.Add(b);tris.Add(b+3);tris.Add(b+2); }
  Mesh MakeFlatMesh(string name,Material mat){
   var go=new GameObject(name); go.transform.SetParent(transform,false);
   var mf=go.AddComponent<MeshFilter>(); var mesh=new Mesh{name=name};
   mf.sharedMesh=mesh;
   var mr=go.AddComponent<MeshRenderer>(); mr.sharedMaterial=mat;
   mr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   mr.receiveShadows=false; return mesh; }
  static Material FlatMat(Color c,bool additive){
   var m=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")??Shader.Find("Particles/Standard Unlit")); // p203 particles shader blends reliably in this project
   m.color=c; if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",c);
   if(m.HasProperty("_Surface"))m.SetFloat("_Surface",1f);
   if(m.HasProperty("_Blend"))m.SetFloat("_Blend",additive?1f:0f);
   m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
   // URP declares blend props as floats: SetFloat is what lands (signMat lesson)
   float dst=(float)(additive?UnityEngine.Rendering.BlendMode.One
                             :UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
   if(m.HasProperty("_SrcBlend")){m.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.One);
    m.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.One);}
   if(m.HasProperty("_DstBlend")){m.SetFloat("_DstBlend",dst);m.SetInt("_DstBlend",(int)dst);}
   if(m.HasProperty("_ZWrite")){m.SetFloat("_ZWrite",0f);m.SetInt("_ZWrite",0);}
   m.renderQueue=additive?3050:3000; return m; }
  static Texture2D softTex;
  static Texture2D SoftTex(){ if(softTex)return softTex;
   softTex=new Texture2D(64,64,TextureFormat.RGBA32,false);
   for(int y=0;y<64;y++)for(int x=0;x<64;x++){
    float d=Vector2.Distance(new Vector2(x,y),new Vector2(31.5f,31.5f))/31.5f;
    float a=Mathf.Clamp01(1f-d); a*=a;
    softTex.SetPixel(x,y,new Color(a,a,a,a)); } // p203 gradient in RGB
   softTex.Apply(); return softTex; }
  ParticleSystem MakeParticles(string name,int rate,float size,Color color,Vector3 vel,bool stretch,float life){
   var go=new GameObject(name); go.transform.SetParent(transform,false);
   var ps=go.AddComponent<ParticleSystem>();
   var main=ps.main; main.loop=true; main.startLifetime=life;
   main.startSpeed=0f; main.startSize=size; main.startColor=color;
   main.maxParticles=rate*2; main.simulationSpace=ParticleSystemSimulationSpace.World;
   var em=ps.emission; em.rateOverTime=0f; em.enabled=false;
   var shape=ps.shape; shape.shapeType=ParticleSystemShapeType.Box;
   shape.scale=new Vector3(46f,2f,46f);
   var velMod=ps.velocityOverLifetime; velMod.enabled=true;
   velMod.x=new ParticleSystem.MinMaxCurve(vel.x);
   velMod.y=new ParticleSystem.MinMaxCurve(vel.y);
   velMod.z=new ParticleSystem.MinMaxCurve(vel.z);
   var rend=go.GetComponent<ParticleSystemRenderer>();
   rend.material=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")??Shader.Find("Particles/Standard Unlit"));
   rend.material.mainTexture=SoftTex();
   if(rend.material.HasProperty("_BaseMap"))rend.material.SetTexture("_BaseMap",SoftTex());
   rend.material.color=color;
   if(rend.material.HasProperty("_BaseColor"))rend.material.SetColor("_BaseColor",color);
   // p203 force alpha blend variant (dust was opaque squares)
   var pm=rend.material;
   if(pm.HasProperty("_Surface"))pm.SetFloat("_Surface",1f);
   if(pm.HasProperty("_Blend"))pm.SetFloat("_Blend",0f);
   pm.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); pm.EnableKeyword("_ALPHABLEND_ON");
   if(pm.HasProperty("_SrcBlend")){pm.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
    pm.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);}
   if(pm.HasProperty("_DstBlend")){pm.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
    pm.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);}
   if(pm.HasProperty("_ZWrite")){pm.SetFloat("_ZWrite",0f);pm.SetInt("_ZWrite",0);}
   rend.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   if(stretch){ rend.renderMode=ParticleSystemRenderMode.Stretch;
    rend.velocityScale=0.034f; rend.lengthScale=1.5f; }
   return ps;
  }
 }
}
