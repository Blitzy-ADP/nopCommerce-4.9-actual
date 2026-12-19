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
    public async Task GetByIdAsyncExcludesSoftDeletedEntityOnlyWhenIncludeDeletedIsFalse(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();
        var ownedProducts = new List<Product>();

        try
        {
            var deletedProduct = await InsertOwnedProductAsync(ownedProducts, true);

            var product = await productRepository.GetByIdAsync(deletedProduct.Id, includeDeleted: false);
            product.Should().BeNull();

            product = await productRepository.GetByIdAsync(deletedProduct.Id, includeDeleted: true);
            product.Id.Should().Be(deletedProduct.Id);
            product.Deleted.Should().BeTrue();

            product = await productRepository.GetByIdAsync(deletedProduct.Id, _ => _cacheKey, includeDeleted: false);
            product.Should().BeNull();
            product = await _cacheManager.GetAsync(_cacheKey, default(Product));
            product.Should().BeNull();

            product = await productRepository.GetByIdAsync(deletedProduct.Id, _ => _cacheKey, includeDeleted: true);
            product.Id.Should().Be(deletedProduct.Id);
            product = await _cacheManager.GetAsync(_cacheKey, default(Product));
            product.Id.Should().Be(deletedProduct.Id);
            product.Deleted.Should().BeTrue();
        }
        finally
        {
            await DeleteOwnedProductsAsync(ownedProducts);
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
    public async Task GetByIdsAsyncKeepsDuplicateIdsInRequestedOrder(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();
        var ownedProducts = new List<Product>();

        try
        {
            var firstProduct = await InsertOwnedProductAsync(ownedProducts, false);
            var secondProduct = await InsertOwnedProductAsync(ownedProducts, false);
            var thirdProduct = await InsertOwnedProductAsync(ownedProducts, false);
            var ids = new List<int> { thirdProduct.Id, firstProduct.Id, thirdProduct.Id };
            var mixedIds = new List<int> { secondProduct.Id, thirdProduct.Id, secondProduct.Id, firstProduct.Id };

            var products = await productRepository.GetByIdsAsync(ids);
            products.Select(product => product.Id).Should().Equal(thirdProduct.Id, firstProduct.Id, thirdProduct.Id);

            products = await productRepository.GetByIdsAsync(ids, _ => null);
            products.Select(product => product.Id).Should().Equal(thirdProduct.Id, firstProduct.Id, thirdProduct.Id);

            products = await productRepository.GetByIdsAsync(mixedIds, _ => null);
            products.Select(product => product.Id).Should().Equal(secondProduct.Id, thirdProduct.Id, secondProduct.Id, firstProduct.Id);
        }
        finally
        {
            await DeleteOwnedProductsAsync(ownedProducts);
        }
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    public async Task GetByIdsAsyncOmitsUnknownIds(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();
        var ownedProducts = new List<Product>();

        try
        {
            var firstProduct = await InsertOwnedProductAsync(ownedProducts, false);
            var secondProduct = await InsertOwnedProductAsync(ownedProducts, false);
            var ids = new List<int> { int.MaxValue, firstProduct.Id, -1, 0, secondProduct.Id };

            var products = await productRepository.GetByIdsAsync(ids);
            products.Select(product => product.Id).Should().Equal(firstProduct.Id, secondProduct.Id);

            products = await productRepository.GetByIdsAsync(ids, _ => null);
            products.Select(product => product.Id).Should().Equal(firstProduct.Id, secondProduct.Id);

            products = await productRepository.GetByIdsAsync(new List<int> { int.MaxValue, -1 });
            products.Should().BeEmpty();
        }
        finally
        {
            await DeleteOwnedProductsAsync(ownedProducts);
        }
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    public async Task GetByIdsAsyncReturnsEntitiesInRequestedOrder(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();
        var ownedProducts = new List<Product>();

        try
        {
            var firstProduct = await InsertOwnedProductAsync(ownedProducts, false);
            var secondProduct = await InsertOwnedProductAsync(ownedProducts, false);
            var thirdProduct = await InsertOwnedProductAsync(ownedProducts, false);
            var fourthProduct = await InsertOwnedProductAsync(ownedProducts, false);
            var fifthProduct = await InsertOwnedProductAsync(ownedProducts, false);
            var ids = new List<int> { fifthProduct.Id, thirdProduct.Id, firstProduct.Id, fourthProduct.Id, secondProduct.Id };

            var products = await productRepository.GetByIdsAsync(ids);
            products.Select(product => product.Id).Should().Equal(fifthProduct.Id, thirdProduct.Id, firstProduct.Id, fourthProduct.Id, secondProduct.Id);

            products = await productRepository.GetByIdsAsync(ids, _ => null);
            products.Select(product => product.Id).Should().Equal(fifthProduct.Id, thirdProduct.Id, firstProduct.Id, fourthProduct.Id, secondProduct.Id);

            products = await productRepository.GetByIdsAsync(ids, _ => null);
            products.Select(product => product.Id).Should().Equal(fifthProduct.Id, thirdProduct.Id, firstProduct.Id, fourthProduct.Id, secondProduct.Id);

            products = await productRepository.GetByIdsAsync(ids, _ => _cacheKey);
            products.Select(product => product.Id).Should().Equal(fifthProduct.Id, thirdProduct.Id, firstProduct.Id, fourthProduct.Id, secondProduct.Id);
            products = await _cacheManager.GetAsync(_cacheKey, default(IList<Product>));
            products.Select(product => product.Id).Should().Equal(fifthProduct.Id, thirdProduct.Id, firstProduct.Id, fourthProduct.Id, secondProduct.Id);
        }
        finally
        {
            await DeleteOwnedProductsAsync(ownedProducts);
        }
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    public async Task GetByIdsAsyncHandlesIdListLongerThanLegacySqliteParameterLimit(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();
        var ids = Enumerable.Range(0, 1000).Select(index => 1000 - index).ToList();
        var ownedProducts = new List<Product>();

        try
        {
            var expectedIds = productRepository.Table
                .Where(product => product.Id <= 1000)
                .OrderByDescending(product => product.Id)
                .Select(product => product.Id)
                .ToList();
            expectedIds.Should().NotBeEmpty();

            var products = await productRepository.GetByIdsAsync(ids);
            products.Select(product => product.Id).Should().Equal(expectedIds);

            var firstProduct = await InsertOwnedProductAsync(ownedProducts, false);
            var secondProduct = await InsertOwnedProductAsync(ownedProducts, false);
            var thirdProduct = await InsertOwnedProductAsync(ownedProducts, false);
            var ownedAndUnknownIds = Enumerable.Range(1, 1000).Select(index => -index).ToList();
            ownedAndUnknownIds.Insert(0, thirdProduct.Id);
            ownedAndUnknownIds.Insert(500, firstProduct.Id);
            ownedAndUnknownIds.Add(secondProduct.Id);

            products = await productRepository.GetByIdsAsync(ownedAndUnknownIds, _ => null);
            products.Select(product => product.Id).Should().Equal(thirdProduct.Id, firstProduct.Id, secondProduct.Id);
        }
        finally
        {
            await DeleteOwnedProductsAsync(ownedProducts);
        }
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    public async Task GetByIdsAsyncExcludesSoftDeletedEntityOnlyWhenIncludeDeletedIsFalse(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();
        var ownedProducts = new List<Product>();

        try
        {
            var firstProduct = await InsertOwnedProductAsync(ownedProducts, false);
            var secondProduct = await InsertOwnedProductAsync(ownedProducts, false);
            var deletedProduct = await InsertOwnedProductAsync(ownedProducts, true);
            var ids = new List<int> { secondProduct.Id, deletedProduct.Id, firstProduct.Id };

            var products = await productRepository.GetByIdsAsync(ids, includeDeleted: false);
            products.Select(product => product.Id).Should().Equal(secondProduct.Id, firstProduct.Id);

            products = await productRepository.GetByIdsAsync(ids, includeDeleted: true);
            products.Select(product => product.Id).Should().Equal(secondProduct.Id, deletedProduct.Id, firstProduct.Id);
            products.Select(product => product.Deleted).Should().Equal(false, true, false);

            products = await productRepository.GetByIdsAsync(ids, _ => null, includeDeleted: false);
            products.Select(product => product.Id).Should().Equal(secondProduct.Id, firstProduct.Id);

            products = await productRepository.GetByIdsAsync(ids, _ => null, includeDeleted: true);
            products.Select(product => product.Id).Should().Equal(secondProduct.Id, deletedProduct.Id, firstProduct.Id);
        }
        finally
        {
            await DeleteOwnedProductsAsync(ownedProducts);
        }
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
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
    public async Task GetAllPagedAsyncExcludesSoftDeletedEntitiesOnlyWhenIncludeDeletedIsFalse(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();
        var ownedProducts = new List<Product>();

        try
        {
            var deletedProduct = await InsertOwnedProductAsync(ownedProducts, true);
            var totalCount = productRepository.Table.Count();
            var notDeletedCount = productRepository.Table.Count(product => !product.Deleted);

            var page = await productRepository.GetAllPagedAsync(query => query.OrderBy(product => product.Id), includeDeleted: false);
            page.TotalCount.Should().Be(notDeletedCount);
            page.Select(product => product.Id).Should().NotContain(deletedProduct.Id);

            page = await productRepository.GetAllPagedAsync(query => query.OrderBy(product => product.Id), includeDeleted: true);
            page.TotalCount.Should().Be(totalCount);
            page.Select(product => product.Id).Should().Contain(deletedProduct.Id);

            page = await productRepository.GetAllPagedAsync(query => query, getOnlyTotalCount: true, includeDeleted: false);
            page.TotalCount.Should().Be(notDeletedCount);
        }
        finally
        {
            await DeleteOwnedProductsAsync(ownedProducts);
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
    public async Task DeleteAsyncSoftDeletesSoftDeletableEntity(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();
        var ownedProducts = new List<Product>();

        try
        {
            var product = await InsertOwnedProductAsync(ownedProducts, false);
            var productCount = productRepository.Table.Count();

            await productRepository.DeleteAsync(product);
            product.Deleted.Should().BeTrue();

            productRepository.Table.Count().Should().Be(productCount);

            var storedProduct = await productRepository.GetByIdAsync(product.Id);
            storedProduct.Deleted.Should().BeTrue();

            storedProduct = await productRepository.GetByIdAsync(product.Id, includeDeleted: false);
            storedProduct.Should().BeNull();
        }
        finally
        {
            await DeleteOwnedProductsAsync(ownedProducts);
        }
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    public async Task DeleteAsyncSoftDeletesSoftDeletableEntityList(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var productRepository = GetService<IRepository<Product>>();
        var ownedProducts = new List<Product>();

        try
        {
            await InsertOwnedProductAsync(ownedProducts, false);
            await InsertOwnedProductAsync(ownedProducts, false);
            var productCount = productRepository.Table.Count();
            var ids = ownedProducts.Select(product => product.Id).ToList();
            var products = await productRepository.GetByIdsAsync(ids);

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
            await DeleteOwnedProductsAsync(ownedProducts);
        }
    }

    private async Task<Product> InsertOwnedProductAsync(List<Product> ownedProducts, bool deleted)
    {
        var product = await GetService<INopDataProvider>().InsertEntityAsync(new Product
        {
            Name = $"{nameof(EntityRepositoryTests)} owned product {ownedProducts.Count + 1}",
            Deleted = deleted
        });
        ownedProducts.Add(product);
        await RemoveProductCacheEntriesAsync(new List<int> { product.Id });

        return product;
    }

    private async Task DeleteOwnedProductsAsync(List<Product> ownedProducts)
    {
        var ids = ownedProducts.Select(product => product.Id).ToList();

        try
        {
            await GetService<INopDataProvider>().BulkDeleteEntitiesAsync<Product>(product => ids.Contains(product.Id));
        }
        finally
        {
            await RemoveProductCacheEntriesAsync(ids);
        }
    }

    private async Task RemoveProductCacheEntriesAsync(IEnumerable<int> productIds)
    {
        await _cacheManager.RemoveAsync(_cacheKey);

        foreach (var productId in productIds.Distinct())
            await _cacheManager.RemoveAsync(NopEntityCacheDefaults<Product>.ByIdCacheKey, productId);
    }
}