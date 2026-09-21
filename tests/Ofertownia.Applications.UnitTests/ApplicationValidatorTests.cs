using Ofertownia.Applications.Contracts;

namespace Ofertownia.Applications.UnitTests;

public sealed class ApplicationValidatorTests
{
    private static ApplicationRequest ValidRequest() => new()
    {
        OfferId = 101,
        Source = "list",
        CoverLetter = "Dzień dobry, przesyłam zgłoszenie.",
        ConsentCurrentRecruitment = true,
    };

    [Test]
    public void Valid_request_produces_application_with_trimmed_cover_letter()
    {
        var request = ValidRequest() with { CoverLetter = "  Dzień dobry, przesyłam zgłoszenie.  " };

        var valid = ApplicationValidator.TryValidate(request, out var application, out var errors);

        Assert.That(valid, Is.True);
        Assert.That(errors.IsEmpty, Is.True);
        Assert.That(application, Is.EqualTo(new NewApplication(101, "list", "Dzień dobry, przesyłam zgłoszenie.")));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void Cover_letter_may_be_empty(string? coverLetter)
    {
        var valid = ApplicationValidator.TryValidate(ValidRequest() with { CoverLetter = coverLetter }, out var application, out _);

        Assert.That(valid, Is.True);
        Assert.That(application!.CoverLetter, Is.Empty);
    }

    [Test]
    public void Cover_letter_of_4000_characters_is_accepted()
    {
        Assert.That(ApplicationValidator.TryValidate(
            ValidRequest() with { CoverLetter = new string('a', 4000) }, out _, out _), Is.True);
    }

    [Test]
    public void Cover_letter_longer_than_4000_characters_is_rejected()
    {
        AssertSingleError(ValidRequest() with { CoverLetter = new string('a', 4001) }, "coverLetter",
            "List motywacyjny może mieć najwyżej 4000 znaków.");
    }

    [TestCase(false)]
    [TestCase(null)]
    public void Consent_for_this_recruitment_is_required(bool? consent)
    {
        AssertSingleError(ValidRequest() with { ConsentCurrentRecruitment = consent }, "consentCurrentRecruitment",
            "Zgoda na udział w rekrutacji jest wymagana.");
    }

    [TestCase(null)]
    [TestCase("LIST")]
    [TestCase("newsletter")]
    public void Unknown_source_is_rejected(string? source)
    {
        AssertSingleError(ValidRequest() with { Source = source }, "source",
            "Nieznane źródło. Dozwolone wartości: list, search, direct.");
    }

    [Test]
    public void Missing_offer_is_rejected()
    {
        AssertSingleError(ValidRequest() with { OfferId = null }, "offerId", "Ogłoszenie jest wymagane.");
    }

    [Test]
    public void Empty_request_reports_every_required_field()
    {
        var valid = ApplicationValidator.TryValidate(new ApplicationRequest(), out var application, out var errors);

        Assert.That(valid, Is.False);
        Assert.That(application, Is.Null);
        Assert.That(errors.ToDictionary().Keys,
            Is.EquivalentTo(new[] { "offerId", "source", "consentCurrentRecruitment" }));
    }

    private static void AssertSingleError(ApplicationRequest request, string field, string message)
    {
        var valid = ApplicationValidator.TryValidate(request, out var application, out var errors);

        Assert.That(valid, Is.False);
        Assert.That(application, Is.Null);
        Assert.That(errors.ToDictionary(), Is.EqualTo(new Dictionary<string, string[]> { [field] = [message] }));
    }
}
