using System;
using System.Linq;

namespace StardewModdingAPI.Framework
{
    public class SCore
    {
        private readonly object Toolkit;

        internal object JsonHelper { get; }

        public static SCore Instance { get; } = new SCore();

        private SCore()
        {
            var type = Type.GetType("StardewModdingAPI.Toolkit.ModToolkit, SMAPI.Toolkit");
            if (type == null) return;
            Toolkit = Activator.CreateInstance(type);
            JsonHelper = type.GetProperty("JsonHelper").GetValue(Toolkit);
            var settings = (Newtonsoft.Json.JsonSerializerSettings)JsonHelper.GetType().GetProperty("JsonSettings").GetValue(JsonHelper);
            foreach (var converter in ModJson.Settings.Converters.Reverse())
                settings.Converters.Insert(0, converter);
        }
    }
}
