using FluentAssertions;
using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Vendors;
using Nop.Data;
using Nop.Services.Catalog;
using Nop.Services.Customers;
using Nop.Services.Vendors;
using NUnit.Framework;

namespace Nop.Tests.Nop.Services.Tests.Vendors;

[TestFixture]
public class VendorServiceTests : BaseNopTest
{
    private const string NAME_TOKEN = "VendorEdge";
    private const string EMAIL_DOMAIN = "@vendor-edge.test";
    private const string DEFAULT_EMAIL = "vendor" + EMAIL_DOMAIN;

    private readonly List<Vendor> _vendors = [];
    private readonly List<Product> _products = [];
    private readonly List<Customer> _customers = [];
    private readonly List<VendorNote> _vendorNotes = [];
    private IVendorService _vendorService;
    private IProductService _productService;
    private ICustomerService _customerService;

    [OneTimeSetUp]
    public void SetUp()
    {
        _vendorService = GetService<IVendorService>();
        _productService = GetService<IProductService>();
        _customerService = GetService<ICustomerService>();
    }

    private static string[] WithToken(IEnumerable<string> names)
    {
        return names.Select(name => $"{NAME_TOKEN} {name}").ToArray();
    }

    private async Task<Vendor> CreateVendorAsync(string name, string email = DEFAULT_EMAIL, bool active = true, bool deleted = false, int displayOrder = 0)
    {
        var vendor = new Vendor
        {
            Name = $"{NAME_TOKEN} {name}",
            Email = email,
            Active = active,
            Deleted = deleted,
            DisplayOrder = displayOrder
        };

        await _vendorService.InsertVendorAsync(vendor);
        _vendors.Add(vendor);

        return vendor;
    }

    private async Task<Product> CreateProductAsync(int vendorId)
    {
        var product = new Product
        {
            Name = $"{NAME_TOKEN} product",
            VendorId = vendorId
        };

        await _productService.InsertProductAsync(product);
        _products.Add(product);

        return product;
    }

    private async Task<Customer> CreateCustomerAsync(int vendorId)
    {
        var customer = new Customer
        {
            CustomerGuid = Guid.NewGuid(),
            Email = $"customer{EMAIL_DOMAIN}",
            Active = true,
            VendorId = vendorId
        };

        await _customerService.InsertCustomerAsync(customer);
        _customers.Add(customer);

        return customer;
    }

    private async Task<VendorNote> CreateVendorNoteAsync(int vendorId, string note, DateTime createdOnUtc)
    {
        var vendorNote = new VendorNote
        {
            VendorId = vendorId,
            Note = note,
            CreatedOnUtc = createdOnUtc
        };

        await _vendorService.InsertVendorNoteAsync(vendorNote);
        _vendorNotes.Add(vendorNote);

        return vendorNote;
    }

    private async Task<Vendor[]> CreateVendorsInEveryStateAsync()
    {
        return
        [
            await CreateVendorAsync("Active"),
            await CreateVendorAsync("Inactive", active: false),
            await CreateVendorAsync("Deleted", deleted: true),
            await CreateVendorAsync("DeletedInactive", active: false, deleted: true)
        ];
    }

    private async Task CreateFilterVendorsAsync()
    {
        await CreateVendorAsync("100% Pure", $"sale100%{EMAIL_DOMAIN}", displayOrder: 1);
        await CreateVendorAsync("100x Pure", $"sale100x{EMAIL_DOMAIN}", displayOrder: 2);
        await CreateVendorAsync("Under_score", $"under_score{EMAIL_DOMAIN}", displayOrder: 3);
        await CreateVendorAsync("UnderXscore", $"underxscore{EMAIL_DOMAIN}", displayOrder: 4);
        await CreateVendorAsync("O'Brien & Sons", $"o'brien{EMAIL_DOMAIN}", displayOrder: 5);
        await CreateVendorAsync("Café Ünïcode", $"josé{EMAIL_DOMAIN}", displayOrder: 6);
        await CreateVendorAsync("Cafe Plain", $"jose{EMAIL_DOMAIN}", displayOrder: 7);
    }

