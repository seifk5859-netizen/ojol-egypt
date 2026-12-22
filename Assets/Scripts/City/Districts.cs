using UnityEngine;
namespace OjolEgypt.City {
 // Phase 211 BIG LEAP 17: the four districts get names, taglines and an
 // accent colour each, shared by the entry banner, the minimap tints /
 // labels, the gateway totems and the street-furniture paint, so the
 // player can tell where they are at a glance. Layout matches
 // CityGenerator: shaabi SW, market column + SE, riverside NW, new NE.
 public static class Districts {
  public const int Count=16; // p257 port, p259 pyramids, p260 museum, p261 airport, p272 Alexandria, p273 Luxor, p274 Aswan, p275 Siwa, p276 Dahab, p278 Saint Catherine, p279 Fayoum, p280 White Desert
  public static readonly string[] Names={
   "حارة النور","سوق البركة","كورنيش النيل","الحي الجديد","ميناء الشحن","هضبة الأهرامات","المتحف المصري","مطار المدينة الدولي","إسكندرية","الأقصر","أسوان","سيوة","دهب","سانت كاترين","الفيوم ووادي الريان","الصحراء البيضاء"};
  public static readonly string[] Short={
   "الحارة","السوق","الكورنيش","الجديد","الميناء","الأهرامات","المتحف","المطار","اسكندرية","الأقصر","أسوان","سيوة","دهب","كاترين","الفيوم","البيضاء"}; // p272-280 short fits minimap chip
  public static readonly string[] Taglines={
   "الحي الشعبي — قهاوي وحارات وغسيل منشور",
   "قلب التجارة — بهارات وقماش وزحمة حلوة",
   "الحي النهري — نخل ونسيم وسمك طازة",
   "مدينة المستقبل — أبراج وكافيهات وجيم",
   "حي صناعي — مخازن وحاويات ورافعة وسفينة",
   "رحلة صحراوية — أهرامات وأبو الهول وجمال وغروب",
   "قاعة عظيمة — تماثيل وقناع دهبي وجولة مرشدة",
   "بره المدينة — صالة سفر ومدرج وطيارات وبرج مراقبة",
   "عروس البحر — ترام وكورنيش ومكتبة وقلعة قايتباي",
   "مدينة الشمس — معبد الكرنك ومنطاد وحنطور على النيل",
   "بلاد النوبة — بيوت ملونة وبهارات وفلوكة على النيل",
   "واحة النخل — شالي وعين كليوباترا وبحيرة ملح وسفاري",
   "مدينة الغوص — بلو هول وشعاب مرجانية وكافيهات الممشى",
   "مدينة الجبل — دير تاريخي وجبل موسى وشروق ونجوم",
   "واحة الشلالات — بحيرتين وكثبان رمل وقرية فخار",
   "صحراء الطباشير — مشروم وكريستال وكامب تحت النجوم"};
  // Saturated accent per district (banner strip, totem board, map label).
  public static readonly Color[] Accent={
   new Color(.72f,.32f,.18f),  // shaabi terracotta
   new Color(.85f,.58f,.12f),  // market mustard
   new Color(.05f,.55f,.55f),  // riverside teal
   new Color(.30f,.45f,.70f),  // new slate blue
   new Color(.05f,.48f,.52f),  // p257 port teal
   new Color(.72f,.50f,.16f), // p259 pyramids sandstone gold
   new Color(.10f,.20f,.55f), // p260 museum lapis
   new Color(.04f,.48f,.52f), // p261 airport teal
   new Color(.08f,.32f,.62f),  // p272 Alexandria tram blue
   new Color(.72f,.34f,.20f),  // p273 Luxor terracotta
   new Color(.08f,.42f,.78f),  // p274 Aswan Nubian blue
   new Color(.05f,.45f,.40f),  // p275 Siwa oasis teal
   new Color(.02f,.42f,.78f),  // p276 Dahab deep blue
   new Color(.58f,.34f,.20f),  // p278 Saint Catherine granite
   new Color(.05f,.50f,.50f),  // p279 Fayoum lake teal
   new Color(.62f,.55f,.42f)}; // p280 White Desert chalk taupe
  // Pale version for minimap block fills (roads/markers stay readable).
  public static readonly Color[] MapTint={
   new Color(.86f,.69f,.53f),
   new Color(.91f,.75f,.46f),
   new Color(.56f,.81f,.73f),
   new Color(.63f,.75f,.89f),
   new Color(.55f,.78f,.76f),  // p257 port tint
   new Color(.90f,.79f,.56f), // p259 pyramids pale sand
   new Color(.62f,.68f,.90f), // p260 museum pale lapis
   new Color(.55f,.82f,.84f), // p261 airport pale teal
   new Color(.58f,.74f,.92f),  // p272 Alexandria pale sea blue
   new Color(.92f,.76f,.52f),  // p273 Luxor pale sandstone
   new Color(.62f,.80f,.94f),  // p274 Aswan pale Nile blue
   new Color(.62f,.86f,.78f),  // p275 Siwa pale oasis
   new Color(.55f,.82f,.95f),  // p276 Dahab pale sea
   new Color(.88f,.72f,.55f),  // p278 Saint Catherine pale granite
   new Color(.62f,.86f,.84f),  // p279 Fayoum pale lake
   new Color(.95f,.91f,.82f)}; // p280 White Desert pale chalk
  // World anchors for the minimap labels (district centres).
  public static readonly Vector2[] MapAnchor={
   new Vector2(-156f,-156f), new Vector2(39f,-117f),
   new Vector2(-156f,156f),  new Vector2(195f,156f),
   new Vector2(402f,-117f),    // p257 port centre
   new Vector2(-492f,-156f), // p259 pyramids centre
   new Vector2(195f,-430f), // p260 museum centre
   new Vector2(234f,468f), // p261 airport centre
   new Vector2(-468f,438f),  // p272 Alexandria corniche centre
   new Vector2(-468f,-438f),  // p273 Luxor corniche centre
   new Vector2(468f,-438f),  // p274 Aswan corniche centre
   new Vector2(468f,438f),  // p275 Siwa oasis centre
   new Vector2(468f,156f),   // p276 Dahab boardwalk centre
   new Vector2(-468f,156f),   // p278 Saint Catherine town centre
   new Vector2(-125f,-445f),   // p279 Fayoum waterfalls centre
   new Vector2(-110f,510f)}; // p280 White Desert centre
  public static int At(Vector3 p){
   if(p.x<-330f&&p.z>300f) return 8; // p272 Alexandria NW coast
   if(p.x<-330f&&p.z<-330f) return 9; // p273 Luxor SW Nile
   if(p.x>330f&&p.z<-330f) return 10; // p274 Aswan SE Nile (before museum)
   if(p.x>330f&&p.z>330f) return 11; // p275 Siwa NE oasis (before airport)
   if(p.x>330f&&p.z>20f&&p.z<=330f) return 12; // p276 Dahab east coast
   if(p.x<-330f&&p.z>-20f&&p.z<=330f) return 13; // p278 Saint Catherine west mountains
   if(p.z<-330f&&p.x>=-330f&&p.x<=80f) return 14; // p279 Fayoum south oasis (before museum)
   if(p.z>370f&&p.x>=-330f&&p.x<=110f) return 15; // p280 White Desert north chalk plain
   if(p.x>322f&&p.z>-205f&&p.z<-30f) return 4; // p257 port district
   if(p.x<-330f&&p.z>-300f&&p.z<-20f) return 5; // p259 pyramids plateau
   if(p.z>360f&&p.x>120f) return 7; // p261 airport north-east
   if(p.z<-330f&&p.x>80f) return 6; // p260 museum south
   if(p.x>=0f&&p.x<78f) return 1;          // market column strip
   if(p.x<0f) return p.z<0f?0:2;           // west: shaabi / riverside
   return p.z<0f?1:3; }                    // east: market / new
 }
}
