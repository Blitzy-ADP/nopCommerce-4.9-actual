using System.ComponentModel;
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using FluentAssertions;
using Nop.Core.ComponentModel;
using NUnit.Framework;

namespace Nop.Tests.Nop.Core.Tests.ComponentModel;

[TestFixture]
public class GenericListTypeConverter
{
    [OneTimeSetUp]
    public void SetUp()
    {
        TypeDescriptor.AddAttributes(typeof(List<int>),
            new TypeConverterAttribute(typeof(GenericListTypeConverter<int>)));
        TypeDescriptor.AddAttributes(typeof(List<string>),
            new TypeConverterAttribute(typeof(GenericListTypeConverter<string>)));
    }

    [Test]
    public void CanGetIntListTypeConverter()
    {
        var converter = TypeDescriptor.GetConverter(typeof(List<int>));
        converter.Should().BeOfType<GenericListTypeConverter<int>>();
    }

    [Test]
    public void CanGetStringListTypeConverter()
    {
        var converter = TypeDescriptor.GetConverter(typeof(List<string>));
        converter.Should().BeOfType<GenericListTypeConverter<string>>();
    }

    [Test]
    public void CanGetIntListFromString()
    {
        var items = "10,20,30,40,50";
        var converter = TypeDescriptor.GetConverter(typeof(List<int>));
        var result = converter.ConvertFrom(items) as IList<int>;
        result.Should().NotBeNull();
        result.Count.Should().Be(5);
    }

    [Test]
    public void CanGetStringListFromString()
    {
        var items = "foo, bar, day";
        var converter = TypeDescriptor.GetConverter(typeof(List<string>));
        var result = converter.ConvertFrom(items) as List<string>;
        result.Should().NotBeNull();
        result.Count.Should().Be(3);
    }

    [Test]
    public void CanConvertIntListToString()
    {
        var items = new List<int> { 10, 20, 30, 40, 50 };
        var converter = TypeDescriptor.GetConverter(items.GetType());
        var result = converter.ConvertTo(items, typeof(string)) as string;

        result.Should().NotBeNull();
        result.Should().Be("10,20,30,40,50");
    }

    [Test]
    public void CanConvertStringListToString()
    {
        var items = new List<string> { "foo", "bar", "day" };
        var converter = TypeDescriptor.GetConverter(items.GetType());
        var result = converter.ConvertTo(items, typeof(string)) as string;
        result.Should().NotBeNull();
        result.Should().Be("foo,bar,day");
    }
    
    [Test]
    public void CanConvertNullToString()
    {
        var converter = TypeDescriptor.GetConverter(typeof(List<string>));
        var result = converter.ConvertTo(null, typeof(string)) as string;
        result.Should().NotBeNull();
        result.Should().BeEmpty();
    }

    [TestCase("")]
    [TestCase(null)]
    public void CanGetEmptyListFromNullOrEmptyString(string input)
    {
        TypeDescriptor.GetConverter(typeof(List<int>)).ConvertFrom(input)
            .Should().BeOfType<List<int>>().Which.Should().BeEmpty();
        TypeDescriptor.GetConverter(typeof(List<string>)).ConvertFrom(input)
            .Should().BeOfType<List<string>>().Which.Should().BeEmpty();
        new GenericListTypeConverter<decimal>().ConvertFrom(input)
            .Should().BeOfType<List<decimal>>().Which.Should().BeEmpty();
    }

    [TestCase(" ", "")]
    [TestCase("   ", "")]
    [TestCase("1,2,", "1", "2", "")]
    [TestCase(",1,2", "", "1", "2")]
    [TestCase("1,,2", "1", "", "2")]
    [TestCase(",", "", "")]
    public void CanKeepEmptyItemsInStringList(string input, params string[] expected)
    {
        var converter = TypeDescriptor.GetConverter(typeof(List<string>));

        var result = converter.ConvertFrom(input) as List<string>;

        result.Should().Equal(expected);
    }

    [TestCase(" ")]
    [TestCase("   ")]
    [TestCase("1,2,")]
    [TestCase(",1,2")]
    [TestCase("1,,2")]
    [TestCase(",")]
    public void CannotGetNumericListFromStringWithEmptyItem(string input)
    {
        TypeDescriptor.GetConverter(typeof(List<int>))
            .Invoking(converter => converter.ConvertFrom(input))
            .Should().Throw<ArgumentException>();
        new GenericListTypeConverter<decimal>()
            .Invoking(converter => converter.ConvertFrom(input))
            .Should().Throw<ArgumentException>();
    }

    [Test]
    public void CanTrimWhitespaceAroundItems()
    {
        var intConverter = TypeDescriptor.GetConverter(typeof(List<int>));
        var stringConverter = TypeDescriptor.GetConverter(typeof(List<string>));
        var decimalConverter = new GenericListTypeConverter<decimal>();

        (intConverter.ConvertFrom(" 1 ,  2 ,3 ") as List<int>).Should().Equal(1, 2, 3);
        (stringConverter.ConvertFrom("\tfoo\n,\r\n bar , \u00A0baz\u00A0") as List<string>).Should().Equal("foo", "bar", "baz");
        (decimalConverter.ConvertFrom(" 1.5 , -2 ") as List<decimal>).Should().Equal(1.5M, -2M);
    }

