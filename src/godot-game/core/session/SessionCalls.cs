using System;

namespace KingdomZombies.Core.Session;

/// <summary>
/// Keeps the internal run operations callable on the session itself, so the callers of
/// <see cref="FoundationSession"/> stay unchanged while the work lives in the session components.
/// </summary>
internal static class SessionCalls
{
    internal static byte[] CaptureRunSnapshot(this FoundationSession session)
    {
        return session.Persistence.CaptureRunSnapshot();
    }

    internal static bool TryRestoreRunSnapshot(this FoundationSession session, ReadOnlySpan<byte> data,
            out string? error)
    {
        return session.Persistence.TryRestoreRunSnapshot(data: data, error: out error);
    }
}
