using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace OpenCodeCheats
{
    public static class CheatActions
    {
        // ---------------------------------------------------------------- state sync

        public static void Apply()
        {
            CoreGameManager core = CheatState.Core;
            if (core == null)
            {
                return;
            }

            PlayerManager pm = CheatState.Player;
            if (pm == null)
            {
                return;
            }

            PlayerMovement plm = pm.plm;
            ItemManager itm = pm.itm;
            EnvironmentController ec = CheatState.Ec;
            if (plm == null || itm == null || ec == null)
            {
                return;
            }

            CaptureDefaults(pm, plm, itm);

            if (CheatState.LastPlayer != pm)
            {
                OnPlayerChanged(pm);
            }
            if (CheatState.LastEc != ec)
            {
                OnEcChanged(ec);
            }

            // Бессмертие ограничено только поимкой Балди через Harmony-патч.
            // Глобальный pm.invincible не выставляется: правила и другие NPC работают штатно.

            if (CheatState.InfiniteStamina)
            {
                plm.staminaMax = CheatState.StaminaMax;
                plm.stamina = plm.StaminaMax;
            }
            else
            {
                plm.staminaMax = CheatState.StaminaMax;
            }
            plm.walkSpeed = CheatState.WalkSpeed;
            plm.runSpeed = CheatState.RunSpeed;
            if (pm.pc != null)
            {
                if (CheatState.Reach <= 0f)
                {
                    CheatState.Reach = pm.pc.reach > 0f ? pm.pc.reach : 5f;
                }
                pm.pc.reach = CheatState.Reach;
            }

            if (CheatState.InfiniteYtp)
            {
                try
                {
                    int points = core.GetPoints(pm.playerNumber);
                    if (points < 999999)
                    {
                        // Отрицательное значение очков не должно приводить к переполнению дельты.
                        int add = 999999 - Mathf.Max(points, 0);
                        if (add > 0)
                        {
                            core.AddPoints(add, pm.playerNumber, false, false, false);
                        }
                    }
                }
                catch (Exception)
                {
                    // Счёт недоступен в текущем кадре — повторим на следующем, без спама в UI.
                }
            }

            CheatState.LifeTimer -= Time.unscaledDeltaTime;
            if (CheatState.LifeTimer <= 0f)
            {
                CheatState.LifeTimer = 1f;
                if (CheatState.InfiniteLives)
                {
                    core.SetLives(99, true);
                    core.SetAttempts(99);
                }
                if (CheatState.NoTimeLimit)
                {
                    if (!CheatState.TimeLimitCaptured)
                    {
                        CheatState.OriginalTimeLimit = ec.RemainingTime;
                        CheatState.TimeLimitCaptured = true;
                    }
                    SetRemainingTime(ec, 999999f);
                }
                else if (CheatState.TimeLimitCaptured)
                {
                    SetRemainingTime(ec, CheatState.OriginalTimeLimit);
                    CheatState.TimeLimitCaptured = false;
                }
            }

            if (itm.defaultInventorySize != CheatState.InventorySize)
            {
                itm.defaultInventorySize = CheatState.InventorySize;
                itm.UpdateTargetInventorySize();
            }

            GameCamera cam = core.GetCamera(pm.playerNumber);
            if (cam != null && cam.camCom != null)
            {
                cam.camCom.fieldOfView = CheatState.Fov;
            }

            UpdateTimeScale(ec);
            UpdateFreeze(ec);

            if (CheatState.LightEverywhere)
            {
                ApplyLighting(pm);
            }
            else
            {
                RestoreLighting();
            }

            if (CheatState.NoFog)
            {
                Shader.SetGlobalFloat("_FogStrength", 0f);
                Shader.SetGlobalInt("_FogActive", 0);
                CheatState.NoFogApplied = true;
            }
            else if (CheatState.NoFogApplied)
            {
                if (ec != null)
                {
                    ec.UpdateFog();
                }
                CheatState.NoFogApplied = false;
            }

            if (CheatState.Invisible)
            {
                if (!CheatState.InvisibleApplied)
                {
                    pm.SetHidden(true);
                    CheatState.InvisibleApplied = true;
                }
            }
            else if (CheatState.InvisibleApplied)
            {
                pm.SetHidden(false);
                CheatState.InvisibleApplied = false;
            }

            CheatState.Fps = Mathf.Lerp(CheatState.Fps, 1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f), 0.08f);
        }

        public static void LateApply()
        {
            PlayerManager pm = CheatState.Player;
            if (pm == null)
            {
                ExitNoclip();
                RemoveFreeLook();
                return;
            }

            if (CheatState.Noclip)
            {
                if (CheatState.NoclipPlayer != pm)
                {
                    ExitNoclip();
                    EnterNoclip(pm);
                }
                UpdateNoclip(pm);
                // Прыжок не обновляется в noclip — сбрасываем edge-детектор, чтобы он не залип.
                CheatState.JumpKeyWasDown = false;
                CheatState.JumpOffset = 0f;
                CheatState.JumpVelocity = 0f;
            }
            else
            {
                ExitNoclip();
            }

            if (!CheatState.Noclip)
            {
                ApplyHeightAndJump(pm);
            }

            UpdateFreeLook(pm);
        }

        private static void CaptureDefaults(PlayerManager pm, PlayerMovement plm, ItemManager itm)
        {
            if (CheatState.DefaultsCaptured)
            {
                return;
            }

            CheatState.DefaultWalkSpeed = plm.walkSpeed;
            CheatState.DefaultRunSpeed = plm.runSpeed;
            CheatState.DefaultStaminaMax = plm.staminaMax;
            CheatState.DefaultPlayerHeight = plm.height;
            CheatState.DefaultReach = pm != null && pm.pc != null && pm.pc.reach > 0f ? pm.pc.reach : 5f;
            CheatState.DefaultInventorySize = Mathf.Clamp(itm.defaultInventorySize > 0 ? itm.defaultInventorySize : itm.maxItem + 1, 1, 9);

            CoreGameManager core = CheatState.Core;
            GameCamera cam = core == null ? null : core.GetCamera(pm.playerNumber);
            CheatState.DefaultFov = cam != null && cam.camCom != null ? cam.camCom.fieldOfView : 60f;

            // Сохранённые или вручную изменённые настройки имеют приоритет над значениями игры.
            if (!CheatState.PrefsLoaded && !CheatState.SettingsTouched)
            {
                CheatState.WalkSpeed = CheatState.DefaultWalkSpeed;
                CheatState.RunSpeed = CheatState.DefaultRunSpeed;
                CheatState.StaminaMax = CheatState.DefaultStaminaMax;
                CheatState.PlayerHeight = CheatState.DefaultPlayerHeight;
                CheatState.Reach = CheatState.DefaultReach;
                CheatState.Fov = CheatState.DefaultFov;
                CheatState.InventorySize = CheatState.DefaultInventorySize;
            }
            CheatState.DefaultsCaptured = true;
        }

        private static bool IsKeyDown(int virtualKey, KeyCode legacyKey)
        {
            return (Application.isFocused && NativeInput.IsDown(virtualKey)) || NativeInput.LegacyKey(legacyKey);
        }

        private static void OnPlayerChanged(PlayerManager pm)
        {
            CheatNpcDrag.Cancel();
            if (CheatState.InvisibleApplied && CheatState.LastPlayer != null)
            {
                CheatState.LastPlayer.SetHidden(false);
            }
            ExitNoclip();
            RemoveFreeLook();
            CheatState.InvisibleApplied = false;
            CheatState.LastPlayer = pm;
        }

        private static void OnEcChanged(EnvironmentController ec)
        {
            CheatNpcDrag.Cancel();
            CheatEvents.ClearTimers();
            // Модификаторы времени принадлежат старому уровню: снимаем их перед
            // повторным применением сохранённой скорости к новому контроллеру.
            ResetTimeModifiers();
            CheatState.LastEc = ec;
            CheatState.NpcCache.Clear();
            CheatState.NpcCacheTime = 0f;
            CheatState.NpcPrefabs.Clear();
            CheatState.NpcPrefabCacheTime = 0f;
            CheatState.DisabledNpcs.Clear();

            for (int i = 0; i < CheatState.SpawnedNpcs.Count; i++)
            {
                NPC spawned = CheatState.SpawnedNpcs[i];
                if (spawned != null)
                {
                    UnityEngine.Object.Destroy(spawned.gameObject);
                }
            }
            CheatState.SpawnedNpcs.Clear();

            for (int i = 0; i < CheatState.QuickPositions.Length; i++)
            {
                CheatState.HasQuickPosition[i] = false;
                CheatState.QuickPositions[i] = Vector3.zero;
            }
            CheatState.HasSavedPosition = false;
            CheatState.SavedPosition = Vector3.zero;

            CheatState.TimeLimitCaptured = false;
            CheatState.LifeTimer = 0f;

            // Не переносим освещение старого уровня в новый: новый сценарий уже
            // установил свои RenderSettings, их и запомнит следующий ApplyLighting.
            if (CheatState.CheatLight != null)
            {
                UnityEngine.Object.Destroy(CheatState.CheatLight);
            }
            CheatState.CheatLight = null;
            CheatState.LightApplied = false;
            CheatState.NoFogApplied = true;
        }

        // ---------------------------------------------------------------- time / safety helpers

        private static bool IsEventsStarted(EnvironmentController ec)
        {
            if (ec == null) return true;
            Type ecType = Compat.ResolveType("EnvironmentController");
            FieldInfo field = ecType == null ? null : Compat.ResolveField(ecType, "eventsStarted",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            object value = field == null ? null : field.GetValue(ec);
            return value is bool && (bool)value;
        }

        public static void SetRemainingTime(EnvironmentController ec, float remaining)
        {
            if (ec == null) return;
            if (IsEventsStarted(ec))
            {
                ec.SetTimeLimit(ec.SurpassedGameTime + remaining);
                return;
            }
            Type ecType = Compat.ResolveType("EnvironmentController");
            FieldInfo field = ecType == null ? null : Compat.ResolveField(ecType, "eventTimes",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            List<float> times = field == null ? null : field.GetValue(ec) as List<float>;
            if (times != null && times.Count > 0)
            {
                times[times.Count - 1] = ec.SurpassedGameTime + remaining;
            }
            else
            {
                ec.SetTimeLimit(ec.SurpassedGameTime + remaining);
            }
        }

        private static bool IsFinite(Vector3 v)
        {
            return !float.IsNaN(v.x) && !float.IsNaN(v.y) && !float.IsNaN(v.z) &&
                   !float.IsInfinity(v.x) && !float.IsInfinity(v.y) && !float.IsInfinity(v.z);
        }

        private static bool ValidTeleport(EnvironmentController ec, Vector3 target)
        {
            return IsFinite(target) && ec != null && ec.CellFromPosition(target) != null;
        }

        public static void SetTimeScale(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                return;
            }
            CheatState.TimeScale = Mathf.Clamp(value, 0.1f, 4f);
            if (Mathf.Abs(CheatState.TimeScale - 1f) < 0.001f)
            {
                CheatState.TimeScale = 1f;
            }
            CheatState.SettingsTouched = true;
        }

        public static void ResetTimeScale()
        {
            SetTimeScale(1f);
        }

        public static void ResetTimeModifiers()
        {
            try
            {
                EnvironmentController ec = CheatState.TimeScaleEc;
                if (ec != null)
                {
                    if (CheatState.TimeModifierApplied && CheatState.TimeModifier != null)
                    {
                        ec.RemoveTimeScale(CheatState.TimeModifier);
                    }
                    if (CheatState.FreezeModifierApplied && CheatState.FreezeModifier != null)
                    {
                        ec.RemoveTimeScale(CheatState.FreezeModifier);
                    }
                }
            }
            catch (Exception)
            {
                // Уровень мог быть уже выгружен — состояние всё равно сбрасываем.
            }
            CheatState.TimeScaleEc = null;
            CheatState.TimeModifierApplied = false;
            CheatState.FreezeModifierApplied = false;
        }

        private static void EnsureTimeEc(EnvironmentController ec)
        {
            if (CheatState.TimeScaleEc != ec)
            {
                ResetTimeModifiers();
                CheatState.TimeScaleEc = ec;
            }
        }

        private static void UpdateTimeScale(EnvironmentController ec)
        {
            if (ec == null)
            {
                ResetTimeModifiers();
                return;
            }
            EnsureTimeEc(ec);

            if (Mathf.Abs(CheatState.TimeScale - 1f) < 0.001f)
            {
                if (CheatState.TimeModifierApplied)
                {
                    try
                    {
                        ec.RemoveTimeScale(CheatState.TimeModifier);
                    }
                    catch (Exception)
                    {
                        // Модификатор мог быть удалён игрой вместе с уровнем.
                    }
                    CheatState.TimeModifierApplied = false;
                }
                return;
            }

            if (CheatState.TimeModifier == null)
            {
                CheatState.TimeModifier = new TimeScaleModifier(1f, 1f, 1f);
            }
            CheatState.TimeModifier.npcTimeScale = CheatState.TimeScale;
            CheatState.TimeModifier.environmentTimeScale = CheatState.TimeScale;
            CheatState.TimeModifier.playerTimeScale = CheatState.TimeScale;

            if (!CheatState.TimeModifierApplied)
            {
                // Один модификатор на EnvironmentController влияет и на NPC, и на игрока.
                try
                {
                    ec.AddTimeScale(CheatState.TimeModifier);
                    CheatState.TimeModifierApplied = true;
                }
                catch (Exception)
                {
                    CheatState.TimeModifierApplied = false;
                }
            }
        }

        private static void UpdateFreeze(EnvironmentController ec)
        {
            if (ec == null)
            {
                return;
            }
            EnsureTimeEc(ec);

            if (CheatState.FreezeNpcs)
            {
                if (CheatState.FreezeModifier == null)
                {
                    CheatState.FreezeModifier = new TimeScaleModifier(0f, 1f, 1f);
                }
                if (!CheatState.FreezeModifierApplied)
                {
                    try
                    {
                        ec.AddTimeScale(CheatState.FreezeModifier);
                        CheatState.FreezeModifierApplied = true;
                    }
                    catch (Exception)
                    {
                        CheatState.FreezeModifierApplied = false;
                    }
                }
            }
            else if (CheatState.FreezeModifierApplied)
            {
                try
                {
                    ec.RemoveTimeScale(CheatState.FreezeModifier);
                }
                catch (Exception)
                {
                    // Модификатор мог быть удалён игрой вместе с уровнем.
                }
                CheatState.FreezeModifierApplied = false;
            }
        }

        // ---------------------------------------------------------------- noclip

        private static void EnterNoclip(PlayerManager pm)
        {
            PlayerMovement plm = pm.plm;
            if (plm == null)
            {
                return;
            }
            CheatState.NoclipPlayer = pm;
            CheatState.NoclipMovement = plm;
            CheatState.NoclipEntity = plm.Entity;
            plm.enabled = false;
            if (CheatState.NoclipEntity != null)
            {
                CheatState.NoclipEntity.SetFrozen(true);
                CheatState.NoclipColliders = CheatState.NoclipEntity.GetComponents<Collider>();
                CheatState.NoclipColliderStates = new bool[CheatState.NoclipColliders.Length];
                for (int i = 0; i < CheatState.NoclipColliders.Length; i++)
                {
                    Collider col = CheatState.NoclipColliders[i];
                    if (col != null)
                    {
                        CheatState.NoclipColliderStates[i] = col.enabled;
                        // Как в Logus: отключаем триггеры, чтобы полёт не вызывал взаимодействия.
                        // Физический коллайдер остаётся, но позиция меняется напрямую через transform.
                        if (col.isTrigger)
                        {
                            col.enabled = false;
                        }
                    }
                }
            }
            if (CheatState.NoclipInvisible)
            {
                pm.SetHidden(true);
                CheatState.NoclipHidden = true;
            }
        }

        private static void ExitNoclip()
        {
            // Впекаем накопленный в noclip yaw в поворот игрока, чтобы камера не дёрнулась.
            if (CheatState.FreeLook && CheatState.NoclipMovement != null &&
                Mathf.Abs(CheatState.FreeLookYaw) > 0.001f)
            {
                Transform t = CheatState.NoclipMovement.transform;
                Vector3 e = t.eulerAngles;
                t.rotation = Quaternion.Euler(e.x, e.y + CheatState.FreeLookYaw, e.z);
            }
            CheatState.FreeLookYaw = 0f;

            if (CheatState.NoclipEntity != null)
            {
                CheatState.NoclipEntity.SetFrozen(false);
            }
            if (CheatState.NoclipMovement != null)
            {
                CheatState.NoclipMovement.enabled = true;
            }
            if (CheatState.NoclipColliders != null && CheatState.NoclipColliderStates != null)
            {
                for (int i = 0; i < CheatState.NoclipColliders.Length; i++)
                {
                    Collider col = CheatState.NoclipColliders[i];
                    if (col != null && i < CheatState.NoclipColliderStates.Length)
                    {
                        col.enabled = CheatState.NoclipColliderStates[i];
                    }
                }
            }
            if (CheatState.NoclipHidden && CheatState.NoclipPlayer != null)
            {
                CheatState.NoclipPlayer.SetHidden(false);
            }
            CheatState.NoclipPlayer = null;
            CheatState.NoclipMovement = null;
            CheatState.NoclipEntity = null;
            CheatState.NoclipColliders = null;
            CheatState.NoclipColliderStates = null;
            CheatState.NoclipHidden = false;
        }

        private static void UpdateNoclip(PlayerManager pm)
        {
            if (CheatState.NoclipInvisible && !CheatState.NoclipHidden)
            {
                pm.SetHidden(true);
                CheatState.NoclipHidden = true;
            }
            else if (!CheatState.NoclipInvisible && CheatState.NoclipHidden)
            {
                pm.SetHidden(false);
                CheatState.NoclipHidden = false;
            }

            if (CheatState.MenuOpen || pm.plm == null)
            {
                return;
            }

            GameCamera cam = CheatState.Core == null ? null : CheatState.Core.GetCamera(pm.playerNumber);
            if (cam == null)
            {
                return;
            }

            float h = 0f;
            float v = 0f;
            if (IsKeyDown(0x41, KeyCode.A) || IsKeyDown(0x25, KeyCode.LeftArrow)) h -= 1f;
            if (IsKeyDown(0x44, KeyCode.D) || IsKeyDown(0x27, KeyCode.RightArrow)) h += 1f;
            if (IsKeyDown(0x53, KeyCode.S) || IsKeyDown(0x28, KeyCode.DownArrow)) v -= 1f;
            if (IsKeyDown(0x57, KeyCode.W) || IsKeyDown(0x26, KeyCode.UpArrow)) v += 1f;

            Vector3 dir = Vector3.zero;
            if (Mathf.Abs(h) > 0.01f)
            {
                dir += cam.transform.right * h;
            }
            if (Mathf.Abs(v) > 0.01f)
            {
                dir += cam.transform.forward * v;
            }
            if (IsKeyDown(0x20, KeyCode.Space))
            {
                dir += Vector3.up;
            }
            if (IsKeyDown(0x11, KeyCode.LeftControl) || IsKeyDown(0x11, KeyCode.RightControl))
            {
                dir += Vector3.down;
            }

            float speed = CheatState.NoclipSpeed;
            if (IsKeyDown(0x10, KeyCode.LeftShift) || IsKeyDown(0x10, KeyCode.RightShift))
            {
                speed *= 2f;
            }
            if (dir.sqrMagnitude > 0.0001f)
            {
                pm.transform.position += dir.normalized * speed * Time.unscaledDeltaTime;
            }
        }

        // ---------------------------------------------------------------- height / jump / look

        private static void ApplyHeightAndJump(PlayerManager pm)
        {
            if (pm.plm == null)
            {
                return;
            }

            if (CheatState.JumpAnywhere && !CheatState.MenuOpen)
            {
                bool jumpDown = IsKeyDown(0x20, KeyCode.Space);
                if (jumpDown && !CheatState.JumpKeyWasDown && CheatState.JumpOffset <= 0.01f)
                {
                    // Пик прыжка = v^2 / (2 * gravity), gravity = 25.
                    CheatState.JumpVelocity = Mathf.Sqrt(2f * 25f * CheatState.JumpHeight);
                }
                CheatState.JumpKeyWasDown = jumpDown;
                if (CheatState.JumpOffset > 0f || CheatState.JumpVelocity > 0f)
                {
                    float dt = Mathf.Max(Time.deltaTime, 0.0001f);
                    CheatState.JumpOffset += CheatState.JumpVelocity * dt;
                    CheatState.JumpVelocity -= 25f * dt;
                    if (CheatState.JumpOffset < 0f)
                    {
                        CheatState.JumpOffset = 0f;
                        CheatState.JumpVelocity = 0f;
                    }
                }
            }
            else
            {
                CheatState.JumpOffset = 0f;
                CheatState.JumpVelocity = 0f;
                CheatState.JumpKeyWasDown = false;
            }

            pm.plm.height = CheatState.PlayerHeight + CheatState.JumpOffset;
        }

        private static AnalogInputData GetFallbackLookInput()
        {
            AnalogInputData data = new AnalogInputData();
            data.xAnalogId = "CameraX";
            data.yAnalogId = "CameraY";
            data.xDeltaId = "CameraXDelta";
            data.yDeltaId = "CameraYDelta";
            data.steamAnalogId = "";
            data.steamDeltaId = "";
            return data;
        }

        private static void UpdateFreeLook(PlayerManager pm)
        {
            if (!CheatState.FreeLook)
            {
                RemoveFreeLook();
                return;
            }

            if (CheatState.FreeLookModifier == null)
            {
                CheatState.FreeLookModifier = new CameraModifier(Vector3.zero, Vector3.zero);
            }

            GameCamera cam = CheatState.Core == null ? null : CheatState.Core.GetCamera(pm.playerNumber);
            if (cam != null && cam.cameraModifiers != null && !cam.cameraModifiers.Contains(CheatState.FreeLookModifier))
            {
                cam.cameraModifiers.Add(CheatState.FreeLookModifier);
            }
            // Дублируем в camMods игрока: при рестарте уровня камера пересоздаёт список отсюда.
            if (pm.camMods != null && !pm.camMods.Contains(CheatState.FreeLookModifier))
            {
                pm.camMods.Add(CheatState.FreeLookModifier);
            }

            if (!CheatState.MenuOpen)
            {
                InputManager input = Singleton<InputManager>.Instance;
                AnalogInputData data = pm.plm != null && pm.plm.cameraAnalogData != null
                    ? pm.plm.cameraAnalogData
                    : GetFallbackLookInput();

                if (input != null && data != null)
                {
                    Vector2 analog;
                    Vector2 delta;
                    input.GetAnalogInput(data, out analog, out delta, 0.1f);

                    float mouseSens = 0.29f;
                    float padSens = 400f;
                    try
                    {
                        PlayerFileManager pfm = Singleton<PlayerFileManager>.Instance;
                        if (pfm != null)
                        {
                            if (pfm.mouseCameraSensitivity > 0f) mouseSens = pfm.mouseCameraSensitivity;
                            if (pfm.controllerCameraSensitivity > 0f) padSens = pfm.controllerCameraSensitivity;
                        }
                    }
                    catch (Exception)
                    {
                    }

                    float sign = pm.reversed ? -1f : 1f;
                    float pitchDelta = delta.y * mouseSens + analog.y * Time.deltaTime * padSens;
                    float yawDelta = delta.x * mouseSens + analog.x * Time.deltaTime * padSens;

                    // Знак минус — как в PlayerMovement.MouseMove и у Logus.
                    CheatState.Pitch = Mathf.Clamp(CheatState.Pitch - pitchDelta * sign, -80f, 80f);

                    // Обычный yaw крутит сама игра через PlayerMovement.MouseMove.
                    // В noclip PlayerMovement выключен, поэтому yaw берём на себя.
                    if (CheatState.Noclip)
                    {
                        CheatState.FreeLookYaw += yawDelta * sign;
                        while (CheatState.FreeLookYaw > 180f) CheatState.FreeLookYaw -= 360f;
                        while (CheatState.FreeLookYaw < -180f) CheatState.FreeLookYaw += 360f;
                    }
                }
            }

            CheatState.FreeLookModifier.rotOffset = new Vector3(
                CheatState.Pitch, CheatState.Noclip ? CheatState.FreeLookYaw : 0f, 0f);
        }

        private static void RemoveFreeLook()
        {
            if (CheatState.FreeLookModifier != null)
            {
                if (CheatState.Core != null)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        GameCamera cam = CheatState.Core.GetCamera(i);
                        if (cam != null && cam.cameraModifiers != null)
                        {
                            cam.cameraModifiers.Remove(CheatState.FreeLookModifier);
                        }
                    }
                }
                if (CheatState.LastPlayer != null && CheatState.LastPlayer.camMods != null)
                {
                    CheatState.LastPlayer.camMods.Remove(CheatState.FreeLookModifier);
                }
                if (CheatState.Player != null && CheatState.Player.camMods != null)
                {
                    CheatState.Player.camMods.Remove(CheatState.FreeLookModifier);
                }
            }
            CheatState.FreeLookModifier = null;
            CheatState.Pitch = 0f;
            CheatState.FreeLookYaw = 0f;
        }

        // ---------------------------------------------------------------- lighting

        private static void ApplyLighting(PlayerManager pm)
        {
            if (!CheatState.LightApplied)
            {
                CheatState.PreviousAmbientMode = RenderSettings.ambientMode;
                CheatState.PreviousAmbientLight = RenderSettings.ambientLight;
                CheatState.LightApplied = true;
            }
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.white;

            if (CheatState.CheatLight == null && pm != null)
            {
                GameObject go = new GameObject("OpenCodeCheatLight");
                go.hideFlags = HideFlags.HideAndDontSave;
                Light light = go.AddComponent<Light>();
                light.type = LightType.Point;
                light.range = 90f;
                light.intensity = 2.2f;
                light.color = Color.white;
                light.shadows = LightShadows.None;
                go.transform.SetParent(pm.transform, false);
                go.transform.localPosition = Vector3.zero;
                CheatState.CheatLight = go;
            }
            if (CheatState.CheatLight != null)
            {
                Light light = CheatState.CheatLight.GetComponent<Light>();
                if (light != null)
                {
                    light.intensity = CheatState.LightIntensity;
                }
            }
        }

        private static void RestoreLighting()
        {
            if (!CheatState.LightApplied)
            {
                return;
            }
            RenderSettings.ambientMode = CheatState.PreviousAmbientMode;
            RenderSettings.ambientLight = CheatState.PreviousAmbientLight;
            if (CheatState.CheatLight != null)
            {
                UnityEngine.Object.Destroy(CheatState.CheatLight);
            }
            CheatState.CheatLight = null;
            CheatState.LightApplied = false;
        }

        // ---------------------------------------------------------------- actions

        public static void GiveItem(ItemObject item)
        {
            ItemManager itm = CheatState.Items;
            if (itm == null || item == null)
            {
                CheatUI.Notify("Нет активной игры", CheatUI.Danger);
                return;
            }
            try
            {
                int limit = itm.maxItem;
                if (itm.defaultInventorySize > 0 && itm.defaultInventorySize < limit)
                {
                    limit = itm.defaultInventorySize;
                }
                if (itm.TotalItemsInInventory >= limit)
                {
                    CheatUI.Notify("Инвентарь полон", CheatUI.Warning);
                    return;
                }
                itm.AddItem(item);
                CheatUI.Notify("Выдано: " + ItemName(item), CheatUI.Success);
            }
            catch (Exception ex)
            {
                CheatUI.Notify("Ошибка выдачи: " + ex.Message, CheatUI.Danger);
            }
        }

        public static void GiveRandomItem()
        {
            List<ItemObject> items = GetItems();
            if (items.Count == 0)
            {
                CheatUI.Notify("Список предметов пуст", CheatUI.Warning);
                return;
            }
            GiveItem(items[UnityEngine.Random.Range(0, items.Count)]);
        }

        public static void SpawnRandomItem()
        {
            List<ItemObject> items = GetItems();
            if (items.Count == 0)
            {
                CheatUI.Notify("Список предметов пуст", CheatUI.Warning);
                return;
            }
            SpawnItemCount(items[UnityEngine.Random.Range(0, items.Count)], CheatState.SpawnCount);
        }

        public static void GiveAllItems()
        {
            ItemManager itm = CheatState.Items;
            List<ItemObject> items = GetItems();
            if (itm == null || items.Count == 0)
            {
                CheatUI.Notify("Нет активной игры", CheatUI.Danger);
                return;
            }
            int count = 0;
            int skipped = 0;
            int limit = itm.maxItem;
            if (itm.defaultInventorySize > 0 && itm.defaultInventorySize < limit)
            {
                limit = itm.defaultInventorySize;
            }
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] == null)
                {
                    continue;
                }
                if (itm.TotalItemsInInventory >= limit)
                {
                    skipped++;
                    continue;
                }
                try
                {
                    itm.AddItem(items[i]);
                    count++;
                }
                catch (Exception)
                {
                    skipped++;
                }
            }
            CheatUI.Notify("Выдано: " + count + (skipped > 0 ? "  ·  пропущено: " + skipped : ""), CheatUI.Success);
        }

        public static void ClearInventory()
        {
            ItemManager itm = CheatState.Items;
            if (itm == null)
            {
                return;
            }
            itm.ClearItems();
            CheatUI.Notify("Инвентарь очищен", CheatUI.Warning);
        }

        public static void TeleportToCrosshair()
        {
            PlayerManager pm = CheatState.Player;
            CoreGameManager core = CheatState.Core;
            if (pm == null || core == null)
            {
                return;
            }
            GameCamera cam = core.GetCamera(pm.playerNumber);
            if (cam == null || cam.camCom == null)
            {
                return;
            }
            Ray ray = new Ray(cam.camCom.transform.position, cam.camCom.transform.forward);
            RaycastHit hit;
            Vector3 target;
            if (Physics.Raycast(ray, out hit, 120f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                target = hit.point + hit.normal * 1.2f;
            }
            else
            {
                target = ray.origin + ray.direction * 60f;
            }
            if (!ValidTeleport(CheatState.Ec, target))
            {
                CheatUI.Notify("Цель вне карты", CheatUI.Warning);
                return;
            }
            pm.Teleport(target);
            CheatUI.Notify("Телепорт выполнен", CheatUI.Success);
        }

        public static void CopyPosition()
        {
            PlayerManager pm = CheatState.Player;
            if (pm == null)
            {
                CheatUI.Notify("Нет активной игры", CheatUI.Danger);
                return;
            }
            Vector3 p = pm.transform.position;
            GUIUtility.systemCopyBuffer = p.x.ToString("0.00", CultureInfo.InvariantCulture) + "," +
                                          p.y.ToString("0.00", CultureInfo.InvariantCulture) + "," +
                                          p.z.ToString("0.00", CultureInfo.InvariantCulture);
            CheatUI.Notify("Позиция скопирована: " + GUIUtility.systemCopyBuffer, CheatUI.Success);
        }

        public static void PastePosition()
        {
            PlayerManager pm = CheatState.Player;
            if (pm == null)
            {
                CheatUI.Notify("Нет активной игры", CheatUI.Danger);
                return;
            }
            string text = GUIUtility.systemCopyBuffer;
            if (string.IsNullOrEmpty(text))
            {
                CheatUI.Notify("Буфер обмена пуст", CheatUI.Warning);
                return;
            }
            string[] parts = text.Split(',');
            float x, y, z;
            if (parts.Length != 3 ||
                !float.TryParse(parts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out x) ||
                !float.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out y) ||
                !float.TryParse(parts[2].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out z))
            {
                CheatUI.Notify("Неверный формат позиции", CheatUI.Warning);
                return;
            }
            Vector3 target = new Vector3(x, y, z);
            if (!ValidTeleport(CheatState.Ec, target))
            {
                CheatUI.Notify("Некорректные координаты", CheatUI.Warning);
                return;
            }
            pm.Teleport(target);
            CheatUI.Notify("Позиция вставлена", CheatUI.Success);
        }

        public static void TeleportToBaldi()
        {
            PlayerManager pm = CheatState.Player;
            EnvironmentController ec = CheatState.Ec;
            if (pm == null || ec == null)
            {
                return;
            }
            Baldi baldi = ec.GetBaldi();
            if (baldi == null)
            {
                CheatUI.Notify("Baldi не найден", CheatUI.Warning);
                return;
            }
            Vector3 target = baldi.transform.position + baldi.transform.forward * 2f;
            if (!ValidTeleport(ec, target))
            {
                target = baldi.transform.position;
            }
            if (!ValidTeleport(ec, target))
            {
                CheatUI.Notify("Позиция Baldi недоступна", CheatUI.Warning);
                return;
            }
            pm.Teleport(target);
            CheatUI.Notify("Телепорт к Baldi", CheatUI.Success);
        }

        public static void TeleportToElevator()
        {
            PlayerManager pm = CheatState.Player;
            if (pm == null)
            {
                return;
            }
            Elevator elevator = UnityEngine.Object.FindObjectOfType<Elevator>();
            if (elevator == null)
            {
                CheatUI.Notify("Лифт не найден", CheatUI.Warning);
                return;
            }
            Vector3 target = elevator.transform.position + Vector3.up * 1f;
            if (!ValidTeleport(CheatState.Ec, target))
            {
                CheatUI.Notify("Позиция лифта недоступна", CheatUI.Warning);
                return;
            }
            pm.Teleport(target);
            CheatUI.Notify("Телепорт к лифту", CheatUI.Success);
        }

        public static void TeleportRandomRoom()
        {
            PlayerManager pm = CheatState.Player;
            EnvironmentController ec = CheatState.Ec;
            if (pm == null || ec == null || ec.rooms.Count == 0)
            {
                return;
            }
            int start = UnityEngine.Random.Range(0, ec.rooms.Count);
            for (int i = 0; i < ec.rooms.Count; i++)
            {
                RoomController room = ec.rooms[(start + i) % ec.rooms.Count];
                if (room == null)
                {
                    continue;
                }
                Vector3 target = ec.RealRoomMid(room);
                if (!ValidTeleport(ec, target))
                {
                    continue;
                }
                pm.Teleport(target);
                CheatUI.Notify("Телепорт в случайную комнату", CheatUI.Success);
                return;
            }
            CheatUI.Notify("Не найдена подходящая комната", CheatUI.Warning);
        }

        public static void TeleportToNearestItem()
        {
            EnvironmentController ec = CheatState.Ec;
            PlayerManager pm = CheatState.Player;
            if (ec == null || pm == null)
            {
                CheatUI.Notify("Нет активной игры", CheatUI.Danger);
                return;
            }
            Pickup nearest = null;
            float best = float.MaxValue;
            if (ec.items != null)
            {
                Vector3 origin = pm.transform.position;
                for (int i = 0; i < ec.items.Count; i++)
                {
                    Pickup pickup = ec.items[i];
                    if (pickup == null || pickup.item == null ||
                        pickup.item.itemType == Items.None ||
                        pickup.item.itemType == Items.placeholder1 ||
                        !pickup.gameObject.activeInHierarchy)
                    {
                        continue;
                    }
                    float distance = (pickup.transform.position - origin).sqrMagnitude;
                    if (distance < best)
                    {
                        best = distance;
                        nearest = pickup;
                    }
                }
            }
            if (nearest == null)
            {
                CheatUI.Notify("Предметы в мире не найдены", CheatUI.Warning);
                return;
            }
            Vector3 target = nearest.transform.position;
            if (!ValidTeleport(ec, target))
            {
                CheatUI.Notify("Предмет вне карты", CheatUI.Warning);
                return;
            }
            pm.Teleport(target);
            CheatUI.Notify("Телепорт к: " + ItemName(nearest.item), CheatUI.Success);
        }

        public static void OpenAllDoors()
        {
            EnvironmentController ec = CheatState.Ec;
            if (ec == null)
            {
                return;
            }
            int count = 0;
            for (int i = 0; i < ec.standardDoors.Count; i++)
            {
                Door door = ec.standardDoors[i];
                if (door != null)
                {
                    door.Unlock();
                    door.Open(true, false);
                    count++;
                }
            }
            CheatUI.Notify("Открыто дверей: " + count, CheatUI.Success);
        }

        public static void CloseAllDoors()
        {
            EnvironmentController ec = CheatState.Ec;
            if (ec == null)
            {
                return;
            }
            int count = 0;
            for (int i = 0; i < ec.standardDoors.Count; i++)
            {
                Door door = ec.standardDoors[i];
                if (door != null)
                {
                    door.Shut();
                    count++;
                }
            }
            CheatUI.Notify("Закрыто дверей: " + count, CheatUI.Success);
        }

        public static void LockAllDoors()
        {
            EnvironmentController ec = CheatState.Ec;
            if (ec == null)
            {
                return;
            }
            int count = 0;
            for (int i = 0; i < ec.standardDoors.Count; i++)
            {
                Door door = ec.standardDoors[i];
                if (door != null)
                {
                    door.Shut();
                    door.Lock(false);
                    count++;
                }
            }
            CheatUI.Notify("Закрыто дверей: " + count, CheatUI.Warning);
        }

        public static void UnlockAllDoors()
        {
            EnvironmentController ec = CheatState.Ec;
            if (ec == null)
            {
                return;
            }
            int count = 0;
            for (int i = 0; i < ec.standardDoors.Count; i++)
            {
                Door door = ec.standardDoors[i];
                if (door != null)
                {
                    door.Unlock();
                    count++;
                }
            }
            CheatUI.Notify("Разблокировано дверей: " + count, CheatUI.Success);
        }

        private static void RunBaldi(Action<Baldi> action)
        {
            EnvironmentController ec = CheatState.Ec;
            if (ec == null)
            {
                return;
            }
            Baldi baldi = ec.GetBaldi();
            if (baldi == null)
            {
                CheatUI.Notify("Baldi не найден", CheatUI.Warning);
                return;
            }
            try
            {
                action(baldi);
            }
            catch (Exception)
            {
                // Метод есть в целевой сборке, но состояние Baldi может быть уже destroyed.
                CheatUI.Notify("Действие Baldi недоступно", CheatUI.Danger);
            }
        }

        public static void ApplyBaldiAnger()
        {
            RunBaldi(delegate(Baldi baldi)
            {
                baldi.SetAnger(CheatState.BaldiAnger);
                CheatUI.Notify("Anger Baldi = " + CheatState.BaldiAnger.ToString("0.0"), CheatUI.Success);
            });
        }

        public static void CalmBaldi()
        {
            RunBaldi(delegate(Baldi baldi)
            {
                baldi.SetAnger(0.1f);
                CheatUI.Notify("Baldi успокоен", CheatUI.Success);
            });
        }

        public static void BreakRuler()
        {
            RunBaldi(delegate(Baldi baldi)
            {
                baldi.BreakRuler();
                CheatUI.Notify("Линейка сломана", CheatUI.Success);
            });
        }

        public static void GiveApple()
        {
            RunBaldi(delegate(Baldi baldi)
            {
                baldi.TakeApple();
                CheatUI.Notify("Baldi получил яблоко", CheatUI.Success);
            });
        }

        public static void MakeNoise()
        {
            EnvironmentController ec = CheatState.Ec;
            PlayerManager pm = CheatState.Player;
            if (ec == null || pm == null) return;
            try
            {
                ec.MakeNoise(pm.transform.position, 100);
                CheatUI.Notify("Шум создан", CheatUI.Success);
            }
            catch (Exception)
            {
                CheatUI.Notify("Шум недоступен", CheatUI.Danger);
            }
        }

        public static void AddBaldiAnger()
        {
            RunBaldi(delegate(Baldi baldi)
            {
                baldi.GetExtraAnger(5f);
                CheatUI.Notify("Baldi злее", CheatUI.Warning);
            });
        }

        public static void ClearBaldiSounds()
        {
            RunBaldi(delegate(Baldi baldi)
            {
                // 0.14.3: ClearSoundLocations(); 0.14.6: ClearSoundLocations(bool, Vector3).
                MethodInfo method = Compat.ResolveMethod(typeof(Baldi), "ClearSoundLocations", Type.EmptyTypes);
                if (method != null)
                {
                    method.Invoke(baldi, null);
                }
                else
                {
                    method = Compat.ResolveMethod(typeof(Baldi), "ClearSoundLocations",
                        new Type[] { typeof(bool), typeof(Vector3) });
                    if (method == null)
                    {
                        CheatUI.Notify("Очистка шумов недоступна", CheatUI.Warning);
                        return;
                    }
                    method.Invoke(baldi, new object[] { false, baldi.transform.position });
                }
                CheatUI.Notify("Шумы Baldi очищены", CheatUI.Success);
            });
        }

        public static void RestoreRuler()
        {
            RunBaldi(delegate(Baldi baldi)
            {
                baldi.RestoreRuler();
                CheatUI.Notify("Линейка восстановлена", CheatUI.Success);
            });
        }

        // ---------------------------------------------------------------- v1.6.0 actions

        public static void RevealMap()
        {
            EnvironmentController ec = CheatState.Ec;
            if (ec == null || ec.map == null)
            {
                CheatUI.Notify("Карта недоступна", CheatUI.Warning);
                return;
            }
            try
            {
                ec.map.CompleteMap();
                CheatUI.Notify("Карта полностью открыта", CheatUI.Success);
            }
            catch (Exception ex)
            {
                CheatUI.Notify("Ошибка карты: " + ex.Message, CheatUI.Danger);
            }
        }

        public static void OpenMap()
        {
            CoreGameManager core = CheatState.Core;
            PlayerManager pm = core == null ? null : core.GetPlayer(0);
            Map map = pm == null || pm.ec == null ? null : pm.ec.map;
            if (map == null)
            {
                CheatUI.Notify("Карта недоступна", CheatUI.Warning);
                return;
            }
            try
            {
                map.OpenMap(true);
                CheatUI.Notify("Карта открыта", CheatUI.Success);
            }
            catch (Exception ex)
            {
                CheatUI.Notify("Ошибка карты: " + ex.Message, CheatUI.Danger);
            }
        }

        public static void CloseMap()
        {
            CoreGameManager core = CheatState.Core;
            PlayerManager pm = core == null ? null : core.GetPlayer(0);
            Map map = pm == null || pm.ec == null ? null : pm.ec.map;
            if (map == null)
            {
                CheatUI.Notify("Карта недоступна", CheatUI.Warning);
                return;
            }
            try
            {
                if (core != null && core.MapOpen)
                {
                    core.CloseMap();
                }
                else
                {
                    map.CloseMap();
                }
                CheatUI.Notify("Карта закрыта", CheatUI.Success);
            }
            catch (Exception ex)
            {
                CheatUI.Notify("Ошибка карты: " + ex.Message, CheatUI.Danger);
            }
        }

        public static void UpdateNpcMapIcons()
        {
            if (!CheatState.NpcMapMarkers)
            {
                ClearNpcMapIcons();
                return;
            }

            // Иконки обновляются с умеренной частотой: это заметно дешевле на слабых ПК.
            const float iconInterval = 0.12f;
            if (Time.unscaledTime - CheatState.MapIconUpdateTimer < iconInterval)
            {
                return;
            }
            CheatState.MapIconUpdateTimer = Time.unscaledTime;

            CoreGameManager core = CheatState.Core;
            PlayerManager pm = core == null ? null : core.GetPlayer(0);
            EnvironmentController ec = pm == null ? null : pm.ec;
            Map map = ec == null ? null : ec.map;
            if (map == null)
            {
                ClearNpcMapIcons();
                return;
            }
            if (CheatState.NpcMapIconMap != map)
            {
                ClearNpcMapIcons();
            }
            CheatState.NpcMapIconMap = map;

            List<NPC> npcs = ec.Npcs;
            if (npcs == null)
            {
                npcs = CheatState.NpcCache;
            }
            List<NPC> active = new List<NPC>();
            for (int i = 0; i < npcs.Count; i++)
            {
                NPC npc = npcs[i];
                if (npc == null || npc.gameObject == null || !npc.gameObject.activeInHierarchy) continue;
                active.Add(npc);
            }

            for (int i = CheatState.NpcMapIconTargets.Count - 1; i >= 0; i--)
            {
                NPC target = CheatState.NpcMapIconTargets[i];
                bool found = false;
                for (int j = 0; j < active.Count; j++)
                {
                    if (active[j] == target)
                    {
                        found = true;
                        break;
                    }
                }
                if (!found)
                {
                    RemoveNpcMapIcon(map, CheatState.NpcMapIcons[i]);
                    CheatState.NpcMapIcons.RemoveAt(i);
                    CheatState.NpcMapIconTargets.RemoveAt(i);
                }
            }

            for (int i = 0; i < active.Count; i++)
            {
                NPC npc = active[i];
                bool found = false;
                for (int j = 0; j < CheatState.NpcMapIconTargets.Count; j++)
                {
                    if (CheatState.NpcMapIconTargets[j] == npc)
                    {
                        found = true;
                        break;
                    }
                }
                if (found) continue;
                MapIcon icon = AddNpcMapIcon(map, npc);
                if (icon == null) continue;
                CheatState.NpcMapIcons.Add(icon);
                CheatState.NpcMapIconTargets.Add(npc);
            }

            CheatState.NpcMapIconCount = CheatState.NpcMapIcons.Count;
            try
            {
                map.UpdateIcons();
            }
            catch (Exception)
            {
                // Карта может быть ещё не инициализирована на первом кадре уровня.
            }
        }

        public static void ClearNpcMapIcons()
        {
            Map map = CheatState.NpcMapIconMap;
            for (int i = 0; i < CheatState.NpcMapIcons.Count; i++)
            {
                RemoveNpcMapIcon(map, CheatState.NpcMapIcons[i]);
            }
            CheatState.NpcMapIcons.Clear();
            CheatState.NpcMapIconTargets.Clear();
            CheatState.NpcMapIconMap = null;
            CheatState.NpcMapIconCount = 0;
        }

        private static MapIcon AddNpcMapIcon(Map map, NPC npc)
        {
            try
            {
                MapIcon template = GetNpcMapIconTemplate();
                if (template == null) return null;
                Color color = CheatState.Accent;
                string name = NpcName(npc);
                if (name.IndexOf("Baldi", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    color = CheatUI.Danger;
                }
                MapIcon icon = map.AddIcon(template, npc.transform, color);
                if (icon == null) return null;
                if (icon.spriteRenderer != null)
                {
                    icon.spriteRenderer.sprite = GetNpcMapIconSprite();
                    icon.spriteRenderer.color = color;
                }
                return icon;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void RemoveNpcMapIcon(Map map, MapIcon icon)
        {
            if (icon == null) return;
            if (map != null)
            {
                try
                {
                    FieldInfo field = Compat.ResolveField(typeof(Map), "icons", BindingFlags.Instance |
                        BindingFlags.Public | BindingFlags.NonPublic);
                    List<MapIcon> icons = field == null ? null : field.GetValue(map) as List<MapIcon>;
                    if (icons != null && icons.Contains(icon))
                    {
                        icons.Remove(icon);
                    }
                }
                catch (Exception)
                {
                    // Иконка всё равно будет уничтожена.
                }
            }
            UnityEngine.Object.Destroy(icon.gameObject);
        }

        private static MapIcon GetNpcMapIconTemplate()
        {
            if (CheatState.NpcMapIconTemplate != null) return CheatState.NpcMapIconTemplate;
            try
            {
                GameObject go = new GameObject("OC NPC Map Icon Template");
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = GetNpcMapIconSprite();
                MapIcon icon = go.AddComponent<MapIcon>();
                icon.spriteRenderer = sr;
                go.transform.position = new Vector3(0f, -1000f, 0f);
                UnityEngine.Object.DontDestroyOnLoad(go);
                CheatState.NpcMapIconTemplate = icon;
                return icon;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static Sprite GetNpcMapIconSprite()
        {
            if (CheatState.NpcMapIconSprite != null) return CheatState.NpcMapIconSprite;
            const int size = 16;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    pixels[y * size + x] = dx * dx + dy * dy <= 25f
                        ? Color.white
                        : new Color(1f, 1f, 1f, 0f);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Point;
            CheatState.NpcMapIconSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f), 16f);
            return CheatState.NpcMapIconSprite;
        }

        public static void RefillStamina()
        {
            PlayerMovement plm = CheatState.Movement;
            if (plm == null)
            {
                return;
            }
            plm.stamina = plm.StaminaMax;
            CheatUI.Notify("Выносливость восстановлена", CheatUI.Success);
        }

        public static void ResetSpeeds()
        {
            bool captured = CheatState.DefaultsCaptured;
            CheatState.WalkSpeed = captured ? CheatState.DefaultWalkSpeed : 8f;
            CheatState.RunSpeed = captured ? CheatState.DefaultRunSpeed : 12f;
            CheatState.JumpHeight = 3f;
            CheatState.PlayerHeight = captured ? CheatState.DefaultPlayerHeight : 5f;
            CheatState.Reach = captured ? CheatState.DefaultReach : 5f;
            CheatState.NoclipSpeed = 30f;
            CheatState.SettingsTouched = true;
            CheatUI.Notify("Скорость и дальность сброшены", CheatUI.Success);
        }

        public static void TeleportForward()
        {
            PlayerManager pm = CheatState.Player;
            if (pm == null)
            {
                return;
            }
            Vector3 from = pm.transform.position;
            Vector3 dir = pm.transform.forward;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f)
            {
                dir = Vector3.forward;
            }
            Vector3 target = from + dir.normalized * 12f;
            if (!ValidTeleport(CheatState.Ec, target))
            {
                CheatUI.Notify("Цель вне карты", CheatUI.Warning);
                return;
            }
            pm.Teleport(target);
            CheatUI.Notify("Телепорт вперёд: 12 м", CheatUI.Success);
        }

        public static void TeleportToCoordinates(string rawX, string rawY, string rawZ)
        {
            PlayerManager pm = CheatState.Player;
            if (pm == null)
            {
                CheatUI.Notify("Нет активной игры", CheatUI.Danger);
                return;
            }
            float x, y, z;
            string text = (rawX ?? "") + "," + (rawY ?? "") + "," + (rawZ ?? "");
            string[] parts = text.Replace(';', ',').Split(',');
            if (parts.Length != 3 ||
                !float.TryParse(parts[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out x) ||
                !float.TryParse(parts[1].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out y) ||
                !float.TryParse(parts[2].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out z))
            {
                CheatUI.Notify("Координаты: введи X, Y и Z числами", CheatUI.Warning);
                return;
            }
            Vector3 target = new Vector3(x, y, z);
            if (!ValidTeleport(CheatState.Ec, target))
            {
                CheatUI.Notify("Координаты вне карты", CheatUI.Warning);
                return;
            }
            pm.Teleport(target);
            CheatUI.Notify("Телепорт: " + x.ToString("0") + ", " + y.ToString("0") + ", " + z.ToString("0"), CheatUI.Success);
        }

        public static void SaveQuickPosition(int slot)
        {
            PlayerManager pm = CheatState.Player;
            if (pm == null || slot < 0 || slot >= CheatState.QuickPositions.Length)
            {
                return;
            }
            CheatState.QuickPositions[slot] = pm.transform.position;
            CheatState.HasQuickPosition[slot] = true;
            CheatUI.Notify("Точка " + (slot + 1) + " сохранена", CheatUI.Success);
        }

        public static void LoadQuickPosition(int slot)
        {
            PlayerManager pm = CheatState.Player;
            if (slot < 0 || slot >= CheatState.QuickPositions.Length)
            {
                return;
            }
            if (pm == null || !CheatState.HasQuickPosition[slot])
            {
                CheatUI.Notify("Точка " + (slot + 1) + " не сохранена", CheatUI.Warning);
                return;
            }
            pm.Teleport(CheatState.QuickPositions[slot]);
            CheatUI.Notify("Возврат к точке " + (slot + 1), CheatUI.Success);
        }

        public static void SetLives(int value)
        {
            CoreGameManager core = CheatState.Core;
            if (core == null)
            {
                return;
            }
            int clamped = Mathf.Clamp(value, 0, 99);
            core.SetLives(clamped, true);
            core.SetAttempts(clamped);
            CheatUI.Notify("Жизни: " + clamped, CheatUI.Success);
        }

        public static void AddLives(int delta)
        {
            CoreGameManager core = CheatState.Core;
            if (core == null)
            {
                return;
            }
            int lives = Mathf.Clamp(core.Lives + delta, 0, 99);
            int attempts = Mathf.Clamp(core.Attempts + delta, 0, 99);
            core.SetLives(lives, true);
            core.SetAttempts(attempts);
            CheatUI.Notify("Жизни: " + lives + " / " + attempts, CheatUI.Success);
        }

        public static void AddTime(int seconds)
        {
            EnvironmentController ec = CheatState.Ec;
            if (ec == null)
            {
                CheatUI.Notify("Нет активного уровня", CheatUI.Danger);
                return;
            }
            Type ecType = Compat.ResolveType("EnvironmentController");
            if (ec.timeOut)
            {
                try
                {
                    PropertyInfo timeoutProp = ecType == null ? null : Compat.ResolveProperty(ecType, "timeOut",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    MethodInfo timeoutSetter = timeoutProp == null ? null : timeoutProp.GetSetMethod(true);
                    if (timeoutSetter != null)
                    {
                        timeoutSetter.Invoke(ec, new object[] { false });
                    }
                }
                catch (Exception)
                {
                    // Таймаут уже снят или свойство недоступно — продолжаем добавлять время.
                }
            }
            if (CheatState.NoTimeLimit && CheatState.TimeLimitCaptured)
            {
                CheatState.OriginalTimeLimit += seconds;
            }
            else
            {
                SetRemainingTime(ec, Mathf.Max(ec.RemainingTime, 0f) + seconds);
            }
            CheatUI.Notify("Время: +" + seconds + " с", CheatUI.Success);
        }

        public static void AddYtp(int amount)
        {
            CoreGameManager core = CheatState.Core;
            PlayerManager pm = CheatState.Player;
            if (core == null || pm == null)
            {
                CheatUI.Notify("Нет активной игры", CheatUI.Danger);
                return;
            }
            try
            {
                int points = Mathf.Clamp(core.GetPoints(pm.playerNumber), 0, 999999);
                int add = Mathf.Clamp(amount, 0, 999999 - points);
                if (add <= 0)
                {
                    CheatUI.Notify("YTP уже максимум", CheatUI.Warning);
                    return;
                }
                core.AddPoints(add, pm.playerNumber, true, true, false);
                CheatUI.Notify("YTP +" + add, CheatUI.Success);
            }
            catch (Exception)
            {
                CheatUI.Notify("Очки недоступны", CheatUI.Danger);
            }
        }

        public static void MaxYtp()
        {
            CoreGameManager core = CheatState.Core;
            PlayerManager pm = CheatState.Player;
            if (core == null || pm == null)
            {
                CheatUI.Notify("Нет активной игры", CheatUI.Danger);
                return;
            }
            try
            {
                int points = Mathf.Clamp(core.GetPoints(pm.playerNumber), 0, 999999);
                int add = 999999 - points;
                if (add <= 0)
                {
                    CheatUI.Notify("YTP уже максимум", CheatUI.Warning);
                    return;
                }
                core.AddPoints(add, pm.playerNumber, true, true, false);
                CheatUI.Notify("YTP: 999999", CheatUI.Success);
            }
            catch (Exception)
            {
                CheatUI.Notify("Очки недоступны", CheatUI.Danger);
            }
        }

        public static void SpawnItemAtCrosshair(ItemObject item)
        {
            EnvironmentController ec = CheatState.Ec;
            PlayerManager pm = CheatState.Player;
            CoreGameManager core = CheatState.Core;
            if (ec == null || pm == null || item == null)
            {
                CheatUI.Notify("Нет активной игры", CheatUI.Danger);
                return;
            }
            try
            {
                GameCamera gameCam = core == null ? null : core.GetCamera(pm.playerNumber);
                Camera cam = gameCam == null ? null : gameCam.camCom;
                Vector3 pos = pm.transform.position + pm.transform.forward * 5f;
                if (cam != null)
                {
                    Ray ray = new Ray(cam.transform.position, cam.transform.forward);
                    RaycastHit hit;
                    if (Physics.Raycast(ray, out hit, 100f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    {
                        pos = hit.point + hit.normal * 0.8f;
                    }
                    else
                    {
                        pos = ray.origin + ray.direction * 20f;
                    }
                }
                Cell cell = ec.CellFromPosition(pos);
                RoomController room = cell == null ? null : cell.room;
                if (room == null)
                {
                    CheatUI.Notify("Позиция вне комнаты", CheatUI.Danger);
                    return;
                }
                ec.CreateItem(room, item, new Vector2(pos.x, pos.z));
                CheatUI.Notify("Заспавнено у цели: " + ItemName(item), CheatUI.Success);
            }
            catch (Exception ex)
            {
                CheatUI.Notify("Ошибка спавна: " + ex.Message, CheatUI.Danger);
            }
        }

        public static void SpawnItemCount(ItemObject item, int count)
        {
            EnvironmentController ec = CheatState.Ec;
            PlayerManager pm = CheatState.Player;
            if (ec == null || pm == null || item == null)
            {
                CheatUI.Notify("Нет активной игры", CheatUI.Danger);
                return;
            }
            count = Mathf.Clamp(count, 1, 12);
            try
            {
                int spawned = 0;
                for (int i = 0; i < count; i++)
                {
                    float angle = (float)i / count * Mathf.PI * 2f;
                    Vector3 pos = pm.transform.position + new Vector3(Mathf.Cos(angle) * 2.5f, 0f, Mathf.Sin(angle) * 2.5f);
                    Cell cell = ec.CellFromPosition(pos);
                    RoomController room = cell == null ? null : cell.room;
                    if (room == null)
                    {
                        continue;
                    }
                    ec.CreateItem(room, item, new Vector2(pos.x, pos.z));
                    spawned++;
                }
                if (spawned == 0)
                {
                    CheatUI.Notify("Позиции вне комнаты", CheatUI.Warning);
                    return;
                }
                CheatUI.Notify("Заспавнено: " + spawned + " × " + ItemName(item), CheatUI.Success);
            }
            catch (Exception ex)
            {
                CheatUI.Notify("Ошибка спавна: " + ex.Message, CheatUI.Danger);
            }
        }

        public static void SetAllNpcsFrozen(bool value)
        {
            EnvironmentController ec = CheatState.Ec;
            if (ec == null)
            {
                return;
            }
            int count = 0;
            for (int i = 0; i < ec.Npcs.Count; i++)
            {
                Entity entity = GetNpcEntity(ec.Npcs[i]);
                if (entity != null)
                {
                    entity.SetFrozen(value);
                    count++;
                }
            }
            CheatUI.Notify((value ? "Заморожено NPC: " : "Разморожено NPC: ") + count, CheatUI.Success);
        }

        public static void SetAllNpcsBlind(bool value)
        {
            EnvironmentController ec = CheatState.Ec;
            if (ec == null)
            {
                return;
            }
            int count = 0;
            for (int i = 0; i < ec.Npcs.Count; i++)
            {
                Entity entity = GetNpcEntity(ec.Npcs[i]);
                if (entity != null)
                {
                    entity.SetBlinded(value);
                    count++;
                }
            }
            CheatUI.Notify((value ? "Ослеплено NPC: " : "Прозрело NPC: ") + count, CheatUI.Success);
        }

        public static void SetAllNpcsVisible(bool value)
        {
            EnvironmentController ec = CheatState.Ec;
            if (ec == null)
            {
                return;
            }
            int count = 0;
            for (int i = 0; i < ec.Npcs.Count; i++)
            {
                Entity entity = GetNpcEntity(ec.Npcs[i]);
                if (entity != null)
                {
                    entity.SetVisible(value);
                    count++;
                }
            }
            CheatUI.Notify((value ? "Показано NPC: " : "Скрыто NPC: ") + count, CheatUI.Success);
        }

        public static void GatherNpcsAtPlayer()
        {
            EnvironmentController ec = CheatState.Ec;
            PlayerManager pm = CheatState.Player;
            if (ec == null || pm == null)
            {
                return;
            }
            int count = 0;
            for (int i = 0; i < ec.Npcs.Count; i++)
            {
                NPC npc = ec.Npcs[i];
                if (npc == null || !npc.gameObject.activeSelf)
                {
                    continue;
                }
                Entity entity = GetNpcEntity(npc);
                if (entity != null)
                {
                    entity.Teleport(pm.transform.position + pm.transform.forward * 2.5f);
                    count++;
                }
            }
            CheatUI.Notify("Собрано NPC: " + count, CheatUI.Success);
        }

        public static void RemoveSpawnedNpcs()
        {
            EnvironmentController ec = CheatState.Ec;
            int count = 0;
            for (int i = CheatState.SpawnedNpcs.Count - 1; i >= 0; i--)
            {
                NPC npc = CheatState.SpawnedNpcs[i];
                if (npc == null)
                {
                    continue;
                }
                if (ec != null)
                {
                    ec.Npcs.Remove(npc);
                }
                CheatState.NpcCache.Remove(npc);
                CheatState.DisabledNpcs.Remove(npc);
                UnityEngine.Object.Destroy(npc.gameObject);
                count++;
            }
            CheatState.SpawnedNpcs.Clear();
            CheatUI.Notify("Удалено заспавненных NPC: " + count, CheatUI.Warning);
        }

        public static void ResetCamera()
        {
            CheatState.FreeLook = false;
            RemoveFreeLook();
            CheatState.Fov = CheatState.DefaultsCaptured ? CheatState.DefaultFov : 60f;
            CheatState.SettingsTouched = true;
            CheatUI.Notify("Камера сброшена", CheatUI.Success);
        }

        public static void DisableAllNpcs()
        {
            EnvironmentController ec = CheatState.Ec;
            if (ec == null)
            {
                return;
            }
            int count = 0;
            for (int i = 0; i < ec.Npcs.Count; i++)
            {
                NPC npc = ec.Npcs[i];
                if (npc != null && npc.gameObject.activeSelf)
                {
                    npc.gameObject.SetActive(false);
                    if (!CheatState.DisabledNpcs.Contains(npc))
                    {
                        CheatState.DisabledNpcs.Add(npc);
                    }
                    count++;
                }
            }
            CheatUI.Notify("Отключено NPC: " + count, CheatUI.Warning);
        }

        public static void EnableAllNpcs()
        {
            int count = 0;
            for (int i = 0; i < CheatState.DisabledNpcs.Count; i++)
            {
                NPC npc = CheatState.DisabledNpcs[i];
                if (npc != null)
                {
                    npc.gameObject.SetActive(true);
                    count++;
                }
            }
            CheatState.DisabledNpcs.Clear();
            CheatUI.Notify("Включено NPC: " + count, CheatUI.Success);
        }

        public static void TeleportNpcsToPlayer()
        {
            EnvironmentController ec = CheatState.Ec;
            PlayerManager pm = CheatState.Player;
            if (ec == null || pm == null)
            {
                return;
            }
            int count = 0;
            for (int i = 0; i < ec.Npcs.Count; i++)
            {
                NPC npc = ec.Npcs[i];
                if (npc != null && npc.gameObject.activeSelf)
                {
                    float angle = (float)i / Mathf.Max(ec.Npcs.Count, 1) * Mathf.PI * 2f;
                    Vector3 offset = new Vector3(Mathf.Cos(angle) * 4f, 0f, Mathf.Sin(angle) * 4f);
                    Entity entity = GetNpcEntity(npc);
                    if (entity != null)
                    {
                        entity.Teleport(pm.transform.position + offset);
                    }
                    else
                    {
                        npc.transform.position = pm.transform.position + offset;
                    }
                    count++;
                }
            }
            CheatUI.Notify("Телепортировано NPC: " + count, CheatUI.Success);
        }

        public static void SpawnNpc(NPC prefab)
        {
            EnvironmentController ec = CheatState.Ec;
            PlayerManager pm = CheatState.Player;
            if (ec == null || pm == null || prefab == null)
            {
                return;
            }
            try
            {
                NPC spawned = ec.SpawnNPC(prefab, IntVector2.GetGridPosition(pm.transform.position));
                if (spawned != null && !CheatState.SpawnedNpcs.Contains(spawned))
                {
                    CheatState.SpawnedNpcs.Add(spawned);
                }
                CheatUI.Notify("Заспавнен: " + NpcName(prefab), CheatUI.Success);
            }
            catch (Exception ex)
            {
                CheatUI.Notify("Ошибка спавна NPC: " + ex.Message, CheatUI.Danger);
            }
        }

        private static Entity GetNpcEntity(NPC npc)
        {
            return npc == null || npc.Navigator == null ? null : npc.Navigator.Entity;
        }

        public static void TeleportNpcToPlayer(NPC npc)
        {
            PlayerManager pm = CheatState.Player;
            if (pm == null || npc == null)
            {
                return;
            }
            Entity entity = GetNpcEntity(npc);
            if (entity != null)
            {
                entity.Teleport(pm.transform.position + pm.transform.forward * 3f);
            }
            else
            {
                npc.transform.position = pm.transform.position + pm.transform.forward * 3f;
            }
            CheatUI.Notify("NPC у игрока: " + NpcName(npc), CheatUI.Success);
        }

        public static void ToggleNpcFreeze(NPC npc)
        {
            Entity entity = GetNpcEntity(npc);
            if (entity == null)
            {
                CheatUI.Notify("Entity NPC не найдена", CheatUI.Warning);
                return;
            }
            bool value = !entity.Frozen;
            entity.SetFrozen(value);
            CheatUI.Notify(NpcName(npc) + (value ? " — заморожен" : " — разморожен"), CheatUI.Success);
        }

        public static void ToggleNpcBlind(NPC npc)
        {
            Entity entity = GetNpcEntity(npc);
            if (entity == null)
            {
                CheatUI.Notify("Entity NPC не найдена", CheatUI.Warning);
                return;
            }
            bool value = !entity.Blinded;
            entity.SetBlinded(value);
            CheatUI.Notify(NpcName(npc) + (value ? " — ослеплён" : " — зрит"), CheatUI.Success);
        }

        public static void ToggleNpcVisible(NPC npc)
        {
            Entity entity = GetNpcEntity(npc);
            if (entity == null)
            {
                CheatUI.Notify("Entity NPC не найдена", CheatUI.Warning);
                return;
            }
            bool value = !entity.Visible;
            entity.SetVisible(value);
            CheatUI.Notify(NpcName(npc) + (value ? " — видим" : " — скрыт"), CheatUI.Success);
        }

        public static int NotebookCount(bool collected)
        {
            EnvironmentController ec = CheatState.Ec;
            if (ec == null || ec.notebooks == null)
            {
                return 0;
            }
            int count = 0;
            for (int i = 0; i < ec.notebooks.Count; i++)
            {
                Notebook notebook = ec.notebooks[i];
                if (notebook != null && notebook.collected == collected)
                {
                    count++;
                }
            }
            return count;
        }

        public static void CollectAllNotebooks()
        {
            EnvironmentController ec = CheatState.Ec;
            if (ec == null)
            {
                CheatUI.Notify("Нет активного уровня", CheatUI.Danger);
                return;
            }
            int count = 0;
            if (ec.notebooks != null)
            {
                for (int i = 0; i < ec.notebooks.Count; i++)
                {
                    Notebook notebook = ec.notebooks[i];
                    if (notebook == null || notebook.collected)
                    {
                        continue;
                    }
                    try
                    {
                        // Штатный путь: CollectNotebook, звук, скрытие и флаг collected.
                        notebook.Clicked(0);
                        count++;
                    }
                    catch (Exception)
                    {
                        // Одна тетрадь не должна блокировать остальные.
                    }
                }
            }
            if (count == 0)
            {
                CheatUI.Notify("Все тетради уже собраны", CheatUI.Warning);
                return;
            }
            CheatUI.Notify("Собрано тетрадей: " + count, CheatUI.Success);
        }

        public static void FinishLevel()
        {
            BaseGameManager manager = Singleton<BaseGameManager>.Instance;
            if (manager == null)
            {
                return;
            }
            manager.FinishLevel();
            CheatUI.Notify("Уровень завершён", CheatUI.Success);
        }

        public static void RestartLevel()
        {
            BaseGameManager manager = Singleton<BaseGameManager>.Instance;
            if (manager == null)
            {
                return;
            }
            manager.RestartLevel();
            CheatUI.Notify("Уровень перезапущен", CheatUI.Warning);
        }

        public static void ResetSettings()
        {
            for (int i = CheatState.DisabledNpcs.Count - 1; i >= 0; i--)
            {
                NPC npc = CheatState.DisabledNpcs[i];
                if (npc != null)
                {
                    npc.gameObject.SetActive(true);
                }
            }
            CheatState.DisabledNpcs.Clear();

            for (int i = CheatState.SpawnedNpcs.Count - 1; i >= 0; i--)
            {
                NPC npc = CheatState.SpawnedNpcs[i];
                if (npc != null)
                {
                    UnityEngine.Object.Destroy(npc.gameObject);
                }
            }
            CheatState.SpawnedNpcs.Clear();
            ClearNpcMapIcons();
            CheatState.SavedPosition = Vector3.zero;
            CheatState.HasSavedPosition = false;
            CheatEvents.ClearTimers();

            CheatState.GodMode = false;
            CheatState.InfiniteStamina = false;
            CheatState.InfiniteYtp = false;
            CheatState.InfiniteItems = false;
            CheatState.InfiniteLives = false;
            CheatState.NoTimeLimit = false;
            CheatState.Noclip = false;
            CheatState.NoclipInvisible = false;
            CheatState.JumpAnywhere = false;
            CheatState.FreeLook = false;
            CheatState.LightEverywhere = false;
            CheatState.NoFog = false;
            CheatState.FreezeNpcs = false;
            CheatState.Invisible = false;
            CheatState.BlockRandomEvents = false;
            CheatNpcDrag.Cancel();
            CheatState.NpcDragEnabled = false;
            CheatState.FreezePlayer = false;
            CheatState.SortItemsByType = false;
            CheatState.EventsOnlyAvailable = false;
            CheatState.MarkersEnabled = true;
            CheatState.NpcMarkers = false;
            CheatState.NpcMapMarkers = false;
            CheatState.ItemMarkers = false;
            CheatState.NotebookMarkers = false;
            CheatState.MarkerRange = 80f;
            CheatState.HasWindowPosition = false;
            CheatState.WindowX = 0f;
            CheatState.WindowY = 0f;
            CheatUI.WindowReady = false;
            CheatState.LightIntensity = 2.2f;
            CheatState.SpawnCount = 1;
            CheatState.NpcSearch = "";
            CheatState.CoordX = "0";
            CheatState.CoordY = "0";
            CheatState.CoordZ = "0";
            for (int i = 0; i < CheatState.HasQuickPosition.Length; i++)
            {
                CheatState.HasQuickPosition[i] = false;
            }
            CheatState.StaminaMax = CheatState.DefaultsCaptured ? CheatState.DefaultStaminaMax : 100f;
            CheatState.WalkSpeed = CheatState.DefaultsCaptured ? CheatState.DefaultWalkSpeed : 8f;
            CheatState.RunSpeed = CheatState.DefaultsCaptured ? CheatState.DefaultRunSpeed : 12f;
            CheatState.PlayerHeight = CheatState.DefaultsCaptured ? CheatState.DefaultPlayerHeight : 5f;
            CheatState.JumpHeight = 3f;
            CheatState.Reach = CheatState.DefaultsCaptured ? CheatState.DefaultReach : 5f;
            CheatState.NoclipSpeed = 30f;
            ResetTimeScale();
            ResetTimeModifiers();
            CheatState.Fov = CheatState.DefaultsCaptured ? CheatState.DefaultFov : 60f;
            CheatState.BaldiAnger = 1f;
            CheatState.InventorySize = CheatState.DefaultsCaptured ? CheatState.DefaultInventorySize : 5;
            CheatState.AccentIndex = 0;
            CheatState.ShowTooltips = true;
            CheatState.ShowWatermark = true;
            DeleteRuntimePrefs();
            // Если реальные значения уже захвачены — фиксируем сброс в префах.
            // Иначе оставляем чистое состояние, чтобы первый запуск уровня захватил настоящие дефолты.
            if (CheatState.DefaultsCaptured)
            {
                CheatState.SettingsTouched = true;
                SavePrefs();
            }
            CheatUI.Notify("Настройки сброшены", CheatUI.Warning);
        }

        private static void ClampSettings()
        {
            CheatState.StaminaMax = Mathf.Clamp(CheatState.StaminaMax, 50f, 1000f);
            CheatState.WalkSpeed = Mathf.Clamp(CheatState.WalkSpeed, 2f, 30f);
            CheatState.RunSpeed = Mathf.Clamp(CheatState.RunSpeed, 4f, 40f);
            CheatState.PlayerHeight = Mathf.Clamp(CheatState.PlayerHeight, 3f, 15f);
            CheatState.JumpHeight = Mathf.Clamp(CheatState.JumpHeight, 1f, 10f);
            CheatState.Reach = CheatState.Reach > 0f ? Mathf.Clamp(CheatState.Reach, 1f, 60f) : 5f;
            CheatState.NoclipSpeed = Mathf.Clamp(CheatState.NoclipSpeed, 10f, 120f);
            if (float.IsNaN(CheatState.TimeScale) || float.IsInfinity(CheatState.TimeScale))
            {
                CheatState.TimeScale = 1f;
            }
            CheatState.TimeScale = Mathf.Clamp(CheatState.TimeScale, 0.1f, 4f);
            if (Mathf.Abs(CheatState.TimeScale - 1f) < 0.001f)
            {
                CheatState.TimeScale = 1f;
            }
            CheatState.Fov = Mathf.Clamp(CheatState.Fov, 60f, 120f);
            CheatState.BaldiAnger = Mathf.Clamp(CheatState.BaldiAnger, 0.1f, 10f);
            CheatState.InventorySize = Mathf.Clamp(CheatState.InventorySize, 1, 9);
            CheatState.LightIntensity = Mathf.Clamp(CheatState.LightIntensity, 0.2f, 8f);
            CheatState.SpawnCount = Mathf.Clamp(CheatState.SpawnCount, 1, 12);
            CheatState.MarkerRange = Mathf.Clamp(CheatState.MarkerRange, 10f, 150f);
            int accent = CheatState.AccentIndex % CheatState.Accents.Length;
            if (accent < 0)
            {
                accent += CheatState.Accents.Length;
            }
            CheatState.AccentIndex = accent;
        }

        private static void DeleteRuntimePrefs()
        {
            string[] keys = new string[]
            {
                "oc_version", "oc_god", "oc_stamina", "oc_ytp", "oc_items", "oc_lives",
                "oc_time", "oc_noclip", "oc_noclip_inv", "oc_jump", "oc_look", "oc_light",
                "oc_fog", "oc_freeze", "oc_block", "oc_npcdrag", "oc_invis", "oc_plfreeze", "oc_sort", "oc_evfilter",
                "oc_mark_on", "oc_mark_npc", "oc_mark_item", "oc_mark_nb", "oc_mark_r", "oc_map_npc",
                "oc_win", "oc_win_x", "oc_win_y",
                "oc_light_i", "oc_spawn_n", "oc_stamina_max", "oc_walk", "oc_run",
                "oc_height", "oc_jump_h", "oc_reach", "oc_noclip_s", "oc_timescale", "oc_fov",
                "oc_anger", "oc_inv", "oc_accent", "oc_tips", "oc_mark",
                "oc_autoq", "oc_qual", "oc_pix", "oc_hqdetail", "oc_prim3d"
            };
            for (int i = 0; i < keys.Length; i++)
            {
                PlayerPrefs.DeleteKey(keys[i]);
            }
            PlayerPrefs.Save();
            CheatState.PrefsLoaded = false;
            CheatState.SettingsTouched = false;
            // DefaultsCaptured намеренно не сбрасываем: после сброса в уровне
            // CaptureDefaults не должен снова перезаписать настоящие дефолты читерскими значениями.
        }

        private static void RemoveObsoleteGraphicsPrefs()
        {
            string[] keys = new string[]
            {
                "oc_autoq", "oc_qual", "oc_pix", "oc_hqdetail", "oc_prim3d"
            };
            bool changed = false;
            for (int i = 0; i < keys.Length; i++)
            {
                if (!PlayerPrefs.HasKey(keys[i])) continue;
                PlayerPrefs.DeleteKey(keys[i]);
                changed = true;
            }
            if (changed)
            {
                PlayerPrefs.Save();
            }
        }

        public static void CopySettings()
        {
            try
            {
                GUIUtility.systemCopyBuffer = "OC1|" + SerializeSettings();
                CheatUI.Notify("Конфиг скопирован", CheatUI.Success);
            }
            catch (Exception)
            {
                CheatUI.Notify("Буфер обмена недоступен", CheatUI.Danger);
            }
        }

        public static void PasteSettings()
        {
            string data = null;
            try
            {
                data = GUIUtility.systemCopyBuffer;
            }
            catch (Exception)
            {
                CheatUI.Notify("Буфер обмена недоступен", CheatUI.Danger);
                return;
            }
            if (string.IsNullOrEmpty(data) || !data.StartsWith("OC1|", StringComparison.Ordinal))
            {
                CheatUI.Notify("В буфере нет конфига OpenCode", CheatUI.Warning);
                return;
            }
            data = data.Substring(4);
            // Минимальная проверка целостности: случайный текст не должен сбросить настройки.
            if (data.IndexOf("god=", StringComparison.Ordinal) < 0 ||
                data.IndexOf("walk=", StringComparison.Ordinal) < 0)
            {
                CheatUI.Notify("Конфиг повреждён", CheatUI.Warning);
                return;
            }
            ApplySerializedSettings(data);
            CheatState.SettingsTouched = true;
            SavePrefs();
            CheatUI.Notify("Конфиг вставлен", CheatUI.Success);
        }

        public static void DisableAllCheats()
        {
            CheatState.GodMode = false;
            CheatState.InfiniteStamina = false;
            CheatState.InfiniteYtp = false;
            CheatState.InfiniteItems = false;
            CheatState.InfiniteLives = false;
            CheatState.NoTimeLimit = false;
            CheatState.Noclip = false;
            CheatState.NoclipInvisible = false;
            CheatState.JumpAnywhere = false;
            CheatState.FreeLook = false;
            CheatState.LightEverywhere = false;
            CheatState.NoFog = false;
            CheatState.FreezeNpcs = false;
            CheatState.Invisible = false;
            CheatState.FreezePlayer = false;
            CheatState.BlockRandomEvents = false;
            CheatNpcDrag.Cancel();
            CheatState.NpcDragEnabled = false;
            CheatState.MarkersEnabled = false;
            CheatState.NpcMarkers = false;
            CheatState.ItemMarkers = false;
            CheatState.NotebookMarkers = false;
            CheatState.NpcMapMarkers = false;
            ClearNpcMapIcons();
            ResetTimeScale();
            ResetTimeModifiers();
            CheatState.SettingsTouched = true;
            CheatUI.Notify("Все читы выключены", CheatUI.Warning);
        }

        public static void SaveWindowPosition()
        {
            // Держим заголовок в пределах экрана: иначе после смены разрешения
            // сохранённая позиция может оказаться за границей.
            float maxX = Mathf.Max(8f, Screen.width - CheatUI.WindowRect.width - 8f);
            float maxY = Mathf.Max(8f, Screen.height - CheatUI.WindowRect.height - 8f);
            CheatState.WindowX = Mathf.Clamp(CheatUI.WindowRect.x, 8f, maxX);
            CheatState.WindowY = Mathf.Clamp(CheatUI.WindowRect.y, 8f, maxY);
            CheatState.HasWindowPosition = true;
            PlayerPrefs.SetInt("oc_win", 1);
            PlayerPrefs.SetFloat("oc_win_x", CheatState.WindowX);
            PlayerPrefs.SetFloat("oc_win_y", CheatState.WindowY);
            PlayerPrefs.Save();
        }

        public static void ResetWindowPosition()
        {
            CheatState.HasWindowPosition = false;
            CheatState.WindowX = 0f;
            CheatState.WindowY = 0f;
            CheatUI.WindowReady = false;
            PlayerPrefs.DeleteKey("oc_win");
            PlayerPrefs.DeleteKey("oc_win_x");
            PlayerPrefs.DeleteKey("oc_win_y");
            PlayerPrefs.Save();
            CheatUI.Notify("Окно отцентрировано", CheatUI.Success);
        }

        // ---------------------------------------------------------------- presets

        private const string PresetPrefix = "oc_preset_";

        public static void SavePreset(int slot)
        {
            slot = Mathf.Clamp(slot, 1, 3);
            PlayerPrefs.SetString(PresetPrefix + slot, SerializeSettings());
            PlayerPrefs.Save();
            CheatUI.Notify("Пресет " + slot + " сохранён", CheatUI.Success);
        }

        public static void LoadPreset(int slot)
        {
            slot = Mathf.Clamp(slot, 1, 3);
            string data = PlayerPrefs.GetString(PresetPrefix + slot, "");
            if (string.IsNullOrEmpty(data))
            {
                CheatUI.Notify("Пресет " + slot + " пуст", CheatUI.Warning);
                return;
            }
            ApplySerializedSettings(data);
            CheatState.SettingsTouched = true;
            SavePrefs();
            CheatUI.Notify("Пресет " + slot + " загружен", CheatUI.Success);
        }

        private static string SerializeSettings()
        {
            StringBuilder sb = new StringBuilder();
            AppendPair(sb, "god", CheatState.GodMode ? "1" : "0");
            AppendPair(sb, "stamina", CheatState.InfiniteStamina ? "1" : "0");
            AppendPair(sb, "ytp", CheatState.InfiniteYtp ? "1" : "0");
            AppendPair(sb, "items", CheatState.InfiniteItems ? "1" : "0");
            AppendPair(sb, "lives", CheatState.InfiniteLives ? "1" : "0");
            AppendPair(sb, "time", CheatState.NoTimeLimit ? "1" : "0");
            AppendPair(sb, "noclip", CheatState.Noclip ? "1" : "0");
            AppendPair(sb, "noclip_inv", CheatState.NoclipInvisible ? "1" : "0");
            AppendPair(sb, "jump", CheatState.JumpAnywhere ? "1" : "0");
            AppendPair(sb, "look", CheatState.FreeLook ? "1" : "0");
            AppendPair(sb, "light", CheatState.LightEverywhere ? "1" : "0");
            AppendPair(sb, "fog", CheatState.NoFog ? "1" : "0");
            AppendPair(sb, "freeze", CheatState.FreezeNpcs ? "1" : "0");
            AppendPair(sb, "block", CheatState.BlockRandomEvents ? "1" : "0");
            AppendPair(sb, "npcdrag", CheatState.NpcDragEnabled ? "1" : "0");
            AppendPair(sb, "invis", CheatState.Invisible ? "1" : "0");
            AppendPair(sb, "mark_on", CheatState.MarkersEnabled ? "1" : "0");
            AppendPair(sb, "mark_npc", CheatState.NpcMarkers ? "1" : "0");
            AppendPair(sb, "mark_item", CheatState.ItemMarkers ? "1" : "0");
            AppendPair(sb, "mark_nb", CheatState.NotebookMarkers ? "1" : "0");
            AppendPair(sb, "map_npc", CheatState.NpcMapMarkers ? "1" : "0");
            AppendPair(sb, "mark_r", F(CheatState.MarkerRange));
            AppendPair(sb, "plfreeze", CheatState.FreezePlayer ? "1" : "0");
            AppendPair(sb, "sort", CheatState.SortItemsByType ? "1" : "0");
            AppendPair(sb, "evfilter", CheatState.EventsOnlyAvailable ? "1" : "0");
            AppendPair(sb, "light_i", F(CheatState.LightIntensity));
            AppendPair(sb, "spawn_n", CheatState.SpawnCount.ToString(CultureInfo.InvariantCulture));
            AppendPair(sb, "stamina_max", F(CheatState.StaminaMax));
            AppendPair(sb, "walk", F(CheatState.WalkSpeed));
            AppendPair(sb, "run", F(CheatState.RunSpeed));
            AppendPair(sb, "height", F(CheatState.PlayerHeight));
            AppendPair(sb, "jump_h", F(CheatState.JumpHeight));
            AppendPair(sb, "reach", F(CheatState.Reach));
            AppendPair(sb, "noclip_s", F(CheatState.NoclipSpeed));
            AppendPair(sb, "timescale", F(CheatState.TimeScale));
            AppendPair(sb, "fov", F(CheatState.Fov));
            AppendPair(sb, "anger", F(CheatState.BaldiAnger));
            AppendPair(sb, "inv", CheatState.InventorySize.ToString(CultureInfo.InvariantCulture));
            AppendPair(sb, "accent", CheatState.AccentIndex.ToString(CultureInfo.InvariantCulture));
            AppendPair(sb, "tips", CheatState.ShowTooltips ? "1" : "0");
            AppendPair(sb, "mark", CheatState.ShowWatermark ? "1" : "0");
            return sb.ToString();
        }

        private static void ApplySerializedSettings(string data)
        {
            Dictionary<string, string> values = new Dictionary<string, string>();
            string[] pairs = data.Split('|');
            for (int i = 0; i < pairs.Length; i++)
            {
                string[] kv = pairs[i].Split('=');
                if (kv.Length == 2)
                {
                    values[kv[0]] = kv[1];
                }
            }

            CheatState.GodMode = B(values, "god", false);
            CheatState.InfiniteStamina = B(values, "stamina", false);
            CheatState.InfiniteYtp = B(values, "ytp", false);
            CheatState.InfiniteItems = B(values, "items", false);
            CheatState.InfiniteLives = B(values, "lives", false);
            CheatState.NoTimeLimit = B(values, "time", false);
            CheatState.Noclip = B(values, "noclip", false);
            CheatState.NoclipInvisible = B(values, "noclip_inv", false);
            CheatState.JumpAnywhere = B(values, "jump", false);
            CheatState.FreeLook = B(values, "look", false);
            CheatState.LightEverywhere = B(values, "light", false);
            CheatState.NoFog = B(values, "fog", false);
            CheatState.FreezeNpcs = B(values, "freeze", false);
            CheatEvents.SetBlockRandomEvents(B(values, "block", false));
            CheatNpcDrag.Cancel();
            CheatState.NpcDragEnabled = B(values, "npcdrag", false);
            CheatState.Invisible = B(values, "invis", false);
            CheatState.MarkersEnabled = B(values, "mark_on", true);
            CheatState.NpcMarkers = B(values, "mark_npc", false);
            CheatState.ItemMarkers = B(values, "mark_item", false);
            CheatState.NotebookMarkers = B(values, "mark_nb", false);
            CheatState.NpcMapMarkers = B(values, "map_npc", false);
            CheatState.MarkerRange = N(values, "mark_r", 80f);
            CheatState.FreezePlayer = B(values, "plfreeze", false);
            CheatState.SortItemsByType = B(values, "sort", false);
            CheatState.EventsOnlyAvailable = B(values, "evfilter", false);
            CheatState.LightIntensity = N(values, "light_i", 2.2f);
            CheatState.SpawnCount = Mathf.Clamp((int)N(values, "spawn_n", 1), 1, 12);
            CheatState.StaminaMax = N(values, "stamina_max", 100f);
            CheatState.WalkSpeed = N(values, "walk", CheatState.DefaultWalkSpeed);
            CheatState.RunSpeed = N(values, "run", CheatState.DefaultRunSpeed);
            CheatState.PlayerHeight = N(values, "height", CheatState.DefaultPlayerHeight);
            CheatState.JumpHeight = N(values, "jump_h", 3f);
            CheatState.Reach = N(values, "reach", CheatState.DefaultReach);
            CheatState.NoclipSpeed = N(values, "noclip_s", 30f);
            CheatState.TimeScale = N(values, "timescale", 1f);
            CheatState.Fov = N(values, "fov", CheatState.DefaultFov);
            CheatState.BaldiAnger = N(values, "anger", 1f);
            CheatState.InventorySize = Mathf.Clamp((int)N(values, "inv", CheatState.DefaultInventorySize), 1, 9);
            CheatState.AccentIndex = (int)N(values, "accent", 0);
            CheatState.ShowTooltips = B(values, "tips", true);
            CheatState.ShowWatermark = B(values, "mark", true);
            ClampSettings();
            ResetTimeModifiers();
        }

        private static void AppendPair(StringBuilder sb, string key, string value)
        {
            if (sb.Length > 0)
            {
                sb.Append('|');
            }
            sb.Append(key);
            sb.Append('=');
            sb.Append(value);
        }

        private static string F(float value)
        {
            return value.ToString("R", CultureInfo.InvariantCulture);
        }

        private static bool B(Dictionary<string, string> values, string key, bool fallback)
        {
            string value;
            if (!values.TryGetValue(key, out value))
            {
                return fallback;
            }
            return value == "1";
        }

        private static float N(Dictionary<string, string> values, string key, float fallback)
        {
            string value;
            float result;
            if (!values.TryGetValue(key, out value) ||
                !float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out result))
            {
                return fallback;
            }
            return result;
        }

        private static string S(Dictionary<string, string> values, string key, string fallback)
        {
            string value;
            if (!values.TryGetValue(key, out value)) return fallback;
            return value;
        }

        // ---------------------------------------------------------------- caches / names

        public static void RefreshNpcCache()
        {
            EnvironmentController ec = CheatState.Ec;
            if (ec == null)
            {
                CheatState.NpcCache.Clear();
                return;
            }
            const float refreshInterval = 0.4f;
            if (Time.unscaledTime - CheatState.NpcCacheTime < refreshInterval)
            {
                return;
            }
            CheatState.NpcCacheTime = Time.unscaledTime;
            CheatState.NpcCache.Clear();
            for (int i = 0; i < ec.Npcs.Count; i++)
            {
                NPC npc = ec.Npcs[i];
                if (npc != null && npc.gameObject.activeSelf)
                {
                    CheatState.NpcCache.Add(npc);
                }
            }
            PlayerManager pm = CheatState.Player;
            if (pm != null)
            {
                Vector3 p = pm.transform.position;
                CheatState.NpcCache.Sort(delegate(NPC a, NPC b)
                {
                    float da = Vector3.Distance(p, a.transform.position);
                    float db = Vector3.Distance(p, b.transform.position);
                    return da.CompareTo(db);
                });
            }
        }

        public static List<NPC> GetNpcPrefabs()
        {
            if (CheatState.NpcPrefabs.Count > 0 && Time.unscaledTime - CheatState.NpcPrefabCacheTime < 3f)
            {
                return CheatState.NpcPrefabs;
            }
            CheatState.NpcPrefabCacheTime = Time.unscaledTime;
            CheatState.NpcPrefabs.Clear();

            CoreGameManager core = CheatState.Core;
            SceneObject scene = core == null ? null : core.sceneObject;
            if (scene != null)
            {
                if (scene.forcedNpcs != null)
                {
                    for (int i = 0; i < scene.forcedNpcs.Length; i++)
                    {
                        AddNpcPrefab(scene.forcedNpcs[i]);
                    }
                }
                if (scene.potentialNPCs != null)
                {
                    for (int i = 0; i < scene.potentialNPCs.Count; i++)
                    {
                        WeightedNPC weighted = scene.potentialNPCs[i];
                        if (weighted != null)
                        {
                            AddNpcPrefab(weighted.selection);
                        }
                    }
                }
            }

            EnvironmentController ec = CheatState.Ec;
            if (ec != null)
            {
                if (ec.npcsToSpawn != null)
                {
                    for (int i = 0; i < ec.npcsToSpawn.Count; i++)
                    {
                        AddNpcPrefab(ec.npcsToSpawn[i]);
                    }
                }
                if (ec.npcsLeftToSpawn != null)
                {
                    for (int i = 0; i < ec.npcsLeftToSpawn.Count; i++)
                    {
                        AddNpcPrefab(ec.npcsLeftToSpawn[i]);
                    }
                }
            }
            return CheatState.NpcPrefabs;
        }

        private static void AddNpcPrefab(NPC prefab)
        {
            if (prefab == null)
            {
                return;
            }
            for (int i = 0; i < CheatState.NpcPrefabs.Count; i++)
            {
                if (CheatState.NpcPrefabs[i] == prefab ||
                    (CheatState.NpcPrefabs[i] != null && prefab != null && CheatState.NpcPrefabs[i].name == prefab.name))
                {
                    return;
                }
            }
            CheatState.NpcPrefabs.Add(prefab);
        }

        public static List<ItemObject> GetItems()
        {
            if (!CheatState.ItemCacheBuilt || CheatState.ItemCache.Count == 0)
            {
                CheatState.ItemCache.Clear();
                PlayerFileManager pfm = Singleton<PlayerFileManager>.Instance;
                if (pfm != null && pfm.itemObjects != null)
                {
                    for (int i = 0; i < pfm.itemObjects.Count; i++)
                    {
                        ItemObject item = pfm.itemObjects[i];
                        if (item != null && item.itemType != Items.None && item.itemType != Items.placeholder1)
                        {
                            CheatState.ItemCache.Add(item);
                        }
                    }
                    CheatState.ItemCache.Sort(delegate(ItemObject a, ItemObject b)
                    {
                        return string.Compare(ItemName(a), ItemName(b), StringComparison.OrdinalIgnoreCase);
                    });
                }
                CheatState.ItemCacheBuilt = CheatState.ItemCache.Count > 0;
            }
            return CheatState.ItemCache;
        }

        public static string ItemName(ItemObject item)
        {
            if (item == null)
            {
                return "???";
            }
            string russian = RussianItemName(item.itemType);
            if (russian != null)
            {
                return CheatLoc.T(russian);
            }
            string name = null;
            LocalizationManager loc = Singleton<LocalizationManager>.Instance;
            if (loc != null && !string.IsNullOrEmpty(item.nameKey))
            {
                name = loc.GetLocalizedText(item.nameKey);
            }
            if (string.IsNullOrEmpty(name) || name == item.nameKey)
            {
                name = Humanize(item.nameKey);
            }
            return CheatLoc.T(name);
        }

        private static string RussianItemName(Items type)
        {
            switch (type)
            {
                case Items.Bsoda: return "БСода";
                case Items.ZestyBar: return "Энергетический батончик";
                case Items.DoorLock: return "Замок";
                case Items.AlarmClock: return "Будильник";
                case Items.DetentionKey: return "Ключ от кабинета";
                case Items.Quarter: return "Четвертак";
                case Items.Map: return "Карта";
                case Items.Wd40: return "WD-40";
                case Items.Scissors: return "Ножницы";
                case Items.NanaPeel: return "Банановая кожура";
                case Items.DietBsoda: return "Диетическая БСода";
                case Items.Teleporter: return "Телепортёр";
                case Items.ChalkEraser: return "Ластик";
                case Items.PortalPoster: return "Портальный плакат";
                case Items.PrincipalWhistle: return "Свисток директора";
                case Items.Nametag: return "Бейджик";
                case Items.Tape: return "Скотч";
                case Items.Boots: return "Ботинки";
                case Items.GrapplingHook: return "Крюк-кошка";
                case Items.Apple: return "Яблоко";
                case Items.Points: return "Очки YTP";
                case Items.BusPass: return "Проездной";
                case Items.CircleKey: return "Круглый ключ";
                case Items.TriangleKey: return "Треугольный ключ";
                case Items.SquareKey: return "Квадратный ключ";
                case Items.PentagonKey: return "Пятиугольный ключ";
                case Items.HexagonKey: return "Шестиугольный ключ";
                case Items.WeirdKey: return "Странный ключ";
                case Items.InvisibilityElixir: return "Зелье невидимости";
                case Items.ReachExtender: return "Удлинитель руки";
                case Items.StickerPack: return "Пачка наклеек";
                default: return null;
            }
        }

        public static string NpcName(NPC npc)
        {
            if (npc == null)
            {
                return "???";
            }
            string name;
            switch (npc.Character)
            {
                case Character.Baldi: name = "Балди"; break;
                case Character.Playtime: name = "Плейтайм"; break;
                case Character.Crafters: name = "Крафтерс"; break;
                case Character.Bully: name = "Булли"; break;
                case Character.Principal: name = "Директор"; break;
                case Character.Prize: name = "1-й Приз"; break;
                case Character.Sweep: name = "Готта Свип"; break;
                case Character.Cumulo: name = "Облачко"; break;
                case Character.Chalkles: name = "Мел"; break;
                case Character.Beans: name = "Бинс"; break;
                case Character.Pomp: name = "Миссис Помп"; break;
                case Character.LookAt: name = "Тест"; break;
                case Character.DrReflex: name = "Доктор Рефлекс"; break;
                default: return npc.Character.ToString();
            }
            return CheatLoc.T(name);
        }

        private static string Humanize(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return "???";
            }
            string s = key.Replace("Itm_", "").Replace("_", " ");
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (i > 0 && char.IsUpper(c) && !char.IsUpper(s[i - 1]) && s[i - 1] != ' ')
                {
                    sb.Append(' ');
                }
                sb.Append(c);
            }
            return sb.ToString();
        }

        // ---------------------------------------------------------------- prefs

        public static void LoadPrefs()
        {
            // Позицию окна храним отдельно от версии настроек: она нужна и без остальных читов.
            CheatState.HasWindowPosition = PlayerPrefs.GetInt("oc_win", 0) == 1;
            CheatState.WindowX = PlayerPrefs.GetFloat("oc_win_x", 0f);
            CheatState.WindowY = PlayerPrefs.GetFloat("oc_win_y", 0f);
            if (!PlayerPrefs.HasKey("oc_version"))
            {
                return;
            }
            CheatState.PrefsLoaded = true;
            CheatState.DefaultsCaptured = false;
            CheatState.GodMode = PlayerPrefs.GetInt("oc_god", 0) == 1;
            CheatState.InfiniteStamina = PlayerPrefs.GetInt("oc_stamina", 0) == 1;
            CheatState.InfiniteYtp = PlayerPrefs.GetInt("oc_ytp", 0) == 1;
            CheatState.InfiniteItems = PlayerPrefs.GetInt("oc_items", 0) == 1;
            CheatState.InfiniteLives = PlayerPrefs.GetInt("oc_lives", 0) == 1;
            CheatState.NoTimeLimit = PlayerPrefs.GetInt("oc_time", 0) == 1;
            CheatState.Noclip = PlayerPrefs.GetInt("oc_noclip", 0) == 1;
            CheatState.NoclipInvisible = PlayerPrefs.GetInt("oc_noclip_inv", 0) == 1;
            CheatState.JumpAnywhere = PlayerPrefs.GetInt("oc_jump", 0) == 1;
            CheatState.FreeLook = PlayerPrefs.GetInt("oc_look", 0) == 1;
            CheatState.LightEverywhere = PlayerPrefs.GetInt("oc_light", 0) == 1;
            CheatState.NoFog = PlayerPrefs.GetInt("oc_fog", 0) == 1;
            // Freeze NPCs не восстанавливаем из сейва: включённая с прошлого
            // запуска заморозка оставляет Балди застывшим на старте этажа,
            // и его приветствие не запускается. Тоггл действует только в сессии.
            CheatState.FreezeNpcs = false;
            CheatState.BlockRandomEvents = PlayerPrefs.GetInt("oc_block", 0) == 1;
            CheatState.NpcDragEnabled = PlayerPrefs.GetInt("oc_npcdrag", 0) == 1;
            CheatState.Invisible = PlayerPrefs.GetInt("oc_invis", 0) == 1;
            CheatState.FreezePlayer = PlayerPrefs.GetInt("oc_plfreeze", 0) == 1;
            CheatState.SortItemsByType = PlayerPrefs.GetInt("oc_sort", 0) == 1;
            CheatState.EventsOnlyAvailable = PlayerPrefs.GetInt("oc_evfilter", 0) == 1;
            CheatState.MarkersEnabled = !PlayerPrefs.HasKey("oc_mark_on") || PlayerPrefs.GetInt("oc_mark_on", 1) == 1;
            CheatState.NpcMarkers = PlayerPrefs.GetInt("oc_mark_npc", 0) == 1;
            CheatState.ItemMarkers = PlayerPrefs.GetInt("oc_mark_item", 0) == 1;
            CheatState.NotebookMarkers = PlayerPrefs.GetInt("oc_mark_nb", 0) == 1;
            CheatState.NpcMapMarkers = PlayerPrefs.GetInt("oc_map_npc", 0) == 1;
            CheatState.MarkerRange = PlayerPrefs.GetFloat("oc_mark_r", 80f);
            CheatState.LightIntensity = PlayerPrefs.GetFloat("oc_light_i", 2.2f);
            CheatState.SpawnCount = Mathf.Clamp(PlayerPrefs.GetInt("oc_spawn_n", 1), 1, 12);
            CheatState.StaminaMax = PlayerPrefs.GetFloat("oc_stamina_max", 100f);
            CheatState.WalkSpeed = PlayerPrefs.GetFloat("oc_walk", 8f);
            CheatState.RunSpeed = PlayerPrefs.GetFloat("oc_run", 12f);
            CheatState.PlayerHeight = PlayerPrefs.GetFloat("oc_height", 5f);
            CheatState.JumpHeight = PlayerPrefs.GetFloat("oc_jump_h", 3f);
            CheatState.Reach = PlayerPrefs.HasKey("oc_reach") ? PlayerPrefs.GetFloat("oc_reach", 5f) : 5f;
            CheatState.NoclipSpeed = PlayerPrefs.GetFloat("oc_noclip_s", 30f);
            CheatState.TimeScale = PlayerPrefs.GetFloat("oc_timescale", 1f);
            CheatState.Fov = PlayerPrefs.GetFloat("oc_fov", 60f);
            CheatState.BaldiAnger = PlayerPrefs.GetFloat("oc_anger", 1f);
            CheatState.InventorySize = Mathf.Clamp(PlayerPrefs.GetInt("oc_inv", 5), 1, 9);
            CheatState.AccentIndex = PlayerPrefs.GetInt("oc_accent", 0);
            CheatState.ShowTooltips = PlayerPrefs.GetInt("oc_tips", 1) == 1;
            CheatState.ShowWatermark = PlayerPrefs.GetInt("oc_mark", 1) == 1;
            // v2: 0 — авто по языку системы. Старые настройки 0/1 означали
            // русский/английский, поэтому переносим их без потери выбора.
            int language;
            if (PlayerPrefs.HasKey("oc_lang_v2"))
            {
                language = PlayerPrefs.GetInt("oc_lang_v2", CheatLoc.AutoIndex);
            }
            else if (PlayerPrefs.HasKey("oc_lang"))
            {
                language = PlayerPrefs.GetInt("oc_lang", 0) == 1
                    ? CheatLoc.EnglishIndex : CheatLoc.RussianIndex;
            }
            else
            {
                language = CheatLoc.AutoIndex;
            }
            CheatState.Language = CheatLoc.ClampLanguage(language);
            CheatLoc.Reload();
            // Не пересобираем GUI-стили в Awake: GUI.skin доступен только внутри OnGUI.
            // Стили будут создано/перестроены при первом отрисовывании меню.
            // Удалённые в 2.2.0 графические режимы больше не читаются и очищаются.
            RemoveObsoleteGraphicsPrefs();
            ClampSettings();
        }

        public static void SetLanguage(int index)
        {
            CheatState.Language = CheatLoc.ClampLanguage(index);
            CheatState.SettingsTouched = true;
            CheatLoc.Reload();
            CheatUI.RebuildFonts();
            SavePrefs();
        }

        public static void SavePrefs()
        {
            PlayerPrefs.SetInt("oc_version", 1);
            PlayerPrefs.SetInt("oc_lang_v2", CheatState.Language);
            // Legacy key for older plugin builds: 0 = Russian, 1 = English.
            PlayerPrefs.SetInt("oc_lang", CheatLoc.ResolvedIndex == CheatLoc.EnglishIndex ? 1 : 0);
            PlayerPrefs.SetInt("oc_god", CheatState.GodMode ? 1 : 0);
            PlayerPrefs.SetInt("oc_stamina", CheatState.InfiniteStamina ? 1 : 0);
            PlayerPrefs.SetInt("oc_ytp", CheatState.InfiniteYtp ? 1 : 0);
            PlayerPrefs.SetInt("oc_items", CheatState.InfiniteItems ? 1 : 0);
            PlayerPrefs.SetInt("oc_lives", CheatState.InfiniteLives ? 1 : 0);
            PlayerPrefs.SetInt("oc_time", CheatState.NoTimeLimit ? 1 : 0);
            PlayerPrefs.SetInt("oc_noclip", CheatState.Noclip ? 1 : 0);
            PlayerPrefs.SetInt("oc_noclip_inv", CheatState.NoclipInvisible ? 1 : 0);
            PlayerPrefs.SetInt("oc_jump", CheatState.JumpAnywhere ? 1 : 0);
            PlayerPrefs.SetInt("oc_look", CheatState.FreeLook ? 1 : 0);
            PlayerPrefs.SetInt("oc_light", CheatState.LightEverywhere ? 1 : 0);
            PlayerPrefs.SetInt("oc_fog", CheatState.NoFog ? 1 : 0);
            // Не сохраняем FreezeNpcs между запусками (см. LoadPrefs), заодно
            // сбрасываем старое значение у тех, у кого оно уже записано.
            PlayerPrefs.SetInt("oc_freeze", 0);
            PlayerPrefs.SetInt("oc_block", CheatState.BlockRandomEvents ? 1 : 0);
            PlayerPrefs.SetInt("oc_npcdrag", CheatState.NpcDragEnabled ? 1 : 0);
            PlayerPrefs.SetInt("oc_invis", CheatState.Invisible ? 1 : 0);
            PlayerPrefs.SetInt("oc_plfreeze", CheatState.FreezePlayer ? 1 : 0);
            PlayerPrefs.SetInt("oc_sort", CheatState.SortItemsByType ? 1 : 0);
            PlayerPrefs.SetInt("oc_evfilter", CheatState.EventsOnlyAvailable ? 1 : 0);
            PlayerPrefs.SetInt("oc_mark_on", CheatState.MarkersEnabled ? 1 : 0);
            PlayerPrefs.SetInt("oc_mark_npc", CheatState.NpcMarkers ? 1 : 0);
            PlayerPrefs.SetInt("oc_mark_item", CheatState.ItemMarkers ? 1 : 0);
            PlayerPrefs.SetInt("oc_mark_nb", CheatState.NotebookMarkers ? 1 : 0);
            PlayerPrefs.SetInt("oc_map_npc", CheatState.NpcMapMarkers ? 1 : 0);
            PlayerPrefs.SetFloat("oc_mark_r", CheatState.MarkerRange);
            PlayerPrefs.SetFloat("oc_light_i", CheatState.LightIntensity);
            PlayerPrefs.SetInt("oc_spawn_n", CheatState.SpawnCount);
            PlayerPrefs.SetFloat("oc_stamina_max", CheatState.StaminaMax);
            PlayerPrefs.SetFloat("oc_walk", CheatState.WalkSpeed);
            PlayerPrefs.SetFloat("oc_run", CheatState.RunSpeed);
            PlayerPrefs.SetFloat("oc_height", CheatState.PlayerHeight);
            PlayerPrefs.SetFloat("oc_jump_h", CheatState.JumpHeight);
            PlayerPrefs.SetFloat("oc_reach", CheatState.Reach);
            PlayerPrefs.SetFloat("oc_noclip_s", CheatState.NoclipSpeed);
            PlayerPrefs.SetFloat("oc_timescale", CheatState.TimeScale);
            PlayerPrefs.SetFloat("oc_fov", CheatState.Fov);
            PlayerPrefs.SetFloat("oc_anger", CheatState.BaldiAnger);
            PlayerPrefs.SetInt("oc_inv", CheatState.InventorySize);
            PlayerPrefs.SetInt("oc_accent", CheatState.AccentIndex);
            PlayerPrefs.SetInt("oc_tips", CheatState.ShowTooltips ? 1 : 0);
            PlayerPrefs.SetInt("oc_mark", CheatState.ShowWatermark ? 1 : 0);
            if (CheatState.HasWindowPosition)
            {
                PlayerPrefs.SetInt("oc_win", 1);
                PlayerPrefs.SetFloat("oc_win_x", CheatState.WindowX);
                PlayerPrefs.SetFloat("oc_win_y", CheatState.WindowY);
            }
            PlayerPrefs.Save();
        }
    }
}
