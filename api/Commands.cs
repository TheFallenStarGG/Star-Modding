using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using StardewModdingAPI.Events;

namespace StardewModdingAPI
{
    /// <summary>Runs console commands which were typed in the launcher.</summary>
    internal static class CommandQueue
    {
        internal static void Watch(string folder)
        {
            var file = Path.Combine(folder, "commands.txt");
            ((IModEvents)ModEvents.Shared).GameLoop.OneSecondUpdateTicked += (sender, e) =>
            {
                if (!Context.IsWorldReady || !File.Exists(file)) return;
                var lines = File.ReadAllLines(file);
                File.Delete(file);
                foreach (var line in lines)
                {
                    var parts = Regex.Matches(line, "\"([^\"]*)\"|(\\S+)")
                        .Select(match => match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value)
                        .ToArray();
                    if (parts.Length > 0) CommandHelper.Run(parts[0], parts.Skip(1).ToArray());
                }
            };
        }
    }
}
