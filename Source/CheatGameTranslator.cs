using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OpenCodeCheats
{
    // Перевод игровых текстов, кнопок и постеров на выбранный язык чита.
    // Озвучку не трогаем: speechLanguage и аудиоклипы игры не меняются.
    // Тексты в сцене (TMP и Legacy UI.Text) переводятся сканером.
    // Постеры: для EN/FR/JA используются встроенные локализованные
    // материалы игры через textureLanguage, для остальных языков
    // живые тексты всё равно переводятся сканером.
    public static class CheatGameTranslator
    {
        private static float scanAt;
        private static float posterAt;
        private static int lastLanguage = -999;

        private static readonly Dictionary<int, string> originalById = new Dictionary<int, string>();
        private static readonly Dictionary<int, Component> componentById = new Dictionary<int, Component>();
        private static readonly Dictionary<Renderer, Material> posterOriginals = new Dictionary<Renderer, Material>();
        private static readonly Dictionary<string, Texture2D> posterGeneratedTextures = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Material> posterGeneratedMaterials = new Dictionary<string, Material>();
        private static int posterGenAttempts;
        private static int posterGenSuccess;
        private static int posterCandidates;
        private static int posterMatched;
        private static Font builtinFont;
        private static readonly Dictionary<SpriteRenderer, Sprite> spriteOriginals = new Dictionary<SpriteRenderer, Sprite>();
        private static readonly Dictionary<SpriteRenderer, Sprite> spriteGenerated = new Dictionary<SpriteRenderer, Sprite>();
        private static readonly List<Texture2D> spriteTextures = new List<Texture2D>();
        private static int spriteCandidates;
        private static int spriteMatched;
        private static int spriteSkippedAtlas;
        private static int spriteSkippedOpaque;
        private static int spriteSkippedOther;
        private static readonly Dictionary<Renderer, Material> meshOriginals = new Dictionary<Renderer, Material>();
        private static readonly List<Texture2D> meshTextures = new List<Texture2D>();
        private static int meshCandidates;
        private static int meshMatched;
        private static int meshSkippedOpaque;

        private static readonly List<Type> tmpTypes = new List<Type>();
        private static readonly Dictionary<Type, PropertyInfo> tmpProperties = new Dictionary<Type, PropertyInfo>();
        private static float tmpNextSearch;
        private static Type guiTextType;
        private static PropertyInfo guiTextProperty;
        private static float guiNextSearch;
        private static bool guiUnsupported;

        public static void Update()
        {
            try
            {
                int lang = CheatLoc.ResolvedIndex;
                if (lang != lastLanguage)
                {
                    bool hadPrevious = lastLanguage != -999;
                    lastLanguage = lang;
                    ApplyTextureLanguage(lang, hadPrevious);
                    scanAt = 0f;
                }

                float now = Time.unscaledTime;
                if (now < scanAt)
                {
                    return;
                }
                scanAt = now + 0.15f;
                PruneDestroyed();
                ScanTmpTexts();
                ScanLegacyTexts();
                ScanTextMeshes();
                ScanGuiTexts();
                if (now >= posterAt)
                {
                    posterAt = now + 5f;
                    RefreshPosterMaterials(false);
                    RefreshSpriteButtons();
                    RefreshMeshButtons();
                }
            }
            catch (Exception)
            {
            }
        }

        public static string PosterAuditText()
        {
            try
            {
                EnvironmentController ec = CheatState.Ec;
                if (ec == null || ec.loadedPosters == null)
                {
                    return "posters=null";
                }
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                sb.Append("posterCount=").Append(ec.loadedPosters.Count);
                LocalizationManager loc = null;
                try { loc = Singleton<LocalizationManager>.Instance; } catch (Exception) { }
                int shown = 0;
                for (int i = 0; i < ec.loadedPosters.Count && shown < 10; i++)
                {
                    PosterObject po = ec.loadedPosters[i];
                    if (po == null)
                    {
                        continue;
                    }
                    shown++;
                    sb.Append("|P").Append(i).Append(':').Append(po.name)
                        .Append(",mats=").Append(po.material == null ? -1 : po.material.Length)
                        .Append(",base=").Append(po.baseTexture == null ? "null" : po.baseTexture.name + " " + po.baseTexture.width + "x" + po.baseTexture.height)
                        .Append(",texts=").Append(po.textData == null ? -1 : po.textData.Length);
                    if (po.textData != null)
                    {
                        for (int j = 0; j < po.textData.Length && j < 3; j++)
                        {
                            PosterTextData td = po.textData[j];
                            if (td == null)
                            {
                                continue;
                            }
                            string localized = td.textKey;
                            try
                            {
                                if (loc != null && !string.IsNullOrEmpty(td.textKey))
                                {
                                    localized = loc.GetLocalizedText(td.textKey);
                                }
                            }
                            catch (Exception)
                            {
                            }
                            sb.Append("|T").Append(j).Append(':').Append(td.textKey)
                                .Append("=>").Append(localized)
                                .Append(",pos=").Append(td.position.x).Append(',').Append(td.position.z)
                                .Append(",size=").Append(td.size.x).Append('x').Append(td.size.z)
                                .Append(",font=").Append(td.fontSize)
                                .Append(",col=").Append(td.color.ToString());
                        }
                    }
                }
                return sb.ToString();
            }
            catch (Exception ex)
            {
                return "postererr=" + ex.GetType().Name + ":" + ex.Message;
            }
        }

        public static string AuditText()
        {
            try
            {
                return "gtlang=" + lastLanguage
                    + ",gttexts=" + originalById.Count
                    + ",gtposters=" + posterOriginals.Count
                    + ",gtpostergen=" + posterGenSuccess + "/" + posterGenAttempts
                    + ",gtpostercand=" + posterCandidates
                    + ",gtpostermatch=" + posterMatched
                    + ",gtsprites=" + spriteOriginals.Count
                    + ",gtspcand=" + spriteCandidates
                    + ",gtspmatch=" + spriteMatched
                    + ",gtspatlas=" + spriteSkippedAtlas
                    + ",gtspopaque=" + spriteSkippedOpaque
                    + ",gtspother=" + spriteSkippedOther
                    + ",gtmeshcand=" + meshCandidates
                    + ",gtmeshmatch=" + meshMatched
                    + ",gtmeshopaque=" + meshSkippedOpaque
                    + ",gttmp=" + tmpTypes.Count;
            }
            catch (Exception)
            {
                return "gterr=1";
            }
        }

        private static void PruneDestroyed()
        {
            try
            {
                List<int> dead = null;
                foreach (KeyValuePair<int, Component> pair in componentById)
                {
                    if (pair.Value == null)
                    {
                        if (dead == null)
                        {
                            dead = new List<int>();
                        }
                        dead.Add(pair.Key);
                    }
                }
                if (dead != null)
                {
                    for (int i = 0; i < dead.Count; i++)
                    {
                        componentById.Remove(dead[i]);
                        originalById.Remove(dead[i]);
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private static bool HasLetter(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }
            for (int i = 0; i < text.Length; i++)
            {
                if (char.IsLetter(text[i]))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsSkipped(GameObject go)
        {
            try
            {
                if (go == null)
                {
                    return true;
                }
                if (!go.scene.IsValid())
                {
                    return true;
                }
                string name = go.name ?? "";
                return name.StartsWith("OpenCodeCheats_", StringComparison.Ordinal);
            }
            catch (Exception)
            {
                return true;
            }
        }

        private static void ApplyText(Component component, string current, Action<string> setter)
        {
            try
            {
                if (component == null || string.IsNullOrEmpty(current) || current.Length > 1000)
                {
                    return;
                }
                if (!HasLetter(current))
                {
                    return;
                }
                int id = component.GetInstanceID();
                string original;
                string translated = null;
                bool known = originalById.TryGetValue(id, out original);
                if (known)
                {
                    translated = CheatLoc.TranslateGameText(original);
                }
                if (!known || (current != original && current != translated))
                {
                    original = current;
                    originalById[id] = original;
                    componentById[id] = component;
                    translated = CheatLoc.TranslateGameText(original);
                }
                if (translated != null && current != translated)
                {
                    setter(translated);
                }
            }
            catch (Exception)
            {
            }
        }

        private static List<Type> GetTmpTypes()
        {
            if (tmpTypes.Count > 0)
            {
                return tmpTypes;
            }
            float now = Time.unscaledTime;
            if (now < tmpNextSearch)
            {
                return tmpTypes;
            }
            tmpNextSearch = now + 5f;
            try
            {
                Type baseType = null;
                Type proType = null;
                Type proUiType = null;
                Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < assemblies.Length; i++)
                {
                    Type[] types;
                    try
                    {
                        types = assemblies[i].GetTypes();
                    }
                    catch (ReflectionTypeLoadException ex)
                    {
                        types = ex.Types;
                    }
                    catch (Exception)
                    {
                        continue;
                    }
                    for (int j = 0; j < types.Length; j++)
                    {
                        Type t = types[j];
                        if (t == null)
                        {
                            continue;
                        }
                        if (t.Name == "TMP_Text")
                        {
                            baseType = t;
                        }
                        else if (t.Name == "TextMeshPro")
                        {
                            proType = t;
                        }
                        else if (t.Name == "TextMeshProUGUI")
                        {
                            proUiType = t;
                        }
                    }
                    if (proType != null && proUiType != null)
                    {
                        break;
                    }
                }
                if (proType != null)
                {
                    tmpTypes.Add(proType);
                }
                if (proUiType != null)
                {
                    tmpTypes.Add(proUiType);
                }
                if (tmpTypes.Count == 0 && baseType != null)
                {
                    tmpTypes.Add(baseType);
                }
                for (int i = 0; i < tmpTypes.Count; i++)
                {
                    PropertyInfo prop = tmpTypes[i].GetProperty("text",
                        BindingFlags.Instance | BindingFlags.Public);
                    if (prop != null)
                    {
                        tmpProperties[tmpTypes[i]] = prop;
                    }
                }
            }
            catch (Exception)
            {
            }
            return tmpTypes;
        }

        private static void ScanTmpTexts()
        {
            try
            {
                List<Type> types = GetTmpTypes();
                for (int t = 0; t < types.Count; t++)
                {
                    Type type = types[t];
                    PropertyInfo prop;
                    if (!tmpProperties.TryGetValue(type, out prop) || prop == null)
                    {
                        continue;
                    }
                    UnityEngine.Object[] objects = Resources.FindObjectsOfTypeAll(type);
                    for (int i = 0; i < objects.Length; i++)
                    {
                        Component component = objects[i] as Component;
                        if (component == null || IsSkipped(component.gameObject))
                        {
                            continue;
                        }
                        string current = prop.GetValue(component, null) as string;
                        if (string.IsNullOrEmpty(current))
                        {
                            continue;
                        }
                        Component captured = component;
                        PropertyInfo capturedProp = prop;
                        ApplyText(captured, current, delegate(string translated)
                        {
                            capturedProp.SetValue(captured, translated, null);
                        });
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private static void ScanLegacyTexts()
        {
            try
            {
                Text[] texts = Resources.FindObjectsOfTypeAll<Text>();
                for (int i = 0; i < texts.Length; i++)
                {
                    Text text = texts[i];
                    if (text == null || IsSkipped(text.gameObject))
                    {
                        continue;
                    }
                    string current = text.text;
                    if (string.IsNullOrEmpty(current))
                    {
                        continue;
                    }
                    Text captured = text;
                    ApplyText(captured, current, delegate(string translated)
                    {
                        captured.text = translated;
                    });
                }
            }
            catch (Exception)
            {
            }
        }

        private static void ScanTextMeshes()
        {
            try
            {
                TextMesh[] meshes = Resources.FindObjectsOfTypeAll<TextMesh>();
                for (int i = 0; i < meshes.Length; i++)
                {
                    TextMesh mesh = meshes[i];
                    if (mesh == null || IsSkipped(mesh.gameObject))
                    {
                        continue;
                    }
                    string current = mesh.text;
                    if (string.IsNullOrEmpty(current))
                    {
                        continue;
                    }
                    TextMesh captured = mesh;
                    ApplyText(captured, current, delegate(string translated)
                    {
                        captured.text = translated;
                    });
                }
            }
            catch (Exception)
            {
            }
        }

        private static void ScanGuiTexts()
        {
            if (guiUnsupported)
            {
                return;
            }
            try
            {
                if (guiTextType == null)
                {
                    float now = Time.unscaledTime;
                    if (now < guiNextSearch)
                    {
                        return;
                    }
                    guiNextSearch = now + 5f;
                    Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
                    for (int i = 0; i < assemblies.Length && guiTextType == null; i++)
                    {
                        Type[] types;
                        try
                        {
                            types = assemblies[i].GetTypes();
                        }
                        catch (ReflectionTypeLoadException ex)
                        {
                            types = ex.Types;
                        }
                        catch (Exception)
                        {
                            continue;
                        }
                        for (int j = 0; j < types.Length; j++)
                        {
                            if (types[j] != null && types[j].Name == "GUIText")
                            {
                                guiTextType = types[j];
                                break;
                            }
                        }
                    }
                    if (guiTextType != null &&
                        !typeof(UnityEngine.Object).IsAssignableFrom(guiTextType))
                    {
                        guiUnsupported = true;
                        guiTextType = null;
                        guiTextProperty = null;
                        return;
                    }
                    if (guiTextType != null)
                    {
                        guiTextProperty = guiTextType.GetProperty("text",
                            BindingFlags.Instance | BindingFlags.Public);
                    }
                    if (guiTextType == null || guiTextProperty == null)
                    {
                        return;
                    }
                }
                UnityEngine.Object[] objects = Resources.FindObjectsOfTypeAll(guiTextType);
                for (int i = 0; i < objects.Length; i++)
                {
                    Component component = objects[i] as Component;
                    if (component == null || IsSkipped(component.gameObject))
                    {
                        continue;
                    }
                    string current = guiTextProperty.GetValue(component, null) as string;
                    if (string.IsNullOrEmpty(current))
                    {
                        continue;
                    }
                    Component captured = component;
                    ApplyText(captured, current, delegate(string translated)
                    {
                        guiTextProperty.SetValue(captured, translated, null);
                    });
                }
            }
            catch (Exception)
            {
            }
        }

        private static void ApplyTextureLanguage(int cheatLanguage, bool restoreFirst)
        {
            Language gameLanguage = Language.English;
            try
            {
                if (cheatLanguage == CheatLoc.FrenchIndex)
                {
                    gameLanguage = Language.French;
                }
                else if (cheatLanguage == CheatLoc.JapaneseIndex)
                {
                    gameLanguage = Language.Japanese;
                }
            }
            catch (Exception)
            {
            }
            try
            {
                PlayerFileManager pfm = Singleton<PlayerFileManager>.Instance;
                if (pfm != null)
                {
                    pfm.textureLanguage = gameLanguage;
                }
            }
            catch (Exception)
            {
            }
            try
            {
                LocalizationManager loc = Singleton<LocalizationManager>.Instance;
                if (loc != null)
                {
                    loc.UpdateCurrentTextureLanguage(gameLanguage);
                }
            }
            catch (Exception)
            {
            }
            if (restoreFirst)
            {
                RestorePosterMaterials();
                RestoreMeshButtons();
                RestoreSpriteButtons();
            }
            RefreshPosterMaterials(false);
            RefreshSpriteButtons();
            RefreshMeshButtons();
        }

        private static void RestorePosterMaterials()
        {
            try
            {
                foreach (KeyValuePair<Renderer, Material> pair in posterOriginals)
                {
                    try
                    {
                        if (pair.Key != null && pair.Value != null)
                        {
                            pair.Key.sharedMaterial = pair.Value;
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
                posterOriginals.Clear();
                foreach (KeyValuePair<string, Texture2D> pair in posterGeneratedTextures)
                {
                    try
                    {
                        if (pair.Value != null)
                        {
                            UnityEngine.Object.Destroy(pair.Value);
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
                posterGeneratedTextures.Clear();
                foreach (KeyValuePair<string, Material> pair in posterGeneratedMaterials)
                {
                    try
                    {
                        if (pair.Value != null)
                        {
                            UnityEngine.Object.Destroy(pair.Value);
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
                posterGeneratedMaterials.Clear();
            }
            catch (Exception)
            {
            }
        }

        private static bool PixelFontSupported(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }
            for (int i = 0; i < text.Length; i++)
            {
                char c = char.ToUpperInvariant(text[i]);
                bool ok = (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') ||
                    c == ' ' || c == '.' || c == ',' || c == '!' || c == '?' ||
                    c == '-' || c == '+' || c == ':' || c == '=' || c == '/' ||
                    c == '_' || c == '(' || c == ')' || c == '*' || c == '%' ||
                    c == '\'' || c == '#';
                if (!ok)
                {
                    return false;
                }
            }
            return true;
        }

        private static string SpriteButtonSourceWord(GameObject go, Sprite sprite)
        {
            string[] candidates = new string[]
            {
                go != null ? go.name : null,
                sprite != null ? sprite.name : null
            };
            string[] words = new string[] { "Play", "Options", "About", "Quit", "Exit", "Continue", "Settings", "Controls", "Back", "Delete", "Resume" };
            string[] sources = new string[] { "Play", "Settings", "About", "Quit", "Exit", "Continue", "Settings", "Controls", "Back", "Delete", "Resume" };
            for (int i = 0; i < candidates.Length; i++)
            {
                string candidate = candidates[i];
                if (string.IsNullOrEmpty(candidate))
                {
                    continue;
                }
                for (int j = 0; j < words.Length; j++)
                {
                    if (candidate.IndexOf(words[j], StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return sources[j];
                    }
                }
            }
            return null;
        }

        private static void RestoreSpriteButtons()
        {
            try
            {
                foreach (KeyValuePair<SpriteRenderer, Sprite> pair in spriteOriginals)
                {
                    try
                    {
                        if (pair.Key != null && pair.Value != null)
                        {
                            pair.Key.sprite = pair.Value;
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
                spriteOriginals.Clear();
                spriteGenerated.Clear();
                for (int i = 0; i < spriteTextures.Count; i++)
                {
                    try
                    {
                        if (spriteTextures[i] != null)
                        {
                            UnityEngine.Object.Destroy(spriteTextures[i]);
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
                spriteTextures.Clear();
            }
            catch (Exception)
            {
            }
        }

        private static void RefreshSpriteButtons()
        {
            try
            {
                string sceneName = "";
                try { sceneName = SceneManager.GetActiveScene().name ?? ""; } catch (Exception) { }
                if (!string.Equals(sceneName, "MainMenu", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
                spriteCandidates = 0;
                spriteMatched = 0;
                spriteSkippedAtlas = 0;
                spriteSkippedOpaque = 0;
                spriteSkippedOther = 0;
                SpriteRenderer[] renderers = Resources.FindObjectsOfTypeAll<SpriteRenderer>();
                for (int i = 0; i < renderers.Length; i++)
                {
                    SpriteRenderer renderer = renderers[i];
                    if (renderer == null || renderer.gameObject == null ||
                        !renderer.gameObject.scene.IsValid())
                    {
                        spriteSkippedOther++;
                        continue;
                    }
                    spriteCandidates++;
                    Sprite generated;
                    if (spriteGenerated.TryGetValue(renderer, out generated) &&
                        renderer.sprite == generated)
                    {
                        continue;
                    }
                    Sprite original = renderer.sprite;
                    Sprite storedOriginal;
                    if (spriteOriginals.TryGetValue(renderer, out storedOriginal))
                    {
                        original = storedOriginal;
                    }
                    if (original == null || original.texture == null)
                    {
                        spriteSkippedOther++;
                        continue;
                    }
                    string sourceWord = MajorSpriteButtonSourceWord(renderer.gameObject, original);
                    if (sourceWord == null)
                    {
                        continue;
                    }
                    spriteMatched++;
                    string translated = CheatLoc.TranslateGameText(sourceWord);
                    if (string.IsNullOrEmpty(translated) || !PixelFontSupported(translated))
                    {
                        continue;
                    }
                    Texture2D src = original.texture;
                    Rect rect = original.rect;
                    bool fullRect = rect.x <= 0.5f && rect.y <= 0.5f &&
                        rect.width >= src.width - 0.5f && rect.height >= src.height - 0.5f;
                    if (!fullRect)
                    {
                        spriteSkippedAtlas++;
                        continue;
                    }
                    int w = src.width;
                    int h = src.height;
                    if (w < 8 || h < 8 || w > 1024 || h > 1024)
                    {
                        continue;
                    }
                    Color32[] px = src.GetPixels32();
                    if (px == null || px.Length != w * h)
                    {
                        continue;
                    }
                    long sumR = 0;
                    long sumG = 0;
                    long sumB = 0;
                    int opaque = 0;
                    for (int p = 0; p < px.Length; p++)
                    {
                        if (px[p].a > 10)
                        {
                            opaque++;
                            sumR += px[p].r;
                            sumG += px[p].g;
                            sumB += px[p].b;
                        }
                    }
                    if (opaque == 0 || opaque > px.Length / 2)
                    {
                        spriteSkippedOpaque++;
                        continue;
                    }
                    Color32 tint = new Color32(
                        (byte)(sumR / opaque), (byte)(sumG / opaque), (byte)(sumB / opaque), 255);
                    for (int p = 0; p < px.Length; p++)
                    {
                        px[p] = new Color32(0, 0, 0, 0);
                    }
                    string drawText = translated.ToUpperInvariant();
                    int scale = 1;
                    while (scale < 40 &&
                        PixelFont.Measure(drawText, scale + 1) <= w - 4 &&
                        7 * (scale + 1) <= h - 4)
                    {
                        scale++;
                    }
                    int tw = PixelFont.Measure(drawText, scale);
                    int th = 7 * scale;
                    if (tw > w || th > h)
                    {
                        continue;
                    }
                    PixelFont.Draw(px, w, h, drawText, tint, (w - tw) / 2, (h - th) / 2, scale, false);
                    Color32[] flipped = new Color32[px.Length];
                    for (int y = 0; y < h; y++)
                    {
                        int srcRow = y * w;
                        int dstRow = (h - 1 - y) * w;
                        for (int x = 0; x < w; x++)
                        {
                            flipped[dstRow + x] = px[srcRow + x];
                        }
                    }
                    Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                    tex.hideFlags = HideFlags.HideAndDontSave;
                    tex.filterMode = FilterMode.Point;
                    tex.wrapMode = TextureWrapMode.Clamp;
                    tex.SetPixels32(flipped);
                    tex.Apply(false, false);
                    spriteTextures.Add(tex);
                    Sprite replacement = Sprite.Create(tex, rect, original.pivot,
                        original.pixelsPerUnit, 0, SpriteMeshType.FullRect, original.border);
                    if (!spriteOriginals.ContainsKey(renderer))
                    {
                        spriteOriginals[renderer] = original;
                    }
                    spriteGenerated[renderer] = replacement;
                    renderer.sprite = replacement;
                }
            }
            catch (Exception)
            {
            }
        }

        private static string MajorSpriteButtonSourceWord(GameObject go, Sprite sprite)
        {
            return SpriteButtonSourceWord(go, sprite);
        }

        private static void RestoreMeshButtons()
        {
            try
            {
                foreach (KeyValuePair<Renderer, Material> pair in meshOriginals)
                {
                    try
                    {
                        if (pair.Key != null && pair.Value != null)
                        {
                            pair.Key.sharedMaterial = pair.Value;
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
                meshOriginals.Clear();
                for (int i = 0; i < meshTextures.Count; i++)
                {
                    try
                    {
                        if (meshTextures[i] != null)
                        {
                            UnityEngine.Object.Destroy(meshTextures[i]);
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
                meshTextures.Clear();
            }
            catch (Exception)
            {
            }
        }

        private static void RefreshMeshButtons()
        {
            try
            {
                string sceneName = "";
                try { sceneName = SceneManager.GetActiveScene().name ?? ""; } catch (Exception) { }
                if (!string.Equals(sceneName, "MainMenu", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
                meshCandidates = 0;
                meshMatched = 0;
                meshSkippedOpaque = 0;
                MeshRenderer[] renderers = Resources.FindObjectsOfTypeAll<MeshRenderer>();
                for (int i = 0; i < renderers.Length; i++)
                {
                    MeshRenderer renderer = renderers[i];
                    if (renderer == null || renderer.gameObject == null ||
                        !renderer.gameObject.scene.IsValid() ||
                        !renderer.gameObject.activeInHierarchy)
                    {
                        continue;
                    }
                    meshCandidates++;
                    if (meshOriginals.ContainsKey(renderer))
                    {
                        continue;
                    }
                    string sourceWord = SpriteButtonSourceWord(renderer.gameObject, null);
                    if (sourceWord == null)
                    {
                        continue;
                    }
                    string translated = CheatLoc.TranslateGameText(sourceWord);
                    if (string.IsNullOrEmpty(translated) || !PixelFontSupported(translated))
                    {
                        continue;
                    }
                    Material mat = renderer.sharedMaterial;
                    if (mat == null || !mat.HasProperty("_MainTex"))
                    {
                        continue;
                    }
                    Texture2D src = mat.mainTexture as Texture2D;
                    if (src == null)
                    {
                        continue;
                    }
                    int w = src.width;
                    int h = src.height;
                    if (w < 8 || h < 8 || w > 1024 || h > 1024)
                    {
                        continue;
                    }
                    Color32[] px = src.GetPixels32();
                    if (px == null || px.Length != w * h)
                    {
                        continue;
                    }
                    long sumR = 0;
                    long sumG = 0;
                    long sumB = 0;
                    int opaque = 0;
                    for (int p = 0; p < px.Length; p++)
                    {
                        if (px[p].a > 10)
                        {
                            opaque++;
                            sumR += px[p].r;
                            sumG += px[p].g;
                            sumB += px[p].b;
                        }
                    }
                    if (opaque == 0 || opaque > px.Length / 2)
                    {
                        meshSkippedOpaque++;
                        continue;
                    }
                    Color32 tint = new Color32(
                        (byte)(sumR / opaque), (byte)(sumG / opaque), (byte)(sumB / opaque), 255);
                    for (int p = 0; p < px.Length; p++)
                    {
                        px[p] = new Color32(0, 0, 0, 0);
                    }
                    string drawText = translated.ToUpperInvariant();
                    int scale = 1;
                    while (scale < 40 &&
                        PixelFont.Measure(drawText, scale + 1) <= w - 4 &&
                        7 * (scale + 1) <= h - 4)
                    {
                        scale++;
                    }
                    int tw = PixelFont.Measure(drawText, scale);
                    int th = 7 * scale;
                    if (tw > w || th > h)
                    {
                        continue;
                    }
                    PixelFont.Draw(px, w, h, drawText, tint, (w - tw) / 2, (h - th) / 2, scale, false);
                    Color32[] flipped = new Color32[px.Length];
                    for (int y = 0; y < h; y++)
                    {
                        int srcRow = y * w;
                        int dstRow = (h - 1 - y) * w;
                        for (int x = 0; x < w; x++)
                        {
                            flipped[dstRow + x] = px[srcRow + x];
                        }
                    }
                    Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                    tex.hideFlags = HideFlags.HideAndDontSave;
                    tex.filterMode = FilterMode.Point;
                    tex.wrapMode = TextureWrapMode.Clamp;
                    tex.SetPixels32(flipped);
                    tex.Apply(false, false);
                    meshTextures.Add(tex);
                    Material clone = new Material(mat);
                    clone.hideFlags = HideFlags.HideAndDontSave;
                    clone.mainTexture = tex;
                    meshOriginals[renderer] = mat;
                    meshMatched++;
                    renderer.sharedMaterial = clone;
                }
            }
            catch (Exception)
            {
            }
        }

        private static Font GetPosterFont()
        {
            try
            {
                Font shared = CheatUI.TextFont;
                if (shared != null)
                {
                    return shared;
                }
            }
            catch (Exception)
            {
            }
            if (builtinFont != null)
            {
                return builtinFont;
            }
            try
            {
                builtinFont = Font.CreateDynamicFontFromOSFont("Arial", 13);
            }
            catch (Exception)
            {
                builtinFont = null;
            }
            return builtinFont;
        }

        private static string StripSimpleTags(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return text;
            }
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            bool inTag = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '<')
                {
                    inTag = true;
                    continue;
                }
                if (c == '>')
                {
                    inTag = false;
                    continue;
                }
                if (!inTag)
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        private static float MeasureWithFont(Font font, string text, int fontSize)
        {
            float width = 0f;
            if (font == null || string.IsNullOrEmpty(text))
            {
                return width;
            }
            for (int i = 0; i < text.Length; i++)
            {
                CharacterInfo info;
                if (font.GetCharacterInfo(text[i], out info, fontSize, FontStyle.Normal))
                {
                    width += info.advance;
                }
                else
                {
                    width += fontSize * 0.5f;
                }
            }
            return width;
        }

        private static List<string> WrapWithFont(Font font, string text, int fontSize, int maxWidth)
        {
            List<string> lines = new List<string>();
            if (font == null || string.IsNullOrEmpty(text))
            {
                return lines;
            }
            string[] words = text.Replace('\n', ' ').Replace('\r', ' ').Split(' ');
            string current = "";
            for (int i = 0; i < words.Length; i++)
            {
                string word = words[i];
                if (word.Length == 0)
                {
                    continue;
                }
                while (word.Length > 0 && MeasureWithFont(font, word, fontSize) > maxWidth)
                {
                    int take = 1;
                    while (take < word.Length &&
                        MeasureWithFont(font, word.Substring(0, take + 1), fontSize) <= maxWidth)
                    {
                        take++;
                    }
                    if (current.Length > 0)
                    {
                        lines.Add(current);
                        current = "";
                    }
                    lines.Add(word.Substring(0, take));
                    word = word.Substring(take);
                }
                if (word.Length == 0)
                {
                    continue;
                }
                string candidate = current.Length == 0 ? word : current + " " + word;
                if (MeasureWithFont(font, candidate, fontSize) <= maxWidth)
                {
                    current = candidate;
                }
                else
                {
                    if (current.Length > 0)
                    {
                        lines.Add(current);
                    }
                    current = word;
                }
            }
            if (current.Length > 0)
            {
                lines.Add(current);
            }
            return lines;
        }

        private static bool DrawFontTextIntoRect(Color32[] img, int imgW, int imgH,
            string text, int rectX, int rectYTop, int rectW, int rectH,
            Color textColor, int preferredSize, string alignment)
        {
            try
            {
                Font font = GetPosterFont();
                if (font == null || string.IsNullOrEmpty(text))
                {
                    return false;
                }
                string clean = StripSimpleTags(text);
                int fontSize = preferredSize;
                if (fontSize < 6) fontSize = 6;
                if (fontSize > 72) fontSize = 72;
                List<string> lines = null;
                for (int attempt = 0; attempt < 12; attempt++)
                {
                    lines = WrapWithFont(font, clean, fontSize, rectW);
                    float totalH = lines.Count * fontSize * 1.25f;
                    if (totalH <= rectH + fontSize * 0.5f)
                    {
                        break;
                    }
                    fontSize -= 2;
                    if (fontSize < 6)
                    {
                        fontSize = 6;
                        lines = WrapWithFont(font, clean, fontSize, rectW);
                        break;
                    }
                }
                if (lines == null || lines.Count == 0)
                {
                    return false;
                }
                try { font.RequestCharactersInTexture(clean, fontSize, FontStyle.Normal); } catch (Exception) { }
                Texture2D atlasTex = font.material != null ? font.material.mainTexture as Texture2D : null;
                if (atlasTex == null)
                {
                    return false;
                }
                Color32[] atlas = atlasTex.GetPixels32();
                if (atlas == null || atlas.Length != atlasTex.width * atlasTex.height)
                {
                    return false;
                }
                int aw = atlasTex.width;
                int ah = atlasTex.height;
                Color32 col32 = new Color32(
                    (byte)Mathf.Clamp(textColor.r * 255f, 0f, 255f),
                    (byte)Mathf.Clamp(textColor.g * 255f, 0f, 255f),
                    (byte)Mathf.Clamp(textColor.b * 255f, 0f, 255f),
                    (byte)Mathf.Clamp(textColor.a * 255f, 0f, 255f));
                float lineH = fontSize * 1.25f;
                for (int li = 0; li < lines.Count; li++)
                {
                    string line = lines[li];
                    float lineW = MeasureWithFont(font, line, fontSize);
                    float penX;
                    if (alignment != null && alignment.IndexOf("Left", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        penX = rectX;
                    }
                    else if (alignment != null && alignment.IndexOf("Right", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        penX = rectX + rectW - lineW;
                    }
                    else
                    {
                        penX = rectX + (rectW - lineW) * 0.5f;
                    }
                    float baselineYTop = rectYTop + li * lineH + fontSize * 0.85f;
                    for (int ciIndex = 0; ciIndex < line.Length; ciIndex++)
                    {
                        char ch = line[ciIndex];
                        CharacterInfo info;
                        if (!font.GetCharacterInfo(ch, out info, fontSize, FontStyle.Normal))
                        {
                            penX += fontSize * 0.5f;
                            continue;
                        }
                        int srcW = Mathf.RoundToInt((info.uvBottomRight.x - info.uvTopLeft.x) * aw);
                        int srcH = Mathf.RoundToInt((info.uvTopLeft.y - info.uvBottomRight.y) * ah);
                        int srcX = Mathf.RoundToInt(info.uvTopLeft.x * aw);
                        int srcYTop = Mathf.RoundToInt((1f - info.uvTopLeft.y) * ah);
                        int destX = Mathf.RoundToInt(penX + info.bearing);
                        int destY = Mathf.RoundToInt(baselineYTop - info.maxY);
                        for (int gy = 0; gy < srcH; gy++)
                        {
                            int ay = srcYTop + gy;
                            int dy = destY + gy;
                            if (ay < 0 || ay >= ah || dy < rectYTop || dy >= rectYTop + rectH || dy < 0 || dy >= imgH)
                            {
                                continue;
                            }
                            int srcRowBottom = ah - 1 - ay;
                            for (int gx = 0; gx < srcW; gx++)
                            {
                                int ax = srcX + gx;
                                int dx = destX + gx;
                                if (ax < 0 || ax >= aw || dx < rectX || dx >= rectX + rectW || dx < 0 || dx >= imgW)
                                {
                                    continue;
                                }
                                Color32 ac = atlas[srcRowBottom * aw + ax];
                                if (ac.a < 8)
                                {
                                    continue;
                                }
                                float ta = ac.a / 255f;
                                int idx = dy * imgW + dx;
                                Color32 bgc = img[idx];
                                img[idx] = new Color32(
                                    (byte)(col32.r * ta + bgc.r * (1f - ta)),
                                    (byte)(col32.g * ta + bgc.g * (1f - ta)),
                                    (byte)(col32.b * ta + bgc.b * (1f - ta)),
                                    255);
                            }
                        }
                        penX += info.advance;
                    }
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static Color32 SampleRectBorder(Color32[] img, int w, int h,
            int rx, int ryTop, int rw, int rh)
        {
            long sumR = 0;
            long sumG = 0;
            long sumB = 0;
            int count = 0;
            int[] rows = new int[] { ryTop - 2, ryTop - 1, ryTop + rh, ryTop + rh + 1 };
            for (int r = 0; r < rows.Length; r++)
            {
                int y = rows[r];
                if (y < 0 || y >= h)
                {
                    continue;
                }
                for (int x = rx; x < rx + rw; x += 4)
                {
                    if (x < 0 || x >= w)
                    {
                        continue;
                    }
                    Color32 c = img[y * w + x];
                    sumR += c.r;
                    sumG += c.g;
                    sumB += c.b;
                    count++;
                }
            }
            int[] cols = new int[] { rx - 2, rx - 1, rx + rw, rx + rw + 1 };
            for (int c = 0; c < cols.Length; c++)
            {
                int x = cols[c];
                if (x < 0 || x >= w)
                {
                    continue;
                }
                for (int y = ryTop; y < ryTop + rh; y += 4)
                {
                    if (y < 0 || y >= h)
                    {
                        continue;
                    }
                    Color32 col = img[y * w + x];
                    sumR += col.r;
                    sumG += col.g;
                    sumB += col.b;
                    count++;
                }
            }
            if (count == 0)
            {
                return new Color32(255, 255, 255, 255);
            }
            return new Color32((byte)(sumR / count), (byte)(sumG / count), (byte)(sumB / count), 255);
        }

        private static Texture2D MakeLocalizedPosterTexture(Texture2D src, PosterObject po)
        {
            try
            {
                if (src == null || po == null || po.textData == null || po.textData.Length == 0)
                {
                    return null;
                }
                int w = src.width;
                int h = src.height;
                Color32[] srcPx = src.GetPixels32();
                if (srcPx == null || srcPx.Length != w * h)
                {
                    return null;
                }
                Color32[] img = new Color32[w * h];
                for (int yTop = 0; yTop < h; yTop++)
                {
                    int srcRow = h - 1 - yTop;
                    for (int x = 0; x < w; x++)
                    {
                        img[yTop * w + x] = srcPx[srcRow * w + x];
                    }
                }
                LocalizationManager loc = null;
                try { loc = Singleton<LocalizationManager>.Instance; } catch (Exception) { }
                bool changed = false;
                for (int i = 0; i < po.textData.Length; i++)
                {
                    PosterTextData td = po.textData[i];
                    if (td == null || td.size.x <= 0 || td.size.z <= 0)
                    {
                        continue;
                    }
                    string source = td.textKey;
                    try
                    {
                        if (loc != null && !string.IsNullOrEmpty(td.textKey))
                        {
                            source = loc.GetLocalizedText(td.textKey);
                        }
                    }
                    catch (Exception)
                    {
                    }
                    if (string.IsNullOrEmpty(source))
                    {
                        continue;
                    }
                    string translated = CheatLoc.TranslateGameText(source);
                    if (string.IsNullOrEmpty(translated) || translated == source)
                    {
                        continue;
                    }
                    int rx = Mathf.Clamp(td.position.x, 0, w - 1);
                    int ryTop = Mathf.Clamp(td.position.z, 0, h - 1);
                    int rw = Mathf.Min(td.size.x, w - rx);
                    int rh = Mathf.Min(td.size.z, h - ryTop);
                    if (rw < 4 || rh < 4)
                    {
                        continue;
                    }
                    Color32 bg = SampleRectBorder(img, w, h, rx, ryTop, rw, rh);
                    for (int y = ryTop; y < ryTop + rh; y++)
                    {
                        for (int x = rx; x < rx + rw; x++)
                        {
                            img[y * w + x] = bg;
                        }
                    }
                    string alignment = "Center";
                    try
                    {
                        FieldInfo alignField = typeof(PosterTextData).GetField("alignment",
                            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        object alignValue = alignField == null ? null : alignField.GetValue(td);
                        if (alignValue != null)
                        {
                            alignment = alignValue.ToString();
                        }
                    }
                    catch (Exception)
                    {
                    }
                    if (DrawFontTextIntoRect(img, w, h, translated, rx, ryTop, rw, rh,
                        td.color, td.fontSize, alignment))
                    {
                        changed = true;
                    }
                }
                if (!changed)
                {
                    return null;
                }
                Color32[] outPx = new Color32[w * h];
                for (int yTop = 0; yTop < h; yTop++)
                {
                    int dstRow = h - 1 - yTop;
                    for (int x = 0; x < w; x++)
                    {
                        outPx[dstRow * w + x] = img[yTop * w + x];
                    }
                }
                Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                tex.hideFlags = HideFlags.HideAndDontSave;
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.SetPixels32(outPx);
                tex.Apply(false, false);
                return tex;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Material GetLocalizedPosterMaterial(PosterObject po, int index)
        {
            Material gameLoc = null;
            try
            {
                gameLoc = po.GetMaterial(index);
            }
            catch (Exception)
            {
            }
            try
            {
                int lang = CheatLoc.ResolvedIndex;
                if (lang == CheatLoc.FrenchIndex || lang == CheatLoc.JapaneseIndex ||
                    lang == CheatLoc.EnglishIndex)
                {
                    return gameLoc;
                }
                string key = (po.name ?? "") + "|" + index + "|" + lang;
                Material cached;
                if (posterGeneratedMaterials.TryGetValue(key, out cached))
                {
                    return cached;
                }
                Material baseMat = po.material != null && index >= 0 && index < po.material.Length
                    ? po.material[index]
                    : gameLoc;
                if (baseMat == null)
                {
                    return gameLoc;
                }
                Texture2D src = baseMat.mainTexture as Texture2D;
                if (src == null)
                {
                    return gameLoc;
                }
                posterGenAttempts++;
                Texture2D tex = MakeLocalizedPosterTexture(src, po);
                if (tex == null)
                {
                    return gameLoc;
                }
                posterGenSuccess++;
                Material clone = new Material(baseMat);
                clone.hideFlags = HideFlags.HideAndDontSave;
                clone.mainTexture = tex;
                posterGeneratedTextures[key] = tex;
                posterGeneratedMaterials[key] = clone;
                return clone;
            }
            catch (Exception)
            {
                return gameLoc;
            }
        }

        private static void RefreshPosterMaterials(bool restoreFirst)
        {
            try
            {
                if (restoreFirst)
                {
                    RestorePosterMaterials();
                }
                EnvironmentController ec = CheatState.Ec;
                if (ec == null || ec.loadedPosters == null)
                {
                    return;
                }
                posterCandidates = 0;
                posterMatched = 0;
                Dictionary<Material, PosterObject> byMaterial = new Dictionary<Material, PosterObject>();
                Dictionary<Material, int> byIndex = new Dictionary<Material, int>();
                Dictionary<Texture, PosterObject> byTexture = new Dictionary<Texture, PosterObject>();
                Dictionary<Texture, int> byTextureIndex = new Dictionary<Texture, int>();
                Dictionary<string, PosterObject> byTextureName = new Dictionary<string, PosterObject>();
                Dictionary<string, int> byTextureNameIndex = new Dictionary<string, int>();
                for (int i = 0; i < ec.loadedPosters.Count; i++)
                {
                    PosterObject po = ec.loadedPosters[i];
                    if (po == null)
                    {
                        continue;
                    }
                    if (po.baseTexture != null && !byTexture.ContainsKey(po.baseTexture))
                    {
                        byTexture[po.baseTexture] = po;
                        byTextureIndex[po.baseTexture] = 0;
                    }
                    if (po.baseTexture != null && !string.IsNullOrEmpty(po.baseTexture.name) &&
                        !byTextureName.ContainsKey(po.baseTexture.name))
                    {
                        byTextureName[po.baseTexture.name] = po;
                        byTextureNameIndex[po.baseTexture.name] = 0;
                    }
                    if (po.material == null)
                    {
                        continue;
                    }
                    for (int j = 0; j < po.material.Length; j++)
                    {
                        Material mat = po.material[j];
                        if (mat != null && !byMaterial.ContainsKey(mat))
                        {
                            byMaterial[mat] = po;
                            byIndex[mat] = j;
                        }
                        Texture matTex = mat != null ? mat.mainTexture : null;
                        if (matTex != null && !byTexture.ContainsKey(matTex))
                        {
                            byTexture[matTex] = po;
                            byTextureIndex[matTex] = j;
                        }
                        if (matTex != null && !string.IsNullOrEmpty(matTex.name) &&
                            !byTextureName.ContainsKey(matTex.name))
                        {
                            byTextureName[matTex.name] = po;
                            byTextureNameIndex[matTex.name] = j;
                        }
                    }
                }
                if (byMaterial.Count == 0 && byTexture.Count == 0)
                {
                    return;
                }
                Renderer[] renderers = Resources.FindObjectsOfTypeAll<Renderer>();
                for (int i = 0; i < renderers.Length; i++)
                {
                    Renderer renderer = renderers[i];
                    if (renderer == null || renderer.gameObject == null ||
                        !renderer.gameObject.scene.IsValid())
                    {
                        continue;
                    }
                    posterCandidates++;
                    Material current = renderer.sharedMaterial;
                    if (current == null)
                    {
                        continue;
                    }
                    PosterObject po = null;
                    int index = 0;
                    if (!byMaterial.TryGetValue(current, out po) || po == null ||
                        !byIndex.TryGetValue(current, out index))
                    {
                        Texture currentTex = current.mainTexture;
                        bool matchedByTexture = currentTex != null &&
                            byTexture.TryGetValue(currentTex, out po) && po != null &&
                            byTextureIndex.TryGetValue(currentTex, out index);
                        if (!matchedByTexture)
                        {
                            string texName = currentTex != null ? currentTex.name : null;
                            bool matchedByName = !string.IsNullOrEmpty(texName) &&
                                byTextureName.TryGetValue(texName, out po) && po != null &&
                                byTextureNameIndex.TryGetValue(texName, out index);
                            if (!matchedByName)
                            {
                                string goName = renderer.gameObject.name ?? "";
                                for (int c = 0; c < ec.loadedPosters.Count; c++)
                                {
                                    PosterObject candidate = ec.loadedPosters[c];
                                    if (candidate == null || string.IsNullOrEmpty(candidate.name) ||
                                        candidate.name.Length < 4)
                                    {
                                        continue;
                                    }
                                    if (goName.IndexOf(candidate.name, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                        candidate.name.IndexOf(goName, StringComparison.OrdinalIgnoreCase) >= 0)
                                    {
                                        po = candidate;
                                        index = 0;
                                        matchedByName = true;
                                        break;
                                    }
                                }
                            }
                            if (!matchedByName)
                            {
                                continue;
                            }
                        }
                    }
                    posterMatched++;
                    Material localized = GetLocalizedPosterMaterial(po, index);
                    if (localized == null || localized == current)
                    {
                        continue;
                    }
                    if (!posterOriginals.ContainsKey(renderer))
                    {
                        posterOriginals[renderer] = current;
                    }
                    renderer.sharedMaterial = localized;
                }
            }
            catch (Exception)
            {
            }
        }
    }
}
