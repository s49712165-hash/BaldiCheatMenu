using System;
using System.Collections.Generic;
using UnityEngine;

namespace OpenCodeCheats
{
    // Локализация интерфейса. Русский текст в исходниках — основной ключ;
    // для остальных языков используются словари CheatLoc.Maps.cs.
    public static partial class CheatLoc
    {
        public sealed class LanguageInfo
        {
            public readonly string Code;
            public readonly string Native;
            public readonly string EnglishName;
            public readonly bool Cjk;

            public LanguageInfo(string code, string native, string englishName, bool cjk)
            {
                Code = code;
                Native = native;
                EnglishName = englishName;
                Cjk = cjk;
            }
        }

        public const int AutoIndex = 0;
        public const int EnglishIndex = 1;
        public const int RussianIndex = 2;
        public const int UkrainianIndex = 3;
        public const int PolishIndex = 4;
        public const int CzechIndex = 5;
        public const int SlovakIndex = 6;
        public const int GermanIndex = 7;
        public const int FrenchIndex = 8;
        public const int SpanishIndex = 9;
        public const int PortugueseIndex = 10;
        public const int ItalianIndex = 11;
        public const int DutchIndex = 12;
        public const int SwedishIndex = 13;
        public const int DanishIndex = 14;
        public const int FinnishIndex = 15;
        public const int NorwegianIndex = 16;
        public const int RomanianIndex = 17;
        public const int HungarianIndex = 18;
        public const int GreekIndex = 19;
        public const int TurkishIndex = 20;
        public const int BulgarianIndex = 21;
        public const int CroatianIndex = 22;
        public const int LithuanianIndex = 23;
        public const int LatvianIndex = 24;
        public const int EstonianIndex = 25;
        public const int CatalanIndex = 26;
        public const int ChineseIndex = 27;
        public const int JapaneseIndex = 28;
        public const int KoreanIndex = 29;
        public const int IndonesianIndex = 30;
        public const int VietnameseIndex = 31;

        public static readonly LanguageInfo[] Languages = new LanguageInfo[]
        {
            new LanguageInfo("auto", "Авто", "Auto", false),
            new LanguageInfo("en", "English", "English", false),
            new LanguageInfo("ru", "Русский", "Russian", false),
            new LanguageInfo("uk", "Українська", "Ukrainian", false),
            new LanguageInfo("pl", "Polski", "Polish", false),
            new LanguageInfo("cs", "Čeština", "Czech", false),
            new LanguageInfo("sk", "Slovenčina", "Slovak", false),
            new LanguageInfo("de", "Deutsch", "German", false),
            new LanguageInfo("fr", "Français", "French", false),
            new LanguageInfo("es", "Español", "Spanish", false),
            new LanguageInfo("pt", "Português (BR)", "Portuguese", false),
            new LanguageInfo("it", "Italiano", "Italian", false),
            new LanguageInfo("nl", "Nederlands", "Dutch", false),
            new LanguageInfo("sv", "Svenska", "Swedish", false),
            new LanguageInfo("da", "Dansk", "Danish", false),
            new LanguageInfo("fi", "Suomi", "Finnish", false),
            new LanguageInfo("no", "Norsk", "Norwegian", false),
            new LanguageInfo("ro", "Română", "Romanian", false),
            new LanguageInfo("hu", "Magyar", "Hungarian", false),
            new LanguageInfo("el", "Ελληνικά", "Greek", false),
            new LanguageInfo("tr", "Türkçe", "Turkish", false),
            new LanguageInfo("bg", "Български", "Bulgarian", false),
            new LanguageInfo("hr", "Hrvatski", "Croatian", false),
            new LanguageInfo("lt", "Lietuvių", "Lithuanian", false),
            new LanguageInfo("lv", "Latviešu", "Latvian", false),
            new LanguageInfo("et", "Eesti", "Estonian", false),
            new LanguageInfo("ca", "Català", "Catalan", false),
            new LanguageInfo("zh", "中文（简体）", "Chinese (Simplified)", true),
            new LanguageInfo("ja", "日本語", "Japanese", true),
            new LanguageInfo("ko", "한국어", "Korean", true),
            new LanguageInfo("id", "Bahasa Indonesia", "Indonesian", false),
            new LanguageInfo("vi", "Tiếng Việt", "Vietnamese", false)
        };

        private static readonly Dictionary<string, string> Cache =
            new Dictionary<string, string>();
        private static readonly Dictionary<string, string> GameTextCache =
            new Dictionary<string, string>();
        private static Dictionary<string, string> englishToRussian;
        private static List<string> englishFragmentKeys;
        private static readonly Dictionary<int, Dictionary<string, string>> LoadedMaps =
            new Dictionary<int, Dictionary<string, string>>();

