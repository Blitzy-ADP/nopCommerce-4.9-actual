using FluentAssertions;
using Nop.Core.Domain.Seo;
using Nop.Services.Configuration;
using Nop.Services.Seo;
using NUnit.Framework;

namespace Nop.Tests.Nop.Services.Tests.Seo;

[TestFixture]
public class SeoExtensionsTests : ServiceTest
{
    private IUrlRecordService _urlRecordService;

    [OneTimeSetUp]
    public void SetUp()
    {
        _urlRecordService = GetService<IUrlRecordService>();
    }

    [Test]
    public async Task ShouldReturnLowercase()
    {
        var seName = await _urlRecordService.GetSeNameAsync("tEsT", false, false);
        seName.Should().Be("test");
    }

    [Test]
    public async Task ShouldAllowAllLatinChars()
    {
        var seName = await _urlRecordService.GetSeNameAsync("abcdefghijklmnopqrstuvwxyz1234567890", false, false);
        seName.Should().Be("abcdefghijklmnopqrstuvwxyz1234567890");
    }

    [Test]
    public async Task ShouldRemoveIllegalChars()
    {
        var seName = await _urlRecordService.GetSeNameAsync("test!@#$%^&*()+<>?/", false, false);
        seName.Should().Be("test");
    }

    [Test]
    public async Task ShouldReplaceSpaceWithDash()
    {
        var seName = await _urlRecordService.GetSeNameAsync("test test", false, false);
        seName.Should().Be("test-test");
        seName = await _urlRecordService.GetSeNameAsync("test     test", false, false);
        seName.Should().Be("test-test");
    }

    [Test]
    public async Task CanConvertNonWesternChars()
    {
        //German letters with diacritics
        var seName = await _urlRecordService.GetSeNameAsync("testäöü", true, false);
        seName.Should().Be("testaou");
        seName = await _urlRecordService.GetSeNameAsync("testäöü", false, false);
        seName.Should().Be("test");
    }

    [Test]
    public async Task CanAllowUnicodeChars()
    {
        //Russian letters
        var seName = await _urlRecordService.GetSeNameAsync("testтест", false, true);
        seName.Should().Be("testтест");
        seName = await _urlRecordService.GetSeNameAsync("testтест", false, false);
        seName.Should().Be("test");
    }

    [Test]
    public async Task ShouldReturnNullForNullName([Values] bool convertNonWesternChars, [Values] bool allowUnicodeCharsInUrls)
    {
        var seName = await _urlRecordService.GetSeNameAsync(null, convertNonWesternChars, allowUnicodeCharsInUrls);
        seName.Should().BeNull();
    }

    [Test]
    public async Task ShouldReturnEmptySeNameForNameWithoutSlugChars(
        [Values("", " \u00A0\t\r\n\u2003 ", "!@#$%^&*()+=<>?/\\|~`'\".,;:[]{}")] string name,
        [Values] bool convertNonWesternChars,
        [Values] bool allowUnicodeCharsInUrls)
    {
        var seName = await _urlRecordService.GetSeNameAsync(name, convertNonWesternChars, allowUnicodeCharsInUrls);
        seName.Should().BeEmpty();
    }

    [TestCase("  test  ", "test")]
    [TestCase("test - - test", "test-test")]
    [TestCase("test---test", "test-test")]
    [TestCase("--test--", "-test-")]
    [TestCase("  -  test  -  ", "-test-")]
    [TestCase("test!-!test", "test-test")]
    [TestCase("test___test", "test_test")]
    [TestCase("test_-_test", "test_-_test")]
    public async Task ShouldCollapseSpacesAndDashes(string name, string expectedSeName)
    {
        var seName = await _urlRecordService.GetSeNameAsync(name, false, false);
        seName.Should().Be(expectedSeName);
    }

    [TestCase(true, false)]
    [TestCase(true, true)]
    public async Task ShouldGiveSameSeNameForPrecomposedAndDecomposedAccent(bool convertNonWesternChars, bool allowUnicodeCharsInUrls)
    {
        var precomposed = await _urlRecordService.GetSeNameAsync("caf\u00E9", convertNonWesternChars, allowUnicodeCharsInUrls);
        var decomposed = await _urlRecordService.GetSeNameAsync("cafe\u0301", convertNonWesternChars, allowUnicodeCharsInUrls);
        decomposed.Should().Be(precomposed);
    }

