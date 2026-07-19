using System.Collections.ObjectModel;
using ViVeManager.Core.History;
using ViVeManager.Core.Localization;
using ViVeManager.Infrastructure.Operations;

namespace ViVeManager.App.ViewModels;

public sealed record HistoryRowViewModel(OperationHistoryRecord Record)
{
    public string Timestamp => Record.CompletedAt.LocalDateTime.ToString("g");
    public string Operation => Record.Operation.ToString();
    public string FeatureIds => string.Join(", ", Record.Items.Select(item => item.Mutation.FeatureId).Distinct());
    public string Outcome => Record.Outcome.ToString();
    public string Environment => $"{Record.Environment.WindowsBuild} · {Record.Environment.Architecture}";
    public bool CanUndo => Record.CanUndo;
}

public sealed class HistoryViewModel : ViewModelBase
{
    private readonly IHistoryStore historyStore;
    private readonly FeatureOperationService operations;
    private readonly ILocalizationService localization;
    private HistoryRowViewModel? selectedRecord;
    private string status = string.Empty;

    public HistoryViewModel(
        IHistoryStore historyStore,
        FeatureOperationService operations,
        ILocalizationService localization)
    {
        this.historyStore = historyStore;
        this.operations = operations;
        this.localization = localization;
        RefreshCommand = new(RefreshAsync, onError: SetError);
        UndoCommand = new(UndoAsync, () => SelectedRecord?.CanUndo == true, SetError);
        ClearCommand = new(ClearAsync, onError: SetError);
        localization.LanguageChanged += RefreshLocalizedProperties;
    }

    public ObservableCollection<HistoryRowViewModel> Records { get; } = [];
    public AsyncCommand RefreshCommand { get; }
    public AsyncCommand UndoCommand { get; }
    public AsyncCommand ClearCommand { get; }
    public string Title => localization.Get("Nav.History");
    public string RefreshLabel => localization.Get("Scan.Refresh");
    public string UndoLabel => localization.Get("Action.Undo");
    public string ClearLabel => localization.Get("Action.Clear");
    public string EmptyText => localization.Get("History.Empty");
    public string Status { get => status; private set => SetProperty(ref status, value); }

    public HistoryRowViewModel? SelectedRecord
    {
        get => selectedRecord;
        set
        {
            if (SetProperty(ref selectedRecord, value))
            {
                UndoCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public async Task RefreshAsync()
    {
        Records.Clear();
        foreach (var record in (await historyStore.ReadAllAsync(CancellationToken.None))
                     .OrderByDescending(record => record.CompletedAt))
        {
            Records.Add(new(record));
        }
    }

    private async Task UndoAsync()
    {
        if (SelectedRecord is null)
        {
            return;
        }

        var result = await operations.UndoAsync(SelectedRecord.Record.Id, CancellationToken.None);
        Status = result.Error ?? result.Outcome.ToString();
        await RefreshAsync();
    }

    private async Task ClearAsync()
    {
        await historyStore.ClearAsync(CancellationToken.None);
        await RefreshAsync();
    }

    private void SetError(Exception exception) => Status = exception.Message;
}
