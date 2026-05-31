using System.Threading.Tasks;

namespace EkycService.Registration;

public interface IFaceTemplateProvider
{
    Task<byte[]> ExtractTemplateAsync(byte[] imageBytes);
}
