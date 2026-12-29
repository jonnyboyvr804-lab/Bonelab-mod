using System;
using MelonLoader;
using BoneLib.BoneMenu;
using UnityEngine;

[assembly: MelonInfo(typeof(TCDForLife.TCDForLifeMod), "TCD FOR LIFE", "1.2.0", "TCD")]
[assembly: MelonGame("Stress Level Zero", "BONELAB")]

namespace TCDForLife
{
    public class TCDForLifeMod : MelonMod
    {
        private static string selectedCategory = "Guns";
        private static int selectedAmount = 1;

        public override void OnInitializeMelon()
        {
            CreateMenu();
            LoggerInstance.Msg("TCD FOR LIFE loaded!");
        }

        private static void CreateMenu()
        {
            Page main = Page.Root.CreatePage("TCD FOR LIFE", Color.white);

            main.CreateFunction("Spawn Mod", Color.white, CreateSpawnPage);

            Page features = main.CreatePage("Features", Color.white);

            features.CreateBool("Infinite Ammo", Color.white, false,
                value => MelonLogger.Msg("[TCD] Infinite Ammo: " + value));

            features.CreateBool("Infinite Magazines", Color.white, false,
                value => MelonLogger.Msg("[TCD] Infinite Magazines: " + value));

            features.CreateBool("Rapid Fire", Color.white, false,
                value => MelonLogger.Msg("[TCD] Rapid Fire: " + value));

            features.CreateBool("Rainbow Bullet Tracers", Color.white, false,
                value => MelonLogger.Msg("[TCD] Rainbow Tracers: " + value));
        }

        private static void CreateSpawnPage()
        {
            Page spawn = Page.Root.CreatePage("TCD Spawn Mod", Color.white);

            Page categories = spawn.CreatePage("Spawnable Categories", Color.white);

            AddCategory(categories, "Guns");
            AddCategory(categories, "Ammo");
            AddCategory(categories, "Melee");
            AddCategory(categories, "NPCs");
            AddCategory(categories, "Props");
            AddCategory(categories, "Misc");

            Page amounts = spawn.CreatePage("Spawn Amount", Color.white);

            AddAmount(amounts, 1);
            AddAmount(amounts, 10);
            AddAmount(amounts, 20);
            AddAmount(amounts, 50);
            AddAmount(amounts, 1000);
            AddAmount(amounts, 10000);

            spawn.CreateFunction("Show Selection", Color.white, () =>
            {
                MelonLogger.Msg(
                    "[TCD] Category: " + selectedCategory +
                    " | Amount: " + selectedAmount);
            });

            spawn.CreateFunction("Spawn Selected", Color.white, () =>
            {
                MelonLogger.Warning(
                    "[TCD] Spawn system is not connected yet.");
            });
        }

        private static void AddCategory(Page page, string category)
        {
            page.CreateFunction(category, Color.white, () =>
            {
                selectedCategory = category;
                MelonLogger.Msg("[TCD] Selected category: " + category);
            });
        }

        private static void AddAmount(Page page, int amount)
        {
            page.CreateFunction(amount.ToString(), Color.white, () =>
            {
                selectedAmount = amount;
                MelonLogger.Msg("[TCD] Selected amount: " + amount);
            });
        }
    }
}
