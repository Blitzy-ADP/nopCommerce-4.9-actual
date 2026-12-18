using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using Nop.Core.Caching;
using Nop.Core.Configuration;
using Nop.Core.Infrastructure;
using Nop.Services.Caching;
using NUnit.Framework;

namespace Nop.Tests.Nop.Services.Tests.Caching;

[TestFixture]
internal class RedisSynchronizedMemoryCacheTests : ServiceTest
{
    protected IStaticCacheManager CreateCacheInstance()
    {
        var appSettings = Singleton<AppSettings>.Instance;
        var cacheKeyManager = new CacheKeyManager(new ConcurrentTrie<byte>());
        var redisSynchronizedMemoryCache = new RedisSynchronizedMemoryCache(new MemoryCache(new MemoryCacheOptions()),
            new TestRedisConnectionWrapper(), cacheKeyManager, appSettings);

        return new MemoryCacheManager(appSettings, redisSynchronizedMemoryCache, cacheKeyManager);
    }

    protected IList<KeyValuePair<CacheKey, string>> _values;

    [OneTimeSetUp]
    public void SetUp()
    {
        _values = new List<KeyValuePair<CacheKey, string>>();

        for (var i = 1; i <= 5; i++)
            _values.Add(new(new CacheKey($"key_{i}"), i.ToString()));
    }

    [Test]
    public async Task CanClearCacheAsync()
    {
        var c1 = CreateCacheInstance();
        await c1.SetAsync(_values[0].Key, _values[0].Value);
        await c1.SetAsync(_values[2].Key, _values[2].Value);
        await c1.SetAsync(_values[4].Key, _values[4].Value);

        var c2 = CreateCacheInstance();
        await c2.SetAsync(_values[0].Key, _values[0].Value);
        await c2.SetAsync(_values[1].Key, _values[1].Value);
        await c2.SetAsync(_values[2].Key, _values[2].Value);

        var c3 = CreateCacheInstance();
        await c3.SetAsync(_values[4].Key, _values[0].Value);
        await c3.SetAsync(_values[3].Key, _values[1].Value);

        await c2.ClearAsync();

        (await c1.GetAsync(_values[4].Key)).Should().BeNull();
        (await c3.GetAsync(_values[4].Key)).Should().BeNull();
        (await c1.GetAsync(_values[3].Key)).Should().BeNull();
    }

    [Test]
    public async Task CanRemoveByPrefixAsync()
    {
        var c1 = CreateCacheInstance();
        await c1.SetAsync(new("key_1"), "1");
        await c1.SetAsync(new("key_12"), "12");
        await c1.SetAsync(new("key_11"), "11");
        await c1.SetAsync(new("key_111"), "111");
        await c1.SetAsync(new("key_2"), "2");
        await c1.SetAsync(new("key_22"), "22");

        var c2 = CreateCacheInstance();
        await c2.SetAsync(new("key_12"), "12");
        await c2.SetAsync(new("key_112"), "112");
        await c2.SetAsync(new("key_113"), "113");

        await c2.RemoveByPrefixAsync("key_11");

        (await c1.GetAsync(new("key_1"))).Should().NotBeNull();
        (await c1.GetAsync(new("key_11"))).Should().BeNull();
        (await c1.GetAsync(new("key_111"))).Should().BeNull();
        (await c1.GetAsync(new("key_2"))).Should().NotBeNull();
        (await c1.GetAsync(new("key_22"))).Should().NotBeNull();

        (await c2.GetAsync(new("key_12"))).Should().NotBeNull();

        await c1.RemoveByPrefixAsync("key_1");

        (await c2.GetAsync(new("key_12"))).Should().BeNull();
        (await c1.GetAsync(new("key_12"))).Should().BeNull();
        (await c1.GetAsync(new("key_1"))).Should().BeNull();
    }

    [TestCase("edge:remove:colon")]
    [TestCase("edge*remove*star")]
    [TestCase("edge remove space")]
    [TestCase("edge_удалить_日本_😀")]
    [TestCase("edge\"remove\\quote")]
    public async Task BroadcastsRemovalOfSpecialKey(string key)
    {
        var (sender, _, _) = CreateImmediatePublishCacheInstance();
        var (receiver, _, _) = CreateImmediatePublishCacheInstance();
        var otherKey = $"{key}_other";

        try
        {
            await sender.SetAsync(new CacheKey(key), "sender");
            await receiver.SetAsync(new CacheKey(key), "receiver");
            await receiver.SetAsync(new CacheKey(otherKey), "other");

            (await receiver.GetAsync(new CacheKey(key))).Should().Be("receiver");

            await sender.RemoveAsync(new CacheKey(key));

            (await sender.GetAsync(new CacheKey(key))).Should().BeNull();
            (await receiver.GetAsync(new CacheKey(key))).Should().BeNull();
            (await receiver.GetAsync(new CacheKey(otherKey))).Should().Be("other");
        }
        finally
        {
            await RemoveKeysAsync(sender, key);
            await RemoveKeysAsync(receiver, key, otherKey);
        }
    }

