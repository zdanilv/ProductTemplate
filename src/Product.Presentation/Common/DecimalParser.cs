using System.Globalization;

namespace Product.Presentation.Common;

public static class DecimalParser
{
    public static bool TryParse(string? text, out decimal value)
    {
        var normalized = text?.Trim().Replace(',', '.') ?? string.Empty;
        return decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
    }
}