    private async Task CreatePagingVendorsAsync()
    {
        await CreateVendorAsync("Page A", displayOrder: 1);
        await CreateVendorAsync("Page B", displayOrder: 2);
        await CreateVendorAsync("Page C", displayOrder: 3);
    }

    private async Task RemoveCreatedEntitiesAsync()
    {
        foreach (var vendorNote in _vendorNotes)
            await _vendorService.DeleteVendorNoteAsync(vendorNote);

        _vendorNotes.Clear();

        await RemoveAsync(_customers);
        await RemoveAsync(_products);
        await RemoveAsync(_vendors);
    }

    private static async Task RemoveAsync<TEntity>(List<TEntity> entities) where TEntity : BaseEntity
    {
        var repository = GetService<IRepository<TEntity>>();

        foreach (var entity in entities)
        {
            var id = entity.Id;
            await repository.DeleteAsync(entity);
            await repository.DeleteAsync(e => e.Id == id);
        }

        entities.Clear();
    }

    [Test]
    public void GetVendorsByProductIdsShouldThrowForNullArray()
    {
        var exception = Assert.ThrowsAsync<ArgumentNullException>(() => _vendorService.GetVendorsByProductIdsAsync(null));

        exception.ParamName.Should().Be("productIds");
    }

    [Test]
    public async Task GetVendorsByProductIdsShouldReturnEmptyForEmptyArray()
    {
        try
        {
            var vendor = await CreateVendorAsync("Linked");
            await CreateProductAsync(vendor.Id);

            var vendors = await _vendorService.GetVendorsByProductIdsAsync([]);

            vendors.Should().BeEmpty();
        }
        finally
        {
            await RemoveCreatedEntitiesAsync();
        }
    }

    [Test]
    public async Task GetVendorsByProductIdsShouldReturnEmptyForProductsWithoutVendor()
    {
        try
        {
            var productWithoutVendor = await CreateProductAsync(0);
            var productWithMissingVendor = await CreateProductAsync(int.MaxValue);

            var vendors = await _vendorService.GetVendorsByProductIdsAsync([productWithoutVendor.Id, productWithMissingVendor.Id, 0, -1, int.MaxValue]);

            vendors.Should().BeEmpty();
        }
        finally
        {
            await RemoveCreatedEntitiesAsync();
        }
    }

    [Test]
    public async Task GetVendorsByProductIdsShouldExcludeDeletedAndInactiveVendors()
    {
        try
        {
            var vendors = await CreateVendorsInEveryStateAsync();
            var productIds = new List<int>();

            foreach (var vendor in vendors)
                productIds.Add((await CreateProductAsync(vendor.Id)).Id);

            var unrequestedVendor = await CreateVendorAsync("Unrequested");
            await CreateProductAsync(unrequestedVendor.Id);

            var result = await _vendorService.GetVendorsByProductIdsAsync([.. productIds]);

            result.Select(v => v.Id).Should().Equal(vendors[0].Id);
        }
        finally
        {
            await RemoveCreatedEntitiesAsync();
        }
    }

    [Test]
    public async Task GetVendorsByProductIdsShouldReturnEachVendorOnceForDuplicateIds()
    {
        try
        {
            var first = await CreateVendorAsync("First");
            var second = await CreateVendorAsync("Second");
            var firstProduct = await CreateProductAsync(first.Id);
            var anotherFirstProduct = await CreateProductAsync(first.Id);
            var secondProduct = await CreateProductAsync(second.Id);

            var vendors = await _vendorService.GetVendorsByProductIdsAsync([firstProduct.Id, firstProduct.Id, anotherFirstProduct.Id, secondProduct.Id, secondProduct.Id]);

            vendors.Select(v => v.Id).Should().OnlyHaveUniqueItems().And.BeEquivalentTo(new[] { first.Id, second.Id });
        }
        finally
        {
            await RemoveCreatedEntitiesAsync();
        }
    }

    [Test]
    public void GetVendorsByCustomerIdsShouldThrowForNullArray()
    {
        var exception = Assert.ThrowsAsync<ArgumentNullException>(() => _vendorService.GetVendorsByCustomerIdsAsync(null));

        exception.ParamName.Should().Be("customerIds");
    }

