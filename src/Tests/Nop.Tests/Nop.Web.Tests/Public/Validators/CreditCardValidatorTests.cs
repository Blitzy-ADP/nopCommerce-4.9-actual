using System.Globalization;
using FluentAssertions;
using Nop.Web.Framework.Validators;
using NUnit.Framework;

namespace Nop.Tests.Nop.Web.Tests.Public.Validators;

[TestFixture]
public class CreditCardValidatorTests
{
    private TestValidator _validator;

    [OneTimeSetUp]
    public void Setup()
    {
        Thread.CurrentThread.CurrentUICulture = new CultureInfo("en-US");

        _validator = new TestValidator { v => v.RuleFor(x => x.CreditCard).IsCreditCard() };
    }

    [Test]
    public async Task IsValidTests()
    {
        // Optional value is not valid
        var result = await _validator.ValidateAsync(new Person { CreditCard = null });
        result.IsValid.Should().BeFalse();

        // Simplest valid value
        result = await _validator.ValidateAsync(new Person { CreditCard = "0000000000000000" });
        result.IsValid.Should().BeTrue();

        // Good checksum
        result = await _validator.ValidateAsync(new Person { CreditCard = "1234567890123452" });
        result.IsValid.Should().BeTrue();

        // Good checksum, with dashes
        result = await _validator.ValidateAsync(new Person { CreditCard = "1234-5678-9012-3452" });
        result.IsValid.Should().BeTrue();

        // Good checksum, with spaces
        result = await _validator.ValidateAsync(new Person { CreditCard = "1234 5678 9012 3452" });
        result.IsValid.Should().BeTrue();

        // Bad checksum
        result = await _validator.ValidateAsync(new Person { CreditCard = "0000000000000001" });
        result.IsValid.Should().BeFalse();

        result = await _validator.ValidateAsync(new Person { CreditCard = "0000000000000000" });
        result.IsValid.Should().BeTrue();
    }

    [TestCase("4222222222222", true)]
    [TestCase("6205500000000000004", true)]
    [TestCase("378282246310005", true)]
    [TestCase("30569309025904", true)]
    [TestCase("378282246310006", false)]
    [TestCase("1111111111111114", false)]
    [TestCase("7", false)]
    [TestCase("4111111111111111a", false)]
    [TestCase("  4111111111111111  ", true)]
    [TestCase("4111 -1111- 1111 -1111", true)]
    [TestCase("\u0664\u0661\u0661\u0661\u0661\u0661\u0661\u0661\u0661\u0661\u0661\u0661\u0661\u0661\u0661\u0661", false)]
    [TestCase("\uFF14\uFF11\uFF11\uFF11\uFF11\uFF11\uFF11\uFF11\uFF11\uFF11\uFF11\uFF11\uFF11\uFF11\uFF11\uFF11", false)]
    public async Task IsValidEdgeCaseTests(string creditCard, bool expected)
    {
        var result = await _validator.ValidateAsync(new Person { CreditCard = creditCard });
        result.IsValid.Should().Be(expected);
    }

    [TestCase("4111 1111 1111 1111", true)]
    [TestCase("4111 1111 1111 1112", false)]
    public async Task IsValidHundredCharacterInputTests(string creditCard, bool expected)
    {
        var value = creditCard.PadLeft(60).PadRight(100);

        var result = await _validator.ValidateAsync(new Person { CreditCard = value });
        result.IsValid.Should().Be(expected);
    }

    [TestCase("ar-SA")]
    [TestCase("fa-IR")]
    [TestCase("hi-IN")]
    public async Task IsValidCultureIndependentTests(string cultureName)
    {
        var currentCulture = CultureInfo.CurrentCulture;
        var currentUICulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(cultureName);
            CultureInfo.CurrentUICulture = new CultureInfo(cultureName);

            var result = await _validator.ValidateAsync(new Person { CreditCard = "4111 1111 1111 1111" });
            result.IsValid.Should().BeTrue();

            result = await _validator.ValidateAsync(new Person { CreditCard = "4111 1111 1111 1112" });
            result.IsValid.Should().BeFalse();
        }
        finally
        {
            CultureInfo.CurrentCulture = currentCulture;
            CultureInfo.CurrentUICulture = currentUICulture;
        }
    }
}