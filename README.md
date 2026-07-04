# Data Insight Desktop

CSV / Excel / JSON を読み込み、データの整形・可視化・分析を行い、「示唆（Insight）」と「次の行動（Action）」を提案するデスクトップアプリです。データ分析に詳しくない人が、身近なデータ（家計簿・健康記録・業務データ）から改善アクションを見つけることを目的としています。

## 主な機能（MVP）

- **ログイン**: ローカルアカウント（PBKDF2 ハッシュ保存）。データはすべてこの PC 内に保存
- **取り込み**: CSV / TSV / Excel (.xlsx) / JSON。文字コード（UTF-8 / Shift_JIS）と列型（整数/小数/日付/真偽/文字列）を自動推定。既定 20 万行まで（超過分は警告つきで切り捨て）
- **プレビューと品質チェック**: 欠損セル・重複行・型不一致セルを検知して警告表示、列型の手動変更
- **整形**: フィルタ / 列名変更 / 型変換 / 集計 / 重複行削除 / 欠損行削除。操作は宣言的な履歴として記録され、Undo と保存後の確認が可能
- **分析と可視化**: 列ごとの基本統計（件数・欠損・ユニーク・平均・中央値・分散・四分位・上位カテゴリ）と、棒 / 折れ線 / ヒストグラム / 散布図（ECharts）
- **示唆の生成**: 外れ値（IQR）・急増急減（前期間比）・カテゴリ偏り・強い相関（ピアソン）・カテゴリ間の差・欠損の多さを、「なぜそれが示唆と言えるか」の説明と根拠数値つきで提示
- **行動の提案**: 示唆ごとに「次に確認・改善すべきこと」をチェックリスト化。完了状態を保存して進捗管理
- **プロジェクト保存**: データセット（スナップショット）・変換履歴・示唆・行動リストを SQLite に保存し、いつでも再オープン

## 画面フロー

```
ログイン / 新規登録
   ↓
ホーム（プロジェクト一覧） ──→ プロジェクト詳細（データ / 示唆 / 行動リスト）
   ↓ 新しい分析
分析ウィザード
  ① ファイル選択 → ② プレビューと型 → ③ 整形 → ④ 分析とグラフ → ⑤ 示唆 → ⑥ 行動と保存
```

## アーキテクチャ

| プロジェクト | 役割 | 実行環境 |
|---|---|---|
| `src/DataInsight.Core` | 取込・型推定・整形・統計・示唆・行動提案（純C#） | OS非依存 |
| `src/DataInsight.Data` | EF Core + SQLite 永続化、ローカル認証 | OS非依存 |
| `src/DataInsight.App` | WPF + BlazorWebView シェル、Razor UI、ECharts 可視化 | Windows |
| `tests/` | Core / Data のユニット・統合テスト（97件） | OS非依存 |

- UI はすべて Razor/HTML/CSS。将来 .NET MAUI Blazor Hybrid へ載せ替えて macOS 対応できるよう、シェル（WPF）と画面・ロジックを分離しています
- 可視化は ECharts（npm から取得しアプリに同梱）。JS interop は「オプション JSON を渡して描画する」1関数のみで、分析ロジックはすべて C# 側にあります
- 依存はすべて NuGet / npm で完結し、**GitHub Releases からのバイナリ取得には依存しません**

## 必要環境

- .NET 8 SDK（Microsoft 公式配布）
- アプリ実行は Windows 10/11（WebView2 ランタイム。Windows 11 は標準搭載）

## ビルドとテスト

```bash
dotnet build DataInsight.sln   # 全プロジェクトのビルド
dotnet test DataInsight.sln    # ユニット・統合テスト（Linux/macOS でも実行可）
```

Linux/macOS 上でも全プロジェクトをビルドできます（App は `EnableWindowsTargeting` によるクロスビルド。実行は Windows のみ）。Ubuntu 標準の dotnet-sdk（ソースビルド版）を使う場合のみ、先に `scripts/setup-linux-crossbuild.sh` を実行してください。

## 実行（Windows）

```bash
dotnet run --project src/DataInsight.App
```

初回起動時に「新規登録」タブからアカウントを作成してください。データベース・スナップショット・ログは `%LocalAppData%\DataInsightDesktop\` に保存されます。

## デモ手順（サンプルデータ）

`samples/` に 3 つのサンプルを同梱しています。

### ① 家計簿 CSV（`samples/kakeibo_2026.csv`、2026年1〜6月・255行）

1. ログイン後「＋ 新しい分析を始める」→ ①で `kakeibo_2026.csv` を選択して「取り込む」
2. ②で品質チェックを確認 — **欠損 2 セル・重複 1 行・型不一致 1 セル**（意図的に含めてあります）が警告表示されます
3. ③で「重複行を削除」を適用（履歴に記録されます）
4. ④で「折れ線（時系列）: 日付 × 金額」を表示 — **3月の山**が見えます。「棒: カテゴリ × 金額」でカテゴリ構成も確認
5. ⑤で示唆を確認 — 「**金額に外れ値**（248,000円のノートPC）」「**2026-03 の急増**（旅行月）」「**食費への偏り**」などが根拠つきで提示されます
6. ⑥で行動リストを確認して「プロジェクトを保存する」→ 行動リストタブでチェックを付けて進捗管理

### ② 健康記録 JSON（`samples/kenko_2026.json`、181日分）

- 取り込んで⑤まで進むと「**歩数と消費カロリーに強い正の相関**」の示唆が出ます。④の散布図（歩数 × 消費カロリー）で形を確認できます

### ③ Excel 版（`samples/kakeibo_2026_q1.xlsx`）

- Excel 取り込みの動作確認用（1〜3月分）

## 配布（Windows 向け self-contained）

```bash
dotnet publish src/DataInsight.App -c Release -r win-x64 --self-contained -o publish/
```

`publish/` フォルダを zip で配布し、`DataInsightDesktop.exe` を起動します（.NET ランタイム同梱のためインストール不要）。

## セキュリティとログ

- 取り込んだファイルの内容は**外部送信しません**。すべて `%LocalAppData%\DataInsightDesktop\`（SQLite + スナップショット CSV）にローカル保存されます
- パスワードは PBKDF2（SHA-256、100,000 回）でハッシュ化して保存します
- パース失敗などのエラーは `%LocalAppData%\DataInsightDesktop\logs\app-日付.log` に記録されます

## 今後の拡張（ロードマップ）

- .NET MAUI Blazor Hybrid シェルによる macOS 対応（画面・ロジックは共用）
- 変換履歴の「レシピ」化と別データセットへの再適用
- ML.NET（SSA）による時系列異常検知の強化
- 明示同意によるクラウド LLM 連携（示唆の文章化強化）
