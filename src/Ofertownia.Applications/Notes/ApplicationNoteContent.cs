namespace Ofertownia.Applications.Notes;

/// <summary>Content of an employer's note on an application, after trimming both ends.</summary>
public static class ApplicationNoteContent
{
    public const int MaxLength = 1000;

    /// <summary>Validation message for the trimmed content, or <c>null</c> when it is valid.</summary>
    public static string? Validate(string content)
    {
        if (content.Length is 0 or > MaxLength)
        {
            return $"Treść notatki musi mieć od 1 do {MaxLength} znaków.";
        }

        // Postgres text columns cannot store the NUL character.
        return content.Contains('\0') ? "Treść notatki zawiera niedozwolony znak NUL." : null;
    }
}
