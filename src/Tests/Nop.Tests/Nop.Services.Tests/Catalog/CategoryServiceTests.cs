using FluentAssertions;
using Nop.Core.Caching;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Security;
using Nop.Core.Domain.Stores;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using NUnit.Framework;

namespace Nop.Tests.Nop.Services.Tests.Catalog;

[TestFixture]
public class CategoryServiceTests : ServiceTest
{
    private ISettingService _settingService;
    private IStaticCacheManager _staticCacheManager;

    [OneTimeSetUp]
    public void SetUp()
    {
        _settingService = GetService<ISettingService>();
        _staticCacheManager = GetService<IStaticCacheManager>();
    }

    private static Category CreateCategory(int id, string name, int parentCategoryId = 0)
    {
        return new Category
        {
            Id = id,
            Name = name,
            ParentCategoryId = parentCategoryId,
            Published = true
        };
    }

    private async Task ClearCategoryCacheAsync()
    {
        await _staticCacheManager.RemoveByPrefixAsync(NopCatalogDefaults.CategoryBreadcrumbPrefix);
        await _staticCacheManager.RemoveByPrefixAsync(NopEntityCacheDefaults<AclRecord>.Prefix);
        await _staticCacheManager.RemoveByPrefixAsync(NopEntityCacheDefaults<StoreMapping>.Prefix);
    }

    private async Task<T> WithClearedCategoryCacheAsync<T>(Func<ICategoryService, Task<T>> action)
    {
        await ClearCategoryCacheAsync();

        try
        {
            return await action(GetService<ICategoryService>());
        }
        finally
        {
            await ClearCategoryCacheAsync();
        }
    }

    private async Task<IList<string>> GetBreadCrumbNamesAsync(Category category, IList<Category> allCategories, bool showHidden = false)
    {
        var breadcrumb = await WithClearedCategoryCacheAsync(categoryService =>
            categoryService.GetCategoryBreadCrumbAsync(category, allCategories, showHidden));

        return breadcrumb.Select(c => c.Name).ToList();
    }

    private async Task<T> WithAclAndStoreLimitationsEnforcedAsync<T>(Func<Task<T>> action)
    {
        var catalogSettings = GetService<CatalogSettings>();
        var ignoreAcl = catalogSettings.IgnoreAcl;
        var ignoreStoreLimitations = catalogSettings.IgnoreStoreLimitations;

        try
        {
            catalogSettings.IgnoreAcl = false;
            catalogSettings.IgnoreStoreLimitations = false;
            await _settingService.SaveSettingAsync(catalogSettings, settings => settings.IgnoreAcl);
            await _settingService.SaveSettingAsync(catalogSettings, settings => settings.IgnoreStoreLimitations);

            return await action();
        }
        finally
        {
            catalogSettings.IgnoreAcl = ignoreAcl;
            catalogSettings.IgnoreStoreLimitations = ignoreStoreLimitations;
            await _settingService.SaveSettingAsync(catalogSettings, settings => settings.IgnoreAcl);
            await _settingService.SaveSettingAsync(catalogSettings, settings => settings.IgnoreStoreLimitations);
        }
    }

    [Test]
    public async Task GetCategoryBreadCrumbShouldThrowForNullCategory()
    {
        var categoryService = GetService<ICategoryService>();

        await categoryService.Awaiting(service => service.GetCategoryBreadCrumbAsync(null, new List<Category>()))
            .Should().ThrowAsync<ArgumentNullException>();
        await categoryService.Awaiting(service => service.GetFormattedBreadCrumbAsync(null, new List<Category>()))
            .Should().ThrowAsync<ArgumentNullException>();
    }

    [Test]
    public async Task GetCategoryBreadCrumbShouldReturnRootOnlyForRootCategory()
    {
        var root = CreateCategory(1_000_001, "Root");

        var names = await GetBreadCrumbNamesAsync(root, new List<Category> { root });

        names.Should().Equal("Root");
    }

    [Test]
    public async Task GetCategoryBreadCrumbShouldOrderFromRootToLeaf()
    {
        var root = CreateCategory(1_000_011, "Root");
        var middle = CreateCategory(1_000_012, "Middle", root.Id);
        var leaf = CreateCategory(1_000_013, "Leaf", middle.Id);

        var names = await GetBreadCrumbNamesAsync(leaf, new List<Category> { leaf, root, middle });

        names.Should().Equal("Root", "Middle", "Leaf");
    }

