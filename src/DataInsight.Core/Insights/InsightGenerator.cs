using DataInsight.Core.Analysis;
using DataInsight.Core.Models;
using MathNet.Numerics.Statistics;

namespace DataInsight.Core.Insights;

/// <summary>
/// 統計的なルールベースで示唆（Insight）を生成する。
/// 各示唆には「なぜそれが示唆と言えるか」の説明と根拠数値を付与する。
/// </summary>
public sealed class InsightGenerator
{
    public sealed class Options
    {
        public double OutlierIqrFactor { get; set; } = 1.5;
        public double SpikeThreshold { get; set; } = 0.5;     // 前期間比 +50% で急増
        public double DropThreshold { get; set; } = -0.4;     // 前期間比 -40% で急減
        public double ImbalanceTopShare { get; set; } = 0.5;  // 最頻カテゴリが 50% 以上で偏り
        public double CorrelationThreshold { get; set; } = 0.7;
        public double CategoryDiffRatio { get; set; } = 1.5;  // グループ平均の最大/最小比
        public double MissingRateThreshold { get; set; } = 0.2;
        public int MaxInsights { get; set; } = 20;
    }

    private readonly Options _options;

    public InsightGenerator(Options? options = null)
    {
        _options = options ?? new Options();
    }

    public IReadOnlyList<Insight> Generate(DataFrame frame)
    {
        var insights = new List<Insight>();
        var numericColumns = frame.Columns
            .Where(c => c.Type is ColumnType.Integer or ColumnType.Decimal)
            .Select(c => c.Name)
            .ToList();
        var dateColumns = frame.Columns
            .Where(c => c.Type == ColumnType.DateTime)
            .Select(c => c.Name)
            .ToList();
        var categoryColumns = frame.Columns
            .Where(c => c.Type is ColumnType.String or ColumnType.Boolean)
            .Select(c => c.Name)
            .Where(name => IsCategoryLike(frame, name))
            .ToList();

        insights.AddRange(DetectMissing(frame));
        insights.AddRange(numericColumns.SelectMany(c => DetectOutliers(frame, c)));
        foreach (var date in dateColumns)
        {
            insights.AddRange(numericColumns.SelectMany(v => DetectTrendChanges(frame, date, v)));
        }

        insights.AddRange(categoryColumns.SelectMany(c => DetectImbalance(frame, c)));
        insights.AddRange(DetectCorrelations(frame, numericColumns));
        foreach (var cat in categoryColumns)
        {
            insights.AddRange(numericColumns.SelectMany(v => DetectCategoryDifference(frame, cat, v)));
        }

        return insights
            .OrderByDescending(i => i.Severity)
            .ThenBy(i => i.Type)
            .Take(_options.MaxInsights)
            .ToList();
    }

    private static bool IsCategoryLike(DataFrame frame, string column)
    {
        var values = frame.GetColumnValues(column).Where(v => v is not null).ToList();
        if (values.Count < 10)
        {
            return false;
        }

        var unique = values.Distinct().Count();
        return unique >= 2 && unique <= 30 && unique < values.Count / 2.0;
    }

    private IEnumerable<Insight> DetectMissing(DataFrame frame)
    {
        for (var c = 0; c < frame.ColumnCount; c++)
        {
            if (frame.RowCount == 0)
            {
                yield break;
            }

            var missing = frame.Rows.Count(r => r[c] is null);
            var rate = (double)missing / frame.RowCount;
            if (rate < _options.MissingRateThreshold)
            {
                continue;
            }

            var name = frame.Columns[c].Name;
            yield return new Insight
            {
                Type = InsightType.MissingData,
                Severity = rate >= 0.5 ? InsightSeverity.High : InsightSeverity.Medium,
                Title = $"「{name}」の欠損が {Percent(rate)} と多い",
                Explanation = $"{frame.RowCount:N0} 行中 {missing:N0} 行で「{name}」が未入力です。欠損が多い列は集計や比較の結果を歪めるため、分析から除外するか入力ルールの見直しが必要です。",
                Columns = new[] { name },
                Evidence = new Dictionary<string, string>
                {
                    ["欠損数"] = missing.ToString("N0"),
                    ["欠損率"] = Percent(rate, "0.0"),
                },
            };
        }
    }

