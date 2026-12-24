using System;
using System.Text.RegularExpressions;

namespace StardewModdingAPI
{
    public class SemanticVersion : ISemanticVersion
    {
        private static readonly Regex Pattern = new Regex(
            @"^(\d+)\.(\d+)(?:\.(\d+))?(?:\.(\d+))?(?:-([a-zA-Z0-9\-\.]+))?(?:\+([a-zA-Z0-9\-\.]+))?$",
            RegexOptions.CultureInvariant);

        private readonly int platformRelease;

        public int MajorVersion { get; }
        public int MinorVersion { get; }
        public int PatchVersion { get; }
        public string PrereleaseTag { get; }
        public string BuildMetadata { get; }

        public SemanticVersion(int majorVersion, int minorVersion, int patchVersion, string prereleaseTag = null, string buildMetadata = null)
        {
            MajorVersion = majorVersion;
            MinorVersion = minorVersion;
            PatchVersion = patchVersion;
            PrereleaseTag = string.IsNullOrWhiteSpace(prereleaseTag) ? null : prereleaseTag.Trim();
            BuildMetadata = string.IsNullOrWhiteSpace(buildMetadata) ? null : buildMetadata.Trim();
        }

        public SemanticVersion(System.Version version)
        {
            if (version == null) throw new ArgumentNullException(nameof(version));
            MajorVersion = version.Major;
            MinorVersion = version.Minor;
            PatchVersion = Math.Max(version.Build, 0);
            platformRelease = Math.Max(version.Revision, 0);
        }

        public SemanticVersion(string version)
        {
            var match = Pattern.Match(version?.Trim() ?? "");
            if (!match.Success) throw new FormatException("'" + version + "' is not a valid semantic version");
            MajorVersion = int.Parse(match.Groups[1].Value);
            MinorVersion = int.Parse(match.Groups[2].Value);
            PatchVersion = match.Groups[3].Success ? int.Parse(match.Groups[3].Value) : 0;
            platformRelease = match.Groups[4].Success ? int.Parse(match.Groups[4].Value) : 0;
            PrereleaseTag = match.Groups[5].Success ? match.Groups[5].Value : null;
            BuildMetadata = match.Groups[6].Success ? match.Groups[6].Value : null;
        }

        public static bool TryParse(string version, out ISemanticVersion parsed)
        {
            try
            {
                parsed = new SemanticVersion(version);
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
            if (result == 0) result = platformRelease.CompareTo((other as SemanticVersion)?.platformRelease ?? 0);
            return result != 0 ? result : CompareTags(PrereleaseTag, other.PrereleaseTag);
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
                var result = int.TryParse(a[i], out var x) && int.TryParse(b[i], out var y)
                    ? x.CompareTo(y)
                    : string.Compare(a[i], b[i], StringComparison.OrdinalIgnoreCase);
                if (result != 0) return result;
            }
            return a.Length.CompareTo(b.Length);
        }

        public bool Equals(ISemanticVersion other) => other != null && CompareTo(other) == 0;
        public override bool Equals(object other) => other is ISemanticVersion version && Equals(version);

        public override int GetHashCode()
        {
            return HashCode.Combine(MajorVersion, MinorVersion, PatchVersion, platformRelease, PrereleaseTag?.ToLowerInvariant());
        }

        public bool IsPrerelease() => PrereleaseTag != null;
        public bool IsNonStandard() => platformRelease != 0;
        public bool IsOlderThan(ISemanticVersion other) => CompareTo(other) < 0;
        public bool IsOlderThan(string other) => IsOlderThan(other == null ? null : new SemanticVersion(other));
        public bool IsNewerThan(ISemanticVersion other) => CompareTo(other) > 0;
        public bool IsNewerThan(string other) => IsNewerThan(other == null ? null : new SemanticVersion(other));
        public bool IsBetween(ISemanticVersion min, ISemanticVersion max) => CompareTo(min) >= 0 && CompareTo(max) <= 0;
        public bool IsBetween(string min, string max) => IsBetween(new SemanticVersion(min), new SemanticVersion(max));

        public override string ToString()
        {
            var text = MajorVersion + "." + MinorVersion + "." + PatchVersion;
            if (platformRelease != 0) text += "." + platformRelease;
            if (PrereleaseTag != null) text += "-" + PrereleaseTag;
            if (BuildMetadata != null) text += "+" + BuildMetadata;
            return text;
        }
    }
}
