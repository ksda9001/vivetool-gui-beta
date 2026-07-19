using Microsoft.VisualStudio.TestTools.UnitTesting;
using ViVeManager.Infrastructure.History;
using ViVeManager.Infrastructure.Tests.TestSupport;

namespace ViVeManager.Infrastructure.Tests;

[TestClass]
public sealed class JsonLinesHistoryStoreTests
{
    [TestMethod]
    public async Task AppendAndReadAll_RoundTripsInAppendOrder()
    {
        using var temp = new TemporaryDirectory();
        var store = new JsonLinesHistoryStore(Path.Combine(temp.Path, "history-v1.jsonl"));
        var first = HistoryTestData.Success(Guid.NewGuid(), 1);
        var second = HistoryTestData.Success(Guid.NewGuid(), 2);

        await store.AppendAsync(first, CancellationToken.None);
        await store.AppendAsync(second, CancellationToken.None);

        CollectionAssert.AreEqual(new[] { first.Id, second.Id },
            (await store.ReadAllAsync(CancellationToken.None)).Select(item => item.Id).ToArray());
    }

    [TestMethod]
    public async Task ReadAll_QuarantinesMalformedFinalLine()
    {
        using var temp = new TemporaryDirectory();
        var path = Path.Combine(temp.Path, "history-v1.jsonl");
        var record = HistoryTestData.Success(Guid.NewGuid(), 1);
        await File.WriteAllTextAsync(path, HistoryTestData.Serialize(record) + Environment.NewLine + "{interrupted");

        var records = await new JsonLinesHistoryStore(path).ReadAllAsync(CancellationToken.None);

        Assert.AreEqual(1, records.Count);
        Assert.IsTrue(File.Exists(path + ".recovered"));
    }

    [TestMethod]
    public async Task ReadAll_RejectsMalformedMiddleLine()
    {
        using var temp = new TemporaryDirectory();
        var path = Path.Combine(temp.Path, "history-v1.jsonl");
        var first = HistoryTestData.Serialize(HistoryTestData.Success(Guid.NewGuid(), 1));
        var second = HistoryTestData.Serialize(HistoryTestData.Success(Guid.NewGuid(), 2));
        await File.WriteAllTextAsync(path, first + Environment.NewLine + "broken" + Environment.NewLine + second);

        await Assert.ThrowsExactlyAsync<HistoryCorruptException>(
            () => new JsonLinesHistoryStore(path).ReadAllAsync(CancellationToken.None));
    }

    [TestMethod]
    public async Task ConcurrentAppend_ProducesCompleteRecords()
    {
        using var temp = new TemporaryDirectory();
        var store = new JsonLinesHistoryStore(Path.Combine(temp.Path, "history-v1.jsonl"));
        await Task.WhenAll(Enumerable.Range(1, 20)
            .Select(value => store.AppendAsync(HistoryTestData.Success(Guid.NewGuid(), (uint)value), CancellationToken.None)));
        Assert.AreEqual(20, (await store.ReadAllAsync(CancellationToken.None)).Count);
    }

    [TestMethod]
    public async Task ExportAndClear_CopyThenRemoveHistory()
    {
        using var temp = new TemporaryDirectory();
        var path = Path.Combine(temp.Path, "history-v1.jsonl");
        var export = Path.Combine(temp.Path, "export.jsonl");
        var store = new JsonLinesHistoryStore(path);
        await store.AppendAsync(HistoryTestData.Success(Guid.NewGuid(), 1), CancellationToken.None);

        await store.ExportAsync(export, CancellationToken.None);
        await store.ClearAsync(CancellationToken.None);

        Assert.IsTrue(File.Exists(export));
        Assert.IsFalse(File.Exists(path));
    }
}
