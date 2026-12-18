using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Nop.Core;
using NUnit.Framework;

namespace Nop.Tests.Nop.Core.Tests;

[TestFixture]
public class WebHelperTests : BaseNopTest
{
    private HttpContext _httpContext;
    private IWebHelper _webHelper;

    [OneTimeSetUp]
    public void SetUp()
    {
        _webHelper = GetService<IWebHelper>();
        _httpContext = GetService<IHttpContextAccessor>().HttpContext;

        var queryString = new QueryString(string.Empty);
        queryString = queryString.Add("Key1", "Value1");
        queryString = queryString.Add("Key2", "Value2");
        _httpContext.Request.QueryString = queryString;
    }

    [OneTimeTearDown]
    public void TearDown()
    {
        var queryString = new QueryString(string.Empty);
        _httpContext.Request.QueryString = queryString;
    }

    [Test]
    public void CanGetStoreHostWithoutSsl()
    {
        _webHelper.GetStoreHost(false).Should().Be($"http://{NopTestsDefaults.HostIpAddress}/");
    }

    [Test]
    public void CanGetStoreHostWithSsl()
    {
        _webHelper.GetStoreHost(true).Should().Be($"https://{NopTestsDefaults.HostIpAddress}/");
    }

    [Test]
    public void CanGetStoreLocationWithoutSsl()
    {
        _webHelper.GetStoreLocation(false).Should().Be($"http://{NopTestsDefaults.HostIpAddress}/");
    }

    [Test]
    public void CanGetStoreLocationWithSsl()
    {
        _webHelper.GetStoreLocation(true).Should().Be($"https://{NopTestsDefaults.HostIpAddress}/");
    }

    [Test]
    public void CanGetStoreLocationInVirtualDirectory()
    {
        _httpContext.Request.PathBase = "/nopCommercepath";
        _webHelper.GetStoreLocation(false).Should().Be($"http://{NopTestsDefaults.HostIpAddress}/nopCommercepath/");
        _httpContext.Request.PathBase = string.Empty;
    }

    [Test]
    public void CanGetQueryString()
    {
        _webHelper.QueryString<string>("Key1").Should().Be("Value1");
        _webHelper.QueryString<string>("Key2").Should().Be("Value2");
        _webHelper.QueryString<string>("Key3").Should().Be(null);
    }

    [Test]
    public void CanRemoveQueryString()
    {
        //empty URL
        _webHelper.RemoveQueryString(null, null).Should().Be(string.Empty);
        //empty key
        _webHelper.RemoveQueryString($"http://{NopTestsDefaults.HostIpAddress}/", null).Should().Be($"http://{NopTestsDefaults.HostIpAddress}/");
        //non-existing param with fragment
        _webHelper.RemoveQueryString($"http://{NopTestsDefaults.HostIpAddress}/#fragment", "param").Should().Be($"http://{NopTestsDefaults.HostIpAddress}/#fragment");
        //first param (?)
        _webHelper.RemoveQueryString($"http://{NopTestsDefaults.HostIpAddress}/?param1=value1&param2=value1", "param1")
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/?param2=value1");
        //second param (&)
        _webHelper.RemoveQueryString($"http://{NopTestsDefaults.HostIpAddress}/?param1=value1&param2=value1", "param2")
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/?param1=value1");
        //non-existing param
        _webHelper.RemoveQueryString($"http://{NopTestsDefaults.HostIpAddress}/?param1=value1&param2=value1", "param3")
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/?param1=value1&param2=value1");
        //with fragment
        _webHelper.RemoveQueryString($"http://{NopTestsDefaults.HostIpAddress}/?param1=value1&param2=value1#fragment", "param1")
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/?param2=value1#fragment");
        //specific value
        _webHelper.RemoveQueryString($"http://{NopTestsDefaults.HostIpAddress}/?param1=value1&param1=value2&param2=value1", "param1", "value1")
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/?param1=value2&param2=value1");
        //all values
        _webHelper.RemoveQueryString($"http://{NopTestsDefaults.HostIpAddress}/?param1=value1&param1=value2&param2=value1", "param1")
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/?param2=value1");
    }

