using DataInsight.Core.Import;
using DataInsight.Core.Models;

namespace DataInsight.Core.Tests.Import;

public class TypeInferenceTests
{
    [Fact]
    public void 整数列を推定できる()
    {
        var type = TypeInference.InferType(new[] { "1", "42", "1,234", "-5" });
        Assert.Equal(ColumnType.Integer, type);
    }

    [Fact]
    public void 小数を含む列はDecimalになる()
    {
        var type = TypeInference.InferType(new[] { "1.5", "2", "3.25" });
        Assert.Equal(ColumnType.Decimal, type);
    }

    [Fact]
    public void 日付列を推定できる_スラッシュ形式()
    {
        var type = TypeInference.InferType(new[] { "2026/1/5", "2026/07/04", "2025/12/31" });
        Assert.Equal(ColumnType.DateTime, type);
    }

    [Fact]
    public void 日付列を推定できる_ISO形式と和式()
    {
        Assert.Equal(ColumnType.DateTime, TypeInference.InferType(new[] { "2026-07-04", "2026-01-15" }));
        Assert.Equal(ColumnType.DateTime, TypeInference.InferType(new[] { "2026年7月4日", "2026年12月1日" }));
    }

    [Fact]
    public void 真偽値列を推定できる()
    {
        var type = TypeInference.InferType(new[] { "true", "False", "TRUE" });
        Assert.Equal(ColumnType.Boolean, type);
    }

    [Fact]
    public void 混在が多い列はStringになる()
    {
        var type = TypeInference.InferType(new[] { "1", "abc", "2026/1/1", "x", "y", "z" });
        Assert.Equal(ColumnType.String, type);
    }

    [Fact]
    public void 少数の不正値は許容して型を推定する()
    {
        // 21件中1件だけ不正 → 95%以上が数値なので Integer
        var values = Enumerable.Range(1, 20).Select(i => i.ToString()).Append("欠損").ToArray();
        Assert.Equal(ColumnType.Integer, TypeInference.InferType(values));
    }

    [Fact]
    public void 空白と空文字は推定から除外される()
    {
        var type = TypeInference.InferType(new[] { "", "  ", null, "10", "20" });
        Assert.Equal(ColumnType.Integer, type);
    }

    [Fact]
    public void 数値のみの文字列は日付とみなさない()
    {
        Assert.Equal(ColumnType.Integer, TypeInference.InferType(new[] { "20260704", "20260101" }));
    }

    [Fact]
    public void 通貨記号と桁区切りを許容する()
    {
        Assert.Equal(ColumnType.Integer, TypeInference.InferType(new[] { "¥1,200", "￥800", "$3,000" }));
    }

    [Fact]
    public void ConvertCell_空値はnullになる()
    {
        Assert.Null(TypeInference.ConvertCell("", ColumnType.Integer));
        Assert.Null(TypeInference.ConvertCell("   ", ColumnType.String));
        Assert.Null(TypeInference.ConvertCell(null, ColumnType.DateTime));
    }

    [Fact]
    public void ConvertCell_変換失敗時は元文字列を保持する()
    {
        var cell = TypeInference.ConvertCell("不明", ColumnType.Integer);
        Assert.Equal("不明", cell);
    }

    [Fact]
    public void ConvertCell_型どおりに変換される()
    {
        Assert.Equal(1200L, TypeInference.ConvertCell("¥1,200", ColumnType.Integer));
        Assert.Equal(1.5, TypeInference.ConvertCell("1.5", ColumnType.Decimal));
        Assert.Equal(new DateTime(2026, 7, 4), TypeInference.ConvertCell("2026/7/4", ColumnType.DateTime));
        Assert.Equal(true, TypeInference.ConvertCell("TRUE", ColumnType.Boolean));
    }
}
