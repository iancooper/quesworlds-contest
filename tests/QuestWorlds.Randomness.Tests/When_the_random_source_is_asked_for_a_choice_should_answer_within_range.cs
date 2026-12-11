using Microsoft.Extensions.DependencyInjection;

using QuestWorlds.Session;

namespace QuestWorlds.Randomness.Tests;

public class When_the_random_source_is_asked_for_a_choice_should_answer_within_range
{
    private static IAmARandomSource ResolveRandomSource()
    {
        var services = new ServiceCollection();
        services.AddRandomnessModule();
        return services.BuildServiceProvider().GetRequiredService<IAmARandomSource>();
    }

    [Fact]
    public void Next_answers_within_zero_and_the_exclusive_maximum()
    {
        // Arrange
        var source = ResolveRandomSource();

        // Act & Assert
        for (int i = 0; i < 1000; i++)
        {
            Assert.InRange(source.Next(31), 0, 30);
        }
    }

    [Fact]
    public void Next_with_a_maximum_of_one_always_answers_zero()
    {
        // Arrange
        var source = ResolveRandomSource();

        // Act & Assert
        for (int i = 0; i < 1000; i++)
        {
            Assert.Equal(0, source.Next(1));
        }
    }
}
