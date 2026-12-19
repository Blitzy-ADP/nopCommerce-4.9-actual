using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nop.Core.Caching;
using Nop.Core.Configuration;
using Nop.Core.Infrastructure;
using Nop.Services.Caching;
using NUnit.Framework;

namespace Nop.Tests.Nop.Core.Tests.Caching;

[TestFixture]
public class DistributedCacheManagerTests : BaseNopTest
{
    private MemoryDistributedCacheManager _staticCacheManager;
    private IDistributedCache _distributedCache;
    private IServiceScopeFactory _serviceScopeFactory;

    [OneTimeSetUp]
    public void Setup()
    {
        _staticCacheManager = GetService<MemoryDistributedCacheManager>();
        _distributedCache = GetService<IDistributedCache>();
        _serviceScopeFactory = GetService<IServiceScopeFactory>();
    }

    [TearDown]
    public async Task TaskTearDown()
    {
        await _staticCacheManager.ClearAsync();
    }

    [Test]
    public async Task CanSetObjectInCacheAndWillTrackIfRemoved()
    {
        await _staticCacheManager.SetAsync(new CacheKey("some_key_1"), 1);
        (await _distributedCache.GetAsync("some_key_1")).Should().NotBeNullOrEmpty();
        await _staticCacheManager.RemoveByPrefixAsync("some_key_1");
        (await _distributedCache.GetAsync("some_key_1")).Should().BeNullOrEmpty();
    }

    [Test]
    public async Task DoesNotIgnoreKeyCase()
    {
        await _staticCacheManager.SetAsync(new CacheKey("Some_Key_1"), 3);
        var rez = await _staticCacheManager.GetAsync(new CacheKey("some_key_1"), () => 0);
        rez.Should().Be(0);
    }

    [Test]
    public async Task CanGetAsyncFromCacheAndWillTrackIfRemoved()
    {
        await _distributedCache.SetAsync("some_key_2", Encoding.UTF8.GetBytes("2"));
        await _staticCacheManager.GetAsync(new CacheKey("some_key_2"), () => 2);
        await _staticCacheManager.RemoveByPrefixAsync("some_key_2");
        (await _distributedCache.GetAsync("some_key_2")).Should().BeNullOrEmpty();
    }

    [Test]
    public async Task CanGetFromCacheAndWillTrackRemoved()
    {
        await _distributedCache.SetAsync("some_key_3", Encoding.UTF8.GetBytes("3"));
        _staticCacheManager.Get(new CacheKey("some_key_3"), () => 3);
        await _staticCacheManager.RemoveByPrefixAsync("some_key_3");
        (await _distributedCache.GetAsync("some_key_3")).Should().BeNullOrEmpty();
    }

    [Test]
    public async Task CanClearCache()
    {
        using (var scope = _serviceScopeFactory.CreateScope())
        {
            var manager = GetService<MemoryDistributedCacheManager>(scope);
            manager.Equals(_staticCacheManager).Should().BeFalse();
            await manager.SetAsync(new CacheKey("some_key_1"), 1);
            await manager.SetAsync(new CacheKey("some_key_2"), 2);
            await manager.SetAsync(new CacheKey("some_key_3"), 3);
        }

        using (var scope = _serviceScopeFactory.CreateScope())
        {
            var manager = GetService<MemoryDistributedCacheManager>(scope);
            manager.Equals(_staticCacheManager).Should().BeFalse();
            manager.Get<int?>(new CacheKey("some_key_1"), null).Should().Be(1);
            manager.Get<int?>(new CacheKey("some_key_2"), null).Should().Be(2);
            manager.Get<int?>(new CacheKey("some_key_3"), null).Should().Be(3);
            await manager.ClearAsync();
        }

        _staticCacheManager.Get<int?>(new CacheKey("some_key_1"), () => null).Should().BeNull();
        _staticCacheManager.Get<int?>(new CacheKey("some_key_2"), () => null).Should().BeNull();
        _staticCacheManager.Get<int?>(new CacheKey("some_key_3"), () => null).Should().BeNull();
    }

