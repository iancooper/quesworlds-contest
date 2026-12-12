using QuestWorlds.Session;

namespace QuestWorlds.Session.Tests;

using InMemorySessionStore = QuestWorlds.InMemorySessionStore.InMemorySessionStore;

public class When_a_session_is_created_should_compose_its_id_from_the_random_sources_choices
{
    private sealed class FixedRandomSource(int choice) : IAmARandomSource
    {
        public int Next(int exclusiveMax) => choice;
    }

    [Theory]
    [InlineData(0, "AAAAAA")]
    [InlineData(30, "999999")]
    public async Task Session_id_should_be_the_alphabet_characters_at_the_chosen_indexes(int choice, string expectedId)
    {
        // Arrange
        var coordinator = SessionModule.CreateCoordinator(new InMemorySessionStore(), new FixedRandomSource(choice));

        // Act
        var session = await coordinator.CreateSessionAsync("GM Name", "connection-1");

        // Assert
        Assert.Equal(expectedId, session.Id);
    }
}
