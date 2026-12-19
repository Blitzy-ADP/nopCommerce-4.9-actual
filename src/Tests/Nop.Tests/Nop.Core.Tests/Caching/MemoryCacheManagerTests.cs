using System.Globalization;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Nop.Core.Caching;
using Nop.Core.Configuration;
using Nop.Core.Domain.Catalog;
using Nop.Core.Infrastructure;
using NUnit.Framework;

namespace Nop.Tests.Nop.Core.Tests.Caching;

[TestFixture]
public class MemoryCacheManagerTests : BaseNopTest
{
    private MemoryCacheManager _staticCacheManager;

    [OneTimeSetUp]
    public void Setup()
    {
        _staticCacheManager = GetService<IStaticCacheManager>() as MemoryCacheManager;
    }

    [TearDown]
    public async Task TaskTearDown()
    {
        await _staticCacheManager.ClearAsync();
    }

    [Test]
    public async Task CanSetAndGetObjectFromCache()
    {
        await _staticCacheManager.SetAsync(new CacheKey("some_key_1"), 3);
        var rez = await _staticCacheManager.GetAsync(new CacheKey("some_key_1"), () => 0);
        rez.Should().Be(3);
    }

    [Test]
    public async Task DoesNotIgnoreKeyCase()
    {
        await _staticCacheManager.SetAsync(new CacheKey("Some_Key_1"), 3);
        var rez = await _staticCacheManager.GetAsync(new CacheKey("some_key_1"), () => 0);
        rez.Should().Be(0);
    }

    [Test]
    public async Task CanValidateWhetherObjectIsCached()
    {
        await _staticCacheManager.SetAsync(new CacheKey("some_key_1"), 3);
        await _staticCacheManager.SetAsync(new CacheKey("some_key_2"), 4);

        var rez = await _staticCacheManager.GetAsync(new CacheKey("some_key_1"), () => 2);
        rez.Should().Be(3);
        rez = await _staticCacheManager.GetAsync(new CacheKey("some_key_2"), () => 2);
        rez.Should().Be(4);
    }

    [Test]
    public async Task CanClearCache()
    {
        await _staticCacheManager.SetAsync(new CacheKey("some_key_1"), 3);

        await _staticCacheManager.ClearAsync();

        var rez = await _staticCacheManager.GetAsync<object>(new CacheKey("some_key_1"));
        rez.Should().BeNull();
    }

    [Test]
    public async Task GetReturnsValueIfSet()
    {
        var key = new CacheKey("some_key_1");
        await _staticCacheManager.SetAsync(key, 3);
        var res = await _staticCacheManager.GetAsync<int>(key);
        res.Should().Be(3);
    }

    [Test]
    public async Task GetReturnsDefaultIfNotSet()
    {
        var key = new CacheKey("some_key_1");
        var res = await _staticCacheManager.GetAsync(key, 1);
        res.Should().Be(1);
        res = await _staticCacheManager.GetAsync<int>(key);
        res.Should().Be(0);
    }

    [Test]
    public async Task CanRemoveByPrefix()
    {
        await _staticCacheManager.SetAsync(new CacheKey("some_key_1"), 1);
        await _staticCacheManager.SetAsync(new CacheKey("some_key_2"), 2);
        await _staticCacheManager.SetAsync(new CacheKey("some_other_key"), 3);

        await _staticCacheManager.RemoveByPrefixAsync("some_key");

        var result = await _staticCacheManager.GetAsync(new CacheKey("some_key_1"), 0);
        result.Should().Be(0);
        result = await _staticCacheManager.GetAsync(new CacheKey("some_key_2"), 0);
        result.Should().Be(0);
        result = await _staticCacheManager.GetAsync(new CacheKey("some_other_key"), 0);
        result.Should().Be(3);
    }

    [Test]
    public async Task ExecutesSetInOrder()
    {
        await Task.WhenAll(Enumerable.Range(1, 5).Select(i => _staticCacheManager.SetAsync(new CacheKey("some_key_1"), i)));
        var value = await _staticCacheManager.GetAsync(new CacheKey("some_key_1"), 0);
        value.Should().Be(5);
    }

