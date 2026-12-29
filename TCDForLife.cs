using System;
using System.Reflection;
using HarmonyLib;
using BoneLib;
using BoneLib.BoneMenu;
using Il2CppSLZ.Marrow;
using MelonLoader;
using UnityEngine;

[assembly: MelonInfo(typeof(TCDForLife.TCDForLifeMod), "TCD FOR LIFE", "2.0.0", "TCD")]
[assembly: MelonGame("Stress Level Zero", "BONELAB")]

namespace TCDForLife
{
    public class TCDForLifeMod : MelonMod
    {
        private static bool godModeEnabled;
        private static bool flightEnabled;

        private static float flightSpeed = 3f;

        private static bool hasWaypoint;
        private static Vector3 waypointPosition;

        private bool flightErrorLogged;

        public override void OnInitializeMelon()
        {
            CreateMainMenu();
            InstallGodModeHooks();

            LoggerInstance.Msg("TCD FOR LIFE 2.0 initialized.");
        }

        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            hasWaypoint = false;
            LoggerInstance.Msg("TCD: Waypoint cleared for new level.");
        }

        private void CreateMainMenu()
        {
            Page main = Page.Root.CreatePage(
                "TCD FOR LIFE 2.0",
                Color.white);

            main.CreateFunction(
                "Player Features",
                Color.white,
                CreatePlayerPage);

            main.CreateFunction(
                "Movement Features",
                Color.cyan,
                CreateMovementPage);

            main.CreateFunction(
                "Weapon Features",
                Color.yellow,
                CreateWeaponPage);

            main.CreateFunction(
                "Spawn Mod",
                Color.green,
                CreateSpawnPage);

            main.CreateFunction(
                "About",
                Color.white,
                ShowInfo);
        }

        private void CreatePlayerPage()
        {
            Page page = Page.Root.CreatePage(
                "TCD Player Features",
                Color.white);

            page.CreateBool(
                "God Mode",
                Color.green,
                false,
                value =>
                {
                    godModeEnabled = value;

                    LoggerInstance.Msg(
                        "TCD God Mode: " +
                        (value ? "ON" : "OFF"));
                });
        }

        private void CreateMovementPage()
        {
            Page page = Page.Root.CreatePage(
                "TCD Movement",
                Color.cyan);

            page.CreateBool(
                "Joystick Flight",
                Color.cyan,
                false,
                value =>
                {
                    flightEnabled = value;
                    flightErrorLogged = false;

                    LoggerInstance.Msg(
                        "TCD Flight: " +
                        (value ? "ON" : "OFF"));
                });

            page.CreateFunction(
                "Flight Speed +0.5",
                Color.white,
                () => ChangeFlightSpeed(0.5f));

            page.CreateFunction(
                "Flight Speed -0.5",
                Color.white,
                () => ChangeFlightSpeed(-0.5f));

            page.CreateFunction(
                "Reset Flight Speed",
                Color.white,
                ResetFlightSpeed);

            page.CreateFunction(
                "Save Waypoint",
                Color.magenta,
                SaveWaypoint);

            page.CreateFunction(
                "Teleport to Waypoint",
                Color.magenta,
                TeleportToWaypoint);
        }

        private void CreateWeaponPage()
        {
            Page page = Page.Root.CreatePage(
                "TCD Weapon Features",
                Color.yellow);

            page.CreateBool(
                "Infinite Ammo",
                Color.white,
                false,
                value => LogNotImplemented("Infinite Ammo", value));

            page.CreateBool(
                "Infinite Magazines",
                Color.white,
                false,
                value => LogNotImplemented("Infinite Magazines", value));

            page.CreateBool(
                "Rapid Fire",
                Color.white,
                false,
                value => LogNotImplemented("Rapid Fire", value));

            page.CreateBool(
                "Rainbow Bullet Tracers",
                Color.white,
                false,
                value => LogNotImplemented("Rainbow Bullet Tracers", value));
        }

        private void CreateSpawnPage()
        {
            Page page = Page.Root.CreatePage(
                "TCD Spawn Mod",
                Color.green);

            page.CreateFunction(
                "Spawn Catalogue",
                Color.white,
                () =>
                {
                    LoggerInstance.Warning(
                        "Spawn catalogue is not connected yet.");
                });

            page.CreateFunction(
                "Spawn Selected Object",
                Color.white,
                () =>
                {
                    LoggerInstance.Warning(
                        "Object selection and spawning are not implemented yet.");
                });
        }

        private void InstallGodModeHooks()
        {
            try
            {
                MethodInfo prefixMethod = typeof(TCDForLifeMod).GetMethod(
                    nameof(GodModePrefix),
                    BindingFlags.Static | BindingFlags.Public);

                HarmonyMethod prefix = new HarmonyMethod(prefixMethod);

                PatchDamageMethod("TAKEDAMAGE", prefix);
                PatchDamageMethod("ApplyKillDamage", prefix);
            }
            catch (Exception ex)
            {
                LoggerInstance.Error(
                    "TCD God Mode hook setup failed: " + ex);
            }
        }