    [TestCase("caf\u00E9", false, false, "caf")]
    [TestCase("caf\u00E9", true, false, "cafe")]
    [TestCase("caf\u00E9", false, true, "caf\u00E9")]
    [TestCase("caf\u00E9", true, true, "cafe")]
    [TestCase("stra\u00DFe", false, false, "strae")]
    [TestCase("stra\u00DFe", true, false, "strase")]
    [TestCase("stra\u00DFe", false, true, "stra\u00DFe")]
    [TestCase("stra\u00DFe", true, true, "strase")]
    [TestCase("\u0130stanbul", false, false, "stanbul")]
    [TestCase("\u0130stanbul", true, false, "istanbul")]
    [TestCase("\u0130stanbul", false, true, "\u0130stanbul")]
    [TestCase("\u0130stanbul", true, true, "istanbul")]
    [TestCase("kap\u0131", false, false, "kap")]
    [TestCase("kap\u0131", true, false, "kapi")]
    [TestCase("kap\u0131", false, true, "kap\u0131")]
    [TestCase("kap\u0131", true, true, "kapi")]
    [TestCase("\uFB01le", false, false, "le")]
    [TestCase("\uFB01le", true, false, "file")]
    [TestCase("\uFB01le", false, true, "\uFB01le")]
    [TestCase("\uFB01le", true, true, "file")]
    [TestCase("test \uD83D\uDE00 test", false, false, "test-test")]
    [TestCase("test \uD83D\uDE00 test", true, false, "test-test")]
    [TestCase("test \uD83D\uDE00 test", false, true, "test-test")]
    [TestCase("test \uD83D\uDE00 test", true, true, "test-test")]
    [TestCase("test\u0645\u0631\u062D\u0628\u0627", false, false, "test")]
    [TestCase("test\u0645\u0631\u062D\u0628\u0627", true, false, "test")]
    [TestCase("test\u0645\u0631\u062D\u0628\u0627", false, true, "test\u0645\u0631\u062D\u0628\u0627")]
    [TestCase("test\u0645\u0631\u062D\u0628\u0627", true, true, "test\u0645\u0631\u062D\u0628\u0627")]
    [TestCase("test\u4E2D\u6587", false, false, "test")]
    [TestCase("test\u4E2D\u6587", true, false, "test")]
    [TestCase("test\u4E2D\u6587", false, true, "test\u4E2D\u6587")]
    [TestCase("test\u4E2D\u6587", true, true, "test\u4E2D\u6587")]
    public async Task ShouldApplyCharacterRulesToNonWesternName(string name, bool convertNonWesternChars, bool allowUnicodeCharsInUrls, string expectedSeName)
    {
        var seName = await _urlRecordService.GetSeNameAsync(name, convertNonWesternChars, allowUnicodeCharsInUrls);
        seName.Should().Be(expectedSeName);
    }

    [TestCase("\u0130stanbul", false, false, "stanbul")]
    [TestCase("\u0130stanbul", true, false, "istanbul")]
    [TestCase("\u0130stanbul", false, true, "\u0130stanbul")]
    [TestCase("\u0130stanbul", true, true, "istanbul")]
    [TestCase("kap\u0131", false, false, "kap")]
    [TestCase("kap\u0131", true, false, "kapi")]
    [TestCase("kap\u0131", false, true, "kap\u0131")]
    [TestCase("kap\u0131", true, true, "kapi")]
    [TestCase("ISTANBUL", false, false, "istanbul")]
    [TestCase("ISTANBUL", true, false, "istanbul")]
    [TestCase("ISTANBUL", false, true, "istanbul")]
    [TestCase("ISTANBUL", true, true, "istanbul")]
    [SetCulture("tr-TR")]
    public async Task ShouldApplyCharacterRulesToNonWesternNameUnderTurkishCulture(string name, bool convertNonWesternChars, bool allowUnicodeCharsInUrls, string expectedSeName)
    {
        await ShouldApplyCharacterRulesToNonWesternName(name, convertNonWesternChars, allowUnicodeCharsInUrls, expectedSeName);
    }

