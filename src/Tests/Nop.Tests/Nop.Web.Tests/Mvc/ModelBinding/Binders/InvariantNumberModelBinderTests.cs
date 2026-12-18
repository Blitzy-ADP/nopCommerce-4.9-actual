using System.Globalization;
using System.Numerics;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Primitives;
using Moq;
using Nop.Web.Framework.Mvc.ModelBinding.Binders;
using NUnit.Framework;

namespace Nop.Tests.Nop.Web.Tests.Mvc.ModelBinding.Binders;

[TestFixture]
public class InvariantNumberModelBinderTests
{
    private const string MODEL_NAME = "Price";

    [TestCase(typeof(decimal), "en-US")]
    [TestCase(typeof(decimal), "de-DE")]
    [TestCase(typeof(double), "en-US")]
    [TestCase(typeof(double), "de-DE")]
    [TestCase(typeof(float), "en-US")]
    [TestCase(typeof(float), "de-DE")]
    [TestCase(typeof(decimal?), "de-DE")]
    public async Task CanBindInvariantDecimalPointRegardlessOfCurrentCulture(Type modelType, string cultureName)
    {
        var bindingContext = await BindAsync(modelType, cultureName, "1.5");

        AssertBound(bindingContext, ToModelType(1.5, modelType));
        bindingContext.ModelState[MODEL_NAME].AttemptedValue.Should().Be("1.5");
    }

    [TestCase(typeof(decimal))]
    [TestCase(typeof(decimal?))]
    [TestCase(typeof(double))]
    [TestCase(typeof(int))]
    public async Task ShouldNotBindEmptyValue(Type modelType)
    {
        var bindingContext = await BindAsync(modelType, "en-US", string.Empty);

        bindingContext.Result.IsModelSet.Should().BeFalse();
        bindingContext.ModelState[MODEL_NAME].AttemptedValue.Should().BeEmpty();
        bindingContext.ModelState[MODEL_NAME].Errors.Should().BeEmpty();
    }

    [TestCase(typeof(decimal), " ")]
    [TestCase(typeof(double), "\t")]
    [TestCase(typeof(float), "   ")]
    [TestCase(typeof(int), " ")]
    [TestCase(typeof(long), "\t")]
    public async Task ShouldRejectWhitespaceValueForNonNullableType(Type modelType, string value)
    {
        var bindingContext = await BindAsync(modelType, "en-US", value);

        AssertRejected(bindingContext, $"The value '{value}' is invalid.");
    }

    [TestCase(typeof(decimal?))]
    [TestCase(typeof(int?))]
    public async Task ShouldBindWhitespaceValueToNullForNullableType(Type modelType)
    {
        var bindingContext = await BindAsync(modelType, "en-US", " ");

        bindingContext.Result.IsModelSet.Should().BeTrue();
        bindingContext.Result.Model.Should().BeNull();
        bindingContext.ModelState.ErrorCount.Should().Be(0);
    }

    [Test]
    public async Task ShouldLeaveModelStateUntouchedWhenValueIsMissing()
    {
        var bindingContext = await BindAsync(typeof(decimal), "en-US");

        bindingContext.Result.IsModelSet.Should().BeFalse();
        bindingContext.ModelState.Count.Should().Be(0);
    }

    [TestCase(typeof(decimal), "+1.5", 1.5)]
    [TestCase(typeof(decimal), "-1.5", -1.5)]
    [TestCase(typeof(decimal), "1e3", 1000d)]
    [TestCase(typeof(decimal), " 1.5 ", 1.5)]
    [TestCase(typeof(double), "+1.5", 1.5)]
    [TestCase(typeof(double), "-1.5", -1.5)]
    [TestCase(typeof(double), "1e3", 1000d)]
    [TestCase(typeof(double), " 1.5 ", 1.5)]
    [TestCase(typeof(float), "+1.5", 1.5)]
    [TestCase(typeof(float), "-1.5", -1.5)]
    [TestCase(typeof(float), "1e3", 1000d)]
    [TestCase(typeof(float), " 1.5 ", 1.5)]
    public async Task CanBindValueAllowedByFloatNumberStyles(Type modelType, string value, double expected)
    {
        var bindingContext = await BindAsync(modelType, "de-DE", value);

        AssertBound(bindingContext, ToModelType(expected, modelType));
    }

