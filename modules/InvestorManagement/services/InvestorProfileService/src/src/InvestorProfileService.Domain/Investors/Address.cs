using System.Collections.Generic;
using Volo.Abp.Domain.Values;

namespace InvestorProfileService.Investors;

/// <summary>
/// Value object representing an address
/// </summary>
public class Address : ValueObject
{
    public string Street { get; private set; }
    public string City { get; private set; }
    public string Province { get; private set; }
    public string PostalCode { get; private set; }
    public string Country { get; private set; }

    private Address()
    {
        // For EF Core
        Street = string.Empty;
        City = string.Empty;
        Province = string.Empty;
        PostalCode = string.Empty;
        Country = string.Empty;
    }

    public Address(
        string street,
        string city,
        string province,
        string postalCode,
        string country)
    {
        Street = street;
        City = city;
        Province = province;
        PostalCode = postalCode;
        Country = country;
    }

    protected override IEnumerable<object> GetAtomicValues()
    {
        yield return Street;
        yield return City;
        yield return Province;
        yield return PostalCode;
        yield return Country;
    }
}
