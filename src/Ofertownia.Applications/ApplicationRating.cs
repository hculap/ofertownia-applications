namespace Ofertownia.Applications;

/// <summary>Employer's rating of an application: a whole number from 1 to 5.</summary>
public static class ApplicationRating
{
    public const int Min = 1;
    public const int Max = 5;

    public static bool IsValid(int? rating) => rating is >= Min and <= Max;

    public static string InvalidMessage => $"Ocena musi być liczbą od {Min} do {Max}.";
}
