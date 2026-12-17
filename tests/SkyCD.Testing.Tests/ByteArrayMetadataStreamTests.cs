using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.TestSupport;
using Xunit;

namespace SkyCD.Testing.Tests;

public sealed class ByteArrayMetadataStreamTests
{
    [Fact]
    public void Constructor_RejectsNullDataAndNegativeBudget()
    {
        Assert.Throws<ArgumentNullException>(() => new ByteArrayMetadataStream(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ByteArrayMetadataStream([], -1));
    }

    [Fact]
    public void Read_ChargesCumulativeBytesAndReadCount()
    {
        using var stream = new ByteArrayMetadataStream([1, 2, 3, 4, 5], budget: 10);
        var buffer = new byte[4];

        Assert.Equal(2, stream.Read(buffer, 0, 2));
        Assert.Equal(2, stream.ChargedBytes);
        Assert.Equal(1, stream.ReadCount);

        Assert.Equal(3, stream.Read(buffer, 0, buffer.Length));
        Assert.Equal(5, stream.ChargedBytes);
        Assert.Equal(2, stream.ReadCount);

        Assert.Equal(0, stream.Read(buffer, 0, buffer.Length));
        Assert.Equal(5, stream.ChargedBytes);
        Assert.Equal(2, stream.ReadCount);
    }

    [Fact]
    public void Read_ThrowsWhenTheReadWouldPassTheBudgetWithoutCharging()
    {
        using var stream = new ByteArrayMetadataStream(new byte[8], budget: 3);
        var buffer = new byte[4];

        var exception = Assert.Throws<InvalidOperationException>(() => stream.Read(buffer, 0, buffer.Length));
        Assert.Contains("budget", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, stream.ChargedBytes);
        Assert.Equal(0, stream.ReadCount);

        Assert.Equal(3, stream.Read(buffer, 0, 3));
        Assert.Equal(3, stream.ChargedBytes);
        Assert.Equal(1, stream.ReadCount);
        Assert.Throws<InvalidOperationException>(() => stream.Read(buffer, 0, 1));
        Assert.Equal(3, stream.ChargedBytes);
        Assert.Equal(1, stream.ReadCount);
    }

    [Fact]
    public void ZeroLengthRead_IsNotCharged()
    {
        using var stream = new ByteArrayMetadataStream([1, 2, 3], budget: 0);

        Assert.Equal(0, stream.Read([], 0, 0));
        Assert.Equal(0, stream.Read(Span<byte>.Empty));
        Assert.Equal(0, stream.ReadCount);
        Assert.Equal(0, stream.ChargedBytes);
    }

    [Fact]
    public async Task ReadAsync_ChargesAndHonoursCancellation()
    {
        using var stream = new ByteArrayMetadataStream([1, 2, 3, 4], budget: 4);
        var buffer = new byte[2];

        Assert.Equal(2, await stream.ReadAsync(buffer, 0, 2, CancellationToken.None));
        Assert.Equal(2, stream.ChargedBytes);
        Assert.Equal(1, stream.ReadCount);

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            stream.ReadAsync(buffer, 0, 2, cancellation.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            stream.ReadAsync(buffer.AsMemory(), cancellation.Token).AsTask());
        Assert.Equal(2, stream.ChargedBytes);
        Assert.Equal(1, stream.ReadCount);

        Assert.Equal(2, await stream.ReadAsync(buffer.AsMemory(), CancellationToken.None));
        Assert.Equal(4, stream.ChargedBytes);
        Assert.Equal(2, stream.ReadCount);
    }

    [Fact]
    public void DefaultBudget_IsSixteenMebibytes()
    {
        const int budget = 16 * 1024 * 1024;
        using var stream = new ByteArrayMetadataStream(new byte[budget + 1]);
        var buffer = new byte[budget];

        Assert.Equal(budget, stream.Read(buffer, 0, buffer.Length));
        Assert.Equal(budget, stream.ChargedBytes);
        Assert.Throws<InvalidOperationException>(() => stream.Read(buffer, 0, 1));
    }

    [Fact]
    public void Stream_IsReadOnly()
    {
        using var stream = new ByteArrayMetadataStream([1]);

        Assert.False(stream.CanWrite);
        Assert.True(stream.CanRead);
        Assert.True(stream.CanSeek);
        Assert.Throws<NotSupportedException>(() => stream.SetLength(0));
        Assert.Throws<NotSupportedException>(() => stream.Write([1], 0, 1));
    }
}
