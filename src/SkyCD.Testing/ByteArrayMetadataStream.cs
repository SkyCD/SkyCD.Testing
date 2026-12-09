using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace SkyCD.TestSupport;

/// <summary>A seekable fixture stream with the same cumulative read accounting as the metadata host.</summary>
public sealed class ByteArrayMetadataStream : Stream
{
    private readonly MemoryStream source;
    private readonly long budget;

    public ByteArrayMetadataStream(byte[] data, long budget = 16 * 1024 * 1024)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentOutOfRangeException.ThrowIfNegative(budget);
        source = new MemoryStream(data, writable: false);
        this.budget = budget;
    }

    public long ChargedBytes { get; private set; }
    public int ReadCount { get; private set; }
    public override bool CanRead => source.CanRead;
    public override bool CanSeek => source.CanSeek;
    public override bool CanWrite => false;
    public override long Length => source.Length;
    public override long Position { get => source.Position; set => source.Position = value; }

    public override long Seek(long offset, SeekOrigin origin) => source.Seek(offset, origin);

    public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));

    public override int Read(Span<byte> buffer)
    {
        var count = (int)Math.Min(buffer.Length, Math.Max(0, Length - Position));
        if (count > budget - ChargedBytes)
            throw new InvalidOperationException("The source read budget is exhausted.");

        if (count == 0) return 0;
        ChargedBytes += count;
        ReadCount++;
        return source.Read(buffer[..count]);
    }

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(Read(buffer.Span));
    }

    public override void Flush() => source.Flush();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

    protected override void Dispose(bool disposing)
    {
        if (disposing) source.Dispose();
        base.Dispose(disposing);
    }
}