    [Test]
    public async Task GetVendorsByCustomerIdsShouldReturnEmptyForEmptyArray()
    {
        try
        {
            var vendor = await CreateVendorAsync("Linked");
            await CreateCustomerAsync(vendor.Id);

            var vendors = await _vendorService.GetVendorsByCustomerIdsAsync([]);

            vendors.Should().BeEmpty();
        }
        finally
        {
            await RemoveCreatedEntitiesAsync();
        }
    }

    [Test]
    public async Task GetVendorsByCustomerIdsShouldReturnEmptyForCustomersWithoutVendor()
    {
        try
        {
            var customerWithoutVendor = await CreateCustomerAsync(0);
            var customerWithMissingVendor = await CreateCustomerAsync(int.MaxValue);

            var vendors = await _vendorService.GetVendorsByCustomerIdsAsync([customerWithoutVendor.Id, customerWithMissingVendor.Id, 0, -1, int.MaxValue]);

            vendors.Should().BeEmpty();
        }
        finally
        {
            await RemoveCreatedEntitiesAsync();
        }
    }

    [Test]
    public async Task GetVendorsByCustomerIdsShouldExcludeDeletedAndInactiveVendors()
    {
        try
        {
            var vendors = await CreateVendorsInEveryStateAsync();
            var customerIds = new List<int>();

            foreach (var vendor in vendors)
                customerIds.Add((await CreateCustomerAsync(vendor.Id)).Id);

            var unrequestedVendor = await CreateVendorAsync("Unrequested");
            await CreateCustomerAsync(unrequestedVendor.Id);

            var result = await _vendorService.GetVendorsByCustomerIdsAsync([.. customerIds]);

            result.Select(v => v.Id).Should().Equal(vendors[0].Id);
        }
        finally
        {
            await RemoveCreatedEntitiesAsync();
        }
    }

    [Test]
    public async Task GetVendorsByCustomerIdsShouldReturnEachVendorOnceForDuplicateIds()
    {
        try
        {
            var first = await CreateVendorAsync("First");
            var second = await CreateVendorAsync("Second");
            var firstCustomer = await CreateCustomerAsync(first.Id);
            var anotherFirstCustomer = await CreateCustomerAsync(first.Id);
            var secondCustomer = await CreateCustomerAsync(second.Id);

            var vendors = await _vendorService.GetVendorsByCustomerIdsAsync([firstCustomer.Id, firstCustomer.Id, anotherFirstCustomer.Id, secondCustomer.Id, secondCustomer.Id]);

            vendors.Select(v => v.Id).Should().OnlyHaveUniqueItems().And.BeEquivalentTo(new[] { first.Id, second.Id });
        }
        finally
        {
            await RemoveCreatedEntitiesAsync();
        }
    }

    [TestCase("100%", "100% Pure")]
    [TestCase("%", "100% Pure")]
    [TestCase("_score", "Under_score")]
    [TestCase("_", "Under_score")]
    [TestCase("O'Brien", "O'Brien & Sons")]
    [TestCase("'", "O'Brien & Sons")]
    [TestCase("Café", "Café Ünïcode")]
    [TestCase("Ünïcode", "Café Ünïcode")]
    [TestCase("Cafe", "Cafe Plain")]
    [TestCase("pure", "100% Pure", "100x Pure")]
    [TestCase("cAFé", "Café Ünïcode")]
    [TestCase("No such vendor")]
    [TestCase(null, "100% Pure", "100x Pure", "Under_score", "UnderXscore", "O'Brien & Sons", "Café Ünïcode", "Cafe Plain")]
    [TestCase("   ", "100% Pure", "100x Pure", "Under_score", "UnderXscore", "O'Brien & Sons", "Café Ünïcode", "Cafe Plain")]
    public async Task GetAllVendorsShouldFilterByNameLiterally(string name, params string[] expectedNames)
    {
        try
        {
            await CreateFilterVendorsAsync();

            var vendors = await _vendorService.GetAllVendorsAsync(name: name, email: EMAIL_DOMAIN, showHidden: true);

            vendors.Select(v => v.Name).Should().Equal(WithToken(expectedNames));
        }
        finally
        {
            await RemoveCreatedEntitiesAsync();
        }
    }

