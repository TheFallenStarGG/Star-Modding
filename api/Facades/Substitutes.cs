using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;

namespace StardewModdingAPI.Framework.ModLoading.Rewriters
{
    public static class Substitutes
    {
        private static object Player => Reach.Get<object>(Reach.Find("StardewValley.Game1"), "player");

        public static int DiscreteColorPicker_getSelectionFromColor(Color color) =>
            Reach.Call<int>(Picker(), "getSelectionFromColor", color);

        public static Color DiscreteColorPicker_getColorFromSelection(int selection) =>
            Reach.Call<Color>(Picker(), "getColorFromSelection", selection);

        private static object Picker()
        {
            var picker = RuntimeHelpers.GetUninitializedObject(Reach.Find("StardewValley.Menus.DiscreteColorPicker"));
            Reach.Set(picker, "totalColors", 21);
            return picker;
        }

        public static void Farmer_rotatePantStyle(object farmer, int direction, object validIds) =>
            Reach.Call(farmer, "rotatePantStyle", direction, validIds);

        public static object Multiplayer_farmerRoots(object multiplayer) => Reach.Call<object>(multiplayer, "farmerRoots");

        public static float Furniture_getScaleSize(object furniture) => Reach.Call<float>(furniture, "getScaleSizeForMenu");

        public static float RandomizedPlantFurniture_getScaleSize(object furniture) => Reach.Call<float>(furniture, "getScaleSizeForMenu");

        public static object ISoundBank_GetCueDefinition(object bank, string name) => Cue(bank, name);

        public static object SoundBankWrapper_GetCueDefinition(object bank, string name) => Cue(bank, name);

        public static object DummySoundBank_GetCueDefinition(object bank, string name) => null;

        private static object Cue(object bank, string name)
        {
            try
            {
                return Reach.Call<object>(Reach.Get<object>(bank, "soundBank"), "GetCueDefinition", name);
            }
            catch (Exception e)
            {
                Log.Once("Could not find the sound " + name + ": " + e.Message);
                return null;
            }
        }

        public static object SaveGame_TryReadSaveFile(string file, string suffix, ref string error)
        {
            var args = new object[] { file, suffix, false, false, null };
            var save = Reach.Call<object>(Reach.Find("StardewValley.SaveGame"), "TryReadSaveFile", args);
            error = (string)args[4];
            return save;
        }

        public static object SaveGame_TryReadSaveFileWithFallback(string file, ref string error, ref bool recovered)
        {
            var args = new object[] { file, false, false, null, false };
            var save = Reach.Call<object>(Reach.Find("StardewValley.SaveGame"), "TryReadSaveFileWithFallback", args);
            error = (string)args[3];
            recovered = (bool)args[4];
            return save;
        }

        public static object SaveGame_getLoadEnumerator(string file) =>
            Reach.Call<object>(Reach.Find("StardewValley.SaveGame"), "getLoadEnumerator", file, false, false);

        public static bool SaveGame_IsNewGameSaveNameCollision(string name) =>
            Reach.Call<bool>(Reach.Find("StardewValley.SaveGame"), "IsNewGameSaveNameCollision", name, "");

        public static bool CarpenterMenu_get_readOnly(object menu) => !Reach.Get<bool>(menu, "buildButton.visible");

        public static void CarpenterMenu_SetNewActiveBlueprint(object menu, int index)
        {
            Reach.Set(menu, "currentBlueprintIndex", index);
            Reach.Call(menu, "setNewActiveBlueprint");
        }

        public static void CarpenterMenu_SetNewActiveBlueprint(object menu, object blueprint)
        {
            var index = Reach.Get<IList>(menu, "blueprints").IndexOf(blueprint);
            if (index >= 0) CarpenterMenu_SetNewActiveBlueprint(menu, index);
        }

        public static bool CarpenterMenu_CanBuildCurrentBlueprint(object menu) =>
            Reach.Call<bool>(menu, "DoesFarmerHaveEnoughResourcesToBuild");

