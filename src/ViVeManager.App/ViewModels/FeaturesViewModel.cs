using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using ViVeManager.Core.Features;
using ViVeManager.Core.Localization;
using ViVeManager.Core.Mutations;
using ViVeManager.Infrastructure.Operations;

namespace ViVeManager.App.ViewModels;

public sealed record StoreOption(string Label, FeatureStoreSelection Value);
public sealed record PriorityOption(string Label, FeaturePriority Value);
public sealed record PayloadOption(string Label, FeaturePayloadKind Value);

public sealed class FeatureRowViewModel : ViewModelBase
{
    private bool isSelected;
    private Visibility advancedVisibility;

    public FeatureRowViewModel(FeatureConfiguration configuration, bool showAdvanced)
    {
        Configuration = configuration;
        advancedVisibility = showAdvanced ? Visibility.Visible : Visibility.Collapsed;
    }

    public FeatureConfiguration Configuration { get; }
    public uint FeatureId => Configuration.FeatureId;
    public string Store => Configuration.Store.ToString();
    public string State => Configuration.EnabledState.ToString();
    public string Priority => Configuration.Priority.ToString();
    public string Type => Configuration.IsExperiment ? "Experiment" : "Override";
    public uint Variant => Configuration.Variant;
    public string PayloadKind => Configuration.PayloadKind.ToString();
    public uint Payload => Configuration.Payload;
    public bool IsSelected { get => isSelected; set => SetProperty(ref isSelected, value); }
    public Visibility AdvancedVisibility { get => advancedVisibility; set => SetProperty(ref advancedVisibility, value); }
}

public sealed class FeaturesViewModel : ViewModelBase
{
    private readonly FeatureOperationService operations;
    private readonly ILocalizationService localization;
    private readonly List<FeatureConfiguration> allEntries = [];
    private string searchText = string.Empty;
    private string manualId = string.Empty;
    private string status = string.Empty;
    private bool isBusy;
    private UserMode mode;
    private StoreOption selectedStoreOption;
    private PriorityOption selectedPriorityOption;
    private PayloadOption selectedPayloadOption;
    private double variant;
    private double payload;
    private bool confirmChanges;
    private bool allowElevatedScan;

    public FeaturesViewModel(
        FeatureOperationService operations,
        ILocalizationService localization,
        bool confirmChanges,
        bool allowElevatedScan)
    {
        this.operations = operations;
        this.localization = localization;
        this.confirmChanges = confirmChanges;
        this.allowElevatedScan = allowElevatedScan;
        StoreOptions =
        [
            new(localization.Get("Store.Runtime"), FeatureStoreSelection.Runtime),
            new(localization.Get("Store.Boot"), FeatureStoreSelection.Boot),
            new(localization.Get("Store.Both"), FeatureStoreSelection.Both),
        ];
        PriorityOptions = Enum.GetValues<FeaturePriority>()
            .Where(value => value is not FeaturePriority.ImageDefault and not FeaturePriority.EKB and
                not FeaturePriority.ImageDefaultEditionOverride and not FeaturePriority.Security and
                not FeaturePriority.ImageOverride)
            .Select(value => new PriorityOption(value.ToString(), value)).ToArray();
        PayloadOptions = Enum.GetValues<FeaturePayloadKind>()
            .Select(value => new PayloadOption(value.ToString(), value)).ToArray();
        selectedStoreOption = StoreOptions[0];
        selectedPriorityOption = PriorityOptions.First(option => option.Value == FeaturePriority.User);
        selectedPayloadOption = PayloadOptions[0];
        ScanCommand = new(ScanAsync, () => !IsBusy, SetError);
        EnableCommand = new(() => ExecuteAsync(FeatureOperation.Enable), () => !IsBusy, SetError);
        DisableCommand = new(() => ExecuteAsync(FeatureOperation.Disable), () => !IsBusy, SetError);
        ResetCommand = new(() => ExecuteAsync(FeatureOperation.Reset), () => !IsBusy, SetError);
        localization.LanguageChanged += RefreshLocalizedProperties;
    }

    public ObservableCollection<FeatureRowViewModel> Entries { get; } = [];
    public IReadOnlyList<StoreOption> StoreOptions { get; }
    public IReadOnlyList<PriorityOption> PriorityOptions { get; }
    public IReadOnlyList<PayloadOption> PayloadOptions { get; }
    public AsyncCommand ScanCommand { get; }
    public AsyncCommand EnableCommand { get; }
    public AsyncCommand DisableCommand { get; }
    public AsyncCommand ResetCommand { get; }
    public string Title => localization.Get("Nav.Features");
    public string ScanLabel => localization.Get("Scan.Action");
    public string SearchPlaceholder => localization.Get("Search.Placeholder");
    public string ManualIdPlaceholder => localization.Get("ManualId.Placeholder");
    public string EnableLabel => localization.Get("Action.Enable");
    public string DisableLabel => localization.Get("Action.Disable");
    public string ResetLabel => localization.Get("Action.Reset");
    public string FeatureIdHeader => localization.Get("Table.FeatureId");
    public string StoreHeader => localization.Get("Table.Store");
    public string StateHeader => localization.Get("Table.State");
    public string PriorityHeader => localization.Get("Table.Priority");
    public string VariantHeader => localization.Get("Table.Variant");
    public string PayloadHeader => localization.Get("Table.Payload");

