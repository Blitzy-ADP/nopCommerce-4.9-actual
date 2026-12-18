using System.Text;
using FluentAssertions;
using LinqToDB.Data;
using Nop.Core;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Gdpr;
using Nop.Data;
using Nop.Web.Models.Install;
using NUnit.Framework;

namespace Nop.Tests.Nop.Data.Tests;

[TestFixture]
public class NopDataProviderTests : BaseNopTest
{
    [TearDown]
    public async Task TearDown()
    {
        try
        {
            var dataProvider = GetService<INopDataProvider>();
            await dataProvider.TruncateAsync<GdprConsent>(true);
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
    public void CanCreateForeignKeyName(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var dataProvider = GetService<INopDataProvider>();

        var foreignTable = "foreignTable";
        var foreignColumn = "foreignColumn";
        var primaryTable = "primaryTable";
        var primaryColumn = "primaryColumn";

        var foreignKeyName =
            dataProvider.CreateForeignKeyName(foreignTable, foreignColumn, primaryTable, primaryColumn);

        switch (type)
        {

            case DataProviderType.SqlServer:
            case DataProviderType.PostgreSQL:
                foreignKeyName.Should()
                    .Be($"FK_{foreignTable}_{foreignColumn}_{primaryTable}_{primaryColumn}");
                break;

            case DataProviderType.MySql:
            case DataProviderType.Unknown:
                foreignKeyName.Should()
                    .Be("FK_" + HashHelper.CreateHash(Encoding.UTF8.GetBytes($"{foreignTable}_{foreignColumn}_{primaryTable}_{primaryColumn}"), "SHA1"));
                break;
        }
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public void CanGetIndexName(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var dataProvider = GetService<INopDataProvider>();

        var targetTable = "targetTable";
        var targetColumn = "targetColumn";

        var indexName = dataProvider.GetIndexName(targetTable, targetColumn);

        switch (type)
        {

            case DataProviderType.SqlServer:
            case DataProviderType.PostgreSQL:
                indexName.Should()
                    .Be($"IX_{targetTable}_{targetColumn}");
                break;

            case DataProviderType.MySql:
            case DataProviderType.Unknown:
                indexName.Should()
                    .Be("IX_" + HashHelper.CreateHash(Encoding.UTF8.GetBytes($"{targetTable}_{targetColumn}"), "SHA1"));
                break;
        }
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task CanCreateTempDataStorage(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var dataProvider = GetService<INopDataProvider>();
        var productRepository = GetService<IRepository<Product>>();

        var tableName = "TestTempDataTable".ToLower();

        await using var data = await dataProvider.CreateTempDataStorageAsync(tableName,
            productRepository.Table.Select(p => new { p.Name, p.Id, p.Deleted }));

        data.Count().Should().Be(productRepository.GetAll(query => query).Count);

        var rez = await dataProvider.QueryAsync<object>($"select * from {tableName}");

        rez.Count.Should().Be(data.Count());
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task CanInsertEntity(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var dataProvider = GetService<INopDataProvider>();

        var gdprConsent = new GdprConsent { DisplayOrder = 10, Message = "Test message 1" };
        await dataProvider.TruncateAsync<GdprConsent>();
        dataProvider.GetTable<GdprConsent>().Count().Should().Be(0);
        dataProvider.InsertEntity(gdprConsent);
        dataProvider.GetTable<GdprConsent>().Count().Should().Be(1);
        await dataProvider.TruncateAsync<GdprConsent>();
        dataProvider.GetTable<GdprConsent>().Count().Should().Be(0);
        await dataProvider.InsertEntityAsync(gdprConsent);
        dataProvider.GetTable<GdprConsent>().Count().Should().Be(1);
        await dataProvider.TruncateAsync<GdprConsent>();
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task CanUpdateEntity(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var dataProvider = GetService<INopDataProvider>();

        var gdprConsent = new GdprConsent { DisplayOrder = 10, Message = "Test message 1" };
        await dataProvider.TruncateAsync<GdprConsent>();
        dataProvider.GetTable<GdprConsent>().Count().Should().Be(0);
        dataProvider.InsertEntity(gdprConsent);
        await dataProvider.UpdateEntityAsync(new GdprConsent
        {
            Id = gdprConsent.Id,
            Message = "Updated test tax category"
        });
        var updatedGdprConsent = dataProvider.GetTable<GdprConsent>().FirstOrDefault(tc => tc.Id == gdprConsent.Id);
        await dataProvider.TruncateAsync<GdprConsent>();

        gdprConsent.Id.Should().BeGreaterThan(0);
        updatedGdprConsent?.Message.Should().NotBeEquivalentTo(gdprConsent.Message);
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task CanUpdateEntities(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var dataProvider = GetService<INopDataProvider>();

        var gdprConsent = new GdprConsent { DisplayOrder = 10, Message = "Test message 1" };
        await dataProvider.TruncateAsync<GdprConsent>();
        dataProvider.GetTable<GdprConsent>().Count().Should().Be(0);
        dataProvider.InsertEntity(gdprConsent);
        await dataProvider.UpdateEntitiesAsync(new[]
        {
            new GdprConsent
            {
                Id = gdprConsent.Id,
                Message = "Updated test tax category"
            }
        });
        var updatedGdprConsent = dataProvider.GetTable<GdprConsent>().FirstOrDefault(tc => tc.Id == gdprConsent.Id);
        await dataProvider.TruncateAsync<GdprConsent>();

        gdprConsent.Id.Should().BeGreaterThan(0);
        updatedGdprConsent?.Message.Should().NotBeEquivalentTo(gdprConsent.Message);
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task CanDeleteEntity(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var dataProvider = GetService<INopDataProvider>();

        var gdprConsent = new GdprConsent { DisplayOrder = 10, Message = "Test message 1" };
        await dataProvider.TruncateAsync<GdprConsent>();
        dataProvider.GetTable<GdprConsent>().Count().Should().Be(0);
        dataProvider.InsertEntity(gdprConsent);
        dataProvider.GetTable<GdprConsent>().Count().Should().Be(1);
        await dataProvider.DeleteEntityAsync(gdprConsent);
        dataProvider.GetTable<GdprConsent>().Count().Should().Be(0);
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task CanBulkDeleteEntities(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var dataProvider = GetService<INopDataProvider>();

        var gdprConsent = new GdprConsent { DisplayOrder = 10, Message = "Test message 1" };
        await dataProvider.TruncateAsync<GdprConsent>();
        dataProvider.GetTable<GdprConsent>().Count().Should().Be(0);
        dataProvider.InsertEntity(gdprConsent);
        dataProvider.GetTable<GdprConsent>().Count().Should().Be(1);
        await dataProvider.BulkDeleteEntitiesAsync(new List<GdprConsent> { gdprConsent });
        dataProvider.GetTable<GdprConsent>().Count().Should().Be(0);
        dataProvider.InsertEntity(gdprConsent);
        dataProvider.GetTable<GdprConsent>().Count().Should().Be(1);
        await dataProvider.BulkDeleteEntitiesAsync<GdprConsent>(_ => true);
        dataProvider.GetTable<GdprConsent>().Count().Should().Be(0);
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task CanBulkInsertEntities(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var dataProvider = GetService<INopDataProvider>();

        var gdprConsent = new GdprConsent { DisplayOrder = 10, Message = "Test message 1" };

        await dataProvider.TruncateAsync<GdprConsent>();
        dataProvider.GetTable<GdprConsent>().Count().Should().Be(0);
        await dataProvider.BulkInsertEntitiesAsync(new[] { gdprConsent });
        dataProvider.GetTable<GdprConsent>().Count().Should().Be(1);
        await dataProvider.TruncateAsync<GdprConsent>();
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task CanGetTable(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var dataProvider = GetService<INopDataProvider>();

        var gdprConsent = new GdprConsent { DisplayOrder = 10, Message = "Test message 1" };
        await dataProvider.TruncateAsync<GdprConsent>();
        dataProvider.GetTable<GdprConsent>().Count().Should().Be(0);
        dataProvider.InsertEntity(gdprConsent);
        dataProvider.GetTable<GdprConsent>().Count().Should().Be(1);
        await dataProvider.DeleteEntityAsync(gdprConsent);
        dataProvider.GetTable<GdprConsent>().Count().Should().Be(0);
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task CanGetTableIdentAsync(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var dataProvider = GetService<INopDataProvider>();

        var gdprConsent = new GdprConsent { DisplayOrder = 10, Message = "Test message 1" };
        await dataProvider.TruncateAsync<GdprConsent>(true);
        dataProvider.GetTable<GdprConsent>().Count().Should().Be(0);
        var nextId = await dataProvider.GetTableIdentAsync<GdprConsent>();

        nextId.Should().Be(type == DataProviderType.Unknown ? 0 : 1);

        dataProvider.InsertEntity(gdprConsent);

        nextId = await dataProvider.GetTableIdentAsync<GdprConsent>();
        if (type == DataProviderType.SqlServer || type == DataProviderType.Unknown)
            nextId.Should().Be(1);
        else
            nextId.Should().Be(2);

        dataProvider.InsertEntity(gdprConsent);

        nextId = await dataProvider.GetTableIdentAsync<GdprConsent>();

        if (type == DataProviderType.SqlServer || type == DataProviderType.Unknown)
            nextId.Should().Be(2);
        else
            nextId.Should().Be(3);

        await dataProvider.TruncateAsync<GdprConsent>(true);
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public void CanBuildConnectionString(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var dataProvider = GetService<INopDataProvider>();

        var connStr = dataProvider.BuildConnectionString(new InstallModel
        {
            DatabaseName = "test_db",
            ServerName = "127.0.0.1",
            IntegratedSecurity = false,
            Username = "test",
            Password = "passwd"
        });

        switch (type)
        {
            case DataProviderType.Unknown:
                connStr.Should()
                    .Be(@$"Data Source={CommonHelper.DefaultFileProvider.MapPath($"~/App_Data/")}test_db.sqlite;Mode=ReadWrite;Cache=Shared;Password=passwd");
                break;
            case DataProviderType.SqlServer:
                connStr.Should()
                    .Be(@"Data Source=127.0.0.1;Initial Catalog=test_db;Integrated Security=False;Persist Security Info=False;User ID=test;Password=passwd;Trust Server Certificate=True");
                break;
            case DataProviderType.MySql:
                connStr.Should()
                    .Be(@"Server=127.0.0.1;User ID=test;Password=passwd;Database=test_db;Allow User Variables=True");
                break;
            case DataProviderType.PostgreSQL:
                connStr.Should()
                    .Be(@"Host=127.0.0.1;Database=test_db;Username=test;Password=passwd");
                break;
        }

        Assert.Throws<ArgumentNullException>(() => dataProvider.BuildConnectionString(null));

        if (type == DataProviderType.SqlServer)
            return;

        Assert.Throws<NopException>(() => dataProvider.BuildConnectionString(new InstallModel()
        {
            IntegratedSecurity = true
        }));
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task CanSetTableIdent(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var dataProvider = GetService<INopDataProvider>();

        await dataProvider.TruncateAsync<GdprConsent>(true);
        dataProvider.GetTable<GdprConsent>().Count().Should().Be(0);
        var nextId = await dataProvider.GetTableIdentAsync<GdprConsent>();

        nextId.Should().Be(type == DataProviderType.Unknown ? 0 : 1);

        await dataProvider.SetTableIdentAsync<GdprConsent>(10);
        nextId = await dataProvider.GetTableIdentAsync<GdprConsent>();

        nextId.Should().Be(10);
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task CanExecuteNonQuery(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var dataProvider = GetService<INopDataProvider>();

        if (type != DataProviderType.PostgreSQL)
        {
            var rez = await dataProvider.ExecuteNonQueryAsync("select * from Product");
            rez.Should().Be(-1);

            rez = await dataProvider.ExecuteNonQueryAsync(
                "insert into GdprConsent(Message, IsRequired, RequiredMessage, DisplayDuringRegistration, DisplayOnCustomerInfoPage, DisplayOrder) values('test value', 0,'',0,0,1)");
            rez.Should().Be(1);

            rez = await dataProvider.ExecuteNonQueryAsync("delete from GdprConsent where Id=0");
            rez.Should().Be(0);
        }
        else
        {
            var rez = await dataProvider.ExecuteNonQueryAsync("select * from \"Product\"");
            rez.Should().Be(-1);

            rez = await dataProvider.ExecuteNonQueryAsync(
                "insert into \"GdprConsent\"(\"Message\", \"IsRequired\", \"RequiredMessage\", \"DisplayDuringRegistration\", \"DisplayOnCustomerInfoPage\", \"DisplayOrder\") values('test value', false,'',false,false,1)");
            rez.Should().Be(1);

            rez = await dataProvider.ExecuteNonQueryAsync("delete from \"GdprConsent\" where \"Id\"=0");
            rez.Should().Be(0);
        }

        await dataProvider.TruncateAsync<GdprConsent>();
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task CanQuery(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var dataProvider = GetService<INopDataProvider>();

        if (type != DataProviderType.PostgreSQL)
        {
            var rez = await dataProvider.QueryAsync<Product>("select * from Product");
            rez.Count.Should().BeGreaterThan(40);
        }
        else
        {
            var rez = await dataProvider.QueryAsync<Product>("select * from \"Product\"");
            rez.Count.Should().BeGreaterThan(40);
        }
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

        var dataProvider = GetService<INopDataProvider>();

        await dataProvider.TruncateAsync<GdprConsent>();
        dataProvider.InsertEntity(new GdprConsent { DisplayOrder = 10, Message = "Test message 1" });
        dataProvider.GetTable<GdprConsent>().Count().Should().Be(1);
        await dataProvider.TruncateAsync<GdprConsent>();
        dataProvider.GetTable<GdprConsent>().Count().Should().Be(0);
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    public async Task CanGetTableIdentWithoutSequenceRow(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var dataProvider = GetService<INopDataProvider>();

        try
        {
            await ResetGdprConsentAsync(dataProvider);
            (await DeleteGdprConsentSequenceAsync(dataProvider)).Should().Be(1);

            var nextId = await dataProvider.GetTableIdentAsync<GdprConsent>();

            nextId.Should().Be(1);
        }
        finally
        {
            await ResetGdprConsentAsync(dataProvider);
        }
    }

    [Test]
    [TestCase(DataProviderType.Unknown, 0)]
    [TestCase(DataProviderType.Unknown, 10)]
    [TestCase(DataProviderType.Unknown, int.MaxValue - 1)]
    public async Task CanInsertAfterSetTableIdent(DataProviderType type, int ident)
    {
        if (!SetDataProviderType(type))
            return;

        var dataProvider = GetService<INopDataProvider>();

        try
        {
            await ResetGdprConsentAsync(dataProvider);
            await dataProvider.SetTableIdentAsync<GdprConsent>(ident);

            var gdprConsent = await InsertGdprConsentAsync(dataProvider);

            gdprConsent.Id.Should().Be(ident + 1);
            (await dataProvider.GetTableIdentAsync<GdprConsent>()).Should().Be(ident + 1);
        }
        finally
        {
            await ResetGdprConsentAsync(dataProvider);
        }
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    public async Task CanSetTableIdentWithoutSequenceRow(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var dataProvider = GetService<INopDataProvider>();

        try
        {
            await ResetGdprConsentAsync(dataProvider);
            (await DeleteGdprConsentSequenceAsync(dataProvider)).Should().Be(1);

            await dataProvider.Invoking(p => p.SetTableIdentAsync<GdprConsent>(50)).Should().NotThrowAsync();

            (await dataProvider.QueryAsync<int>("select count(*) from sqlite_sequence where name = 'GdprConsent'")).Should().Equal(0);
            (await dataProvider.GetTableIdentAsync<GdprConsent>()).Should().Be(1);
            (await InsertGdprConsentAsync(dataProvider)).Id.Should().Be(1);
        }
        finally
        {
            await ResetGdprConsentAsync(dataProvider);
        }
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    public async Task CanSetTableIdentBelowMaxId(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var dataProvider = GetService<INopDataProvider>();

        try
        {
            await ResetGdprConsentAsync(dataProvider);
            var ids = new List<int>();
            for (var i = 0; i < 3; i++)
                ids.Add((await InsertGdprConsentAsync(dataProvider)).Id);

            ids.Should().Equal(1, 2, 3);

            await dataProvider.SetTableIdentAsync<GdprConsent>(1);
            (await dataProvider.GetTableIdentAsync<GdprConsent>()).Should().Be(1);

            var gdprConsent = await InsertGdprConsentAsync(dataProvider);

            gdprConsent.Id.Should().Be(4);
            (await dataProvider.GetTableIdentAsync<GdprConsent>()).Should().Be(4);
        }
        finally
        {
            await ResetGdprConsentAsync(dataProvider);
        }
    }

    [Test]
    [TestCase(DataProviderType.Unknown, false, 2, 3)]
    [TestCase(DataProviderType.Unknown, true, 0, 1)]
    public async Task CanTruncateWithIdentityOption(DataProviderType type, bool resetIdentity, int expectedIdent, int expectedNextId)
    {
        if (!SetDataProviderType(type))
            return;

        var dataProvider = GetService<INopDataProvider>();

        try
        {
            await ResetGdprConsentAsync(dataProvider);
            await InsertGdprConsentAsync(dataProvider);
            await InsertGdprConsentAsync(dataProvider);

            await dataProvider.TruncateAsync<GdprConsent>(resetIdentity);

            dataProvider.GetTable<GdprConsent>().Count().Should().Be(0);
            (await dataProvider.GetTableIdentAsync<GdprConsent>()).Should().Be(expectedIdent);
            (await InsertGdprConsentAsync(dataProvider)).Id.Should().Be(expectedNextId);
        }
        finally
        {
            await ResetGdprConsentAsync(dataProvider);
        }
    }

    [Test]
    [TestCase(DataProviderType.Unknown, "O'Brien")]
    [TestCase(DataProviderType.SqlServer, "O'Brien")]
    [TestCase(DataProviderType.MySql, "O'Brien")]
    [TestCase(DataProviderType.PostgreSQL, "O'Brien")]
    [TestCase(DataProviderType.Unknown, "say \"hi\"")]
    [TestCase(DataProviderType.SqlServer, "say \"hi\"")]
    [TestCase(DataProviderType.MySql, "say \"hi\"")]
    [TestCase(DataProviderType.PostgreSQL, "say \"hi\"")]
    [TestCase(DataProviderType.Unknown, "C:\\temp\\")]
    [TestCase(DataProviderType.SqlServer, "C:\\temp\\")]
    [TestCase(DataProviderType.MySql, "C:\\temp\\")]
    [TestCase(DataProviderType.PostgreSQL, "C:\\temp\\")]
    [TestCase(DataProviderType.Unknown, "Zürich ✓ 日本")]
    [TestCase(DataProviderType.SqlServer, "Zürich ✓ 日本")]
    [TestCase(DataProviderType.MySql, "Zürich ✓ 日本")]
    [TestCase(DataProviderType.PostgreSQL, "Zürich ✓ 日本")]
    [TestCase(DataProviderType.Unknown, "")]
    [TestCase(DataProviderType.SqlServer, "")]
    [TestCase(DataProviderType.MySql, "")]
    [TestCase(DataProviderType.PostgreSQL, "")]
    public async Task CanRoundTripStringParameter(DataProviderType type, string message)
    {
        if (!SetDataProviderType(type))
            return;

        var dataProvider = GetService<INopDataProvider>();

        var (insertSql, selectSql) = type == DataProviderType.PostgreSQL
            ? ("insert into \"GdprConsent\"(\"Message\", \"IsRequired\", \"RequiredMessage\", \"DisplayDuringRegistration\", \"DisplayOnCustomerInfoPage\", \"DisplayOrder\") values(@message, false, '', false, false, 1)",
                "select \"Message\" from \"GdprConsent\" where \"Message\" = @message")
            : ("insert into GdprConsent(Message, IsRequired, RequiredMessage, DisplayDuringRegistration, DisplayOnCustomerInfoPage, DisplayOrder) values(@message, 0, '', 0, 0, 1)",
                "select Message from GdprConsent where Message = @message");

        try
        {
            await ResetGdprConsentAsync(dataProvider);

            var rez = await dataProvider.ExecuteNonQueryAsync(insertSql, new DataParameter("message", message));
            rez.Should().Be(1);

            var messages = await dataProvider.QueryAsync<string>(selectSql, new DataParameter("message", message));

            messages.Should().Equal(message);
            dataProvider.GetTable<GdprConsent>().Select(c => c.Message).ToList().Should().Equal(message);
        }
        finally
        {
            await ResetGdprConsentAsync(dataProvider);
        }
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task CanBulkInsertEmptyEntityList(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var dataProvider = GetService<INopDataProvider>();

        try
        {
            await ResetGdprConsentAsync(dataProvider);
            var gdprConsent = await InsertGdprConsentAsync(dataProvider);

            dataProvider.BulkInsertEntities(new List<GdprConsent>());
            await dataProvider.BulkInsertEntitiesAsync(new List<GdprConsent>());

            dataProvider.GetTable<GdprConsent>().ToList().Should().ContainSingle().Which.Should().BeEquivalentTo(gdprConsent);
        }
        finally
        {
            await ResetGdprConsentAsync(dataProvider);
        }
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task CanUpdateEmptyEntityList(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var dataProvider = GetService<INopDataProvider>();

        try
        {
            await ResetGdprConsentAsync(dataProvider);
            var gdprConsent = await InsertGdprConsentAsync(dataProvider);

            dataProvider.UpdateEntities(new List<GdprConsent>());
            await dataProvider.UpdateEntitiesAsync(new List<GdprConsent>());

            dataProvider.GetTable<GdprConsent>().ToList().Should().ContainSingle().Which.Should().BeEquivalentTo(gdprConsent);
        }
        finally
        {
            await ResetGdprConsentAsync(dataProvider);
        }
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task CanBulkDeleteEmptyEntityList(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var dataProvider = GetService<INopDataProvider>();

        try
        {
            await ResetGdprConsentAsync(dataProvider);
            var gdprConsent = await InsertGdprConsentAsync(dataProvider);

            dataProvider.BulkDeleteEntities(new List<GdprConsent>());
            await dataProvider.BulkDeleteEntitiesAsync(new List<GdprConsent>());

            dataProvider.GetTable<GdprConsent>().ToList().Should().ContainSingle().Which.Should().BeEquivalentTo(gdprConsent);
        }
        finally
        {
            await ResetGdprConsentAsync(dataProvider);
        }
    }

    [Test]
    [TestCase(DataProviderType.Unknown)]
    [TestCase(DataProviderType.SqlServer)]
    [TestCase(DataProviderType.MySql)]
    [TestCase(DataProviderType.PostgreSQL)]
    public async Task CanBulkDeleteEntitiesMatchingNothing(DataProviderType type)
    {
        if (!SetDataProviderType(type))
            return;

        var dataProvider = GetService<INopDataProvider>();

        try
        {
            await ResetGdprConsentAsync(dataProvider);
            var gdprConsent = await InsertGdprConsentAsync(dataProvider);

            (await dataProvider.BulkDeleteEntitiesAsync<GdprConsent>(c => c.Id != gdprConsent.Id)).Should().Be(0);
            dataProvider.BulkDeleteEntities<GdprConsent>(c => c.Id != gdprConsent.Id).Should().Be(0);

            dataProvider.GetTable<GdprConsent>().ToList().Should().ContainSingle().Which.Should().BeEquivalentTo(gdprConsent);
        }
        finally
        {
            await ResetGdprConsentAsync(dataProvider);
        }
    }

    private static Task<GdprConsent> InsertGdprConsentAsync(INopDataProvider dataProvider)
    {
        return dataProvider.InsertEntityAsync(new GdprConsent { DisplayOrder = 10, Message = "Test message 1" });
    }

    private static async Task ResetGdprConsentAsync(INopDataProvider dataProvider)
    {
        await dataProvider.TruncateAsync<GdprConsent>(true);
        await InsertGdprConsentAsync(dataProvider);
        await dataProvider.TruncateAsync<GdprConsent>(true);
    }

    private static Task<int> DeleteGdprConsentSequenceAsync(INopDataProvider dataProvider)
    {
        return dataProvider.ExecuteNonQueryAsync("delete from sqlite_sequence where name = 'GdprConsent'");
    }
}