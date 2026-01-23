using InvestorProfileService.Investors;
using Riok.Mapperly.Abstractions;
using Volo.Abp.Mapperly;

namespace InvestorProfileService;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public partial class InvestorProfileServiceApplicationMappers : MapperBase<Investor, InvestorDto>
{
    /// <summary>
    /// Maps an <see cref="Investor"/> aggregate root to <see cref="InvestorDto"/>.
    /// </summary>
    public override partial InvestorDto Map(Investor source);

    /// <summary>
    /// Maps an <see cref="Investor"/> aggregate root to an existing <see cref="InvestorDto"/> instance.
    /// </summary>
    public override partial void Map(Investor source, InvestorDto destination);

    /// <summary>
    /// Maps the <see cref="Address"/> value object to <see cref="AddressDto"/>.
    /// This allows Mapperly to also map the nested address inside <see cref="Investor"/>.
    /// </summary>
    public partial AddressDto Map(Address source);
}
