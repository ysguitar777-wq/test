using DataInsight.Core.Models;
using DataInsight.Core.Transforms;

namespace DataInsight.Core.Tests.Transforms;

public class TransformPipelineTests
{
    private static DataFrame BuildFrame()
    {
        var frame = new DataFrame();
        frame.Columns.Add(new ColumnInfo { Name = "カテゴリ", Type = ColumnType.String });
        frame.Columns.Add(new ColumnInfo { Name = "金額", Type = ColumnType.Integer });
        frame.Rows.Add(new object?[] { "食費", 1200L });
        frame.Rows.Add(new object?[] { "交通", 540L });
        frame.Rows.Add(new object?[] { "食費", 800L });
        return frame;
    }

    [Fact]
    public void ステップ適用が履歴に残る()
    {
        var pipeline = new TransformPipeline(BuildFrame());
        pipeline.Apply(new RenameColumnStep { OldName = "金額", NewName = "支出" });
        pipeline.Apply(new FilterStep { Column = "カテゴリ", Operator = FilterOperator.Equals, Value = "食費" });

        Assert.Equal(2, pipeline.Steps.Count);
        Assert.Equal(2, pipeline.Current.RowCount);
        Assert.Contains("支出", pipeline.Steps[0].Describe());
    }

    [Fact]
    public void 失敗したステップは履歴に追加されない()
    {
        var pipeline = new TransformPipeline(BuildFrame());
        Assert.Throws<TransformException>(() =>
            pipeline.Apply(new RenameColumnStep { OldName = "金額", NewName = "カテゴリ" }));

        Assert.Empty(pipeline.Steps);
        Assert.Equal(3, pipeline.Current.RowCount);
    }

    [Fact]
    public void Undoで直前の状態に戻る()
    {
        var pipeline = new TransformPipeline(BuildFrame());
        pipeline.Apply(new FilterStep { Column = "カテゴリ", Operator = FilterOperator.Equals, Value = "食費" });
        Assert.Equal(2, pipeline.Current.RowCount);

        pipeline.UndoLast();
        Assert.Equal(3, pipeline.Current.RowCount);
        Assert.Empty(pipeline.Steps);
    }

    [Fact]
    public void 履歴をJSONへ保存して復元できる()
    {
        var pipeline = new TransformPipeline(BuildFrame());
        pipeline.Apply(new RenameColumnStep { OldName = "金額", NewName = "支出" });
        pipeline.Apply(new FilterStep { Column = "カテゴリ", Operator = FilterOperator.Equals, Value = "食費" });
        pipeline.Apply(new AggregateStep
        {
            GroupByColumn = "カテゴリ",
            TargetColumn = "支出",
            Function = AggregateFunction.Sum,
        });
        var json = pipeline.SerializeSteps();

        var restored = TransformPipeline.Restore(BuildFrame(), json);

        Assert.Equal(3, restored.Steps.Count);
        Assert.Equal(1, restored.Current.RowCount);
        Assert.Equal(2000.0, restored.Current.Rows[0][1]);
    }
}
