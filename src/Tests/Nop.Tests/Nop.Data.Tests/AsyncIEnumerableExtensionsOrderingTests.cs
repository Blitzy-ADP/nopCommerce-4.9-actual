using FluentAssertions;
using NUnit.Framework;

namespace Nop.Tests.Nop.Data.Tests;

[TestFixture]
public class AsyncIEnumerableExtensionsOrderingTests
{
    private static IAsyncEnumerable<int> OrderByDescendingRecordingKeys(IEnumerable<int> source, List<int> keyCalls)
    {
        return source.OrderByDescendingAwait(item =>
        {
            keyCalls.Add(item);
            return ValueTask.FromResult(item);
        });
    }

    private static async Task<List<(TKey Key, List<TSource> Items)>> GroupAsync<TSource, TKey>(IEnumerable<TSource> source,
        Func<TSource, ValueTask<TKey>> keySelector, bool withElementSelector)
    {
        var groups = withElementSelector
            ? await source.GroupByAwait(keySelector, item => ValueTask.FromResult(item)).ToListAsync()
            : await source.GroupByAwait(keySelector).ToListAsync();

        var result = new List<(TKey Key, List<TSource> Items)>();
        foreach (var group in groups)
            result.Add((group.Key, await group.ToListAsync()));

        return result;
    }

    [Test]
    public async Task CanOrderByDescendingAwaitByKeyThatChangesOrder()
    {
        var source = new List<int> { 2, 3, 1 };

        var result = await source.OrderByDescendingAwait(item => ValueTask.FromResult(-item)).ToListAsync();

        result.Should().Equal(1, 2, 3);
    }

    [TestCase(0)]
    [TestCase(1)]
    public async Task OrderByDescendingAwaitShouldReturnSourceWithFewerThanTwoElements(int count)
    {
        var source = Enumerable.Range(7, count).ToList();

        var result = await source.OrderByDescendingAwait(item => ValueTask.FromResult(item)).ToListAsync();

        result.Should().Equal(source);
    }

    [Test]
    public async Task OrderByDescendingAwaitShouldKeepSourceOrderForEqualKeys()
    {
        var source = new List<(string Name, int Number)> { ("a", 1), ("b", 1), ("c", 2) };

        var result = await source.OrderByDescendingAwait(item => ValueTask.FromResult(item.Number)).ToListAsync();

        result.Select(item => item.Name).Should().Equal("c", "a", "b");
    }

    [Test]
    public async Task OrderByDescendingAwaitShouldKeepDuplicateValues()
    {
        var source = new List<int> { 3, 1, 3, 2, 1 };

        var result = await source.OrderByDescendingAwait(item => ValueTask.FromResult(item)).ToListAsync();

        result.Should().Equal(3, 3, 2, 1, 1);
    }

    [Test]
    public async Task OrderByDescendingAwaitShouldPlaceNullKeysLast()
    {
        var source = new List<(string Name, int? Number)> { ("a", 2), ("b", null), ("c", 3), ("d", null), ("e", 1) };

        var result = await source.OrderByDescendingAwait(item => ValueTask.FromResult(item.Number)).ToListAsync();

        result.Select(item => item.Name).Should().Equal("c", "a", "e", "b", "d");
    }

    [Test]
    public async Task CanOrderByDescendingAwaitByStringKey()
    {
        var source = new List<string> { "banana", "apple", "cherry", "app" };

        var result = await source.OrderByDescendingAwait(item => ValueTask.FromResult(item)).ToListAsync();

        result.Should().Equal("cherry", "banana", "apple", "app");
    }

    [Test]
    public async Task OrderByDescendingAwaitShouldGiveSameOrderForAsynchronouslyCompletingKeys()
    {
        var source = new List<(string Name, int Number)> { ("a", 1), ("b", 3), ("c", 1), ("d", 2) };

        var synchronous = await source.OrderByDescendingAwait(item => ValueTask.FromResult(item.Number)).ToListAsync();
        var asynchronous = await source.OrderByDescendingAwait(async item =>
        {
            await Task.Yield();
            return item.Number;
        }).ToListAsync();

        synchronous.Select(item => item.Name).Should().Equal("b", "d", "a", "c");
        asynchronous.Should().Equal(synchronous);
    }

