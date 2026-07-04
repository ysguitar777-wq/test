using ClosedXML.Excel;
using DataInsight.Core.Import;
using DataInsight.Core.Models;

namespace DataInsight.Core.Tests.Import;

public class ExcelImporterTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("di-xlsx").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private string CreateWorkbook(string name, Action<IXLWorksheet> fill)
    {
        var path = Path.Combine(_dir, name);
        using var wb = new XLWorkbook();
        fill(wb.AddWorksheet("Sheet1"));
        wb.SaveAs(path);
        return path;
    }

    [Fact]
    public void 基本的なxlsxを取り込める()
    {
        var path = CreateWorkbook("basic.xlsx", ws =>
        {
            ws.Cell(1, 1).Value = "日付";
            ws.Cell(1, 2).Value = "金額";
            ws.Cell(2, 1).Value = new DateTime(2026, 7, 1);
            ws.Cell(2, 2).Value = 1200;
            ws.Cell(3, 1).Value = new DateTime(2026, 7, 2);
            ws.Cell(3, 2).Value = 540.5;
        });

        var result = new ExcelImporter().Import(path);

        Assert.Equal(2, result.Table.RowCount);
        Assert.Equal(ColumnType.DateTime, result.Table.Columns[0].Type);
        Assert.Equal(ColumnType.Decimal, result.Table.Columns[1].Type);
        Assert.Equal(new DateTime(2026, 7, 1), result.Table.Rows[0][0]);
    }

    [Fact]
    public void 空セルは欠損になる()
    {
        var path = CreateWorkbook("missing.xlsx", ws =>
        {
            ws.Cell(1, 1).Value = "a";
            ws.Cell(1, 2).Value = "b";
            ws.Cell(2, 1).Value = 1;
            ws.Cell(3, 1).Value = 2;
            ws.Cell(3, 2).Value = "x";
        });

        var result = new ExcelImporter().Import(path);
        Assert.Null(result.Table.Rows[0][1]);
    }

    [Fact]
    public void データ行がない場合はImportExceptionになる()
    {
        var path = CreateWorkbook("headeronly.xlsx", ws => ws.Cell(1, 1).Value = "a");
        Assert.Throws<ImportException>(() => new ExcelImporter().Import(path));
    }
}
