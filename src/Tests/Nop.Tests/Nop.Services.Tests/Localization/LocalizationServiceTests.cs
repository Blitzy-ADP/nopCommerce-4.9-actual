using FluentAssertions;
using Humanizer;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Localization;
using Nop.Core.Events;
using Nop.Data;
using Nop.Services.Events;
using Nop.Services.Localization;
using Nop.Tests.Nop.Core.Tests;
using NUnit.Framework;

namespace Nop.Tests.Nop.Services.Tests.Localization;

[TestFixture]
public class LocalizationServiceTests : ServiceTest
{
    private ILocalizationService _localizationService;
    private IRepository<LocaleStringResource> _lsrRepository;
    private const string PREFIX = "Nop.Tests.Nop.Services.Tests.Localization";
    private Dictionary<string, string> _resources;

    [OneTimeSetUp]
    public void SetUp()
    {
        _localizationService = GetService<ILocalizationService>();
        _lsrRepository = GetService<IRepository<LocaleStringResource>>();

        _resources = new Dictionary<string, string>
        {
            [$"{PREFIX}.Val1"] = "Value1",
            [$"{PREFIX}.Val2"] = "Value2",
            [$"{PREFIX}.Val3"] = "Value3"
        };
    }

    [TearDown]
    public async Task TearDown()
    {
        await _localizationService.DeleteLocaleResourcesAsync(PREFIX);
    }

    protected IQueryable<LocaleStringResource> Filter(Dictionary<string, string> resources, IQueryable<LocaleStringResource> query)
    {
        query = query.Where(p =>
            resources.Keys.Select(k => k.ToLowerInvariant()).Contains(p.ResourceName));

        return query;
    }

    [Test]
    public async Task CanAddOrUpdateLocaleResource()
    {
        var localeStringResources = await _lsrRepository.GetAllAsync(query => Filter(_resources, query));

        localeStringResources.Any().Should().BeFalse();

        await _localizationService.AddOrUpdateLocaleResourceAsync(_resources);

        localeStringResources = await _lsrRepository.GetAllAsync(query => Filter(_resources, query));

        localeStringResources.Any().Should().BeTrue();
        localeStringResources.Count.Should().Be(3);
    }

    [Test]
    public async Task AddOrUpdateLocaleResourceShouldIgnoreKeyCase()
    {
        await _localizationService.AddOrUpdateLocaleResourceAsync(_resources);
        await _localizationService.AddOrUpdateLocaleResourceAsync(_resources.ToDictionary(p => p.Key.ToUpperInvariant(), p => p.Value));
        await _localizationService.AddOrUpdateLocaleResourceAsync(_resources.ToDictionary(p => p.Key.ToLowerInvariant(), p => p.Value));
        await _localizationService.AddOrUpdateLocaleResourceAsync(_resources.ToDictionary(p => p.Key.Camelize(), p => p.Value));
        await _localizationService.AddOrUpdateLocaleResourceAsync(_resources.ToDictionary(p => p.Key.Pascalize(), p => p.Value));

        var rez = _lsrRepository.Table
            .Where(p => p.ResourceName.StartsWith(PREFIX, StringComparison.InvariantCultureIgnoreCase)).ToList();

        rez.Count.Should().Be(3);
    }

    [Test]
    public async Task AddOrUpdateLocaleResourceShouldNotIgnoreValueCase()
    {
        await _localizationService.AddOrUpdateLocaleResourceAsync(_resources);

        var rez = _lsrRepository.Table
            .Where(p => p.ResourceName.StartsWith(PREFIX, StringComparison.InvariantCultureIgnoreCase)).ToList();

        rez.Count.Should().Be(3);
        rez.Count(p => p.ResourceValue == p.ResourceValue.ToUpperInvariant()).Should().Be(0);

        rez.Count(p => _resources.ContainsValue(p.ResourceValue)).Should().Be(3);

        await _localizationService.AddOrUpdateLocaleResourceAsync(_resources.ToDictionary(p => p.Key.ToUpperInvariant(), p => p.Value.ToUpperInvariant()));

        rez = _lsrRepository.Table
            .Where(p => p.ResourceName.StartsWith(PREFIX, StringComparison.InvariantCultureIgnoreCase)).ToList();

        rez.Count.Should().Be(3);
        rez.Count(p => p.ResourceValue == p.ResourceValue.ToUpperInvariant()).Should().Be(3);
        rez.Count(p => _resources.ContainsValue(p.ResourceValue)).Should().Be(0);
    }

