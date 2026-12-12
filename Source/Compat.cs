using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace OpenCodeCheats
{
    // Version-tolerant bootstrap: game types and methods are found by name at
    // runtime. If a target is missing, only that feature is disabled.
    internal static class Compat
    {
        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static |
                                         BindingFlags.Public | BindingFlags.NonPublic;

        private static readonly Dictionary<string, Type> TypeCache = new Dictionary<string, Type>();
        private static readonly Dictionary<string, FieldInfo> FieldCache = new Dictionary<string, FieldInfo>();
        private static readonly Dictionary<string, PropertyInfo> PropertyCache = new Dictionary<string, PropertyInfo>();
        private static readonly List<string> Unavailable = new List<string>();

        public static string GameVersion = "?";
        public static bool VersionSupported = true;
        public static bool Initialized;

        public static void Init()
        {
            if (Initialized) return;
            Initialized = true;

            GameVersion = Application.version;
            int major;
            int minor;
            if (TryVersion(GameVersion, out major, out minor))
            {
                VersionSupported = major > 0 || (major == 0 && minor >= 14);
            }
            else
            {
                // РќРµРёР·РІРµСЃС‚РЅР°СЏ РІРµСЂСЃРёСЏ РЅРµ Р±Р»РѕРєРёСЂСѓРµС‚ Р·Р°РіСЂСѓР·РєСѓ: СЃРѕРѕР±С‰Р°РµРј С‚РѕР»СЊРєРѕ РІ Р»РѕРіРµ.
                VersionSupported = true;
            }
        }

        private static bool TryVersion(string text, out int major, out int minor)
        {
            major = 0;
            minor = 0;
            if (string.IsNullOrEmpty(text)) return false;
            string[] parts = text.Split('.');
            if (parts.Length < 2) return false;
            if (!int.TryParse(parts[0], out major)) return false;
            if (!int.TryParse(parts[1], out minor)) return false;
            return true;
        }

        public static Type ResolveType(params string[] names)
        {
            for (int n = 0; n < names.Length; n++)
            {
                string key = names[n];
                if (string.IsNullOrEmpty(key)) continue;

                Type cached;
                if (TypeCache.TryGetValue(key, out cached) && cached != null) return cached;

                foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    Type[] types;
                    try
                    {
                        types = asm.GetTypes();
                    }
                    catch (ReflectionTypeLoadException ex)
                    {
                        types = ex.Types;
                    }
                    catch (Exception)
                    {
                        continue;
                    }

                    if (types == null) continue;
                    for (int i = 0; i < types.Length; i++)
                    {
                        Type t = types[i];
                        if (t == null) continue;
                        if (string.Equals(t.FullName, key, StringComparison.Ordinal) ||
                            string.Equals(t.Name, key, StringComparison.Ordinal))
                        {
                            TypeCache[key] = t;
                            return t;
                        }
                    }
                }
            }
            return null;
        }

        public static MethodInfo ResolveMethod(Type target, string name, Type[] signature)
        {
            if (target == null || string.IsNullOrEmpty(name)) return null;

            if (signature != null)
            {
                bool hasNull = false;
                for (int i = 0; i < signature.Length; i++)
                {
                    if (signature[i] == null) { hasNull = true; break; }
                }
                if (!hasNull)
                {
                    MethodInfo exact = target.GetMethod(name, Any, null, signature, null);
                    if (exact != null) return exact;
                }
            }

            MethodInfo[] methods = target.GetMethods(Any);
            MethodInfo best = null;
            int bestScore = -1;
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo m = methods[i];
                if (!string.Equals(m.Name, name, StringComparison.Ordinal)) continue;
                if (signature == null)
                {
                    best = m;
                    break;
                }

                ParameterInfo[] p = m.GetParameters();
                if (p.Length != signature.Length) continue;

                int score = 0;
                for (int j = 0; j < p.Length; j++)
                {
                    if (signature[j] == null) continue;
                    if (p[j].ParameterType == signature[j]) score += 2;
                    else if (signature[j].IsAssignableFrom(p[j].ParameterType)) score += 1;
                    else if (p[j].ParameterType.IsAssignableFrom(signature[j])) score += 1;
                    else score -= 2;
                }
                if (score > bestScore)
                {
                    best = m;
                    bestScore = score;
                }
            }
            if (best != null && signature != null && bestScore < signature.Length * 2) return null;
            return best;
        }

         public static FieldInfo ResolveField(Type target, string name, BindingFlags flags)
         {
             if (target == null || string.IsNullOrEmpty(name)) return null;
             string key = (target.FullName ?? target.Name) + "|" + name + "|" + ((int)flags).ToString();
             FieldInfo cached;
             if (FieldCache.TryGetValue(key, out cached)) return cached;
             FieldInfo field = target.GetField(name, flags);
             FieldCache[key] = field;
             return field;
         }

         public static PropertyInfo ResolveProperty(Type target, string name, BindingFlags flags)
         {
             if (target == null || string.IsNullOrEmpty(name)) return null;
             string key = (target.FullName ?? target.Name) + "|" + name + "|" + ((int)flags).ToString();
             PropertyInfo cached;
             if (PropertyCache.TryGetValue(key, out cached)) return cached;
             PropertyInfo property = target.GetProperty(name, flags);
             PropertyCache[key] = property;
             return property;
         }
        public static void InstallPatches(Harmony harmony)
        {
            Init();
            Unavailable.Clear();

            Type playerMovement = ResolveType("PlayerMovement");
            TryPatch(harmony, playerMovement, "Update", "PrefixSkipMenu", null, NoArgs, "PlayerMovement.Update");

            Type itemManager = ResolveType("ItemManager");
            TryPatch(harmony, itemManager, "Update", "PrefixSkipMenuOnly", null, NoArgs, "ItemManager.Update");
            // Базовая игра бросает NullReferenceException в ItemManager.Update при
            // смене сцены (переход в лифт-питстоп). Ошибка кратковременная и
            // безвредная, но засоряет экран и лог - подавляем её финализатором.
            TryPatchFinalizer(harmony, itemManager, "Update", "FinalizerItemUpdate",
                NoArgs, "ItemManager.Update(finalizer)");
            TryPatch(harmony, itemManager, "RemoveItem", "PrefixInfiniteItems", null,
                new Type[] { typeof(int) }, "ItemManager.RemoveItem");

            Type playerClick = ResolveType("PlayerClick");
            TryPatch(harmony, playerClick, "Update", "PrefixSkipClick", null, NoArgs, "PlayerClick.Update");

            Type playerManager = ResolveType("PlayerManager");

            // Р‘РµСЃСЃРјРµСЂС‚РёРµ РґРµР№СЃС‚РІСѓРµС‚ С‚РѕР»СЊРєРѕ РЅР° РїРѕРёРјРєСѓ Р‘Р°Р»РґРё. Р”РёСЂРµРєС‚РѕСЂ, РїРѕР·РґРЅРёРµ
            // СѓС‡РёС‚РµР»СЏ, Playtime Рё РЅР°СЂСѓС€РµРЅРёСЏ РїСЂР°РІРёР» СЂР°Р±РѕС‚Р°СЋС‚ РѕР±С‹С‡РЅС‹Рј РѕР±СЂР°Р·РѕРј.
            Type baldi = ResolveType("Baldi");
            TryPatch(harmony, baldi, "CaughtPlayer", "PrefixGodMode", null,
                new Type[] { playerManager }, "Baldi.CaughtPlayer");

            Type randomEvent = ResolveType("RandomEvent");
            Type environment = ResolveType("EnvironmentController");
            if (randomEvent != null && environment != null)
            {
                Type[][] eventSignatures = new Type[][]
                {
                    new Type[] { randomEvent, typeof(float), typeof(bool) },
                    new Type[] { randomEvent, typeof(float) }
                };
                MethodInfo eventTimer = null;
                for (int i = 0; i < eventSignatures.Length; i++)
                {
                    eventTimer = ResolveMethod(environment, "EventTimer", eventSignatures[i]);
                    if (eventTimer != null) break;
                }
                if (eventTimer != null)
                {
                    TryPatchMethod(harmony, eventTimer, "EventTimerPrefix", "EventTimerPostfix",
                        "EnvironmentController.EventTimer");
                }
                else
                {
                    Unavailable.Add("EnvironmentController.EventTimer");
                }
            }
            else
            {
                Unavailable.Add("EnvironmentController.EventTimer");
            }

            if (environment != null)
            {
                TryPatch(harmony, environment, "SpawnNPCs", "PrefixSecretFloorSpawn", null,
                    NoArgs, "EnvironmentController.SpawnNPCs");
                TryPatch(harmony, environment, "SetAllLights", null, "PostfixAllLights",
                    new Type[] { typeof(bool) }, "EnvironmentController.SetAllLights");
            }

            TryPatch(harmony, typeof(BaseGameManager), "FinishLevel", null, "PostfixFinishLevel",
                NoArgs, "BaseGameManager.FinishLevel");

            Type menuButton = ResolveType("MenuButton");
            TryPatch(harmony, menuButton, "Press", "PrefixMainNewPress", null,
                NoArgs, "MenuButton.Press");
            Type standardMenuButton = ResolveType("StandardMenuButton");
            TryPatch(harmony, standardMenuButton, "Press", "PrefixMainNewPress", null,
                NoArgs, "StandardMenuButton.Press");

            Type roomController = ResolveType("RoomController");
            if (roomController != null)
            {
                TryPatch(harmony, roomController, "SetPower", null, "PostfixSchoolPower",
                    new Type[] { typeof(bool) }, "RoomController.SetPower");
            }

            // Только на F6 блокируем штатную фоновую музыку; остальные звуки,
            // включая реплики персонажей, не затрагиваются.
            Type musicManager = ResolveType("MusicManager");
            if (musicManager != null)
            {
                TryPatch(harmony, musicManager, "PlayMidi", "PrefixNoVanillaMusic", null,
                    new Type[] { typeof(string), typeof(bool) }, "MusicManager.PlayMidi(string,bool)");
                TryPatch(harmony, musicManager, "PlayMidi", "PrefixNoVanillaMusic", null,
                    new Type[] { typeof(string), typeof(float), typeof(bool) }, "MusicManager.PlayMidi(string,float,bool)");
                TryPatch(harmony, musicManager, "QueueFile", "PrefixNoVanillaMusic", null,
                    new Type[] { ResolveType("LoopingSoundObject"), typeof(bool) }, "MusicManager.QueueFile");
                TryPatch(harmony, musicManager, "StartFileQueue", "PrefixNoVanillaMusic", null,
                    NoArgs, "MusicManager.StartFileQueue");
                TryPatch(harmony, musicManager, "Update", null, "PostfixSilenceVanillaMusic",
                    NoArgs, "MusicManager.Update(music guard)");
            }

        }

        private static readonly Type[] NoArgs = new Type[0];

        private static void TryPatch(Harmony harmony, Type target, string methodName,
            string prefix, string postfix, Type[] signature, string label)
        {
            MethodInfo method = ResolveMethod(target, methodName, signature);
            if (method == null)
            {
                Unavailable.Add(label);
                return;
            }
            TryPatchMethod(harmony, method, prefix, postfix, label);
        }

        private static void TryPatchFinalizer(Harmony harmony, Type target, string methodName,
            string finalizer, Type[] signature, string label)
        {
            MethodInfo method = ResolveMethod(target, methodName, signature);
            if (method == null)
            {
                Unavailable.Add(label);
                return;
            }
            try
            {
                MethodInfo finMethod = finalizer == null ? null : typeof(CheatPatches).GetMethod(finalizer, Any);
                if (finalizer != null && finMethod == null)
                {
                    throw new MissingMethodException("CheatPatches." + finalizer);
                }
                HarmonyMethod fin = finMethod == null ? null : new HarmonyMethod(finMethod);
                // Шесть аргументов, чтобы взять новый overload (5-аргументный помечен obsolete).
                harmony.Patch(method, null, null, null, fin, null);
            }
            catch (Exception ex)
            {
                Unavailable.Add(label);
                Debug.LogWarning("Compat patch warning " + label + ": " + ex.Message);
            }
        }

        private static void TryPatchMethod(Harmony harmony, MethodInfo method,
            string prefix, string postfix, string label)
        {
            try
            {
                MethodInfo preMethod = prefix == null ? null : typeof(CheatPatches).GetMethod(prefix, Any);
                MethodInfo postMethod = postfix == null ? null : typeof(CheatPatches).GetMethod(postfix, Any);
                if (prefix != null && preMethod == null) throw new MissingMethodException("CheatPatches." + prefix);
                if (postfix != null && postMethod == null) throw new MissingMethodException("CheatPatches." + postfix);

                HarmonyMethod pre = preMethod == null ? null : new HarmonyMethod(preMethod);
                HarmonyMethod post = postMethod == null ? null : new HarmonyMethod(postMethod);
                harmony.Patch(method, pre, post);
            }
            catch (Exception ex)
            {
                Unavailable.Add(label);
                Debug.LogWarning("Compat patch warning " + label + ": " + ex.Message);
            }
        }

         public static string[] GetUnavailable()
         {
             return Unavailable.ToArray();
         }


        public static string Report()
        {
            string report = "BBP " + GameVersion + (VersionSupported ? "" : " (unsupported)");
            if (Unavailable.Count == 0) return report;
            return report + " | no patch: " + string.Join(", ", Unavailable.ToArray());
        }
    }
}
