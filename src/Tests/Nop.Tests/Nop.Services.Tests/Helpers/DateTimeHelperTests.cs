using FluentAssertions;
using Moq;
using Nop.Core;
using Nop.Core.Domain.Customers;
using Nop.Services.Common;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Helpers;
using NUnit.Framework;

namespace Nop.Tests.Nop.Services.Tests.Helpers;

[TestFixture]
public class DateTimeHelperTests : ServiceTest
{
    private ICustomerService _customerService;
    private IGenericAttributeService _genericAttributeService;
    private DateTimeSettings _dateTimeSettings;
    private IDateTimeHelper _dateTimeHelper;
    private ISettingService _settingService;
    private Customer _customer;

    /// <summary>
    /// (GMT+02:00) Minsk
    /// </summary>
    private string _gmtPlus2MinskTimeZoneId;

    /// <summary>
    /// (GMT+03:00) Moscow, St. Petersburg, Volgograd
    /// </summary>
    private string _gmtPlus3MoscowTimeZoneId;

    /// <summary>
    /// (GMT+07:00) Krasnoyarsk
    /// </summary>
    private string _gmtPlus7KrasnoyarskTimeZoneId;

    private string _defaultTimeZone;
    private bool _defaultAllowCustomersToSetTimeZone;
    private string _defaultDefaultStoreTimeZoneId;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        _customerService = GetService<ICustomerService>();
        _genericAttributeService = GetService<IGenericAttributeService>();
        _dateTimeSettings = GetService<DateTimeSettings>();
        _dateTimeHelper = GetService<IDateTimeHelper>();
        _settingService = GetService<ISettingService>();

        _customer = await GetService<ICustomerService>().GetCustomerByEmailAsync(NopTestsDefaults.AdminEmail);

        _defaultTimeZone = _customer.TimeZoneId;

        _defaultAllowCustomersToSetTimeZone = _dateTimeSettings.AllowCustomersToSetTimeZone;
        _defaultDefaultStoreTimeZoneId = _dateTimeSettings.DefaultStoreTimeZoneId;

        _gmtPlus2MinskTimeZoneId = "E. Europe Standard Time";  //(GMT+02:00) Minsk
        _gmtPlus3MoscowTimeZoneId = "Russian Standard Time"; //(GMT+03:00) Moscow, St. Petersburg, Volgograd
        _gmtPlus7KrasnoyarskTimeZoneId = "North Asia Standard Time"; //(GMT+07:00) Krasnoyarsk;

        if (Environment.OSVersion.Platform != PlatformID.Unix)
            return;

