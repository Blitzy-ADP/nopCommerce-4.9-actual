using System.Linq.Expressions;
using FluentAssertions;
using Nop.Core.Caching;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Gdpr;
using Nop.Core.Domain.Tax;
using Nop.Data;
using NUnit.Framework;

namespace Nop.Tests.Nop.Data.Tests;

[TestFixture]
public class EntityRepositoryTests : BaseNopTest
{
    private IStaticCacheManager _cacheManager;
    private CacheKey _cacheKey;

    [OneTimeSetUp]
    public void SetUp()
    {
        _cacheManager = GetService<IStaticCacheManager>();
        _cacheKey = new CacheKey("EntityRepositoryTestsCacheKey");
    }

    [TearDown]
    public async Task TearDown()
    {
        try
        {
            var productRepository = GetService<IRepository<Product>>();
            var product = await productRepository.GetByIdAsync(2);
            product.Deleted = false;
            await productRepository.UpdateAsync(product);
            await _cacheManager.ClearAsync();
        }
        catch
        {
            //ignore 
        }

        SetDataProviderType(DataProviderType.Unknown);
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task CanGetById(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();

        var product = await productRepository.GetByIdAsync(1);
        product.Should().NotBeNull();

        product = await productRepository.GetByIdAsync(2);
        product.Deleted = true;
        await productRepository.UpdateAsync(product);

        product = await productRepository.GetByIdAsync(2);
        product.Should().NotBeNull();
        product = await productRepository.GetByIdAsync(2, includeDeleted: false);
        product.Should().BeNull();

        product = await _cacheManager.GetAsync(_cacheKey, default(Product));
        product.Should().BeNull();

        await productRepository.GetByIdAsync(1, _ => _cacheKey);
        product = await _cacheManager.GetAsync(_cacheKey, default(Product));
        product.Should().NotBeNull();
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task CanGetByIds(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();

        var product = await productRepository.GetByIdAsync(2);
        product.Deleted = true;
        await productRepository.UpdateAsync(product);

        var ids = new List<int> { 1, 2, 3 };

        var products = await productRepository.GetByIdsAsync(ids);
        products.Count.Should().Be(3);

        products = await productRepository.GetByIdsAsync(ids, includeDeleted: false);
        products.Count.Should().Be(2);

        products = await _cacheManager.GetAsync(_cacheKey, default(IList<Product>));
        products.Should().BeNull();

        await productRepository.GetByIdsAsync(ids, _ => _cacheKey);
        products = await _cacheManager.GetAsync(_cacheKey, default(IList<Product>));
        products.Count.Should().Be(3);
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task CanGetAll(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();

        var product = await productRepository.GetByIdAsync(2);
        product.Deleted = true;
        await productRepository.UpdateAsync(product);

        var asyncRez = await productRepository.GetAllAsync(query => query, null);
        asyncRez.Count.Should().BeGreaterThan(0);

        var taskRez = await productRepository.GetAllAsync(Task.FromResult);
        taskRez.Count.Should().BeGreaterThan(0);

        var rez = productRepository.GetAll(query => query, manager => _cacheKey);
        rez.Count.Should().BeGreaterThan(0);

        rez = productRepository.GetAll(query => query);
        rez.Count.Should().BeGreaterThan(0);

        asyncRez.Count.Should().Be(rez.Count);
        rez.Count.Should().Be(taskRez.Count);

        rez = await productRepository.GetAllAsync(Task.FromResult, manager => Task.FromResult(_cacheKey));
        rez.Count.Should().BeGreaterThan(0);
        var fullCount = rez.Count;

        await _cacheManager.RemoveAsync(_cacheKey);

        rez = await productRepository.GetAllAsync(Task.FromResult, manager => Task.FromResult(default(CacheKey)), false);
        rez.Count.Should().BeGreaterThan(0);
        rez.Count.Should().BeLessThan(fullCount);
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task CanGetAllPaged(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();

        var product = await productRepository.GetByIdAsync(2);
        product.Deleted = true;
        await productRepository.UpdateAsync(product);

        var rez = await productRepository.GetAllPagedAsync(query => query);
        rez.Count.Should().BeGreaterThan(0);
        var fullCount = rez.Count;

        rez = await productRepository.GetAllPagedAsync(query => query, includeDeleted: false);
        rez.Count.Should().BeGreaterThan(0);
        rez.Count.Should().BeLessThan(fullCount);
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task CanInsert(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var taxCategoryRepository = GetService<IRepository<TaxCategory>>();
        var taxCategory = new TaxCategory { DisplayOrder = 10, Name = "test tax category" };
        taxCategory.Id.Should().Be(0);

        await taxCategoryRepository.InsertAsync(taxCategory);
        await taxCategoryRepository.DeleteAsync(taxCategory);

        taxCategory.Id.Should().BeGreaterThan(0);

        Assert.Throws<AggregateException>(() => taxCategoryRepository.InsertAsync(default(TaxCategory)).Wait());
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task CanUpdate(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var taxCategoryRepository = GetService<IRepository<TaxCategory>>();
        var taxCategory = new TaxCategory { DisplayOrder = 10, Name = "test tax category" };
        taxCategory.Id.Should().Be(0);

        await taxCategoryRepository.InsertAsync(taxCategory);
        await taxCategoryRepository.UpdateAsync(new TaxCategory
        {
            Id = taxCategory.Id,
            Name = "Updated test tax category"
        });
        var updatedTaxCategory = await taxCategoryRepository.GetByIdAsync(taxCategory.Id);
        await taxCategoryRepository.DeleteAsync(taxCategory);

        taxCategory.Id.Should().BeGreaterThan(0);
        updatedTaxCategory.Name.Should().NotBeEquivalentTo(taxCategory.Name);
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task CanDelete(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var taxCategoryRepository = GetService<IRepository<TaxCategory>>();
        var taxCategory = new TaxCategory { DisplayOrder = 10, Name = "test tax category" };
        await taxCategoryRepository.InsertAsync(taxCategory);
        await taxCategoryRepository.DeleteAsync(taxCategory);
        taxCategory.Id.Should().BeGreaterThan(0);
        taxCategory = await taxCategoryRepository.GetByIdAsync(taxCategory.Id);
        taxCategory.Should().BeNull();

        Assert.Throws<AggregateException>(() => taxCategoryRepository.DeleteAsync(default(TaxCategory)).Wait());
        Assert.Throws<AggregateException>(() => taxCategoryRepository.DeleteAsync(default(IList<TaxCategory>)).Wait());
        Assert.Throws<AggregateException>(() => taxCategoryRepository.DeleteAsync((Expression<Func<TaxCategory, bool>>)null).Wait());
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task CanLoadOriginalCopy(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();
        var product = await productRepository.GetByIdAsync(1, _ => default);
        product.Name = "test name";
        var productNew = await productRepository.GetByIdAsync(1, _ => default);
        var productOld = await productRepository.LoadOriginalCopyAsync(product);

        productOld.Name.Should().NotBeEquivalentTo(productNew.Name);
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task CanTruncate(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var gdprConsentRepository = GetService<IRepository<GdprConsent>>();

        await gdprConsentRepository.InsertAsync(new List<GdprConsent>
        {
            new() {Message = "Test message 1"},
            new() {Message = "Test message 2"},
            new() {Message = "Test message 3"},
            new() {Message = "Test message 4"},
            new() {Message = "Test message 5"}
        });

        var rezWithContent = await gdprConsentRepository.GetAllAsync(query => query);
        await gdprConsentRepository.TruncateAsync();
        var rezWithoutContent = await gdprConsentRepository.GetAllAsync(query => query);

        var gdprConsent1 = new GdprConsent { Message = "Test message 1" };
        var gdprConsent2 = new GdprConsent { Message = "Test message 2" };

        await gdprConsentRepository.InsertAsync(gdprConsent1);
        await gdprConsentRepository.TruncateAsync(true);
        await gdprConsentRepository.InsertAsync(gdprConsent2);
        await gdprConsentRepository.TruncateAsync(true);

        rezWithContent.Count.Should().Be(5);
        rezWithoutContent.Count.Should().Be(0);
        gdprConsent1.Id.Should().NotBe(1);
        gdprConsent2.Id.Should().Be(1);
    }

    [Test]
    public async Task CanOrderByDescendingAwait()
    {
        var source = new List<int> { 2, 3, 1 };
        var result = new List<int>();

        await foreach (var item in source.OrderByDescendingAwait(x => ValueTask.FromResult(x)))
            result.Add(item);

        result.Should().Equal(3, 2, 1);
    }

    [Test]
    [TestCase(DataProviderType.Unknown, null)]
    [TestCase(DataProviderType.Unknown, 0)]
    [TestCase(DataProviderType.Unknown, -1)]
    [TestCase(DataProviderType.Unknown, int.MaxValue)]
    [TestCase(DataProviderType.SqlServer, int.MaxValue)]
    [TestCase(DataProviderType.MySql, int.MaxValue)]
    [TestCase(DataProviderType.PostgreSQL, int.MaxValue)]
    public async Task GetByIdAsyncReturnsNullForMissingId(DataProviderType type, int? id)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();
        await _cacheManager.RemoveAsync(_cacheKey);

        var product = await productRepository.GetByIdAsync(id);
        product.Should().BeNull();

        product = await productRepository.GetByIdAsync(id, includeDeleted: false);
        product.Should().BeNull();

        product = await productRepository.GetByIdAsync(id, _ => _cacheKey);
        product.Should().BeNull();

        product = await _cacheManager.GetAsync(_cacheKey, default(Product));
        product.Should().BeNull();
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task GetByIdAsyncExcludesSoftDeletedEntityOnlyWhenIncludeDeletedIsFalse(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();
        await _cacheManager.ClearAsync();

        try
        {
            await SetProductDeletedAsync(productRepository, 2, true);

            var product = await productRepository.GetByIdAsync(2, includeDeleted: false);
            product.Should().BeNull();

            product = await productRepository.GetByIdAsync(2, includeDeleted: true);
            product.Id.Should().Be(2);
            product.Deleted.Should().BeTrue();

            product = await productRepository.GetByIdAsync(2, _ => _cacheKey, includeDeleted: false);
            product.Should().BeNull();
            product = await _cacheManager.GetAsync(_cacheKey, default(Product));
            product.Should().BeNull();

            product = await productRepository.GetByIdAsync(2, _ => _cacheKey, includeDeleted: true);
            product.Id.Should().Be(2);
            product = await _cacheManager.GetAsync(_cacheKey, default(Product));
            product.Id.Should().Be(2);
            product.Deleted.Should().BeTrue();
        }
        finally
        {
            await SetProductDeletedAsync(productRepository, 2, false);
            await _cacheManager.ClearAsync();
        }
    }

    [Test]
    public async Task GetByIdsAsyncReturnsEmptyListForNullOrEmptyIds()
    {
        var productRepository = GetService<IRepository<Product>>();

        var products = await productRepository.GetByIdsAsync(null);
        products.Should().NotBeNull().And.BeEmpty();

        products = await productRepository.GetByIdsAsync(new List<int>());
        products.Should().NotBeNull().And.BeEmpty();

        products = await productRepository.GetByIdsAsync(new List<int>(), _ => null);
        products.Should().NotBeNull().And.BeEmpty();
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task GetByIdsAsyncKeepsDuplicateIdsInRequestedOrder(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();
        await _cacheManager.ClearAsync();

        try
        {
            var ids = new List<int> { 3, 1, 3 };

            var products = await productRepository.GetByIdsAsync(ids);
            products.Select(product => product.Id).Should().Equal(3, 1, 3);

            products = await productRepository.GetByIdsAsync(ids, _ => null);
            products.Select(product => product.Id).Should().Equal(3, 1, 3);

            products = await productRepository.GetByIdsAsync(new List<int> { 2, 3, 2, 1 }, _ => null);
            products.Select(product => product.Id).Should().Equal(2, 3, 2, 1);
        }
        finally
        {
            await _cacheManager.ClearAsync();
        }
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task GetByIdsAsyncOmitsUnknownIds(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();
        await _cacheManager.ClearAsync();

        try
        {
            var ids = new List<int> { int.MaxValue, 1, -1, 0, 2 };

            var products = await productRepository.GetByIdsAsync(ids);
            products.Select(product => product.Id).Should().Equal(1, 2);

            products = await productRepository.GetByIdsAsync(ids, _ => null);
            products.Select(product => product.Id).Should().Equal(1, 2);

            products = await productRepository.GetByIdsAsync(new List<int> { int.MaxValue, -1 });
            products.Should().BeEmpty();
        }
        finally
        {
            await _cacheManager.ClearAsync();
        }
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task GetByIdsAsyncReturnsEntitiesInRequestedOrder(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();
        await _cacheManager.ClearAsync();

        try
        {
            var ids = new List<int> { 5, 3, 1, 4, 2 };

            var products = await productRepository.GetByIdsAsync(ids);
            products.Select(product => product.Id).Should().Equal(5, 3, 1, 4, 2);

            products = await productRepository.GetByIdsAsync(ids, _ => null);
            products.Select(product => product.Id).Should().Equal(5, 3, 1, 4, 2);

            products = await productRepository.GetByIdsAsync(ids, _ => null);
            products.Select(product => product.Id).Should().Equal(5, 3, 1, 4, 2);

            products = await productRepository.GetByIdsAsync(ids, _ => _cacheKey);
            products.Select(product => product.Id).Should().Equal(5, 3, 1, 4, 2);
            products = await _cacheManager.GetAsync(_cacheKey, default(IList<Product>));
            products.Select(product => product.Id).Should().Equal(5, 3, 1, 4, 2);
        }
        finally
        {
            await _cacheManager.ClearAsync();
        }
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task GetByIdsAsyncHandlesIdListLongerThanLegacySqliteParameterLimit(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();
        await _cacheManager.ClearAsync();

        try
        {
            var ids = Enumerable.Range(0, 1000).Select(index => 1000 - index).ToList();
            var expectedIds = productRepository.Table
                .Where(product => product.Id <= 1000)
                .OrderByDescending(product => product.Id)
                .Select(product => product.Id)
                .ToList();
            expectedIds.Should().NotBeEmpty();

            var products = await productRepository.GetByIdsAsync(ids);
            products.Select(product => product.Id).Should().Equal(expectedIds);

            products = await productRepository.GetByIdsAsync(ids, _ => null);
            products.Select(product => product.Id).Should().Equal(expectedIds);
        }
        finally
        {
            await _cacheManager.ClearAsync();
        }
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task GetByIdsAsyncExcludesSoftDeletedEntityOnlyWhenIncludeDeletedIsFalse(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();
        await _cacheManager.ClearAsync();

        try
        {
            await SetProductDeletedAsync(productRepository, 2, true);
            var ids = new List<int> { 3, 2, 1 };

            var products = await productRepository.GetByIdsAsync(ids, includeDeleted: false);
            products.Select(product => product.Id).Should().Equal(3, 1);

            products = await productRepository.GetByIdsAsync(ids, includeDeleted: true);
            products.Select(product => product.Id).Should().Equal(3, 2, 1);
            products.Select(product => product.Deleted).Should().Equal(false, true, false);

            products = await productRepository.GetByIdsAsync(ids, _ => null, includeDeleted: false);
            products.Select(product => product.Id).Should().Equal(3, 1);

            products = await productRepository.GetByIdsAsync(ids, _ => null, includeDeleted: true);
            products.Select(product => product.Id).Should().Equal(3, 2, 1);
        }
        finally
        {
            await SetProductDeletedAsync(productRepository, 2, false);
            await _cacheManager.ClearAsync();
        }
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task GetAllPagedAsyncReturnsEmptyPageBeyondLastPage(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();
        var totalCount = productRepository.Table.Count();

        var page = await productRepository.GetAllPagedAsync(query => query.OrderBy(product => product.Id), pageIndex: totalCount, pageSize: 1);
        page.Should().BeEmpty();
        page.PageIndex.Should().Be(totalCount);
        page.TotalCount.Should().Be(totalCount);
        page.TotalPages.Should().Be(totalCount);
        page.HasPreviousPage.Should().BeTrue();
        page.HasNextPage.Should().BeFalse();

        page = await productRepository.GetAllPagedAsync(query => query.OrderBy(product => product.Id), pageIndex: 1);
        page.Should().BeEmpty();
        page.TotalCount.Should().Be(totalCount);
        page.TotalPages.Should().Be(1);
        page.HasPreviousPage.Should().BeTrue();
        page.HasNextPage.Should().BeFalse();
    }

    [Test]
    [TestCase(DataProviderType.Unknown, 1)]
    [TestCase(DataProviderType.Unknown, 0)]
    [TestCase(DataProviderType.Unknown, -1)]
    [TestCase(DataProviderType.SqlServer, 1)]
    [TestCase(DataProviderType.MySql, 1)]
    [TestCase(DataProviderType.PostgreSQL, 1)]
    public async Task GetAllPagedAsyncReturnsOneEntityPerPageForPageSizeUpToOne(DataProviderType type, int pageSize)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();
        var productIds = productRepository.Table.OrderBy(product => product.Id).Select(product => product.Id).ToList();

        var firstPage = await productRepository.GetAllPagedAsync(query => query.OrderBy(product => product.Id), pageIndex: 0, pageSize: pageSize);
        firstPage.Select(product => product.Id).Should().Equal(productIds.First());
        firstPage.PageSize.Should().Be(1);
        firstPage.TotalCount.Should().Be(productIds.Count);
        firstPage.TotalPages.Should().Be(productIds.Count);
        firstPage.HasPreviousPage.Should().BeFalse();
        firstPage.HasNextPage.Should().BeTrue();

        var lastPage = await productRepository.GetAllPagedAsync(query => query.OrderBy(product => product.Id), pageIndex: productIds.Count - 1, pageSize: pageSize);
        lastPage.Select(product => product.Id).Should().Equal(productIds.Last());
        lastPage.PageSize.Should().Be(1);
        lastPage.HasPreviousPage.Should().BeTrue();
        lastPage.HasNextPage.Should().BeFalse();
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task GetAllPagedAsyncWithOnlyTotalCountReturnsNoEntities(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();
        var totalCount = productRepository.Table.Count();

        var page = await productRepository.GetAllPagedAsync(query => query, getOnlyTotalCount: true);
        page.Should().BeEmpty();
        page.TotalCount.Should().Be(totalCount);
        page.TotalPages.Should().Be(1);
        page.PageSize.Should().Be(int.MaxValue);

        page = await productRepository.GetAllPagedAsync(query => query, pageSize: 1, getOnlyTotalCount: true);
        page.Should().BeEmpty();
        page.TotalCount.Should().Be(totalCount);
        page.TotalPages.Should().Be(totalCount);
        page.HasNextPage.Should().BeTrue();
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task GetAllPagedAsyncReturnsEmptyPageForEmptyResult(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();

        var page = await productRepository.GetAllPagedAsync(query => query.Where(product => product.Id <= 0), pageSize: 10);
        page.Should().BeEmpty();
        page.TotalCount.Should().Be(0);
        page.TotalPages.Should().Be(0);
        page.HasPreviousPage.Should().BeFalse();
        page.HasNextPage.Should().BeFalse();
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task GetAllPagedAsyncExcludesSoftDeletedEntitiesOnlyWhenIncludeDeletedIsFalse(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();
        var totalCount = productRepository.Table.Count();
        var notDeletedCount = productRepository.Table.Count(product => !product.Deleted);

        try
        {
            await SetProductDeletedAsync(productRepository, 2, true);

            var page = await productRepository.GetAllPagedAsync(query => query.OrderBy(product => product.Id), includeDeleted: false);
            page.TotalCount.Should().Be(notDeletedCount - 1);
            page.Select(product => product.Id).Should().NotContain(2);

            page = await productRepository.GetAllPagedAsync(query => query.OrderBy(product => product.Id), includeDeleted: true);
            page.TotalCount.Should().Be(totalCount);
            page.Select(product => product.Id).Should().Contain(2);

            page = await productRepository.GetAllPagedAsync(query => query, getOnlyTotalCount: true, includeDeleted: false);
            page.TotalCount.Should().Be(notDeletedCount - 1);
        }
        finally
        {
            await SetProductDeletedAsync(productRepository, 2, false);
        }
    }

    [Test]
    public async Task InsertUpdateDeleteAsyncThrowArgumentNullExceptionForNullEntity()
    {
        var taxCategoryRepository = GetService<IRepository<TaxCategory>>();

        await taxCategoryRepository.Awaiting(repository => repository.InsertAsync(default(TaxCategory)))
            .Should().ThrowExactlyAsync<ArgumentNullException>().WithParameterName("entity");
        await taxCategoryRepository.Awaiting(repository => repository.UpdateAsync(default(TaxCategory)))
            .Should().ThrowExactlyAsync<ArgumentNullException>().WithParameterName("entity");
        await taxCategoryRepository.Awaiting(repository => repository.DeleteAsync(default(TaxCategory)))
            .Should().ThrowExactlyAsync<ArgumentNullException>().WithParameterName("entity");
    }

    [Test]
    public async Task InsertUpdateDeleteAsyncThrowArgumentNullExceptionForNullList()
    {
        var taxCategoryRepository = GetService<IRepository<TaxCategory>>();

        await taxCategoryRepository.Awaiting(repository => repository.InsertAsync(default(IList<TaxCategory>)))
            .Should().ThrowExactlyAsync<ArgumentNullException>().WithParameterName("entities");
        await taxCategoryRepository.Awaiting(repository => repository.UpdateAsync(default(IList<TaxCategory>)))
            .Should().ThrowExactlyAsync<ArgumentNullException>().WithParameterName("entities");
        await taxCategoryRepository.Awaiting(repository => repository.DeleteAsync(default(IList<TaxCategory>)))
            .Should().ThrowExactlyAsync<ArgumentNullException>().WithParameterName("entities");
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task InsertUpdateDeleteAsyncWithEmptyListAreNoOps(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var taxCategoryRepository = GetService<IRepository<TaxCategory>>();
        var productRepository = GetService<IRepository<Product>>();
        var taxCategoryCount = taxCategoryRepository.Table.Count();
        var productCount = productRepository.Table.Count();
        var deletedProductCount = productRepository.Table.Count(product => product.Deleted);

        await taxCategoryRepository.InsertAsync(new List<TaxCategory>());
        await taxCategoryRepository.UpdateAsync(new List<TaxCategory>());
        await taxCategoryRepository.DeleteAsync(new List<TaxCategory>());
        await productRepository.UpdateAsync(new List<Product>());
        await productRepository.DeleteAsync(new List<Product>());

        taxCategoryRepository.Table.Count().Should().Be(taxCategoryCount);
        productRepository.Table.Count().Should().Be(productCount);
        productRepository.Table.Count(product => product.Deleted).Should().Be(deletedProductCount);
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task DeleteAsyncByPredicateMatchingNothingReturnsZero(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var taxCategoryRepository = GetService<IRepository<TaxCategory>>();
        var productRepository = GetService<IRepository<Product>>();
        var taxCategoryCount = taxCategoryRepository.Table.Count();
        var productCount = productRepository.Table.Count();

        var deletedTaxCategories = await taxCategoryRepository.DeleteAsync(taxCategory => taxCategory.Id <= 0);
        deletedTaxCategories.Should().Be(0);

        var deletedProducts = await productRepository.DeleteAsync(product => product.Id <= 0);
        deletedProducts.Should().Be(0);

        taxCategoryRepository.Table.Count().Should().Be(taxCategoryCount);
        productRepository.Table.Count().Should().Be(productCount);
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task DeleteAsyncSoftDeletesSoftDeletableEntity(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();
        var productCount = productRepository.Table.Count();
        var product = await productRepository.GetByIdAsync(2);

        try
        {
            await productRepository.DeleteAsync(product);
            product.Deleted.Should().BeTrue();

            productRepository.Table.Count().Should().Be(productCount);

            var storedProduct = await productRepository.GetByIdAsync(2);
            storedProduct.Deleted.Should().BeTrue();

            storedProduct = await productRepository.GetByIdAsync(2, includeDeleted: false);
            storedProduct.Should().BeNull();
        }
        finally
        {
            await SetProductDeletedAsync(productRepository, 2, false);
        }
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task DeleteAsyncSoftDeletesSoftDeletableEntityList(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();
        var productCount = productRepository.Table.Count();
        var ids = new List<int> { 2, 3 };
        var products = await productRepository.GetByIdsAsync(ids);

        try
        {
            await productRepository.DeleteAsync(products);
            products.Select(product => product.Deleted).Should().Equal(true, true);

            productRepository.Table.Count().Should().Be(productCount);

            var storedProducts = await productRepository.GetByIdsAsync(ids);
            storedProducts.Select(product => product.Deleted).Should().Equal(true, true);

            storedProducts = await productRepository.GetByIdsAsync(ids, includeDeleted: false);
            storedProducts.Should().BeEmpty();
        }
        finally
        {
            await SetProductDeletedAsync(productRepository, 2, false);
            await SetProductDeletedAsync(productRepository, 3, false);
        }
    }

    private static async Task SetProductDeletedAsync(IRepository<Product> productRepository, int productId, bool deleted)
    {
        var product = await productRepository.GetByIdAsync(productId);
        product.Deleted = deleted;
        await productRepository.UpdateAsync(product);
    }
}