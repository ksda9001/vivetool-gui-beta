using System.Text.Json;
using ViVeManager.Infrastructure.Localization;

namespace ViVeManager.Infrastructure.Tests.TestSupport;

internal sealed class LocalizationHarness : IDisposable
{
    private readonly TemporaryDirectory temp;

    private LocalizationHarness(
        TemporaryDirectory temp,
        JsonLocalizationService service,
        IReadOnlyCollection<string> englishKeys,
        IReadOnlyCollection<string> chineseKeys)
    {
        this.temp = temp;
        Service = service;
        EnglishKeys = englishKeys;
        ChineseKeys = chineseKeys;
    }

    public JsonLocalizationService Service { get; }
    public IReadOnlyCollection<string> EnglishKeys { get; }
    public IReadOnlyCollection<string> ChineseKeys { get; }

    public static LocalizationHarness Create(
        Dictionary<string, string> en,
        Dictionary<string, string> zh)
    {
        var temp = new TemporaryDirectory();
        var builtIn = Path.Combine(temp.Path, "BuiltIn");
        var imported = Path.Combine(temp.Path, "Imported");
        Directory.CreateDirectory(builtIn);
        WritePack(Path.Combine(builtIn, "en-US.json"), "en-US", "English", en);
        WritePack(Path.Combine(builtIn, "zh-CN.json"), "zh-CN", "简体中文", zh);
        var service = new JsonLocalizationService(builtIn, imported, "en-US");
        return new(temp, service, en.Keys.ToArray(), zh.Keys.ToArray());
    }

    public static LocalizationHarness CreateDefault()
    {
        var strings = new Dictionary<string, string>
        {
            ["Action.Enable"] = "Enable",
            ["Action.Disable"] = "Disable",
            ["Mode.Basic"] = "Basic",
        };
        return Create(strings, strings.ToDictionary(pair => pair.Key, pair => "中:" + pair.Value));
    }

    public void Dispose() => temp.Dispose();

    private static void WritePack(
        string path,
        string tag,
        string displayName,
        Dictionary<string, string> strings)
    {
        var pack = new LanguagePack(1, tag, displayName, strings);
        File.WriteAllText(path, JsonSerializer.Serialize(pack, LanguagePackJsonContext.Default.LanguagePack));
    }
}
