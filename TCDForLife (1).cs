using MelonLoader;
using BoneLib.BoneMenu;
using UnityEngine;

[assembly: MelonInfo(typeof(TCDForLife.TCDForLifeMod), "TCD FOR LIFE", "1.0.1", "TCD")]
[assembly: MelonGame("Stress Level Zero", "BONELAB")]

namespace TCDForLife
{
    /// <summary>
    /// TCD FOR LIFE - standalone BONELAB mod-menu starter.
    ///
    /// These menu entries currently store and display toggle states.
    /// The actual weapon/ammo effects still require game-version-specific
    /// hooks and must be implemented and tested separately.
    /// </summary>
    public class TCDForLifeMod : MelonMod
    {
        private static bool infiniteAmmo;
        private static bool infiniteMagazines;
        private static bool rapidFire;
        private static bool rainbowTracers;

        public override void OnInitializeMelon()
        {
            LoggerInstance.Msg("TCD FOR LIFE is initializing...");
            CreateMenu();
            LoggerInstance.Msg("TCD FOR LIFE menu created.");
        }

        private static void CreateMenu()
        {
            var page = Page.Root.CreatePage("TCD FOR LIFE", Color.white);

            page.CreateBool("Infinite Ammo", Color.white, false, value =>
            {
                infiniteAmmo = value;
                MelonLogger.Msg("Infinite Ammo: " + (value ? "ON" : "OFF"));
            });

            page.CreateBool("Infinite Magazines", Color.white, false, value =>
            {
                infiniteMagazines = value;
                MelonLogger.Msg("Infinite Magazines: " + (value ? "ON" : "OFF"));
            });

            page.CreateBool("Rapid Fire", Color.white, false, value =>
            {
                rapidFire = value;
                MelonLogger.Msg("Rapid Fire: " + (value ? "ON" : "OFF"));
            });

            page.CreateBool("Rainbow Bullet Tracers", Color.white, false, value =>
            {
                rainbowTracers = value;
                MelonLogger.Msg("Rainbow Bullet Tracers: " + (value ? "ON" : "OFF"));
            });

            page.CreateFunction("Show Status", Color.white, () =>
            {
                MelonLogger.Msg(
                    "TCD FOR LIFE | Infinite Ammo=" + infiniteAmmo +
                    " | Infinite Magazines=" + infiniteMagazines +
                    " | Rapid Fire=" + rapidFire +
                    " | Rainbow Tracers=" + rainbowTracers);
            });
        }
    }
}
