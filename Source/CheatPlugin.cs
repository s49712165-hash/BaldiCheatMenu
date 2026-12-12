using System;
using BepInEx;
using HarmonyLib;
using UnityEngine;

namespace OpenCodeCheats
{
    [BepInPlugin(CheatState.Guid, CheatState.Name, CheatState.Version)]
    public class CheatPlugin : BaseUnityPlugin
    {
        private Harmony harmony;
        private bool pausedByMenu;
        private float savedTimeScale = 1f;
        private bool f3WasDown;
        private readonly bool[] digitWasDown = new bool[CheatUI.TabNames.Length];
        private bool savedDisablePause;
        private bool disablePauseSaved;
        private CoreGameManager pausedCore;
        private float lastErrorLogTime = float.NegativeInfinity;

        private void Awake()
        {
            CheatUI.Init();
            CheatActions.LoadPrefs();
            CheatUpdate.Startup();

            harmony = new Harmony(CheatState.Guid);
            try
            {
                Compat.InstallPatches(harmony);
            }
            catch (Exception ex)
            {
                Logger.LogWarning("Compat patch warning: " + ex.Message);
            }

            if (!Compat.VersionSupported)
            {
                Logger.LogInfo("Game version " + Compat.GameVersion + " is older than 0.14; some cheats may not work.");
            }
            Logger.LogInfo("FunCheat " + CheatState.Version + " on " + Compat.Report() + ". Press F3.");
        }

        private void Update()
        {
            try
            {
                CheatCredits.Update();
                if (CheatCredits.Active)
                {
                    Time.timeScale = 0f;
                    return;
                }
                if (CheatState.CloseRequested)
                {
                    CheatState.CloseRequested = false;
                    if (CheatState.MenuOpen)
                    {
                        CloseMenu();
                    }
                }

                if (Application.isFocused && NativeInput.LegacyKeyDown(KeyCode.Escape))
                {
                    CheatUI.ClearFocus();
                }

                for (int i = 1; i <= CheatUI.TabNames.Length; i++)
                {
                    bool down = NativeInput.IsDown(0x30 + i);
                    if (down && !digitWasDown[i - 1] && CheatState.MenuOpen && Application.isFocused &&
                        GUIUtility.keyboardControl == 0)
                    {
                        CheatUI.ClearInput();
                        CheatUI.Tab = i - 1;
                    }
                    digitWasDown[i - 1] = down;
                }

                // Игра может переблокировать курсор уже после открытия меню.
                if (CheatState.MenuOpen && Cursor.lockState != CursorLockMode.None)
                {
                    ApplyCursor(false);
                }
                // The green notebook note is a mouse-driven overlay: keep the
                // cursor unlocked while it is on screen, even if the game
                // re-locks it every frame.
                if (CheatNullStyle.NoteOpen && Cursor.lockState != CursorLockMode.None)
                {
                    ApplyCursor(false);
                }

                // Один(level-triggered) источник F3: не обновляем защёлку без фокуса,
                // иначе удержание клавиши при переключении окна закрывает меню повторно.
                bool f3Down = NativeInput.IsDown(0x72) || NativeInput.LegacyKey(KeyCode.F3);
                if (Application.isFocused)
                {
                    if (f3Down && !f3WasDown && !CheatCredits.Active)
                    {
                        ToggleMenu();
                    }
                    f3WasDown = f3Down;
                }

                if (CheatState.MenuOpen && CheatState.Player != null)
                {
                    if (!pausedByMenu)
                    {
                        PauseForMenu();
                    }
                }

                if (CheatState.MenuOpen && pausedByMenu && Time.timeScale != 0f)
                {
                    Time.timeScale = 0f;
                }

                CheatActions.Apply();
                CheatActions.LateApply();
                CheatNullStyle.UpdateMode();
                CheatNullStyle.Update();
                CheatNullStyle.AutoUpdate();
                CheatFloors.Update();
                // Язык чита переводит только интерфейс FunCheat. Тексты игры,
                // постеры и кнопочные текстуры не трогаем, озвучку не меняем.
                CheatNpcDrag.Update();
                CheatActions.UpdateNpcMapIcons();
                CheatFireAlarm.Update();
                CheatUI.UpdateToasts();
            }
            catch (Exception ex)
            {
                LogError("Update", ex);
            }
        }

        private void LateUpdate()
        {
            try
            {
                if (CheatCredits.Active)
                {
                    return;
                }
                CheatFloors.LateUpdate();
                // Страхуемся от музыкальных источников игры, которые могли
                // быть запущены напрямую, минуя вызовы PlayMidi.
                CheatFloors.SilenceVanillaMusic();
            }
            catch (Exception)
            {
            }
        }

        private void OnGUI()
        {
            try
            {
                if (CheatCredits.Active)
                {
                    CheatCredits.Draw();
                    return;
                }
                if (CheatState.MenuOpen)
                {
                    CheatUI.Draw();
                }
                CheatUI.DrawMarkers();
                CheatUI.DrawToasts();
                CheatUI.DrawWatermark();
                CheatNullStyle.DrawOverlay();
            }
            catch (Exception ex)
            {
                LogError("OnGUI", ex);
            }
        }

