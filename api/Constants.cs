namespace StardewModdingAPI
{
    public enum GamePlatform { Android, Linux, Mac, Windows }

    public enum GameFramework { MonoGame }

    public static class Constants
    {
        public static ISemanticVersion ApiVersion { get; } = new SemanticVersion("4.5.2");
        public static GamePlatform TargetPlatform => GamePlatform.Android;
        public static GameFramework GameFramework => GameFramework.MonoGame;
    }

    public static class Context
    {
        public static bool IsGameLaunched => Hooks.Launched;
        public static bool IsWorldReady => Game.Get<bool>("hasLoadedGame");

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
