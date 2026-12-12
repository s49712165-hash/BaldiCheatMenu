using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using BepInEx;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OpenCodeCheats
{
    [Serializable]
    public class Style99ProgressData
    {
        public bool unlocked;
        public bool migrated;
        public int currentFloor;
        public bool runActive;
        public bool completed;
    }

    // Менеджер режима «99 Style» (ранее Null Style): сценарий по этажам,
    // часы 03:00, реплики, Playtime-напарник, финал F6 с таймером 01:00.
    // Прогресс хранится в отдельном JSON-конфиге мода, старый
    // PlayerPrefs oc_nullmode мигрирует автоматически при первой загрузке.
    public static class Style99Manager
    {
        private const float ClockSeconds = 180f;
        private const float CountdownSeconds = 60f;
        // Лор-сценарии убраны: только пустые этажи, свет, часы 03:00,
        // таблички и титры после пятого этажа. Шестого этажа нет.
        private const bool ScenarioEnabled = false;

        private const string ResPrincipalF1 = "OpenCodeCheats.Style99_PrincipalF1.wav";
        private const string ResPrincipalF4a = "OpenCodeCheats.Style99_PrincipalF4a.wav";
        private const string ResPrincipalF4b = "OpenCodeCheats.Style99_PrincipalF4b.wav";
        private const string ResPlaytimeMeet = "OpenCodeCheats.Style99_PlaytimeMeet.wav";
        private const string ResPlaytimeFarewell = "OpenCodeCheats.Style99_PlaytimeFarewell.wav";
        private const string ResPlaytimeF6 = "OpenCodeCheats.Style99_PlaytimeF6.wav";
        private const string ResBaldiF3 = "OpenCodeCheats.Style99_BaldiF3.wav";
        private const string ResBaldiF6 = "OpenCodeCheats.Style99_BaldiF6.wav";
        private const string ResBaldiVoice = "OpenCodeCheats.BaldiVoice.wav";
        private const string ResBaldiVoiceEn = "OpenCodeCheats.BaldiVoiceEn.wav";
        private const string ResBloodyPlaytime = "OpenCodeCheats.BloodyPlaytime.png";
        private const string ResBloodyBaldi = "OpenCodeCheats.BloodyBaldi.png";

        private static Style99ProgressData progress;
        private static bool progressLoaded;

        private static int floor;
        private static float scanTimer;
        private static float pathTimer;
        private static float lightsAt;

        private static AudioSource voiceSource;
        private static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private static readonly Dictionary<string, float> clipLengths = new Dictionary<string, float>();

        private static Playtime playtimeRef;
        private static Baldi baldiRef;
        private static Principal principalRef;
        private static Baldi f6Baldi;
        private static Playtime f6Playtime;
        private static float f6BaldiWanderAt;
        private static float f6PlaytimeWanderAt;
        private static bool f6SpawnTried;

        private static bool countdownActive;
        private static bool bloodySwapped;
        private static bool runFailed;

        private static bool f1VoicePlayed;
        private static bool f1Gate;
        private static bool f1OfficeDone;
        private static bool f1Unlocked;
        private static float f1UnlockAt;

        private static bool f2MeetPlayed;
        private static bool f2Follow;
        private static bool f2FarewellPlayed;
        private static float f2LeaveAt;
        private static float f2CollectAt;

        private static bool f3HelloPlayed;
        private static bool f3BaldiGone;
        private static float f3HideAt;
        private static bool f3CorpseSpawned;
        private static GameObject corpseObject;
        private static Material corpseMaterial;
        private static Texture2D corpseTexture;

        private static bool f4MeetPlayed;
        private static float f4LeaveAt;
        private static bool f4EndArmed;
        private static bool f4Vanished;
        private static bool f4Gone;
        private static float f4AudioCutAt;
        private static float f4UnlockAt;
        private static Vector3 f4OfficePos;
        private static bool f4OfficeSaved;
        private static float errorPlateUntil;

        private static Texture2D bloodyPlaytimeTexture;
        private static Sprite bloodyPlaytimeSprite;

        public static bool IsActive
        {
            get { return CheatNullStyle.ModeActive; }
        }

        public static bool CountdownActive99
        {
            get { return countdownActive; }
        }

        public static bool RunFailed99
        {
            get { return runFailed; }
        }

        public static bool LightsOn99
        {
            get { return IsActive && floor == 6; }
        }

        public static bool BaldiStaysAlive
        {
            get
            {
                if (!IsActive || !ScenarioEnabled)
                {
                    return false;
                }
                if (floor == 3)
                {
                    return !f3BaldiGone;
                }
                return floor == 6;
            }
        }

        public static bool GatePassed99
        {
            get
            {
                if (!IsActive || !ScenarioEnabled)
                {
                    return true;
                }
                if (floor == 1)
                {
                    return f1Unlocked;
                }
                if (floor == 4)
                {
                    return f4Vanished && f4AudioCutAt <= 0f && f4UnlockAt <= 0f;
                }
                return true;
            }
        }

        public static bool Unlocked
        {
            get
            {
                EnsureLoaded();
                return progress != null && progress.unlocked;
            }
        }

        public static void SetUnlocked(bool value)
        {
            EnsureLoaded();
            if (progress == null)
            {
                progress = new Style99ProgressData();
            }
            progress.unlocked = value;
            SaveProgress();
            try
            {
                PlayerPrefs.SetInt("oc_nullmode", value ? 1 : 0);
                PlayerPrefs.Save();
            }
            catch (Exception)
            {
            }
        }

        private static string ProgressPath()
        {
            try
            {
                return Path.Combine(Path.GetDirectoryName(Paths.ConfigPath), "FunCheat99.json");
            }
            catch (Exception)
            {
                return Path.Combine(Application.persistentDataPath, "FunCheat99.json");
            }
        }

        private static void EnsureLoaded()
        {
            if (progressLoaded)
            {
                return;
            }
            progressLoaded = true;
            progress = new Style99ProgressData();
            try
            {
                string path = ProgressPath();
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path);
                    Style99ProgressData loaded = JsonUtility.FromJson<Style99ProgressData>(json);
                    if (loaded != null)
                    {
                        progress = loaded;
                    }
                }
            }
            catch (Exception)
            {
            }
            try
            {
                if (!progress.unlocked && PlayerPrefs.GetInt("oc_nullmode", 0) == 1)
                {
                    progress.unlocked = true;
                    progress.migrated = true;
                    SaveProgress();
                }
            }
            catch (Exception)
            {
            }
        }

        private static void SaveProgress()
        {
            try
            {
                if (progress == null)
                {
                    return;
                }
                string path = ProgressPath();
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                File.WriteAllText(path, JsonUtility.ToJson(progress, true));
            }
            catch (Exception)
            {
            }
        }

        public static bool ShouldKeepNpc(NPC npc)
        {
            if (!IsActive || !ScenarioEnabled || npc == null || npc.gameObject == null)
            {
                return false;
            }
            try
            {
                int f = CheatFloors.CurrentFloor();
                if (f <= 0)
                {
                    f = floor;
                }
                if (f == 1)
                {
                    return npc is Principal;
                }
                if (f == 2)
                {
                    return npc is Playtime || IsJohnny(npc);
                }
                if (f == 3)
                {
                    return npc is Baldi && !f3BaldiGone;
                }
                if (f == 4)
                {
                    return npc is Principal && !f4Gone;
                }
                if (f == 6)
                {
                    return npc is Baldi || npc is Playtime;
                }
            }
            catch (Exception)
            {
            }
            return false;
        }

        private static bool IsJohnny(NPC npc)
        {
            try
            {
                if (npc == null || npc.gameObject == null)
                {
                    return false;
                }
                try
                {
                    string characterName = npc.Character.ToString();
                    if (string.Equals(characterName, "Johnny", StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
                catch (Exception)
                {
                }
                Transform tr = npc.transform;
                while (tr != null)
                {
                    string n = tr.name ?? "";
                    if (n.IndexOf("Johnny", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        return true;
                    }
                    tr = tr.parent;
                }
                Component[] comps = npc.GetComponents<Component>();
                for (int i = 0; i < comps.Length; i++)
                {
                    if (comps[i] == null)
                    {
                        continue;
                    }
                    string tn = comps[i].GetType().Name ?? "";
                    if (tn.IndexOf("Johnny", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        tn.IndexOf("Shopkeeper", StringComparison.OrdinalIgnoreCase) >= 0)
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

        public static void OnFloorStart(int newFloor, bool newRun)
        {
            try
            {
                floor = newFloor;
                scanTimer = 0f;
                pathTimer = 0f;
                lightsAt = 0f;
                DestroyCorpse();
                f1VoicePlayed = false;
                f1Gate = false;
                f1OfficeDone = false;
                f1Unlocked = false;
                f1UnlockAt = 0f;
                f2MeetPlayed = false;
                f2Follow = false;
                f2FarewellPlayed = false;
                f2LeaveAt = 0f;
                f2CollectAt = 0f;
                playtimeRef = null;
                f3HelloPlayed = false;
                f3BaldiGone = false;
                f3HideAt = 0f;
                f3CorpseSpawned = false;
                baldiRef = null;
                principalRef = null;
                f4MeetPlayed = false;
                f4LeaveAt = 0f;
                f4EndArmed = false;
                f4Vanished = false;
                f4Gone = false;
                f4AudioCutAt = 0f;
                f4UnlockAt = 0f;
                f4OfficePos = Vector3.zero;
                f4OfficeSaved = false;
                errorPlateUntil = 0f;
                countdownActive = false;
                bloodySwapped = false;
                runFailed = false;
                f6Baldi = null;
                f6Playtime = null;
                f6SpawnTried = false;
                f6BaldiWanderAt = 0f;
                f6PlaytimeWanderAt = 0f;
                f6BaldiDialogDone = false;
                f6PlaytimeDialogDone = false;
                EnsureLoaded();
                if (progress != null)
                {
                    progress.currentFloor = newFloor;
                    progress.runActive = true;
                    if (newRun)
                    {
                        progress.completed = false;
                    }
                    SaveProgress();
                }
            }
            catch (Exception)
            {
            }
        }

        public static void OnRunStopped(bool completedRun)
        {
            try
            {
                countdownActive = false;
                bloodySwapped = false;
                DestroyCorpse();
                StopVoice();
                EnsureLoaded();
                if (progress != null)
                {
                    progress.runActive = false;
                    if (completedRun)
                    {
                        progress.completed = true;
                    }
                    SaveProgress();
                }
            }
            catch (Exception)
            {
            }
        }

        private static void SetClock99(EnvironmentController ec, float seconds)
        {
            try
            {
                if (ec == null)
                {
                    return;
                }
                ec.SetTimeLimit(ec.SurpassedGameTime + seconds);
                try
                {
                    FieldInfo field = Compat.ResolveField(typeof(EnvironmentController), "eventTimes",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    List<float> times = field == null ? null : field.GetValue(ec) as List<float>;
                    if (times != null && times.Count > 0)
                    {
                        times[times.Count - 1] = seconds;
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

        public static void Update99(float dt)
        {
            try
            {
                if (!IsActive || runFailed)
                {
                    return;
                }
                EnvironmentController ec = CheatState.Ec;
                PlayerManager player = CheatState.Player;
                if (ec == null || player == null)
                {
                    return;
                }
                int f = CheatFloors.CurrentFloor();
                if (f > 0)
                {
                    floor = f;
                }
                if (dt <= 0f)
                {
                    dt = Time.unscaledDeltaTime;
                }
                if (ScenarioEnabled && f4AudioCutAt > 0f && Time.unscaledTime >= f4AudioCutAt)
                {
                    f4AudioCutAt = 0f;
                    f4Gone = true;
                    StopVoice();
                    if (principalRef != null && principalRef.gameObject != null)
                    {
                        principalRef.gameObject.SetActive(false);
                    }
                    ShowErrorPlate();
                    LogFakeTechnicalError();
                    f4UnlockAt = Time.unscaledTime + 2f;
                }
                if (ScenarioEnabled)
                {
                    UpdateCompanion(ec, player, dt);
                }
                if (ScenarioEnabled && countdownActive && ec.RemainingTime <= 0.05f)
                {
                    FailRunTimeout(ec, player);
                    return;
                }
                scanTimer -= dt;
                if (scanTimer > 0f)
                {
                    return;
                }
                scanTimer = 0.25f;
                if (!(floor == 6 && countdownActive))
                {
                    SetClock99(ec, ClockSeconds);
                }
                if (Time.unscaledTime >= lightsAt)
                {
                    lightsAt = Time.unscaledTime + 1f;
                    try { ec.SetAllLights(true); } catch (Exception) { }
                }
                if (ScenarioEnabled)
                {
                    if (floor == 1)
                    {
                        UpdateFloor1(ec, player);
                    }
                    else if (floor == 2)
                    {
                        UpdateFloor2(ec, player);
                    }
                    else if (floor == 3)
                    {
                        UpdateFloor3(ec, player);
                    }
                    else if (floor == 4)
                    {
                        UpdateFloor4(ec, player);
                    }
                    else if (floor == 6)
                    {
                        UpdateFloor6(ec, player);
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private static BaseGameManager CurrentManager()
        {
            try
            {
                return Singleton<BaseGameManager>.Instance;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static bool AllCollected99(EnvironmentController ec)
        {
            try
            {
                BaseGameManager mgr = CurrentManager();
                if (mgr == null)
                {
                    return false;
                }
                int total = ec != null && ec.notebookTotal > 0 ? ec.notebookTotal : mgr.NotebookTotal;
                return total > 0 && mgr.FoundNotebooks >= total;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static T FindSceneComponent<T>() where T : Component
        {
            try
            {
                T[] all = Resources.FindObjectsOfTypeAll<T>();
                for (int i = 0; i < all.Length; i++)
                {
                    T c = all[i];
                    if (c != null && c.gameObject != null && c.gameObject.scene.IsValid())
                    {
                        return c;
                    }
                }
            }
            catch (Exception)
            {
            }
            return null;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        private static void SetElevators99(EnvironmentController ec, ElevatorState state)
        {
            try
            {
                if (ec == null)
                {
                    return;
                }
                ElevatorManager mgr = ec.ElevatorManager;
                if (mgr != null)
                {
                    mgr.SetTotalOutOfOrderElevators(0);
                    mgr.SetAllElevators(state);
                }
                if (ec.Elevators != null)
                {
                    for (int i = 0; i < ec.Elevators.Count; i++)
                    {
                        Elevator elevator = ec.Elevators[i];
                        if (elevator != null && elevator.CurrentState != state)
                        {
                            elevator.SetState(state);
                        }
                    }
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
            }
            catch (Exception)
            {
            }
        }

        private static Principal EnsurePrincipal()
        {
            try
            {
                if (principalRef == null)
                {
                    try
                    {
                        EnvironmentController ecNow = CheatState.Ec;
                        if (ecNow != null && ecNow.Npcs != null)
                        {
                            for (int i = 0; i < ecNow.Npcs.Count; i++)
                            {
                                Principal found = ecNow.Npcs[i] as Principal;
                                if (found != null)
                                {
                                    principalRef = found;
                                    break;
                                }
                            }
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
                if (principalRef == null)
                {
                    principalRef = FindSceneComponent<Principal>();
                }
                if (principalRef == null)
                {
                    try
                    {
                        Principal[] allPrincipals = Resources.FindObjectsOfTypeAll<Principal>();
                        for (int i = 0; i < allPrincipals.Length; i++)
                        {
                            Principal candidate = allPrincipals[i];
                            if (candidate == null || candidate.gameObject == null)
                            {
                                continue;
                            }
                            string sceneName = "";
                            try { sceneName = candidate.gameObject.scene.name ?? ""; } catch (Exception) { }
                            if (candidate.gameObject.activeInHierarchy ||
                                string.Equals(sceneName, "DontDestroyOnLoad", StringComparison.OrdinalIgnoreCase))
                            {
                                principalRef = candidate;
                                break;
                            }
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
                if (principalRef == null)
                {
                    try
                    {
                        EnvironmentController ecNow = CheatState.Ec;
                        PlayerManager playerNow = CheatState.Player;
                        if (ecNow != null && playerNow != null)
                        {
                            Vector3 officePos;
                            Vector3 spawnPos = CheatNullStyle.TryGetNearestOfficePosition99(
                                playerNow.transform.position, out officePos)
                                ? officePos
                                : playerNow.transform.position;
                            principalRef = CheatNullStyle.FindOrSpawnPrincipal99(spawnPos);
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
                if (principalRef != null && principalRef.gameObject != null &&
                    !principalRef.gameObject.activeSelf)
                {
                    principalRef.gameObject.SetActive(true);
                }
            }
            catch (Exception)
            {
            }
            return principalRef;
        }

        private static void UpdateFloor1(EnvironmentController ec, PlayerManager player)
        {
            Principal principal = EnsurePrincipal();
            if (!f1VoicePlayed && AllCollected99(ec))
            {
                f1VoicePlayed = true;
                f1Gate = true;
                float len = PlayVoice(CheatLoc.IsRussian ? ResBaldiVoice : ResBaldiVoiceEn);
                if (len <= 0f)
                {
                    len = 5f;
                }
                Notify99("Балди: Зайди в кабинет Директора.",
                    "Baldi: Go to the Principal's office.");
                SetElevators99(ec, ElevatorState.Closed);
            }
            if (!f1Gate && principal != null && principal.gameObject != null &&
                principal.gameObject.activeSelf)
            {
                // До последней тетради на первом этаже Директор не показывается.
                principal.gameObject.SetActive(false);
            }
            if (f1Gate && !f1OfficeDone && principal != null &&
                FlatDistance(player.transform.position, principal.transform.position) < 6f)
            {
                f1OfficeDone = true;
                float len = PlayVoice(ResPrincipalF1);
                if (len <= 0f)
                {
                    len = 6f;
                }
                f1UnlockAt = Time.unscaledTime + len + 0.5f;
                Notify99("Директор: Стоять! Зачем ты пришёл в школу в три часа ночи, когда нет ни Балди, ни учеников? Иди домой!",
                    "Principal: Stop! Why did you come to school at 3 AM when there's no Baldi and no students? Go home!");
            }
            if (f1Gate && !f1Unlocked)
            {
                SetElevators99(ec, ElevatorState.Closed);
                if (f1OfficeDone && Time.unscaledTime >= f1UnlockAt && f1UnlockAt > 0f)
                {
                    f1Unlocked = true;
                    f1Gate = false;
                    SetElevators99(ec, ElevatorState.OpenForExit);
                    Notify99("Директор отправил тебя домой... но лифт едет на второй этаж.",
                        "The Principal sent you home... but the elevator goes to the second floor.");
                }
            }
        }

        private static void UpdateFloor2(EnvironmentController ec, PlayerManager player)
        {
            try
            {
                if (playtimeRef == null)
                {
                    Vector3 spawnPos = RandomNearCellPos(ec, player.transform.position, 8f, 16f);
                    playtimeRef = CheatNullStyle.FindOrSpawnPlaytime99(spawnPos);
                }
                if (playtimeRef != null)
                {
                    Playtime p = playtimeRef;
                    if (!p.gameObject.activeSelf)
                    {
                        p.gameObject.SetActive(true);
                    }
                    try
                    {
                        if (p.enabled)
                        {
                            p.enabled = false;
                        }
                    }
                    catch (Exception)
                    {
                    }
                    UnfreezeNpc(p);
                    if (!f2MeetPlayed &&
                        FlatDistance(player.transform.position, p.transform.position) < 7f)
                    {
                        f2MeetPlayed = true;
                        f2Follow = true;
                        float len = PlayVoice(ResPlaytimeMeet);
                        Notify99("О, ты тоже здесь? Пошли вместе собирать тетрадки, а то я не знаю, где каждая из них находится.",
                            "Oh, you're here too? Let's collect the notebooks together — I don't know where each one is.");
                        if (len > 0f)
                        {
                            f2CollectAt = Time.unscaledTime + 1f;
                        }
                    }
                }
                if (!f2FarewellPlayed && AllCollected99(ec))
                {
                    f2FarewellPlayed = true;
                    f2Follow = false;
                    float len = PlayVoice(ResPlaytimeFarewell);
                    if (len <= 0f)
                    {
                        len = 4f;
                    }
                    f2LeaveAt = Time.unscaledTime + len + 1f;
                    Notify99("Ой... я не могу поехать с тобой на третий этаж, я останусь на втором.",
                        "Oh... I can't go to the third floor with you, I'll stay on the second floor.");
                }
                if (f2FarewellPlayed && f2LeaveAt > 0f && Time.unscaledTime >= f2LeaveAt &&
                    playtimeRef != null && playtimeRef.gameObject != null)
                {
                    playtimeRef.gameObject.SetActive(false);
                    f2LeaveAt = 0f;
                }
            }
            catch (Exception)
            {
            }
        }

        private static void TeleportNpc99(NPC npc, Vector3 pos)
        {
            try
            {
                if (npc == null)
                {
                    return;
                }
                Entity ent = npc.Navigator != null ? npc.Navigator.Entity : null;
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

        private static void UnfreezeNpc(NPC npc)
        {
            try
            {
                if (npc == null || npc.Navigator == null || npc.Navigator.Entity == null)
                {
                    return;
                }
                Entity ent = npc.Navigator.Entity;
                ent.SetActive(true);
                ent.SetVisible(true);
                ent.SetFrozen(false);
            }
            catch (Exception)
            {
            }
        }

        private static void UpdateCompanion(EnvironmentController ec, PlayerManager player, float dt)
        {
            try
            {
                if (floor != 2 || !f2Follow || playtimeRef == null || player == null)
                {
                    return;
                }
                Vector3 pp = player.transform.position;
                Vector3 tp = playtimeRef.transform.position;
                float dist = Vector3.Distance(pp, tp);
                Vector3 fwd = player.transform.forward;
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 0.001f)
                {
                    fwd = Vector3.forward;
                }
                fwd.Normalize();
                Vector3 notebookPos;
                Vector3 target = CheatNullStyle.TryGetNearestNotebookPosition99(tp, out notebookPos)
                    ? notebookPos
                    : pp - fwd * 2f + new Vector3(fwd.z, 0f, -fwd.x) * 1.2f;
                target.y = pp.y;
                if (dist > 18f && ec.CellFromPosition(target) != null)
                {
                    try
                    {
                        Entity ent = playtimeRef.Navigator != null ? playtimeRef.Navigator.Entity : null;
                        if (ent != null)
                        {
                            ent.Teleport(target);
                        }
                        else
                        {
                            playtimeRef.transform.position = target;
                        }
                    }
                    catch (Exception)
                    {
                        playtimeRef.transform.position = target;
                    }
                }
                else if (dist > 3f)
                {
                    pathTimer -= dt;
                    if (pathTimer <= 0f)
                    {
                        pathTimer = 0.5f;
                        try
                        {
                            if (playtimeRef.Navigator != null)
                            {
                                playtimeRef.Navigator.FindPath(target);
                            }
                        }
                        catch (Exception)
                        {
                        }
                    }
                }
                if (Time.unscaledTime >= f2CollectAt)
                {
                    f2CollectAt = Time.unscaledTime + 0.25f;
                    int guard = 0;
                    while (guard < 4 && CheatNullStyle.TryCollectNotebookNear99(tp, 2.6f))
                    {
                        guard++;
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private static void UpdateFloor3(EnvironmentController ec, PlayerManager player)
        {
            try
            {
                if (baldiRef == null)
                {
                    Vector3 spawnPos = RandomNearCellPos(ec, player.transform.position, 5f, 8f);
                    baldiRef = CheatNullStyle.FindOrSpawnBaldi99(spawnPos);
                }
                Baldi b = baldiRef;
                if (b != null && !f3BaldiGone)
                {
                    if (!b.gameObject.activeSelf)
                    {
                        b.gameObject.SetActive(true);
                    }
                    try
                    {
                        if (b.enabled)
                        {
                            b.enabled = false;
                        }
                    }
                    catch (Exception)
                    {
                    }
                    UnfreezeNpc(b);
                    if (!f3HelloPlayed &&
                        FlatDistance(player.transform.position, b.transform.position) < 8f)
                    {
                        f3HelloPlayed = true;
                        float len = PlayVoice(ResBaldiF3);
                        if (len <= 0f)
                        {
                            len = 4f;
                        }
                        f3HideAt = Time.unscaledTime + len + 1.5f;
                        Notify99("О, привет, почему ты пришёл так рано в 3:00 утра? Ну ладно, иди дальше.",
                            "Oh, hi! Why did you come so early at 3:00 AM? Well, go on.");
                    }
                }
                if (f3HelloPlayed && !f3BaldiGone && f3HideAt > 0f &&
                    Time.unscaledTime >= f3HideAt && b != null && b.gameObject != null)
                {
                    f3BaldiGone = true;
                    b.gameObject.SetActive(false);
                }
                if (!f3CorpseSpawned && AllCollected99(ec))
                {
                    f3CorpseSpawned = true;
                    SpawnCorpse(ec, player);
                }
            }
            catch (Exception)
            {
            }
        }

        private static void UpdateFloor4(EnvironmentController ec, PlayerManager player)
        {
            try
            {
                Principal principal = EnsurePrincipal();
                if (!f4MeetPlayed && !f4EndArmed && principal != null)
                {
                    if (!f4OfficeSaved)
                    {
                        f4OfficePos = principal.transform.position;
                        f4OfficeSaved = f4OfficePos.sqrMagnitude > 1f;
                    }
                    if (FlatDistance(player.transform.position, principal.transform.position) > 20f)
                    {
                        Vector3 meetPos = RandomNearCellPos(ec, player.transform.position, 5f, 8f);
                        TeleportNpc99(principal, meetPos);
                    }
                }
                if (!f4MeetPlayed && principal != null && !f4Vanished &&
                    FlatDistance(player.transform.position, principal.transform.position) < 6f)
                {
                    f4MeetPlayed = true;
                    float len = PlayVoice(ResPrincipalF4a);
                    if (len <= 0f)
                    {
                        len = 5f;
                    }
                    f4LeaveAt = Time.unscaledTime + len + 0.5f;
                    Notify99("Директор: К сожалению, Балди по неизвестной причине увезли в больницу, сегодня все уроки заменю я.",
                        "Principal: Unfortunately, Baldi was taken to the hospital for unknown reasons, I'll cover all the lessons today.");
                }
                if (f4LeaveAt > 0f && Time.unscaledTime >= f4LeaveAt && !f4EndArmed)
                {
                    f4LeaveAt = 0f;
                    if (principalRef != null && principalRef.gameObject != null)
                    {
                        principalRef.gameObject.SetActive(false);
                    }
                }
                if (!f4EndArmed && AllCollected99(ec))
                {
                    f4EndArmed = true;
                    if (principalRef != null && principalRef.gameObject != null)
                    {
                        principalRef.gameObject.SetActive(true);
                        if (f4OfficeSaved)
                        {
                            TeleportNpc99(principalRef, f4OfficePos);
                        }
                    }
                    SetElevators99(ec, ElevatorState.Closed);
                    Notify99("Директор зовёт тебя в свой кабинет...",
                        "The Principal is calling you to his office...");
                }
                if (f4EndArmed && !f4Vanished)
                {
                    SetElevators99(ec, ElevatorState.Closed);
                    if (principal != null &&
                        FlatDistance(player.transform.position, principal.transform.position) < 6f)
                    {
                        f4Vanished = true;
                        float len = PlayVoice(ResPrincipalF4b);
                        if (len <= 0f)
                        {
                            len = 6f;
                        }
                        f4AudioCutAt = Time.unscaledTime + len * 0.55f;
                    }
                }
                if (f4Vanished && f4UnlockAt > 0f && Time.unscaledTime >= f4UnlockAt)
                {
                    f4UnlockAt = 0f;
                    SetElevators99(ec, ElevatorState.OpenForExit);
                }
            }
            catch (Exception)
            {
            }
        }

        private static Vector3 RandomNearCellPos(EnvironmentController ec, Vector3 around,
            float minDist, float maxDist)
        {
            try
            {
                for (int i = 0; i < 16; i++)
                {
                    Cell c = ec.RandomCell(false, false, true);
                    if (c == null)
                    {
                        continue;
                    }
                    Vector3 p = c.CenterWorldPosition;
                    float d = FlatDistance(p, around);
                    if (d >= minDist && d <= maxDist)
                    {
                        return p;
                    }
                }
            }
            catch (Exception)
            {
            }
            return around;
        }

        private static void WanderTo(NPC npc, Vector3 target)
        {
            try
            {
                UnfreezeNpc(npc);
                if (npc != null && npc.Navigator != null)
                {
                    npc.Navigator.FindPath(target);
                }
            }
            catch (Exception)
            {
            }
        }

        private static void UpdateFloor6(EnvironmentController ec, PlayerManager player)
        {
            try
            {
                try { ec.SetAllLights(true); } catch (Exception) { }
                Vector3 pp = player.transform.position;
                if (!f6SpawnTried || f6Baldi == null || f6Playtime == null)
                {
                    f6SpawnTried = true;
                    if (f6Baldi == null)
                    {
                        Vector3 bp = RandomNearCellPos(ec, pp, 15f, 35f);
                        f6Baldi = CheatNullStyle.FindOrSpawnBaldi99(bp);
                        if (f6Baldi != null)
                        {
                            PrepareWanderer(f6Baldi);
                        }
                    }
                    if (f6Playtime == null)
                    {
                        Vector3 tp2 = RandomNearCellPos(ec, pp, 15f, 35f);
                        f6Playtime = CheatNullStyle.FindOrSpawnPlaytime99(tp2);
                        if (f6Playtime != null)
                        {
                            PrepareWanderer(f6Playtime);
                        }
                    }
                }
                if (f6Baldi != null)
                {
                    if (!f6Baldi.gameObject.activeSelf)
                    {
                        f6Baldi.gameObject.SetActive(true);
                    }
                    if (Time.unscaledTime >= f6BaldiWanderAt)
                    {
                        f6BaldiWanderAt = Time.unscaledTime + 6f;
                        WanderTo(f6Baldi, RandomNearCellPos(ec, pp, 20f, 60f));
                    }
                }
                if (f6Playtime != null)
                {
                    if (!f6Playtime.gameObject.activeSelf)
                    {
                        f6Playtime.gameObject.SetActive(true);
                    }
                    if (Time.unscaledTime >= f6PlaytimeWanderAt)
                    {
                        f6PlaytimeWanderAt = Time.unscaledTime + 6f;
                        WanderTo(f6Playtime, RandomNearCellPos(ec, pp, 20f, 60f));
                    }
                }
                if (!bloodySwapped)
                {
                    if (f6Baldi != null && !f6BaldiDialogDone &&
                        FlatDistance(pp, f6Baldi.transform.position) < 8f)
                    {
                        f6BaldiDialogDone = true;
                        PlayVoice(ResBaldiF6);
                        Notify99("Балди: Извини, что напугал, я просто подложил свою подделку.",
                            "Baldi: Sorry I scared you, I just planted my fake.");
                    }
                    if (f6Playtime != null && !f6PlaytimeDialogDone &&
                        FlatDistance(pp, f6Playtime.transform.position) < 8f)
                    {
                        f6PlaytimeDialogDone = true;
                        PlayVoice(ResPlaytimeF6);
                        Notify99("Playtime: Меня Балди сюда притащил, поэтому я здесь.",
                            "Playtime: Baldi dragged me here, that's why I'm here.");
                    }
                    bool done19 = false;
                    try
                    {
                        done19 = CheatFloors.SecretFound >= CheatFloors.SecretTarget &&
                            CheatFloors.SecretTarget > 0;
                    }
                    catch (Exception)
                    {
                    }
                    if (done19)
                    {
                        bloodySwapped = true;
                        countdownActive = true;
                        SwapBloodyBaldi();
                        SwapBloodyPlaytime();
                        SetClock99(ec, CountdownSeconds);
                        Notify99("01:00! Беги к лифту и нажми кнопку!",
                            "01:00! Run to the elevator and press the button!");
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private static bool f6BaldiDialogDone;
        private static bool f6PlaytimeDialogDone;

        private static void PrepareWanderer(NPC npc)
        {
            try
            {
                Behaviour bh = npc as Behaviour;
                if (bh != null && bh.enabled)
                {
                    bh.enabled = false;
                }
            }
            catch (Exception)
            {
            }
            UnfreezeNpc(npc);
        }

        private static void SwapBloodyBaldi()
        {
            try
            {
                if (f6Baldi == null)
                {
                    return;
                }
                SpriteRenderer[] renderers = f6Baldi.GetComponentsInChildren<SpriteRenderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    SpriteRenderer sr = renderers[i];
                    if (sr == null || sr.sprite == null)
                    {
                        continue;
                    }
                    Sprite bloody = MakeBloodySprite(sr.sprite);
                    if (bloody != null)
                    {
                        sr.sprite = bloody;
                    }
                    else
                    {
                        sr.color = new Color(1f, 0.55f, 0.55f, sr.color.a);
                    }
                }
                Animator[] anims = f6Baldi.GetComponentsInChildren<Animator>(true);
                for (int i = 0; i < anims.Length; i++)
                {
                    if (anims[i] != null)
                    {
                        anims[i].enabled = false;
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private static Sprite MakeBloodySprite(Sprite original)
        {
            try
            {
                if (original == null || original.texture == null)
                {
                    return null;
                }
                Texture2D src = original.texture;
                Texture2D tex = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
                tex.hideFlags = HideFlags.HideAndDontSave;
                Color32[] px = src.GetPixels32();
                if (px == null || px.Length != src.width * src.height)
                {
                    return null;
                }
                Color32 blood = new Color32(150, 8, 8, 255);
                Color32 darkBlood = new Color32(85, 4, 4, 255);
                Color32 black = new Color32(8, 8, 8, 255);
                for (int y = 0; y < src.height; y++)
                {
                    for (int x = 0; x < src.width; x++)
                    {
                        int idx = y * src.width + x;
                        Color32 c = px[idx];
                        if (c.a < 10)
                        {
                            continue;
                        }
                        uint h = (uint)(x * 374761393 + y * 668265263);
                        h = (h ^ (h >> 13)) * 1274126177u;
                        uint m = h % 29u;
                        if (m == 0u || m == 1u)
                        {
                            px[idx] = blood;
                        }
                        else if (m == 2u)
                        {
                            px[idx] = darkBlood;
                        }
                        else if (m == 7u && c.r > 180 && c.g > 140)
                        {
                            px[idx] = black;
                        }
                        else if ((m == 3u || m == 4u) && c.r > 120 && c.g > 90 && c.b < 140)
                        {
                            px[idx] = new Color32(190, 60, 60, c.a);
                        }
                    }
                }
                tex.SetPixels32(px);
                tex.Apply(false, false);
                return Sprite.Create(tex, original.rect, original.pivot,
                    original.pixelsPerUnit, 0, SpriteMeshType.FullRect, original.border);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void SwapBloodyPlaytime()
        {
            try
            {
                if (f6Playtime == null)
                {
                    return;
                }
                Sprite sprite = GetBloodyPlaytimeSprite();
                if (sprite == null)
                {
                    return;
                }
                SpriteRenderer[] renderers = f6Playtime.GetComponentsInChildren<SpriteRenderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null && renderers[i].sprite != null)
                    {
                        renderers[i].sprite = sprite;
                        renderers[i].color = Color.white;
                    }
                }
                Animator[] anims = f6Playtime.GetComponentsInChildren<Animator>(true);
                for (int i = 0; i < anims.Length; i++)
                {
                    if (anims[i] != null)
                    {
                        anims[i].enabled = false;
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        private static Sprite GetBloodyPlaytimeSprite()
        {
            if (bloodyPlaytimeSprite != null)
            {
                return bloodyPlaytimeSprite;
            }
            try
            {
                if (bloodyPlaytimeTexture == null)
                {
                    bloodyPlaytimeTexture = LoadPngBytesResource(ResBloodyPlaytime);
                }
                if (bloodyPlaytimeTexture == null)
                {
                    return null;
                }
                float ppu = bloodyPlaytimeTexture.height / 1.8f;
                bloodyPlaytimeSprite = Sprite.Create(bloodyPlaytimeTexture,
                    new Rect(0, 0, bloodyPlaytimeTexture.width, bloodyPlaytimeTexture.height),
                    new Vector2(0.5f, 0f), ppu);
            }
            catch (Exception)
            {
                return null;
            }
            return bloodyPlaytimeSprite;
        }

        private static void FailRunTimeout(EnvironmentController ec, PlayerManager player)
        {
            try
            {
                runFailed = true;
                countdownActive = false;
                EnsureLoaded();
                if (progress != null)
                {
                    progress.runActive = false;
                    progress.currentFloor = 1;
                    progress.completed = false;
                    SaveProgress();
                }
                Debug.LogError("[FunCheat 99 Style] Countdown expired at 00:00 - run failed, back to floor 1.");
                try { CheatNullStyle.Stop(); } catch (Exception) { }
                ResetRuntime();
                SceneManager.LoadScene("MainMenu");
            }
            catch (Exception)
            {
            }
        }

        private static void ResetRuntime()
        {
            DestroyCorpse();
            StopVoice();
            f6Baldi = null;
            f6Playtime = null;
            playtimeRef = null;
            baldiRef = null;
            principalRef = null;
        }

        private static void SpawnCorpse(EnvironmentController ec, PlayerManager player)
        {
            try
            {
                if (corpseObject != null)
                {
                    return;
                }
                Texture2D tex = corpseTexture;
                if (tex == null)
                {
                    tex = LoadPngBytesResource(ResBloodyBaldi);
                    corpseTexture = tex;
                }
                if (tex == null)
                {
                    return;
                }
                Vector3 pp = player.transform.position;
                Vector3 fwd = player.transform.forward;
                fwd.y = 0f;
                if (fwd.sqrMagnitude < 0.001f)
                {
                    fwd = Vector3.forward;
                }
                fwd.Normalize();
                float yaw = Quaternion.LookRotation(fwd, Vector3.up).eulerAngles.y;
                Vector3 corridorPos;
                if (CheatNullStyle.TryGetNearestCorridorPosition99(pp, out corridorPos))
                {
                    try
                    {
                        Cell corridorCell = ec.CellFromPosition(corridorPos);
                        if (corridorCell != null)
                        {
                            yaw = Quaternion.LookRotation(fwd, Vector3.up).eulerAngles.y;
                            GameObject corridorGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                            corridorGo.name = "OpenCodeCheats_Style99Corpse";
                            corridorGo.hideFlags = HideFlags.DontSave;
                            Collider corridorCol = corridorGo.GetComponent<Collider>();
                            if (corridorCol != null)
                            {
                                UnityEngine.Object.Destroy(corridorCol);
                            }
                            corridorGo.transform.position = new Vector3(corridorPos.x,
                                corridorCell.FloorWorldPosition.y + 0.045f, corridorPos.z);
                            corridorGo.transform.rotation = Quaternion.Euler(90f, yaw, 0f);
                            corridorGo.transform.localScale = new Vector3(4.2f, 2.8f, 1f);
                            Renderer corridorRen = corridorGo.GetComponent<Renderer>();
                            if (corridorRen == null)
                            {
                                UnityEngine.Object.Destroy(corridorGo);
                                return;
                            }
                            corridorRen.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                            corridorRen.receiveShadows = false;
                            Shader corridorShader = Shader.Find("Unlit/Transparent");
                            if (corridorShader == null)
                            {
                                corridorShader = Shader.Find("Sprites/Default");
                            }
                            if (corridorShader == null)
                            {
                                UnityEngine.Object.Destroy(corridorGo);
                                return;
                            }
                            corpseMaterial = new Material(corridorShader);
                            corpseMaterial.hideFlags = HideFlags.HideAndDontSave;
                            corpseMaterial.mainTexture = tex;
                            if (corpseMaterial.HasProperty("_Color"))
                            {
                                corpseMaterial.color = Color.white;
                            }
                            corridorRen.sharedMaterial = corpseMaterial;
                            corpseObject = corridorGo;
                            return;
                        }
                    }
                    catch (Exception)
                    {
                    }
                }
                float[] dists = new float[] { 6f, 5f, 7f, 4f, 8f };
                Vector3 spot = Vector3.zero;
                float floorY = pp.y;
                bool found = false;
                for (int i = 0; i < dists.Length && !found; i++)
                {
                    Vector3 p = pp + fwd * dists[i];
                    p.y = 0f;
                    Cell cell = null;
                    try { cell = ec.CellFromPosition(p); } catch (Exception) { }
                    if (cell != null)
                    {
                        spot = new Vector3(p.x, cell.FloorWorldPosition.y, p.z);
                        floorY = cell.FloorWorldPosition.y;
                        found = true;
                    }
                }
                if (!found)
                {
                    return;
                }
                Shader shader = Shader.Find("Unlit/Transparent");
                if (shader == null)
                {
                    shader = Shader.Find("Sprites/Default");
                }
                if (shader == null)
                {
                    return;
                }
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = "OpenCodeCheats_Style99Corpse";
                go.hideFlags = HideFlags.DontSave;
                Collider col = go.GetComponent<Collider>();
                if (col != null)
                {
                    UnityEngine.Object.Destroy(col);
                }
                go.transform.position = new Vector3(spot.x, floorY + 0.045f, spot.z);
                go.transform.rotation = Quaternion.Euler(90f, yaw, 0f);
                go.transform.localScale = new Vector3(4.2f, 2.8f, 1f);
                Renderer ren = go.GetComponent<Renderer>();
                if (ren == null)
                {
                    UnityEngine.Object.Destroy(go);
                    return;
                }
                ren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                ren.receiveShadows = false;
                corpseMaterial = new Material(shader);
                corpseMaterial.hideFlags = HideFlags.HideAndDontSave;
                corpseMaterial.mainTexture = tex;
                if (corpseMaterial.HasProperty("_Color"))
                {
                    corpseMaterial.color = Color.white;
                }
                ren.sharedMaterial = corpseMaterial;
                corpseObject = go;
            }
            catch (Exception)
            {
            }
        }

        private static void DestroyCorpse()
        {
            try
            {
                if (corpseObject != null)
                {
                    UnityEngine.Object.Destroy(corpseObject);
                }
            }
            catch (Exception)
            {
            }
            corpseObject = null;
            try
            {
                if (corpseMaterial != null)
                {
                    UnityEngine.Object.Destroy(corpseMaterial);
                }
            }
            catch (Exception)
            {
            }
            corpseMaterial = null;
        }

        private static void ShowErrorPlate()
        {
            errorPlateUntil = Time.unscaledTime + 4f;
        }

        private static void LogFakeTechnicalError()
        {
            try
            {
                Debug.LogError("NullReferenceException: Object reference not set to an instance of an object.\n  at Principal.Update () [0x00000] in <filename>:0\n  at (wrapper dynamic-method) UnityEngine.Object.SetActive (bool)\nMissingReferenceException: The object of type 'Principal' has been destroyed but you are still trying to access it.");
            }
            catch (Exception)
            {
            }
        }

        public static void DrawErrorPlate()
        {
            try
            {
                if (errorPlateUntil <= 0f || Time.unscaledTime >= errorPlateUntil)
                {
                    return;
                }
                float w = Mathf.Min(Screen.width * 0.62f, 640f);
                float h = 92f;
                Rect rect = new Rect((Screen.width - w) * 0.5f, 14f, w, h);
                GUI.Box(rect, "");
                GUI.Label(new Rect(rect.x + 10f, rect.y + 6f, rect.width - 20f, 22f),
                    "Baldi's Basics Plus - Error");
                GUI.Label(new Rect(rect.x + 10f, rect.y + 30f, rect.width - 20f, h - 36f),
                    "NullReferenceException: Object reference not set to an instance of an object.\n  at Principal.Update () [0x00000] in <filename>:0");
            }
            catch (Exception)
            {
            }
        }

        public static string AuditText99()
        {
            try
            {
                EnsureLoaded();
                string path = "";
                try { path = ProgressPath(); } catch (Exception) { }
                EnvironmentController auditEc = null;
                PlayerManager auditPlayer = null;
                try { auditEc = CheatState.Ec; auditPlayer = CheatState.Player; } catch (Exception) { }
                int remaining = -1;
                try { remaining = auditEc != null ? auditEc.RemainingTime : -1; } catch (Exception) { }
                string principalInfo = "null";
                string playtimeInfo = "null";
                string baldiInfo = "null";
                try
                {
                    if (principalRef != null && principalRef.gameObject != null)
                    {
                        principalInfo = principalRef.transform.position.ToString("F1") +
                            "/" + (auditPlayer != null
                                ? FlatDistance(auditPlayer.transform.position, principalRef.transform.position).ToString("F1")
                                : "-1");
                    }
                }
                catch (Exception)
                {
                }
                try
                {
                    Playtime auditPlaytime = playtimeRef != null ? playtimeRef : f6Playtime;
                    if (auditPlaytime != null && auditPlaytime.gameObject != null)
                    {
                        playtimeInfo = auditPlaytime.transform.position.ToString("F1") +
                            "/" + (auditPlayer != null
                                ? FlatDistance(auditPlayer.transform.position, auditPlaytime.transform.position).ToString("F1")
                                : "-1");
                    }
                }
                catch (Exception)
                {
                }
                try
                {
                    Baldi auditBaldi = baldiRef != null ? baldiRef : f6Baldi;
                    if (auditBaldi != null && auditBaldi.gameObject != null)
                    {
                        baldiInfo = auditBaldi.transform.position.ToString("F1") +
                            "/" + (auditPlayer != null
                                ? FlatDistance(auditPlayer.transform.position, auditBaldi.transform.position).ToString("F1")
                                : "-1");
                    }
                }
                catch (Exception)
                {
                }
                return "s99floor=" + floor
                    + ",s99unlocked=" + (progress != null && progress.unlocked ? "1" : "0")
                    + ",s99path=" + path
                    + ",s99countdown=" + (countdownActive ? "1" : "0")
                    + ",s99bloody=" + (bloodySwapped ? "1" : "0")
                    + ",s99f1gate=" + (f1Gate ? "1" : "0")
                    + ",s99f4vanished=" + (f4Vanished ? "1" : "0")
                    + ",s99remaining=" + remaining
                    + ",s99principal=" + principalInfo
                    + ",s99playtime=" + playtimeInfo
                    + ",s99baldi=" + baldiInfo
                    + ",s99f2meet=" + (f2MeetPlayed ? "1" : "0")
                    + ",s99f2follow=" + (f2Follow ? "1" : "0")
                    + ",s99f3hello=" + (f3HelloPlayed ? "1" : "0")
                    + ",s99f3gone=" + (f3BaldiGone ? "1" : "0")
                    + ",s99f4meet=" + (f4MeetPlayed ? "1" : "0")
                    + ",s99clips=" + clips.Count;
            }
            catch (Exception)
            {
                return "s99err=1";
            }
        }

        private static void Notify99(string ru, string en)
        {
            try
            {
                CheatUI.Notify(CheatLoc.IsRussian ? ru : en, CheatUI.Warning);
            }
            catch (Exception)
            {
            }
        }

        private static void EnsureVoiceSource()
        {
            if (voiceSource != null)
            {
                return;
            }
            try
            {
                GameObject go = new GameObject("OpenCodeCheats_Style99Voice");
                go.hideFlags = HideFlags.HideAndDontSave;
                UnityEngine.Object.DontDestroyOnLoad(go);
                voiceSource = go.AddComponent<AudioSource>();
                voiceSource.spatialBlend = 0f;
                voiceSource.ignoreListenerPause = true;
            }
            catch (Exception)
            {
            }
        }

        private static void StopVoice()
        {
            try
            {
                if (voiceSource != null && voiceSource.isPlaying)
                {
                    voiceSource.Stop();
                }
            }
            catch (Exception)
            {
            }
        }

        private static float PlayVoice(string resource)
        {
            try
            {
                AudioClip clip = LoadClip(resource);
                if (clip == null)
                {
                    return 0f;
                }
                EnsureVoiceSource();
                if (voiceSource == null)
                {
                    return clip.length;
                }
                voiceSource.clip = clip;
                voiceSource.Play();
                return clip.length;
            }
            catch (Exception)
            {
                return 0f;
            }
        }

        private static AudioClip LoadClip(string resource)
        {
            AudioClip cached;
            if (clips.TryGetValue(resource, out cached))
            {
                return cached;
            }
            AudioClip clip = null;
            try
            {
                byte[] data = ReadResourceBytes(resource);
                if (data != null && data.Length > 2 && data[0] == 0x1f && data[1] == 0x8b)
                {
                    data = Gunzip(data);
                }
                if (data != null)
                {
                    clip = ParseWav(data, resource);
                }
            }
            catch (Exception)
            {
                clip = null;
            }
            clips[resource] = clip;
            float len = clip == null ? 0f : clip.length;
            clipLengths[resource] = len;
            return clip;
        }

        private static byte[] ReadResourceBytes(string resource)
        {
            try
            {
                string fileName = resource;
                if (fileName.StartsWith("OpenCodeCheats."))
                {
                    fileName = fileName.Substring("OpenCodeCheats.".Length);
                }
                string externalPath = Path.Combine(Paths.PluginPath, "FunCheat", "Style99Assets", fileName);
                if (File.Exists(externalPath))
                {
                    return File.ReadAllBytes(externalPath);
                }
            }
            catch (Exception)
            {
            }
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                Stream stream = asm.GetManifestResourceStream(resource);
                if (stream == null)
                {
                    string[] names = asm.GetManifestResourceNames();
                    string suffix = resource.Substring(resource.LastIndexOf('.') + 1);
                    for (int i = 0; i < names.Length; i++)
                    {
                        if (names[i].EndsWith(suffix, StringComparison.OrdinalIgnoreCase) &&
                            names[i].IndexOf("Style99", StringComparison.OrdinalIgnoreCase) >= 0)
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
                using (stream)
                {
                    byte[] data = new byte[stream.Length];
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
                    return data;
                }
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

        private static AudioClip ParseWav(byte[] data, string name)
        {
            try
            {
                if (data.Length < 44 || Encoding.ASCII.GetString(data, 0, 4) != "RIFF")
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
                        bits = BitConverter.ToUInt16(data, pos + 14);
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
                AudioClip clip = AudioClip.Create(name, frameCount, channels, sampleRate, false);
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
                        sbyte value = offset < data.Length ? (sbyte)data[offset] : (sbyte)0;
                        samples[i] = value / 128f;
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

        private static Texture2D LoadPngBytesResource(string resource)
        {
            try
            {
                byte[] data = ReadResourceBytes(resource);
                if (data == null)
                {
                    return null;
                }
                Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.hideFlags = HideFlags.HideAndDontSave;
                if (!tex.LoadImage(data))
                {
                    UnityEngine.Object.Destroy(tex);
                    return null;
                }
                tex.filterMode = FilterMode.Point;
                tex.wrapMode = TextureWrapMode.Clamp;
                return tex;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
