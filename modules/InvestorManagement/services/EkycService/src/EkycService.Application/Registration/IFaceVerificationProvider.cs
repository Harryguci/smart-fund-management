using System.Threading.Tasks;

namespace EkycService.Registration;

public interface IFaceVerificationProvider
{
    Task<float> VerifyAsync(byte[] referenceTemplate, byte[] liveImageBytes);
    float GetMatchingThreshold();
}
