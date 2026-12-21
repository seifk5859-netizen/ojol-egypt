using System;
using System.Collections.Generic;
using System.Text;

namespace OjolEgypt.UI {
 // Arabic shaping + RTL visual ordering for legacy UnityEngine.UI.Text, which
 // renders glyphs strictly left-to-right with no complex-text layout.
 // Shape() converts logical-order Arabic to presentation forms
 // (isolated/final/initial/medial, incl. lam-alef ligatures), reverses each
 // line for RTL display, then re-reverses embedded LTR runs (Latin words,
 // European/Arabic-Indic numbers, times, decimals) so they keep their order.
 // Emoji (no glyphs in the bundled font) are mapped to text symbols or dropped.
 // Tashkeel/diacritics are stripped: legacy Text has no mark positioning.
 // Apply to EVERY string assigned to a Text component (see Bootstrap.Txt,
 // HUD, PhoneUI, Toast, QuestTextRefresher). TextMeshPro 3.0 also lacks Arabic
 // shaping, so TMP text would need Shape() too.
 public static class ArabicShaper {
  // base, isolated, final, initial, medial, dualJoining
  static readonly object[][] Table = {
   new object[]{'\u0621','\uFE80','\uFE80','\uFE80','\uFE80',false},
   new object[]{'\u0622','\uFE81','\uFE82','\uFE81','\uFE82',false},
   new object[]{'\u0623','\uFE83','\uFE84','\uFE83','\uFE84',false},
   new object[]{'\u0624','\uFE85','\uFE86','\uFE85','\uFE86',false},
   new object[]{'\u0625','\uFE87','\uFE88','\uFE87','\uFE88',false},
   new object[]{'\u0626','\uFE89','\uFE8A','\uFE8B','\uFE8C',true},
   new object[]{'\u0627','\uFE8D','\uFE8E','\uFE8D','\uFE8E',false},
   new object[]{'\u0628','\uFE8F','\uFE90','\uFE91','\uFE92',true},
   new object[]{'\u0629','\uFE93','\uFE94','\uFE93','\uFE94',false},
   new object[]{'\u062A','\uFE95','\uFE96','\uFE97','\uFE98',true},
   new object[]{'\u062B','\uFE99','\uFE9A','\uFE9B','\uFE9C',true},
   new object[]{'\u062C','\uFE9D','\uFE9E','\uFE9F','\uFEA0',true},
   new object[]{'\u062D','\uFEA1','\uFEA2','\uFEA3','\uFEA4',true},
   new object[]{'\u062E','\uFEA5','\uFEA6','\uFEA7','\uFEA8',true},
   new object[]{'\u062F','\uFEA9','\uFEAA','\uFEA9','\uFEAA',false},
   new object[]{'\u0630','\uFEAB','\uFEAC','\uFEAB','\uFEAC',false},
   new object[]{'\u0631','\uFEAD','\uFEAE','\uFEAD','\uFEAE',false},
   new object[]{'\u0632','\uFEAF','\uFEB0','\uFEAF','\uFEB0',false},
   new object[]{'\u0633','\uFEB1','\uFEB2','\uFEB3','\uFEB4',true},
   new object[]{'\u0634','\uFEB5','\uFEB6','\uFEB7','\uFEB8',true},
   new object[]{'\u0635','\uFEB9','\uFEBA','\uFEBB','\uFEBC',true},
   new object[]{'\u0636','\uFEBD','\uFEBE','\uFEBF','\uFEC0',true},
   new object[]{'\u0637','\uFEC1','\uFEC2','\uFEC3','\uFEC4',true},
   new object[]{'\u0638','\uFEC5','\uFEC6','\uFEC7','\uFEC8',true},
   new object[]{'\u0639','\uFEC9','\uFECA','\uFECB','\uFECC',true},
   new object[]{'\u063A','\uFECD','\uFECE','\uFECF','\uFED0',true},
   new object[]{'\u0641','\uFED1','\uFED2','\uFED3','\uFED4',true},
   new object[]{'\u0642','\uFED5','\uFED6','\uFED7','\uFED8',true},
   new object[]{'\u0643','\uFED9','\uFEDA','\uFEDB','\uFEDC',true},
   new object[]{'\u0644','\uFEDD','\uFEDE','\uFEDF','\uFEE0',true},
   new object[]{'\u0645','\uFEE1','\uFEE2','\uFEE3','\uFEE4',true},
   new object[]{'\u0646','\uFEE5','\uFEE6','\uFEE7','\uFEE8',true},
   new object[]{'\u0647','\uFEE9','\uFEEA','\uFEEB','\uFEEC',true},
   new object[]{'\u0648','\uFEED','\uFEEE','\uFEED','\uFEEE',false},
   new object[]{'\u0649','\uFEEF','\uFEF0','\uFBE8','\uFBE9',true},
   new object[]{'\u064A','\uFEF1','\uFEF2','\uFEF3','\uFEF4',true},
   new object[]{'\u0671','\uFB50','\uFB51','\uFB50','\uFB51',false},
   new object[]{'\u0677','\uFBDD','\uFBDD','\uFBDD','\uFBDD',false},
   new object[]{'\u0679','\uFB66','\uFB67','\uFB68','\uFB69',true},
   new object[]{'\u067A','\uFB5E','\uFB5F','\uFB60','\uFB61',true},
   new object[]{'\u067B','\uFB52','\uFB53','\uFB54','\uFB55',true},
   new object[]{'\u067E','\uFB56','\uFB57','\uFB58','\uFB59',true},
   new object[]{'\u067F','\uFB62','\uFB63','\uFB64','\uFB65',true},
   new object[]{'\u0680','\uFB5A','\uFB5B','\uFB5C','\uFB5D',true},
   new object[]{'\u0683','\uFB76','\uFB77','\uFB78','\uFB79',true},
   new object[]{'\u0684','\uFB72','\uFB73','\uFB74','\uFB75',true},
   new object[]{'\u0686','\uFB7A','\uFB7B','\uFB7C','\uFB7D',true},
   new object[]{'\u0687','\uFB7E','\uFB7F','\uFB80','\uFB81',true},
   new object[]{'\u0688','\uFB88','\uFB89','\uFB88','\uFB89',false},
   new object[]{'\u068C','\uFB84','\uFB85','\uFB84','\uFB85',false},
   new object[]{'\u068D','\uFB82','\uFB83','\uFB82','\uFB83',false},
   new object[]{'\u068E','\uFB86','\uFB87','\uFB86','\uFB87',false},
   new object[]{'\u0691','\uFB8C','\uFB8D','\uFB8C','\uFB8D',false},
   new object[]{'\u0698','\uFB8A','\uFB8B','\uFB8A','\uFB8B',false},
   new object[]{'\u06A4','\uFB6A','\uFB6B','\uFB6C','\uFB6D',true},
   new object[]{'\u06A6','\uFB6E','\uFB6F','\uFB70','\uFB71',true},
   new object[]{'\u06A9','\uFB8E','\uFB8F','\uFB90','\uFB91',true},
   new object[]{'\u06AD','\uFBD3','\uFBD4','\uFBD5','\uFBD6',true},
   new object[]{'\u06AF','\uFB92','\uFB93','\uFB94','\uFB95',true},
   new object[]{'\u06B1','\uFB9A','\uFB9B','\uFB9C','\uFB9D',true},
   new object[]{'\u06B3','\uFB96','\uFB97','\uFB98','\uFB99',true},
   new object[]{'\u06BA','\uFB9E','\uFB9F','\uFB9E','\uFB9F',false},
   new object[]{'\u06BB','\uFBA0','\uFBA1','\uFBA2','\uFBA3',true},
   new object[]{'\u06BE','\uFBAA','\uFBAB','\uFBAC','\uFBAD',true},
   new object[]{'\u06C0','\uFBA4','\uFBA5','\uFBA4','\uFBA5',false},
   new object[]{'\u06C1','\uFBA6','\uFBA7','\uFBA8','\uFBA9',true},
   new object[]{'\u06C5','\uFBE0','\uFBE1','\uFBE0','\uFBE1',false},
   new object[]{'\u06C6','\uFBD9','\uFBDA','\uFBD9','\uFBDA',false},
   new object[]{'\u06C7','\uFBD7','\uFBD8','\uFBD7','\uFBD8',false},
   new object[]{'\u06C8','\uFBDB','\uFBDC','\uFBDB','\uFBDC',false},
   new object[]{'\u06C9','\uFBE2','\uFBE3','\uFBE2','\uFBE3',false},
   new object[]{'\u06CB','\uFBDE','\uFBDF','\uFBDE','\uFBDF',false},
   new object[]{'\u06CC','\uFBFC','\uFBFD','\uFBFE','\uFBFF',true},
   new object[]{'\u06D0','\uFBE4','\uFBE5','\uFBE6','\uFBE7',true},
   new object[]{'\u06D2','\uFBAE','\uFBAF','\uFBAE','\uFBAF',false},
   new object[]{'\u06D3','\uFBB0','\uFBB1','\uFBB0','\uFBB1',false}
  };
  static readonly Dictionary<char, int> Index = BuildIndex();
  static Dictionary<char, int> BuildIndex() {
    var d = new Dictionary<char, int>();
    for (int i = 0; i < Table.Length; i++) d[(char)Table[i][0]] = i;
    return d;
  }
  // Letters that join to the previous letter but never to the next.
  static bool JoinsPrev(char c) { int i; return Index.TryGetValue(c, out i) && (bool)Table[i][5] || RightOnly.Contains(c); }
  static bool JoinsNext(char c) { int i; return (Index.TryGetValue(c, out i) && (bool)Table[i][5]) || c == 'ـ'; }
  static readonly HashSet<char> RightOnly = new HashSet<char> { '\u0622', '\u0623', '\u0624', '\u0625', '\u0627', '\u0629', '\u062F', '\u0630', '\u0631', '\u0632', '\u0648', '\u0671', '\u0688', '\u068C', '\u068D', '\u068E', '\u0691', '\u0698', '\u06BA', '\u06C0', '\u06C5', '\u06C6', '\u06C7', '\u06C8', '\u06C9', '\u06CB', '\u06D2', '\u06D3' };

