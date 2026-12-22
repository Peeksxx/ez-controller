namespace EzController.Core;

public sealed record PairPrompt(string Controller, FidoCredential Credential, string Code, string? Replaces, bool KeyChanged,
    Task<bool> PeerDecision);
