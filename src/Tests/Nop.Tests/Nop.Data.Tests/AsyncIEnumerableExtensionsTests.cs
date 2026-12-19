using FluentAssertions;
using NUnit.Framework;

namespace Nop.Tests.Nop.Data.Tests;

[TestFixture]
public class AsyncIEnumerableExtensionsTests
{
    private const string CALLBACK_FAILURE = "Callback failure";

    private static async ValueTask<T> CompleteAsync<T>(T value, bool yieldFirst)
    {
        if (yieldFirst)
            await Task.Yield();

        return value;
    }

    private static async ValueTask<T> FailAsync<T>(bool yieldFirst)
    {
        if (yieldFirst)
            await Task.Yield();

        throw new FormatException(CALLBACK_FAILURE);
    }

    private static async Task<List<T>> CollectAsync<T>(IAsyncEnumerable<T> source, CancellationToken cancellationToken = default)
    {
        var result = new List<T>();

        await foreach (var item in source.WithCancellation(cancellationToken))
            result.Add(item);

        return result;
    }

    private static IEnumerable<int> Iterate(int[] values)
    {
        foreach (var value in values)
            yield return value;
    }

    private static IEnumerable<int> CreateSource(string shape, params int[] values)
    {
        return shape switch
        {
            "Array" => values,
            "List" => new List<int>(values),
            "ReadOnlyCollection" => Array.AsReadOnly(values),
            "Iterator" => Iterate(values),
            _ => throw new ArgumentOutOfRangeException(nameof(shape))
        };
    }

