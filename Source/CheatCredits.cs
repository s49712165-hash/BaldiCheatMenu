using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OpenCodeCheats
{
    // Кастомные титры после прохождения игры с хотя бы одной включённой
    // функцией чита. Фон — картинка, текст справа, музыка на 47%;
    // когда песня заканчивается, игра возвращает в главное меню.
    public static class CheatCredits
    {
        private const float CreditsVolume = 0.47f;
        private const string MusicResource = "OpenCodeCheats.CreditsMusic.wav";
        private const string BackgroundResource = "OpenCodeCheats.CreditsBackground.png";
        // mimary — лучшие подружки (slowed down), 3:29.51.
        private const float FallbackSongLength = 209.51f;

        private const string CreditsTitle = "F U N C H E A T";
        private const string CreditsSubtitle = "C R E D I T S";

        private enum CreditKind
        {
            Role,
            Name,
            Note,
            Thanks,
            Space
        }

        private sealed class CreditEntry
        {
            public readonly string Text;
            public readonly CreditKind Kind;

            public CreditEntry(string text, CreditKind kind)
            {
                Text = text;
                Kind = kind;
            }
        }

        private static List<CreditEntry> creditEntries;

        private static void BuildCreditEntries()
        {
            List<CreditEntry> list = new List<CreditEntry>();

            AddCredit(list, CreditKind.Role, CheatLoc.T("Идея и разработка"));
            AddCredit(list, CreditKind.Name, "rioximo");
            AddCredit(list, CreditKind.Space, "");

            AddCredit(list, CreditKind.Role, "GitHub");
            AddCredit(list, CreditKind.Note, "github.com/rioximo/FunCheat");
            AddCredit(list, CreditKind.Space, "");

            AddCredit(list, CreditKind.Role, CheatLoc.T("Музыка"));
            AddCredit(list, CreditKind.Name, "mimary - лучшие подружки (slowed down)");
            AddCredit(list, CreditKind.Note, "Алёна Швец");
            AddCredit(list, CreditKind.Space, "");

            AddCredit(list, CreditKind.Role, "Baldi's Basics Plus");
            AddCredit(list, CreditKind.Note, "Basically Games");
            AddCredit(list, CreditKind.Space, "");

            AddCredit(list, CreditKind.Note, CheatLoc.T("Версия плагина 2.7.0").Replace("2.7.0", CheatState.Version));
            AddCredit(list, CreditKind.Space, "");
            AddCredit(list, CreditKind.Space, "");

            AddCredit(list, CreditKind.Note, CheatLoc.T("Ты прошёл все этажи школы,"));
            AddCredit(list, CreditKind.Note, CheatLoc.T("использовав хотя бы одну функцию чита."));
            AddCredit(list, CreditKind.Space, "");
            if (creditsModeCompleted)
            {
                AddCredit(list, CreditKind.Note, CheatLoc.T("Все пять этажей пройдены."));
                AddCredit(list, CreditKind.Space, "");
            }

            AddCredit(list, CreditKind.Thanks, CheatLoc.T("Спасибо за игру!"));

            creditEntries = list;
        }

        private static void AddCredit(List<CreditEntry> list, CreditKind kind, string text)
        {
            list.Add(new CreditEntry(text, kind));
        }

        private static bool active;
        private static bool runUsedCheat;
        private static bool creditsModeCompleted;
        private static bool creditsUnlockShown;
        private static int floorsFinished;
        private static float scanTimer;
        private static float startTime;
        private static float songLength;
        private static AudioSource source;
        private static AudioClip clip;
        private static Texture2D background;
        private static bool backgroundTried;
        private static GUIStyle titleStyle;
        private static GUIStyle subtitleStyle;
        private static GUIStyle roleStyle;
        private static GUIStyle nameStyle;
        private static GUIStyle noteStyle;
        private static GUIStyle thanksStyle;
        private static float pendingWinSince;
        private static bool sawDancingBaldi;
        private static bool sixthFloorPassed;
        private static float savedTimeScale = 1f;
        private static float muteScanTimer;
        private static readonly List<AudioSource> mutedSources = new List<AudioSource>();

        public static bool Active
        {
            get { return active; }
        }

        public static void MarkCheatUsed()
        {
            if (!active)
            {
                runUsedCheat = true;
            }
        }

        public static void MarkModeCompleted()
        {
            creditsModeCompleted = true;
            runUsedCheat = true;
            sixthFloorPassed = true;
        }

        // Null Style finale: called only after the sixth floor is actually
        // passed (elevator in FinishingLevel, or the pitstop scene reached).
        // Marks the run completed and starts the credits right away
        // (BuildCreditEntries inside StartCredits reads the flag before
        // it is reset).
        public static void StartModeCompletedCredits()
        {
            if (active)
            {
                return;
            }
            MarkModeCompleted();
            StartCredits();
        }

        private static void TryUnlockNullMode()
        {
            // 99 Style удалён: анлок и строку про новый режим не показываем.
            creditsUnlockShown = false;
        }

        public static void Update()
        {
            if (active)
            {
                UpdateActive();
                return;
            }

            try
            {
                string sceneName = "";
                try
                {
                    sceneName = SceneManager.GetActiveScene().name;
                }
                catch (Exception)
                {
                }

                if (string.Equals(sceneName, "MainMenu", StringComparison.OrdinalIgnoreCase))
                {
                    runUsedCheat = false;
                    floorsFinished = 0;
                    pendingWinSince = 0f;
                    sawDancingBaldi = false;
                    sixthFloorPassed = false;
                    return;
                }

                if (CheatState.AnyCheatActive() || CheatNullStyle.IsActive || CheatFloors.SecretActive)
                {
                    runUsedCheat = true;
                }

                scanTimer -= Time.unscaledDeltaTime;
                if (scanTimer > 0f)
                {
                    return;
                }
                scanTimer = 0.25f;

                if (!runUsedCheat)
                {
                    return;
                }

                if (sixthFloorPassed && !active)
                {
                    sixthFloorPassed = false;
                    if (CheatNullStyle.ModeActive)
                    {
                        StartModeCompletedCredits();
                    }
                    else
                    {
                        StartCredits();
                    }
                    return;
                }

                if (pendingWinSince > 0f)
                {
                    HandleNormalWinPending();
                    return;
                }

                UnityEngine.Object completionObject = FindCompletionObject();
                bool placeholderWin = completionObject is PlaceholderWinManager;
                bool secretFinishing = IsSecretFloorFinishing();
                bool elevatorFinishing = secretFinishing || IsFinalElevatorFinishing();
                if (secretFinishing)
                {
                    sixthFloorPassed = true;
                }
                if (CheatNullStyle.ModeActive)
                {
                    // Null Style: титры только после фактического прохода
                    // шестого этажа - лифт в FinishingLevel (игрок внутри,
                    // этаж завершается). Ни 19-я тетрадь, ни подход к лифту,
                    // ни объекты победы в сцене их не запускают.
                    if (elevatorFinishing)
                    {
                        StartModeCompletedCredits();
                    }
                }
                else if (placeholderWin || IsCompletionScene(sceneName) ||
                    elevatorFinishing || completionObject != null)
                {
                    // Прочие режимы: один старт титров после финиша уровня
                    // (StartCredits/BeginNormalWinPending защищены от повтора).
                    // После шестого этажа - сразу титры, без питстопа.
                    if (secretFinishing)
                    {
                        StartCredits();
                    }
                    else if (IsNormalStoryManager())
                    {
                        BeginNormalWinPending();
                    }
                    else
                    {
                        StartCredits();
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private static bool IsCompletionScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                return false;
            }
            return sceneName.IndexOf("PlaceholderWin", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   sceneName.IndexOf("Win", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   sceneName.IndexOf("Credit", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   sceneName.IndexOf("Ending", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static UnityEngine.Object FindCompletionObject()
        {
            try
            {
                PlaceholderWinManager win = UnityEngine.Object.FindObjectOfType<PlaceholderWinManager>();
                if (win != null)
                {
                    return win;
                }
            }
            catch (Exception)
            {
            }
            try
            {
                ChallengeWin challenge = UnityEngine.Object.FindObjectOfType<ChallengeWin>();
                if (challenge != null)
                {
                    return challenge;
                }
            }
            catch (Exception)
            {
            }
            try
            {
                DemoWinScene demo = UnityEngine.Object.FindObjectOfType<DemoWinScene>();
                if (demo != null)
                {
                    return demo;
                }
            }
            catch (Exception)
            {
            }
            try
            {
                return UnityEngine.Object.FindObjectOfType<Credits>();
            }
            catch (Exception)
            {
                return null;
            }
        }

        // Вызывается Harmony-патчем после завершения этажа в любом режиме.
        public static void OnLevelFinished(BaseGameManager manager)
        {
            if (active || manager == null)
            {
                return;
            }
            try
            {
                if (CheatState.AnyCheatActive())
                {
                    runUsedCheat = true;
                }
            }
            catch (Exception)
            {
            }
            if (!runUsedCheat)
            {
                return;
            }
            if (CheatNullStyle.ModeActive)
            {
                return;
            }

            floorsFinished++;
            bool final = false;
            try
            {
                final = manager.levelObject != null && manager.levelObject.finalLevel;
            }
            catch (Exception)
            {
            }
            try
            {
                if (!final && !(manager is EndlessGameManager))
                {
                    if (manager.CurrentLevel >= 5 || floorsFinished >= 5)
                    {
                        final = true;
                    }
                }
            }
            catch (Exception)
            {
            }

            if (final)
            {
                if (CheatFloors.SecretActive)
                {
                    // Шестой этаж пройден (FinishLevel после лифта):
                    // титры сразу, затем Finish() вернёт в главное меню.
                    TryUnlockNullMode();
                    sixthFloorPassed = true;
                    StartCredits();
                }
                else if (manager is MainGameManager)
                {
                    BeginNormalWinPending();
                }
                else
                {
                    TryUnlockNullMode();
                    StartCredits();
                }
            }
        }

        private static bool IsNormalStoryManager()
        {
            try
            {
                BaseGameManager manager = Singleton<BaseGameManager>.Instance;
                return manager is MainGameManager;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void BeginNormalWinPending()
        {
            TryUnlockNullMode();
            if (pendingWinSince <= 0f)
            {
                pendingWinSince = Time.unscaledTime;
                sawDancingBaldi = false;
            }
        }

        private static void HandleNormalWinPending()
        {
            // Шестой этаж: титры сразу после прохода, без танца и ожидания.
            if (sixthFloorPassed ||
                (CheatFloors.SecretActive && IsSecretFloorFinishing()))
            {
                pendingWinSince = 0f;
                sawDancingBaldi = false;
                sixthFloorPassed = false;
                StartCredits();
                return;
            }
            // В обычном режиме сначала идёт поздравление Балди на сцене победы:
            // титры стартуют только после его танца, либо через 15 секунд как запасной вариант.
            float waited = Time.unscaledTime - pendingWinSince;
            bool dancing = IsDancingBaldiActive();
            if (dancing)
            {
                sawDancingBaldi = true;
            }
            if ((sawDancingBaldi && !dancing) || waited >= 15f)
            {
                pendingWinSince = 0f;
                sawDancingBaldi = false;
                StartCredits();
            }
        }

        private static bool IsDancingBaldiActive()
        {
            try
            {
                PlaceholderWinManager win = UnityEngine.Object.FindObjectOfType<PlaceholderWinManager>();
                if (win == null)
                {
                    return false;
                }
                FieldInfo field = Compat.ResolveField(typeof(PlaceholderWinManager), "dancingBaldi",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.FlattenHierarchy);
                if (field == null)
                {
                    return false;
                }
                Component dancing = field.GetValue(win) as Component;
                return dancing != null && dancing.gameObject.activeInHierarchy;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static bool IsFinalElevatorFinishing()
        {
            try
            {
                BaseGameManager manager = Singleton<BaseGameManager>.Instance;
                if (manager == null || manager.levelObject == null || !manager.levelObject.finalLevel)
                {
                    return false;
                }
                EnvironmentController ec = CheatState.Ec;
                if (ec == null || ec.Elevators == null)
                {
                    return false;
                }
                for (int i = 0; i < ec.Elevators.Count; i++)
                {
                    Elevator elevator = ec.Elevators[i];
                    if (elevator != null && elevator.CurrentState == ElevatorState.FinishingLevel)
                    {
                        return true;
                    }
                }
            }
            catch (Exception)
            {
            }
            return false;
        }

        // Секретный этаж: финиш - это лифт в FinishingLevel, а не сбор
        // всех тетрадей и не подход к лифту.
        private static bool IsSecretFloorFinishing()
        {
            try
            {
                if (!CheatFloors.SecretActive)
                {
                    return false;
                }
                EnvironmentController ec = CheatState.Ec;
                if (ec == null || ec.Elevators == null)
                {
                    return false;
                }
                for (int i = 0; i < ec.Elevators.Count; i++)
                {
                    Elevator elevator = ec.Elevators[i];
                    if (elevator != null && elevator.CurrentState == ElevatorState.FinishingLevel)
                    {
                        return true;
                    }
                }
            }
            catch (Exception)
            {
            }
            return false;
        }

        private static void StartCredits()
        {
            if (active)
            {
                return;
            }
            active = true;
            startTime = Time.unscaledTime;
            songLength = FallbackSongLength;
            savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            muteScanTimer = 0f;

            EnsureBackground();
            BuildCreditEntries();
            creditsModeCompleted = false;
            creditsUnlockShown = false;

            if (source == null)
            {
                if (clip == null)
                {
                    clip = LoadCreditsClip();
                }
                if (clip != null)
                {
                    try
                    {
                        GameObject go = new GameObject("OpenCodeCheats_CreditsMusic");
                        go.hideFlags = HideFlags.HideAndDontSave;
                        UnityEngine.Object.DontDestroyOnLoad(go);
                        source = go.AddComponent<AudioSource>();
                        source.clip = clip;
                        source.playOnAwake = false;
                        source.loop = false;
                        source.spatialBlend = 0f;
                        source.volume = CreditsVolume;
                        source.pitch = 1f;
                        source.priority = 0;
                        source.ignoreListenerPause = true;
                        source.Play();
                        if (clip.length > 0f)
                        {
                            songLength = clip.length;
                        }
                    }
                    catch (Exception)
                    {
                        source = null;
                    }
                }
            }
        }

        private static void UpdateActive()
        {
            if (Time.timeScale != 0f)
            {
                Time.timeScale = 0f;
            }
            muteScanTimer -= Time.unscaledDeltaTime;
            if (muteScanTimer <= 0f)
            {
                muteScanTimer = 0.25f;
                MuteOtherSources();
            }

            float total = songLength > 0f ? songLength : FallbackSongLength;
            float elapsed = Time.unscaledTime - startTime;
            bool ended = elapsed >= total;
            if (!ended && source != null && elapsed > 2f && !source.isPlaying &&
                source.clip != null && source.time >= total - 0.25f)
            {
                ended = true;
            }
            if (ended)
            {
                Finish();
            }
        }

        private static void MuteOtherSources()
        {
            try
            {
                AudioSource[] all = UnityEngine.Object.FindObjectsOfType<AudioSource>();
                for (int i = 0; i < all.Length; i++)
                {
                    AudioSource s = all[i];
                    if (s == null || s == source || s.mute)
                    {
                        continue;
                    }
                    s.mute = true;
                    if (!mutedSources.Contains(s))
                    {
                        mutedSources.Add(s);
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private static void UnmuteAllSources()
        {
            for (int i = 0; i < mutedSources.Count; i++)
            {
                try
                {
                    if (mutedSources[i] != null)
                    {
                        mutedSources[i].mute = false;
                    }
                }
                catch (Exception)
                {
                }
            }
            mutedSources.Clear();
        }

        private static void Finish()
        {
            active = false;
            creditsModeCompleted = false;
            creditsUnlockShown = false;
            runUsedCheat = false;
            floorsFinished = 0;
            pendingWinSince = 0f;
            sawDancingBaldi = false;
            sixthFloorPassed = false;
            Time.timeScale = savedTimeScale > 0f ? savedTimeScale : 1f;
            UnmuteAllSources();
            if (source != null)
            {
                try
                {
                    source.Stop();
                    UnityEngine.Object.Destroy(source.gameObject);
                }
                catch (Exception)
                {
                }
                source = null;
            }
            try
            {
                SceneManager.LoadScene("MainMenu");
            }
            catch (Exception ex)
            {
                try
                {
                    Debug.LogWarning("FunCheat credits: could not load MainMenu: " + ex.Message);
                }
                catch (Exception)
                {
                }
            }
        }

        public static void Draw()
        {
            if (!active)
            {
                return;
            }

            float total = songLength > 0f ? songLength : FallbackSongLength;
            float elapsed = Time.unscaledTime - startTime;
            float progress = Mathf.Clamp01(elapsed / total);
            float tNow = elapsed;

            Texture2D tex = EnsureBackground();
            GUI.color = Color.white;
            if (tex != null)
            {
                float scale = Mathf.Max(Screen.width / (float)tex.width, Screen.height / (float)tex.height);
                scale *= 1.03f + 0.09f * progress;
                float w = tex.width * scale;
                float h = tex.height * scale;
                float panX = -progress * 36f;
                float panY = Mathf.Sin(progress * Mathf.PI) * 10f;
                GUI.DrawTexture(new Rect((Screen.width - w) * 0.5f + panX, (Screen.height - h) * 0.5f + panY, w, h),
                    tex, ScaleMode.StretchToFill, true, 0f);
            }
            else
            {
                GUI.color = new Color(0.10f, 0.03f, 0.16f, 1f);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }

            DrawFloatingSparks();
            DrawBottomShade();

            float columnX = Screen.width * 0.55f + Mathf.Sin(tNow * 0.35f) * 4f;
            float columnWidth = Screen.width * 0.42f;
            float baseSize = Mathf.Clamp(Screen.height / 36f, 18f, 32f);
            float fade = Mathf.Min(Mathf.Clamp01(progress / 0.03f), Mathf.Clamp01((1f - progress) / 0.04f));

            PrepareCreditStyles(baseSize);
            if (creditEntries == null)
            {
                BuildCreditEntries();
            }

            float textHeight = 0f;
            for (int i = 0; i < creditEntries.Count; i++)
            {
                CreditEntry entry = creditEntries[i];
                textHeight += EntryHeight(entry, columnWidth, baseSize) + EntrySpacing(entry.Kind);
            }

            GUIStyle title = GetTitleStyle();
            float titleHeight = title.CalcHeight(new GUIContent(CreditsTitle), columnWidth);
            GUIStyle subtitle = GetSubtitleStyle(baseSize);
            float subtitleHeight = subtitle.CalcHeight(new GUIContent(CreditsSubtitle), columnWidth);
            float headerHeight = titleHeight + subtitleHeight + 12f;
            float groupHeight = headerHeight + 24f + textHeight;

            // Start with the header already on screen (fading in at the lower
            // right); starting below the screen left the first ~30s blank.
            float startY = Screen.height * 0.75f;
            float endY = -groupHeight - 40f;
            float scroll = Mathf.SmoothStep(0f, 1f, progress);
            float y = startY + (endY - startY) * scroll;

            DrawTextPanel(columnX, columnWidth, fade);
            DrawVignette();

            GUI.color = new Color(1f, 1f, 1f, fade);

            float glow = 0.5f + 0.5f * Mathf.Sin(tNow * 1.6f);
            title.normal.textColor = new Color(1f, 0.52f, 0.16f, 0.20f + 0.14f * glow);
            GUI.Label(new Rect(columnX - 3f, y - 3f, columnWidth, titleHeight), CreditsTitle, title);
            GUI.Label(new Rect(columnX + 3f, y + 3f, columnWidth, titleHeight), CreditsTitle, title);
            title.normal.textColor = new Color(1f, 0.52f, 0.16f, 0.18f + 0.10f * glow);
            GUI.Label(new Rect(columnX, y - 7f, columnWidth, titleHeight), CreditsTitle, title);
            title.normal.textColor = Color.white;
            GUI.Label(new Rect(columnX, y, columnWidth, titleHeight), CreditsTitle, title);

            float subtitleY = y + titleHeight + 2f;
            subtitle.normal.textColor = new Color(1f, 0.72f, 0.40f, 0.95f);
            GUI.Label(new Rect(columnX, subtitleY, columnWidth, subtitleHeight), CreditsSubtitle, subtitle);

            float lineY = subtitleY + subtitleHeight + 12f;
            DrawAccentLine(columnX + columnWidth * 0.18f, lineY, columnWidth * 0.64f, fade);

            float textY = lineY + 22f;
            for (int i = 0; i < creditEntries.Count; i++)
            {
                CreditEntry entry = creditEntries[i];
                if (entry.Kind == CreditKind.Space)
                {
                    textY += baseSize * 0.55f;
                    continue;
                }
                GUIStyle style = CreditStyle(entry.Kind);
                float height = style.CalcHeight(new GUIContent(entry.Text), columnWidth);
                if (textY + height >= -24f && textY <= Screen.height + 24f)
                {
                    Rect rect = new Rect(columnX, textY, columnWidth, height);
                    Color main = style.normal.textColor;
                    style.normal.textColor = new Color(0f, 0f, 0f, 0.55f);
                    GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), entry.Text, style);
                    style.normal.textColor = main;
                    GUI.Label(rect, entry.Text, style);
                }
                textY += height + EntrySpacing(entry.Kind);
            }

            GUI.color = Color.white;

            DrawEdgeFades();
            DrawProgressBar(progress, fade);
            DrawOpeningAndEndingFade(elapsed, total);
        }

        private static GUIStyle GetTitleStyle()
        {
            if (titleStyle == null)
            {
                titleStyle = NewCreditStyle();
                titleStyle.wordWrap = false;
                titleStyle.fontStyle = FontStyle.Bold;
            }
            titleStyle.font = CreditsFont();
            titleStyle.fontSize = Mathf.RoundToInt(Mathf.Clamp(
                Mathf.Min(Screen.height / 13f, Screen.width / 26f), 28f, 68f));
            titleStyle.normal.textColor = Color.white;
            return titleStyle;
        }

        private static GUIStyle GetSubtitleStyle(float baseSize)
        {
            if (subtitleStyle == null)
            {
                subtitleStyle = NewCreditStyle();
                subtitleStyle.wordWrap = false;
                subtitleStyle.fontStyle = FontStyle.Bold;
            }
            subtitleStyle.font = CreditsFont();
            subtitleStyle.fontSize = Mathf.RoundToInt(Mathf.Clamp(baseSize * 0.62f, 12f, 20f));
            subtitleStyle.normal.textColor = new Color(1f, 0.72f, 0.40f, 1f);
            return subtitleStyle;
        }

        private static void DrawTextPanel(float columnX, float columnWidth, float fade)
        {
            float left = columnX - 56f;
            float right = columnX + columnWidth + 56f;
            if (right <= 0f || left >= Screen.width)
            {
                return;
            }
            const int steps = 16;
            float width = (right - left) / steps;
            for (int i = 0; i < steps; i++)
            {
                float t = (i + 0.5f) / steps;
                float alpha = 0.15f * Mathf.Sin(t * Mathf.PI) * fade;
                GUI.color = new Color(0f, 0f, 0f, alpha);
                GUI.DrawTexture(new Rect(left + i * width, 0f, width + 1f, Screen.height), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
        }

        private static void DrawEdgeFades()
        {
            const int steps = 18;
            float strip = Mathf.Max(9f, Screen.height * 0.011f);
            for (int i = 0; i < steps; i++)
            {
                float alpha = 0.58f * (1f - i / (float)steps);
                GUI.color = new Color(0f, 0f, 0f, alpha);
                GUI.DrawTexture(new Rect(0f, i * strip, Screen.width, strip + 1f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(0f, Screen.height - (i + 1) * strip, Screen.width, strip + 1f), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
        }

        private static void DrawProgressBar(float progress, float fade)
        {
            float width = Mathf.Min(Screen.width * 0.18f, 260f);
            float x = (Screen.width - width) * 0.5f;
            float y = Screen.height - 28f;
            GUI.color = new Color(0f, 0f, 0f, 0.40f * fade);
            GUI.DrawTexture(new Rect(x - 1f, y - 1f, width + 2f, 3f), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.62f, 0.28f, 0.85f * fade);
            GUI.DrawTexture(new Rect(x, y, width * Mathf.Clamp01(progress), 2f), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private static void DrawOpeningAndEndingFade(float elapsed, float total)
        {
            float opening = Mathf.Clamp01(1f - elapsed / 1.2f);
            float remaining = total - elapsed;
            float ending = remaining < 2.8f ? Mathf.Clamp01((2.8f - remaining) / 2.8f) : 0f;
            float alpha = Mathf.Max(opening, ending);
            if (alpha <= 0.001f)
            {
                return;
            }
            GUI.color = new Color(0f, 0f, 0f, alpha);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private static void DrawVignette()
        {
            const int steps = 10;
            float strip = 14f;
            for (int i = 0; i < steps; i++)
            {
                float alpha = 0.055f * (steps - i);
                GUI.color = new Color(0f, 0f, 0f, alpha);
                GUI.DrawTexture(new Rect(0f, i * strip, Screen.width, strip), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(0f, Screen.height - (i + 1) * strip, Screen.width, strip), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(i * strip, 0f, strip, Screen.height), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(Screen.width - (i + 1) * strip, 0f, strip, Screen.height), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
        }

        private static void DrawAccentLine(float x, float y, float width, float fade)
        {
            GUI.color = new Color(1f, 0.55f, 0.15f, 0.75f * fade);
            GUI.DrawTexture(new Rect(x, y, width, 2f), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private static void DrawBottomShade()
        {
            for (int i = 0; i < 3; i++)
            {
                float h = Screen.height * 0.08f;
                GUI.color = new Color(0f, 0f, 0f, 0.10f + i * 0.08f);
                GUI.DrawTexture(new Rect(0f, Screen.height - (i + 1) * h, Screen.width, h), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
        }

        private static void DrawFloatingSparks()
        {
            float t = Time.unscaledTime - startTime;
            for (int i = 0; i < 42; i++)
            {
                float seed = i * 12.9898f;
                float fx = Frac(Mathf.Sin(seed) * 43758.5453f);
                float fy = Frac(Mathf.Sin(seed * 1.7f + 4.2f) * 12543.1234f);
                float speed = 12f + (i % 5) * 5f;
                float yy = Screen.height - Mathf.Repeat(fy * Screen.height + t * speed, Screen.height + 40f) + 20f;
                float xx = fx * Screen.width + Mathf.Sin(t * 0.7f + seed) * 18f;
                float tw = 0.5f + 0.5f * Mathf.Sin(t * (2f + (i % 3)) + seed * 3f);
                float size = 2f + (i % 3);
                if (i % 3 == 0)
                {
                    GUI.color = new Color(1f, 1f, 1f, 0.50f * tw);
                }
                else
                {
                    GUI.color = new Color(1f, 0.60f, 0.15f, 0.65f * tw);
                }
                GUI.DrawTexture(new Rect(xx, yy, size, size), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
        }

        private static float Frac(float v)
        {
            return v - Mathf.Floor(v);
        }

        private static Font CreditsFont()
        {
            try
            {
                Font font = CheatUI.TextFont;
                if (font != null)
                {
                    return font;
                }
            }
            catch (Exception)
            {
            }
            try
            {
                return GUI.skin != null ? GUI.skin.label.font : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static GUIStyle NewCreditStyle()
        {
            GUIStyle style = new GUIStyle(GUI.skin.label);
            style.alignment = TextAnchor.UpperCenter;
            style.wordWrap = true;
            style.richText = false;
            style.clipping = TextClipping.Clip;
            style.padding = new RectOffset(0, 0, 0, 0);
            style.margin = new RectOffset(0, 0, 0, 0);
            return style;
        }

        private static void PrepareCreditStyles(float baseSize)
        {
            Font font = CreditsFont();
            if (roleStyle == null)
            {
                roleStyle = NewCreditStyle();
                roleStyle.fontStyle = FontStyle.Bold;
            }
            if (nameStyle == null)
            {
                nameStyle = NewCreditStyle();
                nameStyle.fontStyle = FontStyle.Bold;
            }
            if (noteStyle == null)
            {
                noteStyle = NewCreditStyle();
            }
            if (thanksStyle == null)
            {
                thanksStyle = NewCreditStyle();
                thanksStyle.fontStyle = FontStyle.Bold;
            }

            roleStyle.font = font;
            roleStyle.fontSize = Mathf.RoundToInt(baseSize * 0.70f);
            roleStyle.normal.textColor = new Color(1f, 0.62f, 0.30f, 1f);

            nameStyle.font = font;
            nameStyle.fontSize = Mathf.RoundToInt(baseSize * 1.08f);
            nameStyle.normal.textColor = Color.white;

            noteStyle.font = font;
            noteStyle.fontSize = Mathf.RoundToInt(baseSize * 0.78f);
            noteStyle.normal.textColor = new Color(0.90f, 0.90f, 0.90f, 1f);

            thanksStyle.font = font;
            thanksStyle.fontSize = Mathf.RoundToInt(baseSize * 1.38f);
            thanksStyle.normal.textColor = new Color(1f, 0.86f, 0.62f, 1f);
        }

        private static GUIStyle CreditStyle(CreditKind kind)
        {
            switch (kind)
            {
                case CreditKind.Role:
                    return roleStyle;
                case CreditKind.Name:
                    return nameStyle;
                case CreditKind.Thanks:
                    return thanksStyle;
                default:
                    return noteStyle;
            }
        }

        private static float EntryHeight(CreditEntry entry, float width, float baseSize)
        {
            if (entry.Kind == CreditKind.Space)
            {
                return baseSize * 0.55f;
            }
            GUIStyle style = CreditStyle(entry.Kind);
            return style.CalcHeight(new GUIContent(entry.Text), width);
        }

        private static float EntrySpacing(CreditKind kind)
        {
            switch (kind)
            {
                case CreditKind.Role:
                    return 2f;
                case CreditKind.Name:
                    return 16f;
                case CreditKind.Note:
                    return 8f;
                case CreditKind.Thanks:
                    return 8f;
                default:
                    return 0f;
            }
        }

        private static Texture2D EnsureBackground()
        {
            if (background != null)
            {
                return background;
            }
            if (backgroundTried)
            {
                return background;
            }
            backgroundTried = true;
            background = LoadBackgroundTexture();
            if (background == null)
            {
                background = CreateFallbackBackground();
            }
            return background;
        }

        private static Texture2D LoadBackgroundTexture()
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                Stream stream = asm.GetManifestResourceStream(BackgroundResource);
                if (stream == null)
                {
                    string[] names = asm.GetManifestResourceNames();
                    for (int i = 0; i < names.Length; i++)
                    {
                        if (names[i].EndsWith("CreditsBackground.png", StringComparison.OrdinalIgnoreCase))
                        {
                            stream = asm.GetManifestResourceStream(names[i]);
                            break;
                        }
                    }
                }
                if (stream == null)
                {
                    return null;
                }

                byte[] data;
                using (stream)
                {
                    data = new byte[stream.Length];
                    int read = 0;
                    while (read < data.Length)
                    {
                        int chunk = stream.Read(data, read, data.Length - read);
                        if (chunk <= 0)
                        {
                            break;
                        }
                        read += chunk;
                    }
                }

                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.hideFlags = HideFlags.HideAndDontSave;
                if (!tex.LoadImage(data))
                {
                    UnityEngine.Object.Destroy(tex);
                    return null;
                }
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                return tex;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Texture2D CreateFallbackBackground()
        {
            Texture2D tex = new Texture2D(4, 64, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            for (int y = 0; y < 64; y++)
            {
                float v = y / 63f;
                Color c;
                if (v > 0.55f)
                {
                    c = Color.Lerp(new Color(0.55f, 0.20f, 0.55f), new Color(0.25f, 0.05f, 0.35f), (v - 0.55f) / 0.45f);
                }
                else if (v > 0.30f)
                {
                    c = Color.Lerp(new Color(1f, 0.45f, 0.10f), new Color(0.55f, 0.20f, 0.55f), (v - 0.30f) / 0.25f);
                }
                else
                {
                    c = Color.Lerp(new Color(0.05f, 0.25f, 0.05f), new Color(1f, 0.45f, 0.10f), v / 0.30f);
                }
                for (int x = 0; x < 4; x++)
                {
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply(false, false);
            return tex;
        }

        private static AudioClip LoadCreditsClip()
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                Stream stream = asm.GetManifestResourceStream(MusicResource);
                if (stream == null)
                {
                    string[] names = asm.GetManifestResourceNames();
                    for (int i = 0; i < names.Length; i++)
                    {
                        if (names[i].EndsWith("CreditsMusic.wav", StringComparison.OrdinalIgnoreCase))
                        {
                            stream = asm.GetManifestResourceStream(names[i]);
                            break;
                        }
                    }
                }
                if (stream == null)
                {
                    return null;
                }

                byte[] data;
                using (stream)
                {
                    data = new byte[stream.Length];
                    int read = 0;
                    while (read < data.Length)
                    {
                        int chunk = stream.Read(data, read, data.Length - read);
                        if (chunk <= 0)
                        {
                            break;
                        }
                        read += chunk;
                    }
                }

                if (data.Length > 2 && data[0] == 0x1f && data[1] == 0x8b)
                {
                    data = Gunzip(data);
                }
                if (data == null || data.Length < 44)
                {
                    return null;
                }

                int channels = 1;
                int sampleRate = 44100;
                int bits = 16;
                int dataOffset = 44;
                int dataSize = data.Length - 44;

                int pos = 12;
                while (pos + 8 <= data.Length)
                {
                    string id = Encoding.ASCII.GetString(data, pos, 4);
                    int size = BitConverter.ToInt32(data, pos + 4);
                    if (id == "fmt " && pos + 16 <= data.Length)
                    {
                        channels = BitConverter.ToUInt16(data, pos + 10);
                        sampleRate = BitConverter.ToInt32(data, pos + 12);
                        bits = BitConverter.ToUInt16(data, pos + 22);
                    }
                    else if (id == "data")
                    {
                        dataOffset = pos + 8;
                        dataSize = size;
                        break;
                    }
                    pos += 8 + size;
                    if ((size & 1) != 0)
                    {
                        pos++;
                    }
                }

                if (channels < 1 || channels > 2 || sampleRate < 8000 ||
                    (bits != 16 && bits != 8) || dataOffset < 0 || dataOffset >= data.Length)
                {
                    return null;
                }

                dataSize = Mathf.Min(dataSize, data.Length - dataOffset);
                int bytesPerSample = bits == 16 ? 2 : 1;
                int frameSize = bytesPerSample * channels;
                int frameCount = dataSize / frameSize;
                if (frameCount <= 0)
                {
                    return null;
                }

                AudioClip clip = AudioClip.Create("OpenCodeCheats_CreditsMusic", frameCount, channels, sampleRate, false);
                float[] samples = new float[frameCount * channels];
                if (bits == 16)
                {
                    for (int i = 0; i < samples.Length; i++)
                    {
                        int offset = dataOffset + i * 2;
                        short value = offset + 1 < data.Length
                            ? BitConverter.ToInt16(data, offset) : (short)0;
                        samples[i] = value / 32768f;
                    }
                }
                else
                {
                    for (int i = 0; i < samples.Length; i++)
                    {
                        int offset = dataOffset + i;
                        byte value = offset < data.Length ? data[offset] : (byte)128;
                        samples[i] = (value - 128) / 128f;
                    }
                }
                clip.SetData(samples, 0);
                return clip;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static byte[] Gunzip(byte[] data)
        {
            try
            {
                using (MemoryStream input = new MemoryStream(data))
                using (GZipStream gzip = new GZipStream(input, CompressionMode.Decompress))
                using (MemoryStream output = new MemoryStream())
                {
                    byte[] buffer = new byte[81920];
                    int read;
                    while ((read = gzip.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        output.Write(buffer, 0, read);
                    }
                    return output.ToArray();
                }
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