    private IEnumerable<Insight> DetectOutliers(DataFrame frame, string column)
    {
        var values = frame.GetNumericValues(column);
        if (values.Count < 10)
        {
            yield break;
        }

        var array = values.ToArray();
        var q1 = array.LowerQuartile();
        var q3 = array.UpperQuartile();
        var iqr = q3 - q1;
        if (iqr <= 0)
        {
            yield break;
        }

        var lower = q1 - _options.OutlierIqrFactor * iqr;
        var upper = q3 + _options.OutlierIqrFactor * iqr;
        var outliers = array.Where(v => v < lower || v > upper).ToList();
        if (outliers.Count == 0)
        {
            yield break;
        }

        var rate = (double)outliers.Count / array.Length;
        var extremes = outliers.OrderByDescending(Math.Abs).Take(3).ToList();
        yield return new Insight
        {
            Type = InsightType.Outlier,
            Severity = rate >= 0.05 ? InsightSeverity.High : InsightSeverity.Medium,
            Title = $"「{column}」に外れ値が {outliers.Count:N0} 件",
            Explanation = $"「{column}」の大半（中央50%）は {Format(q1)}〜{Format(q3)} に収まりますが、その範囲から大きく外れる値が {outliers.Count:N0} 件（{Percent(rate, "0.0")}）あります。入力ミスか、特別な出来事（イレギュラーな支出・イベント等）の可能性があります。",
            Columns = new[] { column },
            Evidence = new Dictionary<string, string>
            {
                ["正常範囲(IQR基準)"] = $"{Format(lower)}〜{Format(upper)}",
                ["外れ値の例"] = string.Join(", ", extremes.Select(Format)),
                ["件数"] = outliers.Count.ToString("N0"),
            },
        };
    }

    private IEnumerable<Insight> DetectTrendChanges(DataFrame frame, string dateColumn, string valueColumn)
    {
        var series = ChartDataBuilder.TimeSeries(frame, dateColumn, valueColumn, out var period);
        if (series.Count < 3)
        {
            yield break;
        }

        // 末尾の期間は集計途中の可能性があるため、変化率の計算対象には含めるが強調しない
        for (var i = 1; i < series.Count; i++)
        {
            var prev = series[i - 1].Value;
            var current = series[i].Value;
            if (Math.Abs(prev) < 1e-9)
            {
                continue;
            }

            var change = (current - prev) / Math.Abs(prev);
            if (change >= _options.SpikeThreshold)
            {
                yield return BuildTrendInsight(InsightType.Spike, valueColumn, period,
                    series[i - 1], series[i], change);
            }
            else if (change <= _options.DropThreshold)
            {
                yield return BuildTrendInsight(InsightType.Drop, valueColumn, period,
                    series[i - 1], series[i], change);
            }
        }
    }

    private static Insight BuildTrendInsight(InsightType type, string valueColumn, string period,
        ChartSeriesPoint prev, ChartSeriesPoint current, double change)
    {
        var direction = type == InsightType.Spike ? "増加" : "減少";
        return new Insight
        {
            Type = type,
            Severity = Math.Abs(change) >= 1.0 ? InsightSeverity.High : InsightSeverity.Medium,
            Title = $"{current.Label} の「{valueColumn}」が前{period}比 {change:+0%;-0%} と急{(type == InsightType.Spike ? "増" : "減")}",
            Explanation = $"「{valueColumn}」の{period}別合計が {prev.Label} の {Format(prev.Value)} から {current.Label} の {Format(current.Value)} へ {change:+0%;-0%} {direction}しました。通常の変動幅を超えるため、この期間に何があったかを確認する価値があります。",
            Columns = new[] { valueColumn },
            Evidence = new Dictionary<string, string>
            {
                ["前期間"] = $"{prev.Label}: {Format(prev.Value)}",
                ["対象期間"] = $"{current.Label}: {Format(current.Value)}",
                ["変化率"] = change.ToString("+0.0%;-0.0%"),
            },
        };
    }

    private IEnumerable<Insight> DetectImbalance(DataFrame frame, string column)
    {
        var values = frame.GetColumnValues(column)
            .Where(v => v is not null)
            .Select(v => v!.ToString() ?? string.Empty)
            .ToList();
        if (values.Count < 10)
        {
            yield break;
        }

        var groups = values.GroupBy(v => v).OrderByDescending(g => g.Count()).ToList();
        if (groups.Count < 2)
        {
            yield break;
        }

        var top = groups[0];
        var share = (double)top.Count() / values.Count;
        if (share < _options.ImbalanceTopShare)
        {
            yield break;
        }

        yield return new Insight
        {
            Type = InsightType.CategoryImbalance,
            Severity = share >= 0.7 ? InsightSeverity.High : InsightSeverity.Medium,
            Title = $"「{column}」は「{top.Key}」に {Percent(share)} 集中",
            Explanation = $"「{column}」の {values.Count:N0} 件のうち {Percent(share)} が「{top.Key}」に集中しています（2位以下の合計より多い状態）。全体傾向がこの1カテゴリに引っ張られるため、内訳を分けて見るとより正確な判断ができます。",
            Columns = new[] { column },
            Evidence = new Dictionary<string, string>
            {
                ["最多カテゴリ"] = $"{top.Key}（{top.Count():N0} 件）",
                ["占有率"] = Percent(share, "0.0"),
                ["カテゴリ数"] = groups.Count.ToString("N0"),
            },
        };
    }

