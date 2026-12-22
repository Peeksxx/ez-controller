namespace EzController.Core;

ref struct CoseKey(ReadOnlySpan<byte> encoded)
{
    const byte MapOfFive = 0xa5;
    const byte ByteString = 0x58;
    const byte KeyTypeLabel = 0x01;
    const byte KeyTypeEc2 = 0x02;
    const byte AlgorithmLabel = 0x03;
    const byte AlgorithmEs256 = 0x26;
    const byte CurveLabel = 0x20;
    const byte CurveP256 = 0x01;
    const byte XLabel = 0x21;
    const byte YLabel = 0x22;
    const int FieldCount = 5;

    ReadOnlySpan<byte> remaining = encoded;

    public (byte[] X, byte[] Y) Read()
    {
        Require(MapOfFive);
        var labels = new HashSet<byte>();
        byte[]? x = null;
        byte[]? y = null;
        for (var field = 0; field < FieldCount; field++)
        {
            var label = Take();
            if (!labels.Add(label))
                throw Unsupported();
            switch (label)
            {
                case KeyTypeLabel: Require(KeyTypeEc2); break;
                case AlgorithmLabel: Require(AlgorithmEs256); break;
                case CurveLabel: Require(CurveP256); break;
                case XLabel: x = Coordinate(); break;
                case YLabel: y = Coordinate(); break;
                default: throw Unsupported();
            }
        }
        if (!remaining.IsEmpty || x is null || y is null)
            throw Unsupported();
        return (x, y);
    }

    byte[] Coordinate()
    {
        Require(ByteString);
        Require(FidoCredential.CoordinateSize);
        if (remaining.Length < FidoCredential.CoordinateSize)
            throw Unsupported();
        var value = remaining[..FidoCredential.CoordinateSize].ToArray();
        remaining = remaining[FidoCredential.CoordinateSize..];
        return value;
    }

    void Require(int expected)
    {
        if (Take() != expected)
            throw Unsupported();
    }

    byte Take()
    {
        if (remaining.IsEmpty)
            throw Unsupported();
        var value = remaining[0];
        remaining = remaining[1..];
        return value;
    }

    static InvalidDataException Unsupported() => new("The key must support ES256 hardware credentials.");
}
