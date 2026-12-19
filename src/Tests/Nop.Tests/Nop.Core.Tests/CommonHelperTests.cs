using FluentAssertions;
using Nop.Core;
using NUnit.Framework;

namespace Nop.Tests.Nop.Core.Tests;

[TestFixture]
public class CommonHelperTests
{
    [Test]
    public void CanGetTypedValue()
    {
        CommonHelper.To<int>("1000").Should().BeOfType(typeof(int));
        CommonHelper.To<int>("1000").Should().Be(1000);
    }

    [TestCase(null, 5, null, null)]
    [TestCase("", 5, null, "")]
    [TestCase("abc", 5, null, "abc")]
    [TestCase("abcde", 5, null, "abcde")]
    [TestCase("abcdefgh", 5, null, "abcde")]
    [TestCase("abcdefgh", 5, "", "abcde")]
    [TestCase("abcdefgh", 5, "...", "ab...")]
    [TestCase("abcde", 5, "...", "abcde")]
    [TestCase("abcdefgh", 3, "...", "...")]
    public void CanEnsureMaximumLength(string str, int maxLength, string postfix, string expected)
    {
        CommonHelper.EnsureMaximumLength(str, maxLength, postfix).Should().Be(expected);
    }

    [Test]
    public void EnsureMaximumLengthShouldThrowWhenPostfixIsLongerThanMaximumLength()
    {
        Action action = () => CommonHelper.EnsureMaximumLength("abcdefgh", 2, "...");
        action.Should().ThrowExactly<ArgumentOutOfRangeException>();
    }

    [TestCase(null, "")]
    [TestCase("", "")]
    [TestCase("abc", "")]
    [TestCase("a1b2c3", "123")]
    [TestCase("+1 (555) 010-9999", "15550109999")]
    [TestCase("١٢٣", "١٢٣")]
    [TestCase("１２３", "１２３")]
    [TestCase("x١y２z3", "١２3")]
    public void CanEnsureNumericOnly(string str, string expected)
    {
        CommonHelper.EnsureNumericOnly(str).Should().Be(expected);
    }

    [TestCase(null, "")]
    [TestCase("", "")]
    [TestCase(" ", " ")]
    [TestCase("a1b2c3", "a1b2c3")]
    [TestCase("١٢٣", "١٢٣")]
    [TestCase("１２３", "１２３")]
    public void CanEnsureNotNull(string str, string expected)
    {
        CommonHelper.EnsureNotNull(str).Should().Be(expected);
    }

    [TestCase(null, null, true)]
    [TestCase(null, "", true)]
    [TestCase("", "", true)]
    [TestCase("a", "", true)]
    [TestCase(null, "b", true)]
    [TestCase("", "b", true)]
    [TestCase("a", " ", false)]
    [TestCase("a", "b", false)]
    public void CanCheckAreNullOrEmpty(string first, string second, bool expected)
    {
        CommonHelper.AreNullOrEmpty(first, second).Should().Be(expected);
    }

    [Test]
    public void AreNullOrEmptyShouldBeFalseWhenNoStringsArePassed()
    {
        CommonHelper.AreNullOrEmpty().Should().BeFalse();
    }

    [Test]
    public void AreNullOrEmptyShouldThrowWhenArrayIsNull()
    {
        Action action = () => CommonHelper.AreNullOrEmpty((string[])null);
        action.Should().ThrowExactly<ArgumentNullException>();
    }

    [Test]
    public void ArraysEqualShouldBeTrueForTwoNullArrays()
    {
        CommonHelper.ArraysEqual<int>(null, null).Should().BeTrue();
    }

    [Test]
    public void ArraysEqualShouldBeFalseForNullAndEmptyArrays()
    {
        CommonHelper.ArraysEqual(null, new int[0]).Should().BeFalse();
        CommonHelper.ArraysEqual(new int[0], null).Should().BeFalse();
    }

    [Test]
    public void ArraysEqualShouldBeTrueForTwoEmptyArrays()
    {
        CommonHelper.ArraysEqual(new int[0], new int[0]).Should().BeTrue();
    }

    [Test]
    public void ArraysEqualShouldBeFalseForArraysOfDifferentLengths()
    {
        CommonHelper.ArraysEqual(new[] { 1, 2 }, new[] { 1, 2, 3 }).Should().BeFalse();
        CommonHelper.ArraysEqual(new[] { 1, 2, 3 }, new[] { 1, 2 }).Should().BeFalse();
    }

    [Test]
    public void ArraysEqualShouldBeTrueForSameReference()
    {
        var array = new[] { 1, 2, 3 };
        CommonHelper.ArraysEqual(array, array).Should().BeTrue();
    }

    [Test]
    public void ArraysEqualShouldBeTrueForEqualContentInDistinctArrays()
    {
        CommonHelper.ArraysEqual(new[] { "a", null, "c" }, new[] { new string('a', 1), null, "c" }).Should().BeTrue();
    }

    [Test]
    public void ArraysEqualShouldBeFalseForSameElementsInDifferentOrder()
    {
        CommonHelper.ArraysEqual(new[] { 1, 2, 3 }, new[] { 3, 2, 1 }).Should().BeFalse();
    }

