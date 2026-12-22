using System.Runtime.InteropServices;

namespace EzController.App;

static unsafe class WebAuthn
{
    [StructLayout(LayoutKind.Sequential)]
    public struct RelyingParty
    {
        public uint Version;
        public char* Id;
        public char* Name;
        public char* Icon;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct User
    {
        public uint Version;
        public uint IdLength;
        public byte* Id;
        public char* Name;
        public char* Icon;
        public char* DisplayName;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Algorithm
    {
        public uint Version;
        public char* Type;
        public int Code;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct NativeList
    {
        public uint Count;
        public void* Items;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Client
    {
        public uint Version;
        public uint Length;
        public byte* Data;
        public char* Hash;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Credential
    {
        public uint Version;
        public uint Length;
        public byte* Id;
        public char* Type;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct EnrollmentOptions
    {
        public uint Version;
        public uint Timeout;
        public NativeList Exclude;
        public NativeList Extensions;
        public uint Attachment;
        public int Resident;
        public uint Verification;
        public uint Attestation;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct AssertionOptions
    {
        public uint Version;
        public uint Timeout;
        public NativeList Allow;
        public NativeList Extensions;
        public uint Attachment;
        public uint Verification;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Attestation
    {
        public uint Version;
        public char* Format;
        public uint AuthenticatorLength;
        public byte* Authenticator;
        public uint AttestationLength;
        public byte* Response;
        public uint DecodeType;
        public void* Decoded;
        public uint ObjectLength;
        public byte* Object;
        public uint CredentialLength;
        public byte* Credential;
        public NativeList Extensions;
        public uint Transport;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Assertion
    {
        public uint Version;
        public uint AuthenticatorLength;
        public byte* Authenticator;
        public uint SignatureLength;
        public byte* Signature;
        public Credential Credential;
    }

    [DllImport("webauthn.dll", ExactSpelling = true)]
    public static extern int WebAuthNAuthenticatorMakeCredential(nint window, RelyingParty* rp, User* user,
        NativeList* algorithms, Client* client, EnrollmentOptions* options, out Attestation* response);

    [DllImport("webauthn.dll", ExactSpelling = true)]
    public static extern int WebAuthNAuthenticatorGetAssertion(nint window, char* rp, Client* client,
        AssertionOptions* options, out Assertion* response);

    [DllImport("webauthn.dll", ExactSpelling = true)]
    public static extern void WebAuthNFreeCredentialAttestation(Attestation* response);

    [DllImport("webauthn.dll", ExactSpelling = true)]
    public static extern void WebAuthNFreeAssertion(Assertion* response);

    [DllImport("webauthn.dll", ExactSpelling = true)]
    public static extern nint WebAuthNGetErrorName(int result);
}
