using System;
using Microsoft.Xna.Framework.Content;

namespace StardewValley
{
    public enum Season { Spring, Summer, Fall, Winter }

    public class WorldDate
    {
        public WorldDate(int year, Season season, int dayOfMonth) { }
    }

    public class LocalizedContentManager : ContentManager
    {
        public enum LanguageCode { en }

        public LocalizedContentManager(IServiceProvider serviceProvider, string rootDirectory) : base(serviceProvider, rootDirectory) { }

        public static LanguageCode CurrentLanguageCode => throw null;
        public static string LanguageCodeString(LanguageCode code) => throw null;
        public override T Load<T>(string assetName) => throw null;
        public virtual T Load<T>(string assetName, LanguageCode language) => throw null;
        public virtual bool DoesAssetExist<T>(string assetName) => throw null;
        public virtual LocalizedContentManager CreateTemporary() => throw null;
    }

    public class Farmer { }
    public class GameLocation { }
    public class Item { }
    public class NPC { }
    public class Object { }
    public class Debris { }
}

namespace StardewValley.Buildings
{
    public class Building { }
}

namespace StardewValley.Menus
{
    public class IClickableMenu { }
}

namespace StardewValley.Objects
{
    public class Chest { }
    public class Furniture { }
}

namespace StardewValley.TerrainFeatures
{
    public class TerrainFeature { }
    public class LargeTerrainFeature { }
}