        private static string[] fragmentKeys;
        private static Dictionary<string, string> englishMap;
        private static int systemIndex = -1;
        private static int resolvedIndex = -1;
        private static int lastSelected = -2;

        public static bool IsEnglish
        {
            get { return ResolvedIndex == EnglishIndex; }
        }

        public static bool IsRussian
        {
            get { return ResolvedIndex == RussianIndex; }
        }

        public static bool NeedsCjkFont
        {
            get { return Languages[ResolvedIndex].Cjk; }
        }

        public static LanguageInfo Current
        {
            get { return Languages[ResolvedIndex]; }
        }

        public static LanguageInfo SystemLanguage
        {
            get { return Languages[SystemLanguageIndex]; }
        }

        public static int SystemLanguageIndex
        {
            get
            {
                if (systemIndex < 0)
                {
                    systemIndex = DetectSystemLanguage();
                }
                return systemIndex;
            }
        }

        public static int ResolvedIndex
        {
            get
            {
                int selected = CheatState.Language;
                if (resolvedIndex < 0 || selected != lastSelected)
                {
                    lastSelected = selected;
                    resolvedIndex = selected <= 0 ? SystemLanguageIndex : ClampLanguage(selected);
                }
                return resolvedIndex;
            }
        }

        public static int ClampLanguage(int index)
        {
            if (index < 0 || index >= Languages.Length)
            {
                return AutoIndex;
            }
            return index;
        }

        public static string NativeName(int index)
        {
            return Languages[ClampLanguage(index)].Native;
        }

        public static string PickerName(int index)
        {
            LanguageInfo info = Languages[ClampLanguage(index)];
            // CJK UI fonts often lack Cyrillic/Greek glyphs; use English names
            // in the picker so every entry stays readable.
            if (NeedsCjkFont && info.Code != "zh" && info.Code != "ja" && info.Code != "ko")
            {
                return info.EnglishName;
            }
            return info.Native;
        }

        public static void Reload()
        {
            Cache.Clear();
            GameTextCache.Clear();
            lastSelected = -2;
            resolvedIndex = -1;
        }

        private static string PlainDashes(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                return s;
            }
            return s.Replace('\u2014', '-').Replace('\u2013', '-');
        }

        public static string T(string ru)
        {
            if (string.IsNullOrEmpty(ru))
            {
                return ru;
            }
            int index = ResolvedIndex;
            if (index == RussianIndex)
            {
                return PlainDashes(ru);
            }

            Dictionary<string, string> map = MapFor(index);
            string hit;
            if (map != null && map.TryGetValue(ru, out hit))
            {
                return PlainDashes(hit);
            }
            if (index != EnglishIndex && English != null && English.TryGetValue(ru, out hit))
            {
                return PlainDashes(hit);
            }

            string cacheKey = index.ToString() + "|" + ru;
            if (Cache.TryGetValue(cacheKey, out hit))
            {
                return PlainDashes(hit);
            }

            string translated = ReplaceFragments(ru, map);
            if (translated == ru && index != EnglishIndex)
            {
                translated = ReplaceFragments(ru, English);
            }
            Cache[cacheKey] = translated;
            return PlainDashes(translated);
        }

        private static Dictionary<string, string> ReverseEnglish()
        {
            if (englishToRussian != null)
            {
                return englishToRussian;
            }
            englishToRussian = new Dictionary<string, string>();
            try
            {
                foreach (KeyValuePair<string, string> pair in English)
                {
                    string en = pair.Value;
                    if (string.IsNullOrEmpty(en) || string.IsNullOrEmpty(pair.Key))
                    {
                        continue;
                    }
                    if (!englishToRussian.ContainsKey(en))
                    {
                        englishToRussian[en] = pair.Key;
                    }
                }
            }
            catch (Exception)
            {
            }
            return englishToRussian;
        }

        private static List<string> ReverseFragmentKeys()
        {
            if (englishFragmentKeys != null)
            {
                return englishFragmentKeys;
            }
            englishFragmentKeys = new List<string>();
            try
            {
                foreach (string key in ReverseEnglish().Keys)
                {
                    if (key != null && key.Length >= 3)
                    {
                        englishFragmentKeys.Add(key);
                    }
                }
                englishFragmentKeys.Sort(delegate(string a, string b)
                {
                    int byLength = b.Length.CompareTo(a.Length);
                    return byLength != 0 ? byLength : string.Compare(a, b, StringComparison.Ordinal);
                });
            }
            catch (Exception)
            {
            }
            return englishFragmentKeys;
        }

