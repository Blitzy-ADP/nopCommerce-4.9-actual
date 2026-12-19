using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using Newtonsoft.Json;
using Nop.Core.Caching;
using Nop.Core.Configuration;
using Nop.Core.Infrastructure;
using Nop.Services.Caching;
using NUnit.Framework;
using StackExchange.Redis;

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

    private const int PEER_DATABASE = 0;
    private const string PEER_INSTANCE = "edge_peer_instance";
    private const string OUTSIDER_INSTANCE = "edge_outsider_instance";

    [TestCase("edge:remove:colon")]
    [TestCase("edge*remove*star")]
    [TestCase("edge remove space")]
    [TestCase("edge_удалить_日本_😀")]
    [TestCase("edge\"remove\\quote")]
    public async Task BroadcastsRemovalOfSpecialKey(string key)
    {
        using var transport = new InProcessRedisTransport();
        var (sender, _, _) = CreateImmediatePublishCacheInstance(transport, PEER_DATABASE, PEER_INSTANCE);
        var (receiver, _, _) = CreateImmediatePublishCacheInstance(transport, PEER_DATABASE, PEER_INSTANCE);
        var (outsider, _, _) = CreateImmediatePublishCacheInstance(transport, PEER_DATABASE + 1, PEER_INSTANCE);
        var otherKey = $"{key}_other";

        await sender.SetAsync(new CacheKey(key), "sender");
        await receiver.SetAsync(new CacheKey(key), "receiver");
        await receiver.SetAsync(new CacheKey(otherKey), "other");
        await outsider.SetAsync(new CacheKey(key), "outsider");

        (await receiver.GetAsync(new CacheKey(key))).Should().Be("receiver");

        var publicationCount = transport.Publications.Count;
        await sender.RemoveAsync(new CacheKey(key));

        (await sender.GetAsync(new CacheKey(key))).Should().BeNull();
        (await receiver.GetAsync(new CacheKey(key))).Should().BeNull();
        (await receiver.GetAsync(new CacheKey(otherKey))).Should().Be("other");
        (await outsider.GetAsync(new CacheKey(key))).Should().Be("outsider");
        ShouldHavePublishedOnceToBothPeers(transport, publicationCount, key);
    }

    [TestCase("edge:prefix:a:", "edge:prefix:a:1", "edge:prefix:b:1")]
    [TestCase("edge*prefix*", "edge*prefix*1", "edgexprefix*1")]
    [TestCase("edge prefix a", "edge prefix a 1", "edge prefix b 1")]
    [TestCase("edge_префикс_日本", "edge_префикс_日本_😀", "edge_префикс_中国")]
    public async Task BroadcastsPrefixRemovalOfSpecialPrefix(string prefix, string matchingKey, string otherKey)
    {
        using var transport = new InProcessRedisTransport();
        var (sender, _, _) = CreateImmediatePublishCacheInstance(transport, PEER_DATABASE, PEER_INSTANCE);
        var (receiver, _, _) = CreateImmediatePublishCacheInstance(transport, PEER_DATABASE, PEER_INSTANCE);
        var (outsider, _, _) = CreateImmediatePublishCacheInstance(transport, PEER_DATABASE, OUTSIDER_INSTANCE);

        await receiver.SetAsync(new CacheKey(matchingKey), "matching");
        await receiver.SetAsync(new CacheKey(otherKey), "other");
        await outsider.SetAsync(new CacheKey(matchingKey), "outsider");

        (await receiver.GetAsync(new CacheKey(matchingKey))).Should().Be("matching");

        var publicationCount = transport.Publications.Count;
        await sender.RemoveByPrefixAsync(prefix);

        (await receiver.GetAsync(new CacheKey(matchingKey))).Should().BeNull();
        (await receiver.GetAsync(new CacheKey(otherKey))).Should().Be("other");
        (await outsider.GetAsync(new CacheKey(matchingKey))).Should().Be("outsider");
        ShouldHavePublishedOnceToBothPeers(transport, publicationCount, $"__NOP_REMOVE_BY_PREFIX_{prefix}__");
    }

    [Test]
    public async Task BroadcastsClearForSpecialKeys()
    {
        var keys = new[] { "edge:clear:colon", "edge*clear*star", "edge clear space", "edge_очистить_日本_😀" };
        using var transport = new InProcessRedisTransport();
        var (sender, _, _) = CreateImmediatePublishCacheInstance(transport, PEER_DATABASE, PEER_INSTANCE);
        var (receiver, _, receiverKeyManager) = CreateImmediatePublishCacheInstance(transport, PEER_DATABASE, PEER_INSTANCE);
        var (outsider, _, outsiderKeyManager) = CreateImmediatePublishCacheInstance(transport, PEER_DATABASE + 1, PEER_INSTANCE);

        foreach (var key in keys)
            await receiver.SetAsync(new CacheKey(key), key);

        foreach (var key in keys)
            await outsider.SetAsync(new CacheKey(key), key);

        receiverKeyManager.Keys.Should().BeEquivalentTo(keys);

        var publicationCount = transport.Publications.Count;
        await sender.ClearAsync();

        foreach (var key in keys)
            (await receiver.GetAsync(new CacheKey(key))).Should().BeNull();

        receiverKeyManager.Keys.Should().BeEmpty();

        foreach (var key in keys)
            (await outsider.GetAsync(new CacheKey(key))).Should().Be(key);

        outsiderKeyManager.Keys.Should().BeEquivalentTo(keys);
        ShouldHavePublishedOnceToBothPeers(transport, publicationCount, "__NOP_CLEAR_CACHE__");
    }

    [TestCase("edge_unknown_absent")]
    [TestCase("edge_unknown_kno")]
    [TestCase("edge_unknown_known_extra")]
    public async Task BroadcastOfUnknownKeyIsHarmless(string unknownKey)
    {
        const string knownKey = "edge_unknown_known";
        using var transport = new InProcessRedisTransport();
        var (sender, _, _) = CreateImmediatePublishCacheInstance(transport, PEER_DATABASE, PEER_INSTANCE);
        var (receiver, _, receiverKeyManager) = CreateImmediatePublishCacheInstance(transport, PEER_DATABASE, PEER_INSTANCE);
        var (outsider, _, _) = CreateImmediatePublishCacheInstance(transport, PEER_DATABASE, OUTSIDER_INSTANCE);

        await receiver.SetAsync(new CacheKey(knownKey), "known");
        await outsider.SetAsync(new CacheKey(unknownKey), "outsider");

        var publicationCount = transport.Publications.Count;
        Func<Task> removal = () => sender.RemoveAsync(new CacheKey(unknownKey));

        await removal.Should().NotThrowAsync();
        (await receiver.GetAsync(new CacheKey(knownKey))).Should().Be("known");
        receiverKeyManager.Keys.Should().Equal(knownKey);
        (await outsider.GetAsync(new CacheKey(unknownKey))).Should().Be("outsider");
        ShouldHavePublishedOnceToBothPeers(transport, publicationCount, unknownKey);
    }

    [Test]
    public async Task BroadcastIsIgnoredByItsPublisher()
    {
        const string key = "edge_own_message";
        using var transport = new InProcessRedisTransport();
        var (publisher, publisherSynchronizedCache, _) = CreateImmediatePublishCacheInstance(transport, PEER_DATABASE, PEER_INSTANCE);
        var (peer, _, _) = CreateImmediatePublishCacheInstance(transport, PEER_DATABASE, PEER_INSTANCE);
        var (outsider, _, _) = CreateImmediatePublishCacheInstance(transport, PEER_DATABASE + 1, PEER_INSTANCE);

        await publisher.SetAsync(new CacheKey(key), "publisher");
        await peer.SetAsync(new CacheKey(key), "peer");
        await outsider.SetAsync(new CacheKey(key), "outsider");

        var publicationCount = transport.Publications.Count;
        await publisherSynchronizedCache.ClearCacheAsync();

        (await publisher.GetAsync(new CacheKey(key))).Should().Be("publisher");
        (await peer.GetAsync(new CacheKey(key))).Should().BeNull();
        (await outsider.GetAsync(new CacheKey(key))).Should().Be("outsider");
        ShouldHavePublishedOnceToBothPeers(transport, publicationCount, "__NOP_CLEAR_CACHE__");
    }

    private static (IStaticCacheManager CacheManager, RedisSynchronizedMemoryCache SynchronizedCache, ICacheKeyManager KeyManager) CreateImmediatePublishCacheInstance(InProcessRedisTransport transport,
        int database, string instance)
    {
        var appSettings = new Mock<AppSettings>(new List<IConfig>());
        appSettings.Setup(settings => settings.Get<DistributedCacheConfig>()).Returns(new ImmediatePublishDistributedCacheConfig());

        var memoryCache = transport.Track(new MemoryCache(new MemoryCacheOptions()));
        var cacheKeyManager = new CacheKeyManager(new ConcurrentTrie<byte>());
        var synchronizedCache = new RedisSynchronizedMemoryCache(memoryCache, transport.Connect(database, instance), cacheKeyManager, appSettings.Object);
        var cacheManager = transport.Track(new MemoryCacheManager(Singleton<AppSettings>.Instance, synchronizedCache, cacheKeyManager));
        transport.Track(synchronizedCache);

        return (cacheManager, synchronizedCache, cacheKeyManager);
    }

    private static void ShouldHavePublishedOnceToBothPeers(InProcessRedisTransport transport, int publicationCount, params string[] keys)
    {
        var publication = transport.Publications.Skip(publicationCount).Should().ContainSingle().Which;

        JsonConvert.DeserializeObject<string[]>(publication.Message).Should().Equal(keys);
        publication.Receivers.Should().Be(2);
    }

    private class ImmediatePublishDistributedCacheConfig : DistributedCacheConfig
    {
        public ImmediatePublishDistributedCacheConfig()
        {
            PublishIntervalMs = 0;
        }
    }

    private sealed class InProcessRedisTransport : IDisposable
    {
        private readonly object _lock = new();
        private readonly List<(ISubscriber Owner, RedisChannel Channel, Action<RedisChannel, RedisValue> Handler)> _subscriptions = new();
        private readonly List<(string Channel, string Message, long Receivers)> _publications = new();
        private readonly List<IDisposable> _resources = new();

        public IReadOnlyList<(string Channel, string Message, long Receivers)> Publications
        {
            get
            {
                lock (_lock)
                    return _publications.ToList();
            }
        }

        public IRedisConnectionWrapper Connect(int database, string instance)
        {
            var subscriber = new Mock<ISubscriber>(MockBehavior.Strict);
            subscriber.Setup(redisSubscriber => redisSubscriber.Subscribe(It.IsAny<RedisChannel>(), It.IsAny<Action<RedisChannel, RedisValue>>(), It.IsAny<CommandFlags>()))
                .Callback<RedisChannel, Action<RedisChannel, RedisValue>, CommandFlags>((channel, handler, flags) => Subscribe(subscriber.Object, channel, handler));
            subscriber.Setup(redisSubscriber => redisSubscriber.Publish(It.IsAny<RedisChannel>(), It.IsAny<RedisValue>(), It.IsAny<CommandFlags>()))
                .Returns<RedisChannel, RedisValue, CommandFlags>((channel, message, flags) => Publish(channel, message));
            subscriber.Setup(redisSubscriber => redisSubscriber.Unsubscribe(It.IsAny<RedisChannel>(), It.IsAny<Action<RedisChannel, RedisValue>>(), It.IsAny<CommandFlags>()))
                .Callback<RedisChannel, Action<RedisChannel, RedisValue>, CommandFlags>((channel, handler, flags) => Unsubscribe(subscriber.Object, channel, handler));

            var redisDatabase = new Mock<IDatabase>(MockBehavior.Strict);
            redisDatabase.Setup(db => db.Database).Returns(database);

            var connectionWrapper = new Mock<IRedisConnectionWrapper>(MockBehavior.Strict);
            connectionWrapper.Setup(wrapper => wrapper.GetSubscriber()).Returns(subscriber.Object);
            connectionWrapper.Setup(wrapper => wrapper.GetDatabase()).Returns(redisDatabase.Object);
            connectionWrapper.Setup(wrapper => wrapper.Instance).Returns(instance);

            return connectionWrapper.Object;
        }

        public TResource Track<TResource>(TResource resource) where TResource : IDisposable
        {
            lock (_lock)
                _resources.Add(resource);

            return resource;
        }

        public void Dispose()
        {
            IDisposable[] resources;

            lock (_lock)
            {
                resources = _resources.ToArray();
                _resources.Clear();
            }

            for (var index = resources.Length - 1; index >= 0; index--)
                resources[index].Dispose();
        }

        private void Subscribe(ISubscriber owner, RedisChannel channel, Action<RedisChannel, RedisValue> handler)
        {
            lock (_lock)
                _subscriptions.Add((owner, channel, handler));
        }

        private long Publish(RedisChannel channel, RedisValue message)
        {
            var channelName = channel.ToString();
            Action<RedisChannel, RedisValue>[] handlers;

            lock (_lock)
            {
                handlers = _subscriptions
                    .Where(subscription => IsMatch(subscription.Channel, channelName))
                    .Select(subscription => subscription.Handler)
                    .ToArray();
                _publications.Add((channelName, message.ToString(), handlers.Length));
            }

            foreach (var handler in handlers)
                handler(channel, message);

            return handlers.Length;
        }

        private void Unsubscribe(ISubscriber owner, RedisChannel channel, Action<RedisChannel, RedisValue> handler)
        {
            lock (_lock)
                _subscriptions.RemoveAll(subscription => ReferenceEquals(subscription.Owner, owner)
                    && subscription.Channel.IsPattern == channel.IsPattern
                    && subscription.Channel.ToString() == channel.ToString()
                    && (handler == null || subscription.Handler == handler));
        }

        private static bool IsMatch(RedisChannel subscription, string channelName)
        {
            return subscription.IsPattern
                ? System.IO.Enumeration.FileSystemName.MatchesSimpleExpression(subscription.ToString(), channelName, ignoreCase: false)
                : subscription.ToString() == channelName;
        }
    }
}
