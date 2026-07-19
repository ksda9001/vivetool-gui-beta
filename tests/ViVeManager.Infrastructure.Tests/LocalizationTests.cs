using Microsoft.VisualStudio.TestTools.UnitTesting;
using ViVeManager.Infrastructure.Localization;
using ViVeManager.Infrastructure.Settings;
using ViVeManager.Infrastructure.Tests.TestSupport;

namespace ViVeManager.Infrastructure.Tests;

[TestClass]
public sealed class LocalizationTests
{
    [TestMethod]
    public async Task MissingChineseKey_FallsBackToEnglish()
    {
        using var harness = LocalizationHarness.Create(
            en: new() { ["Action.Enable"] = "Enable" }, zh: new());

        await harness.Service.SetLanguageAsync("zh-CN", CancellationToken.None);

        Assert.AreEqual("Enable", harness.Service.Get("Action.Enable"));
    }

    [TestMethod]
    public async Task Import_RejectsXamlAndDuplicateKeys()
    {
        using var harness = LocalizationHarness.CreateDefault();
        await Assert.ThrowsExactlyAsync<LanguagePackValidationException>(() => harness.Service.ImportAsync(
            """{"schemaVersion":1,"languageTag":"xx","displayName":"X","strings":{"A":"<ResourceDictionary/>"}}""",
            CancellationToken.None));
        await Assert.ThrowsExactlyAsync<LanguagePackValidationException>(() => harness.Service.ImportAsync(
            """{"schemaVersion":1,"languageTag":"xx","displayName":"X","strings":{"A":"one","A":"two"}}""",
            CancellationToken.None));
    }

    [TestMethod]
    public async Task Import_RoundTripsValidatedLanguagePack()
    {
        using var harness = LocalizationHarness.CreateDefault();
        await harness.Service.ImportAsync(
            """{"schemaVersion":1,"languageTag":"fr-FR","displayName":"Français","strings":{"Action.Enable":"Activer"}}""",
            CancellationToken.None);
        Assert.IsTrue(harness.Service.InstalledLanguages.Any(language => language.LanguageTag == "fr-FR"));
        await harness.Service.SetLanguageAsync("fr-FR", CancellationToken.None);
        Assert.AreEqual("Activer", harness.Service.Get("Action.Enable"));
    }

    [TestMethod]
    public async Task BuiltInLanguagePacks_HaveIdenticalKeys()
    {
        using var harness = LocalizationHarness.CreateDefault();
        CollectionAssert.AreEquivalent(harness.EnglishKeys.ToArray(), harness.ChineseKeys.ToArray());
        await Task.CompletedTask;
    }

    [TestMethod]
    public async Task SettingsStore_RoundTripsAtomicJson()
    {
        using var temp = new TemporaryDirectory();
        var store = new AppSettingsStore(Path.Combine(temp.Path, "settings-v1.json"));
        var expected = new AppSettings("zh-CN", AppTheme.Dark, false, true);
        await store.SaveAsync(expected, CancellationToken.None);
        Assert.AreEqual(expected, await store.LoadAsync(CancellationToken.None));
        Assert.IsFalse(File.Exists(Path.Combine(temp.Path, "settings-v1.json.tmp")));
    }

    [TestMethod]
    public async Task SettingsStore_UsesSystemLanguageBeforeFirstSave()
    {
        using var temp = new TemporaryDirectory();
        var store = new AppSettingsStore(Path.Combine(temp.Path, "settings-v1.json"));

        var settings = await store.LoadAsync(CancellationToken.None);

        Assert.AreEqual("system", settings.Language);
    }
}
