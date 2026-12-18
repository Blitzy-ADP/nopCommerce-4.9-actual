using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using FluentAssertions;
using Nop.Core.Domain.Shipping;
using NUnit.Framework;

namespace Nop.Tests.Nop.Core.Tests.Domain.Shipping;

[TestFixture]
public class ShippingOptionListTypeConverterTests
{
    [OneTimeSetUp]
    public void SetUp()
    {
        TypeDescriptor.AddAttributes(typeof(List<ShippingOption>),
            new TypeConverterAttribute(typeof(ShippingOptionListTypeConverter)));
    }

    [Test]
    public void CanGetTypeConverter()
    {
        var converter = TypeDescriptor.GetConverter(typeof(List<ShippingOption>));
        converter.GetType().Should().Be(typeof(ShippingOptionListTypeConverter));
    }

    [Test]
    public void CanConvertShippingOptionListToStringAndBack()
    {
        var shippingOptionsInput = new List<ShippingOption>
        {
            new() {
                Name = "a1",
                Description = "a2",
                Rate = 3.57M,
                ShippingRateComputationMethodSystemName = "a4"
            },
            new() {
                Name = "b1",
                Description = "b2",
                Rate = 7.00M,
                ShippingRateComputationMethodSystemName = "b4"
            }
        };

        var converter = TypeDescriptor.GetConverter(shippingOptionsInput.GetType());
        var result = converter.ConvertTo(shippingOptionsInput, typeof(string)) as string;

        var shippingOptionsOutput = converter.ConvertFrom(result) as List<ShippingOption>;
        shippingOptionsOutput.Should().NotBeNull();
        shippingOptionsOutput.Count.Should().Be(2);
        shippingOptionsOutput[0].Name.Should().Be("a1");
        shippingOptionsOutput[0].Description.Should().Be("a2");
        shippingOptionsOutput[0].Rate.Should().Be(3.57M);
        shippingOptionsOutput[0].ShippingRateComputationMethodSystemName.Should().Be("a4");

        shippingOptionsOutput[1].Name.Should().Be("b1");
        shippingOptionsOutput[1].Description.Should().Be("b2");
        shippingOptionsOutput[1].Rate.Should().Be(7.00M);
        shippingOptionsOutput[1].ShippingRateComputationMethodSystemName.Should().Be("b4");
    }

    [Test]
    public void CanRoundTripEmptyList()
    {
        var converter = TypeDescriptor.GetConverter(typeof(List<ShippingOption>));

        var result = converter.ConvertTo(new List<ShippingOption>(), typeof(string)) as string;

        result.Should().Contain("<ArrayOfShippingOption");
        converter.ConvertFrom(result).Should().BeOfType<List<ShippingOption>>().Which.Should().BeEmpty();
    }

    [Test]
    public void CanKeepOrderAndDuplicatesOnRoundTrip()
    {
        var converter = TypeDescriptor.GetConverter(typeof(List<ShippingOption>));
        var shippingOptionsInput = new List<ShippingOption>
        {
            new() { Name = "b", Rate = 2M },
            new() { Name = "a", Rate = 1M },
            new() { Name = "b", Rate = 2M },
            new() { Name = "c", Rate = 0M }
        };

        var shippingOptionsOutput = converter.ConvertFrom(converter.ConvertTo(shippingOptionsInput, typeof(string))) as List<ShippingOption>;

        shippingOptionsOutput.Select(option => option.Name).Should().Equal("b", "a", "b", "c");
        shippingOptionsOutput.Select(option => option.Rate).Should().Equal(2M, 1M, 2M, 0M);
    }

    [Test]
    public void CanRoundTripNullElement()
    {
        var converter = TypeDescriptor.GetConverter(typeof(List<ShippingOption>));
        var shippingOptionsInput = new List<ShippingOption> { new() { Name = "first" }, null, new() { Name = "last" } };

        var shippingOptionsOutput = converter.ConvertFrom(converter.ConvertTo(shippingOptionsInput, typeof(string))) as List<ShippingOption>;

        shippingOptionsOutput.Should().HaveCount(3);
        shippingOptionsOutput[0].Name.Should().Be("first");
        shippingOptionsOutput[1].Should().BeNull();
        shippingOptionsOutput[2].Name.Should().Be("last");
    }

    [TestCase("Ünïcødé 日本 🚚 İı")]
    [TestCase("<b>Express</b> & <i>Overnight</i>")]
    [TestCase("\"Double\" and 'single' quotes")]
    [TestCase("&amp; &lt;already&gt; escaped &#x41;")]
    [TestCase("a]]>b")]
    public void CanRoundTripTextWithSpecialCharacters(string text)
    {
        var converter = TypeDescriptor.GetConverter(typeof(List<ShippingOption>));
        var shippingOptionsInput = new List<ShippingOption>
        {
            new() {
                Name = text,
                Description = text,
                ShippingRateComputationMethodSystemName = text
            }
        };

        var shippingOptionsOutput = converter.ConvertFrom(converter.ConvertTo(shippingOptionsInput, typeof(string))) as List<ShippingOption>;

        shippingOptionsOutput.Should().HaveCount(1);
        shippingOptionsOutput[0].Name.Should().Be(text);
        shippingOptionsOutput[0].Description.Should().Be(text);
        shippingOptionsOutput[0].ShippingRateComputationMethodSystemName.Should().Be(text);
    }

    [Test]
    public void CanRoundTripLineBreaksNormalizedToLineFeeds()
    {
        var converter = TypeDescriptor.GetConverter(typeof(List<ShippingOption>));
        var shippingOptionsInput = new List<ShippingOption>
        {
            new() { Description = "line1\nline2\n" },
            new() { Description = "line1\r\nline2\rline3" }
        };

        var shippingOptionsOutput = converter.ConvertFrom(converter.ConvertTo(shippingOptionsInput, typeof(string))) as List<ShippingOption>;

        shippingOptionsOutput.Select(option => option.Description).Should().Equal("line1\nline2\n", "line1\nline2\nline3");
    }