        private static string ReplaceEnglishFragments(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return text;
            }
            string result = text;
            Dictionary<string, string> reverse = ReverseEnglish();
            List<string> keys = ReverseFragmentKeys();
            for (int i = 0; i < keys.Count; i++)
            {
                string en = keys[i];
                int at = result.IndexOf(en, StringComparison.OrdinalIgnoreCase);
                if (at < 0)
                {
                    continue;
                }
                string ru;
                if (!reverse.TryGetValue(en, out ru))
                {
                    continue;
                }
                string replacement = T(ru);
                int guard = 0;
                int searchFrom = 0;
                while (at >= 0 && guard < 32)
                {
                    int end = at + en.Length;
                    bool leftOk = at == 0 || !char.IsLetterOrDigit(result[at - 1]) ||
                        !char.IsLetterOrDigit(en[0]);
                    bool rightOk = end >= result.Length || !char.IsLetterOrDigit(result[end]) ||
                        !char.IsLetterOrDigit(en[en.Length - 1]);
                    if (leftOk && rightOk)
                    {
                        result = result.Substring(0, at) + replacement +
                            result.Substring(end);
                        searchFrom = at + replacement.Length;
                    }
                    else
                    {
                        searchFrom = at + 1;
                    }
                    at = searchFrom < result.Length
                        ? result.IndexOf(en, searchFrom, StringComparison.OrdinalIgnoreCase)
                        : -1;
                    guard++;
                }
            }
            return result;
        }

        // Перевод игрового текста (оригинал обычно английский, после
        // Russifier может быть русский) на выбранный язык чита.
        // Озвучку не трогаем: переводятся только видимые строки.
        public static string TranslateGameText(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return text;
            }
            int index = ResolvedIndex;
            string cacheKey = index.ToString() + "|" + text;
            string cached;
            if (GameTextCache.TryGetValue(cacheKey, out cached))
            {
                return cached;
            }
            string result;
            try
            {
                string directGame = DirectGameTranslation(text);
                if (directGame != null)
                {
                    GameTextCache[cacheKey] = PlainDashes(directGame);
                    return GameTextCache[cacheKey];
                }
                string ruKey;
                Dictionary<string, string> reverse = ReverseEnglish();
                if (reverse.TryGetValue(text, out ruKey))
                {
                    result = T(ruKey);
                }
                else if (index == RussianIndex)
                {
                    result = ReplaceEnglishFragments(text);
                }
                else
                {
                    string direct = T(text);
                    result = direct != text ? direct : ReplaceEnglishFragments(text);
                }
            }
            catch (Exception)
            {
                result = text;
            }
            result = PlainDashes(result);
            GameTextCache[cacheKey] = result;
            return result;
        }

        private static Dictionary<string, string> English
        {
            get
            {
                if (englishMap == null)
                {
                    englishMap = BuildMapEn();
                }
                return englishMap;
            }
        }

        private static Dictionary<string, string> MapFor(int index)
        {
            if (index == EnglishIndex)
            {
                return English;
            }
            if (index == RussianIndex)
            {
                return null;
            }

            Dictionary<string, string> map;
            if (LoadedMaps.TryGetValue(index, out map))
            {
                return map;
            }

            switch (index)
            {
                case UkrainianIndex: map = BuildMapUk(); break;
                case PolishIndex: map = BuildMapPl(); break;
                case CzechIndex: map = BuildMapCs(); break;
                case SlovakIndex: map = BuildMapSk(); break;
                case GermanIndex: map = BuildMapDe(); break;
                case FrenchIndex: map = BuildMapFr(); break;
                case SpanishIndex: map = BuildMapEs(); break;
                case PortugueseIndex: map = BuildMapPt(); break;
                case ItalianIndex: map = BuildMapIt(); break;
                case DutchIndex: map = BuildMapNl(); break;
                case SwedishIndex: map = BuildMapSv(); break;
                case DanishIndex: map = BuildMapDa(); break;
                case FinnishIndex: map = BuildMapFi(); break;
                case NorwegianIndex: map = BuildMapNo(); break;
                case RomanianIndex: map = BuildMapRo(); break;
                case HungarianIndex: map = BuildMapHu(); break;
                case GreekIndex: map = BuildMapEl(); break;
                case TurkishIndex: map = BuildMapTr(); break;
                case BulgarianIndex: map = BuildMapBg(); break;
                case CroatianIndex: map = BuildMapHr(); break;
                case LithuanianIndex: map = BuildMapLt(); break;
                case LatvianIndex: map = BuildMapLv(); break;
                case EstonianIndex: map = BuildMapEt(); break;
                case CatalanIndex: map = BuildMapCa(); break;
                case ChineseIndex: map = BuildMapZh(); break;
                case JapaneseIndex: map = BuildMapJa(); break;
                case KoreanIndex: map = BuildMapKo(); break;
                case IndonesianIndex: map = BuildMapId(); break;
                case VietnameseIndex: map = BuildMapVi(); break;
                default: map = English; break;
            }
            if (map == null)
            {
                map = English;
            }
            LoadedMaps[index] = map;
            return map;
        }

        private static string ReplaceFragments(string text, Dictionary<string, string> map)
        {
            if (map == null || fragmentKeys == null)
            {
                return text;
            }
            string result = text;
            for (int i = 0; i < fragmentKeys.Length; i++)
            {
                string key = fragmentKeys[i];
                if (key.Length < 2 || result.IndexOf(key, StringComparison.Ordinal) < 0)
                {
                    continue;
                }
                string value;
                if (!map.TryGetValue(key, out value))
                {
                    continue;
                }
                result = ReplaceBounded(result, key, value);
            }
            return result;
        }

        private static string ReplaceBounded(string text, string key, string value)
        {
            int start = 0;
            while (true)
            {
                int index = text.IndexOf(key, start, StringComparison.Ordinal);
                if (index < 0)
                {
                    break;
                }
                int end = index + key.Length;
                bool leftOk = index == 0 || !IsWordChar(text[index - 1]) || !IsWordChar(key[0]);
                bool rightOk = end >= text.Length || !IsWordChar(text[end]) ||
                    !IsWordChar(key[key.Length - 1]);
                if (leftOk && rightOk)
                {
                    text = text.Substring(0, index) + value + text.Substring(end);
                    start = index + value.Length;
                }
                else
                {
                    start = index + 1;
                }
            }
            return text;
        }

        private static bool IsWordChar(char c)
        {
            return char.IsLetterOrDigit(c);
        }

        private static void EnsureFragmentKeys()
        {
            if (fragmentKeys != null)
            {
                return;
            }
            List<string> keys = new List<string>(English.Keys);
            keys.Sort(delegate(string a, string b) { return b.Length.CompareTo(a.Length); });
            fragmentKeys = keys.ToArray();
        }

        private static int DetectSystemLanguage()
        {
            try
            {
                switch (Application.systemLanguage)
                {
                    case UnityEngine.SystemLanguage.English: return EnglishIndex;
                    case UnityEngine.SystemLanguage.Russian: return RussianIndex;
                    case UnityEngine.SystemLanguage.Ukrainian: return UkrainianIndex;
                    case UnityEngine.SystemLanguage.Polish: return PolishIndex;
                    case UnityEngine.SystemLanguage.Czech: return CzechIndex;
                    case UnityEngine.SystemLanguage.Slovak: return SlovakIndex;
                    case UnityEngine.SystemLanguage.German: return GermanIndex;
                    case UnityEngine.SystemLanguage.French: return FrenchIndex;
                    case UnityEngine.SystemLanguage.Spanish: return SpanishIndex;
                    case UnityEngine.SystemLanguage.Portuguese: return PortugueseIndex;
                    case UnityEngine.SystemLanguage.Italian: return ItalianIndex;
                    case UnityEngine.SystemLanguage.Dutch: return DutchIndex;
                    case UnityEngine.SystemLanguage.Swedish: return SwedishIndex;
                    case UnityEngine.SystemLanguage.Danish: return DanishIndex;
                    case UnityEngine.SystemLanguage.Finnish: return FinnishIndex;
                    case UnityEngine.SystemLanguage.Norwegian: return NorwegianIndex;
                    case UnityEngine.SystemLanguage.Romanian: return RomanianIndex;
                    case UnityEngine.SystemLanguage.Hungarian: return HungarianIndex;
                    case UnityEngine.SystemLanguage.Greek: return GreekIndex;
                    case UnityEngine.SystemLanguage.Turkish: return TurkishIndex;
                    case UnityEngine.SystemLanguage.Bulgarian: return BulgarianIndex;
                    case UnityEngine.SystemLanguage.SerboCroatian: return CroatianIndex;
                    case UnityEngine.SystemLanguage.Lithuanian: return LithuanianIndex;
                    case UnityEngine.SystemLanguage.Latvian: return LatvianIndex;
                    case UnityEngine.SystemLanguage.Estonian: return EstonianIndex;
                    case UnityEngine.SystemLanguage.Catalan: return CatalanIndex;
                    case UnityEngine.SystemLanguage.Chinese:
                    case UnityEngine.SystemLanguage.ChineseSimplified:
                    case UnityEngine.SystemLanguage.ChineseTraditional: return ChineseIndex;
                    case UnityEngine.SystemLanguage.Japanese: return JapaneseIndex;
                    case UnityEngine.SystemLanguage.Korean: return KoreanIndex;
                    case UnityEngine.SystemLanguage.Indonesian: return IndonesianIndex;
                    case UnityEngine.SystemLanguage.Vietnamese: return VietnameseIndex;
                    default: return EnglishIndex;
                }
            }
            catch (Exception)
            {
                return EnglishIndex;
            }
        }

        static CheatLoc()
        {
            EnsureFragmentKeys();
        }
    }
}
