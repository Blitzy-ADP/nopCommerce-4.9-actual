using FluentAssertions;
using Nop.Core.Infrastructure;
using Nop.Services.Events;
using Nop.Tests.Nop.Web.Tests.Events;
using NUnit.Framework;

namespace Nop.Tests.Nop.Core.Tests.Infrastructure;

[TestFixture]
public class TypeFinderTests : BaseNopTest
{
    [Test]
    public void TypeFinderBenchmarkFindings()
    {
        var finder = GetService<ITypeFinder>();
        var type = finder.FindClassesOfType<ISomeInterface>().ToList();
        type.Count.Should().Be(1);
        typeof(ISomeInterface).IsAssignableFrom(type.FirstOrDefault()).Should().BeTrue();
    }

    public interface ISomeInterface;

    public class SomeClass : ISomeInterface;

    [Test]
    public void FindClassesOfTypeReturnsOnlyConcreteClassesByDefault()
    {
        var finder = GetService<ITypeFinder>();

        finder.FindClassesOfType<IEdgeShape>().Should().BeEquivalentTo([typeof(EdgeSquare), typeof(EdgeCircle)]);
    }

    [Test]
    public void FindClassesOfTypeIncludesAbstractClassesButNoInterfacesWhenNotOnlyConcrete()
    {
        var finder = GetService<ITypeFinder>();
        var types = finder.FindClassesOfType<IEdgeShape>(false).ToList();

        types.Should().Contain([typeof(EdgeShapeBase), typeof(EdgeSquare), typeof(EdgeCircle)]);
        types.Should().NotContain(t => t.IsInterface);
    }

    [Test]
    public void FindClassesOfTypeMatchesClosedImplementationsOfOpenGenericConsumer()
    {
        var finder = GetService<ITypeFinder>();
        var consumers = finder.FindClassesOfType(typeof(IConsumer<>)).ToList();

        consumers.Should().Contain(typeof(DateTimeConsumer));
        consumers.Should().Contain(t => t.Assembly == typeof(IConsumer<>).Assembly);
        consumers.Should().OnlyContain(t => t.IsClass && !t.IsAbstract && t.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IConsumer<>)));
    }

    [Test]
    public void FindClassesOfTypeWithOpenGenericFindsEveryClosedImplementation()
    {
        var finder = GetService<ITypeFinder>();

        finder.FindClassesOfType(typeof(IEdgeHandler<>)).Should().BeEquivalentTo([typeof(EdgeIntHandler), typeof(EdgeStringHandler), typeof(EdgeMultiHandler)]);
    }

    [Test]
    public void FindClassesOfTypeWithClosedGenericFindsOnlyThatClosure()
    {
        var finder = GetService<ITypeFinder>();

        finder.FindClassesOfType<IEdgeHandler<int>>().Should().BeEquivalentTo([typeof(EdgeIntHandler), typeof(EdgeMultiHandler)]);
    }

    [Test]
    public void FindClassesOfTypeOfConcreteClassReturnsTheClassFromTestAssembly()
    {
        var finder = GetService<ITypeFinder>();

        finder.FindClassesOfType(typeof(SomeClass)).Should().Equal(typeof(SomeClass));
        finder.GetAssemblies().Should().Contain(typeof(SomeClass).Assembly);
    }

    [Test]
    public void GetAssembliesHasNoDuplicatesAndIncludesNopCore()
    {
        var assemblies = GetService<ITypeFinder>().GetAssemblies();

        assemblies.Should().OnlyHaveUniqueItems();
        assemblies.Select(a => a.FullName.ToUpperInvariant()).Should().OnlyHaveUniqueItems();
        assemblies.Should().Contain(typeof(ITypeFinder).Assembly);
    }

    [Test]
    [TestCase("System")]
    [TestCase("Microsoft")]
    [TestCase("nunit")]
    [TestCase("Castle")]
    public void GetAssembliesSkipsLoadedAssembliesMatchingSkipPattern(string prefix)
    {
        AppDomain.CurrentDomain.GetAssemblies().Should().Contain(a => a.FullName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        GetService<ITypeFinder>().GetAssemblies().Should().NotContain(a => a.FullName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
    }

    [Test]
    [SetCulture("tr-TR")]
    public void GetAssemblyByNameIgnoresCaseOfFullNameUnderTurkishCulture()
    {
        var assembly = typeof(IConsumer<>).Assembly;

        GetService<ITypeFinder>().GetAssemblyByName(assembly.FullName.ToUpperInvariant()).Should().BeSameAs(assembly);
    }

    [Test]
    public void GetAssemblyByNameFallsBackToSimpleName()
    {
        var assembly = typeof(ITypeFinder).Assembly;

        GetService<ITypeFinder>().GetAssemblyByName(assembly.GetName().Name).Should().BeSameAs(assembly);
    }

    [Test]
    public void GetAssemblyByNameReturnsNullForUnknownAssembly()
    {
        GetService<ITypeFinder>().GetAssemblyByName("Nop.Unknown.Edge, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null").Should().BeNull();
    }

    public interface IEdgeShape;

    public interface IEdgeRoundShape : IEdgeShape;

    public abstract class EdgeShapeBase : IEdgeShape;

    public class EdgeSquare : EdgeShapeBase;

    public class EdgeCircle : IEdgeRoundShape;

    public struct EdgeShapeValue : IEdgeShape;

    public interface IEdgeHandler<T>;

    public abstract class EdgeHandlerBase<T> : IEdgeHandler<T>;

    public class EdgeIntHandler : IEdgeHandler<int>;

    public class EdgeStringHandler : EdgeHandlerBase<string>;

    public class EdgeMultiHandler : IEdgeHandler<int>, IEdgeHandler<string>;
}