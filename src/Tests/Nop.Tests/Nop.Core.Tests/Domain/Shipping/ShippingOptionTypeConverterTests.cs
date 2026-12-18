using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using FluentAssertions;
using Nop.Core.Domain.Shipping;
using NUnit.Framework;

namespace Nop.Tests.Nop.Core.Tests.Domain.Shipping;

[TestFixture]
public class ShippingOptionTypeConverterTests
{
    [OneTimeSetUp]
    public void SetUp()
    {
        TypeDescriptor.AddAttributes(typeof(ShippingOption),
            new TypeConverterAttribute(typeof(ShippingOptionTypeConverter)));
    }

    [Test]
    public void CanGetTypeConverter()
    {
        var converter = TypeDescriptor.GetConverter(typeof(ShippingOption));
        converter.GetType().Should().Be(typeof(ShippingOptionTypeConverter));
    }

    [Test]
    public void CanConvertShippingOptionToStringAndBack()
    {
        var shippingOptionInput = new ShippingOption
        {
            Name = "1",
            Description = "2",
            Rate = 3.57M,
            ShippingRateComputationMethodSystemName = "4"
        };
        var converter = TypeDescriptor.GetConverter(shippingOptionInput.GetType());
        var result = converter.ConvertTo(shippingOptionInput, typeof(string)) as string;

        var shippingOptionOutput = converter.ConvertFrom(result) as ShippingOption;
        shippingOptionOutput.Should().NotBeNull();
        shippingOptionOutput.Name.Should().Be("1");
        shippingOptionOutput.Description.Should().Be("2");
        shippingOptionOutput.Rate.Should().Be(3.57M);
        shippingOptionOutput.ShippingRateComputationMethodSystemName.Should().Be("4");
    }

    [TestCase("Ünïcødé 日本 🚚 İı")]
    [TestCase("<b>Express</b> & <i>Overnight</i>")]
    [TestCase("\"Double\" and 'single' quotes")]
    [TestCase("&amp; &lt;already&gt; escaped &#x41;")]
    [TestCase("a]]>b")]
    [TestCase("  padded  ")]
    public void CanRoundTripTextWithSpecialCharacters(string text)
    {
        var converter = TypeDescriptor.GetConverter(typeof(ShippingOption));
        var shippingOptionInput = new ShippingOption
        {
            Name = text,
            Description = text,
            ShippingRateComputationMethodSystemName = text
        };

        var shippingOptionOutput = converter.ConvertFrom(converter.ConvertTo(shippingOptionInput, typeof(string))) as ShippingOption;

        shippingOptionOutput.Should().NotBeNull();
        shippingOptionOutput.Name.Should().Be(text);
        shippingOptionOutput.Description.Should().Be(text);
        shippingOptionOutput.ShippingRateComputationMethodSystemName.Should().Be(text);
    }

    [Test]
    public void CanEscapeMarkupInSerializedXml()
    {
        var converter = TypeDescriptor.GetConverter(typeof(ShippingOption));

        var result = converter.ConvertTo(new ShippingOption { Name = "<b>&</b>" }, typeof(string)) as string;

        result.Should().StartWith("<?xml version=\"1.0\" encoding=\"utf-16\"?>");
        result.Should().Contain("<Name>&lt;b&gt;&amp;&lt;/b&gt;</Name>");
        result.Should().NotContain("<b>");
    }

    [Test]
    public void CanRoundTripLineFeedsInDescription()
    {
        var converter = TypeDescriptor.GetConverter(typeof(ShippingOption));
        var shippingOptionInput = new ShippingOption { Description = "line1\nline2\n\nline4\n" };

        var shippingOptionOutput = converter.ConvertFrom(converter.ConvertTo(shippingOptionInput, typeof(string))) as ShippingOption;

        shippingOptionOutput.Description.Should().Be("line1\nline2\n\nline4\n");
    }

    [Test]
    public void CanNormalizeCarriageReturnsToLineFeedsInDescription()
    {
        var converter = TypeDescriptor.GetConverter(typeof(ShippingOption));
        var shippingOptionInput = new ShippingOption { Description = "line1\r\nline2\rline3" };

        var shippingOptionOutput = converter.ConvertFrom(converter.ConvertTo(shippingOptionInput, typeof(string))) as ShippingOption;

        shippingOptionOutput.Description.Should().Be("line1\nline2\nline3");
    }

