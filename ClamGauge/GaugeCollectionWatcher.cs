namespace ClamGauge;

using System.Collections.Specialized;

internal sealed class GaugeCollectionWatcher(Action changed, Action itemChanging, Action itemChanged)
{
    private readonly List<GaugeRange> items = [];

    private INotifyCollectionChanged? source;
    private bool active;
    private bool subscribed;

    public void Watch(object? value)
    {
        Unsubscribe();
        source = value as INotifyCollectionChanged;
        Subscribe();
    }

    public void Activate()
    {
        active = true;
        Subscribe();
    }

    public void Deactivate()
    {
        Unsubscribe();
        active = false;
    }

    private void Subscribe()
    {
        if (active && !subscribed && (source is not null))
        {
            source.CollectionChanged += OnCollectionChanged;
            subscribed = true;
            WatchItems();
        }
    }

    private void Unsubscribe()
    {
        if (subscribed && (source is not null))
        {
            source.CollectionChanged -= OnCollectionChanged;
        }

        subscribed = false;
        UnwatchItems();
    }

    private void WatchItems()
    {
        if (source is not IEnumerable<GaugeRange> ranges)
        {
            return;
        }

        foreach (var item in ranges)
        {
            item.Changing += itemChanging;
            item.Changed += itemChanged;
            items.Add(item);
        }
    }

    private void UnwatchItems()
    {
        foreach (var item in items)
        {
            item.Changing -= itemChanging;
            item.Changed -= itemChanged;
        }

        items.Clear();
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        UnwatchItems();
        WatchItems();
        changed();
    }
}
