using System.Runtime.InteropServices;
using System.Security.Cryptography;
using EzController.Core;

namespace EzController.App;

static unsafe class SecurityKey
{
    const uint ExternalAuthenticator = 2;
    const uint RequireVerification = 1;
    const uint NoAttestation = 1;
    const uint UsbTransport = 1;
    const uint TransportVersion = 3;
    const uint TimeoutMilliseconds = 60000;
    const uint MaximumDataSize = 2048;
    const uint MaximumSignatureSize = 80;
    const int Es256 = -7;
    const int UserIdSize = 32;
    const int ChallengeSize = 32;
    const string PublicKeyType = "public-key";
    const string HashName = "SHA-256";

    public static FidoCredential Enroll(nint window)
    {
        var client = HardwareApproval.ClientData(HardwareApproval.EnrollmentType, RandomNumberGenerator.GetBytes(ChallengeSize));
        var userId = RandomNumberGenerator.GetBytes(UserIdSize);
        fixed (byte* clientBytes = client, userBytes = userId)
        fixed (char* relyingPartyId = HardwareApproval.RelyingParty, product = "EZ-Controller",
            userName = "Desk controller", keyType = PublicKeyType, hash = HashName)
        {
            var relyingParty = new WebAuthn.RelyingParty { Version = 1, Id = relyingPartyId, Name = product };
            var user = new WebAuthn.User
            {
                Version = 1, Id = userBytes, IdLength = (uint)userId.Length, Name = userName, DisplayName = userName
            };
            var algorithm = new WebAuthn.Algorithm { Version = 1, Type = keyType, Code = Es256 };
            var algorithms = new WebAuthn.NativeList { Count = 1, Items = &algorithm };
            var data = new WebAuthn.Client { Version = 1, Length = (uint)client.Length, Data = clientBytes, Hash = hash };
            var options = new WebAuthn.EnrollmentOptions
            {
                Version = 1, Timeout = TimeoutMilliseconds, Attachment = ExternalAuthenticator,
                Verification = RequireVerification, Attestation = NoAttestation
            };
            Check(WebAuthn.WebAuthNAuthenticatorMakeCredential(window, &relyingParty, &user, &algorithms, &data, &options,
                out var response));
            try
            {
                if (response == null || response->Version < TransportVersion || response->Transport != UsbTransport)
                    throw new InvalidDataException("Enroll the hardware key through its USB connection.");
                var id = Copy(response->Credential, response->CredentialLength, FidoCredential.MaximumIdSize);
                var authenticator = Copy(response->Authenticator, response->AuthenticatorLength, MaximumDataSize);
                return HardwareApproval.ReadEnrollment(authenticator, id);
            }
            finally
            {
                WebAuthn.WebAuthNFreeCredentialAttestation(response);
            }
        }
    }

    public static FidoProof Approve(nint window, FidoCredential enrolled, byte[] challenge)
    {
        var client = HardwareApproval.ClientData(HardwareApproval.ApprovalType, challenge);
        fixed (byte* clientBytes = client, keyId = enrolled.Id)
        fixed (char* relyingPartyId = HardwareApproval.RelyingParty, keyType = PublicKeyType, hash = HashName)
        {
            var allowed = new WebAuthn.Credential
            {
                Version = 1, Id = keyId, Length = (uint)enrolled.Id.Length, Type = keyType
            };
            var data = new WebAuthn.Client { Version = 1, Length = (uint)client.Length, Data = clientBytes, Hash = hash };
            var options = new WebAuthn.AssertionOptions
            {
                Version = 1, Timeout = TimeoutMilliseconds, Attachment = ExternalAuthenticator,
                Verification = RequireVerification, Allow = new WebAuthn.NativeList { Count = 1, Items = &allowed }
            };
            Check(WebAuthn.WebAuthNAuthenticatorGetAssertion(window, relyingPartyId, &data, &options, out var response));
            try
            {
                if (response == null || response->Version < 1)
                    throw new InvalidDataException("Windows returned no hardware approval.");
                var proof = new FidoProof(
                    Copy(response->Credential.Id, response->Credential.Length, FidoCredential.MaximumIdSize),
                    client,
                    Copy(response->Authenticator, response->AuthenticatorLength, MaximumDataSize),
                    Copy(response->Signature, response->SignatureLength, MaximumSignatureSize));
                HardwareApproval.Verify(enrolled, proof, challenge);
                return proof;
            }
            finally
            {
                WebAuthn.WebAuthNFreeAssertion(response);
            }
        }
    }

    static byte[] Copy(byte* source, uint size, uint limit)
    {
        if (source == null || size == 0 || size > limit)
            throw new InvalidDataException("Windows returned an invalid security-key response.");
        return new ReadOnlySpan<byte>(source, (int)size).ToArray();
    }

    static void Check(int result)
    {
        if (result >= 0)
            return;
        var name = Marshal.PtrToStringUni(WebAuthn.WebAuthNGetErrorName(result)) ?? result.ToString("X8");
        throw new InvalidOperationException("Security key approval failed (" + name + "). Use a FIDO2 key with a PIN.");
    }
}
