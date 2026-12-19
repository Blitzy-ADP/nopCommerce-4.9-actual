using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Nop.Core.Configuration;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Configuration;
using Nop.Data.Configuration;
using Nop.Services.Configuration;
using NUnit.Framework;

namespace Nop.Tests.Nop.Services.Tests.Configuration;

[TestFixture]
public class SettingServiceTests : ServiceTest<Setting>
{
    private ISettingService _settingService;

    [OneTimeSetUp]
    public void SetUp()
    {
        _settingService = GetService<ISettingService>();
    }

    [TearDown]
    public async Task TearDown()
    {
        await _settingService.DeleteSettingAsync<TestSettings>();
    }

    protected override CrudData<Setting> CrudData
    {
        get
        {
            var newSettings = new Setting { Name = "SettingServiceTests.TestCrud", Value = "TestCrud", StoreId = 1 };

            var updateSettings = new Setting
            {
                Name = "SettingServiceTests.TestCrud",
                Value = "TestCrud updated",
                StoreId = 1
            };

            return new CrudData<Setting>
            {
                BaseEntity = newSettings,
                UpdatedEntity = updateSettings,
                Insert = async (setting) =>
                {
                    await _settingService.SetSettingAsync(setting.Name, setting.Value, setting.StoreId);
                    var s = await _settingService.GetSettingAsync("SettingServiceTests.TestCrud", 1);
                    setting.Id = s.Id;

                },
                Update = async setting => await _settingService.SetSettingAsync(setting.Name, setting.Value, setting.StoreId),
                GetById = _settingService.GetSettingByIdAsync,
                Delete = _settingService.DeleteSettingAsync,
                IsEqual = (first, second) => first.StoreId == second.StoreId && first.Name.Equals(second.Name, StringComparison.InvariantCultureIgnoreCase) && first.Value == second.Value
            };
        }
    }
    
    [Test]
    public async Task CanGetSettings()
    {
        var setting = await _settingService.LoadSettingAsync<CatalogSettings>();

        setting.Should().NotBeNull();
        setting.DefaultViewMode.Should().Be("grid");
        setting.NewProductsPageSizeOptions.Should().Be("6, 3, 9");
    }

    [Test]
    public async Task CanGetAllSettings()
    {
        var settings = await _settingService.GetAllSettingsAsync();
        settings.Should().NotBeNull();
        settings.Any().Should().BeTrue();
    }

    [Test]
    public async Task CanGetSettingByKey()
    {
        var setting = await _settingService.GetSettingByKeyAsync<string>("CatalogSettings.DefaultViewMode");
        setting.Should().Be("grid");
    }

    [Test]
    public async Task CanGetTypedSettingValueByKey()
    {
        var setting = await _settingService.GetSettingByKeyAsync<int>("CatalogSettings.NumberOfProductTags");
        setting.Should().Be(15);
    }

    [Test]
    public async Task DefaultValueReturnedIfSettingDoesNotExist()
    {
        var setting = await _settingService.GetSettingByKeyAsync("NonExistentKey", 1.0f);
        setting.Should().Be(1.0f);
    }

    [Test]
    public async Task CanDeleteSetting()
    {
        var setting = new TestSettings
        {
            ServerName = "Ruby",
            Ip = "192.168.0.1",
            PortNumber = 21,
            Username = "admin",
            Password = "password"
        };

        await _settingService.SaveSettingAsync(setting);
        setting = await _settingService.LoadSettingAsync<TestSettings>();
        setting.Should().NotBeNull();
        setting.Username.Should().Be("admin");
        setting.Password.Should().Be("password");
        await _settingService.DeleteSettingAsync(setting, settings => settings.Username);
        await _settingService.DeleteSettingAsync(
            await _settingService.GetSettingAsync(_settingService.GetSettingKey(setting,
                settings => settings.Password)));
        setting = await _settingService.LoadSettingAsync<TestSettings>();
        setting.Should().NotBeNull();
        setting.Username.Should().BeNullOrEmpty();
        setting.Password.Should().BeNullOrEmpty();
        var ipExists = await _settingService.SettingExistsAsync(setting, settings => setting.Ip);
        ipExists.Should().BeTrue();
        await _settingService.DeleteSettingAsync<TestSettings>();
        var portNumber =
            await _settingService.GetSettingAsync(_settingService.GetSettingKey(setting,
                settings => settings.PortNumber));

        portNumber.Should().BeNull();

        ipExists = await _settingService.SettingExistsAsync(setting, settings => setting.Ip);
        ipExists.Should().BeFalse();
    }

