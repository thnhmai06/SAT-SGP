using AwesomeAssertions;
using Xunit;

namespace SGP.Domain;

public class PlayerCreateTests
{
    [Fact]
    public void Default_NewId()
    {
        var first = new Player();
        var second = new Player();

        first.Id.Should().NotBe(Guid.Empty);
        first.Id.Should().NotBe(second.Id);
    }

    [Fact]
    public void GivenId_Kept()
    {
        var id = Guid.NewGuid();

        new Player(id).Id.Should().Be(id);
    }
}
