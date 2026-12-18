using HarmonyLib;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Integrations.GenericModConfigMenu;
using StardewValley;
using xTile.Dimensions;

namespace TheConfirmationAquatic
{
    public class ModEntry : Mod
    {
        public const string ConfirmationLevel_None = "None";
        public const string ConfirmationLevel_Dialog = "Dialog";
        public const string ConfirmationLevel_Warning = "Warning";

        /*********
        ** Properties
        *********/
        /// <summary>The mod configuration from the player.</summary>
        private ModConfig Config;

        /*********
        ** Public methods
        *********/
        /// <summary>The mod entry point, called after the mod is first loaded.</summary>
        /// <param name="helper">Provides simplified APIs for writing mods.</param>
        public override void Entry(IModHelper helper)
        {
            this.Config = this.Helper.ReadConfig<ModConfig>();

            Helper.Events.GameLoop.GameLaunched += (e, a) => OnGameLaunched(e, a);

            ObjectPatches.ModInstance = this;
            ObjectPatches.Config = this.Config; // private, so must be provided directly

            var harmony = new Harmony(this.ModManifest.UniqueID);
            // detect when player is about to throw something into water
            // need to specify argument types because GameLocation.performAction() is overloaded
            harmony.Patch(
               original: AccessTools.Method(typeof(StardewValley.GameLocation), nameof(StardewValley.GameLocation.performAction), new[] { typeof(string[]), typeof(Farmer) , typeof(Location) } ),
               prefix: new HarmonyMethod(typeof(ObjectPatches), nameof(ObjectPatches.GameLocation_performAction_Prefix))
            );
        }

        /// <summary>Add to Generic Mod Config Menu</summary>
        private void OnGameLaunched(object sender, GameLaunchedEventArgs e)
        {
            // get Generic Mod Config Menu's API (if it's installed)
            var configMenu = this.Helper.ModRegistry.GetApi<IGenericModConfigMenuApi>("spacechase0.GenericModConfigMenu");
            if (configMenu is null)
                return;

            // register mod
            configMenu.Register(
                mod: this.ModManifest,
                reset: () => this.Config = new ModConfig(),
                save: () => this.Helper.WriteConfig(this.Config)
            );

            // add config options
            configMenu.AddTextOption(
                mod: this.ModManifest,
                getValue: () => this.Config.ConfirmationLevel,
                setValue: value => this.Config.ConfirmationLevel = value,
                name: () => Helper.Translation.Get("Options_ConfirmationLevel"),
                allowedValues: new string[] {
                    ConfirmationLevel_None,
                    ConfirmationLevel_Dialog,
                    ConfirmationLevel_Warning
                },
                formatAllowedValue: value => Helper.Translation.Get($"Options_{value}")
            );
        }
    }
}