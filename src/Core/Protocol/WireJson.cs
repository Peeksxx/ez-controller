using System.Text.Json;
using System.Text.Json.Serialization;

namespace EzController.Core;

[JsonSerializable(typeof(Envelope))]
[JsonSerializable(typeof(TargetSettings))]
[JsonSerializable(typeof(ControllerSettings))]
[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    AllowDuplicateProperties = false,
    RespectNullableAnnotations = true,
    RespectRequiredConstructorParameters = true)]
internal partial class WireJson : JsonSerializerContext;
