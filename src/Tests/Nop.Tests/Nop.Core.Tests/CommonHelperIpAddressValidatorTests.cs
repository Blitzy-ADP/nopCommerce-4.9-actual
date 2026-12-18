using FluentAssertions;
using Nop.Core;
using NUnit.Framework;

namespace Nop.Tests.Nop.Core.Tests;

[TestFixture]
public class CommonHelperIpAddressValidatorTests
{
    [Test]
    public void WhenTheTextIsAValidIpv4AddressThenTheValidatorShouldPass()
    {
        const string ip = "123.123.123.123";
        var result = CommonHelper.IsValidIpAddress(ip);
        result.Should().BeTrue();
    }

    [Test]
    public void WhenTheTextIsAValidIpv6AddressThenTheValidatorShouldPass()
    {
        const string ip = "FE80:0000:0000:0000:0202:B3FF:FE1E:8329";
        var result = CommonHelper.IsValidIpAddress(ip);
        result.Should().BeTrue();
    }

    [Test]
    public void WhenTheTextIsNotAValidIpAddressThenTheValidatorShouldFail()
    {
        const string ip = "abc";
        var result = CommonHelper.IsValidIpAddress(ip);
        result.Should().BeFalse();
    }

    [Test]
    public void WhenTheTextIsAnIpAddressButWithWrongRangeThenTheValidatorShouldFail()
    {
        const string ip = "999.999.999.999";
        var result = CommonHelper.IsValidIpAddress(ip);
        result.Should().BeFalse();
    }

    [TestCase("0.0.0.0")]
    [TestCase("255.255.255.255")]
    [TestCase("010.1.1.1")]
    [TestCase("::")]
    [TestCase("::1")]
    [TestCase("2001:db8::8a2e:370:7334")]
    [TestCase("0000:0000:0000:0000:0000:0000:0000:0000")]
    [TestCase("ffff:ffff:ffff:ffff:ffff:ffff:ffff:ffff")]
    [TestCase("::ffff:192.168.1.1")]
    [TestCase("fe80::1%eth0")]
    [TestCase("fe80::1%2")]
    public void WhenTheTextIsAnEdgeCaseOfAValidIpAddressThenTheValidatorShouldPass(string ip)
    {
        CommonHelper.IsValidIpAddress(ip).Should().BeTrue();
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("256.1.1.1")]
    [TestCase("08.1.1.1")]
    [TestCase("1.2.3.4.5")]
    [TestCase(" 1.2.3.4")]
    [TestCase("1.2.3.4 ")]
    [TestCase(" ::1 ")]
    [TestCase("1.2.3.4:80")]
    [TestCase("::ffff:256.1.1.1")]
    [TestCase("1:2:3:4:5:6:7:8:9")]
    [TestCase("2001:db8::1::1")]
    [TestCase("１.２.３.４")]
    public void WhenTheTextIsAnEdgeCaseOfAnInvalidIpAddressThenTheValidatorShouldFail(string ip)
    {
        CommonHelper.IsValidIpAddress(ip).Should().BeFalse();
    }
}