    [Test]
    public async Task AddOrUpdateLocaleResourceShouldSkipAlreadyExistsResources()
    {
        LocaleResourceConsumer.UpdateCount = 0;

        await _localizationService.AddOrUpdateLocaleResourceAsync(_resources);
        await _localizationService.AddOrUpdateLocaleResourceAsync(_resources.ToDictionary(p => p.Key.ToUpperInvariant(), p => p.Value));
        await _localizationService.AddOrUpdateLocaleResourceAsync(_resources.ToDictionary(p => p.Key.ToLowerInvariant(), p => p.Value));
        await _localizationService.AddOrUpdateLocaleResourceAsync(_resources.ToDictionary(p => p.Key.Camelize(), p => p.Value));
        await _localizationService.AddOrUpdateLocaleResourceAsync(_resources.ToDictionary(p => p.Key.Pascalize(), p => p.Value));

        LocaleResourceConsumer.UpdateCount.Should().Be(0);
        await _localizationService.AddOrUpdateLocaleResourceAsync(_resources.ToDictionary(p => p.Key.ToUpperInvariant(), p => p.Value.ToUpperInvariant()));

        LocaleResourceConsumer.UpdateCount.Should().Be(3);
    }

    [Test]
    public async Task AddOrUpdateLocaleResourceShouldApdateAllResorcesIfLangIdIsNull()
    {
        var languageService = GetService<ILanguageService>();
        var language = new Language
        {
            Name = "test lang",
            LanguageCulture = "en"
        };
        await languageService.InsertLanguageAsync(language);
        await _localizationService.AddOrUpdateLocaleResourceAsync(_resources, 1);
        await _localizationService.AddOrUpdateLocaleResourceAsync(_resources, language.Id);
        LocaleResourceConsumer.UpdateCount = 0;
        await _localizationService.AddOrUpdateLocaleResourceAsync(_resources.ToDictionary(p => p.Key, p => p.Value.ToUpperInvariant()), null);
        await languageService.DeleteLanguageAsync(language);
        LocaleResourceConsumer.UpdateCount.Should().Be(6);
    }

    [Test]
    public async Task CanDeleteLocaleResources()
    {
        await _localizationService.AddOrUpdateLocaleResourceAsync(_resources);

        var rez = _lsrRepository.Table
            .Where(p => p.ResourceName.StartsWith(PREFIX, StringComparison.InvariantCultureIgnoreCase)).ToList();

        rez.Count.Should().Be(3);

        await _localizationService.DeleteLocaleResourcesAsync(PREFIX);

        rez = _lsrRepository.Table
            .Where(p => p.ResourceName.StartsWith(PREFIX, StringComparison.InvariantCultureIgnoreCase)).ToList();

        rez.Count.Should().Be(0);
    }

    [Test]
    public async Task DeleteLocaleResourcesShuoldIgnoreCase()
    {
        await _localizationService.AddOrUpdateLocaleResourceAsync(_resources);

        var rez = _lsrRepository.Table
            .Where(p => p.ResourceName.StartsWith(PREFIX, StringComparison.InvariantCultureIgnoreCase)).ToList();

        rez.Count.Should().Be(3);

        await _localizationService.DeleteLocaleResourcesAsync(PREFIX.ToUpperInvariant());

        rez = _lsrRepository.Table
            .Where(p => p.ResourceName.StartsWith(PREFIX, StringComparison.InvariantCultureIgnoreCase)).ToList();

        rez.Count.Should().Be(0);
    }