  static readonly Dictionary<int, string> Emoji = new Dictionary<int, string> {
    {0x1F4F1,"☎"},{0x1F4E3,"♪"},{0x1F389,"★"},{0x1F354,"♨"},{0x1F9CD,"☺"},
    {0x1F4E6,"▣"},{0x1F6D2,"▣"},{0x1F48A,"✚"},{0x1F339,"❀"},{0x1F6CB,"⌂"},
    {0x2709,"✉"},{0x1F525,"★"},{0x2B50,"★"},{0x2764,"♥"}
  };

  static readonly Dictionary<string, string> Cache = new Dictionary<string, string>();

  public static void ClearCache(){ Cache.Clear(); }
  // p226: UI text. English mode translates (Loc) and stays LTR.
  public static string Shape(string s) {
    if (string.IsNullOrEmpty(s)) return s;
    if (Loc.English) return Loc.Translate(s);
    return ShapeArabic(s);
  }
  // p226: world signage always Arabic, both languages.
  public static string ShapeWorld(string s) {
    if (string.IsNullOrEmpty(s)) return s;
    return ShapeArabic(s);
  }
  static string ShapeArabic(string s) {
    string hit;
    if (Cache.TryGetValue(s, out hit)) return hit;
    string clean = ReplaceEmoji(s);
    string[] lines = clean.Split('\n');
    for (int i = 0; i < lines.Length; i++) lines[i] = ShapeLine(lines[i]);
    string result = string.Join("\n", lines);
    if (Cache.Count > 256) Cache.Clear();
    Cache[s] = result;
    return result;
  }