    [Test]
    public void CanRoundTripNullDescription()
    {
        var converter = TypeDescriptor.GetConverter(typeof(ShippingOption));
        var shippingOptionInput = new ShippingOption { Name = "Ground", Description = null };

        var shippingOptionOutput = converter.ConvertFrom(converter.ConvertTo(shippingOptionInput, typeof(string))) as ShippingOption;

        shippingOptionOutput.Name.Should().Be("Ground");
        shippingOptionOutput.Description.Should().BeNull();
    }

    [Test]
    public void CanRoundTripEmptyStrings()
    {
        var converter = TypeDescriptor.GetConverter(typeof(ShippingOption));
        var shippingOptionInput = new ShippingOption
        {
            Name = string.Empty,
            Description = string.Empty,
            ShippingRateComputationMethodSystemName = string.Empty
        };

        var shippingOptionOutput = converter.ConvertFrom(converter.ConvertTo(shippingOptionInput, typeof(string))) as ShippingOption;

        shippingOptionOutput.Name.Should().Be(string.Empty);
        shippingOptionOutput.Description.Should().Be(string.Empty);
        shippingOptionOutput.ShippingRateComputationMethodSystemName.Should().Be(string.Empty);
    }

    [TestCase("0")]
    [TestCase("0.00")]
    [TestCase("-0.01")]
    [TestCase("-12.5")]
    [TestCase("7.00")]
    [TestCase("1.2345678901234567890123456789")]
    [TestCase("0.0000000000000000000000000001")]
    [TestCase("79228162514264337593543950335")]
    [TestCase("-79228162514264337593543950335")]
    public void CanRoundTripRate(string rate)
    {
        var converter = TypeDescriptor.GetConverter(typeof(ShippingOption));
        var expected = decimal.Parse(rate, CultureInfo.InvariantCulture);

        var shippingOptionOutput = converter.ConvertFrom(converter.ConvertTo(new ShippingOption { Rate = expected }, typeof(string))) as ShippingOption;

        shippingOptionOutput.Rate.Should().Be(expected);
        shippingOptionOutput.Rate.ToString(CultureInfo.InvariantCulture).Should().Be(rate);
    }

    [Test]
    public void CanRoundTripDefaultShippingOption()
    {
        var converter = TypeDescriptor.GetConverter(typeof(ShippingOption));

        var shippingOptionOutput = converter.ConvertFrom(converter.ConvertTo(new ShippingOption(), typeof(string))) as ShippingOption;

        shippingOptionOutput.Should().NotBeNull();
        shippingOptionOutput.Name.Should().BeNull();
        shippingOptionOutput.Description.Should().BeNull();
        shippingOptionOutput.ShippingRateComputationMethodSystemName.Should().BeNull();
        shippingOptionOutput.Rate.Should().Be(0M);
        shippingOptionOutput.TransitDays.Should().BeNull();
        shippingOptionOutput.IsPickupInStore.Should().BeFalse();
        shippingOptionOutput.DisplayOrder.Should().BeNull();
    }

    [TestCase(0, int.MinValue)]
    [TestCase(int.MaxValue, -1)]
    public void CanRoundTripNullableMembers(int transitDays, int displayOrder)
    {
        var converter = TypeDescriptor.GetConverter(typeof(ShippingOption));
        var shippingOptionInput = new ShippingOption
        {
            TransitDays = transitDays,
            DisplayOrder = displayOrder,
            IsPickupInStore = true
        };

        var shippingOptionOutput = converter.ConvertFrom(converter.ConvertTo(shippingOptionInput, typeof(string))) as ShippingOption;

        shippingOptionOutput.TransitDays.Should().Be(transitDays);
        shippingOptionOutput.DisplayOrder.Should().Be(displayOrder);
        shippingOptionOutput.IsPickupInStore.Should().BeTrue();
    }

    [TestCase("de-DE")]
    [TestCase("fr-FR")]
    public void CanRoundTripRateUnderCommaDecimalCulture(string cultureName)
    {
        var converter = TypeDescriptor.GetConverter(typeof(ShippingOption));
        var previousCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(cultureName);

            var result = converter.ConvertTo(new ShippingOption { Rate = 1234.5M }, typeof(string)) as string;
            var shippingOptionOutput = converter.ConvertFrom(result) as ShippingOption;

            result.Should().Contain("<Rate>1234.5</Rate>");
            shippingOptionOutput.Rate.Should().Be(1234.5M);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("not xml")]
    [TestCase("<ShippingOption><Name>x")]
    [TestCase("<Foo />")]
    [TestCase("<shippingoption />")]
    [TestCase("<ArrayOfShippingOption />")]
    [TestCase("<ShippingOption><Rate>abc</Rate></ShippingOption>")]
    [TestCase("<ShippingOption><Rate>1,5</Rate></ShippingOption>")]
    [TestCase("<ShippingOption><TransitDays>2.5</TransitDays></ShippingOption>")]
    [TestCase("<ShippingOption><IsPickupInStore>yes</IsPickupInStore></ShippingOption>")]
    public void CanGetNullFromEmptyOrMalformedString(string input)
    {
        TypeDescriptor.GetConverter(typeof(ShippingOption)).ConvertFrom(input).Should().BeNull();
    }

