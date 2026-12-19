using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Discounts;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Shipping;
using Nop.Data;
using Nop.Services.Catalog;
using Nop.Services.Customers;
using Nop.Services.Localization;
using Nop.Services.Security;
using Nop.Services.Shipping.Date;
using Nop.Services.Stores;
using Nop.Services.Vendors;
using NUnit.Framework;

namespace Nop.Tests.Nop.Services.Tests.Catalog;

[TestFixture]
public class ProductServiceTests : ServiceTest
{
    #region Fields

    private IProductService _productService;

    #endregion

    #region SetUp

    [OneTimeSetUp]
    public async Task SetUp()
    {
        _productService = GetService<IProductService>();

        var product = await _productService.GetProductByIdAsync(1);
        product.ManageInventoryMethod = ManageInventoryMethod.ManageStock;
        product.UseMultipleWarehouses = true;

        await _productService.UpdateProductAsync(product);

        await _productService.InsertProductWarehouseInventoryAsync(new ProductWarehouseInventory
        {
            ProductId = product.Id,
            WarehouseId = 1,
            StockQuantity = 8,
            ReservedQuantity = 5
        });

        await _productService.InsertProductWarehouseInventoryAsync(new ProductWarehouseInventory
        {
            ProductId = product.Id,
            WarehouseId = 2,
            StockQuantity = 5
        });
    }

    [OneTimeTearDown]
    public async Task TearDown()
    {
        var product = await _productService.GetProductByIdAsync(1);
        foreach (var productWarehouseInventory in await _productService.GetAllProductWarehouseInventoryRecordsAsync(1))
            await _productService.DeleteProductWarehouseInventoryAsync(productWarehouseInventory);

        product.ManageInventoryMethod = ManageInventoryMethod.DontManageStock;
        product.UseMultipleWarehouses = false;

        await _productService.UpdateProductAsync(product);
    }

    #endregion

    #region Tests

    [Test]
    public void CanParseRequiredProductIds()
    {
        var product = new Product
        {
            RequiredProductIds = "1, 4,7 ,a,"
        };

        var ids = _productService.ParseRequiredProductIds(product);
        ids.Length.Should().Be(3);
        ids[0].Should().Be(1);
        ids[1].Should().Be(4);
        ids[2].Should().Be(7);
    }

    [Test]
    public void ShouldBeAvailableWhenStartDateIsNotSet()
    {
        var product = new Product
        {
            AvailableStartDateTimeUtc = null
        };

        _productService.ProductIsAvailable(product, new DateTime(2010, 01, 03)).Should().BeTrue();
    }

    [Test]
    public void ShouldBeAvailableWhenStartDateIsLessThanSomeDate()
    {
        var product = new Product
        {
            AvailableStartDateTimeUtc = new DateTime(2010, 01, 02)
        };

        _productService.ProductIsAvailable(product, new DateTime(2010, 01, 03)).Should().BeTrue();
    }

    [Test]
    public void ShouldNotBeAvailableWhenStartDateIsGreaterThanSomeDate()
    {
        var product = new Product
        {
            AvailableStartDateTimeUtc = new DateTime(2010, 01, 02)
        };

        _productService.ProductIsAvailable(product, new DateTime(2010, 01, 01)).Should().BeFalse();
    }

    [Test]
    public void ShouldBeAvailableWhenEndDateIsNotSet()
    {
        var product = new Product
        {
            AvailableEndDateTimeUtc = null
        };

        _productService.ProductIsAvailable(product, new DateTime(2010, 01, 03)).Should().BeTrue();
    }

    [Test]
    public void ShouldBeAvailableWhenEndDateIsGreaterThanSomeDate()
    {
        var product = new Product
        {
            AvailableEndDateTimeUtc = new DateTime(2010, 01, 02)
        };

        _productService.ProductIsAvailable(product, new DateTime(2010, 01, 01)).Should().BeTrue();
    }

    [Test]
    public void ShouldNotBeAvailableWhenEndDateIsLessThanSomeDate()
    {
        var product = new Product
        {
            AvailableEndDateTimeUtc = new DateTime(2010, 01, 02)
        };

        _productService.ProductIsAvailable(product, new DateTime(2010, 01, 03)).Should().BeFalse();
    }

    [Test]
    public void ShouldBeAvailableWhenCurrentDateIsInRange()
    {
        var product = new Product
        {
            AvailableStartDateTimeUtc = DateTime.UtcNow.AddDays(-1),
            AvailableEndDateTimeUtc = DateTime.UtcNow.AddDays(1)
        };

        _productService.ProductIsAvailable(product).Should().BeTrue();
    }