    [TestCase("sale100%", "100% Pure")]
    [TestCase("%", "100% Pure")]
    [TestCase("under_score", "Under_score")]
    [TestCase("_", "Under_score")]
    [TestCase("o'brien", "O'Brien & Sons")]
    [TestCase("josé", "Café Ünïcode")]
    [TestCase("jose@", "Cafe Plain")]
    [TestCase("SALE100", "100% Pure", "100x Pure")]
    [TestCase("nobody" + EMAIL_DOMAIN)]
    [TestCase(null, "100% Pure", "100x Pure", "Under_score", "UnderXscore", "O'Brien & Sons", "Café Ünïcode", "Cafe Plain")]
    [TestCase("   ", "100% Pure", "100x Pure", "Under_score", "UnderXscore", "O'Brien & Sons", "Café Ünïcode", "Cafe Plain")]
    public async Task GetAllVendorsShouldFilterByEmailLiterally(string email, params string[] expectedNames)
    {
        try
        {
            await CreateFilterVendorsAsync();

            var vendors = await _vendorService.GetAllVendorsAsync(name: NAME_TOKEN, email: email, showHidden: true);

            vendors.Select(v => v.Name).Should().Equal(WithToken(expectedNames));
        }
        finally
        {
            await RemoveCreatedEntitiesAsync();
        }
    }

    [TestCase("ÜNÏCODE", EMAIL_DOMAIN)]
    [TestCase(NAME_TOKEN, "JOSÉ")]
    public async Task GetAllVendorsShouldNotFoldNonAsciiCaseUnderSqliteLike(string name, string email)
    {
        try
        {
            await CreateFilterVendorsAsync();

            var vendors = await _vendorService.GetAllVendorsAsync(name: name, email: email, showHidden: true);

            vendors.Should().BeEmpty();
        }
        finally
        {
            await RemoveCreatedEntitiesAsync();
        }
    }

    [Test]
    public async Task GetAllVendorsShouldSkipVendorsWithoutEmailWhenFilteringByEmail()
    {
        try
        {
            await CreateVendorAsync("WithEmail", displayOrder: 1);
            await CreateVendorAsync("WithoutEmail", null, displayOrder: 2);

            var filtered = await _vendorService.GetAllVendorsAsync(name: NAME_TOKEN, email: EMAIL_DOMAIN);
            var unfiltered = await _vendorService.GetAllVendorsAsync(name: NAME_TOKEN);

            filtered.Select(v => v.Name).Should().Equal(WithToken(["WithEmail"]));
            unfiltered.Select(v => v.Name).Should().Equal(WithToken(["WithEmail", "WithoutEmail"]));
        }
        finally
        {
            await RemoveCreatedEntitiesAsync();
        }
    }

    [TestCase(2, 2, 2)]
    [TestCase(3, 1, 3)]
    [TestCase(1, 3, 1)]
    [TestCase(100, 2, 2)]
    public async Task GetAllVendorsShouldReturnEmptyPageBeyondLastPage(int pageIndex, int pageSize, int expectedTotalPages)
    {
        try
        {
            await CreatePagingVendorsAsync();

            var vendors = await _vendorService.GetAllVendorsAsync(name: NAME_TOKEN, pageIndex: pageIndex, pageSize: pageSize);

            vendors.Should().BeEmpty();
            vendors.TotalCount.Should().Be(3);
            vendors.TotalPages.Should().Be(expectedTotalPages);
            vendors.PageIndex.Should().Be(pageIndex);
            vendors.HasPreviousPage.Should().BeTrue();
            vendors.HasNextPage.Should().BeFalse();
        }
        finally
        {
            await RemoveCreatedEntitiesAsync();
        }
    }

