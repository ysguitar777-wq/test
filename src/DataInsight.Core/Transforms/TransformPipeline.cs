using DataInsight.Core.Models;

namespace DataInsight.Core.Transforms;

/// <summary>
/// 取込直後のデータを起点に、変換ステップを順に適用して履歴を保持するパイプライン。
/// </summary>
public sealed class TransformPipeline
{
    private readonly DataFrame _original;
    private readonly List<TransformStep> _steps = new();

    public TransformPipeline(DataFrame original)
    {
        _original = original;
        Current = original;
    }

    public DataFrame Current { get; private set; }

    public IReadOnlyList<TransformStep> Steps => _steps;

    /// <summary>ステップを適用して履歴に追加する。失敗時は状態を変えずに例外を投げる。</summary>
    public DataFrame Apply(TransformStep step)
    {
        var next = step.Apply(Current);
        step.AppliedAt = DateTime.Now;
        _steps.Add(step);
        Current = next;
        return next;
    }

    /// <summary>直近のステップを取り消す（起点から再適用）。</summary>
    public DataFrame UndoLast()
    {
        if (_steps.Count == 0)
        {
            return Current;
        }

        _steps.RemoveAt(_steps.Count - 1);
        return Replay();
    }

    /// <summary>全ステップを起点から再適用する。保存済み履歴の復元にも使う。</summary>
    public DataFrame Replay()
    {
        var frame = _original;
        foreach (var step in _steps)
        {
            frame = step.Apply(frame);
        }

        Current = frame;
        return frame;
    }

    /// <summary>保存済みの履歴 JSON から復元する。</summary>
    public static TransformPipeline Restore(DataFrame original, string stepsJson)
    {
        var pipeline = new TransformPipeline(original);
        pipeline._steps.AddRange(TransformStep.DeserializeList(stepsJson));
        pipeline.Replay();
        return pipeline;
    }

    public string SerializeSteps() => TransformStep.SerializeList(_steps);
}