    [Test]
    public async Task GetsLazily()
    {
        var xs = new int[5];
        await Task.WhenAll(xs.Select((_, i) => _staticCacheManager.GetAsync(
            new CacheKey("some_key_1"),
            async () =>
            {
                xs[i] = 1;
                await Task.Delay(10);
                return i;
            })));
        var value = await _staticCacheManager.GetAsync(new CacheKey("some_key_1"), () => Task.FromResult(-1));
        value.Should().Be(0);
        xs.Sum().Should().Be(1);
    }

    [Test]
    public async Task SholThrowsExceptionButNotCacheIt()
    {
        var cacheKey = new CacheKey("some_key_1");

        Assert.ThrowsAsync<ApplicationException>(() => _staticCacheManager.GetAsync(
            cacheKey,
            Task<object> () => throw new ApplicationException()));

        //should not cache exception
        var rez = await _staticCacheManager.GetAsync(cacheKey, Task<object> () => Task.FromResult((object)1));
        rez.Should().Be(1);

        await _staticCacheManager.RemoveAsync(cacheKey);

        Assert.ThrowsAsync<ApplicationException>(() => _staticCacheManager.GetAsync(
            cacheKey,
            Task<object> () => throw new ApplicationException()));

        //should not cache exception
        rez = await _staticCacheManager.GetAsync(cacheKey, (object)1);
        rez.Should().Be(1);

        await _staticCacheManager.RemoveAsync(cacheKey);

        Assert.ThrowsAsync<ApplicationException>(() => _staticCacheManager.GetAsync<object>(
            cacheKey,
            () => throw new ApplicationException()));

        //should not cache exception
        rez = await _staticCacheManager.GetAsync(cacheKey, () => (object)1);
        rez.Should().Be(1);

        await _staticCacheManager.RemoveAsync(cacheKey);

        Assert.ThrowsAsync<ApplicationException>(() => _staticCacheManager.GetAsync<object>(
            cacheKey,
            () => throw new ApplicationException()));

        //should not cache exception
        rez = await _staticCacheManager.GetAsync(cacheKey);
        rez.Should().BeNull();
    }

    [Test]
    public async Task CanGetAsObject()
    {
        var key = new CacheKey("some_key_1");
        await _staticCacheManager.SetAsync(key, 1);
        var obj = await _staticCacheManager.GetAsync(key);
        obj.Should().Be(1);
        obj = await _staticCacheManager.GetAsync(new CacheKey("some_key_2"));
        obj.Should().BeNull();
    }

    [Test]
    public async Task CanGetNullButNotCacheIt()
    {
        var key = new CacheKey("some_key_1");

        var obj = await _staticCacheManager.GetAsync<object>(
            key, () => null);

        obj.Should().BeNull();

        obj = await _staticCacheManager.GetAsync(
            key, Task<object> () => Task.FromResult((object)null));

        obj.Should().BeNull();

        obj = await _staticCacheManager.GetAsync<object>(key, () => 1);
        obj.Should().Be(1);

        obj = await _staticCacheManager.GetAsync<object>(key, () => null);
        obj.Should().Be(1);

        obj = await _staticCacheManager.GetAsync(
            key, Task<object> () => Task.FromResult((object)null));

        obj.Should().Be(1);

        await _staticCacheManager.RemoveAsync(key);

        await _staticCacheManager.SetAsync<object>(key, null);

        obj = await _staticCacheManager.GetAsync<int>(key);
        obj.Should().Be(0);
    }