    private IEnumerable<Insight> DetectCorrelations(DataFrame frame, IReadOnlyList<string> numericColumns)
    {
        for (var i = 0; i < numericColumns.Count; i++)
        {
            for (var j = i + 1; j < numericColumns.Count; j++)
            {
                var xIndex = frame.GetColumnIndex(numericColumns[i]);
                var yIndex = frame.GetColumnIndex(numericColumns[j]);
                var xs = new List<double>();
                var ys = new List<double>();
                foreach (var row in frame.Rows)
                {
                    var x = ChartDataBuilder.ToDouble(row[xIndex]);
                    var y = ChartDataBuilder.ToDouble(row[yIndex]);
                    if (x is not null && y is not null)
                    {
                        xs.Add(x.Value);
                        ys.Add(y.Value);
                    }
                }

                if (xs.Count < 10)
                {
                    continue;
                }

                var r = Correlation.Pearson(xs, ys);
                if (double.IsNaN(r) || Math.Abs(r) < _options.CorrelationThreshold)
                {
                    continue;
                }

                var direction = r > 0 ? "正" : "負";
                yield return new Insight
                {
                    Type = InsightType.Correlation,
                    Severity = Math.Abs(r) >= 0.85 ? InsightSeverity.High : InsightSeverity.Medium,
                    Title = $"「{numericColumns[i]}」と「{numericColumns[j]}」に強い{direction}の相関（r={r:0.00}）",
                    Explanation = $"相関係数 r={r:0.00} は「一方が{(r > 0 ? "増えるともう一方も増える" : "増えるともう一方は減る")}」傾向が強いことを示します（±0.7 以上は強い相関の目安）。ただし相関は因果を意味しないため、第三の要因がないかの確認が必要です。",
                    Columns = new[] { numericColumns[i], numericColumns[j] },
                    Evidence = new Dictionary<string, string>
                    {
                        ["相関係数"] = r.ToString("0.000"),
                        ["対象行数"] = xs.Count.ToString("N0"),
                    },
                };
            }
        }
    }

    private IEnumerable<Insight> DetectCategoryDifference(DataFrame frame, string categoryColumn, string valueColumn)
    {
        var catIndex = frame.GetColumnIndex(categoryColumn);
        var valIndex = frame.GetColumnIndex(valueColumn);
        var groups = frame.Rows
            .Where(r => r[catIndex] is not null)
            .Select(r => (Category: r[catIndex]!.ToString() ?? string.Empty, Value: ChartDataBuilder.ToDouble(r[valIndex])))
            .Where(t => t.Value is not null)
            .GroupBy(t => t.Category)
            .Where(g => g.Count() >= 5)
            .Select(g => (Category: g.Key, Mean: g.Average(t => t.Value!.Value), Count: g.Count()))
            .OrderByDescending(g => g.Mean)
            .ToList();

        if (groups.Count < 2)
        {
            yield break;
        }

        var top = groups[0];
        var bottom = groups[^1];
        if (bottom.Mean <= 0 || top.Mean / bottom.Mean < _options.CategoryDiffRatio)
        {
            yield break;
        }

        var ratio = top.Mean / bottom.Mean;
        yield return new Insight
        {
            Type = InsightType.CategoryDifference,
            Severity = ratio >= 3 ? InsightSeverity.High : InsightSeverity.Medium,
            Title = $"「{categoryColumn}」によって「{valueColumn}」の平均が {ratio:0.0} 倍違う",
            Explanation = $"「{valueColumn}」の平均は「{top.Category}」が {Format(top.Mean)}、「{bottom.Category}」が {Format(bottom.Mean)} と {ratio:0.0} 倍の開きがあります。カテゴリ間の差が大きい場合、高い側の内訳確認や低い側との比較から改善のヒントが得られます。",
            Columns = new[] { categoryColumn, valueColumn },
            Evidence = new Dictionary<string, string>
            {
                ["最大"] = $"{top.Category}: 平均 {Format(top.Mean)}（{top.Count} 件）",
                ["最小"] = $"{bottom.Category}: 平均 {Format(bottom.Mean)}（{bottom.Count} 件）",
                ["倍率"] = ratio.ToString("0.00"),
            },
        };
    }

    private static string Format(double v) => Math.Abs(v) >= 100 ? v.ToString("N0") : v.ToString("0.##");

    /// <summary>カルチャ非依存のパーセント表記（"40%" 形式）。</summary>
    private static string Percent(double rate, string format = "0")
        => (rate * 100).ToString(format, System.Globalization.CultureInfo.InvariantCulture) + "%";
}
