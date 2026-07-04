using System.Globalization;
using DataInsight.Core.Models;

namespace DataInsight.Core.Import;

/// <summary>
/// 文字列値の集合から列型を推定し、セルを推定型へ変換する。
/// 非空値のうち threshold（既定 95%）以上が変換可能な最も具体的な型を採用する。
/// </summary>
public static class TypeInference
{
    private static readonly string[] DateFormats =
    {
        "yyyy/M/d", "yyyy-M-d", "yyyy年M月d日",
        "yyyy/M/d H:mm", "yyyy/M/d H:mm:ss",
        "yyyy-M-d H:mm", "yyyy-M-d H:mm:ss",
        "yyyy-MM-ddTHH:mm:ss", "yyyy-MM-ddTHH:mm:ssZ",
    };

    public static ColumnType InferType(IEnumerable<string?> values, double threshold = 0.95)
    {
        int total = 0, boolOk = 0, intOk = 0, decOk = 0, dateOk = 0;
        foreach (var raw in values)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                continue;
            }

            total++;
            var v = raw.Trim();
            if (TryParseBoolean(v, out _)) boolOk++;
            if (TryParseInteger(v, out _)) intOk++;
            if (TryParseDecimal(v, out _)) decOk++;
            if (TryParseDateTime(v, out _)) dateOk++;
        }

        if (total == 0)
        {
            return ColumnType.String;
        }

        double Rate(int n) => (double)n / total;
        if (Rate(boolOk) >= threshold) return ColumnType.Boolean;
        if (Rate(intOk) >= threshold) return ColumnType.Integer;
        if (Rate(decOk) >= threshold) return ColumnType.Decimal;
        if (Rate(dateOk) >= threshold) return ColumnType.DateTime;
        return ColumnType.String;
    }

    /// <summary>
    /// セルを列型へ変換する。空文字/空白は null（欠損）。
    /// 変換できない値は元の文字列のまま返す（型不一致としてプロファイルで検出される）。
    /// </summary>
    public static object? ConvertCell(string? raw, ColumnType type)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var v = raw.Trim();
        switch (type)
        {
            case ColumnType.Boolean when TryParseBoolean(v, out var b):
                return b;
            case ColumnType.Integer when TryParseInteger(v, out var l):
                return l;
            case ColumnType.Decimal when TryParseDecimal(v, out var d):
                return d;
            case ColumnType.DateTime when TryParseDateTime(v, out var dt):
                return dt;
            case ColumnType.String:
                return v;
            default:
                return v; // 変換失敗 → 型不一致として保持
        }
    }

    public static bool TryParseBoolean(string value, out bool result)
        => bool.TryParse(value, out result);

    public static bool TryParseInteger(string value, out long result)
        => long.TryParse(StripCurrency(value), NumberStyles.Integer | NumberStyles.AllowThousands,
            CultureInfo.InvariantCulture, out result);

    public static bool TryParseDecimal(string value, out double result)
        => double.TryParse(StripCurrency(value), NumberStyles.Float | NumberStyles.AllowThousands,
            CultureInfo.InvariantCulture, out result);

    public static bool TryParseDateTime(string value, out DateTime result)
    {
        if (DateTime.TryParseExact(value, DateFormats, CultureInfo.InvariantCulture,
                DateTimeStyles.AllowWhiteSpaces, out result))
        {
            return true;
        }

        // 数値のみの文字列（"20260704" 等）は日付として扱わない
        if (value.All(char.IsDigit))
        {
            return false;
        }

        return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out result);
    }

    private static string StripCurrency(string value)
        => value.TrimStart('¥', '￥', '$').Trim();
}