    private static IEnumerable<TestCaseData> KeyParameterCases()
    {
        yield return new TestCaseData(null, "Nop.test.null").SetArgDisplayNames("null");
        yield return new TestCaseData(1234567, "Nop.test.1234567").SetArgDisplayNames("int");
        yield return new TestCaseData("a.b:c*d e{1}ключ", "Nop.test.a.b:c*d e{1}ключ").SetArgDisplayNames("string with separators");
        yield return new TestCaseData(new Product { Id = 7 }, "Nop.test.7").SetArgDisplayNames("BaseEntity");
        yield return new TestCaseData(new List<int> { 3, 1, 2 }, "Nop.test.21CAC73AAE7AEE033CBC7BA9E4BA1DDE03190AB8").SetArgDisplayNames("IEnumerable<int>");
        yield return new TestCaseData(new List<int> { 2, 1, 1 }, "Nop.test.1E5E76A86F8E0AAC790E92B1851E4AAC40CD73B0").SetArgDisplayNames("IEnumerable<int> with duplicates");
        yield return new TestCaseData(new List<int>(), "Nop.test.").SetArgDisplayNames("empty IEnumerable<int>");
        yield return new TestCaseData(new[] { new Product { Id = 2 }, new Product { Id = 3 }, new Product { Id = 1 } }, "Nop.test.21CAC73AAE7AEE033CBC7BA9E4BA1DDE03190AB8").SetArgDisplayNames("IEnumerable<BaseEntity>");
        yield return new TestCaseData(1234.50m, "Nop.test.1234.50").SetArgDisplayNames("decimal");
        yield return new TestCaseData(new DateTime(2024, 3, 15, 13, 45, 30), "Nop.test.15.03.2024 13:45:30").SetArgDisplayNames("DateTime");
    }

    private async Task CacheNumberedValuesAsync(string[] keys)
    {
        for (var i = 0; i < keys.Length; i++)
            await _staticCacheManager.SetAsync(new CacheKey(keys[i]), i + 1);
    }

    private async Task<List<int>> GetCachedNumberedValuesAsync(string[] keys)
    {
        var values = new List<int>();
        foreach (var key in keys)
        {
            var value = await _staticCacheManager.GetAsync(new CacheKey(key), 0);
            if (value != 0)
                values.Add(value);
        }

        return values;
    }

    [TestCase(0)]
    [TestCase(-1)]
    public async Task GetAsyncRunsAcquireOnEveryCallWhenCacheTimeIsNotPositive(int cacheTime)
    {
        var key = new CacheKey("some_key_1") { CacheTime = cacheTime };
        var calls = 0;

        var first = await _staticCacheManager.GetAsync(key, () => ++calls);
        var second = await _staticCacheManager.GetAsync(key, () => Task.FromResult(++calls));
        await _staticCacheManager.SetAsync(key, 10);
        var stored = await _staticCacheManager.GetAsync(key, -1);
        var storedObject = await _staticCacheManager.GetAsync(key);

        first.Should().Be(1);
        second.Should().Be(2);
        stored.Should().Be(-1);
        storedObject.Should().BeNull();
        calls.Should().Be(2);
    }

