using System.Text;
using Ebanking.SharedKernel.Primitives;

namespace Ebanking.SharedKernel.ValueObjects;

public sealed class Iban : ValueObject
{
    public string Value { get; }
    public string CountryCode => Value[..2];
    public bool IsIranian => CountryCode == "IR";

    private Iban(string value) => Value = value;

    public static Iban Create(string raw)
    {
        var normalized = new string((raw ?? string.Empty).Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
        if (normalized.Length < 15 || normalized.Length > 34)
            throw new ArgumentException("IBAN length invalid.", nameof(raw));
        if (!normalized.All(c => char.IsLetterOrDigit(c)))
            throw new ArgumentException("IBAN contains invalid characters.", nameof(raw));
        if (!IsValidChecksum(normalized))
            throw new ArgumentException("IBAN checksum invalid.", nameof(raw));
        return new Iban(normalized);
    }

    public static Iban GenerateIranian(string bbanWithoutCheck)
    {
        // Iranian IBANs contain IR + 2 check digits + a 22 digit BBAN.
        var digits = new string(bbanWithoutCheck.Where(char.IsDigit).ToArray());
        if (digits.Length != 22)
            throw new ArgumentException("Iranian BBAN must be 22 digits.", nameof(bbanWithoutCheck));
        var check = CalculateCheckDigits("IR", digits);
        return Create($"IR{check}{digits}");
    }

    public static bool TryCreate(string raw, out Iban? iban)
    {
        try { iban = Create(raw); return true; }
        catch { iban = null; return false; }
    }

    private static string CalculateCheckDigits(string country, string bban)
    {
        for (var i = 0; i < 100; i++)
        {
            var candidate = $"{country}{i:00}{bban}";
            if (IsValidChecksum(candidate)) return i.ToString("00");
        }
        throw new InvalidOperationException("Unable to calculate IBAN check digits.");
    }

    private static bool IsValidChecksum(string iban)
    {
        var rearranged = iban[4..] + iban[..4];
        var sb = new StringBuilder();
        foreach (var c in rearranged)
        {
            if (char.IsDigit(c)) sb.Append(c);
            else sb.Append(c - 'A' + 10);
        }

        // mod 97 for large number
        var remainder = 0;
        foreach (var ch in sb.ToString())
            remainder = (remainder * 10 + (ch - '0')) % 97;
        return remainder == 1;
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;
}
