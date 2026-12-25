using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Pathoschild.Http.Client;
using StardewModdingAPI.Toolkit.Framework.Clients.CurseForgeExport.ResponseModels;
using StardewModdingAPI.Toolkit.Framework.Clients.ModDropExport.ResponseModels;
using StardewModdingAPI.Toolkit.Framework.Clients.NexusExport.ResponseModels;
using StardewModdingAPI.Toolkit.Serialization;

namespace StardewModdingAPI.Toolkit.Framework.Clients
{
    public record ApiCacheHeaders
    {
        public readonly DateTimeOffset LastModified;
        public readonly string EntityTag;

        public ApiCacheHeaders(DateTimeOffset lastModified, string entityTag)
        {
            LastModified = lastModified;
            EntityTag = entityTag;
        }

        public static ApiCacheHeaders FromResponse(IResponse response, bool trimGzipSuffix = true)
        {
            var modified = response.Message.Content?.Headers.LastModified
                ?? throw new InvalidOperationException("The response has no Last-Modified header");
            var tag = response.Message.Headers.ETag?.Tag;
            if (trimGzipSuffix) tag = tag?.Replace("-gzip\"", "\"");
            return new ApiCacheHeaders(modified, tag);
        }
    }

    internal sealed class ExportClient : IDisposable
    {
        private readonly IClient client;

        internal ExportClient(string userAgent, string baseUrl)
        {
            client = new FluentClient(baseUrl).SetUserAgent(userAgent);
        }

        internal async Task<ApiCacheHeaders> HeadersAsync()
        {
            var response = await client.SendAsync(HttpMethod.Head, "");
            return ApiCacheHeaders.FromResponse(response, true);
        }

        internal async Task<(T, ApiCacheHeaders)> FetchAsync<T>()
        {
            var response = await client.GetAsync("");
            var data = new JsonHelper().Deserialize<T>(await response.AsString());
            return (data, ApiCacheHeaders.FromResponse(response, true));
        }

        public void Dispose() => client.Dispose();
    }
}

namespace StardewModdingAPI.Toolkit.Framework.Clients.CurseForgeExport
{
    public interface ICurseForgeExportApiClient : IDisposable
    {
        Task<ApiCacheHeaders> FetchCacheHeadersAsync();
        Task<CurseForgeFullExport> FetchExportAsync();
    }

    public class CurseForgeExportApiClient : ICurseForgeExportApiClient
    {
        private readonly ExportClient client;

        public CurseForgeExportApiClient(string userAgent, string baseUrl)
        {
            client = new ExportClient(userAgent, baseUrl);
        }

        public Task<ApiCacheHeaders> FetchCacheHeadersAsync() => client.HeadersAsync();

        public async Task<CurseForgeFullExport> FetchExportAsync()
        {
            var (data, headers) = await client.FetchAsync<CurseForgeFullExport>();
            data.CacheHeaders = headers;
            return data;
        }

        public void Dispose() => client.Dispose();
    }
}

namespace StardewModdingAPI.Toolkit.Framework.Clients.ModDropExport
{
    public interface IModDropExportApiClient : IDisposable
    {
        Task<ApiCacheHeaders> FetchCacheHeadersAsync();
        Task<ModDropFullExport> FetchExportAsync();
    }

    public class ModDropExportApiClient : IModDropExportApiClient
    {
        private readonly ExportClient client;

        public ModDropExportApiClient(string userAgent, string baseUrl)
        {
            client = new ExportClient(userAgent, baseUrl);
        }

        public Task<ApiCacheHeaders> FetchCacheHeadersAsync() => client.HeadersAsync();

        public async Task<ModDropFullExport> FetchExportAsync()
        {
            var (data, headers) = await client.FetchAsync<ModDropFullExport>();
            data.CacheHeaders = headers;
            return data;
        }

        public void Dispose() => client.Dispose();
    }
}

namespace StardewModdingAPI.Toolkit.Framework.Clients.NexusExport
{
    public interface INexusExportApiClient : IDisposable
    {
        Task<ApiCacheHeaders> FetchCacheHeadersAsync();
        Task<NexusFullExport> FetchExportAsync();
    }

    public class NexusExportApiClient : INexusExportApiClient
    {
        private readonly ExportClient client;

        public NexusExportApiClient(string userAgent, string baseUrl)
        {
            client = new ExportClient(userAgent, baseUrl);
        }

        public Task<ApiCacheHeaders> FetchCacheHeadersAsync() => client.HeadersAsync();

