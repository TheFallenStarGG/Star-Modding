using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;

namespace StardewModdingAPI.Toolkit.Utilities
{
    public enum Platform { Android, Linux, Mac, Windows }

    public static class EnvironmentUtility
    {
        public static Platform DetectPlatform()
        {
            if (OperatingSystem.IsAndroid() || File.Exists("/system/build.prop")) return Platform.Android;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) return Platform.Windows;
            return RuntimeInformation.IsOSPlatform(OSPlatform.OSX) ? Platform.Mac : Platform.Linux;
        }

        public static string GetFriendlyPlatformName(Platform platform)
        {
            switch (platform)
            {
                case Platform.Android: return "Android " + Environment.OSVersion.Version;
                case Platform.Mac: return "macOS " + Environment.OSVersion.Version;
                default: return RuntimeInformation.OSDescription;
            }
        }

        public static bool Is64BitAssembly(string path)
        {
            using (var stream = File.OpenRead(path))
            using (var reader = new PEReader(stream))
            {
                var machine = reader.PEHeaders.CoffHeader.Machine;
                return machine == Machine.Amd64 || machine == Machine.Arm64 || machine == Machine.IA64;
            }
        }
    }

    public static class FileUtilities
    {
        public static string GetFileHash(string path)
        {
            using (var md5 = MD5.Create())
            {
                return GetFileHash(md5, path);
            }
        }

        public static string GetFileHash(MD5 md5, string path)
        {
            using (var stream = File.OpenRead(path))
            {
                return BitConverter.ToString(md5.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
            }
        }

        public static void ForceDelete(FileSystemInfo entry)
        {
            entry.Refresh();
            if (!entry.Exists) return;
            if (entry is DirectoryInfo folder && folder.LinkTarget == null)
            {
                foreach (var child in folder.GetFileSystemInfos()) ForceDelete(child);
            }
            if ((entry.Attributes & FileAttributes.ReadOnly) != 0) entry.Attributes &= ~FileAttributes.ReadOnly;
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    entry.Delete();
                    return;
                }
                catch (IOException) when (attempt < 5)
                {
                    Thread.Sleep(100 * attempt);
                }
            }
        }
    }

    public static class PathUtilities
    {
        public static readonly char[] PossiblePathSeparators = { '/', '\\' };
        public static readonly char PreferredPathSeparator = Path.DirectorySeparatorChar;
        public static readonly char PreferredAssetSeparator = '/';

        public static string[] GetSegments(string path, int? limit = null)
        {
            if (path == null) return Array.Empty<string>();
            return path.Split(PossiblePathSeparators, limit ?? int.MaxValue, StringSplitOptions.RemoveEmptyEntries);
        }

        public static string NormalizeAssetName(string assetName)
        {
            return string.Join(PreferredAssetSeparator.ToString(), GetSegments(assetName?.Trim()));
        }

        public static string NormalizePath(string path)
        {
            path = path?.Trim();
            if (string.IsNullOrEmpty(path)) return path;
            var separator = PreferredPathSeparator.ToString();
            var result = string.Join(separator, GetSegments(path));
            if (PossiblePathSeparators.Contains(path[0])) result = separator + result;
            if (path.Length > 1 && PossiblePathSeparators.Contains(path[path.Length - 1])) result += separator;
            return result;
        }

        public static string GetRelativePath(string sourceDir, string targetPath)
        {
            return Path.GetRelativePath(sourceDir, targetPath);
        }

        public static string AnonymizePathForDisplay(string path)
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (string.IsNullOrEmpty(path) || string.IsNullOrEmpty(home) || home == "/") return path;
            return path.Replace(home, "~");
        }

        public static bool IsSafeRelativePath(string path)
        {
            return string.IsNullOrWhiteSpace(path) || (!Path.IsPathRooted(path) && !GetSegments(path).Contains(".."));
        }

        public static bool IsSlug(string str)
        {
            return string.IsNullOrEmpty(str) || Regex.IsMatch(str, @"^[a-zA-Z0-9_.\-]+$");
        }

        public static string CreateSlug(string input)
        {
            return string.IsNullOrEmpty(input) ? "" : Regex.Replace(input, @"[^a-zA-Z0-9_.\-]+", "-");
        }
    }
}
