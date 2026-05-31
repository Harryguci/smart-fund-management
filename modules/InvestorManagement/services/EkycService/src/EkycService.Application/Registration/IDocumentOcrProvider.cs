using System.IO;
using System.Threading.Tasks;

namespace EkycService.Registration;

public interface IDocumentOcrProvider
{
    Task<RegistrationOcrDataDto> ExtractIdentityDocumentAsync(Stream fileStream, string fileName);
}
