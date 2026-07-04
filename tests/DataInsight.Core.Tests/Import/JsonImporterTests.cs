using DataInsight.Core.Import;
using DataInsight.Core.Models;

namespace DataInsight.Core.Tests.Import;

public class JsonImporterTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("di-json").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private string WriteFile(string name, string content)
    {
        var path = Path.Combine(_dir, name);
        File.WriteAllText(path, content);
        return path;
    }

    [Fact]
    public void オブジェクト配列を取り込める()
    {
        var path = WriteFile("array.json",
            """[{"date":"2026-07-01","amount":1200,"category":"食費"},{"date":"2026-07-02","amount":540,"category":"交通"}]""");

        var result = new JsonImporter().Import(path);

        Assert.Equal(2, result.Table.RowCount);
        Assert.Equal(ColumnType.DateTime, result.Table.Columns[0].Type);
        Assert.Equal(ColumnType.Integer, result.Table.Columns[1].Type);
        Assert.Equal("食費", result.Table.Rows[0][2]);
    }

    [Fact]
    public void ルートオブジェクト内の配列を検出できる()
    {
        var path = WriteFile("wrapped.json",
            """{"meta":{"version":1},"records":[{"n":1},{"n":2}]}""");

        var result = new JsonImporter().Import(path);
        Assert.Equal(2, result.Table.RowCount);
        Assert.Equal("n", result.Table.Columns[0].Name);
    }

    [Fact]
    public void ネストしたプロパティはスキップして警告する()
    {
        var path = WriteFile("nested.json",
            """[{"n":1,"tags":["a","b"],"detail":{"x":1}},{"n":2}]""");

        var result = new JsonImporter().Import(path);

        Assert.Single(result.Table.Columns);
        Assert.Contains(result.Warnings, w => w.Contains("tags"));
    }

    [Fact]
    public void キーが揃わないレコードは欠損として埋める()
    {
        var path = WriteFile("ragged.json", """[{"a":1},{"a":2,"b":"x"}]""");
        var result = new JsonImporter().Import(path);

        Assert.Equal(2, result.Table.ColumnCount);
        Assert.Null(result.Table.Rows[0][1]);
    }

    [Fact]
    public void 表形式にできないJSONはImportExceptionになる()
    {
        var path = WriteFile("scalar.json", """{"a":1}""");
        Assert.Throws<ImportException>(() => new JsonImporter().Import(path));
    }

    [Fact]
    public void 不正なJSONはImportExceptionになる()
    {
        var path = WriteFile("broken.json", "{not json");
        Assert.Throws<ImportException>(() => new JsonImporter().Import(path));
    }
}
