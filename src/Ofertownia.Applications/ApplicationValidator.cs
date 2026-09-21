using System.Diagnostics.CodeAnalysis;
using Ofertownia.Applications.Contracts;

namespace Ofertownia.Applications;

public static class ApplicationValidator
{
    public const int CoverLetterMaxLength = 4000;

    public static bool TryValidate(
        ApplicationRequest request,
        [NotNullWhen(true)] out NewApplication? application,
        out ValidationErrors errors)
    {
        errors = new ValidationErrors();
        var coverLetter = request.CoverLetter?.Trim() ?? string.Empty;

        if (request.OfferId is null)
        {
            errors.Add("offerId", "Ogłoszenie jest wymagane.");
        }

        if (!Sources.IsKnown(request.Source))
        {
            errors.Add("source", Sources.UnknownMessage);
        }

        if (coverLetter.Length > CoverLetterMaxLength)
        {
            errors.Add("coverLetter", $"List motywacyjny może mieć najwyżej {CoverLetterMaxLength} znaków.");
        }

        if (request.ConsentCurrentRecruitment is not true)
        {
            errors.Add("consentCurrentRecruitment", "Zgoda na udział w rekrutacji jest wymagana.");
        }

        application = errors.IsEmpty
            ? new NewApplication(request.OfferId!.Value, request.Source!, coverLetter)
            : null;
        return application is not null;
    }
}
