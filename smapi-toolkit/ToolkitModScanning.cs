using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StardewModdingAPI.Toolkit.Serialization;
using StardewModdingAPI.Toolkit.Serialization.Models;
using StardewModdingAPI.Toolkit.Utilities;

namespace StardewModdingAPI.Toolkit.Framework
{
    public static class ManifestValidator
    {
        public static bool TryValidateFields(IManifest manifest, out string error)
        {
            error = Check(manifest);
            return error == null;
        }

        private static string Check(IManifest manifest)
        {
            if (manifest == null) return "its manifest is empty.";
            var hasDll = !string.IsNullOrWhiteSpace(manifest.EntryDll);
            var isPack = manifest.ContentPackFor != null;
            if (hasDll && isPack) return "its manifest sets both EntryDll and ContentPackFor, which are mutually exclusive.";
            if (!hasDll && !isPack) return "its manifest has no EntryDll or ContentPackFor field; must specify one.";
            if (hasDll && manifest.EntryDll.IndexOfAny(Path.GetInvalidFileNameChars().Concat(PathUtilities.PossiblePathSeparators).ToArray()) >= 0)
                return "its manifest has an invalid filename for the EntryDll field.";
            if (isPack && string.IsNullOrWhiteSpace(manifest.ContentPackFor.UniqueID))
                return "its manifest declares ContentPackFor without its required UniqueID field.";
            var missing = new List<string>();
            if (string.IsNullOrWhiteSpace(manifest.Name)) missing.Add("Name");
            if (manifest.Version == null || manifest.Version.ToString() == "0.0.0") missing.Add("Version");
            if (string.IsNullOrWhiteSpace(manifest.UniqueID)) missing.Add("UniqueID");
            if (missing.Count > 0) return "its manifest is missing required fields (" + string.Join(", ", missing) + ").";
            if (!PathUtilities.IsSlug(manifest.UniqueID))
                return "its manifest specifies an invalid ID (IDs must only contain letters, numbers, underscores, periods, or hyphens).";
            foreach (var dependency in manifest.Dependencies ?? Array.Empty<IManifestDependency>())
            {
                if (dependency == null) return "its manifest has a null entry under Dependencies.";
                if (string.IsNullOrWhiteSpace(dependency.UniqueID)) return "its manifest has a Dependencies entry with no UniqueID field.";
                if (!PathUtilities.IsSlug(dependency.UniqueID)) return "its manifest has a Dependencies entry with an invalid UniqueID field.";
            }
            return null;
        }
    }
}

namespace StardewModdingAPI.Toolkit.Framework.ModScanning
{
    public enum ModType { Invalid, Ignored, Smapi, ContentPack, Xnb }

    public enum ModParseError { None, EmptyFolder, EmptyVortexFolder, IgnoredFolder, ManifestInvalid, ManifestMissing, XnbMod }

    public class ModFolder
    {
        public DirectoryInfo Directory { get; }
        public string DirectoryPath { get; }
        public string DisplayName { get; }
        public ModType Type { get; }
        public Manifest Manifest { get; }
        public ModParseError ManifestParseError { get; set; }
        public string ManifestParseErrorText { get; set; }

        public ModFolder(DirectoryInfo root, DirectoryInfo directory, ModType type, Manifest manifest)
            : this(root, directory, type, manifest, ModParseError.None, null)
        {
        }

        public ModFolder(DirectoryInfo root, DirectoryInfo directory, ModType type, Manifest manifest,
            ModParseError manifestParseError, string manifestParseErrorText)
            : this(root.FullName, directory.FullName, type, manifest, manifestParseError, manifestParseErrorText)
        {
        }

        public ModFolder(string rootPath, string directoryPath, ModType type, Manifest manifest,
            ModParseError manifestParseError, string manifestParseErrorText)
        {
            Directory = new DirectoryInfo(directoryPath);
            DirectoryPath = directoryPath;
            DisplayName = string.IsNullOrWhiteSpace(manifest?.Name)
                ? PathUtilities.GetRelativePath(rootPath, directoryPath)
                : manifest.Name;
            Type = type;
            Manifest = manifest;
            ManifestParseError = manifestParseError;
            ManifestParseErrorText = manifestParseErrorText;
        }

        public IEnumerable<string> GetUpdateKeys(Manifest manifest)
        {
            return (manifest?.UpdateKeys ?? Array.Empty<string>())
                .Where(key => !string.IsNullOrWhiteSpace(key) && !key.Trim().EndsWith(":-1", StringComparison.Ordinal));
        }
    }

    public class ModScanner
    {
        private static readonly string[] IgnoredNames = { "__folder_managed_by_vortex", "__MACOSX", ".DS_Store", "Thumbs.db", "desktop.ini", "mcs", "._.DS_Store" };
        private static readonly string[] XnbExtensions = { ".xnb", ".xgs", ".xsb", ".xwb", ".png", ".txt", ".md", ".json", ".jpg" };
        private readonly JsonHelper jsonHelper;

