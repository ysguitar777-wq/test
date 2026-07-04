using System.Text;
using DataInsight.Core.Import;
using DataInsight.Core.Models;

namespace DataInsight.Core.Tests.Import;

public class CsvImporterTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("di-csv").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private string WriteFile(string name, string content, Encoding? encoding = null)
    {
        var path = Path.Combine(_dir, name);
        File.WriteAllText(path, content, encoding ?? new UTF8Encoding(false));
        return path;
    }

    [Fact]
    public void 基本的なCSVを取り込める()
    {
        var path = WriteFile("basic.csv", "日付,カテゴリ,金額\n2026/7/1,食費,1200\n2026/7/2,交通,540\n");
        var result = new CsvImporter().Import(path);

        Assert.Equal(3, result.Table.ColumnCount);
        Assert.Equal(2, result.Table.RowCount);
        Assert.Equal(ColumnType.DateTime, result.Table.Columns[0].Type);
        Assert.Equal(ColumnType.String, result.Table.Columns[1].Type);
        Assert.Equal(ColumnType.Integer, result.Table.Columns[2].Type);
        Assert.Equal(1200L, result.Table.Rows[0][2]);
    }

    [Fact]
    public void ShiftJISのCSVを取り込める()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var path = WriteFile("sjis.csv", "日付,カテゴリ,金額\n2026/7/1,食費,1200\n", Encoding.GetEncoding(932));
        var result = new CsvImporter().Import(path);

        Assert.Equal("shift_jis", result.EncodingName);
        Assert.Equal("食費", result.Table.Rows[0][1]);
    }

    [Fact]
    public void タブ区切りを自動判定できる()
    {
        var path = WriteFile("tab.tsv", "名前\t点数\nA\t80\nB\t92\n");
        var result = new CsvImporter().Import(path);

        Assert.Equal(2, result.Table.ColumnCount);
        Assert.Equal(92L, result.Table.Rows[1][1]);
    }

    [Fact]
    public void 空セルは欠損としてnullになる()
    {
        var path = WriteFile("missing.csv", "a,b\n1,\n,2\n");
        var result = new CsvImporter().Import(path);

        Assert.Null(result.Table.Rows[0][1]);
        Assert.Null(result.Table.Rows[1][0]);
    }

    [Fact]
    public void 行数上限で切り捨てて警告を返す()
    {
        var sb = new StringBuilder("n\n");
        for (var i = 0; i < 100; i++) sb.AppendLine(i.ToString());
        var path = WriteFile("big.csv", sb.ToString());

        var result = new CsvImporter().Import(path, new ImportOptions { MaxRows = 10 });

        Assert.True(result.Truncated);
        Assert.Equal(10, result.Table.RowCount);
        Assert.Contains(result.Warnings, w => w.Contains("上限"));
    }

    [Fact]
    public void 空ファイルはImportExceptionになる()
    {
        var path = WriteFile("empty.csv", "");
        Assert.Throws<ImportException>(() => new CsvImporter().Import(path));
    }

    [Fact]
    public void 重複した列名は連番でユニーク化される()
    {
        var path = WriteFile("dup.csv", "金額,金額\n1,2\n");
        var result = new CsvImporter().Import(path);

        Assert.Equal("金額", result.Table.Columns[0].Name);
        Assert.Equal("金額_2", result.Table.Columns[1].Name);
    }
}
