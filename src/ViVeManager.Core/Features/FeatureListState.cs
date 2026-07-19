using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ViVeManager.Core.Features;

public enum UserMode
{
    Basic,
    Advanced,
}

public sealed class FeatureListState : INotifyPropertyChanged
{
    private IReadOnlyList<FeatureConfiguration> allEntries = [];
    private IReadOnlyList<FeatureConfiguration> visibleEntries = [];
    private string searchText = string.Empty;
    private UserMode mode;

    private FeatureListState(IEnumerable<FeatureConfiguration> entries)
    {
        ReplaceEntries(entries);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string SearchText
    {
        get => searchText;
        set
        {
            if (Set(ref searchText, value ?? string.Empty))
            {
                ApplyFilter();
            }
        }
    }

    public UserMode Mode
    {
        get => mode;
        set
        {
            if (Set(ref mode, value))
            {
                OnPropertyChanged(nameof(ShowAdvancedFields));
            }
        }
    }

    public bool ShowAdvancedFields => Mode == UserMode.Advanced;

    public IReadOnlyList<FeatureConfiguration> VisibleEntries => visibleEntries;

    public static FeatureListState Create(IEnumerable<FeatureConfiguration> entries) => new(entries);

    public void ReplaceEntries(IEnumerable<FeatureConfiguration> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);
        allEntries = entries.OrderBy(item => item.FeatureId)
            .ThenBy(item => item.Store)
            .ThenBy(item => item.Priority)
            .ToArray();
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        visibleEntries = string.IsNullOrWhiteSpace(SearchText)
            ? allEntries
            : allEntries.Where(item => item.FeatureId.ToString(System.Globalization.CultureInfo.InvariantCulture)
                .Contains(SearchText.Trim(), StringComparison.OrdinalIgnoreCase)).ToArray();
        OnPropertyChanged(nameof(VisibleEntries));
    }

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new(propertyName));
}
