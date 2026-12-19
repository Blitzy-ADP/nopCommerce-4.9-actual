using System.Text;
using FluentAssertions;
using Nop.Core;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Logging;
using Nop.Core.Domain.Messages;
using Nop.Services.Directory;
using Nop.Services.ExportImport;
using Nop.Services.Logging;
using Nop.Services.Messages;
using NUnit.Framework;

namespace Nop.Tests.Nop.Services.Tests.ExportImport;

[TestFixture]
public class ImportManagerTests : ServiceTest
{
    #region Fields

    private static readonly string[] _importActivityKeywords = ["ImportNewsLetterSubscriptions", "ImportStates"];

    private ICustomerActivityService _customerActivityService;
    private IImportManager _importManager;
    private INewsLetterSubscriptionService _newsLetterSubscriptionService;
    private IStateProvinceService _stateProvinceService;
    private Country _country;
    private int _defaultLanguageId;
    private int _defaultStoreId;
    private int _defaultTypeId;

    #endregion

    #region Setup

    [OneTimeSetUp]
    public async Task SetUp()
    {
        _customerActivityService = GetService<ICustomerActivityService>();
        _importManager = GetService<IImportManager>();
        _newsLetterSubscriptionService = GetService<INewsLetterSubscriptionService>();
        _stateProvinceService = GetService<IStateProvinceService>();

        _country = await GetService<ICountryService>().GetCountryByTwoLetterIsoCodeAsync("US");

        var store = await GetService<IStoreContext>().GetCurrentStoreAsync();
        _defaultStoreId = store.Id;
        _defaultLanguageId = store.DefaultLanguageId > 0
            ? store.DefaultLanguageId
            : (await GetService<IWorkContext>().GetWorkingLanguageAsync()).Id;
        _defaultTypeId = (await GetService<INewsLetterSubscriptionTypeService>().GetAllNewsLetterSubscriptionTypesAsync(store.Id)).First().Id;
    }

    #endregion

    #region Utilities

    private static MemoryStream ToStream(string content)
    {
        return ToStream(content, new UTF8Encoding(false));
    }

    private static MemoryStream ToStream(string content, Encoding encoding)
    {
        return new MemoryStream([.. encoding.GetPreamble(), .. encoding.GetBytes(content)]);
    }

    private static (string, bool, int, int, int) Project(NewsLetterSubscription subscription)
    {
        return (subscription.Email, subscription.Active, subscription.TypeId, subscription.StoreId, subscription.LanguageId);
    }

    private static (int, string, string, bool, int) Project(StateProvince state)
    {
        return (state.CountryId, state.Name, state.Abbreviation, state.Published, state.DisplayOrder);
    }

    private (string, bool, int, int, int) DefaultSubscription(string email, bool active)
    {
        return (email, active, _defaultTypeId, _defaultStoreId, _defaultLanguageId);
    }

    private async Task<IList<ActivityLog>> GetActivitiesAsync(string systemKeyword)
    {
        var activityType = (await _customerActivityService.GetAllActivityTypesAsync())
            .First(type => type.SystemKeyword == systemKeyword);

        return await _customerActivityService.GetAllActivitiesAsync(activityLogTypeId: activityType.Id);
    }

    private async Task<(int Count, IList<NewsLetterSubscription> Created)> ImportSubscribersAsync(MemoryStream stream)
    {
        var existingIds = (await _newsLetterSubscriptionService.GetAllNewsLetterSubscriptionsAsync())
            .Select(subscription => subscription.Id)
            .ToHashSet();

        var count = await _importManager.ImportNewsLetterSubscribersFromTxtAsync(stream);

        var created = (await _newsLetterSubscriptionService.GetAllNewsLetterSubscriptionsAsync())
            .Where(subscription => !existingIds.Contains(subscription.Id))
            .ToList();

        return (count, created);
    }

    private async Task<(int Count, IList<StateProvince> Created)> ImportStatesAsync(MemoryStream stream)
    {
        var existingIds = (await _stateProvinceService.GetStateProvincesAsync(true))
            .Select(state => state.Id)
            .ToHashSet();

        var count = await _importManager.ImportStatesFromTxtAsync(stream);

        var created = (await _stateProvinceService.GetStateProvincesAsync(true))
            .Where(state => !existingIds.Contains(state.Id))
            .ToList();

        return (count, created);
    }

