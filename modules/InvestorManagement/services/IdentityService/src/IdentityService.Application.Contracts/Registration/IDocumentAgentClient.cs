using System.IO;
using System.Threading.Tasks;

namespace IdentityService.Registration;

public interface IDocumentAgentClient
{
    Task<OcrIdentityResultDto> ExtractIdentityDocumentAsync(Stream fileStream, string fileName);
}
