namespace EzController.Core;

public sealed record FidoCredential(byte[] Id, byte[] X, byte[] Y)
{
    public const int CoordinateSize = 32;
    public const int MaximumIdSize = 1024;

    public void Validate()
    {
        if (Id?.Length is not (> 0 and <= MaximumIdSize) || X?.Length != CoordinateSize || Y?.Length != CoordinateSize)
            throw new InvalidDataException("Invalid hardware credential.");
        using var key = HardwareApproval.PublicKey(this);
    }

    public bool IsSameKey(FidoCredential other) =>
        Id.AsSpan().SequenceEqual(other.Id) && X.AsSpan().SequenceEqual(other.X) && Y.AsSpan().SequenceEqual(other.Y);
}
