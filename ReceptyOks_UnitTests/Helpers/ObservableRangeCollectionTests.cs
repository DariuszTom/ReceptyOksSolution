using System.Collections.Specialized;
using System.ComponentModel;
using ReceptyOks.Helpers;

namespace ReceptyOks_UnitTests.Helpers;

[TestFixture]
public class ObservableRangeCollectionTests
{
    private static (List<NotifyCollectionChangedEventArgs> CollectionEvents, List<string?> PropertyNames) Track<T>(
        ObservableRangeCollection<T> collection)
    {
        var collectionEvents = new List<NotifyCollectionChangedEventArgs>();
        var propertyNames = new List<string?>();
        collection.CollectionChanged += (_, e) => collectionEvents.Add(e);
        ((INotifyPropertyChanged)collection).PropertyChanged += (_, e) => propertyNames.Add(e.PropertyName);
        return (collectionEvents, propertyNames);
    }

    [Test]
    public void Constructor_Default_CreatesEmptyCollection()
    {
        var collection = new ObservableRangeCollection<int>();

        Assert.That(collection, Is.Empty);
    }

    [Test]
    public void Constructor_WithCollection_CopiesItemsInOrder()
    {
        var source = new List<int> { 3, 1, 2 };

        var collection = new ObservableRangeCollection<int>(source);
        source.Add(4);

        Assert.That(collection, Is.EqualTo(new[] { 3, 1, 2 }));
    }

    [Test]
    public void ReplaceRange_NonEmptyItems_ReplacesAllItemsInOrder()
    {
        var collection = new ObservableRangeCollection<string>(["a", "b", "c"]);

        collection.ReplaceRange(["x", "y"]);

        Assert.That(collection, Is.EqualTo(new[] { "x", "y" }));
    }

    [Test]
    public void ReplaceRange_NonEmptyItems_RaisesSingleResetAndCountAndIndexerNotifications()
    {
        var collection = new ObservableRangeCollection<int>([1, 2]);
        var (collectionEvents, propertyNames) = Track(collection);

        collection.ReplaceRange([7, 8, 9]);

        Assert.That(collectionEvents, Has.Count.EqualTo(1));
        Assert.That(collectionEvents[0].Action, Is.EqualTo(NotifyCollectionChangedAction.Reset));
        Assert.That(propertyNames, Is.EqualTo(new[] { "Count", "Item[]" }));
    }

    [Test]
    public void ReplaceRange_EmptyItems_ClearsCollectionAndRaisesReset()
    {
        var collection = new ObservableRangeCollection<int>([1, 2, 3]);
        var (collectionEvents, propertyNames) = Track(collection);

        collection.ReplaceRange([]);

        Assert.That(collection, Is.Empty);
        Assert.That(collectionEvents, Has.Count.EqualTo(1));
        Assert.That(collectionEvents[0].Action, Is.EqualTo(NotifyCollectionChangedAction.Reset));
        Assert.That(propertyNames, Is.EqualTo(new[] { "Count", "Item[]" }));
    }

    [Test]
    public void ReplaceRange_LazyEnumerable_EnumeratesAllItems()
    {
        var collection = new ObservableRangeCollection<int>([42]);

        collection.ReplaceRange(Enumerable.Range(1, 5).Where(i => i % 2 == 1));

        Assert.That(collection, Is.EqualTo(new[] { 1, 3, 5 }));
    }

    [Test]
    public void ReplaceRange_NullItems_ThrowsArgumentNullExceptionAndLeavesCollectionUnchanged()
    {
        var collection = new ObservableRangeCollection<int>([1, 2]);
        var (collectionEvents, propertyNames) = Track(collection);

        var ex = Assert.Throws<ArgumentNullException>(() => collection.ReplaceRange(null!));

        Assert.That(ex!.ParamName, Is.EqualTo("items"));
        Assert.That(collection, Is.EqualTo(new[] { 1, 2 }));
        Assert.That(collectionEvents, Is.Empty);
        Assert.That(propertyNames, Is.Empty);
    }

