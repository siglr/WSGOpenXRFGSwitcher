namespace Wsg.OpenXR;

public interface IProviderAdapter
{
    ProviderId Id { get; }
    bool UsesOfficialInstaller { get; }
    string PrepareConfiguration(string existing, GamePreset game, bool enableFrameGeneration, bool keepOtherFeatures, CatalogRelease? release = null);
    void ValidateCapabilities(CatalogRelease release, EngineSettings settings);
}
public sealed class DjulesAdapter : IProviderAdapter
{
    public ProviderId Id => ProviderId.Djules;
    public bool UsesOfficialInstaller => false;
    public string PrepareConfiguration(string existing, GamePreset game, bool enableFrameGeneration, bool keepOtherFeatures, CatalogRelease? release = null) => OfxrConfiguration.Patch(existing, Id, game.For(Id), release);
    public void ValidateCapabilities(CatalogRelease release, EngineSettings settings) {
        if (release.Provider != Id) throw new InvalidDataException("Incorrect provider capabilities.");
        _ = OfxrConfiguration.Patch("", Id, settings, release);
    }
}
public sealed class ElliottAdapter : IProviderAdapter
{
    public ProviderId Id => ProviderId.Elliott;
    public bool UsesOfficialInstaller => false;
    public string PrepareConfiguration(string existing, GamePreset game, bool enableFrameGeneration, bool keepOtherFeatures, CatalogRelease? release = null) => OfxrConfiguration.Patch(existing, Id, game.For(Id), release);
    public void ValidateCapabilities(CatalogRelease release, EngineSettings settings) {
        OfxrConfiguration.Validate(Id, settings);
        if (settings.Method == "dlss" && !release.NativeDlss) throw new InvalidDataException("This Elliott release does not include native DLSS frame generation.");
    }
}
public sealed class VectorAdapter : IProviderAdapter
{
    public ProviderId Id => ProviderId.VectorXR;
    public bool UsesOfficialInstaller => true;
    public string PrepareConfiguration(string existing, GamePreset game, bool enableFrameGeneration, bool keepOtherFeatures, CatalogRelease? release = null) => VectorConfiguration.Patch(existing, game, enableFrameGeneration, keepOtherFeatures);
    public void ValidateCapabilities(CatalogRelease release, EngineSettings settings) {
        if (!new[] { "interpolate", "extrapolate" }.Contains(settings.Method)) throw new InvalidDataException("Unsupported VectorXR method.");
    }
}
public sealed class Tig3rAdapter : IProviderAdapter
{
    public ProviderId Id => ProviderId.Tig3r;
    public bool UsesOfficialInstaller => false;
    public string PrepareConfiguration(string existing, GamePreset game, bool enableFrameGeneration, bool keepOtherFeatures, CatalogRelease? release = null) {
        ValidateCapabilities(release ?? throw new InvalidDataException("Verified tig3rmast3r settings metadata is required."), game.For(Id));
        // Tiger owns all tuning; switching only controls activation.
        return OfxrConfiguration.PatchSection(existing, "ofxr", new Dictionary<string,string> { ["enabled"] = enableFrameGeneration ? "1" : "0" });
    }
    public void ValidateCapabilities(CatalogRelease release, EngineSettings settings) {
        if (release.Provider != Id || !(Tig3rConfiguration.SupportsContract(release.SettingsContract) || TigerUpstream.IsUpstream(release)))
            throw new InvalidDataException("Verified Tiger release metadata is required.");
        // Do not validate legacy WSG tuning choices; the selected build owns them.
    }
}
public static class ProviderAdapters
{
    static readonly IProviderAdapter[] Adapters = [new DjulesAdapter(), new ElliottAdapter(), new VectorAdapter(), new Tig3rAdapter()];
    public static IProviderAdapter For(ProviderId id) => Adapters.Single(a => a.Id == id);
}
