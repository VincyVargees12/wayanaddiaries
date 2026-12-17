using System.Text.RegularExpressions;

namespace WayanadDiaries.Api.Services;

/// <summary>
/// Best-effort guard against guests and owners swapping phone numbers/emails in chat to
/// move the booking (and its 10% fee) off-platform. Catches casual attempts, not a
/// determined person spelling digits out — that's a known limitation, not a bug.
/// </summary>
public interface IContactInfoFilter
{
    bool ContainsContactInfo(string text);
}

public partial class ContactInfoFilter : IContactInfoFilter
{
    [GeneratedRegex(@"[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}")]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"(\+?\d[\d\-.\s]{5,}\d)")]
    private static partial Regex DigitSequenceRegex();

    public bool ContainsContactInfo(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;

        if (EmailRegex().IsMatch(text)) return true;

        foreach (Match match in DigitSequenceRegex().Matches(text))
        {
            var digitCount = match.Value.Count(char.IsDigit);
            if (digitCount >= 7) return true;
        }

        return false;
    }
}
