using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace EzController.Core;

public sealed class SettingsStore
{
    const string RoleFile = "role.txt";
    const string ControllerFile = "desk.json";
    const string TargetFile = "receiver.json";
    const int MaximumFileSize = 131072;

    public SettingsStore(string role)
    {
        Role = role;
        Folder = Path.Combine(Root, role);
        Directory.CreateDirectory(Folder);
    }

    static string Root =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ez-controller");

    public string Role { get; }

    public string Folder { get; }

    public static string? ReadRole()
    {
        var path = Path.Combine(Root, RoleFile);
        if (!File.Exists(path))
            return null;
        var role = File.ReadAllText(path).Trim();
        return role is Core.Role.Controller or Core.Role.Target ? role : null;
    }

    public static void WriteRole(string role)
    {
        Directory.CreateDirectory(Root);
        File.WriteAllText(Path.Combine(Root, RoleFile), role);
    }

    public ControllerSettings ReadController()
    {
        try
        {
            return Read(ControllerFile, WireJson.Default.ControllerSettings) ?? new ControllerSettings([]);
        }
        catch (Exception error) when (IsDamage(error))
        {
            var recovered = new ControllerSettings([], RecoverCredential());
            Retire(ControllerFile);
            WriteController(recovered);
            return recovered;
        }
    }

    public TargetSettings ReadTarget()
    {
        try
        {
            return Read(TargetFile, WireJson.Default.TargetSettings) ?? new TargetSettings();
        }
        catch (Exception error) when (IsDamage(error))
        {
            Retire(TargetFile);
            return new TargetSettings();
        }
    }

    public void WriteController(ControllerSettings settings) =>
        Save(ControllerFile, JsonSerializer.SerializeToUtf8Bytes(settings, WireJson.Default.ControllerSettings));

    public void WriteTarget(TargetSettings settings) =>
        Save(TargetFile, JsonSerializer.SerializeToUtf8Bytes(settings, WireJson.Default.TargetSettings));

    public void Save(string name, ReadOnlySpan<byte> bytes, bool replace = true)
    {
        var scratch = Path.Combine(Folder, Guid.NewGuid().ToString("N") + ".new");
        try
        {
            using (var file = new FileStream(scratch, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                file.Write(bytes);
                file.Flush(flushToDisk: true);
            }
            File.Move(scratch, Path.Combine(Folder, name), replace);
        }
        finally
        {
            File.Delete(scratch);
        }
    }

    T? Read<T>(string name, JsonTypeInfo<T> format) where T : class
    {
        var path = Path.Combine(Folder, name);
        if (!File.Exists(path))
            return null;
        using var file = File.OpenRead(path);
        if (file.Length is < 1 or > MaximumFileSize)
            throw new InvalidDataException("Invalid settings file size.");
        return JsonSerializer.Deserialize(file, format) ?? throw new InvalidDataException("Empty settings file.");
    }

    FidoCredential? RecoverCredential()
    {
        var path = Path.Combine(Folder, ControllerFile);
        if (new FileInfo(path).Length > MaximumFileSize)
            return null;
        try
        {
            using var damaged = JsonDocument.Parse(File.ReadAllBytes(path));
            if (damaged.RootElement.ValueKind != JsonValueKind.Object ||
                !damaged.RootElement.TryGetProperty("credential", out var saved))
                return null;
            var credential = saved.Deserialize(WireJson.Default.FidoCredential);
            credential?.Validate();
            return credential;
        }
        catch (Exception error) when (IsDamage(error) || error is CryptographicException)
        {
            return null;
        }
    }

    void Retire(string name)
    {
        var backup = Path.GetFileNameWithoutExtension(name) + ".old.json";
        File.Move(Path.Combine(Folder, name), Path.Combine(Folder, backup), overwrite: true);
    }

    static bool IsDamage(Exception error) => error is JsonException or InvalidDataException;
}
