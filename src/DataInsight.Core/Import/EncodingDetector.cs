using System.Text;

namespace DataInsight.Core.Import;

/// <summary>
/// テキストファイルのエンコーディング推定。
/// BOM → UTF-8 厳密デコード → Shift_JIS の順で判定する（日本語環境の CSV を想定）。
/// </summary>
public static class EncodingDetector
{
    static EncodingDetector()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public static Encoding Detect(byte[] bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            return new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
        }

        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
        {
            return Encoding.Unicode;
        }

        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
        {
            return Encoding.BigEndianUnicode;
        }

        var strictUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
        try
        {
            strictUtf8.GetString(bytes);
            return strictUtf8;
        }
        catch (DecoderFallbackException)
        {
            return Encoding.GetEncoding(932); // Shift_JIS
        }
    }

    public static Encoding DetectFromFile(string path, int sampleBytes = 64 * 1024)
    {
        using var stream = File.OpenRead(path);
        var buffer = new byte[Math.Min(sampleBytes, stream.Length)];
        stream.ReadExactly(buffer, 0, buffer.Length);
        return Detect(buffer);
    }
}