        public static object InventoryPage_takeHeldItem(object page)
        {
            var item = Reach.Get<object>(page, "heldItem");
            Reach.Set(page, "heldItem", null);
            return item;
        }

        public static void InventoryPage_setHeldItem(object page, object item) => Reach.Set(page, "heldItem", item);

        public static bool InventoryPage_checkHeldItem(object page, object check)
        {
            var item = Reach.Get<object>(page, "heldItem");
            return check is Delegate test ? (bool)test.DynamicInvoke(item) : item != null;
        }

        public static void MenuWithInventory_DropHeldItem(object menu)
        {
            var item = Reach.Get<object>(menu, "heldItem");
            if (item == null) return;
            var player = Player;
            var left = Reach.Call<object>(player, "addItemToInventory", item);
            if (left != null)
            {
                Reach.Call(Reach.Find("StardewValley.Game1"), "createItemDebris",
                    left, Reach.Call<object>(player, "getStandingPosition"), -1, null, -1, false);
            }
            Reach.Set(menu, "heldItem", null);
        }

        public static void MenuWithInventory_RescueHeldItemOnExit(object menu) => MenuWithInventory_DropHeldItem(menu);

        public static bool ItemGrabMenu_CanHaveColorPicker(object menu) => Reach.Get<object>(menu, "chestColorPicker") != null;

        public static object CraftingPage_GetRecipesToDisplay(object page)
        {
            var names = new List<string>();
            foreach (IDictionary recipes in Reach.Get<IList>(page, "pagesOfCraftingRecipes"))
            {
                foreach (var recipe in recipes.Values) names.Add(Reach.Get<string>(recipe, "name"));
            }
            return names;
        }

        public static object CharacterCustomization_GetValidShirtIds(object menu) => Choosable("shirtData");

        public static object CharacterCustomization_GetValidPantsIds(object menu) => Choosable("pantsData");

        private static List<string> Choosable(string data)
        {
            var found = new List<string>();
            foreach (DictionaryEntry entry in Reach.Get<IDictionary>(Reach.Find("StardewValley.Game1"), data))
            {
                if (Reach.Get<bool>(entry.Value, "CanChooseDuringCharacterCustomization")) found.Add((string)entry.Key);
            }
            return found;
        }

        public static bool DialogueBox_shouldDrawFriendshipJewel(object box) =>
            !Reach.Get<Rectangle>(box, "friendshipJewel").Equals(Rectangle.Empty);

        public static void SocialPage__SelectSlot(object page, object entry)
        {
            var index = Reach.Get<IList>(page, "SocialEntries").IndexOf(entry);
            var slots = Reach.Get<IList>(page, "characterSlots");
            if (index >= 0 && index < slots.Count) Reach.Call(page, "_SelectSlot", slots[index]);
        }

        public static void ShopMenu_UseNoTabs(object menu) => Reach.Get<IList>(menu, "tabButtons").Clear();

        public static object QuestLog_GetAllQuests(object menu) => Reach.Get<object>(menu, "quests");

        public static bool QuestLog_NeedsScroll(object menu) => Reach.Get<bool>(menu, "scrollbarVisible");

        public static int ShippingMenu_getCategoryIndexForObject(object menu, object item) =>
            item != null && Reach.Find("StardewValley.Object").IsInstanceOfType(item)
                ? Reach.Call<int>(menu, "getCategoryIndexForObject", item)
                : 4;

        public static bool ShippingMenu_CanReceiveInput(object menu) =>
            Reach.Get<int>(menu, "introTimer") <= 0 && !Reach.Get<bool>(menu, "outro");

        public static bool LevelUpMenu_CanReceiveInput(object menu) => true;

        public static object SkillsPage_New(int x, int y, int width, int height) =>
            Reach.Make("StardewValley.Menus.SkillsPage", x, y, width, height, 1f, 1f);

        public static object CollectionsPage_New(int x, int y, int width, int height) =>
            Reach.Make("StardewValley.Menus.CollectionsPage", x, y, width, height, 1f, 1f, x);

        private static Type Game => Reach.Find("StardewValley.Game1");

