using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Markdig;
using Markdig.Renderers;
using Markdig.Renderers.Html.Inlines;
using Markdig.Syntax.Inlines;
using Pathoschild.Http.Client;
using Pathoschild.Http.Client.Extensibility;
using StardewModdingAPI.Toolkit.Framework.Clients.CompatibilityRepo.Internal;
using StardewModdingAPI.Toolkit.Framework.Clients.CompatibilityRepo.RawDataModels;
using StardewModdingAPI.Toolkit.Framework.MarkdownExtensions;
using StardewModdingAPI.Toolkit.Framework.UpdateData;
using StardewModdingAPI.Toolkit.Serialization;

namespace StardewModdingAPI.Toolkit.Framework.Clients.CompatibilityRepo
{
    public enum ModCompatibilityStatus { Unknown, Ok, Optional, Unofficial, Workaround, Broken, Abandoned, Obsolete }

    public enum ModCompatibilityReasonAbandoned { None, Author, Deleted, Hidden }

    public class CompatibilityRepoClient : IDisposable
    {
        private readonly IClient client;
        private readonly JsonHelper json = new JsonHelper();
        private readonly MarkdownPipeline pipeline = new MarkdownPipelineBuilder()
            .Use(new ExpandCompatibilityListAnchorLinksExtension())
            .Build();

        public CompatibilityRepoClient(string userAgent, string apiBaseUrl)
        {
            client = new FluentClient(apiBaseUrl).SetUserAgent(userAgent);
            client.Filters.Add(new ForceJsonResponseTypeFilter());
        }

        public async Task<ModCompatibilityEntry[]> FetchModsAsync()
        {
            var mods = await client.GetAsync("data/mods.jsonc").AsString();
            var packs = await client.GetAsync("data/broken-content-packs.jsonc").AsString();
            return Parse(mods, packs);
        }

        public async Task<ModCompatibilityEntry[]> FetchModsFromLocalGitFolderAsync(string gitRepoPath)
        {
            var mods = await File.ReadAllTextAsync(Path.Combine(gitRepoPath, "data", "mods.jsonc"));
            var packs = await File.ReadAllTextAsync(Path.Combine(gitRepoPath, "data", "broken-content-packs.jsonc"));
            return Parse(mods, packs);
        }

        public void Dispose() => client.Dispose();

        private ModCompatibilityEntry[] Parse(string modsJson, string packsJson)
        {
            var mods = json.Deserialize<RawCompatibilityList>(modsJson);
            var packs = json.Deserialize<RawCompatibilityList>(packsJson);
            return (mods?.Mods ?? Array.Empty<RawModEntry>())
                .Concat(packs?.BrokenContentPacks ?? Array.Empty<RawModEntry>())
                .Select(ParseRawModEntry)
                .ToArray();
        }

        public ModCompatibilityEntry ParseRawModEntry(RawModEntry raw)
        {
            var ids = Split(raw.Id);
            var names = Split(raw.Name);
            var status = raw.GetStatus();
            raw.GetCompatibilitySummary(out var summary, out _);
            var warnings = raw.Warnings ?? Array.Empty<string>();
            var unofficial = raw.UnofficialUpdate;
            SemanticVersion.TryParse(unofficial?.Version, true, out var unofficialVersion);
            var compatibility = new ModCompatibilityInfo(status, summary, ParseMarkdownToInlineHtml(summary), raw.BrokeIn,
                unofficialVersion, unofficial?.Url, raw.GetReasonAbandoned());
            var overrides = new ModDataOverrideEntry
            {
                Ids = ids,
                ChangeUpdateKeys = Changes(raw, "updateKey", value => UpdateKey.Parse(value).ToString()),
                ChangeLocalVersions = Changes(raw, "localVersion", FormatVersion),
                ChangeRemoteVersions = Changes(raw, "remoteVersion", FormatVersion)
            };
            var anchor = PathSlug(names.FirstOrDefault() ?? ids.FirstOrDefault() ?? "");
            return new ModCompatibilityEntry(ids, names, Split(raw.Author), raw.Nexus, raw.ModDrop, raw.Curse, raw.Chucklefish,
                raw.GitHub, raw.Source, raw.Url, raw.ContentPackFor, compatibility, warnings,
                warnings.Select(ParseMarkdownToInlineHtml).ToArray(), raw.DeveloperNotes,
                overrides.HasChanges ? overrides : null, anchor);
        }

