namespace Clinora.Entities.Common;

/// <summary>Turkish national identity number (TCKN) checksum rules.</summary>
public static class NationalIdNumber
{
    public const int Length = 11;

    public static bool IsValid(string? value)
    {
        if (value is not { Length: Length } || value[0] == '0' || !value.All(char.IsAsciiDigit))
        {
            return false;
        }

        return Complete(value[..9]) == value;
    }

    /// <summary>Appends the two check digits to a nine digit prefix.</summary>
    public static string Complete(string nineDigits)
    {
        if (nineDigits is not { Length: 9 } || nineDigits[0] == '0' || !nineDigits.All(char.IsAsciiDigit))
        {
            throw new ArgumentException("A nine digit prefix not starting with zero is required.", nameof(nineDigits));
        }

        var digits = nineDigits.Select(c => c - '0').ToArray();
        var odd = digits[0] + digits[2] + digits[4] + digits[6] + digits[8];
        var even = digits[1] + digits[3] + digits[5] + digits[7];
        var tenth = (((odd * 7) - even) % 10 + 10) % 10;
        var eleventh = (odd + even + tenth) % 10;
        return $"{nineDigits}{tenth}{eleventh}";
    }
}
