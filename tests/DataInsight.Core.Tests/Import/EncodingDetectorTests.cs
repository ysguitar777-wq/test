using System.Text;
using DataInsight.Core.Import;

namespace DataInsight.Core.Tests.Import;

public class EncodingDetectorTests
{
    [Fact]
    public void UTF8のBOM付きを検出できる()
    {
        var bytes = new UTF8Encoding(true).GetPreamble()
            .Concat(Encoding.UTF8.GetBytes("日付,金額")).ToArray();
        Assert.Equal("utf-8", EncodingDetector.Detect(bytes).WebName);
    }

    [Fact]
    public void BOMなしUTF8を検出できる()
    {
        var bytes = Encoding.UTF8.GetBytes("日付,金額,カテゴリ");
        Assert.Equal("utf-8", EncodingDetector.Detect(bytes).WebName);
    }

    [Fact]
    public void ShiftJISを検出できる()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var sjis = Encoding.GetEncoding(932);
        var bytes = sjis.GetBytes("日付,金額,カテゴリ");
        var detected = EncodingDetector.Detect(bytes);
        Assert.Equal("日付,金額,カテゴリ", detected.GetString(bytes));
    }

    [Fact]
    public void ASCIIのみはUTF8として扱われる()
    {
        var bytes = Encoding.ASCII.GetBytes("date,amount");
        Assert.Equal("utf-8", EncodingDetector.Detect(bytes).WebName);
    }
}
