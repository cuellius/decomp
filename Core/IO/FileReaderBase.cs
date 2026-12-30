using System;
using System.Buffers;

namespace Decomp.Core.IO;

public abstract class FileReaderBase : IDisposable
{
#pragma warning disable CA1819
    protected byte[] Buffer { get; set; } = [];
#pragma warning restore CA1819
    public int Length { get; protected set; }

    public ReadOnlySpan<byte> AsSpan() => Buffer.AsSpan(0, Length);
    public ReadOnlySpan<byte> AsPaddedSpan() => Buffer.AsSpan(0, Length + 32);

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposing || Buffer is not { Length: > 0 })
            return;

        ArrayPool<byte>.Shared.Return(Buffer);
        Buffer = [];
    }
}