    public string SearchText
    {
        get => searchText;
        set
        {
            if (SetProperty(ref searchText, value ?? string.Empty))
            {
                RebuildRows();
            }
        }
    }

    public string ManualId { get => manualId; set => SetProperty(ref manualId, value ?? string.Empty); }
    public string Status { get => status; private set => SetProperty(ref status, value); }
    public bool IsBusy { get => isBusy; private set => SetProperty(ref isBusy, value); }
    public Visibility AdvancedVisibility => Mode == UserMode.Advanced ? Visibility.Visible : Visibility.Collapsed;

    public UserMode Mode
    {
        get => mode;
        set
        {
            if (SetProperty(ref mode, value))
            {
                OnPropertyChanged(nameof(AdvancedVisibility));
                foreach (var entry in Entries)
                {
                    entry.AdvancedVisibility = AdvancedVisibility;
                }
            }
        }
    }

    public StoreOption SelectedStoreOption { get => selectedStoreOption; set => SetProperty(ref selectedStoreOption, value); }
    public PriorityOption SelectedPriorityOption { get => selectedPriorityOption; set => SetProperty(ref selectedPriorityOption, value); }
    public PayloadOption SelectedPayloadOption { get => selectedPayloadOption; set => SetProperty(ref selectedPayloadOption, value); }
    public double Variant { get => variant; set => SetProperty(ref variant, Math.Clamp(value, 0, 63)); }
    public double Payload { get => payload; set => SetProperty(ref payload, Math.Clamp(value, 0, uint.MaxValue)); }
    public bool ConfirmChanges { get => confirmChanges; set => SetProperty(ref confirmChanges, value); }
    public bool AllowElevatedScan { get => allowElevatedScan; set => SetProperty(ref allowElevatedScan, value); }
    public Func<Task<bool>> ConfirmMutationAsync { get; set; } = static () => Task.FromResult(true);

    private async Task ScanAsync()
    {
        SetBusy(true);
        try
        {
            Status = localization.Get("Scan.Progress");
            var result = await operations.ScanAsync(AllowElevatedScan, CancellationToken.None);
            allEntries.Clear();
            allEntries.AddRange(result.Entries);
            RebuildRows();
            Status = result.Failures.Count == 0
                ? $"{result.Entries.Count} {localization.Get("Batch.Selection")}"
                : localization.Get("Scan.Partial");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async Task ExecuteAsync(FeatureOperation operation)
    {
        var ids = Entries.Where(entry => entry.IsSelected).Select(entry => entry.FeatureId).ToList();
        if (!string.IsNullOrWhiteSpace(ManualId))
        {
            if (!uint.TryParse(ManualId, out var manual) || manual == 0)
            {
                Status = localization.Get("Error.InvalidId");
                return;
            }

            ids.Add(manual);
        }

        ids = ids.Distinct().ToList();
        if (ids.Count == 0)
        {
            Status = localization.Get("Error.NoSelection");
            return;
        }

        if (ConfirmChanges && !await ConfirmMutationAsync())
        {
            Status = localization.Get("Action.Cancel");
            return;
        }

        SetBusy(true);
        try
        {
            var advanced = Mode == UserMode.Advanced;
            var request = new MutationRequest(ids, operation,
                advanced ? SelectedStoreOption.Value : FeatureStoreSelection.Runtime,
                advanced ? SelectedPriorityOption.Value : FeaturePriority.User,
                advanced ? (uint)Variant : 0,
                advanced ? SelectedPayloadOption.Value : FeaturePayloadKind.None,
                advanced ? (uint)Payload : 0);
            var result = await operations.ExecuteAsync(request, CancellationToken.None);
            Status = result.Outcome switch
            {
                Core.History.OperationOutcome.Success => localization.Get("Operation.Success"),
                Core.History.OperationOutcome.PartialFailure => localization.Get("Operation.Partial"),
                Core.History.OperationOutcome.Canceled => localization.Get("Uac.Canceled"),
                _ => result.Error ?? localization.Get("Operation.Failed"),
            };
            await ScanAsync();
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void RebuildRows()
    {
        var selected = Entries.Where(entry => entry.IsSelected)
            .Select(entry => (entry.FeatureId, entry.Configuration.Store)).ToHashSet();
        Entries.Clear();
        foreach (var item in allEntries.Where(item => string.IsNullOrWhiteSpace(SearchText) ||
                     item.FeatureId.ToString(System.Globalization.CultureInfo.InvariantCulture)
                         .Contains(SearchText.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            Entries.Add(new(item, Mode == UserMode.Advanced)
            {
                IsSelected = selected.Contains((item.FeatureId, item.Store)),
            });
        }
    }

    private void SetBusy(bool value)
    {
        IsBusy = value;
        ScanCommand.RaiseCanExecuteChanged();
        EnableCommand.RaiseCanExecuteChanged();
        DisableCommand.RaiseCanExecuteChanged();
        ResetCommand.RaiseCanExecuteChanged();
    }

    private void SetError(Exception exception) => Status = exception.Message;
}