    private async Task RunAndRestoreAsync(Func<Task> test)
    {
        var subscriptions = (await _newsLetterSubscriptionService.GetAllNewsLetterSubscriptionsAsync())
            .ToDictionary(subscription => subscription.Id, subscription => (subscription.Active, subscription.LanguageId));
        var states = (await _stateProvinceService.GetStateProvincesAsync(true))
            .ToDictionary(state => state.Id, state => (state.Abbreviation, state.Published, state.DisplayOrder));
        var activityIds = new HashSet<int>();
        foreach (var keyword in _importActivityKeywords)
            activityIds.UnionWith((await GetActivitiesAsync(keyword)).Select(activity => activity.Id));

        try
        {
            await test();
        }
        finally
        {
            foreach (var subscription in (await _newsLetterSubscriptionService.GetAllNewsLetterSubscriptionsAsync()).ToList())
            {
                if (!subscriptions.TryGetValue(subscription.Id, out var original))
                    await _newsLetterSubscriptionService.DeleteNewsLetterSubscriptionAsync(subscription);
                else if ((subscription.Active, subscription.LanguageId) != original)
                {
                    (subscription.Active, subscription.LanguageId) = original;
                    await _newsLetterSubscriptionService.UpdateNewsLetterSubscriptionAsync(subscription);
                }
            }

            foreach (var state in (await _stateProvinceService.GetStateProvincesAsync(true)).ToList())
            {
                if (!states.TryGetValue(state.Id, out var original))
                    await _stateProvinceService.DeleteStateProvinceAsync(state);
                else if ((state.Abbreviation, state.Published, state.DisplayOrder) != original)
                {
                    (state.Abbreviation, state.Published, state.DisplayOrder) = original;
                    await _stateProvinceService.UpdateStateProvinceAsync(state);
                }
            }

            foreach (var keyword in _importActivityKeywords)
                foreach (var activity in (await GetActivitiesAsync(keyword)).Where(activity => !activityIds.Contains(activity.Id)).ToList())
                    await _customerActivityService.DeleteActivityAsync(activity);
        }
    }

    #endregion

    #region Newsletter subscribers

    [TestCase("")]
    [TestCase("\n")]
    [TestCase("\r\n\r\n")]
    [TestCase(" \t \n\t\n")]
    [TestCase("\r \r")]
    public async Task ImportNewsLetterSubscribersReturnsZeroForEmptyOrBlankInput(string content)
    {
        await RunAndRestoreAsync(async () =>
        {
            var (count, created) = await ImportSubscribersAsync(ToStream(content));

            count.Should().Be(0);
            created.Should().BeEmpty();
        });
    }

    [TestCase("\n")]
    [TestCase("\r\n")]
    [TestCase("\r")]
    public async Task ImportNewsLetterSubscribersImportsLastLineWithoutTrailingNewline(string newLine)
    {
        await RunAndRestoreAsync(async () =>
        {
            var (count, created) = await ImportSubscribersAsync(ToStream($"last.first@example.com,true{newLine}last.second@example.com,false"));

            count.Should().Be(2);
            created.Select(Project).Should().Equal(
                DefaultSubscription("last.first@example.com", true),
                DefaultSubscription("last.second@example.com", false));
        });
    }

    [Test]
    public async Task ImportNewsLetterSubscribersGivesSameResultForCrLfAndLf()
    {
        var results = new List<IList<(string, bool, int, int, int)>>();

        foreach (var newLine in new[] { "\n", "\r\n" })
        {
            await RunAndRestoreAsync(async () =>
            {
                var (count, created) = await ImportSubscribersAsync(ToStream(string.Join(newLine,
                    "newline.first@example.com,true", string.Empty, " ", "newline.second@example.com,FALSE", string.Empty)));

                count.Should().Be(2);
                results.Add(created.Select(Project).ToList());
            });
        }

        results[1].Should().Equal(results[0]);
        results[0].Should().Equal(
            DefaultSubscription("newline.first@example.com", true),
            DefaultSubscription("newline.second@example.com", false));
    }

    [TestCase("utf-8")]
    [TestCase("utf-16")]
    [TestCase("utf-16BE")]
    [TestCase("utf-32")]
    public async Task ImportNewsLetterSubscribersDecodesByteOrderMark(string encodingName)
    {
        await RunAndRestoreAsync(async () =>
        {
            var (count, created) = await ImportSubscribersAsync(ToStream("bom.subscriber@example.com\n", Encoding.GetEncoding(encodingName)));

            count.Should().Be(1);
            created.Select(Project).Should().Equal(DefaultSubscription("bom.subscriber@example.com", true));
        });
    }