    [Test]
    public async Task ValidateSeNameShouldTruncateLongNameToMaximumLength()
    {
        var name = string.Concat(Enumerable.Repeat("Abcde", 100));
        var seName = await _urlRecordService.ValidateSeNameAsync(1000001, "Product", null, name, true);
        seName.Should().HaveLength(NopSeoDefaults.SearchEngineNameLength).And.Be(string.Concat(Enumerable.Repeat("abcde", 40)));
    }

    [TestCase("admin", "admin-2")]
    [TestCase("Login", "login-2")]
    [TestCase("multi-factor-verification", "multi-factor-verification-2")]
    [TestCase("EN", "en-2")]
    public async Task ValidateSeNameShouldSuffixReservedSlug(string seName, string expectedSeName)
    {
        var validSeName = await _urlRecordService.ValidateSeNameAsync(1000001, "Product", seName, null, true);
        validSeName.Should().Be(expectedSeName);
    }

    [Test]
    public async Task ValidateSeNameShouldSuffixSlugReservedInSettings()
    {
        var settingService = GetService<ISettingService>();
        var seoSettings = GetService<SeoSettings>();
        var reservedUrlRecordSlugs = seoSettings.ReservedUrlRecordSlugs.ToList();

        try
        {
            seoSettings.ReservedUrlRecordSlugs.Add("seo-edge-reserved");
            await settingService.SaveSettingAsync(seoSettings, settings => settings.ReservedUrlRecordSlugs);

            var seName = await GetService<IUrlRecordService>().ValidateSeNameAsync(1000001, "Product", "Seo Edge Reserved", null, true);
            seName.Should().Be("seo-edge-reserved-2");
        }
        finally
        {
            seoSettings.ReservedUrlRecordSlugs = reservedUrlRecordSlugs;
            await settingService.SaveSettingAsync(seoSettings, settings => settings.ReservedUrlRecordSlugs);
        }
    }

    [TestCase(1000003, "Product", "seo-edge-taken-3")]
    [TestCase(1000001, "Category", "seo-edge-taken-3")]
    [TestCase(1000002, "Category", "seo-edge-taken-2")]
    [TestCase(1000001, "Product", "seo-edge-taken")]
    [TestCase(1000001, "pRODUCT", "seo-edge-taken")]
    public async Task ValidateSeNameShouldSuffixSlugOnlyWhenOwnedByAnotherEntity(int entityId, string entityName, string expectedSeName)
    {
        List<UrlRecord> urlRecords =
        [
            new() { EntityId = 1000001, EntityName = "Product", Slug = "seo-edge-taken", IsActive = true, LanguageId = 0 },
            new() { EntityId = 1000002, EntityName = "Category", Slug = "seo-edge-taken-2", IsActive = true, LanguageId = 0 }
        ];

        try
        {
            foreach (var urlRecord in urlRecords)
                await _urlRecordService.InsertUrlRecordAsync(urlRecord);

            var seName = await _urlRecordService.ValidateSeNameAsync(entityId, entityName, "Seo Edge Taken", null, true);
            seName.Should().Be(expectedSeName);
        }
        finally
        {
            await _urlRecordService.DeleteUrlRecordsAsync(urlRecords.Where(urlRecord => urlRecord.Id > 0).ToList());
        }
    }

    [TestCase("!@#$%", null, true, "1000004")]
    [TestCase("!@#$%", null, false, "")]
    [TestCase(null, null, true, "1000004")]
    [TestCase("   ", "Seo Edge Name", true, "seo-edge-name")]
    [TestCase("!@#$%", "Seo Edge Name", true, "1000004")]
    public async Task ValidateSeNameShouldHandleEmptySeName(string seName, string name, bool ensureNotEmpty, string expectedSeName)
    {
        var validSeName = await _urlRecordService.ValidateSeNameAsync(1000004, "Product", seName, name, ensureNotEmpty);
        validSeName.Should().Be(expectedSeName);
    }
}