    [Test]
    public async Task CanRemoveByPrefix()
    {
        await _staticCacheManager.SetAsync(new CacheKey("some_key_1"), 1);
        await _staticCacheManager.SetAsync(new CacheKey("some_key_2"), 2);
        await _staticCacheManager.SetAsync(new CacheKey("some_other_key"), 3);

        await _staticCacheManager.RemoveByPrefixAsync("some_key");

        var result = await _staticCacheManager.GetAsync(new CacheKey("some_key_1"), () => 0);
        result.Should().Be(0);
        result = await _staticCacheManager.GetAsync(new CacheKey("some_key_2"), () => 0);
        result.Should().Be(0);
        result = await _staticCacheManager.GetAsync(new CacheKey("some_other_key"), () => 0);
        result.Should().Be(3);
    }

    [Test]
    public async Task CanGet()
    {
        await _distributedCache.SetAsync("some_key_1", Encoding.UTF8.GetBytes("1"));
        await _distributedCache.SetAsync("some_key_2", Encoding.UTF8.GetBytes("2"));
        await _distributedCache.SetAsync("some_key_3", Encoding.UTF8.GetBytes("3"));

        _staticCacheManager.Get<int?>(new CacheKey("some_key_1"), null).Should().Be(1);
        _staticCacheManager.Get<int?>(new CacheKey("some_key_2"), null).Should().Be(2);
        _staticCacheManager.Get<int?>(new CacheKey("some_key_3"), null).Should().Be(3);

        _staticCacheManager.Get<int?>(new CacheKey("some_key_4"), () => 4).Should().Be(4);

        var rez = await _staticCacheManager.GetAsync<int?>(new CacheKey("some_key_1"), () => 3);
        rez.Should().Be(1);
        rez = await _staticCacheManager.GetAsync(new CacheKey("some_key_1"),
            async () => int.Parse(Encoding.UTF8.GetString(await _distributedCache.GetAsync("some_key_3"))));
        rez.Should().Be(1);
    }

    [Test]
    public async Task CanRemove()
    {
        await _distributedCache.SetAsync("some_key_1", Encoding.UTF8.GetBytes("1"));
        await _distributedCache.SetAsync("some_key_2", Encoding.UTF8.GetBytes("2"));
        await _staticCacheManager.SetAsync(new CacheKey("some_key_3"), "3");

        _staticCacheManager.Get<string>(new CacheKey("some_key_1"), null).Should().Be("1");
        _staticCacheManager.Get<string>(new CacheKey("some_key_2"), null).Should().Be("2");
        _staticCacheManager.Get<string>(new CacheKey("some_key_3"), null).Should().Be("3");

        await _staticCacheManager.RemoveAsync(new CacheKey("some_key_1"));
        await _staticCacheManager.RemoveAsync(new CacheKey("some_key_2"));
        await _staticCacheManager.RemoveAsync(new CacheKey("some_key_3"));

        _distributedCache.Get("some_key_1").Should().BeNullOrEmpty();
        _distributedCache.Get("some_key_2").Should().BeNullOrEmpty();
        _distributedCache.Get("some_key_3").Should().BeNullOrEmpty();
    }

    [Test]
    public async Task SholdThrowsExceptionButNotCacheIt()
    {
        var cacheKey = new CacheKey("some_key_1");

        Assert.ThrowsAsync<ApplicationException>(() => _staticCacheManager.GetAsync(
            cacheKey,
            Task<object> () => throw new ApplicationException()));

        //should not cache exception
        var rez = await _staticCacheManager.GetAsync(cacheKey, Task<object> () => Task.FromResult((object)1));
        rez.Should().Be(1);
    }

