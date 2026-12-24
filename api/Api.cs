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
    }

    public interface ITranslationHelper
    {
        Translation Get(string key);
    }

    public class Translation
    {
        private readonly string text;

        internal Translation(string text)
        {
            this.text = text;
        }

        public override string ToString()
        {
            return text;
        }

        public static implicit operator string(Translation translation)
        {
            return translation?.ToString();
        }
    }

    public interface IDataHelper
    {
        TModel ReadGlobalData<TModel>(string key) where TModel : class;
        void WriteGlobalData<TModel>(string key, TModel data) where TModel : class;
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
        object GetApi(string uniqueID);
        TInterface GetApi<TInterface>(string uniqueID) where TInterface : class;
    }

    public interface IAssetName
    {
        string Name { get; }
        bool IsEquivalentTo(string assetName, bool useBaseName = false);
    }

    public static class Context
    {
        public static bool IsWorldReady => Game.Get<bool>("hasLoadedGame");

        public static bool IsPlayerFree => IsWorldReady && Game.Menu == null
            && !Game.Get<bool>("dialogueUp") && !Game.Get<bool>("eventUp");

        public static int ScreenId => 0;

        public static bool HasScreenId(int id)
        {
            return id == 0;
        }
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
