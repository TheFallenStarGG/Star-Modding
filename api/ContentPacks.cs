using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace StardewModdingAPI
{
    public interface IContentPack
    {
        string DirectoryPath { get; }
        IManifest Manifest { get; }
        ITranslationHelper Translation { get; }
        IModContentHelper ModContent { get; }
        bool HasFile(string path);
        TModel ReadJsonFile<TModel>(string path) where TModel : class;
        void WriteJsonFile<TModel>(string path, TModel data) where TModel : class;
    }

    public interface IContentPackHelper : IModLinked
    {
        IEnumerable<IContentPack> GetOwned();
        IContentPack CreateFake(string directoryPath);
        IContentPack CreateTemporary(string directoryPath, string id, string name, string description, string author, ISemanticVersion version);
    }

    public interface ICommandHelper : IModLinked
    {
        ICommandHelper Add(string name, string documentation, Action<string, string[]> callback);
    }

    internal class ContentPack : IContentPack
    {
        internal ContentPack(string folder, IManifest manifest)
        {
            DirectoryPath = folder;
            Manifest = manifest;
            Translation = new TranslationHelper(manifest.UniqueID, folder);
            ModContent = new ModContentHelper(manifest.UniqueID, folder);
        }

        public string DirectoryPath { get; }
        public IManifest Manifest { get; }
        public ITranslationHelper Translation { get; }
        public IModContentHelper ModContent { get; }

        public bool HasFile(string path) => File.Exists(JsonFiles.Resolve(DirectoryPath, path));

        public TModel ReadJsonFile<TModel>(string path) where TModel : class
        {
            return JsonFiles.Read<TModel>(JsonFiles.Resolve(DirectoryPath, path));
        }

        public void WriteJsonFile<TModel>(string path, TModel data) where TModel : class
        {
            JsonFiles.Write(JsonFiles.Resolve(DirectoryPath, path), data);
        }
    }

    internal class ContentPackHelper : IContentPackHelper
    {
        internal ContentPackHelper(string id)
        {
            ModID = id;
        }

        public string ModID { get; }

        public IEnumerable<IContentPack> GetOwned()
        {
            return Loader.Registry
                .Where(info => info.Pack != null
                    && string.Equals(info.Manifest.ContentPackFor.UniqueID, ModID, StringComparison.OrdinalIgnoreCase))
                .Select(info => info.Pack)
                .ToArray();
        }

        public IContentPack CreateFake(string directoryPath)
        {
            var id = Guid.NewGuid().ToString("N");
            return CreateTemporary(directoryPath, id, id, id, id, new SemanticVersion(1, 0, 0));
        }

        public IContentPack CreateTemporary(string directoryPath, string id, string name, string description, string author, ISemanticVersion version)
        {
            if (!Directory.Exists(directoryPath)) throw new ArgumentException("Folder does not exist: " + directoryPath);
            return new ContentPack(directoryPath, new Manifest
            {
                UniqueID = id,
                Name = name,
                Description = description,
                Author = author,
                Version = version,
                ContentPackFor = new ContentPackForData { UniqueID = ModID },
                Dependencies = Array.Empty<IManifestDependency>(),
                UpdateKeys = Array.Empty<string>(),
                ExtraFields = new Dictionary<string, object>()
            });
        }
    }

    internal class CommandHelper : ICommandHelper
    {
        private static readonly Dictionary<string, Action<string, string[]>> Commands =
            new Dictionary<string, Action<string, string[]>>(StringComparer.OrdinalIgnoreCase);

        internal CommandHelper(string id)
        {
            ModID = id;
        }

        public string ModID { get; }

        internal static void Run(string name, string[] args)
        {
            if (!Commands.TryGetValue(name, out var command))
            {
                Log.Write((name == "help" ? "Commands: " : "Unknown command '" + name + "'. Commands: ") + string.Join(", ", Commands.Keys));
                return;
            }
            try
            {
                Log.Write("> " + name + " " + string.Join(" ", args));
                command(name, args);
            }
            catch (Exception e)
            {
                Log.Write("Command " + name + " failed: " + e);
            }
        }

        public ICommandHelper Add(string name, string documentation, Action<string, string[]> callback)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("A command needs a name");
            if (callback == null) throw new ArgumentNullException(nameof(callback));
            if (!Commands.TryAdd(name, callback)) throw new ArgumentException("The '" + name + "' command is already registered");
            return this;
        }
    }
}