    [Test]
    public async Task GetCategoryBreadCrumbShouldKeepRootToLeafOrderForDeepHierarchy()
    {
        var categories = Enumerable.Range(1_000_101, 50)
            .Select(id => CreateCategory(id, $"Level {id - 1_000_100}", id == 1_000_101 ? 0 : id - 1))
            .ToList();

        var names = await GetBreadCrumbNamesAsync(categories[^1], categories);

        names.Should().Equal(categories.Select(category => category.Name));
    }

    [Test]
    public async Task GetCategoryBreadCrumbShouldStopAtUnpublishedParentUnlessShowHidden()
    {
        var root = CreateCategory(1_000_201, "Root");
        var parent = CreateCategory(1_000_202, "Unpublished", root.Id);
        parent.Published = false;
        var leaf = CreateCategory(1_000_203, "Leaf", parent.Id);
        var allCategories = new List<Category> { root, parent, leaf };

        (await GetBreadCrumbNamesAsync(leaf, allCategories)).Should().Equal("Leaf");
        (await GetBreadCrumbNamesAsync(leaf, allCategories, true)).Should().Equal("Root", "Unpublished", "Leaf");
    }

    [Test]
    public async Task GetCategoryBreadCrumbShouldBeEmptyForUnpublishedCategoryUnlessShowHidden()
    {
        var root = CreateCategory(1_000_211, "Root");
        var leaf = CreateCategory(1_000_212, "Unpublished", root.Id);
        leaf.Published = false;
        var allCategories = new List<Category> { root, leaf };

        (await GetBreadCrumbNamesAsync(leaf, allCategories)).Should().BeEmpty();
        (await GetBreadCrumbNamesAsync(leaf, allCategories, true)).Should().Equal("Root", "Unpublished");
    }