    [Test]
    public async Task GetAsyncWithNullKeyRunsAcquireWithoutCaching()
    {
        var calls = 0;

        await _staticCacheManager.SetAsync<int>(null, 10);
        var first = await _staticCacheManager.GetAsync<int>(null, () => ++calls);
        var second = await _staticCacheManager.GetAsync<int>(null, () => Task.FromResult(++calls));

        first.Should().Be(1);
        second.Should().Be(2);
        calls.Should().Be(2);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task GetAsyncCachesDefaultValueTypeResult(bool asyncAcquire)
    {
        var key = new CacheKey("some_key_1");
        var calls = 0;

        var first = asyncAcquire
            ? await _staticCacheManager.GetAsync(key, () =>
            {
                calls++;
                return Task.FromResult(default(int));
            })
            : await _staticCacheManager.GetAsync(key, () =>
            {
                calls++;
                return default(int);
            });
        var second = await _staticCacheManager.GetAsync(key, () =>
        {
            calls++;
            return 5;
        });
        var stored = await _staticCacheManager.GetAsync(key, -1);
        var storedObject = await _staticCacheManager.GetAsync(key);

        first.Should().Be(0);
        second.Should().Be(0);
        stored.Should().Be(0);
        storedObject.Should().Be(0);
        calls.Should().Be(1);
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task GetAsyncDoesNotCacheNullNullableValueTypeResult(bool asyncAcquire)
    {
        var key = new CacheKey("some_key_1");
        var calls = 0;

        var first = asyncAcquire
            ? await _staticCacheManager.GetAsync(key, () =>
            {
                calls++;
                return Task.FromResult(default(int?));
            })
            : await _staticCacheManager.GetAsync(key, () =>
            {
                calls++;
                return default(int?);
            });
        var second = await _staticCacheManager.GetAsync(key, () =>
        {
            calls++;
            return (int?)5;
        });
        var stored = await _staticCacheManager.GetAsync<int?>(key, -1);

        first.Should().BeNull();
        second.Should().Be(5);
        stored.Should().Be(5);
        calls.Should().Be(2);
    }

    [Test]
    public async Task ClearAsyncThenGetAsyncRunsAcquireAgain()
    {
        using var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var keyManager = new CacheKeyManager(new ConcurrentTrie<byte>());
        using var cacheManager = new MemoryCacheManager(Singleton<AppSettings>.Instance, memoryCache, keyManager);
        var key = new CacheKey("some_key_1");
        var calls = 0;

        var first = await cacheManager.GetAsync(key, () => ++calls);
        var keysBeforeClear = keyManager.Keys.ToList();
        await cacheManager.ClearAsync();
        var keysAfterClear = keyManager.Keys.ToList();
        await cacheManager.ClearAsync();
        var second = await cacheManager.GetAsync(key, () => ++calls);
        var third = await cacheManager.GetAsync(key, () => ++calls);
        await cacheManager.RemoveByPrefixAsync("some_key");
        var fourth = await cacheManager.GetAsync(key, () => ++calls);

        first.Should().Be(1);
        keysBeforeClear.Should().Equal("some_key_1");
        keysAfterClear.Should().BeEmpty();
        second.Should().Be(2);
        third.Should().Be(2);
        fourth.Should().Be(3);
        calls.Should().Be(3);
    }

    [Test]
    public async Task RemoveAsyncOfMissingKeyIsHarmless()
    {
        await _staticCacheManager.SetAsync(new CacheKey("some_key_1"), 1);

        await FluentActions.Awaiting(async () =>
        {
            await _staticCacheManager.RemoveAsync(new CacheKey("missing_key"));
            await _staticCacheManager.RemoveAsync(new CacheKey("some_key"));
            await _staticCacheManager.RemoveAsync(new CacheKey("some_key_1_extra"));
            await _staticCacheManager.RemoveAsync(new CacheKey("missing_key"));
        }).Should().NotThrowAsync();

        var result = await _staticCacheManager.GetAsync(new CacheKey("some_key_1"), 0);
        result.Should().Be(1);

        await _staticCacheManager.RemoveByPrefixAsync("some_key");
        result = await _staticCacheManager.GetAsync(new CacheKey("some_key_1"), 0);
        result.Should().Be(0);
    }

    [TestCase("absent_prefix")]
    [TestCase("some_kez")]
    [TestCase("some_key_10")]
    [TestCase("Some_key")]
    public async Task RemoveByPrefixWithoutMatchKeepsEntries(string prefix)
    {
        await _staticCacheManager.SetAsync(new CacheKey("some_key_1"), 1);
        await _staticCacheManager.SetAsync(new CacheKey("some_key_2"), 2);

        await _staticCacheManager.RemoveByPrefixAsync(prefix);

        var result = await _staticCacheManager.GetAsync(new CacheKey("some_key_1"), 0);
        result.Should().Be(1);
        result = await _staticCacheManager.GetAsync(new CacheKey("some_key_2"), 0);
        result.Should().Be(2);
    }

    [Test]
    public async Task RemoveByPrefixEqualToFullKeyRemovesKeyAndItsExtensions()
    {
        await _staticCacheManager.SetAsync(new CacheKey("some_key_1"), 1);
        await _staticCacheManager.SetAsync(new CacheKey("some_key_10"), 10);
        await _staticCacheManager.SetAsync(new CacheKey("some_key_2"), 2);

        await _staticCacheManager.RemoveByPrefixAsync("some_key_1");

        var result = await _staticCacheManager.GetAsync(new CacheKey("some_key_1"), 0);
        result.Should().Be(0);
        result = await _staticCacheManager.GetAsync(new CacheKey("some_key_10"), 0);
        result.Should().Be(0);
        result = await _staticCacheManager.GetAsync(new CacheKey("some_key_2"), 0);
        result.Should().Be(2);

        await _staticCacheManager.SetAsync(new CacheKey("some_key_1"), 11);
        await _staticCacheManager.RemoveByPrefixAsync("some_key_1");

        result = await _staticCacheManager.GetAsync(new CacheKey("some_key_1"), 0);
        result.Should().Be(0);
    }

    [TestCase("Nop.pr.", new[] { 3, 6 })]
    [TestCase("Nop.pr.*", new[] { 1, 3, 4, 5, 6 })]
    [TestCase("Nop.pr ", new[] { 1, 2, 4, 5, 6 })]
    [TestCase("Nop.pr.id:", new[] { 2, 3, 4, 5, 6 })]
    [TestCase("Nop.pr.ключ", new[] { 1, 2, 3, 5, 6 })]
    [TestCase("Nop.pr.商品", new[] { 1, 2, 3, 4, 6 })]
    public async Task RemoveByPrefixMatchesSeparatorsAndUnicodeLiterally(string prefix, int[] expectedRemaining)
    {
        var keys = new[] { "Nop.pr.id:5", "Nop.pr.*", "Nop.pr name", "Nop.pr.ключ", "Nop.pr.商品 😀", "Nop.prx" };
        await CacheNumberedValuesAsync(keys);

        await _staticCacheManager.RemoveByPrefixAsync(prefix);

        var remaining = await GetCachedNumberedValuesAsync(keys);
        remaining.Should().Equal(expectedRemaining);
    }

    [Test]
    [SetCulture("de-DE")]
    public async Task RemoveByPrefixFormatsPrefixParametersUnderGermanCulture()
    {
        var keys = new[] { "Nop.pr.7.1.50.a", "Nop.pr.7.1.50.b", "Nop.pr.7.1,50.c", "Nop.pr.8.1.50.a", "Nop.pr.null.a" };
        await CacheNumberedValuesAsync(keys);

        await _staticCacheManager.RemoveByPrefixAsync("Nop.pr.{0}.{1}.", new Product { Id = 7 }, 1.50m);
        await _staticCacheManager.RemoveByPrefixAsync("Nop.pr.{0}.", (object)null);

        var remaining = await GetCachedNumberedValuesAsync(keys);
        remaining.Should().Equal(3, 4);
    }

    [Test]
    public async Task RemoveByPrefixWithNullPrefixThrowsArgumentNullException()
    {
        await _staticCacheManager.SetAsync(new CacheKey("some_key_1"), 1);

        await FluentActions.Awaiting(() => _staticCacheManager.RemoveByPrefixAsync(null))
            .Should().ThrowAsync<ArgumentNullException>();

        var result = await _staticCacheManager.GetAsync(new CacheKey("some_key_1"), 0);
        result.Should().Be(1);
    }

    [TestCaseSource(nameof(KeyParameterCases))]
    [SetCulture("de-DE")]
    public void PrepareKeyFormatsParameterUnderGermanCulture(object parameter, string expectedKey)
    {
        CultureInfo.CurrentCulture.DateTimeFormat.ShortDatePattern = "dd.MM.yyyy";
        CultureInfo.CurrentCulture.DateTimeFormat.LongTimePattern = "HH:mm:ss";
        CultureInfo.CurrentCulture.DateTimeFormat.TimeSeparator = ":";

        var key = _staticCacheManager.PrepareKey(new CacheKey("Nop.test.{0}"), parameter);
        var defaultKey = _staticCacheManager.PrepareKeyForDefaultCache(new CacheKey("Nop.test.{0}") { CacheTime = 0 }, parameter);

        key.Key.Should().Be(expectedKey);
        defaultKey.Key.Should().Be(expectedKey);
        defaultKey.CacheTime.Should().Be(60);
    }

    [Test]
    public void PrepareKeyWithoutParametersKeepsTemplate()
    {
        var key = _staticCacheManager.PrepareKey(new CacheKey("Nop.test.{0}"));
        var defaultKey = _staticCacheManager.PrepareKeyForDefaultCache(new CacheKey("Nop.test.{0}") { CacheTime = 0 });

        key.Key.Should().Be("Nop.test.{0}");
        defaultKey.Key.Should().Be("Nop.test.{0}");
        defaultKey.CacheTime.Should().Be(60);
    }

    [Test]
    public void PrepareKeyWithTooFewParametersThrowsFormatException()
    {
        FluentActions.Invoking(() => _staticCacheManager.PrepareKey(new CacheKey("Nop.test.{0}.{1}"), 1))
            .Should().Throw<FormatException>();
    }
}