        public static object CharacterCustomization_GetOrCreateDisplayFarmer(object menu)
        {
            var source = Reach.Path(menu, "source").ToString();
            return source == "ClothesDye" || source == "DyePots" ? Reach.Call<object>(Player, "CreateFakeEventFarmer") : Player;
        }

        public static bool CharacterCustomization_canLeaveMenu(object menu)
        {
            var source = Reach.Path(menu, "source").ToString();
            if (source == "ClothesDye" || source == "DyePots") return true;
            var player = Player;
            return !string.IsNullOrEmpty(Reach.Get<string>(player, "Name"))
                && !string.IsNullOrEmpty(Reach.Get<string>(player, "farmName.Value"))
                && !string.IsNullOrEmpty(Reach.Get<string>(player, "favoriteThing.Value"));
        }

        public static List<KeyValuePair<string, string>> CharacterCustomization_GetPetTypesAndBreeds(object menu)
        {
            var found = new List<KeyValuePair<string, string>>();
            foreach (DictionaryEntry pet in Reach.Get<IDictionary>(Game, "petData"))
            {
                foreach (var breed in Reach.Get<IEnumerable>(pet.Value, "Breeds"))
                {
                    if (Reach.Get<bool>(breed, "CanBeChosenAtStart")) found.Add(new KeyValuePair<string, string>((string)pet.Key, Reach.Get<string>(breed, "Id")));
                }
            }
            return found;
        }

        public static string CharacterCustomization_GetFarmTypeTooltip(object menu, string key)
        {
            var text = Reach.Call<string>(Reach.Path(Game, "content"), "LoadString", key);
            var parts = text.Split(new[] { '_' }, 2);
            return parts.Length == 1 || parts[1].Length == 0 ? parts[0] + "_ " : text;
        }

        public static List<string> CharacterCustomization_GetValidClothingIds<T>(object menu, string equipped, IDictionary<string, T> data, Func<T, bool> canChoose)
        {
            var found = new List<string>();
            foreach (var entry in data)
            {
                if (entry.Key == equipped || canChoose(entry.Value)) found.Add(entry.Key);
            }
            return found;
        }

        public static object AnimalPage_GetSocialEntry(object page, int index)
        {
            var count = Reach.Get<IList>(page, "AnimalEntries").Count;
            if (count == 0) return null;
            return Reach.Call<object>(page, "GetAnimalEntry", Math.Max(0, Math.Min(index, count - 1)));
        }

        public static void AnimalPage__SelectSlot(object page, object entry)
        {
            var entries = Reach.Get<IList>(page, "AnimalEntries");
            var slots = Reach.Get<IList>(page, "characterSlots");
            var name = Reach.Get<string>(entry, "InternalName");
            for (var i = 0; i < entries.Count && i < slots.Count; i++)
            {
                if (Reach.Get<string>(entries[i], "InternalName") != name) continue;
                Reach.Call(page, "_SelectSlot", slots[i]);
                return;
            }
        }

        public static bool SocialPage_isCharacterSlotClickable(object page, int index)
        {
            var entries = Reach.Get<IList>(page, "SocialEntries");
            if (index < 0 || index >= entries.Count) return false;
            var entry = entries[index];
            return !Reach.Get<bool>(entry, "IsPlayer") && !Reach.Get<bool>(entry, "IsChild") && Reach.Get<bool>(entry, "IsMet");
        }

        public static string BlueprintEntry_get_DisplayNameForGeneralType(object entry) => Reach.Get<string>(entry, "DisplayName");

        public static string BlueprintEntry_get_TokenizedDisplayName(object entry) => Reach.Get<string>(entry, "DisplayName");

        public static string BlueprintEntry_get_TokenizedDisplayNameForGeneralType(object entry) => Reach.Get<string>(entry, "DisplayName");

        // Android never restricts where the builder view can go, so every tile counts as reachable
        public static bool CarpenterMenu_ConfirmBuildingAccessibility(object menu, Vector2 tile) => true;