    [Test]
    public async Task SelectAwaitOnEmptySourceYieldsNothingWithoutCallingSelector()
    {
        var calls = 0;

        var result = await CollectAsync(Enumerable.Empty<int>().SelectAwait(x =>
        {
            calls++;
            return ValueTask.FromResult(x);
        }));

        result.Should().BeEmpty();
        calls.Should().Be(0);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task SelectAwaitProjectsSingleElement(bool yieldFirst)
    {
        var result = await CollectAsync(new List<int> { 7 }.SelectAwait(x => CompleteAsync(x * 10, yieldFirst)));

        result.Should().Equal(70);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task SelectAwaitKeepsSourceOrderIncludingDuplicates(bool yieldFirst)
    {
        var result = await CollectAsync(new List<int> { 3, 1, 2, 1 }.SelectAwait(x => CompleteAsync(x * 10, yieldFirst)));

        result.Should().Equal(30, 10, 20, 10);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void SelectAwaitPropagatesSelectorException(bool yieldFirst)
    {
        var exception = Assert.ThrowsAsync<FormatException>(() => CollectAsync(new List<int> { 1, 2 }.SelectAwait(_ => FailAsync<int>(yieldFirst))));

        exception.Message.Should().Be(CALLBACK_FAILURE);
    }

    [Test]
    public void SelectAwaitWithCancelledTokenThrowsWithoutCallingSelector()
    {
        var calls = 0;
        var source = new List<int> { 2, 3, 1 }.SelectAwait(x =>
        {
            calls++;
            return ValueTask.FromResult(x);
        });

        Assert.ThrowsAsync<OperationCanceledException>(() => CollectAsync(source, new CancellationToken(true)));
        calls.Should().Be(0);
    }

    [Test]
    public void SelectAwaitWithNullSelectorThrowsArgumentNullExceptionAtCall()
    {
        Assert.Throws<ArgumentNullException>(() => new List<int> { 1 }.SelectAwait<int, int>(null));
    }

    [Test]
    public void SelectAwaitWithNullSourceThrowsArgumentNullExceptionAtCall()
    {
        var exception = Assert.Throws<ArgumentNullException>(() => ((IEnumerable<int>)null).SelectAwait(x => ValueTask.FromResult(x)));

        exception.ParamName.Should().Be("source");
    }

    [Test]
    public void SelectAwaitThrowsInvalidOperationExceptionWhenSourceListChangesDuringEnumeration()
    {
        var source = new List<int> { 1, 2, 3 };

        Assert.ThrowsAsync<InvalidOperationException>(() => CollectAsync(source.SelectAwait(x =>
        {
            if (x == 1)
                source.Add(4);

            return ValueTask.FromResult(x);
        })));
    }

    [Test]
    public async Task FirstOrDefaultAwaitAsyncOnEmptySourceReturnsDefault()
    {
        var reference = await new List<string>().FirstOrDefaultAwaitAsync(_ => ValueTask.FromResult(true));
        var value = await Array.Empty<int>().FirstOrDefaultAwaitAsync(_ => ValueTask.FromResult(true));

        reference.Should().BeNull();
        value.Should().Be(0);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task FirstOrDefaultAwaitAsyncStopsAtFirstMatch(bool yieldFirst)
    {
        var calls = 0;

        var result = await new List<int> { 1, 3, 4, 6, 8 }.FirstOrDefaultAwaitAsync(x =>
        {
            calls++;
            return CompleteAsync(x % 2 == 0, yieldFirst);
        });

        result.Should().Be(4);
        calls.Should().Be(3);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task FirstOrDefaultAwaitAsyncReturnsDefaultWhenNothingMatches(bool yieldFirst)
    {
        var calls = 0;

        var result = await new List<string> { "a", "b", "c" }.FirstOrDefaultAwaitAsync(x =>
        {
            calls++;
            return CompleteAsync(x == "z", yieldFirst);
        });

        result.Should().BeNull();
        calls.Should().Be(3);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void FirstOrDefaultAwaitAsyncPropagatesPredicateException(bool yieldFirst)
    {
        var exception = Assert.ThrowsAsync<FormatException>(() => new List<int> { 1, 2 }.FirstOrDefaultAwaitAsync(_ => FailAsync<bool>(yieldFirst)));

        exception.Message.Should().Be(CALLBACK_FAILURE);
    }

    [Test]
    public void FirstOrDefaultAwaitAsyncWithNullPredicateThrowsArgumentNullException()
    {
        Assert.ThrowsAsync<ArgumentNullException>(() => new List<int> { 1 }.FirstOrDefaultAwaitAsync(null));
    }

    [Test]
    public async Task AllAwaitAsyncOnEmptySourceReturnsTrueWithoutCallingPredicate()
    {
        var calls = 0;

        var result = await new List<int>().AllAwaitAsync(_ =>
        {
            calls++;
            return ValueTask.FromResult(false);
        });

        result.Should().BeTrue();
        calls.Should().Be(0);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task AllAwaitAsyncStopsAtFirstFalse(bool yieldFirst)
    {
        var calls = 0;

        var result = await new List<int> { 2, 4, 5, 6, 7 }.AllAwaitAsync(x =>
        {
            calls++;
            return CompleteAsync(x % 2 == 0, yieldFirst);
        });

        result.Should().BeFalse();
        calls.Should().Be(3);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task AllAwaitAsyncReturnsTrueAfterTestingEveryElement(bool yieldFirst)
    {
        var calls = 0;

        var result = await new List<int> { 2, 4, 6 }.AllAwaitAsync(x =>
        {
            calls++;
            return CompleteAsync(x % 2 == 0, yieldFirst);
        });

        result.Should().BeTrue();
        calls.Should().Be(3);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void AllAwaitAsyncPropagatesPredicateException(bool yieldFirst)
    {
        var exception = Assert.ThrowsAsync<FormatException>(() => new List<int> { 1, 2 }.AllAwaitAsync(_ => FailAsync<bool>(yieldFirst)));

        exception.Message.Should().Be(CALLBACK_FAILURE);
    }

    [Test]
    public void AllAwaitAsyncWithNullPredicateThrowsArgumentNullException()
    {
        Assert.ThrowsAsync<ArgumentNullException>(() => new List<int> { 1 }.AllAwaitAsync(null));
    }

    [Test]
    public async Task SelectManyAwaitListOverloadOnEmptySourceYieldsNothing()
    {
        var calls = 0;

        var result = await CollectAsync(new List<int>().SelectManyAwait(x =>
        {
            calls++;
            return Task.FromResult<IList<int>>(new List<int> { x });
        }));

        result.Should().BeEmpty();
        calls.Should().Be(0);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task SelectManyAwaitListOverloadFlattensSingleElement(bool yieldFirst)
    {
        var result = await CollectAsync(new List<int> { 3 }.SelectManyAwait(x => CompleteAsync<IList<int>>(new List<int> { x, 0, x }, yieldFirst).AsTask()));

        result.Should().Equal(3, 0, 3);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task SelectManyAwaitListOverloadKeepsOuterThenInnerOrderAndSkipsEmptyInners(bool yieldFirst)
    {
        var inners = new Dictionary<int, IList<int>>
        {
            [1] = new List<int>(),
            [2] = new List<int> { 22, 21 },
            [3] = new List<int>(),
            [4] = new List<int> { 41 },
            [5] = new List<int>()
        };

        var result = await CollectAsync(new List<int> { 4, 1, 2, 5, 3 }.SelectManyAwait(x => CompleteAsync(inners[x], yieldFirst).AsTask()));

        result.Should().Equal(41, 22, 21);
    }

    [Test]
    public async Task SelectManyAwaitListOverloadWithOnlyEmptyInnersYieldsNothing()
    {
        var result = await CollectAsync(new List<int> { 1, 2, 3 }.SelectManyAwait(_ => Task.FromResult<IList<int>>(new List<int>())));

        result.Should().BeEmpty();
    }

    [TestCase(false)]
    [TestCase(true)]
    public void SelectManyAwaitListOverloadPropagatesSelectorException(bool yieldFirst)
    {
        var exception = Assert.ThrowsAsync<FormatException>(() => CollectAsync(new List<int> { 1, 2 }.SelectManyAwait(_ => FailAsync<IList<int>>(yieldFirst).AsTask())));

        exception.Message.Should().Be(CALLBACK_FAILURE);
    }

    [Test]
    public async Task SelectManyAwaitEnumerableOverloadOnEmptySourceYieldsNothing()
    {
        var calls = 0;

        var result = await CollectAsync(new List<int>().SelectManyAwait(x =>
        {
            calls++;
            return Task.FromResult<IEnumerable<int>>(new[] { x });
        }));

        result.Should().BeEmpty();
        calls.Should().Be(0);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task SelectManyAwaitEnumerableOverloadFlattensSingleElement(bool yieldFirst)
    {
        var result = await CollectAsync(new List<int> { 3 }.SelectManyAwait(x => CompleteAsync(Iterate(new[] { x, 0, x }), yieldFirst).AsTask()));

        result.Should().Equal(3, 0, 3);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task SelectManyAwaitEnumerableOverloadKeepsOuterThenInnerOrderAndSkipsEmptyInners(bool yieldFirst)
    {
        var inners = new Dictionary<int, IEnumerable<int>>
        {
            [1] = Enumerable.Empty<int>(),
            [2] = new[] { 22, 21 },
            [3] = Array.Empty<int>(),
            [4] = Iterate(new[] { 41 }),
            [5] = new List<int>()
        };

        var result = await CollectAsync(new List<int> { 4, 1, 2, 5, 3 }.SelectManyAwait(x => CompleteAsync(inners[x], yieldFirst).AsTask()));

        result.Should().Equal(41, 22, 21);
    }

    [Test]
    public async Task SelectManyAwaitEnumerableOverloadWithOnlyEmptyInnersYieldsNothing()
    {
        var result = await CollectAsync(new List<int> { 1, 2, 3 }.SelectManyAwait(_ => Task.FromResult(Enumerable.Empty<int>())));

        result.Should().BeEmpty();
    }

    [TestCase(false)]
    [TestCase(true)]
    public void SelectManyAwaitEnumerableOverloadPropagatesSelectorException(bool yieldFirst)
    {
        var exception = Assert.ThrowsAsync<FormatException>(() => CollectAsync(new List<int> { 1, 2 }.SelectManyAwait(_ => FailAsync<IEnumerable<int>>(yieldFirst).AsTask())));

        exception.Message.Should().Be(CALLBACK_FAILURE);
    }

    [Test]
    public async Task WhereAwaitOnEmptySourceYieldsNothingWithoutCallingPredicate()
    {
        var calls = 0;

        var result = await CollectAsync(Array.Empty<int>().WhereAwait(_ =>
        {
            calls++;
            return ValueTask.FromResult(true);
        }));

        result.Should().BeEmpty();
        calls.Should().Be(0);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task WhereAwaitKeepsSingleMatchingElement(bool yieldFirst)
    {
        var result = await CollectAsync(new List<int> { 4 }.WhereAwait(x => CompleteAsync(x % 2 == 0, yieldFirst)));

        result.Should().Equal(4);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task WhereAwaitKeepsSourceOrderOfMatchesIncludingDuplicates(bool yieldFirst)
    {
        var result = await CollectAsync(new List<int> { 5, 2, 8, 1, 2, 6 }.WhereAwait(x => CompleteAsync(x % 2 == 0, yieldFirst)));

        result.Should().Equal(2, 8, 2, 6);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void WhereAwaitPropagatesPredicateException(bool yieldFirst)
    {
        var exception = Assert.ThrowsAsync<FormatException>(() => CollectAsync(new List<int> { 1, 2 }.WhereAwait(_ => FailAsync<bool>(yieldFirst))));

        exception.Message.Should().Be(CALLBACK_FAILURE);
    }

    [Test]
    public void WhereAwaitWithCancelledTokenThrowsWithoutCallingPredicate()
    {
        var calls = 0;
        var source = new List<int> { 2, 3, 1 }.WhereAwait(_ =>
        {
            calls++;
            return ValueTask.FromResult(true);
        });

        Assert.ThrowsAsync<OperationCanceledException>(() => CollectAsync(source, new CancellationToken(true)));
        calls.Should().Be(0);
    }

    [Test]
    public void WhereAwaitWithNullPredicateThrowsArgumentNullExceptionAtCall()
    {
        Assert.Throws<ArgumentNullException>(() => new List<int> { 1 }.WhereAwait(null));
    }

    [Test]
    public async Task AnyAwaitAsyncOnEmptySourceReturnsFalseWithoutCallingPredicate()
    {
        var calls = 0;

        var result = await new List<int>().AnyAwaitAsync(_ =>
        {
            calls++;
            return ValueTask.FromResult(true);
        });

        result.Should().BeFalse();
        calls.Should().Be(0);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task AnyAwaitAsyncStopsAtFirstTrue(bool yieldFirst)
    {
        var calls = 0;

        var result = await new List<int> { 1, 3, 4, 5, 6 }.AnyAwaitAsync(x =>
        {
            calls++;
            return CompleteAsync(x % 2 == 0, yieldFirst);
        });

        result.Should().BeTrue();
        calls.Should().Be(3);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task AnyAwaitAsyncReturnsFalseAfterTestingEveryElement(bool yieldFirst)
    {
        var calls = 0;

        var result = await new List<int> { 1, 3, 5 }.AnyAwaitAsync(x =>
        {
            calls++;
            return CompleteAsync(x % 2 == 0, yieldFirst);
        });

        result.Should().BeFalse();
        calls.Should().Be(3);
    }

    [TestCase(false)]
    [TestCase(true)]
    public void AnyAwaitAsyncPropagatesPredicateException(bool yieldFirst)
    {
        var exception = Assert.ThrowsAsync<FormatException>(() => new List<int> { 1, 2 }.AnyAwaitAsync(_ => FailAsync<bool>(yieldFirst)));

        exception.Message.Should().Be(CALLBACK_FAILURE);
    }

    [Test]
    public void AnyAwaitAsyncWithNullPredicateThrowsArgumentNullException()
    {
        Assert.ThrowsAsync<ArgumentNullException>(() => new List<int> { 1 }.AnyAwaitAsync(null));
    }

    [Test]
    public async Task SingleOrDefaultAwaitAsyncOnEmptySourceReturnsDefault()
    {
        var reference = await new List<string>().SingleOrDefaultAwaitAsync(_ => ValueTask.FromResult(true));
        var value = await Array.Empty<int>().SingleOrDefaultAwaitAsync(_ => ValueTask.FromResult(true));

        reference.Should().BeNull();
        value.Should().Be(0);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task SingleOrDefaultAwaitAsyncReturnsTheOnlyMatch(bool yieldFirst)
    {
        var result = await new List<int> { 1, 4, 3, 5 }.SingleOrDefaultAwaitAsync(x => CompleteAsync(x % 2 == 0, yieldFirst));

        result.Should().Be(4);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task SingleOrDefaultAwaitAsyncReturnsDefaultWhenNothingMatches(bool yieldFirst)
    {
        var result = await new List<string> { "a", "b" }.SingleOrDefaultAwaitAsync(x => CompleteAsync(x == "z", yieldFirst));

        result.Should().BeNull();
    }

    [TestCase(false)]
    [TestCase(true)]
    public void SingleOrDefaultAwaitAsyncThrowsInvalidOperationExceptionForTwoMatches(bool yieldFirst)
    {
        Assert.ThrowsAsync<InvalidOperationException>(() => new List<int> { 1, 2, 3, 4 }.SingleOrDefaultAwaitAsync(x => CompleteAsync(x % 2 == 0, yieldFirst)));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void SingleOrDefaultAwaitAsyncPropagatesPredicateException(bool yieldFirst)
    {
        var exception = Assert.ThrowsAsync<FormatException>(() => new List<int> { 1, 2 }.SingleOrDefaultAwaitAsync(_ => FailAsync<bool>(yieldFirst)));

        exception.Message.Should().Be(CALLBACK_FAILURE);
    }

    [Test]
    public void SingleOrDefaultAwaitAsyncWithNullPredicateThrowsArgumentNullException()
    {
        Assert.ThrowsAsync<ArgumentNullException>(() => new List<int> { 1 }.SingleOrDefaultAwaitAsync(null));
    }

    [TestCase("Array")]
    [TestCase("List")]
    [TestCase("ReadOnlyCollection")]
    [TestCase("Iterator")]
    public async Task ToListAsyncOnEmptySourceReturnsEmptyList(string shape)
    {
        var result = await CreateSource(shape).ToListAsync();

        result.Should().NotBeNull().And.BeEmpty();
    }

    [Test]
    public async Task ToListAsyncReturnsSingleElement()
    {
        var result = await new List<string> { "only" }.ToListAsync();

        result.Should().Equal("only");
    }

    [Test]
    public async Task ToListAsyncKeepsSourceOrderIncludingDuplicatesAndNulls()
    {
        var result = await new List<string> { "b", null, "a", "b" }.ToListAsync();

        result.Should().Equal("b", null, "a", "b");
    }

    [TestCase("Array")]
    [TestCase("List")]
    [TestCase("ReadOnlyCollection")]
    [TestCase("Iterator")]
    public async Task ToListAsyncKeepsSourceOrderForSourceShape(string shape)
    {
        var result = await CreateSource(shape, 3, 1, 2, 3).ToListAsync();

        result.Should().Equal(3, 1, 2, 3);
    }

    [Test]
    public async Task ToListAsyncReturnsListIndependentOfSource()
    {
        var source = new List<int> { 1, 2, 3 };

        var result = await source.ToListAsync();
        source.Add(4);

        result.Should().NotBeSameAs(source);
        result.Should().Equal(1, 2, 3);
    }

    [Test]
    public void ToListAsyncWithNullSourceThrowsArgumentNullException()
    {
        var exception = Assert.ThrowsAsync<ArgumentNullException>(() => ((IEnumerable<int>)null).ToListAsync());

        exception.ParamName.Should().Be("source");
    }

    [Test]
    public async Task AggregateAwaitAsyncOnEmptySourceReturnsSeedWithoutCallingAccumulator()
    {
        var calls = 0;

        var result = await new List<string>().AggregateAwaitAsync("seed", (accumulate, item) =>
        {
            calls++;
            return ValueTask.FromResult(accumulate + item);
        });

        result.Should().Be("seed");
        calls.Should().Be(0);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task AggregateAwaitAsyncAccumulatesFromLeftToRight(bool yieldFirst)
    {
        var result = await new List<string> { "a", "b", "c" }.AggregateAwaitAsync(">", (accumulate, item) => CompleteAsync(accumulate + item, yieldFirst));

        result.Should().Be(">abc");
    }

    [TestCase(false)]
    [TestCase(true)]
    public void AggregateAwaitAsyncPropagatesAccumulatorException(bool yieldFirst)
    {
        var exception = Assert.ThrowsAsync<FormatException>(() => new List<string> { "a", "b" }.AggregateAwaitAsync(string.Empty, (_, _) => FailAsync<string>(yieldFirst)).AsTask());

        exception.Message.Should().Be(CALLBACK_FAILURE);
    }

    [Test]
    public void AggregateAwaitAsyncWithNullAccumulatorThrowsArgumentNullException()
    {
        Assert.ThrowsAsync<ArgumentNullException>(() => new List<string> { "a" }.AggregateAwaitAsync(string.Empty, null).AsTask());
    }

    [Test]
    public async Task SumAwaitAsyncOnEmptySourceReturnsZeroWithoutCallingSelector()
    {
        var calls = 0;

        var result = await new List<decimal>().SumAwaitAsync(x =>
        {
            calls++;
            return ValueTask.FromResult(x);
        });

        result.Should().Be(0m);
        calls.Should().Be(0);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task SumAwaitAsyncAddsNegativeAndFractionalValuesExactly(bool yieldFirst)
    {
        var result = await new List<decimal> { -1.25m, 0.1m, 0.2m, -0.05m, 3m }.SumAwaitAsync(x => CompleteAsync(x, yieldFirst));

        result.Should().Be(2m);
    }

    [Test]
    public async Task SumAwaitAsyncReachesDecimalMaxValueWithoutOverflow()
    {
        var result = await new List<decimal> { decimal.MaxValue, -1m, 1m }.SumAwaitAsync(ValueTask.FromResult);

        result.Should().Be(decimal.MaxValue);
    }

    [TestCase(1)]
    [TestCase(-1)]
    public void SumAwaitAsyncThrowsOverflowExceptionPastDecimalRange(int sign)
    {
        Assert.ThrowsAsync<OverflowException>(() => new List<decimal> { decimal.MaxValue * sign, sign }.SumAwaitAsync(ValueTask.FromResult).AsTask());
    }

    [TestCase(false)]
    [TestCase(true)]
    public void SumAwaitAsyncPropagatesSelectorException(bool yieldFirst)
    {
        var exception = Assert.ThrowsAsync<FormatException>(() => new List<decimal> { 1m, 2m }.SumAwaitAsync(_ => FailAsync<decimal>(yieldFirst)).AsTask());

        exception.Message.Should().Be(CALLBACK_FAILURE);
    }

    [Test]
    public void SumAwaitAsyncWithNullSelectorThrowsArgumentNullException()
    {
        Assert.ThrowsAsync<ArgumentNullException>(() => new List<decimal> { 1m }.SumAwaitAsync(null).AsTask());
    }

    private static async Task ConsumeAsync<T>(IAsyncEnumerable<T> source, string entryPoint, CancellationToken cancellationToken)
    {
        switch (entryPoint)
        {
            case "GetAsyncEnumerator":
                {
                    await using var enumerator = source.GetAsyncEnumerator(cancellationToken);

                    while (await enumerator.MoveNextAsync())
                        _ = enumerator.Current;

                    break;
                }
            case "ToListAsync":
                await source.ToListAsync(cancellationToken);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(entryPoint));
        }
    }

    [TestCase("GetAsyncEnumerator")]
    [TestCase("ToListAsync")]
    public void SelectAwaitWithCancelledTokenPassedToEntryPointThrowsWithoutCallingSelector(string entryPoint)
    {
        var calls = 0;
        var source = new List<int> { 2, 3, 1 }.SelectAwait(x =>
        {
            calls++;
            return ValueTask.FromResult(x);
        });

        Assert.ThrowsAsync<OperationCanceledException>(() => ConsumeAsync(source, entryPoint, new CancellationToken(true)));
        calls.Should().Be(0);
    }

    [TestCase("GetAsyncEnumerator")]
    [TestCase("ToListAsync")]
    public void WhereAwaitWithCancelledTokenPassedToEntryPointThrowsWithoutCallingPredicate(string entryPoint)
    {
        var calls = 0;
        var source = new List<int> { 2, 3, 1 }.WhereAwait(_ =>
        {
            calls++;
            return ValueTask.FromResult(true);
        });

        Assert.ThrowsAsync<OperationCanceledException>(() => ConsumeAsync(source, entryPoint, new CancellationToken(true)));
        calls.Should().Be(0);
    }
}