    [Test]
    public async Task CanSaveSetting()
    {
        var setting = new TestSettings
        {
            ServerName = "Ruby",
            Ip = "192.168.0.1",
            PortNumber = 21,
            Username = "admin",
            Password = "password"
        };

        await _settingService.SaveSettingAsync(setting);
        setting = await _settingService.LoadSettingAsync<TestSettings>();
        setting.Should().NotBeNull();

        setting.ServerName.Should().Be("Ruby");
        setting.Ip.Should().Be("192.168.0.1");
        setting.PortNumber.Should().Be(21);
        setting.Username.Should().Be("admin");
        setting.Password.Should().Be("password");

        setting.PortNumber = 24;

        await _settingService.SaveSettingAsync(setting, settings => settings.PortNumber);

        setting = await _settingService.LoadSettingAsync<TestSettings>();
        setting.Should().NotBeNull();

        setting.PortNumber.Should().Be(24);

        setting.Ip = "192.168.1.1";

        await _settingService.SaveSettingOverridablePerStoreAsync(setting, settings => settings.Ip, false);

        var ip = (await _settingService.GetSettingAsync(
            _settingService.GetSettingKey(setting, settings => settings.Ip)))?.Value;

        ip.Should().NotBeNull().And.Be("192.168.1.1");

        setting.Ip = "192.168.0.2";

        await _settingService.SaveSettingOverridablePerStoreAsync(setting, settings => settings.Ip, false, 1);

        ip = (await _settingService.GetSettingAsync(
            _settingService.GetSettingKey(setting, settings => settings.Ip), 1))?.Value;

        ip.Should().BeNullOrEmpty();

        await _settingService.SaveSettingOverridablePerStoreAsync(setting, settings => settings.Ip, true, 1);

        ip = (await _settingService.GetSettingAsync(
            _settingService.GetSettingKey(setting, settings => settings.Ip), 1))?.Value;

        ip.Should().NotBeNull().And.Be("192.168.0.2");
    }

    #region Nested class

    public class TestSettings : ISettings
    {
        public string ServerName { get; set; }
        public string Ip { get; set; }
        public int PortNumber { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
    }

    #endregion

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("SettingServiceTests.Edge.NeverSaved")]
    public async Task GetSettingByKeyAsyncReturnsDefaultValueForMissingOrBlankKey(string key)
    {
        var setting = await _settingService.GetSettingByKeyAsync(key, "fallback");
        setting.Should().Be("fallback");
    }

    [Test]
    public async Task GetSettingByKeyAsyncReturnsTypeDefaultForMissingKeyWithoutDefaultValue()
    {
        (await _settingService.GetSettingByKeyAsync<int>("SettingServiceTests.Edge.NeverSaved")).Should().Be(0);
        (await _settingService.GetSettingByKeyAsync<bool>("SettingServiceTests.Edge.NeverSaved")).Should().BeFalse();
        (await _settingService.GetSettingByKeyAsync<ProductSortingEnum>("SettingServiceTests.Edge.NeverSaved")).Should().Be(ProductSortingEnum.Position);
        (await _settingService.GetSettingByKeyAsync<string>("SettingServiceTests.Edge.NeverSaved")).Should().BeNull();
        (await _settingService.GetSettingByKeyAsync<List<int>>("SettingServiceTests.Edge.NeverSaved")).Should().BeNull();
    }

    [TestCase("CATALOGSETTINGS.DEFAULTVIEWMODE")]
    [TestCase("catalogsettings.defaultviewmode")]
    [TestCase("  CatalogSettings.DefaultViewMode  ")]
    [TestCase("\tCatalogSettings.DefaultViewMode\r\n")]
    public async Task GetSettingByKeyAsyncIgnoresKeyCaseAndSurroundingWhitespace(string key)
    {
        var setting = await _settingService.GetSettingByKeyAsync<string>(key);
        setting.Should().Be("grid");
    }

    [TestCase("CATALOGSETTINGS.DEFAULTVIEWMODE")]
    [TestCase("  CatalogSettings.DefaultViewMode  ")]
    [TestCase("\tCatalogSettings.DefaultViewMode\r\n")]
    public void GetSettingByKeyAndGetSettingIgnoreKeyCaseAndSurroundingWhitespace(string key)
    {
        _settingService.GetSettingByKey<string>(key).Should().Be("grid");
        _settingService.GetSetting(key).Value.Should().Be("grid");
    }

