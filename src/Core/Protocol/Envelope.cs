namespace EzController.Core;

public sealed record Envelope(
    string Kind,
    byte[]? Nonce = null,
    SeatChallenge[]? Seats = null,
    FidoProof? Proof = null,
    DisplayRect[]? Displays = null,
    InputEvent? Input = null,
    long Tick = 0,
    string? Label = null,
    FidoCredential? Credential = null,
    OverlayState? Overlay = null);

public sealed record SeatChallenge(string Receiver, byte[] Nonce);

public sealed record FidoProof(byte[] CredentialId, byte[] ClientData, byte[] AuthenticatorData, byte[] Signature);

public static class MessageKind
{
    public const string Hello = "hello";
    public const string About = "about";
    public const string Pair = "pair";
    public const string Busy = "busy";
    public const string Commit = "commit";
    public const string Nonce = "nonce";
    public const string Reveal = "reveal";
    public const string Confirm = "confirm";
    public const string Deny = "deny";
    public const string Session = "session";
    public const string Refused = "refused";
    public const string Challenge = "challenge";
    public const string Approve = "approve";
    public const string Ready = "ready";
    public const string Ping = "ping";
    public const string Pong = "pong";
    public const string Activity = "activity";
    public const string Enter = "enter";
    public const string Leave = "leave";
    public const string Input = "input";
    public const string Overlay = "overlay";
}