  static string ReplaceEmoji(string s) {
    var sb = new StringBuilder(s.Length);
    for (int i = 0; i < s.Length; i++) {
      char c = s[i];
      if (char.IsHighSurrogate(c) && i + 1 < s.Length && char.IsLowSurrogate(s[i + 1])) {
        int cp = char.ConvertToUtf32(c, s[i + 1]); i++;
        string rep; if (Emoji.TryGetValue(cp, out rep)) sb.Append(rep);
        continue; // unknown astral chars (emoji) have no glyph: drop
      }
      if (c == '\uFE0F' || c == '\u200D') continue; // variation selector / ZWJ
      string r;
      if (Emoji.TryGetValue(c, out r) && c > 0x2500) { sb.Append(r); continue; }
      sb.Append(c);
    }
    return sb.ToString();
  }

  static bool IsArabicLetter(char c) { return Index.ContainsKey(c) || c == 'ـ'; }
  static bool IsDiacritic(char c) {
    return (c >= '\u064B' && c <= '\u065F') || c == '\u0670' ||
           (c >= '\u06D6' && c <= '\u06ED');
  }

  static string ShapeLine(string line) {
    bool hasArabic = false;
    foreach (char c in line) if (IsArabicLetter(c)) { hasArabic = true; break; }
    if (!hasArabic) return line;

    // 1) shape in logical order
    var shaped = new List<char>(line.Length);
    for (int i = 0; i < line.Length; i++) {
      char c = line[i];
      if (IsDiacritic(c)) continue;
      if (c == '\u200C') { shaped.Add('\u0001'); continue; } // ZWNJ: join break sentinel
      if (!IsArabicLetter(c)) { shaped.Add(Mirror(c)); continue; }
      // lam-alef ligature
      if (c == 'ل' && i + 1 < line.Length && IsLamAlefSecond(line[i + 1])) {
        bool joinPrev = PrevJoins(line, i);
        shaped.Add(LamAlefForm(line[i + 1], joinPrev));
        i++; continue;
      }
      int idx;
      if (!Index.TryGetValue(c, out idx)) { shaped.Add(c); continue; } // tatweel etc.
      bool prev = PrevJoins(line, i) && JoinsPrev(c);
      bool next = NextJoins(line, i) && JoinsNext(c);
      int form = prev && next ? 4 : prev ? 2 : next ? 3 : 1; // medial/final/initial/isolated
      shaped.Add((char)Table[idx][form]);
    }
    shaped.RemoveAll(c => c == '\u0001');

    // 2) reverse whole line for RTL visual order
    shaped.Reverse();

    // 3) re-reverse embedded LTR runs (Latin / digits / times / decimals)
    int n = shaped.Count, start = -1;
    for (int i = 0; i <= n; i++) {
      bool inRun = i < n && IsLtrChar(shaped[i]);
      if (inRun && start < 0) start = i;
      if (!inRun && start >= 0) {
        int end = i; // exclusive; trim trailing connectors from run
        while (end > start && IsConnector(shaped[end - 1])) end--;
        // a +/- that followed the number in the reversed string led it logically
        if (i < n && (shaped[i] == '+' || shaped[i] == '-') && end == i &&
            HasDigit(shaped, start, end)) end = i + 1;
        if (end - start > 1) shaped.Reverse(start, end - start);
        start = -1;
      }
    }
    return new string(shaped.ToArray());
  }