    [TestCase(typeof(decimal))]
    [TestCase(typeof(double))]
    public async Task CanBindKendoNumericSlashAsDecimalPoint(Type modelType)
    {
        var bindingContext = await BindAsync(modelType, "de-DE", "1/5");

        AssertBound(bindingContext, ToModelType(1.5, modelType));
        bindingContext.ModelState[MODEL_NAME].AttemptedValue.Should().Be("1/5");
    }

    [TestCase(typeof(decimal))]
    [TestCase(typeof(double))]
    [TestCase(typeof(float))]
    public async Task CanBindGroupSeparatorThroughCurrentCultureFallback(Type modelType)
    {
        var bindingContext = await BindAsync(modelType, "en-US", "1,234.5");

        AssertBound(bindingContext, ToModelType(1234.5, modelType));
    }

    [TestCase(typeof(decimal), "1,5", 1.5)]
    [TestCase(typeof(double), "1,5", 1.5)]
    [TestCase(typeof(decimal), "1.234,5", 1234.5)]
    public async Task CanBindGermanNumberThroughCurrentCultureFallback(Type modelType, string value, double expected)
    {
        var bindingContext = await BindAsync(modelType, "de-DE", value);

        AssertBound(bindingContext, ToModelType(expected, modelType));
    }

    [TestCase(typeof(int), "+42", 42)]
    [TestCase(typeof(int), "-42", -42)]
    [TestCase(typeof(int), " 42 ", 42)]
    [TestCase(typeof(int), "2147483647", int.MaxValue)]
    [TestCase(typeof(int), "-2147483648", int.MinValue)]
    [TestCase(typeof(long), "-9223372036854775808", long.MinValue)]
    [TestCase(typeof(ulong), "18446744073709551615", ulong.MaxValue)]
    [TestCase(typeof(short), "-32768", short.MinValue)]
    [TestCase(typeof(ushort), "65535", ushort.MaxValue)]
    [TestCase(typeof(uint), "4294967295", uint.MaxValue)]
    [TestCase(typeof(sbyte), "-128", sbyte.MinValue)]
    [TestCase(typeof(byte), "255", byte.MaxValue)]
    [TestCase(typeof(int?), "7", 7)]
    public async Task CanBindValueAllowedByIntegerNumberStyles(Type modelType, string value, object expected)
    {
        var bindingContext = await BindAsync(modelType, "de-DE", value);

        AssertBound(bindingContext, expected);
    }

    [TestCase(typeof(int), "2147483648")]
    [TestCase(typeof(int), "-2147483649")]
    [TestCase(typeof(int), "1e3")]
    [TestCase(typeof(int), "1,234")]
    [TestCase(typeof(int), "1.5")]
    [TestCase(typeof(long), "9223372036854775808")]
    [TestCase(typeof(uint), "-1")]
    [TestCase(typeof(byte), "256")]
    public async Task ShouldRejectValueOutsideIntegerNumberStyles(Type modelType, string value)
    {
        var bindingContext = await BindAsync(modelType, "en-US", value);

        AssertRejected(bindingContext, $"The value '{value}' is not valid.");
    }

    [TestCase(typeof(decimal), "abc")]
    [TestCase(typeof(decimal?), "abc")]
    [TestCase(typeof(double), "abc")]
    [TestCase(typeof(float), "1.5abc")]
    [TestCase(typeof(int), "abc")]
    public async Task ShouldRejectNonNumericText(Type modelType, string value)
    {
        var bindingContext = await BindAsync(modelType, "en-US", value);

        AssertRejected(bindingContext, $"The value '{value}' is not valid.");
    }

