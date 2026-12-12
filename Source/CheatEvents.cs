using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace OpenCodeCheats
{
    internal static class CheatEvents
    {
        private const BindingFlags InstancePrivate = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly Dictionary<RandomEvent, IEnumerator> Timers = new Dictionary<RandomEvent, IEnumerator>();
        private static readonly Dictionary<RandomEventType, RandomEvent> PrefabCache = new Dictionary<RandomEventType, RandomEvent>();

        public class EventInfo
        {
            public RandomEventType Type;
            public bool Active;
            public bool Available;
            public float Scheduled;
            public bool IsNullStyle;
            public string CustomName;
        }

        public static string EventName(RandomEventType type)
        {
            switch (type)
            {
                case RandomEventType.Flood: return "Наводнение";
                case RandomEventType.Fog: return "Туман";
                case RandomEventType.Snap: return "Щёлчок (линейка)";
                case RandomEventType.Lockdown: return "Локаут";
                case RandomEventType.MysteryRoom: return "Тайная комната";
                case RandomEventType.Party: return "Вечеринка";
                case RandomEventType.Gravity: return "Гравитация";
                case RandomEventType.TimeOut: return "Вне времени";
                case RandomEventType.BalderDash: return "Balder Dash";
                case RandomEventType.StudentShuffle: return "Перемешка учеников";
                default: return type.ToString();
            }
        }

        // Harmony-патч EventTimer запоминает корутину, чтобы принудительный
        // запуск мог отменить родной таймер и не получить дубль события.
        public static void RegisterTimer(RandomEvent ev, IEnumerator routine)
        {
            if (ev == null || routine == null)
            {
                return;
            }
            IEnumerator old;
            if (Timers.TryGetValue(ev, out old) && old != null)
            {
                StopTrackedRoutine(ev, old);
            }
            Timers[ev] = routine;
        }

        private static void StopTrackedRoutine(RandomEvent ev, IEnumerator routine)
        {
            EnvironmentController ec = CheatState.Ec;
            if (ec != null)
            {
                ec.StopCoroutine(routine);
            }
            ev.StopCoroutine(routine);
        }

        public static void ClearTimers()
        {
            foreach (KeyValuePair<RandomEvent, IEnumerator> pair in Timers)
            {
                if (pair.Key != null && pair.Value != null)
                {
                    StopTrackedRoutine(pair.Key, pair.Value);
                }
            }
            Timers.Clear();
            PrefabCache.Clear();
        }

        private static List<RandomEvent> GetEventList(EnvironmentController ec, string fieldName)
        {
            if (ec == null)
            {
                return null;
            }
            Type ecType = Compat.ResolveType("EnvironmentController");
            FieldInfo field = ecType == null ? null : Compat.ResolveField(ecType, fieldName, InstancePrivate);
            return field == null ? null : field.GetValue(ec) as List<RandomEvent>;
        }

        private static List<float> GetTimeList(EnvironmentController ec)
        {
            if (ec == null)
            {
                return null;
            }
            Type ecType = Compat.ResolveType("EnvironmentController");
            FieldInfo field = ecType == null ? null : Compat.ResolveField(ecType, "eventTimes", InstancePrivate);
            return field == null ? null : field.GetValue(ec) as List<float>;
        }

        private static object ReadMember(object target, string name)
        {
            if (target == null)
            {
                return null;
            }
            Type t = target.GetType();
            FieldInfo f = Compat.ResolveField(t, name, InstancePrivate | BindingFlags.Public);
            if (f != null)
            {
                return f.GetValue(target);
            }
            PropertyInfo p = Compat.ResolveProperty(t, name, InstancePrivate | BindingFlags.Public);
            return p == null ? null : p.GetValue(target, null);
        }

        // MTM101BaldAPI установлен вместе с Logus, но мы не добавляем на него
        // жёсткую зависимость — читаем реестр через рефлексию.
        private static object GetEventStorage()
        {
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                AssemblyName name = asm.GetName();
                if (name.Name != "MTM101BaldAPI")
                {
                    continue;
                }
                Type api = asm.GetType("MTM101BaldiDevAPI");
                if (api == null)
                {
                    api = asm.GetType("MTM101BaldAPI.MTM101BaldiDevAPI");
                }
                if (api == null)
                {
                    continue;
                }
                FieldInfo f = Compat.ResolveField(api, "randomEventStorage", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null)
                {
                    return f.GetValue(null);
                }
                PropertyInfo p = Compat.ResolveProperty(api, "randomEventStorage", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (p != null)
                {
                    return p.GetValue(null, null);
                }
            }
            return null;
        }

        private static RandomEvent FindPrefabInStorage(RandomEventType type)
        {
            object storage = GetEventStorage();
            if (storage == null)
            {
                return null;
            }
            MethodInfo all = storage.GetType().GetMethod("All", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (all == null)
            {
                return null;
            }
            try
            {
                object result = all.Invoke(storage, null);
                IEnumerable items = result as IEnumerable;
                if (items == null)
                {
                    return null;
                }
                foreach (object item in items)
                {
                    object storedType = ReadMember(item, "type");
                    if (storedType is RandomEventType && (RandomEventType)storedType == type)
                    {
                        return ReadMember(item, "value") as RandomEvent;
                    }
                }
            }
            catch (Exception)
            {
            }
            return null;
        }

        public static RandomEvent FindPrefab(RandomEventType type)
        {
            RandomEvent cached;
            if (PrefabCache.TryGetValue(type, out cached) && cached != null)
            {
                return cached;
            }

            RandomEvent prefab = null;
            BaseGameManager gm = Singleton<BaseGameManager>.Instance;
            if (gm != null && gm.levelObject != null)
            {
                List<WeightedRandomEvent> weighted = gm.levelObject.randomEvents;
                if (weighted != null)
                {
                    for (int i = 0; i < weighted.Count; i++)
                    {
                        if (weighted[i] != null && weighted[i].selection != null && weighted[i].selection.Type == type)
                        {
                            prefab = weighted[i].selection;
                            break;
                        }
                    }
                }
                if (prefab == null && gm.levelObject.timeOutEvent != null && gm.levelObject.timeOutEvent.Type == type)
                {
                    prefab = gm.levelObject.timeOutEvent;
                }
            }

            if (prefab == null)
            {
                prefab = FindPrefabInStorage(type);
            }

            if (prefab == null)
            {
                // Последний резерв: все загруженные в память prefab'ы событий.
                RandomEvent[] loaded = Resources.FindObjectsOfTypeAll<RandomEvent>();
                for (int i = 0; i < loaded.Length; i++)
                {
                    if (loaded[i] != null && loaded[i].Type == type)
                    {
                        prefab = loaded[i];
                        break;
                    }
                }
            }

            if (prefab != null)
            {
                PrefabCache[type] = prefab;
            }
            return prefab;
        }

        public static List<EventInfo> GetEvents()
        {
            List<EventInfo> result = new List<EventInfo>();
            EnvironmentController ec = CheatState.Ec;
            if (ec == null)
            {
                return result;
            }

            List<RandomEvent> all = GetEventList(ec, "events");
            List<float> times = GetTimeList(ec);
            List<RandomEventType> current = ec.CurrentEventTypes;

            if (all != null)
            {
                for (int i = 0; i < all.Count; i++)
                {
                    RandomEvent ev = all[i];
                    if (ev == null)
                    {
                        continue;
                    }
                    EventInfo info = new EventInfo();
                    info.Type = ev.Type;
                    info.Available = FindPrefab(ev.Type) != null;
                    info.Active = ev.Active;
                    info.Scheduled = times != null && i < times.Count ? times[i] : -1f;
                    result.Add(info);
                }
            }

            if (current != null)
            {
                for (int i = 0; i < current.Count; i++)
                {
                    bool found = false;
                    for (int j = 0; j < result.Count; j++)
                    {
                        if (result[j].Type == current[i])
                        {
                            result[j].Active = true;
                            result[j].Available = true;
                            found = true;
                        }
                    }
                    if (!found)
                    {
                        EventInfo info = new EventInfo();
                        info.Type = current[i];
                        info.Available = true;
                        info.Active = true;
                        info.Scheduled = -1f;
                        result.Add(info);
                    }
                }
            }

            foreach (RandomEventType type in Enum.GetValues(typeof(RandomEventType)))
            {
                bool found = false;
                for (int i = 0; i < result.Count; i++)
                {
                    if (result[i].Type == type)
                    {
                        found = true;
                        break;
                    }
                }
                if (!found)
                {
                    EventInfo info = new EventInfo();
                    info.Type = type;
                    info.Available = FindPrefab(type) != null;
                    info.Active = false;
                    info.Scheduled = -1f;
                    result.Add(info);
                }
            }

            // Null Style больше не событие: это отдельный режим из главного меню.
            return result;
        }

        public static int ActiveCount()
        {
            EnvironmentController ec = CheatState.Ec;
            return ec == null || ec.CurrentEventTypes == null ? 0 : ec.CurrentEventTypes.Count;
        }

        private static RandomEvent PrepareInstance(RandomEventType type)
        {
            EnvironmentController ec = CheatState.Ec;
            if (ec == null)
            {
                return null;
            }

            // Сначала берём уже проинициализированный игрой инстанс с этого уровня.
            List<RandomEvent> all = GetEventList(ec, "events");
            if (all != null)
            {
                for (int i = 0; i < all.Count; i++)
                {
                    if (all[i] != null && all[i].Type == type && !all[i].Active)
                    {
                        return all[i];
                    }
                }
            }

            RandomEvent prefab = FindPrefab(type);
            if (prefab == null)
            {
                return null;
            }

            RandomEvent made = UnityEngine.Object.Instantiate<RandomEvent>(prefab, ec.transform);
            made.name = "OpenCodeCheats_Event_" + type;
            int seed = Seed();
            made.Initialize(ec, new System.Random(seed ^ ((int)type + 1)));
            made.SetEventTime(new System.Random(seed ^ (((int)type + 1) * 397)));

            // Некоторые события создают объекты уровня на этапе генерации.
            if (type == RandomEventType.Lockdown)
            {
                made.AfterUpdateSetup(new System.Random(seed ^ 12345));
            }
            else if (type == RandomEventType.MysteryRoom)
            {
                made.PremadeSetup();
                if (ReadMember(made, "room") != null)
                {
                    made.AfterUpdateSetup(new System.Random(seed ^ 54321));
                }
            }
            return made;
        }

        private static bool IsEventActive(RandomEventType type)
        {
            EnvironmentController ec = CheatState.Ec;
            if (ec == null)
            {
                return false;
            }
            if (ec.CurrentEventTypes != null && ec.CurrentEventTypes.Contains(type))
            {
                return true;
            }
            List<RandomEvent> all = GetEventList(ec, "events");
            if (all == null)
            {
                return false;
            }
            for (int i = 0; i < all.Count; i++)
            {
                RandomEvent ev = all[i];
                if (ev != null && ev.Type == type && ev.Active)
                {
                    return true;
                }
            }
            return false;
        }

        public static void StartEvent(RandomEventType type)
        {
            EnvironmentController ec = CheatState.Ec;
            if (ec == null)
            {
                CheatUI.Notify("Нет активного уровня", CheatUI.Danger);
                return;
            }

            if (IsEventActive(type))
            {
                CheatUI.Notify("Уже активно: " + EventName(type), CheatUI.Warning);
                return;
            }

            RandomEvent target = PrepareInstance(type);
            if (target == null)
            {
                CheatUI.Notify("Не найден префаб события: " + EventName(type), CheatUI.Danger);
                return;
            }
            if (target.Active || (ec.CurrentEventTypes != null && ec.CurrentEventTypes.Contains(type)))
            {
                CheatUI.Notify("Уже активно: " + EventName(type), CheatUI.Warning);
                return;
            }

            Type ecType = Compat.ResolveType("EnvironmentController");
            Type evType = Compat.ResolveType("RandomEvent");
            MethodInfo timerMethod = Compat.ResolveMethod(ecType, "EventTimer",
                new Type[] { evType, typeof(float), typeof(bool) });
            if (timerMethod == null)
            {
                timerMethod = Compat.ResolveMethod(ecType, "EventTimer", null);
            }
            if (timerMethod == null)
            {
                CheatUI.Notify("Не найден таймер событий игры", CheatUI.Danger);
                return;
            }

            try
            {
                IEnumerator oldTimer;
                if (Timers.TryGetValue(target, out oldTimer) && oldTimer != null)
                {
                    ec.StopCoroutine(oldTimer);
                }
                Timers.Remove(target);

                CheatState.ForceEventInProgress = true;
                object result = timerMethod.Invoke(ec,
                    new object[] { target, 3f, type == RandomEventType.TimeOut });
                IEnumerator routine = result as IEnumerator;
                if (routine != null)
                {
                    ec.StartCoroutine(routine);
                }
                CheatUI.Notify("Запущено: " + EventName(type) + " (объявление ~3 с)", CheatUI.Success);
            }
            catch (Exception ex)
            {
                CheatUI.Notify("Ошибка запуска: " + ex.Message, CheatUI.Danger);
            }
            finally
            {
                CheatState.ForceEventInProgress = false;
            }
        }

        public static void StartNextEvent()
        {
            List<EventInfo> list = GetEvents();
            EventInfo next = null;
            for (int i = 0; i < list.Count; i++)
            {
                EventInfo info = list[i];
                if (info.Active || !info.Available || info.Scheduled < 0f)
                {
                    continue;
                }
                if (next == null || info.Scheduled < next.Scheduled)
                {
                    next = info;
                }
            }
            if (next == null)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    if (!list[i].Active && list[i].Available)
                    {
                        next = list[i];
                        break;
                    }
                }
            }
            if (next == null)
            {
                CheatUI.Notify("Нет доступных событий", CheatUI.Warning);
                return;
            }
            StartEvent(next.Type);
        }

        public static void StopEvent(RandomEventType type)
        {
            EnvironmentController ec = CheatState.Ec;
            if (ec == null)
            {
                return;
            }
            RandomEvent ev = ec.GetEvent(type);
            if (ev == null)
            {
                CheatUI.Notify("Событие не активно: " + EventName(type), CheatUI.Warning);
                return;
            }
            if (StopEventInternal(ev))
            {
                CheatUI.Notify("Завершено: " + EventName(type), CheatUI.Success);
            }
        }

        private static void ForceDeactivate(RandomEvent ev)
        {
            Type eventType = Compat.ResolveType("RandomEvent");
            FieldInfo activeField = eventType == null ? null : Compat.ResolveField(eventType, "active", InstancePrivate);
            if (activeField != null)
            {
                activeField.SetValue(ev, false);
            }
            if (!ev.Active)
            {
                return;
            }
            PropertyInfo activeProp = eventType == null ? null : Compat.ResolveProperty(eventType, "active",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            MethodInfo setter = activeProp == null ? null : activeProp.GetSetMethod(true);
            if (setter != null)
            {
                setter.Invoke(ev, new object[] { false });
            }
        }

        private static bool StopEventInternal(RandomEvent ev)
        {
            if (ev == null)
            {
                return false;
            }
            try
            {
                EnvironmentController ec = CheatState.Ec;
                Type eventType = Compat.ResolveType("RandomEvent");
                FieldInfo timerField = eventType == null ? null : Compat.ResolveField(eventType, "eventTimer", InstancePrivate);
                IEnumerator timer = timerField == null ? null : timerField.GetValue(ev) as IEnumerator;
                if (timer != null)
                {
                    // RandomEvent.Begin() запускает eventTimer на самом событии.
                    ev.StopCoroutine(timer);
                    Timers.Remove(ev);
                }
                else
                {
                    // Если поле переименовали, всё равно глушим корутины события.
                    ev.StopAllCoroutines();
                    Timers.Remove(ev);
                }

                if (ev is TimeOut)
                {
                    // TimeOut.End() пустой — откатываем вручную.
                    ForceDeactivate(ev);
                    if (ec != null)
                    {
                        ec.EventOver(ev);
                        Type ecType = Compat.ResolveType("EnvironmentController");
                        PropertyInfo flag = ecType == null ? null : Compat.ResolveProperty(ecType, "timeOut",
                            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                        if (flag != null && flag.GetSetMethod(true) != null)
                        {
                            flag.SetValue(ec, false, null);
                        }
                    }
                    try
                    {
                        Singleton<MusicManager>.Instance.PlayMidi("school", true);
                    }
                    catch (Exception)
                    {
                    }
                }
                else
                {
                    ev.End();
                }
                return true;
            }
            catch (Exception ex)
            {
                CheatUI.Notify("Ошибка остановки: " + ex.Message, CheatUI.Danger);
                return false;
            }
        }

        public static void StopAllEvents()
        {
            EnvironmentController ec = CheatState.Ec;
            if (ec == null || ec.CurrentEventTypes == null || ec.CurrentEventTypes.Count == 0)
            {
                CheatUI.Notify("Активных событий нет", CheatUI.Warning);
                return;
            }
            List<RandomEventType> types = new List<RandomEventType>(ec.CurrentEventTypes);
            int stopped = 0;
            for (int i = 0; i < types.Count; i++)
            {
                RandomEvent ev = ec.GetEvent(types[i]);
                if (ev != null && StopEventInternal(ev))
                {
                    stopped++;
                }
            }
            CheatUI.Notify("Завершено событий: " + stopped, stopped > 0 ? CheatUI.Success : CheatUI.Warning);
        }

        public static void StartRandomEvent()
        {
            List<EventInfo> list = GetEvents();
            List<EventInfo> candidates = new List<EventInfo>();
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Available && !list[i].Active)
                {
                    candidates.Add(list[i]);
                }
            }
            if (candidates.Count == 0)
            {
                CheatUI.Notify("Нет доступных событий для запуска", CheatUI.Warning);
                return;
            }
            EventInfo picked = candidates[UnityEngine.Random.Range(0, candidates.Count)];
            StartEvent(picked.Type);
        }

        private static int Seed()
        {
            CoreGameManager core = Singleton<CoreGameManager>.Instance;
            return core != null ? core.Seed() : Environment.TickCount;
        }

        public static void SetBlockRandomEvents(bool value)
        {
            CheatState.BlockRandomEvents = value;
            CheatState.SettingsTouched = true;
            if (value && ActiveCount() > 0)
            {
                StopAllEvents();
            }
            CheatUI.Notify(value ? "Случайные события заблокированы" : "Случайные события разрешены",
                value ? CheatUI.Warning : CheatUI.Success);
        }
    }
}