    [Test]
    public void ShouldNotBeAvailableWhenCurrentDateIsNotInRange()
    {
        var product = new Product
        {
            AvailableStartDateTimeUtc = DateTime.UtcNow.AddDays(-2),
            AvailableEndDateTimeUtc = DateTime.UtcNow.AddDays(-1)
        };

        _productService.ProductIsAvailable(product).Should().BeFalse();
    }

    [Test]
    public void CanParseAllowedQuantities()
    {
        var product = new Product
        {
            AllowedQuantities = "1, 5,4,10,sdf"
        };

        var result = _productService.ParseAllowedQuantities(product);
        result.Length.Should().Be(4);
        result[0].Should().Be(1);
        result[1].Should().Be(5);
        result[2].Should().Be(4);
        result[3].Should().Be(10);
    }

    [Test]
    public async Task CanCalculateTotalQuantityWhenWeDoNotUseMultipleWarehouses()
    {
        var result = await _productService.GetTotalStockQuantityAsync(new Product { StockQuantity = 6, ManageInventoryMethod = ManageInventoryMethod.ManageStock });
        result.Should().Be(6);
    }

    [Test]
    public async Task PublicVoidCanCalculateTotalQuantityWhenWeDoUseMultipleWarehousesWithReserved()
    {
        var result = await _productService.GetTotalStockQuantityAsync(await _productService.GetProductByIdAsync(1));
        result.Should().Be(8);
    }

    [Test]
    public async Task CanCalculateTotalQuantityWhenWeDoUseMultipleWarehousesWithoutReserved()
    {
        var result = await _productService.GetTotalStockQuantityAsync(await _productService.GetProductByIdAsync(1), false);
        result.Should().Be(13);
    }

    [Test]
    public async Task CanCalculateTotalQuantityWhenWeDoUseMultipleWarehousesWithWarehouseSpecified()
    {
        var result = await _productService.GetTotalStockQuantityAsync(await _productService.GetProductByIdAsync(1), true, 1);
        result.Should().Be(3);
    }

