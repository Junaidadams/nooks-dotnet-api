namespace NooksApi.Tests.Infrastructure;

public sealed class UnbufferedStream : MemoryStream
{
    public UnbufferedStream(byte[] bytes)
        : base(bytes)
    {
    }

    public override bool CanSeek => false;

    public override long Length => throw new NotSupportedException();
}
