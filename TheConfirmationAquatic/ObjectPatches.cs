using StardewModdingAPI;
using StardewValley;
using StardewValley.Locations;
using StardewValley.Menus;
using xTile.Dimensions;
using static StardewValley.GameLocation;

namespace TheConfirmationAquatic
{
    internal class ObjectPatches
    {
        // initialized by ModEntry.cs
        public static ModEntry ModInstance;
        public static ModConfig Config;

        public static bool fromConfirmation = false;
        public static GameLocation? locationBeingConfirmed = null;
        public static string[]? actionBeingConfirmed = null;
        public static Farmer? farmerBeingConfirmed = null;
        public static Location? tileLocationBeingConfirmed = null;

        public static bool GameLocation_performAction_Prefix(string[] action, Farmer who, Location tileLocation, StardewValley.GameLocation __instance)
        {
            try
            {
                // If farmer just confirmed, then reset mod state and let normal action occur
                if (fromConfirmation)
                {
                    ModInstance.Monitor.Log("[The Confirmation Aquatic] Got confirmation", LogLevel.Debug);
                    clearState();
                    return true;
                }

                // If confirmations are deactivated, then let normal action occur
                if (Config.ConfirmationLevel == ModEntry.ConfirmationLevel_None)
                {
                    clearState();
                    return true;
                }

                // If not a relevant action, then let normal action occur
                string key1;
                string error;
                if (!ArgUtility.TryGet(action, 0, out key1, out error, name: "string actionType"))
                {
                    clearState();
                    return true;
                }
                ModInstance.Monitor.Log($"[The Confirmation Aquatic] key1 = {key1}", LogLevel.Trace);
                if (key1 != "SpecialWaterDroppable")
                {
                    clearState();
                    return true;
                }
                if (__instance is MineShaft && (__instance as MineShaft ?? new MineShaft()).mineLevel != 100)
                {
                    clearState();
                    return true;
                }

                // If someone else's confirmation is pending, then give up and let normal action occur
                //   but ignore performAction() being called multiple times with same arguments
                // Future improvement: track pending confirmations on a per-farmer basis
                if (
                    __instance.Equals(locationBeingConfirmed)
                        && who.Equals(farmerBeingConfirmed)
                        && tileLocation.Equals(tileLocationBeingConfirmed)
                )
                {
                    ModInstance.Monitor.Log("[The Confirmation Aquatic] Suppressing duplicate call", LogLevel.Debug);
                    return false;
                }
                if (locationBeingConfirmed != null)
                {
                    ModInstance.Monitor.Log("[The Confirmation Aquatic] Mod can't handle overlapping confirmations in multiplayer", LogLevel.Debug);
                    return true;
                }

                // Record mod state
                locationBeingConfirmed = __instance;
                actionBeingConfirmed = action;
                farmerBeingConfirmed = who;
                tileLocationBeingConfirmed = tileLocation;

                // Generate confirmation
                ModInstance.Monitor.Log("[The Confirmation Aquatic] Asking for confirmation", LogLevel.Debug);
                switch (Config.ConfirmationLevel)
                {
                    case ModEntry.ConfirmationLevel_Dialog:
                        __instance.createQuestionDialogue(
                            question: string.Format(ModInstance.Helper.Translation.Get("Question_DropObject"), who.ActiveObject.DisplayName),
                            answerChoices: __instance.createYesNoResponses(),
                            afterDialogueBehavior: new afterQuestionBehavior(dropResponse)
                        );
                        break;
                    case ModEntry.ConfirmationLevel_Warning:
                        Game1.activeClickableMenu = new ConfirmationDialog(
                            string.Format(ModInstance.Helper.Translation.Get("Question_DropObject"), who.ActiveObject.DisplayName),
                            dropConfirmed,
                            dropCanceled
                        );
                        break;
                }

                // Block normal action
                return false;
            }
            catch (Exception ex)
            {
                ModInstance.Monitor.Log($"[The Confirmation Aquatic] GameLocation_performAction_Prefix: {ex.Message} - {ex.StackTrace}", LogLevel.Error);
                return true;
            }
        }

        private static void dropResponse(Farmer who, string responseKey)
        {
            who.canMove = true; // otherwise they get stuck
            if (responseKey.Contains("Yes"))
            {
                dropConfirmed(who);
            }
            else
            {
                dropCanceled(who);
            }
        }

        private static void dropConfirmed(Farmer who)
        {
            // Reset UI state
            Game1.exitActiveMenu();

            // If we lost track of mod state, then give up and exit
            if (locationBeingConfirmed == null)
            {
                ModInstance.Monitor.Log("[The Confirmation Aquatic] Ignoring confirmation (lost track of location)", LogLevel.Error);
                return;
            }
            if (actionBeingConfirmed == null)
            {
                ModInstance.Monitor.Log("[The Confirmation Aquatic] Ignoring confirmation (lost track of action)", LogLevel.Error);
                return;
            }
            if (farmerBeingConfirmed == null)
            {
                ModInstance.Monitor.Log("[The Confirmation Aquatic] Ignoring confirmation (lost track of farmer)", LogLevel.Error);
                return;
            }
            if (tileLocationBeingConfirmed == null)
            {
                ModInstance.Monitor.Log("[The Confirmation Aquatic] Ignoring confirmation (lost track of tile location)", LogLevel.Error);
                return;
            }

            // Indicate that it was confirmed
            fromConfirmation = true;

            // Trigger normal action
            ModInstance.Monitor.Log("[The Confirmation Aquatic] Processing confirmation", LogLevel.Trace);
            locationBeingConfirmed.performAction(
                action: actionBeingConfirmed,
                who: farmerBeingConfirmed,
                tileLocation: tileLocationBeingConfirmed ?? new Location()
            );
        }

        private static void dropCanceled(Farmer who)
        {
            // Reset UI state
            Game1.exitActiveMenu();

            // Reset mod state
            ModInstance.Monitor.Log("[The Confirmation Aquatic] Drop was canceled", LogLevel.Debug);
            fromConfirmation = false;
            locationBeingConfirmed = null;
            actionBeingConfirmed = null;
            farmerBeingConfirmed = null;
            tileLocationBeingConfirmed = null;
        }

        private static void clearState()
        {
            fromConfirmation = false;
            locationBeingConfirmed = null;
            actionBeingConfirmed = null;
            farmerBeingConfirmed = null;
            tileLocationBeingConfirmed = null;
        }
    }
}
