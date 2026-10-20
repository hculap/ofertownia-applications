namespace Ofertownia.Applications.UnitTests;

public sealed class ApplicationRatingTests
{
    [TestCase(1)]
    [TestCase(3)]
    [TestCase(5)]
    public void Ratings_from_1_to_5_are_valid(int rating)
    {
        Assert.That(ApplicationRating.IsValid(rating), Is.True);
    }

    [TestCase(0)]
    [TestCase(6)]
    [TestCase(-5)]
    [TestCase(null)]
    public void Other_values_are_invalid(int? rating)
    {
        Assert.That(ApplicationRating.IsValid(rating), Is.False);
    }
}
