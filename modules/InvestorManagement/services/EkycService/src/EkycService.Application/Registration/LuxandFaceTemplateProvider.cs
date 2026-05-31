using System;
using System.Threading.Tasks;
using Luxand;
using Microsoft.Extensions.Logging;

namespace EkycService.Registration;

public class LuxandFaceTemplateProvider : IFaceTemplateProvider, IFaceVerificationProvider
{
    private readonly LuxandSdkInitializer _initializer;
    private readonly LuxandSettings _settings;
    private readonly ILogger<LuxandFaceTemplateProvider> _logger;
    private float? _threshold;

    public LuxandFaceTemplateProvider(
        LuxandSdkInitializer initializer,
        Microsoft.Extensions.Options.IOptions<LuxandSettings> settings,
        ILogger<LuxandFaceTemplateProvider> logger)
    {
        _initializer = initializer;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<byte[]> ExtractTemplateAsync(byte[] imageBytes)
    {
        _initializer.EnsureInitialized();
        return await Task.Run(() =>
        {
            var imageHandle = LoadImage(imageBytes);
            try
            {
                var face = DetectFace(imageHandle);
                var position = new FSDK.TFacePosition
                {
                    xc = face.xc,
                    yc = face.yc,
                    w = face.w,
                    angle = face.angle
                };

                var result = FSDK.GetFaceTemplateInRegion(imageHandle, ref position, out var template);
                if (result != FSDK.FSDKE_OK || template == null || template.Length == 0)
                {
                    throw new InvalidOperationException($"Failed to extract face template. Error code: {result}");
                }

                return template;
            }
            finally
            {
                FSDK.FreeImage(imageHandle);
            }
        });
    }

    public async Task<float> VerifyAsync(byte[] referenceTemplate, byte[] liveImageBytes)
    {
        var liveTemplate = await ExtractTemplateAsync(liveImageBytes);
        return MatchTemplates(referenceTemplate, liveTemplate);
    }

    public float GetMatchingThreshold()
    {
        if (_threshold.HasValue)
        {
            return _threshold.Value;
        }

        _initializer.EnsureInitialized();
        var threshold = 0f;
        var result = FSDK.GetMatchingThresholdAtFAR(_settings.FARThreshold, ref threshold);
        _threshold = result == FSDK.FSDKE_OK ? threshold : 0.5f;
        return _threshold.Value;
    }

    private float MatchTemplates(byte[] template1, byte[] template2)
    {
        var similarity = 0f;
        var result = FSDK.MatchFaces(ref template1, ref template2, ref similarity);
        if (result != FSDK.FSDKE_OK)
        {
            _logger.LogWarning("Luxand template matching failed with code {Code}", result);
            return 0f;
        }

        return similarity;
    }

    private static int LoadImage(byte[] imageBytes)
    {
        var imageHandle = 0;
        var result = FSDK.LoadImageFromJpegBuffer(ref imageHandle, imageBytes, imageBytes.Length);
        if (result == FSDK.FSDKE_OK)
        {
            return imageHandle;
        }

        result = FSDK.LoadImageFromPngBuffer(ref imageHandle, imageBytes, imageBytes.Length);
        if (result == FSDK.FSDKE_OK)
        {
            return imageHandle;
        }

        throw new InvalidOperationException($"Failed to load face image. Error code: {result}");
    }

    private static FSDK.TFacePosition DetectFace(int imageHandle)
    {
        var count = 0;
        FSDK.TFacePosition[] positions;
        var result = FSDK.DetectMultipleFaces(
            imageHandle,
            ref count,
            out positions,
            10 * FSDK.sizeofTFacePosition);

        if ((result != FSDK.FSDKE_OK && result != FSDK.FSDKE_FACE_NOT_FOUND) || count == 0 || positions == null)
        {
            throw new InvalidOperationException("No face detected in the image.");
        }

        return positions[0];
    }
}