    [Test]
    public void CanConvertFromMinimalXmlIgnoringUnknownElements()
    {
        var converter = TypeDescriptor.GetConverter(typeof(ShippingOption));

        var shippingOptionOutput = converter.ConvertFrom("<ShippingOption><Unknown>1</Unknown><Name>Ground</Name><Rate>2.5</Rate></ShippingOption>") as ShippingOption;

        shippingOptionOutput.Should().NotBeNull();
        shippingOptionOutput.Name.Should().Be("Ground");
        shippingOptionOutput.Rate.Should().Be(2.5M);
        shippingOptionOutput.Description.Should().BeNull();
        shippingOptionOutput.TransitDays.Should().BeNull();
    }

    [Test]
    public void CanConvertFromPersistedXml()
    {
        var converter = TypeDescriptor.GetConverter(typeof(ShippingOption));
        var persisted = "<?xml version=\"1.0\" encoding=\"utf-16\"?>\n"
            + "<ShippingOption xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" xmlns:xsd=\"http://www.w3.org/2001/XMLSchema\">\n"
            + "  <ShippingRateComputationMethodSystemName>Shipping.FixedByWeightByTotal</ShippingRateComputationMethodSystemName>\n"
            + "  <Rate>12.50</Rate>\n"
            + "  <Name>Next Day Air &amp; more</Name>\n"
            + "  <TransitDays xsi:nil=\"true\" />\n"
            + "  <IsPickupInStore>true</IsPickupInStore>\n"
            + "  <DisplayOrder>3</DisplayOrder>\n"
            + "</ShippingOption>";

        var shippingOptionOutput = converter.ConvertFrom(persisted) as ShippingOption;

        shippingOptionOutput.Should().NotBeNull();
        shippingOptionOutput.ShippingRateComputationMethodSystemName.Should().Be("Shipping.FixedByWeightByTotal");
        shippingOptionOutput.Rate.Should().Be(12.50M);
        shippingOptionOutput.Name.Should().Be("Next Day Air & more");
        shippingOptionOutput.Description.Should().BeNull();
        shippingOptionOutput.TransitDays.Should().BeNull();
        shippingOptionOutput.IsPickupInStore.Should().BeTrue();
        shippingOptionOutput.DisplayOrder.Should().Be(3);
    }

    [TestCase(null)]
    [TestCase(5)]
    public void CannotConvertFromNonStringValue(object value)
    {
        TypeDescriptor.GetConverter(typeof(ShippingOption))
            .Invoking(converter => converter.ConvertFrom(value))
            .Should().Throw<NotSupportedException>();
    }

    [TestCase(null)]
    [TestCase("text")]
    [TestCase(5)]
    public void CanConvertNonShippingOptionValueToEmptyString(object value)
    {
        TypeDescriptor.GetConverter(typeof(ShippingOption)).ConvertTo(value, typeof(string)).Should().Be(string.Empty);
    }

    [TestCase(typeof(int))]
    [TestCase(typeof(object))]
    [TestCase(typeof(ShippingOption))]
    public void CannotConvertToNonStringType(Type destinationType)
    {
        TypeDescriptor.GetConverter(typeof(ShippingOption))
            .Invoking(converter => converter.ConvertTo(new ShippingOption(), destinationType))
            .Should().Throw<NotSupportedException>();
    }

    [TestCase(typeof(string), true)]
    [TestCase(typeof(InstanceDescriptor), true)]
    [TestCase(typeof(int), false)]
    [TestCase(typeof(ShippingOption), false)]
    public void CanCheckConvertFromSourceType(Type sourceType, bool expected)
    {
        TypeDescriptor.GetConverter(typeof(ShippingOption)).CanConvertFrom(sourceType).Should().Be(expected);
    }

    [TestCase(typeof(string), true)]
    [TestCase(typeof(InstanceDescriptor), false)]
    [TestCase(typeof(int), false)]
    [TestCase(typeof(ShippingOption), false)]
    public void CanCheckConvertToDestinationType(Type destinationType, bool expected)
    {
        TypeDescriptor.GetConverter(typeof(ShippingOption)).CanConvertTo(destinationType).Should().Be(expected);
    }
}