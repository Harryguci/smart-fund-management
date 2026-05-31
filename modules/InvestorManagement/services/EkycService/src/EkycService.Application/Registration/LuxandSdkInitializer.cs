using System;
using Luxand;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EkycService.Registration;

public class LuxandSdkInitializer : IDisposable
{
    private readonly object _lock = new();
    private readonly LuxandSettings _settings;
    private readonly ILogger<LuxandSdkInitializer> _logger;
    private bool _initialized;

    public LuxandSdkInitializer(IOptions<LuxandSettings> settings, ILogger<LuxandSdkInitializer> logger)
    {
        _settings = settings.Value;
        _logger = logger;
        Initialize();
    }

    public void EnsureInitialized()
    {
        if (!_initialized)
        {
            throw new InvalidOperationException("Luxand SDK is not initialized.");
        }
    }

    private void Initialize()
    {
        lock (_lock)
        {
            if (_initialized)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(_settings.LicenseKey))
            {
                _logger.LogWarning("Luxand license key is not configured.");
                return;
            }

            var activate = FSDK.ActivateLibrary(_settings.LicenseKey);
            if (activate != FSDK.FSDKE_OK)
            {
                throw new InvalidOperationException($"Failed to activate Luxand SDK. Error code: {activate}");
            }

            var initialize = FSDK.InitializeLibrary();
            if (initialize != FSDK.FSDKE_OK)
            {
                throw new InvalidOperationException($"Failed to initialize Luxand SDK. Error code: {initialize}");
            }

            _initialized = true;
        }
    }

    public void Dispose()
    {
        lock (_lock)
        {
            if (_initialized)
            {
                FSDK.FinalizeLibrary();
                _initialized = false;
            }
        }
    }
}
