using System.Text.Json;
using System.Text.Json.Nodes;

namespace Taklifnoma.Application.Documents;

/// <summary>
/// Computes the UTF-8 size of the compact JSON text the way JavaScript's <c>JSON.stringify</c> writes it, so the
/// size limit gives the same verdict as the kit. (The .NET serializer escapes non-ASCII text by default, which would
/// inflate the size of Cyrillic documents.)
/// </summary>
internal static class JsonSize
{
    public static long Utf8Bytes(JsonNode? node)
    {
        switch (node)
        {
            case null:
                return 4; // null
            case JsonObject obj:
                long total = 2; // { }
                var first = true;
                foreach (var (key, value) in obj)
                {
                    total += first ? 0 : 1; // comma
                    first = false;
                    total += StringBytes(key) + 1 + Utf8Bytes(value); // "key":value
                }

                return total;
            case JsonArray array:
                long arrayTotal = 2; // [ ]
                for (var i = 0; i < array.Count; i++)
                {
                    arrayTotal += (i == 0 ? 0 : 1) + Utf8Bytes(array[i]);
                }

                return arrayTotal;
            case JsonValue value when value.GetValueKind() == JsonValueKind.String:
                return StringBytes(value.GetValue<string>());
            default:
                return System.Text.Encoding.UTF8.GetByteCount(node.ToJsonString());
        }
    }

    private static long StringBytes(string text)
    {
        long bytes = 2; // quotes
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (c == '"' || c == '\\' || c == '\b' || c == '\f' || c == '\n' || c == '\r' || c == '\t')
            {
                bytes += 2;
            }
            else if (c < 0x20)
            {
                bytes += 6; // \u00xx
            }
            else if (c < 0x80)
            {
                bytes += 1;
            }
            else if (c < 0x800)
            {
                bytes += 2;
            }
            else if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
            {
                bytes += 4;
                i++;
            }
            else if (char.IsSurrogate(c))
            {
                bytes += 6; // a lone surrogate is written as \udxxx
            }
            else
            {
                bytes += 3;
            }
        }

        return bytes;
    }
}