        public string ParseMarkdownToInlineHtml(string markdown)
        {
            if (string.IsNullOrWhiteSpace(markdown)) return null;
            var html = Markdown.ToHtml(markdown, pipeline).Trim();
            if (html.StartsWith("<p>") && html.EndsWith("</p>") && html.IndexOf("<p>", 3, StringComparison.Ordinal) < 0)
                html = html.Substring(3, html.Length - 7);
            return html;
        }

        private static ChangeDescriptor Changes(RawModEntry raw, string type, Func<string, string> format)
        {
            var result = new ChangeDescriptor(format);
            foreach (var item in raw.OverrideModData ?? Array.Empty<RawModDataOverride>())
            {
                if (string.Equals(item.Type, type, StringComparison.OrdinalIgnoreCase)) result.AddChange(item.From, item.To);
            }
            return result.HasChanges ? result : null;
        }

        private static string FormatVersion(string value)
        {
            return SemanticVersion.TryParse(value, true, out var version) ? version.ToString() : value;
        }

        private static string PathSlug(string name)
        {
            return new string(name.Trim().Replace(' ', '_').Where(ch => char.IsLetterOrDigit(ch) || ch == '_' || ch == '-' || ch == '.').ToArray());
        }

        private static string[] Split(string value)
        {
            return (value ?? "").Split(',').Select(part => part.Trim()).Where(part => part.Length > 0).ToArray();
        }
    }

