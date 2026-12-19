using System.Linq.Expressions;
using FluentAssertions;
using Moq;
using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Common;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Localization;
using Nop.Data;
using Nop.Services.Directory;
using Nop.Services.Localization;
using Nop.Tests.Nop.Web.Tests.Public.Factories;
using NUnit.Framework;

namespace Nop.Tests.Nop.Services.Tests.Directory;

[TestFixture]
public class StateProvinceServiceTests : BaseNopTest
{
    private ILanguageService _languageService;
    private ILocalizedEntityService _localizedEntityService;
    private IStateProvinceService _stateProvinceService;
    private IRepository<StateProvince> _stateProvinceRepository;
    private IStaticCacheManager _staticCacheManager;
    private int _englishLanguageId;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        _languageService = GetService<ILanguageService>();
        _localizedEntityService = GetService<ILocalizedEntityService>();
        _stateProvinceService = GetService<IStateProvinceService>();
        _stateProvinceRepository = GetService<IRepository<StateProvince>>();
        _staticCacheManager = GetService<IStaticCacheManager>();
        _englishLanguageId = (await GetService<IWorkContext>().GetWorkingLanguageAsync()).Id;
    }

    [TestCase(0, false)]
    [TestCase(0, true)]
    [TestCase(int.MaxValue, false)]
    [TestCase(int.MaxValue, true)]
    public async Task ShouldReturnNoStateProvincesForMissingCountry(int countryId, bool sortByLocalizedName)
    {
        var languageId = sortByLocalizedName ? _englishLanguageId : 0;

        try
        {
            var stateProvinces = await _stateProvinceService.GetStateProvincesByCountryIdAsync(countryId, languageId);

            stateProvinces.Should().BeEmpty();
        }
        finally
        {
            await _staticCacheManager.RemoveAsync(NopDirectoryDefaults.StateProvincesByCountryCacheKey, countryId, languageId, false);
        }
    }

    [TestCase("Test", "Zulu", "Charlie", "Bravo", "Alpha")]
    [TestCase("English", "Zulu", "Bravo", "Charlie", "Alpha")]
    [TestCase("None", "Zulu", "Alpha", "Bravo", "Charlie")]
    public async Task ShouldBreakDisplayOrderTiesByNameInRequestedLanguage(string language, params string[] expectedNames)
    {
        var testLanguage = new Language
        {
            Name = "State order test language",
            LanguageCulture = "de-DE",
            UniqueSeoCode = "qz",
            Published = true,
            DisplayOrder = 100
        };
        Country country = null;
        var languageId = 0;

        try
        {
            await _languageService.InsertLanguageAsync(testLanguage);
            country = await CountryModelFactoryTests.InsertCountryAsync("State order test country");
            languageId = language switch
            {
                "Test" => testLanguage.Id,
                "English" => _englishLanguageId,
                _ => 0
            };

            var zulu = await InsertStateProvinceAsync(country, "Zulu", 1);
            var alpha = await InsertStateProvinceAsync(country, "Alpha", 2);
            var bravo = await InsertStateProvinceAsync(country, "Bravo", 2);
            var charlie = await InsertStateProvinceAsync(country, "Charlie", 2);

            await SaveLocalizedNamesAsync(testLanguage.Id, (zulu, "Yak"), (alpha, "Uno"), (bravo, "Tres"), (charlie, "Dos"));
            await SaveLocalizedNamesAsync(_englishLanguageId, (zulu, "Xenon"), (alpha, "Mango"), (bravo, "Kiwi"), (charlie, "Lime"));

            var stateProvinces = await _stateProvinceService.GetStateProvincesByCountryIdAsync(country.Id, languageId);

            stateProvinces.Select(stateProvince => stateProvince.Name).Should().Equal(expectedNames);
        }
        finally
        {
            if (country != null)
            {
                await RemoveLocalizedNamesAsync(country, testLanguage.Id, _englishLanguageId);
                await CountryModelFactoryTests.DeleteCountryAsync(country);
                await _staticCacheManager.RemoveAsync(NopDirectoryDefaults.StateProvincesByCountryCacheKey, country.Id, languageId, false);
            }

            if (testLanguage.Id > 0)
                await _languageService.DeleteLanguageAsync(testLanguage);
        }
    }

    [TestCase(false, "Visible")]
    [TestCase(true, "Hidden", "Visible")]
    public async Task ShouldFilterUnpublishedStateProvincesByCountry(bool showHidden, params string[] expectedNames)
    {
        var country = await CountryModelFactoryTests.InsertCountryAsync("Hidden state test country");

        try
        {
            await InsertStateProvinceAsync(country, "Visible", 2);
            await InsertStateProvinceAsync(country, "Hidden", 1, false);

            await _stateProvinceService.GetStateProvincesByCountryIdAsync(country.Id, showHidden: !showHidden);
            var stateProvinces = await _stateProvinceService.GetStateProvincesByCountryIdAsync(country.Id, showHidden: showHidden);

            stateProvinces.Select(stateProvince => stateProvince.Name).Should().Equal(expectedNames);
        }
        finally
        {
            await CountryModelFactoryTests.DeleteCountryAsync(country);
            await _staticCacheManager.RemoveAsync(NopDirectoryDefaults.StateProvincesByCountryCacheKey, country.Id, 0, false);
            await _staticCacheManager.RemoveAsync(NopDirectoryDefaults.StateProvincesByCountryCacheKey, country.Id, 0, true);
        }
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("Q9")]
    public async Task ShouldReturnNullForMissingStateProvinceAbbreviation(string abbreviation)
    {
        var stateProvince = await _stateProvinceService.GetStateProvinceByAbbreviationAsync(abbreviation);

        stateProvince.Should().BeNull();
    }

    [Test]
    public async Task ShouldNotResolveLowerCaseStateProvinceAbbreviationUnderCaseSensitiveSqliteCollation()
    {
        var country = await CountryModelFactoryTests.InsertCountryAsync("Abbreviation case test country");

        try
        {
            var stateProvince = await InsertStateProvinceAsync(country, "Case test state", 1, abbreviation: "QK");

            (await _stateProvinceService.GetStateProvinceByAbbreviationAsync("QK", country.Id))
                .Should().Match<StateProvince>(resolved => resolved.Id == stateProvince.Id);
            (await _stateProvinceService.GetStateProvinceByAbbreviationAsync("qk", country.Id)).Should().BeNull();
        }
        finally
        {
            await CountryModelFactoryTests.DeleteCountryAsync(country);
            await _staticCacheManager.RemoveAsync(NopDirectoryDefaults.StateProvincesByAbbreviationCacheKey, "QK", country.Id);
        }
    }

    [Test]
    public async Task ShouldResolveSharedStateProvinceAbbreviationByCountry()
    {
        Country firstCountry = null;
        Country secondCountry = null;

        try
        {
            firstCountry = await CountryModelFactoryTests.InsertCountryAsync("First abbreviation test country");
            secondCountry = await CountryModelFactoryTests.InsertCountryAsync("Second abbreviation test country");
            var firstStateProvince = await InsertStateProvinceAsync(firstCountry, "First shared state", 1, abbreviation: "QS");
            var secondStateProvince = await InsertStateProvinceAsync(secondCountry, "Second shared state", 1, abbreviation: "QS");

            (await _stateProvinceService.GetStateProvinceByAbbreviationAsync("QS", firstCountry.Id))
                .Should().Match<StateProvince>(resolved => resolved.Id == firstStateProvince.Id);
            (await _stateProvinceService.GetStateProvinceByAbbreviationAsync("QS", secondCountry.Id))
                .Should().Match<StateProvince>(resolved => resolved.Id == secondStateProvince.Id);
        }
        finally
        {
            if (firstCountry != null)
            {
                await CountryModelFactoryTests.DeleteCountryAsync(firstCountry);
                await _staticCacheManager.RemoveAsync(NopDirectoryDefaults.StateProvincesByAbbreviationCacheKey, "QS", firstCountry.Id);
            }

            if (secondCountry != null)
            {
                await CountryModelFactoryTests.DeleteCountryAsync(secondCountry);
                await _staticCacheManager.RemoveAsync(NopDirectoryDefaults.StateProvincesByAbbreviationCacheKey, "QS", secondCountry.Id);
            }
        }
    }

    [Test]
    public async Task ShouldResolveSharedStateProvinceAbbreviationWithoutCountry()
    {
        Country firstCountry = null;
        Country secondCountry = null;

        try
        {
            firstCountry = await CountryModelFactoryTests.InsertCountryAsync("First abbreviation test country");
            secondCountry = await CountryModelFactoryTests.InsertCountryAsync("Second abbreviation test country");
            var firstStateProvince = await InsertStateProvinceAsync(firstCountry, "First shared state", 1, abbreviation: "QS");
            var secondStateProvince = await InsertStateProvinceAsync(secondCountry, "Second shared state", 1, abbreviation: "QS");

            (await _stateProvinceService.GetStateProvinceByAbbreviationAsync("QS"))
                .Should().Match<StateProvince>(resolved => resolved.Id == firstStateProvince.Id || resolved.Id == secondStateProvince.Id);
        }
        finally
        {
            if (firstCountry != null)
                await CountryModelFactoryTests.DeleteCountryAsync(firstCountry);

            if (secondCountry != null)
                await CountryModelFactoryTests.DeleteCountryAsync(secondCountry);

            await _staticCacheManager.RemoveAsync(NopDirectoryDefaults.StateProvincesByAbbreviationCacheKey, "QS", 0);
        }
    }

    [TestCase(false, "Visible")]
    [TestCase(true, "Hidden", "Visible")]
    public async Task ShouldFilterUnpublishedStateProvincesFromAllStateProvinces(bool showHidden, params string[] expectedNames)
    {
        var country = await CountryModelFactoryTests.InsertCountryAsync("All states test country");

        try
        {
            await InsertStateProvinceAsync(country, "Visible", 2);
            await InsertStateProvinceAsync(country, "Hidden", 1, false);

            var stateProvinces = await _stateProvinceService.GetStateProvincesAsync(showHidden);

            stateProvinces.Select(stateProvince => stateProvince.CountryId).Should().BeInAscendingOrder();
            stateProvinces.Where(stateProvince => stateProvince.CountryId == country.Id)
                .Select(stateProvince => stateProvince.Name).Should().Equal(expectedNames);
        }
        finally
        {
            await CountryModelFactoryTests.DeleteCountryAsync(country);
            await _staticCacheManager.RemoveAsync(NopDirectoryDefaults.StateProvincesAllCacheKey, showHidden);
        }
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(int.MaxValue)]
    public async Task ShouldReturnNullForMissingStateProvinceId(int stateProvinceId)
    {
        var stateProvince = await _stateProvinceService.GetStateProvinceByIdAsync(stateProvinceId);

        stateProvince.Should().BeNull();
    }

    [Test]
    public async Task ShouldReturnNullStateProvinceForNullAddress()
    {
        var stateProvince = await _stateProvinceService.GetStateProvinceByAddressAsync(null);

        stateProvince.Should().BeNull();
    }

    [TestCase(null)]
    [TestCase(0)]
    public async Task ShouldReturnNullStateProvinceForAddressWithoutState(int? stateProvinceId)
    {
        var stateProvince = await _stateProvinceService.GetStateProvinceByAddressAsync(new Address { StateProvinceId = stateProvinceId });

        stateProvince.Should().BeNull();
    }

    [TestCase(1, 1, 1, "Bravo", "Charlie", "Alpha")]
    [TestCase(1, 3, 2, "Alpha", "Charlie", "Bravo")]
    public async Task ShouldSortStateProvincesWhenLocalizedNameCompletesAsynchronously(int alphaDisplayOrder, int bravoDisplayOrder, int charlieDisplayOrder, params string[] expectedNames)
    {
        var localizedNames = new Dictionary<string, string> { ["Alpha"] = "Zeta", ["Bravo"] = "Echo", ["Charlie"] = "Mike" };
        var lookup = new CountryServiceTests.PendingLookup();
        var stateProvinceService = CreateStateProvinceService(stateProvince => lookup.GetAsync(() => localizedNames[stateProvince.Name]));
        var country = await CountryModelFactoryTests.InsertCountryAsync("Asynchronous name test country");

        try
        {
            await InsertStateProvinceAsync(country, "Alpha", alphaDisplayOrder);
            await InsertStateProvinceAsync(country, "Bravo", bravoDisplayOrder);
            await InsertStateProvinceAsync(country, "Charlie", charlieDisplayOrder);

            var stateProvinces = await lookup.RunAsync(() => stateProvinceService.GetStateProvincesByCountryIdAsync(country.Id, _englishLanguageId));

            stateProvinces.Select(stateProvince => stateProvince.Name).Should().Equal(expectedNames);
            lookup.HandedOffWhilePending.Should().BeTrue();
        }
        finally
        {
            await CountryModelFactoryTests.DeleteCountryAsync(country);
            await _staticCacheManager.RemoveAsync(NopDirectoryDefaults.StateProvincesByCountryCacheKey, country.Id, _englishLanguageId, false);
        }
    }

    [TestCase(1, 1, 1)]
    [TestCase(1, 3, 2)]
    public async Task ShouldSurfaceLocalizedNameLookupFailureWhenSortingStateProvinces(int alphaDisplayOrder, int bravoDisplayOrder, int charlieDisplayOrder)
    {
        var lookup = new CountryServiceTests.PendingLookup(new InvalidDataException("Localized name lookup failed."));
        var stateProvinceService = CreateStateProvinceService(stateProvince => lookup.GetAsync(() => stateProvince.Name));
        var country = await CountryModelFactoryTests.InsertCountryAsync("Failing name test country");

        try
        {
            await InsertStateProvinceAsync(country, "Alpha", alphaDisplayOrder);
            await InsertStateProvinceAsync(country, "Bravo", bravoDisplayOrder);
            await InsertStateProvinceAsync(country, "Charlie", charlieDisplayOrder);

            await FluentActions.Awaiting(() => lookup.RunAsync(() => stateProvinceService.GetStateProvincesByCountryIdAsync(country.Id, _englishLanguageId)))
                .Should().ThrowExactlyAsync<InvalidDataException>();
            lookup.HandedOffWhilePending.Should().BeTrue();
        }
        finally
        {
            await CountryModelFactoryTests.DeleteCountryAsync(country);
            await _staticCacheManager.RemoveAsync(NopDirectoryDefaults.StateProvincesByCountryCacheKey, country.Id, _englishLanguageId, false);
        }
    }

    private StateProvinceService CreateStateProvinceService(Func<StateProvince, Task<string>> getLocalizedName)
    {
        var localizationService = new Mock<ILocalizationService>();
        localizationService
            .Setup(service => service.GetLocalizedAsync(It.IsAny<StateProvince>(), It.IsAny<Expression<Func<StateProvince, string>>>(),
                It.IsAny<int?>(), It.IsAny<bool>(), It.IsAny<bool>()))
            .Returns((StateProvince stateProvince, Expression<Func<StateProvince, string>> _, int? _, bool _, bool _) => getLocalizedName(stateProvince));

        return new StateProvinceService(_staticCacheManager, localizationService.Object, _stateProvinceRepository);
    }

    private async Task<StateProvince> InsertStateProvinceAsync(Country country, string name, int displayOrder, bool published = true, string abbreviation = null)
    {
        var stateProvince = new StateProvince
        {
            CountryId = country.Id,
            Name = name,
            Abbreviation = abbreviation,
            DisplayOrder = displayOrder,
            Published = published
        };
        await _stateProvinceService.InsertStateProvinceAsync(stateProvince);

        return stateProvince;
    }

    private async Task SaveLocalizedNamesAsync(int languageId, params (StateProvince StateProvince, string Name)[] localizedNames)
    {
        foreach (var (stateProvince, name) in localizedNames)
            await _localizedEntityService.SaveLocalizedValueAsync(stateProvince, sp => sp.Name, name, languageId);
    }

    private async Task RemoveLocalizedNamesAsync(Country country, params int[] localizedLanguageIds)
    {
        var stateProvinces = await _stateProvinceRepository.Table.Where(stateProvince => stateProvince.CountryId == country.Id).ToListAsync();

        foreach (var stateProvince in stateProvinces)
            foreach (var languageId in localizedLanguageIds)
                await _localizedEntityService.SaveLocalizedValueAsync(stateProvince, sp => sp.Name, string.Empty, languageId);
    }
}