    public class LocaleResourceConsumer : IConsumer<EntityUpdatedEvent<LocaleStringResource>>
    {
        public static int UpdateCount { get; set; }

        public Task HandleEventAsync(EntityUpdatedEvent<LocaleStringResource> eventMessage)
        {
            UpdateCount += 1;

            return Task.CompletedTask;
        }
    }

    private static async Task<Language> GetDefaultLanguageAsync()
    {
        return (await GetService<ILanguageService>().GetAllLanguagesAsync()).First();
    }

    private static Category CreateCategory()
    {
        return new Category { Id = int.MaxValue, Name = "Default name" };
    }

    private static async Task<LocalizedProperty> InsertLocalizedNameAsync(Category category, int languageId, string localeValue)
    {
        var localizedProperty = new LocalizedProperty
        {
            EntityId = category.Id,
            LanguageId = languageId,
            LocaleKeyGroup = nameof(Category),
            LocaleKey = nameof(Category.Name),
            LocaleValue = localeValue
        };

        await GetService<IRepository<LocalizedProperty>>().InsertAsync(localizedProperty);

        return localizedProperty;
    }

    private static StreamReader CreateXmlStreamReader(string xml)
    {
        var stream = new MemoryStream();

        using (var writer = new StreamWriter(stream, leaveOpen: true))
            writer.Write(xml);

        stream.Position = 0;

        return new StreamReader(stream);
    }

    private static string CreateLanguageXml(params (string name, string value)[] resources)
    {
        var localeResources = string.Concat(resources.Select(resource =>
            $"<LocaleResource Name=\"{resource.name}\"><Value>{resource.value}</Value></LocaleResource>"));

        return $"<?xml version=\"1.0\" encoding=\"utf-8\"?><Language Name=\"English\" SupportedVersion=\"4.90\">{localeResources}</Language>";
    }

    private List<LocaleStringResource> GetPrefixedResources(int languageId)
    {
        return _lsrRepository.Table
            .Where(p => p.LanguageId == languageId && p.ResourceName.StartsWith(PREFIX, StringComparison.InvariantCultureIgnoreCase))
            .AsEnumerable()
            .OrderBy(p => p.ResourceName, StringComparer.Ordinal)
            .ToList();
    }

    private async Task AddOrUpdateResourcesAsync(IDictionary<string, string> resources, bool useAsync)
    {
        if (useAsync)
            await _localizationService.AddOrUpdateLocaleResourceAsync(resources);
        else
            _localizationService.AddOrUpdateLocaleResource(resources);
    }