    [TestCase("user+news@example.com", "user+news@example.com")]
    [TestCase("USER@EXAMPLE.COM", "USER@EXAMPLE.COM")]
    [TestCase("First.Last+Promo@Example.COM", "First.Last+Promo@Example.COM")]
    [TestCase("  padded+tag@example.com  ,true", "padded+tag@example.com")]
    public async Task ImportNewsLetterSubscribersKeepsPlusTagsAndCase(string line, string expectedEmail)
    {
        await RunAndRestoreAsync(async () =>
        {
            var (count, created) = await ImportSubscribersAsync(ToStream(line));

            count.Should().Be(1);
            created.Select(Project).Should().Equal(DefaultSubscription(expectedEmail, true));
        });
    }

    [TestCase("existing.subscriber@example.com", "EXISTING.SUBSCRIBER@EXAMPLE.COM")]
    [TestCase("existing+tag@example.com", "Existing+Tag@Example.com")]
    [TestCase("existing.subscriber@example.com", "existing.subscriber@example.com")]
    public async Task ImportNewsLetterSubscribersUpdatesExistingSubscriberIgnoringCase(string existingEmail, string fileEmail)
    {
        await RunAndRestoreAsync(async () =>
        {
            var existing = new NewsLetterSubscription
            {
                Active = true,
                CreatedOnUtc = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                Email = existingEmail,
                LanguageId = _defaultLanguageId,
                NewsLetterSubscriptionGuid = Guid.NewGuid(),
                StoreId = _defaultStoreId,
                TypeId = _defaultTypeId
            };
            await _newsLetterSubscriptionService.InsertNewsLetterSubscriptionAsync(existing);

            var (count, created) = await ImportSubscribersAsync(ToStream($"{fileEmail},false"));

            count.Should().Be(1);
            created.Should().BeEmpty();
            Project(await _newsLetterSubscriptionService.GetNewsLetterSubscriptionByIdAsync(existing.Id))
                .Should().Be(DefaultSubscription(existingEmail, false));
        });
    }

    [TestCase("repeat.existing@example.com", "repeat.existing@example.com")]
    [TestCase("repeat.existing@example.com", "REPEAT.EXISTING@EXAMPLE.COM")]
    public async Task ImportNewsLetterSubscribersKeepsLastValuesForRepeatedExistingSubscriber(string existingEmail, string fileEmail)
    {
        await RunAndRestoreAsync(async () =>
        {
            var (_, seeded) = await ImportSubscribersAsync(ToStream($"{existingEmail},true"));
            var existingId = seeded.Should().ContainSingle().Which.Id;

            var (count, created) = await ImportSubscribersAsync(ToStream($"{existingEmail},true\n{fileEmail},false\n"));

            count.Should().Be(2);
            created.Should().BeEmpty();
            Project(await _newsLetterSubscriptionService.GetNewsLetterSubscriptionByIdAsync(existingId))
                .Should().Be(DefaultSubscription(existingEmail, false));
        });
    }

    [TestCase("not-an-email")]
    [TestCase("user@")]
    [TestCase("@example.com")]
    [TestCase("user@@example.com")]
    [TestCase("user name@example.com")]
    [TestCase(",true")]
    [TestCase("用户@例子.广告")]
    public async Task ImportNewsLetterSubscribersSkipsInvalidEmail(string line)
    {
        await RunAndRestoreAsync(async () =>
        {
            var (count, created) = await ImportSubscribersAsync(ToStream($"{line}\nvalid.neighbour@example.com\n"));

            count.Should().Be(1);
            created.Select(Project).Should().Equal(DefaultSubscription("valid.neighbour@example.com", true));
        });
    }

    [TestCase("skip.active@example.com,yes")]
    [TestCase("skip.active@example.com,1")]
    [TestCase("skip.type@example.com,true,abc")]
    [TestCase("skip.type@example.com,true,1.5")]
    [TestCase("skip.type@example.com,true,99999999999")]
    [TestCase("skip.store@example.com,true,1,abc")]
    public async Task ImportNewsLetterSubscribersSkipsLineWithUnparsableField(string line)
    {
        await RunAndRestoreAsync(async () =>
        {
            var (count, created) = await ImportSubscribersAsync(ToStream(line));

            count.Should().Be(0);
            created.Should().BeEmpty();
        });
    }

