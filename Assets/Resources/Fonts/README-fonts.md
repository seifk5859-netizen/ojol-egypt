# UI fonts

- `NotoSansArabic-Bold.ttf` — original, unmodified. Copyright Google LLC.
  SIL Open Font License 1.1 (see `LICENSE-Noto-OFL.txt`).
- `NotoSans-Bold.ttf`, `NotoSansSymbols2-Regular.ttf` — original, unmodified,
  same license. Kept as TextMeshPro fallback sources (Latin / symbols).
- `OjolArabicUI-Bold.ttf` — derivative merged with fontTools from the three
  fonts above (Arabic first, so its digits win), renamed per OFL clause 3
  (no Reserved Font Name used). Same OFL 1.1 license.
  Why: legacy `UnityEngine.UI.Text` supports a single font with no fallback,
  and Noto Sans Arabic alone has no Latin, `/`, `+`, `%`, `★`, `▲`, `●`, `✓`
  glyphs that the HUD uses. The merged font covers Arabic presentation forms
  + Latin + symbols in one file. Loaded at runtime via
  `Resources.Load<Font>("Fonts/OjolArabicUI-Bold")` in `Bootstrap.Txt`.

Arabic text must pass through `OjolEgypt.UI.ArabicShaper.Shape(...)` before
assignment to any `Text` (or TMP) component — neither legacy Text nor
TextMeshPro 3.0 shapes Arabic or does RTL ordering.
- `OjolKufiDisplay.ttf` — p213 display/headings font: derivative merged
  with fontTools from Noto Kufi Arabic ExtraBold (Google, SIL OFL 1.1,
  system noto fonts) + OjolArabicUI-Bold for Latin/symbols, renamed per
  OFL clause 3. Loaded via `Bootstrap.DisplayFont` for headings/logo.