    [Test]
    public async Task OrderByDescendingAwaitShouldCallKeySelectorOncePerElementOnEnumeration()
    {
        var keyCalls = new List<int>();
        var ordered = OrderByDescendingRecordingKeys(new List<int> { 5, 1, 4, 2, 3 }, keyCalls);

        keyCalls.Should().BeEmpty();

        var result = await ordered.ToListAsync();

        result.Should().Equal(5, 4, 3, 2, 1);
        keyCalls.Order().Should().Equal(1, 2, 3, 4, 5);
    }

    [Test]
    public async Task OrderByDescendingAwaitShouldYieldSameSequenceWhenEnumeratedTwice()
    {
        var ordered = new List<int> { 2, 3, 1 }.OrderByDescendingAwait(item => ValueTask.FromResult(item % 3));

        var first = await ordered.ToListAsync();
        var second = await ordered.ToListAsync();

        first.Should().Equal(2, 1, 3);
        second.Should().Equal(first);
    }

    [Test]
    public async Task OrderByDescendingAwaitShouldSurfaceKeySelectorExceptionOnEnumeration()
    {
        var ordered = new List<int> { 2, 3, 1 }.OrderByDescendingAwait(item =>
            item == 3 ? throw new InvalidOperationException("No key for 3") : ValueTask.FromResult(item));

        var act = async () => await ordered.ToListAsync();

        await act.Should().ThrowExactlyAsync<InvalidOperationException>().WithMessage("No key for 3");
    }

    [TestCase(0)]
    [TestCase(3)]
    public void OrderByDescendingAwaitShouldRejectNullKeySelectorAtCall(int count)
    {
        var source = Enumerable.Range(1, count).ToList();

        var act = () => source.OrderByDescendingAwait<int, int>(null);

        act.Should().ThrowExactly<ArgumentNullException>();
    }

    [Test]
    public async Task OrderByDescendingAwaitShouldHonourCancelledTokenPassedThroughWithCancellation()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();
        var keyCalls = new List<int>();
        var ordered = OrderByDescendingRecordingKeys(new List<int> { 2, 3, 1 }, keyCalls);

        var act = async () =>
        {
            await foreach (var _ in ordered.WithCancellation(cancellationTokenSource.Token))
            {
            }
        };

