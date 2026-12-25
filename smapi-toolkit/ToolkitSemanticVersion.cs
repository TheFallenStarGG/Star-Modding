using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace StardewModdingAPI.Toolkit
{
    public class SemanticVersion : ISemanticVersion
    {
        private static readonly Regex Pattern = new Regex(
            @"^(\d+)\.(\d+)(?:\.(\d+))?(?:\.(\d+))?(?:-([a-zA-Z0-9\-\.]+))?(?:\+([a-zA-Z0-9\-\.]+))?$",
            RegexOptions.CultureInvariant);

        public int MajorVersion { get; }
        public int MinorVersion { get; }
        public int PatchVersion { get; }
        public int PlatformRelease { get; }
        public string PrereleaseTag { get; }
        public string BuildMetadata { get; }

        public SemanticVersion(int major, int minor, int patch, int platformRelease = 0, string prereleaseTag = null, string buildMetadata = null)
        {
            if (major < 0 || minor < 0 || patch < 0 || platformRelease < 0) throw new FormatException("Version numbers can't be negative");
            MajorVersion = major;
            MinorVersion = minor;
            PatchVersion = patch;
            PlatformRelease = platformRelease;
            PrereleaseTag = string.IsNullOrWhiteSpace(prereleaseTag) ? null : prereleaseTag.Trim();
            BuildMetadata = string.IsNullOrWhiteSpace(buildMetadata) ? null : buildMetadata.Trim();
        }

        public SemanticVersion(Version version)
        {
            if (version == null) throw new ArgumentNullException(nameof(version));
            MajorVersion = version.Major;
            MinorVersion = version.Minor;
            PatchVersion = Math.Max(version.Build, 0);
        }

        public SemanticVersion(string version, bool allowNonStandard = false)
        {
            var match = Pattern.Match(version?.Trim() ?? "");
            if (!match.Success || (match.Groups[4].Success && !allowNonStandard))
                throw new FormatException("'" + version + "' is not a valid semantic version");
            MajorVersion = int.Parse(match.Groups[1].Value);
            MinorVersion = int.Parse(match.Groups[2].Value);
            PatchVersion = match.Groups[3].Success ? int.Parse(match.Groups[3].Value) : 0;
            PlatformRelease = match.Groups[4].Success ? int.Parse(match.Groups[4].Value) : 0;
            PrereleaseTag = match.Groups[5].Success ? match.Groups[5].Value : null;
            BuildMetadata = match.Groups[6].Success ? match.Groups[6].Value : null;
        }

        public static bool TryParse(string version, out ISemanticVersion parsed)
        {
            return TryParse(version, false, out parsed);
        }

        public static bool TryParse(string version, bool allowNonStandard, out ISemanticVersion parsed)
        {
            try
            {
                parsed = new SemanticVersion(version, allowNonStandard);
                return true;
            }
            catch (Exception e) when (e is FormatException || e is OverflowException)
            {
                parsed = null;
                return false;
            }
        }

        public int CompareTo(ISemanticVersion other)
        {
            if (other == null) return 1;
            var result = MajorVersion.CompareTo(other.MajorVersion);
            if (result == 0) result = MinorVersion.CompareTo(other.MinorVersion);
            if (result == 0) result = PatchVersion.CompareTo(other.PatchVersion);
            if (result == 0) result = PlatformRelease.CompareTo((other as SemanticVersion)?.PlatformRelease ?? 0);
            return result != 0 ? Math.Sign(result) : CompareTags(PrereleaseTag, other.PrereleaseTag);
        }

        private static int CompareTags(string left, string right)
        {
            if (string.Equals(left, right, StringComparison.OrdinalIgnoreCase)) return 0;
            if (left == null) return 1;
            if (right == null) return -1;
            var a = left.Split('.', '-');
            var b = right.Split('.', '-');
            for (var i = 0; i < Math.Min(a.Length, b.Length); i++)
            {
                if (string.Equals(a[i], b[i], StringComparison.OrdinalIgnoreCase)) continue;
                if (string.Equals(a[i], "unofficial", StringComparison.OrdinalIgnoreCase)) return -1;
                if (string.Equals(b[i], "unofficial", StringComparison.OrdinalIgnoreCase)) return 1;
                var result = int.TryParse(a[i], out var x) && int.TryParse(b[i], out var y)
                    ? x.CompareTo(y)
                    : string.Compare(a[i], b[i], StringComparison.OrdinalIgnoreCase);
                if (result != 0) return Math.Sign(result);
            }
            return Math.Sign(a.Length.CompareTo(b.Length));
        }

        public bool Equals(ISemanticVersion other) => other != null && CompareTo(other) == 0;
        public bool IsPrerelease() => PrereleaseTag != null;
        public bool IsNonStandard() => PlatformRelease != 0;
        public bool IsOlderThan(ISemanticVersion other) => CompareTo(other) < 0;
        public bool IsOlderThan(string other) => IsOlderThan(Read(other));
        public bool IsNewerThan(ISemanticVersion other) => CompareTo(other) > 0;
        public bool IsNewerThan(string other) => IsNewerThan(Read(other));
        public bool IsBetween(ISemanticVersion min, ISemanticVersion max) => CompareTo(min) >= 0 && CompareTo(max) <= 0;
        public bool IsBetween(string min, string max) => IsBetween(Read(min), Read(max));

        private static ISemanticVersion Read(string version) => version == null ? null : new SemanticVersion(version, true);

        public override string ToString()
        {
            var text = MajorVersion + "." + MinorVersion + "." + PatchVersion;
            if (PlatformRelease != 0) text += "." + PlatformRelease;
            if (PrereleaseTag != null) text += "-" + PrereleaseTag;
            if (BuildMetadata != null) text += "+" + BuildMetadata;
            return text;
        }
    }

    public class SemanticVersionComparer : IComparer<ISemanticVersion>
    {
        public static SemanticVersionComparer Instance { get; } = new SemanticVersionComparer();

        public int Compare(ISemanticVersion x, ISemanticVersion y)
        {
            if (ReferenceEquals(x, y)) return 0;
            if (x == null) return -1;
            return x.CompareTo(y);
        }
    }
}
