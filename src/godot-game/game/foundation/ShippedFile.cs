using System.IO;

namespace KingdomZombies.Foundation;

/// <summary>
/// The client files that are built into the program, so their shipped values are there before the packaged file is
/// read, and in a test.
/// </summary>
internal static class ShippedFile
{
    /// <summary>Gets the bytes of a file by its path in the folder of the game.</summary>
    internal static byte[] Read(string path)
    {
        using Stream stream = typeof(ShippedFile).Assembly.GetManifestResourceStream(name: path)
                ?? throw new InvalidDataException(message: "SHIPPED_FILE " + path);
        byte[] bytes = new byte[checked((int)stream.Length)];
        stream.ReadExactly(buffer: bytes);
        return bytes;
    }
}
