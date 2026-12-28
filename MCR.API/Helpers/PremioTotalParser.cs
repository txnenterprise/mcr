using System.Globalization;

namespace MCR.API.Helpers;

public static class PremioSnapshotOrigem
{
    public const string Digitado = "DIGITADO";
    public const string BackfillDigitado = "BACKFILL_DIGITADO";
    public const string BackfillCalculado = "BACKFILL_CALCULADO";
    public const string Corrigido = "CORRIGIDO";
}

public static class PremioTotalParser
{
    public static decimal? Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;

        var s = value.Trim();
        if (s.StartsWith("R$", StringComparison.OrdinalIgnoreCase))
            s = s[2..].Trim();
        s = s.Replace(" ", string.Empty);
        if (s.Length == 0) return null;

        foreach (var c in s)
        {
            if (!char.IsDigit(c) && c != '.' && c != ',' && c != '-') return null;
        }
        if (s.Count(c => c == '-') > 1 || (s.Contains('-') && !s.StartsWith('-'))) return null;

        string normalized;
        if (s.Contains(','))
        {
            normalized = s.Replace(".", string.Empty).Replace(',', '.');
        }
        else if (s.Contains('.'))
        {
            var firstDot = s.IndexOf('.');
            var fracLen = s.Length - firstDot - 1;
            var dots = s.Count(c => c == '.');
            normalized = (dots > 1 || fracLen == 3) ? s.Replace(".", string.Empty) : s;
        }
        else
        {
            normalized = s;
        }

        if (!decimal.TryParse(normalized, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var result))
            return null;

        return Math.Round(result, 2, MidpointRounding.AwayFromZero);
    }
}
