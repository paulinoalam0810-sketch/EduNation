namespace EduNation.Domain.Entities.Finance;

public sealed class FeeConcept
{
    public Guid Id { get; private set; }
    public Guid InstitutionId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string CurrencyCode { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public FeeConceptCategory Category { get; private set; }
    public decimal? DefaultAmount { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private FeeConcept() { }

    public FeeConcept(string code, string name, string currencyCode, FeeConceptCategory category, decimal? defaultAmount, string? description)
    {
        Id = Guid.NewGuid();
        CreatedAt = DateTimeOffset.UtcNow;
        IsActive = true;
        Update(code, name, currencyCode, category, defaultAmount, description);
    }

    public void Update(string code, string name, string currencyCode, FeeConceptCategory category, decimal? defaultAmount, string? description)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Trim().Length > 32)
            throw new ArgumentException("Fee concept code is required and cannot exceed 32 characters.", nameof(code));
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 120)
            throw new ArgumentException("Fee concept name is required and cannot exceed 120 characters.", nameof(name));
        if (string.IsNullOrWhiteSpace(currencyCode) || currencyCode.Trim().Length != 3
            || !currencyCode.Trim().All(char.IsAsciiLetter))
            throw new ArgumentException("Currency code must be a valid three-letter ISO code.", nameof(currencyCode));
        if (!Enum.IsDefined(category))
            throw new ArgumentOutOfRangeException(nameof(category));
        if (defaultAmount is <= 0)
            throw new ArgumentOutOfRangeException(nameof(defaultAmount), "Default amount must be greater than zero when specified.");
        if (defaultAmount.HasValue)
            defaultAmount = decimal.Round(defaultAmount.Value, 2, MidpointRounding.AwayFromZero);
        if (defaultAmount is <= 0)
            throw new ArgumentOutOfRangeException(nameof(defaultAmount), "Default amount must be at least 0.01.");

        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        CurrencyCode = currencyCode.Trim().ToUpperInvariant();
        Category = category;
        DefaultAmount = defaultAmount;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (Description?.Length > 500)
            throw new ArgumentException("Description cannot exceed 500 characters.", nameof(description));
    }

    public void Deactivate() => IsActive = false;
}