    [TestCase(0, "Page A", false, true)]
    [TestCase(1, "Page B", true, true)]
    [TestCase(2, "Page C", true, false)]
    public async Task GetAllVendorsShouldReturnOneVendorPerPageWhenPageSizeIsOne(int pageIndex, string expectedName, bool expectedHasPreviousPage, bool expectedHasNextPage)
    {
        try
        {
            await CreatePagingVendorsAsync();

            var vendors = await _vendorService.GetAllVendorsAsync(name: NAME_TOKEN, pageIndex: pageIndex, pageSize: 1);

            vendors.Select(v => v.Name).Should().Equal(WithToken([expectedName]));
            vendors.TotalCount.Should().Be(3);
            vendors.TotalPages.Should().Be(3);
            vendors.HasPreviousPage.Should().Be(expectedHasPreviousPage);
            vendors.HasNextPage.Should().Be(expectedHasNextPage);
        }
        finally
        {
            await RemoveCreatedEntitiesAsync();
        }
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(int.MinValue)]
    public async Task GetAllVendorsShouldTreatNonPositivePageSizeAsOne(int pageSize)
    {
        try
        {
            await CreatePagingVendorsAsync();

            var vendors = await _vendorService.GetAllVendorsAsync(name: NAME_TOKEN, pageSize: pageSize);

            vendors.Select(v => v.Name).Should().Equal(WithToken(["Page A"]));
            vendors.PageSize.Should().Be(1);
            vendors.TotalCount.Should().Be(3);
            vendors.TotalPages.Should().Be(3);
        }
        finally
        {
            await RemoveCreatedEntitiesAsync();
        }
    }

