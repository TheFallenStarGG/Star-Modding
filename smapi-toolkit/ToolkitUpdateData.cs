using System;

namespace StardewModdingAPI.Toolkit.Framework.UpdateData
{
    public enum ModSiteKey { Unknown, Chucklefish, CurseForge, GitHub, ModDrop, Nexus, UpdateManifest }

    public class UpdateKey : IEquatable<UpdateKey>
    {
        public string RawText { get; }
        public ModSiteKey Site { get; }
        public string ID { get; }
        public string Subkey { get; }
        public bool LooksValid => Site != ModSiteKey.Unknown && !string.IsNullOrWhiteSpace(ID);

        public UpdateKey(string rawText, ModSiteKey site, string id, string subkey)
        {
            RawText = rawText?.Trim();
            Site = site;
            ID = id?.Trim();
            Subkey = string.IsNullOrWhiteSpace(subkey) ? null : subkey.Trim();
        }

        public UpdateKey(ModSiteKey site, string id, string subkey)
            : this(GetString(site, id, subkey), site, id, subkey)
        {
        }

        public static UpdateKey Parse(string raw)
        {
            var text = raw?.Trim() ?? "";
            var colon = text.IndexOf(':');
            var siteText = colon < 0 ? text : text.Substring(0, colon).Trim();
            var id = colon < 0 ? null : text.Substring(colon + 1).Trim();
            string subkey = null;
            if (id != null)
            {
                var at = id.LastIndexOf('@');
                if (at >= 0)
                {
                    subkey = id.Substring(at);
                    id = id.Substring(0, at);
                }
            }
            if (!Enum.TryParse<ModSiteKey>(siteText, true, out var site) || !Enum.IsDefined(typeof(ModSiteKey), site))
                site = ModSiteKey.Unknown;
            return new UpdateKey(raw, site, string.IsNullOrWhiteSpace(id) ? null : id, subkey);
        }

        public static bool TryParse(string raw, out UpdateKey parsed)
        {
            parsed = Parse(raw);
            return parsed.LooksValid;
        }

        public override string ToString() => LooksValid ? GetString(Site, ID, Subkey) : RawText;

        public bool Equals(UpdateKey other)
        {
            if (other == null) return false;
            if (!LooksValid) return string.Equals(RawText, other.RawText, StringComparison.OrdinalIgnoreCase);
            return Site == other.Site
                && string.Equals(ID, other.ID, StringComparison.OrdinalIgnoreCase)
                && string.Equals(Subkey, other.Subkey, StringComparison.OrdinalIgnoreCase);
        }

        public override bool Equals(object obj) => obj is UpdateKey other && Equals(other);

        public override int GetHashCode() => (ToString() ?? "").ToLowerInvariant().GetHashCode();

        public static string GetString(ModSiteKey site, string id, string subkey)
        {
            return site + ":" + id + subkey;
        }
    }
}
