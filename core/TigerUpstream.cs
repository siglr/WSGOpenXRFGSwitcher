using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Wsg.OpenXR;

// The official upstream is a separate trust source, never a replacement for
// WSG's signed catalog. Discovering an asset does not authorize its execution.
public static class TigerUpstream
{
    public const string Repository = "tig3rmast3r/OFXR-Bridge";
    public const string Contract = "tig3r-native";
    const string BaseUrl = "https://github.com/" + Repository + "/releases/download/";
    const string Tray = "OFXRBridgeTray.exe";
    const string Layer = "ofxr/XR_APILAYER_XRFrameBridge_diagnostic.dll";
    static readonly byte[] Entropy = Encoding.UTF8.GetBytes("WSG-OpenXR-FG-Switcher upstream asset records v1");
    static readonly Regex AssetName = new(@"^OFXR-BRIDGE-[a-zA-Z0-9][a-zA-Z0-9._-]{0,100}\.zip$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    static readonly Regex Tag = new(@"^[a-zA-Z0-9][a-zA-Z0-9._-]{0,100}$", RegexOptions.CultureInvariant);
    static bool Hash(string? s) => s != null && s.Length == 64 && s.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f');
    static string Version(string name, long id, string sha) => "github-" + name[..^4] + "-" + id + "-" + sha[..12];
    public static bool IsUpstream(CatalogRelease? release) => release?.SettingsContract == Contract && release.Provider == ProviderId.Tig3r;
    public static string Label(string version) {
        if (!version.StartsWith("github-OFXR-BRIDGE-", StringComparison.OrdinalIgnoreCase)) return version;
        var last = version.LastIndexOf('-'); var previous = last > 0 ? version.LastIndexOf('-', last - 1) : -1;
        return previous > 7 && version.Length - last - 1 >= 6 ? version[7..previous].Replace("OFXR-BRIDGE-", "", StringComparison.OrdinalIgnoreCase) + " (GitHub " + version[(last + 1)..][..6] + ")" : version;
    }
    public static IReadOnlyList<CatalogRelease> Parse(byte[] bytes) {
        var root = JsonNode.Parse(bytes)?.AsArray() ?? throw new InvalidDataException("Missing Tiger release list.");
        var result = new List<CatalogRelease>();
        foreach (var release in root.OfType<JsonObject>()) {
            if (release["draft"]?.GetValue<bool>() == true || release["published_at"] == null) continue;
            var tag = release["tag_name"]?.GetValue<string>() ?? "";
            if (!Tag.IsMatch(tag)) continue;
            if (release["assets"] is not JsonArray assets) continue;
            foreach (var asset in assets.OfType<JsonObject>()) {
                var name = asset["name"]?.GetValue<string>() ?? "";
                var id = asset["id"]?.GetValue<long>() ?? 0;
                var size = asset["size"]?.GetValue<long>() ?? 0;
                var digest = asset["digest"]?.GetValue<string>() ?? "";
                var url = asset["browser_download_url"]?.GetValue<string>() ?? "";
                if (!AssetName.IsMatch(name) || id <= 0 || size <= 0 || size > 512L * 1024 * 1024 ||
                    !digest.StartsWith("sha256:", StringComparison.Ordinal) || !Hash(digest[7..]) ||
                    !string.Equals(url, BaseUrl + tag + "/" + name, StringComparison.Ordinal) ||
                    asset["state"]?.GetValue<string>() != "uploaded") continue;
                var item = new CatalogRelease { Provider = ProviderId.Tig3r, Repository = Repository,
                    Version = Version(name, id, digest[7..]), Url = url, Sha256 = digest[7..], Size = size, Executable = Tray,
                    SettingsContract = Contract, Prerelease = release["prerelease"]?.GetValue<bool>() == true,
                    Compatibility = "Official GitHub build; not reviewed by WSG. Use native settings.",
                    MinimumSwitcherVersion = "0.1.6", UpstreamAssetId = id };
                if (DateTimeOffset.TryParse(release["published_at"]?.GetValue<string>(), out var published)) item.PublishedAt = published;
                result.Add(item);
            }
        }
        return result.DistinctBy(r => r.Key).OrderBy(r => r.PublishedAt).ThenBy(r => r.UpstreamAssetId).ToArray();
    }
    public static async Task<IReadOnlyList<CatalogRelease>> Discover(CancellationToken token = default, Func<Uri, long, CancellationToken, Task<byte[]>>? download = null) {
        var all = new List<CatalogRelease>();
        for (int page = 1; page <= 10; page++) {
            var bytes = await (download ?? Downloads.Get)(new Uri("https://api.github.com/repos/" + Repository + "/releases?per_page=100&page=" + page), 12 * 1024 * 1024, token);
            all.AddRange(Parse(bytes));
            if (JsonNode.Parse(bytes)?.AsArray().Count < 100) return all.DistinctBy(r => r.Key).OrderBy(r => r.PublishedAt).ThenBy(r => r.UpstreamAssetId).ToArray();
        }
        throw new InvalidDataException("Tiger's release history exceeds the discovery limit.");
    }
    public static void Validate(CatalogRelease item, bool pinned) {
        if (item.Files == null || item.ArchiveRoot == null || item.Url == null || !IsUpstream(item) || item.Repository != Repository || item.Executable != Tray || item.UpstreamAssetId <= 0
            || item.Size <= 0 || item.Size > 512L * 1024 * 1024 || !Hash(item.Sha256) || !item.Url.StartsWith(BaseUrl, StringComparison.Ordinal))
            throw new InvalidDataException("Invalid upstream Tiger asset identity.");
        var segments = item.Url[BaseUrl.Length..].Split('/');
        if (segments.Length != 2 || !Tag.IsMatch(segments[0]) || !AssetName.IsMatch(segments[1])
            || item.Version != Version(segments[1], item.UpstreamAssetId, item.Sha256))
            throw new InvalidDataException("Invalid upstream Tiger asset URL.");
        SafeFiles.Child(Path.GetTempPath(), item.Version);
        if (!pinned) { if (item.Files.Count != 0) throw new InvalidDataException("Unexpected discovery inventory."); return; }
        if (item.ArchiveRoot.Length != 0) SafeFiles.Child(Path.GetTempPath(), item.ArchiveRoot);
        if (item.Files.Count is < 2 or > 10000 || !item.Files.ContainsKey(Tray) || !item.Files.ContainsKey(Layer))
            throw new InvalidDataException("This build does not contain the supported Tiger tray and OpenXR layer layout.");
        foreach (var pair in item.Files) { SafeFiles.Child(Path.GetTempPath(), pair.Key); if (!Hash(pair.Value)) throw new InvalidDataException("Invalid upstream inventory."); }
    }
    public static CatalogRelease Pin(CatalogRelease discovered, byte[] bytes) {
        Validate(discovered, false);
        if (bytes.LongLength != discovered.Size || SafeFiles.Hash(bytes) != discovered.Sha256) throw new InvalidDataException("GitHub asset digest or size changed.");
        using var archive = new ZipArchive(new MemoryStream(bytes));
        if (archive.Entries.Count > 10000) throw new InvalidDataException("Too many archive files.");
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase); var files = new Dictionary<string,string>(StringComparer.Ordinal);
        long total = 0;
        foreach (var entry in archive.Entries) {
            var normalized = entry.FullName.Replace('\\', '/'); var name = normalized.TrimEnd('/');
            if (name.Length == 0) continue;
            SafeFiles.Child(Path.GetTempPath(), name);
            if (!seen.Add(name) || ((entry.ExternalAttributes >> 16) & 0xF000) == 0xA000 || (entry.ExternalAttributes & 0x400) != 0)
                throw new InvalidDataException("Duplicate or linked archive entry.");
            total += entry.Length; if (total > 1024L * 1024 * 1024) throw new InvalidDataException("Archive expansion limit exceeded.");
            if (normalized.EndsWith('/')) continue;
            using var stream = entry.Open(); files.Add(name, Convert.ToHexStringLower(SHA256.HashData(stream)));
        }
        var trays = files.Keys.Where(k => k == Tray || k.EndsWith("/" + Tray, StringComparison.Ordinal)).ToArray();
        if (trays.Length != 1) throw new InvalidDataException("Expected one Tiger tray executable.");
        var root = trays[0] == Tray ? "" : trays[0][..^(Tray.Length + 1)];
        if (root.Contains('/')) throw new InvalidDataException("Unsupported nested Tiger archive.");
        if (root.Length != 0 && files.Keys.Any(k => !k.StartsWith(root + "/", StringComparison.Ordinal)))
            throw new InvalidDataException("Files outside the Tiger package folder.");
        var pinned = discovered with { ArchiveRoot = root, Files = files.ToDictionary(p => root == "" ? p.Key : p.Key[(root.Length + 1)..], p => p.Value, StringComparer.Ordinal) };
        Validate(pinned, true);
        return pinned;
    }
    static string Root(Storage storage) => Path.Combine(storage.Root, "accepted-tiger-assets");
    static string RecordPath(Storage storage, CatalogRelease item) => SafeFiles.Child(Root(storage), SafeFiles.Hash(Encoding.UTF8.GetBytes(item.Key)) + ".dpapi");
    public static void Save(Storage storage, CatalogRelease item) {
        Validate(item, true);
        var path = RecordPath(storage, item);
        if (File.Exists(path)) throw new InvalidDataException("This upstream package identity is already pinned.");
        SafeFiles.AtomicWrite(path, ProtectedData.Protect(Encoding.UTF8.GetBytes(Json.Write(item)), Entropy, DataProtectionScope.CurrentUser));
    }
    public static IEnumerable<CatalogRelease> Load(Storage storage) {
        var root = Root(storage); SafeFiles.NoLinks(root); if (!Directory.Exists(root)) yield break;
        foreach (var path in Directory.GetFiles(root, "*.dpapi", SearchOption.TopDirectoryOnly).Take(500)) {
            CatalogRelease? item = null;
            try {
                SafeFiles.NoLinks(path);
                if (new FileInfo(path).Length > 4 * 1024 * 1024) throw new InvalidDataException("Upstream record too large.");
                item = Json.Read<CatalogRelease>(Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(path), Entropy, DataProtectionScope.CurrentUser)));
                Validate(item, true); if (RecordPath(storage, item) != path) throw new InvalidDataException("Upstream record identity changed.");
            } catch (Exception ex) when (ex is IOException or CryptographicException or InvalidDataException or System.Text.Json.JsonException or UnauthorizedAccessException) {
                storage.Log("Upstream Tiger record ignored: " + ex.Message); item = null;
            }
            if (item != null) yield return item;
        }
    }
}

