using System.Collections.ObjectModel;
using System.Collections.Specialized;

namespace FileVault.Desktop.ViewModels;

/// <summary>
/// An ObservableCollection that supports adding a range of items with a single
/// CollectionChanged Add notification, preventing per-item UI refresh on large sets.
/// WPF DataGrid handles a multi-item Add notification correctly with UI virtualisation.
/// </summary>
internal sealed class RangeObservableCollection<T> : ObservableCollection<T>
{
    private bool _suppressNotifications;

    public RangeObservableCollection() { }

    public RangeObservableCollection(IEnumerable<T> items) : base(items) { }

    /// <summary>
    /// Adds all items and fires a single Add notification with the full range,
    /// keeping WPF DataGrid virtualisation working correctly.
    /// </summary>
    public void AddRange(IEnumerable<T> range)
    {
        ArgumentNullException.ThrowIfNull(range);

        List<T> newItems = range.ToList();
        if (newItems.Count == 0) return;

        int startIndex = Items.Count;

        _suppressNotifications = true;
        try
        {
            foreach (T item in newItems)
            {
                Items.Add(item);
            }
        }
        finally
        {
            _suppressNotifications = false;
        }

        // ListCollectionView (used by WPF DataGrid) rejects multi-item Add notifications.
        // Fire Reset instead — single UI refresh, no per-item overhead.
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(
            NotifyCollectionChangedAction.Reset));
    }

    protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
    {
        if (!_suppressNotifications)
        {
            base.OnCollectionChanged(e);
        }
    }
}