    [Test]
    [SetCulture("tr-TR")]
    public async Task GetSettingByKeyAsyncNormalisesUppercaseKeyUnderTurkishCulture()
    {
        await RunIsolatedAsync(async () =>
        {
            "I".ToLower(System.Globalization.CultureInfo.CurrentCulture).Should().Be("\u0131");

            await _settingService.ClearCacheAsync();
            var setting = await _settingService.GetSettingByKeyAsync<string>("CATALOGSETTINGS.DEFAULTVIEWMODE");
            setting.Should().Be("grid");
        });
    }

    [Test]
    public async Task SetSettingAsyncNormalisesKeyAndUpdatesSingleRow()
    {
        await RunIsolatedAsync(async () =>
        {
            await _settingService.SetSettingAsync("  SettingServiceTests.Edge.MixedCase  ", "first");
            await _settingService.SetSettingAsync("SETTINGSERVICETESTS.EDGE.MIXEDCASE", "second");

            var rows = (await _settingService.GetAllSettingsAsync())
                .Where(setting => setting.Name.Contains("edge.mixedcase", StringComparison.InvariantCultureIgnoreCase))
                .ToList();

            rows.Should().ContainSingle();
            rows[0].Name.Should().Be("settingservicetests.edge.mixedcase");
            rows[0].Value.Should().Be("second");
            rows[0].StoreId.Should().Be(0);
        }, "SettingServiceTests.Edge.MixedCase");
    }

    [Test]
    public async Task SetSettingNormalisesKeyAndUpdatesSingleRow()
    {
        await RunIsolatedAsync(async () =>
        {
            _settingService.SetSetting("  SettingServiceTests.Edge.SyncMixedCase  ", "first");
            _settingService.SetSetting("SETTINGSERVICETESTS.EDGE.SYNCMIXEDCASE", "second");

            var rows = (await _settingService.GetAllSettingsAsync())
                .Where(setting => setting.Name.Contains("edge.syncmixedcase", StringComparison.InvariantCultureIgnoreCase))
                .ToList();

            rows.Should().ContainSingle();
            rows[0].Name.Should().Be("settingservicetests.edge.syncmixedcase");
            rows[0].Value.Should().Be("second");
            rows[0].StoreId.Should().Be(0);
        }, "SettingServiceTests.Edge.SyncMixedCase");
    }

    [TestCase(0, false, "shared")]
    [TestCase(0, true, "shared")]
    [TestCase(1, false, "store")]
    [TestCase(1, true, "store")]
    [TestCase(2, false, "fallback")]
    [TestCase(2, true, "shared")]
    public async Task GetSettingByKeyAsyncResolvesStoreValueAndSharedFallback(int storeId, bool loadSharedValueIfNotFound, string expected)
    {
        await RunIsolatedAsync(async () =>
        {
            await _settingService.SetSettingAsync("SettingServiceTests.Edge.Scoped", "shared");
            await _settingService.SetSettingAsync("SettingServiceTests.Edge.Scoped", "store", 1);

            var setting = await _settingService.GetSettingByKeyAsync("SettingServiceTests.Edge.Scoped", "fallback", storeId, loadSharedValueIfNotFound);
            setting.Should().Be(expected);
        }, "SettingServiceTests.Edge.Scoped");
    }

    [TestCase(0, false)]
    [TestCase(0, true)]
    [TestCase(2, false)]
    [TestCase(2, true)]
    public async Task GetSettingByKeyAsyncIgnoresOtherStoreValueWithoutSharedValue(int storeId, bool loadSharedValueIfNotFound)
    {
        await RunIsolatedAsync(async () =>
        {
            await _settingService.SetSettingAsync("SettingServiceTests.Edge.StoreOnly", "store", 1);

            var setting = await _settingService.GetSettingByKeyAsync("SettingServiceTests.Edge.StoreOnly", "fallback", storeId, loadSharedValueIfNotFound);
            setting.Should().Be("fallback");
        }, "SettingServiceTests.Edge.StoreOnly");
    }