        public async Task<NexusFullExport> FetchExportAsync()
        {
            var (data, headers) = await client.FetchAsync<NexusFullExport>();
            data.CacheHeaders = headers;
            return data;
        }

        public void Dispose() => client.Dispose();
    }
}

namespace StardewModdingAPI.Toolkit.Framework.Clients.CurseForgeExport.ResponseModels
{
    public enum CurseForgeFileGroupType { None, Main, Optional, OldMain, OldOptional }

    public class CurseForgeAuthorExport
    {
        public uint Id { get; set; }
        public string Name { get; set; }
    }

    public class CurseForgeFileExport
    {
        [JsonExtensionData]
        public Dictionary<string, object> OtherFields;

        public long Id { get; set; }
        public string DisplayName { get; set; }
        public string FileName { get; set; }
        public DateTimeOffset FileDate { get; set; }
        public int ReleaseType { get; set; }
        public int VersionTypeId { get; set; }
        public string GameVersion { get; set; }
        public CurseForgeFileGroupType? FileGroupType { get; set; }
    }

    public class CurseForgeModExport
    {
        [JsonExtensionData]
        public Dictionary<string, object> OtherFields;

        public long Id { get; set; }
        public string Name { get; set; }
        public string ModPageUrl { get; set; }
        public CurseForgeAuthorExport[] Authors { get; set; }
        public CurseForgeFileExport[] Files { get; set; }
        public DateTimeOffset DateCreated { get; set; }
        public DateTimeOffset DateModified { get; set; }
        public DateTimeOffset DateReleased { get; set; }
    }

    public class CurseForgeFullExport
    {
        public ApiCacheHeaders CacheHeaders;
        public Dictionary<uint, CurseForgeModExport> Mods { get; set; }
    }
}

namespace StardewModdingAPI.Toolkit.Framework.Clients.ModDropExport.ResponseModels
{
    public class ModDropFileExport
    {
        [JsonExtensionData]
        public Dictionary<string, object> OtherFields;

        public uint Id { get; set; }
        public string Name { get; set; }
        public string FileName { get; set; }
        public string Version { get; set; }
        public string Description { get; set; }
        public long DateCreated { get; set; }
        public bool IsDefault { get; set; }
        public bool IsAlternative { get; set; }
        public bool IsDeleted { get; set; }
        public bool IsHidden { get; set; }
        public bool IsOld { get; set; }
        public bool IsPreRelease { get; set; }
    }

    public class ModDropModExport
    {
        [JsonExtensionData]
        public Dictionary<string, object> OtherFields;

        public uint Id { get; set; }
        public string Title { get; set; }
        public string PageUrl { get; set; }
        public string UserName { get; set; }
        public string AuthorName { get; set; }
        public int Status { get; set; }
        public bool IsDeleted { get; set; }
        public bool IsPublished { get; set; }
        public bool IsUnlocked { get; set; }
        public long DatePublished { get; set; }
        public long DateUpdated { get; set; }
        public ModDropFileExport[] Files { get; set; }
    }

    public class ModDropFullExport
    {
        public ApiCacheHeaders CacheHeaders;
        public Dictionary<long, ModDropModExport> Mods { get; set; }
    }
}

namespace StardewModdingAPI.Toolkit.Framework.Clients.NexusExport.ResponseModels
{
    public class NexusFileExport
    {
        [JsonExtensionData]
        public Dictionary<string, object> OtherFields;

        public long Uid { get; set; }
        public string Name { get; set; }
        public string FileName { get; set; }
        public string Version { get; set; }
        public string Description { get; set; }
        public uint CategoryId { get; set; }
        public bool Primary { get; set; }
        public long UploadedAt { get; set; }
        public long? SizeInBytes { get; set; }
    }

    public class NexusModExport
    {
        [JsonExtensionData]
        public Dictionary<string, object> OtherFields;

        public long Uid { get; set; }
        public string Name { get; set; }
        public string Author { get; set; }
        public string Uploader { get; set; }
        public int UploaderId { get; set; }
        public string Description { get; set; }
        public string Version { get; set; }
        public int CategoryId { get; set; }
        public bool Adult { get; set; }
        public bool AllowView { get; set; }
        public bool Moderated { get; set; }
        public bool Published { get; set; }
        public Dictionary<uint, NexusFileExport> Files { get; set; }
    }

    public class NexusFullExport
    {
        public ApiCacheHeaders CacheHeaders;
        public Dictionary<uint, NexusModExport> Data { get; set; }
    }
}
