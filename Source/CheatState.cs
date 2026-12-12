using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace OpenCodeCheats
{
    public static class CheatState
    {
        public const string Guid = "com.opencode.baldicheat";
        public const string Name = "FunCheat";
        public const string Version = "2.9.0";

        // Обновление из GitHub
        public static string UpdateStatus = "не проверялось";
        public static string LatestVersion = "";
        public static string DownloadUrl = "";
        public static string UpdateNotes = "";
        public static volatile bool UpdateAvailable;
        public static volatile bool UpdateBusy;
        public static volatile bool UpdateScheduled;

        public static bool MenuOpen;
        public static bool CloseRequested;

        // Player
        public static bool GodMode;
        public static bool InfiniteStamina;
        public static bool InfiniteYtp;
        public static bool InfiniteItems;
        public static bool InfiniteLives;
        public static bool NoTimeLimit;
        public static bool Noclip;
        public static bool NoclipInvisible;
        public static bool JumpAnywhere;
        public static bool FreeLook;
        public static bool LightEverywhere;
        public static bool NoFog;
        public static bool FreezeNpcs;
        public static bool Invisible;
        public static bool BlockRandomEvents;
        public static bool NpcDragEnabled;
        public static bool MarkersEnabled = true;
        public static bool NpcMarkers;
        public static bool ItemMarkers;
        public static bool NotebookMarkers;
        public static bool NpcMapMarkers;
        public static float MarkerRange = 80f;
        public static bool ShowTooltips = true;
        public static bool ShowWatermark = true;

        public static float MapIconUpdateTimer = -1000f;

        // v1.6.0
        public static bool FreezePlayer;
        public static bool SortItemsByType;
        public static bool EventsOnlyAvailable;
        public static float LightIntensity = 2.2f;
        public static int SpawnCount = 1;
        public static string NpcSearch = "";
        public static string CoordX = "0";
        public static string CoordY = "0";
        public static string CoordZ = "0";
        public static readonly Vector3[] QuickPositions = new Vector3[3];
        public static readonly bool[] HasQuickPosition = new bool[3];
        public static readonly List<NPC> SpawnedNpcs = new List<NPC>();

        public static float StaminaMax = 100f;
        public static float WalkSpeed = 8f;
        public static float RunSpeed = 12f;
        public static float PlayerHeight = 5f;
        public static float JumpHeight = 3f;
        public static float Reach = 5f;
        public static float NoclipSpeed = 30f;
        public static float TimeScale = 1f;
        public static float Fov = 60f;
        public static float BaldiAnger = 1f;
        public static int InventorySize = 5;
        public static int AccentIndex;

        public static Vector3 SavedPosition;
        public static bool HasSavedPosition;
        public static bool HasWindowPosition;
        public static float WindowX;
        public static float WindowY;

        public static bool DefaultsCaptured;
        public static bool PrefsLoaded;
        public static bool SettingsTouched;

        // Язык интерфейса: 0 — авто (язык системы), далее индексы CheatLoc.Languages.
        public static int Language;


        public static float DefaultStaminaMax = 100f;
        public static float DefaultWalkSpeed = 8f;
        public static float DefaultRunSpeed = 12f;
        public static float DefaultPlayerHeight = 5f;
        public static float DefaultReach = 5f;
        public static float DefaultFov = 60f;
        public static int DefaultInventorySize = 5;

        public static float OriginalTimeLimit;
        public static bool TimeLimitCaptured;

        public static bool JumpKeyWasDown;
        public static float FreeLookYaw;

        public static readonly Color[] Accents = new Color[]
        {
            new Color(0.30f, 0.80f, 0.72f, 1f), // teal default
            new Color(1.00f, 0.83f, 0.25f, 1f), // yellow
            new Color(0.30f, 0.85f, 1.00f, 1f), // cyan
            new Color(1.00f, 0.42f, 0.66f, 1f), // pink
            new Color(0.70f, 0.55f, 1.00f, 1f), // purple
            new Color(1.00f, 0.55f, 0.25f, 1f), // orange
            new Color(0.25f, 0.90f, 0.75f, 1f), // teal
            new Color(1.00f, 0.35f, 0.35f, 1f)  // red
        };

        public static Color Accent
        {
            get
            {
                int index = AccentIndex % Accents.Length;
                if (index < 0)
                {
                    index += Accents.Length;
                }
                return Accents[index];
            }
        }

        // Runtime references
        public static EnvironmentController LastEc;
        public static PlayerManager LastPlayer;
        public static float Fps = 60f;

        // Noclip runtime
        public static PlayerManager NoclipPlayer;
        public static PlayerMovement NoclipMovement;
        public static Entity NoclipEntity;
        public static Collider[] NoclipColliders;
        public static bool[] NoclipColliderStates;
        public static bool NoclipHidden;

        // Free look runtime
        public static CameraModifier FreeLookModifier;
        public static float Pitch;

        // Fake jump runtime
        public static float JumpOffset;
        public static float JumpVelocity;

        // Event manager runtime
        public static bool ForceEventInProgress;

        // Time scale runtime. Модификаторы привязаны к конкретному уровню.
        public static TimeScaleModifier TimeModifier;
        public static bool TimeModifierApplied;
        public static TimeScaleModifier FreezeModifier;
        public static bool FreezeModifierApplied;
        public static EnvironmentController TimeScaleEc;

        // Visual runtime
        public static GameObject CheatLight;
        public static bool LightApplied;
        public static bool InvisibleApplied;
        public static bool NoFogApplied;
        public static AmbientMode PreviousAmbientMode;
        public static Color PreviousAmbientLight;

        // NPC map icons
        public static readonly List<MapIcon> NpcMapIcons = new List<MapIcon>();
        public static readonly List<NPC> NpcMapIconTargets = new List<NPC>();
        public static Map NpcMapIconMap;
        public static MapIcon NpcMapIconTemplate;
        public static Sprite NpcMapIconSprite;
        public static int NpcMapIconCount;

        // NPC / item caches
        public static List<NPC> NpcCache = new List<NPC>();
        public static float NpcCacheTime;
        public static List<NPC> NpcPrefabs = new List<NPC>();
        public static float NpcPrefabCacheTime;
        public static List<NPC> DisabledNpcs = new List<NPC>();
        public static List<ItemObject> ItemCache = new List<ItemObject>();
        public static bool ItemCacheBuilt;

        // Timers
        public static float LifeTimer;
        public static float TimeLimitTimer;

        public static CoreGameManager Core
        {
            get { return Singleton<CoreGameManager>.Instance; }
        }

        public static PlayerManager Player
        {
            get
            {
                CoreGameManager core = Core;
                if (core == null)
                {
                    return null;
                }
                return core.GetPlayer(0);
            }
        }

        public static PlayerMovement Movement
        {
            get
            {
                PlayerManager pm = Player;
                return pm == null ? null : pm.plm;
            }
        }

        public static ItemManager Items
        {
            get
            {
                PlayerManager pm = Player;
                return pm == null ? null : pm.itm;
            }
        }

        public static EnvironmentController Ec
        {
            get
            {
                BaseGameManager manager = Singleton<BaseGameManager>.Instance;
                return manager == null ? null : manager.Ec;
            }
        }

        public static bool AnyCheatActive()
        {
            return GodMode || InfiniteStamina || InfiniteYtp || InfiniteItems || InfiniteLives ||
                   NoTimeLimit || Noclip || JumpAnywhere || FreeLook || LightEverywhere ||
                   NoFog || FreezeNpcs || FreezePlayer || Invisible || BlockRandomEvents ||
                   NpcDragEnabled ||
                   (MarkersEnabled && (NpcMarkers || ItemMarkers || NotebookMarkers)) ||
                   NpcMapMarkers || Mathf.Abs(TimeScale - 1f) > 0.001f;
        }

        public static int ActiveCheatCount()
        {
            int n = 0;
            if (GodMode) n++;
            if (InfiniteStamina) n++;
            if (InfiniteYtp) n++;
            if (InfiniteItems) n++;
            if (InfiniteLives) n++;
            if (NoTimeLimit) n++;
            if (Noclip) n++;
            if (JumpAnywhere) n++;
            if (FreeLook) n++;
            if (LightEverywhere) n++;
            if (NoFog) n++;
            if (FreezeNpcs) n++;
            if (FreezePlayer) n++;
            if (Invisible) n++;
            if (BlockRandomEvents) n++;
            if (NpcDragEnabled) n++;
            if (MarkersEnabled && NpcMarkers) n++;
            if (MarkersEnabled && ItemMarkers) n++;
            if (MarkersEnabled && NotebookMarkers) n++;
            if (NpcMapMarkers || Mathf.Abs(TimeScale - 1f) > 0.001f) n++;
            return n;
        }
    }
}
