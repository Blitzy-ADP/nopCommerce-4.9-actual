using System.Linq.Expressions;
using FluentAssertions;
using Moq;
using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Localization;
using Nop.Data;
using Nop.Services.Common;
using Nop.Services.Directory;
using Nop.Services.Localization;
using Nop.Services.Stores;
using NUnit.Framework;

namespace Nop.Tests.Nop.Services.Tests.Directory;

[TestFixture]
public class CountryServiceTests : BaseNopTest
{
    private const int TIED_DISPLAY_ORDER = 10000;

    private static readonly Expression<Func<ILocalizationService, Task<string>>> _getLocalizedCountryName = service =>
        service.GetLocalizedAsync(It.IsAny<Country>(), It.IsAny<Expression<Func<Country, string>>>(), It.IsAny<int?>(), It.IsAny<bool>(), It.IsAny<bool>());

    private ICountryService _countryService;
    private ILanguageService _languageService;
    private ILocalizedEntityService _localizedEntityService;
    private IStaticCacheManager _staticCacheManager;
    private List<Country> _countries;
    private HashSet<int> _localizedLanguageIds;
    private Language _language;

    [OneTimeSetUp]
    public void SetUp()
    {
        _countryService = GetService<ICountryService>();
        _languageService = GetService<ILanguageService>();
        _localizedEntityService = GetService<ILocalizedEntityService>();
        _staticCacheManager = GetService<IStaticCacheManager>();
        _countries = new List<Country>();
        _localizedLanguageIds = new HashSet<int>();
    }

    [TestCase("Test")]
    [TestCase("English")]
    [TestCase("None")]
    public async Task GetAllCountriesAsyncShouldBreakDisplayOrderTiesByNameInRequestedLanguage(string requestedLanguage)
    {
        try
        {
            var englishLanguageId = (await _languageService.GetAllLanguagesAsync())
                .First(language => language.LanguageCulture == NopCommonDefaults.DefaultLanguageCulture).Id;
            var testLanguage = await InsertLanguageAsync();
            var (first, second, third) = await InsertTiedCountriesAsync();
            await SaveLocalizedNamesAsync(GetReversedLocalizedNames(first, second, third));
            await SaveLocalizedNamesAsync(new Dictionary<int, string>
            {
                [first.Id] = "Edge Land 2",
                [second.Id] = "Edge Land 3",
                [third.Id] = "Edge Land 1"
            }, englishLanguageId);

            var countries = await _countryService.GetAllCountriesAsync(requestedLanguage switch
            {
                "Test" => testLanguage.Id,
                "English" => englishLanguageId,
                _ => 0
            });

            GetTestCountryIds(countries).Should().Equal(requestedLanguage switch
            {
                "Test" => new[] { third.Id, second.Id, first.Id },
                "English" => new[] { third.Id, first.Id, second.Id },
                _ => new[] { first.Id, second.Id, third.Id }
            });
        }
        finally
        {
            await CleanUpAsync();
        }
    }

    [Test]
    public async Task GetAllCountriesAsyncShouldSkipLocalizedOrderingForLanguageZero()
    {
        try
        {
            var (first, second, third) = await InsertTiedCountriesAsync();
            var localizedNames = GetReversedLocalizedNames(first, second, third);
            var localizationService = CreateLocalizationService(country =>
                Task.FromResult(localizedNames.GetValueOrDefault(country.Id, country.Name)));

            var countries = await CreateCountryService(localizationService.Object).GetAllCountriesAsync(0);

            GetTestCountryIds(countries).Should().Equal(first.Id, second.Id, third.Id);
            localizationService.Verify(_getLocalizedCountryName, Times.Never());
        }
        finally
        {
            await CleanUpAsync();
        }
    }