    [Test]
    [SetCulture("de-DE")]
    public async Task SetAndGetDecimalSettingUseInvariantFormatUnderGermanCulture()
    {
        await RunIsolatedAsync(async () =>
        {
            System.Globalization.CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator.Should().Be(",");

            await _settingService.SetSettingAsync("SettingServiceTests.Edge.Decimal", 1234.56m);

            (await _settingService.GetSettingAsync("SettingServiceTests.Edge.Decimal")).Value.Should().Be("1234.56");
            (await _settingService.GetSettingByKeyAsync<decimal>("SettingServiceTests.Edge.Decimal")).Should().Be(1234.56m);
        }, "SettingServiceTests.Edge.Decimal");
    }

    [Test]
    [SetCulture("de-DE")]
    public async Task SetAndGetDoubleSettingUseInvariantFormatUnderGermanCulture()
    {
        await RunIsolatedAsync(async () =>
        {
            System.Globalization.CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator.Should().Be(",");

            await _settingService.SetSettingAsync("SettingServiceTests.Edge.Double", 1234.5d);

            (await _settingService.GetSettingAsync("SettingServiceTests.Edge.Double")).Value.Should().Be("1234.5");
            (await _settingService.GetSettingByKeyAsync<double>("SettingServiceTests.Edge.Double")).Should().Be(1234.5d);
        }, "SettingServiceTests.Edge.Double");
    }

    [TestCase("True", true)]
    [TestCase("true", true)]
    [TestCase("FALSE", false)]
    [SetCulture("de-DE")]
    public async Task GetSettingByKeyAsyncParsesBooleanText(string storedValue, bool expected)
    {
        await RunIsolatedAsync(async () =>
        {
            await _settingService.SetSettingAsync("SettingServiceTests.Edge.Boolean", storedValue);

            var setting = await _settingService.GetSettingByKeyAsync<bool>("SettingServiceTests.Edge.Boolean");
            setting.Should().Be(expected);
        }, "SettingServiceTests.Edge.Boolean");
    }

    [Test]
    [SetCulture("de-DE")]
    public async Task GetSettingByKeyAsyncRejectsNumericBooleanText()
    {
        await RunIsolatedAsync(async () =>
        {
            await _settingService.SetSettingAsync("SettingServiceTests.Edge.Boolean", "1");

            var exception = Assert.ThrowsAsync<FormatException>(async () =>
                await _settingService.GetSettingByKeyAsync<bool>("SettingServiceTests.Edge.Boolean"));

            exception.Message.Should().Be("1 is not a valid value for Boolean.");
            exception.InnerException.Should().BeOfType<FormatException>();
        }, "SettingServiceTests.Edge.Boolean");
    }

    [TestCase("NameAsc", ProductSortingEnum.NameAsc)]
    [TestCase("pricedesc", ProductSortingEnum.PriceDesc)]
    [TestCase("5", ProductSortingEnum.NameAsc)]
    [TestCase("15", ProductSortingEnum.CreatedOn)]
    [SetCulture("de-DE")]
    public async Task GetSettingByKeyAsyncParsesEnumByNameOrNumber(string storedValue, ProductSortingEnum expected)
    {
        await RunIsolatedAsync(async () =>
        {
            await _settingService.SetSettingAsync("SettingServiceTests.Edge.Enum", storedValue);

            var setting = await _settingService.GetSettingByKeyAsync<ProductSortingEnum>("SettingServiceTests.Edge.Enum");
            setting.Should().Be(expected);
        }, "SettingServiceTests.Edge.Enum");
    }

    [TestCase("2147483647", int.MaxValue)]
    [TestCase("-2147483648", int.MinValue)]
    [SetCulture("de-DE")]
    public async Task GetSettingByKeyAsyncParsesInt32Boundaries(string storedValue, int expected)
    {
        await RunIsolatedAsync(async () =>
        {
            await _settingService.SetSettingAsync("SettingServiceTests.Edge.Int32", storedValue);

            var setting = await _settingService.GetSettingByKeyAsync<int>("SettingServiceTests.Edge.Int32");
            setting.Should().Be(expected);
        }, "SettingServiceTests.Edge.Int32");
    }

