using Xunit;

namespace EkycService.EntityFrameworkCore;

[CollectionDefinition(EkycServiceTestConsts.CollectionDefinitionName)]
public class EkycServiceEntityFrameworkCoreCollection : ICollectionFixture<EkycServiceEntityFrameworkCoreFixture>
{

}