    [TestCase("edge:prefix:a:", "edge:prefix:a:1", "edge:prefix:b:1")]
    [TestCase("edge*prefix*", "edge*prefix*1", "edgexprefix*1")]
    [TestCase("edge prefix a", "edge prefix a 1", "edge prefix b 1")]
    [TestCase("edge_префикс_日本", "edge_префикс_日本_😀", "edge_префикс_中国")]
    public async Task BroadcastsPrefixRemovalOfSpecialPrefix(string prefix, string matchingKey, string otherKey)
    {
        var (sender, _, _) = CreateImmediatePublishCacheInstance();
        var (receiver, _, _) = CreateImmediatePublishCacheInstance();

        try
        {
            await receiver.SetAsync(new CacheKey(matchingKey), "matching");
            await receiver.SetAsync(new CacheKey(otherKey), "other");

            (await receiver.GetAsync(new CacheKey(matchingKey))).Should().Be("matching");

            await sender.RemoveByPrefixAsync(prefix);

            (await receiver.GetAsync(new CacheKey(matchingKey))).Should().BeNull();
            (await receiver.GetAsync(new CacheKey(otherKey))).Should().Be("other");
        }
        finally
        {
            await RemoveKeysAsync(receiver, matchingKey, otherKey);
        }
    }

    [Test]
    public async Task BroadcastsClearForSpecialKeys()
    {
        var keys = new[] { "edge:clear:colon", "edge*clear*star", "edge clear space", "edge_очистить_日本_😀" };
        var (sender, _, _) = CreateImmediatePublishCacheInstance();
        var (receiver, _, receiverKeyManager) = CreateImmediatePublishCacheInstance();

        try
        {
            foreach (var key in keys)
                await receiver.SetAsync(new CacheKey(key), key);

            receiverKeyManager.Keys.Should().BeEquivalentTo(keys);

            await sender.ClearAsync();

            foreach (var key in keys)
                (await receiver.GetAsync(new CacheKey(key))).Should().BeNull();

            receiverKeyManager.Keys.Should().BeEmpty();
        }
        finally
        {
            await RemoveKeysAsync(receiver, keys);
        }
    }

    [TestCase("edge_unknown_absent")]
    [TestCase("edge_unknown_kno")]
    [TestCase("edge_unknown_known_extra")]
    public async Task BroadcastOfUnknownKeyIsHarmless(string unknownKey)
    {
        const string knownKey = "edge_unknown_known";
        var (sender, _, _) = CreateImmediatePublishCacheInstance();
        var (receiver, _, receiverKeyManager) = CreateImmediatePublishCacheInstance();

        try
        {
            await receiver.SetAsync(new CacheKey(knownKey), "known");

            Func<Task> removal = () => sender.RemoveAsync(new CacheKey(unknownKey));

            await removal.Should().NotThrowAsync();
            (await receiver.GetAsync(new CacheKey(knownKey))).Should().Be("known");
            receiverKeyManager.Keys.Should().Equal(knownKey);
        }
        finally
        {
            await RemoveKeysAsync(receiver, knownKey);
        }
    }

    [Test]
    public async Task BroadcastIsIgnoredByItsPublisher()
    {
        const string key = "edge_own_message";
        var (publisher, publisherSynchronizedCache, _) = CreateImmediatePublishCacheInstance();
        var (peer, _, _) = CreateImmediatePublishCacheInstance();

        try
        {
            await publisher.SetAsync(new CacheKey(key), "publisher");
            await peer.SetAsync(new CacheKey(key), "peer");

            await publisherSynchronizedCache.ClearCacheAsync();

            (await publisher.GetAsync(new CacheKey(key))).Should().Be("publisher");
            (await peer.GetAsync(new CacheKey(key))).Should().BeNull();
        }
        finally
        {
            await RemoveKeysAsync(publisher, key);
            await RemoveKeysAsync(peer, key);
        }
    }

    private static (IStaticCacheManager CacheManager, RedisSynchronizedMemoryCache SynchronizedCache, ICacheKeyManager KeyManager) CreateImmediatePublishCacheInstance()
    {
        var appSettings = new Mock<AppSettings>(new List<IConfig>());
        appSettings.Setup(settings => settings.Get<DistributedCacheConfig>()).Returns(new ImmediatePublishDistributedCacheConfig());

        var cacheKeyManager = new CacheKeyManager(new ConcurrentTrie<byte>());
        var synchronizedCache = new RedisSynchronizedMemoryCache(new MemoryCache(new MemoryCacheOptions()),
            new TestRedisConnectionWrapper(), cacheKeyManager, appSettings.Object);

        return (new MemoryCacheManager(Singleton<AppSettings>.Instance, synchronizedCache, cacheKeyManager), synchronizedCache, cacheKeyManager);
    }

    private static async Task RemoveKeysAsync(IStaticCacheManager cacheManager, params string[] keys)
    {
        foreach (var key in keys)
            await cacheManager.RemoveAsync(new CacheKey(key));
    }

    private class ImmediatePublishDistributedCacheConfig : DistributedCacheConfig
    {
        public ImmediatePublishDistributedCacheConfig()
        {
            PublishIntervalMs = 0;
        }
    }
}