        private void LogError(string where, Exception ex)
        {
            if (Time.unscaledTime - lastErrorLogTime < 2f)
            {
                return;
            }
            lastErrorLogTime = Time.unscaledTime;
            Logger.LogError(where + " error: " + ex.Message);
        }

        private void ToggleMenu()
        {
            CheatState.MenuOpen = !CheatState.MenuOpen;
            CheatUI.PendingAction = null;
            CheatUI.PendingText = null;
            CheatUI.HoverTip = "";

            bool gameActive = CheatState.Player != null;

            if (CheatState.MenuOpen)
            {
                CheatUI.ResetAnim();
                if (gameActive)
                {
                    PauseForMenu();
                }
                else
                {
                    pausedByMenu = false;
                }
                ApplyCursor(false);
            }
            else
            {
                CloseMenu();
            }
        }

        private void PauseForMenu()
        {
            if (pausedByMenu)
            {
                return;
            }
            savedTimeScale = Time.timeScale;
            pausedCore = CheatState.Core;
            if (pausedCore != null)
            {
                savedDisablePause = pausedCore.disablePause;
                disablePauseSaved = true;
                pausedCore.disablePause = true;
            }
            pausedByMenu = true;
            Time.timeScale = 0f;
            // Уровень мог заблокировать курсор уже после открытия меню.
            ApplyCursor(false);
        }

        private void CloseMenu()
        {
            CheatState.MenuOpen = false;
            CheatState.CloseRequested = false;
            CheatUI.ResetAnim();
            CheatUI.PendingAction = null;
            CheatUI.PendingText = null;
            CheatUI.HoverTip = "";

            bool gameActive = CheatState.Player != null;
            bool wasPaused = pausedByMenu && savedTimeScale <= 0f;
            if (pausedByMenu)
            {
                float restore = savedTimeScale;
                // Меню могли открыть в момент, когда игра сама держала
                // timeScale = 0 (экран лифта, переход между этажами). После
                // смены сцены возвращать этот старый 0 нельзя: новая сцена уже
                // запустилась, и игра «зависает» - персонаж не ходит.
                // Возвращаем 0 только если пауза игры действительно активна.
                if (restore <= 0f && !GamePaused())
                {
                    restore = 1f;
                }
                Time.timeScale = restore;
                wasPaused = restore <= 0f;
                pausedByMenu = false;
            }
            if (disablePauseSaved)
            {
                if (pausedCore != null)
                {
                    pausedCore.disablePause = savedDisablePause;
                }
                disablePauseSaved = false;
                pausedCore = null;
            }
            ApplyCursor(gameActive && !wasPaused);
            // Не пишем хардкод-дефолты в префы, если пользователь ничего не менял
            // и игра ещё не захватила настоящие значения.
            if (CheatState.SettingsTouched || CheatState.DefaultsCaptured)
            {
                CheatActions.SavePrefs();
            }
        }

        public static void UnlockGameCursor()
        {
            ApplyCursor(false);
        }

        public static void LockGameCursor()
        {
            ApplyCursor(true);
        }

        public static void RelockGameCursor()
        {
            LockGameCursor();
        }

        private static bool GamePaused()
        {
            try
            {
                CoreGameManager core = CheatState.Core;
                if (core == null)
                {
                    return false;
                }
                return core.Paused;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static void ApplyCursor(bool lockCursor)
        {            CursorManager cursorManager = Singleton<CursorManager>.Instance;
            if (cursorManager != null)
            {
                if (lockCursor)
                {
                    cursorManager.LockCursor();
                }
                else
                {
                    cursorManager.UnlockCursor();
                }
                // LockCursor/UnlockCursor ничего не делают при controlEnabled == false.
                cursorManager.cursorLocked = lockCursor;
            }
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockCursor;
        }

        private void OnDestroy()
        {
            CheatNullStyle.Cleanup();
            CheatFloors.Cleanup();
            CheatNpcDrag.Cancel();
            CheatActions.ResetTimeModifiers();
            if (CheatState.MenuOpen)
            {
                bool gameActive = CheatState.Player != null;
                bool wasPaused = pausedByMenu && savedTimeScale <= 0f;
                ApplyCursor(gameActive && !wasPaused);
            }
            if (pausedByMenu)
            {
                Time.timeScale = savedTimeScale;
                pausedByMenu = false;
            }
            if (disablePauseSaved)
            {
                if (pausedCore != null)
                {
                    pausedCore.disablePause = savedDisablePause;
                }
                disablePauseSaved = false;
                pausedCore = null;
            }
            if (CheatState.SettingsTouched || CheatState.DefaultsCaptured)
            {
                CheatActions.SavePrefs();
            }
            if (harmony != null)
            {
                harmony.UnpatchSelf();
            }
        }
    }
}
