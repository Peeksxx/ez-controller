using System.Buffers.Binary;
using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace EzController.Core;

public static class HardwareApproval
{
    public const string RelyingParty = "ez-controller.localhost";
    public const string EnrollmentType = "webauthn.create";
    public const string ApprovalType = "webauthn.get";
    const string Origin = "https://ez-controller.localhost";

    const int HashSize = 32;
    const int FlagsOffset = HashSize;
    const int AssertionSize = 37;
    const int IdLengthOffset = 53;
    const int IdOffset = 55;
    const int MaximumDataSize = 2048;
    const byte VerifiedNewCredential = 0x45;
    const byte VerifiedAssertion = 0x05;

    static readonly byte[] RelyingPartyHash = SHA256.HashData(Encoding.UTF8.GetBytes(RelyingParty));

    public static byte[] Challenge(string laptop, SeatChallenge[] seats)
    {
        if (seats.Length is < 1 or > Limits.Targets)
            throw new InvalidDataException("Invalid target count.");

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData("ez-controller/approval/1\0"u8);
        hash.AppendData(DeviceId.Bytes(laptop));
        hash.AppendData([(byte)seats.Length]);
        var previous = "";
        foreach (var seat in seats)
        {
            if (seat is null || string.CompareOrdinal(previous, seat.Receiver) >= 0 || !Nonce.IsValid(seat.Nonce))
                throw new InvalidDataException("Invalid target challenge list.");
            hash.AppendData(DeviceId.Bytes(seat.Receiver));
            hash.AppendData(seat.Nonce);
            previous = seat.Receiver;
        }
        return hash.GetHashAndReset();
    }

    public static byte[] ClientData(string type, ReadOnlySpan<byte> challenge) =>
        JsonSerializer.SerializeToUtf8Bytes(new
        {
            type,
            challenge = Base64Url.EncodeToString(challenge),
            origin = Origin,
            crossOrigin = false
        });

    public static FidoCredential ReadEnrollment(ReadOnlySpan<byte> data, byte[] credentialId)
    {
        if (data.Length is <= IdOffset or > MaximumDataSize || !data[..HashSize].SequenceEqual(RelyingPartyHash) ||
            data[FlagsOffset] != VerifiedNewCredential || credentialId.Length is < 1 or > FidoCredential.MaximumIdSize)
            throw new InvalidDataException("The security key did not return a verified, device-bound credential.");

        var length = BinaryPrimitives.ReadUInt16BigEndian(data[IdLengthOffset..IdOffset]);
        if (length != credentialId.Length || data.Length <= IdOffset + length ||
            !data.Slice(IdOffset, length).SequenceEqual(credentialId))
            throw new InvalidDataException("Invalid credential identifier.");

        var (x, y) = new CoseKey(data[(IdOffset + length)..]).Read();
        var credential = new FidoCredential(credentialId, x, y);
        credential.Validate();
        return credential;
    }

    public static ECDsa PublicKey(FidoCredential key) =>
        ECDsa.Create(new ECParameters { Curve = ECCurve.NamedCurves.nistP256, Q = new ECPoint { X = key.X, Y = key.Y } });

    public static void Verify(FidoCredential enrolled, FidoProof proof, byte[] challenge)
    {
        if (proof.CredentialId is null || !CryptographicOperations.FixedTimeEquals(proof.CredentialId, enrolled.Id) ||
            proof.AuthenticatorData?.Length != AssertionSize ||
            proof.ClientData?.Length is not (> 0 and <= MaximumDataSize) ||
            proof.Signature?.Length is not (>= 8 and <= 80))
            throw new InvalidDataException("Invalid hardware-key approval.");

        var data = proof.AuthenticatorData;
        if (!data.AsSpan(0, HashSize).SequenceEqual(RelyingPartyHash) || data[FlagsOffset] != VerifiedAssertion)
            throw new InvalidDataException("Use the enrolled hardware key with its PIN or other user verification.");
        if (!IsExpectedClientData(proof.ClientData, challenge))
            throw new InvalidDataException("The hardware-key approval does not match this connection.");

        Span<byte> signed = stackalloc byte[AssertionSize + HashSize];
        data.CopyTo(signed);
        SHA256.HashData(proof.ClientData, signed[AssertionSize..]);
        using var key = PublicKey(enrolled);
        if (!key.VerifyData(signed, proof.Signature, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence))
            throw new InvalidDataException("The hardware-key signature is invalid.");
    }

    static bool IsExpectedClientData(byte[] data, byte[] challenge)
    {
        using var json = JsonDocument.Parse(data, new JsonDocumentOptions { MaxDepth = 4 });
        var client = json.RootElement;
        return client.ValueKind == JsonValueKind.Object && !HasDuplicates(client) &&
            Matches(client, "type", ApprovalType) && Matches(client, "origin", Origin) &&
            Matches(client, "challenge", Base64Url.EncodeToString(challenge)) &&
            (!client.TryGetProperty("crossOrigin", out var cross) || cross.ValueKind == JsonValueKind.False) &&
            !client.TryGetProperty("topOrigin", out _);
    }

    static bool HasDuplicates(JsonElement data)
    {
        var names = new HashSet<string>(StringComparer.Ordinal);
        return data.EnumerateObject().Any(property => !names.Add(property.Name));
    }

    static bool Matches(JsonElement data, string property, string expected) =>
        data.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String &&
        value.GetString() == expected;
}