    [Test]
    [SetCulture("de-DE")]
    public void CanGetTypedValueWithInvariantCultureWhenCurrentCultureIsGerman()
    {
        CommonHelper.To<decimal>("1.5").Should().Be(1.5m);
    }

    [Test]
    [SetCulture("de-DE")]
    public void ToShouldNotUseDecimalSeparatorOfCurrentCulture()
    {
        Action action = () => CommonHelper.To<decimal>("1,5");
        action.Should().ThrowExactly<ArgumentException>().WithInnerExceptionExactly<FormatException>();
    }

    [Test]
    public void CanGetTypedValueWithSpecifiedCulture()
    {
        CommonHelper.To("1,5", typeof(decimal), new System.Globalization.CultureInfo("de-DE")).Should().Be(1.5m);
    }

    [Test]
    [SetCulture("de-DE")]
    public void CanConvertDecimalToStringWithInvariantCultureWhenCurrentCultureIsGerman()
    {
        CommonHelper.To<string>(1.5m).Should().Be("1.5");
    }

    [TestCase(null)]
    [TestCase("")]
    public void CanGetNullForNullableTargetType(string value)
    {
        CommonHelper.To<int?>(value).Should().BeNull();
        CommonHelper.To<decimal?>(value).Should().BeNull();
    }

    [Test]
    [SetCulture("de-DE")]
    public void CanGetNullableTypedValueWithInvariantCultureWhenCurrentCultureIsGerman()
    {
        CommonHelper.To<decimal?>("1.5").Should().Be(1.5m);
    }

    [TestCase("Friday")]
    [TestCase("friday")]
    [TestCase("5")]
    [TestCase(5)]
    public void CanGetEnumTypedValue(object value)
    {
        CommonHelper.To<DayOfWeek>(value).Should().Be(DayOfWeek.Friday);
    }

    [Test]
    public void ToShouldThrowWhenTextIsNotANumber()
    {
        Action action = () => CommonHelper.To<int>("abc");
        action.Should().ThrowExactly<ArgumentException>().WithInnerExceptionExactly<FormatException>();
    }

    [Test]
    public void ToShouldThrowWhenNumberIsOutOfRange()
    {
        Action action = () => CommonHelper.To<int>("2147483648");
        action.Should().ThrowExactly<ArgumentException>().WithInnerExceptionExactly<OverflowException>();
    }

    [Test]
    public void ToShouldThrowWhenEnumNameIsUnknown()
    {
        Action action = () => CommonHelper.To<DayOfWeek>("Funday");
        action.Should().ThrowExactly<FormatException>();
    }

    [TestCase("Missing")]
    [TestCase("number")]
    public void SetPropertyShouldThrowWhenPropertyIsUnknown(string propertyName)
    {
        Action action = () => CommonHelper.SetProperty(new PropertyTarget(), propertyName, 1);
        action.Should().ThrowExactly<NopException>()
            .WithMessage($"No property '{propertyName}' found on the instance of type '{typeof(PropertyTarget)}'.");
    }

    [Test]
    public void SetPropertyShouldThrowWhenPropertyHasNoSetter()
    {
        Action action = () => CommonHelper.SetProperty(new PropertyTarget(), nameof(PropertyTarget.ReadOnlyText), "text");
        action.Should().ThrowExactly<NopException>()
            .WithMessage($"The property '{nameof(PropertyTarget.ReadOnlyText)}' on the instance of type '{typeof(PropertyTarget)}' does not have a setter.");
    }

    [Test]
    public void SetPropertyShouldThrowWhenValueCannotBeConvertedToPropertyType()
    {
        Action action = () => CommonHelper.SetProperty(new PropertyTarget(), nameof(PropertyTarget.Number), "abc");
        action.Should().ThrowExactly<ArgumentException>().WithInnerExceptionExactly<FormatException>();
    }

    [Test]
    [SetCulture("de-DE")]
    public void SetPropertyShouldConvertValueWithInvariantCultureWhenCurrentCultureIsGerman()
    {
        var target = new PropertyTarget();
        CommonHelper.SetProperty(target, nameof(PropertyTarget.Amount), "1.5");
        target.Amount.Should().Be(1.5m);
    }

    [Test]
    public void SetPropertyShouldThrowWhenInstanceIsNull()
    {
        Action action = () => CommonHelper.SetProperty(null, nameof(PropertyTarget.Number), 1);
        action.Should().ThrowExactly<ArgumentNullException>();
    }

    [Test]
    public void SetPropertyShouldThrowWhenPropertyNameIsNull()
    {
        Action action = () => CommonHelper.SetProperty(new PropertyTarget(), null, 1);
        action.Should().ThrowExactly<ArgumentNullException>();
    }

    [TestCase(null, "")]
    [TestCase("", "")]
    [TestCase("a", "a")]
    [TestCase("A", "A")]
    [TestCase("Version2Beta", "Version 2 Beta")]
    public void CanSplitCamelCaseWord(string str, string expected)
    {
        CommonHelper.SplitCamelCaseWord(str).Should().Be(expected);
    }

