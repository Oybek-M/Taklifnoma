using System.Text;

namespace Taklifnoma.Application.Media;

public static class AudioFormatSniffer
{
    public static bool IsSupportedAudio(ReadOnlySpan<byte> header)
    {
        return DetectAudioFormat(header) != null;
    }

    public static string? DetectAudioFormat(ReadOnlySpan<byte> header)
    {
        if (header.Length < 4)
        {
            return null;
        }

        // 1. MP3 with ID3v2 tag (ID3: 0x49, 0x44, 0x33)
        if (header[0] == 0x49 && header[1] == 0x44 && header[2] == 0x33)
        {
            return "audio/mpeg";
        }

        // 2. ADTS AAC header check (0xFFF1 or 0xFFF9)
        if (header[0] == 0xFF && (header[1] == 0xF1 || header[1] == 0xF9))
        {
            return "audio/aac";
        }

        // 3. MP3 frame sync check (first 11 bits set: 0xFF followed by 0b1110_0000)
        if (header[0] == 0xFF && (header[1] & 0xE0) == 0xE0)
        {
            return "audio/mpeg";
        }

        // 4. Ogg stream ("OggS": 0x4F, 0x67, 0x67, 0x53)
        if (header[0] == 0x4F && header[1] == 0x67 && header[2] == 0x67 && header[3] == 0x53)
        {
            return "audio/ogg";
        }

        // 5. ISO base media file format (MP4 / M4A) with 'ftyp' at offset 4
        if (header.Length >= 12 &&
            header[4] == 0x66 && header[5] == 0x74 && header[6] == 0x79 && header[7] == 0x70)
        {
            var brand = Encoding.ASCII.GetString(header.Slice(8, 4));
            if (brand is "M4A " or "mp42" or "isom" or "dash")
            {
                return "audio/mp4";
            }
        }

        return null;
    }
}
