using EduNation.Domain.Entities;

namespace EduNation.Application.Tests;

public sealed class InstitutionEntityTests
{
    [Fact]
    public void UpdateProfile_NormalizesOptionalContactFieldsAndPreservesIdentity()
    {
        var institution = new Institution(" Colegio ", " colegio-01 ");
        var id = institution.Id;
        var code = institution.Code;
        var createdAt = institution.CreatedAt;

        institution.UpdateProfile(
            " Colegio Nuevo ", " contacto@colegio.edu ", " +1 809 555 0101 ",
            " https://colegio.edu ", " Calle Principal 10 ", " Santo Domingo Este ",
            " Santo Domingo ", " República Dominicana ");

        Assert.Equal(id, institution.Id);
        Assert.Equal(code, institution.Code);
        Assert.Equal(createdAt, institution.CreatedAt);
        Assert.Equal("Colegio Nuevo", institution.Name);
        Assert.Equal("contacto@colegio.edu", institution.ContactEmail);
        Assert.Equal("+1 809 555 0101", institution.Phone);
        Assert.Equal("https://colegio.edu", institution.Website);
        Assert.Equal("Calle Principal 10", institution.Address);
        Assert.Equal("Santo Domingo Este", institution.City);
        Assert.Equal("Santo Domingo", institution.Province);
        Assert.Equal("República Dominicana", institution.Country);
    }

    [Fact]
    public void UpdateProfile_ClearsOptionalFieldsWhenBlank()
    {
        var institution = new Institution("Colegio", "COLEGIO-01");
        institution.UpdateProfile("Colegio", "contacto@colegio.edu", "8095550101",
            "https://colegio.edu", "Calle 1", "Santo Domingo", "Santo Domingo", "RD");

        institution.UpdateProfile("Colegio", null, " ", null, null, null, null, null);

        Assert.Null(institution.ContactEmail);
        Assert.Null(institution.Phone);
        Assert.Null(institution.Website);
        Assert.Null(institution.Address);
        Assert.Null(institution.City);
        Assert.Null(institution.Province);
        Assert.Null(institution.Country);
    }

    [Theory]
    [InlineData("", null, null, null, null, null, null, null)]
    [InlineData("A name longer than 150 characters A name longer than 150 characters A name longer than 150 characters A name longer than 150 characters A name longer than 150 characters A name longer than 150 characters", null, null, null, null, null, null, null)]
    [InlineData("Colegio", "not-an-email", null, null, null, null, null, null)]
    [InlineData("Colegio", null, null, "ftp://colegio.edu", null, null, null, null)]
    public void UpdateProfile_RejectsInvalidValues(
        string name, string? email, string? phone, string? website,
        string? address, string? city, string? province, string? country)
    {
        var institution = new Institution("Colegio", "COLEGIO-01");
        Assert.Throws<ArgumentException>(() => institution.UpdateProfile(
            name, email, phone, website, address, city, province, country));
    }
}
