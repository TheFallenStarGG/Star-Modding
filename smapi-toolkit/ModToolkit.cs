using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using StardewModdingAPI.Toolkit.Framework.Clients.CompatibilityRepo;
using StardewModdingAPI.Toolkit.Framework.GameScanning;
using StardewModdingAPI.Toolkit.Framework.ModBlacklistData;
using StardewModdingAPI.Toolkit.Framework.ModData;
using StardewModdingAPI.Toolkit.Framework.ModScanning;
using StardewModdingAPI.Toolkit.Framework.UpdateData;
using StardewModdingAPI.Toolkit.Serialization;

namespace StardewModdingAPI.Toolkit
{
    public class ModToolkit
    {
        private const string UserAgent = "StarModding";

        public JsonHelper JsonHelper { get; } = new JsonHelper();

        public IEnumerable<DirectoryInfo> GetGameFolders() => new GameScanner().Scan();

        public IEnumerable<(DirectoryInfo, GameFolderType)> GetGameFoldersIncludingInvalid() => new GameScanner().ScanIncludingInvalid();

        public async Task<ModCompatibilityEntry[]> GetCompatibilityListAsync()
        {
            using (var client = new CompatibilityRepoClient(UserAgent, "https://raw.githubusercontent.com/Pathoschild/SmapiCompatibilityList/HEAD/"))
            {
                return await client.FetchModsAsync();
            }
        }

        public async Task<ModCompatibilityEntry[]> GetCompatibilityListFromLocalGitFolderAsync(string gitRepoPath)
        {
            using (var client = new CompatibilityRepoClient(UserAgent, "https://raw.githubusercontent.com/Pathoschild/SmapiCompatibilityList/HEAD/"))
            {
                return await client.FetchModsFromLocalGitFolderAsync(gitRepoPath);
            }
        }

        public ModDatabase GetModDatabase(string metadataPath)
        {
            return new ModDatabase(ModDatabase.Read(metadataPath).ToArray(), GetUpdateUrl);
        }

        public ModBlacklist GetModBlacklist(string path)
        {
            JsonHelper.ReadJsonFileIfExists<ModBlacklistModel>(path, out var model);
            return new ModBlacklist(model);
        }

        public IEnumerable<ModFolder> GetModFolders(string rootPath, bool useCaseInsensitiveFilePaths)
        {
            return new ModScanner(JsonHelper).GetModFolders(rootPath, useCaseInsensitiveFilePaths);
        }

        public IEnumerable<ModFolder> GetModFolders(string rootPath, string modPath, bool useCaseInsensitiveFilePaths)
        {
            return new ModScanner(JsonHelper).GetModFolders(rootPath, modPath, useCaseInsensitiveFilePaths);
        }

        public string GetUpdateUrl(string updateKey)
        {
            var parsed = UpdateKey.Parse(updateKey);
            return parsed.LooksValid ? GetUpdateUrl(parsed.Site, parsed.ID) : null;
        }

        public string GetUpdateUrl(ModSiteKey site, string id)
        {
            switch (site)
            {
                case ModSiteKey.Chucklefish: return "https://community.playstarbound.com/resources/" + id;
                case ModSiteKey.CurseForge: return "https://www.curseforge.com/projects/" + id;
                case ModSiteKey.GitHub: return "https://github.com/" + id + "/releases";
                case ModSiteKey.ModDrop: return "https://www.moddrop.com/stardew-valley/mods/" + id;
                case ModSiteKey.Nexus: return "https://www.nexusmods.com/stardewvalley/mods/" + id;
                case ModSiteKey.UpdateManifest: return id;
                default: return null;
            }
        }
    }
}

namespace StardewModdingAPI.Toolkit.Framework.GameScanning
{
    public enum GameFolderType { Valid, NoGameFound, LegacyVersion, LegacyCompatibilityBranch, InvalidUnknown }

    public class GameScanner
    {
        public IEnumerable<DirectoryInfo> Scan()
        {
            return ScanIncludingInvalid().Where(entry => entry.Item2 == GameFolderType.Valid).Select(entry => entry.Item1);
        }

        public IEnumerable<(DirectoryInfo, GameFolderType)> ScanIncludingInvalid()
        {
            foreach (var path in Candidates().Where(item => !string.IsNullOrEmpty(item)).Select(item => Path.GetFullPath(item)).Distinct())
            {
                var folder = new DirectoryInfo(path);
                if (!folder.Exists) continue;
                var type = GetGameFolderType(folder);
                if (type != GameFolderType.NoGameFound) yield return (folder, type);
            }
        }

        public GameFolderType GetGameFolderType(DirectoryInfo dir)
        {
            if (dir == null || !dir.Exists) return GameFolderType.NoGameFound;
            try
            {
                var names = dir.GetFiles().Select(file => file.Name).ToArray();
                if (names.Contains("StardewValley.dll")) return GameFolderType.Valid;
                if (names.Contains("Stardew Valley.dll"))
                {
                    var version = AssemblyName.GetAssemblyName(Path.Combine(dir.FullName, "Stardew Valley.dll")).Version;
                    return version != null && version < new Version(1, 5, 5)
                        ? GameFolderType.LegacyCompatibilityBranch
                        : GameFolderType.Valid;
                }
                if (names.Contains("Stardew Valley.exe") || names.Contains("StardewValley.exe")) return GameFolderType.LegacyVersion;
                return GameFolderType.NoGameFound;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is BadImageFormatException)
            {
                return GameFolderType.InvalidUnknown;
            }
        }

        private static IEnumerable<string> Candidates()
        {
            yield return AppContext.BaseDirectory;
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                var name = assembly.GetName().Name;
                if ((name == "StardewValley" || name == "Stardew Valley") && !assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
                    yield return Path.GetDirectoryName(assembly.Location);
            }
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!string.IsNullOrEmpty(home))
            {
                yield return Path.Combine(home, ".steam", "steam", "steamapps", "common", "Stardew Valley");
                yield return Path.Combine(home, "GOG Games", "Stardew Valley", "game");
                yield return Path.Combine(home, "Library", "Application Support", "Steam", "steamapps", "common", "Stardew Valley", "Contents", "MacOS");
            }
            var programs = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            if (!string.IsNullOrEmpty(programs))
            {
                yield return Path.Combine(programs, "Steam", "steamapps", "common", "Stardew Valley");
                yield return Path.Combine(programs, "GOG Galaxy", "Games", "Stardew Valley");
            }
        }
    }
}
