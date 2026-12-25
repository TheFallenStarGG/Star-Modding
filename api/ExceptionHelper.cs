using System;
using System.Linq;
using System.Reflection;

namespace StardewModdingAPI.Internal
{
    public static class ExceptionHelper
    {
        public static string GetLogSummary(this Exception exception)
        {
            switch (exception)
            {
                case null:
                    return "";
                case TypeLoadException load:
                    return "Failed loading type '" + load.TypeName + "': " + load;
                case ReflectionTypeLoadException reflection:
                    return reflection + "\n" + string.Join("\n", reflection.LoaderExceptions.Select(inner => inner?.ToString()));
                default:
                    return exception.ToString();
            }
        }
    }
}