    [Test]
    public void CanRoundTripBoundaryRatesAndNullDescriptions()
    {
        var converter = TypeDescriptor.GetConverter(typeof(List<ShippingOption>));
        var shippingOptionsInput = new List<ShippingOption>
        {
            new() { Name = "zero", Rate = 0M },
            new() { Name = "negative", Rate = -12.5M },
            new() { Name = "precise", Rate = 1.2345678901234567890123456789M },
            new() { Name = "max", Rate = decimal.MaxValue },
            new() { Name = "min", Rate = decimal.MinValue },
            new() { Name = "smallest", Rate = 0.0000000000000000000000000001M }
        };

        var shippingOptionsOutput = converter.ConvertFrom(converter.ConvertTo(shippingOptionsInput, typeof(string))) as List<ShippingOption>;

        shippingOptionsOutput.Select(option => option.Rate).Should().Equal(0M, -12.5M, 1.2345678901234567890123456789M, decimal.MaxValue, decimal.MinValue, 0.0000000000000000000000000001M);
        shippingOptionsOutput.Should().OnlyContain(option => option.Description == null);
    }

    [TestCase("de-DE")]
    [TestCase("fr-FR")]
    public void CanRoundTripRatesUnderCommaDecimalCulture(string cultureName)
    {
        var converter = TypeDescriptor.GetConverter(typeof(List<ShippingOption>));
        var previousCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(cultureName);

            var result = converter.ConvertTo(new List<ShippingOption> { new() { Rate = 1234.5M }, new() { Rate = -0.75M } }, typeof(string)) as string;
            var shippingOptionsOutput = converter.ConvertFrom(result) as List<ShippingOption>;

            result.Should().Contain("<Rate>1234.5</Rate>").And.Contain("<Rate>-0.75</Rate>");
            shippingOptionsOutput.Select(option => option.Rate).Should().Equal(1234.5M, -0.75M);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase("not xml")]
    [TestCase("<ArrayOfShippingOption><ShippingOption>")]
    [TestCase("<Foo />")]
    [TestCase("<arrayofshippingoption />")]
    [TestCase("<ShippingOption><Name>n</Name></ShippingOption>")]
    [TestCase("<ArrayOfShippingOption><ShippingOption><Rate>1,5</Rate></ShippingOption></ArrayOfShippingOption>")]
    public void CanGetNullFromEmptyOrMalformedString(string input)
    {
        TypeDescriptor.GetConverter(typeof(List<ShippingOption>)).ConvertFrom(input).Should().BeNull();
    }

    [TestCase("<ArrayOfShippingOption />")]
    [TestCase("<ArrayOfShippingOption><ShippingOption><Name>n1</Name></ShippingOption><Unknown /><ShippingOption><Name>n2</Name><Rate>2.5</Rate></ShippingOption></ArrayOfShippingOption>", "n1", "n2")]
    public void CanConvertFromMinimalXml(string input, params string[] expectedNames)
    {
        var shippingOptionsOutput = TypeDescriptor.GetConverter(typeof(List<ShippingOption>)).ConvertFrom(input) as List<ShippingOption>;

        shippingOptionsOutput.Should().NotBeNull();
        shippingOptionsOutput.Select(option => option.Name).Should().Equal(expectedNames);
    }

    [TestCase(null)]
    [TestCase(5)]
    public void CannotConvertFromNonStringValue(object value)
    {
        TypeDescriptor.GetConverter(typeof(List<ShippingOption>))
            .Invoking(converter => converter.ConvertFrom(value))
            .Should().Throw<NotSupportedException>();
    }

    [TestCase(null)]
    [TestCase("text")]
    [TestCase(5)]
    public void CanConvertNonListValueToEmptyString(object value)
    {
        TypeDescriptor.GetConverter(typeof(List<ShippingOption>)).ConvertTo(value, typeof(string)).Should().Be(string.Empty);
    }

    [Test]
    public void CanConvertSingleShippingOptionToEmptyString()
    {
        var converter = TypeDescriptor.GetConverter(typeof(List<ShippingOption>));

        converter.ConvertTo(new ShippingOption { Name = "single" }, typeof(string)).Should().Be(string.Empty);
    }

    [TestCase(typeof(int))]
    [TestCase(typeof(object))]
    [TestCase(typeof(List<ShippingOption>))]
    public void CannotConvertToNonStringType(Type destinationType)
    {
        TypeDescriptor.GetConverter(typeof(List<ShippingOption>))
            .Invoking(converter => converter.ConvertTo(new List<ShippingOption>(), destinationType))
            .Should().Throw<NotSupportedException>();
    }

    [TestCase(typeof(string), true)]
    [TestCase(typeof(InstanceDescriptor), true)]
    [TestCase(typeof(int), false)]
    [TestCase(typeof(List<ShippingOption>), false)]
    public void CanCheckConvertFromSourceType(Type sourceType, bool expected)
    {
        TypeDescriptor.GetConverter(typeof(List<ShippingOption>)).CanConvertFrom(sourceType).Should().Be(expected);
    }

    [TestCase(typeof(string), true)]
    [TestCase(typeof(InstanceDescriptor), false)]
    [TestCase(typeof(int), false)]
    [TestCase(typeof(List<ShippingOption>), false)]
    public void CanCheckConvertToDestinationType(Type destinationType, bool expected)
    {
        TypeDescriptor.GetConverter(typeof(List<ShippingOption>)).CanConvertTo(destinationType).Should().Be(expected);
    }
}