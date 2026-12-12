using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace OpenCodeCheats
{
    // Р’РєР»Р°РґРєР° "Р­С‚Р°Р¶Рё": РїРµСЂРµРєР»СЋС‡РµРЅРёРµ РјРµР¶РґСѓ СЌС‚Р°Р¶Р°РјРё Рё СЃРµРєСЂРµС‚РЅС‹Р№ С€РµСЃС‚РѕР№ СЌС‚Р°Р¶.
    internal static class CheatFloors
    {
        public const int FloorCount = 5;
        public const int SecretFloor = 6;
        public const int SecretNotebookTarget = 19;
        private const float SecretMusicVolume = 0.56f;
        private const string MusicResource = "OpenCodeCheats.Floor6Music.wav";

        private static readonly List<SceneObject> floors = new List<SceneObject>();
        private static readonly List<GameObject> spawnedObjects = new List<GameObject>();
        private static readonly List<GameObject> notebookObjects = new List<GameObject>();
        private static readonly List<Material> ownedMaterials = new List<Material>();
        private static readonly List<Texture2D> ownedTextures = new List<Texture2D>();
        private static readonly string[] vanillaMusicSourceFields = new string[]
        {
            "midiSource", "synthSource", "fileSoure", "musicChannelSource"
        };

        private static SceneObject secretScene;
        private static SceneObject pendingTarget;
        private static string pendingTitle;
        private static float pendingAt;
        private static float refreshAt;
        private static float maintainTimer;
        private static float npcTimer;
        private static float prepHideTimer;
        private static float pitWatchTimer;
        private static float pitWatchStart = -1f;
        private static PitstopGameManager pitAttempted;

        private static bool secretPrepared;
        private static bool secretActive;
        private static bool secretExitOpened;
        private static EnvironmentController secretEc;
        private static BaseGameManager secretManager;
        private static int secretFound;
        private static int secretMachineRoomCount;
        private static int secretMathMachineCount;
        private static AudioSource musicSource;
        private static AudioClip musicClip;

        private static FieldInfo elevatorFloorField;
        private static FieldInfo elevatorStateField;
        private static FieldInfo playStartedField;
        private static PropertyInfo textProperty;

        public static bool SecretActive
        {
            get { return secretActive; }
        }

        public static bool SecretPrepared
        {
            get { return secretPrepared; }
        }

        public static int SecretFound
        {
            get { return secretFound; }
        }

        public static int SecretTarget
        {
            get { return SecretNotebookTarget; }
        }

        public static int SecretMachineRoomCount
        {
            get { return secretMachineRoomCount; }
        }

        public static int SecretMathMachineCount
        {
            get { return secretMathMachineCount; }
        }

        // РџРѕРєР° РёРіСЂР° РіСЂСѓР·РёС‚ СЃРµРєСЂРµС‚РЅС‹Р№ СЌС‚Р°Р¶ (РёР»Рё РёРіСЂРѕРє СѓР¶Рµ РЅР° РЅС‘Рј),
        // EnvironmentController.SpawnNPCs РЅРµ РґРѕР»Р¶РµРЅ СЃРѕР·РґР°РІР°С‚СЊ РїРµСЂСЃРѕРЅР°Р¶РµР№.
        public static bool SuppressNpcs
        {
            get
            {
                try
                {
                    if (CheatNullStyle.ModeActive)
                    {
                        // 99 Style без лора: школа пустая, NPC не спавнятся.
                        return true;
                    }
                    CoreGameManager core = Singleton<CoreGameManager>.Instance;
                    return core != null && secretScene != null && core.sceneObject == secretScene;
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        public static int CurrentFloor()
        {
            try
            {
                CoreGameManager core = Singleton<CoreGameManager>.Instance;
                if (core == null)
                {
                    return 0;
                }
                SceneObject current = core.sceneObject;
                if (current != null && secretScene != null && current == secretScene)
                {
                    return SecretFloor;
                }
                if (pendingTarget != null && current != pendingTarget)
                {
                    return FloorOf(pendingTarget);
                }
                if (current == null)
                {
                    return 0;
                }
                int no = current.levelNo;
                if (no < 0 || no >= 32)
                {
                    return 0;
                }
                return Mathf.Clamp(no + 1, 1, 5);
            }
            catch (Exception)
            {
                return 0;
            }
        }

        public static bool FloorAvailable(int floor)
        {
            RefreshFloors();
            if (floor < 1 || floor > FloorCount)
            {
                return false;
            }
            if (floor == SecretFloor)
            {
                return true;
            }
            return SceneForFloor(floor) != null;
        }

        // ------------------------------------------------------------------ floors

        private static void RefreshFloors()
        {
            try
            {
                float now = Time.unscaledTime;
                if (now < refreshAt && floors.Count > 0)
                {
                    return;
                }
                refreshAt = now + 3f;
                floors.Clear();

                LevelListObject list = null;
                GameLoader[] loaders = Resources.FindObjectsOfTypeAll<GameLoader>();
                for (int i = 0; i < loaders.Length; i++)
                {
                    GameLoader loader = loaders[i];
                    if (loader == null || loader.list == null)
                    {
                        continue;
                    }
                    if (loader.gameObject != null && !loader.gameObject.scene.IsValid())
                    {
                        continue;
                    }
                    list = loader.list;
                    break;
                }
                if (list == null)
                {
                    for (int i = 0; i < loaders.Length; i++)
                    {
                        if (loaders[i] != null && loaders[i].list != null)
                        {
                            list = loaders[i].list;
                            break;
                        }
                    }
                }

                if (list != null && list.scenes != null)
                {
                    SceneObject[] scenes = list.scenes;
                    Dictionary<int, SceneObject> seen = new Dictionary<int, SceneObject>();
                    for (int i = 0; i < scenes.Length; i++)
                    {
                        SceneObject scene = scenes[i];
                        if (scene == null || scene.levelNo < 0 || scene.levelNo >= 32)
                        {
                            continue;
                        }
                        if (scene == secretScene || (scene.hideFlags & HideFlags.DontSave) != 0)
                        {
                            continue;
                        }
                        if (!seen.ContainsKey(scene.levelNo))
                        {
                            seen[scene.levelNo] = scene;
                        }
                    }
                    for (int no = 0; no < 5; no++)
                    {
                        SceneObject scene;
                        if (seen.TryGetValue(no, out scene) && scene != null)
                        {
                            floors.Add(scene);
                        }
                    }
                }

                if (floors.Count == 0)
                {
                    // Р РµР·РµСЂРІ: РёРґС‘Рј РїРѕ С†РµРїРѕС‡РєРµ СѓСЂРѕРІРЅРµР№ РѕС‚ С‚РµРєСѓС‰РµРіРѕ.
                    CoreGameManager core = Singleton<CoreGameManager>.Instance;
                    SceneObject cursor = core == null ? null : core.sceneObject;
                    SceneObject first = cursor;
                    int guard = 0;
                    while (cursor != null && cursor.previousLevels != null &&
                           cursor.previousLevels.Length > 0 && guard < 16)
                    {
                        SceneObject prev = cursor.previousLevels[0];
                        if (prev == null || prev == cursor)
                        {
                            break;
                        }
                        first = prev;
                        cursor = prev;
                        guard++;
                    }
                    cursor = first;
                    guard = 0;
                    while (cursor != null && guard < 16)
                    {
                        if (cursor != secretScene && (cursor.hideFlags & HideFlags.DontSave) == 0 &&
                            cursor.levelNo >= 0 && cursor.levelNo < 32)
                        {
                            floors.Add(cursor);
                        }
                        cursor = cursor.nextLevel;
                        guard++;
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private static SceneObject SceneForFloor(int floor)
        {
            RefreshFloors();
            int levelNo = floor - 1;
            for (int i = 0; i < floors.Count; i++)
            {
                if (floors[i] != null && floors[i].levelNo == levelNo)
                {
                    return floors[i];
                }
            }
            // РџРѕР·РёС†РёРѕРЅРЅС‹Р№ СЂРµР·РµСЂРІ РѕРїР°СЃРµРЅ: РїСЂРё РїСЂРѕРїСѓС‰РµРЅРЅРѕРј СЌС‚Р°Р¶Рµ РѕРЅ РІРµСЂРЅС‘С‚
            // С‡СѓР¶СѓСЋ СЃС†РµРЅСѓ. Р›СѓС‡С€Рµ С‡РµСЃС‚РЅРѕ СЃРєР°Р·Р°С‚СЊ "недоступно".
            return null;
        }

        private static int FloorOf(SceneObject scene)
        {
            if (scene == null)
            {
                return 0;
            }
            if (secretScene != null && scene == secretScene)
            {
                return SecretFloor;
            }
            if (scene.levelNo >= 0 && scene.levelNo < 32)
            {
                return Mathf.Clamp(scene.levelNo + 1, 1, 5);
            }
            return 0;
        }

        private static SceneObject GetSecretScene()
        {
            if (secretScene != null)
            {
                return secretScene;
            }
            try
            {
                RefreshFloors();
                SceneObject template = null;
                for (int i = 0; i < floors.Count; i++)
                {
                    SceneObject candidate = floors[i];
                    if (candidate != null && (template == null || candidate.levelNo > template.levelNo))
                    {
                        template = candidate;
                    }
                }
                if (template == null)
                {
                    CoreGameManager core = Singleton<CoreGameManager>.Instance;
                    template = core == null ? null : core.sceneObject;
                }
                if (template == null)
                {
                    return null;
                }

                secretScene = UnityEngine.Object.Instantiate(template) as SceneObject;
                if (secretScene == null)
                {
                    return null;
                }
                secretScene.name = "OpenCodeCheats_Floor6";
                secretScene.hideFlags = HideFlags.DontSave;
                ConfigureSecretClassroomGenerationV2(secretScene);
                secretScene.levelNo = template.levelNo;
                secretScene.levelTitle = "F6";
                secretScene.nameKey = "F6";
                // Р§С‚РѕР±С‹ РєРЅРѕРїРєР° Р»РёС„С‚Р° РЅР° С€РµСЃС‚РѕРј СЌС‚Р°Р¶Рµ РЅРµ РїСЂРёРІРµР»Р° РІ РїСѓСЃС‚РѕС‚Сѓ.
                SceneObject back = SceneForFloor(1);
                secretScene.nextLevel = back != null ? back : template;
            }
            catch (Exception)
            {
                secretScene = null;
            }
            return secretScene;
        }

        // V2: в 0.14.7 у шаблонных SceneObject поле levelObject пустое, а сами
        // LevelObject лежат в randomizedLevelObject[].selection. Старая версия
        // выходила по null и F6 строился как обычный этаж (8-9 классов).
        private static bool ConfigureSecretClassroomGenerationV2(SceneObject scene)
        {
            if (scene == null)
            {
                return false;
            }
            try
            {
                List<LevelObject> sources = new List<LevelObject>();
                HashSet<LevelObject> seenSources = new HashSet<LevelObject>();
                if (scene.levelObject != null && seenSources.Add(scene.levelObject))
                {
                    sources.Add(scene.levelObject);
                }
                if (scene.randomizedLevelObject != null)
                {
                    for (int i = 0; i < scene.randomizedLevelObject.Length; i++)
                    {
                        WeightedLevelObject weighted = scene.randomizedLevelObject[i];
                        if (weighted != null && weighted.selection != null && seenSources.Add(weighted.selection))
                        {
                            sources.Add(weighted.selection);
                        }
                    }
                }
                if (sources.Count == 0)
                {
                    Debug.LogWarning("[FunCheat] F6 has no LevelObject templates");
                    return false;
                }

                List<WeightedRoomAsset> mathClassrooms = new List<WeightedRoomAsset>();
                HashSet<RoomAsset> uniqueAssets = new HashSet<RoomAsset>();
                RoomGroup templateGroup = null;
                for (int s = 0; s < sources.Count; s++)
                {
                    RoomGroup[] groups = sources[s].roomGroup;
                    if (groups == null)
                    {
                        continue;
                    }
                    for (int i = 0; i < groups.Length; i++)
                    {
                        RoomGroup group = groups[i];
                        if (group == null || group.potentialRooms == null)
                        {
                            continue;
                        }
                        for (int j = 0; j < group.potentialRooms.Length; j++)
                        {
                            WeightedRoomAsset weighted = group.potentialRooms[j];
                            RoomAsset roomAsset = weighted == null ? null : weighted.selection;
                            if (IsMathMachineClassroom(roomAsset))
                            {
                                if (uniqueAssets.Add(roomAsset))
                                {
                                    mathClassrooms.Add(weighted);
                                }
                                if (templateGroup == null)
                                {
                                    templateGroup = group;
                                }
                            }
                        }
                    }
                }

                if (mathClassrooms.Count == 0)
                {
                    RoomAsset[] assets = Resources.FindObjectsOfTypeAll<RoomAsset>();
                    for (int i = 0; i < assets.Length; i++)
                    {
                        RoomAsset asset = assets[i];
                        if (IsMathMachineClassroom(asset) && uniqueAssets.Add(asset))
                        {
                            WeightedRoomAsset weighted = new WeightedRoomAsset();
                            weighted.selection = asset;
                            weighted.weight = 1;
                            mathClassrooms.Add(weighted);
                        }
                    }
                    if (templateGroup == null)
                    {
                        for (int s = 0; s < sources.Count && templateGroup == null; s++)
                        {
                            if (sources[s].roomGroup != null && sources[s].roomGroup.Length > 0)
                            {
                                templateGroup = sources[s].roomGroup[0];
                            }
                        }
                    }
                }

                if (mathClassrooms.Count == 0 || templateGroup == null)
                {
                    Debug.LogWarning("[FunCheat] F6 has no classroom RoomAsset with MathMachine activity");
                    return false;
                }

                List<LevelObject> configuredList = new List<LevelObject>();
                for (int s = 0; s < sources.Count; s++)
                {
                    LevelObject source = sources[s];
                    LevelObject configured = UnityEngine.Object.Instantiate(source) as LevelObject;
                    if (configured == null)
                    {
                        continue;
                    }

                    List<RoomGroup> adjustedGroups = new List<RoomGroup>();
                    if (source.roomGroup != null)
                    {
                        for (int i = 0; i < source.roomGroup.Length; i++)
                        {
                            RoomGroup group = source.roomGroup[i];
                            if (group == null)
                            {
                                continue;
                            }
                            List<WeightedRoomAsset> remaining = new List<WeightedRoomAsset>();
                            if (group.potentialRooms != null)
                            {
                                for (int j = 0; j < group.potentialRooms.Length; j++)
                                {
                                    WeightedRoomAsset weighted = group.potentialRooms[j];
                                    RoomAsset roomAsset = weighted == null ? null : weighted.selection;
                                    if (!IsMathMachineClassroom(roomAsset) &&
                                        (roomAsset == null || roomAsset.category != RoomCategory.Class))
                                    {
                                        remaining.Add(weighted);
                                    }
                                }
                            }
                            RoomGroup copy = CopyRoomGroup(group, remaining.ToArray());
                            if (copy.potentialRooms.Length == 0)
                            {
                                copy.minRooms = 0;
                                copy.maxRooms = 0;
                            }
                            adjustedGroups.Add(copy);
                        }
                    }

                    RoomGroup mathGroup = CopyRoomGroup(templateGroup, mathClassrooms.ToArray());
                    mathGroup.name = "FunCheat F6 MathMachine Classrooms";
                    mathGroup.minRooms = SecretNotebookTarget;
                    mathGroup.maxRooms = SecretNotebookTarget;
                    adjustedGroups.Insert(0, mathGroup);
                    configured.roomGroup = adjustedGroups.ToArray();

                    configured.minSize = new IntVector2(Mathf.Max(configured.minSize.x, 64),
                        Mathf.Max(configured.minSize.z, 64));
                    configured.maxSize = new IntVector2(Mathf.Max(configured.maxSize.x, 96),
                        Mathf.Max(configured.maxSize.z, 96));
                    configured.minPlots = Mathf.Max(configured.minPlots, 24);
                    configured.maxPlots = Mathf.Max(Mathf.Max(configured.maxPlots, configured.minPlots), 36);
                    configured.potentialSpecialRooms = WithoutClassRooms(configured.potentialSpecialRooms);
                    if (configured.potentialSpecialRooms.Length == 0)
                    {
                        configured.minSpecialRooms = 0;
                        configured.maxSpecialRooms = 0;
                    }
                    configured.potentialPrePlotSpecialHalls = WithoutClassRooms(configured.potentialPrePlotSpecialHalls);
                    if (configured.potentialPrePlotSpecialHalls.Length == 0)
                    {
                        configured.minPrePlotSpecialHalls = 0;
                        configured.maxPrePlotSpecialHalls = 0;
                    }
                    configured.potentialPostPlotSpecialHalls = WithoutClassRooms(configured.potentialPostPlotSpecialHalls);
                    if (configured.potentialPostPlotSpecialHalls.Length == 0)
                    {
                        configured.minPostPlotSpecialHalls = 0;
                        configured.maxPostPlotSpecialHalls = 0;
                    }
                    configured.forcedNpcs = new NPC[0];
                    configuredList.Add(configured);
                }

                if (configuredList.Count == 0)
                {
                    Debug.LogWarning("[FunCheat] F6 LevelObject clone failed");
                    return false;
                }

                if (scene.potentialNPCs == null)
                {
                    scene.potentialNPCs = new List<WeightedNPC>();
                }
                else
                {
                    scene.potentialNPCs.Clear();
                }
                scene.forcedNpcs = new NPC[0];
                scene.additionalNPCs = 0;
                scene.levelObject = configuredList[0];
                scene.randomizedLevelObject = new WeightedLevelObject[configuredList.Count];
                for (int i = 0; i < configuredList.Count; i++)
                {
                    scene.randomizedLevelObject[i] = new WeightedLevelObject();
                    scene.randomizedLevelObject[i].selection = configuredList[i];
                    scene.randomizedLevelObject[i].weight = 1;
                }
                scene.previousLevels = new SceneObject[0];

                Debug.Log("[FunCheat] F6 generation V2 set to exactly 19 MathMachine classrooms; templates=" +
                    mathClassrooms.Count + ", sources=" + configuredList.Count);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[FunCheat] F6 classroom generation V2 setup failed: " + ex.Message);
                return false;
            }
        }

        private static bool ConfigureSecretClassroomGeneration(SceneObject scene)
        {
            if (scene == null || scene.levelObject == null)
            {
                return false;
            }
            try
            {
                LevelObject configured = UnityEngine.Object.Instantiate(scene.levelObject) as LevelObject;
                if (configured == null)
                {
                    return false;
                }

                List<WeightedRoomAsset> mathClassrooms = new List<WeightedRoomAsset>();
                HashSet<RoomAsset> uniqueAssets = new HashSet<RoomAsset>();
                RoomGroup[] originalGroups = scene.levelObject.roomGroup;
                RoomGroup templateGroup = null;
                List<RoomGroup> adjustedGroups = new List<RoomGroup>();

                if (originalGroups != null)
                {
                    for (int i = 0; i < originalGroups.Length; i++)
                    {
                        RoomGroup source = originalGroups[i];
                        if (source == null)
                        {
                            continue;
                        }

                        List<WeightedRoomAsset> remaining = new List<WeightedRoomAsset>();
                        if (source.potentialRooms != null)
                        {
                            for (int j = 0; j < source.potentialRooms.Length; j++)
                            {
                                WeightedRoomAsset weighted = source.potentialRooms[j];
                                RoomAsset roomAsset = weighted == null ? null : weighted.selection;
                                if (IsMathMachineClassroom(roomAsset))
                                {
                                    if (uniqueAssets.Add(roomAsset))
                                    {
                                        mathClassrooms.Add(weighted);
                                    }
                                    if (templateGroup == null)
                                    {
                                        templateGroup = source;
                                    }
                                }
                                else if (roomAsset == null || roomAsset.category != RoomCategory.Class)
                                {
                                    remaining.Add(weighted);
                                }
                            }
                        }

                        RoomGroup copy = CopyRoomGroup(source, remaining.ToArray());
                        if (copy.potentialRooms.Length == 0)
                        {
                            copy.minRooms = 0;
                            copy.maxRooms = 0;
                        }
                        adjustedGroups.Add(copy);
                    }
                }

                // Some builds store classroom assets outside the regular room groups.
                if (mathClassrooms.Count == 0)
                {
                    RoomAsset[] assets = Resources.FindObjectsOfTypeAll<RoomAsset>();
                    for (int i = 0; i < assets.Length; i++)
                    {
                        RoomAsset asset = assets[i];
                        if (IsMathMachineClassroom(asset) && uniqueAssets.Add(asset))
                        {
                            WeightedRoomAsset weighted = new WeightedRoomAsset();
                            weighted.selection = asset;
                            weighted.weight = 1;
                            mathClassrooms.Add(weighted);
                        }
                    }
                    if (templateGroup == null && originalGroups != null && originalGroups.Length > 0)
                    {
                        templateGroup = originalGroups[0];
                    }
                }

                if (mathClassrooms.Count == 0 || templateGroup == null)
                {
                    Debug.LogWarning("[FunCheat] F6 has no classroom RoomAsset with MathMachine activity");
                    return false;
                }

                RoomGroup mathGroup = CopyRoomGroup(templateGroup, mathClassrooms.ToArray());
                mathGroup.name = "FunCheat F6 MathMachine Classrooms";
                mathGroup.minRooms = SecretNotebookTarget;
                mathGroup.maxRooms = SecretNotebookTarget;
                // Classroom group goes first: the builder satisfies room-group
                // minimums in order, and F6 needs all 19 classrooms placed
                // before other groups consume plots.
                adjustedGroups.Insert(0, mathGroup);
                configured.roomGroup = adjustedGroups.ToArray();

                // Enlarge only this private F6 LevelObject so 19 actual classroom
                // assets have enough space; normal floors keep their original data.
                // Plot and grid sizes well above a normal floor: with the stock
                // floor-5 values (5-8 plots) the builder only managed 8-9 of the
                // required 19 classrooms before running out of plots.
                configured.minSize = new IntVector2(Mathf.Max(configured.minSize.x, 64),
                    Mathf.Max(configured.minSize.z, 64));
                configured.maxSize = new IntVector2(Mathf.Max(configured.maxSize.x, 96),
                    Mathf.Max(configured.maxSize.z, 96));
                configured.minPlots = Mathf.Max(configured.minPlots, 24);
                configured.maxPlots = Mathf.Max(Mathf.Max(configured.maxPlots, configured.minPlots), 36);
                configured.potentialSpecialRooms = WithoutClassRooms(configured.potentialSpecialRooms);
                if (configured.potentialSpecialRooms.Length == 0)
                {
                    configured.minSpecialRooms = 0;
                    configured.maxSpecialRooms = 0;
                }
                configured.potentialPrePlotSpecialHalls = WithoutClassRooms(configured.potentialPrePlotSpecialHalls);
                if (configured.potentialPrePlotSpecialHalls.Length == 0)
                {
                    configured.minPrePlotSpecialHalls = 0;
                    configured.maxPrePlotSpecialHalls = 0;
                }
                configured.potentialPostPlotSpecialHalls = WithoutClassRooms(configured.potentialPostPlotSpecialHalls);
                if (configured.potentialPostPlotSpecialHalls.Length == 0)
                {
                    configured.minPostPlotSpecialHalls = 0;
                    configured.maxPostPlotSpecialHalls = 0;
                }
                configured.forcedNpcs = new NPC[0];

                // No NPC room placements: the F6 room count comes only from the
                // dedicated classroom room group above.
                if (scene.potentialNPCs == null)
                {
                    scene.potentialNPCs = new List<WeightedNPC>();
                }
                else
                {
                    scene.potentialNPCs.Clear();
                }
                scene.forcedNpcs = new NPC[0];
                scene.additionalNPCs = 0;
                scene.levelObject = configured;
                scene.randomizedLevelObject = new WeightedLevelObject[1];
                scene.randomizedLevelObject[0] = new WeightedLevelObject();
                scene.randomizedLevelObject[0].selection = configured;
                scene.randomizedLevelObject[0].weight = 1;
                scene.previousLevels = new SceneObject[0];

                Debug.Log("[FunCheat] F6 generation set to exactly 19 MathMachine classrooms; templates=" +
                    mathClassrooms.Count);
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[FunCheat] F6 classroom generation setup failed: " + ex.Message);
                return false;
            }
        }

        private static bool IsMathMachineClassroom(RoomAsset room)
        {
            return room != null && room.category == RoomCategory.Class && room.type == RoomType.Room &&
                   room.hasActivity && room.activity != null && room.activity.prefab is MathMachine;
        }

        private static RoomGroup CopyRoomGroup(RoomGroup source, WeightedRoomAsset[] rooms)
        {
            RoomGroup copy = new RoomGroup();
            copy.name = source.name;
            copy.potentialRooms = rooms;
            copy.wallTexture = source.wallTexture;
            copy.floorTexture = source.floorTexture;
            copy.ceilingTexture = source.ceilingTexture;
            copy.light = source.light;
            copy.stickToHallChance = source.stickToHallChance;
            copy.centerWeightMultiplier = source.centerWeightMultiplier;
            copy.dijkstraWeightValueMultiplier = source.dijkstraWeightValueMultiplier;
            copy.dijkstraWeightPower = source.dijkstraWeightPower;
            copy.minRooms = source.minRooms;
            copy.maxRooms = source.maxRooms;
            copy.overridePositionWeighting = source.overridePositionWeighting;
            return copy;
        }

        private static WeightedRoomAsset[] WithoutClassRooms(WeightedRoomAsset[] rooms)
        {
            if (rooms == null || rooms.Length == 0)
            {
                return new WeightedRoomAsset[0];
            }
            List<WeightedRoomAsset> kept = new List<WeightedRoomAsset>();
            for (int i = 0; i < rooms.Length; i++)
            {
                WeightedRoomAsset weighted = rooms[i];
                if (weighted == null || weighted.selection == null ||
                    weighted.selection.category != RoomCategory.Class)
                {
                    kept.Add(weighted);
                }
            }
            return kept.ToArray();
        }

        public static void GoToFloor(int floor)
        {
            if (floor < 1 || floor > FloorCount)
            {
                return;
            }
            CoreGameManager core = Singleton<CoreGameManager>.Instance;
            BaseGameManager manager = Singleton<BaseGameManager>.Instance;
            if (core == null || manager == null || CheatState.Player == null || !manager.GameReady)
            {
                CheatUI.Notify("Сначала начните игру", CheatUI.Warning);
                return;
            }
            if (AdditiveSceneManager.Instance != null && AdditiveSceneManager.Instance.Busy)
            {
                CheatUI.Notify("Идёт загрузка, подождите", CheatUI.Warning);
                return;
            }

            SceneObject target = floor == SecretFloor ? GetSecretScene() : SceneForFloor(floor);
            if (target == null)
            {
                CheatUI.Notify("Этаж недоступен", CheatUI.Warning);
                return;
            }

            try
            {
                pendingTarget = target;
                pendingTitle = floor == SecretFloor ? "F6" : ("F" + floor);
                pendingAt = Time.unscaledTime;
                core.nextLevel = target;

                if (manager is PitstopGameManager)
                {
                    // РЈР¶Рµ РІ Р»РёС„С‚Рµ: РѕР±С‹С‡РЅР°СЏ РєРЅРѕРїРєР° Р»РёС„С‚Р° РІРµР·С‘С‚ РЅР° РЅСѓР¶РЅС‹Р№ СЌС‚Р°Р¶.
                    manager.LoadNextLevel();
                }
                else
                {
                    // РљР»Р°РґС‘Рј РёРіСЂРѕРєР° РІ Р»РёС„С‚ СЃ РїР°РЅРµР»СЊСЋ РЅСѓР¶РЅРѕРіРѕ СЌС‚Р°Р¶Р°.
                    if (!LoadPitstop(manager, target))
                    {
                        // Р РµР·РµСЂРІ: РѕР±С‹С‡РЅС‹Р№ РїРµСЂРµС…РѕРґ С‡РµСЂРµР· СЌРєСЂР°РЅ СЂРµР·СѓР»СЊС‚Р°С‚РѕРІ.
                        if (core.sceneObject != null)
                        {
                            core.sceneObject.nextLevel = target;
                        }
                        manager.LoadNextLevel();
                    }
                }
                CheatState.CloseRequested = true;
                CheatUI.Notify("Переход на этаж " + floor, CheatUI.Success);
            }
            catch (Exception ex)
            {
                pendingTarget = null;
                pendingTitle = null;
                CheatUI.Notify("Не удалось сменить этаж: " + ex.Message, CheatUI.Danger);
            }
        }

        private static bool LoadPitstop(BaseGameManager manager, SceneObject target)
        {
            MainGameManager main = manager as MainGameManager;
            if (main == null || target == null)
            {
                return false;
            }
            bool restoreFinal = false;
            bool finalValue = false;
            try
            {
                if (main.levelObject != null && main.levelObject.finalLevel)
                {
                    finalValue = true;
                    main.levelObject.finalLevel = false;
                    restoreFinal = true;
                }
            }
            catch (Exception)
            {
            }
            try
            {
                MethodInfo load = typeof(MainGameManager).GetMethod("LoadSceneObject",
                    BindingFlags.Instance | BindingFlags.NonPublic, null,
                    new Type[] { typeof(SceneObject), typeof(bool) }, null);
                if (load == null)
                {
                    load = typeof(BaseGameManager).GetMethod("LoadSceneObject",
                        BindingFlags.Instance | BindingFlags.NonPublic, null,
                        new Type[] { typeof(SceneObject), typeof(bool) }, null);
                }
                if (load == null)
                {
                    return false;
                }
                // MainGameManager.LoadSceneObject СЃР°Рј РІС‹СЃС‚Р°РІРёС‚ nextLevel = target
                // Рё Р·Р°РіСЂСѓР·РёС‚ СЃС†РµРЅСѓ Р»РёС„С‚Р° (pitstop).
                load.Invoke(main, new object[] { target, false });
                return true;
            }
            catch (Exception)
            {
                return false;
            }
            finally
            {
                if (restoreFinal)
                {
                    try
                    {
                        main.levelObject.finalLevel = finalValue;
                    }
                    catch (Exception)
                    {
                    }
                }
            }
        }

        // ------------------------------------------------------------------ update

        public static void Update()
        {
            try
            {
                UpdatePendingTitle();
                UpdatePitstopWatch();
                UpdateSecretFloor();
            }
            catch (Exception)
            {
            }
        }

        public static void LateUpdate()
        {
            try
            {
                UpdatePendingTitle();
            }
            catch (Exception)
            {
            }
        }

        public static void PauseSecretFloorMusic()
        {
            try
            {
                if (musicSource != null && musicSource.isPlaying)
                {
                    musicSource.Pause();
                }
            }
            catch (Exception)
            {
            }
        }

        public static void SilenceVanillaMusic()
        {
            // Это ограничение действует исключительно пока загружен F6.
            if (!SuppressNpcs)
            {
                return;
            }
            try
            {
                MusicManager manager = Singleton<MusicManager>.Instance;
                if (manager == null)
                {
                    return;
                }

                try
                {
                    manager.StopMidi();
                }
                catch (Exception)
                {
                }
                try
                {
                    manager.StopFile();
                }
                catch (Exception)
                {
                }

                for (int i = 0; i < vanillaMusicSourceFields.Length; i++)
                {
                    try
                    {
                        FieldInfo field = Compat.ResolveField(typeof(MusicManager), vanillaMusicSourceFields[i],
                            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        if (field == null)
                        {
                            continue;
                        }

                        object value = field.GetValue(manager);
                        AudioSource source = value as AudioSource;
                        if (source != null)
                        {
                            SilenceMusicSource(source);
                            continue;
                        }

                        Array sources = value as Array;
                        if (sources == null)
                        {
                            continue;
                        }
                        for (int j = 0; j < sources.Length; j++)
                        {
                            SilenceMusicSource(sources.GetValue(j) as AudioSource);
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

        private static void SilenceMusicSource(AudioSource source)
        {
            if (source == null)
            {
                return;
            }
            try
            {
                // Stop only; do not alter source volume/mute so normal music
                // settings are restored automatically after leaving F6.
                source.Stop();
            }
            catch (Exception)
            {
            }
        }

        private static void UpdatePendingTitle()
        {
            if (pendingTarget == null)
            {
                return;
            }
            CoreGameManager core = Singleton<CoreGameManager>.Instance;
            if (core == null)
            {
                return;
            }
            BaseGameManager manager = Singleton<BaseGameManager>.Instance;
            if (core.sceneObject == pendingTarget && manager != null && manager.GameReady)
            {
                pendingTarget = null;
                pendingTitle = null;
                return;
            }
            if (Time.unscaledTime - pendingAt > 45f)
            {
                pendingTarget = null;
                pendingTitle = null;
                return;
            }
            if (string.IsNullOrEmpty(pendingTitle))
            {
                return;
            }
            try
            {
                ElevatorScreen screen = Singleton<ElevatorScreen>.Instance;
                if (screen == null)
                {
                    return;
                }
                if (elevatorFloorField == null)
                {
                    elevatorFloorField = Compat.ResolveField(typeof(ElevatorScreen), "floorText",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                }
                if (elevatorFloorField == null)
                {
                    return;
                }
                object tmp = elevatorFloorField.GetValue(screen);
                if (tmp == null)
                {
                    return;
                }
                if (textProperty == null || textProperty.DeclaringType != tmp.GetType())
                {
                    textProperty = tmp.GetType().GetProperty("text",
                        BindingFlags.Instance | BindingFlags.Public);
                }
                if (textProperty != null)
                {
                    textProperty.SetValue(tmp, pendingTitle, null);
                }
            }
            catch (Exception)
            {
            }
        }

        private static void UpdatePitstopWatch()
        {
            BaseGameManager manager = Singleton<BaseGameManager>.Instance;
            PitstopGameManager pitstop = manager as PitstopGameManager;
            if (pitstop == null)
            {
                pitWatchStart = -1f;
                return;
            }

            float now = Time.unscaledTime;
            if (pitWatchStart < 0f)
            {
                pitWatchStart = now;
                pitWatchTimer = now - 1f;
            }
            if (now - pitWatchTimer < 1f)
            {
                return;
            }
            pitWatchTimer = now;

            try
            {
                CoreGameManager core = Singleton<CoreGameManager>.Instance;
                bool paused = core != null && core.Paused;
                bool readyToStart = core != null && core.readyToStart;
                bool gameReady = manager.GameReady;
                if (playStartedField == null)
                {
                    playStartedField = Compat.ResolveField(typeof(BaseGameManager), "playStarted",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                }
                bool playStarted = false;
                if (playStartedField != null)
                {
                    try
                    {
                        object value = playStartedField.GetValue(manager);
                        playStarted = value is bool && (bool)value;
                    }
                    catch (Exception)
                    {
                    }
                }
                AdditiveSceneManager add = AdditiveSceneManager.Instance;
                bool busy = add != null && add.Busy;
                ElevatorScreen screen = Singleton<ElevatorScreen>.Instance;
                bool screenActive = screen != null && screen.isActiveAndEnabled &&
                                    screen.gameObject != null && screen.gameObject.activeInHierarchy;
                PlayerManager player = CheatState.Player;
                Entity entity = player == null || player.plm == null ? null : player.plm.Entity;

                // Р СѓС‡РЅРѕР№ РїРµСЂРµС…РѕРґ РЅР° СЌС‚Р°Р¶ РіСЂСѓР·РёС‚ СЃС†РµРЅСѓ Р»РёС„С‚Р° РЅР°РїСЂСЏРјСѓСЋ, Р±РµР·
                // ElevatorScreen. Р’ РѕР±С‹С‡РЅРѕР№ РёРіСЂРµ РёРјРµРЅРЅРѕ РµРіРѕ StartDelay РІС‹Р·С‹РІР°РµС‚
                // BaseGameManager.BeginPlay(), Р° Р±РµР· СЌРєСЂР°РЅР° timeScale РЅР°РІСЃРµРіРґР°
                // РѕСЃС‚Р°С‘С‚СЃСЏ РЅСѓР»С‘Рј. Р—Р°РїСѓСЃРєР°РµРј РёРіСЂСѓ СЃР°РјРё, РєР°Рє С‚РѕР»СЊРєРѕ СѓСЂРѕРІРµРЅСЊ РіРѕС‚РѕРІ.
                if (!paused && !busy && readyToStart && !gameReady && !playStarted && !screenActive &&
                    pitAttempted != pitstop)
                {
                    pitAttempted = pitstop;
                    try
                    {
                        manager.BeginPlay();
                        Debug.Log("[FunCheat] pitstop BeginPlay (no elevator screen)");
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning("[FunCheat] pitstop BeginPlay failed: " + ex.Message);
                    }
                }

                // РњСЏРіРєРѕРµ РІРѕСЃСЃС‚Р°РЅРѕРІР»РµРЅРёРµ: РµСЃР»Рё РјРёСЂ СѓР¶Рµ Р·Р°РїСѓС‰РµРЅ, Р° timeScale
                // РїРѕС‡РµРјСѓ-С‚Рѕ РѕСЃС‚Р°Р»СЃСЏ РЅР° РЅСѓР»Рµ (РЅР°РїСЂРёРјРµСЂ, РїРѕСЃР»Рµ РјРµРЅСЋ С‡РёС‚РѕРІ),
                // РІРѕР·РІСЂР°С‰Р°РµРј РµРіРѕ. Р”Рѕ BeginPlay СЌС‚РѕРіРѕ РЅРµ РґРµР»Р°РµРј - РёРЅР°С‡Рµ РёРіСЂРѕРє
                // РѕРєР°Р¶РµС‚СЃСЏ РІ РїРѕР»СѓР·Р°РїСѓС‰РµРЅРЅРѕР№ СЃС†РµРЅРµ Р±РµР· СѓРїСЂР°РІР»РµРЅРёСЏ.
                if (!paused && Time.timeScale <= 0f && (gameReady || pitAttempted == pitstop))
                {
                    Time.timeScale = 1f;
                }
                if (entity != null && !paused && Time.timeScale > 0f && gameReady)
                {
                    if (entity.Frozen)
                    {
                        entity.SetFrozen(false);
                    }
                    if (entity.InteractionDisabled)
                    {
                        entity.SetInteractionState(true);
                    }
                    if (!entity.Visible)
                    {
                        entity.SetVisible(true);
                    }
                }

                if (!gameReady || Time.timeScale <= 0f)
                {
                    string state = "ts=" + Time.timeScale.ToString("0.##") + " paused=" + paused +
                                   " readyToStart=" + readyToStart + " busy=" + busy +
                                   " screen=" + screenActive + " playStarted=" + playStarted +
                                   " ready=" + gameReady;
                    if (entity != null)
                    {
                        state = state + " frozen=" + entity.Frozen + " interactionOff=" + entity.InteractionDisabled +
                                " visible=" + entity.Visible + " inBounds=" + entity.InBounds;
                    }
                    Debug.Log("[FunCheat] pitstop watch " + state +
                        " | after: ts=" + Time.timeScale.ToString("0.##") +
                        (entity == null ? "" : " frozen=" + entity.Frozen + " interactionOff=" + entity.InteractionDisabled +
                                              " visible=" + entity.Visible) +
                        " manager=" + (manager == null ? "null" : manager.GetType().Name) +
                        " cursor=" + Cursor.lockState);
                }
            }
            catch (Exception)
            {
            }
        }

        private static void UpdateSecretFloor()
        {
            CoreGameManager core = Singleton<CoreGameManager>.Instance;
            if (core == null || secretScene == null)
            {
                return;
            }

            if (core.sceneObject != secretScene)
            {
                if (secretPrepared || secretActive)
                {
                    DeactivateSecretFloor();
                }
                return;
            }

            BaseGameManager manager = Singleton<BaseGameManager>.Instance;
            EnvironmentController ec = manager == null ? null : manager.Ec;

            // РџРѕРєР° СѓСЂРѕРІРµРЅСЊ РіРµРЅРµСЂРёСЂСѓРµС‚СЃСЏ, РЅРµ РґР°С‘Рј РёРіСЂРµ Р·Р°СЃРїР°РІРЅРёС‚СЊ РїРµСЂСЃРѕРЅР°Р¶РµР№.
            if (!secretPrepared && manager != null)
            {
                try
                {
                    manager.spawnNpcsOnInit = false;
                }
                catch (Exception)
                {
                }
            }
            if (!secretPrepared && ec != null)
            {
                ClearNpcQueues(ec);
                // РџРѕРєР° РёРґС‘С‚ РІСЃС‚СѓРїР»РµРЅРёРµ/Р·Р°РіСЂСѓР·РєР°, РїР°С‚С‡ SpawnNPCs РјРѕР¶РµС‚ Р±С‹С‚СЊ РЅРµРґРѕСЃС‚СѓРїРµРЅ:
                // РїСЂСЏС‡РµРј СѓР¶Рµ СЃРѕР·РґР°РЅРЅС‹С… РїРµСЂСЃРѕРЅР°Р¶РµР№ РІСЂСѓС‡РЅСѓСЋ.
                if (Time.unscaledTime - prepHideTimer > 0.05f)
                {
                    prepHideTimer = Time.unscaledTime;
                    HideAllSceneNpcs();
                    HideHappyBaldi();
                    try
                    {
                        ec.SetAllLights(false);
                    }
                    catch (Exception)
                    {
                    }
                }
            }

            if (!secretPrepared && manager != null && manager.GameReady && ec != null)
            {
                PrepareSecretFloor(manager, ec);
            }

            if (secretActive)
            {
                MaintainSecretFloor();
            }
        }

        // -------------------------------------------------------- secret floor setup

        private static void PrepareSecretFloor(BaseGameManager manager, EnvironmentController ec)
        {
            secretPrepared = true;
            secretActive = true;
            secretExitOpened = false;
            secretManager = manager;
            secretEc = ec;
            secretFound = 0;
            secretMachineRoomCount = 0;
            secretMathMachineCount = 0;

            try
            {
                manager.spawnNpcsOnInit = false;
            }
            catch (Exception)
            {
            }

            try
            {
                ec.notebookTotal = SecretNotebookTarget;
            }
            catch (Exception)
            {
            }
            SetManagerInt("foundNotebooks", 0);
            SetManagerInt("missedNotebooks", 0);
            SetManagerBool("allNotebooksFound", false);

            ClearNpcQueues(ec);
            HideAllSceneNpcs();
            HideHappyBaldi();
            HideForeignNotebooks(ec);
            UpdateHud(0, SecretNotebookTarget);

            try
            {
                ec.SetAllLights(false);
            }
            catch (Exception)
            {
            }

            // РќР° СЃРµРєСЂРµС‚РЅРѕРј СЌС‚Р°Р¶Рµ РЅРµ РґРѕР»Р¶РЅРѕ Р±С‹С‚СЊ СЃР»СѓС‡Р°Р№РЅС‹С… СЃРѕР±С‹С‚РёР№: РѕРЅРё РјРѕРіСѓС‚
            // СЃРЅРѕРІР° Р·Р°СЃРїР°РІРЅРёС‚СЊ NPC, РІС‹РєР»СЋС‡РёС‚СЊ СЃРІРµС‚ РёР»Рё Р·Р°РїСѓСЃС‚РёС‚СЊ РїРѕРіРѕРЅСЋ.
            try
            {
                ec.StopEvents();
            }
            catch (Exception)
            {
            }

            try
            {
                if (ec.mainHall != null)
                {
                    ec.mainHall.SetPower(true);
                }
            }
            catch (Exception)
            {
            }

            SpawnSecretNotebooks(ec);
            BuildCorruption(ec);
            StartMusic();

            CheatUI.Notify("F6: решите задания в 19 Math Machine и соберите тетради.", CheatUI.Danger);
        }

        private static void MaintainSecretFloor()
        {
            CoreGameManager core = Singleton<CoreGameManager>.Instance;
            if (core == null || secretScene == null || core.sceneObject != secretScene ||
                secretEc == null || secretManager == null)
            {
                DeactivateSecretFloor();
                return;
            }

            float now = Time.unscaledTime;
            if (now - npcTimer > 0.35f)
            {
                npcTimer = now;
                ClearNpcQueues(secretEc);
                HideAllSceneNpcs();
                HideHappyBaldi();
                HideForeignNotebooks(secretEc);
                if (CheatNullStyle.ModeActive)
                {
                    try { UnhideSecretNotebooks(); } catch (Exception) { }
                }
                if (!CheatNullStyle.FinaleActive && musicSource != null && !musicSource.isPlaying)
                {
                    try
                    {
                        musicSource.Play();
                    }
                    catch (Exception)
                    {
                    }
                }
            }

            if (now - maintainTimer > 1.2f)
            {
                maintainTimer = now;
                bool finale = CheatNullStyle.FinaleActive;
                bool lights99 = CheatNullStyle.ModeActive &&
                    CurrentFloor() == SecretFloor;
                if (!finale && !lights99)
                {
                    try
                    {
                        secretEc.SetAllLights(false);
                    }
                    catch (Exception)
                    {
                    }
                }
                else
                {
                    try
                    {
                        secretEc.SetAllLights(true);
                    }
                    catch (Exception)
                    {
                    }
                }
                try
                {
                    secretEc.StopEvents();
                }
                catch (Exception)
                {
                }
                try
                {
                    if (secretEc.mainHall != null)
                    {
                        secretEc.mainHall.SetPower(true);
                    }
                }
                catch (Exception)
                {
                }
                try
                {
                    // РЎРµРєСЂРµС‚РЅС‹Р№ СЌС‚Р°Р¶ - РЅРµ РіРѕРЅРєР° СЃРѕ РІСЂРµРјРµРЅРµРј. Р•СЃР»Рё С‚Р°Р№РјРµСЂ
                    // РїРѕРґС…РѕРґРёС‚ Рє РЅСѓР»СЋ, РїСЂРѕРґР»РµРІР°РµРј Р»РёРјРёС‚: РёРЅР°С‡Рµ РёРіСЂР° Р·Р°РїСѓСЃРєР°РµС‚
                    // СЃРѕР±С‹С‚РёРµ TimeOut (СЃРІРµС‚ РіР°СЃРЅРµС‚, РЅР°С‡РёРЅР°РµС‚СЃСЏ РїРѕРіРѕРЅСЏ).
                    if (secretEc.RemainingTime < 120 &&
                        !(CheatNullStyle.ModeActive && Style99Manager.CountdownActive99))
                    {
                        secretEc.SetTimeLimit(secretEc.SurpassedGameTime + 1800f);
                    }
                }
                catch (Exception)
                {
                }
                secretFound = CountSecretMathNotebooks();
                SetManagerInt("foundNotebooks", secretFound);
                SetManagerBool("allNotebooksFound", secretFound >= SecretNotebookTarget);
                UpdateHud(secretFound, SecretNotebookTarget);
                if (secretFound >= SecretNotebookTarget)
                {
                    OpenSecretExit();
                }
            }
        }

        private static void DeactivateSecretFloor()
        {
            bool wasActive = secretActive;
            secretPrepared = false;
            secretActive = false;
            secretExitOpened = false;
            secretManager = null;
            secretEc = null;
            secretFound = 0;
            secretMachineRoomCount = 0;
            secretMathMachineCount = 0;

            StopMusic();

            for (int i = 0; i < notebookObjects.Count; i++)
            {
                SafeDestroy(notebookObjects[i]);
            }
            notebookObjects.Clear();

            for (int i = 0; i < spawnedObjects.Count; i++)
            {
                SafeDestroy(spawnedObjects[i]);
            }
            spawnedObjects.Clear();

            for (int i = 0; i < ownedMaterials.Count; i++)
            {
                if (ownedMaterials[i] != null)
                {
                    UnityEngine.Object.Destroy(ownedMaterials[i]);
                }
            }
            ownedMaterials.Clear();

            for (int i = 0; i < ownedTextures.Count; i++)
            {
                if (ownedTextures[i] != null)
                {
                    UnityEngine.Object.Destroy(ownedTextures[i]);
                }
            }
            ownedTextures.Clear();

            if (wasActive)
            {
                CheatUI.Notify("Секретный этаж покинут", CheatUI.Success);
            }
        }

        public static void Cleanup()
        {
            pendingTarget = null;
            pendingTitle = null;
            DeactivateSecretFloor();
            if (secretScene != null)
            {
                try
                {
                    UnityEngine.Object.Destroy(secretScene);
                }
                catch (Exception)
                {
                }
                secretScene = null;
            }
            if (musicClip != null)
            {
                try
                {
                    UnityEngine.Object.Destroy(musicClip);
                }
                catch (Exception)
                {
                }
                musicClip = null;
            }
            floors.Clear();
        }

        // ------------------------------------------------------------- notifications

        private static void ClearNpcQueues(EnvironmentController ec)
        {
            if (ec == null)
            {
                return;
            }
            try
            {
                if (ec.npcsToSpawn != null)
                {
                    ec.npcsToSpawn.Clear();
                }
            }
            catch (Exception)
            {
            }
            try
            {
                FieldInfo left = Compat.ResolveField(typeof(EnvironmentController), "npcsLeftToSpawn",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (left != null)
                {
                    List<NPC> list = left.GetValue(ec) as List<NPC>;
                    if (list != null)
                    {
                        list.Clear();
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private static void HideAllSceneNpcs()
        {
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
                    if (!npc.gameObject.scene.IsValid())
                    {
                        continue;
                    }
                    // During Null Style finale keep Baldi active for the chase.
                    if (CheatNullStyle.ShouldKeepNpcAlive(npc))
                    {
                        continue;
                    }
                    if (npc.gameObject.activeSelf)
                    {
                        npc.gameObject.SetActive(false);
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        // Happy Baldi - СЌС‚Рѕ РЅРµ NPC, Р° РѕС‚РґРµР»СЊРЅС‹Р№ РѕР±СЉРµРєС‚, РєРѕС‚РѕСЂС‹Р№ РІСЃС‚СЂРµС‡Р°РµС‚
        // РёРіСЂРѕРєР° Сѓ Р»РёС„С‚Р°, РїСЂРѕРёРіСЂС‹РІР°РµС‚ РІСЃС‚СѓРїР»РµРЅРёРµ Рё Р·Р°РїСѓСЃРєР°РµС‚ РїРѕРіРѕРЅСЋ.
        // РќР° СЃРµРєСЂРµС‚РЅРѕРј СЌС‚Р°Р¶Рµ РµРіРѕ Р±С‹С‚СЊ РЅРµ РґРѕР»Р¶РЅРѕ.
        private static void HideHappyBaldi()
        {
            try
            {
                Type happyType = Compat.ResolveType("HappyBaldi");
                if (happyType == null)
                {
                    return;
                }
                UnityEngine.Object[] all = Resources.FindObjectsOfTypeAll(happyType);
                for (int i = 0; i < all.Length; i++)
                {
                    Component component = all[i] as Component;
                    if (component == null)
                    {
                        continue;
                    }
                    GameObject go = component.gameObject;
                    if (go == null || !go.scene.IsValid())
                    {
                        continue;
                    }
                    go.SetActive(false);
                    SafeDestroy(go);
                }
            }
            catch (Exception)
            {
            }
        }

        private static void HideForeignNotebooks(EnvironmentController ec)
        {
            if (ec == null || ec.notebooks == null)
            {
                return;
            }
            for (int i = 0; i < ec.notebooks.Count; i++)
            {
                Notebook nb = ec.notebooks[i];
                if (nb == null || notebookObjects.Contains(nb.gameObject))
                {
                    continue;
                }
                try
                {
                    nb.Hide(true);
                }
                catch (Exception)
                {
                }
            }
        }

        private static void SetManagerInt(string field, int value)
        {
            try
            {
                BaseGameManager manager = secretManager != null ? secretManager : Singleton<BaseGameManager>.Instance;
                if (manager == null)
                {
                    return;
                }
                FieldInfo f = Compat.ResolveField(typeof(BaseGameManager), field,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null)
                {
                    f.SetValue(manager, value);
                }
            }
            catch (Exception)
            {
            }
        }

        private static void SetManagerBool(string field, bool value)
        {
            try
            {
                BaseGameManager manager = secretManager != null ? secretManager : Singleton<BaseGameManager>.Instance;
                if (manager == null)
                {
                    return;
                }
                FieldInfo f = Compat.ResolveField(typeof(BaseGameManager), field,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null)
                {
                    f.SetValue(manager, value);
                }
            }
            catch (Exception)
            {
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

        // ----------------------------------------------------------------- notebooks

        public static string NotebookAuditText()
        {
            int total = 0;
            int visible = 0;
            int collected = 0;
            try
            {
                BaseGameManager mgr = Singleton<BaseGameManager>.Instance;
                EnvironmentController curEc = secretEc != null ? secretEc : (mgr == null ? null : mgr.Ec);
                if (curEc != null && curEc.notebooks != null)
                {
                    total = curEc.notebooks.Count;
                    for (int i = 0; i < curEc.notebooks.Count; i++)
                    {
                        Notebook nb = curEc.notebooks[i];
                        if (nb == null) continue;
                        try
                        {
                            if (!nb.hidden) visible++;
                            if (nb.collected) collected++;
                        }
                        catch (Exception) { }
                    }
                }
            }
            catch (Exception) { }
            return "secretActive=" + (secretActive ? 1 : 0)
                + ",prepared=" + (secretPrepared ? 1 : 0)
                + ",floor=" + CurrentFloor()
                + ",total=" + total
                + ",visible=" + visible
                + ",collected=" + collected
                + ",owned=" + notebookObjects.Count
                + ",found=" + secretFound
                + ",machineRooms=" + secretMachineRoomCount
                + ",machines=" + secretMathMachineCount;
        }

        // Null Style on F6: the math-machine notebooks stay deactivated and
        // hidden until their machine is solved. In the mode the player
        // should simply find and pick up the notebooks, so make the owned
        // secret notebooks visible (the mode keeps calling this each tick).
        public static void UnhideSecretNotebooks()
        {
            for (int i = 0; i < notebookObjects.Count; i++)
            {
                GameObject go = notebookObjects[i];
                if (go == null) continue;
                try
                {
                    Notebook nb = go.GetComponent<Notebook>();
                    if (nb != null && nb.collected) continue;
                    if (!go.activeSelf) go.SetActive(true);
                    if (nb != null) nb.Hide(false);
                }
                catch (Exception) { }
            }
        }

        private static void SpawnSecretNotebooks(EnvironmentController ec)
        {
            Notebook notebookTemplate = FindNotebookTemplate(ec);
            MathMachine machineTemplate = FindMathMachineTemplate(ec);
            if (ec == null || notebookTemplate == null || machineTemplate == null)
            {
                CheatUI.Notify("F6: не найдена модель Math Machine или тетради", CheatUI.Danger);
                return;
            }

            FieldInfo roomActivityField = Compat.ResolveField(typeof(RoomController), "activity",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (roomActivityField == null)
            {
                CheatUI.Notify("F6: не найдено поле активности комнаты", CheatUI.Danger);
                return;
            }

            List<MathMachine> existingMachines = new List<MathMachine>();
            List<RoomController> classRooms = new List<RoomController>();
            FieldInfo nullRoomField = Compat.ResolveField(typeof(EnvironmentController), "nullRoom",
                BindingFlags.Instance | BindingFlags.NonPublic);

            try
            {
                if (ec.rooms != null)
                {
                    for (int i = 0; i < ec.rooms.Count; i++)
                    {
                        RoomController room = ec.rooms[i];
                        if (room == null || room == ec.mainHall || room.cells == null || room.cells.Count < 4 ||
                            room.objectObject == null || room.type != RoomType.Room ||
                            room.category != RoomCategory.Class)
                        {
                            continue;
                        }
                        if (nullRoomField != null && nullRoomField.GetValue(ec) == room)
                        {
                            continue;
                        }

                        Activity existing = roomActivityField.GetValue(room) as Activity;
                        MathMachine existingMachine = existing as MathMachine;
                        if (existingMachine != null)
                        {
                            if (!existingMachines.Contains(existingMachine))
                            {
                                existingMachines.Add(existingMachine);
                            }
                            continue;
                        }
                        // Only actual classroom-category rooms are eligible for F6 machines.
                        classRooms.Add(room);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[FunCheat] F6 room scan failed: " + ex.Message);
            }

            ShuffleRooms(classRooms);

            int spawned = 0;
            HashSet<RoomController> machineRooms = new HashSet<RoomController>();
            for (int i = 0; i < existingMachines.Count; i++)
            {
                MathMachine machine = existingMachines[i];
                if (machine == null || machine.room == null || machine.room.category != RoomCategory.Class)
                {
                    continue;
                }
                if (!machineRooms.Add(machine.room))
                {
                    machine.gameObject.SetActive(false);
                    if (ec.activities != null)
                    {
                        ec.activities.Remove(machine);
                    }
                    continue;
                }
                if (spawned >= SecretNotebookTarget)
                {
                    machineRooms.Remove(machine.room);
                    machine.gameObject.SetActive(false);
                    if (ec.activities != null)
                    {
                        ec.activities.Remove(machine);
                    }
                    continue;
                }

                Notebook book = ActivityNotebook(machine);
                if (book == null)
                {
                    book = CreateMathNotebook(ec, machine.room, notebookTemplate, machine.transform.position);
                }
                if (book == null)
                {
                    machineRooms.Remove(machine.room);
                    machine.gameObject.SetActive(false);
                    if (ec.activities != null)
                    {
                        ec.activities.Remove(machine);
                    }
                    continue;
                }
                PrepareMathNotebook(ec, machine, book);
                bool reset = false;
                try
                {
                    machine.ReInit();
                    book.Hide(true);
                    reset = true;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[FunCheat] F6 existing MathMachine reset failed: " + ex.Message);
                }
                if (reset)
                {
                    spawned++;
                }
                else
                {
                    machineRooms.Remove(machine.room);
                    machine.gameObject.SetActive(false);
                }
            }

            for (int i = 0; i < classRooms.Count && spawned < SecretNotebookTarget; i++)
            {
                RoomController room = classRooms[i];
                Cell cell = FindActivityCell(room);
                if (cell == null || machineRooms.Contains(room))
                {
                    continue;
                }
                machineRooms.Add(room);

                try
                {
                    Activity oldActivity = roomActivityField.GetValue(room) as Activity;
                    if (oldActivity != null)
                    {
                        oldActivity.gameObject.SetActive(false);
                        if (ec.activities != null)
                        {
                            ec.activities.Remove(oldActivity);
                        }
                    }
                }
                catch (Exception)
                {
                }

                GameObject machineObject = null;
                try
                {
                    machineObject = UnityEngine.Object.Instantiate(machineTemplate.gameObject,
                        room.objectObject.transform) as GameObject;
                    if (machineObject == null)
                    {
                        machineRooms.Remove(room);
                        continue;
                    }
                    machineObject.SetActive(false);
                    machineObject.name = "OpenCodeCheats_F6_MathMachine";
                    MathMachine machine = machineObject.GetComponent<MathMachine>();
                    if (machine == null)
                    {
                        machineRooms.Remove(room);
                        SafeDestroy(machineObject);
                        continue;
                    }

                    machine.room = room;
                    machineObject.transform.position = cell.FloorWorldPosition;
                    machineObject.transform.rotation = machineTemplate.transform.rotation;
                    machineObject.transform.SetParent(room.objectObject.transform, true);
                    ResetClonedMathMachine(machine);

                    Notebook book = CreateMathNotebook(ec, room, notebookTemplate,
                        machineObject.transform.position);
                    if (book == null)
                    {
                        machineRooms.Remove(room);
                        SafeDestroy(machineObject);
                        continue;
                    }

                    machine.SetNotebook(book);
                    ResetActivityBonusMode(machine);
                    room.ApplyActivity(machine);
                    ec.AddActivity(machine);
                    machineObject.SetActive(true);
                    spawnedObjects.Add(machineObject);
                    spawned++;
                }
                catch (Exception ex)
                {
                    machineRooms.Remove(room);
                    SafeDestroy(machineObject);
                    Debug.LogWarning("[FunCheat] F6 MathMachine spawn failed: " + ex.Message);
                }
            }

            int classroomCount = machineRooms.Count;
            secretMachineRoomCount = classroomCount;
            secretMathMachineCount = spawned;
            if (spawned != SecretNotebookTarget || classroomCount != SecretNotebookTarget)
            {
                CheatUI.Notify("F6: кабинетов " + classroomCount + "/19, Math Machine " + spawned + "/19", CheatUI.Danger);
                Debug.LogWarning("[FunCheat] F6 classroom/machine count: " + classroomCount + "/19, machines=" + spawned + "/19");
            }
            else
            {
                Debug.Log("[FunCheat] F6 ready: classrooms=19, MathMachines=19");
            }
        }

        private static MathMachine FindMathMachineTemplate(EnvironmentController ec)
        {
            try
            {
                if (ec != null && ec.activities != null)
                {
                    for (int i = 0; i < ec.activities.Count; i++)
                    {
                        MathMachine machine = ec.activities[i] as MathMachine;
                        if (machine != null && machine.gameObject != null)
                        {
                            return machine;
                        }
                    }
                }
            }
            catch (Exception)
            {
            }

            try
            {
                MathMachine[] all = Resources.FindObjectsOfTypeAll<MathMachine>();
                MathMachine fallback = null;
                for (int i = 0; i < all.Length; i++)
                {
                    MathMachine machine = all[i];
                    if (machine == null || machine.gameObject == null)
                    {
                        continue;
                    }
                    if (!machine.gameObject.scene.IsValid())
                    {
                        return machine;
                    }
                    if (fallback == null)
                    {
                        fallback = machine;
                    }
                }
                return fallback;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void ShuffleRooms(List<RoomController> rooms)
        {
            for (int i = rooms.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                RoomController swap = rooms[i];
                rooms[i] = rooms[j];
                rooms[j] = swap;
            }
        }

        private static Cell FindActivityCell(RoomController room)
        {
            if (room == null)
            {
                return null;
            }
            try
            {
                Cell cell = room.RandomEntitySafeCellNoGarbage();
                if (cell != null)
                {
                    return cell;
                }
            }
            catch (Exception)
            {
            }
            if (room.cells != null && room.cells.Count > 0)
            {
                return room.cells[room.cells.Count / 2];
            }
            return null;
        }

        private static Notebook ActivityNotebook(Activity activity)
        {
            try
            {
                FieldInfo field = Compat.ResolveField(typeof(Activity), "notebook",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                return field == null ? null : field.GetValue(activity) as Notebook;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Notebook CreateMathNotebook(EnvironmentController ec, RoomController room,
            Notebook template, Vector3 machinePosition)
        {
            if (ec == null || room == null || room.objectObject == null || template == null)
            {
                return null;
            }
            try
            {
                Notebook book = UnityEngine.Object.Instantiate(template, room.objectObject.transform);
                if (book == null)
                {
                    return null;
                }
                book.gameObject.name = "OpenCodeCheats_F6_MathNotebook";
                book.transform.SetParent(room.objectObject.transform, true);
                book.transform.position = new Vector3(machinePosition.x, 5f, machinePosition.z);
                book.transform.rotation = template.transform.rotation;
                book.gameObject.SetActive(false);
                book.icon = null;
                ResetNotebookCollected(book);
                book.Hide(true);
                RegisterMathNotebook(ec, book);
                return book;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[FunCheat] F6 notebook creation failed: " + ex.Message);
                return null;
            }
        }

        private static void PrepareMathNotebook(EnvironmentController ec, MathMachine machine, Notebook book)
        {
            if (ec == null || machine == null || book == null)
            {
                return;
            }
            machine.SetNotebook(book);
            ResetActivityBonusMode(machine);
            book.transform.position = new Vector3(machine.transform.position.x, 5f, machine.transform.position.z);
            book.gameObject.SetActive(false);
            ResetNotebookCollected(book);
            book.Hide(true);
            RegisterMathNotebook(ec, book);
        }

        private static void RegisterMathNotebook(EnvironmentController ec, Notebook book)
        {
            if (ec == null || book == null)
            {
                return;
            }
            try
            {
                if (ec.notebooks != null && !ec.notebooks.Contains(book))
                {
                    ec.AddNotebook(book);
                }
                if (ec.map != null && book.icon == null && book.iconPre != null)
                {
                    book.icon = ec.map.AddIcon(book.iconPre, book.transform, Color.white);
                }
            }
            catch (Exception)
            {
            }
            if (!notebookObjects.Contains(book.gameObject))
            {
                notebookObjects.Add(book.gameObject);
            }
        }

        private static void ResetActivityBonusMode(Activity activity)
        {
            try
            {
                FieldInfo field = Compat.ResolveField(typeof(Activity), "bonusMode",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (field != null)
                {
                    field.SetValue(activity, false);
                }
            }
            catch (Exception)
            {
            }
        }

        private static void ResetNotebookCollected(Notebook book)
        {
            try
            {
                FieldInfo field = Compat.ResolveField(typeof(Notebook), "<collected>k__BackingField",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (field != null)
                {
                    field.SetValue(book, false);
                }
            }
            catch (Exception)
            {
            }
        }

        private static void ResetClonedMathMachine(MathMachine machine)
        {
            if (machine == null)
            {
                return;
            }
            try
            {
                if (machine.currentNumbers != null)
                {
                    machine.currentNumbers.Clear();
                }
                FieldInfo popping = Compat.ResolveField(typeof(MathMachine), "poppingBalloons",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (popping != null)
                {
                    popping.SetValue(machine, false);
                }
                FieldInfo popper = Compat.ResolveField(typeof(MathMachine), "balloonPopper",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (popper != null)
                {
                    popper.SetValue(machine, null);
                }
            }
            catch (Exception)
            {
            }
        }

        private static int CountSecretMathNotebooks()
        {
            int count = 0;
            for (int i = 0; i < notebookObjects.Count; i++)
            {
                GameObject go = notebookObjects[i];
                if (go == null)
                {
                    continue;
                }
                Notebook book = go.GetComponent<Notebook>();
                if (book != null && book.collected)
                {
                    count++;
                }
            }
            return count;
        }

        private static Notebook FindNotebookTemplate(EnvironmentController ec)
        {
            try
            {
                if (ec != null && ec.notebooks != null)
                {
                    for (int i = 0; i < ec.notebooks.Count; i++)
                    {
                        Notebook notebook = ec.notebooks[i];
                        if (notebook != null)
                        {
                            return notebook;
                        }
                    }
                }
            }
            catch (Exception)
            {
            }

            // РќР° РЅРµРєРѕС‚РѕСЂС‹С… СЌС‚Р°Р¶Р°С… РёРіСЂР° РјРѕР¶РµС‚ РЅРµ СЃРіРµРЅРµСЂРёСЂРѕРІР°С‚СЊ РЅРё РѕРґРЅРѕР№
            // С‚РµС‚СЂР°РґРё (С‚РѕРіРґР° ec.notebooks РїСѓСЃС‚). Р‘РµСЂС‘Рј РїСЂРµС„Р°Р± notebookPre
            // РёР»Рё Р»СЋР±СѓСЋ Р·Р°РіСЂСѓР¶РµРЅРЅСѓСЋ С‚РµС‚СЂР°РґСЊ, РІРєР»СЋС‡Р°СЏ РЅРµР°РєС‚РёРІРЅС‹Рµ РѕР±СЉРµРєС‚С‹.
            try
            {
                Notebook[] all = Resources.FindObjectsOfTypeAll<Notebook>();
                for (int i = 0; i < all.Length; i++)
                {
                    Notebook notebook = all[i];
                    if (notebook != null && notebook.gameObject != null)
                    {
                        return notebook;
                    }
                }
            }
            catch (Exception)
            {
            }
            return null;
        }

        private static Cell PlayerCell(EnvironmentController ec)
        {
            try
            {
                PlayerManager player = CheatState.Player;
                if (player != null)
                {
                    return ec.CellFromPosition(player.transform.position);
                }
            }
            catch (Exception)
            {
            }
            try
            {
                return ec.RandomCell(false, true, true);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static bool SpawnOneNotebook(EnvironmentController ec, Notebook template, Vector3 spawnPos)
        {
            try
            {
                GameObject go = UnityEngine.Object.Instantiate(template.gameObject) as GameObject;
                if (go == null)
                {
                    return false;
                }
                go.name = "OpenCodeCheats_Floor6Notebook";
                go.hideFlags = HideFlags.DontSave;
                go.transform.SetParent(null, true);
                go.SetActive(true);

                // Vanilla notebooks Р»РµР¶Р°С‚ РЅР° СѓСЂРѕРІРЅРµ РїРѕР»Р° (y РєР»РµС‚РєРё), РїРѕСЌС‚РѕРјСѓ
                // РЅРµ РїРѕРґРЅРёРјР°РµРј РёС… РЅР° РґРІР° РјРµС‚СЂР° РІРІРµСЂС…, РєР°Рє СЂР°РЅСЊС€Рµ.
                Vector3 pos = spawnPos;
                pos.y = spawnPos.y + 0.02f;
                go.transform.position = pos;
                go.transform.rotation = template.transform.rotation;

                Transform[] trs = go.GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < trs.Length; i++)
                {
                    if (trs[i] != null && !trs[i].gameObject.activeSelf)
                    {
                        trs[i].gameObject.SetActive(true);
                    }
                }

                Notebook nb = go.GetComponent<Notebook>();
                SoundObject pickupSound = nb == null ? null : nb.audPickup;
                Animator anim = NotebookMember<Animator>(nb, "animator");
                if (anim == null)
                {
                    anim = go.GetComponentInChildren<Animator>(true);
                }
                // Р‘РµСЂС‘Рј РёРјРµРЅРЅРѕ Р»РёСЃС‚ С‚РµС‚СЂР°РґРё РёР· Notebook, Р° РЅРµ РїРµСЂРІС‹Р№ РїРѕРїР°РІС€РёР№СЃСЏ
                // SpriteRenderer: РёРЅР°С‡Рµ РјРѕР¶РЅРѕ СЃС…РІР°С‚РёС‚СЊ РёРєРѕРЅРєСѓ РєР°СЂС‚С‹.
                SpriteRenderer visual = NotebookMember<SpriteRenderer>(nb, "spriteRenderer");
                if (visual == null)
                {
                    visual = go.GetComponentInChildren<SpriteRenderer>(true);
                }
                if (visual != null)
                {
                    visual.enabled = true;
                    visual.sortingOrder = 220;
                    Color sc = visual.color;
                    sc.a = 1f;
                    visual.color = sc;
                    if (visual.sprite == null)
                    {
                        visual.sprite = FindNotebookSprite(template);
                    }
                }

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

                SphereCollider sphere = NotebookMember<SphereCollider>(nb, "sphereCollider");
                if (sphere == null)
                {
                    sphere = go.GetComponentInChildren<SphereCollider>(true);
                }
                GameObject clickGo = sphere != null ? sphere.gameObject : go;
                if (sphere == null)
                {
                    sphere = clickGo.AddComponent<SphereCollider>();
                    sphere.radius = 0.6f;
                    // РЎР»РѕР№ РґРѕР»Р¶РµРЅ Р±С‹С‚СЊ С‚РµРј Р¶Рµ, С‡С‚Рѕ Сѓ РєР»РёРєР°Р±РµР»СЊРЅРѕР№ СЃС„РµСЂС‹ РѕСЂРёРіРёРЅР°Р»Р°,
                    // РёРЅР°С‡Рµ Р»СѓС‡ РёРіСЂРѕРєР° РЅРµ СѓРІРёРґРёС‚ С‚РµС‚СЂР°РґСЊ.
                    SphereCollider templateSphere = template.GetComponentInChildren<SphereCollider>(true);
                    clickGo.layer = templateSphere != null ? templateSphere.gameObject.layer : go.layer;
                }
                sphere.enabled = true;

                CheatNotebookPickup pickup = clickGo.AddComponent<CheatNotebookPickup>();
                pickup.audPickup = pickupSound;
                pickup.audMan = GetEnvironmentAudioManager(ec);
                pickup.visual = visual;
                pickup.fallbackSprite = visual != null ? visual.sprite : FindNotebookSprite(template);
                pickup.root = go;
                pickup.onClick = OnSecretNotebookClicked;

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

                // РЈР±РёСЂР°РµРј РІСЃРµ РёРіСЂРѕРІС‹Рµ РєРѕРјРїРѕРЅРµРЅС‚С‹ Notebook: РёРЅР°С‡Рµ РєР»РѕРЅ СЃР°Рј
                // Р·Р°СЃС‡РёС‚Р°РµС‚ С‚РµС‚СЂР°РґСЊ РїСЂРё РєР°СЃР°РЅРёРё Рё РІС‹Р·РѕРІРµС‚ AllNotebooks СЂР°РЅСЊС€Рµ РІСЂРµРјРµРЅРё.
                Notebook[] notebookComponents = go.GetComponentsInChildren<Notebook>(true);
                for (int i = 0; i < notebookComponents.Length; i++)
                {
                    Notebook extra = notebookComponents[i];
                    if (extra == null)
                    {
                        continue;
                    }
                    extra.enabled = false;
                    UnityEngine.Object.Destroy(extra);
                }

                notebookObjects.Add(go);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void OnSecretNotebookClicked(CheatNotebookPickup pickup)
        {
            if (!secretActive)
            {
                return;
            }
            secretFound = Mathf.Min(SecretNotebookTarget, secretFound + 1);
            SetManagerInt("foundNotebooks", secretFound);
            SetManagerBool("allNotebooksFound", secretFound >= SecretNotebookTarget);
            UpdateHud(secretFound, SecretNotebookTarget);
            if (secretFound >= SecretNotebookTarget)
            {
                OpenSecretExit();
                CheatUI.Notify("Все 19 тетрадей собраны!", CheatUI.Success);
            }
        }

        // РџРѕСЃР»Рµ 19 С‚РµС‚СЂР°РґРµР№ РѕР±С‹С‡РЅС‹Р№ AllNotebooks() РЅРµ РІС‹Р·С‹РІР°РµС‚СЃСЏ, РїРѕСЌС‚РѕРјСѓ
        // Р»РёС„С‚С‹ РѕСЃС‚Р°СЋС‚СЃСЏ Р·Р°РєСЂС‹С‚С‹РјРё, Р° РєРЅРѕРїРєР° РІС‹С…РѕРґР° РѕР±РµСЃС‚РѕС‡РµРЅРЅРѕР№. РџРѕРІС‚РѕСЂСЏРµРј
        // РєР»СЋС‡РµРІСѓСЋ С‡Р°СЃС‚СЊ AllNotebooks Р±РµР· РїРѕР±РѕС‡РЅС‹С… СЌС„С„РµРєС‚РѕРІ (РіРѕР»РѕСЃ Р‘Р°Р»РґРё,
        // РїРѕСЂС‡Р° Р·Р°РґР°РЅРёР№): РѕР±РЅСѓР»СЏРµРј "сломанные" Р»РёС„С‚С‹ Рё РїРµСЂРµРІРѕРґРёРј РІСЃРµ РєР°Р±РёРЅС‹
        // РІ OpenForExit. РРјРµРЅРЅРѕ OpenForExit (3), Р° РЅРµ Open (2) РІРєР»СЋС‡Р°РµС‚
        // РєРЅРѕРїРєСѓ Р»РёС„С‚Р° Рё СЂР°Р·СЂРµС€Р°РµС‚ РІС‹Р№С‚Рё СЃ СЌС‚Р°Р¶Р°.
        private static void OpenSecretExit()
        {
            if (secretEc == null)
            {
                return;
            }
            try
            {
                ElevatorManager manager = secretEc.ElevatorManager;
                if (manager == null)
                {
                    return;
                }
                manager.SetTotalOutOfOrderElevators(0);
                if (!secretExitOpened)
                {
                    manager.SetAllElevators(ElevatorState.OpenForExit);
                }

                // Р”РµСЂР¶РёРј РїРёС‚Р°РЅРёРµ РіР»Р°РІРЅРѕРіРѕ Р·Р°Р»Р° РІРєР»СЋС‡С‘РЅРЅС‹Рј: РёРЅР°С‡Рµ
                // ElevatorManager.Update РїРµСЂРµРІРµРґС‘С‚ Р»РёС„С‚С‹ РІ NoPower Рё Р·Р°РєСЂРѕРµС‚
                // РґРІРµСЂРё. SetPower СЃР°Рј РїРѕ СЃРµР±Рµ Р±РµР·РѕРїР°СЃРµРЅ Рё РЅРµ РјРёРіР°РµС‚, РµСЃР»Рё
                // РїРёС‚Р°РЅРёРµ СѓР¶Рµ РІРєР»СЋС‡РµРЅРѕ.
                try
                {
                    if (secretEc.mainHall != null)
                    {
                        secretEc.mainHall.SetPower(true);
                    }
                }
                catch (Exception)
                {
                }

                // SetAllElevators РЅРµ С‚СЂРѕРіР°РµС‚ СЃР»РѕРјР°РЅРЅС‹Рµ РєР°Р±РёРЅС‹, РїРѕСЌС‚РѕРјСѓ
                // РІС‹СЃС‚Р°РІР»СЏРµРј СЃРѕСЃС‚РѕСЏРЅРёРµ РЅР°РїСЂСЏРјСѓСЋ. РџСЂРѕРІРµСЂСЏРµРј С‚РµРєСѓС‰РµРµ Р·РЅР°С‡РµРЅРёРµ,
                // С‡С‚РѕР±С‹ РЅРµ РїРµСЂРµР·Р°РїСѓСЃРєР°С‚СЊ Р°РЅРёРјР°С†РёСЋ РґРІРµСЂРµР№ РєР°Р¶РґС‹Р№ С‚РёРє.
                List<Elevator> elevators = secretEc.Elevators;
                if (elevators != null)
                {
                    for (int i = 0; i < elevators.Count; i++)
                    {
                        Elevator elevator = elevators[i];
                        if (elevator == null)
                        {
                            continue;
                        }
                        if (ElevatorStateOf(elevator) != (int)ElevatorState.OpenForExit)
                        {
                            elevator.SetState(ElevatorState.OpenForExit);
                        }
                    }
                }
                secretExitOpened = true;
            }
            catch (Exception)
            {
            }
        }

        private static int ElevatorStateOf(Elevator elevator)
        {
            try
            {
                if (elevatorStateField == null)
                {
                    elevatorStateField = typeof(Elevator).GetField("currentState",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                }
                if (elevatorStateField == null)
                {
                    return -1;
                }
                object state = elevatorStateField.GetValue(elevator);
                return state == null ? -1 : Convert.ToInt32(state);
            }
            catch (Exception)
            {
                return -1;
            }
        }

        // РџРѕР»СЏ Notebook (spriteRenderer, sphereCollider, animator) Р·Р°РєСЂС‹С‚С‹Рµ,
        // РїРѕСЌС‚РѕРјСѓ С‡РёС‚Р°РµРј РёС… С‡РµСЂРµР· reflection.
        private static T NotebookMember<T>(Notebook notebook, string field) where T : class
        {
            if (notebook == null)
            {
                return null;
            }
            try
            {
                FieldInfo f = typeof(Notebook).GetField(field,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                return f == null ? null : f.GetValue(notebook) as T;
            }
            catch (Exception)
            {
                return null;
            }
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
                    SpriteRenderer renderer = template.GetComponentInChildren<SpriteRenderer>(true);
                    if (renderer != null)
                    {
                        return renderer.sprite;
                    }
                }
            }
            catch (Exception)
            {
            }
            return null;
        }

        private static AudioManager GetEnvironmentAudioManager(EnvironmentController ec)
        {
            try
            {
                FieldInfo f = Compat.ResolveField(typeof(EnvironmentController), "audMan",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                return f == null ? null : f.GetValue(ec) as AudioManager;
            }
            catch (Exception)
            {
                return null;
            }
        }

        // ------------------------------------------------------------- broken visuals

        private static void BuildCorruption(EnvironmentController ec)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                return;
            }
            Texture2D crack = BuildCrackTexture(128);
            Texture2D voidTex = BuildMissingWallTexture(128);
            Texture2D hole = BuildHoleTexture(128);
            if (crack != null)
            {
                ownedTextures.Add(crack);
            }
            if (voidTex != null)
            {
                ownedTextures.Add(voidTex);
            }
            if (hole != null)
            {
                ownedTextures.Add(hole);
            }

            int cracks = 0;
            int voids = 0;
            int holes = 0;
            try
            {
                List<RoomController> rooms = ec.rooms;
                int count = rooms == null ? 0 : rooms.Count;
                if (count > 0)
                {
                    int start = UnityEngine.Random.Range(0, count);
                    for (int i = 0; i < count && (cracks < 8 || voids < 5); i++)
                    {
                        RoomController room = rooms[(start + i) % count];
                        if (room == null)
                        {
                            continue;
                        }
                        Vector3 center;
                        try
                        {
                            center = ec.RealRoomMid(room);
                        }
                        catch (Exception)
                        {
                            continue;
                        }
                        for (int d = 0; d < 4; d++)
                        {
                            Vector3 dir = Quaternion.Euler(0f, d * 90f + i * 19f, 0f) * Vector3.forward;
                            RaycastHit hit;
                            if (!Physics.Raycast(center + Vector3.up * 1.6f, dir, out hit, 14f))
                            {
                                continue;
                            }
                            if (Mathf.Abs(hit.normal.y) > 0.4f)
                            {
                                continue;
                            }
                            if (cracks < 8 && crack != null)
                            {
                                SpawnWallDecal(crack, shader, hit.point + hit.normal * 0.04f, hit.normal, 2.6f, 1.9f);
                                cracks++;
                            }
                            else if (voids < 5 && voidTex != null)
                            {
                                SpawnWallDecal(voidTex, shader, hit.point + hit.normal * 0.06f, hit.normal, 3.3f, 3.0f);
                                voids++;
                            }
                            if (cracks >= 8 && voids >= 5)
                            {
                                break;
                            }
                        }
                    }
                }
            }
            catch (Exception)
            {
            }

            // РџР°СЂР° "дыр" РІ РїРѕР»Сѓ.
            for (int attempt = 0; attempt < 24 && holes < 2 && hole != null; attempt++)
            {
                try
                {
                    Cell cell = ec.RandomCell(false, false, true);
                    if (cell == null)
                    {
                        continue;
                    }
                    Vector3 center = cell.CenterWorldPosition;
                    RaycastHit hit;
                    if (!Physics.Raycast(center + Vector3.up * 2.5f, Vector3.down, out hit, 8f))
                    {
                        continue;
                    }
                    if (hit.normal.y < 0.6f)
                    {
                        continue;
                    }
                    SpawnFloorDecal(hole, shader, hit.point + Vector3.up * 0.035f, 2.8f);
                    holes++;
                }
                catch (Exception)
                {
                }
            }
        }

        private static void SpawnWallDecal(Texture2D tex, Shader shader, Vector3 pos, Vector3 normal,
            float width, float height)
        {
            try
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = "OpenCodeCheats_Floor6Decal";
                go.hideFlags = HideFlags.DontSave;
                Collider col = go.GetComponent<Collider>();
                if (col != null)
                {
                    UnityEngine.Object.Destroy(col);
                }
                go.transform.position = pos;
                go.transform.rotation = Quaternion.LookRotation(normal, Vector3.up);
                go.transform.localScale = new Vector3(width, height, 1f);
                Renderer r = go.GetComponent<Renderer>();
                if (r == null)
                {
                    UnityEngine.Object.Destroy(go);
                    return;
                }
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                Material m = new Material(shader);
                m.hideFlags = HideFlags.HideAndDontSave;
                m.mainTexture = tex;
                if (m.HasProperty("_Color"))
                {
                    m.color = Color.white;
                }
                r.sharedMaterial = m;
                ownedMaterials.Add(m);
                spawnedObjects.Add(go);
            }
            catch (Exception)
            {
            }
        }

        private static void SpawnFloorDecal(Texture2D tex, Shader shader, Vector3 pos, float size)
        {
            try
            {
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = "OpenCodeCheats_Floor6Hole";
                go.hideFlags = HideFlags.DontSave;
                Collider col = go.GetComponent<Collider>();
                if (col != null)
                {
                    UnityEngine.Object.Destroy(col);
                }
                go.transform.position = pos;
                go.transform.rotation = Quaternion.Euler(90f, UnityEngine.Random.Range(0f, 360f), 0f);
                go.transform.localScale = new Vector3(size, size, 1f);
                Renderer r = go.GetComponent<Renderer>();
                if (r == null)
                {
                    UnityEngine.Object.Destroy(go);
                    return;
                }
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                Material m = new Material(shader);
                m.hideFlags = HideFlags.HideAndDontSave;
                m.mainTexture = tex;
                if (m.HasProperty("_Color"))
                {
                    m.color = Color.white;
                }
                r.sharedMaterial = m;
                ownedMaterials.Add(m);
                spawnedObjects.Add(go);
            }
            catch (Exception)
            {
            }
        }

        private static float Noise(int seed, int x)
        {
            float v = Mathf.Sin((x * 12.9898f + seed * 78.233f)) * 43758.5453f;
            return v - Mathf.Floor(v);
        }

        private static Texture2D BuildCrackTexture(int size)
        {
            try
            {
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                Color32[] px = new Color32[size * size];
                Color32 clear = new Color32(0, 0, 0, 0);
                for (int i = 0; i < px.Length; i++)
                {
                    px[i] = clear;
                }

                for (int line = 0; line < 5; line++)
                {
                    float x = Noise(line * 7 + 3, 1) * size;
                    float y = size * (0.08f + 0.84f * Noise(line * 11 + 5, 2));
                    int steps = 26 + (int)(Noise(line * 13 + 7, 3) * 34f);
                    float angle = -1.1f + Noise(line * 17 + 9, 4) * 2.2f;
                    for (int s = 0; s < steps; s++)
                    {
                        angle += (Noise(line * 23 + s, 5) - 0.5f) * 0.55f;
                        x += Mathf.Cos(angle) * 1.35f;
                        y += Mathf.Sin(angle) * 1.35f;
                        if (x < 1f || x > size - 2f || y < 1f || y > size - 2f)
                        {
                            break;
                        }
                        int ix = (int)x;
                        int iy = (int)y;
                        int idx = iy * size + ix;
                        px[idx] = new Color32(6, 5, 5, 235);
                        if (ix + 1 < size)
                        {
                            px[idx + 1] = new Color32(10, 8, 8, 170);
                        }
                        if (iy + 1 < size)
                        {
                            px[idx + size] = new Color32(8, 7, 7, 150);
                        }
                    }
                }
                tex.SetPixels32(px);
                tex.Apply(false, false);
                return tex;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Texture2D BuildMissingWallTexture(int size)
        {
            try
            {
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                Color32[] px = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float edge = 0.22f + 0.34f * Noise(17, x);
                        bool inside = (float)y / size < edge || Noise(31, x * 3 + y * 5) > 0.94f;
                        if (inside)
                        {
                            float shade = 0.01f + 0.03f * Noise(41, x + y);
                            px[y * size + x] = new Color32(
                                (byte)(shade * 20f), (byte)(shade * 18f), (byte)(shade * 16f), 255);
                        }
                        else
                        {
                            px[y * size + x] = new Color32(0, 0, 0, 0);
                        }
                    }
                }
                // РўСЂРµС‰РёРЅС‹, СѓС…РѕРґСЏС‰РёРµ РѕС‚ "дыры" РІ СЃС‚РµРЅСѓ.
                for (int line = 0; line < 4; line++)
                {
                    int x = (int)(Noise(line * 5 + 1, 7) * size);
                    int y = (int)(size * 0.32f);
                    for (int step = 0; step < 34; step++)
                    {
                        x += Noise(line * 9 + step, 8) > 0.5f ? 1 : 0;
                        y += 1;
                        if (x < 0 || x >= size || y < 0 || y >= size)
                        {
                            break;
                        }
                        px[y * size + x] = new Color32(4, 4, 4, 210);
                    }
                }
                tex.SetPixels32(px);
                tex.Apply(false, false);
                return tex;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Texture2D BuildHoleTexture(int size)
        {
            try
            {
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                Color32[] px = new Color32[size * size];
                float cx = size * 0.5f;
                float cy = size * 0.5f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = x - cx;
                        float dy = y - cy;
                        float angle = Mathf.Atan2(dy, dx);
                        float wobble = 0.72f + 0.22f * Mathf.Sin(angle * 3.1f) +
                                       0.08f * Mathf.Sin(angle * 7.7f + 1.3f);
                        float r = Mathf.Sqrt(dx * dx + dy * dy) / (size * 0.5f * wobble);
                        if (r < 0.82f)
                        {
                            float shade = 0.0f + 0.02f * Noise(53, x * 2 + y);
                            px[y * size + x] = new Color32(
                                (byte)(shade * 12f), (byte)(shade * 10f), (byte)(shade * 9f), 255);
                        }
                        else if (r < 1f)
                        {
                            byte a = (byte)(200f * (1f - (r - 0.82f) / 0.18f));
                            px[y * size + x] = new Color32(3, 3, 3, a);
                        }
                        else
                        {
                            px[y * size + x] = new Color32(0, 0, 0, 0);
                        }
                    }
                }
                tex.SetPixels32(px);
                tex.Apply(false, false);
                return tex;
            }
            catch (Exception)
            {
                return null;
            }
        }

// --------------------------------------------------------------------- audio

        private static void StartMusic()
        {
            if (musicSource != null)
            {
                return;
            }
            if (musicClip == null)
            {
                musicClip = LoadMusicClip();
            }
            if (musicClip == null)
            {
                return;
            }
            try
            {
                GameObject go = new GameObject("OpenCodeCheats_Floor6Music");
                go.hideFlags = HideFlags.HideAndDontSave;
                musicSource = go.AddComponent<AudioSource>();
                musicSource.clip = musicClip;
                musicSource.playOnAwake = false;
                musicSource.loop = true;
                musicSource.spatialBlend = 0f;
                musicSource.volume = SecretMusicVolume;
                musicSource.pitch = 1f;
                musicSource.priority = 0;
                musicSource.ignoreListenerPause = true;
                musicSource.Play();
            }
            catch (Exception)
            {
                musicSource = null;
            }
        }

        public static void StopMusicPublic()
        {
            StopMusic();
        }

        private static void StopMusic()
        {
            if (musicSource == null)
            {
                return;
            }
            try
            {
                musicSource.Stop();
            }
            catch (Exception)
            {
            }
            try
            {
                UnityEngine.Object.Destroy(musicSource.gameObject);
            }
            catch (Exception)
            {
            }
            musicSource = null;
        }


        private static AudioClip LoadMusicClip()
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
                        if (names[i].EndsWith("Floor6Music.wav", StringComparison.OrdinalIgnoreCase))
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
                AudioClip clip = AudioClip.Create("OpenCodeCheats_Floor6Music", frameCount, 1, sampleRate, false);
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

        private static void SafeDestroy(GameObject go)
        {
            if (go == null)
            {
                return;
            }
            try
            {
                UnityEngine.Object.Destroy(go);
            }
            catch (Exception)
            {
            }
        }
    }
}