    [TestCase("too.many@example.com,true,1,1,1,extra")]
    [TestCase("not-an-email,a,b,c,d,e")]
    public async Task ImportNewsLetterSubscribersThrowsForTooManyFields(string line)
    {
        await RunAndRestoreAsync(async () =>
        {
            var before = (await _newsLetterSubscriptionService.GetAllNewsLetterSubscriptionsAsync()).Count;

            var exception = Assert.ThrowsAsync<NopException>(() => _importManager.ImportNewsLetterSubscribersFromTxtAsync(ToStream(line)));

            exception.Message.Should().Be("Wrong file format");
            (await _newsLetterSubscriptionService.GetAllNewsLetterSubscriptionsAsync()).Count.Should().Be(before);
        });
    }

    [TestCase("defaults@example.com")]
    [TestCase("defaults@example.com,True")]
    [TestCase("  defaults@example.com  ,  true  ")]
    public async Task ImportNewsLetterSubscribersAppliesDefaultsForOmittedFields(string line)
    {
        await RunAndRestoreAsync(async () =>
        {
            var (count, created) = await ImportSubscribersAsync(ToStream(line));

            count.Should().Be(1);
            created.Select(Project).Should().Equal(DefaultSubscription("defaults@example.com", true));
        });
    }

    [TestCase("abc")]
    [TestCase("0")]
    [TestCase("-5")]
    [TestCase("")]
    [TestCase("99999999999")]
    public async Task ImportNewsLetterSubscribersFallsBackToDefaultLanguage(string languageField)
    {
        await RunAndRestoreAsync(async () =>
        {
            var (count, created) = await ImportSubscribersAsync(ToStream($"language.fallback@example.com,false,{_defaultTypeId},{_defaultStoreId},{languageField}"));

            count.Should().Be(1);
            created.Select(Project).Should().Equal(DefaultSubscription("language.fallback@example.com", false));
        });
    }

    [Test]
    public async Task ImportNewsLetterSubscribersLogsCountOfImportedLinesOnly()
    {
        await RunAndRestoreAsync(async () =>
        {
            var existingIds = (await GetActivitiesAsync("ImportNewsLetterSubscriptions")).Select(activity => activity.Id).ToHashSet();

            await _importManager.ImportNewsLetterSubscribersFromTxtAsync(ToStream("logged@example.com\n\nnot-an-email\n"));

            (await GetActivitiesAsync("ImportNewsLetterSubscriptions"))
                .Where(activity => !existingIds.Contains(activity.Id))
                .Select(activity => activity.Comment)
                .Should().Equal("1 newsletter subscriptions were imported");
        });
    }

    [Test]
    public async Task ImportNewsLetterSubscribersReadsLinesAcrossReaderBufferBoundaries()
    {
        var emails = Enumerable.Range(1, 200).Select(index => $"buffer.boundary.{index:D3}@example.com").ToList();

        await RunAndRestoreAsync(async () =>
        {
            var (count, created) = await ImportSubscribersAsync(ToStream(string.Join("\r\n", emails)));

            count.Should().Be(200);
            created.Select(subscription => subscription.Email).Should().Equal(emails);
        });
    }

    #endregion

    #region States

    [TestCase("")]
    [TestCase("\n")]
    [TestCase("\r\n\r\n")]
    [TestCase(" \t \n\t\n")]
    [TestCase("\r \r")]
    public async Task ImportStatesReturnsZeroForEmptyOrBlankInput(string content)
    {
        await RunAndRestoreAsync(async () =>
        {
            var (count, created) = await ImportStatesAsync(ToStream(content));

            count.Should().Be(0);
            created.Should().BeEmpty();
        });
    }

    [TestCase("\n")]
    [TestCase("\r\n")]
    [TestCase("\r")]
    public async Task ImportStatesImportsLastLineWithoutTrailingNewline(string newLine)
    {
        await RunAndRestoreAsync(async () =>
        {
            var (count, created) = await ImportStatesAsync(ToStream($"US,Edge Last One,EL1,true,1{newLine}US,Edge Last Two,EL2,false,2"));

            count.Should().Be(2);
            created.Select(Project).Should().Equal(
                (_country.Id, "Edge Last One", "EL1", true, 1),
                (_country.Id, "Edge Last Two", "EL2", false, 2));
        });
    }