    [Test]
    public void ReplaceRange_CalledFromCollectionChangedWithMultipleHandlers_ThrowsInvalidOperationException()
    {
        var collection = new ObservableRangeCollection<int>();
        Exception? caught = null;
        collection.CollectionChanged += (_, _) =>
        {
            try
            {
                collection.ReplaceRange([99]);
            }
            catch (Exception e)
            {
                caught = e;
            }
        };
        collection.CollectionChanged += (_, _) => { };

        collection.Add(1);

        Assert.That(caught, Is.TypeOf<InvalidOperationException>());
        Assert.That(collection, Is.EqualTo(new[] { 1 }));
    }

    [Test]
    public void AddRange_NonEmptyItems_AppendsItemsAfterExistingInOrder()
    {
        var collection = new ObservableRangeCollection<string>(["a"]);

        collection.AddRange(["b", "c"]);

        Assert.That(collection, Is.EqualTo(new[] { "a", "b", "c" }));
    }

    [Test]
    public void AddRange_NonEmptyItems_RaisesSingleResetAndCountAndIndexerNotifications()
    {
        var collection = new ObservableRangeCollection<int>([1]);
        var (collectionEvents, propertyNames) = Track(collection);

        collection.AddRange([2, 3, 4]);

        Assert.That(collectionEvents, Has.Count.EqualTo(1));
        Assert.That(collectionEvents[0].Action, Is.EqualTo(NotifyCollectionChangedAction.Reset));
        Assert.That(propertyNames, Is.EqualTo(new[] { "Count", "Item[]" }));
    }

    [Test]
    public void AddRange_SingleItem_AppendsAndRaisesReset()
    {
        var collection = new ObservableRangeCollection<int>();
        var (collectionEvents, _) = Track(collection);

        collection.AddRange([5]);

        Assert.That(collection, Is.EqualTo(new[] { 5 }));
        Assert.That(collectionEvents, Has.Count.EqualTo(1));
        Assert.That(collectionEvents[0].Action, Is.EqualTo(NotifyCollectionChangedAction.Reset));
    }

    [Test]
    public void AddRange_EmptyItems_LeavesCollectionUnchangedAndRaisesNoNotifications()
    {
        var collection = new ObservableRangeCollection<int>([1, 2]);
        var (collectionEvents, propertyNames) = Track(collection);

        collection.AddRange([]);

        Assert.That(collection, Is.EqualTo(new[] { 1, 2 }));
        Assert.That(collectionEvents, Is.Empty);
        Assert.That(propertyNames, Is.Empty);
    }

    [Test]
    public void AddRange_DuplicateAndNullItems_AppendsAllAsGiven()
    {
        var collection = new ObservableRangeCollection<string?>(["a"]);

        collection.AddRange(["a", null, "a"]);

        Assert.That(collection, Is.EqualTo(new[] { "a", "a", null, "a" }));
    }

    [Test]
    public void AddRange_NullItems_ThrowsArgumentNullExceptionAndLeavesCollectionUnchanged()
    {
        var collection = new ObservableRangeCollection<int>([1]);
        var (collectionEvents, propertyNames) = Track(collection);

        var ex = Assert.Throws<ArgumentNullException>(() => collection.AddRange(null!));

        Assert.That(ex!.ParamName, Is.EqualTo("items"));
        Assert.That(collection, Is.EqualTo(new[] { 1 }));
        Assert.That(collectionEvents, Is.Empty);
        Assert.That(propertyNames, Is.Empty);
    }

    [Test]
    public void AddRange_CalledFromCollectionChangedWithMultipleHandlers_ThrowsInvalidOperationException()
    {
        var collection = new ObservableRangeCollection<int>();
        Exception? caught = null;
        collection.CollectionChanged += (_, _) =>
        {
            try
            {
                collection.AddRange([99]);
            }
            catch (Exception e)
            {
                caught = e;
            }
        };
        collection.CollectionChanged += (_, _) => { };

        collection.Add(1);

        Assert.That(caught, Is.TypeOf<InvalidOperationException>());
        Assert.That(collection, Is.EqualTo(new[] { 1 }));
    }
}