    [Test]
    public async Task ExecutesSetInOrder()
    {
        await Task.WhenAll(Enumerable.Range(1, 5).Select(i => _staticCacheManager.SetAsync(new CacheKey("some_key_1"), i)));
        var value = await _staticCacheManager.GetAsync(new CacheKey("some_key_1"), () => Task.FromResult(0));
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
    public async Task ShouldKeepDecimalScaleThroughSerialization()
    {
        const string key = "edge_distributed_decimal";

        try
        {
            var value = await RoundTripThroughNewRequestAsync(key, 1.10m, 0m);

            value.Should().Be(1.10m);
            value.Scale.Should().Be(2);
        }
        finally
        {
            await RemoveKeysAsync(key);
        }
    }

    [TestCase(DateTimeKind.Utc)]
    [TestCase(DateTimeKind.Unspecified)]
    [TestCase(DateTimeKind.Local)]
    public async Task ShouldKeepDateTimeKindThroughSerialization(DateTimeKind kind)
    {
        const string key = "edge_distributed_datetime";
        var expected = new DateTime(2024, 2, 29, 23, 59, 59, kind).AddTicks(1234567);

        try
        {
            var value = await RoundTripThroughNewRequestAsync(key, expected, DateTime.MinValue);

            value.Ticks.Should().Be(expected.Ticks);
            value.Kind.Should().Be(kind);
        }
        finally
        {
            await RemoveKeysAsync(key);
        }
    }

    [TestCase(330)]
    [TestCase(-570)]
    [TestCase(840)]
    [TestCase(-840)]
    public async Task ShouldKeepDateTimeOffsetThroughSerialization(int offsetMinutes)
    {
        const string key = "edge_distributed_datetimeoffset";
        var expected = new DateTimeOffset(2024, 2, 29, 23, 59, 59, TimeSpan.FromMinutes(offsetMinutes)).AddTicks(1234567);

        try
        {
            var value = await RoundTripThroughNewRequestAsync(key, expected, DateTimeOffset.MinValue);

            value.Should().BeExactly(expected);
            value.Offset.Should().Be(TimeSpan.FromMinutes(offsetMinutes));
        }
        finally
        {
            await RemoveKeysAsync(key);
        }
    }

    [TestCase("Ünïcödé àçcéñts")]
    [TestCase("日本語のテキスト")]
    [TestCase("😀👍🏽 emoji")]
    [TestCase("עברית العربية")]
    [TestCase("e\u0301 combining")]
    [TestCase("\"quoted\" \\ tab\t line\n")]
    [TestCase("nul\0char")]
    [TestCase("")]
    public async Task ShouldRoundTripUnicodeString(string expected)
    {
        const string key = "edge_distributed_unicode";

        try
        {
            var value = await RoundTripThroughNewRequestAsync(key, expected, "fallback");

            value.Should().Be(expected);
        }
        finally
        {
            await RemoveKeysAsync(key);
        }
    }

    [Test]
    public async Task ShouldRoundTripEmptyCollections()
    {
        const string listKey = "edge_distributed_empty_list";
        const string arrayKey = "edge_distributed_empty_array";
        const string dictionaryKey = "edge_distributed_empty_dictionary";

        try
        {
            var list = await RoundTripThroughNewRequestAsync(listKey, new List<int>(), null);
            var array = await RoundTripThroughNewRequestAsync(arrayKey, Array.Empty<string>(), null);
            var dictionary = await RoundTripThroughNewRequestAsync(dictionaryKey, new Dictionary<string, int>(), null);

            list.Should().NotBeNull().And.BeEmpty();
            array.Should().NotBeNull().And.BeEmpty();
            dictionary.Should().NotBeNull().And.BeEmpty();
        }
        finally
        {
            await RemoveKeysAsync(listKey, arrayKey, dictionaryKey);
        }
    }

    [Test]
    public async Task ShouldRoundTripNestedObjectWithNullProperties()
    {
        const string key = "edge_distributed_nested";
        var expected = new CachedNode
        {
            Name = "root",
            Number = 1,
            Tags = new List<string> { "tag" },
            Child = new CachedNode()
        };

        try
        {
            var value = await RoundTripThroughNewRequestAsync(key, expected, null);

            value.Should().BeEquivalentTo(expected);
            value.Child.Should().NotBeNull();
            value.Child.Name.Should().BeNull();
            value.Child.Number.Should().BeNull();
            value.Child.Tags.Should().BeNull();
            value.Child.Child.Should().BeNull();
        }
        finally
        {
            await RemoveKeysAsync(key);
        }
    }

    [TestCase(DayOfWeek.Saturday)]
    [TestCase((DayOfWeek)42)]
    [TestCase(FileAttributes.ReadOnly | FileAttributes.Hidden)]
    public async Task ShouldRoundTripEnumValue<TEnum>(TEnum expected) where TEnum : struct, Enum
    {
        const string key = "edge_distributed_enum";

        try
        {
            var value = await RoundTripThroughNewRequestAsync(key, expected, default);

            value.Should().Be(expected);
        }
        finally
        {
            await RemoveKeysAsync(key);
        }
    }

    [Test]
    public async Task ShouldKeepDuplicatesAndOrderInList()
    {
        const string key = "edge_distributed_duplicates";

        try
        {
            var value = await RoundTripThroughNewRequestAsync(key, new List<int> { 3, 1, 3, 2, 1 }, null);

            value.Should().Equal(3, 1, 3, 2, 1);
        }
        finally
        {
            await RemoveKeysAsync(key);
        }
    }

    [Test]
    public async Task ShouldKeepDecimalScaleThroughAcquireAndDefaultValueRead()
    {
        const string decimalKey = "edge_distributed_acquire_decimal";
        const string nullableDecimalKey = "edge_distributed_acquire_nullable_decimal";

        try
        {
            var value = await AcquireThroughNewRequestAsync(decimalKey, 1.10m, 0m);
            var nullableValue = await AcquireThroughNewRequestAsync<decimal?>(nullableDecimalKey, 1.10m, null);

            value.Should().Be(1.10m);
            value.Scale.Should().Be(2);
            nullableValue.Should().Be(1.10m);
            nullableValue.Value.Scale.Should().Be(2);
        }
        finally
        {
            await RemoveKeysAsync(decimalKey, nullableDecimalKey);
        }
    }

    [TestCase(DateTimeKind.Utc)]
    [TestCase(DateTimeKind.Unspecified)]
    [TestCase(DateTimeKind.Local)]
    public async Task ShouldKeepDateTimeKindThroughAcquireAndDefaultValueRead(DateTimeKind kind)
    {
        const string key = "edge_distributed_acquire_datetime";
        var expected = new DateTime(2024, 2, 29, 23, 59, 59, kind).AddTicks(1234567);

        try
        {
            var value = await AcquireThroughNewRequestAsync(key, expected, DateTime.MinValue);

            value.Ticks.Should().Be(expected.Ticks);
            value.Kind.Should().Be(kind);
        }
        finally
        {
            await RemoveKeysAsync(key);
        }
    }

    [Test]
    public async Task ShouldNotCacheWhenCacheTimeIsZero()
    {
        const string setKey = "edge_distributed_zero_time_set";
        const string getKey = "edge_distributed_zero_time_get";
        var keyManager = GetService<ICacheKeyManager>();

        try
        {
            await _staticCacheManager.SetAsync(new CacheKey(setKey) { CacheTime = 0 }, 1);
            var acquired = await _staticCacheManager.GetAsync(new CacheKey(getKey) { CacheTime = 0 }, () => Task.FromResult(2));

            acquired.Should().Be(2);
            (await _distributedCache.GetStringAsync(setKey)).Should().BeNull();
            (await _distributedCache.GetStringAsync(getKey)).Should().BeNull();
            keyManager.Keys.Should().NotContain(setKey).And.NotContain(getKey);
        }
        finally
        {
            await RemoveKeysAsync(setKey, getKey);
        }
    }

    [Test]
    public async Task ShouldNotCacheNullAcquiredValue()
    {
        const string key = "edge_distributed_null_acquire";

        try
        {
            var first = await _staticCacheManager.GetAsync(new CacheKey(key), () => Task.FromResult<string>(null));

            first.Should().BeNull();
            (await _distributedCache.GetStringAsync(key)).Should().BeNull();
            GetService<ICacheKeyManager>().Keys.Should().NotContain(key);

            using var scope = _serviceScopeFactory.CreateScope();
            var manager = GetService<MemoryDistributedCacheManager>(scope);
            var second = await manager.GetAsync(new CacheKey(key), () => Task.FromResult("acquired"));

            second.Should().Be("acquired");
        }
        finally
        {
            await RemoveKeysAsync(key);
        }
    }

    [TestCase("edge_distributed_absent")]
    [TestCase("edge_distributed_kept_1_longer")]
    [TestCase("edge_distributed_kept_10")]
    public async Task ShouldKeepEntriesWhenRemoveByPrefixMatchesNothing(string prefix)
    {
        var keys = new[] { "edge_distributed_kept_1", "edge_distributed_kept_2" };

        try
        {
            foreach (var key in keys)
                await _staticCacheManager.SetAsync(new CacheKey(key), key);

            await _staticCacheManager.RemoveByPrefixAsync(prefix);

            foreach (var key in keys)
            {
                (await _distributedCache.GetStringAsync(key)).Should().NotBeNull();
                (await _staticCacheManager.GetAsync(new CacheKey(key), () => Task.FromResult("reacquired"))).Should().Be(key);
            }
        }
        finally
        {
            await RemoveKeysAsync(keys);
        }
    }

    [TestCase("edge:colon:a:", "edge:colon:a:1", "edge:colon:a:2", "edge:colon:b:1")]
    [TestCase("edge*star*", "edge*star*1", "edge*star*2", "edgexstar*1")]
    [TestCase("edge space a", "edge space a 1", "edge space a 2", "edge space b 1")]
    [TestCase("edge_ключ_日本", "edge_ключ_日本_1", "edge_ключ_日本_😀", "edge_ключ_中国")]
    public async Task ShouldTreatSpecialCharactersLiterallyInRemoveByPrefix(string prefix, string firstMatchingKey, string secondMatchingKey, string otherKey)
    {
        try
        {
            await _staticCacheManager.SetAsync(new CacheKey(firstMatchingKey), "first");
            await _staticCacheManager.SetAsync(new CacheKey(secondMatchingKey), "second");
            await _staticCacheManager.SetAsync(new CacheKey(otherKey), "other");

            await _staticCacheManager.RemoveByPrefixAsync(prefix);

            (await _distributedCache.GetStringAsync(firstMatchingKey)).Should().BeNull();
            (await _distributedCache.GetStringAsync(secondMatchingKey)).Should().BeNull();
            (await _distributedCache.GetStringAsync(otherKey)).Should().NotBeNull();
            (await _staticCacheManager.GetAsync(new CacheKey(firstMatchingKey), () => Task.FromResult("reacquired"))).Should().Be("reacquired");
            (await _staticCacheManager.GetAsync(new CacheKey(otherKey), () => Task.FromResult("reacquired"))).Should().Be("other");
        }
        finally
        {
            await RemoveKeysAsync(firstMatchingKey, secondMatchingKey, otherKey);
        }
    }

    [Test]
    public async Task ShouldReacquireAfterClearAsync()
    {
        const string key = "edge_distributed_clear";
        var acquisitions = 0;
        var distributedCache = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));
        var keyManager = new CacheKeyManager(new ConcurrentTrie<byte>());
        using var cacheManager = new MemoryDistributedCacheManager(Singleton<AppSettings>.Instance, distributedCache, keyManager, new ConcurrentTrie<object>());

