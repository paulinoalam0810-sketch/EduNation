namespace EduNation.Domain.Entities
{
    public class Institution
    {
        public Guid Id { get; private set; }
        public string Name { get; private set; } = string.Empty;
        public string Code { get; private set; } = string.Empty;
        public string? ContactEmail { get; private set; }
        public string? Phone { get; private set; }
        public string? Website { get; private set; }
        public string? Address { get; private set; }
        public string? City { get; private set; }
        public string? Province { get; private set; }
        public string? Country { get; private set; }
        public DateTimeOffset CreatedAt { get; private set; }
        public bool IsActive { get; private set; }

        public Institution(string name, string code) : this(Guid.NewGuid(), name, code)
        {
        }

        public Institution(Guid id, string name, string code)
        {
            if (id == Guid.Empty)
                throw new ArgumentException("Institution id cannot be empty.", nameof(id));

            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Institution name cannot be empty.", nameof(name));

            if (string.IsNullOrWhiteSpace(code))
                throw new ArgumentException("Institution code cannot be empty.", nameof(code));

            Id = id;
            Name = name.Trim();
            Code = code.Trim().ToUpperInvariant();
            CreatedAt = DateTimeOffset.UtcNow;
            IsActive = true;
        }

        public void UpdateProfile(
            string name,
            string? contactEmail,
            string? phone,
            string? website,
            string? address,
            string? city,
            string? province,
            string? country)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Institution name cannot be empty.", nameof(name));
            if (name.Trim().Length > 150)
                throw new ArgumentException("Institution name cannot exceed 150 characters.", nameof(name));

            ContactEmail = NormalizeOptional(contactEmail, 254, nameof(contactEmail));
            if (ContactEmail is not null
                && (!ContactEmail.Contains('@', StringComparison.Ordinal)
                    || ContactEmail.StartsWith('@') || ContactEmail.EndsWith('@')))
                throw new ArgumentException("A valid contact email is required.", nameof(contactEmail));

            Phone = NormalizeOptional(phone, 30, nameof(phone));
            Website = NormalizeOptional(website, 200, nameof(website));
            if (Website is not null
                && (!Uri.TryCreate(Website, UriKind.Absolute, out var websiteUri)
                    || websiteUri.Scheme is not ("http" or "https")))
                throw new ArgumentException("Website must be a valid HTTP or HTTPS URL.", nameof(website));

            Address = NormalizeOptional(address, 250, nameof(address));
            City = NormalizeOptional(city, 100, nameof(city));
            Province = NormalizeOptional(province, 100, nameof(province));
            Country = NormalizeOptional(country, 100, nameof(country));
            Name = name.Trim();
        }

        public void Deactivate()
        {
            IsActive = false;
        }

        private static string? NormalizeOptional(string? value, int maxLength, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            var normalized = value.Trim();
            if (normalized.Length > maxLength)
                throw new ArgumentException($"Value cannot exceed {maxLength} characters.", parameterName);
            return normalized;
        }

        private Institution()
        {
        }
    }
}
