using System;
using MelonLoader;
using BoneLib.BoneMenu;
using UnityEngine;

[assembly: MelonInfo(typeof(TCDForLife.TCDForLifeMod), "TCD FOR LIFE", "2.0.0", "TCD")]
[assembly: MelonGame("Stress Level Zero", "BONELAB")]

namespace TCDForLife
{
    public class TCDForLifeMod : MelonMod
    {
        private static string selectedCategory = "Guns";
        private static int selectedAmount = 1;

        private static bool infiniteAmmo;
        private static bool infiniteMagazines;
        private static bool rapidFire;
        private static bool rainbowTracers;
        private static bool flyEnabled;

        public override void OnInitializeMelon()
        {
            CreateMenu();
            LoggerInstance.Msg("TCD FOR LIFE 2.0 TEST MENU LOADED!");
        }

        private static void CreateMenu()
        {
            Page main = Page.Root.CreatePage(
                "TCD FOR LIFE 2.0",
                Color.white);

            main.CreateFunction(
                "Weapon Features",
                Color.white,
                CreateWeaponPage);

            main.CreateFunction(
                "Movement Features",
                Color.white,
                CreateMovementPage);

            main.CreateFunction(
                "Spawn Mod",
                Color.white,
                CreateSpawnPage);

            main.CreateFunction(
                "About Test Build",
                Color.white,
                ShowInfo);
        }

        private static void CreateWeaponPage()
        {
            Page page = Page.Root.CreatePage(
                "TCD Weapon Features",
                Color.white);

            page.CreateBool(
                "Infinite Ammo",
                Color.white,
                false,
                value =>
                {
                    infiniteAmmo = value;
                    LogFeature("Infinite Ammo", value);
                });

            page.CreateBool(
                "Infinite Magazines",
                Color.white,
                false,
                value =>
                {
                    infiniteMagazines = value;
                    LogFeature("Infinite Magazines", value);
                });

            page.CreateBool(
                "Rapid Fire",
                Color.white,
                false,
                value =>
                {
                    rapidFire = value;
                    LogFeature("Rapid Fire", value);
                });

            page.CreateBool(
                "Rainbow Bullet Tracers",
                Color.white,
                false,
                value =>
                {
                    rainbowTracers = value;
                    LogFeature("Rainbow Bullet Tracers", value);
                });
        }

        private static void CreateMovementPage()
        {
            Page page = Page.Root.CreatePage(
                "TCD Movement",
                Color.white);

            page.CreateBool(
                "Fly Mod",
                Color.white,
                false,
                value =>
                {
                    flyEnabled = value;
                    LogFeature("Fly Mod", value);
                });

            page.CreateFunction(
                "Flight Controls",
                Color.white,
                () =>
                {
                    MelonLogger.Msg(
                        "[TCD] Planned controls: left joystick movement, right joystick height.");
                });
        }

        private static void CreateSpawnPage()
        {
            Page spawn = Page.Root.CreatePage(
                "TCD Spawn Mod",
                Color.white);

            Page categories = spawn.CreatePage(
                "Spawnable Categories",
                Color.white);

            AddCategory(categories, "Guns");
            AddCategory(categories, "Ammo");
            AddCategory(categories, "Melee");
            AddCategory(categories, "NPCs");
            AddCategory(categories, "Props");
            AddCategory(categories, "Vehicles");
            AddCategory(categories, "Tools");
            AddCategory(categories, "Misc");

            Page amounts = spawn.CreatePage(
                "Spawn Amount",
                Color.white);

            AddAmount(amounts, 1);
            AddAmount(amounts, 10);
            AddAmount(amounts, 20);
            AddAmount(amounts, 50);
            AddAmount(amounts, 1000);
            AddAmount(amounts, 10000);

            spawn.CreateFunction(
                "Show Selection",
                Color.white,
                () =>
                {
                    MelonLogger.Msg(
                        "[TCD] Category: " + selectedCategory +
                        " | Amount: " + selectedAmount);
                });

            spawn.CreateFunction(
                "Spawn Selected",
                Color.white,
                () =>
                {
                    MelonLogger.Warning(
                        "[TCD] Selectable object catalogue and spawn connection are not implemented yet.");
                });
        }

        private static void AddCategory(
            Page page,
            string category)
        {
            page.CreateFunction(
                category,
                Color.white,
                () =>
                {
                    selectedCategory = category;

                    MelonLogger.Msg(
                        "[TCD] Selected category: " + category);
                });
        }

        private static void AddAmount(
            Page page,
            int amount)
        {
            page.CreateFunction(
                amount.ToString(),
                Color.white,
                () =>
                {
                    selectedAmount = amount;

                    MelonLogger.Msg(
                        "[TCD] Selected spawn amount: " + amount);
                });
        }

        private static void LogFeature(
            string feature,
            bool enabled)
        {
            MelonLogger.Msg(
                "[TCD] " + feature +
                (enabled ? " enabled." : " disabled."));

            MelonLogger.Warning(
                "[TCD] Gameplay hook still needs implementation.");
        }

        private static void ShowInfo()
        {
            MelonLogger.Msg("================================");
            MelonLogger.Msg("TCD FOR LIFE 2.0");
            MelonLogger.Msg("QUEST TEST BUILD");
            MelonLogger.Msg("Weapon menu: available");
            MelonLogger.Msg("Movement menu: available");
            MelonLogger.Msg("Spawn menu: available");
            MelonLogger.Msg("Gameplay hooks: not connected");
            MelonLogger.Msg("================================");
        }
    }
}