    [TestCase(NumberStyles.Float, typeof(decimal), "abc")]
    [TestCase(NumberStyles.Float, typeof(decimal), "1,234.5")]
    [TestCase(NumberStyles.Integer, typeof(int), "1.5")]
    [TestCase(NumberStyles.Integer, typeof(int), "2147483648")]
    [TestCase(NumberStyles.Float, typeof(string), "1.5")]
    [TestCase(NumberStyles.Integer, typeof(bool), "1")]
    public async Task ShouldDelegateToGlobalizedBinderWhenInvariantParsingYieldsNoModel(NumberStyles styles, Type modelType, string value)
    {
        var globalizedBinder = new Mock<IModelBinder>();
        globalizedBinder.Setup(binder => binder.BindModelAsync(It.IsAny<ModelBindingContext>())).Returns(Task.CompletedTask);

        var bindingContext = await BindAsync(new InvariantNumberModelBinder(styles, globalizedBinder.Object), modelType, "en-US", value);

        globalizedBinder.Verify(binder => binder.BindModelAsync(bindingContext), Times.Once());
        bindingContext.Result.IsModelSet.Should().BeFalse();
        bindingContext.ModelState[MODEL_NAME].AttemptedValue.Should().Be(value);
    }

    [TestCase("1.5")]
    [TestCase("")]
    public async Task ShouldNotDelegateToGlobalizedBinderWhenInvariantParsingDecides(string value)
    {
        var globalizedBinder = new Mock<IModelBinder>();

        await BindAsync(new InvariantNumberModelBinder(NumberStyles.Float, globalizedBinder.Object), typeof(decimal), "de-DE", value);

        globalizedBinder.Verify(binder => binder.BindModelAsync(It.IsAny<ModelBindingContext>()), Times.Never());
    }

    [Test]
    public async Task CanBindBigIntegerBeyondUInt64Range()
    {
        var globalizedBinder = new Mock<IModelBinder>();

        var bindingContext = await BindAsync(new InvariantNumberModelBinder(NumberStyles.Integer, globalizedBinder.Object), typeof(BigInteger), "en-US", "18446744073709551616");

        AssertBound(bindingContext, new BigInteger(ulong.MaxValue) + BigInteger.One);
        globalizedBinder.Verify(binder => binder.BindModelAsync(It.IsAny<ModelBindingContext>()), Times.Never());
    }

    [Test]
    public async Task ShouldBindFirstOfMultiplePostedValues()
    {
        var bindingContext = await BindAsync(typeof(decimal), "en-US", "1.5", "abc");

        AssertBound(bindingContext, 1.5m);
    }

    [TestCase(typeof(int))]
    [TestCase(typeof(long))]
    [TestCase(typeof(short))]
    [TestCase(typeof(sbyte))]
    [TestCase(typeof(byte))]
    [TestCase(typeof(ulong))]
    [TestCase(typeof(ushort))]
    [TestCase(typeof(uint))]
    [TestCase(typeof(double))]
    [TestCase(typeof(decimal))]
    [TestCase(typeof(float))]
    [TestCase(typeof(int?))]
    [TestCase(typeof(decimal?))]
    [TestCase(typeof(double?))]
    public void ShouldProvideInvariantNumberModelBinderForSupportedType(Type modelType)
    {
        GetBinder(modelType).Should().BeOfType<InvariantNumberModelBinder>();
    }

    [TestCase(typeof(string))]
    [TestCase(typeof(bool))]
    [TestCase(typeof(bool?))]
    [TestCase(typeof(char))]
    [TestCase(typeof(DateTime))]
    [TestCase(typeof(Guid))]
    [TestCase(typeof(object))]
    [TestCase(typeof(Half))]
    [TestCase(typeof(Int128))]
    public void ShouldNotProvideBinderForUnsupportedType(Type modelType)
    {
        GetBinder(modelType).Should().BeNull();
    }

