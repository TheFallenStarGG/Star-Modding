using System.Runtime.CompilerServices;

namespace StardewModdingAPI.Framework.ModLoading.Rewriters.StardewValley_1_6
{
    public abstract class MenuWithInventoryFacade : global::StardewValley.Menus.MenuWithInventory, IRewriteFacade
    {
        private MenuWithInventoryFacade() { }

        // Android has no such setting; remember what the mod asked for so reading it back works
        private static readonly ConditionalWeakTable<object, object> allowExit = new ConditionalWeakTable<object, object>();

        public bool AllowExitWithHeldItem
        {
            get => !allowExit.TryGetValue(this, out var value) || (bool)value;
            set => allowExit.AddOrUpdate(this, value);
        }
    }
}
