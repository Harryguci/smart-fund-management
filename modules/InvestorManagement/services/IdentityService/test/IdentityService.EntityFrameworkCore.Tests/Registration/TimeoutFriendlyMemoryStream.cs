using System;
using System.IO;

namespace IdentityService;

/// <summary>
/// <see cref="MemoryStream"/> does not support <see cref="Stream.ReadTimeout"/>; HttpClient content may read it and fail tests.
/// </summary>
internal sealed class TimeoutFriendlyMemoryStream : MemoryStream
{
    public TimeoutFriendlyMemoryStream(byte[] buffer)
        : base(buffer, writable: false)
    {
    }

    public override bool CanTimeout => true;

    public override int ReadTimeout
    {
        get => System.Threading.Timeout.Infinite;
        set { }
    }

    public override int WriteTimeout
    {
        get => System.Threading.Timeout.Infinite;
        set { }
    }
}