    [Test]
    public void CanGetSingleItemList()
    {
        var intConverter = TypeDescriptor.GetConverter(typeof(List<int>));

        (intConverter.ConvertFrom("42") as List<int>).Should().Equal(42);
        (TypeDescriptor.GetConverter(typeof(List<string>)).ConvertFrom("solo") as List<string>).Should().Equal("solo");
        (new GenericListTypeConverter<decimal>().ConvertFrom("0.5") as List<decimal>).Should().Equal(0.5M);
        intConverter.ConvertTo(new List<int> { 42 }, typeof(string)).Should().Be("42");
    }

    [Test]
    public void CanKeepDuplicateItemsInOrder()
    {
        var intConverter = TypeDescriptor.GetConverter(typeof(List<int>));
        var stringConverter = TypeDescriptor.GetConverter(typeof(List<string>));

        (intConverter.ConvertFrom("3,1,3,2,1") as List<int>).Should().Equal(3, 1, 3, 2, 1);
        (stringConverter.ConvertFrom("b,a,b,B") as List<string>).Should().Equal("b", "a", "b", "B");
        intConverter.ConvertTo(new List<int> { 3, 1, 3, 2, 1 }, typeof(string)).Should().Be("3,1,3,2,1");
    }

    [Test]
    public void CanRoundTripUnicodeStringItems()
    {
        var converter = TypeDescriptor.GetConverter(typeof(List<string>));

        var result = converter.ConvertFrom("é, 日本 ,🚚,İı") as List<string>;

        result.Should().Equal("é", "日本", "🚚", "İı");
        converter.ConvertTo(result, typeof(string)).Should().Be("é,日本,🚚,İı");
    }

    [Test]
    public void CanGetIntListWithBoundaryValues()
    {
        var converter = TypeDescriptor.GetConverter(typeof(List<int>));

        var result = converter.ConvertFrom("2147483647,-2147483648,0,-0,+7") as List<int>;

        result.Should().Equal(int.MaxValue, int.MinValue, 0, 0, 7);
        converter.ConvertTo(result, typeof(string)).Should().Be("2147483647,-2147483648,0,0,7");
    }

    [TestCase("2147483648")]
    [TestCase("-2147483649")]
    [TestCase("1,2147483648")]
    public void CannotGetIntListWithOutOfRangeItem(string input)
    {
        TypeDescriptor.GetConverter(typeof(List<int>))
            .Invoking(converter => converter.ConvertFrom(input))
            .Should().Throw<ArgumentException>().WithInnerException<OverflowException>();
    }

    [Test]
    public void CanGetDecimalListWithBoundaryValues()
    {
        var converter = new GenericListTypeConverter<decimal>();

        var result = converter.ConvertFrom("79228162514264337593543950335,-79228162514264337593543950335,0.0000000000000000000000000001,1e3") as List<decimal>;

        result.Should().Equal(decimal.MaxValue, decimal.MinValue, 0.0000000000000000000000000001M, 1000M);
    }

    [Test]
    public void CannotGetDecimalListWithOutOfRangeItem()
    {
        new GenericListTypeConverter<decimal>()
            .Invoking(converter => converter.ConvertFrom("1,79228162514264337593543950336"))
            .Should().Throw<ArgumentException>().WithInnerException<OverflowException>();
    }

    [TestCase("abc")]
    [TestCase("1,abc,3")]
    [TestCase("1.5")]
    public void CannotGetIntListWithUnconvertibleItem(string input)
    {
        TypeDescriptor.GetConverter(typeof(List<int>))
            .Invoking(converter => converter.ConvertFrom(input))
            .Should().Throw<ArgumentException>().WithInnerException<FormatException>();
    }

    [TestCase("abc")]
    [TestCase("1,abc,3")]
    [TestCase("0x1F")]
    public void CannotGetDecimalListWithUnconvertibleItem(string input)
    {
        new GenericListTypeConverter<decimal>()
            .Invoking(converter => converter.ConvertFrom(input))
            .Should().Throw<ArgumentException>().WithInnerException<FormatException>();
    }

    [Test]
    public void CanGetIntListFromHexadecimalItems()
    {
        var result = TypeDescriptor.GetConverter(typeof(List<int>)).ConvertFrom("0x1F,#10,&h10") as List<int>;

        result.Should().Equal(31, 16, 16);
    }