        await act.Should().ThrowAsync<OperationCanceledException>();
        keyCalls.Should().BeEmpty();
    }

    [Test]
    public async Task OrderByDescendingAwaitShouldHonourCancelledTokenPassedToGetAsyncEnumerator()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();
        var keyCalls = new List<int>();
        var ordered = OrderByDescendingRecordingKeys(new List<int> { 2, 3, 1 }, keyCalls);

        var act = async () =>
        {
            await using var enumerator = ordered.GetAsyncEnumerator(cancellationTokenSource.Token);
            await enumerator.MoveNextAsync();
        };

        await act.Should().ThrowAsync<OperationCanceledException>();
        keyCalls.Should().BeEmpty();
    }

    [Test]
    public async Task OrderByDescendingAwaitShouldHonourCancelledTokenPassedToToListAsync()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();
        var keyCalls = new List<int>();
        var ordered = OrderByDescendingRecordingKeys(new List<int> { 2, 3, 1 }, keyCalls);

        var act = async () => await ordered.ToListAsync(cancellationTokenSource.Token);

        await act.Should().ThrowAsync<OperationCanceledException>();
        keyCalls.Should().BeEmpty();
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task GroupByAwaitShouldYieldNoGroupsForEmptySource(bool withElementSelector)
    {
        var groups = await GroupAsync(new List<string>(), item => ValueTask.FromResult(item.Length), withElementSelector);

        groups.Should().BeEmpty();
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task GroupByAwaitShouldYieldOneGroupForEqualKeys(bool withElementSelector)
    {
        var source = new List<string> { "bb", "a", "ccc" };

        var groups = await GroupAsync(source, _ => ValueTask.FromResult("same"), withElementSelector);

        groups.Select(group => group.Key).Should().Equal("same");
        groups[0].Items.Should().Equal("bb", "a", "ccc");
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task GroupByAwaitShouldKeepNullKeyAsItsOwnGroup(bool withElementSelector)
    {
        var source = new List<(string Name, string Category)> { ("a", "x"), ("b", null), ("c", "x"), ("d", null) };

        var groups = await GroupAsync(source, item => ValueTask.FromResult(item.Category), withElementSelector);

        groups.Select(group => group.Key).Should().Equal("x", null);
        groups[0].Items.Select(item => item.Name).Should().Equal("a", "c");
        groups[1].Items.Select(item => item.Name).Should().Equal("b", "d");
    }

    [TestCase(false, false)]
    [TestCase(false, true)]
    [TestCase(true, false)]
    [TestCase(true, true)]
    public async Task GroupByAwaitShouldOrderGroupsByFirstOccurrenceAndElementsBySourceOrder(bool withElementSelector, bool completeAsynchronously)
    {
        var source = new List<string> { "bb", "a", "cc", "ddd", "e" };

        var groups = await GroupAsync(source, async item =>
        {
            if (completeAsynchronously)
                await Task.Yield();

            return item.Length;
        }, withElementSelector);

        groups.Select(group => group.Key).Should().Equal(2, 1, 3);
        groups[0].Items.Should().Equal("bb", "cc");
        groups[1].Items.Should().Equal("a", "e");
        groups[2].Items.Should().Equal("ddd");
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task GroupByAwaitShouldProjectElementsWithElementSelector(bool completeAsynchronously)
    {
        var source = new List<string> { "bb", "a", "cc" };

        var groups = await source.GroupByAwait(item => ValueTask.FromResult(item.Length), async item =>
        {
            if (completeAsynchronously)
                await Task.Yield();

            return item.ToUpperInvariant();
        }).ToListAsync();

        groups.Select(group => group.Key).Should().Equal(2, 1);
        (await groups[0].ToListAsync()).Should().Equal("BB", "CC");
        (await groups[1].ToListAsync()).Should().Equal("A");
    }

    [Test]
    public async Task ToDictionaryAwaitAsyncShouldReturnEmptyDictionaryForEmptySource()
    {
        var result = await new List<string>().ToDictionaryAwaitAsync(item => ValueTask.FromResult(item), item => ValueTask.FromResult(item.Length));

        result.Should().BeEmpty();
    }

    [Test]
    public async Task ToDictionaryAwaitAsyncShouldRejectDuplicateKey()
    {
        var source = new List<string> { "bb", "a", "cc" };

        var act = async () => await source.ToDictionaryAwaitAsync(item => ValueTask.FromResult(item.Length), item => ValueTask.FromResult(item));

        await act.Should().ThrowExactlyAsync<ArgumentException>();
    }

    [Test]
    public async Task ToDictionaryAwaitAsyncShouldRejectNullKey()
    {
        var source = new List<(string Code, int Value)> { ("a", 1), (null, 2) };

        var act = async () => await source.ToDictionaryAwaitAsync(item => ValueTask.FromResult(item.Code), item => ValueTask.FromResult(item.Value));

        await act.Should().ThrowExactlyAsync<ArgumentNullException>();
    }

    [Test]
    public async Task ToDictionaryAwaitAsyncShouldSupportAsynchronouslyCompletingSelectors()
    {
        var source = new List<(string Code, int Value)> { ("a", 1), ("b", 2), ("c", 3) };

        var result = await source.ToDictionaryAwaitAsync(async item =>
        {
            await Task.Yield();
            return item.Code;
        }, async item =>
        {
            await Task.Yield();
            return item.Value * 10;
        });

        result.Should().Equal(new Dictionary<string, int> { ["a"] = 10, ["b"] = 20, ["c"] = 30 });
    }
}