    [TestCase("2147483648")]
    [TestCase("-2147483649")]
    [SetCulture("de-DE")]
    public async Task GetSettingByKeyAsyncRejectsInt32Overflow(string storedValue)
    {
        await RunIsolatedAsync(async () =>
        {
            await _settingService.SetSettingAsync("SettingServiceTests.Edge.Int32", storedValue);

            var exception = Assert.ThrowsAsync<ArgumentException>(async () =>
                await _settingService.GetSettingByKeyAsync<int>("SettingServiceTests.Edge.Int32"));

            exception.Message.Should().StartWith($"{storedValue} is not a valid value for Int32.");
            exception.ParamName.Should().Be("value");
            exception.InnerException.Should().BeOfType<OverflowException>();
        }, "SettingServiceTests.Edge.Int32");
    }

    [TestCase(2024, 2, 29, 13, 45, 30, "02/29/2024 13:45:30")]
    [TestCase(2024, 2, 29, 0, 0, 0, "2024-02-29")]
    [TestCase(1, 1, 1, 0, 0, 0, "")]
    [SetCulture("de-DE")]
    public async Task SetAndGetDateTimeSettingUseInvariantFormatUnderGermanCulture(int year, int month, int day, int hour, int minute, int second, string expectedStoredValue)
    {
        var value = new DateTime(year, month, day, hour, minute, second);

        await RunIsolatedAsync(async () =>
        {
            await _settingService.SetSettingAsync("SettingServiceTests.Edge.DateTime", value);

            (await _settingService.GetSettingAsync("SettingServiceTests.Edge.DateTime")).Value.Should().Be(expectedStoredValue);
            (await _settingService.GetSettingByKeyAsync<DateTime>("SettingServiceTests.Edge.DateTime")).Should().Be(value);
        }, "SettingServiceTests.Edge.DateTime");
    }

    [TestCase(new[] { 3, 1, 2 }, "3,1,2")]
    [TestCase(new int[] { }, "")]
    [SetCulture("de-DE")]
    public async Task SetAndGetIntegerListSettingPreserveOrder(int[] values, string expectedStoredValue)
    {
        await RunIsolatedAsync(async () =>
        {
            await _settingService.SetSettingAsync("SettingServiceTests.Edge.List", values.ToList());

            (await _settingService.GetSettingAsync("SettingServiceTests.Edge.List")).Value.Should().Be(expectedStoredValue);
            (await _settingService.GetSettingByKeyAsync<List<int>>("SettingServiceTests.Edge.List")).Should().Equal(values);
        }, "SettingServiceTests.Edge.List");
    }

    [Test]
    [SetCulture("de-DE")]
    public async Task SetSettingAsyncStoresNullStringAsEmptyValue()
    {
        await RunIsolatedAsync(async () =>
        {
            await _settingService.SetSettingAsync<string>("SettingServiceTests.Edge.NullString", null);

            var setting = await _settingService.GetSettingAsync("SettingServiceTests.Edge.NullString");
            setting.Should().NotBeNull();
            setting.Value.Should().BeEmpty();
            (await _settingService.GetSettingByKeyAsync("SettingServiceTests.Edge.NullString", "fallback")).Should().BeEmpty();
        }, "SettingServiceTests.Edge.NullString");
    }

    [Test]
    [SetCulture("de-DE")]
    public async Task GetSettingByKeyAsyncRejectsUnconvertibleInt32Value()
    {
        await RunIsolatedAsync(async () =>
        {
            await _settingService.SetSettingAsync("SettingServiceTests.Edge.Int32", "abc");

            var exception = Assert.ThrowsAsync<ArgumentException>(async () =>
                await _settingService.GetSettingByKeyAsync<int>("SettingServiceTests.Edge.Int32"));

            exception.Message.Should().StartWith("abc is not a valid value for Int32.");
            exception.ParamName.Should().Be("value");
            exception.InnerException.Should().BeOfType<FormatException>();
        }, "SettingServiceTests.Edge.Int32");
    }

    [Test]
    [SetCulture("de-DE")]
    public async Task GetSettingByKeyAsyncRejectsUnknownEnumName()
    {
        await RunIsolatedAsync(async () =>
        {
            await _settingService.SetSettingAsync("SettingServiceTests.Edge.Enum", "Bogus");

            var exception = Assert.ThrowsAsync<FormatException>(async () =>
                await _settingService.GetSettingByKeyAsync<ProductSortingEnum>("SettingServiceTests.Edge.Enum"));

            exception.Message.Should().Be("Bogus is not a valid value for ProductSortingEnum.");
            exception.InnerException.Should().BeOfType<ArgumentException>()
                .Which.Message.Should().Be("Requested value 'Bogus' was not found.");
        }, "SettingServiceTests.Edge.Enum");
    }

