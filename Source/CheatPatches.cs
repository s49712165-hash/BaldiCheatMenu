using System;
using System.Collections;
using HarmonyLib;
using UnityEngine;

namespace OpenCodeCheats
{
    // Патчи больше не объявляются атрибутами с typeof(): Compat ищет цели по
    // именам во время загрузки и пропускает те, которых нет в конкретной версии.
    internal static class CheatPatches
    {
        // Штатная фоновая мелодия блокируется только на секретном F6.
        // На остальных этажах штатная музыка и озвучка работают как обычно.
        public static bool PrefixNoVanillaMusic()
        {
            return !CheatFloors.SuppressNpcs;
        }

        public static void PostfixSilenceVanillaMusic()
        {
            CheatFloors.SilenceVanillaMusic();
        }

        public static bool PrefixSkipMenu()
        {
            bool menuBlocks = CheatState.MenuOpen;
            return !menuBlocks && !CheatState.FreezePlayer;
        }

        // Предметы должны продолжать работать при FreezePlayer: замораживается игрок, а не мир.
        public static bool PrefixSkipMenuOnly()
        {
            return !CheatState.MenuOpen;
        }

        // При открытом меню клики в мир блокируются.
        public static bool PrefixSkipClick()
        {
            return !CheatState.MenuOpen && !CheatState.FreezePlayer;
        }

        public static bool PrefixInfiniteItems()
        {
            return !CheatState.InfiniteItems;
        }

        public static bool PrefixGodMode()
        {
            return !CheatState.GodMode;
        }

        public static bool EventTimerPrefix(ref IEnumerator __result)
        {
            if (CheatState.BlockRandomEvents && !CheatState.ForceEventInProgress)
            {
                __result = EmptyRoutine();
                return false;
            }
            return true;
        }

        public static void EventTimerPostfix(IEnumerator __result, RandomEvent __0)
        {
            CheatEvents.RegisterTimer(__0, __result);
        }

        // Секретный шестой этаж пустой: не даём игре заспавнить персонажей.
        public static bool PrefixSecretFloorSpawn()
        {
            return !CheatFloors.SuppressNpcs;
        }

        public static void PostfixSchoolPower(RoomController __instance, bool __0)
        {
            CheatFireAlarm.RequestRefresh();
        }

        public static void PostfixAllLights(EnvironmentController __instance, bool __0)
        {
            CheatFireAlarm.RequestRefresh();
        }

        public static void PostfixFinishLevel(BaseGameManager __instance)
        {
            CheatCredits.OnLevelFinished(__instance);
        }

        // «Начать новую игру» на экране создания: если выбран Null Style,
        // режим включается (или запуск блокируется, пока режим закрыт).
        public static bool PrefixMainNewPress(MenuButton __instance)
        {
            if (__instance == null || __instance.gameObject == null || __instance.gameObject.name != "MainNew")
            {
                return true;
            }
            return CheatNullStyle.OnMainNewPress();
        }

        // Базовый NRE ItemManager.Update при переходе в лифт-питстоп:
        // подавляем только NullReferenceException, остальные исключения
        // пробрасываем дальше без изменений.
        public static Exception FinalizerItemUpdate(Exception __exception)
        {
            if (__exception is NullReferenceException)
            {
                return null;
            }
            return __exception;
        }

        private static IEnumerator EmptyRoutine()
        {
            yield break;
        }
    }
}