        await cacheManager.SetAsync(new CacheKey(key), "cached");

        (await distributedCache.GetStringAsync(key)).Should().Be("\"cached\"");
        keyManager.Keys.Should().Equal(key);

        await cacheManager.ClearAsync();

        (await distributedCache.GetStringAsync(key)).Should().BeNull();
        keyManager.Keys.Should().BeEmpty();

        var value = await cacheManager.GetAsync(new CacheKey(key), () =>
        {
            acquisitions++;

            return Task.FromResult("reacquired");
        });

        value.Should().Be("reacquired");
        acquisitions.Should().Be(1);
    }

    [Test]
    public async Task ShouldDropPerRequestLocalCopyOnRemoveAsync()
    {
        const string key = "edge_distributed_local_copy";

        try
        {
            await _staticCacheManager.SetAsync(new CacheKey(key), "first");
            await _distributedCache.SetStringAsync(key, "\"second\"");

            (await _staticCacheManager.GetAsync(new CacheKey(key), () => Task.FromResult("acquired"))).Should().Be("first");

            await _staticCacheManager.RemoveAsync(new CacheKey(key));
            await _distributedCache.SetStringAsync(key, "\"third\"");

            (await _staticCacheManager.GetAsync(new CacheKey(key), () => Task.FromResult("acquired"))).Should().Be("third");
        }
        finally
        {
            await RemoveKeysAsync(key);
        }
    }

    private async Task<T> RoundTripThroughNewRequestAsync<T>(string key, T value, T fallback)
    {
        await _staticCacheManager.SetAsync(new CacheKey(key), value);

        using var scope = _serviceScopeFactory.CreateScope();
        var manager = GetService<MemoryDistributedCacheManager>(scope);

        return await manager.GetAsync(new CacheKey(key), () => Task.FromResult(fallback));
    }

    private async Task<T> AcquireThroughNewRequestAsync<T>(string key, T value, T fallback)
    {
        await _staticCacheManager.GetAsync(new CacheKey(key), () => Task.FromResult(value));

        using var scope = _serviceScopeFactory.CreateScope();
        var manager = GetService<MemoryDistributedCacheManager>(scope);

        return await manager.GetAsync(new CacheKey(key), fallback);
    }

    private async Task RemoveKeysAsync(params string[] keys)
    {
        foreach (var key in keys)
            await _staticCacheManager.RemoveAsync(new CacheKey(key));
    }

    private class CachedNode
    {
        public string Name { get; set; }

        public int? Number { get; set; }

        public List<string> Tags { get; set; }

        public CachedNode Child { get; set; }
    }
}