    [TestCase(false, "Visible")]
    [TestCase(true, "Visible", "Hidden")]
    public async Task GetAllVendorsShouldReturnInactiveVendorsOnlyWhenShowHidden(bool showHidden, params string[] expectedNames)
    {
        try
        {
            await CreateVendorAsync("Visible", displayOrder: 1);
            await CreateVendorAsync("Hidden", active: false, displayOrder: 2);

            var vendors = await _vendorService.GetAllVendorsAsync(name: NAME_TOKEN, showHidden: showHidden);

            vendors.Select(v => v.Name).Should().Equal(WithToken(expectedNames));
        }
        finally
        {
            await RemoveCreatedEntitiesAsync();
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task GetAllVendorsShouldExcludeDeletedVendors(bool showHidden)
    {
        try
        {
            await CreateVendorAsync("Kept", displayOrder: 1);
            await CreateVendorAsync("Deleted", deleted: true, displayOrder: 2);
            await CreateVendorAsync("DeletedInactive", active: false, deleted: true, displayOrder: 3);

            var vendors = await _vendorService.GetAllVendorsAsync(name: NAME_TOKEN, showHidden: showHidden);

            vendors.Select(v => v.Name).Should().Equal(WithToken(["Kept"]));
            vendors.TotalCount.Should().Be(1);
        }
        finally
        {
            await RemoveCreatedEntitiesAsync();
        }
    }

    [Test]
    public async Task GetAllVendorsShouldBreakDisplayOrderTiesByNameThenEmail()
    {
        try
        {
            await CreateVendorAsync("Tie B", $"a{EMAIL_DOMAIN}", displayOrder: 1);
            await CreateVendorAsync("Tie A", $"z{EMAIL_DOMAIN}", displayOrder: 1);
            await CreateVendorAsync("Tie A", $"m{EMAIL_DOMAIN}", displayOrder: 1);
            await CreateVendorAsync("Last", $"b{EMAIL_DOMAIN}", displayOrder: 2);
            await CreateVendorAsync("First", $"q{EMAIL_DOMAIN}");

            var vendors = await _vendorService.GetAllVendorsAsync(name: NAME_TOKEN);

            vendors.Select(v => v.Email).Should().Equal($"q{EMAIL_DOMAIN}", $"m{EMAIL_DOMAIN}", $"z{EMAIL_DOMAIN}", $"a{EMAIL_DOMAIN}", $"b{EMAIL_DOMAIN}");
        }
        finally
        {
            await RemoveCreatedEntitiesAsync();
        }
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(int.MaxValue)]
    public async Task GetVendorByIdShouldReturnNullForMissingId(int vendorId)
    {
        var vendor = await _vendorService.GetVendorByIdAsync(vendorId);

        vendor.Should().BeNull();
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(int.MaxValue)]
    public async Task GetVendorByProductIdShouldReturnNullForMissingProduct(int productId)
    {
        var vendor = await _vendorService.GetVendorByProductIdAsync(productId);

        vendor.Should().BeNull();
    }

    [TestCase(0)]
    [TestCase(int.MaxValue)]
    public async Task GetVendorByProductIdShouldReturnNullWhenProductHasNoVendor(int productVendorId)
    {
        try
        {
            var product = await CreateProductAsync(productVendorId);

            var vendor = await _vendorService.GetVendorByProductIdAsync(product.Id);

            vendor.Should().BeNull();
        }
        finally
        {
            await RemoveCreatedEntitiesAsync();
        }
    }

    [Test]
    public async Task GetVendorByProductIdShouldReturnVendorLinkedToEachProduct()
    {
        try
        {
            var first = await CreateVendorAsync("First");
            var second = await CreateVendorAsync("Second");
            var firstProduct = await CreateProductAsync(first.Id);
            var secondProduct = await CreateProductAsync(second.Id);

            var firstVendor = await _vendorService.GetVendorByProductIdAsync(firstProduct.Id);
            var secondVendor = await _vendorService.GetVendorByProductIdAsync(secondProduct.Id);

            firstVendor.Should().NotBeNull();
            secondVendor.Should().NotBeNull();
            firstVendor.Id.Should().Be(first.Id);
            secondVendor.Id.Should().Be(second.Id);
            firstVendor.Id.Should().NotBe(secondVendor.Id);
        }
        finally
        {
            await RemoveCreatedEntitiesAsync();
        }
    }

    [Test]
    public void FormatVendorNoteTextShouldThrowForNullVendorNote()
    {
        var exception = Assert.Throws<ArgumentNullException>(() => _vendorService.FormatVendorNoteText(null));

        exception.ParamName.Should().Be("vendorNote");
    }

    [TestCase(null, "")]
    [TestCase("", "")]
    [TestCase(" ", " ")]
    [TestCase("<b>Tom & \"Jerry\"</b>", "&lt;b&gt;Tom &amp; &quot;Jerry&quot;&lt;/b&gt;")]
    [TestCase("<script>alert('x')</script>", "&lt;script&gt;alert(&#39;x&#39;)&lt;/script&gt;")]
    [TestCase("a\r\nb", "a<br />b")]
    [TestCase("a\rb", "a<br />b")]
    [TestCase("a\nb", "a<br />b")]
    [TestCase("a\n\r\nb", "a<br /><br />b")]
    [TestCase("a\tb", "a&nbsp;&nbsp;b")]
    [TestCase("a   b", "a&nbsp;&nbsp; b")]
    [TestCase("Café ß", "Caf&#233; &#223;")]
    [TestCase("Привет", "Привет")]
    [TestCase("😀", "&#128512;")]
    public void FormatVendorNoteTextShouldEncodeHtmlAndConvertLineBreaks(string note, string expected)
    {
        var text = _vendorService.FormatVendorNoteText(new VendorNote { Note = note });

        text.Should().Be(expected);
    }

    [Test]
    public void InsertVendorShouldThrowForNullVendor()
    {
        Assert.ThrowsAsync<ArgumentNullException>(() => _vendorService.InsertVendorAsync(null));
    }

    [Test]
    public void UpdateVendorShouldThrowForNullVendor()
    {
        Assert.ThrowsAsync<ArgumentNullException>(() => _vendorService.UpdateVendorAsync(null));
    }

    [Test]
    public void DeleteVendorShouldThrowForNullVendor()
    {
        Assert.ThrowsAsync<ArgumentNullException>(() => _vendorService.DeleteVendorAsync(null));
    }

    [Test]
    public async Task DeleteVendorShouldMarkVendorDeletedAndHideIt()
    {
        try
        {
            var vendor = await CreateVendorAsync("ToDelete");
            var product = await CreateProductAsync(vendor.Id);
            var customer = await CreateCustomerAsync(vendor.Id);
            var cached = await _vendorService.GetVendorByIdAsync(vendor.Id);
            cached.Deleted.Should().BeFalse();

            await _vendorService.DeleteVendorAsync(vendor);

            vendor.Deleted.Should().BeTrue();
            var stored = await _vendorService.GetVendorByIdAsync(vendor.Id);
            stored.Should().NotBeNull();
            stored.Deleted.Should().BeTrue();
            (await _vendorService.GetAllVendorsAsync(name: NAME_TOKEN, showHidden: true)).Should().BeEmpty();
            (await _vendorService.GetVendorsByProductIdsAsync([product.Id])).Should().BeEmpty();
            (await _vendorService.GetVendorsByCustomerIdsAsync([customer.Id])).Should().BeEmpty();
        }
        finally
        {
            await RemoveCreatedEntitiesAsync();
        }
    }

    [Test]
    public async Task UpdateVendorShouldRefreshCachedVendor()
    {
        try
        {
            var vendor = await CreateVendorAsync("Original");
            var product = await CreateProductAsync(vendor.Id);
            var cached = await _vendorService.GetVendorByIdAsync(vendor.Id);
            cached.Name.Should().Be($"{NAME_TOKEN} Original");

            vendor.Name = $"{NAME_TOKEN} Renamed";
            vendor.Active = false;
            await _vendorService.UpdateVendorAsync(vendor);

            var reloaded = await _vendorService.GetVendorByIdAsync(vendor.Id);
            reloaded.Name.Should().Be($"{NAME_TOKEN} Renamed");
            reloaded.Active.Should().BeFalse();
            (await _vendorService.GetVendorsByProductIdsAsync([product.Id])).Should().BeEmpty();
        }
        finally
        {
            await RemoveCreatedEntitiesAsync();
        }
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(int.MaxValue)]
    public async Task GetVendorNoteByIdShouldReturnNullForMissingId(int vendorNoteId)
    {
        var vendorNote = await _vendorService.GetVendorNoteByIdAsync(vendorNoteId);

        vendorNote.Should().BeNull();
    }

    [Test]
    public async Task GetVendorNotesByVendorShouldReturnEmptyForVendorWithoutNotes()
    {
        try
        {
            var vendor = await CreateVendorAsync("NoNotes");

            var vendorNotes = await _vendorService.GetVendorNotesByVendorAsync(vendor.Id);

            vendorNotes.Should().BeEmpty();
            vendorNotes.TotalCount.Should().Be(0);
            vendorNotes.TotalPages.Should().Be(0);
        }
        finally
        {
            await RemoveCreatedEntitiesAsync();
        }
    }

    [Test]
    public async Task GetVendorNotesByVendorShouldOrderByCreationDateThenId()
    {
        try
        {
            var vendor = await CreateVendorAsync("Notes");
            var otherVendor = await CreateVendorAsync("OtherNotes");
            var earlier = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var later = earlier.AddHours(1);
            var laterFirst = await CreateVendorNoteAsync(vendor.Id, "later first", later);
            var earlierFirst = await CreateVendorNoteAsync(vendor.Id, "earlier first", earlier);
            var earlierSecond = await CreateVendorNoteAsync(vendor.Id, "earlier second", earlier);
            await CreateVendorNoteAsync(otherVendor.Id, "other vendor", earlier);
            var laterSecond = await CreateVendorNoteAsync(vendor.Id, "later second", later);

            var vendorNotes = await _vendorService.GetVendorNotesByVendorAsync(vendor.Id);
            var secondPage = await _vendorService.GetVendorNotesByVendorAsync(vendor.Id, 1, 2);

            vendorNotes.Select(n => n.Id).Should().Equal(earlierFirst.Id, earlierSecond.Id, laterFirst.Id, laterSecond.Id);
            secondPage.Select(n => n.Id).Should().Equal(laterFirst.Id, laterSecond.Id);
            secondPage.TotalCount.Should().Be(4);
        }
        finally
        {
            await RemoveCreatedEntitiesAsync();
        }
    }

    [Test]
    public void InsertVendorNoteShouldThrowForNullVendorNote()
    {
        Assert.ThrowsAsync<ArgumentNullException>(() => _vendorService.InsertVendorNoteAsync(null));
    }

    [Test]
    public void DeleteVendorNoteShouldThrowForNullVendorNote()
    {
        Assert.ThrowsAsync<ArgumentNullException>(() => _vendorService.DeleteVendorNoteAsync(null));
    }
}