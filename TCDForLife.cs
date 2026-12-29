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
                })
