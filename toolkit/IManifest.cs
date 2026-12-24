using System;
using System.Collections.Generic;

namespace StardewModdingAPI
{
    public interface IManifest
    {
        string Name { get; }
        string Description { get; }
        string Author { get; }
        ISemanticVersion Version { get; }
        ISemanticVersion MinimumApiVersion { get; }
        ISemanticVersion MinimumGameVersion { get; }
        string UniqueID { get; }
        string EntryDll { get; }
        IManifestContentPackFor ContentPackFor { get; }
        IManifestDependency[] Dependencies { get; }
        string[] UpdateKeys { get; }
        IDictionary<string, object> ExtraFields { get; }
    }

    public interface IManifestContentPackFor
    {
        string UniqueID { get; }
        ISemanticVersion MinimumVersion { get; }
    }

    public interface IManifestDependency
    {
        string UniqueID { get; }
        ISemanticVersion MinimumVersion { get; }
        bool IsRequired { get; }
    }

    public interface ISemanticVersion : IComparable<ISemanticVersion>, IEquatable<ISemanticVersion>
    {
        int MajorVersion { get; }
        int MinorVersion { get; }
        int PatchVersion { get; }
        string PrereleaseTag { get; }
        string BuildMetadata { get; }
        bool IsPrerelease();
        bool IsOlderThan(ISemanticVersion other);
        bool IsOlderThan(string other);
        bool IsNewerThan(ISemanticVersion other);
        bool IsNewerThan(string other);
        bool IsBetween(ISemanticVersion min, ISemanticVersion max);
        bool IsBetween(string min, string max);
        bool IsNonStandard();
        string ToString();
    }
}