    [Test]
    public void ShouldThrowWhenProviderContextIsNull()
    {
        FluentActions.Invoking(() => new InvariantNumberModelBinderProvider().GetBinder(null)).Should().Throw<ArgumentNullException>().WithParameterName("context");
    }

    [Test]
    public void ShouldThrowWhenGlobalizedBinderIsNull()
    {
        FluentActions.Invoking(() => new InvariantNumberModelBinder(NumberStyles.Float, null)).Should().Throw<ArgumentNullException>().WithParameterName("globalizedBinder");
    }

    [Test]
    public async Task ShouldThrowWhenBindingContextIsNull()
    {
        var binder = new InvariantNumberModelBinder(NumberStyles.Float, Mock.Of<IModelBinder>());

        await FluentActions.Awaiting(() => binder.BindModelAsync(null)).Should().ThrowAsync<ArgumentNullException>().WithParameterName("bindingContext");
    }

    private static void AssertBound(ModelBindingContext bindingContext, object expected)
    {
        bindingContext.Result.IsModelSet.Should().BeTrue();
        bindingContext.Result.Model.Should().BeOfType(expected.GetType()).And.Be(expected);
        bindingContext.ModelState.ErrorCount.Should().Be(0);
    }

    private static void AssertRejected(ModelBindingContext bindingContext, string errorMessage)
    {
        bindingContext.Result.IsModelSet.Should().BeFalse();
        bindingContext.ModelState[MODEL_NAME].Errors.Should().ContainSingle().Which.ErrorMessage.Should().Be(errorMessage);
    }

    private static object ToModelType(double value, Type modelType)
    {
        return Convert.ChangeType(value, Nullable.GetUnderlyingType(modelType) ?? modelType, CultureInfo.InvariantCulture);
    }

    private static IModelBinder GetBinder(Type modelType)
    {
        var metadataProvider = new EmptyModelMetadataProvider();
        var services = new Mock<IServiceProvider>();
        services.Setup(provider => provider.GetService(typeof(ILoggerFactory))).Returns(NullLoggerFactory.Instance);
        var context = new ProviderContext(metadataProvider.GetMetadataForType(modelType), metadataProvider, services.Object);

        return new InvariantNumberModelBinderProvider().GetBinder(context);
    }

    private static Task<ModelBindingContext> BindAsync(Type modelType, string cultureName, params string[] values)
    {
        return BindAsync(GetBinder(modelType), modelType, cultureName, values);
    }

    private static async Task<ModelBindingContext> BindAsync(IModelBinder binder, Type modelType, string cultureName, params string[] values)
    {
        var previousCulture = CultureInfo.CurrentCulture;
        var previousUICulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(cultureName);
            CultureInfo.CurrentUICulture = new CultureInfo(cultureName);

            var form = new FormCollection(new Dictionary<string, StringValues> { [MODEL_NAME] = new(values) });
            var valueProvider = new FormValueProvider(BindingSource.Form, form, CultureInfo.CurrentCulture);
            var actionContext = new ActionContext { HttpContext = new DefaultHttpContext() };
            var bindingContext = DefaultModelBindingContext.CreateBindingContext(actionContext, valueProvider,
                new EmptyModelMetadataProvider().GetMetadataForType(modelType), null, MODEL_NAME);

            await binder.BindModelAsync(bindingContext);

            return bindingContext;
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
            CultureInfo.CurrentUICulture = previousUICulture;
        }
    }

    private sealed class ProviderContext(ModelMetadata metadata, IModelMetadataProvider provider, IServiceProvider services)
        : ModelBinderProviderContext
    {
        public override BindingInfo BindingInfo { get; } = new();

        public override ModelMetadata Metadata { get; } = metadata;

        public override IModelMetadataProvider MetadataProvider { get; } = provider;

        public override IServiceProvider Services { get; } = services;

        public override IModelBinder CreateBinder(ModelMetadata metadata) => throw new NotSupportedException();
    }
}