    [Test]
    public async Task ImportStatesGivesSameResultForCrLfAndLf()
    {
        var results = new List<IList<(int, string, string, bool, int)>>();

        foreach (var newLine in new[] { "\n", "\r\n" })
        {
            await RunAndRestoreAsync(async () =>
            {
                var (count, created) = await ImportStatesAsync(ToStream(string.Join(newLine,
                    "US,Edge Newline One,EN1,true,1", string.Empty, " ", "US,Edge Newline Two,EN2,false,2", string.Empty)));

                count.Should().Be(2);
                results.Add(created.Select(Project).ToList());
            });
        }

        results[1].Should().Equal(results[0]);
        results[0].Should().Equal(
            (_country.Id, "Edge Newline One", "EN1", true, 1),
            (_country.Id, "Edge Newline Two", "EN2", false, 2));
    }

    [TestCase("utf-8")]
    [TestCase("utf-16")]
    [TestCase("utf-16BE")]
    [TestCase("utf-32")]
    public async Task ImportStatesDecodesByteOrderMark(string encodingName)
    {
        await RunAndRestoreAsync(async () =>
        {
            var (count, created) = await ImportStatesAsync(ToStream("US,Édge Bom Région,EBR,true,1\n", Encoding.GetEncoding(encodingName)));

            count.Should().Be(1);
            created.Select(Project).Should().Equal((_country.Id, "Édge Bom Région", "EBR", true, 1));
        });
    }

    [TestCase("Île-de-France Édge")]
    [TestCase("Ωμέγα Περιφέρεια")]
    [TestCase("東京都エッジ")]
    [TestCase("Edge 🌍 Région")]
    public async Task ImportStatesKeepsUnicodeNames(string name)
    {
        await RunAndRestoreAsync(async () =>
        {
            var (count, created) = await ImportStatesAsync(ToStream($"US,{name},UNI,true,1"));

            count.Should().Be(1);
            created.Select(Project).Should().Equal((_country.Id, name, "UNI", true, 1));
        });
    }

    [Test]
    public async Task ImportStatesUpdatesExistingUnicodeStateIgnoringCase()
    {
        await RunAndRestoreAsync(async () =>
        {
            var existing = new StateProvince
            {
                CountryId = _country.Id,
                Name = "Édge Ünïcode Région",
                Abbreviation = "EUR",
                Published = true,
                DisplayOrder = 1
            };
            await _stateProvinceService.InsertStateProvinceAsync(existing);

            var (count, created) = await ImportStatesAsync(ToStream("US,ÉDGE ÜNÏCODE RÉGION,EUX,false,7"));

            count.Should().Be(1);
            created.Should().BeEmpty();
            Project(await _stateProvinceService.GetStateProvinceByIdAsync(existing.Id))
                .Should().Be((_country.Id, "Édge Ünïcode Région", "EUX", false, 7));
        });
    }

    [Test]
    public async Task ImportStatesUpdatesExistingStateWithoutDuplicating()
    {
        await RunAndRestoreAsync(async () =>
        {
            var countryStates = await _stateProvinceService.GetStateProvincesByCountryIdAsync(_country.Id, showHidden: true);
            var existing = countryStates.First();
            var existingId = existing.Id;
            var existingName = existing.Name;
            var stateCount = countryStates.Count;

            var (count, created) = await ImportStatesAsync(ToStream($"US,{existingName.ToUpperInvariant()},EDGE,false,999\n"));

            count.Should().Be(1);
            created.Should().BeEmpty();
            var updated = await _stateProvinceService.GetStateProvinceByIdAsync(existingId);
            Project(updated).Should().Be((_country.Id, existingName, "EDGE", false, 999));
            (await _stateProvinceService.GetStateProvincesByCountryIdAsync(_country.Id, showHidden: true)).Count.Should().Be(stateCount);
        });
    }

    [TestCase("ZZ")]
    [TestCase("USA")]
    [TestCase("")]
    public async Task ImportStatesSkipsUnknownCountry(string countryCode)
    {
        await RunAndRestoreAsync(async () =>
        {
            var (count, created) = await ImportStatesAsync(ToStream($"{countryCode},Edge Unknown Country,EUC,true,1\n"));

            count.Should().Be(0);
            created.Should().BeEmpty();
        });
    }