        _gmtPlus2MinskTimeZoneId = "Europe/Minsk";  //(GMT+02:00) Minsk;
        _gmtPlus3MoscowTimeZoneId = "Europe/Moscow"; //(GMT+03:00) Moscow, St. Petersburg, Volgograd
        _gmtPlus7KrasnoyarskTimeZoneId = "Asia/Krasnoyarsk"; //(GMT+07:00) Krasnoyarsk;
    }

    [OneTimeTearDown]
    public async Task TearDown()
    {
        _customer.TimeZoneId = _defaultTimeZone;
        _dateTimeSettings.AllowCustomersToSetTimeZone = _defaultAllowCustomersToSetTimeZone;
        _dateTimeSettings.DefaultStoreTimeZoneId = _defaultDefaultStoreTimeZoneId;

        await _settingService.SaveSettingAsync(_dateTimeSettings);
    }

    [Test]
    public void CanGetAllSystemTimeZones()
    {
        var systemTimeZones = _dateTimeHelper.GetSystemTimeZones();
        systemTimeZones.Should().NotBeNull();
        systemTimeZones.Any().Should().BeTrue();
    }

    [Test]
    public async Task CanGetCustomerTimeZoneWithCustomTimeZonesEnabled()
    {
        _dateTimeSettings.AllowCustomersToSetTimeZone = true;
        _dateTimeSettings.DefaultStoreTimeZoneId = _gmtPlus2MinskTimeZoneId; //(GMT+02:00) Minsk;
        await _settingService.SaveSettingAsync(_dateTimeSettings);

        _customer.TimeZoneId = _gmtPlus3MoscowTimeZoneId;
        await _customerService.UpdateCustomerAsync(_customer);

        var timeZone = await GetService<IDateTimeHelper>().GetCustomerTimeZoneAsync(_customer);
        timeZone.Should().NotBeNull();
        timeZone.Id.Should().Be(_gmtPlus3MoscowTimeZoneId);
    }

    [Test]
    public async Task CanGetCustomerTimezoneWithCustomTimeZonesDisabled()
    {
        _dateTimeSettings.AllowCustomersToSetTimeZone = false;
        _dateTimeSettings.DefaultStoreTimeZoneId = _gmtPlus2MinskTimeZoneId; //(GMT+02:00) Minsk;
        await _settingService.SaveSettingAsync(_dateTimeSettings);

        _customer.TimeZoneId = _gmtPlus3MoscowTimeZoneId;
        await _customerService.UpdateCustomerAsync(_customer);

        var timeZone = await GetService<IDateTimeHelper>().GetCustomerTimeZoneAsync(_customer);
        timeZone.Should().NotBeNull();
        timeZone.Id.Should().Be(_gmtPlus2MinskTimeZoneId);  //(GMT+02:00) Minsk
    }

    [Test]
    public void CanConvertDatetimeToUserTime()
    {
        var sourceDateTime = TimeZoneInfo.FindSystemTimeZoneById(_gmtPlus2MinskTimeZoneId); //(GMT+02:00) Minsk;
        sourceDateTime.Should().NotBeNull();

        var destinationDateTime = TimeZoneInfo.FindSystemTimeZoneById(_gmtPlus7KrasnoyarskTimeZoneId); //(GMT+07:00) Krasnoyarsk;
        destinationDateTime.Should().NotBeNull();

        //summer time
        _dateTimeHelper.ConvertToUserTime(new DateTime(2010, 06, 01, 0, 0, 0), sourceDateTime, destinationDateTime)
            .Should().Be(new DateTime(2010, 06, 01, 5, 0, 0));

        //winter time
        _dateTimeHelper.ConvertToUserTime(new DateTime(2010, 01, 01, 0, 0, 0), sourceDateTime, destinationDateTime)
            .Should().Be(new DateTime(2010, 01, 01, 5, 0, 0));
    }

    [Test]
    public void CanConvertDatetimeToUtcDateTime()
    {
        var sourceDateTime = TimeZoneInfo.FindSystemTimeZoneById(_gmtPlus2MinskTimeZoneId); //(GMT+02:00) Minsk;
        sourceDateTime.Should().NotBeNull();

        //summer time
        var dateTime1 = new DateTime(2010, 06, 01, 0, 0, 0);
        var convertedDateTime1 = _dateTimeHelper.ConvertToUtcTime(dateTime1, sourceDateTime);
        convertedDateTime1.Should().Be(new DateTime(2010, 05, 31, 21, 0, 0));

        //winter time
        var dateTime2 = new DateTime(2010, 01, 01, 0, 0, 0);
        var convertedDateTime2 = _dateTimeHelper.ConvertToUtcTime(dateTime2, sourceDateTime);
        convertedDateTime2.Should().Be(new DateTime(2009, 12, 31, 22, 0, 0));
    }

    [TestCase("2024-03-10T01:59:59", "2024-03-10T06:59:59", DateTimeKind.Utc)]
    [TestCase("2024-03-10T02:00:00", "2024-03-10T02:00:00", DateTimeKind.Unspecified)]
    [TestCase("2024-03-10T02:30:00", "2024-03-10T02:30:00", DateTimeKind.Unspecified)]
    [TestCase("2024-03-10T02:59:59", "2024-03-10T02:59:59", DateTimeKind.Unspecified)]
    [TestCase("2024-03-10T03:00:00", "2024-03-10T07:00:00", DateTimeKind.Utc)]
    [TestCase("2024-11-03T00:59:59", "2024-11-03T04:59:59", DateTimeKind.Utc)]
    [TestCase("2024-11-03T01:00:00", "2024-11-03T06:00:00", DateTimeKind.Utc)]
    [TestCase("2024-11-03T01:30:00", "2024-11-03T06:30:00", DateTimeKind.Utc)]
    [TestCase("2024-11-03T01:59:59", "2024-11-03T06:59:59", DateTimeKind.Utc)]
    [TestCase("2024-11-03T02:00:00", "2024-11-03T07:00:00", DateTimeKind.Utc)]
    public void ConvertToUtcTimeHandlesNewYorkDaylightSavingGapAndOverlap(DateTime newYorkTime, DateTime expectedTime, DateTimeKind expectedKind)
    {
        var newYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

        var convertedTime = _dateTimeHelper.ConvertToUtcTime(newYorkTime, newYork);

        convertedTime.Should().Be(expectedTime);
        convertedTime.Kind.Should().Be(expectedKind);
    }

    [TestCase("America/New_York", "UTC", "2024-03-10T02:30:00", "2024-03-10T02:30:00", DateTimeKind.Unspecified)]
    [TestCase("America/New_York", "UTC", "2024-11-03T01:30:00", "2024-11-03T06:30:00", DateTimeKind.Utc)]
    [TestCase("UTC", "America/New_York", "2024-03-10T06:59:59", "2024-03-10T01:59:59", DateTimeKind.Unspecified)]
    [TestCase("UTC", "America/New_York", "2024-03-10T07:00:00", "2024-03-10T03:00:00", DateTimeKind.Unspecified)]
    [TestCase("UTC", "America/New_York", "2024-11-03T05:30:00", "2024-11-03T01:30:00", DateTimeKind.Unspecified)]
    [TestCase("UTC", "America/New_York", "2024-11-03T06:30:00", "2024-11-03T01:30:00", DateTimeKind.Unspecified)]
    public void ConvertToUserTimeHandlesNewYorkDaylightSavingGapAndOverlap(string sourceTimeZoneId, string destinationTimeZoneId, DateTime sourceTime, DateTime expectedTime, DateTimeKind expectedKind)
    {
        var sourceTimeZone = TimeZoneInfo.FindSystemTimeZoneById(sourceTimeZoneId);
        var destinationTimeZone = TimeZoneInfo.FindSystemTimeZoneById(destinationTimeZoneId);

        var convertedTime = _dateTimeHelper.ConvertToUserTime(sourceTime, sourceTimeZone, destinationTimeZone);

        convertedTime.Should().Be(expectedTime);
        convertedTime.Kind.Should().Be(expectedKind);
    }

    [TestCase(DateTimeKind.Utc)]
    [TestCase(DateTimeKind.Local)]
    [TestCase(DateTimeKind.Unspecified)]
    public void ConvertToUtcTimeTreatsUtcSourceKindAsUniversalWhateverTheValueKind(DateTimeKind valueKind)
    {
        var value = DateTime.SpecifyKind(new DateTime(2024, 7, 1, 12, 0, 0), valueKind);

        var convertedTime = _dateTimeHelper.ConvertToUtcTime(value, DateTimeKind.Utc);

        convertedTime.Should().Be(new DateTime(2024, 7, 1, 12, 0, 0));
        convertedTime.Kind.Should().Be(DateTimeKind.Utc);
    }

    [TestCase(DateTimeKind.Local)]
    [TestCase(DateTimeKind.Unspecified)]
    public void ConvertToUtcTimeTreatsLocalAndUnspecifiedSourceKindsAsServerLocalTime(DateTimeKind sourceKind)
    {
        var value = new DateTime(2024, 7, 1, 12, 0, 0);
        var expectedTime = DateTime.SpecifyKind(value, DateTimeKind.Local).ToUniversalTime();

        var convertedTime = _dateTimeHelper.ConvertToUtcTime(value, sourceKind);

        convertedTime.Should().Be(expectedTime);
        convertedTime.Kind.Should().Be(DateTimeKind.Utc);
        _dateTimeHelper.ConvertToUtcTime(DateTime.SpecifyKind(value, sourceKind)).Should().Be(expectedTime);
    }

    [TestCase("2024-07-01T12:00:00")]
    [TestCase("2024-01-15T12:00:00")]
    [TestCase("2024-03-10T02:30:00")]
    [TestCase("2024-11-03T01:30:00")]
    [TestCase("2024-03-31T02:30:00")]
    [TestCase("2024-10-27T02:30:00")]
    [TestCase("0001-01-01T00:00:00")]
    [TestCase("9999-12-31T23:59:59.9999999")]
    public void ConvertToUtcTimeTakesUtcValueKindAsUniversalTime(DateTime value)
    {
        var utcValue = DateTime.SpecifyKind(value, DateTimeKind.Utc);

        var convertedTime = _dateTimeHelper.ConvertToUtcTime(utcValue);

        convertedTime.Should().Be(value);
        convertedTime.Kind.Should().Be(DateTimeKind.Utc);
    }

    [TestCase(DateTimeKind.Utc)]
    [TestCase(DateTimeKind.Local)]
    public void ConversionsRejectValueKindThatDoesNotMatchSourceTimeZone(DateTimeKind valueKind)
    {
        var value = DateTime.SpecifyKind(new DateTime(2024, 7, 1, 12, 0, 0), valueKind);
        var newYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        var berlin = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");

        Assert.Throws<ArgumentException>(() => _dateTimeHelper.ConvertToUtcTime(value, newYork)).ParamName.Should().Be("sourceTimeZone");
        Assert.Throws<ArgumentException>(() => _dateTimeHelper.ConvertToUserTime(value, newYork, berlin)).ParamName.Should().Be("sourceTimeZone");
    }

    [Test]
    public void ConversionsAcceptValueKindThatMatchesSourceTimeZone()
    {
        var newYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
        var utcValue = new DateTime(2024, 7, 1, 12, 0, 0, DateTimeKind.Utc);
        var localValue = new DateTime(2024, 7, 1, 12, 0, 0, DateTimeKind.Local);

        _dateTimeHelper.ConvertToUtcTime(utcValue, TimeZoneInfo.Utc).Should().Be(utcValue);
        _dateTimeHelper.ConvertToUtcTime(localValue, TimeZoneInfo.Local).Should().Be(localValue.ToUniversalTime());
        _dateTimeHelper.ConvertToUserTime(utcValue, TimeZoneInfo.Utc, newYork).Should().Be(new DateTime(2024, 7, 1, 8, 0, 0));
        _dateTimeHelper.ConvertToUserTime(localValue, TimeZoneInfo.Local, TimeZoneInfo.Utc).Should().Be(localValue.ToUniversalTime());
    }

    [TestCase("2024-07-01T12:00:00", "2024-07-01T08:00:00")]
    [TestCase("2024-01-15T12:00:00", "2024-01-15T07:00:00")]
    public async Task ConvertToUserTimeConvertsUtcSourceKindToDefaultStoreTimeZone(DateTime utcTime, DateTime expectedTime)
    {
        var dateTimeHelper = CreateDateTimeHelper(false, "America/New_York", "Europe/Berlin");

        var convertedTime = await dateTimeHelper.ConvertToUserTimeAsync(utcTime, DateTimeKind.Utc);

        convertedTime.Should().Be(expectedTime);
        convertedTime.Kind.Should().Be(DateTimeKind.Unspecified);
        (await dateTimeHelper.ConvertToUserTimeAsync(DateTime.SpecifyKind(utcTime, DateTimeKind.Utc))).Should().Be(expectedTime);
    }

    [TestCase(DateTimeKind.Local)]
    [TestCase(DateTimeKind.Unspecified)]
    public async Task ConvertToUserTimeTreatsLocalAndUnspecifiedSourceKindsAsServerLocalTime(DateTimeKind sourceKind)
    {
        var value = new DateTime(2024, 7, 1, 12, 0, 0);
        var dateTimeHelper = CreateDateTimeHelper(false, "America/New_York", null);

        var convertedTime = await dateTimeHelper.ConvertToUserTimeAsync(value, sourceKind);

        convertedTime.Should().Be(DateTime.SpecifyKind(value, DateTimeKind.Local).ToUniversalTime().AddHours(-4));
    }

    [TestCase(true, "Europe/Berlin", "2024-07-01T14:00:00")]
    [TestCase(true, "Invalid/Zone", "2024-07-01T08:00:00")]
    [TestCase(true, null, "2024-07-01T08:00:00")]
    [TestCase(false, "Europe/Berlin", "2024-07-01T08:00:00")]
    public async Task ConvertToUserTimeUsesCurrentCustomerTimeZoneOnlyWhenAllowedAndValid(bool allowCustomersToSetTimeZone, string currentCustomerTimeZoneId, DateTime expectedTime)
    {
        var dateTimeHelper = CreateDateTimeHelper(allowCustomersToSetTimeZone, "America/New_York", currentCustomerTimeZoneId);

        var convertedTime = await dateTimeHelper.ConvertToUserTimeAsync(new DateTime(2024, 7, 1, 12, 0, 0), DateTimeKind.Utc);

        convertedTime.Should().Be(expectedTime);
    }

    [TestCase(null, typeof(ArgumentNullException))]
    [TestCase("", typeof(TimeZoneNotFoundException))]
    [TestCase(" ", typeof(TimeZoneNotFoundException))]
    [TestCase("Invalid/Zone", typeof(TimeZoneNotFoundException))]
    public void FindTimeZoneByIdThrowsForMissingOrUnknownId(string timeZoneId, Type expectedExceptionType)
    {
        var dateTimeHelper = new TimeZoneLookupDateTimeHelper();

        Assert.Throws(expectedExceptionType, () => dateTimeHelper.FindTimeZone(timeZoneId));
    }

    [TestCase("Europe/Berlin", 2, 1)]
    [TestCase("W. Europe Standard Time", 2, 1)]
    [TestCase("America/New_York", -4, -5)]
    [TestCase("Eastern Standard Time", -4, -5)]
    public async Task GetCustomerTimeZoneResolvesIanaAndWindowsIds(string customerTimeZoneId, int summerOffsetHours, int winterOffsetHours)
    {
        var dateTimeHelper = CreateDateTimeHelper(true, "Asia/Tokyo", null);

        var timeZone = await dateTimeHelper.GetCustomerTimeZoneAsync(new Customer { TimeZoneId = customerTimeZoneId });

        timeZone.Id.Should().Be(customerTimeZoneId);
        timeZone.GetUtcOffset(new DateTime(2024, 7, 1, 12, 0, 0)).Should().Be(TimeSpan.FromHours(summerOffsetHours));
        timeZone.GetUtcOffset(new DateTime(2024, 1, 15, 12, 0, 0)).Should().Be(TimeSpan.FromHours(winterOffsetHours));
    }

    [TestCase(true, null)]
    [TestCase(true, "")]
    [TestCase(true, " ")]
    [TestCase(false, "Europe/Berlin")]
    [TestCase(false, "Invalid/Zone")]
    public async Task GetCustomerTimeZoneFallsBackToDefaultStoreTimeZone(bool allowCustomersToSetTimeZone, string customerTimeZoneId)
    {
        var dateTimeHelper = CreateDateTimeHelper(allowCustomersToSetTimeZone, "America/New_York", null);

        var timeZone = await dateTimeHelper.GetCustomerTimeZoneAsync(new Customer { TimeZoneId = customerTimeZoneId });

        timeZone.Id.Should().Be("America/New_York");
    }

    [Test]
    public async Task GetCustomerTimeZoneFallsBackToDefaultStoreTimeZoneForInvalidStoredId()
    {
        var originalTimeZoneId = _customer.TimeZoneId;

        try
        {
            _customer.TimeZoneId = "Invalid/Zone";
            await _customerService.UpdateCustomerAsync(_customer);

            var storedCustomer = await _customerService.GetCustomerByIdAsync(_customer.Id);
            var timeZone = await CreateDateTimeHelper(true, "America/New_York", null).GetCustomerTimeZoneAsync(storedCustomer);

            storedCustomer.TimeZoneId.Should().Be("Invalid/Zone");
            timeZone.Id.Should().Be("America/New_York");
        }
        finally
        {
            _customer.TimeZoneId = originalTimeZoneId;
            await _customerService.UpdateCustomerAsync(_customer);
        }
    }

    [Test]
    public async Task GetCustomerTimeZoneReturnsDefaultStoreTimeZoneForNullCustomer()
    {
        var timeZone = await CreateDateTimeHelper(true, "America/New_York", "Europe/Berlin").GetCustomerTimeZoneAsync(null);

        timeZone.Id.Should().Be("America/New_York");
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("Invalid/Zone")]
    public async Task DefaultStoreTimeZoneFallsBackToServerLocalTimeZone(string defaultStoreTimeZoneId)
    {
        var dateTimeHelper = CreateDateTimeHelper(false, defaultStoreTimeZoneId, null);

        dateTimeHelper.DefaultStoreTimeZone.Id.Should().Be(TimeZoneInfo.Local.Id);
        (await dateTimeHelper.GetCustomerTimeZoneAsync(new Customer { TimeZoneId = "Europe/Berlin" })).Id.Should().Be(TimeZoneInfo.Local.Id);
    }

    [TestCase("0001-01-01T00:00:00")]
    [TestCase("9999-12-31T23:59:59.9999999")]
    public void ConvertToUtcTimeKeepsDateTimeRangeLimitsOfUtcSourceKind(DateTime limit)
    {
        var convertedTime = _dateTimeHelper.ConvertToUtcTime(limit, DateTimeKind.Utc);

        convertedTime.Should().Be(limit);
        convertedTime.Kind.Should().Be(DateTimeKind.Utc);
    }

    [TestCase("Europe/Berlin", "America/New_York", "0001-01-01T00:00:00")]
    [TestCase("America/New_York", "Europe/Berlin", "9999-12-31T23:59:59.9999999")]
    public void ConversionsClampToDateTimeRangeLimits(string sourceTimeZoneId, string destinationTimeZoneId, DateTime limit)
    {
        var sourceTimeZone = TimeZoneInfo.FindSystemTimeZoneById(sourceTimeZoneId);
        var destinationTimeZone = TimeZoneInfo.FindSystemTimeZoneById(destinationTimeZoneId);

        _dateTimeHelper.ConvertToUtcTime(limit, sourceTimeZone).Should().Be(limit);
        _dateTimeHelper.ConvertToUserTime(limit, sourceTimeZone, destinationTimeZone).Should().Be(limit);
    }

    [TestCase("America/New_York", "0001-01-01T00:00:00")]
    [TestCase("Europe/Berlin", "9999-12-31T23:59:59.9999999")]
    public async Task ConvertToUserTimeClampsToDateTimeRangeLimits(string defaultStoreTimeZoneId, DateTime limit)
    {
        var convertedTime = await CreateDateTimeHelper(false, defaultStoreTimeZoneId, null).ConvertToUserTimeAsync(limit, DateTimeKind.Utc);

        convertedTime.Should().Be(limit);
    }

    [Test]
    public void GetSystemTimeZonesListsUniqueIdsSortedByOffsetThatResolveByTheirOwnId()
    {
        var systemTimeZones = _dateTimeHelper.GetSystemTimeZones();
        var dateTimeHelper = new TimeZoneLookupDateTimeHelper();

        systemTimeZones.Select(timeZone => timeZone.Id).Should().OnlyHaveUniqueItems();
        systemTimeZones.Should().BeInAscendingOrder(timeZone => timeZone.BaseUtcOffset);
        systemTimeZones.Should().AllSatisfy(timeZone => dateTimeHelper.FindTimeZone(timeZone.Id).BaseUtcOffset.Should().Be(timeZone.BaseUtcOffset));
    }

    private static DateTimeHelper CreateDateTimeHelper(bool allowCustomersToSetTimeZone, string defaultStoreTimeZoneId, string currentCustomerTimeZoneId)
    {
        var workContext = new Mock<IWorkContext>();
        workContext.Setup(context => context.GetCurrentCustomerAsync()).ReturnsAsync(new Customer { TimeZoneId = currentCustomerTimeZoneId });

        return new DateTimeHelper(new DateTimeSettings
        {
            AllowCustomersToSetTimeZone = allowCustomersToSetTimeZone,
            DefaultStoreTimeZoneId = defaultStoreTimeZoneId
        }, workContext.Object);
    }

    private class TimeZoneLookupDateTimeHelper : DateTimeHelper
    {
        public TimeZoneLookupDateTimeHelper() : base(new DateTimeSettings(), Mock.Of<IWorkContext>())
        {
        }

        public TimeZoneInfo FindTimeZone(string id)
        {
            return FindTimeZoneById(id);
        }
    }
}