    private async Task DeleteResourcesAsync(IList<string> resourceNames, bool useAsync, int? languageId)
    {
        if (useAsync)
            await _localizationService.DeleteLocaleResourcesAsync(resourceNames, languageId);
        else
            _localizationService.DeleteLocaleResources(resourceNames, languageId);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task AddOrUpdateLocaleResourceShouldNotChangeAnythingForEmptyDictionary(bool useAsync)
    {
        var count = _lsrRepository.Table.Count();
        var updateCount = LocaleResourceConsumer.UpdateCount;

        try
        {
            await AddOrUpdateResourcesAsync(new Dictionary<string, string>(), useAsync);

            _lsrRepository.Table.Count().Should().Be(count);
            LocaleResourceConsumer.UpdateCount.Should().Be(updateCount);
        }
        finally
        {
            LocaleResourceConsumer.UpdateCount = updateCount;
        }
    }

    [TestCase("en-US", true)]
    [TestCase("en-US", false)]
    [TestCase("tr-TR", true)]
    [TestCase("tr-TR", false)]
    public async Task AddOrUpdateLocaleResourceShouldCollapseKeysDifferingOnlyInCase(string cultureName, bool useAsync)
    {
        var language = await GetDefaultLanguageAsync();
        var name = $"{PREFIX}.Title.Ünïcödé";

        try
        {
            using var cultureScope = new CultureScope(cultureName);

            await AddOrUpdateResourcesAsync(new Dictionary<string, string> { [name] = "Value1" }, useAsync);
            await AddOrUpdateResourcesAsync(new Dictionary<string, string> { [name.ToUpperInvariant()] = "Value2" }, useAsync);
            await AddOrUpdateResourcesAsync(new Dictionary<string, string> { [name.ToLowerInvariant()] = "Value3" }, useAsync);

            var resources = GetPrefixedResources(language.Id);

            resources.Select(p => p.ResourceName).Should().Equal(name.ToLowerInvariant());
            resources.Select(p => p.ResourceValue).Should().Equal("Value3");
        }
        finally
        {
            await _localizationService.DeleteLocaleResourcesAsync(PREFIX);
        }
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task AddOrUpdateLocaleResourceShouldRejectKeysDifferingOnlyInCaseWithinOneCall(bool useAsync)
    {
        var language = await GetDefaultLanguageAsync();
        var resources = new Dictionary<string, string>
        {
            [$"{PREFIX}.Val1"] = "Value1",
            [$"{PREFIX}.VAL1"] = "Value2"
        };

        try
        {
            var act = () => AddOrUpdateResourcesAsync(resources, useAsync);

            await act.Should().ThrowExactlyAsync<ArgumentException>();
            GetPrefixedResources(language.Id).Should().BeEmpty();
        }
        finally
        {
            await _localizationService.DeleteLocaleResourcesAsync(PREFIX);
        }
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task AddOrUpdateLocaleResourceShouldKeepUnicodeNamesAndValues(bool useAsync)
    {
        var language = await GetDefaultLanguageAsync();
        var name = $"{PREFIX}.Ключ.名前.Ünïcödé.😀";
        var value = "Значение – 値 – ✓ – 😀 – e\u0301 – مرحبا";

        try
        {
            await AddOrUpdateResourcesAsync(new Dictionary<string, string> { [name] = value }, useAsync);

            var resources = GetPrefixedResources(language.Id);

            resources.Select(p => p.ResourceName).Should().Equal(name.ToLowerInvariant());
            resources.Select(p => p.ResourceValue).Should().Equal(value);
            (await _localizationService.GetResourceAsync(name.ToUpperInvariant(), language.Id, false)).Should().Be(value);
        }
        finally
        {
            await _localizationService.DeleteLocaleResourcesAsync(PREFIX);
        }
    }

    [Test]
    public async Task AddOrUpdateLocaleResourceShouldStoreAndUpdateValueOf4000Characters()
    {
        var language = await GetDefaultLanguageAsync();
        var name = $"{PREFIX}.LongValue";
        var value = string.Concat(Enumerable.Repeat("Жx", 2000));
        var changedValue = value[..^1] + "y";
        var previousUpdateCount = LocaleResourceConsumer.UpdateCount;

        try
        {
            await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string> { [name] = value });

            var resources = GetPrefixedResources(language.Id);

            resources.Select(p => p.ResourceValue).Should().Equal(value);
            resources[0].ResourceValue.Should().HaveLength(4000);

            var updateCount = LocaleResourceConsumer.UpdateCount;
            await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string> { [name] = value });
            LocaleResourceConsumer.UpdateCount.Should().Be(updateCount);

            await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string> { [name] = changedValue });
            LocaleResourceConsumer.UpdateCount.Should().Be(updateCount + 1);
            GetPrefixedResources(language.Id).Select(p => p.ResourceValue).Should().Equal(changedValue);
            (await _localizationService.GetResourceAsync(name, language.Id, false)).Should().Be(changedValue);
        }
        finally
        {
            LocaleResourceConsumer.UpdateCount = previousUpdateCount;
            await _localizationService.DeleteLocaleResourcesAsync(PREFIX);
        }
    }