        private void PatchDamageMethod(
            string methodName,
            HarmonyMethod prefix)
        {
            MethodInfo target = AccessTools.Method(
                typeof(Player_Health),
                methodName);

            if (target == null)
            {
                LoggerInstance.Warning(
                    "Could not find Player_Health." + methodName);

                return;
            }

            try
            {
                HarmonyInstance.Patch(
                    target,
                    prefix,
                    null,
                    null,
                    null,
                    null);

                LoggerInstance.Msg(
                    "God Mode hook installed: " + methodName);
            }
            catch (Exception ex)
            {
                LoggerInstance.Error(
                    "Could not patch " + methodName + ": " + ex);
            }
        }

        public static bool GodModePrefix()
        {
            return !godModeEnabled;
        }

        public override void OnFixedUpdate()
        {
            if (!flightEnabled)
                return;

            try
            {
                UpdateFlight();
            }
            catch (Exception ex)
            {
                flightEnabled = false;

                if (!flightErrorLogged)
                {
                    flightErrorLogged = true;

                    LoggerInstance.Error(
                        "Flight stopped because of an error: " + ex);
                }
            }
        }

        private void UpdateFlight()
        {
            RigManager rigManager = Player.RigManager;
            PhysicsRig physicsRig = Player.PhysicsRig;

            if (rigManager == null || physicsRig == null)
                return;

            ControllerRig controllers = rigManager.controllerRig;

            if (controllers == null ||
                controllers.leftController == null ||
                controllers.rightController == null)
                return;

            Camera camera = Camera.main;

            if (camera == null || physicsRig.selfRbs == null)
                return;

            Vector2 movement =
                controllers.leftController.GetThumbStickAxis();

            Vector2 heightInput =
                controllers.rightController.GetThumbStickAxis();

            if (movement.magnitude < 0.2f)
                movement = Vector2.zero;

            float vertical = heightInput.y;

            if (Mathf.Abs(vertical) < 0.2f)
                vertical = 0f;

            Vector3 forward = camera.transform.forward;
            forward.y = 0f;

            if (forward.sqrMagnitude < 0.001f)
                return;

            forward.Normalize();

            Vector3 right = camera.transform.right;
            right.y = 0f;
            right.Normalize();

            Vector3 velocity = Vector3.ClampMagnitude(
                forward * movement.y +
                right * movement.x +
                Vector3.up * vertical,
                1f) * flightSpeed;

            var bodies = physicsRig.selfRbs.GetEnumerator();

            while (bodies.MoveNext())
            {
                Rigidbody body = bodies.Current;

                if (body != null && !body.isKinematic)
                {
                    body.velocity = velocity;
                }
            }
        }

        private void ChangeFlightSpeed(float amount)
        {
            flightSpeed = Mathf.Clamp(
                flightSpeed + amount,
                0.5f,
                10f);

            LoggerInstance.Msg(
                "TCD Flight Speed: " + flightSpeed.ToString("0.0"));
        }

        private void ResetFlightSpeed()
        {
            flightSpeed = 3f;

            LoggerInstance.Msg(
                "TCD Flight Speed reset to 3.0");
        }

        private void SaveWaypoint()
        {
            PhysicsRig physicsRig = Player.PhysicsRig;

            if (physicsRig == null || physicsRig.rbFeet == null)
            {
                LoggerInstance.Warning(
                    "Cannot save waypoint: player feet are unavailable.");

                return;
            }

            waypointPosition = physicsRig.rbFeet.position;
            hasWaypoint = true;

            LoggerInstance.Msg(
                "TCD Waypoint saved: " + waypointPosition);
        }

        private void TeleportToWaypoint()
        {
            if (!hasWaypoint)
            {
                LoggerInstance.Warning(
                    "No waypoint has been saved in this level.");

                return;
            }

            RigManager rigManager = Player.RigManager;

            if (rigManager == null)
            {
                LoggerInstance.Warning(
                    "Player rig is unavailable.");

                return;
            }

            try
            {
                bool success = rigManager.Teleport(
                    waypointPosition,
                    false);

                if (success)
                {
                    LoggerInstance.Msg(
                        "TCD: Teleported to saved waypoint.");
                }
                else
                {
                    LoggerInstance.Warning(
                        "Waypoint teleport failed.");
                }
            }
            catch (Exception ex)
            {
                LoggerInstance.Error(
                    "Waypoint teleport error: " + ex);
            }
        }

        private void LogNotImplemented(
            string feature,
            bool enabled)
        {
            LoggerInstance.Warning(
                feature + " is currently a placeholder.");
        }

        private void ShowInfo()
        {
            LoggerInstance.Msg("==============================");
            LoggerInstance.Msg("TCD FOR LIFE 2.0");
            LoggerInstance.Msg("God Mode: hook setup attempted");
            LoggerInstance.Msg("Joystick Flight: experimental");
            LoggerInstance.Msg("Waypoints: experimental");
            LoggerInstance.Msg("Weapon features: placeholders");
            LoggerInstance.Msg("Spawn system: placeholder");
            LoggerInstance.Msg("==============================");
        }
    }
}
