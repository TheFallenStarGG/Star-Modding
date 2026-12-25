using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using StardewModdingAPI.Toolkit.Utilities;

namespace StardewModdingAPI.Toolkit.Framework.ModData
{
    public enum ModStatus { None, Obsolete, AssumeBroken, AssumeCompatible }

    public enum ModDataFieldKey { UpdateKey, Status, StatusReasonPhrase, StatusReasonDetails }

    [Flags]
    public enum ModWarning
    {
        None = 0,
        BrokenCodeLoaded = 1,
        ChangesSaveSerializer = 2,
        PatchesGame = 4,
        UsesUnvalidatedUpdateTick = 8,
        NoUpdateKeys = 16,
        AccessesConsole = 32,
        AccessesFilesystem = 64,
        AccessesShell = 128
    }

    public class ModDataField
    {
        public ModDataFieldKey Key { get; }
        public string Value { get; }
        public bool IsDefault { get; }
        public ISemanticVersion LowerVersion { get; }
        public ISemanticVersion UpperVersion { get; }

        public ModDataField(ModDataFieldKey key, string value, bool isDefault, ISemanticVersion lowerVersion, ISemanticVersion upperVersion)
        {
            Key = key;
            Value = value;
            IsDefault = isDefault;
            LowerVersion = lowerVersion;
            UpperVersion = upperVersion;
        }

        public bool IsMatch(IManifest manifest)
        {
            var version = manifest?.Version;
            if (LowerVersion != null && (version == null || version.IsOlderThan(LowerVersion))) return false;
            if (UpperVersion != null && (version == null || version.IsNewerThan(UpperVersion))) return false;
            if (!IsDefault) return true;
            return Key != ModDataFieldKey.UpdateKey
                || manifest?.UpdateKeys == null
                || manifest.UpdateKeys.All(string.IsNullOrWhiteSpace);
        }
    }

    public class ModDataRecord
    {
        public string DisplayName { get; }
        public string ID { get; }
        public string[] FormerIDs { get; }
        public ModWarning SuppressWarnings { get; }
        public bool IgnoreDependencies { get; set; }
        public ModDataField[] Fields { get; }

        internal ModDataRecord(string displayName, string id, string[] formerIds, ModWarning suppressWarnings, ModDataField[] fields)
        {
            DisplayName = displayName;
            ID = id;
            FormerIDs = formerIds;
            SuppressWarnings = suppressWarnings;
            Fields = fields;
        }

        public IEnumerable<string> GetIds()
        {
            return new[] { ID }.Concat(FormerIDs).Where(id => !string.IsNullOrWhiteSpace(id));
        }

