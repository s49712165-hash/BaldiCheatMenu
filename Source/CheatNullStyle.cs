using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

namespace OpenCodeCheats
{
    // "Null Style" — отдельный сценарий, не входящий в RandomEventType.
    // Baldi начинает фразу, замирает на полуслове, все NPC исчезают,
    // тетради сбрасываются, а по школе начинает гоняться Null.
    // Когда игрок собирает все тетради, мир возвращается в норму.
    internal static class CheatNullStyle
    {
        private const string VoiceResource = "OpenCodeCheats.NullVoice.wav";
        private const string NullStyleMusicResource = "OpenCodeCheats.NullStyleMusic.wav";
        private const string NullSpriteResource = "OpenCodeCheats.NullSprite.png";
        private const float NoVoiceFreezeTime = 1.2f;
        private const float FreezeHoldTime = 0.9f;
        private const float NullBaseSpeed = 17f;
        private const float NullMaxSpeed = 24f;
        private const float NullCatchDistance = 1.6f;
        private const float CatchCooldownTime = 2f;
        private const float CatchFlashTime = 0.35f;

        private const string BaldiVoiceResource = "OpenCodeCheats.BaldiVoice.wav";
        private const string NullVoiceResource = "OpenCodeCheats.NullVoice.wav";
        private const string OutroVoiceResource = "OpenCodeCheats.OutroVoice.wav";
        private const string BaldiVoiceEnResource = "OpenCodeCheats.BaldiVoiceEn.wav";
        private const string NullVoiceEnResource = "OpenCodeCheats.NullVoiceEn.wav";
        private const string ScaryPitchResource = "OpenCodeCheats.ScaryPitch.wav";

        private enum Phase
        {
            Idle,
            Voice,
            Freeze,
            Chase,
            Outro
        }

        // ---- Скримеры (20 вариантов) ----
        private const int PatSolid = 0;
        private const int PatVignette = 1;
        private const int PatNoise = 2;
        private const int PatText = 3;
        private const int PatStrobe = 4;
        private const int PatGlitch = 5;
        private const int PatDrips = 6;
        private const int PatEyes = 7;
        private const int PatScanlines = 8;
        private const int PatPulse = 9;
        private const int PatDot = 10;
        private const int PatGradient = 11;
        private const int PatFlashBlack = 12;
        private const int PatFace = 13;
        private const int PatNullFace = 14;

        private struct Screamer
        {
            public string Name;
            public Color ColorA;
            public Color ColorB;
            public int Pattern;
            public float Duration;
            public float Shake;
            public string Text;
        }

        private static Phase phase = Phase.Idle;
        private static float timer;
        private static float chaseTime;
        private static float catchCooldown;
        private static float catchFlash;
        private static float nullBob;

        private static EnvironmentController ec;
        private static PlayerManager player;
        private static BaseGameManager manager;
        private static Baldi baldi;

        private static GameObject nullObject;
        private static NavMeshAgent nullAgent;
        private static AudioClip slapClip;

        // Бой со здоровьем
        private const int PlayerMaxHp = 100;
        private const int NullMaxHp = 200;
        private static bool inBattle;
        private static int playerHp = PlayerMaxHp;
        private static int nullHp = NullMaxHp;
        private static float nullAttackTimer;
        private static float playerShield;
        private static float battleLogTimer;
        private static string battleLog = "";
        private static float nullStunTime;
        private static float playerAttackCooldown;
        private static float playerHitFlash;
        private static float nullHitFlash;
        private static float battleShake;
        private static bool nullEnraged;
        private static float heardTimer;
        private static Vector3 lastPlayerPos;
        private static bool hasLastPlayerPos;
        private static int lastFoundNotebooks;
        private static Vector3 lastHeardPos;
        private static Vector3 nullSearchPos;
        private static float nullSearchTimer;
        private static float nullChaseTimer;
        private static bool nullHasSearchPos;
        private static float nullStuckTimer;
        private static float nullStillTimer;
        private static Vector3 nullStillLastPos;
        private static float nullPatrolTimer;
        private static Vector3 lastNavDest;
        private static bool hasLastNavDest;
        private static string lastNavError = "";
        private static Vector3 lastNavTarget;
        private static string lastNavBranch = "";
        private static int enforceWarpCount;
        private static Vector3 diagSpawnIntended;
        private static Vector3 diagSpawnActual;
        private static string diagSpawnCat = "?";
        private static string diagEnforceCat = "?";
        private static Vector3 diagEnforcePos;
        private static string diagSpawnSrc = "?";
        private static int diagRooms;
        private static int diagHallRooms;
        private static int diagLifeMode = -999;
        private static string diagCategoryText = "?";
        private static bool diagMainNewFound;
        private static Vector3 nullLastCheckPos;
        // Null живёт только в коридорах (RoomCategory.Hall): список клеток,
        // последняя валидная позиция и запрет выхода за коридор.
        private static readonly List<Cell> corridorCells = new List<Cell>();
        private static readonly HashSet<Cell> corridorCellSet = new HashSet<Cell>();
        private static Vector3 lastCorridorPos;
        private static bool hasLastCorridorPos;
        // Маршрут Null по клеткам коридоров (игровой FindPath): доводит по всей школе.
        private static readonly List<Cell> nullRoute = new List<Cell>();
        private static int nullRouteIndex;
        private static Cell nullRouteTarget;
        private static float doorScanTimer;
        private static readonly List<Door> scannedDoors = new List<Door>();
        private static PropertyInfo doorATileProp;
        private static PropertyInfo doorBTileProp;
        private static bool doorPropsSearched;
        // Отдельный режим Null Style (не событие): открывается после полного
        // прохождения игры хотя бы с одной функцией чита, выбирается в главном меню.
        private static bool modeActive;
        private static bool modePendingStart;
        private static bool modeUnlocked;
        private static bool modeUnlockLoaded;
        private static bool modeRunBlockSaved;
        private static bool modeFloorCleared;
        private static EnvironmentController modeFloorEc;
        private static float pendingStartPressedAt = -1f;
        private static bool style99NewRunPending;
        private static readonly List<GameObject> style99SpawnedObjects = new List<GameObject>();

        // F6 finale (last floor of Null Style): the moment the last (19th)
        // notebook is collected on F6, the background music stops, the
        // lights come on, the finale song starts at 78% volume and Baldi
        // hunts the player while they escape to the elevator.
        private const float FinaleVolume = 0.78f;
        private const string FinaleResource = "OpenCodeCheats.NullStyleFinale.wav";

        // Entrance scene of every Null Style floor: the bloodied doppelganger
        // lies on the floor and a green notebook with Null's note waits nearby.
        private const string BloodyBaldiResource = "OpenCodeCheats.BloodyBaldi.png";
        private const string DoorSignResource = "OpenCodeCheats.DoorSign.png";
        private const string NullNoteRuResource = "OpenCodeCheats.NullNoteRu.png";
        private const string NullNoteEnResource = "OpenCodeCheats.NullNoteEn.png";
        private static bool finaleActive;
        private static bool finaleTriggered;
        private static bool finaleWasInHall;
        private static bool standaloneFinaleDone;
        private static AudioClip finaleClip;
        private static AudioSource finaleSource;
        private static Baldi finaleBaldi;
        private static bool finaleIsSpawned;
        private static float finaleHearTimer;
        private static float finaleSavedAnger;
        private static float finaleSavedBaseSpeed;
        private static bool finalePlayerBoostSaved;
        private static float finaleSavedWalkSpeed;
        private static float finaleSavedRunSpeed;
        private static float finaleSavedStaminaMax;
        private static float finaleSavedFov;
        private static bool finaleSavedInfiniteStamina;
        private static bool finaleBaldiSpeedSaved;
        private static float finaleBaldiSavedBaseAnger;
        private static float finaleBaldiSavedSpeedMultiplier;
        private static Texture2D bloodyBaldiTexture;
        private static Texture2D doorSignTexture;
        private static Material doorSignMaterial;
        private static string doorSignError = "";
        private static readonly List<GameObject> doorSignObjects = new List<GameObject>();
        private static readonly HashSet<Door> doorSignDoors = new HashSet<Door>();
        private static float doorSignRetryAt;
        private static float doorSignRetryUntil;
        private static Texture2D nullNoteRuTexture;
        private static Texture2D nullNoteEnTexture;
        private static Texture2D noteOkTexture;
        private static GameObject bloodyBaldiBody;
        private static Material bloodyBaldiMaterial;
        private static GameObject greenNoteObject;
        private static string entranceBodyError = "";
        private static string entranceNoteError = "";
        private static bool entranceSpawnPending;
        private static float entranceSpawnTimer;
        private static float entranceAttemptTimer;
        private static float entranceStableTime;
        private static float entranceGateTime;
        private static Vector3 entranceLastPlayerPos;
        private static bool entranceHasLastPos;
        private static Elevator entranceElevator;
        private static float entranceBodyDistance;
        private static Texture2D greenNoteTexture;
        private static Sprite greenNoteSprite;
        private static float greenNoteSpawnTime = -1f;
        private static bool noteSeen;
        private static bool noteOpen;
        private static bool noteFreezeApplied;
        private static bool noteSavedFreezePlayer;
        private static int noteOpenedFrame = -1;
        private static float noteOpenedUnscaledTime;

        public static bool NoteIsOpen
        {
            get { return noteOpen; }
        }
        // Null Style как дополнительный пункт «Режима игры» на экране создания.
        private static bool nullStyleCategorySelected;
        private static bool nullStyleEnteredFromRight;
        private static readonly List<string> observedCategoryTexts = new List<string>();
        private static string lastCategoryText = "";
        private static bool categoryHookGuard;
        private static readonly HashSet<MenuButton> hookedMenuButtons = new HashSet<MenuButton>();
        // BSODA: отталкивание и замедление Null струёй спрея.
        private static float bsodaSlowTimer;
        private static float bsodaPushCooldown;
        private static float bsodaNotifyCooldown;
        private static float bsodaScanTimer;
        private static Vector3 bsodaPushVel;
        private static Type bsodaType;
        private static bool bsodaTypeSearched;
        private static readonly Dictionary<int, Vector3> sodaLastPos = new Dictionary<int, Vector3>();
        private static SpriteRenderer nullBody;
        private static Sprite haloSprite;
        private static AudioSource baldiSource;
        private static AudioSource nullSource;
        private static AudioSource musicSource;
        private static AudioClip baldiClip;
        private static AudioClip nullClip;
        private static AudioClip musicClip;
        private static AudioClip outroClip;
        private static bool baldiClipEnglish;
        private static bool nullClipEnglish;
        private static bool outroClipEnglish;
        private static SoundObject outroSoundObject;
        private static SoundObject outroAnnounceSound;
        private static bool outroStarted;
        private static bool outroVoiceStarted;
        private static float outroVoiceAt;
        private static float outroVoiceEndTime;
        private static float outroDeadline;
        private static SoundObject baldiSoundObject;
        private static SoundObject baldiAnnounceSound;
        private static SoundObject nullSoundObject;
        private static Sprite nullSprite;
        private static Texture2D nullSpriteTexture;
        private static Texture2D flashTexture;
        private static Texture2D noiseTexture;
        private static Texture2D circleTexture;
        private static Screamer[] screamers;
        private static int screamerIndex = -1;
        private static int lastScreamerIndex = -1;
        private static float screamerDuration = CatchFlashTime;
        private static bool voicePaused;
        private static bool baldiStarted;
        private static bool baldiAudioStarted;
        private static bool nullStarted;
        private static bool nullAudioStarted;
        private static bool musicStarted;
        private static bool tvSpeakStarted;
        private static float voiceEndTime;
        private static float nullVoiceEndTime;
        private static float baldiVoiceAt;
        private static float mouthTimer;
        private static float mouthProbeTime;
        private static Sprite mouthProbeSprite;
        private static bool mouthAnimatorOk;
        private static bool mouthManual;
        private static Animator tvMouthAnimator;
        private static Sprite[] tvSpeechFrames;
        private static Sprite mouthOriginalSprite;
        private static CheatMouthDriver mouthDriver;

        private static readonly List<NPC> npcRefs = new List<NPC>();
        private static readonly List<bool> npcWasActive = new List<bool>();
        private static float npcScanTimer;
        private static readonly List<Notebook> notebookRefs = new List<Notebook>();
        private static readonly List<GameObject> extraNotebookObjects = new List<GameObject>();
        private static readonly List<CheatNotebookPickup> collectedPickups = new List<CheatNotebookPickup>();

        // Для маркеров: где лежат реально видимые тетради Null Style.
        public static List<GameObject> ExtraNotebookObjects
        {
            get { return extraNotebookObjects; }
        }
        private static readonly List<bool> notebookWasCollected = new List<bool>();
        private static readonly List<bool> notebookWasHidden = new List<bool>();

        // Снимок освещения школы (для кровавого/глитчевого режима и восстановления)
        private static readonly List<Cell> lightCells = new List<Cell>();
        private static readonly List<bool> lightWasOn = new List<bool>();
        private static readonly List<Color> lightWasColor = new List<Color>();
        private static readonly List<int> lightWasStrength = new List<int>();
        private static bool lightsSnapshotted;
        private static bool ambientSaved;
        private static Color savedAmbient;
        private static bool bloodyApplied;
        private static float glitchTimer;

        // Жуткие постеры
        private static readonly List<Renderer> posterRenderers = new List<Renderer>();
        private static readonly List<Material> posterOriginalMaterials = new List<Material>();
        private static readonly List<Material> posterCreatedMaterials = new List<Material>();
        private static Texture2D[] creepyPosterTextures;

        // Кровавые "фотки" Null на стенах коридоров
        private static Texture2D[] bloodyNullPosters;
        private static Texture2D wallNullTexture;
        private static readonly List<GameObject> wallNullDecals = new List<GameObject>();
        private static readonly List<Material> wallNullMaterials = new List<Material>();

        // Школьный пугающий звук (Pitch Drop), громкость 34%
        private static AudioClip scaryClip;
        private static AudioSource scareSource;
        private static float nullDoorTimer;

        // Кроваво-глитчевый вид всей школы
        private static readonly List<Renderer> envRenderers = new List<Renderer>();
        private static readonly List<MaterialPropertyBlock> envOriginalBlocks = new List<MaterialPropertyBlock>();
        private static MaterialPropertyBlock envBlock;
        private static readonly List<Material[]> envOriginalMaterials = new List<Material[]>();
        private static readonly List<Material> envCreatedMaterials = new List<Material>();
        private static readonly List<Texture2D> envGlitchTextures = new List<Texture2D>();
        private static bool envCorrupted;
        private static bool fogSaved;
        private static bool savedFog;
        private static Color savedFogColor;
        private static FogMode savedFogMode;
        private static float savedFogDensity;

        // Авто-запуск как обычного случайного события
        private static int lastEventTypeCount;
        private static float autoCooldown;

        private static int savedFoundNotebooks;
        private static int savedMissedNotebooks;
        private static bool savedAllNotebooksFound;
        private static float savedNotebookAngerVal;
        private static int savedNotebookTotal;

        private static bool baldiSnapshot;
        private static float baldiSavedAnger;
        private static float baldiSavedBaseAnger;
        private static bool baldiSavedFrozen;
        private static bool baldiSavedEnabled;
        private static Animator[] baldiAnimators;
        private static float[] baldiAnimatorSpeeds;

        // Приветственный HappyBaldi из интро у лифта - отдельный тип
        // (не NPC и не Baldi), поэтому прячем его отдельно.
        private static readonly List<GameObject> happyBaldiRefs = new List<GameObject>();
        private static readonly List<bool> happyBaldiWasActive = new List<bool>();
        private static readonly List<Component> happyBaldiComps = new List<Component>();
        private static Type happyBaldiType;
        private static bool happyBaldiTypeSearched;

        private static bool blockSnapshot;
        private static bool lightsOff;

        public static bool IsActive
        {
            get { return phase != Phase.Idle; }
        }

        public static bool HasVoice
        {
            get { return baldiClip != null && nullClip != null; }
        }

        public static bool NullExists
        {
            get { return nullObject != null; }
        }

        public static bool VoicePlaying
        {
            get { return (baldiSource != null && baldiSource.isPlaying) || (nullSource != null && nullSource.isPlaying); }
        }

        public static float VoiceTime
        {
            get
            {
                if (baldiSource != null && baldiSource.isPlaying)
                {
                    return baldiSource.time;
                }
                if (nullSource != null && nullSource.isPlaying)
                {
                    return nullSource.time;
                }
                return -1f;
            }
        }

        public static float VoiceLength
        {
            get
            {
                if (nullSource != null && nullSource.isPlaying)
                {
                    return nullClip == null ? -1f : nullClip.length;
                }
                if (baldiSource != null && baldiSource.isPlaying)
                {
                    return baldiClip == null ? -1f : baldiClip.length;
                }
                if (nullClip != null)
                {
                    return nullClip.length;
                }
                if (baldiClip != null)
                {
                    return baldiClip.length;
                }
                return -1f;
            }
        }

        public static bool VoiceDry
        {
            get
            {
                return (baldiSource != null && baldiSource.spatialBlend <= 0.001f &&
                       baldiSource.bypassEffects && baldiSource.bypassListenerEffects &&
                       baldiSource.bypassReverbZones) ||
                       (nullSource != null && nullSource.spatialBlend <= 0.001f &&
                       nullSource.bypassEffects && nullSource.bypassListenerEffects &&
                       nullSource.bypassReverbZones);
            }
        }

        public static int FoundNotebooks
        {
            get { return manager == null ? 0 : manager.FoundNotebooks; }
        }

        public static int TotalNotebooks
        {
            get { return manager == null ? 0 : manager.NotebookTotal; }
        }

        public static int ActiveNpcCount
        {
            get
            {
                if (ec == null || ec.Npcs == null)
                {
                    return 0;
                }
                int count = 0;
                for (int i = 0; i < ec.Npcs.Count; i++)
                {
                    NPC npc = ec.Npcs[i];
                    if (npc != null && npc.gameObject != null && npc.gameObject.activeSelf)
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        public static float NullDistance
        {
            get
            {
                if (nullObject == null || player == null)
                {
                    return -1f;
                }
                return Vector3.Distance(nullObject.transform.position, player.transform.position);
            }
        }

        public static bool ModeActive
        {
            get { return modeActive; }
        }

        public static bool FinaleActive
        {
            get { return finaleActive; }
        }

        public static bool NoteOpen
        {
            get { return noteOpen; }
        }

        public static bool ShouldKeepNpcAlive(NPC npc)
        {
            if (npc == null)
            {
                return false;
            }
            if (Style99Manager.ShouldKeepNpc(npc))
            {
                return true;
            }
            if (!finaleActive)
            {
                return false;
            }
            return ReferenceEquals(npc, finaleBaldi) || npc is Baldi;
        }

        public static bool ModeUnlocked
        {
            get
            {
                LoadModeUnlock();
                return modeUnlocked;
            }
        }

        private static void LoadModeUnlock()
        {
            if (modeUnlockLoaded)
            {
                return;
            }
            modeUnlockLoaded = true;
            try
            {
                modeUnlocked = Style99Manager.Unlocked ||
                    PlayerPrefs.GetInt("oc_nullmode", 0) == 1;
            }
            catch (Exception)
            {
                modeUnlocked = false;
            }
        }

        public static void SetModeUnlocked(bool value)
        {
            modeUnlocked = value;
            modeUnlockLoaded = true;
            try { Style99Manager.SetUnlocked(value); } catch (Exception) { }
            try
            {
                PlayerPrefs.SetInt("oc_nullmode", value ? 1 : 0);
                PlayerPrefs.Save();
            }
            catch (Exception)
            {
            }
        }

        public static void RequestModeStart()
        {
            // 99 Style удалён: режим больше не запускается.
            CheatUI.Notify("99 Style удалён", CheatUI.Warning);
        }

        public static bool OnMainNewPress()
        {
            // 99 Style удалён: Arcade снова обычный режим игры.
            nullStyleCategorySelected = false;
            return true;
        }

        private static Component FindTmpByName(string goName)
        {
            try
            {
                Component[] all = Resources.FindObjectsOfTypeAll<Component>();
                for (int i = 0; i < all.Length; i++)
                {
                    Component c = all[i];
                    if (c == null || c.gameObject == null || c.gameObject.name != goName)
                    {
                        continue;
                    }
                    if (!c.gameObject.scene.IsValid() || !c.gameObject.activeInHierarchy)
                    {
                        continue;
                    }
                    string tn = c.GetType().FullName ?? "";
                    if (tn.IndexOf("TextMeshPro", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return c;
                    }
                }
                // TMP может лежать в дочке объекта с этим именем (CurrentCategory).
                GameObject[] allGo = Resources.FindObjectsOfTypeAll<GameObject>();
                for (int i = 0; i < allGo.Length; i++)
                {
                    GameObject go = allGo[i];
                    if (go == null || go.name != goName || !go.activeInHierarchy || !go.scene.IsValid())
                    {
                        continue;
                    }
                    Component[] comps = go.GetComponentsInChildren<Component>(true);
                    for (int j = 0; j < comps.Length; j++)
                    {
                        Component c = comps[j];
                        if (c == null || c.gameObject == null || !c.gameObject.activeInHierarchy)
                        {
                            continue;
                        }
                        string tn = c.GetType().FullName ?? "";
                        if (tn.IndexOf("TextMeshPro", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            return c;
                        }
                    }
                }
            }
            catch (Exception)
            {
            }
            return null;
        }

        private static string GetTmpText(Component c)
        {
            if (c == null)
            {
                return null;
            }
            try
            {
                PropertyInfo p = c.GetType().GetProperty("text", BindingFlags.Instance | BindingFlags.Public);
                object v = p == null ? null : p.GetValue(c, null);
                return v as string;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void SetTmpText(Component c, string text)
        {
            if (c == null)
            {
                return;
            }
            try
            {
                PropertyInfo p = c.GetType().GetProperty("text", BindingFlags.Instance | BindingFlags.Public);
                if (p != null && p.CanWrite)
                {
                    p.SetValue(c, text, null);
                }
            }
            catch (Exception)
            {
            }
        }

        private static void ObserveCategoryText(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }
            if (!observedCategoryTexts.Contains(text))
            {
                observedCategoryTexts.Add(text);
            }
            lastCategoryText = text;
        }

        private static void EnterNullStyleCategory(bool fromRight, Component label)
        {
            nullStyleCategorySelected = true;
            nullStyleEnteredFromRight = fromRight;
            SetTmpText(label, CheatLoc.T(ModeUnlocked ? "99 Style" : "99 Style (закрыто)"));
        }

        private static Component FindCategoryLabelTmp()
        {
            string[] names = new string[]
            {
                "Нормальный", "Аркада", "Строгий", "Исследование",
                "Normal", "Arcade", "Intense", "Strict", "Explorer",
                "Null Style", "Null Style (закрыто)", "99 Style", "99 Style (закрыто)"
            };
            try
            {
                Component[] all = Resources.FindObjectsOfTypeAll<Component>();
                for (int i = 0; i < all.Length; i++)
                {
                    Component c = all[i];
                    if (c == null || c.gameObject == null || !c.gameObject.scene.IsValid() || !c.gameObject.activeInHierarchy)
                    {
                        continue;
                    }
                    string tn = c.GetType().FullName ?? "";
                    if (tn.IndexOf("TextMeshPro", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }
                    string t = GetTmpText(c);
                    if (string.IsNullOrEmpty(t))
                    {
                        continue;
                    }
                    for (int j = 0; j < names.Length; j++)
                    {
                        if (t == names[j])
                        {
                            return c;
                        }
                    }
                }
            }
            catch (Exception)
            {
            }
            return null;
        }

        private static int ReadLifeModeInt()
        {
            try
            {
                GameLoader[] loaders = Resources.FindObjectsOfTypeAll<GameLoader>();
                for (int i = 0; i < loaders.Length; i++)
                {
                    GameLoader loader = loaders[i];
                    if (loader == null || loader.cgmPre == null || loader.gameObject == null || !loader.gameObject.scene.IsValid())
                    {
                        continue;
                    }
                    FieldInfo f = Compat.ResolveField(loader.cgmPre.GetType(), "lifeMode",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    object v = f == null ? null : f.GetValue(loader.cgmPre);
                    if (v != null)
                    {
                        return Convert.ToInt32(v);
                    }
                }
            }
            catch (Exception)
            {
            }
            try
            {
                CoreGameManager core = Singleton<CoreGameManager>.Instance;
                if (core != null)
                {
                    FieldInfo cf = Compat.ResolveField(core.GetType(), "lifeMode",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    object cv = cf == null ? null : cf.GetValue(core);
                    if (cv != null)
                    {
                        return Convert.ToInt32(cv);
                    }
                }
            }
            catch (Exception)
            {
            }
            return -1;
        }

        // Null Style занимает слот Arcade (LifeMode.Arcade = 1) в цикле «Режим игры»:
        // когда внутри выбран Arcade, на экране показываем Null Style.
        public static string CategoryAuditText()
        {
            return "mainNew=" + (diagMainNewFound ? 1 : 0)
                + ",life=" + diagLifeMode
                + ",catText=" + (diagCategoryText ?? "null")
                + ",selected=" + (nullStyleCategorySelected ? 1 : 0)
                + ",unlocked=" + (ModeUnlocked ? 1 : 0)
                + ",modeActive=" + (modeActive ? 1 : 0);
        }

        private static void SyncArcadeSlot()
        {
            diagMainNewFound = FindMenuButton("MainNew") != null;
            if (!diagMainNewFound)
            {
                nullStyleCategorySelected = false;
                return;
            }
            Component label = FindCategoryLabelTmp();
            if (label == null)
            {
                label = FindTmpByName("CurrentCategory");
            }
            if (label == null)
            {
                diagCategoryText = "nolabel";
                return;
            }
            string text = GetTmpText(label);
            diagCategoryText = text ?? "nulltext";
            int life = ReadLifeModeInt();
            diagLifeMode = life;
            bool ours = text == "Null Style" || text == "Null Style (закрыто)" ||
                text == "99 Style" || text == "99 Style (закрыто)" ||
                text == "99 Style (locked)";
            bool isArcade = life == 1 || text == "Аркада" || text == "Arcade" || ours;
            if (isArcade)
            {
                if (!nullStyleCategorySelected)
                {
                    EnterNullStyleCategory(true, label);
                }
                return;
            }
            if (nullStyleCategorySelected)
            {
                nullStyleCategorySelected = false;
            }
            if (!string.IsNullOrEmpty(text))
            {
                ObserveCategoryText(text);
            }
        }

        private static void AfterCategoryArrow(bool right)
        {
            if (categoryHookGuard)
            {
                return;
            }
            SyncArcadeSlot();
        }

        private static void HookCategoryButtons()
        {
            // 99 Style удалён: слот Arcade больше не перехватываем.
            nullStyleCategorySelected = false;
            return;
            if (FindMenuButton("MainNew") == null)
            {
                nullStyleCategorySelected = false;
                return;
            }
            string[] names = new string[] { "LeftCategoryButton", "RightCategoryButton" };
            for (int n = 0; n < names.Length; n++)
            {
                MenuButton b = FindMenuButton(names[n]);
                if (b == null || hookedMenuButtons.Contains(b))
                {
                    continue;
                }
                try
                {
                    FieldInfo f = Compat.ResolveField(typeof(MenuButton), "OnPress",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    UnityEngine.Events.UnityEvent ev = f == null ? null : f.GetValue(b) as UnityEngine.Events.UnityEvent;
                    if (ev == null)
                    {
                        continue;
                    }
                    bool isRight = names[n] == "RightCategoryButton";
                    ev.AddListener(delegate { AfterCategoryArrow(isRight); });
                    hookedMenuButtons.Add(b);
                }
                catch (Exception)
                {
                }
            }
            SyncArcadeSlot();
        }

        private static MenuButton FindMenuButton(string goName)
        {
            try
            {
                GameObject[] all = Resources.FindObjectsOfTypeAll<GameObject>();
                // Сначала именно StandardMenuButton активного экрана (как в игре),
                // иначе можно зацепить кнопку другого экрана с тем же именем.
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = 0; i < all.Length; i++)
                    {
                        GameObject go = all[i];
                        if (go == null || go.name != goName || !go.activeInHierarchy || !go.scene.IsValid())
                        {
                            continue;
                        }
                        Component[] comps = go.GetComponents<Component>();
                        for (int j = 0; j < comps.Length; j++)
                        {
                            Component c = comps[j];
                            if (c == null)
                            {
                                continue;
                            }
                            bool standard = c.GetType().Name == "StandardMenuButton";
                            if (pass == 0 && !standard)
                            {
                                continue;
                            }
                            MenuButton mb = c as MenuButton;
                            if (mb != null)
                            {
                                return mb;
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
            }
            return null;
        }

        private static void DriveMainMenuStart()
        {
            if (!modePendingStart)
            {
                return;
            }
            MenuButton mainNew = FindMenuButton("MainNew");
            if (mainNew != null)
            {
                if (pendingStartPressedAt < 0f || Time.unscaledTime - pendingStartPressedAt > 0.8f)
                {
                    try { mainNew.Press(); } catch (Exception) { }
                    modePendingStart = false;
                    pendingStartPressedAt = -1f;
                }
                return;
            }
            MenuButton prof = FindMenuButton("NameButton0");
            if (prof == null)
            {
                prof = FindMenuButton("NewFileButton");
            }
            if (prof != null)
            {
                try { prof.Press(); } catch (Exception) { }
                if (pendingStartPressedAt < 0f)
                {
                    pendingStartPressedAt = Time.unscaledTime;
                }
            }
        }

        public static void UpdateMode()
        {
            try
            {
                string sceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                if (string.Equals(sceneName, "MainMenu", StringComparison.OrdinalIgnoreCase))
                {
                    HookCategoryButtons();
                    if (modePendingStart)
                    {
                        DriveMainMenuStart();
                    }
                    else if (modeActive && modeFloorEc != null)
                    {
                        modeActive = false;
                        modeFloorCleared = false;
                        modeFloorEc = null;
                        modeRunBlockSaved = false;
                        // Objects marked DontSave survive scene loads, so the
                        // entrance props have to be removed explicitly when
                        // the run is abandoned from the main menu.
                        CloseNote(false);
                        DestroyEntranceProps();
                        try { Style99Manager.OnRunStopped(false); } catch (Exception) { }
                    }
                    return;
                }
                if (nullStyleCategorySelected)
                {
                    nullStyleCategorySelected = false;
                    observedCategoryTexts.Clear();
                    lastCategoryText = "";
                    hookedMenuButtons.Clear();
                }
                if (!modeActive || phase != Phase.Idle)
                {
                    return;
                }
                EnvironmentController current = CheatState.Ec;
                PlayerManager pm = CheatState.Player;
                BaseGameManager gm = Singleton<BaseGameManager>.Instance;
                if (current == null || pm == null || gm == null || !gm.GameReady)
                {
                    return;
                }
                if (gm is PitstopGameManager)
                {
                    return;
                }
                if (modeFloorEc == null || modeFloorEc != current || !modeFloorCleared)
                {
                    Start();
                }
            }
            catch (Exception)
            {
            }
        }

        // Диагностика для тестов: позиция Null и категория его клетки.
        public static string NullPosText()
        {
            if (nullObject == null)
            {
                return "none";
            }
            Vector3 p = nullObject.transform.position;
            string cat = "?";
            try
            {
                Cell c = ec == null ? null : ec.CellFromPosition(p);
                cat = c == null || c.room == null ? "null" : c.room.category.ToString();
            }
            catch (Exception)
            {
            }
            string moving = "0";
            string agentInfo = "?";
            try
            {
                if (nullAgent != null)
                {
                    moving = nullAgent.velocity.magnitude.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
                    agentInfo = "en=" + (nullAgent.enabled ? 1 : 0)
                        + ",mesh=" + (nullAgent.isOnNavMesh ? 1 : 0)
                        + ",stop=" + (nullAgent.isStopped ? 1 : 0)
                        + ",path=" + (nullAgent.hasPath ? 1 : 0)
                        + ",pend=" + (nullAgent.pathPending ? 1 : 0)
                        + ",rem=" + nullAgent.remainingDistance.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                        + ",spd=" + nullAgent.speed.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                        + ",upd=" + (nullAgent.updatePosition ? 1 : 0)
                        + ",dst=" + nullAgent.destination.x.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                        + "," + nullAgent.destination.z.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
                }
            }
            catch (Exception)
            {
            }
            return "x=" + p.x.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                + ",z=" + p.z.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                + ",cat=" + cat + ",vel=" + moving
                + ",phase=" + phase
                + ",chaseT=" + nullChaseTimer.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                + ",heardT=" + heardTimer.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                + ",patrolT=" + nullPatrolTimer.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                + ",stillT=" + nullStillTimer.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                + ",search=(" + nullSearchPos.x.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                + "," + nullSearchPos.z.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + ",has=" + (nullHasSearchPos ? 1 : 0) + ")"
                + ",tgt=(" + lastNavTarget.x.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                + "," + lastNavTarget.z.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                + "),branch=" + lastNavBranch + ",err=" + lastNavError + ",warps=" + enforceWarpCount
                + ",pathToTgt=" + (NavPathComplete(p, lastNavTarget) ? 1 : 0)
                + ",spawnInt=(" + diagSpawnIntended.x.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                + "," + diagSpawnIntended.z.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                + ")spawnAct=(" + diagSpawnActual.x.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                + "," + diagSpawnActual.z.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                + ",y=" + diagSpawnActual.y.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                + ")spawnCat=" + diagSpawnCat
                + ",enfCat=" + diagEnforceCat
                + ",spawnSrc=" + diagSpawnSrc
                + ",pY=" + (player == null ? -1f : player.transform.position.y).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                + ",rooms=" + diagRooms + ",hallRooms=" + diagHallRooms + ",corrCells=" + corridorCells.Count + ",ecNull=" + (ec == null ? 1 : 0)
                + ",feetY=" + GetPlayerFeetY().ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                + ",enfPos=(" + diagEnforcePos.x.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                + "," + diagEnforcePos.y.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                + "," + diagEnforcePos.z.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + ")"
                + ",agent=[" + agentInfo + "]";
        }

        // Временная диагностика структуры этажа для коридоров Null.
        public static string CorridorAuditText()
        {
            if (ec == null)
            {
                return "ec=0";
            }
            StringBuilder sb = new StringBuilder();
            try
            {
                List<Cell> all = ec.AllCells();
                sb.Append("allCells=").Append(all == null ? -1 : all.Count);
                if (all != null)
                {
                    Dictionary<string, int> cats = new Dictionary<string, int>();
                    int mainCells = 0;
                    for (int i = 0; i < all.Count; i++)
                    {
                        Cell c = all[i];
                        string key = c == null || c.room == null ? "noroom" : c.room.category.ToString();
                        if (c != null && ec.mainHall != null && c.room == ec.mainHall) mainCells++;
                        int n;
                        cats.TryGetValue(key, out n);
                        cats[key] = n + 1;
                    }
                    sb.Append(",mainInAll=").Append(mainCells);
                    foreach (KeyValuePair<string, int> kv in cats)
                        sb.Append(",cat_").Append(kv.Key).Append('=').Append(kv.Value);
                }
            }
            catch (Exception ex) { sb.Append(",allErr=").Append(ex.GetType().Name); }

            try
            {
                List<List<Cell>> halls = ec.FindHallways();
                sb.Append("|halls=").Append(halls == null ? -1 : halls.Count);
                if (halls != null)
                {
                    int total = 0;
                    int overlap = 0;
                    for (int i = 0; i < halls.Count; i++)
                    {
                        List<Cell> g = halls[i];
                        int cnt = g == null ? 0 : g.Count;
                        total += cnt;
                        Vector3 mn = new Vector3(float.MaxValue, 0f, float.MaxValue);
                        Vector3 mx = new Vector3(float.MinValue, 0f, float.MinValue);
                        Dictionary<string, int> cats = new Dictionary<string, int>();
                        if (g != null)
                        {
                            for (int j = 0; j < g.Count; j++)
                            {
                                Cell c = g[j];
                                if (c == null) continue;
                                if (corridorCellSet.Contains(c)) overlap++;
                                Vector3 p = c.CenterWorldPosition;
                                if (p.x < mn.x) mn.x = p.x;
                                if (p.x > mx.x) mx.x = p.x;
                                if (p.z < mn.z) mn.z = p.z;
                                if (p.z > mx.z) mx.z = p.z;
                                string key = c.room == null ? "noroom" : c.room.category.ToString();
                                int n;
                                cats.TryGetValue(key, out n);
                                cats[key] = n + 1;
                            }
                        }
                        sb.Append(",g").Append(i).Append('=').Append(cnt)
                          .Append('@').Append(mn.x.ToString("0", System.Globalization.CultureInfo.InvariantCulture))
                          .Append(',').Append(mn.z.ToString("0", System.Globalization.CultureInfo.InvariantCulture))
                          .Append("..").Append(mx.x.ToString("0", System.Globalization.CultureInfo.InvariantCulture))
                          .Append(',').Append(mx.z.ToString("0", System.Globalization.CultureInfo.InvariantCulture));
                        foreach (KeyValuePair<string, int> kv in cats)
                            sb.Append("/").Append(kv.Key).Append(':').Append(kv.Value);
                    }
                    sb.Append("|hallTotal=").Append(total).Append(",overlapCorr=").Append(overlap);
                }
            }
            catch (Exception ex) { sb.Append(",hallErr=").Append(ex.GetType().Name); }

            try
            {
                List<Cell> tiles = ec.AllTilesNoGarbage(false, true);
                sb.Append("|tilesNoGarbage=").Append(tiles == null ? -1 : tiles.Count);
                if (tiles != null)
                {
                    Dictionary<string, int> cats = new Dictionary<string, int>();
                    int overlap = 0;
                    for (int i = 0; i < tiles.Count; i++)
                    {
                        Cell c = tiles[i];
                        if (c != null && corridorCellSet.Contains(c)) overlap++;
                        string key = c == null || c.room == null ? "noroom" : c.room.category.ToString();
                        int n;
                        cats.TryGetValue(key, out n);
                        cats[key] = n + 1;
                    }
                    sb.Append(",tilesOverlapCorr=").Append(overlap);
                    foreach (KeyValuePair<string, int> kv in cats)
                        sb.Append(",tile_").Append(kv.Key).Append('=').Append(kv.Value);
                }
            }
            catch (Exception ex) { sb.Append(",tileErr=").Append(ex.GetType().Name); }

            try
            {
                FieldInfo f = Compat.ResolveField(typeof(EnvironmentController), "_hallways", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                object v = f == null ? null : f.GetValue(ec);
                List<List<Cell>> stored = v as List<List<Cell>>;
                sb.Append("|storedHallways=").Append(stored == null ? -1 : stored.Count);
            }
            catch (Exception) { sb.Append("|storedHallways=err"); }

            try
            {
                int doorCount = ec.standardDoors == null ? -1 : ec.standardDoors.Count;
                sb.Append("|stdDoors=").Append(doorCount);
                if (ec.standardDoors != null)
                {
                    List<Door> doors = new List<Door>();
                    HashSet<Door> seenDoors = new HashSet<Door>();
                    for (int i = 0; i < ec.standardDoors.Count; i++)
                    {
                        Door sd = ec.standardDoors[i];
                        if (sd != null && seenDoors.Add(sd)) doors.Add(sd);
                    }
                    try
                    {
                        Door[] allDoors = Resources.FindObjectsOfTypeAll<Door>();
                        for (int i = 0; i < allDoors.Length; i++)
                        {
                            Door ad = allDoors[i];
                            if (ad != null && ad.transform != null && ad.gameObject != null && ad.gameObject.scene.IsValid() && seenDoors.Add(ad))
                                doors.Add(ad);
                        }
                    }
                    catch (Exception) { }
                    sb.Append(",allDoors=").Append(doors.Count);
                    BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                    FieldInfo fOpen = Compat.ResolveField(typeof(Door), "open", flags);
                    FieldInfo fLocked = Compat.ResolveField(typeof(Door), "locked", flags);
                    FieldInfo fBlocking = Compat.ResolveField(typeof(Door), "blocking", flags);
                    PropertyInfo pA = Compat.ResolveProperty(typeof(Door), "aTile", flags);
                    PropertyInfo pB = Compat.ResolveProperty(typeof(Door), "bTile", flags);
                    int both = 0, one = 0, none = 0, lockedCount = 0, openCount = 0, blockingCount = 0, axisBoth = 0;
                    StringBuilder doorList = new StringBuilder();
                    for (int i = 0; i < doors.Count; i++)
                    {
                        Door d = doors[i];
                        if (d == null || d.transform == null) continue;
                        bool aCorr = false, bCorr = false;
                        string aCat = "?", bCat = "?";
                        Cell ca = pA == null ? null : pA.GetValue(d, null) as Cell;
                        Cell cb = pB == null ? null : pB.GetValue(d, null) as Cell;
                        if (ca != null) { aCorr = IsCorridorCell(ca); aCat = ca.room == null ? "noroom" : ca.room.category.ToString(); }
                        if (cb != null) { bCorr = IsCorridorCell(cb); bCat = cb.room == null ? "noroom" : cb.room.category.ToString(); }
                        Vector3 dp = d.transform.position;
                        Vector3 right = d.transform.right; right.y = 0f;
                        Vector3 fwd = d.transform.forward; fwd.y = 0f;
                        bool axis = false;
                        if (right.sqrMagnitude > 0.01f && fwd.sqrMagnitude > 0.01f)
                        {
                            right.Normalize(); fwd.Normalize();
                            axis = (DoorSideIsCorridor(dp, right) && DoorSideIsCorridor(dp, -right))
                                || (DoorSideIsCorridor(dp, fwd) && DoorSideIsCorridor(dp, -fwd));
                        }
                        if (axis) axisBoth++;
                        bool isLocked = fLocked != null && fLocked.GetValue(d) is bool && (bool)fLocked.GetValue(d);
                        bool isOpen = fOpen != null && fOpen.GetValue(d) is bool && (bool)fOpen.GetValue(d);
                        bool isBlocking = fBlocking != null && fBlocking.GetValue(d) is bool && (bool)fBlocking.GetValue(d);
                        if (isLocked) lockedCount++;
                        if (isOpen) openCount++;
                        if (isBlocking) blockingCount++;
                        if (aCorr && bCorr) both++;
                        else if (aCorr || bCorr) one++;
                        else none++;
                        if (aCorr && bCorr)
                        {
                            doorList.Append("|D").Append(i).Append(':').Append(d.GetType().Name).Append('@')
                                .Append(dp.x.ToString("0", System.Globalization.CultureInfo.InvariantCulture)).Append(',')
                                .Append(dp.z.ToString("0", System.Globalization.CultureInfo.InvariantCulture))
                                .Append('/').Append(aCat).Append('/').Append(bCat)
                                .Append("/open=").Append(isOpen ? 1 : 0)
                                .Append(",lock=").Append(isLocked ? 1 : 0)
                                .Append(",block=").Append(isBlocking ? 1 : 0)
                                .Append(",axis=").Append(axis ? 1 : 0);
                        }
                    }
                    sb.Append(",doorBothCorr=").Append(both)
                      .Append(",doorOneCorr=").Append(one)
                      .Append(",doorNoneCorr=").Append(none)
                      .Append(",doorAxisBoth=").Append(axisBoth)
                      .Append(",doorLocked=").Append(lockedCount)
                      .Append(",doorOpen=").Append(openCount)
                      .Append(",doorBlocking=").Append(blockingCount)
                      .Append(doorList.ToString());
                }
            }
            catch (Exception ex) { sb.Append(",doorErr=").Append(ex.GetType().Name); }

            try
            {
                Vector3 npos = nullObject != null ? nullObject.transform.position : (player != null ? player.transform.position : Vector3.zero);
                Cell startCell = CellAt(npos);
                List<List<Cell>> halls2 = ec.FindHallways();
                sb.Append("|reachFrom=").Append(startCell == null ? "nocell" : startCell.room.category.ToString());
                if (halls2 != null && startCell != null)
                {
                    for (int i = 0; i < halls2.Count; i++)
                    {
                        List<Cell> g = halls2[i];
                        if (g == null || g.Count == 0) continue;
                        Cell endCell = g[g.Count / 2];
                        Vector3 ep;
                        bool navOk = TryNavPoint(endCell.CenterWorldPosition, out ep) && NavPathComplete(npos, ep);
                        bool gridOk = false;
                        int pathLen = -1;
                        try
                        {
                            List<Cell> gp;
                            bool succ;
                            ec.FindPath(startCell, endCell, PathType.Nav, out gp, out succ);
                            gridOk = succ;
                            pathLen = gp == null ? -1 : gp.Count;
                        }
                        catch (Exception) { }
                        sb.Append(",r").Append(i).Append(":nav=").Append(navOk ? 1 : 0)
                          .Append(",grid=").Append(gridOk ? 1 : 0)
                          .Append(",len=").Append(pathLen);
                    }
                }
            }
            catch (Exception ex) { sb.Append(",reachErr=").Append(ex.GetType().Name); }

            sb.Append("|corrCells=").Append(corridorCells.Count);
            sb.Append(",player=").Append(player == null ? "null" : player.transform.position.ToString());
            sb.Append(",nullObj=").Append(nullObject == null ? "null" : nullObject.transform.position.ToString());
            return sb.ToString();
        }

        public static string BaldiAuditText()
        {
            StringBuilder sb = new StringBuilder();
            try
            {
                Baldi b = ec == null ? null : ec.GetBaldi();
                sb.Append("getBaldi=").Append(b == null ? "null" : b.gameObject.name);
                if (b != null)
                {
                    sb.Append(",active=").Append(b.gameObject.activeSelf ? 1 : 0)
                      .Append(",activeH=").Append(b.gameObject.activeInHierarchy ? 1 : 0)
                      .Append(",sceneValid=").Append(b.gameObject.scene.IsValid() ? 1 : 0)
                      .Append(",pos=").Append(b.transform.position.ToString());
                }
            }
            catch (Exception ex) { sb.Append(",getErr=").Append(ex.GetType().Name); }
            try
            {
                Baldi[] all = Resources.FindObjectsOfTypeAll<Baldi>();
                sb.Append("|allBaldi=").Append(all.Length);
                for (int i = 0; i < all.Length; i++)
                {
                    Baldi b = all[i];
                    if (b == null || b.gameObject == null) continue;
                    sb.Append("|B").Append(i).Append(':').Append(b.gameObject.name)
                      .Append(",act=").Append(b.gameObject.activeSelf ? 1 : 0)
                      .Append(",actH=").Append(b.gameObject.activeInHierarchy ? 1 : 0)
                      .Append(",scene=").Append(b.gameObject.scene.IsValid() ? 1 : 0)
                      .Append(",pos=").Append(b.transform.position.ToString());
                }
            }
            catch (Exception ex) { sb.Append(",allErr=").Append(ex.GetType().Name); }
            try
            {
                NPC[] npcs = Resources.FindObjectsOfTypeAll<NPC>();
                int active = 0;
                for (int i = 0; i < npcs.Length; i++)
                {
                    if (npcs[i] != null && npcs[i].gameObject != null && npcs[i].gameObject.activeInHierarchy && npcs[i].gameObject.scene.IsValid())
                        active++;
                }
                sb.Append("|activeNpcs=").Append(active).Append(",allNpcs=").Append(npcs.Length);
            }
            catch (Exception) { }
            try
            {
                // Все сценовые объекты с «Baldi» в имени: приветственный Балди
                // интро может быть не NPC-компонентом, и тогда его не видно
                // ни в одном из списков выше.
                GameObject[] allGo = Resources.FindObjectsOfTypeAll<GameObject>();
                int shown = 0;
                for (int i = 0; i < allGo.Length && shown < 16; i++)
                {
                    GameObject go = allGo[i];
                    if (go == null || !go.scene.IsValid())
                    {
                        continue;
                    }
                    if (go.name.IndexOf("Baldi", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }
                    shown++;
                    sb.Append("|NB").Append(shown).Append(':').Append(go.name)
                      .Append(",actH=").Append(go.activeInHierarchy ? 1 : 0)
                      .Append(",pos=").Append(go.transform.position.ToString());
                    Renderer r = go.GetComponent<Renderer>();
                    if (r != null)
                    {
                        sb.Append(",rend=").Append(r.enabled ? 1 : 0)
                          .Append(",vis=").Append(r.isVisible ? 1 : 0);
                    }
                    Component[] comps = go.GetComponents<Component>();
                    sb.Append(",comps=");
                    for (int j = 0; j < comps.Length; j++)
                    {
                        if (comps[j] != null)
                        {
                            sb.Append(comps[j].GetType().Name).Append('+');
                        }
                    }
                }
                sb.Append("|namedShown=").Append(shown);
            }
            catch (Exception ex) { sb.Append(",namedErr=").Append(ex.GetType().Name); }
            return sb.ToString();
        }

        public static string PhaseText()
        {
            switch (phase)
            {
                case Phase.Voice: return "Голос";
                case Phase.Freeze: return "Замирание";
                case Phase.Chase: return "Погоня";
                default: return "Не активно";
            }
        }

        public static string NotebookText()
        {
            if (phase == Phase.Idle || manager == null)
            {
                return "—";
            }
            return manager.FoundNotebooks.ToString() + " / " + manager.NotebookTotal.ToString();
        }

        public static void Start()
        {
            if (phase != Phase.Idle)
            {
                CheatUI.Notify("Null Style уже активен", CheatUI.Warning);
                return;
            }
            bool newRun99 = style99NewRunPending || !modeActive;
            style99NewRunPending = false;
            // A manual start from the events tab is a new run and resets
            // the note. Floor starts keep modeActive and the note state.
            if (!modeActive)
            {
                ResetNoteStateForRun();
            }

            EnvironmentController current = CheatState.Ec;
            PlayerManager pm = CheatState.Player;
            BaseGameManager gm = Singleton<BaseGameManager>.Instance;
            if (current == null || pm == null || gm == null)
            {
                CheatUI.Notify("Нет активного уровня", CheatUI.Danger);
                return;
            }

            ec = current;
            player = pm;
            manager = gm;
            phase = Phase.Idle;
            timer = 0f;
            chaseTime = 0f;
            catchCooldown = 0f;
            catchFlash = 0f;
            nullBob = 0f;
            inBattle = false;
            nullStunTime = 0f;
            playerHp = PlayerMaxHp;
            nullHp = NullMaxHp;
            bloodyApplied = false;
            voicePaused = false;
            baldiStarted = false;
            baldiAudioStarted = false;
            nullStarted = false;
            nullAudioStarted = false;
            musicStarted = false;
            tvSpeakStarted = false;
            voiceEndTime = 0f;
            nullVoiceEndTime = 0f;
            baldiVoiceAt = 0f;
            mouthTimer = 0f;
            mouthProbeTime = 0f;
            mouthProbeSprite = null;
            mouthAnimatorOk = false;
            mouthManual = false;
            tvMouthAnimator = null;
            mouthOriginalSprite = null;
            baldi = null;
            baldiSnapshot = false;
            baldiAnimators = null;
            baldiAnimatorSpeeds = null;
            nullObject = null;
            nullAgent = null;
            nullBody = null;
            baldiSource = null;
            nullSource = null;
            musicSource = null;
            baldiSoundObject = null;
            baldiAnnounceSound = null;
            outroSoundObject = null;
            outroAnnounceSound = null;
            outroStarted = false;
            outroVoiceStarted = false;
            outroVoiceAt = 0f;
            outroVoiceEndTime = 0f;
            outroDeadline = 0f;
            ResetFinaleState();

            int floor99 = 1;
            try
            {
                int cf99 = CheatFloors.CurrentFloor();
                if (cf99 > 0)
                {
                    floor99 = cf99;
                }
            }
            catch (Exception)
            {
            }
            bool secretFloor99 = floor99 == CheatFloors.SecretFloor;

            SnapshotWorld();
            StopActiveEvents();
            if (!modeRunBlockSaved)
            {
                blockSnapshot = CheatState.BlockRandomEvents;
                modeRunBlockSaved = true;
            }
            CheatState.BlockRandomEvents = true;

            // Старую музыку Null Style в 99 Style не запускаем: тревожный
            // фон шестого этажа даёт сам секретный этаж (Floor6Music).
            StopMusic();
            StopScareSound();
            // Отдельный режим без объявления по ТВ: сразу этаж, вокруг никого.
            modeActive = true;
            modePendingStart = false;
            modeFloorCleared = false;
            modeFloorEc = ec;
            try { Style99Manager.OnFloorStart(floor99, newRun99); } catch (Exception) { }
            doorSignRetryAt = Time.unscaledTime + 1f;
            doorSignRetryUntil = Time.unscaledTime + 15f;
            HideNpcs();
            // Входные реквизиты старого Null Style (труп у лифта и зелёная
            // записка) в 99 Style не нужны: труп появляется только на 3-м
            // этаже по сценарию менеджера. Props чистим от прошлого этажа.
            DestroyEntranceProps();
            CloseNote(false);
            entranceSpawnPending = false;
            entranceSpawnTimer = 0f;
            bool secretFloor = secretFloor99;
            if (!secretFloor)
            {
                // 99 Style: свет в школе включён на всех этажах.
                try { if (ec != null) ec.SetAllLights(true); } catch (Exception) { }
                ResetNotebooks();
                AddExtraNotebooks();
            }
            else
            {
                try { if (ec != null) ec.SetAllLights(true); } catch (Exception) { }
            }
            phase = Phase.Chase;
            timer = 0f;
            if (secretFloor)
            {
                CheatUI.Notify("99 STYLE: шестой этаж. Соберите 19 тетрадей.", CheatUI.Danger);
            }
            else
            {
                int target = DesiredNotebookCount();
                CheatUI.Notify("99 STYLE: собери " + target + " тетрадей. Время - 03:00.", CheatUI.Danger);
            }
        }

        public static void Stop()
        {
            if (phase == Phase.Idle && modeActive)
            {
                modeActive = false;
                modePendingStart = false;
                modeFloorCleared = false;
                modeFloorEc = null;
                StopMusic();
                StopScareSound();
                StopFinale();
                CloseNote(false);
                DestroyEntranceProps();
                RestoreBlockFlag();
                modeRunBlockSaved = false;
                try { Style99Manager.OnRunStopped(false); } catch (Exception) { }
                CheatUI.Notify("99 STYLE: забег остановлен", CheatUI.Warning);
                return;
            }
            if (phase == Phase.Idle)
            {
                CheatUI.Notify("Null Style не активен", CheatUI.Warning);
                return;
            }

            StopVoice();
            StopMusic();
            StopScareSound();
            StopFinale();
            CloseNote(false);
            DestroyEntranceProps();
            RemoveExtraNotebooks();
            RestoreNotebooksSnapshot();
            RestoreManagerSnapshot();
            SolveMathMachines();
            RestoreNpcs();
            RestoreBaldi();
            DestroyNull();
            SetLightsOff(false);
            RestoreLightsSnapshot();
            RestorePosters();
            RestoreWallNullFaces();
            RestoreEnvironmentCorruption();
            RestoreBlockFlag();

            StopOutro();
            modeActive = false;
            modePendingStart = false;
            modeFloorCleared = false;
            modeFloorEc = null;
            modeRunBlockSaved = false;
            ClearNullRoute();
            try { Style99Manager.OnRunStopped(false); } catch (Exception) { }
            CheatUI.Notify("99 STYLE: забег остановлен.", CheatUI.Warning);
            ClearSnapshots();
            phase = Phase.Idle;
        }

        public static void Update()
        {
            if (phase == Phase.Idle)
            {
                // Вне Null Style погоня на секретном этаже всё равно нужна:
                // после 19-й тетради Балди гонит игрока к лифту.
                if (!modeActive && !Style99Manager.RunFailed99)
                {
                    UpdateStandaloneFinale();
                }
                return;
            }

            if (catchFlash > 0f)
            {
                catchFlash -= Time.unscaledDeltaTime;
            }

            EnvironmentController current = CheatState.Ec;
            if (current == null || current != ec || player == null || manager == null)
            {
                Cleanup();
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            timer += dt;
            if (entranceSpawnPending)
            {
                UpdateEntranceSpawn(dt);
            }
            // Закрытие записки клавишей - только по свежему нажатию в Update
            // спустя полсекунды после открытия: нажатие, открывшее тетрадь,
            // и устаревшие события IMGUI записку не закрывают.
            if (noteOpen && Time.frameCount > noteOpenedFrame &&
                Time.unscaledTime - noteOpenedUnscaledTime >= 0.5f)
            {
                string freshKey = "";
                if (Input.GetKeyDown(KeyCode.Return)) freshKey = "Return";
                else if (Input.GetKeyDown(KeyCode.KeypadEnter)) freshKey = "KeypadEnter";
                else if (Input.GetKeyDown(KeyCode.Space)) freshKey = "Space";
                else if (Input.GetKeyDown(KeyCode.E)) freshKey = "E";
                if (freshKey.Length > 0)
                {
                    noteCloseReason = "keyfresh:" + freshKey;
                    CloseNote(true);
                }
            }
            switch (phase)
            {
                case Phase.Voice:
                {
                    if (!baldiStarted)
                    {
                        // Даём ТВ выехать, потом запускаем анонс события как обычную озвучку ивента.
                        if (timer >= 1.2f)
                        {
                            StartVoiceOnTv();
                        }
                        break;
                    }

                    if (!baldiAudioStarted)
                    {
                        MuteTvAudio();
                        // Ждём момента, когда на ТВ стартует речь, и включаем слышимый голос.
                        if (timer >= baldiVoiceAt)
                        {
                            PlayBaldiAnnouncement();
                            baldiAudioStarted = true;
                            mouthTimer = 0f;
                            voiceEndTime = timer + (baldiClip == null ? NoVoiceFreezeTime : baldiClip.length) + 0.2f;
                        }
                        break;
                    }

                    if (!nullStarted)
                    {
                        // После окончания речи Балди подключаем голос Нулла.
                        if (timer >= voiceEndTime)
                        {
                            StopMouth();
                            StartNullVoice();
                        }
                        break;
                    }

                    if (!nullAudioStarted)
                    {
                        PlayNullAnnouncement();
                        nullAudioStarted = true;
                        nullVoiceEndTime = timer + (nullClip == null ? NoVoiceFreezeTime : nullClip.length);
                        break;
                    }

                    // Ждём окончания голоса Нулла, потом переходим к заморозке.
                    if (timer < nullVoiceEndTime)
                    {
                        break;
                    }

                    StopVoice();
                    FreezeBaldi();
                    phase = Phase.Freeze;
                    timer = 0f;
                    CheatUI.Notify("Что-то пошло не так...", CheatUI.Danger);
                    break;
                }
                case Phase.Freeze:
                {
                    if (timer >= FreezeHoldTime)
                    {
                        HideNpcs();
                        SetLightsOff(true);
                        ResetNotebooks();
                        AddExtraNotebooks();
                        SpawnNull();
                        StartScareSound();
                        phase = Phase.Chase;
                        timer = 0f;
                        int target = DesiredNotebookCount();
                        CheatUI.Notify("NULL STYLE: собери " + target + " тетрадей. Null охотится за тобой.", CheatUI.Danger);
                    }
                    break;
                }
                case Phase.Chase:
                {
                    chaseTime += dt;
                    HideNpcs();
                    HideForeignNotebooks();

                    try { Style99Manager.Update99(dt); } catch (Exception) { }
                    if (phase != Phase.Chase || !modeActive)
                    {
                        break;
                    }
                    if (Time.unscaledTime >= doorSignRetryAt &&
                        Time.unscaledTime <= doorSignRetryUntil)
                    {
                        doorSignRetryAt = Time.unscaledTime + 1f;
                        try { SpawnDoorSigns(); } catch (Exception) { }
                    }

                    if (!modeActive)
                    {
                        UpdateFinaleTrigger();
                    }
                    if (finaleActive)
                    {
                        UpdateFinale(dt);
                    }
                    else
                    {
                        if (!bloodyApplied)
                        {
                            bloodyApplied = true;
                            // Табличка «глаз 99» на дверях классов. Старые
                            // кровавые огни/коррупция и глитч школы в 99 Style
                            // не используются.
                            SpawnDoorSigns();
                        }
                    }

                    if (!modeActive)
                    {
                        UpdateNull(dt);
                    }
                    bool floorDone = modeActive ? ModeFloorDone() : AllNotebooksCollected();
                    if (floorDone)
                    {
                        if (modeActive && IsSecretNullFloor())
                        {
                            // Запасной путь, если секретная сцена всё же
                            // загружена: завершение только по FinishingLevel.
                            if (PlayerEnteredElevatorFinishing())
                            {
                                Complete();
                                try { CheatCredits.StartModeCompletedCredits(); } catch (Exception) { }
                            }
                        }
                        else if (finaleActive && IsSecretNullFloor())
                        {
                            if (PlayerEnteredElevatorFinishing())
                            {
                                Complete();
                                try { CheatCredits.StartModeCompletedCredits(); } catch (Exception) { }
                            }
                        }
                        else
                        {
                            bool gated99 = false;
                            if (modeActive)
                            {
                                int currentFloor99 = 0;
                                try { currentFloor99 = CheatFloors.CurrentFloor(); } catch (Exception) { }
                                gated99 = (currentFloor99 == 1 || currentFloor99 == 4) &&
                                    !Style99Manager.GatePassed99;
                            }
                            if (!gated99)
                            {
                                Complete();
                            }
                        }
                    }
                    break;
                }
                case Phase.Outro:
                {
                    UpdateOutro();
                    break;
                }
            }
        }

        // Null Style больше не случайное событие: это отдельный режим из главного меню.
        public static void AutoUpdate()
        {
        }

        public static void Cleanup()
        {
            if (phase == Phase.Idle)
            {
                return;
            }

            bool sameWorld = ec != null && CheatState.Ec == ec;
            bool pitstopCompleted = false;
            try
            {
                // Escaped into the elevator (pitstop) during the finale chase
                // before the FinishingLevel check could complete the run.
                if ((finaleTriggered || Style99Manager.CountdownActive99) &&
                    Singleton<BaseGameManager>.Instance is PitstopGameManager)
                {
                    pitstopCompleted = true;
                    CheatCredits.StartModeCompletedCredits();
                }
            }
            catch (Exception) { }
            StopVoice();
            StopMusic();
            StopScareSound();
            StopOutro();
            StopFinale();
            CloseNote(false);
            DestroyEntranceProps();
            if (sameWorld)
            {
                RemoveExtraNotebooks();
                RestoreNotebooksSnapshot();
                RestoreManagerSnapshot();
                SolveMathMachines();
                RestoreNpcs();
                RestoreBaldi();
                SetLightsOff(false);
                RestoreLightsSnapshot();
                RestorePosters();
                RestoreWallNullFaces();
                RestoreEnvironmentCorruption();
            }
            DestroyNull();
            RestoreBlockFlag();
            try { Style99Manager.OnRunStopped(pitstopCompleted); } catch (Exception) { }
            ClearSnapshots();
            phase = Phase.Idle;
        }

        public static void DrawOverlay()
        {
            try { Style99Manager.DrawErrorPlate(); } catch (Exception) { }
            if (noteOpen)
            {
                DrawNote();
                return;
            }

            if (inBattle)
            {
                DrawBattle();
            }

            if (catchFlash <= 0f)
            {
                return;
            }
            if (screamers == null || screamerIndex < 0 || screamerIndex >= screamers.Length)
            {
                DrawFallbackFlash();
                return;
            }

            Screamer s = screamers[screamerIndex];
            float total = Mathf.Max(0.01f, screamerDuration);
            float remain = Mathf.Clamp01(catchFlash / total);
            float t = 1f - remain;
            float alpha = remain;

            EnsureOverlayTextures();

            float sx = 0f;
            float sy = 0f;
            if (s.Shake > 0f)
            {
                sx = (Rand() * 2f - 1f) * s.Shake * remain;
                sy = (Rand() * 2f - 1f) * s.Shake * remain;
            }
            Rect full = new Rect(sx, sy, Screen.width, Screen.height);

            switch (s.Pattern)
            {
                case PatSolid:
                    Fill(full, s.ColorA, alpha);
                    break;

                case PatVignette:
                    Fill(full, s.ColorA, alpha * 0.9f);
                    Fill(new Rect(sx + Screen.width * 0.12f, sy + Screen.height * 0.12f,
                        Screen.width * 0.76f, Screen.height * 0.76f), s.ColorB, alpha * 0.45f);
                    Fill(new Rect(sx + Screen.width * 0.3f, sy + Screen.height * 0.3f,
                        Screen.width * 0.4f, Screen.height * 0.4f), s.ColorB, alpha * 0.35f);
                    break;

                case PatNoise:
                    DrawNoise(full, s.ColorA, alpha);
                    break;

                case PatText:
                    Fill(full, s.ColorA, alpha * 0.85f);
                    DrawBigText(s.Text, s.ColorB, alpha, 0.22f, 0f);
                    break;

                case PatStrobe:
                {
                    float strobe = 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(t * 55f));
                    Fill(full, s.ColorA, alpha * strobe);
                    if (Mathf.Sin(t * 37f) > 0f)
                    {
                        Fill(full, s.ColorB, alpha * 0.35f);
                    }
                    break;
                }

                case PatGlitch:
                {
                    Fill(full, s.ColorA, alpha * 0.8f);
                    for (int i = 0; i < 14; i++)
                    {
                        float rx = Rand() * Screen.width;
                        float ry = Rand() * Screen.height;
                        float rw = (0.05f + Rand() * 0.4f) * Screen.width;
                        float rh = (0.005f + Rand() * 0.05f) * Screen.height;
                        Color c = (i & 1) == 0 ? s.ColorA : s.ColorB;
                        Fill(new Rect(sx + rx, sy + ry, rw, rh), c, alpha * (0.3f + Rand() * 0.6f));
                    }
                    if (!string.IsNullOrEmpty(s.Text))
                    {
                        DrawBigText(s.Text, s.ColorB, alpha * 0.9f, 0.16f, 0.05f);
                    }
                    break;
                }

                case PatDrips:
                    Fill(full, s.ColorA, alpha * 0.7f);
                    for (int i = 0; i < 16; i++)
                    {
                        float x = (i + 0.5f) / 16f * Screen.width;
                        float len = (0.15f + Hash01(i * 7 + screamerIndex * 13) * 0.8f) * Screen.height * Mathf.Clamp01(t * 2.5f);
                        float w = (0.01f + Hash01(i * 3 + 5) * 0.02f) * Screen.width;
                        Fill(new Rect(sx + x, sy, w, len), s.ColorB, alpha * 0.9f);
                    }
                    break;

                case PatEyes:
                {
                    Fill(full, s.ColorA, alpha * 0.95f);
                    for (int i = 0; i < 14; i++)
                    {
                        float ex = Hash01(i * 17 + 3) * Screen.width;
                        float ey = Hash01(i * 29 + 7) * Screen.height;
                        float size = (0.05f + Hash01(i * 5 + 11) * 0.12f) * Screen.height;
                        DrawCircle(new Rect(sx + ex - size * 0.5f, sy + ey - size * 0.5f, size, size), s.ColorB, alpha * 0.95f);
                        float pupil = size * 0.4f;
                        DrawCircle(new Rect(sx + ex - pupil * 0.5f, sy + ey - pupil * 0.5f, pupil, pupil), s.ColorA, alpha);
                    }
                    break;
                }

                case PatScanlines:
                    Fill(full, s.ColorA, alpha * 0.5f);
                    for (int y = 0; y < Screen.height; y += 6)
                    {
                        Fill(new Rect(sx, sy + y, Screen.width, 2f), s.ColorB, alpha * 0.85f);
                    }
                    break;

                case PatPulse:
                {
                    float pulse = 0.4f + 0.6f * Mathf.Abs(Mathf.Sin(t * 14f));
                    Fill(full, s.ColorA, alpha * pulse);
                    break;
                }

                case PatDot:
                {
                    Fill(full, s.ColorA, alpha * 0.98f);
                    float d = Screen.height * 0.03f * (1f + t * 3f);
                    DrawCircle(new Rect(sx + Screen.width * 0.5f - d * 0.5f, sy + Screen.height * 0.5f - d * 0.5f, d, d), s.ColorB, alpha);
                    break;
                }

                case PatGradient:
                    for (int i = 0; i < 10; i++)
                    {
                        float a = alpha * (i + 1) / 10f;
                        Fill(new Rect(sx, sy + Screen.height * i / 10f, Screen.width, Screen.height / 10f + 1f), s.ColorA, a * 0.5f);
                    }
                    break;

                case PatFlashBlack:
                    if (t < 0.35f)
                    {
                        Fill(full, s.ColorA, alpha);
                    }
                    else
                    {
                        Fill(full, s.ColorB, alpha);
                        DrawBigText(s.Text, s.ColorA, alpha, 0.2f, 0f);
                    }
                    break;

                case PatFace:
                    DrawScaryFace(sx, sy, s.ColorA, s.ColorB, alpha, t);
                    break;

                case PatNullFace:
                    DrawNullJumpscare(sx, sy, s.ColorA, s.ColorB, alpha, t);
                    break;

                default:
                    Fill(full, s.ColorA, alpha);
                    break;
            }

            GUI.color = Color.white;
        }

        private static void DrawScaryFace(float sx, float sy, Color dark, Color pale, float alpha, float t)
        {
            float w = Screen.width;
            float h = Screen.height;
            Fill(new Rect(sx, sy, w, h), dark, alpha);

            float cx = w * 0.5f + (Rand() * 2f - 1f) * w * 0.01f;
            float cy = h * 0.5f + (Rand() * 2f - 1f) * h * 0.01f;
            float face = h * (0.55f + t * 0.5f);

            DrawCircle(new Rect(cx - face * 0.5f, cy - face * 0.5f, face, face), pale, alpha * 0.96f);

            float eyeR = face * 0.2f;
            float dx = face * 0.2f;
            float ey = cy - face * 0.12f;
            for (int side = -1; side <= 1; side += 2)
            {
                float ex = cx + side * dx;
                DrawCircle(new Rect(ex - eyeR * 0.5f, ey - eyeR * 0.5f, eyeR, eyeR), Color.black, alpha);
                float pupil = eyeR * 0.42f;
                DrawCircle(new Rect(ex - pupil * 0.5f, ey - pupil * 0.5f, pupil, pupil),
                    new Color(0.85f, 0f, 0f), alpha);
                // Кровавые подтёки из глаз.
                Fill(new Rect(ex - eyeR * 0.12f, ey + eyeR * 0.3f, eyeR * 0.24f,
                    face * (0.18f + t * 0.35f)), new Color(0.45f, 0f, 0f), alpha * 0.9f);
            }

            // Рот с зубами.
            float mw = face * 0.55f;
            float mh = face * 0.3f;
            float my = cy + face * 0.16f;
            Fill(new Rect(cx - mw * 0.5f, my, mw, mh), Color.black, alpha);
            int teeth = 9;
            for (int i = 0; i < teeth; i++)
            {
                float tw = mw / teeth * 0.62f;
                float tx = cx - mw * 0.5f + (i + 0.5f) * mw / teeth - tw * 0.5f;
                float th = mh * (i % 2 == 0 ? 0.4f : 0.26f);
                Fill(new Rect(tx, my, tw, th), new Color(0.92f, 0.9f, 0.82f), alpha);
                Fill(new Rect(tx, my + mh - th, tw, th), new Color(0.92f, 0.9f, 0.82f), alpha);
            }

            // Красная пелена и рваные помехи поверх.
            Fill(new Rect(sx, sy, w, h), new Color(0.35f, 0f, 0f), alpha * 0.25f);
            for (int i = 0; i < 10; i++)
            {
                float ry = sy + Rand() * h;
                float rh = (0.004f + Rand() * 0.02f) * h;
                Fill(new Rect(sx + Rand() * w * 0.3f, ry, w * (0.2f + Rand() * 0.8f), rh),
                    i % 2 == 0 ? new Color(0.9f, 0f, 0f) : Color.black, alpha * (0.2f + Rand() * 0.4f));
            }
        }

        // Скример «Null стоит перед тобой»: его спрайт крупным планом, тряска, кровь.
        private static void DrawNullJumpscare(float sx, float sy, Color dark, Color pale, float alpha, float t)
        {
            float w = Screen.width;
            float h = Screen.height;

            Fill(new Rect(sx, sy, w, h), Color.black, alpha);

            float strobe = Mathf.Abs(Mathf.Sin(t * 42f));
            Fill(new Rect(sx, sy, w, h), new Color(0.45f, 0f, 0f), alpha * (0.15f + strobe * 0.35f));

            if (nullSpriteTexture != null)
            {
                float grow = 0.8f + t * 0.9f;
                float dh = h * grow;
                float dw = dh * nullSpriteTexture.width / (float)nullSpriteTexture.height;
                float jx = (Rand() * 2f - 1f) * w * 0.02f;
                float jy = (Rand() * 2f - 1f) * h * 0.02f;
                Rect r = new Rect(sx + (w - dw) * 0.5f + jx, sy + (h - dh) * 0.5f + jy, dw, dh);
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTexture(r, nullSpriteTexture, ScaleMode.StretchToFill, true);
                GUI.color = Color.white;
            }
            else
            {
                DrawScaryFace(sx, sy, dark, pale, alpha, t);
            }

            // Кровавые подтёки и рваные помехи поверх.
            for (int i = 0; i < 12; i++)
            {
                float x = (i + 0.5f) / 12f * w + sx;
                float len = (0.1f + Hash01(i * 7 + 3) * 0.6f) * h * Mathf.Clamp01(t * 2.5f);
                float bw = (0.004f + Hash01(i * 3 + 5) * 0.012f) * w;
                Fill(new Rect(x, sy, bw, len), new Color(0.5f, 0f, 0f), alpha * 0.8f);
            }
            for (int i = 0; i < 8; i++)
            {
                Fill(new Rect(sx + Rand() * w * 0.3f, sy + Rand() * h,
                    w * (0.2f + Rand() * 0.8f), (0.004f + Rand() * 0.02f) * h),
                    i % 2 == 0 ? new Color(0.9f, 0f, 0f) : Color.black, alpha * (0.2f + Rand() * 0.4f));
            }
        }

        private static void DrawBattle()
        {
            EnsureOverlayTextures();
            float w = Screen.width;
            float h = Screen.height;
            float t = Time.unscaledTime;

            // Кровавая пелена и пульс.
            Fill(new Rect(0f, 0f, w, h), new Color(0.03f, 0f, 0f), 0.88f);
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 7f);
            Fill(new Rect(0f, 0f, w, h), new Color(0.55f, 0f, 0f), 0.06f + pulse * 0.08f);

            // Кровавые края.
            float edge = h * 0.09f;
            Fill(new Rect(0f, 0f, w, edge), new Color(0.3f, 0f, 0f), 0.35f + pulse * 0.25f);
            Fill(new Rect(0f, h - edge, w, edge), new Color(0.3f, 0f, 0f), 0.35f + pulse * 0.25f);
            Fill(new Rect(0f, 0f, edge, h), new Color(0.3f, 0f, 0f), 0.35f + pulse * 0.25f);
            Fill(new Rect(w - edge, 0f, edge, h), new Color(0.3f, 0f, 0f), 0.35f + pulse * 0.25f);

            // Скан-линии.
            for (float y = 0f; y < h; y += 6f)
            {
                Fill(new Rect(0f, y, w, 1f), Color.black, 0.16f);
            }

            float shakeX = 0f;
            float shakeY = 0f;
            if (battleShake > 0f)
            {
                shakeX = (Rand() * 2f - 1f) * battleShake * 26f;
                shakeY = (Rand() * 2f - 1f) * battleShake * 26f;
            }

            DrawBigText("NULL", new Color(0.92f, 0.03f, 0.03f), 1f, 0.1f, 0.015f);
            DrawBigText(nullEnraged ? "ЯРОСТЬ" : "ОН СМОТРИТ", new Color(1f, 0.82f, 0.75f),
                0.8f + pulse * 0.2f, 0.028f, 0.125f);

            // Панель.
            float panelW = w * 0.56f;
            float panelH = h * 0.34f;
            float panelX = w * 0.5f - panelW * 0.5f + shakeX;
            float panelY = h * 0.22f + shakeY;
            Fill(new Rect(panelX, panelY, panelW, panelH), Color.black, 0.55f);
            Color frame = new Color(0.65f, 0f, 0f);
            Fill(new Rect(panelX, panelY, panelW, 2f), frame, 0.9f);
            Fill(new Rect(panelX, panelY + panelH - 2f, panelW, 2f), frame, 0.9f);
            Fill(new Rect(panelX, panelY, 2f, panelH), frame, 0.9f);
            Fill(new Rect(panelX + panelW - 2f, panelY, 2f, panelH), frame, 0.9f);

            float barW = panelW * 0.84f;
            float barH = Mathf.Max(18f, h * 0.026f);
            float bx = panelX + panelW * 0.08f;

            // NULL HP.
            float nullY = panelY + panelH * 0.1f;
            DrawBigText("NULL  " + Mathf.Max(0, nullHp) + " / " + NullMaxHp,
                Color.white, 1f, 0.026f, (nullY - h * 0.03f) / h);
            DrawSegmentedBar(new Rect(bx, nullY, barW, barH),
                Mathf.Clamp01(nullHp / (float)NullMaxHp),
                nullHitFlash > 0f ? Color.white : new Color(0.85f, 0.03f, 0.03f),
                new Color(0.12f, 0.02f, 0.02f));

            // HP игрока.
            float playerY = panelY + panelH * 0.42f;
            DrawBigText("ТЫ  " + Mathf.Max(0, playerHp) + " / " + PlayerMaxHp,
                Color.white, 1f, 0.026f, (playerY - h * 0.03f) / h);
            DrawSegmentedBar(new Rect(bx, playerY, barW, barH),
                Mathf.Clamp01(playerHp / (float)PlayerMaxHp),
                playerHitFlash > 0f ? Color.white : new Color(0.15f, 0.8f, 0.25f),
                new Color(0.02f, 0.1f, 0.03f));

            // Кулдаун атаки.
            float cdY = panelY + panelH * 0.66f;
            float cd = 1f - Mathf.Clamp01(playerAttackCooldown / 0.5f);
            Fill(new Rect(bx, cdY, barW, barH * 0.35f), new Color(0.1f, 0.1f, 0.1f), 1f);
            Fill(new Rect(bx, cdY, barW * cd, barH * 0.35f), new Color(0.95f, 0.75f, 0.2f), 1f);

            // Щит.
            float shY = cdY + barH * 0.5f;
            Fill(new Rect(bx, shY, barW, barH * 0.35f), new Color(0.05f, 0.05f, 0.12f), 1f);
            Fill(new Rect(bx, shY, barW * Mathf.Clamp01(playerShield / 1.2f), barH * 0.35f),
                new Color(0.25f, 0.5f, 1f), 1f);

            // Лог.
            if (battleLogTimer > 0f)
            {
                DrawBigText(battleLog, new Color(1f, 0.85f, 0.3f), 1f, 0.036f, 0.62f);
            }

            // Подсказки.
            DrawBigText("SPACE / ЛКМ - удар        SHIFT - защита",
                new Color(0.95f, 0.95f, 0.95f), 0.85f, 0.024f, 0.88f);

            // Вспышка при получении урона.
            if (playerHitFlash > 0f)
            {
                Fill(new Rect(0f, 0f, w, h), new Color(0.8f, 0f, 0f),
                    Mathf.Clamp01(playerHitFlash / 0.3f) * 0.35f);
            }

            GUI.color = Color.white;
        }

        private static void DrawSegmentedBar(Rect r, float value, Color fill, Color back)
        {
            Fill(r, back, 1f);
            int segments = 24;
            float gap = 2f;
            float sw = (r.width - gap * (segments - 1)) / segments;
            int on = Mathf.Clamp(Mathf.RoundToInt(value * segments), 0, segments);
            for (int i = 0; i < segments; i++)
            {
                Fill(new Rect(r.x + i * (sw + gap), r.y, sw, r.height),
                    i < on ? fill : new Color(0.07f, 0.02f, 0.02f), 1f);
            }
        }

        // Кроваво-глитчевый экран во время погони: красная пелена,
        // рваные полосы, скан-линии и редкие тусклые голубые пятна.
        private static void DrawSchoolGlitch()
        {
            EnsureOverlayTextures();
            float w = Screen.width;
            float h = Screen.height;

            Fill(new Rect(0f, 0f, w, h), new Color(0.5f, 0f, 0f), 0.14f);

            int bars = 14;
            for (int i = 0; i < bars; i++)
            {
                float y = Rand() * h;
                float bh = (0.002f + Rand() * 0.035f) * h;
                float bw = w * (0.15f + Rand() * 0.85f);
                float bx = Rand() * (w - bw);
                float rr = Rand();
                Color c = rr < 0.22f ? new Color(0.1f, 0.3f, 1f)
                    : (rr < 0.32f ? new Color(0.1f, 0.9f, 0.9f) : new Color(0.75f, 0f, 0f));
                Fill(new Rect(bx, y, bw, bh), c, 0.2f + Rand() * 0.5f);
            }

            if (Rand() < 0.2f)
            {
                Fill(new Rect(0f, 0f, w, h), new Color(0.9f, 0f, 0f), 0.18f);
            }

            for (int y = 0; y < h; y += 8)
            {
                Fill(new Rect(0f, y, w, 1f), Color.black, 0.12f);
            }

            if (Rand() < 0.35f)
            {
                Fill(new Rect(Rand() * w * 0.7f, Rand() * h * 0.7f, w * 0.3f, h * 0.3f),
                    new Color(0.05f, 0.15f, 0.6f), 0.1f);
            }

            GUI.color = Color.white;
        }

        private static void DrawFallbackFlash()
        {
            EnsureOverlayTextures();
            float alpha = Mathf.Clamp01(catchFlash / CatchFlashTime);
            GUI.color = new Color(0.8f, 0f, 0f, alpha * 0.55f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), flashTexture);
            GUI.color = Color.white;
        }

        private static float Rand()
        {
            return UnityEngine.Random.value;
        }

        private static float Hash01(int seed)
        {
            float v = Mathf.Sin(seed * 12.9898f) * 43758.5453f;
            return v - Mathf.Floor(v);
        }

        private static void Fill(Rect r, Color c, float a)
        {
            GUI.color = new Color(c.r, c.g, c.b, c.a * Mathf.Clamp01(a));
            GUI.DrawTexture(r, flashTexture);
        }

        private static void EnsureOverlayTextures()
        {
            if (flashTexture == null)
            {
                flashTexture = new Texture2D(1, 1);
                flashTexture.SetPixel(0, 0, Color.white);
                flashTexture.Apply();
            }
        }

        private static void DrawNoise(Rect full, Color tint, float alpha)
        {
            if (noiseTexture == null)
            {
                noiseTexture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                noiseTexture.filterMode = FilterMode.Point;
                noiseTexture.wrapMode = TextureWrapMode.Clamp;
            }
            Color32[] px = new Color32[64 * 64];
            for (int i = 0; i < px.Length; i++)
            {
                byte v = (byte)(Rand() * 255f);
                px[i] = new Color32(v, v, v, 255);
            }
            noiseTexture.SetPixels32(px);
            noiseTexture.Apply();
            GUI.color = new Color(tint.r, tint.g, tint.b, alpha * 0.9f);
            GUI.DrawTexture(full, noiseTexture);
        }

        private static void DrawCircle(Rect r, Color c, float a)
        {
            if (circleTexture == null)
            {
                circleTexture = BuildCircleTexture();
            }
            GUI.color = new Color(c.r, c.g, c.b, c.a * Mathf.Clamp01(a));
            GUI.DrawTexture(r, circleTexture);
        }

        private static Texture2D BuildCircleTexture()
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] px = new Color32[size * size];
            float cx = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - cx) / cx;
                    float dy = (y - cx) / cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    byte a = (byte)(Mathf.Clamp01(1f - d) * 255f);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static void DrawBigText(string text, Color c, float a, float sizeFactor, float offsetY)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }
            text = CheatLoc.T(text);
            GUIStyle style = new GUIStyle(GUI.skin.label);
            style.alignment = TextAnchor.MiddleCenter;
            style.fontStyle = FontStyle.Bold;
            style.fontSize = Mathf.Max(14, (int)(Screen.height * sizeFactor));
            style.wordWrap = true;
            GUI.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(a));
            GUI.Label(new Rect(0f, Screen.height * offsetY, Screen.width, Screen.height), text, style);
        }

        // ------------------------------------------------------------ snapshot

        private static void SnapshotWorld()
        {
            npcRefs.Clear();
            npcWasActive.Clear();
            happyBaldiRefs.Clear();
            happyBaldiWasActive.Clear();
            happyBaldiComps.Clear();
            if (ec != null && ec.Npcs != null)
            {
                for (int i = 0; i < ec.Npcs.Count; i++)
                {
                    NPC npc = ec.Npcs[i];
                    if (npc == null)
                    {
                        continue;
                    }
                    npcRefs.Add(npc);
                    npcWasActive.Add(npc.gameObject != null && npc.gameObject.activeSelf);
                }
            }

            notebookRefs.Clear();
            notebookWasCollected.Clear();
            notebookWasHidden.Clear();
            if (ec != null && ec.notebooks != null)
            {
                for (int i = 0; i < ec.notebooks.Count; i++)
                {
                    Notebook notebook = ec.notebooks[i];
                    if (notebook == null)
                    {
                        continue;
                    }
                    notebookRefs.Add(notebook);
                    notebookWasCollected.Add(notebook.collected);
                    notebookWasHidden.Add(notebook.hidden);
                }
            }

            savedFoundNotebooks = GetManagerInt("foundNotebooks", 0);
            savedMissedNotebooks = GetManagerInt("missedNotebooks", 0);
            savedAllNotebooksFound = GetManagerBool("allNotebooksFound", false);
            savedNotebookAngerVal = GetManagerFloat("notebookAngerVal", 1f);
            savedNotebookTotal = manager == null ? 0 : manager.NotebookTotal;

            SnapshotLights();
        }

        private static void SnapshotLights()
        {
            lightCells.Clear();
            lightWasOn.Clear();
            lightWasColor.Clear();
            lightWasStrength.Clear();
            lightsSnapshotted = false;
            ambientSaved = false;
            try
            {
                if (ec == null)
                {
                    return;
                }
                savedAmbient = GetAmbientLighting();
                ambientSaved = true;
                if (ec.lights != null)
                {
                    for (int i = 0; i < ec.lights.Count; i++)
                    {
                        Cell c = ec.lights[i];
                        if (c == null)
                        {
                            continue;
                        }
                        lightCells.Add(c);
                        lightWasOn.Add(c.lightOn);
                        lightWasColor.Add(c.lightColor);
                        lightWasStrength.Add(c.lightStrength);
                    }
                    lightsSnapshotted = true;
                }
            }
            catch (Exception)
            {
            }
        }

        private static void ClearSnapshots()
        {
            npcRefs.Clear();
            npcWasActive.Clear();
            happyBaldiRefs.Clear();
            happyBaldiWasActive.Clear();
            happyBaldiComps.Clear();
            npcScanTimer = 0f;
            notebookRefs.Clear();
            notebookWasCollected.Clear();
            notebookWasHidden.Clear();
            extraNotebookObjects.Clear();
            collectedPickups.Clear();
            ec = null;
            player = null;
            manager = null;
            baldi = null;
            savedFoundNotebooks = 0;
            savedMissedNotebooks = 0;
            savedAllNotebooksFound = false;
            savedNotebookAngerVal = 1f;
            savedNotebookTotal = 0;
            baldiSnapshot = false;
            baldiAnimators = null;
            baldiAnimatorSpeeds = null;
            catchCooldown = 0f;
            catchFlash = 0f;
            chaseTime = 0f;
            nullBob = 0f;
            inBattle = false;
            nullStunTime = 0f;
            playerHp = PlayerMaxHp;
            nullHp = NullMaxHp;
            blockSnapshot = false;
            lightsOff = false;
            bloodyApplied = false;
            voicePaused = false;
            baldiStarted = false;
            baldiAudioStarted = false;
            nullStarted = false;
            nullAudioStarted = false;
            musicStarted = false;
            tvSpeakStarted = false;
            voiceEndTime = 0f;
            nullVoiceEndTime = 0f;
            baldiVoiceAt = 0f;
            mouthTimer = 0f;
            mouthProbeTime = 0f;
            mouthProbeSprite = null;
            mouthAnimatorOk = false;
            mouthManual = false;
            tvMouthAnimator = null;
            mouthOriginalSprite = null;
            corridorCells.Clear();
            corridorCellSet.Clear();
            ClearNullRoute();
            hasLastCorridorPos = false;
            bsodaSlowTimer = 0f;
            bsodaPushCooldown = 0f;
            bsodaNotifyCooldown = 0f;
            bsodaPushVel = Vector3.zero;
            sodaLastPos.Clear();
        }

        // ------------------------------------------------------------ voice

        private static void StartVoiceOnTv()
        {
            if (baldiStarted)
            {
                return;
            }

            AudioClip clip = LoadBaldiClip();
            if (clip == null)
            {
                baldiStarted = true;
                baldiAudioStarted = true;
                timer = 0f;
                CheatUI.Notify("Голос Null Style не загружен", CheatUI.Warning);
                return;
            }

            BaldiTV tv = GetBaldiTv();
            if (tv == null)
            {
                return;
            }
            if (IsTvBusy(tv))
            {
                // ТВ занят другим объявлением; попробуем в следующем кадре.
                return;
            }

            baldiStarted = true;
            tvSpeakStarted = true;
            baldiAudioStarted = false;
            nullStarted = false;
            nullAudioStarted = false;
            timer = 0f;

            // ТВ нужен только для появления и анимации рта. Его звук глушим,
            // а слышимую озвучку пускаем через ec.audMan (как обычные ивенты).
            try
            {
                if (baldiSoundObject != null)
                {
                    UnityEngine.Object.Destroy(baldiSoundObject);
                }
                baldiSoundObject = MakeVoiceSound(clip, true);
                // Сбрасываем возможную «зависшую» очередь ТВ, затем запускаем анонс.
                try { tv.ReInit(); } catch (Exception) { }
                tv.AnnounceEvent(baldiSoundObject);
                MuteTvAudio();
            }
            catch (Exception)
            {
            }

            // AnnounceEvent: Exclamation(2.5с) → Static(0.25с) → BaldiSpeaks.
            // В момент старта речи на ТВ включаем слышимый голос Балди.
            baldiVoiceAt = 2.75f;
        }

        private static void PlayBaldiAnnouncement()
        {
            if (baldiClip == null)
            {
                return;
            }
            try
            {
                // Слышимый голос — только прямым AudioSource. audMan.PlaySingle
                // с рантайм-SoundObject в этой версии игры молча не играет:
                // устройство менеджера остаётся пустым, голос не слышно.
                PlayBaldiFallback(baldiClip);
            }
            catch (Exception)
            {
            }

            // Рот анимируем сами по точным кадрам клипа BaldiTVSpeak:
            // 12 спрайтов BaldiTVSpeech_Sheet_0..11, по 1/60 секунды на кадр,
            // цикл 0.2 с. Так анимация всегда одинаковая и не зависит от того,
            // смог ли родной Animator запустить состояние.
            try
            {
                Image img = GetBaldiImage();
                if (img != null && mouthOriginalSprite == null)
                {
                    mouthOriginalSprite = img.sprite;
                }
            }
            catch (Exception)
            {
            }
            SetBaldiImageVisible(true);
            StartMouthForClip(baldiClip);
        }

        // Прямое покадровое воспроизведение речи Балди под конкретный клип.
        private static void StartMouthForClip(AudioClip clip)
        {
            try
            {
                Sprite[] frames = GetTvSpeechFrames();
                if (frames == null || frames.Length < 2)
                {
                    // Нечего показывать — остаёмся на родном аниматоре.
                    Debug.Log("[NullStyle] mouth frames not found: " + (frames == null ? -1 : frames.Length));
                    return;
                }
                BaldiTV tv = GetBaldiTv();
                if (tv == null)
                {
                    return;
                }
                Image img = GetBaldiImage();
                if (img == null)
                {
                    return;
                }
                if (mouthDriver == null)
                {
                    GameObject go = new GameObject("OpenCodeCheats_MouthDriver");
                    go.hideFlags = HideFlags.HideAndDontSave;
                    mouthDriver = go.AddComponent<CheatMouthDriver>();
                }
                if (mouthOriginalSprite == null)
                {
                    mouthOriginalSprite = img.sprite;
                }
                // Родной Animator может писать в тот же Sprite в LateUpdate/Update,
                // из-за чего кадры дерутся. Пока говорим — ведём спрайт сами.
                Animator native = GetTvAnimator();
                if (native != null)
                {
                    native.enabled = false;
                }
                float[] envelope = BuildVoiceEnvelope(clip);
                mouthDriver.Bind(img, frames, mouthOriginalSprite, native, envelope);
                Debug.Log("[NullStyle] mouth frames: " + frames.Length +
                    ", image: " + img.name + ", envelope: " +
                    (envelope == null ? "none" : envelope.Length.ToString()) +
                    ", sprite: " + (mouthOriginalSprite == null ? "null" : mouthOriginalSprite.name));
            }
            catch (Exception)
            {
            }
        }

        private static void StopMouthAnimation()
        {
            try
            {
                if (mouthDriver != null)
                {
                    mouthDriver.Stop();
                }
            }
            catch (Exception)
            {
            }
        }

        // Громкость голоса по кадрам 60 Гц: рот открывается на громких слогах
        // и закрывается в паузах, поэтому анимация идёт в такт озвучке.
        private static float[] BuildVoiceEnvelope(AudioClip clip)
        {
            try
            {
                if (clip == null || clip.samples <= 0 || clip.channels <= 0)
                {
                    return null;
                }
                int channels = clip.channels;
                float[] data = new float[clip.samples * channels];
                if (!clip.GetData(data, 0))
                {
                    return null;
                }
                int perFrame = Mathf.Max(1, clip.frequency / 60);
                int count = (clip.samples + perFrame - 1) / perFrame;
                float[] env = new float[count];
                float max = 0.0001f;
                int pos = 0;
                for (int f = 0; f < count; f++)
                {
                    int n = Mathf.Min(perFrame, clip.samples - f * perFrame);
                    if (n <= 0)
                    {
                        break;
                    }
                    double sum = 0.0;
                    for (int i = 0; i < n; i++)
                    {
                        float s = 0f;
                        for (int c = 0; c < channels; c++)
                        {
                            s += data[pos + i * channels + c];
                        }
                        s /= channels;
                        sum += s * s;
                    }
                    pos += n * channels;
                    float rms = (float)Math.Sqrt(sum / n);
                    env[f] = rms;
                    if (rms > max)
                    {
                        max = rms;
                    }
                }
                for (int i = 0; i < env.Length; i++)
                {
                    float v = (float)Math.Pow(env[i] / max, 0.5) * 1.25f;
                    env[i] = v > 1f ? 1f : v;
                }
                // Лёгкое сглаживание, чтобы рот не дёргался на каждом шуме.
                float[] smooth = new float[env.Length];
                for (int i = 0; i < env.Length; i++)
                {
                    float a = env[Mathf.Max(0, i - 1)];
                    float b = env[i];
                    float c = env[Mathf.Min(env.Length - 1, i + 1)];
                    smooth[i] = (a + b + c) / 3f;
                }
                return smooth;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Sprite[] GetTvSpeechFrames()
        {
            if (tvSpeechFrames != null)
            {
                return tvSpeechFrames;
            }
            try
            {
                Sprite[] all = Resources.FindObjectsOfTypeAll<Sprite>();
                List<Sprite> frames = new List<Sprite>();
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].name != null &&
                        all[i].name.StartsWith("BaldiTVSpeech_Sheet_", StringComparison.OrdinalIgnoreCase))
                    {
                        frames.Add(all[i]);
                    }
                }
                frames.Sort(delegate(Sprite a, Sprite b)
                {
                    return SpeechFrameIndex(a).CompareTo(SpeechFrameIndex(b));
                });
                // В памяти может оказаться несколько копий одного кадра
                // (атласы, повторная загрузка) — оставляем по одному на индекс.
                List<Sprite> unique = new List<Sprite>();
                int last = -1;
                for (int i = 0; i < frames.Count; i++)
                {
                    int idx = SpeechFrameIndex(frames[i]);
                    if (idx == last)
                    {
                        continue;
                    }
                    last = idx;
                    unique.Add(frames[i]);
                }
                tvSpeechFrames = unique.ToArray();
            }
            catch (Exception)
            {
                tvSpeechFrames = new Sprite[0];
            }
            return tvSpeechFrames;
        }

        private static int SpeechFrameIndex(Sprite sprite)
        {
            try
            {
                string n = sprite == null ? null : sprite.name;
                if (n == null)
                {
                    return 0;
                }
                int i = n.LastIndexOf('_');
                int v;
                if (i >= 0 && int.TryParse(n.Substring(i + 1), out v))
                {
                    return v;
                }
            }
            catch (Exception)
            {
            }
            return 0;
        }

        private static void SetBaldiImageVisible(bool visible)
        {
            try
            {
                Image img = GetBaldiImage();
                if (img != null)
                {
                    img.enabled = visible;
                }
            }
            catch (Exception)
            {
            }
        }

        private static Image GetBaldiImage()
        {
            try
            {
                BaldiTV tv = GetBaldiTv();
                if (tv == null)
                {
                    return null;
                }
                // Штатное поле игры.
                FieldInfo f = Compat.ResolveField(typeof(BaldiTV), "baldiImage",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                Image img = f == null ? null : f.GetValue(tv) as Image;
                if (img != null)
                {
                    return img;
                }
                // Резерв: ищем объект, который анимирует клип BaldiTVSpeak.
                if (tv.transform != null)
                {
                    Image[] all = tv.transform.GetComponentsInChildren<Image>(true);
                    for (int i = 0; i < all.Length; i++)
                    {
                        if (all[i] != null && all[i].gameObject != null &&
                            all[i].gameObject.name.IndexOf("BaldiTVImage", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            return all[i];
                        }
                    }
                }
            }
            catch (Exception)
            {
            }
            return null;
        }

        private static void PlayTvMouth()
        {
            Animator anim = GetTvAnimator();
            if (anim == null)
            {
                return;
            }
            try
            {
                if (!anim.enabled)
                {
                    anim.enabled = true;
                }
                if (anim.gameObject != null && !anim.gameObject.activeSelf)
                {
                    anim.gameObject.SetActive(true);
                }
                anim.Play("BaldiTVSpeak", -1, 0f);
            }
            catch (Exception)
            {
            }
        }

        // Аниматор рта — это НЕ baldiTvAnimator (у него контроллер движения ТВ:
        // BaldiTV_Up/Down/Idle). Рот анимирует отдельный Animator на объекте
        // BaldiTVImage, чей контроллер содержит клип/состояние "BaldiTVSpeak".
        private static Animator GetTvAnimator()
        {
            if (tvMouthAnimator != null)
            {
                return tvMouthAnimator;
            }
            try
            {
                BaldiTV tv = GetBaldiTv();
                if (tv == null)
                {
                    return null;
                }

                // 1) Штатный путь игры: AudioManagerAnimator для ТВ знает свой Animator.
                AudioManager tvAudio = GetTvAudioManager();
                if (tvAudio != null)
                {
                    FieldInfo af = Compat.ResolveField(tvAudio.GetType(), "animator",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (af != null && typeof(Animator).IsAssignableFrom(af.FieldType))
                    {
                        Animator a = af.GetValue(tvAudio) as Animator;
                        if (a != null && HasTvSpeakClip(a))
                        {
                            tvMouthAnimator = a;
                            LogTvAnimator("audio", a);
                            return a;
                        }
                    }
                }

                // 2) Аниматор прямо на изображении Балди.
                FieldInfo imgField = Compat.ResolveField(typeof(BaldiTV), "baldiImage",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                Image img = imgField == null ? null : imgField.GetValue(tv) as Image;
                if (img != null && img.gameObject != null)
                {
                    Animator a = img.gameObject.GetComponent<Animator>();
                    if (a != null && HasTvSpeakClip(a))
                    {
                        tvMouthAnimator = a;
                        LogTvAnimator("image", a);
                        return a;
                    }
                    Animator[] under = img.gameObject.GetComponentsInChildren<Animator>(true);
                    for (int i = 0; i < under.Length; i++)
                    {
                        if (under[i] != null && HasTvSpeakClip(under[i]))
                        {
                            tvMouthAnimator = under[i];
                            LogTvAnimator("image-child", under[i]);
                            return under[i];
                        }
                    }
                }

                // 3) Любой аниматор в иерархии ТВ с клипом речи.
                Animator[] all = tv.GetComponentsInChildren<Animator>(true);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && HasTvSpeakClip(all[i]))
                    {
                        tvMouthAnimator = all[i];
                        LogTvAnimator("tv-hierarchy", all[i]);
                        return all[i];
                    }
                }
            }
            catch (Exception)
            {
            }
            return null;
        }

        private static bool HasTvSpeakClip(Animator anim)
        {
            try
            {
                RuntimeAnimatorController c = anim.runtimeAnimatorController;
                if (c == null || c.animationClips == null)
                {
                    return false;
                }
                AnimationClip[] clips = c.animationClips;
                for (int i = 0; i < clips.Length; i++)
                {
                    if (clips[i] != null && clips[i].name != null &&
                        clips[i].name.IndexOf("BaldiTVSpeak", StringComparison.OrdinalIgnoreCase) >= 0)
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

        private static void LogTvAnimator(string where, Animator anim)
        {
            try
            {
                string clips = "";
                RuntimeAnimatorController c = anim.runtimeAnimatorController;
                if (c != null && c.animationClips != null)
                {
                    AnimationClip[] arr = c.animationClips;
                    for (int i = 0; i < arr.Length; i++)
                    {
                        if (arr[i] != null)
                        {
                            clips += (clips.Length == 0 ? "" : ", ") + arr[i].name;
                        }
                    }
                }
                Debug.Log("[NullStyle] mouth animator (" + where + "): " + anim.name +
                    " | clips: " + clips);
            }
            catch (Exception)
            {
            }
        }

        private static void StopMouth()
        {
            StopMouthAnimation();
            SetBaldiImageVisible(false);
        }

        private static void StartNullVoice()
        {
            if (nullStarted)
            {
                return;
            }
            nullStarted = true;
            nullAudioStarted = false;
            LoadNullClip();
        }

        private static SoundObject MakeVoiceSound(AudioClip clip, bool animate)
        {
            SoundObject so = ScriptableObject.CreateInstance<SoundObject>();
            so.soundClip = clip;
            so.soundKey = "Vfx_NULL";
            so.subtitle = false;
            so.volumeMultiplier = 1f;
            so.addToMemory = false;
            // Для ТВ: включает Animator-анимацию рта в AudioManagerAnimator.
            so.hasAnimation = animate;

            // Берём маршрутизацию (mixer group / тип звука) у настоящей озвучки ивента,
            // чтобы голос звучал как остальные озвучки.
            try
            {
                SoundObject template = GetEventVoiceTemplate();
                if (template != null)
                {
                    so.soundType = template.soundType;
                    so.mixerOverride = template.mixerOverride;
                }
            }
            catch (Exception)
            {
            }
            return so;
        }

        private static SoundObject GetEventVoiceTemplate()
        {
            try
            {
                if (ec == null)
                {
                    return null;
                }
                FieldInfo f = Compat.ResolveField(typeof(EnvironmentController), "audEventNotification",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                SoundObject so = f == null ? null : f.GetValue(ec) as SoundObject;
                if (so != null)
                {
                    return so;
                }
                List<RandomEvent> all = GetEventListPublic();
                if (all != null)
                {
                    for (int i = 0; i < all.Count; i++)
                    {
                        if (all[i] != null && all[i].EventIntro != null)
                        {
                            return all[i].EventIntro;
                        }
                    }
                }
            }
            catch (Exception)
            {
            }
            return null;
        }

        private static List<RandomEvent> GetEventListPublic()
        {
            try
            {
                FieldInfo f = Compat.ResolveField(typeof(EnvironmentController), "events",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                return f == null || ec == null ? null : f.GetValue(ec) as List<RandomEvent>;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static AudioManager GetEnvironmentAudioManager()
        {
            try
            {
                FieldInfo f = Compat.ResolveField(typeof(EnvironmentController), "audMan",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                return f == null || ec == null ? null : f.GetValue(ec) as AudioManager;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void PlayNullAnnouncement()
        {
            if (nullClip == null)
            {
                return;
            }
            try
            {
                // Прямой AudioSource вместо audMan.PlaySingle (см. PlayBaldiAnnouncement).
                PlayNullFallback(nullClip);
            }
            catch (Exception)
            {
            }
        }

        private static bool IsTvBusy(BaldiTV tv)
        {
            try
            {
                FieldInfo field = Compat.ResolveField(typeof(BaldiTV), "busy",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (field != null)
                {
                    object value = field.GetValue(tv);
                    if (value is bool)
                    {
                        return (bool)value;
                    }
                }
            }
            catch (Exception)
            {
            }
            return false;
        }

        private static void TryStartTvLipSync(AudioClip clip)
        {
            BaldiTV tv = GetBaldiTv();
            if (tv == null || clip == null)
            {
                return;
            }

            try
            {
                if (baldiSoundObject != null)
                {
                    UnityEngine.Object.Destroy(baldiSoundObject);
                }
                baldiSoundObject = ScriptableObject.CreateInstance<SoundObject>();
                baldiSoundObject.soundClip = clip;
                baldiSoundObject.soundKey = "Vfx_NULL";
                baldiSoundObject.subtitle = false;

                AudioManager audio = GetTvAudioManager();
                if (audio != null)
                {
                    try { audio.FlushQueue(true); } catch (Exception) { }

                    try { audio.volumeModifier = 0f; } catch (Exception) { }
                    try
                    {
                        FieldInfo volMul = Compat.ResolveField(typeof(AudioManager), "volumeMultiplier",
                            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        if (volMul != null) volMul.SetValue(audio, 0f);
                    }
                    catch (Exception) { }

                    try
                    {
                        if (audio.audioDevice != null)
                        {
                            audio.audioDevice.mute = true;
                            audio.audioDevice.volume = 0f;
                            audio.audioDevice.spatialBlend = 0f;
                            audio.audioDevice.bypassEffects = true;
                            audio.audioDevice.bypassListenerEffects = true;
                            audio.audioDevice.bypassReverbZones = true;
                        }
                    }
                    catch (Exception) { }
                }

                tv.Speak(baldiSoundObject);

                MuteTvAudio();
            }
            catch (Exception)
            {
            }
        }

        private static void StartBaldiAudioIfNeeded()
        {
            if (baldiAudioStarted)
            {
                return;
            }
            if (baldiClip == null)
            {
                baldiAudioStarted = true;
                return;
            }
            PlayBaldiFallback(baldiClip);
            baldiAudioStarted = true;
        }

        private static void StartNullAudioIfNeeded()
        {
            if (nullAudioStarted)
            {
                return;
            }
            if (nullClip == null)
            {
                nullAudioStarted = true;
                return;
            }
            PlayNullFallback(nullClip);
            nullAudioStarted = true;
        }

        private static void MuteTvAudio()
        {
            AudioManager audio = GetTvAudioManager();
            if (audio == null)
            {
                return;
            }
            try { audio.volumeModifier = 0f; } catch (Exception) { }
            try
            {
                FieldInfo volMul = Compat.ResolveField(typeof(AudioManager), "volumeMultiplier",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (volMul != null) volMul.SetValue(audio, 0f);
            }
            catch (Exception) { }
            try
            {
                if (audio.audioDevice != null)
                {
                    audio.audioDevice.mute = true;
                    audio.audioDevice.volume = 0f;
                }
            }
            catch (Exception) { }
        }

        private static void RestoreTvAudio()
        {
            AudioManager audio = GetTvAudioManager();
            if (audio == null)
            {
                return;
            }
            try { audio.volumeModifier = 1f; } catch (Exception) { }
            try
            {
                FieldInfo volMul = Compat.ResolveField(typeof(AudioManager), "volumeMultiplier",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (volMul != null) volMul.SetValue(audio, 1f);
            }
            catch (Exception) { }
            try
            {
                if (audio.audioDevice != null)
                {
                    audio.audioDevice.mute = false;
                    audio.audioDevice.volume = 1f;
                }
            }
            catch (Exception) { }
        }

        private static void PlayBaldiFallback(AudioClip clip)
        {
            if (baldiSource != null)
            {
                UnityEngine.Object.Destroy(baldiSource.gameObject);
                baldiSource = null;
            }
            GameObject go = new GameObject("OpenCodeCheats_BaldiVoice");
            go.hideFlags = HideFlags.HideAndDontSave;
            baldiSource = go.AddComponent<AudioSource>();
            baldiSource.clip = clip;
            baldiSource.playOnAwake = false;
            baldiSource.loop = false;
            baldiSource.spatialBlend = 0f;
            baldiSource.volume = 1f;
            baldiSource.pitch = 1f;
            baldiSource.priority = 0;
            baldiSource.bypassEffects = true;
            baldiSource.bypassListenerEffects = true;
            baldiSource.bypassReverbZones = true;
            baldiSource.ignoreListenerPause = true;
            baldiSource.Play();
            // Страховка: источник не должен остаться на паузе, если PauseVoice
            // успел сработать в вызове раньше нас (меню в момент старта события).
            baldiSource.UnPause();
        }

        private static void PlayNullFallback(AudioClip clip)
        {
            if (nullSource != null)
            {
                UnityEngine.Object.Destroy(nullSource.gameObject);
                nullSource = null;
            }
            GameObject go = new GameObject("OpenCodeCheats_NullVoice");
            go.hideFlags = HideFlags.HideAndDontSave;
            nullSource = go.AddComponent<AudioSource>();
            nullSource.clip = clip;
            nullSource.playOnAwake = false;
            nullSource.loop = false;
            nullSource.spatialBlend = 0f;
            nullSource.volume = 1f;
            nullSource.pitch = 1f;
            nullSource.priority = 0;
            nullSource.bypassEffects = true;
            nullSource.bypassListenerEffects = true;
            nullSource.bypassReverbZones = true;
            nullSource.ignoreListenerPause = true;
            nullSource.Play();
            nullSource.UnPause();
        }

        private static void PauseVoice(bool pause)
        {
            // Пауза обоих голосовых источников (Балди и Нулл), а не только первого.
            if (baldiSource != null)
            {
                try
                {
                    if (pause)
                    {
                        baldiSource.Pause();
                    }
                    else
                    {
                        baldiSource.UnPause();
                    }
                }
                catch (Exception)
                {
                }
            }
            if (nullSource != null)
            {
                try
                {
                    if (pause)
                    {
                        nullSource.Pause();
                    }
                    else
                    {
                        nullSource.UnPause();
                    }
                }
                catch (Exception)
                {
                }
            }
            voicePaused = pause;

            if (baldiSource == null && nullSource == null)
            {
                AudioManager tvAudio = GetTvAudioManager();
                if (tvAudio != null)
                {
                    try
                    {
                        tvAudio.Pause(pause);
                    }
                    catch (Exception)
                    {
                    }
                }
            }
        }

        private static void StopVoice()
        {
            if (baldiSource != null)
            {
                try
                {
                    baldiSource.Stop();
                }
                catch (Exception)
                {
                }
                UnityEngine.Object.Destroy(baldiSource.gameObject);
                baldiSource = null;
            }
            if (nullSource != null)
            {
                try
                {
                    nullSource.Stop();
                }
                catch (Exception)
                {
                }
                UnityEngine.Object.Destroy(nullSource.gameObject);
                nullSource = null;
            }

            AudioManager tvAudio = GetTvAudioManager();
            if (tvAudio != null)
            {
                try
                {
                    tvAudio.FlushQueue(true);
                }
                catch (Exception)
                {
                }
            }
            AudioManager envAudio = GetEnvironmentAudioManager();
            if (envAudio != null)
            {
                try
                {
                    envAudio.FlushQueue(true);
                }
                catch (Exception)
                {
                }
            }
            RestoreTvAudio();

            if (baldiSoundObject != null)
            {
                try
                {
                    UnityEngine.Object.Destroy(baldiSoundObject);
                }
                catch (Exception)
                {
                }
                baldiSoundObject = null;
            }
            if (baldiAnnounceSound != null)
            {
                try
                {
                    UnityEngine.Object.Destroy(baldiAnnounceSound);
                }
                catch (Exception)
                {
                }
                baldiAnnounceSound = null;
            }

            voicePaused = false;
            mouthTimer = 0f;
            mouthProbeTime = 0f;
            mouthProbeSprite = null;
            mouthAnimatorOk = false;
            mouthManual = false;
            StopMouthAnimation();
            if (mouthDriver != null)
            {
                try
                {
                    UnityEngine.Object.Destroy(mouthDriver.gameObject);
                }
                catch (Exception)
                {
                }
                mouthDriver = null;
            }
            mouthOriginalSprite = null;
        }

        private static void StopMusic()
        {
            if (musicSource == null)
            {
                musicStarted = false;
                return;
            }
            try
            {
                musicSource.Stop();
            }
            catch (Exception)
            {
            }
            UnityEngine.Object.Destroy(musicSource.gameObject);
            musicSource = null;
            musicStarted = false;
        }

        private static void StartMusic()
        {
            if (musicStarted || musicSource != null)
            {
                return;
            }
            if (musicClip == null)
            {
                LoadMusicClip();
            }
            if (musicClip == null)
            {
                return;
            }

            GameObject go = new GameObject("OpenCodeCheats_NullStyleMusic");
            go.hideFlags = HideFlags.HideAndDontSave;
            musicSource = go.AddComponent<AudioSource>();
            musicSource.clip = musicClip;
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.spatialBlend = 0f;
            musicSource.volume = 0.44f;
            // Замедление мелодии «немного».
            musicSource.pitch = 0.85f;
            musicSource.priority = 0;
            musicSource.bypassEffects = false;
            musicSource.bypassListenerEffects = false;
            musicSource.bypassReverbZones = false;
            musicSource.ignoreListenerPause = true;
            AddReverbFilter(musicSource);
            musicSource.Play();
            musicStarted = true;
        }

        private static void AddReverbFilter(AudioSource src)
        {
            try
            {
                AudioReverbFilter reverb = src.gameObject.AddComponent<AudioReverbFilter>();
                reverb.reverbPreset = AudioReverbPreset.Hallway;
                reverb.dryLevel = -600f;
                reverb.room = -200f;
                reverb.roomHF = -400f;
                reverb.decayTime = 3.2f;
                reverb.decayHFRatio = 0.6f;
                reverb.reflectionsLevel = -400f;
                reverb.reverbLevel = 250f;
            }
            catch (Exception)
            {
            }
        }

        private static bool UseEnglishVoice()
        {
            // Русская озвучка — только для русского интерфейса; для всех
            // остальных языков берём английские клипы (как в играх с EN VA).
            return !CheatLoc.IsRussian;
        }

        private static AudioClip LoadBaldiClip()
        {
            bool english = UseEnglishVoice();
            if (baldiClip != null && baldiClipEnglish == english)
            {
                return baldiClip;
            }
            if (baldiClip != null)
            {
                UnityEngine.Object.Destroy(baldiClip);
                baldiClip = null;
            }
            baldiClipEnglish = english;
            // Имя клипа = имя Animator-состояния рта на BaldiTV ("BaldiTVSpeak").
            return LoadVoiceResource(english ? BaldiVoiceEnResource : BaldiVoiceResource, ref baldiClip, "BaldiTVSpeak");
        }

        private static AudioClip LoadOutroClip()
        {
            bool english = UseEnglishVoice();
            if (outroClip != null && outroClipEnglish == english)
            {
                return outroClip;
            }
            if (outroClip != null)
            {
                UnityEngine.Object.Destroy(outroClip);
                outroClip = null;
            }
            outroClipEnglish = english;
            // Имя как у состояния рта ТВ, чтобы не было предупреждений аниматора.
            // Английская версия аутро — та же реплика Балди из BaldiVoiceEn.
            return LoadVoiceResource(english ? BaldiVoiceEnResource : OutroVoiceResource, ref outroClip, "BaldiTVSpeak");
        }

        private static AudioClip LoadNullClip()
        {
            bool english = UseEnglishVoice();
            if (nullClip != null && nullClipEnglish == english)
            {
                return nullClip;
            }
            if (nullClip != null)
            {
                UnityEngine.Object.Destroy(nullClip);
                nullClip = null;
            }
            nullClipEnglish = english;
            return LoadVoiceResource(english ? NullVoiceEnResource : NullVoiceResource, ref nullClip, "OpenCodeCheats_NullVoice");
        }

        private static AudioClip LoadMusicClip()
        {
            if (musicClip != null)
            {
                return musicClip;
            }
            return LoadVoiceResource(NullStyleMusicResource, ref musicClip, "OpenCodeCheats_NullStyleMusic");
        }

        // Пугающий звук "Pitch Drop", который слышно по всей школе (2D, 34%).
        private static AudioClip LoadScaryClip()
        {
            if (scaryClip != null)
            {
                return scaryClip;
            }
            return LoadVoiceResource(ScaryPitchResource, ref scaryClip, "OpenCodeCheats_ScaryPitch");
        }

        private static void StartScareSound()
        {
            if (scareSource != null)
            {
                return;
            }
            if (scaryClip == null)
            {
                LoadScaryClip();
            }
            if (scaryClip == null)
            {
                return;
            }
            try
            {
                GameObject go = new GameObject("OpenCodeCheats_NullScare");
                go.hideFlags = HideFlags.HideAndDontSave;
                scareSource = go.AddComponent<AudioSource>();
                scareSource.clip = scaryClip;
                scareSource.playOnAwake = false;
                scareSource.loop = true;
                scareSource.spatialBlend = 0f; // на всю школу, без затухания
                scareSource.volume = 0.34f;    // 34% как просил пользователь
                scareSource.pitch = 1f;
                scareSource.priority = 0;
                scareSource.bypassEffects = false;
                scareSource.bypassListenerEffects = false;
                scareSource.bypassReverbZones = false;
                scareSource.ignoreListenerPause = true;
                AddReverbFilter(scareSource);
                scareSource.Play();
            }
            catch (Exception)
            {
                scareSource = null;
            }
        }

        private static void StopScareSound()
        {
            if (scareSource == null)
            {
                return;
            }
            try
            {
                scareSource.Stop();
            }
            catch (Exception)
            {
            }
            try
            {
                UnityEngine.Object.Destroy(scareSource.gameObject);
            }
            catch (Exception)
            {
            }
            scareSource = null;
        }

        private static AudioClip LoadVoiceResource(string resourceName, ref AudioClip clipOut, string clipName)
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                Stream stream = asm.GetManifestResourceStream(resourceName);
                if (stream == null)
                {
                    string[] names = asm.GetManifestResourceNames();
                    for (int i = 0; i < names.Length; i++)
                    {
                        if (names[i].EndsWith(resourceName.Substring(resourceName.LastIndexOf('.') + 1), StringComparison.OrdinalIgnoreCase))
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
                // Ресурс упакован gzip'ом при сборке — распаковываем без потерь.
                if (data.Length > 2 && data[0] == 0x1f && data[1] == 0x8b)
                {
                    data = Gunzip(data);
                    if (data == null)
                    {
                        return null;
                    }
                }
                if (data.Length < 44)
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
                    if (size < 0)
                    {
                        break;
                    }
                    if (id == "fmt " && pos + 24 <= data.Length)
                    {
                        channels = BitConverter.ToInt16(data, pos + 10);
                        sampleRate = BitConverter.ToInt32(data, pos + 12);
                        bits = BitConverter.ToInt16(data, pos + 22);
                    }
                    else if (id == "data")
                    {
                        dataOffset = pos + 8;
                        dataSize = Math.Min(size, data.Length - dataOffset);
                        break;
                    }
                    pos += 8 + size + (size & 1);
                }

                if (channels <= 0 || sampleRate <= 0 || bits != 16 || dataSize <= 1)
                {
                    return null;
                }

                int frameCount = dataSize / (2 * channels);
                if (frameCount <= 0)
                {
                    return null;
                }

                float[] samples = new float[frameCount];
                for (int i = 0; i < frameCount; i++)
                {
                    int index = dataOffset + i * 2 * channels;
                    int sum = 0;
                    for (int c = 0; c < channels; c++)
                    {
                        sum += BitConverter.ToInt16(data, index + c * 2);
                    }
                    samples[i] = (sum / (float)channels) / 32768f;
                }

                AudioClip clip = AudioClip.Create(clipName, frameCount, 1, sampleRate, false);
                clip.SetData(samples, 0);
                clipOut = clip;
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
                using (GZipStream gz = new GZipStream(input, CompressionMode.Decompress))
                using (MemoryStream output = new MemoryStream())
                {
                    byte[] buffer = new byte[81920];
                    int read;
                    while ((read = gz.Read(buffer, 0, buffer.Length)) > 0)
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

        // ------------------------------------------------------------ world

        private static void StopActiveEvents()
        {
            try
            {
                if (ec != null && ec.CurrentEventTypes != null && ec.CurrentEventTypes.Count > 0)
                {
                    CheatEvents.StopAllEvents();
                }
            }
            catch (Exception)
            {
            }
        }

        private static void FreezeBaldi()
        {
            baldi = ec == null ? null : ec.GetBaldi();
            if (baldi == null)
            {
                return;
            }

            // Снимок берём один раз: вызов каждый кадр (ReplaceBaldiWithCorpse)
            // не должен затирать сохранённые скорости аниматоров нулями.
            bool first = !baldiSnapshot;
            if (first)
            {
                baldiSnapshot = true;
                baldiSavedAnger = GetBaldiAnger();
                baldiSavedBaseAnger = baldi.baseAnger;
                baldiSavedEnabled = baldi.enabled;

                Entity savedEntity = baldi.Navigator == null ? null : baldi.Navigator.Entity;
                if (savedEntity != null)
                {
                    baldiSavedFrozen = savedEntity.Frozen;
                }

                baldiAnimators = baldi.GetComponentsInChildren<Animator>(true);
                baldiAnimatorSpeeds = new float[baldiAnimators.Length];
                for (int i = 0; i < baldiAnimators.Length; i++)
                {
                    baldiAnimatorSpeeds[i] = baldiAnimators[i] == null ? 0f : baldiAnimators[i].speed;
                }
            }

            Entity entity = baldi.Navigator == null ? null : baldi.Navigator.Entity;
            if (entity != null)
            {
                entity.SetFrozen(true);
            }

            try
            {
                if (baldi.AudMan != null)
                {
                    baldi.AudMan.FlushQueue(true);
                }
            }
            catch (Exception)
            {
            }

            if (baldiAnimators != null)
            {
                for (int i = 0; i < baldiAnimators.Length; i++)
                {
                    if (baldiAnimators[i] != null)
                    {
                        baldiAnimators[i].speed = 0f;
                    }
                }
            }
        }

        // Труп вместо Балди: на этаже Null Style живого Балди нет (его заменяет
        // кровавый труп у лифта). Единственное исключение - погоня Балди в
        // финале секретного этажа (finaleActive): там Балди живой.
        private static void ReplaceBaldiWithCorpse()
        {
            if (ec == null || finaleActive || Style99Manager.BaldiStaysAlive)
            {
                return;
            }
            Baldi b = null;
            try { b = ec.GetBaldi(); } catch (Exception) { }
            if (b == null)
            {
                b = baldi;
            }
            if (b == null || b.gameObject == null)
            {
                return;
            }
            if (ReferenceEquals(b, finaleBaldi) || ShouldKeepNpcAlive(b))
            {
                return;
            }
            FreezeBaldi();
            HideNpc(b);
            try { b.enabled = false; } catch (Exception) { }
        }

        private static Type FindHappyBaldiType()
        {
            if (happyBaldiTypeSearched)
            {
                return happyBaldiType;
            }
            happyBaldiTypeSearched = true;
            try
            {
                Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < assemblies.Length; i++)
                {
                    try
                    {
                        Type t = assemblies[i].GetType("HappyBaldi");
                        if (t != null)
                        {
                            happyBaldiType = t;
                            break;
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
            }
            catch (Exception)
            {
            }
            return happyBaldiType;
        }

        private static void HideHappyBaldis()
        {
            for (int i = 0; i < happyBaldiRefs.Count; i++)
            {
                GameObject hg = happyBaldiRefs[i];
                if (hg != null && hg.activeSelf)
                {
                    hg.SetActive(false);
                }
            }
            for (int i = 0; i < happyBaldiComps.Count; i++)
            {
                Behaviour bh = happyBaldiComps[i] as Behaviour;
                if (bh != null && bh.enabled)
                {
                    try { bh.enabled = false; } catch (Exception) { }
                }
            }
        }

        private static void RestoreBaldi()
        {
            if (!baldiSnapshot)
            {
                return;
            }

            if (baldi != null)
            {
                if (baldiAnimators != null)
                {
                    for (int i = 0; i < baldiAnimators.Length; i++)
                    {
                        if (baldiAnimators[i] != null)
                        {
                            baldiAnimators[i].speed = baldiAnimatorSpeeds[i];
                        }
                    }
                }

                Entity entity = baldi.Navigator == null ? null : baldi.Navigator.Entity;
                if (entity != null)
                {
                    entity.SetFrozen(baldiSavedFrozen);
                }
                SetBaldiAnger(baldiSavedAnger);
                baldi.baseAnger = baldiSavedBaseAnger;
                try { baldi.enabled = baldiSavedEnabled; } catch (Exception) { }
            }

            baldiSnapshot = false;
            baldiAnimators = null;
            baldiAnimatorSpeeds = null;
            baldi = null;
        }

        // Прячет всех персонажей, кроме Null. Вызывается каждый кадр погони,
        // поэтому даже вновь появившиеся NPC исчезают сразу.
        private static void HideNpcs()
        {
            if (ec == null)
            {
                return;
            }

            if (ec.Npcs != null)
            {
                for (int i = 0; i < ec.Npcs.Count; i++)
                {
                    HideNpc(ec.Npcs[i]);
                }
            }

            // Балди может быть не в списке NPC — прячем отдельно.
            if (baldi == null)
            {
                try { baldi = ec.GetBaldi(); } catch (Exception) { }
            }
            HideNpc(baldi);
            // Живого Балди заменяет его труп у входа (кроме финала F6).
            ReplaceBaldiWithCorpse();

            // Уже найденные сканом NPC (в т.ч. приветственный Балди интро)
            // прячем каждый кадр, а не только в момент скана: если игра
            // включит их снова, видимость продлится не дольше кадра.
            for (int i = 0; i < npcRefs.Count; i++)
            {
                HideNpc(npcRefs[i]);
            }
            HideHappyBaldis();

            // Раз в 0.15 c подчищаем вообще всех NPC в сцене.
            npcScanTimer -= Time.unscaledDeltaTime;
            if (npcScanTimer > 0f)
            {
                return;
            }
            npcScanTimer = 0.15f;
            try
            {
                NPC[] all = Resources.FindObjectsOfTypeAll<NPC>();
                for (int i = 0; i < all.Length; i++)
                {
                    NPC npc = all[i];
                    if (npc == null || npc.gameObject == null)
                    {
                        continue;
                    }
                    // Только объекты из сцены, не префабы/ассеты.
                    if (!npc.gameObject.scene.IsValid())
                    {
                        continue;
                    }
                    HideNpc(npc);
                }
                // Приветственный Балди может жить отдельным объектом вне ec.Npcs.
                Baldi[] allBaldis = Resources.FindObjectsOfTypeAll<Baldi>();
                for (int i = 0; i < allBaldis.Length; i++)
                {
                    Baldi b = allBaldis[i];
                    if (b == null || b.gameObject == null || !b.gameObject.scene.IsValid())
                    {
                        continue;
                    }
                    HideNpc(b);
                }
                // HappyBaldi приветствия у лифта: отдельный тип, прячем и
                // выключаем компонент, чтобы не появлялся снова.
                Type happyType = FindHappyBaldiType();
                if (happyType != null)
                {
                    UnityEngine.Object[] happyObjs = Resources.FindObjectsOfTypeAll(happyType);
                    for (int i = 0; i < happyObjs.Length; i++)
                    {
                        Component hc = happyObjs[i] as Component;
                        if (hc == null || hc.gameObject == null || !hc.gameObject.scene.IsValid())
                        {
                            continue;
                        }
                        GameObject hg = hc.gameObject;
                        if (!happyBaldiRefs.Contains(hg))
                        {
                            happyBaldiRefs.Add(hg);
                            happyBaldiWasActive.Add(hg.activeSelf);
                            happyBaldiComps.Add(hc);
                        }
                        if (hg.activeSelf)
                        {
                            hg.SetActive(false);
                        }
                        Behaviour bh = hc as Behaviour;
                        if (bh != null && bh.enabled)
                        {
                            try { bh.enabled = false; } catch (Exception) { }
                        }
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private static void HideNpc(NPC npc)
        {
            if (npc == null || npc.gameObject == null)
            {
                return;
            }
            // Finale Baldi must stay alive and visible during the F6 chase.
            if (ShouldKeepNpcAlive(npc))
            {
                return;
            }
            if (!NpcTracked(npc))
            {
                npcRefs.Add(npc);
                npcWasActive.Add(npc.gameObject.activeSelf);
            }
            if (npc.gameObject.activeSelf)
            {
                npc.gameObject.SetActive(false);
            }
        }

        private static bool NpcTracked(NPC npc)
        {
            for (int i = 0; i < npcRefs.Count; i++)
            {
                if (npcRefs[i] == npc)
                {
                    return true;
                }
            }
            return false;
        }

        private static void RestoreNpcs()
        {
            for (int i = 0; i < npcRefs.Count; i++)
            {
                NPC npc = npcRefs[i];
                if (npc == null || npc.gameObject == null)
                {
                    continue;
                }
                bool active = npcWasActive[i];
                if (npc.gameObject.activeSelf != active)
                {
                    npc.gameObject.SetActive(active);
                }
            }
            for (int i = 0; i < happyBaldiRefs.Count; i++)
            {
                GameObject hg = happyBaldiRefs[i];
                if (hg == null)
                {
                    continue;
                }
                bool active = happyBaldiWasActive[i];
                if (hg.activeSelf != active)
                {
                    hg.SetActive(active);
                }
            }
            for (int i = 0; i < happyBaldiComps.Count; i++)
            {
                Behaviour bh = happyBaldiComps[i] as Behaviour;
                if (bh != null && !bh.enabled)
                {
                    try { bh.enabled = true; } catch (Exception) { }
                }
            }
        }

        private static void ResetNotebooks()
        {
            if (ec == null || ec.notebooks == null)
            {
                return;
            }

            for (int i = 0; i < ec.notebooks.Count; i++)
            {
                Notebook notebook = ec.notebooks[i];
                if (notebook == null)
                {
                    continue;
                }
                try
                {
                    // Прячем все штатные тетради: во время Null Style игрок
                    // собирает только наши копии, разложенные по школе.
                    // Иначе тетради, привязанные к заданиям (машина, шарики),
                    // остаются запертыми внутри невыполненных активностей.
                    SetNotebookCollected(notebook, false);
                    notebook.Hide(true);
                }
                catch (Exception)
                {
                }
            }

            SetManagerInt("foundNotebooks", 0);
            SetManagerInt("missedNotebooks", 0);
            SetManagerBool("allNotebooksFound", false);
            int target = DesiredNotebookCount();
            try
            {
                ec.notebookTotal = target;
            }
            catch (Exception)
            {
            }
            UpdateHud(0, target);
        }

        private static void RestoreNotebooksSnapshot()
        {
            for (int i = 0; i < notebookRefs.Count; i++)
            {
                Notebook notebook = notebookRefs[i];
                if (notebook == null)
                {
                    continue;
                }
                try
                {
                    SetNotebookCollected(notebook, notebookWasCollected[i]);
                    notebook.Hide(notebookWasHidden[i]);
                }
                catch (Exception)
                {
                }
            }
        }

        // Сколько тетрадей должно быть в Null Style на каждом уровне.
        private static int DesiredNotebookCount()
        {
            int level = 1;
            try
            {
                if (manager != null)
                {
                    level = manager.CurrentLevel;
                }
            }
            catch (Exception)
            {
            }
            // CurrentLevel нумеруется с нуля, поэтому этаж = level + 1.
            int floor = level + 1;
            switch (floor)
            {
                case 1:
                    return 10;
                case 2:
                    return 13;
                case 3:
                    return 15;
                case 4:
                    return 17;
                default:
                    return floor <= 1 ? 10 : 20;
            }
        }

        // Добавляет недостающие тетради (клоны обычной), чтобы на уровне их стало
        // 10/13/15/17/20 в зависимости от номера уровня.
        private static void AddExtraNotebooks()
        {
            try
            {
                if (ec == null || ec.notebooks == null || ec.notebooks.Count == 0 || manager == null)
                {
                    return;
                }
                if (extraNotebookObjects.Count > 0)
                {
                    return;
                }
                int target = DesiredNotebookCount();
                int extra = target;

                Notebook template = null;
                for (int i = 0; i < ec.notebooks.Count; i++)
                {
                    if (ec.notebooks[i] != null)
                    {
                        template = ec.notebooks[i];
                        break;
                    }
                }
                if (template == null)
                {
                    return;
                }

                HashSet<Cell> usedCells = new HashSet<Cell>();
                for (int n = 0; n < extra; n++)
                {
                    Cell cell = null;
                    for (int attempt = 0; attempt < 40 && cell == null; attempt++)
                    {
                        try
                        {
                            Cell candidate = ec.RandomCell(false, false, true);
                            if (candidate != null && IsGoodEventCell(candidate) &&
                                !usedCells.Contains(candidate))
                            {
                                cell = candidate;
                            }
                        }
                        catch (Exception)
                        {
                        }
                    }
                    if (cell == null)
                    {
                        continue;
                    }
                    usedCells.Add(cell);

                    GameObject go = UnityEngine.Object.Instantiate(template.gameObject) as GameObject;
                    if (go == null)
                    {
                        continue;
                    }
                    go.name = "OpenCodeCheats_ExtraNotebook";
                    go.hideFlags = HideFlags.DontSave;
                    // Штатная тетрадь может лежать внутри неактивной активности:
                    // выносим клон в корень сцены и включаем.
                    go.transform.SetParent(null, true);
                    go.SetActive(true);

                    Vector3 pos = cell.CenterWorldPosition;
                    float feet = GetPlayerFeetY();
                    float y = template.transform.position.y;
                    if (y < feet + 0.8f || y > feet + 4.5f)
                    {
                        y = feet + 2f;
                    }
                    pos.y = y;
                    go.transform.position = pos;
                    go.transform.rotation = template.transform.rotation;

                    // Включаем всю иерархию, иначе отдельные части остаются невидимыми.
                    Transform[] trs = go.GetComponentsInChildren<Transform>(true);
                    for (int ti = 0; ti < trs.Length; ti++)
                    {
                        if (trs[ti] != null && !trs[ti].gameObject.activeSelf)
                        {
                            trs[ti].gameObject.SetActive(true);
                        }
                    }

                    Notebook nb = go.GetComponent<Notebook>();
                    SoundObject pickupSound = nb == null ? null : nb.audPickup;
                    SpriteRenderer visual = go.GetComponentInChildren<SpriteRenderer>(true);
                    if (visual != null)
                    {
                        visual.enabled = true;
                        visual.sortingOrder = 200;
                        Color sc = visual.color;
                        sc.a = 1f;
                        visual.color = sc;
                        if (visual.sprite == null)
                        {
                            visual.sprite = FindNotebookSprite(template);
                        }
                    }

                    // Анимация тетради: то же, что делает Notebook.Start().
                    Animator anim = go.GetComponentInChildren<Animator>(true);
                    if (anim != null)
                    {
                        try
                        {
                            FieldInfo colorField = typeof(Notebook).GetField("color",
                                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                            string[] colors = colorField == null ? null : colorField.GetValue(template) as string[];
                            if (colors != null && colors.Length > 0)
                            {
                                string colorName = colors[UnityEngine.Random.Range(0, colors.Length)];
                                anim.Play("NotebookAnim_" + colorName, -1, UnityEngine.Random.value);
                            }
                        }
                        catch (Exception)
                        {
                        }
                    }

                    // Коллайдер для клика (ставим подбор на его объект).
                    SphereCollider sphere = go.GetComponentInChildren<SphereCollider>(true);
                    GameObject clickGo = sphere != null ? sphere.gameObject : go;
                    if (sphere == null)
                    {
                        sphere = clickGo.AddComponent<SphereCollider>();
                        sphere.radius = 0.6f;
                        // Слой клика берём у корня тетради.
                        clickGo.layer = go.layer;
                    }
                    sphere.enabled = true;

                    CheatNotebookPickup pickup = clickGo.AddComponent<CheatNotebookPickup>();
                    pickup.audPickup = pickupSound;
                    pickup.audMan = GetEnvironmentAudioManager();
                    pickup.visual = visual;
                    pickup.fallbackSprite = visual != null ? visual.sprite : FindNotebookSprite(template);
                    pickup.root = go;

                    // Спрайт делаем самосветящимся, иначе в тёмной школе он тёмный.
                    try
                    {
                        Shader spriteShader = Shader.Find("Sprites/Default");
                        if (spriteShader != null && visual != null)
                        {
                            Material unlit = new Material(spriteShader);
                            unlit.hideFlags = HideFlags.HideAndDontSave;
                            visual.sharedMaterial = unlit;
                            pickup.ownedMaterial = unlit;
                        }
                    }
                    catch (Exception)
                    {
                    }

                    // Штатная тетрадь больше не нужна: клик обрабатываем сами.
                    if (nb != null)
                    {
                        nb.enabled = false;
                        UnityEngine.Object.Destroy(nb);
                    }

                    extraNotebookObjects.Add(go);
                }

                // Все штатные тетради спрятаны, поэтому общий счётчик =
                // ровно число наших тетрадей.
                ec.notebookTotal = extraNotebookObjects.Count;
                UpdateHud(manager.FoundNotebooks, ec.notebookTotal);
            }
            catch (Exception)
            {
            }
        }

        // Активности могут снова показать «свою» тетрадь (машина, шарики).
        // Во время погони все штатные тетради остаются скрытыми.
        private static void HideForeignNotebooks()
        {
            // On the secret floor the visible notebooks are the ones managed
            // by CheatFloors (its own 19 math-classroom notebooks). Hiding
            // every vanilla notebook here would leave F6 with no notebooks
            // at all, since the mode spawns no extra pickups on this floor.
            try
            {
                if (IsSecretNullFloor())
                {
                    // Mode notebooks on F6 must be visible and pickable,
                    // not hidden behind unsolved math machines.
                    try { CheatFloors.UnhideSecretNotebooks(); } catch (Exception) { }
                    return;
                }
                if (CheatFloors.SecretActive)
                {
                    return;
                }
            }
            catch (Exception) { }
            if (ec == null || ec.notebooks == null)
            {
                return;
            }
            for (int i = 0; i < ec.notebooks.Count; i++)
            {
                Notebook nb = ec.notebooks[i];
                if (nb == null)
                {
                    continue;
                }
                try
                {
                    // Всегда, а не только при hidden=false: игра может
                    // включить спрайт обратно, не меняя флаг hidden.
                    nb.Hide(true);
                }
                catch (Exception)
                {
                }
            }
        }

        // ------------------------------------------------------ entrance props

        private static void ResetNoteStateForRun()
        {
            CloseNote(false);
            noteSeen = false;
            DestroyEntranceProps();
        }

        // The floor may have several elevators (the main one and a pitstop),
        // so FindObjectOfType<Elevator> can return the wrong one. Cache the
        // elevator closest to the spawn point instead.
        private static Elevator FindMainElevator()
        {
            if (entranceElevator != null)
            {
                return entranceElevator;
            }
            Vector3 anchor = ec != null ? ec.spawnPoint :
                (player != null ? player.transform.position : Vector3.zero);
            float bestDist = float.MaxValue;
            try
            {
                Elevator[] all = UnityEngine.Object.FindObjectsOfType<Elevator>();
                for (int i = 0; i < all.Length; i++)
                {
                    Elevator e = all[i];
                    if (e == null)
                    {
                        continue;
                    }
                    Vector3 p = e.transform.position;
                    float d = (p.x - anchor.x) * (p.x - anchor.x) + (p.z - anchor.z) * (p.z - anchor.z);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        entranceElevator = e;
                    }
                }
            }
            catch (Exception)
            {
            }
            return entranceElevator;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        // Труп и тетрадь появляются сразу в начале этажа, по месту у лифта:
        // точка не зависит от камеры и интро-выхода игрока, поэтому сцена
        // ждёт игрока в зале, а не пытается угадать его взгляд. Попытки идут
        // каждые 0.25 c, пока не получится; запасные варианты внутри
        // SpawnEntranceBody/SpawnGreenNote подключены по таймерам там.
        private static void UpdateEntranceSpawn(float dt)
        {
            if (!entranceSpawnPending)
            {
                return;
            }
            if (player == null || ec == null)
            {
                entranceSpawnPending = false;
                return;
            }
            entranceSpawnTimer += dt;
            entranceAttemptTimer += dt;

            Elevator elev = FindMainElevator();
            bool gateOpen = false;
            if (elev != null)
            {
                try { gateOpen = elev.GateIsOpen; } catch (Exception) { }
            }
            if (gateOpen)
            {
                entranceGateTime += dt;
            }

            Vector3 pos = player.transform.position;
            float speed = 0f;
            if (entranceHasLastPos)
            {
                speed = FlatDistance(pos, entranceLastPlayerPos) / Mathf.Max(dt, 0.0001f);
            }
            entranceLastPlayerPos = pos;
            entranceHasLastPos = true;
            if (speed < 0.4f)
            {
                entranceStableTime += dt;
            }
            else
            {
                entranceStableTime = 0f;
            }

            if (entranceSpawnTimer < 0.2f || entranceAttemptTimer < 0.25f)
            {
                return;
            }
            entranceAttemptTimer = 0f;
            TrySpawnEntranceProps();
        }

        private static void TrySpawnEntranceProps()
        {
            if (player == null || ec == null)
            {
                return;
            }
            if (bloodyBaldiBody == null)
            {
                SpawnEntranceBody();
            }
            if (!noteSeen && greenNoteObject == null)
            {
                SpawnGreenNote();
            }
            bool bodyReady = bloodyBaldiBody != null;
            bool noteReady = noteSeen || greenNoteObject != null;
            if (bodyReady && noteReady)
            {
                entranceSpawnPending = false;
            }
        }

        private static void DestroyEntranceProps()
        {
            entranceSpawnPending = false;
            entranceSpawnTimer = 0f;
            entranceAttemptTimer = 0f;
            entranceStableTime = 0f;
            entranceGateTime = 0f;
            entranceHasLastPos = false;
            entranceElevator = null;
            entranceBodyDistance = 0f;
            greenNoteSpawnTime = -1f;
            if (greenNoteObject != null)
            {
                try { UnityEngine.Object.Destroy(greenNoteObject); } catch (Exception) { }
                greenNoteObject = null;
            }
            if (bloodyBaldiBody != null)
            {
                try { UnityEngine.Object.Destroy(bloodyBaldiBody); } catch (Exception) { }
                bloodyBaldiBody = null;
            }
            if (bloodyBaldiMaterial != null)
            {
                try { UnityEngine.Object.Destroy(bloodyBaldiMaterial); } catch (Exception) { }
                bloodyBaldiMaterial = null;
            }
            DestroyDoorSigns();
        }

        private static void DestroyDoorSigns()
        {
            for (int i = 0; i < doorSignObjects.Count; i++)
            {
                try { UnityEngine.Object.Destroy(doorSignObjects[i]); } catch (Exception) { }
            }
            doorSignObjects.Clear();
            doorSignDoors.Clear();
        }

        // True when nothing solid sits between the camera and the target.
        private static bool HasClearEntranceView(Vector3 eye, Vector3 target)
        {
            try
            {
                Vector3 a = eye;
                Vector3 b = target + Vector3.up * 0.35f;
                Vector3 delta = b - a;
                float dist = delta.magnitude;
                if (dist < 0.05f)
                {
                    return true;
                }
                RaycastHit[] hits = Physics.RaycastAll(a, delta / dist, dist,
                    ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < hits.Length; i++)
                {
                    Collider col = hits[i].collider;
                    if (col == null)
                    {
                        continue;
                    }
                    Transform tr = col.transform;
                    if (player != null && (tr == player.transform || tr.IsChildOf(player.transform)))
                    {
                        continue;
                    }
                    if (greenNoteObject != null &&
                        (tr == greenNoteObject.transform || tr.IsChildOf(greenNoteObject.transform)))
                    {
                        continue;
                    }
                    if (bloodyBaldiBody != null &&
                        (tr == bloodyBaldiBody.transform || tr.IsChildOf(bloodyBaldiBody.transform)))
                    {
                        continue;
                    }
                    if (tr.gameObject.name.StartsWith("OpenCodeCheats_"))
                    {
                        continue;
                    }
                    return false;
                }
            }
            catch (Exception)
            {
                return false;
            }
            return true;
        }

        // Pick a floor spot that is centred, close enough to read and not
        // hidden behind a wall. Uses the player camera, so it follows the
        // end of the elevator intro walk.
        private static bool FindEntranceViewSpot(out Vector3 spot, out float floorY,
            out float yaw, out float distance)
        {
            spot = Vector3.zero;
            floorY = 0f;
            yaw = 0f;
            distance = 0f;
            if (player == null || ec == null)
            {
                return false;
            }
            Camera cam = GetAuditCamera();
            Vector3 eye = cam != null ? cam.transform.position
                : player.transform.position + Vector3.up * 1.55f;
            Vector3 fwd = cam != null ? cam.transform.forward : player.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.01f)
            {
                Elevator e = FindMainElevator();
                if (e != null)
                {
                    fwd = e.transform.forward;
                    fwd.y = 0f;
                }
            }
            if (fwd.sqrMagnitude < 0.01f)
            {
                fwd = Vector3.forward;
            }
            fwd.Normalize();
            float baseYaw = Quaternion.LookRotation(fwd, Vector3.up).eulerAngles.y;

            float[] angleOffsets = new float[] { 0f, -14f, 14f, -28f, 28f, -42f, 42f };
            float[] distances = new float[] { 7.5f, 8.5f, 6.5f, 9.5f, 5.5f, 10.5f };
            float bestScore = float.MinValue;
            bool found = false;
            for (int a = 0; a < angleOffsets.Length; a++)
            {
                for (int d = 0; d < distances.Length; d++)
                {
                    float ang = baseYaw + angleOffsets[a];
                    Vector3 dir = Quaternion.Euler(0f, ang, 0f) * Vector3.forward;
                    Vector3 p = eye + dir * distances[d];
                    p.y = 0f;
                    Cell cell = null;
                    try { cell = ec.CellFromPosition(p); } catch (Exception) { }
                    if (cell == null)
                    {
                        continue;
                    }
                    float fy = cell.FloorWorldPosition.y;
                    p.y = fy + 0.06f;
                    if (!HasClearEntranceView(eye, p))
                    {
                        continue;
                    }
                    float score = 1.5f - Mathf.Abs(angleOffsets[a]) * 0.012f
                        - Mathf.Abs(distances[d] - 7.5f) * 0.06f;
                    if (cam != null)
                    {
                        Vector3 sp = cam.WorldToScreenPoint(p);
                        if (sp.z <= 0.25f)
                        {
                            continue;
                        }
                        float nx = (sp.x / Mathf.Max(1f, Screen.width) - 0.5f) * 2f;
                        float ny = (sp.y / Mathf.Max(1f, Screen.height) - 0.5f) * 2f;
                        if (Mathf.Abs(nx) > 0.92f || Mathf.Abs(ny) > 0.98f)
                        {
                            continue;
                        }
                        score -= Mathf.Abs(nx) * 0.55f + Mathf.Abs(ny) * 0.25f;
                    }
                    if (score > bestScore)
                    {
                        bestScore = score;
                        spot = p;
                        floorY = fy;
                        yaw = ang;
                        distance = distances[d];
                        found = true;
                    }
                }
            }
            return found;
        }

        // Put the notebook between the player and the body, offset to the
        // right so both props are readable in the same view.
        private static bool FindEntranceNoteSpot(out Vector3 spot, out float floorY, out float yaw)
        {
            spot = Vector3.zero;
            floorY = 0f;
            yaw = 0f;
            if (player == null || ec == null)
            {
                return false;
            }
            Camera cam = GetAuditCamera();
            Vector3 eye = cam != null ? cam.transform.position
                : player.transform.position + Vector3.up * 1.55f;
            Vector3 dir;
            if (bloodyBaldiBody != null)
            {
                dir = bloodyBaldiBody.transform.position - eye;
            }
            else if (cam != null)
            {
                dir = cam.transform.forward;
            }
            else
            {
                dir = player.transform.forward;
            }
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f)
            {
                return false;
            }
            dir.Normalize();
            yaw = Quaternion.LookRotation(dir, Vector3.up).eulerAngles.y;
            Vector3 right = new Vector3(dir.z, 0f, -dir.x);
            float dist = entranceBodyDistance > 1f
                ? Mathf.Max(3.2f, entranceBodyDistance * 0.62f) : 4.5f;
            float[] sideOffsets = new float[] { 1.35f, 0.75f, -1.35f, 0f, 1.85f };
            for (int i = 0; i < sideOffsets.Length; i++)
            {
                Vector3 p = eye + dir * dist + right * sideOffsets[i];
                p.y = 0f;
                Cell cell = null;
                try { cell = ec.CellFromPosition(p); } catch (Exception) { }
                if (cell == null)
                {
                    continue;
                }
                float fy = cell.FloorWorldPosition.y;
                Vector3 target = new Vector3(p.x, fy + 0.85f, p.z);
                if (!HasClearEntranceView(eye, target - Vector3.up * 0.35f))
                {
                    continue;
                }
                spot = target;
                floorY = fy;
                return true;
            }
            return false;
        }

        private static Sprite GetGreenNotebookSprite()
        {
            if (greenNoteSprite != null)
            {
                return greenNoteSprite;
            }
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "OpenCodeCheats_GreenNotebookTex";
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color32[] px = new Color32[size * size];
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 cover = new Color32(18, 158, 52, 255);
            Color32 coverDark = new Color32(8, 92, 28, 255);
            Color32 coverLight = new Color32(62, 205, 92, 255);
            Color32 pages = new Color32(236, 238, 222, 255);
            Color32 pageLine = new Color32(186, 190, 170, 255);
            Color32 ink = new Color32(8, 8, 8, 255);
            for (int i = 0; i < px.Length; i++)
            {
                px[i] = clear;
            }
            for (int y = 5; y < size - 5; y++)
            {
                for (int x = 7; x < 50; x++)
                {
                    px[y * size + x] = cover;
                }
                for (int x = 50; x < 58; x++)
                {
                    px[y * size + x] = pages;
                }
            }
            for (int y = 5; y < size - 5; y++)
            {
                for (int x = 7; x < 12; x++)
                {
                    px[y * size + x] = coverDark;
                }
            }
            for (int x = 12; x < 50; x++)
            {
                px[(size - 7) * size + x] = coverLight;
            }
            for (int y = 9; y < size - 8; y += 4)
            {
                for (int x = 51; x < 57; x++)
                {
                    px[y * size + x] = pageLine;
                }
            }
            // A black null sign on the cover.
            for (int y = 8; y < size - 8; y++)
            {
                for (int x = 10; x < 50; x++)
                {
                    int dx = x - 29;
                    int dy = y - 32;
                    int d2 = dx * dx + dy * dy;
                    bool ring = d2 >= 90 && d2 <= 150;
                    bool slash = Mathf.Abs(dx + dy) <= 2 && d2 <= 150;
                    if (ring || slash)
                    {
                        px[y * size + x] = ink;
                    }
                }
            }
            for (int y = 4; y < size - 4; y++)
            {
                if (y == 4 || y == size - 5)
                {
                    for (int x = 6; x < 59; x++)
                    {
                        px[y * size + x] = coverDark;
                    }
                }
                else
                {
                    px[y * size + 6] = coverDark;
                    px[y * size + 58] = coverDark;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            greenNoteTexture = tex;
            greenNoteSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f), 40f);
            greenNoteSprite.name = "OpenCodeCheats_GreenNotebookSprite";
            return greenNoteSprite;
        }

        private static void SpawnEntranceBody()
        {
            entranceBodyError = "";
            try
            {
                if (bloodyBaldiBody != null)
                {
                    UnityEngine.Object.Destroy(bloodyBaldiBody);
                    bloodyBaldiBody = null;
                }
                if (bloodyBaldiMaterial != null)
                {
                    UnityEngine.Object.Destroy(bloodyBaldiMaterial);
                    bloodyBaldiMaterial = null;
                }
                if (player == null || ec == null)
                {
                    entranceBodyError = "no-player";
                    return;
                }
                Texture2D tex = LoadPngResource(BloodyBaldiResource, ref bloodyBaldiTexture);
                if (tex == null)
                {
                    entranceBodyError = "no-texture";
                    return;
                }
                tex.filterMode = FilterMode.Point;
                Shader shader = Shader.Find("Unlit/Transparent");
                if (shader == null)
                {
                    shader = Shader.Find("Sprites/Default");
                }
                if (shader == null)
                {
                    entranceBodyError = "no-shader";
                    return;
                }
                Vector3 spot = Vector3.zero;
                float floorY = 0f;
                float yaw = 0f;
                float spotDist = 0f;
                // Сначала место у лифта (сразу, без ожидания камеры), потом
                // вид от камеры и только потом точка перед игроком.
                bool placed = TryElevatorEntranceSpot(out spot, out floorY, out yaw, out spotDist);
                if (!placed && entranceSpawnTimer >= 3f)
                {
                    placed = FindEntranceViewSpot(out spot, out floorY, out yaw, out spotDist);
                }
                if (!placed)
                {
                    placed = TryElevatorSpot(out spot, out floorY, out yaw, 16f);
                }
                if (!placed && entranceSpawnTimer >= 8f)
                {
                    placed = TryEntranceSpot(out spot, out floorY, out yaw, 9.5f);
                }
                if (!placed)
                {
                    entranceBodyError = "no-spot";
                    return;
                }
                entranceBodyDistance = spotDist;

                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = "OpenCodeCheats_BloodyBaldi";
                go.hideFlags = HideFlags.DontSave;
                Collider col = go.GetComponent<Collider>();
                if (col != null)
                {
                    UnityEngine.Object.Destroy(col);
                }
                go.transform.position = new Vector3(spot.x, floorY + 0.045f, spot.z);
                go.transform.rotation = Quaternion.Euler(90f, yaw, 0f);
                go.transform.localScale = new Vector3(4.2f, 2.8f, 1f);
                Renderer renderer = go.GetComponent<Renderer>();
                if (renderer == null)
                {
                    UnityEngine.Object.Destroy(go);
                    entranceBodyError = "no-renderer";
                    return;
                }
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                Material mat = new Material(shader);
                mat.hideFlags = HideFlags.HideAndDontSave;
                mat.mainTexture = tex;
                if (mat.HasProperty("_Color"))
                {
                    mat.color = Color.white;
                }
                renderer.sharedMaterial = mat;
                bloodyBaldiMaterial = mat;
                bloodyBaldiBody = go;
            }
            catch (Exception ex)
            {
                entranceBodyError = ex.GetType().Name + ": " + ex.Message;
            }
        }

        private static void SpawnGreenNote()
        {
            entranceNoteError = "";
            try
            {
                if (greenNoteObject != null)
                {
                    return;
                }
                if (player == null || ec == null)
                {
                    entranceNoteError = "no-player";
                    return;
                }
                Notebook template = FindNotebookTemplateLocal();
                SpriteRenderer templateVisual = null;
                try
                {
                    if (template != null)
                    {
                        templateVisual = template.GetComponentInChildren<SpriteRenderer>(true);
                    }
                }
                catch (Exception)
                {
                }
                // Draw a green Null notebook instead of tinting the blue
                // school notebook sprite, which keeps the blue cover.
                Sprite sprite = GetGreenNotebookSprite();
                if (sprite == null)
                {
                    entranceNoteError = "no-sprite";
                    return;
                }
                Vector3 noteScale = new Vector3(0.3f, 0.3f, 0.3f);
                if (templateVisual != null)
                {
                    Vector3 visualScale = templateVisual.transform.lossyScale;
                    float biggest = Mathf.Max(Mathf.Abs(visualScale.x),
                        Mathf.Max(Mathf.Abs(visualScale.y), Mathf.Abs(visualScale.z)));
                    if (biggest > 0.0001f && biggest < 10f)
                    {
                        noteScale = visualScale;
                    }
                }
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null)
                {
                    entranceNoteError = "no-shader";
                    return;
                }
                Vector3 notePos = Vector3.zero;
                float floorY = 0f;
                float yaw = 0f;
                bool placed = false;
                // Тетрадь рядом с трупом, лицом к лифту: игрок видит оба
                // предмета, выходя из лифта, ещё до камеры интро.
                if (bloodyBaldiBody != null)
                {
                    Vector3 bodyPos = bloodyBaldiBody.transform.position;
                    Elevator elevForNote = FindMainElevator();
                    Vector3 outDir = elevForNote != null
                        ? elevForNote.transform.position - bodyPos
                        : Vector3.forward;
                    outDir.y = 0f;
                    if (outDir.sqrMagnitude > 0.001f)
                    {
                        outDir.Normalize();
                        // outDir смотрит от тела к лифту; направление от лифта
                        // к телу противоположно.
                        Vector3 hallDir = -outDir;
                        Vector3 right = new Vector3(hallDir.z, 0f, -hallDir.x);
                        float[] offs = new float[] { 1.35f, 0.75f, -0.75f, -1.35f, 0f, 1.85f };
                        for (int i = 0; i < offs.Length && !placed; i++)
                        {
                            Vector3 cand = bodyPos + right * offs[i];
                            cand.y = 0f;
                            Cell cell = null;
                            try { cell = ec.CellFromPosition(cand); } catch (Exception) { }
                            if (cell == null)
                            {
                                continue;
                            }
                            float fy = cell.FloorWorldPosition.y;
                            notePos = new Vector3(cand.x, fy + 0.85f, cand.z);
                            Vector3 faceDir = outDir;
                            yaw = Quaternion.LookRotation(faceDir, Vector3.up).eulerAngles.y;
                            floorY = fy;
                            placed = true;
                        }
                    }
                }
                if (!placed)
                {
                    Vector3 espot;
                    float efy;
                    float eyaw;
                    float edist;
                    if (TryElevatorEntranceSpot(out espot, out efy, out eyaw, out edist))
                    {
                        Vector3 right = Quaternion.Euler(0f, eyaw, 0f) * Vector3.right;
                        float[] offs = new float[] { 1.35f, 0.75f, -0.75f, -1.35f, 0f };
                        for (int i = 0; i < offs.Length && !placed; i++)
                        {
                            Vector3 cand = espot + right * offs[i];
                            cand.y = 0f;
                            Cell cell = null;
                            try { cell = ec.CellFromPosition(cand); } catch (Exception) { }
                            if (cell == null)
                            {
                                continue;
                            }
                            float fy = cell.FloorWorldPosition.y;
                            notePos = new Vector3(cand.x, fy + 0.85f, cand.z);
                            yaw = eyaw + 180f;
                            floorY = fy;
                            placed = true;
                        }
                    }
                }
                if (!placed && entranceSpawnTimer >= 3f)
                {
                    placed = FindEntranceNoteSpot(out notePos, out floorY, out yaw);
                }
                if (!placed)
                {
                    Vector3 spot;
                    float spotY;
                    float spotYaw;
                    bool ok = TryElevatorSpot(out spot, out spotY, out spotYaw, 13.5f);
                    if (!ok && entranceSpawnTimer >= 8f)
                    {
                        ok = TryEntranceSpot(out spot, out spotY, out spotYaw, 8.0f);
                    }
                    if (ok)
                    {
                        Vector3 right = Quaternion.Euler(0f, spotYaw, 0f) * Vector3.right;
                        notePos = spot + right * 1.35f;
                        notePos.y = spotY + 0.85f;
                        yaw = spotYaw;
                        floorY = spotY;
                        try
                        {
                            if (ec.CellFromPosition(notePos) == null)
                            {
                                notePos = spot + right * 0.55f;
                                notePos.y = spotY + 0.85f;
                            }
                        }
                        catch (Exception)
                        {
                        }
                        placed = true;
                    }
                }
                if (!placed)
                {
                    entranceNoteError = "no-spot";
                    return;
                }

                GameObject go = new GameObject("OpenCodeCheats_GreenNote");
                go.hideFlags = HideFlags.DontSave;
                go.transform.position = notePos;
                // Face the player instead of showing a thin edge.
                go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                go.transform.localScale = noteScale;

                int layer = go.layer;
                try
                {
                    SphereCollider templateSphere = template == null ? null :
                        template.GetComponentInChildren<SphereCollider>(true);
                    if (templateSphere != null)
                    {
                        layer = templateSphere.gameObject.layer;
                    }
                    else if (template != null)
                    {
                        layer = template.gameObject.layer;
                    }
                }
                catch (Exception)
                {
                }
                go.layer = layer;

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = 235;
                sr.color = Color.white;

                Material unlit = new Material(shader);
                unlit.hideFlags = HideFlags.HideAndDontSave;
                sr.sharedMaterial = unlit;

                SphereCollider sphere = go.AddComponent<SphereCollider>();
                sphere.radius = 0.75f;
                sphere.isTrigger = true;

                CheatNotebookPickup pickup = go.AddComponent<CheatNotebookPickup>();
                pickup.audPickup = template == null ? null : template.audPickup;
                pickup.audMan = GetEnvironmentAudioManager();
                pickup.visual = sr;
                pickup.fallbackSprite = sprite;
                pickup.root = go;
                pickup.ownedMaterial = unlit;
                pickup.onClick = OnGreenNoteClicked;
                pickup.MarkSpawned();

                greenNoteSpawnTime = Time.time;
                greenNoteObject = go;
            }
            catch (Exception ex)
            {
                entranceNoteError = ex.GetType().Name + ": " + ex.Message;
            }
        }

        private static Notebook FindNotebookTemplateLocal()
        {
            try
            {
                if (ec != null && ec.notebooks != null)
                {
                    for (int i = 0; i < ec.notebooks.Count; i++)
                    {
                        Notebook nb = ec.notebooks[i];
                        if (nb != null)
                        {
                            return nb;
                        }
                    }
                }
            }
            catch (Exception)
            {
            }
            try
            {
                Notebook[] all = Resources.FindObjectsOfTypeAll<Notebook>();
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].gameObject != null)
                    {
                        return all[i];
                    }
                }
            }
            catch (Exception)
            {
            }
            return null;
        }

        // Place a prop at a fixed distance from the elevator gate, in the
        // direction the elevator opens (into the hall). This is stable even
        // while the floor intro is spinning the player around.
        private static bool TryElevatorSpot(out Vector3 spot, out float floorY, out float yaw,
            float fromGate)
        {
            spot = Vector3.zero;
            floorY = 0f;
            yaw = 0f;
            if (ec == null)
            {
                return false;
            }
            Elevator elev = FindMainElevator();
            if (elev == null)
            {
                return false;
            }
            Vector3 dir = elev.transform.forward;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f)
            {
                return false;
            }
            dir.Normalize();
            yaw = Quaternion.LookRotation(dir, Vector3.up).eulerAngles.y;

            Vector3 gate = elev.transform.position;
            gate.y = 0f;
            float dist = Mathf.Max(4f, fromGate);
            try
            {
                Vector3 origin = gate + dir * 2f + Vector3.up * 1.5f;
                RaycastHit[] hits = Physics.RaycastAll(origin, dir, Mathf.Max(0.1f, dist - 2f),
                    ~0, QueryTriggerInteraction.Ignore);
                float nearest = float.MaxValue;
                for (int i = 0; i < hits.Length; i++)
                {
                    Collider col = hits[i].collider;
                    if (col == null)
                    {
                        continue;
                    }
                    if (player != null && (col.transform == player.transform ||
                        col.transform.IsChildOf(player.transform)))
                    {
                        continue;
                    }
                    if (hits[i].distance < nearest)
                    {
                        nearest = hits[i].distance;
                    }
                }
                if (nearest < float.MaxValue)
                {
                    dist = Mathf.Max(4f, nearest + 2f - 0.5f);
                }
            }
            catch (Exception)
            {
            }
            for (int attempt = 0; attempt < 8; attempt++)
            {
                Vector3 p = gate + dir * dist;
                p.y = 0f;
                Cell cell = null;
                try { cell = ec.CellFromPosition(p); } catch (Exception) { }
                if (cell != null)
                {
                    spot = p;
                    floorY = cell.FloorWorldPosition.y;
                    return true;
                }
                dist = Mathf.Max(4f, dist - 1.5f);
            }
            return false;
        }

        // Веер от ворот главного лифта: ближайшая к прямому выходу точка в
        // зале с валидной клеткой и без стены между воротами и точкой. Работает
        // сразу при старте этажа, пока игрок ещё в лифте.
        private static bool TryElevatorEntranceSpot(out Vector3 spot, out float floorY,
            out float yaw, out float distance)
        {
            spot = Vector3.zero;
            floorY = 0f;
            yaw = 0f;
            distance = 0f;
            if (ec == null)
            {
                return false;
            }
            Elevator elev = FindMainElevator();
            if (elev == null)
            {
                return false;
            }
            Vector3 dir = elev.transform.forward;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f)
            {
                return false;
            }
            dir.Normalize();
            float baseYaw = Quaternion.LookRotation(dir, Vector3.up).eulerAngles.y;
            Vector3 gate = elev.transform.position;
            gate.y = 0f;

            float[] angles = new float[] { 0f, -14f, 14f, -28f, 28f, -42f, 42f, -56f, 56f };
            float[] dists = new float[] { 6f, 7f, 8.5f, 5f, 10f, 12f, 4.5f, 14f, 16f };
            for (int a = 0; a < angles.Length; a++)
            {
                float ang = baseYaw + angles[a];
                Vector3 candDir = Quaternion.Euler(0f, ang, 0f) * Vector3.forward;
                Vector3 origin = gate + candDir * 3.2f + Vector3.up * 1.2f;
                for (int d = 0; d < dists.Length; d++)
                {
                    Vector3 p = gate + candDir * dists[d];
                    p.y = 0f;
                    Cell cell = null;
                    try { cell = ec.CellFromPosition(p); } catch (Exception) { }
                    if (cell == null)
                    {
                        continue;
                    }
                    float fy = cell.FloorWorldPosition.y;
                    Vector3 target = new Vector3(p.x, fy + 0.1f, p.z);
                    if (!HasClearEntranceView(origin, target))
                    {
                        continue;
                    }
                    spot = new Vector3(p.x, fy, p.z);
                    floorY = fy;
                    yaw = ang;
                    distance = dists[d];
                    return true;
                }
            }
            return false;
        }

        private static bool TryEntranceSpot(out Vector3 spot, out float floorY, out float yaw)
        {
            return TryEntranceSpot(out spot, out floorY, out yaw, 8.5f);
        }

        private static bool TryEntranceSpot(out Vector3 spot, out float floorY, out float yaw,
            float desiredDistance)
        {
            spot = Vector3.zero;
            floorY = 0f;
            yaw = 0f;
            if (player == null || ec == null)
            {
                return false;
            }
            // The player's yaw is already stable by the time this runs
            // (see UpdateEntranceSpawn), so it points down the hall and not
            // back into the elevator.
            Vector3 fwd = player.transform.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f)
            {
                fwd = Vector3.forward;
            }
            fwd.Normalize();
            yaw = Quaternion.LookRotation(fwd, Vector3.up).eulerAngles.y;

            Vector3 basePos = player.transform.position;
            float fallbackY = GetPlayerFeetY();
            float dist = Mathf.Max(2.5f, desiredDistance);
            try
            {
                RaycastHit hit;
                if (Physics.Raycast(basePos, fwd, out hit, dist, ~0, QueryTriggerInteraction.Ignore))
                {
                    dist = Mathf.Max(2.5f, hit.distance - 0.5f);
                }
            }
            catch (Exception)
            {
            }
            for (int attempt = 0; attempt < 6; attempt++)
            {
                Vector3 p = basePos + fwd * dist;
                p.y = 0f;
                Cell cell = null;
                try { cell = ec.CellFromPosition(p); } catch (Exception) { }
                if (cell != null)
                {
                    spot = p;
                    floorY = cell.FloorWorldPosition.y;
                    return true;
                }
                dist = Mathf.Max(1.5f, dist - 1.0f);
            }
            spot = basePos + fwd * 2.5f;
            try
            {
                Cell cell = ec.CellFromPosition(spot);
                if (cell != null)
                {
                    floorY = cell.FloorWorldPosition.y;
                }
                else
                {
                    floorY = FloorYAt(spot, fallbackY);
                }
            }
            catch (Exception)
            {
                floorY = fallbackY;
            }
            return true;
        }

        private static float FloorYAt(Vector3 pos, float fallback)
        {
            try
            {
                RaycastHit hit;
                Vector3 origin = new Vector3(pos.x, fallback + 2.5f, pos.z);
                if (Physics.Raycast(origin, Vector3.down, out hit, 8f, ~0,
                    QueryTriggerInteraction.Ignore))
                {
                    if (hit.normal.y > 0.4f)
                    {
                        return hit.point.y;
                    }
                }
            }
            catch (Exception)
            {
            }
            return fallback;
        }

        public static string noteOpenReason = "";
        public static string noteCloseReason = "";
        public static int noteOpenCount;
        public static int noteCloseCount;
        public static float noteOpenTime;
        public static float noteCloseTime;
        public static bool noteOpenRawMouse;
        public static bool noteOpenRawE;
        public static bool noteOpenInteract;

        private static void OnGreenNoteClicked(CheatNotebookPickup pickup)
        {
            noteSeen = true;
            noteOpenReason = "pickup";
            noteOpenRawMouse = Input.GetMouseButtonDown(0);
            noteOpenRawE = Input.GetKeyDown(KeyCode.E);
            noteOpenInteract = false;
            try
            {
                InputManager im = InputManager.Instance;
                if (im != null)
                {
                    noteOpenInteract = im.GetDigitalInput("Interact", true);
                }
            }
            catch (Exception)
            {
            }
            noteOpenCount++;
            noteOpenTime = Time.time;
            OpenNote();
        }

        public static string CloseNoteForAudit()
        {
            CloseNote(true);
            return "closed";
        }

        private static void OpenNote()
        {
            noteOpen = true;
            noteOpenedFrame = Time.frameCount;
            noteOpenedUnscaledTime = Time.unscaledTime;
            noteCloseReason = "";
            // Stop movement and mouse look while the note is being read.
            noteSavedFreezePlayer = CheatState.FreezePlayer;
            CheatState.FreezePlayer = true;
            noteFreezeApplied = true;
            try
            {
                CursorManager cursorManager = Singleton<CursorManager>.Instance;
                if (cursorManager != null)
                {
                    cursorManager.UnlockCursor();
                    cursorManager.cursorLocked = false;
                }
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            catch (Exception)
            {
            }
        }

        private static void CloseNote(bool restoreCursor)
        {
            bool wasOpen = noteOpen;
            noteOpen = false;
            if (wasOpen)
            {
                noteCloseCount++;
                noteCloseTime = Time.time;
                if (string.IsNullOrEmpty(noteCloseReason))
                {
                    noteCloseReason = "external";
                }
            }
            if (noteFreezeApplied)
            {
                CheatState.FreezePlayer = noteSavedFreezePlayer;
                noteFreezeApplied = false;
            }
            if (!wasOpen || !restoreCursor)
            {
                return;
            }
            try
            {
                if (CheatState.Player != null && !CheatState.MenuOpen)
                {
                    CursorManager cursorManager = Singleton<CursorManager>.Instance;
                    if (cursorManager != null)
                    {
                        cursorManager.LockCursor();
                        cursorManager.cursorLocked = true;
                    }
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }
            catch (Exception)
            {
            }
        }

        private static Texture2D LoadPngResource(string resourceName, ref Texture2D cache)
        {
            if (cache != null)
            {
                return cache;
            }
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                Stream stream = asm.GetManifestResourceStream(resourceName);
                if (stream == null)
                {
                    string[] names = asm.GetManifestResourceNames();
                    string suffix = resourceName.Substring(resourceName.LastIndexOf('.') + 1);
                    for (int i = 0; i < names.Length; i++)
                    {
                        if (names[i].EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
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
                cache = tex;
                return tex;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Texture2D GetNullNoteTexture()
        {
            if (CheatLoc.IsRussian)
            {
                return LoadPngResource(NullNoteRuResource, ref nullNoteRuTexture);
            }
            return LoadPngResource(NullNoteEnResource, ref nullNoteEnTexture);
        }

        private static Texture2D GetNoteOkTexture()
        {
            if (noteOkTexture != null)
            {
                return noteOkTexture;
            }
            try
            {
                const int scale = 4;
                int width = PixelFont.Measure("OK", scale) + 2;
                int height = 7 * scale + 2;
                Color32[] px = new Color32[width * height];
                for (int i = 0; i < px.Length; i++)
                {
                    px[i] = new Color32(0, 0, 0, 0);
                }
                PixelFont.Draw(px, width, height, "OK", new Color32(255, 255, 255, 255),
                    1, 1, scale, false);
                noteOkTexture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                noteOkTexture.hideFlags = HideFlags.HideAndDontSave;
                noteOkTexture.filterMode = FilterMode.Point;
                noteOkTexture.wrapMode = TextureWrapMode.Clamp;
                noteOkTexture.SetPixels32(px);
                noteOkTexture.Apply();
            }
            catch (Exception)
            {
                noteOkTexture = null;
            }
            return noteOkTexture;
        }

        private static void DrawNote()
        {
            EnsureOverlayTextures();
            Fill(new Rect(0f, 0f, Screen.width, Screen.height), Color.black, 0.96f);

            Texture2D tex = GetNullNoteTexture();
            Rect noteRect;
            if (tex != null)
            {
                float maxW = Screen.width - 24f;
                float maxH = Screen.height - 24f;
                float scale = Mathf.Min(maxW / tex.width, maxH / tex.height);
                float w = tex.width * scale;
                float h = tex.height * scale;
                noteRect = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
                GUI.color = Color.white;
                GUI.DrawTexture(noteRect, tex, ScaleMode.StretchToFill, true);
            }
            else
            {
                noteRect = new Rect(Screen.width * 0.08f, Screen.height * 0.08f,
                    Screen.width * 0.84f, Screen.height * 0.84f);
                Fill(noteRect, new Color(0.93f, 0.93f, 0.9f), 1f);
                string fallback = CheatLoc.IsRussian
                    ? "Привет. Я тут случайно убил двойника Балди... Так что будь на чеку. - Нулл"
                    : "Hello. I accidentally killed my doppelganger. So, be on high alert... - Null";
                DrawBigText(fallback, Color.black, 1f, 0.035f, 0.3f);
            }

            Rect ok = new Rect(noteRect.x + noteRect.width * 0.16f,
                noteRect.y + noteRect.height * 0.6f,
                noteRect.width * 0.22f, noteRect.height * 0.095f);
            bool hover = Event.current != null && ok.Contains(Event.current.mousePosition);
            Fill(ok, hover ? new Color(0.16f, 0.16f, 0.16f) : Color.black, 1f);
            Fill(new Rect(ok.x, ok.y, ok.width, 2f), new Color(0.85f, 0.95f, 0.85f), 0.35f);
            Fill(new Rect(ok.x, ok.yMax - 2f, ok.width, 2f), new Color(0.85f, 0.95f, 0.85f), 0.35f);

            Texture2D okTex = GetNoteOkTexture();
            if (okTex != null)
            {
                int steps = Mathf.Max(1,
                    Mathf.RoundToInt(ok.height * 0.5f / okTex.height));
                float tw = okTex.width * steps;
                float th = okTex.height * steps;
                float maxWidth = ok.width * 0.8f;
                if (tw > maxWidth)
                {
                    float shrink = maxWidth / tw;
                    tw *= shrink;
                    th *= shrink;
                }
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(ok.center.x - tw * 0.5f, ok.center.y - th * 0.5f,
                    tw, th), okTex);
            }

            Event e = Event.current;
            if (e != null)
            {
                // Клик, поднявший тетрадь, и первые полсекунды записку не
                // закрывают. Клавиши здесь не слушаем: их свежее нажатие
                // ловит Update (GetKeyDown), события IMGUI могут устареть.
                bool settled = Time.frameCount > noteOpenedFrame &&
                    Time.unscaledTime - noteOpenedUnscaledTime >= 0.5f;
                if (settled && e.type == EventType.MouseDown && e.button == 0 &&
                    ok.Contains(e.mousePosition))
                {
                    noteCloseReason = "ok";
                    CloseNote(true);
                    e.Use();
                }
            }
            GUI.color = Color.white;
        }

        private static void SetActivityField(Activity act, string name, object value)
        {
            try
            {
                FieldInfo f = typeof(Activity).GetField(name,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null)
                {
                    f.SetValue(act, value);
                }
            }
            catch (Exception)
            {
            }
        }

        // Засчитываем тетрадь без вызова BaseGameManager.CollectNotebooks:
        // иначе игра при достижении лимита включает "бонусный режим" у машины.
        public static void CollectNotebookForEvent(CheatNotebookPickup pickup)
        {
            try
            {
                if (pickup != null)
                {
                    collectedPickups.Add(pickup);
                }
                if (manager == null || ec == null)
                {
                    return;
                }
                int found = manager.FoundNotebooks + 1;
                SetManagerInt("foundNotebooks", found);
                UpdateHud(found, ec.notebookTotal);
            }
            catch (Exception)
            {
            }
        }

        // Null забирает тетради: счёт уменьшается, а тетради снова появляются.
        private static void StealNotebooks(int count)
        {
            try
            {
                if (manager == null || ec == null || count <= 0)
                {
                    return;
                }
                int want = Mathf.Min(count, manager.FoundNotebooks);
                int stolen = 0;
                while (stolen < want && collectedPickups.Count > 0)
                {
                    CheatNotebookPickup pickup = collectedPickups[collectedPickups.Count - 1];
                    collectedPickups.RemoveAt(collectedPickups.Count - 1);
                    if (pickup == null)
                    {
                        continue;
                    }
                    pickup.Reactivate(FindRandomNotebookPosition());
                    stolen++;
                }
                if (stolen > 0)
                {
                    int found = Mathf.Max(0, manager.FoundNotebooks - stolen);
                    SetManagerInt("foundNotebooks", found);
                    UpdateHud(found, ec.notebookTotal);
                    CheatUI.Notify("NULL забрал тетради: " + stolen, CheatUI.Danger);
                }
            }
            catch (Exception)
            {
            }
        }

        private static Vector3 FindRandomNotebookPosition()
        {
            try
            {
                if (ec == null)
                {
                    return Vector3.zero;
                }
                for (int attempt = 0; attempt < 40; attempt++)
                {
                    Cell cell = ec.RandomCell(false, false, true);
                    if (cell != null && IsGoodEventCell(cell))
                    {
                        Vector3 pos = cell.CenterWorldPosition;
                        pos.y = GetPlayerFeetY() + 2f;
                        return pos;
                    }
                }
            }
            catch (Exception)
            {
            }
            return player == null ? Vector3.zero : player.transform.position + player.transform.forward * 2f;
        }

        private static void RemoveExtraNotebooks()
        {
            for (int i = 0; i < extraNotebookObjects.Count; i++)
            {
                GameObject go = extraNotebookObjects[i];
                if (go == null)
                {
                    continue;
                }
                try
                {
                    UnityEngine.Object.Destroy(go);
                }
                catch (Exception)
                {
                }
            }
            extraNotebookObjects.Clear();
            collectedPickups.Clear();
        }

        private static Sprite FindNotebookSprite(Notebook template)
        {
            try
            {
                Sprite[] all = Resources.FindObjectsOfTypeAll<Sprite>();
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].name == "Notebooks")
                    {
                        return all[i];
                    }
                }
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].name != null &&
                        all[i].name.StartsWith("NotebookAnim_Sheet_", StringComparison.OrdinalIgnoreCase))
                    {
                        return all[i];
                    }
                }
                if (template != null)
                {
                    SpriteRenderer tsr = template.GetComponentInChildren<SpriteRenderer>(true);
                    if (tsr != null)
                    {
                        return tsr.sprite;
                    }
                }
            }
            catch (Exception)
            {
            }
            return null;
        }

        // После Null Style все мат. машины считаются решёнными,
        // а их тетради (если ещё не собраны) просто лежат и их можно забрать.
        private static void SolveMathMachines()
        {
            try
            {
                MathMachine[] machines = Resources.FindObjectsOfTypeAll<MathMachine>();
                for (int i = 0; i < machines.Length; i++)
                {
                    MathMachine mm = machines[i];
                    if (mm == null || mm.gameObject == null || !mm.gameObject.scene.IsValid())
                    {
                        continue;
                    }
                    try
                    {
                        SetActivityField(mm, "completed", true);
                        mm.SetBonusMode(false);
                        Notebook nb = GetActivityNotebook(mm);
                        if (nb != null && !nb.collected)
                        {
                            try
                            {
                                nb.gameObject.SetActive(true);
                            }
                            catch (Exception)
                            {
                            }
                            SetNotebookCollected(nb, false);
                            nb.Hide(false);
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private static Notebook GetActivityNotebook(Activity act)
        {
            try
            {
                FieldInfo f = typeof(Activity).GetField("notebook",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                return f == null ? null : f.GetValue(act) as Notebook;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void RestoreManagerSnapshot()
        {
            SetManagerInt("foundNotebooks", savedFoundNotebooks);
            SetManagerInt("missedNotebooks", savedMissedNotebooks);
            SetManagerBool("allNotebooksFound", savedAllNotebooksFound);
            SetManagerFloat("notebookAngerVal", savedNotebookAngerVal);
            // Возвращаем общее число тетрадей уровня (оно менялось при добавлении лишних).
            try
            {
                if (ec != null && savedNotebookTotal > 0)
                {
                    ec.notebookTotal = savedNotebookTotal;
                }
            }
            catch (Exception)
            {
            }
            UpdateHud(savedFoundNotebooks, savedNotebookTotal);
        }

        private static bool AllNotebooksCollected()
        {
            if (manager == null || ec == null)
            {
                return false;
            }

            // Во время Null Style цель задаётся нами (по этажу).
            int total = DesiredNotebookCount();
            if (ec != null && ec.notebookTotal > 0)
            {
                total = ec.notebookTotal;
            }
            if (total <= 0)
            {
                return false;
            }
            return manager.FoundNotebooks >= total;
        }

        private static bool ModeFloorDone()
        {
            try
            {
                if (CheatFloors.CurrentFloor() == CheatFloors.SecretFloor)
                {
                    return CheatFloors.SecretFound >= CheatFloors.SecretTarget;
                }
            }
            catch (Exception)
            {
            }
            return AllNotebooksCollected();
        }

        private static void CompleteModeFloor()
        {
            int floor = 0;
            try
            {
                floor = CheatFloors.CurrentFloor();
            }
            catch (Exception)
            {
            }
            StopFinale();
            DestroyNull();
            StopScareSound();
            ClearNullRoute();
            CloseNote(false);
            phase = Phase.Idle;
            timer = 0f;
            modeFloorCleared = true;
            if (floor >= CheatFloors.SecretFloor)
            {
                CompleteModeRun();
                return;
            }
            if (floor == 5)
            {
                // Все этажи пройдены: шестого этажа нет, сразу титры один раз.
                CheatUI.Notify("99 STYLE: все этажи пройдены!", CheatUI.Success);
                CompleteModeRun();
                try { CheatCredits.StartModeCompletedCredits(); } catch (Exception) { }
                return;
            }
            CheatUI.Notify("99 STYLE: этаж пройден. Идите к лифту.", CheatUI.Success);
        }

        private static void CompleteModeRun()
        {
            StopFinale();
            CloseNote(false);
            DestroyEntranceProps();
            modeActive = false;
            modePendingStart = false;
            modeFloorCleared = false;
            modeFloorEc = null;
            StopMusic();
            StopScareSound();
            DestroyNull();
            ClearNullRoute();
            RestoreBlockFlag();
            modeRunBlockSaved = false;
            CheatCredits.MarkModeCompleted();
            try { Style99Manager.OnRunStopped(true); } catch (Exception) { }
            phase = Phase.Idle;
            ClearSnapshots();
        }

        private static void Complete()
        {
            if (modeActive)
            {
                CompleteModeFloor();
                return;
            }
            StopVoice();
            StopMusic();
            StopScareSound();
            CloseNote(false);
            DestroyEntranceProps();
            RestoreNpcs();
            RestoreBaldi();
            DestroyNull();
            SetLightsOff(false);
            RestoreLightsSnapshot();
            RestorePosters();
            RestoreWallNullFaces();
            RestoreEnvironmentCorruption();
            RestoreBlockFlag();

            // Возвращаем состояние тетрадей, которое было ДО Null Style
            // (например, было собрано 2 из 4 — снова будет 2).
            RemoveExtraNotebooks();
            RestoreNotebooksSnapshot();
            RestoreManagerSnapshot();
            SolveMathMachines();

            CheatUI.Notify("Null Style завершён: все тетради собраны", CheatUI.Success);
            ClearSnapshots();
            phase = Phase.Idle;
        }

        // ------------------------------------------------------------ outro

        private static void StartOutro()
        {
            outroStarted = false;
            outroVoiceStarted = false;
            outroVoiceAt = 0f;
            outroVoiceEndTime = 0f;
            // Страховка, чтобы ивент не завис, если ТВ недоступен.
            outroDeadline = Time.time + 20f;
            timer = 0f;
            phase = Phase.Outro;
        }

        private static void UpdateOutro()
        {
            if (!outroStarted)
            {
                if (timer < 0.9f)
                {
                    return;
                }
                if (!StartOutroTv())
                {
                    if (Time.time > outroDeadline)
                    {
                        FinishOutro();
                    }
                    return;
                }
                outroStarted = true;
                // AnnounceEvent: Exclamation(2.5с) → Static(0.25с) → BaldiSpeaks.
                outroVoiceAt = timer + 2.75f;
                return;
            }

            if (!outroVoiceStarted)
            {
                if (timer >= outroVoiceAt)
                {
                    PlayOutroVoice();
                    outroVoiceStarted = true;
                    outroVoiceEndTime = timer + (outroClip == null ? NoVoiceFreezeTime : outroClip.length) + 0.1f;
                }
                return;
            }

            // Дальше ждём именно конца клипа: дедлайн нужен только пока
            // озвучка ещё не началась, иначе длинная фраза обрывается.
            if (timer >= outroVoiceEndTime)
            {
                FinishOutro();
            }
        }

        private static bool StartOutroTv()
        {
            try
            {
                BaldiTV tv = GetBaldiTv();
                if (tv == null)
                {
                    return false;
                }
                AudioClip clip = LoadOutroClip();
                if (clip == null)
                {
                    return false;
                }
                if (outroSoundObject != null)
                {
                    UnityEngine.Object.Destroy(outroSoundObject);
                }
                // Без hasAnimation: рот ведём мы сами, аниматор ТВ не трогаем.
                outroSoundObject = MakeVoiceSound(clip, false);
                if (tv.gameObject != null && !tv.gameObject.activeSelf)
                {
                    tv.gameObject.SetActive(true);
                }
                tv.ReInit();
                tv.AnnounceEvent(outroSoundObject);
                MuteTvAudio();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void PlayOutroVoice()
        {
            AudioClip clip = LoadOutroClip();
            if (clip == null)
            {
                StopMouth();
                return;
            }
            try
            {
                // Прямой AudioSource вместо audMan.PlaySingle (см. PlayBaldiAnnouncement).
                PlayBaldiFallback(clip);
            }
            catch (Exception)
            {
            }

            try
            {
                Image img = GetBaldiImage();
                if (img != null && mouthOriginalSprite == null)
                {
                    mouthOriginalSprite = img.sprite;
                }
            }
            catch (Exception)
            {
            }
            SetBaldiImageVisible(true);
            StartMouthForClip(clip);
        }

        private static void FinishOutro()
        {
            StopMouth();
            StopVoice();
            try
            {
                if (outroSoundObject != null)
                {
                    UnityEngine.Object.Destroy(outroSoundObject);
                }
            }
            catch (Exception)
            {
            }
            outroSoundObject = null;
            try
            {
                if (outroAnnounceSound != null)
                {
                    UnityEngine.Object.Destroy(outroAnnounceSound);
                }
            }
            catch (Exception)
            {
            }
            outroAnnounceSound = null;
            outroStarted = false;
            outroVoiceStarted = false;
            ClearSnapshots();
            phase = Phase.Idle;
        }

        // Аварийное завершение финальной сцены (ручная остановка/смена сцены).
        private static bool IsSecretNullFloor()
        {
            try
            {
                return modeActive && ec != null && CheatFloors.CurrentFloor() == CheatFloors.SecretFloor;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static bool PlayerInHall()
        {
            try
            {
                if (player == null || ec == null) return false;
                Vector3 pos = player.transform.position;
                Cell c = ec.CellFromPosition(pos);
                // Hall, Buffer and the main hall all count as "the corridor".
                if (IsCorridorCell(c))
                {
                    return true;
                }
                if (c != null)
                {
                    return false;
                }
                // Fallback when the exact cell lookup misses: nearest corridor
                // cell centre very close to the player on XZ.
                if (corridorCells.Count == 0)
                {
                    BuildCorridorCells();
                }
                for (int i = 0; i < corridorCells.Count; i++)
                {
                    Cell cc = corridorCells[i];
                    if (cc == null) continue;
                    Vector3 center = cc.CenterWorldPosition;
                    float dx = center.x - pos.x;
                    float dz = center.z - pos.z;
                    if (dx * dx + dz * dz < 4f)
                    {
                        return true;
                    }
                }
                return false;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Diagnostic for the entrance scene (bloody Baldi and green note).
        public static string EntranceAuditText()
        {
            StringBuilder sb = new StringBuilder();
            try
            {
                sb.Append("mode=").Append(modeActive ? "1" : "0");
                sb.Append("|phase=").Append(phase);
                sb.Append("|noteopen=").Append(noteOpen ? "1" : "0");
                sb.Append("|noteseen=").Append(noteSeen ? "1" : "0");
                sb.Append("|pending=").Append(entranceSpawnPending ? "1" : "0");
                sb.Append("|spawntimer=").Append(entranceSpawnTimer.ToString("F1",
                    System.Globalization.CultureInfo.InvariantCulture));
                sb.Append("|stable=").Append(entranceStableTime.ToString("F1",
                    System.Globalization.CultureInfo.InvariantCulture));
                sb.Append("|gateopen=").Append(entranceGateTime > 0f ? "1" : "0");
                sb.Append("|bodydistchosen=").Append(entranceBodyDistance.ToString("F1",
                    System.Globalization.CultureInfo.InvariantCulture));
                try
                {
                    InputManager im = InputManager.Instance;
                    if (im != null)
                    {
                        sb.Append("|interact=").Append(im.GetDigitalInput("Interact", true) ? "1" : "0");
                    }
                }
                catch (Exception)
                {
                }
                sb.Append("|timescale=").Append(Time.timeScale.ToString("F2",
                    System.Globalization.CultureInfo.InvariantCulture));
                sb.Append("|rawmouse=").Append(Input.GetMouseButtonDown(0) ? "1" : "0");
                sb.Append("|rawe=").Append(Input.GetKeyDown(KeyCode.E) ? "1" : "0");
                sb.Append("|clickatt=").Append(CheatNotebookPickup.clickAttempts)
                    .Append("|clickrejf=").Append(CheatNotebookPickup.clickRejectedFresh)
                    .Append("|clickrejy=").Append(CheatNotebookPickup.clickRejectedSight)
                    .Append("|clickacc=").Append(CheatNotebookPickup.clickAccepted)
                    .Append("|clickwhy=").Append(CheatNotebookPickup.clickLastReason);
                sb.Append("|noreason=").Append(noteOpenReason)
                    .Append("|ncreason=").Append(noteCloseReason)
                    .Append("|nocount=").Append(noteOpenCount)
                    .Append("|nccount=").Append(noteCloseCount)
                    .Append("|norawm=").Append(noteOpenRawMouse ? "1" : "0")
                    .Append("|norawe=").Append(noteOpenRawE ? "1" : "0")
                    .Append("|noint=").Append(noteOpenInteract ? "1" : "0");
                int liveBaldis = 0;
                try
                {
                    Baldi[] allBaldiAudit = Resources.FindObjectsOfTypeAll<Baldi>();
                    for (int i = 0; i < allBaldiAudit.Length; i++)
                    {
                        Baldi b = allBaldiAudit[i];
                        if (b == null || b.gameObject == null || !b.gameObject.scene.IsValid())
                        {
                            continue;
                        }
                        if (!b.gameObject.activeInHierarchy)
                        {
                            continue;
                        }
                        if (finaleActive && ReferenceEquals(b, finaleBaldi))
                        {
                            continue;
                        }
                        liveBaldis++;
                    }
                }
                catch (Exception)
                {
                }
                for (int i = 0; i < happyBaldiRefs.Count; i++)
                {
                    GameObject hg = happyBaldiRefs[i];
                    if (hg != null && hg.activeInHierarchy)
                    {
                        liveBaldis++;
                    }
                }
                sb.Append("|livebaldi=").Append(liveBaldis);
                sb.Append("|doorsigns=").Append(doorSignObjects.Count)
                    .Append("|doorsignerr=").Append(doorSignError);
                sb.Append("|").Append(Style99Manager.AuditText99());
                sb.Append("|noteage=").Append(greenNoteSpawnTime < 0f ? "-1" :
                    (Time.time - greenNoteSpawnTime).ToString("F1",
                        System.Globalization.CultureInfo.InvariantCulture));
                try
                {
                    Entity ent = player != null && player.plm != null ? player.plm.Entity : null;
                    if (ent != null)
                    {
                        sb.Append("|interactdisabled=").Append(ent.InteractionDisabled ? "1" : "0");
                        sb.Append("|frozen=").Append(ent.Frozen ? "1" : "0");
                    }
                    InputManager im2 = InputManager.Instance;
                    if (im2 != null && player != null && player.plm != null)
                    {
                        Vector2 mAbs, mDelta, cAbs, cDelta;
                        im2.GetAnalogInput(player.plm.movementAnalogData, out mAbs, out mDelta);
                        im2.GetAnalogInput(player.plm.cameraAnalogData, out cAbs, out cDelta);
                        sb.Append("|mv=").Append(mAbs.ToString("F2"))
                            .Append("|mvd=").Append(mDelta.ToString("F2"))
                            .Append("|cv=").Append(cAbs.ToString("F2"))
                            .Append("|cvd=").Append(cDelta.ToString("F2"));
                    }
                }
                catch (Exception)
                {
                }
            }
            catch (Exception) { }
            try
            {
                sb.Append("|body=");
                if (bloodyBaldiBody == null)
                {
                    sb.Append("null");
                }
                else
                {
                    sb.Append(bloodyBaldiBody.activeInHierarchy ? "1" : "0");
                    sb.Append("|bodypos=").Append(bloodyBaldiBody.transform.position.ToString("F2"));
                    sb.Append("|bodyscale=").Append(bloodyBaldiBody.transform.lossyScale.ToString("F2"));
                    Renderer r = bloodyBaldiBody.GetComponent<Renderer>();
                    sb.Append("|bodybounds=").Append(r == null ? "null" : r.bounds.size.ToString("F2"));
                    Camera cam = GetAuditCamera();
                    if (cam != null)
                    {
                        Vector3 bsp = cam.WorldToScreenPoint(bloodyBaldiBody.transform.position);
                        sb.Append("|bodyscreen=").Append(bsp.x.ToString("F0")).Append(",")
                            .Append(bsp.y.ToString("F0")).Append(",").Append(bsp.z.ToString("F0"));
                    }
                    if (player != null)
                    {
                        sb.Append("|bodydist=").Append(Vector3.Distance(
                            player.transform.position, bloodyBaldiBody.transform.position)
                            .ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
                    }
                }
                sb.Append("|bodytex=").Append(bloodyBaldiTexture == null ? "null" :
                    bloodyBaldiTexture.width + "x" + bloodyBaldiTexture.height);
                sb.Append("|bodyerr=").Append(entranceBodyError);
            }
            catch (Exception) { }
            try
            {
                sb.Append("|screen=").Append(Screen.width).Append("x").Append(Screen.height);
                Texture2D noteTex = GetNullNoteTexture();
                if (noteTex != null)
                {
                    sb.Append("|notetex=").Append(noteTex.width).Append("x").Append(noteTex.height);
                    float maxW = Screen.width - 24f;
                    float maxH = Screen.height - 24f;
                    float scale = Mathf.Min(maxW / noteTex.width, maxH / noteTex.height);
                    float w = noteTex.width * scale;
                    float h = noteTex.height * scale;
                    float nx = (Screen.width - w) * 0.5f;
                    float ny = (Screen.height - h) * 0.5f;
                    float okx = nx + w * 0.16f;
                    float oky = ny + h * 0.6f;
                    float okw = w * 0.22f;
                    float okh = h * 0.095f;
                    sb.Append("|okrect=").Append(okx.ToString("F0")).Append(",")
                        .Append(oky.ToString("F0")).Append(",")
                        .Append(okw.ToString("F0")).Append(",")
                        .Append(okh.ToString("F0"));
                }
            }
            catch (Exception) { }
            try
            {
                sb.Append("|note=");
                if (greenNoteObject == null)
                {
                    sb.Append("null");
                }
                else
                {
                    sb.Append(greenNoteObject.activeInHierarchy ? "1" : "0");
                    sb.Append("|notepos=").Append(greenNoteObject.transform.position.ToString("F2"));
                    sb.Append("|notescale=").Append(greenNoteObject.transform.lossyScale.ToString("F2"));
                    SpriteRenderer sr = greenNoteObject.GetComponent<SpriteRenderer>();
                    if (sr != null)
                    {
                        Renderer r = sr;
                        sb.Append("|notebounds=").Append(r.bounds.size.ToString("F2"));
                        Sprite s = sr.sprite;
                        if (s != null)
                        {
                            sb.Append("|sprite=").Append(s.name);
                            sb.Append("|spriterect=").Append(s.rect.width.ToString("F0"))
                                .Append("x").Append(s.rect.height.ToString("F0"));
                            sb.Append("|spritebounds=").Append(s.bounds.size.ToString("F2"));
                            sb.Append("|spritetex=").Append(s.texture == null ? "null" :
                                s.texture.width + "x" + s.texture.height);
                            sb.Append("|ppu=").Append(s.pixelsPerUnit.ToString("F1"));
                        }
                    }
                    sb.Append("|notelayer=").Append(LayerMask.LayerToName(greenNoteObject.layer));
                    Collider c = greenNoteObject.GetComponent<Collider>();
                    sb.Append("|notecol=").Append(c == null ? "null" : (c.enabled ? "1" : "0"));
                    sb.Append("|noteerr=").Append(entranceNoteError);
                    Camera cam = GetAuditCamera();
                    if (cam != null)
                    {
                        Vector3 sp = cam.WorldToScreenPoint(greenNoteObject.transform.position);
                        sb.Append("|notescreen=").Append(sp.x.ToString("F0")).Append(",")
                            .Append(sp.y.ToString("F0")).Append(",").Append(sp.z.ToString("F0"));
                    }
                    if (player != null)
                    {
                        sb.Append("|notedist=").Append(Vector3.Distance(
                            player.transform.position, greenNoteObject.transform.position)
                            .ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
                    }
                }
            }
            catch (Exception ex)
            {
                sb.Append("|noteauditerr=").Append(ex.GetType().Name);
            }
            try
            {
                Notebook t = FindNotebookTemplateLocal();
                SpriteRenderer tv = t == null ? null : t.GetComponentInChildren<SpriteRenderer>(true);
                if (t != null)
                {
                    sb.Append("|troot=").Append(t.transform.lossyScale.ToString("F2"));
                }
                if (tv != null)
                {
                    sb.Append("|tvisual=").Append(tv.transform.lossyScale.ToString("F2"));
                    sb.Append("|tvisbounds=").Append(tv.bounds.size.ToString("F2"));
                    sb.Append("|tsprite=").Append(tv.sprite == null ? "null" : tv.sprite.name);
                }
                else
                {
                    sb.Append("|tvisual=null");
                }
            }
            catch (Exception) { }
            try
            {
                if (player != null)
                {
                    sb.Append("|playerpos=").Append(player.transform.position.ToString("F2"));
                    sb.Append("|playerfwd=").Append(player.transform.forward.ToString("F2"));
                    sb.Append("|feet=").Append(GetPlayerFeetY().ToString("F2"));
                }
                Camera cam = GetAuditCamera();
                if (cam != null)
                {
                    sb.Append("|campos=").Append(cam.transform.position.ToString("F2"));
                    sb.Append("|camfwd=").Append(cam.transform.forward.ToString("F2"));
                }
                if (ec != null)
                {
                    sb.Append("|spawnpos=").Append(ec.spawnPoint.ToString("F2"));
                    sb.Append("|spawnfwd=").Append((ec.spawnRotation * Vector3.forward).ToString("F2"));
                }
            }
            catch (Exception) { }
            try
            {
                Elevator elev = UnityEngine.Object.FindObjectOfType<Elevator>();
                if (elev != null)
                {
                    sb.Append("|elev=").Append(elev.name).Append("@")
                        .Append(elev.transform.position.ToString("F2"));
                    sb.Append("|elevfwd=").Append(elev.transform.forward.ToString("F2"));
                    sb.Append("|elevup=").Append(elev.transform.up.ToString("F2"));
                    int n = elev.transform.childCount;
                    sb.Append("|elevchildren=").Append(n);
                    for (int i = 0; i < n && i < 6; i++)
                    {
                        Transform ch = elev.transform.GetChild(i);
                        sb.Append("|ech").Append(i).Append("=").Append(ch.name).Append("@")
                            .Append(ch.position.ToString("F2"));
                    }
                }
            }
            catch (Exception) { }
            return sb.ToString();
        }

        private static Camera GetAuditCamera()
        {
            try
            {
                Camera cam = Camera.main;
                if (cam != null)
                {
                    return cam;
                }
                return UnityEngine.Object.FindObjectOfType<Camera>();
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static string FinaleAuditText()
        {
            bool baldiActive = finaleBaldi != null && finaleBaldi.gameObject != null && finaleBaldi.gameObject.activeInHierarchy;
            float dist = -1f;
            string baldiPos = "null";
            try
            {
                if (finaleBaldi != null && finaleBaldi.gameObject != null)
                {
                    baldiPos = finaleBaldi.transform.position.ToString();
                    if (player != null)
                    {
                        dist = Vector3.Distance(finaleBaldi.transform.position, player.transform.position);
                    }
                }
            }
            catch (Exception) { }
            int floor = 0;
            try { floor = CheatFloors.CurrentFloor(); } catch (Exception) { }
            int foundCount = 0;
            try
            {
                foundCount = CheatFloors.SecretFound;
                if (manager != null && manager.FoundNotebooks > foundCount) foundCount = manager.FoundNotebooks;
            }
            catch (Exception) { }
            string baldiName = finaleBaldi == null || finaleBaldi.gameObject == null ? "null" : finaleBaldi.gameObject.name;
            int baldiTutorial = finaleBaldi != null && IsTutorialBaldi(finaleBaldi) ? 1 : 0;
            return "triggered=" + (finaleTriggered ? 1 : 0)
                + ",active=" + (finaleActive ? 1 : 0)
                + ",mode=" + (modeActive ? 1 : 0)
                + ",phase=" + phase
                + ",floor=" + floor
                + ",inHall=" + (PlayerInHall() ? 1 : 0)
                + ",progress=" + NotebookProgress().ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
                + ",found=" + foundCount
                + ",baldi=" + (finaleBaldi == null ? "null" : "ok")
                + ",baldiActive=" + (baldiActive ? 1 : 0)
                + ",spawned=" + (finaleIsSpawned ? 1 : 0)
                + ",baldiName=" + baldiName
                + ",tutorial=" + baldiTutorial
                + ",baldiPos=" + baldiPos
                + ",dist=" + dist.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                + ",audio=" + (finaleSource != null && finaleSource.isPlaying ? 1 : 0)
                + ",walk=" + CheatState.WalkSpeed.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                + ",run=" + CheatState.RunSpeed.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)
                + ",fov=" + CheatState.Fov.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        }

        private static float NotebookProgress()
        {
            try
            {
                if (CheatFloors.CurrentFloor() == CheatFloors.SecretFloor)
                {
                    int total = CheatFloors.SecretTarget;
                    if (total <= 0) return 0f;
                    return (float)CheatFloors.SecretFound / (float)total;
                }
                if (manager == null) return 0f;
                int total2 = manager.NotebookTotal;
                if (total2 <= 0) return 0f;
                return (float)manager.FoundNotebooks / (float)total2;
            }
            catch (Exception)
            {
                return 0f;
            }
        }

        private static bool HasFinaleNotebook()
        {
            int target = 19;
            try { target = CheatFloors.SecretTarget; } catch (Exception) { }
            if (target <= 0) target = 19;
            try
            {
                if (CheatFloors.SecretFound >= target)
                {
                    return true;
                }
            }
            catch (Exception) { }
            try
            {
                return manager != null && manager.FoundNotebooks >= target;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Шестой этаж пройден только когда лифт реально завершает этаж
        // (игрок внутри, двери закрыты). Просто подойти к лифту мало.
        private static bool PlayerEnteredElevatorFinishing()
        {
            try
            {
                if (ec == null || ec.Elevators == null)
                {
                    return false;
                }
                for (int i = 0; i < ec.Elevators.Count; i++)
                {
                    Elevator elevator = ec.Elevators[i];
                    if (elevator != null &&
                        elevator.CurrentState == ElevatorState.FinishingLevel)
                    {
                        return true;
                    }
                }
                return false;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Отдельный секретный этаж (без Null Style): та же финальная
        // погоня после 19-й тетради. В Null Style финал ведёт Update().
        private static void UpdateStandaloneFinale()
        {
            try
            {
                if (!CheatFloors.SecretActive)
                {
                    standaloneFinaleDone = false;
                    if (finaleActive)
                    {
                        StopFinale();
                    }
                    return;
                }
                ec = CheatState.Ec;
                player = CheatState.Player;
                try { manager = Singleton<BaseGameManager>.Instance; } catch (Exception) { }
                if (ec == null || player == null)
                {
                    if (finaleActive)
                    {
                        StopFinale();
                    }
                    return;
                }
                if (!finaleTriggered)
                {
                    if (!standaloneFinaleDone && CheatFloors.SecretTarget > 0 &&
                        CheatFloors.SecretFound >= CheatFloors.SecretTarget)
                    {
                        TriggerFinale();
                    }
                    return;
                }
                if (!finaleActive)
                {
                    return;
                }
                float dt = Time.deltaTime;
                if (dt > 0f)
                {
                    UpdateFinale(dt);
                }
                if (PlayerEnteredElevatorFinishing())
                {
                    StopFinale();
                    standaloneFinaleDone = true;
                }
            }
            catch (Exception)
            {
            }
        }

        private static void UpdateFinaleTrigger()
        {
            if (!IsSecretNullFloor() || finaleTriggered || phase != Phase.Chase)
            {
                return;
            }
            finaleWasInHall = PlayerInHall();
            // Finale starts the moment the last (19th) notebook is collected:
            // after that Baldi hunts the player while they escape.
            if (!HasFinaleNotebook())
            {
                return;
            }
            TriggerFinale();
        }

        private static void TriggerFinale()
        {
            if (finaleTriggered) return;
            finaleTriggered = true;
            finaleActive = true;
            try { StopMusic(); } catch (Exception) { }
            try { StopScareSound(); } catch (Exception) { }
            try { StopActiveEvents(); } catch (Exception) { }
            try { CheatFloors.PauseSecretFloorMusic(); } catch (Exception) { }
            try { CheatFloors.SilenceVanillaMusic(); } catch (Exception) { }
            try { RestoreEnvironmentCorruption(); } catch (Exception) { }
            try { RestorePosters(); } catch (Exception) { }
            try { RestoreWallNullFaces(); } catch (Exception) { }
            try { RestoreLightsSnapshot(); } catch (Exception) { }
            try { if (ec != null) ec.SetAllLights(true); } catch (Exception) { }
            try { StartFinaleAudio(); } catch (Exception) { }
            try { BoostPlayerForFinale(); } catch (Exception) { }
            try { SpawnFinaleBaldi(); } catch (Exception) { }
            CheatUI.Notify("Беги.", CheatUI.Danger);
        }

        private static void UpdateFinale(float dt)
        {
            try { if (ec != null) ec.SetAllLights(true); } catch (Exception) { }
            try { CheatFloors.PauseSecretFloorMusic(); } catch (Exception) { }
            try { CheatFloors.SilenceVanillaMusic(); } catch (Exception) { }
            BoostPlayerForFinale();
            UpdateFinaleBaldi(dt);
        }

        private static AudioClip LoadFinaleClip()
        {
            if (finaleClip != null)
            {
                return finaleClip;
            }
            return LoadVoiceResource(FinaleResource, ref finaleClip, "OpenCodeCheats_NullStyleFinale");
        }

        private static void StartFinaleAudio()
        {
            try
            {
                if (finaleSource != null)
                {
                    if (!finaleSource.isPlaying)
                    {
                        finaleSource.Play();
                    }
                    return;
                }
                if (finaleClip == null)
                {
                    LoadFinaleClip();
                }
                if (finaleClip == null)
                {
                    Debug.LogWarning("[FunCheat] Finale song clip failed to load");
                    return;
                }
                GameObject go = new GameObject("OpenCodeCheats_NullStyleFinale");
                go.hideFlags = HideFlags.HideAndDontSave;
                finaleSource = go.AddComponent<AudioSource>();
                finaleSource.clip = finaleClip;
                finaleSource.playOnAwake = false;
                finaleSource.loop = true;
                finaleSource.spatialBlend = 0f;
                finaleSource.volume = FinaleVolume;
                finaleSource.pitch = 1f;
                finaleSource.priority = 0;
                finaleSource.bypassEffects = false;
                finaleSource.bypassListenerEffects = false;
                finaleSource.bypassReverbZones = false;
                finaleSource.ignoreListenerPause = true;
                finaleSource.Play();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[FunCheat] Finale audio failed: " + ex.Message);
            }
        }

        private static void StopFinaleAudio()
        {
            if (finaleSource == null)
            {
                return;
            }
            try
            {
                finaleSource.Stop();
            }
            catch (Exception)
            {
            }
            try
            {
                UnityEngine.Object.Destroy(finaleSource.gameObject);
            }
            catch (Exception)
            {
            }
            finaleSource = null;
        }

        private static void BoostPlayerForFinale()
        {
            try
            {
                if (!finalePlayerBoostSaved)
                {
                    finaleSavedWalkSpeed = CheatState.WalkSpeed;
                    finaleSavedRunSpeed = CheatState.RunSpeed;
                    finaleSavedStaminaMax = CheatState.StaminaMax;
                    finaleSavedFov = CheatState.Fov;
                    finaleSavedInfiniteStamina = CheatState.InfiniteStamina;
                    finalePlayerBoostSaved = true;
                }
                CheatState.WalkSpeed = Mathf.Min(Mathf.Max(28f, finaleSavedWalkSpeed * 1.75f), 55f);
                CheatState.RunSpeed = Mathf.Min(Mathf.Max(42f, finaleSavedRunSpeed * 1.75f), 80f);
                CheatState.StaminaMax = Mathf.Max(CheatState.StaminaMax, 200f);
                CheatState.InfiniteStamina = true;
                CheatState.Fov = 120f;
                if (player != null && player.plm != null)
                {
                    player.plm.stamina = player.plm.staminaMax;
                }
            }
            catch (Exception)
            {
            }
        }

        private static void RestorePlayerAfterFinale()
        {
            if (!finalePlayerBoostSaved) return;
            try
            {
                CheatState.WalkSpeed = finaleSavedWalkSpeed;
                CheatState.RunSpeed = finaleSavedRunSpeed;
                CheatState.StaminaMax = finaleSavedStaminaMax;
                CheatState.Fov = finaleSavedFov;
                CheatState.InfiniteStamina = finaleSavedInfiniteStamina;
            }
            catch (Exception)
            {
            }
            finalePlayerBoostSaved = false;
        }

        private static Cell PickFinaleSpawnCell()
        {
            if (corridorCells.Count == 0)
            {
                BuildCorridorCells();
            }
            Vector3 pp = player == null ? Vector3.zero : player.transform.position;
            // Euclidean distance is misleading on the huge F6: a nearby corridor
            // cell can be a very long walk away through the maze. Prefer a cell
            // whose actual grid path from the player is about 45 units.
            try
            {
                Cell playerCell = CellAt(pp);
                if (playerCell != null && ec != null)
                {
                    List<Cell> candidates = new List<Cell>();
                    for (int i = 0; i < corridorCells.Count; i++)
                    {
                        Cell c = corridorCells[i];
                        if (c == null) continue;
                        float d = Vector3.Distance(c.CenterWorldPosition, pp);
                        if (d >= 12f && d <= 110f)
                        {
                            candidates.Add(c);
                        }
                    }
                    int stride = 1;
                    if (candidates.Count > 48)
                    {
                        stride = candidates.Count / 48;
                    }
                    Cell bestPath = null;
                    float bestPathScore = float.MaxValue;
                    for (int i = 0; i < candidates.Count; i += stride)
                    {
                        Cell c = candidates[i];
                        List<Cell> gp;
                        bool succ;
                        ec.FindPath(playerCell, c, PathType.Nav, out gp, out succ);
                        if (!succ || gp == null || gp.Count == 0) continue;
                        float pathLen = gp.Count * 5f;
                        float score = Mathf.Abs(pathLen - 45f);
                        if (score < bestPathScore)
                        {
                            bestPathScore = score;
                            bestPath = c;
                        }
                    }
                    if (bestPath != null)
                    {
                        return bestPath;
                    }
                }
            }
            catch (Exception) { }

            Cell best = null;
            Cell farthest = null;
            float bestScore = float.MaxValue;
            float farDist = -1f;
            for (int i = 0; i < corridorCells.Count; i++)
            {
                Cell c = corridorCells[i];
                if (c == null) continue;
                float d = Vector3.Distance(c.CenterWorldPosition, pp);
                if (d > farDist) { farDist = d; farthest = c; }
                if (d < 12f) continue;
                float score = Mathf.Abs(d - 32f);
                if (score < bestScore) { bestScore = score; best = c; }
            }
            return best != null ? best : farthest;
        }

        private static bool IsTutorialBaldi(Baldi b)
        {
            if (b == null) return false;
            try
            {
                FieldInfo f = Compat.ResolveField(typeof(Baldi), "tutorialMode",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                object v = f == null ? null : f.GetValue(b);
                return v is bool && (bool)v;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static Baldi FindBaldiPrefab()
        {
            // Prefer the normal Baldi prefab from a template floor's
            // forced/potential NPC lists (the one the game itself spawns),
            // never the tutorial Baldi.
            try
            {
                SceneObject[] scenes = Resources.FindObjectsOfTypeAll<SceneObject>();
                for (int i = 0; i < scenes.Length; i++)
                {
                    SceneObject scene = scenes[i];
                    if (scene == null) continue;
                    if (scene.forcedNpcs != null)
                    {
                        for (int j = 0; j < scene.forcedNpcs.Length; j++)
                        {
                            Baldi b = scene.forcedNpcs[j] as Baldi;
                            if (b != null && !IsTutorialBaldi(b))
                            {
                                return b;
                            }
                        }
                    }
                    if (scene.potentialNPCs != null)
                    {
                        for (int j = 0; j < scene.potentialNPCs.Count; j++)
                        {
                            WeightedNPC w = scene.potentialNPCs[j];
                            Baldi b = w == null ? null : w.selection as Baldi;
                            if (b != null && !IsTutorialBaldi(b))
                            {
                                return b;
                            }
                        }
                    }
                }
            }
            catch (Exception) { }

            // Fallback: best-scoring Baldi asset (outside any scene, not tutorial).
            Baldi best = null;
            int bestScore = -1;
            try
            {
                Baldi[] all = Resources.FindObjectsOfTypeAll<Baldi>();
                for (int i = 0; i < all.Length; i++)
                {
                    Baldi b = all[i];
                    if (b == null || b.gameObject == null) continue;
                    int score = 0;
                    if (!b.gameObject.scene.IsValid()) score += 4;
                    if (!IsTutorialBaldi(b)) score += 4;
                    string nm = b.gameObject.name ?? "";
                    if (nm.IndexOf("Tutorial", StringComparison.OrdinalIgnoreCase) < 0) score += 2;
                    if (score > bestScore) { bestScore = score; best = b; }
                }
            }
            catch (Exception) { }
            return best;
        }

        private static void TeleportNpc99(NPC npc, Vector3 pos)
        {
            try
            {
                if (npc == null)
                {
                    return;
                }
                Entity ent = npc.Navigator == null ? null : npc.Navigator.Entity;
                if (ent != null)
                {
                    ent.Teleport(pos);
                }
                else
                {
                    npc.transform.position = pos;
                }
            }
            catch (Exception)
            {
                try { npc.transform.position = pos; } catch (Exception) { }
            }
        }

        public static Baldi FindOrSpawnBaldi99(Vector3 pos)
        {
            try
            {
                Baldi existing = null;
                try { existing = ec == null ? null : ec.GetBaldi(); } catch (Exception) { }
                if (existing == null || existing.gameObject == null ||
                    !existing.gameObject.scene.IsValid() || IsTutorialBaldi(existing))
                {
                    Baldi[] all = Resources.FindObjectsOfTypeAll<Baldi>();
                    for (int i = 0; i < all.Length; i++)
                    {
                        Baldi b = all[i];
                        if (b != null && b.gameObject != null && b.gameObject.scene.IsValid() &&
                            !IsTutorialBaldi(b))
                        {
                            existing = b;
                            break;
                        }
                    }
                }
                if (existing != null && existing.gameObject != null)
                {
                    finaleBaldi = existing;
                    finaleIsSpawned = false;
                    existing.gameObject.SetActive(true);
                    TeleportNpc99(existing, pos);
                    return existing;
                }
                Baldi prefab = FindBaldiPrefab();
                if (prefab == null || ec == null)
                {
                    return null;
                }
                NPC spawned = ec.SpawnNPC(prefab, IntVector2.GetGridPosition(pos));
                if (spawned == null)
                {
                    return null;
                }
                Baldi result = spawned as Baldi;
                if (result == null)
                {
                    result = spawned.GetComponent<Baldi>();
                }
                if (result == null)
                {
                    UnityEngine.Object.Destroy(spawned.gameObject);
                    return null;
                }
                finaleBaldi = result;
                finaleIsSpawned = true;
                TeleportNpc99(result, pos);
                return result;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Playtime FindPlaytimePrefab99()
        {
            try
            {
                SceneObject[] scenes = Resources.FindObjectsOfTypeAll<SceneObject>();
                for (int i = 0; i < scenes.Length; i++)
                {
                    SceneObject scene = scenes[i];
                    if (scene == null || scene.forcedNpcs == null)
                    {
                        continue;
                    }
                    for (int j = 0; j < scene.forcedNpcs.Length; j++)
                    {
                        Playtime p = scene.forcedNpcs[j] as Playtime;
                        if (p != null)
                        {
                            return p;
                        }
                    }
                }
            }
            catch (Exception)
            {
            }
            try
            {
                Playtime[] all = Resources.FindObjectsOfTypeAll<Playtime>();
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].gameObject != null &&
                        !all[i].gameObject.scene.IsValid())
                    {
                        return all[i];
                    }
                }
            }
            catch (Exception)
            {
            }
            return null;
        }

        public static Playtime FindOrSpawnPlaytime99(Vector3 pos)
        {
            try
            {
                Playtime existing = null;
                Playtime[] all = Resources.FindObjectsOfTypeAll<Playtime>();
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].gameObject != null &&
                        all[i].gameObject.scene.IsValid())
                    {
                        existing = all[i];
                        break;
                    }
                }
                if (existing != null && existing.gameObject != null)
                {
                    existing.gameObject.SetActive(true);
                    TeleportNpc99(existing, pos);
                    return existing;
                }
                Playtime prefab = FindPlaytimePrefab99();
                if (prefab == null || ec == null)
                {
                    return null;
                }
                NPC spawned = ec.SpawnNPC(prefab, IntVector2.GetGridPosition(pos));
                if (spawned == null)
                {
                    return null;
                }
                Playtime result = spawned as Playtime;
                if (result == null)
                {
                    result = spawned.GetComponent<Playtime>();
                }
                if (result == null)
                {
                    UnityEngine.Object.Destroy(spawned.gameObject);
                    return null;
                }
                style99SpawnedObjects.Add(spawned.gameObject);
                TeleportNpc99(result, pos);
                return result;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Principal FindPrincipalPrefab99()
        {
            try
            {
                SceneObject[] scenes = Resources.FindObjectsOfTypeAll<SceneObject>();
                for (int i = 0; i < scenes.Length; i++)
                {
                    SceneObject scene = scenes[i];
                    if (scene == null)
                    {
                        continue;
                    }
                    if (scene.forcedNpcs != null)
                    {
                        for (int j = 0; j < scene.forcedNpcs.Length; j++)
                        {
                            Principal p = scene.forcedNpcs[j] as Principal;
                            if (p != null)
                            {
                                return p;
                            }
                        }
                    }
                    if (scene.potentialNPCs != null)
                    {
                        for (int j = 0; j < scene.potentialNPCs.Count; j++)
                        {
                            WeightedNPC w = scene.potentialNPCs[j];
                            Principal p = w == null ? null : w.selection as Principal;
                            if (p != null)
                            {
                                return p;
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
            }
            try
            {
                Principal[] all = Resources.FindObjectsOfTypeAll<Principal>();
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].gameObject != null &&
                        !all[i].gameObject.scene.IsValid())
                    {
                        return all[i];
                    }
                }
            }
            catch (Exception)
            {
            }
            return null;
        }

        public static Principal FindOrSpawnPrincipal99(Vector3 pos)
        {
            try
            {
                Principal existing = null;
                try
                {
                    if (ec != null && ec.Npcs != null)
                    {
                        for (int i = 0; i < ec.Npcs.Count; i++)
                        {
                            Principal p = ec.Npcs[i] as Principal;
                            if (p != null)
                            {
                                existing = p;
                                break;
                            }
                        }
                    }
                }
                catch (Exception)
                {
                }
                if (existing == null)
                {
                    Principal[] all = Resources.FindObjectsOfTypeAll<Principal>();
                    for (int i = 0; i < all.Length; i++)
                    {
                        Principal p = all[i];
                        if (p != null && p.gameObject != null && p.gameObject.scene.IsValid())
                        {
                            existing = p;
                            break;
                        }
                    }
                }
                if (existing != null && existing.gameObject != null)
                {
                    existing.gameObject.SetActive(true);
                    TeleportNpc99(existing, pos);
                    return existing;
                }
                Principal prefab = FindPrincipalPrefab99();
                if (prefab == null || ec == null)
                {
                    return null;
                }
                NPC spawned = ec.SpawnNPC(prefab, IntVector2.GetGridPosition(pos));
                if (spawned == null)
                {
                    return null;
                }
                Principal result = spawned as Principal;
                if (result == null)
                {
                    result = spawned.GetComponent<Principal>();
                }
                if (result == null)
                {
                    UnityEngine.Object.Destroy(spawned.gameObject);
                    return null;
                }
                style99SpawnedObjects.Add(spawned.gameObject);
                TeleportNpc99(result, pos);
                return result;
            }
            catch (Exception)
            {
                return null;
            }
        }

        public static bool TryGetNearestOfficePosition99(Vector3 from, out Vector3 pos)
        {
            pos = Vector3.zero;
            try
            {
                if (ec == null)
                {
                    return false;
                }
                List<Cell> all = ec.AllCells();
                if (all == null)
                {
                    return false;
                }
                Cell best = null;
                float bestDist = float.MaxValue;
                for (int i = 0; i < all.Count; i++)
                {
                    Cell c = all[i];
                    if (c == null || c.room == null ||
                        c.room.category != RoomCategory.Office)
                    {
                        continue;
                    }
                    float d = Vector3.Distance(c.CenterWorldPosition, from);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        best = c;
                    }
                }
                if (best != null)
                {
                    pos = best.CenterWorldPosition;
                    return true;
                }
            }
            catch (Exception)
            {
            }
            return false;
        }

        public static bool TryCollectNotebookNear99(Vector3 pos, float radius)
        {
            try
            {
                for (int i = 0; i < extraNotebookObjects.Count; i++)
                {
                    GameObject go = extraNotebookObjects[i];
                    if (go == null || !go.activeInHierarchy)
                    {
                        continue;
                    }
                    CheatNotebookPickup pickup = go.GetComponentInChildren<CheatNotebookPickup>(true);
                    if (pickup == null)
                    {
                        continue;
                    }
                    if (Vector3.Distance(pickup.transform.position, pos) <= radius &&
                        pickup.CollectFromPlaytime())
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

        public static bool TryGetNearestNotebookPosition99(Vector3 from, out Vector3 pos)
        {
            pos = Vector3.zero;
            bool found = false;
            float best = float.MaxValue;
            try
            {
                for (int i = 0; i < extraNotebookObjects.Count; i++)
                {
                    GameObject go = extraNotebookObjects[i];
                    if (go == null || !go.activeInHierarchy)
                    {
                        continue;
                    }
                    CheatNotebookPickup pickup = go.GetComponentInChildren<CheatNotebookPickup>(true);
                    if (pickup == null)
                    {
                        continue;
                    }
                    float d = Vector3.Distance(pickup.transform.position, from);
                    if (d < best)
                    {
                        best = d;
                        pos = pickup.transform.position;
                        found = true;
                    }
                }
            }
            catch (Exception)
            {
            }
            return found;
        }

        public static bool TryGetNearestCorridorPosition99(Vector3 from, out Vector3 pos)
        {
            pos = Vector3.zero;
            try
            {
                if (corridorCells.Count == 0)
                {
                    BuildCorridorCells();
                }
                Cell best = null;
                float bestDist = float.MaxValue;
                for (int i = 0; i < corridorCells.Count; i++)
                {
                    Cell c = corridorCells[i];
                    if (c == null)
                    {
                        continue;
                    }
                    float d = Vector3.Distance(c.CenterWorldPosition, from);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        best = c;
                    }
                }
                if (best != null)
                {
                    pos = best.CenterWorldPosition;
                    return true;
                }
            }
            catch (Exception)
            {
            }
            return false;
        }

        private static void TeleportFinaleBaldi(Vector3 pos)
        {
            try
            {
                Navigator nav = finaleBaldi.Navigator;
                Entity ent = nav == null ? null : nav.Entity;
                if (ent != null)
                {
                    ent.Teleport(pos);
                }
                else
                {
                    finaleBaldi.transform.position = pos;
                }
            }
            catch (Exception)
            {
                try { finaleBaldi.transform.position = pos; } catch (Exception) { }
            }
        }

        private static float GetBaldiFloatField(Baldi b, string fieldName, float fallbackValue)
        {
            try
            {
                FieldInfo f = Compat.ResolveField(typeof(Baldi), fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                object v = f == null ? null : f.GetValue(b);
                return v is float ? (float)v : fallbackValue;
            }
            catch (Exception) { return fallbackValue; }
        }

        private static void SetBaldiFloatField(Baldi b, string fieldName, float value)
        {
            try
            {
                FieldInfo f = Compat.ResolveField(typeof(Baldi), fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null) f.SetValue(b, value);
            }
            catch (Exception) { }
        }

        private static void SetupFinaleBaldi()
        {
            if (finaleBaldi == null) return;
            try { finaleBaldi.gameObject.SetActive(true); } catch (Exception) { }
            try { finaleBaldi.enabled = true; } catch (Exception) { }
            try
            {
                Navigator nav = finaleBaldi.Navigator;
                Entity ent = nav == null ? null : nav.Entity;
                if (ent != null)
                {
                    ent.SetActive(true);
                    ent.SetVisible(true);
                    ent.SetFrozen(false);
                }
            }
            catch (Exception) { }
            try
            {
                Animator[] anims = finaleBaldi.GetComponentsInChildren<Animator>(true);
                for (int i = 0; i < anims.Length; i++)
                {
                    if (anims[i] != null && anims[i].speed <= 0f) anims[i].speed = 1f;
                }
            }
            catch (Exception) { }
            if (!finaleBaldiSpeedSaved)
            {
                finaleBaldiSavedBaseAnger = finaleBaldi.baseAnger;
                finaleSavedBaseSpeed = GetBaldiFloatField(finaleBaldi, "baseSpeed", 0f);
                finaleBaldiSavedSpeedMultiplier = GetBaldiFloatField(finaleBaldi, "speedMultiplier", 1f);
                finaleSavedAnger = GetBaldiFloatField(finaleBaldi, "anger", 0.1f);
                finaleBaldiSpeedSaved = true;
            }
            ApplyFinaleBaldiSpeed();
        }

        private static void ApplyFinaleBaldiSpeed()
        {
            if (finaleBaldi == null) return;
            try { finaleBaldi.baseAnger = Mathf.Max(finaleBaldi.baseAnger, 2f); } catch (Exception) { }
            try { finaleBaldi.SetAnger(10f); } catch (Exception) { }
            SetBaldiFloatField(finaleBaldi, "speedMultiplier", 1.5f);
            if (finaleSavedBaseSpeed > 0f)
            {
                SetBaldiFloatField(finaleBaldi, "baseSpeed", finaleSavedBaseSpeed * 1.6f);
            }
        }

        private static void SpawnFinaleBaldi()
        {
            if (finaleBaldi != null) return;
            try
            {
                Cell cell = PickFinaleSpawnCell();
                Vector3 spawnPos = cell != null
                    ? cell.CenterWorldPosition
                    : (player != null ? player.transform.position + Vector3.up * 2f : Vector3.zero);

                Baldi existing = null;
                try { existing = ec == null ? null : ec.GetBaldi(); } catch (Exception) { }
                if (existing != null && existing.gameObject != null && existing.gameObject.scene.IsValid() && !IsTutorialBaldi(existing))
                {
                    finaleBaldi = existing;
                    finaleIsSpawned = false;
                    TeleportFinaleBaldi(spawnPos);
                    Debug.Log("[FunCheat] Finale uses existing scene Baldi at " + spawnPos);
                }
                else
                {
                    Baldi prefab = FindBaldiPrefab();
                    if (prefab == null || ec == null)
                    {
                        Debug.LogWarning("[FunCheat] Finale Baldi prefab not found");
                        return;
                    }
                    IntVector2 grid = IntVector2.GetGridPosition(spawnPos);
                    NPC spawned = ec.SpawnNPC(prefab, grid);
                    if (spawned == null)
                    {
                        Debug.LogWarning("[FunCheat] Finale Baldi SpawnNPC returned null");
                        return;
                    }
                    finaleBaldi = spawned as Baldi;
                    if (finaleBaldi == null)
                    {
                        finaleBaldi = spawned.GetComponent<Baldi>();
                    }
                    if (finaleBaldi == null)
                    {
                        UnityEngine.Object.Destroy(spawned.gameObject);
                        Debug.LogWarning("[FunCheat] Finale Baldi component missing after spawn");
                        return;
                    }
                    finaleIsSpawned = true;
                    TeleportFinaleBaldi(spawnPos);
                    Debug.Log("[FunCheat] Finale Baldi spawned via SpawnNPC at " + spawnPos);
                }
                SetupFinaleBaldi();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[FunCheat] Finale Baldi spawn failed: " + ex.Message);
                finaleBaldi = null;
                finaleIsSpawned = false;
            }
        }

        private static void UpdateFinaleBaldi(float dt)
        {
            finaleHearTimer -= dt;
            if (finaleBaldi == null)
            {
                if (finaleHearTimer <= 0f)
                {
                    finaleHearTimer = 1f;
                    SpawnFinaleBaldi();
                }
                return;
            }
            try
            {
                if (finaleBaldi.gameObject != null && !finaleBaldi.gameObject.activeSelf)
                {
                    finaleBaldi.gameObject.SetActive(true);
                }
                finaleBaldi.enabled = true;
                Navigator nav = finaleBaldi.Navigator;
                Entity ent = nav == null ? null : nav.Entity;
                if (ent != null)
                {
                    ent.SetActive(true);
                    ent.SetVisible(true);
                    ent.SetFrozen(false);
                }
            }
            catch (Exception) { }
            if (finaleHearTimer > 0f || player == null)
            {
                return;
            }
            finaleHearTimer = 0.25f;
            ApplyFinaleBaldiSpeed();
            bool heard = false;
            try
            {
                MethodInfo hear = Compat.ResolveMethod(typeof(Baldi), "Hear",
                    new Type[] { typeof(GameObject), typeof(Vector3), typeof(int), typeof(bool) });
                if (hear != null)
                {
                    hear.Invoke(finaleBaldi, new object[] { player.gameObject, player.transform.position, 127, false });
                    heard = true;
                }
            }
            catch (Exception) { }
            if (!heard)
            {
                try
                {
                    Navigator nav2 = finaleBaldi.Navigator;
                    if (nav2 != null)
                    {
                        nav2.FindPath(player.transform.position);
                    }
                }
                catch (Exception) { }
            }
        }

        private static void StopFinale()
        {
            StopFinaleAudio();
            RestorePlayerAfterFinale();
            try
            {
                if (finaleBaldi != null && finaleBaldi.gameObject != null)
                {
                    if (finaleIsSpawned)
                    {
                        UnityEngine.Object.Destroy(finaleBaldi.gameObject);
                    }
                    else
                    {
                        if (finaleBaldiSpeedSaved)
                        {
                            try { finaleBaldi.baseAnger = finaleBaldiSavedBaseAnger; } catch (Exception) { }
                            SetBaldiFloatField(finaleBaldi, "speedMultiplier", finaleBaldiSavedSpeedMultiplier);
                            if (finaleSavedBaseSpeed > 0f) SetBaldiFloatField(finaleBaldi, "baseSpeed", finaleSavedBaseSpeed);
                            try { finaleBaldi.SetAnger(finaleSavedAnger); } catch (Exception) { }
                        }
                        finaleBaldi.gameObject.SetActive(false);
                    }
                }
            }
            catch (Exception) { }
            ResetFinaleState();
        }

        private static void ResetFinaleState()
        {
            for (int i = 0; i < style99SpawnedObjects.Count; i++)
            {
                try
                {
                    if (style99SpawnedObjects[i] != null)
                    {
                        UnityEngine.Object.Destroy(style99SpawnedObjects[i]);
                    }
                }
                catch (Exception)
                {
                }
            }
            style99SpawnedObjects.Clear();
            finaleActive = false;
            finaleTriggered = false;
            finaleWasInHall = false;
            finaleBaldi = null;
            finaleIsSpawned = false;
            finaleHearTimer = 0f;
            finaleSavedAnger = 0f;
            finaleSavedBaseSpeed = 0f;
            finalePlayerBoostSaved = false;
            finaleBaldiSpeedSaved = false;
            finaleBaldiSavedBaseAnger = 0f;
            finaleBaldiSavedSpeedMultiplier = 0f;
        }

        private static void StopOutro()
        {
            if (phase != Phase.Outro && !outroStarted && !outroVoiceStarted)
            {
                return;
            }
            try
            {
                StopMouth();
            }
            catch (Exception)
            {
            }
            try
            {
                if (outroSoundObject != null)
                {
                    UnityEngine.Object.Destroy(outroSoundObject);
                }
            }
            catch (Exception)
            {
            }
            outroSoundObject = null;
            try
            {
                if (outroAnnounceSound != null)
                {
                    UnityEngine.Object.Destroy(outroAnnounceSound);
                }
            }
            catch (Exception)
            {
            }
            outroAnnounceSound = null;
            outroStarted = false;
            outroVoiceStarted = false;
        }

        private static void InvokeAllNotebooks()
        {
            if (manager == null)
            {
                return;
            }
            MethodInfo method = Compat.ResolveMethod(typeof(BaseGameManager), "AllNotebooks", Type.EmptyTypes);
            if (method != null)
            {
                method.Invoke(manager, null);
            }
        }

        private static void UpdateHud(int found, int total)
        {
            try
            {
                CoreGameManager core = Singleton<CoreGameManager>.Instance;
                if (core == null)
                {
                    return;
                }
                HudManager hud = core.GetHud(0);
                if (hud == null)
                {
                    return;
                }
                int max = Mathf.Max(total, found);
                hud.UpdateNotebookText(0, found.ToString() + "/" + max.ToString(), false);
                hud.SetNotebookDisplay(true);
            }
            catch (Exception)
            {
            }
        }

        private static void RestoreBlockFlag()
        {
            CheatState.BlockRandomEvents = blockSnapshot;
        }

        private static Color GetAmbientLighting()
        {
            try
            {
                FieldInfo f = Compat.ResolveField(typeof(EnvironmentController), "lighting",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null && ec != null)
                {
                    object v = f.GetValue(ec);
                    if (v is Color)
                    {
                        return (Color)v;
                    }
                }
            }
            catch (Exception)
            {
            }
            return Color.black;
        }

        private static void SetAmbientLighting(Color c)
        {
            try
            {
                FieldInfo f = Compat.ResolveField(typeof(EnvironmentController), "lighting",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null && ec != null)
                {
                    f.SetValue(ec, c);
                }
            }
            catch (Exception)
            {
            }
        }

        private static void SetLightsOff(bool off)
        {
            if (ec == null)
            {
                return;
            }
            try
            {
                ec.SetAllLights(!off);
                lightsOff = off;
            }
            catch (Exception)
            {
            }
        }

        // Кровавое/глитчевое освещение: красный свет по школе,
        // в некоторых участках — только тусклый голубой.
        private static void ApplyBloodyLights()
        {
            try
            {
                if (ec == null)
                {
                    return;
                }
                if (ambientSaved)
                {
                    SetAmbientLighting(new Color(0.35f, 0f, 0f));
                }
                if (!lightsSnapshotted || ec.lights == null)
                {
                    return;
                }

                int count = Mathf.Min(ec.lights.Count, lightCells.Count);
                for (int i = 0; i < count; i++)
                {
                    Cell c = ec.lights[i];
                    if (c == null || !c.hasLight)
                    {
                        continue;
                    }
                    bool blueZone = (i % 9 == 0) || Hash01(i * 13 + 5) > 0.88f;
                    c.lightOn = true;
                    if (blueZone)
                    {
                        c.lightColor = new Color(0.15f, 0.3f, 1f);
                        c.lightStrength = 1;
                    }
                    else
                    {
                        c.lightColor = new Color(0.85f, 0.04f, 0.04f);
                        c.lightStrength = 2;
                    }
                    ec.UpdateLightingAtCell(c);
                }
            }
            catch (Exception)
            {
            }
        }

        // Живой глитч: лампы школы случайно мигают, меняют цвет на красный/голубой и гаснут.
        private static void UpdateSchoolGlitch(float dt)
        {
            if (ec == null || ec.lights == null || ec.lights.Count == 0)
            {
                return;
            }
            glitchTimer -= dt;
            if (glitchTimer > 0f)
            {
                return;
            }
            glitchTimer = 0.1f + Rand() * 0.22f;

            try
            {
                // Периодически возвращаем базовое кровавое освещение:
                // отдельные лампы гаснут навсегда, и школа темнела бы полностью.
                if (Rand() < 0.15f)
                {
                    ApplyBloodyLights();
                }
                int bursts = 4 + (int)(Rand() * 5f);
                for (int k = 0; k < bursts; k++)
                {
                    int i = (int)(Rand() * ec.lights.Count);
                    if (i < 0 || i >= ec.lights.Count)
                    {
                        continue;
                    }
                    Cell c = ec.lights[i];
                    if (c == null || !c.hasLight)
                    {
                        continue;
                    }
                    float r = Rand();
                    if (r < 0.3f)
                    {
                        c.lightOn = false;
                    }
                    else if (r < 0.65f)
                    {
                        c.lightOn = true;
                        c.lightColor = new Color(0.9f, 0f, 0f);
                        c.lightStrength = 2;
                    }
                    else
                    {
                        c.lightOn = true;
                        c.lightColor = new Color(0.1f, 0.25f, 1f);
                        c.lightStrength = 1;
                    }
                    ec.UpdateLightingAtCell(c);
                }
                SetAmbientLighting(Rand() < 0.25f
                    ? new Color(0.08f, 0.08f, 0.45f)
                    : new Color(0.35f, 0f, 0f));

                // Глитчевое мерцание материалов школы.
                for (int i = 0; i < envCreatedMaterials.Count; i++)
                {
                    Material m = envCreatedMaterials[i];
                    if (m == null)
                    {
                        continue;
                    }
                    float v = Rand();
                    Color c;
                    if (v < 0.1f)
                    {
                        c = new Color(0.03f, 0.05f, 0.35f, 1f);
                    }
                    else if (v < 0.2f)
                    {
                        c = new Color(0.02f, 0.02f, 0.02f, 1f);
                    }
                    else
                    {
                        c = new Color(0.22f + Rand() * 0.28f, 0.01f, 0.01f, 1f);
                    }
                    TintMaterial(m, c);
                    try
                    {
                        if (m.HasProperty("_EmissionColor"))
                        {
                            m.SetColor("_EmissionColor",
                                new Color(0.15f + Rand() * 0.2f, 0f, 0f, 1f));
                        }
                    }
                    catch (Exception)
                    {
                    }
                }

                // Основной глитч школы: цвет стен/полов/потолков резко меняется.
                float gv = Rand();
                Color glitchColor;
                if (gv < 0.15f)
                {
                    glitchColor = new Color(0.05f, 0.1f, 0.5f, 1f);
                }
                else if (gv < 0.3f)
                {
                    glitchColor = new Color(0.02f, 0.02f, 0.02f, 1f);
                }
                else
                {
                    glitchColor = new Color(0.2f + Rand() * 0.35f, 0.01f, 0.01f, 1f);
                }
                ApplyEnvGlitchColors(glitchColor);
            }
            catch (Exception)
            {
            }
        }

        private static void RestoreLightsSnapshot()
        {
            try
            {
                if (ec != null)
                {
                    if (ambientSaved)
                    {
                        SetAmbientLighting(savedAmbient);
                    }
                    if (lightsSnapshotted && ec.lights != null)
                    {
                        int count = Mathf.Min(ec.lights.Count, lightCells.Count);
                        for (int i = 0; i < count; i++)
                        {
                            Cell c = ec.lights[i];
                            if (c == null)
                            {
                                continue;
                            }
                            c.lightOn = lightWasOn[i];
                            c.lightColor = lightWasColor[i];
                            c.lightStrength = lightWasStrength[i];
                            ec.UpdateLightingAtCell(c);
                        }
                    }
                }
            }
            catch (Exception)
            {
            }

            lightsSnapshotted = false;
            ambientSaved = false;
            bloodyApplied = false;
            glitchTimer = 0f;
            lightCells.Clear();
            lightWasOn.Clear();
            lightWasColor.Clear();
            lightWasStrength.Clear();
        }

        // ------------------------------------------------------------ posters

        private static Texture GetMainTextureSafe(Material m)
        {
            try
            {
                if (m != null && m.HasProperty("_MainTex"))
                {
                    return m.mainTexture;
                }
            }
            catch (Exception)
            {
            }
            return null;
        }

        private static readonly string[] EnvColorProps = { "_Color", "_BaseColor", "_TintColor", "_TextureColor" };

        // Красит материал во все цветовые свойства, которые реально есть у шейдера.
        private static void TintMaterial(Material m, Color c)
        {
            if (m == null)
            {
                return;
            }
            for (int i = 0; i < EnvColorProps.Length; i++)
            {
                try
                {
                    if (m.HasProperty(EnvColorProps[i]))
                    {
                        m.SetColor(EnvColorProps[i], c);
                    }
                }
                catch (Exception)
                {
                }
            }
        }

        private static void ApplyCreepyPosters()
        {
            RestorePosters();
            try
            {
                if (ec == null)
                {
                    return;
                }

                HashSet<Texture> posterTex = new HashSet<Texture>();
                if (ec.posterTextures != null)
                {
                    for (int i = 0; i < ec.posterTextures.Count; i++)
                    {
                        Texture t = ec.posterTextures[i];
                        if (t != null)
                        {
                            posterTex.Add(t);
                        }
                    }
                }
                if (ec.loadedPosters != null)
                {
                    for (int i = 0; i < ec.loadedPosters.Count; i++)
                    {
                        PosterObject po = ec.loadedPosters[i];
                        if (po == null)
                        {
                            continue;
                        }
                        if (po.material != null)
                        {
                            for (int j = 0; j < po.material.Length; j++)
                            {
                                Texture pmTex = GetMainTextureSafe(po.material[j]);
                                if (pmTex != null)
                                {
                                    posterTex.Add(pmTex);
                                }
                            }
                        }
                        if (po.baseTexture != null)
                        {
                            posterTex.Add(po.baseTexture);
                        }
                    }
                }

                List<Renderer> sceneRenderers = new List<Renderer>();
                UnityEngine.SceneManagement.Scene scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                GameObject[] roots = scene.GetRootGameObjects();
                for (int i = 0; i < roots.Length; i++)
                {
                    if (roots[i] == null)
                    {
                        continue;
                    }
                    Renderer[] rs = roots[i].GetComponentsInChildren<Renderer>(true);
                    for (int j = 0; j < rs.Length; j++)
                    {
                        sceneRenderers.Add(rs[j]);
                    }
                }

                for (int i = 0; i < sceneRenderers.Count; i++)
                {
                    Renderer r = sceneRenderers[i];
                    if (r == null)
                    {
                        continue;
                    }
                    Material original = r.sharedMaterial;
                    if (original == null)
                    {
                        continue;
                    }

                    // Ищем постеры только по имени объекта/материала/родителей.
                    // Сравнение по текстуре опасно: атлас может использоваться и стенами.
                    bool isPoster = false;
                    {
                        string n = r.gameObject.name;
                        if (n.IndexOf("poster", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            isPoster = true;
                        }
                        else if (original.name.IndexOf("poster", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            isPoster = true;
                        }
                        else
                        {
                            Transform p = r.transform.parent;
                            while (p != null && !isPoster)
                            {
                                if (p.name.IndexOf("poster", StringComparison.OrdinalIgnoreCase) >= 0)
                                {
                                    isPoster = true;
                                }
                                p = p.parent;
                            }
                        }
                    }
                    if (!isPoster)
                    {
                        continue;
                    }

                    int variant = posterRenderers.Count % 4;
                    Texture2D creepy = GetBloodyNullPoster(variant);
                    if (creepy == null)
                    {
                        continue;
                    }

                    Material copy = new Material(original);
                    if (copy.HasProperty("_MainTex"))
                    {
                        copy.mainTexture = creepy;
                    }
                    if (copy.HasProperty("_Color"))
                    {
                        copy.color = Color.white;
                    }
                    r.sharedMaterial = copy;

                    posterRenderers.Add(r);
                    posterOriginalMaterials.Add(original);
                    posterCreatedMaterials.Add(copy);
                }
            }
            catch (Exception)
            {
            }
        }

        private static void RestorePosters()
        {
            try
            {
                for (int i = 0; i < posterRenderers.Count; i++)
                {
                    Renderer r = posterRenderers[i];
                    if (r != null && i < posterOriginalMaterials.Count)
                    {
                        r.sharedMaterial = posterOriginalMaterials[i];
                    }
                }
            }
            catch (Exception)
            {
            }
            for (int i = 0; i < posterCreatedMaterials.Count; i++)
            {
                if (posterCreatedMaterials[i] != null)
                {
                    UnityEngine.Object.Destroy(posterCreatedMaterials[i]);
                }
            }
            posterRenderers.Clear();
            posterOriginalMaterials.Clear();
            posterCreatedMaterials.Clear();
        }

        // ------------------------------------------------------------ school corruption

        // Вся школа становится тёмно-кровавой и «глитчевой»: копии материалов
        // стен/полов/потолков перекрашиваются, часть получает рваную текстуру.
        // Оригинальные материалы не трогаются и возвращаются после ивента.
        private static void ApplyEnvironmentCorruption()
        {
            if (envCorrupted)
            {
                return;
            }
            envCorrupted = true;
            try
            {
                if (!fogSaved)
                {
                    savedFog = RenderSettings.fog;
                    savedFogColor = RenderSettings.fogColor;
                    savedFogMode = RenderSettings.fogMode;
                    savedFogDensity = RenderSettings.fogDensity;
                    fogSaved = true;
                }
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = new Color(0.06f, 0f, 0f);
                RenderSettings.fogDensity = 0.018f;

                // Перекрашиваем школу через MaterialPropertyBlock: он не создаёт
                // материалы и не ломает шейдеры (в отличие от подмены материала).
                GameObject[] roots = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
                for (int i = 0; i < roots.Length; i++)
                {
                    if (roots[i] == null)
                    {
                        continue;
                    }
                    Renderer[] rs = roots[i].GetComponentsInChildren<Renderer>(true);
                    for (int j = 0; j < rs.Length; j++)
                    {
                        Renderer r = rs[j];
                        if (r == null || r is SpriteRenderer ||
                            r is LineRenderer || r is TrailRenderer || r is SkinnedMeshRenderer)
                        {
                            continue;
                        }
                        if (r.GetType().Name.IndexOf("Particle", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            continue;
                        }
                        if (!r.gameObject.activeInHierarchy)
                        {
                            continue;
                        }
                        try
                        {
                            if (nullObject != null && r.transform.IsChildOf(nullObject.transform))
                            {
                                continue;
                            }
                            if (player != null && r.transform.IsChildOf(player.transform))
                            {
                                continue;
                            }
                            if (r.GetComponentInParent<Notebook>() != null)
                            {
                                continue;
                            }
                        }
                        catch (Exception)
                        {
                        }
                        MaterialPropertyBlock original = new MaterialPropertyBlock();
                        try
                        {
                            r.GetPropertyBlock(original);
                        }
                        catch (Exception)
                        {
                            continue;
                        }
                        // Не перетираем чужие per-instance данные.
                        if (!original.isEmpty)
                        {
                            continue;
                        }
                        envRenderers.Add(r);
                        envOriginalBlocks.Add(original);
                    }
                }
                ApplyEnvGlitchColors(new Color(0.32f, 0.02f, 0.02f));
            }
            catch (Exception)
            {
            }
        }

        private static void ApplyEnvGlitchColors(Color c)
        {
            if (envRenderers.Count == 0)
            {
                return;
            }
            try
            {
                if (envBlock == null)
                {
                    envBlock = new MaterialPropertyBlock();
                }
                envBlock.Clear();
                envBlock.SetColor("_Color", c);
                envBlock.SetColor("_BaseColor", c);
                envBlock.SetColor("_TintColor", c);
                envBlock.SetColor("_EmissionColor", new Color(c.r * 0.6f, 0f, 0f, 1f));
                for (int i = 0; i < envRenderers.Count; i++)
                {
                    Renderer r = envRenderers[i];
                    if (r != null)
                    {
                        r.SetPropertyBlock(envBlock);
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private static Material MakeCorruptedMaterial(Material orig)
        {
            try
            {
                Material m = new Material(orig);
                m.hideFlags = HideFlags.HideAndDontSave;
                Color baseCol = Color.white;
                try
                {
                    if (m.HasProperty("_Color"))
                    {
                        baseCol = m.GetColor("_Color");
                    }
                }
                catch (Exception)
                {
                }
                TintMaterial(m, new Color(baseCol.r * 0.3f + 0.06f, baseCol.g * 0.08f,
                    baseCol.b * 0.08f, baseCol.a));
                try
                {
                    if (m.HasProperty("_EmissionColor"))
                    {
                        m.EnableKeyword("_EMISSION");
                        m.SetColor("_EmissionColor", new Color(0.18f, 0f, 0f));
                    }
                }
                catch (Exception)
                {
                }
                // Часть поверхностей получает рваную глитч-текстуру.
                // Shader Graph-материалы не трогаем: у них _MainTex может
                // числиться свойством, но не быть текстурой.
                if (envCreatedMaterials.Count % 4 == 0 && m.HasProperty("_MainTex") &&
                    m.shader != null &&
                    m.shader.name.IndexOf("Graph", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    Texture2D tex = GetEnvGlitchTexture(envCreatedMaterials.Count % 3);
                    if (tex != null)
                    {
                        m.SetTexture("_MainTex", tex);
                    }
                }
                return m;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Texture2D GetEnvGlitchTexture(int variant)
        {
            while (envGlitchTextures.Count <= variant)
            {
                envGlitchTextures.Add(null);
            }
            if (envGlitchTextures[variant] == null)
            {
                envGlitchTextures[variant] = BuildEnvGlitchTexture(variant);
            }
            return envGlitchTextures[variant];
        }

        private static Texture2D BuildEnvGlitchTexture(int variant)
        {
            try
            {
                const int size = 128;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Repeat;
                Color32[] px = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float n = Hash01(x * 31 + y * 17 + variant * 113);
                        float v = 0.04f + n * 0.12f;
                        Color c = new Color(v * 1.6f, v * 0.2f, v * 0.2f, 1f);
                        if (Hash01(x * 7 + y * 131 + variant * 7) > 0.965f)
                        {
                            c = variant == 1 ? new Color(0.1f, 0.35f, 0.9f) : new Color(0.85f, 0.05f, 0.05f);
                        }
                        px[y * size + x] = c;
                    }
                }
                // Горизонтальные «рваные» полосы.
                for (int i = 0; i < 18; i++)
                {
                    int y0 = (int)(Hash01(i * 37 + variant * 11) * size);
                    int h = 1 + (int)(Hash01(i * 53 + 3) * 4f);
                    float bright = Hash01(i * 91 + variant);
                    Color stripe = bright > 0.7f ? new Color(0.5f, 0.02f, 0.02f)
                        : (bright > 0.4f ? new Color(0.05f, 0.12f, 0.4f) : new Color(0.02f, 0.02f, 0.02f));
                    for (int y = y0; y < y0 + h && y < size; y++)
                    {
                        for (int x = 0; x < size; x++)
                        {
                            px[y * size + x] = stripe;
                        }
                    }
                }
                tex.SetPixels32(px);
                tex.Apply();
                return tex;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void RestoreEnvironmentCorruption()
        {
            try
            {
                for (int i = 0; i < envRenderers.Count; i++)
                {
                    Renderer r = envRenderers[i];
                    if (r != null && i < envOriginalMaterials.Count)
                    {
                        r.sharedMaterials = envOriginalMaterials[i];
                    }
                }
            }
            catch (Exception)
            {
            }
            try
            {
                // Возвращаем исходные per-instance данные рендереров.
                for (int i = 0; i < envRenderers.Count; i++)
                {
                    Renderer r = envRenderers[i];
                    if (r != null && i < envOriginalBlocks.Count)
                    {
                        r.SetPropertyBlock(envOriginalBlocks[i]);
                    }
                }
            }
            catch (Exception)
            {
            }
            envOriginalBlocks.Clear();
            envBlock = null;
            for (int i = 0; i < envCreatedMaterials.Count; i++)
            {
                if (envCreatedMaterials[i] != null)
                {
                    UnityEngine.Object.Destroy(envCreatedMaterials[i]);
                }
            }
            for (int i = 0; i < envGlitchTextures.Count; i++)
            {
                if (envGlitchTextures[i] != null)
                {
                    UnityEngine.Object.Destroy(envGlitchTextures[i]);
                }
            }
            envRenderers.Clear();
            envOriginalMaterials.Clear();
            envCreatedMaterials.Clear();
            envGlitchTextures.Clear();
            envCorrupted = false;
            try
            {
                if (fogSaved)
                {
                    RenderSettings.fog = savedFog;
                    RenderSettings.fogColor = savedFogColor;
                    RenderSettings.fogMode = savedFogMode;
                    RenderSettings.fogDensity = savedFogDensity;
                }
            }
            catch (Exception)
            {
            }
            fogSaved = false;
        }

        private static Texture2D GetCreepyPosterTexture(int variant)
        {
            if (creepyPosterTextures == null)
            {
                creepyPosterTextures = new Texture2D[4];
            }
            int v = Mathf.Abs(variant) % 4;
            if (creepyPosterTextures[v] == null)
            {
                creepyPosterTextures[v] = BuildCreepyPoster(v);
            }
            return creepyPosterTextures[v];
        }

        private static Texture2D BuildCreepyPoster(int variant)
        {
            try
            {
                const int size = 128;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                Color32[] px = new Color32[size * size];

                bool blue = variant == 2;
                bool pale = variant == 3;
                Color baseCol = blue ? new Color(0.02f, 0.04f, 0.12f)
                    : (pale ? new Color(0.12f, 0.12f, 0.1f) : new Color(0.22f, 0.01f, 0.01f));

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float n = Hash01(x * 13 + y * 7 + variant * 97);
                        float g = 0.55f + n * 0.7f;
                        Color c = new Color(baseCol.r * g, baseCol.g * g, baseCol.b * g, 1f);
                        if (n > 0.94f)
                        {
                            c = blue ? new Color(0.15f, 0.35f, 0.95f) : new Color(0.8f, 0.05f, 0.05f);
                        }
                        px[y * size + x] = c;
                    }
                }

                // Глаза
                int eyeR = size / 11;
                int eyeY = size * 3 / 5;
                DrawPosterEye(px, size, size * 2 / 5, eyeY, eyeR);
                DrawPosterEye(px, size, size * 3 / 5, eyeY, eyeR);

                // Рот
                int mx = size / 2;
                int my = size / 4;
                int mrx = size / 6;
                int mry = size / 22;
                for (int y = my - mry; y <= my + mry; y++)
                {
                    for (int x = mx - mrx; x <= mx + mrx; x++)
                    {
                        if (x < 0 || y < 0 || x >= size || y >= size)
                        {
                            continue;
                        }
                        float dx = (x - mx) / (float)mrx;
                        float dy = (y - my) / (float)mry;
                        if (dx * dx + dy * dy <= 1f)
                        {
                            px[y * size + x] = new Color32(5, 0, 0, 255);
                        }
                    }
                }

                // Кровавые подтёки (у красных вариантов)
                if (!blue && !pale)
                {
                    for (int i = 0; i < 8; i++)
                    {
                        int x = (int)(Hash01(i * 31 + variant) * size);
                        int len = (int)(Hash01(i * 17 + 3) * size * 0.5f);
                        int w = 1 + (int)(Hash01(i * 7) * 3f);
                        for (int y = 0; y < len; y++)
                        {
                            for (int dx = 0; dx < w; dx++)
                            {
                                int xx = x + dx;
                                if (xx >= 0 && xx < size)
                                {
                                    px[y * size + xx] = new Color32(120, 0, 0, 255);
                                }
                            }
                        }
                    }
                }

                tex.SetPixels32(px);
                tex.Apply();
                return tex;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void DrawPosterEye(Color32[] px, int size, int cx, int cy, int r)
        {
            for (int y = cy - r; y <= cy + r; y++)
            {
                for (int x = cx - r; x <= cx + r; x++)
                {
                    if (x < 0 || y < 0 || x >= size || y >= size)
                    {
                        continue;
                    }
                    int dx = x - cx;
                    int dy = y - cy;
                    int d2 = dx * dx + dy * dy;
                    if (d2 <= r * r)
                    {
                        px[y * size + x] = new Color32(235, 235, 220, 255);
                    }
                    int pr = r / 3;
                    if (d2 <= pr * pr)
                    {
                        px[y * size + x] = new Color32(10, 0, 0, 255);
                    }
                }
            }
        }

        // ---------------------------------------------------------- bloody Null photos
        // Кровавая "фотка" Null: берём реальный спрайт Null из PNG, красим всё в
        // кроваво-красный, добавляем подтёки крови и тёмный фон. Эти текстуры
        // натягиваются на постеры и на собственные фотографии на стенах коридоров.

        private static Texture2D GetBloodyNullPoster(int variant)
        {
            if (bloodyNullPosters == null)
            {
                bloodyNullPosters = new Texture2D[4];
            }
            int v = Mathf.Abs(variant) % 4;
            if (bloodyNullPosters[v] == null)
            {
                bloodyNullPosters[v] = BuildBloodyNullPoster(v);
            }
            return bloodyNullPosters[v];
        }

        private static Texture2D BuildBloodyNullPoster(int variant)
        {
            try
            {
                const int size = 256;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                Color32[] px = new Color32[size * size];

                // Фон: тёмная кровавая "фотография" с потёками и виньеткой.
                int seed = variant * 131 + 7;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float n = Hash01(x * 13 + y * 7 + seed);
                        float cx = (x - size * 0.5f) / (size * 0.5f);
                        float cy = (y - size * 0.5f) / (size * 0.5f);
                        float dist = Mathf.Sqrt(cx * cx + cy * cy);
                        float vign = Mathf.Clamp01(1.15f - dist * 0.7f);
                        int r = (int)((26f + n * 64f) * vign);
                        int g = (int)((n * 12f) * vign);
                        int b = (int)((n * 10f) * vign);
                        px[y * size + x] = new Color32((byte)r, (byte)g, (byte)b, 255);
                    }
                }

                // Наносим сам спрайт Null, перекрашивая его в кровь.
                GetNullSprite();
                Texture2D src = nullSpriteTexture;
                bool drew = false;
                if (src != null)
                {
                    try
                    {
                        Color32[] sp = src.GetPixels32();
                        int sw = src.width;
                        int sh = src.height;
                        if (sp != null && sw > 0 && sh > 0)
                        {
                            float fit = size * 0.86f / (float)sh;
                            int dw = Mathf.Max(1, (int)(sw * fit));
                            int dh = Mathf.Max(1, (int)(sh * fit));
                            int ox = (size - dw) / 2;
                            int oy = (int)(size * 0.06f);
                            for (int y = 0; y < dh; y++)
                            {
                                int sy = y * sh / dh;
                                for (int x = 0; x < dw; x++)
                                {
                                    int sx = x * sw / dw;
                                    Color32 s = sp[sy * sw + sx];
                                    if (s.a < 40)
                                    {
                                        continue;
                                    }
                                    int lum = (s.r + s.g + s.b) / 3;
                                    int rr = (int)Mathf.Clamp(110f + lum * 0.85f, 0f, 255f);
                                    int gg = (int)Mathf.Clamp(lum * 0.14f, 0f, 255f);
                                    int bb = (int)Mathf.Clamp(lum * 0.12f, 0f, 255f);
                                    int pxx = ox + x;
                                    int pyy = oy + y;
                                    if (pxx >= 0 && pyy >= 0 && pxx < size && pyy < size)
                                    {
                                        px[pyy * size + pxx] = new Color32((byte)rr, (byte)gg, (byte)bb, 255);
                                    }
                                }
                            }
                            drew = true;
                        }
                    }
                    catch (Exception)
                    {
                    }
                }

                if (!drew)
                {
                    // Запасной вариант: рисуем кровавую голову с глазами.
                    int cxp = size / 2;
                    int cyp = size * 9 / 16;
                    FillEllipse(px, size, size, cxp, cyp, size / 4, size / 3, new Color32(140, 12, 12, 255));
                    FillEllipse(px, size, size, cxp - size / 12, cyp + size / 12, size / 26, size / 20, new Color32(20, 0, 0, 255));
                    FillEllipse(px, size, size, cxp + size / 12, cyp + size / 12, size / 26, size / 20, new Color32(20, 0, 0, 255));
                }

                // Кровавые подтёки сверху вниз по всей фотке.
                int drips = 10 + (variant % 3) * 3;
                for (int i = 0; i < drips; i++)
                {
                    int x = (int)(Hash01(i * 37 + seed) * size);
                    int top = (int)(Hash01(i * 53 + 11) * size * 0.7f) + size / 6;
                    int len = (int)(Hash01(i * 17 + 5) * size * 0.5f) + 6;
                    int w = 1 + (int)(Hash01(i * 7 + 2) * 3f);
                    for (int y = 0; y < len; y++)
                    {
                        int yy = top - y;
                        if (yy < 0)
                        {
                            break;
                        }
                        for (int dx = 0; dx < w; dx++)
                        {
                            int xx = x + dx;
                            if (xx >= 0 && xx < size)
                            {
                                px[yy * size + xx] = new Color32((byte)(95 + (int)(Hash01(yy * 3 + i) * 40f)), 0, 0, 255);
                            }
                        }
                    }
                }

                tex.SetPixels32(px);
                tex.Apply();
                return tex;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Texture2D GetBloodyWallTexture()
        {
            if (wallNullTexture == null)
            {
                wallNullTexture = GetBloodyNullPoster(0);
            }
            return wallNullTexture;
        }

        private static bool WallPhotoSpotFree(List<Vector3> placed, Vector3 p)
        {
            for (int i = 0; i < placed.Count; i++)
            {
                if ((placed[i] - p).sqrMagnitude < 4f)
                {
                    return false;
                }
            }
            return true;
        }

        // Ставит "фотографии" кровавого Null на стены коридоров/классов.
        private static bool IsClassCell(Cell cell)
        {
            try
            {
                return cell != null && cell.room != null &&
                    cell.room.category == RoomCategory.Class;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Табличка «глаз 99» - на дверях со стороны коридора, над дверным
        // полотном. Ставим на все двери с коридорной клеткой по одну сторону.
        private static void SpawnDoorSigns()
        {
            doorSignError = "";
            try
            {
                if (ec == null)
                {
                    return;
                }
                Texture2D tex = LoadPngResource(DoorSignResource, ref doorSignTexture);
                if (tex == null)
                {
                    doorSignError = "no-texture";
                    return;
                }
                tex.filterMode = FilterMode.Point;
                Shader shader = Shader.Find("Unlit/Transparent");
                if (shader == null)
                {
                    shader = Shader.Find("Sprites/Default");
                }
                if (shader == null)
                {
                    doorSignError = "no-shader";
                    return;
                }
                if (doorSignMaterial == null)
                {
                    doorSignMaterial = new Material(shader);
                    doorSignMaterial.hideFlags = HideFlags.HideAndDontSave;
                    doorSignMaterial.mainTexture = tex;
                    if (doorSignMaterial.HasProperty("_Color"))
                    {
                        doorSignMaterial.color = Color.white;
                    }
                }
                float signW = 1.15f;
                float signH = signW * tex.height / Mathf.Max(1, tex.width);

                List<Door> doors = new List<Door>();
                HashSet<Door> seen = new HashSet<Door>();
                if (ec.standardDoors != null)
                {
                    for (int i = 0; i < ec.standardDoors.Count; i++)
                    {
                        Door sd = ec.standardDoors[i];
                        if (sd != null && sd.gameObject != null &&
                            sd.gameObject.scene.IsValid() && seen.Add(sd))
                        {
                            doors.Add(sd);
                        }
                    }
                }
                try
                {
                    Door[] allDoors = Resources.FindObjectsOfTypeAll<Door>();
                    for (int i = 0; i < allDoors.Length; i++)
                    {
                        Door ad = allDoors[i];
                        if (ad != null && ad.gameObject != null &&
                            ad.gameObject.scene.IsValid() && seen.Add(ad))
                        {
                            doors.Add(ad);
                        }
                    }
                }
                catch (Exception)
                {
                }

                for (int i = 0; i < doors.Count; i++)
                {
                    Door d = doors[i];
                    if (d == null || d.transform == null || doorSignDoors.Contains(d))
                    {
                        continue;
                    }
                    Vector3 dp = d.transform.position;
                    Vector3 right = d.transform.right;
                    Vector3 fwd = d.transform.forward;
                    right.y = 0f;
                    fwd.y = 0f;
                    if (right.sqrMagnitude < 0.01f || fwd.sqrMagnitude < 0.01f)
                    {
                        continue;
                    }
                    right.Normalize();
                    fwd.Normalize();

                    // aTile/bTile в первый кадр могут быть ещё пустыми,
                    // поэтому сторону коридора определяем геометрически:
                    // сначала ось двери (fwd), потом вдоль стены (right).
                    List<Vector3> corrDirs = new List<Vector3>();
                    for (int axis = 0; axis < 2 && corrDirs.Count == 0; axis++)
                    {
                        Vector3[] pair = axis == 0
                            ? new Vector3[] { fwd, -fwd }
                            : new Vector3[] { right, -right };
                        for (int k = 0; k < pair.Length; k++)
                        {
                            if (DoorSideIsCorridor(dp, pair[k]))
                            {
                                corrDirs.Add(pair[k]);
                            }
                        }
                    }
                    if (corrDirs.Count == 0)
                    {
                        Cell[] tileCells = new Cell[] { DoorTileOf(d, true), DoorTileOf(d, false) };
                        for (int c = 0; c < tileCells.Length; c++)
                        {
                            Cell tile = tileCells[c];
                            if (tile == null || !IsCorridorCell(tile))
                            {
                                continue;
                            }
                            Vector3 toCell = tile.CenterWorldPosition - dp;
                            toCell.y = 0f;
                            if (toCell.sqrMagnitude < 0.01f)
                            {
                                continue;
                            }
                            toCell.Normalize();
                            Vector3[] axisDirs = new Vector3[] { fwd, -fwd, right, -right };
                            Vector3 bestDir = Vector3.zero;
                            float bestDot = 0.2f;
                            for (int a = 0; a < axisDirs.Length; a++)
                            {
                                float dot = Vector3.Dot(axisDirs[a], toCell);
                                if (dot > bestDot)
                                {
                                    bestDot = dot;
                                    bestDir = axisDirs[a];
                                }
                            }
                            if (bestDir != Vector3.zero && !corrDirs.Contains(bestDir))
                            {
                                corrDirs.Add(bestDir);
                            }
                        }
                    }
                    if (corrDirs.Count == 0)
                    {
                        continue;
                    }
                    bool createdSign = false;

                    for (int k = 0; k < corrDirs.Count; k++)
                    {
                        Vector3 corrDir = corrDirs[k];
                        float fy = GetPlayerFeetY();
                        try
                        {
                            Vector3 probe = dp + corrDir * 3.2f;
                            probe.y = fy;
                            Cell probeCell = ec.CellFromPosition(probe);
                            if (probeCell != null)
                            {
                                fy = probeCell.FloorWorldPosition.y;
                            }
                        }
                        catch (Exception)
                        {
                        }
                        Vector3 pos = dp + corrDir * 0.22f;
                        pos.y = fy + 2.85f;

                        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                        go.name = "OpenCodeCheats_DoorSign";
                        go.hideFlags = HideFlags.DontSave;
                        Collider col = go.GetComponent<Collider>();
                        if (col != null)
                        {
                            UnityEngine.Object.Destroy(col);
                        }
                        go.transform.position = pos;
                        go.transform.rotation = Quaternion.LookRotation(corrDir, Vector3.up);
                        go.transform.localScale = new Vector3(signW, signH, 1f);
                        Renderer ren = go.GetComponent<Renderer>();
                        if (ren == null)
                        {
                            UnityEngine.Object.Destroy(go);
                            continue;
                        }
                        ren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        ren.receiveShadows = false;
                        ren.sharedMaterial = doorSignMaterial;
                        doorSignObjects.Add(go);
                        createdSign = true;
                    }
                    if (createdSign)
                    {
                        doorSignDoors.Add(d);
                    }
                }
            }
            catch (Exception ex)
            {
                doorSignError = ex.GetType().Name + ": " + ex.Message;
            }
        }

        private static void SpawnWallNullFaces()
        {
            if (wallNullDecals.Count > 0)
            {
                return;
            }
            try
            {
                if (ec == null || player == null)
                {
                    return;
                }
                Texture2D tex = GetBloodyWallTexture();
                if (tex == null)
                {
                    return;
                }
                Shader shader = Shader.Find("Unlit/Texture");
                if (shader == null)
                {
                    shader = Shader.Find("Sprites/Default");
                }
                if (shader == null)
                {
                    return;
                }

                float feetY = GetPlayerFeetY();
                Vector3[] dirs = new Vector3[]
                {
                    Vector3.forward, Vector3.back, Vector3.left, Vector3.right
                };

                // Сначала вешаем несколько фоток прямо рядом с игроком — чтобы
                // их было видно сразу, а не только где-то в другом крыле школы.
                List<Vector3> placedPos = new List<Vector3>();
                try
                {
                    Vector3[] nearDirs = new Vector3[]
                    {
                        Vector3.forward, Vector3.back, Vector3.left, Vector3.right,
                        new Vector3(1f, 0f, 1f).normalized, new Vector3(-1f, 0f, 1f).normalized,
                        new Vector3(1f, 0f, -1f).normalized, new Vector3(-1f, 0f, -1f).normalized
                    };
                    Vector3 origin = player.transform.position;
                    origin.y = feetY + 2.2f;
                    for (int h = 0; h < 2; h++)
                    {
                        Vector3 o = origin + Vector3.up * (h * 1.1f);
                        for (int i = 0; i < nearDirs.Length; i++)
                        {
                            RaycastHit nh;
                            try
                            {
                                if (!Physics.Raycast(o, nearDirs[i], out nh, 18f))
                                {
                                    continue;
                                }
                            }
                            catch (Exception)
                            {
                                continue;
                            }
                            if (nh.distance < 0.8f || Mathf.Abs(nh.normal.y) > 0.5f)
                            {
                                continue;
                            }
                            if (nh.collider != null && nh.collider.isTrigger)
                            {
                                continue;
                            }
                            Vector3 nplace = nh.point + nh.normal * 0.03f;
                            nplace.y = feetY + 2.2f;
                            if (!WallPhotoSpotFree(placedPos, nplace))
                            {
                                continue;
                            }
                            CreateWallNullDecal(tex, shader, nplace, nh.normal);
                            placedPos.Add(nplace);
                        }
                    }
                }
                catch (Exception)
                {
                }

                int spawned = wallNullDecals.Count;
                int target = 96;
                int attempts = 0;
                while (spawned < target && attempts < 320)
                {
                    attempts++;
                    Cell c = null;
                    try
                    {
                        c = ec.RandomCell(false, false, true);
                    }
                    catch (Exception)
                    {
                    }
                    if (c == null || !IsGoodEventCell(c))
                    {
                        continue;
                    }
                    bool placed = false;
                    for (int d = 0; d < dirs.Length && !placed; d++)
                    {
                        Vector3 org;
                        try
                        {
                            org = c.CenterWorldPosition;
                        }
                        catch (Exception)
                        {
                            break;
                        }
                        org.y = feetY + 2.2f;
                        RaycastHit hit;
                        try
                        {
                            if (!Physics.Raycast(org, dirs[d], out hit, 10f))
                            {
                                continue;
                            }
                        }
                        catch (Exception)
                        {
                            continue;
                        }
                        if (Mathf.Abs(hit.normal.y) > 0.5f)
                        {
                            continue;
                        }
                        if (hit.collider != null && hit.collider.isTrigger)
                        {
                            continue;
                        }
                        Vector3 place = hit.point + hit.normal * 0.03f;
                        place.y = feetY + 2.2f;
                        if (!WallPhotoSpotFree(placedPos, place))
                        {
                            placed = true; // не зацикливаемся на этой клетке
                            break;
                        }
                        CreateWallNullDecal(tex, shader, place, hit.normal);
                        placedPos.Add(place);
                        spawned++;
                        placed = true;
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private static void CreateWallNullDecal(Texture2D tex, Shader shader, Vector3 pos, Vector3 normal)
        {
            try
            {
                // Две квада спина к спине: фотка гарантированно видна с обеих
                // сторон, даже если ориентация Quad в Unity отличается.
                CreateWallNullDecalFace(tex, shader, pos + normal * 0.02f, normal);
                CreateWallNullDecalFace(tex, shader, pos + normal * 0.04f, -normal);
            }
            catch (Exception)
            {
            }
        }

        private static void CreateWallNullDecalFace(Texture2D tex, Shader shader, Vector3 pos, Vector3 facing)
        {
            try
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = "OpenCodeCheats_NullWallPhoto";
                go.hideFlags = HideFlags.HideAndDontSave;
                Collider col = go.GetComponent<Collider>();
                if (col != null)
                {
                    UnityEngine.Object.Destroy(col);
                }
                go.transform.position = pos;
                go.transform.rotation = Quaternion.LookRotation(facing, Vector3.up);
                go.transform.localScale = new Vector3(2.7f, 2.7f, 1f);
                Renderer r = go.GetComponent<Renderer>();
                if (r == null)
                {
                    UnityEngine.Object.Destroy(go);
                    return;
                }
                Material m = new Material(shader);
                m.mainTexture = tex;
                if (m.HasProperty("_Color"))
                {
                    m.color = Color.white;
                }
                r.sharedMaterial = m;
                wallNullDecals.Add(go);
                wallNullMaterials.Add(m);
            }
            catch (Exception)
            {
            }
        }

        private static void RestoreWallNullFaces()
        {
            for (int i = 0; i < wallNullDecals.Count; i++)
            {
                if (wallNullDecals[i] != null)
                {
                    UnityEngine.Object.Destroy(wallNullDecals[i]);
                }
            }
            wallNullDecals.Clear();
            for (int i = 0; i < wallNullMaterials.Count; i++)
            {
                if (wallNullMaterials[i] != null)
                {
                    UnityEngine.Object.Destroy(wallNullMaterials[i]);
                }
            }
            wallNullMaterials.Clear();
            wallNullTexture = null;
        }

        private static BaldiTV GetBaldiTv()
        {
            try
            {
                CoreGameManager core = Singleton<CoreGameManager>.Instance;
                if (core == null)
                {
                    return null;
                }
                HudManager hud = core.GetHud(0);
                if (hud == null)
                {
                    return null;
                }
                return hud.BaldiTv;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static AudioManager GetTvAudioManager()
        {
            BaldiTV tv = GetBaldiTv();
            if (tv == null)
            {
                return null;
            }
            try
            {
                FieldInfo field = Compat.ResolveField(typeof(BaldiTV), "baldiTvAudioManager",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                return field == null ? null : field.GetValue(tv) as AudioManager;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void MakeTvAudioDry(BaldiTV tv)
        {
            try
            {
                FieldInfo field = Compat.ResolveField(typeof(BaldiTV), "baldiTvAudioManager",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                AudioManager audio = field == null ? null : field.GetValue(tv) as AudioManager;
                if (audio == null || audio.audioDevice == null)
                {
                    return;
                }
                audio.audioDevice.spatialBlend = 0f;
                audio.audioDevice.bypassEffects = true;
                audio.audioDevice.bypassListenerEffects = true;
                audio.audioDevice.bypassReverbZones = true;
            }
            catch (Exception)
            {
            }
        }

        private static void ShowBaldiTvAnnounce()
        {
            try
            {
                BaldiTV tv = GetBaldiTv();
                if (tv == null)
                {
                    return;
                }

                // Пустой SoundObject: ТВ выезжает/анонсирует как ивент, но без лишней речи.
                SoundObject dummy = null;
                try
                {
                    dummy = ScriptableObject.CreateInstance<SoundObject>();
                    dummy.subtitle = false;
                }
                catch (Exception)
                {
                }

                try
                {
                    tv.AnnounceEvent(dummy);
                    MakeTvAudioDry(tv);
                }
                catch (Exception)
                {
                    try
                    {
                        tv.Speak(dummy);
                        MakeTvAudioDry(tv);
                    }
                    catch (Exception)
                    {
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        // ------------------------------------------------------------ null

        // Собирает все клетки коридоров. Главный коридор - ec.mainHall, он может
        // отсутствовать в ec.rooms, поэтому добавляем его и сцену целиком.
        private static void BuildCorridorCells()
        {
            corridorCells.Clear();
            corridorCellSet.Clear();
            diagRooms = 0;
            diagHallRooms = 0;
            try
            {
                if (ec == null)
                {
                    return;
                }
                HashSet<RoomController> seenRooms = new HashSet<RoomController>();
                AddCorridorRoom(ec.mainHall, seenRooms);
                if (ec.rooms != null)
                {
                    diagRooms = ec.rooms.Count;
                    for (int i = 0; i < ec.rooms.Count; i++)
                    {
                        RoomController room = ec.rooms[i];
                        if (room != null && (room.category == RoomCategory.Hall || room.category == RoomCategory.Buffer))
                        {
                            AddCorridorRoom(room, seenRooms);
                        }
                    }
                }
                try
                {
                    RoomController[] allRooms = Resources.FindObjectsOfTypeAll<RoomController>();
                    for (int i = 0; i < allRooms.Length; i++)
                    {
                        RoomController room = allRooms[i];
                        if (room == null || room.gameObject == null || !room.gameObject.scene.IsValid())
                        {
                            continue;
                        }
                        if (room.category == RoomCategory.Hall || room.category == RoomCategory.Buffer)
                        {
                            AddCorridorRoom(room, seenRooms);
                        }
                    }
                }
                catch (Exception)
                {
                }
                // Игровые коридоры целиком: группы FindHallways и все клетки этажа.
                try
                {
                    List<List<Cell>> halls = ec.FindHallways();
                    if (halls != null)
                    {
                        for (int i = 0; i < halls.Count; i++)
                        {
                            List<Cell> group = halls[i];
                            if (group == null) continue;
                            for (int j = 0; j < group.Count; j++)
                            {
                                Cell c = group[j];
                                if (c != null && IsCorridorCell(c) && corridorCellSet.Add(c))
                                    corridorCells.Add(c);
                            }
                        }
                    }
                }
                catch (Exception)
                {
                }
                try
                {
                    List<Cell> allCells = ec.AllCells();
                    if (allCells != null)
                    {
                        for (int i = 0; i < allCells.Count; i++)
                        {
                            Cell c = allCells[i];
                            if (c != null && IsCorridorCell(c) && corridorCellSet.Add(c))
                                corridorCells.Add(c);
                        }
                    }
                }
                catch (Exception)
                {
                }
            }
            catch (Exception)
            {
            }
        }

        private static void AddCorridorRoom(RoomController room, HashSet<RoomController> seenRooms)
        {
            if (room == null || room.cells == null || !seenRooms.Add(room))
            {
                return;
            }
            diagHallRooms++;
            for (int j = 0; j < room.cells.Count; j++)
            {
                Cell c = room.cells[j];
                if (c != null && corridorCellSet.Add(c))
                {
                    corridorCells.Add(c);
                }
            }
        }

        // Находится ли точка в коридоре по XZ: расстояние до ближайшего центра
        // коридорной клетки. Игнорирует Y, поэтому не путается с комнатами на
        // других ярусах с тем же XZ.
        private static Cell CellAt(Vector3 pos)
        {
            try
            {
                return ec == null ? null : ec.CellFromPosition(pos);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static bool IsCorridorCell(Cell cell)
        {
            try
            {
                if (cell == null || cell.room == null)
                {
                    return false;
                }
                // Коридор - это Hall плюс Buffer: буферные клетки - швы между
                // сегментами коридора, без них агент упирается в каждую границу.
                // Флаги offLimits/excludeFromOpen к проходу не относятся.
                // Главный коридор (mainHall) тоже коридор при любой категории.
                if (ec != null && cell.room == ec.mainHall)
                {
                    return true;
                }
                return cell.room.category == RoomCategory.Hall
                    || cell.room.category == RoomCategory.Buffer;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static Vector3 NearestCorridorPosition(Vector3 pos)
        {
            if (corridorCells.Count == 0)
            {
                BuildCorridorCells();
            }
            Vector3 best = Vector3.zero;
            bool found = false;
            float bestDist = float.MaxValue;
            for (int i = 0; i < corridorCells.Count; i++)
            {
                Cell c = corridorCells[i];
                if (c == null)
                {
                    continue;
                }
                Vector3 center = c.CenterWorldPosition;
                float dx = center.x - pos.x;
                float dz = center.z - pos.z;
                float d = dx * dx + dz * dz;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = center;
                    found = true;
                }
            }
            if (!found)
            {
                return pos;
            }
            Vector3 navBest;
            if (TryNavPoint(best, out navBest))
            {
                return navBest;
            }
            best.y = GetPlayerFeetY();
            return best;
        }

        // Точка цели для Null: если цель в коридоре — сама цель, иначе
        // ближайшая точка коридора (Null ждёт у двери, но не заходит внутрь).
        private static Vector3 CorridorTargetPoint(Vector3 pos)
        {
            Vector3 at = new Vector3(pos.x, GetPlayerFeetY(), pos.z);
            if (IsCorridorCell(CellAt(at)))
            {
                return pos;
            }
            return NearestValidCorridorPosition(pos);
        }

        // Точка на NavMesh рядом с заданной. Проверка клетки и warp делаются
        // по этой точке: высота у неё та же, что будет у агента.
        private static bool TryNavPoint(Vector3 pos, out Vector3 navPos)
        {
            navPos = pos;
            try
            {
                // Запрашиваем меш на высоте ног игрока: на других ярусах (комната
                // Null и т.п.) тот же XZ может относиться к другому помещению.
                Vector3 query = new Vector3(pos.x, GetPlayerFeetY(), pos.z);
                NavMeshHit hit;
                if (NavMesh.SamplePosition(query, out hit, 3f, NavMesh.AllAreas))
                {
                    navPos = hit.position;
                    return true;
                }
            }
            catch (Exception)
            {
            }
            return false;
        }

        // Ближайший центр коридорной клетки, который по факту (CellFromPosition)
        // действительно лежит в коридоре. Центры клеток у границ комнат могут
        // перекрываться чужими клетками.
        private static Vector3 NearestValidCorridorPosition(Vector3 pos)
        {
            if (corridorCells.Count == 0)
            {
                BuildCorridorCells();
            }
            Vector3 best = Vector3.zero;
            bool found = false;
            float bestDist = float.MaxValue;
            for (int i = 0; i < corridorCells.Count; i++)
            {
                Cell c = corridorCells[i];
                if (c == null)
                {
                    continue;
                }
                Vector3 center = c.CenterWorldPosition;
                Vector3 navCenter;
                if (!TryNavPoint(center, out navCenter))
                {
                    continue;
                }
                if (!IsCorridorCell(CellAt(navCenter)))
                {
                    continue;
                }
                float dx = navCenter.x - pos.x;
                float dz = navCenter.z - pos.z;
                float d = dx * dx + dz * dz;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = navCenter;
                    found = true;
                }
            }
            if (!found)
            {
                return NearestCorridorPosition(pos);
            }
            return best;
        }

        private static bool NavPathComplete(Vector3 a, Vector3 b)
        {
            try
            {
                NavMeshPath path = new NavMeshPath();
                return NavMesh.CalculatePath(a, b, NavMesh.AllAreas, path)
                    && path.status == NavMeshPathStatus.PathComplete;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Случайная коридорная точка, до которой от Null реально есть путь.
        // Без этого Null мог встать в изолированном участке NavMesh навсегда.
        private static Vector3 RandomReachableCorridorPosition()
        {
            Vector3 from = nullObject != null ? nullObject.transform.position : Vector3.zero;
            if (corridorCells.Count == 0)
            {
                BuildCorridorCells();
            }
            Vector3 best = Vector3.zero;
            float bestDist = -1f;
            for (int attempt = 0; attempt < 40 && corridorCells.Count > 0; attempt++)
            {
                Cell c = corridorCells[UnityEngine.Random.Range(0, corridorCells.Count)];
                if (c == null || !IsCorridorCell(c))
                {
                    continue;
                }
                Vector3 navCenter;
                if (!TryNavPoint(c.CenterWorldPosition, out navCenter))
                {
                    continue;
                }
                if (!IsCorridorCell(CellAt(navCenter)) || !NavPathComplete(from, navCenter))
                {
                    continue;
                }
                float dx = navCenter.x - from.x;
                float dz = navCenter.z - from.z;
                float dist = Mathf.Sqrt(dx * dx + dz * dz);
                if (dist > bestDist)
                {
                    bestDist = dist;
                    best = navCenter;
                }
                if (dist > 50f)
                {
                    break;
                }
            }
            if (best != Vector3.zero)
            {
                return best;
            }
            return RandomCorridorPosition();
        }

        private static Vector3 RandomCorridorPosition()
        {
            if (corridorCells.Count == 0)
            {
                BuildCorridorCells();
            }
            if (corridorCells.Count > 0)
            {
                // Выбираем дальнюю коридорную точку, чтобы Null объезжал всю школу,
                // а не топтался на одном месте.
                Vector3 from = nullObject != null ? nullObject.transform.position : Vector3.zero;
                Cell best = null;
                float bestScore = -1f;
                int tries = Mathf.Min(60, corridorCells.Count);
                for (int i = 0; i < tries; i++)
                {
                    Cell c = corridorCells[UnityEngine.Random.Range(0, corridorCells.Count)];
                    if (c == null || !IsCorridorCell(c))
                    {
                        continue;
                    }
                    Vector3 center = c.CenterWorldPosition;
                    float dx = center.x - from.x;
                    float dz = center.z - from.z;
                    float dist = Mathf.Sqrt(dx * dx + dz * dz);
                    // Предпочитаем далеко, но с небольшой случайностью.
                    float score = dist + UnityEngine.Random.Range(0f, 25f);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = c;
                    }
                }
                if (best != null)
                {
                    Vector3 center = best.CenterWorldPosition;
                    Vector3 navCenter;
                    if (TryNavPoint(center, out navCenter))
                    {
                        return navCenter;
                    }
                    center.y = GetPlayerFeetY();
                    return center;
                }
            }
            return player == null ? Vector3.zero : CorridorTargetPoint(player.transform.position);
        }

        private static Cell NearestCorridorCell(Vector3 pos)
        {
            if (corridorCells.Count == 0)
            {
                BuildCorridorCells();
            }
            Cell best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < corridorCells.Count; i++)
            {
                Cell c = corridorCells[i];
                if (c == null || !IsCorridorCell(c))
                {
                    continue;
                }
                Vector3 center = c.CenterWorldPosition;
                float dx = center.x - pos.x;
                float dz = center.z - pos.z;
                float d = dx * dx + dz * dz;
                if (d < bestDist)
                {
                    bestDist = d;
                    best = c;
                }
            }
            return best;
        }

        private static Cell CurrentCorridorCell()
        {
            if (nullObject == null)
            {
                return null;
            }
            Vector3 pos = nullObject.transform.position;
            Cell c = CellAt(pos);
            if (IsCorridorCell(c))
            {
                return c;
            }
            return NearestCorridorCell(pos);
        }

        private static bool CorridorRouteExists(Cell start, Cell target)
        {
            if (ec == null || start == null || target == null || !IsCorridorCell(start) || !IsCorridorCell(target))
            {
                return false;
            }
            try
            {
                List<Cell> path;
                bool success;
                ec.FindPath(start, target, PathType.Nav, out path, out success);
                if (!success || path == null || path.Count == 0)
                {
                    return false;
                }
                for (int i = 0; i < path.Count; i++)
                {
                    if (!IsCorridorCell(path[i]))
                    {
                        return false;
                    }
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void ClearNullRoute()
        {
            nullRoute.Clear();
            nullRouteIndex = 0;
            nullRouteTarget = null;
        }

        private static bool TryBuildCorridorRoute(Cell targetCell)
        {
            ClearNullRoute();
            if (ec == null || targetCell == null || !IsCorridorCell(targetCell))
            {
                return false;
            }
            Cell start = CurrentCorridorCell();
            if (start == null)
            {
                return false;
            }
            try
            {
                List<Cell> path;
                bool success;
                ec.FindPath(start, targetCell, PathType.Nav, out path, out success);
                if (!success || path == null || path.Count == 0)
                {
                    return false;
                }
                for (int i = 0; i < path.Count; i++)
                {
                    if (!IsCorridorCell(path[i]))
                    {
                        return false;
                    }
                }
                nullRoute.AddRange(path);
                nullRouteTarget = targetCell;
                nullRouteIndex = 0;
                return true;
            }
            catch (Exception)
            {
                ClearNullRoute();
                return false;
            }
        }

        private static bool GetRouteWaypoint(out Vector3 waypoint)
        {
            waypoint = Vector3.zero;
            if (nullObject == null || nullRoute.Count == 0)
            {
                return false;
            }
            Vector3 pos = nullObject.transform.position;
            while (nullRouteIndex < nullRoute.Count - 1)
            {
                Cell c = nullRoute[nullRouteIndex];
                Vector3 center = c.CenterWorldPosition;
                float dx = center.x - pos.x;
                float dz = center.z - pos.z;
                if (dx * dx + dz * dz <= 9f)
                {
                    nullRouteIndex++;
                }
                else
                {
                    break;
                }
            }
            if (nullRouteIndex >= nullRoute.Count)
            {
                nullRouteIndex = nullRoute.Count - 1;
            }
            Cell cur = nullRoute[nullRouteIndex];
            OpenDoorsInCell(cur);
            if (nullRouteIndex + 1 < nullRoute.Count)
            {
                OpenDoorsInCell(nullRoute[nullRouteIndex + 1]);
            }
            Vector3 navCenter;
            if (TryNavPoint(cur.CenterWorldPosition, out navCenter))
            {
                waypoint = navCenter;
            }
            else
            {
                waypoint = cur.CenterWorldPosition;
                waypoint.y = GetPlayerFeetY();
            }
            return true;
        }

        private static bool RouteToCell(Cell targetCell, out Vector3 waypoint)
        {
            waypoint = Vector3.zero;
            if (targetCell == null || !IsCorridorCell(targetCell))
            {
                return false;
            }
            if (nullRouteTarget != targetCell || nullRoute.Count == 0)
            {
                if (!TryBuildCorridorRoute(targetCell))
                {
                    return false;
                }
            }
            return GetRouteWaypoint(out waypoint);
        }

        private static bool RouteToPosition(Vector3 desiredPos, out Vector3 waypoint)
        {
            waypoint = Vector3.zero;
            Vector3 at = new Vector3(desiredPos.x, GetPlayerFeetY(), desiredPos.z);
            Cell dc = CellAt(at);
            if (!IsCorridorCell(dc))
            {
                dc = NearestCorridorCell(desiredPos);
            }
            if (dc == null)
            {
                return false;
            }
            return RouteToCell(dc, out waypoint);
        }

        private static bool RandomRouteTargetCell(out Cell bestCell)
        {
            bestCell = null;
            if (corridorCells.Count == 0)
            {
                BuildCorridorCells();
            }
            Cell start = CurrentCorridorCell();
            if (start == null || corridorCells.Count == 0)
            {
                return false;
            }
            Vector3 from = nullObject != null ? nullObject.transform.position : Vector3.zero;
            float bestDist = -1f;
            for (int attempt = 0; attempt < 24; attempt++)
            {
                Cell c = corridorCells[UnityEngine.Random.Range(0, corridorCells.Count)];
                if (c == null || !IsCorridorCell(c) || c == start)
                {
                    continue;
                }
                if (!CorridorRouteExists(start, c))
                {
                    continue;
                }
                Vector3 center = c.CenterWorldPosition;
                float dx = center.x - from.x;
                float dz = center.z - from.z;
                float dist = Mathf.Sqrt(dx * dx + dz * dz);
                if (dist > bestDist)
                {
                    bestDist = dist;
                    bestCell = c;
                }
                if (dist > 120f)
                {
                    break;
                }
            }
            return bestCell != null;
        }

        private static Vector3 PickPatrolTarget()
        {
            Cell c;
            if (RandomRouteTargetCell(out c))
            {
                ClearNullRoute();
                nullRouteTarget = c;
                Vector3 navCenter;
                if (TryNavPoint(c.CenterWorldPosition, out navCenter))
                {
                    return navCenter;
                }
                Vector3 center = c.CenterWorldPosition;
                center.y = GetPlayerFeetY();
                return center;
            }
            return RandomReachableCorridorPosition();
        }

        private static Cell DoorTileOf(Door d, bool aTile)
        {
            if (d == null)
            {
                return null;
            }
            if (!doorPropsSearched)
            {
                doorPropsSearched = true;
                BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
                doorATileProp = Compat.ResolveProperty(typeof(Door), "aTile", flags);
                doorBTileProp = Compat.ResolveProperty(typeof(Door), "bTile", flags);
            }
            try
            {
                PropertyInfo p = aTile ? doorATileProp : doorBTileProp;
                return p == null ? null : p.GetValue(d, null) as Cell;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static bool DoorIsCorridorDoor(Door d)
        {
            if (d == null || d.transform == null)
            {
                return false;
            }
            Cell a = DoorTileOf(d, true);
            Cell b = DoorTileOf(d, false);
            if (a != null && b != null)
            {
                return IsCorridorCell(a) && IsCorridorCell(b);
            }
            Vector3 dp = d.transform.position;
            Vector3 right = d.transform.right;
            Vector3 fwd = d.transform.forward;
            right.y = 0f;
            fwd.y = 0f;
            if (right.sqrMagnitude < 0.01f || fwd.sqrMagnitude < 0.01f)
            {
                return false;
            }
            right.Normalize();
            fwd.Normalize();
            return (DoorSideIsCorridor(dp, right) && DoorSideIsCorridor(dp, -right))
                || (DoorSideIsCorridor(dp, fwd) && DoorSideIsCorridor(dp, -fwd));
        }

        private static void OpenCorridorDoor(Door d)
        {
            if (d == null || !DoorIsCorridorDoor(d))
            {
                return;
            }
            try
            {
                d.Unlock();
                d.Open(true, false);
            }
            catch (Exception)
            {
            }
        }

        private static void OpenDoorsInCell(Cell c)
        {
            if (c == null || c.doors == null)
            {
                return;
            }
            for (int i = 0; i < c.doors.Count; i++)
            {
                OpenCorridorDoor(c.doors[i]);
            }
        }

        private static bool PlayerInCorridor()
        {
            try
            {
                if (ec == null || player == null)
                {
                    return false;
                }
                return IsCorridorCell(CellAt(new Vector3(player.transform.position.x, GetPlayerFeetY(), player.transform.position.z)));
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void WarpNullTo(Vector3 pos)
        {
            if (nullAgent != null)
            {
                try
                {
                    nullAgent.Warp(pos);
                    return;
                }
                catch (Exception)
                {
                }
            }
            if (nullObject != null)
            {
                nullObject.transform.position = pos;
            }
        }

        // Жёсткий запрет: Null не покидает коридор ни при каких условиях.
        // Если его занесло в кабинет/на улицу (открытая дверь, BSODA, срез
        // навигации), возвращаем на последнюю валидную позицию в коридоре.
        private static void EnforceCorridor()
        {
            if (nullObject == null || ec == null)
            {
                return;
            }
            Vector3 pos = nullObject.transform.position;
            if (IsCorridorCell(CellAt(pos)))
            {
                lastCorridorPos = pos;
                hasLastCorridorPos = true;
                return;
            }
            Vector3 back = Vector3.zero;
            bool haveBack = false;
            if (hasLastCorridorPos && IsCorridorCell(CellAt(lastCorridorPos)))
            {
                back = lastCorridorPos;
                haveBack = true;
            }
            if (!haveBack)
            {
                back = NearestValidCorridorPosition(pos);
                haveBack = back != Vector3.zero;
            }
            if (!haveBack)
            {
                return;
            }
            enforceWarpCount++;
            diagEnforcePos = pos;
            try
            {
                Cell dc = ec.CellFromPosition(pos);
                diagEnforceCat = dc == null ? "nullcell" : (dc.room == null ? "noroom" : dc.room.category.ToString());
            }
            catch (Exception)
            {
                diagEnforceCat = "err";
            }
            WarpNullTo(back);
            nullLastCheckPos = back;
            nullStuckTimer = 0f;
        }

        private static Type FindBsodaType()
        {
            if (bsodaTypeSearched)
            {
                return bsodaType;
            }
            bsodaTypeSearched = true;
            try
            {
                string[] names = new string[] { "Bsoda", "BSODA", "SodaSpray", "BsodaSpray", "Spray" };
                Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
                for (int i = 0; i < assemblies.Length && bsodaType == null; i++)
                {
                    for (int n = 0; n < names.Length; n++)
                    {
                        Type t = assemblies[i].GetType(names[n]);
                        if (t != null)
                        {
                            bsodaType = t;
                            break;
                        }
                    }
                }
            }
            catch (Exception)
            {
            }
            return bsodaType;
        }

        // BSODA действует на Null как на обычных NPC: струя отталкивает его
        // назад и замедляет. Отталкивание тоже упирается в коридор.
        private static void UpdateBsoda(float dt)
        {
            if (bsodaSlowTimer > 0f)
            {
                bsodaSlowTimer -= dt;
            }
            if (bsodaPushCooldown > 0f)
            {
                bsodaPushCooldown -= dt;
            }
            if (bsodaNotifyCooldown > 0f)
            {
                bsodaNotifyCooldown -= dt;
            }

            if (bsodaPushVel.sqrMagnitude > 0.01f && nullObject != null)
            {
                Vector3 pos = nullObject.transform.position + bsodaPushVel * dt;
                pos.y = GetPlayerFeetY();
                WarpNullTo(pos);
                EnforceCorridor();
                bsodaPushVel = Vector3.Lerp(bsodaPushVel, Vector3.zero, Mathf.Clamp01(dt * 3.5f));
                if (bsodaPushVel.sqrMagnitude < 0.04f)
                {
                    bsodaPushVel = Vector3.zero;
                }
            }

            bsodaScanTimer -= dt;
            if (bsodaScanTimer > 0f || bsodaPushCooldown > 0f)
            {
                return;
            }
            bsodaScanTimer = 0.15f;

            if (nullObject == null)
            {
                return;
            }

            // Кандидаты в струю BSODA: сначала по типу компонента, если такого
            // класса в игре нет — по имени движущегося объекта (префаб струи).
            List<Transform> candidates = new List<Transform>();
            Type sodaType = FindBsodaType();
            if (sodaType != null)
            {
                UnityEngine.Object[] sodas = UnityEngine.Object.FindObjectsOfType(sodaType);
                if (sodas != null)
                {
                    for (int i = 0; i < sodas.Length; i++)
                    {
                        Component soda = sodas[i] as Component;
                        if (soda != null && soda.transform != null)
                        {
                            candidates.Add(soda.transform);
                        }
                    }
                }
            }
            else
            {
                Transform[] all = UnityEngine.Object.FindObjectsOfType<Transform>();
                HashSet<int> seen = new HashSet<int>();
                for (int i = 0; i < all.Length; i++)
                {
                    Transform t = all[i];
                    if (t == null || t.gameObject == null || !t.gameObject.activeInHierarchy)
                    {
                        continue;
                    }
                    string objName = t.gameObject.name;
                    if (objName == null ||
                        objName.IndexOf("soda", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        continue;
                    }
                    int id = t.gameObject.GetInstanceID();
                    seen.Add(id);
                    Vector3 posNow = t.position;
                    Vector3 prev;
                    if (!sodaLastPos.TryGetValue(id, out prev))
                    {
                        sodaLastPos[id] = posNow;
                        continue;
                    }
                    sodaLastPos[id] = posNow;
                    // Статичные объекты с soda в имени (автоматы и т.п.) отсекаем:
                    // струя всегда движется.
                    if ((posNow - prev).sqrMagnitude > 0.09f)
                    {
                        candidates.Add(t);
                    }
                }
                List<int> stale = new List<int>();
                foreach (KeyValuePair<int, Vector3> kv in sodaLastPos)
                {
                    if (!seen.Contains(kv.Key))
                    {
                        stale.Add(kv.Key);
                    }
                }
                for (int i = 0; i < stale.Count; i++)
                {
                    sodaLastPos.Remove(stale[i]);
                }
            }
            if (candidates.Count == 0)
            {
                return;
            }

            Vector3 np = nullObject.transform.position;
            for (int i = 0; i < candidates.Count; i++)
            {
                Transform st = candidates[i];
                if (st == null || !st.gameObject.activeInHierarchy)
                {
                    continue;
                }
                Vector3 sp = st.position;
                float dx = np.x - sp.x;
                float dz = np.z - sp.z;
                float distSqr = dx * dx + dz * dz;
                if (distSqr > 4.84f)
                {
                    continue;
                }
                // Стена/дверь между струёй и Null — эффекта нет.
                RaycastHit hit;
                Vector3 from = sp + Vector3.up * 1.5f;
                Vector3 to = np + Vector3.up * 1.5f;
                if (Physics.Linecast(from, to, out hit))
                {
                    if (hit.transform != st && !hit.transform.IsChildOf(st))
                    {
                        continue;
                    }
                }
                Vector3 dir = st.forward;
                dir.y = 0f;
                if (dir.sqrMagnitude < 0.01f)
                {
                    dir = np - sp;
                    dir.y = 0f;
                }
                if (dir.sqrMagnitude < 0.0001f)
                {
                    continue;
                }
                dir.Normalize();
                Vector3 toNull = new Vector3(dx, 0f, dz);
                float len = toNull.magnitude;
                if (len > 0.8f)
                {
                    toNull /= len;
                    // Струя должна лететь в сторону Null, а не мимо.
                    if (Vector3.Dot(dir, toNull) < 0.15f)
                    {
                        continue;
                    }
                }
                bsodaPushVel = dir * 13f;
                bsodaSlowTimer = 1.6f;
                bsodaPushCooldown = 0.9f;
                if (bsodaNotifyCooldown <= 0f)
                {
                    bsodaNotifyCooldown = 3f;
                    CheatUI.Notify("BSODA оттолкнула Null!", CheatUI.Warning);
                }
                break;
            }
        }

        private static void SpawnNull()
        {
            DestroyNull();
            if (ec == null || player == null)
            {
                return;
            }

            nullObject = new GameObject("OpenCodeCheats_Null");
            nullObject.hideFlags = HideFlags.HideAndDontSave;

            // Null как нормальный спрайт из встроенной картинки.
            // Каждый кадр поворачиваем его к камере (биллборд).
            GameObject spriteGo = new GameObject("NullSprite");
            spriteGo.hideFlags = HideFlags.HideAndDontSave;
            spriteGo.transform.SetParent(nullObject.transform, false);
            spriteGo.transform.localPosition = Vector3.zero;
            // Побольше: спрайт ~7.5 юнитов в высоту.
            spriteGo.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
            nullBody = spriteGo.AddComponent<SpriteRenderer>();
            nullBody.sprite = GetNullSprite();
            nullBody.sortingOrder = 100;
            nullBody.color = new Color(1f, 0.15f, 0.15f, 1f); // кроваво-красный Null

            // Свет вокруг Null, чтобы его было видно в радиусе ~10 метров.
            GameObject lightGo = new GameObject("NullLight");
            lightGo.hideFlags = HideFlags.HideAndDontSave;
            lightGo.transform.SetParent(nullObject.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 3.5f, 0f);
            Light lamp = lightGo.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 12f;
            lamp.intensity = 3.2f;
            lamp.color = new Color(1f, 0.85f, 0.6f);
            lamp.shadows = LightShadows.None;

            // Навигация по школе (как у NPC): не проходит сквозь стены.
            nullAgent = nullObject.AddComponent<NavMeshAgent>();
            nullAgent.radius = 0.5f;
            nullAgent.height = 2f;
            nullAgent.baseOffset = 0f;
            nullAgent.speed = NullBaseSpeed;
            nullAgent.acceleration = 30f;
            nullAgent.angularSpeed = 720f;
            nullAgent.stoppingDistance = 0.4f;
            nullAgent.autoBraking = false;
            nullAgent.areaMask = NavMesh.AllAreas;
            nullAgent.updatePosition = true;
            nullAgent.updateRotation = true;
            nullAgent.avoidancePriority = 1;

            Vector3 spawn = FindSpawnPosition();
            BuildCorridorCells();
            nullObject.transform.position = spawn;
            try
            {
                nullAgent.Warp(spawn);
            }
            catch (Exception)
            {
            }
            diagSpawnIntended = spawn;
            diagSpawnActual = nullObject.transform.position;
            diagSpawnCat = "?";
            try
            {
                Cell sc = ec.CellFromPosition(diagSpawnActual);
                diagSpawnCat = sc == null || sc.room == null ? "null" : sc.room.category.ToString();
            }
            catch (Exception)
            {
            }

            catchCooldown = 1.5f;
            chaseTime = 0f;
            nullBob = 0f;
            heardTimer = 0f;
            hasLastPlayerPos = false;
            lastFoundNotebooks = manager == null ? 0 : manager.FoundNotebooks;
            lastHeardPos = spawn;
            nullSearchPos = spawn;
            nullSearchTimer = 0f;
            nullChaseTimer = 0f;
            nullHasSearchPos = false;
            nullStuckTimer = 0f;
            nullLastCheckPos = spawn;
            nullStillTimer = 0f;
            nullStillLastPos = spawn;
            nullPatrolTimer = 0f;
            hasLastNavDest = false;
            ClearNullRoute();
            lastCorridorPos = spawn;
            hasLastCorridorPos = true;
            bsodaSlowTimer = 0f;
            bsodaPushCooldown = 0f;
            bsodaNotifyCooldown = 0f;
            bsodaScanTimer = 0f;
            bsodaPushVel = Vector3.zero;
        }

        private static GameObject MakePart(Transform parent, PrimitiveType type, Vector3 localPos,
            Vector3 localScale, Color color, Quaternion rotation)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = "NullPart";
            go.hideFlags = HideFlags.HideAndDontSave;
            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                UnityEngine.Object.Destroy(col);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.transform.localRotation = rotation;
            Renderer r = go.GetComponent<Renderer>();
            if (r != null)
            {
                try
                {
                    // Пытаемся сделать материал самосветящимся, чтобы Null было видно в темноте.
                    Shader unlit = Shader.Find("Unlit/Color");
                    if (unlit != null)
                    {
                        Material m = new Material(unlit);
                        m.color = color;
                        r.material = m;
                    }
                    else
                    {
                        r.material.color = color;
                    }
                }
                catch (Exception)
                {
                }
            }
            return go;
        }

        private static Vector3 FindSpawnPosition()
        {
            Vector3 p = player.transform.position;
            float feetY = GetPlayerFeetY();
            BuildCorridorCells();

            // Сначала пробуем место за спиной игрока, но только коридор.
            Vector3 behind = p - player.transform.forward * 14f;
            Cell cell = null;
            try
            {
                cell = ec.CellFromPosition(behind);
            }
            catch (Exception)
            {
            }
            if (IsCorridorCell(cell))
            {
                Vector3 center = cell.CenterWorldPosition;
                Vector3 navCenter;
                if (TryNavPoint(center, out navCenter))
                {
                    // Спавним только оттуда, откуда есть путь к игроку, и где
                    // фактическая клетка точки тоже коридор.
                    if (IsCorridorCell(CellAt(navCenter)) && NavPathComplete(navCenter, p))
                    {
                        diagSpawnSrc = "behind";
                        return navCenter;
                    }
                }
            }

            // Иначе случайная коридорная клетка подальше от игрока.
            for (int attempt = 0; attempt < 40 && corridorCells.Count > 0; attempt++)
            {
                Cell cand = corridorCells[UnityEngine.Random.Range(0, corridorCells.Count)];
                if (cand == null || !IsCorridorCell(cand))
                {
                    continue;
                }
                Vector3 center = cand.CenterWorldPosition;
                float dx = center.x - p.x;
                float dz = center.z - p.z;
                if (dx * dx + dz * dz >= 100f)
                {
                    Vector3 navCenter;
                    if (TryNavPoint(center, out navCenter))
                    {
                        if (IsCorridorCell(CellAt(navCenter)) && NavPathComplete(navCenter, p))
                        {
                            diagSpawnSrc = "random";
                            return navCenter;
                        }
                    }
                }
            }

            // Запасной вариант: ближайший валидный коридор к точке за спиной игрока.
            diagSpawnSrc = "fallback";
            Vector3 fallback = NearestValidCorridorPosition(behind);
            return fallback;
        }

        // Null должен стоять на полу. player.transform.position - это центр капсулы,
        // поэтому берём нижнюю точку коллайдера, а не центр.
        private static float GetPlayerFeetY()
        {
            try
            {
                if (player != null)
                {
                    Collider col = player.GetComponentInChildren<Collider>();
                    if (col != null)
                    {
                        return col.bounds.min.y;
                    }
                }
            }
            catch (Exception)
            {
            }
            return player == null ? 0f : player.transform.position.y;
        }

        // Спрайт Null всегда развёрнут к камере, как обычный персонаж-биллборд.
        private static void UpdateNullVisual()
        {
            if (nullBody == null)
            {
                return;
            }
            try
            {
                Camera cam = GetCamera();
                if (cam != null)
                {
                    nullBody.transform.rotation = cam.transform.rotation;
                }
            }
            catch (Exception)
            {
            }
        }

        // Достижима ли точка от игрока по NavMesh (не за школой и не на
        // изолированном участке карты).
        private static bool IsPositionReachable(Vector3 pos)
        {
            try
            {
                if (player == null)
                {
                    return true;
                }
                NavMeshHit hit;
                if (!NavMesh.SamplePosition(pos, out hit, 8f, NavMesh.AllAreas))
                {
                    return false;
                }
                NavMeshPath path = new NavMeshPath();
                if (!NavMesh.CalculatePath(player.transform.position, hit.position,
                    NavMesh.AllAreas, path))
                {
                    return false;
                }
                return path.status == NavMeshPathStatus.PathComplete;
            }
            catch (Exception)
            {
                return true;
            }
        }

        // Клетка подходит для Null/тетрадей: внутри школы,
        // не быть off-limits/hideFromMap/excludeFromOpen и не быть комнатой Null/Buffer.
        private static bool IsGoodEventCell(Cell cell)
        {
            try
            {
                if (cell == null || cell.room == null)
                {
                    return false;
                }
                if (cell.offLimits || cell.hideFromMap || cell.excludeFromOpen)
                {
                    return false;
                }
                if (cell.room.category == RoomCategory.Null ||
                    cell.room.category == RoomCategory.Buffer)
                {
                    return false;
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Видит ли Null игрока: стены и объекты блокируют обзор.
        private static bool CanSeePlayer()
        {
            try
            {
                if (nullObject == null || player == null)
                {
                    return false;
                }
                Vector3 from = nullObject.transform.position + Vector3.up * 3f;
                Vector3 to = player.transform.position;
                RaycastHit hit;
                if (Physics.Linecast(from, to, out hit))
                {
                    return hit.transform != null &&
                        (hit.transform == player.transform || hit.transform.IsChildOf(player.transform));
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Проверяет, есть ли дверь на пути от Null к цели.
        // Возвращает true, если впереди дверь, к которой можно получить доступ.
        private static bool IsDoorInPath(Vector3 from, Vector3 to, out Vector3 doorPosition)
        {
            doorPosition = Vector3.zero;
            try
            {
                // Проверяем несколько точек на пути
                float distance = Vector3.Distance(from, to);
                int steps = Mathf.Max(1, Mathf.FloorToInt(distance / 3f));
                for (int i = 1; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    Vector3 point = Vector3.Lerp(from, to, t);
                    // Строим луч немного выше пола, чтобы ловить докупания
                    RaycastHit hit;
                    if (Physics.SphereCast(point + Vector3.up * 1f, 0.8f, (to - from).normalized, out hit, Vector3.Distance(point, to)))
                    {
                        // ЕслиHits - не игрок и не Null himself, возможно это дверь или стена
                        if (hit.transform != null && hit.transform != nullObject.transform)
                        {
                            // Проверяем, является ли объект дверью (имя содержит Door)
                            if (hit.transform.name.Contains("Door") || hit.transform.name.Contains("door"))
                            {
                                doorPosition = hit.point;
                                return true;
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
            }
            return false;
        }

        // Null открывает двери на своём пути (как Baldi), чтобы не застревать.
        private static void OpenDoorsNearNull(float dt)
        {
            nullDoorTimer += dt;
            if (nullDoorTimer < 0.5f)
            {
                return;
            }
            nullDoorTimer = 0f;
            try
            {
                if (ec == null || nullObject == null || ec.standardDoors == null)
                {
                    return;
                }
                Vector3 p = nullObject.transform.position;
                int count = ec.standardDoors.Count;
                for (int i = 0; i < count; i++)
                {
                    Door d = ec.standardDoors[i];
                    if (d == null)
                    {
                        continue;
                    }
                    Vector3 dp = d.transform.position;
                    float dx = dp.x - p.x;
                    float dz = dp.z - p.z;
                    if (dx * dx + dz * dz <= 30f)
                    {
                        try
                        {
                            d.Unlock();
                            d.Open(true, false);
                        }
                        catch (Exception)
                        {
                        }
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        // Открывает только двери между сегментами коридора: с обеих сторон
        // двери должен быть коридор. Двери в кабинеты и на улицу не трогает.
        // Двери собираем не только из standardDoors (он может быть пуст),
        // а из клеток коридоров, комнат и сцены.
        private static void OpenCorridorDoorsNearNull(float dt)
        {
            nullDoorTimer += dt;
            doorScanTimer -= dt;
            if (nullDoorTimer < 0.3f)
            {
                return;
            }
            nullDoorTimer = 0f;
            try
            {
                if (ec == null || nullObject == null)
                {
                    return;
                }
                if (doorScanTimer <= 0f)
                {
                    doorScanTimer = 2f;
                    scannedDoors.Clear();
                    try
                    {
                        Door[] allDoors = Resources.FindObjectsOfTypeAll<Door>();
                        for (int i = 0; i < allDoors.Length; i++)
                        {
                            Door ad = allDoors[i];
                            if (ad != null && ad.transform != null && ad.gameObject != null && ad.gameObject.scene.IsValid())
                            {
                                scannedDoors.Add(ad);
                            }
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
                Vector3 p = nullObject.transform.position;
                HashSet<Door> seen = new HashSet<Door>();
                if (ec.standardDoors != null)
                {
                    for (int i = 0; i < ec.standardDoors.Count; i++)
                    {
                        Door d = ec.standardDoors[i];
                        if (d != null && seen.Add(d)) TryOpenCorridorDoorNear(d, p);
                    }
                }
                for (int i = 0; i < scannedDoors.Count; i++)
                {
                    Door d = scannedDoors[i];
                    if (d != null && seen.Add(d)) TryOpenCorridorDoorNear(d, p);
                }
                for (int i = 0; i < corridorCells.Count; i++)
                {
                    Cell c = corridorCells[i];
                    if (c == null || c.doors == null) continue;
                    for (int j = 0; j < c.doors.Count; j++)
                    {
                        Door d = c.doors[j];
                        if (d != null && seen.Add(d)) TryOpenCorridorDoorNear(d, p);
                    }
                }
                if (ec.rooms != null)
                {
                    for (int i = 0; i < ec.rooms.Count; i++)
                    {
                        RoomController room = ec.rooms[i];
                        if (room == null || room.doors == null) continue;
                        for (int j = 0; j < room.doors.Count; j++)
                        {
                            Door d = room.doors[j];
                            if (d != null && seen.Add(d)) TryOpenCorridorDoorNear(d, p);
                        }
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private static void TryOpenCorridorDoorNear(Door d, Vector3 p)
        {
            if (d == null || d.transform == null)
            {
                return;
            }
            Vector3 dp = d.transform.position;
            float dx = dp.x - p.x;
            float dz = dp.z - p.z;
            if (dx * dx + dz * dz > 144f)
            {
                return;
            }
            OpenCorridorDoor(d);
        }

        private static bool DoorSideIsCorridor(Vector3 doorPos, Vector3 dir)
        {
            Vector3 point = doorPos + dir * 3.2f;
            point.y = GetPlayerFeetY();
            return IsCorridorCell(CellAt(point));
        }

        private static void UpdateNull(float dt)
        {
            if (nullObject == null || player == null)
            {
                return;
            }

            UpdateNullVisual();

            if (corridorCells.Count == 0)
            {
                BuildCorridorCells();
            }

            // Null не выходит за коридор: кабинеты и улица для него закрыты,
            // даже если игрок оставил дверь открытой. Двери внутри коридора
            // (с обеих сторон коридор) открывает, иначе не пройти между сегментами.
            OpenCorridorDoorsNearNull(dt);

            if (nullStunTime > 0f)
            {
                nullStunTime -= dt;
                if (nullStunTime <= 0f)
                {
                    nullObject.SetActive(true);
                    nullHp = NullMaxHp;
                    RelocateNull();
                }
                return;
            }

            if (inBattle)
            {
                UpdateBattle(dt);
                return;
            }

            // BSODA толкает и замедляет Null, как обычных NPC.
            UpdateBsoda(dt);

            if (catchCooldown > 0f)
            {
                catchCooldown -= dt;
            }

            Vector3 playerPos = player.transform.position;

            // Слух: Null бежит туда, где шумно (бег игрока, сбор тетрадей и т.п.).
            float moveSpeed = 0f;
            if (hasLastPlayerPos && dt > 0f)
            {
                moveSpeed = (playerPos - lastPlayerPos).magnitude / dt;
            }
            lastPlayerPos = playerPos;
            hasLastPlayerPos = true;

            bool noisy = moveSpeed > 3f;
            if (manager != null)
            {
                if (manager.FoundNotebooks != lastFoundNotebooks)
                {
                    noisy = true;
                    lastFoundNotebooks = manager.FoundNotebooks;
                }
            }
            if (noisy)
            {
                heardTimer = 3f;
                lastHeardPos = playerPos;
            }
            else if (heardTimer > 0f)
            {
                heardTimer -= dt;
            }

            // Видит игрока только вблизи и без стены между ними.
            bool sees = false;
            float distToPlayer = Vector3.Distance(nullObject.transform.position, playerPos);
            if (distToPlayer <= 25f && CanSeePlayer())
            {
                sees = true;
            }
            if (sees || heardTimer > 0f)
            {
                nullChaseTimer = 4f;
            }
            else if (nullChaseTimer > 0f)
            {
                nullChaseTimer -= dt;
            }

            bool chasing = nullChaseTimer > 0f;

            // Сторожевой таймер: Null не стоит на месте ни в погоне, ни в патруле.
            // Частый случай зависания: игрок спрятался в кабинете, Null дошёл до
            // ближайшей коридорной точки у двери и встал, потому что дальше идти
            // нельзя. В этом случае уводим его в патруль по коридорам.
            Vector3 curPos = nullObject.transform.position;
            if ((curPos - nullStillLastPos).sqrMagnitude < 0.0009f)
            {
                nullStillTimer += dt;
            }
            else
            {
                nullStillTimer = 0f;
                nullStillLastPos = curPos;
            }
            if (nullPatrolTimer > 0f)
            {
                nullPatrolTimer -= dt;
            }
            bool nearPlayerToCatch = distToPlayer <= NullCatchDistance + 1f && PlayerInCorridor();
            bool arrivedNoMove = false;
            bool pathBusy = false;
            try
            {
                pathBusy = nullAgent != null && nullAgent.pathPending;
                arrivedNoMove = nullAgent != null && nullAgent.isOnNavMesh && !nullAgent.pathPending
                    && nullAgent.remainingDistance <= 1.6f && nullAgent.velocity.sqrMagnitude < 0.04f;
            }
            catch (Exception)
            {
            }
            if ((nullStillTimer > 0.45f || arrivedNoMove) && !nearPlayerToCatch && !pathBusy)
            {
                nullPatrolTimer = 2.5f;
                nullStillTimer = 0f;
                nullStillLastPos = curPos;
                nullSearchPos = PickPatrolTarget();
                nullHasSearchPos = true;
                nullSearchTimer = 3f + Rand() * 2f;
                hasLastNavDest = false;
            }

            Vector3 target;
            if (chasing && nullPatrolTimer <= 0f)
            {
                lastNavBranch = "chase";
                Vector3 desiredPos = (sees || heardTimer <= 0f) ? playerPos : lastHeardPos;
                Vector3 routeWp;
                if (RouteToPosition(desiredPos, out routeWp))
                {
                    target = routeWp;
                    if (desiredPos == playerPos && PlayerInCorridor() && nullRouteIndex >= nullRoute.Count - 1)
                    {
                        target = playerPos;
                    }
                }
                else
                {
                    target = CorridorTargetPoint(desiredPos);
                }
            }
            else
            {
                lastNavBranch = "patrol";
                // Поиск: постоянно бегает по коридорам всей школы, без пауз.
                nullSearchTimer -= dt;
                float distToSearch = Vector3.Distance(nullObject.transform.position, nullSearchPos);
                bool needNew = !nullHasSearchPos || nullSearchTimer <= 0f || distToSearch < 8f;
                if (!needNew && nullAgent != null && nullAgent.isOnNavMesh && !nullAgent.pathPending && nullAgent.remainingDistance <= 1.5f)
                {
                    needNew = true;
                }
                if (needNew)
                {
                    // Поиск только по коридорам.
                    nullSearchPos = PickPatrolTarget();
                    nullHasSearchPos = true;
                    nullSearchTimer = 3f + Rand() * 2f;
                }

                // Если Null застрял (закрытая дверь, изолированный участок
                // NavMesh) — берём новую дальнюю коридорную точку, не стоим.
                Vector3 np = nullObject.transform.position;
                float moved = (np - nullLastCheckPos).sqrMagnitude;
                if (moved < 0.01f)
                {
                    nullStuckTimer += dt;
                }
                else
                {
                    nullStuckTimer = 0f;
                    nullLastCheckPos = np;
                }
                if (nullStuckTimer > 0.6f)
                {
                    // Сначала пробуем сдвинуть на соседнюю коридорную точку,
                    // если агент упёрся в угол.
                    Vector3 nudge = PickPatrolTarget();
                    if ((nudge - np).sqrMagnitude < 9f)
                    {
                        nudge = PickPatrolTarget();
                    }
                    nullSearchPos = nudge;
                    nullSearchPos.y = GetPlayerFeetY();
                    nullHasSearchPos = true;
                    nullSearchTimer = 3f + Rand() * 2f;
                    nullStuckTimer = 0f;
                    try
                    {
                        if (nullAgent != null && nullAgent.isOnNavMesh)
                        {
                            nullAgent.SetDestination(nullSearchPos);
                            lastNavDest = nullSearchPos;
                            hasLastNavDest = true;
                        }
                    }
                    catch (Exception)
                    {
                    }
                }

                Vector3 patrolWp;
                if (nullRouteTarget != null && RouteToCell(nullRouteTarget, out patrolWp))
                {
                    target = patrolWp;
                }
                else
                {
                    target = nullHasSearchPos ? nullSearchPos : PickPatrolTarget();
                }
            }

            float speed = Mathf.Min(NullBaseSpeed + chaseTime * 0.12f, NullMaxSpeed);
            if (!chasing)
            {
                // Патруль на полной скорости: Null постоянно бегает по всей школе.
                speed = NullMaxSpeed;
            }
            if (heardTimer > 0f)
            {
                // Услышал шум: резкий рывок к источнику.
                speed = NullMaxSpeed * 1.3f;
            }
            if (bsodaSlowTimer > 0f)
            {
                speed *= 0.35f;
            }

            bool navigated = false;
            if (nullAgent != null && nullAgent.enabled)
            {
                try
                {
                    if (nullAgent.isOnNavMesh)
                    {
                        if (nullAgent.isStopped)
                        {
                            nullAgent.isStopped = false;
                        }
                        nullAgent.speed = speed;
                        lastNavTarget = target;
                        bool navOk = nullAgent.SetDestination(target);
                        lastNavError = navOk ? "ok" : "dest-false";
                        lastNavDest = target;
                        hasLastNavDest = true;
                        navigated = true;
                    }
                    else
                    {
                        Vector3 here = nullObject.transform.position;
                        NavMeshHit hit;
                        if (NavMesh.SamplePosition(here, out hit, 30f, NavMesh.AllAreas))
                        {
                            nullAgent.Warp(hit.position);
                        }
                    }
                }
                catch (Exception ex)
                {
                    lastNavError = ex.GetType().Name + ":" + ex.Message;
                }
            }

            if (!navigated)
            {
                // Запасной вариант, если NavMesh недоступен: прямое движение.
                Vector3 pos = nullObject.transform.position;
                Vector3 flatTarget = new Vector3(target.x, pos.y, target.z);
                pos = Vector3.MoveTowards(pos, flatTarget, speed * dt);
                pos.y = GetPlayerFeetY();
                nullObject.transform.position = pos;
            }

            // Ни шагу за коридор: после движения проверяем клетку Null.
            EnforceCorridor();

            Vector3 current = nullObject.transform.position;
            float dx = current.x - playerPos.x;
            float dz = current.z - playerPos.z;
            if (dx * dx + dz * dz <= NullCatchDistance * NullCatchDistance && PlayerInCorridor())
            {
                Catch();
            }
        }

        private static void Catch()
        {
            if (catchCooldown > 0f || inBattle || nullStunTime > 0f)
            {
                return;
            }
            // Вне коридора Null игрока не трогает: кабинет - безопасное место.
            if (!PlayerInCorridor())
            {
                return;
            }

            catchCooldown = CatchCooldownTime;
            // Без боя: жёсткий скример с Null, он забирает 4 тетради
            // и отправляет игрока к лифту.
            StartScreamer(true);
            CheatUI.Notify("NULL поймал: -4 тетради, телепорт к лифту", CheatUI.Danger);
            TeleportPlayerToElevator();
            StealNotebooks(4);
            RelocateNull();
        }

        // ------------------------------------------------------------ battle

        private static void StartBattle()
        {
            inBattle = true;
            catchFlash = 0f;
            playerHp = PlayerMaxHp;
            nullHp = NullMaxHp;
            nullAttackTimer = 1.2f;
            playerAttackCooldown = 0f;
            playerShield = 0f;
            playerHitFlash = 0f;
            nullHitFlash = 0f;
            battleShake = 0f;
            nullEnraged = false;
            battleLog = "NULL атакует! SPACE / ЛКМ — удар, SHIFT — защита";
            battleLogTimer = 3f;
            try
            {
                if (nullAgent != null)
                {
                    nullAgent.isStopped = true;
                }
            }
            catch (Exception)
            {
            }
            CheatUI.Notify("БОЙ С NULL!", CheatUI.Danger);
        }

        private static void UpdateBattle(float dt)
        {
            if (!inBattle)
            {
                return;
            }

            if (battleLogTimer > 0f)
            {
                battleLogTimer -= dt;
            }
            if (playerShield > 0f)
            {
                playerShield -= dt;
            }
            if (playerAttackCooldown > 0f)
            {
                playerAttackCooldown -= dt;
            }
            if (playerHitFlash > 0f)
            {
                playerHitFlash -= dt;
            }
            if (nullHitFlash > 0f)
            {
                nullHitFlash -= dt;
            }
            if (battleShake > 0f)
            {
                battleShake -= dt;
            }

            if ((Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0)) && playerAttackCooldown <= 0f)
            {
                PlayerAttack();
            }
            if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift))
            {
                playerShield = 1.2f;
                battleLog = "Защита: следующий удар слабее";
                battleLogTimer = 1.2f;
            }

            if (!inBattle)
            {
                return;
            }

            // Во второй половине боя Null впадает в ярость.
            if (!nullEnraged && nullHp <= NullMaxHp * 0.35f)
            {
                nullEnraged = true;
                battleShake = 0.5f;
                battleLog = "NULL В ЯРОСТИ!";
                battleLogTimer = 2f;
                CheatUI.Notify("NULL в ярости!", CheatUI.Danger);
            }

            nullAttackTimer -= dt;
            if (nullAttackTimer <= 0f)
            {
                NullAttack();
                nullAttackTimer = nullEnraged
                    ? 0.55f + Rand() * 0.35f
                    : 0.9f + Rand() * 0.6f;
            }
        }

        private static void PlayerAttack()
        {
            if (playerAttackCooldown > 0f)
            {
                return;
            }
            playerAttackCooldown = 0.5f;
            int dmg = 4 + (int)(Rand() * 5f);
            bool crit = Rand() < 0.12f;
            if (crit)
            {
                dmg = (int)(dmg * 1.8f);
            }
            nullHp -= dmg;
            nullHitFlash = 0.18f;
            battleShake = 0.25f;
            PlaySlap();
            battleLog = crit ? ("КРИТ! " + dmg + " урона") : ("Удар: " + dmg + " урона");
            battleLogTimer = 1.2f;
            if (nullHp <= 0)
            {
                WinBattle();
            }
        }

        private static void NullAttack()
        {
            int dmg = 12 + (int)(Rand() * 8f);
            if (nullEnraged)
            {
                dmg += 4;
            }
            bool blocked = playerShield > 0f;
            if (blocked)
            {
                dmg = Mathf.Max(3, (int)(dmg * 0.25f));
                playerShield = 0f;
            }
            playerHp -= dmg;
            playerHitFlash = 0.3f;
            battleShake = 0.45f;
            PlaySlap();
            battleLog = blocked ? ("NULL бьёт (блок): " + dmg) : ("NULL бьёт: " + dmg + " урона");
            battleLogTimer = 1.2f;
            if (playerHp <= 0)
            {
                LoseBattle();
            }
        }

        private static void WinBattle()
        {
            inBattle = false;
            nullStunTime = 15f;
            playerHp = PlayerMaxHp;
            battleLog = "NULL повержен! Он исчез на 15 секунд";
            battleLogTimer = 2.5f;
            if (nullObject != null)
            {
                nullObject.SetActive(false);
            }
            CheatUI.Notify("NULL повержен!", CheatUI.Success);
        }

        private static void LoseBattle()
        {
            inBattle = false;
            playerHp = PlayerMaxHp;
            nullHp = NullMaxHp;
            // Максимально жёсткий скример именно при поражении.
            StartScreamer(true);
            CheatUI.Notify("NULL победил: телепорт к лифту", CheatUI.Danger);
            TeleportPlayerToElevator();
            // Null забирает 4 тетради.
            StealNotebooks(4);
            RelocateNull();
        }

        private static void RelocateNull()
        {
            if (nullObject == null || player == null || ec == null)
            {
                return;
            }
            Vector3 p = player.transform.position;
            BuildCorridorCells();
            Vector3 away = p - player.transform.forward * 18f;
            Vector3 nullPos = CorridorTargetPoint(away);
            // Если ближайший коридор слишком близко к игроку, берём другую
            // коридорную клетку подальше (но всё равно только коридор).
            float dx0 = nullPos.x - p.x;
            float dz0 = nullPos.z - p.z;
            if (dx0 * dx0 + dz0 * dz0 < 36f && corridorCells.Count > 0)
            {
                for (int attempt = 0; attempt < 30; attempt++)
                {
                    Cell cand = corridorCells[UnityEngine.Random.Range(0, corridorCells.Count)];
                    if (cand == null || !IsCorridorCell(cand))
                    {
                        continue;
                    }
                    Vector3 center = cand.CenterWorldPosition;
                    float dx = center.x - p.x;
                    float dz = center.z - p.z;
                    Vector3 navCenter;
                    if (!TryNavPoint(center, out navCenter))
                    {
                        continue;
                    }
                    if (dx * dx + dz * dz >= 100f && IsCorridorCell(CellAt(navCenter)) && NavPathComplete(navCenter, p))
                    {
                        nullPos = navCenter;
                        break;
                    }
                }
            }
            nullPos.y = GetPlayerFeetY();
            nullObject.transform.position = nullPos;
            lastCorridorPos = nullPos;
            hasLastCorridorPos = true;
            bsodaPushVel = Vector3.zero;
            bsodaSlowTimer = 0f;
            hasLastNavDest = false;
            ClearNullRoute();
            // После переноса Null снова начинает поиск с чистого листа.
            nullSearchPos = nullPos;
            nullHasSearchPos = false;
            nullSearchTimer = 0f;
            nullChaseTimer = 0f;
            nullStuckTimer = 0f;
            nullLastCheckPos = nullPos;
            heardTimer = 0f;
            if (nullAgent != null)
            {
                try
                {
                    nullAgent.Warp(nullPos);
                    nullAgent.isStopped = false;
                }
                catch (Exception)
                {
                }
            }
        }

        private static void TeleportPlayerToElevator()
        {
            try
            {
                if (ec == null || player == null)
                {
                    return;
                }
                List<Elevator> elevators = ec.Elevators;
                if (elevators == null || elevators.Count == 0)
                {
                    return;
                }

                Vector3 pp = player.transform.position;
                Elevator best = null;
                float bestDist = float.MaxValue;
                for (int i = 0; i < elevators.Count; i++)
                {
                    Elevator e = elevators[i];
                    if (e == null)
                    {
                        continue;
                    }
                    float d = (e.transform.position - pp).sqrMagnitude;
                    if (d < bestDist)
                    {
                        bestDist = d;
                        best = e;
                    }
                }
                if (best == null)
                {
                    return;
                }

                Cell cell = ec.CellFromPosition(best.transform.position);
                Vector3 dest = cell != null ? cell.CenterWorldPosition : best.transform.position;
                player.Teleport(dest);
                CheatUI.Notify("NULL: телепорт к лифту", CheatUI.Warning);
            }
            catch (Exception)
            {
            }
        }

        // ------------------------------------------------------------ screamers

        private static void StartScreamer(bool scary = false)
        {
            if (screamers == null)
            {
                screamers = BuildScreamers();
            }
            if (screamers.Length == 0)
            {
                catchFlash = CatchFlashTime;
                return;
            }

            int idx = -1;
            if (scary)
            {
                // Сначала ищем скример с самим Нуллом, потом с лицом.
                for (int i = 0; i < screamers.Length; i++)
                {
                    if (screamers[i].Pattern == PatNullFace)
                    {
                        idx = i;
                        break;
                    }
                }
                if (idx < 0)
                {
                    for (int i = 0; i < screamers.Length; i++)
                    {
                        if (screamers[i].Pattern == PatFace)
                        {
                            idx = i;
                            break;
                        }
                    }
                }
            }
            if (idx < 0)
            {
                idx = UnityEngine.Random.Range(0, screamers.Length);
                if (screamers.Length > 1 && idx == lastScreamerIndex)
                {
                    idx = (idx + 1) % screamers.Length;
                }
            }
            lastScreamerIndex = idx;
            screamerIndex = idx;
            screamerDuration = screamers[idx].Duration;
            catchFlash = screamerDuration;
            // Крик поимки удалён: остаётся только визуальный скример.
        }

        private static void AddScreamer(List<Screamer> list, string name, Color a, Color b,
            int pattern, float duration, float shake, string text)
        {
            Screamer s = new Screamer();
            s.Name = name;
            s.ColorA = a;
            s.ColorB = b;
            s.Pattern = pattern;
            s.Duration = duration;
            s.Shake = shake;
            s.Text = text;
            list.Add(s);
        }

        private static Screamer[] BuildScreamers()
        {
            List<Screamer> l = new List<Screamer>();

            // 1-4: простые вспышки
            AddScreamer(l, "Вспышка", new Color(0.85f, 0f, 0f), new Color(0.3f, 0f, 0f), PatSolid, 0.35f, 0f, null);
            AddScreamer(l, "Кровь", new Color(0.5f, 0f, 0f), new Color(0.12f, 0f, 0f), PatVignette, 0.6f, 0f, null);
            AddScreamer(l, "Помехи", new Color(0.9f, 0.9f, 0.9f), new Color(0f, 0f, 0f), PatNoise, 0.5f, 6f, null);
            AddScreamer(l, "NULL", new Color(0f, 0f, 0f), new Color(0.95f, 0.95f, 0.95f), PatText, 0.9f, 0f, "NULL");

            // 5-8: агрессивные
            AddScreamer(l, "Стробоскоп", new Color(1f, 0f, 0f), new Color(1f, 1f, 1f), PatStrobe, 0.7f, 4f, null);
            AddScreamer(l, "Глитч", new Color(0.05f, 0.2f, 0.05f), new Color(0.2f, 1f, 0.2f), PatGlitch, 0.55f, 10f, "0xNULL");
            AddScreamer(l, "Кровь сверху", new Color(0.4f, 0f, 0f), new Color(0.85f, 0f, 0f), PatDrips, 0.8f, 2f, null);
            AddScreamer(l, "Глаза", new Color(0f, 0f, 0f), new Color(0.95f, 0.95f, 0.9f), PatEyes, 1f, 3f, null);

            // 9-12: специфические
            AddScreamer(l, "404", new Color(0f, 0f, 0f), new Color(0.2f, 1f, 0.3f), PatText, 0.8f, 0f, "404");
            AddScreamer(l, "Скан-линии", new Color(0.7f, 0f, 0f), new Color(1f, 0.1f, 0.1f), PatScanlines, 0.55f, 5f, null);
            AddScreamer(l, "Пульс", new Color(0.6f, 0f, 0f), new Color(0.2f, 0f, 0f), PatPulse, 1.1f, 0f, null);
            AddScreamer(l, "Градиент", new Color(0.45f, 0f, 0.05f), new Color(0f, 0f, 0f), PatGradient, 0.9f, 0f, null);

            // 13-16: жуткие
            AddScreamer(l, "Тишина", new Color(0f, 0f, 0f), new Color(0.9f, 0.05f, 0.05f), PatDot, 1.3f, 0f, null);
            AddScreamer(l, "Мы нашли тебя", new Color(0.05f, 0f, 0f), new Color(0.95f, 0.15f, 0.1f), PatText, 1f, 2f, "МЫ НАШЛИ ТЕБЯ");
            AddScreamer(l, "Ошибка", new Color(0f, 0f, 0f), new Color(0.9f, 0.9f, 0.1f), PatText, 0.85f, 3f, "ОШИБКА 0xNULL");
            AddScreamer(l, "Стена глаз", new Color(0.02f, 0f, 0f), new Color(1f, 1f, 0.95f), PatEyes, 1.2f, 6f, null);

            // 17-20: крайние
            AddScreamer(l, "Белая тьма", new Color(1f, 1f, 1f), new Color(0f, 0f, 0f), PatFlashBlack, 0.6f, 8f, "NULL");
            AddScreamer(l, "Безумие", new Color(0.5f, 0f, 0.5f), new Color(1f, 0.2f, 1f), PatGlitch, 0.9f, 14f, "NULL NULL NULL");
            AddScreamer(l, "Хаос", new Color(0.8f, 0.3f, 0f), new Color(0f, 0.8f, 0.8f), PatStrobe, 1f, 18f, null);
            AddScreamer(l, "Финал", new Color(1f, 0f, 0f), new Color(0f, 0f, 0f), PatFlashBlack, 1.1f, 10f, "Я НАШЁЛ ВАС");
            // Самый жёсткий: огромное лицо, тряска 20.
            AddScreamer(l, "ЛИЦО", new Color(0.02f, 0f, 0f), new Color(0.93f, 0.9f, 0.86f), PatFace, 1.35f, 20f, null);
            // Собственно Null крупным планом.
            AddScreamer(l, "NULL БЛИЗКО", new Color(0.02f, 0f, 0f), new Color(0.9f, 0.1f, 0.1f), PatNullFace, 1.5f, 22f, null);

            return l.ToArray();
        }

        private static void PlaySlap()
        {
            try
            {
                if (slapClip == null)
                {
                    slapClip = BuildSlapClip();
                }
                if (slapClip == null)
                {
                    return;
                }
                GameObject go = new GameObject("OpenCodeCheats_Slap");
                go.hideFlags = HideFlags.HideAndDontSave;
                AudioSource src = go.AddComponent<AudioSource>();
                src.clip = slapClip;
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 0f;
                src.volume = 1f;
                src.pitch = 0.95f + Rand() * 0.2f;
                src.priority = 0;
                src.bypassEffects = true;
                src.bypassListenerEffects = true;
                src.bypassReverbZones = true;
                src.ignoreListenerPause = true;
                src.Play();
                UnityEngine.Object.Destroy(go, slapClip.length + 0.3f);
            }
            catch (Exception)
            {
            }
        }

        private static AudioClip BuildSlapClip()
        {
            try
            {
                const int sr = 22050;
                int len = (int)(sr * 0.16f);
                float[] data = new float[len];
                for (int i = 0; i < len; i++)
                {
                    float p = i / (float)len;
                    float env = Mathf.Pow(1f - p, 5f);
                    float noise = Rand() * 2f - 1f;
                    float thump = Mathf.Sin(2f * Mathf.PI * 110f * i / sr);
                    data[i] = (noise * 0.65f + thump * 0.55f) * env;
                }
                AudioClip clip = AudioClip.Create("OpenCodeCheats_Slap", len, 1, sr, false);
                clip.SetData(data, 0);
                return clip;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Camera GetCamera()
        {
            CoreGameManager core = CheatState.Core;
            if (core == null || player == null)
            {
                return null;
            }
            GameCamera gameCamera = core.GetCamera(player.playerNumber);
            return gameCamera == null ? null : gameCamera.camCom;
        }

        private static void DestroyNull()
        {
            if (nullObject != null)
            {
                UnityEngine.Object.Destroy(nullObject);
                nullObject = null;
            }
            nullAgent = null;
            nullBody = null;
        }

        private static Sprite GetHaloSprite()
        {
            if (haloSprite != null)
            {
                return haloSprite;
            }
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            Color32[] px = new Color32[size * size];
            float cx = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - cx) / cx;
                    float dy = (y - cx) / cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a;
                    px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            haloSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            return haloSprite;
        }

        private static Sprite GetNullSprite()
        {
            if (nullSprite != null)
            {
                return nullSprite;
            }
            nullSprite = BuildNullSprite();
            return nullSprite;
        }

        private static Sprite BuildNullSprite()
        {
            // Точный вид Null из приложенной картинки: PNG встроен в DLL,
            // фон уже прозрачный, вокруг спрайта нарисовано свечение.
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                Stream stream = asm.GetManifestResourceStream(NullSpriteResource);
                if (stream == null)
                {
                    return BuildNullFallbackSprite();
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
                if (data.Length == 0)
                {
                    return BuildNullFallbackSprite();
                }

                Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!texture.LoadImage(data))
                {
                    return BuildNullFallbackSprite();
                }
                texture.filterMode = FilterMode.Bilinear;
                texture.wrapMode = TextureWrapMode.Clamp;
                nullSpriteTexture = texture;
                // Высота Null ~5 юнитов (потом ещё увеличивается в SpawnNull).
                float ppu = Mathf.Max(1f, texture.height / 5f);
                return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0f), ppu);
            }
            catch (Exception)
            {
                return BuildNullFallbackSprite();
            }
        }

        private static Sprite BuildNullFallbackSprite()
        {
            const int width = 32;
            const int height = 64;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            Color32[] pixels = new Color32[width * height];
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 glow = new Color32(255, 245, 180, 255);
            Color32 body = new Color32(165, 42, 42, 255);
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = clear;
            }
            FillRect(pixels, width, height, 10, 10, 12, 40, body);
            FillRect(pixels, width, height, 12, 50, 8, 12, glow);
            FillRect(pixels, width, height, 0, 0, width, 1, glow);
            FillRect(pixels, width, height, 0, height - 1, width, 1, glow);
            FillRect(pixels, width, height, 0, 0, 1, height, glow);
            FillRect(pixels, width, height, width - 1, 0, 1, height, glow);
            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0f), 20f);
        }

        private static bool InEllipse(int x, int y, int cx, int cy, int rx, int ry)
        {
            float dx = (x - cx) / (float)rx;
            float dy = (y - cy) / (float)ry;
            return dx * dx + dy * dy <= 1f;
        }

        private static void SetPixelSafe(Color32[] pixels, int width, int height, int x, int y, Color32 color)
        {
            if (x < 0 || x >= width || y < 0 || y >= height)
            {
                return;
            }
            pixels[y * width + x] = color;
        }

        private static void FillRect(Color32[] pixels, int width, int height, int x, int y, int w, int h, Color32 color)
        {
            int x0 = Mathf.Max(0, x);
            int y0 = Mathf.Max(0, y);
            int x1 = Mathf.Min(width, x + w);
            int y1 = Mathf.Min(height, y + h);
            for (int yy = y0; yy < y1; yy++)
            {
                int row = yy * width;
                for (int xx = x0; xx < x1; xx++)
                {
                    pixels[row + xx] = color;
                }
            }
        }

        private static void FillEllipse(Color32[] pixels, int width, int height,
            int cx, int cy, int rx, int ry, Color32 color)
        {
            for (int y = cy - ry; y <= cy + ry; y++)
            {
                if (y < 0 || y >= height)
                {
                    continue;
                }
                for (int x = cx - rx; x <= cx + rx; x++)
                {
                    if (x < 0 || x >= width)
                    {
                        continue;
                    }
                    if (InEllipse(x, y, cx, cy, rx, ry))
                    {
                        pixels[y * width + x] = color;
                    }
                }
            }
        }

        // ------------------------------------------------------------ reflection

        private static FieldInfo ManagerField(string name)
        {
            return Compat.ResolveField(typeof(BaseGameManager), name,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        }

        private static int GetManagerInt(string name, int fallback)
        {
            FieldInfo field = ManagerField(name);
            if (field == null || manager == null)
            {
                return fallback;
            }
            object value = field.GetValue(manager);
            return value is int ? (int)value : fallback;
        }

        private static bool GetManagerBool(string name, bool fallback)
        {
            FieldInfo field = ManagerField(name);
            if (field == null || manager == null)
            {
                return fallback;
            }
            object value = field.GetValue(manager);
            return value is bool ? (bool)value : fallback;
        }

        private static float GetManagerFloat(string name, float fallback)
        {
            FieldInfo field = ManagerField(name);
            if (field == null || manager == null)
            {
                return fallback;
            }
            object value = field.GetValue(manager);
            return value is float ? (float)value : fallback;
        }

        private static void SetManagerInt(string name, int value)
        {
            FieldInfo field = ManagerField(name);
            if (field != null && manager != null)
            {
                field.SetValue(manager, value);
            }
        }

        private static void SetManagerBool(string name, bool value)
        {
            FieldInfo field = ManagerField(name);
            if (field != null && manager != null)
            {
                field.SetValue(manager, value);
            }
        }

        private static void SetManagerFloat(string name, float value)
        {
            FieldInfo field = ManagerField(name);
            if (field != null && manager != null)
            {
                field.SetValue(manager, value);
            }
        }

        private static void SetNotebookCollected(Notebook notebook, bool value)
        {
            PropertyInfo property = Compat.ResolveProperty(typeof(Notebook), "collected",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (property == null)
            {
                return;
            }
            MethodInfo setter = property.GetSetMethod(true);
            if (setter != null)
            {
                setter.Invoke(notebook, new object[] { value });
            }
        }

        private static float GetBaldiAnger()
        {
            if (baldi == null)
            {
                return 0.1f;
            }
            FieldInfo field = Compat.ResolveField(typeof(Baldi), "anger",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field == null)
            {
                return 0.1f;
            }
            object value = field.GetValue(baldi);
            return value is float ? (float)value : 0.1f;
        }

        private static void SetBaldiAnger(float value)
        {
            if (baldi == null)
            {
                return;
            }
            FieldInfo field = Compat.ResolveField(typeof(Baldi), "anger",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null)
            {
                field.SetValue(baldi, value);
            }
        }
    }

    // Ручная анимация рта Балди на экране ТВ.
    // Работает в LateUpdate, т.е. ПОСЛЕ Animator, поэтому гарантированно
    // перекрывает спрайт, даже если аниматор ТВ не находит своё состояние.
    internal sealed class CheatMouthDriver : MonoBehaviour
    {
        // Клип BaldiTVSpeak: 12 кадров по 1/60 c, полный цикл 0.2 c.
        private const float FrameTime = 1f / 60f;
        private const float ClipLength = 0.2f;

        private Image image;
        private Sprite[] frames;
        private Sprite original;
        private Animator nativeAnimator;
        private float[] envelope;
        private int index;
        private float time;
        private bool running;

        public void Bind(Image img, Sprite[] fr, Sprite originalSprite, Animator native, float[] env)
        {
            image = img;
            frames = fr;
            original = originalSprite;
            nativeAnimator = native;
            envelope = env;
            index = -1;
            time = 0f;
            running = img != null && fr != null && fr.Length > 0;
            if (running)
            {
                image.sprite = frames[0];
                index = 0;
                enabled = true;
            }
        }

        public void Stop()
        {
            running = false;
            try
            {
                if (image != null && original != null)
                {
                    image.sprite = original;
                }
            }
            catch (Exception)
            {
            }
            // Возвращаем родному Animator управление спрайтом.
            try
            {
                if (nativeAnimator != null)
                {
                    nativeAnimator.enabled = true;
                }
            }
            catch (Exception)
            {
            }
            nativeAnimator = null;
            enabled = false;
        }

        private void LateUpdate()
        {
            if (!running || image == null || frames == null || frames.Length == 0)
            {
                return;
            }
            // Игра может выключать изображение при сбросе экрана ТВ,
            // пока мы говорим оно должно быть видно.
            if (!image.enabled)
            {
                image.enabled = true;
            }
            time += Time.deltaTime;
            int i;
            int step = (int)(time / FrameTime);
            if (envelope != null && step >= 0 && step < envelope.Length)
            {
                // Кадры идут от закрытого рта к открытому: громкость → кадр.
                i = (int)(envelope[step] * (frames.Length - 1) + 0.5f);
            }
            else
            {
                // Резерв без конверта: обычный цикл клипа.
                i = (int)((time % ClipLength) / FrameTime);
            }
            if (i < 0)
            {
                i = 0;
            }
            else if (i >= frames.Length)
            {
                i = frames.Length - 1;
            }
            if (i != index)
            {
                index = i;
                Sprite s = frames[index];
                if (s != null)
                {
                    image.sprite = s;
                }
            }
        }
    }

    // Собственная тетрадь Null Style: всегда видима и кликабельна,
    // не зависит от активностей (машина, шарики) и их состояния.
    internal sealed class CheatNotebookPickup : MonoBehaviour, IClickable<int>
    {
        public SoundObject audPickup;
        public AudioManager audMan;
        public SpriteRenderer visual;
        public Sprite fallbackSprite;
        public GameObject root;
        public Material ownedMaterial;
        public Action<CheatNotebookPickup> onClick;
        private bool taken;
        private float sightedAt = -1f;
        private float spawnedAt = -1f;
        private float aimSince = -1f;
        public static int clickAttempts;
        public static int clickRejectedFresh;
        public static int clickRejectedSight;
        public static int clickAccepted;
        public static string clickLastReason = "";

        private void Awake()
        {
            spawnedAt = Time.time;
        }

        public void MarkSpawned()
        {
            spawnedAt = Time.time;
            sightedAt = -1f;
            aimSince = -1f;
        }

        // Игровой PlayerClick зовёт Clicked, пока Interact зажат, в том числе
        // от синтетики интро. Этот путь тетрадь НЕ открывает: открытие -
        // только свежий клик в Update при прицеле (см. Update ниже).
        public void Clicked(int player)
        {
            clickAttempts++;
            clickLastReason = taken ? "taken" : "clicked-noop";
        }

        private bool IsAimedAt()
        {
            Camera cam = null;
            try { cam = Camera.main; } catch (Exception) { }
            if (cam == null)
            {
                return false;
            }
            Vector3 to = transform.position - cam.transform.position;
            float dist = to.magnitude;
            if (dist < 0.3f || dist > 9f)
            {
                return false;
            }
            if (Vector3.Angle(cam.transform.forward, to) > 15f)
            {
                return false;
            }
            try
            {
                RaycastHit[] hits = Physics.RaycastAll(cam.transform.position,
                    to / dist, Mathf.Max(0.1f, dist - 0.6f), ~0,
                    QueryTriggerInteraction.Ignore);
                PlayerManager pm = null;
                try { pm = CheatState.Player; } catch (Exception) { }
                for (int i = 0; i < hits.Length; i++)
                {
                    Collider col = hits[i].collider;
                    if (col == null)
                    {
                        continue;
                    }
                    Transform tr = col.transform;
                    if (tr == transform || tr.IsChildOf(transform))
                    {
                        continue;
                    }
                    if (pm != null && (tr == pm.transform || tr.IsChildOf(pm.transform)))
                    {
                        continue;
                    }
                    if (tr.gameObject.name.StartsWith("OpenCodeCheats_"))
                    {
                        continue;
                    }
                    return false;
                }
            }
            catch (Exception)
            {
            }
            return true;
        }

        private void Update()
        {
            if (taken || CheatNullStyle.NoteIsOpen)
            {
                return;
            }
            if (IsAimedAt())
            {
                if (aimSince < 0f)
                {
                    aimSince = Time.time;
                }
            }
            else
            {
                aimSince = -1f;
            }
            // Только свежее нажатие, собранное здесь, в Update. Удержанный
            // Interact из PlayerClick сюда не попадает.
            bool freshPress = Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.E);
            if (!freshPress)
            {
                return;
            }
            if (spawnedAt < 0f || Time.time - spawnedAt < 1f)
            {
                clickRejectedSight++;
                clickLastReason = "spawn-young";
                return;
            }
            if (aimSince < 0f)
            {
                clickRejectedSight++;
                clickLastReason = "no-aim";
                return;
            }
            if (Time.time - aimSince < 0.5f)
            {
                clickRejectedSight++;
                clickLastReason = "aim-young";
                return;
            }
            clickAccepted++;
            clickLastReason = "accepted-update";
            AcceptPickup();
        }

        public bool CollectFromPlaytime()
        {
            if (taken)
            {
                return false;
            }
            clickAccepted++;
            clickLastReason = "playtime-collect";
            AcceptPickup();
            return true;
        }

        private void AcceptPickup()
        {
            taken = true;
            try
            {
                if (audPickup != null && audPickup.soundClip != null)
                {
                    AudioSource src = GetComponent<AudioSource>();
                    if (src == null) src = gameObject.AddComponent<AudioSource>();
                    src.spatialBlend = 0f;
                    src.ignoreListenerPause = true;
                    src.PlayOneShot(audPickup.soundClip);
                }
            }
            catch (Exception)
            {
            }
            if (onClick != null)
            {
                onClick(this);
            }
            else
            {
                CheatNullStyle.CollectNotebookForEvent(this);
            }
            // Не уничтожаем: Null может забрать тетрадь обратно.
            GameObject target = root != null ? root : gameObject;
            if (target != null)
            {
                target.SetActive(false);
            }
        }

        public void Reactivate(Vector3 position)
        {
            taken = false;
            spawnedAt = Time.time;
            sightedAt = -1f;
            aimSince = -1f;
            GameObject target = root != null ? root : gameObject;
            if (target == null)
            {
                return;
            }
            target.transform.position = position;
            target.SetActive(true);
            if (visual != null)
            {
                visual.enabled = true;
                Color c = visual.color;
                c.a = 1f;
                visual.color = c;
            }
        }

        public void ClickableSighted(int player)
        {
            sightedAt = Time.time;
        }

        public void ClickableInSight(int player)
        {
        }

        public void ClickableUnsighted(int player)
        {
            sightedAt = -1f;
        }

        public bool ClickableHidden()
        {
            return false;
        }

        public bool ClickableRequiresNormalHeight()
        {
            return true;
        }

        private void LateUpdate()
        {
            if (visual == null)
            {
                return;
            }
            if (!visual.enabled)
            {
                visual.enabled = true;
            }
            if (visual.sprite == null && fallbackSprite != null)
            {
                visual.sprite = fallbackSprite;
            }
            Color c = visual.color;
            if (c.a < 1f)
            {
                c.a = 1f;
                visual.color = c;
            }
        }

        private void OnDestroy()
        {
            if (ownedMaterial != null)
            {
                try
                {
                    UnityEngine.Object.Destroy(ownedMaterial);
                }
                catch (Exception)
                {
                }
                ownedMaterial = null;
            }
        }
    }
}








