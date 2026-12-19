using FluentAssertions;
using Nop.Core;
using NUnit.Framework;

namespace Nop.Tests.Nop.Core.Tests;

[TestFixture]
public class CommonHelperEmailValidatorTests
{
    [Test]
    public void WhenTheTextIsAValidEmailAddressThenTheValidatorShouldPass()
    {
        var email = "testperson@gmail.com";
        var result = CommonHelper.IsValidEmail(email);
        result.Should().BeTrue();
    }

    [Test]
    public void WhenTheTextIsAValidEmailAddressIncludingPlusValidatorShouldPass()
    {
        var email = "testperson+label@gmail.com";
        var result = CommonHelper.IsValidEmail(email);
        result.Should().BeTrue();
    }

    [Test]
    public void WhenTheTextIsNullThenTheValidatorShouldFail()
    {
        var result = CommonHelper.IsValidEmail(null);
        result.Should().BeFalse();
    }

    [Test]
    public void WhenTheTextIsEmptyThenTheValidatorShouldFail()
    {
        var email = string.Empty;
        var result = CommonHelper.IsValidEmail(email);
        result.Should().BeFalse();
    }

    [Test]
    public void WhenTheTextIsNotAValidEmailAddressThenTheValidatorShouldFail()
    {
        const string email = "testperso";
        var result = CommonHelper.IsValidEmail(email);
        result.Should().BeFalse();
    }

    [Test]
    public void ThisShouldNotHang()
    {
        const string email = "thisisaverylongstringcodeplex.com";
        var result = CommonHelper.IsValidEmail(email);
        result.Should().BeFalse();
    }

    [Test]
    public void WhenEmailAddressContainsUpperCasesThenTheValidatorShouldPass()
    {
        var email = "testperson@gmail.com";
        var result = CommonHelper.IsValidEmail(email);
        result.Should().BeTrue();

        email = "TestPerson@gmail.com";
        result = CommonHelper.IsValidEmail(email);
        result.Should().BeTrue();
    }

    [Test]
    public void WhenEmailAddressContainsHyphenInDomainThenTheValidatorShouldPass()
    {
        //underscore is not allowed in domain part 
        var email = "testperson@domain_with-hyphen.com";
        var result = CommonHelper.IsValidEmail(email);
        result.Should().BeFalse();

        email = "testperson@example-domain.net";
        result = CommonHelper.IsValidEmail(email);
        result.Should().BeTrue();
    }

    [Test]
    public void WhenEmailAddressContainsDifferentTLDsThenTheValidatorShouldPass()
    {
        var email = "testperson@example.co.uk";
        var result = CommonHelper.IsValidEmail(email);
        result.Should().BeTrue();

        email = "testperson@example.museum";
        result = CommonHelper.IsValidEmail(email);
        result.Should().BeTrue();
    }

    [TestCase("testperson+label+more@gmail.com")]
    [TestCase("testperson+@gmail.com")]
    [TestCase("TESTPERSON@GMAIL.COM")]
    [TestCase("\"test.person\"@gmail.com")]
    [TestCase("\"test..person\"@gmail.com")]
    [TestCase("\"test\\\"person\"@gmail.com")]
    [TestCase("testperson@xn--bcher-kva.de")]
    [TestCase("testperson@[192.168.0.1]")]
    [TestCase("  testperson@gmail.com  ")]
    [TestCase("\ttestperson@gmail.com\r\n")]
    public void WhenTheTextIsAnEdgeCaseOfAValidEmailAddressThenTheValidatorShouldPass(string email)
    {
        CommonHelper.IsValidEmail(email).Should().BeTrue();
    }

    [TestCase(".testperson@gmail.com")]
    [TestCase("testperson.@gmail.com")]
    [TestCase("test..person@gmail.com")]
    [TestCase("testperson@gmail..com")]
    [TestCase("testperson@gmail.com.")]
    [TestCase("test person@gmail.com")]
    [TestCase("   ")]
    [TestCase("jörg@gmail.com")]
    [TestCase("testperson@bücher.de")]
    [TestCase("testperson@[256.0.0.1]")]
    public void WhenTheTextIsAnEdgeCaseOfAnInvalidEmailAddressThenTheValidatorShouldFail(string email)
    {
        CommonHelper.IsValidEmail(email).Should().BeFalse();
    }

    [TestCase(254)]
    [TestCase(255)]
    public void WhenTheEmailAddressHasTheMaximumAllowedLengthThenTheValidatorShouldPass(int length)
    {
        var email = CreateEmailAddress(length);

        email.Should().HaveLength(length);
        CommonHelper.IsValidEmail(email).Should().BeTrue();
        CommonHelper.EnsureSubscriberEmailOrThrow(email).Should().Be(email);
    }

    [TestCase("  testperson@gmail.com  ", "testperson@gmail.com")]
    [TestCase("\ttestperson@gmail.com\r\n", "testperson@gmail.com")]
    [TestCase("TestPerson+Label@GMAIL.COM", "TestPerson+Label@GMAIL.COM")]
    public void WhenTheSubscriberEmailIsValidThenItShouldBeReturnedTrimmed(string email, string expected)
    {
        CommonHelper.EnsureSubscriberEmailOrThrow(email).Should().Be(expected);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase("test person@gmail.com")]
    [TestCase("testperson@gmail..com")]
    public void WhenTheSubscriberEmailIsNotValidThenItShouldThrow(string email)
    {
        Action action = () => CommonHelper.EnsureSubscriberEmailOrThrow(email);
        action.Should().ThrowExactly<NopException>().WithMessage("Email is not valid.");
    }

    [TestCase(256)]
    [TestCase(257)]
    public void WhenTheSubscriberEmailIsLongerThanTheMaximumAllowedLengthThenItShouldBeTruncated(int length)
    {
        var email = CreateEmailAddress(length);

        email.Should().HaveLength(length);
        CommonHelper.IsValidEmail(email[..255]).Should().BeTrue();
        CommonHelper.EnsureSubscriberEmailOrThrow(email).Should().HaveLength(255).And.Be(email[..255]);
    }

    [Test]
    public void WhenTheTruncatedSubscriberEmailIsNotValidThenItShouldThrow()
    {
        var email = CreateEmailAddress(258);

        email.Should().HaveLength(258);
        CommonHelper.IsValidEmail(email).Should().BeTrue();
        email[..255].Should().EndWith(".");

        Action action = () => CommonHelper.EnsureSubscriberEmailOrThrow(email);
        action.Should().ThrowExactly<NopException>().WithMessage("Email is not valid.");
    }

    private static string CreateEmailAddress(int length)
    {
        var prefix = $"{new string('a', 64)}@{new string('b', 63)}.{new string('c', 63)}.";
        const string suffix = ".com";

        return prefix + new string('d', length - prefix.Length - suffix.Length) + suffix;
    }
}