    [TestCase("de-DE")]
    [TestCase("fr-FR")]
    public void CanConvertDecimalListInvariantlyUnderCurrentCulture(string cultureName)
    {
        var converter = new GenericListTypeConverter<decimal>();
        var previousCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(cultureName);

            (converter.ConvertFrom("1.5,-2.25") as List<decimal>).Should().Equal(1.5M, -2.25M);
            (converter.ConvertFrom(null, CultureInfo.InvariantCulture, "1.5,-2.25") as List<decimal>).Should().Equal(1.5M, -2.25M);
            (converter.ConvertFrom(null, CultureInfo.CurrentCulture, "1.5,-2.25") as List<decimal>).Should().Equal(1.5M, -2.25M);
            converter.ConvertTo(new List<decimal> { 1.5M, -2.25M, 1000M }, typeof(string)).Should().Be("1.5,-2.25,1000");
            converter.ConvertTo(null, CultureInfo.CurrentCulture, new List<decimal> { 1.5M }, typeof(string)).Should().Be("1.5");
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    [Test]
    public void CanSplitCultureFormattedDecimalAtSeparator()
    {
        var result = new GenericListTypeConverter<decimal>().ConvertFrom("1.000,5") as List<decimal>;

        result.Should().Equal(1M, 5M);
    }

    [Test]
    public void CanConvertEmptyListToEmptyString()
    {
        TypeDescriptor.GetConverter(typeof(List<int>)).ConvertTo(new List<int>(), typeof(string)).Should().Be(string.Empty);
        TypeDescriptor.GetConverter(typeof(List<string>)).ConvertTo(new List<string>(), typeof(string)).Should().Be(string.Empty);
        new GenericListTypeConverter<decimal>().ConvertTo(new List<decimal>(), typeof(string)).Should().Be(string.Empty);
    }

    [Test]
    public void CanConvertNullNumericListToEmptyString()
    {
        TypeDescriptor.GetConverter(typeof(List<int>)).ConvertTo(null, typeof(string)).Should().Be(string.Empty);
        new GenericListTypeConverter<decimal>().ConvertTo(null, typeof(string)).Should().Be(string.Empty);
    }

    [Test]
    public void CanConvertStringListWithNullAndEmptyItemsToString()
    {
        var converter = TypeDescriptor.GetConverter(typeof(List<string>));

        converter.ConvertTo(new List<string> { "a", null, string.Empty, "b" }, typeof(string)).Should().Be("a,,,b");
    }

    [Test]
    public void CanConvertDecimalListToStringKeepingScale()
    {
        var converter = new GenericListTypeConverter<decimal>();

        converter.ConvertTo(new List<decimal> { 7.00M, 0.10M, -0.5M, 0M }, typeof(string)).Should().Be("7.00,0.10,-0.5,0");
    }

    [Test]
    public void CanConvertIntArrayToString()
    {
        TypeDescriptor.GetConverter(typeof(List<int>)).ConvertTo(new[] { 1, 2 }, typeof(string)).Should().Be("1,2");
    }

    [TestCase(typeof(string), true)]
    [TestCase(typeof(InstanceDescriptor), true)]
    [TestCase(typeof(int), false)]
    [TestCase(typeof(List<int>), false)]
    public void CanCheckConvertFromSourceType(Type sourceType, bool expected)
    {
        TypeDescriptor.GetConverter(typeof(List<int>)).CanConvertFrom(sourceType).Should().Be(expected);
        TypeDescriptor.GetConverter(typeof(List<string>)).CanConvertFrom(sourceType).Should().Be(expected);
        new GenericListTypeConverter<decimal>().CanConvertFrom(sourceType).Should().Be(expected);
    }

    [TestCase(typeof(string), true)]
    [TestCase(typeof(InstanceDescriptor), false)]
    [TestCase(typeof(int), false)]
    [TestCase(typeof(List<int>), false)]
    public void CanCheckConvertToDestinationType(Type destinationType, bool expected)
    {
        TypeDescriptor.GetConverter(typeof(List<int>)).CanConvertTo(destinationType).Should().Be(expected);
        TypeDescriptor.GetConverter(typeof(List<string>)).CanConvertTo(destinationType).Should().Be(expected);
        new GenericListTypeConverter<decimal>().CanConvertTo(destinationType).Should().Be(expected);
    }

    [Test]
    public void CannotConvertFromNonStringValue()
    {
        TypeDescriptor.GetConverter(typeof(List<int>))
            .Invoking(converter => converter.ConvertFrom(5))
            .Should().Throw<NotSupportedException>();
        TypeDescriptor.GetConverter(typeof(List<string>))
            .Invoking(converter => converter.ConvertFrom(new List<string> { "a" }))
            .Should().Throw<NotSupportedException>();
        new GenericListTypeConverter<decimal>()
            .Invoking(converter => converter.ConvertFrom(1.5M))
            .Should().Throw<NotSupportedException>();
    }

    [TestCase(typeof(int))]
    [TestCase(typeof(object))]
    [TestCase(typeof(List<int>))]
    public void CannotConvertToNonStringType(Type destinationType)
    {
        TypeDescriptor.GetConverter(typeof(List<int>))
            .Invoking(converter => converter.ConvertTo(new List<int> { 1 }, destinationType))
            .Should().Throw<NotSupportedException>();
    }
}