        public bool HasId(string id)
        {
            return GetIds().Any(other => string.Equals(other, id?.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public string GetDefaultUpdateKey()
        {
            return Fields.FirstOrDefault(field => field.Key == ModDataFieldKey.UpdateKey && field.IsDefault)?.Value;
        }

        public ModDataRecordVersionedFields GetVersionedFields(IManifest manifest)
        {
            var result = new ModDataRecordVersionedFields(this);
            foreach (var field in Fields.Where(item => item.IsMatch(manifest)))
            {
                switch (field.Key)
                {
                    case ModDataFieldKey.UpdateKey:
                        result.UpdateKey = field.Value;
                        break;
                    case ModDataFieldKey.Status:
                        if (Enum.TryParse<ModStatus>(field.Value, true, out var status)) result.Status = status;
                        result.StatusUpperVersion = field.UpperVersion;
                        break;
                    case ModDataFieldKey.StatusReasonPhrase:
                        result.StatusReasonPhrase = field.Value;
                        break;
                    case ModDataFieldKey.StatusReasonDetails:
                        result.StatusReasonDetails = field.Value;
                        break;
                }
            }
            return result;
        }
    }

    public class ModDataRecordVersionedFields
    {
        public ModDataRecord DataRecord { get; }
        public string UpdateKey { get; set; }
        public ModStatus Status { get; set; }
        public ISemanticVersion StatusUpperVersion { get; set; }
        public string StatusReasonPhrase { get; set; }
        public string StatusReasonDetails { get; set; }

        public ModDataRecordVersionedFields(ModDataRecord dataRecord)
        {
            DataRecord = dataRecord;
        }
    }

    public class ModDatabase
    {
        private readonly ModDataRecord[] records;
        private readonly Func<string, string> getUpdateUrl;

        public ModDatabase()
            : this(Array.Empty<ModDataRecord>(), key => null)
        {
        }

        public ModDatabase(IEnumerable<ModDataRecord> records, Func<string, string> getUpdateUrl)
        {
            this.records = records.ToArray();
            this.getUpdateUrl = getUpdateUrl;
        }

        public IEnumerable<ModDataRecord> GetAll() => records;

        public ModDataRecord Get(string modID)
        {
            return string.IsNullOrWhiteSpace(modID) ? null : records.FirstOrDefault(record => record.HasId(modID));
        }

        public string GetModPageUrlFor(string id)
        {
            var key = Get(id)?.GetDefaultUpdateKey();
            return key == null ? null : getUpdateUrl(key);
        }

        internal static IEnumerable<ModDataRecord> Read(string path)
        {
            if (!File.Exists(path)) yield break;
            if (!(JObject.Parse(File.ReadAllText(path))["ModData"] is JObject data)) yield break;
            foreach (var property in data.Properties())
            {
                if (!(property.Value is JObject entry)) continue;
                string id = null;
                var former = Array.Empty<string>();
                var warnings = ModWarning.None;
                var ignoreDependencies = false;
                var fields = new List<ModDataField>();
                foreach (var item in entry.Properties())
                {
                    var value = item.Value.ToString();
                    switch (item.Name)
                    {
                        case "ID":
                            id = value;
                            break;
                        case "FormerIDs":
                            former = value.Split('|').Select(part => part.Trim()).Where(part => part.Length > 0).ToArray();
                            break;
                        case "SuppressWarnings":
                            Enum.TryParse(value, true, out warnings);
                            break;
                        case "IgnoreDependencies":
                            bool.TryParse(value, out ignoreDependencies);
                            break;
                        default:
                            var field = ReadField(item.Name, value);
                            if (field != null) fields.Add(field);
                            break;
                    }
                }
                yield return new ModDataRecord(property.Name, id, former, warnings, fields.ToArray())
                {
                    IgnoreDependencies = ignoreDependencies
                };
            }
        }

        private static ModDataField ReadField(string name, string value)
        {
            var parts = name.Split('|').Select(part => part.Trim()).ToArray();
            if (!Enum.TryParse<ModDataFieldKey>(parts[parts.Length - 1], true, out var key)) return null;
            var isDefault = false;
            ISemanticVersion lower = null;
            ISemanticVersion upper = null;
            foreach (var part in parts.Take(parts.Length - 1))
            {
                if (string.Equals(part, "Default", StringComparison.OrdinalIgnoreCase))
                {
                    isDefault = true;
                    continue;
                }
                var range = part.Split('~');
                if (range.Length != 2) continue;
                SemanticVersion.TryParse(range[0], true, out lower);
                SemanticVersion.TryParse(range[1], true, out upper);
            }
            return new ModDataField(key, value, isDefault, lower, upper);
        }
    }
}

namespace StardewModdingAPI.Toolkit.Framework.ModBlacklistData
{
    public class ModBlacklistEntryModel
    {
        public string Id { get; }
        public string EntryDllHash { get; }
        public string Message { get; }

        public ModBlacklistEntryModel(string id, string entryDllHash, string message)
        {
            Id = id;
            EntryDllHash = entryDllHash;
            Message = message;
        }
    }

    public class LooseFileBlacklistEntryModel
    {
        public string Name { get; }
        public string Extension { get; }
        public string Hash { get; }
        public string Message { get; }

        public LooseFileBlacklistEntryModel(string name, string extension, string hash, string message)
        {
            Name = name;
            Extension = extension;
            Hash = hash;
            Message = message;
        }
    }

    public class ModBlacklistModel
    {
        public ModBlacklistEntryModel[] Blacklist { get; }
        public LooseFileBlacklistEntryModel[] LooseFileBlacklist { get; }

        public ModBlacklistModel(ModBlacklistEntryModel[] blacklist, LooseFileBlacklistEntryModel[] looseFileBlacklist)
        {
            Blacklist = blacklist ?? Array.Empty<ModBlacklistEntryModel>();
            LooseFileBlacklist = looseFileBlacklist ?? Array.Empty<LooseFileBlacklistEntryModel>();
        }
    }

    public class ModBlacklist
    {
        public ModBlacklistModel Blacklist { get; }

        public ModBlacklist()
            : this(new ModBlacklistModel(null, null))
        {
        }

        public ModBlacklist(ModBlacklistModel model)
        {
            Blacklist = model ?? new ModBlacklistModel(null, null);
        }

        public ModBlacklistEntryModel CheckMod(string id, string entryDllPath)
        {
            string hash = null;
            foreach (var entry in Blacklist.Blacklist)
            {
                if (entry.Id == null && entry.EntryDllHash == null) continue;
                if (entry.Id != null && !string.Equals(entry.Id, id, StringComparison.OrdinalIgnoreCase)) continue;
                if (entry.EntryDllHash != null)
                {
                    if (!File.Exists(entryDllPath)) continue;
                    hash = hash ?? FileUtilities.GetFileHash(entryDllPath);
                    if (!string.Equals(hash, entry.EntryDllHash, StringComparison.OrdinalIgnoreCase)) continue;
                }
                return entry;
            }
            return null;
        }

        public LooseFileBlacklistEntryModel CheckLooseFile(string filePath)
        {
            if (!File.Exists(filePath)) return null;
            string hash = null;
            foreach (var entry in Blacklist.LooseFileBlacklist)
            {
                if (entry.Name == null && entry.Extension == null && entry.Hash == null) continue;
                if (entry.Name != null && !string.Equals(entry.Name, Path.GetFileName(filePath), StringComparison.OrdinalIgnoreCase)) continue;
                if (entry.Extension != null && !string.Equals(entry.Extension, Path.GetExtension(filePath), StringComparison.OrdinalIgnoreCase)) continue;
                if (entry.Hash != null)
                {
                    hash = hash ?? FileUtilities.GetFileHash(filePath);
                    if (!string.Equals(hash, entry.Hash, StringComparison.OrdinalIgnoreCase)) continue;
                }
                return entry;
            }
            return null;
        }

        public IEnumerable<(string, LooseFileBlacklistEntryModel)> CheckLooseFiles(string folderPath)
        {
            if (Blacklist.LooseFileBlacklist.Length == 0 || !Directory.Exists(folderPath)) yield break;
            foreach (var file in Directory.EnumerateFiles(folderPath, "*", SearchOption.AllDirectories))
            {
                var match = CheckLooseFile(file);
                if (match != null) yield return (file, match);
            }
        }
    }
}
