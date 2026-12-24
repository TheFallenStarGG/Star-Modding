using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using StardewModdingAPI.Framework.Logging;

namespace StardewModdingAPI
{
    public enum LogLevel { Trace, Debug, Info, Warn, Error, Alert }

    public interface IMod
    {
        IModHelper Helper { get; }
        IMonitor Monitor { get; }
        IManifest ModManifest { get; }
        void Entry(IModHelper helper);
        object GetApi();
        object GetApi(IModInfo mod);
    }

    public abstract class Mod : IMod, IDisposable
    {
        public IModHelper Helper { get; internal set; }
        public IMonitor Monitor { get; internal set; }
        public IManifest ModManifest { get; internal set; }

        public abstract void Entry(IModHelper helper);

        public virtual object GetApi()
        {
            return null;
        }

        public virtual object GetApi(IModInfo mod)
        {
            return null;
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
        }

        ~Mod()
        {
            Dispose(false);
        }
    }

    public interface IMonitor
    {
        bool IsVerbose { get; }
        void Log(string message, LogLevel level = LogLevel.Trace);
        void LogOnce(string message, LogLevel level = LogLevel.Trace);
        void VerboseLog(string message);
        void VerboseLog([InterpolatedStringHandlerArgument("")] ref VerboseLogStringHandler message);
    }

    public interface IModHelper
    {
        string DirectoryPath { get; }
        Events.IModEvents Events { get; }
        IInputHelper Input { get; }
        ITranslationHelper Translation { get; }
        IDataHelper Data { get; }
        IModRegistry ModRegistry { get; }
        IReflectionHelper Reflection { get; }
        ICommandHelper ConsoleCommands { get; }
        IContentPackHelper ContentPacks { get; }
        IGameContentHelper GameContent { get; }
        IModContentHelper ModContent { get; }
        IMultiplayerHelper Multiplayer { get; }
        TConfig ReadConfig<TConfig>() where TConfig : class, new();
        void WriteConfig<TConfig>(TConfig config) where TConfig : class, new();
    }

    public interface IModLinked
    {
        string ModID { get; }
    }

    public interface IInputHelper : IModLinked
    {
        bool IsDown(SButton button);
        SButtonState GetState(SButton button);
        void Suppress(SButton button);
        void SuppressActiveKeybinds(Utilities.KeybindList keybindList);
        bool IsSuppressed(SButton button);
        void Press(SButton button);
        void SuppressScrollWheel();
        ICursorPosition GetCursorPosition();
    }

    public interface IModInfo
    {
        IManifest Manifest { get; }
        bool IsContentPack { get; }
    }

    public interface IModRegistry : IModLinked
    {
        IEnumerable<IModInfo> GetAll();
        IModInfo Get(string uniqueID);
        bool IsLoaded(string uniqueID);
        IModInfo GetFromNamespacedId(string id, bool allowSubkey = false);
        object GetApi(string uniqueID);
        TInterface GetApi<TInterface>(string uniqueID) where TInterface : class;
    }
}

namespace StardewModdingAPI.Framework.Logging
{
    [InterpolatedStringHandler]
    public struct VerboseLogStringHandler
    {
        private readonly StringBuilder text;

        public VerboseLogStringHandler(int literalLength, int formattedCount, IMonitor monitor, out bool shouldAppend)
        {
            shouldAppend = monitor.IsVerbose;
            text = shouldAppend ? new StringBuilder(literalLength) : null;
        }

        public void AppendLiteral(string value)
        {
            text?.Append(value);
        }

        public void AppendFormatted<T>(T value)
        {
            text?.Append(value);
        }

        public override string ToString()
        {
            return text?.ToString() ?? "";
        }
    }
}
