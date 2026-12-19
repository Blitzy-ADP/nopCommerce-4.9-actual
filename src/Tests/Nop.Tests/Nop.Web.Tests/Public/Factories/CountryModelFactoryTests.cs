using FluentAssertions;
using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Localization;
using Nop.Data;
using Nop.Services.Directory;
using Nop.Services.Localization;
using Nop.Web.Factories;
using NUnit.Framework;

namespace Nop.Tests.Nop.Web.Tests.Public.Factories;

public class CountryModelFactoryTests : WebTest
{
    private ICountryModelFactory _countryModelFactory;
    private ILocalizationService _localizationService;
    private int _countryId;
    private int _invalidCountryId;
    private int _countryWithoutStatesId;

    [OneTimeSetUp]
    public void SetUp()
    {
        _countryModelFactory = GetService<ICountryModelFactory>();
        _localizationService = GetService<ILocalizationService>();

        _countryId = 41; //Canada
        _countryWithoutStatesId = 3; //Albania
        _invalidCountryId = 0;
    }

    [Test]
    public async Task CanGetStatesByValidCountryId()
    {
        var models = await _countryModelFactory.GetStatesByCountryIdAsync(_countryId, false);
        models.Should().NotBeNullOrEmpty();
        models.Count.Should().BeGreaterThan(1);

        models = await _countryModelFactory.GetStatesByCountryIdAsync(_countryWithoutStatesId, false);
        models.Should().NotBeNullOrEmpty();
        models.Count.Should().Be(1);
    }

    [Test]
    public async Task CanGetStatesByInvalidCountryIdWithoutSelectState()
    {
        var models = await _countryModelFactory.GetStatesByCountryIdAsync(_invalidCountryId, false);
        models.Should().NotBeNullOrEmpty();

        var result = await models.AnyAwaitAsync(
            async m => m.name == await _localizationService.GetResourceAsync("Address.Other")
        );
        result.Should().BeTrue();
    }

    [Test]
    public async Task CanGetStatesByInvalidCountryIdWithSelectState()
    {
        var models = await _countryModelFactory.GetStatesByCountryIdAsync(_invalidCountryId, true);
        models.Should().NotBeNullOrEmpty();

        var result = await models.AnyAwaitAsync(
            async m => m.name == await _localizationService.GetResourceAsync("Address.SelectState")
        );
        result.Should().BeTrue();
    }

    [Test]
    public async Task CanGetStatesByCountryIdWithoutSelectState()
    {
        var models = await _countryModelFactory.GetStatesByCountryIdAsync(_countryId, false);

        var result = await models.AllAwaitAsync(
            async m => m.name != await _localizationService.GetResourceAsync("Address.SelectState")
        );
        result.Should().BeTrue();
    }

    [Test]
    public async Task CanGetStatesByCountryIdWithSelectState()
    {
        var models = await _countryModelFactory.GetStatesByCountryIdAsync(_countryId, true);

        var result = await models.AnyAwaitAsync(
            async m => m.name == await _localizationService.GetResourceAsync("Address.SelectState")
        );
        result.Should().BeTrue();
    }

    [TestCase(0, true, "address.selectstate")]
    [TestCase(0, false, "address.other")]
    [TestCase(int.MaxValue, true, "address.selectstate")]
    [TestCase(int.MaxValue, false, "address.other")]
    public async Task ShouldReturnOnlyPlaceholderStateWithoutCountry(int countryId, bool addSelectStateItem, string resourceName)
    {
        var languageId = await GetWorkingLanguageIdAsync();

        try
        {
            var models = await _countryModelFactory.GetStatesByCountryIdAsync(countryId, addSelectStateItem);

            models.Select(model => model.id).Should().Equal(0);
            models.Select(model => model.name).Should().Equal(await GetInstalledResourceValueAsync(resourceName, languageId));
        }
        finally
        {
            await GetService<IStaticCacheManager>().RemoveAsync(NopDirectoryDefaults.StateProvincesByCountryCacheKey, 0, languageId, false);
        }
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task ShouldReturnOnlyOtherStateForCountryWithoutStates(bool addSelectStateItem)
    {
        var languageId = await GetWorkingLanguageIdAsync();
        var country = await InsertCountryAsync("Country without states");

        try
        {
            var models = await _countryModelFactory.GetStatesByCountryIdAsync(country.Id, addSelectStateItem);

            models.Select(model => model.id).Should().Equal(0);
            models.Select(model => model.name).Should().Equal(await GetInstalledResourceValueAsync("address.other", languageId));
        }
        finally
        {
            await DeleteCountryAsync(country);
            await GetService<IStaticCacheManager>().RemoveAsync(NopDirectoryDefaults.StateProvincesByCountryCacheKey, country.Id, languageId, false);
        }
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task ShouldReturnStatesInStateProvinceServiceOrder(bool addSelectStateItem)
    {
        var languageId = await GetWorkingLanguageIdAsync();
        var stateProvinceService = GetService<IStateProvinceService>();
        var country = await InsertCountryAsync("Country with ordered states");

        try
        {
            foreach (var (name, displayOrder) in new[] { ("Delta", 2), ("Bravo", 1), ("Charlie", 2), ("Alpha", 3) })
                await stateProvinceService.InsertStateProvinceAsync(new StateProvince
                {
                    CountryId = country.Id,
                    Name = name,
                    DisplayOrder = displayOrder,
                    Published = true
                });

            var models = await _countryModelFactory.GetStatesByCountryIdAsync(country.Id, addSelectStateItem);
            var stateProvinces = await stateProvinceService.GetStateProvincesByCountryIdAsync(country.Id, languageId);

            models.Select(model => model.id).Should()
                .Equal(Enumerable.Repeat(0, addSelectStateItem ? 1 : 0).Concat(stateProvinces.Select(stateProvince => stateProvince.Id)));
            models.Skip(addSelectStateItem ? 1 : 0).Select(model => model.name).Should().Equal("Bravo", "Charlie", "Delta", "Alpha");
        }
        finally
        {
            await DeleteCountryAsync(country);
            await GetService<IStaticCacheManager>().RemoveAsync(NopDirectoryDefaults.StateProvincesByCountryCacheKey, country.Id, languageId, false);
        }
    }

    private static async Task<int> GetWorkingLanguageIdAsync()
    {
        return (await GetService<IWorkContext>().GetWorkingLanguageAsync()).Id;
    }

    private static async Task<string> GetInstalledResourceValueAsync(string resourceName, int languageId)
    {
        return await GetService<IRepository<LocaleStringResource>>().Table
            .Where(resource => resource.LanguageId == languageId && resource.ResourceName == resourceName)
            .Select(resource => resource.ResourceValue)
            .SingleAsync();
    }

    internal static async Task<Country> InsertCountryAsync(string name)
    {
        var country = new Country { Name = name };
        await GetService<ICountryService>().InsertCountryAsync(country);

        return country;
    }

    internal static async Task DeleteCountryAsync(Country country)
    {
        var stateProvinceRepository = GetService<IRepository<StateProvince>>();
        var stateProvinces = await stateProvinceRepository.Table.Where(stateProvince => stateProvince.CountryId == country.Id).ToListAsync();

        await stateProvinceRepository.DeleteAsync(stateProvinces);
        await GetService<ICountryService>().DeleteCountryAsync(country);
    }
}
