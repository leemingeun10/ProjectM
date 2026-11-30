using ProjectM.Training;

namespace ProjectMTraining.Tests;

// The stand-in 비무 opponents come from the one table the game also links (Game.Shared).
public class AiPoolTests
{
    [Test]
    public void TheAiPool_IsTheSharedTable()
    {
        Assert.That(PvpService.AiPool, Is.SameAs(Game.Shared.PvpAiPool.All));
        Assert.That(PvpService.AiPool.Length, Is.EqualTo(10));
    }
}