    [Test]
    public void CanModifyQueryString()
    {
        //empty URL
        _webHelper.ModifyQueryString(null, null).Should().Be(string.Empty);
        //empty key
        _webHelper.ModifyQueryString($"http://{NopTestsDefaults.HostIpAddress}/", null).Should().Be($"http://{NopTestsDefaults.HostIpAddress}/");
        //empty value
        _webHelper.ModifyQueryString($"http://{NopTestsDefaults.HostIpAddress}/", "param").Should().Be($"http://{NopTestsDefaults.HostIpAddress}/?param=");
        //first param (?)
        _webHelper.ModifyQueryString($"http://{NopTestsDefaults.HostIpAddress}/?param1=value1&param2=value1", "Param1", "value2")
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/?param1=value2&param2=value1");
        //second param (&)
        _webHelper.ModifyQueryString($"http://{NopTestsDefaults.HostIpAddress}/?param1=value1&param2=value1", "param2", "value2")
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/?param1=value1&param2=value2");
        //non-existing param
        _webHelper.ModifyQueryString($"http://{NopTestsDefaults.HostIpAddress}/?param1=value1&param2=value1", "param3", "value1")
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/?param1=value1&param2=value1&param3=value1");
        //multiple values
        _webHelper.ModifyQueryString($"http://{NopTestsDefaults.HostIpAddress}/?param1=value1&param2=value1", "param1", "value1", "value2", "value3")
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/?param1=value1,value2,value3&param2=value1");
        //with fragment
        _webHelper.ModifyQueryString($"http://{NopTestsDefaults.HostIpAddress}/?param1=value1&param2=value1#fragment", "param1", "value2")
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/?param1=value2&param2=value1#fragment");
    }

    [Test]
    public void CanModifyQueryStringInVirtualDirectory()
    {
        _httpContext.Request.PathBase = "/nopCommercepath";
        _webHelper.ModifyQueryString("/nopCommercepath/Controller/Action", "param1", "value1").Should().Be("/nopCommercepath/Controller/Action?param1=value1");
        _httpContext.Request.PathBase = string.Empty;
    }

    [Test]
    public void CanModifyQueryStringReplacingSingleParameter()
    {
        _webHelper.ModifyQueryString($"http://{NopTestsDefaults.HostIpAddress}/catalog?page=1", "page", "2")
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/catalog?page=2");
    }

    [Test]
    public void CanModifyQueryStringAddingParameterToUrlWithoutQuery()
    {
        _webHelper.ModifyQueryString($"http://{NopTestsDefaults.HostIpAddress}/catalog", "page", "2")
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/catalog?page=2");
    }

    [Test]
    public void CanModifyQueryStringAddingSeveralParametersInOrder()
    {
        var url = $"http://{NopTestsDefaults.HostIpAddress}/catalog";
        url = _webHelper.ModifyQueryString(url, "a", "1");
        url = _webHelper.ModifyQueryString(url, "b", "2");
        url = _webHelper.ModifyQueryString(url, "c", "3");

        url.Should().Be($"http://{NopTestsDefaults.HostIpAddress}/catalog?a=1&b=2&c=3");
    }

    [Test]
    public void CanModifyQueryStringReplacingMiddleParameterInPlace()
    {
        _webHelper.ModifyQueryString($"http://{NopTestsDefaults.HostIpAddress}/catalog?a=1&b=2&c=3", "b", "9")
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/catalog?a=1&b=9&c=3");
    }

    [TestCase("")]
    [TestCase(null)]
    public void CanModifyQueryStringSettingEmptyValue(string value)
    {
        _webHelper.ModifyQueryString($"http://{NopTestsDefaults.HostIpAddress}/catalog?a=1&b=2", "a", value)
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/catalog?a=&b=2");
    }

    [TestCase("a b", "a%20b")]
    [TestCase("a&b", "a%26b")]
    [TestCase("a=b", "a%3Db")]
    [TestCase("a#b", "a%23b")]
    [TestCase("a+b", "a%2Bb")]
    [TestCase("café", "caf%C3%A9")]
    [TestCase("日本", "%E6%97%A5%E6%9C%AC")]
    public void CanModifyQueryStringEncodingValue(string value, string encodedValue)
    {
        _webHelper.ModifyQueryString($"http://{NopTestsDefaults.HostIpAddress}/search", "q", value)
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/search?q={encodedValue}");
    }

    [Test]
    public void CanModifyQueryStringEncodingKey()
    {
        _webHelper.ModifyQueryString($"http://{NopTestsDefaults.HostIpAddress}/search", "my key", "1")
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/search?my%20key=1");
    }

