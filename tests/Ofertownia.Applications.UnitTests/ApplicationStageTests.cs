namespace Ofertownia.Applications.UnitTests;

public sealed class ApplicationStageTests
{
    [TestCase("new")]
    [TestCase("in_review")]
    [TestCase("interview")]
    [TestCase("offer")]
    [TestCase("hired")]
    [TestCase("rejected")]
    public void Known_stages_are_accepted(string stage)
    {
        Assert.That(ApplicationStage.IsKnown(stage), Is.True);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("New")]
    [TestCase("in-review")]
    [TestCase("archived")]
    public void Other_values_are_not_stages(string? stage)
    {
        Assert.That(ApplicationStage.IsKnown(stage), Is.False);
    }
}
