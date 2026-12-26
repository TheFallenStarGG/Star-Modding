using System;
using System.IO;
using System.Linq;
using HarmonyLib;

namespace StardewModdingAPI
{
    public enum GamePlatform { Android, Linux, Mac, Windows }

    public enum GameFramework { MonoGame }

    public static class Constants
    {
        public static ISemanticVersion ApiVersion { get; } = new SemanticVersion("4.5.2");
        public static GamePlatform TargetPlatform => GamePlatform.Android;
        public static GameFramework GameFramework => GameFramework.MonoGame;
        public static ISemanticVersion MinimumGameVersion { get; } = new SemanticVersion("1.6.14");
        public static ISemanticVersion MaximumGameVersion => null;
        public static int? MinimumGameBuild => null;

        public static string GamePath
        {
            get
            {
                var location = Game.Assembly.Location;
                return Path.GetDirectoryName(string.IsNullOrEmpty(location) ? typeof(Constants).Assembly.Location : location);
            }
        }

        public static string ContentPath
        {
            get
            {
                var content = (Microsoft.Xna.Framework.Content.ContentManager)Game.Read("content");
                return Path.Combine(GamePath, content.RootDirectory);
            }
        }

        public static string LogDir => Path.GetDirectoryName(Log.Path);

        public static string SavesPath
        {
            get
            {
                var program = Game.Assembly.GetType("StardewValley.Program");
                var method = program == null ? null : AccessTools.Method(program, "GetSavesFolder", Type.EmptyTypes);
                return (string)method?.Invoke(null, null)
                    ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "StardewValley", "Saves");
            }
        }

        public static string DataPath => Path.GetDirectoryName(SavesPath.TrimEnd('/'));

        public static string SaveFolderName
        {
            get
            {
                if (!Context.HasSave) return null;
                var farm = (object)Game.Member(Game.Member(Game.Read("player"), "farmName"), "Value");
                var name = new string(farm.ToString().Where(char.IsLetterOrDigit).ToArray());
                return name + "_" + Game.Read("uniqueIDForThisGame");
            }
        }

        public static string CurrentSavePath => SaveFolderName == null ? null : Path.Combine(SavesPath, SaveFolderName);
    }

    public static class Context
    {
        public static bool IsGameLaunched => Hooks.Launched;
        internal static bool HasSave => Game.Get<bool>("hasLoadedGame");
        public static bool IsWorldReady => Game.Get<bool>("hasLoadedGame") && !(LoadStages.Creating && IsMainPlayer);

        public static bool IsPlayerFree => IsWorldReady && Game.Menu == null
            && !Game.Get<bool>("dialogueUp") && !Game.Get<bool>("eventUp");

        public static bool CanPlayerMove => IsPlayerFree && (bool)Game.Member(Game.Read("player"), "CanMove");
        public static bool IsInDrawLoop => Hooks.Drawing;
        public static bool IsMultiplayer => Game.Get<bool>("IsMultiplayer");
        public static bool IsMainPlayer => Game.Get<bool>("IsMasterGame");
        public static bool IsOnHostComputer => IsMainPlayer;
        public static bool IsSplitScreen => false;
        public static bool HasRemotePlayers => IsMultiplayer;
        public static int ScreenId => 0;

        public static bool HasScreenId(int id)
        {
            return id == 0;
        }
    }
}