    [Test]
    public async Task GetAllCountriesAsyncShouldOrderByDisplayOrderBeforeName()
    {
        try
        {
            var testLanguage = await InsertLanguageAsync();
            var later = await InsertCountryAsync("Edge Country A", TIED_DISPLAY_ORDER + 1);
            var earlier = await InsertCountryAsync("Edge Country B", TIED_DISPLAY_ORDER);
            await SaveLocalizedNamesAsync(new Dictionary<int, string>
            {
                [later.Id] = "Edge Land 1",
                [earlier.Id] = "Edge Land 2"
            });

            var countries = await _countryService.GetAllCountriesAsync(testLanguage.Id);

            GetTestCountryIds(countries).Should().Equal(earlier.Id, later.Id);
        }
        finally
        {
            await CleanUpAsync();
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task GetAllCountriesAsyncShouldReturnUnpublishedCountryOnlyWhenShowHidden(bool showHidden)
    {
        try
        {
            var published = await InsertCountryAsync("Edge Country A", TIED_DISPLAY_ORDER);
            var unpublished = await InsertCountryAsync("Edge Country B", TIED_DISPLAY_ORDER, published: false);

            var countries = await _countryService.GetAllCountriesAsync(showHidden: showHidden);

            GetTestCountryIds(countries).Should().Equal(showHidden
                ? new[] { published.Id, unpublished.Id }
                : new[] { published.Id });
        }
        finally
        {
            await CleanUpAsync();
        }
    }

    [Test]
    public async Task GetAllCountriesForBillingAsyncShouldExcludeCountriesNotAllowingBilling()
    {
        try
        {
            var testLanguage = await InsertLanguageAsync();
            var (_, noShipping, unrestricted) = await InsertRestrictedCountriesAsync();

            var countries = await _countryService.GetAllCountriesForBillingAsync(testLanguage.Id);

            GetTestCountryIds(countries).Should().Equal(unrestricted.Id, noShipping.Id);
        }
        finally
        {
            await CleanUpAsync();
        }
    }

    [Test]
    public async Task GetAllCountriesForShippingAsyncShouldExcludeCountriesNotAllowingShipping()
    {
        try
        {
            var testLanguage = await InsertLanguageAsync();
            var (noBilling, _, unrestricted) = await InsertRestrictedCountriesAsync();

            var countries = await _countryService.GetAllCountriesForShippingAsync(testLanguage.Id);

            GetTestCountryIds(countries).Should().Equal(unrestricted.Id, noBilling.Id);
        }
        finally
        {
            await CleanUpAsync();
        }
    }

    [TestCase(null)]
    [TestCase(new int[0])]
    public async Task GetCountriesByIdsAsyncShouldReturnEmptyListForNoIds(int[] countryIds)
    {
        var countries = await _countryService.GetCountriesByIdsAsync(countryIds);

        countries.Should().NotBeNull().And.BeEmpty();
    }

    [Test]
    public async Task GetCountriesByIdsAsyncShouldReturnEntryPerRequestedIdInRequestedOrder()
    {
        try
        {
            var first = await InsertCountryAsync("Edge Country A", TIED_DISPLAY_ORDER);
            var second = await InsertCountryAsync("Edge Country B", TIED_DISPLAY_ORDER);

            var countries = await _countryService.GetCountriesByIdsAsync(new[] { second.Id, first.Id, second.Id });

            countries.Select(country => country.Id).Should().Equal(second.Id, first.Id, second.Id);
        }
        finally
        {
            await CleanUpAsync();
        }
    }

    [Test]
    public async Task GetCountriesByIdsAsyncShouldSkipUnknownIds()
    {
        try
        {
            var known = await InsertCountryAsync("Edge Country A", TIED_DISPLAY_ORDER);

            var countries = await _countryService.GetCountriesByIdsAsync(new[] { int.MaxValue, known.Id, -1, 0 });

            countries.Select(country => country.Id).Should().Equal(known.Id);
        }
        finally
        {
            await CleanUpAsync();
        }
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    [TestCase("ZZ")]
    public async Task GetCountryByTwoLetterIsoCodeAsyncShouldReturnNullForUnmatchedCode(string twoLetterIsoCode)
    {
        var country = await _countryService.GetCountryByTwoLetterIsoCodeAsync(twoLetterIsoCode);

        country.Should().BeNull();
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("ZZZ")]
    public async Task GetCountryByThreeLetterIsoCodeAsyncShouldReturnNullForUnmatchedCode(string threeLetterIsoCode)
    {
        var country = await _countryService.GetCountryByThreeLetterIsoCodeAsync(threeLetterIsoCode);

        country.Should().BeNull();
    }

    [Test]
    public async Task GetCountryByIsoCodeShouldNotNormalizeLowerCaseCodeUnderCaseSensitiveSqliteCollation()
    {
        try
        {
            var byTwoLetterCode = await _countryService.GetCountryByTwoLetterIsoCodeAsync("US");
            var byThreeLetterCode = await _countryService.GetCountryByThreeLetterIsoCodeAsync("USA");

            byTwoLetterCode.Should().NotBeNull();
            (byThreeLetterCode?.Id).Should().Be(byTwoLetterCode.Id);
            (await _countryService.GetCountryByTwoLetterIsoCodeAsync("us")).Should().BeNull();
            (await _countryService.GetCountryByThreeLetterIsoCodeAsync("usa")).Should().BeNull();
        }
        finally
        {
            await CleanUpAsync();
        }
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(int.MaxValue)]
    public async Task GetCountryByIdAsyncShouldReturnNullForMissingId(int countryId)
    {
        var country = await _countryService.GetCountryByIdAsync(countryId);

        country.Should().BeNull();
    }

    [Test]
    public async Task GetCountryByAddressAsyncShouldReturnNullForNullAddress()
    {
        var country = await _countryService.GetCountryByAddressAsync(null);

        country.Should().BeNull();
    }

    [TestCase(null)]
    [TestCase(0)]
    public async Task GetCountryByAddressAsyncShouldReturnNullForAddressWithoutCountry(int? countryId)
    {
        var country = await _countryService.GetCountryByAddressAsync(new Address { CountryId = countryId });

        country.Should().BeNull();
    }

    [Test]
    public async Task GetAllCountriesAsyncShouldOrderTiesByLocalizedNameWhenLookupCompletesAsynchronously()
    {
        try
        {
            var testLanguage = await InsertLanguageAsync();
            var (first, second, third) = await InsertTiedCountriesAsync();
            var localizedNames = GetReversedLocalizedNames(first, second, third);
            var lookup = new PendingLookup();
            var countryService = CreateCountryService(CreateLocalizationService(country =>
                lookup.GetAsync(() => localizedNames.GetValueOrDefault(country.Id, country.Name))).Object);

            var countries = await lookup.RunAsync(() => countryService.GetAllCountriesAsync(testLanguage.Id));

            GetTestCountryIds(countries).Should().Equal(third.Id, second.Id, first.Id);
            lookup.HandedOffWhilePending.Should().BeTrue();
        }
        finally
        {
            await CleanUpAsync();
        }
    }

    [Test]
    public async Task GetAllCountriesAsyncShouldSurfaceLookupFailureWhenLookupFaultsAsynchronously()
    {
        try
        {
            var testLanguage = await InsertLanguageAsync();
            await InsertTiedCountriesAsync();
            var lookup = new PendingLookup(new InvalidDataException());
            var countryService = CreateCountryService(CreateLocalizationService(country => lookup.GetAsync(() => country.Name)).Object);

            await countryService.Awaiting(service => lookup.RunAsync(() => service.GetAllCountriesAsync(testLanguage.Id)))
                .Should().ThrowAsync<InvalidDataException>();
            lookup.HandedOffWhilePending.Should().BeTrue();
        }
        finally
        {
            await CleanUpAsync();
        }
    }

    private static Mock<ILocalizationService> CreateLocalizationService(Func<Country, Task<string>> getLocalizedName)
    {
        var localizationService = new Mock<ILocalizationService>();
        localizationService
            .Setup(_getLocalizedCountryName)
            .Returns((Country country, Expression<Func<Country, string>> _, int? _, bool _, bool _) => getLocalizedName(country));

        return localizationService;
    }

    private static Dictionary<int, string> GetReversedLocalizedNames(params Country[] countries)
    {
        return countries.ToDictionary(country => country.Id,
            country => $"Edge Land {countries.Length - Array.IndexOf(countries, country)}");
    }

    private CountryService CreateCountryService(ILocalizationService localizationService)
    {
        return new CountryService(_staticCacheManager, localizationService, GetService<IRepository<Country>>(),
            GetService<IStoreContext>(), GetService<IStoreMappingService>());
    }

    private int[] GetTestCountryIds(IEnumerable<Country> countries)
    {
        return countries
            .Where(country => _countries.Any(testCountry => testCountry.Id == country.Id))
            .Select(country => country.Id)
            .ToArray();
    }

    private async Task<Country> InsertCountryAsync(string name, int displayOrder, bool published = true,
        bool allowsBilling = true, bool allowsShipping = true)
    {
        var country = new Country
        {
            Name = name,
            DisplayOrder = displayOrder,
            Published = published,
            AllowsBilling = allowsBilling,
            AllowsShipping = allowsShipping
        };

        await _countryService.InsertCountryAsync(country);
        _countries.Add(country);

        return country;
    }

    private async Task<(Country First, Country Second, Country Third)> InsertTiedCountriesAsync()
    {
        return (await InsertCountryAsync("Edge Country A", TIED_DISPLAY_ORDER),
            await InsertCountryAsync("Edge Country B", TIED_DISPLAY_ORDER),
            await InsertCountryAsync("Edge Country C", TIED_DISPLAY_ORDER));
    }

    private async Task<(Country NoBilling, Country NoShipping, Country Unrestricted)> InsertRestrictedCountriesAsync()
    {
        var noBilling = await InsertCountryAsync("Edge Country A", TIED_DISPLAY_ORDER, allowsBilling: false);
        var noShipping = await InsertCountryAsync("Edge Country B", TIED_DISPLAY_ORDER, allowsShipping: false);
        var unrestricted = await InsertCountryAsync("Edge Country C", TIED_DISPLAY_ORDER);
        await SaveLocalizedNamesAsync(GetReversedLocalizedNames(noBilling, noShipping, unrestricted));

        return (noBilling, noShipping, unrestricted);
    }

    private async Task<Language> InsertLanguageAsync()
    {
        _language = new Language
        {
            Name = "Edge test language",
            LanguageCulture = "en-GB",
            Published = true,
            DisplayOrder = int.MaxValue
        };

        await _languageService.InsertLanguageAsync(_language);

        return _language;
    }

    private async Task SaveLocalizedNamesAsync(IReadOnlyDictionary<int, string> localizedNames, int? languageId = null)
    {
        var localizedLanguageId = languageId ?? _language.Id;
        _localizedLanguageIds.Add(localizedLanguageId);

        foreach (var country in _countries.Where(country => localizedNames.ContainsKey(country.Id)))
            await _localizedEntityService.SaveLocalizedValueAsync(country, c => c.Name, localizedNames[country.Id], localizedLanguageId);
    }

    private async Task CleanUpAsync()
    {
        foreach (var country in _countries)
        {
            foreach (var languageId in _localizedLanguageIds)
                await _localizedEntityService.SaveLocalizedValueAsync(country, c => c.Name, string.Empty, languageId);

            await _countryService.DeleteCountryAsync(country);
        }

        _countries.Clear();
        _localizedLanguageIds.Clear();

        if (_language != null)
            await _languageService.DeleteLanguageAsync(_language);

        _language = null;

        await _staticCacheManager.RemoveByPrefixAsync(NopEntityCacheDefaults<Country>.Prefix);
        await _staticCacheManager.RemoveByPrefixAsync(NopEntityCacheDefaults<LocalizedProperty>.Prefix);
    }

    internal sealed class PendingLookup
    {
        private readonly Exception _fault;
        private readonly TaskCompletionSource _gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskScheduler _scheduler = new ConcurrentExclusiveSchedulerPair().ExclusiveScheduler;
        private int _lookups;

        public PendingLookup(Exception fault = null)
        {
            _fault = fault;
        }

        public bool HandedOffWhilePending { get; private set; }

        public Task<T> RunAsync<T>(Func<Task<T>> serviceCall)
        {
            return Task.Factory.StartNew(serviceCall, CancellationToken.None, TaskCreationOptions.None, _scheduler).Unwrap();
        }

        public async Task<string> GetAsync(Func<string> getName)
        {
            if (Interlocked.Increment(ref _lookups) == 1)
            {
                HandedOffWhilePending = TaskScheduler.Current == _scheduler;
                _ = Task.Factory.StartNew(Complete, CancellationToken.None, TaskCreationOptions.None, _scheduler);
            }

            await _gate.Task;

            return getName();
        }

        private void Complete()
        {
            if (_fault == null)
                _gate.SetResult();
            else
                _gate.SetException(_fault);
        }
    }
}