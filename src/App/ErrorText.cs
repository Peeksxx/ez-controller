using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text.Json;

namespace EzController.App;

static class ErrorText
{
    public static string Describe(Exception error) => error switch
    {
        EndOfStreamException =>
            "The other computer closed the connection. Check that it is unlocked and running EZ-Controller.",
        OperationCanceledException => "That took too long. Check the other computer and try again.",
        AuthenticationException => "Could not verify the other computer. Pair it again.",
        CryptographicException or PlatformNotSupportedException => "Windows could not read this computer's private key.",
        JsonException =>
            "A settings file is unreadable. Delete it in %LOCALAPPDATA%\\ez-controller and set up again.",
        SocketException => "Could not reach that computer. Check that both are on the same home network.",
        InvalidDataException or InvalidOperationException => error.Message,
        UnauthorizedAccessException => "Windows blocked access to a file EZ-Controller needs.",
        IOException => "The connection dropped. Try again.",
        _ => "Something went wrong. Close EZ-Controller and open it again."
    };
}
