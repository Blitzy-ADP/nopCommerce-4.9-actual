using FluentAssertions;
using Nop.Core.Infrastructure;
using Nop.Services.Events;
using Nop.Tests.Nop.Web.Tests.Events;
using Nop.Web.Factories;
using Nop.Web.Framework.Validators;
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

        types.Should().BeEquivalentTo([typeof(EdgeShapeBase), typeof(EdgeSquare), typeof(EdgeCircle), typeof(EdgeShapeValue)]);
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
        var finder = GetService<ITypeFinder>();
        System.Reflection.Emit.AssemblyBuilder.DefineDynamicAssembly(new System.Reflection.AssemblyName("Nop.Tests.EdgeTwin, Version=1.0.0.0"), System.Reflection.Emit.AssemblyBuilderAccess.Run);
        System.Reflection.Emit.AssemblyBuilder.DefineDynamicAssembly(new System.Reflection.AssemblyName("Nop.Tests.EdgeTwin, Version=2.0.0.0"), System.Reflection.Emit.AssemblyBuilderAccess.Run);
        var assemblies = finder.GetAssemblies();

        assemblies.Count(a => a.GetName().Name == "Nop.Tests.EdgeTwin").Should().Be(2);
        assemblies.Should().Contain([typeof(IConsumer<>).Assembly, typeof(ICatalogModelFactory).Assembly, typeof(BaseNopValidator<>).Assembly])
            .And.OnlyContain(assembly => finder.GetAssemblyByName(assembly.FullName.ToUpperInvariant()) == assembly);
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

    private interface IEdgeShape;

    private interface IEdgeRoundShape : IEdgeShape;

    private abstract class EdgeShapeBase : IEdgeShape;

    private class EdgeSquare : EdgeShapeBase;

    private class EdgeCircle : IEdgeRoundShape;

    private struct EdgeShapeValue : IEdgeShape;

    private interface IEdgeHandler<T>;

    private abstract class EdgeHandlerBase<T> : IEdgeHandler<T>;

    private class EdgeIntHandler : IEdgeHandler<int>;

    private class EdgeStringHandler : EdgeHandlerBase<string>;

    private class EdgeMultiHandler : IEdgeHandler<int>, IEdgeHandler<string>;
}