    [TestCase(true, false)]
    [TestCase(true, true)]
    [TestCase(false, false)]
    [TestCase(false, true)]
    public async Task DeleteLocaleResourcesShouldKeepResourcesForEmptyList(bool useAsync, bool byLanguage)
    {
        var language = await GetDefaultLanguageAsync();

        try
        {
            await _localizationService.AddOrUpdateLocaleResourceAsync(_resources);

            await DeleteResourcesAsync(new List<string>(), useAsync, byLanguage ? language.Id : null);

            (await _lsrRepository.GetAllAsync(query => Filter(_resources, query))).Count.Should().Be(3);
        }
        finally
        {
            await _localizationService.DeleteLocaleResourcesAsync(PREFIX);
        }
    }

    [TestCase(true, false)]
    [TestCase(true, true)]
    [TestCase(false, false)]
    [TestCase(false, true)]
    public async Task DeleteLocaleResourcesShouldKeepResourcesForUnknownNames(bool useAsync, bool byLanguage)
    {
        var language = await GetDefaultLanguageAsync();
        var unknownNames = new List<string>
        {
            $"{PREFIX}.Unknown".ToLowerInvariant(),
            $"{PREFIX}.Val".ToLowerInvariant(),
            $"{PREFIX}.Val1.Child".ToLowerInvariant()
        };

        try
        {
            await _localizationService.AddOrUpdateLocaleResourceAsync(_resources);

            await DeleteResourcesAsync(unknownNames, useAsync, byLanguage ? language.Id : null);

            (await _lsrRepository.GetAllAsync(query => Filter(_resources, query))).Count.Should().Be(3);
        }
        finally
        {
            await _localizationService.DeleteLocaleResourcesAsync(PREFIX);
        }
    }