    [TestCase("q=caf%C3%A9", "q=caf%C3%A9")]
    [TestCase("q=a+b", "q=a%20b")]
    [TestCase("q=a%26b", "q=a%26b")]
    public void CanModifyQueryStringKeepingEncodedValues(string query, string expectedQuery)
    {
        _webHelper.ModifyQueryString($"http://{NopTestsDefaults.HostIpAddress}/search?{query}", "page", "2")
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/search?{expectedQuery}&page=2");
    }

    [TestCase("a=2&a=1&b=3", "b", "a=2&b=9")]
    [TestCase("b=3&a=2&a=1", "b", "b=9&a=2")]
    [TestCase("a=2&a=1", "c", "a=2&c=9")]
    [TestCase("a=2&a=1&b=3", "a", "a=9&b=3")]
    public void CanModifyQueryStringKeepingFirstValueOfRepeatedKey(string query, string key, string expectedQuery)
    {
        _webHelper.ModifyQueryString($"http://{NopTestsDefaults.HostIpAddress}:8080/catalog/list?{query}#top", key, "9")
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}:8080/catalog/list?{expectedQuery}#top");
    }

    [Test]
    public void CanModifyQueryStringPreservingFragmentWithoutQuery()
    {
        _webHelper.ModifyQueryString($"http://{NopTestsDefaults.HostIpAddress}/page#section", "key", "value")
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/page?key=value#section");
    }

    [Test]
    public void CanModifyQueryStringPreservingNonDefaultPort()
    {
        _webHelper.ModifyQueryString("http://example.com:8080/path?x=1#f", "y", "2")
            .Should().Be("http://example.com:8080/path?x=1&y=2#f");
    }

    [Test]
    public void CanModifyQueryStringEncodingUnicodePath()
    {
        _webHelper.ModifyQueryString($"http://{NopTestsDefaults.HostIpAddress}/café?x=1", "x", "2")
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/caf%C3%A9?x=2");
    }

    [Test]
    public void CanModifyQueryStringOfRelativeUrlWithQueryAndFragmentInVirtualDirectory()
    {
        var httpContext = CreateHttpContext();
        httpContext.Request.PathBase = "/shop";
        var webHelper = CreateWebHelper(httpContext);

        webHelper.ModifyQueryString("/shop/catalog?page=1#top", "orderby", "5")
            .Should().Be("/shop/catalog?page=1&orderby=5#top");
    }

    [Test]
    public void CanRemoveQueryStringOnlyParameter()
    {
        _webHelper.RemoveQueryString($"http://{NopTestsDefaults.HostIpAddress}/catalog?page=2", "page")
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/catalog");
    }

    [Test]
    public void CanRemoveQueryStringOnlyParameterKeepingFragment()
    {
        _webHelper.RemoveQueryString($"http://{NopTestsDefaults.HostIpAddress}/catalog?page=2#top", "page")
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/catalog#top");
    }

    [Test]
    public void CanRemoveQueryStringLastOfSeveralParameters()
    {
        _webHelper.RemoveQueryString($"http://{NopTestsDefaults.HostIpAddress}/catalog?a=1&b=2&c=3", "c")
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/catalog?a=1&b=2");
    }

    [Test]
    public void CanRemoveQueryStringMissingParameterFromUrlWithoutQuery()
    {
        _webHelper.RemoveQueryString($"http://{NopTestsDefaults.HostIpAddress}/catalog", "page")
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/catalog");
    }

    [TestCase("PAGE")]
    [TestCase("pAgE")]
    public void CanRemoveQueryStringIgnoringKeyCase(string key)
    {
        _webHelper.RemoveQueryString($"http://{NopTestsDefaults.HostIpAddress}/catalog?Page=2&sort=1", key)
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/catalog?sort=1");
    }

    [Test]
    public void CanRemoveQueryStringSpecificValueIgnoringCase()
    {
        _webHelper.RemoveQueryString($"http://{NopTestsDefaults.HostIpAddress}/catalog?color=Red&color=blue", "color", "RED")
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/catalog?color=blue");
    }

    [Test]
    public void CanRemoveQueryStringSpecificValueWithAllItsDuplicates()
    {
        _webHelper.RemoveQueryString($"http://{NopTestsDefaults.HostIpAddress}/catalog?color=red&size=m&color=red", "color", "red")
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/catalog?size=m");
    }

    [Test]
    public void CanRemoveQueryStringKeepingParameterWhenValueDoesNotMatch()
    {
        _webHelper.RemoveQueryString($"http://{NopTestsDefaults.HostIpAddress}/catalog?color=red", "color", "green")
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/catalog?color=red");
    }

    [TestCase(null)]
    [TestCase("")]
    public void CanRemoveQueryStringAllValuesWhenValueIsEmpty(string value)
    {
        _webHelper.RemoveQueryString($"http://{NopTestsDefaults.HostIpAddress}/catalog?color=red&size=m&color=blue", "color", value)
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/catalog?size=m");
    }

    [Test]
    public void CanRemoveQueryStringOfRelativeUrl()
    {
        var webHelper = CreateWebHelper(CreateHttpContext());

        webHelper.RemoveQueryString("/catalog?page=2&sort=1", "page")
            .Should().Be("/catalog?sort=1");
    }

    [Test]
    public void CanRemoveQueryStringKeepingEncodedValues()
    {
        _webHelper.RemoveQueryString($"http://{NopTestsDefaults.HostIpAddress}/search?q=caf%C3%A9&page=2", "page")
            .Should().Be($"http://{NopTestsDefaults.HostIpAddress}/search?q=caf%C3%A9");
    }

    [Test]
    public void QueryStringReturnsDefaultForMissingParameter()
    {
        var webHelper = CreateWebHelper(CreateHttpContext());

        webHelper.QueryString<int>("id").Should().Be(0);
        webHelper.QueryString<int?>("id").Should().BeNull();
        webHelper.QueryString<bool?>("ShowTour").Should().BeNull();
        webHelper.QueryString<Guid>("id").Should().Be(Guid.Empty);
        webHelper.QueryString<string>("id").Should().BeNull();
    }

    [Test]
    public void QueryStringReturnsDefaultForEmptyValue()
    {
        var httpContext = CreateHttpContext();
        httpContext.Request.QueryString = new QueryString("?id=");
        var webHelper = CreateWebHelper(httpContext);

        webHelper.QueryString<int>("id").Should().Be(0);
        webHelper.QueryString<string>("id").Should().BeNull();
    }

    [TestCase("abc")]
    [TestCase("1.5")]
    [TestCase("2147483648")]
    public void QueryStringThrowsForUnconvertibleValue(string value)
    {
        var httpContext = CreateHttpContext();
        httpContext.Request.QueryString = QueryString.Create("id", value);
        var webHelper = CreateWebHelper(httpContext);

        Assert.Throws<ArgumentException>(() => webHelper.QueryString<int>("id"));
    }

    [Test]
    public void QueryStringJoinsRepeatedParameterValues()
    {
        var httpContext = CreateHttpContext();
        httpContext.Request.QueryString = new QueryString("?id=1&id=2");
        var webHelper = CreateWebHelper(httpContext);

        webHelper.QueryString<string>("id").Should().Be("1,2");
    }

    [Test]
    public void QueryStringIgnoresParameterNameCase()
    {
        var httpContext = CreateHttpContext();
        httpContext.Request.QueryString = new QueryString("?PageSize=5");
        var webHelper = CreateWebHelper(httpContext);

        webHelper.QueryString<int>("pagesize").Should().Be(5);
    }

    [TestCase("?q=caf%C3%A9", "café")]
    [TestCase("?q=a+b", "a b")]
    [TestCase("?q=a%26b%3Dc", "a&b=c")]
    public void QueryStringDecodesValue(string queryString, string expected)
    {
        var httpContext = CreateHttpContext();
        httpContext.Request.QueryString = new QueryString(queryString);
        var webHelper = CreateWebHelper(httpContext);

        webHelper.QueryString<string>("q").Should().Be(expected);
    }

    [TestCase("True", true)]
    [TestCase("false", false)]
    public void QueryStringConvertsNullableBoolean(string value, bool expected)
    {
        var httpContext = CreateHttpContext();
        httpContext.Request.QueryString = QueryString.Create("ShowTour", value);
        var webHelper = CreateWebHelper(httpContext);

        webHelper.QueryString<bool?>("ShowTour").Should().Be(expected);
    }

    [Test]
    [SetCulture("de-DE")]
    public void QueryStringParsesDecimalInvariantly()
    {
        var httpContext = CreateHttpContext();
        httpContext.Request.QueryString = new QueryString("?price=1.5");
        var webHelper = CreateWebHelper(httpContext);

        webHelper.QueryString<decimal>("price").Should().Be(1.5m);
    }

    [TestCase(false, false, false, false, "http", "/Catalog/Books")]
    [TestCase(true, false, false, false, "http", "/Catalog/Books?Page=2")]
    [TestCase(true, true, false, false, "https", "/Catalog/Books?Page=2")]
    [TestCase(false, true, true, false, "https", "/catalog/books")]
    [TestCase(true, false, true, false, "http", "/catalog/books?page=2")]
    [TestCase(true, true, true, false, "https", "/catalog/books?page=2")]
    [TestCase(true, null, false, true, "https", "/Catalog/Books?Page=2")]
    [TestCase(true, null, false, false, "http", "/Catalog/Books?Page=2")]
    [TestCase(false, false, false, true, "http", "/Catalog/Books")]
    public void CanGetThisPageUrl(bool includeQueryString, bool? useSsl, bool lowercaseUrl, bool isHttps, string expectedScheme, string expectedPathAndQuery)
    {
        var httpContext = CreateHttpContext();
        httpContext.Request.IsHttps = isHttps;
        httpContext.Request.Path = "/Catalog/Books";
        httpContext.Request.QueryString = new QueryString("?Page=2");
        var webHelper = CreateWebHelper(httpContext);

        webHelper.GetThisPageUrl(includeQueryString, useSsl, lowercaseUrl)
            .Should().Be($"{expectedScheme}://{NopTestsDefaults.HostIpAddress}{expectedPathAndQuery}");
    }

    [Test]
    public void CanGetThisPageUrlWithPortAndVirtualDirectory()
    {
        var httpContext = CreateHttpContext("127.0.0.1:8080");
        httpContext.Request.PathBase = "/Shop";
        httpContext.Request.Path = "/Catalog";
        httpContext.Request.QueryString = new QueryString("?A=1");
        var webHelper = CreateWebHelper(httpContext);

        webHelper.GetThisPageUrl(true, false, true).Should().Be("http://127.0.0.1:8080/shop/catalog?a=1");
    }

    [Test]
    [SetCulture("tr-TR")]
    public void GetThisPageUrlLowercasesInvariantlyUnderTurkishCulture()
    {
        var httpContext = CreateHttpContext();
        httpContext.Request.Path = "/INDEX";
        httpContext.Request.QueryString = new QueryString("?ID=1");
        var webHelper = CreateWebHelper(httpContext);

        webHelper.GetThisPageUrl(true, false, true).Should().Be($"http://{NopTestsDefaults.HostIpAddress}/index?id=1");
    }

    [TestCase("127.0.0.1:8080", false, "http://127.0.0.1:8080/")]
    [TestCase("127.0.0.1:8080", true, "https://127.0.0.1:8080/")]
    [TestCase("[::1]:5000", false, "http://[::1]:5000/")]
    [TestCase("[2001:db8::1]:8443", true, "https://[2001:db8::1]:8443/")]
    public void CanGetStoreHostWithNonDefaultPort(string host, bool useSsl, string expected)
    {
        var webHelper = CreateWebHelper(CreateHttpContext(host));

        webHelper.GetStoreHost(useSsl).Should().Be(expected);
    }

    [Test]
    public void GetStoreHostIsEmptyWithoutHostHeader()
    {
        var webHelper = CreateWebHelper(new DefaultHttpContext());

        webHelper.GetStoreHost(false).Should().BeEmpty();
    }

    [TestCase("127.0.0.1:8080", "", false, false, "http://127.0.0.1:8080/")]
    [TestCase("127.0.0.1:8080", "", true, false, "https://127.0.0.1:8080/")]
    [TestCase("127.0.0.1:8080", "/shop", false, false, "http://127.0.0.1:8080/shop/")]
    [TestCase("127.0.0.1:8443", "/shop", true, true, "https://127.0.0.1:8443/shop/")]
    [TestCase("127.0.0.1:8443", "", null, true, "https://127.0.0.1:8443/")]
    [TestCase("127.0.0.1:8080", "", null, false, "http://127.0.0.1:8080/")]
    public void CanGetStoreLocationWithNonDefaultPort(string host, string pathBase, bool? useSsl, bool isHttps, string expected)
    {
        var httpContext = CreateHttpContext(host);
        httpContext.Request.PathBase = pathBase;
        httpContext.Request.IsHttps = isHttps;
        var webHelper = CreateWebHelper(httpContext);

        webHelper.GetStoreLocation(useSsl).Should().Be(expected);
    }

    [Test]
    public void GetStoreLocationFallsBackToStoreUrlWithoutHostHeader()
    {
        var webHelper = CreateWebHelper(new DefaultHttpContext());

        webHelper.GetStoreLocation(false).Should().Be($"http://{NopTestsDefaults.HostIpAddress}/");
    }

    [TestCase("2001:db8::1", "2001:db8::1")]
    [TestCase("2001:0DB8:0000:0000:0000:0000:0000:0001", "2001:db8::1")]
    [TestCase("::1", "127.0.0.1")]
    [TestCase("::ffff:192.168.1.10", "::ffff:192.168.1.10")]
    [TestCase("fe80::1%2", "fe80::1%2")]
    [TestCase("203.0.113.5", "203.0.113.5")]
    public void CanGetCurrentIpAddress(string remoteIpAddress, string expected)
    {
        var httpContext = CreateHttpContext();
        httpContext.Connection.RemoteIpAddress = ParseIpAddress(remoteIpAddress);
        var webHelper = CreateWebHelper(httpContext);

        webHelper.GetCurrentIpAddress().Should().Be(expected);
    }

    [Test]
    public void GetCurrentIpAddressIsEmptyWithoutRemoteAddress()
    {
        var webHelper = CreateWebHelper(CreateHttpContext());

        webHelper.GetCurrentIpAddress().Should().BeEmpty();
    }

    [TestCase("127.0.0.1", null, true)]
    [TestCase("::1", null, true)]
    [TestCase("::ffff:127.0.0.1", null, true)]
    [TestCase("10.0.0.5", "10.0.0.5", true)]
    [TestCase("2001:db8::5", "2001:db8::5", true)]
    [TestCase("10.0.0.5", "10.0.0.1", false)]
    [TestCase("203.0.113.5", null, false)]
    [TestCase("203.0.113.5", "::1", false)]
    [TestCase(null, null, true)]
    public void CanDetectLocalRequest(string remoteIpAddress, string localIpAddress, bool expected)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Connection.RemoteIpAddress = ParseIpAddress(remoteIpAddress);
        httpContext.Connection.LocalIpAddress = ParseIpAddress(localIpAddress);

        _webHelper.IsLocalRequest(httpContext.Request).Should().Be(expected);
    }

    [TestCase("/css/styles.css", "?v=1", true)]
    [TestCase("/CSS/STYLES.CSS", "", true)]
    [TestCase("/catalog/books", "", false)]
    [TestCase("/catalog/books", "?file=styles.css", false)]
    [TestCase("/themes/default.v2/page", "", false)]
    [TestCase("/themes/default.v2/styles.css", "", true)]
    [TestCase("/files/archive.tar.gz", "", true)]
    [TestCase("/files/report.unknownext", "", false)]
    [TestCase("/", "", false)]
    public void CanDetectStaticResource(string path, string queryString, bool expected)
    {
        var httpContext = CreateHttpContext();
        httpContext.Request.Path = path;
        httpContext.Request.QueryString = new QueryString(queryString);
        var webHelper = CreateWebHelper(httpContext);

        webHelper.IsStaticResource().Should().Be(expected);
    }

    [TestCase(null, false)]
    [TestCase("XMLHttpRequest", true)]
    [TestCase("Fetch", false)]
    public void CanDetectAjaxRequest(string requestedWith, bool expected)
    {
        var httpContext = new DefaultHttpContext();
        if (requestedWith != null)
            httpContext.Request.Headers.XRequestedWith = requestedWith;

        _webHelper.IsAjaxRequest(httpContext.Request).Should().Be(expected);
    }

    [Test]
    public void IsAjaxRequestThrowsForNullRequest()
    {
        Assert.Throws<ArgumentNullException>(() => _webHelper.IsAjaxRequest(null))
            .ParamName.Should().Be("request");
    }

    [Test]
    public void IsPostBeingDoneIsFalseWhenNotSet()
    {
        var webHelper = CreateWebHelper(CreateHttpContext());

        webHelper.IsPostBeingDone.Should().BeFalse();
    }

    [Test]
    public void IsPostBeingDoneIsScopedToRequest()
    {
        var httpContext = CreateHttpContext();
        var webHelper = CreateWebHelper(httpContext);

        webHelper.IsPostBeingDone = true;

        CreateWebHelper(httpContext).IsPostBeingDone.Should().BeTrue();
        CreateWebHelper(CreateHttpContext()).IsPostBeingDone.Should().BeFalse();
    }

    [Test]
    public void IsPostBeingDoneCanBeReset()
    {
        var webHelper = CreateWebHelper(CreateHttpContext());

        webHelper.IsPostBeingDone = true;
        webHelper.IsPostBeingDone = false;

        webHelper.IsPostBeingDone.Should().BeFalse();
    }

    [TestCase(StatusCodes.Status200OK, false)]
    [TestCase(StatusCodes.Status301MovedPermanently, true)]
    [TestCase(StatusCodes.Status302Found, true)]
    [TestCase(StatusCodes.Status304NotModified, false)]
    [TestCase(StatusCodes.Status404NotFound, false)]
    public void CanDetectRequestBeingRedirected(int statusCode, bool expected)
    {
        var httpContext = CreateHttpContext();
        httpContext.Response.StatusCode = statusCode;
        var webHelper = CreateWebHelper(httpContext);

        webHelper.IsRequestBeingRedirected.Should().Be(expected);
    }

    [TestCase(null, "/shop/caf%C3%A9/a%20b?x=1")]
    [TestCase("", "/shop/caf%C3%A9/a%20b?x=1")]
    [TestCase("/shop/raw%2Fpath?x=%20", "/shop/raw%2Fpath?x=%20")]
    public void CanGetRawUrl(string rawTarget, string expected)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.PathBase = "/shop";
        httpContext.Request.Path = "/café/a b";
        httpContext.Request.QueryString = new QueryString("?x=1");
        httpContext.Features.Get<IHttpRequestFeature>().RawTarget = rawTarget;

        _webHelper.GetRawUrl(httpContext.Request).Should().Be(expected);
    }

    [Test]
    public void GetRawUrlIsEmptyForEmptyRequest()
    {
        _webHelper.GetRawUrl(new DefaultHttpContext().Request).Should().BeEmpty();
    }

    [Test]
    public void GetUrlReferrerIsEmptyWithoutRefererHeader()
    {
        var webHelper = CreateWebHelper(CreateHttpContext());

        webHelper.GetUrlReferrer().Should().BeNullOrEmpty();
    }

    [TestCase(true, "https")]
    [TestCase(false, "http")]
    public void CanGetCurrentRequestProtocol(bool isHttps, string expected)
    {
        var httpContext = CreateHttpContext();
        httpContext.Request.IsHttps = isHttps;
        var webHelper = CreateWebHelper(httpContext);

        webHelper.IsCurrentConnectionSecured().Should().Be(isHttps);
        webHelper.GetCurrentRequestProtocol().Should().Be(expected);
    }

    [Test]
    public void RequestDependentMembersReturnDefaultsWithoutHttpContext()
    {
        var webHelper = CreateWebHelper(null);

        webHelper.GetUrlReferrer().Should().BeEmpty();
        webHelper.GetCurrentIpAddress().Should().BeEmpty();
        webHelper.GetThisPageUrl(true).Should().BeEmpty();
        webHelper.IsCurrentConnectionSecured().Should().BeFalse();
        webHelper.GetCurrentRequestProtocol().Should().Be("http");
        webHelper.GetStoreHost(true).Should().BeEmpty();
        webHelper.IsStaticResource().Should().BeFalse();
        webHelper.QueryString<int>("id").Should().Be(0);
    }

    private IWebHelper CreateWebHelper(HttpContext httpContext)
    {
        var httpContextAccessor = new Mock<IHttpContextAccessor>();
        httpContextAccessor.Setup(p => p.HttpContext).Returns(httpContext);

        return ActivatorUtilities.CreateInstance<WebHelper>(ServiceProvider, httpContextAccessor.Object);
    }

    private static DefaultHttpContext CreateHttpContext(string host = null)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers.Host = host ?? NopTestsDefaults.HostIpAddress;

        return httpContext;
    }

    private static System.Net.IPAddress ParseIpAddress(string address)
    {
        return address == null ? null : System.Net.IPAddress.Parse(address);
    }
}