  static bool PrevJoins(string s, int i) {
    for (int j = i - 1; j >= 0; j--) {
      if (IsDiacritic(s[j])) continue;
      if (s[j] == '\u200C') return false;
      return IsArabicLetter(s[j]) && JoinsNext(s[j]);
    }
    return false;
  }
  static bool NextJoins(string s, int i) {
    for (int j = i + 1; j < s.Length; j++) {
      if (IsDiacritic(s[j])) continue;
      if (s[j] == '\u200C') return false;
      return IsArabicLetter(s[j]) && JoinsPrev(s[j]);
    }
    return false;
  }
  static bool IsLamAlefSecond(char c) { return c == 'آ' || c == 'أ' || c == 'إ' || c == 'ا'; }
  static char LamAlefForm(char second, bool joinPrev) {
    switch (second) {
      case 'آ': return joinPrev ? '\uFEF6' : '\uFEF5';
      case 'أ': return joinPrev ? '\uFEF8' : '\uFEF7';
      case 'إ': return joinPrev ? '\uFEFA' : '\uFEF9';
      default:  return joinPrev ? '\uFEFC' : '\uFEFB'; // لا
    }
  }
  static char Mirror(char c) {
    switch (c) {
      case '(': return ')'; case ')': return '(';
      case '[': return ']'; case ']': return '[';
      case '{': return '}'; case '}': return '{';
      case '<': return '>'; case '>': return '<';
      case '«': return '»'; case '»': return '«';
      default: return c;
    }
  }
  static bool IsDigit(char c) {
    return (c >= '0' && c <= '9') || (c >= '٠' && c <= '٩') || (c >= '۰' && c <= '۹');
  }
  static bool IsConnector(char c) { return c == '.' || c == ',' || c == ':' || c == '/' || c == '-' || c == '_' || c == '@' || c == '#'; }
  static bool IsLtrChar(char c) {
    return IsDigit(c) || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || IsConnector(c);
  }
  static bool HasDigit(List<char> s, int a, int b) {
    for (int i = a; i < b; i++) if (IsDigit(s[i])) return true;
    return false;
  }
 }
}
