namespace Product.Domain.Common;

public static class TextRules
{
    public static DomainResult<string> Required(string? value, string fieldName, int maxLength)
    {
        var normalized = value?.Trim() ?? string.Empty;
        if (normalized.Length == 0)
            return DomainResult<string>.Failure($"{fieldName}: значение обязательно.");

        if (normalized.Length > maxLength)
            return DomainResult<string>.Failure($"{fieldName}: не более {maxLength} символов.");

        return DomainResult<string>.Success(normalized);
    }

    public static DomainResult<string?> Optional(string? value, string fieldName, int maxLength)
    {
        var normalized = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        if (normalized?.Length > maxLength)
            return DomainResult<string?>.Failure($"{fieldName}: не более {maxLength} символов.");

        return DomainResult<string?>.Success(normalized);
    }
}