    [Test]
    public void CanCalculateRentalPeriodsForDays()
    {
        var product = new Product
        {
            IsRental = true,
            RentalPricePeriod = RentalPricePeriod.Days,
            //rental period length = 1 day
            RentalPriceLength = 1
        };

        //the same date
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 3, 5)).Should().Be(1);
        //1 day
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 3, 6)).Should().Be(1);
        //2 days
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 3, 7)).Should().Be(2);
        //3 days
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 3, 8)).Should().Be(3);

        //rental period length = 2 days
        product.RentalPriceLength = 2;
        //the same date
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 3, 5)).Should().Be(1);
        //1 day
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 3, 6)).Should().Be(1);
        //2 days
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 3, 7)).Should().Be(1);
        //3 days
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 3, 8)).Should().Be(2);
    }

    [Test]
    public void CanCalculateRentalPeriodsForWeeks()
    {
        var product = new Product
        {
            IsRental = true,
            RentalPricePeriod = RentalPricePeriod.Weeks,
            //rental period length = 1 week
            RentalPriceLength = 1
        };

        //the same date
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 3, 5)).Should().Be(1);
        //several days but less than a week
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 3, 3)).Should().Be(1);
        //1 week
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 3, 12)).Should().Be(1);
        //several days but less than two weeks
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 3, 13)).Should().Be(2);
        //2 weeks
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 3, 19)).Should().Be(2);
        //3 weeks
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 3, 26)).Should().Be(3);

        //rental period length = 2 weeks
        product.RentalPriceLength = 2;
        //the same date
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 3, 5)).Should().Be(1);
        //several days but less than a week
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 3, 3)).Should().Be(1);
        //1 week
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 3, 12)).Should().Be(1);
        //several days but less than two weeks
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 3, 13)).Should().Be(1);
        //2 weeks
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 3, 19)).Should().Be(1);
        //3 weeks
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 3, 26)).Should().Be(2);
    }

    [Test]
    public void CanCalculateRentalPeriodsForMonths()
    {
        var product = new Product
        {
            IsRental = true,
            RentalPricePeriod = RentalPricePeriod.Months,
            //rental period length = 1 month
            RentalPriceLength = 1
        };

        //the same date
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 3, 5)).Should().Be(1);
        //several days but less than a month
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 3, 4)).Should().Be(1);
        //1 month
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 4, 5)).Should().Be(1);
        //1 month and 1 day
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 4, 6)).Should().Be(2);
        //several days but less than two months
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 4, 13)).Should().Be(2);
        //2 months
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 5, 5)).Should().Be(2);
        //3 months
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 5, 8)).Should().Be(3);
        //several more unit tests
        _productService.GetRentalPeriods(product, new DateTime(1900, 1, 1), new DateTime(1900, 1, 1)).Should().Be(1);
        _productService.GetRentalPeriods(product, new DateTime(1900, 1, 1), new DateTime(1900, 1, 2)).Should().Be(1);
        _productService.GetRentalPeriods(product, new DateTime(1900, 1, 2), new DateTime(1900, 1, 1)).Should().Be(1);
        _productService.GetRentalPeriods(product, new DateTime(1900, 1, 1), new DateTime(1900, 2, 1)).Should().Be(1);
        _productService.GetRentalPeriods(product, new DateTime(1900, 2, 1), new DateTime(1900, 1, 1)).Should().Be(1);
        _productService.GetRentalPeriods(product, new DateTime(1900, 1, 31), new DateTime(1900, 2, 1)).Should().Be(1);
        _productService.GetRentalPeriods(product, new DateTime(1900, 8, 31), new DateTime(1900, 9, 30)).Should().Be(1);
        _productService.GetRentalPeriods(product, new DateTime(1900, 8, 31), new DateTime(1900, 10, 1)).Should().Be(2);
        _productService.GetRentalPeriods(product, new DateTime(1900, 1, 1), new DateTime(1901, 1, 1)).Should().Be(12);
        _productService.GetRentalPeriods(product, new DateTime(1900, 1, 1), new DateTime(1911, 1, 1)).Should().Be(132);
        _productService.GetRentalPeriods(product, new DateTime(1900, 8, 31), new DateTime(1901, 8, 30)).Should().Be(12);

        //rental period length = 2 months
        product.RentalPriceLength = 2;
        //the same date
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 3, 5)).Should().Be(1);
        //several days but less than a month
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 3, 4)).Should().Be(1);
        //1 month
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 4, 5)).Should().Be(1);
        //several days but less than two months
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 4, 13)).Should().Be(1);
        //2 months
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 5, 5)).Should().Be(1);
        //3 months
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 5, 8)).Should().Be(2);
    }

    [Test]
    public void CanCalculateRentalPeriodsForYears()
    {
        var product = new Product
        {
            IsRental = true,
            RentalPricePeriod = RentalPricePeriod.Years,
            //rental period length = 1 years
            RentalPriceLength = 1
        };

        //the same date
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 3, 5)).Should().Be(1);
        //several days but less than a year
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2015, 1, 1)).Should().Be(1);
        //more than one year
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2015, 3, 7)).Should().Be(2);

        //rental period length = 2 years
        product.RentalPriceLength = 2;
        //the same date
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2014, 3, 5)).Should().Be(1);
        //several days but less than a year
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2015, 1, 1)).Should().Be(1);
        //more than one year
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2015, 3, 7)).Should().Be(1);
        //more than two year
        _productService.GetRentalPeriods(product, new DateTime(2014, 3, 5), new DateTime(2016, 3, 7)).Should().Be(2);
    }

    [TestCase("")]
    [TestCase("0")]
    public async Task SearchProductsShouldNotFilterByEmptyOrZeroCategoryIds(string categoryNames)
    {
        var products = await _productService.SearchProductsAsync(categoryIds: await GetCategoryIdsAsync(categoryNames), keywords: "Pride and Prejudice");

        products.Select(p => p.Name).Should().Equal("Pride and Prejudice");
    }

    [TestCase("0,Books", "Fahrenheit 451 by Ray Bradbury", "First Prize Pies", "Pride and Prejudice")]
    [TestCase("Books,Books", "Fahrenheit 451 by Ray Bradbury", "First Prize Pies", "Pride and Prejudice")]
    [TestCase("Books,2147483647", "Fahrenheit 451 by Ray Bradbury", "First Prize Pies", "Pride and Prejudice")]
    [TestCase("2147483647")]
    [TestCase("-1")]
    public async Task SearchProductsShouldFilterByKnownCategoryIdsOnly(string categoryNames, params string[] expectedNames)
    {
        var products = await _productService.SearchProductsAsync(categoryIds: await GetCategoryIdsAsync(categoryNames));

        products.Select(p => p.Name).Should().Equal(expectedNames);
        products.TotalCount.Should().Be(expectedNames.Length);
    }

    [TestCase("")]
    [TestCase("0")]
    public async Task SearchProductsShouldNotFilterByEmptyOrZeroManufacturerIds(string manufacturerNames)
    {
        var products = await _productService.SearchProductsAsync(categoryIds: await GetCategoryIdsAsync("Books"), manufacturerIds: await GetManufacturerIdsAsync(manufacturerNames));

        products.Select(p => p.Name).Should().Equal("Fahrenheit 451 by Ray Bradbury", "First Prize Pies", "Pride and Prejudice");
    }

    [TestCase("0,Nike,Nike", "Nike Floral Roshe Customized Running Shoes", "Nike SB Zoom Stefan Janoski \"Medium Mint\"", "Nike Tailwind Loose Short-Sleeve Running Shirt")]
    [TestCase("Nike,2147483647", "Nike Floral Roshe Customized Running Shoes", "Nike SB Zoom Stefan Janoski \"Medium Mint\"", "Nike Tailwind Loose Short-Sleeve Running Shirt")]
    [TestCase("2147483647")]
    public async Task SearchProductsShouldFilterByKnownManufacturerIdsOnly(string manufacturerNames, params string[] expectedNames)
    {
        var products = await _productService.SearchProductsAsync(manufacturerIds: await GetManufacturerIdsAsync(manufacturerNames));

        products.Select(p => p.Name).Should().Equal(expectedNames);
        products.TotalCount.Should().Be(expectedNames.Length);
    }

    [TestCase("", "Fahrenheit 451 by Ray Bradbury", "First Prize Pies", "Pride and Prejudice")]
    [TestCase(" ", "Fahrenheit 451 by Ray Bradbury", "First Prize Pies", "Pride and Prejudice")]
    [TestCase("   ")]
    [TestCase("pRiDe AnD pReJuDiCe", "Pride and Prejudice")]
    public async Task SearchProductsInCategoryShouldApplyKeywordsAsGiven(string keywords, params string[] expectedNames)
    {
        var products = await _productService.SearchProductsAsync(categoryIds: await GetCategoryIdsAsync("Books"), keywords: keywords);

        products.Select(p => p.Name).Should().Equal(expectedNames);
    }

    [TestCase("%", EDGE_PRODUCT_NAME)]
    [TestCase("_", EDGE_PRODUCT_NAME)]
    [TestCase("'", "Levi's 511 Jeans")]
    [TestCase("\"", "Nike SB Zoom Stefan Janoski \"Medium Mint\"")]
    [TestCase("crème", EDGE_PRODUCT_NAME)]
    [TestCase("brûlée", EDGE_PRODUCT_NAME)]
    [TestCase("brulee")]
    [TestCase("日本茶", EDGE_PRODUCT_NAME)]
    [TestCase("Ελληνικά", EDGE_PRODUCT_NAME)]
    [TestCase("lEvI'S 511 jEaNs", "Levi's 511 Jeans")]
    public async Task SearchProductsShouldMatchKeywordCharactersLiterally(string keywords, params string[] expectedNames)
    {
        var product = new Product { Name = EDGE_PRODUCT_NAME, Published = true };
        await _productService.InsertProductAsync(product);

        try
        {
            var products = await _productService.SearchProductsAsync(keywords: keywords);

            products.Select(p => p.Name).Should().BeEquivalentTo(expectedNames);
        }
        finally
        {
            await GetService<IRepository<Product>>().DeleteAsync(p => p.Id == product.Id);
        }
    }

    [TestCase(0, 1, 3, false, true, "Fahrenheit 451 by Ray Bradbury")]
    [TestCase(1, 1, 3, true, true, "First Prize Pies")]
    [TestCase(2, 1, 3, true, false, "Pride and Prejudice")]
    [TestCase(1, 2, 2, true, false, "Pride and Prejudice")]
    [TestCase(5, 2, 2, true, false)]
    [TestCase(0, 0, 3, false, true, "Fahrenheit 451 by Ray Bradbury")]
    [TestCase(0, int.MaxValue, 1, false, false, "Fahrenheit 451 by Ray Bradbury", "First Prize Pies", "Pride and Prejudice")]
    public async Task SearchProductsShouldPageCategoryResults(int pageIndex, int pageSize, int expectedTotalPages, bool expectedHasPreviousPage, bool expectedHasNextPage, params string[] expectedNames)
    {
        var products = await _productService.SearchProductsAsync(pageIndex, pageSize, await GetCategoryIdsAsync("Books"));

        products.Select(p => p.Name).Should().Equal(expectedNames);
        products.TotalCount.Should().Be(3);
        products.TotalPages.Should().Be(expectedTotalPages);
        products.HasPreviousPage.Should().Be(expectedHasPreviousPage);
        products.HasNextPage.Should().Be(expectedHasNextPage);
    }

    [TestCase("", "Nike Floral Roshe Customized Running Shoes", "adidas Consortium Campus 80s Running Shoes", "Nike SB Zoom Stefan Janoski \"Medium Mint\"")]
    [TestCase("Red", "adidas Consortium Campus 80s Running Shoes")]
    [TestCase("Grey,Red", "Nike Floral Roshe Customized Running Shoes", "adidas Consortium Campus 80s Running Shoes", "Nike SB Zoom Stefan Janoski \"Medium Mint\"")]
    [TestCase("Grey,Intel Core i5")]
    [TestCase("2147483647")]
    public async Task SearchProductsShouldFilterBySpecificationOptions(string optionNames, params string[] expectedNames)
    {
        var products = await _productService.SearchProductsAsync(categoryIds: await GetCategoryIdsAsync("Shoes"), filteredSpecOptions: await GetSpecificationAttributeOptionsAsync(optionNames));

        products.Select(p => p.Name).Should().BeEquivalentTo(expectedNames);
    }

    [TestCase("0,Books", 3)]
    [TestCase("Books,Books", 3)]
    [TestCase("Gift Cards,0,Books", 6)]
    [TestCase("2147483647", 0)]
    public async Task GetNumberOfProductsInCategoryShouldIgnoreZeroDuplicateAndUnknownIds(string categoryNames, int expectedCount)
    {
        var count = await _productService.GetNumberOfProductsInCategoryAsync(await GetCategoryIdsAsync(categoryNames));

        count.Should().Be(expectedCount);
    }

    [Test]
    public async Task GetNumberOfProductsInCategoryShouldTreatZeroOnlyIdsAsNoCategoryFilter()
    {
        var categoryIds = new List<int> { 0 };

        var count = await _productService.GetNumberOfProductsInCategoryAsync(categoryIds);
        var unfilteredCount = await _productService.GetNumberOfProductsInCategoryAsync(null);

        unfilteredCount.Should().BePositive();
        count.Should().Be(unfilteredCount);
        categoryIds.Should().BeEmpty();
    }

    [TestCase("")]
    [TestCase("2147483647,-1")]
    [TestCase("PRIDE_PRJ,PRIDE_PRJ", "PRIDE_PRJ", "PRIDE_PRJ")]
    [TestCase("PRIDE_PRJ,FR_451_RB", "PRIDE_PRJ", "FR_451_RB")]
    [TestCase("FR_451_RB,2147483647,PRIDE_PRJ", "FR_451_RB", "PRIDE_PRJ")]
    public async Task GetProductsByIdsShouldFollowRequestedOrderAndSkipUnknownIds(string skus, params string[] expectedSkus)
    {
        var products = await _productService.GetProductsByIdsAsync(await GetProductIdsAsync(skus));

        products.Select(p => p.Sku).Should().Equal(expectedSkus);
    }

    [Test]
    public async Task GetProductsByIdsShouldReturnEmptyListForNullIds()
    {
        var products = await _productService.GetProductsByIdsAsync(null);

        products.Should().BeEmpty();
    }

    [TestCase("")]
    [TestCase(" ")]
    [TestCase(" PRIDE_PRJ ")]
    [TestCase("pride_prj")]
    [TestCase("PRIDE_PRJ|PRIDE_PRJ", "PRIDE_PRJ")]
    [TestCase("PRIDE_PRJ|pride_prj|UNKNOWN_SKU", "PRIDE_PRJ")]
    [TestCase("FR_451_RB|PRIDE_PRJ", "FR_451_RB", "PRIDE_PRJ")]
    public async Task GetProductsBySkuShouldMatchExactSkusOnly(string skus, params string[] expectedSkus)
    {
        var products = await _productService.GetProductsBySkuAsync(skus.Split('|', StringSplitOptions.RemoveEmptyEntries));

        products.Select(p => p.Sku).Should().BeEquivalentTo(expectedSkus);
    }

    [Test]
    public async Task GetProductsBySkuShouldThrowForNullArray()
    {
        var act = () => _productService.GetProductsBySkuAsync(null);

        await act.Should().ThrowAsync<ArgumentNullException>();
    }

    [TestCase(" PRIDE_PRJ ")]
    [TestCase("\tPRIDE_PRJ\r\n")]
    public async Task GetProductBySkuShouldTrimPaddedInput(string sku)
    {
        var product = await _productService.GetProductBySkuAsync(sku);

        product.Should().NotBeNull();
        product.Sku.Should().Be("PRIDE_PRJ");
    }

    [TestCase("")]
    [TestCase(null)]
    public async Task GetProductBySkuShouldReturnNullForNullOrEmptySku(string sku)
    {
        var product = await _productService.GetProductBySkuAsync(sku);

        product.Should().BeNull();
    }

    [TestCase("", false)]
    [TestCase("PRIDE_PRJ,PG_CR_050,SF_PRO_11,2147483647", false)]
    [TestCase("NIGHT_VSN", true)]
    [TestCase("PRIDE_PRJ,2147483647,NIGHT_VSN", true)]
    public async Task HasAnyDownloadableProductShouldDetectOnlyDownloadableIds(string skus, bool expected)
    {
        var result = await _productService.HasAnyDownloadableProductAsync(await GetProductIdsAsync(skus));

        result.Should().Be(expected);
    }

    [TestCase("", false)]
    [TestCase("PRIDE_PRJ,NIGHT_VSN,SF_PRO_11,2147483647", false)]
    [TestCase("PG_CR_050", true)]
    [TestCase("PRIDE_PRJ,2147483647,PG_CR_100", true)]
    public async Task HasAnyGiftCardProductShouldDetectOnlyGiftCardIds(string skus, bool expected)
    {
        var result = await _productService.HasAnyGiftCardProductAsync(await GetProductIdsAsync(skus));

        result.Should().Be(expected);
    }

    [TestCase("", false)]
    [TestCase("PRIDE_PRJ,NIGHT_VSN,PG_CR_050,2147483647", false)]
    [TestCase("SF_PRO_11", true)]
    [TestCase("PRIDE_PRJ,2147483647,SF_PRO_11", true)]
    public async Task HasAnyRecurringProductShouldDetectOnlyRecurringIds(string skus, bool expected)
    {
        var result = await _productService.HasAnyRecurringProductAsync(await GetProductIdsAsync(skus));

        result.Should().Be(expected);
    }

    [TestCase("", 0)]
    [TestCase("2147483647,-1", 0)]
    [TestCase("PRIDE_PRJ,PRIDE_PRJ,2147483647", 1)]
    public async Task GetCrossSellProductsByProductIdsShouldSkipEmptyAndUnknownIds(string skus, int expectedCount)
    {
        var crossSellProduct = await InsertCrossSellProductAsync("PRIDE_PRJ", "FR_451_RB");

        try
        {
            var productService = ActivatorUtilities.CreateInstance<CrossSellLookupProductService>(ServiceProvider);
            var crossSellProducts = await productService.GetCrossSellProductsAsync(await GetProductIdsAsync(skus), false);

            crossSellProducts.Select(csp => csp.Id).Should().Equal(Enumerable.Repeat(crossSellProduct.Id, expectedCount));
        }
        finally
        {
            await _productService.DeleteCrossSellProductAsync(crossSellProduct);
        }
    }

    [TestCase("", 4)]
    [TestCase("2147483647", 4)]
    [TestCase("PRIDE_PRJ", 0)]
    [TestCase("PRIDE_PRJ,FR_451_RB", 4)]
    [TestCase("PRIDE_PRJ,PRIDE_PRJ", 4, "FR_451_RB")]
    public async Task GetCrossSellProductsByShoppingCartShouldSkipCartAndUnknownProducts(string cartSkus, int numberOfProducts, params string[] expectedSkus)
    {
        var crossSellProduct = await InsertCrossSellProductAsync("PRIDE_PRJ", "FR_451_RB");

        try
        {
            var cart = (await GetProductIdsAsync(cartSkus)).Select(id => new ShoppingCartItem { ProductId = id }).ToList();

            var products = await _productService.GetCrossSellProductsByShoppingCartAsync(cart, numberOfProducts);

            products.Select(p => p.Sku).Should().Equal(expectedSkus);
        }
        finally
        {
            await _productService.DeleteCrossSellProductAsync(crossSellProduct);
        }
    }

    [TestCase("")]
    [TestCase("2147483647,-1")]
    public async Task GetProductsImagesIdsShouldReturnNothingForEmptyOrUnknownIds(string skus)
    {
        var imagesIds = await _productService.GetProductsImagesIdsAsync(await GetProductIdsAsync(skus));

        imagesIds.Should().BeEmpty();
    }

    [Test]
    public async Task GetProductsImagesIdsShouldGroupPicturesOncePerRequestedProduct()
    {
        var ids = await GetProductIdsAsync("AP_MBP_13,AP_MBP_13,PRIDE_PRJ,2147483647");
        var macBookPictureIds = (await _productService.GetProductPicturesByProductIdAsync(ids[0])).Select(pp => pp.PictureId);
        var pridePictureIds = (await _productService.GetProductPicturesByProductIdAsync(ids[2])).Select(pp => pp.PictureId);

        var imagesIds = await _productService.GetProductsImagesIdsAsync(ids);

        imagesIds.Keys.Should().BeEquivalentTo(new[] { ids[0], ids[2] });
        imagesIds[ids[0]].Should().HaveCount(2).And.OnlyHaveUniqueItems().And.BeEquivalentTo(macBookPictureIds);
        imagesIds[ids[2]].Should().ContainSingle().And.BeEquivalentTo(pridePictureIds);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase(" , ,, ")]
    public void ParseRequiredProductIdsShouldReturnEmptyForBlankInput(string requiredProductIds)
    {
        _productService.ParseRequiredProductIds(new Product { RequiredProductIds = requiredProductIds }).Should().BeEmpty();
    }

    [TestCase("  1 ,  4  ", 1, 4)]
    [TestCase(",,1,,4,,", 1, 4)]
    [TestCase("x,1.5,1e3,0x10,4", 4)]
    [TestCase("１２,٣,5", 5)]
    [TestCase("-1,-4", -1, -4)]
    [TestCase("4,4,1,4", 4, 4, 1, 4)]
    [TestCase("2147483647,2147483648,-2147483649", 2147483647)]
    [SetCulture("en-US")]
    public void ParseRequiredProductIdsShouldHandleEdgeInput(string requiredProductIds, params int[] expectedIds)
    {
        _productService.ParseRequiredProductIds(new Product { RequiredProductIds = requiredProductIds }).Should().Equal(expectedIds);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase(" , ,, ")]
    public void ParseAllowedQuantitiesShouldReturnEmptyForBlankInput(string allowedQuantities)
    {
        _productService.ParseAllowedQuantities(new Product { AllowedQuantities = allowedQuantities }).Should().BeEmpty();
    }

    [TestCase("  1 ,  4  ", 1, 4)]
    [TestCase(",,1,,4,,", 1, 4)]
    [TestCase("x,1.5,1e3,0x10,4", 4)]
    [TestCase("１２,٣,5", 5)]
    [TestCase("-1,-4", -1, -4)]
    [TestCase("4,4,1,4", 4, 4, 1, 4)]
    [TestCase("2147483647,2147483648,-2147483649", 2147483647)]
    [SetCulture("en-US")]
    public void ParseAllowedQuantitiesShouldHandleEdgeInput(string allowedQuantities, params int[] expectedQuantities)
    {
        _productService.ParseAllowedQuantities(new Product { AllowedQuantities = allowedQuantities }).Should().Equal(expectedQuantities);
    }

    [Test]
    public void ParsersShouldThrowForNullProduct()
    {
        FluentActions.Invoking(() => _productService.ParseRequiredProductIds(null)).Should().Throw<ArgumentNullException>();
        FluentActions.Invoking(() => _productService.ParseAllowedQuantities(null)).Should().Throw<ArgumentNullException>();
    }

    private const string EDGE_PRODUCT_NAME = "Edge 100% crème_brûlée 日本茶 Ελληνικά";

    private static async Task<List<int>> GetIdsAsync(string values, Func<string, Task<int>> getIdByName)
    {
        var ids = new List<int>();

        foreach (var value in values.Split(',', StringSplitOptions.RemoveEmptyEntries))
            ids.Add(int.TryParse(value, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var id) ? id : await getIdByName(value));

        return ids;
    }

    private async Task<int[]> GetProductIdsAsync(string skus)
    {
        return (await GetIdsAsync(skus, async sku => (await _productService.GetProductBySkuAsync(sku)).Id)).ToArray();
    }

    private static async Task<List<int>> GetCategoryIdsAsync(string categoryNames)
    {
        var categories = await GetService<ICategoryService>().GetAllCategoriesAsync(showHidden: true);

        return await GetIdsAsync(categoryNames, name => Task.FromResult(categories.First(category => category.Name == name).Id));
    }

    private static async Task<List<int>> GetManufacturerIdsAsync(string manufacturerNames)
    {
        var manufacturers = await GetService<IManufacturerService>().GetAllManufacturersAsync(showHidden: true);

        return await GetIdsAsync(manufacturerNames, name => Task.FromResult(manufacturers.First(manufacturer => manufacturer.Name == name).Id));
    }

    private static async Task<List<SpecificationAttributeOption>> GetSpecificationAttributeOptionsAsync(string optionNames)
    {
        var specificationAttributeService = GetService<ISpecificationAttributeService>();
        var options = new List<SpecificationAttributeOption>();

        foreach (var specificationAttribute in await specificationAttributeService.GetAllSpecificationAttributesAsync())
            options.AddRange(await specificationAttributeService.GetSpecificationAttributeOptionsBySpecificationAttributeAsync(specificationAttribute.Id));

        var ids = await GetIdsAsync(optionNames, name => Task.FromResult(options.First(option => option.Name == name).Id));

        return ids.Select(id => options.FirstOrDefault(option => option.Id == id) ?? new SpecificationAttributeOption { Id = id, SpecificationAttributeId = id }).ToList();
    }

    private async Task<CrossSellProduct> InsertCrossSellProductAsync(string sku1, string sku2)
    {
        var crossSellProduct = new CrossSellProduct
        {
            ProductId1 = (await _productService.GetProductBySkuAsync(sku1)).Id,
            ProductId2 = (await _productService.GetProductBySkuAsync(sku2)).Id
        };

        await _productService.InsertCrossSellProductAsync(crossSellProduct);

        return crossSellProduct;
    }

    private class CrossSellLookupProductService : ProductService
    {
        public CrossSellLookupProductService(CatalogSettings catalogSettings, IAclService aclService, ICustomerService customerService,
            IDateRangeService dateRangeService, ILanguageService languageService, ILocalizationService localizationService,
            IProductAttributeParser productAttributeParser, IProductAttributeService productAttributeService,
            IRepository<Category> categoryRepository, IRepository<CrossSellProduct> crossSellProductRepository,
            IRepository<DiscountProductMapping> discountProductMappingRepository, IRepository<LocalizedProperty> localizedPropertyRepository,
            IRepository<Manufacturer> manufacturerRepository, IRepository<Product> productRepository,
            IRepository<ProductAttributeCombination> productAttributeCombinationRepository,
            IRepository<ProductAttributeMapping> productAttributeMappingRepository,
            IRepository<ProductCategory> productCategoryRepository, IRepository<ProductManufacturer> productManufacturerRepository,
            IRepository<ProductPicture> productPictureRepository, IRepository<ProductProductTagMapping> productTagMappingRepository,
            IRepository<ProductSpecificationAttribute> productSpecificationAttributeRepository, IRepository<ProductTag> productTagRepository,
            IRepository<ProductVideo> productVideoRepository, IRepository<ProductWarehouseInventory> productWarehouseInventoryRepository,
            IRepository<RelatedProduct> relatedProductRepository, IRepository<Shipment> shipmentRepository,
            IRepository<StockQuantityHistory> stockQuantityHistoryRepository, IRepository<TierPrice> tierPriceRepository,
            ISearchPluginManager searchPluginManager, IStaticCacheManager staticCacheManager, IVendorService vendorService,
            IStoreMappingService storeMappingService, IWorkContext workContext, LocalizationSettings localizationSettings) : base(
            catalogSettings, aclService, customerService, dateRangeService, languageService, localizationService,
            productAttributeParser, productAttributeService, categoryRepository, crossSellProductRepository,
            discountProductMappingRepository, localizedPropertyRepository, manufacturerRepository, productRepository,
            productAttributeCombinationRepository, productAttributeMappingRepository, productCategoryRepository,
            productManufacturerRepository, productPictureRepository, productTagMappingRepository,
            productSpecificationAttributeRepository, productTagRepository, productVideoRepository,
            productWarehouseInventoryRepository, relatedProductRepository, shipmentRepository, stockQuantityHistoryRepository,
            tierPriceRepository, searchPluginManager, staticCacheManager, vendorService, storeMappingService, workContext,
            localizationSettings)
        {
        }

        public async Task<IList<CrossSellProduct>> GetCrossSellProductsAsync(int[] productIds, bool showHidden)
        {
            return await GetCrossSellProductsByProductIdsAsync(productIds, showHidden);
        }
    }

    #endregion
}