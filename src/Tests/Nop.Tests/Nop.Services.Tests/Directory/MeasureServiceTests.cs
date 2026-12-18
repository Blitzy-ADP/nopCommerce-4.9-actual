using FluentAssertions;
using Nop.Core;
using Nop.Core.Domain.Directory;
using Nop.Services.Directory;
using NUnit.Framework;

namespace Nop.Tests.Nop.Services.Tests.Directory;

[TestFixture]
public class MeasureServiceTests : ServiceTest
{
    private IMeasureService _measureService;

    private MeasureDimension _measureDimensionInches, _measureDimensionFeet, _measureDimensionMeters, _measureDimensionMillimetres;
    private MeasureWeight _measureWeightOunce, _measureWeightLb, _measureWeightKg, _measureWeightGrams;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        _measureService = GetService<IMeasureService>();

        _measureDimensionInches = await _measureService.GetMeasureDimensionBySystemKeywordAsync("inches");
        _measureDimensionFeet = await _measureService.GetMeasureDimensionBySystemKeywordAsync("feet");
        _measureDimensionMeters = await _measureService.GetMeasureDimensionBySystemKeywordAsync("meters");
        _measureDimensionMillimetres = await _measureService.GetMeasureDimensionBySystemKeywordAsync("millimetres");

        _measureWeightOunce = await _measureService.GetMeasureWeightBySystemKeywordAsync("ounce");
        _measureWeightLb = await _measureService.GetMeasureWeightBySystemKeywordAsync("lb");
        _measureWeightKg = await _measureService.GetMeasureWeightBySystemKeywordAsync("kg");
        _measureWeightGrams = await _measureService.GetMeasureWeightBySystemKeywordAsync("grams");
    }

    [Test]
    public async Task CanConvertDimension()
    {
        //from meter(s) to feet
        var newDimension = await _measureService.ConvertDimensionAsync(10, _measureDimensionMeters, _measureDimensionFeet);
        newDimension.Should().Be(32.81M);
        //from inch(es) to meter(s)
        newDimension = await _measureService.ConvertDimensionAsync(10, _measureDimensionInches, _measureDimensionMeters);
        newDimension.Should().Be(0.25M);
        //from meter(s) to meter(s)
        newDimension = await _measureService.ConvertDimensionAsync(13.333M, _measureDimensionMeters, _measureDimensionMeters);
        newDimension.Should().Be(13.33M);
        //from meter(s) to millimeter(s)
        newDimension = await _measureService.ConvertDimensionAsync(10, _measureDimensionMeters, _measureDimensionMillimetres);
        newDimension.Should().Be(10000);
        //from millimeter(s) to meter(s)
        newDimension = await _measureService.ConvertDimensionAsync(10000, _measureDimensionMillimetres, _measureDimensionMeters);
        newDimension.Should().Be(10);
    }

    [Test]
    public async Task CanConvertWeight()
    {
        //from ounce(s) to lb(s)
        var newWeight = await _measureService.ConvertWeightAsync(11, _measureWeightOunce, _measureWeightLb);
        newWeight.Should().Be(0.69M);
        //from lb(s) to ounce(s)
        newWeight = await _measureService.ConvertWeightAsync(11, _measureWeightLb, _measureWeightOunce);
        newWeight.Should().Be(176);
        //from ounce(s) to  ounce(s)
        newWeight = await _measureService.ConvertWeightAsync(13.333M, _measureWeightOunce, _measureWeightOunce);
        newWeight.Should().Be(13.33M);
        //from kg(s) to ounce(s)
        newWeight = await _measureService.ConvertWeightAsync(11, _measureWeightKg, _measureWeightOunce);
        newWeight.Should().Be(388.01M);
        //from kg(s) to gram(s)
        newWeight = await _measureService.ConvertWeightAsync(10, _measureWeightKg, _measureWeightGrams);
        newWeight.Should().Be(10000);
    }

    [TestCase("0", "lb", "kg", true, "0")]
    [TestCase("0", "ounce", "grams", false, "0")]
    [TestCase("-11", "ounce", "lb", true, "-0.69")]
    [TestCase("-11", "ounce", "lb", false, "-0.6875")]
    [TestCase("13.333", "ounce", "ounce", false, "13.333")]
    [TestCase("2.565", "kg", "kg", true, "2.56")]
    [TestCase("11", "ounce", "lb", false, "0.6875")]
    [TestCase("1", "lb", "grams", false, "453.59237")]
    [TestCase("1", "lb", "grams", true, "453.59")]
    public async Task CanConvertWeightAtBoundaries(decimal value, string sourceSystemKeyword, string targetSystemKeyword, bool round, decimal expected)
    {
        var sourceMeasureWeight = await _measureService.GetMeasureWeightBySystemKeywordAsync(sourceSystemKeyword);
        var targetMeasureWeight = await _measureService.GetMeasureWeightBySystemKeywordAsync(targetSystemKeyword);

        (await _measureService.ConvertWeightAsync(value, sourceMeasureWeight, targetMeasureWeight, round)).Should().Be(expected);
    }

    [TestCase("0", "meters", "feet", true, "0")]
    [TestCase("0", "millimetres", "inches", false, "0")]
    [TestCase("-10", "inches", "millimetres", true, "-254")]
    [TestCase("-1", "inches", "meters", false, "-0.0254")]
    [TestCase("1", "inches", "meters", true, "0.03")]
    [TestCase("13.333", "feet", "feet", false, "13.333")]
    [TestCase("2.565", "meters", "meters", true, "2.56")]
    [TestCase("254", "millimetres", "inches", false, "10")]
    public async Task CanConvertDimensionAtBoundaries(decimal value, string sourceSystemKeyword, string targetSystemKeyword, bool round, decimal expected)
    {
        var sourceMeasureDimension = await _measureService.GetMeasureDimensionBySystemKeywordAsync(sourceSystemKeyword);
        var targetMeasureDimension = await _measureService.GetMeasureDimensionBySystemKeywordAsync(targetSystemKeyword);

        (await _measureService.ConvertDimensionAsync(value, sourceMeasureDimension, targetMeasureDimension, round)).Should().Be(expected);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task ConvertWeightWithZeroRatioMeasureThrowsNopException(bool zeroRatioIsSource)
    {
        var zeroRatioWeight = CreateZeroRatioWeight();
        Func<Task> act = zeroRatioIsSource
            ? () => _measureService.ConvertWeightAsync(10M, zeroRatioWeight, _measureWeightLb)
            : () => _measureService.ConvertWeightAsync(10M, _measureWeightLb, zeroRatioWeight);

        await act.Should().ThrowExactlyAsync<NopException>().WithMessage("Exchange ratio not set for weight [Zero ratio]");
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task ConvertDimensionWithZeroRatioMeasureThrowsNopException(bool zeroRatioIsSource)
    {
        var zeroRatioDimension = CreateZeroRatioDimension();
        Func<Task> act = zeroRatioIsSource
            ? () => _measureService.ConvertDimensionAsync(10M, zeroRatioDimension, _measureDimensionInches)
            : () => _measureService.ConvertDimensionAsync(10M, _measureDimensionInches, zeroRatioDimension);

        await act.Should().ThrowExactlyAsync<NopException>().WithMessage("Exchange ratio not set for dimension [Zero ratio]");
    }

    [TestCase("0", false)]
    [TestCase("5.5", true)]
    public async Task ConvertWeightSkipsZeroRatioWhenNoConversionIsNeeded(decimal value, bool toSameMeasure)
    {
        var zeroRatioWeight = CreateZeroRatioWeight();
        var targetMeasureWeight = toSameMeasure ? zeroRatioWeight : _measureWeightLb;

        (await _measureService.ConvertWeightAsync(value, zeroRatioWeight, targetMeasureWeight)).Should().Be(value);
    }

    [TestCase("0", false)]
    [TestCase("5.5", true)]
    public async Task ConvertDimensionSkipsZeroRatioWhenNoConversionIsNeeded(decimal value, bool toSameMeasure)
    {
        var zeroRatioDimension = CreateZeroRatioDimension();
        var targetMeasureDimension = toSameMeasure ? zeroRatioDimension : _measureDimensionInches;

        (await _measureService.ConvertDimensionAsync(value, zeroRatioDimension, targetMeasureDimension)).Should().Be(value);
    }

    [TestCase(nameof(IMeasureService.ConvertToPrimaryMeasureWeightAsync))]
    [TestCase(nameof(IMeasureService.ConvertFromPrimaryMeasureWeightAsync))]
    [TestCase(nameof(IMeasureService.ConvertToPrimaryMeasureDimensionAsync))]
    [TestCase(nameof(IMeasureService.ConvertFromPrimaryMeasureDimensionAsync))]
    public async Task ConvertingZeroWithPrimaryMeasureConversionReturnsZero(string conversion)
    {
        (await ConvertWithPrimaryMeasureAsync(conversion, decimal.Zero, _measureWeightOunce, _measureDimensionFeet)).Should().Be(decimal.Zero);
        (await ConvertWithPrimaryMeasureAsync(conversion, decimal.Zero, CreateZeroRatioWeight(), CreateZeroRatioDimension())).Should().Be(decimal.Zero);
    }

    [TestCase(nameof(IMeasureService.ConvertToPrimaryMeasureWeightAsync), "weight")]
    [TestCase(nameof(IMeasureService.ConvertFromPrimaryMeasureWeightAsync), "weight")]
    [TestCase(nameof(IMeasureService.ConvertToPrimaryMeasureDimensionAsync), "dimension")]
    [TestCase(nameof(IMeasureService.ConvertFromPrimaryMeasureDimensionAsync), "dimension")]
    public async Task PrimaryMeasureConversionWithZeroRatioThrowsNopException(string conversion, string measureKind)
    {
        Func<Task> act = () => ConvertWithPrimaryMeasureAsync(conversion, 10M, CreateZeroRatioWeight(), CreateZeroRatioDimension());

        await act.Should().ThrowExactlyAsync<NopException>().WithMessage($"Exchange ratio not set for {measureKind} [Zero ratio]");
    }

    [TestCase(nameof(IMeasureService.ConvertToPrimaryMeasureWeightAsync), "sourceMeasureWeight")]
    [TestCase(nameof(IMeasureService.ConvertFromPrimaryMeasureWeightAsync), "targetMeasureWeight")]
    [TestCase(nameof(IMeasureService.ConvertToPrimaryMeasureDimensionAsync), "sourceMeasureDimension")]
    [TestCase(nameof(IMeasureService.ConvertFromPrimaryMeasureDimensionAsync), "targetMeasureDimension")]
    public async Task PrimaryMeasureConversionWithNullMeasureThrowsArgumentNullException(string conversion, string parameterName)
    {
        Func<Task> act = () => ConvertWithPrimaryMeasureAsync(conversion, decimal.Zero, null, null);

        await act.Should().ThrowExactlyAsync<ArgumentNullException>().WithParameterName(parameterName);
    }

    [TestCase(true, "sourceMeasureWeight")]
    [TestCase(false, "targetMeasureWeight")]
    public async Task ConvertWeightWithNullMeasureThrowsArgumentNullException(bool nullSource, string parameterName)
    {
        Func<Task> act = nullSource
            ? () => _measureService.ConvertWeightAsync(decimal.Zero, null, _measureWeightLb)
            : () => _measureService.ConvertWeightAsync(decimal.Zero, _measureWeightLb, null);

        await act.Should().ThrowExactlyAsync<ArgumentNullException>().WithParameterName(parameterName);
    }

    [TestCase(true, "sourceMeasureDimension")]
    [TestCase(false, "targetMeasureDimension")]
    public async Task ConvertDimensionWithNullMeasureThrowsArgumentNullException(bool nullSource, string parameterName)
    {
        Func<Task> act = nullSource
            ? () => _measureService.ConvertDimensionAsync(decimal.Zero, null, _measureDimensionInches)
            : () => _measureService.ConvertDimensionAsync(decimal.Zero, _measureDimensionInches, null);

        await act.Should().ThrowExactlyAsync<ArgumentNullException>().WithParameterName(parameterName);
    }

    [TestCase(null, null)]
    [TestCase("", null)]
    [TestCase(" ", null)]
    [TestCase("stone", null)]
    [TestCase("KG", "kg")]
    [TestCase("Grams", "grams")]
    [TestCase("OUNCE", "ounce")]
    [TestCase("lB", "lb")]
    public async Task CanGetMeasureWeightBySystemKeyword(string systemKeyword, string expectedSystemKeyword)
    {
        ((await _measureService.GetMeasureWeightBySystemKeywordAsync(systemKeyword))?.SystemKeyword).Should().Be(expectedSystemKeyword);
    }

    [TestCase(null, null)]
    [TestCase("", null)]
    [TestCase(" ", null)]
    [TestCase("yards", null)]
    [TestCase("INCHES", "inches")]
    [TestCase("Feet", "feet")]
    [TestCase("MeTeRs", "meters")]
    [TestCase("MILLIMETRES", "millimetres")]
    public async Task CanGetMeasureDimensionBySystemKeyword(string systemKeyword, string expectedSystemKeyword)
    {
        ((await _measureService.GetMeasureDimensionBySystemKeywordAsync(systemKeyword))?.SystemKeyword).Should().Be(expectedSystemKeyword);
    }

    [TestCase("INCHES", "inches")]
    [TestCase("MILLIMETRES", "millimetres")]
    public async Task CanGetMeasureDimensionBySystemKeywordUnderTurkishCulture(string systemKeyword, string expectedSystemKeyword)
    {
        var currentCulture = System.Globalization.CultureInfo.CurrentCulture;

        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("tr-TR");

            ((await _measureService.GetMeasureDimensionBySystemKeywordAsync(systemKeyword))?.SystemKeyword).Should().Be(expectedSystemKeyword);
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = currentCulture;
        }
    }

    private Task<decimal> ConvertWithPrimaryMeasureAsync(string conversion, decimal value, MeasureWeight measureWeight, MeasureDimension measureDimension)
    {
        return conversion switch
        {
            nameof(IMeasureService.ConvertToPrimaryMeasureWeightAsync) => _measureService.ConvertToPrimaryMeasureWeightAsync(value, measureWeight),
            nameof(IMeasureService.ConvertFromPrimaryMeasureWeightAsync) => _measureService.ConvertFromPrimaryMeasureWeightAsync(value, measureWeight),
            nameof(IMeasureService.ConvertToPrimaryMeasureDimensionAsync) => _measureService.ConvertToPrimaryMeasureDimensionAsync(value, measureDimension),
            nameof(IMeasureService.ConvertFromPrimaryMeasureDimensionAsync) => _measureService.ConvertFromPrimaryMeasureDimensionAsync(value, measureDimension),
            _ => throw new ArgumentOutOfRangeException(nameof(conversion))
        };
    }

    private static MeasureWeight CreateZeroRatioWeight()
    {
        return new MeasureWeight
        {
            Id = int.MaxValue,
            Name = "Zero ratio",
            SystemKeyword = "zeroratio",
            Ratio = decimal.Zero
        };
    }

    private static MeasureDimension CreateZeroRatioDimension()
    {
        return new MeasureDimension
        {
            Id = int.MaxValue,
            Name = "Zero ratio",
            SystemKeyword = "zeroratio",
            Ratio = decimal.Zero
        };
    }

}