        public static bool CarpenterMenu_VerifyTileAccessibility(object menu, int x, int y, Vector2 origin) => true;

        public static bool InventoryPage_ShouldShowJunimoNoteIcon()
        {
            var player = Player;
            var host = Reach.Path(Game, "MasterPlayer");
            bool Mail(object farmer, string id) => Reach.Call<bool>(farmer, "hasOrWillReceiveMail", id);
            if (!Mail(player, "canReadJunimoText") || Mail(player, "JojaMember")) return false;
            if (!Reach.Call<bool>(host, "hasCompletedCommunityCenter")) return true;
            return Mail(player, "hasSeenAbandonedJunimoNote") && !Mail(host, "ccMovieTheater");
        }

        public static object ItemGrabMenu_New(object menu)
        {
            var made = Reach.Make("StardewValley.Menus.ItemGrabMenu",
                Reach.Path(menu, "ItemsToGrabMenu.actualInventory"),
                Reach.Path(menu, "reverseGrab"),
                Reach.Path(menu, "showReceivingMenu"),
                Reach.Path(menu, "inventory.highlightMethod"),
                Reach.Path(menu, "behaviorFunction"),
                Reach.Path(menu, "message"),
                Reach.Path(menu, "behaviorOnItemGrab"),
                false,
                Reach.Path(menu, "canExitOnKey"),
                Reach.Path(menu, "playRightClickSound"),
                Reach.Path(menu, "allowRightClick"),
                Reach.Path(menu, "organizeButton") != null,
                Reach.Path(menu, "source"),
                Reach.Path(menu, "sourceItem"),
                Reach.Path(menu, "whichSpecialButton"),
                Reach.Path(menu, "context"));
            Reach.Set(made, "context", Reach.Path(menu, "context"));
            return made;
        }

        public static void MenuWithInventory_receiveRightClickOnlyToolAttachments(object menu, int x, int y) =>
            Reach.Set(menu, "heldItem", Reach.Call<object>(Reach.Path(menu, "inventory"), "rightClick",
                x, y, Reach.Path(menu, "heldItem"), true, true));

        public static string PondQueryMenu_GetFishTalkSuffix(object fish)
        {
            var tags = Reach.Call<HashSet<string>>(fish, "GetContextTags");
            if (tags.Contains("fish_talk_rude")) return "_Rude";
            if (tags.Contains("fish_talk_stiff")) return "_Stiff";
            if (tags.Contains("fish_talk_demanding")) return "_Demanding";
            foreach (var tag in tags)
            {
                if (!tag.StartsWith("fish_talk_", StringComparison.OrdinalIgnoreCase)) continue;
                var letters = tag.Substring("fish_talk".Length).ToCharArray();
                var upper = false;
                for (var i = 0; i < letters.Length; i++)
                {
                    if (letters[i] == '_') upper = true;
                    else if (upper)
                    {
                        letters[i] = char.ToUpper(letters[i]);
                        upper = false;
                    }
                }
                return new string(letters);
            }
            return "";
        }

        public static bool QuestLog_HasReward(object menu) => ShownQuest(menu, "HasReward");

        public static bool QuestLog_HasMoneyReward(object menu) => ShownQuest(menu, "HasMoneyReward");

        private static bool ShownQuest(object menu, string method)
        {
            var quests = Reach.Get<IList>(menu, "quests");
            var index = Reach.Get<int>(menu, "_currentSelectedQuestIndex");
            return quests != null && index >= 0 && index < quests.Count && Reach.Call<bool>(quests[index], method);
        }

        public static void SaveGame_ensureFolderStructureExists()
        {
            var save = Reach.Find("StardewValley.SaveGame");
            var name = Reach.Call<string>(save, "FilterFileName", Reach.Call<string>(Game, "GetSaveGameName", true))
                + "_" + Reach.Path(Game, "uniqueIDForThisGame");
            System.IO.Directory.CreateDirectory(System.IO.Path.Combine(Reach.Call<string>(Reach.Find("StardewValley.Program"), "GetSavesFolder"), name));
        }
    }
}