        public ModScanner(JsonHelper jsonHelper)
        {
            this.jsonHelper = jsonHelper;
        }

        public IEnumerable<ModFolder> GetModFolders(string rootPath, bool useCaseInsensitiveFilePaths)
        {
            return GetModFolders(rootPath, rootPath, useCaseInsensitiveFilePaths);
        }

        public IEnumerable<ModFolder> GetModFolders(string rootPath, string modPath, bool useCaseInsensitiveFilePaths)
        {
            var root = new DirectoryInfo(rootPath);
            var start = new DirectoryInfo(modPath);
            if (!start.Exists) return Enumerable.Empty<ModFolder>();
            if (!string.Equals(root.FullName, start.FullName, StringComparison.Ordinal))
                return Scan(root, start, useCaseInsensitiveFilePaths);
            return start.GetDirectories().OrderBy(folder => folder.Name, StringComparer.OrdinalIgnoreCase)
                .SelectMany(folder => Scan(root, folder, useCaseInsensitiveFilePaths));
        }

        public ModFolder ReadFolder(DirectoryInfo root, DirectoryInfo searchFolder, bool useCaseInsensitiveFilePaths)
        {
            var file = FindManifest(searchFolder, useCaseInsensitiveFilePaths);
            if (file == null)
            {
                var files = searchFolder.EnumerateFiles("*", SearchOption.AllDirectories).Where(entry => !IsIgnored(entry.Name)).ToArray();
                if (files.Length == 0)
                {
                    var vortex = searchFolder.EnumerateFiles("__folder_managed_by_vortex", SearchOption.AllDirectories).Any();
                    return Failed(root, searchFolder, vortex ? ModParseError.EmptyVortexFolder : ModParseError.EmptyFolder,
                        vortex ? "it's an empty Vortex folder." : "it's an empty folder.");
                }
                if (files.Any(entry => entry.Extension.Equals(".xnb", StringComparison.OrdinalIgnoreCase))
                    && files.All(entry => XnbExtensions.Contains(entry.Extension, StringComparer.OrdinalIgnoreCase)))
                    return new ModFolder(root, searchFolder, ModType.Xnb, null, ModParseError.XnbMod, "it's not a SMAPI mod (XNB replacement).");
                return Failed(root, searchFolder, ModParseError.ManifestMissing, "it contains files, but none of them are manifest.json.");
            }

            Manifest manifest = null;
            string error = null;
            try
            {
                if (!jsonHelper.ReadJsonFileIfExists<Manifest>(file.FullName, out manifest)) error = "its manifest is invalid.";
            }
            catch (Exception e)
            {
                error = "parsing its manifest failed: " + e.Message;
            }
            if (error == null && !ManifestValidator.TryValidateFields(manifest, out var invalid)) error = invalid;
            if (error != null) return new ModFolder(root, file.Directory, ModType.Invalid, manifest, ModParseError.ManifestInvalid, error);
            var type = manifest.ContentPackFor != null ? ModType.ContentPack : ModType.Smapi;
            return new ModFolder(root, file.Directory, type, manifest);
        }

        private IEnumerable<ModFolder> Scan(DirectoryInfo root, DirectoryInfo folder, bool caseInsensitive)
        {
            if (folder.Name.StartsWith(".", StringComparison.Ordinal))
            {
                yield return new ModFolder(root, folder, ModType.Ignored, null, ModParseError.IgnoredFolder, "ignored folder because its name starts with a dot.");
                yield break;
            }
            var folders = folder.GetDirectories().Where(child => !IsIgnored(child.Name)).ToArray();
            var hasFiles = folder.GetFiles().Any(file => !IsIgnored(file.Name));
            if (FindManifest(folder, caseInsensitive) == null && !hasFiles && folders.Length > 0)
            {
                foreach (var child in folders.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase))
                foreach (var result in Scan(root, child, caseInsensitive))
                    yield return result;
                yield break;
            }
            yield return ReadFolder(root, folder, caseInsensitive);
        }

        private static ModFolder Failed(DirectoryInfo root, DirectoryInfo folder, ModParseError error, string text)
        {
            return new ModFolder(root, folder, ModType.Invalid, null, error, text);
        }

        private static bool IsIgnored(string name) => IgnoredNames.Contains(name, StringComparer.OrdinalIgnoreCase);

        private static FileInfo FindManifest(DirectoryInfo folder, bool caseInsensitive)
        {
            var comparison = caseInsensitive ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            return folder.GetFiles().FirstOrDefault(file => string.Equals(file.Name, "manifest.json", comparison));
        }
    }
}