    [TestCase("US")]
    [TestCase("US,Edge Short,ES,true")]
    [TestCase("US,Edge Long,EL,true,1,extra")]
    [TestCase("US,\"Edge, Quoted\",EQ,true,1")]
    public async Task ImportStatesThrowsWrongFileFormatForFieldCount(string line)
    {
        await RunAndRestoreAsync(async () =>
        {
            var before = (await _stateProvinceService.GetStateProvincesAsync(true)).Count;

            var exception = Assert.ThrowsAsync<NopException>(() => _importManager.ImportStatesFromTxtAsync(ToStream(line)));

            exception.Message.Should().Be("Wrong file format");
            (await _stateProvinceService.GetStateProvincesAsync(true)).Count.Should().Be(before);
        });
    }

    [TestCase("US,Edge Bad Published,EBP,yes,1", typeof(FormatException))]
    [TestCase("US,Edge Bad Published,EBP,1,1", typeof(FormatException))]
    [TestCase("ZZ,Edge Bad Published,EBP,yes,1", typeof(FormatException))]
    [TestCase("US,Edge Bad Order,EBO,true,abc", typeof(FormatException))]
    [TestCase("US,Edge Bad Order,EBO,true,1.5", typeof(FormatException))]
    [TestCase("US,Edge Bad Order,EBO,true,", typeof(FormatException))]
    [TestCase("US,Edge Bad Order,EBO,true,2147483648", typeof(OverflowException))]
    [TestCase("US,Edge Bad Order,EBO,true,-2147483649", typeof(OverflowException))]
    public async Task ImportStatesThrowsForUnparsableValue(string line, Type exceptionType)
    {
        await RunAndRestoreAsync(async () =>
        {
            var before = (await _stateProvinceService.GetStateProvincesAsync(true)).Count;

            Assert.ThrowsAsync(exceptionType, () => _importManager.ImportStatesFromTxtAsync(ToStream(line)));

            (await _stateProvinceService.GetStateProvincesAsync(true)).Count.Should().Be(before);
        });
    }

    [TestCase(" TRUE ", "2147483647", true, int.MaxValue)]
    [TestCase("False", "-2147483648", false, int.MinValue)]
    [TestCase("true", "0", true, 0)]
    [TestCase("FALSE", " 007 ", false, 7)]
    public async Task ImportStatesParsesBoundaryValues(string published, string displayOrder, bool expectedPublished, int expectedDisplayOrder)
    {
        await RunAndRestoreAsync(async () =>
        {
            var (count, created) = await ImportStatesAsync(ToStream($"US,Edge Boundary,EB,{published},{displayOrder}"));

            count.Should().Be(1);
            created.Select(Project).Should().Equal((_country.Id, "Edge Boundary", "EB", expectedPublished, expectedDisplayOrder));
        });
    }

    [Test]
    public async Task ImportStatesKeepsLastValuesForRepeatedLines()
    {
        await RunAndRestoreAsync(async () =>
        {
            var (count, created) = await ImportStatesAsync(ToStream("US,Edge Repeat,ER1,true,1\nUS,EDGE REPEAT,ER2,false,2\n"));

            count.Should().Be(2);
            created.Select(Project).Should().Equal((_country.Id, "Edge Repeat", "ER2", false, 2));
        });
    }

    [TestCase(true, 1)]
    [TestCase(false, 0)]
    public async Task ImportStatesWritesActivityLogOnlyWhenRequested(bool writeLog, int expectedEntries)
    {
        await RunAndRestoreAsync(async () =>
        {
            var existingIds = (await GetActivitiesAsync("ImportStates")).Select(activity => activity.Id).ToHashSet();

            await _importManager.ImportStatesFromTxtAsync(ToStream("US,Edge Logged,ELG,true,1\nZZ,Edge Skipped,ESK,true,1\n"), writeLog);

            var comments = (await GetActivitiesAsync("ImportStates"))
                .Where(activity => !existingIds.Contains(activity.Id))
                .Select(activity => activity.Comment)
                .ToList();
            comments.Should().HaveCount(expectedEntries);
            comments.Should().AllBe("1 states and provinces were imported");
        });
    }

    [Test]
    public async Task ImportStatesReadsLinesAcrossReaderBufferBoundaries()
    {
        var names = Enumerable.Range(1, 200).Select(index => $"Edge Buffer Boundary {index:D3}").ToList();

        await RunAndRestoreAsync(async () =>
        {
            var (count, created) = await ImportStatesAsync(ToStream(string.Join("\r\n", names.Select(name => $"US,{name},EBB,true,1"))));

            count.Should().Be(200);
            created.Select(state => state.Name).Should().Equal(names);
        });
    }

    #endregion
}