    [TestCase(true, false)]
    [TestCase(false, true)]
    public async Task GetCategoryBreadCrumbShouldStopAtRestrictedParentUnlessShowHidden(bool subjectToAcl, bool limitedToStores)
    {
        var root = CreateCategory(1_000_301, "Root");
        var parent = CreateCategory(1_000_302, "Restricted", root.Id);
        parent.SubjectToAcl = subjectToAcl;
        parent.LimitedToStores = limitedToStores;
        var leaf = CreateCategory(1_000_303, "Leaf", parent.Id);
        var allCategories = new List<Category> { root, parent, leaf };

        var (visible, all) = await WithAclAndStoreLimitationsEnforcedAsync(async () =>
            (await GetBreadCrumbNamesAsync(leaf, allCategories), await GetBreadCrumbNamesAsync(leaf, allCategories, true)));

        visible.Should().Equal("Leaf");
        all.Should().Equal("Root", "Restricted", "Leaf");
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task GetCategoryBreadCrumbShouldStopAtDeletedParent(bool showHidden)
    {
        var root = CreateCategory(1_000_401, "Root");
        var parent = CreateCategory(1_000_402, "Deleted", root.Id);
        parent.Deleted = true;
        var leaf = CreateCategory(1_000_403, "Leaf", parent.Id);

        var names = await GetBreadCrumbNamesAsync(leaf, new List<Category> { root, parent, leaf }, showHidden);

        names.Should().Equal("Leaf");
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task GetCategoryBreadCrumbShouldBeEmptyForDeletedCategory(bool showHidden)
    {
        var root = CreateCategory(1_000_411, "Root");
        var leaf = CreateCategory(1_000_412, "Deleted", root.Id);
        leaf.Deleted = true;

        var names = await GetBreadCrumbNamesAsync(leaf, new List<Category> { root, leaf }, showHidden);

        names.Should().BeEmpty();
    }

    [Test]
    public async Task GetCategoryBreadCrumbShouldStopAtMissingParent()
    {
        var leaf = CreateCategory(1_000_501, "Leaf", 1_000_599);

        var names = await GetBreadCrumbNamesAsync(leaf, new List<Category> { leaf });

        names.Should().Equal("Leaf");
    }

    [Test]
    public async Task GetCategoryBreadCrumbShouldStopAtCircularReference()
    {
        var first = CreateCategory(1_000_601, "A", 1_000_602);
        var second = CreateCategory(1_000_602, "B", first.Id);

        var names = await GetBreadCrumbNamesAsync(first, new List<Category> { first, second });

        names.Should().Equal("B", "A");
    }

    [Test]
    public async Task GetCategoryBreadCrumbShouldStopAtSelfReference()
    {
        var category = CreateCategory(1_000_611, "Self", 1_000_611);

        var names = await GetBreadCrumbNamesAsync(category, new List<Category> { category });

        names.Should().Equal("Self");
    }

    [Test]
    public async Task GetCategoryBreadCrumbShouldUseFirstCategoryForDuplicateIdentifiers()
    {
        var first = CreateCategory(1_000_701, "First");
        var duplicate = CreateCategory(1_000_701, "Duplicate");
        var leaf = CreateCategory(1_000_702, "Leaf", first.Id);

        var names = await GetBreadCrumbNamesAsync(leaf, new List<Category> { first, duplicate, leaf });

        names.Should().Equal("First", "Leaf");
    }

    [Test]
    public async Task GetCategoryBreadCrumbShouldLoadCategoriesWhenListIsNotProvided()
    {
        var notebooks = (await GetService<ICategoryService>().GetAllCategoriesAsync("Notebooks")).First();

        var names = await GetBreadCrumbNamesAsync(notebooks, null);

        names.Should().Equal("Computers", "Notebooks");
    }

    [Test]
    public async Task GetFormattedBreadCrumbShouldUseCustomSeparator()
    {
        var root = CreateCategory(1_000_801, "Root");
        var middle = CreateCategory(1_000_802, "Middle", root.Id);
        var leaf = CreateCategory(1_000_803, "Leaf", middle.Id);
        var allCategories = new List<Category> { root, middle, leaf };

        var breadcrumb = await WithClearedCategoryCacheAsync(categoryService =>
            categoryService.GetFormattedBreadCrumbAsync(leaf, allCategories, "/"));

        breadcrumb.Should().Be("Root / Middle / Leaf");
    }

    [Test]
    public async Task GetFormattedBreadCrumbShouldReturnNameForSingleCategory()
    {
        var root = CreateCategory(1_000_811, "Root");
        var allCategories = new List<Category> { root };

        var breadcrumb = await WithClearedCategoryCacheAsync(categoryService =>
            categoryService.GetFormattedBreadCrumbAsync(root, allCategories, "/"));

        breadcrumb.Should().Be("Root");
    }

    [Test]
    public async Task GetFormattedBreadCrumbShouldIncludeHiddenAncestors()
    {
        var root = CreateCategory(1_000_821, "Root");
        root.SubjectToAcl = true;
        var middle = CreateCategory(1_000_822, "Middle", root.Id);
        middle.Published = false;
        middle.LimitedToStores = true;
        var leaf = CreateCategory(1_000_823, "Leaf", middle.Id);
        var allCategories = new List<Category> { root, middle, leaf };

        var breadcrumb = await WithAclAndStoreLimitationsEnforcedAsync(() =>
            WithClearedCategoryCacheAsync(categoryService => categoryService.GetFormattedBreadCrumbAsync(leaf, allCategories)));

        breadcrumb.Should().Be("Root >> Middle >> Leaf");
    }

    [Test]
    public async Task GetFormattedBreadCrumbShouldKeepUnicodeNames()
    {
        var root = CreateCategory(1_000_831, "Électronique");
        var middle = CreateCategory(1_000_832, "家電", root.Id);
        var leaf = CreateCategory(1_000_833, "Ноутбуки", middle.Id);
        var allCategories = new List<Category> { root, middle, leaf };

        var breadcrumb = await WithClearedCategoryCacheAsync(categoryService =>
            categoryService.GetFormattedBreadCrumbAsync(leaf, allCategories, "›"));

        breadcrumb.Should().Be("Électronique › 家電 › Ноутбуки");
    }

    [Test]
    public async Task GetFormattedBreadCrumbShouldBeEmptyForDeletedCategory()
    {
        var root = CreateCategory(1_000_841, "Root");
        var leaf = CreateCategory(1_000_842, "Deleted", root.Id);
        leaf.Deleted = true;
        var allCategories = new List<Category> { root, leaf };

        var breadcrumb = await WithClearedCategoryCacheAsync(categoryService =>
            categoryService.GetFormattedBreadCrumbAsync(leaf, allCategories));

        breadcrumb.Should().BeEmpty();
    }
}