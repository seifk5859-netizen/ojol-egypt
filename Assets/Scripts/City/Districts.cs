using UnityEngine;
namespace OjolEgypt.City {
 // Phase 211 BIG LEAP 17: the four districts get names, taglines and an
 // accent colour each, shared by the entry banner, the minimap tints /
 // labels, the gateway totems and the street-furniture paint, so the
 // player can tell where they are at a glance. Layout matches
 // CityGenerator: shaabi SW, market column + SE, riverside NW, new NE.
 public static class Districts {
  public const int Count=4;
  public static readonly string[] Names={
   "حارة النور","سوق البركة","كورنيش النيل","الحي الجديد"};
  public static readonly string[] Short={
   "الحارة","السوق","الكورنيش","الجديد"};
  public static readonly string[] Taglines={
   "الحي الشعبي — قهاوي وحارات وغسيل منشور",
   "قلب التجارة — بهارات وقماش وزحمة حلوة",
   "الحي النهري — نخل ونسيم وسمك طازة",
   "مدينة المستقبل — أبراج وكافيهات وجيم"};
  // Saturated accent per district (banner strip, totem board, map label).
  public static readonly Color[] Accent={
   new Color(.72f,.32f,.18f),  // shaabi terracotta
   new Color(.85f,.58f,.12f),  // market mustard
   new Color(.05f,.55f,.55f),  // riverside teal
   new Color(.30f,.45f,.70f)}; // new slate blue
  // Pale version for minimap block fills (roads/markers stay readable).
  public static readonly Color[] MapTint={
   new Color(.86f,.69f,.53f),
   new Color(.91f,.75f,.46f),
   new Color(.56f,.81f,.73f),
   new Color(.63f,.75f,.89f)};
  // World anchors for the minimap labels (district centres).
  public static readonly Vector2[] MapAnchor={
   new Vector2(-156f,-156f), new Vector2(39f,-117f),
   new Vector2(-156f,156f),  new Vector2(195f,156f)};
  public static int At(Vector3 p){
   if(p.x>=0f&&p.x<78f) return 1;          // market column strip
   if(p.x<0f) return p.z<0f?0:2;           // west: shaabi / riverside
   return p.z<0f?1:3; }                    // east: market / new
 }
}