    [TestCase(true, false)]
    [TestCase(true, true)]
    [TestCase(false, false)]
    [TestCase(false, true)]
    public async Task DeleteLocaleResourcesShouldRemoveOnlyMatchingResourcesForDuplicateNames(bool useAsync, bool byLanguage)
    {
        var language = await GetDefaultLanguageAsync();
        var name = $"{PREFIX}.Val1".ToLowerInvariant();

        try
        {
            await _localizationService.AddOrUpdateLocaleResourceAsync(_resources);

            await DeleteResourcesAsync(new List<string> { name, name }, useAsync, byLanguage ? language.Id : null);

            GetPrefixedResources(language.Id).Select(p => p.ResourceName)
                .Should().Equal($"{PREFIX}.Val2".ToLowerInvariant(), $"{PREFIX}.Val3".ToLowerInvariant());
        }
        finally
        {
            await _localizationService.DeleteLocaleResourcesAsync(PREFIX);
        }
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task DeleteLocaleResourcesShouldKeepResourcesOfOtherLanguages(bool useAsync)
    {
        try
        {
            await _localizationService.AddOrUpdateLocaleResourceAsync(_resources);

            await DeleteResourcesAsync(_resources.Keys.Select(key => key.ToLowerInvariant()).ToList(), useAsync, int.MaxValue);

            (await _lsrRepository.GetAllAsync(query => Filter(_resources, query))).Count.Should().Be(3);
        }
        finally
        {
            await _localizationService.DeleteLocaleResourcesAsync(PREFIX);
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task GetResourceShouldReturnDefaultValueForUnknownKey(bool returnEmptyIfNotFound)
    {
        var language = await GetDefaultLanguageAsync();

        var result = await _localizationService.GetResourceAsync($"{PREFIX}.Missing", language.Id, false, "Default value", returnEmptyIfNotFound);

        result.Should().Be("Default value");
    }

    [Test]
    public async Task GetResourceShouldReturnEmptyStringForUnknownKeyIfRequested()
    {
        var language = await GetDefaultLanguageAsync();

        var result = await _localizationService.GetResourceAsync($"{PREFIX}.Missing", language.Id, false, string.Empty, true);

        result.Should().BeEmpty();
    }

    [TestCase(PREFIX + ".Missing", "nop.tests.nop.services.tests.localization.missing")]
    [TestCase("  " + PREFIX + ".MISSING  ", "nop.tests.nop.services.tests.localization.missing")]
    [TestCase(null, "")]
    public async Task GetResourceShouldReturnNormalizedKeyForUnknownKey(string resourceKey, string expected)
    {
        var language = await GetDefaultLanguageAsync();

        var result = await _localizationService.GetResourceAsync(resourceKey, language.Id, false);

        result.Should().Be(expected);
    }

    [TestCase(0)]
    [TestCase(int.MaxValue)]
    public async Task GetResourceShouldNotReturnResourceOfAnotherLanguage(int languageId)
    {
        var language = await GetDefaultLanguageAsync();
        var name = $"{PREFIX}.Val1";

        try
        {
            await _localizationService.AddOrUpdateLocaleResourceAsync(_resources, language.Id);

            (await _localizationService.GetResourceAsync(name, language.Id, false)).Should().Be("Value1");
            (await _localizationService.GetResourceAsync(name, languageId, false)).Should().Be(name.ToLowerInvariant());
            (await _localizationService.GetResourceAsync(name, languageId, false, string.Empty, true)).Should().BeEmpty();
            (await _localizationService.GetResourceAsync(name, languageId, false, "Default value")).Should().Be("Default value");
        }
        finally
        {
            await _localizationService.DeleteLocaleResourcesAsync(PREFIX);
        }
    }

    [Test]
    public async Task ImportResourcesFromXmlShouldNotChangeAnythingForEmptyStream()
    {
        var language = await GetDefaultLanguageAsync();
        var count = _lsrRepository.Table.Count(p => p.LanguageId == language.Id);

        using var reader = new StreamReader(new MemoryStream());
        await _localizationService.ImportResourcesFromXmlAsync(language, reader);

        _lsrRepository.Table.Count(p => p.LanguageId == language.Id).Should().Be(count);
    }

    [Test]
    public async Task ImportResourcesFromXmlShouldThrowForNullLanguage()
    {
        var language = await GetDefaultLanguageAsync();
        using var reader = CreateXmlStreamReader(CreateLanguageXml(($"{PREFIX}.Val1", "Value1")));

        try
        {
            var act = () => _localizationService.ImportResourcesFromXmlAsync(null, reader);

            await act.Should().ThrowExactlyAsync<ArgumentNullException>();
            GetPrefixedResources(language.Id).Should().BeEmpty();
        }
        finally
        {
            await _localizationService.DeleteLocaleResourcesAsync(PREFIX);
        }
    }

    [TestCase("<?xml version=\"1.0\" encoding=\"utf-8\"?><Language Name=\"English\"></Language>")]
    [TestCase("<Language Name=\"English\" />")]
    [TestCase("<Language Name=\"English\"><Resource Name=\"" + PREFIX + ".Other\"><Value>Other</Value></Resource></Language>")]
    [TestCase("<Root><LocaleResource Name=\"" + PREFIX + ".Outside\"><Value>Outside</Value></LocaleResource></Root>")]
    public async Task ImportResourcesFromXmlShouldNotChangeAnythingForXmlWithoutResources(string xml)
    {
        var language = await GetDefaultLanguageAsync();
        var count = _lsrRepository.Table.Count(p => p.LanguageId == language.Id);

        try
        {
            using var reader = CreateXmlStreamReader(xml);
            await _localizationService.ImportResourcesFromXmlAsync(language, reader);

            _lsrRepository.Table.Count(p => p.LanguageId == language.Id).Should().Be(count);
            GetPrefixedResources(language.Id).Should().BeEmpty();
        }
        finally
        {
            await _localizationService.DeleteLocaleResourcesAsync(PREFIX);
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task ImportResourcesFromXmlShouldImportDuplicateNamesOnce(bool resourceExists)
    {
        var language = await GetDefaultLanguageAsync();
        var duplicateName = $"{PREFIX}.Duplicate";
        var sameName = $"{PREFIX}.Same";

        try
        {
            if (resourceExists)
                await _localizationService.AddOrUpdateLocaleResourceAsync(new Dictionary<string, string> { [duplicateName] = "Existing" }, language.Id);

            using var reader = CreateXmlStreamReader(CreateLanguageXml(
                (duplicateName, "First"),
                (duplicateName.ToUpperInvariant(), "Second"),
                (sameName, "Same"),
                (sameName, "Same")));
            await _localizationService.ImportResourcesFromXmlAsync(language, reader);

            var resources = GetPrefixedResources(language.Id);

            resources.Select(p => p.ResourceName).Should().Equal(duplicateName.ToLowerInvariant(), sameName.ToLowerInvariant());
            resources[0].ResourceValue.Should().Be("Second");
            resources[1].ResourceValue.Should().Be("Same");
        }
        finally
        {
            await _localizationService.DeleteLocaleResourcesAsync(PREFIX);
        }
    }

    [TestCase(false, "Value1")]
    [TestCase(true, "Changed")]
    public async Task ImportResourcesFromXmlShouldUpdateExistingResourcesOnlyIfRequested(bool updateExistingResources, string expectedValue)
    {
        var language = await GetDefaultLanguageAsync();
        var newName = $"{PREFIX}.New";

        try
        {
            await _localizationService.AddOrUpdateLocaleResourceAsync(_resources, language.Id);

            using var reader = CreateXmlStreamReader(CreateLanguageXml(($"{PREFIX}.Val1", "Changed"), (newName, "NewValue")));
            await _localizationService.ImportResourcesFromXmlAsync(language, reader, updateExistingResources);

            GetPrefixedResources(language.Id).ToDictionary(p => p.ResourceName, p => p.ResourceValue).Should().Equal(new Dictionary<string, string>
            {
                [$"{PREFIX}.New".ToLowerInvariant()] = "NewValue",
                [$"{PREFIX}.Val1".ToLowerInvariant()] = expectedValue,
                [$"{PREFIX}.Val2".ToLowerInvariant()] = "Value2",
                [$"{PREFIX}.Val3".ToLowerInvariant()] = "Value3"
            });
            (await _localizationService.GetResourceAsync($"{PREFIX}.Val1", language.Id, false)).Should().Be(expectedValue);
        }
        finally
        {
            await _localizationService.DeleteLocaleResourcesAsync(PREFIX);
        }
    }

    [Test]
    public async Task ImportResourcesFromXmlShouldKeepUnicodeAndEscapedValues()
    {
        var language = await GetDefaultLanguageAsync();
        var unicodeName = $"{PREFIX}.Ключ.名前";
        var unicodeValue = "Значение – 値 – ✓ – 😀 – e\u0301 – مرحبا";

        try
        {
            using var reader = CreateXmlStreamReader(CreateLanguageXml(
                (unicodeName, unicodeValue),
                ($"{PREFIX}.Escaped", "&lt;b&gt;Bold&lt;/b&gt; &amp; &quot;quoted&quot; &#x1F600;"),
                ($"{PREFIX}.CData", "<![CDATA[<i>Ünïcödé</i> &amp;]]>"),
                ($"{PREFIX}.Whitespace", "  padded  ")));
            await _localizationService.ImportResourcesFromXmlAsync(language, reader);

            GetPrefixedResources(language.Id).ToDictionary(p => p.ResourceName, p => p.ResourceValue).Should().Equal(new Dictionary<string, string>
            {
                [unicodeName.ToLowerInvariant()] = unicodeValue,
                [$"{PREFIX}.Escaped".ToLowerInvariant()] = "<b>Bold</b> & \"quoted\" 😀",
                [$"{PREFIX}.CData".ToLowerInvariant()] = "<i>Ünïcödé</i> &amp;",
                [$"{PREFIX}.Whitespace".ToLowerInvariant()] = "  padded  "
            });
            (await _localizationService.GetResourceAsync(unicodeName, language.Id, false)).Should().Be(unicodeValue);
        }
        finally
        {
            await _localizationService.DeleteLocaleResourcesAsync(PREFIX);
        }
    }

    [Test]
    public async Task GetLocalizedShouldReturnDefaultValueIfLocalizedValueIsMissing()
    {
        var language = await GetDefaultLanguageAsync();
        var category = CreateCategory();

        (await _localizationService.GetLocalizedAsync(category, x => x.Name, language.Id, ensureTwoPublishedLanguages: false)).Should().Be("Default name");
        (await _localizationService.GetLocalizedAsync(category, x => x.Name, language.Id, false, false)).Should().BeNull();
    }

    [Test]
    public async Task GetLocalizedShouldReturnDefaultValueIfLocalizedValueIsEmpty()
    {
        var language = await GetDefaultLanguageAsync();
        var category = CreateCategory();
        var localizedProperty = await InsertLocalizedNameAsync(category, language.Id, string.Empty);

        try
        {
            (await _localizationService.GetLocalizedAsync(category, x => x.Name, language.Id, ensureTwoPublishedLanguages: false)).Should().Be("Default name");
            (await _localizationService.GetLocalizedAsync(category, x => x.Name, language.Id, false, false)).Should().BeNull();
        }
        finally
        {
            await GetService<IRepository<LocalizedProperty>>().DeleteAsync(localizedProperty);
        }
    }

    [Test]
    public async Task GetLocalizedShouldReturnDefaultValueForLanguageZero()
    {
        var language = await GetDefaultLanguageAsync();
        var category = CreateCategory();
        var localizedProperty = await InsertLocalizedNameAsync(category, language.Id, "Localized name");

        try
        {
            (await _localizationService.GetLocalizedAsync(category, x => x.Name, language.Id, ensureTwoPublishedLanguages: false)).Should().Be("Localized name");
            (await _localizationService.GetLocalizedAsync(category, x => x.Name, 0, ensureTwoPublishedLanguages: false)).Should().Be("Default name");
            (await _localizationService.GetLocalizedAsync(category, x => x.Name, 0, false, false)).Should().BeNull();
        }
        finally
        {
            await GetService<IRepository<LocalizedProperty>>().DeleteAsync(localizedProperty);
        }
    }

    [Test]
    public async Task GetLocalizedShouldIgnoreLocalizedValueIfOnlyOnePublishedLanguage()
    {
        var language = await GetDefaultLanguageAsync();
        var category = CreateCategory();
        var localizedProperty = await InsertLocalizedNameAsync(category, language.Id, "Localized name");

        try
        {
            (await GetService<ILanguageService>().GetAllLanguagesAsync()).Should().ContainSingle();
            (await _localizationService.GetLocalizedAsync(category, x => x.Name, language.Id)).Should().Be("Default name");
        }
        finally
        {
            await GetService<IRepository<LocalizedProperty>>().DeleteAsync(localizedProperty);
        }
    }

    [Test]
    public async Task GetLocalizedShouldThrowForInvalidArguments()
    {
        var category = CreateCategory();
        var nullEntity = () => _localizationService.GetLocalizedAsync<Category, string>(null, x => x.Name, 0);
        var methodSelector = () => _localizationService.GetLocalizedAsync(category, x => x.Name.Trim(), 0);

        await nullEntity.Should().ThrowExactlyAsync<ArgumentNullException>();
        await methodSelector.Should().ThrowExactlyAsync<ArgumentException>();
    }
}