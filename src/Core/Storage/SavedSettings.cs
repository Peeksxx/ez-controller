using System.Text.Json.Serialization;

namespace EzController.Core;

public sealed record ControllerSettings(TargetRecord[] Targets, FidoCredential? Credential = null);

public sealed record TargetSettings(ControllerRecord? Controller = null);

public sealed record TargetRecord(string Name, string Address, byte[] Certificate, DisplayRect[] Displays)
{
    [JsonIgnore]
    public string Id => DeviceId.Of(Certificate);

    [JsonIgnore]
    public bool IsValid => Names.IsValid(Name) && LanAddress.TryParse(Address, out _) &&
        Certificates.IsWellFormed(Certificate) && DisplayRect.IsValidSet(Displays);
}

public sealed record ControllerRecord(string Name, byte[] Certificate, FidoCredential Credential)
{
    [JsonIgnore]
    public string Id => DeviceId.Of(Certificate);
}