    [Test]
    public void BindInvalidTypedConfigurationValueReportsPathAndTypeOnly()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string> { ["ConnectionStrings:DataProvider"] = "foo" })
            .Build();
        var config = new DataConfig();

        var exception = Assert.Throws<InvalidOperationException>(() =>
            configuration.GetSection(config.Name).Bind(config, options => options.BindNonPublicProperties = true));

        exception.Message.Should().Be("Failed to convert configuration value at 'ConnectionStrings:DataProvider' to type 'Nop.Data.DataProviderType'.");
        exception.InnerException.Should().BeOfType<FormatException>()
            .Which.Message.Should().Be("foo is not a valid value for DataProviderType.");
        exception.InnerException.InnerException.Should().BeOfType<ArgumentException>()
            .Which.Message.Should().Be("Requested value 'foo' was not found.");
    }

    [Test]
    public async Task LoadSettingAsyncSkipsUnconvertibleStoredValue()
    {
        await RunIsolatedAsync(async () =>
        {
            await _settingService.SetSettingAsync("TestSettings.ServerName", "Ruby");
            await _settingService.SetSettingAsync("TestSettings.PortNumber", "abc");

            var loaded = await _settingService.LoadSettingAsync<TestSettings>();

            loaded.ServerName.Should().Be("Ruby");
            loaded.PortNumber.Should().Be(0);
        });
    }

    [Test]
    public async Task SetSettingAsyncWithoutClearingCacheHidesInsertedValueUntilCacheCleared()
    {
        await RunIsolatedAsync(async () =>
        {
            await _settingService.SetSettingAsync("SettingServiceTests.Edge.Uncached", "value", clearCache: false);

            (await _settingService.GetSettingByKeyAsync("SettingServiceTests.Edge.Uncached", "fallback")).Should().Be("fallback");

            await _settingService.ClearCacheAsync();

            (await _settingService.GetSettingByKeyAsync("SettingServiceTests.Edge.Uncached", "fallback")).Should().Be("value");
        }, "SettingServiceTests.Edge.Uncached");
    }

    [Test]
    public async Task SetSettingAsyncWithoutClearingCacheKeepsPreviousValueUntilCacheCleared()
    {
        await RunIsolatedAsync(async () =>
        {
            await _settingService.SetSettingAsync("SettingServiceTests.Edge.Uncached", "first");
            (await _settingService.GetSettingByKeyAsync<string>("SettingServiceTests.Edge.Uncached")).Should().Be("first");

            await _settingService.SetSettingAsync("SettingServiceTests.Edge.Uncached", "second", clearCache: false);

            (await _settingService.GetSettingByKeyAsync<string>("SettingServiceTests.Edge.Uncached")).Should().Be("first");

            await _settingService.ClearCacheAsync();

            (await _settingService.GetSettingByKeyAsync<string>("SettingServiceTests.Edge.Uncached")).Should().Be("second");
        }, "SettingServiceTests.Edge.Uncached");
    }

    [Test]
    public async Task DeleteSettingAsyncForMissingKeyIsNoOp()
    {
        await RunIsolatedAsync(async () =>
        {
            var countBefore = (await _settingService.GetAllSettingsAsync()).Count;

            await _settingService.DeleteSettingAsync(new TestSettings(), settings => settings.ServerName);
            await _settingService.DeleteSettingAsync(new TestSettings(), settings => settings.ServerName, 1);

            (await _settingService.GetAllSettingsAsync()).Count.Should().Be(countBefore);
        });
    }

    [Test]
    public async Task DeleteSettingAsyncForStoreWithoutOverrideKeepsSharedValue()
    {
        await RunIsolatedAsync(async () =>
        {
            await _settingService.SaveSettingAsync(new TestSettings { Ip = "192.168.0.1" }, settings => settings.Ip);

            await _settingService.DeleteSettingAsync(new TestSettings(), settings => settings.Ip, 1);

            var shared = await _settingService.GetSettingAsync("TestSettings.Ip");
            shared.Should().NotBeNull();
            shared.Value.Should().Be("192.168.0.1");
            (await _settingService.LoadSettingAsync<TestSettings>(1)).Ip.Should().Be("192.168.0.1");
        });
    }

    [Test]
    public async Task DeleteSettingAsyncRejectsNullSettingForMissingKey()
    {
        var missing = await _settingService.GetSettingAsync("SettingServiceTests.Edge.NeverSaved");
        missing.Should().BeNull();

        var exception = Assert.ThrowsAsync<ArgumentNullException>(async () => await _settingService.DeleteSettingAsync(missing));
        exception.ParamName.Should().Be("entity");
    }

    [Test]
    public async Task SettingExistsAsyncReturnsFalseForPropertyNeverSaved()
    {
        await RunIsolatedAsync(async () =>
        {
            await _settingService.SaveSettingAsync(new TestSettings { ServerName = "Ruby" }, settings => settings.ServerName);

            (await _settingService.SettingExistsAsync(new TestSettings(), settings => settings.Username)).Should().BeFalse();
            (await _settingService.SettingExistsAsync(new TestSettings(), settings => settings.ServerName)).Should().BeTrue();
        });
    }

    [TestCase(0, true)]
    [TestCase(1, false)]
    public async Task SettingExistsAsyncDoesNotFallBackToSharedValue(int storeId, bool expected)
    {
        await RunIsolatedAsync(async () =>
        {
            await _settingService.SaveSettingAsync(new TestSettings { Ip = "192.168.0.1" }, settings => settings.Ip);

            var exists = await _settingService.SettingExistsAsync(new TestSettings(), settings => settings.Ip, storeId);
            exists.Should().Be(expected);
        });
    }

    [Test]
    public async Task LoadSettingAsyncLeavesMissingPropertiesAtDefault()
    {
        await RunIsolatedAsync(async () =>
        {
            await _settingService.SaveSettingAsync(new TestSettings { ServerName = "Ruby", PortNumber = 21 }, settings => settings.ServerName);

            var loaded = await _settingService.LoadSettingAsync<TestSettings>();

            loaded.ServerName.Should().Be("Ruby");
            loaded.Ip.Should().BeNull();
            loaded.PortNumber.Should().Be(0);
            loaded.Username.Should().BeNull();
            loaded.Password.Should().BeNull();
        });
    }

    [Test]
    public async Task LoadSettingAsyncUsesSharedValuesForStoreWithoutOverride()
    {
        await RunIsolatedAsync(async () =>
        {
            await _settingService.SaveSettingAsync(new TestSettings
            {
                ServerName = "Ruby",
                Ip = "192.168.0.1",
                PortNumber = 21,
                Username = "admin",
                Password = "password"
            });

            var loaded = await _settingService.LoadSettingAsync<TestSettings>(3);

            loaded.ServerName.Should().Be("Ruby");
            loaded.Ip.Should().Be("192.168.0.1");
            loaded.PortNumber.Should().Be(21);
            loaded.Username.Should().Be("admin");
            loaded.Password.Should().Be("password");
        });
    }

    [Test]
    public async Task LoadSettingAsyncCombinesStoreOverrideWithSharedValues()
    {
        await RunIsolatedAsync(async () =>
        {
            await _settingService.SaveSettingAsync(new TestSettings
            {
                ServerName = "Ruby",
                Ip = "192.168.0.1",
                PortNumber = 21,
                Username = "admin",
                Password = "password"
            });
            await _settingService.SaveSettingAsync(new TestSettings { PortNumber = 2121 }, settings => settings.PortNumber, 1);

            var storeLoaded = await _settingService.LoadSettingAsync<TestSettings>(1);
            var sharedLoaded = await _settingService.LoadSettingAsync<TestSettings>();

            storeLoaded.PortNumber.Should().Be(2121);
            storeLoaded.ServerName.Should().Be("Ruby");
            storeLoaded.Ip.Should().Be("192.168.0.1");
            sharedLoaded.PortNumber.Should().Be(21);
        });
    }

    private async Task RunIsolatedAsync(Func<Task> test, params string[] keys)
    {
        try
        {
            await test();
        }
        finally
        {
            var allSettings = await _settingService.GetAllSettingsAsync();
            await _settingService.DeleteSettingsAsync(allSettings
                .Where(setting => keys.Any(key => setting.Name.Trim().Equals(key.Trim(), StringComparison.InvariantCultureIgnoreCase)))
                .ToList());
            await _settingService.DeleteSettingAsync<TestSettings>();
            await _settingService.ClearCacheAsync();
        }
    }
}