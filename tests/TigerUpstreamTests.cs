using System.IO.Compression;
using System.Text;
using Wsg.OpenXR;

static class TigerUpstreamTests {
    public static async Task Run(string root, Action<bool,string> check, Func<Func<Task>,string,Task> reject) {
        byte[] Package(bool layer = true) {
            using var buffer = new MemoryStream();
            using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, true)) {
                void Add(string name) { using var output = archive.CreateEntry(name).Open(); output.Write(Encoding.UTF8.GetBytes("fixture only; not executable")); }
                Add("OFXR-BRIDGE-test/OFXRBridgeTray.exe");
                if (layer) Add("OFXR-BRIDGE-test/ofxr/XR_APILAYER_XRFrameBridge_diagnostic.dll");
            }
            return buffer.ToArray();
        }
        var bytes = Package();
        object Asset(string name, long id, byte[] package, string? url = null, bool digest = true) => new {
            name, id, size = package.Length, state = "uploaded",
            digest = digest ? "sha256:" + SafeFiles.Hash(package) : "",
            browser_download_url = url ?? "https://github.com/tig3rmast3r/OFXR-Bridge/releases/download/test/" + name
        };
        var api = Encoding.UTF8.GetBytes(Json.Write(new[] {
            new { tag_name = "test", draft = false, prerelease = true, published_at = "2026-12-06T01:00:00Z", assets = new[] {
                Asset("OFXR-BRIDGE-0.4.1-v1200.zip", 101, bytes),
                Asset("OFXR-BRIDGE-0.4.1-v1201.zip", 102, bytes),
                Asset("OptiScaler-Assetto-Corsa.zip", 103, bytes),
                Asset("OFXR-BRIDGE-no-checksum.zip", 104, bytes, digest:false),
                Asset("OFXR-BRIDGE-wrong-host.zip", 105, bytes, "https://other.example/wrong.zip")
            } },
            new { tag_name = "test", draft = true, prerelease = false, published_at = "2026-12-06T01:00:00Z", assets = new[] { Asset("OFXR-BRIDGE-draft.zip", 106, bytes) } }
        }));
        var assets = TigerUpstream.Parse(api);
        check(assets.Count == 2 && assets.All(r => r.Prerelease && r.Files.Count == 0) && assets[0].Key != assets[1].Key,
            "Tiger discovery includes nightly builds separately and excludes drafts, unrelated assets, missing digests and wrong origins");
        var calls = 0;
        var discovered = await TigerUpstream.Discover(download: (url, limit, _) => {
            check(url.Host == "api.github.com" && url.AbsolutePath == "/repos/tig3rmast3r/OFXR-Bridge/releases" && limit < 20 * 1024 * 1024,
                "Discovery uses only the fixed official release API");
            calls++; return Task.FromResult(api);
        });
        check(calls == 1 && discovered.Count == 2, "Direct release discovery works without a catalog update");
        var first = assets[0];
        var pinned = TigerUpstream.Pin(first, bytes);
        check(pinned.ArchiveRoot == "OFXR-BRIDGE-test" && pinned.Files.Count == 2 && pinned.Files.ContainsKey("OFXRBridgeTray.exe"),
            "Accepted archive inventory is pinned under its actual package root");
        await reject(() => Task.FromResult(TigerUpstream.Pin(first, Package(false))), "Changed asset bytes rejected");
        var noLayer = Package(false);
        var broken = TigerUpstream.Parse(Encoding.UTF8.GetBytes(Json.Write(new[] { new { tag_name = "test", draft = false, prerelease = true, published_at = "2026-12-06T01:00:00Z", assets = new[] { Asset("OFXR-BRIDGE-incomplete.zip", 107, noLayer) } } })))[0];
        await reject(() => Task.FromResult(TigerUpstream.Pin(broken, noLayer)), "Incomplete package rejected before install");
        var native = new GamePreset { Provider = ProviderId.Tig3r };
        var patched = ProviderAdapters.For(ProviderId.Tig3r).PrepareConfiguration("[ofxr]\nframe_multiplier=4\ncustom=keep\n[route.hybrid]\nnew_setting=123\n", native, true, false, pinned);
        check(patched.Contains("frame_multiplier=4") && patched.Contains("custom=keep") && patched.Contains("new_setting=123") && patched.Contains("enabled=1"), "Native mode preserves provider settings and only enables selected build");
        var repo = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../.."));
        var key = File.ReadAllText(Path.Combine(repo, "assets/trust-public.pem"));
        string envelope = File.ReadAllText(Path.Combine(repo, "assets/catalog.signed.json"));
        var catalog = new Catalog(envelope, key);
        check(!catalog.VersionsNewestFirst(ProviderId.Tig3r).Any(), "No built-in Tiger dropdown fallback before discovery");
        check(catalog.VersionsNewestFirst(ProviderId.Tig3r, ["v0.4.0"]).Single().Version == "v0.4.0", "Installed reviewed Tiger remains selectable offline");
        var storage = new Storage(Path.Combine(root, "tiger-upstream"));
        catalog.SetDiscovery(assets);
        var sorted = catalog.VersionsNewestFirst(ProviderId.Tig3r).ToArray();
        check(sorted.Length == 2 && sorted[0].Key == assets[1].Key && sorted[1].Key == assets[0].Key,
            "Only live Tiger releases sort by numeric version and build descending");
        check(catalog.VersionsNewestFirst(ProviderId.Djules).Select(r => r.Version).SequenceEqual(new[] { "0.2.14.3", "0.2.14.2", "0.2.14.1", "0.2.13.4", "0.2.13.3" }),
            "Other provider versions sort newest first");
        var livePath = Environment.GetEnvironmentVariable("WSG_TIGER_RELEASE_FIXTURE");
        if (!string.IsNullOrWhiteSpace(livePath)) {
            var live = new Catalog(envelope, key);
            live.SetDiscovery(TigerUpstream.Parse(File.ReadAllBytes(livePath)));
            var liveRows = live.VersionsNewestFirst(ProviderId.Tig3r).ToArray();
            check(liveRows.Length >= 5 && liveRows.Select(r => r.Key).Distinct().Count() == liveRows.Length,
                "Live release fixture combines unique reviewed and discovered builds");
            var positions = liveRows.Select(r => r.Url.Split('/').Last()).ToArray();
            Console.WriteLine("Live dropdown (newest first): " + string.Join(" | ", positions));
            int Position(string name) => Array.FindIndex(positions, s => s.Equals(name, StringComparison.OrdinalIgnoreCase));
            check(Position("OFXR-BRIDGE-0.4.0-v1185.zip") >= 0
                && Position("OFXR-BRIDGE-0.4.0-v1185.zip") < Position("OFXR-BRIDGE-0.3.3-v994.zip")
                && Position("OFXR-BRIDGE-0.3.3-v994.zip") < Position("OFXR-BRIDGE-0.3.3-v983.zip")
                && Position("OFXR-BRIDGE-0.3.3-v983.zip") < Position("OFXR-BRIDGE-0.3.2-v773.zip")
                && Position("OFXR-BRIDGE-0.3.1-v682.zip") >= 0 && Position("OFXR-BRIDGE-0.3.1-v682.zip") < Position("OFXR-BRIDGE-0.3.1-v681.zip"),
                "Live Tiger releases place 1185, 994, 983 and 773 in descending order");
        }
        check(catalog.AvailableReleases.Any(r => r.Key == first.Key) && !catalog.Document.Releases.Any(r => r.Key == first.Key), "Discovery leaves signed catalog unchanged");
        await reject(() => Task.FromResult(catalog.Get(first.Key)), "Discovery alone cannot authorize activation");
        var accepted = catalog.AcceptUpstream(storage, first, bytes);
        check(catalog.Get(accepted.Key).Files.Count == 2, "Explicit acceptance pins verified inventory");
        var offline = new Catalog(envelope, key); offline.LoadUpstream(storage);
        check(offline.Get(accepted.Key).Sha256 == accepted.Sha256 && offline.AvailableReleases.Any(r => r.Key == accepted.Key), "Accepted package remains available offline after restart");
        var host = new FakeHost(storage.Root, "{\"version\":3,\"core\":{\"enabled\":false},\"modules\":{\"framegen\":{\"enabled\":false,\"profiles\":[]}},\"applications\":[]}");
        host.ClearVectorLayers(); var manager = new ProviderManager(storage, offline, host);
        var state = new AppState { ProviderRoot = Path.Combine(storage.Root, "mods") };
        SafeFiles.AtomicWrite(Path.Combine(storage.Root,"downloads","Tig3r-" + accepted.Sha256 + ".zip"), bytes);
        offline.SetDiscovery(assets);
        var installed = await manager.Install(assets[1], state, _ => {});
        check(installed.Version == assets[1].Version && state.Installations.Count == 1 && host.RunningTray() == null && offline.Get(installed.CatalogKey).Files.Count == 2, "Explicit install of a discovered asset verifies and pins it without activation");
        offline.Verify(installed);
        var game = new GamePreset { Provider = ProviderId.Tig3r, Executable = Path.Combine(storage.Root, "Game.exe"), Name = "Fixture game" };
        File.WriteAllText(game.Executable, "fixture"); game.Versions[ProviderId.Tig3r] = installed.Version; state.Games.Add(game);
        ISwitchHost switchHost = host; var profile = switchHost.Tig3rGameSettingsPath(game);
        SafeFiles.AtomicWrite(profile, "[ofxr]\nframe_multiplier=4\ncustom=keep\n");
        await StartupLaunch.Apply(storage, state, host, offline, game);
        check(host.RunningTray() == installed.Executable && host.LastVerifiedRelease?.Key == installed.CatalogKey && File.ReadAllText(profile).Contains("frame_multiplier=4"), "Saved upstream version can apply offline and preserve native controls");
        var off = game with { Provider = ProviderId.Off }; await StartupLaunch.Apply(storage, state, host, offline, off);
        host.Fail = "verify"; var fingerprint = new SwitchCoordinator(storage, host, offline.Verify).Fingerprint();
        await reject(() => StartupLaunch.Apply(storage, state, host, offline, game), "Failed upstream activation rolls back");
        check(host.RunningTray() == null && new SwitchCoordinator(storage, host, offline.Verify).Fingerprint() == fingerprint, "Upstream activation failure preserves the prior Off setup");
        File.WriteAllText(installed.Executable, "changed fixture");
        await reject(() => Task.Run(() => offline.Verify(installed)), "Changed installed executable is rejected before activation");
    }
}

