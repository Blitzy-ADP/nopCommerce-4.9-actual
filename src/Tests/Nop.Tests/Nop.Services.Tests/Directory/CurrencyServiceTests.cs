using FluentAssertions;
using Moq;
using Nop.Core;
using Nop.Core.Domain.Directory;
using Nop.Data;
using Nop.Services.Directory;
using Nop.Services.Stores;
using NUnit.Framework;

namespace Nop.Tests.Nop.Services.Tests.Directory;

[TestFixture]
public class CurrencyServiceTests : ServiceTest<Currency>
{
    private ICurrencyService _currencyService;
    private IExchangeRatePluginManager _exchangeRatePluginManager;

    private Currency _currencyUsd, _currencyRur, _currencyEur;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        _currencyService = GetService<ICurrencyService>();
        _exchangeRatePluginManager = GetService<IExchangeRatePluginManager>();

        _currencyEur = await _currencyService.GetCurrencyByCodeAsync("EUR");
        _currencyUsd = await _currencyService.GetCurrencyByCodeAsync("USD");
        _currencyRur = await _currencyService.GetCurrencyByCodeAsync("RUB");
    }

    [Test]
    public async Task CanLoadExchangeRateProviders()
    {
        var providers = await _exchangeRatePluginManager.LoadAllPluginsAsync();
        providers.Should().NotBeNull();
        providers.Any().Should().BeTrue();
    }

    [Test]
    public async Task CanLoadExchangeRateProviderBySystemKeyword()
    {
        var provider = await _exchangeRatePluginManager.LoadPluginBySystemNameAsync("CurrencyExchange.TestProvider");
        provider.Should().NotBeNull();
    }

    [Test]
    public async Task CanLoadActiveExchangeRateProvider()
    {
        var provider = await _exchangeRatePluginManager.LoadPrimaryPluginAsync();
        provider.Should().NotBeNull();
    }

    [Test]
    public void CanConvertCurrency()
    {
        _currencyService.ConvertCurrency(10.1M, 1.5M).Should().Be(15.15M);
        _currencyService.ConvertCurrency(10.1M, 1).Should().Be(10.1M);
        _currencyService.ConvertCurrency(10.1M, 0).Should().Be(0);
        _currencyService.ConvertCurrency(0, 5).Should().Be(0);
    }

    [Test]
    public async Task CanConvertToPrimaryStoreCurrency()
    {
        var newCurrency = await _currencyService.ConvertToPrimaryStoreCurrencyAsync(8.686M, _currencyEur);
        newCurrency.Should().Be(10.1M);
        newCurrency = await _currencyService.ConvertToPrimaryStoreCurrencyAsync(638.825M, _currencyRur);
        newCurrency.Should().Be(10.1M);
        newCurrency = await _currencyService.ConvertToPrimaryStoreCurrencyAsync(759M, _currencyUsd);
        newCurrency.Should().Be(759M);
    }

    [Test]
    public async Task CanConvertFromPrimaryStoreCurrency()
    {
        var newCurrency = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(10.1M, _currencyEur);
        newCurrency.Should().Be(8.686M);
        newCurrency = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(10.1M, _currencyRur);
        newCurrency.Should().Be(638.825M);
        newCurrency = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(759M, _currencyUsd);
        newCurrency.Should().Be(759M);
    }

    protected override CrudData<Currency> CrudData
    {
        get
        {
            var insertItem = new Currency
            {
                Name = "Test name",
                CurrencyCode = "tn"
            };

            var updateItem = new Currency
            {
                Name = "Test name 1",
                CurrencyCode = "tn"
            };

            return new CrudData<Currency>
            {
                BaseEntity = insertItem,
                UpdatedEntity = updateItem,
                Insert = _currencyService.InsertCurrencyAsync,
                Update = _currencyService.UpdateCurrencyAsync,
                GetById = _currencyService.GetCurrencyByIdAsync,
                IsEqual = (item, other) => item.Name.Equals(other.Name),
                Delete = _currencyService.DeleteCurrencyAsync
            };
        }
    }

    [TestCase("0", "0", "0")]
    [TestCase("0", "-1.5", "0")]
    [TestCase("-10.1", "1.5", "-15.15")]
    [TestCase("-10.1", "0", "0")]
    [TestCase("-10.1", "1", "-10.1")]
    [TestCase("10.1", "-1.5", "-15.15")]
    [TestCase("1000", "0.000001", "0.001")]
    [TestCase("1", "0.0000000000000000000000000001", "0.0000000000000000000000000001")]
    [TestCase("0.01", "1000000000", "10000000")]
    [TestCase("79228162514264337593543950335", "1", "79228162514264337593543950335")]
    public void CanConvertCurrencyAtBoundaryAmountsAndRates(decimal amount, decimal exchangeRate, decimal expected)
    {
        _currencyService.ConvertCurrency(amount, exchangeRate).Should().Be(expected);
    }

    [Test]
    public void ConvertCurrencyBeyondDecimalRangeThrowsOverflowException()
    {
        _currencyService.Invoking(service => service.ConvertCurrency(decimal.MaxValue, 2M))
            .Should().ThrowExactly<OverflowException>();
    }

    [TestCase("12.3456", "EUR", "EUR", "12.3456")]
    [TestCase("-12.3456", "RUB", "RUB", "-12.3456")]
    [TestCase("0", "EUR", "RUB", "0")]
    [TestCase("8.6", "EUR", "USD", "10")]
    [TestCase("10", "USD", "EUR", "8.6")]
    [TestCase("-8.6", "EUR", "USD", "-10")]
    [TestCase("8.6", "EUR", "RUB", "632.5")]
    public async Task CanConvertCurrencyBetweenCurrencies(decimal amount, string sourceCurrencyCode, string targetCurrencyCode, decimal expected)
    {
        var sourceCurrency = await _currencyService.GetCurrencyByCodeAsync(sourceCurrencyCode);
        var targetCurrency = await _currencyService.GetCurrencyByCodeAsync(targetCurrencyCode);

        (await _currencyService.ConvertCurrencyAsync(amount, sourceCurrency, targetCurrency)).Should().Be(expected);
    }

    [TestCase("759", "USD", "759")]
    [TestCase("63.25", "RUB", "1")]
    [TestCase("-8.6", "EUR", "-10")]
    [TestCase("0", "EUR", "0")]
    public async Task CanConvertToPrimaryExchangeRateCurrency(decimal amount, string sourceCurrencyCode, decimal expected)
    {
        var sourceCurrency = await _currencyService.GetCurrencyByCodeAsync(sourceCurrencyCode);

        (await _currencyService.ConvertToPrimaryExchangeRateCurrencyAsync(amount, sourceCurrency)).Should().Be(expected);
    }

    [TestCase("759", "USD", "759")]
    [TestCase("1", "RUB", "63.25")]
    [TestCase("-10", "EUR", "-8.6")]
    [TestCase("0", "EUR", "0")]
    public async Task CanConvertFromPrimaryExchangeRateCurrency(decimal amount, string targetCurrencyCode, decimal expected)
    {
        var targetCurrency = await _currencyService.GetCurrencyByCodeAsync(targetCurrencyCode);

        (await _currencyService.ConvertFromPrimaryExchangeRateCurrencyAsync(amount, targetCurrency)).Should().Be(expected);
    }

    [TestCase("632.5", "RUB", "8.6")]
    [TestCase("10", "USD", "8.6")]
    [TestCase("8.6", "EUR", "8.6")]
    [TestCase("0", "RUB", "0")]
    public async Task CanConvertToPrimaryStoreCurrencyThatDiffersFromPrimaryExchangeRateCurrency(decimal amount, string sourceCurrencyCode, decimal expected)
    {
        var currencyService = CreateCurrencyService(_currencyEur.Id, _currencyUsd.Id);
        var sourceCurrency = await _currencyService.GetCurrencyByCodeAsync(sourceCurrencyCode);

        (await currencyService.ConvertToPrimaryStoreCurrencyAsync(amount, sourceCurrency)).Should().Be(expected);
    }

    [TestCase("8.6", "RUB", "632.5")]
    [TestCase("8.6", "USD", "10")]
    [TestCase("8.6", "EUR", "8.6")]
    [TestCase("0", "RUB", "0")]
    public async Task CanConvertFromPrimaryStoreCurrencyThatDiffersFromPrimaryExchangeRateCurrency(decimal amount, string targetCurrencyCode, decimal expected)
    {
        var currencyService = CreateCurrencyService(_currencyEur.Id, _currencyUsd.Id);
        var targetCurrency = await _currencyService.GetCurrencyByCodeAsync(targetCurrencyCode);

        (await currencyService.ConvertFromPrimaryStoreCurrencyAsync(amount, targetCurrency)).Should().Be(expected);
    }

    [TestCase("FromCurrency")]
    [TestCase("ToCurrency")]
    [TestCase(nameof(ICurrencyService.ConvertToPrimaryStoreCurrencyAsync))]
    [TestCase(nameof(ICurrencyService.ConvertFromPrimaryStoreCurrencyAsync))]
    [TestCase(nameof(ICurrencyService.ConvertToPrimaryExchangeRateCurrencyAsync))]
    [TestCase(nameof(ICurrencyService.ConvertFromPrimaryExchangeRateCurrencyAsync))]
    public async Task ConvertingWithZeroRateCurrencyThrowsNopException(string conversion)
    {
        Func<Task> act = () => ConvertAsync(_currencyService, conversion, 10M, CreateZeroRateCurrency());

        await act.Should().ThrowExactlyAsync<NopException>().WithMessage("Exchange rate not found for currency [Zero rate]");
    }

    [TestCase("FromCurrency")]
    [TestCase("ToCurrency")]
    [TestCase(nameof(ICurrencyService.ConvertToPrimaryStoreCurrencyAsync))]
    [TestCase(nameof(ICurrencyService.ConvertFromPrimaryStoreCurrencyAsync))]
    [TestCase(nameof(ICurrencyService.ConvertToPrimaryExchangeRateCurrencyAsync))]
    [TestCase(nameof(ICurrencyService.ConvertFromPrimaryExchangeRateCurrencyAsync))]
    public async Task ConvertingZeroAmountWithZeroRateCurrencyReturnsZero(string conversion)
    {
        (await ConvertAsync(_currencyService, conversion, decimal.Zero, CreateZeroRateCurrency())).Should().Be(decimal.Zero);
    }

    [TestCase("FromCurrency", "sourceCurrencyCode")]
    [TestCase("ToCurrency", "targetCurrencyCode")]
    [TestCase(nameof(ICurrencyService.ConvertToPrimaryStoreCurrencyAsync), "sourceCurrencyCode")]
    [TestCase(nameof(ICurrencyService.ConvertFromPrimaryStoreCurrencyAsync), "targetCurrencyCode")]
    [TestCase(nameof(ICurrencyService.ConvertToPrimaryExchangeRateCurrencyAsync), "sourceCurrencyCode")]
    [TestCase(nameof(ICurrencyService.ConvertFromPrimaryExchangeRateCurrencyAsync), "targetCurrencyCode")]
    public async Task ConvertingWithNullCurrencyThrowsArgumentNullException(string conversion, string parameterName)
    {
        Func<Task> act = () => ConvertAsync(_currencyService, conversion, decimal.Zero, null);

        await act.Should().ThrowExactlyAsync<ArgumentNullException>().WithParameterName(parameterName);
    }

    [TestCase("FromCurrency")]
    [TestCase("ToCurrency")]
    [TestCase(nameof(ICurrencyService.ConvertToPrimaryStoreCurrencyAsync))]
    [TestCase(nameof(ICurrencyService.ConvertFromPrimaryStoreCurrencyAsync))]
    [TestCase(nameof(ICurrencyService.ConvertToPrimaryExchangeRateCurrencyAsync))]
    [TestCase(nameof(ICurrencyService.ConvertFromPrimaryExchangeRateCurrencyAsync))]
    public async Task ConvertingWithoutPrimaryExchangeRateCurrencyThrowsException(string conversion)
    {
        var currencyService = CreateCurrencyService(_currencyUsd.Id, 0);
        Func<Task> act = () => ConvertAsync(currencyService, conversion, 10M, _currencyEur);

        await act.Should().ThrowExactlyAsync<Exception>().WithMessage("Primary exchange rate currency cannot be loaded");
    }

    [Test]
    public async Task GetCurrencyLiveRatesWithoutPrimaryExchangeRateCurrencyThrowsNopException()
    {
        var currencyService = CreateCurrencyService(_currencyUsd.Id, 0);

        await currencyService.Awaiting(service => service.GetCurrencyLiveRatesAsync())
            .Should().ThrowExactlyAsync<NopException>().WithMessage("Primary exchange rate currency is not set");
        (await currencyService.GetCurrencyLiveRatesAsync("EUR")).Should().BeEmpty();
    }

    [TestCase(null, null)]
    [TestCase("", null)]
    [TestCase(" ", null)]
    [TestCase("XYZ", null)]
    [TestCase("eur", "EUR")]
    [TestCase("rUb", "RUB")]
    [TestCase("usd", "USD")]
    public async Task CanGetCurrencyByCode(string currencyCode, string expectedCurrencyCode)
    {
        ((await _currencyService.GetCurrencyByCodeAsync(currencyCode))?.CurrencyCode).Should().Be(expectedCurrencyCode);
    }

    [TestCase("inr", "INR")]
    [TestCase("INR", "INR")]
    [SetCulture("tr-TR")]
    public async Task CanGetCurrencyByCodeUnderTurkishCulture(string currencyCode, string expectedCurrencyCode)
    {
        ((await _currencyService.GetCurrencyByCodeAsync(currencyCode))?.CurrencyCode).Should().Be(expectedCurrencyCode);
    }

    [Test]
    public async Task GetAllCurrenciesShowsUnpublishedCurrencyOnlyWhenShowHidden()
    {
        var publishedCurrencies = await _currencyService.GetAllCurrenciesAsync();
        var allCurrencies = await _currencyService.GetAllCurrenciesAsync(true);

        publishedCurrencies.Should().OnlyContain(currency => currency.Published)
            .And.Contain(currency => currency.CurrencyCode == "USD")
            .And.NotContain(currency => currency.CurrencyCode == "EUR");
        allCurrencies.Should().Contain(currency => currency.CurrencyCode == "EUR" && !currency.Published)
            .And.BeInAscendingOrder(currency => currency.DisplayOrder);
        allCurrencies.Where(currency => currency.Published).Select(currency => currency.Id)
            .Should().Equal(publishedCurrencies.Select(currency => currency.Id));
    }

    [TestCase(false, 1)]
    [TestCase(true, 1)]
    [TestCase(false, int.MaxValue)]
    public async Task CanGetAllCurrenciesForStore(bool showHidden, int storeId)
    {
        var deniedCurrency = new Currency
        {
            Name = "Store denied",
            CurrencyCode = "SDN",
            Rate = 1,
            Published = true
        };
        await _currencyService.InsertCurrencyAsync(deniedCurrency);

        try
        {
            var storeMappingService = new Mock<IStoreMappingService>();
            storeMappingService
                .Setup(service => service.AuthorizeAsync(It.IsAny<Currency>(), storeId))
                .ReturnsAsync((Currency currency, int _) => currency.Id != deniedCurrency.Id);
            var currencyService = CreateCurrencyService(_currencyUsd.Id, _currencyUsd.Id, storeMappingService.Object);
            var currencyIds = (await _currencyService.GetAllCurrenciesAsync(showHidden)).Select(currency => currency.Id).ToList();

            currencyIds.Should().Contain(deniedCurrency.Id).And.Contain(_currencyUsd.Id);
            (await currencyService.GetAllCurrenciesAsync(showHidden)).Select(currency => currency.Id)
                .Should().Equal(currencyIds);
            (await currencyService.GetAllCurrenciesAsync(showHidden, storeId)).Select(currency => currency.Id)
                .Should().Equal(currencyIds.Where(id => id != deniedCurrency.Id));
        }
        finally
        {
            await _currencyService.DeleteCurrencyAsync(deniedCurrency);
        }
    }

    private Task<decimal> ConvertAsync(ICurrencyService currencyService, string conversion, decimal amount, Currency currency)
    {
        return conversion switch
        {
            "FromCurrency" => currencyService.ConvertCurrencyAsync(amount, currency, _currencyUsd),
            "ToCurrency" => currencyService.ConvertCurrencyAsync(amount, _currencyUsd, currency),
            nameof(ICurrencyService.ConvertToPrimaryStoreCurrencyAsync) => currencyService.ConvertToPrimaryStoreCurrencyAsync(amount, currency),
            nameof(ICurrencyService.ConvertFromPrimaryStoreCurrencyAsync) => currencyService.ConvertFromPrimaryStoreCurrencyAsync(amount, currency),
            nameof(ICurrencyService.ConvertToPrimaryExchangeRateCurrencyAsync) => currencyService.ConvertToPrimaryExchangeRateCurrencyAsync(amount, currency),
            nameof(ICurrencyService.ConvertFromPrimaryExchangeRateCurrencyAsync) => currencyService.ConvertFromPrimaryExchangeRateCurrencyAsync(amount, currency),
            _ => throw new ArgumentOutOfRangeException(nameof(conversion))
        };
    }

    private ICurrencyService CreateCurrencyService(int primaryStoreCurrencyId, int primaryExchangeRateCurrencyId, IStoreMappingService storeMappingService = null)
    {
        return new CurrencyService(new CurrencySettings
        {
            PrimaryStoreCurrencyId = primaryStoreCurrencyId,
            PrimaryExchangeRateCurrencyId = primaryExchangeRateCurrencyId
        }, _exchangeRatePluginManager, GetService<IRepository<Currency>>(), storeMappingService ?? GetService<IStoreMappingService>());
    }

    private static Currency CreateZeroRateCurrency()
    {
        return new Currency
        {
            Id = int.MaxValue,
            Name = "Zero rate",
            CurrencyCode = "ZRT",
            Rate = decimal.Zero
        };
    }
}