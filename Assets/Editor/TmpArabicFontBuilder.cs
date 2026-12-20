using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace OjolEgypt.EditorTools {
 // Generates dynamic-atlas TMP SDF font assets from the bundled Noto TTFs:
 //   Assets/Resources/Fonts/TMP/NotoSansArabic-Bold SDF.asset   (primary)
 //   Assets/Resources/Fonts/TMP/NotoSans-Bold SDF.asset         (Latin fallback)
 //   Assets/Resources/Fonts/TMP/NotoSansSymbols2-Regular SDF.asset (symbols fallback)
 // Run from menu OjolEgypt/Build TMP Arabic Fonts, or batchmode:
 //   Unity -batchmode -quit -projectPath . \
 //     -executeMethod OjolEgypt.EditorTools.TmpArabicFontBuilder.Build
 // NOTE: TextMeshPro 3.0 has no Arabic shaping/RTL layout. TMP text must still
 // pass through OjolEgypt.UI.ArabicShaper.Shape(...) before assignment, exactly
 // like legacy Text. The current UI uses legacy Text + OjolArabicUI-Bold.ttf;
 // these TMP assets are for a future migration, not required by the game today.
 public static class TmpArabicFontBuilder {
  const string FontDir = "Assets/Resources/Fonts";
  const string OutDir = FontDir + "/TMP";

  [MenuItem("OjolEgypt/Build TMP Arabic Fonts")]
  public static void Build() {
    Directory.CreateDirectory(OutDir);
    var arabic = MakeAsset("NotoSansArabic-Bold");
    var latin = MakeAsset("NotoSans-Bold");
    var symbols = MakeAsset("NotoSansSymbols2-Regular");
    if (arabic == null) { Debug.LogError("TMP_FONT_BUILD_FAILED: Arabic source font missing"); return; }
    arabic.fallbackFontAssetTable = new List<TMP_FontAsset>();
    if (latin != null) arabic.fallbackFontAssetTable.Add(latin);
    if (symbols != null) arabic.fallbackFontAssetTable.Add(symbols);
    EditorUtility.SetDirty(arabic);
    AssetDatabase.SaveAssets();
    AssetDatabase.Refresh();
    Debug.Log("TMP_FONT_ASSETS_CREATED " + OutDir);
  }

  static TMP_FontAsset MakeAsset(string fontName) {
    string srcPath = FontDir + "/" + fontName + ".ttf";
    var font = AssetDatabase.LoadAssetAtPath<Font>(srcPath);
    if (font == null) { Debug.LogError("TMP_FONT_BUILD_FAILED: no Font at " + srcPath); return null; }
    string outPath = OutDir + "/" + fontName + " SDF.asset";
    var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outPath);
    if (existing != null) return existing;
    // Dynamic atlas: glyphs (incl. Arabic presentation forms produced by
    // ArabicShaper) are rasterised into the SDF atlas on first use.
    var asset = TMP_FontAsset.CreateFontAsset(font);
    if (asset == null) { Debug.LogError("TMP_FONT_BUILD_FAILED: CreateFontAsset " + fontName); return null; }
    asset.name = fontName + " SDF";
    asset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
    AssetDatabase.CreateAsset(asset, outPath);
    // Material + atlas texture are sub-assets; persist them with the font asset.
    if (asset.material != null && !AssetDatabase.Contains(asset.material))
      AssetDatabase.AddObjectToAsset(asset.material, asset);
    if (asset.atlasTextures != null)
      foreach (var tex in asset.atlasTextures)
        if (tex != null && !AssetDatabase.Contains(tex))
          AssetDatabase.AddObjectToAsset(tex, asset);
    EditorUtility.SetDirty(asset);
    return asset;
  }
 }
}