    public class ChangeDescriptor
    {
        public ISet<string> Add { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public ISet<string> Remove { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public IDictionary<string, string> Replace { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public Func<string, string> FormatValue { get; }
        public bool HasChanges => Add.Count > 0 || Remove.Count > 0 || Replace.Count > 0;

        public ChangeDescriptor(Func<string, string> formatValue)
        {
            FormatValue = formatValue ?? (value => value);
        }

        public void AddChange(string from, string to)
        {
            from = Format(from);
            to = Format(to);
            if (from == null && to != null) Add.Add(to);
            else if (from != null && to == null) Remove.Add(from);
            else if (from != null) Replace[from] = to;
        }

        public void Apply(List<string> values)
        {
            for (var i = values.Count - 1; i >= 0; i--)
            {
                var value = Format(values[i]) ?? "";
                if (Remove.Contains(value)) values.RemoveAt(i);
                else if (Replace.TryGetValue(value, out var next)) values[i] = next;
            }
            foreach (var value in Add)
            {
                if (!values.Any(other => string.Equals(Format(other), value, StringComparison.OrdinalIgnoreCase))) values.Add(value);
            }
        }

        public string ApplyToCopy(string rawField)
        {
            var values = (rawField ?? "").Split(',').Select(part => part.Trim()).Where(part => part.Length > 0).ToList();
            Apply(values);
            return string.Join(", ", values);
        }

        public static ChangeDescriptor Parse(string descriptor, out string[] errors, Func<string, string> formatValue = null)
        {
            var result = new ChangeDescriptor(formatValue);
            var problems = new List<string>();
            foreach (var entry in (descriptor ?? "").Split(',').Select(part => part.Trim()).Where(part => part.Length > 0))
            {
                if (entry[0] == '+') result.AddChange(null, entry.Substring(1));
                else if (entry[0] == '-') result.AddChange(entry.Substring(1), null);
                else
                {
                    var parts = entry.Split(new[] { "\u2192", "->" }, StringSplitOptions.None);
                    if (parts.Length == 2 && parts[0].Trim().Length > 0 && parts[1].Trim().Length > 0)
                        result.AddChange(parts[0], parts[1]);
                    else
                        problems.Add("Failed parsing '" + entry + "': expected '+value', '-value', or 'old \u2192 new'.");
                }
            }
            errors = problems.ToArray();
            return result;
        }

        public override string ToString()
        {
            return string.Join(", ", Add.Select(value => "+" + value)
                .Concat(Remove.Select(value => "-" + value))
                .Concat(Replace.Select(pair => pair.Key + " \u2192 " + pair.Value)));
        }

        private string Format(string value)
        {
            value = value?.Trim();
            return string.IsNullOrEmpty(value) ? null : FormatValue(value);
        }
    }

    public class ModCompatibilityEntry
    {
        public string[] ID { get; }
        public string[] Name { get; }
        public string[] Author { get; }
        public int? NexusID { get; }
        public int? ModDropID { get; }
        public int? CurseForgeID { get; }
        public int? ChucklefishID { get; }
        public string GitHubRepo { get; }
        public string CustomSourceUrl { get; }
        public string CustomUrl { get; }
        public string ContentPackFor { get; }
        public ModCompatibilityInfo Compatibility { get; }
        public string[] Warnings { get; }
        public string[] HtmlWarnings { get; }
        public string DevNote { get; }
        public ModDataOverrideEntry Overrides { get; }
        public string Anchor { get; }

        public ModCompatibilityEntry(string[] id, string[] name, string[] author, int? nexusId, int? modDropId, int? curseForgeId,
            int? chucklefishId, string githubRepo, string customSourceUrl, string customUrl, string contentPackFor,
            ModCompatibilityInfo compatibility, string[] warnings, string[] htmlWarnings, string devNote,
            ModDataOverrideEntry overrides, string anchor)
        {
            ID = id;
            Name = name;
            Author = author;
            NexusID = nexusId;
            ModDropID = modDropId;
            CurseForgeID = curseForgeId;
            ChucklefishID = chucklefishId;
            GitHubRepo = githubRepo;
            CustomSourceUrl = customSourceUrl;
            CustomUrl = customUrl;
            ContentPackFor = contentPackFor;
            Compatibility = compatibility;
            Warnings = warnings;
            HtmlWarnings = htmlWarnings;
            DevNote = devNote;
            Overrides = overrides;
            Anchor = anchor;
        }

        public bool HasSiteId(ModSiteKey site, int id)
        {
            switch (site)
            {
                case ModSiteKey.Nexus: return NexusID == id;
                case ModSiteKey.ModDrop: return ModDropID == id;
                case ModSiteKey.CurseForge: return CurseForgeID == id;
                case ModSiteKey.Chucklefish: return ChucklefishID == id;
                default: return false;
            }
        }

        public IEnumerable<KeyValuePair<ModSiteKey, string>> GetModPageUrls()
        {
            var toolkit = new ModToolkit();
            var keys = new[]
            {
                (ModSiteKey.Nexus, NexusID?.ToString()),
                (ModSiteKey.ModDrop, ModDropID?.ToString()),
                (ModSiteKey.CurseForge, CurseForgeID?.ToString()),
                (ModSiteKey.GitHub, GitHubRepo),
                (ModSiteKey.Chucklefish, ChucklefishID?.ToString())
            };
            foreach (var (site, id) in keys)
            {
                if (!string.IsNullOrWhiteSpace(id)) yield return new KeyValuePair<ModSiteKey, string>(site, toolkit.GetUpdateUrl(site, id));
            }
            if (!string.IsNullOrWhiteSpace(CustomUrl)) yield return new KeyValuePair<ModSiteKey, string>(ModSiteKey.Unknown, CustomUrl);
        }
    }

    public class ModCompatibilityInfo
    {
        public ModCompatibilityStatus Status { get; }
        public string Summary { get; }
        public string HtmlSummary { get; }
        public string BrokeIn { get; }
        public ISemanticVersion UnofficialVersion { get; }
        public string UnofficialUrl { get; }
        public ModCompatibilityReasonAbandoned AbandonedReason { get; }

        public ModCompatibilityInfo(ModCompatibilityStatus status, string summary, string htmlSummary, string brokeIn,
            ISemanticVersion unofficialVersion, string unofficialUrl, ModCompatibilityReasonAbandoned abandonedReason)
        {
            Status = status;
            Summary = summary;
            HtmlSummary = htmlSummary;
            BrokeIn = brokeIn;
            UnofficialVersion = unofficialVersion;
            UnofficialUrl = unofficialUrl;
            AbandonedReason = abandonedReason;
        }

        public bool IsDefault()
        {
            return Status == ModCompatibilityStatus.Ok && BrokeIn == null && UnofficialVersion == null && UnofficialUrl == null;
        }
    }

    public class ModDataOverrideEntry
    {
        public string[] Ids { get; set; }
        public ChangeDescriptor ChangeUpdateKeys { get; set; }
        public ChangeDescriptor ChangeLocalVersions { get; set; }
        public ChangeDescriptor ChangeRemoteVersions { get; set; }

        public bool HasChanges => ChangeUpdateKeys?.HasChanges == true
            || ChangeLocalVersions?.HasChanges == true
            || ChangeRemoteVersions?.HasChanges == true;
    }
}

namespace StardewModdingAPI.Toolkit.Framework.Clients.CompatibilityRepo.Internal
{
    public class ForceJsonResponseTypeFilter : IHttpFilter
    {
        public void OnRequest(IRequest request)
        {
        }

        public void OnResponse(IResponse response, bool httpErrorAsException)
        {
            if (response.Message.Content != null)
                response.Message.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        }
    }
}

namespace StardewModdingAPI.Toolkit.Framework.Clients.CompatibilityRepo.RawDataModels
{
    public class RawCompatibilityList
    {
        public RawModEntry[] Mods { get; set; }
        public RawModEntry[] BrokenContentPacks { get; set; }
    }

    public class RawModDataOverride
    {
        public string Type { get; set; }
        public string From { get; set; }
        public string To { get; set; }
    }

    public class RawModUnofficialUpdate
    {
        public string Version { get; set; }
        public string Url { get; set; }
    }

    public class RawModEntry
    {
        public string Name { get; set; }
        public string Author { get; set; }
        public string Id { get; set; }
        public int? Nexus { get; set; }
        public int? ModDrop { get; set; }
        public int? Curse { get; set; }
        public int? Chucklefish { get; set; }
        public string GitHub { get; set; }
        public string Source { get; set; }
        public string Url { get; set; }
        public string ContentPackFor { get; set; }
        public string[] Warnings { get; set; }
        public string DeveloperNotes { get; set; }
        public string Status { get; set; }
        public string AbandonedReason { get; set; }
        public string Summary { get; set; }
        public string BrokeIn { get; set; }
        public RawModUnofficialUpdate UnofficialUpdate { get; set; }
        public RawModDataOverride[] OverrideModData { get; set; }

        public bool HasSource()
        {
            return !string.IsNullOrWhiteSpace(GitHub) || !string.IsNullOrWhiteSpace(Source);
        }

        public ModCompatibilityStatus GetStatus()
        {
            if (Enum.TryParse<ModCompatibilityStatus>(Status, true, out var status)) return status;
            if (UnofficialUpdate != null) return ModCompatibilityStatus.Unofficial;
            return string.IsNullOrWhiteSpace(BrokeIn) ? ModCompatibilityStatus.Ok : ModCompatibilityStatus.Broken;
        }

        public ModCompatibilityReasonAbandoned GetReasonAbandoned()
        {
            return Enum.TryParse<ModCompatibilityReasonAbandoned>(AbandonedReason, true, out var reason)
                ? reason
                : ModCompatibilityReasonAbandoned.None;
        }

        public void GetCompatibilitySummary(out string summary, out bool isCustom)
        {
            isCustom = !string.IsNullOrWhiteSpace(Summary);
            if (isCustom)
            {
                summary = Summary;
                return;
            }
            switch (GetStatus())
            {
                case ModCompatibilityStatus.Ok:
                    summary = "use latest version.";
                    break;
                case ModCompatibilityStatus.Optional:
                    summary = "use optional download.";
                    break;
                case ModCompatibilityStatus.Unofficial:
                    summary = "broken, use [unofficial version](" + UnofficialUpdate?.Url + ") (" + UnofficialUpdate?.Version + ").";
                    break;
                case ModCompatibilityStatus.Broken:
                    summary = HasSource() ? "broken, not updated yet." : "broken, not open-source.";
                    break;
                case ModCompatibilityStatus.Abandoned:
                    summary = "remove this mod (it's no longer maintained).";
                    break;
                case ModCompatibilityStatus.Obsolete:
                    summary = "remove this mod (it's obsolete).";
                    break;
                case ModCompatibilityStatus.Workaround:
                    summary = "broken, use a workaround.";
                    break;
                default:
                    summary = "compatibility unknown.";
                    break;
            }
        }
    }
}

namespace StardewModdingAPI.Toolkit.Framework.MarkdownExtensions
{
    public class ExpandCompatibilityListAnchorLinksExtension : IMarkdownExtension
    {
        public void Setup(MarkdownPipelineBuilder pipeline)
        {
        }

        public void Setup(MarkdownPipeline pipeline, IMarkdownRenderer renderer)
        {
            if (renderer is HtmlRenderer html)
                html.ObjectRenderers.ReplaceOrAdd<LinkInlineRenderer>(new ExpandCompatibilityListAnchorLinksInlineRenderer());
        }
    }

    public class ExpandCompatibilityListAnchorLinksInlineRenderer : LinkInlineRenderer
    {
        protected override void Write(HtmlRenderer renderer, LinkInline link)
        {
            if (link.Url != null && link.Url.StartsWith("#"))
            {
                var anchor = link.Url.Substring(1);
                if (anchor.Length == 0) anchor = ((link.FirstChild as LiteralInline)?.Content.ToString() ?? "").Replace(' ', '_');
                link.Url = "https://smapi.io/mods#" + anchor;
            }
            base.Write(renderer, link);
        }
    }
}
