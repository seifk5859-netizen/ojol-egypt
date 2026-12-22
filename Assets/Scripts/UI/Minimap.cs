using UnityEngine; using UnityEngine.UI; using OjolEgypt.Core; using OjolEgypt.Jobs; using OjolEgypt.City;
namespace OjolEgypt.UI {
 // Phase 27 minimap: 96px square with a RectMask2D clip (phase26-hud:
 // unclipped road lines/marker spilled past the frame toward the menu
 // pill and read as cropped/overlapping at the left edge). Anchored
 // with a full 14px on-screen margin (plus safe-area insets) under the
 // status card, menu pill clear to its right (landscape) or below it
 // (portrait) — positions match the HUD stacks, follow rotation.
 // North tick,
 // pulsing stage-coloured job marker (amber = pickup, green =
 // dropoff, matching the HUD guidance arrow and the 3D beam).
 // Bootstrap still creates it at the old size/place; Start() relayouts.
 public class Minimap : MonoBehaviour {
  public Transform player; public RectTransform playerArrow, jobMarker;
  public float worldRadius=142f, mapPixels=120f; // p82 finer plan, p81 crude blocks // p63 wider view: p62 radius82 showed only 4 brown blocks
  Text markerText; RectTransform storyMarker; Text storyMarkerText; // p206
  RectTransform[] stopDots; Text[] stopDotTexts; // p210 numbered route stops
  RectTransform frame;
  RectTransform[] roadLines; // phase22 street grid under the markers
  RectTransform[] blockFills; // p55 city blocks between the roads
  Image[] blockImgs; // p211 tinted by district
  RectTransform[] districtLabels; // p211 district name pills
  RectTransform metroMarker, metroMarker2; // p250/p251 metro M markers
  RectTransform feluccaMarker, islandMarker; // p252 felucca dock + island
  RectTransform tukMarker, tukTargetMarker; // p253 tuk-tuk + passenger target
  RectTransform footballMarker; // p254 shaabi pitch
  RectTransform bizMarker; // p255 own koshary shop
  RectTransform busMarker, busStopMarker; // p256 microbus + next stop
  RectTransform portMarker; // p257 port gate
  RectTransform pyramidMarker; // p259 pyramids gate
  RectTransform museumMarker; // p260 museum entrance
  RectTransform airportMarker; // p261 airport entrance
  RectTransform alexMarker; // p272 Alexandria tram station
  RectTransform luxMarker; // p273 Luxor balloon field
  RectTransform aswMarker; // p274 Aswan felucca dock
  RectTransform siwaMarker; // p275 Siwa salt lake
  RectTransform dahabMarker; // p276 Dahab Blue Hole
  RectTransform cathMarker; // p278 Saint Catherine monastery
  RectTransform fayMarker; // p279 Fayoum waterfalls
  RectTransform wdMarker; // p280 White Desert mushroom rock
  Vector2 lastCanvas=Vector2.zero;
  void Start(){
   if(!playerArrow) return;
   frame=playerArrow.parent as RectTransform;
   if(frame){
     var img=frame.GetComponent<Image>();
     if(img) img.color=new Color(.93f,.89f,.76f,.98f); // p199 cream map ground
     if(!frame.GetComponent<RectMask2D>())
       frame.gameObject.AddComponent<RectMask2D>(); // clip roads/marker inside
     if(!frame.GetComponent<Outline>()){
       var ol=frame.gameObject.AddComponent<Outline>();
       ol.effectColor=new Color(.96f,.45f,.08f,.95f); // p199 brand orange frame
       ol.effectDistance=new Vector2(3f,-3f); }
     var north=Bootstrap.Txt(frame,"ش",13,new Vector2(.5f,1f),
                             new Vector2(0f,-10f),new Color(.05f,.09f,.19f,.85f)); // p199 navy north
     north.rectTransform.sizeDelta=new Vector2(20f,20f);
     north.raycastTarget=false;
     // phase22: the minimap was a blank dark square (phase21-hud) --
     // draw the 78m street grid scrolling under the player so blocks,
     // junctions and the job marker read against real streets
     // p55: muted sand/olive/terracotta block fills scrolling with the
     // grid, under the roads -- the map reads as a city plan, not a
     // dark square with two pale lines (phase54-hud)
     blockFills=new RectTransform[25]; blockImgs=new Image[25];
     var blockCols=new[]{new Color(.66f,.61f,.49f,.95f),new Color(.59f,.62f,.48f,.95f),
       new Color(.68f,.58f,.48f,.95f),new Color(.62f,.60f,.53f,.95f)}; // p82 muted // p63 muted city-plan blocks
     for(int i=0;i<blockFills.Length;i++){
       var blk=new GameObject("MapBlock");
       blk.transform.SetParent(frame,false);
       var brt=blk.AddComponent<RectTransform>();
       brt.anchorMin=brt.anchorMax=new Vector2(.5f,.5f);
       brt.pivot=new Vector2(.5f,.5f);
       var bimg=blk.AddComponent<Image>();
       bimg.color=blockCols[(i*7+i/5)%blockCols.Length];
       bimg.raycastTarget=false;
       blockFills[i]=brt; blockImgs[i]=bimg; }
     roadLines=new RectTransform[10];
     for(int i=0;i<roadLines.Length;i++){
       var line=new GameObject("MapRoad");
       line.transform.SetParent(frame,false);
       var lrt=line.AddComponent<RectTransform>();
       lrt.anchorMin=lrt.anchorMax=new Vector2(.5f,.5f);
       lrt.pivot=new Vector2(.5f,.5f);
       var limg=line.AddComponent<Image>();
       limg.color=new Color(.16f,.20f,.32f,0.95f); // p199 navy roads
       limg.raycastTarget=false;
       roadLines[i]=lrt; } }
   // p211 district labels: small accent pills at each district centre,
   // edge-clamped when far so they double as direction hints
   if(frame){ districtLabels=new RectTransform[Districts.Count];
     for(int i=0;i<Districts.Count;i++){
       var lab=new GameObject("MapDistrict"+i);
       lab.transform.SetParent(frame,false);
       var lrt2=lab.AddComponent<RectTransform>();
       lrt2.anchorMin=lrt2.anchorMax=new Vector2(.5f,.5f);
       lrt2.pivot=new Vector2(.5f,.5f);
       lrt2.sizeDelta=new Vector2(54f,16f); // p234 smaller: 66px chips overlapped in 120px frame
       var limg2=lab.AddComponent<Image>();
       limg2.sprite=Bootstrap.RoundedSprite; limg2.type=Image.Type.Sliced;
       var ac=Districts.Accent[i]; limg2.color=new Color(ac.r,ac.g,ac.b,.92f);
       limg2.raycastTarget=false;
       var lt=Bootstrap.Txt(lab.transform,Districts.Short[i],11,
         new Vector2(.5f,.5f),Vector2.zero,Color.white);
       lt.rectTransform.sizeDelta=new Vector2(52f,16f);
       lt.horizontalOverflow=HorizontalWrapMode.Wrap;
       lt.resizeTextForBestFit=true; lt.resizeTextMinSize=7; lt.resizeTextMaxSize=11;
       lt.raycastTarget=false;
       districtLabels[i]=lrt2; } }
   var arrowText=playerArrow.GetComponent<Text>();
   if(arrowText){ arrowText.fontSize=28; // p51 arrow unmissable
     arrowText.color=new Color(.96f,.45f,.08f,.98f); // p199 brand orange arrow
     if(!arrowText.GetComponent<Outline>()){
       var ao=arrowText.gameObject.AddComponent<Outline>();
       ao.effectColor=new Color(0f,0f,0f,.9f); ao.effectDistance=new Vector2(2f,-2f); } }
   // p50: roads are created after arrow/marker/north, so they buried
   // the player arrow (p49 hud crop: grid with no arrow). Front them.
   // p206 story marker: gold ! disc for next chapter NPC
   if(frame){ var sm=new GameObject("StoryMapMarker"); sm.transform.SetParent(frame,false);
     storyMarker=sm.AddComponent<RectTransform>();
     storyMarker.anchorMin=storyMarker.anchorMax=new Vector2(.5f,.5f);
     storyMarker.sizeDelta=new Vector2(22f,22f);
     var simg=sm.AddComponent<Image>(); simg.sprite=Bootstrap.CircleSprite;
     simg.color=new Color(.96f,.72f,.10f,.98f); simg.raycastTarget=false;
     storyMarkerText=Bootstrap.Txt(sm.transform,"!",16,new Vector2(.5f,.5f),
       Vector2.zero,new Color(.05f,.09f,.19f));
     storyMarkerText.rectTransform.sizeDelta=new Vector2(22f,22f);
     storyMarkerText.raycastTarget=false; }
   // p210: numbered dots for every stop of a multi-stop route
   if(frame){ stopDots=new RectTransform[3]; stopDotTexts=new Text[3];
     for(int i=0;i<3;i++){ var sd=new GameObject("StopDot"+(i+1));
       sd.transform.SetParent(frame,false);
       var srt=sd.AddComponent<RectTransform>();
       srt.anchorMin=srt.anchorMax=new Vector2(.5f,.5f);
       srt.sizeDelta=new Vector2(18f,18f);
       var simg2=sd.AddComponent<Image>(); simg2.sprite=Bootstrap.CircleSprite;
       simg2.color=new Color(.30f,.55f,1f,.95f); simg2.raycastTarget=false;
       stopDotTexts[i]=Bootstrap.Txt(sd.transform,(i+1).ToString(),12,
         new Vector2(.5f,.5f),Vector2.zero,Color.white);
       stopDotTexts[i].rectTransform.sizeDelta=new Vector2(18f,18f);
       stopDotTexts[i].raycastTarget=false;
       stopDots[i]=srt; sd.SetActive(false); } }
   // p250 metro station marker: red M disc at the entrance (86.5,-39)
   if(frame){ var mm=new GameObject("MetroMapMarker"); mm.transform.SetParent(frame,false);
     metroMarker=mm.AddComponent<RectTransform>();
     metroMarker.anchorMin=metroMarker.anchorMax=new Vector2(.5f,.5f);
     metroMarker.sizeDelta=new Vector2(18f,18f);
     var mimg=mm.AddComponent<Image>(); mimg.sprite=Bootstrap.CircleSprite;
     mimg.color=new Color(.78f,.10f,.12f,.98f); mimg.raycastTarget=false;
     var mt=Bootstrap.Txt(mm.transform,"M",11,new Vector2(.5f,.5f),
       Vector2.zero,Color.white);
     mt.rectTransform.sizeDelta=new Vector2(18f,18f); mt.raycastTarget=false; }
   if(frame){ var mm2=new GameObject("MetroMapMarker2"); mm2.transform.SetParent(frame,false);
     metroMarker2=mm2.AddComponent<RectTransform>();
     metroMarker2.anchorMin=metroMarker2.anchorMax=new Vector2(.5f,.5f);
     metroMarker2.sizeDelta=new Vector2(18f,18f);
     var mimg2=mm2.AddComponent<Image>(); mimg2.sprite=Bootstrap.CircleSprite;
     mimg2.color=new Color(.78f,.10f,.12f,.98f); mimg2.raycastTarget=false;
     var mt2=Bootstrap.Txt(mm2.transform,"M",11,new Vector2(.5f,.5f),
       Vector2.zero,Color.white);
     mt2.rectTransform.sizeDelta=new Vector2(18f,18f); mt2.raycastTarget=false; }
   // p252 felucca markers: teal sail discs at dock (60,330) + island (44,402)
   if(frame){ foreach(var (nm252,pos252) in new[]{("FeluccaMapMarker",new Vector3(60f,0f,330f)),
       ("IslandMapMarker",new Vector3(44f,0f,402f))}){
     var fm=new GameObject(nm252); fm.transform.SetParent(frame,false);
     var frt=fm.AddComponent<RectTransform>();
     frt.anchorMin=frt.anchorMax=new Vector2(.5f,.5f); frt.sizeDelta=new Vector2(18f,18f);
     var fimg=fm.AddComponent<Image>(); fimg.sprite=Bootstrap.CircleSprite;
     fimg.color=new Color(.05f,.45f,.48f,.98f); fimg.raycastTarget=false;
     var ft=Bootstrap.Txt(fm.transform,"ف",11,new Vector2(.5f,.5f),Vector2.zero,Color.white);
     ft.rectTransform.sizeDelta=new Vector2(18f,18f); ft.raycastTarget=false;
     if(nm252=="FeluccaMapMarker") feluccaMarker=frt; else islandMarker=frt; } }
   // p253 tuk markers: yellow ت = your tuk, green ز = passenger/destination
   if(frame){ foreach(var (nm253,col253,txt253) in new[]{
       ("TukMapMarker",new Color(.95f,.75f,.10f,.98f),"T"),
       ("TukTargetMapMarker",new Color(.20f,.75f,.35f,.98f),"P")}){
     var tm=new GameObject(nm253); tm.transform.SetParent(frame,false);
     var trt=tm.AddComponent<RectTransform>();
     trt.anchorMin=trt.anchorMax=new Vector2(.5f,.5f); trt.sizeDelta=new Vector2(18f,18f);
     var timg=tm.AddComponent<Image>(); timg.sprite=Bootstrap.CircleSprite;
     timg.color=col253; timg.raycastTarget=false;
     var tt=Bootstrap.Txt(tm.transform,txt253,11,new Vector2(.5f,.5f),Vector2.zero,Color.white);
     tt.rectTransform.sizeDelta=new Vector2(18f,18f); tt.raycastTarget=false;
     if(nm253=="TukMapMarker") tukMarker=trt; else tukTargetMarker=trt; } }
   // p254 football pitch marker: green ball disc at the gate (-117,-330)
   if(frame){ var fm=new GameObject("FootballMapMarker"); fm.transform.SetParent(frame,false);
     footballMarker=fm.AddComponent<RectTransform>();
     footballMarker.anchorMin=footballMarker.anchorMax=new Vector2(.5f,.5f);
     footballMarker.sizeDelta=new Vector2(18f,18f);
     var fimg=fm.AddComponent<Image>(); fimg.sprite=Bootstrap.CircleSprite;
     fimg.color=new Color(.16f,.62f,.24f,.98f); fimg.raycastTarget=false;
     var ft=Bootstrap.Txt(fm.transform,"⚽",11,new Vector2(.5f,.5f),Vector2.zero,Color.white);
     ft.rectTransform.sizeDelta=new Vector2(18f,18f); ft.raycastTarget=false; }
   // p255 own-shop marker: orange bowl disc at the koshary door (14,12)
   if(frame){ var bm=new GameObject("BizMapMarker"); bm.transform.SetParent(frame,false);
     bizMarker=bm.AddComponent<RectTransform>();
     bizMarker.anchorMin=bizMarker.anchorMax=new Vector2(.5f,.5f);
     bizMarker.sizeDelta=new Vector2(18f,18f);
     var bimg=bm.AddComponent<Image>(); bimg.sprite=Bootstrap.CircleSprite;
     bimg.color=new Color(.96f,.45f,.08f,.98f); bimg.raycastTarget=false;
     var bt=Bootstrap.Txt(bm.transform,"🍲",11,new Vector2(.5f,.5f),Vector2.zero,Color.white);
     bt.rectTransform.sizeDelta=new Vector2(18f,18f); bt.raycastTarget=false; }
   // p256 microbus markers: teal bus disc + green next-stop disc
   if(frame){ foreach(var (nm256,col256,txt256) in new[]{
       ("BusMapMarker",new Color(.05f,.42f,.44f,.98f),"🚐"),
       ("BusStopMapMarker",new Color(.20f,.75f,.35f,.98f),"م")}){
     var bm256=new GameObject(nm256); bm256.transform.SetParent(frame,false);
     var brt256=bm256.AddComponent<RectTransform>();
     brt256.anchorMin=brt256.anchorMax=new Vector2(.5f,.5f);
     brt256.sizeDelta=new Vector2(18f,18f);
     var bimg256=bm256.AddComponent<Image>(); bimg256.sprite=Bootstrap.CircleSprite;
     bimg256.color=col256; bimg256.raycastTarget=false;
     var bt256=Bootstrap.Txt(bm256.transform,txt256,11,new Vector2(.5f,.5f),Vector2.zero,Color.white);
     bt256.rectTransform.sizeDelta=new Vector2(18f,18f); bt256.raycastTarget=false;
     if(nm256=="BusMapMarker") busMarker=brt256; else busStopMarker=brt256; } }
   // p257 port marker: teal anchor disc at the gate (332,-78)
   if(frame){ var pm257=new GameObject("PortMapMarker"); pm257.transform.SetParent(frame,false);
     portMarker=pm257.AddComponent<RectTransform>();
     portMarker.anchorMin=portMarker.anchorMax=new Vector2(.5f,.5f);
     portMarker.sizeDelta=new Vector2(18f,18f);
     var pimg257=pm257.AddComponent<Image>(); pimg257.sprite=Bootstrap.CircleSprite;
     pimg257.color=new Color(.05f,.48f,.52f,.98f); pimg257.raycastTarget=false;
     var pt257=Bootstrap.Txt(pm257.transform,"⚓",11,new Vector2(.5f,.5f),Vector2.zero,Color.white);
     pt257.rectTransform.sizeDelta=new Vector2(18f,18f); pt257.raycastTarget=false; }
   // p259 pyramids marker: gold disc at the plateau gate (-408,-156)
   if(frame){ var pm259=new GameObject("PyramidMapMarker"); pm259.transform.SetParent(frame,false);
     pyramidMarker=pm259.AddComponent<RectTransform>();
     pyramidMarker.anchorMin=pyramidMarker.anchorMax=new Vector2(.5f,.5f);
     pyramidMarker.sizeDelta=new Vector2(18f,18f);
     var pimg259=pm259.AddComponent<Image>(); pimg259.sprite=Bootstrap.CircleSprite;
     pimg259.color=new Color(.72f,.50f,.16f,.98f); pimg259.raycastTarget=false;
     var pt259=Bootstrap.Txt(pm259.transform,"P",11,new Vector2(.5f,.5f),Vector2.zero,Color.white);
     pt259.rectTransform.sizeDelta=new Vector2(18f,18f); pt259.raycastTarget=false; }
   // p260 museum marker: lapis disc at the entrance (195,-392)
   if(frame){ var mm260=new GameObject("MuseumMapMarker"); mm260.transform.SetParent(frame,false);
     museumMarker=mm260.AddComponent<RectTransform>();
     museumMarker.anchorMin=museumMarker.anchorMax=new Vector2(.5f,.5f);
     museumMarker.sizeDelta=new Vector2(18f,18f);
     var mimg260=mm260.AddComponent<Image>(); mimg260.sprite=Bootstrap.CircleSprite;
     mimg260.color=new Color(.10f,.20f,.55f,.98f); mimg260.raycastTarget=false;
     var mt260=Bootstrap.Txt(mm260.transform,"M",11,new Vector2(.5f,.5f),
       Vector2.zero,Color.white);
     mt260.rectTransform.sizeDelta=new Vector2(18f,18f); mt260.raycastTarget=false; }
   // p261 airport marker: teal disc at the terminal entrance (234,434)
   if(frame){ var am261=new GameObject("AirportMapMarker"); am261.transform.SetParent(frame,false);
     airportMarker=am261.AddComponent<RectTransform>();
     airportMarker.anchorMin=airportMarker.anchorMax=new Vector2(.5f,.5f);
     airportMarker.sizeDelta=new Vector2(18f,18f);
     var aimg261=am261.AddComponent<Image>(); aimg261.sprite=Bootstrap.CircleSprite;
     aimg261.color=new Color(.04f,.48f,.52f,.98f); aimg261.raycastTarget=false;
     var at261=Bootstrap.Txt(am261.transform,"A",11,new Vector2(.5f,.5f),
       Vector2.zero,Color.white);
     at261.rectTransform.sizeDelta=new Vector2(18f,18f); at261.raycastTarget=false; }
   // p272 Alexandria marker: tram-blue disc at محطة الرمل (-468,460)
   if(frame){ var am272=new GameObject("AlexMapMarker"); am272.transform.SetParent(frame,false);
     alexMarker=am272.AddComponent<RectTransform>();
     alexMarker.anchorMin=alexMarker.anchorMax=new Vector2(.5f,.5f);
     alexMarker.sizeDelta=new Vector2(18f,18f);
     var aimg272=am272.AddComponent<Image>(); aimg272.sprite=Bootstrap.CircleSprite;
     aimg272.color=new Color(.08f,.32f,.62f,.98f); aimg272.raycastTarget=false;
     var at272=Bootstrap.Txt(am272.transform,"🚋",11,new Vector2(.5f,.5f),
       Vector2.zero,Color.white);
     at272.rectTransform.sizeDelta=new Vector2(18f,18f); at272.raycastTarget=false; }
   // p273 Luxor marker: terracotta disc at balloon field (-384,-402)
   if(frame){ var lm273=new GameObject("LuxorMapMarker"); lm273.transform.SetParent(frame,false);
     luxMarker=lm273.AddComponent<RectTransform>();
     luxMarker.anchorMin=luxMarker.anchorMax=new Vector2(.5f,.5f);
     luxMarker.sizeDelta=new Vector2(18f,18f);
     var limg273=lm273.AddComponent<Image>(); limg273.sprite=Bootstrap.CircleSprite;
     limg273.color=new Color(.72f,.34f,.20f,.98f); limg273.raycastTarget=false;
     var lt273=Bootstrap.Txt(lm273.transform,"🎈",11,new Vector2(.5f,.5f),
       Vector2.zero,Color.white);
     lt273.rectTransform.sizeDelta=new Vector2(18f,18f); lt273.raycastTarget=false; }
   // p274 Aswan marker: Nubian blue disc at felucca dock (468,-468)
   if(frame){ var am274=new GameObject("AswanMapMarker"); am274.transform.SetParent(frame,false);
     aswMarker=am274.AddComponent<RectTransform>();
     aswMarker.anchorMin=aswMarker.anchorMax=new Vector2(.5f,.5f);
     aswMarker.sizeDelta=new Vector2(18f,18f);
     var aimg274=am274.AddComponent<Image>(); aimg274.sprite=Bootstrap.CircleSprite;
     aimg274.color=new Color(.08f,.42f,.78f,.98f); aimg274.raycastTarget=false;
     var at274=Bootstrap.Txt(am274.transform,"⛵",11,new Vector2(.5f,.5f),
       Vector2.zero,Color.white);
     at274.rectTransform.sizeDelta=new Vector2(18f,18f); at274.raycastTarget=false; }
   // p275 Siwa marker: oasis teal disc at salt lake (468,566)
   if(frame){ var sm275=new GameObject("SiwaMapMarker"); sm275.transform.SetParent(frame,false);
     siwaMarker=sm275.AddComponent<RectTransform>();
     siwaMarker.anchorMin=siwaMarker.anchorMax=new Vector2(.5f,.5f);
     siwaMarker.sizeDelta=new Vector2(18f,18f);
     var simg275=sm275.AddComponent<Image>(); simg275.sprite=Bootstrap.CircleSprite;
     simg275.color=new Color(.05f,.45f,.40f,.98f); simg275.raycastTarget=false;
     var st275=Bootstrap.Txt(sm275.transform,"🌴",11,new Vector2(.5f,.5f),
       Vector2.zero,Color.white);
     st275.rectTransform.sizeDelta=new Vector2(18f,18f); st275.raycastTarget=false; }
   // p276 Dahab marker: deep-blue disc at Blue Hole (585,258)
   if(frame){ var dm276=new GameObject("DahabMapMarker"); dm276.transform.SetParent(frame,false);
     dahabMarker=dm276.AddComponent<RectTransform>();
     dahabMarker.anchorMin=dahabMarker.anchorMax=new Vector2(.5f,.5f);
     dahabMarker.sizeDelta=new Vector2(18f,18f);
     var dimg276=dm276.AddComponent<Image>(); dimg276.sprite=Bootstrap.CircleSprite;
     dimg276.color=new Color(.02f,.42f,.78f,.98f); dimg276.raycastTarget=false;
     var dt276=Bootstrap.Txt(dm276.transform,"🤿",11,new Vector2(.5f,.5f),
       Vector2.zero,Color.white);
     dt276.rectTransform.sizeDelta=new Vector2(18f,18f); dt276.raycastTarget=false; }
   // p278 Saint Catherine marker: granite disc at monastery (-522,96)
   if(frame){ var cm278=new GameObject("CathMapMarker"); cm278.transform.SetParent(frame,false);
     cathMarker=cm278.AddComponent<RectTransform>();
     cathMarker.anchorMin=cathMarker.anchorMax=new Vector2(.5f,.5f);
     cathMarker.sizeDelta=new Vector2(18f,18f);
     var cimg278=cm278.AddComponent<Image>(); cimg278.sprite=Bootstrap.CircleSprite;
     cimg278.color=new Color(.58f,.34f,.20f,.98f); cimg278.raycastTarget=false;
     var ct278=Bootstrap.Txt(cm278.transform,"⛰️",11,new Vector2(.5f,.5f),
       Vector2.zero,Color.white);
     ct278.rectTransform.sizeDelta=new Vector2(18f,18f); ct278.raycastTarget=false; }
   // p279 Fayoum marker: lake-teal disc at waterfalls (-150,-478)
   if(frame){ var fm279=new GameObject("FayMapMarker"); fm279.transform.SetParent(frame,false);
     fayMarker=fm279.AddComponent<RectTransform>();
     fayMarker.anchorMin=fayMarker.anchorMax=new Vector2(.5f,.5f);
     fayMarker.sizeDelta=new Vector2(18f,18f);
     var fimg279=fm279.AddComponent<Image>(); fimg279.sprite=Bootstrap.CircleSprite;
     fimg279.color=new Color(.05f,.50f,.50f,.98f); fimg279.raycastTarget=false;
     var ft279=Bootstrap.Txt(fm279.transform,"🌊",11,new Vector2(.5f,.5f),
       Vector2.zero,Color.white);
     ft279.rectTransform.sizeDelta=new Vector2(18f,18f); ft279.raycastTarget=false; }
   // p280 White Desert marker: chalk disc at mushroom rock (-195,548)
   if(frame){ var wm280=new GameObject("WdMapMarker"); wm280.transform.SetParent(frame,false);
     wdMarker=wm280.AddComponent<RectTransform>();
     wdMarker.anchorMin=wdMarker.anchorMax=new Vector2(.5f,.5f);
     wdMarker.sizeDelta=new Vector2(18f,18f);
     var wimg280=wm280.AddComponent<Image>(); wimg280.sprite=Bootstrap.CircleSprite;
     wimg280.color=new Color(.62f,.55f,.42f,.98f); wimg280.raycastTarget=false;
     var wt280=Bootstrap.Txt(wm280.transform,"🏜️",11,new Vector2(.5f,.5f),
       Vector2.zero,Color.white);
     wt280.rectTransform.sizeDelta=new Vector2(18f,18f); wt280.raycastTarget=false; }
   if(jobMarker) jobMarker.SetAsLastSibling();
   if(playerArrow) playerArrow.SetAsLastSibling();
   playerArrow.sizeDelta=new Vector2(30f,30f);
   if(jobMarker){ jobMarker.sizeDelta=new Vector2(26f,26f);
     markerText=jobMarker.GetComponent<Text>();
     if(markerText) markerText.fontSize=18; }
   ApplyLayout(true);
   if(frame) frame.SetAsLastSibling(); // p45 map above menu pill/drawer
  }
  void ApplyLayout(bool force=false){
   if(!frame) return;
   Vector2 s=HUD.CanvasSize(frame);
   if(!force&&(s-lastCanvas).sqrMagnitude<4f) return;
   lastCanvas=s;
   bool port=s.x<920f;
   mapPixels=120f; // p63 frame, worldRadius 118
   Vector4 safe=HUD.SafeInsets();
   frame.anchorMin=frame.anchorMax=new Vector2(0f,1f);
   frame.pivot=new Vector2(.5f,.5f);
   // landscape: x14..110, top134..230 (26px under status card ending
   //   at 108; menu pill x130..202, a clear 20px gap to its right)
   // portrait:  x14..110, top234..330 (12px under the guide pill
   //   ending at 222; menu pill below at top336..380)
   // 14px margin + safe insets: fully on-screen, never edge-cropped.
   frame.anchoredPosition=new Vector2(86f+safe.x, // p65 26px margin: p64 hud map clipped at left edge in 16:9 shot
     (port?-308f:-208f)-safe.w);
   frame.sizeDelta=new Vector2(mapPixels,mapPixels);
  }
  void Update(){
    ApplyLayout(); // rotation / resize
    if(!player) return;
    if(playerArrow) playerArrow.localRotation=Quaternion.Euler(0,0,-player.eulerAngles.y);
    if(roadLines!=null){ // grid lines every 78m, offset by player pos
      float pxPerM=mapPixels/(worldRadius*2f);
      float step=78f*pxPerM;
      for(int i=0;i<5;i++){
        float rx=Mathf.Repeat(-player.position.x,78f); if(rx>39f)rx-=78f;
        float rz=Mathf.Repeat(-player.position.z,78f); if(rz>39f)rz-=78f;
        float ox=rx*pxPerM+(i-2)*step;
        float oz=rz*pxPerM+(i-2)*step;
        var v=roadLines[i]; var h=roadLines[i+5];
        if(v){ v.anchoredPosition=new Vector2(ox,0f);
               v.sizeDelta=new Vector2(6f,mapPixels); // p82 fine roads
               v.gameObject.SetActive(Mathf.Abs(ox)<mapPixels/2f); }
        if(h){ h.anchoredPosition=new Vector2(0f,oz);
               h.sizeDelta=new Vector2(mapPixels,6f); // p82
               h.gameObject.SetActive(Mathf.Abs(oz)<mapPixels/2f); } }
      if(blockFills!=null){ // p55 blocks centred between grid lines
        float brx=Mathf.Repeat(-player.position.x,78f); if(brx>39f)brx-=78f;
        float brz=Mathf.Repeat(-player.position.z,78f); if(brz>39f)brz-=78f;
        for(int i=0;i<blockFills.Length;i++){
          var b=blockFills[i]; if(!b) continue;
          float bx=brx*pxPerM+((i%5)-2)*step+step/2f;
          float bz=brz*pxPerM+((i/5)-2)*step+step/2f;
          b.anchoredPosition=new Vector2(bx,bz);
          b.sizeDelta=new Vector2(step-8f,step-8f); // p82 blocks meet fine roads
          b.gameObject.SetActive(Mathf.Abs(bx)<mapPixels/2f+step/2f&&
                                 Mathf.Abs(bz)<mapPixels/2f+step/2f);
          // p211: tint by the district the block actually sits in
          if(blockImgs!=null&&blockImgs[i]){
            float wx=player.position.x+bx/pxPerM;
            float wz=player.position.z+bz/pxPerM;
            var tint=Districts.MapTint[Districts.At(new Vector3(wx,0f,wz))];
            float vary=0.94f+((i*7+i/5)%4)*0.04f; // keep block variety
            blockImgs[i].color=new Color(tint.r*vary,tint.g*vary,tint.b*vary,.95f); }
          } } }
    // p211 district label pills follow their district centres
    // p275: twelve districts cannot fit the 120px frame without
    // stacking, so only the current + five nearest chips show
    if(districtLabels!=null) for(int i=0;i<districtLabels.Length;i++){
      var lab=districtLabels[i]; if(!lab) continue;
      float di275=(Districts.MapAnchor[i]
        -new Vector2(player.position.x,player.position.z)).sqrMagnitude;
      int rank275=0;
      for(int k275=0;k275<districtLabels.Length;k275++)
        if((Districts.MapAnchor[k275]
          -new Vector2(player.position.x,player.position.z)).sqrMagnitude
          <di275)rank275++;
      lab.gameObject.SetActive(rank275<5); // p280 five nearest of 16
      if(rank275>=5)continue;
      Vector2 rel=Districts.MapAnchor[i]
        -new Vector2(player.position.x,player.position.z);
      Vector2 p=rel/worldRadius*(mapPixels/2f);
      p.x=Mathf.Clamp(p.x,-mapPixels/2f+27f,mapPixels/2f-27f);
      p.y=Mathf.Clamp(p.y,-mapPixels/2f+9f,mapPixels/2f-9f);
      lab.anchoredPosition=p; }
    // p234 de-overlap: edge-clamped chips stacked on each other
    // (phase233-summer Corniche/New, Alley/Market). Greedy lane
    // assignment: any chip colliding with an already-placed one
    // moves to the nearest free horizontal lane inside the frame.
    if(districtLabels!=null){
     var placed=new System.Collections.Generic.List<Vector2>();
     foreach(var lab in districtLabels){ if(!lab||!lab.gameObject.activeSelf) continue;
      Vector2 p=lab.anchoredPosition;
      bool Hit(Vector2 q){ foreach(var r in placed)
        if(Mathf.Abs(q.x-r.x)<54f&&Mathf.Abs(q.y-r.y)<17f) return true;
       return false; }
      if(Hit(p)){
       float bestY=p.y,bestD=999f;
       for(float ly=-51f;ly<=51f;ly+=17f){
        var q=new Vector2(p.x,ly);
        if(!Hit(q)&&Mathf.Abs(ly-p.y)<bestD){ bestD=Mathf.Abs(ly-p.y); bestY=ly; } }
       p.y=bestY;
       if(Hit(p)) p.x=p.x<0f?33f:-33f; // last resort: opposite edge
      }
      lab.anchoredPosition=p; placed.Add(p); } }
    // p206 story marker follows next NPC (edge-clamped = that way)
    if(storyMarker){ var sd206=OjolEgypt.Systems.StoryDialogue.I;
      bool show=sd206&&sd206.NextChapterIndex>=0;
      storyMarker.gameObject.SetActive(show);
      if(show){ Vector3 rel=sd206.NextTarget-player.position; rel.y=0;
        Vector2 p=new Vector2(rel.x,rel.z)/worldRadius*(mapPixels/2f);
        p=Vector2.ClampMagnitude(p,mapPixels/2f-10f);
        storyMarker.anchoredPosition=p;
        float pulse=1f+0.22f*Mathf.Sin(Time.time*4f);
        storyMarker.localScale=new Vector3(pulse,pulse,1f);
        if(storyMarkerText) storyMarkerText.text=sd206.NextUnlocked?"!":"?";
        storyMarker.SetAsLastSibling();
        if(playerArrow) playerArrow.SetAsLastSibling(); } }
    if(metroMarker){ Vector3 relM=new Vector3(86.5f,0f,-39f)-player.position; relM.y=0;
      Vector2 pm=new Vector2(relM.x,relM.z)/worldRadius*(mapPixels/2f);
      pm=Vector2.ClampMagnitude(pm,mapPixels/2f-9f);
      metroMarker.anchoredPosition=pm; metroMarker.SetAsLastSibling(); }
    if(metroMarker2){ Vector3 relM2=new Vector3(86.5f,0f,273f)-player.position; relM2.y=0;
      Vector2 pm2=new Vector2(relM2.x,relM2.z)/worldRadius*(mapPixels/2f);
      pm2=Vector2.ClampMagnitude(pm2,mapPixels/2f-9f);
      metroMarker2.anchoredPosition=pm2; metroMarker2.SetAsLastSibling(); }
    if(feluccaMarker){ Vector3 relF=new Vector3(60f,0f,330f)-player.position; relF.y=0;
      Vector2 pf=new Vector2(relF.x,relF.z)/worldRadius*(mapPixels/2f);
      pf=Vector2.ClampMagnitude(pf,mapPixels/2f-9f);
      feluccaMarker.anchoredPosition=pf; feluccaMarker.SetAsLastSibling(); }
    if(islandMarker){ Vector3 relI=new Vector3(44f,0f,402f)-player.position; relI.y=0;
      Vector2 pi=new Vector2(relI.x,relI.z)/worldRadius*(mapPixels/2f);
      pi=Vector2.ClampMagnitude(pi,mapPixels/2f-9f);
      islandMarker.anchoredPosition=pi; islandMarker.SetAsLastSibling(); }
    { var tuk253=OjolEgypt.Systems.TukTukMode.I;
      if(tukMarker){ tukMarker.gameObject.SetActive(tuk253!=null&&!tuk253.Driving);
        if(tuk253){ Vector3 relT=tuk253.TukPos-player.position; relT.y=0;
          Vector2 pt=new Vector2(relT.x,relT.z)/worldRadius*(mapPixels/2f);
          pt=Vector2.ClampMagnitude(pt,mapPixels/2f-9f);
          tukMarker.anchoredPosition=pt; tukMarker.SetAsLastSibling(); } }
      if(tukTargetMarker){ tukTargetMarker.gameObject.SetActive(tuk253!=null&&tuk253.Driving);
        if(tuk253&&tuk253.Driving){ Vector3 relT2=tuk253.TargetPos-player.position; relT2.y=0;
          Vector2 pt2=new Vector2(relT2.x,relT2.z)/worldRadius*(mapPixels/2f);
          pt2=Vector2.ClampMagnitude(pt2,mapPixels/2f-9f);
          tukTargetMarker.anchoredPosition=pt2; tukTargetMarker.SetAsLastSibling(); } } }
    if(footballMarker){ Vector3 relB=new Vector3(-117f,0f,-330f)-player.position; relB.y=0;
      Vector2 pb=new Vector2(relB.x,relB.z)/worldRadius*(mapPixels/2f);
      pb=Vector2.ClampMagnitude(pb,mapPixels/2f-9f);
      footballMarker.anchoredPosition=pb; footballMarker.SetAsLastSibling(); }
    if(bizMarker&&player){ Vector3 relZ=new Vector3(14f,0f,12f)-player.position; relZ.y=0;
      Vector2 pz=new Vector2(relZ.x,relZ.z)/worldRadius*(mapPixels/2f);
      pz=Vector2.ClampMagnitude(pz,mapPixels/2f-9f);
      bizMarker.anchoredPosition=pz; bizMarker.SetAsLastSibling(); }
    { var bus256=OjolEgypt.Systems.MicrobusMode.I;
      if(busMarker){ busMarker.gameObject.SetActive(bus256!=null&&!bus256.Driving);
        if(bus256){ Vector3 relB256=bus256.BusPos-player.position; relB256.y=0;
          Vector2 pb256=new Vector2(relB256.x,relB256.z)/worldRadius*(mapPixels/2f);
          pb256=Vector2.ClampMagnitude(pb256,mapPixels/2f-9f);
          busMarker.anchoredPosition=pb256; busMarker.SetAsLastSibling(); } }
      if(busStopMarker){ busStopMarker.gameObject.SetActive(bus256!=null&&bus256.Driving);
        if(bus256&&bus256.Driving){ Vector3 relS256=bus256.TargetPos-player.position; relS256.y=0;
          Vector2 ps256=new Vector2(relS256.x,relS256.z)/worldRadius*(mapPixels/2f);
          ps256=Vector2.ClampMagnitude(ps256,mapPixels/2f-9f);
          busStopMarker.anchoredPosition=ps256; busStopMarker.SetAsLastSibling(); } } }
    if(portMarker){ Vector3 relP=new Vector3(332f,0f,-78f)-player.position; relP.y=0;
      Vector2 pp257=new Vector2(relP.x,relP.z)/worldRadius*(mapPixels/2f);
      pp257=Vector2.ClampMagnitude(pp257,mapPixels/2f-9f);
      portMarker.anchoredPosition=pp257; portMarker.SetAsLastSibling(); }
    if(pyramidMarker){ Vector3 relP259=new Vector3(-408f,0f,-156f)-player.position; relP259.y=0;
      Vector2 pp259=new Vector2(relP259.x,relP259.z)/worldRadius*(mapPixels/2f);
      pp259=Vector2.ClampMagnitude(pp259,mapPixels/2f-9f);
      pyramidMarker.anchoredPosition=pp259; pyramidMarker.SetAsLastSibling(); }
    if(museumMarker){ Vector3 relM260=new Vector3(195f,0f,-392f)-player.position; relM260.y=0;
      Vector2 pm260=new Vector2(relM260.x,relM260.z)/worldRadius*(mapPixels/2f);
      pm260=Vector2.ClampMagnitude(pm260,mapPixels/2f-9f);
      museumMarker.anchoredPosition=pm260; museumMarker.SetAsLastSibling(); }
    if(airportMarker){ Vector3 relA261=new Vector3(234f,0f,434f)-player.position; relA261.y=0;
      Vector2 pa261=new Vector2(relA261.x,relA261.z)/worldRadius*(mapPixels/2f);
      pa261=Vector2.ClampMagnitude(pa261,mapPixels/2f-9f);
      airportMarker.anchoredPosition=pa261; airportMarker.SetAsLastSibling(); }
    if(alexMarker){ Vector3 relA272=new Vector3(-468f,0f,460f)-player.position; relA272.y=0;
      Vector2 pa272=new Vector2(relA272.x,relA272.z)/worldRadius*(mapPixels/2f);
      pa272=Vector2.ClampMagnitude(pa272,mapPixels/2f-9f);
      alexMarker.anchoredPosition=pa272; alexMarker.SetAsLastSibling(); }
    if(luxMarker){ Vector3 relL273=new Vector3(-384f,0f,-402f)-player.position; relL273.y=0;
      Vector2 pl273=new Vector2(relL273.x,relL273.z)/worldRadius*(mapPixels/2f);
      pl273=Vector2.ClampMagnitude(pl273,mapPixels/2f-9f);
      luxMarker.anchoredPosition=pl273; luxMarker.SetAsLastSibling(); }
    if(aswMarker){ Vector3 relA274=new Vector3(468f,0f,-468f)-player.position; relA274.y=0;
      Vector2 pa274=new Vector2(relA274.x,relA274.z)/worldRadius*(mapPixels/2f);
      pa274=Vector2.ClampMagnitude(pa274,mapPixels/2f-9f);
      aswMarker.anchoredPosition=pa274; aswMarker.SetAsLastSibling(); }
    if(siwaMarker){ Vector3 relS275=new Vector3(468f,0f,566f)-player.position; relS275.y=0;
      Vector2 ps275=new Vector2(relS275.x,relS275.z)/worldRadius*(mapPixels/2f);
      ps275=Vector2.ClampMagnitude(ps275,mapPixels/2f-9f);
      siwaMarker.anchoredPosition=ps275; siwaMarker.SetAsLastSibling(); }
    if(dahabMarker){ Vector3 relD276=new Vector3(585f,0f,258f)-player.position; relD276.y=0;
      Vector2 pd276=new Vector2(relD276.x,relD276.z)/worldRadius*(mapPixels/2f);
      pd276=Vector2.ClampMagnitude(pd276,mapPixels/2f-9f);
      dahabMarker.anchoredPosition=pd276; dahabMarker.SetAsLastSibling(); }
    if(cathMarker){ Vector3 relC278=new Vector3(-522f,0f,96f)-player.position; relC278.y=0;
      Vector2 pc278=new Vector2(relC278.x,relC278.z)/worldRadius*(mapPixels/2f);
      pc278=Vector2.ClampMagnitude(pc278,mapPixels/2f-9f);
      cathMarker.anchoredPosition=pc278; cathMarker.SetAsLastSibling(); }
    if(fayMarker){ Vector3 relF279=new Vector3(-150f,0f,-478f)-player.position; relF279.y=0;
      Vector2 pf279=new Vector2(relF279.x,relF279.z)/worldRadius*(mapPixels/2f);
      pf279=Vector2.ClampMagnitude(pf279,mapPixels/2f-9f);
      fayMarker.anchoredPosition=pf279; fayMarker.SetAsLastSibling(); }
    if(wdMarker){ Vector3 relW280=new Vector3(-195f,0f,548f)-player.position; relW280.y=0;
      Vector2 pw280=new Vector2(relW280.x,relW280.z)/worldRadius*(mapPixels/2f);
      pw280=Vector2.ClampMagnitude(pw280,mapPixels/2f-9f);
      wdMarker.anchoredPosition=pw280; wdMarker.SetAsLastSibling(); }
    var job=JobSystem.I?.Active;
    if(jobMarker){
      jobMarker.gameObject.SetActive(job!=null);
      if(job!=null){
        Vector3 rel=JobSystem.TargetOf(job)-player.position; rel.y=0;
        Vector2 p=new Vector2(rel.x,rel.z)/worldRadius*(mapPixels/2f);
        p=Vector2.ClampMagnitude(p,mapPixels/2f-8f); // edge = "that way"
        jobMarker.anchoredPosition=p;
        float pulse=1f+0.28f*Mathf.Sin(Time.time*5f);
        jobMarker.localScale=new Vector3(pulse,pulse,1f);
        if(markerText){ // stage icon matches the guidance banner
          string icon=JobSystem.StageIcon(job);
          if(markerText.text!=icon) markerText.text=icon;
          markerText.color=JobSystem.IsPickupStage(job)
            ?Accessibility.MarkerColor(true,false,0f):Accessibility.MarkerColor(false,false,0f); } } // p225
    }
    // p210 stop dots: done = grey, current = green, future = blue
    if(stopDots!=null) for(int i=0;i<stopDots.Length;i++){
      bool show=job!=null&&job.stage==JobStage.ToDropoff
                &&job.StopsTotal>1&&i<job.StopsTotal;
      stopDots[i].gameObject.SetActive(show);
      if(!show) continue;
      Vector3 rel=job.stops[i]-player.position; rel.y=0;
      Vector2 p=new Vector2(rel.x,rel.z)/worldRadius*(mapPixels/2f);
      p=Vector2.ClampMagnitude(p,mapPixels/2f-9f);
      stopDots[i].anchoredPosition=p;
      var img=stopDots[i].GetComponent<Image>();
      if(img) img.color=i<job.stopIndex?new Color(.55f,.55f,.55f,.9f)
        :i==job.stopIndex?new Color(.25f,.85f,.40f,.98f)
        :new Color(.30f,.55f,1f,.95f);
      stopDots[i].SetAsLastSibling(); }
    if(playerArrow) playerArrow.SetAsLastSibling();
  }
 }
}
