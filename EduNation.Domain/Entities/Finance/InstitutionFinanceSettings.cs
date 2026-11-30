namespace EduNation.Domain.Entities.Finance;

public sealed class InstitutionFinanceSettings
{
    public Guid InstitutionId { get; private set; }
    public string CurrencyCode { get; private set; } = string.Empty;
    public DateTimeOffset UpdatedAt { get; private set; }

    private InstitutionFinanceSettings() { }

    public InstitutionFinanceSettings(string currencyCode)
    {
        InstitutionId = Guid.Empty;
        UpdateCurrency(currencyCode);
    }

    public void UpdateCurrency(string currencyCode)
    {
        if (string.IsNullOrWhiteSpace(currencyCode) || currencyCode.Trim().Length != 3
            || !currencyCode.Trim().All(char.IsAsciiLetter))
            throw new ArgumentException("Currency code must be a valid three-letter ISO code.", nameof(currencyCode));

        CurrencyCode = currencyCode.Trim().ToUpperInvariant();
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
