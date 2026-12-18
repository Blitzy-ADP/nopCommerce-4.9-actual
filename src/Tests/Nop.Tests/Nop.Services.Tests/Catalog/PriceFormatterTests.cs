using System.Globalization;
using FluentAssertions;
using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Tax;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Directory;
using Nop.Services.Localization;
using NUnit.Framework;

namespace Nop.Tests.Nop.Services.Tests.Catalog;

[TestFixture]
public class PriceFormatterTests : ServiceTest
{
    private CurrencySettings _currencySettings;
    private IPriceFormatter _priceFormatter;
    private ISettingService _settingService;

    private int _enLangId;
    private Currency _euro;
    private Currency _dollar;
    private Currency _pound;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        _currencySettings = GetService<CurrencySettings>();
        _priceFormatter = GetService<IPriceFormatter>();
        _settingService = GetService<ISettingService>();

        var languageService = GetService<ILanguageService>();
        var currencyService = GetService<ICurrencyService>();

        var languages = await languageService.GetAllLanguagesAsync();

        _enLangId = languages.FirstOrDefault(p => p.LanguageCulture == "en-US")?.Id ??
                   languages.FirstOrDefault()?.Id ?? 1;

        _euro = await currencyService.GetCurrencyByCodeAsync("EUR");
        _dollar = await currencyService.GetCurrencyByCodeAsync("USD");
        _pound = await currencyService.GetCurrencyByCodeAsync("GBP");
    }

    [Test]
    public async Task CanFormatPriceWithCustomCurrencyFormatting()
    {
        Thread.CurrentThread.CurrentCulture = new CultureInfo("en-US");
        var formatPrice = await _priceFormatter.FormatPriceAsync(1234.5M, false, _euro, _enLangId, false, false);
        formatPrice.Should().Be("€1234.50");
    }

    [Test]
    public async Task CanFormatPriceWithDistinctCurrencyDisplayLocale()
    {
        var formatPrice = await _priceFormatter.FormatPriceAsync(1234.5M, false, _dollar, _enLangId, false, false);
        formatPrice.Should().Be("$1,234.50");
        formatPrice = await _priceFormatter.FormatPriceAsync(1234.5M, false, _pound, _enLangId, false, false);
        formatPrice.Should().Be("£1,234.50");
    }

    [Test]
    public async Task CanFormatPriceWithShowTax()
    {
        var formatPrice = await _priceFormatter.FormatPriceAsync(1234.5M, false, _dollar, _enLangId, true, true);
        formatPrice.Should().Be("$1,234.50 incl tax");
        formatPrice = await _priceFormatter.FormatPriceAsync(1234.5M, false, _dollar, _enLangId, false, true);
        formatPrice.Should().Be("$1,234.50 excl tax");
    }

    [Test]
    public async Task CanFormatPriceWithShowCurrencyCode()
    {
        _currencySettings.DisplayCurrencyLabel = true;
        await _settingService.SaveSettingAsync(_currencySettings);
        //recreate IPriceFormatter to read new currency settings
        var formatPrice = await GetService<IPriceFormatter>().FormatPriceAsync(1234.5M, true, _dollar, _enLangId, false, false);
        formatPrice.Should().Be("$1,234.50 (USD)");

        _currencySettings.DisplayCurrencyLabel = false;
        await _settingService.SaveSettingAsync(_currencySettings);
        //recreate IPriceFormatter to read new currency settings
        formatPrice = await GetService<IPriceFormatter>().FormatPriceAsync(1234.5M, true, _dollar, _enLangId, false, false);
        formatPrice.Should().Be("$1,234.50");
    }

    [Test]
    public async Task CanFormatWithMinimumAndMaximumDecimalValues()
    {
        //test with minimum decimal value
        var minDecimalValue = decimal.MinValue;
        var formatMinDecimal = await _priceFormatter.FormatPriceAsync(minDecimalValue);
        formatMinDecimal.Should().NotBeNull();

        //test with maximum decimal value
        var maxDecimalValue = decimal.MaxValue;
        var formatMaxDecimal = await _priceFormatter.FormatPriceAsync(maxDecimalValue);
        formatMaxDecimal.Should().NotBeNull();
    }

    [Test]
    public async Task CanFormatWithZeroValuesForPrices()
    {
        //test with zero price
        var zeroPrice = 0M;
        var formatZeroPrice = await _priceFormatter.FormatPriceAsync(zeroPrice);
        formatZeroPrice.Should().NotBeNull();
    }

    [Test]
    public async Task CanHandleNullOrEmptyCurrencyCodes()
    {
        //test with null currency code
        string nullCurrencyCode = null;
        var formatNullCurrency = await _priceFormatter.FormatPriceAsync(100M, true, nullCurrencyCode, _enLangId, false);
        formatNullCurrency.Should().NotBeNull();

        //test with empty currency code
        var emptyCurrencyCode = string.Empty;
        var formatEmptyCurrency = await _priceFormatter.FormatPriceAsync(100M, true, emptyCurrencyCode, _enLangId, false);
        formatEmptyCurrency.Should().NotBeNull();
    }
    [Test]
    public async Task CanFormatRentalProductPriceForDays()
    {
        //create or fetch a rental product with a known price
        var rentalProduct = new Product
        {
            IsRental = true,
            RentalPricePeriod = RentalPricePeriod.Days,
            RentalPriceLength = 5 
        };

        var productPrice = 50M; 
        var formattedRentalPrice = await _priceFormatter.FormatRentalProductPeriodAsync(rentalProduct, productPrice.ToString());

        //assert that the formatted rental price for days is not null or empty
        formattedRentalPrice.Should().NotBeNullOrEmpty();

        //assert that the formatted rental price contains the expected details
        formattedRentalPrice.Should().Contain("50"); 
        formattedRentalPrice.Should().Contain("5"); 
        formattedRentalPrice.Should().Contain("day");
    }

    [Test]
    public void FormatBasePrice_WhenProductIsNull_ReturnsNull()
    {
        //arrange
        decimal? productPrice = 10.0M;

        //act and Assert
        Assert.ThrowsAsync<ArgumentNullException>(
            async () => await _priceFormatter.FormatBasePriceAsync(null, productPrice)
        );
    }
    [Test]
    public async Task FormatBasePrice_WhenBasePriceNotEnabled_ReturnsNull()
    {
        //arrange
        var product = new Product { BasepriceEnabled = false };
        decimal? productPrice = 10.0M;

        //act
        var result = await _priceFormatter.FormatBasePriceAsync(product, productPrice);

        //assert
        Assert.That(result, Is.Null);
    }
    [Test]
    public void FormatTaxRate_ReturnsCorrectFormat()
    {
        //arrange
        var taxRate = 0.123456m;
        var expectedFormat = "0.123456";

        //act
        var result = _priceFormatter.FormatTaxRate(taxRate);

        //assert
        Assert.That(expectedFormat, Is.EqualTo(result));
    }

    private static async Task<string> FormatInCultureAsync(string cultureName, Func<Task<string>> format)
    {
        var previousCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(cultureName);
            return await format();
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    private static IPriceFormatter CreatePriceFormatter(bool displayCurrencyLabel, TaxSettings taxSettings)
    {
        return new PriceFormatter(new CurrencySettings { DisplayCurrencyLabel = displayCurrencyLabel },
            GetService<ICurrencyService>(),
            GetService<ILocalizationService>(),
            GetService<IMeasureService>(),
            GetService<IPriceCalculationService>(),
            GetService<IWorkContext>(),
            taxSettings);
    }

    [TestCase("0", "$0.00")]
    [TestCase("-1234.5", "-$1,234.50")]
    [TestCase("-0.001", "$0.00")]
    [TestCase("1.005", "$1.00")]
    [TestCase("2.675", "$2.68")]
    [TestCase("1.015", "$1.02")]
    [TestCase("-2.675", "-$2.68")]
    [TestCase("1234567890.12", "$1,234,567,890.12")]
    [TestCase("79228162514264337593543950335", "$79,228,162,514,264,337,593,543,950,335.00")]
    [TestCase("-79228162514264337593543950335", "-$79,228,162,514,264,337,593,543,950,335.00")]
    public async Task CanFormatUsdPriceEdgeAmounts(decimal amount, string expected)
    {
        var formatPrice = await _priceFormatter.FormatPriceAsync(amount, false, _dollar, _enLangId, false, false);
        formatPrice.Should().Be(expected);
    }

    [TestCase("en-US", "€0.00", "-1234.5", "-€1234.50")]
    [TestCase("en-US", "€0.00", "0", "€0.00")]
    [TestCase("en-US", "€0.00", "-0.001", "€0.00")]
    [TestCase("en-US", "€#,##0.00;(€#,##0.00);'free'", "-1234.5", "(€1,234.50)")]
    [TestCase("en-US", "€#,##0.00;(€#,##0.00);'free'", "0", "free")]
    [TestCase("de-DE", "€0.00", "-1234.5", "-€1234,50")]
    public async Task CanFormatNegativeAndZeroPriceWithCustomFormatting(string cultureName, string customFormatting, decimal amount, string expected)
    {
        var currency = new Currency { CurrencyCode = "EUR", CustomFormatting = customFormatting };
        var formatPrice = await FormatInCultureAsync(cultureName,
            () => _priceFormatter.FormatPriceAsync(amount, false, currency, _enLangId, false, false));
        formatPrice.Should().Be(expected);
    }

    [TestCase("", "1234.5", "1,234.50 (XYZ)")]
    [TestCase("", "-1234.5", "-1,234.50 (XYZ)")]
    [TestCase("", "0", "0.00 (XYZ)")]
    [TestCase(null, "1234.5", "1,234.50 (XYZ)")]
    public async Task CanFormatPriceWithoutDisplayLocaleUsingInvariantCulture(string displayLocale, decimal amount, string expected)
    {
        var currency = new Currency { CurrencyCode = "XYZ", DisplayLocale = displayLocale };
        var formatPrice = await FormatInCultureAsync(string.Empty,
            () => _priceFormatter.FormatPriceAsync(amount, false, currency, _enLangId, false, false));
        formatPrice.Should().Be(expected);
    }

    [Test]
    public async Task CanFormatPriceWithoutDisplayLocaleUsingCurrentCultureSeparators()
    {
        var currency = new Currency { CurrencyCode = "XYZ", DisplayLocale = string.Empty };
        var formatPrice = await FormatInCultureAsync("de-DE",
            () => _priceFormatter.FormatPriceAsync(1234.5M, false, currency, _enLangId, false, false));
        formatPrice.Should().StartWith("1.234,5").And.EndWith(" (XYZ)");
    }

    [Test]
    public async Task CanFormatPriceWithoutDisplayLocaleAppendingCurrencyCodeOnce()
    {
        var priceFormatter = CreatePriceFormatter(true, new TaxSettings());
        var currency = new Currency { CurrencyCode = "XYZ", DisplayLocale = string.Empty };

        var formatPrice = await FormatInCultureAsync(string.Empty,
            () => priceFormatter.FormatPriceAsync(1234.5M, true, currency, _enLangId, false, false));
        formatPrice.Should().Be("1,234.50 (XYZ)");

        formatPrice = await FormatInCultureAsync(string.Empty,
            () => priceFormatter.FormatPriceAsync(1234.5M, true, currency, _enLangId, false, true));
        formatPrice.Should().Be("1,234.50 (XYZ) excl tax");
    }

    [Test]
    public async Task CanFormatPriceWithUnknownCurrencyCode()
    {
        var priceFormatter = CreatePriceFormatter(true, new TaxSettings { DisplayTaxSuffix = false });
        var formatPrice = await FormatInCultureAsync(string.Empty,
            () => priceFormatter.FormatPriceAsync(1234.5M, true, "XYZ", _enLangId, false));
        formatPrice.Should().Be("1,234.50 (XYZ)");
    }

    [TestCase("1234.5", "\u00A4 1234.50")]
    [TestCase("-1234.5", "-\u00A4 1234.50")]
    public async Task CanFormatPriceWithUndefinedDisplayLocaleUsingRootLocaleData(decimal amount, string expected)
    {
        var currency = new Currency { CurrencyCode = "XXX", DisplayLocale = "xx-XX" };
        var formatPrice = await _priceFormatter.FormatPriceAsync(amount, false, currency, _enLangId, false, false);
        formatPrice.Should().Be(expected);
    }

    [Test]
    public async Task FormatPrice_WhenDisplayLocaleIsNotACultureName_ThrowsCultureNotFoundException()
    {
        var currency = new Currency { CurrencyCode = "XYZ", DisplayLocale = "not a culture" };
        var act = () => _priceFormatter.FormatPriceAsync(1M, false, currency, _enLangId, false, false);
        await act.Should().ThrowAsync<CultureNotFoundException>();
    }

    [Test]
    public async Task FormatPrice_WhenTargetCurrencyIsNull_ThrowsArgumentNullException()
    {
        var act = () => _priceFormatter.FormatPriceAsync(1M, false, (Currency)null, _enLangId, false, false);
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [TestCase("1234.56", "\uFFE51,235")]
    [TestCase("2.5", "\uFFE53")]
    [TestCase("0.5", "\uFFE51")]
    [TestCase("0", "\uFFE50")]
    [TestCase("-1234.56", "-\uFFE51,235")]
    public async Task CanFormatJapaneseYenWithoutMinorUnit(decimal amount, string expected)
    {
        var yen = await GetService<ICurrencyService>().GetCurrencyByCodeAsync("JPY");
        var formatPrice = await _priceFormatter.FormatPriceAsync(amount, false, yen, _enLangId, false, false);
        formatPrice.Should().Be(expected);
    }

    [Test]
    public async Task CanFormatIndianRupeeWithIndianDigitGrouping()
    {
        var rupee = await GetService<ICurrencyService>().GetCurrencyByCodeAsync("INR");
        var formatPrice = await _priceFormatter.FormatPriceAsync(1234567.89M, false, rupee, _enLangId, false, false);
        formatPrice.Should().Be("\u20B912,34,567.89");
    }

    [TestCase("de-DE", "€", ",")]
    [TestCase("fr-FR", "€", ",")]
    [TestCase("ar-SA", "\u0631.\u0633.", "\u066B")]
    public async Task CanFormatPriceInOtherLocalesWithCultureSeparators(string displayLocale, string currencySymbol, string decimalSeparator)
    {
        var currency = new Currency { CurrencyCode = "XYZ", DisplayLocale = displayLocale };
        var formatPrice = await _priceFormatter.FormatPriceAsync(1234567.89M, false, currency, _enLangId, false, false);
        formatPrice.Should().Contain(currencySymbol);
        formatPrice.Should().Contain($"567{decimalSeparator}89");
        formatPrice.Should().MatchRegex(@"1\D234\D567");
    }

    [Test]
    public async Task CanOmitCurrencyLabelWhenShowCurrencyIsFalse()
    {
        var priceFormatter = CreatePriceFormatter(true, new TaxSettings());
        var formatPrice = await priceFormatter.FormatPriceAsync(1234.5M, false, _dollar, _enLangId, false, false);
        formatPrice.Should().Be("$1,234.50");
    }

    [Test]
    public async Task CanAppendCurrencyLabelToCustomFormattedPrice()
    {
        var priceFormatter = CreatePriceFormatter(true, new TaxSettings());
        var formatPrice = await FormatInCultureAsync(string.Empty,
            () => priceFormatter.FormatPriceAsync(1234.5M, true, _euro, _enLangId, false, false));
        formatPrice.Should().Be("€1234.50 (EUR)");
    }

    [TestCase("0", true, "$0.00 incl tax")]
    [TestCase("0", false, "$0.00 excl tax")]
    [TestCase("-5", true, "-$5.00 incl tax")]
    [TestCase("-5", false, "-$5.00 excl tax")]
    public async Task CanFormatZeroAndNegativePriceWithTaxSuffix(decimal amount, bool priceIncludesTax, string expected)
    {
        var formatPrice = await _priceFormatter.FormatPriceAsync(amount, false, _dollar, _enLangId, priceIncludesTax, true);
        formatPrice.Should().Be(expected);
    }

    [Test]
    public async Task CanFormatPriceWithCurrencyLabelBeforeTaxSuffix()
    {
        var priceFormatter = CreatePriceFormatter(true, new TaxSettings());
        var formatPrice = await priceFormatter.FormatPriceAsync(0M, true, _dollar, _enLangId, true, true);
        formatPrice.Should().Be("$0.00 (USD) incl tax");
    }

    [TestCase(true, true, true, "$0.00 incl tax")]
    [TestCase(true, true, false, "$0.00 excl tax")]
    [TestCase(false, true, true, "$0.00")]
    [TestCase(true, false, true, "$0.00")]
    public async Task CanFormatZeroShippingPrice(bool shippingIsTaxable, bool displayTaxSuffix, bool priceIncludesTax, string expected)
    {
        var priceFormatter = CreatePriceFormatter(false, new TaxSettings { ShippingIsTaxable = shippingIsTaxable, DisplayTaxSuffix = displayTaxSuffix });
        var formatPrice = await priceFormatter.FormatShippingPriceAsync(0M, true, _dollar, _enLangId, priceIncludesTax);
        formatPrice.Should().Be(expected);
    }

    [TestCase(true, true, true, "$0.00 incl tax")]
    [TestCase(true, true, false, "$0.00 excl tax")]
    [TestCase(false, true, true, "$0.00")]
    [TestCase(true, false, true, "$0.00")]
    public async Task CanFormatZeroPaymentMethodAdditionalFee(bool feeIsTaxable, bool displayTaxSuffix, bool priceIncludesTax, string expected)
    {
        var priceFormatter = CreatePriceFormatter(false, new TaxSettings { PaymentMethodAdditionalFeeIsTaxable = feeIsTaxable, DisplayTaxSuffix = displayTaxSuffix });
        var formatPrice = await priceFormatter.FormatPaymentMethodAdditionalFeeAsync(0M, true, _dollar, _enLangId, priceIncludesTax);
        formatPrice.Should().Be(expected);
    }

    [Test]
    public async Task CanFormatZeroShippingPriceAndPaymentFeeForUnknownCurrencyCode()
    {
        var priceFormatter = CreatePriceFormatter(false, new TaxSettings());

        var formatPrice = await FormatInCultureAsync(string.Empty,
            () => priceFormatter.FormatShippingPriceAsync(0M, true, "XYZ", _enLangId, false));
        formatPrice.Should().Be("0.00 (XYZ)");

        formatPrice = await FormatInCultureAsync(string.Empty,
            () => priceFormatter.FormatPaymentMethodAdditionalFeeAsync(0M, true, "XYZ", _enLangId, false));
        formatPrice.Should().Be("0.00 (XYZ)");
    }

    [TestCase("0", "0")]
    [TestCase("0.000", "0")]
    [TestCase("7.50", "7.5")]
    [TestCase("0.0001", "0.0001")]
    [TestCase("100", "100")]
    [TestCase("-5", "-5")]
    [TestCase("0.1234567890123456789012345678", "0.1234567890123456789012345678")]
    [TestCase("12.345678901234567890123456789", "12.345678901234567890123456789")]
    public void CanFormatTaxRateEdgeValues(decimal taxRate, string expected)
    {
        _priceFormatter.FormatTaxRate(taxRate).Should().Be(expected);
    }

    [Test]
    public async Task CanFormatTaxRateRegardlessOfCurrentCulture()
    {
        var taxRate = await FormatInCultureAsync("de-DE", () => Task.FromResult(_priceFormatter.FormatTaxRate(7.5M)));
        taxRate.Should().Be("7.5");
    }

    [TestCase(null)]
    [TestCase(0)]
    [TestCase(-1)]
    public async Task FormatBasePrice_WhenBasePriceAmountIsZero_ReturnsNull(int? totalWeight)
    {
        var poundWeight = await GetService<IMeasureService>().GetMeasureWeightBySystemKeywordAsync("lb");
        var product = new Product
        {
            BasepriceEnabled = true,
            BasepriceAmount = 0,
            BasepriceUnitId = poundWeight.Id,
            BasepriceBaseAmount = 1,
            BasepriceBaseUnitId = poundWeight.Id
        };

        var result = await _priceFormatter.FormatBasePriceAsync(product, 10M, totalWeight);

        result.Should().BeNull();
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task FormatBasePrice_WhenMeasureWeightIsMissing_ReturnsNull(bool productUnitIsMissing)
    {
        var poundWeight = await GetService<IMeasureService>().GetMeasureWeightBySystemKeywordAsync("lb");
        var product = new Product
        {
            BasepriceEnabled = true,
            BasepriceAmount = 1,
            BasepriceUnitId = productUnitIsMissing ? 0 : poundWeight.Id,
            BasepriceBaseAmount = 1,
            BasepriceBaseUnitId = productUnitIsMissing ? poundWeight.Id : 0
        };

        var result = await _priceFormatter.FormatBasePriceAsync(product, 10M);

        result.Should().BeNull();
    }

    [Test]
    public async Task FormatRentalProductPeriod_WhenProductIsNotRental_ReturnsPriceUnchanged()
    {
        var product = new Product { IsRental = false, RentalPricePeriod = RentalPricePeriod.Days, RentalPriceLength = 5 };
        var result = await _priceFormatter.FormatRentalProductPeriodAsync(product, "$50.00");
        result.Should().Be("$50.00");
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public async Task FormatRentalProductPeriod_WhenPriceIsEmpty_ReturnsPriceUnchanged(string price)
    {
        var product = new Product { IsRental = true, RentalPricePeriod = RentalPricePeriod.Days, RentalPriceLength = 5 };
        var result = await _priceFormatter.FormatRentalProductPeriodAsync(product, price);
        result.Should().Be(price);
    }

    [Test]
    public async Task FormatRentalProductPeriod_WhenRentalPeriodIsNotSupported_ThrowsNopException()
    {
        var product = new Product { IsRental = true, RentalPricePeriod = (RentalPricePeriod)99, RentalPriceLength = 5 };
        var act = () => _priceFormatter.FormatRentalProductPeriodAsync(product, "$50.00");
        await act.Should().ThrowAsync<NopException>().WithMessage("Not supported rental period");
    }

    [Test]
    public async Task FormatRentalProductPeriod_WhenProductIsNull_ThrowsArgumentNullException()
    {
        var act = () => _priceFormatter.FormatRentalProductPeriodAsync(null, "$50.00");
        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [TestCase("USD", true)]
    [TestCase("GBP", false)]
    [TestCase("XYZ", true)]
    public async Task CanFormatOrderPriceWithoutCustomerCurrencyPrice(string customerCurrencyCode, bool displayCustomerCurrency)
    {
        var formatPrice = await _priceFormatter.FormatOrderPriceAsync(100M, 0.75M, customerCurrencyCode, displayCustomerCurrency, _dollar, _enLangId, false, false);
        formatPrice.Should().Be("$100.00");
    }

    [TestCase("100", "0", "$100.00<br />[£0.00]")]
    [TestCase("-100", "0.75", "-$100.00<br />[-£75.00]")]
    [TestCase("0", "0.75", "$0.00<br />[£0.00]")]
    public async Task CanFormatOrderPriceWithCustomerCurrencyEdgeValues(decimal price, decimal currencyRate, string expected)
    {
        var formatPrice = await _priceFormatter.FormatOrderPriceAsync(price, currencyRate, "GBP", true, _dollar, _enLangId, false, false);
        formatPrice.Should().Be(expected);
    }

    [Test]
    public async Task CanFormatOrderPriceWithTaxSuffixInBothCurrencies()
    {
        var formatPrice = await _priceFormatter.FormatOrderPriceAsync(100M, 0.75M, "GBP", true, _dollar, _enLangId, false, true);
        formatPrice.Should().Be("$100.00 excl tax<br />[£75.00 excl tax]");
    }
}