    [TestCase(null, "")]
    [TestCase("", "")]
    [TestCase("a", "A")]
    [TestCase("A", "A")]
    [TestCase("HTML_PARSER", "HtmlParser")]
    [TestCase("VERSION_2_BETA", "Version2Beta")]
    [TestCase("ORDER_66", "Order66")]
    [TestCase("SNAKE CASE", "SnakeCase")]
    [TestCase("SNAKE__CASE", "SnakeCase")]
    [TestCase("_SNAKE_CASE_", "SnakeCase")]
    [TestCase("ÜBER_STRASSE", "ÜberStrasse")]
    [SetCulture("en-US")]
    public void CanConvertSnakeCaseToPascalCase(string str, string expected)
    {
        CommonHelper.SnakeCaseToPascalCase(str).Should().Be(expected);
    }

    [TestCase(2000, 2, 29, 2001, 2, 28, 0)]
    [TestCase(2000, 2, 29, 2001, 3, 1, 1)]
    [TestCase(2000, 2, 29, 2004, 2, 28, 3)]
    [TestCase(2000, 2, 29, 2004, 2, 29, 4)]
    [TestCase(2010, 6, 15, 2010, 6, 15, 0)]
    [TestCase(2000, 6, 15, 2010, 6, 14, 9)]
    [TestCase(2010, 6, 15, 2000, 6, 15, -10)]
    public void CanGetDifferenceInYears(int startYear, int startMonth, int startDay, int endYear, int endMonth, int endDay, int expected)
    {
        CommonHelper.GetDifferenceInYears(new DateTime(startYear, startMonth, startDay), new DateTime(endYear, endMonth, endDay))
            .Should().Be(expected);
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(20)]
    public void CanGenerateRandomDigitCodeOfExactLength(int length)
    {
        var code = CommonHelper.GenerateRandomDigitCode(length);

        code.Should().HaveLength(length);
        code.All(char.IsAsciiDigit).Should().BeTrue();
    }

    [TestCase(0)]
    [TestCase(5)]
    [TestCase(int.MinValue)]
    [TestCase(int.MaxValue)]
    public void CanGenerateRandomIntegerWhenMinimumEqualsMaximum(int value)
    {
        CommonHelper.GenerateRandomInteger(value, value).Should().Be(value);
    }

    [Test]
    public void GenerateRandomIntegerShouldThrowWhenMinimumIsGreaterThanMaximum()
    {
        Action action = () => CommonHelper.GenerateRandomInteger(6, 5);
        action.Should().ThrowExactly<ArgumentOutOfRangeException>();
    }

    [TestCase(-2, -1, -2)]
    [TestCase(0, 1, 0)]
    [TestCase(5, 6, 5)]
    public void CanGenerateRandomIntegerWhenIntervalHoldsSingleValue(int min, int max, int expected)
    {
        CommonHelper.GenerateRandomInteger(min, max).Should().Be(expected);
    }

    [TestCase(2024, 2, 29)]
    [TestCase(1, 1, 1)]
    [TestCase(9999, 12, 31)]
    [SetCulture("en-US")]
    public void CanParseDate(int year, int month, int day)
    {
        CommonHelper.ParseDate(year, month, day).Should().Be(new DateTime(year, month, day));
    }

    [TestCase(null, 2, 29)]
    [TestCase(2024, null, 29)]
    [TestCase(2024, 2, null)]
    [TestCase(null, null, null)]
    [TestCase(2023, 2, 29)]
    [TestCase(2024, 2, 30)]
    [TestCase(2024, 4, 31)]
    [TestCase(2024, 13, 1)]
    [TestCase(2024, 0, 1)]
    [TestCase(2024, 1, 0)]
    [TestCase(0, 1, 1)]
    [TestCase(10000, 1, 1)]
    [SetCulture("en-US")]
    public void ParseDateShouldReturnNullWhenAPartIsMissingOrInvalid(int? year, int? month, int? day)
    {
        CommonHelper.ParseDate(year, month, day).Should().BeNull();
    }

    [Test]
    [SetCulture("th-TH")]
    public void CanParseDateWithCalendarOfCurrentCulture()
    {
        CommonHelper.ParseDate(2567, 2, 29).Should().Be(new DateTime(2024, 2, 29));
    }

    private class PropertyTarget
    {
        public int Number { get; set; }

        public decimal Amount { get; set; }

        public string ReadOnlyText { get; } = string.Empty;
    }
}

internal sealed class CultureScope : IDisposable
{
    private readonly System.Globalization.CultureInfo _previousCulture = System.Globalization.CultureInfo.CurrentCulture;
    private readonly System.Globalization.CultureInfo _previousUICulture = System.Globalization.CultureInfo.CurrentUICulture;

    public CultureScope(string cultureName, bool includeUICulture = false)
    {
        System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo(cultureName);

        if (includeUICulture)
            System.Globalization.CultureInfo.CurrentUICulture = new System.Globalization.CultureInfo(cultureName);
    }

    public void Dispose()
    {
        System.Globalization.CultureInfo.CurrentCulture = _previousCulture;
        System.Globalization.CultureInfo.CurrentUICulture = _previousUICulture;
    }
}