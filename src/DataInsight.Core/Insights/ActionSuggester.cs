namespace DataInsight.Core.Insights;

public sealed class ActionSuggestion
{
    public required string Title { get; init; }
    public required string Description { get; init; }
}

/// <summary>示唆タイプごとに「次に何を確認・改善すべきか」の行動案を生成する。</summary>
public static class ActionSuggester
{
    public static IReadOnlyList<ActionSuggestion> Suggest(Insight insight)
    {
        var column = insight.Columns.FirstOrDefault() ?? "対象列";
        return insight.Type switch
        {
            InsightType.Outlier => new[]
            {
                new ActionSuggestion
                {
                    Title = $"「{column}」の外れ値の行を確認する",
                    Description = "外れ値となった行を開き、入力ミス（桁違い・単位違い）か、実際にあった特別な出来事かを判別する。",
                },
                new ActionSuggestion
                {
                    Title = "入力ミスなら元データを修正して再取込する",
                    Description = "誤入力が見つかった場合は元ファイルを修正し、再度取り込んで分析をやり直す。",
                },
                new ActionSuggestion
                {
                    Title = "実際の出来事なら再発の要否を検討する",
                    Description = "特別な支出・イベントが原因なら、今後も発生するか（予算化すべきか、避けられるか）を検討する。",
                },
            },
            InsightType.Spike => new[]
            {
                new ActionSuggestion
                {
                    Title = "急増した期間の内訳を確認する",
                    Description = "該当期間のデータをカテゴリ別・項目別に絞り込み、増加の主因となった項目を特定する。",
                },
                new ActionSuggestion
                {
                    Title = "一時的か継続的かを判断する",
                    Description = "主因が一時的なもの（臨時の出費・イベント等）か、今後も続くもの（固定費の増加等）かを判断する。",
                },
                new ActionSuggestion
                {
                    Title = "継続的な増加なら上限・ルールを設定する",
                    Description = "続く見込みなら、予算上限の設定や代替手段の検討など、増加を抑えるルールを決める。",
                },
            },
            InsightType.Drop => new[]
            {
                new ActionSuggestion
                {
                    Title = "急減した期間の記録漏れがないか確認する",
                    Description = "減少が「記録し忘れ・データ欠落」によるものでないか、元データを確認する。",
                },
                new ActionSuggestion
                {
                    Title = "実際の減少なら要因を記録する",
                    Description = "本当に減ったのであれば、何をやめた/変えた結果かを記録し、良い変化なら継続する。",
                },
            },
            InsightType.CategoryImbalance => new[]
            {
                new ActionSuggestion
                {
                    Title = "最多カテゴリの内訳をさらに分解する",
                    Description = "集中しているカテゴリでフィルタし、その中の内訳（項目・日付など）を確認して構造を把握する。",
                },
                new ActionSuggestion
                {
                    Title = "分類の粒度を見直す",
                    Description = "1つのカテゴリに寄りすぎている場合、分類が粗すぎる可能性がある。サブカテゴリの追加を検討する。",
                },
            },
            InsightType.Correlation => new[]
            {
                new ActionSuggestion
                {
                    Title = "散布図で関係の形を確認する",
                    Description = "散布図を描き、直線的な関係か、外れ値が相関を作っていないかを目視で確認する。",
                },
                new ActionSuggestion
                {
                    Title = "因果や第三の要因を検討する",
                    Description = "相関は因果を意味しない。どちらが原因か、両方に影響する別の要因（季節・曜日等）がないかを考える。",
                },
            },
            InsightType.CategoryDifference => new[]
            {
                new ActionSuggestion
                {
                    Title = "差が大きいカテゴリ同士を比較する",
                    Description = "平均が高いカテゴリと低いカテゴリをフィルタで見比べ、何が違うのかを具体的に確認する。",
                },
                new ActionSuggestion
                {
                    Title = "高い側の削減・改善余地を検討する",
                    Description = "高い側のカテゴリに削減・改善の余地がないか、件数と単価のどちらが効いているかを確認する。",
                },
            },
            InsightType.MissingData => new[]
            {
                new ActionSuggestion
                {
                    Title = "欠損の発生源を確認する",
                    Description = "どの期間・条件で欠損が発生しているかを確認し、記録・入力のルールを見直す。",
                },
                new ActionSuggestion
                {
                    Title = "欠損行の扱いを決めて再分析する",
                    Description = "欠損行を除外するか、補完するかを決めて（整形機能の「欠損行を削除」を利用）、分析をやり直す。",
                },
            },
            _ => Array.Empty<ActionSuggestion>(),
        };
    }
}
