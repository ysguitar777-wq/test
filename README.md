# Data Insight Desktop

Excel / CSV / JSON を読み込み、データの整形・可視化・分析を行い、「示唆（Insight）」と「次のアクション案」を提案するデスクトップアプリです。データ分析に詳しくない人が、身近なデータ（家計簿・健康記録・業務データ）から改善アクションを見つけることを目的としています。

> 現在 MVP 開発中です。詳細なセットアップ・デモ手順は実装の進行に合わせて更新します。

## 構成

| プロジェクト | 役割 | 実行環境 |
|---|---|---|
| `src/DataInsight.Core` | 取込・型推定・整形・統計・示唆・行動提案（純C#） | OS非依存 |
| `src/DataInsight.Data` | EF Core + SQLite 永続化、ローカル認証 | OS非依存 |
| `src/DataInsight.App` | WPF + BlazorWebView シェル、Razor UI、ECharts 可視化 | Windows |
| `tests/` | Core / Data のユニットテスト | OS非依存 |

将来 .NET MAUI Blazor Hybrid へ載せ替えて macOS 対応できるよう、UI（Razor）とロジック（Core/Data）を分離しています。

## 必要環境

- .NET 8 SDK（Microsoft 公式配布。NuGet のみでビルド完結し、GitHub Releases からのバイナリ取得には依存しません）
- アプリ実行は Windows 10/11（WebView2 ランタイム同梱環境。Windows 11 は標準搭載）

## ビルド

```bash
dotnet build DataInsight.sln
```

Linux/macOS 上でも全プロジェクトをビルドできます（App は `EnableWindowsTargeting` によるクロスビルド。実行は Windows のみ）。Ubuntu 標準の dotnet-sdk を使う場合のみ、先に `scripts/setup-linux-crossbuild.sh` を実行してください。

## テスト

```bash
dotnet test DataInsight.sln
```

## 実行（Windows）

```bash
dotnet run --project src/DataInsight.App
```

## 配布（Windows 向け self-contained）

```bash
dotnet publish src/DataInsight.App -c Release -r win-x64 --self-contained -o publish/
```

`publish/` フォルダを zip で配布し、`DataInsightDesktop.exe` を起動します。
