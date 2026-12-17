using System;
using System.Buffers.Binary;
using System.Text;
using static KingdomZombies.Core.ContentPack;

namespace KingdomZombies.Core.Content;

/// <summary>
/// Checks the WAV sounds of the pack: the RIFF chunks and the exact PCM format.
/// </summary>
internal static class WaveCheck
{
    internal static void CompletedWave(byte[] bytes)
    {
        if (bytes.Length < 44 || Encoding.ASCII.GetString(bytes: bytes, index: 0, count: 4) is not "RIFF"
                || Encoding.ASCII.GetString(bytes: bytes, index: 8, count: 4) is not "WAVE"
                || BinaryPrimitives.ReadUInt32LittleEndian(source: bytes.AsSpan(start: 4, length: 4))
                        != bytes.Length - 8)
        {
            throw new FormatException(message: "actual bounded WAV container/extent required");
        }

        int position = 12;
        bool format = false, data = false;
        while (position + 8 <= bytes.Length)
        {
            string kind = Encoding.ASCII.GetString(bytes: bytes, index: position, count: 4);
            uint length = BinaryPrimitives.ReadUInt32LittleEndian(source: bytes.AsSpan(
                    start: position + 4, length: 4));
            if (length > MaxResourceBytes || (long)position + 8 + length + (length & 1) > bytes.Length)
            {
                throw new FormatException(message: "WAV chunk extent bound");
            }

            ReadOnlySpan<byte> payload = bytes.AsSpan(start: position + 8, length: (int)length);
            if (kind is "fmt " && !format && !data)
            {
                CompletedWaveFormat(payload: payload);
                format = true;
            }
            else if (kind is "data" && format && !data && length > 0 && length % 4 == 0)
            {
                data = true;
            }
            else
            {
                throw new FormatException(message: "WAV duplicate/unknown/chunk ordering contract");
            }

            position += 8 + (int)length + ((int)length & 1);
        }

        if (!format || !data || position != bytes.Length)
        {
            throw new FormatException(message: "WAV complete PCM format/data required");
        }
    }

    private static void CompletedWaveFormat(ReadOnlySpan<byte> payload)
    {
        if (payload.Length != 16 || BinaryPrimitives.ReadUInt16LittleEndian(source: payload[..2]) != 1
                || BinaryPrimitives.ReadUInt16LittleEndian(source: payload.Slice(start: 2, length: 2)) != 2
                || BinaryPrimitives.ReadUInt32LittleEndian(source: payload.Slice(start: 4, length: 4)) != 44100
                || BinaryPrimitives.ReadUInt32LittleEndian(source: payload.Slice(start: 8, length: 4)) != 176400
                || BinaryPrimitives.ReadUInt16LittleEndian(source: payload.Slice(start: 12, length: 2)) != 4
                || BinaryPrimitives.ReadUInt16LittleEndian(source: payload.Slice(start: 14, length: 2)) != 16)
        {
            throw new FormatException(message: "actual PCM stereo16 44100Hz coherent WAV format required");
        }
    }
}