[TestFixture]
public class MeasureDimensionCrudTests : ServiceTest<MeasureDimension>
{
    private IMeasureService _measureService;

    [OneTimeSetUp]
    public void SetUp()
    {
        _measureService = GetService<IMeasureService>();
    }

    protected override CrudData<MeasureDimension> CrudData
    {
        get
        {
            var insertItem = new MeasureDimension
            {
                Name = "Test name",
                SystemKeyword = "test"
            };

            var updateItem = new MeasureDimension
            {
                Name = "Test name 1",
                SystemKeyword = "test"
            };

            return new CrudData<MeasureDimension>
            {
                BaseEntity = insertItem,
                UpdatedEntity = updateItem,
                Insert = _measureService.InsertMeasureDimensionAsync,
                Update = _measureService.UpdateMeasureDimensionAsync,
                GetById = _measureService.GetMeasureDimensionByIdAsync,
                IsEqual = (item, other) => item.Name.Equals(other.Name),
                Delete = _measureService.DeleteMeasureDimensionAsync
            };
        }
    }
}

[TestFixture]
public class MeasureWeightCrudTests : ServiceTest<MeasureWeight>
{
    private IMeasureService _measureService;

    [OneTimeSetUp]
    public void SetUp()
    {
        _measureService = GetService<IMeasureService>();
    }

    protected override CrudData<MeasureWeight> CrudData
    {
        get
        {
            var insertItem = new MeasureWeight
            {
                Name = "Test name",
                SystemKeyword = "test"
            };

            var updateItem = new MeasureWeight
            {
                Name = "Test name 1",
                SystemKeyword = "test"
            };

            return new CrudData<MeasureWeight>
            {
                BaseEntity = insertItem,
                UpdatedEntity = updateItem,
                Insert = _measureService.InsertMeasureWeightAsync,
                Update = _measureService.UpdateMeasureWeightAsync,
                GetById = _measureService.GetMeasureWeightByIdAsync,
                IsEqual = (item, other) => item.Name.Equals(other.Name),
                Delete = _measureService.DeleteMeasureWeightAsync
            };
        }
    }

}