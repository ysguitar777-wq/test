using DataInsight.Core.Models;
using DataInsight.Core.Transforms;

namespace DataInsight.Core.Tests.Transforms;

public class TransformStepTests
{
    private static DataFrame BuildFrame()
    {
        var frame = new DataFrame();
        frame.Columns.Add(new ColumnInfo { Name = "日付", Type = ColumnType.DateTime });
        frame.Columns.Add(new ColumnInfo { Name = "カテゴリ", Type = ColumnType.String });
        frame.Columns.Add(new ColumnInfo { Name = "金額", Type = ColumnType.Integer });
        frame.Rows.Add(new object?[] { new DateTime(2026, 7, 1), "食費", 1200L });
        frame.Rows.Add(new object?[] { new DateTime(2026, 7, 2), "交通", 540L });
        frame.Rows.Add(new object?[] { new DateTime(2026, 7, 3), "食費", 800L });
        frame.Rows.Add(new object?[] { new DateTime(2026, 7, 3), "食費", 800L });
        return frame;
    }

    [Fact]
    public void リネームできる()
    {
        var output = new RenameColumnStep { OldName = "金額", NewName = "支出額" }.Apply(BuildFrame());
        Assert.True(output.HasColumn("支出額"));
        Assert.False(output.HasColumn("金額"));
    }

    [Fact]
    public void 既存の列名へのリネームは例外()
    {
        var step = new RenameColumnStep { OldName = "金額", NewName = "カテゴリ" };
        Assert.Throws<TransformException>(() => step.Apply(BuildFrame()));
    }

    [Fact]
    public void 型変換できる_整数から文字列()
    {
        var output = new ConvertTypeStep { Column = "金額", NewType = ColumnType.String }.Apply(BuildFrame());
        Assert.Equal(ColumnType.String, output.Columns[2].Type);
        Assert.Equal("1200", output.Rows[0][2]);
    }

    [Fact]
    public void 型変換に失敗したセルは元文字列を保持する()
    {
        var frame = BuildFrame();
        var output = new ConvertTypeStep { Column = "カテゴリ", NewType = ColumnType.Integer }.Apply(frame);
        Assert.Equal("食費", output.Rows[0][1]); // 変換不能 → 型不一致として保持
    }

    [Fact]
    public void 等値フィルタできる()
    {
        var output = new FilterStep { Column = "カテゴリ", Operator = FilterOperator.Equals, Value = "食費" }
            .Apply(BuildFrame());
        Assert.Equal(3, output.RowCount);
    }

    [Fact]
    public void 数値の大小フィルタできる()
    {
        var output = new FilterStep { Column = "金額", Operator = FilterOperator.GreaterThan, Value = "700" }
            .Apply(BuildFrame());
        Assert.Equal(3, output.RowCount);
    }

    [Fact]
    public void 日付フィルタできる()
    {
        var output = new FilterStep { Column = "日付", Operator = FilterOperator.LessThan, Value = "2026/7/3" }
            .Apply(BuildFrame());
        Assert.Equal(2, output.RowCount);
    }

    [Fact]
    public void 集計できる_カテゴリ別合計()
    {
        var output = new AggregateStep
        {
            GroupByColumn = "カテゴリ",
            TargetColumn = "金額",
            Function = AggregateFunction.Sum,
        }.Apply(BuildFrame());

        Assert.Equal(2, output.RowCount);
        var food = output.Rows.Single(r => (string?)r[0] == "食費");
        Assert.Equal(2800.0, food[1]);
    }

    [Fact]
    public void 文字列列の合計は例外()
    {
        var step = new AggregateStep
        {
            GroupByColumn = "日付",
            TargetColumn = "カテゴリ",
            Function = AggregateFunction.Sum,
        };
        Assert.Throws<TransformException>(() => step.Apply(BuildFrame()));
    }

    [Fact]
    public void 重複行を削除できる()
    {
        var output = new RemoveDuplicatesStep().Apply(BuildFrame());
        Assert.Equal(3, output.RowCount);
    }

    [Fact]
    public void 欠損行を削除できる()
    {
        var frame = BuildFrame();
        frame.Rows.Add(new object?[] { null, "娯楽", 300L });

        var all = new DropMissingStep().Apply(frame);
        Assert.Equal(4, all.RowCount);

        var byColumn = new DropMissingStep { Column = "日付" }.Apply(frame);
        Assert.Equal(4, byColumn.RowCount);
    }

    [Fact]
    public void 変換は元のDataFrameを壊さない()
    {
        var frame = BuildFrame();
        new FilterStep { Column = "カテゴリ", Operator = FilterOperator.Equals, Value = "食費" }.Apply(frame);
        Assert.Equal(4, frame.RowCount);
    }
}
