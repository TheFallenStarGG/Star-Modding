using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Pathoschild.Http.Client;
using StardewModdingAPI.Toolkit.Framework.Clients.CompatibilityRepo;
using StardewModdingAPI.Toolkit.Framework.ModData;
using StardewModdingAPI.Toolkit.Framework.UpdateData;
using StardewModdingAPI.Toolkit.Serialization;
using StardewModdingAPI.Toolkit.Utilities;

namespace StardewModdingAPI.Toolkit.Framework.Clients.WebApi
{
    public class WebApiClient : IDisposable
    {
        private readonly IClient client;
        private readonly ISemanticVersion version;
        private readonly JsonHelper json = new JsonHelper();

        public WebApiClient(string baseUrl, ISemanticVersion version)
        {
            this.version = version;
            client = new FluentClient(baseUrl).SetUserAgent("SMAPI/" + version);
        }

        public async Task<IDictionary<string, ModEntryModel>> GetModInfoAsync(ModSearchEntryModel[] mods, ISemanticVersion apiVersion,
            ISemanticVersion gameVersion, Platform platform, bool includeExtendedMetadata = false)
        {
            var body = json.Serialize(new ModSearchModel(mods, apiVersion, gameVersion, platform, includeExtendedMetadata), Formatting.None);
            var response = await client
                .PostAsync("v" + version + "/mods")
                .WithBody(builder => new StringContent(body, Encoding.UTF8, "application/json"))
                .AsString();
            var result = new Dictionary<string, ModEntryModel>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in json.Deserialize<ModEntryModel[]>(response)) result[entry.ID] = entry;
            return result;
        }

        public void Dispose() => client.Dispose();
    }

    public class ModEntryModel
    {
        public string ID { get; }
        public ModEntryVersionModel SuggestedUpdate { get; set; }
        public ModExtendedMetadataModel Metadata { get; set; }
        public string[] Errors { get; set; } = Array.Empty<string>();

        public ModEntryModel(string id)
        {
            ID = id;
        }
    }

    public class ModEntryVersionModel
    {
        public ISemanticVersion Version { get; }
        public string Url { get; }

        public ModEntryVersionModel(ISemanticVersion version, string url)
        {
            Version = version;
            Url = url;
        }
    }

    public class ModExtendedMetadataModel
    {
        public string[] ID { get; set; } = Array.Empty<string>();
        public string Name { get; set; }
        public int? NexusID { get; set; }
        public int? ChucklefishID { get; set; }
        public int? CurseForgeID { get; set; }
        public int? ModDropID { get; set; }
        public string GitHubRepo { get; set; }
        public string CustomSourceUrl { get; set; }
        public string CustomUrl { get; set; }
        public ModEntryVersionModel Main { get; set; }
        public ModEntryVersionModel Optional { get; set; }
        public ModEntryVersionModel Unofficial { get; set; }
        public ModCompatibilityStatus? CompatibilityStatus { get; set; }
        public string CompatibilitySummary { get; set; }
        public string BrokeIn { get; set; }
        public string ChangeLocalVersions { get; set; }
        public string ChangeRemoteVersions { get; set; }
        public string ChangeUpdateKeys { get; set; }

        public ModExtendedMetadataModel()
        {
        }

        public ModExtendedMetadataModel(ModCompatibilityEntry compatibility, ModDataRecord db, ModEntryVersionModel main,
            ModEntryVersionModel optional, ModEntryVersionModel unofficial)
        {
            if (compatibility != null)
            {
                ID = compatibility.ID;
                Name = compatibility.Name?.FirstOrDefault();
                NexusID = compatibility.NexusID;
                ChucklefishID = compatibility.ChucklefishID;
                CurseForgeID = compatibility.CurseForgeID;
                ModDropID = compatibility.ModDropID;
                GitHubRepo = compatibility.GitHubRepo;
                CustomSourceUrl = compatibility.CustomSourceUrl;
                CustomUrl = compatibility.CustomUrl;
                CompatibilityStatus = compatibility.Compatibility?.Status;
                CompatibilitySummary = compatibility.Compatibility?.Summary;
                BrokeIn = compatibility.Compatibility?.BrokeIn;
                ChangeLocalVersions = compatibility.Overrides?.ChangeLocalVersions?.ToString();
                ChangeRemoteVersions = compatibility.Overrides?.ChangeRemoteVersions?.ToString();
                ChangeUpdateKeys = compatibility.Overrides?.ChangeUpdateKeys?.ToString();
            }
            if (db != null)
            {
                ID = ID.Union(db.GetIds(), StringComparer.OrdinalIgnoreCase).ToArray();
                Name = Name ?? db.DisplayName;
            }
            Main = main;
            Optional = optional;
            Unofficial = unofficial;
        }

        public IEnumerable<string> GetUpdateKeys()
        {
            if (NexusID.HasValue) yield return UpdateKey.GetString(ModSiteKey.Nexus, NexusID.ToString(), null);
            if (ModDropID.HasValue) yield return UpdateKey.GetString(ModSiteKey.ModDrop, ModDropID.ToString(), null);
            if (CurseForgeID.HasValue) yield return UpdateKey.GetString(ModSiteKey.CurseForge, CurseForgeID.ToString(), null);
            if (ChucklefishID.HasValue) yield return UpdateKey.GetString(ModSiteKey.Chucklefish, ChucklefishID.ToString(), null);
            if (!string.IsNullOrWhiteSpace(GitHubRepo)) yield return UpdateKey.GetString(ModSiteKey.GitHub, GitHubRepo, null);
        }
    }

    public class ModSearchEntryModel
    {
        public string ID { get; }
        public ISemanticVersion InstalledVersion { get; }
        public string[] UpdateKeys { get; private set; }
        public bool IsBroken { get; }

        public ModSearchEntryModel(string id, ISemanticVersion installedVersion, string[] updateKeys, bool isBroken = false)
        {
            ID = id;
            InstalledVersion = installedVersion;
            UpdateKeys = updateKeys ?? Array.Empty<string>();
            IsBroken = isBroken;
        }

        public void AddUpdateKeys(params string[] updateKeys)
        {
            UpdateKeys = UpdateKeys.Concat(updateKeys ?? Array.Empty<string>()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }
    }

    public class ModSearchModel
    {
        public ModSearchEntryModel[] Mods { get; set; }
        public bool IncludeExtendedMetadata { get; set; }
        public ISemanticVersion ApiVersion { get; set; }
        public ISemanticVersion GameVersion { get; set; }
        public Platform Platform { get; set; }

        public ModSearchModel()
        {
        }

        public ModSearchModel(ModSearchEntryModel[] mods, ISemanticVersion apiVersion, ISemanticVersion gameVersion, Platform platform, bool includeExtendedMetadata)
        {
            Mods = mods;
            ApiVersion = apiVersion;
            GameVersion = gameVersion;
            Platform = platform;
            IncludeExtendedMetadata = includeExtendedMetadata;
        }
    }
}
