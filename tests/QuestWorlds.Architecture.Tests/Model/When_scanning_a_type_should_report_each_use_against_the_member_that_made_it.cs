using QuestWorlds.Architecture.Tests.Builders;
using QuestWorlds.Architecture.Tests.Fixtures.Scanner;

namespace QuestWorlds.Architecture.Tests.Model;

public class When_scanning_a_type_should_report_each_use_against_the_member_that_made_it
{
    private const string RANDOM = "System.Random";

    [Fact]
    public void Should_report_a_use_in_a_field_type()
    {
        // Arrange
        var type = FixtureTypes.Load<FieldUser>();

        // Act
        var uses = TypeUses.Of(type);

        // Assert
        Assert.Contains(new Use(RANDOM, null, typeof(FieldUser).FullName!, "Rng"), uses);
    }

    [Fact]
    public void Should_report_a_use_in_a_method_parameter()
    {
        // Arrange
        var type = FixtureTypes.Load<ParameterUser>();

        // Act
        var uses = TypeUses.Of(type);

        // Assert
        Assert.Contains(new Use(RANDOM, null, typeof(ParameterUser).FullName!, "Take"), uses);
    }

    [Fact]
    public void Should_report_a_use_as_the_base_type_of_a_nested_class()
    {
        // Arrange
        var type = FixtureTypes.Load<NestedBaseTypeUser>();

        // Act
        var uses = TypeUses.Of(type);

        // Assert
        Assert.Contains(new Use(RANDOM, null, typeof(NestedBaseTypeUser.Inner).FullName!.Replace('+', '/'), null), uses);
    }

    [Fact]
    public void Should_report_a_use_as_a_generic_argument()
    {
        // Arrange
        var type = FixtureTypes.Load<GenericArgumentUser>();

        // Act
        var uses = TypeUses.Of(type);

        // Assert
        Assert.Contains(new Use(RANDOM, null, typeof(GenericArgumentUser).FullName!, "Items"), uses);
    }

    [Fact]
    public void Should_report_a_use_in_a_custom_attribute_argument()
    {
        // Arrange
        var type = FixtureTypes.Load<AttributeUser>();

        // Act
        var uses = TypeUses.Of(type);

        // Assert
        Assert.Contains(new Use(RANDOM, null, typeof(AttributeUser).FullName!, "Tagged"), uses);
    }

    [Fact]
    public void Should_report_a_use_in_a_method_body_with_property_accessors_named_as_properties()
    {
        // Arrange
        var type = FixtureTypes.Load<BodyUser>();

        // Act
        var uses = TypeUses.Of(type);

        // Assert
        var source = typeof(BodyUser).FullName!;
        Assert.Contains(new Use(RANDOM, "Shared", source, "Roll"), uses);
        Assert.Contains(new Use(RANDOM, "Next", source, "Roll"), uses);
        Assert.DoesNotContain(uses, use => use.UsedMember == "get_Shared");
    }

    [Fact]
    public void Should_report_a_use_inside_an_async_method_against_that_method()
    {
        // Arrange
        var type = FixtureTypes.Load<AsyncUser>();

        // Act
        var uses = TypeUses.Of(type);

        // Assert
        Assert.Contains(new Use(RANDOM, "Next", typeof(AsyncUser).FullName!, "RollAsync"), uses);
        Assert.DoesNotContain(uses, use => use.SourceMember == "MoveNext");
    }

    [Fact]
    public void Should_report_a_use_inside_a_lambda_against_the_enclosing_method()
    {
        // Arrange
        var type = FixtureTypes.Load<LambdaUser>();

        // Act
        var uses = TypeUses.Of(type);

        // Assert
        Assert.Contains(new Use(RANDOM, "Next", typeof(LambdaUser).FullName!, "Create"), uses);
    }

    [Fact]
    public void Should_report_a_use_inside_a_local_function_against_the_enclosing_method()
    {
        // Arrange
        var type = FixtureTypes.Load<LocalFunctionUser>();

        // Act
        var uses = TypeUses.Of(type);

        // Assert
        Assert.Contains(new Use(RANDOM, "Next", typeof(LocalFunctionUser).FullName!, "Roll"), uses);
    }

    [Fact]
    public void Should_report_a_use_inside_an_iterator_against_the_iterator_method()
    {
        // Arrange
        var type = FixtureTypes.Load<IteratorUser>();

        // Act
        var uses = TypeUses.Of(type);

        // Assert
        Assert.Contains(new Use(RANDOM, "Next", typeof(IteratorUser).FullName!, "Rolls"), uses);
        Assert.DoesNotContain(uses, use => use.SourceMember == "MoveNext");
    }
}
